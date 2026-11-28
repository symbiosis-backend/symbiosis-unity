using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWShipModuleDefinition
    {
        internal string Id { get; }
        internal string DisplayName { get; }
        internal string Description { get; }
        internal string SpriteResourcePath { get; }
        internal long PriceSolars { get; }
        internal float ShieldCapacity { get; }

        internal DLWShipModuleDefinition(string id, string displayName, string description,
            string spriteResourcePath, long priceSolars, float shieldCapacity)
        {
            Id = id;
            DisplayName = displayName;
            Description = description;
            SpriteResourcePath = spriteResourcePath;
            PriceSolars = Math.Max(0L, priceSolars);
            ShieldCapacity = Mathf.Max(0f, shieldCapacity);
        }
    }

    internal static class DLWShipModuleCatalog
    {
        internal const string ShieldGeneratorId = "shield-generator-mk1";
        internal const float ShieldGeneratorCapacity = 200f;
        // Maximum follows the largest 10x6 cargo grid: fifteen 2x2 modules if it contains no other cargo.
        internal const int StorageCapacity = 15;
        internal static readonly DLWShipModuleDefinition ShieldGenerator = new DLWShipModuleDefinition(
            ShieldGeneratorId,
            "ГЕНЕРАТОР ЩИТА МК-I",
            "Серийный имперский генератор. Создаёт 200 единиц энергетической защиты.",
            "DynastyLegacy/dlw_ship_module_shield_generator_v1",
            0L,
            ShieldGeneratorCapacity);

        internal static bool TryGet(string id, out DLWShipModuleDefinition definition)
        {
            if (string.Equals(id, ShieldGeneratorId, StringComparison.OrdinalIgnoreCase))
            {
                definition = ShieldGenerator;
                return true;
            }
            definition = null;
            return false;
        }

        internal static float GetMaximumShield(DLWPlayerShipSlotRecord ship)
        {
            if (ship?.installedModuleIds == null) return 0f;
            float total = 0f;
            for (int i = 0; i < ship.installedModuleIds.Length; i++)
                if (TryGet(ship.installedModuleIds[i], out DLWShipModuleDefinition module))
                    total += module.ShieldCapacity;
            return total;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWModuleFoundryRuntime : MonoBehaviour
    {
        private const float InteractionDistance = 1050f;
        private RectTransform station;
        private RectTransform worldRoot;
        private RectTransform uiRoot;
        private DLWPlayerCapsuleController player;
        private RectTransform playerRect;
        private GameObject prompt;
        private GameObject window;
        private TMP_Text notice;
        private TMP_Text bagCount;
        private Button buyButton;

        internal static void Create(RectTransform station, RectTransform world, RectTransform ui)
        {
            if (station == null || world == null || ui == null || station.GetComponent<DLWModuleFoundryRuntime>() != null)
                return;
            DLWModuleFoundryRuntime runtime = station.gameObject.AddComponent<DLWModuleFoundryRuntime>();
            runtime.station = station;
            runtime.worldRoot = world;
            runtime.uiRoot = ui;
            runtime.StartCoroutine(runtime.Initialize());
        }

        private IEnumerator Initialize()
        {
            for (int i = 0; i < 240 && playerRect == null; i++)
            {
                player = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
                playerRect = player != null ? player.transform as RectTransform : null;
                yield return null;
            }
            if (playerRect == null) yield break;
            BuildPrompt();
            BuildWindow();
            DLWPlayerShipHangarService.Changed += Refresh;
            Refresh();
        }

        private void Update()
        {
            if (prompt == null || playerRect == null || station == null) return;
            bool open = window != null && window.activeSelf;
            prompt.SetActive(!open && Vector2.Distance(playerRect.anchoredPosition,
                station.anchoredPosition) <= InteractionDistance);
        }

        private void BuildPrompt()
        {
            Image panel = DLWMarketUi.CreatePanel(uiRoot, "ModuleFoundryPrompt",
                new Color(0.006f, 0.03f, 0.045f, 0.98f), new Color(0.2f, 0.84f, 1f, 1f));
            prompt = panel.gameObject;
            DLWMarketUi.SetAnchors(panel.rectTransform, new Vector2(0.35f, 0.055f), new Vector2(0.65f, 0.18f));
            TMP_Text title = DLWMarketUi.CreateText(panel.rectTransform, "Title", "МОДУЛЬНЫЙ ЗАВОД 26-Б",
                15f, FontStyles.Bold, TextAlignmentOptions.Center);
            title.color = new Color(0.35f, 0.9f, 1f, 1f);
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.04f, 0.59f), new Vector2(0.96f, 0.91f));
            Button open = DLWMarketUi.CreateButton(panel.rectTransform, "OpenModuleStore", "МОДУЛИ",
                new Color(0.045f, 0.22f, 0.28f, 1f), Color.white, OpenWindow, 17f);
            DLWMarketUi.SetAnchors(open.image.rectTransform, new Vector2(0.19f, 0.09f), new Vector2(0.81f, 0.52f));
            DLWObjectActionRuntime.Bind(prompt, open, uiRoot, station,
                "Модульный завод 26-Б", "Каталог корабельных модулей.");
            prompt.SetActive(false);
        }

        private void BuildWindow()
        {
            Image overlay = DLWMarketUi.CreatePanel(uiRoot, "ModuleFoundryFullscreen",
                new Color(0.004f, 0.016f, 0.026f, 0.995f), new Color(0.2f, 0.84f, 1f, 1f));
            window = overlay.gameObject;
            DLWGameplayModalGuard.Attach(window);
            overlay.raycastTarget = true;
            DLWMarketUi.SetAnchors(overlay.rectTransform, new Vector2(0.012f, 0.018f), new Vector2(0.988f, 0.982f));
            Canvas canvas = overlay.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 1250;
            overlay.gameObject.AddComponent<GraphicRaycaster>();

            TMP_Text eyebrow = DLWMarketUi.CreateText(overlay.rectTransform, "Eyebrow",
                "ИМПЕРСКАЯ ТЕХФОРДЖ · УНИВЕРСАЛЬНЫЙ МОДУЛЬНЫЙ ЗАВОД 26-Б",
                15f, FontStyles.Bold, TextAlignmentOptions.Left);
            eyebrow.color = new Color(0.3f, 0.88f, 1f, 1f);
            DLWMarketUi.SetAnchors(eyebrow.rectTransform, new Vector2(0.035f, 0.92f), new Vector2(0.75f, 0.97f));
            TMP_Text title = DLWMarketUi.CreateText(overlay.rectTransform, "Title", "КОРАБЕЛЬНЫЕ МОДУЛИ",
                30f, FontStyles.Bold, TextAlignmentOptions.Left);
            title.color = Color.white;
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.035f, 0.84f), new Vector2(0.6f, 0.92f));
            Button close = DLWMarketUi.CreateButton(overlay.rectTransform, "Close", "ЗАКРЫТЬ  ×",
                new Color(0.18f, 0.055f, 0.04f, 1f), Color.white, CloseWindow, 16f);
            DLWMarketUi.SetAnchors(close.image.rectTransform, new Vector2(0.82f, 0.9f), new Vector2(0.965f, 0.96f));

            Image card = DLWMarketUi.CreatePanel(overlay.rectTransform, "ShieldGeneratorCard",
                new Color(0.012f, 0.047f, 0.064f, 1f), new Color(0.95f, 0.64f, 0.2f, 1f));
            DLWMarketUi.SetAnchors(card.rectTransform, new Vector2(0.18f, 0.15f), new Vector2(0.82f, 0.79f));
            Image preview = DLWMarketUi.CreateImage(card.rectTransform, "Preview", Color.white);
            preview.sprite = global::DownloadedResources.Load<Sprite>(DLWShipModuleCatalog.ShieldGenerator.SpriteResourcePath);
            preview.preserveAspect = true;
            preview.raycastTarget = false;
            DLWMarketUi.SetAnchors(preview.rectTransform, new Vector2(0.06f, 0.17f), new Vector2(0.48f, 0.87f));
            TMP_Text name = DLWMarketUi.CreateText(card.rectTransform, "Name", "ГЕНЕРАТОР ЩИТА МК-I",
                25f, FontStyles.Bold, TextAlignmentOptions.Left);
            name.color = new Color(0.35f, 0.9f, 1f, 1f);
            DLWMarketUi.SetAnchors(name.rectTransform, new Vector2(0.52f, 0.72f), new Vector2(0.94f, 0.87f));
            TMP_Text description = DLWMarketUi.CreateText(card.rectTransform, "Description",
                "Энергетическая защита: 200\nАктивация: боевой режим или входящий урон\nТип: корабельный защитный модуль",
                17f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            description.color = new Color(0.78f, 0.88f, 0.92f, 1f);
            DLWMarketUi.SetAnchors(description.rectTransform, new Vector2(0.52f, 0.43f), new Vector2(0.94f, 0.7f));
            bagCount = DLWMarketUi.CreateText(card.rectTransform, "BagCount", string.Empty,
                15f, FontStyles.Bold, TextAlignmentOptions.Left);
            bagCount.color = new Color(1f, 0.7f, 0.24f, 1f);
            DLWMarketUi.SetAnchors(bagCount.rectTransform, new Vector2(0.52f, 0.32f), new Vector2(0.94f, 0.42f));
            buyButton = DLWMarketUi.CreateButton(card.rectTransform, "Buy", "КУПИТЬ · 0 SOL",
                new Color(0.04f, 0.3f, 0.23f, 1f), Color.white, Buy, 19f);
            DLWMarketUi.SetAnchors(buyButton.image.rectTransform, new Vector2(0.52f, 0.15f), new Vector2(0.9f, 0.29f));
            notice = DLWMarketUi.CreateText(overlay.rectTransform, "Notice", string.Empty,
                15f, FontStyles.Bold, TextAlignmentOptions.Center);
            notice.color = new Color(0.52f, 0.92f, 1f, 1f);
            DLWMarketUi.SetAnchors(notice.rectTransform, new Vector2(0.15f, 0.055f), new Vector2(0.85f, 0.12f));
            window.SetActive(false);
        }

        private void OpenWindow()
        {
            player?.HoldPosition();
            player?.SetMovementLocked(true);
            window.SetActive(true);
            Refresh();
        }

        private void CloseWindow()
        {
            window.SetActive(false);
            player?.SetMovementLocked(false);
        }

        private void Buy()
        {
            if (buyButton != null) buyButton.interactable = false;
            notice.text = "ПОДТВЕРЖДЕНИЕ ПОКУПКИ…";
            if (DLWOnlineWorldRuntime.CanUseServerWorld)
            {
                if (!DLWOnlineWorldRuntime.TryPurchaseShipModule(DLWShipModuleCatalog.ShieldGeneratorId, PurchaseCompleted))
                    PurchaseCompleted(false, -1, "ONLINE-КАНАЛ ЗАНЯТ");
                return;
            }
            bool success = DLWPlayerShipHangarService.TryStorePurchasedModule(
                DLWShipModuleCatalog.ShieldGeneratorId, out string error);
            PurchaseCompleted(success, -1, error);
        }

        private void PurchaseCompleted(bool success, int _, string error)
        {
            notice.text = success ? "МОДУЛЬ ПОЛУЧЕН · ДОБАВЛЕН В ГРУЗОВОЙ ОТСЕК"
                : (string.IsNullOrWhiteSpace(error) ? "ПОКУПКА НЕ ВЫПОЛНЕНА" : error.ToUpperInvariant());
            Refresh();
        }

        private void Refresh()
        {
            int count = DLWPlayerShipHangarService.GetStoredModuleCount(DLWShipModuleCatalog.ShieldGeneratorId);
            if (bagCount != null) bagCount.text = "В ГРУЗОВОМ ОТСЕКЕ: " + count + " · МОДУЛЬ 2×2";
            if (buyButton != null) buyButton.interactable = count < DLWShipModuleCatalog.StorageCapacity &&
                DLWSalvageInventoryState.Load().HasGridSpaceForModule &&
                DLWPlayerShipHangarService.ActiveShip != null && !DLWOnlineWorldRuntime.IsHangarActionInFlight;
        }

        private void OnDestroy()
        {
            DLWPlayerShipHangarService.Changed -= Refresh;
            player?.SetMovementLocked(false);
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWModuleWorkshopRuntime : MonoBehaviour
    {
        private const float InteractionDistance = 900f;
        private static readonly Vector2 StagingOffset = new Vector2(0f, -850f);
        private static readonly Vector2 BerthOffset = new Vector2(0f, -250f);
        private static readonly Vector2 ExitOffset = new Vector2(0f, -1100f);
        private RectTransform station;
        private RectTransform worldRoot;
        private RectTransform uiRoot;
        private DLWPlayerCapsuleController player;
        private RectTransform playerRect;
        private RectTransform trailRect;
        private DLWOrbitalZoomController zoom;
        private DLWOrbitalTransitSystem transit;
        private GameObject prompt;
        private GameObject window;
        private Image shipPreview;
        private TMP_Text shipName;
        private TMP_Text bagText;
        private TMP_Text notice;
        private Button transferButton;
        private TMP_Text transferButtonLabel;
        private RectTransform cargoGridRect;
        private Image dragGhost;
        private readonly Image[] slotIcons = new Image[4];
        private readonly TMP_Text[] slotLabels = new TMP_Text[4];
        private readonly Button[] slotButtons = new Button[4];
        private readonly Image[] cargoCells = new Image[60];
        private readonly Image[] cargoResourceItems = new Image[DLWSalvageInventoryState.MaximumCargoSlotCount];
        private readonly TMP_Text[] cargoResourceLabels = new TMP_Text[DLWSalvageInventoryState.MaximumCargoSlotCount];
        private readonly Image[] cargoModuleItems = new Image[DLWShipModuleCatalog.StorageCapacity];
        private readonly TMP_Text[] cargoModuleLabels = new TMP_Text[DLWShipModuleCatalog.StorageCapacity];
        private int selectedModuleSlot;
        private int selectedCargoModuleIndex = -1;
        private bool docking;
        private bool docked;
        private bool undocking;
        private bool previousZoom;
        private bool previousTransit;

        internal static void Create(RectTransform station, RectTransform world, RectTransform ui)
        {
            if (station == null || world == null || ui == null || station.GetComponent<DLWModuleWorkshopRuntime>() != null)
                return;
            DLWModuleWorkshopRuntime runtime = station.gameObject.AddComponent<DLWModuleWorkshopRuntime>();
            runtime.station = station;
            runtime.worldRoot = world;
            runtime.uiRoot = ui;
            runtime.StartCoroutine(runtime.Initialize());
        }

        private IEnumerator Initialize()
        {
            for (int i = 0; i < 240 && playerRect == null; i++)
            {
                player = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
                playerRect = player != null ? player.transform as RectTransform : null;
                yield return null;
            }
            if (playerRect == null) yield break;
            DLWCapsuleLightTrail trail = worldRoot.GetComponentInChildren<DLWCapsuleLightTrail>(true);
            trailRect = trail != null ? trail.transform as RectTransform : null;
            zoom = worldRoot.GetComponent<DLWOrbitalZoomController>();
            transit = worldRoot.GetComponent<DLWOrbitalTransitSystem>();
            BuildPrompt();
            BuildWindow();
            DLWPlayerShipHangarService.Changed += Refresh;
            Refresh();
        }

        private void Update()
        {
            if (prompt == null || playerRect == null || station == null) return;
            bool inRange = Vector2.Distance(playerRect.anchoredPosition, station.anchoredPosition) <= InteractionDistance;
            prompt.SetActive(inRange && !docking && !docked && !undocking &&
                (window == null || !window.activeSelf));
        }

        private void BuildPrompt()
        {
            Image panel = DLWMarketUi.CreatePanel(uiRoot, "ModuleWorkshopPrompt",
                new Color(0.018f, 0.027f, 0.038f, 0.98f), new Color(1f, 0.66f, 0.22f, 1f));
            prompt = panel.gameObject;
            DLWMarketUi.SetAnchors(panel.rectTransform, new Vector2(0.345f, 0.055f), new Vector2(0.655f, 0.19f));
            TMP_Text title = DLWMarketUi.CreateText(panel.rectTransform, "Title", "МОДУЛЬНАЯ МАСТЕРСКАЯ «ЛАНТЕР»",
                15f, FontStyles.Bold, TextAlignmentOptions.Center);
            title.color = new Color(1f, 0.72f, 0.3f, 1f);
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.03f, 0.61f), new Vector2(0.97f, 0.91f));
            Button dock = DLWMarketUi.CreateButton(panel.rectTransform, "Dock", "СТЫКОВАТЬСЯ",
                new Color(0.05f, 0.24f, 0.26f, 1f), Color.white, BeginDocking, 18f);
            DLWMarketUi.SetAnchors(dock.image.rectTransform, new Vector2(0.18f, 0.08f), new Vector2(0.82f, 0.53f));
            DLWObjectActionRuntime.Bind(prompt, dock, uiRoot, station,
                "Модульная мастерская «Лантер»", "Стыковка для установки и обслуживания корабельных модулей.");
            prompt.SetActive(false);
        }

        private void BuildWindow()
        {
            Image overlay = DLWMarketUi.CreatePanel(uiRoot, "ModuleWorkshopFullscreen",
                new Color(0.004f, 0.014f, 0.023f, 0.997f), new Color(1f, 0.66f, 0.22f, 1f));
            window = overlay.gameObject;
            DLWGameplayModalGuard.Attach(window);
            overlay.raycastTarget = true;
            DLWMarketUi.SetAnchors(overlay.rectTransform, new Vector2(0.012f, 0.018f), new Vector2(0.988f, 0.982f));
            Canvas canvas = overlay.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 1260;
            overlay.gameObject.AddComponent<GraphicRaycaster>();

            TMP_Text eyebrow = DLWMarketUi.CreateText(overlay.rectTransform, "Eyebrow",
                "СТОЛИЧНЫЙ КОСМОПОРТ · КОРАБЕЛЬНАЯ МОДУЛЬНАЯ МАСТЕРСКАЯ «ЛАНТЕР»",
                15f, FontStyles.Bold, TextAlignmentOptions.Left);
            eyebrow.color = new Color(1f, 0.7f, 0.26f, 1f);
            DLWMarketUi.SetAnchors(eyebrow.rectTransform, new Vector2(0.035f, 0.92f), new Vector2(0.78f, 0.97f));
            TMP_Text title = DLWMarketUi.CreateText(overlay.rectTransform, "Title", "УСТАНОВКА МОДУЛЕЙ",
                29f, FontStyles.Bold, TextAlignmentOptions.Left);
            title.color = Color.white;
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.035f, 0.84f), new Vector2(0.62f, 0.92f));
            Button leave = DLWMarketUi.CreateButton(overlay.rectTransform, "Undock", "РАССТЫКОВАТЬСЯ  ×",
                new Color(0.19f, 0.055f, 0.04f, 1f), Color.white, BeginUndocking, 16f);
            DLWMarketUi.SetAnchors(leave.image.rectTransform, new Vector2(0.8f, 0.9f), new Vector2(0.965f, 0.96f));

            Image shipCard = DLWMarketUi.CreatePanel(overlay.rectTransform, "Ship",
                new Color(0.012f, 0.04f, 0.055f, 1f), new Color(0.22f, 0.84f, 1f, 0.75f));
            DLWMarketUi.SetAnchors(shipCard.rectTransform, new Vector2(0.035f, 0.14f), new Vector2(0.66f, 0.8f));
            shipPreview = DLWMarketUi.CreateImage(shipCard.rectTransform, "ShipPreview", Color.white);
            shipPreview.preserveAspect = true;
            shipPreview.raycastTarget = false;
            DLWMarketUi.SetAnchors(shipPreview.rectTransform, new Vector2(0.22f, 0.17f), new Vector2(0.78f, 0.83f));
            shipName = DLWMarketUi.CreateText(shipCard.rectTransform, "ShipName", string.Empty,
                19f, FontStyles.Bold, TextAlignmentOptions.Center);
            shipName.color = Color.white;
            DLWMarketUi.SetAnchors(shipName.rectTransform, new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.97f));

            for (int i = 0; i < slotButtons.Length; i++)
            {
                int slotIndex = i;
                Image slot = DLWMarketUi.CreatePanel(shipCard.rectTransform, "ModuleSlot_" + (i + 1),
                    new Color(0.02f, 0.075f, 0.09f, 0.97f), new Color(0.28f, 0.88f, 1f, 0.82f));
                Button button = slot.gameObject.AddComponent<Button>();
                button.targetGraphic = slot;
                button.onClick.AddListener(() => SelectSlot(slotIndex));
                slot.gameObject.AddComponent<DLWModuleCargoDragHandle>()
                    .Configure(this, false, slotIndex);
                float x = i % 2 == 0 ? 0.035f : 0.815f;
                float y = i < 2 ? 0.53f : 0.24f;
                DLWMarketUi.SetAnchors(slot.rectTransform, new Vector2(x, y), new Vector2(x + 0.15f, y + 0.2f));
                Image icon = DLWMarketUi.CreateImage(slot.rectTransform, "Icon", Color.clear);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(0.14f, 0.23f), new Vector2(0.86f, 0.9f));
                TMP_Text label = DLWMarketUi.CreateText(slot.rectTransform, "Label", "СЛОТ " + (i + 1),
                    12f, FontStyles.Bold, TextAlignmentOptions.Center);
                label.color = new Color(0.65f, 0.9f, 0.96f, 1f);
                DLWMarketUi.SetAnchors(label.rectTransform, new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.24f));
                slotButtons[i] = button;
                slotIcons[i] = icon;
                slotLabels[i] = label;
            }

            Image bag = DLWMarketUi.CreatePanel(overlay.rectTransform, "ModuleBag",
                new Color(0.015f, 0.05f, 0.06f, 1f), new Color(1f, 0.66f, 0.22f, 0.85f));
            DLWMarketUi.SetAnchors(bag.rectTransform, new Vector2(0.69f, 0.14f), new Vector2(0.965f, 0.8f));
            TMP_Text bagTitle = DLWMarketUi.CreateText(bag.rectTransform, "Title", "МОДУЛИ В ГРУЗОВОМ ОТСЕКЕ",
                18f, FontStyles.Bold, TextAlignmentOptions.Center);
            bagTitle.color = new Color(1f, 0.7f, 0.28f, 1f);
            DLWMarketUi.SetAnchors(bagTitle.rectTransform, new Vector2(0.06f, 0.86f), new Vector2(0.94f, 0.96f));
            bagText = DLWMarketUi.CreateText(bag.rectTransform, "Count", string.Empty,
                12f, FontStyles.Bold, TextAlignmentOptions.Center);
            bagText.color = new Color(0.42f, 0.9f, 1f, 1f);
            DLWMarketUi.SetAnchors(bagText.rectTransform, new Vector2(0.06f, 0.79f), new Vector2(0.94f, 0.86f));
            BuildCargoGrid(bag.rectTransform);
            transferButton = DLWMarketUi.CreateButton(bag.rectTransform, "TransferModule", "ВЫБЕРИТЕ МОДУЛЬ",
                new Color(0.04f, 0.3f, 0.22f, 1f), Color.white, TransferSelected, 14f);
            transferButtonLabel = transferButton.GetComponentInChildren<TMP_Text>();
            DLWMarketUi.SetAnchors(transferButton.image.rectTransform, new Vector2(0.08f, 0.045f), new Vector2(0.92f, 0.14f));
            transferButton.gameObject.SetActive(false);
            TMP_Text dragHint = DLWMarketUi.CreateText(bag.rectTransform, "DragHint",
                "ПЕРЕТАЩИТЕ МОДУЛЬ НА КОРАБЛЬ ИЛИ ОБРАТНО В ЭТУ СЕТКУ",
                11f, FontStyles.Bold, TextAlignmentOptions.Center);
            dragHint.color = new Color(0.55f, 0.86f, 0.94f, 1f);
            DLWMarketUi.SetAnchors(dragHint.rectTransform, new Vector2(0.06f, 0.035f), new Vector2(0.94f, 0.145f));
            notice = DLWMarketUi.CreateText(overlay.rectTransform, "Notice", string.Empty,
                14f, FontStyles.Bold, TextAlignmentOptions.Center);
            notice.color = new Color(0.52f, 0.92f, 1f, 1f);
            DLWMarketUi.SetAnchors(notice.rectTransform, new Vector2(0.13f, 0.045f), new Vector2(0.87f, 0.11f));
            window.SetActive(false);
        }

        private void BuildCargoGrid(RectTransform parent)
        {
            Image grid = DLWMarketUi.CreatePanel(parent, "SharedCargoGrid",
                new Color(0.006f, 0.022f, 0.03f, 1f), new Color(0.2f, 0.72f, 0.84f, 0.8f));
            cargoGridRect = grid.rectTransform;
            DLWMarketUi.SetAnchors(grid.rectTransform, new Vector2(0.055f, 0.17f), new Vector2(0.945f, 0.785f));
            const int columns = 10;
            const int rows = 6;
            const float gap = 0.007f;
            for (int i = 0; i < cargoCells.Length; i++)
            {
                int column = i % columns;
                int row = i / columns;
                float x0 = gap + column * ((1f - gap * 2f) / columns);
                float x1 = gap + (column + 1) * ((1f - gap * 2f) / columns) - gap;
                float y1 = 1f - gap - row * ((1f - gap * 2f) / rows);
                float y0 = 1f - gap - (row + 1) * ((1f - gap * 2f) / rows) + gap;
                cargoCells[i] = DLWMarketUi.CreateImage(grid.rectTransform, "Cell_" + i,
                    new Color(0.02f, 0.06f, 0.072f, 0.96f));
                DLWMarketUi.SetAnchors(cargoCells[i].rectTransform, new Vector2(x0, y0), new Vector2(x1, y1));
                cargoCells[i].raycastTarget = false;
            }
            for (int i = 0; i < cargoResourceItems.Length; i++)
            {
                cargoResourceItems[i] = DLWMarketUi.CreatePanel(grid.rectTransform, "Resource_" + i,
                    new Color(0.08f, 0.16f, 0.18f, 0.99f), new Color(0.36f, 0.72f, 0.76f, 0.75f));
                cargoResourceLabels[i] = DLWMarketUi.CreateText(cargoResourceItems[i].rectTransform, "Label",
                    string.Empty, 9f, FontStyles.Bold, TextAlignmentOptions.Center);
                DLWMarketUi.SetAnchors(cargoResourceLabels[i].rectTransform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));
                cargoResourceItems[i].gameObject.SetActive(false);
            }
            for (int i = 0; i < cargoModuleItems.Length; i++)
            {
                int moduleIndex = i;
                cargoModuleItems[i] = DLWMarketUi.CreatePanel(grid.rectTransform, "StoredModule_" + i,
                    new Color(0.06f, 0.08f, 0.18f, 1f), new Color(0.48f, 0.62f, 1f, 0.9f));
                Button button = cargoModuleItems[i].gameObject.AddComponent<Button>();
                button.targetGraphic = cargoModuleItems[i];
                button.onClick.AddListener(() => SelectCargoModule(moduleIndex));
                cargoModuleItems[i].gameObject.AddComponent<DLWModuleCargoDragHandle>()
                    .Configure(this, true, moduleIndex);
                Image icon = DLWMarketUi.CreateImage(cargoModuleItems[i].rectTransform, "Icon", Color.white);
                icon.sprite = global::DownloadedResources.Load<Sprite>(DLWShipModuleCatalog.ShieldGenerator.SpriteResourcePath);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(0.08f, 0.22f), new Vector2(0.92f, 0.94f));
                cargoModuleLabels[i] = DLWMarketUi.CreateText(cargoModuleItems[i].rectTransform, "Label",
                    "ЩИТ · 2×2", 9f, FontStyles.Bold, TextAlignmentOptions.Center);
                DLWMarketUi.SetAnchors(cargoModuleLabels[i].rectTransform, new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.24f));
                cargoModuleItems[i].gameObject.SetActive(false);
            }
        }

        private void BeginDocking()
        {
            if (docking || docked || DLWPlayerShipHangarService.ActiveShip == null)
            {
                if (notice != null) notice.text = "ДЛЯ СТЫКОВКИ НУЖЕН АКТИВНЫЙ КОРАБЛЬ";
                return;
            }
            StartCoroutine(DockSequence());
        }

        private IEnumerator DockSequence()
        {
            docking = true;
            CaptureControls();
            player.SetVisualHeading(0f);
            yield return MovePlayer(Point(StagingOffset), 0.72f, 1f, 0f);
            PlaceBelowStation();
            DLWWorldAudioRuntime.PlayAirlock();
            yield return MovePlayer(Point(BerthOffset), 0.9f, 0.54f, 0f);
            playerRect.gameObject.SetActive(false);
            if (trailRect != null) trailRect.gameObject.SetActive(false);
            docking = false;
            docked = true;
            selectedModuleSlot = 0;
            window.SetActive(true);
            Refresh();
        }

        private void BeginUndocking()
        {
            if (!docked || undocking) return;
            window.SetActive(false);
            StartCoroutine(UndockSequence());
        }

        private IEnumerator UndockSequence()
        {
            undocking = true;
            DLWWorldAudioRuntime.PlayAirlock();
            playerRect.gameObject.SetActive(true);
            if (trailRect != null) trailRect.gameObject.SetActive(true);
            playerRect.anchoredPosition = Point(BerthOffset);
            playerRect.localScale = Vector3.one * 0.54f;
            PlaceBelowStation();
            yield return MovePlayer(Point(StagingOffset), 0.9f, 1f, 180f);
            PlaceAboveStation();
            yield return MovePlayer(Point(ExitOffset), 0.5f, 1f, 180f);
            docked = false;
            undocking = false;
            RestoreControls();
        }

        private IEnumerator MovePlayer(Vector2 target, float duration, float scale, float angle)
        {
            Vector2 start = playerRect.anchoredPosition;
            Quaternion startRotation = playerRect.localRotation;
            float startScale = playerRect.localScale.x;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                playerRect.anchoredPosition = Vector2.LerpUnclamped(start, target, t);
                playerRect.localRotation = Quaternion.Slerp(startRotation, Quaternion.Euler(0f, 0f, angle), t);
                playerRect.localScale = Vector3.one * Mathf.Lerp(startScale, scale, t);
                yield return null;
            }
            playerRect.anchoredPosition = target;
            playerRect.localRotation = Quaternion.Euler(0f, 0f, angle);
            playerRect.localScale = Vector3.one * scale;
        }

        private void SelectSlot(int index)
        {
            selectedModuleSlot = index;
            DLWPlayerShipSlotRecord record = DLWPlayerShipHangarService.ActiveShip;
            string installed = record?.installedModuleIds != null && index < record.installedModuleIds.Length
                ? record.installedModuleIds[index] : string.Empty;
            if (!string.IsNullOrWhiteSpace(installed))
            {
                selectedCargoModuleIndex = -1;
                notice.text = "ВЫБРАН УСТАНОВЛЕННЫЙ МОДУЛЬ · МОЖНО СНЯТЬ В ГРУЗОВОЙ ОТСЕК";
            }
            else
                notice.text = selectedCargoModuleIndex >= 0
                    ? "СЛОТ " + (index + 1) + " ВЫБРАН · ПОДТВЕРДИТЕ УСТАНОВКУ"
                    : "ВЫБРАН МОДУЛЬНЫЙ СЛОТ " + (index + 1);
            Refresh();
        }

        private void SelectCargoModule(int index)
        {
            string[] stored = DLWPlayerShipHangarService.GetStoredModuleIdsSnapshot();
            if (index < 0 || index >= stored.Length) return;
            selectedCargoModuleIndex = index;
            notice.text = "МОДУЛЬ ВЗЯТ ИЗ ГРУЗОВОГО ОТСЕКА · ВЫБЕРИТЕ СВОБОДНЫЙ СЛОТ";
            Refresh();
        }

        private void TransferSelected()
        {
            DLWPlayerShipSlotRecord record = DLWPlayerShipHangarService.ActiveShip;
            string installed = record?.installedModuleIds != null && selectedModuleSlot < record.installedModuleIds.Length
                ? record.installedModuleIds[selectedModuleSlot] : string.Empty;
            if (!string.IsNullOrWhiteSpace(installed))
                UninstallSelected(installed);
            else
                InstallSelected();
        }

        private void InstallSelected()
        {
            string[] stored = DLWPlayerShipHangarService.GetStoredModuleIdsSnapshot();
            if (selectedCargoModuleIndex < 0 || selectedCargoModuleIndex >= stored.Length)
            {
                notice.text = "СНАЧАЛА ВЫБЕРИТЕ МОДУЛЬ В ГРУЗОВОМ ОТСЕКЕ";
                return;
            }
            string moduleId = stored[selectedCargoModuleIndex];
            notice.text = "УСТАНОВКА МОДУЛЯ…";
            int shipSlot = DLWPlayerShipHangarService.ActiveSlotIndex;
            if (DLWOnlineWorldRuntime.CanUseServerWorld)
            {
                if (!DLWOnlineWorldRuntime.TryInstallShipModule(shipSlot, selectedModuleSlot,
                    moduleId, InstallCompleted))
                    InstallCompleted(false, -1, "ONLINE-КАНАЛ ЗАНЯТ");
                return;
            }
            bool success = DLWPlayerShipHangarService.TryInstallStoredModule(shipSlot, selectedModuleSlot,
                moduleId, out string error);
            InstallCompleted(success, shipSlot, error);
        }

        private void InstallCompleted(bool success, int _, string error)
        {
            if (success) selectedCargoModuleIndex = -1;
            notice.text = success ? "ГЕНЕРАТОР ЩИТА УСТАНОВЛЕН · ЗАЩИТА 200"
                : (string.IsNullOrWhiteSpace(error) ? "УСТАНОВКА НЕ ВЫПОЛНЕНА" : error.ToUpperInvariant());
            Refresh();
        }

        private void UninstallSelected(string moduleId)
        {
            notice.text = "ДЕМОНТАЖ МОДУЛЯ…";
            int shipSlot = DLWPlayerShipHangarService.ActiveSlotIndex;
            if (DLWOnlineWorldRuntime.CanUseServerWorld)
            {
                if (!DLWOnlineWorldRuntime.TryUninstallShipModule(shipSlot, selectedModuleSlot,
                    moduleId, UninstallCompleted))
                    UninstallCompleted(false, -1, "ONLINE-КАНАЛ ЗАНЯТ");
                return;
            }
            bool success = DLWPlayerShipHangarService.TryUninstallModule(shipSlot, selectedModuleSlot,
                out string error);
            UninstallCompleted(success, shipSlot, error);
        }

        private void UninstallCompleted(bool success, int _, string error)
        {
            notice.text = success ? "МОДУЛЬ СНЯТ И ВОЗВРАЩЁН В ГРУЗОВОЙ ОТСЕК"
                : (string.IsNullOrWhiteSpace(error) ? "ДЕМОНТАЖ НЕ ВЫПОЛНЕН" : error.ToUpperInvariant());
            Refresh();
        }

        internal bool BeginModuleDrag(bool fromCargo, int index, PointerEventData eventData)
        {
            if (!docked || window == null || eventData == null) return false;
            string moduleId;
            if (fromCargo)
            {
                string[] stored = DLWPlayerShipHangarService.GetStoredModuleIdsSnapshot();
                if (index < 0 || index >= stored.Length) return false;
                moduleId = stored[index];
                selectedCargoModuleIndex = index;
            }
            else
            {
                DLWPlayerShipSlotRecord record = DLWPlayerShipHangarService.ActiveShip;
                if (record?.installedModuleIds == null || index < 0 || index >= record.installedModuleIds.Length ||
                    string.IsNullOrWhiteSpace(record.installedModuleIds[index])) return false;
                moduleId = record.installedModuleIds[index];
                selectedModuleSlot = index;
                selectedCargoModuleIndex = -1;
            }
            if (!DLWShipModuleCatalog.TryGet(moduleId, out DLWShipModuleDefinition module)) return false;
            dragGhost = DLWMarketUi.CreateImage(window.transform as RectTransform, "DraggedModule", Color.white);
            dragGhost.sprite = global::DownloadedResources.Load<Sprite>(module.SpriteResourcePath);
            dragGhost.preserveAspect = true;
            dragGhost.raycastTarget = false;
            dragGhost.rectTransform.anchorMin = dragGhost.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            dragGhost.rectTransform.sizeDelta = new Vector2(118f, 118f);
            dragGhost.transform.SetAsLastSibling();
            MoveModuleDrag(eventData);
            notice.text = fromCargo
                ? "ПЕРЕНЕСИТЕ МОДУЛЬ НА СВОБОДНЫЙ СЛОТ КОРАБЛЯ"
                : "ПЕРЕНЕСИТЕ МОДУЛЬ В СЕТКУ ГРУЗОВОГО ОТСЕКА";
            return true;
        }

        internal void MoveModuleDrag(PointerEventData eventData)
        {
            if (dragGhost == null || eventData == null || window == null) return;
            RectTransform overlay = window.transform as RectTransform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay, eventData.position,
                    eventData.pressEventCamera, out Vector2 local))
                dragGhost.rectTransform.anchoredPosition = local;
        }

        internal void EndModuleDrag(bool fromCargo, int index, PointerEventData eventData)
        {
            if (dragGhost != null) Destroy(dragGhost.gameObject);
            dragGhost = null;
            if (eventData == null) return;
            Camera camera = eventData.pressEventCamera;
            if (fromCargo)
            {
                for (int i = 0; i < slotButtons.Length; i++)
                {
                    if (slotButtons[i] == null || !slotButtons[i].gameObject.activeSelf ||
                        !RectTransformUtility.RectangleContainsScreenPoint(slotButtons[i].image.rectTransform,
                            eventData.position, camera)) continue;
                    DLWPlayerShipSlotRecord record = DLWPlayerShipHangarService.ActiveShip;
                    string installed = record?.installedModuleIds != null && i < record.installedModuleIds.Length
                        ? record.installedModuleIds[i] : string.Empty;
                    if (!string.IsNullOrWhiteSpace(installed))
                    {
                        notice.text = "ЭТОТ МОДУЛЬНЫЙ СЛОТ УЖЕ ЗАНЯТ";
                        Refresh();
                        return;
                    }
                    selectedCargoModuleIndex = index;
                    selectedModuleSlot = i;
                    InstallSelected();
                    return;
                }
                notice.text = "ПЕРЕНОС ОТМЕНЁН · ОТПУСТИТЕ МОДУЛЬ НА СВОБОДНОМ СЛОТЕ";
            }
            else if (cargoGridRect != null && RectTransformUtility.RectangleContainsScreenPoint(
                         cargoGridRect, eventData.position, camera))
            {
                DLWPlayerShipSlotRecord record = DLWPlayerShipHangarService.ActiveShip;
                string moduleId = record?.installedModuleIds != null && index < record.installedModuleIds.Length
                    ? record.installedModuleIds[index] : string.Empty;
                if (!string.IsNullOrWhiteSpace(moduleId))
                {
                    selectedModuleSlot = index;
                    UninstallSelected(moduleId);
                    return;
                }
            }
            else
                notice.text = "ПЕРЕНОС ОТМЕНЁН · ВЕРНИТЕ МОДУЛЬ В ГРУЗОВОЙ ОТСЕК";
            Refresh();
        }

        private void Refresh()
        {
            DLWPlayerShipSlotRecord record = DLWPlayerShipHangarService.ActiveShip;
            DLWPlayerShipDefinition definition = DLWPlayerShipHangarService.ActiveShipDefinition;
            if (definition != null)
            {
                shipPreview.sprite = global::DownloadedResources.Load<Sprite>(definition.SpriteResourcePath);
                shipPreview.color = shipPreview.sprite != null ? Color.white : Color.clear;
                shipName.text = definition.DisplayName + " · " + definition.ModuleSlots + " МОДУЛЬНЫХ СЛОТА";
            }
            else
            {
                shipPreview.color = Color.clear;
                shipName.text = "АКТИВНЫЙ КОРАБЛЬ НЕ ВЫБРАН";
            }
            int available = DLWPlayerShipHangarService.GetStoredModuleCount(DLWShipModuleCatalog.ShieldGeneratorId);
            int columns = definition != null && definition.Id == DLWPlayerShipCatalog.CivilianCargoTransitId ? 10 : 6;
            int rows = definition != null && definition.Id == DLWPlayerShipCatalog.CivilianCargoTransitId ? 6 : 4;
            bagText.text = "СЕТКА " + columns + "×" + rows + " · МОДУЛЕЙ " + available +
                " · ВЕС " + DLWSalvageInventoryState.Load().CurrentWeight + "/" +
                DLWSalvageInventoryState.Load().ActiveMaximumWeight;
            for (int i = 0; i < slotButtons.Length; i++)
            {
                bool exists = definition != null && i < definition.ModuleSlots;
                slotButtons[i].gameObject.SetActive(exists);
                if (!exists) continue;
                string moduleId = record?.installedModuleIds != null && i < record.installedModuleIds.Length
                    ? record.installedModuleIds[i] : string.Empty;
                bool occupied = DLWShipModuleCatalog.TryGet(moduleId, out DLWShipModuleDefinition module);
                slotIcons[i].sprite = occupied ? global::DownloadedResources.Load<Sprite>(module.SpriteResourcePath) : null;
                slotIcons[i].color = occupied ? Color.white : Color.clear;
                slotLabels[i].text = occupied ? "ЩИТ +200" + (selectedModuleSlot == i ? " · ВЫБРАН" : "")
                    : "СЛОТ " + (i + 1) + (selectedModuleSlot == i ? " · ВЫБРАН" : "");
            }
            RefreshCargoGrid(columns, rows);
            string selectedInstalled = record?.installedModuleIds != null &&
                selectedModuleSlot >= 0 && selectedModuleSlot < record.installedModuleIds.Length
                ? record.installedModuleIds[selectedModuleSlot] : string.Empty;
            bool removing = !string.IsNullOrWhiteSpace(selectedInstalled);
            bool canInstall = !removing && selectedCargoModuleIndex >= 0;
            if (transferButtonLabel != null)
                transferButtonLabel.text = removing ? "СНЯТЬ В ГРУЗОВОЙ ОТСЕК"
                    : canInstall ? "УСТАНОВИТЬ В СЛОТ " + (selectedModuleSlot + 1)
                    : "ВЫБЕРИТЕ МОДУЛЬ";
            if (transferButton != null)
                transferButton.interactable = removing ? DLWSalvageInventoryState.Load().HasGridSpaceForModule : canInstall;
        }

        private void RefreshCargoGrid(int columns, int rows)
        {
            bool[] occupied = new bool[60];
            for (int i = 0; i < cargoCells.Length; i++)
            {
                int column = i % 10;
                int row = i / 10;
                bool active = column < columns && row < rows;
                cargoCells[i].gameObject.SetActive(active);
                if (active) SetCargoRect(cargoCells[i].rectTransform, column, row, 1, 1, columns, rows);
            }

            DLWSalvageInventoryState cargo = DLWSalvageInventoryState.Load();
            for (int i = 0; i < cargoResourceItems.Length; i++)
            {
                int amount = i < cargo.ActiveSlotCount ? cargo.GetSlotAmount(i) : 0;
                cargoResourceItems[i].gameObject.SetActive(amount > 0);
                if (amount <= 0) continue;
                string resourceId = cargo.GetSlotResourceId(i);
                CargoFootprint(resourceId, out int width, out int height);
                if (!TryPack(occupied, columns, rows, width, height, out int x, out int y))
                {
                    cargoResourceItems[i].gameObject.SetActive(false);
                    continue;
                }
                SetCargoRect(cargoResourceItems[i].rectTransform, x, y, width, height, columns, rows);
                cargoResourceLabels[i].text = DLWSalvageInventoryState.GetResourceDisplayName(resourceId) +
                    "\n×" + amount;
            }

            string[] modules = DLWPlayerShipHangarService.GetStoredModuleIdsSnapshot();
            if (selectedCargoModuleIndex >= modules.Length) selectedCargoModuleIndex = -1;
            for (int i = 0; i < cargoModuleItems.Length; i++)
            {
                bool visible = i < modules.Length;
                cargoModuleItems[i].gameObject.SetActive(visible);
                if (!visible) continue;
                if (!TryPack(occupied, columns, rows, 2, 2, out int x, out int y))
                {
                    cargoModuleItems[i].gameObject.SetActive(false);
                    continue;
                }
                SetCargoRect(cargoModuleItems[i].rectTransform, x, y, 2, 2, columns, rows);
                cargoModuleItems[i].color = i == selectedCargoModuleIndex
                    ? new Color(0.1f, 0.25f, 0.34f, 1f) : new Color(0.06f, 0.08f, 0.18f, 1f);
                cargoModuleLabels[i].text = "ЩИТ +200\n2×2";
            }
        }

        private static void CargoFootprint(string resourceId, out int width, out int height)
        {
            string id = string.IsNullOrWhiteSpace(resourceId) ? string.Empty : resourceId.Trim().ToLowerInvariant();
            if (id == DLWSalvageInventoryState.OutpostBlueprintResourceId) { width = 3; height = 2; return; }
            if (id == DLWSalvageInventoryState.StoneResourceId || id == DLWSalvageInventoryState.MetalOreResourceId ||
                id == DLWSalvageInventoryState.MineralRegolithResourceId || id == DLWSalvageInventoryState.WaterIceResourceId ||
                id == DLWSalvageInventoryState.GasClathrateIceResourceId || id == DLWSalvageInventoryState.AmmoniaCryoIceResourceId)
            { width = 2; height = 2; return; }
            if (id == DLWSalvageInventoryState.ExpeditionRationResourceId ||
                id == DLWSalvageInventoryState.StandardEnergyCellResourceId)
            { width = 1; height = 1; return; }
            if (id == DLWSalvageInventoryState.CompressedOxygenResourceId ||
                id == DLWSalvageInventoryState.FuelGasConcentrateResourceId || id == DLWSalvageInventoryState.RepairKitResourceId)
            { width = 1; height = 2; return; }
            width = 2; height = 1;
        }

        private static bool TryPack(bool[] occupied, int columns, int rows, int width, int height,
            out int resultX, out int resultY)
        {
            for (int y = 0; y <= rows - height; y++)
            for (int x = 0; x <= columns - width; x++)
            {
                bool free = true;
                for (int yy = 0; yy < height && free; yy++)
                for (int xx = 0; xx < width; xx++)
                    if (occupied[(y + yy) * 10 + x + xx]) { free = false; break; }
                if (!free) continue;
                for (int yy = 0; yy < height; yy++)
                for (int xx = 0; xx < width; xx++) occupied[(y + yy) * 10 + x + xx] = true;
                resultX = x; resultY = y; return true;
            }
            resultX = resultY = -1; return false;
        }

        private static void SetCargoRect(RectTransform rect, int x, int y, int width, int height,
            int columns, int rows)
        {
            const float gap = 0.007f;
            float unitX = (1f - gap * 2f) / columns;
            float unitY = (1f - gap * 2f) / rows;
            DLWMarketUi.SetAnchors(rect,
                new Vector2(gap + x * unitX, 1f - gap - (y + height) * unitY + gap),
                new Vector2(gap + (x + width) * unitX - gap, 1f - gap - y * unitY));
        }

        private Vector2 Point(Vector2 offset) => station.anchoredPosition + offset;

        private void CaptureControls()
        {
            player.HoldPosition();
            player.SetMovementLocked(true);
            previousZoom = zoom != null && zoom.enabled;
            previousTransit = transit != null && transit.enabled;
            if (zoom != null) zoom.enabled = false;
            if (transit != null) transit.enabled = false;
        }

        private void RestoreControls()
        {
            playerRect.gameObject.SetActive(true);
            playerRect.localScale = Vector3.one;
            if (trailRect != null) trailRect.gameObject.SetActive(true);
            PlaceAboveStation();
            player.SetMovementLocked(false);
            if (zoom != null) zoom.enabled = previousZoom;
            if (transit != null) transit.enabled = previousTransit;
        }

        private void PlaceBelowStation()
        {
            if (playerRect.parent == station.parent) playerRect.SetSiblingIndex(station.GetSiblingIndex());
            if (trailRect != null && trailRect.parent == station.parent) trailRect.SetSiblingIndex(station.GetSiblingIndex());
        }

        private void PlaceAboveStation()
        {
            trailRect?.SetAsLastSibling();
            playerRect?.SetAsLastSibling();
        }

        private void OnDestroy()
        {
            DLWPlayerShipHangarService.Changed -= Refresh;
            StopAllCoroutines();
            if (playerRect != null && (docking || docked || undocking)) playerRect.anchoredPosition = Point(StagingOffset);
            if (player != null) RestoreControls();
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWModuleCargoDragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private DLWModuleWorkshopRuntime workshop;
        private bool fromCargo;
        private int index;
        private bool dragging;

        internal void Configure(DLWModuleWorkshopRuntime owner, bool cargoSource, int sourceIndex)
        {
            workshop = owner;
            fromCargo = cargoSource;
            index = sourceIndex;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            dragging = workshop != null && workshop.BeginModuleDrag(fromCargo, index, eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (dragging) workshop.MoveModuleDrag(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!dragging) return;
            dragging = false;
            workshop.EndModuleDrag(fromCargo, index, eventData);
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWShipModuleBayWindow : MonoBehaviour
    {
        private readonly Image[] slotIcons = new Image[DLWShipModuleCatalog.StorageCapacity];
        private readonly TMP_Text[] slotTexts = new TMP_Text[DLWShipModuleCatalog.StorageCapacity];
        private GameObject window;
        private TMP_Text buttonLabel;
        private TMP_Text summary;

        internal static void Create(RectTransform uiRoot)
        {
            // Stored modules now live in the shared spatial cargo grid.  The workshop still owns
            // installation slots, but a second module-only inventory would duplicate the same cargo.
            return;
        }

        private void Build(RectTransform root)
        {
            Button toggle = DLWMarketUi.CreateButton(root, "ShipModuleBayToggle", "МОДУЛИ · 0/12",
                new Color(0.035f, 0.09f, 0.115f, 0.98f), new Color(0.3f, 0.88f, 1f, 1f), Toggle, 13f);
            DLWMarketUi.SetAnchors(toggle.image.rectTransform, new Vector2(0.365f, 0.018f),
                new Vector2(0.425f, 0.072f));
            buttonLabel = toggle.GetComponentInChildren<TMP_Text>();

            Image panel = DLWMarketUi.CreatePanel(root, "ShipModuleBayWindow",
                new Color(0.005f, 0.022f, 0.034f, 0.995f), new Color(0.28f, 0.86f, 1f, 1f));
            window = panel.gameObject;
            DLWGameplayModalGuard.Attach(window);
            panel.raycastTarget = true;
            DLWMarketUi.SetAnchors(panel.rectTransform, new Vector2(0.255f, 0.13f), new Vector2(0.745f, 0.84f));
            Canvas panelCanvas = panel.gameObject.AddComponent<Canvas>();
            panelCanvas.overrideSorting = true;
            panelCanvas.sortingOrder = 1220;
            panel.gameObject.AddComponent<GraphicRaycaster>();

            TMP_Text eyebrow = DLWMarketUi.CreateText(panel.rectTransform, "Eyebrow",
                "КОРАБЕЛЬНАЯ СИСТЕМА ХРАНЕНИЯ", 12f, FontStyles.Bold, TextAlignmentOptions.Left);
            eyebrow.color = new Color(0.42f, 0.82f, 0.94f, 1f);
            DLWMarketUi.SetAnchors(eyebrow.rectTransform, new Vector2(0.04f, 0.915f), new Vector2(0.72f, 0.97f));
            TMP_Text title = DLWMarketUi.CreateText(panel.rectTransform, "Title", "МОДУЛЬНЫЙ ОТСЕК",
                26f, FontStyles.Bold, TextAlignmentOptions.Left);
            title.color = Color.white;
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.04f, 0.84f), new Vector2(0.72f, 0.925f));
            Button close = DLWMarketUi.CreateButton(panel.rectTransform, "Close", "ЗАКРЫТЬ  ×",
                new Color(0.17f, 0.05f, 0.045f, 1f), Color.white, Close, 14f);
            DLWMarketUi.SetAnchors(close.image.rectTransform, new Vector2(0.77f, 0.88f), new Vector2(0.96f, 0.955f));

            summary = DLWMarketUi.CreateText(panel.rectTransform, "Summary", string.Empty,
                14f, FontStyles.Bold, TextAlignmentOptions.Left);
            summary.color = new Color(1f, 0.7f, 0.28f, 1f);
            DLWMarketUi.SetAnchors(summary.rectTransform, new Vector2(0.04f, 0.765f), new Vector2(0.96f, 0.835f));

            for (int i = 0; i < slotIcons.Length; i++)
            {
                int column = i % 4;
                int row = i / 4;
                float x = 0.04f + column * 0.235f;
                float yMax = 0.735f - row * 0.215f;
                Image slot = DLWMarketUi.CreatePanel(panel.rectTransform, "StoredModuleSlot_" + (i + 1),
                    new Color(0.014f, 0.055f, 0.07f, 0.98f), new Color(0.18f, 0.58f, 0.68f, 0.75f));
                DLWMarketUi.SetAnchors(slot.rectTransform, new Vector2(x, yMax - 0.18f),
                    new Vector2(x + 0.215f, yMax));
                Image icon = DLWMarketUi.CreateImage(slot.rectTransform, "ModuleIcon", Color.clear);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(0.04f, 0.17f), new Vector2(0.43f, 0.87f));
                TMP_Text text = DLWMarketUi.CreateText(slot.rectTransform, "ModuleName", string.Empty,
                    11f, FontStyles.Bold, TextAlignmentOptions.Center);
                text.color = new Color(0.72f, 0.9f, 0.96f, 1f);
                DLWMarketUi.SetAnchors(text.rectTransform, new Vector2(0.42f, 0.08f), new Vector2(0.97f, 0.92f));
                slotIcons[i] = icon;
                slotTexts[i] = text;
            }

            TMP_Text hint = DLWMarketUi.CreateText(panel.rectTransform, "Hint",
                "УСТАНОВКА МОДУЛЕЙ ВЫПОЛНЯЕТСЯ ПОСЛЕ СТЫКОВКИ С МОДУЛЬНОЙ МАСТЕРСКОЙ",
                12f, FontStyles.Bold, TextAlignmentOptions.Center);
            hint.color = new Color(0.45f, 0.75f, 0.82f, 1f);
            DLWMarketUi.SetAnchors(hint.rectTransform, new Vector2(0.04f, 0.025f), new Vector2(0.96f, 0.095f));
            window.SetActive(false);
            DLWPlayerShipHangarService.Changed += Refresh;
            Refresh();
        }

        private void Toggle()
        {
            if (window == null) return;
            window.SetActive(!window.activeSelf);
            if (window.activeSelf) window.transform.SetAsLastSibling();
            Refresh();
        }

        private void Close()
        {
            if (window != null) window.SetActive(false);
        }

        private void Refresh()
        {
            string[] stored = DLWPlayerShipHangarService.GetStoredModuleIdsSnapshot();
            if (buttonLabel != null)
                buttonLabel.text = "МОДУЛИ · " + stored.Length + "/" + DLWShipModuleCatalog.StorageCapacity;
            DLWPlayerShipDefinition ship = DLWPlayerShipHangarService.ActiveShipDefinition;
            if (summary != null)
                summary.text = (ship != null ? ship.DisplayName : "АКТИВНЫЙ КОРАБЛЬ НЕ ВЫБРАН") +
                    "   ·   ЗАНЯТО " + stored.Length + "/" + DLWShipModuleCatalog.StorageCapacity;
            for (int i = 0; i < slotIcons.Length; i++)
            {
                DLWShipModuleDefinition module = null;
                bool occupied = i < stored.Length && DLWShipModuleCatalog.TryGet(stored[i], out module);
                slotIcons[i].sprite = occupied ? global::DownloadedResources.Load<Sprite>(module.SpriteResourcePath) : null;
                slotIcons[i].color = occupied ? Color.white : Color.clear;
                slotTexts[i].text = occupied ? module.DisplayName + "\nЩИТ +" + Mathf.RoundToInt(module.ShieldCapacity)
                    : "ЯЧЕЙКА " + (i + 1) + "\nПУСТО";
                slotTexts[i].color = occupied ? new Color(0.48f, 0.92f, 1f, 1f)
                    : new Color(0.4f, 0.55f, 0.6f, 1f);
            }
        }

        private void OnDestroy()
        {
            DLWPlayerShipHangarService.Changed -= Refresh;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWShipModuleVisualRuntime : MonoBehaviour
    {
        private static Sprite shieldFieldSprite;
        private static Sprite shieldImpactSprite;
        private RectTransform vessel;
        private Image shieldField;
        private Image shieldInnerField;
        private Image shieldImpactField;
        private readonly Image[] modules = new Image[4];
        private float lastShield;
        private float hitVisibleUntil;
        private float hitStartedAt;
        private float hitAngle;

        internal static void Create(DLWPlayerCapsuleController player)
        {
            if (player == null || player.GetComponent<DLWShipModuleVisualRuntime>() != null) return;
            player.gameObject.AddComponent<DLWShipModuleVisualRuntime>();
        }

        private void Awake()
        {
            vessel = transform as RectTransform;
            BuildVisuals();
        }

        private void OnEnable()
        {
            DLWPlayerShipHangarService.Changed += Refresh;
            DLWPlayerCombatRuntime.CombatModeChanged += OnCombatModeChanged;
            Refresh();
        }

        private void BuildVisuals()
        {
            shieldField = DLWMarketUi.CreateImage(vessel, "InstalledShieldField", Color.clear);
            shieldField.sprite = GetShieldFieldSprite();
            shieldField.preserveAspect = false;
            shieldField.raycastTarget = false;
            shieldField.rectTransform.anchorMin = shieldField.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            shieldField.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            shieldField.rectTransform.SetSiblingIndex(0);

            shieldInnerField = DLWMarketUi.CreateImage(vessel, "InstalledShieldInnerField", Color.clear);
            shieldInnerField.sprite = GetShieldFieldSprite();
            shieldInnerField.preserveAspect = false;
            shieldInnerField.raycastTarget = false;
            shieldInnerField.rectTransform.anchorMin = shieldInnerField.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            shieldInnerField.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            shieldInnerField.rectTransform.SetSiblingIndex(1);

            shieldImpactField = DLWMarketUi.CreateImage(vessel, "InstalledShieldImpact", Color.clear);
            shieldImpactField.sprite = GetShieldImpactSprite();
            shieldImpactField.preserveAspect = false;
            shieldImpactField.raycastTarget = false;
            shieldImpactField.rectTransform.anchorMin = shieldImpactField.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            shieldImpactField.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            shieldImpactField.rectTransform.SetAsLastSibling();
            for (int i = 0; i < modules.Length; i++)
            {
                modules[i] = DLWMarketUi.CreateImage(vessel, "InstalledModule_" + (i + 1), Color.clear);
                modules[i].preserveAspect = true;
                modules[i].raycastTarget = false;
            }
        }

        private void Refresh()
        {
            DLWPlayerShipSlotRecord record = DLWPlayerShipHangarService.ActiveShip;
            DLWPlayerShipDefinition definition = DLWPlayerShipHangarService.ActiveShipDefinition;
            float currentShield = record != null ? Mathf.Max(0f, record.shield) : 0f;
            if (currentShield < lastShield - 0.01f)
            {
                hitStartedAt = Time.unscaledTime;
                hitVisibleUntil = hitStartedAt + 1.15f;
                hitAngle = UnityEngine.Random.Range(0f, 360f);
            }
            lastShield = currentShield;
            for (int i = 0; i < modules.Length; i++)
            {
                // Installed modules are internal ship equipment. Their icons belong in the
                // module bay/workshop UI and must not look pasted onto the flight sprite.
                modules[i].sprite = null;
                modules[i].color = Color.clear;
                RectTransform rect = modules[i].rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(52f, 52f);
                if (definition == null)
                    continue;
                if (definition.ModuleMount == DLWPlayerShipModuleMount.InternalNose)
                {
                    float column = i % 2 == 0 ? -0.12f : 0.12f;
                    rect.anchoredPosition = new Vector2(vessel.sizeDelta.x * column,
                        vessel.sizeDelta.y * (i < 2 ? 0.16f : -0.12f));
                    rect.sizeDelta = new Vector2(44f, 44f);
                }
                else
                {
                    float side = i % 2 == 0 ? -1f : 1f;
                    rect.anchoredPosition = new Vector2(side * vessel.sizeDelta.x * 0.43f,
                        i < 2 ? vessel.sizeDelta.y * 0.02f : -vessel.sizeDelta.y * 0.24f);
                }
                rect.SetAsLastSibling();
            }
            ResizeShield();
        }

        private void Update()
        {
            bool hit = Time.unscaledTime < hitVisibleUntil;
            bool active = lastShield > 0f && (DLWPlayerCombatRuntime.IsCombatMode || hit);
            float breathing = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 1.65f);
            float outerAlpha = active ? (hit ? 0.28f : 0.105f + breathing * 0.035f) : 0f;
            float innerAlpha = active ? (hit ? 0.13f : 0.035f + breathing * 0.018f) : 0f;
            shieldField.color = new Color(0.22f, 0.78f, 1f, outerAlpha);
            shieldInnerField.color = new Color(0.34f, 0.9f, 1f, innerAlpha);
            shieldField.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Time.unscaledTime * 1.4f);
            shieldInnerField.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -Time.unscaledTime * 0.9f);

            float hit01 = hit ? Mathf.Clamp01((hitVisibleUntil - Time.unscaledTime) /
                Mathf.Max(0.01f, hitVisibleUntil - hitStartedAt)) : 0f;
            shieldImpactField.color = new Color(0.62f, 0.94f, 1f, hit01 * hit01 * 0.72f);
            shieldImpactField.rectTransform.localRotation = Quaternion.Euler(0f, 0f, hitAngle);
        }

        private void OnCombatModeChanged(bool _) => Refresh();

        private void ResizeShield()
        {
            if (shieldField == null || vessel == null) return;
            Vector2 size = new Vector2(Mathf.Max(104f, vessel.sizeDelta.x * 1.82f),
                Mathf.Max(136f, vessel.sizeDelta.y * 1.48f));
            shieldField.rectTransform.sizeDelta = size;
            shieldInnerField.rectTransform.sizeDelta = size * 0.965f;
            shieldImpactField.rectTransform.sizeDelta = size * 1.018f;
        }

        private static Sprite GetShieldFieldSprite()
        {
            if (shieldFieldSprite != null) return shieldFieldSprite;
            const int size = 256;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "RuntimeShieldField";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            Color32[] pixels = new Color32[size * size];
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float radius = size * 0.475f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 local = (new Vector2(x, y) - center) / radius;
                float normalized = local.magnitude;
                float angle = Mathf.Atan2(local.y, local.x);
                float irregularity = Mathf.Sin(angle * 7f + 0.7f) * 0.006f +
                    Mathf.Sin(angle * 13f - 1.1f) * 0.004f;
                float rimDistance = Mathf.Abs(normalized - (0.91f + irregularity));
                float thinRim = Mathf.Clamp01(1f - rimDistance / 0.022f);
                float halo = Mathf.Clamp01(1f - rimDistance / 0.085f) * 0.18f;
                float arcVariation = 0.38f + 0.42f * Mathf.Pow(0.5f + 0.5f *
                    Mathf.Sin(angle * 5f + 0.8f), 2f);
                float interior = normalized < 0.91f ? Mathf.Clamp01((normalized - 0.55f) / 0.36f) * 0.035f : 0f;
                float lineA = EnergyLine(local.x + local.y * 0.58f, 7.5f);
                float lineB = EnergyLine(local.x - local.y * 0.58f, 7.5f);
                float lineC = EnergyLine(local.y * 1.16f, 7.5f);
                float lattice = normalized < 0.88f ? Mathf.Max(lineA, Mathf.Max(lineB, lineC)) * 0.032f : 0f;
                float value = normalized <= 1.04f ? Mathf.Max((thinRim * 0.52f + halo) * arcVariation,
                    Mathf.Max(interior, lattice)) : 0f;
                byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255f);
                pixels[y * size + x] = new Color32(128, 226, 255, alpha);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            shieldFieldSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            shieldFieldSprite.name = "RuntimeShieldFieldSprite";
            return shieldFieldSprite;
        }

        private static float EnergyLine(float value, float frequency)
        {
            float distance = Mathf.Abs(Mathf.Repeat(value * frequency + 0.5f, 1f) - 0.5f);
            return Mathf.Clamp01(1f - distance / 0.025f);
        }

        private static Sprite GetShieldImpactSprite()
        {
            if (shieldImpactSprite != null) return shieldImpactSprite;
            const int size = 256;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "RuntimeShieldImpact";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            Color32[] pixels = new Color32[size * size];
            Vector2 center = Vector2.one * ((size - 1) * 0.5f);
            float radius = size * 0.475f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 local = (new Vector2(x, y) - center) / radius;
                float normalized = local.magnitude;
                float angle = Mathf.Abs(Mathf.Atan2(local.y, local.x));
                float rim = Mathf.Clamp01(1f - Mathf.Abs(normalized - 0.91f) / 0.042f);
                float arc = Mathf.Clamp01(1f - angle / 0.72f);
                arc *= arc;
                float flare = Mathf.Clamp01(1f - Vector2.Distance(local, new Vector2(0.91f, 0f)) / 0.23f);
                float value = Mathf.Max(rim * arc, flare * flare * 0.72f);
                byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255f);
                pixels[y * size + x] = new Color32(188, 244, 255, alpha);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            shieldImpactSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f), 100f);
            shieldImpactSprite.name = "RuntimeShieldImpactSprite";
            return shieldImpactSprite;
        }

        private void OnDisable()
        {
            DLWPlayerShipHangarService.Changed -= Refresh;
            DLWPlayerCombatRuntime.CombatModeChanged -= OnCombatModeChanged;
        }
    }
}
