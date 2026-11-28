using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWImperialStorageBootstrap : MonoBehaviour
    {
        private const string SceneName = "DLW_ImperialStorage";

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
            if (scene.name != SceneName || FindAnyObjectByType<DLWImperialStorageBootstrap>(FindObjectsInactive.Include) != null)
                return;
            GameObject root = new GameObject("DLW_ImperialStorageRuntime");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<DLWImperialStorageBootstrap>().Initialize();
        }

        private void Initialize()
        {
            SceneOrientationPolicy.ApplyLandscapeOnly();
            if (EventSystem.current == null && FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            gameObject.AddComponent<DLWImperialStorageController>();
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWImperialStorageController : MonoBehaviour
    {
        private const string CentralStationSpritePath = "DynastyLegacy/dlw_storage_core_v06";
        private const string ContainerArraySpritePath = "DynastyLegacy/dlw_storage_container_array_v1";
        private const string MaterialVaultSpritePath = "DynastyLegacy/dlw_storage_material_vault_v08";
        private const string CargoPlatformSpritePath = "DynastyLegacy/dlw_storage_cargo_platform_v1";
        private const string InspectionStationSpritePath = "DynastyLegacy/dlw_storage_inspection_station_v1";
        private const string RestrictedVaultSpritePath = "DynastyLegacy/dlw_storage_restricted_vault_v1";
        private const string SecurityBatterySpritePath = "DynastyLegacy/dlw_storage_security_battery_v1";
        private const string NavigationBeaconSpritePath = "DynastyLegacy/dlw_storage_navigation_beacon_v1";
        private const string WaterReserveSpritePath = "DynastyLegacy/dlw_storage_fluid_reserve_v04";
        private const string FoodReserveSpritePath = "DynastyLegacy/dlw_storage_food_reserve_v12";
        private const string FuelVaultSpritePath = "DynastyLegacy/dlw_imperial_fuel_vault_v02";
        private const string OxygenVaultSpritePath = "DynastyLegacy/dlw_imperial_oxygen_vault_v01";
        private const string RationVaultSpritePath = "DynastyLegacy/dlw_imperial_ration_vault_v07";
        private const string PatrolSpritePath = "DynastyLegacy/dlw_imperial_patrol_ship_v1";

        private static readonly Color Green = new Color(0.25f, 0.91f, 0.61f, 1f);
        private static readonly Color Cyan = new Color(0.18f, 0.88f, 0.94f, 1f);
        private static readonly Color Gold = new Color(0.94f, 0.7f, 0.22f, 1f);
        private static readonly Color Pale = new Color(0.9f, 0.94f, 0.9f, 1f);
        private static readonly Color Dark = new Color(0.01f, 0.03f, 0.043f, 0.97f);

        private RectTransform safeAreaRoot;
        private RectTransform worldRoot;
        private RectTransform receivingPlatform;
        private RectTransform materialVault;
        private RectTransform agriculturalVault;
        private RectTransform waterReserve;
        private RectTransform fuelVault;
        private RectTransform oxygenVault;
        private RectTransform rationVault;
        private DLWPlayerCapsuleController player;
        private DLWImperialStorageService storageService;
        private DLWImperialStorageWindow storageWindow;
        private DLWConstructionMaterialVaultWindow materialVaultWindow;
        private DLWAgriculturalProductVaultWindow agriculturalVaultWindow;
        private DLWWaterResourceVaultWindow waterVaultWindow;
        private DLWFuelVaultWindow fuelVaultWindow;
        private DLWOxygenVaultWindow oxygenVaultWindow;
        private GameObject interactionPrompt;
        private GameObject materialVaultPrompt;
        private GameObject agriculturalVaultPrompt;
        private GameObject waterVaultPrompt;
        private GameObject fuelVaultPrompt;
        private GameObject oxygenVaultPrompt;
        private TMP_Text interactionHint;
        private TMP_Text accessStatus;
        private TMP_Text materialVaultAccessStatus;
        private TMP_Text agriculturalVaultAccessStatus;
        private TMP_Text waterVaultAccessStatus;
        private TMP_Text fuelVaultAccessStatus;
        private TMP_Text oxygenVaultAccessStatus;
        private TMP_Text cargoStatus;
        private TMP_Text storageStatus;
        private TMP_Text materialVaultStatus;
        private TMP_Text agriculturalVaultStatus;
        private TMP_Text waterVaultStatus;
        private TMP_Text fuelVaultStatus;
        private TMP_Text oxygenVaultStatus;
        private TMP_Text rationVaultStatus;
        private Button openStorageButton;
        private Button openMaterialVaultButton;
        private Button openAgriculturalVaultButton;
        private Button openWaterVaultButton;
        private Button openFuelVaultButton;
        private Button openOxygenVaultButton;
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
            if (storageService != null)
            {
                storageService.Changed -= RefreshHeader;
                storageService.Changed -= RefreshMaterialVault;
                storageService.Changed -= RefreshAgriculturalVault;
                storageService.Changed -= RefreshWaterVault;
                storageService.Changed -= RefreshFuelVault;
                storageService.Changed -= RefreshOxygenVault;
                storageService.Changed -= RefreshRationVault;
                storageService.Dispose();
            }
            DLWOnlineImperialStorageRuntime.Changed -= RefreshMaterialVault;
            DLWOnlineImperialStorageRuntime.Changed -= RefreshAgriculturalVault;
            DLWOnlineImperialStorageRuntime.Changed -= RefreshOxygenVault;
            DLWOnlineImperialStorageRuntime.Changed -= RefreshRationVault;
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
            GameObject canvasObject = new GameObject("DLWImperialStorageCanvas", typeof(RectTransform), typeof(Canvas),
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
            Image backdrop = DLWMarketUi.CreateImage(canvasRect, "ImperialStorageSpace", Color.white);
            DLWOrbitalSceneLayout.ApplySharedBackground(backdrop);
            Stretch(backdrop.rectTransform);

            safeAreaRoot = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            safeAreaRoot.SetParent(canvasRect, false);
            Stretch(safeAreaRoot);
            worldRoot = DLWOrbitalSceneLayout.CreateWorldObjectsRoot(canvasRect, safeAreaRoot);

            storageService = new DLWImperialStorageService();
            BuildHeader();
            BuildWorld();
            player = DLWPlayerCapsuleController.Create(worldRoot);
            BuildInteractionPrompt();
            storageWindow = DLWImperialStorageWindow.Create(safeAreaRoot, storageService, player);
            materialVaultWindow = DLWConstructionMaterialVaultWindow.Create(safeAreaRoot, storageService, player);
            agriculturalVaultWindow = DLWAgriculturalProductVaultWindow.Create(safeAreaRoot, storageService, player);
            waterVaultWindow = DLWWaterResourceVaultWindow.Create(safeAreaRoot, storageService, player);
            fuelVaultWindow = DLWFuelVaultWindow.Create(safeAreaRoot, storageService, player);
            oxygenVaultWindow = DLWOxygenVaultWindow.Create(safeAreaRoot, storageService, player);
            DLWOrbitalZoomController.Create(worldRoot, safeAreaRoot);
            DLWOrbitalTransitSystem.Create(worldRoot, safeAreaRoot, DynastyDistrictCatalog.ImperialStorageScene);

            if (player != null)
            {
                player.transform.SetAsLastSibling();
                player.RefreshObstacles();
            }
            storageService.Changed += RefreshHeader;
            storageService.Changed += RefreshMaterialVault;
            storageService.Changed += RefreshAgriculturalVault;
            storageService.Changed += RefreshWaterVault;
            storageService.Changed += RefreshFuelVault;
            storageService.Changed += RefreshOxygenVault;
            storageService.Changed += RefreshRationVault;
            DLWOnlineImperialStorageRuntime.Changed += RefreshMaterialVault;
            DLWOnlineImperialStorageRuntime.Changed += RefreshAgriculturalVault;
            DLWOnlineImperialStorageRuntime.Changed += RefreshOxygenVault;
            DLWOnlineImperialStorageRuntime.Changed += RefreshRationVault;
            RefreshHeader();
            RefreshMaterialVault();
            RefreshAgriculturalVault();
            RefreshWaterVault();
            RefreshFuelVault();
            RefreshOxygenVault();
            RefreshRationVault();
        }

        private void BuildHeader()
        {
            Image header = DLWMarketUi.CreatePanel(safeAreaRoot, "StorageHeader", Dark, Green);
            DLWMarketUi.SetAnchors(header.rectTransform, new Vector2(0.016f, 0.918f), new Vector2(0.984f, 0.985f));
            TMP_Text title = DLWMarketUi.CreateText(header.rectTransform, "Title", "ИМПЕРСКОЕ ХРАНИЛИЩЕ  ·  №3",
                24f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.018f, 0.12f), new Vector2(0.36f, 0.88f));
            title.color = Pale;
            TMP_Text belt = DLWMarketUi.CreateText(header.rectTransform, "Belt", "II ГРАЖДАНСКАЯ ОРБИТА",
                14f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(belt.rectTransform, new Vector2(0.3f, 0.12f), new Vector2(0.51f, 0.88f));
            belt.color = Green;
            cargoStatus = DLWMarketUi.CreateText(header.rectTransform, "Cargo", string.Empty, 15f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(cargoStatus.rectTransform, new Vector2(0.5f, 0.12f), new Vector2(0.69f, 0.88f));
            cargoStatus.color = Cyan;
            storageStatus = DLWMarketUi.CreateText(header.rectTransform, "Storage", string.Empty, 14f,
                FontStyles.Bold, TextAlignmentOptions.Right);
            DLWMarketUi.SetAnchors(storageStatus.rectTransform, new Vector2(0.66f, 0.12f), new Vector2(0.875f, 0.88f));
            storageStatus.color = Gold;
        }

        private void BuildWorld()
        {
            RectTransform structures = new GameObject("ImperialStorageStructures", typeof(RectTransform)).GetComponent<RectTransform>();
            structures.SetParent(worldRoot, false);
            Stretch(structures);

            Sprite centralSprite = global::DownloadedResources.Load<Sprite>(CentralStationSpritePath);
            Sprite containerSprite = global::DownloadedResources.Load<Sprite>(ContainerArraySpritePath);
            Sprite materialVaultSprite = global::DownloadedResources.Load<Sprite>(MaterialVaultSpritePath);
            Sprite cargoPlatformSprite = global::DownloadedResources.Load<Sprite>(CargoPlatformSpritePath);
            Sprite inspectionSprite = global::DownloadedResources.Load<Sprite>(InspectionStationSpritePath);
            Sprite restrictedVaultSprite = global::DownloadedResources.Load<Sprite>(RestrictedVaultSpritePath);
            Sprite securityBatterySprite = global::DownloadedResources.Load<Sprite>(SecurityBatterySpritePath);
            Sprite navigationBeaconSprite = global::DownloadedResources.Load<Sprite>(NavigationBeaconSpritePath);
            Sprite waterSprite = global::DownloadedResources.Load<Sprite>(WaterReserveSpritePath);
            Sprite foodSprite = global::DownloadedResources.Load<Sprite>(FoodReserveSpritePath);
            Sprite fuelVaultSprite = global::DownloadedResources.Load<Sprite>(FuelVaultSpritePath);
            Sprite oxygenVaultSprite = global::DownloadedResources.Load<Sprite>(OxygenVaultSpritePath);
            Sprite rationVaultSprite = global::DownloadedResources.Load<Sprite>(RationVaultSpritePath);
            if (centralSprite == null || containerSprite == null || materialVaultSprite == null ||
                cargoPlatformSprite == null || inspectionSprite == null || restrictedVaultSprite == null ||
                securityBatterySprite == null || navigationBeaconSprite == null || waterSprite == null ||
                foodSprite == null || fuelVaultSprite == null || oxygenVaultSprite == null || rationVaultSprite == null)
                Debug.LogError("[DynastyLegacy] Imperial Storage structure sprites are missing.");

            RectTransform central = CreateWorldSprite(structures, "CentralArmouredStorage", centralSprite,
                new Vector2(0f, 420f), new Vector2(1650f, 1550f));
            AddObstacle(central, new Vector2(570f, 560f));
            CreateWorldLabel(structures, "CentralLabel", "ЦЕНТРАЛЬНОЕ БРОНИРОВАННОЕ ХРАНИЛИЩЕ",
                new Vector2(0f, -420f), new Vector2(1050f, 64f), Gold, 24f);
            structures.Find("CentralLabel").SetParent(central, true);

            CreateMaterialVault(structures, "ConstructionMaterialVault", materialVaultSprite,
                new Vector2(-3200f, -1550f), Gold);

            RectTransform water = CreateWorldSprite(structures, "WaterAndTechnicalFluidReserve", waterSprite,
                new Vector2(3250f, -1650f), new Vector2(1400f, 980f));
            waterReserve = water;
            AddObstacle(water, new Vector2(500f, 330f));
            waterVaultStatus = DLWMarketUi.CreateText(structures, "WaterLabel", string.Empty,
                18f, FontStyles.Bold, TextAlignmentOptions.Center);
            Center(waterVaultStatus.rectTransform, new Vector2(3250f, -2350f), new Vector2(1300f, 130f));
            waterVaultStatus.color = Cyan;
            waterVaultStatus.transform.SetParent(water, true);

            fuelVault = CreateWorldSprite(structures, "StrategicFuelVault", fuelVaultSprite,
                new Vector2(4650f, -650f), new Vector2(1220f, 1220f));
            AddObstacle(fuelVault, new Vector2(450f, 450f));
            fuelVault.gameObject.AddComponent<DLWStorageAnchoredDrift>().Configure(new Vector2(8f, 5f), 0.04f, 2.2f);
            fuelVaultStatus = DLWMarketUi.CreateText(structures, "StrategicFuelVaultLabel", string.Empty,
                18f, FontStyles.Bold, TextAlignmentOptions.Center);
            Center(fuelVaultStatus.rectTransform, new Vector2(4650f, -1370f), new Vector2(1450f, 130f));
            fuelVaultStatus.color = Gold;

            oxygenVault = CreateWorldSprite(structures, "ImperialOxygenVault", oxygenVaultSprite,
                new Vector2(4550f, 1550f), new Vector2(1260f, 1260f));
            AddObstacle(oxygenVault, new Vector2(450f, 450f));
            oxygenVault.gameObject.AddComponent<DLWStorageAnchoredDrift>().Configure(new Vector2(6f, 8f), 0.035f, 4.7f);
            oxygenVaultStatus = DLWMarketUi.CreateText(structures, "ImperialOxygenVaultLabel", string.Empty,
                18f, FontStyles.Bold, TextAlignmentOptions.Center);
            Center(oxygenVaultStatus.rectTransform, new Vector2(4550f, 830f), new Vector2(1450f, 130f));
            oxygenVaultStatus.color = Cyan;

            rationVault = CreateWorldSprite(structures, "ImperialRationVault", rationVaultSprite,
                new Vector2(-4550f, 1450f), new Vector2(1260f, 1260f));
            AddObstacle(rationVault, new Vector2(450f, 450f));
            rationVault.gameObject.AddComponent<DLWStorageAnchoredDrift>().Configure(new Vector2(7f, 6f), 0.03f, 3.1f);
            rationVaultStatus = DLWMarketUi.CreateText(structures, "ImperialRationVaultLabel", string.Empty,
                18f, FontStyles.Bold, TextAlignmentOptions.Center);
            Center(rationVaultStatus.rectTransform, new Vector2(-4550f, 730f), new Vector2(1450f, 130f));
            rationVaultStatus.color = Gold;

            RectTransform food = CreateWorldSprite(structures, "AgriculturalProductVault", foodSprite,
                new Vector2(0f, 2350f), new Vector2(1180f, 1080f));
            agriculturalVault = food;
            AddObstacle(food, new Vector2(430f, 390f));
            agriculturalVaultStatus = DLWMarketUi.CreateText(structures, "AgriculturalProductVaultLabel", string.Empty,
                18f, FontStyles.Bold, TextAlignmentOptions.Center);
            Center(agriculturalVaultStatus.rectTransform, new Vector2(0f, 1740f), new Vector2(1250f, 130f));
            agriculturalVaultStatus.color = Green;

            receivingPlatform = CreateCargoPlatform(structures, "ReceivingCargoPlatform", "ПРИЁМ ГРУЗОВ",
                cargoPlatformSprite, DLWImperialStorageWorldCatalog.ReceivingPlatformPosition, Green, -1);
            CreateWorldLabel(structures, "CraftsmenCargoRoute", "ГРУЗОВОЙ КОРИДОР К РЕМЕСЛЕННЫМ ВЕРФЯМ · №11",
                new Vector2(0f, -3020f), new Vector2(1180f, 60f), Green, 22f);
        }

        private void CreateContainerArray(Transform parent, string name, Sprite sprite,
            Vector2 position, Color accent, float phase)
        {
            RectTransform root = CreateWorldSprite(parent, name, sprite, position, new Vector2(1900f, 1260f));
            AddObstacle(root, new Vector2(850f, 430f));
            root.gameObject.AddComponent<DLWStorageAnchoredDrift>().Configure(new Vector2(13f, 8f), 0.08f, phase);
            CreateWorldLabel(parent, name + "Label",
                name.StartsWith("West") ? "ЛЕВЫЙ КОНТЕЙНЕРНЫЙ МАССИВ" : "ПРАВЫЙ КОНТЕЙНЕРНЫЙ МАССИВ",
                position + Vector2.down * 720f, new Vector2(900f, 62f), accent, 22f);
        }

        private void CreateMaterialVault(Transform parent, string name, Sprite sprite, Vector2 position, Color accent)
        {
            RectTransform vault = CreateWorldSprite(parent, name, sprite, position, new Vector2(1750f, 1160f));
            materialVault = vault;
            AddCompoundObstacle(vault, new Vector2(560f, 285f));
            materialVaultStatus = DLWMarketUi.CreateText(parent, name + "Label", string.Empty,
                18f, FontStyles.Bold, TextAlignmentOptions.Center);
            Center(materialVaultStatus.rectTransform, position + Vector2.down * 660f, new Vector2(1500f, 130f));
            materialVaultStatus.color = accent;
        }

        private void CreateRestrictedVault(Transform parent, Sprite sprite, Vector2 position)
        {
            RectTransform vault = CreateWorldSprite(parent, "RestrictedResourceSection", sprite,
                position, new Vector2(1500f, 1000f));
            AddObstacle(vault, new Vector2(540f, 250f));
            CreateWorldLabel(parent, "RestrictedResourceSectionLabel",
                "ЗАЩИЩЁННАЯ СЕКЦИЯ ОСОБЫХ РЕСУРСОВ\nЭНЕРГЕТИЧЕСКИЕ ЗАМКИ  ·  ДОСТУП ЗАКРЫТ",
                position + Vector2.down * 575f, new Vector2(1050f, 100f),
                new Color(0.65f, 0.7f, 0.72f, 1f), 21f);
            parent.Find("RestrictedResourceSectionLabel").SetParent(vault, true);
        }

        private RectTransform CreateCargoPlatform(Transform parent, string name, string labelText,
            Sprite sprite, Vector2 position, Color accent, int direction)
        {
            RectTransform platform = CreateWorldSprite(parent, name, sprite, position, new Vector2(1150f, 770f));
            platform.localRotation = Quaternion.Euler(0f, 0f, direction < 0 ? 0f : 180f);
            AddObstacle(platform, new Vector2(350f, 145f));
            CreateWorldLabel(parent, name + "Label", labelText, position + Vector2.up * 450f,
                new Vector2(750f, 62f), accent, 23f);
            return platform;
        }

        private void CreateInspectionStation(Transform parent, Sprite sprite, Vector2 position)
        {
            RectTransform station = CreateWorldSprite(parent, "CargoInspectionStation", sprite,
                position, new Vector2(920f, 1380f));
            AddCompoundObstacle(station, new Vector2(270f, 330f));
            CreateWorldLabel(parent, "CargoInspectionStationLabel", "СТАНЦИЯ ДОСМОТРА",
                position + Vector2.down * 760f, new Vector2(760f, 62f), Cyan, 21f);
            parent.Find("CargoInspectionStationLabel").SetParent(station, true);
        }

        private void CreateSecurityZone(Transform parent, Sprite batterySprite)
        {
            Sprite patrol = global::DownloadedResources.Load<Sprite>(PatrolSpritePath);
            Vector2[] positions = { new Vector2(-2200f, 2450f), new Vector2(2200f, 2450f) };
            for (int i = 0; i < positions.Length; i++)
            {
                Vector2 guardVisualSize = new Vector2(230f, 345f) * 1.2f;
                RectTransform guard = CreateWorldSprite(parent, "StationaryGuard_" + (i + 1), patrol,
                    positions[i], guardVisualSize);
                guard.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? -35f : 35f);
                AddObstacle(guard, new Vector2(70f, 115f));
                guard.gameObject.AddComponent<DLWStorageStationaryGuardEntity>().Configure(i,
                    guard.GetComponent<Image>(), guard.GetComponent<DLWOrbitalObstacle>());
                CreateWorldLabel(parent, "GuardLabel_" + i, "СТОРОЖЕВОЙ КОРАБЛЬ  ·  ОЖИДАНИЕ",
                    positions[i] + Vector2.down * 235f, new Vector2(560f, 42f), Green, 15f);
            }

            Vector2[] batteryPositions =
            {
                new Vector2(-5000f, 1800f), new Vector2(5000f, 1800f),
                new Vector2(-5000f, -1900f), new Vector2(5000f, -1900f)
            };
            for (int i = 0; i < batteryPositions.Length; i++)
            {
                RectTransform battery = CreateWorldSprite(parent, "SecurityBattery_" + i, batterySprite,
                    batteryPositions[i], new Vector2(330f, 495f));
                battery.localRotation = Quaternion.Euler(0f, 0f, i < 2 ? 180f : 0f);
                AddObstacle(battery, new Vector2(90f, 125f));
            }
            CreateWorldLabel(parent, "ControlledZone", "КОНТРОЛИРУЕМАЯ ЗОНА ДОСТУПА  ·  РЕЖИМ ПРЕДУПРЕЖДЕНИЯ",
                new Vector2(0f, 3150f), new Vector2(1100f, 56f), Gold, 20f);
        }

        private void CreateNavigationBeacons(Transform parent, Sprite beaconSprite)
        {
            Vector2[] positions =
            {
                new Vector2(-5350f, 2800f), new Vector2(5350f, 2800f),
                new Vector2(-5350f, -2750f), new Vector2(5350f, -2750f)
            };
            for (int i = 0; i < positions.Length; i++)
            {
                RectTransform beacon = CreateWorldSprite(parent, "NavigationBeacon_" + i, beaconSprite,
                    positions[i], new Vector2(145f, 290f));
                beacon.localRotation = Quaternion.Euler(0f, 0f, i < 2 ? 180f : 0f);
                AddObstacle(beacon, new Vector2(32f, 78f));
            }
        }

        private void BuildInteractionPrompt()
        {
            Image panel = DLWMarketUi.CreatePanel(safeAreaRoot, "StorageInteractionPrompt", Dark, Green);
            DLWMarketUi.SetAnchors(panel.rectTransform, new Vector2(0.31f, 0.055f), new Vector2(0.69f, 0.22f));
            interactionPrompt = panel.gameObject;
            TMP_Text title = DLWMarketUi.CreateText(panel.rectTransform, "Title", "ПЛАТФОРМА ПРИЁМА ГРУЗОВ",
                20f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.04f, 0.7f), new Vector2(0.96f, 0.92f));
            title.color = Green;
            interactionHint = DLWMarketUi.CreateText(panel.rectTransform, "Hint", string.Empty,
                13f, FontStyles.Normal, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(interactionHint.rectTransform, new Vector2(0.05f, 0.48f), new Vector2(0.95f, 0.7f));
            interactionHint.color = Pale;
            accessStatus = DLWMarketUi.CreateText(panel.rectTransform, "AccessStatus", string.Empty,
                12f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(accessStatus.rectTransform, new Vector2(0.05f, 0.34f), new Vector2(0.95f, 0.49f));
            openStorageButton = DLWMarketUi.CreateButton(panel.rectTransform, "OpenStorage", "ОТКРЫТЬ ХРАНИЛИЩЕ",
                new Color(0.045f, 0.16f, 0.11f, 1f), Green, OpenStorage, 17f);
            DLWMarketUi.SetAnchors(openStorageButton.image.rectTransform, new Vector2(0.24f, 0.065f), new Vector2(0.76f, 0.33f));
            DLWObjectActionRuntime.Bind(interactionPrompt, openStorageButton, safeAreaRoot, receivingPlatform,
                "ПЛАТФОРМА ПРИЁМА ГРУЗОВ", "Передача ресурсов и доступ к Имперскому хранилищу.");
            interactionPrompt.SetActive(false);

            Image vaultPanel = DLWMarketUi.CreatePanel(safeAreaRoot, "MaterialVaultInteractionPrompt", Dark, Gold);
            DLWMarketUi.SetAnchors(vaultPanel.rectTransform, new Vector2(0.31f, 0.055f), new Vector2(0.69f, 0.22f));
            materialVaultPrompt = vaultPanel.gameObject;
            TMP_Text vaultTitle = DLWMarketUi.CreateText(vaultPanel.rectTransform, "Title",
                "ХРАНИЛИЩЕ СТРОИТЕЛЬНЫХ МАТЕРИАЛОВ", 20f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(vaultTitle.rectTransform, new Vector2(0.04f, 0.68f), new Vector2(0.96f, 0.92f));
            vaultTitle.color = Gold;
            TMP_Text vaultHint = DLWMarketUi.CreateText(vaultPanel.rectTransform, "Hint",
                "Открыть общий список ресурсов и количества в мире.", 13f,
                FontStyles.Normal, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(vaultHint.rectTransform, new Vector2(0.05f, 0.47f), new Vector2(0.95f, 0.69f));
            vaultHint.color = Pale;
            materialVaultAccessStatus = DLWMarketUi.CreateText(vaultPanel.rectTransform, "AccessStatus", string.Empty,
                12f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(materialVaultAccessStatus.rectTransform, new Vector2(0.05f, 0.33f), new Vector2(0.95f, 0.48f));
            openMaterialVaultButton = DLWMarketUi.CreateButton(vaultPanel.rectTransform, "OpenMaterialVault",
                "ХРАНИЛИЩЕ", new Color(0.16f, 0.105f, 0.035f, 1f), Gold, OpenMaterialVault, 18f);
            DLWMarketUi.SetAnchors(openMaterialVaultButton.image.rectTransform,
                new Vector2(0.24f, 0.055f), new Vector2(0.76f, 0.32f));
            DLWObjectActionRuntime.Bind(materialVaultPrompt, openMaterialVaultButton, safeAreaRoot, materialVault,
                "ХРАНИЛИЩЕ СТРОИТЕЛЬНЫХ МАТЕРИАЛОВ");
            materialVaultPrompt.SetActive(false);

            Image waterPanel = DLWMarketUi.CreatePanel(safeAreaRoot, "WaterVaultInteractionPrompt", Dark, Cyan);
            DLWMarketUi.SetAnchors(waterPanel.rectTransform, new Vector2(0.31f, 0.055f), new Vector2(0.69f, 0.22f));
            waterVaultPrompt = waterPanel.gameObject;
            TMP_Text waterTitle = DLWMarketUi.CreateText(waterPanel.rectTransform, "Title",
                "ВОДНЫЙ РЕЗЕРВ И ТЕХНИЧЕСКИЕ ЖИДКОСТИ", 19f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(waterTitle.rectTransform, new Vector2(0.04f, 0.68f), new Vector2(0.96f, 0.92f));
            waterTitle.color = Cyan;
            TMP_Text waterHint = DLWMarketUi.CreateText(waterPanel.rectTransform, "Hint",
                "Ресурсы поступают из сектора 31 через телепорт ARGUS CRYO → ARGUS FERRUM.", 13f,
                FontStyles.Normal, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(waterHint.rectTransform, new Vector2(0.05f, 0.47f), new Vector2(0.95f, 0.69f));
            waterHint.color = Pale;
            waterVaultAccessStatus = DLWMarketUi.CreateText(waterPanel.rectTransform, "AccessStatus", string.Empty,
                12f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(waterVaultAccessStatus.rectTransform, new Vector2(0.05f, 0.33f), new Vector2(0.95f, 0.48f));
            openWaterVaultButton = DLWMarketUi.CreateButton(waterPanel.rectTransform, "OpenWaterVault",
                "ВОДНЫЙ РЕЗЕРВ", new Color(0.025f, 0.12f, 0.17f, 1f), Cyan, OpenWaterVault, 17f);
            DLWMarketUi.SetAnchors(openWaterVaultButton.image.rectTransform,
                new Vector2(0.24f, 0.055f), new Vector2(0.76f, 0.32f));
            DLWObjectActionRuntime.Bind(waterVaultPrompt, openWaterVaultButton, safeAreaRoot, waterReserve,
                "ВОДНЫЙ РЕЗЕРВ И ТЕХНИЧЕСКИЕ ЖИДКОСТИ");
            waterVaultPrompt.SetActive(false);

            Image fuelPanel = DLWMarketUi.CreatePanel(safeAreaRoot, "FuelVaultInteractionPrompt", Dark, Gold);
            DLWMarketUi.SetAnchors(fuelPanel.rectTransform, new Vector2(0.31f, 0.055f), new Vector2(0.69f, 0.22f));
            fuelVaultPrompt = fuelPanel.gameObject;
            TMP_Text fuelTitle = DLWMarketUi.CreateText(fuelPanel.rectTransform, "Title",
                "СТРАТЕГИЧЕСКОЕ ХРАНИЛИЩЕ ТОПЛИВА", 19f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(fuelTitle.rectTransform, new Vector2(0.04f, 0.68f), new Vector2(0.96f, 0.92f));
            fuelTitle.color = Gold;
            TMP_Text fuelHint = DLWMarketUi.CreateText(fuelPanel.rectTransform, "Hint",
                "Расходуемые топливные ячейки, произведённые в секторе 11.", 13f,
                FontStyles.Normal, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(fuelHint.rectTransform, new Vector2(0.05f, 0.47f), new Vector2(0.95f, 0.69f));
            fuelHint.color = Pale;
            fuelVaultAccessStatus = DLWMarketUi.CreateText(fuelPanel.rectTransform, "AccessStatus", string.Empty,
                12f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(fuelVaultAccessStatus.rectTransform, new Vector2(0.05f, 0.33f), new Vector2(0.95f, 0.48f));
            openFuelVaultButton = DLWMarketUi.CreateButton(fuelPanel.rectTransform, "OpenFuelVault",
                "ТОПЛИВНЫЙ РЕЗЕРВ", new Color(0.19f, 0.09f, 0.025f, 1f), Gold, OpenFuelVault, 17f);
            DLWMarketUi.SetAnchors(openFuelVaultButton.image.rectTransform,
                new Vector2(0.24f, 0.055f), new Vector2(0.76f, 0.32f));
            DLWObjectActionRuntime.Bind(fuelVaultPrompt, openFuelVaultButton, safeAreaRoot, fuelVault,
                "СТРАТЕГИЧЕСКОЕ ХРАНИЛИЩЕ ТОПЛИВА");
            fuelVaultPrompt.SetActive(false);

            Image oxygenPanel = DLWMarketUi.CreatePanel(safeAreaRoot, "OxygenVaultInteractionPrompt", Dark, Cyan);
            DLWMarketUi.SetAnchors(oxygenPanel.rectTransform, new Vector2(0.31f, 0.055f), new Vector2(0.69f, 0.22f));
            oxygenVaultPrompt = oxygenPanel.gameObject;
            TMP_Text oxygenTitle = DLWMarketUi.CreateText(oxygenPanel.rectTransform, "Title",
                "ИМПЕРСКОЕ ХРАНИЛИЩЕ КИСЛОРОДА", 19f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(oxygenTitle.rectTransform, new Vector2(0.04f, 0.68f), new Vector2(0.96f, 0.92f));
            oxygenTitle.color = Cyan;
            TMP_Text oxygenHint = DLWMarketUi.CreateText(oxygenPanel.rectTransform, "Hint",
                "Отдельный атмосферный резерв. Производство ведётся в секторе 11.", 13f,
                FontStyles.Normal, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(oxygenHint.rectTransform, new Vector2(0.05f, 0.47f), new Vector2(0.95f, 0.69f));
            oxygenHint.color = Pale;
            oxygenVaultAccessStatus = DLWMarketUi.CreateText(oxygenPanel.rectTransform, "AccessStatus", string.Empty,
                12f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(oxygenVaultAccessStatus.rectTransform,
                new Vector2(0.05f, 0.33f), new Vector2(0.95f, 0.48f));
            openOxygenVaultButton = DLWMarketUi.CreateButton(oxygenPanel.rectTransform, "OpenOxygenVault",
                "КИСЛОРОДНЫЙ РЕЗЕРВ", new Color(0.025f, 0.12f, 0.17f, 1f), Cyan, OpenOxygenVault, 17f);
            DLWMarketUi.SetAnchors(openOxygenVaultButton.image.rectTransform,
                new Vector2(0.24f, 0.055f), new Vector2(0.76f, 0.32f));
            DLWObjectActionRuntime.Bind(oxygenVaultPrompt, openOxygenVaultButton, safeAreaRoot, oxygenVault,
                "ИМПЕРСКОЕ ХРАНИЛИЩЕ КИСЛОРОДА");
            oxygenVaultPrompt.SetActive(false);

            Image agriculturalPanel = DLWMarketUi.CreatePanel(safeAreaRoot, "AgriculturalVaultInteractionPrompt", Dark, Green);
            DLWMarketUi.SetAnchors(agriculturalPanel.rectTransform, new Vector2(0.31f, 0.055f), new Vector2(0.69f, 0.22f));
            agriculturalVaultPrompt = agriculturalPanel.gameObject;
            TMP_Text agriculturalTitle = DLWMarketUi.CreateText(agriculturalPanel.rectTransform, "Title",
                "АГРАРНОЕ ХРАНИЛИЩЕ", 20f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(agriculturalTitle.rectTransform, new Vector2(0.04f, 0.68f), new Vector2(0.96f, 0.92f));
            agriculturalTitle.color = Green;
            TMP_Text agriculturalHint = DLWMarketUi.CreateText(agriculturalPanel.rectTransform, "Hint",
                "Готовая продукция Аграрной зоны №33.", 13f, FontStyles.Normal, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(agriculturalHint.rectTransform, new Vector2(0.05f, 0.47f), new Vector2(0.95f, 0.69f));
            agriculturalHint.color = Pale;
            agriculturalVaultAccessStatus = DLWMarketUi.CreateText(agriculturalPanel.rectTransform, "AccessStatus",
                string.Empty, 12f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(agriculturalVaultAccessStatus.rectTransform,
                new Vector2(0.05f, 0.33f), new Vector2(0.95f, 0.48f));
            openAgriculturalVaultButton = DLWMarketUi.CreateButton(agriculturalPanel.rectTransform,
                "OpenAgriculturalVault", "РАСТИТЕЛЬНЫЙ РЕЗЕРВ", new Color(0.045f, 0.16f, 0.11f, 1f), Green,
                OpenAgriculturalVault, 18f);
            DLWMarketUi.SetAnchors(openAgriculturalVaultButton.image.rectTransform,
                new Vector2(0.24f, 0.055f), new Vector2(0.76f, 0.32f));
            DLWObjectActionRuntime.Bind(agriculturalVaultPrompt, openAgriculturalVaultButton, safeAreaRoot, agriculturalVault,
                "АГРАРНОЕ ХРАНИЛИЩЕ");
            agriculturalVaultPrompt.SetActive(false);
        }

        private void OpenStorage()
        {
            storageWindow?.Open();
            if (interactionPrompt != null)
                interactionPrompt.SetActive(false);
            if (materialVaultPrompt != null)
                materialVaultPrompt.SetActive(false);
            if (waterVaultPrompt != null)
                waterVaultPrompt.SetActive(false);
            if (fuelVaultPrompt != null)
                fuelVaultPrompt.SetActive(false);
            if (oxygenVaultPrompt != null)
                oxygenVaultPrompt.SetActive(false);
            if (agriculturalVaultPrompt != null)
                agriculturalVaultPrompt.SetActive(false);
        }

        private void OpenMaterialVault()
        {
            materialVaultWindow?.Open();
            if (interactionPrompt != null)
                interactionPrompt.SetActive(false);
            if (materialVaultPrompt != null)
                materialVaultPrompt.SetActive(false);
            if (waterVaultPrompt != null)
                waterVaultPrompt.SetActive(false);
            if (fuelVaultPrompt != null)
                fuelVaultPrompt.SetActive(false);
            if (oxygenVaultPrompt != null)
                oxygenVaultPrompt.SetActive(false);
            if (agriculturalVaultPrompt != null)
                agriculturalVaultPrompt.SetActive(false);
        }

        private void OpenWaterVault()
        {
            waterVaultWindow?.Open();
            if (interactionPrompt != null)
                interactionPrompt.SetActive(false);
            if (materialVaultPrompt != null)
                materialVaultPrompt.SetActive(false);
            if (waterVaultPrompt != null)
                waterVaultPrompt.SetActive(false);
            if (fuelVaultPrompt != null)
                fuelVaultPrompt.SetActive(false);
            if (oxygenVaultPrompt != null)
                oxygenVaultPrompt.SetActive(false);
            if (agriculturalVaultPrompt != null)
                agriculturalVaultPrompt.SetActive(false);
        }

        private void OpenFuelVault()
        {
            fuelVaultWindow?.Open();
            if (interactionPrompt != null)
                interactionPrompt.SetActive(false);
            if (materialVaultPrompt != null)
                materialVaultPrompt.SetActive(false);
            if (waterVaultPrompt != null)
                waterVaultPrompt.SetActive(false);
            if (fuelVaultPrompt != null)
                fuelVaultPrompt.SetActive(false);
            if (oxygenVaultPrompt != null)
                oxygenVaultPrompt.SetActive(false);
            if (agriculturalVaultPrompt != null)
                agriculturalVaultPrompt.SetActive(false);
        }

        private void OpenOxygenVault()
        {
            oxygenVaultWindow?.Open();
            if (interactionPrompt != null) interactionPrompt.SetActive(false);
            if (materialVaultPrompt != null) materialVaultPrompt.SetActive(false);
            if (waterVaultPrompt != null) waterVaultPrompt.SetActive(false);
            if (fuelVaultPrompt != null) fuelVaultPrompt.SetActive(false);
            if (oxygenVaultPrompt != null) oxygenVaultPrompt.SetActive(false);
            if (agriculturalVaultPrompt != null) agriculturalVaultPrompt.SetActive(false);
        }

        private void OpenAgriculturalVault()
        {
            agriculturalVaultWindow?.Open();
            if (interactionPrompt != null)
                interactionPrompt.SetActive(false);
            if (materialVaultPrompt != null)
                materialVaultPrompt.SetActive(false);
            if (waterVaultPrompt != null)
                waterVaultPrompt.SetActive(false);
            if (fuelVaultPrompt != null)
                fuelVaultPrompt.SetActive(false);
            if (oxygenVaultPrompt != null)
                oxygenVaultPrompt.SetActive(false);
            if (agriculturalVaultPrompt != null)
                agriculturalVaultPrompt.SetActive(false);
        }

        private void RefreshInteractionPrompt()
        {
            bool anyWindowOpen = (storageWindow != null && storageWindow.IsOpen) ||
                (materialVaultWindow != null && materialVaultWindow.IsOpen) ||
                (agriculturalVaultWindow != null && agriculturalVaultWindow.IsOpen) ||
                (waterVaultWindow != null && waterVaultWindow.IsOpen) ||
                (fuelVaultWindow != null && fuelVaultWindow.IsOpen) ||
                (oxygenVaultWindow != null && oxygenVaultWindow.IsOpen);
            if (interactionPrompt == null || materialVaultPrompt == null || agriculturalVaultPrompt == null ||
                waterVaultPrompt == null || fuelVaultPrompt == null || oxygenVaultPrompt == null ||
                player == null || receivingPlatform == null || materialVault == null || agriculturalVault == null ||
                waterReserve == null || fuelVault == null || oxygenVault == null ||
                storageWindow == null || materialVaultWindow == null || agriculturalVaultWindow == null ||
                waterVaultWindow == null || fuelVaultWindow == null || oxygenVaultWindow == null || anyWindowOpen)
            {
                if (interactionPrompt != null)
                    interactionPrompt.SetActive(false);
                if (materialVaultPrompt != null)
                    materialVaultPrompt.SetActive(false);
                if (waterVaultPrompt != null)
                    waterVaultPrompt.SetActive(false);
                if (fuelVaultPrompt != null)
                    fuelVaultPrompt.SetActive(false);
                if (oxygenVaultPrompt != null)
                    oxygenVaultPrompt.SetActive(false);
                if (agriculturalVaultPrompt != null)
                    agriculturalVaultPrompt.SetActive(false);
                return;
            }
            RectTransform capsule = player.transform as RectTransform;
            bool agriculturalVisible = capsule != null &&
                Vector2.Distance(capsule.anchoredPosition, agriculturalVault.anchoredPosition) <= 720f;
            bool oxygenVisible = !agriculturalVisible && capsule != null &&
                Vector2.Distance(capsule.anchoredPosition, oxygenVault.anchoredPosition) <= 720f;
            bool fuelVisible = !agriculturalVisible && !oxygenVisible && capsule != null &&
                Vector2.Distance(capsule.anchoredPosition, fuelVault.anchoredPosition) <= 720f;
            bool waterVisible = !agriculturalVisible && !oxygenVisible && !fuelVisible && capsule != null &&
                Vector2.Distance(capsule.anchoredPosition, waterReserve.anchoredPosition) <= 720f;
            bool vaultVisible = !agriculturalVisible && !oxygenVisible && !fuelVisible && !waterVisible && capsule != null &&
                Vector2.Distance(capsule.anchoredPosition, materialVault.anchoredPosition) <= 720f;
            bool receivingVisible = !agriculturalVisible && !oxygenVisible && !fuelVisible && !waterVisible &&
                !vaultVisible && capsule != null &&
                Vector2.Distance(capsule.anchoredPosition, receivingPlatform.anchoredPosition) <= 520f;
            agriculturalVaultPrompt.SetActive(agriculturalVisible);
            oxygenVaultPrompt.SetActive(oxygenVisible);
            fuelVaultPrompt.SetActive(fuelVisible);
            waterVaultPrompt.SetActive(waterVisible);
            materialVaultPrompt.SetActive(vaultVisible);
            interactionPrompt.SetActive(receivingVisible);
            if (!agriculturalVisible && !oxygenVisible && !fuelVisible && !waterVisible && !vaultVisible && !receivingVisible)
                return;
            DLWStorageAccessDecision access = storageService.GeneralAccess;
            if (agriculturalVisible)
            {
                // Реестр запасов доступен для просмотра всем прибывшим; допуск ограничивает
                // операции с личным складом, но не должен скрывать информационную страницу.
                agriculturalVaultAccessStatus.text = access.IsAllowed
                    ? "РЕЕСТР ЗАПАСОВ ДОСТУПЕН"
                    : "ТОЛЬКО ПРОСМОТР · " + access.Status;
                agriculturalVaultAccessStatus.color = access.IsAllowed ? Green : Gold;
                openAgriculturalVaultButton.interactable = true;
            }
            else if (oxygenVisible)
            {
                oxygenVaultAccessStatus.text = access.IsAllowed ? "АТМОСФЕРНЫЙ РЕЗЕРВ ДОСТУПЕН" : access.Status;
                oxygenVaultAccessStatus.color = access.IsAllowed ? Cyan : new Color(1f, 0.38f, 0.26f, 1f);
                openOxygenVaultButton.interactable = access.IsAllowed;
            }
            else if (fuelVisible)
            {
                fuelVaultAccessStatus.text = access.IsAllowed ? "СТРАТЕГИЧЕСКИЙ РЕЗЕРВ ДОСТУПЕН" : access.Status;
                fuelVaultAccessStatus.color = access.IsAllowed ? Gold : new Color(1f, 0.38f, 0.26f, 1f);
                openFuelVaultButton.interactable = access.IsAllowed;
            }
            else if (waterVisible)
            {
                waterVaultAccessStatus.text = access.Status;
                waterVaultAccessStatus.color = access.IsAllowed ? Cyan : new Color(1f, 0.38f, 0.26f, 1f);
                openWaterVaultButton.interactable = access.IsAllowed;
            }
            else if (vaultVisible)
            {
                materialVaultAccessStatus.text = access.Status;
                materialVaultAccessStatus.color = access.IsAllowed ? Green : new Color(1f, 0.38f, 0.26f, 1f);
                openMaterialVaultButton.interactable = access.IsAllowed;
            }
            else
            {
                interactionHint.text = "Капсула удержит текущую позицию; грузовые NPC продолжат движение.";
                accessStatus.text = access.Status;
                accessStatus.color = access.IsAllowed ? Green : new Color(1f, 0.38f, 0.26f, 1f);
                openStorageButton.interactable = access.IsAllowed;
            }
        }

        private void RefreshHeader()
        {
            if (storageService == null)
                return;
            if (cargoStatus != null)
                cargoStatus.text = "ГРУЗ  ·  ВЕС " + storageService.CapsuleCargo.CurrentWeight + "/" + DLWSalvageInventoryState.MaximumWeight;
            if (storageStatus != null)
                storageStatus.text = "ЛИЧНЫЙ СКЛАД  ·  " + storageService.PersonalStorage.OccupiedSlots + "/" +
                    storageService.PersonalStorage.maximumSlots + " СЛОТОВ  ·  " + storageService.PersonalStorage.OccupiedWeight + "/" +
                    storageService.PersonalStorage.maximumWeight + " ВЕСА";
        }

        private void RefreshMaterialVault()
        {
            if (storageService == null || materialVaultStatus == null)
                return;
            DLWStorageCompartmentState vault = storageService.ImperialReserve;
            bool online = DLWOnlineImperialStorageRuntime.IsFresh;
            int stone = online ? DLWOnlineImperialStorageRuntime.ConstructionStone :
                vault.GetAmount(DLWSalvageInventoryState.ConstructionStoneResourceId);
            int metal = online ? DLWOnlineImperialStorageRuntime.MetalConcentrate :
                vault.GetAmount(DLWSalvageInventoryState.MetalConcentrateResourceId);
            int mineral = online ? DLWOnlineImperialStorageRuntime.MineralConcentrate :
                vault.GetAmount(DLWSalvageInventoryState.MineralConcentrateResourceId);
            int neodymium = online ? DLWOnlineImperialStorageRuntime.NeodymiumConcentrate :
                vault.GetAmount(DLWSalvageInventoryState.NeodymiumConcentrateResourceId);
            materialVaultStatus.text = "ХРАНИЛИЩЕ СТРОИТЕЛЬНЫХ МАТЕРИАЛОВ  ·  " +
                (online ? "МИР" : "ЛОКАЛЬНЫЙ КЭШ") + "\n" +
                "СТРОИТЕЛЬНЫЙ КАМЕНЬ " + stone +
                "  ·  МЕТАЛЛИЧЕСКИЙ КОНЦЕНТРАТ " + metal +
                "  ·  МИНЕРАЛЬНЫЙ КОНЦЕНТРАТ " + mineral +
                "\nМОНОПОЛИЯ СОЛАРИС · НЕОДИМОВЫЙ КОНЦЕНТРАТ Nd " + neodymium +
                (DLWOnlineConstructionMaterialsStorageRuntime.HasServerState
                    ? "\nВАКУУМНЫЙ ГЕОЦЕМЕНТ " +
                      DLWOnlineConstructionMaterialsStorageRuntime.VacuumGeocement.ToString("N0") + "/" +
                      DLWOnlineConstructionMaterialsStorageRuntime.GeocementCapacity.ToString("N0") +
                      "  ·  ИМПЕРСКИЙ ФЕРРОКРИТ " +
                      DLWOnlineConstructionMaterialsStorageRuntime.ImperialFerrocrete.ToString("N0") + "/" +
                      DLWOnlineConstructionMaterialsStorageRuntime.FerrocreteCapacity.ToString("N0")
                    : "");
        }

        private void RefreshAgriculturalVault()
        {
            if (storageService == null || agriculturalVaultStatus == null)
                return;
            DLWStorageCompartmentState reserve = storageService.AgriculturalReserve;
            bool online = DLWOnlineImperialStorageRuntime.IsAgriculturalFresh;
            int food = online ? DLWOnlineImperialStorageRuntime.Food :
                reserve.GetAmount(DLWSalvageInventoryState.FoodResourceId);
            int medicine = online ? DLWOnlineImperialStorageRuntime.MedicinalConcentrate :
                reserve.GetAmount(DLWSalvageInventoryState.MedicinalConcentrateResourceId);
            int fiber = online ? DLWOnlineImperialStorageRuntime.PlantFiber :
                reserve.GetAmount(DLWSalvageInventoryState.PlantFiberResourceId);
            agriculturalVaultStatus.text = "АГРАРНОЕ ХРАНИЛИЩЕ · ПОСТАВКИ ИЗ №33 · " +
                (online ? "ЖИВОЙ МИР" : "ЛОКАЛЬНЫЙ КЭШ") + "\n" +
                "ПРОДОВОЛЬСТВИЕ " + food +
                "  ·  ЛЕКАРСТВЕННЫЙ КОНЦЕНТРАТ " + medicine +
                "  ·  РАСТИТЕЛЬНОЕ ВОЛОКНО " + fiber;
        }

        private void RefreshWaterVault()
        {
            if (storageService == null || waterVaultStatus == null)
                return;
            DLWStorageCompartmentState reserve = storageService.WaterReserve;
            int water = reserve.GetAmount(DLWSalvageInventoryState.PurifiedTechnicalWaterResourceId);
            int ammonia = reserve.GetAmount(DLWSalvageInventoryState.AmmoniaRefrigerantResourceId);
            waterVaultStatus.text = "ВОДНЫЙ РЕЗЕРВ И ТЕХНИЧЕСКИЕ ЖИДКОСТИ\n" +
                "ТЕХНИЧЕСКАЯ ВОДА " + water +
                "  ·  АММИАЧНЫЙ ХЛАДАГЕНТ " + ammonia;
        }

        private void RefreshFuelVault()
        {
            if (storageService == null || fuelVaultStatus == null)
                return;
            int fuel = storageService.WaterReserve.GetAmount(DLWSalvageInventoryState.FuelGasConcentrateResourceId);
            fuelVaultStatus.text = "СТРАТЕГИЧЕСКОЕ ХРАНИЛИЩЕ ТОПЛИВА\n" +
                "РАСХОДУЕМЫЕ ТОПЛИВНЫЕ ЯЧЕЙКИ  ·  " + fuel.ToString("N0") + " ЕД.";
        }

        private void RefreshOxygenVault()
        {
            if (storageService == null || oxygenVaultStatus == null)
                return;
            bool online = DLWOnlineImperialStorageRuntime.IsOxygenFresh;
            int oxygen = online ? DLWOnlineImperialStorageRuntime.CompressedOxygen :
                storageService.OxygenReserve.GetAmount(DLWSalvageInventoryState.CompressedOxygenResourceId);
            oxygenVaultStatus.text = "ИМПЕРСКОЕ ХРАНИЛИЩЕ КИСЛОРОДА  ·  " +
                (online ? "ЖИВОЙ МИР" : "ЛОКАЛЬНЫЙ КЭШ") + "\n" +
                "СЖАТЫЙ КИСЛОРОД  ·  " + oxygen.ToString("N0") + " ЕД.  ·  БЕЗ ЛИМИТА";
        }

        private void RefreshRationVault()
        {
            if (rationVaultStatus == null) return;
            bool online = DLWOnlineImperialStorageRuntime.IsRationFresh;
            int rations = online ? DLWOnlineImperialStorageRuntime.ExpeditionRations : 0;
            rationVaultStatus.text = "СТРАТЕГИЧЕСКОЕ ХРАНИЛИЩЕ ПИЩЕВЫХ ПАЙКОВ  ·  " +
                (online ? "ЖИВОЙ МИР" : "ОЖИДАНИЕ СЕРВЕРА") + "\n" +
                "ГОТОВЫЕ ПОРЦИИ ЕДЫ И ВОДЫ  ·  " + rations.ToString("N0") + " ЕД.  ·  БЕЗ ЛИМИТА";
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

        private static RectTransform CreateWorldSprite(Transform parent, string name, Sprite sprite,
            Vector2 position, Vector2 size)
        {
            Image image = DLWMarketUi.CreateImage(parent, name, Color.white);
            Center(image.rectTransform, position, size);
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image.rectTransform;
        }

        private static void CreateWorldLabel(Transform parent, string name, string value, Vector2 position,
            Vector2 size, Color color, float fontSize)
        {
            TMP_Text text = DLWMarketUi.CreateText(parent, name, value, fontSize, FontStyles.Bold, TextAlignmentOptions.Center);
            Center(text.rectTransform, position, size);
            text.color = color;
        }

        private static void AddObstacle(RectTransform rect, Vector2 halfSize)
        {
            rect.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, halfSize);
        }

        private static void AddCompoundObstacle(RectTransform rect, Vector2 halfSize)
        {
            // Custom orbital collision resolves in the direct world-root coordinate space.
            // A single conservative ellipse remains correct while this RectTransform drifts or rotates.
            rect.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, halfSize);
        }

        private static void Center(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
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
}
