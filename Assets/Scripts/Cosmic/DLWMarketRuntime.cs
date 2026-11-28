using System;
using System.Collections.Generic;
using System.Collections;
using System.Security.Cryptography;
using System.Text;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWMarketBootstrap : MonoBehaviour
    {
        private const string SceneName = "DLW_Market";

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
            if (scene.name != SceneName || FindAnyObjectByType<DLWMarketBootstrap>(FindObjectsInactive.Include) != null)
                return;

            GameObject root = new GameObject("DLW_MarketRuntime");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<DLWMarketBootstrap>().Initialize();
        }

        private void Initialize()
        {
            SceneOrientationPolicy.ApplyLandscapeOnly();
            if (EventSystem.current == null && FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            gameObject.AddComponent<DLWMarketController>();
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWMarketController : MonoBehaviour
    {
        private const string ExchangeSpritePath = "DynastyLegacy/dlw_central_trade_exchange_v11";
        private const string SupplyHouseSpritePath = "DynastyLegacy/dlw_imperial_suppliers_supply_house_v10";
        private static readonly Color Gold = new Color(1f, 0.63f, 0.13f, 1f);
        private static readonly Color Orange = new Color(1f, 0.38f, 0.08f, 1f);
        private static readonly Color Cyan = new Color(0.19f, 0.86f, 1f, 1f);
        private static readonly Color Green = new Color(0.2f, 0.68f, 0.4f, 1f);
        private static readonly Color Dark = new Color(0.012f, 0.027f, 0.04f, 0.97f);
        private static readonly Color Pale = new Color(0.88f, 0.92f, 0.9f, 1f);

        private RectTransform safeAreaRoot;
        private RectTransform worldRoot;
        private RectTransform exchangeTerminal;
        private RectTransform orderTerminal;
        private DLWPlayerCapsuleController player;
        private DLWSalvageInventoryState inventory;
        private DLWMarketTradeService marketService;
        private DLWMarketWindow marketWindow;
        private GameObject interactionPrompt;
        private TMP_Text interactionTitle;
        private TMP_Text interactionHint;
        private TMP_Text interactionButtonLabel;
        private TMP_Text goldText;
        private TMP_Text cargoText;
        private bool promptTargetsOrders;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;

        private void Awake()
        {
            ProfileRuntimeBootstrap.EnsureServices();
            BuildLocation();
            ApplySafeArea(true);
        }

        private void OnDestroy()
        {
            if (inventory != null)
                inventory.Changed -= RefreshHeader;
            CurrencyService.CurrencyChanged -= RefreshHeader;
            DLWImperialCurrencyService.CurrencyChanged -= RefreshHeader;
            player?.SetMovementLocked(false);
        }

        private void Update()
        {
            if (lastSafeArea != Screen.safeArea || lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height)
                ApplySafeArea(false);
            RefreshInteractionPrompt();
        }

        private void BuildLocation()
        {
            GameObject canvasObject = new GameObject("DLWMarketCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            Stretch(canvasRect);
            Image backdrop = DLWMarketUi.CreateImage(canvasRect, "MarketBackdrop", Color.white);
            DLWOrbitalSceneLayout.ApplySharedBackground(backdrop);
            Stretch(backdrop.rectTransform);

            safeAreaRoot = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            safeAreaRoot.SetParent(canvasRect, false);
            Stretch(safeAreaRoot);
            worldRoot = DLWOrbitalSceneLayout.CreateWorldObjectsRoot(canvasRect, safeAreaRoot);

            BuildHeader();
            BuildWorld();
            inventory = DLWSalvageInventoryState.Load();
            marketService = new DLWMarketTradeService(inventory);
            player = DLWPlayerCapsuleController.Create(worldRoot);
            BuildInteractionPrompt();
            DLWProfessionDutyRuntime.Create(orderTerminal, safeAreaRoot, worldRoot,
                "work-organization", "ОРГАНИЗАЦИЯ РАБОТ",
                "Оплаченный завершённый цикл назначенного добывающего или транспортного контракта.");
            DLWProfessionDutyRuntime.Create(exchangeTerminal, safeAreaRoot, worldRoot,
                "appraisal", "ОЦЕНКА ТОРГОВОГО ЛОТА",
                "Реализованный на Центральной бирже лот: сервер списал груз, применил биржевую цену, зачислил SOL и сохранил уникальный receipt.");
            marketWindow = DLWMarketWindow.Create(safeAreaRoot, marketService, player);
            DLWOrbitalZoomController.Create(worldRoot, safeAreaRoot);

            if (player != null)
            {
                player.transform.SetAsLastSibling();
                player.RefreshObstacles();
            }

            inventory.Changed += RefreshHeader;
            CurrencyService.CurrencyChanged += RefreshHeader;
            DLWImperialCurrencyService.CurrencyChanged += RefreshHeader;
            RefreshHeader();
        }

        private void BuildHeader()
        {
            Image header = DLWMarketUi.CreatePanel(safeAreaRoot, "MarketHeader", Dark, Gold);
            DLWMarketUi.SetAnchors(header.rectTransform, new Vector2(0.016f, 0.918f), new Vector2(0.984f, 0.985f));

            TMP_Text title = DLWMarketUi.CreateText(header.rectTransform, "Title", "ТОРГОВЫЙ УЗЕЛ  ·  №7",
                24f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.018f, 0.12f), new Vector2(0.25f, 0.88f));
            title.color = Pale;

            TMP_Text orbit = DLWMarketUi.CreateText(header.rectTransform, "Orbit", "I ИМПЕРСКАЯ ОРБИТА",
                14f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(orbit.rectTransform, new Vector2(0.26f, 0.12f), new Vector2(0.44f, 0.88f));
            orbit.color = Gold;

            goldText = DLWMarketUi.CreateText(header.rectTransform, "GoldBalance", string.Empty, 17f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(goldText.rectTransform, new Vector2(0.45f, 0.12f), new Vector2(0.64f, 0.88f));
            goldText.color = Gold;

            cargoText = DLWMarketUi.CreateText(header.rectTransform, "CargoBalance", string.Empty, 15f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(cargoText.rectTransform, new Vector2(0.65f, 0.12f), new Vector2(0.8f, 0.88f));
            cargoText.color = Cyan;

            TMP_Text cluster = DLWMarketUi.CreateText(header.rectTransform, "Cluster", "DLW.MARKET",
                13f, FontStyles.Bold, TextAlignmentOptions.Right);
            DLWMarketUi.SetAnchors(cluster.rectTransform, new Vector2(0.805f, 0.12f), new Vector2(0.87f, 0.88f));
            cluster.color = Green;
        }

        private void BuildWorld()
        {
            RectTransform structures = new GameObject("MarketStructures", typeof(RectTransform)).GetComponent<RectTransform>();
            structures.SetParent(worldRoot, false);
            Stretch(structures);

            Sprite exchangeSprite = global::DownloadedResources.Load<Sprite>(ExchangeSpritePath) ??
                global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_market_exchange_station_v1");
            if (exchangeSprite == null)
                Debug.LogError("[DynastyLegacy] Market exchange sprite is missing: " + ExchangeSpritePath);

            RectTransform exchange = CreateWorldSprite(structures, "CentralTradeExchange", exchangeSprite,
                new Vector2(0f, 180f), new Vector2(1900f, 1900f), Color.white);
            AddObstacle(exchange, new Vector2(820f, 820f));
            CreateWorldLabel(structures, "ExchangeLabel", "ЦЕНТРАЛЬНАЯ ТОРГОВАЯ БИРЖА",
                new Vector2(0f, -790f), new Vector2(840f, 74f), Gold, 28f);
            structures.Find("ExchangeLabel").SetParent(exchange, true);

            Sprite supplyHouseSprite = global::DownloadedResources.Load<Sprite>(SupplyHouseSpritePath) ??
                global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_imperial_suppliers_supply_house_v3");
            if (supplyHouseSprite == null)
                Debug.LogError("[DynastyLegacy] Suppliers League building sprite is missing: " + SupplyHouseSpritePath);
            RectTransform supplyHouse = CreateWorldSprite(structures, "ImperialSuppliersSupplyHouse",
                supplyHouseSprite, new Vector2(2950f, 150f), new Vector2(1650f, 1375f), Color.white);
            AddObstacle(supplyHouse, new Vector2(690f, 560f));
            TMP_Text leagueTitle = CreateWorldLabel(structures, "LeagueLabel", "ЛИГА ИМПЕРСКИХ СНАБЖЕНЦЕВ",
                new Vector2(2950f, -720f), new Vector2(900f, 68f), Cyan, 21f);
            TMP_Text leagueFunctions = CreateWorldLabel(structures, "LeagueFunctions",
                "ПРЕДСТАВИТЕЛЬСТВО  ·  СКЛАД  ·  РАСЧЁТЫ В SOL",
                new Vector2(2950f, -785f), new Vector2(900f, 54f), Green, 15f);
            supplyHouse.gameObject.AddComponent<DLWOnlineMerchantWarehouseView>().Configure(
                "merchant-league-warehouse-7", supplyHouse.GetComponent<Image>(), leagueTitle, leagueFunctions);
            // These labels are positioned by the online warehouse view in world-parent coordinates.
            // Keep that ownership intact; suppress only the permanent caption presentation.
            leagueTitle.gameObject.AddComponent<CanvasGroup>().alpha = 0f;
            leagueFunctions.gameObject.AddComponent<CanvasGroup>().alpha = 0f;
            DLWNavigationTarget.Attach(supplyHouse, "ЛИГА ИМПЕРСКИХ СНАБЖЕНЦЕВ");

            exchangeTerminal = CreateInvisibleMarker(structures, "ExchangeTerminal", new Vector2(0f, -760f));
            orderTerminal = CreateInvisibleMarker(structures, "ImperialOrdersTerminal", new Vector2(0f, 760f));
        }

        private static RectTransform CreateInvisibleMarker(Transform parent, string name, Vector2 position)
        {
            RectTransform marker = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            marker.SetParent(parent, false);
            Center(marker, position, new Vector2(20f, 20f));
            return marker;
        }

        private RectTransform CreateWorldSprite(Transform parent, string name, Sprite sprite, Vector2 position,
            Vector2 size, Color color)
        {
            Image image = DLWMarketUi.CreateImage(parent, name, color);
            RectTransform rect = image.rectTransform;
            Center(rect, position, size);
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return rect;
        }

        private void CreateCargoDock(Transform parent, string name, Vector2 position, Vector2 size, Color accent, int direction)
        {
            Image panel = DLWMarketUi.CreatePanel(parent, name, new Color(0.025f, 0.055f, 0.065f, 0.98f), accent);
            Center(panel.rectTransform, position, size);
            AddObstacle(panel.rectTransform, size * 0.43f);

            TMP_Text label = DLWMarketUi.CreateText(panel.rectTransform, "Label", name.Contains("Container")
                    ? "КОНТЕЙНЕРНАЯ ПЛАТФОРМА" : "ГРУЗОВОЙ ПРИЧАЛ",
                20f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(label.rectTransform, new Vector2(0.08f, 0.65f), new Vector2(0.92f, 0.91f));
            label.color = accent;

            for (int i = 0; i < 6; i++)
            {
                Image container = DLWMarketUi.CreatePanel(panel.rectTransform, "CargoContainer_" + (i + 1),
                    i % 3 == 0 ? new Color(0.12f, 0.26f, 0.2f, 1f) : new Color(0.14f, 0.17f, 0.19f, 1f),
                    i % 2 == 0 ? Gold : Cyan);
                float x = 0.09f + (i % 3) * 0.29f;
                float y = i < 3 ? 0.39f : 0.12f;
                DLWMarketUi.SetAnchors(container.rectTransform, new Vector2(x, y), new Vector2(x + 0.23f, y + 0.18f));
            }

            Image bridge = DLWMarketUi.CreatePanel(panel.rectTransform, "EnergyBridge", new Color(accent.r, accent.g, accent.b, 0.28f), accent);
            if (direction < 0)
                DLWMarketUi.SetAnchors(bridge.rectTransform, new Vector2(0.94f, 0.42f), new Vector2(1.26f, 0.58f));
            else
                DLWMarketUi.SetAnchors(bridge.rectTransform, new Vector2(-0.26f, 0.42f), new Vector2(0.06f, 0.58f));
            bridge.raycastTarget = false;
        }

        private RectTransform CreateTerminal(Transform parent, string name, string labelText, Vector2 position, Color accent)
        {
            Image panel = DLWMarketUi.CreatePanel(parent, name, new Color(0.02f, 0.07f, 0.075f, 0.99f), accent);
            Center(panel.rectTransform, position, new Vector2(560f, 250f));
            AddObstacle(panel.rectTransform, new Vector2(235f, 90f));
            TMP_Text label = DLWMarketUi.CreateText(panel.rectTransform, "Label", labelText, 23f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(label.rectTransform, new Vector2(28f, 22f), new Vector2(-28f, -22f));
            label.color = accent;
            return panel.rectTransform;
        }

        private void CreateServiceModule(Transform parent, string name, string labelText, Vector2 position,
            Color accent, float rotationSpeed)
        {
            Image panel = DLWMarketUi.CreatePanel(parent, name, new Color(0.018f, 0.052f, 0.063f, 0.98f), accent);
            Center(panel.rectTransform, position, new Vector2(760f, 520f));
            AddObstacle(panel.rectTransform, new Vector2(310f, 205f));
            TMP_Text label = DLWMarketUi.CreateText(panel.rectTransform, "Label", labelText, 22f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(label.rectTransform, new Vector2(0.08f, 0.38f), new Vector2(0.92f, 0.68f));
            label.color = accent;
            panel.gameObject.AddComponent<DLWMarketModuleMotion>().Configure(24f, rotationSpeed, position.x * 0.001f);
        }

        private static RectTransform CreateDockMarker(Transform parent, string name, Vector2 position)
        {
            RectTransform marker = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            marker.SetParent(parent, false);
            Center(marker, position, new Vector2(10f, 10f));
            return marker;
        }

        private static void CreateBeacon(Transform parent, Vector2 position, Color accent, float phase)
        {
            Image root = DLWMarketUi.CreatePanel(parent, "NavigationBeacon", new Color(0.015f, 0.04f, 0.055f, 1f), accent);
            Center(root.rectTransform, position, new Vector2(92f, 210f));
            AddObstacle(root.rectTransform, new Vector2(38f, 82f));
            Image light = DLWMarketUi.CreateImage(root.rectTransform, "BeaconLight", accent);
            DLWMarketUi.SetAnchors(light.rectTransform, new Vector2(0.28f, 0.62f), new Vector2(0.72f, 0.82f));
            light.gameObject.AddComponent<DLWMarketBeaconPulse>().Configure(phase);
        }

        private static TMP_Text CreateWorldLabel(Transform parent, string name, string value, Vector2 position,
            Vector2 size, Color color, float fontSize)
        {
            TMP_Text text = DLWMarketUi.CreateText(parent, name, value, fontSize, FontStyles.Bold,
                TextAlignmentOptions.Center);
            Center(text.rectTransform, position, size);
            text.color = color;
            return text;
        }

        private void BuildInteractionPrompt()
        {
            Image panel = DLWMarketUi.CreatePanel(safeAreaRoot, "MarketInteractionPrompt", Dark, Gold);
            DLWMarketUi.SetAnchors(panel.rectTransform, new Vector2(0.32f, 0.055f), new Vector2(0.68f, 0.19f));
            interactionPrompt = panel.gameObject;
            interactionTitle = DLWMarketUi.CreateText(panel.rectTransform, "Title", string.Empty, 20f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(interactionTitle.rectTransform, new Vector2(0.04f, 0.63f), new Vector2(0.96f, 0.91f));
            interactionTitle.color = Gold;
            interactionHint = DLWMarketUi.CreateText(panel.rectTransform, "Hint", string.Empty, 13f,
                FontStyles.Normal, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(interactionHint.rectTransform, new Vector2(0.05f, 0.42f), new Vector2(0.95f, 0.64f));
            interactionHint.color = Pale;
            Button open = DLWMarketUi.CreateButton(panel.rectTransform, "OpenMarket", "ОТКРЫТЬ РЫНОК",
                new Color(0.08f, 0.16f, 0.12f, 1f), Gold, OpenMarket, 17f);
            DLWMarketUi.SetAnchors(open.image.rectTransform, new Vector2(0.22f, 0.08f), new Vector2(0.78f, 0.4f));
            interactionButtonLabel = open.GetComponentInChildren<TMP_Text>();
            DLWObjectActionRuntime.Bind(interactionPrompt, open, safeAreaRoot,
                () => promptTargetsOrders ? orderTerminal : exchangeTerminal, "ТОРГОВЫЙ УЗЕЛ");
            interactionPrompt.SetActive(false);
        }

        private void OpenMarket()
        {
            if (marketWindow != null)
                marketWindow.Open(promptTargetsOrders);
            if (interactionPrompt != null)
                interactionPrompt.SetActive(false);
        }

        private void RefreshInteractionPrompt()
        {
            if (interactionPrompt == null || player == null || marketWindow == null || marketWindow.IsOpen)
            {
                if (interactionPrompt != null)
                    interactionPrompt.SetActive(false);
                return;
            }

            RectTransform capsule = player.transform as RectTransform;
            if (capsule == null || exchangeTerminal == null || orderTerminal == null)
                return;
            float exchangeDistance = Vector2.Distance(capsule.anchoredPosition, exchangeTerminal.anchoredPosition);
            float orderDistance = Vector2.Distance(capsule.anchoredPosition, orderTerminal.anchoredPosition);
            float nearest = Mathf.Min(exchangeDistance, orderDistance);
            bool visible = nearest <= 500f;
            interactionPrompt.SetActive(visible);
            if (!visible)
                return;

            promptTargetsOrders = orderDistance < exchangeDistance;
            interactionTitle.text = promptTargetsOrders ? "ТЕРМИНАЛ ИМПЕРСКИХ ЗАКАЗОВ" : "ЦЕНТРАЛЬНАЯ ТОРГОВАЯ БИРЖА";
            interactionHint.text = promptTargetsOrders
                ? "Капсула удержит позицию на время передачи ресурсов."
                : "Доступны камень, металлолом, водяной лёд и продовольствие.";
            if (interactionButtonLabel != null)
                interactionButtonLabel.text = promptTargetsOrders ? "ОТКРЫТЬ ЗАКАЗЫ" : "ОТКРЫТЬ РЫНОК";
        }

        private void RefreshHeader()
        {
            if (goldText != null)
                goldText.text = "SOL  ·  " + DLWImperialCurrencyService.Solars;
            if (cargoText != null && inventory != null)
                cargoText.text = "ГРУЗ  ·  " + inventory.CurrentWeight + "/" + DLWSalvageInventoryState.MaximumWeight;
        }

        private void ApplySafeArea(bool force)
        {
            if (safeAreaRoot == null || Screen.width <= 0 || Screen.height <= 0)
                return;
            Rect safe = Screen.safeArea;
            Vector2Int size = new Vector2Int(Screen.width, Screen.height);
            if (!force && safe == lastSafeArea && size == lastScreenSize)
                return;
            lastSafeArea = safe;
            lastScreenSize = size;
            DLWLandscapeSafeArea.Apply(safeAreaRoot, safe);
        }

        private static void AddObstacle(RectTransform rect, Vector2 halfSize)
        {
            rect.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, halfSize);
        }

        private static void Center(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect) => Stretch(rect, Vector2.zero, Vector2.zero);

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = min;
            rect.offsetMax = max;
        }
    }

    internal static class DLWMarketUi
    {
        internal static Image CreatePanel(Transform parent, string name, Color color, Color outlineColor)
        {
            Image panel = CreateImage(parent, name, color);
            Outline outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = outlineColor;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            outline.useGraphicAlpha = true;
            DLWPhoneHudStyle.LegacyPanel(panel); return panel;
        }

        internal static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject value = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            value.transform.SetParent(parent, false);
            Image image = value.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        internal static TMP_Text CreateText(Transform parent, string name, string value, float size,
            FontStyles style, TextAlignmentOptions alignment)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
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

        internal static Button CreateButton(Transform parent, string name, string label, Color background,
            Color foreground, UnityEngine.Events.UnityAction action, float fontSize)
        {
            Image image = CreatePanel(parent, name, background, new Color(foreground.r, foreground.g, foreground.b, 0.82f));
            image.raycastTarget = true;
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            ColorBlock colors = button.colors;
            colors.highlightedColor = Color.Lerp(background, Color.white, 0.16f);
            colors.pressedColor = Color.Lerp(background, Color.black, 0.22f);
            button.colors = colors;
            TMP_Text text = CreateText(image.rectTransform, "Label", label, fontSize, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, new Vector2(8f, 4f), new Vector2(-8f, -4f));
            text.color = foreground;
            DLWPhoneHudStyle.LegacyButton(button); return button;
        }

        internal static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        internal static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = min;
            rect.offsetMax = max;
        }
    }

    internal sealed class DLWMarketModuleMotion : MonoBehaviour
    {
        // Infrastructure is stationary in every sector. Keep the existing setup API
        // and canonical origin for saved transforms and multi-step editor undo.
        private RectTransform rect;
        private Vector2 origin;

        private void Awake() => CaptureOrigin();

        private void CaptureOrigin()
        {
            rect = transform as RectTransform;
            origin = rect != null ? rect.anchoredPosition : Vector2.zero;
            enabled = false;
        }

        internal void Configure(float driftAmplitude, float spinSpeed, float driftPhase) => CaptureOrigin();

        internal Vector2 MovementOrigin => origin;

        internal void Rebase(Vector2 newOrigin)
        {
            if (rect == null) rect = transform as RectTransform;
            origin = newOrigin;
            if (rect != null) rect.anchoredPosition = newOrigin;
            enabled = false;
        }
    }

    internal sealed class DLWMarketBeaconPulse : MonoBehaviour
    {
        private Image image;
        private float phase;

        internal void Configure(float value)
        {
            image = GetComponent<Image>();
            phase = value;
        }

        private void Update()
        {
            if (image == null)
                return;
            Color color = image.color;
            color.a = 0.45f + Mathf.Sin(Time.unscaledTime * 2.6f + phase) * 0.35f;
            image.color = color;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWMarketWindow : MonoBehaviour
    {
        private enum Tab
        {
            Market,
            Orders,
            Cargo,
            Surplus
        }

        private static readonly Color Gold = new Color(1f, 0.63f, 0.13f, 1f);
        private static readonly Color Cyan = new Color(0.19f, 0.86f, 1f, 1f);
        private static readonly Color Green = new Color(0.2f, 0.68f, 0.4f, 1f);
        private static readonly Color Pale = new Color(0.88f, 0.92f, 0.9f, 1f);
        private static readonly Color Panel = new Color(0.014f, 0.035f, 0.05f, 0.985f);

        private readonly Button[] tabButtons = new Button[4];
        private readonly Button[] offerButtons = new Button[4];
        private readonly TMP_Text[] offerLabels = new TMP_Text[4];
        private readonly TMP_Text[] cargoSlotTexts = new TMP_Text[DLWSalvageInventoryState.MaximumCargoSlotCount];
        private readonly TMP_Text[] marketCargoSlotTexts = new TMP_Text[DLWSalvageInventoryState.MaximumCargoSlotCount];

        private DLWMarketTradeService service;
        private DLWPlayerCapsuleController player;
        private GameObject root;
        private GameObject marketPanel;
        private GameObject ordersPanel;
        private GameObject cargoPanel;
        private GameObject surplusPanel;
        private DLWImperialSurplusTab surplus;
        private TMP_Text titleText;
        private TMP_Text balanceText;
        private TMP_Text selectedText;
        private TMP_Text quoteText;
        private TMP_Text quantityText;
        private TMP_Text resultText;
        private TMP_Text marketCargoSummary;
        private TMP_Text cargoSummary;
        private TMP_Text orderStatus;
        private TMP_Text dynastyStatus;
        private Button orderButton;
        private Button buyButton;
        private Button sellButton;
        private Tab activeTab;
        private int selectedOffer;
        private int quantity = 1;

        internal bool IsOpen => root != null && root.activeSelf;

        internal static DLWMarketWindow Create(RectTransform parent, DLWMarketTradeService marketService,
            DLWPlayerCapsuleController capsule)
        {
            Image background = DLWMarketUi.CreatePanel(parent, "MarketFullscreenWindow", Panel, Gold);
            DLWGameplayModalGuard.Attach(background.gameObject);
            DLWMarketUi.SetAnchors(background.rectTransform, new Vector2(0.012f, 0.018f), new Vector2(0.988f, 0.988f));
            background.raycastTarget = true;
            DLWMarketWindow window = background.gameObject.AddComponent<DLWMarketWindow>();
            window.root = background.gameObject;
            window.service = marketService;
            window.player = capsule;
            window.Build(background.rectTransform);
            window.root.SetActive(false);
            return window;
        }

        private void OnEnable()
        {
            if (service == null)
                return;
            service.Inventory.Changed += Refresh;
            CurrencyService.CurrencyChanged += Refresh;
            DLWImperialCurrencyService.CurrencyChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (service != null)
                service.Inventory.Changed -= Refresh;
            CurrencyService.CurrencyChanged -= Refresh;
            DLWImperialCurrencyService.CurrencyChanged -= Refresh;
        }

        private void OnDestroy()
        {
            player?.SetMovementLocked(false);
        }

        internal void Open(bool openOrders)
        {
            if (root == null)
                return;
            if (player != null)
            {
                player.HoldPosition();
                player.SetMovementLocked(true);
            }
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            SetTab(openOrders ? Tab.Orders : Tab.Market);
        }

        private void Close()
        {
            if (surplus != null && surplus.Busy) return;
            surplusPanel?.SetActive(false);
            if (root != null)
                root.SetActive(false);
            if (player != null)
            {
                player.HoldPosition();
                player.SetMovementLocked(false);
            }
        }

        private void Build(RectTransform parent)
        {
            TMP_Text eyebrow = DLWMarketUi.CreateText(parent, "Eyebrow", "ЦЕНТРАЛЬНАЯ ОРБИТАЛЬНАЯ БИРЖА ИМПЕРИИ",
                14f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(eyebrow.rectTransform, new Vector2(0.025f, 0.932f), new Vector2(0.55f, 0.975f));
            eyebrow.color = Gold;
            titleText = DLWMarketUi.CreateText(parent, "Title", "РЫНОК РЕСУРСОВ", 28f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(titleText.rectTransform, new Vector2(0.025f, 0.875f), new Vector2(0.52f, 0.94f));
            titleText.color = Pale;
            balanceText = DLWMarketUi.CreateText(parent, "Balance", string.Empty, 18f,
                FontStyles.Bold, TextAlignmentOptions.Right);
            DLWMarketUi.SetAnchors(balanceText.rectTransform, new Vector2(0.55f, 0.89f), new Vector2(0.79f, 0.975f));
            balanceText.color = Gold;
            Button close = DLWMarketUi.CreateButton(parent, "Close", "ЗАКРЫТЬ  ×", new Color(0.15f, 0.045f, 0.035f, 1f),
                Pale, Close, 17f);
            DLWMarketUi.SetAnchors(close.image.rectTransform, new Vector2(0.81f, 0.89f), new Vector2(0.972f, 0.995f));

            string[] tabNames = { "РЫНОК", "ИМПЕРСКИЕ ЗАКАЗЫ", "ГРУЗ КАПСУЛЫ", "ИЗЛИШКИ" };
            for (int i = 0; i < tabButtons.Length; i++)
            {
                int captured = i;
                tabButtons[i] = DLWMarketUi.CreateButton(parent, "Tab_" + tabNames[i], tabNames[i],
                    new Color(0.025f, 0.075f, 0.085f, 1f), Pale, () => SetTab((Tab)captured), 17f);
                float x = 0.025f + i * 0.205f;
                DLWMarketUi.SetAnchors(tabButtons[i].image.rectTransform, new Vector2(x, 0.75f), new Vector2(x + 0.19f, 0.87f));
            }

            marketPanel = CreateContentRoot(parent, "MarketTabContent");
            ordersPanel = CreateContentRoot(parent, "OrdersTabContent");
            cargoPanel = CreateContentRoot(parent, "CargoTabContent");
            surplusPanel = CreateContentRoot(parent, "SurplusTabContent");
            surplus = surplusPanel.AddComponent<DLWImperialSurplusTab>();
            surplus.Build((RectTransform)surplusPanel.transform);
            surplusPanel.SetActive(false);
            BuildMarketTab(marketPanel.transform as RectTransform);
            BuildOrdersTab(ordersPanel.transform as RectTransform);
            BuildCargoTab(cargoPanel.transform as RectTransform);

            resultText = DLWMarketUi.CreateText(parent, "Result", "Выберите ресурс и количество.", 16f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(resultText.rectTransform, new Vector2(0.16f, 0.018f), new Vector2(0.84f, 0.072f));
            resultText.color = Cyan;
        }

        private void BuildMarketTab(RectTransform parent)
        {
            Image offersCard = DLWMarketUi.CreatePanel(parent, "Offers", new Color(0.02f, 0.055f, 0.065f, 1f), Gold);
            DLWMarketUi.SetAnchors(offersCard.rectTransform, new Vector2(0.018f, 0.03f), new Vector2(0.31f, 0.97f));
            CreateCardTitle(offersCard.rectTransform, "ПРЕДЛОЖЕНИЯ РЫНКА", Gold);
            for (int i = 0; i < offerButtons.Length; i++)
            {
                int captured = i;
                offerButtons[i] = DLWMarketUi.CreateButton(offersCard.rectTransform, "Offer_" + i,
                    string.Empty, new Color(0.035f, 0.095f, 0.1f, 1f), Pale, () => SelectOffer(captured), 17f);
                float top = 0.82f - i * 0.19f;
                DLWMarketUi.SetAnchors(offerButtons[i].image.rectTransform, new Vector2(0.07f, top - 0.14f), new Vector2(0.93f, top));
                offerLabels[i] = offerButtons[i].GetComponentInChildren<TMP_Text>();
            }

            Image tradeCard = DLWMarketUi.CreatePanel(parent, "Trade", new Color(0.018f, 0.048f, 0.062f, 1f), Cyan);
            DLWMarketUi.SetAnchors(tradeCard.rectTransform, new Vector2(0.325f, 0.03f), new Vector2(0.67f, 0.97f));
            CreateCardTitle(tradeCard.rectTransform, "ПАРАМЕТРЫ СДЕЛКИ", Cyan);
            selectedText = DLWMarketUi.CreateText(tradeCard.rectTransform, "Selected", string.Empty, 24f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(selectedText.rectTransform, new Vector2(0.06f, 0.71f), new Vector2(0.94f, 0.84f));
            selectedText.color = Pale;
            quoteText = DLWMarketUi.CreateText(tradeCard.rectTransform, "Quote", string.Empty, 18f,
                FontStyles.Normal, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(quoteText.rectTransform, new Vector2(0.07f, 0.48f), new Vector2(0.93f, 0.7f));
            quoteText.color = Pale;

            Button minusTen = DLWMarketUi.CreateButton(tradeCard.rectTransform, "MinusTen", "−10",
                new Color(0.06f, 0.09f, 0.1f, 1f), Pale, () => ChangeQuantity(-10), 18f);
            Button minusOne = DLWMarketUi.CreateButton(tradeCard.rectTransform, "MinusOne", "−",
                new Color(0.06f, 0.09f, 0.1f, 1f), Pale, () => ChangeQuantity(-1), 22f);
            quantityText = DLWMarketUi.CreateText(tradeCard.rectTransform, "Quantity", "1", 28f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            Button plusOne = DLWMarketUi.CreateButton(tradeCard.rectTransform, "PlusOne", "+",
                new Color(0.06f, 0.09f, 0.1f, 1f), Pale, () => ChangeQuantity(1), 22f);
            Button plusTen = DLWMarketUi.CreateButton(tradeCard.rectTransform, "PlusTen", "+10",
                new Color(0.06f, 0.09f, 0.1f, 1f), Pale, () => ChangeQuantity(10), 18f);
            Button[] quantityButtons = { minusTen, minusOne, plusOne, plusTen };
            float[] quantityX = { 0.08f, 0.245f, 0.605f, 0.77f };
            for (int i = 0; i < quantityButtons.Length; i++)
                DLWMarketUi.SetAnchors(quantityButtons[i].image.rectTransform, new Vector2(quantityX[i], 0.36f), new Vector2(quantityX[i] + 0.145f, 0.46f));
            DLWMarketUi.SetAnchors(quantityText.rectTransform, new Vector2(0.4f, 0.36f), new Vector2(0.6f, 0.46f));
            quantityText.color = Gold;

            buyButton = DLWMarketUi.CreateButton(tradeCard.rectTransform, "Buy", "КУПИТЬ",
                new Color(0.055f, 0.2f, 0.12f, 1f), Gold, () => Execute(DLWMarketOperation.Buy), 20f);
            sellButton = DLWMarketUi.CreateButton(tradeCard.rectTransform, "Sell", "ПРОДАТЬ",
                new Color(0.16f, 0.075f, 0.035f, 1f), Gold, () => Execute(DLWMarketOperation.Sell), 20f);
            DLWMarketUi.SetAnchors(buyButton.image.rectTransform, new Vector2(0.08f, 0.18f), new Vector2(0.47f, 0.31f));
            DLWMarketUi.SetAnchors(sellButton.image.rectTransform, new Vector2(0.53f, 0.18f), new Vector2(0.92f, 0.31f));

            Image cargoCard = DLWMarketUi.CreatePanel(parent, "CargoPreview", new Color(0.018f, 0.052f, 0.055f, 1f), Green);
            DLWMarketUi.SetAnchors(cargoCard.rectTransform, new Vector2(0.685f, 0.03f), new Vector2(0.982f, 0.97f));
            CreateCardTitle(cargoCard.rectTransform, "ГРУЗ АКТИВНОГО СУДНА", Green);
            marketCargoSummary = DLWMarketUi.CreateText(cargoCard.rectTransform, "Summary", string.Empty, 17f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(marketCargoSummary.rectTransform, new Vector2(0.06f, 0.72f), new Vector2(0.94f, 0.83f));
            marketCargoSummary.color = Cyan;
            for (int i = 0; i < marketCargoSlotTexts.Length; i++)
            {
                Image slot = DLWMarketUi.CreatePanel(cargoCard.rectTransform, "Slot_" + (i + 1),
                    new Color(0.025f, 0.075f, 0.075f, 1f), Green);
                int row = i / 2;
                int column = i % 2;
                float x = 0.05f + column * 0.47f;
                float top = 0.69f - row * 0.145f;
                DLWMarketUi.SetAnchors(slot.rectTransform, new Vector2(x, top - 0.105f), new Vector2(x + 0.43f, top));
                marketCargoSlotTexts[i] = DLWMarketUi.CreateText(slot.rectTransform, "Label", string.Empty, 13f,
                    FontStyles.Bold, TextAlignmentOptions.Center);
                DLWMarketUi.Stretch(marketCargoSlotTexts[i].rectTransform, new Vector2(8f, 5f), new Vector2(-8f, -5f));
                marketCargoSlotTexts[i].color = Pale;
            }
        }

        private void BuildOrdersTab(RectTransform parent)
        {
            Image orderCard = DLWMarketUi.CreatePanel(parent, "StoneOrder", new Color(0.025f, 0.055f, 0.06f, 1f), Gold);
            DLWMarketUi.SetAnchors(orderCard.rectTransform, new Vector2(0.06f, 0.12f), new Vector2(0.64f, 0.92f));
            CreateCardTitle(orderCard.rectTransform, "ПОСТАВКА КАМНЯ ДЛЯ УКРЕПЛЕНИЙ", Gold);
            TMP_Text body = DLWMarketUi.CreateText(orderCard.rectTransform, "Body",
                "Имперская стена принимает стандартную партию строительного камня.\n\n" +
                "ТРЕБУЕТСЯ  ·  10 КАМНЯ\nНАГРАДА  ·  +2 СЛАВЫ  ·  +1 РЕПУТАЦИИ\n\n" +
                "Передача необратима и будет записана в хронику действий.",
                21f, FontStyles.Normal, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(body.rectTransform, new Vector2(0.08f, 0.35f), new Vector2(0.92f, 0.78f));
            body.color = Pale;
            orderButton = DLWMarketUi.CreateButton(orderCard.rectTransform, "CompleteOrder", "ПЕРЕДАТЬ 10 КАМНЯ",
                new Color(0.1f, 0.19f, 0.1f, 1f), Gold, CompleteOrder, 20f);
            DLWMarketUi.SetAnchors(orderButton.image.rectTransform, new Vector2(0.24f, 0.16f), new Vector2(0.76f, 0.3f));

            Image statusCard = DLWMarketUi.CreatePanel(parent, "OrderStatus", new Color(0.018f, 0.045f, 0.06f, 1f), Cyan);
            DLWMarketUi.SetAnchors(statusCard.rectTransform, new Vector2(0.68f, 0.12f), new Vector2(0.94f, 0.92f));
            CreateCardTitle(statusCard.rectTransform, "СОСТОЯНИЕ ДИНАСТИИ", Cyan);
            dynastyStatus = DLWMarketUi.CreateText(statusCard.rectTransform, "Dynasty", string.Empty, 21f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(dynastyStatus.rectTransform, new Vector2(0.08f, 0.43f), new Vector2(0.92f, 0.75f));
            dynastyStatus.color = Pale;
            orderStatus = DLWMarketUi.CreateText(statusCard.rectTransform, "OrderHint", string.Empty, 17f,
                FontStyles.Normal, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(orderStatus.rectTransform, new Vector2(0.08f, 0.18f), new Vector2(0.92f, 0.42f));
            orderStatus.color = Green;
        }

        private void BuildCargoTab(RectTransform parent)
        {
            cargoSummary = DLWMarketUi.CreateText(parent, "CargoSummary", string.Empty, 24f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(cargoSummary.rectTransform, new Vector2(0.15f, 0.78f), new Vector2(0.85f, 0.92f));
            cargoSummary.color = Cyan;
            for (int i = 0; i < cargoSlotTexts.Length; i++)
            {
                int row = i / 4;
                int column = i % 4;
                float x = 0.035f + column * 0.242f;
                float y = 0.47f - row * 0.31f;
                Image slot = DLWMarketUi.CreatePanel(parent, "CargoSlot_" + (i + 1),
                    new Color(0.022f, 0.065f, 0.07f, 1f), i % 2 == 0 ? Gold : Green);
                DLWMarketUi.SetAnchors(slot.rectTransform, new Vector2(x, y), new Vector2(x + 0.215f, y + 0.24f));
                cargoSlotTexts[i] = DLWMarketUi.CreateText(slot.rectTransform, "Label", string.Empty, 17f,
                    FontStyles.Bold, TextAlignmentOptions.Center);
                DLWMarketUi.Stretch(cargoSlotTexts[i].rectTransform, new Vector2(18f, 14f), new Vector2(-18f, -14f));
                cargoSlotTexts[i].color = Pale;
            }
        }

        private static GameObject CreateContentRoot(Transform parent, string name)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            DLWMarketUi.SetAnchors(rect, new Vector2(0.015f, 0.075f), new Vector2(0.985f, 0.735f));
            return rect.gameObject;
        }

        private static void CreateCardTitle(RectTransform parent, string value, Color color)
        {
            TMP_Text text = DLWMarketUi.CreateText(parent, "CardTitle", value, 18f, FontStyles.Bold,
                TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(text.rectTransform, new Vector2(0.04f, 0.86f), new Vector2(0.96f, 0.96f));
            text.color = color;
        }

        private void SetTab(Tab tab)
        {
            if (surplus.Busy) return;
            activeTab = tab;
            marketPanel.SetActive(tab == Tab.Market);
            ordersPanel.SetActive(tab == Tab.Orders);
            cargoPanel.SetActive(tab == Tab.Cargo);
            surplusPanel.SetActive(tab == Tab.Surplus);
            resultText.gameObject.SetActive(tab != Tab.Surplus);
            titleText.text = tab == Tab.Market ? "РЫНОК РЕСУРСОВ" : tab == Tab.Orders ? "ИМПЕРСКИЕ ЗАКАЗЫ" :
                tab == Tab.Cargo ? "ГРУЗ КАПСУЛЫ" : "ИМПЕРСКИЕ ИЗЛИШКИ";
            for (int i = 0; i < tabButtons.Length; i++)
            {
                Image image = tabButtons[i].image;
                image.color = i == (int)tab ? new Color(1f, .92f, .77f, 1f) : new Color(.82f, .9f, .94f, 1f);
            }
            Refresh();
        }

        private void SelectOffer(int index)
        {
            selectedOffer = Mathf.Clamp(index, 0, service.Offers.Count - 1);
            resultText.text = "Предложение выбрано. Проверьте цену, вес и итог.";
            resultText.color = Cyan;
            Refresh();
        }

        private void ChangeQuantity(int delta)
        {
            quantity = Mathf.Clamp(quantity + delta, 1, 100);
            Refresh();
        }

        private void Execute(DLWMarketOperation operation)
        {
            DLWMarketOffer offer = service.Offers[selectedOffer];
            buyButton.interactable = false;
            sellButton.interactable = false;
            resultText.text = "ПОДТВЕРЖДЕНИЕ СДЕЛКИ В СЕТИ…";
            resultText.color = Cyan;
            bool started = DLWOnlineWorldRuntime.TryExecuteCentralMarketTrade(offer.ResourceId, operation,
                quantity, (success, totalPrice) =>
                {
                    resultText.text = success
                        ? (operation == DLWMarketOperation.Buy ? "ПОКУПКА" : "ПРОДАЖА") +
                          " ПОДТВЕРЖДЕНА  ·  " + totalPrice + " SOL"
                        : "БИРЖА НЕ ПОДТВЕРДИЛА СДЕЛКУ";
                    resultText.color = success ? Green : new Color(1f, 0.4f, 0.2f, 1f);
                    Refresh();
                });
            if (!started)
            {
                resultText.text = "ДЛЯ ТОРГОВЛИ НУЖНО ПОДКЛЮЧЕНИЕ К ОНЛАЙН-МИРУ";
                resultText.color = new Color(1f, 0.4f, 0.2f, 1f);
                Refresh();
            }
        }

        private void CompleteOrder()
        {
            DLWMarketTransactionResult result = service.CompleteStoneOrder();
            resultText.text = result.Message;
            resultText.color = result.Success ? Green : new Color(1f, 0.4f, 0.2f, 1f);
            Refresh();
        }

        private void Refresh()
        {
            if (service == null)
                return;
            DLWSalvageInventoryState inventory = service.Inventory;
            if (balanceText != null)
                balanceText.text = "SOL  ·  " + DLWImperialCurrencyService.Solars +
                    "     ВЕС  ·  " + inventory.CurrentWeight + "/" + inventory.ActiveMaximumWeight;

            for (int i = 0; i < offerButtons.Length; i++)
            {
                DLWMarketOffer offer = service.Offers[i];
                if (offerLabels[i] != null)
                    offerLabels[i].text = DLWSalvageInventoryState.GetResourceDisplayName(offer.ResourceId) + "\n" +
                        "КУПИТЬ " + offer.BuyPrice + "  ·  ПРОДАТЬ " + offer.SellPrice;
                offerButtons[i].image.color = i == selectedOffer
                    ? new Color(1f, .92f, .77f, 1f)
                    : new Color(.82f, .9f, .94f, 1f);
            }

            if (selectedText != null)
            {
                DLWMarketOffer offer = service.Offers[selectedOffer];
                DLWMarketQuote buy = service.GetQuote(selectedOffer, DLWMarketOperation.Buy, quantity);
                DLWMarketQuote sell = service.GetQuote(selectedOffer, DLWMarketOperation.Sell, quantity);
                selectedText.text = DLWSalvageInventoryState.GetResourceDisplayName(offer.ResourceId);
                quoteText.text = "КОЛИЧЕСТВО  ·  " + quantity + "\nВЕС ПАРТИИ  ·  " + buy.TotalWeight + "\n" +
                    "ПОКУПКА  ·  " + buy.TotalPrice + " SOL\nПРОДАЖА  ·  " + sell.TotalPrice + " SOL";
                quantityText.text = quantity.ToString();
                buyButton.interactable = DLWOnlineWorldRuntime.CanUseServerWorld &&
                    inventory.GetAcceptableAmount(offer.ResourceId, quantity) == quantity &&
                    buy.TotalPrice <= DLWImperialCurrencyService.Solars;
                sellButton.interactable = DLWOnlineWorldRuntime.CanUseServerWorld &&
                    inventory.GetResourceTotal(offer.ResourceId) >= quantity;
            }

            string summary = "ВЕС  " + inventory.CurrentWeight + "/" + inventory.ActiveMaximumWeight +
                "  ·  СЛОТОВ  " + UsedSlots(inventory) + "/" + inventory.ActiveSlotCount;
            if (marketCargoSummary != null)
                marketCargoSummary.text = summary;
            if (cargoSummary != null)
                cargoSummary.text = "ГРУЗ АКТИВНОГО СУДНА  ·  " + summary;

            for (int i = 0; i < DLWSalvageInventoryState.MaximumCargoSlotCount; i++)
            {
                bool active = i < inventory.ActiveSlotCount;
                if (marketCargoSlotTexts[i] != null)
                    marketCargoSlotTexts[i].transform.parent.gameObject.SetActive(active);
                if (cargoSlotTexts[i] != null)
                    cargoSlotTexts[i].transform.parent.gameObject.SetActive(active);
                if (!active)
                    continue;
                string label = BuildSlotLabel(inventory, i, false);
                if (marketCargoSlotTexts[i] != null)
                    marketCargoSlotTexts[i].text = label;
                if (cargoSlotTexts[i] != null)
                    cargoSlotTexts[i].text = BuildSlotLabel(inventory, i, true);
            }

            if (orderButton != null)
            {
                int stone = inventory.GetResourceTotal(DLWSalvageInventoryState.StoneResourceId);
                orderButton.interactable = !service.IsStoneOrderCompleted &&
                    stone >= DLWMarketTradeService.StoneOrderAmount;
                orderStatus.text = "КАМЕНЬ В КАПСУЛЕ  ·  " + stone + "\n" +
                    (service.IsStoneOrderCompleted ? "ЗАКАЗ УЖЕ ВЫПОЛНЕН" :
                        orderButton.interactable ? "ПАРТИЯ ГОТОВА К ПЕРЕДАЧЕ" :
                        "НУЖНО ЕЩЁ " + Mathf.Max(0, 10 - stone) + " КАМНЯ");
                DynastyLegacyState state = service.DynastyState;
                dynastyStatus.text = state.dynastyName + "\n\nСЛАВА  ·  " + state.glory + "\nРЕПУТАЦИЯ  ·  " + state.reputation;
            }
        }

        private static int UsedSlots(DLWSalvageInventoryState inventory)
        {
            int count = 0;
            for (int i = 0; i < inventory.ActiveSlotCount; i++)
            {
                if (inventory.GetSlotAmount(i) > 0)
                    count++;
            }
            return count;
        }

        private static string BuildSlotLabel(DLWSalvageInventoryState inventory, int index, bool detailed)
        {
            int amount = inventory.GetSlotAmount(index);
            string resource = DLWSalvageInventoryState.GetResourceDisplayName(inventory.GetSlotResourceId(index));
            return detailed
                ? "СЛОТ " + (index + 1) + "\n" + resource + "  ·  " + amount + "/" + DLWSalvageInventoryState.StackCapacity +
                  "\nВЕС  ·  " + inventory.GetSlotWeight(index)
                : "СЛОТ " + (index + 1) + "  ·  " + resource + "  " + amount + "/" + DLWSalvageInventoryState.StackCapacity;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWImperialSurplusTab : MonoBehaviour
    {
        private const string Route = "/dynasty/world/imperial-surplus";

        [Serializable] private sealed class Offer
        {
            public string missionId, itemId;
            public int quantity, unitPriceSol;
        }

        [Serializable] private sealed class Quote
        {
            public string id, itemId;
            public int quantity, unitPriceSol;
            public long expiresAtUnix;
        }

        [Serializable] private sealed class QuoteRequest
        {
            public string missionId;
            public int quantity;
        }

        [Serializable] private sealed class Order
        {
            public string transactionId, quoteId;
            public int quantity;
        }

        [Serializable] private sealed class Response
        {
            public bool success;
            public string error;
            public Offer[] offers;
            public Quote quote;
        }

        private TMP_Text details, status, actionLabel;
        private Button actionButton;
        private Offer[] offers = Array.Empty<Offer>();
        private Quote quote;
        private Order pendingOrder;
        private string session;
        private string pendingOrderKey;
        private int index;
        private int quantity = 1;
        internal bool Busy { get; private set; }

        internal void Build(RectTransform root)
        {
            details = DLWObjectWindowUi.Label(root, "SurplusDetails", "", 30, new Vector2(.06f,.48f), new Vector2(.94f,.94f));
            status = DLWObjectWindowUi.Label(root, "SurplusStatus", "", 24, new Vector2(.06f,.05f), new Vector2(.94f,.22f));
            details.alignment = status.alignment = TextAlignmentOptions.Center;
            AddButton(root, "‹ ПАРТИЯ", .02f, .15f, () => ChangeSelection(-1, 0));
            AddButton(root, "ПАРТИЯ ›", .18f, .15f, () => ChangeSelection(1, 0));
            AddButton(root, "−", .34f, .07f, () => ChangeSelection(0, -1));
            AddButton(root, "+", .42f, .07f, () => ChangeSelection(0, 1));
            AddButton(root, "ОБНОВИТЬ", .50f, .16f, LoadOffers);
            actionButton = AddButton(root, "КОТИРОВКА", .67f, .31f, Act);
            actionLabel = actionButton.GetComponentInChildren<TMP_Text>();
        }

        private Button AddButton(RectTransform root, string label, float x, float width, Action click) =>
            DLWObjectWindowUi.Button(root, label, label, () => { if (!Busy) click(); },
                new Vector2(x,.27f), new Vector2(x + width,.44f));

        private void OnEnable()
        {
            if (actionButton != null) LoadOffers();
        }

        private void OnDisable() => Busy = false;

        private bool SyncSession()
        {
            string token = ProfileService.GetCurrentSessionToken();
            if (string.Equals(token, session, StringComparison.Ordinal)) return false;
            session = token;
            pendingOrderKey = null;
            if (!string.IsNullOrWhiteSpace(token))
            {
                using var sha = SHA256.Create();
                pendingOrderKey = "dlw.surplus.pending." + Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(token)));
            }
            pendingOrder = null;
            if (pendingOrderKey != null && PlayerPrefs.HasKey(pendingOrderKey))
            {
                try { pendingOrder = JsonUtility.FromJson<Order>(PlayerPrefs.GetString(pendingOrderKey)); }
                catch (ArgumentException) { ClearPendingOrder(); }
                if (pendingOrder != null && (string.IsNullOrEmpty(pendingOrder.transactionId) ||
                    string.IsNullOrEmpty(pendingOrder.quoteId) || pendingOrder.quantity <= 0)) ClearPendingOrder();
            }
            quote = null;
            offers = Array.Empty<Offer>();
            index = 0;
            quantity = 1;
            return true;
        }

        private void LoadOffers()
        {
            SyncSession();
            if (pendingOrder == null) StartCoroutine(Send("", null));
            else Refresh();
        }

        private void ClearPendingOrder()
        {
            pendingOrder = null;
            if (pendingOrderKey == null) return;
            PlayerPrefs.DeleteKey(pendingOrderKey);
            PlayerPrefs.Save();
        }

        private void ChangeSelection(int page, int step)
        {
            if (offers.Length == 0 || pendingOrder != null) return;
            index = Mathf.Clamp(index + page, 0, offers.Length - 1);
            quantity = page == 0 ? Mathf.Clamp(quantity + step, 1, offers[index].quantity) : 1;
            quote = null;
            status.text = "";
            Refresh();
        }

        private void Act()
        {
            if (SyncSession()) { LoadOffers(); return; }
            if (pendingOrder != null)
            {
                StartCoroutine(Send("/purchase", JsonUtility.ToJson(pendingOrder)));
                return;
            }
            if (offers.Length == 0) return;
            if (quote == null || quote.expiresAtUnix <= DateTimeOffset.UtcNow.ToUnixTimeSeconds())
            {
                quote = null;
                StartCoroutine(Send("/quote", JsonUtility.ToJson(new QuoteRequest
                {
                    missionId = offers[index].missionId, quantity = quantity
                })));
                return;
            }
            pendingOrder = new Order { transactionId = Guid.NewGuid().ToString("N"), quoteId = quote.id,
                quantity = quote.quantity };
            string body = JsonUtility.ToJson(pendingOrder);
            if (pendingOrderKey != null)
            {
                PlayerPrefs.SetString(pendingOrderKey, body);
                PlayerPrefs.Save();
            }
            StartCoroutine(Send("/purchase", body));
        }

        private void Refresh()
        {
            var offer = offers.Length == 0 ? null : offers[index];
            string name = offer?.itemId == "metal_ore" ? "Металлическая руда" : "Минеральный реголит";
            details.text = offer == null ? "Нет доступных партий." :
                $"{name}  ·  {index + 1}/{offers.Length}\nВ наличии {offer.quantity}  ·  Выбрано {quantity}\n" +
                (quote == null ? $"{offer.unitPriceSol} SOL за единицу" : $"К оплате {(long)quote.unitPriceSol * quote.quantity} SOL");
            actionButton.interactable = !Busy && (offer != null || pendingOrder != null);
            actionLabel.text = pendingOrder != null ? "ПРОВЕРИТЬ ПОКУПКУ" :
                quote != null ? "ПОДТВЕРДИТЬ ПОКУПКУ" : "ПОЛУЧИТЬ КОТИРОВКУ";
        }

        private IEnumerator Send(string suffix, string json)
        {
            Busy = true;
            status.text = "Связь с биржей…";
            Refresh();
            string token = session;
            string url = BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, Route + suffix);
            using var request = json == null ? UnityWebRequest.Get(url) : new UnityWebRequest(url, "POST");
            if (json != null)
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
            }
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, token);
            request.timeout = 8;
            yield return request.SendWebRequest();
            Busy = false;
            if (SyncSession())
            {
                status.text = "Сессия обновилась. Обновите каталог.";
                Refresh();
                yield break;
            }
            Response response = null;
            try { response = JsonUtility.FromJson<Response>(request.downloadHandler.text); }
            catch (ArgumentException) { }
            if (BackendEndpoints.RequestFailed(request) || response?.success != true)
            {
                if (suffix.Length == 0)
                {
                    offers = Array.Empty<Offer>();
                    index = 0;
                    quote = null;
                }
                if (suffix == "/purchase" && (request.responseCode == 400 || request.responseCode == 409))
                {
                    ClearPendingOrder();
                    quote = null;
                }
                status.text = response?.error switch
                {
                    "surplus-dock-presence-required" => "Подойдите к месту выдачи и повторите запрос.",
                    "not-enough-sol" => "Недостаточно SOL.",
                    "player-cargo-capacity-insufficient" => "Недостаточно места в грузовом отсеке.",
                    "surplus-quote-unavailable" or "surplus-pickup-stock-unavailable" => "Цена или остаток изменились. Обновите каталог.",
                    _ => pendingOrder != null ? "Ответ потерян. Проверьте покупку повторно." : "Биржа временно недоступна."
                };
            }
            else if (suffix == "/quote")
            {
                quote = response.quote;
                status.text = "Проверьте итог и подтвердите покупку.";
            }
            else
            {
                offers = response.offers ?? Array.Empty<Offer>();
                if (suffix == "/purchase") ClearPendingOrder();
                quote = null;
                index = 0;
                quantity = 1;
                status.text = suffix == "/purchase" ? "Груз зачислен. Обновите каталог." : "";
            }
            Refresh();
        }
    }

    internal sealed class DLWMarketTrafficController : MonoBehaviour
    {
        private const string CargoSpritePath = "DynastyLegacy/dlw_resource_cargo_ship_v1";
        private const string ShuttleSpritePath = "DynastyLegacy/dlw_agrarian_cargo_transport_v1";
        private const int ShipCount = 6;
        private readonly List<DLWOrbitalObstacle> stationObstacles = new List<DLWOrbitalObstacle>(24);
        private readonly DLWAgrarianCargoAgentModel[] models = new DLWAgrarianCargoAgentModel[ShipCount];
        private readonly DLWAgrarianCargoShipEntity[] entities = new DLWAgrarianCargoShipEntity[ShipCount];
        private RectTransform worldRoot;
        private RectTransform playerRect;
        private List<RectTransform> dockingMarkers;
        private Vector2[] dockingPoints;

        internal static void Create(RectTransform parent, List<RectTransform> markers)
        {
            if (parent == null || markers == null || markers.Count < 3)
                return;
            DLWMarketTrafficController traffic = parent.gameObject.AddComponent<DLWMarketTrafficController>();
            traffic.worldRoot = parent;
            traffic.dockingMarkers = markers;
            traffic.BuildTraffic();
        }

        private void BuildTraffic()
        {
            Sprite cargoSprite = global::DownloadedResources.Load<Sprite>(CargoSpritePath);
            Sprite shuttleSprite = global::DownloadedResources.Load<Sprite>(ShuttleSpritePath);
            if (cargoSprite == null || shuttleSprite == null)
            {
                Debug.LogError("[DynastyLegacy] Market traffic sprites are missing.");
                enabled = false;
                return;
            }

            stationObstacles.AddRange(worldRoot.GetComponentsInChildren<DLWOrbitalObstacle>(true));
            dockingPoints = new Vector2[dockingMarkers.Count];
            UpdateDockingPoints();
            RectTransform layer = new GameObject("NeutralMarketTraffic", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(worldRoot, false);
            DLWMarketUi.Stretch(layer, Vector2.zero, Vector2.zero);

            for (int i = 0; i < ShipCount; i++)
            {
                int start = i % dockingPoints.Length;
                int target = (start + 1 + i % 2) % dockingPoints.Length;
                Vector2 startPosition = dockingPoints[start] + new Vector2((i % 2 == 0 ? 1f : -1f) * 120f, 90f);
                DLWAgrarianCargoAgentModel model = new DLWAgrarianCargoAgentModel();
                model.Configure(700 + i, startPosition, target,
                    i % 2 == 0 ? new Vector2(56f, 88f) : new Vector2(46f, 72f));
                models[i] = model;
                entities[i] = CreateShip(layer, i % 2 == 0 ? cargoSprite : shuttleSprite, model, i);
            }

            DLWPlayerCapsuleController player = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (player != null)
            {
                playerRect = player.transform as RectTransform;
                player.transform.SetAsLastSibling();
                player.RefreshObstacles();
            }
        }

        private void Update()
        {
            if (dockingPoints == null)
                return;
            float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            UpdateDockingPoints();
            for (int i = 0; i < models.Length; i++)
                models[i]?.Tick(deltaTime, dockingPoints, stationObstacles, models, playerRect != null,
                    playerRect != null ? playerRect.anchoredPosition : Vector2.zero, new Vector2(38f, 52f));
            for (int i = 0; i < entities.Length; i++)
                entities[i]?.RefreshVisual(deltaTime);
        }

        private void UpdateDockingPoints()
        {
            for (int i = 0; i < dockingMarkers.Count; i++)
                dockingPoints[i] = dockingMarkers[i] != null ? dockingMarkers[i].anchoredPosition : Vector2.zero;
        }

        private static DLWAgrarianCargoShipEntity CreateShip(RectTransform parent, Sprite sprite,
            DLWAgrarianCargoAgentModel model, int index)
        {
            RectTransform root = new GameObject("NeutralTradeShip_" + (index + 1).ToString("00"), typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = model.Position;
            bool cargoShip = index % 2 == 0;
            root.sizeDelta = cargoShip ? new Vector2(132f, 198f) : new Vector2(108f, 162f);

            RectTransform trailRect = new GameObject("EngineTrail", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(DLWPatrolEngineTrailGraphic)).GetComponent<RectTransform>();
            trailRect.SetParent(root, false);
            trailRect.anchorMin = trailRect.anchorMax = new Vector2(0.5f, 0f);
            trailRect.pivot = new Vector2(0.5f, 1f);
            trailRect.anchoredPosition = new Vector2(0f, 10f);
            trailRect.sizeDelta = new Vector2(26f, 92f);
            DLWPatrolEngineTrailGraphic trail = trailRect.GetComponent<DLWPatrolEngineTrailGraphic>();
            trail.raycastTarget = false;

            Image body = DLWMarketUi.CreateImage(root, "ShipBody", Color.white);
            DLWMarketUi.Stretch(body.rectTransform, Vector2.zero, Vector2.zero);
            body.sprite = sprite;
            body.preserveAspect = true;
            DLWOrbitalObstacle obstacle = root.gameObject.AddComponent<DLWOrbitalObstacle>();
            obstacle.Configure(Vector2.zero, cargoShip ? new Vector2(56f, 88f) : new Vector2(46f, 72f));
            DLWAgrarianCargoShipEntity entity = root.gameObject.AddComponent<DLWAgrarianCargoShipEntity>();
            entity.Configure(model, root, body, trail, obstacle);
            return entity;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWOnlineMerchantWarehouseView : MonoBehaviour
    {
        private string entityId;
        private RectTransform root;
        private Image body;
        private TMP_Text titleLabel;
        private TMP_Text statusLabel;
        private Vector2 titleOffset;
        private Vector2 statusOffset;
        private Vector2 fallbackPosition;
        private float fallbackAngle;
        private DLWOrbitalObstacle[] obstacles = Array.Empty<DLWOrbitalObstacle>();
        private Color baseColor = Color.white;
        private bool obstaclesEnabled = true;

        internal void Configure(string onlineEntityId, Image bodyImage, TMP_Text onlineTitleLabel,
            TMP_Text onlineStatusLabel)
        {
            entityId = onlineEntityId ?? string.Empty;
            root = transform as RectTransform;
            body = bodyImage;
            titleLabel = onlineTitleLabel;
            statusLabel = onlineStatusLabel;
            baseColor = body != null ? body.color : Color.white;
            if (root != null)
            {
                fallbackPosition = root.anchoredPosition;
                fallbackAngle = root.localEulerAngles.z;
            }
            if (root != null && titleLabel != null)
                titleOffset = titleLabel.rectTransform.anchoredPosition - root.anchoredPosition;
            if (root != null && statusLabel != null)
                statusOffset = statusLabel.rectTransform.anchoredPosition - root.anchoredPosition;
            obstacles = GetComponentsInChildren<DLWOrbitalObstacle>(true);
            RefreshFromServer();
        }

        private void OnEnable()
        {
            DLWOnlineMerchantWarehouseRuntime.Changed += RefreshFromServer;
            RefreshFromServer();
        }

        private void OnDisable()
        {
            DLWOnlineMerchantWarehouseRuntime.Changed -= RefreshFromServer;
        }

        private void RefreshFromServer()
        {
            DLWOnlineMerchantWarehouseSnapshot state = DLWOnlineMerchantWarehouseRuntime.Current;
            if (!DLWOnlineMerchantWarehouseRuntime.HasServerState || state == null ||
                !string.Equals(state.EntityId, entityId, StringComparison.Ordinal))
            {
                if (statusLabel != null)
                    statusLabel.text = "ПРЕДСТАВИТЕЛЬСТВО  ·  СКЛАД  ·  СИНХРОНИЗАЦИЯ";
                return;
            }

            if (!state.HasPhysicalState)
            {
                if (root != null)
                {
                    root.anchoredPosition = fallbackPosition;
                    root.localEulerAngles = new Vector3(0f, 0f, fallbackAngle);
                }
                if (body != null)
                    body.color = baseColor;
                if (statusLabel != null)
                {
                    statusLabel.text = "ONLINE  ·  СКЛАД " + state.StoredUnits + "  ·  ОБНОВЛЕНИЕ УЗЛА";
                    statusLabel.color = new Color(0.2f, 0.8f, 0.48f, 1f);
                }
                SetObstacleState(true);
                return;
            }

            if (root != null)
            {
                root.anchoredPosition = state.Position;
                root.localEulerAngles = new Vector3(0f, 0f, state.Angle);
                if (titleLabel != null)
                    titleLabel.rectTransform.anchoredPosition = state.Position + titleOffset;
                if (statusLabel != null)
                    statusLabel.rectTransform.anchoredPosition = state.Position + statusOffset;
            }

            float health01 = Mathf.Clamp01(state.Health / Mathf.Max(1f, state.MaximumHealth));
            if (body != null)
            {
                Color damaged = new Color(0.46f, 0.2f, 0.14f, baseColor.a);
                body.color = Color.Lerp(damaged, baseColor, health01);
            }

            if (statusLabel != null)
            {
                statusLabel.text = state.Health > 0f
                    ? "ONLINE  ·  СКЛАД " + state.StoredUnits + "/" + state.StorageCapacity +
                      "  ·  ЩИТ " + Mathf.RoundToInt(state.Shield) + "/" + Mathf.RoundToInt(state.MaximumShield)
                    : "ОБЪЕКТ ВЫВЕДЕН ИЗ СТРОЯ  ·  ОЖИДАЕТ ВОССТАНОВЛЕНИЯ";
                statusLabel.color = state.Health > 0f
                    ? new Color(0.2f, 0.8f, 0.48f, 1f)
                    : new Color(1f, 0.34f, 0.2f, 1f);
            }

            SetObstacleState(state.Health > 0f);
        }

        private void SetObstacleState(bool enabled)
        {
            if (obstaclesEnabled == enabled)
                return;
            obstaclesEnabled = enabled;
            for (int i = 0; i < obstacles.Length; i++)
                if (obstacles[i] != null) obstacles[i].enabled = enabled;
            DLWPlayerCapsuleController player = FindAnyObjectByType<DLWPlayerCapsuleController>();
            player?.RefreshObstacles();
        }
    }
}
