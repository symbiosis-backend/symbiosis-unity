using System;
using System.Collections.Generic;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    internal enum DLWStorageType
    {
        PersonalCitizen,
        ImperialReserve,
        RestrictedSpecial
    }

    internal enum DLWStorageAccessLevel
    {
        Citizen,
        ImperialAuthority,
        SpecialClearance
    }

    internal enum DLWStorageOperationType
    {
        Deposit,
        Withdraw,
        ContributeToImperialReserve,
        ReceiveOrder,
        SendToProduction,
        CancelReservation,
        ReceiveResourceBeltShipment,
        ReceiveFarmlandsShipment,
        ReceiveIceReservoirShipment
    }

    internal enum DLWStorageResultCode
    {
        Success,
        DuplicateOperation,
        InvalidRequest,
        AccessDenied,
        UnknownResource,
        InsufficientSource,
        SlotCapacityExceeded,
        WeightCapacityExceeded,
        LocalCommitFailed
    }

    [Serializable]
    internal sealed class DLWStorageResourceAmount
    {
        public string resourceId;
        public int amount;
        public int reservedAmount;

        internal void EnsureValid()
        {
            resourceId = DLWImperialStorageResourceCatalog.Normalize(resourceId);
            amount = Mathf.Max(0, amount);
            reservedAmount = Mathf.Clamp(reservedAmount, 0, amount);
        }
    }

    [Serializable]
    internal sealed class DLWStorageCompartmentState
    {
        public string storageId;
        public string ownerId;
        public DLWStorageType storageType;
        public DLWStorageAccessLevel accessLevel;
        public int maximumSlots;
        public int maximumWeight;
        public List<DLWStorageResourceAmount> resources = new List<DLWStorageResourceAmount>();

        internal int OccupiedWeight
        {
            get
            {
                int total = 0;
                for (int i = 0; i < resources.Count; i++)
                    total += resources[i].amount * DLWImperialStorageResourceCatalog.GetUnitWeight(resources[i].resourceId);
                return total;
            }
        }

        internal int OccupiedSlots
        {
            get
            {
                int total = 0;
                for (int i = 0; i < resources.Count; i++)
                    total += Mathf.CeilToInt(resources[i].amount / (float)DLWImperialStorageResourceCatalog.UnitsPerStorageSlot);
                return total;
            }
        }

        internal void EnsureValid(string fallbackStorageId, string fallbackOwnerId, DLWStorageType fallbackType,
            DLWStorageAccessLevel fallbackAccess, int fallbackSlots, int fallbackWeight)
        {
            storageId = string.IsNullOrWhiteSpace(storageId) ? fallbackStorageId : storageId.Trim();
            ownerId = string.IsNullOrWhiteSpace(ownerId) ? fallbackOwnerId : ownerId.Trim();
            storageType = Enum.IsDefined(typeof(DLWStorageType), storageType) ? storageType : fallbackType;
            accessLevel = Enum.IsDefined(typeof(DLWStorageAccessLevel), accessLevel) ? accessLevel : fallbackAccess;
            maximumSlots = Mathf.Max(1, maximumSlots > 0 ? maximumSlots : fallbackSlots);
            maximumWeight = Mathf.Max(1, maximumWeight > 0 ? maximumWeight : fallbackWeight);
            resources ??= new List<DLWStorageResourceAmount>();
            for (int i = resources.Count - 1; i >= 0; i--)
            {
                DLWStorageResourceAmount resource = resources[i];
                if (resource == null)
                {
                    resources.RemoveAt(i);
                    continue;
                }
                resource.EnsureValid();
                if (!DLWImperialStorageResourceCatalog.IsSupported(resource.resourceId) || resource.amount <= 0)
                    resources.RemoveAt(i);
            }
            MergeDuplicates();
        }

        internal int GetAmount(string resourceId)
        {
            DLWStorageResourceAmount resource = Find(resourceId);
            return resource != null ? resource.amount : 0;
        }

        internal int GetAvailableAmount(string resourceId)
        {
            DLWStorageResourceAmount resource = Find(resourceId);
            return resource != null ? Mathf.Max(0, resource.amount - resource.reservedAmount) : 0;
        }

        internal DLWStorageResultCode CanAccept(string resourceId, int amount)
        {
            string normalized = DLWImperialStorageResourceCatalog.Normalize(resourceId);
            if (!DLWImperialStorageResourceCatalog.IsSupported(normalized) || amount <= 0)
                return DLWStorageResultCode.InvalidRequest;

            // All sector 3 vaults are capital strategic reserves. They accept
            // any supported resource without slot or weight restrictions.
            if (IsUnlimitedCapitalReserve())
                return DLWStorageResultCode.Success;

            int addedWeight = amount * DLWImperialStorageResourceCatalog.GetUnitWeight(normalized);
            if (OccupiedWeight + addedWeight > maximumWeight)
                return DLWStorageResultCode.WeightCapacityExceeded;

            int currentAmount = GetAmount(normalized);
            int slotsBefore = Mathf.CeilToInt(currentAmount / (float)DLWImperialStorageResourceCatalog.UnitsPerStorageSlot);
            int slotsAfter = Mathf.CeilToInt((currentAmount + amount) / (float)DLWImperialStorageResourceCatalog.UnitsPerStorageSlot);
            if (OccupiedSlots - slotsBefore + slotsAfter > maximumSlots)
                return DLWStorageResultCode.SlotCapacityExceeded;
            return DLWStorageResultCode.Success;
        }

        private bool IsUnlimitedCapitalReserve()
        {
            return string.Equals(storageId, DLWImperialStorageCatalog.ImperialReserveId,
                       StringComparison.Ordinal) ||
                   string.Equals(storageId, DLWImperialStorageCatalog.WaterResourceVaultId,
                       StringComparison.Ordinal) ||
                   string.Equals(storageId, DLWImperialStorageCatalog.OxygenResourceVaultId,
                       StringComparison.Ordinal) ||
                   string.Equals(storageId, DLWImperialStorageCatalog.AgriculturalProductVaultId,
                       StringComparison.Ordinal);
        }

        internal bool TryAdd(string resourceId, int amount)
        {
            string normalized = DLWImperialStorageResourceCatalog.Normalize(resourceId);
            if (CanAccept(normalized, amount) != DLWStorageResultCode.Success)
                return false;
            DLWStorageResourceAmount resource = Find(normalized);
            if (resource == null)
            {
                resource = new DLWStorageResourceAmount { resourceId = normalized };
                resources.Add(resource);
            }
            resource.amount += amount;
            return true;
        }

        internal bool TryRemoveAvailable(string resourceId, int amount)
        {
            DLWStorageResourceAmount resource = Find(resourceId);
            if (resource == null || amount <= 0 || resource.amount - resource.reservedAmount < amount)
                return false;
            resource.amount -= amount;
            if (resource.amount <= 0)
                resources.Remove(resource);
            return true;
        }

        private DLWStorageResourceAmount Find(string resourceId)
        {
            string normalized = DLWImperialStorageResourceCatalog.Normalize(resourceId);
            for (int i = 0; i < resources.Count; i++)
            {
                if (string.Equals(resources[i].resourceId, normalized, StringComparison.Ordinal))
                    return resources[i];
            }
            return null;
        }

        private void MergeDuplicates()
        {
            for (int i = resources.Count - 1; i >= 0; i--)
            {
                for (int j = 0; j < i; j++)
                {
                    if (!string.Equals(resources[i].resourceId, resources[j].resourceId, StringComparison.Ordinal))
                        continue;
                    resources[j].amount += resources[i].amount;
                    resources[j].reservedAmount += resources[i].reservedAmount;
                    resources[j].EnsureValid();
                    resources.RemoveAt(i);
                    break;
                }
            }
        }
    }

    [Serializable]
    internal sealed class DLWStorageOperationRecord
    {
        public string operationId;
        public string ownerId;
        public string sourceStorageId;
        public string destinationStorageId;
        public string resourceId;
        public int quantity;
        public int totalWeight;
        public long occurredUtcTicks;
        public DLWStorageOperationType operationType;
        public bool confirmed;
    }

    [Serializable]
    internal sealed class DLWPersonalStorageProfileState
    {
        public int version = 1;
        public string ownerId;
        public int contributedStone;
        public DLWStorageCompartmentState personalStorage;
        public List<DLWStorageOperationRecord> operations = new List<DLWStorageOperationRecord>();
        public List<string> confirmedOperationIds = new List<string>();

        internal void EnsureValid(string resolvedOwnerId)
        {
            ownerId = string.IsNullOrWhiteSpace(resolvedOwnerId) ? "device" : resolvedOwnerId.Trim();
            contributedStone = Mathf.Max(0, contributedStone);
            personalStorage ??= new DLWStorageCompartmentState();
            personalStorage.EnsureValid(DLWImperialStorageCatalog.PersonalStorageId, ownerId,
                DLWStorageType.PersonalCitizen, DLWStorageAccessLevel.Citizen,
                DLWImperialStorageCatalog.PersonalMaximumSlots, DLWImperialStorageCatalog.PersonalMaximumWeight);
            operations ??= new List<DLWStorageOperationRecord>();
            confirmedOperationIds ??= new List<string>();
            for (int i = operations.Count - 1; i >= 0; i--)
            {
                if (operations[i] == null || string.IsNullOrWhiteSpace(operations[i].operationId))
                    operations.RemoveAt(i);
                else if (!confirmedOperationIds.Contains(operations[i].operationId))
                    confirmedOperationIds.Add(operations[i].operationId);
            }
            for (int i = confirmedOperationIds.Count - 1; i >= 0; i--)
            {
                string operationId = confirmedOperationIds[i];
                if (string.IsNullOrWhiteSpace(operationId))
                {
                    confirmedOperationIds.RemoveAt(i);
                    continue;
                }
                operationId = operationId.Trim();
                confirmedOperationIds[i] = operationId;
                for (int j = 0; j < i; j++)
                {
                    if (!string.Equals(confirmedOperationIds[j], operationId, StringComparison.Ordinal))
                        continue;
                    confirmedOperationIds.RemoveAt(i);
                    break;
                }
            }
            if (operations.Count > DLWImperialStorageCatalog.MaximumStoredOperations)
                operations.RemoveRange(DLWImperialStorageCatalog.MaximumStoredOperations,
                    operations.Count - DLWImperialStorageCatalog.MaximumStoredOperations);
        }
    }

    [Serializable]
    internal sealed class DLWImperialReserveState
    {
        public int version = 1;
        public DLWStorageCompartmentState reserve;
        public DLWStorageCompartmentState waterReserve;
        public DLWStorageCompartmentState oxygenReserve;
        public DLWStorageCompartmentState agriculturalReserve;

        internal void EnsureValid()
        {
            reserve ??= new DLWStorageCompartmentState();
            reserve.EnsureValid(DLWImperialStorageCatalog.ImperialReserveId, "imperial_authority",
                DLWStorageType.ImperialReserve, DLWStorageAccessLevel.ImperialAuthority,
                DLWImperialStorageCatalog.ImperialMaximumSlots, DLWImperialStorageCatalog.ImperialMaximumWeight);
            waterReserve ??= new DLWStorageCompartmentState();
            waterReserve.EnsureValid(DLWImperialStorageCatalog.WaterResourceVaultId, "imperial_authority",
                DLWStorageType.ImperialReserve, DLWStorageAccessLevel.ImperialAuthority,
                DLWImperialStorageCatalog.WaterMaximumSlots, DLWImperialStorageCatalog.WaterMaximumWeight);
            oxygenReserve ??= new DLWStorageCompartmentState();
            oxygenReserve.EnsureValid(DLWImperialStorageCatalog.OxygenResourceVaultId, "imperial_authority",
                DLWStorageType.ImperialReserve, DLWStorageAccessLevel.ImperialAuthority,
                DLWImperialStorageCatalog.WaterMaximumSlots, DLWImperialStorageCatalog.WaterMaximumWeight);
            int legacyOxygen = waterReserve.GetAmount(DLWSalvageInventoryState.CompressedOxygenResourceId);
            if (legacyOxygen > 0)
            {
                for (int i = waterReserve.resources.Count - 1; i >= 0; i--)
                {
                    if (string.Equals(waterReserve.resources[i].resourceId,
                        DLWSalvageInventoryState.CompressedOxygenResourceId, StringComparison.Ordinal))
                        waterReserve.resources.RemoveAt(i);
                }
                oxygenReserve.TryAdd(DLWSalvageInventoryState.CompressedOxygenResourceId, legacyOxygen);
            }
            agriculturalReserve ??= new DLWStorageCompartmentState();
            agriculturalReserve.EnsureValid(DLWImperialStorageCatalog.AgriculturalProductVaultId, "imperial_authority",
                DLWStorageType.ImperialReserve, DLWStorageAccessLevel.ImperialAuthority,
                DLWImperialStorageCatalog.AgriculturalMaximumSlots, DLWImperialStorageCatalog.AgriculturalMaximumWeight);
        }
    }

    internal readonly struct DLWStorageTransferRequest
    {
        internal readonly string OperationId;
        internal readonly DLWStorageOperationType OperationType;
        internal readonly string ResourceId;
        internal readonly int Quantity;

        internal DLWStorageTransferRequest(string operationId, DLWStorageOperationType operationType,
            string resourceId, int quantity)
        {
            OperationId = operationId;
            OperationType = operationType;
            ResourceId = DLWImperialStorageResourceCatalog.Normalize(resourceId);
            Quantity = quantity;
        }
    }

    internal readonly struct DLWStorageTransactionResult
    {
        internal readonly DLWStorageResultCode Code;
        internal readonly string Message;
        internal readonly DLWStorageOperationRecord Operation;
        internal bool Success => Code == DLWStorageResultCode.Success;

        internal DLWStorageTransactionResult(DLWStorageResultCode code, string message,
            DLWStorageOperationRecord operation = null)
        {
            Code = code;
            Message = message ?? string.Empty;
            Operation = operation;
        }
    }

    internal readonly struct DLWStorageAccessDecision
    {
        internal readonly bool IsAllowed;
        internal readonly string Status;
        internal readonly string Message;

        internal DLWStorageAccessDecision(bool isAllowed, string status, string message)
        {
            IsAllowed = isAllowed;
            Status = status;
            Message = message;
        }
    }

    internal readonly struct DLWStorageReservationRequest
    {
        internal readonly string RequestId;
        internal readonly string ProductionLocationId;
        internal readonly string ResourceId;
        internal readonly int Quantity;

        internal DLWStorageReservationRequest(string requestId, string productionLocationId,
            string resourceId, int quantity)
        {
            RequestId = requestId;
            ProductionLocationId = productionLocationId;
            ResourceId = resourceId;
            Quantity = quantity;
        }
    }

    internal interface IDLWStorageReservationAuthority
    {
        DLWStorageTransactionResult Reserve(in DLWStorageReservationRequest request);
        DLWStorageTransactionResult ConfirmDelivery(string requestId);
        DLWStorageTransactionResult Cancel(string requestId);
    }

    internal static class DLWImperialStorageCatalog
    {
        internal const string CapsuleStorageId = "capsule_cargo";
        internal const string PersonalStorageId = "imperial_storage.personal";
        internal const string ImperialReserveId = "imperial_storage.reserve";
        internal const string ConstructionMaterialVaultId = "imperial_storage.construction_materials";
        internal const string WaterResourceVaultId = "imperial_storage.water_resources";
        internal const string OxygenResourceVaultId = "imperial_storage.oxygen_reserve";
        internal const string AgriculturalProductVaultId = "imperial_storage.agricultural_products";
        internal const string ResourceBeltRefineryId = "resource_belt.refinery";
        internal const string IceReservoirRefineryId = "ice_reservoir.refinery";
        internal const string FarmlandsProcessorId = "farmlands.agricultural_processor";
        internal const string CraftsmenShipyardsLocationId = "11";
        internal const string WallRestorationOrderId = "imperial_wall_restoration_reserve";
        internal const int PersonalMaximumSlots = 12;
        internal const int PersonalMaximumWeight = 600;
        internal const int ImperialMaximumSlots = 1000;
        internal const int ImperialMaximumWeight = 100000;
        internal const int WaterMaximumSlots = 600;
        internal const int WaterMaximumWeight = 50000;
        internal const int AgriculturalMaximumSlots = 600;
        internal const int AgriculturalMaximumWeight = 40000;
        internal const int MaximumStoredOperations = 96;
        internal const int WallContributionGloryReward = 2;
        internal const int WallContributionReputationReward = 1;
    }

    internal static class DLWImperialStorageResourceCatalog
    {
        internal const int UnitsPerStorageSlot = 25;
        private static readonly string[] SupportedIds =
        {
            "carbonaceous_rock", "sulfide_ore", "phosphate_rock",
            "carbon_concentrate", "sulfide_concentrate", "phosphate_concentrate",
            DLWSalvageInventoryState.StoneResourceId,
            DLWSalvageInventoryState.MetalOreResourceId,
            DLWSalvageInventoryState.MineralRegolithResourceId,
            DLWSalvageInventoryState.ConstructionStoneResourceId,
            DLWSalvageInventoryState.MetalConcentrateResourceId,
            DLWSalvageInventoryState.MineralConcentrateResourceId,
            DLWSalvageInventoryState.MetalScrapResourceId,
            DLWSalvageInventoryState.WaterIceResourceId,
            DLWSalvageInventoryState.GasClathrateIceResourceId,
            DLWSalvageInventoryState.AmmoniaCryoIceResourceId,
            DLWSalvageInventoryState.PurifiedTechnicalWaterResourceId,
            DLWSalvageInventoryState.FuelGasConcentrateResourceId,
            DLWSalvageInventoryState.AmmoniaRefrigerantResourceId,
            DLWSalvageInventoryState.CompressedOxygenResourceId,
            DLWSalvageInventoryState.CropBiomassResourceId,
            DLWSalvageInventoryState.MedicinalBiomassResourceId,
            DLWSalvageInventoryState.TechnicalBiomassResourceId,
            DLWSalvageInventoryState.FoodResourceId,
            DLWSalvageInventoryState.MedicinalConcentrateResourceId,
            DLWSalvageInventoryState.PlantFiberResourceId
        };

        internal static IReadOnlyList<string> SupportedResourceIds => SupportedIds;
        internal static string Normalize(string resourceId) => string.IsNullOrWhiteSpace(resourceId)
            ? string.Empty
            : resourceId.Trim().ToLowerInvariant();
        internal static int GetUnitWeight(string resourceId) => DLWSalvageInventoryState.GetUnitWeight(resourceId);
        internal static string GetDisplayName(string resourceId) => DLWSalvageInventoryState.GetResourceDisplayName(resourceId);

        internal static bool IsSupported(string resourceId)
        {
            string normalized = Normalize(resourceId);
            for (int i = 0; i < SupportedIds.Length; i++)
            {
                if (string.Equals(SupportedIds[i], normalized, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }
    }

    internal static class DLWImperialStorageAccessPolicy
    {
        private const int MinimumReputation = -20;

        internal static DLWStorageAccessDecision Evaluate(bool specialSection)
        {
            DLWTransitAccessProfile profile = DLWTransitAccessProfileProvider.GetLocalTestProfile();
            if (profile.IsWanted)
                return Denied("ДОСТУП ЗАБЛОКИРОВАН · РОЗЫСК",
                    "Станция досмотра перевела секцию в режим предупреждения. Автоматическая атака не активна.");
            if (!profile.IsCitizen)
                return Denied("ТРЕБУЕТСЯ ГРАЖДАНСТВО", "Личный склад доступен только гражданам Империи.");
            if (!profile.IsImperialAffiliated)
                return Denied("НЕ ПОДТВЕРЖДЕНА ПРИНАДЛЕЖНОСТЬ",
                    "Имперская служба учёта не подтвердила принадлежность профиля.");
            if (profile.Reputation < MinimumReputation && !profile.HasStoryClearance)
                return Denied("НЕДОСТАТОЧНАЯ РЕПУТАЦИЯ", "Доступ ограничен до восстановления благонадёжности.");
            if (specialSection)
                return Denied("ЗАКРЫТАЯ СЕКЦИЯ", "Особые и редкие ресурсы пока законсервированы Имперской службой.");
            return new DLWStorageAccessDecision(true, "ДОСТУП ПОДТВЕРЖДЁН",
                "Гражданский склад и передача в Имперский резерв разрешены.");
        }

        private static DLWStorageAccessDecision Denied(string status, string message) =>
            new DLWStorageAccessDecision(false, status, message);
    }
}
