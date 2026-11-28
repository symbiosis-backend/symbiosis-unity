using System;
using System.Collections;
using FishNet.Broadcast;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using MahjongGame.Multiplayer;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

namespace MahjongGame.Cosmic
{
    public struct DLWWastelandSnapshotRequestBroadcast : IBroadcast
    {
        public long LastRevision;
    }

    public struct DLWWastelandUnitNetState
    {
        public int CombatEntityId;
        public string Archetype;
        public float X;
        public float Y;
        public float VelocityX;
        public float VelocityY;
        public float Angle;
        public string AiState;
        public float Health;
        public float MaximumHealth;
        public long Revision;
    }

    public struct DLWWastelandProjectileNetState
    {
        public string EntityId;
        public float X;
        public float Y;
        public float VelocityX;
        public float VelocityY;
        public float Angle;
        public long Revision;
    }

    public struct DLWWastelandSnapshotBroadcast : IBroadcast
    {
        public long Revision;
        public DLWWastelandUnitNetState[] Units;
        public DLWWastelandProjectileNetState[] Projectiles;
    }

    /// <summary>
    /// FishNet transport bridge for the first Dynasty realtime migration stage.
    /// Node/Postgres remains authoritative for persistence while the dedicated
    /// FishNet process relays compact Wasteland NPC snapshots over UDP.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DLWFishNetWastelandRuntime : MonoBehaviour
    {
        private const string WastelandSceneName = "DLW_Wasteland";
        private const string DefaultSnapshotUrl =
            "https://dlsymbiosis.com/dynasty/world/realtime/wasteland";
        private const string SnapshotUrlArg = "-dynasty-realtime-source";
        private const float ServerPollInterval = 0.1f;
        private const float FreshSnapshotSeconds = 1.25f;

        [Serializable]
        private sealed class SnapshotResponse
        {
            public bool success;
            public long revision;
            public UnitResponse[] units;
            public ProjectileResponse[] projectiles;
        }

        [Serializable]
        private sealed class UnitResponse
        {
            public int combatEntityId;
            public string archetype;
            public float x;
            public float y;
            public float velocityX;
            public float velocityY;
            public float angle;
            public string aiState;
            public float health;
            public float maximumHealth;
            public long revision;
        }

        [Serializable]
        private sealed class ProjectileResponse
        {
            public string entityId;
            public float x;
            public float y;
            public float velocityX;
            public float velocityY;
            public float angle;
            public long revision;
        }

        private NetworkManager networkManager;
        private bool registeredClient;
        private bool registeredServer;
        private bool serverRequestInFlight;
        private float nextServerPollAt;
        private long appliedClientRevision;
        private bool clientSnapshotConfirmed;
        private DLWWastelandSnapshotBroadcast latestServerSnapshot;
        private bool hasServerSnapshot;
        private static float lastClientSnapshotAt = -999f;

        internal static bool HasFreshSnapshot =>
            string.Equals(SceneManager.GetActiveScene().name, WastelandSceneName,
                StringComparison.OrdinalIgnoreCase) &&
            Time.unscaledTime - lastClientSnapshotAt <= FreshSnapshotSeconds;

        private void Update()
        {
            ResolveNetworkManager();
            RegisterIfReady();
            if (registeredServer && !serverRequestInFlight && Time.unscaledTime >= nextServerPollAt)
            {
                nextServerPollAt = Time.unscaledTime + ServerPollInterval;
                StartCoroutine(PollAuthoritativeSnapshot());
            }
        }

        private void OnDestroy()
        {
            if (registeredClient && networkManager != null && networkManager.ClientManager != null)
            {
                networkManager.ClientManager.UnregisterBroadcast<DLWWastelandSnapshotBroadcast>(
                    OnClientSnapshot);
            }
            if (registeredServer && networkManager != null && networkManager.ServerManager != null)
            {
                networkManager.ServerManager.UnregisterBroadcast<DLWWastelandSnapshotRequestBroadcast>(
                    OnServerSnapshotRequest);
            }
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

            if (!registeredServer && networkManager.ServerManager != null &&
                networkManager.ServerManager.Started)
            {
                networkManager.ServerManager.RegisterBroadcast<DLWWastelandSnapshotRequestBroadcast>(
                    OnServerSnapshotRequest, false);
                registeredServer = true;
                nextServerPollAt = 0f;
                Debug.Log("[DLWFishNet] Wasteland authoritative relay registered on server.");
            }

            if (!registeredClient && networkManager.ClientManager != null &&
                networkManager.ClientManager.Started && IsWastelandClientScene())
            {
                networkManager.ClientManager.RegisterBroadcast<DLWWastelandSnapshotBroadcast>(
                    OnClientSnapshot);
                registeredClient = true;
                networkManager.ClientManager.Broadcast(new DLWWastelandSnapshotRequestBroadcast
                {
                    LastRevision = appliedClientRevision
                }, Channel.Reliable);
                Debug.Log("[DLWFishNet] Wasteland client snapshot channel registered.");
            }
        }

        private IEnumerator PollAuthoritativeSnapshot()
        {
            serverRequestInFlight = true;
            using UnityWebRequest request = UnityWebRequest.Get(ResolveSnapshotUrl());
            request.timeout = 4;
            yield return request.SendWebRequest();
            if (request.result == UnityWebRequest.Result.Success)
            {
                SnapshotResponse response = null;
                try
                {
                    response = JsonUtility.FromJson<SnapshotResponse>(request.downloadHandler.text);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("[DLWFishNet] Wasteland snapshot JSON failed: " + exception.Message);
                }

                if (response != null && response.success)
                {
                    DLWWastelandSnapshotBroadcast snapshot = ConvertSnapshot(response);
                    bool changed = !hasServerSnapshot || snapshot.Revision != latestServerSnapshot.Revision;
                    latestServerSnapshot = snapshot;
                    hasServerSnapshot = true;
                    if (changed && networkManager != null && networkManager.ServerManager != null &&
                        networkManager.ServerManager.Started)
                    {
                        networkManager.ServerManager.Broadcast(snapshot, false, Channel.Unreliable);
                    }
                }
            }
            else
            {
                Debug.LogWarning("[DLWFishNet] Wasteland source unavailable: " + request.error);
            }
            serverRequestInFlight = false;
        }

        private void OnServerSnapshotRequest(NetworkConnection connection,
            DLWWastelandSnapshotRequestBroadcast request)
        {
            if (!hasServerSnapshot || connection == null || networkManager == null ||
                networkManager.ServerManager == null || !networkManager.ServerManager.Started)
                return;
            networkManager.ServerManager.Broadcast(connection, latestServerSnapshot, false, Channel.Reliable);
        }

        private void OnClientSnapshot(DLWWastelandSnapshotBroadcast snapshot)
        {
            if (!IsWastelandClientScene())
                return;
            appliedClientRevision = Math.Max(appliedClientRevision, snapshot.Revision);
            lastClientSnapshotAt = Time.unscaledTime;
            if (!clientSnapshotConfirmed)
            {
                clientSnapshotConfirmed = true;
                Debug.Log($"[DLWFishNet] Wasteland realtime active: revision={snapshot.Revision}, " +
                    $"units={snapshot.Units?.Length ?? 0}, projectiles={snapshot.Projectiles?.Length ?? 0}.");
            }

            DLWWastelandUnitNetState[] units = snapshot.Units;
            if (units != null)
            {
                for (int i = 0; i < units.Length; i++)
                {
                    DLWWastelandUnitNetState unit = units[i];
                    DLWCorrosionOnlineRegistry.ApplyUnit(unit.CombatEntityId, unit.Archetype,
                        unit.X, unit.Y, unit.VelocityX, unit.VelocityY, unit.Angle,
                        unit.AiState, unit.Health, unit.MaximumHealth, unit.Revision);
                }
            }

            DLWWastelandProjectileNetState[] projectiles = snapshot.Projectiles;
            if (projectiles != null)
            {
                for (int i = 0; i < projectiles.Length; i++)
                {
                    DLWWastelandProjectileNetState projectile = projectiles[i];
                    DLWCorrosionOnlineRegistry.ApplyProjectile(projectile.EntityId,
                        projectile.X, projectile.Y, projectile.VelocityX, projectile.VelocityY,
                        projectile.Angle, projectile.Revision);
                }
            }
        }

        private static DLWWastelandSnapshotBroadcast ConvertSnapshot(SnapshotResponse response)
        {
            UnitResponse[] sourceUnits = response.units ?? Array.Empty<UnitResponse>();
            DLWWastelandUnitNetState[] units = new DLWWastelandUnitNetState[sourceUnits.Length];
            for (int i = 0; i < sourceUnits.Length; i++)
            {
                UnitResponse unit = sourceUnits[i] ?? new UnitResponse();
                units[i] = new DLWWastelandUnitNetState
                {
                    CombatEntityId = unit.combatEntityId,
                    Archetype = unit.archetype ?? string.Empty,
                    X = unit.x,
                    Y = unit.y,
                    VelocityX = unit.velocityX,
                    VelocityY = unit.velocityY,
                    Angle = unit.angle,
                    AiState = unit.aiState ?? string.Empty,
                    Health = unit.health,
                    MaximumHealth = unit.maximumHealth,
                    Revision = unit.revision,
                };
            }

            ProjectileResponse[] sourceProjectiles = response.projectiles ?? Array.Empty<ProjectileResponse>();
            DLWWastelandProjectileNetState[] projectiles =
                new DLWWastelandProjectileNetState[sourceProjectiles.Length];
            for (int i = 0; i < sourceProjectiles.Length; i++)
            {
                ProjectileResponse projectile = sourceProjectiles[i] ?? new ProjectileResponse();
                projectiles[i] = new DLWWastelandProjectileNetState
                {
                    EntityId = projectile.entityId ?? string.Empty,
                    X = projectile.x,
                    Y = projectile.y,
                    VelocityX = projectile.velocityX,
                    VelocityY = projectile.velocityY,
                    Angle = projectile.angle,
                    Revision = projectile.revision,
                };
            }

            return new DLWWastelandSnapshotBroadcast
            {
                Revision = response.revision,
                Units = units,
                Projectiles = projectiles,
            };
        }

        private static bool IsWastelandClientScene()
        {
            return !Application.isBatchMode && string.Equals(SceneManager.GetActiveScene().name,
                WastelandSceneName, StringComparison.OrdinalIgnoreCase);
        }

        private static string ResolveSnapshotUrl()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], SnapshotUrlArg, StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrWhiteSpace(args[i + 1]))
                {
                    return args[i + 1].Trim();
                }
            }
            return DefaultSnapshotUrl;
        }
    }
}
