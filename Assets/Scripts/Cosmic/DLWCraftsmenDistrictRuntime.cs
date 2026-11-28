using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWCraftsmenDistrictBootstrap : MonoBehaviour
    {
        private const string SceneName = "DLW_CraftsmenDistrict";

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
            if (scene.name != SceneName || FindAnyObjectByType<DLWCraftsmenDistrictBootstrap>(FindObjectsInactive.Include) != null)
                return;
            GameObject root = new GameObject("DLWCraftsmenDistrictRuntime");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<DLWCraftsmenDistrictBootstrap>().Initialize();
        }

        private void Initialize()
        {
            SceneOrientationPolicy.ApplyLandscapeOnly();
            if (EventSystem.current == null && FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            DLWCraftsmenProductionService.Ensure();
            DLWCentralProcessorService.Ensure();
            gameObject.AddComponent<DLWCraftsmenDistrictController>();
            gameObject.AddComponent<DLWBlueprintStoreRuntime>();
        }
    }

    internal interface IDLWCapsuleRepairTarget
    {
        float CurrentHull { get; }
        float MaximumHull { get; }
        bool TryRepair(int repairKitAmount, out string result);
    }

    [DisallowMultipleComponent]
    internal sealed class DLWCraftsmenDistrictController : MonoBehaviour
    {
        private const float InteractionDistance = 610f;
        private static readonly Color Ink = new Color(0.018f, 0.04f, 0.05f, 0.985f);
        private static readonly Color Panel = new Color(0.025f, 0.075f, 0.075f, 0.97f);
        private static readonly Color Green = new Color(0.28f, 0.9f, 0.62f, 1f);
        private static readonly Color Cyan = new Color(0.2f, 0.82f, 1f, 1f);
        private static readonly Color Copper = new Color(0.92f, 0.48f, 0.16f, 1f);
        private static readonly Color Gold = new Color(0.95f, 0.76f, 0.28f, 1f);
        private static readonly Color Ivory = new Color(0.9f, 0.94f, 0.88f, 1f);

        private RectTransform safeAreaRoot;
        private RectTransform worldRoot;
        private RectTransform centralShipyard;
        private RectTransform blueprintEngineeringCenter;
        private RectTransform centralProcessor;
        private RectTransform fuelSynthesisStation;
        private DLWPlayerCapsuleController capsule;
        private DLWOrbitalZoomController zoom;
        private DLWOrbitalTransitSystem transit;
        private DLWCraftsmenProductionService production;
        private DLWImperialStorageService imperialStorage;
        private DLWCraftsmenStationActivity activity;
        private readonly List<DLWCraftsmenStationActivity> productionActivities = new List<DLWCraftsmenStationActivity>(4);
        private DLWProductionOrderState lastObservedOrderState = DLWProductionOrderState.Completed;
        private bool controlsCaptured;
        private bool previousCapsuleEnabled;
        private bool previousZoomEnabled;
        private bool previousTransitEnabled;
        private GameObject prompt;
        private GameObject overlay;
        private TMP_Text contentTitle;
        private TMP_Text primaryText;
        private TMP_Text secondaryText;
        private TMP_Text notice;
        private TMP_Text actionLabel;
        private Button actionButton;
        private Button shipTypeButton;
        private TMP_Text shipTypeLabel;
        private Button[] tabs;
        private int selectedTab;
        private bool selectedCargoShip;
        private float nextRefresh;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;

        private void Awake()
        {
            production = DLWCraftsmenProductionService.Ensure();
            production.RefreshMaterials();
            production.Changed += OnProductionChanged;
            imperialStorage = new DLWImperialStorageService();
            imperialStorage.Changed += OnStorageChanged;
            BuildLocation();
            ApplySafeArea(true);
        }

        private void OnDestroy()
        {
            if (production != null)
                production.Changed -= OnProductionChanged;
            if (imperialStorage != null)
            {
                imperialStorage.Changed -= OnStorageChanged;
                imperialStorage.Dispose();
                imperialStorage = null;
            }
            RestoreControls();
        }

        private void Update()
        {
            if (lastSafeArea != Screen.safeArea || lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height)
                ApplySafeArea(false);
            UpdateProximity();
            if (Time.unscaledTime < nextRefresh)
                return;
            nextRefresh = Time.unscaledTime + 0.25f;
            if (overlay != null && overlay.activeSelf)
                RefreshWindow();
            bool working = production.GetActiveOrder()?.State == DLWProductionOrderState.InProgress;
            for (int i = 0; i < productionActivities.Count; i++)
                productionActivities[i].SetWorking(working);
        }

        private void BuildLocation()
        {
            GameObject canvasObject = new GameObject("DLWCraftsmenDistrictCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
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

            Image backdrop = Image(canvasRect, "CraftsmenDeepSpace", Color.white);
            backdrop.sprite = global::DownloadedResources.Load<Sprite>(DLWOrbitalSceneLayout.SpaceBackgroundResourcePath);
            DLWOrbitalSceneLayout.ApplySharedBackground(backdrop);
            Stretch(backdrop.rectTransform);
            backdrop.raycastTarget = false;
            safeAreaRoot = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            safeAreaRoot.SetParent(canvasRect, false);
            Stretch(safeAreaRoot);
            worldRoot = DLWOrbitalSceneLayout.CreateWorldObjectsRoot(canvasRect, safeAreaRoot);
            DLWElementProcessingComplexRuntime.ConfigureWorld(worldRoot, DynastyDistrictCatalog.CraftsmenDistrictScene);

            BuildWorld();
            DLWElementProcessingComplexRuntime.Build(worldRoot, safeAreaRoot, DynastyDistrictCatalog.CraftsmenDistrictScene);
            DLWOrbitalSceneLayout.InstallNavigation(worldRoot, safeAreaRoot);
            DLWElementProcessingComplexRuntime.InstallTerminals(worldRoot, safeAreaRoot, DynastyDistrictCatalog.CraftsmenDistrictScene);
            DLWProfessionWorkOrdersRuntime.Install(worldRoot, safeAreaRoot);
            capsule = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            zoom = worldRoot.GetComponent<DLWOrbitalZoomController>();
            transit = worldRoot.GetComponent<DLWOrbitalTransitSystem>();
            capsule?.RefreshObstacles();
            BuildPrompt();
            BuildWindow();
            DLWCentralProcessorTerminal.Create(safeAreaRoot, centralProcessor, capsule, zoom, transit,
                "ЦЕНТРАЛЬНЫЙ БИОПРОЦЕССОР",
                new[] { "dlw.central_processor.food", "dlw.central_processor.medicine", "dlw.central_processor.fiber" });
            DLWFuelSynthesisTerminal.Create(safeAreaRoot, fuelSynthesisStation, capsule);
        }

        private void BuildWorld()
        {
            RectTransform structures = WorldLayer("CraftsmenStructures", 2);

            centralShipyard = Structure(structures, "ImperialIndustrialShipyardAurion", "DynastyLegacy/dlw_env_imperial_industrial_shipyard_v25",
                new Vector2(0f, 2500f), new Vector2(1700f, 1130f), "ИМПЕРСКАЯ ПРОМЫСЛОВАЯ ВЕРФЬ «АУРИОН»", Green);
            centralShipyard.gameObject.AddComponent<DLWCraftsmenIndustrialShipyard>().Configure();
            activity = centralShipyard.gameObject.AddComponent<DLWCraftsmenStationActivity>();
            activity.Configure(Green, Copper, 0.35f);
            productionActivities.Add(activity);

            blueprintEngineeringCenter = Structure(structures, "ImperialBlueprintEngineeringCenter",
                "DynastyLegacy/dlw_blueprint_engineering_center_v16", new Vector2(2500f, 900f),
                new Vector2(1650f, 1100f), "ИМПЕРСКИЙ ЦЕНТР ЧЕРТЕЖЕЙ И ИНЖЕНЕРИИ", Cyan);

            centralProcessor = Structure(structures, "CentralImperialProcessor",
                "DynastyLegacy/dlw_env_imperial_central_processor_v22", new Vector2(-2500f, 900f),
                new Vector2(1700f, 1130f), "ЦЕНТРАЛЬНЫЙ ИМПЕРСКИЙ ПЕРЕРАБОТЧИК", Copper);
            centralProcessor.gameObject.AddComponent<DLWConstructionMaterialsProcessorStatus>();
            BuildCarbonConcentrateBuffer(structures);

            fuelSynthesisStation = Structure(structures, "ImperialFuelSynthesisStation",
                "DynastyLegacy/dlw_imperial_fuel_synthesis_station_v17", new Vector2(2550f, -1550f),
                new Vector2(1550f, 1450f), "ИМПЕРСКИЙ ТОПЛИВНО-СИНТЕЗИРУЮЩИЙ КОМПЛЕКС", Copper);
            fuelSynthesisStation.gameObject.AddComponent<DLWCraftsmenStationActivity>().Configure(Copper, Cyan, 0.2f);

            RectTransform oxygenComplex = Structure(structures, "ImperialOxygenComplex",
                "DynastyLegacy/dlw_imperial_oxygen_complex_v04", new Vector2(-2500f, -1550f),
                new Vector2(1550f, 1450f), "ИМПЕРСКИЙ АТМОСФЕРНЫЙ КОМПЛЕКС", Cyan);
            oxygenComplex.gameObject.AddComponent<DLWOxygenComplexStatus>().Configure();
            oxygenComplex.gameObject.AddComponent<DLWCraftsmenStationActivity>().Configure(Cyan, Gold, 0.65f);

            RectTransform rationFactory = Structure(structures, "ImperialRationFactory",
                "DynastyLegacy/dlw_imperial_ration_factory_v05", new Vector2(0f, -1900f),
                new Vector2(1420f, 1400f), "ИМПЕРСКИЙ КОМПЛЕКС ПИЩЕВЫХ ПАЙКОВ", Gold);
            rationFactory.gameObject.AddComponent<DLWRationFactoryRuntime>().Configure(safeAreaRoot, worldRoot, rationFactory);
            rationFactory.gameObject.AddComponent<DLWCraftsmenStationActivity>().Configure(Gold, Cyan, 0.48f);
        }

        private void BuildCarbonConcentrateBuffer(RectTransform structures)
        {
            RectTransform root = new GameObject("CarbonConcentrateBuffer19", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(structures, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = new Vector2(-4200f, 2100f);
            root.sizeDelta = new Vector2(1120f, 620f);

            Image shell = PanelImage(root, "BufferShell", new Color(0.018f, 0.055f, 0.06f, 0.96f), Copper);
            Stretch(shell.rectTransform);
            shell.raycastTarget = false;
            TMP_Text title = Text(root, "Title", "ВЫХОДНОЙ НАКОПИТЕЛЬ №19", 18f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            Anchors(title.rectTransform, new Vector2(0.05f, 0.76f), new Vector2(0.95f, 0.96f));
            title.color = Copper;

            string[] ids = { "carbon_concentrate", "sulfide_concentrate", "phosphate_concentrate" };
            TMP_Text[] amounts = new TMP_Text[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                float left = 0.035f + i * 0.325f;
                Image cell = PanelImage(root, "ConcentrateCell_" + i,
                    new Color(0.025f, 0.11f, 0.12f, 0.9f), new Color(Cyan.r, Cyan.g, Cyan.b, 0.45f));
                Anchors(cell.rectTransform, new Vector2(left, 0.08f), new Vector2(left + 0.285f, 0.72f));
                cell.raycastTarget = false;
                Image icon = Image(cell.rectTransform, "Icon", Color.white);
                icon.sprite = global::DownloadedResources.Load<Sprite>(DLWCarbonResourcePresentation.IconPath(ids[i]));
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                Anchors(icon.rectTransform, new Vector2(0.2f, 0.30f), new Vector2(0.8f, 0.92f));
                TMP_Text name = Text(cell.rectTransform, "Name", DLWCarbonResourcePresentation.Name(ids[i]), 10f,
                    FontStyles.Bold, TextAlignmentOptions.Center);
                Anchors(name.rectTransform, new Vector2(0.04f, 0.14f), new Vector2(0.96f, 0.34f));
                name.color = Ivory;
                amounts[i] = Text(cell.rectTransform, "Amount", "—", 16f,
                    FontStyles.Bold, TextAlignmentOptions.Center);
                Anchors(amounts[i].rectTransform, new Vector2(0.04f, 0.01f), new Vector2(0.96f, 0.17f));
                amounts[i].color = Cyan;
            }
            root.gameObject.AddComponent<DLWCarbonConcentrateBufferStatus>().Configure(amounts);
            root.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, root.sizeDelta * 0.32f);
        }

        private RectTransform WorldLayer(string name, int sibling)
        {
            RectTransform layer = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(worldRoot, false);
            layer.anchorMin = layer.anchorMax = layer.pivot = new Vector2(0.5f, 0.5f);
            layer.sizeDelta = DLWOrbitalSceneLayout.WorldHalfSize * 2f;
            layer.SetSiblingIndex(Mathf.Min(sibling, worldRoot.childCount - 1));
            return layer;
        }

        private static RectTransform Structure(RectTransform parent, string name, string resource, Vector2 position, Vector2 size, string label, Color accent)
        {
            RectTransform root = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = position;
            root.sizeDelta = size;
            Image body = Image(root, "StructureBody", Color.white);
            body.sprite = global::DownloadedResources.Load<Sprite>(resource);
            body.preserveAspect = true;
            body.raycastTarget = false;
            Stretch(body.rectTransform);
            if (body.sprite == null)
                Debug.LogError("[DynastyLegacy] Craftsmen structure sprite is missing: " + resource);
            Image plate = PanelImage(root, "StationLabel", new Color(0.015f, 0.045f, 0.05f, 0.9f), accent);
            Anchors(plate.rectTransform, new Vector2(0.12f, -0.08f), new Vector2(0.88f, 0.04f));
            TMP_Text text = Text(plate.rectTransform, "Label", label, 18f, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, new Vector2(10f, 2f), new Vector2(-10f, -2f));
            text.color = accent;
            DLWOrbitalObstacle obstacle = root.gameObject.AddComponent<DLWOrbitalObstacle>();
            obstacle.Configure(Vector2.zero, size * 0.32f);
            return root;
        }

        private static void Corridor(RectTransform parent, Vector2 from, Vector2 to)
        {
            Vector2 delta = to - from;
            Image line = Image(parent, "TransportBridge", new Color(0.18f, 0.72f, 0.68f, 0.18f));
            RectTransform rect = line.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = (from + to) * 0.5f;
            rect.sizeDelta = new Vector2(delta.magnitude, 22f);
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            line.raycastTarget = false;
        }

        private static void AssemblyPad(RectTransform parent, Vector2 position, string label)
        {
            Image pad = PanelImage(parent, "FutureShipAssemblyPad", new Color(0.02f, 0.08f, 0.08f, 0.76f), Green);
            RectTransform rect = pad.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(1120f, 560f);
            pad.raycastTarget = false;
            TMP_Text text = Text(rect, "Label", label + "\nПОДГОТОВЛЕНО · СБОРКА ЗАБЛОКИРОВАНА", 18f, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, new Vector2(40f, 30f), new Vector2(-40f, -30f));
            text.color = new Color(Green.r, Green.g, Green.b, 0.78f);
        }

        private static void Beacon(RectTransform parent, Vector2 position)
        {
            Image beacon = Image(parent, "NavigationBeacon", Cyan);
            beacon.rectTransform.anchorMin = beacon.rectTransform.anchorMax = beacon.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            beacon.rectTransform.anchoredPosition = position;
            beacon.rectTransform.sizeDelta = new Vector2(26f, 110f);
            beacon.raycastTarget = false;
        }

        private void BuildPrompt()
        {
            Image panel = PanelImage(safeAreaRoot, "CentralShipyardInteraction", new Color(0.015f, 0.05f, 0.055f, 0.97f), Green);
            prompt = panel.gameObject;
            Anchors(panel.rectTransform, new Vector2(0.32f, 0.1f), new Vector2(0.68f, 0.215f));
            TMP_Text status = Text(panel.rectTransform, "Status", "ВЕРФЬ «АУРИОН»  ·  ГРАЖДАНСКИЙ ВЫПУСК ДЛЯ СЕКТОРА 16", 14f, FontStyles.Bold, TextAlignmentOptions.Center);
            Anchors(status.rectTransform, new Vector2(0.04f, 0.58f), new Vector2(0.96f, 0.9f));
            status.color = Green;
            Button open = Button(panel.rectTransform, "OpenWorkshop", "ОТКРЫТЬ МАСТЕРСКУЮ", new Color(0.06f, 0.28f, 0.22f, 1f), OpenWindow, 17f);
            Anchors(open.image.rectTransform, new Vector2(0.18f, 0.1f), new Vector2(0.82f, 0.55f));
            DLWObjectActionRuntime.Bind(prompt, open, safeAreaRoot, centralShipyard, "ВЕРФЬ «АУРИОН»",
                "Мастерская и выпуск рабочих кораблей. Откройте верфь для доступных производственных действий.");
            prompt.SetActive(false);
        }

        private void BuildWindow()
        {
            Image window = PanelImage(safeAreaRoot, "CraftsmenProductionWindow", Ink, Green);
            overlay = window.gameObject;
            DLWGameplayModalGuard.Attach(overlay);
            // A modest safe-area inset keeps the landscape console legible on notched mobile screens.
            Anchors(window.rectTransform, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f));
            TMP_Text title = Text(window.rectTransform, "WindowTitle", "ИМПЕРСКАЯ ПРОМЫСЛОВАЯ ВЕРФЬ «АУРИОН»", 27f, FontStyles.Bold, TextAlignmentOptions.Left);
            Anchors(title.rectTransform, new Vector2(0.035f, 0.9f), new Vector2(0.77f, 0.975f));
            title.color = Ivory;
            Button close = Button(window.rectTransform, "Close", "ЗАКРЫТЬ  ×", new Color(0.18f, 0.08f, 0.06f, 1f), CloseWindow, 17f);
            Anchors(close.image.rectTransform, new Vector2(0.8f, 0.91f), new Vector2(0.965f, 0.97f));
            DLWCharacterSwitcherRuntime.CharacterActionIcon(close,"close",new Vector2(.905f,.9f),new Vector2(.965f,.975f),Copper);

            string[] names = { "МАСТЕРСКАЯ", "АКТИВНЫЕ ЗАКАЗЫ", "МАТЕРИАЛЫ", "РЕМОНТ", "АУРИОН" };
            tabs = new Button[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                tabs[i] = Button(window.rectTransform, "Tab" + i, names[i], new Color(0.025f, 0.12f, 0.12f, 1f), () => SelectTab(index), 13f);
                float min = 0.035f + i * 0.19f;
                Anchors(tabs[i].image.rectTransform, new Vector2(min, 0.82f), new Vector2(min + 0.18f, 0.885f));
            }

            Image content = PanelImage(window.rectTransform, "Content", Panel, Cyan);
            Anchors(content.rectTransform, new Vector2(0.035f, 0.17f), new Vector2(0.965f, 0.8f));
            contentTitle = Text(content.rectTransform, "ContentTitle", string.Empty, 24f, FontStyles.Bold, TextAlignmentOptions.Left);
            Anchors(contentTitle.rectTransform, new Vector2(0.035f, 0.82f), new Vector2(0.62f, 0.95f));
            contentTitle.color = Green;
            primaryText = Text(content.rectTransform, "Primary", string.Empty, 18f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            Anchors(primaryText.rectTransform, new Vector2(0.035f, 0.28f), new Vector2(0.58f, 0.8f));
            primaryText.color = Ivory;
            secondaryText = Text(content.rectTransform, "Secondary", string.Empty, 16f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            Anchors(secondaryText.rectTransform, new Vector2(0.62f, 0.28f), new Vector2(0.965f, 0.8f));
            secondaryText.color = new Color(0.72f, 0.9f, 0.88f, 1f);
            actionButton = Button(content.rectTransform, "PrimaryAction", string.Empty, new Color(0.05f, 0.32f, 0.23f, 1f), InvokeAction, 17f);
            Anchors(actionButton.image.rectTransform, new Vector2(0.62f, 0.08f), new Vector2(0.965f, 0.23f));
            actionLabel = actionButton.GetComponentInChildren<TMP_Text>();
            shipTypeButton = Button(content.rectTransform, "ShipTypeSelector", string.Empty,
                new Color(0.055f, 0.17f, 0.19f, 1f), ToggleShipType, 16f);
            Anchors(shipTypeButton.image.rectTransform, new Vector2(0.035f, 0.08f), new Vector2(0.58f, 0.23f));
            shipTypeLabel = shipTypeButton.GetComponentInChildren<TMP_Text>();
            shipTypeButton.gameObject.SetActive(false);
            notice = Text(window.rectTransform, "Notice", string.Empty, 14f, FontStyles.Bold, TextAlignmentOptions.Left);
            Anchors(notice.rectTransform, new Vector2(0.04f, 0.055f), new Vector2(0.96f, 0.145f));
            notice.color = Copper;
            overlay.SetActive(false);
        }

        private void UpdateProximity()
        {
            if (capsule == null || centralShipyard == null || prompt == null || overlay.activeSelf)
            {
                if (prompt != null) prompt.SetActive(false);
                return;
            }
            RectTransform player = capsule.transform as RectTransform;
            prompt.SetActive(player != null && Vector2.Distance(player.anchoredPosition, centralShipyard.anchoredPosition) <= InteractionDistance);
        }

        private void OpenWindow()
        {
            RectTransform player = capsule != null ? capsule.transform as RectTransform : null;
            if (player == null || Vector2.Distance(player.anchoredPosition, centralShipyard.anchoredPosition) > InteractionDistance)
                return;
            production.RefreshMaterials();
            previousCapsuleEnabled = capsule.enabled;
            previousZoomEnabled = zoom != null && zoom.enabled;
            previousTransitEnabled = transit != null && transit.enabled;
            controlsCaptured = true;
            capsule.HoldPosition();
            capsule.enabled = false;
            if (zoom != null) zoom.enabled = false;
            if (transit != null) transit.enabled = false;
            overlay.transform.SetAsLastSibling();
            overlay.SetActive(true);
            prompt.SetActive(false);
            notice.text = "Капсула удерживается у «Ауриона». Производство продолжится после закрытия окна и смены сцены.";
            SelectTab(0);
        }

        private void CloseWindow()
        {
            if (overlay != null) overlay.SetActive(false);
            RestoreControls();
        }

        private void RestoreControls()
        {
            if (!controlsCaptured)
                return;
            if (capsule != null)
            {
                capsule.HoldPosition();
                capsule.enabled = previousCapsuleEnabled;
            }
            if (zoom != null) zoom.enabled = previousZoomEnabled;
            if (transit != null) transit.enabled = previousTransitEnabled;
            controlsCaptured = false;
        }

        private void SelectTab(int index)
        {
            selectedTab = Mathf.Clamp(index, 0, tabs.Length - 1);
            for (int i = 0; i < tabs.Length; i++)
                tabs[i].image.color = i == selectedTab ? new Color(0.08f, 0.32f, 0.25f, 1f) : new Color(0.025f, 0.12f, 0.12f, 1f);
            notice.text = string.Empty;
            RefreshWindow();
        }

        private void RefreshWindow()
        {
            if (production == null || contentTitle == null)
                return;
            DLWProductionOrder order = production.GetActiveOrder();
            DLWProductionRecipe recipe = production.RepairKitRecipe;
            int metal = production.Materials.GetResourceTotal(DLWSalvageInventoryState.MetalScrapResourceId);
            int kits = production.RepairKitCount;
            actionButton.interactable = false;
            shipTypeButton.gameObject.SetActive(selectedTab == 4);

            if (selectedTab == 0)
            {
                contentTitle.text = recipe.displayName;
                primaryText.text = recipe.description + "\n\nРЕЗУЛЬТАТ:  1 шт.\nВРЕМЯ ИЗГОТОВЛЕНИЯ:  " + recipe.durationSeconds + " сек.";
                secondaryText.text = "НЕОБХОДИМЫЕ МАТЕРИАЛЫ\n\nМЕТАЛЛОЛОМ  " + DLWCraftsmenProductionCatalog.RepairKitMetalCost + "\n\nВ ИНВЕНТАРЕ:  " + metal;
                actionLabel.text = order == null ? "СОЗДАТЬ · 1 ШТ." : "ЗАКАЗ УЖЕ АКТИВЕН";
                actionButton.interactable = order == null && production.CanStartRepairKit(out _);
            }
            else if (selectedTab == 1)
            {
                contentTitle.text = "Активные заказы";
                if (order == null)
                {
                    primaryText.text = "Производственная очередь свободна.";
                    secondaryText.text = "В первом вертикальном срезе доступен один активный заказ.";
                    actionLabel.text = "НЕТ ГОТОВЫХ ЗАКАЗОВ";
                }
                else
                {
                    bool ready = order.State == DLWProductionOrderState.ReadyForPickup;
                    bool transitOrder = order.State == DLWProductionOrderState.InTransit;
                    DLWProductionRecipe activeRecipe = DLWCraftsmenProductionCatalog.Get(order.recipeId);
                    string stateText = ready ? "ГОТОВ К ПОЛУЧЕНИЮ" : transitOrder
                        ? DeploymentState(order.deploymentStage)
                        : "В ПРОИЗВОДСТВЕ";
                    primaryText.text = (activeRecipe != null ? activeRecipe.outputDisplayName.ToUpperInvariant() : "ЗАКАЗ") +
                        "  ×" + order.quantity + "\n\nСОСТОЯНИЕ:  " + stateText +
                        "\nОСТАЛОСЬ НА ЭТАПЕ:  " + Duration(production.GetRemainingSeconds(order));
                    secondaryText.text = transitOrder
                        ? "МАРШРУТ НОВОГО БОРТА\n\n«Аурион» · сектор 11\n" + DynastyOrbitCatalog.RightGuardDisplayName + "\n«Ковчег Сплава» · сектор 16\n\nБОРТОВОЙ № " + order.deployedShipId
                        : "МЕСТО ПОЛУЧЕНИЯ\n\nВерфь «Аурион»\nВременное хранилище готовых изделий";
                    actionLabel.text = ready ? "ПОЛУЧИТЬ ИЗДЕЛИЕ" : transitOrder ? "СУДНО В ПЕРЕГОНЕ" : "ПРОИЗВОДСТВО ИДЁТ";
                    actionButton.interactable = ready && !DLWCraftsmenProductionCatalog.IsShipRecipe(order.recipeId);
                }
            }
            else if (selectedTab == 2)
            {
                contentTitle.text = "Материалы и изделия";
                primaryText.text = "ГРУЗОВОЙ ИНВЕНТАРЬ КАПСУЛЫ\n\nМеталлолом:  " + production.Materials.GetResourceTotal(DLWSalvageInventoryState.MetalScrapResourceId) +
                    "\nКамень:  " + production.Materials.GetResourceTotal(DLWSalvageInventoryState.StoneResourceId) +
                    "\nВодяной лёд:  " + production.Materials.GetResourceTotal(DLWSalvageInventoryState.WaterIceResourceId);
                secondaryText.text = "ГОТОВЫЕ ИЗДЕЛИЯ\n\nРемонтный комплект:  " + production.RepairKitCount;
                actionLabel.text = "ИНВЕНТАРЬ ОБНОВЛЁН";
            }
            else if (selectedTab == 3)
                ShowRepair(kits);
            else
            {
                DLWProductionRecipe shipRecipe = selectedCargoShip ? production.CargoShipRecipe : production.MiningShipRecipe;
                int stone = imperialStorage != null ? imperialStorage.ImperialReserve.GetAvailableAmount(DLWSalvageInventoryState.ConstructionStoneResourceId) : 0;
                int metalReserve = imperialStorage != null ? imperialStorage.ImperialReserve.GetAvailableAmount(DLWSalvageInventoryState.MetalConcentrateResourceId) : 0;
                int mineral = imperialStorage != null ? imperialStorage.ImperialReserve.GetAvailableAmount(DLWSalvageInventoryState.MineralConcentrateResourceId) : 0;
                int stoneCost = shipRecipe.ingredients.Find(value => value.resourceId == DLWSalvageInventoryState.ConstructionStoneResourceId)?.amount ?? 0;
                int metalCost = shipRecipe.ingredients.Find(value => value.resourceId == DLWSalvageInventoryState.MetalConcentrateResourceId)?.amount ?? 0;
                int mineralCost = shipRecipe.ingredients.Find(value => value.resourceId == DLWSalvageInventoryState.MineralConcentrateResourceId)?.amount ?? 0;
                contentTitle.text = "Промысловая верфь «Аурион»";
                primaryText.text = shipRecipe.outputDisplayName.ToUpperInvariant() + "\n\n" + shipRecipe.description +
                    "\n\nВЫПУСК: " + shipRecipe.durationSeconds + " сек.\nПЕРЕГОН: 11 → " + DynastyOrbitCatalog.RightGuardDisplayName + " → 16";
                secondaryText.text = "МАТЕРИАЛЫ ИЗ ХРАНИЛИЩА №3\n\nСтроительный камень: " + stone + "/" + stoneCost +
                    "\nМеталлический концентрат: " + metalReserve + "/" + metalCost +
                    "\nМинеральный концентрат: " + mineral + "/" + mineralCost;
                shipTypeLabel.text = selectedCargoShip
                    ? "ТИП: ГРУЗОВОЕ СУДНО  ↔"
                    : "ТИП: ДОБЫВАЮЩИЙ КОРАБЛЬ  ↔";
                actionLabel.text = order == null ? "ЗАКАЗАТЬ В «АУРИОНЕ»" : "ВЕРФЬ ЗАНЯТА";
                actionButton.interactable = order == null && production.CanStartShip(shipRecipe, out _);
            }
        }

        private void ShowRepair(int kits)
        {
            IDLWCapsuleRepairTarget target = RepairTarget();
            contentTitle.text = "Ремонтный док";
            if (target == null)
            {
                primaryText.text = "СИСТЕМА КОРПУСА КАПСУЛЫ НЕ ПОДКЛЮЧЕНА\n\nТекущее здоровье: —\nМаксимальное здоровье: —\nПовреждения: —";
                secondaryText.text = "Ремонтных комплектов: " + kits + "\n\nДок подготовлен через общий контракт и не создаёт копию здоровья.";
                actionLabel.text = "РЕМОНТ НЕДОСТУПЕН";
                return;
            }
            float damage = Mathf.Max(0f, target.MaximumHull - target.CurrentHull);
            primaryText.text = "Текущее здоровье: " + Mathf.CeilToInt(target.CurrentHull) + "\nМаксимальное здоровье: " + Mathf.CeilToInt(target.MaximumHull) + "\nПовреждения: " + Mathf.CeilToInt(damage);
            secondaryText.text = "Необходимо: 1 ремонтный комплект\nДоступно: " + kits;
            actionLabel.text = "ВЫПОЛНИТЬ РЕМОНТ";
            actionButton.interactable = damage > 0f && kits > 0;
        }

        private IDLWCapsuleRepairTarget RepairTarget()
        {
            if (capsule == null) return null;
            MonoBehaviour[] components = capsule.GetComponents<MonoBehaviour>();
            for (int i = 0; i < components.Length; i++)
                if (components[i] is IDLWCapsuleRepairTarget target) return target;
            return null;
        }

        private void InvokeAction()
        {
            string result;
            if (selectedTab == 0)
            {
                production.TryStartRepairKit(out result);
                notice.text = result;
            }
            else if (selectedTab == 1)
            {
                if (production.TryCollectActiveOrder(out result)) activity?.PlayCompletionBurst();
                notice.text = result;
            }
            else if (selectedTab == 3)
            {
                IDLWCapsuleRepairTarget target = RepairTarget();
                notice.text = target != null && target.TryRepair(1, out result) ? result : "Ремонтная система капсулы не подключена.";
            }
            else if (selectedTab == 4)
            {
                DLWProductionRecipe recipe = selectedCargoShip ? production.CargoShipRecipe : production.MiningShipRecipe;
                production.TryStartShip(recipe, out result);
                notice.text = result;
            }
            RefreshWindow();
        }

        private void ToggleShipType()
        {
            selectedCargoShip = !selectedCargoShip;
            notice.text = selectedCargoShip
                ? "Выбрано грузовое судно «Магистраль»."
                : "Выбран добывающий корабль «Старатель».";
            RefreshWindow();
        }

        private void OnStorageChanged()
        {
            if (overlay != null && overlay.activeSelf)
                RefreshWindow();
        }

        private void OnProductionChanged()
        {
            DLWProductionOrder order = production.GetActiveOrder();
            DLWProductionOrderState state = order != null ? order.State : DLWProductionOrderState.Completed;
            if (state == DLWProductionOrderState.ReadyForPickup && lastObservedOrderState != state)
                for (int i = 0; i < productionActivities.Count; i++)
                    productionActivities[i].PlayCompletionBurst();
            lastObservedOrderState = state;
            if (overlay != null && overlay.activeSelf) RefreshWindow();
        }

        private static string Duration(int seconds) => string.Format("{0:00}:{1:00}", seconds / 60, seconds % 60);

        private static string DeploymentState(int stage)
        {
            if (stage == 0) return "СПУСК С «АУРИОНА» · СЕКТОР 11";
            if (stage == 1) return "ПЕРЕГОН ЧЕРЕЗ " + DynastyOrbitCatalog.RightGuardDisplayName;
            return "ПРИБЫТИЕ К «КОВЧЕГУ СПЛАВА» · СЕКТОР 16";
        }

        private void ApplySafeArea(bool force)
        {
            if (safeAreaRoot == null || Screen.width <= 0 || Screen.height <= 0) return;
            Rect safe = Screen.safeArea;
            Vector2Int size = new Vector2Int(Screen.width, Screen.height);
            if (!force && safe == lastSafeArea && size == lastScreenSize) return;
            lastSafeArea = safe;
            lastScreenSize = size;
            DLWLandscapeSafeArea.Apply(safeAreaRoot, safe);
        }

        private static Image PanelImage(Transform parent, string name, Color color, Color outlineColor)
        {
            Image panel = Image(parent, name, color);
            Outline outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = outlineColor;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            DLWPhoneHudStyle.LegacyPanel(panel); return panel;
        }

        private static Image Image(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            UnityEngine.UI.Image image = go.GetComponent<UnityEngine.UI.Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text Text(Transform parent, string name, string value, float size, FontStyles style, TextAlignmentOptions alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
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

        private static Button Button(Transform parent, string name, string label, Color background, UnityEngine.Events.UnityAction action, float fontSize)
        {
            Image image = PanelImage(parent, name, background, new Color(Ivory.r, Ivory.g, Ivory.b, 0.8f));
            UnityEngine.UI.Button button = image.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            TMP_Text text = Text(image.rectTransform, "Label", label, fontSize, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, new Vector2(10f, 5f), new Vector2(-10f, -5f));
            text.color = Ivory;
            DLWPhoneHudStyle.LegacyButton(button); return button;
        }

        private static void Anchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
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

    [DisallowMultipleComponent]
    internal sealed class DLWCraftsmenIndustrialShipyard : MonoBehaviour
    {
        internal const string ShipyardId = "dlw.shipyard.aurion";
        internal const string DisplayName = "Имперская промысловая верфь «Аурион»";

        private static readonly Vector2[] LaunchOffsets =
        {
            new Vector2(-240f, -1050f),
            new Vector2(-80f, -1050f),
            new Vector2(80f, -1050f),
            new Vector2(240f, -1050f)
        };

        private RectTransform shipyardRoot;

        internal void Configure()
        {
            shipyardRoot = transform as RectTransform;
            gameObject.name = "ImperialIndustrialShipyard_Aurion";
        }

        internal Vector2 GetLaunchPoint(int index)
        {
            if (shipyardRoot == null)
                shipyardRoot = transform as RectTransform;
            Vector2 center = shipyardRoot != null ? shipyardRoot.anchoredPosition : Vector2.zero;
            return center + LaunchOffsets[Mathf.Abs(index) % LaunchOffsets.Length];
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWCraftsmenStationActivity : MonoBehaviour
    {
        private Image lightImage;
        private RectTransform manipulator;
        private Color activeColor;
        private Color burstColor;
        private float phase;
        private float burstUntil;
        private bool working;

        internal void Configure(Color activityColor, Color completionColor, float animationPhase)
        {
            activeColor = activityColor;
            burstColor = completionColor;
            phase = animationPhase;
            RectTransform root = transform as RectTransform;
            if (root == null) return;
            lightImage = new GameObject("LocalWeldingLight", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            lightImage.transform.SetParent(root, false);
            lightImage.rectTransform.anchorMin = lightImage.rectTransform.anchorMax = lightImage.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            lightImage.rectTransform.anchoredPosition = new Vector2(root.sizeDelta.x * 0.17f, -root.sizeDelta.y * 0.08f);
            lightImage.rectTransform.sizeDelta = new Vector2(22f, 22f);
            lightImage.raycastTarget = false;
            manipulator = new GameObject("MechanicalManipulator", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            manipulator.SetParent(root, false);
            manipulator.anchorMin = manipulator.anchorMax = manipulator.pivot = new Vector2(0.5f, 0.15f);
            manipulator.anchoredPosition = new Vector2(-root.sizeDelta.x * 0.2f, 0f);
            manipulator.sizeDelta = new Vector2(12f, Mathf.Min(120f, root.sizeDelta.y * 0.2f));
            manipulator.GetComponent<Image>().color = new Color(0.72f, 0.48f, 0.24f, 0.9f);
            manipulator.GetComponent<Image>().raycastTarget = false;
        }

        internal void SetWorking(bool value) => working = value;
        internal void PlayCompletionBurst() => burstUntil = Time.unscaledTime + 0.45f;

        private void Update()
        {
            if (lightImage == null || manipulator == null) return;
            float now = Time.unscaledTime;
            bool burst = now < burstUntil;
            float pulse = working ? (Mathf.Sin(now * 8f + phase) + 1f) * 0.5f : 0f;
            Color color = burst ? burstColor : activeColor;
            color.a = burst ? 0.95f : working ? 0.22f + pulse * 0.55f : 0.04f;
            lightImage.color = color;
            float target = working ? Mathf.Sin(now * 1.8f + phase) * 22f : 0f;
            float angle = Mathf.MoveTowardsAngle(manipulator.localEulerAngles.z, target, 70f * Time.unscaledDeltaTime);
            manipulator.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWOxygenComplexStatus : MonoBehaviour
    {
        private TMP_Text label;
        private float nextRefreshAt;

        internal void Configure()
        {
            TMP_Text[] labels = GetComponentsInChildren<TMP_Text>(true);
            label = labels.Length > 0 ? labels[0] : null;
            Refresh();
        }

        private void Update()
        {
            if (Time.unscaledTime < nextRefreshAt)
                return;
            nextRefreshAt = Time.unscaledTime + 0.5f;
            Refresh();
        }

        private void Refresh()
        {
            if (label == null)
                return;
            int oxygen = DLWOnlineOxygenProductionRuntime.HasServerState
                ? DLWOnlineOxygenProductionRuntime.CompressedOxygen
                : 0;
            int water = DLWOnlineOxygenProductionRuntime.HasServerState
                ? DLWOnlineOxygenProductionRuntime.PurifiedWater
                : 0;
            label.text = "ИМПЕРСКИЙ АТМОСФЕРНЫЙ КОМПЛЕКС\n" +
                "ВОДА · " + water.ToString("N0") + " / 10 000  ·  КИСЛОРОД · " +
                oxygen.ToString("N0") + " / " +
                DLWIceProductionService.OutputCapacityPerResource.ToString("N0");
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWRationFactoryRuntime : MonoBehaviour
    {
        private const string Title = "ИМПЕРСКИЙ КОМПЛЕКС ПИЩЕВЫХ ПАЙКОВ";
        private const float EntryRange = 1050f;
        private TMP_Text label;
        private TMP_Text productionStatus;
        private TMP_Text foodStock, waterStock, rationStock;
        private float nextRefreshAt;
        private RectTransform station, world, safeArea, interior;
        private DLWStationEntryRuntime entry;
        private DLWPlayerCapsuleController capsule;
        private bool minimized;

        internal void Configure(RectTransform uiRoot, RectTransform worldRoot, RectTransform target)
        {
            safeArea = uiRoot;
            world = worldRoot;
            station = target;
            TMP_Text[] labels = GetComponentsInChildren<TMP_Text>(true);
            label = labels.Length > 0 ? labels[0] : null;
            entry = DLWStationEntryRuntime.Get(station);
            entry.OmnidirectionalEntrance = true;
            DLWNavigationTarget.Attach(station, Title, EntryRange - 150f);
            DLWObjectActionRuntime.CreateWorldAction(safeArea, () => station, Title, Enter,
                CanEnter, "Производство пищевых пайков Солариса.");
            DLWObjectActionRuntime.CreateRestoreAction(safeArea, () => station, Title,
                ShowInterior, () => entry.Docked && minimized);
            Refresh();
        }

        private void Start() => capsule = world.GetComponentInChildren<DLWPlayerCapsuleController>(true);

        private bool CanEnter() =>
            capsule != null && capsule.isActiveAndEnabled && !capsule.IsMovementLocked && !entry.Busy &&
            DLWOnlineWorldRuntime.CanUseServerWorld &&
            ((Vector2)station.InverseTransformPoint(capsule.transform.position)).sqrMagnitude <= EntryRange * EntryRange;

        private void Enter()
        {
            if (CanEnter()) entry.Begin(capsule, station, world, null, ShowInterior, HideInterior);
        }

        private void ShowInterior()
        {
            if (!entry.Docked) return;
            if (interior == null) BuildInterior();
            minimized = false;
            interior.SetAsLastSibling();
            interior.gameObject.SetActive(true);
            Refresh();
        }

        private void HideInterior()
        {
            minimized = false;
            if (interior != null) interior.gameObject.SetActive(false);
        }

        private void BuildInterior()
        {
            interior = DLWObjectWindowUi.Frame(safeArea, "RationFactoryInterior", Title,
                () => { if (entry.Exit()) HideInterior(); },
                () => { minimized = true; interior.gameObject.SetActive(false); });

            var foreman = CreateInteriorPanel("Foreman", new Vector2(.035f, .18f), new Vector2(.315f, .765f));
            RectTransform portraitArea = CreateSection(foreman, "ForemanPortrait", new Vector2(.12f, .32f), new Vector2(.88f, .94f));
            RectTransform portrait = CreateSection(portraitArea, "Avatar", Vector2.zero, Vector2.one);
            var aspect = portrait.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 1f;
            var picture = CreateSection(portrait, "PictureWindow", Vector2.zero, Vector2.one);
            picture.gameObject.AddComponent<RectMask2D>();
            AddPortraitLayer(picture, "Background", ProfileAvatarBuilderCatalog.GetBackgroundSprite("fleet"));
            AddPortraitLayer(picture, "Portrait", ProfileAvatarBuilderCatalog.GetPortraitSprite("female_20"));
            DLWDialoguePortraitFrame.Decorate(portrait);
            var name = DLWObjectWindowUi.Label(foreman, "ForemanName", "ЛИНА КОРВ", 30,
                new Vector2(.04f, .19f), new Vector2(.96f, .30f));
            name.alignment = TextAlignmentOptions.Center;
            name.fontStyle = FontStyles.Bold;
            name.color = new Color(1f, .73f, .27f);
            DLWObjectWindowUi.Label(foreman, "ForemanRole", "Мастер пищевой линии", 24,
                new Vector2(.04f, .04f), new Vector2(.96f, .18f)).alignment = TextAlignmentOptions.Center;

            var body = CreateInteriorPanel("Production", new Vector2(.335f, .18f), new Vector2(.965f, .765f));
            DLWObjectWindowUi.Label(body, "ProductionTitle", "ПИЩЕВАЯ ЛИНИЯ", 28,
                new Vector2(.05f, .79f), new Vector2(.95f, .94f));
            productionStatus = DLWObjectWindowUi.Label(body, "ProductionStatus", "", 23,
                new Vector2(.05f, .64f), new Vector2(.95f, .79f));
            foodStock = AddStockRow(body, "Food", "Продовольствие", .46f);
            waterStock = AddStockRow(body, "Water", "Очищенная вода", .28f);
            rationStock = AddStockRow(body, "Rations", "Готовые пайки", .10f);
        }

        private RectTransform CreateInteriorPanel(string name, Vector2 min, Vector2 max)
        {
            var section = CreateSection(interior, name, min, max);
            var panel = section.gameObject.AddComponent<Image>();
            panel.color = new Color(.018f, .055f, .075f, .95f);
            panel.raycastTarget = false;
            DLWPhoneHudStyle.ApplyGlass(panel, preserveTint: true);
            return section;
        }

        private static TMP_Text AddStockRow(RectTransform parent, string id, string caption, float bottom)
        {
            var row = CreateSection(parent, id, new Vector2(.05f, bottom), new Vector2(.95f, bottom + .14f));
            var background = row.gameObject.AddComponent<Image>();
            background.color = new Color(.10f, .22f, .29f, .42f);
            background.raycastTarget = false;
            DLWObjectWindowUi.Label(row, "Caption", caption, 23, new Vector2(.035f, 0), new Vector2(.76f, 1));
            var value = DLWObjectWindowUi.Label(row, "Value", "—", 26, new Vector2(.76f, 0), new Vector2(.965f, 1));
            value.alignment = TextAlignmentOptions.MidlineRight;
            return value;
        }

        private static RectTransform CreateSection(RectTransform parent, string name, Vector2 min, Vector2 max)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static void AddPortraitLayer(RectTransform parent, string name, Sprite sprite)
        {
            var layer = CreateSection(parent, name, Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
            layer.sprite = sprite;
            layer.preserveAspect = true;
            layer.raycastTarget = false;
            layer.enabled = sprite != null;
        }

        private void Update()
        {
            if (Time.unscaledTime < nextRefreshAt) return;
            nextRefreshAt = Time.unscaledTime + 0.25f;
            Refresh();
        }

        private void Refresh()
        {
            if (!DLWOnlineRationProductionRuntime.HasServerState)
            {
                if (label != null) label.text = Title;
                if (productionStatus != null)
                {
                    productionStatus.text = "Ожидаем данные производства";
                    foodStock.text = waterStock.text = rationStock.text = "—";
                }
                return;
            }
            string activity = string.IsNullOrEmpty(DLWOnlineRationProductionRuntime.ProcessingResourceId)
                ? "ОЖИДАНИЕ СЫРЬЯ"
                : "ФОРМИРОВАНИЕ ПОРЦИИ  " +
                  Mathf.RoundToInt(DLWOnlineRationProductionRuntime.Progress01 * 100f) + "%";
            if (label != null) label.text = Title + "\n" +
                "ЕДА " + DLWOnlineRationProductionRuntime.Food.ToString("N0") +
                "  ·  ВОДА " + DLWOnlineRationProductionRuntime.PurifiedWater.ToString("N0") +
                "  →  ПАЙКИ " + DLWOnlineRationProductionRuntime.ExpeditionRations.ToString("N0") +
                "  ·  " + activity;
            if (productionStatus == null) return;
            productionStatus.text = activity;
            foodStock.text = DLWOnlineRationProductionRuntime.Food.ToString("N0");
            waterStock.text = DLWOnlineRationProductionRuntime.PurifiedWater.ToString("N0");
            rationStock.text = DLWOnlineRationProductionRuntime.ExpeditionRations.ToString("N0");
        }
    }
}
