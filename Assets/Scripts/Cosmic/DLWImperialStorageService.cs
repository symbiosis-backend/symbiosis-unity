using System;
using System.Collections.Generic;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    internal static class DLWOnlineImperialStorageRuntime
    {
        private static DLWImperialStorageService boundService;
        private static float lastSnapshotAt = -1000f;
        private static float lastAgriculturalSnapshotAt = -1000f;
        private static float lastOxygenSnapshotAt = -1000f;
        private static float lastRationSnapshotAt = -1000f;

        internal static event Action Changed;
        internal static bool HasServerState { get; private set; }
        internal static long ServerRevision { get; private set; }
        internal static long LastDeliveryUnix { get; private set; }
        internal static long WaterServerRevision { get; private set; }
        internal static long WaterLastDeliveryUnix { get; private set; }
        internal static bool HasOxygenServerState { get; private set; }
        internal static long OxygenServerRevision { get; private set; }
        internal static long OxygenLastDeliveryUnix { get; private set; }
        internal static bool HasRationServerState { get; private set; }
        internal static long RationServerRevision { get; private set; }
        internal static long RationLastDeliveryUnix { get; private set; }
        internal static bool HasAgriculturalServerState { get; private set; }
        internal static long AgriculturalServerRevision { get; private set; }
        internal static long AgriculturalLastDeliveryUnix { get; private set; }
        internal static int ConstructionStone { get; private set; }
        internal static int MetalConcentrate { get; private set; }
        internal static int MineralConcentrate { get; private set; }
        internal static int NeodymiumConcentrate { get; private set; }
        internal static int CarbonConcentrate { get; private set; }
        internal static int SulfideConcentrate { get; private set; }
        internal static int PhosphateConcentrate { get; private set; }
        internal static int PurifiedWater { get; private set; }
        internal static int FuelGasConcentrate { get; private set; }
        internal static int AmmoniaRefrigerant { get; private set; }
        internal static int CompressedOxygen { get; private set; }
        internal static int ExpeditionRations { get; private set; }
        internal static int Food { get; private set; }
        internal static int MedicinalConcentrate { get; private set; }
        internal static int PlantFiber { get; private set; }
        internal static bool IsFresh => HasServerState && Time.realtimeSinceStartup - lastSnapshotAt <= 5f;
        internal static bool IsAgriculturalFresh => HasAgriculturalServerState &&
            Time.realtimeSinceStartup - lastAgriculturalSnapshotAt <= 5f;
        internal static bool IsOxygenFresh => HasOxygenServerState &&
            Time.realtimeSinceStartup - lastOxygenSnapshotAt <= 5f;
        internal static bool IsRationFresh => HasRationServerState &&
            Time.realtimeSinceStartup - lastRationSnapshotAt <= 5f;

        internal static void Bind(DLWImperialStorageService service)
        {
            if (service == null)
                return;
            boundService = service;
            if (HasServerState)
            {
                boundService.ApplyServerResourceSnapshot(ConstructionStone, MetalConcentrate, MineralConcentrate, CarbonConcentrate, SulfideConcentrate, PhosphateConcentrate);
                boundService.ApplyServerWaterSnapshot(PurifiedWater, FuelGasConcentrate, AmmoniaRefrigerant);
            }
            if (HasOxygenServerState)
                boundService.ApplyServerOxygenSnapshot(CompressedOxygen);
            if (HasAgriculturalServerState)
                boundService.ApplyServerAgriculturalSnapshot(Food, MedicinalConcentrate, PlantFiber);
        }

        internal static void Apply(long serverRevision, int constructionStone, int metalConcentrate,
            int mineralConcentrate, long lastDeliveryUnix, int carbonConcentrate = 0, int sulfideConcentrate = 0,
            int phosphateConcentrate = 0, int neodymiumConcentrate = 0)
        {
            lastSnapshotAt = Time.realtimeSinceStartup;
            int stone = Mathf.Max(0, constructionStone);
            int metal = Mathf.Max(0, metalConcentrate);
            int mineral = Mathf.Max(0, mineralConcentrate);
            int neodymium = Mathf.Max(0, neodymiumConcentrate);
            bool changed = !HasServerState || ServerRevision != serverRevision ||
                ConstructionStone != stone || MetalConcentrate != metal || MineralConcentrate != mineral ||
                NeodymiumConcentrate != neodymium || LastDeliveryUnix != lastDeliveryUnix ||
                CarbonConcentrate != carbonConcentrate || SulfideConcentrate != sulfideConcentrate || PhosphateConcentrate != phosphateConcentrate;
            HasServerState = true;
            ServerRevision = Math.Max(0L, serverRevision);
            ConstructionStone = stone;
            MetalConcentrate = metal;
            MineralConcentrate = mineral;
            NeodymiumConcentrate = neodymium;
            CarbonConcentrate = Mathf.Max(0, carbonConcentrate); SulfideConcentrate = Mathf.Max(0, sulfideConcentrate); PhosphateConcentrate = Mathf.Max(0, phosphateConcentrate);
            LastDeliveryUnix = Math.Max(0L, lastDeliveryUnix);
            if (!changed)
                return;
            boundService?.ApplyServerResourceSnapshot(stone, metal, mineral, CarbonConcentrate, SulfideConcentrate, PhosphateConcentrate);
            Changed?.Invoke();
        }

        internal static int GetAmount(string resourceId)
        {
            string normalized = DLWImperialStorageResourceCatalog.Normalize(resourceId);
            if (normalized == "carbon_concentrate") return CarbonConcentrate;
            if (normalized == "sulfide_concentrate") return SulfideConcentrate;
            if (normalized == "phosphate_concentrate") return PhosphateConcentrate;
            if (normalized == DLWSalvageInventoryState.ConstructionStoneResourceId) return ConstructionStone;
            if (normalized == DLWSalvageInventoryState.MetalConcentrateResourceId) return MetalConcentrate;
            if (normalized == DLWSalvageInventoryState.MineralConcentrateResourceId) return MineralConcentrate;
            if (normalized == DLWSalvageInventoryState.NeodymiumConcentrateResourceId) return NeodymiumConcentrate;
            if (normalized == DLWSalvageInventoryState.PurifiedTechnicalWaterResourceId) return PurifiedWater;
            if (normalized == DLWSalvageInventoryState.FuelGasConcentrateResourceId) return FuelGasConcentrate;
            if (normalized == DLWSalvageInventoryState.AmmoniaRefrigerantResourceId) return AmmoniaRefrigerant;
            if (normalized == DLWSalvageInventoryState.CompressedOxygenResourceId) return CompressedOxygen;
            if (normalized == DLWSalvageInventoryState.ExpeditionRationResourceId) return ExpeditionRations;
            if (normalized == DLWSalvageInventoryState.FoodResourceId) return Food;
            if (normalized == DLWSalvageInventoryState.MedicinalConcentrateResourceId) return MedicinalConcentrate;
            if (normalized == DLWSalvageInventoryState.PlantFiberResourceId) return PlantFiber;
            return 0;
        }

        internal static void ApplyWater(long serverRevision, int purifiedWater, int fuelGasConcentrate,
            int ammoniaRefrigerant, long lastDeliveryUnix)
        {
            lastSnapshotAt = Time.realtimeSinceStartup;
            int water = Mathf.Max(0, purifiedWater);
            int gas = Mathf.Max(0, fuelGasConcentrate);
            int ammonia = Mathf.Max(0, ammoniaRefrigerant);
            bool changed = !HasServerState || WaterServerRevision != serverRevision ||
                PurifiedWater != water || FuelGasConcentrate != gas || AmmoniaRefrigerant != ammonia ||
                WaterLastDeliveryUnix != lastDeliveryUnix;
            HasServerState = true;
            WaterServerRevision = Math.Max(0L, serverRevision);
            PurifiedWater = water;
            FuelGasConcentrate = gas;
            AmmoniaRefrigerant = ammonia;
            WaterLastDeliveryUnix = Math.Max(0L, lastDeliveryUnix);
            if (!changed) return;
            boundService?.ApplyServerWaterSnapshot(water, gas, ammonia);
            Changed?.Invoke();
        }

        internal static void ApplyOxygen(long serverRevision, int compressedOxygen, long lastDeliveryUnix)
        {
            lastOxygenSnapshotAt = Time.realtimeSinceStartup;
            int oxygen = Mathf.Max(0, compressedOxygen);
            bool changed = !HasOxygenServerState || OxygenServerRevision != serverRevision ||
                CompressedOxygen != oxygen || OxygenLastDeliveryUnix != lastDeliveryUnix;
            HasOxygenServerState = true;
            OxygenServerRevision = Math.Max(0L, serverRevision);
            CompressedOxygen = oxygen;
            OxygenLastDeliveryUnix = Math.Max(0L, lastDeliveryUnix);
            if (!changed) return;
            boundService?.ApplyServerOxygenSnapshot(oxygen);
            Changed?.Invoke();
        }

        internal static void ApplyRations(long serverRevision, int expeditionRations, long lastDeliveryUnix)
        {
            lastRationSnapshotAt = Time.realtimeSinceStartup;
            int rations = Mathf.Max(0, expeditionRations);
            bool changed = !HasRationServerState || RationServerRevision != serverRevision ||
                ExpeditionRations != rations || RationLastDeliveryUnix != lastDeliveryUnix;
            HasRationServerState = true;
            RationServerRevision = Math.Max(0L, serverRevision);
            ExpeditionRations = rations;
            RationLastDeliveryUnix = Math.Max(0L, lastDeliveryUnix);
            if (changed) Changed?.Invoke();
        }

        internal static void ApplyAgricultural(long serverRevision, int food, int medicinalConcentrate,
            int plantFiber, long lastDeliveryUnix)
        {
            lastAgriculturalSnapshotAt = Time.realtimeSinceStartup;
            int normalizedFood = Mathf.Max(0, food);
            int medicine = Mathf.Max(0, medicinalConcentrate);
            int fiber = Mathf.Max(0, plantFiber);
            bool changed = !HasAgriculturalServerState || AgriculturalServerRevision != serverRevision ||
                Food != normalizedFood || MedicinalConcentrate != medicine || PlantFiber != fiber ||
                AgriculturalLastDeliveryUnix != lastDeliveryUnix;
            HasAgriculturalServerState = true;
            AgriculturalServerRevision = Math.Max(0L, serverRevision);
            Food = normalizedFood;
            MedicinalConcentrate = medicine;
            PlantFiber = fiber;
            AgriculturalLastDeliveryUnix = Math.Max(0L, lastDeliveryUnix);
            if (!changed) return;
            boundService?.ApplyServerAgriculturalSnapshot(normalizedFood, medicine, fiber);
            Changed?.Invoke();
        }
    }

    internal interface IDLWImperialStorageAuthority
    {
        DLWStorageTransactionResult Execute(in DLWStorageTransferRequest request);
    }

    internal sealed class DLWImperialStorageService : IDLWImperialStorageAuthority, IDisposable
    {
        private const string ProfileStoragePrefix = "DynastyLegacy.ImperialStorage.Profile.v1.";
        private const string ImperialReserveStorageKey = "DynastyLegacy.ImperialStorage.Reserve.v1";

        private readonly string ownerId;
        private readonly DLWSalvageInventoryState capsuleCargo;
        private readonly DynastyLegacySession dynastySession;
        private readonly CosmicPresenceService chronicle;
        private readonly DLWPersonalStorageProfileState profileState;
        private readonly DLWImperialReserveState imperialState;
        private static event Action ImperialReserveChanged;

        internal event Action Changed;

        internal string OwnerId => ownerId;
        internal DLWSalvageInventoryState CapsuleCargo => capsuleCargo;
        internal DLWStorageCompartmentState PersonalStorage => profileState.personalStorage;
        internal DLWStorageCompartmentState ImperialReserve => imperialState.reserve;
        internal DLWStorageCompartmentState WaterReserve => imperialState.waterReserve;
        internal DLWStorageCompartmentState OxygenReserve => imperialState.oxygenReserve;
        internal DLWStorageCompartmentState AgriculturalReserve => imperialState.agriculturalReserve;
        internal IReadOnlyList<DLWStorageOperationRecord> Operations => profileState.operations;
        internal int PlayerContributedStone => profileState.contributedStone;
        internal DynastyLegacyState DynastyState => dynastySession.State;
        internal DLWStorageAccessDecision GeneralAccess => DLWImperialStorageAccessPolicy.Evaluate(false);
        internal DLWStorageAccessDecision SpecialAccess => DLWImperialStorageAccessPolicy.Evaluate(true);

        internal DLWImperialStorageService()
        {
            PlayerProfile profile = ProfileRuntimeBootstrap.TryGetProfile();
            ownerId = profile != null && !string.IsNullOrWhiteSpace(profile.Id) ? profile.Id.Trim() : "device";
            capsuleCargo = DLWSalvageInventoryState.Load();
            dynastySession = DynastyLegacySession.Load();
            chronicle = CosmicPresenceService.Ensure();
            profileState = LoadProfileState(ownerId);
            imperialState = LoadImperialState();
            capsuleCargo.Changed += NotifyChanged;
            dynastySession.Changed += NotifyChanged;
            ImperialReserveChanged += ReloadImperialReserve;
            DLWOnlineImperialStorageRuntime.Bind(this);
        }

        public void Dispose()
        {
            capsuleCargo.Changed -= NotifyChanged;
            dynastySession.Changed -= NotifyChanged;
            ImperialReserveChanged -= ReloadImperialReserve;
        }

        internal void ApplyServerResourceSnapshot(int constructionStone, int metalConcentrate, int mineralConcentrate, int carbon = 0, int sulfide = 0, int phosphate = 0)
        {
            SetImperialResourceAmount("carbon_concentrate", carbon);
            SetImperialResourceAmount("sulfide_concentrate", sulfide);
            SetImperialResourceAmount("phosphate_concentrate", phosphate);
            SetImperialResourceAmount(DLWSalvageInventoryState.ConstructionStoneResourceId, constructionStone);
            SetImperialResourceAmount(DLWSalvageInventoryState.MetalConcentrateResourceId, metalConcentrate);
            SetImperialResourceAmount(DLWSalvageInventoryState.MineralConcentrateResourceId, mineralConcentrate);
            SaveImperialReserve();
            Changed?.Invoke();
        }

        internal void ApplyServerWaterSnapshot(int purifiedWater, int fuelGasConcentrate, int ammoniaRefrigerant)
        {
            SetWaterResourceAmount(DLWSalvageInventoryState.PurifiedTechnicalWaterResourceId, purifiedWater);
            SetWaterResourceAmount(DLWSalvageInventoryState.FuelGasConcentrateResourceId, fuelGasConcentrate);
            SetWaterResourceAmount(DLWSalvageInventoryState.AmmoniaRefrigerantResourceId, ammoniaRefrigerant);
            SaveImperialReserve();
            Changed?.Invoke();
        }

        internal void ApplyServerOxygenSnapshot(int compressedOxygen)
        {
            SetOxygenResourceAmount(compressedOxygen);
            SaveImperialReserve();
            Changed?.Invoke();
        }

        internal void ApplyServerAgriculturalSnapshot(int food, int medicinalConcentrate, int plantFiber)
        {
            SetAgriculturalResourceAmount(DLWSalvageInventoryState.FoodResourceId, food);
            SetAgriculturalResourceAmount(DLWSalvageInventoryState.MedicinalConcentrateResourceId,
                medicinalConcentrate);
            SetAgriculturalResourceAmount(DLWSalvageInventoryState.PlantFiberResourceId, plantFiber);
            SaveImperialReserve();
            Changed?.Invoke();
        }

        private void SetAgriculturalResourceAmount(string resourceId, int amount)
        {
            string normalized = DLWImperialStorageResourceCatalog.Normalize(resourceId);
            DLWStorageResourceAmount target = null;
            for (int i = 0; i < AgriculturalReserve.resources.Count; i++)
            {
                if (!string.Equals(AgriculturalReserve.resources[i].resourceId, normalized,
                    StringComparison.Ordinal)) continue;
                target = AgriculturalReserve.resources[i];
                break;
            }
            int normalizedAmount = Mathf.Max(0, amount);
            if (normalizedAmount <= 0)
            {
                if (target != null) AgriculturalReserve.resources.Remove(target);
                return;
            }
            if (target == null)
            {
                target = new DLWStorageResourceAmount { resourceId = normalized };
                AgriculturalReserve.resources.Add(target);
            }
            target.amount = normalizedAmount;
            target.reservedAmount = Mathf.Min(target.reservedAmount, target.amount);
        }

        private void SetWaterResourceAmount(string resourceId, int amount)
        {
            string normalized = DLWImperialStorageResourceCatalog.Normalize(resourceId);
            DLWStorageResourceAmount target = null;
            for (int i = 0; i < WaterReserve.resources.Count; i++)
            {
                if (!string.Equals(WaterReserve.resources[i].resourceId, normalized, StringComparison.Ordinal))
                    continue;
                target = WaterReserve.resources[i];
                break;
            }
            int normalizedAmount = Mathf.Max(0, amount);
            if (normalizedAmount <= 0)
            {
                if (target != null) WaterReserve.resources.Remove(target);
                return;
            }
            if (target == null)
            {
                target = new DLWStorageResourceAmount { resourceId = normalized };
                WaterReserve.resources.Add(target);
            }
            target.amount = normalizedAmount;
            target.reservedAmount = Mathf.Min(target.reservedAmount, target.amount);
        }

        private void SetOxygenResourceAmount(int amount)
        {
            string resourceId = DLWSalvageInventoryState.CompressedOxygenResourceId;
            DLWStorageResourceAmount target = null;
            for (int i = 0; i < OxygenReserve.resources.Count; i++)
            {
                if (!string.Equals(OxygenReserve.resources[i].resourceId, resourceId, StringComparison.Ordinal))
                    continue;
                target = OxygenReserve.resources[i];
                break;
            }
            int normalizedAmount = Mathf.Max(0, amount);
            if (normalizedAmount <= 0)
            {
                if (target != null) OxygenReserve.resources.Remove(target);
                return;
            }
            if (target == null)
            {
                target = new DLWStorageResourceAmount { resourceId = resourceId };
                OxygenReserve.resources.Add(target);
            }
            target.amount = normalizedAmount;
            target.reservedAmount = Mathf.Min(target.reservedAmount, target.amount);
        }

        private void SetImperialResourceAmount(string resourceId, int amount)
        {
            string normalized = DLWImperialStorageResourceCatalog.Normalize(resourceId);
            DLWStorageResourceAmount target = null;
            for (int i = 0; i < ImperialReserve.resources.Count; i++)
            {
                if (string.Equals(ImperialReserve.resources[i].resourceId, normalized, StringComparison.Ordinal))
                {
                    target = ImperialReserve.resources[i];
                    break;
                }
            }
            int normalizedAmount = Mathf.Max(0, amount);
            if (normalizedAmount <= 0)
            {
                if (target != null) ImperialReserve.resources.Remove(target);
                return;
            }
            if (target == null)
            {
                target = new DLWStorageResourceAmount { resourceId = normalized };
                ImperialReserve.resources.Add(target);
            }
            target.amount = normalizedAmount;
            target.reservedAmount = Mathf.Min(target.reservedAmount, target.amount);
        }

        public DLWStorageTransactionResult Execute(in DLWStorageTransferRequest request)
        {
            DLWStorageTransactionResult validation = ValidateRequest(request);
            if (validation.Code != DLWStorageResultCode.Success)
                return validation;

            switch (request.OperationType)
            {
                case DLWStorageOperationType.Deposit:
                    return DepositToPersonal(request);
                case DLWStorageOperationType.Withdraw:
                    return WithdrawFromPersonal(request);
                case DLWStorageOperationType.ContributeToImperialReserve:
                    return ContributeToImperialReserve(request);
                default:
                    return Fail(DLWStorageResultCode.InvalidRequest,
                        "Эта операция подготовлена контрактом, но ещё не включена в первый вертикальный срез.");
            }
        }

        internal DLWStorageTransactionResult ReceiveResourceBeltShipment(string operationId, string resourceId, int quantity)
        {
            string normalizedOperationId = string.IsNullOrWhiteSpace(operationId) ? string.Empty : operationId.Trim();
            string normalizedResourceId = DLWImperialStorageResourceCatalog.Normalize(resourceId);
            if (string.IsNullOrEmpty(normalizedOperationId) || quantity <= 0 ||
                !DLWImperialStorageResourceCatalog.IsSupported(normalizedResourceId))
                return Fail(DLWStorageResultCode.InvalidRequest, "Некорректная поставка Ресурсного пояса.");
            if (IsOperationConfirmed(normalizedOperationId))
                return new DLWStorageTransactionResult(DLWStorageResultCode.DuplicateOperation,
                    "Эта поставка уже принята Хранилищем строительных материалов.", FindOperation(normalizedOperationId));

            DLWStorageResultCode capacity = ImperialReserve.CanAccept(normalizedResourceId, quantity);
            if (capacity != DLWStorageResultCode.Success)
                return CapacityFailure(capacity);
            if (!ImperialReserve.TryAdd(normalizedResourceId, quantity))
                return Fail(DLWStorageResultCode.LocalCommitFailed, "Хранилище строительных материалов не подтвердило приём.");

            DLWStorageTransferRequest request = new DLWStorageTransferRequest(normalizedOperationId,
                DLWStorageOperationType.ReceiveResourceBeltShipment, normalizedResourceId, quantity);
            DLWStorageOperationRecord operation = CreateOperation(request,
                DLWImperialStorageCatalog.ResourceBeltRefineryId,
                DLWImperialStorageCatalog.ConstructionMaterialVaultId);
            RememberConfirmedOperation(operation.operationId);
            profileState.operations.Insert(0, operation);
            TrimOperations();
            SaveProfile();
            SaveImperialReserve();
            RecordChronicle(operation, "ПОСТАВКА РЕСУРСНОГО ПОЯСА ПРИНЯТА",
                ResourceSummary(operation) + " размещён в Хранилище строительных материалов.");
            ImperialReserveChanged?.Invoke();
            return Success(operation, "Поставка принята Хранилищем строительных материалов.");
        }

        internal DLWStorageTransactionResult ReceiveIceReservoirShipment(string operationId, string resourceId, int quantity)
        {
            string normalizedOperationId = string.IsNullOrWhiteSpace(operationId) ? string.Empty : operationId.Trim();
            string normalizedResourceId = DLWImperialStorageResourceCatalog.Normalize(resourceId);
            bool oxygenProduct = normalizedResourceId == DLWSalvageInventoryState.CompressedOxygenResourceId;
            bool waterProduct = normalizedResourceId == DLWSalvageInventoryState.PurifiedTechnicalWaterResourceId ||
                normalizedResourceId == DLWSalvageInventoryState.FuelGasConcentrateResourceId ||
                normalizedResourceId == DLWSalvageInventoryState.AmmoniaRefrigerantResourceId;
            if (string.IsNullOrEmpty(normalizedOperationId) || quantity <= 0 || (!waterProduct && !oxygenProduct))
                return Fail(DLWStorageResultCode.InvalidRequest, "Некорректная поставка Ледяных резервуаров.");
            if (IsOperationConfirmed(normalizedOperationId))
                return new DLWStorageTransactionResult(DLWStorageResultCode.DuplicateOperation,
                    "Эта поставка уже принята Водным хранилищем.", FindOperation(normalizedOperationId));

            DLWStorageCompartmentState destination = oxygenProduct ? OxygenReserve : WaterReserve;
            DLWStorageResultCode capacity = destination.CanAccept(normalizedResourceId, quantity);
            if (capacity != DLWStorageResultCode.Success)
                return CapacityFailure(capacity);
            if (!destination.TryAdd(normalizedResourceId, quantity))
                return Fail(DLWStorageResultCode.LocalCommitFailed,
                    oxygenProduct ? "Кислородное хранилище не подтвердило приём." : "Водное хранилище не подтвердило приём.");

            DLWStorageTransferRequest request = new DLWStorageTransferRequest(normalizedOperationId,
                DLWStorageOperationType.ReceiveIceReservoirShipment, normalizedResourceId, quantity);
            DLWStorageOperationRecord operation = CreateOperation(request,
                DLWImperialStorageCatalog.IceReservoirRefineryId,
                oxygenProduct ? DLWImperialStorageCatalog.OxygenResourceVaultId :
                    DLWImperialStorageCatalog.WaterResourceVaultId);
            RememberConfirmedOperation(operation.operationId);
            profileState.operations.Insert(0, operation);
            TrimOperations();
            SaveProfile();
            SaveImperialReserve();
            RecordChronicle(operation, "ПОСТАВКА ЛЕДЯНЫХ РЕЗЕРВУАРОВ ПРИНЯТА",
                ResourceSummary(operation) + (oxygenProduct
                    ? " размещён в Кислородном хранилище сектора 3."
                    : " размещён в Водном хранилище сектора 3."));
            ImperialReserveChanged?.Invoke();
            return Success(operation, oxygenProduct
                ? "Поставка принята Кислородным хранилищем."
                : "Поставка принята Водным хранилищем.");
        }

        internal DLWStorageTransactionResult ReceiveFarmlandsShipment(string operationId, string resourceId, int quantity)
        {
            string normalizedOperationId = string.IsNullOrWhiteSpace(operationId) ? string.Empty : operationId.Trim();
            string normalizedResourceId = DLWImperialStorageResourceCatalog.Normalize(resourceId);
            bool agriculturalProduct = normalizedResourceId == DLWSalvageInventoryState.FoodResourceId ||
                normalizedResourceId == DLWSalvageInventoryState.MedicinalConcentrateResourceId ||
                normalizedResourceId == DLWSalvageInventoryState.PlantFiberResourceId;
            if (string.IsNullOrEmpty(normalizedOperationId) || quantity <= 0 || !agriculturalProduct)
                return Fail(DLWStorageResultCode.InvalidRequest, "Некорректная поставка Аграрной зоны.");
            if (IsOperationConfirmed(normalizedOperationId))
                return new DLWStorageTransactionResult(DLWStorageResultCode.DuplicateOperation,
                    "Эта поставка уже принята Аграрным хранилищем.", FindOperation(normalizedOperationId));

            DLWStorageResultCode capacity = AgriculturalReserve.CanAccept(normalizedResourceId, quantity);
            if (capacity != DLWStorageResultCode.Success)
                return CapacityFailure(capacity);
            if (!AgriculturalReserve.TryAdd(normalizedResourceId, quantity))
                return Fail(DLWStorageResultCode.LocalCommitFailed, "Аграрное хранилище не подтвердило приём.");

            DLWStorageTransferRequest request = new DLWStorageTransferRequest(normalizedOperationId,
                DLWStorageOperationType.ReceiveFarmlandsShipment, normalizedResourceId, quantity);
            DLWStorageOperationRecord operation = CreateOperation(request,
                DLWImperialStorageCatalog.FarmlandsProcessorId,
                DLWImperialStorageCatalog.AgriculturalProductVaultId);
            RememberConfirmedOperation(operation.operationId);
            profileState.operations.Insert(0, operation);
            TrimOperations();
            SaveProfile();
            SaveImperialReserve();
            RecordChronicle(operation, "ПОСТАВКА АГРАРНОЙ ЗОНЫ ПРИНЯТА",
                ResourceSummary(operation) + " размещён в Аграрном хранилище сектора 3.");
            ImperialReserveChanged?.Invoke();
            return Success(operation, "Поставка принята Аграрным хранилищем.");
        }

        internal bool TryReserveAurionShipMaterials(string operationId, int constructionStone,
            int metalConcentrate, int mineralConcentrate, out string reason)
        {
            string baseId = string.IsNullOrWhiteSpace(operationId) ? string.Empty : operationId.Trim();
            if (string.IsNullOrEmpty(baseId) || constructionStone < 0 || metalConcentrate < 0 || mineralConcentrate < 0)
            {
                reason = "Некорректный заказ верфи «Аурион».";
                return false;
            }

            string[] resources =
            {
                DLWSalvageInventoryState.ConstructionStoneResourceId,
                DLWSalvageInventoryState.MetalConcentrateResourceId,
                DLWSalvageInventoryState.MineralConcentrateResourceId
            };
            int[] amounts = { constructionStone, metalConcentrate, mineralConcentrate };
            string[] suffixes = { "stone", "metal", "mineral" };
            for (int i = 0; i < resources.Length; i++)
            {
                string itemOperationId = baseId + "-" + suffixes[i];
                if (amounts[i] <= 0 || IsOperationConfirmed(itemOperationId))
                    continue;
                if (ImperialReserve.GetAvailableAmount(resources[i]) < amounts[i])
                {
                    reason = "В Хранилище строительных материалов недостаточно ресурса: " +
                        DLWImperialStorageResourceCatalog.GetDisplayName(resources[i]).ToLowerInvariant() + ".";
                    return false;
                }
            }

            for (int i = 0; i < resources.Length; i++)
            {
                string itemOperationId = baseId + "-" + suffixes[i];
                if (amounts[i] <= 0 || IsOperationConfirmed(itemOperationId))
                    continue;
                if (!ImperialReserve.TryRemoveAvailable(resources[i], amounts[i]))
                {
                    reason = "Склад изменился во время резервирования материалов. Повторите заказ.";
                    return false;
                }
                DLWStorageTransferRequest request = new DLWStorageTransferRequest(itemOperationId,
                    DLWStorageOperationType.SendToProduction, resources[i], amounts[i]);
                DLWStorageOperationRecord operation = CreateOperation(request,
                    DLWImperialStorageCatalog.ConstructionMaterialVaultId, "dlw.shipyard.aurion");
                RememberConfirmedOperation(operation.operationId);
                profileState.operations.Insert(0, operation);
            }
            TrimOperations();
            SaveProfile();
            SaveImperialReserve();
            ImperialReserveChanged?.Invoke();
            CosmicPresenceService.Ensure().RecordChronicleEvent(
                CosmicPresenceService.DynastyLegacyWorld,
                "aurion_ship_materials_" + baseId,
                "МАТЕРИАЛЫ ПЕРЕДАНЫ ВЕРФИ «АУРИОН»",
                "Хранилище строительных материалов зарезервировало сырьё для нового гражданского судна сектора 16.");
            reason = "Материалы зарезервированы. Верфь начала производство.";
            return true;
        }

        internal int GetMaximumTransferAmount(DLWStorageOperationType operationType, string resourceId)
        {
            string normalized = DLWImperialStorageResourceCatalog.Normalize(resourceId);
            if (!DLWImperialStorageResourceCatalog.IsSupported(normalized))
                return 0;
            switch (operationType)
            {
                case DLWStorageOperationType.Deposit:
                    return GetPersonalAcceptableAmount(normalized,
                        capsuleCargo.GetResourceTotal(normalized));
                case DLWStorageOperationType.Withdraw:
                    return Mathf.Min(PersonalStorage.GetAvailableAmount(normalized),
                        capsuleCargo.GetAcceptableAmount(normalized, int.MaxValue));
                case DLWStorageOperationType.ContributeToImperialReserve:
                    return normalized == DLWSalvageInventoryState.StoneResourceId
                        ? capsuleCargo.GetResourceTotal(normalized)
                        : 0;
                default:
                    return 0;
            }
        }

        private DLWStorageTransactionResult ValidateRequest(in DLWStorageTransferRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.OperationId) || request.Quantity <= 0 || request.Quantity > 1000)
                return Fail(DLWStorageResultCode.InvalidRequest, "Количество должно быть положительным, а запрос — иметь идентификатор.");
            if (!DLWImperialStorageResourceCatalog.IsSupported(request.ResourceId))
                return Fail(DLWStorageResultCode.UnknownResource, "Этот тип груза не поддерживается открытыми секциями.");

            if (IsOperationConfirmed(request.OperationId))
                return new DLWStorageTransactionResult(DLWStorageResultCode.DuplicateOperation,
                    "Операция уже была подтверждена и не будет выполнена повторно.", FindOperation(request.OperationId));

            DLWStorageAccessDecision access = GeneralAccess;
            if (!access.IsAllowed)
                return Fail(DLWStorageResultCode.AccessDenied, access.Status + ". " + access.Message);
            return new DLWStorageTransactionResult(DLWStorageResultCode.Success, string.Empty);
        }

        private DLWStorageTransactionResult DepositToPersonal(in DLWStorageTransferRequest request)
        {
            if (capsuleCargo.GetResourceTotal(request.ResourceId) < request.Quantity)
                return Fail(DLWStorageResultCode.InsufficientSource, "В грузе капсулы недостаточно выбранного ресурса.");

            DLWStorageResultCode capacity = PersonalStorage.CanAccept(request.ResourceId, request.Quantity);
            if (capacity != DLWStorageResultCode.Success)
                return CapacityFailure(capacity);
            if (!capsuleCargo.TryConsumeResource(request.ResourceId, request.Quantity))
                return Fail(DLWStorageResultCode.LocalCommitFailed, "Грузовая система не подтвердила списание.");
            if (!PersonalStorage.TryAdd(request.ResourceId, request.Quantity))
            {
                capsuleCargo.AddResource(request.ResourceId, request.Quantity);
                return Fail(DLWStorageResultCode.LocalCommitFailed, "Склад не подтвердил приём. Груз возвращён в капсулу.");
            }

            DLWStorageOperationRecord operation = CreateOperation(request, DLWImperialStorageCatalog.CapsuleStorageId,
                DLWImperialStorageCatalog.PersonalStorageId);
            CommitProfileOperation(operation);
            RecordChronicle(operation, "РЕСУРС ПЕРЕДАН НА ЛИЧНЫЙ СКЛАД",
                ResourceSummary(operation) + " помещён в личный склад гражданина.");
            return Success(operation, "Ресурс принят личным складом.");
        }

        private DLWStorageTransactionResult WithdrawFromPersonal(in DLWStorageTransferRequest request)
        {
            if (PersonalStorage.GetAvailableAmount(request.ResourceId) < request.Quantity)
                return Fail(DLWStorageResultCode.InsufficientSource, "На личном складе недостаточно доступного ресурса.");
            if (capsuleCargo.GetAcceptableAmount(request.ResourceId, request.Quantity) != request.Quantity)
                return Fail(DLWStorageResultCode.WeightCapacityExceeded,
                    "Капсула не может принять груз: проверьте свободный вес и четыре грузовых слота.");
            if (!PersonalStorage.TryRemoveAvailable(request.ResourceId, request.Quantity))
                return Fail(DLWStorageResultCode.LocalCommitFailed, "Личный склад не подтвердил выдачу.");

            int added = capsuleCargo.AddResource(request.ResourceId, request.Quantity);
            if (added != request.Quantity)
            {
                if (added > 0)
                    capsuleCargo.TryConsumeResource(request.ResourceId, added);
                PersonalStorage.TryAdd(request.ResourceId, request.Quantity);
                return Fail(DLWStorageResultCode.LocalCommitFailed, "Капсула не приняла груз. Остаток сохранён на складе.");
            }

            DLWStorageOperationRecord operation = CreateOperation(request, DLWImperialStorageCatalog.PersonalStorageId,
                DLWImperialStorageCatalog.CapsuleStorageId);
            CommitProfileOperation(operation);
            RecordChronicle(operation, "РЕСУРС ПОЛУЧЕН ИЗ ЛИЧНОГО СКЛАДА",
                ResourceSummary(operation) + " возвращён в груз капсулы.");
            return Success(operation, "Ресурс выдан в груз капсулы.");
        }

        private DLWStorageTransactionResult ContributeToImperialReserve(in DLWStorageTransferRequest request)
        {
            if (!string.Equals(request.ResourceId, DLWSalvageInventoryState.StoneResourceId, StringComparison.Ordinal))
                return Fail(DLWStorageResultCode.InvalidRequest,
                    "Тестовый вклад «Резерв для восстановления Имперской стены» принимает только камень.");
            if (capsuleCargo.GetResourceTotal(request.ResourceId) < request.Quantity)
                return Fail(DLWStorageResultCode.InsufficientSource, "В грузе капсулы недостаточно камня.");

            DLWStorageResultCode capacity = ImperialReserve.CanAccept(request.ResourceId, request.Quantity);
            if (capacity != DLWStorageResultCode.Success)
                return CapacityFailure(capacity);
            if (!capsuleCargo.TryConsumeResource(request.ResourceId, request.Quantity))
                return Fail(DLWStorageResultCode.LocalCommitFailed, "Грузовая система не подтвердила вклад.");
            if (!ImperialReserve.TryAdd(request.ResourceId, request.Quantity))
            {
                capsuleCargo.AddResource(request.ResourceId, request.Quantity);
                return Fail(DLWStorageResultCode.LocalCommitFailed, "Имперский резерв не подтвердил приём. Камень возвращён.");
            }

            profileState.contributedStone += request.Quantity;
            if (!dynastySession.CompleteImperialStorageContribution(request.OperationId, request.Quantity,
                    DLWImperialStorageCatalog.WallContributionGloryReward,
                    DLWImperialStorageCatalog.WallContributionReputationReward,
                    out DynastyChronicleRecord dynastyRecord))
            {
                profileState.contributedStone -= request.Quantity;
                ImperialReserve.TryRemoveAvailable(request.ResourceId, request.Quantity);
                capsuleCargo.AddResource(request.ResourceId, request.Quantity);
                return Fail(DLWStorageResultCode.LocalCommitFailed, "Награда не подтверждена. Камень возвращён в капсулу.");
            }

            DLWStorageOperationRecord operation = CreateOperation(request, DLWImperialStorageCatalog.CapsuleStorageId,
                DLWImperialStorageCatalog.ImperialReserveId);
            RememberConfirmedOperation(operation.operationId);
            profileState.operations.Insert(0, operation);
            TrimOperations();
            SaveProfile();
            SaveImperialReserve();
            chronicle.RecordChronicleEvent(CosmicPresenceService.DynastyLegacyWorld,
                dynastyRecord.eventKey, dynastyRecord.title, dynastyRecord.body);
            ImperialReserveChanged?.Invoke();
            return Success(operation, "Вклад принят: +2 славы, +1 репутации. Камень нельзя забрать обратно.");
        }

        private int GetPersonalAcceptableAmount(string resourceId, int requestedAmount)
        {
            if (requestedAmount <= 0)
                return 0;
            int unitWeight = DLWImperialStorageResourceCatalog.GetUnitWeight(resourceId);
            int weightCapacity = Mathf.Max(0, PersonalStorage.maximumWeight - PersonalStorage.OccupiedWeight) / unitWeight;
            int currentAmount = PersonalStorage.GetAmount(resourceId);
            int slotsBefore = Mathf.CeilToInt(currentAmount / (float)DLWImperialStorageResourceCatalog.UnitsPerStorageSlot);
            int availableSlots = Mathf.Max(0, PersonalStorage.maximumSlots - PersonalStorage.OccupiedSlots + slotsBefore);
            int slotCapacity = availableSlots * DLWImperialStorageResourceCatalog.UnitsPerStorageSlot - currentAmount;
            return Mathf.Min(requestedAmount, weightCapacity, Mathf.Max(0, slotCapacity));
        }

        private DLWStorageOperationRecord FindOperation(string operationId)
        {
            for (int i = 0; i < profileState.operations.Count; i++)
            {
                if (string.Equals(profileState.operations[i].operationId, operationId, StringComparison.Ordinal))
                    return profileState.operations[i];
            }
            return null;
        }

        private bool IsOperationConfirmed(string operationId)
        {
            for (int i = 0; i < profileState.confirmedOperationIds.Count; i++)
            {
                if (string.Equals(profileState.confirmedOperationIds[i], operationId, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        private void RememberConfirmedOperation(string operationId)
        {
            if (!IsOperationConfirmed(operationId))
                profileState.confirmedOperationIds.Add(operationId);
        }

        private DLWStorageOperationRecord CreateOperation(in DLWStorageTransferRequest request, string source, string destination)
        {
            return new DLWStorageOperationRecord
            {
                operationId = request.OperationId,
                ownerId = ownerId,
                sourceStorageId = source,
                destinationStorageId = destination,
                resourceId = request.ResourceId,
                quantity = request.Quantity,
                totalWeight = request.Quantity * DLWImperialStorageResourceCatalog.GetUnitWeight(request.ResourceId),
                occurredUtcTicks = DateTime.UtcNow.Ticks,
                operationType = request.OperationType,
                confirmed = true
            };
        }

        private void CommitProfileOperation(DLWStorageOperationRecord operation)
        {
            RememberConfirmedOperation(operation.operationId);
            profileState.operations.Insert(0, operation);
            TrimOperations();
            SaveProfile();
            Changed?.Invoke();
        }

        private void RecordChronicle(DLWStorageOperationRecord operation, string title, string body)
        {
            chronicle.RecordChronicleEvent(CosmicPresenceService.DynastyLegacyWorld,
                "imperial_storage_" + operation.operationId, title, body);
        }

        private static string ResourceSummary(DLWStorageOperationRecord operation)
        {
            return DLWImperialStorageResourceCatalog.GetDisplayName(operation.resourceId).ToLowerInvariant() +
                " × " + operation.quantity + " (вес " + operation.totalWeight + ")";
        }

        private void TrimOperations()
        {
            if (profileState.operations.Count > DLWImperialStorageCatalog.MaximumStoredOperations)
                profileState.operations.RemoveRange(DLWImperialStorageCatalog.MaximumStoredOperations,
                    profileState.operations.Count - DLWImperialStorageCatalog.MaximumStoredOperations);
        }

        private void NotifyChanged() => Changed?.Invoke();

        private void ReloadImperialReserve()
        {
            DLWImperialReserveState latest = LoadImperialState();
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(latest), imperialState);
            imperialState.EnsureValid();
            Changed?.Invoke();
        }

        private static DLWPersonalStorageProfileState LoadProfileState(string owner)
        {
            string json = PlayerPrefs.GetString(ProfileStoragePrefix + owner, string.Empty);
            DLWPersonalStorageProfileState state = string.IsNullOrWhiteSpace(json)
                ? null
                : JsonUtility.FromJson<DLWPersonalStorageProfileState>(json);
            state ??= new DLWPersonalStorageProfileState();
            state.EnsureValid(owner);
            return state;
        }

        private static DLWImperialReserveState LoadImperialState()
        {
            string json = PlayerPrefs.GetString(ImperialReserveStorageKey, string.Empty);
            DLWImperialReserveState state = string.IsNullOrWhiteSpace(json)
                ? null
                : JsonUtility.FromJson<DLWImperialReserveState>(json);
            state ??= new DLWImperialReserveState();
            state.EnsureValid();
            return state;
        }

        private void SaveProfile()
        {
            profileState.EnsureValid(ownerId);
            PlayerPrefs.SetString(ProfileStoragePrefix + ownerId, JsonUtility.ToJson(profileState));
            PlayerPrefs.Save();
        }

        private void SaveImperialReserve()
        {
            imperialState.EnsureValid();
            PlayerPrefs.SetString(ImperialReserveStorageKey, JsonUtility.ToJson(imperialState));
            PlayerPrefs.Save();
        }

        private static DLWStorageTransactionResult CapacityFailure(DLWStorageResultCode code)
        {
            string message = code == DLWStorageResultCode.SlotCapacityExceeded
                ? "Не хватает свободных складских слотов."
                : "Превышена максимальная масса хранилища.";
            return Fail(code, message);
        }

        private static DLWStorageTransactionResult Success(DLWStorageOperationRecord operation, string message) =>
            new DLWStorageTransactionResult(DLWStorageResultCode.Success, message, operation);

        private static DLWStorageTransactionResult Fail(DLWStorageResultCode code, string message) =>
            new DLWStorageTransactionResult(code, message);
    }
}
