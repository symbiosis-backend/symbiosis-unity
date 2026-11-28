using System;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    internal enum DLWIceShipmentRouteStage
    {
        None = 0,
        OutboundNorthGate15C = 1,
        Teleport15CTo24P = 2,
        OutboundCraftsmen11 = 3,
        DeliveringWaterStorage3 = 4,
        LeavingWaterStorage3 = 5,
        ReturnCraftsmen11 = 6,
        ReturnTeleport24PTo15C = 7,
        ReturnNorthGate15C = 8,
        ReturnIceReservoir31 = 9,
        UnloadingWaterStorage3 = 10
    }

    [Serializable]
    internal sealed class DLWIceProductionState
    {
        public int version = 1;
        public long revision;
        public int rawWaterIce;
        public int rawClathrateIce;
        public int rawAmmoniaIce;
        public int purifiedWater;
        public int fuelGasConcentrate;
        public int ammoniaRefrigerant;
        public int compressedOxygen;
        public string processingRawResourceId;
        public long processingEndsUnix;
        public int nextRecipeIndex;
        public string pendingShipmentId;
        public int pendingCarrierShipId;
        public int pendingPurifiedWater;
        public int pendingFuelGasConcentrate;
        public int pendingAmmoniaRefrigerant;
        public int pendingCompressedOxygen;
        public int nextShipmentSequence;
        public int shipmentRouteStage;
        public long shipmentRouteStartedUnix;
        public long shipmentRouteEndsUnix;

        internal void EnsureValid()
        {
            version = Mathf.Max(1, version);
            revision = Math.Max(0L, revision);
            rawWaterIce = Mathf.Clamp(rawWaterIce, 0, DLWIceProductionService.InputCapacityPerResource);
            rawClathrateIce = Mathf.Clamp(rawClathrateIce, 0, DLWIceProductionService.InputCapacityPerResource);
            rawAmmoniaIce = Mathf.Clamp(rawAmmoniaIce, 0, DLWIceProductionService.InputCapacityPerResource);
            purifiedWater = Mathf.Clamp(purifiedWater, 0, DLWIceProductionService.OutputCapacityPerResource);
            fuelGasConcentrate = Mathf.Clamp(fuelGasConcentrate, 0, DLWIceProductionService.OutputCapacityPerResource);
            ammoniaRefrigerant = Mathf.Clamp(ammoniaRefrigerant, 0, DLWIceProductionService.OutputCapacityPerResource);
            compressedOxygen = Mathf.Clamp(compressedOxygen, 0, DLWIceProductionService.OutputCapacityPerResource);
            processingRawResourceId = NormalizeRaw(processingRawResourceId);
            processingEndsUnix = string.IsNullOrEmpty(processingRawResourceId) ? 0L : Math.Max(0L, processingEndsUnix);
            nextRecipeIndex = Mathf.Abs(nextRecipeIndex) % 3;
            pendingShipmentId = string.IsNullOrWhiteSpace(pendingShipmentId) ? string.Empty : pendingShipmentId.Trim();
            pendingCarrierShipId = string.IsNullOrEmpty(pendingShipmentId) ? 0 : Mathf.Max(3107, pendingCarrierShipId);
            pendingPurifiedWater = Mathf.Max(0, pendingPurifiedWater);
            pendingFuelGasConcentrate = Mathf.Max(0, pendingFuelGasConcentrate);
            pendingAmmoniaRefrigerant = Mathf.Max(0, pendingAmmoniaRefrigerant);
            pendingCompressedOxygen = Mathf.Max(0, pendingCompressedOxygen);
            nextShipmentSequence = Mathf.Max(0, nextShipmentSequence);
            shipmentRouteStage = Mathf.Clamp(shipmentRouteStage,
                (int)DLWIceShipmentRouteStage.None, (int)DLWIceShipmentRouteStage.UnloadingWaterStorage3);
            shipmentRouteStartedUnix = Math.Max(0L, shipmentRouteStartedUnix);
            shipmentRouteEndsUnix = Math.Max(shipmentRouteStartedUnix, shipmentRouteEndsUnix);
            if (string.IsNullOrEmpty(pendingShipmentId))
            {
                pendingPurifiedWater = 0;
                pendingFuelGasConcentrate = 0;
                pendingAmmoniaRefrigerant = 0;
                pendingCompressedOxygen = 0;
                pendingCarrierShipId = 0;
                shipmentRouteStage = (int)DLWIceShipmentRouteStage.None;
                shipmentRouteStartedUnix = 0L;
                shipmentRouteEndsUnix = 0L;
            }
        }

        private static string NormalizeRaw(string resourceId)
        {
            string value = string.IsNullOrWhiteSpace(resourceId) ? string.Empty : resourceId.Trim().ToLowerInvariant();
            return value == DLWSalvageInventoryState.WaterIceResourceId ||
                value == DLWSalvageInventoryState.GasClathrateIceResourceId ||
                value == DLWSalvageInventoryState.AmmoniaCryoIceResourceId ? value : string.Empty;
        }
    }

    internal interface IDLWIceProductionPersistence
    {
        DLWIceProductionState Load();
        void Save(DLWIceProductionState state);
    }

    internal sealed class DLWLocalIceProductionPersistence : IDLWIceProductionPersistence
    {
        private const string StorageKey = "DynastyLegacy.IceReservoir.Production.v1";

        public DLWIceProductionState Load()
        {
            string json = PlayerPrefs.GetString(ClientProfileScope.AppendToKey(StorageKey), string.Empty);
            DLWIceProductionState state = string.IsNullOrWhiteSpace(json)
                ? null
                : JsonUtility.FromJson<DLWIceProductionState>(json);
            state ??= new DLWIceProductionState();
            state.EnsureValid();
            return state;
        }

        public void Save(DLWIceProductionState state)
        {
            if (state == null)
                return;
            state.EnsureValid();
            PlayerPrefs.SetString(ClientProfileScope.AppendToKey(StorageKey), JsonUtility.ToJson(state));
            PlayerPrefs.Save();
        }
    }

    internal sealed class DLWIceProductionService
    {
        internal const int InputCapacityPerResource = 10000;
        internal const int OutputCapacityPerResource = 5000;
        internal const int BatchInputAmount = 50;
        internal const int BatchOutputAmount = 40;
        internal const int ProcessingSeconds = 12;
        internal const int FuelBatchInputAmount = 200;
        internal const int FuelBatchOutputAmount = 160;
        internal const int FuelProcessingSeconds = 720;
        internal const int ShipmentThreshold = 100;
        internal const int ShipmentCapacity = 200;
        internal const int NorthGateTransitSeconds = 30;
        internal const int TeleportTransitSeconds = 12;
        internal const int CraftsmenTransitSeconds = 30;
        internal const int StorageApproachSeconds = 18;
        internal const int StorageUnloadingSeconds = 8;

        private static readonly string[] RawResources =
        {
            DLWSalvageInventoryState.WaterIceResourceId,
            DLWSalvageInventoryState.GasClathrateIceResourceId,
            DLWSalvageInventoryState.AmmoniaCryoIceResourceId
        };

        private readonly IDLWIceProductionPersistence persistence;
        internal event Action Changed;
        internal DLWIceProductionState State { get; }
        private static bool UsesOnlineProduction => DLWOnlineWorldRuntime.CanUseServerWorld &&
            DLWOnlineIceProductionRuntime.HasServerState;
        internal bool IsProcessing => UsesOnlineProduction
            ? !string.IsNullOrEmpty(DLWOnlineIceProductionRuntime.ProcessingResourceId)
            : !string.IsNullOrEmpty(State.processingRawResourceId);
        internal string ProcessingRawResourceId => UsesOnlineProduction
            ? DLWOnlineIceProductionRuntime.ProcessingResourceId
            : State.processingRawResourceId;
        internal bool HasPendingShipment => !string.IsNullOrEmpty(State.pendingShipmentId);
        internal int OutputTotal => UsesOnlineProduction
            ? DLWOnlineIceProductionRuntime.PurifiedWater + DLWOnlineIceProductionRuntime.FuelGasConcentrate +
              DLWOnlineIceProductionRuntime.AmmoniaRefrigerant
            : State.purifiedWater + State.fuelGasConcentrate + State.ammoniaRefrigerant;
        internal int PendingShipmentTotal => State.pendingPurifiedWater + State.pendingFuelGasConcentrate +
            State.pendingAmmoniaRefrigerant + State.pendingCompressedOxygen;
        internal DLWIceShipmentRouteStage ShipmentRouteStage => (DLWIceShipmentRouteStage)State.shipmentRouteStage;
        internal bool IsShipmentCrossingLocations => ShipmentRouteStage != DLWIceShipmentRouteStage.None;

        internal DLWIceProductionService(IDLWIceProductionPersistence storage)
        {
            persistence = storage;
            State = persistence.Load();
            Tick();
        }

        internal int GetInput(string resourceId)
        {
            if (UsesOnlineProduction)
            {
                switch (Normalize(resourceId))
                {
                    case DLWSalvageInventoryState.WaterIceResourceId:
                        return DLWOnlineIceProductionRuntime.RawWaterIce;
                    case DLWSalvageInventoryState.GasClathrateIceResourceId:
                        return DLWOnlineIceProductionRuntime.RawClathrateIce;
                    case DLWSalvageInventoryState.AmmoniaCryoIceResourceId:
                        return DLWOnlineIceProductionRuntime.RawAmmoniaIce;
                }
            }
            switch (Normalize(resourceId))
            {
                case DLWSalvageInventoryState.WaterIceResourceId: return State.rawWaterIce;
                case DLWSalvageInventoryState.GasClathrateIceResourceId: return State.rawClathrateIce;
                case DLWSalvageInventoryState.AmmoniaCryoIceResourceId: return State.rawAmmoniaIce;
                default: return 0;
            }
        }

        internal int GetOutput(string resourceId)
        {
            if (UsesOnlineProduction)
            {
                switch (Normalize(resourceId))
                {
                    case DLWSalvageInventoryState.PurifiedTechnicalWaterResourceId:
                        return DLWOnlineIceProductionRuntime.PurifiedWater;
                    case DLWSalvageInventoryState.FuelGasConcentrateResourceId:
                        return DLWOnlineIceProductionRuntime.FuelGasConcentrate;
                    case DLWSalvageInventoryState.AmmoniaRefrigerantResourceId:
                        return DLWOnlineIceProductionRuntime.AmmoniaRefrigerant;
                    case DLWSalvageInventoryState.CompressedOxygenResourceId:
                        return DLWOnlineIceProductionRuntime.CompressedOxygen;
                }
            }
            switch (Normalize(resourceId))
            {
                case DLWSalvageInventoryState.PurifiedTechnicalWaterResourceId: return State.purifiedWater;
                case DLWSalvageInventoryState.FuelGasConcentrateResourceId: return State.fuelGasConcentrate;
                case DLWSalvageInventoryState.AmmoniaRefrigerantResourceId: return State.ammoniaRefrigerant;
                case DLWSalvageInventoryState.CompressedOxygenResourceId: return State.compressedOxygen;
                default: return 0;
            }
        }

        internal int DeliverRaw(string resourceId, int requestedAmount)
        {
            string normalized = Normalize(resourceId);
            if (!IsRaw(normalized) || requestedAmount <= 0)
                return 0;
            if (UsesOnlineProduction)
                return Mathf.Min(requestedAmount, Mathf.Max(0, InputCapacityPerResource - GetInput(normalized)));
            int accepted = Mathf.Min(requestedAmount, InputCapacityPerResource - GetInput(normalized));
            if (accepted <= 0)
                return 0;
            AddInput(normalized, accepted);
            Commit();
            Tick();
            return accepted;
        }

        internal void Tick()
        {
            if (UsesOnlineProduction)
                return;
            // Retire local conversion without losing a batch reserved by an older save.
            // If the raw store is full, keep the reservation until room is available.
            string raw = State.processingRawResourceId;
            if (!string.IsNullOrEmpty(raw) && GetInput(raw) <= InputCapacityPerResource - BatchInputForRaw(raw))
            {
                AddInput(raw, BatchInputForRaw(raw));
                State.processingRawResourceId = string.Empty;
                State.processingEndsUnix = 0L;
                Commit();
            }
            // Existing finished cargo remains valid; new raw deliveries are server-authoritative.
            AdvanceShipmentRoute(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        }

        internal float ProcessingProgress01
        {
            get
            {
                if (!IsProcessing)
                    return 0f;
                if (UsesOnlineProduction)
                    return DLWOnlineIceProductionRuntime.ProcessingProgress01;
                long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                return Mathf.Clamp01(1f - (State.processingEndsUnix - now) /
                    (float)ProcessingSecondsForRaw(State.processingRawResourceId));
            }
        }

        internal float ShipmentRouteProgress01
        {
            get
            {
                if (!IsShipmentCrossingLocations || ShipmentRouteStage == DLWIceShipmentRouteStage.ReturnIceReservoir31)
                    return 0f;
                long duration = Math.Max(1L, State.shipmentRouteEndsUnix - State.shipmentRouteStartedUnix);
                long elapsed = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - State.shipmentRouteStartedUnix;
                return Mathf.Clamp01(elapsed / (float)duration);
            }
        }

        internal bool TryCreateShipment(int carrierShipId)
        {
            if (HasPendingShipment)
                return State.pendingCarrierShipId == carrierShipId;
            if (carrierShipId <= 0)
                return false;
            int totalAvailable = OutputTotal;
            if (totalAvailable < ShipmentThreshold)
                return false;

            int stack = DLWSalvageInventoryState.StackCapacity;
            int remaining = ShipmentCapacity;
            int[] amounts = { State.purifiedWater, State.fuelGasConcentrate, State.ammoniaRefrigerant };
            int[] shipment = new int[3];
            bool added;
            do
            {
                added = false;
                for (int i = 0; i < amounts.Length && remaining > 0; i++)
                {
                    if (amounts[i] <= 0)
                        continue;
                    int value = Mathf.Min(amounts[i], Mathf.Min(stack, remaining));
                    amounts[i] -= value;
                    shipment[i] += value;
                    remaining -= value;
                    added = true;
                }
            } while (added && remaining > 0);

            State.purifiedWater -= shipment[0];
            State.fuelGasConcentrate -= shipment[1];
            State.ammoniaRefrigerant -= shipment[2];
            State.pendingPurifiedWater = shipment[0];
            State.pendingFuelGasConcentrate = shipment[1];
            State.pendingAmmoniaRefrigerant = shipment[2];
            State.pendingCompressedOxygen = 0;
            State.nextShipmentSequence++;
            State.pendingShipmentId = "ice-reservoir-" + State.nextShipmentSequence + "-" +
                DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            State.pendingCarrierShipId = carrierShipId;
            State.shipmentRouteStage = (int)DLWIceShipmentRouteStage.None;
            State.shipmentRouteStartedUnix = 0L;
            State.shipmentRouteEndsUnix = 0L;
            Commit();
            return true;
        }

        internal bool BeginCrossSceneShipmentRoute(int carrierShipId)
        {
            if (!HasPendingShipment || State.pendingCarrierShipId != carrierShipId ||
                ShipmentRouteStage != DLWIceShipmentRouteStage.None)
                return false;
            SetShipmentRouteStage(DLWIceShipmentRouteStage.OutboundNorthGate15C,
                DateTimeOffset.UtcNow.ToUnixTimeSeconds(), NorthGateTransitSeconds);
            return true;
        }

        internal void CompleteShipmentReturn(int carrierShipId)
        {
            if (State.pendingCarrierShipId != carrierShipId ||
                ShipmentRouteStage != DLWIceShipmentRouteStage.ReturnIceReservoir31)
                return;
            State.pendingShipmentId = string.Empty;
            State.pendingCarrierShipId = 0;
            State.pendingPurifiedWater = 0;
            State.pendingFuelGasConcentrate = 0;
            State.pendingAmmoniaRefrigerant = 0;
            State.pendingCompressedOxygen = 0;
            State.shipmentRouteStage = (int)DLWIceShipmentRouteStage.None;
            State.shipmentRouteStartedUnix = 0L;
            State.shipmentRouteEndsUnix = 0L;
            Commit();
        }

        private void AdvanceShipmentRoute(long now)
        {
            int safety = 0;
            while (IsShipmentCrossingLocations &&
                ShipmentRouteStage != DLWIceShipmentRouteStage.ReturnIceReservoir31 &&
                now >= State.shipmentRouteEndsUnix && safety++ < 12)
            {
                long nextStart = State.shipmentRouteEndsUnix > 0L ? State.shipmentRouteEndsUnix : now;
                switch (ShipmentRouteStage)
                {
                    case DLWIceShipmentRouteStage.OutboundNorthGate15C:
                        SetShipmentRouteStage(DLWIceShipmentRouteStage.Teleport15CTo24P,
                            nextStart, TeleportTransitSeconds); break;
                    case DLWIceShipmentRouteStage.Teleport15CTo24P:
                        SetShipmentRouteStage(DLWIceShipmentRouteStage.OutboundCraftsmen11,
                            nextStart, CraftsmenTransitSeconds); break;
                    case DLWIceShipmentRouteStage.OutboundCraftsmen11:
                        SetShipmentRouteStage(DLWIceShipmentRouteStage.DeliveringWaterStorage3,
                            nextStart, StorageApproachSeconds); break;
                    case DLWIceShipmentRouteStage.DeliveringWaterStorage3:
                        SetShipmentRouteStage(DLWIceShipmentRouteStage.UnloadingWaterStorage3,
                            nextStart, StorageUnloadingSeconds); break;
                    case DLWIceShipmentRouteStage.UnloadingWaterStorage3:
                        if (!DeliverPendingShipment())
                        {
                            SetShipmentRouteStage(DLWIceShipmentRouteStage.UnloadingWaterStorage3, now, 5);
                            return;
                        }
                        SetShipmentRouteStage(DLWIceShipmentRouteStage.LeavingWaterStorage3,
                            nextStart, StorageApproachSeconds); break;
                    case DLWIceShipmentRouteStage.LeavingWaterStorage3:
                        SetShipmentRouteStage(DLWIceShipmentRouteStage.ReturnCraftsmen11,
                            nextStart, CraftsmenTransitSeconds); break;
                    case DLWIceShipmentRouteStage.ReturnCraftsmen11:
                        SetShipmentRouteStage(DLWIceShipmentRouteStage.ReturnTeleport24PTo15C,
                            nextStart, TeleportTransitSeconds); break;
                    case DLWIceShipmentRouteStage.ReturnTeleport24PTo15C:
                        SetShipmentRouteStage(DLWIceShipmentRouteStage.ReturnNorthGate15C,
                            nextStart, NorthGateTransitSeconds); break;
                    case DLWIceShipmentRouteStage.ReturnNorthGate15C:
                        SetShipmentRouteStage(DLWIceShipmentRouteStage.ReturnIceReservoir31,
                            nextStart, 0); break;
                    default:
                        return;
                }
            }
        }

        private bool DeliverPendingShipment()
        {
            if (!HasPendingShipment)
                return true;
            using (DLWImperialStorageService storage = new DLWImperialStorageService())
            {
                if (!DeliverItem(storage, DLWSalvageInventoryState.PurifiedTechnicalWaterResourceId,
                        State.pendingPurifiedWater, "water")) return false;
                if (!DeliverItem(storage, DLWSalvageInventoryState.FuelGasConcentrateResourceId,
                        State.pendingFuelGasConcentrate, "fuel-gas")) return false;
                if (!DeliverItem(storage, DLWSalvageInventoryState.AmmoniaRefrigerantResourceId,
                        State.pendingAmmoniaRefrigerant, "refrigerant")) return false;
                if (!DeliverItem(storage, DLWSalvageInventoryState.CompressedOxygenResourceId,
                        State.pendingCompressedOxygen, "oxygen")) return false;
            }
            State.pendingPurifiedWater = 0;
            State.pendingFuelGasConcentrate = 0;
            State.pendingAmmoniaRefrigerant = 0;
            State.pendingCompressedOxygen = 0;
            Commit();
            return true;
        }

        private bool DeliverItem(DLWImperialStorageService storage, string resourceId, int amount, string suffix)
        {
            if (amount <= 0)
                return true;
            DLWStorageTransactionResult result = storage.ReceiveIceReservoirShipment(
                State.pendingShipmentId + "-" + suffix, resourceId, amount);
            return result.Code == DLWStorageResultCode.Success ||
                result.Code == DLWStorageResultCode.DuplicateOperation;
        }

        private void SetShipmentRouteStage(DLWIceShipmentRouteStage stage, long startUnix, int durationSeconds)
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
                case DLWSalvageInventoryState.WaterIceResourceId:
                    State.rawWaterIce = Mathf.Clamp(State.rawWaterIce + amount, 0, InputCapacityPerResource); break;
                case DLWSalvageInventoryState.GasClathrateIceResourceId:
                    State.rawClathrateIce = Mathf.Clamp(State.rawClathrateIce + amount, 0, InputCapacityPerResource); break;
                case DLWSalvageInventoryState.AmmoniaCryoIceResourceId:
                    State.rawAmmoniaIce = Mathf.Clamp(State.rawAmmoniaIce + amount, 0, InputCapacityPerResource); break;
            }
        }

        private void AddOutput(string resourceId, int amount)
        {
            switch (Normalize(resourceId))
            {
                case DLWSalvageInventoryState.PurifiedTechnicalWaterResourceId:
                    State.purifiedWater = Mathf.Clamp(State.purifiedWater + amount, 0, OutputCapacityPerResource); break;
                case DLWSalvageInventoryState.FuelGasConcentrateResourceId:
                    State.fuelGasConcentrate = Mathf.Clamp(State.fuelGasConcentrate + amount, 0, OutputCapacityPerResource); break;
                case DLWSalvageInventoryState.AmmoniaRefrigerantResourceId:
                    State.ammoniaRefrigerant = Mathf.Clamp(State.ammoniaRefrigerant + amount, 0, OutputCapacityPerResource); break;
                case DLWSalvageInventoryState.CompressedOxygenResourceId:
                    State.compressedOxygen = Mathf.Clamp(State.compressedOxygen + amount, 0, OutputCapacityPerResource); break;
            }
        }

        private bool CanStoreBatchForRaw(string rawResourceId) =>
            GetOutput(OutputForRaw(rawResourceId)) + BatchOutputForRaw(rawResourceId) <= OutputCapacityPerResource;

        internal static int BatchInputForRaw(string rawResourceId) =>
            Normalize(rawResourceId) == DLWSalvageInventoryState.GasClathrateIceResourceId
                ? FuelBatchInputAmount : BatchInputAmount;

        internal static int BatchOutputForRaw(string rawResourceId) =>
            Normalize(rawResourceId) == DLWSalvageInventoryState.GasClathrateIceResourceId
                ? FuelBatchOutputAmount : BatchOutputAmount;

        internal static int ProcessingSecondsForRaw(string rawResourceId) =>
            Normalize(rawResourceId) == DLWSalvageInventoryState.GasClathrateIceResourceId
                ? FuelProcessingSeconds : ProcessingSeconds;

        private static bool IsRaw(string resourceId) => resourceId == DLWSalvageInventoryState.WaterIceResourceId ||
            resourceId == DLWSalvageInventoryState.GasClathrateIceResourceId ||
            resourceId == DLWSalvageInventoryState.AmmoniaCryoIceResourceId;

        internal static string OutputForRaw(string rawResourceId)
        {
            switch (Normalize(rawResourceId))
            {
                case DLWSalvageInventoryState.WaterIceResourceId:
                    return DLWSalvageInventoryState.PurifiedTechnicalWaterResourceId;
                case DLWSalvageInventoryState.GasClathrateIceResourceId:
                    return DLWSalvageInventoryState.FuelGasConcentrateResourceId;
                case DLWSalvageInventoryState.AmmoniaCryoIceResourceId:
                    return DLWSalvageInventoryState.AmmoniaRefrigerantResourceId;
                default:
                    return string.Empty;
            }
        }

        internal static string RouteDisplayName(DLWIceShipmentRouteStage stage)
        {
            switch (stage)
            {
                case DLWIceShipmentRouteStage.OutboundNorthGate15C: return "31 → " + DynastyOrbitCatalog.NorthGateDisplayName;
                case DLWIceShipmentRouteStage.Teleport15CTo24P: return "ТЕЛЕПОРТ " + DynastyOrbitCatalog.NorthGateDisplayName + " → " + DynastyOrbitCatalog.RightGuardDisplayName;
                case DLWIceShipmentRouteStage.OutboundCraftsmen11: return DynastyOrbitCatalog.RightGuardDisplayName + " → 11";
                case DLWIceShipmentRouteStage.DeliveringWaterStorage3: return "11 → ВОДНОЕ ХРАНИЛИЩЕ 3";
                case DLWIceShipmentRouteStage.UnloadingWaterStorage3: return "РАЗГРУЗКА В ВОДНЫЙ РЕЗЕРВ 3";
                case DLWIceShipmentRouteStage.LeavingWaterStorage3: return "ВОДНОЕ ХРАНИЛИЩЕ 3 → 11";
                case DLWIceShipmentRouteStage.ReturnCraftsmen11: return "11 → " + DynastyOrbitCatalog.RightGuardDisplayName;
                case DLWIceShipmentRouteStage.ReturnTeleport24PTo15C: return "ТЕЛЕПОРТ " + DynastyOrbitCatalog.RightGuardDisplayName + " → " + DynastyOrbitCatalog.NorthGateDisplayName;
                case DLWIceShipmentRouteStage.ReturnNorthGate15C: return DynastyOrbitCatalog.NorthGateDisplayName + " → 31";
                case DLWIceShipmentRouteStage.ReturnIceReservoir31: return "ПРИБЫТИЕ В БЕЛОЕ БЕЗМОЛВИЕ";
                default: return "ОЖИДАНИЕ ГРУЗА";
            }
        }

        private void Commit()
        {
            State.revision++;
            State.EnsureValid();
            persistence.Save(State);
            Changed?.Invoke();
        }

        private static string Normalize(string value) => string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Trim().ToLowerInvariant();
    }
}
