using System;
using System.Collections.Generic;
using System.IO;
using FishNet.Broadcast;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using MahjongGame.Multiplayer;
using UnityEngine;

namespace Dynasty.Legacy.Symbioz
{
    public struct SymbiozWorldBuildBroadcast : IBroadcast
    {
        public int Location;
        public int X;
        public int Y;
        public int Kind;
        public string Note;
        public bool Removed;
    }

    public struct SymbiozWorldSnapshotRequestBroadcast : IBroadcast
    {
        public int Location;
    }

    public struct SymbiozWorldSnapshotBroadcast : IBroadcast
    {
        public int Location;
        public int Revision;
        public int[] X;
        public int[] Y;
        public int[] Kind;
        public string[] Note;
    }

    public struct SymbiozWorldBuildV2Broadcast : IBroadcast
    {
        public int Location;
        public int Floor;
        public int X;
        public int Y;
        public int Kind;
        public string Note;
        public bool Removed;
    }

    public struct SymbiozWorldSnapshotV2RequestBroadcast : IBroadcast
    {
        public int Location;
    }

    public struct SymbiozWorldSnapshotV2Broadcast : IBroadcast
    {
        public int Location;
        public int Revision;
        public int[] Floor;
        public int[] X;
        public int[] Y;
        public int[] Kind;
        public string[] Note;
    }

    [DisallowMultipleComponent]
    public sealed class SymbiozFishNetWorldBridge : MonoBehaviour
    {
        private const int MaxObjectsPerSnapshot = 8192;
        private const int GridSize = 275;
        private const int LocationCount = 4;
        private const int SlumsLocation = 0;
        private const int SignKind = 2;
        private const int StoneQuarryKind = 10;
        private const int SawmillKind = 11;
        private const int TreeKind = 12;
        private const int SmallHouseKind = 13;
        private const int StoneTowerKind = 14;
        private const int StoneKeepKind = 15;
        private const int CastleKind = 16;
        private const int FoundationKind = 17;
        private const int FloorKind = 18;
        private const int DoorKind = 19;
        private const int PassageKind = 20;
        private const int StairsKind = 21;
        private const float CellSize = 1f;
        private const float PawnGroundYOffset = 0.18f;
        private const int TreeVariantCount = 5;
        private const int TreeWoodYield = 3;
        private const int ServerTreeMinimumPerLocation = 45;
        private const int ServerVisibleTreeMinimumPerLocation = 16;
        private const int ServerVisibleTreeRadiusCells = 28;
        private const int ServerTreeEdgeMarginCells = 5;
        private const string ServerWorldFileName = "dynasty_legacy_symbioz_dedicated_world_v2.json";
        private const string LegacyDedicatedWorldFileName = "dynasty_legacy_symbioz_dedicated_world_v1.json";
        private const string LegacySharedWorldPath = "/opt/symbiosis/backend/downloads/world-state/dynasty-symbioz-world.json";
        private const float ServerSaveDebounceSeconds = 0.75f;

        private readonly Dictionary<int, ServerWorldObject> serverWorld = new Dictionary<int, ServerWorldObject>();
        private SymbiozFlagshipPrototype prototype;
        private NetworkManager networkManager;
        private bool registeredClient;
        private bool registeredServer;
        private bool serverSupportsFloorV2;
        private bool clientWasStarted;
        private bool serverWorldLoaded;
        private bool serverSavePending;
        private float nextServerSaveTime;
        private int revision;
        private static SymbiozFishNetWorldBridge activeServerBridge;
        internal static bool ClientSupportsFloorProtocolV2 { get; private set; }

        public void Initialize(SymbiozFlagshipPrototype owner)
        {
            prototype = owner;
        }

        private void Update()
        {
            ResolveNetworkManager();
            UpdateClientProtocolState();
            RegisterIfReady();
            FlushServerWorldSaveIfNeeded(false);
        }

        private void OnDestroy()
        {
            FlushServerWorldSaveIfNeeded(true);
            if (activeServerBridge == this)
                activeServerBridge = null;
            ClientSupportsFloorProtocolV2 = false;

            if (networkManager == null)
                return;

            if (registeredClient && networkManager.ClientManager != null)
            {
                networkManager.ClientManager.UnregisterBroadcast<SymbiozWorldBuildBroadcast>(OnClientLegacyWorldDelta);
                networkManager.ClientManager.UnregisterBroadcast<SymbiozWorldSnapshotBroadcast>(OnClientLegacySnapshot);
                networkManager.ClientManager.UnregisterBroadcast<SymbiozWorldBuildV2Broadcast>(OnClientWorldDelta);
                networkManager.ClientManager.UnregisterBroadcast<SymbiozWorldSnapshotV2Broadcast>(OnClientSnapshot);
            }

            if (registeredServer && networkManager.ServerManager != null)
            {
                networkManager.ServerManager.UnregisterBroadcast<SymbiozWorldBuildBroadcast>(OnServerLegacyBuildCommand);
                networkManager.ServerManager.UnregisterBroadcast<SymbiozWorldBuildV2Broadcast>(OnServerBuildCommand);
                networkManager.ServerManager.UnregisterBroadcast<SymbiozWorldSnapshotRequestBroadcast>(OnServerLegacySnapshotRequest);
                networkManager.ServerManager.UnregisterBroadcast<SymbiozWorldSnapshotV2RequestBroadcast>(OnServerSnapshotRequest);
            }
        }

        public bool SubmitBuildCommand(int location, int x, int y, int kind, string note)
        {
            return SubmitBuildCommand(location, 0, x, y, kind, note);
        }

        public bool SubmitBuildCommand(int location, int floor, int x, int y, int kind, string note)
        {
            SymbiozRuntimeLog.Write("NET", $"Submit build location={location} floor={floor} cell={x}:{y} kind={kind} note='{note}'");
            if (floor == 0)
            {
                return SendOrApplyLegacy(new SymbiozWorldBuildBroadcast
                {
                    Location = location,
                    X = x,
                    Y = y,
                    Kind = kind,
                    Note = note ?? string.Empty,
                    Removed = false
                });
            }

            if (!serverSupportsFloorV2)
            {
                SymbiozRuntimeLog.Write("NET", "Upper-floor build rejected: dedicated server has not confirmed Symbioz world protocol V2.");
                return false;
            }

            var message = new SymbiozWorldBuildV2Broadcast
            {
                Location = location,
                Floor = floor,
                X = x,
                Y = y,
                Kind = kind,
                Note = note ?? string.Empty,
                Removed = false
            };

            return SendOrApplyServer(message);
        }

        public bool SubmitDeleteCommand(int location, int x, int y)
        {
            return SubmitDeleteCommand(location, 0, x, y);
        }

        public bool SubmitDeleteCommand(int location, int floor, int x, int y)
        {
            SymbiozRuntimeLog.Write("NET", $"Submit delete location={location} floor={floor} cell={x}:{y}");
            if (floor == 0)
            {
                return SendOrApplyLegacy(new SymbiozWorldBuildBroadcast
                {
                    Location = location,
                    X = x,
                    Y = y,
                    Kind = 0,
                    Note = string.Empty,
                    Removed = true
                });
            }

            if (!serverSupportsFloorV2)
            {
                SymbiozRuntimeLog.Write("NET", "Upper-floor delete rejected: dedicated server has not confirmed Symbioz world protocol V2.");
                return false;
            }

            var message = new SymbiozWorldBuildV2Broadcast
            {
                Location = location,
                Floor = floor,
                X = x,
                Y = y,
                Kind = 0,
                Note = string.Empty,
                Removed = true
            };

            return SendOrApplyServer(message);
        }

