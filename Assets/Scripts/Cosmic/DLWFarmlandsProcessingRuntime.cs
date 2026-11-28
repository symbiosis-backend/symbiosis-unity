using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal static class DLWFarmlandsStationResolver
    {
        private const string ProcessorName = "FarmlandsStation_04_ArchiveProcessor";

        internal static RectTransform FindProcessor(RectTransform worldRoot)
        {
            if (worldRoot == null)
                return null;
            Transform structures = worldRoot.Find("LocationStructures");
            if (structures == null)
                return null;
            Transform exact = structures.Find(ProcessorName);
            if (exact != null)
                return exact as RectTransform;
            for (int i = 0; i < structures.childCount; i++)
            {
                Transform child = structures.GetChild(i);
                if (child.name.StartsWith(ProcessorName, StringComparison.Ordinal))
                    return child as RectTransform;
            }
            return null;
        }
    }

    internal enum DLWFarmlandsShipmentRouteStage
    {
        None = 0,
        FarmlandsToLeftGuard = 1,
        LeftGuardTeleport = 2,
        RightGuardToCraftsmen = 3,
        CraftsmenToStorage = 4,
        DeliveringAgriculturalStorage = 5,
        StorageToCraftsmen = 6,
        CraftsmenToRightGuard = 7,
        RightGuardTeleport = 8,
        LeftGuardToFarmlands = 9,
        ReturnFarmlands = 10
    }

    [Serializable]
    internal sealed class DLWFarmlandsProcessorState
    {
        public int version = 1;
        public long revision;
        public int cropBiomass;
        public int medicinalBiomass;
        public int technicalBiomass;
        public int food;
        public int medicinalConcentrate;
        public int plantFiber;
        public string processingResourceId;
        public long processingEndsUnix;
        public int nextRecipeIndex;
        public string pendingShipmentId;
        public int pendingFood;
        public int pendingMedicinalConcentrate;
        public int pendingPlantFiber;
        public int nextShipmentSequence;
        public int shipmentRouteStage;
        public long shipmentRouteStartedUnix;
        public long shipmentRouteEndsUnix;
        public bool shipmentObservedAtStorage;
        public long lastDeliveryUnix;

        internal void EnsureValid()
        {
            version = Mathf.Max(1, version);
            revision = Math.Max(0L, revision);
            cropBiomass = Mathf.Clamp(cropBiomass, 0, DLWFarmlandsProcessingService.InputCapacityPerResource);
            medicinalBiomass = Mathf.Clamp(medicinalBiomass, 0, DLWFarmlandsProcessingService.InputCapacityPerResource);
            technicalBiomass = Mathf.Clamp(technicalBiomass, 0, DLWFarmlandsProcessingService.InputCapacityPerResource);
            food = Mathf.Clamp(food, 0, DLWFarmlandsProcessingService.OutputCapacityPerResource);
            medicinalConcentrate = Mathf.Clamp(medicinalConcentrate, 0, DLWFarmlandsProcessingService.OutputCapacityPerResource);
            plantFiber = Mathf.Clamp(plantFiber, 0, DLWFarmlandsProcessingService.OutputCapacityPerResource);
            processingResourceId = DLWFarmlandsProcessingService.NormalizeRaw(processingResourceId);
            processingEndsUnix = string.IsNullOrEmpty(processingResourceId) ? 0L : Math.Max(0L, processingEndsUnix);
            nextRecipeIndex = Mathf.Abs(nextRecipeIndex) % 3;
            pendingShipmentId = string.IsNullOrWhiteSpace(pendingShipmentId) ? string.Empty : pendingShipmentId.Trim();
            pendingFood = Mathf.Max(0, pendingFood);
            pendingMedicinalConcentrate = Mathf.Max(0, pendingMedicinalConcentrate);
            pendingPlantFiber = Mathf.Max(0, pendingPlantFiber);
            nextShipmentSequence = Mathf.Max(0, nextShipmentSequence);
            shipmentRouteStage = Mathf.Clamp(shipmentRouteStage, 0, (int)DLWFarmlandsShipmentRouteStage.ReturnFarmlands);
            shipmentRouteStartedUnix = Math.Max(0L, shipmentRouteStartedUnix);
            shipmentRouteEndsUnix = Math.Max(shipmentRouteStartedUnix, shipmentRouteEndsUnix);
            lastDeliveryUnix = Math.Max(0L, lastDeliveryUnix);
            if (string.IsNullOrEmpty(pendingShipmentId))
            {
                pendingFood = 0;
                pendingMedicinalConcentrate = 0;
                pendingPlantFiber = 0;
                shipmentRouteStage = 0;
                shipmentRouteStartedUnix = 0L;
                shipmentRouteEndsUnix = 0L;
                shipmentObservedAtStorage = false;
            }
        }
    }

    internal sealed class DLWLocalFarmlandsProcessorPersistence
    {
        private const string StorageKey = "DynastyLegacy.Farmlands.Processor.v1";

        internal DLWFarmlandsProcessorState Load()
        {
            string json = PlayerPrefs.GetString(ClientProfileScope.AppendToKey(StorageKey), string.Empty);
            DLWFarmlandsProcessorState state = string.IsNullOrWhiteSpace(json)
                ? null
                : JsonUtility.FromJson<DLWFarmlandsProcessorState>(json);
            state ??= new DLWFarmlandsProcessorState();
            state.EnsureValid();
            return state;
        }

        internal void Save(DLWFarmlandsProcessorState state)
        {
            if (state == null)
                return;
            state.EnsureValid();
            PlayerPrefs.SetString(ClientProfileScope.AppendToKey(StorageKey), JsonUtility.ToJson(state));
            PlayerPrefs.Save();
        }
    }

    internal sealed class DLWFarmlandsProcessingService
    {
        internal const int InputCapacityPerResource = 300;
        internal const int OutputCapacityPerResource = 500;
        internal const int BatchInputAmount = 20;
        internal const int BatchOutputAmount = 16;
        internal const int ProcessingSeconds = 12;
        internal const int ShipmentThreshold = 60;
        internal const int ShipmentCapacity = 180;
        internal const int StorageApproachSeconds = 28;
        internal const int StorageObservationWindowSeconds = 180;

        internal static readonly string[] RawResourceIds =
        {
            DLWSalvageInventoryState.CropBiomassResourceId,
            DLWSalvageInventoryState.MedicinalBiomassResourceId,
            DLWSalvageInventoryState.TechnicalBiomassResourceId
        };

        internal static readonly string[] OutputResourceIds =
        {
            DLWSalvageInventoryState.FoodResourceId,
            DLWSalvageInventoryState.MedicinalConcentrateResourceId,
            DLWSalvageInventoryState.PlantFiberResourceId
        };

        private readonly DLWLocalFarmlandsProcessorPersistence persistence;
        internal event Action Changed;
        internal DLWFarmlandsProcessorState State { get; }
        private static bool UsesOnlineProduction => DLWOnlineWorldRuntime.CanUseServerWorld &&
            DLWOnlineAgriculturalProductionRuntime.HasServerState;
        private static bool UsesOnlineCargo => DLWOnlineWorldRuntime.CanUseServerWorld &&
            DLWOnlineAgriculturalCargoRuntime.HasServerState;
        internal bool IsProcessing => UsesOnlineProduction
            ? !string.IsNullOrEmpty(DLWOnlineAgriculturalProductionRuntime.ProcessingResourceId)
            : !string.IsNullOrEmpty(State.processingResourceId);
        internal bool HasPendingShipment => UsesOnlineCargo
            ? DLWOnlineAgriculturalCargoRuntime.RouteStage != "waiting_farmlands"
            : !string.IsNullOrEmpty(State.pendingShipmentId);
        internal string CurrentProcessingResourceId => UsesOnlineProduction
            ? DLWOnlineAgriculturalProductionRuntime.ProcessingResourceId
            : State.processingResourceId;
        internal DLWFarmlandsShipmentRouteStage ShipmentRouteStage => UsesOnlineCargo
            ? MapOnlineRouteStage(DLWOnlineAgriculturalCargoRuntime.RouteStage)
            : (DLWFarmlandsShipmentRouteStage)State.shipmentRouteStage;
        internal int PendingShipmentTotal => UsesOnlineCargo
            ? DLWOnlineAgriculturalCargoRuntime.CargoTotal
            : State.pendingFood + State.pendingMedicinalConcentrate + State.pendingPlantFiber;

        internal DLWFarmlandsProcessingService()
        {
            persistence = new DLWLocalFarmlandsProcessorPersistence();
            State = persistence.Load();
            Tick();
        }

        internal int GetInput(string resourceId)
        {
            if (UsesOnlineProduction)
            {
                switch (NormalizeRaw(resourceId))
                {
                    case DLWSalvageInventoryState.CropBiomassResourceId:
                        return DLWOnlineAgriculturalProductionRuntime.CropBiomass;
                    case DLWSalvageInventoryState.MedicinalBiomassResourceId:
                        return DLWOnlineAgriculturalProductionRuntime.MedicinalBiomass;
                    case DLWSalvageInventoryState.TechnicalBiomassResourceId:
                        return DLWOnlineAgriculturalProductionRuntime.TechnicalBiomass;
                }
            }
            switch (NormalizeRaw(resourceId))
            {
                case DLWSalvageInventoryState.CropBiomassResourceId: return State.cropBiomass;
                case DLWSalvageInventoryState.MedicinalBiomassResourceId: return State.medicinalBiomass;
                case DLWSalvageInventoryState.TechnicalBiomassResourceId: return State.technicalBiomass;
                default: return 0;
            }
        }

        internal int GetOutput(string resourceId)
        {
            string normalized = Normalize(resourceId);
            if (UsesOnlineProduction)
            {
                if (normalized == DLWSalvageInventoryState.FoodResourceId)
                    return DLWOnlineAgriculturalProductionRuntime.Food;
                if (normalized == DLWSalvageInventoryState.MedicinalConcentrateResourceId)
                    return DLWOnlineAgriculturalProductionRuntime.MedicinalConcentrate;
                if (normalized == DLWSalvageInventoryState.PlantFiberResourceId)
                    return DLWOnlineAgriculturalProductionRuntime.PlantFiber;
            }
            if (normalized == DLWSalvageInventoryState.FoodResourceId) return State.food;
            if (normalized == DLWSalvageInventoryState.MedicinalConcentrateResourceId) return State.medicinalConcentrate;
            if (normalized == DLWSalvageInventoryState.PlantFiberResourceId) return State.plantFiber;
            return 0;
        }

        internal int DepositAllFromCapsule(DLWSalvageInventoryState cargo)
        {
            if (UsesOnlineProduction)
                return 0;
            if (cargo == null)
                return 0;
            int deliveredTotal = 0;
            for (int i = 0; i < RawResourceIds.Length; i++)
            {
                string resourceId = RawResourceIds[i];
                int accepted = Mathf.Min(cargo.GetResourceTotal(resourceId),
                    InputCapacityPerResource - GetInput(resourceId));
                if (accepted <= 0 || !cargo.TryConsumeResource(resourceId, accepted))
                    continue;
                AddInput(resourceId, accepted);
                deliveredTotal += accepted;
            }
            if (deliveredTotal > 0)
            {
                Commit();
                Tick();
            }
            return deliveredTotal;
        }

        internal int WithdrawAllToCapsule(DLWSalvageInventoryState cargo)
        {
            if (UsesOnlineProduction)
                return 0;
            if (cargo == null)
                return 0;
            int takenTotal = 0;
            for (int i = 0; i < OutputResourceIds.Length; i++)
            {
                string resourceId = OutputResourceIds[i];
                int available = GetOutput(resourceId);
                int acceptable = cargo.GetAcceptableAmount(resourceId, available);
                if (acceptable <= 0)
                    continue;
                int added = cargo.AddResource(resourceId, acceptable);
                if (added <= 0)
                    continue;
                AddOutput(resourceId, -added);
                takenTotal += added;
            }
            if (takenTotal > 0)
                Commit();
            return takenTotal;
        }

        internal void Tick()
        {
            if (UsesOnlineProduction || UsesOnlineCargo)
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

        internal float ProcessingProgress01
        {
            get
            {
                if (!IsProcessing)
                    return 0f;
                if (UsesOnlineProduction)
                    return DLWOnlineAgriculturalProductionRuntime.ProcessingProgress01;
                long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                return Mathf.Clamp01(1f - (State.processingEndsUnix - now) / (float)ProcessingSeconds);
            }
        }

        internal float ShipmentProgress01
        {
            get
            {
                if (!HasPendingShipment)
                    return 0f;
                if (UsesOnlineCargo)
                    return DLWOnlineAgriculturalCargoRuntime.Progress01;
                long duration = Math.Max(1L, State.shipmentRouteEndsUnix - State.shipmentRouteStartedUnix);
                return Mathf.Clamp01((DateTimeOffset.UtcNow.ToUnixTimeSeconds() - State.shipmentRouteStartedUnix) /
                    (float)duration);
            }
        }

        internal bool HasRawCargo(DLWSalvageInventoryState cargo)
        {
            if (cargo == null)
                return false;
            for (int i = 0; i < RawResourceIds.Length; i++)
                if (cargo.GetResourceTotal(RawResourceIds[i]) > 0 && GetInput(RawResourceIds[i]) < InputCapacityPerResource)
                    return true;
            return false;
        }

        internal bool HasOutputForCapsule(DLWSalvageInventoryState cargo)
        {
            if (cargo == null)
                return false;
            for (int i = 0; i < OutputResourceIds.Length; i++)
                if (GetOutput(OutputResourceIds[i]) > 0 && cargo.GetAcceptableAmount(OutputResourceIds[i], 1) > 0)
                    return true;
            return false;
        }

        private void TryCreateShipment(long now)
        {
            int total = State.food + State.medicinalConcentrate + State.plantFiber;
            if (total < ShipmentThreshold)
                return;
            int remaining = ShipmentCapacity;
            int food = Mathf.Min(State.food, remaining);
            remaining -= food;
            int medicine = Mathf.Min(State.medicinalConcentrate, remaining);
            remaining -= medicine;
            int fiber = Mathf.Min(State.plantFiber, remaining);
            if (food + medicine + fiber < ShipmentThreshold)
                return;
            State.food -= food;
            State.medicinalConcentrate -= medicine;
            State.plantFiber -= fiber;
            State.pendingFood = food;
            State.pendingMedicinalConcentrate = medicine;
            State.pendingPlantFiber = fiber;
            State.nextShipmentSequence++;
            State.pendingShipmentId = "farmlands-33-" + State.nextShipmentSequence + "-" + now;
            State.shipmentObservedAtStorage = false;
            SetRouteStage(DLWFarmlandsShipmentRouteStage.FarmlandsToLeftGuard, now, 34, false);
            Commit();
        }

        internal void ObserveStorageArrival()
        {
            if (UsesOnlineCargo)
                return;
            if (!HasPendingShipment || ShipmentRouteStage != DLWFarmlandsShipmentRouteStage.DeliveringAgriculturalStorage ||
                State.shipmentObservedAtStorage)
                return;
            State.shipmentObservedAtStorage = true;
            SetRouteStage(DLWFarmlandsShipmentRouteStage.DeliveringAgriculturalStorage,
                DateTimeOffset.UtcNow.ToUnixTimeSeconds(), StorageApproachSeconds);
        }

        private void AdvanceShipmentRoute(long now)
        {
            int safety = 0;
            while (HasPendingShipment && now >= State.shipmentRouteEndsUnix && safety++ < 12)
            {
                long nextStart = State.shipmentRouteEndsUnix > 0L ? State.shipmentRouteEndsUnix : now;
                switch (ShipmentRouteStage)
                {
                    case DLWFarmlandsShipmentRouteStage.FarmlandsToLeftGuard:
                        SetRouteStage(DLWFarmlandsShipmentRouteStage.LeftGuardTeleport, nextStart, 18); break;
                    case DLWFarmlandsShipmentRouteStage.LeftGuardTeleport:
                        SetRouteStage(DLWFarmlandsShipmentRouteStage.RightGuardToCraftsmen, nextStart, 42); break;
                    case DLWFarmlandsShipmentRouteStage.RightGuardToCraftsmen:
                        SetRouteStage(DLWFarmlandsShipmentRouteStage.CraftsmenToStorage, nextStart, 34); break;
                    case DLWFarmlandsShipmentRouteStage.CraftsmenToStorage:
                        State.shipmentObservedAtStorage = false;
                        SetRouteStage(DLWFarmlandsShipmentRouteStage.DeliveringAgriculturalStorage,
                            nextStart, StorageApproachSeconds); break;
                    case DLWFarmlandsShipmentRouteStage.DeliveringAgriculturalStorage:
                        bool storageSceneActive = SceneManager.GetActiveScene().name ==
                            DynastyDistrictCatalog.ImperialStorageScene;
                        if (!State.shipmentObservedAtStorage && (storageSceneActive ||
                            now < State.shipmentRouteStartedUnix + StorageObservationWindowSeconds))
                        {
                            // Оставляем конвой на подлёте к сектору 3, чтобы игрок действительно увидел
                            // прибытие. После трёх минут поставка всё равно завершается автономно.
                            State.shipmentRouteEndsUnix = now + 5;
                            Commit();
                            return;
                        }
                        if (!DeliverShipment())
                        {
                            SetRouteStage(DLWFarmlandsShipmentRouteStage.DeliveringAgriculturalStorage, now, 5);
                            return;
                        }
                        State.lastDeliveryUnix = now;
                        SetRouteStage(DLWFarmlandsShipmentRouteStage.StorageToCraftsmen, nextStart, 18); break;
                    case DLWFarmlandsShipmentRouteStage.StorageToCraftsmen:
                        SetRouteStage(DLWFarmlandsShipmentRouteStage.CraftsmenToRightGuard, nextStart, 34); break;
                    case DLWFarmlandsShipmentRouteStage.CraftsmenToRightGuard:
                        SetRouteStage(DLWFarmlandsShipmentRouteStage.RightGuardTeleport, nextStart, 18); break;
                    case DLWFarmlandsShipmentRouteStage.RightGuardTeleport:
                        SetRouteStage(DLWFarmlandsShipmentRouteStage.LeftGuardToFarmlands, nextStart, 42); break;
                    case DLWFarmlandsShipmentRouteStage.LeftGuardToFarmlands:
                        SetRouteStage(DLWFarmlandsShipmentRouteStage.ReturnFarmlands, nextStart, 20); break;
                    case DLWFarmlandsShipmentRouteStage.ReturnFarmlands:
                        ClearShipment();
                        return;
                    default:
                        ClearShipment();
                        return;
                }
            }
        }

        private bool DeliverShipment()
        {
            using (DLWImperialStorageService storage = new DLWImperialStorageService())
            {
                if (!DeliverShipmentItem(storage, DLWSalvageInventoryState.FoodResourceId, State.pendingFood, "food"))
                    return false;
                if (!DeliverShipmentItem(storage, DLWSalvageInventoryState.MedicinalConcentrateResourceId,
                        State.pendingMedicinalConcentrate, "medicine"))
                    return false;
                if (!DeliverShipmentItem(storage, DLWSalvageInventoryState.PlantFiberResourceId,
                        State.pendingPlantFiber, "fiber"))
                    return false;
            }
            State.pendingFood = 0;
            State.pendingMedicinalConcentrate = 0;
            State.pendingPlantFiber = 0;
            Commit();
            return true;
        }

        private bool DeliverShipmentItem(DLWImperialStorageService storage, string resourceId, int amount, string suffix)
        {
            if (amount <= 0)
                return true;
            DLWStorageTransactionResult result = storage.ReceiveFarmlandsShipment(
                State.pendingShipmentId + "-" + suffix, resourceId, amount);
            return result.Code == DLWStorageResultCode.Success || result.Code == DLWStorageResultCode.DuplicateOperation;
        }

        private void SetRouteStage(DLWFarmlandsShipmentRouteStage stage, long startUnix, int durationSeconds,
            bool commit = true)
        {
            State.shipmentRouteStage = (int)stage;
            State.shipmentRouteStartedUnix = Math.Max(0L, startUnix);
            State.shipmentRouteEndsUnix = State.shipmentRouteStartedUnix + Mathf.Max(0, durationSeconds);
            if (commit)
                Commit();
        }

        private void ClearShipment()
        {
            State.pendingShipmentId = string.Empty;
            State.pendingFood = 0;
            State.pendingMedicinalConcentrate = 0;
            State.pendingPlantFiber = 0;
            State.shipmentRouteStage = 0;
            State.shipmentRouteStartedUnix = 0L;
            State.shipmentRouteEndsUnix = 0L;
            State.shipmentObservedAtStorage = false;
            Commit();
        }

        private void AddInput(string resourceId, int amount)
        {
            switch (NormalizeRaw(resourceId))
            {
                case DLWSalvageInventoryState.CropBiomassResourceId:
                    State.cropBiomass = Mathf.Clamp(State.cropBiomass + amount, 0, InputCapacityPerResource); break;
                case DLWSalvageInventoryState.MedicinalBiomassResourceId:
                    State.medicinalBiomass = Mathf.Clamp(State.medicinalBiomass + amount, 0, InputCapacityPerResource); break;
                case DLWSalvageInventoryState.TechnicalBiomassResourceId:
                    State.technicalBiomass = Mathf.Clamp(State.technicalBiomass + amount, 0, InputCapacityPerResource); break;
            }
        }

        private void AddOutput(string resourceId, int amount)
        {
            string normalized = Normalize(resourceId);
            if (normalized == DLWSalvageInventoryState.FoodResourceId)
                State.food = Mathf.Clamp(State.food + amount, 0, OutputCapacityPerResource);
            else if (normalized == DLWSalvageInventoryState.MedicinalConcentrateResourceId)
                State.medicinalConcentrate = Mathf.Clamp(State.medicinalConcentrate + amount, 0, OutputCapacityPerResource);
            else if (normalized == DLWSalvageInventoryState.PlantFiberResourceId)
                State.plantFiber = Mathf.Clamp(State.plantFiber + amount, 0, OutputCapacityPerResource);
        }

        private bool CanStoreBatchForRaw(string rawResourceId) =>
            GetOutput(OutputForRaw(rawResourceId)) + BatchOutputAmount <= OutputCapacityPerResource;

        private void Commit()
        {
            State.revision++;
            persistence.Save(State);
            Changed?.Invoke();
        }

        internal static string NormalizeRaw(string resourceId)
        {
            string normalized = Normalize(resourceId);
            for (int i = 0; i < RawResourceIds.Length; i++)
                if (normalized == RawResourceIds[i])
                    return normalized;
            return string.Empty;
        }

        internal static string OutputForRaw(string rawResourceId)
        {
            string normalized = NormalizeRaw(rawResourceId);
            if (normalized == DLWSalvageInventoryState.CropBiomassResourceId)
                return DLWSalvageInventoryState.FoodResourceId;
            if (normalized == DLWSalvageInventoryState.MedicinalBiomassResourceId)
                return DLWSalvageInventoryState.MedicinalConcentrateResourceId;
            return DLWSalvageInventoryState.PlantFiberResourceId;
        }

        private static string Normalize(string resourceId) => string.IsNullOrWhiteSpace(resourceId)
            ? string.Empty
            : resourceId.Trim().ToLowerInvariant();

        private static DLWFarmlandsShipmentRouteStage MapOnlineRouteStage(string stage)
        {
            switch (stage)
            {
                case "loading_farmlands":
                case "outbound_farmlands_ring": return DLWFarmlandsShipmentRouteStage.FarmlandsToLeftGuard;
                case "arriving_left_guard_ring":
                case "left_guard_teleport_approach":
                case "teleport_left_to_right": return DLWFarmlandsShipmentRouteStage.LeftGuardTeleport;
                case "right_guard_teleport_exit":
                case "outbound_right_guard_ring":
                case "arriving_craftsmen_ring": return DLWFarmlandsShipmentRouteStage.RightGuardToCraftsmen;
                case "outbound_craftsmen_ring": return DLWFarmlandsShipmentRouteStage.CraftsmenToStorage;
                case "delivering_agricultural_storage":
                case "unloading_agricultural_storage": return DLWFarmlandsShipmentRouteStage.DeliveringAgriculturalStorage;
                case "leaving_storage_ring": return DLWFarmlandsShipmentRouteStage.StorageToCraftsmen;
                case "return_craftsmen_ring": return DLWFarmlandsShipmentRouteStage.CraftsmenToRightGuard;
                case "return_right_guard_ring":
                case "right_guard_teleport_approach":
                case "teleport_right_to_left": return DLWFarmlandsShipmentRouteStage.RightGuardTeleport;
                case "left_guard_teleport_exit":
                case "return_left_guard_ring": return DLWFarmlandsShipmentRouteStage.LeftGuardToFarmlands;
                case "return_farmlands_ring": return DLWFarmlandsShipmentRouteStage.ReturnFarmlands;
                default: return DLWFarmlandsShipmentRouteStage.None;
            }
        }
    }

    internal static class DLWFarmlandsProcessingRuntime
    {
        private static DLWFarmlandsProcessingService service;
        internal static DLWFarmlandsProcessingService Service => service ??= new DLWFarmlandsProcessingService();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (UnityEngine.Object.FindAnyObjectByType<DLWFarmlandsLogisticsHeartbeat>(FindObjectsInactive.Include) == null)
            {
                GameObject host = new GameObject("DLW_FarmlandsLogisticsHeartbeat");
                UnityEngine.Object.DontDestroyOnLoad(host);
                host.AddComponent<DLWFarmlandsLogisticsHeartbeat>();
            }
        }
    }

    internal sealed class DLWFarmlandsLogisticsHeartbeat : MonoBehaviour
    {
        private float nextTick;

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureSceneVisual(SceneManager.GetActiveScene());
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureSceneVisual(scene);
        }

        private static void EnsureSceneVisual(Scene scene)
        {
            bool supported = scene.name == "DLW_Farmlands" ||
                scene.name == DynastyDistrictCatalog.GateGuardScene ||
                scene.name == DynastyDistrictCatalog.CraftsmenDistrictScene ||
                scene.name == DynastyDistrictCatalog.ImperialStorageScene;
            if (!supported)
                return;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
                if (roots[i].GetComponentInChildren<DLWFarmlandsConvoySceneController>(true) != null)
                    return;
            GameObject host = new GameObject("DLW_FarmlandsConvoySceneRuntime");
            SceneManager.MoveGameObjectToScene(host, scene);
            host.AddComponent<DLWFarmlandsConvoySceneController>();
        }

        private void Update()
        {
            if (Time.unscaledTime < nextTick)
                return;
            nextTick = Time.unscaledTime + 0.5f;
            DLWFarmlandsProcessingRuntime.Service.Tick();
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWFarmlandsConvoySceneController : MonoBehaviour
    {
        private const string TransportSpritePath = "DynastyLegacy/dlw_agrarian_cargo_transport_v1";
        private readonly RectTransform[] ships = new RectTransform[1];
        private readonly DLWPatrolEngineTrailGraphic[] trails = new DLWPatrolEngineTrailGraphic[1];
        private RectTransform worldRoot;
        private RectTransform visualRoot;
        private TMP_Text routeLabel;
        private DLWFarmlandsShipmentRouteStage shownStage = DLWFarmlandsShipmentRouteStage.None;
        private string shownOnlineStage = string.Empty;
        private Vector2 pathStart;
        private Vector2 pathEnd;

        private IEnumerator Start()
        {
            for (int attempt = 0; attempt < 360; attempt++)
            {
                worldRoot = FindWorldRoot(gameObject.scene);
                if (worldRoot != null)
                    break;
                yield return null;
            }
        }

        private void Update()
        {
            if (worldRoot == null)
                return;
            DLWFarmlandsProcessingService service = DLWFarmlandsProcessingRuntime.Service;
            bool online = DLWOnlineWorldRuntime.CanUseServerWorld &&
                DLWOnlineAgriculturalCargoRuntime.HasServerState;
            if (online)
            {
                string onlineStage = DLWOnlineAgriculturalCargoRuntime.RouteStage;
                Vector2 onlineStart = Vector2.zero;
                Vector2 onlineEnd = Vector2.zero;
                bool onlineVisible = onlineStage != "waiting_farmlands" &&
                    SceneMatchesServerLocation(gameObject.scene, DLWOnlineAgriculturalCargoRuntime.LocationId) &&
                    TryResolveOnlinePath(gameObject.scene, onlineStage, worldRoot, out onlineStart, out onlineEnd);
                if (!onlineVisible)
                {
                    ClearVisual();
                    return;
                }
                if (visualRoot == null || shownOnlineStage != onlineStage)
                {
                    BuildVisual(service.ShipmentRouteStage, onlineStart, onlineEnd);
                    shownOnlineStage = onlineStage;
                }
                else
                {
                    pathStart = onlineStart;
                    pathEnd = onlineEnd;
                }
                RefreshOnlineVisual(onlineStage);
                return;
            }
            if (gameObject.scene.name == DynastyDistrictCatalog.ImperialStorageScene)
                service.ObserveStorageArrival();
            DLWFarmlandsShipmentRouteStage stage = service.ShipmentRouteStage;
            Vector2 start = Vector2.zero;
            Vector2 end = Vector2.zero;
            bool visible = service.HasPendingShipment && TryResolvePath(gameObject.scene, stage, worldRoot,
                out start, out end);
            if (!visible)
            {
                ClearVisual();
                return;
            }
            if (visualRoot == null || stage != shownStage)
                BuildVisual(stage, start, end);
            else
            {
                pathStart = start;
                pathEnd = end;
            }
            RefreshVisual(service);
        }

        private void BuildVisual(DLWFarmlandsShipmentRouteStage stage, Vector2 start, Vector2 end)
        {
            ClearVisual();
            Sprite sprite = global::DownloadedResources.Load<Sprite>(TransportSpritePath);
            if (sprite == null)
                return;
            shownStage = stage;
            pathStart = start;
            pathEnd = end;
            visualRoot = new GameObject("AgrarianLongRangeConvoy", typeof(RectTransform)).GetComponent<RectTransform>();
            visualRoot.SetParent(worldRoot, false);
            visualRoot.anchorMin = visualRoot.anchorMax = visualRoot.pivot = new Vector2(0.5f, 0.5f);
            visualRoot.sizeDelta = Vector2.zero;
            for (int i = 0; i < ships.Length; i++)
            {
                RectTransform ship = new GameObject("AgrarianHauler_" + (i + 1).ToString("00"),
                    typeof(RectTransform)).GetComponent<RectTransform>();
                ship.SetParent(visualRoot, false);
                ship.anchorMin = ship.anchorMax = ship.pivot = new Vector2(0.5f, 0.5f);
                ship.sizeDelta = new Vector2(155f, 235f);
                RectTransform trailRect = new GameObject("EngineTrail", typeof(RectTransform), typeof(CanvasRenderer),
                    typeof(DLWPatrolEngineTrailGraphic)).GetComponent<RectTransform>();
                trailRect.SetParent(ship, false);
                trailRect.anchorMin = trailRect.anchorMax = new Vector2(0.5f, 0f);
                trailRect.pivot = new Vector2(0.5f, 1f);
                trailRect.anchoredPosition = new Vector2(0f, 10f);
                trailRect.sizeDelta = new Vector2(30f, 110f);
                trails[i] = trailRect.GetComponent<DLWPatrolEngineTrailGraphic>();
                trails[i].raycastTarget = false;
                Image body = DLWMarketUi.CreateImage(ship, "TransportBody", Color.white);
                DLWMarketUi.Stretch(body.rectTransform, Vector2.zero, Vector2.zero);
                body.sprite = sprite;
                body.preserveAspect = true;
                body.raycastTarget = false;
                DLWImperialBiocargoV09Visual biocargoVisual =
                    DLWImperialBiocargoV09Visual.TryCreate(ship, body);
                if (biocargoVisual != null)
                    trails[i].enabled = false;
                DLWOrbitalObstacle obstacle = ship.gameObject.AddComponent<DLWOrbitalObstacle>();
                obstacle.Configure(Vector2.zero, new Vector2(48f, 76f));
                ship.gameObject.AddComponent<DLWFarmlandsConvoyCombatEntity>().Configure(90 + i, body, obstacle);
                ships[i] = ship;
            }
            routeLabel = DLWMarketUi.CreateText(worldRoot, "AgrarianConvoyRouteLabel", string.Empty, 13f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            routeLabel.rectTransform.anchorMin = routeLabel.rectTransform.anchorMax = routeLabel.rectTransform.pivot =
                new Vector2(0.5f, 0.5f);
            routeLabel.rectTransform.sizeDelta = new Vector2(700f, 42f);
            routeLabel.color = new Color(0.38f, 0.94f, 0.5f, 1f);
            visualRoot.SetAsLastSibling();
            DLWPlayerCapsuleController player = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (player != null)
            {
                player.RefreshObstacles();
                player.transform.SetAsLastSibling();
            }
        }

        private void RefreshVisual(DLWFarmlandsProcessingService service)
        {
            float t = Mathf.SmoothStep(0f, 1f, service.ShipmentProgress01);
            Vector2 direction = pathEnd - pathStart;
            Vector2 forward = direction.sqrMagnitude > 0.01f ? direction.normalized : Vector2.up;
            Vector2 side = new Vector2(-forward.y, forward.x);
            float heading = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg - 90f;
            bool unloading = service.ShipmentRouteStage == DLWFarmlandsShipmentRouteStage.DeliveringAgriculturalStorage;
            for (int i = 0; i < ships.Length; i++)
            {
                if (ships[i] == null)
                    continue;
                float longitudinalOffset = ships.Length == 1 ? 0f : (i - 0.5f) * 210f;
                float lateralOffset = ships.Length == 1 ? 0f : (i == 0 ? -1f : 1f) * 78f;
                ships[i].anchoredPosition = Vector2.Lerp(pathStart, pathEnd, t) +
                    forward * longitudinalOffset + side * lateralOffset;
                ships[i].localRotation = Quaternion.Euler(0f, 0f, heading);
                trails[i]?.SetThrust(unloading ? 0f : 0.72f);
            }
            if (routeLabel != null)
            {
                routeLabel.text = DLWFarmlandsProcessorController.RouteLabel(service.ShipmentRouteStage) +
                    (service.PendingShipmentTotal > 0
                        ? " · ГРУЗ " + service.PendingShipmentTotal
                        : " · ПОРОЖНИЙ ВОЗВРАТ");
                routeLabel.rectTransform.anchoredPosition = Vector2.Lerp(pathStart, pathEnd, t) + side * 230f;
            }
        }

        private void RefreshOnlineVisual(string routeStage)
        {
            float t = Mathf.SmoothStep(0f, 1f, DLWOnlineAgriculturalCargoRuntime.Progress01);
            Vector2 direction = pathEnd - pathStart;
            Vector2 forward = direction.sqrMagnitude > 0.01f ? direction.normalized : Vector2.up;
            Vector2 side = new Vector2(-forward.y, forward.x);
            float heading = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg - 90f;
            bool stopped = routeStage == "loading_farmlands" ||
                routeStage == "unloading_agricultural_storage" ||
                routeStage == "teleport_left_to_right" || routeStage == "teleport_right_to_left";
            for (int i = 0; i < ships.Length; i++)
            {
                if (ships[i] == null) continue;
                float longitudinalOffset = ships.Length == 1 ? 0f : (i - 0.5f) * 210f;
                float lateralOffset = ships.Length == 1 ? 0f : (i == 0 ? -1f : 1f) * 78f;
                ships[i].anchoredPosition = Vector2.Lerp(pathStart, pathEnd, t) +
                    forward * longitudinalOffset + side * lateralOffset;
                ships[i].localRotation = Quaternion.Euler(0f, 0f, heading);
                trails[i]?.SetThrust(stopped ? 0f : Mathf.SmoothStep(0.15f, 0.78f,
                    Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI)));
            }
            if (routeLabel != null)
            {
                int cargo = DLWOnlineAgriculturalCargoRuntime.CargoTotal;
                routeLabel.text = DLWFarmlandsProcessorController.RouteLabel(routeStage) +
                    (cargo > 0 ? " · ГРУЗ " + cargo : " · ПОРОЖНИЙ ВОЗВРАТ");
                routeLabel.rectTransform.anchoredPosition = Vector2.Lerp(pathStart, pathEnd, t) + side * 230f;
            }
        }

        private void ClearVisual()
        {
            if (visualRoot != null)
                Destroy(visualRoot.gameObject);
            if (routeLabel != null)
                Destroy(routeLabel.gameObject);
            visualRoot = null;
            routeLabel = null;
            shownStage = DLWFarmlandsShipmentRouteStage.None;
            shownOnlineStage = string.Empty;
            for (int i = 0; i < ships.Length; i++)
            {
                ships[i] = null;
                trails[i] = null;
            }
        }

        private static bool TryResolvePath(Scene scene, DLWFarmlandsShipmentRouteStage stage, RectTransform world,
            out Vector2 start, out Vector2 end)
        {
            start = Vector2.zero;
            end = Vector2.zero;
            if (scene.name == "DLW_Farmlands")
            {
                RectTransform processor = DLWFarmlandsStationResolver.FindProcessor(world);
                Vector2 dock = processor != null ? processor.anchoredPosition : new Vector2(0f, 2100f);
                if (stage == DLWFarmlandsShipmentRouteStage.FarmlandsToLeftGuard)
                {
                    start = dock; end = new Vector2(5350f, 0f); return true;
                }
                if (stage == DLWFarmlandsShipmentRouteStage.ReturnFarmlands)
                {
                    start = new Vector2(5350f, 0f); end = dock; return true;
                }
                return false;
            }
            if (scene.name == DynastyDistrictCatalog.GateGuardScene)
            {
                string entryNode = DLWOrbitalRouteCatalog.ResolveCurrentEntryNode(scene.name,
                    PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey, string.Empty));
                bool leftGuard = entryNode == DynastyOrbitCatalog.LeftGuardEntryId;
                if (leftGuard && stage == DLWFarmlandsShipmentRouteStage.LeftGuardTeleport)
                {
                    start = new Vector2(-5000f, 0f); end = new Vector2(4550f, 0f); return true;
                }
                if (!leftGuard && stage == DLWFarmlandsShipmentRouteStage.RightGuardToCraftsmen)
                {
                    start = new Vector2(-4550f, 0f); end = new Vector2(5000f, 0f); return true;
                }
                if (!leftGuard && stage == DLWFarmlandsShipmentRouteStage.RightGuardTeleport)
                {
                    start = new Vector2(5000f, 0f); end = new Vector2(-4550f, 0f); return true;
                }
                if (leftGuard && stage == DLWFarmlandsShipmentRouteStage.LeftGuardToFarmlands)
                {
                    start = new Vector2(4550f, 0f); end = new Vector2(-5000f, 0f); return true;
                }
                return false;
            }
            if (scene.name == DynastyDistrictCatalog.CraftsmenDistrictScene)
            {
                if (stage == DLWFarmlandsShipmentRouteStage.RightGuardToCraftsmen)
                {
                    start = new Vector2(5200f, 0f); end = new Vector2(0f, -300f); return true;
                }
                if (stage == DLWFarmlandsShipmentRouteStage.CraftsmenToStorage)
                {
                    start = new Vector2(0f, -300f); end = new Vector2(0f, -5200f); return true;
                }
                if (stage == DLWFarmlandsShipmentRouteStage.StorageToCraftsmen)
                {
                    start = new Vector2(0f, -5200f); end = new Vector2(0f, -300f); return true;
                }
                if (stage == DLWFarmlandsShipmentRouteStage.CraftsmenToRightGuard)
                {
                    start = new Vector2(0f, -300f); end = new Vector2(5200f, 0f); return true;
                }
                return false;
            }
            if (scene.name == DynastyDistrictCatalog.ImperialStorageScene)
            {
                Vector2 entry = DLWImperialStorageWorldCatalog.EntryPosition;
                Vector2 dock = DLWImperialStorageWorldCatalog.AgriculturalReserveDockPosition;
                if (stage == DLWFarmlandsShipmentRouteStage.DeliveringAgriculturalStorage)
                {
                    start = entry; end = dock; return true;
                }
                if (stage == DLWFarmlandsShipmentRouteStage.StorageToCraftsmen)
                {
                    start = dock; end = DLWImperialStorageWorldCatalog.ExitPosition; return true;
                }
            }
            return false;
        }

        private static bool SceneMatchesServerLocation(Scene scene, string serverLocationId)
        {
            if (scene.name == "DLW_Farmlands") return serverLocationId == "33";
            if (scene.name == DynastyDistrictCatalog.CraftsmenDistrictScene) return serverLocationId == "11";
            if (scene.name == DynastyDistrictCatalog.ImperialStorageScene) return serverLocationId == "3";
            if (scene.name != DynastyDistrictCatalog.GateGuardScene) return false;
            string entry = DLWOrbitalRouteCatalog.ResolveCurrentEntryNode(scene.name,
                PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey, string.Empty));
            return serverLocationId == entry;
        }

        private static bool TryResolveOnlinePath(Scene scene, string stage, RectTransform world,
            out Vector2 start, out Vector2 end)
        {
            start = Vector2.zero;
            end = Vector2.zero;
            if (scene.name == "DLW_Farmlands")
            {
                RectTransform processor = DLWFarmlandsStationResolver.FindProcessor(world);
                Vector2 dock = processor != null ? processor.anchoredPosition : new Vector2(0f, 2100f);
                if (stage == "loading_farmlands") { start = dock; end = dock + new Vector2(0f, 120f); return true; }
                if (stage == "outbound_farmlands_ring") { start = dock; end = new Vector2(5350f, 0f); return true; }
                if (stage == "return_farmlands_ring") { start = new Vector2(5350f, 0f); end = dock; return true; }
                return false;
            }
            if (scene.name == DynastyDistrictCatalog.GateGuardScene)
            {
                bool leftGuard = DLWOnlineAgriculturalCargoRuntime.LocationId == "24Л";
                Vector2 platform = new Vector2(leftGuard ? 4550f : -4550f, 0f);
                if (leftGuard)
                {
                    if (stage == "arriving_left_guard_ring") { start = new Vector2(-5350f, 0f); end = new Vector2(-900f, 0f); return true; }
                    if (stage == "left_guard_teleport_approach") { start = new Vector2(-900f, 0f); end = platform; return true; }
                    if (stage == "teleport_left_to_right") { start = platform; end = platform; return true; }
                    if (stage == "left_guard_teleport_exit") { start = platform; end = new Vector2(600f, 0f); return true; }
                    if (stage == "return_left_guard_ring") { start = new Vector2(600f, 0f); end = new Vector2(-5350f, 0f); return true; }
                }
                else
                {
                    if (stage == "right_guard_teleport_exit") { start = platform; end = new Vector2(-5000f, 0f); return true; }
                    if (stage == "outbound_right_guard_ring") { start = new Vector2(-5000f, 0f); end = new Vector2(-5350f, 0f); return true; }
                    if (stage == "return_right_guard_ring") { start = new Vector2(-5350f, 0f); end = new Vector2(-5000f, 0f); return true; }
                    if (stage == "right_guard_teleport_approach") { start = new Vector2(-5000f, 0f); end = platform; return true; }
                    if (stage == "teleport_right_to_left") { start = platform; end = platform; return true; }
                }
                return false;
            }
            if (scene.name == DynastyDistrictCatalog.CraftsmenDistrictScene)
            {
                if (DLWOnlineAgriculturalCargoRuntime.RawShipmentVersion > 0)
                {
                    RectTransform central = world != null ? world.Find("CraftsmenStructures/CentralImperialProcessor") as RectTransform : null;
                    Vector2 dock = central != null ? central.anchoredPosition + new Vector2(0f, -450f) : new Vector2(-2500f, 450f);
                    if (stage == "outbound_craftsmen_ring") { start = new Vector2(0f, -300f); end = dock; return true; }
                    if (stage == "return_craftsmen_ring") { start = dock; end = new Vector2(5350f, 0f); return true; }
                }
                if (stage == "arriving_craftsmen_ring") { start = new Vector2(5350f, 0f); end = new Vector2(0f, -300f); return true; }
                if (stage == "outbound_craftsmen_ring") { start = new Vector2(0f, -300f); end = new Vector2(0f, 5350f); return true; }
                if (stage == "return_craftsmen_ring") { start = new Vector2(0f, 5350f); end = new Vector2(5350f, 0f); return true; }
                return false;
            }
            if (scene.name == DynastyDistrictCatalog.ImperialStorageScene)
            {
                if (stage == "delivering_agricultural_storage")
                { start = DLWImperialStorageWorldCatalog.EntryPosition; end = DLWImperialStorageWorldCatalog.AgriculturalReserveDockPosition; return true; }
                if (stage == "unloading_agricultural_storage")
                { start = DLWImperialStorageWorldCatalog.AgriculturalReserveDockPosition; end = start; return true; }
                if (stage == "leaving_storage_ring")
                { start = DLWImperialStorageWorldCatalog.AgriculturalReserveDockPosition; end = DLWImperialStorageWorldCatalog.ExitPosition; return true; }
            }
            return false;
        }

        private static RectTransform FindWorldRoot(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                RectTransform[] rects = roots[i].GetComponentsInChildren<RectTransform>(true);
                for (int j = 0; j < rects.Length; j++)
                    if (rects[j].name == "WorldObjects")
                        return rects[j];
            }
            return null;
        }
    }

    internal sealed class DLWFarmlandsConvoyCombatEntity : MonoBehaviour, IDLWCombatTarget
    {
        private int shipId;
        private Image body;
        private DLWOrbitalObstacle obstacle;
        private float damageFlash;

        public int CombatEntityId => 33900 + shipId;
        public float CurrentHealth => DLWAgrarianCargoRuntimeState.GetHealth(shipId);
        public float MaximumHealth => DLWAgrarianCargoRuntimeState.MaximumHealth;
        public bool IsDestroyed => CurrentHealth <= 0f;

        internal void Configure(int id, Image shipBody, DLWOrbitalObstacle collision)
        {
            shipId = id;
            body = shipBody;
            obstacle = collision;
            DLWAgrarianCargoRuntimeState.GetHealth(shipId);
            DLWCombatTargetRegistry.Register(this);
        }

        private void Update()
        {
            damageFlash = Mathf.MoveTowards(damageFlash, 0f, Time.unscaledDeltaTime * 2.8f);
            if (obstacle != null)
                obstacle.enabled = !IsDestroyed;
            if (body != null)
            {
                Color healthy = IsDestroyed ? new Color(0.34f, 0.36f, 0.34f, 0.58f) : Color.white;
                body.color = Color.Lerp(healthy, new Color(1f, 0.3f, 0.12f, 1f), damageFlash);
            }
        }

        public bool ApplyDamage(float amount)
        {
            DLWAgrarianCargoRuntimeState.ApplyDamage(shipId, amount);
            damageFlash = 1f;
            return IsDestroyed;
        }

        public void Repair(float amount)
        {
            DLWAgrarianCargoRuntimeState.Repair(shipId, amount);
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWFarmlandsProcessorController : MonoBehaviour
    {
        private const float InteractionDistance = 1050f;
        private static readonly Color Green = new Color(0.38f, 0.94f, 0.5f, 1f);
        private static readonly Color Cyan = new Color(0.2f, 0.88f, 1f, 1f);
        private static readonly Color Gold = new Color(0.95f, 0.72f, 0.24f, 1f);
        private static readonly Color Error = new Color(1f, 0.38f, 0.25f, 1f);

        private static readonly string[] RawIconPaths =
        {
            "DynastyLegacy/dlw_icon_crop_biomass_v1",
            "DynastyLegacy/dlw_icon_medicinal_biomass_v1",
            global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_icon_technical_biomass_v02") != null ? "DynastyLegacy/dlw_icon_technical_biomass_v02" : "DynastyLegacy/dlw_icon_technical_biomass_v1"
        };

        private static readonly string[] OutputIconPaths =
        {
            "DynastyLegacy/dlw_icon_food_v1",
            "DynastyLegacy/dlw_icon_medicinal_concentrate_v1",
            "DynastyLegacy/dlw_icon_plant_fiber_v1"
        };

        private readonly TMP_Text[] resourceCounts = new TMP_Text[6];
        private RectTransform worldRoot;
        private RectTransform safeAreaRoot;
        private RectTransform processor;
        private DLWPlayerCapsuleController player;
        private DLWSalvageInventoryState cargo;
        private DLWSalvageInventoryHud cargoHud;
        private DLWFarmlandsProcessingService service;
        private GameObject prompt;
        private RectTransform promptRect;
        private GameObject panel;
        private DLWIceStationWindow stationWindow;
        private bool trainingReadPending;
        private float nextTrainingRead;
        private TMP_Text processingStatus;
        private TMP_Text routeStatus;
        private Image progress;
        private Button depositButton;
        private Button takeButton;
        private bool open;
        private bool built;
        private bool transferInFlight;
        private float nextInitializationAttemptAt;

        private void Start()
        {
            TryInitialize();
        }

        private void TryInitialize()
        {
            nextInitializationAttemptAt = Time.unscaledTime + 0.25f;
            worldRoot = FindNamedRect(gameObject.scene, "WorldObjects");
            safeAreaRoot = FindNamedRect(gameObject.scene, "SafeArea");
            processor = DLWFarmlandsStationResolver.FindProcessor(worldRoot);
            player = worldRoot != null
                ? worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true)
                : null;
            if (worldRoot == null || safeAreaRoot == null || processor == null || player == null)
                return;
            service = DLWFarmlandsProcessingRuntime.Service;
            cargo = DLWSalvageInventoryState.Load();
            cargoHud = safeAreaRoot.GetComponentInChildren<DLWSalvageInventoryHud>(true);
            if (cargoHud == null)
                cargoHud = DLWSalvageInventoryHud.Create(safeAreaRoot, cargo);
            BuildUi();
            built = true;
        }

        private void Update()
        {
            if (!built)
            {
                if (Time.unscaledTime >= nextInitializationAttemptAt)
                    TryInitialize();
                return;
            }
            if (worldRoot == null || safeAreaRoot == null || processor == null || player == null)
            {
                built = false;
                return;
            }
            if (DLWOnlineWorldRuntime.IsObservingContract)
            {
                open = false;
                stationWindow?.CancelEntry();
                if (prompt != null) prompt.SetActive(false);
                return;
            }
            Vector2 playerPosition = worldRoot.InverseTransformPoint(player.transform.position);
            Vector2 processorPosition = worldRoot.InverseTransformPoint(processor.position);
            bool nearby = Vector2.Distance(playerPosition, processorPosition) <= InteractionDistance;
            if (!nearby)
                open = false;
            PositionPromptInsideSafeArea();
            prompt.SetActive(nearby && !open && !stationWindow.EntryBusy);
            stationWindow.SetPresented(stationWindow.Docked && open);
            if (stationWindow.gameObject.activeSelf) stationWindow.transform.SetAsLastSibling();
            if(!trainingReadPending&&Time.unscaledTime>=nextTrainingRead)
            {
                trainingReadPending=true;nextTrainingRead=Time.unscaledTime+8f;
                StartCoroutine(DLWAgrarianTrainingService.Send("state",null,null,null,null,r=>{if(this!=null)trainingReadPending=false;}));
            }
            Refresh();
        }

        private void BuildUi()
        {
            Image promptImage = DLWMarketUi.CreatePanel(safeAreaRoot, "FarmlandsProcessorPrompt",
                new Color(0.008f, 0.035f, 0.03f, 0.97f), Green);
            prompt = promptImage.gameObject;
            promptRect = promptImage.rectTransform;
            promptImage.rectTransform.anchorMin = promptImage.rectTransform.anchorMax = promptImage.rectTransform.pivot =
                new Vector2(0.5f, 0.5f);
            promptImage.rectTransform.sizeDelta = new Vector2(520f, 190f);
            TMP_Text promptTitle = DLWMarketUi.CreateText(promptImage.rectTransform, "Title", "СТАНЦИЯ ОБСЛУЖИВАНИЯ «ЖИТНИЦА»",
                18f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(promptTitle.rectTransform, new Vector2(0.04f, 0.62f), new Vector2(0.96f, 0.92f));
            promptTitle.color = Green;
            TMP_Text promptHint = DLWMarketUi.CreateText(promptImage.rectTransform, "Hint", "СКЛАД СЫРЬЯ · ДОСТАВКА №33 → №11",
                12f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(promptHint.rectTransform, new Vector2(0.04f, 0.41f), new Vector2(0.96f, 0.64f));
            promptHint.color = Cyan;
            Button openButton = DLWMarketUi.CreateButton(promptImage.rectTransform, "Open", "ИНФО",
                new Color(0.05f, 0.18f, 0.13f, 1f), Green, () => OpenProcessor(false), 15f);
            DLWMarketUi.SetAnchors(openButton.image.rectTransform, new Vector2(0.22f, 0.08f), new Vector2(0.78f, 0.37f));
            DLWObjectActionRuntime.Bind(prompt, openButton, safeAreaRoot, processor, "СТАНЦИЯ ОБСЛУЖИВАНИЯ «ЖИТНИЦА»",
                "Накопление аграрного сырья и доставка в Центральный имперский переработчик, сектор 11.");
            DLWAgrarianTrainingService.BindElements(prompt,DLWAgrarianTrainingService.ManagerStation);
            DLWAgrarianTrainingService.BindQuestButton(prompt,DLWAgrarianTrainingService.ManagerStation,()=>OpenProcessor(true));
            prompt.SetActive(false);
            stationWindow=DLWIceStationWindow.Create(safeAreaRoot,"ЖИТНИЦА","СКЛАД И ДОСТАВКА",CloseProcessor);
            stationWindow.SetStation(DLWAgrarianTrainingService.ManagerStation);
            stationWindow.CanMinimize=()=>!transferInFlight;
            Image panelImage=new GameObject("FarmlandsProcessorPanel",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            panelImage.transform.SetParent(stationWindow.Content,false);panelImage.color=Color.clear;panelImage.raycastTarget=false;
            panel=panelImage.gameObject;
            DLWMarketUi.Stretch(panelImage.rectTransform,Vector2.zero,Vector2.zero);
            for (int i = 0; i < 3; i++)
            {
                float top = 0.87f - i * 0.17f;
                BuildIcon(panelImage.rectTransform, "RawIcon_" + i, RawIconPaths[i],
                    new Vector2(0.04f, top - 0.125f), new Vector2(0.17f, top));
                resourceCounts[i] = DLWMarketUi.CreateText(panelImage.rectTransform, "RawCount_" + i, string.Empty,
                    24f, FontStyles.Bold, TextAlignmentOptions.Left);
                DLWMarketUi.SetAnchors(resourceCounts[i].rectTransform, new Vector2(0.18f, top - 0.125f), new Vector2(0.43f, top));
                TMP_Text arrow = DLWMarketUi.CreateText(panelImage.rectTransform, "Arrow_" + i, "", 20f,
                    FontStyles.Bold, TextAlignmentOptions.Center);
                DLWMarketUi.SetAnchors(arrow.rectTransform, new Vector2(0.44f, top - 0.125f), new Vector2(0.53f, top));
                arrow.color = Gold;
                BuildIcon(panelImage.rectTransform, "OutputIcon_" + i, OutputIconPaths[i],
                    new Vector2(0.54f, top - 0.125f), new Vector2(0.67f, top));
                resourceCounts[3 + i] = DLWMarketUi.CreateText(panelImage.rectTransform, "OutputCount_" + i, string.Empty,
                    24f, FontStyles.Bold, TextAlignmentOptions.Left);
                DLWMarketUi.SetAnchors(resourceCounts[3 + i].rectTransform, new Vector2(0.68f, top - 0.125f), new Vector2(0.97f, top));
            }

            processingStatus = DLWMarketUi.CreateText(panelImage.rectTransform, "ProcessingStatus", string.Empty,
                24f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(processingStatus.rectTransform, new Vector2(0.04f, 0.27f), new Vector2(0.96f, 0.36f));
            processingStatus.color = Cyan;
            Image progressBack = DLWMarketUi.CreateImage(panelImage.rectTransform, "ProgressBack", new Color(0.03f, 0.08f, 0.07f, 1f));
            DLWMarketUi.SetAnchors(progressBack.rectTransform, new Vector2(0.08f, 0.245f), new Vector2(0.92f, 0.27f));
            progress = DLWMarketUi.CreateImage(progressBack.rectTransform, "Progress", Green);
            DLWMarketUi.Stretch(progress.rectTransform, Vector2.zero, Vector2.zero);
            progress.type = Image.Type.Filled;
            progress.fillMethod = Image.FillMethod.Horizontal;
            routeStatus = DLWMarketUi.CreateText(panelImage.rectTransform, "RouteStatus", string.Empty,
                23f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(routeStatus.rectTransform, new Vector2(0.04f, 0.15f), new Vector2(0.96f, 0.235f));
            routeStatus.color = Gold;
            depositButton = DLWMarketUi.CreateButton(panelImage.rectTransform, "Deposit", "СДАТЬ ВСЁ СЫРЬЁ",
                new Color(0.04f, 0.16f, 0.1f, 1f), Green, DepositRaw, 26f);
            takeButton = DLWMarketUi.CreateButton(panelImage.rectTransform, "Take", "ЗАБРАТЬ ГОТОВОЕ",
                new Color(0.035f, 0.11f, 0.15f, 1f), Cyan, TakeOutput, 26f);
            DLWMarketUi.SetAnchors(depositButton.image.rectTransform, new Vector2(0.05f, 0.045f), new Vector2(0.48f, 0.13f));
            DLWMarketUi.SetAnchors(takeButton.image.rectTransform, new Vector2(0.52f, 0.045f), new Vector2(0.95f, 0.13f));
            takeButton.gameObject.SetActive(false);
            DLWMarketUi.SetAnchors(depositButton.image.rectTransform, new Vector2(0.2f, 0.045f), new Vector2(0.8f, 0.13f));
            panel.SetActive(true);
        }

        private void OpenProcessor(bool training)
        {
            if(stationWindow==null||stationWindow.EntryBusy||transferInFlight)return;
            stationWindow.Enter(player,processor,worldRoot,()=>{
                open=true;stationWindow.Show();
                if(training)stationWindow.OpenTraining();
            },()=>{open=false;stationWindow.SetPresented(false);});
        }
        private void CloseProcessor()
        {
            if(transferInFlight)return;
            open=false;stationWindow.ExitStation();
        }
        private void OnDestroy()
        {
            stationWindow?.CancelEntry();
            if(stationWindow!=null)Destroy(stationWindow.gameObject);
            if(prompt!=null)Destroy(prompt);
        }

        private void PositionPromptInsideSafeArea()
        {
            if (promptRect == null || safeAreaRoot == null || processor == null)
                return;
            Vector2 localPosition = safeAreaRoot.InverseTransformPoint(processor.position);
            localPosition.y += 230f;
            Rect safeRect = safeAreaRoot.rect;
            Vector2 halfSize = promptRect.sizeDelta * 0.5f;
            const float horizontalMargin = 24f;
            const float topUiMargin = 105f;
            const float bottomUiMargin = 205f;
            localPosition.x = Mathf.Clamp(localPosition.x,
                safeRect.xMin + halfSize.x + horizontalMargin,
                safeRect.xMax - halfSize.x - horizontalMargin);
            localPosition.y = Mathf.Clamp(localPosition.y,
                safeRect.yMin + halfSize.y + bottomUiMargin,
                safeRect.yMax - halfSize.y - topUiMargin);
            promptRect.anchoredPosition = localPosition;
        }

        private void DepositRaw()
        {
            if (DLWOnlineWorldRuntime.CanUseServerWorld)
            {
                if (transferInFlight)
                    return;
                transferInFlight = DLWOnlineWorldRuntime.TryDepositFarmlandsProcessor((accepted, amount) =>
                {
                    transferInFlight = false;
                    cargoHud.ShowNotice(accepted && amount > 0
                            ? "СЫРЬЁ ПРИНЯТО СТАНЦИЕЙ ОБСЛУЖИВАНИЯ: +" + amount
                            : accepted
                                ? "В КАПСУЛЕ НЕТ ПОДХОДЯЩЕГО СЫРЬЯ ИЛИ СКЛАД ЗАПОЛНЕН"
                                : "СЕРВЕР НЕ ПОДТВЕРДИЛ ПЕРЕДАЧУ СЫРЬЯ",
                        accepted && amount > 0 ? Green : Error);
                    Refresh();
                });
                if (!transferInFlight)
                    cargoHud.ShowNotice("СТАНЦИЯ ВРЕМЕННО НЕДОСТУПНА", Error);
                return;
            }
            int amount = service.DepositAllFromCapsule(cargo);
            cargoHud.ShowNotice(amount > 0 ? "СЫРЬЁ ПРИНЯТО СТАНЦИЕЙ: +" + amount :
                "В КАПСУЛЕ НЕТ ПОДХОДЯЩЕГО СЫРЬЯ ИЛИ СКЛАД ЗАПОЛНЕН", amount > 0 ? Green : Error);
        }

        private void TakeOutput()
        {
            if (DLWOnlineWorldRuntime.CanUseServerWorld)
            {
                if (transferInFlight)
                    return;
                transferInFlight = DLWOnlineWorldRuntime.TryWithdrawFarmlandsProcessor((accepted, amount) =>
                {
                    transferInFlight = false;
                    cargoHud.ShowNotice(accepted && amount > 0
                            ? "ГОТОВАЯ ПРОДУКЦИЯ ПОЛУЧЕНА С ONLINE-СКЛАДА: +" + amount
                            : accepted
                                ? "НЕТ ГОТОВОЙ ПРОДУКЦИИ ИЛИ В КАПСУЛЕ НЕТ МЕСТА"
                                : "СЕРВЕР НЕ ПОДТВЕРДИЛ ВЫДАЧУ ПРОДУКЦИИ",
                        accepted && amount > 0 ? Cyan : Error);
                    Refresh();
                });
                if (!transferInFlight)
                    cargoHud.ShowNotice("СТАНЦИЯ ВРЕМЕННО НЕДОСТУПНА", Error);
                return;
            }
            int amount = service.WithdrawAllToCapsule(cargo);
            cargoHud.ShowNotice(amount > 0 ? "ГОТОВАЯ ПРОДУКЦИЯ ПОЛУЧЕНА: +" + amount :
                "НЕТ ГОТОВОЙ ПРОДУКЦИИ ИЛИ В КАПСУЛЕ НЕТ МЕСТА", amount > 0 ? Cyan : Error);
        }

        private void Refresh()
        {
            for (int i = 0; i < 3; i++)
            {
                string raw = DLWFarmlandsProcessingService.RawResourceIds[i];
                string output = DLWFarmlandsProcessingService.OutputResourceIds[i];
                resourceCounts[i].text = ShortName(raw) + "\n" + service.GetInput(raw) + "/" +
                    DLWFarmlandsProcessingService.InputCapacityPerResource;
                resourceCounts[3 + i].text = "ОСТАТОК ДО ПЕРЕНОСА\n" + ShortName(output) + " " + service.GetOutput(output) + "/" +
                    DLWFarmlandsProcessingService.OutputCapacityPerResource;
            }
            progress.transform.parent.gameObject.SetActive(false);
            processingStatus.text = "НАКОПЛЕНИЕ СЫРЬЯ · ПЕРЕРАБОТКА В СЕКТОРЕ 11";
            routeStatus.text = service.HasPendingShipment
                ? (DLWOnlineAgriculturalCargoRuntime.HasServerState
                    ? RouteLabel(DLWOnlineAgriculturalCargoRuntime.RouteStage)
                    : RouteLabel(service.ShipmentRouteStage)) + " · ГРУЗ " + service.PendingShipmentTotal
                : "СЛЕДУЮЩИЙ РЕЙС ОТ " + DLWFarmlandsProcessingService.ShipmentThreshold + " ЕД. СЫРЬЯ ДЛЯ СЕКТОРА 11";
            bool waitingForServer = transferInFlight || DLWOnlineWorldRuntime.IsFarmlandsProcessorTransferInFlight;
            depositButton.interactable = !waitingForServer && service.HasRawCargo(cargo);
            takeButton.interactable = !waitingForServer && service.HasOutputForCapsule(cargo);
        }

        internal static string RouteLabel(DLWFarmlandsShipmentRouteStage stage)
        {
            switch (stage)
            {
                case DLWFarmlandsShipmentRouteStage.FarmlandsToLeftGuard: return "РЕЙС 33 → " + DynastyOrbitCatalog.LeftGuardDisplayName;
                case DLWFarmlandsShipmentRouteStage.LeftGuardTeleport: return "ТЕЛЕПОРТ " + DynastyOrbitCatalog.LeftGuardDisplayName + " → " + DynastyOrbitCatalog.RightGuardDisplayName;
                case DLWFarmlandsShipmentRouteStage.RightGuardToCraftsmen: return "РЕЙС " + DynastyOrbitCatalog.RightGuardDisplayName + " → 11";
                case DLWFarmlandsShipmentRouteStage.CraftsmenToStorage: return "РЕЙС 11 → 3";
                case DLWFarmlandsShipmentRouteStage.DeliveringAgriculturalStorage: return "РАЗГРУЗКА В АГРАРНЫЙ СКЛАД №3";
                case DLWFarmlandsShipmentRouteStage.StorageToCraftsmen: return "ВОЗВРАТ 3 → 11";
                case DLWFarmlandsShipmentRouteStage.CraftsmenToRightGuard: return "ВОЗВРАТ 11 → " + DynastyOrbitCatalog.RightGuardDisplayName;
                case DLWFarmlandsShipmentRouteStage.RightGuardTeleport: return "ТЕЛЕПОРТ " + DynastyOrbitCatalog.RightGuardDisplayName + " → " + DynastyOrbitCatalog.LeftGuardDisplayName;
                case DLWFarmlandsShipmentRouteStage.LeftGuardToFarmlands: return "ВОЗВРАТ " + DynastyOrbitCatalog.LeftGuardDisplayName + " → 33";
                case DLWFarmlandsShipmentRouteStage.ReturnFarmlands: return "СТЫКОВКА С «ЖИТНИЦЕЙ»";
                default: return "ОЖИДАНИЕ РЕЙСА";
            }
        }

        internal static string RouteLabel(string stage)
        {
            switch (stage)
            {
                case "loading_farmlands": return "ПОГРУЗКА У «ЖИТНИЦЫ»";
                case "outbound_farmlands_ring": return "КОЛЬЦО №33 → " + DynastyOrbitCatalog.LeftGuardDisplayName;
                case "arriving_left_guard_ring": return "ПРИБЫТИЕ ЧЕРЕЗ " + DynastyOrbitCatalog.LeftGuardDisplayName;
                case "left_guard_teleport_approach": return "ПОДХОД К ТЕЛЕПОРТУ " + DynastyOrbitCatalog.LeftGuardDisplayName;
                case "teleport_left_to_right": return "ТЕЛЕПОРТ " + DynastyOrbitCatalog.LeftGuardDisplayName + " ⇢ " + DynastyOrbitCatalog.RightGuardDisplayName;
                case "right_guard_teleport_exit": return "ВЫХОД С ТЕЛЕПОРТА " + DynastyOrbitCatalog.RightGuardDisplayName;
                case "outbound_right_guard_ring": return DynastyOrbitCatalog.RightGuardDisplayName + " → 11";
                case "arriving_craftsmen_ring": return "ПРИБЫТИЕ ЧЕРЕЗ КОЛЬЦО №11";
                case "outbound_craftsmen_ring": return DLWOnlineAgriculturalCargoRuntime.RawShipmentVersion > 0 ? "ДОСТАВКА В ЦЕНТРАЛЬНЫЙ ПЕРЕРАБОТЧИК 11" : "КОЛЬЦО №11 → 3";
                case "delivering_agricultural_storage": return "ПОДХОД К АГРАРНОМУ СКЛАДУ №3";
                case "unloading_agricultural_storage": return "РАЗГРУЗКА В АГРАРНЫЙ СКЛАД №3";
                case "leaving_storage_ring": return "КОЛЬЦО №3 → 11";
                case "return_craftsmen_ring": return "ВОЗВРАТ ЧЕРЕЗ №11 → " + DynastyOrbitCatalog.RightGuardDisplayName;
                case "return_right_guard_ring": return "ПРИБЫТИЕ В " + DynastyOrbitCatalog.RightGuardDisplayName;
                case "right_guard_teleport_approach": return "ПОДХОД К ТЕЛЕПОРТУ " + DynastyOrbitCatalog.RightGuardDisplayName;
                case "teleport_right_to_left": return "ТЕЛЕПОРТ " + DynastyOrbitCatalog.RightGuardDisplayName + " ⇢ " + DynastyOrbitCatalog.LeftGuardDisplayName;
                case "left_guard_teleport_exit": return "ВЫХОД С ТЕЛЕПОРТА " + DynastyOrbitCatalog.LeftGuardDisplayName;
                case "return_left_guard_ring": return DynastyOrbitCatalog.LeftGuardDisplayName + " → 33";
                case "return_farmlands_ring": return "ВОЗВРАТ ЧЕРЕЗ КОЛЬЦО №33";
                default: return "ОЖИДАНИЕ У «ЖИТНИЦЫ»";
            }
        }

        private static string ShortName(string resourceId)
        {
            string value = DLWSalvageInventoryState.GetResourceDisplayName(resourceId);
            return value.Length > 17 ? value.Substring(0, 17) + "…" : value;
        }

        private static void BuildIcon(Transform parent, string name, string path, Vector2 min, Vector2 max)
        {
            Image icon = DLWMarketUi.CreateImage(parent, name, Color.white);
            DLWMarketUi.SetAnchors(icon.rectTransform, min, max);
            icon.sprite = global::DownloadedResources.Load<Sprite>(path);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
        }

        private static RectTransform FindNamedRect(Scene scene, string name)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                RectTransform[] rects = roots[i].GetComponentsInChildren<RectTransform>(true);
                for (int j = 0; j < rects.Length; j++)
                    if (rects[j].name == name)
                        return rects[j];
            }
            return null;
        }
    }
}
