using System;
using System.Collections.Generic;
using FishNet.Broadcast;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using MahjongGame.Multiplayer;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    public struct DLWPlayerMotionBroadcast : IBroadcast
    {
        public string PublicPlayerId;
        public string Nickname;
        public string DynastyName;
        public string SceneName;
        public string LocationId;
        public string ShipDefinitionId;
        public float X;
        public float Y;
        public float VelocityX;
        public float VelocityY;
        public float Facing;
        public uint Sequence;
    }

    public struct DLWPlayerMotionNetState
    {
        public int ClientId;
        public string PublicPlayerId;
        public string Nickname;
        public string DynastyName;
        public string SceneName;
        public string LocationId;
        public string ShipDefinitionId;
        public float X;
        public float Y;
        public float VelocityX;
        public float VelocityY;
        public float Facing;
        public uint Sequence;
    }

    public struct DLWPlayerMotionSnapshotBroadcast : IBroadcast
    {
        public uint ServerTick;
        public DLWPlayerMotionNetState[] Players;
    }

    /// <summary>
    /// Scene-agnostic FishNet motion channel for every Dynasty Legacy orbital location.
    /// Persistence and economy remain on the authenticated HTTP/PostgreSQL layer; this
    /// channel carries only high-frequency transient motion within the current location.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DLWFishNetWorldRuntime : MonoBehaviour
    {
        private const float ClientSendInterval = 1f / 30f;
        private const float ServerBroadcastInterval = 1f / 20f;
        private const float StateTimeoutSeconds = 4f;
        private const float ClientVisualTimeoutSeconds = 2f;
        private const float MaximumReportedSpeed = 1400f;
        private const float MaximumValidatedSpeed = 1250f;
        private const int MaximumStringLength = 80;

        private sealed class ServerPlayerState
        {
            internal DLWPlayerMotionNetState State;
            internal Vector2 Position;
            internal double LastReceiveAt;
        }

        private readonly Dictionary<int, ServerPlayerState> serverPlayers =
            new Dictionary<int, ServerPlayerState>();
        private readonly Dictionary<string, double> clientLastSeen =
            new Dictionary<string, double>(StringComparer.Ordinal);
        private readonly List<string> staleClientPlayers = new List<string>();
        private readonly List<int> staleServerPlayers = new List<int>();
        private readonly Dictionary<string, List<DLWPlayerMotionNetState>> statesByLocation =
            new Dictionary<string, List<DLWPlayerMotionNetState>>(StringComparer.Ordinal);

        private NetworkManager networkManager;
        private bool registeredClient;
        private bool registeredServer;
        private double nextClientSendAt;
        private double nextServerBroadcastAt;
        private uint clientSequence;
        private uint serverTick;
        private static double lastClientSnapshotAt = -999;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        private uint lastTimingServerTick;
        private bool hasTimingServerTick;
        private double lastTimingSnapshotAt;
#endif

        internal static bool HasFreshMotionSnapshot =>
            Time.unscaledTimeAsDouble - lastClientSnapshotAt <= 1.25;

        private void Update()
        {
            ResolveNetworkManager();
            RegisterIfReady();

            // Float timestamps lose sub-frame precision on long-running servers.
            double now = Time.unscaledTimeAsDouble;
            if (registeredClient && now >= nextClientSendAt)
            {
                nextClientSendAt = now + ClientSendInterval;
                SendLocalMotion();
            }

            if (registeredServer && now >= nextServerBroadcastAt)
            {
                double nextDeadline = nextServerBroadcastAt + ServerBroadcastInterval;
                nextServerBroadcastAt = nextDeadline > now ? nextDeadline : now + ServerBroadcastInterval;
                BroadcastLocationSnapshots(now);
            }

            CleanupClientVisuals(now);
        }

        private void OnDestroy()
        {
            if (registeredClient && networkManager != null && networkManager.ClientManager != null)
            {
                networkManager.ClientManager.UnregisterBroadcast<DLWPlayerMotionSnapshotBroadcast>(
                    OnClientMotionSnapshot);
            }

            if (registeredServer && networkManager != null && networkManager.ServerManager != null)
            {
                networkManager.ServerManager.UnregisterBroadcast<DLWPlayerMotionBroadcast>(
                    OnServerPlayerMotion);
            }

            foreach (string playerId in clientLastSeen.Keys)
                DLWOnlineWorldRuntime.RemoveFishNetRemotePlayer(playerId);
            clientLastSeen.Clear();
            serverPlayers.Clear();
            registeredClient = false;
            registeredServer = false;
            lastClientSnapshotAt = -999f;
        }

        private void ResolveNetworkManager()
        {
            if (networkManager != null)
                return;
            if (RealtimeNetworkBootstrap.I != null)
                networkManager = RealtimeNetworkBootstrap.I.NetworkManager;
            if (networkManager == null)
                networkManager = GetComponent<NetworkManager>();
        }

        private void RegisterIfReady()
        {
            if (networkManager == null)
                return;

            if (!registeredClient && networkManager.ClientManager != null &&
                networkManager.ClientManager.Started)
            {
                networkManager.ClientManager.RegisterBroadcast<DLWPlayerMotionSnapshotBroadcast>(
                    OnClientMotionSnapshot);
                registeredClient = true;
                nextClientSendAt = 0f;
                Debug.Log("[DLWFishNet] Global Dynasty motion channel registered on client.");
            }

            if (!registeredServer && networkManager.ServerManager != null &&
                networkManager.ServerManager.Started)
            {
                networkManager.ServerManager.RegisterBroadcast<DLWPlayerMotionBroadcast>(
                    OnServerPlayerMotion, false);
                registeredServer = true;
                nextServerBroadcastAt = 0f;
                Debug.Log("[DLWFishNet] Global Dynasty motion channel registered on server.");
            }
        }

        private void SendLocalMotion()
        {
            if (networkManager == null || networkManager.ClientManager == null ||
                !networkManager.ClientManager.Started)
                return;

            if (!DLWOnlineWorldRuntime.TryCaptureFishNetMotion(out string publicPlayerId,
                    out string nickname, out string dynastyName, out string sceneName,
                    out string locationId, out string shipDefinitionId, out Vector2 position,
                    out Vector2 velocity, out float facing))
                return;

            networkManager.ClientManager.Broadcast(new DLWPlayerMotionBroadcast
            {
                PublicPlayerId = Limit(publicPlayerId),
                Nickname = Limit(nickname),
                DynastyName = Limit(dynastyName),
                SceneName = Limit(sceneName),
                LocationId = Limit(locationId),
                ShipDefinitionId = Limit(shipDefinitionId),
                X = Mathf.Clamp(position.x, -CoordinateBounds(sceneName).x, CoordinateBounds(sceneName).x),
                Y = Mathf.Clamp(position.y, -CoordinateBounds(sceneName).y, CoordinateBounds(sceneName).y),
                VelocityX = Mathf.Clamp(velocity.x, -MaximumReportedSpeed, MaximumReportedSpeed),
                VelocityY = Mathf.Clamp(velocity.y, -MaximumReportedSpeed, MaximumReportedSpeed),
                Facing = Mathf.Repeat(facing, 360f),
                Sequence = ++clientSequence
            }, Channel.Unreliable);
        }

        private void OnServerPlayerMotion(NetworkConnection connection, DLWPlayerMotionBroadcast message)
        {
            if (connection == null || !connection.IsActive ||
                !IsDynastyLocationScene(message.SceneName) ||
                string.IsNullOrWhiteSpace(message.LocationId) ||
                !IsFinite(message.X) || !IsFinite(message.Y) ||
                !IsFinite(message.VelocityX) || !IsFinite(message.VelocityY) ||
                !IsFinite(message.Facing))
                return;

            double now = Time.unscaledTimeAsDouble;
            Vector2 bounds = CoordinateBounds(message.SceneName);
            Vector2 requestedPosition = new Vector2(
                Mathf.Clamp(message.X, -bounds.x, bounds.x),
                Mathf.Clamp(message.Y, -bounds.y, bounds.y));
            Vector2 requestedVelocity = Vector2.ClampMagnitude(
                new Vector2(message.VelocityX, message.VelocityY), MaximumReportedSpeed);

            bool existing = serverPlayers.TryGetValue(connection.ClientId, out ServerPlayerState player);
            if (!existing)
                player = new ServerPlayerState { Position = requestedPosition, LastReceiveAt = now };

            bool changedLocation = !existing ||
                !string.Equals(player.State.LocationId, message.LocationId, StringComparison.Ordinal) ||
                !string.Equals(player.State.SceneName, message.SceneName, StringComparison.Ordinal);
            if (!changedLocation)
            {
                float elapsed = Mathf.Clamp((float)(now - player.LastReceiveAt), ClientSendInterval, 0.5f);
                float maximumTravel = Mathf.Max(150f, MaximumValidatedSpeed * elapsed * 1.35f);
                Vector2 delta = requestedPosition - player.Position;
                if (delta.magnitude > maximumTravel)
                    requestedPosition = player.Position + delta.normalized * maximumTravel;
            }

            player.Position = requestedPosition;
            player.LastReceiveAt = now;
            player.State = new DLWPlayerMotionNetState
            {
                ClientId = connection.ClientId,
                PublicPlayerId = Limit(message.PublicPlayerId),
                Nickname = Limit(message.Nickname),
                DynastyName = Limit(message.DynastyName),
                SceneName = Limit(message.SceneName),
                LocationId = Limit(message.LocationId),
                ShipDefinitionId = Limit(message.ShipDefinitionId),
                X = requestedPosition.x,
                Y = requestedPosition.y,
                VelocityX = requestedVelocity.x,
                VelocityY = requestedVelocity.y,
                Facing = Mathf.Repeat(message.Facing, 360f),
                Sequence = message.Sequence
            };
            serverPlayers[connection.ClientId] = player;
        }

        private static Vector2 CoordinateBounds(string sceneName)
        {
            if (DLWOuterSectorCatalog.TryGet(sceneName, out _) ||
                sceneName == DynastyDistrictCatalog.AntNestScene)
                return DLWOuterSectorCatalog.WorldHalfSize;
            if (DLWElementProcessingComplexCatalog.IsExpandedScene(sceneName))
                return DLWElementProcessingComplexCatalog.ExpandedWorldHalfSize;
            return DLWOrbitalSceneLayout.WorldHalfSize;
        }

        private void BroadcastLocationSnapshots(double now)
        {
            if (networkManager == null || networkManager.ServerManager == null ||
                !networkManager.ServerManager.Started)
                return;

            RemoveStaleServerPlayers(now);
            statesByLocation.Clear();
            foreach (ServerPlayerState player in serverPlayers.Values)
            {
                if (now - player.LastReceiveAt > StateTimeoutSeconds)
                    continue;
                string key = MakeLocationKey(player.State.SceneName, player.State.LocationId);
                if (!statesByLocation.TryGetValue(key, out List<DLWPlayerMotionNetState> states))
                {
                    states = new List<DLWPlayerMotionNetState>();
                    statesByLocation.Add(key, states);
                }
                states.Add(player.State);
            }

            serverTick++;
            foreach (KeyValuePair<int, NetworkConnection> pair in networkManager.ServerManager.Clients)
            {
                NetworkConnection connection = pair.Value;
                if (connection == null || !connection.IsActive ||
                    !serverPlayers.TryGetValue(pair.Key, out ServerPlayerState receiver))
                    continue;
                string key = MakeLocationKey(receiver.State.SceneName, receiver.State.LocationId);
                if (!statesByLocation.TryGetValue(key, out List<DLWPlayerMotionNetState> states))
                    states = null;
                networkManager.ServerManager.Broadcast(connection, new DLWPlayerMotionSnapshotBroadcast
                {
                    ServerTick = serverTick,
                    Players = states != null ? states.ToArray() : Array.Empty<DLWPlayerMotionNetState>()
                }, false, Channel.Unreliable, forceNewBuffer: true);
            }
        }

        private void OnClientMotionSnapshot(DLWPlayerMotionSnapshotBroadcast snapshot)
        {
            if (!DLWOnlineWorldRuntime.HasBoundRealtimeLocation)
            {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                hasTimingServerTick = false;
#endif
                return;
            }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (global::Dynasty.Legacy.DLWRequestTimingDiagnostics.Enabled)
            {
                uint delta = unchecked(snapshot.ServerTick - lastTimingServerTick);
                double timingNow = Time.realtimeSinceStartupAsDouble;
                if (hasTimingServerTick && delta > 0 && delta < int.MaxValue)
                {
                    global::Dynasty.Legacy.DLWRequestTimingDiagnostics.RecordSnapshot(
                        delta - 1, (float)((timingNow - lastTimingSnapshotAt) * 1000),
                        networkManager?.TimeManager?.RoundTripTime ?? -1);
                }
                if (!hasTimingServerTick || (delta > 0 && delta < int.MaxValue))
                {
                    lastTimingServerTick = snapshot.ServerTick;
                    lastTimingSnapshotAt = timingNow;
                    hasTimingServerTick = true;
                }
            }
#endif
            lastClientSnapshotAt = Time.unscaledTimeAsDouble;
            DLWPlayerMotionNetState[] players = snapshot.Players ?? Array.Empty<DLWPlayerMotionNetState>();
            for (int i = 0; i < players.Length; i++)
            {
                DLWPlayerMotionNetState player = players[i];
                if (!DLWOnlineWorldRuntime.IsCurrentFishNetLocation(player.SceneName, player.LocationId))
                    continue;
                string playerId = string.IsNullOrWhiteSpace(player.PublicPlayerId)
                    ? "fishnet-" + player.ClientId
                    : player.PublicPlayerId;
                if (DLWOnlineWorldRuntime.IsLocalFishNetPlayer(playerId))
                    continue;
                clientLastSeen[playerId] = Time.unscaledTimeAsDouble;
                DLWOnlineWorldRuntime.ApplyFishNetRemotePlayer(playerId, player.Nickname,
                    player.DynastyName, player.ShipDefinitionId,
                    new Vector2(player.X, player.Y),
                    new Vector2(player.VelocityX, player.VelocityY),
                    player.Facing, player.Sequence);
            }
        }

        private void CleanupClientVisuals(double now)
        {
            if (clientLastSeen.Count == 0)
                return;
            staleClientPlayers.Clear();
            foreach (KeyValuePair<string, double> pair in clientLastSeen)
            {
                if (now - pair.Value > ClientVisualTimeoutSeconds)
                    staleClientPlayers.Add(pair.Key);
            }
            for (int i = 0; i < staleClientPlayers.Count; i++)
            {
                string playerId = staleClientPlayers[i];
                clientLastSeen.Remove(playerId);
                DLWOnlineWorldRuntime.RemoveFishNetRemotePlayer(playerId);
            }
        }

        private void RemoveStaleServerPlayers(double now)
        {
            staleServerPlayers.Clear();
            foreach (KeyValuePair<int, ServerPlayerState> pair in serverPlayers)
            {
                bool disconnected = networkManager == null || networkManager.ServerManager == null ||
                    !networkManager.ServerManager.Clients.ContainsKey(pair.Key);
                if (disconnected || now - pair.Value.LastReceiveAt > StateTimeoutSeconds)
                    staleServerPlayers.Add(pair.Key);
            }
            for (int i = 0; i < staleServerPlayers.Count; i++)
                serverPlayers.Remove(staleServerPlayers[i]);
        }

        private static bool IsDynastyLocationScene(string sceneName)
        {
            return !string.IsNullOrWhiteSpace(sceneName) &&
                sceneName.StartsWith("DLW_", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static string MakeLocationKey(string sceneName, string locationId)
        {
            return (sceneName ?? string.Empty) + "\n" + (locationId ?? string.Empty);
        }

        private static string Limit(string value)
        {
            string normalized = value ?? string.Empty;
            return normalized.Length <= MaximumStringLength
                ? normalized
                : normalized.Substring(0, MaximumStringLength);
        }
    }
}
