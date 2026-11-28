using System;
using System.Collections.Generic;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    internal enum DLWProductionOrderState
    {
        Queued,
        InProgress,
        InTransit,
        ReadyForPickup,
        Completed,
        Cancelled,
        Failed
    }

    [Serializable]
    internal sealed class DLWRecipeIngredient
    {
        public string resourceId;
        public int amount;

        internal DLWRecipeIngredient(string id, int requiredAmount)
        {
            resourceId = id;
            amount = Mathf.Max(1, requiredAmount);
        }
    }

    [Serializable]
    internal sealed class DLWProductionRecipe
    {
        public string recipeId;
        public string displayName;
        public string description;
        public string outputItemId;
        public string outputDisplayName;
        public int outputAmount;
        public int durationSeconds;
        public List<DLWRecipeIngredient> ingredients;
    }

    [Serializable]
    internal sealed class DLWProductionOrder
    {
        public string orderId;
        public string recipeId;
        public long startedUtcTicks;
        public long completesUtcTicks;
        public int quantity;
        public string state;
        public string ownerId;
        public string pickupLocationId;
        public int primaryResourceBalanceBefore;
        public bool ingredientsReserved;
        public bool completionChronicleRecorded;
        public int outputBalanceBefore;
        public bool pickupStarted;
        public bool outputGranted;
        public int deploymentStage;
        public long deploymentStartedUtcTicks;
        public long deploymentEndsUtcTicks;
        public int deployedShipId;

        internal DLWProductionOrderState State
        {
            get => Enum.TryParse(state, true, out DLWProductionOrderState parsed)
                ? parsed
                : DLWProductionOrderState.Failed;
            set => state = value.ToString();
        }
    }

    [Serializable]
    internal sealed class DLWProductionProfileState
    {
        public int schemaVersion = 1;
        public List<DLWProductionOrder> orders = new List<DLWProductionOrder>();

        internal void EnsureValid()
        {
            schemaVersion = Mathf.Max(1, schemaVersion);
            orders ??= new List<DLWProductionOrder>();
            orders.RemoveAll(order => order == null || string.IsNullOrWhiteSpace(order.orderId));
            if (orders.Count > 16)
                orders.RemoveRange(0, orders.Count - 16);
        }
    }

    /// <summary>
    /// Boundary for the future server-authoritative implementation. The local prototype is the
    /// only implementation for now; UI and station visuals never mutate inventory directly.
    /// </summary>
    internal interface IDLWProductionAuthority
    {
        bool CanStart(DLWProductionRecipe recipe, int quantity, out string reason);
        bool TryReserveIngredients(DLWProductionRecipe recipe, int quantity, out string reason);
        bool TryGrantOutput(DLWProductionRecipe recipe, int quantity, out string reason);
    }

    internal interface IDLWProductionClock
    {
        long UtcNowTicks { get; }
    }

    internal sealed class DLWLocalProductionClock : IDLWProductionClock
    {
        public long UtcNowTicks => TimeService.GetUtcNowTicks();
    }

    internal sealed class DLWLocalProductionAuthority : IDLWProductionAuthority
    {
        private readonly DLWSalvageInventoryState inventory;

        internal DLWLocalProductionAuthority(DLWSalvageInventoryState existingInventory)
        {
            inventory = existingInventory;
        }

        internal DLWSalvageInventoryState Inventory => inventory;

        public bool CanStart(DLWProductionRecipe recipe, int quantity, out string reason)
        {
            if (recipe == null || quantity <= 0)
            {
                reason = "Рецепт недоступен.";
                return false;
            }

            for (int i = 0; i < recipe.ingredients.Count; i++)
            {
                DLWRecipeIngredient ingredient = recipe.ingredients[i];
                int required = ingredient.amount * quantity;
                if (inventory.GetResourceTotal(ingredient.resourceId) >= required)
                    continue;
                reason = "Недостаточно: " + DLWSalvageInventoryState.GetResourceDisplayName(ingredient.resourceId).ToLowerInvariant() + ".";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public bool TryReserveIngredients(DLWProductionRecipe recipe, int quantity, out string reason)
        {
            if (!CanStart(recipe, quantity, out reason))
                return false;

            // The first vertical slice has one ingredient. This loop remains compatible with
            // multi-resource recipes; validation is completed before any resource is consumed.
            for (int i = 0; i < recipe.ingredients.Count; i++)
            {
                DLWRecipeIngredient ingredient = recipe.ingredients[i];
                if (inventory.TryConsumeResource(ingredient.resourceId, ingredient.amount * quantity))
                    continue;
                reason = "Материалы изменились. Повторите проверку заказа.";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public bool TryGrantOutput(DLWProductionRecipe recipe, int quantity, out string reason)
        {
            if (recipe == null || quantity <= 0)
            {
                reason = "Результат заказа недоступен.";
                return false;
            }

            int requested = recipe.outputAmount * quantity;
            if (inventory.GetAcceptableAmount(recipe.outputItemId, requested) < requested)
            {
                reason = "В грузовом инвентаре нет места. Освободите ячейку и повторите получение.";
                return false;
            }

            int granted = inventory.AddResource(recipe.outputItemId, requested);
            if (granted != requested)
            {
                if (granted > 0)
                    inventory.TryConsumeResource(recipe.outputItemId, granted);
                reason = "Не удалось безопасно передать изделие в инвентарь.";
                return false;
            }

            reason = string.Empty;
            return true;
        }
    }

    [Serializable]
    internal sealed class DLWImperialProductionRequestDefinition
    {
        public string requestId;
        public string title;
        public string recipeId;
        public int quantity;
        public string destinationId;
    }

    internal static class DLWImperialProductionRequestCatalog
    {
        internal static readonly DLWImperialProductionRequestDefinition[] PreparedRequests =
        {
            new DLWImperialProductionRequestDefinition
            {
                requestId = "imperial_garrison_repair_kits",
                title = "Ремонтные комплекты для гарнизона",
                recipeId = DLWCraftsmenProductionCatalog.RepairKitRecipeId,
                quantity = 6,
                destinationId = "imperial_garrison"
            }
        };
    }

    internal static class DLWCraftsmenProductionCatalog
    {
        internal const string RepairKitRecipeId = "dlw.repair_kit";
        internal const string MiningShipRecipeId = "dlw.aurion.mining_ship";
        internal const string CargoShipRecipeId = "dlw.aurion.cargo_ship";
        internal const string RepairKitItemId = DLWSalvageInventoryState.RepairKitResourceId;
        internal const string CentralShipyardPickupId = "dlw.craftsmen.central_shipyard";
        internal const int RepairKitMetalCost = 8;
        internal const int RepairKitDurationSeconds = 45;
        internal const int MiningShipStoneCost = 40;
        internal const int MiningShipMetalCost = 70;
        internal const int MiningShipMineralCost = 30;
        internal const int CargoShipStoneCost = 60;
        internal const int CargoShipMetalCost = 90;
        internal const int CargoShipMineralCost = 40;

        internal static readonly DLWProductionRecipe RepairKit = new DLWProductionRecipe
        {
            recipeId = RepairKitRecipeId,
            displayName = "Ремонтный комплект",
            description = "Универсальный набор для полевого обслуживания капсул, убежищ, механизмов и корабельных узлов.",
            outputItemId = RepairKitItemId,
            outputDisplayName = "Ремонтный комплект",
            outputAmount = 1,
            durationSeconds = RepairKitDurationSeconds,
            ingredients = new List<DLWRecipeIngredient>
            {
                new DLWRecipeIngredient(DLWSalvageInventoryState.MetalScrapResourceId, RepairKitMetalCost)
            }
        };

        internal static readonly DLWProductionRecipe MiningShip = new DLWProductionRecipe
        {
            recipeId = MiningShipRecipeId,
            displayName = "Добывающий корабль «Старатель»",
            description = "Автономное гражданское судно для добычи и доставки сырья к перерабатывающему комплексу «Ковчег Сплава».",
            outputItemId = "dlw.resource_belt.mining_ship",
            outputDisplayName = "Добывающий корабль «Старатель»",
            outputAmount = 1,
            durationSeconds = 90,
            ingredients = new List<DLWRecipeIngredient>
            {
                new DLWRecipeIngredient(DLWSalvageInventoryState.ConstructionStoneResourceId, MiningShipStoneCost),
                new DLWRecipeIngredient(DLWSalvageInventoryState.MetalConcentrateResourceId, MiningShipMetalCost),
                new DLWRecipeIngredient(DLWSalvageInventoryState.MineralConcentrateResourceId, MiningShipMineralCost)
            }
        };

        internal static readonly DLWProductionRecipe CargoShip = new DLWProductionRecipe
        {
            recipeId = CargoShipRecipeId,
            displayName = "Грузовое судно «Магистраль»",
            description = "Тяжёлое судно для вывоза готовых стройматериалов по маршруту 16 → ARGUS FERRUM → 11 → Имперское хранилище №3.",
            outputItemId = "dlw.resource_belt.cargo_ship",
            outputDisplayName = "Грузовое судно «Магистраль»",
            outputAmount = 1,
            durationSeconds = 120,
            ingredients = new List<DLWRecipeIngredient>
            {
                new DLWRecipeIngredient(DLWSalvageInventoryState.ConstructionStoneResourceId, CargoShipStoneCost),
                new DLWRecipeIngredient(DLWSalvageInventoryState.MetalConcentrateResourceId, CargoShipMetalCost),
                new DLWRecipeIngredient(DLWSalvageInventoryState.MineralConcentrateResourceId, CargoShipMineralCost)
            }
        };

        internal static bool IsShipRecipe(string recipeId)
        {
            return string.Equals(recipeId, MiningShipRecipeId, StringComparison.Ordinal) ||
                string.Equals(recipeId, CargoShipRecipeId, StringComparison.Ordinal);
        }

        internal static DLWProductionRecipe Get(string recipeId)
        {
            if (string.Equals(recipeId, RepairKitRecipeId, StringComparison.Ordinal)) return RepairKit;
            if (string.Equals(recipeId, MiningShipRecipeId, StringComparison.Ordinal)) return MiningShip;
            if (string.Equals(recipeId, CargoShipRecipeId, StringComparison.Ordinal)) return CargoShip;
            return null;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWCraftsmenProductionService : MonoBehaviour
    {
        private const string StoragePrefix = "DynastyLegacy.CraftsmenProduction.v1.";
        private const float PollIntervalSeconds = 0.25f;

        internal static DLWCraftsmenProductionService I { get; private set; }
        internal event Action Changed;

        private DLWProductionProfileState state;
        private DLWLocalProductionAuthority localAuthority;
        private readonly IDLWProductionClock clock = new DLWLocalProductionClock();
        private string loadedOwnerId = string.Empty;
        private float nextPollAt;

        internal DLWProductionRecipe RepairKitRecipe => DLWCraftsmenProductionCatalog.RepairKit;
        internal DLWProductionRecipe MiningShipRecipe => DLWCraftsmenProductionCatalog.MiningShip;
        internal DLWProductionRecipe CargoShipRecipe => DLWCraftsmenProductionCatalog.CargoShip;
        internal DLWSalvageInventoryState Materials => localAuthority?.Inventory;
        internal int RepairKitCount => localAuthority != null
            ? localAuthority.Inventory.GetResourceTotal(DLWSalvageInventoryState.RepairKitResourceId)
            : 0;

        internal void RefreshMaterials()
        {
            localAuthority = new DLWLocalProductionAuthority(DLWSalvageInventoryState.Load());
        }

        internal static DLWCraftsmenProductionService Ensure()
        {
            if (I != null)
                return I;

            DLWCraftsmenProductionService existing = FindAnyObjectByType<DLWCraftsmenProductionService>(FindObjectsInactive.Include);
            if (existing != null)
            {
                I = existing;
                return existing;
            }

            GameObject host = new GameObject("DLWCraftsmenProductionService");
            PersistentObjectUtility.DontDestroyOnLoad(host);
            return host.AddComponent<DLWCraftsmenProductionService>();
        }

        private void Awake()
        {
            if (I != null && I != this)
            {
                Destroy(gameObject);
                return;
            }

            I = this;
            PersistentObjectUtility.DontDestroyOnLoad(gameObject);
            ResolveOwner(true);
        }

        private void Update()
        {
            if (Time.unscaledTime < nextPollAt)
                return;
            nextPollAt = Time.unscaledTime + PollIntervalSeconds;
            ResolveOwner(false);
            ReconcileCompletion();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                Save();
            else
                ReconcileCompletion();
        }

        private void OnDestroy()
        {
            if (I != this)
                return;
            Save();
            I = null;
        }

        internal DLWProductionOrder GetActiveOrder()
        {
            if (state?.orders == null)
                return null;
            for (int i = state.orders.Count - 1; i >= 0; i--)
            {
                DLWProductionOrder order = state.orders[i];
                if (order.State == DLWProductionOrderState.Queued ||
                    order.State == DLWProductionOrderState.InProgress ||
                    order.State == DLWProductionOrderState.InTransit ||
                    order.State == DLWProductionOrderState.ReadyForPickup)
                    return order;
            }
            return null;
        }

        internal int GetRemainingSeconds(DLWProductionOrder order)
        {
            if (order == null || order.State == DLWProductionOrderState.ReadyForPickup || order.State == DLWProductionOrderState.Completed)
                return 0;
            long targetTicks = order.State == DLWProductionOrderState.InTransit
                ? order.deploymentEndsUtcTicks
                : order.completesUtcTicks;
            long remainingTicks = Math.Max(0L, targetTicks - clock.UtcNowTicks);
            return Mathf.CeilToInt((float)TimeSpan.FromTicks(remainingTicks).TotalSeconds);
        }

        internal float GetDeploymentProgress01(DLWProductionOrder order)
        {
            if (order == null || order.State != DLWProductionOrderState.InTransit)
                return 0f;
            long duration = Math.Max(1L, order.deploymentEndsUtcTicks - order.deploymentStartedUtcTicks);
            return Mathf.Clamp01((clock.UtcNowTicks - order.deploymentStartedUtcTicks) / (float)duration);
        }

        internal bool CanStartShip(DLWProductionRecipe recipe, out string reason)
        {
            ResolveOwner(false);
            if (recipe == null || !DLWCraftsmenProductionCatalog.IsShipRecipe(recipe.recipeId))
            {
                reason = "Этот проект судна недоступен верфи «Аурион».";
                return false;
            }
            PlayerProfile profile = ProfileService.I != null ? ProfileService.I.Current : null;
            if (profile == null || string.IsNullOrWhiteSpace(profile.Id))
            {
                reason = "Профиль игрока ещё не готов.";
                return false;
            }
            if (GetActiveOrder() != null)
            {
                reason = "На верфи уже выполняется один заказ.";
                return false;
            }
            bool heavy = string.Equals(recipe.recipeId, DLWCraftsmenProductionCatalog.CargoShipRecipeId, StringComparison.Ordinal);
            if (!DLWAurionFleetRegistry.CanReserve(heavy, out reason))
                return false;
            using (DLWImperialStorageService storage = new DLWImperialStorageService())
            {
                for (int i = 0; i < recipe.ingredients.Count; i++)
                {
                    DLWRecipeIngredient ingredient = recipe.ingredients[i];
                    if (storage.ImperialReserve.GetAvailableAmount(ingredient.resourceId) >= ingredient.amount)
                        continue;
                    reason = "Хранилищу строительных материалов не хватает: " +
                        DLWImperialStorageResourceCatalog.GetDisplayName(ingredient.resourceId).ToLowerInvariant() + ".";
                    return false;
                }
            }
            reason = string.Empty;
            return true;
        }

        internal bool TryStartShip(DLWProductionRecipe recipe, out string reason)
        {
            if (!CanStartShip(recipe, out reason))
                return false;
            string orderId = Guid.NewGuid().ToString("N");
            bool heavy = string.Equals(recipe.recipeId, DLWCraftsmenProductionCatalog.CargoShipRecipeId, StringComparison.Ordinal);
            int stone = recipe.ingredients.Find(value => value.resourceId == DLWSalvageInventoryState.ConstructionStoneResourceId)?.amount ?? 0;
            int metal = recipe.ingredients.Find(value => value.resourceId == DLWSalvageInventoryState.MetalConcentrateResourceId)?.amount ?? 0;
            int mineral = recipe.ingredients.Find(value => value.resourceId == DLWSalvageInventoryState.MineralConcentrateResourceId)?.amount ?? 0;
            long started = clock.UtcNowTicks;
            DLWProductionOrder order = new DLWProductionOrder
            {
                orderId = orderId,
                recipeId = recipe.recipeId,
                startedUtcTicks = started,
                completesUtcTicks = started + TimeSpan.FromSeconds(recipe.durationSeconds).Ticks,
                quantity = 1,
                ownerId = loadedOwnerId,
                pickupLocationId = DynastyDistrictCatalog.ResourceFieldsScene,
                ingredientsReserved = false,
                completionChronicleRecorded = false,
                deploymentStage = 0
            };
            order.State = DLWProductionOrderState.Queued;
            state.orders.Add(order);
            Save();
            using (DLWImperialStorageService storage = new DLWImperialStorageService())
            {
                if (!storage.TryReserveAurionShipMaterials("aurion-" + orderId, stone, metal, mineral, out reason))
                {
                    order.State = DLWProductionOrderState.Failed;
                    SaveAndNotify();
                    return false;
                }
            }
            order.deployedShipId = DLWAurionFleetRegistry.ReserveShip(orderId, heavy);
            if (order.deployedShipId <= 0)
            {
                order.State = DLWProductionOrderState.Failed;
                reason = "Реестр флота не смог выдать бортовой номер.";
                SaveAndNotify();
                return false;
            }
            order.ingredientsReserved = true;
            order.State = DLWProductionOrderState.InProgress;
            SaveAndNotify();
            CosmicPresenceService.Ensure().RecordChronicleEvent(
                CosmicPresenceService.DynastyLegacyWorld,
                "aurion_ship_order_" + order.orderId,
                "ВЕРФЬ «АУРИОН» ПРИНЯЛА ЗАКАЗ",
                recipe.outputDisplayName + " заложен в секторе 11. После выпуска борт направится по маршруту 11 → ARGUS FERRUM → 16.");
            reason = "Заказ принят. Материалы переданы из Имперского хранилища.";
            return true;
        }

        internal bool CanStartRepairKit(out string reason)
        {
            ResolveOwner(false);
            PlayerProfile profile = ProfileService.I != null ? ProfileService.I.Current : null;
            if (profile == null || string.IsNullOrWhiteSpace(profile.Id))
            {
                reason = "Профиль игрока ещё не готов. Повторите попытку после загрузки профиля.";
                return false;
            }
            if (GetActiveOrder() != null)
            {
                reason = "На верфи уже выполняется один заказ.";
                return false;
            }
            return localAuthority.CanStart(RepairKitRecipe, 1, out reason);
        }

        internal bool TryStartRepairKit(out string reason)
        {
            ResolveOwner(false);
            RefreshMaterials();
            if (!CanStartRepairKit(out reason))
                return false;

            int balanceBefore = localAuthority.Inventory.GetResourceTotal(DLWSalvageInventoryState.MetalScrapResourceId);
            long started = clock.UtcNowTicks;
            DLWProductionOrder order = new DLWProductionOrder
            {
                orderId = Guid.NewGuid().ToString("N"),
                recipeId = RepairKitRecipe.recipeId,
                startedUtcTicks = started,
                completesUtcTicks = started + TimeSpan.FromSeconds(RepairKitRecipe.durationSeconds).Ticks,
                quantity = 1,
                ownerId = loadedOwnerId,
                pickupLocationId = DLWCraftsmenProductionCatalog.CentralShipyardPickupId,
                primaryResourceBalanceBefore = balanceBefore,
                ingredientsReserved = false,
                completionChronicleRecorded = false
            };
            order.State = DLWProductionOrderState.Queued;
            state.orders.Add(order);
            Save();
            if (!localAuthority.TryReserveIngredients(RepairKitRecipe, 1, out reason))
            {
                order.State = DLWProductionOrderState.Failed;
                SaveAndNotify();
                return false;
            }
            order.ingredientsReserved = true;
            order.State = DLWProductionOrderState.InProgress;
            SaveAndNotify();
            CosmicPresenceService.Ensure().RecordChronicleEvent(
                CosmicPresenceService.DynastyLegacyWorld,
                "craftsmen_order_started_" + order.orderId,
                "ЗАКАЗ ПРИНЯТ РЕМЕСЛЕННЫМИ ВЕРФЯМИ",
                "Центральная сборочная верфь начала производство предмета «Ремонтный комплект». Материалы зарезервированы.");
            reason = "Производство запущено.";
            return true;
        }

        internal bool TryCollectActiveOrder(out string reason)
        {
            RefreshMaterials();
            ReconcileCompletion();
            DLWProductionOrder order = GetActiveOrder();
            if (order == null || order.State != DLWProductionOrderState.ReadyForPickup)
            {
                reason = "Готового заказа пока нет.";
                return false;
            }

            DLWProductionRecipe recipe = DLWCraftsmenProductionCatalog.Get(order.recipeId);
            if (recipe == null)
            {
                reason = "Рецепт активного заказа больше не найден.";
                return false;
            }
            order.outputBalanceBefore = localAuthority.Inventory.GetResourceTotal(recipe.outputItemId);
            order.pickupStarted = true;
            Save();
            if (!localAuthority.TryGrantOutput(recipe, order.quantity, out reason))
            {
                order.pickupStarted = false;
                SaveAndNotify();
                return false;
            }

            order.outputGranted = true;
            order.pickupStarted = false;
            order.State = DLWProductionOrderState.Completed;
            SaveAndNotify();
            CosmicPresenceService.Ensure().RecordChronicleEvent(
                CosmicPresenceService.DynastyLegacyWorld,
                "craftsmen_order_collected_" + order.orderId,
                "ИЗДЕЛИЕ ПОЛУЧЕНО НА ВЕРФИ",
                "Получен предмет «" + recipe.outputDisplayName + "». Результат передан в грузовой инвентарь капсулы.");
            reason = "Ремонтный комплект получен.";
            return true;
        }

        internal bool TryConsumeRepairKits(int amount, out string reason)
        {
            ResolveOwner(false);
            RefreshMaterials();
            if (amount <= 0)
            {
                reason = "Количество должно быть положительным.";
                return false;
            }
            if (localAuthority.Inventory.GetResourceTotal(DLWSalvageInventoryState.RepairKitResourceId) < amount)
            {
                reason = "Нет готового ремонтного комплекта. Его можно изготовить на Ремесленных верфях №11.";
                return false;
            }

            if (!localAuthority.Inventory.TryConsumeResource(DLWSalvageInventoryState.RepairKitResourceId, amount))
            {
                reason = "Не удалось списать ремонтный комплект из грузового инвентаря.";
                return false;
            }
            Changed?.Invoke();
            reason = string.Empty;
            return true;
        }

        private void ReconcileCompletion()
        {
            DLWProductionOrder order = GetActiveOrder();
            if (order == null)
                return;

            if (order.State == DLWProductionOrderState.Queued && !order.ingredientsReserved &&
                !DLWCraftsmenProductionCatalog.IsShipRecipe(order.recipeId))
            {
                DLWProductionRecipe queuedRecipe = DLWCraftsmenProductionCatalog.Get(order.recipeId);
                int expectedBalance = order.primaryResourceBalanceBefore - DLWCraftsmenProductionCatalog.RepairKitMetalCost * order.quantity;
                int currentBalance = localAuthority.Inventory.GetResourceTotal(DLWSalvageInventoryState.MetalScrapResourceId);
                if (queuedRecipe != null && currentBalance <= expectedBalance)
                {
                    order.ingredientsReserved = true;
                    order.State = DLWProductionOrderState.InProgress;
                    SaveAndNotify();
                }
                else
                {
                    order.State = DLWProductionOrderState.Failed;
                    SaveAndNotify();
                    return;
                }
            }

            if (order.State == DLWProductionOrderState.Queued && !order.ingredientsReserved &&
                DLWCraftsmenProductionCatalog.IsShipRecipe(order.recipeId))
            {
                DLWProductionRecipe queuedShip = DLWCraftsmenProductionCatalog.Get(order.recipeId);
                int stone = queuedShip.ingredients.Find(value => value.resourceId == DLWSalvageInventoryState.ConstructionStoneResourceId)?.amount ?? 0;
                int metal = queuedShip.ingredients.Find(value => value.resourceId == DLWSalvageInventoryState.MetalConcentrateResourceId)?.amount ?? 0;
                int mineral = queuedShip.ingredients.Find(value => value.resourceId == DLWSalvageInventoryState.MineralConcentrateResourceId)?.amount ?? 0;
                using (DLWImperialStorageService storage = new DLWImperialStorageService())
                {
                    if (!storage.TryReserveAurionShipMaterials("aurion-" + order.orderId, stone, metal, mineral, out _))
                    {
                        order.State = DLWProductionOrderState.Failed;
                        SaveAndNotify();
                        return;
                    }
                }
                bool heavy = string.Equals(order.recipeId, DLWCraftsmenProductionCatalog.CargoShipRecipeId, StringComparison.Ordinal);
                order.deployedShipId = DLWAurionFleetRegistry.ReserveShip(order.orderId, heavy);
                order.ingredientsReserved = order.deployedShipId > 0;
                order.State = order.ingredientsReserved ? DLWProductionOrderState.InProgress : DLWProductionOrderState.Failed;
                SaveAndNotify();
            }

            if (order.State == DLWProductionOrderState.ReadyForPickup && order.pickupStarted && !order.outputGranted)
            {
                DLWProductionRecipe pickupRecipe = DLWCraftsmenProductionCatalog.Get(order.recipeId);
                int expectedOutput = pickupRecipe != null ? pickupRecipe.outputAmount * order.quantity : 0;
                int currentOutput = pickupRecipe != null
                    ? localAuthority.Inventory.GetResourceTotal(pickupRecipe.outputItemId)
                    : 0;
                if (pickupRecipe != null && currentOutput >= order.outputBalanceBefore + expectedOutput)
                {
                    order.outputGranted = true;
                    order.pickupStarted = false;
                    order.State = DLWProductionOrderState.Completed;
                    SaveAndNotify();
                    CosmicPresenceService.Ensure().RecordChronicleEvent(
                        CosmicPresenceService.DynastyLegacyWorld,
                        "craftsmen_order_collected_" + order.orderId,
                        "ИЗДЕЛИЕ ПОЛУЧЕНО НА ВЕРФИ",
                        "Получен предмет «" + pickupRecipe.outputDisplayName + "». Результат передан в грузовой инвентарь капсулы.");
                    return;
                }
                order.pickupStarted = false;
                SaveAndNotify();
            }

            if (order.State == DLWProductionOrderState.InTransit)
            {
                AdvanceShipDeployment(order);
                return;
            }

            if (order.State == DLWProductionOrderState.ReadyForPickup || clock.UtcNowTicks < order.completesUtcTicks)
                return;

            if (DLWCraftsmenProductionCatalog.IsShipRecipe(order.recipeId))
            {
                long now = clock.UtcNowTicks;
                order.State = DLWProductionOrderState.InTransit;
                order.deploymentStage = 0;
                order.deploymentStartedUtcTicks = now;
                order.deploymentEndsUtcTicks = now + TimeSpan.FromSeconds(28).Ticks;
                order.completionChronicleRecorded = true;
                SaveAndNotify();
                return;
            }

            order.State = DLWProductionOrderState.ReadyForPickup;
            if (!order.completionChronicleRecorded)
            {
                order.completionChronicleRecorded = true;
                DLWProductionRecipe recipe = DLWCraftsmenProductionCatalog.Get(order.recipeId);
                CosmicPresenceService.Ensure().RecordChronicleEvent(
                    CosmicPresenceService.DynastyLegacyWorld,
                    "craftsmen_order_completed_" + order.orderId,
                    "ПРОИЗВОДСТВО НА ВЕРФИ ЗАВЕРШЕНО",
                    "Изделие «" + (recipe != null ? recipe.outputDisplayName : "заказ") + "» готово и помещено во временное хранилище Центральной сборочной верфи.");
            }
            SaveAndNotify();
        }

        private void AdvanceShipDeployment(DLWProductionOrder order)
        {
            long now = clock.UtcNowTicks;
            while (order.State == DLWProductionOrderState.InTransit && now >= order.deploymentEndsUtcTicks)
            {
                if (order.deploymentStage >= 2)
                {
                    bool heavy = string.Equals(order.recipeId, DLWCraftsmenProductionCatalog.CargoShipRecipeId, StringComparison.Ordinal);
                    DLWAurionFleetRegistry.ActivateShip(order.orderId, heavy, order.deployedShipId);
                    order.State = DLWProductionOrderState.Completed;
                    SaveAndNotify();
                    DLWProductionRecipe recipe = DLWCraftsmenProductionCatalog.Get(order.recipeId);
                    CosmicPresenceService.Ensure().RecordChronicleEvent(
                        CosmicPresenceService.DynastyLegacyWorld,
                        "aurion_ship_deployed_" + order.orderId,
                        "НОВОЕ СУДНО ПРИБЫЛО В КАМЕННОЕ СЕРДЦЕ",
                        (recipe != null ? recipe.outputDisplayName : "Гражданское судно") +
                        " завершил маршрут 11 → ARGUS FERRUM → 16 и приступил к работе у комплекса «Ковчег Сплава».");
                    return;
                }
                long nextStarted = order.deploymentEndsUtcTicks;
                order.deploymentStage++;
                order.deploymentStartedUtcTicks = nextStarted;
                int seconds = order.deploymentStage == 1 ? 34 : 22;
                order.deploymentEndsUtcTicks = nextStarted + TimeSpan.FromSeconds(seconds).Ticks;
                SaveAndNotify();
            }
        }

        private void ResolveOwner(bool force)
        {
            PlayerProfile profile = ProfileService.I != null ? ProfileService.I.Current : null;
            string ownerId = profile != null && !string.IsNullOrWhiteSpace(profile.Id) ? profile.Id.Trim() : "device";
            if (!force && string.Equals(ownerId, loadedOwnerId, StringComparison.Ordinal))
                return;

            Save();
            loadedOwnerId = ownerId;
            string json = PlayerPrefs.GetString(StorageKey(), string.Empty);
            state = string.IsNullOrWhiteSpace(json) ? null : JsonUtility.FromJson<DLWProductionProfileState>(json);
            state ??= new DLWProductionProfileState();
            state.EnsureValid();
            localAuthority = new DLWLocalProductionAuthority(DLWSalvageInventoryState.Load());
            ReconcileCompletion();
            Changed?.Invoke();
        }

        private void SaveAndNotify()
        {
            Save();
            Changed?.Invoke();
        }

        private void Save()
        {
            if (state == null || string.IsNullOrWhiteSpace(loadedOwnerId))
                return;
            state.EnsureValid();
            PlayerPrefs.SetString(StorageKey(), JsonUtility.ToJson(state));
            PlayerPrefs.Save();
        }

        private string StorageKey()
        {
            return ClientProfileScope.AppendToKey(StoragePrefix + loadedOwnerId);
        }
    }
}