        private void ResolveNetworkManager()
        {
            if (networkManager != null)
                return;

            if (RealtimeNetworkBootstrap.I != null)
                networkManager = RealtimeNetworkBootstrap.I.NetworkManager;

            if (networkManager == null)
                networkManager = FindAnyObjectByType<NetworkManager>();
        }

        private void RegisterIfReady()
        {
            if (networkManager == null)
                return;

            if (!registeredClient && networkManager.ClientManager != null && networkManager.ClientManager.Started)
            {
                networkManager.ClientManager.RegisterBroadcast<SymbiozWorldBuildBroadcast>(OnClientLegacyWorldDelta);
                networkManager.ClientManager.RegisterBroadcast<SymbiozWorldSnapshotBroadcast>(OnClientLegacySnapshot);
                networkManager.ClientManager.RegisterBroadcast<SymbiozWorldBuildV2Broadcast>(OnClientWorldDelta);
                networkManager.ClientManager.RegisterBroadcast<SymbiozWorldSnapshotV2Broadcast>(OnClientSnapshot);
                registeredClient = true;
                SymbiozRuntimeLog.Write("NET", "FishNet client broadcasts registered.");
                for (int location = 0; location < LocationCount; location++)
                    RequestSnapshot(location);
            }

            if (!registeredServer && networkManager.ServerManager != null && networkManager.ServerManager.Started)
            {
                networkManager.ServerManager.RegisterBroadcast<SymbiozWorldBuildBroadcast>(OnServerLegacyBuildCommand, false);
                networkManager.ServerManager.RegisterBroadcast<SymbiozWorldBuildV2Broadcast>(OnServerBuildCommand, false);
                networkManager.ServerManager.RegisterBroadcast<SymbiozWorldSnapshotRequestBroadcast>(OnServerLegacySnapshotRequest, false);
                networkManager.ServerManager.RegisterBroadcast<SymbiozWorldSnapshotV2RequestBroadcast>(OnServerSnapshotRequest, false);
                registeredServer = true;
                serverSupportsFloorV2 = true;
                LoadServerWorld();
                activeServerBridge = this;
                EnsureServerSlumsResourceWorksites();
                EnsureServerMateriaTrees();
                SymbiozRuntimeLog.Write("NET", "FishNet server broadcasts registered.");
            }
        }

        private void UpdateClientProtocolState()
        {
            bool clientStarted = networkManager != null
                && networkManager.ClientManager != null
                && networkManager.ClientManager.Started;
            if (!clientStarted && clientWasStarted)
            {
                serverSupportsFloorV2 = false;
                ClientSupportsFloorProtocolV2 = false;
            }
            else if (clientStarted && !clientWasStarted && registeredClient)
            {
                serverSupportsFloorV2 = false;
                ClientSupportsFloorProtocolV2 = false;
                for (int location = 0; location < LocationCount; location++)
                    RequestSnapshot(location);
            }

            clientWasStarted = clientStarted;
        }

        private bool SendOrApplyServer(SymbiozWorldBuildV2Broadcast message)
        {
            ResolveNetworkManager();
            if (networkManager != null && networkManager.ClientManager != null && networkManager.ClientManager.Started)
            {
                SymbiozRuntimeLog.Write("NET", $"Broadcast to server removed={message.Removed} location={message.Location} cell={message.X}:{message.Y}");
                networkManager.ClientManager.Broadcast(message, Channel.Reliable);
                return true;
            }

            if (networkManager != null && networkManager.ServerManager != null && networkManager.ServerManager.Started)
            {
                SymbiozRuntimeLog.Write("NET", $"Apply local server mutation removed={message.Removed} location={message.Location} cell={message.X}:{message.Y}");
                ApplyServerMutation(message);
                BroadcastDelta(message);
                return true;
            }

            SymbiozRuntimeLog.Write("NET", $"No FishNet connection. Command rejected removed={message.Removed} location={message.Location} cell={message.X}:{message.Y}");
            return false;
        }

        private bool SendOrApplyLegacy(SymbiozWorldBuildBroadcast message)
        {
            ResolveNetworkManager();
            if (networkManager != null && networkManager.ClientManager != null && networkManager.ClientManager.Started)
            {
                networkManager.ClientManager.Broadcast(message, Channel.Reliable);
                return true;
            }

            if (networkManager != null && networkManager.ServerManager != null && networkManager.ServerManager.Started)
            {
                OnServerLegacyBuildCommand(null, message);
                return true;
            }

            SymbiozRuntimeLog.Write("NET", $"No FishNet connection. Legacy command rejected removed={message.Removed} location={message.Location} cell={message.X}:{message.Y}");
            return false;
        }

        private void RequestSnapshot(int location)
        {
            if (networkManager == null || networkManager.ClientManager == null || !networkManager.ClientManager.Started)
                return;

            networkManager.ClientManager.Broadcast(new SymbiozWorldSnapshotRequestBroadcast { Location = location }, Channel.Reliable);
            networkManager.ClientManager.Broadcast(new SymbiozWorldSnapshotV2RequestBroadcast { Location = location }, Channel.Reliable);
        }

        private void OnServerBuildCommand(NetworkConnection connection, SymbiozWorldBuildV2Broadcast message)
        {
            if (message.Location < 0
                || message.Location >= LocationCount
                || message.Floor < 0
                || message.Floor > 1
                || !IsValidCell(message.X, message.Y)
                || (!message.Removed && !IsPlayerBuildableKind(message.Kind))
                || (!message.Removed && IsConstructionBaseKind(message.Kind) && !IsValidConstructionNote(message.Note)))
                return;

            int key = MakeKey(message.Location, message.Floor, message.X, message.Y);
            bool hasExistingObject = serverWorld.TryGetValue(key, out ServerWorldObject existing);
            if (!message.Removed && message.Floor == 1 && message.Kind != FloorKind)
            {
                SymbiozRuntimeLog.Write("NET", $"Server rejected unsupported upper-floor kind location={message.Location} cell={message.X}:{message.Y} kind={message.Kind}");
                return;
            }
            if (message.Removed
                && message.Floor == 0
                && serverWorld.ContainsKey(MakeKey(message.Location, 1, message.X, message.Y)))
            {
                SymbiozRuntimeLog.Write("NET", $"Server rejected support deletion below upper floor location={message.Location} cell={message.X}:{message.Y}");
                if (hasExistingObject)
                    ResendLegacyGroundObject(connection, existing);
                return;
            }
            if (!message.Removed
                && IsConstructionBaseKind(message.Kind)
                && message.Kind != FoundationKind
                && !hasExistingObject)
            {
                if (message.Floor == 1
                    && message.Kind == FloorKind
                    && serverWorld.TryGetValue(MakeKey(message.Location, 0, message.X, message.Y), out ServerWorldObject support)
                    && (support.Kind == FoundationKind || support.Kind == FloorKind))
                {
                    // Пол второго этажа разрешён над несущей плитой первого.
                }
                else
                {
                    SymbiozRuntimeLog.Write("NET", $"Server rejected module without foundation location={message.Location} cell={message.X}:{message.Y} kind={message.Kind}");
                    return;
                }
            }

            if (!message.Removed
                && hasExistingObject
                && !CanReplaceServerObjectKind(existing.Kind, message.Kind))
            {
                SymbiozRuntimeLog.Write("NET", $"Server rejected replacement location={message.Location} cell={message.X}:{message.Y} oldKind={existing.Kind} newKind={message.Kind}");
                return;
            }

            if (!message.Removed
                && !IsServerObjectFootprintFree(message.Location, message.Floor, new Vector2Int(message.X, message.Y), message.Kind, key))
            {
                SymbiozRuntimeLog.Write("NET", $"Server rejected overlapping build location={message.Location} cell={message.X}:{message.Y} kind={message.Kind}");
                return;
            }

            ApplyServerMutation(message);
            BroadcastDelta(message);
        }

