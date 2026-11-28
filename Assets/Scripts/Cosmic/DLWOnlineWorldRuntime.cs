using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Networking;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWSocialProgressRingGraphic : MaskableGraphic
    {
        private float progress;
        internal void SetProgress(float value)
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Abs(progress - value) < .001f) return;
            progress = value;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear();
            DrawArc(helper, 1f, new Color(.75f, .9f, .86f, .25f));
            DrawArc(helper, progress, new Color(.3f, .95f, .58f, 1f));
        }
        private void DrawArc(VertexHelper helper, float fraction, Color tint)
        {
            if (fraction <= 0f) return;
            Rect rect = rectTransform.rect;
            float outer = Mathf.Min(rect.width, rect.height) * .5f;
            float inner = outer * .78f;
            int segments = Mathf.CeilToInt(96 * fraction);
            for (int i = 0; i < segments; i++)
            {
                int first = helper.currentVertCount;
                for (int j = 0; j < 4; j++)
                {
                    float angle = Mathf.PI * .5f - Mathf.PI * 2f * fraction * (i + (j >= 2 ? 1f : 0f)) / segments;
                    float radius = j == 0 || j == 3 ? outer : inner;
                    helper.AddVert(rect.center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, tint, Vector2.zero);
                }
                helper.AddTriangle(first, first + 1, first + 2);
                helper.AddTriangle(first, first + 2, first + 3);
            }
        }
    }

    internal sealed class DLWSocialSpeechCloudGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear();
            Rect rect = rectTransform.rect;
            Vector2 center = rect.center + new Vector2(0f, rect.height * .09f);
            UIVertex vertex = UIVertex.simpleVert;
            vertex.color = color;
            vertex.position = center;
            helper.AddVert(vertex);
            const int segments = 40;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                vertex.position = center + new Vector2(Mathf.Cos(angle) * rect.width * .49f,
                    Mathf.Sin(angle) * rect.height * .39f);
                helper.AddVert(vertex);
                if (i > 0) helper.AddTriangle(0, i, i + 1);
            }
            int first = helper.currentVertCount;
            vertex.position = center + new Vector2(-rect.width * .15f, -rect.height * .24f); helper.AddVert(vertex);
            vertex.position = center + new Vector2(rect.width * .06f, -rect.height * .24f); helper.AddVert(vertex);
            vertex.position = new Vector2(center.x - rect.width * .18f, rect.yMin); helper.AddVert(vertex);
            helper.AddTriangle(first, first + 1, first + 2);
        }
    }

    [Serializable]
    internal sealed class DLWCharacterEfficiencySnapshot
    {
        public string characterId;
        public bool verified;
        public float moodValue;
        public float moodEfficiency;
        public float physicalEfficiency;
        public float pilotingEfficiency;
    }

    internal static class DLWCharacterEfficiencyService
    {
        private static DLWCharacterEfficiencySnapshot snapshot;
        private static string sessionToken;
        internal static void Apply(DLWCharacterEfficiencySnapshot value, string requestSessionToken)
        {
            if (ProfileService.I == null || !string.Equals(requestSessionToken,
                    ProfileService.I.CurrentSessionToken, StringComparison.Ordinal)) return;
            snapshot = value;
            sessionToken = requestSessionToken;
        }
        private static bool IsCurrent => DLWOnlineWorldRuntime.CanUseServerWorld && snapshot != null &&
            ProfileService.I != null &&
            string.Equals(sessionToken, ProfileService.I.CurrentSessionToken, StringComparison.Ordinal) &&
            string.Equals(snapshot.characterId, DLWOnlineCharacterRosterService.ActiveCharacterId, StringComparison.Ordinal);
        private static float ValidMultiplier(float value,float maximum) =>
            !float.IsNaN(value) && !float.IsInfinity(value) && value > 0f ? Mathf.Clamp(value, 0.01f, maximum) : 1f;
        internal static float Piloting => IsCurrent ? ValidMultiplier(snapshot.pilotingEfficiency,1.05f) : 1f;
        internal static float Physical => IsCurrent ? ValidMultiplier(snapshot.physicalEfficiency,1.10f) : 1f;
        internal static string MoodIcon => IsCurrent && snapshot.moodValue < 35f ? "mood-angry" :
            IsCurrent && snapshot.moodValue >= 70f ? "mood-happy" : "mood-neutral";
        internal static float ExtractionDuration(float baseSeconds) => baseSeconds / Physical;
    }

    internal static class DLWDeveloperObjectTransformRegistry
    {
        private static readonly Dictionary<string, Vector3> Values = new Dictionary<string, Vector3>();
        private static readonly Dictionary<string, long> SavedRevisions = new Dictionary<string, long>();
        internal static int Revision { get; private set; }

        private static string Key(string locationId, string objectId) =>
            (locationId ?? string.Empty) + "::" + (objectId ?? string.Empty);

        internal static void Apply(string locationId, string objectId, float x, float y, float angle,
            long savedRevision = 0, bool civicBaseline = false)
        {
            if (string.IsNullOrWhiteSpace(locationId) || string.IsNullOrWhiteSpace(objectId)) return;
            string key = Key(locationId, objectId);
            if (SavedRevisions.TryGetValue(key, out long previousRevision) &&
                (civicBaseline || (savedRevision > 0 && savedRevision < previousRevision))) return;
            if (savedRevision > 0) SavedRevisions[key] = savedRevision;
            var value = new Vector3(x, y, angle);
            if (Values.TryGetValue(key, out Vector3 previous) && previous.Equals(value)) return;
            Values[key] = value;
            Revision++;
        }

        internal static bool TryGet(string locationId, string objectId, out Vector3 transform) =>
            Values.TryGetValue(Key(locationId, objectId), out transform);
    }

    [Serializable]
    internal sealed class DLWOnlineCapsuleCargoSnapshot
    {
        public string[] resourceIds;
        public int[] amounts;
        public int[] gridX;
        public int[] gridY;
        public bool[] gridRotated;
        public long revision;
        public int storageSlotCount;
        public int slotCount;
        public int currentWeight;
        public int maximumWeight;
    }

    internal static class DLWOnlineCapsuleCargoRuntime
    {
        private static DLWSalvageInventoryState boundInventory;
        internal static int MetalScrapInHold => boundInventory?.TotalMetalScrap ?? 0;
        private static long appliedRevision;
        private static string appliedOwnerId = string.Empty;
        private static bool hasAppliedSnapshot;

        internal static void Bind(DLWSalvageInventoryState inventory)
        {
            if (inventory != null) boundInventory = inventory;
        }

        internal static DLWOnlineCapsuleCargoSnapshot Capture()
        {
            if (boundInventory == null)
                Bind(DLWSalvageInventoryState.Load());
            string[] ids = new string[DLWSalvageInventoryState.MaximumCargoSlotCount];
            int[] amounts = new int[DLWSalvageInventoryState.MaximumCargoSlotCount];
            int[] gridX = new int[DLWSalvageInventoryState.MaximumCargoSlotCount];
            int[] gridY = new int[DLWSalvageInventoryState.MaximumCargoSlotCount];
            bool[] gridRotated = new bool[DLWSalvageInventoryState.MaximumCargoSlotCount];
            for (int i = 0; i < ids.Length; i++)
            {
                ids[i] = boundInventory.GetSlotResourceId(i);
                amounts[i] = boundInventory.GetSlotAmount(i);
                gridX[i] = boundInventory.GetSlotGridX(i);
                gridY[i] = boundInventory.GetSlotGridY(i);
                gridRotated[i] = boundInventory.IsSlotGridRotated(i);
            }
            return new DLWOnlineCapsuleCargoSnapshot
            {
                resourceIds = ids,
                amounts = amounts,
                gridX = gridX,
                gridY = gridY,
                gridRotated = gridRotated,
                storageSlotCount = DLWSalvageInventoryState.MaximumCargoSlotCount,
                slotCount = boundInventory.ActiveSlotCount,
                maximumWeight = boundInventory.ActiveMaximumWeight
            };
        }

        internal static void Apply(DLWOnlineCapsuleCargoSnapshot snapshot)
        {
            PlayerProfile profile = ProfileRuntimeBootstrap.TryGetProfile();
            string ownerId = profile != null ? profile.Id ?? string.Empty : string.Empty;
            if (!string.Equals(ownerId, appliedOwnerId, StringComparison.Ordinal))
            {
                appliedOwnerId = ownerId;
                appliedRevision = 0L;
                hasAppliedSnapshot = false;
                boundInventory = DLWSalvageInventoryState.Load();
            }
            if (snapshot?.resourceIds == null || snapshot.amounts == null ||
                (hasAppliedSnapshot && snapshot.revision <= appliedRevision))
                return;
            if (boundInventory == null)
                Bind(DLWSalvageInventoryState.Load());
            boundInventory.RestoreCargoSnapshot(snapshot.resourceIds, snapshot.amounts,
                snapshot.gridX, snapshot.gridY, snapshot.gridRotated);
            appliedRevision = Math.Max(appliedRevision, snapshot.revision);
            hasAppliedSnapshot = true;
        }
    }

    internal sealed class DLWOnlineMerchantWarehouseSnapshot
    {
        internal string EntityId;
        internal string FactionId;
        internal string LocationId;
        internal string Status;
        internal Vector2 Position;
        internal float Angle;
        internal float Health;
        internal float MaximumHealth;
        internal float Shield;
        internal float MaximumShield;
        internal int StorageCapacity;
        internal int StoredUnits;
        internal string[] ResourceIds;
        internal int[] Amounts;
        internal long Revision;
        internal long LastDeliveryUnix;
        internal bool HasPhysicalState;
    }

    internal static class DLWOnlineMerchantWarehouseRuntime
    {
        internal static event Action Changed;
        internal static bool HasServerState { get; private set; }
        internal static DLWOnlineMerchantWarehouseSnapshot Current { get; private set; }
        private static bool seenInSnapshot;

        internal static void BeginSnapshot() => seenInSnapshot = false;

        internal static void Apply(string entityId, string factionId, string locationId, string status,
            Vector2 position, float angle, float health, float maximumHealth, float shield,
            float maximumShield, int storageCapacity, int storedUnits, string[] resourceIds,
            int[] amounts, long revision, long lastDeliveryUnix)
        {
            if (string.IsNullOrWhiteSpace(entityId))
                return;
            bool hasPhysicalState = maximumHealth > 0f && maximumShield > 0f && storageCapacity > 0;
            int resolvedStoredUnits = Mathf.Max(0, storedUnits);
            if (resolvedStoredUnits == 0 && amounts != null)
            {
                for (int i = 0; i < amounts.Length; i++)
                    resolvedStoredUnits += Mathf.Max(0, amounts[i]);
            }
            seenInSnapshot = true;
            HasServerState = true;
            Current = new DLWOnlineMerchantWarehouseSnapshot
            {
                EntityId = entityId,
                FactionId = factionId ?? string.Empty,
                LocationId = locationId ?? string.Empty,
                Status = status ?? string.Empty,
                Position = position,
                Angle = angle,
                Health = Mathf.Max(0f, health),
                MaximumHealth = Mathf.Max(1f, maximumHealth),
                Shield = Mathf.Max(0f, shield),
                MaximumShield = Mathf.Max(0f, maximumShield),
                StorageCapacity = Mathf.Max(1, storageCapacity),
                StoredUnits = resolvedStoredUnits,
                ResourceIds = resourceIds ?? Array.Empty<string>(),
                Amounts = amounts ?? Array.Empty<int>(),
                Revision = Math.Max(1L, revision),
                LastDeliveryUnix = Math.Max(0L, lastDeliveryUnix),
                HasPhysicalState = hasPhysicalState
            };
            Changed?.Invoke();
        }

        internal static void EndSnapshot()
        {
            if (seenInSnapshot)
                return;
            bool changed = HasServerState || Current != null;
            HasServerState = false;
            Current = null;
            if (changed)
                Changed?.Invoke();
        }
    }

    internal static class DLWOnlineResourceCargoRuntime
    {
        internal static bool HasServerState { get; private set; }
        internal static int ShipId { get; private set; }
        internal static string LocationId { get; private set; } = string.Empty;
        internal static string RouteStage { get; private set; } = string.Empty;
        internal static string ShipmentId { get; private set; } = string.Empty;
        internal static long RouteStartedUnix { get; private set; }
        internal static long RouteEndsUnix { get; private set; }
        internal static int ConstructionStone { get; private set; }
        internal static int MetalConcentrate { get; private set; }
        internal static int MineralConcentrate { get; private set; }
        internal static int NeodymiumConcentrate { get; private set; }
        internal static int RawStone { get; private set; }
        internal static int RawMetalOre { get; private set; }
        internal static int RawMineralRegolith { get; private set; }
        internal static int RawNeodymiumOre { get; private set; }
        internal static int RawShipmentVersion { get; private set; }

        internal static void ApplyRaw(int version, int rawStone, int rawMetalOre, int rawMineralRegolith,
            int rawNeodymiumOre)
        {
            RawShipmentVersion = Mathf.Max(0, version);
            RawStone = Mathf.Max(0, rawStone);
            RawMetalOre = Mathf.Max(0, rawMetalOre);
            RawMineralRegolith = Mathf.Max(0, rawMineralRegolith);
            RawNeodymiumOre = Mathf.Max(0, rawNeodymiumOre);
        }

        private static bool seenInSnapshot;

        internal static void BeginSnapshot() => seenInSnapshot = false;

        internal static void Apply(int shipId, string locationId, string routeStage, string shipmentId,
            long routeStartedUnix, long routeEndsUnix, int constructionStone, int metalConcentrate,
            int mineralConcentrate, int neodymiumConcentrate)
        {
            seenInSnapshot = true;
            HasServerState = shipId > 0;
            ShipId = shipId;
            LocationId = locationId ?? string.Empty;
            RouteStage = routeStage ?? string.Empty;
            ShipmentId = shipmentId ?? string.Empty;
            RouteStartedUnix = Math.Max(0L, routeStartedUnix);
            RouteEndsUnix = Math.Max(RouteStartedUnix, routeEndsUnix);
            ConstructionStone = Mathf.Max(0, constructionStone);
            MetalConcentrate = Mathf.Max(0, metalConcentrate);
            MineralConcentrate = Mathf.Max(0, mineralConcentrate);
            NeodymiumConcentrate = Mathf.Max(0, neodymiumConcentrate);
        }

        internal static void EndSnapshot()
        {
            if (seenInSnapshot) return;
            HasServerState = false;
            RawStone = 0;
            RawMetalOre = 0;
            RawMineralRegolith = 0;
            RawNeodymiumOre = 0;
            RawShipmentVersion = 0;

            RouteStage = string.Empty;
            LocationId = string.Empty;
        }

        internal static float Progress01
        {
            get
            {
                double duration = Math.Max(1d, RouteEndsUnix - RouteStartedUnix);
                return RouteEndsUnix <= 0L ? 0f :
                    Mathf.Clamp01((float)((DLWImperialWorldClock.UtcNowSeconds - RouteStartedUnix) / duration));
            }
        }
    }

    internal sealed class DLWOnlineAgriculturalFeederSnapshot
    {
        internal int ShipId;
        internal string SourceStationId;
        internal string CargoResourceId;
        internal int CargoAmount;
        internal string RouteStage;
        internal long RouteStartedUnix;
        internal long RouteEndsUnix;
        internal float Health;
    }

    internal static class DLWOnlineAgriculturalFeederRuntime
    {
        private static readonly Dictionary<int, DLWOnlineAgriculturalFeederSnapshot> States =
            new Dictionary<int, DLWOnlineAgriculturalFeederSnapshot>();
        private static readonly HashSet<int> Seen = new HashSet<int>();

        internal static void BeginSnapshot() => Seen.Clear();

        internal static void Apply(int shipId, string sourceStationId, string cargoResourceId, int cargoAmount,
            string routeStage, long routeStartedUnix, long routeEndsUnix, float health)
        {
            if (shipId <= 0) return;
            Seen.Add(shipId);
            States[shipId] = new DLWOnlineAgriculturalFeederSnapshot
            {
                ShipId = shipId,
                SourceStationId = sourceStationId ?? string.Empty,
                CargoResourceId = cargoResourceId ?? string.Empty,
                CargoAmount = Mathf.Max(0, cargoAmount),
                RouteStage = routeStage ?? string.Empty,
                RouteStartedUnix = Math.Max(0L, routeStartedUnix),
                RouteEndsUnix = Math.Max(routeStartedUnix, routeEndsUnix),
                Health = Mathf.Max(0f, health)
            };
        }

        internal static bool TryGet(int shipId, out DLWOnlineAgriculturalFeederSnapshot state) =>
            States.TryGetValue(shipId, out state);

        internal static void EndSnapshot()
        {
            if (Seen.Count == 0)
            {
                States.Clear();
                return;
            }
            List<int> stale = null;
            foreach (int shipId in States.Keys)
            {
                if (Seen.Contains(shipId)) continue;
                stale ??= new List<int>();
                stale.Add(shipId);
            }
            if (stale == null) return;
            for (int i = 0; i < stale.Count; i++) States.Remove(stale[i]);
        }
    }

    internal sealed class DLWOnlineIceTankerSnapshot
    {
        internal int ShipId;
        internal string SourceStationId;
        internal string CargoResourceId;
        internal int CargoAmount;
        internal string RouteStage;
        internal long RouteStartedUnix;
        internal long RouteEndsUnix;
        internal float Health;
    }

    internal sealed class DLWOnlineFuelStationSnapshot
    {
        internal string StationId;
        internal string LocationId;
        internal string Title;
        internal int ReserveAmount;
        internal int ReserveCapacity;
        internal string AssignedTransportId;
        internal long LastDeliveryUnix;
    }

    internal static class DLWOnlineFuelStationRuntime
    {
        internal static bool HasServerState { get; private set; }
        internal static DLWOnlineFuelStationSnapshot Current { get; private set; }
        private static bool seen;

        internal static void BeginSnapshot() => seen = false;

        internal static void Apply(string stationId, string locationId, string title, int reserveAmount,
            int reserveCapacity, string assignedTransportId, long lastDeliveryUnix)
        {
            seen = true;
            HasServerState = !string.IsNullOrWhiteSpace(stationId);
            Current = new DLWOnlineFuelStationSnapshot
            {
                StationId = stationId ?? string.Empty,
                LocationId = locationId ?? string.Empty,
                Title = title ?? string.Empty,
                ReserveAmount = Mathf.Max(0, reserveAmount),
                ReserveCapacity = Mathf.Max(1, reserveCapacity),
                AssignedTransportId = assignedTransportId ?? string.Empty,
                LastDeliveryUnix = Math.Max(0L, lastDeliveryUnix)
            };
        }

        internal static void EndSnapshot()
        {
            if (seen) return;
            HasServerState = false;
            Current = null;
        }
    }

    internal sealed class DLWOnlineFuelTransportSnapshot
    {
        internal int ShipId;
        internal bool IsEmergencyLogisticsDrone;
        internal string FactionId;
        internal string Callsign;
        internal string CaptainId;
        internal string CaptainName;
        internal string HomeStationId;
        internal string HomeLocationId;
        internal string LocationId;
        internal string Status;
        internal string RouteStage;
        internal long RouteStartedUnix;
        internal long RouteEndsUnix;
        internal int CargoAmount;
        internal int CargoCapacity;
        internal float Health;
        internal float MaximumHealth;
        internal bool Visible;
        internal Vector2 Position;
        internal Vector2 Velocity;
        internal float Angle;
        internal long LastMovementUnix;
        internal bool IsAuthoritativeNpc;
    }

    internal static class DLWOnlineFuelTransportRuntime
    {
        internal const string EmergencyLogisticsDroneEntityType = "emergency_logistics_drone";
        private static readonly Dictionary<int, DLWOnlineFuelTransportSnapshot> States =
            new Dictionary<int, DLWOnlineFuelTransportSnapshot>();
        private static readonly HashSet<int> Seen = new HashSet<int>();

        internal static void BeginSnapshot() => Seen.Clear();

        internal static void Apply(int shipId, string callsign, string homeStationId, string homeLocationId,
            string locationId, string status, string routeStage, long routeStartedUnix, long routeEndsUnix,
            int cargoAmount, int cargoCapacity, float health, float maximumHealth, bool visible,
            float x, float y, float velocityX, float velocityY, float angle,
            long lastMovementUnix, string navigationMode, string factionId = "", string captainName = "",
            string captainId = "", bool isEmergencyLogisticsDrone = false)
        {
            if (shipId <= 0) return;
            Seen.Add(shipId);
            States[shipId] = new DLWOnlineFuelTransportSnapshot
            {
                ShipId = shipId,
                IsEmergencyLogisticsDrone = isEmergencyLogisticsDrone,
                Callsign = callsign ?? string.Empty,
                CaptainId = captainId ?? string.Empty,
                CaptainName = captainName ?? string.Empty,
                FactionId = factionId ?? string.Empty,
                HomeStationId = homeStationId ?? string.Empty,
                HomeLocationId = homeLocationId ?? string.Empty,
                LocationId = locationId ?? string.Empty,
                Status = status ?? string.Empty,
                RouteStage = routeStage ?? string.Empty,
                RouteStartedUnix = Math.Max(0L, routeStartedUnix),
                RouteEndsUnix = Math.Max(routeStartedUnix, routeEndsUnix),
                CargoAmount = Mathf.Max(0, cargoAmount),
                CargoCapacity = Mathf.Max(1, cargoCapacity),
                Health = Mathf.Max(0f, health),
                MaximumHealth = Mathf.Max(1f, maximumHealth),
                Visible = visible,
                Position = new Vector2(x, y),
                Velocity = new Vector2(velocityX, velocityY),
                Angle = angle,
                LastMovementUnix = Math.Max(0L, lastMovementUnix),
                IsAuthoritativeNpc = navigationMode == "authoritative_npc"
            };
        }

        internal static IEnumerable<DLWOnlineFuelTransportSnapshot> All => States.Values;

        internal static bool TryGet(int shipId, out DLWOnlineFuelTransportSnapshot state) =>
            States.TryGetValue(shipId, out state);

        internal static void EndSnapshot()
        {
            List<int> stale = null;
            foreach (int shipId in States.Keys)
            {
                if (Seen.Contains(shipId)) continue;
                stale ??= new List<int>();
                stale.Add(shipId);
            }
            if (stale == null) return;
            for (int i = 0; i < stale.Count; i++) States.Remove(stale[i]);
        }
    }

    internal static class DLWOnlineIceTankerRuntime
    {
        private static readonly Dictionary<int, DLWOnlineIceTankerSnapshot> States =
            new Dictionary<int, DLWOnlineIceTankerSnapshot>();
        private static readonly HashSet<int> Seen = new HashSet<int>();

        internal static void BeginSnapshot() => Seen.Clear();

        internal static void Apply(int shipId, string sourceStationId, string cargoResourceId, int cargoAmount,
            string routeStage, long routeStartedUnix, long routeEndsUnix, float health)
        {
            if (shipId <= 0) return;
            Seen.Add(shipId);
            States[shipId] = new DLWOnlineIceTankerSnapshot
            {
                ShipId = shipId,
                SourceStationId = sourceStationId ?? string.Empty,
                CargoResourceId = cargoResourceId ?? string.Empty,
                CargoAmount = Mathf.Max(0, cargoAmount),
                RouteStage = routeStage ?? string.Empty,
                RouteStartedUnix = Math.Max(0L, routeStartedUnix),
                RouteEndsUnix = Math.Max(routeStartedUnix, routeEndsUnix),
                Health = Mathf.Max(0f, health)
            };
        }

        internal static bool TryGet(int shipId, out DLWOnlineIceTankerSnapshot state) =>
            States.TryGetValue(shipId, out state);

        internal static void EndSnapshot()
        {
            if (Seen.Count == 0)
            {
                States.Clear();
                return;
            }
            List<int> stale = null;
            foreach (int shipId in States.Keys)
            {
                if (Seen.Contains(shipId)) continue;
                stale ??= new List<int>();
                stale.Add(shipId);
            }
            if (stale == null) return;
            for (int i = 0; i < stale.Count; i++) States.Remove(stale[i]);
        }
    }

    internal static class DLWOnlineIceCargoRuntime
    {
        internal static bool HasServerState { get; private set; }
        internal static int ShipId { get; private set; }
        internal static string LocationId { get; private set; } = string.Empty;
        internal static string RouteStage { get; private set; } = string.Empty;
        internal static string ShipmentId { get; private set; } = string.Empty;
        internal static long RouteStartedUnix { get; private set; }
        internal static long RouteEndsUnix { get; private set; }
        internal static int PurifiedWater { get; private set; }
        internal static int FuelGasConcentrate { get; private set; }
        internal static int AmmoniaRefrigerant { get; private set; }
        internal static int CompressedOxygen { get; private set; }
        internal static int RawClathrateIce { get; private set; }
        internal static int RawWaterIce { get; private set; }
        internal static int RawAmmoniaIce { get; private set; }
        internal static int RawShipmentVersion { get; private set; }

        internal static void ApplyRaw(int version, int rawWaterIce, int rawAmmoniaIce)
        {
            RawShipmentVersion = Mathf.Max(0, version);
            RawWaterIce = Mathf.Max(0, rawWaterIce);
            RawAmmoniaIce = Mathf.Max(0, rawAmmoniaIce);
        }

        private static bool seenInSnapshot;

        internal static void BeginSnapshot() => seenInSnapshot = false;

        internal static void Apply(int shipId, string locationId, string routeStage, string shipmentId,
            long routeStartedUnix, long routeEndsUnix, int purifiedWater, int fuelGasConcentrate,
            int ammoniaRefrigerant, int compressedOxygen, int rawClathrateIce)
        {
            seenInSnapshot = true;
            HasServerState = shipId > 0;
            ShipId = shipId;
            LocationId = locationId ?? string.Empty;
            RouteStage = routeStage ?? string.Empty;
            ShipmentId = shipmentId ?? string.Empty;
            RouteStartedUnix = Math.Max(0L, routeStartedUnix);
            RouteEndsUnix = Math.Max(RouteStartedUnix, routeEndsUnix);
            PurifiedWater = Mathf.Max(0, purifiedWater);
            FuelGasConcentrate = Mathf.Max(0, fuelGasConcentrate);
            AmmoniaRefrigerant = Mathf.Max(0, ammoniaRefrigerant);
            CompressedOxygen = Mathf.Max(0, compressedOxygen);
            RawClathrateIce = Mathf.Max(0, rawClathrateIce);
        }

        internal static void EndSnapshot()
        {
            if (seenInSnapshot) return;
            HasServerState = false;
            RawWaterIce = 0;
            RawAmmoniaIce = 0;
            RawShipmentVersion = 0;

            RouteStage = string.Empty;
            LocationId = string.Empty;
        }

        internal static float Progress01
        {
            get
            {
                double duration = Math.Max(1d, RouteEndsUnix - RouteStartedUnix);
                return RouteEndsUnix <= 0L ? 0f :
                    Mathf.Clamp01((float)((DLWImperialWorldClock.UtcNowSeconds - RouteStartedUnix) / duration));
            }
        }
    }

    internal static class DLWOnlineIceProductionRuntime
    {
        internal static bool HasServerState { get; private set; }
        internal static long Revision { get; private set; }
        internal static int RawWaterIce { get; private set; }
        internal static int RawClathrateIce { get; private set; }
        internal static int RawAmmoniaIce { get; private set; }
        internal static int PurifiedWater { get; private set; }
        internal static int FuelGasConcentrate { get; private set; }
        internal static int AmmoniaRefrigerant { get; private set; }
        internal static int CompressedOxygen { get; private set; }
        internal static string ProcessingResourceId { get; private set; } = string.Empty;
        internal static long ProcessingEndsUnix { get; private set; }
        internal static int ProcessingDurationSeconds { get; private set; }

        internal static void Apply(long revision, int rawWaterIce, int rawClathrateIce, int rawAmmoniaIce,
            int purifiedWater, int fuelGasConcentrate, int ammoniaRefrigerant, int compressedOxygen,
            string processingResourceId, long processingEndsUnix, int processingDurationSeconds)
        {
            HasServerState = true;
            Revision = Math.Max(0L, revision);
            RawWaterIce = Mathf.Max(0, rawWaterIce);
            RawClathrateIce = Mathf.Max(0, rawClathrateIce);
            RawAmmoniaIce = Mathf.Max(0, rawAmmoniaIce);
            PurifiedWater = Mathf.Max(0, purifiedWater);
            FuelGasConcentrate = Mathf.Max(0, fuelGasConcentrate);
            AmmoniaRefrigerant = Mathf.Max(0, ammoniaRefrigerant);
            CompressedOxygen = Mathf.Max(0, compressedOxygen);
            ProcessingResourceId = processingResourceId ?? string.Empty;
            ProcessingEndsUnix = Math.Max(0L, processingEndsUnix);
            ProcessingDurationSeconds = Mathf.Max(1, processingDurationSeconds > 0
                ? processingDurationSeconds
                : DLWIceProductionService.ProcessingSecondsForRaw(ProcessingResourceId));
        }

        internal static float ProcessingProgress01
        {
            get
            {
                if (string.IsNullOrEmpty(ProcessingResourceId) || ProcessingEndsUnix <= 0L) return 0f;
                double remaining = ProcessingEndsUnix - DLWImperialWorldClock.UtcNowSeconds;
                return Mathf.Clamp01(1f - (float)(remaining / ProcessingDurationSeconds));
            }
        }
    }

    internal static class DLWOnlineFuelProductionRuntime
    {
        internal static bool HasServerState { get; private set; }
        internal static long Revision { get; private set; }
        internal static int RawClathrateIce { get; private set; }
        internal static int FuelGasConcentrate { get; private set; }
        internal static string ProcessingResourceId { get; private set; } = string.Empty;
        internal static long ProcessingEndsUnix { get; private set; }
        internal static int ProcessingDurationSeconds { get; private set; }

        internal static void Apply(long revision, int rawClathrateIce, int fuelGasConcentrate,
            string processingResourceId, long processingEndsUnix, int processingDurationSeconds)
        {
            HasServerState = true;
            Revision = Math.Max(0L, revision);
            RawClathrateIce = Mathf.Max(0, rawClathrateIce);
            FuelGasConcentrate = Mathf.Max(0, fuelGasConcentrate);
            ProcessingResourceId = processingResourceId ?? string.Empty;
            ProcessingEndsUnix = Math.Max(0L, processingEndsUnix);
            ProcessingDurationSeconds = Mathf.Max(1, processingDurationSeconds > 0
                ? processingDurationSeconds : 720);
        }

        internal static float Progress01
        {
            get
            {
                if (string.IsNullOrEmpty(ProcessingResourceId) || ProcessingEndsUnix <= 0L) return 0f;
                double remaining = ProcessingEndsUnix - DLWImperialWorldClock.UtcNowSeconds;
                return Mathf.Clamp01(1f - (float)(remaining / ProcessingDurationSeconds));
            }
        }
    }

    internal static class DLWOnlineOxygenProductionRuntime
    {
        internal static bool HasServerState { get; private set; }
        internal static long Revision { get; private set; }
        internal static int PurifiedWater { get; private set; }
        internal static int CompressedOxygen { get; private set; }
        internal static string ProcessingResourceId { get; private set; } = string.Empty;
        internal static long ProcessingEndsUnix { get; private set; }
        internal static int ProcessingDurationSeconds { get; private set; }

        internal static void Apply(long revision, int purifiedWater, int compressedOxygen,
            string processingResourceId, long processingEndsUnix, int processingDurationSeconds)
        {
            HasServerState = true;
            Revision = Math.Max(0L, revision);
            PurifiedWater = Mathf.Max(0, purifiedWater);
            CompressedOxygen = Mathf.Max(0, compressedOxygen);
            ProcessingResourceId = processingResourceId ?? string.Empty;
            ProcessingEndsUnix = Math.Max(0L, processingEndsUnix);
            ProcessingDurationSeconds = Mathf.Max(1, processingDurationSeconds > 0
                ? processingDurationSeconds : 600);
        }
    }

    internal static class DLWOnlineRationProductionRuntime
    {
        internal static bool HasServerState { get; private set; }
        internal static long Revision { get; private set; }
        internal static int Food { get; private set; }
        internal static int PurifiedWater { get; private set; }
        internal static int ExpeditionRations { get; private set; }
        internal static string ProcessingResourceId { get; private set; } = string.Empty;
        internal static long ProcessingEndsUnix { get; private set; }
        internal static int ProcessingDurationSeconds { get; private set; }

        internal static void Apply(long revision, int food, int purifiedWater, int expeditionRations,
            string processingResourceId, long processingEndsUnix, int processingDurationSeconds)
        {
            HasServerState = true;
            Revision = Math.Max(0L, revision);
            Food = Mathf.Max(0, food);
            PurifiedWater = Mathf.Max(0, purifiedWater);
            ExpeditionRations = Mathf.Max(0, expeditionRations);
            ProcessingResourceId = processingResourceId ?? string.Empty;
            ProcessingEndsUnix = Math.Max(0L, processingEndsUnix);
            ProcessingDurationSeconds = Mathf.Max(1, processingDurationSeconds > 0
                ? processingDurationSeconds : 600);
        }

        internal static float Progress01
        {
            get
            {
                if (string.IsNullOrEmpty(ProcessingResourceId) || ProcessingEndsUnix <= 0L) return 0f;
                double remaining = ProcessingEndsUnix - DLWImperialWorldClock.UtcNowSeconds;
                return Mathf.Clamp01(1f - (float)(remaining / ProcessingDurationSeconds));
            }
        }
    }

    internal static class DLWOnlineEnergyCellProductionRuntime
    {
        internal static bool HasServerState { get; private set; }
        internal static long Revision { get; private set; }
        internal static int MetalConcentrate { get; private set; }
        internal static int MineralConcentrate { get; private set; }
        internal static int EnergyCells { get; private set; }
        internal static int OutputCapacity { get; private set; } = 100000;
        internal static string ProcessingResourceId { get; private set; } = string.Empty;
        internal static long ProcessingEndsUnix { get; private set; }
        internal static int ProcessingDurationSeconds { get; private set; }

        internal static void Apply(long revision, int metalConcentrate, int mineralConcentrate,
            int energyCells, int outputCapacity, string processingResourceId,
            long processingEndsUnix, int processingDurationSeconds)
        {
            HasServerState = true;
            Revision = Math.Max(0L, revision);
            MetalConcentrate = Mathf.Max(0, metalConcentrate);
            MineralConcentrate = Mathf.Max(0, mineralConcentrate);
            EnergyCells = Mathf.Max(0, energyCells);
            OutputCapacity = Mathf.Max(1, outputCapacity);
            ProcessingResourceId = processingResourceId ?? string.Empty;
            ProcessingEndsUnix = Math.Max(0L, processingEndsUnix);
            ProcessingDurationSeconds = Mathf.Max(1, processingDurationSeconds > 0
                ? processingDurationSeconds : 900);
        }

        internal static float Progress01
        {
            get
            {
                if (string.IsNullOrEmpty(ProcessingResourceId) || ProcessingEndsUnix <= 0L) return 0f;
                double remaining = ProcessingEndsUnix - DLWImperialWorldClock.UtcNowSeconds;
                return Mathf.Clamp01(1f - (float)(remaining / ProcessingDurationSeconds));
            }
        }
    }

    internal static class DLWOnlineMechatronicsProductionRuntime
    {
        internal static event Action Changed;
        internal static bool HasServerState { get; private set; }
        internal static long Revision { get; private set; }
        internal static int MetalConcentrate { get; private set; }
        internal static int MineralConcentrate { get; private set; }
        internal static int EnergyCells { get; private set; }
        internal static int CapacityPerResource { get; private set; } = 10000;
        internal static int EnergyCellCapacity { get; private set; } = 1000;
        internal static int MechatronicKits { get; private set; }
        internal static int OutputCapacity { get; private set; } = 20000;
        internal static string ProcessingResourceId { get; private set; } = string.Empty;
        internal static long ProcessingStartedUnix { get; private set; }
        internal static long ProcessingEndsUnix { get; private set; }
        internal static int ProcessingDurationSeconds { get; private set; } = 3600;
        internal static int CompletedBatches { get; private set; }
        internal static long LastProductionUnix { get; private set; }
        internal static long LastRawDeliveryUnix { get; private set; }
        internal static long LastEnergyTransferUnix { get; private set; }
        private static bool seenInSnapshot;

        internal static void BeginSnapshot() => seenInSnapshot = false;

        internal static void Apply(long revision, int metalConcentrate, int mineralConcentrate,
            int energyCells, int capacityPerResource, int energyCellCapacity, int mechatronicKits,
            int outputCapacity, string processingResourceId, long processingStartedUnix,
            long processingEndsUnix, int processingDurationSeconds, int completedBatches,
            long lastProductionUnix, long lastRawDeliveryUnix, long lastEnergyTransferUnix)
        {
            seenInSnapshot = true;
            bool changed = !HasServerState || Revision != revision ||
                MetalConcentrate != metalConcentrate || MineralConcentrate != mineralConcentrate ||
                EnergyCells != energyCells || MechatronicKits != mechatronicKits ||
                ProcessingResourceId != (processingResourceId ?? string.Empty) ||
                ProcessingEndsUnix != processingEndsUnix;
            HasServerState = true;
            Revision = Math.Max(0L, revision);
            MetalConcentrate = Mathf.Max(0, metalConcentrate);
            MineralConcentrate = Mathf.Max(0, mineralConcentrate);
            EnergyCells = Mathf.Max(0, energyCells);
            CapacityPerResource = Mathf.Max(1, capacityPerResource);
            EnergyCellCapacity = Mathf.Max(1, energyCellCapacity);
            MechatronicKits = Mathf.Max(0, mechatronicKits);
            OutputCapacity = Mathf.Max(1, outputCapacity);
            ProcessingResourceId = processingResourceId ?? string.Empty;
            ProcessingStartedUnix = Math.Max(0L, processingStartedUnix);
            ProcessingEndsUnix = Math.Max(ProcessingStartedUnix, processingEndsUnix);
            ProcessingDurationSeconds = Mathf.Max(1, processingDurationSeconds > 0
                ? processingDurationSeconds : 3600);
            CompletedBatches = Mathf.Max(0, completedBatches);
            LastProductionUnix = Math.Max(0L, lastProductionUnix);
            LastRawDeliveryUnix = Math.Max(0L, lastRawDeliveryUnix);
            LastEnergyTransferUnix = Math.Max(0L, lastEnergyTransferUnix);
            if (changed) Changed?.Invoke();
        }

        internal static void EndSnapshot()
        {
            if (seenInSnapshot || !HasServerState) return;
            HasServerState = false;
            Changed?.Invoke();
        }

        internal static float Progress01
        {
            get
            {
                if (string.IsNullOrEmpty(ProcessingResourceId) || ProcessingEndsUnix <= 0L) return 0f;
                double remaining = ProcessingEndsUnix - DLWImperialWorldClock.UtcNowSeconds;
                return Mathf.Clamp01(1f - (float)(remaining / ProcessingDurationSeconds));
            }
        }
    }

    internal static class DLWOnlineAcademySynthesisStorageRuntime
    {
        internal static event Action Changed;
        internal static bool HasServerState { get; private set; }
        internal static long Revision { get; private set; }
        internal static int AmmoniaRefrigerant { get; private set; }
        internal static int MetalConcentrate { get; private set; }
        internal static int MineralConcentrate { get; private set; }
        internal static int CapacityPerResource { get; private set; } = 10000;
        internal static int DroneNitrideComposite { get; private set; }
        internal static int OutputCapacity { get; private set; } = 20000;
        internal static string ProcessingResourceId { get; private set; } = string.Empty;
        internal static long ProcessingStartedUnix { get; private set; }
        internal static long ProcessingEndsUnix { get; private set; }
        internal static int ProcessingDurationSeconds { get; private set; } = 7200;
        internal static int CompletedBatches { get; private set; }
        internal static long LastProductionUnix { get; private set; }
        internal static long LastDeliveryUnix { get; private set; }
        private static bool seenInSnapshot;

        internal static void BeginSnapshot() => seenInSnapshot = false;

        internal static void Apply(long revision, int ammoniaRefrigerant, int metalConcentrate,
            int mineralConcentrate, int capacityPerResource, int droneNitrideComposite,
            int outputCapacity, string processingResourceId, long processingStartedUnix,
            long processingEndsUnix, int processingDurationSeconds, int completedBatches,
            long lastProductionUnix, long lastDeliveryUnix)
        {
            seenInSnapshot = true;
            int ammonia = Mathf.Max(0, ammoniaRefrigerant);
            int metal = Mathf.Max(0, metalConcentrate);
            int mineral = Mathf.Max(0, mineralConcentrate);
            int capacity = Mathf.Max(1, capacityPerResource);
            int composite = Mathf.Max(0, droneNitrideComposite);
            int compositeCapacity = Mathf.Max(1, outputCapacity);
            long delivery = Math.Max(0L, lastDeliveryUnix);
            bool changed = !HasServerState || Revision != revision ||
                AmmoniaRefrigerant != ammonia || MetalConcentrate != metal ||
                MineralConcentrate != mineral || CapacityPerResource != capacity ||
                DroneNitrideComposite != composite || OutputCapacity != compositeCapacity ||
                ProcessingResourceId != (processingResourceId ?? string.Empty) ||
                ProcessingEndsUnix != processingEndsUnix || LastDeliveryUnix != delivery;
            HasServerState = true;
            Revision = Math.Max(0L, revision);
            AmmoniaRefrigerant = ammonia;
            MetalConcentrate = metal;
            MineralConcentrate = mineral;
            CapacityPerResource = capacity;
            DroneNitrideComposite = composite;
            OutputCapacity = compositeCapacity;
            ProcessingResourceId = processingResourceId ?? string.Empty;
            ProcessingStartedUnix = Math.Max(0L, processingStartedUnix);
            ProcessingEndsUnix = Math.Max(ProcessingStartedUnix, processingEndsUnix);
            ProcessingDurationSeconds = Mathf.Max(1, processingDurationSeconds > 0
                ? processingDurationSeconds : 7200);
            CompletedBatches = Mathf.Max(0, completedBatches);
            LastProductionUnix = Math.Max(0L, lastProductionUnix);
            LastDeliveryUnix = delivery;
            if (changed)
                Changed?.Invoke();
        }

        internal static void EndSnapshot()
        {
            if (seenInSnapshot || !HasServerState) return;
            HasServerState = false;
            Changed?.Invoke();
        }

        internal static float Progress01
        {
            get
            {
                if (string.IsNullOrEmpty(ProcessingResourceId) || ProcessingEndsUnix <= 0L) return 0f;
                double remaining = ProcessingEndsUnix - DLWImperialWorldClock.UtcNowSeconds;
                return Mathf.Clamp01(1f - (float)(remaining / ProcessingDurationSeconds));
            }
        }
    }

    internal static class DLWOnlineAgriculturalCargoRuntime
    {
        internal static bool HasServerState { get; private set; }
        internal static int ShipId { get; private set; }
        internal static string LocationId { get; private set; } = string.Empty;
        internal static string RouteStage { get; private set; } = string.Empty;
        internal static string ShipmentId { get; private set; } = string.Empty;
        internal static long RouteStartedUnix { get; private set; }
        internal static long RouteEndsUnix { get; private set; }
        internal static int Food { get; private set; }
        internal static int MedicinalConcentrate { get; private set; }
        internal static int PlantFiber { get; private set; }
        internal static int CropBiomass { get; private set; }
        internal static int MedicinalBiomass { get; private set; }
        internal static int TechnicalBiomass { get; private set; }
        internal static int RawShipmentVersion { get; private set; }

        internal static void ApplyRaw(int version, int cropBiomass, int medicinalBiomass, int technicalBiomass)
        {
            RawShipmentVersion = Mathf.Max(0, version);
            CropBiomass = Mathf.Max(0, cropBiomass);
            MedicinalBiomass = Mathf.Max(0, medicinalBiomass);
            TechnicalBiomass = Mathf.Max(0, technicalBiomass);
        }

        private static bool seenInSnapshot;

        internal static void BeginSnapshot() => seenInSnapshot = false;

        internal static void Apply(int shipId, string locationId, string routeStage, string shipmentId,
            long routeStartedUnix, long routeEndsUnix, int food, int medicinalConcentrate, int plantFiber)
        {
            seenInSnapshot = true;
            HasServerState = shipId > 0;
            ShipId = shipId;
            LocationId = locationId ?? string.Empty;
            RouteStage = routeStage ?? string.Empty;
            ShipmentId = shipmentId ?? string.Empty;
            RouteStartedUnix = Math.Max(0L, routeStartedUnix);
            RouteEndsUnix = Math.Max(RouteStartedUnix, routeEndsUnix);
            Food = Mathf.Max(0, food);
            MedicinalConcentrate = Mathf.Max(0, medicinalConcentrate);
            PlantFiber = Mathf.Max(0, plantFiber);
        }

        internal static void EndSnapshot()
        {
            if (seenInSnapshot) return;
            HasServerState = false;
            CropBiomass = 0;
            MedicinalBiomass = 0;
            TechnicalBiomass = 0;
            RawShipmentVersion = 0;

            RouteStage = string.Empty;
            LocationId = string.Empty;
        }

        internal static int CargoTotal => Food + MedicinalConcentrate + PlantFiber + CropBiomass + MedicinalBiomass + TechnicalBiomass;

        internal static float Progress01
        {
            get
            {
                double duration = Math.Max(1d, RouteEndsUnix - RouteStartedUnix);
                return RouteEndsUnix <= 0L ? 0f :
                    Mathf.Clamp01((float)((DLWImperialWorldClock.UtcNowSeconds - RouteStartedUnix) / duration));
            }
        }
    }

    internal static class DLWOnlineAgriculturalProductionRuntime
    {
        internal static bool HasServerState { get; private set; }
        internal static long Revision { get; private set; }
        internal static int CropBiomass { get; private set; }
        internal static int MedicinalBiomass { get; private set; }
        internal static int TechnicalBiomass { get; private set; }
        internal static int Food { get; private set; }
        internal static int MedicinalConcentrate { get; private set; }
        internal static int PlantFiber { get; private set; }
        internal static string ProcessingResourceId { get; private set; } = string.Empty;
        internal static long ProcessingEndsUnix { get; private set; }

        internal static void Apply(long revision, int cropBiomass, int medicinalBiomass,
            int technicalBiomass, int food, int medicinalConcentrate, int plantFiber,
            string processingResourceId, long processingEndsUnix)
        {
            HasServerState = true;
            Revision = Math.Max(0L, revision);
            CropBiomass = Mathf.Max(0, cropBiomass);
            MedicinalBiomass = Mathf.Max(0, medicinalBiomass);
            TechnicalBiomass = Mathf.Max(0, technicalBiomass);
            Food = Mathf.Max(0, food);
            MedicinalConcentrate = Mathf.Max(0, medicinalConcentrate);
            PlantFiber = Mathf.Max(0, plantFiber);
            ProcessingResourceId = processingResourceId ?? string.Empty;
            ProcessingEndsUnix = Math.Max(0L, processingEndsUnix);
        }

        internal static float ProcessingProgress01
        {
            get
            {
                if (string.IsNullOrEmpty(ProcessingResourceId) || ProcessingEndsUnix <= 0L) return 0f;
                double remaining = ProcessingEndsUnix - DLWImperialWorldClock.UtcNowSeconds;
                return Mathf.Clamp01(1f - (float)(remaining / DLWFarmlandsProcessingService.ProcessingSeconds));
            }
        }
    }

    [DisallowMultipleComponent]
    [Serializable]
    internal sealed class DLWOnlineStealthSkillSnapshot
    {
        public string skillId;
        public bool learned;
        public int priceSolars;
        public int durationSeconds;
        public int cooldownSeconds;
        public bool active;
        public bool ready;
        public int activeRemainingSeconds;
        public int cooldownRemainingSeconds;
        public string activeUntil;
        public string cooldownUntil;
        public long revision;
    }

    internal static class DLWStealthSkillService
    {
        internal const int PriceSolars = 10;
        internal static event Action Changed;
        internal static bool Learned { get; private set; }
        internal static long Revision { get; private set; }
        internal static double ActiveUntilUtcSeconds { get; private set; }
        internal static double CooldownUntilUtcSeconds { get; private set; }
        internal static bool IsActive => Learned && ActiveUntilUtcSeconds > DLWImperialWorldClock.UtcNowSeconds;
        internal static bool IsReady => Learned && !IsActive &&
            CooldownUntilUtcSeconds <= DLWImperialWorldClock.UtcNowSeconds;
        internal static int ActiveRemainingSeconds => Mathf.Max(0,
            Mathf.CeilToInt((float)(ActiveUntilUtcSeconds - DLWImperialWorldClock.UtcNowSeconds)));
        internal static int CooldownRemainingSeconds => Mathf.Max(0,
            Mathf.CeilToInt((float)(CooldownUntilUtcSeconds - DLWImperialWorldClock.UtcNowSeconds)));

        internal static void ApplyServer(DLWOnlineStealthSkillSnapshot snapshot)
        {
            if (snapshot == null || snapshot.revision < Revision)
                return;
            bool previousLearned = Learned;
            bool previousActive = IsActive;
            double previousActiveUntil = ActiveUntilUtcSeconds;
            double previousCooldownUntil = CooldownUntilUtcSeconds;
            Learned = snapshot.learned;
            Revision = Math.Max(0L, snapshot.revision);
            ActiveUntilUtcSeconds = ParseUtcSeconds(snapshot.activeUntil);
            CooldownUntilUtcSeconds = ParseUtcSeconds(snapshot.cooldownUntil);
            if (previousLearned != Learned || previousActive != IsActive ||
                Math.Abs(previousActiveUntil - ActiveUntilUtcSeconds) > 0.001d ||
                Math.Abs(previousCooldownUntil - CooldownUntilUtcSeconds) > 0.001d)
                Changed?.Invoke();
        }

        private static double ParseUtcSeconds(string value)
        {
            return DateTimeOffset.TryParse(value, out DateTimeOffset parsed)
                ? parsed.ToUnixTimeMilliseconds() / 1000d
                : 0d;
        }
    }

    internal sealed partial class DLWOnlineWorldRuntime : MonoBehaviour
    {
        private const string HeartbeatPath = "/dynasty/world/heartbeat";
        private const string HangarActionPath = "/dynasty/world/hangar/action";
        private const string CombatFirePath = "/dynasty/world/combat/fire";
        private const string SpeechPath = "/dynasty/world/speech";
        private const string ResourceDispatchPath = "/dynasty/world/resource-logistics/dispatch";
        private const string ResourceMinePath = "/dynasty/world/resource-fields/mine";
        private const string IceMeteorMinePath = "/dynasty/world/ice-reservoirs/mine";
        private const string FarmlandsHarvestPath = "/dynasty/world/farmlands/harvest";
        private const string FarmlandsProcessorDepositPath = "/dynasty/world/farmlands/processor/deposit";
        private const string FarmlandsProcessorWithdrawPath = "/dynasty/world/farmlands/processor/withdraw";
        private const string CapsuleCargoDiscardPath = "/dynasty/world/capsule-cargo/discard";
        private const string CapsuleCargoRearrangePath = "/dynasty/world/capsule-cargo/rearrange";
        private const string CapsuleCargoPickupPath = "/dynasty/world/capsule-cargo/pickup";
        private const string BlackOrbitPodTowPath = "/dynasty/world/black-orbit-vector/pod-tow";
        private const string MerchantBuyerInteractionPath = "/dynasty/world/merchant-buyers/interaction";
        private const string MerchantBuyerSellPath = "/dynasty/world/merchant-buyers/sell";
        private const string CentralMarketTradePath = "/dynasty/world/market/trade";
        private const string BlueprintPurchasePath = "/dynasty/world/blueprints/purchase";
        private const string StealthSkillPurchasePath = "/dynasty/world/skills/stealth/purchase";
        private const string StealthSkillActivatePath = "/dynasty/world/skills/stealth/activate";
        private const string ConstructionPlacePath = "/dynasty/world/construction/place";
        private const string ConstructionDestroyPath = "/dynasty/world/construction/destroy";
        private const string CapsuleResourcePath = "DynastyLegacy/dlw_player_emergency_capsule_v2";
        private const string CitizenCapsuleResourcePath =
            "DynastyLegacy/dlw_player_imperial_citizen_capsule_v1";
        private const string OutpostResourcePath = "DynastyLegacy/dlw_player_outpost_v3";
        private const float DesktopHeartbeatInterval = 0.25f;
        private const float MobileHeartbeatInterval = 0.4f;
        private const float FullSnapshotInterval = .8f;
        private const float RemoteMaximumSpeed = 1100f;
        private const float RemotePredictionLimit = 0.55f;
        private const float RemotePositionResponse = 13f;

        [Serializable]
        private sealed class HeartbeatPayload
        {
            public DLWFlightCommand flightCommand;
            public string token;
            public string connectionId;
            public string locationId;
            public string sceneName;
            public float x;
            public float y;
            public float facing;
            public long sequence;
            public bool motionOnly;
            public DLWOnlineCapsuleCargoSnapshot cargoBootstrap;
            public DLWOnlinePlayerHangarSnapshot hangarBootstrap;
        }

        [Serializable]
        private sealed class HeartbeatResponse
        {
            public DLWPilotingSnapshot piloting;
            public DLWCharacterEfficiencySnapshot characterEfficiency;
            public bool success;
            public bool heartbeatAccepted;
            public bool positionCorrected;
            public float authoritativeX;
            public float authoritativeY;
            public float authoritativeFacing;
            public string correctionReason;
            public string forcedLocationId;
            public string forcedSceneName;
            public bool observerMode;
            public string observedCharacterId;
            public string observedVehicleType;
            public string observedContractPhase;
            public string observedContractSectorId;
            public string observedContractWorkType;
            public string serverTime;
            public WorldSnapshot snapshot;
        }

        [Serializable]
        private sealed class WorldSnapshot
        {
            public string instanceId;
            public string locationId;
            public string sceneName;
            public long revision;
            public WorldPlayer[] players;
            public WorldEntity[] entities;
            public WorldSpeech[] speech;
            public DLWOnlineCombatEvent[] combatEvents;
            public DLWOnlineCapsuleCargoSnapshot capsuleCargo;
            public DLWOnlinePlayerHangarSnapshot playerHangar;
            public DLWOnlinePlayerStatusSnapshot playerStatus;
            public DLWOnlineStealthSkillSnapshot stealthSkill;
            public DLWOnlineImperialWalletSnapshot wallet;
        }

        [Serializable]
        private sealed class WorldPlayer
        {
            public string contractPhase;
            public string publicPlayerId;
            public string activeCharacterId;
            public string nickname;
            public string gender;
            public string ownerPublicPlayerId, controlState;
            public bool canReceiveContactRequests;
            public string dynastyName;
            public float x;
            public float y;
            public float facing;
            public long sequence;
            public string activeShipDefinitionId;
            public bool isCitizen;
            public bool isCloaked;
            public bool isSelf;
            public bool isCharacterNpc;
            public bool isOwnedBySelf;
            public string characterRole;
            public string activityState;
            public string npcSpriteResource;
            public int combatEntityId;
            public float health;
            public float maximumHealth;
            public string contactLabel;
            public string contactAffiliation;
            public bool contactClassificationKnown;
            public string contactClassification;
            public string contactEvidenceLevel;
            public string updatedAt;
        }

        [Serializable]
        private sealed class WorldEntity
        {
            public string entityId;
            public string locationId;
            public string entityType;
            public long revision;
            public PatrolState state;
        }

        [Serializable]
        private sealed class PatrolState
        {
            [Serializable]
            public sealed class FormationState { public float x, y, angle, radius; }
            public int shipId;
            public int combatEntityId;
            public string factionId;
            public string archetype;
            public string aiState;
            public float health;
            public float maximumHealth;
            public float shield;
            public float maximumShield;
            public string status;
            public string schedule;
            public string locationId;
            public string routeStage;
            public string stationObjectId;
            public string lineId;
            public string factionDisplayName;
            public string phase;
            public string currentStationId;
            public string destinationStationId;
            public int journeySequence;
            public int segmentIndex;
            public string routeDirection;
            public int routeIndex;
            public string routeLabel;
            public string routeMode;
            public string shipmentId;
            public long routeStartedUnix;
            public long routeEndsUnix;
            public float routeStartX;
            public float routeStartY;
            public float routeEndX;
            public float routeEndY;
            public int constructionStone;
            public int metalConcentrate;
            public int mineralConcentrate;
            public int neodymiumConcentrate;
            public int rawNeodymiumOre;
            public int purifiedWater;
            public int primaryGasClathrate;
            public int fuelGasConcentrate;
            public int ammoniaRefrigerant;
            public int compressedOxygen;
            public int expeditionRations;
            public int energyCells;
            public int energyCellCapacity;
            public int mechatronicKits;
            public int outputCapacity;
            public int cargoMetalConcentrate;
            public int cargoMineralConcentrate;
            public int cargoAmmoniaRefrigerant;
            public int capacityPerResource;
            public int droneNitrideComposite;
            public int completedBatches;
            public int vacuumGeocement;
            public int imperialFerrocrete;
            public int vacuumQuartzGlass;
            public int geocementCapacity;
            public int ferrocreteCapacity;
            public int quartzGlassCapacity;
            public int vacuumGeocementReady;
            public int imperialFerrocreteReady;
            public int vacuumQuartzGlassReady;
            public int cropBiomass;
            public int medicinalBiomass;
            public int technicalBiomass;
            public int food;
            public int medicinalConcentrate;
            public int plantFiber;
            public string sourceStationId;
            public string stationId;
            public string title;
            public string assignedTransportId;
            public string homeStationId;
            public string callsign;
            public string escortId;
            public string captainId;
            public string captainName;
            public string[] crewNpcIds;
            public int survivorCount;
            public string escapePodClassId;
            public string captainTitle;
            public string shipInstanceId;
            public string shipDefinitionId;
            public string visualMode;
            public string previousLocationId;
            public string nextLocationId;
            public int formationSlot;
            public FormationState formation;
            public bool isOwner;
            public string movementMode;
            public int reserveAmount;
            public int reserveCapacity;
            public bool visible;
            public string cargoResourceId;
            public int cargoAmount;
            public string nodeId;
            public string wreckId;
            public string sourceEntityId;
            public int sourceShipId;
            public string expeditionId;
            public string incidentStatus;
            public long destroyedAtUnix;
            public bool salvageAuthorized;
            public string resourceId;
            public int amount;
            public int capacity;
            public int remainingAmount;
            public int yieldAmount;
            public long depletedUntilUnix;
            public long revision;
            public int rawShipmentVersion;
            public DLWCentralProcessingLineSnapshot resourceLine;
            public DLWCentralProcessingLineSnapshot iceLine;
            public DLWCentralProcessingLineSnapshot agriculturalLine;
            public DLWCentralProcessingLineSnapshot carbonLine;
            public int rawCarbonaceousRock, rawSulfideOre, rawPhosphateRock;
            public int carbonConcentrate, sulfideConcentrate, phosphateConcentrate;
            public int rawStone;
            public int rawMetalOre;
            public int rawMineralRegolith;
            public int rawWaterIce;
            public int rawClathrateIce;
            public int rawAmmoniaIce;
            public string processingResourceId;
            public long processingStartedUnix;
            public long processingEndsUnix;
            public int processingDurationSeconds;
            public long lastProductionUnix;
            public int nextRecipeIndex;
            public long lastDeliveryUnix;
            public long lastRawDeliveryUnix;
            public long lastEnergyTransferUnix;
            public float x;
            public float y;
            public float velocityX;
            public float velocityY;
            public float startX, startY, targetX, targetY;
            public float angle;
            public float angularVelocity;
            public long lastMovementUnix;
            public string navigationMode;
            public string objectId;
            public float stateEndsUnix;
            public float nextAttackUnix;
            public int targetUserId;
            public string projectileId;
            public int ownerCombatEntityId;
            public float damage;
            public float spawnedAtUnix;
            public double expiresAtUnix;
            public string transitId;
            public string role;
            public string ownerCharacterId;
            public long startedAtUnix;
            public long completesAtUnix;
            public long portalExpiresAtUnix;
            public long startedAtUnixMs;
            public long completesAtUnixMs;
            public long portalExpiresAtUnixMs;
            public float portalDiameter;
            public int spawnIndex;
            public string homeLocationId;
            public string[] acceptedResources;
            public string[] cargoResourceIds;
            public int[] cargoAmounts;
            public int cargoWeight;
            public int cargoCapacity;
            public string outpostId;
            public string blueprintId;
            public string constructionProjectId;
            public bool commissioned;
            public string ownerPublicPlayerId;
            public string ownerNickname;
            public string ownerDynastyName;
            public int storageCapacity;
            public int storedUnits;
            public string[] resourceIds;
            public int[] amounts;
            public string[] exportResourceIds;
            public long inventoryRevision;
        }

        [Serializable]
        private sealed class ResourceMinePayload
        {
            public string transactionId;
            public string characterId;
            public string token;
            public string nodeId;
            public int requestedAmount;
        }

        [Serializable]
        internal sealed class ProfessionExtractionReward
        {
            public string characterId;
            public float gained;
            public DLWProfessionSkillProgress progress;
        }

        [Serializable]
        private sealed class ResourceMineResponse
        {
            public ProfessionExtractionReward professionReward;
            public DLWIceStationStorageSnapshot stationStorage;
            public DLWCharacterEfficiencySnapshot characterEfficiency;
            public float retryAfterSeconds;
            public float extractionDurationSeconds;
            public long nextExtractionAtUnixMs;
            public bool success;
            public int added;
            public string serverTime;
            public PatrolState node;
            public DLWOnlineCapsuleCargoSnapshot capsuleCargo;
        }

        [Serializable]
        private sealed class FarmlandsProcessorTransferPayload
        {
            public string token;
            public string characterId;
            public string transactionId;
        }

        [Serializable]
        private sealed class FarmlandsProcessorTransferResponse
        {
            public ProfessionExtractionReward professionReward;
            public bool success;
            public int transferred;
            public string serverTime;
            public PatrolState production;
            public DLWOnlineCapsuleCargoSnapshot capsuleCargo;
        }

        [Serializable]
        private sealed class CapsuleCargoDiscardPayload
        {
            public string token;
            public int slotIndex;
        }

        [Serializable]
        private sealed class CapsuleCargoDiscardResponse
        {
            public bool success;
            public int slotIndex;
            public int discardedAmount;
            public string resourceId;
            public string serverTime;
            public DLWOnlineCapsuleCargoSnapshot capsuleCargo;
        }

        [Serializable]
        private sealed class CapsuleCargoRearrangePayload
        {
            public string token;
            public string operation;
            public int sourceSlotIndex;
            public int targetSlotIndex;
            public int gridX;
            public int gridY;
            public bool rotated;
        }

        [Serializable]
        private sealed class CapsuleCargoRearrangeResponse
        {
            public bool success;
            public int targetSlotIndex;
            public string serverTime;
            public DLWOnlineCapsuleCargoSnapshot capsuleCargo;
        }

        [Serializable]
        private sealed class CapsuleCargoPickupPayload { public string token; public string entityId; }

        [Serializable]
        private sealed class CapsuleCargoPickupResponse
        {
            public bool success;
            public int pickedAmount;
            public int remainingAmount;
            public string serverTime;
            public DLWOnlineCapsuleCargoSnapshot capsuleCargo;
        }

        [Serializable]
        private sealed class BlackOrbitPodTowPayload
        {
            public string token;
            public string podEntityId;
            public string mode;
            public string transactionId;
        }

        [Serializable]
        private sealed class BlackOrbitPodTowResponse
        {
            public bool success;
            public bool replayed;
            public string error;
        }

        [Serializable]
        private sealed class HangarActionPayload
        {
            public string characterId;
            public string token;
            public string connectionId;
            public string transactionId;
            public string operation;
            public string definitionId;
            public string moduleId;
            public int slotIndex;
            public int moduleSlotIndex;
            public long expectedRevision;
            public int maximumRepairCost = -1;
            public string adTicket;
        }

        [Serializable]
        private sealed class AsyaRepairAdPreparation
        {
            public bool success, adVerified;
            public string adTicket;
        }

        [Serializable]
        private sealed class RepairQuote { public int solars, scrap; }

        [Serializable]
        private sealed class ScrapPickupBreakdown { public int baseAmount, bonusAmount; }

        [Serializable]
        private sealed class HangarActionResponse
        {
            public RepairQuote repairQuote;
            public DLWPilotingSnapshot piloting;
            public bool success;
            public string error;
            public string operation;
            public int affectedSlotIndex;
            public ScrapPickupBreakdown scrapPickup;
            public string serverTime;
            public DLWOnlinePlayerHangarSnapshot playerHangar;
            public DLWOnlineCapsuleCargoSnapshot capsuleCargo;
            public DLWOnlineImperialWalletSnapshot wallet;
        }

        [Serializable]
        private sealed class StealthSkillActionPayload
        {
            public string token;
            public string connectionId;
            public string transactionId;
        }

        [Serializable]
        private sealed class StealthSkillActionResponse
        {
            public bool success;
            public string error;
            public bool alreadyOwned;
            public int chargedSolars;
            public int retryAfterSeconds;
            public string serverTime;
            public DLWOnlineStealthSkillSnapshot skill;
            public DLWOnlineImperialWalletSnapshot wallet;
        }

        [Serializable]
        private sealed class CombatFirePayload
        {
            public string token;
            public string connectionId;
            public string transactionId;
            public int targetCombatEntityId;
            public string targetPlayerId;
            public float startX;
            public float startY;
            public float targetX;
            public float targetY;
            public float directionX;
            public float directionY;
        }

        [Serializable]
        private sealed class MerchantBuyerSellPayload
        {
            public string token;
            public int shipId;
            public string resourceId;
            public int amount;
            public string transactionId;
        }

        [Serializable]
        private sealed class MerchantBuyerInteractionPayload
        {
            public string token;
            public int shipId;
            public bool active;
        }

        [Serializable]
        private sealed class MerchantBuyerInteractionResponse
        {
            public bool success;
            public string serverTime;
            public PatrolState buyer;
        }

        [Serializable]
        private sealed class MerchantBuyerSellResponse
        {
            public DLWIceStationStorageSnapshot stationStorage;
            public bool success;
            public int soldAmount;
            public int paidSolars;
            public long paidMilliSolars;
            public string serverTime;
            public DLWOnlineCapsuleCargoSnapshot capsuleCargo;
            public DLWOnlineImperialWalletSnapshot wallet;
            public PatrolState buyer;
        }

        [Serializable] private sealed class IceStationSalePayload
        {
            public string token, characterId, nodeId, transactionId;
            public int amount;
        }
        private static readonly Dictionary<string,IceStationSalePayload> PendingIceSales = new Dictionary<string,IceStationSalePayload>();
        private static string pendingIceSalesSession;
        private bool iceSaleInFlight;

        internal static bool TrySellIceStation(string nodeId, int amount,
            Action<bool, DLWIceStationStorageSnapshot, int, double> completed)
        {
            if (!CanUseServerWorld || I.iceSaleInFlight || string.IsNullOrEmpty(nodeId) || amount<=0) return false;
            string token=ProfileService.GetCurrentSessionToken(), character=DLWOnlineCharacterRosterService.ActiveCharacterId;
            if (string.IsNullOrEmpty(character)) return false;
            if (pendingIceSalesSession!=token) { PendingIceSales.Clear(); pendingIceSalesSession=token; }
            string key=character+"|"+nodeId;
            if(!PendingIceSales.TryGetValue(key,out var payload))
            {
                payload=new IceStationSalePayload { token=token,characterId=character,nodeId=nodeId,
                    amount=amount,transactionId=Guid.NewGuid().ToString("N") };
                PendingIceSales[key]=payload;
            }
            I.StartCoroutine(I.SellIceStation(payload,completed));
            return true;
        }

        private IEnumerator SellIceStation(IceStationSalePayload payload,
            Action<bool, DLWIceStationStorageSnapshot, int, double> completed)
        {
            iceSaleInFlight=true;
            MerchantBuyerSellResponse result=null;
            try
            {
                for(int attempt=0;attempt<3;attempt++)
                {
                    using var request=CreateJsonRequest("/dynasty/world/resource-station/sell",JsonUtility.ToJson(payload));
                    request.timeout=8;
                    yield return request.SendWebRequest();
                    if(payload.token!=ProfileService.GetCurrentSessionToken() || payload.characterId!=DLWOnlineCharacterRosterService.ActiveCharacterId) break;
                    if(!BackendEndpoints.RequestFailed(request))
                    {
                        try { result=JsonUtility.FromJson<MerchantBuyerSellResponse>(request.downloadHandler.text); } catch(ArgumentException) { }
                        if(result!=null && result.success && result.stationStorage?.characterId==payload.characterId && result.stationStorage.nodeId==payload.nodeId)
                        {
                            PendingIceSales.Remove(payload.characterId+"|"+payload.nodeId);
                            DLWImperialWorldClock.ApplyServerIso8601(result.serverTime);
                            DLWImperialCurrencyService.ApplyServer(result.wallet);
                            if(result.buyer!=null && DLWOnlineMerchantBuyerRegistry.All.TryGetValue(result.buyer.shipId,out var knownBuyer) &&
                                knownBuyer.RouteStartedUnix==result.buyer.routeStartedUnix && knownBuyer.RouteEndsUnix==result.buyer.routeEndsUnix)
                                knownBuyer.CargoWeight=Mathf.Max(knownBuyer.CargoWeight,result.buyer.cargoWeight);
                            nextHeartbeatAt=0;
                            break;
                        }
                        result=null;
                    }
                    else if(request.responseCode>=400 && request.responseCode<500 && request.responseCode!=408)
                    { PendingIceSales.Remove(payload.characterId+"|"+payload.nodeId); break; }
                    if(attempt<2) yield return new WaitForSecondsRealtime(.5f);
                }
            }
            finally { iceSaleInFlight=false; }
            double paidSolars = result != null && result.paidMilliSolars > 0
                ? result.paidMilliSolars / 1000d : result?.paidSolars ?? 0;
            completed?.Invoke(result!=null,result?.stationStorage,result?.soldAmount??0,paidSolars);
        }

        [Serializable]
        private sealed class CentralMarketTradePayload
        {
            public string token;
            public string operation;
            public string resourceId;
            public int quantity;
            public string transactionId;
        }

        [Serializable]
        private sealed class CentralMarketTradeResponse
        {
            public bool success;
            public int quantity;
            public int totalPrice;
            public string serverTime;
            public DLWOnlineCapsuleCargoSnapshot capsuleCargo;
            public DLWOnlineImperialWalletSnapshot wallet;
        }

        [Serializable]
        private sealed class BlueprintPurchasePayload
        {
            public string token;
            public string blueprintId;
            public string transactionId;
        }

        [Serializable]
        private sealed class BlueprintPurchaseResponse
        {
            public bool success;
            public string error;
            public int price;
            public string serverTime;
            public DLWOnlineCapsuleCargoSnapshot capsuleCargo;
            public DLWOnlineImperialWalletSnapshot wallet;
        }

        [Serializable]
        private sealed class ConstructionPlacePayload
        {
            public string token;
            public string blueprintId;
            public string locationId;
            public float x;
            public float y;
            public float angle;
            public string transactionId;
        }

        [Serializable]
        private sealed class ConstructionPlaceResponse
        {
            public bool success;
            public string entityId;
            public string serverTime;
            public PatrolState outpost;
            public DLWOnlineCapsuleCargoSnapshot capsuleCargo;
        }

        [Serializable]
        private sealed class ConstructionDestroyPayload
        {
            public string token;
            public string entityId;
            public string transactionId;
        }

        [Serializable]
        private sealed class ConstructionDestroyResponse
        {
            public bool success;
            public string error;
            public string entityId;
            public string serverTime;
        }

        [Serializable]
        private sealed class ResourceDispatchPayload
        {
            public string token;
            public int carrierShipId;
            public string shipmentId;
            public int constructionStone;
            public int metalConcentrate;
            public int mineralConcentrate;
        }

        [Serializable]
        private sealed class ResourceDispatchResponse
        {
            public bool success;
            public string serverTime;
            public PatrolState state;
        }

        [Serializable]
        private sealed class WorldSpeech
        {
            public long id;
            public string publicPlayerId;
            public string nickname;
            public string text;
            public bool isSelf;
            public string createdAt;
            public string expiresAt;
        }

        [Serializable]
        private sealed class SpeechPayload
        {
            public string token;
            public string text;
        }

        [Serializable]
        private sealed class SpeechResponse
        {
            public bool success;
            public long id;
            public string text;
            public string expiresAt;
            public string serverTime;
        }

        private sealed class RemoteAvatar
        {
            internal string PlayerId;
            internal string Nickname;
            internal string DynastyName;
            internal string RequestedShipDefinitionId;
            internal WorldPlayer Snapshot;
            internal RectTransform Root;
            internal RectTransform Body;
            internal Image Image;
            internal TMP_Text Name;
            internal DLWWorldInteractionTarget InteractionTarget;
            internal string ShipDefinitionId;
            internal Vector2 TargetPosition;
            internal Vector2 DisplayPosition;
            internal Vector2 VisualHalfExtents = new Vector2(140f, 90f);
            internal float TargetFacing;
            internal Vector2 EstimatedVelocity;
            internal float LastSampleAt;
            internal bool FishNetDriven;
            internal bool ContractNpc;
            internal bool IsCitizen;
            internal bool IsCloaked;
            internal bool ViewVisible;
            internal float LastFishNetAt;
            internal uint LastFishNetSequence;
            internal float SpriteRotationOffset;
            internal double LastHttpSampleUtc;
            internal float HttpPredictionWindow;
        }

        private sealed class SpeechBubble
        {
            internal RectTransform Root;
            internal TMP_Text Text;
            internal string PlayerId;
            internal double ExpiresUtcSeconds;
        }

        private sealed class SocialSpeechCloud
        {
            internal RectTransform Root, Target;
            internal float ConfirmedUntil;
        }

        private sealed class PlayerOutpostView
        {
            internal RectTransform Root;
        }

        private readonly Dictionary<string, RemoteAvatar> remotePlayers = new Dictionary<string, RemoteAvatar>();
        private readonly Dictionary<string, SpeechBubble> speechBubbles = new Dictionary<string, SpeechBubble>();
        private readonly Dictionary<string, SocialSpeechCloud> socialSpeechClouds = new Dictionary<string, SocialSpeechCloud>();
        private DLWSocialProgressRingGraphic socialProgressRing;
        private DLWCharacterSocialActivity ringActivity;
        private float ringReceivedAt, ringNextPoll;
        private bool ringRequestPending;
        private int ringGeneration;
        private string ringCharacterId;
        private string ringTransactionId;
        private float ringDisplayedProgress;
        private readonly Dictionary<string, long> lastSpeechIds = new Dictionary<string, long>();
        private readonly HashSet<string> snapshotPlayerIds = new HashSet<string>();
        private readonly HashSet<string> cloakedPlayerIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, PlayerOutpostView> playerOutposts =
            new Dictionary<string, PlayerOutpostView>(StringComparer.Ordinal);
        private readonly HashSet<string> snapshotOutpostIds = new HashSet<string>();

        private DLWPlayerCapsuleController localCapsule;
        private RectTransform localCapsuleRect;
        private RectTransform worldRoot;
        private RectTransform remoteLayer;
        private Canvas composerCanvas;
        private GameObject composerClosed;
        private GameObject composerOpen;
        private TMP_InputField composerInput;
        private GameObject stealthHudRoot;
        private Button stealthHudButton;
        private TMP_Text stealthHudLabel;
        private float nextStealthHudRefreshAt;
        private string stealthHudNotice = string.Empty;
        private float stealthHudNoticeUntil;
        private string sceneName;
        private string locationId;
        private float nextHeartbeatAt;
        private float lastSuccessfulSnapshotAt = -999f;
        private readonly string connectionId = Guid.NewGuid().ToString("N");
        private long sequence;
        private bool requestInFlight;
        private int consecutiveHeartbeatFailures;
        private bool speechInFlight;
        private bool resourceDispatchInFlight;
        private bool resourceMineInFlight;
        private bool farmlandsHarvestInFlight;
        private bool farmlandsProcessorTransferInFlight;
        private bool cargoDiscardInFlight;
        private bool cargoRearrangeInFlight;
        private bool cargoPickupInFlight;
        private bool blackOrbitPodTowInFlight;
        private bool hangarActionInFlight;
        private bool combatFireInFlight;
        private bool merchantBuyerInteractionInFlight;
        private bool merchantBuyerSaleInFlight;
        private bool centralMarketTradeInFlight;
        private bool blueprintPurchaseInFlight;
        private bool constructionPlaceInFlight;
        private bool constructionDestroyInFlight;
        private bool stealthActionInFlight;
        private bool contractObserverMode;
        private bool contractReentryRestoreInFlight;

        internal static DLWOnlineWorldRuntime I { get; private set; }
        internal static bool CanUseServerWorld => I != null && ProfileService.I != null &&
            !string.IsNullOrWhiteSpace(ProfileService.I.CurrentSessionToken);
        internal static bool HasFreshServerSnapshot => CanUseServerWorld &&
            Time.unscaledTime - I.lastSuccessfulSnapshotAt <= 5f;
        internal static int SectorOnlineCount => HasFreshServerSnapshot ? I.snapshotPlayerIds.Count + 1 : -1;
        internal static string CurrentLocationId => I != null ? I.locationId : string.Empty;
        internal static string CurrentConnectionId => I != null ? I.connectionId : string.Empty;
        internal static bool HasBoundRealtimeLocation => I != null && I.localCapsuleRect != null &&
            !string.IsNullOrWhiteSpace(I.locationId) && !string.IsNullOrWhiteSpace(I.sceneName);
        internal static bool IsHangarActionInFlight => I != null && I.hangarActionInFlight;
        internal static bool IsFarmlandsProcessorTransferInFlight =>
            I != null && I.farmlandsProcessorTransferInFlight;
        internal static bool IsStealthActionInFlight => I != null && I.stealthActionInFlight;
        internal static bool IsObservingContract => I != null && I.contractObserverMode;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Application.isBatchMode || FindAnyObjectByType<DLWOnlineWorldRuntime>() != null)
                return;
            GameObject host = new GameObject("DLW_OnlineWorldRuntime");
            PersistentObjectUtility.DontDestroyOnLoad(host);
            host.AddComponent<DLWOnlineWorldRuntime>();
        }

        private void Awake()
        {
            I = this;
            DLWFactionArmedForcesRuntime.EnsureInstalled();
            DLWStealthSkillService.Changed += OnStealthSkillChanged;
            SceneManager.sceneLoaded += OnSceneLoaded;
            BeginSceneBinding(SceneManager.GetActiveScene());
        }

        private void OnDestroy()
        {
            DLWStealthSkillService.Changed -= OnStealthSkillChanged;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (I == this) I = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            BeginSceneBinding(scene);
        }

        private void BeginSceneBinding(Scene scene)
        {
            StopAllCoroutines();
            developerTeleportInFlight = false;
            requestInFlight = false;
            speechInFlight = false;
            combatFireInFlight = false;
            farmlandsProcessorTransferInFlight = false;
            merchantBuyerInteractionInFlight = false;
            blueprintPurchaseInFlight = false;
            constructionPlaceInFlight = false;
            constructionDestroyInFlight = false;
            stealthActionInFlight = false;
            contractReentryRestoreInFlight = false;
            lastSuccessfulSnapshotAt = -999f;
            ClearSceneVisuals();
            sceneName = scene.name;
            locationId = ResolveLocationId(sceneName);
            if (string.IsNullOrWhiteSpace(locationId))
                return;
            StartCoroutine(BindSceneWhenReady());
        }

        private IEnumerator BindSceneWhenReady()
        {
            for (int attempt = 0; attempt < 240; attempt++)
            {
                DLWPlayerCapsuleController[] capsules = FindObjectsByType<DLWPlayerCapsuleController>(FindObjectsInactive.Exclude);
                for (int i = 0; i < capsules.Length; i++)
                {
                    if (capsules[i] != null && capsules[i].gameObject.scene.name == sceneName)
                    {
                        localCapsule = capsules[i];
                        break;
                    }
                }
                if (localCapsule != null)
                    break;
                yield return null;
            }

            if (localCapsule == null)
                yield break;
            localCapsuleRect = localCapsule.transform as RectTransform;
            worldRoot = localCapsuleRect != null ? localCapsuleRect.parent as RectTransform : null;
            if (worldRoot == null)
                yield break;

            bool pendingCharacterTransferApplied =
                DLWCharacterControlTransfer.TryApply(sceneName, localCapsule);

            CreateRemoteLayer();
            CreateComposer();
            CreateStealthHud();
            localCapsule.ApplyStealthVisual(DLWStealthSkillService.IsActive);
            nextHeartbeatAt = Time.unscaledTime + 0.75f;
            if (!pendingCharacterTransferApplied)
                StartCoroutine(RestoreContractObserverOnReentry());
        }

        private IEnumerator RestoreContractObserverOnReentry()
        {
            contractReentryRestoreInFlight = true;
            bool rosterLoaded = false;
            yield return DLWOnlineCharacterRosterService.Refresh((success, error) =>
            {
                rosterLoaded = success;
            });
            contractReentryRestoreInFlight = false;

            if (rosterLoaded &&
                DLWOnlineCharacterRosterService.TryGetActive(out DLWOnlineCharacterRecord active) &&
                active != null && (active.busyReason == "imperial-contract" || active.busyReason == "social" || active.busyReason == "selfcare" || active.busyReason == "ice-mining" || active.busyReason == "geology"))
            {
                // Restore observation before the first world heartbeat. This prevents a
                // normal player capsule from appearing for a character already controlled
                // by the contract NPC, and also moves the camera to that character's scene.
                if (!DLWCharacterControlTransfer.Begin(active, out string transferError))
                    Debug.LogWarning("[DynastyLegacy] Contract re-entry restore failed: " + transferError);
            }

            // Restore the indoor presentation before publishing a new outside spawn.
            if (rosterLoaded && DLWOnlineCharacterRosterService.TryGetActive(out var resident) &&
                resident != null && !resident.isBusy && resident.sceneName == sceneName)
            {
                if (!DLWResidentialHiveRuntime.TryRestoreFromServer(localCapsule, new Vector2(resident.x, resident.y)))
                    DLWCrewTavernRuntime.TryRestoreFromServer(localCapsule, new Vector2(resident.x, resident.y));
            }

            nextHeartbeatAt = 0f;
        }

        private void Update()
        {
            UpdateRemotePlayers();
            UpdateSpeechBubbles();
            UpdateSocialSpeechClouds();
            if (Time.unscaledTime >= nextStealthHudRefreshAt)
            {
                nextStealthHudRefreshAt = Time.unscaledTime + 0.25f;
                RefreshStealthHud();
            }
            if (localCapsuleRect == null || contractReentryRestoreInFlight || requestInFlight || developerTeleportInFlight ||
                Time.unscaledTime < nextHeartbeatAt)
                return;

            ProfileService profileService = ProfileService.I;
            string token = profileService != null ? profileService.CurrentSessionToken : string.Empty;
            if (string.IsNullOrWhiteSpace(token))
            {
                nextHeartbeatAt = Time.unscaledTime + 2f;
                return;
            }

            bool forceSnapshot = nextHeartbeatAt <= 0f;
            nextHeartbeatAt = Time.unscaledTime +
                (Application.isMobilePlatform ? MobileHeartbeatInterval : DesktopHeartbeatInterval);
            StartCoroutine(SendHeartbeat(token, forceSnapshot));
        }

        private IEnumerator SendHeartbeat(string token, bool forceSnapshot)
        {
            requestInFlight = true;
            try
            {
                double requestStartedRealtime = Time.realtimeSinceStartupAsDouble;
                HeartbeatPayload payload = new HeartbeatPayload
                {
                    flightCommand = localCapsule != null ? localCapsule.CaptureFlightCommand() : null,
                    token = token,
                    connectionId = connectionId,
                    locationId = locationId,
                    sceneName = sceneName,
                    x = localCapsuleRect != null ? localCapsuleRect.anchoredPosition.x : 0f,
                    y = localCapsuleRect != null ? localCapsuleRect.anchoredPosition.y : 0f,
                    facing = localCapsuleRect != null ? localCapsuleRect.localEulerAngles.z : 0f,
                    sequence = ++sequence,
                    motionOnly = !forceSnapshot && DLWPlayerShipHangarService.HasServerState &&
                        Time.unscaledTime - lastSuccessfulSnapshotAt < FullSnapshotInterval,
                    cargoBootstrap = null,
                    hangarBootstrap = DLWPlayerShipHangarService.HasServerState
                        ? null
                        : DLWPlayerShipHangarService.CaptureMigrationBootstrap()
                };
                using UnityWebRequest request = CreateJsonRequest(HeartbeatPath, JsonUtility.ToJson(payload));
                long requestStarted = global::Dynasty.Legacy.DLWRequestTimingDiagnostics.Begin();
                yield return request.SendWebRequest();
                global::Dynasty.Legacy.DLWRequestTimingDiagnostics.End(HeartbeatPath, requestStarted, request);
                if (token != ProfileService.GetCurrentSessionToken() ||
                    (payload.flightCommand != null && payload.flightCommand.characterId !=
                        DLWOnlineCharacterRosterService.ActiveCharacterId))
                    yield break;
                if (BackendEndpoints.RequestFailed(request))
                {
                    consecutiveHeartbeatFailures = Mathf.Min(consecutiveHeartbeatFailures + 1, 4);
                    nextHeartbeatAt = Time.unscaledTime + Mathf.Pow(2f, consecutiveHeartbeatFailures - 1) * 0.5f;
                    if (consecutiveHeartbeatFailures == 1)
                        Debug.LogWarning("[DynastyWorld] Heartbeat failed: " + request.error);
                    if (request.responseCode == 401 && ProfileService.I != null)
                        yield return ProfileService.I.RecoverServerSession(token);
                    yield break;
                }
                string responseJson = request.downloadHandler.text;
                bool observerStateProvided = !string.IsNullOrWhiteSpace(responseJson) &&
                    responseJson.IndexOf("\"observerMode\"", StringComparison.Ordinal) >= 0;
                HeartbeatResponse response = JsonUtility.FromJson<HeartbeatResponse>(responseJson);
                if (response != null && response.success)
                {
                    consecutiveHeartbeatFailures = 0;
                    if (response.correctionReason == "stale-sequence" &&
                        response.snapshot?.players != null &&
                        response.snapshot.locationId == locationId && response.snapshot.sceneName == sceneName)
                    {
                        foreach (WorldPlayer player in response.snapshot.players)
                        {
                            if (player == null || !player.isSelf) continue;
                            sequence = Math.Max(sequence, player.sequence);
                            break;
                        }
                    }
                    DLWImperialWorldClock.ApplyServerIso8601(response.serverTime, requestStartedRealtime);
                    DLWCharacterEfficiencyService.Apply(response.characterEfficiency, token);
                    DLWPilotingService.Apply(response.piloting, token, payload.flightCommand?.characterId);
                    ApplyContractObserver(response, observerStateProvided);
                    bool forcedSceneChanged = !string.IsNullOrWhiteSpace(response.forcedSceneName) &&
                        !string.Equals(response.forcedSceneName, sceneName, StringComparison.Ordinal);
                    bool forcedLocationChanged = !string.IsNullOrWhiteSpace(response.forcedLocationId) &&
                        !string.Equals(response.forcedLocationId, locationId, StringComparison.Ordinal);
                    if (forcedSceneChanged || forcedLocationChanged)
                    {
                        if (response.snapshot != null)
                        {
                            DLWPlayerShipHangarService.ApplyServer(response.snapshot.playerHangar);
                            DLWPlayerStatusService.ApplyServer(response.snapshot.playerStatus);
                            DLWOnlineCapsuleCargoRuntime.Apply(response.snapshot.capsuleCargo);
                            DLWImperialCurrencyService.ApplyServer(response.snapshot.wallet);
                            DLWStealthSkillService.ApplyServer(response.snapshot.stealthSkill);
                        }
                        bool patrolTeleportArrival = response.observerMode &&
                            string.Equals(response.observedContractWorkType, "patrol", StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(response.observedContractPhase, "to_patrol_outpost", StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(response.observedContractSectorId, "15", StringComparison.Ordinal);
                        if (patrolTeleportArrival)
                            DLWImperialTeleportNetwork.PrepareServerArrival(response.forcedLocationId);
                        else if (!string.IsNullOrWhiteSpace(response.forcedLocationId))
                        {
                            DLWTransitArrivalMemory.Clear();
                            PlayerPrefs.SetString(DynastyOrbitCatalog.SelectedEntryNodeKey,
                                response.forcedLocationId);
                            PlayerPrefs.Save();
                        }
                        SceneManager.LoadScene(string.IsNullOrWhiteSpace(response.forcedSceneName)
                            ? sceneName : response.forcedSceneName);
                        yield break;
                    }
                    if (response.positionCorrected && localCapsule != null && !response.observerMode)
                    {
                        bool immediateCorrection = string.Equals(response.correctionReason, "sector-entry",
                            StringComparison.Ordinal) || string.Equals(response.correctionReason,
                            "connection-resync", StringComparison.Ordinal) ||
                            string.Equals(response.correctionReason, "contract-release", StringComparison.Ordinal) ||
                            string.Equals(response.correctionReason, "piloting-recovery", StringComparison.Ordinal) ||
                            string.Equals(response.correctionReason, "character-changed", StringComparison.Ordinal);
                        bool dockedMiner = response.correctionReason == "ice-mining" &&
                            localCapsule.StationEntryTraversal != null &&
                            DLWStationEntryRuntime.Get(localCapsule.StationEntryTraversal).IsDockedFor(localCapsule);
                        bool dockedGeologist = response.correctionReason == "geology" &&
                            DLWGeologyRuntime.IsDockedAt(localCapsule,new Vector2(response.authoritativeX,response.authoritativeY));
                        if (!dockedMiner && !dockedGeologist)
                        {
                            bool preserveManualIntent = response.correctionReason == "speed-limit" ||
                                response.correctionReason == "stale-sequence" ||
                                response.correctionReason == "connection-resync" ||
                                response.correctionReason == "sector-entry";
                            localCapsule.ApplyServerPositionCorrection(
                                new Vector2(response.authoritativeX, response.authoritativeY), immediateCorrection,
                                preserveManualIntent);
                        }
                    }
                    ApplySnapshot(response.snapshot, response.heartbeatAccepted || response.positionCorrected);
                }
            }
            finally
            {
                requestInFlight = false;
            }
        }

        private void ApplyContractObserver(HeartbeatResponse response, bool observerStateProvided)
        {
            if (response == null || !observerStateProvided) return;
            contractObserverMode = response.observerMode;
            localCapsule?.SetContractObserverMode(response.observerMode, response.observedVehicleType,
                response.observedContractSectorId, response.observedContractWorkType,
                response.observedContractPhase);
            SetSocialSpeechCloud("local", localCapsuleRect, response.observerMode &&
                response.observedContractWorkType == "social" && response.observedContractPhase == "social_talk");
            if (response.observerMode)
                localCapsule?.ApplyContractObserverSample(
                    new Vector2(response.authoritativeX, response.authoritativeY), response.authoritativeFacing,
                    DateTimeOffset.TryParse(response.serverTime, out var sampleTime)
                        ? sampleTime.ToUnixTimeMilliseconds() : 0L);
            if (response.observerMode && DLWGlobalNavigationService.IsActive)
                DLWGlobalNavigationService.Cancel(response.observedContractWorkType == "social" ?
                    "Персонаж направляется на встречу или беседует." : "Персонажем управляет контрактный NPC.");
        }

        private void ApplySnapshot(WorldSnapshot snapshot, bool heartbeatSynchronized)
        {
            if (snapshot == null || snapshot.locationId != locationId || snapshot.sceneName != sceneName)
                return;
            if (!heartbeatSynchronized)
                return;
            lastSuccessfulSnapshotAt = Time.unscaledTime;

            snapshotPlayerIds.Clear();
            cloakedPlayerIds.Clear();
            snapshotOutpostIds.Clear();
            DLWPlayerShipHangarService.ApplyServer(snapshot.playerHangar);
            DLWPlayerStatusService.ApplyServer(snapshot.playerStatus);
            DLWOnlineCapsuleCargoRuntime.Apply(snapshot.capsuleCargo);
            DLWImperialCurrencyService.ApplyServer(snapshot.wallet);
            DLWStealthSkillService.ApplyServer(snapshot.stealthSkill);
            localCapsule?.ApplyStealthVisual(DLWStealthSkillService.IsActive);
            DLWOnlineCentralProcessorRuntime.BeginSnapshot();
            DLWOnlineCarbonDepot.BeginSnapshot();
            DLWCarbonConvoyVisual.BeginSnapshot();
            DLWOnlineResourceCargoRuntime.BeginSnapshot();
            DLWOnlineIceCargoRuntime.BeginSnapshot();
            DLWOnlineIceTankerRuntime.BeginSnapshot();
            DLWOnlineFuelStationRuntime.BeginSnapshot();
            DLWOnlineFuelTransportRuntime.BeginSnapshot();
            DLWOnlineMechatronicsProductionRuntime.BeginSnapshot();
            DLWOnlineAcademySynthesisStorageRuntime.BeginSnapshot();
            DLWOnlineConstructionMaterialsStorageRuntime.BeginSnapshot();
            DLWOnlineVacuumGlassProductionRuntime.BeginSnapshot();
            DLWOnlineConstructionMaterialsProcessorRuntime.BeginSnapshot();
            DLWOnlineAgriculturalCargoRuntime.BeginSnapshot();
            DLWOnlineAgriculturalFeederRuntime.BeginSnapshot();
            DLWOnlineMerchantBuyerRegistry.BeginSnapshot();
            DLWOnlineMerchantWarehouseRuntime.BeginSnapshot();
            DLWFreeMeridianOnlineRegistry.BeginSnapshot();
            DLWOnlineCaptainEscortRegistry.BeginSnapshot();
            DLWJettisonedCargoRegistry.BeginSnapshot();
            DLWShipWreckRegistry.BeginSnapshot();
            DLWImperialEscapePodRegistry.BeginSnapshot();
            DLWFreeMeridianEscapePodRegistry.BeginSnapshot();
            DLWEternalShadowsEscapeCapsuleRegistry.BeginSnapshot();
            DLWEchoPortalVisualRegistry.BeginSnapshot();
            DLWBlackOrbitSolarVectorRegistry.BeginSnapshot();
            DLWRimwardNomadsRegistry.BeginSnapshot();
            if (snapshot.players != null)
            {
                for (int i = 0; i < snapshot.players.Length; i++)
                {
                    WorldPlayer player = snapshot.players[i];
                    if (player == null || player.isSelf || string.IsNullOrWhiteSpace(player.publicPlayerId))
                        continue;
                    snapshotPlayerIds.Add(player.publicPlayerId);
                    if (player.isCloaked)
                        cloakedPlayerIds.Add(player.publicPlayerId);
                    ApplyRemotePlayer(player);
                }
            }

            if (snapshot.combatEvents != null)
            {
                for (int i = 0; i < snapshot.combatEvents.Length; i++)
                    DLWPlayerCombatRuntime.ApplyOnlineEvent(snapshot.combatEvents[i]);
            }

            List<string> stale = null;
            foreach (KeyValuePair<string, RemoteAvatar> pair in remotePlayers)
            {
                if (snapshotPlayerIds.Contains(pair.Key))
                    continue;
                stale ??= new List<string>();
                stale.Add(pair.Key);
            }
            if (stale != null)
            {
                for (int i = 0; i < stale.Count; i++)
                    RemoveRemotePlayer(stale[i]);
            }

            if (snapshot.entities != null)
            {
                for (int i = 0; i < snapshot.entities.Length; i++)
                {
                    WorldEntity entity = snapshot.entities[i];
                    if (entity?.state == null)
                        continue;
                    if (entity.entityType == "echo_portal")
                    {
                        DLWEchoPortalVisualRegistry.Apply(remoteLayer, entity.entityId, entity.state.role,
                            entity.state.x, entity.state.y, entity.state.startedAtUnixMs,
                            entity.state.completesAtUnixMs, entity.state.portalExpiresAtUnixMs,
                            entity.state.portalDiameter);
                    }
                    else if (entity.entityType == "patrol_ship")
                    {
                        DLWImperialPatrolRuntimeState.ApplyServerHealth(entity.state.shipId, entity.state.health);
                    }
                    else if (entity.entityType == "combat_target_state")
                    {
                        DLWPlayerCombatRuntime.ApplyServerHealth(entity.state.combatEntityId, entity.state.health);
                    }
                    else if (entity.entityType == "corrosion_unit")
                    {
                        if (!DLWFishNetWastelandRuntime.HasFreshSnapshot)
                        {
                            DLWCorrosionOnlineRegistry.ApplyUnit(entity.state.combatEntityId,
                                entity.state.archetype, entity.state.x, entity.state.y,
                                entity.state.velocityX, entity.state.velocityY, entity.state.angle,
                                entity.state.aiState, entity.state.health, entity.state.maximumHealth,
                                entity.revision);
                        }
                    }
                    else if (entity.entityType == "corrosion_projectile")
                    {
                        if (!DLWFishNetWastelandRuntime.HasFreshSnapshot)
                        {
                            DLWCorrosionOnlineRegistry.ApplyProjectile(entity.entityId,
                                entity.state.x, entity.state.y, entity.state.velocityX,
                                entity.state.velocityY, entity.state.angle, entity.revision);
                        }
                    }
                    else if (entity.entityType == "resource_cargo_ship")
                    {
                        DLWOnlineResourceCargoRuntime.ApplyRaw(entity.state.rawShipmentVersion, entity.state.rawStone,
                            entity.state.rawMetalOre, entity.state.rawMineralRegolith, entity.state.rawNeodymiumOre);
                        DLWOnlineResourceCargoRuntime.Apply(entity.state.shipId, entity.state.locationId,
                            entity.state.routeStage, entity.state.shipmentId, entity.state.routeStartedUnix,
                            entity.state.routeEndsUnix, entity.state.constructionStone,
                            entity.state.metalConcentrate, entity.state.mineralConcentrate,
                            entity.state.neodymiumConcentrate);
                    }
                    else if (entity.entityType == "ice_cargo_ship")
                    {
                        DLWOnlineIceCargoRuntime.ApplyRaw(entity.state.rawShipmentVersion, entity.state.rawWaterIce, entity.state.rawAmmoniaIce);
                        DLWOnlineIceCargoRuntime.Apply(entity.state.shipId, entity.state.locationId,
                            entity.state.routeStage, entity.state.shipmentId, entity.state.routeStartedUnix,
                            entity.state.routeEndsUnix, entity.state.purifiedWater,
                            entity.state.primaryGasClathrate, entity.state.ammoniaRefrigerant,
                            entity.state.compressedOxygen, entity.state.rawClathrateIce);
                    }
                    else if (entity.entityType == "ice_tanker_ship")
                    {
                        DLWOnlineIceTankerRuntime.Apply(entity.state.shipId,
                            entity.state.sourceStationId, entity.state.cargoResourceId,
                            entity.state.cargoAmount, entity.state.routeStage,
                            entity.state.routeStartedUnix, entity.state.routeEndsUnix, entity.state.health);
                    }
                    else if (entity.entityType == "fuel_station")
                    {
                        DLWOnlineFuelStationRuntime.Apply(entity.state.stationId, entity.state.locationId,
                            entity.state.title, entity.state.reserveAmount, entity.state.reserveCapacity,
                            entity.state.assignedTransportId, entity.state.lastDeliveryUnix);
                    }
                    else if (entity.entityType == "fuel_transport_ship" ||
                        entity.entityType == "resource_mining_ship" ||
                        entity.entityType == "imperial_expedition_ship" ||
                        entity.entityType == "imperial_escort_ship" ||
                        entity.entityType == "imperial_investigation_ship" ||
                        entity.entityType == "imperial_industrial_transport_ship" ||
                        entity.entityType == "imperial_capital_fleet_ship" ||
                        entity.entityType == "imperial_population_convoy" ||
                        entity.entityType == "imperial_fleet_personnel_transfer" ||
                        entity.entityType == "imperial_expedition_refuel_tender" ||
                        entity.entityType == "imperial_medical_rescue_shuttle" ||
                        entity.entityType == "imperial_clinical_transport" ||
                        entity.entityType == "free_meridian_imperial_procurement_shuttle" ||
                        entity.entityType == "fuel_input_transport_ship" ||
                        entity.entityType == "fuel_output_transport_ship" ||
                        entity.entityType == "oxygen_input_transport_ship" ||
                        entity.entityType == "oxygen_output_transport_ship" ||
                        entity.entityType == "ration_transport_ship" ||
                        entity.entityType == "energy_cell_transport_ship" ||
                        entity.entityType == "mechatronics_transport_ship" ||
                        entity.entityType == "academy_research_transport_ship" ||
                        entity.entityType == "construction_materials_transport_ship" ||
                        entity.entityType == "vacuum_glass_transport_ship" ||
                        entity.entityType == DLWOnlineFuelTransportRuntime.EmergencyLogisticsDroneEntityType)
                    {
                        DLWOnlineFuelTransportRuntime.Apply(entity.state.shipId, entity.state.callsign,
                            entity.state.homeStationId, entity.state.homeLocationId, entity.state.locationId,
                            entity.state.status, entity.state.routeStage, entity.state.routeStartedUnix,
                            entity.state.routeEndsUnix, entity.state.cargoAmount, entity.state.cargoCapacity,
                            entity.state.health, entity.state.maximumHealth, entity.state.visible,
                            entity.state.x, entity.state.y, entity.state.velocityX, entity.state.velocityY,
                            entity.state.angle, entity.state.lastMovementUnix, entity.state.navigationMode,
                            entity.state.factionId, entity.state.captainName, entity.state.captainId,
                            entity.entityType == DLWOnlineFuelTransportRuntime.EmergencyLogisticsDroneEntityType);
                    }
                    else if (entity.entityType == "agricultural_cargo_ship")
                    {
                        DLWOnlineAgriculturalCargoRuntime.ApplyRaw(entity.state.rawShipmentVersion, entity.state.cropBiomass, entity.state.medicinalBiomass, entity.state.technicalBiomass);
                        DLWOnlineAgriculturalCargoRuntime.Apply(entity.state.shipId, entity.state.locationId,
                            entity.state.routeStage, entity.state.shipmentId, entity.state.routeStartedUnix,
                            entity.state.routeEndsUnix, entity.state.food,
                            entity.state.medicinalConcentrate, entity.state.plantFiber);
                    }
                    else if (entity.entityType == "agricultural_feeder_ship")
                    {
                        DLWOnlineAgriculturalFeederRuntime.Apply(entity.state.shipId,
                            entity.state.sourceStationId, entity.state.cargoResourceId,
                            entity.state.cargoAmount, entity.state.routeStage,
                            entity.state.routeStartedUnix, entity.state.routeEndsUnix, entity.state.health);
                        DLWAgrarianCargoRuntimeState.ApplyServerHealth(entity.state.shipId, entity.state.health);
                    }
                    else if (entity.entityType == "merchant_buyer_ship")
                    {
                        DLWOnlineMerchantBuyerRegistry.Apply(entity.state.shipId, entity.state.homeLocationId,
                            entity.state.locationId, entity.state.status, entity.state.routeStage,
                            entity.state.routeDirection, entity.state.routeIndex, entity.state.routeLabel,
                            entity.state.routeMode,
                            entity.state.routeStartedUnix, entity.state.routeEndsUnix,
                            entity.state.routeStartX, entity.state.routeStartY,
                            entity.state.routeEndX, entity.state.routeEndY,
                            entity.state.x, entity.state.y, entity.state.health, entity.state.maximumHealth,
                            entity.state.cargoWeight, entity.state.cargoCapacity,
                            entity.state.acceptedResources, entity.state.cargoResourceIds,
                            entity.state.cargoAmounts, entity.state.stationObjectId);
                    }
                    else if (entity.entityType == "merchant_caravan_station")
                    {
                        DLWFreeMeridianOnlineRegistry.ApplyStation(entity.entityId,
                            entity.state.locationId, entity.state.status,
                            entity.state.storedUnits, entity.state.storageCapacity,
                            entity.state.resourceIds, entity.state.amounts);
                    }
                    else if (entity.entityType == "merchant_caravan_ship")
                    {
                        string entityLocationId = string.IsNullOrWhiteSpace(entity.state.locationId)
                            ? entity.locationId : entity.state.locationId;
                        DLWFreeMeridianOnlineRegistry.ApplyCaravan(entity.state.shipId,
                            entityLocationId, entity.state.status, entity.state.phase,
                            entity.state.segmentIndex, entity.state.routeLabel,
                            entity.state.currentStationId, entity.state.destinationStationId,
                            entity.state.routeStartedUnix, entity.state.routeEndsUnix,
                            entity.state.routeStartX, entity.state.routeStartY,
                            entity.state.routeEndX, entity.state.routeEndY,
                            entity.state.x, entity.state.y,
                            entity.state.cargoWeight, entity.state.cargoCapacity,
                            entity.state.cargoResourceIds, entity.state.cargoAmounts);
                    }
                    else if (entity.entityType == "free_meridian_escort")
                    {
                        string entityLocationId = string.IsNullOrWhiteSpace(entity.state.locationId)
                            ? entity.locationId : entity.state.locationId;
                        PatrolState.FormationState formation = entity.state.formation;
                        DLWFreeMeridianOnlineRegistry.ApplyEscort(entity.entityId, entity.state.escortId,
                            entityLocationId, entity.state.status, entity.state.captainId,
                            entity.state.captainName, entity.state.combatEntityId, entity.state.health,
                            entity.state.maximumHealth, entity.state.visible,
                            formation != null ? formation.x : entity.state.x,
                            formation != null ? formation.y : entity.state.y,
                            formation != null ? formation.angle : entity.state.angle);
                    }
                    else if (entity.entityType == "player_captain_ship")
                    {
                        DLWOnlineCaptainEscortRegistry.Apply(entity.entityId,
                            entity.state.captainName, entity.state.shipDefinitionId,
                            entity.state.visualMode, entity.state.status,
                            entity.state.previousLocationId, entity.state.nextLocationId,
                            entity.state.routeStartedUnix, entity.state.routeEndsUnix,
                            entity.state.routeStartX, entity.state.routeStartY,
                            entity.state.routeEndX, entity.state.routeEndY,
                            entity.state.x, entity.state.y, entity.state.angle,
                            entity.state.health, entity.state.maximumHealth,
                            entity.state.formationSlot, entity.state.isOwner,
                            entity.state.movementMode);
                    }
                    else if (entity.entityType == "resource_node" ||
                        entity.entityType == "agricultural_harvest_node")
                    {
                        DLWOnlineResourceNodeRegistry.Apply(entity.state.nodeId, entity.state.remainingAmount,
                            entity.state.depletedUntilUnix, entity.state.revision);
                    }
                    else if (entity.entityType == "ice_meteor_node")
                    {
                        DLWIceOnlineMeteorRegistry.Apply(entity.state.nodeId, entity.state.remainingAmount,
                            entity.state.depletedUntilUnix, entity.state.revision,
                            new Vector2(entity.state.x, entity.state.y),
                            new Vector2(entity.state.velocityX, entity.state.velocityY),
                            entity.state.angle, entity.state.angularVelocity, entity.state.lastMovementUnix,
                            entity.state.spawnIndex);
                    }
                    else if (entity.entityType == "jettisoned_cargo" || entity.entityType == "loot_cargo")
                    {
                        DLWJettisonedCargoRegistry.Apply(entity.entityId, entity.state.resourceId,
                            entity.state.amount, entity.state.x, entity.state.y, entity.state.expiresAtUnix, localCapsule,
                            entity.state.resourceIds, entity.state.amounts);
                    }
                    else if (entity.entityType == "rimward_nomad_defense_projectile")
                    {
                        DLWRimwardNomadsRegistry.ApplyDefenseTrace(entity.entityId,
                            entity.state.startX, entity.state.startY, entity.state.targetX, entity.state.targetY, localCapsule);
                    }
                    else if (entity.entityType == "rimward_nomad_migrating_city" ||
                        entity.entityType == "rimward_nomad_defense_ship" ||
                        entity.entityType == "rimward_nomad_captain_escape_pod")
                    {
                        DLWRimwardNomadsRegistry.Apply(entity.entityId, entity.entityType,
                            entity.state.combatEntityId, entity.state.title, entity.state.captainName,
                            entity.state.status, entity.state.health, entity.state.maximumHealth,
                            entity.state.visible, entity.state.x, entity.state.y, entity.state.angle, localCapsule);
                    }
                    else if (entity.entityType == "black_orbit_raider_ship" ||
                        entity.entityType == "black_orbit_procurement_carrier" ||
                        entity.entityType == "solar_vector_service_ship" ||
                        entity.entityType == "black_orbit_captain_escape_pod" ||
                        entity.entityType == "outer_frontier_npc_cargo_ship")
                    {
                        DLWBlackOrbitSolarVectorRegistry.Apply(entity.entityId, entity.entityType,
                            entity.state.shipId, entity.state.combatEntityId, entity.state.title, entity.state.captainName,
                            entity.state.status, entity.state.health, entity.state.maximumHealth,
                            entity.entityType == "outer_frontier_npc_cargo_ship" || entity.state.visible,
                            entity.state.x, entity.state.y, localCapsule);
                    }
                    else if (entity.entityType == "ship_wreck")
                    {
                        DLWShipWreckRegistry.Apply(entity.entityId, entity.state.sourceShipId,
                            entity.state.incidentStatus, entity.state.destroyedAtUnix,
                            entity.state.x, entity.state.y, entity.state.amounts,
                            entity.state.salvageAuthorized, localCapsule);
                    }
                    else if (entity.entityType == "imperial_npc_escape_pod")
                    {
                        DLWImperialEscapePodRegistry.Apply(entity.entityId, entity.state.sourceShipId,
                            entity.state.combatEntityId, entity.state.captainName, entity.state.status, entity.state.locationId,
                            entity.state.x, entity.state.y, entity.state.angle,
                            entity.state.survivorCount, entity.state.health, entity.state.maximumHealth,
                            entity.state.visible, localCapsule);
                    }
                    else if (entity.entityType == "imperial_workforce_capsule")
                    {
                        DLWImperialEscapePodRegistry.Apply(entity.entityId, 0,
                            entity.state.combatEntityId, entity.state.callsign, entity.state.status,
                            entity.state.locationId, entity.state.x, entity.state.y, entity.state.angle,
                            1, entity.state.health, entity.state.maximumHealth, entity.state.visible,
                            localCapsule, workforceCapsule: true);
                    }
                    else if (entity.entityType == "free_meridian_npc_escape_pod")
                    {
                        DLWFreeMeridianEscapePodRegistry.Apply(entity.entityId, entity.state.sourceShipId,
                            entity.state.combatEntityId, entity.state.captainId, entity.state.captainName,
                            entity.state.status, entity.state.x, entity.state.y,
                            entity.state.angle, entity.state.survivorCount, entity.state.health,
                            entity.state.maximumHealth, entity.state.visible, localCapsule);
                    }
                    else if (entity.entityType == "eternal_shadows_crew_escape_capsule")
                    {
                        DLWEternalShadowsEscapeCapsuleRegistry.Apply(entity.entityId, entity.state.sourceShipId,
                            entity.state.combatEntityId, entity.state.captainName, entity.state.status,
                            entity.state.x, entity.state.y, entity.state.angle, entity.state.survivorCount,
                            entity.state.health, entity.state.maximumHealth, entity.state.visible, localCapsule);
                    }
                    else if (entity.entityType == "central_processor")
                    {
                        DLWOnlineCentralProcessorRuntime.Apply(entity.revision,
                            new[] { entity.state.rawStone, entity.state.rawMetalOre, entity.state.rawMineralRegolith,
                                entity.state.cropBiomass, entity.state.medicinalBiomass, entity.state.technicalBiomass,
                                entity.state.rawWaterIce, entity.state.rawClathrateIce, entity.state.rawAmmoniaIce,
                                entity.state.rawCarbonaceousRock, entity.state.rawSulfideOre, entity.state.rawPhosphateRock },
                            new[] { entity.state.constructionStone, entity.state.metalConcentrate, entity.state.mineralConcentrate,
                                entity.state.food, entity.state.medicinalConcentrate, entity.state.plantFiber,
                                entity.state.purifiedWater, entity.state.primaryGasClathrate, entity.state.ammoniaRefrigerant,
                                entity.state.carbonConcentrate, entity.state.sulfideConcentrate, entity.state.phosphateConcentrate },
                            new[] { entity.state.resourceLine, entity.state.agriculturalLine, entity.state.iceLine, entity.state.carbonLine });
                    }
                    else if (entity.entityType == "carbon_cargo_ship")
                    {
                        DLWCarbonConvoyVisual.Apply(remoteLayer, entity.state.locationId,
                            new Vector2(entity.state.x, entity.state.y), entity.state.angle,
                            new Vector2(entity.state.routeStartX, entity.state.routeStartY),
                            new Vector2(entity.state.routeEndX, entity.state.routeEndY),
                            entity.state.routeStartedUnix, entity.state.routeEndsUnix);
                    }
                    else if (entity.entityType == "carbon_mining_ship")
                    {
                        DLWCarbonConvoyVisual.Apply(remoteLayer, entity.state.locationId,
                            new Vector2(entity.state.x, entity.state.y), entity.state.angle,
                            new Vector2(entity.state.routeStartX, entity.state.routeStartY),
                            new Vector2(entity.state.routeEndX, entity.state.routeEndY),
                            entity.state.routeStartedUnix, entity.state.routeEndsUnix, entity.state.shipId, true);
                    }
                    else if (entity.entityType == "carbon_production")
                    {
                        DLWOnlineCarbonDepot.Apply(entity.state.rawCarbonaceousRock, entity.state.rawSulfideOre, entity.state.rawPhosphateRock);
                    }
                    else if (entity.entityType == "resource_production")
                    {
                        DLWOnlineResourceProductionRuntime.Apply(entity.state.rawStone,
                            entity.state.rawMetalOre, entity.state.rawMineralRegolith,
                            entity.state.constructionStone, entity.state.metalConcentrate,
                            entity.state.mineralConcentrate, entity.state.processingResourceId,
                            entity.state.processingEndsUnix, entity.state.nextRecipeIndex, entity.state.revision);
                    }
                    else if (entity.entityType == "ice_production")
                    {
                        DLWOnlineIceProductionRuntime.Apply(entity.state.revision,
                            entity.state.rawWaterIce, entity.state.rawClathrateIce, entity.state.rawAmmoniaIce,
                            entity.state.purifiedWater, entity.state.primaryGasClathrate,
                            entity.state.ammoniaRefrigerant, entity.state.compressedOxygen,
                            entity.state.processingResourceId,
                            entity.state.processingEndsUnix, entity.state.processingDurationSeconds);
                    }
                    else if (entity.entityType == "fuel_production")
                    {
                        DLWOnlineFuelProductionRuntime.Apply(entity.state.revision,
                            entity.state.rawClathrateIce, entity.state.fuelGasConcentrate,
                            entity.state.processingResourceId, entity.state.processingEndsUnix,
                            entity.state.processingDurationSeconds);
                    }
                    else if (entity.entityType == "oxygen_production")
                    {
                        DLWOnlineOxygenProductionRuntime.Apply(entity.state.revision,
                            entity.state.purifiedWater, entity.state.compressedOxygen,
                            entity.state.processingResourceId, entity.state.processingEndsUnix,
                            entity.state.processingDurationSeconds);
                    }
                    else if (entity.entityType == "ration_production")
                    {
                        DLWOnlineRationProductionRuntime.Apply(entity.state.revision,
                            entity.state.food, entity.state.purifiedWater, entity.state.expeditionRations,
                            entity.state.processingResourceId, entity.state.processingEndsUnix,
                            entity.state.processingDurationSeconds);
                    }
                    else if (entity.entityType == "energy_cell_production")
                    {
                        DLWOnlineEnergyCellProductionRuntime.Apply(entity.state.revision,
                            entity.state.metalConcentrate, entity.state.mineralConcentrate,
                            entity.state.energyCells, entity.state.outputCapacity,
                            entity.state.processingResourceId, entity.state.processingEndsUnix,
                            entity.state.processingDurationSeconds);
                    }
                    else if (entity.entityType == "mechatronics_production")
                    {
                        DLWOnlineMechatronicsProductionRuntime.Apply(entity.state.revision,
                            entity.state.metalConcentrate, entity.state.mineralConcentrate,
                            entity.state.energyCells, entity.state.capacityPerResource,
                            entity.state.energyCellCapacity, entity.state.mechatronicKits,
                            entity.state.outputCapacity, entity.state.processingResourceId,
                            entity.state.processingStartedUnix, entity.state.processingEndsUnix,
                            entity.state.processingDurationSeconds, entity.state.completedBatches,
                            entity.state.lastProductionUnix, entity.state.lastRawDeliveryUnix,
                            entity.state.lastEnergyTransferUnix);
                    }
                    else if (entity.entityType == "academy_synthesis_storage")
                    {
                        DLWOnlineAcademySynthesisStorageRuntime.Apply(entity.state.revision,
                            entity.state.ammoniaRefrigerant, entity.state.metalConcentrate,
                            entity.state.mineralConcentrate, entity.state.capacityPerResource,
                            entity.state.droneNitrideComposite, entity.state.outputCapacity,
                            entity.state.processingResourceId, entity.state.processingStartedUnix,
                            entity.state.processingEndsUnix, entity.state.processingDurationSeconds,
                            entity.state.completedBatches, entity.state.lastProductionUnix,
                            entity.state.lastDeliveryUnix);
                    }
                    else if (entity.entityType == "construction_materials_storage")
                    {
                        DLWOnlineConstructionMaterialsStorageRuntime.Apply(entity.state.revision,
                            entity.state.vacuumGeocement, entity.state.imperialFerrocrete,
                            entity.state.vacuumQuartzGlass, entity.state.geocementCapacity,
                            entity.state.ferrocreteCapacity, entity.state.quartzGlassCapacity,
                            entity.state.lastDeliveryUnix);
                    }
                    else if (entity.entityType == "vacuum_glass_production")
                    {
                        DLWOnlineVacuumGlassProductionRuntime.Apply(entity.state.revision,
                            entity.state.constructionStone, entity.state.mineralConcentrate,
                            entity.state.capacityPerResource, entity.state.vacuumQuartzGlassReady,
                            entity.state.outputCapacity, entity.state.processingResourceId,
                            entity.state.processingStartedUnix, entity.state.processingEndsUnix,
                            entity.state.processingDurationSeconds, entity.state.completedBatches);
                    }
                    else if (entity.entityType == "construction_materials_processor")
                    {
                        DLWOnlineConstructionMaterialsProcessorRuntime.Apply(entity.state.revision,
                            entity.state.constructionStone, entity.state.metalConcentrate,
                            entity.state.mineralConcentrate, entity.state.vacuumGeocementReady,
                            entity.state.imperialFerrocreteReady, entity.state.processingResourceId,
                            entity.state.processingEndsUnix, entity.state.processingDurationSeconds);
                    }
                    else if (entity.entityType == "agricultural_production")
                    {
                        DLWOnlineAgriculturalProductionRuntime.Apply(entity.state.revision,
                            entity.state.cropBiomass, entity.state.medicinalBiomass,
                            entity.state.technicalBiomass, entity.state.food,
                            entity.state.medicinalConcentrate, entity.state.plantFiber,
                            entity.state.processingResourceId, entity.state.processingEndsUnix);
                    }
                    else if (entity.entityType == "resource_storage")
                    {
                        DLWOnlineImperialStorageRuntime.Apply(entity.revision, entity.state.constructionStone,
                            entity.state.metalConcentrate, entity.state.mineralConcentrate,
                            entity.state.lastDeliveryUnix, entity.state.carbonConcentrate, entity.state.sulfideConcentrate,
                            entity.state.phosphateConcentrate, entity.state.neodymiumConcentrate);
                    }
                    else if (entity.entityType == "water_storage")
                    {
                        DLWOnlineImperialStorageRuntime.ApplyWater(entity.revision,
                            entity.state.purifiedWater, entity.state.fuelGasConcentrate,
                            entity.state.ammoniaRefrigerant, entity.state.lastDeliveryUnix);
                    }
                    else if (entity.entityType == "oxygen_storage")
                    {
                        DLWOnlineImperialStorageRuntime.ApplyOxygen(entity.revision,
                            entity.state.compressedOxygen, entity.state.lastDeliveryUnix);
                    }
                    else if (entity.entityType == "ration_storage")
                    {
                        DLWOnlineImperialStorageRuntime.ApplyRations(entity.revision,
                            entity.state.expeditionRations, entity.state.lastDeliveryUnix);
                    }
                    else if (entity.entityType == "developer_object_transform")
                    {
                        DLWDeveloperObjectTransformRegistry.Apply(entity.state.locationId,
                            entity.state.objectId, entity.state.x, entity.state.y, entity.state.angle, entity.revision);
                    }
                    else if (entity.entityType == "civic_structure")
                    {
                        DLWDeveloperObjectTransformRegistry.Apply(entity.state.locationId,
                            entity.state.objectId, entity.state.x, entity.state.y, entity.state.angle, civicBaseline: true);
                    }
                    else if (entity.entityType == "agricultural_storage")
                    {
                        DLWOnlineImperialStorageRuntime.ApplyAgricultural(entity.revision,
                            entity.state.food, entity.state.medicinalConcentrate,
                            entity.state.plantFiber, entity.state.lastDeliveryUnix);
                    }
                    else if (entity.entityType == "merchant_warehouse")
                    {
                        DLWOnlineMerchantWarehouseRuntime.Apply(entity.entityId,
                            entity.state.factionId, entity.state.locationId, entity.state.status,
                            new Vector2(entity.state.x, entity.state.y), entity.state.angle,
                            entity.state.health, entity.state.maximumHealth,
                            entity.state.shield, entity.state.maximumShield,
                            entity.state.storageCapacity, entity.state.storedUnits,
                            entity.state.resourceIds, entity.state.amounts,
                            entity.state.revision > 0L ? entity.state.revision : entity.revision,
                            entity.state.lastDeliveryUnix);
                    }
                    else if (entity.entityType == "player_outpost" &&
                        sceneName != DynastyDistrictCatalog.PlanetarySpaceportScene)
                    {
                        snapshotOutpostIds.Add(entity.entityId);
                        ApplyPlayerOutpost(entity.entityId, entity.state);
                    }
                }
            }
            RemoveStalePlayerOutposts();
            DLWOnlineCentralProcessorRuntime.EndSnapshot();
            DLWOnlineCarbonDepot.EndSnapshot();
            DLWCarbonConvoyVisual.EndSnapshot();
            DLWOnlineResourceCargoRuntime.EndSnapshot();
            DLWOnlineIceCargoRuntime.EndSnapshot();
            DLWOnlineIceTankerRuntime.EndSnapshot();
            DLWOnlineFuelStationRuntime.EndSnapshot();
            DLWOnlineFuelTransportRuntime.EndSnapshot();
            DLWOnlineMechatronicsProductionRuntime.EndSnapshot();
            DLWOnlineAcademySynthesisStorageRuntime.EndSnapshot();
            DLWOnlineConstructionMaterialsStorageRuntime.EndSnapshot();
            DLWOnlineVacuumGlassProductionRuntime.EndSnapshot();
            DLWOnlineConstructionMaterialsProcessorRuntime.EndSnapshot();
            DLWOnlineAgriculturalCargoRuntime.EndSnapshot();
            DLWOnlineAgriculturalFeederRuntime.EndSnapshot();
            DLWOnlineMerchantBuyerRegistry.EndSnapshot();
            DLWOnlineMerchantWarehouseRuntime.EndSnapshot();
            DLWFreeMeridianOnlineRegistry.EndSnapshot();
            DLWOnlineCaptainEscortRegistry.EndSnapshot();
            DLWJettisonedCargoRegistry.EndSnapshot();
            DLWShipWreckRegistry.EndSnapshot();
            DLWImperialEscapePodRegistry.EndSnapshot();
            DLWFreeMeridianEscapePodRegistry.EndSnapshot();
            DLWEternalShadowsEscapeCapsuleRegistry.EndSnapshot();
            DLWEchoPortalVisualRegistry.EndSnapshot();
            DLWBlackOrbitSolarVectorRegistry.EndSnapshot();
            DLWRimwardNomadsRegistry.EndSnapshot();

            if (snapshot.speech != null)
            {
                for (int i = 0; i < snapshot.speech.Length; i++)
                    ApplySpeech(snapshot.speech[i]);
            }
        }

        internal static bool TryDispatchResourceShipment(int carrierShipId, string shipmentId,
            int constructionStone, int metalConcentrate, int mineralConcentrate, Action<bool> completed)
        {
            if (!CanUseServerWorld || I.resourceDispatchInFlight || carrierShipId <= 0 ||
                string.IsNullOrWhiteSpace(shipmentId))
                return false;
            string token = ProfileService.I.CurrentSessionToken;
            I.StartCoroutine(I.DispatchResourceShipment(new ResourceDispatchPayload
            {
                token = token,
                carrierShipId = carrierShipId,
                shipmentId = shipmentId,
                constructionStone = constructionStone,
                metalConcentrate = metalConcentrate,
                mineralConcentrate = mineralConcentrate
            }, completed));
            return true;
        }

        internal static bool TryMineResource(string nodeId, int requestedAmount, Action<bool, int> completed)
        {
            if (!CanUseServerWorld || I.resourceMineInFlight || string.IsNullOrWhiteSpace(nodeId))
                return false;
            I.StartCoroutine(I.MineResourceOnline(ResourceMinePath, new ResourceMinePayload
            {
                token = ProfileService.I.CurrentSessionToken,
                nodeId = nodeId,
                requestedAmount = Mathf.Max(1, requestedAmount)
            }, completed));
            return true;
        }

        internal static bool TryMineIceMeteor(string nodeId, int requestedAmount, Action<bool, int> completed, Action<DLWIceStationStorageSnapshot> storageReceived, Action<float> experienceReceived = null)
        {
            if (!CanUseServerWorld || I.resourceMineInFlight || string.IsNullOrWhiteSpace(nodeId))
                return false;
            I.StartCoroutine(I.MineResourceOnline(IceMeteorMinePath, new ResourceMinePayload
            {
                token = ProfileService.I.CurrentSessionToken,
                nodeId = nodeId,
                requestedAmount = Mathf.Max(1, requestedAmount)
            }, completed, storageReceived, experienceReceived));
            return true;
        }

        private IEnumerator MineResourceOnline(string requestPath, ResourceMinePayload payload, Action<bool, int> completed, Action<DLWIceStationStorageSnapshot> storageReceived = null, Action<float> experienceReceived = null)
        {
            resourceMineInFlight = true;
            bool accepted = false;
            int added = 0;
            ResourceMineResponse received = null;
            yield return SendExtraction(requestPath, payload, value => received = value);
            {
                if (received != null)
                {
                    ResourceMineResponse response = received;
                    if (response != null && response.success)
                    {
                        accepted = true;
                        added = Mathf.Max(0, response.added);
                        DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                        if (response.node != null)
                        {
                            DLWOnlineResourceNodeRegistry.Apply(response.node.nodeId, response.node.remainingAmount,
                                response.node.depletedUntilUnix, response.node.revision);
                            if (requestPath == IceMeteorMinePath)
                            {
                                DLWIceOnlineMeteorRegistry.Apply(response.node.nodeId, response.node.remainingAmount,
                                    response.node.depletedUntilUnix, response.node.revision,
                                    new Vector2(response.node.x, response.node.y),
                                    new Vector2(response.node.velocityX, response.node.velocityY),
                                    response.node.angle, response.node.angularVelocity,
                                    response.node.lastMovementUnix, response.node.spawnIndex);
                            }
                        }
                        DLWOnlineCapsuleCargoRuntime.Apply(response.capsuleCargo);
                        if (response.stationStorage != null) storageReceived?.Invoke(response.stationStorage);
                        var reward = response.professionReward;
                        if (reward != null && reward.characterId == payload.characterId)
                        {
                            if (reward.progress != null) DLWOnlineCharacterRosterService.ApplyProfessionProgress(reward.characterId, reward.progress, payload.token);
                            experienceReceived?.Invoke(reward.gained);
                        }
                    }
                }
            }
            resourceMineInFlight = false;
            completed?.Invoke(accepted, added);
        }


        [Serializable] internal sealed class IceMiningJob
        {
            public string characterId, nodeId, jobId, status;
            public bool repeat;
            public double cycleStartedUnixMs, nextCycleUnixMs;
            public int cycles;
            public long revision;
        }
        [Serializable] internal sealed class IceMiningResponse
        {
            public bool success;
            public string characterId, serverTime, error;
            public IceMiningJob miningJob;
            public DLWIceStationStorageSnapshot stationStorage;
            public ProfessionExtractionReward professionReward;
            public ProfessionExtractionReward[] professionRewards;
        }
        [Serializable] private sealed class IceMiningCommand
        {
            public string token, characterId, nodeId, transactionId, jobId;
            public bool repeat;
        }
        internal static bool TryIceMining(string operation, string nodeId, string jobId, bool repeat,
            Action<IceMiningResponse> completed)
        {
            if (!CanUseServerWorld) return false;
            var payload = new IceMiningCommand { token=ProfileService.I.CurrentSessionToken,
                characterId=DLWOnlineCharacterRosterService.ActiveCharacterId, nodeId=nodeId,
                jobId=jobId, repeat=repeat, transactionId=Guid.NewGuid().ToString("N") };
            I.StartCoroutine(I.IceMiningOnline(operation,payload,completed));
            return true;
        }
        private IEnumerator IceMiningOnline(string operation, IceMiningCommand payload, Action<IceMiningResponse> completed)
        {
            IceMiningResponse response=null;
            string path="/dynasty/world/resource-station/mining"+(operation=="state"?"":"/"+operation);
            string json=JsonUtility.ToJson(payload);
            for(int attempt=0;attempt<3;attempt++)
            {
                if(ProfileService.I==null || ProfileService.I.CurrentSessionToken!=payload.token) break;
                using(UnityWebRequest request=operation=="state" ? UnityWebRequest.Get(
                    BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,path)+"?characterId="+
                    UnityWebRequest.EscapeURL(payload.characterId)) : CreateJsonRequest(path,json))
                {
                    BackendEndpoints.ApplyClientVersionHeaders(request);
                    ProfileService.ApplySessionAuthorization(request);
                    request.timeout=8;
                    yield return request.SendWebRequest();
                    if(ProfileService.I==null || ProfileService.I.CurrentSessionToken!=payload.token) break;
                    if(!BackendEndpoints.RequestFailed(request))
                    {
                        try { response=JsonUtility.FromJson<IceMiningResponse>(request.downloadHandler.text); }
                        catch(ArgumentException) { }
                        break;
                    }
                    if(request.responseCode>=400 && request.responseCode<500 && request.responseCode!=408) break;
                }
            }
            bool current=ProfileService.I!=null && ProfileService.I.CurrentSessionToken==payload.token &&
                DLWOnlineCharacterRosterService.ActiveCharacterId==payload.characterId;
            if(response!=null && response.success && response.characterId==payload.characterId && current)
            {
                DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                var reward=response.professionReward;
                if(reward!=null && reward.characterId==payload.characterId && reward.progress!=null)
                    DLWOnlineCharacterRosterService.ApplyProfessionProgress(reward.characterId,reward.progress,payload.token);
                if(response.professionRewards!=null)
                {
                    foreach(var additionalReward in response.professionRewards)
                    {
                        if(additionalReward!=null && additionalReward.characterId==payload.characterId &&
                            additionalReward.progress!=null)
                            DLWOnlineCharacterRosterService.ApplyProfessionProgress(
                                additionalReward.characterId,additionalReward.progress,payload.token);
                    }
                }
            }
            else response=null;
            completed?.Invoke(response);
        }

        [Serializable] private sealed class IceStorageResponse
        {
            public bool success;
            public int transferred;
            public DLWIceStationStorageSnapshot stationStorage;
            public DLWOnlineCapsuleCargoSnapshot capsuleCargo;
        }
        internal static bool TryIceStationStorage(string nodeId, int withdrawAmount,
            Action<bool, DLWIceStationStorageSnapshot, int> completed)
        {
            if (!CanUseServerWorld || string.IsNullOrWhiteSpace(nodeId)) return false;
            I.StartCoroutine(I.IceStationStorageOnline(nodeId, withdrawAmount, completed));
            return true;
        }
        private IEnumerator IceStationStorageOnline(string nodeId, int amount,
            Action<bool, DLWIceStationStorageSnapshot, int> completed)
        {
            var payload = new ResourceMinePayload { token = ProfileService.I.CurrentSessionToken,
                characterId = DLWOnlineCharacterRosterService.ActiveCharacterId, nodeId = nodeId,
                requestedAmount = amount, transactionId = Guid.NewGuid().ToString("N") };
            string json = JsonUtility.ToJson(payload);
            IceStorageResponse response = null;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                if (ProfileService.I == null || ProfileService.I.CurrentSessionToken != payload.token ||
                    DLWOnlineCharacterRosterService.ActiveCharacterId != payload.characterId) break;
                string path = "/dynasty/world/resource-station/" + (amount > 0 ? "withdraw" : "storage");
                using (UnityWebRequest request = amount > 0 ? CreateJsonRequest(path, json) :
                    UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path) +
                        "?characterId=" + UnityWebRequest.EscapeURL(payload.characterId) +
                        "&nodeId=" + UnityWebRequest.EscapeURL(nodeId)))
                {
                    BackendEndpoints.ApplyClientVersionHeaders(request);
                    ProfileService.ApplySessionAuthorization(request);
                    request.timeout = 8;
                    yield return request.SendWebRequest();
                    if (ProfileService.I == null || ProfileService.I.CurrentSessionToken != payload.token ||
                        DLWOnlineCharacterRosterService.ActiveCharacterId != payload.characterId) break;
                    if (!BackendEndpoints.RequestFailed(request))
                    {
                        try { response = JsonUtility.FromJson<IceStorageResponse>(request.downloadHandler.text); }
                        catch (ArgumentException) { }
                        break;
                    }
                    if (request.result != UnityWebRequest.Result.ConnectionError) break;
                }
            }
            bool success = response != null && response.success && response.stationStorage != null &&
                response.stationStorage.characterId == DLWOnlineCharacterRosterService.ActiveCharacterId &&
                response.stationStorage.nodeId == nodeId;
            if (success && amount > 0) DLWOnlineCapsuleCargoRuntime.Apply(response.capsuleCargo);
            completed?.Invoke(success, success ? response.stationStorage : null, success ? response.transferred : 0);
        }

        internal static bool TryHarvestFarmlands(string nodeId, int requestedAmount, Action<bool, int> completed)
        {
            if (!CanUseServerWorld || I.farmlandsHarvestInFlight || string.IsNullOrWhiteSpace(nodeId))
                return false;
            I.StartCoroutine(I.HarvestFarmlandsOnline(new ResourceMinePayload
            {
                token = ProfileService.I.CurrentSessionToken,
                nodeId = nodeId,
                requestedAmount = Mathf.Max(1, requestedAmount)
            }, completed));
            return true;
        }

        private IEnumerator HarvestFarmlandsOnline(ResourceMinePayload payload, Action<bool, int> completed)
        {
            farmlandsHarvestInFlight = true;
            bool accepted = false;
            int added = 0;
            ResourceMineResponse received = null;
            yield return SendExtraction(FarmlandsHarvestPath, payload, value => received = value);
            {
                if (received != null)
                {
                    ResourceMineResponse response = received;
                    if (response != null && response.success)
                    {
                        accepted = true;
                        added = Mathf.Max(0, response.added);
                        DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                        if (response.node != null)
                            DLWOnlineResourceNodeRegistry.Apply(response.node.nodeId, response.node.remainingAmount,
                                response.node.depletedUntilUnix, response.node.revision);
                        DLWOnlineCapsuleCargoRuntime.Apply(response.capsuleCargo);
                    }
                }
            }
            farmlandsHarvestInFlight = false;
            completed?.Invoke(accepted, added);
        }

        private IEnumerator SendExtraction(string path, ResourceMinePayload payload, Action<ResourceMineResponse> completed)
        {
            // One intent keeps its receipt ID across transport retries and server cooldowns.
            payload.transactionId = Guid.NewGuid().ToString("N");
            payload.characterId = DLWOnlineCharacterRosterService.ActiveCharacterId;
            string json = JsonUtility.ToJson(payload);
            for (int attempt = 0; attempt < 3; attempt++)
            {
                if (ProfileService.I == null ||
                    !string.Equals(payload.token, ProfileService.I.CurrentSessionToken, StringComparison.Ordinal) ||
                    !string.Equals(payload.characterId, DLWOnlineCharacterRosterService.ActiveCharacterId, StringComparison.Ordinal))
                    yield break;
                float retryDelay = 0f;
                using (UnityWebRequest request = CreateJsonRequest(path, json))
                {
                    yield return request.SendWebRequest();
                    if (ProfileService.I == null || !string.Equals(payload.token,
                            ProfileService.I.CurrentSessionToken, StringComparison.Ordinal) ||
                        payload.characterId != DLWOnlineCharacterRosterService.ActiveCharacterId) yield break;
                    ResourceMineResponse response = null;
                    string body = request.downloadHandler != null ? request.downloadHandler.text : null;
                    if (!string.IsNullOrWhiteSpace(body) && body.TrimStart().StartsWith("{", StringComparison.Ordinal))
                    {
                        try { response = JsonUtility.FromJson<ResourceMineResponse>(body); }
                        catch (ArgumentException) { }
                    }
                    if (response != null && response.characterEfficiency != null)
                        DLWCharacterEfficiencyService.Apply(response.characterEfficiency, payload.token);
                    if (!BackendEndpoints.RequestFailed(request) && response != null && response.success)
                    {
                        completed?.Invoke(response);
                        yield break;
                    }
                    if (request.responseCode == 429 && response != null && response.retryAfterSeconds > 0f)
                        retryDelay = Mathf.Clamp(response.retryAfterSeconds + 0.1f, 0.1f, 30f);
                    else if (request.result == UnityWebRequest.Result.ConnectionError && attempt == 0)
                        retryDelay = 0.5f;
                    else
                        yield break;
                }
                if (attempt < 2) yield return new WaitForSecondsRealtime(retryDelay);
            }
        }

        internal static bool TryDepositFarmlandsProcessor(Action<bool, int> completed) =>
            TryTransferFarmlandsProcessor(FarmlandsProcessorDepositPath, completed);

        internal static bool TryWithdrawFarmlandsProcessor(Action<bool, int> completed) =>
            TryTransferFarmlandsProcessor(FarmlandsProcessorWithdrawPath, completed);

        private static bool TryTransferFarmlandsProcessor(string path, Action<bool, int> completed)
        {
            if (!CanUseServerWorld || I.farmlandsProcessorTransferInFlight ||
                string.IsNullOrWhiteSpace(DLWOnlineCharacterRosterService.ActiveCharacterId))
                return false;
            I.StartCoroutine(I.TransferFarmlandsProcessorOnline(path, new FarmlandsProcessorTransferPayload
            {
                token = ProfileService.I.CurrentSessionToken,
                characterId = DLWOnlineCharacterRosterService.ActiveCharacterId,
                transactionId = Guid.NewGuid().ToString("N")
            }, completed));
            return true;
        }

        private IEnumerator TransferFarmlandsProcessorOnline(string path,
            FarmlandsProcessorTransferPayload payload, Action<bool, int> completed)
        {
            farmlandsProcessorTransferInFlight = true;
            bool accepted = false;
            int transferred = 0;
            using (UnityWebRequest request = CreateJsonRequest(path, JsonUtility.ToJson(payload)))
            {
                yield return request.SendWebRequest();
                if (!BackendEndpoints.RequestFailed(request))
                {
                    FarmlandsProcessorTransferResponse response =
                        JsonUtility.FromJson<FarmlandsProcessorTransferResponse>(request.downloadHandler.text);
                    if (response != null && response.success)
                    {
                        accepted = true;
                        transferred = Mathf.Max(0, response.transferred);
                        DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                        DLWOnlineCapsuleCargoRuntime.Apply(response.capsuleCargo);
                        if (response.production != null)
                        {
                            DLWOnlineAgriculturalProductionRuntime.Apply(response.production.revision,
                                response.production.cropBiomass, response.production.medicinalBiomass,
                                response.production.technicalBiomass, response.production.food,
                                response.production.medicinalConcentrate, response.production.plantFiber,
                                response.production.processingResourceId, response.production.processingEndsUnix);
                        }
                        var reward = response.professionReward;
                        if (reward != null && reward.characterId == payload.characterId &&
                            reward.progress != null &&
                            payload.characterId == DLWOnlineCharacterRosterService.ActiveCharacterId)
                        {
                            DLWOnlineCharacterRosterService.ApplyProfessionProgress(
                                reward.characterId, reward.progress, payload.token);
                        }
                        nextHeartbeatAt = 0f;
                    }
                }
            }
            farmlandsProcessorTransferInFlight = false;
            completed?.Invoke(accepted, transferred);
        }

        internal static bool TryDiscardCargoSlot(int slotIndex, Action<bool, int> completed)
        {
            DLWSalvageInventoryState inventory = DLWSalvageInventoryState.Load();
            if (!CanUseServerWorld || I.cargoDiscardInFlight || slotIndex < 0 ||
                inventory == null || slotIndex >= inventory.ActiveSlotCount)
                return false;
            I.StartCoroutine(I.DiscardCargoSlotOnline(new CapsuleCargoDiscardPayload
            {
                token = ProfileService.I.CurrentSessionToken,
                slotIndex = slotIndex
            }, completed));
            return true;
        }

        internal static bool TryRearrangeCargo(string operation, int sourceSlotIndex, int targetSlotIndex,
            Action<bool, int> completed)
        {
            if (!CanUseServerWorld || I.cargoRearrangeInFlight ||
                string.IsNullOrWhiteSpace(operation)) return false;
            I.StartCoroutine(I.RearrangeCargoOnline(new CapsuleCargoRearrangePayload
            {
                token = ProfileService.I.CurrentSessionToken,
                operation = operation,
                sourceSlotIndex = sourceSlotIndex,
                targetSlotIndex = targetSlotIndex
            }, completed));
            return true;
        }

        internal static bool TrySyncCargoLayout(int slotIndex, int gridX, int gridY, bool rotated,
            Action<bool, int> completed = null)
        {
            if (!CanUseServerWorld || I.cargoRearrangeInFlight) return false;
            I.StartCoroutine(I.RearrangeCargoOnline(new CapsuleCargoRearrangePayload
            {
                token = ProfileService.I.CurrentSessionToken,
                operation = "layout",
                sourceSlotIndex = slotIndex,
                targetSlotIndex = -1,
                gridX = gridX,
                gridY = gridY,
                rotated = rotated
            }, completed));
            return true;
        }

        internal static bool TryPickupJettisonedCargo(string entityId, Action<bool, int> completed)
        {
            if (!CanUseServerWorld || I.cargoPickupInFlight || string.IsNullOrWhiteSpace(entityId)) return false;
            I.StartCoroutine(I.PickupJettisonedCargoOnline(new CapsuleCargoPickupPayload
            { token = ProfileService.I.CurrentSessionToken, entityId = entityId }, completed));
            return true;
        }

        internal static bool TryTowBlackOrbitPod(string podEntityId, string mode, Action<bool, string> completed)
        {
            if (!CanUseServerWorld || I.blackOrbitPodTowInFlight || string.IsNullOrWhiteSpace(podEntityId) ||
                (mode != "assist_home" && mode != "deliver_to_vector")) return false;
            I.StartCoroutine(I.TowBlackOrbitPodOnline(new BlackOrbitPodTowPayload
            {
                token = ProfileService.I.CurrentSessionToken,
                podEntityId = podEntityId,
                mode = mode,
                transactionId = "pod-tow-" + Guid.NewGuid().ToString("N")
            }, completed));
            return true;
        }

        internal static bool TryPurchaseStealthSkill(Action<bool, string> completed)
        {
            if (!CanUseServerWorld || I.stealthActionInFlight || I.locationId != "34")
                return false;
            I.StartCoroutine(I.SendStealthSkillAction(StealthSkillPurchasePath, completed));
            return true;
        }

        internal static bool TryActivateStealthSkill(Action<bool, string> completed)
        {
            if (!CanUseServerWorld || I.stealthActionInFlight || !DLWStealthSkillService.IsReady)
                return false;
            I.StartCoroutine(I.SendStealthSkillAction(StealthSkillActivatePath, completed));
            return true;
        }

        internal static bool TryPurchasePlayerShip(string definitionId, Action<bool, int, string> completed)
        {
            return TryStartHangarAction("purchase", -1, definitionId, completed);
        }

        internal static bool TryPurchaseShipModule(string moduleId, Action<bool, int, string> completed)
        {
            return TryStartHangarAction("purchase_module", -1, string.Empty, completed, moduleId, -1);
        }

        internal static bool TryInstallShipModule(int shipSlotIndex, int moduleSlotIndex, string moduleId,
            Action<bool, int, string> completed)
        {
            return TryStartHangarAction("install_module", shipSlotIndex, string.Empty, completed,
                moduleId, moduleSlotIndex);
        }

        internal static bool TryUninstallShipModule(int shipSlotIndex, int moduleSlotIndex, string moduleId,
            Action<bool, int, string> completed)
        {
            return TryStartHangarAction("uninstall_module", shipSlotIndex, string.Empty, completed,
                moduleId, moduleSlotIndex);
        }

        internal static bool TrySelectPlayerShip(int slotIndex, Action<bool, int, string> completed)
        {
            return TryStartHangarAction("select", slotIndex, string.Empty, completed);
        }

        internal static bool TryUsePersonalHangarShip(int slotIndex, bool park, Action<bool, int, string> completed)
        {
            return TryStartHangarAction(park ? "leave_personal" : "select_personal", slotIndex, string.Empty, completed);
        }

        internal static bool TryUseAsyaCollector(bool repair, Action<bool, int, string> completed)
        {
            return TryStartHangarAction(repair ? "repair_asya" : "dock_asya", -1, string.Empty, completed);
        }

        internal static bool TryFinishAsyaDelivery(bool returnShip, Action<bool, int, string> completed)
        {
            return TryStartHangarAction(returnShip ? "return_asya" : "deliver_asya_scrap", -1, string.Empty, completed);
        }

        internal static bool TryCollectAsyaScrap(Action<bool, int, string> completed)
        {
            return TryCollectAsyaScrap((success, amount, bonusAmount, error) => completed?.Invoke(success, amount, error));
        }

        internal static bool TryCollectAsyaScrap(Action<bool, int, int, string> completed)
        {
            int bonus = 0;
            return TryStartHangarAction("collect_asya_scrap", -1, string.Empty,
                (success, amount, error) => completed?.Invoke(success, amount, bonus, error),
                scrapBreakdown: (baseAmount, bonusAmount) => bonus = bonusAmount);
        }

        internal static bool TryAsyaRangeAction(string operation, Action<bool, int, string> completed)
        {
            return TryStartHangarAction(operation, -1, string.Empty, completed);
        }

        internal static bool TryAsyaRepair(string operation, int maximumCost, string ticket, Action<bool, int, string> completed, Action<int, int> changedPrice)
        {
            return TryStartHangarAction(operation, -1, string.Empty, completed,
                maximumRepairCost: maximumCost, adTicket: ticket, changedPrice: changedPrice);
        }

        internal static IEnumerator PrepareAsyaRepairAd(Action<string, bool> completed, string adTicket = null)
        {
            if (!CanUseServerWorld) { completed(null, false); yield break; }
            string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            string token = ProfileService.GetCurrentSessionToken();
            var payload = new HangarActionPayload
            {
                characterId = character, token = token, connectionId = I.connectionId,
                adTicket = adTicket, transactionId = Guid.NewGuid().ToString("N")
            };
            using var request = I.CreateJsonRequest("/dynasty/world/hangar/asya-repair-ad/prepare", JsonUtility.ToJson(payload));
            request.timeout = 8;
            yield return request.SendWebRequest();
            AsyaRepairAdPreparation response = null;
            if (request.result == UnityWebRequest.Result.Success &&
                character == DLWOnlineCharacterRosterService.ActiveCharacterId &&
                token == ProfileService.GetCurrentSessionToken())
            {
                try { response = JsonUtility.FromJson<AsyaRepairAdPreparation>(request.downloadHandler.text); }
                catch (ArgumentException) { }
            }
            completed(response?.success == true ? response.adTicket : null, response?.adVerified == true);
        }

        internal static bool TryLeavePlayerShip(Action<bool, int, string> completed)
        {
            return TryStartHangarAction("leave", -1, string.Empty, completed);
        }

        internal static bool TryFireCombatProjectile(int targetCombatEntityId, string targetPlayerId, Vector2 start,
            Vector2 target, Vector2 direction, Action<bool, DLWOnlineCombatFireResult> completed)
        {
            if (!CanUseServerWorld || I.combatFireInFlight ||
                (targetCombatEntityId <= 0 && string.IsNullOrWhiteSpace(targetPlayerId)) ||
                string.IsNullOrWhiteSpace(I.locationId))
                return false;
            I.StartCoroutine(I.FireCombatProjectileOnline(new CombatFirePayload
            {
                token = ProfileService.I.CurrentSessionToken,
                connectionId = I.connectionId,
                transactionId = Guid.NewGuid().ToString("N"),
                targetCombatEntityId = targetCombatEntityId,
                targetPlayerId = targetPlayerId ?? string.Empty,
                startX = start.x,
                startY = start.y,
                targetX = target.x,
                targetY = target.y,
                directionX = direction.x,
                directionY = direction.y
            }, completed));
            return true;
        }

        internal static bool TrySellPlayerShip(int slotIndex, Action<bool, int, string> completed)
        {
            return TryStartHangarAction("sell", slotIndex, string.Empty, completed);
        }

        internal static bool TryRepairActivePlayerShip(Action<bool, int, string> completed)
        {
            int activeSlotIndex = DLWPlayerShipHangarService.ActiveSlotIndex;
            if (activeSlotIndex < 0)
                return false;
            return TryStartHangarAction("repair", activeSlotIndex, string.Empty, completed);
        }

        private static bool TryStartHangarAction(string operation, int slotIndex, string definitionId,
            Action<bool, int, string> completed, string moduleId = "", int moduleSlotIndex = -1,
            int maximumRepairCost = -1, string adTicket = null, Action<int, int> changedPrice = null,
            Action<int, int> scrapBreakdown = null)
        {
            if (!CanUseServerWorld || I.hangarActionInFlight)
                return false;
            I.StartCoroutine(I.ExecuteHangarActionOnline(new HangarActionPayload
            {
                token = ProfileService.I.CurrentSessionToken,
                connectionId = I.connectionId,
                transactionId = Guid.NewGuid().ToString("N"),
                operation = operation,
                definitionId = definitionId ?? string.Empty,
                moduleId = moduleId ?? string.Empty,
                slotIndex = slotIndex,
                moduleSlotIndex = moduleSlotIndex,
                maximumRepairCost = maximumRepairCost,
                adTicket = adTicket,
                expectedRevision = HasFreshServerSnapshot ? DLWPlayerShipHangarService.Revision : 0
            }, completed, changedPrice, scrapBreakdown));
            return true;
        }

        internal static bool TrySellToMerchantBuyer(int shipId, string resourceId, int amount,
            Action<bool, int, double> completed)
        {
            if (!CanUseServerWorld || I.merchantBuyerSaleInFlight || shipId <= 0 ||
                string.IsNullOrWhiteSpace(resourceId) || amount <= 0)
                return false;
            I.StartCoroutine(I.SellToMerchantBuyerOnline(new MerchantBuyerSellPayload
            {
                token = ProfileService.I.CurrentSessionToken,
                shipId = shipId,
                resourceId = resourceId,
                amount = Mathf.Clamp(amount, 1, 100),
                transactionId = Guid.NewGuid().ToString("N")
            }, completed));
            return true;
        }

        internal static bool TrySetMerchantBuyerInteraction(int shipId, bool active)
        {
            if (!CanUseServerWorld || I.merchantBuyerInteractionInFlight || shipId <= 0)
                return false;
            I.StartCoroutine(I.SetMerchantBuyerInteractionOnline(new MerchantBuyerInteractionPayload
            {
                token = ProfileService.I.CurrentSessionToken,
                shipId = shipId,
                active = active
            }));
            return true;
        }

        internal static bool TryExecuteCentralMarketTrade(string resourceId, DLWMarketOperation operation,
            int quantity, Action<bool, int> completed)
        {
            if (!CanUseServerWorld || I.centralMarketTradeInFlight || string.IsNullOrWhiteSpace(resourceId) ||
                quantity <= 0 || operation == DLWMarketOperation.ImperialOrder)
                return false;
            I.StartCoroutine(I.ExecuteCentralMarketTradeOnline(new CentralMarketTradePayload
            {
                token = ProfileService.I.CurrentSessionToken,
                operation = operation == DLWMarketOperation.Buy ? "buy" : "sell",
                resourceId = resourceId,
                quantity = Mathf.Clamp(quantity, 1, 100),
                transactionId = Guid.NewGuid().ToString("N")
            }, completed));
            return true;
        }

        internal static bool TryPurchaseOutpostBlueprint(Action<bool, int, string> completed)
        {
            if (!CanUseServerWorld || !HasFreshServerSnapshot || I.blueprintPurchaseInFlight)
                return false;
            I.StartCoroutine(I.PurchaseOutpostBlueprintOnline(new BlueprintPurchasePayload
            {
                token = ProfileService.I.CurrentSessionToken,
                blueprintId = "outpost",
                transactionId = Guid.NewGuid().ToString("N")
            }, completed));
            return true;
        }

        internal static bool TryPlaceOutpost(Vector2 position, float angle, Action<bool> completed)
        {
            if (!CanUseServerWorld || !HasFreshServerSnapshot || I.constructionPlaceInFlight ||
                string.IsNullOrWhiteSpace(I.locationId))
                return false;
            I.StartCoroutine(I.PlaceOutpostOnline(new ConstructionPlacePayload
            {
                token = ProfileService.I.CurrentSessionToken,
                blueprintId = "outpost",
                locationId = I.locationId,
                x = position.x,
                y = position.y,
                angle = angle,
                transactionId = Guid.NewGuid().ToString("N")
            }, completed));
            return true;
        }

        internal static bool TryDestroyPlayerOutpost(string entityId, Action<bool, string> completed)
        {
            if (!CanUseServerWorld || !HasFreshServerSnapshot || I.constructionDestroyInFlight ||
                string.IsNullOrWhiteSpace(entityId))
                return false;
            I.StartCoroutine(I.DestroyPlayerOutpostOnline(new ConstructionDestroyPayload
            {
                token = ProfileService.I.CurrentSessionToken,
                entityId = entityId.Trim(),
                transactionId = Guid.NewGuid().ToString("N")
            }, completed));
            return true;
        }

        private IEnumerator ExecuteCentralMarketTradeOnline(CentralMarketTradePayload payload,
            Action<bool, int> completed)
        {
            centralMarketTradeInFlight = true;
            bool accepted = false;
            int totalPrice = 0;
            using (UnityWebRequest request = CreateJsonRequest(CentralMarketTradePath, JsonUtility.ToJson(payload)))
            {
                yield return request.SendWebRequest();
                if (!BackendEndpoints.RequestFailed(request))
                {
                    CentralMarketTradeResponse response =
                        JsonUtility.FromJson<CentralMarketTradeResponse>(request.downloadHandler.text);
                    if (response != null && response.success)
                    {
                        accepted = true;
                        totalPrice = Mathf.Max(0, response.totalPrice);
                        DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                        DLWOnlineCapsuleCargoRuntime.Apply(response.capsuleCargo);
                        DLWImperialCurrencyService.ApplyServer(response.wallet);
                        nextHeartbeatAt = 0f;
                    }
                }
            }
            centralMarketTradeInFlight = false;
            completed?.Invoke(accepted, totalPrice);
        }

        private IEnumerator PurchaseOutpostBlueprintOnline(BlueprintPurchasePayload payload,
            Action<bool, int, string> completed)
        {
            blueprintPurchaseInFlight = true;
            bool accepted = false;
            int price = 0;
            string error = string.Empty;
            using (UnityWebRequest request = CreateJsonRequest(BlueprintPurchasePath, JsonUtility.ToJson(payload)))
            {
                yield return request.SendWebRequest();
                BlueprintPurchaseResponse response = null;
                if (!string.IsNullOrWhiteSpace(request.downloadHandler?.text))
                {
                    try { response = JsonUtility.FromJson<BlueprintPurchaseResponse>(request.downloadHandler.text); }
                    catch (ArgumentException) { response = null; }
                }
                if (!BackendEndpoints.RequestFailed(request) && response != null && response.success)
                {
                    accepted = true;
                    price = Mathf.Max(0, response.price);
                    DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                    DLWOnlineCapsuleCargoRuntime.Apply(response.capsuleCargo);
                    DLWImperialCurrencyService.ApplyServer(response.wallet);
                    nextHeartbeatAt = 0f;
                }
                else
                {
                    error = response != null && !string.IsNullOrWhiteSpace(response.error)
                        ? response.error.Trim()
                        : "HTTP " + request.responseCode;
                    if (request.result == UnityWebRequest.Result.ConnectionError)
                    {
                        error = "connection-error";
                    }
                }
            }
            blueprintPurchaseInFlight = false;
            completed?.Invoke(accepted, price, error);
        }

        private IEnumerator PlaceOutpostOnline(ConstructionPlacePayload payload, Action<bool> completed)
        {
            constructionPlaceInFlight = true;
            bool accepted = false;
            using (UnityWebRequest request = CreateJsonRequest(ConstructionPlacePath, JsonUtility.ToJson(payload)))
            {
                yield return request.SendWebRequest();
                if (!BackendEndpoints.RequestFailed(request))
                {
                    ConstructionPlaceResponse response =
                        JsonUtility.FromJson<ConstructionPlaceResponse>(request.downloadHandler.text);
                    if (response != null && response.success)
                    {
                        accepted = true;
                        DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                        DLWOnlineCapsuleCargoRuntime.Apply(response.capsuleCargo);
                        if (!string.IsNullOrWhiteSpace(response.entityId) && response.outpost != null)
                        {
                            snapshotOutpostIds.Add(response.entityId);
                            ApplyPlayerOutpost(response.entityId, response.outpost);
                        }
                        nextHeartbeatAt = 0f;
                    }
                }
            }
            constructionPlaceInFlight = false;
            completed?.Invoke(accepted);
        }

        private IEnumerator DestroyPlayerOutpostOnline(ConstructionDestroyPayload payload,
            Action<bool, string> completed)
        {
            constructionDestroyInFlight = true;
            bool accepted = false;
            string error = string.Empty;
            using (UnityWebRequest request = CreateJsonRequest(ConstructionDestroyPath, JsonUtility.ToJson(payload)))
            {
                yield return request.SendWebRequest();
                ConstructionDestroyResponse response = null;
                if (!string.IsNullOrWhiteSpace(request.downloadHandler?.text))
                {
                    try { response = JsonUtility.FromJson<ConstructionDestroyResponse>(request.downloadHandler.text); }
                    catch (ArgumentException) { response = null; }
                }
                if (!BackendEndpoints.RequestFailed(request) && response != null && response.success)
                {
                    accepted = true;
                    DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                    RemovePlayerOutpost(string.IsNullOrWhiteSpace(response.entityId) ? payload.entityId : response.entityId);
                    nextHeartbeatAt = 0f;
                }
                else
                {
                    error = response != null && !string.IsNullOrWhiteSpace(response.error)
                        ? response.error.Trim()
                        : "HTTP " + request.responseCode;
                    if (request.result == UnityWebRequest.Result.ConnectionError)
                        error = "connection-error";
                }
            }
            constructionDestroyInFlight = false;
            completed?.Invoke(accepted, error);
        }

        private IEnumerator SetMerchantBuyerInteractionOnline(MerchantBuyerInteractionPayload payload)
        {
            merchantBuyerInteractionInFlight = true;
            using (UnityWebRequest request = CreateJsonRequest(MerchantBuyerInteractionPath, JsonUtility.ToJson(payload)))
            {
                yield return request.SendWebRequest();
                if (!BackendEndpoints.RequestFailed(request))
                {
                    MerchantBuyerInteractionResponse response =
                        JsonUtility.FromJson<MerchantBuyerInteractionResponse>(request.downloadHandler.text);
                    if (response != null && response.success && response.buyer != null)
                    {
                        DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                        DLWOnlineMerchantBuyerRegistry.Apply(response.buyer.shipId,
                            response.buyer.homeLocationId, response.buyer.locationId,
                            response.buyer.status, response.buyer.routeStage,
                            response.buyer.routeDirection, response.buyer.routeIndex,
                            response.buyer.routeLabel, response.buyer.routeMode,
                            response.buyer.routeStartedUnix, response.buyer.routeEndsUnix,
                            response.buyer.routeStartX, response.buyer.routeStartY,
                            response.buyer.routeEndX, response.buyer.routeEndY,
                            response.buyer.x, response.buyer.y, response.buyer.health,
                            response.buyer.maximumHealth, response.buyer.cargoWeight,
                            response.buyer.cargoCapacity, response.buyer.acceptedResources,
                            response.buyer.cargoResourceIds, response.buyer.cargoAmounts, response.buyer.stationObjectId);
                        nextHeartbeatAt = 0f;
                    }
                }
            }
            merchantBuyerInteractionInFlight = false;
        }

        private IEnumerator SellToMerchantBuyerOnline(MerchantBuyerSellPayload payload,
            Action<bool, int, double> completed)
        {
            merchantBuyerSaleInFlight = true;
            bool accepted = false;
            int soldAmount = 0;
            double paidSolars = 0;
            using (UnityWebRequest request = CreateJsonRequest(MerchantBuyerSellPath, JsonUtility.ToJson(payload)))
            {
                yield return request.SendWebRequest();
                if (!BackendEndpoints.RequestFailed(request))
                {
                    MerchantBuyerSellResponse response =
                        JsonUtility.FromJson<MerchantBuyerSellResponse>(request.downloadHandler.text);
                    if (response != null && response.success)
                    {
                        accepted = true;
                        soldAmount = Mathf.Max(0, response.soldAmount);
                        paidSolars = response.paidMilliSolars > 0
                            ? response.paidMilliSolars / 1000d : Mathf.Max(0, response.paidSolars);
                        DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                        DLWOnlineCapsuleCargoRuntime.Apply(response.capsuleCargo);
                        DLWImperialCurrencyService.ApplyServer(response.wallet);
                        if (response.buyer != null)
                        {
                            DLWOnlineMerchantBuyerRegistry.Apply(response.buyer.shipId,
                                response.buyer.homeLocationId, response.buyer.locationId,
                                response.buyer.status, response.buyer.routeStage,
                                response.buyer.routeDirection, response.buyer.routeIndex,
                                response.buyer.routeLabel, response.buyer.routeMode,
                                response.buyer.routeStartedUnix, response.buyer.routeEndsUnix,
                                response.buyer.routeStartX, response.buyer.routeStartY,
                                response.buyer.routeEndX, response.buyer.routeEndY,
                                response.buyer.x, response.buyer.y, response.buyer.health,
                                response.buyer.maximumHealth, response.buyer.cargoWeight,
                                response.buyer.cargoCapacity, response.buyer.acceptedResources,
                                response.buyer.cargoResourceIds, response.buyer.cargoAmounts, response.buyer.stationObjectId);
                        }
                        nextHeartbeatAt = 0f;
                    }
                }
            }
            merchantBuyerSaleInFlight = false;
            completed?.Invoke(accepted, soldAmount, paidSolars);
        }

        private IEnumerator DiscardCargoSlotOnline(CapsuleCargoDiscardPayload payload, Action<bool, int> completed)
        {
            cargoDiscardInFlight = true;
            bool accepted = false;
            int discardedAmount = 0;
            using (UnityWebRequest request = CreateJsonRequest(CapsuleCargoDiscardPath, JsonUtility.ToJson(payload)))
            {
                yield return request.SendWebRequest();
                if (!BackendEndpoints.RequestFailed(request))
                {
                    CapsuleCargoDiscardResponse response = JsonUtility.FromJson<CapsuleCargoDiscardResponse>(request.downloadHandler.text);
                    if (response != null && response.success)
                    {
                        accepted = true;
                        discardedAmount = Mathf.Max(0, response.discardedAmount);
                        DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                        DLWOnlineCapsuleCargoRuntime.Apply(response.capsuleCargo);
                    }
                }
            }
            cargoDiscardInFlight = false;
            completed?.Invoke(accepted, discardedAmount);
        }

        private IEnumerator RearrangeCargoOnline(CapsuleCargoRearrangePayload payload, Action<bool, int> completed)
        {
            cargoRearrangeInFlight = true;
            bool accepted = false;
            int targetSlotIndex = -1;
            using (UnityWebRequest request = CreateJsonRequest(CapsuleCargoRearrangePath, JsonUtility.ToJson(payload)))
            {
                yield return request.SendWebRequest();
                if (!BackendEndpoints.RequestFailed(request))
                {
                    CapsuleCargoRearrangeResponse response =
                        JsonUtility.FromJson<CapsuleCargoRearrangeResponse>(request.downloadHandler.text);
                    if (response != null && response.success)
                    {
                        accepted = true;
                        targetSlotIndex = response.targetSlotIndex;
                        DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                        DLWOnlineCapsuleCargoRuntime.Apply(response.capsuleCargo);
                        nextHeartbeatAt = 0f;
                    }
                }
            }
            cargoRearrangeInFlight = false;
            completed?.Invoke(accepted, targetSlotIndex);
        }

        private IEnumerator PickupJettisonedCargoOnline(CapsuleCargoPickupPayload payload, Action<bool, int> completed)
        {
            cargoPickupInFlight = true;
            bool accepted = false; int picked = 0;
            using (UnityWebRequest request = CreateJsonRequest(CapsuleCargoPickupPath, JsonUtility.ToJson(payload)))
            {
                yield return request.SendWebRequest();
                if (!BackendEndpoints.RequestFailed(request))
                {
                    CapsuleCargoPickupResponse response =
                        JsonUtility.FromJson<CapsuleCargoPickupResponse>(request.downloadHandler.text);
                    if (response != null && response.success)
                    {
                        accepted = true; picked = Mathf.Max(0, response.pickedAmount);
                        DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                        int previousScrap = DLWOnlineCapsuleCargoRuntime.MetalScrapInHold;
                        DLWOnlineCapsuleCargoRuntime.Apply(response.capsuleCargo);
                        DLWScrapPickupFeed.Report(DLWOnlineCapsuleCargoRuntime.MetalScrapInHold - previousScrap);
                        nextHeartbeatAt = 0f;
                    }
                }
            }
            cargoPickupInFlight = false;
            completed?.Invoke(accepted, picked);
        }

        private IEnumerator TowBlackOrbitPodOnline(BlackOrbitPodTowPayload payload, Action<bool, string> completed)
        {
            blackOrbitPodTowInFlight = true;
            bool accepted = false; string error = string.Empty;
            using (UnityWebRequest request = CreateJsonRequest(BlackOrbitPodTowPath, JsonUtility.ToJson(payload)))
            {
                yield return request.SendWebRequest();
                BlackOrbitPodTowResponse response = null;
                if (!string.IsNullOrWhiteSpace(request.downloadHandler?.text))
                    response = JsonUtility.FromJson<BlackOrbitPodTowResponse>(request.downloadHandler.text);
                if (!BackendEndpoints.RequestFailed(request) && response != null && response.success)
                {
                    accepted = true; nextHeartbeatAt = 0f;
                }
                else error = response?.error ?? "pod-tow-unavailable";
            }
            blackOrbitPodTowInFlight = false;
            completed?.Invoke(accepted, error);
        }

        private IEnumerator ExecuteHangarActionOnline(HangarActionPayload payload,
            Action<bool, int, string> completed, Action<int, int> changedPrice = null,
            Action<int, int> scrapBreakdown = null)
        {
            payload.characterId = DLWOnlineCharacterRosterService.ActiveCharacterId;
            hangarActionInFlight = true;
            // A fresh snapshot gives optimistic concurrency protection. Without one, revision 0
            // asks the server to lock and use its own authoritative row immediately.
            payload.expectedRevision = HasFreshServerSnapshot
                ? DLWPlayerShipHangarService.Revision
                : 0;
            RepairQuote revisedPrice = null;
            bool accepted = false;
            int affectedSlotIndex = -1;
            int collectedBase = 0, collectedBonus = 0;
            string error = string.Empty;
            try
            {
                using (UnityWebRequest request = CreateJsonRequest(HangarActionPath, JsonUtility.ToJson(payload)))
                {
                    request.timeout = 6;
                    yield return request.SendWebRequest();
                    HangarActionResponse response = null;
                    if (!string.IsNullOrWhiteSpace(request.downloadHandler?.text))
                    {
                        try
                        {
                            response = JsonUtility.FromJson<HangarActionResponse>(request.downloadHandler.text);
                        }
                        catch (ArgumentException)
                        {
                            error = "СЕРВЕР ВЕРНУЛ НЕКОРРЕКТНЫЙ ОТВЕТ";
                        }
                    }
                    if (payload.token != ProfileService.GetCurrentSessionToken() ||
                        payload.characterId != DLWOnlineCharacterRosterService.ActiveCharacterId)
                    { response = null; error = "ПЕРСОНАЖ ИЛИ СЕССИЯ ИЗМЕНИЛИСЬ"; }
                    if (response != null)
                    {
                        DLWPilotingService.Apply(response.piloting, payload.token, payload.characterId);
                        if (response.playerHangar != null)
                            DLWPlayerShipHangarService.ApplyServer(response.playerHangar);
                        if (response.capsuleCargo != null)
                            DLWOnlineCapsuleCargoRuntime.Apply(response.capsuleCargo);
                        if (response.wallet != null)
                            DLWImperialCurrencyService.ApplyServer(response.wallet);
                        if (response.success)
                        {
                            accepted = true;
                            affectedSlotIndex = response.affectedSlotIndex;
                            if (payload.operation == "collect_asya_scrap")
                            {
                                collectedBonus = Mathf.Clamp(response.scrapPickup?.bonusAmount ?? 0, 0, Mathf.Max(0, affectedSlotIndex));
                                collectedBase = Mathf.Max(0, affectedSlotIndex - collectedBonus);
                            }
                            DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                            nextHeartbeatAt = 0f;
                        }
                        else
                        {
                            error = response.error ?? string.Empty;
                            if (error == "asya-repair-price-changed") revisedPrice = response.repairQuote;
                        }
                    }
                    if (!accepted && string.IsNullOrWhiteSpace(error))
                        error = request.result == UnityWebRequest.Result.ConnectionError
                            ? "НЕТ СВЯЗИ С ONLINE-СЕРВЕРОМ"
                            : request.result == UnityWebRequest.Result.DataProcessingError
                                ? "ОШИБКА ОТВЕТА ONLINE-СЕРВЕРА"
                                : "ONLINE-СЕРВЕР НЕ ПОДТВЕРДИЛ ОПЕРАЦИЮ · HTTP " + request.responseCode;
                }
            }
            finally
            {
                hangarActionInFlight = false;
            }
            if (accepted) scrapBreakdown?.Invoke(collectedBase, collectedBonus);
            completed?.Invoke(accepted, affectedSlotIndex, error);
            if (revisedPrice != null) changedPrice?.Invoke(revisedPrice.solars, revisedPrice.scrap);
        }

        private IEnumerator FireCombatProjectileOnline(CombatFirePayload payload,
            Action<bool, DLWOnlineCombatFireResult> completed)
        {
            combatFireInFlight = true;
            bool accepted = false;
            DLWOnlineCombatFireResult response = null;
            using (UnityWebRequest request = CreateJsonRequest(CombatFirePath, JsonUtility.ToJson(payload)))
            {
                yield return request.SendWebRequest();
                if (!string.IsNullOrWhiteSpace(request.downloadHandler?.text))
                {
                    try { response = JsonUtility.FromJson<DLWOnlineCombatFireResult>(request.downloadHandler.text); }
                    catch (ArgumentException) { response = null; }
                }
                accepted = !BackendEndpoints.RequestFailed(request) && response != null && response.success;
                if (accepted)
                {
                    DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                    nextHeartbeatAt = 0f;
                }
                else
                {
                    string serverError = response != null ? response.error : string.Empty;
                    Debug.LogWarning("[DynastyLegacy] Online combat fire rejected. HTTP " +
                        request.responseCode + " · " + (string.IsNullOrWhiteSpace(serverError)
                            ? request.error : serverError));
                }
            }
            combatFireInFlight = false;
            completed?.Invoke(accepted, response);
        }

        private IEnumerator DispatchResourceShipment(ResourceDispatchPayload payload, Action<bool> completed)
        {
            resourceDispatchInFlight = true;
            bool accepted = false;
            using (UnityWebRequest request = CreateJsonRequest(ResourceDispatchPath, JsonUtility.ToJson(payload)))
            {
                yield return request.SendWebRequest();
                if (!BackendEndpoints.RequestFailed(request))
                {
                    ResourceDispatchResponse response = JsonUtility.FromJson<ResourceDispatchResponse>(request.downloadHandler.text);
                    if (response != null && response.success)
                    {
                        accepted = true;
                        DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                        if (response.state != null)
                        {
                            DLWOnlineResourceCargoRuntime.Apply(response.state.shipId, response.state.locationId,
                                response.state.routeStage, response.state.shipmentId,
                                response.state.routeStartedUnix, response.state.routeEndsUnix,
                                response.state.constructionStone, response.state.metalConcentrate,
                                response.state.mineralConcentrate, response.state.neodymiumConcentrate);
                        }
                    }
                }
            }
            resourceDispatchInFlight = false;
            completed?.Invoke(accepted);
        }

        private void ApplyPlayerOutpost(string entityId, PatrolState state)
        {
            if (remoteLayer == null || state == null || string.IsNullOrWhiteSpace(entityId))
                return;
            if (!playerOutposts.TryGetValue(entityId, out PlayerOutpostView view) || view?.Root == null)
            {
                Sprite sprite = global::DownloadedResources.Load<Sprite>(OutpostResourcePath);
                if (sprite == null)
                {
                    Debug.LogError("[DynastyLegacy] Player outpost sprite is missing: " + OutpostResourcePath);
                    return;
                }
                RectTransform root = CreateRect(remoteLayer, "PlayerOutpost_" + SanitizeObjectName(entityId),
                    new Vector2(1080f, 1080f));
                Image image = root.gameObject.AddComponent<Image>();
                image.sprite = sprite;
                image.preserveAspect = true;
                image.raycastTarget = false;
                root.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, new Vector2(470f, 470f));
                TMP_Text label = CreateText(root, "Owner", string.Empty, 19f, TextAlignmentOptions.Center,
                    new Color(0.42f, 1f, 0.7f, 0.96f));
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                label.rectTransform.pivot = new Vector2(0.5f, 1f);
                label.rectTransform.anchoredPosition = new Vector2(0f, -18f);
                label.rectTransform.sizeDelta = new Vector2(760f, 58f);
                view = new PlayerOutpostView { Root = root };
                playerOutposts[entityId] = view;
                localCapsule?.RefreshObstacles();
            }
            view.Root.anchoredPosition = new Vector2(state.x, state.y);
            view.Root.localRotation = Quaternion.Euler(0f, 0f, state.angle);
            TMP_Text ownerLabel = view.Root.GetComponentInChildren<TMP_Text>(true);
            if (ownerLabel != null)
            {
                string owner = string.IsNullOrWhiteSpace(state.ownerNickname) ? "ИГРОК" : state.ownerNickname.Trim();
                string dynasty = string.IsNullOrWhiteSpace(state.ownerDynastyName) ? string.Empty :
                    "  ·  " + state.ownerDynastyName.Trim();
                ownerLabel.text = "ФОРПОСТ  ·  " + owner + dynasty;
            }
            view.Root.gameObject.SetActive(true);
            DLWPlayerOutpostRegistry.Register(entityId, view.Root, state.ownerPublicPlayerId,
                state.ownerNickname, state.ownerDynastyName, state.constructionProjectId,
                state.commissioned);
            view.Root.SetAsLastSibling();
            localCapsuleRect?.SetAsLastSibling();
        }

        private void RemoveStalePlayerOutposts()
        {
            List<string> stale = null;
            foreach (KeyValuePair<string, PlayerOutpostView> pair in playerOutposts)
            {
                if (snapshotOutpostIds.Contains(pair.Key))
                    continue;
                stale ??= new List<string>();
                stale.Add(pair.Key);
            }
            if (stale == null)
                return;
            for (int i = 0; i < stale.Count; i++)
                RemovePlayerOutpost(stale[i], false);
            localCapsule?.RefreshObstacles();
        }

        private void RemovePlayerOutpost(string entityId, bool refreshObstacles = true)
        {
            if (string.IsNullOrWhiteSpace(entityId))
                return;
            DLWPlayerOutpostRegistry.Unregister(entityId);
            if (playerOutposts.TryGetValue(entityId, out PlayerOutpostView view) && view?.Root != null)
                Destroy(view.Root.gameObject);
            playerOutposts.Remove(entityId);
            snapshotOutpostIds.Remove(entityId);
            if (refreshObstacles)
                localCapsule?.RefreshObstacles();
        }

        private void ApplyRemotePlayer(WorldPlayer player)
        {
            Vector2 samplePosition = new Vector2(player.x, player.y);
            float sampleTime = Time.unscaledTime;
            double serverSampleUtc = ParseUtcSeconds(player.updatedAt);
            if (!remotePlayers.TryGetValue(player.publicPlayerId, out RemoteAvatar avatar))
            {
                avatar = new RemoteAvatar
                {
                    PlayerId = player.publicPlayerId,
                    DisplayPosition = samplePosition,
                    TargetPosition = samplePosition,
                    TargetFacing = player.facing,
                    LastSampleAt = sampleTime,
                    ContractNpc = player.isCharacterNpc,
                    LastHttpSampleUtc = serverSampleUtc,
                    HttpPredictionWindow = player.isCharacterNpc ? .75f : RemotePredictionLimit
                };
                remotePlayers[player.publicPlayerId] = avatar;
            }

            avatar.Nickname = player.nickname;
            avatar.DynastyName = player.dynastyName;
            avatar.RequestedShipDefinitionId = player.activeShipDefinitionId;
            avatar.Snapshot = player;
            avatar.IsCitizen = player.isCitizen;
            avatar.IsCloaked = player.isCloaked;
            avatar.VisualHalfExtents = ResolveRemoteVisualHalfExtents(player,
                player.activeShipDefinitionId, player.isCitizen);

            if (player.isCloaked)
            {
                avatar.ViewVisible = false;
                if (avatar.Root != null && avatar.Root.gameObject.activeSelf)
                    avatar.Root.gameObject.SetActive(false);
            }

            if (!player.isCharacterNpc &&
                avatar.FishNetDriven && sampleTime - avatar.LastFishNetAt <= 1.25f)
            {
                if (!player.isCloaked && avatar.Root != null && avatar.Root.gameObject.activeSelf)
                    ApplyRemotePlayerPresentation(avatar, player);
                return;
            }
            bool changingTransport = avatar.FishNetDriven || avatar.ContractNpc != player.isCharacterNpc;
            bool freshSample = changingTransport || serverSampleUtc <= 0 ||
                serverSampleUtc > avatar.LastHttpSampleUtc;
            if (freshSample)
            {
                float arrivalInterval = sampleTime - avatar.LastSampleAt;
                float sampleInterval = serverSampleUtc > 0 && avatar.LastHttpSampleUtc > 0
                    ? (float)(serverSampleUtc - avatar.LastHttpSampleUtc) : arrivalInterval;
                Vector2 delta = samplePosition - avatar.TargetPosition;
                Vector2 measuredVelocity = Vector2.ClampMagnitude(delta / Mathf.Max(.05f, sampleInterval),
                    RemoteMaximumSpeed);
                avatar.EstimatedVelocity = changingTransport ? Vector2.zero :
                    Vector2.Lerp(avatar.EstimatedVelocity, measuredVelocity, delta.sqrMagnitude > .0001f ? .55f : .8f);
                avatar.LastSampleAt = sampleTime;
                avatar.LastHttpSampleUtc = serverSampleUtc;
                avatar.TargetPosition = samplePosition;
                avatar.TargetFacing = player.facing;
                avatar.HttpPredictionWindow = Mathf.Lerp(avatar.HttpPredictionWindow,
                    Mathf.Clamp(arrivalInterval * 1.35f, RemotePredictionLimit, 1.5f), .35f);
            }
            avatar.ContractNpc = player.isCharacterNpc;
            avatar.FishNetDriven = false;
            if (!player.isCloaked && avatar.Root != null && avatar.Root.gameObject.activeSelf)
                ApplyRemotePlayerPresentation(avatar, player);
        }

        private void ApplyRemotePlayerPresentation(RemoteAvatar avatar, WorldPlayer player)
        {
            if (avatar?.Root == null || player == null)
                return;
            ApplyRemotePresentation(avatar, player);
            if (avatar.Name != null)
            {
                avatar.Name.richText = true;
                avatar.Name.text = BuildWorldPlayerLabel(player);
            }
            DLWWorldInteractionTarget playerTarget = avatar.InteractionTarget;
            string visibleContactName = string.IsNullOrWhiteSpace(player.contactLabel)
                ? (string.IsNullOrWhiteSpace(player.nickname) ? "КОНТАКТ" : player.nickname)
                : player.contactLabel;
            string visibleContactRole = player.contactClassificationKnown
                ? (player.isCharacterNpc
                    ? (player.isOwnedBySelf ? "ВАШ ПЕРСОНАЖ · " : "ПЕРСОНАЖ · ") +
                      (string.IsNullOrWhiteSpace(player.characterRole) ? "НЕИЗВЕСТНАЯ РОЛЬ" : player.characterRole)
                    : string.IsNullOrWhiteSpace(player.dynastyName) ? "ПОДТВЕРЖДЁННЫЙ ПИЛОТ" : player.dynastyName)
                : "НЕИДЕНТИФИЦИРОВАННЫЙ КОНТАКТ";
            if (!player.isSelf && !player.isOwnedBySelf)
            {
                var acquaintance = DLWPlayerAcquaintancesRuntime.Find(player.ownerPublicPlayerId ?? player.publicPlayerId, player.activeCharacterId);
                visibleContactName = acquaintance != null ? DLWPlayerAcquaintancesRuntime.DisplayName(acquaintance) : DLWPlayerAcquaintancesRuntime.Stranger(player.gender);
                visibleContactRole = acquaintance?.dynastyName ?? string.Empty;
            }
            playerTarget?.UpdateIdentity(visibleContactName, visibleContactRole);
            bool combatContractNpc = player.isCharacterNpc && player.combatEntityId > 0 &&
                player.maximumHealth > 0f;
            if (playerTarget != null)
            {
                playerTarget.SetRemoteCharacter(!combatContractNpc && !player.isOwnedBySelf ? player.activeCharacterId : null);
                playerTarget.SetRemoteOwner(string.IsNullOrEmpty(player.ownerPublicPlayerId) ? player.publicPlayerId : player.ownerPublicPlayerId,
                    player.controlState, player.canReceiveContactRequests);
                playerTarget.SetSocialCharacter(player.isOwnedBySelf ? player.activeCharacterId : null);
                playerTarget.UpdateTargetKind(combatContractNpc
                    ? DLWInteractionTargetKind.Npc : DLWInteractionTargetKind.Player,
                    combatContractNpc ? "contract-patrol-" + player.combatEntityId : player.publicPlayerId);
                playerTarget.SetPlayerCombatEligible(!player.isCharacterNpc &&
                    !string.IsNullOrWhiteSpace(player.activeShipDefinitionId));
                if (combatContractNpc)
                    playerTarget.UpdateDetails("ИПК-1 «СТРАЖ»",
                        "Лёгкий имперский патрульный корабль контрактной службы. " +
                        "Экипаж ведёт разведку внешнего сектора и передаёт данные на караульный аванпост.");
            }
            DLWContractPatrolCombatTarget contractTarget = avatar.Root != null
                ? avatar.Root.GetComponent<DLWContractPatrolCombatTarget>() : null;
            if (combatContractNpc)
            {
                if (contractTarget == null)
                    contractTarget = avatar.Root.gameObject.AddComponent<DLWContractPatrolCombatTarget>();
                contractTarget.ApplySnapshot(player.combatEntityId, player.health, player.maximumHealth);
            }
            else if (contractTarget != null)
                Destroy(contractTarget);
        }

        private void ApplyFishNetRemotePlayerSample(string playerId, string nickname,
            string dynastyName, string shipDefinitionId, Vector2 position, Vector2 serverVelocity,
            float facing, uint sequence)
        {
            if (cloakedPlayerIds.Contains(playerId))
            {
                if (remotePlayers.TryGetValue(playerId, out RemoteAvatar hiddenAvatar))
                {
                    hiddenAvatar.IsCloaked = true;
                    hiddenAvatar.ViewVisible = false;
                    if (hiddenAvatar.Root != null && hiddenAvatar.Root.gameObject.activeSelf)
                        hiddenAvatar.Root.gameObject.SetActive(false);
                }
                return;
            }
            float now = Time.unscaledTime;
            if (!remotePlayers.TryGetValue(playerId, out RemoteAvatar avatar))
            {
                avatar = new RemoteAvatar
                {
                    PlayerId = playerId,
                    DisplayPosition = position,
                    TargetPosition = position,
                    TargetFacing = facing,
                    EstimatedVelocity = Vector2.ClampMagnitude(serverVelocity, RemoteMaximumSpeed),
                    LastSampleAt = now,
                    HttpPredictionWindow = RemotePredictionLimit,
                    FishNetDriven = true,
                    LastFishNetAt = now,
                    LastFishNetSequence = sequence
                };
                remotePlayers[playerId] = avatar;
            }
            else
            {
                if (avatar.FishNetDriven && sequence != 0 && sequence <= avatar.LastFishNetSequence)
                    return;
                Vector2 boundedVelocity = Vector2.ClampMagnitude(serverVelocity, RemoteMaximumSpeed);
                avatar.EstimatedVelocity = Vector2.Lerp(avatar.EstimatedVelocity, boundedVelocity, 0.72f);
                avatar.TargetPosition = position;
                avatar.TargetFacing = facing;
                avatar.LastSampleAt = now;
                avatar.FishNetDriven = true;
                avatar.LastFishNetAt = now;
                avatar.LastFishNetSequence = sequence;
            }

            avatar.Nickname = nickname;
            avatar.DynastyName = dynastyName;
            avatar.RequestedShipDefinitionId = shipDefinitionId;
            avatar.IsCloaked = false;
            avatar.VisualHalfExtents = ResolveRemoteVisualHalfExtents(null, shipDefinitionId,
                avatar.IsCitizen);
            if (avatar.Root != null && avatar.Root.gameObject.activeSelf)
                ApplyFishNetPresentation(avatar);
        }

        private bool EnsureRemoteAvatarVisual(RemoteAvatar avatar)
        {
            if (avatar == null)
                return false;
            if (avatar.Root != null)
                return true;
            if (remoteLayer == null)
                return false;
            Sprite capsuleSprite = global::DownloadedResources.Load<Sprite>(CapsuleResourcePath);
            if (capsuleSprite == null)
                return false;

            RectTransform root = CreateRect(remoteLayer, "OnlinePlayer_" + SanitizeObjectName(avatar.PlayerId), new Vector2(64f, 100f));
            RectTransform body = CreateRect(root, "Capsule", root.sizeDelta);
            Image image = body.gameObject.AddComponent<Image>();
            image.sprite = capsuleSprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.color = new Color(0.78f, 0.94f, 1f, 0.96f);

            TMP_Text label = CreateText(root, "PlayerName", BuildPlayerLabel(avatar.Nickname, avatar.DynastyName), 18f,
                TextAlignmentOptions.Center, new Color(0.76f, 0.92f, 1f, 0.96f));
            label.richText = true;
            label.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(0f, -8f);
            label.rectTransform.sizeDelta = new Vector2(280f, 54f);
            DLWWorldInteractionTarget interactionTarget = DLWWorldInteractionTarget.Attach(root,
                DLWInteractionTargetKind.Player, avatar.PlayerId,
                GameLocalization.Text("dlw.player.stranger"), string.Empty,
                new Vector2(210f, 240f));
            avatar.Root = root;
            avatar.Body = body;
            avatar.Image = image;
            avatar.Name = label;
            avatar.InteractionTarget = interactionTarget;
            avatar.Root.anchoredPosition = avatar.DisplayPosition;
            if (avatar.Snapshot != null)
                ApplyRemotePlayerPresentation(avatar, avatar.Snapshot);
            else
                ApplyFishNetPresentation(avatar);
            return true;
        }

        private void ApplyFishNetPresentation(RemoteAvatar avatar)
        {
            if (avatar?.Root == null)
                return;
            ApplyRemoteVehicle(avatar, avatar.RequestedShipDefinitionId, avatar.IsCitizen);
            var contact = avatar.Snapshot != null ? DLWPlayerAcquaintancesRuntime.Find(
                string.IsNullOrEmpty(avatar.Snapshot.ownerPublicPlayerId) ? avatar.PlayerId : avatar.Snapshot.ownerPublicPlayerId,
                avatar.Snapshot.activeCharacterId) : null;
            string contactName = contact != null ? DLWPlayerAcquaintancesRuntime.DisplayName(contact) :
                DLWPlayerAcquaintancesRuntime.Stranger(avatar.Snapshot?.gender);
            if (avatar.Name != null)
            {
                avatar.Name.richText = true;
                avatar.Name.text = DLWPlayerAcquaintancesRuntime.StatusName(contactName, avatar.Snapshot?.controlState);
            }
            DLWWorldInteractionTarget playerTarget = avatar.InteractionTarget;
            playerTarget?.UpdateIdentity(contactName, contact?.dynastyName ?? string.Empty);
            playerTarget?.SetPlayerCombatEligible(
                !string.IsNullOrWhiteSpace(avatar.RequestedShipDefinitionId));
        }

        private static Vector2 ResolveRemoteVisualHalfExtents(WorldPlayer player,
            string definitionId, bool isCitizen)
        {
            Vector2 size;
            string npcPath = player != null ? player.npcSpriteResource : string.Empty;
            if (player != null && player.isCharacterNpc && !string.IsNullOrWhiteSpace(npcPath))
            {
                size = npcPath.Contains("cryo_ice_harvester", StringComparison.OrdinalIgnoreCase)
                    ? new Vector2(178f, 122f)
                    : npcPath.Contains("ice_water_transport", StringComparison.OrdinalIgnoreCase)
                        ? new Vector2(165f, 300f)
                        : npcPath.Contains("farmlands_harvest", StringComparison.OrdinalIgnoreCase)
                            ? new Vector2(150f, 170f)
                            : npcPath.Contains("agrarian_cargo", StringComparison.OrdinalIgnoreCase)
                                ? new Vector2(155f, 235f)
                                : npcPath.Contains("mining", StringComparison.OrdinalIgnoreCase)
                                    ? new Vector2(150f, 150f) : new Vector2(185f, 185f);
            }
            else
            {
                DLWPlayerShipDefinition definition = DLWPlayerShipCatalog.Find(definitionId ?? string.Empty);
                size = definition != null ? definition.WorldSize : new Vector2(64f, 100f);
            }

            // The label and interaction halo extend beyond a small capsule or hull.
            return new Vector2(Mathf.Max(140f, size.x * 0.5f),
                Mathf.Max(120f, size.y * 0.5f));
        }

        private void ApplyRemoteVehicle(RemoteAvatar avatar, string definitionId, bool isCitizen = false)
        {
            string normalized = definitionId ?? string.Empty;
            DLWPlayerShipDefinition definition = DLWPlayerShipCatalog.Find(normalized);
            string presentationKey = definition != null
                ? normalized
                : isCitizen ? "capsule:citizen" : "capsule:emergency";
            if (avatar == null || avatar.Image == null ||
                string.Equals(avatar.ShipDefinitionId, presentationKey, StringComparison.Ordinal))
                return;
            Sprite sprite = definition != null
                ? global::DownloadedResources.Load<Sprite>(definition.SpriteResourcePath)
                : global::DownloadedResources.Load<Sprite>(isCitizen ? CitizenCapsuleResourcePath : CapsuleResourcePath);
            if (sprite == null)
                return;
            Vector2 size = definition != null ? definition.WorldSize : new Vector2(64f, 100f);
            avatar.Root.sizeDelta = size;
            avatar.Body.sizeDelta = size;
            avatar.Image.sprite = sprite;
            avatar.Image.color = Color.white;
            avatar.SpriteRotationOffset = 0f;
            avatar.ShipDefinitionId = presentationKey;
            avatar.IsCitizen = isCitizen;
        }

        private void ApplyRemotePresentation(RemoteAvatar avatar, WorldPlayer player)
        {
            if (avatar == null || player == null) return;
            SetSocialSpeechCloud(player.publicPlayerId, avatar.Root,
                player.activityState == "social_talk" || player.contractPhase == "social_talk");
            if (!player.isCharacterNpc || string.IsNullOrWhiteSpace(player.npcSpriteResource))
            {
                ApplyRemoteVehicle(avatar, player.activeShipDefinitionId, player.isCitizen);
                return;
            }
            string visualKey = "npc:" + player.npcSpriteResource;
            if (string.Equals(avatar.ShipDefinitionId, visualKey, StringComparison.Ordinal)) return;
            Sprite sprite = global::DownloadedResources.Load<Sprite>(player.npcSpriteResource);
            if (sprite == null) return;
            string path = player.npcSpriteResource;
            Vector2 size = path.Contains("cryo_ice_harvester", StringComparison.OrdinalIgnoreCase)
                ? new Vector2(178f, 122f)
                : path.Contains("ice_water_transport", StringComparison.OrdinalIgnoreCase)
                    ? new Vector2(165f, 300f)
                    : path.Contains("farmlands_harvest", StringComparison.OrdinalIgnoreCase)
                        ? new Vector2(150f, 170f)
                        : path.Contains("agrarian_cargo", StringComparison.OrdinalIgnoreCase)
                            ? new Vector2(155f, 235f)
                            : path.Contains("mining", StringComparison.OrdinalIgnoreCase)
                                ? new Vector2(150f, 150f) : new Vector2(185f, 185f);
            avatar.Root.sizeDelta = size;
            avatar.Body.sizeDelta = size;
            avatar.Image.sprite = sprite;
            avatar.Image.color = Color.white;
            avatar.SpriteRotationOffset = path.Contains("cryo_ice_harvester",
                StringComparison.OrdinalIgnoreCase) ? -90f : 0f;
            avatar.ShipDefinitionId = visualKey;
        }

        private void UpdateRemotePlayers()
        {
            float now = Time.unscaledTime;
            foreach (RemoteAvatar avatar in remotePlayers.Values)
            {
                if (avatar == null)
                    continue;
                bool fishNetFresh = avatar.FishNetDriven && now - avatar.LastFishNetAt <= 1.25f;
                float response = fishNetFresh ? 20f : avatar.ContractNpc ? 11f : RemotePositionResponse;
                float predictionLimit = fishNetFresh ? .14f : avatar.HttpPredictionWindow;
                float blend = 1f - Mathf.Exp(-Time.unscaledDeltaTime * response);
                float sinceSample = fishNetFresh ? Mathf.Clamp(now - avatar.LastSampleAt, 0f, predictionLimit) :
                    EasePredictionTime(now - avatar.LastSampleAt, predictionLimit);
                Vector2 predictedPosition = avatar.TargetPosition + avatar.EstimatedVelocity * sinceSample;
                avatar.DisplayPosition = Vector2.Lerp(avatar.DisplayPosition, predictedPosition, blend);

                bool selected = avatar.InteractionTarget != null &&
                    DLWWorldInteractionSelection.Current == avatar.InteractionTarget;
                bool visible = !avatar.IsCloaked && (selected || DLWWorldViewBudget.IsVisible(remoteLayer,
                    avatar.DisplayPosition, avatar.VisualHalfExtents, avatar.ViewVisible));
                if (!visible)
                {
                    avatar.ViewVisible = false;
                    if (avatar.Root != null && avatar.Root.gameObject.activeSelf)
                        avatar.Root.gameObject.SetActive(false);
                    continue;
                }

                bool becameVisible = !avatar.ViewVisible;
                avatar.ViewVisible = true;
                bool hadVisual = avatar.Root != null;
                if (!EnsureRemoteAvatarVisual(avatar))
                    continue;
                avatar.Root.anchoredPosition = avatar.DisplayPosition;
                if (!avatar.Root.gameObject.activeSelf)
                    avatar.Root.gameObject.SetActive(true);
                if (becameVisible && hadVisual)
                {
                    if (avatar.Snapshot != null)
                        ApplyRemotePlayerPresentation(avatar, avatar.Snapshot);
                    else
                        ApplyFishNetPresentation(avatar);
                }
                if (avatar.Body != null)
                {
                    float targetFacing = avatar.TargetFacing;
                    if (avatar.ContractNpc && avatar.EstimatedVelocity.sqrMagnitude > 4f)
                        targetFacing = Mathf.Atan2(avatar.EstimatedVelocity.y,
                            avatar.EstimatedVelocity.x) * Mathf.Rad2Deg - 90f;
                    targetFacing += avatar.SpriteRotationOffset;
                    float angle = Mathf.LerpAngle(avatar.Body.localEulerAngles.z, targetFacing, blend);
                    avatar.Body.localRotation = Quaternion.Euler(0f, 0f, angle);
                }
            }
        }

        internal static float EasePredictionTime(float elapsed, float limit)
        {
            float linearEnd = limit * .5f;
            if (elapsed <= linearEnd || linearEnd <= 0f) return Mathf.Max(0f, Mathf.Min(elapsed, limit));
            float tail = Mathf.Clamp01((elapsed - linearEnd) / linearEnd);
            return linearEnd + linearEnd * (tail - .5f * tail * tail);
        }

        private void ApplySpeech(WorldSpeech speech)
        {
            if (speech == null || string.IsNullOrWhiteSpace(speech.text) || string.IsNullOrWhiteSpace(speech.publicPlayerId))
                return;
            string speakerId = speech.isSelf ? ResolveLocalPlayerId() : speech.publicPlayerId;
            if (lastSpeechIds.TryGetValue(speakerId, out long lastId) && speech.id <= lastId)
                return;
            lastSpeechIds[speakerId] = speech.id;
            string speaker = speech.isSelf ? speech.nickname : GameLocalization.Text("dlw.player.stranger");
            if (!speech.isSelf && remotePlayers.TryGetValue(speakerId, out var remote))
                speaker = DLWPlayerAcquaintancesRuntime.Find(speakerId, remote.Snapshot?.activeCharacterId)?.name
                    ?? DLWPlayerAcquaintancesRuntime.Stranger(remote.Snapshot?.gender);
            ShowSpeechBubble(speakerId, speaker, speech.text, ParseUtcSeconds(speech.expiresAt));
        }

        private void ShowSpeechBubble(string playerId, string nickname, string message, double expiresUtcSeconds)
        {
            if (worldRoot == null)
                return;
            if (!speechBubbles.TryGetValue(playerId, out SpeechBubble bubble) || bubble.Root == null)
            {
                RectTransform root = CreateRect(worldRoot, "SpeechBubble_" + SanitizeObjectName(playerId), new Vector2(430f, 112f));
                Image background = root.gameObject.AddComponent<Image>();
                background.color = new Color(0.025f, 0.055f, 0.075f, 0.94f);
                background.raycastTarget = false;
                TMP_Text text = CreateText(root, "Text", string.Empty, 20f, TextAlignmentOptions.Center, Color.white);
                text.richText = false;
                text.rectTransform.anchorMin = Vector2.zero;
                text.rectTransform.anchorMax = Vector2.one;
                text.rectTransform.offsetMin = new Vector2(18f, 12f);
                text.rectTransform.offsetMax = new Vector2(-18f, -12f);
                bubble = new SpeechBubble { Root = root, Text = text, PlayerId = playerId };
                speechBubbles[playerId] = bubble;
            }
            bubble.Text.text = string.IsNullOrWhiteSpace(nickname) ? message : nickname + ": " + message;
            bubble.ExpiresUtcSeconds = expiresUtcSeconds > 0d
                ? expiresUtcSeconds
                : DLWImperialWorldClock.UtcNowSeconds + 12d;
            bubble.Root.gameObject.SetActive(true);
            bubble.Root.SetAsLastSibling();
        }

        private void UpdateSpeechBubbles()
        {
            double now = DLWImperialWorldClock.UtcNowSeconds;
            foreach (SpeechBubble bubble in speechBubbles.Values)
            {
                if (bubble?.Root == null)
                    continue;
                if (now >= bubble.ExpiresUtcSeconds)
                {
                    bubble.Root.gameObject.SetActive(false);
                    continue;
                }

                RectTransform target = null;
                if (localCapsuleRect != null && IsLocalPlayerId(bubble.PlayerId))
                    target = localCapsuleRect;
                else if (remotePlayers.TryGetValue(bubble.PlayerId, out RemoteAvatar avatar))
                    target = avatar.Root;
                if (target == null)
                {
                    bubble.Root.gameObject.SetActive(false);
                    continue;
                }
                bubble.Root.anchoredPosition = target.anchoredPosition + new Vector2(0f, 170f);
            }
        }

        private void SetSocialSpeechCloud(string key, RectTransform target, bool talking)
        {
            if (!socialSpeechClouds.TryGetValue(key, out SocialSpeechCloud cloud))
            {
                if (!talking || target == null || worldRoot == null) return;
                RectTransform root = CreateRect(worldRoot, "SocialSpeechCloud_" + SanitizeObjectName(key), new Vector2(116f, 86f));
                var background = root.gameObject.AddComponent<DLWSocialSpeechCloudGraphic>();
                background.color = new Color(1f, 1f, 1f, .97f);
                background.raycastTarget = false;
                Color green = new Color(.12f, .68f, .28f, 1f);
                Image face = DLWPhoneHudStyle.Icon(root, "mood-happy", green, 43f, 0f, "HappyFace");
                face.raycastTarget = false;
                face.rectTransform.anchorMin = face.rectTransform.anchorMax = new Vector2(.5f, .5f);
                face.rectTransform.pivot = new Vector2(.5f, .5f);
                face.rectTransform.anchoredPosition = new Vector2(-16f, 7f);
                TMP_Text plus = CreateText(root, "SocialPlus", "+", 40f, TextAlignmentOptions.Center, green);
                plus.raycastTarget = false;
                plus.fontStyle = FontStyles.Bold;
                plus.rectTransform.anchorMin = plus.rectTransform.anchorMax = new Vector2(.5f, .5f);
                plus.rectTransform.pivot = new Vector2(.5f, .5f);
                plus.rectTransform.sizeDelta = new Vector2(36f, 48f);
                plus.rectTransform.anchoredPosition = new Vector2(30f, 8f);
                cloud = new SocialSpeechCloud { Root = root, Target = target };
                socialSpeechClouds[key] = cloud;
            }
            cloud.Target = target;
            cloud.ConfirmedUntil = talking ? Time.unscaledTime + 5f : 0f;
            if (cloud.Root != null && cloud.Root.gameObject.activeSelf != talking)
                cloud.Root.gameObject.SetActive(talking);
        }

        private void UpdateSocialSpeechClouds()
        {
            float now = Time.unscaledTime;
            foreach (SocialSpeechCloud cloud in socialSpeechClouds.Values)
            {
                if (cloud.Root == null) continue;
                bool visible = cloud.Target != null && cloud.Target.gameObject.activeInHierarchy && now < cloud.ConfirmedUntil;
                if (cloud.Root.gameObject.activeSelf != visible) cloud.Root.gameObject.SetActive(visible);
                if (visible)
                    cloud.Root.anchoredPosition = cloud.Target.anchoredPosition +
                        new Vector2(0f, cloud.Target.rect.height * .5f + 58f);
            }
            UpdateSocialProgressRing(now);
        }

        private void UpdateSocialProgressRing(float now)
        {
            string activeId = DLWOnlineCharacterRosterService.ActiveCharacterId;
            bool talking = socialSpeechClouds.TryGetValue("local", out var localCloud) &&
                now < localCloud.ConfirmedUntil && localCapsuleRect != null;
            if (!talking) ringActivity = null;
            if (ringCharacterId != activeId)
            {
                ringCharacterId = activeId; ringActivity = null;
                ringGeneration++; ringRequestPending = false; ringNextPoll = 0f;
            }
            if (talking && !ringRequestPending && now >= ringNextPoll && !string.IsNullOrEmpty(activeId))
            {
                ringRequestPending = true;
                ringNextPoll = now + 2f;
                int generation = ringGeneration;
                StartCoroutine(DLWCharacterSocialService.Send(activeId, null, null, response =>
                {
                    if (generation != ringGeneration) return;
                    ringRequestPending = false;
                    ringActivity = response.success ? response.currentActivity : null;
                    ringReceivedAt = Time.unscaledTime;
                }));
            }
            RectTransform partner = null;
            if (talking && ringActivity?.phase == "talk" && now - ringReceivedAt < 5f)
            {
                string partnerId = ringActivity.sourceCharacterId == activeId ? ringActivity.targetCharacterId :
                    ringActivity.targetCharacterId == activeId ? ringActivity.sourceCharacterId : null;
                foreach (var avatar in remotePlayers.Values)
                {
                    if (partnerId == null || avatar?.Root == null || !avatar.Root.gameObject.activeInHierarchy) continue;
                    var target = avatar.Root.GetComponentInChildren<DLWWorldInteractionTarget>();
                    if (target != null && target.SocialCharacterId == partnerId) { partner = avatar.Root; break; }
                }
            }
            bool visible = partner != null && worldRoot != null;
            if (visible && socialProgressRing == null)
            {
                var rect = CreateRect(worldRoot, "SocialConversationProgress", new Vector2(88f, 88f));
                socialProgressRing = rect.gameObject.AddComponent<DLWSocialProgressRingGraphic>();
                socialProgressRing.raycastTarget = false;
            }
            if (socialProgressRing == null) return;
            if (socialProgressRing.gameObject.activeSelf != visible) socialProgressRing.gameObject.SetActive(visible);
            if (!visible) return;
            socialProgressRing.rectTransform.position = (localCapsuleRect.position + partner.position) * .5f;
            float remaining = Mathf.Max(0f, ringActivity.remainingSeconds - (now - ringReceivedAt));
            if (ringTransactionId != ringActivity.transactionId)
            {
                ringTransactionId = ringActivity.transactionId;
                ringDisplayedProgress = 0f;
            }
            ringDisplayedProgress = Mathf.Max(ringDisplayedProgress, 1f - remaining / Mathf.Max(1f, ringActivity.durationSeconds));
            socialProgressRing.SetProgress(ringDisplayedProgress);
        }

        private void CreateRemoteLayer()
        {
            remoteLayer = CreateRect(worldRoot, "OnlinePlayers",
                DLWOrbitalSceneLayout.ResolveWorldHalfSize(worldRoot) * 2f);
            remoteLayer.anchorMin = new Vector2(0.5f, 0.5f);
            remoteLayer.anchorMax = new Vector2(0.5f, 0.5f);
            remoteLayer.anchoredPosition = Vector2.zero;
            remoteLayer.SetSiblingIndex(Mathf.Max(0, localCapsuleRect.GetSiblingIndex()));
            localCapsuleRect.SetAsLastSibling();
        }

        private void CreateStealthHud()
        {
            if (composerCanvas == null)
                return;
            RectTransform root = CreateScreenRect(composerCanvas.transform, "StealthSkillHud",
                new Vector2(270f, 72f), new Vector2(1f, 0f), new Vector2(-154f, 46f));
            stealthHudButton = CreateButton(root, "ActivateStealth", "ПОКРОВ ПУСТОТЫ",
                new Color(0.19f, 0.055f, 0.28f, 0.97f));
            stealthHudButton.onClick.AddListener(ActivateStealthFromHud);
            stealthHudLabel = stealthHudButton.GetComponentInChildren<TMP_Text>();
            stealthHudRoot = root.gameObject;
            RefreshStealthHud();
        }

        private void OnStealthSkillChanged()
        {
            localCapsule?.ApplyStealthVisual(DLWStealthSkillService.IsActive);
            RefreshStealthHud();
        }

        private void RefreshStealthHud()
        {
            if (stealthHudRoot == null)
                return;
            stealthHudRoot.SetActive(DLWStealthSkillService.Learned);
            if (!DLWStealthSkillService.Learned || stealthHudLabel == null || stealthHudButton == null)
                return;
            if (Time.unscaledTime < stealthHudNoticeUntil && !string.IsNullOrWhiteSpace(stealthHudNotice))
                stealthHudLabel.text = stealthHudNotice;
            else if (stealthActionInFlight)
                stealthHudLabel.text = "АКТИВАЦИЯ…";
            else if (DLWStealthSkillService.IsActive)
                stealthHudLabel.text = "НЕВИДИМОСТЬ  ·  " + DLWStealthSkillService.ActiveRemainingSeconds + " С";
            else if (!DLWStealthSkillService.IsReady)
                stealthHudLabel.text = "ПЕРЕЗАРЯДКА  ·  " + DLWStealthSkillService.CooldownRemainingSeconds + " С";
            else
                stealthHudLabel.text = "ПОКРОВ ПУСТОТЫ";
            stealthHudButton.interactable = !stealthActionInFlight && DLWStealthSkillService.IsReady;
        }

        private void ActivateStealthFromHud()
        {
            if (!TryActivateStealthSkill((success, message) =>
                {
                    stealthHudNotice = message;
                    stealthHudNoticeUntil = Time.unscaledTime + (success ? 1.5f : 2.5f);
                    RefreshStealthHud();
                }))
            {
                stealthHudNotice = "НЕТ СВЯЗИ";
                stealthHudNoticeUntil = Time.unscaledTime + 2f;
                RefreshStealthHud();
            }
        }

        private void CreateComposer()
        {
            GameObject canvasObject = new GameObject("DLW_WorldSpeechUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            composerCanvas = canvasObject.GetComponent<Canvas>();
            composerCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            composerCanvas.sortingOrder = 250;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform closed = CreateScreenRect(composerCanvas.transform, "Closed", new Vector2(280f, 60f), new Vector2(0.5f, 0f), new Vector2(0f, 38f));
            Button openButton = CreateButton(closed, "Open", "СООБЩЕНИЕ", new Color(0.035f, 0.17f, 0.22f, 0.95f));
            openButton.onClick.AddListener(OpenComposer);
            composerClosed = closed.gameObject;
            DLWCollapsibleHudColumns.Register(closed, DLWCollapsibleHudColumns.Side.Right, 60f);

            RectTransform open = CreateScreenRect(composerCanvas.transform, "Open", new Vector2(780f, 68f), new Vector2(0.5f, 0f), new Vector2(0f, 38f));
            Image openBackground = open.gameObject.AddComponent<Image>();
            openBackground.color = new Color(0.015f, 0.04f, 0.055f, 0.97f);
            composerInput = CreateInput(open);
            RectTransform sendRect = CreateRect(open, "SendArea", new Vector2(170f, 54f));
            sendRect.anchorMin = new Vector2(1f, 0.5f);
            sendRect.anchorMax = new Vector2(1f, 0.5f);
            sendRect.pivot = new Vector2(1f, 0.5f);
            sendRect.anchoredPosition = new Vector2(-7f, 0f);
            Button send = CreateButton(sendRect, "Send", "СКАЗАТЬ", new Color(0.18f, 0.42f, 0.22f, 0.98f));
            send.onClick.AddListener(SubmitComposer);
            composerOpen = open.gameObject;
            composerOpen.SetActive(false);
        }

        private TMP_InputField CreateInput(RectTransform parent)
        {
            RectTransform root = CreateRect(parent, "Input", new Vector2(580f, 54f));
            root.anchorMin = new Vector2(0f, 0.5f);
            root.anchorMax = new Vector2(0f, 0.5f);
            root.pivot = new Vector2(0f, 0.5f);
            root.anchoredPosition = new Vector2(7f, 0f);
            Image background = root.gameObject.AddComponent<Image>();
            background.color = new Color(0.06f, 0.09f, 0.11f, 1f);

            TMP_Text text = CreateText(root, "Text", string.Empty, 22f, TextAlignmentOptions.Left, Color.white);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(14f, 6f);
            text.rectTransform.offsetMax = new Vector2(-14f, -6f);
            TMP_Text placeholder = CreateText(root, "Placeholder", "Сообщение игрокам рядом…", 20f,
                TextAlignmentOptions.Left, new Color(0.55f, 0.67f, 0.72f, 0.72f));
            placeholder.rectTransform.anchorMin = Vector2.zero;
            placeholder.rectTransform.anchorMax = Vector2.one;
            placeholder.rectTransform.offsetMin = new Vector2(14f, 6f);
            placeholder.rectTransform.offsetMax = new Vector2(-14f, -6f);

            TMP_InputField input = root.gameObject.AddComponent<TMP_InputField>();
            input.textComponent = text;
            input.placeholder = placeholder;
            input.textViewport = root;
            input.characterLimit = 140;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.onSubmit.AddListener(_ => SubmitComposer());
            return input;
        }

        private void OpenComposer()
        {
            if (composerClosed != null) composerClosed.SetActive(false);
            if (composerOpen != null) composerOpen.SetActive(true);
            composerInput?.ActivateInputField();
        }

        private void SubmitComposer()
        {
            if (speechInFlight || composerInput == null)
                return;
            string message = composerInput.text.Trim();
            if (message.Length == 0)
            {
                CloseComposer();
                return;
            }
            ProfileService service = ProfileService.I;
            string token = service != null ? service.CurrentSessionToken : string.Empty;
            if (string.IsNullOrWhiteSpace(token))
                return;
            composerInput.text = string.Empty;
            CloseComposer();
            StartCoroutine(SendSpeech(token, message));
        }

        private void CloseComposer()
        {
            composerInput?.DeactivateInputField();
            if (composerOpen != null) composerOpen.SetActive(false);
            if (composerClosed != null) composerClosed.SetActive(true);
        }

        private IEnumerator SendSpeech(string token, string message)
        {
            speechInFlight = true;
            SpeechPayload payload = new SpeechPayload { token = token, text = message };
            using UnityWebRequest request = CreateJsonRequest(SpeechPath, JsonUtility.ToJson(payload));
            yield return request.SendWebRequest();
            if (!BackendEndpoints.RequestFailed(request))
            {
                SpeechResponse response = JsonUtility.FromJson<SpeechResponse>(request.downloadHandler.text);
                if (response != null && response.success)
                {
                    DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                    string localId = ResolveLocalPlayerId();
                    lastSpeechIds[localId] = response.id;
                    ShowSpeechBubble(localId, ResolveLocalNickname(), response.text, ParseUtcSeconds(response.expiresAt));
                    nextHeartbeatAt = 0f;
                }
            }
            speechInFlight = false;
        }

        private IEnumerator SendStealthSkillAction(string path, Action<bool, string> completed)
        {
            stealthActionInFlight = true;
            RefreshStealthHud();
            StealthSkillActionPayload payload = new StealthSkillActionPayload
            {
                token = ProfileService.I != null ? ProfileService.I.CurrentSessionToken : string.Empty,
                connectionId = connectionId,
                transactionId = "stealth-" + Guid.NewGuid().ToString("N")
            };
            using UnityWebRequest request = CreateJsonRequest(path, JsonUtility.ToJson(payload));
            yield return request.SendWebRequest();
            StealthSkillActionResponse response = null;
            if (!string.IsNullOrWhiteSpace(request.downloadHandler?.text))
            {
                try { response = JsonUtility.FromJson<StealthSkillActionResponse>(request.downloadHandler.text); }
                catch (ArgumentException) { }
            }
            bool success = !BackendEndpoints.RequestFailed(request) && response != null && response.success;
            string messageText;
            if (success)
            {
                DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                DLWStealthSkillService.ApplyServer(response.skill);
                if (response.wallet != null)
                    DLWImperialCurrencyService.ApplyServer(response.wallet);
                localCapsule?.ApplyStealthVisual(DLWStealthSkillService.IsActive);
                nextHeartbeatAt = 0f;
                messageText = path == StealthSkillPurchasePath
                    ? (response.alreadyOwned ? "НАВЫК УЖЕ ИЗУЧЕН" : "НАВЫК ИЗУЧЕН")
                    : "ПОКРОВ АКТИВЕН";
            }
            else
            {
                messageText = LocalizeStealthError(response != null ? response.error : string.Empty);
            }
            stealthActionInFlight = false;
            RefreshStealthHud();
            completed?.Invoke(success, messageText);
        }

        private static string LocalizeStealthError(string error)
        {
            return error switch
            {
                "not-enough-solars" => "НУЖНО 10 SOL",
                "spy-guild-presence-required" => "ПОДЛЕТИТЕ БЛИЖЕ",
                "stealth-skill-not-learned" => "НАВЫК НЕ ИЗУЧЕН",
                "stealth-already-active" => "ПОКРОВ УЖЕ АКТИВЕН",
                "stealth-cooling-down" => "ПОКРОВ ПЕРЕЗАРЯЖАЕТСЯ",
                "active-world-presence-required" => "НЕТ СВЯЗИ С МИРОМ",
                _ => "ОШИБКА СВЯЗИ"
            };
        }

        private UnityWebRequest CreateJsonRequest(string path, string json)
        {
            UnityWebRequest request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path), "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request);
            request.timeout = 8;
            return request;
        }

        private void RemoveRemotePlayer(string playerId)
        {
            if (!remotePlayers.TryGetValue(playerId, out RemoteAvatar avatar))
                return;
            if (avatar?.Root != null)
                Destroy(avatar.Root.gameObject);
            remotePlayers.Remove(playerId);
            if (speechBubbles.TryGetValue(playerId, out SpeechBubble bubble) && bubble?.Root != null)
                bubble.Root.gameObject.SetActive(false);
        }

        internal static bool TryCaptureFishNetMotion(out string publicPlayerId, out string nickname,
            out string dynastyName, out string activeSceneName, out string activeLocationId,
            out string shipDefinitionId, out Vector2 position, out Vector2 motionVelocity,
            out float facing)
        {
            publicPlayerId = string.Empty;
            nickname = string.Empty;
            dynastyName = string.Empty;
            activeSceneName = string.Empty;
            activeLocationId = string.Empty;
            shipDefinitionId = string.Empty;
            position = Vector2.zero;
            motionVelocity = Vector2.zero;
            facing = 0f;
            if (!HasBoundRealtimeLocation)
                return false;

            PlayerProfile profile = ProfileService.I != null ? ProfileService.I.Current : null;
            GameCharacterProfileData character = GameCharacterProfileStore.Current;
            publicPlayerId = profile != null ? profile.PublicPlayerId ?? string.Empty : string.Empty;
            nickname = DLWOnlineCharacterRosterService.TryGetActive(out DLWOnlineCharacterRecord onlineCharacter) &&
                       !string.IsNullOrWhiteSpace(onlineCharacter.nickname)
                ? onlineCharacter.nickname
                : character != null && !string.IsNullOrWhiteSpace(character.Nickname)
                ? character.Nickname
                : profile != null ? profile.DisplayName ?? string.Empty : string.Empty;
            dynastyName = character != null && !string.IsNullOrWhiteSpace(character.DynastyName) &&
                          !string.Equals(character.DynastyName, "НЕ СОСТОИТ", StringComparison.OrdinalIgnoreCase)
                ? character.DynastyName
                : profile != null ? profile.DynastyName ?? string.Empty : string.Empty;
            activeSceneName = I.sceneName;
            activeLocationId = I.locationId;
            DLWPlayerShipDefinition definition = DLWPlayerShipHangarService.ActiveShipDefinition;
            shipDefinitionId = definition != null ? definition.Id : string.Empty;
            position = I.localCapsule.CurrentPosition;
            motionVelocity = I.localCapsule.CurrentVelocity;
            facing = I.localCapsule.CurrentFacing;
            return true;
        }

        internal static void NotifyLocalCharacterSelectionChanged()
        {
            if (I != null)
                I.nextHeartbeatAt = 0f;
        }

        internal static bool IsCurrentFishNetLocation(string candidateScene, string candidateLocation)
        {
            return HasBoundRealtimeLocation &&
                string.Equals(I.sceneName, candidateScene, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(I.locationId, candidateLocation, StringComparison.Ordinal);
        }

        internal static bool IsLocalFishNetPlayer(string playerId)
        {
            return I != null && I.IsLocalPlayerId(playerId);
        }

        internal static void ApplyFishNetRemotePlayer(string playerId, string nickname,
            string dynastyName, string shipDefinitionId, Vector2 position, Vector2 velocity,
            float facing, uint sequence)
        {
            if (!HasBoundRealtimeLocation || string.IsNullOrWhiteSpace(playerId) ||
                I.IsLocalPlayerId(playerId))
                return;
            I.ApplyFishNetRemotePlayerSample(playerId, nickname, dynastyName, shipDefinitionId,
                position, velocity, facing, sequence);
        }

        internal static void RemoveFishNetRemotePlayer(string playerId)
        {
            if (I == null || string.IsNullOrWhiteSpace(playerId) ||
                !I.remotePlayers.TryGetValue(playerId, out RemoteAvatar avatar) ||
                !avatar.FishNetDriven)
                return;
            I.RemoveRemotePlayer(playerId);
        }

        private void ClearSceneVisuals()
        {
            DLWPlayerOutpostRegistry.Clear();
            DLWOnlineMerchantWarehouseRuntime.BeginSnapshot();
            DLWOnlineMerchantWarehouseRuntime.EndSnapshot();
            foreach (RemoteAvatar avatar in remotePlayers.Values)
                if (avatar?.Root != null) Destroy(avatar.Root.gameObject);
            foreach (SpeechBubble bubble in speechBubbles.Values)
                if (bubble?.Root != null) Destroy(bubble.Root.gameObject);
            foreach (SocialSpeechCloud cloud in socialSpeechClouds.Values)
                if (cloud?.Root != null) Destroy(cloud.Root.gameObject);
            socialSpeechClouds.Clear();
            if (socialProgressRing != null) Destroy(socialProgressRing.gameObject);
            socialProgressRing = null; ringActivity = null; ringGeneration++;
            ringRequestPending = false; ringNextPoll = 0f;
            remotePlayers.Clear();
            cloakedPlayerIds.Clear();
            playerOutposts.Clear();
            snapshotOutpostIds.Clear();
            speechBubbles.Clear();
            lastSpeechIds.Clear();
            if (composerCanvas != null)
                Destroy(composerCanvas.gameObject);
            if (remoteLayer != null)
                Destroy(remoteLayer.gameObject);
            localCapsule = null;
            localCapsuleRect = null;
            worldRoot = null;
            remoteLayer = null;
            composerCanvas = null;
            composerClosed = null;
            composerOpen = null;
            composerInput = null;
            stealthHudRoot = null;
            stealthHudButton = null;
            stealthHudLabel = null;
            contractObserverMode = false;
        }

        private static string ResolveLocationId(string activeScene)
        {
            string preferred = PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey, string.Empty);
            return DynastyOrbitCatalog.TryResolveOnlineNode(activeScene, preferred,
                out DynastyOrbitNodeDefinition node) ? node.LocationId : string.Empty;
        }

        private string ResolveLocalPlayerId()
        {
            PlayerProfile profile = ProfileService.I != null ? ProfileService.I.Current : null;
            string id = profile != null ? profile.PublicPlayerId : string.Empty;
            return string.IsNullOrWhiteSpace(id) ? "local-player" : id;
        }

        private bool IsLocalPlayerId(string playerId)
        {
            return playerId == ResolveLocalPlayerId() || playerId == "local-player";
        }

        private static string ResolveLocalNickname()
        {
            if (DLWOnlineCharacterRosterService.TryGetActive(out DLWOnlineCharacterRecord onlineCharacter) &&
                !string.IsNullOrWhiteSpace(onlineCharacter.nickname))
                return onlineCharacter.nickname;
            GameCharacterProfileData character = GameCharacterProfileStore.Current;
            if (character != null && !string.IsNullOrWhiteSpace(character.Nickname))
                return character.Nickname;
            PlayerProfile profile = ProfileService.I != null ? ProfileService.I.Current : null;
            return profile != null && !string.IsNullOrWhiteSpace(profile.DisplayName) ? profile.DisplayName : "Вы";
        }

        private static string BuildPlayerLabel(string nickname, string dynastyName)
        {
            return GameLocalization.Text("dlw.player.stranger");
        }

        private static string BuildWorldPlayerLabel(WorldPlayer player)
        {
            if (player == null) return "NPC";
            if (!player.isSelf && !player.isOwnedBySelf)
            {
                var contact=DLWPlayerAcquaintancesRuntime.Find(string.IsNullOrEmpty(player.ownerPublicPlayerId) ? player.publicPlayerId : player.ownerPublicPlayerId, player.activeCharacterId);
                return DLWPlayerAcquaintancesRuntime.StatusName(contact != null ? DLWPlayerAcquaintancesRuntime.DisplayName(contact) : DLWPlayerAcquaintancesRuntime.Stranger(player.gender), player.controlState);
            }
            if (!string.IsNullOrWhiteSpace(player.contactLabel))
            {
                if (!player.contactClassificationKnown)
                    return player.contactLabel.Replace("<", "‹").Replace(">", "›");
                string affiliation = string.IsNullOrWhiteSpace(player.contactAffiliation)
                    ? string.Empty : "\n" + player.contactAffiliation;
                return (player.contactLabel + affiliation).Replace("<", "‹").Replace(">", "›");
            }
            if (!player.isCharacterNpc) return BuildPlayerLabel(player.nickname, player.dynastyName);
            string name = string.IsNullOrWhiteSpace(player.nickname) ? "NPC" : player.nickname;
            string ownership = player.isOwnedBySelf ? "ВАШ NPC" : "NPC";
            string role = string.IsNullOrWhiteSpace(player.characterRole) ? string.Empty :
                " · " + player.characterRole;
            return (name + "\n" + ownership + role).Replace("<", "‹").Replace(">", "›");
        }

        private static double ParseUtcSeconds(string value)
        {
            return DateTimeOffset.TryParse(value, out DateTimeOffset parsed)
                ? parsed.ToUnixTimeMilliseconds() / 1000d
                : 0d;
        }

        private static string SanitizeObjectName(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "Unknown";
            return value.Replace('/', '_').Replace('\\', '_').Replace(':', '_').Replace(' ', '_');
        }

        private static RectTransform CreateRect(Transform parent, string name, Vector2 size)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            return rect;
        }

        private static RectTransform CreateScreenRect(Transform parent, string name, Vector2 size, Vector2 anchor, Vector2 position)
        {
            RectTransform rect = CreateRect(parent, name, size);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            return rect;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size,
            TextAlignmentOptions alignment, Color color)
        {
            TextMeshProUGUI text = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
            MainLobbyButtonStyle.ApplyFont(text);
            text.rectTransform.SetParent(parent, false);
            text.text = value;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            DLWPhoneHudStyle.LegacyText(text); return text;
        }

        private static Button CreateButton(RectTransform parent, string name, string label, Color color)
        {
            RectTransform rect = CreateRect(parent, name, parent.rect.size);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            TMP_Text text = CreateText(rect, "Label", label, 20f, TextAlignmentOptions.Center, Color.white);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
            DLWPhoneHudStyle.LegacyButton(button); return button;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWContractPatrolCombatTarget : MonoBehaviour, IDLWCombatTarget
    {
        private int combatEntityId;
        private float currentHealth;
        private float maximumHealth = 1f;

        public int CombatEntityId => combatEntityId;
        public float CurrentHealth => currentHealth;
        public float MaximumHealth => maximumHealth;
        public bool IsDestroyed => currentHealth <= 0f;

        internal void ApplySnapshot(int id, float health, float maximum)
        {
            combatEntityId = Mathf.Max(0, id);
            maximumHealth = Mathf.Max(1f, maximum);
            currentHealth = Mathf.Clamp(health, 0f, maximumHealth);
            DLWCombatTargetRegistry.Register(this);
        }

        public bool ApplyDamage(float amount)
        {
            if (IsDestroyed || amount <= 0f) return false;
            currentHealth = Mathf.Max(0f, currentHealth - amount);
            return true;
        }

        public void Repair(float amount)
        {
            if (amount > 0f)
                currentHealth = Mathf.Min(maximumHealth, currentHealth + amount);
        }
    }
}
