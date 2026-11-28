using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [Serializable]
    internal sealed class DLWPlayerShipSlotRecord
    {
        public string instanceId;
        public string definitionId;
        public float health;
        public float shield;
        public string installedModuleId;
        public string[] installedModuleIds;
        public string dockedLocationId;
        public float dockedX;
        public float dockedY;
        public string captainId;
    }

    [Serializable]
    internal sealed class DLWPlayerShipHangarState
    {
        public List<DLWPlayerShipSlotRecord> slots = new List<DLWPlayerShipSlotRecord>();
        public List<string> storedModuleIds = new List<string>();
        public string activeShipInstanceId;
    }

    [Serializable]
    internal sealed class DLWOnlinePlayerShipSlotSnapshot
    {
        public int slotIndex;
        public string instanceId;
        public string definitionId;
        public float health;
        public float shield;
        public string installedModuleId;
        public string[] installedModuleIds;
        public string dockedLocationId;
        public float dockedX;
        public float dockedY;
        public string captainId;
    }

    [Serializable]
    internal sealed class DLWOnlinePlayerHangarSnapshot
    {
        public bool asyaRangeSupported;
        public int asyaRangeStage;
        public float asyaRangeTargetX, asyaRangeTargetY;
        public long revision;
        public string activeShipInstanceId;
        public string[] storedModuleIds;
        public DLWOnlinePlayerShipSlotSnapshot[] slots;
    }

    internal static class DLWPlayerShipHangarService
    {
        internal const int SlotCount = 5;
        private const string StoragePrefix = "DynastyLegacy.PlayerShipHangar.v1.";
        private static string loadedOwnerId = string.Empty;
        private static DLWPlayerShipHangarState state;

        internal static event Action Changed;
        internal static bool HasServerState { get; private set; }
        internal static long Revision { get; private set; }
        private static int asyaRangeStage = -1;
        internal static Vector2 AsyaRangeTarget { get; private set; }
        private static string asyaRangeCharacter;
        internal static int AsyaRangeStage
        {
            get { EnsureLoaded(); return asyaRangeCharacter == DLWOnlineCharacterRosterService.ActiveCharacterId ? asyaRangeStage : -1; }
        }

        internal static int OccupiedSlotCount
        {
            get
            {
                EnsureLoaded();
                int occupied = 0;
                for (int i = 0; i < state.slots.Count; i++)
                    if (!string.IsNullOrWhiteSpace(state.slots[i].definitionId)) occupied++;
                return occupied;
            }
        }

        internal static bool HasFreeSlot => OccupiedSlotCount < SlotCount;

        internal static int GetStoredModuleCount(string moduleId)
        {
            EnsureLoaded();
            if (string.IsNullOrWhiteSpace(moduleId)) return 0;
            int count = 0;
            for (int i = 0; i < state.storedModuleIds.Count; i++)
                if (string.Equals(state.storedModuleIds[i], moduleId, StringComparison.OrdinalIgnoreCase)) count++;
            return count;
        }

        internal static string[] GetStoredModuleIdsSnapshot()
        {
            EnsureLoaded();
            return state.storedModuleIds != null ? state.storedModuleIds.ToArray() : Array.Empty<string>();
        }

        internal static int ActiveSlotIndex
        {
            get
            {
                EnsureLoaded();
                if (string.IsNullOrWhiteSpace(state.activeShipInstanceId))
                    return -1;
                for (int i = 0; i < state.slots.Count; i++)
                {
                    DLWPlayerShipSlotRecord record = state.slots[i];
                    if (record != null && string.Equals(record.instanceId, state.activeShipInstanceId,
                            StringComparison.Ordinal))
                        return i;
                }
                return -1;
            }
        }

        internal static DLWPlayerShipSlotRecord ActiveShip
        {
            get
            {
                int index = ActiveSlotIndex;
                return index >= 0 ? state.slots[index] : null;
            }
        }

        internal static DLWPlayerShipDefinition ActiveShipDefinition
        {
            get
            {
                DLWPlayerShipSlotRecord record = ActiveShip;
                return record != null ? DLWPlayerShipCatalog.Find(record.definitionId) : null;
            }
        }

        internal static DLWPlayerShipSlotRecord GetSlot(int index)
        {
            EnsureLoaded();
            if (index < 0 || index >= state.slots.Count)
                return null;
            DLWPlayerShipSlotRecord record = state.slots[index];
            return record != null && !string.IsNullOrWhiteSpace(record.definitionId) ? record : null;
        }

        internal static DLWOnlinePlayerHangarSnapshot CaptureMigrationBootstrap()
        {
            EnsureLoaded();
            DLWOnlinePlayerShipSlotSnapshot[] slots = new DLWOnlinePlayerShipSlotSnapshot[SlotCount];
            for (int i = 0; i < SlotCount; i++)
            {
                DLWPlayerShipSlotRecord record = GetSlot(i);
                if (record == null)
                    continue;
                slots[i] = new DLWOnlinePlayerShipSlotSnapshot
                {
                    slotIndex = i,
                    instanceId = record.instanceId,
                    definitionId = record.definitionId,
                    health = record.health,
                    shield = record.shield,
                    installedModuleId = record.installedModuleId,
                    installedModuleIds = record.installedModuleIds,
                    dockedLocationId = record.dockedLocationId,
                    dockedX = record.dockedX,
                    dockedY = record.dockedY,
                    captainId = record.captainId
                };
            }
            return new DLWOnlinePlayerHangarSnapshot
            {
                revision = Revision,
                activeShipInstanceId = state.activeShipInstanceId,
                storedModuleIds = state.storedModuleIds.ToArray(),
                slots = slots
            };
        }

        internal static void ApplyServer(DLWOnlinePlayerHangarSnapshot snapshot)
        {
            EnsureLoaded();
            if (snapshot?.asyaRangeSupported == true && (!HasServerState || snapshot.revision >= Revision))
            {
                asyaRangeCharacter = DLWOnlineCharacterRosterService.ActiveCharacterId;
                asyaRangeStage = snapshot.asyaRangeStage;
                AsyaRangeTarget = new Vector2(snapshot.asyaRangeTargetX, snapshot.asyaRangeTargetY);
            }
            if (snapshot == null || snapshot.slots == null ||
                (HasServerState && snapshot.revision <= Revision))
                return;
            DLWPlayerShipHangarState incoming = new DLWPlayerShipHangarState
            {
                activeShipInstanceId = snapshot.activeShipInstanceId ?? string.Empty,
                storedModuleIds = new List<string>(snapshot.storedModuleIds ?? Array.Empty<string>()),
                slots = new List<DLWPlayerShipSlotRecord>(SlotCount)
            };
            for (int i = 0; i < SlotCount; i++)
            {
                DLWOnlinePlayerShipSlotSnapshot slot = i < snapshot.slots.Length ? snapshot.slots[i] : null;
                incoming.slots.Add(slot == null || string.IsNullOrWhiteSpace(slot.definitionId)
                    ? new DLWPlayerShipSlotRecord()
                    : new DLWPlayerShipSlotRecord
                    {
                        instanceId = slot.instanceId ?? string.Empty,
                        definitionId = slot.definitionId,
                        health = slot.health,
                        shield = slot.shield,
                        installedModuleId = slot.installedModuleId ?? string.Empty,
                        installedModuleIds = slot.installedModuleIds ?? Array.Empty<string>(),
                        dockedLocationId = slot.dockedLocationId ?? string.Empty,
                        dockedX = slot.dockedX,
                        dockedY = slot.dockedY,
                        captainId = slot.captainId ?? string.Empty
                    });
            }
            state = incoming;
            Revision = Math.Max(1L, snapshot.revision);
            HasServerState = true;
            Save();
            Changed?.Invoke();
        }

        internal static bool TryStorePurchasedShip(DLWPlayerShipDefinition definition, out int slotIndex,
            out string error)
        {
            slotIndex = -1;
            error = string.Empty;
            if (definition == null)
            {
                error = "КОРАБЛЬ НЕ НАЙДЕН В КАТАЛОГЕ";
                return false;
            }
            if (HasServerState)
            {
                error = "АНГАР УПРАВЛЯЕТСЯ ONLINE-СЕРВЕРОМ";
                return false;
            }
            if (definition.PriceSolars > 0L)
            {
                error = "ПЛАТНАЯ ПОКУПКА ЕЩЁ НЕ ПОДКЛЮЧЕНА К СЕРВЕРНОМУ КОШЕЛЬКУ";
                return false;
            }

            EnsureLoaded();
            for (int i = 0; i < state.slots.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(state.slots[i].definitionId))
                    continue;
                state.slots[i] = new DLWPlayerShipSlotRecord
                {
                    instanceId = Guid.NewGuid().ToString("N"),
                    definitionId = definition.Id,
                    health = definition.MaximumHealth,
                    shield = 0f,
                    installedModuleId = string.Empty,
                    installedModuleIds = new string[Mathf.Max(0, definition.ModuleSlots)]
                };
                slotIndex = i;
                Save();
                Changed?.Invoke();
                return true;
            }

            error = "В КОСМОПОРТЕ НЕТ СВОБОДНОГО СЛОТА";
            return false;
        }

        internal static bool TryStorePurchasedModule(string moduleId, out string error)
        {
            error = string.Empty;
            if (HasServerState)
            {
                error = "ГРУЗОВОЙ ОТСЕК УПРАВЛЯЕТСЯ ONLINE-СЕРВЕРОМ";
                return false;
            }
            if (!DLWShipModuleCatalog.TryGet(moduleId, out _))
            {
                error = "МОДУЛЬ НЕ НАЙДЕН В КАТАЛОГЕ";
                return false;
            }
            EnsureLoaded();
            if (ActiveShip == null)
            {
                error = "ДЛЯ ПОКУПКИ НУЖЕН АКТИВНЫЙ КОРАБЛЬ";
                return false;
            }
            if (state.storedModuleIds.Count >= DLWShipModuleCatalog.StorageCapacity)
            {
                error = "ГРУЗОВОЙ ОТСЕК ЗАПОЛНЕН";
                return false;
            }
            if (!DLWSalvageInventoryState.Load().HasGridSpaceForModule)
            {
                error = "В ГРУЗОВОМ ОТСЕКЕ НЕТ МЕСТА ДЛЯ МОДУЛЯ 2×2";
                return false;
            }
            state.storedModuleIds.Add(moduleId);
            Save();
            Changed?.Invoke();
            return true;
        }

        internal static bool TryInstallStoredModule(int shipSlotIndex, int moduleSlotIndex, string moduleId,
            out string error)
        {
            error = string.Empty;
            if (HasServerState)
            {
                error = "УСТАНОВКОЙ УПРАВЛЯЕТ ONLINE-СЕРВЕР";
                return false;
            }
            EnsureLoaded();
            DLWPlayerShipSlotRecord record = GetSlot(shipSlotIndex);
            DLWPlayerShipDefinition definition = record != null
                ? DLWPlayerShipCatalog.Find(record.definitionId) : null;
            if (record == null || definition == null || shipSlotIndex != ActiveSlotIndex)
            {
                error = "В МАСТЕРСКУЮ ДОЛЖЕН ВОЙТИ АКТИВНЫЙ КОРАБЛЬ";
                return false;
            }
            if (moduleSlotIndex < 0 || moduleSlotIndex >= definition.ModuleSlots)
            {
                error = "НЕВЕРНЫЙ МОДУЛЬНЫЙ СЛОТ";
                return false;
            }
            int inventoryIndex = state.storedModuleIds.FindIndex(value =>
                string.Equals(value, moduleId, StringComparison.OrdinalIgnoreCase));
            if (inventoryIndex < 0)
            {
                error = "МОДУЛЯ НЕТ В МОДУЛЬНОМ ОТСЕКЕ";
                return false;
            }
            record.installedModuleIds ??= new string[definition.ModuleSlots];
            if (record.installedModuleIds.Length != definition.ModuleSlots)
                Array.Resize(ref record.installedModuleIds, definition.ModuleSlots);
            if (!string.IsNullOrWhiteSpace(record.installedModuleIds[moduleSlotIndex]))
            {
                error = "СЛОТ УЖЕ ЗАНЯТ";
                return false;
            }
            record.installedModuleIds[moduleSlotIndex] = moduleId;
            record.installedModuleId = record.installedModuleIds.Length > 0
                ? record.installedModuleIds[0] : string.Empty;
            if (string.Equals(moduleId, DLWShipModuleCatalog.ShieldGeneratorId, StringComparison.OrdinalIgnoreCase))
                record.shield = Mathf.Max(0f, record.shield) + DLWShipModuleCatalog.ShieldGeneratorCapacity;
            state.storedModuleIds.RemoveAt(inventoryIndex);
            Save();
            Changed?.Invoke();
            return true;
        }

        internal static bool TryUninstallModule(int shipSlotIndex, int moduleSlotIndex, out string error)
        {
            error = string.Empty;
            if (HasServerState)
            {
                error = "ДЕМОНТАЖЕМ УПРАВЛЯЕТ ONLINE-СЕРВЕР";
                return false;
            }
            EnsureLoaded();
            DLWPlayerShipSlotRecord record = GetSlot(shipSlotIndex);
            DLWPlayerShipDefinition definition = record != null
                ? DLWPlayerShipCatalog.Find(record.definitionId) : null;
            if (record == null || definition == null || shipSlotIndex != ActiveSlotIndex)
            {
                error = "В МАСТЕРСКУЮ ДОЛЖЕН ВОЙТИ АКТИВНЫЙ КОРАБЛЬ";
                return false;
            }
            if (moduleSlotIndex < 0 || record.installedModuleIds == null ||
                moduleSlotIndex >= record.installedModuleIds.Length ||
                string.IsNullOrWhiteSpace(record.installedModuleIds[moduleSlotIndex]))
            {
                error = "В ЭТОМ СЛОТЕ НЕТ МОДУЛЯ";
                return false;
            }
            if (state.storedModuleIds.Count >= DLWShipModuleCatalog.StorageCapacity ||
                !DLWSalvageInventoryState.Load().HasGridSpaceForModule)
            {
                error = "В ГРУЗОВОМ ОТСЕКЕ НЕТ СВОБОДНОЙ ОБЛАСТИ 2×2";
                return false;
            }
            string moduleId = record.installedModuleIds[moduleSlotIndex];
            record.installedModuleIds[moduleSlotIndex] = string.Empty;
            record.installedModuleId = record.installedModuleIds.Length > 0
                ? record.installedModuleIds[0] : string.Empty;
            if (string.Equals(moduleId, DLWShipModuleCatalog.ShieldGeneratorId, StringComparison.OrdinalIgnoreCase))
                record.shield = 0f;
            state.storedModuleIds.Add(moduleId);
            Save();
            Changed?.Invoke();
            return true;
        }

        internal static float ApplyOfflineDamage(float damage)
        {
            EnsureLoaded();
            DLWPlayerShipSlotRecord record = ActiveShip;
            DLWPlayerShipDefinition definition = ActiveShipDefinition;
            if (record == null || definition == null) return 0f;
            float incoming = Mathf.Max(0f, damage);
            float absorbed = Mathf.Min(Mathf.Max(0f, record.shield), incoming);
            record.shield -= absorbed;
            incoming -= absorbed;
            float hullDamage = Mathf.Min(Mathf.Max(0f, record.health), incoming);
            record.health -= hullDamage;
            Save();
            Changed?.Invoke();
            return absorbed + hullDamage;
        }

        internal static bool TrySetActiveShip(int slotIndex, out string error)
        {
            error = string.Empty;
            if (HasServerState)
            {
                error = "ВЫБОР КОРАБЛЯ ВЫПОЛНЯЕТ ONLINE-СЕРВЕР";
                return false;
            }
            EnsureLoaded();
            DLWPlayerShipSlotRecord record = GetSlot(slotIndex);
            if (record == null)
            {
                error = "ВЫБРАННЫЙ СЛОТ ПУСТ";
                return false;
            }

            if (string.Equals(state.activeShipInstanceId, record.instanceId, StringComparison.Ordinal))
                return true;
            state.activeShipInstanceId = record.instanceId;
            Save();
            Changed?.Invoke();
            return true;
        }

        internal static bool TryReturnToEmergencyCapsule(out string error)
        {
            error = string.Empty;
            if (HasServerState)
            {
                error = "ВЫХОД ИЗ КОРАБЛЯ ВЫПОЛНЯЕТ ONLINE-СЕРВЕР";
                return false;
            }
            EnsureLoaded();
            if (string.IsNullOrWhiteSpace(state.activeShipInstanceId))
                return true;
            state.activeShipInstanceId = string.Empty;
            Save();
            Changed?.Invoke();
            return true;
        }

        internal static bool TrySellShip(int slotIndex, out long salePrice, out string error)
        {
            salePrice = 0L;
            error = string.Empty;
            if (HasServerState)
            {
                error = "ПРОДАЖА ВЫПОЛНЯЕТСЯ ONLINE-СЕРВЕРОМ";
                return false;
            }
            EnsureLoaded();
            DLWPlayerShipSlotRecord record = GetSlot(slotIndex);
            if (record == null)
            {
                error = "ВЫБРАННЫЙ СЛОТ ПУСТ";
                return false;
            }
            bool sellingActiveShip = string.Equals(record.instanceId, state.activeShipInstanceId,
                StringComparison.Ordinal);
            if (sellingActiveShip)
            {
                error = "СНАЧАЛА ПОКИНЬТЕ АКТИВНЫЙ КОРАБЛЬ";
                return false;
            }

            DLWPlayerShipDefinition definition = DLWPlayerShipCatalog.Find(record.definitionId);
            salePrice = definition != null ? Math.Max(0L, definition.PriceSolars / 2L) : 0L;
            if (salePrice > 0L)
            {
                error = "ПЛАТНАЯ ПРОДАЖА ЕЩЁ НЕ ПОДКЛЮЧЕНА К СЕРВЕРНОМУ КОШЕЛЬКУ";
                return false;
            }

            state.slots[slotIndex] = new DLWPlayerShipSlotRecord();
            Save();
            Changed?.Invoke();
            return true;
        }

        internal static bool TryCompleteActiveShipRepair(out float repairedHealth,
            out float maximumHealth, out string error)
        {
            repairedHealth = 0f;
            maximumHealth = 0f;
            error = string.Empty;
            if (HasServerState)
            {
                error = "РЕМОНТ ВЫПОЛНЯЕТ ONLINE-СЕРВЕР";
                return false;
            }

            EnsureLoaded();
            DLWPlayerShipSlotRecord record = ActiveShip;
            DLWPlayerShipDefinition definition = ActiveShipDefinition;
            if (record == null || definition == null)
            {
                error = "ДЛЯ РЕМОНТА НУЖЕН АКТИВНЫЙ КОРАБЛЬ";
                return false;
            }

            maximumHealth = Mathf.Max(1f, definition.MaximumHealth);
            record.health = maximumHealth;
            repairedHealth = record.health;
            Save();
            Changed?.Invoke();
            return true;
        }

        private static void EnsureLoaded()
        {
            PlayerProfile profile = ProfileRuntimeBootstrap.TryGetProfile();
            string ownerId = profile != null && !string.IsNullOrWhiteSpace(profile.Id)
                ? profile.Id.Trim()
                : "device";
            if (state != null && string.Equals(ownerId, loadedOwnerId, StringComparison.Ordinal))
                return;

            loadedOwnerId = ownerId;
            asyaRangeStage = -1;
            asyaRangeCharacter = null;
            HasServerState = false;
            Revision = 0L;
            string json = PlayerPrefs.GetString(StoragePrefix + loadedOwnerId, string.Empty);
            state = string.IsNullOrWhiteSpace(json)
                ? new DLWPlayerShipHangarState()
                : JsonUtility.FromJson<DLWPlayerShipHangarState>(json);
            state ??= new DLWPlayerShipHangarState();
            state.slots ??= new List<DLWPlayerShipSlotRecord>();
            state.storedModuleIds ??= new List<string>();
            while (state.slots.Count < SlotCount)
                state.slots.Add(new DLWPlayerShipSlotRecord());
            if (state.slots.Count > SlotCount)
                state.slots.RemoveRange(SlotCount, state.slots.Count - SlotCount);
            for (int i = 0; i < state.slots.Count; i++)
                state.slots[i] ??= new DLWPlayerShipSlotRecord();
            if (!string.IsNullOrWhiteSpace(state.activeShipInstanceId))
            {
                bool activeShipExists = false;
                for (int i = 0; i < state.slots.Count; i++)
                {
                    if (string.Equals(state.slots[i].instanceId, state.activeShipInstanceId,
                            StringComparison.Ordinal))
                    {
                        activeShipExists = true;
                        break;
                    }
                }
                if (!activeShipExists)
                    state.activeShipInstanceId = string.Empty;
            }
        }

        private static void Save()
        {
            if (state == null || string.IsNullOrWhiteSpace(loadedOwnerId))
                return;
            PlayerPrefs.SetString(StoragePrefix + loadedOwnerId, JsonUtility.ToJson(state));
            PlayerPrefs.Save();
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWShipDealershipStoreRuntime : MonoBehaviour
    {
        private const float InteractionDistance = 720f;
        private RectTransform dealership;
        private RectTransform worldRoot;
        private RectTransform safeArea;
        private DLWPlayerCapsuleController capsule;
        private RectTransform capsuleRect;
        private DLWOrbitalZoomController zoom;
        private DLWOrbitalTransitSystem transit;
        private GameObject prompt;
        private GameObject window;
        private TMP_Text balanceText;
        private TMP_Text occupancyText;
        private TMP_Text noticeText;
        private Button buyButton;
        private Image catalogPreview;
        private TMP_Text catalogName;
        private TMP_Text catalogDescription;
        private TMP_Text catalogPosition;
        private int selectedCatalogIndex;
        private bool controlsCaptured;
        private bool previousZoomEnabled;
        private bool previousTransitEnabled;

        internal static void Create(RectTransform dealershipRoot, RectTransform worldObjectsRoot,
            RectTransform uiRoot)
        {
            if (dealershipRoot == null || worldObjectsRoot == null || uiRoot == null ||
                dealershipRoot.GetComponent<DLWShipDealershipStoreRuntime>() != null)
                return;
            DLWShipDealershipStoreRuntime runtime =
                dealershipRoot.gameObject.AddComponent<DLWShipDealershipStoreRuntime>();
            runtime.dealership = dealershipRoot;
            runtime.worldRoot = worldObjectsRoot;
            runtime.safeArea = uiRoot;
            runtime.StartCoroutine(runtime.InitializeWhenReady());
        }

        private IEnumerator InitializeWhenReady()
        {
            for (int attempt = 0; attempt < 240; attempt++)
            {
                capsule = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
                capsuleRect = capsule != null ? capsule.transform as RectTransform : null;
                if (capsuleRect != null)
                    break;
                yield return null;
            }
            if (capsuleRect == null)
                yield break;
            zoom = worldRoot.GetComponent<DLWOrbitalZoomController>();
            transit = worldRoot.GetComponent<DLWOrbitalTransitSystem>();
            BuildPrompt();
            BuildWindow();
            DLWPlayerShipHangarService.Changed += Refresh;
            DLWImperialCurrencyService.CurrencyChanged += Refresh;
        }

        private void Update()
        {
            if (prompt == null || window == null || capsuleRect == null || dealership == null)
                return;
            prompt.SetActive(!window.activeSelf &&
                Vector2.Distance(capsuleRect.anchoredPosition, dealership.anchoredPosition) <= InteractionDistance);
        }

        private void BuildPrompt()
        {
            Image panel = DLWMarketUi.CreatePanel(safeArea, "LanterDealershipPrompt",
                new Color(0.008f, 0.035f, 0.052f, 0.98f), new Color(0.2f, 0.88f, 1f, 1f));
            prompt = panel.gameObject;
            DLWMarketUi.SetAnchors(panel.rectTransform, new Vector2(0.325f, 0.18f), new Vector2(0.675f, 0.33f));
            TMP_Text title = DLWMarketUi.CreateText(panel.rectTransform, "Title",
                "КОРАБЕЛЬНЫЙ САЛОН · ЛАНТЕР", 15f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.04f, 0.62f), new Vector2(0.96f, 0.91f));
            title.color = new Color(0.25f, 0.9f, 1f, 1f);
            Button open = DLWMarketUi.CreateButton(panel.rectTransform, "OpenCatalog", "ОТКРЫТЬ КАТАЛОГ",
                new Color(0.05f, 0.23f, 0.28f, 1f), Color.white, OpenWindow, 17f);
            DLWMarketUi.SetAnchors(open.image.rectTransform, new Vector2(0.13f, 0.1f), new Vector2(0.87f, 0.55f));
            DLWObjectActionRuntime.Bind(prompt, open, safeArea, dealership,
                "Корабельный салон «Лантер»", "Каталог гражданских кораблей и покупка в личный ангар.");
            prompt.SetActive(false);
        }

        private void BuildWindow()
        {
            DLWPlayerShipDefinition ship = DLWPlayerShipCatalog.Find(DLWPlayerShipCatalog.CivilianCargoTransitId);
            Image overlay = DLWMarketUi.CreatePanel(safeArea, "LanterDealershipCatalog",
                new Color(0.006f, 0.02f, 0.03f, 0.995f), new Color(0.2f, 0.88f, 1f, 1f));
            window = overlay.gameObject;
            overlay.raycastTarget = true;
            DLWMarketUi.SetAnchors(overlay.rectTransform, new Vector2(0.02f, 0.03f), new Vector2(0.98f, 0.97f));

            TMP_Text title = DLWMarketUi.CreateText(overlay.rectTransform, "Title", "КОРАБЕЛЬНЫЙ САЛОН «ЛАНТЕР»",
                30f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.035f, 0.89f), new Vector2(0.7f, 0.965f));
            title.color = Color.white;
            Button close = DLWMarketUi.CreateButton(overlay.rectTransform, "Close", "ЗАКРЫТЬ  ×",
                new Color(0.2f, 0.06f, 0.04f, 1f), Color.white, CloseWindow, 16f);
            DLWMarketUi.SetAnchors(close.image.rectTransform, new Vector2(0.82f, 0.91f), new Vector2(0.965f, 0.965f));

            Image card = DLWMarketUi.CreatePanel(overlay.rectTransform, "CivilianCargoTransit",
                new Color(0.018f, 0.052f, 0.068f, 1f), new Color(1f, 0.58f, 0.18f, 0.9f));
            DLWMarketUi.SetAnchors(card.rectTransform, new Vector2(0.04f, 0.16f), new Vector2(0.96f, 0.86f));
            catalogPreview = DLWMarketUi.CreateImage(card.rectTransform, "ShipPreview", Color.white);
            catalogPreview.sprite = ship != null ? global::DownloadedResources.Load<Sprite>(ship.SpriteResourcePath) : null;
            catalogPreview.preserveAspect = true;
            DLWMarketUi.SetAnchors(catalogPreview.rectTransform, new Vector2(0.035f, 0.07f), new Vector2(0.47f, 0.93f));

            catalogName = DLWMarketUi.CreateText(card.rectTransform, "Name",
                ship != null ? ship.DisplayName : "КОРАБЛЬ НЕ НАЙДЕН", 29f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(catalogName.rectTransform, new Vector2(0.51f, 0.77f), new Vector2(0.95f, 0.91f));
            catalogName.color = new Color(1f, 0.64f, 0.25f, 1f);

            string stats = ship == null ? string.Empty :
                ship.ClassLabel + "\n\n" +
                "ГРУЗОВОЙ ОТСЕК: СЕТКА 10×6\n" +
                "ПРЕДЕЛ ВЕСА: " + ship.MaximumCargoWeight + "\n" +
                "ПРОЧНОСТЬ: " + Mathf.RoundToInt(ship.MaximumHealth) + " HP\n" +
                "СКОРОСТЬ: " + Mathf.RoundToInt(ship.MaximumSpeed) + " ЕД/С\n" +
                "МОДУЛИ: 1 · ВНУТРЕННИЙ НОСОВОЙ СЛОТ\n" +
                "ВООРУЖЕНИЕ: НЕТ";
            catalogDescription = DLWMarketUi.CreateText(card.rectTransform, "Stats", stats, 19f,
                FontStyles.Normal, TextAlignmentOptions.TopLeft);
            DLWMarketUi.SetAnchors(catalogDescription.rectTransform, new Vector2(0.51f, 0.36f), new Vector2(0.95f, 0.76f));
            catalogDescription.color = new Color(0.78f, 0.9f, 0.94f, 1f);

            Button previous = DLWMarketUi.CreateButton(card.rectTransform, "PreviousShip", "‹",
                new Color(0.04f, 0.14f, 0.18f, 1f), Color.white, () => ChangeCatalogShip(-1), 24f);
            DLWMarketUi.SetAnchors(previous.image.rectTransform, new Vector2(0.51f, 0.08f), new Vector2(0.565f, 0.18f));
            Button next = DLWMarketUi.CreateButton(card.rectTransform, "NextShip", "›",
                new Color(0.04f, 0.14f, 0.18f, 1f), Color.white, () => ChangeCatalogShip(1), 24f);
            DLWMarketUi.SetAnchors(next.image.rectTransform, new Vector2(0.61f, 0.08f), new Vector2(0.665f, 0.18f));
            catalogPosition = DLWMarketUi.CreateText(card.rectTransform, "CatalogPosition", string.Empty, 14f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(catalogPosition.rectTransform, new Vector2(0.565f, 0.09f), new Vector2(0.61f, 0.18f));
            catalogPosition.color = new Color(0.25f, 0.9f, 1f, 1f);

            balanceText = DLWMarketUi.CreateText(card.rectTransform, "Balance", string.Empty, 17f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(balanceText.rectTransform, new Vector2(0.51f, 0.25f), new Vector2(0.72f, 0.34f));
            occupancyText = DLWMarketUi.CreateText(card.rectTransform, "HangarOccupancy", string.Empty, 17f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(occupancyText.rectTransform, new Vector2(0.72f, 0.25f), new Vector2(0.95f, 0.34f));
            occupancyText.color = new Color(0.25f, 0.9f, 1f, 1f);

            buyButton = DLWMarketUi.CreateButton(card.rectTransform, "Buy", "ПОЛУЧИТЬ  ·  0 SOL",
                new Color(0.04f, 0.3f, 0.18f, 1f), Color.white, BuyShip, 18f);
            DLWMarketUi.SetAnchors(buyButton.image.rectTransform, new Vector2(0.68f, 0.08f), new Vector2(0.95f, 0.23f));
            noticeText = DLWMarketUi.CreateText(overlay.rectTransform, "Notice", string.Empty, 17f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(noticeText.rectTransform, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.14f));
            noticeText.color = new Color(1f, 0.65f, 0.25f, 1f);
            window.SetActive(false);
            Refresh();
        }

        private void OpenWindow()
        {
            if (capsuleRect == null || dealership == null ||
                Vector2.Distance(capsuleRect.anchoredPosition, dealership.anchoredPosition) > InteractionDistance)
                return;
            capsule.HoldPosition();
            capsule.SetMovementLocked(true);
            controlsCaptured = true;
            previousZoomEnabled = zoom != null && zoom.enabled;
            previousTransitEnabled = transit != null && transit.enabled;
            if (zoom != null) zoom.enabled = false;
            if (transit != null) transit.enabled = false;
            noticeText.text = string.Empty;
            window.transform.SetAsLastSibling();
            window.SetActive(true);
            prompt.SetActive(false);
            Refresh();
        }

        private void CloseWindow()
        {
            window?.SetActive(false);
            RestoreControls();
        }

        private void BuyShip()
        {
            IReadOnlyList<DLWPlayerShipDefinition> ships = DLWPlayerShipCatalog.All;
            DLWPlayerShipDefinition ship = ships.Count > 0
                ? ships[Mathf.Clamp(selectedCatalogIndex, 0, ships.Count - 1)] : null;
            if (DLWOnlineWorldRuntime.CanUseServerWorld)
            {
                bool started = DLWOnlineWorldRuntime.TryPurchasePlayerShip(ship != null ? ship.Id : string.Empty,
                    (success, slotIndex, error) =>
                    {
                        if (noticeText == null)
                            return;
                        noticeText.text = success
                            ? "ONLINE-ПОКУПКА ЗАВЕРШЕНА · КОРАБЛЬ ПЕРЕМЕЩЁН В СЛОТ " + (slotIndex + 1) +
                              " КОСМОПОРТА «ЛАНТЕР»"
                            : "ПОКУПКА ОТКЛОНЕНА · " + error;
                        noticeText.color = success
                            ? new Color(0.36f, 1f, 0.66f, 1f)
                            : new Color(1f, 0.4f, 0.28f, 1f);
                        Refresh();
                    });
                if (!started)
                {
                    noticeText.text = DLWOnlineWorldRuntime.IsHangarActionInFlight
                        ? "ОПЕРАЦИЯ АНГАРА УЖЕ ВЫПОЛНЯЕТСЯ"
                        : "ONLINE-СЕРВИС АНГАРА НЕДОСТУПЕН";
                    noticeText.color = new Color(1f, 0.65f, 0.25f, 1f);
                }
                else
                {
                    noticeText.text = "ЗАПРОС ПОКУПКИ ОТПРАВЛЕН · ОЖИДАНИЕ СЕРВЕРА";
                    noticeText.color = new Color(0.34f, 0.86f, 1f, 1f);
                    Refresh();
                }
                return;
            }
            if (DLWPlayerShipHangarService.TryStorePurchasedShip(ship, out int slotIndex, out string error))
            {
                noticeText.text = "ПОКУПКА ЗАВЕРШЕНА · КОРАБЛЬ ПЕРЕМЕЩЁН В СЛОТ " + (slotIndex + 1) +
                    " КОСМОПОРТА «ЛАНТЕР»";
                noticeText.color = new Color(0.36f, 1f, 0.66f, 1f);
            }
            else
            {
                noticeText.text = "ПОКУПКА ОТКЛОНЕНА · " + error;
                noticeText.color = new Color(1f, 0.4f, 0.28f, 1f);
            }
            Refresh();
        }

        private void Refresh()
        {
            RefreshCatalogCard();
            if (balanceText != null)
                balanceText.text = "БАЛАНС: " + DLWImperialCurrencyService.Solars + " SOL";
            if (occupancyText != null)
                occupancyText.text = "АНГАР: " + DLWPlayerShipHangarService.OccupiedSlotCount + "/" +
                    DLWPlayerShipHangarService.SlotCount;
            if (buyButton != null)
                buyButton.interactable = DLWPlayerShipHangarService.HasFreeSlot;
        }

        private void ChangeCatalogShip(int direction)
        {
            int count = DLWPlayerShipCatalog.All.Count;
            if (count <= 0)
                return;
            selectedCatalogIndex = (selectedCatalogIndex + direction + count) % count;
            if (noticeText != null) noticeText.text = string.Empty;
            Refresh();
        }

        private void RefreshCatalogCard()
        {
            IReadOnlyList<DLWPlayerShipDefinition> ships = DLWPlayerShipCatalog.All;
            if (ships.Count <= 0)
                return;
            selectedCatalogIndex = Mathf.Clamp(selectedCatalogIndex, 0, ships.Count - 1);
            DLWPlayerShipDefinition ship = ships[selectedCatalogIndex];
            if (catalogPreview != null)
                catalogPreview.sprite = global::DownloadedResources.Load<Sprite>(ship.SpriteResourcePath);
            if (catalogName != null)
                catalogName.text = ship.DisplayName;
            if (catalogDescription != null)
                catalogDescription.text = ship.ClassLabel + "\n\n" +
                    "ГРУЗОВОЙ ОТСЕК: " + (ship.Id == DLWPlayerShipCatalog.CivilianCargoTransitId ? "СЕТКА 10×6" : "СЕТКА 6×4") + "\n" +
                    "ПРЕДЕЛ ВЕСА: " + ship.MaximumCargoWeight + "\n" +
                    "ПРОЧНОСТЬ: " + Mathf.RoundToInt(ship.MaximumHealth) + " HP\n" +
                    "СКОРОСТЬ: " + Mathf.RoundToInt(ship.MaximumSpeed) + " ЕД/С\n" +
                    "МОДУЛИ: " + ship.ModuleSlots +
                    (ship.ModuleMount == DLWPlayerShipModuleMount.ExternalSides
                        ? " · БОКОВЫЕ ВНЕШНИЕ УЗЛЫ"
                        : " · ВНУТРЕННИЙ НОСОВОЙ СЛОТ") + "\n" +
                    "ВООРУЖЕНИЕ: УСТАНАВЛИВАЕТСЯ МОДУЛЯМИ";
            if (catalogPosition != null)
                catalogPosition.text = (selectedCatalogIndex + 1) + "/" + ships.Count;
            if (buyButton != null)
                buyButton.GetComponentInChildren<TMP_Text>().text = "ПОЛУЧИТЬ  ·  " + ship.PriceSolars + " SOL";
        }

        private void RestoreControls()
        {
            if (!controlsCaptured)
                return;
            controlsCaptured = false;
            if (capsule != null) capsule.SetMovementLocked(false);
            if (zoom != null) zoom.enabled = previousZoomEnabled;
            if (transit != null) transit.enabled = previousTransitEnabled;
        }

        private void OnDestroy()
        {
            DLWPlayerShipHangarService.Changed -= Refresh;
            DLWImperialCurrencyService.CurrencyChanged -= Refresh;
            RestoreControls();
        }
    }
}