        private void ResendLegacyGroundObject(NetworkConnection connection, ServerWorldObject existing)
        {
            if (connection == null
                || existing.Floor != 0
                || networkManager == null
                || networkManager.ServerManager == null
                || !networkManager.ServerManager.Started)
            {
                return;
            }

            networkManager.ServerManager.Broadcast(connection, new SymbiozWorldBuildBroadcast
            {
                Location = existing.Location,
                X = existing.X,
                Y = existing.Y,
                Kind = existing.Kind,
                Note = existing.Note ?? string.Empty,
                Removed = false
            }, false, Channel.Reliable);
        }

        private void OnServerLegacyBuildCommand(NetworkConnection connection, SymbiozWorldBuildBroadcast message)
        {
            OnServerBuildCommand(connection, new SymbiozWorldBuildV2Broadcast
            {
                Location = message.Location,
                Floor = 0,
                X = message.X,
                Y = message.Y,
                Kind = message.Kind,
                Note = message.Note ?? string.Empty,
                Removed = message.Removed
            });
        }

        private static bool IsPlayerBuildableKind(int kind)
        {
            return kind == 0
                || kind == 1
                || kind == SignKind
                || kind == 3
                || kind == 4
                || kind == 5
                || kind == 8
                || kind == 9
                || kind == StoneQuarryKind
                || kind == SawmillKind
                || IsConstructionBaseKind(kind);
        }

        private static bool CanReplaceServerObjectKind(int existingKind, int nextKind)
        {
            if (existingKind == nextKind)
                return true;

            if (existingKind == 4 && nextKind == FoundationKind)
                return true;

            if (existingKind == SignKind && IsPlayerBuildableKind(nextKind))
                return true;

            return IsConstructionBaseKind(existingKind) && IsConstructionBaseKind(nextKind);
        }

        private static bool IsConstructionBaseKind(int kind)
        {
            return kind == FoundationKind
                || kind == FloorKind
                || kind == StairsKind;
        }

        private static bool IsValidConstructionNote(string note)
        {
            if (string.IsNullOrEmpty(note))
                return true;
            if (note.Length > 160)
                return false;

            string[] parts = note.Split(';');
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i].Trim();
                int separator = part.IndexOf('=');
                if (separator <= 0 || separator == part.Length - 1)
                    return false;

                string key = part.Substring(0, separator);
                string value = part.Substring(separator + 1);
                if (!seen.Add(key))
                    return false;

                if (string.Equals(key, "rotation", StringComparison.OrdinalIgnoreCase))
                {
                    if (!int.TryParse(value, out int rotation) || rotation < 0 || rotation > 3)
                        return false;
                    continue;
                }

                if (key.Length != 5
                    || !key.StartsWith("edge", StringComparison.OrdinalIgnoreCase)
                    || key[4] < '0'
                    || key[4] > '3')
                {
                    return false;
                }

