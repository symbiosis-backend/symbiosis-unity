using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal readonly struct DLWGateConfiguration
    {
        internal readonly string EntryId;
        internal readonly string RuntimePrefix;
        internal readonly string Title;
        internal readonly string CorridorLabel;
        internal readonly bool IsNorth;
        internal readonly float TrafficIntensity;
        internal readonly float InnerEdgeSign;

        private DLWGateConfiguration(string entryId, string runtimePrefix, string title,
            string corridorLabel, bool isNorth, float trafficIntensity, float innerEdgeSign)
        {
            EntryId = entryId;
            RuntimePrefix = runtimePrefix;
            Title = title;
            CorridorLabel = corridorLabel;
            IsNorth = isNorth;
            TrafficIntensity = trafficIntensity;
            InnerEdgeSign = innerEdgeSign;
        }

        internal static DLWGateConfiguration Resolve(string entryId)
        {
            return entryId == DynastyOrbitCatalog.NorthGateEntryId
                ? new DLWGateConfiguration(DynastyOrbitCatalog.NorthGateEntryId, "DLW15N",
                    DynastyOrbitCatalog.NorthGateDisplayName,
                    "СЕВЕРНЫЙ КРИОГЕННЫЙ КОРИДОР  ·  УМЕРЕННЫЙ ПОТОК", true, 0.58f, -1f)
                : new DLWGateConfiguration(DynastyOrbitCatalog.MainGateEntryId, "DLW15",
                    DynastyOrbitCatalog.MainGateDisplayName,
                    "ГЛАВНЫЙ ИМПЕРСКИЙ КОРИДОР  ·  УСИЛЕННЫЙ ДОСМОТР", false, 1f, 1f);
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWGateBootstrap : MonoBehaviour
    {
        private const string SceneName = "DLW_Gate";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureForScene(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureForScene(scene);
        }

        private static void EnsureForScene(Scene scene)
        {
            if (scene.name != SceneName || FindAnyObjectByType<DLWGateBootstrap>(FindObjectsInactive.Include) != null)
                return;

            GameObject root = new GameObject("DLW_GateRuntime");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<DLWGateBootstrap>().Initialize();
        }

        private void Initialize()
        {
            SceneOrientationPolicy.ApplyLandscapeOnly();
            if (EventSystem.current == null && FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            gameObject.AddComponent<DLWGateController>();
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWGateController : MonoBehaviour
    {
        private const string DefenseOutpostResourcePath = "DynastyLegacy/dlw_gate_defense_outpost_v1";
        private const string RegistrationStationResourcePath = "DynastyLegacy/dlw_main_gate_registration_station_v1";
        private static readonly Color Cyan = new Color(0.2f, 0.88f, 1f, 1f);
        private static readonly Color Gold = new Color(1f, 0.68f, 0.2f, 1f);

        private RectTransform safeAreaRoot;
        private RectTransform worldObjectsRoot;
        private GameObject defenseNotice;
        private bool isNorthGate;
        private DLWGateConfiguration configuration;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;

        private void Awake()
        {
            string selectedEntry = DLWTransitArrivalMemory.ResolveDestinationEntry(DynastyDistrictCatalog.GateScene,
                PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey, DynastyOrbitCatalog.MainGateEntryId));
            configuration = DLWGateConfiguration.Resolve(selectedEntry);
            isNorthGate = configuration.IsNorth;
            BuildLocation();
            ApplySafeArea(true);
        }

        private void Update()
        {
            if (lastSafeArea != Screen.safeArea || lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height)
                ApplySafeArea(false);
        }

        private void BuildLocation()
        {
            GameObject canvasObject = new GameObject("DLWGateCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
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
            Image backdrop = CreateImage(canvasRect, "GateCheckpointBackdrop", Color.white);
            DLWOrbitalSceneLayout.ApplySharedBackground(backdrop);
            Stretch(backdrop.rectTransform);
            backdrop.raycastTarget = false;

            worldObjectsRoot = new GameObject("WorldObjects", typeof(RectTransform)).GetComponent<RectTransform>();
            worldObjectsRoot.SetParent(canvasRect, false);
            Stretch(worldObjectsRoot);
            DLWOrbitalSceneLayout.CreateWorldBackground(worldObjectsRoot);

            safeAreaRoot = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            safeAreaRoot.SetParent(canvasRect, false);
            Stretch(safeAreaRoot);
            BuildHeader();
            BuildPatrolOutpost();
            BuildArgusDefenseGarrison();
            BuildCitizenRegistrationStation();
            DLWOrbitalSceneLayout.InstallNavigation(worldObjectsRoot, safeAreaRoot);
            DLWImperialTeleportNetwork.Create(worldObjectsRoot, safeAreaRoot, configuration.EntryId,
                new Vector2(0f, 2650f * configuration.InnerEdgeSign), 940f);
            BuildContextCaption();
        }

        private void BuildPatrolOutpost()
        {
            string sector = isNorthGate ? DynastyOrbitCatalog.NorthGateDisplayName : DynastyOrbitCatalog.MainGateDisplayName;
            DLWImperialPatrolOutpostRuntime.Create(worldObjectsRoot, "ImperialPatrolOutpost",
                "ИМПЕРСКИЙ ПАТРУЛЬНЫЙ АВАНПОСТ  ·  " + sector,
                configuration.RuntimePrefix + ".PatrolOutpost",
                new Vector2(0f, 780f * configuration.InnerEdgeSign), new Vector2(1040f, 1010f),
                Vector2.down * configuration.InnerEdgeSign, isNorthGate ? 1.15f : 0.55f);
        }

        private void BuildArgusDefenseGarrison()
        {
            string sector = isNorthGate
                ? DynastyOrbitCatalog.NorthGateDisplayName
                : DynastyOrbitCatalog.MainGateDisplayName;
            DLWArgusDefenseGarrisonRuntime.Create(worldObjectsRoot,
                "ИМПЕРСКИЙ ГАРНИЗОН ARGUS  ·  " + sector,
                configuration.RuntimePrefix,
                new Vector2(1650f, -620f * configuration.InnerEdgeSign),
                new Vector2(940f, 940f),
                Vector2.down * configuration.InnerEdgeSign,
                isNorthGate ? 0.18f : 0.03f);
        }

        private void BuildHeader()
        {
            TMP_Text title = CreateText(safeAreaRoot, "Title", configuration.Title, 21f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(title.rectTransform, new Vector2(0.31f, 0.94f), new Vector2(0.69f, 0.985f));
            title.color = new Color(0.9f, 0.93f, 0.96f, 1f);
        }

        private void BuildDefenseOutposts()
        {
            Sprite outpostSprite = global::DownloadedResources.Load<Sprite>(DefenseOutpostResourcePath);
            if (outpostSprite == null)
            {
                Debug.LogError("[DynastyLegacy] Gate defense outpost sprite is missing: " + DefenseOutpostResourcePath);
                return;
            }

            string prefix = configuration.RuntimePrefix;
            CreateDefenseOutpost("LeftTechnomagicOutpost", isNorthGate ? "СЕВЕРНЫЙ ЛЕВЫЙ АВАНПОСТ" : "ЛЕВЫЙ АВАНПОСТ", prefix + ".Defense.Left",
                new Vector2(-1080f, 2440f * configuration.InnerEdgeSign),
                new Vector2(0.18f, -configuration.InnerEdgeSign), outpostSprite, 0.35f);
            CreateDefenseOutpost("RightTechnomagicOutpost", isNorthGate ? "СЕВЕРНЫЙ ПРАВЫЙ АВАНПОСТ" : "ПРАВЫЙ АВАНПОСТ", prefix + ".Defense.Right",
                new Vector2(1080f, 2440f * configuration.InnerEdgeSign),
                new Vector2(-0.18f, -configuration.InnerEdgeSign), outpostSprite, 2.4f);
        }

        private void CreateDefenseOutpost(
            string objectName,
            string labelValue,
            string spawnId,
            Vector2 position,
            Vector2 launchDirection,
            Sprite sprite,
            float phase)
        {
            float launchSign = launchDirection.y >= 0f ? 1f : -1f;
            RectTransform root = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(worldObjectsRoot, false);
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = position;
            root.sizeDelta = new Vector2(600f, 900f);

            Image aura = CreateImage(root, "OutpostEnergyAura", new Color(Cyan.r, Cyan.g, Cyan.b, 0.11f));
            aura.sprite = sprite;
            aura.preserveAspect = true;
            aura.raycastTarget = false;
            Stretch(aura.rectTransform, new Vector2(-34f, -34f), new Vector2(34f, 34f));

            Image body = CreateImage(root, "OutpostBody", Color.white);
            body.sprite = sprite;
            body.preserveAspect = true;
            body.raycastTarget = false;
            Stretch(body.rectTransform);

            BuildOutpostSubsystems(root, labelValue);

            Image launchBay = CreatePanel(root, "MilitaryLaunchBay", new Color(0.012f, 0.04f, 0.06f, 0.9f), Cyan);
            float launchAnchorY = launchSign > 0f ? 1f : 0f;
            launchBay.rectTransform.anchorMin = new Vector2(0.5f, launchAnchorY);
            launchBay.rectTransform.anchorMax = new Vector2(0.5f, launchAnchorY);
            launchBay.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            launchBay.rectTransform.anchoredPosition = new Vector2(0f, 34f * launchSign);
            launchBay.rectTransform.sizeDelta = new Vector2(230f, 58f);
            launchBay.raycastTarget = false;

            TMP_Text bayLabel = CreateText(launchBay.rectTransform, "LaunchBayLabel", "ВОЕННЫЙ ВЫХОД", 11f, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(bayLabel.rectTransform, new Vector2(8f, 4f), new Vector2(-8f, -4f));
            bayLabel.color = new Color(Cyan.r, Cyan.g, Cyan.b, 0.9f);

            RectTransform spawnPoint = new GameObject("MilitaryUnitSpawnPoint", typeof(RectTransform)).GetComponent<RectTransform>();
            spawnPoint.SetParent(root, false);
            spawnPoint.anchorMin = new Vector2(0.5f, launchAnchorY);
            spawnPoint.anchorMax = new Vector2(0.5f, launchAnchorY);
            spawnPoint.pivot = new Vector2(0.5f, 0.5f);
            spawnPoint.anchoredPosition = new Vector2(0f, 110f * launchSign);
            spawnPoint.sizeDelta = new Vector2(24f, 24f);
            spawnPoint.gameObject.AddComponent<DLWMilitaryUnitSpawnPoint>().Configure(spawnId, launchDirection);

            TMP_Text label = CreateText(root, "OutpostLabel", labelValue + "  ·  РЕЗЕРВ", 14f, FontStyles.Bold, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(0f, -78f);
            label.rectTransform.sizeDelta = new Vector2(440f, 40f);
            label.color = new Color(0.68f, 0.91f, 1f, 0.9f);

            DLWOrbitalObstacle obstacle = root.gameObject.AddComponent<DLWOrbitalObstacle>();
            obstacle.Configure(Vector2.zero, new Vector2(255f, 375f));
            root.gameObject.AddComponent<DLWGateInfrastructureDamageable>().Configure(spawnId, 1400f, 520f, body, aura);
            root.gameObject.AddComponent<DLWFloatingObjectMotion>().Configure(6f, 0.22f, phase);
            root.gameObject.AddComponent<DLWGateOutpostPulse>().Configure(aura, launchBay, phase);
        }

        private void BuildSpaceLighting()
        {
            GameObject lightingObject = new GameObject("ExternalToInternalSpaceLighting", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(DLWGateDirectionalLightingGraphic));
            RectTransform rect = lightingObject.GetComponent<RectTransform>();
            rect.SetParent(worldObjectsRoot, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = DLWOrbitalSceneLayout.WorldHalfSize * 2f;
            DLWGateDirectionalLightingGraphic graphic = lightingObject.GetComponent<DLWGateDirectionalLightingGraphic>();
            graphic.raycastTarget = false;
            graphic.Configure(configuration.IsNorth);
        }

        private void BuildGateInfrastructure()
        {
            float sign = configuration.InnerEdgeSign;
            Image corridor = CreateImage(worldObjectsRoot, "SafeApproachCorridor", new Color(0.18f, 0.78f, 1f, 0.035f));
            SetWorldRect(corridor.rectTransform, new Vector2(880f, 2460f), new Vector2(0f, 1120f * sign));
            corridor.raycastTarget = false;

            CreateZoneLabel("TransportWaitingZone", "ЗОНА ОЖИДАНИЯ ТРАНСПОРТА", new Vector2(0f, -240f * sign));
            CreateZoneLabel("PatrolFormationZone", "ЗОНА ФОРМИРОВАНИЯ ПАТРУЛЕЙ", new Vector2(0f, 640f * sign));
            CreateScannerLine("ExternalScannerBoundary", "ВНЕШНИЙ СКАНИРУЮЩИЙ РУБЕЖ", 1040f * sign);
            CreateScannerLine("InternalScannerBoundary", "ВНУТРЕННИЙ СКАНИРУЮЩИЙ РУБЕЖ", 1760f * sign);

            CreateInfrastructureModule("CentralGateControl", "ЦЕНТР УПРАВЛЕНИЯ ПРОХОДОМ",
                configuration.RuntimePrefix + ".Control", new Vector2(0f, 2050f * sign), new Vector2(520f, 230f), 1050f, 420f);
            CreateInfrastructureModule("LeftDefenseBattery", "БАТАРЕЯ L",
                configuration.RuntimePrefix + ".Battery.Left", new Vector2(-1880f, 2200f * sign), new Vector2(300f, 190f), 720f, 260f);
            CreateInfrastructureModule("RightDefenseBattery", "БАТАРЕЯ R",
                configuration.RuntimePrefix + ".Battery.Right", new Vector2(1880f, 2200f * sign), new Vector2(300f, 190f), 720f, 260f);

            CreateNavigationBeacon("OuterBeaconLeft", new Vector2(-510f, -520f * sign), false);
            CreateNavigationBeacon("OuterBeaconRight", new Vector2(510f, -520f * sign), false);
            CreateNavigationBeacon("InnerBeaconLeft", new Vector2(-720f, 3100f * sign), true);
            CreateNavigationBeacon("InnerBeaconRight", new Vector2(720f, 3100f * sign), true);
        }

        private void BuildCitizenRegistrationStation()
        {
            if (isNorthGate)
                return;

            Sprite stationSprite = global::DownloadedResources.Load<Sprite>(RegistrationStationResourcePath);
            if (stationSprite == null)
            {
                Debug.LogError("[DynastyLegacy] Main Gate registration station sprite is missing: " +
                    RegistrationStationResourcePath);
                return;
            }

            RectTransform root = new GameObject("ImperialCitizenRegistrationStation", typeof(RectTransform))
                .GetComponent<RectTransform>();
            root.SetParent(worldObjectsRoot, false);
            SetWorldRect(root, new Vector2(760f, 510f), new Vector2(-1420f, -820f));

            Image body = CreateImage(root, "RegistrationStationBody", Color.white);
            body.sprite = stationSprite;
            body.preserveAspect = true;
            body.raycastTarget = false;
            Stretch(body.rectTransform);
            DLWArgusRegistryV21Art.Apply(root, body);

            TMP_Text label = CreateText(root, "RegistrationStationLabel",
                "ПАЛАТА ГРАЖДАНСТВА  ·  РЕГИСТРАЦИЯ", 12f, FontStyles.Bold,
                TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(0f, -12f);
            label.rectTransform.sizeDelta = new Vector2(600f, 34f);
            label.color = new Color(0.66f, 0.9f, 1f, 0.88f);

            DLWOrbitalObstacle obstacle = root.gameObject.AddComponent<DLWOrbitalObstacle>();
            obstacle.Configure(new Vector2(0f, -8f), new Vector2(330f, 190f));
            root.gameObject.AddComponent<DLWGateInfrastructureDamageable>().Configure(
                configuration.RuntimePrefix + ".CitizenRegistry", 900f, 260f, body, null);
            root.gameObject.AddComponent<DLWFloatingObjectMotion>().Configure(2.5f, 0.08f, 1.35f);
            DLWImperialResidencyStationRuntime.Create(root, worldObjectsRoot, safeAreaRoot);
        }

        private void BuildOutpostSubsystems(RectTransform root, string outpostLabel)
        {
            string[] labels = { "КОМАНДНЫЙ МОДУЛЬ", "СКАНЕР", "ЩИТ", "АНГАР" };
            Vector2[] positions =
            {
                new Vector2(0f, 188f), new Vector2(-142f, 44f), new Vector2(142f, 44f), new Vector2(0f, -142f)
            };
            for (int i = 0; i < labels.Length; i++)
            {
                Image chip = CreatePanel(root, "Subsystem_" + i, new Color(0.015f, 0.045f, 0.06f, 0.88f),
                    i == 2 ? Gold : Cyan);
                SetWorldRect(chip.rectTransform, new Vector2(i == 0 ? 230f : 132f, 42f), positions[i]);
                chip.raycastTarget = false;
                TMP_Text text = CreateText(chip.rectTransform, "Label", labels[i], 8.5f, FontStyles.Bold, TextAlignmentOptions.Center);
                Stretch(text.rectTransform, new Vector2(4f, 2f), new Vector2(-4f, -2f));
                text.color = i == 2 ? Gold : new Color(0.58f, 0.9f, 1f, 1f);
            }

            for (int i = 0; i < 3; i++)
            {
                Image berth = CreateImage(root, "ShipBerth_" + (i + 1), new Color(0.25f, 0.86f, 1f, 0.34f));
                SetWorldRect(berth.rectTransform, new Vector2(48f, 8f), new Vector2((i - 1) * 86f, -236f));
                berth.raycastTarget = false;
            }
        }

        private void CreateInfrastructureModule(string objectName, string label, string stateId,
            Vector2 position, Vector2 size, float maximumHealth, float maximumShield)
        {
            Image body = CreatePanel(worldObjectsRoot, objectName, new Color(0.018f, 0.04f, 0.055f, 0.98f), Gold);
            SetWorldRect(body.rectTransform, size, position);
            body.raycastTarget = false;
            Image core = CreateImage(body.rectTransform, "EnergyCore", new Color(Cyan.r, Cyan.g, Cyan.b, 0.82f));
            SetWorldRect(core.rectTransform, new Vector2(18f, size.y * 0.62f), new Vector2(-size.x * 0.39f, 0f));
            core.raycastTarget = false;
            TMP_Text text = CreateText(body.rectTransform, "ModuleLabel", label, 12f, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, new Vector2(34f, 12f), new Vector2(-18f, -12f));
            text.color = new Color(0.82f, 0.91f, 0.96f, 1f);
            DLWOrbitalObstacle obstacle = body.gameObject.AddComponent<DLWOrbitalObstacle>();
            obstacle.Configure(Vector2.zero, size * 0.5f);
            body.gameObject.AddComponent<DLWGateInfrastructureDamageable>().Configure(stateId, maximumHealth, maximumShield, body, core);
        }

        private void CreateScannerLine(string objectName, string label, float y)
        {
            RectTransform root = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(worldObjectsRoot, false);
            SetWorldRect(root, new Vector2(1700f, 80f), new Vector2(0f, y));
            Image beam = CreateImage(root, "ScanBeam", new Color(Cyan.r, Cyan.g, Cyan.b, 0.09f));
            SetWorldRect(beam.rectTransform, new Vector2(1700f, 5f), Vector2.zero);
            beam.raycastTarget = false;
            TMP_Text text = CreateText(root, "Label", label, 11f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetWorldRect(text.rectTransform, new Vector2(520f, 34f), new Vector2(0f, 25f));
            text.color = new Color(Cyan.r, Cyan.g, Cyan.b, 0.7f);
        }

        private void CreateZoneLabel(string objectName, string label, Vector2 position)
        {
            TMP_Text text = CreateText(worldObjectsRoot, objectName, label, 12f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetWorldRect(text.rectTransform, new Vector2(600f, 40f), position);
            text.color = new Color(0.46f, 0.7f, 0.78f, 0.62f);
        }

        private void CreateNavigationBeacon(string objectName, Vector2 position, bool inner)
        {
            Image beacon = CreatePanel(worldObjectsRoot, objectName,
                inner ? new Color(0.1f, 0.28f, 0.32f, 0.92f) : new Color(0.18f, 0.09f, 0.025f, 0.92f),
                inner ? Cyan : new Color(1f, 0.38f, 0.18f, 1f));
            SetWorldRect(beacon.rectTransform, new Vector2(34f, 92f), position);
            beacon.raycastTarget = false;
            Image signal = CreateImage(beacon.rectTransform, "Signal", inner ? Cyan : new Color(1f, 0.32f, 0.14f, 1f));
            SetWorldRect(signal.rectTransform, new Vector2(12f, 12f), new Vector2(0f, 28f));
            signal.raycastTarget = false;
        }

        private static void SetWorldRect(RectTransform rect, Vector2 size, Vector2 position)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        private void BuildHotspots()
        {
            Button leftDefense = CreateButton(worldObjectsRoot, "LeftDefense", DynastyOrbitCatalog.LeftGuardDisplayName, new Color(0.025f, 0.075f, 0.09f, 0.74f), Cyan, InspectDefense, 14f);
            SetAnchors(leftDefense.image.rectTransform, new Vector2(0.055f, 0.42f), new Vector2(0.235f, 0.51f));
            leftDefense.gameObject.AddComponent<DLWFloatingObjectMotion>().Configure(7f, 0.44f, 0.4f);

            Button enter = CreateButton(worldObjectsRoot, "EnterResidentialDistrict", "ПРОЙТИ ОРБИТАЛЬНЫЙ КОНТРОЛЬ", new Color(0.11f, 0.08f, 0.025f, 0.78f), Gold, EnterResidentialDistrict, 17f);
            SetAnchors(enter.image.rectTransform, new Vector2(0.38f, 0.4f), new Vector2(0.62f, 0.5f));
            enter.gameObject.AddComponent<DLWFloatingObjectMotion>().Configure(4f, 0.32f, 1.8f);

            Button rightDefense = CreateButton(worldObjectsRoot, "RightDefense", DynastyOrbitCatalog.RightGuardDisplayName, new Color(0.025f, 0.075f, 0.09f, 0.74f), Cyan, InspectDefense, 14f);
            SetAnchors(rightDefense.image.rectTransform, new Vector2(0.765f, 0.42f), new Vector2(0.945f, 0.51f));
            rightDefense.gameObject.AddComponent<DLWFloatingObjectMotion>().Configure(7f, 0.46f, 3.2f);
        }

        private void BuildContextCaption()
        {
            TMP_Text caption = CreateText(safeAreaRoot, "GateCaption", configuration.CorridorLabel, 13f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(caption.rectTransform, new Vector2(0.27f, 0.035f), new Vector2(0.73f, 0.07f));
            caption.color = new Color(Cyan.r, Cyan.g, Cyan.b, 0.78f);
        }

        private void BuildDefenseNotice()
        {
            Image panel = CreatePanel(safeAreaRoot, "DefenseNotice", new Color(0.008f, 0.014f, 0.02f, 0.98f), Cyan);
            SetAnchors(panel.rectTransform, new Vector2(0.32f, 0.3f), new Vector2(0.68f, 0.7f));
            TMP_Text title = CreateText(panel.rectTransform, "Title", "ТЕХНОМАГИЧЕСКАЯ ОБОРОНА", 23f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(title.rectTransform, new Vector2(0.08f, 0.68f), new Vector2(0.92f, 0.86f));
            title.color = Cyan;
            TMP_Text body = CreateText(panel.rectTransform, "Body", "Тяжёлые установки питаются от защитного кольца. Караулы могут перекрыть орбитальный коридор и сосредоточить огонь на внешнем секторе.", 18f, FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchors(body.rectTransform, new Vector2(0.1f, 0.31f), new Vector2(0.9f, 0.67f));
            body.color = new Color(0.88f, 0.91f, 0.95f, 1f);
            Button close = CreateButton(panel.rectTransform, "Close", "ЗАКРЫТЬ", new Color(0.025f, 0.065f, 0.08f, 1f), Cyan, CloseDefenseNotice, 16f);
            SetAnchors(close.image.rectTransform, new Vector2(0.29f, 0.08f), new Vector2(0.71f, 0.24f));
            defenseNotice = panel.gameObject;
            defenseNotice.SetActive(false);
        }

        private void InspectDefense()
        {
            if (defenseNotice != null)
                defenseNotice.SetActive(true);
        }

        private void CloseDefenseNotice()
        {
            if (defenseNotice != null)
                defenseNotice.SetActive(false);
        }

        private void ReturnFromGate() => LoadScene(isNorthGate ? DynastyDistrictCatalog.WorldScene : DynastyDistrictCatalog.SlumsScene);
        private static void EnterResidentialDistrict() => LoadScene(DynastyDistrictCatalog.ResidentialDistrictScene);

        private static void LoadScene(string sceneName)
        {
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError("[DynastyLegacy] Scene is missing from Build Settings: " + sceneName);
                return;
            }
            DLWTransitArrivalMemory.LoadScene(sceneName);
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

        private static Image CreatePanel(Transform parent, string name, Color color, Color outlineColor)
        {
            Image panel = CreateImage(parent, name, color);
            Outline outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = outlineColor;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            outline.useGraphicAlpha = true;
            DLWPhoneHudStyle.LegacyPanel(panel); return panel;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            gameObject.transform.SetParent(parent, false);
            Image image = gameObject.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size, FontStyles style, TextAlignmentOptions alignment)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            gameObject.transform.SetParent(parent, false);
            TextMeshProUGUI text = gameObject.GetComponent<TextMeshProUGUI>();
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

        private static Button CreateButton(Transform parent, string name, string label, Color background, Color foreground, UnityEngine.Events.UnityAction action, float fontSize)
        {
            Image image = CreatePanel(parent, name, background, new Color(foreground.r, foreground.g, foreground.b, 0.75f));
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            button.colors = colors;
            TMP_Text text = CreateText(image.rectTransform, "Label", label, fontSize, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, new Vector2(10f, 5f), new Vector2(-10f, -5f));
            text.color = foreground;
            DLWPhoneHudStyle.LegacyButton(button); return button;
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
            Stretch(rect, Vector2.zero, Vector2.zero);
        }

        private static void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWMilitaryUnitSpawnPoint : MonoBehaviour
    {
        internal string SpawnId { get; private set; }
        internal Vector2 LaunchDirection { get; private set; }

        internal void Configure(string spawnId, Vector2 launchDirection)
        {
            SpawnId = spawnId;
            LaunchDirection = launchDirection.sqrMagnitude > 0.001f ? launchDirection.normalized : Vector2.down;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWGateOutpostPulse : MonoBehaviour
    {
        private Image aura;
        private Image launchBay;
        private DLWGateInfrastructureDamageable damageable;
        private float phase;

        internal void Configure(Image outpostAura, Image militaryLaunchBay, float pulsePhase)
        {
            aura = outpostAura;
            launchBay = militaryLaunchBay;
            damageable = GetComponent<DLWGateInfrastructureDamageable>();
            phase = pulsePhase;
        }

        private void Update()
        {
            float wave = 0.5f + Mathf.Sin(Time.unscaledTime * 1.65f + phase) * 0.5f;
            if (aura != null)
            {
                Color color = aura.color;
                color.a = damageable != null && damageable.IsDestroyed ? 0f : 0.07f + wave * 0.09f;
                aura.color = color;
            }

            if (launchBay != null)
            {
                Color color = launchBay.color;
                color.a = damageable != null && damageable.IsDestroyed ? 0.14f : 0.72f + wave * 0.2f;
                launchBay.color = color;
            }
        }
    }

    internal readonly struct DLWGateInfrastructureSnapshot
    {
        internal readonly float Health;
        internal readonly float MaximumHealth;
        internal readonly float Shield;
        internal readonly float MaximumShield;

        internal DLWGateInfrastructureSnapshot(float health, float maximumHealth, float shield, float maximumShield)
        {
            Health = health;
            MaximumHealth = maximumHealth;
            Shield = shield;
            MaximumShield = maximumShield;
        }
    }

    internal interface IDLWGateInfrastructureAuthority
    {
        DLWGateInfrastructureSnapshot Get(string entityKey, float maximumHealth, float maximumShield);
        DLWGateInfrastructureSnapshot ApplyDamage(string entityKey, float amount, float maximumHealth, float maximumShield);
        DLWGateInfrastructureSnapshot Repair(string entityKey, float amount, float maximumHealth, float maximumShield);
    }

    internal sealed class DLWLocalGateInfrastructureAuthority : IDLWGateInfrastructureAuthority
    {
        private readonly Dictionary<string, DLWGateInfrastructureSnapshot> states =
            new Dictionary<string, DLWGateInfrastructureSnapshot>(StringComparer.Ordinal);

        public DLWGateInfrastructureSnapshot Get(string entityKey, float maximumHealth, float maximumShield)
        {
            if (!states.TryGetValue(entityKey, out DLWGateInfrastructureSnapshot state))
            {
                state = new DLWGateInfrastructureSnapshot(maximumHealth, maximumHealth, maximumShield, maximumShield);
                states[entityKey] = state;
            }
            return state;
        }

        public DLWGateInfrastructureSnapshot ApplyDamage(string entityKey, float amount,
            float maximumHealth, float maximumShield)
        {
            DLWGateInfrastructureSnapshot current = Get(entityKey, maximumHealth, maximumShield);
            float remaining = Mathf.Max(0f, amount);
            float shield = Mathf.Max(0f, current.Shield - remaining);
            remaining = Mathf.Max(0f, remaining - current.Shield);
            float health = Mathf.Max(0f, current.Health - remaining);
            DLWGateInfrastructureSnapshot next = new DLWGateInfrastructureSnapshot(
                health, current.MaximumHealth, shield, current.MaximumShield);
            states[entityKey] = next;
            return next;
        }

        public DLWGateInfrastructureSnapshot Repair(string entityKey, float amount,
            float maximumHealth, float maximumShield)
        {
            DLWGateInfrastructureSnapshot current = Get(entityKey, maximumHealth, maximumShield);
            float repair = Mathf.Max(0f, amount);
            float health = Mathf.Min(current.MaximumHealth, current.Health + repair);
            float shieldRepair = Mathf.Max(0f, repair - (current.MaximumHealth - current.Health));
            float shield = Mathf.Min(current.MaximumShield, current.Shield + shieldRepair);
            DLWGateInfrastructureSnapshot next = new DLWGateInfrastructureSnapshot(
                health, current.MaximumHealth, shield, current.MaximumShield);
            states[entityKey] = next;
            return next;
        }
    }

    internal static class DLWGateInfrastructureRuntime
    {
        private static IDLWGateInfrastructureAuthority authority = new DLWLocalGateInfrastructureAuthority();

        internal static IDLWGateInfrastructureAuthority Authority
        {
            get => authority;
            set => authority = value ?? new DLWLocalGateInfrastructureAuthority();
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWGateInfrastructureDamageable : MonoBehaviour, IDLWCombatTarget
    {
        private string entityKey;
        private int entityId;
        private float maximumHealth;
        private float maximumShield;
        private DLWGateInfrastructureSnapshot snapshot;
        private Graphic body;
        private Graphic aura;
        private Color bodyColor;
        private Color auraColor;
        private DLWOrbitalObstacle[] obstacles = Array.Empty<DLWOrbitalObstacle>();

        public int CombatEntityId => entityId;
        public float CurrentHealth => snapshot.Health;
        public float MaximumHealth => snapshot.MaximumHealth;
        public bool IsDestroyed => snapshot.Health <= 0f;
        internal float CurrentShield => snapshot.Shield;
        internal float MaximumShield => snapshot.MaximumShield;

        internal void Configure(string stateKey, float health, float shield, Graphic bodyImage, Graphic auraImage)
        {
            entityKey = string.IsNullOrWhiteSpace(stateKey) ? gameObject.name : stateKey;
            entityId = StableId(entityKey);
            maximumHealth = Mathf.Max(1f, health);
            maximumShield = Mathf.Max(0f, shield);
            body = bodyImage;
            aura = auraImage;
            bodyColor = body != null ? body.color : Color.white;
            auraColor = aura != null ? aura.color : Color.white;
            snapshot = DLWGateInfrastructureRuntime.Authority.Get(entityKey, maximumHealth, maximumShield);
            RefreshObstacles();
            SetObstacleState(!IsDestroyed);
            RefreshVisuals();
            DLWCombatTargetRegistry.Register(this);
        }

        public bool ApplyDamage(float amount)
        {
            if (amount <= 0f || IsDestroyed)
                return false;
            bool wasDestroyed = IsDestroyed;
            snapshot = DLWGateInfrastructureRuntime.Authority.ApplyDamage(
                entityKey, amount, maximumHealth, maximumShield);
            RefreshObstacles();
            SetObstacleState(!IsDestroyed);
            RefreshVisuals();
            if (!wasDestroyed && IsDestroyed)
                CosmicPresenceService.Ensure().RecordChronicleEvent(CosmicPresenceService.DynastyLegacyWorld,
                    "gate_infrastructure_damaged." + entityKey, "ПОВРЕЖДЕНИЕ ОРБИТАЛЬНЫХ ВОРОТ",
                    "Объект " + entityKey + " выведен из строя. Остальные системы ворот сохраняют независимое состояние.");
            return IsDestroyed;
        }

        public void Repair(float amount)
        {
            if (amount <= 0f)
                return;
            bool wasDestroyed = IsDestroyed;
            snapshot = DLWGateInfrastructureRuntime.Authority.Repair(
                entityKey, amount, maximumHealth, maximumShield);
            RefreshObstacles();
            SetObstacleState(!IsDestroyed);
            RefreshVisuals();
            if (wasDestroyed && !IsDestroyed)
                CosmicPresenceService.Ensure().RecordChronicleEvent(CosmicPresenceService.DynastyLegacyWorld,
                    "gate_infrastructure_restored." + entityKey, "ВОССТАНОВЛЕНИЕ ВОРОТ",
                    "Работоспособность объекта " + entityKey + " восстановлена.");
        }

        private void RefreshVisuals()
        {
            float health01 = snapshot.MaximumHealth > 0f
                ? Mathf.Clamp01(snapshot.Health / snapshot.MaximumHealth)
                : 0f;
            float shield01 = snapshot.MaximumShield > 0f
                ? Mathf.Clamp01(snapshot.Shield / snapshot.MaximumShield)
                : 0f;
            if (body != null)
                body.color = Color.Lerp(new Color(0.22f, 0.12f, 0.12f, bodyColor.a), bodyColor, health01);
            if (aura != null)
            {
                Color color = auraColor;
                color.a = IsDestroyed ? 0f : color.a * Mathf.Lerp(0.18f, 1f, Mathf.Max(health01, shield01));
                aura.color = color;
            }
        }

        private void RefreshObstacles()
        {
            obstacles = GetComponentsInChildren<DLWOrbitalObstacle>(true);
        }

        private void SetObstacleState(bool active)
        {
            for (int i = 0; i < obstacles.Length; i++)
            {
                if (obstacles[i] != null)
                    obstacles[i].enabled = active;
            }
        }

        private static int StableId(string value)
        {
            unchecked
            {
                int hash = 17;
                for (int i = 0; i < value.Length; i++)
                    hash = hash * 31 + value[i];
                return hash;
            }
        }
    }

    internal sealed class DLWGateSpaceLightingGraphic : MaskableGraphic
    {
        private bool externalAtTop;

        internal void Configure(bool isNorthGate)
        {
            externalAtTop = isNorthGate;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vertexHelper)
        {
            vertexHelper.Clear();
            Rect rect = GetPixelAdjustedRect();
            Color transparent = color;
            transparent.a = 0f;
            Color external = color;
            external.a *= 0.42f;
            Color internalGlow = new Color(0.96f, 0.65f, 0.25f, color.a * 0.18f);
            float middle = rect.center.y;

            if (externalAtTop)
            {
                AddQuad(vertexHelper, rect.xMin, middle, rect.xMax, rect.yMax, transparent, external);
                AddQuad(vertexHelper, rect.xMin, rect.yMin, rect.xMax, middle, transparent, internalGlow);
            }
            else
            {
                AddQuad(vertexHelper, rect.xMin, middle, rect.xMax, rect.yMax, transparent, internalGlow);
                AddQuad(vertexHelper, rect.xMin, rect.yMin, rect.xMax, middle, transparent, external);
            }
        }

        private static void AddQuad(VertexHelper helper, float xMin, float yMin, float xMax, float yMax,
            Color inner, Color outer)
        {
            int start = helper.currentVertCount;
            UIVertex vertex = UIVertex.simpleVert;
            vertex.position = new Vector2(xMin, yMin);
            vertex.color = outer;
            helper.AddVert(vertex);
            vertex.position = new Vector2(xMax, yMin);
            helper.AddVert(vertex);
            vertex.position = new Vector2(xMin, yMax);
            vertex.color = inner;
            helper.AddVert(vertex);
            vertex.position = new Vector2(xMax, yMax);
            helper.AddVert(vertex);
            helper.AddTriangle(start, start + 2, start + 1);
            helper.AddTriangle(start + 1, start + 2, start + 3);
        }
    }

    internal sealed class DLWGateDirectionalLightingGraphic : MaskableGraphic
    {
        private bool externalAtTop;

        internal void Configure(bool isNorthGate)
        {
            externalAtTop = isNorthGate;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vertexHelper)
        {
            vertexHelper.Clear();
            Rect rect = GetPixelAdjustedRect();
            Color32 external = new Color(0.035f, 0.025f, 0.045f, 0.5f);
            Color32 internalSpace = new Color(0.08f, 0.25f, 0.34f, 0.13f);
            Color32 bottom = externalAtTop ? internalSpace : external;
            Color32 top = externalAtTop ? external : internalSpace;
            vertexHelper.AddVert(new Vector3(rect.xMin, rect.yMin), bottom, Vector2.zero);
            vertexHelper.AddVert(new Vector3(rect.xMin, rect.yMax), top, Vector2.up);
            vertexHelper.AddVert(new Vector3(rect.xMax, rect.yMax), top, Vector2.one);
            vertexHelper.AddVert(new Vector3(rect.xMax, rect.yMin), bottom, Vector2.right);
            vertexHelper.AddTriangle(0, 1, 2);
            vertexHelper.AddTriangle(0, 2, 3);
        }
    }

    internal sealed class DLWGateActivationRingGraphic : MaskableGraphic
    {
        private const int Segments = 72;

        protected override void OnPopulateMesh(VertexHelper vertexHelper)
        {
            vertexHelper.Clear();
            Rect rect = GetPixelAdjustedRect();
            float radius = Mathf.Min(rect.width, rect.height) * 0.485f;
            float innerRadius = radius * 0.84f;
            Vector2 center = rect.center;
            for (int i = 0; i < Segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / Segments;
                float a1 = (i + 1) * Mathf.PI * 2f / Segments;
                float band = 0.68f + 0.32f * Mathf.Sin(i * 1.73f) * Mathf.Sin(i * 1.73f);
                Color outer = color;
                outer.a *= 0.18f * band;
                Color inner = color;
                inner.a *= band;
                int start = vertexHelper.currentVertCount;
                AddVertex(vertexHelper, center, radius, a0, outer);
                AddVertex(vertexHelper, center, radius, a1, outer);
                AddVertex(vertexHelper, center, innerRadius, a0, inner);
                AddVertex(vertexHelper, center, innerRadius, a1, inner);
                vertexHelper.AddTriangle(start, start + 1, start + 2);
                vertexHelper.AddTriangle(start + 1, start + 3, start + 2);
            }
        }

        private static void AddVertex(VertexHelper helper, Vector2 center, float radius, float angle, Color color)
        {
            UIVertex vertex = UIVertex.simpleVert;
            vertex.position = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            vertex.color = color;
            helper.AddVert(vertex);
        }
    }
}
