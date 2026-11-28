using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal enum DLWResourceShipmentRouteStage
    {
        None = 0,
        OutboundRightGuard = 1,
        OutboundCraftsmen = 2,
        DeliveringImperialStorage = 3,
        LeavingImperialStorage = 4,
        ReturnCraftsmen = 5,
        ReturnRightGuard = 6,
        ReturnResourceFields = 7
    }

    [Serializable]
    internal sealed class DLWResourceBeltProductionState
    {
        public int version = 1;
        public long revision;
        public int rawStone;
        public int rawMetalOre;
        public int rawMineralRegolith;
        public int constructionStone;
        public int metalConcentrate;
        public int mineralConcentrate;
        public string processingResourceId;
        public long processingEndsUnix;
        public int nextRecipeIndex;
        public string pendingShipmentId;
        public int pendingCarrierShipId;
        public int pendingConstructionStone;
        public int pendingMetalConcentrate;
        public int pendingMineralConcentrate;
        public int nextShipmentSequence;
        public int shipmentRouteStage;
        public long shipmentRouteStartedUnix;
        public long shipmentRouteEndsUnix;

        internal void EnsureValid()
        {
            version = Mathf.Max(1, version);
            revision = Math.Max(0L, revision);
            rawStone = Mathf.Clamp(rawStone, 0, DLWResourceBeltProductionService.InputCapacityPerResource);
            rawMetalOre = Mathf.Clamp(rawMetalOre, 0, DLWResourceBeltProductionService.InputCapacityPerResource);
            rawMineralRegolith = Mathf.Clamp(rawMineralRegolith, 0, DLWResourceBeltProductionService.InputCapacityPerResource);
            constructionStone = Mathf.Clamp(constructionStone, 0, DLWResourceBeltProductionService.OutputCapacityPerResource);
            metalConcentrate = Mathf.Clamp(metalConcentrate, 0, DLWResourceBeltProductionService.OutputCapacityPerResource);
            mineralConcentrate = Mathf.Clamp(mineralConcentrate, 0, DLWResourceBeltProductionService.OutputCapacityPerResource);
            processingResourceId = NormalizeRawResource(processingResourceId);
            processingEndsUnix = string.IsNullOrEmpty(processingResourceId) ? 0L : Math.Max(0L, processingEndsUnix);
            nextRecipeIndex = Mathf.Abs(nextRecipeIndex) % 3;
            pendingShipmentId = string.IsNullOrWhiteSpace(pendingShipmentId) ? string.Empty : pendingShipmentId.Trim();
            if (!string.IsNullOrEmpty(pendingShipmentId) && pendingCarrierShipId <= 0)
                pendingCarrierShipId = 1603;
            pendingConstructionStone = Mathf.Max(0, pendingConstructionStone);
            pendingMetalConcentrate = Mathf.Max(0, pendingMetalConcentrate);
            pendingMineralConcentrate = Mathf.Max(0, pendingMineralConcentrate);
            nextShipmentSequence = Mathf.Max(0, nextShipmentSequence);
            shipmentRouteStage = Mathf.Clamp(shipmentRouteStage,
                (int)DLWResourceShipmentRouteStage.None,
                (int)DLWResourceShipmentRouteStage.ReturnResourceFields);
            shipmentRouteStartedUnix = Math.Max(0L, shipmentRouteStartedUnix);
            shipmentRouteEndsUnix = Math.Max(shipmentRouteStartedUnix, shipmentRouteEndsUnix);
            if (string.IsNullOrEmpty(pendingShipmentId))
            {
                pendingConstructionStone = 0;
                pendingMetalConcentrate = 0;
                pendingMineralConcentrate = 0;
                pendingCarrierShipId = 0;
                shipmentRouteStage = (int)DLWResourceShipmentRouteStage.None;
                shipmentRouteStartedUnix = 0L;
                shipmentRouteEndsUnix = 0L;
            }
        }

        private static string NormalizeRawResource(string resourceId)
        {
            string value = string.IsNullOrWhiteSpace(resourceId) ? string.Empty : resourceId.Trim().ToLowerInvariant();
            return value == DLWSalvageInventoryState.StoneResourceId ||
                value == DLWSalvageInventoryState.MetalOreResourceId ||
                value == DLWSalvageInventoryState.MineralRegolithResourceId ? value : string.Empty;
        }
    }

    internal static class DLWOnlineResourceProductionRuntime
    {
        private static DLWResourceBeltProductionService boundService;

        internal static void Bind(DLWResourceBeltProductionService service)
        {
            if (service != null) boundService = service;
        }

        internal static void Apply(int rawStone, int rawMetalOre, int rawMineralRegolith,
            int constructionStone, int metalConcentrate, int mineralConcentrate,
            string processingResourceId, long processingEndsUnix, int nextRecipeIndex, long revision)
        {
            if (boundService == null) return;
            DLWResourceBeltProductionState snapshot = new DLWResourceBeltProductionState
            {
                rawStone = rawStone,
                rawMetalOre = rawMetalOre,
                rawMineralRegolith = rawMineralRegolith,
                constructionStone = constructionStone,
                metalConcentrate = metalConcentrate,
                mineralConcentrate = mineralConcentrate,
                processingResourceId = processingResourceId,
                processingEndsUnix = processingEndsUnix,
                nextRecipeIndex = nextRecipeIndex,
                revision = revision
            };
            boundService.ApplyServerSnapshot(snapshot);
        }
    }

    internal interface IDLWResourceBeltProductionPersistence
    {
        DLWResourceBeltProductionState Load();
        void Save(DLWResourceBeltProductionState state);
    }

    internal sealed class DLWLocalResourceBeltProductionPersistence : IDLWResourceBeltProductionPersistence
    {
        private const string StorageKey = "DynastyLegacy.ResourceBelt.Production.v1";

        public DLWResourceBeltProductionState Load()
        {
            string json = PlayerPrefs.GetString(ClientProfileScope.AppendToKey(StorageKey), string.Empty);
            DLWResourceBeltProductionState state = string.IsNullOrWhiteSpace(json)
                ? null
                : JsonUtility.FromJson<DLWResourceBeltProductionState>(json);
            state ??= new DLWResourceBeltProductionState();
            state.EnsureValid();
            return state;
        }

        public void Save(DLWResourceBeltProductionState state)
        {
            if (state == null)
                return;
            state.EnsureValid();
            PlayerPrefs.SetString(ClientProfileScope.AppendToKey(StorageKey), JsonUtility.ToJson(state));
            PlayerPrefs.Save();
        }
    }

    internal sealed class DLWResourceBeltProductionService
    {
        internal const int InputCapacityPerResource = 250;
        internal const int OutputCapacityPerResource = 400;
        internal const int BatchInputAmount = 50;
        internal const int BatchOutputAmount = 40;
        internal const int ProcessingSeconds = 12;
        internal const int ShipmentThreshold = 100;
        internal const int ShipmentCapacity = 200;
        internal const int RightGuardTransitSeconds = 42;
        internal const int CraftsmenTransitSeconds = 34;
        internal const int StorageApproachSeconds = 18;

        private static readonly string[] RawResources =
        {
            DLWSalvageInventoryState.StoneResourceId,
            DLWSalvageInventoryState.MetalOreResourceId,
            DLWSalvageInventoryState.MineralRegolithResourceId
        };

        private readonly IDLWResourceBeltProductionPersistence persistence;
        internal event Action Changed;
        internal DLWResourceBeltProductionState State { get; }
        internal bool IsProcessing => !string.IsNullOrEmpty(State.processingResourceId);
        internal bool HasPendingShipment => !string.IsNullOrEmpty(State.pendingShipmentId);
        internal int OutputTotal => State.constructionStone + State.metalConcentrate + State.mineralConcentrate;
        internal int OutputTotalCapacity => OutputCapacityPerResource * RawResources.Length;
        internal int PendingShipmentTotal => State.pendingConstructionStone + State.pendingMetalConcentrate + State.pendingMineralConcentrate;
        internal DLWResourceShipmentRouteStage ShipmentRouteStage =>
            (DLWResourceShipmentRouteStage)State.shipmentRouteStage;
        internal bool IsShipmentCrossingLocations => ShipmentRouteStage != DLWResourceShipmentRouteStage.None;
        internal bool IsShipmentReturningToResourceFields =>
            ShipmentRouteStage == DLWResourceShipmentRouteStage.ReturnResourceFields;

        internal DLWResourceBeltProductionService(IDLWResourceBeltProductionPersistence storage)
        {
            persistence = storage;
            State = persistence.Load();
            DLWOnlineResourceProductionRuntime.Bind(this);
            Tick();
        }

        internal int GetInput(string resourceId)
        {
            switch (Normalize(resourceId))
            {
                case DLWSalvageInventoryState.StoneResourceId: return State.rawStone;
                case DLWSalvageInventoryState.MetalOreResourceId: return State.rawMetalOre;
                case DLWSalvageInventoryState.MineralRegolithResourceId: return State.rawMineralRegolith;
                default: return 0;
            }
        }

        internal int GetOutput(string resourceId)
        {
            switch (Normalize(resourceId))
            {
                case DLWSalvageInventoryState.ConstructionStoneResourceId: return State.constructionStone;
                case DLWSalvageInventoryState.MetalConcentrateResourceId: return State.metalConcentrate;
                case DLWSalvageInventoryState.MineralConcentrateResourceId: return State.mineralConcentrate;
                default: return 0;
            }
        }

        internal bool HasProcessableBatch
        {
            get
            {
                for (int i = 0; i < RawResources.Length; i++)
                    if (GetInput(RawResources[i]) >= BatchInputAmount && CanStoreBatchForRaw(RawResources[i]))
                        return true;
                return false;
            }
        }

        internal bool HasInputBlockedByFullOutputWarehouse
        {
            get
            {
                for (int i = 0; i < RawResources.Length; i++)
                    if (GetInput(RawResources[i]) >= BatchInputAmount && !CanStoreBatchForRaw(RawResources[i]))
                        return true;
                return false;
            }
        }

        internal int GetAcceptableRawAmount(string resourceId, int requestedAmount)
        {
            if (!IsRawResource(resourceId) || requestedAmount <= 0)
                return 0;
            return Mathf.Min(requestedAmount, InputCapacityPerResource - GetInput(resourceId));
        }

        internal int DeliverRaw(string resourceId, int requestedAmount)
        {
            string normalized = Normalize(resourceId);
            int accepted = GetAcceptableRawAmount(normalized, requestedAmount);
            if (accepted <= 0)
                return 0;
            if (DLWOnlineWorldRuntime.CanUseServerWorld)
                return accepted;
            AddInput(normalized, accepted);
            Commit();
            Tick();
            return accepted;
        }

        internal void Tick()
        {
            if (DLWOnlineWorldRuntime.CanUseServerWorld)
                return;
            // Retire local conversion without losing a batch reserved by an older save.
            // If the raw store is full, keep the reservation until room is available.
            string raw = State.processingResourceId;
            if (!string.IsNullOrEmpty(raw) && GetInput(raw) <= InputCapacityPerResource - BatchInputAmount)
            {
                AddInput(raw, BatchInputAmount);
                State.processingResourceId = string.Empty;
                State.processingEndsUnix = 0L;
                Commit();
            }
            // Existing finished cargo remains valid; new raw deliveries are server-authoritative.
            AdvanceShipmentRoute(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        }

        internal float ShipmentRouteProgress01
        {
            get
            {
                if (!IsShipmentCrossingLocations ||
                    ShipmentRouteStage == DLWResourceShipmentRouteStage.ReturnResourceFields)
                    return 0f;
                long duration = Math.Max(1L, State.shipmentRouteEndsUnix - State.shipmentRouteStartedUnix);
                long elapsed = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - State.shipmentRouteStartedUnix;
                return Mathf.Clamp01(elapsed / (float)duration);
            }
        }

        internal float ProcessingProgress01
        {
            get
            {
                if (!IsProcessing)
                    return 0f;
                long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                return Mathf.Clamp01(1f - (State.processingEndsUnix - now) / (float)ProcessingSeconds);
            }
        }

        internal bool TryCreateShipment(int carrierShipId)
        {
            if (DLWOnlineWorldRuntime.CanUseServerWorld)
                return false;
            if (HasPendingShipment)
                return State.pendingCarrierShipId == carrierShipId;
            if (carrierShipId <= 0)
                return false;
            int shippable = (State.constructionStone / DLWSalvageInventoryState.StackCapacity) * DLWSalvageInventoryState.StackCapacity +
                (State.metalConcentrate / DLWSalvageInventoryState.StackCapacity) * DLWSalvageInventoryState.StackCapacity +
                (State.mineralConcentrate / DLWSalvageInventoryState.StackCapacity) * DLWSalvageInventoryState.StackCapacity;
            if (shippable < ShipmentThreshold)
                return false;

            int remaining = ShipmentCapacity;
            int[] amounts = { State.constructionStone, State.metalConcentrate, State.mineralConcentrate };
            int[] shipment = new int[3];
            bool added;
            do
            {
                added = false;
                for (int i = 0; i < amounts.Length && remaining >= DLWSalvageInventoryState.StackCapacity; i++)
                {
                    if (amounts[i] < DLWSalvageInventoryState.StackCapacity)
                        continue;
                    amounts[i] -= DLWSalvageInventoryState.StackCapacity;
                    shipment[i] += DLWSalvageInventoryState.StackCapacity;
                    remaining -= DLWSalvageInventoryState.StackCapacity;
                    added = true;
                }
            } while (added && remaining >= DLWSalvageInventoryState.StackCapacity);

            State.constructionStone -= shipment[0];
            State.metalConcentrate -= shipment[1];
            State.mineralConcentrate -= shipment[2];
            State.pendingConstructionStone = shipment[0];
            State.pendingMetalConcentrate = shipment[1];
            State.pendingMineralConcentrate = shipment[2];
            State.nextShipmentSequence++;
            State.pendingShipmentId = "resource-belt-" + State.nextShipmentSequence + "-" + DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            State.pendingCarrierShipId = carrierShipId;
            State.shipmentRouteStage = (int)DLWResourceShipmentRouteStage.None;
            State.shipmentRouteStartedUnix = 0L;
            State.shipmentRouteEndsUnix = 0L;
            Commit();
            return true;
        }

        internal bool BeginCrossSceneShipmentRoute(int carrierShipId)
        {
            if (!HasPendingShipment || State.pendingCarrierShipId != carrierShipId ||
                ShipmentRouteStage != DLWResourceShipmentRouteStage.None)
                return false;
            SetShipmentRouteStage(DLWResourceShipmentRouteStage.OutboundRightGuard,
                DateTimeOffset.UtcNow.ToUnixTimeSeconds(), RightGuardTransitSeconds);
            return true;
        }

        internal void CompleteShipmentReturn(int carrierShipId)
        {
            if (State.pendingCarrierShipId != carrierShipId ||
                ShipmentRouteStage != DLWResourceShipmentRouteStage.ReturnResourceFields)
                return;
            State.pendingShipmentId = string.Empty;
            State.pendingCarrierShipId = 0;
            State.pendingConstructionStone = 0;
            State.pendingMetalConcentrate = 0;
            State.pendingMineralConcentrate = 0;
            State.shipmentRouteStage = (int)DLWResourceShipmentRouteStage.None;
            State.shipmentRouteStartedUnix = 0L;
            State.shipmentRouteEndsUnix = 0L;
            Commit();
        }

        internal bool DeliverPendingShipmentToImperialStorage()
        {
            if (!HasPendingShipment)
                return true;
            using (DLWImperialStorageService storage = new DLWImperialStorageService())
            {
                if (!DeliverShipmentItem(storage, DLWSalvageInventoryState.ConstructionStoneResourceId,
                        State.pendingConstructionStone, "stone"))
                    return false;
                if (!DeliverShipmentItem(storage, DLWSalvageInventoryState.MetalConcentrateResourceId,
                        State.pendingMetalConcentrate, "metal"))
                    return false;
                if (!DeliverShipmentItem(storage, DLWSalvageInventoryState.MineralConcentrateResourceId,
                        State.pendingMineralConcentrate, "mineral"))
                    return false;
            }
            State.pendingConstructionStone = 0;
            State.pendingMetalConcentrate = 0;
            State.pendingMineralConcentrate = 0;
            Commit();
            return true;
        }

        internal bool ApplyServerSnapshot(DLWResourceBeltProductionState snapshot)
        {
            if (snapshot == null || (!DLWOnlineWorldRuntime.CanUseServerWorld && snapshot.revision < State.revision))
                return false;
            snapshot.EnsureValid();
            string json = JsonUtility.ToJson(snapshot);
            JsonUtility.FromJsonOverwrite(json, State);
            State.EnsureValid();
            persistence.Save(State);
            Changed?.Invoke();
            return true;
        }

        private bool DeliverShipmentItem(DLWImperialStorageService storage, string resourceId, int amount, string suffix)
        {
            if (amount <= 0)
                return true;
            DLWStorageTransactionResult result = storage.ReceiveResourceBeltShipment(
                State.pendingShipmentId + "-" + suffix, resourceId, amount);
            return result.Code == DLWStorageResultCode.Success || result.Code == DLWStorageResultCode.DuplicateOperation;
        }

        private void AdvanceShipmentRoute(long now)
        {
            int safety = 0;
            while (IsShipmentCrossingLocations &&
                ShipmentRouteStage != DLWResourceShipmentRouteStage.ReturnResourceFields &&
                now >= State.shipmentRouteEndsUnix && safety++ < 8)
            {
                long nextStart = State.shipmentRouteEndsUnix > 0L ? State.shipmentRouteEndsUnix : now;
                switch (ShipmentRouteStage)
                {
                    case DLWResourceShipmentRouteStage.OutboundRightGuard:
                        SetShipmentRouteStage(DLWResourceShipmentRouteStage.OutboundCraftsmen,
                            nextStart, CraftsmenTransitSeconds);
                        break;
                    case DLWResourceShipmentRouteStage.OutboundCraftsmen:
                        SetShipmentRouteStage(DLWResourceShipmentRouteStage.DeliveringImperialStorage,
                            nextStart, StorageApproachSeconds);
                        break;
                    case DLWResourceShipmentRouteStage.DeliveringImperialStorage:
                        if (!DeliverPendingShipmentToImperialStorage())
                        {
                            SetShipmentRouteStage(DLWResourceShipmentRouteStage.DeliveringImperialStorage,
                                now, 5);
                            return;
                        }
                        SetShipmentRouteStage(DLWResourceShipmentRouteStage.LeavingImperialStorage,
                            nextStart, StorageApproachSeconds);
                        break;
                    case DLWResourceShipmentRouteStage.LeavingImperialStorage:
                        SetShipmentRouteStage(DLWResourceShipmentRouteStage.ReturnCraftsmen,
                            nextStart, CraftsmenTransitSeconds);
                        break;
                    case DLWResourceShipmentRouteStage.ReturnCraftsmen:
                        SetShipmentRouteStage(DLWResourceShipmentRouteStage.ReturnRightGuard,
                            nextStart, RightGuardTransitSeconds);
                        break;
                    case DLWResourceShipmentRouteStage.ReturnRightGuard:
                        SetShipmentRouteStage(DLWResourceShipmentRouteStage.ReturnResourceFields,
                            nextStart, 0);
                        break;
                    default:
                        return;
                }
            }
        }

        private void SetShipmentRouteStage(DLWResourceShipmentRouteStage stage, long startUnix, int durationSeconds)
        {
            State.shipmentRouteStage = (int)stage;
            State.shipmentRouteStartedUnix = Math.Max(0L, startUnix);
            State.shipmentRouteEndsUnix = State.shipmentRouteStartedUnix + Mathf.Max(0, durationSeconds);
            Commit();
        }

        private void AddInput(string resourceId, int amount)
        {
            switch (Normalize(resourceId))
            {
                case DLWSalvageInventoryState.StoneResourceId:
                    State.rawStone = Mathf.Clamp(State.rawStone + amount, 0, InputCapacityPerResource); break;
                case DLWSalvageInventoryState.MetalOreResourceId:
                    State.rawMetalOre = Mathf.Clamp(State.rawMetalOre + amount, 0, InputCapacityPerResource); break;
                case DLWSalvageInventoryState.MineralRegolithResourceId:
                    State.rawMineralRegolith = Mathf.Clamp(State.rawMineralRegolith + amount, 0, InputCapacityPerResource); break;
            }
        }

        private void AddOutput(string resourceId, int amount)
        {
            switch (resourceId)
            {
                case DLWSalvageInventoryState.ConstructionStoneResourceId:
                    State.constructionStone = Mathf.Clamp(State.constructionStone + amount, 0, OutputCapacityPerResource); break;
                case DLWSalvageInventoryState.MetalConcentrateResourceId:
                    State.metalConcentrate = Mathf.Clamp(State.metalConcentrate + amount, 0, OutputCapacityPerResource); break;
                case DLWSalvageInventoryState.MineralConcentrateResourceId:
                    State.mineralConcentrate = Mathf.Clamp(State.mineralConcentrate + amount, 0, OutputCapacityPerResource); break;
            }
        }

        private bool CanStoreBatchForRaw(string rawResourceId)
        {
            return GetOutput(OutputForRaw(rawResourceId)) + BatchOutputAmount <= OutputCapacityPerResource;
        }

        private void Commit()
        {
            State.revision++;
            persistence.Save(State);
            Changed?.Invoke();
        }

        private static string OutputForRaw(string rawResourceId)
        {
            switch (Normalize(rawResourceId))
            {
                case DLWSalvageInventoryState.StoneResourceId: return DLWSalvageInventoryState.ConstructionStoneResourceId;
                case DLWSalvageInventoryState.MetalOreResourceId: return DLWSalvageInventoryState.MetalConcentrateResourceId;
                default: return DLWSalvageInventoryState.MineralConcentrateResourceId;
            }
        }

        private static bool IsRawResource(string resourceId)
        {
            string value = Normalize(resourceId);
            return value == DLWSalvageInventoryState.StoneResourceId ||
                value == DLWSalvageInventoryState.MetalOreResourceId ||
                value == DLWSalvageInventoryState.MineralRegolithResourceId;
        }

        private static string Normalize(string resourceId) => string.IsNullOrWhiteSpace(resourceId)
            ? string.Empty
            : resourceId.Trim().ToLowerInvariant();
    }

    internal sealed class DLWResourceShipCargo
    {
        private readonly string[] resourceIds;
        private readonly int[] amounts;
        internal int SlotCount => resourceIds.Length;
        internal int MaximumWeight { get; }
        internal int CurrentWeight
        {
            get
            {
                int weight = 0;
                for (int i = 0; i < amounts.Length; i++)
                    weight += amounts[i] * DLWSalvageInventoryState.GetUnitWeight(resourceIds[i]);
                return weight;
            }
        }
        internal int OccupiedSlots
        {
            get
            {
                int count = 0;
                for (int i = 0; i < amounts.Length; i++)
                    if (amounts[i] > 0) count++;
                return count;
            }
        }
        internal int TotalAmount
        {
            get
            {
                int total = 0;
                for (int i = 0; i < amounts.Length; i++) total += amounts[i];
                return total;
            }
        }

        internal DLWResourceShipCargo(int slotCount, int maximumWeight)
        {
            resourceIds = new string[Mathf.Max(1, slotCount)];
            amounts = new int[resourceIds.Length];
            MaximumWeight = Mathf.Max(1, maximumWeight);
        }

        internal int Add(string resourceId, int requestedAmount)
        {
            if (string.IsNullOrWhiteSpace(resourceId) || requestedAmount <= 0)
                return 0;
            string normalized = resourceId.Trim().ToLowerInvariant();
            int allowedByWeight = Mathf.Max(0, MaximumWeight - CurrentWeight) /
                Mathf.Max(1, DLWSalvageInventoryState.GetUnitWeight(normalized));
            int remaining = Mathf.Min(requestedAmount, allowedByWeight);
            int accepted = 0;
            for (int i = 0; i < amounts.Length && remaining > 0; i++)
            {
                if (!string.Equals(resourceIds[i], normalized, StringComparison.Ordinal))
                    continue;
                int value = Mathf.Min(DLWSalvageInventoryState.StackCapacity - amounts[i], remaining);
                amounts[i] += value;
                remaining -= value;
                accepted += value;
            }
            for (int i = 0; i < amounts.Length && remaining > 0; i++)
            {
                if (amounts[i] > 0)
                    continue;
                int value = Mathf.Min(DLWSalvageInventoryState.StackCapacity, remaining);
                resourceIds[i] = normalized;
                amounts[i] = value;
                remaining -= value;
                accepted += value;
            }
            return accepted;
        }

        internal int GetAmount(string resourceId)
        {
            int total = 0;
            for (int i = 0; i < amounts.Length; i++)
                if (string.Equals(resourceIds[i], resourceId, StringComparison.Ordinal)) total += amounts[i];
            return total;
        }

        internal int Take(string resourceId, int requestedAmount)
        {
            if (string.IsNullOrWhiteSpace(resourceId) || requestedAmount <= 0)
                return 0;
            string normalized = resourceId.Trim().ToLowerInvariant();
            int remaining = requestedAmount;
            int taken = 0;
            for (int i = 0; i < amounts.Length && remaining > 0; i++)
            {
                if (!string.Equals(resourceIds[i], normalized, StringComparison.Ordinal))
                    continue;
                int value = Mathf.Min(amounts[i], remaining);
                amounts[i] -= value;
                remaining -= value;
                taken += value;
                if (amounts[i] <= 0)
                    resourceIds[i] = string.Empty;
            }
            return taken;
        }

        internal void Clear()
        {
            for (int i = 0; i < amounts.Length; i++)
            {
                amounts[i] = 0;
                resourceIds[i] = string.Empty;
            }
        }
    }

    internal enum DLWResourceShipJobState
    {
        Extracting,
        ToRefinery,
        Unloading,
        ReturningToSource,
        WaitingForShipment,
        LoadingShipment,
        ToImperialRing,
        DeliveringShipment,
        ReturningToRefinery,
        Destroyed
    }

    internal sealed class DLWResourceLogisticsShipModel
    {
        private const float DockRadius = 70f;
        private const float AvoidanceLookAhead = 340f;
        private const float SeparationRadius = 190f;
        private readonly Vector2 collisionHalfSize;
        private readonly float maximumSpeed;
        private readonly float acceleration;
        private readonly float braking;
        private readonly float turnSpeed;

        internal int ShipId { get; }
        internal bool IsHeavyCargo { get; }
        internal string AssignedResourceId { get; }
        internal Vector2 Position { get; private set; }
        internal Vector2 Velocity { get; private set; }
        internal float Heading { get; private set; }
        internal float Health { get; private set; }
        internal float MaximumHealth { get; }
        internal float Thrust01 { get; private set; }
        internal bool IsDestroyed => Health <= 0f;
        internal DLWResourceShipCargo Cargo { get; }
        internal DLWResourceShipJobState JobState { get; set; }
        internal float WorkSecondsRemaining { get; set; }

        internal DLWResourceLogisticsShipModel(int shipId, bool heavyCargo, string assignedResourceId, Vector2 startPosition)
        {
            ShipId = shipId;
            IsHeavyCargo = heavyCargo;
            AssignedResourceId = assignedResourceId ?? string.Empty;
            Position = startPosition;
            collisionHalfSize = heavyCargo ? new Vector2(46f, 66f) : new Vector2(34f, 52f);
            maximumSpeed = heavyCargo ? 235f : 315f;
            acceleration = heavyCargo ? 105f : 160f;
            braking = heavyCargo ? 160f : 220f;
            turnSpeed = heavyCargo ? 70f : 100f;
            MaximumHealth = heavyCargo ? 520f : 260f;
            Health = MaximumHealth;
            // Восемь полных тяжёлых слотов должны принимать даже самый тяжёлый груз
            // (8 x 25 единиц x 2 веса) без скрытой потери части отправки.
            Cargo = new DLWResourceShipCargo(heavyCargo ? 8 : 2, heavyCargo ? 400 : 120);
            JobState = heavyCargo ? DLWResourceShipJobState.WaitingForShipment : DLWResourceShipJobState.Extracting;
        }

        internal bool Tick(float deltaTime, bool hasTarget, Vector2 target,
            List<DLWOrbitalObstacle> obstacles, DLWResourceLogisticsShipModel[] neighbours)
        {
            if (deltaTime <= 0f)
                return false;
            if (IsDestroyed)
            {
                JobState = DLWResourceShipJobState.Destroyed;
                hasTarget = false;
            }
            bool arrived = false;
            Vector2 desiredVelocity = Vector2.zero;
            if (hasTarget && !IsDestroyed)
            {
                Vector2 toTarget = target - Position;
                float distance = toTarget.magnitude;
                if (distance <= DockRadius && Velocity.sqrMagnitude <= 900f)
                    arrived = true;
                else if (distance > 0.001f)
                {
                    Vector2 direction = toTarget / distance;
                    float arrivalSpeed = Mathf.Sqrt(2f * braking * Mathf.Max(0f, distance - DockRadius));
                    desiredVelocity = direction * Mathf.Min(maximumSpeed, arrivalSpeed);
                    desiredVelocity += CalculateObstacleAvoidance(direction, obstacles) * (IsHeavyCargo ? 520f : 440f);
                    desiredVelocity += CalculateSeparation(neighbours) * (IsHeavyCargo ? 210f : 245f);
                    desiredVelocity = Vector2.ClampMagnitude(desiredVelocity, maximumSpeed);
                }
            }
            Vector2 before = Velocity;
            float appliedAcceleration = desiredVelocity.sqrMagnitude < Velocity.sqrMagnitude ? braking : acceleration;
            Velocity = Vector2.MoveTowards(Velocity, desiredVelocity, appliedAcceleration * deltaTime);
            float gained = Mathf.Max(0f, Velocity.magnitude - before.magnitude);
            Thrust01 = desiredVelocity.sqrMagnitude > 100f && Velocity.sqrMagnitude > 196f
                ? Mathf.Clamp01(0.25f + gained / Mathf.Max(0.01f, acceleration * deltaTime))
                : 0f;

            Vector2 next = Position + Velocity * deltaTime;
            ResolveObstacleCollisions(ref next, obstacles);
            Vector2 bounds = DLWOrbitalSceneLayout.PlayerTravelHalfSize - collisionHalfSize - new Vector2(30f, 30f);
            next.x = Mathf.Clamp(next.x, -bounds.x, bounds.x);
            next.y = Mathf.Clamp(next.y, -bounds.y, bounds.y);
            Position = next;
            if (Velocity.sqrMagnitude > 100f)
            {
                float desiredHeading = Mathf.Atan2(Velocity.y, Velocity.x) * Mathf.Rad2Deg - 90f;
                Heading = Mathf.MoveTowardsAngle(Heading, desiredHeading, turnSpeed * deltaTime);
            }
            return arrived;
        }

        internal bool ApplyDamage(float amount)
        {
            Health = Mathf.Max(0f, Health - Mathf.Max(0f, amount));
            return IsDestroyed;
        }

        internal void Repair(float amount) => Health = Mathf.Min(MaximumHealth, Health + Mathf.Max(0f, amount));

        internal void SetAuthoritativePose(Vector2 position, Vector2 direction)
        {
            Position = position;
            Velocity = Vector2.zero;
            Thrust01 = 0f;
            if (direction.sqrMagnitude > 0.001f)
                Heading = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        }

        internal void ApplyServerState(Vector2 position, Vector2 direction, float health, string cargoResourceId,
            int cargoAmount, bool moving)
        {
            Position = position;
            Health = Mathf.Clamp(health, 0f, MaximumHealth);
            Cargo.Clear();
            if (cargoAmount > 0 && !string.IsNullOrWhiteSpace(cargoResourceId))
                Cargo.Add(cargoResourceId, cargoAmount);
            Vector2 normalizedDirection = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.zero;
            Velocity = moving ? normalizedDirection * maximumSpeed * 0.72f : Vector2.zero;
            Thrust01 = moving && !IsDestroyed ? 0.72f : 0f;
            if (normalizedDirection.sqrMagnitude > 0.001f)
                Heading = Mathf.Atan2(normalizedDirection.y, normalizedDirection.x) * Mathf.Rad2Deg - 90f;
            if (IsDestroyed)
                JobState = DLWResourceShipJobState.Destroyed;
        }

        private Vector2 CalculateObstacleAvoidance(Vector2 desiredDirection, List<DLWOrbitalObstacle> obstacles)
        {
            if (obstacles == null)
                return Vector2.zero;
            Vector2 probe = Velocity.sqrMagnitude > 100f ? Velocity : desiredDirection * maximumSpeed * 0.55f;
            Vector2 result = Vector2.zero;
            for (int i = 0; i < obstacles.Count; i++)
            {
                DLWOrbitalObstacle obstacle = obstacles[i];
                if (obstacle != null && obstacle.TryGetAvoidance(Position, probe, collisionHalfSize,
                        AvoidanceLookAhead, ShipId, out Vector2 avoidance))
                    result += avoidance;
            }
            return Vector2.ClampMagnitude(result, 1f);
        }

        private Vector2 CalculateSeparation(DLWResourceLogisticsShipModel[] neighbours)
        {
            Vector2 result = Vector2.zero;
            if (neighbours == null)
                return result;
            for (int i = 0; i < neighbours.Length; i++)
            {
                DLWResourceLogisticsShipModel other = neighbours[i];
                if (other == null || other == this || other.IsDestroyed)
                    continue;
                Vector2 delta = Position - other.Position;
                float distance = delta.magnitude;
                if (distance > 0.001f && distance < SeparationRadius)
                    result += delta / distance * (1f - distance / SeparationRadius);
            }
            return Vector2.ClampMagnitude(result, 1f);
        }

        private void ResolveObstacleCollisions(ref Vector2 position, List<DLWOrbitalObstacle> obstacles)
        {
            if (obstacles == null)
                return;
            Vector2 velocity = Velocity;
            for (int pass = 0; pass < 2; pass++)
            {
                bool resolved = false;
                for (int i = 0; i < obstacles.Count; i++)
                {
                    DLWOrbitalObstacle obstacle = obstacles[i];
                    if (obstacle != null && obstacle.ResolveCollision(ref position, collisionHalfSize, ref velocity))
                        resolved = true;
                }
                if (!resolved) break;
            }
            Velocity = velocity;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWResourceLogisticsShipEntity : MonoBehaviour, IDLWCombatTarget
    {
        private const int CombatIdOffset = 38000;
        private DLWResourceLogisticsShipModel model;
        private RectTransform root;
        private Image body;
        private TMP_Text status;
        private DLWPatrolEngineTrailGraphic trail;
        private DLWOrbitalObstacle obstacle;
        private float damageFlash;
        private bool hasDisplayedStatus;
        private bool displayedHeavyCargo;
        private int displayedHealth, displayedMaxHealth, displayedOccupiedSlots, displayedSlotCount;

        public int CombatEntityId => CombatIdOffset + (model != null ? model.ShipId : 0);
        public float CurrentHealth => model != null ? model.Health : 0f;
        public float MaximumHealth => model != null ? model.MaximumHealth : 0f;
        public bool IsDestroyed => model == null || model.IsDestroyed;
        internal DLWResourceShipCargo Cargo => model?.Cargo;

        internal void Configure(DLWResourceLogisticsShipModel shipModel, RectTransform shipRoot, Image shipBody,
            TMP_Text statusText, DLWPatrolEngineTrailGraphic engineTrail, DLWOrbitalObstacle collision)
        {
            hasDisplayedStatus = false;
            model = shipModel;
            root = shipRoot;
            body = shipBody;
            status = statusText;
            trail = engineTrail;
            obstacle = collision;
            string role = shipModel != null && shipModel.IsHeavyCargo
                ? "ИМПЕРСКИЙ ГРУЗОВИК №" + shipModel.ShipId
                : "ДОБЫВАЮЩИЙ КОРАБЛЬ №" + (shipModel != null ? shipModel.ShipId : 0);
            DLWWorldInteractionTarget.Attach(shipRoot, DLWInteractionTargetKind.Npc,
                "resource-ship-" + (shipModel != null ? shipModel.ShipId : 0), role,
                shipModel != null && shipModel.IsHeavyCargo ? "РЕСУРСНАЯ ЛОГИСТИКА" : "ДОБЫЧА РЕСУРСОВ",
                shipModel != null && shipModel.IsHeavyCargo ? new Vector2(300f, 340f) : new Vector2(250f, 290f));
            if (model != null)
                DLWCombatTargetRegistry.Register(this);
        }

        internal void RefreshVisual(float deltaTime)
        {
            if (model == null || root == null)
                return;
            root.anchoredPosition = model.Position;
            root.localRotation = Quaternion.Euler(0f, 0f, model.Heading);
            trail?.SetThrust(model.Thrust01);
            if (obstacle != null)
                obstacle.enabled = !model.IsDestroyed;
            damageFlash = Mathf.MoveTowards(damageFlash, 0f, deltaTime * 3f);
            if (body != null)
            {
                Color normal = model.IsDestroyed ? new Color(0.32f, 0.34f, 0.35f, 0.58f) : Color.white;
                body.color = Color.Lerp(normal, new Color(1f, 0.22f, 0.1f, 1f), damageFlash);
            }
            if (status != null)
            {
                int health = Mathf.CeilToInt(model.Health);
                int maxHealth = Mathf.CeilToInt(model.MaximumHealth);
                int occupied = model.Cargo.OccupiedSlots;
                int slots = model.Cargo.SlotCount;
                if (!hasDisplayedStatus || displayedHeavyCargo != model.IsHeavyCargo ||
                    displayedHealth != health || displayedMaxHealth != maxHealth ||
                    displayedOccupiedSlots != occupied || displayedSlotCount != slots)
                {
                    hasDisplayedStatus = true;
                    displayedHeavyCargo = model.IsHeavyCargo;
                    displayedHealth = health; displayedMaxHealth = maxHealth;
                    displayedOccupiedSlots = occupied; displayedSlotCount = slots;
                    string role = model.IsHeavyCargo ? "ИМПЕРСКИЙ ГРУЗОВИК" : "ДОБЫВАЮЩИЙ КОРАБЛЬ";
                    status.text = role + "  ·  HP " + health + "/" + maxHealth +
                        "  ·  ТРЮМ " + occupied + "/" + slots;
                }
                status.color = model.IsDestroyed ? new Color(1f, 0.35f, 0.24f, 1f) : new Color(0.74f, 0.9f, 0.95f, 0.92f);
            }
        }

        public bool ApplyDamage(float amount)
        {
            damageFlash = 1f;
            return model != null && model.ApplyDamage(amount);
        }

        public void Repair(float amount) => model?.Repair(amount);

        // Точка подключения будущего интерфейса разграбления: груз остаётся в трюме
        // уничтоженного судна и снимается по типу ресурса без доступа к визуальному слою.
        internal int LootCargo(string resourceId, int requestedAmount)
        {
            return model != null && model.IsDestroyed
                ? model.Cargo.Take(resourceId, requestedAmount)
                : 0;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWResourceBeltEcosystemController : MonoBehaviour
    {
        private const string MinerSpritePath = "DynastyLegacy/dlw_resource_mining_ship_v1";
        private const string CargoSpritePath = "DynastyLegacy/dlw_resource_cargo_ship_v1";
        private const float RefineryInteractionDistance = 1050f;
        private static readonly Vector2 LogisticsRingPosition = new Vector2(-5350f, 0f);
        private static readonly Color Amber = new Color(1f, 0.63f, 0.18f, 1f);
        private static readonly Color Cyan = new Color(0.2f, 0.88f, 1f, 1f);

        private readonly List<DLWOrbitalObstacle> obstacles = new List<DLWOrbitalObstacle>(32);
        private const int BaselineShipCount = 4;
        private const int MaximumShipCount = BaselineShipCount + DLWAurionFleetRegistry.MaximumMiningShips + DLWAurionFleetRegistry.MaximumCargoShips;
        private readonly DLWResourceLogisticsShipModel[] models = new DLWResourceLogisticsShipModel[MaximumShipCount];
        private readonly DLWResourceLogisticsShipEntity[] entities = new DLWResourceLogisticsShipEntity[MaximumShipCount];
        private RectTransform worldRoot;
        private RectTransform safeAreaRoot;
        private RectTransform[] stations;
        private DLWPlayerCapsuleController playerCapsule;
        private DLWResourceBeltProductionService production;
        private GameObject productionHud;
        private DLWIceStationWindow stationWindow;
        private GameObject productionPrompt;
        private bool productionHudOpen;
        private TMP_Text productionStatus;
        private Image processingProgress;
        private TMP_Text shipmentStatus;
        private TMP_Text[] resourceCounts;
        private RectTransform shipLayer;
        private Sprite minerSprite;
        private Sprite cargoSprite;
        private int shipCount;
        private long fleetRevision = -1L;
        private float nextFleetRefresh;
        private bool cargoDispatchPending;
        private float nextCargoDispatchAt;
        private bool built;

        internal void Configure(RectTransform root, RectTransform uiRoot, RectTransform[] productionStations)
        {
            worldRoot = root;
            safeAreaRoot = uiRoot;
            stations = productionStations;
            StartCoroutine(BuildAfterTransit());
        }

        private System.Collections.IEnumerator BuildAfterTransit()
        {
            yield return null;
            if (worldRoot == null || safeAreaRoot == null || stations == null || stations.Length < 4)
                yield break;
            production = new DLWResourceBeltProductionService(new DLWLocalResourceBeltProductionPersistence());
            playerCapsule = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            BuildProductionHud();
            BuildShips();
            production.Changed += RefreshHud;
            RefreshHud();
            built = true;
        }

        private void OnDestroy()
        {
            if (production != null)
                production.Changed -= RefreshHud;
        }

        private void Update()
        {
            if (!built)
                return;
            float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            production.Tick();
            if (Time.unscaledTime >= nextFleetRefresh)
            {
                nextFleetRefresh = Time.unscaledTime + 1f;
                EnsureOrderedFleet();
            }
            TickMiningShip(models[0], deltaTime, SourceDock(0, 0f), RefineryDock(-210f), 6.5f);
            TickMiningShip(models[1], deltaTime, SourceDock(3, 0f), RefineryDock(0f), 8f);
            TickMiningShip(models[2], deltaTime, SourceDock(2, 0f), RefineryDock(210f), 10f);
            bool serverReturnToFields = DLWOnlineWorldRuntime.CanUseServerWorld &&
                DLWOnlineResourceCargoRuntime.HasServerState &&
                string.Equals(DLWOnlineResourceCargoRuntime.RouteStage, "return_resource_fields", StringComparison.Ordinal);
            bool serverLoadingAtFields = DLWOnlineWorldRuntime.CanUseServerWorld &&
                DLWOnlineResourceCargoRuntime.HasServerState &&
                string.Equals(DLWOnlineResourceCargoRuntime.RouteStage, "loading_resource_fields", StringComparison.Ordinal);
            bool serverDepartingFields = DLWOnlineWorldRuntime.CanUseServerWorld &&
                DLWOnlineResourceCargoRuntime.HasServerState &&
                string.Equals(DLWOnlineResourceCargoRuntime.RouteStage, "outbound_resource_ring", StringComparison.Ordinal);
            bool serverCarrierAtFields = serverLoadingAtFields || serverDepartingFields;
            bool serverCarrierAway = DLWOnlineWorldRuntime.CanUseServerWorld &&
                DLWOnlineResourceCargoRuntime.HasServerState &&
                !string.Equals(DLWOnlineResourceCargoRuntime.RouteStage, "waiting_resource_fields", StringComparison.Ordinal) &&
                !serverReturnToFields && !serverCarrierAtFields;
            if (serverReturnToFields && models[3] != null)
            {
                Vector2 dock = RefineryDock(390f);
                float progress = DLWOnlineResourceCargoRuntime.Progress01;
                float smooth = progress * progress * (3f - 2f * progress);
                models[3].SetAuthoritativePose(Vector2.Lerp(LogisticsRingPosition, dock, smooth), dock - LogisticsRingPosition);
            }
            else if (serverCarrierAtFields && models[3] != null)
            {
                models[3].Cargo.Clear();
                models[3].Cargo.Add(DLWSalvageInventoryState.StoneResourceId, DLWOnlineResourceCargoRuntime.RawStone);
                models[3].Cargo.Add(DLWSalvageInventoryState.MetalOreResourceId, DLWOnlineResourceCargoRuntime.RawMetalOre);
                models[3].Cargo.Add(DLWSalvageInventoryState.MineralRegolithResourceId, DLWOnlineResourceCargoRuntime.RawMineralRegolith);
                models[3].Cargo.Add(DLWSalvageInventoryState.ConstructionStoneResourceId, DLWOnlineResourceCargoRuntime.ConstructionStone);
                models[3].Cargo.Add(DLWSalvageInventoryState.MetalConcentrateResourceId, DLWOnlineResourceCargoRuntime.MetalConcentrate);
                models[3].Cargo.Add(DLWSalvageInventoryState.MineralConcentrateResourceId, DLWOnlineResourceCargoRuntime.MineralConcentrate);
                Vector2 dock = RefineryDock(390f);
                float progress = serverLoadingAtFields ? 0f : DLWOnlineResourceCargoRuntime.Progress01;
                float smooth = progress * progress * (3f - 2f * progress);
                models[3].SetAuthoritativePose(Vector2.Lerp(dock, LogisticsRingPosition, smooth),
                    LogisticsRingPosition - dock);
            }
            else if (!serverCarrierAway)
                TickCargoShip(models[3], deltaTime, RefineryDock(390f));
            for (int i = BaselineShipCount; i < shipCount; i++)
            {
                DLWResourceLogisticsShipModel model = models[i];
                if (model == null) continue;
                if (model.IsHeavyCargo)
                {
                    if (!serverCarrierAway && !serverReturnToFields)
                        TickCargoShip(model, deltaTime, RefineryDock(390f + CargoOrdinal(i) * 170f));
                }
                else
                {
                    TickMiningShip(model, deltaTime, OrderedSourceDock(model, i),
                        RefineryDock(-210f + (i % 3) * 210f), ExtractionSeconds(model.AssignedResourceId));
                }
            }
            for (int i = 0; i < shipCount; i++)
            {
                if (entities[i] != null && models[i] != null && !models[i].IsHeavyCargo &&
                    DLWOnlineWorldRuntime.CanUseServerWorld)
                {
                    bool showOnlineMiner = ShouldShowOnlineMiner(models[i].ShipId);
                    entities[i].gameObject.SetActive(showOnlineMiner);
                }
                if (entities[i] != null && models[i] != null && models[i].IsHeavyCargo)
                {
                    bool isServerCarrier = !DLWOnlineResourceCargoRuntime.HasServerState ||
                        DLWOnlineResourceCargoRuntime.ShipId == models[i].ShipId;
                    bool carrierAway = (serverCarrierAway && isServerCarrier) || (production.IsShipmentCrossingLocations &&
                        !production.IsShipmentReturningToResourceFields &&
                        production.State.pendingCarrierShipId == models[i].ShipId);
                    entities[i].gameObject.SetActive(!carrierAway);
                }
                entities[i]?.RefreshVisual(deltaTime);
            }
            RefreshHud();
            RefreshProductionInteraction();
        }

        private void TickMiningShip(DLWResourceLogisticsShipModel model, float deltaTime,
            Vector2 sourceDock, Vector2 refineryDock, float extractionSeconds)
        {
            if (model != null && DLWOnlineWorldRuntime.CanUseServerWorld)
            {
                if (DLWOnlineFuelTransportRuntime.TryGet(model.ShipId,
                        out DLWOnlineFuelTransportSnapshot online) &&
                    online != null && online.IsAuthoritativeNpc)
                {
                    model.ApplyServerState(online.Position, online.Velocity, online.Health,
                        model.AssignedResourceId, online.CargoAmount,
                        online.Visible && online.Velocity.sqrMagnitude > 0.01f);
                }
                // A connected world must never resume the old local mining loop while
                // its authoritative entity is missing or not server-driven.
                // Update() hides the retained visual until a valid sector-16 sample returns.
                return;
            }
            if (model == null || model.IsDestroyed)
            {
                model?.Tick(deltaTime, false, Vector2.zero, obstacles, models);
                return;
            }
            switch (model.JobState)
            {
                case DLWResourceShipJobState.Extracting:
                    model.Tick(deltaTime, false, Vector2.zero, obstacles, models);
                    if (production.GetAcceptableRawAmount(model.AssignedResourceId, DLWSalvageInventoryState.StackCapacity) <= 0)
                        return;
                    model.WorkSecondsRemaining -= deltaTime;
                    if (model.WorkSecondsRemaining > 0f)
                        return;
                    model.Cargo.Add(model.AssignedResourceId, DLWSalvageInventoryState.StackCapacity);
                    model.JobState = DLWResourceShipJobState.ToRefinery;
                    break;
                case DLWResourceShipJobState.ToRefinery:
                    if (model.Tick(deltaTime, true, refineryDock, obstacles, models))
                    {
                        model.JobState = DLWResourceShipJobState.Unloading;
                        model.WorkSecondsRemaining = 2.4f;
                    }
                    break;
                case DLWResourceShipJobState.Unloading:
                    model.Tick(deltaTime, false, Vector2.zero, obstacles, models);
                    model.WorkSecondsRemaining -= deltaTime;
                    if (model.WorkSecondsRemaining > 0f)
                        return;
                    int cargoAmount = model.Cargo.GetAmount(model.AssignedResourceId);
                    int delivered = production.DeliverRaw(model.AssignedResourceId, cargoAmount);
                    if (delivered < cargoAmount)
                    {
                        model.WorkSecondsRemaining = 2f;
                        return;
                    }
                    model.Cargo.Clear();
                    model.JobState = DLWResourceShipJobState.ReturningToSource;
                    break;
                case DLWResourceShipJobState.ReturningToSource:
                    if (model.Tick(deltaTime, true, sourceDock, obstacles, models))
                    {
                        model.JobState = DLWResourceShipJobState.Extracting;
                        model.WorkSecondsRemaining = extractionSeconds;
                    }
                    break;
            }
        }

        private static bool ShouldShowOnlineMiner(int shipId)
        {
            return DLWOnlineFuelTransportRuntime.TryGet(shipId,
                out DLWOnlineFuelTransportSnapshot miner) && miner != null &&
                miner.IsAuthoritativeNpc && miner.Visible && miner.LocationId == "16";
        }

        private void TickCargoShip(DLWResourceLogisticsShipModel model, float deltaTime, Vector2 refineryDock)
        {
            if (model == null || model.IsDestroyed)
            {
                model?.Tick(deltaTime, false, Vector2.zero, obstacles, models);
                return;
            }
            switch (model.JobState)
            {
                case DLWResourceShipJobState.WaitingForShipment:
                    model.Tick(deltaTime, false, Vector2.zero, obstacles, models);
                    if (production.IsShipmentReturningToResourceFields &&
                        production.State.pendingCarrierShipId == model.ShipId)
                    {
                        model.Cargo.Clear();
                        model.JobState = DLWResourceShipJobState.ReturningToRefinery;
                        return;
                    }
                    if (production.IsShipmentCrossingLocations)
                        return;
                    if (!production.TryCreateShipment(model.ShipId))
                        return;
                    model.Cargo.Clear();
                    model.Cargo.Add(DLWSalvageInventoryState.ConstructionStoneResourceId, production.State.pendingConstructionStone);
                    model.Cargo.Add(DLWSalvageInventoryState.MetalConcentrateResourceId, production.State.pendingMetalConcentrate);
                    model.Cargo.Add(DLWSalvageInventoryState.MineralConcentrateResourceId, production.State.pendingMineralConcentrate);
                    model.JobState = DLWResourceShipJobState.LoadingShipment;
                    model.WorkSecondsRemaining = 5f;
                    break;
                case DLWResourceShipJobState.LoadingShipment:
                    model.Tick(deltaTime, false, Vector2.zero, obstacles, models);
                    model.WorkSecondsRemaining -= deltaTime;
                    if (model.WorkSecondsRemaining <= 0f)
                        model.JobState = DLWResourceShipJobState.ToImperialRing;
                    break;
                case DLWResourceShipJobState.ToImperialRing:
                    if (model.Tick(deltaTime, true, LogisticsRingPosition, obstacles, models))
                    {
                        if (DLWOnlineWorldRuntime.CanUseServerWorld)
                        {
                            if (cargoDispatchPending || Time.unscaledTime < nextCargoDispatchAt)
                                break;
                            cargoDispatchPending = DLWOnlineWorldRuntime.TryDispatchResourceShipment(
                                model.ShipId, production.State.pendingShipmentId,
                                production.State.pendingConstructionStone,
                                production.State.pendingMetalConcentrate,
                                production.State.pendingMineralConcentrate,
                                accepted =>
                                {
                                    cargoDispatchPending = false;
                                    nextCargoDispatchAt = Time.unscaledTime + (accepted ? 0.5f : 3f);
                                    if (this == null || !accepted) return;
                                    if (production.BeginCrossSceneShipmentRoute(model.ShipId))
                                        model.JobState = DLWResourceShipJobState.WaitingForShipment;
                                });
                        }
                        else if (production.BeginCrossSceneShipmentRoute(model.ShipId))
                        {
                            model.JobState = DLWResourceShipJobState.WaitingForShipment;
                        }
                    }
                    break;
                case DLWResourceShipJobState.ReturningToRefinery:
                    if (model.Tick(deltaTime, true, refineryDock, obstacles, models))
                    {
                        production.CompleteShipmentReturn(model.ShipId);
                        model.JobState = DLWResourceShipJobState.WaitingForShipment;
                    }
                    break;
            }
        }

        private void BuildShips()
        {
            obstacles.Clear();
            DLWOrbitalObstacle[] all = worldRoot.GetComponentsInChildren<DLWOrbitalObstacle>(true);
            for (int i = 0; i < all.Length; i++)
            {
                // Кольцо остаётся твёрдым для игрока, но для служебного NPC является порталом.
                // Иначе тяжёлый корпус не помещается во внутренний проём и разворачивается.
                if (!IsTransitRingObstacle(all[i])) obstacles.Add(all[i]);
            }
            shipLayer = new GameObject("ResourceBeltWorkingShips", typeof(RectTransform)).GetComponent<RectTransform>();
            shipLayer.SetParent(worldRoot, false);
            Stretch(shipLayer);
            minerSprite = global::DownloadedResources.Load<Sprite>(MinerSpritePath);
            cargoSprite = global::DownloadedResources.Load<Sprite>(CargoSpritePath);
            if (minerSprite == null || cargoSprite == null)
            {
                Debug.LogError("[DynastyLegacy] Resource Belt working ship sprite is missing.");
                return;
            }
            models[0] = CreateMiningModel(1600, DLWSalvageInventoryState.MineralRegolithResourceId, SourceDock(0, 0f), 6.5f);
            models[1] = CreateMiningModel(1601, DLWSalvageInventoryState.StoneResourceId, SourceDock(3, 0f), 8f);
            models[2] = CreateMiningModel(1602, DLWSalvageInventoryState.MetalOreResourceId, SourceDock(2, 0f), 10f);
            Vector2 cargoStart = production.IsShipmentCrossingLocations
                ? LogisticsRingPosition
                : RefineryDock(390f);
            models[3] = new DLWResourceLogisticsShipModel(1603, true, string.Empty, cargoStart);
            shipCount = BaselineShipCount;
            for (int i = 0; i < shipCount; i++)
                entities[i] = CreateShip(shipLayer, i < 3 ? minerSprite : cargoSprite, models[i], i);
            EnsureOrderedFleet(true);
            shipLayer.SetAsLastSibling();
            DLWPlayerCapsuleController player = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (player != null)
            {
                player.transform.SetAsLastSibling();
                player.RefreshObstacles();
            }
        }

        private static bool IsTransitRingObstacle(DLWOrbitalObstacle obstacle)
        {
            if (obstacle == null) return false;
            Transform current = obstacle.transform;
            while (current != null)
            {
                if (current.name.StartsWith("TransitTo_", StringComparison.Ordinal)) return true;
                current = current.parent;
            }
            return false;
        }

        private void EnsureOrderedFleet(bool force = false)
        {
            long revision = DLWAurionFleetRegistry.Revision;
            if (!force && revision == fleetRevision)
                return;
            fleetRevision = revision;
            if (shipLayer == null || minerSprite == null || cargoSprite == null)
                return;
            List<DLWAurionFleetShipRecord> ordered = DLWAurionFleetRegistry.GetActiveShips();
            for (int recordIndex = 0; recordIndex < ordered.Count && shipCount < MaximumShipCount; recordIndex++)
            {
                DLWAurionFleetShipRecord record = ordered[recordIndex];
                bool exists = false;
                for (int i = BaselineShipCount; i < shipCount; i++)
                    if (models[i] != null && models[i].ShipId == record.shipId) { exists = true; break; }
                if (exists) continue;
                int index = shipCount++;
                if (record.heavyCargo)
                {
                    models[index] = new DLWResourceLogisticsShipModel(record.shipId, true, string.Empty,
                        RefineryDock(390f + CargoOrdinal(index) * 170f));
                }
                else
                {
                    string resourceId = MiningAssignment(index);
                    models[index] = CreateMiningModel(record.shipId, resourceId, RefineryDock(-210f + (index % 3) * 210f),
                        ExtractionSeconds(resourceId));
                    models[index].JobState = DLWResourceShipJobState.ReturningToSource;
                }
                entities[index] = CreateShip(shipLayer, record.heavyCargo ? cargoSprite : minerSprite, models[index], index);
            }
            DLWPlayerCapsuleController player = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (player != null)
            {
                player.transform.SetAsLastSibling();
                player.RefreshObstacles();
            }
        }

        private int CargoOrdinal(int modelIndex)
        {
            int ordinal = 1;
            for (int i = BaselineShipCount; i < modelIndex; i++)
                if (models[i] != null && models[i].IsHeavyCargo) ordinal++;
            return ordinal;
        }

        private static string MiningAssignment(int index)
        {
            int assignment = Mathf.Abs(index - BaselineShipCount) % 3;
            if (assignment == 0) return DLWSalvageInventoryState.MineralRegolithResourceId;
            if (assignment == 1) return DLWSalvageInventoryState.StoneResourceId;
            return DLWSalvageInventoryState.MetalOreResourceId;
        }

        private Vector2 OrderedSourceDock(DLWResourceLogisticsShipModel model, int index)
        {
            int station = SourceStationIndex(model.AssignedResourceId);
            float offset = ((index - BaselineShipCount) / 3 + 1) * 150f;
            if ((index & 1) == 0) offset = -offset;
            return SourceDock(station, offset);
        }

        private static int SourceStationIndex(string resourceId)
        {
            if (resourceId == DLWSalvageInventoryState.MineralRegolithResourceId) return 0;
            if (resourceId == DLWSalvageInventoryState.StoneResourceId) return 3;
            return 2;
        }

        private static float ExtractionSeconds(string resourceId)
        {
            if (resourceId == DLWSalvageInventoryState.MineralRegolithResourceId) return 6.5f;
            if (resourceId == DLWSalvageInventoryState.StoneResourceId) return 8f;
            return 10f;
        }

        private static DLWResourceLogisticsShipModel CreateMiningModel(int shipId, string resourceId, Vector2 position, float extractionSeconds)
        {
            DLWResourceLogisticsShipModel model = new DLWResourceLogisticsShipModel(shipId, false, resourceId, position);
            model.WorkSecondsRemaining = extractionSeconds;
            return model;
        }

        private DLWResourceLogisticsShipEntity CreateShip(RectTransform parent, Sprite sprite,
            DLWResourceLogisticsShipModel model, int index)
        {
            bool heavy = model.IsHeavyCargo;
            RectTransform root = new GameObject((heavy ? "ImperialCargoShip_" : "WorkingMiningShip_") + (index + 1).ToString("00"), typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = model.Position;
            root.sizeDelta = heavy ? new Vector2(128f, 190f) : new Vector2(98f, 148f);

            RectTransform trailRect = new GameObject("EngineTrail", typeof(RectTransform), typeof(CanvasRenderer), typeof(DLWPatrolEngineTrailGraphic)).GetComponent<RectTransform>();
            trailRect.SetParent(root, false);
            trailRect.anchorMin = trailRect.anchorMax = new Vector2(0.5f, 0f);
            trailRect.pivot = new Vector2(0.5f, 1f);
            trailRect.anchoredPosition = new Vector2(0f, 11f);
            trailRect.sizeDelta = heavy ? new Vector2(30f, 105f) : new Vector2(24f, 90f);
            DLWPatrolEngineTrailGraphic trail = trailRect.GetComponent<DLWPatrolEngineTrailGraphic>();
            trail.raycastTarget = false;
            trail.color = new Color(heavy ? 0.16f : 1f, heavy ? 0.88f : 0.62f, heavy ? 1f : 0.18f, 0f);

            Image body = CreateImage(root, "ShipBody", Color.white);
            body.sprite = sprite;
            body.preserveAspect = true;
            body.raycastTarget = false;
            Stretch(body.rectTransform);
            if (heavy)
            {
                DLWImperialCargoV12Visual cargoVisual = DLWImperialCargoV12Visual.TryCreate(root, body);
                if (cargoVisual != null)
                    trail.enabled = false;
            }
            DLWOrbitalObstacle collision = root.gameObject.AddComponent<DLWOrbitalObstacle>();
            collision.Configure(Vector2.zero, heavy ? new Vector2(46f, 66f) : new Vector2(34f, 52f));

            TMP_Text label = CreateText(parent, root.name + "_Status", string.Empty, 11f, FontStyles.Bold, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = label.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            label.rectTransform.sizeDelta = new Vector2(390f, 36f);
            label.gameObject.AddComponent<DLWHiveLabelFollower>().Configure(root, new Vector2(0f, heavy ? -125f : -105f));

            DLWResourceLogisticsShipEntity entity = root.gameObject.AddComponent<DLWResourceLogisticsShipEntity>();
            entity.Configure(model, root, body, label, trail, collision);
            return entity;
        }

        private void BuildProductionHud()
        {
            Image prompt = CreateImage(worldRoot, "ArkOfAlloyInteractionPrompt", new Color(0.008f, 0.025f, 0.036f, 0.97f));
            productionPrompt = prompt.gameObject;
            prompt.rectTransform.anchorMin = prompt.rectTransform.anchorMax = prompt.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            prompt.rectTransform.sizeDelta = new Vector2(480f, 190f);
            prompt.gameObject.AddComponent<DLWHiveLabelFollower>().Configure(stations[1], new Vector2(0f, 610f));
            Outline promptOutline = prompt.gameObject.AddComponent<Outline>();
            promptOutline.effectColor = new Color(Amber.r, Amber.g, Amber.b, 0.72f);
            promptOutline.effectDistance = new Vector2(1.5f, -1.5f);
            TMP_Text promptTitle = CreateText(prompt.rectTransform, "Title", "СТАНЦИЯ ОБСЛУЖИВАНИЯ «КОВЧЕГ СПЛАВА»", 17f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(promptTitle.rectTransform, new Vector2(0.04f, 0.62f), new Vector2(0.96f, 0.91f));
            promptTitle.color = Amber;
            TMP_Text promptHint = CreateText(prompt.rectTransform, "Hint", "ХРАНЕНИЕ И ДОСТАВКА СЫРЬЯ", 13f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(promptHint.rectTransform, new Vector2(0.06f, 0.43f), new Vector2(0.94f, 0.63f));
            promptHint.color = new Color(0.7f, 0.88f, 0.92f, 1f);
            Button info = DLWMarketUi.CreateButton(prompt.rectTransform, "Info", "ИНФО",
                new Color(0.055f, 0.18f, 0.2f, 1f), Cyan, OpenProductionHud, 16f);
            SetAnchors(info.image.rectTransform, new Vector2(0.22f, 0.08f), new Vector2(0.78f, 0.39f));
            DLWObjectActionRuntime.Bind(productionPrompt, info, safeAreaRoot,
                () => stations != null && stations.Length > 1 ? stations[1] : null,
                "СТАНЦИЯ ОБСЛУЖИВАНИЯ «КОВЧЕГ СПЛАВА»", "Накопление сырья сектора и доставка в Центральный имперский переработчик, сектор 11.");
            productionPrompt.SetActive(false);

            DLWOreTrainingService.BindElements(productionPrompt,"ResourceStation_02_ArkOfAlloy");
            DLWOreTrainingService.BindQuestButton(productionPrompt,"ResourceStation_02_ArkOfAlloy",()=>OpenProductionHud(true));
            stationWindow=DLWIceStationWindow.Create(safeAreaRoot,"КОВЧЕГ СПЛАВА","СКЛАД И ДОСТАВКА",CloseProductionHud,
                includeSurplus: true);
            stationWindow.SetStation("ResourceStation_02_ArkOfAlloy");
            productionHud=stationWindow.gameObject;
            RectTransform panel=stationWindow.Content;
            string[] rawIds = { DLWSalvageInventoryState.StoneResourceId, DLWSalvageInventoryState.MetalOreResourceId, DLWSalvageInventoryState.MineralRegolithResourceId };
            string[] outputIds = { DLWSalvageInventoryState.ConstructionStoneResourceId, DLWSalvageInventoryState.MetalConcentrateResourceId, DLWSalvageInventoryState.MineralConcentrateResourceId };
            resourceCounts = new TMP_Text[6];
            for (int i = 0; i < 3; i++)
            {
                float top = 0.87f - i * 0.19f;
                BuildResourceIcon(panel, rawIds[i], new Vector2(0.05f, top - 0.14f), new Vector2(0.2f, top));
                resourceCounts[i] = CreateText(panel, "RawCount_" + i, string.Empty, 12f, FontStyles.Bold, TextAlignmentOptions.Left);
                SetAnchors(resourceCounts[i].rectTransform, new Vector2(0.21f, top - 0.14f), new Vector2(0.47f, top));
                TMP_Text arrow = CreateText(panel, "Arrow_" + i, "", 20f, FontStyles.Bold, TextAlignmentOptions.Center);
                SetAnchors(arrow.rectTransform, new Vector2(0.47f, top - 0.14f), new Vector2(0.56f, top));
                arrow.color = Amber;
                BuildResourceIcon(panel, outputIds[i], new Vector2(0.57f, top - 0.14f), new Vector2(0.72f, top));
                resourceCounts[3 + i] = CreateText(panel, "OutputCount_" + i, string.Empty, 12f, FontStyles.Bold, TextAlignmentOptions.Left);
                SetAnchors(resourceCounts[3 + i].rectTransform, new Vector2(0.73f, top - 0.14f), new Vector2(0.98f, top));
            }
            Image progressBack = CreateImage(panel, "ProcessingProgressBack", new Color(0.04f, 0.075f, 0.085f, 1f));
            SetAnchors(progressBack.rectTransform, new Vector2(0.07f, 0.21f), new Vector2(0.93f, 0.245f));
            processingProgress = CreateImage(progressBack.rectTransform, "ProcessingProgress", Amber);
            Stretch(processingProgress.rectTransform);
            processingProgress.type = Image.Type.Filled;
            processingProgress.fillMethod = Image.FillMethod.Horizontal;
            productionStatus = CreateText(panel, "ProductionStatus", string.Empty, 12f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(productionStatus.rectTransform, new Vector2(0.04f, 0.25f), new Vector2(0.96f, 0.36f));
            productionStatus.color = new Color(0.78f, 0.9f, 0.94f, 1f);
            shipmentStatus = CreateText(panel, "ShipmentStatus", string.Empty, 11f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(shipmentStatus.rectTransform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.19f));
            shipmentStatus.color = Cyan;
            productionHud.SetActive(false);
        }

        private void OpenProductionHud() => OpenProductionHud(false);
        private void OpenProductionHud(bool training)
        {
            if(!IsPlayerNearRefinery() || stationWindow.EntryBusy || productionHudOpen) return;
            productionHudOpen=true;
            if(!stationWindow.Enter(playerCapsule,stations[1],worldRoot,()=> {
                stationWindow.Show(); if(training) stationWindow.OpenTraining(); RefreshHud();
            },()=> { productionHudOpen=false; })) productionHudOpen=false;
        }
        private void CloseProductionHud()
        {
            productionHudOpen=false; stationWindow.ExitStation();
            RefreshProductionInteraction();
        }
        private void RefreshProductionInteraction()
        {
            bool nearby=IsPlayerNearRefinery();
            if(productionHudOpen && !nearby && !stationWindow.Docked && !stationWindow.EntryBusy)
            { productionHudOpen=false; stationWindow.CancelEntry(); }
            if(productionPrompt!=null) productionPrompt.SetActive(nearby && !productionHudOpen);
        }

        private bool IsPlayerNearRefinery()
        {
            if (DLWOnlineWorldRuntime.IsObservingContract)
                return false;
            if (playerCapsule == null && worldRoot != null)
                playerCapsule = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            RectTransform player = playerCapsule != null ? playerCapsule.transform as RectTransform : null;
            RectTransform refinery = stations != null && stations.Length > 1 ? stations[1] : null;
            return player != null && refinery != null &&
                Vector2.Distance(player.anchoredPosition, refinery.anchoredPosition) <= RefineryInteractionDistance;
        }

        private void BuildResourceIcon(Transform parent, string resourceId, Vector2 min, Vector2 max)
        {
            Image icon = CreateImage(parent, "Icon_" + resourceId, Color.white);
            SetAnchors(icon.rectTransform, min, max);
            icon.sprite = global::DownloadedResources.Load<Sprite>(ResourceIconPath(resourceId));
            icon.preserveAspect = true;
            icon.raycastTarget = false;
        }

        private void RefreshHud()
        {
            if (production == null || resourceCounts == null)
                return;
            string[] rawIds = { DLWSalvageInventoryState.StoneResourceId, DLWSalvageInventoryState.MetalOreResourceId, DLWSalvageInventoryState.MineralRegolithResourceId };
            string[] outputIds = { DLWSalvageInventoryState.ConstructionStoneResourceId, DLWSalvageInventoryState.MetalConcentrateResourceId, DLWSalvageInventoryState.MineralConcentrateResourceId };
            for (int i = 0; i < 3; i++)
            {
                resourceCounts[i].text = ShortName(rawIds[i]) + "\n" + production.GetInput(rawIds[i]) + "/" + DLWResourceBeltProductionService.InputCapacityPerResource;
                resourceCounts[3 + i].text = "ОСТАТОК ДО ПЕРЕНОСА\n" + ShortName(outputIds[i]) + " " + production.GetOutput(outputIds[i]) + "/" +
                    DLWResourceBeltProductionService.OutputCapacityPerResource;
            }
            processingProgress.transform.parent.gameObject.SetActive(false);
            productionStatus.text = "НАКОПЛЕНИЕ СЫРЬЯ · ПЕРЕРАБОТКА В СЕКТОРЕ 11";
            shipmentStatus.text = DLWOnlineWorldRuntime.CanUseServerWorld
                ? "ДОСТАВКА: 16 → ARGUS FERRUM → ЦЕНТРАЛЬНЫЙ ПЕРЕРАБОТЧИК 11"
                : "СЫРЬЁ СОХРАНЕНО · ДЛЯ ДОСТАВКИ ПОДКЛЮЧИТЕСЬ К МИРУ";
        }

        private static string ShipmentRouteLabel(DLWResourceShipmentRouteStage stage)
        {
            switch (stage)
            {
                case DLWResourceShipmentRouteStage.OutboundRightGuard: return "РЕЙС 16 → " + DynastyOrbitCatalog.RightGuardDisplayName;
                case DLWResourceShipmentRouteStage.OutboundCraftsmen: return "РЕЙС " + DynastyOrbitCatalog.RightGuardDisplayName + " → 11";
                case DLWResourceShipmentRouteStage.DeliveringImperialStorage: return "РЕЙС 11 → 3";
                case DLWResourceShipmentRouteStage.LeavingImperialStorage: return "ВОЗВРАТ 3 → 11";
                case DLWResourceShipmentRouteStage.ReturnCraftsmen: return "ВОЗВРАТ ЧЕРЕЗ 11";
                case DLWResourceShipmentRouteStage.ReturnRightGuard: return "ВОЗВРАТ 11 → " + DynastyOrbitCatalog.RightGuardDisplayName;
                case DLWResourceShipmentRouteStage.ReturnResourceFields: return "ВОЗВРАТ " + DynastyOrbitCatalog.RightGuardDisplayName + " → 16";
                default: return "ПОГРУЗКА У «КОВЧЕГА СПЛАВА»";
            }
        }

        private Vector2 SourceDock(int stationIndex, float lateralOffset)
        {
            RectTransform station = stations[Mathf.Clamp(stationIndex, 0, stations.Length - 1)];
            Vector2 center = station.anchoredPosition;
            Vector2 inward = center.sqrMagnitude > 0.001f ? -center.normalized : Vector2.up;
            Vector2 side = new Vector2(-inward.y, inward.x);
            float clearance = Mathf.Max(station.sizeDelta.x, station.sizeDelta.y) * 0.42f + 210f;
            return center + inward * clearance + side * lateralOffset;
        }

        private Vector2 RefineryDock(float lateralOffset)
        {
            RectTransform station = stations[1];
            Vector2 center = station.anchoredPosition;
            Vector2 inward = center.sqrMagnitude > 0.001f ? -center.normalized : Vector2.up;
            Vector2 side = new Vector2(-inward.y, inward.x);
            float clearance = Mathf.Max(station.sizeDelta.x, station.sizeDelta.y) * 0.42f + 240f;
            return center + inward * clearance + side * lateralOffset;
        }

        internal static string ResourceIconPath(string resourceId)
        {
            switch (resourceId)
            {
                case DLWSalvageInventoryState.StoneResourceId: return (global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_icon_raw_stone_v16") != null ? "DynastyLegacy/dlw_icon_raw_stone_v16" : "DynastyLegacy/dlw_icon_raw_stone_v1");
                case DLWSalvageInventoryState.MetalOreResourceId: return "DynastyLegacy/dlw_icon_raw_metal_ore_manual_v09";
                case DLWSalvageInventoryState.NeodymiumOreResourceId: return "DynastyLegacy/dlw_icon_raw_metal_ore_v1";
                case DLWSalvageInventoryState.MineralRegolithResourceId: return "DynastyLegacy/dlw_icon_raw_mineral_regolith_manual_v04";
                case DLWSalvageInventoryState.ConstructionStoneResourceId: return (global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_icon_construction_stone_v06") != null ? "DynastyLegacy/dlw_icon_construction_stone_v06" : "DynastyLegacy/dlw_icon_construction_stone_v1");
                case DLWSalvageInventoryState.MetalConcentrateResourceId: return (global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_icon_metal_concentrate_v04") != null ? "DynastyLegacy/dlw_icon_metal_concentrate_v04" : "DynastyLegacy/dlw_icon_metal_concentrate_v1");
                case DLWSalvageInventoryState.NeodymiumConcentrateResourceId: return "DynastyLegacy/dlw_icon_metal_concentrate_v1";
                case DLWSalvageInventoryState.MineralConcentrateResourceId: return (global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_icon_mineral_concentrate_v03") != null ? "DynastyLegacy/dlw_icon_mineral_concentrate_v03" : "DynastyLegacy/dlw_icon_mineral_concentrate_v1");
                default: return "DynastyLegacy/dlw_icon_mineral_concentrate_v1";
            }
        }

        private static string ShortName(string resourceId)
        {
            switch (resourceId)
            {
                case DLWSalvageInventoryState.StoneResourceId: return "МАССА";
                case DLWSalvageInventoryState.MetalOreResourceId: return "РУДА";
                case DLWSalvageInventoryState.NeodymiumOreResourceId: return "Nd-РУДА";
                case DLWSalvageInventoryState.MineralRegolithResourceId: return "РЕГОЛИТ";
                case DLWSalvageInventoryState.ConstructionStoneResourceId: return "КАМЕНЬ";
                case DLWSalvageInventoryState.MetalConcentrateResourceId: return "МЕТАЛЛ";
                case DLWSalvageInventoryState.NeodymiumConcentrateResourceId: return "Nd-КОНЦЕНТРАТ";
                case DLWSalvageInventoryState.MineralConcentrateResourceId: return "МИНЕРАЛЫ";
                default: return "РЕСУРС";
            }
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject value = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            value.transform.SetParent(parent, false);
            Image image = value.GetComponent<Image>();
            image.color = color;
            DLWPhoneHudStyle.LegacyImage(image); return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size,
            FontStyles style, TextAlignmentOptions alignment)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            root.transform.SetParent(parent, false);
            TextMeshProUGUI text = root.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(text);
            DLWPhoneHudStyle.LegacyText(text); return text;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWResourceConvoySceneBootstrap : MonoBehaviour
    {
        private const string CargoSpritePath = "DynastyLegacy/dlw_resource_cargo_ship_v1";
        private readonly List<DLWOrbitalObstacle> obstacles = new List<DLWOrbitalObstacle>(32);
        private readonly DLWResourceLogisticsShipModel[] convoyModels = new DLWResourceLogisticsShipModel[1];
        private int displayedRoutePercent = -1;
        private DLWResourceBeltProductionService production;
        private DLWResourceLogisticsShipModel model;
        private DLWResourceLogisticsShipEntity entity;
        private RectTransform worldRoot;
        private RectTransform visualLayer;
        private TMP_Text routeLabel;
        private DLWResourceShipmentRouteStage visualStage = (DLWResourceShipmentRouteStage)(-1);
        private string sceneName;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureForScene(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => EnsureForScene(scene);

        private static void EnsureForScene(Scene scene)
        {
            if (!IsConvoyScene(scene.name) ||
                FindAnyObjectByType<DLWResourceConvoySceneBootstrap>(FindObjectsInactive.Include) != null)
                return;
            GameObject root = new GameObject("DLWResourceConvoySceneRuntime");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<DLWResourceConvoySceneBootstrap>();
        }

        private static bool IsConvoyScene(string candidate)
        {
            if (string.IsNullOrWhiteSpace(candidate) ||
                candidate == DynastyDistrictCatalog.ResourceFieldsScene ||
                candidate == DynastyDistrictCatalog.WastelandScene)
                return false;
            return candidate == DynastyDistrictCatalog.WorldScene ||
                candidate.StartsWith("DLW_", StringComparison.Ordinal);
        }

        private void Start()
        {
            sceneName = gameObject.scene.name;
            production = new DLWResourceBeltProductionService(new DLWLocalResourceBeltProductionPersistence());
            StartCoroutine(FindWorldRoot());
        }

        private System.Collections.IEnumerator FindWorldRoot()
        {
            for (int attempt = 0; attempt < 180; attempt++)
            {
                RectTransform[] candidates = Resources.FindObjectsOfTypeAll<RectTransform>();
                for (int i = 0; i < candidates.Length; i++)
                {
                    RectTransform candidate = candidates[i];
                    if (candidate != null && candidate.name == "WorldObjects" &&
                        candidate.gameObject.scene == gameObject.scene)
                    {
                        worldRoot = candidate;
                        break;
                    }
                }
                if (worldRoot != null)
                    yield break;
                yield return null;
            }
        }

        private void Update()
        {
            if (production == null)
                return;
            production.Tick();
            if (worldRoot == null)
                return;
            bool useServerRoute = UseServerRoute;
            DLWResourceShipmentRouteStage stage = useServerRoute
                ? ServerRouteStage()
                : production.ShipmentRouteStage;
            if (!BelongsToCurrentScene(stage))
            {
                if (visualLayer != null)
                    ClearVisual();
                visualStage = stage;
                return;
            }
            if (visualLayer == null || visualStage != stage)
                BuildVisual(stage);
            if (model == null || entity == null)
                return;
            float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            GetRoute(stage, out _, out Vector2 target);
            model.Tick(deltaTime, true, target, obstacles, convoyModels);
            entity.RefreshVisual(deltaTime);
            if (routeLabel != null)
            {
                int percent = Mathf.RoundToInt((useServerRoute ? DLWOnlineResourceCargoRuntime.Progress01 : production.ShipmentRouteProgress01) * 100f);
                if (percent != displayedRoutePercent)
                {
                    displayedRoutePercent = percent;
                    routeLabel.text = RouteLabel(stage) + "  ·  " + percent + "%";
                }
            }
        }

        private static bool UseServerRoute => DLWOnlineWorldRuntime.CanUseServerWorld &&
            DLWOnlineResourceCargoRuntime.HasServerState &&
            !string.Equals(DLWOnlineResourceCargoRuntime.RouteStage, "waiting_resource_fields", StringComparison.Ordinal);

        private static DLWResourceShipmentRouteStage ServerRouteStage()
        {
            switch (DLWOnlineResourceCargoRuntime.RouteStage)
            {
                case "outbound_right_guard": return DLWResourceShipmentRouteStage.OutboundRightGuard;
                case "outbound_craftsmen": return DLWResourceShipmentRouteStage.OutboundCraftsmen;
                case "delivering_storage": return DLWResourceShipmentRouteStage.DeliveringImperialStorage;
                case "leaving_storage": return DLWResourceShipmentRouteStage.LeavingImperialStorage;
                case "return_craftsmen": return DLWResourceShipmentRouteStage.ReturnCraftsmen;
                case "return_right_guard": return DLWResourceShipmentRouteStage.ReturnRightGuard;
                case "return_resource_fields": return DLWResourceShipmentRouteStage.ReturnResourceFields;
                default: return DLWResourceShipmentRouteStage.None;
            }
        }

        private bool BelongsToCurrentScene(DLWResourceShipmentRouteStage stage)
        {
            if (sceneName == "DLW_GateGuard")
            {
                string entry = DLWOrbitalRouteCatalog.ResolveCurrentEntryNode(sceneName,
                    PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey, string.Empty));
                return entry == DynastyOrbitCatalog.RightGuardEntryId &&
                    (stage == DLWResourceShipmentRouteStage.OutboundRightGuard ||
                     stage == DLWResourceShipmentRouteStage.ReturnRightGuard);
            }
            if (sceneName == DynastyDistrictCatalog.CraftsmenDistrictScene)
                return stage == DLWResourceShipmentRouteStage.OutboundCraftsmen ||
                    stage == DLWResourceShipmentRouteStage.ReturnCraftsmen;
            if (sceneName == DynastyDistrictCatalog.ImperialStorageScene)
                return stage == DLWResourceShipmentRouteStage.DeliveringImperialStorage ||
                    stage == DLWResourceShipmentRouteStage.LeavingImperialStorage;
            return false;
        }

        private void BuildVisual(DLWResourceShipmentRouteStage stage)
        {
            ClearVisual();
            Sprite sprite = global::DownloadedResources.Load<Sprite>(CargoSpritePath);
            if (sprite == null)
                return;
            obstacles.Clear();
            DLWOrbitalObstacle[] values = worldRoot.GetComponentsInChildren<DLWOrbitalObstacle>(true);
            for (int i = 0; i < values.Length; i++) obstacles.Add(values[i]);
            GetRoute(stage, out Vector2 start, out Vector2 end);
            bool useServerRoute = UseServerRoute;
            float t = useServerRoute ? DLWOnlineResourceCargoRuntime.Progress01 : production.ShipmentRouteProgress01;
            t = t * t * (3f - 2f * t);
            Vector2 initial = Vector2.Lerp(start, end, t);
            int carrierShipId = useServerRoute && DLWOnlineResourceCargoRuntime.ShipId > 0
                ? DLWOnlineResourceCargoRuntime.ShipId
                : production.State.pendingCarrierShipId > 0 ? production.State.pendingCarrierShipId : 1603;
            model = new DLWResourceLogisticsShipModel(carrierShipId, true, string.Empty, initial);
            convoyModels[0] = model;
            if (stage <= DLWResourceShipmentRouteStage.DeliveringImperialStorage)
            {
                if (useServerRoute)
                {
                    model.Cargo.Add(DLWSalvageInventoryState.StoneResourceId, DLWOnlineResourceCargoRuntime.RawStone);
                    model.Cargo.Add(DLWSalvageInventoryState.MetalOreResourceId, DLWOnlineResourceCargoRuntime.RawMetalOre);
                    model.Cargo.Add(DLWSalvageInventoryState.MineralRegolithResourceId, DLWOnlineResourceCargoRuntime.RawMineralRegolith);
                }
                model.Cargo.Add(DLWSalvageInventoryState.ConstructionStoneResourceId,
                    useServerRoute ? DLWOnlineResourceCargoRuntime.ConstructionStone : production.State.pendingConstructionStone);
                model.Cargo.Add(DLWSalvageInventoryState.MetalConcentrateResourceId,
                    useServerRoute ? DLWOnlineResourceCargoRuntime.MetalConcentrate : production.State.pendingMetalConcentrate);
                model.Cargo.Add(DLWSalvageInventoryState.MineralConcentrateResourceId,
                    useServerRoute ? DLWOnlineResourceCargoRuntime.MineralConcentrate : production.State.pendingMineralConcentrate);
            }

            visualLayer = new GameObject("ResourceConvoyTransitLayer", typeof(RectTransform)).GetComponent<RectTransform>();
            visualLayer.SetParent(worldRoot, false);
            Stretch(visualLayer);
            RectTransform shipRoot = new GameObject("ResourceBeltConvoy_" + carrierShipId, typeof(RectTransform)).GetComponent<RectTransform>();
            shipRoot.SetParent(visualLayer, false);
            shipRoot.anchorMin = shipRoot.anchorMax = shipRoot.pivot = new Vector2(0.5f, 0.5f);
            shipRoot.anchoredPosition = initial;
            shipRoot.sizeDelta = new Vector2(128f, 190f);

            RectTransform trailRect = new GameObject("EngineTrail", typeof(RectTransform), typeof(CanvasRenderer), typeof(DLWPatrolEngineTrailGraphic)).GetComponent<RectTransform>();
            trailRect.SetParent(shipRoot, false);
            trailRect.anchorMin = trailRect.anchorMax = new Vector2(0.5f, 0f);
            trailRect.pivot = new Vector2(0.5f, 1f);
            trailRect.anchoredPosition = new Vector2(0f, 11f);
            trailRect.sizeDelta = new Vector2(30f, 105f);
            DLWPatrolEngineTrailGraphic trail = trailRect.GetComponent<DLWPatrolEngineTrailGraphic>();
            trail.raycastTarget = false;
            trail.color = new Color(0.16f, 0.88f, 1f, 0f);

            Image body = CreateImage(shipRoot, "ShipBody", Color.white);
            body.sprite = sprite;
            body.preserveAspect = true;
            body.raycastTarget = false;
            Stretch(body.rectTransform);
            DLWImperialCargoV12Visual cargoVisual = DLWImperialCargoV12Visual.TryCreate(shipRoot, body);
            if (cargoVisual != null)
                trail.enabled = false;
            DLWOrbitalObstacle collision = shipRoot.gameObject.AddComponent<DLWOrbitalObstacle>();
            collision.Configure(Vector2.zero, new Vector2(46f, 66f));

            TMP_Text status = CreateText(visualLayer, "ConvoyStatus", string.Empty, 11f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            status.rectTransform.anchorMin = status.rectTransform.anchorMax = status.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            status.rectTransform.sizeDelta = new Vector2(430f, 38f);
            status.gameObject.AddComponent<DLWHiveLabelFollower>().Configure(shipRoot, new Vector2(0f, -125f));
            routeLabel = CreateText(visualLayer, "ConvoyRoute", RouteLabel(stage), 13f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            routeLabel.rectTransform.anchorMin = routeLabel.rectTransform.anchorMax = routeLabel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            routeLabel.rectTransform.sizeDelta = new Vector2(520f, 42f);
            routeLabel.color = new Color(1f, 0.66f, 0.2f, 1f);
            routeLabel.gameObject.AddComponent<DLWHiveLabelFollower>().Configure(shipRoot, new Vector2(0f, -160f));

            entity = shipRoot.gameObject.AddComponent<DLWResourceLogisticsShipEntity>();
            entity.Configure(model, shipRoot, body, status, trail, collision);
            visualStage = stage;
            visualLayer.SetAsLastSibling();
            DLWPlayerCapsuleController player = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (player != null)
            {
                player.transform.SetAsLastSibling();
                player.RefreshObstacles();
            }
        }

        private void ClearVisual()
        {
            if (visualLayer != null)
                Destroy(visualLayer.gameObject);
            visualLayer = null;
            routeLabel = null;
            entity = null;
            model = null;
            convoyModels[0] = null;
            displayedRoutePercent = -1;
        }

        private void GetRoute(DLWResourceShipmentRouteStage stage, out Vector2 start, out Vector2 end)
        {
            RectTransform central = worldRoot != null ? worldRoot.Find("CraftsmenStructures/CentralImperialProcessor") as RectTransform : null;
            Vector2 centralDock = central != null ? central.anchoredPosition + new Vector2(0f, -450f) : new Vector2(-2500f, 450f);
            bool rawRoute = UseServerRoute && DLWOnlineResourceCargoRuntime.RawShipmentVersion > 0;
            switch (stage)
            {
                case DLWResourceShipmentRouteStage.OutboundRightGuard:
                    start = new Vector2(5200f, 0f); end = new Vector2(-5200f, 0f); return;
                case DLWResourceShipmentRouteStage.ReturnRightGuard:
                    start = new Vector2(-5200f, 0f); end = new Vector2(5200f, 0f); return;
                case DLWResourceShipmentRouteStage.OutboundCraftsmen:
                    start = new Vector2(5200f, 0f); end = rawRoute ? centralDock : new Vector2(0f, 3100f); return;
                case DLWResourceShipmentRouteStage.ReturnCraftsmen:
                    start = rawRoute ? centralDock : new Vector2(0f, 3100f); end = new Vector2(5200f, 0f); return;
                case DLWResourceShipmentRouteStage.DeliveringImperialStorage:
                    start = DLWImperialStorageWorldCatalog.EntryPosition;
                    end = DLWImperialStorageWorldCatalog.MaterialReserveDockPosition;
                    return;
                case DLWResourceShipmentRouteStage.LeavingImperialStorage:
                    start = DLWImperialStorageWorldCatalog.MaterialReserveDockPosition;
                    end = DLWImperialStorageWorldCatalog.ExitPosition;
                    return;
                default:
                    start = end = Vector2.zero;
                    return;
            }
        }

        private static string RouteLabel(DLWResourceShipmentRouteStage stage)
        {
            switch (stage)
            {
                case DLWResourceShipmentRouteStage.OutboundRightGuard: return "ГРУЗОВОЙ РЕЙС 16 → " + DynastyOrbitCatalog.RightGuardDisplayName + " → 11 → 3";
                case DLWResourceShipmentRouteStage.OutboundCraftsmen: return "ГРУЗОВОЙ РЕЙС " + DynastyOrbitCatalog.RightGuardDisplayName + " → 11 → 3";
                case DLWResourceShipmentRouteStage.DeliveringImperialStorage: return "ДОСТАВКА 11 → ХРАНИЛИЩЕ №3";
                case DLWResourceShipmentRouteStage.LeavingImperialStorage: return "ВОЗВРАТ 3 → 11 → " + DynastyOrbitCatalog.RightGuardDisplayName + " → 16";
                case DLWResourceShipmentRouteStage.ReturnCraftsmen: return "ВОЗВРАТ 3 → 11 → " + DynastyOrbitCatalog.RightGuardDisplayName + " → 16";
                case DLWResourceShipmentRouteStage.ReturnRightGuard: return "ВОЗВРАТ 11 → " + DynastyOrbitCatalog.RightGuardDisplayName + " → 16";
                default: return "ИМПЕРСКИЙ ГРУЗОВОЙ РЕЙС";
            }
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject value = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            value.transform.SetParent(parent, false);
            Image image = value.GetComponent<Image>();
            image.color = color;
            DLWPhoneHudStyle.LegacyImage(image); return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size,
            FontStyles style, TextAlignmentOptions alignment)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            root.transform.SetParent(parent, false);
            TextMeshProUGUI text = root.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(text);
            DLWPhoneHudStyle.LegacyText(text); return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