                if (!string.Equals(value, "wall", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(value, "door", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(value, "passage", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            return true;
        }

        private void ApplyServerMutation(SymbiozWorldBuildV2Broadcast message)
        {
            int key = MakeKey(message.Location, message.Floor, message.X, message.Y);
            if (message.Removed)
                serverWorld.Remove(key);
            else
                serverWorld[key] = new ServerWorldObject(message.Location, message.Floor, message.X, message.Y, message.Kind, message.Note);

            revision++;
            ScheduleServerWorldSave();
        }

        private void BroadcastDelta(SymbiozWorldBuildV2Broadcast message)
        {
            if (networkManager == null || networkManager.ServerManager == null || !networkManager.ServerManager.Started)
                return;

            if (message.Floor == 0)
            {
                networkManager.ServerManager.Broadcast(new SymbiozWorldBuildBroadcast
                {
                    Location = message.Location,
                    X = message.X,
                    Y = message.Y,
                    Kind = message.Kind,
                    Note = message.Note ?? string.Empty,
                    Removed = message.Removed
                }, false, Channel.Reliable);
                return;
            }

            networkManager.ServerManager.Broadcast(message, false, Channel.Reliable);
        }

        private void OnServerSnapshotRequest(NetworkConnection connection, SymbiozWorldSnapshotV2RequestBroadcast request)
        {
            if (connection == null
                || request.Location < 0
                || request.Location >= LocationCount
                || networkManager == null
                || networkManager.ServerManager == null)
                return;

            EnsureServerSlumsResourceWorksites();
            EnsureServerMateriaTreesForLocation(request.Location);
            List<ServerWorldObject> objects = new List<ServerWorldObject>();
            foreach (ServerWorldObject value in serverWorld.Values)
            {
                if (value.Location == request.Location)
                {
                    objects.Add(value);
                    if (objects.Count >= MaxObjectsPerSnapshot)
                        break;
                }
            }

            var snapshot = new SymbiozWorldSnapshotV2Broadcast
            {
                Location = request.Location,
                Revision = revision,
                Floor = new int[objects.Count],
                X = new int[objects.Count],
                Y = new int[objects.Count],
                Kind = new int[objects.Count],
                Note = new string[objects.Count]
            };

            for (int i = 0; i < objects.Count; i++)
            {
                snapshot.Floor[i] = objects[i].Floor;
                snapshot.X[i] = objects[i].X;
                snapshot.Y[i] = objects[i].Y;
                snapshot.Kind[i] = objects[i].Kind;
                snapshot.Note[i] = objects[i].Note ?? string.Empty;
            }

            networkManager.ServerManager.Broadcast(connection, snapshot, false, Channel.Reliable);
        }

        private void OnServerLegacySnapshotRequest(NetworkConnection connection, SymbiozWorldSnapshotRequestBroadcast request)
        {
            if (connection == null
                || request.Location < 0
                || request.Location >= LocationCount
                || networkManager == null
                || networkManager.ServerManager == null)
                return;

            EnsureServerSlumsResourceWorksites();
            EnsureServerMateriaTreesForLocation(request.Location);
            var objects = new List<ServerWorldObject>();
            foreach (ServerWorldObject value in serverWorld.Values)
            {
                if (value.Location == request.Location && value.Floor == 0)
                {
                    objects.Add(value);
                    if (objects.Count >= MaxObjectsPerSnapshot)
                        break;
                }
            }

            var snapshot = new SymbiozWorldSnapshotBroadcast
            {
                Location = request.Location,
                Revision = revision,
                X = new int[objects.Count],
                Y = new int[objects.Count],
                Kind = new int[objects.Count],
                Note = new string[objects.Count]
            };
            for (int i = 0; i < objects.Count; i++)
            {
                snapshot.X[i] = objects[i].X;
                snapshot.Y[i] = objects[i].Y;
                snapshot.Kind[i] = objects[i].Kind;
                snapshot.Note[i] = objects[i].Note ?? string.Empty;
            }

            networkManager.ServerManager.Broadcast(connection, snapshot, false, Channel.Reliable);
        }

        private void LoadServerWorld()
        {
            if (serverWorldLoaded)
                return;

            serverWorldLoaded = true;
            string path = GetServerWorldPath();
            bool loadedLegacyDedicatedFile = false;
            if (!File.Exists(path))
            {
                string legacyDedicatedPath = Path.Combine(Application.persistentDataPath, LegacyDedicatedWorldFileName);
                if (File.Exists(legacyDedicatedPath))
                {
                    path = legacyDedicatedPath;
                    loadedLegacyDedicatedFile = true;
                }
                else
                {
                    SymbiozRuntimeLog.Write("NET", "Dedicated world save not found. path=" + path);
                    TryImportLegacySharedWorldIfBetter(0);
                    return;
                }
            }

            try
            {
                ServerWorldSave save = JsonUtility.FromJson<ServerWorldSave>(File.ReadAllText(path));
                if (save == null || save.Objects == null)
                    return;

                serverWorld.Clear();
                revision = Mathf.Max(0, save.Revision);
                for (int i = 0; i < save.Objects.Count; i++)
                {
                    ServerWorldObjectSave item = save.Objects[i];
                    if (item == null || !IsValidCell(item.X, item.Y))
                        continue;

                    int floor = save.Version >= 2 ? item.Floor : 0;
                    if (floor < 0 || floor > 1)
                        continue;
                    serverWorld[MakeKey(item.Location, floor, item.X, item.Y)] = new ServerWorldObject(
                        item.Location,
                        floor,
                        item.X,
                        item.Y,
                        item.Kind,
                        item.Note ?? string.Empty);
                }

                SymbiozRuntimeLog.Write("NET", $"Dedicated world loaded. objects={serverWorld.Count} revision={revision} path={path}");
                if (loadedLegacyDedicatedFile)
                    ScheduleServerWorldSave();
                TryImportLegacySharedWorldIfBetter(serverWorld.Count);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Could not load dedicated Symbioz world: {exception.Message}");
                SymbiozRuntimeLog.Write("NET", "Dedicated world load failed: " + exception.Message);
                TryImportLegacySharedWorldIfBetter(0);
            }
        }

        private void TryImportLegacySharedWorldIfBetter(int currentObjectCount)
        {
            if (!File.Exists(LegacySharedWorldPath))
                return;

            try
            {
                LegacyWorldSave legacy = JsonUtility.FromJson<LegacyWorldSave>(File.ReadAllText(LegacySharedWorldPath));
                int legacyCount = CountLegacyObjects(legacy);
                if (legacyCount <= currentObjectCount)
                {
                    SymbiozRuntimeLog.Write("NET", $"Legacy shared world import skipped. legacy={legacyCount} dedicated={currentObjectCount}");
                    return;
                }

                serverWorld.Clear();
                if (legacy.locations != null)
                {
                    for (int i = 0; i < legacy.locations.Count; i++)
                    {
                        LegacyLocationSave location = legacy.locations[i];
                        if (location == null || location.objects == null || !TryParseLocation(location.id, out int locationValue))
                            continue;

                        for (int j = 0; j < location.objects.Count; j++)
                        {
                            LegacyObjectSave item = location.objects[j];
                            if (item == null || !IsValidCell(item.x, item.y) || !TryParseKind(item.kind, out int kindValue))
                                continue;

                            serverWorld[MakeKey(locationValue, 0, item.x, item.y)] = new ServerWorldObject(
                                locationValue,
                                0,
                                item.x,
                                item.y,
                                kindValue,
                                item.note ?? string.Empty);
                        }
                    }
                }

                revision = Mathf.Max(revision + 1, serverWorld.Count);
                serverSavePending = true;
                nextServerSaveTime = 0f;
                SymbiozRuntimeLog.Write("NET", $"Legacy shared world imported. objects={serverWorld.Count} revision={revision} path={LegacySharedWorldPath}");
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Could not import legacy Symbioz world: {exception.Message}");
                SymbiozRuntimeLog.Write("NET", "Legacy shared world import failed: " + exception.Message);
            }
        }

        private void ScheduleServerWorldSave()
        {
            if (networkManager == null || networkManager.ServerManager == null || !networkManager.ServerManager.Started)
                return;

            serverSavePending = true;
            nextServerSaveTime = Time.unscaledTime + ServerSaveDebounceSeconds;
        }

        private void FlushServerWorldSaveIfNeeded(bool force)
        {
            if (!serverSavePending || (!force && Time.unscaledTime < nextServerSaveTime))
                return;

            if (networkManager == null || networkManager.ServerManager == null || !networkManager.ServerManager.Started)
                return;

            serverSavePending = false;
            string path = GetServerWorldPath();
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var save = new ServerWorldSave
                {
                    Version = 2,
                    Revision = revision,
                    Objects = new List<ServerWorldObjectSave>(serverWorld.Count)
                };

                foreach (ServerWorldObject value in serverWorld.Values)
                {
                    save.Objects.Add(new ServerWorldObjectSave
                    {
                        Location = value.Location,
                        Floor = value.Floor,
                        X = value.X,
                        Y = value.Y,
                        Kind = value.Kind,
                        Note = value.Note ?? string.Empty
                    });
                }

                File.WriteAllText(path, JsonUtility.ToJson(save, true));
                SymbiozRuntimeLog.Write("NET", $"Dedicated world saved. objects={save.Objects.Count} revision={revision} path={path}");
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Could not save dedicated Symbioz world: {exception.Message}");
                SymbiozRuntimeLog.Write("NET", "Dedicated world save failed: " + exception.Message);
            }
        }

        private static string GetServerWorldPath()
        {
            return Path.Combine(Application.persistentDataPath, ServerWorldFileName);
        }

        private void OnClientWorldDelta(SymbiozWorldBuildV2Broadcast message)
        {
            serverSupportsFloorV2 = true;
            ClientSupportsFloorProtocolV2 = true;
            prototype?.ApplyServerWorldDelta(message.Location, message.Floor, message.X, message.Y, message.Kind, message.Note, message.Removed);
        }

        private void OnClientLegacyWorldDelta(SymbiozWorldBuildBroadcast message)
        {
            prototype?.ApplyServerWorldDelta(message.Location, 0, message.X, message.Y, message.Kind, message.Note, message.Removed);
        }

        private void OnClientSnapshot(SymbiozWorldSnapshotV2Broadcast snapshot)
        {
            serverSupportsFloorV2 = true;
            ClientSupportsFloorProtocolV2 = true;
            if (prototype == null || snapshot.Floor == null || snapshot.X == null || snapshot.Y == null || snapshot.Kind == null)
                return;

            int count = Mathf.Min(snapshot.Floor.Length, Mathf.Min(snapshot.X.Length, Mathf.Min(snapshot.Y.Length, snapshot.Kind.Length)));
            if (count == 0)
            {
                prototype.ClearLocationFromServer(snapshot.Location);
                SymbiozRuntimeLog.Write("NET", $"Empty dedicated snapshot applied. location={snapshot.Location} revision={snapshot.Revision}");
                prototype.EnsureLocationDefaultsFromServer(snapshot.Location);
                return;
            }

            SymbiozRuntimeLog.Write("NET", $"Dedicated snapshot applied. location={snapshot.Location} revision={snapshot.Revision} objects={count}");
            prototype.ClearLocationFromServer(snapshot.Location);
            for (int i = 0; i < count; i++)
            {
                string note = snapshot.Note != null && i < snapshot.Note.Length ? snapshot.Note[i] : string.Empty;
                prototype.ApplyServerWorldDelta(snapshot.Location, snapshot.Floor[i], snapshot.X[i], snapshot.Y[i], snapshot.Kind[i], note, false);
            }
            prototype.EnsureLocationDefaultsFromServer(snapshot.Location);
        }

        private void OnClientLegacySnapshot(SymbiozWorldSnapshotBroadcast snapshot)
        {
            if (prototype == null || snapshot.X == null || snapshot.Y == null || snapshot.Kind == null)
                return;

            int count = Mathf.Min(snapshot.X.Length, Mathf.Min(snapshot.Y.Length, snapshot.Kind.Length));
            prototype.ClearFloorFromServer(snapshot.Location, 0);
            for (int i = 0; i < count; i++)
            {
                string note = snapshot.Note != null && i < snapshot.Note.Length ? snapshot.Note[i] : string.Empty;
                prototype.ApplyServerWorldDelta(snapshot.Location, 0, snapshot.X[i], snapshot.Y[i], snapshot.Kind[i], note, false);
            }

            SymbiozRuntimeLog.Write("NET", $"Legacy dedicated snapshot applied. location={snapshot.Location} revision={snapshot.Revision} objects={count}");
            prototype.EnsureLocationDefaultsFromServer(snapshot.Location);
        }

        private static bool IsValidCell(int x, int y)
        {
            return x >= 0 && x < 275 && y >= 0 && y < 275;
        }

        private static int MakeKey(int location, int x, int y)
        {
            return MakeKey(location, 0, x, y);
        }

        private static int MakeKey(int location, int floor, int x, int y)
        {
            return ((location * 2 + Mathf.Clamp(floor, 0, 1)) << 24) ^ (x << 12) ^ y;
        }

        internal static bool TryResolveServerPawnMovement(
            int location,
            int currentFloor,
            Vector3 current,
            Vector3 desired,
            out Vector3 resolved,
            out int resolvedFloor)
        {
            if (activeServerBridge == null || !activeServerBridge.serverWorldLoaded)
            {
                resolved = desired;
                resolvedFloor = Mathf.Clamp(currentFloor, 0, 1);
                return false;
            }

            resolved = activeServerBridge.ResolveServerPawnMovement(
                Mathf.Clamp(location, 0, LocationCount - 1),
                Mathf.Clamp(currentFloor, 0, 1),
                current,
                desired,
                out resolvedFloor);
            return true;
        }

        private Vector3 ResolveServerPawnMovement(int location, int currentFloor, Vector3 current, Vector3 desired, out int resolvedFloor)
        {
            Vector3 delta = desired - current;
            delta.y = 0f;
            int stepCount = Mathf.Max(1, Mathf.CeilToInt(delta.magnitude / (CellSize * 0.08f)));
            Vector3 step = delta / stepCount;
            Vector3 resolved = current;
            resolvedFloor = currentFloor;
            for (int i = 0; i < stepCount; i++)
            {
                Vector3 next = ResolveServerPawnCollisionStep(location, resolvedFloor, resolved, step);
                if ((next - resolved).sqrMagnitude < 0.0000001f)
                    break;

                resolved = next;
                resolvedFloor = ResolveServerFloorTransition(location, resolved, resolvedFloor);
            }

            resolved.y = ResolveServerWalkSurfaceHeight(location, resolved, resolvedFloor);
            return resolved;
        }

        private int ResolveServerFloorTransition(int location, Vector3 worldPosition, int currentFloor)
        {
            Vector2Int cell = ServerWorldToCell(worldPosition);
            if (!serverWorld.TryGetValue(MakeKey(location, 0, cell.x, cell.y), out ServerWorldObject placed)
                || placed.Kind != StairsKind)
            {
                return currentFloor;
            }

            int rotation = ParseServerConstructionRotation(placed.Note);
            Vector3 offset = worldPosition - ServerCellToWorld(cell);
            Vector3 stairLocal = Quaternion.Euler(0f, -rotation * 90f, 0f) * offset;
            float progress = Mathf.InverseLerp(-0.5f, 0.5f, stairLocal.z);
            if (currentFloor == 0 && progress >= 0.82f)
                return 1;
            if (currentFloor == 1 && progress <= 0.18f)
                return 0;
            return currentFloor;
        }

        private Vector3 ResolveServerPawnCollisionStep(int location, int floor, Vector3 current, Vector3 delta)
        {
            Vector3 desired = ClampServerPawnPosition(current + delta);
            if (!IsServerPawnPositionBlocked(location, floor, desired))
                return desired;

            Vector3 xOnly = ClampServerPawnPosition(current + new Vector3(delta.x, 0f, 0f));
            if (Mathf.Abs(delta.x) > 0.0001f && !IsServerPawnPositionBlocked(location, floor, xOnly))
                return xOnly;

            Vector3 zOnly = ClampServerPawnPosition(current + new Vector3(0f, 0f, delta.z));
            return Mathf.Abs(delta.z) > 0.0001f && !IsServerPawnPositionBlocked(location, floor, zOnly)
                ? zOnly
                : current;
        }

        private bool IsServerPawnPositionBlocked(int location, int floor, Vector3 worldPosition)
        {
            return IsServerPawnProbeBlocked(location, floor, worldPosition)
                || IsServerPawnProbeBlocked(location, floor, worldPosition + new Vector3(0.34f, 0f, 0f))
                || IsServerPawnProbeBlocked(location, floor, worldPosition + new Vector3(-0.34f, 0f, 0f))
                || IsServerPawnProbeBlocked(location, floor, worldPosition + new Vector3(0f, 0f, 0.34f))
                || IsServerPawnProbeBlocked(location, floor, worldPosition + new Vector3(0f, 0f, -0.34f));
        }

        private bool IsServerPawnProbeBlocked(int location, int floor, Vector3 worldPosition)
        {
            Vector2Int centerCell = ServerWorldToCell(worldPosition);
            if (floor > 0)
            {
                bool hasUpperSurface = serverWorld.TryGetValue(
                    MakeKey(location, floor, centerCell.x, centerCell.y),
                    out ServerWorldObject upperSurface)
                    && IsConstructionBaseKind(upperSurface.Kind);
                bool hasConnectingStairs = serverWorld.TryGetValue(
                    MakeKey(location, floor - 1, centerCell.x, centerCell.y),
                    out ServerWorldObject connectingStairs)
                    && connectingStairs.Kind == StairsKind;
                if (!hasUpperSurface && !hasConnectingStairs)
                    return true;
            }

            if (serverWorld.TryGetValue(MakeKey(location, floor, centerCell.x, centerCell.y), out ServerWorldObject centered)
                && centered.Kind == 0)
            {
                return true;
            }

            const float halfEdgeLength = 0.52f;
            const float halfWallThickness = 0.1f;
            for (int x = -1; x <= 1; x++)
            {
                for (int y = -1; y <= 1; y++)
                {
                    Vector2Int candidate = centerCell + new Vector2Int(x, y);
                    if (!IsValidCell(candidate.x, candidate.y)
                        || !serverWorld.TryGetValue(MakeKey(location, floor, candidate.x, candidate.y), out ServerWorldObject placed)
                        || !IsConstructionBaseKind(placed.Kind))
                    {
                        continue;
                    }

                    Vector3 local = worldPosition - ServerCellToWorld(candidate);
                    int stairRotation = placed.Kind == StairsKind ? ParseServerConstructionRotation(placed.Note) : -1;
                    for (int edge = 0; edge < 4; edge++)
                    {
                        bool stairSideRail = stairRotation >= 0 && !IsServerStairEndpointEdge(stairRotation, edge);
                        if (!stairSideRail
                            && (!ServerNoteHasWall(placed.Note, edge)
                            || stairRotation >= 0 && IsServerStairEndpointEdge(stairRotation, edge)
                            || IsServerWallOpenedByAdjacentStairs(location, floor, candidate, edge)))
                        {
                            continue;
                        }

                        bool blocked = edge switch
                        {
                            0 => Mathf.Abs(local.z - 0.5f) <= halfWallThickness && Mathf.Abs(local.x) <= halfEdgeLength,
                            1 => Mathf.Abs(local.x - 0.5f) <= halfWallThickness && Mathf.Abs(local.z) <= halfEdgeLength,
                            2 => Mathf.Abs(local.z + 0.5f) <= halfWallThickness && Mathf.Abs(local.x) <= halfEdgeLength,
                            _ => Mathf.Abs(local.x + 0.5f) <= halfWallThickness && Mathf.Abs(local.z) <= halfEdgeLength
                        };
                        if (blocked)
                            return true;
                    }
                }
            }

            return false;
        }

        private bool IsServerWallOpenedByAdjacentStairs(int location, int floor, Vector2Int wallCell, int wallEdge)
        {
            Vector2Int neighborCell = wallEdge switch
            {
                0 => wallCell + Vector2Int.up,
                1 => wallCell + Vector2Int.right,
                2 => wallCell + Vector2Int.down,
                _ => wallCell + Vector2Int.left
            };
            int neighborEdge = (wallEdge + 2) % 4;
            return IsValidCell(neighborCell.x, neighborCell.y)
                && serverWorld.TryGetValue(MakeKey(location, floor, neighborCell.x, neighborCell.y), out ServerWorldObject neighbor)
                && neighbor.Kind == StairsKind
                && IsServerStairEndpointEdge(ParseServerConstructionRotation(neighbor.Note), neighborEdge);
        }

        private float ResolveServerWalkSurfaceHeight(int location, Vector3 worldPosition, int floor)
        {
            Vector2Int cell = ServerWorldToCell(worldPosition);
            if (!serverWorld.TryGetValue(MakeKey(location, 0, cell.x, cell.y), out ServerWorldObject placed)
                || placed.Kind != StairsKind)
            {
                return PawnGroundYOffset + Mathf.Clamp(floor, 0, 1) * 1.2f;
            }

            int rotation = ParseServerConstructionRotation(placed.Note);
            Vector3 offset = worldPosition - ServerCellToWorld(cell);
            Vector3 stairLocal = Quaternion.Euler(0f, -rotation * 90f, 0f) * offset;
            return PawnGroundYOffset + Mathf.InverseLerp(-0.5f, 0.5f, stairLocal.z) * 1.2f;
        }

        private static bool ServerNoteHasWall(string note, int edge)
        {
            if (string.IsNullOrEmpty(note))
                return false;

            string marker = edge switch
            {
                0 => "edge0=wall",
                1 => "edge1=wall",
                2 => "edge2=wall",
                _ => "edge3=wall"
            };
            return note.IndexOf(marker, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static int ParseServerConstructionRotation(string note)
        {
            if (string.IsNullOrEmpty(note))
                return 0;
            if (note.IndexOf("rotation=1", StringComparison.OrdinalIgnoreCase) >= 0)
                return 1;
            if (note.IndexOf("rotation=2", StringComparison.OrdinalIgnoreCase) >= 0)
                return 2;
            return note.IndexOf("rotation=3", StringComparison.OrdinalIgnoreCase) >= 0 ? 3 : 0;
        }

        private static bool IsServerStairEndpointEdge(int rotation, int edge)
        {
            return edge == rotation || edge == (rotation + 2) % 4;
        }

        private static Vector2Int ServerWorldToCell(Vector3 world)
        {
            float half = GridSize * CellSize * 0.5f;
            return ClampServerCell(new Vector2Int(
                Mathf.FloorToInt((world.x + half) / CellSize),
                Mathf.FloorToInt((world.z + half) / CellSize)));
        }

        private static Vector3 ServerCellToWorld(Vector2Int cell)
        {
            float half = GridSize * CellSize * 0.5f;
            return new Vector3(
                -half + (cell.x + 0.5f) * CellSize,
                0f,
                -half + (cell.y + 0.5f) * CellSize);
        }

        private static Vector3 ClampServerPawnPosition(Vector3 position)
        {
            float half = GridSize * CellSize * 0.5f;
            position.x = Mathf.Clamp(position.x, -half + 0.5f, half - 0.5f);
            position.z = Mathf.Clamp(position.z, -half + 0.5f, half - 0.5f);
            position.y = PawnGroundYOffset;
            return position;
        }

        private static int CountLegacyObjects(LegacyWorldSave legacy)
        {
            if (legacy == null || legacy.locations == null)
                return 0;

            int count = 0;
            for (int i = 0; i < legacy.locations.Count; i++)
            {
                LegacyLocationSave location = legacy.locations[i];
                if (location?.objects != null)
                    count += location.objects.Count;
            }

            return count;
        }

        private static bool TryParseLocation(string value, out int location)
        {
            switch ((value ?? string.Empty).Trim())
            {
                case "FirstSoil":
                    location = 0;
                    return true;
                case "ReturnYard":
                    location = 1;
                    return true;
                case "CityGate":
                    location = 2;
                    return true;
                case "CityCenter":
                    location = 3;
                    return true;
                default:
                    location = 0;
                    return false;
            }
        }

        private static bool TryParseKind(string value, out int kind)
        {
            switch ((value ?? string.Empty).Trim())
            {
                case "Wall":
                    kind = 0;
                    return true;
                case "Road":
                    kind = 1;
                    return true;
                case "Sign":
                    kind = 2;
                    return true;
                case "Repair":
                    kind = 3;
                    return true;
                case "BuildPlot":
                    kind = 4;
                    return true;
                case "SleepingBag":
                    kind = 5;
                    return true;
                case "Tent":
                    kind = 6;
                    return true;
                case "BerryBush":
                    kind = 7;
                    return true;
                case "CommunityStorage":
                    kind = 8;
                    return true;
                case "SlumTradeCenter":
                    kind = 9;
                    return true;
                case "StoneQuarry":
                    kind = 10;
                    return true;
                case "Sawmill":
                    kind = 11;
                    return true;
                case "Tree":
                    kind = TreeKind;
                    return true;
                case "SmallHouse":
                    kind = SmallHouseKind;
                    return true;
                case "StoneTower":
                    kind = StoneTowerKind;
                    return true;
                case "StoneKeep":
                    kind = StoneKeepKind;
                    return true;
                case "Castle":
                    kind = CastleKind;
                    return true;
                case "Foundation":
                    kind = FoundationKind;
                    return true;
                case "Floor":
                    kind = FloorKind;
                    return true;
                case "Door":
                    kind = DoorKind;
                    return true;
                case "Passage":
                    kind = PassageKind;
                    return true;
                case "Stairs":
                    kind = StairsKind;
                    return true;
                default:
                    kind = 0;
                    return false;
            }
        }

        private void EnsureServerSlumsResourceWorksites()
        {
            int entranceY = GridSize - 14;
            int spawned = 0;
            spawned += EnsureServerDefaultObjectNear(
                SlumsLocation,
                StoneQuarryKind,
                new Vector2Int(GridSize / 2 - 18, entranceY),
                "Slums visible stone quarry: mine stone.",
                searchLeft: true);
            spawned += EnsureServerDefaultObjectNear(
                SlumsLocation,
                SawmillKind,
                new Vector2Int(GridSize / 2 + 12, entranceY),
                "Slums visible sawmill: gather wood.",
                searchLeft: false);
            spawned += EnsureServerDefaultObjectNear(
                SlumsLocation,
                SignKind,
                new Vector2Int(GridSize / 2 - 18, entranceY - 9),
                "Stone quarry: use to mine stone.",
                searchLeft: true);
            spawned += EnsureServerDefaultObjectNear(
                SlumsLocation,
                SignKind,
                new Vector2Int(GridSize / 2 + 12, entranceY - 9),
                "Sawmill: use to gather wood.",
                searchLeft: false);

            if (spawned <= 0)
                return;

            revision++;
            ScheduleServerWorldSave();
            SymbiozRuntimeLog.Write("NET", $"Dedicated slums resource worksites seeded. spawned={spawned}");
        }

        private int EnsureServerDefaultObjectNear(int location, int kind, Vector2Int preferredCell, string note, bool searchLeft)
        {
            if (HasServerObjectKind(location, kind, note))
                return 0;

            if (!TryFindServerDefaultObjectCell(location, preferredCell, kind, searchLeft, out Vector2Int cell))
                return 0;

            serverWorld[MakeKey(location, 0, cell.x, cell.y)] = new ServerWorldObject(location, 0, cell.x, cell.y, kind, note ?? string.Empty);
            return 1;
        }

        private bool HasServerObjectKind(int location, int kind, string note)
        {
            foreach (ServerWorldObject value in serverWorld.Values)
            {
                if (value.Location != location || value.Kind != kind)
                    continue;

                bool exactNoteDefault = kind == SignKind || kind == StoneQuarryKind || kind == SawmillKind;
                if (!exactNoteDefault || string.Equals(value.Note ?? string.Empty, note ?? string.Empty, StringComparison.Ordinal))
                    return true;
            }

            return false;
        }

        private bool TryFindServerDefaultObjectCell(int location, Vector2Int preferredCell, int kind, bool searchLeft, out Vector2Int cell)
        {
            preferredCell = ClampServerCell(preferredCell);
            if (IsServerObjectFootprintFree(location, preferredCell, kind))
            {
                cell = preferredCell;
                return true;
            }

            int direction = searchLeft ? -1 : 1;
            for (int radius = 1; radius <= 36; radius++)
            {
                for (int y = -radius; y <= radius; y++)
                {
                    Vector2Int candidate = ClampServerCell(preferredCell + new Vector2Int(direction * radius, y));
                    if (IsServerObjectFootprintFree(location, candidate, kind))
                    {
                        cell = candidate;
                        return true;
                    }
                }
            }

            cell = Vector2Int.zero;
            return false;
        }

        private bool IsServerObjectFootprintFree(int location, Vector2Int anchor, int kind, int ignoredKey = int.MinValue)
        {
            return IsServerObjectFootprintFree(location, 0, anchor, kind, ignoredKey);
        }

        private bool IsServerObjectFootprintFree(int location, int floor, Vector2Int anchor, int kind, int ignoredKey = int.MinValue)
        {
            Vector2Int size = GetServerFootprint(kind);
            for (int x = 0; x < size.x; x++)
            {
                for (int y = 0; y < size.y; y++)
                {
                    Vector2Int cell = new Vector2Int(anchor.x + x, anchor.y + y);
                    if (!IsValidCell(cell.x, cell.y) || IsServerPortalReservedCell(location, cell))
                        return false;

                    foreach (ServerWorldObject value in serverWorld.Values)
                    {
                        if (MakeKey(value.Location, value.Floor, value.X, value.Y) == ignoredKey)
                            continue;

                        if (value.Location == location
                            && value.Floor == floor
                            && CellInsideServerFootprint(cell, new Vector2Int(value.X, value.Y), value.Kind))
                            return false;
                    }
                }
            }

            return true;
        }

        private void EnsureServerMateriaTrees()
        {
            for (int location = 0; location < LocationCount; location++)
                EnsureServerMateriaTreesForLocation(location);
        }

        private void EnsureServerMateriaTreesForLocation(int location)
        {
            if (location < 0 || location >= LocationCount)
                return;

            int removed = CleanupInvalidServerTrees(location);
            int spawned = 0;
            Vector2Int spawnCell = GetServerSpawnCell(location);
            int visible = CountServerTreesNear(location, spawnCell, ServerVisibleTreeRadiusCells);
            while (visible + spawned < ServerVisibleTreeMinimumPerLocation
                && TryFindServerTreeCellNear(location, spawnCell, ServerVisibleTreeRadiusCells, spawned, out Vector2Int visibleCell))
            {
                AddServerTree(location, visibleCell, spawned);
                spawned++;
            }

            int total = CountServerTrees(location);
            while (total + spawned < ServerTreeMinimumPerLocation
                && TryFindServerTreeCell(location, total + spawned, out Vector2Int cell))
            {
                AddServerTree(location, cell, total + spawned);
                spawned++;
            }

            if (spawned <= 0 && removed <= 0)
                return;

            revision++;
            ScheduleServerWorldSave();
            SymbiozRuntimeLog.Write("NET", $"Dedicated materia trees seeded. location={location} spawned={spawned} removedInvalidTrees={removed} total={CountServerTrees(location)} visible={CountServerTreesNear(location, spawnCell, ServerVisibleTreeRadiusCells)}");
        }

        private int CleanupInvalidServerTrees(int location)
        {
            List<int> removeKeys = null;
            foreach (KeyValuePair<int, ServerWorldObject> pair in serverWorld)
            {
                ServerWorldObject value = pair.Value;
                if (value.Location != location || value.Kind != TreeKind)
                    continue;

                if (IsServerTreeSpawnCellInsideBounds(new Vector2Int(value.X, value.Y)))
                    continue;

                removeKeys ??= new List<int>();
                removeKeys.Add(pair.Key);
            }

            if (removeKeys == null)
                return 0;

            for (int i = 0; i < removeKeys.Count; i++)
                serverWorld.Remove(removeKeys[i]);

            return removeKeys.Count;
        }

        private void AddServerTree(int location, Vector2Int cell, int seed)
        {
            int variant = Mathf.Abs((location * 37 + cell.x * 11 + cell.y * 17 + seed) % TreeVariantCount);
            string note = $"tree={variant};wood={TreeWoodYield}";
            serverWorld[MakeKey(location, 0, cell.x, cell.y)] = new ServerWorldObject(location, 0, cell.x, cell.y, TreeKind, note);
        }

        private int CountServerTrees(int location)
        {
            int count = 0;
            foreach (ServerWorldObject value in serverWorld.Values)
            {
                if (value.Location == location
                    && value.Kind == TreeKind
                    && ParseServerTreeWood(value.Note) > 0
                    && IsServerTreeSpawnCellInsideBounds(new Vector2Int(value.X, value.Y)))
                {
                    count++;
                }
            }

            return count;
        }

        private int CountServerTreesNear(int location, Vector2Int origin, int radiusCells)
        {
            int count = 0;
            int sqrRadius = radiusCells * radiusCells;
            foreach (ServerWorldObject value in serverWorld.Values)
            {
                if (value.Location != location || value.Kind != TreeKind || ParseServerTreeWood(value.Note) <= 0)
                    continue;

                if (!IsServerTreeSpawnCellInsideBounds(new Vector2Int(value.X, value.Y)))
                    continue;

                Vector2Int delta = new Vector2Int(value.X, value.Y) - origin;
                if (delta.sqrMagnitude <= sqrRadius)
                    count++;
            }

            return count;
        }

        private static int ParseServerTreeWood(string note)
        {
            if (string.IsNullOrWhiteSpace(note))
                return TreeWoodYield;

            string[] parts = note.Split(';');
            for (int i = 0; i < parts.Length; i++)
            {
                string[] pair = parts[i].Split('=');
                if (pair.Length == 2
                    && string.Equals(pair[0].Trim(), "wood", StringComparison.OrdinalIgnoreCase)
                    && int.TryParse(pair[1].Trim(), out int wood))
                {
                    return Mathf.Max(0, wood);
                }
            }

            return TreeWoodYield;
        }

        private bool TryFindServerTreeCell(int location, int seed, out Vector2Int cell)
        {
            int startX = Mathf.Abs(53 + location * 41 + seed * 17) % GridSize;
            int startY = Mathf.Abs(97 + location * 29 + seed * 31) % GridSize;
            for (int attempt = 0; attempt < GridSize; attempt++)
            {
                int x = (startX + attempt * 37) % GridSize;
                int y = (startY + attempt * 61) % GridSize;
                cell = new Vector2Int(x, y);
                if (IsServerTreeCellFree(location, cell))
                    return true;
            }

            cell = Vector2Int.zero;
            return false;
        }

        private bool TryFindServerTreeCellNear(int location, Vector2Int origin, int radiusCells, int seed, out Vector2Int cell)
        {
            for (int attempt = 0; attempt < 360; attempt++)
            {
                int ring = 5 + ((attempt + seed) % Mathf.Max(1, radiusCells - 4));
                int side = attempt % 4;
                int offset = ((attempt * 7 + seed * 3) % (ring * 2 + 1)) - ring;
                int x = origin.x;
                int y = origin.y;
                switch (side)
                {
                    case 0:
                        x += offset;
                        y += ring;
                        break;
                    case 1:
                        x += ring;
                        y += offset;
                        break;
                    case 2:
                        x += offset;
                        y -= ring;
                        break;
                    default:
                        x -= ring;
                        y += offset;
                        break;
                }

                cell = new Vector2Int(x, y);
                if (!IsServerTreeSpawnCellInsideBounds(cell))
                    continue;

                if ((cell - origin).sqrMagnitude > radiusCells * radiusCells)
                    continue;

                if (IsServerTreeCellFree(location, cell))
                    return true;
            }

            cell = Vector2Int.zero;
            return false;
        }

        private bool IsServerTreeCellFree(int location, Vector2Int cell)
        {
            if (!IsServerTreeSpawnCellInsideBounds(cell) || IsServerPortalReservedCell(location, cell))
                return false;

            foreach (ServerWorldObject value in serverWorld.Values)
            {
                if (value.Location != location)
                    continue;

                if (CellInsideServerFootprint(cell, new Vector2Int(value.X, value.Y), value.Kind))
                    return false;
            }

            return true;
        }

        private static bool IsServerTreeSpawnCellInsideBounds(Vector2Int cell)
        {
            return cell.x >= ServerTreeEdgeMarginCells
                && cell.y >= ServerTreeEdgeMarginCells
                && cell.x < GridSize - ServerTreeEdgeMarginCells
                && cell.y < GridSize - ServerTreeEdgeMarginCells;
        }

        private static bool CellInsideServerFootprint(Vector2Int cell, Vector2Int anchor, int kind)
        {
            Vector2Int size = GetServerFootprint(kind);
            return cell.x >= anchor.x
                && cell.y >= anchor.y
                && cell.x < anchor.x + size.x
                && cell.y < anchor.y + size.y;
        }

        private static Vector2Int GetServerFootprint(int kind)
        {
            switch (kind)
            {
                case 8:
                case 9:
                    return new Vector2Int(6, 4);
                case 10:
                case 11:
                    return new Vector2Int(7, 7);
                case SmallHouseKind:
                    return new Vector2Int(7, 7);
                case StoneTowerKind:
                    return new Vector2Int(9, 9);
                case StoneKeepKind:
                    return new Vector2Int(14, 14);
                case CastleKind:
                    return new Vector2Int(19, 19);
                default:
                    return Vector2Int.one;
            }
        }

        private static bool IsServerPortalReservedCell(int location, Vector2Int cell)
        {
            Vector2Int north = new Vector2Int(GridSize / 2, GridSize - 1);
            Vector2Int south = new Vector2Int(GridSize / 2, 0);
            if (location == 2 && IsNearDoor(cell, south))
                return true;
            if ((location == 0 || location == 1 || location == 2) && IsNearDoor(cell, north))
                return true;
            if (location == 3 && IsNearDoor(cell, south))
                return true;
            return false;
        }

        private static bool IsNearDoor(Vector2Int cell, Vector2Int center)
        {
            return Mathf.Abs(cell.x - center.x) <= 2 && Mathf.Abs(cell.y - center.y) <= 1;
        }

        private static Vector2Int GetServerSpawnCell(int location)
        {
            Vector2Int north = new Vector2Int(GridSize / 2, GridSize - 1);
            Vector2Int south = new Vector2Int(GridSize / 2, 0);
            return location == 0 || location == 1
                ? ClampServerCell(north + Vector2Int.down * 18)
                : ClampServerCell(south + Vector2Int.up * 18);
        }

        private static Vector2Int ClampServerCell(Vector2Int cell)
        {
            return new Vector2Int(
                Mathf.Clamp(cell.x, 0, GridSize - 1),
                Mathf.Clamp(cell.y, 0, GridSize - 1));
        }

        private readonly struct ServerWorldObject
        {
            public readonly int Location;
            public readonly int Floor;
            public readonly int X;
            public readonly int Y;
            public readonly int Kind;
            public readonly string Note;

            public ServerWorldObject(int location, int floor, int x, int y, int kind, string note)
            {
                Location = location;
                Floor = floor;
                X = x;
                Y = y;
                Kind = kind;
                Note = note;
            }
        }

        [Serializable]
        private sealed class ServerWorldSave
        {
            public int Version;
            public int Revision;
            public List<ServerWorldObjectSave> Objects = new List<ServerWorldObjectSave>();
        }

        [Serializable]
        private sealed class ServerWorldObjectSave
        {
            public int Location;
            public int Floor;
            public int X;
            public int Y;
            public int Kind;
            public string Note;
        }

        [Serializable]
        private sealed class LegacyWorldSave
        {
            public int version;
            public string currentLocation;
            public List<LegacyLocationSave> locations;
        }

        [Serializable]
        private sealed class LegacyLocationSave
        {
            public string id;
            public List<LegacyObjectSave> objects;
        }

        [Serializable]
        private sealed class LegacyObjectSave
        {
            public int x;
            public int y;
            public string kind;
            public string note;
        }
    }
}
