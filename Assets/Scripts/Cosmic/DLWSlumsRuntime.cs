using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWWorldBounds : MonoBehaviour
    {
        internal Vector2 HalfSize { get; private set; } = new Vector2(6000f, 3400f);

        internal void Configure(Vector2 halfSize)
        {
            HalfSize = new Vector2(Mathf.Max(6000f, halfSize.x), Mathf.Max(3400f, halfSize.y));
        }
    }

    internal static class DLWOrbitalSceneLayout
    {
        internal const string SpaceBackgroundResourcePath = "DynastyLegacy/dlw_orbital_space_background_v3";
        internal const string SeamlessSpaceBackgroundResourcePath = "DynastyLegacy/dlw_sector31_space_seamless_4k_v1";
        internal const string StandardTransitGateMapResourcePath = "DynastyLegacy/UI/MapIcons/dlw_three_section_gate_v10";
        internal const string EngineeringLocalTransitPlatformResourcePath =
            "DynastyLegacy/dlw_engineering_local_transit_platform_v1";
        internal static readonly Vector2 WorldHalfSize = new Vector2(6000f, 3400f);
        internal static readonly Vector2 PlayerTravelHalfSize = new Vector2(5880f, 3280f);

        internal static Vector2 ResolveWorldHalfSize(RectTransform worldRoot)
        {
            DLWWorldBounds bounds = worldRoot != null ? worldRoot.GetComponent<DLWWorldBounds>() : null;
            return bounds != null ? bounds.HalfSize : WorldHalfSize;
        }

        internal static void ConfigureWorldHalfSize(RectTransform worldRoot, Vector2 halfSize)
        {
            if (worldRoot == null)
                return;
            DLWWorldBounds bounds = worldRoot.GetComponent<DLWWorldBounds>();
            if (bounds == null)
                bounds = worldRoot.gameObject.AddComponent<DLWWorldBounds>();
            bounds.Configure(halfSize);
            RectTransform background = worldRoot.Find("OrbitalWorldBackground") as RectTransform;
            if (background != null)
                background.sizeDelta = bounds.HalfSize * 2f;
        }

        internal static void ApplySharedBackground(Image backdrop)
        {
            if (backdrop == null)
                return;
            backdrop.sprite = global::DownloadedResources.Load<Sprite>(SpaceBackgroundResourcePath);
            backdrop.color = Color.white;
            backdrop.preserveAspect = false;
            backdrop.raycastTarget = false;
        }

        internal static RectTransform CreateWorldObjectsRoot(RectTransform canvasRoot, RectTransform safeAreaRoot)
        {
            RectTransform worldRoot = new GameObject("WorldObjects", typeof(RectTransform)).GetComponent<RectTransform>();
            worldRoot.SetParent(canvasRoot, false);
            worldRoot.anchorMin = Vector2.zero;
            worldRoot.anchorMax = Vector2.one;
            worldRoot.offsetMin = Vector2.zero;
            worldRoot.offsetMax = Vector2.zero;
            if (safeAreaRoot != null)
                worldRoot.SetSiblingIndex(safeAreaRoot.GetSiblingIndex());
            CreateWorldBackground(worldRoot);
            return worldRoot;
        }

        internal static void CreateWorldBackground(RectTransform worldRoot)
        {
            if (worldRoot == null || worldRoot.Find("OrbitalWorldBackground") != null)
                return;

            Texture2D source = global::DownloadedResources.Load<Texture2D>(SeamlessSpaceBackgroundResourcePath);
            if (source == null)
            {
                Sprite fallback = global::DownloadedResources.Load<Sprite>(SpaceBackgroundResourcePath);
                source = fallback != null ? fallback.texture : null;
            }
            if (source == null)
            {
                Debug.LogError("[DynastyLegacy] Orbital background is missing: " + SpaceBackgroundResourcePath);
                return;
            }

            GameObject backgroundObject = new GameObject("OrbitalWorldBackground", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            RectTransform backgroundRect = backgroundObject.GetComponent<RectTransform>();
            backgroundRect.SetParent(worldRoot, false);
            backgroundRect.anchorMin = new Vector2(0.5f, 0.5f);
            backgroundRect.anchorMax = new Vector2(0.5f, 0.5f);
            backgroundRect.pivot = new Vector2(0.5f, 0.5f);
            backgroundRect.anchoredPosition = Vector2.zero;
            backgroundRect.sizeDelta = WorldHalfSize * 2f;
            backgroundRect.SetAsFirstSibling();

            RawImage background = backgroundObject.GetComponent<RawImage>();
            background.texture = source;
            background.uvRect = new Rect(0f, 0f, 1f, 1f);
            background.color = Color.white;
            background.raycastTarget = false;
        }

        internal static void InstallNavigation(RectTransform worldRoot, RectTransform safeAreaRoot)
        {
            if (worldRoot == null || safeAreaRoot == null)
                return;

            Button[] routes = worldRoot.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < routes.Length; i++)
            {
                if (routes[i].GetComponent<DLWFloatingObjectMotion>() == null)
                    routes[i].gameObject.AddComponent<DLWFloatingObjectMotion>().Configure(4f + i % 3 * 1.5f, 0.34f + i % 4 * 0.035f, i * 0.83f);
            }

            if (worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true) == null)
                DLWPlayerCapsuleController.Create(worldRoot);
            if (worldRoot.GetComponent<DLWOrbitalZoomController>() == null)
                DLWOrbitalZoomController.Create(worldRoot, safeAreaRoot);
        }

    }

    [DisallowMultipleComponent]
    internal sealed class DLWSlumsBootstrap : MonoBehaviour
    {
        private const string SceneName = "DLW_Slums";

        // Legacy bootstrap retained for compatibility; colony content is installed in sector 34.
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
            if (scene.name != SceneName || FindAnyObjectByType<DLWSlumsBootstrap>(FindObjectsInactive.Include) != null)
                return;

            GameObject root = new GameObject("DLW_SlumsRuntime");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<DLWSlumsBootstrap>().Initialize();
        }

        private void Initialize()
        {
            SceneOrientationPolicy.ApplyLandscapeOnly();
            if (EventSystem.current == null && FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            gameObject.AddComponent<DLWSlumsController>();
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWSlumsController : MonoBehaviour
    {
        private const string BackgroundResourcePath = DLWOrbitalSceneLayout.SpaceBackgroundResourcePath;
        private const string Hive01ResourcePath = "DynastyLegacy/MobileRaster/SlumsHive01/dlw_slums_hive_01_sector_palette_art4_v01";
        private const string Hive02ResourcePath = "DynastyLegacy/dlw_slums_hive_02_manual_v38";
        private const string Hive02OriginalResourcePath = "DynastyLegacy/dlw_slums_hive_02_top_v2";
        private const string Hive03ResourcePath = "DynastyLegacy/dlw_slums_hive_03_manual_v32";
        private const string Hive03OriginalResourcePath = "DynastyLegacy/dlw_slums_hive_03_top_v2";
        private const float TransitOpenDistance = 235f;
        private const float TransitCloseDistance = 310f;
        private const float GrandGateOpenDistance = 720f;
        private const float GrandGateCloseDistance = 840f;
        private static readonly Color Amber = new Color(1f, 0.63f, 0.18f, 1f);
        private static readonly Color Cyan = new Color(0.2f, 0.88f, 1f, 1f);
        private static readonly Color Shadow = new Color(0.78f, 0.2f, 0.24f, 1f);

        private readonly List<TransitDestination> transitDestinations = new List<TransitDestination>(4);
        private readonly List<RectTransform> hiveRoots = new List<RectTransform>(3);
        private RectTransform safeAreaRoot;
        private RectTransform worldObjectsRoot;
        private RectTransform playerCapsule;
        private DLWPlayerCapsuleController capsuleController;
        private GameObject transitPrompt;
        private TMP_Text transitPromptKicker;
        private TMP_Text transitPromptTitle;
        private TMP_Text transitPromptDescription;
        private TMP_Text transitPromptAccessStatus;
        private Button transitPromptConfirm;
        private TransitDestination activeTransit;
        private TransitDestination globalNavigationTransit;
        private bool globalNavigationStarted;
        private bool globalTransitRequested;
        private int globalNavigationRevision = -1;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;

        private sealed class TransitDestination
        {
            internal RectTransform Ring;
            internal DLWTransitRingVisual Visual;
            internal string SceneName;
            internal string EntryNodeId;
            internal string Kicker;
            internal string Title;
            internal string Description;
            internal DLWTransitAccessDecision AccessDecision;
            internal bool IsGrandGate;
            internal DLWGateInfrastructureDamageable Damageable;
        }

        private readonly struct HiveCollisionShape
        {
            internal readonly Vector2 Offset;
            internal readonly Vector2 HalfSize;

            internal HiveCollisionShape(Vector2 offset, Vector2 halfSize)
            {
                Offset = offset;
                HalfSize = halfSize;
            }
        }

        private void Awake()
        {
            BuildLocation();
            ApplySafeArea(true);
        }

        private void Update()
        {
            if (lastSafeArea != Screen.safeArea || lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height)
                ApplySafeArea(false);
            UpdateTransitProximity();
            UpdateGlobalNavigation();
        }

        private void BuildLocation()
        {
            GameObject canvasObject = new GameObject("DLWSlumsCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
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
            Image backdrop = CreateImage(canvasRect, "SlumsBackdrop", Color.white);
            backdrop.sprite = global::DownloadedResources.Load<Sprite>(BackgroundResourcePath);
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
            BuildWorldObjects();
            DLWPlayerCapsuleController capsule = DLWPlayerCapsuleController.Create(worldObjectsRoot);
            capsuleController = capsule;
            playerCapsule = capsule != null ? capsule.transform as RectTransform : null;
            ApplyArrivalSpawn(capsule);
            DLWSalvageInventoryState salvageInventory = DLWSalvageInventoryState.Load();
            DLWSalvageInventoryHud inventoryHud = DLWSalvageInventoryHud.Create(safeAreaRoot, salvageInventory);
            DLWSalvageDebrisField.Create(worldObjectsRoot, playerCapsule, salvageInventory, inventoryHud, safeAreaRoot);
            DLWHiveShelterSystem.Create(worldObjectsRoot, safeAreaRoot, capsule, hiveRoots, salvageInventory, inventoryHud);
            DLWOrbitalZoomController.Create(worldObjectsRoot, safeAreaRoot);
            BuildIntroduction();
            BuildTransitPrompt();
        }

        private void BuildHeader()
        {
            TMP_Text title = CreateText(safeAreaRoot, "Title", "ТРУЩОБЫ  ·  ВНЕШНЯЯ КОЛОНИЯ 19", 21f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(title.rectTransform, new Vector2(0.31f, 0.94f), new Vector2(0.69f, 0.985f));
            title.color = new Color(0.94f, 0.91f, 0.84f, 1f);
        }

        private void BuildWorldObjects()
        {
            BuildColonyHives(worldObjectsRoot, hiveRoots);

            CreateTransitRing("ShadowSectorTransit", new Vector2(-5900f, 80f), false, true, Shadow,
                "34  ·  СЕКТОР ТЕНЕЙ", "ВНЕШНИЕ ТЕНЕВЫЕ МАРШРУТЫ", "СЕКТОР ТЕНЕЙ · №34",
                "Скрытый внешний сектор с нелегальными маршрутами. Гильдия шпионов находится внутри него как отдельная станция.", "DLW_ShadowsQuarter", "34", 0.8f);
            CreateTransitRing("ImperialGateTransit", new Vector2(0f, 3050f), true, false, Cyan,
                DynastyOrbitCatalog.MainGateDisplayName, "ГЛАВНЫЙ ЗАЩИТНЫЙ ПЕРИМЕТР ИМПЕРИИ", DynastyOrbitCatalog.MainGateDisplayName,
                "Контролируемый проход через защитное кольцо к внутренним секторам и Имперской Цитадели.", DynastyDistrictCatalog.GateScene, DynastyOrbitCatalog.MainGateEntryId, 2.1f);
            BuildImperialAccessCorridor();
            CreateTransitRing("PlanetarySpaceportTransit", new Vector2(5900f, 80f), false, false, Amber,
                "20  ·  СТОЛИЧНЫЙ КОСМОПОРТ", "ВНЕШНИЙ ТРАНСПОРТНЫЙ УЗЕЛ", "СТОЛИЧНЫЙ КОСМОПОРТ · №20",
                "Контролируемая точка вылета: отсюда капсулы и челноки выходят из центральных секторов к внешним маршрутам.", DynastyDistrictCatalog.PlanetarySpaceportScene, "20", 3.6f);
            CreateTransitRing("WastelandTransit", new Vector2(0f, -3050f), true, false,
                new Color(0.42f, 0.64f, 0.72f, 1f), "ПУСТОШЬ", "ЗА ПРЕДЕЛАМИ ИМПЕРСКОЙ КАРТЫ", "ПУСТОШЬ",
                "Постоянный внешний online-сектор. Здесь силы Коррозии атакуют корабли игроков, а уничтоженное судно теряется безвозвратно.",
                DynastyDistrictCatalog.WastelandScene, DynastyDistrictCatalog.WastelandEntryId, 4.4f);
        }

        // Same hive names/order and PlayerPrefs inventory keys preserve existing shelters.
        internal static void InstallColony(RectTransform world, RectTransform safeArea, DLWPlayerCapsuleController capsule)
        {
            List<RectTransform> hives = new List<RectTransform>(3);
            BuildColonyHives(world, hives);
            DLWSalvageInventoryState inventory = DLWSalvageInventoryState.Load();
            DLWSalvageInventoryHud hud = DLWSalvageInventoryHud.Create(safeArea, inventory);
            DLWSalvageDebrisField.Create(world, capsule != null ? capsule.transform as RectTransform : null, inventory, hud, safeArea);
            DLWHiveShelterSystem.Create(world, safeArea, capsule, hives, inventory, hud);
        }

        private static void BuildColonyHives(RectTransform worldObjectsRoot, List<RectTransform> hiveRoots)
        {
            CreateHive(worldObjectsRoot, hiveRoots, "SlumsHive01", Hive01ResourcePath, new Vector2(-3500f, 1800f), new Vector2(980f, 955f),
                "УЛЕЙ I  ·  ЖИЛОЙ МАССИВ", 0.4f,
                new HiveCollisionShape(new Vector2(-180f, 10f), new Vector2(270f, 300f)),
                new HiveCollisionShape(new Vector2(150f, 80f), new Vector2(285f, 330f)),
                new HiveCollisionShape(new Vector2(40f, -260f), new Vector2(260f, 220f)));
            CreateHive(worldObjectsRoot, hiveRoots, "SlumsHive02", Hive02ResourcePath, new Vector2(0f, 1800f), new Vector2(1280f, 855f),
                "УЛЕЙ II  ·  СЦЕПЛЕННЫЕ КОРПУСА", 1.8f,
                new HiveCollisionShape(new Vector2(-350f, 0f), new Vector2(300f, 260f)),
                new HiveCollisionShape(new Vector2(0f, 30f), new Vector2(330f, 290f)),
                new HiveCollisionShape(new Vector2(360f, -20f), new Vector2(300f, 250f)));
            CreateHive(worldObjectsRoot, hiveRoots, "SlumsHive03", Hive03ResourcePath, new Vector2(3500f, 1800f), new Vector2(760f, 1140f),
                "УЛЕЙ III  ·  ВЕРТИКАЛЬНЫЙ БЛОК", 3.1f,
                new HiveCollisionShape(new Vector2(0f, 330f), new Vector2(280f, 270f)),
                new HiveCollisionShape(new Vector2(-20f, 0f), new Vector2(300f, 310f)),
                new HiveCollisionShape(new Vector2(20f, -350f), new Vector2(255f, 290f)));

        }

        private static void CreateHive(RectTransform worldObjectsRoot, List<RectTransform> hiveRoots, string name, string resourcePath, Vector2 position, Vector2 size, string labelValue, float phase,
            params HiveCollisionShape[] collisionShapes)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(resourcePath);
            if (sprite == null && name == "SlumsHive02")
                sprite = global::DownloadedResources.Load<Sprite>(Hive02OriginalResourcePath);
            if (sprite == null && name == "SlumsHive03")
                sprite = global::DownloadedResources.Load<Sprite>(Hive03OriginalResourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Slums hive sprite is missing: " + resourcePath);
                return;
            }

            RectTransform hive = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            hive.SetParent(worldObjectsRoot, false);
            hive.anchorMin = new Vector2(0.5f, 0.5f);
            hive.anchorMax = new Vector2(0.5f, 0.5f);
            hive.pivot = new Vector2(0.5f, 0.5f);
            hive.anchoredPosition = position;
            hive.sizeDelta = size;
            hiveRoots.Add(hive);
            if (name == "SlumsHive01") hive.gameObject.AddComponent<DLWFirstHiveQuestContour>();

            Image body = CreateImage(hive, "HiveBody", Color.white);
            body.sprite = sprite;
            body.preserveAspect = true;
            body.raycastTarget = false;
            Stretch(body.rectTransform);

            TMP_Text label = CreateText(worldObjectsRoot, name + "Label", labelValue, 15f, FontStyles.Bold, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            label.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            label.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            label.rectTransform.sizeDelta = new Vector2(Mathf.Max(520f, size.x), 36f);
            label.color = new Color(0.94f, 0.58f, 0.24f, 0.86f);
            label.gameObject.AddComponent<DLWHiveLabelFollower>().Configure(hive, new Vector2(0f, -size.y * 0.5f - 34f));

            for (int i = 0; i < collisionShapes.Length; i++)
            {
                DLWOrbitalObstacle obstacle = hive.gameObject.AddComponent<DLWOrbitalObstacle>();
                obstacle.Configure(collisionShapes[i].Offset, collisionShapes[i].HalfSize);
            }

            DLWHiveHorizontalMotion motion = hive.gameObject.AddComponent<DLWHiveHorizontalMotion>();
            if (name == "SlumsHive01")
                motion.Configure(600f, 8f, 0.7f, phase, true);
            else if (name == "SlumsHive02")
                motion.Configure(600f, 6.5f, 0.08f, phase, false);
            else
                motion.Configure(600f, 5.5f, 0.06f, phase, false);
        }

        private void BuildIntroduction()
        {
            TMP_Text caption = CreateText(safeAreaRoot, "LocationCaption", "ОРБИТАЛЬНАЯ КОЛОНИЯ ИЗ СТАРЫХ КОРАБЛЕЙ И ЖИЛЫХ МОДУЛЕЙ", 13f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(caption.rectTransform, new Vector2(0.25f, 0.885f), new Vector2(0.75f, 0.92f));
            caption.color = new Color(0.62f, 0.7f, 0.74f, 0.8f);
        }

        private void CreateTransitRing(string name, Vector2 position, bool frontView, bool mirror, Color accent,
            string worldLabel, string kicker, string title, string description, string sceneName, string entryNodeId, float phase)
        {
            const bool fortifiedSlumsPassage = false;

            RectTransform ring = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            ring.SetParent(worldObjectsRoot, false);
            ring.anchorMin = new Vector2(0.5f, 0.5f);
            ring.anchorMax = new Vector2(0.5f, 0.5f);
            ring.pivot = new Vector2(0.5f, 0.5f);
            ring.anchoredPosition = position;
            ring.sizeDelta = fortifiedSlumsPassage ? new Vector2(520f, 520f) :
                frontView ? new Vector2(238f, 150f) : new Vector2(150f, 238f);

            // This scene is the canon Slums sector34; use its authored warm-metal palette.
            DLWThreeSectionGateVisual.Build(ring, frontView, true, 460f, out Graphic glow, out Image body);

            TMP_Text label = CreateText(ring, "TransitLabel", worldLabel, 13f, FontStyles.Bold, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(0f, -14f);
            label.rectTransform.sizeDelta = new Vector2(300f, 34f);
            label.color = new Color(accent.r, accent.g, accent.b, 0.86f);
            DLWNavigationTarget.Attach(ring, title, fortifiedSlumsPassage ? 680f : 190f);

            DLWTransitRingVisual visual = ring.gameObject.AddComponent<DLWTransitRingVisual>();
            visual.Configure(glow, body, accent, phase);
            // The factory supplies moving per-section collision hulls.
            DLWGateInfrastructureDamageable damageable = null;
            if (fortifiedSlumsPassage)
            {
                damageable = ring.gameObject.AddComponent<DLWGateInfrastructureDamageable>();
                damageable.Configure("DLW15.Ring.Stabilizers", 1800f, 640f, body, glow);
            }
            transitDestinations.Add(new TransitDestination
            {
                Ring = ring,
                Visual = visual,
                SceneName = sceneName,
                EntryNodeId = entryNodeId,
                Kicker = kicker,
                Title = title,
                Description = description,
                IsGrandGate = fortifiedSlumsPassage,
                Damageable = damageable
            });
        }

        private void BuildImperialAccessCorridor()
        {
            Sprite moduleSprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_gate_defense_outpost_v1");
            for (int i = 0; i < 6; i++)
            {
                float y = 1320f + i * 265f;
                CreateCorridorBeacon("ApproachBeaconLeft_" + i, new Vector2(-260f, y));
                CreateCorridorBeacon("ApproachBeaconRight_" + i, new Vector2(260f, y));
            }

            CreateCheckpointModule("SlumsCheckpointPost", "ПОСТ ПРОВЕРКИ", new Vector2(-690f, 2580f),
                new Vector2(380f, 470f), moduleSprite, true);
            CreateCheckpointModule("SlumsPatrolBerth", "СТОЯНКА ПАТРУЛЯ", new Vector2(690f, 2580f),
                new Vector2(380f, 470f), moduleSprite, true);
            CreateCheckpointModule("SlumsDefenseLeft", "ЗАЩИТНЫЙ МОДУЛЬ", new Vector2(-1120f, 3020f),
                new Vector2(300f, 390f), moduleSprite, false);
            CreateCheckpointModule("SlumsDefenseRight", "ЗАЩИТНЫЙ МОДУЛЬ", new Vector2(1120f, 3020f),
                new Vector2(300f, 390f), moduleSprite, false);
        }

        private void CreateCorridorBeacon(string name, Vector2 position)
        {
            Image beacon = CreateImage(worldObjectsRoot, name, new Color(Cyan.r, Cyan.g, Cyan.b, 0.72f));
            beacon.raycastTarget = false;
            beacon.rectTransform.anchorMin = beacon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            beacon.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            beacon.rectTransform.anchoredPosition = position;
            beacon.rectTransform.sizeDelta = new Vector2(22f, 72f);
            beacon.gameObject.AddComponent<DLWFloatingObjectMotion>().Configure(2f, 0.5f, position.y * 0.01f);
        }

        private void CreateCheckpointModule(string name, string labelValue, Vector2 position, Vector2 size,
            Sprite sprite, bool isPost)
        {
            RectTransform root = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(worldObjectsRoot, false);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = position;
            root.sizeDelta = size;

            Image aura = CreateImage(root, "ImperialLight", new Color(Cyan.r, Cyan.g, Cyan.b, isPost ? 0.13f : 0.08f));
            aura.sprite = sprite;
            aura.preserveAspect = true;
            aura.raycastTarget = false;
            Stretch(aura.rectTransform, new Vector2(-22f, -22f), new Vector2(22f, 22f));
            Image body = CreateImage(root, "ModuleBody", Color.white);
            body.sprite = sprite;
            body.preserveAspect = true;
            body.raycastTarget = false;
            Stretch(body.rectTransform);
            TMP_Text label = CreateText(root, "ModuleLabel", labelValue, 11f, FontStyles.Bold, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(0f, -12f);
            label.rectTransform.sizeDelta = new Vector2(360f, 32f);
            label.color = new Color(Cyan.r, Cyan.g, Cyan.b, 0.9f);
            root.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, size * 0.37f);
            root.gameObject.AddComponent<DLWFloatingObjectMotion>().Configure(3f, 0.24f, position.x * 0.004f);
        }

        private static void ReturnToOrbit() => LoadScene(DynastyDistrictCatalog.WorldScene);

        private void BuildTransitPrompt()
        {
            Image panel = CreatePanel(safeAreaRoot, "TransitPrompt", new Color(0.012f, 0.025f, 0.034f, 0.96f), new Color(Cyan.r, Cyan.g, Cyan.b, 0.82f));
            SetAnchors(panel.rectTransform, new Vector2(0.275f, 0.075f), new Vector2(0.725f, 0.36f));
            transitPrompt = panel.gameObject;

            transitPromptKicker = CreateText(panel.rectTransform, "Kicker", string.Empty, 12f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(transitPromptKicker.rectTransform, new Vector2(0.06f, 0.78f), new Vector2(0.94f, 0.94f));
            transitPromptKicker.color = Cyan;

            transitPromptTitle = CreateText(panel.rectTransform, "Destination", string.Empty, 22f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(transitPromptTitle.rectTransform, new Vector2(0.06f, 0.59f), new Vector2(0.94f, 0.8f));
            transitPromptTitle.color = new Color(0.94f, 0.91f, 0.84f, 1f);

            transitPromptDescription = CreateText(panel.rectTransform, "Description", string.Empty, 14f, FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchors(transitPromptDescription.rectTransform, new Vector2(0.08f, 0.39f), new Vector2(0.92f, 0.59f));
            transitPromptDescription.color = new Color(0.72f, 0.8f, 0.84f, 1f);

            transitPromptAccessStatus = CreateText(panel.rectTransform, "AccessStatus", string.Empty, 13f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(transitPromptAccessStatus.rectTransform, new Vector2(0.08f, 0.27f), new Vector2(0.92f, 0.41f));
            transitPromptConfirm = CreateButton(panel.rectTransform, "ConfirmTransit", "ПЕРЕЙТИ В ЛОКАЦИЮ", new Color(0.04f, 0.095f, 0.11f, 1f), Cyan, ConfirmTransit, 16f);
            SetAnchors(transitPromptConfirm.image.rectTransform, new Vector2(0.28f, 0.055f), new Vector2(0.72f, 0.255f));
            DLWObjectActionRuntime.Bind(transitPrompt, transitPromptConfirm, safeAreaRoot,
                () => activeTransit != null ? activeTransit.Ring : null, "ПЕРЕХОД ИЗ ТРУЩОБ");
            transitPrompt.SetActive(false);
        }

        private void UpdateTransitProximity()
        {
            if (playerCapsule == null || transitDestinations.Count == 0)
                return;

            if (activeTransit != null && activeTransit.Damageable != null && activeTransit.Damageable.IsDestroyed &&
                activeTransit.AccessDecision.IsAllowed)
            {
                activeTransit.AccessDecision = CreateOfflineGateDecision();
                RefreshActiveTransitPrompt();
            }

            TransitDestination nearest = null;
            float nearestDistance = float.MaxValue;
            for (int i = 0; i < transitDestinations.Count; i++)
            {
                TransitDestination destination = transitDestinations[i];
                float distance = Vector2.Distance(playerCapsule.anchoredPosition, destination.Ring.anchoredPosition);
                if (distance < nearestDistance)
                {
                    nearest = destination;
                    nearestDistance = distance;
                }
            }

            if (activeTransit != null)
            {
                float activeDistance = Vector2.Distance(playerCapsule.anchoredPosition, activeTransit.Ring.anchoredPosition);
                float activeCloseDistance = activeTransit.IsGrandGate ? GrandGateCloseDistance : TransitCloseDistance;
                float nearestOpenDistance = nearest != null && nearest.IsGrandGate ? GrandGateOpenDistance : TransitOpenDistance;
                if (activeDistance <= activeCloseDistance && nearestDistance > nearestOpenDistance)
                    return;
            }

            float openDistance = nearest != null && nearest.IsGrandGate ? GrandGateOpenDistance : TransitOpenDistance;
            SetActiveTransit(nearestDistance <= openDistance ? nearest : null);
        }

        private void SetActiveTransit(TransitDestination destination)
        {
            if (activeTransit == destination)
                return;

            activeTransit = destination;
            for (int i = 0; i < transitDestinations.Count; i++)
                transitDestinations[i].Visual.SetSelected(transitDestinations[i] == activeTransit);

            if (transitPrompt == null)
                return;
            if (activeTransit == null)
            {
                transitPrompt.SetActive(false);
                return;
            }

            transitPromptKicker.text = activeTransit.Kicker;
            transitPromptTitle.text = activeTransit.Title;
            activeTransit.AccessDecision = DLWImperialTransitAccess.Evaluate(DynastyDistrictCatalog.SlumsScene, "19",
                activeTransit.SceneName, activeTransit.EntryNodeId);
            if (activeTransit.Damageable != null && activeTransit.Damageable.IsDestroyed)
                activeTransit.AccessDecision = CreateOfflineGateDecision();
            RefreshActiveTransitPrompt();
            transitPrompt.SetActive(true);
        }

        private void RefreshActiveTransitPrompt()
        {
            if (activeTransit == null || transitPrompt == null)
                return;
            transitPromptDescription.text = activeTransit.AccessDecision.IsAllowed
                ? activeTransit.Description
                : activeTransit.AccessDecision.Message;
            transitPromptAccessStatus.text = activeTransit.AccessDecision.Status;
            transitPromptAccessStatus.color = activeTransit.AccessDecision.IsAllowed
                ? new Color(0.35f, 0.95f, 0.68f, 1f)
                : new Color(1f, 0.38f, 0.3f, 1f);
            transitPromptConfirm.gameObject.SetActive(activeTransit.AccessDecision.IsAllowed);
        }

        private void UpdateGlobalNavigation()
        {
            if (capsuleController == null)
                return;
            if (globalNavigationRevision != DLWGlobalNavigationService.Revision)
            {
                globalNavigationRevision = DLWGlobalNavigationService.Revision;
                globalNavigationTransit = null;
                globalNavigationStarted = false;
                globalTransitRequested = false;
            }
            if (DLWGlobalNavigationService.IsMapOpen)
                return;
            if (!DLWGlobalNavigationService.IsActive)
            {
                globalNavigationTransit = null;
                globalNavigationStarted = false;
                globalTransitRequested = false;
                return;
            }

            if (!DLWGlobalNavigationService.TryGetNextHop(DynastyDistrictCatalog.SlumsScene, "19",
                    out DLWOrbitalRoute nextHop, out _, out string routeError))
            {
                globalNavigationTransit = null;
                globalNavigationStarted = false;
                globalTransitRequested = false;
                if (!string.IsNullOrWhiteSpace(routeError))
                    Debug.LogWarning("[DynastyLegacy] Global navigation stopped: " + routeError);
                return;
            }

            if (globalNavigationTransit == null || !TransitMatches(globalNavigationTransit, nextHop))
            {
                globalNavigationTransit = FindGlobalTransit(nextHop);
                globalNavigationStarted = false;
                globalTransitRequested = false;
                if (globalNavigationTransit == null)
                {
                    DLWGlobalNavigationService.Cancel("Нужный переход отсутствует в Трущобах.");
                    return;
                }
            }

            if (activeTransit == globalNavigationTransit)
            {
                if (!activeTransit.AccessDecision.IsAllowed)
                {
                    DLWGlobalNavigationService.Cancel(activeTransit.AccessDecision.Message);
                    return;
                }
                if (!globalTransitRequested)
                {
                    globalTransitRequested = true;
                    ConfirmTransit();
                }
                return;
            }

            if (globalNavigationStarted && !capsuleController.IsAutoNavigating)
            {
                DLWGlobalNavigationService.Cancel("Глобальный автопилот отменён ручным управлением.");
                globalNavigationTransit = null;
                globalNavigationStarted = false;
                return;
            }
            if (!capsuleController.IsAutoNavigating)
                globalNavigationStarted = capsuleController.NavigateTo(globalNavigationTransit.Ring,
                    globalNavigationTransit.Title, TransitOpenDistance - 45f);
        }

        private TransitDestination FindGlobalTransit(DLWOrbitalRoute route)
        {
            for (int i = 0; i < transitDestinations.Count; i++)
                if (TransitMatches(transitDestinations[i], route))
                    return transitDestinations[i];
            return null;
        }

        private static bool TransitMatches(TransitDestination destination, DLWOrbitalRoute route)
        {
            return destination != null &&
                   string.Equals(destination.SceneName, route.DestinationScene, StringComparison.Ordinal) &&
                   string.Equals(destination.EntryNodeId ?? string.Empty,
                       route.DestinationEntryNode ?? string.Empty, StringComparison.Ordinal);
        }

        private void ConfirmTransit()
        {
            if (activeTransit != null)
            {
                activeTransit.AccessDecision = DLWImperialTransitAccess.Evaluate(DynastyDistrictCatalog.SlumsScene, "19",
                    activeTransit.SceneName, activeTransit.EntryNodeId);
                if (activeTransit.Damageable != null && activeTransit.Damageable.IsDestroyed)
                    activeTransit.AccessDecision = CreateOfflineGateDecision();
                if (!activeTransit.AccessDecision.IsAllowed)
                {
                    DLWImperialCheckpoint checkpoint = DLWImperialTransitAccess.ResolveCheckpoint(
                        DynastyDistrictCatalog.SlumsScene, "19", activeTransit.SceneName, activeTransit.EntryNodeId);
                    DLWImperialTransitAccess.NotifyDenied(checkpoint, in activeTransit.AccessDecision);
                    DLWGateChronicle.RecordDenied(checkpoint, in activeTransit.AccessDecision);
                    return;
                }
                if (!Application.CanStreamedLevelBeLoaded(activeTransit.SceneName))
                {
                    Debug.LogError("[DynastyLegacy] Scene is missing from Build Settings: " + activeTransit.SceneName);
                    return;
                }
                DLWTransitArrivalMemory.RecordDeparture(DynastyDistrictCatalog.SlumsScene, "19",
                    activeTransit.SceneName, activeTransit.EntryNodeId);
                if (!string.IsNullOrWhiteSpace(activeTransit.EntryNodeId))
                {
                    PlayerPrefs.SetString(DynastyOrbitCatalog.SelectedEntryNodeKey, activeTransit.EntryNodeId);
                    PlayerPrefs.Save();
                }
                DLWGateChronicle.RecordTransit(DynastyDistrictCatalog.SlumsScene, "19",
                    activeTransit.SceneName, activeTransit.EntryNodeId);
                SceneManager.LoadScene(activeTransit.SceneName);
            }
        }

        private static DLWTransitAccessDecision CreateOfflineGateDecision()
        {
            return new DLWTransitAccessDecision(false, "ВРАТА ОТКЛЮЧЕНЫ",
                "Стабилизаторы главных орбитальных ворот разрушены. Проход невозможен до ремонта.");
        }

        private void ApplyArrivalSpawn(DLWPlayerCapsuleController capsule)
        {
            if (capsule == null || !DLWTransitArrivalMemory.TryConsume(DynastyDistrictCatalog.SlumsScene, out string sourceScene, out _))
                return;

            TransitDestination arrival = null;
            for (int i = 0; i < transitDestinations.Count; i++)
            {
                if (string.Equals(transitDestinations[i].SceneName, sourceScene, StringComparison.Ordinal))
                {
                    arrival = transitDestinations[i];
                    break;
                }
            }
            if (arrival == null || arrival.Ring == null)
            {
                DLWTransitArrivalMemory.Clear();
                return;
            }

            Vector2 ringPosition = arrival.Ring.anchoredPosition;
            Vector2 inwardOffset;
            if (Mathf.Abs(ringPosition.x) > Mathf.Abs(ringPosition.y))
                inwardOffset = ringPosition.x < 0f ? Vector2.right * 430f : Vector2.left * 430f;
            else
                inwardOffset = ringPosition.y < 0f ? Vector2.up * 430f : Vector2.down * 430f;
            capsule.SetInitialSpawnPosition(ringPosition + inwardOffset);
            DLWTransitArrivalMemory.Clear();
        }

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
            DLWPhoneHudStyle.LegacyImage(image); return image;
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
            colors.pressedColor = new Color(0.74f, 0.74f, 0.74f, 1f);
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
    internal sealed class DLWFloatingObjectMotion : MonoBehaviour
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

        internal void Configure(float verticalAmplitude, float movementSpeed, float movementPhase) => CaptureOrigin();

        internal Vector2 MovementOrigin => origin;

        internal void Rebase(Vector2 newOrigin)
        {
            if (rect == null) rect = transform as RectTransform;
            origin = newOrigin;
            if (rect != null) rect.anchoredPosition = newOrigin;
            enabled = false;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWHiveHorizontalMotion : MonoBehaviour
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

        internal void Configure(float horizontalHalfDistance, float speed, float degreesPerSecond,
            float movementPhase, bool reverseSpinPeriodically) => CaptureOrigin();

        internal Vector2 MovementOrigin => origin;

        internal void Rebase(Vector2 newOrigin)
        {
            if (rect == null) rect = transform as RectTransform;
            origin = newOrigin;
            if (rect != null) rect.anchoredPosition = newOrigin;
            enabled = false;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWHiveLabelFollower : MonoBehaviour
    {
        private RectTransform labelRoot;
        private RectTransform hiveRoot;
        private Vector2 offset;

        internal void Configure(RectTransform targetHive, Vector2 labelOffset)
        {
            labelRoot = transform as RectTransform;
            hiveRoot = targetHive;
            offset = labelOffset;
            Follow();
        }

        private void LateUpdate()
        {
            Follow();
        }

        private void Follow()
        {
            if (labelRoot == null || hiveRoot == null)
                return;
            labelRoot.anchoredPosition = hiveRoot.anchoredPosition + offset;
            labelRoot.localRotation = Quaternion.identity;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWTransitRingVisual : MonoBehaviour
    {
        private Graphic glow;
        private Image body;
        private Color accent;
        private float phase;
        private bool selected;
        private bool activated;
        private DLWThreeSectionGateVisual threeSectionGate;
        private DLWGateInfrastructureDamageable damageable;

        internal void Configure(Graphic aura, Image ringBody, Color ringAccent, float pulsePhase)
        {
            threeSectionGate = GetComponent<DLWThreeSectionGateVisual>();
            glow = aura;
            body = ringBody;
            accent = ringAccent;
            phase = pulsePhase;
        }

        internal void SetSelected(bool value)
        {
            selected = value;
            threeSectionGate?.SetNearby(value);
        }

        internal void SetActivated(bool value)
        {
            activated = value;
            threeSectionGate?.SetActivated(value);
        }

        private void LateUpdate()
        {
            if (damageable == null)
                damageable = GetComponent<DLWGateInfrastructureDamageable>();
            bool destroyed = damageable != null && damageable.IsDestroyed;
            float wave = (Mathf.Sin(Time.unscaledTime * (activated ? 5.4f : selected ? 3.1f : 2.2f) + phase) + 1f) * 0.5f;
            float scale = !destroyed && activated ? 1.035f + wave * 0.025f : !destroyed && selected ? 1.012f + wave * 0.008f : 1f;
            transform.localScale = threeSectionGate != null ? Vector3.one : Vector3.one * scale;

            if (glow != null)
            {
                Color color = accent;
                color.a = destroyed ? 0f : activated ? 0.34f + wave * 0.26f : selected ? 0.075f + wave * 0.045f : 0.015f;
                glow.color = color;
            }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWCapsuleLightTrail : MaskableGraphic
    {
        private const float Lifetime = 0.48f;
        private const float MinimumSampleDistance = 7f;
        private const int MaximumSamples = 48;
        private static readonly Color TrailColor = new Color(0.18f, 0.82f, 1f, 1f);
        private static readonly Color ScarabAmber = new Color(.965f, .643f, .173f, 1f);
        private static readonly Color ScarabCore = new Color(1f, .894f, .631f, 1f);
        private readonly List<TrailSample> samples = new List<TrailSample>(MaximumSamples);
        private readonly List<TrailSample> rightSamples = new List<TrailSample>(MaximumSamples);
        private RectTransform target;
        private DLWAsyaCollectorV10Visual scarab;
        private bool twinTrail, visibleTargetOnly;
        private bool hiddenTrailCleared;
        private float nextMobileMeshUpdate;
        private struct TrailSample
        {
            internal Vector2 Position;
            internal float Time;
            internal TrailSample(Vector2 position, float time) { Position = position; Time = time; }
        }
        internal void Configure(RectTransform trackedTarget, bool visibleTargetOnly = false)
        {
            target = trackedTarget;
            scarab = target != null ? target.GetComponent<DLWAsyaCollectorV10Visual>() : null;
            this.visibleTargetOnly = visibleTargetOnly;
            hiddenTrailCleared = false;
            color = Color.white;
            raycastTarget = false;
            SetVerticesDirty();
        }
        private static void Sample(List<TrailSample> trail, Vector2 position, float now, float minimumDistance = MinimumSampleDistance)
        {
            if (trail.Count != 0 && Vector2.Distance(trail[trail.Count - 1].Position, position) < minimumDistance) return;
            trail.Add(new TrailSample(position, now));
            if (trail.Count > MaximumSamples) trail.RemoveAt(0);
        }
        private static void Expire(List<TrailSample> trail, float now)
        {
            while (trail.Count > 0 && now - trail[0].Time > Lifetime) trail.RemoveAt(0);
        }
        private void LateUpdate()
        {
            if (target == null) return;
            bool nextTwin = scarab != null && scarab.IsSelected;
            if (twinTrail != nextTwin)
            {
                samples.Clear(); rightSamples.Clear(); twinTrail = nextTwin;
            }
            if (visibleTargetOnly && !target.gameObject.activeInHierarchy)
            {
                // Clear once on the visibility transition; an already empty hidden
                // trail must not dirty the world Canvas every frame.
                if (!hiddenTrailCleared)
                {
                    samples.Clear(); rightSamples.Clear();
                    hiddenTrailCleared = true;
                    SetVerticesDirty();
                }
                return;
            }
            hiddenTrailCleared = false;
            float now = Time.unscaledTime;
            if (twinTrail)
            {
                if (scarab.TryGetEngineExhaustWorldPositions(out Vector3 left, out Vector3 right))
                {
                    Sample(samples, rectTransform.InverseTransformPoint(left), now, .1f);
                    Sample(rightSamples, rectTransform.InverseTransformPoint(right), now, .1f);
                }
            }
            else Sample(samples, target.anchoredPosition, now);
            Expire(samples, now); Expire(rightSamples, now);
            if (Application.isMobilePlatform && now < nextMobileMeshUpdate) return;
            nextMobileMeshUpdate = now + 1f / 15f;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float now = Time.unscaledTime;
            if (twinTrail)
            {
                AddRibbon(vh, samples, now, 6f, .08f, ScarabAmber);
                AddRibbon(vh, samples, now, 2.8f, .35f, ScarabAmber);
                AddRibbon(vh, samples, now, .9f, .58f, ScarabCore);
                AddRibbon(vh, rightSamples, now, 6f, .08f, ScarabAmber);
                AddRibbon(vh, rightSamples, now, 2.8f, .35f, ScarabAmber);
                AddRibbon(vh, rightSamples, now, .9f, .58f, ScarabCore);
            }
            else
            {
                AddRibbon(vh, samples, now, 13f, .1f, TrailColor);
                AddRibbon(vh, samples, now, 3.8f, .42f, TrailColor);
            }
        }
        private static void AddRibbon(VertexHelper vh, List<TrailSample> trail, float now,
            float maximumWidth, float maximumAlpha, Color tint)
        {
            if (trail.Count < 2) return;
            int start = vh.currentVertCount;
            for (int i = 0; i < trail.Count; i++)
            {
                Vector2 direction = i == 0 ? trail[1].Position - trail[0].Position :
                    i == trail.Count - 1 ? trail[i].Position - trail[i - 1].Position :
                    trail[i + 1].Position - trail[i - 1].Position;
                if (direction.sqrMagnitude < .001f) direction = Vector2.up;
                Vector2 normal = new Vector2(-direction.y, direction.x).normalized;
                float remaining = Mathf.Clamp01(1f - (now - trail[i].Time) / Lifetime);
                float width = maximumWidth * Mathf.Lerp(.12f, 1f, remaining);
                Color c = tint; c.a = maximumAlpha * remaining * remaining;
                UIVertex left = UIVertex.simpleVert;
                left.position = trail[i].Position + normal * width;
                left.color = c; left.uv0 = new Vector2(0f, remaining); vh.AddVert(left);
                UIVertex right = UIVertex.simpleVert;
                right.position = trail[i].Position - normal * width;
                right.color = c; right.uv0 = new Vector2(1f, remaining); vh.AddVert(right);
            }
            for (int i = 0; i < trail.Count - 1; i++)
            {
                int index = start + i * 2;
                vh.AddTriangle(index, index + 2, index + 1);
                vh.AddTriangle(index + 1, index + 2, index + 3);
            }
        }
    }

    internal sealed class DLWOrbitalObstacle : MonoBehaviour
    {
        private static readonly string[] StationNameTokens = { "station", "hive", "dock", "vault", "complex",
            "citadel", "palace", "archive", "warehouse", "academy", "laboratory", "tavern", "bureau",
            "chamber", "storage", "shipyard" };
        private RectTransform obstacleRoot;
        private RectTransform coordinateRoot;
        private Vector2 localOffset;
        private Vector2 halfSize;
        private DLWStationSilhouetteCollision silhouette;
        private float nextSilhouetteProbeAt;
        private DLWOrbitalObstacle duplicateRootObstacle;
        private bool silhouetteFallbackWarned;

        internal bool IsActive => isActiveAndEnabled && gameObject.activeInHierarchy &&
            (duplicateRootObstacle == null || !duplicateRootObstacle.isActiveAndEnabled ||
             !duplicateRootObstacle.gameObject.activeInHierarchy || !duplicateRootObstacle.TryGetSilhouette(out _));
        internal Vector2 SelectionHalfSize => halfSize;
        internal bool UsesSpriteSilhouette => TryGetSilhouette(out _);

        internal bool TryGetNavigationBounds(Vector2 actorHalfSize, out Vector2 center,
            out Quaternion rotation, out Vector2 radii)
        {
            center = radii = Vector2.zero;
            rotation = Quaternion.identity;
            if (obstacleRoot == null || !IsActive) return false;
            ResolveCoordinateFrame(out center, out rotation);
            Vector2 size = ResolveLegacyHalfSize();
            radii = size + actorHalfSize;
            return true;
        }

        internal bool ContainsScreenPoint(Vector2 screenPoint, Camera eventCamera)
        {
            if (obstacleRoot == null || !IsActive ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(obstacleRoot, screenPoint,
                    eventCamera, out Vector2 localPoint))
                return false;
            Vector2 bounds = new Vector2(
                Mathf.Max(halfSize.x, obstacleRoot.rect.width * 0.5f),
                Mathf.Max(halfSize.y, obstacleRoot.rect.height * 0.5f));
            Vector2 delta = localPoint - localOffset;
            return Mathf.Abs(delta.x) <= bounds.x && Mathf.Abs(delta.y) <= bounds.y;
        }

        internal void Configure(Vector2 offset, Vector2 collisionHalfSize)
        {
            obstacleRoot = transform as RectTransform;
            coordinateRoot = obstacleRoot;
            while (coordinateRoot != null && coordinateRoot.name != "WorldObjects")
                coordinateRoot = coordinateRoot.parent as RectTransform;
            localOffset = offset;
            halfSize = new Vector2(Mathf.Max(1f, collisionHalfSize.x), Mathf.Max(1f, collisionHalfSize.y));
            DLWOrbitalObstacle[] sameRoot = GetComponents<DLWOrbitalObstacle>();
            DLWOrbitalObstacle owner = sameRoot.Length > 0 ? sameRoot[0] : this;
            duplicateRootObstacle = owner != null && owner != this ? owner : null;
            DLWStationSilhouetteCollision.TryCreate(obstacleRoot, coordinateRoot, out silhouette);
            DLWWorldVisualCulling.Register(obstacleRoot, coordinateRoot);
        }

        internal bool ResolveCollision(ref Vector2 position, Vector2 capsuleHalfSize, ref Vector2 velocity,
            bool useTransformScale = false)
        {
            if (obstacleRoot == null || !IsActive)
                return false;

            if (TryGetSilhouette(out DLWStationSilhouetteCollision spriteSilhouette))
                return spriteSilhouette.ResolveCollision(ref position, ActorRadius(capsuleHalfSize), ref velocity);

            ResolveCoordinateFrame(out Vector2 center, out Quaternion rotation);
            Vector2 worldDelta = position - center;
            // Legacy fallback follows the visual transform too. Historically callers which
            // omitted useTransformScale kept an unscaled collision after station scaling.
            Vector2 obstacleSize = ResolveLegacyHalfSize();
            Vector2 radii = obstacleSize + capsuleHalfSize;
            float broadRadius = Mathf.Max(radii.x, radii.y);
            if (worldDelta.sqrMagnitude >= broadRadius * broadRadius)
                return false;
            Vector3 localDelta3 = Quaternion.Inverse(rotation) * new Vector3(worldDelta.x, worldDelta.y, 0f);
            Vector2 normalized = new Vector2(localDelta3.x / radii.x, localDelta3.y / radii.y);
            float normalizedLength = normalized.magnitude;
            if (normalizedLength >= 1f)
                return false;

            if (normalizedLength < 0.0001f)
                normalized = Vector2.up;
            else
                normalized /= normalizedLength;

            Vector3 resolvedLocal = new Vector3(normalized.x * radii.x, normalized.y * radii.y, 0f);
            Vector3 resolvedWorld = rotation * resolvedLocal;
            position = center + new Vector2(resolvedWorld.x, resolvedWorld.y);

            Vector2 localSurfaceNormal = new Vector2(normalized.x / radii.x, normalized.y / radii.y).normalized;
            Vector3 worldNormal3 = rotation * new Vector3(localSurfaceNormal.x, localSurfaceNormal.y, 0f);
            Vector2 worldNormal = new Vector2(worldNormal3.x, worldNormal3.y).normalized;
            float inwardVelocity = Vector2.Dot(velocity, worldNormal);
            if (inwardVelocity < 0f)
                velocity -= worldNormal * inwardVelocity;
            return true;
        }

        internal bool OverlapsConstruction(Vector2 position, Vector2 constructionHalfSize, float clearance)
        {
            if (obstacleRoot == null || !IsActive)
                return false;
            if (TryGetSilhouette(out DLWStationSilhouetteCollision spriteSilhouette))
                return spriteSilhouette.Contains(position,
                    ActorRadius(constructionHalfSize) + Mathf.Max(0f, clearance));
            ResolveCoordinateFrame(out Vector2 center, out Quaternion rotation);
            Vector2 scaledHalfSize = ResolveLegacyHalfSize();
            Vector2 visualScale = ResolveLegacyAxisScale();
            Vector2 visualHalfSize = new Vector2(
                Mathf.Max(scaledHalfSize.x, Mathf.Abs(obstacleRoot.rect.width) * visualScale.x * 0.5f),
                Mathf.Max(scaledHalfSize.y, Mathf.Abs(obstacleRoot.rect.height) * visualScale.y * 0.5f));
            Vector2 radii = visualHalfSize + constructionHalfSize + Vector2.one * Mathf.Max(0f, clearance);
            Vector2 worldDelta = position - center;
            float broadRadius = Mathf.Max(radii.x, radii.y);
            if (worldDelta.sqrMagnitude >= broadRadius * broadRadius)
                return false;
            Vector3 localDelta = Quaternion.Inverse(rotation) * new Vector3(worldDelta.x, worldDelta.y, 0f);
            float normalizedX = localDelta.x / Mathf.Max(1f, radii.x);
            float normalizedY = localDelta.y / Mathf.Max(1f, radii.y);
            return normalizedX * normalizedX + normalizedY * normalizedY < 1f;
        }

        internal bool TryGetAvoidance(Vector2 position, Vector2 velocity, Vector2 actorHalfSize, float lookAhead,
            int steeringSeed, out Vector2 avoidance)
        {
            avoidance = Vector2.zero;
            if (obstacleRoot == null || !IsActive || velocity.sqrMagnitude < 0.001f)
                return false;

            Vector2 forward = velocity.normalized;
            Vector2 probe = position + forward * Mathf.Max(0f, lookAhead);
            if (TryGetSilhouette(out DLWStationSilhouetteCollision spriteSilhouette))
            {
                float radius = ActorRadius(actorHalfSize) + 135f;
                if (!spriteSilhouette.TryGetPenetration(probe, radius, out Vector2 spriteNormal,
                    out float spriteDepth, out _)) return false;
                float spriteHeadOn = Mathf.Clamp01((-Vector2.Dot(forward, spriteNormal) - 0.2f) / 0.8f);
                float spriteSideSign = (steeringSeed & 1) == 0 ? 1f : -1f;
                Vector2 spriteSide = new Vector2(-forward.y, forward.x) * spriteSideSign;
                float spriteStrength = Mathf.Clamp01(spriteDepth / Mathf.Max(1f, radius));
                avoidance = (spriteNormal + spriteSide * spriteHeadOn * .72f).normalized * spriteStrength;
                return true;
            }
            ResolveCoordinateFrame(out Vector2 center, out Quaternion rotation);
            Vector2 probeDelta = probe - center;
            Vector2 navigationMargin = new Vector2(135f, 135f);
            Vector2 radii = ResolveLegacyHalfSize() + actorHalfSize + navigationMargin;
            float broadRadius = Mathf.Max(radii.x, radii.y);
            if (probeDelta.sqrMagnitude >= broadRadius * broadRadius)
                return false;
            Vector3 localProbe3 = Quaternion.Inverse(rotation) * new Vector3(probeDelta.x, probeDelta.y, 0f);
            Vector2 normalized = new Vector2(localProbe3.x / radii.x, localProbe3.y / radii.y);
            float normalizedLength = normalized.magnitude;
            if (normalizedLength >= 1f)
                return false;

            if (normalizedLength < 0.0001f)
                normalized = Vector2.up;
            else
                normalized /= normalizedLength;

            Vector2 localNormal = new Vector2(normalized.x / radii.x, normalized.y / radii.y).normalized;
            Vector3 worldNormal3 = rotation * new Vector3(localNormal.x, localNormal.y, 0f);
            Vector2 worldNormal = new Vector2(worldNormal3.x, worldNormal3.y).normalized;

            // При почти лобовом сближении каждому NPC назначается стабильная сторона обхода.
            // Благодаря этому корабль не мечется между левым и правым решением каждый кадр.
            float headOn = Mathf.Clamp01((-Vector2.Dot(forward, worldNormal) - 0.2f) / 0.8f);
            float sideSign = (steeringSeed & 1) == 0 ? 1f : -1f;
            Vector2 side = new Vector2(-forward.y, forward.x) * sideSign;
            float strength = 1f - normalizedLength;
            avoidance = (worldNormal + side * headOn * 0.72f).normalized * strength;
            return true;
        }

        internal bool TryGetSweptAvoidance(Vector2 position, Vector2 velocity, Vector2 actorHalfSize,
            float lookAhead, float clearance, int steeringSeed, out Vector2 avoidance, out float threat)
        {
            avoidance = Vector2.zero;
            threat = 0f;
            if (obstacleRoot == null || !IsActive || velocity.sqrMagnitude < 0.001f)
                return false;

            Vector2 forward = velocity.normalized;
            Vector2 probe = position + forward * Mathf.Max(0f, lookAhead);
            if (TryGetSilhouette(out DLWStationSilhouetteCollision spriteSilhouette))
            {
                float radius = ActorRadius(actorHalfSize) + Mathf.Max(0f, clearance);
                if (!spriteSilhouette.TryGetSweptPenetration(position, probe, radius,
                    out Vector2 spriteNormal, out float spriteDepth, out float spriteT)) return false;
                float spriteHeadOn = Mathf.Clamp01((-Vector2.Dot(forward, spriteNormal) - .05f) / .95f);
                float spriteSideSign = (steeringSeed & 1) == 0 ? 1f : -1f;
                Vector2 spriteSide = new Vector2(-forward.y, forward.x) * spriteSideSign;
                float spriteUrgency = Mathf.Lerp(1f, .42f, spriteT);
                threat = Mathf.Clamp01(spriteDepth / Mathf.Max(1f, radius) * spriteUrgency + spriteHeadOn * .28f);
                avoidance = (spriteNormal * .72f + spriteSide * (.48f + spriteHeadOn * .72f)).normalized * threat;
                return true;
            }
            ResolveCoordinateFrame(out Vector2 center, out Quaternion rotation);
            Quaternion inverseRotation = Quaternion.Inverse(rotation);
            Vector2 radii = ResolveLegacyHalfSize() + actorHalfSize + Vector2.one * Mathf.Max(0f, clearance);

            Vector3 localStart3 = inverseRotation * new Vector3(position.x - center.x, position.y - center.y, 0f);
            Vector3 localEnd3 = inverseRotation * new Vector3(probe.x - center.x, probe.y - center.y, 0f);
            Vector2 start = new Vector2(localStart3.x / radii.x, localStart3.y / radii.y);
            Vector2 end = new Vector2(localEnd3.x / radii.x, localEnd3.y / radii.y);
            Vector2 segment = end - start;
            float segmentLength = segment.sqrMagnitude;
            float segmentT = segmentLength > 0.0001f
                ? Mathf.Clamp01(-Vector2.Dot(start, segment) / segmentLength)
                : 0f;
            Vector2 closest = start + segment * segmentT;
            float normalizedDistance = closest.magnitude;
            if (normalizedDistance >= 1f)
                return false;

            if (normalizedDistance < 0.0001f)
                closest = Vector2.up;
            else
                closest /= normalizedDistance;

            Vector2 localNormal = new Vector2(closest.x / radii.x, closest.y / radii.y).normalized;
            Vector3 worldNormal3 = rotation * new Vector3(localNormal.x, localNormal.y, 0f);
            Vector2 worldNormal = new Vector2(worldNormal3.x, worldNormal3.y).normalized;
            float headOn = Mathf.Clamp01((-Vector2.Dot(forward, worldNormal) - 0.05f) / 0.95f);
            float sideSign = (steeringSeed & 1) == 0 ? 1f : -1f;
            Vector2 side = new Vector2(-forward.y, forward.x) * sideSign;

            float depth = 1f - normalizedDistance;
            float urgency = Mathf.Lerp(1f, 0.42f, segmentT);
            threat = Mathf.Clamp01(depth * urgency + headOn * 0.28f);
            avoidance = (worldNormal * 0.72f + side * (0.48f + headOn * 0.72f)).normalized * threat;
            return true;
        }

        internal Vector2 NavigationCenter
        {
            get
            {
                if (TryGetSilhouette(out DLWStationSilhouetteCollision spriteSilhouette))
                    return spriteSilhouette.Center;
                ResolveCoordinateFrame(out Vector2 center, out _);
                return center;
            }
        }

        internal bool NavigationContains(Vector2 point, Vector2 actorHalfSize, float clearance)
        {
            if (!IsActive) return false;
            if (TryGetSilhouette(out DLWStationSilhouetteCollision spriteSilhouette))
                return spriteSilhouette.Contains(point, ActorRadius(actorHalfSize) + Mathf.Max(0f, clearance));
            return LegacyContains(point, actorHalfSize + Vector2.one * Mathf.Max(0f, clearance));
        }

        internal bool NavigationBlocks(Vector2 from, Vector2 to, Vector2 actorHalfSize, float clearance)
        {
            if (!IsActive) return false;
            if (TryGetSilhouette(out DLWStationSilhouetteCollision spriteSilhouette))
                return spriteSilhouette.BlocksSegment(from, to,
                    ActorRadius(actorHalfSize) + Mathf.Max(0f, clearance));

            if (!TryGetNavigationBounds(actorHalfSize + Vector2.one * Mathf.Max(0f, clearance),
                out Vector2 center, out Quaternion rotation, out Vector2 radii)) return false;
            Quaternion inverse = Quaternion.Inverse(rotation);
            Vector2 startLocal = inverse * (Vector3)(from - center);
            Vector2 endLocal = inverse * (Vector3)(to - center);
            Vector2 start = new Vector2(startLocal.x / radii.x, startLocal.y / radii.y);
            Vector2 end = new Vector2(endLocal.x / radii.x, endLocal.y / radii.y);
            Vector2 delta = end - start;
            if (end.sqrMagnitude < 1f) return true;
            if (delta.sqrMagnitude < .000001f) return false;
            float projection = Vector2.Dot(start, delta);
            if (start.sqrMagnitude < 1f && projection >= 0f) return false;
            float closest = Mathf.Clamp01(-projection / delta.sqrMagnitude);
            return (start + closest * delta).sqrMagnitude < 1f;
        }

        internal Vector2 NavigationOutside(Vector2 point, Vector2 from, Vector2 actorHalfSize, float clearance)
        {
            float radius = ActorRadius(actorHalfSize) + Mathf.Max(0f, clearance);
            if (TryGetSilhouette(out DLWStationSilhouetteCollision spriteSilhouette))
                return spriteSilhouette.ProjectOutside(point, from, radius);
            if (!TryGetNavigationBounds(actorHalfSize + Vector2.one * Mathf.Max(0f, clearance),
                out Vector2 center, out Quaternion rotation, out Vector2 radii)) return point;
            Quaternion inverse = Quaternion.Inverse(rotation);
            Vector2 local = inverse * (Vector3)(point - center);
            Vector2 normalized = new Vector2(local.x / radii.x, local.y / radii.y);
            if (normalized.sqrMagnitude >= 1f) return point;
            if (normalized.sqrMagnitude < .001f)
            {
                Vector2 localFrom = inverse * (Vector3)(from - center);
                normalized = new Vector2(localFrom.x / radii.x, localFrom.y / radii.y);
            }
            if (normalized.sqrMagnitude < .001f) normalized = Vector2.up;
            return center + (Vector2)(rotation * (Vector3)(Vector2.Scale(normalized.normalized, radii) * 1.10f));
        }

        internal void AppendNavigationSamples(Vector2 actorHalfSize, float clearance, List<Vector2> destination,
            int maximumSamples)
        {
            if (TryGetSilhouette(out DLWStationSilhouetteCollision spriteSilhouette))
            {
                spriteSilhouette.AppendRouteSamples(
                    ActorRadius(actorHalfSize) + Mathf.Max(0f, clearance), destination, maximumSamples);
                return;
            }
            if (!TryGetNavigationBounds(actorHalfSize + Vector2.one * Mathf.Max(0f, clearance),
                out Vector2 center, out Quaternion rotation, out Vector2 radii)) return;
            int count = Mathf.Max(4, maximumSamples);
            for (int i = 0; i < count; i++)
            {
                float angle = i * (2f * Mathf.PI / count);
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                destination.Add(center + (Vector2)(rotation * (Vector3)(Vector2.Scale(direction, radii) * 1.22f)));
            }
        }

        private bool TryGetSilhouette(out DLWStationSilhouetteCollision value)
        {
            if (silhouette != null && !silhouette.IsValid)
            {
                silhouette = null;
                nextSilhouetteProbeAt = Time.unscaledTime + 1f;
            }
            if (silhouette == null && obstacleRoot != null && Time.unscaledTime >= nextSilhouetteProbeAt)
            {
                DLWStationSilhouetteCollision.TryCreate(obstacleRoot, coordinateRoot, out silhouette);
                nextSilhouetteProbeAt = Time.unscaledTime + 1f;
                if (silhouette == null) WarnStationFallbackOnce();
            }
            value = silhouette;
            return value != null;
        }

        private void WarnStationFallbackOnce()
        {
            if (silhouetteFallbackWarned || obstacleRoot == null) return;
            for (int i = 0; i < StationNameTokens.Length; i++)
            {
                if (obstacleRoot.name.IndexOf(StationNameTokens[i], StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                silhouetteFallbackWarned = true;
                Debug.LogWarning("[DynastyLegacy] Station silhouette unavailable; using legacy collision fallback: " +
                    obstacleRoot.name, this);
                return;
            }
        }

        private bool LegacyContains(Vector2 point, Vector2 margin)
        {
            if (!TryGetNavigationBounds(margin, out Vector2 center, out Quaternion rotation, out Vector2 radii))
                return false;
            Vector2 local = Quaternion.Inverse(rotation) * (Vector3)(point - center);
            float x = local.x / Mathf.Max(1f, radii.x), y = local.y / Mathf.Max(1f, radii.y);
            return x * x + y * y < 1f;
        }

        private static float ActorRadius(Vector2 actorHalfSize) =>
            Mathf.Max(1f, new Vector2(Mathf.Max(0f, actorHalfSize.x), Mathf.Max(0f, actorHalfSize.y)).magnitude);

        private Vector2 ResolveLegacyHalfSize()
        {
            Vector2 scale = ResolveLegacyAxisScale();
            return new Vector2(halfSize.x * scale.x, halfSize.y * scale.y);
        }

        private Vector2 ResolveLegacyAxisScale()
        {
            if (coordinateRoot == null || obstacleRoot == null) return Vector2.one;
            Vector3 x = coordinateRoot.InverseTransformVector(obstacleRoot.TransformVector(Vector3.right));
            Vector3 y = coordinateRoot.InverseTransformVector(obstacleRoot.TransformVector(Vector3.up));
            return new Vector2(x.magnitude, y.magnitude);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (!TryGetSilhouette(out DLWStationSilhouetteCollision spriteSilhouette)) return;
            Gizmos.color = new Color(.1f, 1f, .75f, .9f);
            spriteSilhouette.DrawGizmos();
        }
#endif

        private void ResolveCoordinateFrame(out Vector2 center, out Quaternion rotation)
        {
            if (coordinateRoot != null)
            {
                Vector3 worldCenter = obstacleRoot.TransformPoint(new Vector3(localOffset.x, localOffset.y, 0f));
                Vector3 localCenter = coordinateRoot.InverseTransformPoint(worldCenter);
                center = new Vector2(localCenter.x, localCenter.y);
                rotation = Quaternion.Inverse(coordinateRoot.rotation) * obstacleRoot.rotation;
                return;
            }

            rotation = obstacleRoot.localRotation;
            Vector3 rotatedOffset = rotation * new Vector3(localOffset.x, localOffset.y, 0f);
            center = obstacleRoot.anchoredPosition + new Vector2(rotatedOffset.x, rotatedOffset.y);
        }
    }

    internal sealed class DLWOrbitalAutopilotRoute
    {
        private const float Clearance = 24f;
        private const float WaypointTolerance = 9f;
        private const float RecheckInterval = .5f;
        private const int RingSamples = 8;
        private const int MaxDetourObstacles = 12;
        private readonly List<Obstacle> geometry = new List<Obstacle>();
        private readonly List<Vector2> waypoints = new List<Vector2>();
        private readonly List<Vector2> routeSamples = new List<Vector2>(64);
        private Vector2 plannedDestination;
        private int waypointIndex;
        private float nextCheck;

        private readonly struct Obstacle
        {
            private readonly DLWOrbitalObstacle source;
            private readonly Vector2 actorHalfSize;
            internal Vector2 Center => source.NavigationCenter;
            internal Obstacle(DLWOrbitalObstacle source, Vector2 actorHalfSize)
            { this.source = source; this.actorHalfSize = actorHalfSize; }
            internal bool Contains(Vector2 point) => source.NavigationContains(point, actorHalfSize, Clearance);
            internal Vector2 Outside(Vector2 point, Vector2 from) =>
                source.NavigationOutside(point, from, actorHalfSize, Clearance);
            internal bool Blocks(Vector2 from, Vector2 to) =>
                source.NavigationBlocks(from, to, actorHalfSize, Clearance);
            internal void AppendSamples(List<Vector2> destination) =>
                source.AppendNavigationSamples(actorHalfSize, Clearance, destination, RingSamples * 2);
        }

        internal void Reset()
        {
            waypoints.Clear();
            waypointIndex = 0;
            nextCheck = float.NegativeInfinity;
        }

        internal bool Update(Vector2 from, Vector2 destination, float stopDistance,
            List<DLWOrbitalObstacle> obstacles, Vector2 actorHalfSize, Func<Vector2, Vector2> clamp,
            float now, out Vector2 steeringTarget)
        {
            steeringTarget = from;
            if ((destination - from).sqrMagnitude <= (stopDistance + 8f) * (stopDistance + 8f))
                return true;
            while (waypointIndex < waypoints.Count &&
                (waypoints[waypointIndex] - from).sqrMagnitude <= WaypointTolerance * WaypointTolerance)
                waypointIndex++;
            bool moved = (plannedDestination - destination).sqrMagnitude > 40f * 40f;
            if (waypoints.Count > 0 && waypointIndex == waypoints.Count && !moved) return true;
            if (now >= nextCheck || moved)
            {
                nextCheck = now + RecheckInterval;
                geometry.Clear();
                foreach (DLWOrbitalObstacle obstacle in obstacles)
                    if (obstacle != null && obstacle.IsActive)
                        geometry.Add(new Obstacle(obstacle, actorHalfSize));
                if (moved || waypointIndex >= waypoints.Count || !Clear(from, waypoints[waypointIndex]))
                    Plan(from, destination, stopDistance, clamp);
            }
            if (waypointIndex < waypoints.Count) steeringTarget = waypoints[waypointIndex];
            return false;
        }

        private void Plan(Vector2 from, Vector2 destination, float stopDistance, Func<Vector2, Vector2> clamp)
        {
            waypoints.Clear();
            waypointIndex = 0;
            plannedDestination = destination;
            Vector2 direct = ApproachPoint(destination, (from - destination).normalized, stopDistance, from, clamp);
            if (Clear(from, direct))
            {
                waypoints.Add(direct);
                return;
            }

            var nodes = new List<Vector2> { from };
            for (int i = 0; i < RingSamples; i++)
                nodes.Add(ApproachPoint(destination, SampleDirection(i), stopDistance, from, clamp));
            int detourCount = Mathf.Min(MaxDetourObstacles, geometry.Count);
            geometry.Sort((left, right) => DistanceToSegment(left.Center, from, direct)
                .CompareTo(DistanceToSegment(right.Center, from, direct)));
            for (int obstacleIndex = 0; obstacleIndex < detourCount; obstacleIndex++)
            {
                routeSamples.Clear();
                geometry[obstacleIndex].AppendSamples(routeSamples);
                for (int i = 0; i < routeSamples.Count; i++)
                {
                    Vector2 point = routeSamples[i];
                    if ((clamp(point) - point).sqrMagnitude < 1f && !geometry.Exists(value => value.Contains(point)))
                        nodes.Add(point);
                }
            }

            var distance = new float[nodes.Count];
            var previous = new int[nodes.Count];
            var visited = new bool[nodes.Count];
            for (int i = 0; i < nodes.Count; i++) { distance[i] = float.PositiveInfinity; previous[i] = -1; }
            distance[0] = 0f;
            for (int step = 0; step < nodes.Count; step++)
            {
                int current = -1;
                for (int i = 0; i < nodes.Count; i++)
                    if (!visited[i] && (current < 0 || distance[i] < distance[current])) current = i;
                if (current < 0 || float.IsPositiveInfinity(distance[current])) return;
                if (current > 0 && current <= RingSamples)
                {
                    for (int i = current; i > 0; i = previous[i]) waypoints.Add(nodes[i]);
                    waypoints.Reverse();
                    return;
                }
                visited[current] = true;
                for (int i = 1; i < nodes.Count; i++)
                {
                    if (visited[i]) continue;
                    float candidate = distance[current] + Vector2.Distance(nodes[current], nodes[i]);
                    if (candidate >= distance[i] || !Clear(nodes[current], nodes[i])) continue;
                    distance[i] = candidate;
                    previous[i] = current;
                }
            }
        }

        private Vector2 ApproachPoint(Vector2 destination, Vector2 direction, float stopDistance,
            Vector2 from, Func<Vector2, Vector2> clamp)
        {
            Vector2 point = clamp(destination + direction * stopDistance);
            foreach (Obstacle obstacle in geometry)
                if (obstacle.Contains(destination) && obstacle.Contains(point))
                    point = clamp(obstacle.Outside(point, from));
            return point;
        }

        private bool Clear(Vector2 from, Vector2 to)
        {
            foreach (Obstacle obstacle in geometry)
                if (obstacle.Blocks(from, to)) return false;
            return true;
        }

        private static Vector2 SampleDirection(int index)
        {
            float angle = index * (2f * Mathf.PI / RingSamples);
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        private static float DistanceToSegment(Vector2 point, Vector2 from, Vector2 to)
        {
            Vector2 delta = to - from;
            float fraction = Mathf.Clamp01(Vector2.Dot(point - from, delta) / Mathf.Max(.01f, delta.sqrMagnitude));
            return (point - (from + fraction * delta)).sqrMagnitude;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWPlayerCapsuleController : MonoBehaviour
    {
        private const string CapsuleResourcePath = "DynastyLegacy/dlw_player_emergency_capsule_v2";
        private const string CitizenCapsuleResourcePath =
            "DynastyLegacy/dlw_player_imperial_citizen_capsule_v1";
        private const string CitizenshipStatePath = "/imperial/citizenship";
        private const float SmoothTime = 0.16f;
        private const float CapsuleMaximumSpeed = 820f;
        private static readonly Vector2 CapsuleWorldSize = new Vector2(64f, 96f);
        internal static Vector2 StandardCapsuleWorldSize => CapsuleWorldSize;
        private static readonly Vector2 CapsuleCollisionHalfSize = new Vector2(25f, 35f);

        private readonly List<RaycastResult> uiRaycastResults = new List<RaycastResult>(8);
        private readonly List<DLWOrbitalObstacle> obstacles = new List<DLWOrbitalObstacle>(16);
        private bool recoveringFromObstacle;
        private Vector2 obstacleRecoveryTarget;
        private float nextObstacleRefreshAt;
        private float nextObstacleRecoverySearchAt;
        private RectTransform movementArea;
        private RectTransform capsuleRoot;
        private Image body;
        private Image engineGlow;
        private DLWPlayerCapsuleV23Visual capsuleV23Visual;
        private DLWAsyaCollectorV10Visual asyaCollectorVisual;
        private DLWImperialBiocargoV09Visual imperialBiocargoVisual;
        private DLWImperialWaterIceV06Visual imperialWaterIceVisual;
        private DLWMerkaV11Visual merkaVisual;
        private DLWCapsuleLightTrail lightTrail;
        private float maximumSpeed = CapsuleMaximumSpeed;
        private Vector2 collisionHalfSize = CapsuleCollisionHalfSize;
        private Vector2 targetPosition;
        private Vector2 velocity;
        private bool touchTracking;
        private bool singleTouchPending;
        private Vector2 singleTouchStart;
        private float singleTouchStartedAt;
        private bool mouseTracking;
        private readonly DLWDoubleTapGesture developerTeleportGesture = new DLWDoubleTapGesture();
        private string developerGestureSession;
        private bool hasInitialSpawnPosition;
        private Vector2 initialSpawnPosition;
        private float visualAngle;
        private Vector2 tractorAimTarget;
        private float tractorAimUntil;
        private bool movementLocked;
        private bool contractObserverMode;
        private Vector2 contractObserverTargetPosition;
        private Vector2 contractObserverVelocity;
        private float contractObserverTargetFacing;
        private float contractObserverSampleReceivedAt;
        private long contractObserverServerSampleMs;
        private float contractObserverPredictionWindow = .75f;
        private bool contractObserverHasSample;
        private Vector2 contractObserverSmoothingVelocity;
        private string contractObserverPresentationKey = string.Empty;
        private bool combatHeadingLocked;
        private float combatHeading;
        private float combatSpeedMultiplier = 1f;
        private Vector2 networkCorrectionOffset;
        private RectTransform navigationTarget;
        private readonly DLWOrbitalAutopilotRoute navigationRoute = new DLWOrbitalAutopilotRoute();
        private float navigationStopDistance;
        private string navigationTargetName = string.Empty;
        private static long flightCommandSequence;
        private long manualCommandSequence;
        private Vector2 manualCommandTarget;
        private bool hasManualCommand;
        private string manualCommandCharacter, manualCommandShip;
        private string lastFlightCommandMode;

        internal DLWFlightCommand CaptureFlightCommand()
        {
            string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            string ship = DLWPlayerShipHangarService.ActiveShip?.instanceId ?? string.Empty;
            if (manualCommandCharacter != character || manualCommandShip != ship) hasManualCommand = false;
            bool locked = !isActiveAndEnabled || IsMovementLocked || contractObserverMode || StationEntryTraversal != null;
            string mode = locked ? "locked" : IsAutoNavigating || DLWGlobalNavigationService.IsActive ? "auto" :
                hasManualCommand ? "manual" : "locked";
            if (mode != lastFlightCommandMode)
            {
                manualCommandSequence = ++flightCommandSequence;
                lastFlightCommandMode = mode;
            }
            Vector2 target = mode == "manual" ? manualCommandTarget : mode == "auto" ? targetPosition : CurrentPosition;
            return new DLWFlightCommand { characterId = character, shipInstanceId = ship, mode = mode,
                sequence = mode == "manual" ? manualCommandSequence : ++flightCommandSequence,
                targetX = target.x, targetY = target.y };
        }

        internal Vector2 CurrentPosition => capsuleRoot != null ? capsuleRoot.anchoredPosition : Vector2.zero;
        internal Vector2 CurrentVelocity => velocity;
        internal DLWAsyaCollectorV10Visual AsyaCollectorVisual => asyaCollectorVisual;
        internal float AudioMaximumSpeed => maximumSpeed * combatSpeedMultiplier * DLWCharacterEfficiencyService.Piloting;
        internal float CurrentFacing => visualAngle;
        internal void AimTractorAt(Vector2 target)
        {
            if (asyaCollectorVisual == null || !asyaCollectorVisual.IsSelected) return;
            tractorAimTarget = target;
            tractorAimUntil = Time.unscaledTime + .15f;
        }
        internal bool IsAutoNavigating => navigationTarget != null;
        internal bool IsUsingCapsule => DLWSpyContracts.UsesImperialQuestCapsule || DLWPlayerShipHangarService.ActiveShipDefinition == null;
        internal string NavigationTargetName => navigationTargetName;
        internal event Action<string> NavigationArrived;

        [Serializable]
        private sealed class CitizenshipVisualResponse
        {
            public bool success;
            public string status;
            public bool isCitizen;
        }

        internal static DLWPlayerCapsuleController Create(RectTransform parent)
        {
            if (parent == null)
                return null;

            Sprite capsuleSprite = global::DownloadedResources.Load<Sprite>(CapsuleResourcePath);
            if (capsuleSprite == null)
            {
                Debug.LogError("[DynastyLegacy] Player capsule sprite is missing: " + CapsuleResourcePath);
                return null;
            }

            GameObject rootObject = new GameObject("LocalPlayerCapsule", typeof(RectTransform));
            RectTransform root = rootObject.GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(64f, 96f);

            Image body = CreateSpriteLayer(root, "CapsuleBody", capsuleSprite, Color.white);
            body.rectTransform.sizeDelta = root.sizeDelta;

            DLWPlayerCapsuleController controller = rootObject.AddComponent<DLWPlayerCapsuleController>();
            controller.movementArea = parent;
            controller.capsuleRoot = root;
            controller.body = body;
            controller.engineGlow = null;
            controller.capsuleV23Visual = DLWPlayerCapsuleV23Visual.TryCreate(root, body);
            controller.asyaCollectorVisual = DLWAsyaCollectorV10Visual.TryCreate(root, body);
            controller.ApplyActiveShipVisual();
            controller.CreateLightTrail(parent);
            RectTransform uiRoot = parent.parent != null
                ? parent.parent.Find("SafeArea") as RectTransform
                : null;
            if (uiRoot != null)
            {
                DLWPlayerCombatRuntime.Create(parent, uiRoot, controller);
                DLWShipModuleBayWindow.Create(uiRoot);
            }
            DLWShipModuleVisualRuntime.Create(controller);
            DLWWorldAudioRuntime.BindPlayer(controller);
            return controller;
        }

        private void CreateLightTrail(RectTransform parent)
        {
            GameObject trailObject = new GameObject("CapsuleLightTrail", typeof(RectTransform), typeof(CanvasRenderer), typeof(DLWCapsuleLightTrail));
            RectTransform trailRect = trailObject.GetComponent<RectTransform>();
            trailRect.SetParent(parent, false);
            trailRect.anchorMin = new Vector2(0.5f, 0.5f);
            trailRect.anchorMax = new Vector2(0.5f, 0.5f);
            trailRect.pivot = new Vector2(0.5f, 0.5f);
            trailRect.anchoredPosition = Vector2.zero;
            trailRect.sizeDelta = DLWOrbitalSceneLayout.ResolveWorldHalfSize(parent) * 2f;
            trailRect.SetSiblingIndex(capsuleRoot.GetSiblingIndex());
            DLWCapsuleLightTrail trail = trailObject.GetComponent<DLWCapsuleLightTrail>();
            trail.raycastTarget = false;
            trail.Configure(capsuleRoot);
            lightTrail = trail;
        }

        private static Image CreateSpriteLayer(RectTransform parent, string name, Sprite sprite, Color color)
        {
            GameObject layerObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform layer = layerObject.GetComponent<RectTransform>();
            layer.SetParent(parent, false);
            layer.anchorMin = new Vector2(0.5f, 0.5f);
            layer.anchorMax = new Vector2(0.5f, 0.5f);
            layer.pivot = new Vector2(0.5f, 0.5f);
            layer.anchoredPosition = Vector2.zero;
            Image image = layerObject.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private void Start()
        {
            DLWPlayerShipHangarService.Changed += ApplyActiveShipVisual;
            DLWImperialCitizenshipVisualState.Changed += ApplyActiveShipVisual;
            ApplyActiveShipVisual();
            StartCoroutine(RefreshCitizenshipVisual());
            Canvas.ForceUpdateCanvases();
            if (movementArea == null || capsuleRoot == null)
                return;

            targetPosition = hasInitialSpawnPosition ? initialSpawnPosition : new Vector2(0f, -1050f);
            targetPosition = ClampToMovementArea(targetPosition);
            capsuleRoot.anchoredPosition = targetPosition;
            obstacles.Clear();
            obstacles.AddRange(movementArea.GetComponentsInChildren<DLWOrbitalObstacle>(true));
            // Keep the saved position until docking is restored or a speed-limited escape runs.
            targetPosition = capsuleRoot.anchoredPosition;
            visualAngle = 0f;
        }

        private string activeShipSpritePath;
        private Sprite activeShipSprite;
        internal Sprite CurrentVesselSprite => body != null ? body.sprite : activeShipSprite;

        internal void ApplyActiveShipVisual()
        {
            if (capsuleRoot == null || body == null)
                return;
            if (contractObserverMode)
                return;
            bool questCapsule = DLWSpyContracts.UsesImperialQuestCapsule;
            DLWPlayerShipDefinition definition = questCapsule ? null : DLWPlayerShipHangarService.ActiveShipDefinition;
            string spritePath = definition != null
                ? definition.SpriteResourcePath
                : questCapsule || DLWImperialCitizenshipVisualState.IsCitizen
                    ? CitizenCapsuleResourcePath
                    : CapsuleResourcePath;
            bool useVectorCapsule = definition == null && !questCapsule &&
                !DLWImperialCitizenshipVisualState.IsCitizen && spritePath == CapsuleResourcePath &&
                capsuleV23Visual != null && capsuleV23Visual.IsOperational;
            bool useAsyaCollectorVector = definition != null &&
                definition.Id == DLWPlayerShipCatalog.HiveScrapCollectorId &&
                asyaCollectorVisual != null && asyaCollectorVisual.IsOperational;
            capsuleV23Visual?.SetSelected(useVectorCapsule);
            asyaCollectorVisual?.SetSelected(useAsyaCollectorVector);
            body.enabled = !useVectorCapsule && !useAsyaCollectorVector;
            Sprite sprite = activeShipSpritePath == spritePath ? activeShipSprite : global::DownloadedResources.Load<Sprite>(spritePath);
            if (sprite == null)
            {
                Debug.LogWarning("[DynastyLegacy] Active player vessel sprite is missing: " + spritePath);
                return;
            }

            Vector2 worldSize = definition != null ? definition.WorldSize : CapsuleWorldSize;
            activeShipSpritePath = spritePath;
            activeShipSprite = sprite;
            if (body.sprite == sprite && capsuleRoot.sizeDelta == worldSize &&
                maximumSpeed == (definition != null ? definition.MaximumSpeed : CapsuleMaximumSpeed) &&
                collisionHalfSize == (definition != null ? definition.CollisionHalfSize : CapsuleCollisionHalfSize)) return;
            body.sprite = sprite;
            body.rectTransform.localRotation = Quaternion.identity;
            capsuleRoot.sizeDelta = worldSize;
            body.rectTransform.sizeDelta = worldSize;
            maximumSpeed = definition != null ? definition.MaximumSpeed : CapsuleMaximumSpeed;
            collisionHalfSize = definition != null ? definition.CollisionHalfSize : CapsuleCollisionHalfSize;
        }

        private IEnumerator RefreshCitizenshipVisual()
        {
            string token = ProfileService.GetCurrentSessionToken();
            if (string.IsNullOrWhiteSpace(token))
                yield break;

            using UnityWebRequest request = UnityWebRequest.Get(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, CitizenshipStatePath));
            ProfileService.ApplySessionAuthorization(request, token);
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success || request.downloadHandler == null)
                yield break;

            CitizenshipVisualResponse response;
            try
            {
                response = JsonUtility.FromJson<CitizenshipVisualResponse>(request.downloadHandler.text);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[DynastyLegacy] Citizenship capsule state parse failed: " +
                    exception.Message);
                yield break;
            }

            if (response == null || !response.success)
                yield break;
            bool citizen = response.isCitizen || string.Equals(response.status, "citizen",
                StringComparison.OrdinalIgnoreCase);
            DLWImperialCitizenshipVisualState.SetCitizen(citizen, true);
        }

        internal void SetContractObserverMode(bool active, string vehicleType,
            string contractSectorId = "", string contractWorkType = "", string contractPhase = "")
        {
            if (active && StationEntryTraversal != null) DLWStationEntryRuntime.CancelForCorrection(this);
            bool changed = contractObserverMode != active;
            contractObserverMode = active;
            // A normal heartbeat reports observerMode=false every time. Do not treat that
            // repeated state as an unlock command: SetMovementLocked also stops the ship
            // and would erase a tap-to-move target four times per second.
            if (changed)
                SetMovementLocked(active || StationEntryTraversal != null);
            else if (active && !movementLocked)
                SetMovementLocked(true);
            if (!active)
            {
                if (changed)
                {
                    imperialBiocargoVisual?.SetSelected(false);
                    imperialWaterIceVisual?.SetSelected(false);
                    merkaVisual?.SetSelected(false);
                    ApplyActiveShipVisual();
                    if (lightTrail != null) lightTrail.enabled = true;
                }
                contractObserverHasSample = false;
                contractObserverVelocity = Vector2.zero;
                contractObserverSmoothingVelocity = Vector2.zero;
                contractObserverPresentationKey = string.Empty;
                if (body != null) body.rectTransform.localRotation = Quaternion.identity;
                return;
            }

            capsuleV23Visual?.SetSelected(false);
            asyaCollectorVisual?.SetSelected(false);

            if (changed && capsuleRoot != null)
            {
                contractObserverTargetPosition = capsuleRoot.anchoredPosition;
                contractObserverTargetFacing = capsuleRoot.localEulerAngles.z;
                contractObserverSampleReceivedAt = Time.unscaledTime;
                contractObserverVelocity = Vector2.zero;
                contractObserverSmoothingVelocity = Vector2.zero;
                contractObserverHasSample = false;
                contractObserverServerSampleMs = 0L;
                contractObserverPredictionWindow = .75f;
            }

            string normalized = (vehicleType ?? string.Empty).Trim().ToLowerInvariant();
            string sector = (contractSectorId ?? string.Empty).Trim();
            string workType = (contractWorkType ?? string.Empty).Trim().ToLowerInvariant();
            string phase = (contractPhase ?? string.Empty).Trim().ToLowerInvariant();
            string presentationKey = normalized + "|" + sector + "|" + workType + "|" + phase;
            if (!changed && string.Equals(contractObserverPresentationKey, presentationKey,
                StringComparison.Ordinal))
                return;
            contractObserverPresentationKey = presentationKey;
            Vector2 size;
            float spriteRotation;
            string spritePath = ResolveContractObserverVisual(normalized, sector, workType, phase,
                out size, out spriteRotation);
            bool useImperialBiocargo = spritePath == "DynastyLegacy/dlw_agrarian_cargo_transport_v1";
            bool useImperialWaterIce = spritePath == "DynastyLegacy/dlw_ice_water_transport_clean_v2";
            imperialBiocargoVisual?.SetSelected(false);
            imperialWaterIceVisual?.SetSelected(false);
            merkaVisual?.SetSelected(false);
            Sprite sprite = global::DownloadedResources.Load<Sprite>(spritePath);
            if (sprite != null && body != null)
            {
                body.sprite = sprite;
                body.color = Color.white;
                body.rectTransform.localRotation = Quaternion.Euler(0f, 0f, spriteRotation);
                capsuleRoot.sizeDelta = size;
                body.rectTransform.sizeDelta = size;
                collisionHalfSize = size * 0.32f;
            }
            if (useImperialBiocargo && body != null)
            {
                imperialBiocargoVisual ??= DLWImperialBiocargoV09Visual.TryCreate(capsuleRoot, body);
                imperialBiocargoVisual?.SetSelected(true);
            }
            if (useImperialWaterIce && body != null)
            {
                imperialWaterIceVisual ??= DLWImperialWaterIceV06Visual.TryCreate(capsuleRoot, body);
                imperialWaterIceVisual?.SetSelected(true);
            }
            if (spritePath == DLWMerkaV11Visual.RestResource && body != null)
            {
                merkaVisual ??= DLWMerkaV11Visual.TryCreate(capsuleRoot, body);
                merkaVisual?.SetSelected(true);
            }
            if (lightTrail != null)
                lightTrail.enabled = (!useImperialBiocargo || imperialBiocargoVisual == null) &&
                    (!useImperialWaterIce || imperialWaterIceVisual == null);
        }

        private static string ResolveContractObserverVisual(string vehicleType, string sectorId,
            string workType, string contractPhase, out Vector2 size, out float spriteRotation)
        {
            spriteRotation = 0f;
            if (workType == "social")
            {
                DLWPlayerShipDefinition socialShip = DLWPlayerShipCatalog.Find(vehicleType);
                size = socialShip != null ? socialShip.WorldSize : CapsuleWorldSize;
                return socialShip != null ? socialShip.SpriteResourcePath :
                    DLWImperialCitizenshipVisualState.IsCitizen ? CitizenCapsuleResourcePath : CapsuleResourcePath;
            }
            bool patrolCapsuleApproach = workType == "patrol" &&
                (contractPhase == "to_patrol_transit" || contractPhase == "to_patrol_teleport" ||
                    contractPhase == "to_patrol_outpost" ||
                    contractPhase == "patrol_docking" || contractPhase == "patrol_emergency_exiting" ||
                    contractPhase == "patrol_emergency_return" || contractPhase == "patrol_emergency_refitting");
            if (patrolCapsuleApproach)
            {
                size = CapsuleWorldSize;
                return CapsuleResourcePath;
            }
            bool mining = vehicleType == "mining" || workType == "mining" ||
                contractPhase == "extracting" || contractPhase == "local_unloading";
            bool cargo = vehicleType == "cargo" || workType == "delivery" ||
                contractPhase == "loading" || contractPhase == "delivery_cycle";
            bool patrol = vehicleType == "patrol" || workType == "patrol" ||
                contractPhase.StartsWith("patrol", StringComparison.Ordinal);
            if (patrol)
            {
                size = new Vector2(250f, 264f);
                return DLWMerkaV11Visual.RestResource;
            }
            if (!mining && !cargo)
            {
                size = CapsuleWorldSize;
                return CapsuleResourcePath;
            }
            if (sectorId == "31")
            {
                if (mining)
                {
                    size = new Vector2(178f, 122f);
                    spriteRotation = -90f;
                    return "DynastyLegacy/dlw_env_cryo_ice_harvester_v3";
                }
                size = new Vector2(165f, 300f);
                return "DynastyLegacy/dlw_ice_water_transport_clean_v2";
            }
            if (sectorId == "33")
            {
                if (mining)
                {
                    size = new Vector2(150f, 170f);
                    return "DynastyLegacy/dlw_farmlands_harvest_capsule_v1";
                }
                size = new Vector2(155f, 235f);
                return "DynastyLegacy/dlw_agrarian_cargo_transport_v1";
            }
            size = mining ? new Vector2(150f, 150f) : new Vector2(185f, 185f);
            return mining ? "DynastyLegacy/dlw_resource_mining_ship_v1" :
                "DynastyLegacy/dlw_resource_cargo_ship_v1";
        }

        internal void ApplyContractObserverSample(Vector2 authoritativePosition, float authoritativeFacing,
            long serverSampleMs)
        {
            if (!contractObserverMode || capsuleRoot == null)
                return;
            Vector2 resolved = ClampToMovementArea(authoritativePosition);
            if (StationEntryTraversal != null)
            {
                DLWStationEntryRuntime.CancelForCorrection(this);
                capsuleRoot.anchoredPosition = ResolveObstacleCollisions(resolved);
                targetPosition = capsuleRoot.anchoredPosition;
                velocity = Vector2.zero;
                networkCorrectionOffset = Vector2.zero;
                return;
            }
            float now = Time.unscaledTime;
            if (contractObserverHasSample && serverSampleMs > 0 &&
                serverSampleMs <= contractObserverServerSampleMs) return;
            if (!contractObserverHasSample ||
                (resolved - capsuleRoot.anchoredPosition).sqrMagnitude > 2200f * 2200f)
            {
                capsuleRoot.anchoredPosition = resolved;
                contractObserverVelocity = Vector2.zero;
                contractObserverSmoothingVelocity = Vector2.zero;
                contractObserverHasSample = true;
                contractObserverPredictionWindow = .75f;
            }
            else
            {
                Vector2 delta = resolved - contractObserverTargetPosition;
                float arrivalInterval = now - contractObserverSampleReceivedAt;
                float sampleInterval = serverSampleMs > 0 && contractObserverServerSampleMs > 0
                    ? (serverSampleMs - contractObserverServerSampleMs) * .001f : arrivalInterval;
                Vector2 measuredVelocity = Vector2.ClampMagnitude(delta / Mathf.Max(.05f, sampleInterval), 1400f);
                contractObserverVelocity = Vector2.Lerp(contractObserverVelocity, measuredVelocity,
                    delta.sqrMagnitude > .0001f ? .55f : .8f);
                contractObserverPredictionWindow = Mathf.Lerp(contractObserverPredictionWindow,
                    Mathf.Clamp(arrivalInterval * 1.35f, .75f, 1.5f), .35f);
            }
            contractObserverSampleReceivedAt = now;
            contractObserverServerSampleMs = serverSampleMs;
            contractObserverTargetPosition = resolved;
            contractObserverTargetFacing = authoritativeFacing;
        }

        internal void ApplyStealthVisual(bool active)
        {
            if (body != null)
            {
                Color color = body.color;
                color.a = active ? 0.2f : 1f;
                body.color = color;
            }
            if (engineGlow != null)
                engineGlow.enabled = !active;
            capsuleV23Visual?.SetStealth(active);
            asyaCollectorVisual?.SetStealth(active);
            if (lightTrail != null)
                lightTrail.enabled = !active;
        }

        internal void SetInitialSpawnPosition(Vector2 position)
        {
            hasInitialSpawnPosition = true;
            initialSpawnPosition = ClampToMovementArea(position);
            targetPosition = initialSpawnPosition;
            velocity = Vector2.zero;
            if (capsuleRoot != null)
                capsuleRoot.anchoredPosition = initialSpawnPosition;
        }

        internal void SetMovementLocked(bool locked)
        {
            if (movementLocked == locked)
                return;
            hasManualCommand = false;
            movementLocked = locked;
            velocity = Vector2.zero;
            if (locked)
            {
                CancelAutoNavigation();
                capsuleV23Visual?.StowImmediate();
                asyaCollectorVisual?.TickMotion(false, 0f, .05f);
            }
            if (capsuleRoot != null)
                targetPosition = capsuleRoot.anchoredPosition;
        }

        internal bool NavigateTo(RectTransform target, string displayName, float stopDistance)
        {
            if (FirstStepGuidedFlight && !IsFirstStepFlightTarget(target)) return false;
            if (IsMovementLocked || movementArea == null || capsuleRoot == null || target == null ||
                target == capsuleRoot || target.IsChildOf(capsuleRoot))
                return false;

            navigationTarget = target;
            RefreshObstacles();
            navigationRoute.Reset();
            hasManualCommand = false;
            navigationTargetName = string.IsNullOrWhiteSpace(displayName) ? target.name : displayName.Trim();
            navigationStopDistance = Mathf.Clamp(stopDistance, 90f, 900f);
            touchTracking = false;
            mouseTracking = false;
            UpdateAutoNavigationTarget();
            return true;
        }

        internal void CancelAutoNavigation()
        {
            navigationTarget = null;
            navigationTargetName = string.Empty;
            navigationStopDistance = 0f;
            navigationRoute.Reset();
        }

        internal float GetAutoNavigationDistance()
        {
            if (navigationTarget == null || movementArea == null || capsuleRoot == null)
                return 0f;
            return Vector2.Distance(capsuleRoot.anchoredPosition, ResolveNavigationTargetPosition());
        }

        internal void SetVisualHeading(float angle)
        {
            visualAngle = angle;
            if (capsuleRoot != null)
                capsuleRoot.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        internal void SetCombatTargeting(bool active, float heading = 0f, float speedMultiplier = 1f)
        {
            combatHeadingLocked = active;
            combatHeading = heading;
            combatSpeedMultiplier = active ? Mathf.Clamp(speedMultiplier, 0.1f, 1f) : 1f;
            if (active)
                SetVisualHeading(heading);
        }

        internal void ApplyExternalImpulse(Vector2 impulse)
        {
            hasManualCommand = false;
            if (movementLocked || capsuleRoot == null)
                return;
            velocity += Vector2.ClampMagnitude(impulse, maximumSpeed * 0.72f);
            targetPosition = ClampToMovementArea(targetPosition + impulse * 0.34f);
        }

        internal void ApplyServerPositionCorrection(Vector2 authoritativePosition, bool immediate,
            bool preserveManualIntent = false)
        {
            if (capsuleRoot == null)
                return;
            bool resumeManual = preserveManualIntent && hasManualCommand && !IsMovementLocked &&
                !contractObserverMode && StationEntryTraversal == null;
            Vector2 resumeTarget = manualCommandTarget;
            if (!resumeManual)
                hasManualCommand = false;
            Vector2 resolved = ClampToMovementArea(authoritativePosition);
            // Rehydrate a saved berth before hull collision resolution pushes it outside.
            if (immediate && (DLWResidentialHiveRuntime.TryRestoreFromServer(this, resolved) ||
                DLWCrewTavernRuntime.TryRestoreFromServer(this, resolved)))
            {
                targetPosition = resumeManual ? ClampToMovementArea(resumeTarget) : capsuleRoot.anchoredPosition;
                velocity = Vector2.zero;
                networkCorrectionOffset = Vector2.zero;
                return;
            }
            if (StationEntryTraversal != null)
                DLWStationEntryRuntime.CancelForCorrection(this);
            Vector2 correction = resolved - capsuleRoot.anchoredPosition;
            if (immediate || recoveringFromObstacle || correction.sqrMagnitude > 900f * 900f)
            {
                // An instant hull projection is rejected by the authoritative speed limit.
                capsuleRoot.anchoredPosition = resolved;
                recoveringFromObstacle = false;
                targetPosition = resumeManual ? ClampToMovementArea(resumeTarget) : capsuleRoot.anchoredPosition;
                velocity = Vector2.zero;
                networkCorrectionOffset = Vector2.zero;
                return;
            }
            networkCorrectionOffset = correction;
        }

        private void Update()
        {
            if (movementArea == null || capsuleRoot == null)
                return;

            float visualDeltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            if (DLWOnlineWorldRuntime.DeveloperTeleportPending) { HoldPosition(); return; }
            if (!FirstStepGuidedFlight && ReadDeveloperTeleport())
            {
                capsuleV23Visual?.TickMotion(false, visualDeltaTime);
                capsuleV23Visual?.TickYaw(0f, visualDeltaTime);
                asyaCollectorVisual?.TickMotion(false, 0f, visualDeltaTime);
                return;
            }

            if (DLWGameplayModalGuard.HasFlightHold && !contractObserverMode)
            {
                HoldPosition();
                if (engineGlow != null)
                {
                    Color stopped = engineGlow.color;
                    stopped.a = .04f;
                    engineGlow.color = stopped;
                }
                return;
            }

            if (movementLocked || (DLWCollapsibleHudColumns.IsGuideTutorialActive && DLWGameplayModalGuard.HasVisibleModal))
            {
                singleTouchPending = touchTracking = mouseTracking = false;
                targetPosition = capsuleRoot.anchoredPosition;
                velocity = Vector2.zero;
                if (contractObserverMode && contractObserverHasSample)
                {
                    float observerDeltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                    float sinceSample = DLWOnlineWorldRuntime.EasePredictionTime(
                        Time.unscaledTime - contractObserverSampleReceivedAt, contractObserverPredictionWindow);
                    Vector2 predictedPosition = ClampToMovementArea(
                        contractObserverTargetPosition + contractObserverVelocity * sinceSample);
                    capsuleRoot.anchoredPosition = Vector2.SmoothDamp(capsuleRoot.anchoredPosition,
                        predictedPosition, ref contractObserverSmoothingVelocity, 0.1f, 1600f,
                        observerDeltaTime);
                    float desiredFacing = contractObserverTargetFacing;
                    if (contractObserverVelocity.sqrMagnitude > 4f)
                        desiredFacing = Mathf.Atan2(contractObserverVelocity.y,
                            contractObserverVelocity.x) * Mathf.Rad2Deg - 90f;
                    visualAngle = Mathf.LerpAngle(visualAngle, desiredFacing,
                        1f - Mathf.Exp(-observerDeltaTime * 8f));
                    capsuleRoot.localRotation = Quaternion.Euler(0f, 0f, visualAngle);
                }
                if (engineGlow != null)
                {
                    Color stopped = engineGlow.color;
                    stopped.a = contractObserverMode && contractObserverVelocity.sqrMagnitude > 4f
                        ? 0.2f : 0.04f;
                    engineGlow.color = stopped;
                }
                capsuleV23Visual?.TickMotion(false, visualDeltaTime);
                capsuleV23Visual?.TickYaw(0f, visualDeltaTime);
                asyaCollectorVisual?.TickMotion(false, 0f, visualDeltaTime);
                imperialBiocargoVisual?.SetSpeed(contractObserverMode
                    ? contractObserverVelocity.magnitude : 0f);
                imperialWaterIceVisual?.SetSpeed(contractObserverMode
                    ? contractObserverVelocity.magnitude : 0f);
                return;
            }

            if (RecoverFromObstacle())
            {
                bool recoveryMotion = (obstacleRecoveryTarget - capsuleRoot.anchoredPosition).sqrMagnitude > 4f;
                capsuleV23Visual?.TickMotion(recoveryMotion, visualDeltaTime);
                capsuleV23Visual?.TickYaw(0f, visualDeltaTime);
                asyaCollectorVisual?.TickMotion(velocity.sqrMagnitude > 4f,
                    velocity.magnitude / Mathf.Max(1f, maximumSpeed), visualDeltaTime);
                return;
            }

            if (!DLWPilotingService.CanControl(IsUsingCapsule ? null : DLWPlayerShipHangarService.ActiveShipDefinition?.Id, out _))
            { HoldPosition(); return; }
            EnsureSettings();
            if (FirstStepGuidedFlight)
            {
                // Suppress manual input without suppressing the legitimate autopilot route.
                singleTouchPending = touchTracking = mouseTracking = twinStickWasMoving = false;
                DLWVirtualShipControls.ResetInput();
                hasManualCommand = false;
                if (navigationTarget == null) { HoldPosition(); return; }
                if (!IsFirstStepFlightTarget(navigationTarget)) { HoldPosition(); return; }
            }
            else if (AppSettings.I != null && AppSettings.I.ShipControlStyle == ShipControlStyle.TwinStick)
                ReadTwinStick();
            else
                ReadPointer(AppSettings.I != null && AppSettings.I.ShipControlStyle == ShipControlStyle.TapToMove);
            UpdateAutoNavigationTarget();
            targetPosition = ClampToMovementArea(targetPosition);
            float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.10f);
            bool hasMotionIntent = (targetPosition - capsuleRoot.anchoredPosition).sqrMagnitude > 4f;
            capsuleV23Visual?.TickMotion(hasMotionIntent, visualDeltaTime);
            float deploymentSpeedFraction = capsuleV23Visual != null
                ? capsuleV23Visual.MaximumSpeedFraction : 1f;
            float effectiveMaximumSpeed = maximumSpeed * combatSpeedMultiplier *
                DLWCharacterEfficiencyService.Piloting * deploymentSpeedFraction;
            float headingBeforeMotion = visualAngle;
            int movementSteps = Mathf.Max(1, Mathf.CeilToInt(deltaTime / 0.05f));
            float stepTime = deltaTime / movementSteps;
            for (int step = 0; step < movementSteps; step++)
            {
                Vector2 next = Vector2.SmoothDamp(capsuleRoot.anchoredPosition, targetPosition, ref velocity,
                    SmoothTime, effectiveMaximumSpeed, stepTime);
                if (networkCorrectionOffset.sqrMagnitude > 0.04f)
                {
                    float correctionBlend = 1f - Mathf.Exp(-stepTime * 12f);
                    Vector2 correctionStep = networkCorrectionOffset * correctionBlend;
                    next += correctionStep;
                    networkCorrectionOffset -= correctionStep;
                }
                else
                {
                    networkCorrectionOffset = Vector2.zero;
                }
                Vector2 collisionResolved = ResolveObstacleCollisions(ClampToMovementArea(next));
                capsuleRoot.anchoredPosition = Vector2.MoveTowards(capsuleRoot.anchoredPosition,
                    collisionResolved, effectiveMaximumSpeed * stepTime);
            }

            if (combatHeadingLocked)
            {
                visualAngle = combatHeading;
                capsuleRoot.localRotation = Quaternion.Euler(0f, 0f, visualAngle);
            }
            else if (asyaCollectorVisual != null && asyaCollectorVisual.IsSelected &&
                Time.unscaledTime < tractorAimUntil &&
                (tractorAimTarget - capsuleRoot.anchoredPosition).sqrMagnitude > 1f)
            {
                Vector2 aim = tractorAimTarget - capsuleRoot.anchoredPosition;
                float desiredAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg - 90f;
                visualAngle = Mathf.LerpAngle(visualAngle, desiredAngle, 1f - Mathf.Exp(-deltaTime * 16f));
                capsuleRoot.localRotation = Quaternion.Euler(0f, 0f, visualAngle);
            }
            else if (velocity.sqrMagnitude > 36f)
            {
                float desiredAngle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg - 90f;
                visualAngle = Mathf.LerpAngle(visualAngle, desiredAngle, 1f - Mathf.Exp(-deltaTime * 9f));
                capsuleRoot.localRotation = Quaternion.Euler(0f, 0f, visualAngle);
            }

            if (engineGlow != null)
            {
                float speed01 = Mathf.Clamp01(velocity.magnitude / Mathf.Max(1f, effectiveMaximumSpeed));
                float pulse = Mathf.Sin(Time.unscaledTime * 5f) * 0.025f;
                Color color = engineGlow.color;
                color.a = 0.08f + speed01 * 0.2f + pulse;
                engineGlow.color = color;
            }
            capsuleV23Visual?.TickYaw(Mathf.DeltaAngle(headingBeforeMotion, visualAngle), visualDeltaTime);
            asyaCollectorVisual?.TickMotion(velocity.sqrMagnitude > 4f,
                velocity.magnitude / Mathf.Max(1f, effectiveMaximumSpeed), visualDeltaTime);
        }

        private bool ReadDeveloperTeleport()
        {
            if (DLWOrbitalZoomController.BlocksWorldPointer) { developerTeleportGesture.Reset(); return false; }
            string session = ProfileService.GetCurrentSessionToken();
            if (session != developerGestureSession) { developerTeleportGesture.Reset(); developerGestureSession=session; }
            if (ProfileService.I == null || !ProfileService.I.HasVerifiedOzkullarDeveloperSession ||
                movementLocked || contractObserverMode || StationEntryTraversal != null || IsInSafeZone ||
                DLWGameplayModalGuard.HasVisibleModal)
            { developerTeleportGesture.Reset(); return false; }
            var touchscreen=Touchscreen.current;
            int touches=0;
            if (touchscreen!=null) foreach(var touch in touchscreen.touches) if(touch.press.isPressed) touches++;
            if (touches>1) { developerTeleportGesture.Reset(); return false; }
            bool touchInput=touchscreen!=null && (touchscreen.primaryTouch.press.isPressed || touchscreen.primaryTouch.press.wasReleasedThisFrame);
            var mouse=Mouse.current;
            if(!touchInput && mouse==null)return false;
            Vector2 point=touchInput?touchscreen.primaryTouch.position.ReadValue():mouse.position.ReadValue();
            bool down=touchInput?touchscreen.primaryTouch.press.wasPressedThisFrame:mouse.leftButton.wasPressedThisFrame;
            bool up=touchInput?touchscreen.primaryTouch.press.wasReleasedThisFrame:mouse.leftButton.wasReleasedThisFrame;
            bool held=touchInput?touchscreen.primaryTouch.press.isPressed:mouse.leftButton.isPressed;
            if (!down && !up && !held) return false;
            if (IsOverInteractiveUi(point)) { developerTeleportGesture.Reset(); return false; }
            foreach(var hit in uiRaycastResults)
                if(hit.gameObject.GetComponentInParent<Selectable>()!=null || hit.gameObject.GetComponentInParent<IPointerClickHandler>()!=null)
                { developerTeleportGesture.Reset(); return false; }
            int device=touchInput?1:0;
            if(down)developerTeleportGesture.Begin(point.x,point.y,Time.unscaledTime,device);
            if(held)developerTeleportGesture.Move(point.x,point.y);
            if(!up || !developerTeleportGesture.End(point.x,point.y,Time.unscaledTime,device))return false;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(movementArea,point,null,out Vector2 target))return false;
            RefreshObstacles();
            target=ClampToMovementArea(ResolveObstacleCollisions(ClampToMovementArea(target)));
            return DLWOnlineWorldRuntime.TryDeveloperTeleport(target);
        }

        private void ReadPointer(bool tapToMove)
        {
            bool cameraGesture = DLWOrbitalZoomController.BlocksWorldPointer;
            if (cameraGesture || DLWGameplayModalGuard.HasVisibleModal)
            {
                bool wasSteering = touchTracking || mouseTracking;
                singleTouchPending = touchTracking = mouseTracking = false;
                // Keep an existing tap-to-move/autopilot destination. Only stop a live drag.
                if (cameraGesture && wasSteering && navigationTarget == null && hasManualCommand)
                { targetPosition = capsuleRoot.anchoredPosition; hasManualCommand = false; }
                return;
            }
            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen != null)
            {
                var touch = touchscreen.primaryTouch;
                Vector2 screenPosition = touch.position.ReadValue();
                if (touch.press.wasPressedThisFrame && !IsOverInteractiveUi(screenPosition))
                {
                    // Do not cancel a route on the first finger of a possible pinch.
                    singleTouchPending = true;
                    singleTouchStart = screenPosition;
                    singleTouchStartedAt = Time.unscaledTime;
                    touchTracking = false;
                }

                if (singleTouchPending && !touch.press.isPressed)
                {
                    singleTouchPending = false;
                    if (touch.press.wasReleasedThisFrame && !IsOverInteractiveUi(screenPosition))
                    {
                        CancelAutoNavigation();
                        SetTargetFromScreen(screenPosition);
                    }
                }
                if (singleTouchPending && touch.press.isPressed && !tapToMove &&
                    Time.unscaledTime - singleTouchStartedAt >= 0.12f &&
                    (screenPosition - singleTouchStart).sqrMagnitude >= 144f)
                {
                    singleTouchPending = false;
                    CancelAutoNavigation();
                    touchTracking = true;
                }
                if (!tapToMove && touchTracking && touch.press.isPressed)
                    SetTargetFromScreen(screenPosition);

                if (touchTracking && !touch.press.isPressed)
                    touchTracking = false;

                // Touch release is consumed here too, never as an emulated mouse tap.
                if (touch.press.isPressed || touchTracking || singleTouchPending || touch.press.wasReleasedThisFrame)
                    return;
            }

            Mouse mouse = Mouse.current;
            if (mouse == null)
                return;

            Vector2 mousePosition = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame && !IsOverInteractiveUi(mousePosition))
            {
                CancelAutoNavigation();
                mouseTracking = true;
                SetTargetFromScreen(mousePosition);
            }

            if (!tapToMove && mouseTracking && mouse.leftButton.isPressed)
                SetTargetFromScreen(mousePosition);

            if (mouseTracking && mouse.leftButton.wasReleasedThisFrame)
            {
                mouseTracking=false;
            }
        }

        private bool twinStickWasMoving;
        private Vector2 lastTwinStickDirection;

        private void ReadTwinStick()
        {
            if (DLWGameplayModalGuard.HasVisibleModal)
            {
                DLWVirtualShipControls.ResetInput();
                StopTwinStickMovement();
                return;
            }
            Vector2 movement = DLWVirtualShipControls.Movement;
            bool moving = movement.sqrMagnitude >= 0.04f;
            if (!moving)
            {
                StopTwinStickMovement();
                return;
            }
            CancelAutoNavigation();
            Vector2 direction = movement.normalized;
            if (!twinStickWasMoving || Vector2.Dot(direction, lastTwinStickDirection) < 0.995f ||
                (targetPosition - capsuleRoot.anchoredPosition).sqrMagnitude < 400f * 400f)
            {
                twinStickWasMoving = true;
                lastTwinStickDirection = direction;
                SetManualTarget(ClampToMovementArea(capsuleRoot.anchoredPosition + direction * 2600f));
            }
        }

        private void StopTwinStickMovement()
        {
            if (!twinStickWasMoving)
                return;
            twinStickWasMoving = false;
            lastTwinStickDirection = Vector2.zero;
            SetManualTarget(capsuleRoot.anchoredPosition);
        }

        private void SetTargetFromScreen(Vector2 screenPosition)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(movementArea, screenPosition, null, out Vector2 localPoint))
            {
                SetManualTarget(ClampToMovementArea(localPoint));
            }
        }

        private void SetManualTarget(Vector2 target)
        {
            if (FirstStepGuidedFlight) return;
            targetPosition = target;
            string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            string ship = DLWPlayerShipHangarService.ActiveShip?.instanceId ?? string.Empty;
            if (!hasManualCommand || manualCommandTarget != targetPosition ||
                manualCommandCharacter != character || manualCommandShip != ship)
                manualCommandSequence = ++flightCommandSequence;
            hasManualCommand = true;
            manualCommandTarget = targetPosition;
            manualCommandCharacter = character;
            manualCommandShip = ship;
        }

        private static void EnsureSettings()
        {
            if (AppSettings.I == null)
                new GameObject("AppSettings").AddComponent<AppSettings>();
        }

        private void UpdateAutoNavigationTarget()
        {
            if (navigationTarget == null)
                return;
            if (!navigationTarget.gameObject.activeInHierarchy ||
                navigationTarget.gameObject.scene != gameObject.scene)
            {
                CancelAutoNavigation();
                return;
            }

            Vector2 destination = ResolveNavigationTargetPosition();
            Vector2 position = capsuleRoot.anchoredPosition;
            if (navigationRoute.Update(position, destination, navigationStopDistance, obstacles, collisionHalfSize,
                ClampToMovementArea, Time.unscaledTime, out targetPosition))
            {
                string arrivedAt = navigationTargetName;
                targetPosition = capsuleRoot.anchoredPosition;
                velocity = Vector2.zero;
                CancelAutoNavigation();
                NavigationArrived?.Invoke(arrivedAt);
                return;
            }

        }

        private Vector2 ResolveNavigationTargetPosition()
        {
            Vector3 worldCenter = navigationTarget.TransformPoint(navigationTarget.rect.center);
            Vector3 localCenter = movementArea.InverseTransformPoint(worldCenter);
            return ClampToMovementArea(new Vector2(localCenter.x, localCenter.y));
        }

        private bool IsOverInteractiveUi(Vector2 screenPosition)
        {
            if (EventSystem.current == null)
                return false;

            uiRaycastResults.Clear();
            PointerEventData eventData = new PointerEventData(EventSystem.current) { position = screenPosition };
            EventSystem.current.RaycastAll(eventData, uiRaycastResults);
            for (int i = 0; i < uiRaycastResults.Count; i++)
            {
                Transform hit = uiRaycastResults[i].gameObject.transform;
                if (hit.GetComponentInParent<DLWWorldInteractionTarget>() != null)
                    return true;
                if(hit.GetComponentInParent<DLWStationSelectionHit>()!=null)return true;
                if (movementArea != null && hit.IsChildOf(movementArea))
                    continue;
                if (DLWGameplayModalGuard.HasVisibleModal ||
                    hit.GetComponentInParent<Selectable>() != null ||
                    hit.GetComponentInParent<IPointerClickHandler>() != null ||
                    hit.GetComponentInParent<IPointerDownHandler>() != null ||
                    hit.GetComponentInParent<IDragHandler>() != null)
                    return true;
            }

            return false;
        }

        private Vector2 ClampToMovementArea(Vector2 position)
        {
            Vector2 worldHalfSize = DLWOrbitalSceneLayout.ResolveWorldHalfSize(movementArea);
            Vector2 travelHalfSize = new Vector2(
                Mathf.Max(120f, worldHalfSize.x - 120f),
                Mathf.Max(120f, worldHalfSize.y - 120f));
            position.x = Mathf.Clamp(position.x, -travelHalfSize.x, travelHalfSize.x);
            position.y = Mathf.Clamp(position.y, -travelHalfSize.y, travelHalfSize.y);
            return position;
        }

        private Vector2 ResolveObstacleCollisions(Vector2 position)
        {
            if (obstacles.Count == 0)
                return position;

            for (int pass = 0; pass < 8; pass++)
            {
                bool resolvedAny = false;
                for (int i = 0; i < obstacles.Count; i++)
                {
                    DLWOrbitalObstacle obstacle = obstacles[i];
                    if (obstacle == null || !obstacle.IsActive)
                        continue;

                    if (obstacle.ResolveCollision(ref position, collisionHalfSize, ref velocity, true))
                        resolvedAny = true;
                }

                if (!resolvedAny)
                    break;
            }
            return ClampToMovementArea(position);
        }

        private bool IsInsideObstacle(Vector2 position)
        {
            for (int i = 0; i < obstacles.Count; i++)
            {
                var obstacle = obstacles[i];
                Vector2 probe = position, ignoredVelocity = Vector2.zero;
                if (obstacle != null && obstacle.ResolveCollision(ref probe, collisionHalfSize + Vector2.one * 2f,
                    ref ignoredVelocity, true)) return true;
            }
            return false;
        }

        private bool RecoverFromObstacle()
        {
            // Runtime stations may be created after Start. No scene searches every frame.
            if (Time.unscaledTime >= nextObstacleRefreshAt)
            {
                RefreshObstacles();
                nextObstacleRefreshAt = Time.unscaledTime + 1f;
            }
            Vector2 position = capsuleRoot.anchoredPosition;
            if (!IsInsideObstacle(position))
            {
                recoveringFromObstacle = false;
                return false;
            }
            if (!recoveringFromObstacle || IsInsideObstacle(obstacleRecoveryTarget))
            {
                if (Time.unscaledTime < nextObstacleRecoverySearchAt)
                {
                    velocity = Vector2.zero;
                    targetPosition = position;
                    hasManualCommand = false;
                    return true;
                }
                Vector2 candidate = ResolveObstacleCollisions(position);
                Vector2 direction = candidate - position;
                if (direction.sqrMagnitude > 0.001f)
                    candidate = ClampToMovementArea(candidate + direction.normalized * 8f);
                bool found = !IsInsideObstacle(candidate);
                // Overlapping hulls / sector borders: bounded search, accept only a free endpoint.
                float limit = DLWOrbitalSceneLayout.ResolveWorldHalfSize(movementArea).magnitude * 2f;
                for (float distance = 32f; !found && distance <= limit; distance *= 1.6f)
                {
                    for (int ray = 0; ray < 24; ray++)
                    {
                        float angle = ray * Mathf.PI / 12f;
                        candidate = ClampToMovementArea(position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance);
                        if (IsInsideObstacle(candidate)) continue;
                        found = true;
                        break;
                    }
                }
                if (!found)
                {
                    nextObstacleRecoverySearchAt = Time.unscaledTime + 0.5f;
                    velocity = Vector2.zero;
                    targetPosition = position;
                    hasManualCommand = false;
                    return true;
                }
                obstacleRecoveryTarget = candidate;
                recoveringFromObstacle = true;
            }
            hasManualCommand = false;
            networkCorrectionOffset = Vector2.zero;
            velocity = Vector2.zero;
            // Leave headroom for heartbeat timing; never teleport through server speed validation.
            float speed = maximumSpeed * combatSpeedMultiplier * DLWCharacterEfficiencyService.Piloting * 0.5f;
            capsuleRoot.anchoredPosition = Vector2.MoveTowards(position, obstacleRecoveryTarget,
                speed * Mathf.Min(Time.unscaledDeltaTime, 0.05f));
            targetPosition = capsuleRoot.anchoredPosition;
            return true;
        }

        internal void HoldPosition()
        {
            hasManualCommand = false;
            if (capsuleRoot == null)
                return;
            CancelAutoNavigation();
            targetPosition = capsuleRoot.anchoredPosition;
            velocity = Vector2.zero;
            touchTracking = false;
            mouseTracking = false;
            float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            capsuleV23Visual?.TickMotion(false, deltaTime);
            capsuleV23Visual?.TickYaw(0f, deltaTime);
            asyaCollectorVisual?.TickMotion(false, 0f, deltaTime);
        }

        internal bool IsInSafeZone { get; private set; }
        private bool IsFirstStepFlightTarget(RectTransform target) => target != null &&
            (target.name == "SlumsHive01" || DLWStationEntryRuntime.IsFirstHiveTutorialApproach(this,target));

        private bool FirstStepGuidedFlight => gameObject.scene.name == "DLW_ShadowsQuarter" &&
            !contractObserverMode && DLWMissingChildQuest.FirstStepPending;

        internal bool IsMovementLocked => movementLocked || DLWGameplayModalGuard.HasFlightHold;
        private RectTransform stationEntryTraversal;
        internal RectTransform StationEntryTraversal
        {
            get => stationEntryTraversal;
            set { stationEntryTraversal = value; networkCorrectionOffset = Vector2.zero; }
        }

        private Vector2 hiveApproachSide = Vector2.down;

        internal void EnterHiveSafeZone(RectTransform hive)
        {
            if (capsuleRoot == null || hive == null)
                return;

            if (hive.gameObject.scene.name == "DLW_ShadowsQuarter")
            {
                var direction = (Vector2)hive.InverseTransformPoint(capsuleRoot.position) - hive.rect.center;
                hiveApproachSide = direction.sqrMagnitude > 1f ? direction.normalized : Vector2.down;
            }
            capsuleRoot.anchoredPosition = hive.anchoredPosition;
            targetPosition = capsuleRoot.anchoredPosition;
            velocity = Vector2.zero;
            touchTracking = false;
            mouseTracking = false;
            IsInSafeZone = true;
            capsuleV23Visual?.StowImmediate();

            // Капсула остаётся в мире, но рисуется под текстурой улья — визуально она залетает внутрь.
            capsuleRoot.SetSiblingIndex(Mathf.Max(0, hive.GetSiblingIndex()));
            enabled = false;
        }

        internal void ExitHiveSafeZone(RectTransform hive)
        {
            if (capsuleRoot == null || hive == null)
                return;

            Vector2 exitPosition = hive.anchoredPosition + (Vector2)(hive.localRotation * (Vector2.down * 720f));
            if (hive.gameObject.scene.name == "DLW_ShadowsQuarter")
            {
                float edge = 1f / Mathf.Max(Mathf.Abs(hiveApproachSide.x) / Mathf.Max(1f, hive.rect.width * .5f),
                    Mathf.Abs(hiveApproachSide.y) / Mathf.Max(1f, hive.rect.height * .5f));
                Vector2 center = capsuleRoot.parent.InverseTransformPoint(hive.TransformPoint(hive.rect.center));
                Vector2 boundary = capsuleRoot.parent.InverseTransformPoint(hive.TransformPoint(hive.rect.center + hiveApproachSide * edge));
                exitPosition = boundary + (boundary - center).normalized * 180f;
            }
            capsuleRoot.anchoredPosition = ClampToMovementArea(exitPosition);
            targetPosition = capsuleRoot.anchoredPosition;
            velocity = Vector2.zero;
            touchTracking = false;
            mouseTracking = false;
            capsuleRoot.SetAsLastSibling();
            IsInSafeZone = false;
            enabled = true;
        }

        internal void RefreshObstacles()
        {
            obstacles.Clear();
            if (movementArea != null)
                movementArea.GetComponentsInChildren(true, obstacles);
        }

        private void OnDestroy()
        {
            DLWPlayerShipHangarService.Changed -= ApplyActiveShipVisual;
            DLWImperialCitizenshipVisualState.Changed -= ApplyActiveShipVisual;
        }
    }

    [DefaultExecutionOrder(-150)]
    [DisallowMultipleComponent]
    internal sealed partial class DLWOrbitalZoomController : MonoBehaviour
    {
        private const string LegacyZoomPreferenceKey = "DynastyLegacy.OrbitalZoomLevel";
        private const string ZoomPreferenceKey = "DynastyLegacy.OrbitalZoomLevel.V2";
        private const int SectorLevel = 0;
        private const int FarLevel = 1;
        private const int MediumLevel = 2;
        private const int NearLevel = 3;
        private const int DetailLevel = 5;
        private static readonly float[] ZoomScales = { 0f, 0.42f, 0.68f, 1f, 1.8f, 3f };
        private static readonly string[] ZoomLabels = { "ВЕСЬ\nСЕКТОР", "ОЧЕНЬ\nДАЛЕКО", "СРЕДНЕ", "БЛИЗКО", "КРУПНО", "ДЕТАЛЬНО" };

        private RectTransform worldRoot;
        private TMP_Text levelText;
        private Button zoomOutButton;
        private Button zoomInButton;
        private RectTransform playerCapsule;
        private int level = NearLevel;
        private float currentScale = 1f;
        private float scaleVelocity;
        private Vector2 cameraVelocity;
        private readonly Vector3[] selectedStationCorners = new Vector3[4];
        private RectTransform selectedStationFocus;
        private bool selectedStationAutoFit,selectedStationRestoreCaptured;
        private int selectedStationRestoreLevel;
        internal Vector2? QuestCameraFocus { get; set; }
        internal RectTransform SelectedStationFocus
        {
            get=>selectedStationFocus;
            set
            {
                if(selectedStationFocus==value)return;
                if(value!=null)
                {
                    if(!selectedStationRestoreCaptured){selectedStationRestoreLevel=level;selectedStationRestoreCaptured=true;}
                    selectedStationFocus=value;selectedStationAutoFit=true;
                }
                else
                {
                    selectedStationFocus=null;selectedStationAutoFit=false;
                    if(selectedStationRestoreCaptured){level=selectedStationRestoreLevel;selectedStationRestoreCaptured=false;}
                }
                RefreshControls();
            }
        }

        internal void FrameShipForStationApproach()
        {
            SelectedStationFocus = null;
            level = NearLevel;
            RefreshControls();
        }

        internal void PrepareStationLessonOverview()
        {
            SelectedStationFocus = null;
            level = SectorLevel;
            currentScale = GetTargetScale();
            scaleVelocity = 0f;
            worldRoot.localScale = Vector3.one * currentScale;
            RefreshControls();
        }

        internal static void Create(RectTransform worldObjectsRoot, RectTransform uiRoot)
        {
            if (worldObjectsRoot == null || uiRoot == null)
                return;

            DLWOrbitalSceneLayout.CreateWorldBackground(worldObjectsRoot);
            DLWOrbitalZoomController controller = worldObjectsRoot.gameObject.AddComponent<DLWOrbitalZoomController>();
            controller.worldRoot = worldObjectsRoot;
            controller.InitializeGestureViewport(uiRoot);
            controller.level = LoadInitialLevel();
            controller.currentScale = controller.GetTargetScale();
            controller.worldRoot.localScale = Vector3.one * controller.currentScale;
            DLWPlayerCapsuleController capsule = worldObjectsRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            controller.playerCapsule = capsule != null ? capsule.transform as RectTransform : null;
            DLWOrbitalParallaxBackground.Install(worldObjectsRoot);
            // Pinch/wheel replace the old camera launcher and +/- controls.
            DLWOrbitalTransitSystem.Create(worldObjectsRoot, uiRoot, SceneManager.GetActiveScene().name);
            DLWMissingChildQuest.Install(worldObjectsRoot, uiRoot);
            DLWCollapsibleHudColumns.Create(uiRoot);
            DLWObjectNavigationRuntime.Create(worldObjectsRoot, uiRoot);
            DLWCharacterSwitcherRuntime.Create(uiRoot);
            DLWLineageAchievementsRuntime.Create(uiRoot, worldObjectsRoot);
            DLWQuestLogRuntime.Create(uiRoot, worldObjectsRoot);
            DLWWorkContractHudRuntime.Create(uiRoot);
            DLWImperialMapOverlayLauncher.Create(uiRoot, worldObjectsRoot, SceneManager.GetActiveScene().name);
            DLWDynastyOverviewRuntime.Create(uiRoot, worldObjectsRoot);
        }

        private void BuildControls(RectTransform uiRoot)
        {
            RectTransform controls = new GameObject("OrbitalZoomControls", typeof(RectTransform)).GetComponent<RectTransform>();
            controls.SetParent(uiRoot, false);
            controls.anchorMin = new Vector2(0.74f, 0.025f);
            controls.anchorMax = new Vector2(0.975f, 0.082f);
            controls.offsetMin = Vector2.zero;
            controls.offsetMax = Vector2.zero;

            zoomOutButton = CreateZoomButton(controls, "ZoomOut", "−", new Vector2(0f, 0f), new Vector2(0.2f, 1f), ZoomOut);
            levelText = CreateZoomText(controls, "ZoomLevel", new Vector2(0.22f, 0f), new Vector2(0.78f, 1f));
            zoomInButton = CreateZoomButton(controls, "ZoomIn", "+", new Vector2(0.8f, 0f), new Vector2(1f, 1f), ZoomIn);
            DLWCollapsibleHudColumns.PlaceZoom(uiRoot, controls);
        }

        private static Button CreateZoomButton(RectTransform parent, string name, string label, Vector2 min, Vector2 max,
            UnityEngine.Events.UnityAction action)
        {
            GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.015f, 0.035f, 0.045f, 0.82f);
            Outline outline = buttonObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.2f, 0.88f, 1f, 0.68f);
            outline.effectDistance = new Vector2(1f, -1f);
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);

            TMP_Text text = CreateZoomText(rect, "Label", Vector2.zero, Vector2.one);
            text.text = label;
            text.fontSize = 24f;
            text.color = new Color(0.74f, 0.94f, 1f, 1f);
            return button;
        }

        private static TMP_Text CreateZoomText(RectTransform parent, string name, Vector2 min, Vector2 max)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
            text.fontSize = 14f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.68f, 0.78f, 0.82f, 0.9f);
            text.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(text);
            return text;
        }

        private void Update()
        {
            ReadZoomInput();
            if (zoomSavePending && !pinchLatched && Time.unscaledTime >= saveZoomAt) SaveZoomPreference();
            float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            currentScale = Mathf.SmoothDamp(currentScale, GetTargetScale(), ref scaleVelocity, 0.16f, 6f, deltaTime);
            Vector3 nextScale = Vector3.one * currentScale;
            if ((worldRoot.localScale - nextScale).sqrMagnitude > 0.000001f)
                worldRoot.localScale = nextScale;
            FollowPlayer(deltaTime);
        }

        private static int LoadInitialLevel()
        {
            if (PlayerPrefs.HasKey(ZoomPreferenceKey))
                return Mathf.Clamp(PlayerPrefs.GetInt(ZoomPreferenceKey, NearLevel), SectorLevel, DetailLevel);

            // В старой версии было три уровня с индексами 0..2. Сдвигаем их на один,
            // чтобы сохранённый масштаб игрока не превратился в новый обзор всего сектора.
            if (PlayerPrefs.HasKey(LegacyZoomPreferenceKey))
                return Mathf.Clamp(PlayerPrefs.GetInt(LegacyZoomPreferenceKey, NearLevel - 1) + 1,
                    FarLevel, NearLevel);
            return NearLevel;
        }

        private float GetTargetScale()
        {
            if (QuestCameraFocus.HasValue) return ZoomScales[NearLevel];
            if(SelectedStationFocus!=null&&selectedStationAutoFit)return GetSelectedStationFitScale();
            if (level != SectorLevel || worldRoot == null)
                return ZoomScales[Mathf.Clamp(level, SectorLevel, DetailLevel)];

            Vector2 viewportSize = worldRoot.rect.size;
            Vector2 worldSize = DLWOrbitalSceneLayout.ResolveWorldHalfSize(worldRoot) * 2f;
            if (viewportSize.x <= 1f || viewportSize.y <= 1f)
                return 0.125f;
            // Заполняем экран одним полотном. Соотношение мира почти равно 16:9,
            // поэтому срезается только технический край за пределами игровой зоны.
            float coverScale = Mathf.Max(viewportSize.x / worldSize.x, viewportSize.y / worldSize.y);
            return Mathf.Clamp(coverScale * 1.005f, 0.04f, 0.3f);
        }

        private void FollowPlayer(float deltaTime)
        {
            if (playerCapsule == null)
                return;

            float verticalOffset = -worldRoot.rect.height * 0.12f;
            Vector2 focus=QuestCameraFocus??(SelectedStationFocus!=null
                ?(Vector2)worldRoot.InverseTransformPoint(SelectedStationFocus.TransformPoint(SelectedStationFocus.rect.center))
                :playerCapsule.anchoredPosition);
            Vector2 desiredPosition = new Vector2(0f, verticalOffset) - focus * currentScale;
            desiredPosition = ClampCameraToWorld(desiredPosition);
            Vector2 nextPosition = Vector2.SmoothDamp(
                worldRoot.anchoredPosition, desiredPosition, ref cameraVelocity, 0.22f, 9000f, deltaTime);
            nextPosition = ClampCameraToWorld(nextPosition);
            if ((worldRoot.anchoredPosition - nextPosition).sqrMagnitude > 0.01f)
                worldRoot.anchoredPosition = nextPosition;
        }

        private Vector2 ClampCameraToWorld(Vector2 desiredPosition)
        {
            Vector2 worldHalfSize = DLWOrbitalSceneLayout.ResolveWorldHalfSize(worldRoot);
            Vector2 viewportHalfSize = worldRoot.rect.size * 0.5f;
            float horizontalLimit = Mathf.Max(0f, worldHalfSize.x * currentScale - viewportHalfSize.x);
            float verticalLimit = Mathf.Max(0f, worldHalfSize.y * currentScale - viewportHalfSize.y);
            desiredPosition.x = Mathf.Clamp(desiredPosition.x, -horizontalLimit, horizontalLimit);
            desiredPosition.y = Mathf.Clamp(desiredPosition.y, -verticalLimit, verticalLimit);
            return desiredPosition;
        }

        private void ZoomOut() => SetLevel(level - 1);
        private void ZoomIn() => SetLevel(level + 1);

        private float GetSelectedStationFitScale()
        {
            if(SelectedStationFocus==null||worldRoot==null)return ZoomScales[Mathf.Clamp(level,SectorLevel,DetailLevel)];
            SelectedStationFocus.GetWorldCorners(selectedStationCorners);
            Vector2 min=new Vector2(float.PositiveInfinity,float.PositiveInfinity),max=new Vector2(float.NegativeInfinity,float.NegativeInfinity);
            for(int i=0;i<4;i++){Vector2 point=worldRoot.InverseTransformPoint(selectedStationCorners[i]);min=Vector2.Min(min,point);max=Vector2.Max(max,point);}
            Vector2 size=Vector2.Max(max-min,Vector2.one*120f);Vector2 viewport=worldRoot.rect.size*.78f;
            return Mathf.Clamp(Mathf.Min(viewport.x/size.x,viewport.y/size.y),ZoomScales[FarLevel],ZoomScales[4]);
        }

        private int NearestZoomLevel(float scale)
        {
            int best=SectorLevel;float distance=float.PositiveInfinity;
            for(int i=SectorLevel;i<=DetailLevel;i++)
            {
                float candidate=i==SectorLevel?GetSectorScale():ZoomScales[i];
                float next=Mathf.Abs(candidate-scale);if(next<distance){distance=next;best=i;}
            }
            return best;
        }

        private float GetSectorScale()
        {
            if(worldRoot==null)return .125f;
            Vector2 viewportSize=worldRoot.rect.size;
            Vector2 worldSize=DLWOrbitalSceneLayout.ResolveWorldHalfSize(worldRoot)*2f;
            if(viewportSize.x<=1f||viewportSize.y<=1f)return .125f;
            return Mathf.Clamp(Mathf.Max(viewportSize.x/worldSize.x,viewportSize.y/worldSize.y)*1.005f,.04f,.3f);
        }

        private void SetLevel(int requestedLevel)
        {
            bool temporarySelection=SelectedStationFocus!=null;
            if(temporarySelection&&selectedStationAutoFit&&requestedLevel!=level)
            {
                int direction=requestedLevel>level?1:-1;
                requestedLevel=NearestZoomLevel(GetSelectedStationFitScale())+direction;
            }
            int nextLevel = Mathf.Clamp(requestedLevel, SectorLevel, DetailLevel);
            if (nextLevel == level && !selectedStationAutoFit)
                return;

            int previousLevel = level;
            selectedStationAutoFit=false;
            DLWCollapsibleHudColumns.NotifyGuideZoom(nextLevel > level);
            level = nextLevel;
            if(!temporarySelection)
            {
                PlayerPrefs.SetInt(ZoomPreferenceKey, level);
                zoomSavePending = true;
                saveZoomAt = Time.unscaledTime + 0.35f;
            }
            RefreshControls();
            UserZoomChanged?.Invoke(previousLevel, nextLevel);
        }

        private void RefreshControls()
        {
            int controlsLevel=SelectedStationFocus!=null&&selectedStationAutoFit
                ?NearestZoomLevel(GetSelectedStationFitScale()):level;
            if (levelText != null)
                levelText.text = ZoomLabels[controlsLevel];
            if (zoomOutButton != null)
                zoomOutButton.interactable = controlsLevel > SectorLevel;
            if (zoomInButton != null)
                zoomInButton.interactable = controlsLevel < DetailLevel;
        }
    }
 

    internal sealed class DLWSalvageInventoryState
    {
        internal const string EmptyResourceId = "";
        internal const string MetalScrapResourceId = "metal_scrap";
        internal const string AsyaRangeContainerResourceId = "asya_range_container";
        internal const string AsyaRangeContainerIconPath = "DynastyLegacy/dlw_quest_asya_heavy_container_v2";
        internal const string StoneResourceId = "stone";
        internal const string MetalOreResourceId = "metal_ore";
        internal const string NeodymiumOreResourceId = "neodymium_ore";
        internal const string MineralRegolithResourceId = "mineral_regolith";
        internal const string ConstructionStoneResourceId = "construction_stone";
        internal const string MetalConcentrateResourceId = "metal_concentrate";
        internal const string MineralConcentrateResourceId = "mineral_concentrate";
        internal const string NeodymiumConcentrateResourceId = "neodymium_concentrate";
        internal const string WaterIceResourceId = "water_ice";
        internal const string GasClathrateIceResourceId = "gas_clathrate_ice";
        internal const string AmmoniaCryoIceResourceId = "ammonia_cryo_ice";
        internal const string PurifiedTechnicalWaterResourceId = "purified_technical_water";
        internal const string FuelGasConcentrateResourceId = "fuel_gas_concentrate";
        internal const string AmmoniaRefrigerantResourceId = "ammonia_refrigerant";
        internal const string CompressedOxygenResourceId = "compressed_oxygen";
        internal const string ExpeditionRationResourceId = "expedition_ration";
        internal const string StandardEnergyCellResourceId = "standard_energy_cell";
        internal const string CropBiomassResourceId = "crop_biomass";
        internal const string MedicinalBiomassResourceId = "medicinal_biomass";
        internal const string TechnicalBiomassResourceId = "technical_biomass";
        internal const string FoodResourceId = "food";
        internal const string MedicinalConcentrateResourceId = "medicinal_concentrate";
        internal const string PlantFiberResourceId = "plant_fiber";
        internal const string RepairKitResourceId = "repair_kit";
        internal const string OutpostBlueprintResourceId = "blueprint_outpost";
        // Legacy network snapshot width. Player ships may expose more local cargo slots.
        internal const int SlotCount = 4;
        internal const int MaximumCargoSlotCount = 8;
        internal const int StackCapacity = 25;
        internal const int MaximumWeight = 120;
        internal const int ShelterMetalCost = 100;
        internal const int ShelterConstructionSeconds = 60;
        internal const int ShelterLifetimeSeconds = 24 * 60 * 60;
        internal const int ShelterRepairMetalCost = 25;
        internal const int ShelterStorageSlotCount = 8;
        internal const int ShelterStorageCapacity = ShelterStorageSlotCount * StackCapacity;

        private const string SlotKeyPrefix = "DynastyLegacy.Slums.SalvageSlot.";
        private const string SlotResourceKeyPrefix = "DynastyLegacy.CapsuleCargo.ResourceSlot.";
        private const string SlotGridXKeyPrefix = "DynastyLegacy.CapsuleCargo.GridX.";
        private const string SlotGridYKeyPrefix = "DynastyLegacy.CapsuleCargo.GridY.";
        private const string SlotGridRotationKeyPrefix = "DynastyLegacy.CapsuleCargo.GridRotation.";
        private const string ShelterBuiltKey = "DynastyLegacy.Slums.TemporaryShelterBuilt";
        private const string ShelterHiveKey = "DynastyLegacy.Slums.TemporaryShelterHive";
        private const string ShelterConstructionEndKey = "DynastyLegacy.Slums.TemporaryShelterConstructionEnd";
        private const string ShelterExpirationEndKey = "DynastyLegacy.Slums.TemporaryShelterExpirationEnd";
        private const string ShelterStoredMetalKey = "DynastyLegacy.Slums.TemporaryShelterStoredMetal";
        private const string CargoMigrationOwnerKey = "DynastyLegacy.CapsuleCargo.ProfileMigrationOwner.v2";

        private readonly int[] slotAmounts = new int[MaximumCargoSlotCount];
        private readonly string[] slotResourceIds = new string[MaximumCargoSlotCount];
        private readonly int[] slotGridX = new int[MaximumCargoSlotCount];
        private readonly int[] slotGridY = new int[MaximumCargoSlotCount];
        private readonly bool[] slotGridRotated = new bool[MaximumCargoSlotCount];
        private readonly string profileScope;
        private static DLWSalvageInventoryState sharedState;

        internal event Action Changed;

        internal int ActiveSlotCount
        {
            get
            {
                DLWPlayerShipDefinition definition = DLWPlayerShipHangarService.ActiveShipDefinition;
                return definition != null ? Mathf.Clamp(definition.CargoSlots, 0, MaximumCargoSlotCount) : 0;
            }
        }

        internal int ActiveMaximumWeight
        {
            get
            {
                DLWPlayerShipDefinition definition = DLWPlayerShipHangarService.ActiveShipDefinition;
                return definition != null ? Mathf.Max(0, definition.MaximumCargoWeight) : 0;
            }
        }

        internal int ActiveGridCellCount
        {
            get
            {
                GetActiveGridSize(out int columns, out int rows);
                return columns * rows;
            }
        }

        internal int OccupiedGridCellCount
        {
            get
            {
                int cells = DLWPlayerShipHangarService.GetStoredModuleIdsSnapshot().Length * 4;
                for (int i = 0; i < ActiveSlotCount; i++)
                    if (slotAmounts[i] > 0) cells += GetGridCellArea(slotResourceIds[i]);
                return cells;
            }
        }

        internal float CargoFillRatio
        {
            get
            {
                if (ActiveGridCellCount <= 0 || ActiveMaximumWeight <= 0 || ActiveSlotCount <= 0)
                    return 0f;

                float cells = DLWPlayerShipHangarService.GetStoredModuleIdsSnapshot().Length * 4;
                float stacks = 0f;
                int slots = ActiveSlotCount;
                for (int i = 0; i < slots; i++)
                {
                    if (slotAmounts[i] <= 0) continue;
                    string resource = slotResourceIds[i];
                    float stack = (float)slotAmounts[i] / GetEffectiveStackCapacity(resource, slotAmounts[i]);
                    stacks += stack;
                    cells += stack * GetGridCellArea(resource);
                }
                return Mathf.Clamp01(Mathf.Max(cells / ActiveGridCellCount,
                    stacks / slots, (float)CurrentWeight / ActiveMaximumWeight));
            }
        }

        internal bool HasGridSpaceForModule => OccupiedGridCellCount + 4 <= ActiveGridCellCount;

        internal int TotalMetalScrap
        {
            get
            {
                int total = 0;
                for (int i = 0; i < ActiveSlotCount; i++)
                {
                    if (string.Equals(slotResourceIds[i], MetalScrapResourceId, StringComparison.Ordinal))
                        total += slotAmounts[i];
                }
                return total;
            }
        }

        internal int TotalStone => GetResourceTotal(StoneResourceId);
        internal int TotalMetalOre => GetResourceTotal(MetalOreResourceId);
        internal int TotalMineralRegolith => GetResourceTotal(MineralRegolithResourceId);
        internal int TotalWaterIce => GetResourceTotal(WaterIceResourceId);
        internal int CurrentWeight
        {
            get
            {
                int total = 0;
                for (int i = 0; i < ActiveSlotCount; i++)
                    total += slotAmounts[i] * GetUnitWeight(slotResourceIds[i]);
                return total;
            }
        }
        internal bool IsShelterBuilt { get; private set; }
        internal int ShelterHiveIndex { get; private set; }
        internal long ShelterConstructionEndUnix { get; private set; }
        internal long ShelterExpirationEndUnix { get; private set; }
        internal int ShelterStoredMetal { get; private set; }
        internal bool IsShelterUnderConstruction => !IsShelterBuilt && ShelterConstructionEndUnix > 0;
        internal int ShelterConstructionSecondsRemaining => IsShelterUnderConstruction
            ? Mathf.Max(0, (int)(ShelterConstructionEndUnix - DateTimeOffset.UtcNow.ToUnixTimeSeconds()))
            : 0;
        internal int ShelterLifetimeSecondsRemaining => IsShelterBuilt && ShelterExpirationEndUnix > 0
            ? Mathf.Max(0, (int)(ShelterExpirationEndUnix - DateTimeOffset.UtcNow.ToUnixTimeSeconds()))
            : 0;

        internal static DLWSalvageInventoryState Load()
        {
            string resolvedScope = ResolveProfileScope();
            if (sharedState != null && sharedState.profileScope == resolvedScope)
            {
                sharedState.TryCompleteShelterConstruction();
                sharedState.TryExpireShelter();
                DLWOnlineCapsuleCargoRuntime.Bind(sharedState);
                return sharedState;
            }
            DLWSalvageInventoryState state = new DLWSalvageInventoryState(resolvedScope);
            bool migratedLegacyData = false;
            string ownerKey = ClientProfileScope.AppendToKey(CargoMigrationOwnerKey);
            string migrationOwner = PlayerPrefs.GetString(ownerKey, string.Empty);
            bool hasScopedCargo = PlayerPrefs.HasKey(state.ScopedKey(SlotKeyPrefix + 0)) ||
                PlayerPrefs.HasKey(state.ScopedKey(SlotResourceKeyPrefix + 0));
            bool allowLegacyMigration = state.profileScope != "device" &&
                (string.IsNullOrWhiteSpace(migrationOwner) || migrationOwner == state.profileScope);
            for (int i = 0; i < MaximumCargoSlotCount; i++)
            {
                int loadedAmount = Mathf.Clamp(state.GetIntWithMigration(
                    SlotKeyPrefix + i, 0, allowLegacyMigration, ref migratedLegacyData), 0, StackCapacity);
                string defaultResource = loadedAmount > 0 ? MetalScrapResourceId : EmptyResourceId;
                state.slotResourceIds[i] = NormalizeResourceId(state.GetStringWithMigration(
                    SlotResourceKeyPrefix + i, defaultResource, allowLegacyMigration, ref migratedLegacyData));
                state.slotAmounts[i] = Mathf.Clamp(loadedAmount, 0,
                    GetEffectiveStackCapacity(state.slotResourceIds[i], loadedAmount));
                if (state.slotAmounts[i] <= 0)
                    state.slotResourceIds[i] = EmptyResourceId;
                state.slotGridX[i] = state.GetIntWithMigration(
                    SlotGridXKeyPrefix + i, -1, false, ref migratedLegacyData);
                state.slotGridY[i] = state.GetIntWithMigration(
                    SlotGridYKeyPrefix + i, -1, false, ref migratedLegacyData);
                state.slotGridRotated[i] = state.GetIntWithMigration(
                    SlotGridRotationKeyPrefix + i, 0, false, ref migratedLegacyData) != 0;
            }
            state.IsShelterBuilt = state.GetIntWithMigration(ShelterBuiltKey, 0, allowLegacyMigration, ref migratedLegacyData) != 0;
            state.ShelterHiveIndex = Mathf.Clamp(state.GetIntWithMigration(
                ShelterHiveKey, 0, allowLegacyMigration, ref migratedLegacyData), 0, 2);
            long.TryParse(state.GetStringWithMigration(
                ShelterConstructionEndKey, "0", allowLegacyMigration, ref migratedLegacyData), out long constructionEnd);
            state.ShelterConstructionEndUnix = Math.Max(0L, constructionEnd);
            long.TryParse(state.GetStringWithMigration(
                ShelterExpirationEndKey, "0", allowLegacyMigration, ref migratedLegacyData), out long expirationEnd);
            state.ShelterExpirationEndUnix = Math.Max(0L, expirationEnd);
            state.ShelterStoredMetal = Mathf.Clamp(state.GetIntWithMigration(
                ShelterStoredMetalKey, 0, allowLegacyMigration, ref migratedLegacyData), 0, ShelterStorageCapacity);
            if (migratedLegacyData)
            {
                state.SaveAndNotify();
                PlayerPrefs.SetString(ownerKey, state.profileScope);
                RemoveLegacyKeys();
                PlayerPrefs.Save();
            }
            else if (hasScopedCargo && state.profileScope != "device" && string.IsNullOrWhiteSpace(migrationOwner))
            {
                PlayerPrefs.SetString(ownerKey, state.profileScope);
                RemoveLegacyKeys();
                PlayerPrefs.Save();
            }
            state.TryCompleteShelterConstruction();
            if (state.IsShelterBuilt && state.ShelterExpirationEndUnix <= 0)
            {
                state.ShelterExpirationEndUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + ShelterLifetimeSeconds;
                state.SaveAndNotify();
            }
            state.TryExpireShelter();
            sharedState = state;
            DLWOnlineCapsuleCargoRuntime.Bind(sharedState);
            return state;
        }

        private DLWSalvageInventoryState(string scope)
        {
            profileScope = string.IsNullOrWhiteSpace(scope) ? "device" : scope.Trim();
        }

        internal int GetSlotAmount(int index)
        {
            return index >= 0 && index < slotAmounts.Length ? slotAmounts[index] : 0;
        }

        internal string GetSlotResourceId(int index)
        {
            return index >= 0 && index < slotResourceIds.Length ? slotResourceIds[index] : EmptyResourceId;
        }

        internal int GetSlotWeight(int index)
        {
            return GetSlotAmount(index) * GetUnitWeight(GetSlotResourceId(index));
        }

        internal int GetSlotGridX(int index) => index >= 0 && index < slotGridX.Length ? slotGridX[index] : -1;
        internal int GetSlotGridY(int index) => index >= 0 && index < slotGridY.Length ? slotGridY[index] : -1;
        internal bool IsSlotGridRotated(int index) => index >= 0 && index < slotGridRotated.Length && slotGridRotated[index];

        internal void GetSlotFootprint(int index, out int width, out int height)
        {
            GetGridFootprint(GetSlotResourceId(index), out width, out height);
            if (IsSlotGridRotated(index))
                (width, height) = (height, width);
        }

        internal static void GetGridFootprint(string resourceId, out int width, out int height)
        {
            string id = NormalizeResourceId(resourceId);
            if (id == OutpostBlueprintResourceId) { width = 3; height = 2; return; }
            if (id == AsyaRangeContainerResourceId || DLWCarbonResourcePresentation.IsRaw(id) || id == StoneResourceId || id == MetalOreResourceId ||
                id == NeodymiumOreResourceId || id == MineralRegolithResourceId ||
                id == WaterIceResourceId || id == GasClathrateIceResourceId || id == AmmoniaCryoIceResourceId)
            { width = 2; height = 2; return; }
            if (id == CompressedOxygenResourceId || id == FuelGasConcentrateResourceId || id == RepairKitResourceId)
            { width = 1; height = 2; return; }
            if (id == ExpeditionRationResourceId || id == StandardEnergyCellResourceId ||
                DLWPersonalItemPresentation.IsSalvageWorkshopEquipment(id))
            { width = 1; height = 1; return; }
            width = 2; height = 1;
        }

        internal bool TrySetGridPlacement(int slotIndex, int column, int row, bool rotated)
        {
            if (slotIndex < 0 || slotIndex >= ActiveSlotCount || slotAmounts[slotIndex] <= 0)
                return false;
            if (!CanPlaceSlot(slotIndex, column, row, rotated))
                return false;
            slotGridX[slotIndex] = column;
            slotGridY[slotIndex] = row;
            slotGridRotated[slotIndex] = rotated;
            SaveAndNotify();
            return true;
        }

        internal bool TryRotateGridSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= ActiveSlotCount || slotAmounts[slotIndex] <= 0)
                return false;
            EnsureGridLayout();
            return TrySetGridPlacement(slotIndex, slotGridX[slotIndex], slotGridY[slotIndex], !slotGridRotated[slotIndex]);
        }

        internal bool TrySplitSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= ActiveSlotCount || slotAmounts[slotIndex] < 2)
                return false;
            int empty = -1;
            for (int i = 0; i < ActiveSlotCount; i++)
                if (slotAmounts[i] <= 0) { empty = i; break; }
            if (empty < 0) return false;
            int moved = slotAmounts[slotIndex] / 2;
            slotAmounts[slotIndex] -= moved;
            slotResourceIds[empty] = slotResourceIds[slotIndex];
            slotAmounts[empty] = moved;
            slotGridX[empty] = slotGridY[empty] = -1;
            slotGridRotated[empty] = slotGridRotated[slotIndex];
            EnsureGridLayout();
            SaveAndNotify();
            return true;
        }

        internal bool TryMergeSlots(int sourceIndex, int targetIndex)
        {
            if (sourceIndex == targetIndex || sourceIndex < 0 || targetIndex < 0 ||
                sourceIndex >= ActiveSlotCount || targetIndex >= ActiveSlotCount ||
                slotAmounts[sourceIndex] <= 0 || slotAmounts[targetIndex] <= 0 ||
                !string.Equals(slotResourceIds[sourceIndex], slotResourceIds[targetIndex], StringComparison.Ordinal))
                return false;
            int capacity = GetEffectiveStackCapacity(slotResourceIds[targetIndex], slotAmounts[targetIndex]);
            int moved = Mathf.Min(slotAmounts[sourceIndex], Mathf.Max(0, capacity - slotAmounts[targetIndex]));
            if (moved <= 0) return false;
            slotAmounts[sourceIndex] -= moved;
            slotAmounts[targetIndex] += moved;
            if (slotAmounts[sourceIndex] <= 0)
            {
                slotResourceIds[sourceIndex] = EmptyResourceId;
                slotGridX[sourceIndex] = slotGridY[sourceIndex] = -1;
                slotGridRotated[sourceIndex] = false;
            }
            SaveAndNotify();
            return true;
        }

        internal void AutoSortGrid()
        {
            for (int i = 0; i < MaximumCargoSlotCount; i++)
            {
                slotGridX[i] = slotGridY[i] = -1;
                slotGridRotated[i] = false;
            }
            EnsureGridLayout();
            SaveAndNotify();
        }

        internal void EnsureGridLayout()
        {
            GetActiveGridSize(out int columns, out int rows);
            bool[] occupied = new bool[columns * rows];
            for (int i = 0; i < ActiveSlotCount; i++)
            {
                if (slotAmounts[i] <= 0) continue;
                GetSlotFootprint(i, out int width, out int height);
                if (CanPlaceInMap(occupied, columns, rows, slotGridX[i], slotGridY[i], width, height))
                {
                    MarkMap(occupied, columns, slotGridX[i], slotGridY[i], width, height, true);
                    continue;
                }
                if (FindFreeInMap(occupied, columns, rows, width, height, out int x, out int y))
                {
                    slotGridX[i] = x; slotGridY[i] = y;
                    MarkMap(occupied, columns, x, y, width, height, true);
                }
            }
        }

        private bool CanPlaceSlot(int slotIndex, int column, int row, bool rotated)
        {
            GetActiveGridSize(out int columns, out int rows);
            bool[] occupied = new bool[columns * rows];
            for (int i = 0; i < ActiveSlotCount; i++)
            {
                if (i == slotIndex || slotAmounts[i] <= 0) continue;
                GetSlotFootprint(i, out int otherWidth, out int otherHeight);
                if (CanPlaceInMap(occupied, columns, rows, slotGridX[i], slotGridY[i], otherWidth, otherHeight))
                    MarkMap(occupied, columns, slotGridX[i], slotGridY[i], otherWidth, otherHeight, true);
            }
            GetGridFootprint(slotResourceIds[slotIndex], out int width, out int height);
            if (rotated) (width, height) = (height, width);
            return CanPlaceInMap(occupied, columns, rows, column, row, width, height);
        }

        internal void GetActiveGridSize(out int columns, out int rows)
        {
            bool cargoShip = DLWPlayerShipHangarService.ActiveShipDefinition != null &&
                DLWPlayerShipHangarService.ActiveShipDefinition.Id == DLWPlayerShipCatalog.CivilianCargoTransitId;
            bool collector = DLWPlayerShipHangarService.ActiveShipDefinition?.Id == DLWPlayerShipCatalog.HiveScrapCollectorId;
            columns = collector ? 2 : cargoShip ? 10 : 6;
            rows = collector ? 2 : cargoShip ? 6 : 4;
        }

        private static bool CanPlaceInMap(bool[] occupied, int columns, int rows, int x, int y, int width, int height)
        {
            if (x < 0 || y < 0 || x + width > columns || y + height > rows) return false;
            for (int iy = 0; iy < height; iy++)
            for (int ix = 0; ix < width; ix++)
                if (occupied[(y + iy) * columns + x + ix]) return false;
            return true;
        }

        private static void MarkMap(bool[] occupied, int columns, int x, int y, int width, int height, bool value)
        {
            for (int iy = 0; iy < height; iy++)
            for (int ix = 0; ix < width; ix++) occupied[(y + iy) * columns + x + ix] = value;
        }

        private static bool FindFreeInMap(bool[] occupied, int columns, int rows, int width, int height, out int x, out int y)
        {
            for (y = 0; y <= rows - height; y++)
            for (x = 0; x <= columns - width; x++)
                if (CanPlaceInMap(occupied, columns, rows, x, y, width, height)) return true;
            x = y = -1;
            return false;
        }

        internal int GetResourceTotal(string resourceId)
        {
            string normalized = NormalizeResourceId(resourceId);
            int total = 0;
            for (int i = 0; i < ActiveSlotCount; i++)
            {
                if (string.Equals(slotResourceIds[i], normalized, StringComparison.Ordinal))
                    total += slotAmounts[i];
            }
            return total;
        }

        internal static int GetUnitWeight(string resourceId)
        {
            string normalized = NormalizeResourceId(resourceId);
            if (normalized == OutpostBlueprintResourceId)
                return 10;
            if (normalized == NeodymiumOreResourceId || normalized == NeodymiumConcentrateResourceId)
                return 3;
            return DLWCarbonResourcePresentation.IsRaw(normalized) || normalized == StoneResourceId || normalized == MetalOreResourceId ||
                normalized == ConstructionStoneResourceId || normalized == MetalConcentrateResourceId ||
                normalized == WaterIceResourceId || normalized == GasClathrateIceResourceId ||
                normalized == AmmoniaCryoIceResourceId || normalized == PurifiedTechnicalWaterResourceId ||
                normalized == AmmoniaRefrigerantResourceId || normalized == CompressedOxygenResourceId ||
                normalized == RepairKitResourceId ? 2 : 1;
        }

        internal static int GetStackCapacity(string resourceId)
        {
            string id = NormalizeResourceId(resourceId);
            if (id == RepairKitResourceId) return 5;
            return id == OutpostBlueprintResourceId || id == AsyaRangeContainerResourceId ||
                DLWPersonalItemPresentation.IsSalvageWorkshopEquipment(id) ? 1 : StackCapacity;
        }

        // Repair kits had a 25-unit cap in persisted local cargo. Keep a
        // legacy stack intact, but additions and new stacks use the new cap.
        internal static int GetEffectiveStackCapacity(string resourceId, int storedAmount)
        {
            int capacity = GetStackCapacity(resourceId);
            return NormalizeResourceId(resourceId) == RepairKitResourceId
                ? Mathf.Max(capacity, Mathf.Clamp(storedAmount, 0, StackCapacity))
                : capacity;
        }

        internal static int GetGridCellArea(string resourceId)
        {
            string id = NormalizeResourceId(resourceId);
            if (id == OutpostBlueprintResourceId) return 6;
            if (id == AsyaRangeContainerResourceId) return 4;
            if (DLWPersonalItemPresentation.IsSalvageWorkshopEquipment(id)) return 1;
            if (id == StoneResourceId || id == MetalOreResourceId || id == NeodymiumOreResourceId || id == MineralRegolithResourceId ||
                id == WaterIceResourceId || id == GasClathrateIceResourceId || id == AmmoniaCryoIceResourceId)
                return 4;
            if (id == ExpeditionRationResourceId || id == StandardEnergyCellResourceId) return 1;
            return 2;
        }

        internal static string GetResourceDisplayName(string resourceId)
        {
            string id = NormalizeResourceId(resourceId);
            if (DLWPersonalItemPresentation.IsSalvageWorkshopEquipment(id))
                return DLWPersonalItemPresentation.QuestTitle(id, null);
            string carbonName = DLWCarbonResourcePresentation.Name(id);
            if (carbonName != null) return carbonName;
            switch (id)
            {
                case StoneResourceId: return "КАМЕННАЯ МАССА";
                case MetalOreResourceId: return "МЕТАЛЛИЧЕСКАЯ РУДА";
                case NeodymiumOreResourceId: return "НЕОДИМОВАЯ РУДА · Nd";
                case MineralRegolithResourceId: return "МИНЕРАЛЬНЫЙ РЕГОЛИТ";
                case ConstructionStoneResourceId: return "СТРОИТЕЛЬНЫЙ КАМЕНЬ";
                case MetalConcentrateResourceId: return "МЕТАЛЛИЧЕСКИЙ КОНЦЕНТРАТ";
                case MineralConcentrateResourceId: return "МИНЕРАЛЬНЫЙ КОНЦЕНТРАТ";
                case NeodymiumConcentrateResourceId: return "НЕОДИМОВЫЙ КОНЦЕНТРАТ · Nd";
                case WaterIceResourceId: return "ВОДЯНОЙ ЛЁД";
                case GasClathrateIceResourceId: return "ГАЗОНАСЫЩЕННЫЙ КЛАТРАТНЫЙ ЛЁД";
                case AmmoniaCryoIceResourceId: return "АММИАЧНЫЙ КРИОЛЁД";
                case PurifiedTechnicalWaterResourceId: return "ОЧИЩЕННАЯ ТЕХНИЧЕСКАЯ ВОДА";
                case FuelGasConcentrateResourceId: return "ТОПЛИВНЫЙ ГАЗОВЫЙ КОНЦЕНТРАТ";
                case AmmoniaRefrigerantResourceId: return "АММИАЧНЫЙ ХЛАДАГЕНТ";
                case CompressedOxygenResourceId: return "СЖАТЫЙ КИСЛОРОД";
                case ExpeditionRationResourceId: return "ЭКСПЕДИЦИОННЫЙ ПИЩЕВОЙ ПАЁК";
                case StandardEnergyCellResourceId: return "СТАНДАРТНАЯ ЭНЕРГОЯЧЕЙКА";
                case CropBiomassResourceId: return "УРОЖАЙНАЯ БИОМАССА";
                case MedicinalBiomassResourceId: return "ЛЕКАРСТВЕННОЕ ФИТОСЫРЬЁ";
                case TechnicalBiomassResourceId: return "ТЕХНИЧЕСКАЯ БИОМАССА";
                case MetalScrapResourceId: return "МЕТАЛЛОЛОМ";
                case AsyaRangeContainerResourceId: return GameLocalization.Text("dlw.slums.asya_range.container");
                case FoodResourceId: return "ПРОДОВОЛЬСТВИЕ";
                case MedicinalConcentrateResourceId: return "ЛЕКАРСТВЕННЫЙ КОНЦЕНТРАТ";
                case PlantFiberResourceId: return "РАСТИТЕЛЬНОЕ ВОЛОКНО";
                case RepairKitResourceId: return GameLocalization.Text("dlw.slums.miran.repair_kit");
                case OutpostBlueprintResourceId: return "ЧЕРТЁЖ ФОРПОСТА";
                case EmptyResourceId: return "ПУСТО";
                default: return "ГРУЗ";
            }
        }

        internal int AddMetalScrap(int requestedAmount)
        {
            return AddResource(MetalScrapResourceId, requestedAmount);
        }

        internal int AddStone(int requestedAmount)
        {
            return AddResource(StoneResourceId, requestedAmount);
        }

        internal int AddWaterIce(int requestedAmount)
        {
            return AddResource(WaterIceResourceId, requestedAmount);
        }

        internal int AddFood(int requestedAmount)
        {
            return AddResource(FoodResourceId, requestedAmount);
        }

        internal int MetalScrapCapacity => Mathf.Min(
            Mathf.Min(ActiveSlotCount, ActiveGridCellCount / GetGridCellArea(MetalScrapResourceId)) *
                GetStackCapacity(MetalScrapResourceId),
            ActiveMaximumWeight / GetUnitWeight(MetalScrapResourceId));

        internal int GetAcceptableAmount(string resourceId, int requestedAmount)
        {
            string normalized = NormalizeResourceId(resourceId);
            if (string.IsNullOrEmpty(normalized) || requestedAmount <= 0)
                return 0;

            int unitWeight = GetUnitWeight(normalized);
            int stackCapacity = GetStackCapacity(normalized);
            int weightCapacity = Mathf.Max(0, ActiveMaximumWeight - CurrentWeight) / unitWeight;
            int slotCapacity = 0;
            int freeGridCells = Mathf.Max(0, ActiveGridCellCount - OccupiedGridCellCount);
            int itemCells = GetGridCellArea(normalized);
            for (int i = 0; i < ActiveSlotCount; i++)
            {
                if (string.Equals(slotResourceIds[i], normalized, StringComparison.Ordinal))
                    slotCapacity += Mathf.Max(0, GetEffectiveStackCapacity(normalized, slotAmounts[i]) - slotAmounts[i]);
                else if (slotAmounts[i] <= 0 && string.IsNullOrEmpty(slotResourceIds[i]) &&
                         freeGridCells >= itemCells)
                {
                    slotCapacity += stackCapacity;
                    freeGridCells -= itemCells;
                }
            }
            if (normalized == MetalScrapResourceId)
                slotCapacity = Mathf.Min(slotCapacity, Mathf.Max(0, MetalScrapCapacity - TotalMetalScrap));
            return Mathf.Min(requestedAmount, weightCapacity, slotCapacity);
        }

        internal int AddResource(string resourceId, int requestedAmount)
        {
            string normalized = NormalizeResourceId(resourceId);
            if (string.IsNullOrEmpty(normalized) || requestedAmount <= 0)
                return 0;

            int amount = GetAcceptableAmount(normalized, requestedAmount);
            int remaining = amount;
            int stackCapacity = GetStackCapacity(normalized);

            for (int i = 0; i < ActiveSlotCount && remaining > 0; i++)
            {
                if (!string.Equals(slotResourceIds[i], normalized, StringComparison.Ordinal))
                    continue;
                int accepted = Mathf.Min(Mathf.Max(0,
                    GetEffectiveStackCapacity(normalized, slotAmounts[i]) - slotAmounts[i]), remaining);
                slotAmounts[i] += accepted;
                remaining -= accepted;
            }

            for (int i = 0; i < ActiveSlotCount && remaining > 0; i++)
            {
                if (slotAmounts[i] > 0 || !string.IsNullOrEmpty(slotResourceIds[i]))
                    continue;
                int accepted = Mathf.Min(stackCapacity - slotAmounts[i], remaining);
                slotResourceIds[i] = normalized;
                slotAmounts[i] += accepted;
                remaining -= accepted;
            }

            int added = amount - remaining;
            if (added > 0)
                SaveAndNotify();
            return added;
        }

        internal int ClearSlot(int index)
        {
            if (index < 0 || index >= ActiveSlotCount || slotAmounts[index] <= 0)
                return 0;
            int removed = slotAmounts[index];
            slotAmounts[index] = 0;
            slotResourceIds[index] = EmptyResourceId;
            slotGridX[index] = slotGridY[index] = -1;
            slotGridRotated[index] = false;
            SaveAndNotify();
            return removed;
        }

        internal bool TryConsumeMetalScrap(int amount)
        {
            return TryConsumeResource(MetalScrapResourceId, amount);
        }

        internal bool TryConsumeResource(string resourceId, int amount)
        {
            string normalized = NormalizeResourceId(resourceId);
            if (amount <= 0 || GetResourceTotal(normalized) < amount)
                return false;

            int remaining = amount;
            for (int i = ActiveSlotCount - 1; i >= 0 && remaining > 0; i--)
            {
                if (!string.Equals(slotResourceIds[i], normalized, StringComparison.Ordinal))
                    continue;
                int removed = Mathf.Min(slotAmounts[i], remaining);
                slotAmounts[i] -= removed;
                remaining -= removed;
                if (slotAmounts[i] <= 0)
                    slotResourceIds[i] = EmptyResourceId;
            }
            SaveAndNotify();
            return true;
        }

        internal void RestoreCargoSnapshot(string[] resourceIds, int[] amounts,
            int[] gridX = null, int[] gridY = null, bool[] gridRotated = null)
        {
            if (resourceIds == null || amounts == null)
                return;
            int received = Mathf.Min(MaximumCargoSlotCount, Mathf.Min(resourceIds.Length, amounts.Length));
            for (int i = 0; i < MaximumCargoSlotCount; i++)
            {
                if (i >= received)
                {
                    slotResourceIds[i] = EmptyResourceId;
                    slotAmounts[i] = 0;
                    slotGridX[i] = slotGridY[i] = -1;
                    slotGridRotated[i] = false;
                    continue;
                }
                string previousResourceId = slotResourceIds[i];
                slotResourceIds[i] = amounts[i] > 0 ? NormalizeResourceId(resourceIds[i]) : EmptyResourceId;
                slotAmounts[i] = Mathf.Clamp(amounts[i], 0,
                    GetEffectiveStackCapacity(slotResourceIds[i], amounts[i]));
                if (string.IsNullOrEmpty(slotResourceIds[i]))
                {
                    slotAmounts[i] = 0;
                    slotGridX[i] = slotGridY[i] = -1;
                    slotGridRotated[i] = false;
                }
                else if (!string.Equals(previousResourceId, slotResourceIds[i], StringComparison.Ordinal))
                {
                    slotGridX[i] = slotGridY[i] = -1;
                    slotGridRotated[i] = false;
                }
                if (gridX != null && gridY != null && i < gridX.Length && i < gridY.Length)
                {
                    slotGridX[i] = gridX[i];
                    slotGridY[i] = gridY[i];
                    slotGridRotated[i] = gridRotated != null && i < gridRotated.Length && gridRotated[i];
                }
            }
            EnsureGridLayout();
            SaveAndNotify();
        }

        internal void BeginShelterConstruction(int hiveIndex)
        {
            IsShelterBuilt = false;
            ShelterHiveIndex = Mathf.Clamp(hiveIndex, 0, 2);
            ShelterConstructionEndUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + ShelterConstructionSeconds;
            ShelterExpirationEndUnix = 0;
            ShelterStoredMetal = 0;
            SaveAndNotify();
        }

        internal bool TryCompleteShelterConstruction()
        {
            if (!IsShelterUnderConstruction || DateTimeOffset.UtcNow.ToUnixTimeSeconds() < ShelterConstructionEndUnix)
                return false;

            long completedAt = ShelterConstructionEndUnix;
            IsShelterBuilt = true;
            ShelterConstructionEndUnix = 0;
            ShelterExpirationEndUnix = completedAt + ShelterLifetimeSeconds;
            SaveAndNotify();
            return true;
        }

        internal bool TryExpireShelter()
        {
            if (!IsShelterBuilt || ShelterExpirationEndUnix <= 0 || DateTimeOffset.UtcNow.ToUnixTimeSeconds() < ShelterExpirationEndUnix)
                return false;

            IsShelterBuilt = false;
            ShelterConstructionEndUnix = 0;
            ShelterExpirationEndUnix = 0;
            ShelterStoredMetal = 0;
            SaveAndNotify();
            return true;
        }

        internal bool TryRepairShelter()
        {
            if (!IsShelterBuilt || TotalMetalScrap < ShelterRepairMetalCost || !TryConsumeMetalScrap(ShelterRepairMetalCost))
                return false;

            ShelterExpirationEndUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + ShelterLifetimeSeconds;
            SaveAndNotify();
            return true;
        }

        internal int TransferMetalToShelter(int requestedAmount)
        {
            if (!IsShelterBuilt || requestedAmount <= 0)
                return 0;

            int accepted = Mathf.Min(requestedAmount, TotalMetalScrap, ShelterStorageCapacity - ShelterStoredMetal);
            if (accepted <= 0 || !TryConsumeMetalScrap(accepted))
                return 0;

            ShelterStoredMetal += accepted;
            SaveAndNotify();
            return accepted;
        }

        internal int TransferMetalToCapsule(int requestedAmount)
        {
            if (!IsShelterBuilt || requestedAmount <= 0 || ShelterStoredMetal <= 0)
                return 0;

            int accepted = AddMetalScrap(Mathf.Min(requestedAmount, ShelterStoredMetal));
            if (accepted <= 0)
                return 0;

            ShelterStoredMetal -= accepted;
            SaveAndNotify();
            return accepted;
        }

        internal bool TryDestroyShelter()
        {
            if (!IsShelterBuilt)
                return false;

            IsShelterBuilt = false;
            ShelterConstructionEndUnix = 0;
            ShelterExpirationEndUnix = 0;
            ShelterStoredMetal = 0;
            SaveAndNotify();
            return true;
        }

        private void SaveAndNotify()
        {
            for (int i = 0; i < slotAmounts.Length; i++)
            {
                PlayerPrefs.SetInt(ScopedKey(SlotKeyPrefix + i), slotAmounts[i]);
                PlayerPrefs.SetString(ScopedKey(SlotResourceKeyPrefix + i), slotResourceIds[i] ?? EmptyResourceId);
                PlayerPrefs.SetInt(ScopedKey(SlotGridXKeyPrefix + i), slotGridX[i]);
                PlayerPrefs.SetInt(ScopedKey(SlotGridYKeyPrefix + i), slotGridY[i]);
                PlayerPrefs.SetInt(ScopedKey(SlotGridRotationKeyPrefix + i), slotGridRotated[i] ? 1 : 0);
            }
            PlayerPrefs.SetInt(ScopedKey(ShelterBuiltKey), IsShelterBuilt ? 1 : 0);
            PlayerPrefs.SetInt(ScopedKey(ShelterHiveKey), ShelterHiveIndex);
            PlayerPrefs.SetString(ScopedKey(ShelterConstructionEndKey), ShelterConstructionEndUnix.ToString());
            PlayerPrefs.SetString(ScopedKey(ShelterExpirationEndKey), ShelterExpirationEndUnix.ToString());
            PlayerPrefs.SetInt(ScopedKey(ShelterStoredMetalKey), ShelterStoredMetal);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        private int GetIntWithMigration(string baseKey, int defaultValue, bool allowMigration, ref bool migrated)
        {
            string scoped = ScopedKey(baseKey);
            if (PlayerPrefs.HasKey(scoped))
                return PlayerPrefs.GetInt(scoped, defaultValue);
            if (!allowMigration || !PlayerPrefs.HasKey(baseKey))
                return defaultValue;
            migrated = true;
            return PlayerPrefs.GetInt(baseKey, defaultValue);
        }

        private string GetStringWithMigration(string baseKey, string defaultValue, bool allowMigration, ref bool migrated)
        {
            string scoped = ScopedKey(baseKey);
            if (PlayerPrefs.HasKey(scoped))
                return PlayerPrefs.GetString(scoped, defaultValue);
            if (!allowMigration || !PlayerPrefs.HasKey(baseKey))
                return defaultValue;
            migrated = true;
            return PlayerPrefs.GetString(baseKey, defaultValue);
        }

        private string ScopedKey(string baseKey)
        {
            return ClientProfileScope.AppendToKey(baseKey + "." + profileScope);
        }

        private static string ResolveProfileScope()
        {
            PlayerProfile profile = ProfileRuntimeBootstrap.TryGetProfile();
            return profile != null && !string.IsNullOrWhiteSpace(profile.Id) ? profile.Id.Trim() : "device";
        }

        private static void RemoveLegacyKeys()
        {
            for (int i = 0; i < SlotCount; i++)
            {
                PlayerPrefs.DeleteKey(SlotKeyPrefix + i);
                PlayerPrefs.DeleteKey(SlotResourceKeyPrefix + i);
            }
            PlayerPrefs.DeleteKey(ShelterBuiltKey);
            PlayerPrefs.DeleteKey(ShelterHiveKey);
            PlayerPrefs.DeleteKey(ShelterConstructionEndKey);
            PlayerPrefs.DeleteKey(ShelterExpirationEndKey);
            PlayerPrefs.DeleteKey(ShelterStoredMetalKey);
        }

        private static string NormalizeResourceId(string resourceId)
        {
            if (string.IsNullOrWhiteSpace(resourceId))
                return EmptyResourceId;
            return resourceId.Trim().ToLowerInvariant();
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWSalvageInventoryHud : MonoBehaviour
    {
        private const int GridColumns = 10;
        private const int GridRows = 6;
        private const int GridCellCount = GridColumns * GridRows;
        private static readonly Color Cyan = new Color(0.2f, 0.88f, 1f, 1f);
        private static readonly Color Amber = new Color(1f, 0.63f, 0.18f, 1f);

        private readonly Image[] gridCells = new Image[GridCellCount];
        private readonly TMP_Text[] slotTexts = new TMP_Text[DLWSalvageInventoryState.MaximumCargoSlotCount];
        private readonly Image[] slotIcons = new Image[DLWSalvageInventoryState.MaximumCargoSlotCount];
        private readonly Image[] slotBackgrounds = new Image[DLWSalvageInventoryState.MaximumCargoSlotCount];
        private readonly Outline[] slotOutlines = new Outline[DLWSalvageInventoryState.MaximumCargoSlotCount];
        private readonly Image[] moduleIcons = new Image[DLWShipModuleCatalog.StorageCapacity];
        private readonly Image[] moduleBackgrounds = new Image[DLWShipModuleCatalog.StorageCapacity];
        private readonly TMP_Text[] moduleTexts = new TMP_Text[DLWShipModuleCatalog.StorageCapacity];
        private static readonly Dictionary<string, Sprite> iconCache = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private DLWSalvageInventoryState inventory;
        private RectTransform root;
        private RectTransform cargoGrid;
        private GameObject storageToggle;
        private TMP_Text storageToggleLabel;
        private bool storageWindowOpen;
        private TMP_Text summaryText;
        private TMP_Text noticeText;
        private GameObject slotActions;
        private TMP_Text slotActionLabel;
        private TMP_Text slotActionDescription;
        private Button discardButton;
        private Button installButton;
        private Button rotateButton;
        private Button splitButton;
        private Button autoSortButton;
        private Button cancelButton;
        private int selectedSlotIndex = -1;
        private bool discardPending;
        private float noticeUntil;

        internal static DLWSalvageInventoryHud Create(RectTransform uiRoot, DLWSalvageInventoryState state,
            bool keepAboveLocationWindows = false)
        {
            GameObject rootObject = new GameObject("CapsuleSalvageInventory", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            DLWGameplayModalGuard.Attach(rootObject);
            RectTransform root = rootObject.GetComponent<RectTransform>();
            root.SetParent(uiRoot, false);
            root.anchorMin = new Vector2(0.045f, 0.105f);
            root.anchorMax = new Vector2(0.955f, 0.92f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = Vector2.zero;
            root.sizeDelta = Vector2.zero;

            Image background = rootObject.GetComponent<Image>();
            background.color = new Color(0.008f, 0.025f, 0.036f, 0.94f);
            Button inputBlocker = rootObject.AddComponent<Button>();
            inputBlocker.targetGraphic = background;
            inputBlocker.transition = Selectable.Transition.None;
            DLWPhoneHudStyle.GlassPanel(background, 32f);
            if (keepAboveLocationWindows)
            {
                Canvas canvas = rootObject.AddComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = 225;
                rootObject.AddComponent<GraphicRaycaster>();
            }

            DLWSalvageInventoryHud hud = rootObject.AddComponent<DLWSalvageInventoryHud>();
            hud.inventory = state;
            hud.root = root;
            DLWOnlineCapsuleCargoRuntime.Bind(state);
            DLWScrapPickupFeed.Bind(uiRoot, state);
            hud.Build(root);
            Button toggle = DLWMarketUi.CreateButton(uiRoot, "CargoStorageToggle", "ХРАНИЛИЩЕ",
                new Color(0.018f, 0.11f, 0.14f, 0.98f), new Color(0.78f, 0.95f, 1f, 1f),
                hud.ToggleStorageWindow, 14f);
            hud.storageToggle = toggle.gameObject;
            hud.storageToggleLabel = toggle.GetComponentInChildren<TMP_Text>();
            SetAnchors(toggle.image.rectTransform, new Vector2(0.6f, 0.025f), new Vector2(0.735f, 0.082f));
            DLWCollapsibleHudColumns.Register(toggle.image.rectTransform,
                DLWCollapsibleHudColumns.Side.Right);
            // Launcher inherits the shared menu sorting; the storage window keeps its own canvas.
            state.Changed += hud.Refresh;
            DLWPlayerShipHangarService.Changed += hud.Refresh;
            hud.Refresh();
            return hud;
        }

        private void ToggleStorageWindow()
        {
            if (inventory == null || inventory.ActiveSlotCount <= 0)
                return;
            storageWindowOpen = !storageWindowOpen;
            selectedSlotIndex = -1;
            if (slotActions != null)
                slotActions.SetActive(false);
            Refresh();
            if (storageWindowOpen && root != null)
                root.SetAsLastSibling();
            if (storageToggle != null)
                storageToggle.transform.SetAsLastSibling();
        }

        internal void ShowNotice(string message, Color color)
        {
            if (noticeText == null)
                return;
            noticeText.text = message;
            noticeText.color = color;
            noticeUntil = Time.unscaledTime + 2.4f;
        }

        private void Build(RectTransform root)
        {
            summaryText = CreateText(root, "Summary", string.Empty, 15f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(summaryText.rectTransform, new Vector2(0.025f, 0.925f), new Vector2(0.91f, 0.98f));
            Button close = DLWObjectActionRuntime.IconButton(root, "CloseCargo", "close", Amber, ToggleStorageWindow);
            SetAnchors(close.image.rectTransform, new Vector2(.925f, .915f), new Vector2(.975f, .985f));
            summaryText.color = new Color(0.84f, 0.94f, 1f, 1f);
            summaryText.enableAutoSizing = true;
            summaryText.fontSizeMin = 10f;
            summaryText.fontSizeMax = 15f;
            summaryText.textWrappingMode = TextWrappingModes.NoWrap;

            var gridArea = new GameObject("CargoGridArea", typeof(RectTransform)).GetComponent<RectTransform>();
            gridArea.SetParent(root, false);
            SetAnchors(gridArea, new Vector2(0.025f, 0.07f), new Vector2(0.64f, 0.905f));
            Image grid = CreateImage(gridArea, "CargoGrid", new Color(0.006f, 0.022f, 0.032f, 0.98f));
            cargoGrid = grid.rectTransform;
            const float gap = 0.006f;
            var gridAspect = grid.gameObject.AddComponent<AspectRatioFitter>();
            gridAspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            gridAspect.aspectRatio = ((1f - 2f * gap) / GridRows - gap) /
                ((1f - 2f * gap) / GridColumns - gap);
            DLWPhoneHudStyle.GlassPanel(grid, 20f);
            for (int i = 0; i < gridCells.Length; i++)
            {
                int column = i % GridColumns;
                int row = i / GridColumns;
                float xMin = gap + column * ((1f - gap * 2f) / GridColumns);
                float xMax = gap + (column + 1) * ((1f - gap * 2f) / GridColumns) - gap;
                float yMax = 1f - gap - row * ((1f - gap * 2f) / GridRows);
                float yMin = 1f - gap - (row + 1) * ((1f - gap * 2f) / GridRows) + gap;
                gridCells[i] = CreateImage(grid.rectTransform, "GridCell_" + i,
                    new Color(0.29f, 0.42f, 0.52f, 1f));
                DLWPhoneHudStyle.ApplyGlass(gridCells[i]);
                SetAnchors(gridCells[i].rectTransform, new Vector2(xMin, yMin), new Vector2(xMax, yMax));
                gridCells[i].raycastTarget = false;
            }

            for (int i = 0; i < slotTexts.Length; i++)
            {
                Image slot = CreateImage(grid.rectTransform, "CargoItem_" + (i + 1), new Color(0.025f, 0.075f, 0.09f, 0.98f));
                DLWPhoneHudStyle.ApplyGlass(slot);
                slotBackgrounds[i] = slot;
                Outline outline = slot.gameObject.AddComponent<Outline>();
                slotOutlines[i] = outline;
                outline.effectColor = new Color(Amber.r, Amber.g, Amber.b, 0.48f);
                outline.effectDistance = new Vector2(1f, -1f);
                int slotIndex = i;
                Button slotButton = slot.gameObject.AddComponent<Button>();
                slotButton.targetGraphic = slot;
                slotButton.onClick.AddListener(() => SelectSlot(slotIndex));
                DLWCargoGridDragHandle drag = slot.gameObject.AddComponent<DLWCargoGridDragHandle>();
                drag.Configure(this, slotIndex);
                slotIcons[i] = CreateImage(slot.rectTransform, "ResourceIcon", Color.white);
                SetAnchors(slotIcons[i].rectTransform, new Vector2(0.08f, 0.17f), new Vector2(0.56f, 0.83f));
                slotIcons[i].preserveAspect = true;
                slotIcons[i].raycastTarget = false;
                slotTexts[i] = CreateText(slot.rectTransform, "Amount", string.Empty, 13f, FontStyles.Bold, TextAlignmentOptions.Center);
                SetAnchors(slotTexts[i].rectTransform, new Vector2(0.48f, 0.04f), new Vector2(0.97f, 0.96f));
            }

            for (int i = 0; i < moduleBackgrounds.Length; i++)
            {
                Image item = CreateImage(grid.rectTransform, "ModuleCargoItem_" + (i + 1),
                    new Color(0.045f, 0.055f, 0.11f, 0.99f));
                moduleBackgrounds[i] = item;
                Outline itemOutline = item.gameObject.AddComponent<Outline>();
                itemOutline.effectColor = new Color(0.48f, 0.56f, 1f, 0.82f);
                itemOutline.effectDistance = new Vector2(1.5f, -1.5f);
                int moduleIndex = i;
                Button moduleButton = item.gameObject.AddComponent<Button>();
                moduleButton.targetGraphic = item;
                moduleButton.onClick.AddListener(() => ShowModuleInfo(moduleIndex));
                moduleIcons[i] = CreateImage(item.rectTransform, "ModuleIcon", Color.white);
                moduleIcons[i].preserveAspect = true;
                moduleIcons[i].raycastTarget = false;
                SetAnchors(moduleIcons[i].rectTransform, new Vector2(0.06f, 0.08f), new Vector2(0.62f, 0.92f));
                moduleTexts[i] = CreateText(item.rectTransform, "ModuleName", string.Empty, 10f,
                    FontStyles.Bold, TextAlignmentOptions.Center);
                SetAnchors(moduleTexts[i].rectTransform, new Vector2(0.58f, 0.05f), new Vector2(0.97f, 0.95f));
                item.gameObject.SetActive(false);
            }

            noticeText = CreateText(root, "Notice", string.Empty, 12f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(noticeText.rectTransform, new Vector2(0.66f, 0.82f), new Vector2(0.975f, 0.9f));
            noticeText.color = Amber;

            Image actions = CreateImage(root, "CargoSlotActions", new Color(0.008f, 0.025f, 0.036f, 0.97f));
            slotActions = actions.gameObject;
            SetAnchors(actions.rectTransform, new Vector2(0.66f, 0.21f), new Vector2(0.975f, 0.8f));
            DLWPhoneHudStyle.GlassPanel(actions, 20f);
            slotActionLabel = CreateText(actions.rectTransform, "SelectedSlot", string.Empty, 11f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(slotActionLabel.rectTransform, new Vector2(0.03f, 0.74f), new Vector2(0.97f, 0.94f));
            slotActionLabel.color = new Color(0.78f, 0.92f, 0.96f, 1f);
            var description = new GameObject("ResourceInfoScroll", typeof(RectTransform)).GetComponent<RectTransform>();
            description.SetParent(actions.rectTransform, false);
            SetAnchors(description, new Vector2(0.04f, 0.46f), new Vector2(0.96f, 0.74f));
            slotActionDescription = DLWObjectWindowUi.ScrollText(description, "ResourceInfo", 12f);
            slotActionDescription.color = new Color(0.72f, 0.82f, 0.86f, 1f);
            discardButton = DLWMarketUi.CreateButton(actions.rectTransform, "Discard", "ВЫБРОСИТЬ",
                new Color(0.28f, 0.07f, 0.045f, 1f), new Color(1f, 0.48f, 0.28f, 1f), DiscardSelectedSlot, 11f);
            SetAnchors(discardButton.image.rectTransform, new Vector2(0.035f, 0.24f), new Vector2(0.48f, 0.43f));
            cancelButton = DLWMarketUi.CreateButton(actions.rectTransform, "Cancel", "ОТМЕНА",
                new Color(0.035f, 0.08f, 0.095f, 1f), Cyan, CancelSlotSelection, 11f);
            SetAnchors(cancelButton.image.rectTransform, new Vector2(0.52f, 0.24f), new Vector2(0.965f, 0.43f));
            rotateButton = DLWMarketUi.CreateButton(actions.rectTransform, "RotateCargo", "ПОВЕРНУТЬ",
                new Color(0.04f, 0.15f, 0.19f, 1f), Cyan, RotateSelectedSlot, 10f);
            SetAnchors(rotateButton.image.rectTransform, new Vector2(0.035f, 0.035f), new Vector2(0.48f, 0.215f));
            splitButton = DLWMarketUi.CreateButton(actions.rectTransform, "SplitCargo", "РАЗДЕЛИТЬ",
                new Color(0.18f, 0.12f, 0.035f, 1f), Amber, SplitSelectedSlot, 10f);
            SetAnchors(splitButton.image.rectTransform, new Vector2(0.52f, 0.035f), new Vector2(0.965f, 0.215f));
            autoSortButton = DLWMarketUi.CreateButton(root, "AutoSortCargo", "АВТОУКЛАДКА",
                new Color(0.035f, 0.11f, 0.14f, 1f), Cyan, AutoSortCargo, 11f);
            SetAnchors(autoSortButton.image.rectTransform, new Vector2(0.66f, 0.055f), new Vector2(0.975f, 0.185f));
            installButton = DLWMarketUi.CreateButton(actions.rectTransform, "Install", "УСТАНОВИТЬ",
                new Color(0.045f, 0.28f, 0.18f, 1f), new Color(0.32f, 1f, 0.62f, 1f), InstallSelectedBlueprint, 12f);
            SetAnchors(installButton.image.rectTransform, new Vector2(0.035f, 0.06f), new Vector2(0.965f, 0.25f));
            installButton.gameObject.SetActive(false);
            foreach (Button button in new[] { discardButton, cancelButton, rotateButton, splitButton, autoSortButton, installButton })
            {
                var label = button.GetComponentInChildren<TMP_Text>();
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.enableAutoSizing = true;
                label.fontSizeMin = 8f;
                label.fontSizeMax = 12f;
                label.overflowMode = TextOverflowModes.Ellipsis;
            }
            slotActions.SetActive(false);
        }

        private void RotateSelectedSlot()
        {
            if (inventory == null || selectedSlotIndex < 0) return;
            bool rotated = inventory.TryRotateGridSlot(selectedSlotIndex);
            if (rotated && DLWOnlineWorldRuntime.CanUseServerWorld)
                DLWOnlineWorldRuntime.TrySyncCargoLayout(selectedSlotIndex,
                    inventory.GetSlotGridX(selectedSlotIndex), inventory.GetSlotGridY(selectedSlotIndex),
                    inventory.IsSlotGridRotated(selectedSlotIndex));
            ShowNotice(rotated ? "ГРУЗ ПОВЁРНУТ" : "ДЛЯ ПОВОРОТА НЕТ МЕСТА", rotated ? Cyan : Amber);
        }

        private void SplitSelectedSlot()
        {
            if (inventory == null || selectedSlotIndex < 0) return;
            if (DLWOnlineWorldRuntime.CanUseServerWorld)
            {
                int source = selectedSlotIndex;
                bool started = DLWOnlineWorldRuntime.TryRearrangeCargo("split", source, -1,
                    (accepted, target) =>
                    {
                        if (this == null) return;
                        if (accepted && target >= 0)
                        {
                            inventory.EnsureGridLayout();
                            inventory.TrySetGridPlacement(target, inventory.GetSlotGridX(target),
                                inventory.GetSlotGridY(target), inventory.IsSlotGridRotated(target));
                            ShowNotice("СТОПКА РАЗДЕЛЕНА", Cyan);
                        }
                        else ShowNotice("СЕРВЕР НЕ ПОДТВЕРДИЛ РАЗДЕЛЕНИЕ", Amber);
                    });
                if (!started) ShowNotice("ОПЕРАЦИЯ ГРУЗА УЖЕ ВЫПОЛНЯЕТСЯ", Amber);
                return;
            }
            bool split = inventory.TrySplitSlot(selectedSlotIndex);
            ShowNotice(split ? "СТОПКА РАЗДЕЛЕНА" : "НЕТ СВОБОДНОГО МЕСТА ИЛИ СТОПКА СЛИШКОМ МАЛА",
                split ? Cyan : Amber);
        }

        private void AutoSortCargo()
        {
            if (inventory == null) return;
            inventory.AutoSortGrid();
            ShowNotice("ГРУЗ АВТОМАТИЧЕСКИ УЛОЖЕН", Cyan);
        }

        internal void PreviewGridDrop(int slotIndex, Vector2 screenPosition, Camera eventCamera)
        {
            if (!TryGetDropCell(screenPosition, eventCamera, out int column, out int row))
            {
                ResetGridCellColors();
                return;
            }
            inventory.GetSlotFootprint(slotIndex, out int width, out int height);
            bool valid = IsVisualPlacementFree(slotIndex, column, row, width, height);
            ResetGridCellColors();
            Color preview = valid ? new Color(0.08f, 0.48f, 0.28f, 0.95f) : new Color(0.5f, 0.08f, 0.06f, 0.95f);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int cell = (row + y) * GridColumns + column + x;
                if (cell >= 0 && cell < gridCells.Length) gridCells[cell].color = preview;
            }
        }

        internal void CompleteGridDrop(int slotIndex, Vector2 screenPosition, Camera eventCamera)
        {
            ResetGridCellColors();
            if (inventory == null || !TryGetDropCell(screenPosition, eventCamera, out int column, out int row))
            { Refresh(); return; }
            for (int i = 0; i < slotBackgrounds.Length; i++)
            {
                if (i == slotIndex || slotBackgrounds[i] == null || !slotBackgrounds[i].gameObject.activeSelf) continue;
                if (!RectTransformUtility.RectangleContainsScreenPoint(slotBackgrounds[i].rectTransform, screenPosition, eventCamera)) continue;
                if (DLWOnlineWorldRuntime.CanUseServerWorld)
                {
                    int targetIndex = i;
                    bool started = DLWOnlineWorldRuntime.TryRearrangeCargo("merge", slotIndex, targetIndex,
                        (accepted, target) =>
                        {
                            if (this == null) return;
                            ShowNotice(accepted ? "ОДИНАКОВЫЕ СТОПКИ ОБЪЕДИНЕНЫ" :
                                "СЕРВЕР НЕ ПОДТВЕРДИЛ ОБЪЕДИНЕНИЕ", accepted ? Cyan : Amber);
                            Refresh();
                        });
                    if (!started) ShowNotice("ОПЕРАЦИЯ ГРУЗА УЖЕ ВЫПОЛНЯЕТСЯ", Amber);
                    Refresh();
                    return;
                }
                if (inventory.TryMergeSlots(slotIndex, i))
                { ShowNotice("ОДИНАКОВЫЕ СТОПКИ ОБЪЕДИНЕНЫ", Cyan); return; }
            }
            bool moved = inventory.TrySetGridPlacement(slotIndex, column, row, inventory.IsSlotGridRotated(slotIndex));
            if (moved && DLWOnlineWorldRuntime.CanUseServerWorld)
                DLWOnlineWorldRuntime.TrySyncCargoLayout(slotIndex, column, row,
                    inventory.IsSlotGridRotated(slotIndex));
            ShowNotice(moved ? "ГРУЗ ПЕРЕМЕЩЁН" : "ЗДЕСЬ НЕДОСТАТОЧНО МЕСТА", moved ? Cyan : Amber);
            Refresh();
        }

        private bool TryGetDropCell(Vector2 screenPosition, Camera eventCamera, out int column, out int row)
        {
            column = row = -1;
            if (cargoGrid == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    cargoGrid, screenPosition, eventCamera, out Vector2 local)) return false;
            Rect rect = cargoGrid.rect;
            float nx = Mathf.InverseLerp(rect.xMin, rect.xMax, local.x);
            float ny = Mathf.InverseLerp(rect.yMin, rect.yMax, local.y);
            column = Mathf.FloorToInt(nx * GridColumns);
            row = Mathf.FloorToInt((1f - ny) * GridRows);
            return column >= 0 && column < GridColumns && row >= 0 && row < GridRows;
        }

        private bool IsVisualPlacementFree(int ignoredSlot, int column, int row, int width, int height)
        {
            inventory.GetActiveGridSize(out int columns, out int rows);
            if (column < 0 || row < 0 || column + width > columns || row + height > rows) return false;
            for (int i = 0; i < inventory.ActiveSlotCount; i++)
            {
                if (i == ignoredSlot || inventory.GetSlotAmount(i) <= 0) continue;
                inventory.GetSlotFootprint(i, out int ow, out int oh);
                int ox = inventory.GetSlotGridX(i), oy = inventory.GetSlotGridY(i);
                if (column < ox + ow && column + width > ox && row < oy + oh && row + height > oy) return false;
            }
            return true;
        }

        private void ResetGridCellColors()
        {
            inventory.GetActiveGridSize(out int columns, out int rows);
            for (int i = 0; i < gridCells.Length; i++)
            {
                int column = i % GridColumns, row = i / GridColumns;
                gridCells[i].color = column < columns && row < rows
                    ? (column >= columns - 2 ? new Color(0.36f, 0.52f, 0.62f, 1f)
                        : new Color(0.29f, 0.42f, 0.52f, 1f))
                    : new Color(0.008f, 0.018f, 0.022f, 0.94f);
            }
        }

        private void SelectSlot(int index)
        {
            if (discardPending || inventory == null || inventory.GetSlotAmount(index) <= 0)
                return;
            selectedSlotIndex = index;
            RefreshSlotSelection();
        }

        private void CancelSlotSelection()
        {
            if (discardPending)
                return;
            selectedSlotIndex = -1;
            RefreshSlotSelection();
        }

        private void DiscardSelectedSlot()
        {
            if (discardPending || inventory == null || selectedSlotIndex < 0 ||
                inventory.GetSlotAmount(selectedSlotIndex) <= 0)
            {
                CancelSlotSelection();
                return;
            }

            int slotIndex = selectedSlotIndex;
            discardPending = true;
            RefreshSlotSelection();
            if (DLWOnlineWorldRuntime.CanUseServerWorld && slotIndex < DLWSalvageInventoryState.SlotCount)
            {
                DLWOnlineCapsuleCargoRuntime.Bind(inventory);
                bool started = DLWOnlineWorldRuntime.TryDiscardCargoSlot(slotIndex,
                    (accepted, removed) => FinishDiscard(accepted, removed));
                if (!started)
                    FinishDiscard(false, 0);
                return;
            }
            FinishDiscard(true, inventory.ClearSlot(slotIndex));
        }

        private void InstallSelectedBlueprint()
        {
            if (discardPending || inventory == null || selectedSlotIndex < 0 ||
                inventory.GetSlotResourceId(selectedSlotIndex) != DLWSalvageInventoryState.OutpostBlueprintResourceId)
                return;
            if (!DLWPlayerConstructionRuntime.TryBeginOutpostPlacement(inventory, this, selectedSlotIndex))
            {
                ShowNotice("УСТАНОВКА ПОКА НЕДОСТУПНА: ДОЖДИТЕСЬ СИНХРОНИЗАЦИИ ОНЛАЙН-МИРА",
                    new Color(1f, 0.38f, 0.25f, 1f));
                return;
            }
            selectedSlotIndex = -1;
            RefreshSlotSelection();
        }

        private void FinishDiscard(bool accepted, int removed)
        {
            if (this == null)
                return;
            discardPending = false;
            selectedSlotIndex = -1;
            RefreshSlotSelection();
            ShowNotice(accepted && removed > 0
                    ? "ГРУЗ ВЫБРОШЕН: " + removed + " ЕД."
                    : accepted ? "ГРУЗ УЖЕ ОТСУТСТВУЕТ" : "СЕРВЕР НЕ ПОДТВЕРДИЛ ВЫБРОС ГРУЗА",
                accepted ? Amber : new Color(1f, 0.38f, 0.25f, 1f));
        }

        private void RefreshSlotSelection()
        {
            bool selected = inventory != null && selectedSlotIndex >= 0 &&
                selectedSlotIndex < inventory.ActiveSlotCount &&
                inventory.GetSlotAmount(selectedSlotIndex) > 0;
            if (!selected && !discardPending)
                selectedSlotIndex = -1;
            if (slotActions != null)
                slotActions.SetActive(selected || discardPending);
            if (slotActionLabel != null)
            {
                slotActionLabel.text = discardPending ? "СЕРВЕР УДАЛЯЕТ ГРУЗ..." : selected
                    ? "ГРУЗ  ·  " +
                      DLWSalvageInventoryState.GetResourceDisplayName(inventory.GetSlotResourceId(selectedSlotIndex)) +
                      "  " + inventory.GetSlotAmount(selectedSlotIndex)
                    : string.Empty;
            }
            if (slotActionDescription != null)
            {
                if (discardPending)
                    slotActionDescription.text = "Состояние слота обновляется в общем онлайн-мире.";
                else if (selected)
                {
                    string resourceId = inventory.GetSlotResourceId(selectedSlotIndex);
                    int amount = inventory.GetSlotAmount(selectedSlotIndex);
                    int unitWeight = DLWSalvageInventoryState.GetUnitWeight(resourceId);
                    slotActionDescription.text = ResourceDescription(resourceId) + "\nВЕС ЕД.: " + unitWeight +
                        "  ·  ОБЩИЙ ВЕС: " + amount * unitWeight + "\nСЕКЦИЯ: " + CargoSectionName(resourceId);
                }
                else
                    slotActionDescription.text = string.Empty;
            }
            if (discardButton != null) discardButton.interactable = selected && !discardPending &&
                inventory.GetSlotResourceId(selectedSlotIndex) != DLWSalvageInventoryState.AsyaRangeContainerResourceId;
            if (cancelButton != null) cancelButton.interactable = !discardPending;
            if (rotateButton != null) rotateButton.interactable = selected && !discardPending;
            if (splitButton != null) splitButton.interactable = selected && !discardPending &&
                inventory.GetSlotAmount(selectedSlotIndex) > 1;
            if (installButton != null)
            {
                bool blueprintSelected = selected && inventory.GetSlotResourceId(selectedSlotIndex) ==
                    DLWSalvageInventoryState.OutpostBlueprintResourceId;
                installButton.gameObject.SetActive(blueprintSelected && !discardPending);
                installButton.interactable = blueprintSelected && DLWOnlineWorldRuntime.HasFreshServerSnapshot;
            }
            for (int i = 0; i < slotOutlines.Length; i++)
            {
                if (slotOutlines[i] == null) continue;
                bool active = i == selectedSlotIndex;
                slotOutlines[i].effectColor = active ? Cyan : new Color(Amber.r, Amber.g, Amber.b, 0.48f);
                slotOutlines[i].effectDistance = active ? new Vector2(2f, -2f) : new Vector2(1f, -1f);
                if (slotBackgrounds[i] != null)
                    slotBackgrounds[i].color = active
                        ? new Color(0.035f, 0.12f, 0.145f, 0.99f)
                        : new Color(0.025f, 0.055f, 0.07f, 0.98f);
            }
        }

        private static string ResourceDescription(string resourceId)
        {
            switch (string.IsNullOrWhiteSpace(resourceId) ? string.Empty : resourceId.Trim().ToLowerInvariant())
            {
                case DLWSalvageInventoryState.StoneResourceId:
                    return "Сырое каменное сырьё. Перерабатывается в строительный камень.";
                case DLWSalvageInventoryState.MetalOreResourceId:
                    return "Металлическая руда. Перерабатывается в металлический концентрат.";
                case DLWSalvageInventoryState.MineralRegolithResourceId:
                    return "Минеральный реголит. Перерабатывается в минеральный концентрат.";
                case DLWSalvageInventoryState.ConstructionStoneResourceId:
                    return "Готовый материал для имперских сооружений и укреплений.";
                case DLWSalvageInventoryState.MetalConcentrateResourceId:
                    return "Очищенное металлическое сырьё для деталей, корпусов и механизмов.";
                case DLWSalvageInventoryState.MineralConcentrateResourceId:
                    return "Очищенные минеральные соединения для строительных смесей и производства.";
                case DLWSalvageInventoryState.MetalScrapResourceId:
                    return "Технический лом. Используется для ремонта и повторной переработки.";
                case DLWSalvageInventoryState.AsyaRangeContainerResourceId:
                    return GameLocalization.Text("dlw.slums.asya_range.container_description");
                case DLWSalvageInventoryState.WaterIceResourceId:
                    return "Технический лёд для воды, охлаждения и производственных контуров.";
                case DLWSalvageInventoryState.GasClathrateIceResourceId:
                    return "Клатратное сырьё с запертыми газами для топлива и криогенных производств.";
                case DLWSalvageInventoryState.AmmoniaCryoIceResourceId:
                    return "Аммиачное криосырьё для хладагентов, удобрений и химических контуров.";
                case DLWSalvageInventoryState.CropBiomassResourceId:
                    return "Созревшая пищевая биомасса. Перерабатывается в продовольствие.";
                case DLWSalvageInventoryState.MedicinalBiomassResourceId:
                    return "Обычное лекарственное фитосырьё для производства концентрата.";
                case DLWSalvageInventoryState.TechnicalBiomassResourceId:
                    return "Волокнистые, масличные и целлюлозные культуры для переработки.";
                case DLWSalvageInventoryState.FoodResourceId:
                    return "Запас продовольствия для экипажа и поселений.";
                case DLWSalvageInventoryState.ExpeditionRationResourceId:
                    return "Одна герметичная порция еды и питьевой воды для дальнего перелёта.";
                case DLWSalvageInventoryState.StandardEnergyCellResourceId:
                    return "Одноразовый техномагический накопитель для энергощитов и силовых модулей.";
                case DLWSalvageInventoryState.MedicinalConcentrateResourceId:
                    return "Стерильный концентрат для медицины и фармацевтического производства.";
                case DLWSalvageInventoryState.PlantFiberResourceId:
                    return "Очищенное волокно и биоматериал для тканей, панелей и композитов.";
                case DLWSalvageInventoryState.RepairKitResourceId:
                    return "Комплект деталей и инструментов для полевого ремонта.";
                case DLWSalvageInventoryState.OutpostBlueprintResourceId:
                    return "Имперский строительный пакет. Разворачивает восьмигранную космическую крепость с ангарами и хранилищем.";
                default:
                    return "Грузовой ресурс капсулы.";
            }
        }

        private static string CargoSectionName(string resourceId)
        {
            string id = string.IsNullOrWhiteSpace(resourceId) ? string.Empty : resourceId.Trim().ToLowerInvariant();
            if (id == DLWSalvageInventoryState.FuelGasConcentrateResourceId ||
                id == DLWSalvageInventoryState.CompressedOxygenResourceId ||
                id == DLWSalvageInventoryState.ExpeditionRationResourceId ||
                id == DLWSalvageInventoryState.StandardEnergyCellResourceId ||
                id == DLWSalvageInventoryState.RepairKitResourceId) return "СЕРВИСНЫЙ ОТСЕК";
            if (id == DLWSalvageInventoryState.OutpostBlueprintResourceId) return "ИНЖЕНЕРНЫЙ ОТСЕК";
            return "ОБЩИЙ ГРУЗОВОЙ ОТСЕК";
        }

        private void Update()
        {
            if (noticeText != null && noticeUntil > 0f && Time.unscaledTime >= noticeUntil)
            {
                noticeUntil = 0f;
                noticeText.text = string.Empty;
            }
        }

        private void OnDestroy()
        {
            if (inventory != null)
                inventory.Changed -= Refresh;
            DLWPlayerShipHangarService.Changed -= Refresh;
            if (storageToggle != null)
                Destroy(storageToggle);
        }

        private void Refresh()
        {
            if (inventory == null)
                return;
            int activeSlotCount = inventory.ActiveSlotCount;
            if (activeSlotCount <= 0)
                storageWindowOpen = false;
            if (storageToggle != null)
                storageToggle.SetActive(activeSlotCount > 0);
            if (storageToggleLabel != null && activeSlotCount > 0)
                storageToggleLabel.text = "Грузовой отсек";
            if (root != null)
            {
                root.gameObject.SetActive(activeSlotCount > 0 && storageWindowOpen);
                root.sizeDelta = Vector2.zero;
            }
            if (activeSlotCount <= 0 || !storageWindowOpen)
                return;

            DLWPlayerShipDefinition activeShip = DLWPlayerShipHangarService.ActiveShipDefinition;
            inventory.GetActiveGridSize(out int activeColumns, out int activeRows);
            bool[] occupied = new bool[GridCellCount];
            int occupiedCells = 0;
            for (int i = 0; i < gridCells.Length; i++)
            {
                int column = i % GridColumns;
                int row = i / GridColumns;
                bool enabled = column < activeColumns && row < activeRows;
                gridCells[i].color = enabled
                    ? (column >= activeColumns - 2 ? new Color(0.36f, 0.52f, 0.62f, 1f)
                        : new Color(0.29f, 0.42f, 0.52f, 1f))
                    : new Color(0.008f, 0.018f, 0.022f, 0.94f);
            }

            summaryText.text = "ТРЮМ " + (activeShip != null ? activeShip.DisplayName : "КОРАБЛЯ") +
                "   ·   СЕТКА " + activeColumns + "×" + activeRows + "   ·   ВЕС " + inventory.CurrentWeight + "/" +
                inventory.ActiveMaximumWeight;
            inventory.EnsureGridLayout();
            for (int i = 0; i < slotTexts.Length; i++)
            {
                int amount = i < activeSlotCount ? inventory.GetSlotAmount(i) : 0;
                bool slotAvailable = amount > 0;
                if (slotBackgrounds[i] != null)
                    slotBackgrounds[i].gameObject.SetActive(slotAvailable);
                if (!slotAvailable)
                    continue;
                string resourceId = inventory.GetSlotResourceId(i);
                inventory.GetSlotFootprint(i, out int width, out int height);
                int column = inventory.GetSlotGridX(i);
                int row = inventory.GetSlotGridY(i);
                if (column < 0 || row < 0 || column + width > activeColumns || row + height > activeRows)
                {
                    slotBackgrounds[i].gameObject.SetActive(false);
                    continue;
                }
                for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++) occupied[(row + y) * GridColumns + column + x] = true;
                occupiedCells += width * height;
                SetGridItemRect(slotBackgrounds[i].rectTransform, column, row, width, height);
                int capacity = DLWSalvageInventoryState.GetEffectiveStackCapacity(resourceId, amount);
                slotTexts[i].text = amount + "/" + capacity;
                slotTexts[i].fontSize = width > 1 ? 11f : 9f;
                slotTexts[i].color = amount >= capacity ? Amber : new Color(0.7f, 0.9f, 0.96f, 1f);
                bool isMetalScrap = resourceId == DLWSalvageInventoryState.MetalScrapResourceId;
                Sprite icon = isMetalScrap
                    ? global::DownloadedResources.Load<Sprite>(height > width
                        ? "DynastyLegacy/dlw_metal_scrap_cargo_1x2_v1"
                        : "DynastyLegacy/dlw_metal_scrap_cargo_2x1_v1")
                    : (amount > 0 ? ResolveResourceIcon(resourceId) : null);
                SetAnchors(slotIcons[i].rectTransform,
                    isMetalScrap ? new Vector2(.04f, .08f) : new Vector2(.08f, .17f),
                    isMetalScrap ? new Vector2(.96f, .92f) : new Vector2(.56f, .83f));
                SetAnchors(slotTexts[i].rectTransform,
                    isMetalScrap ? new Vector2(.05f, .02f) : new Vector2(.48f, .04f),
                    isMetalScrap ? new Vector2(.95f, .23f) : new Vector2(.97f, .96f));
                slotTexts[i].alignment = isMetalScrap
                    ? TextAlignmentOptions.BottomRight : TextAlignmentOptions.Center;
                slotIcons[i].sprite = icon;
                slotIcons[i].color = icon != null ? Color.white : new Color(1f, 1f, 1f, 0f);
            }

            string[] storedModules = DLWPlayerShipHangarService.GetStoredModuleIdsSnapshot();
            for (int i = 0; i < moduleBackgrounds.Length; i++)
            {
                DLWShipModuleDefinition module = null;
                bool visible = i < storedModules.Length &&
                    DLWShipModuleCatalog.TryGet(storedModules[i], out module);
                moduleBackgrounds[i].gameObject.SetActive(visible);
                if (!visible) continue;
                const int width = 2;
                const int height = 2;
                if (!TryPlaceGridItem(occupied, activeColumns, activeRows, width, height,
                        out int column, out int row))
                {
                    moduleBackgrounds[i].gameObject.SetActive(false);
                    continue;
                }
                occupiedCells += width * height;
                SetGridItemRect(moduleBackgrounds[i].rectTransform, column, row, width, height);
                moduleIcons[i].sprite = global::DownloadedResources.Load<Sprite>(module.SpriteResourcePath);
                moduleIcons[i].color = moduleIcons[i].sprite != null ? Color.white : Color.clear;
                moduleTexts[i].text = module.DisplayName + "\n2×2";
            }
            summaryText.text += "   ·   ЗАНЯТО " + occupiedCells + "/" + (activeColumns * activeRows) + " КЛЕТОК";
            RefreshSlotSelection();
        }

        private void ShowModuleInfo(int moduleIndex)
        {
            string[] stored = DLWPlayerShipHangarService.GetStoredModuleIdsSnapshot();
            if (moduleIndex < 0 || moduleIndex >= stored.Length ||
                !DLWShipModuleCatalog.TryGet(stored[moduleIndex], out DLWShipModuleDefinition module)) return;
            selectedSlotIndex = -1;
            RefreshSlotSelection();
            ShowNotice(module.DisplayName + " · 2×2 · УСТАНОВКА В МАСТЕРСКОЙ", Cyan);
        }

        private static void GetCargoFootprint(string resourceId, out int width, out int height)
        {
            string id = string.IsNullOrWhiteSpace(resourceId) ? string.Empty : resourceId.Trim().ToLowerInvariant();
            if (id == DLWSalvageInventoryState.OutpostBlueprintResourceId)
            {
                width = 3; height = 2; return;
            }
            if (DLWCarbonResourcePresentation.IsRaw(id) || id == DLWSalvageInventoryState.StoneResourceId ||
                id == DLWSalvageInventoryState.MetalOreResourceId ||
                id == DLWSalvageInventoryState.MineralRegolithResourceId ||
                id == DLWSalvageInventoryState.WaterIceResourceId ||
                id == DLWSalvageInventoryState.GasClathrateIceResourceId ||
                id == DLWSalvageInventoryState.AmmoniaCryoIceResourceId)
            {
                width = 2; height = 2; return;
            }
            if (id == DLWSalvageInventoryState.CompressedOxygenResourceId ||
                id == DLWSalvageInventoryState.FuelGasConcentrateResourceId ||
                id == DLWSalvageInventoryState.RepairKitResourceId)
            {
                width = 1; height = 2; return;
            }
            if (id == DLWSalvageInventoryState.ExpeditionRationResourceId ||
                id == DLWSalvageInventoryState.StandardEnergyCellResourceId)
            {
                width = 1; height = 1; return;
            }
            width = 2; height = 1;
        }

        private static bool TryPlaceGridItem(bool[] occupied, int columns, int rows, int width, int height,
            out int placedColumn, out int placedRow)
        {
            for (int row = 0; row <= rows - height; row++)
            for (int column = 0; column <= columns - width; column++)
            {
                bool free = true;
                for (int y = 0; y < height && free; y++)
                for (int x = 0; x < width; x++)
                    if (occupied[(row + y) * GridColumns + column + x]) { free = false; break; }
                if (!free) continue;
                for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    occupied[(row + y) * GridColumns + column + x] = true;
                placedColumn = column;
                placedRow = row;
                return true;
            }
            placedColumn = placedRow = -1;
            return false;
        }

        private static void SetGridItemRect(RectTransform rect, int column, int row, int width, int height)
        {
            const float gap = 0.006f;
            float unitX = (1f - gap * 2f) / GridColumns;
            float unitY = (1f - gap * 2f) / GridRows;
            float xMin = gap + column * unitX;
            float xMax = gap + (column + width) * unitX - gap;
            float yMax = 1f - gap - row * unitY;
            float yMin = 1f - gap - (row + height) * unitY + gap;
            SetAnchors(rect, new Vector2(xMin, yMin), new Vector2(xMax, yMax));
        }

        internal static Sprite ResolveResourceIcon(string resourceId)
        {
            string normalized = string.IsNullOrWhiteSpace(resourceId) ? string.Empty : resourceId.Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(normalized))
                return null;
            if (iconCache.TryGetValue(normalized, out Sprite cached))
                return cached;
            if (DLWPersonalItemPresentation.IsSalvageWorkshopEquipment(normalized))
            {
                Sprite equipment = DLWPersonalItemPresentation.ResolveSprite(normalized, null);
                if (equipment != null) iconCache[normalized] = equipment;
                return equipment;
            }
            string path;
            switch (normalized)
            {
                case DLWSalvageInventoryState.RepairKitResourceId: path = "DynastyLegacy/dlw_icon_repair_kit_manual_v09"; break;
                case DLWSalvageInventoryState.StoneResourceId: path = (global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_icon_raw_stone_v16") != null ? "DynastyLegacy/dlw_icon_raw_stone_v16" : "DynastyLegacy/dlw_icon_raw_stone_v1"); break;
                case DLWSalvageInventoryState.MetalOreResourceId: path = "DynastyLegacy/dlw_icon_raw_metal_ore_manual_v09"; break;
                case DLWSalvageInventoryState.NeodymiumOreResourceId: path = "DynastyLegacy/dlw_icon_raw_metal_ore_v1"; break;
                case DLWSalvageInventoryState.MineralRegolithResourceId: path = "DynastyLegacy/dlw_icon_raw_mineral_regolith_manual_v04"; break;
                case DLWSalvageInventoryState.ConstructionStoneResourceId: path = (global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_icon_construction_stone_v06") != null ? "DynastyLegacy/dlw_icon_construction_stone_v06" : "DynastyLegacy/dlw_icon_construction_stone_v1"); break;
                case DLWSalvageInventoryState.MetalConcentrateResourceId: path = (global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_icon_metal_concentrate_v04") != null ? "DynastyLegacy/dlw_icon_metal_concentrate_v04" : "DynastyLegacy/dlw_icon_metal_concentrate_v1"); break;
                case DLWSalvageInventoryState.MineralConcentrateResourceId: path = (global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_icon_mineral_concentrate_v03") != null ? "DynastyLegacy/dlw_icon_mineral_concentrate_v03" : "DynastyLegacy/dlw_icon_mineral_concentrate_v1"); break;
                case DLWSalvageInventoryState.NeodymiumConcentrateResourceId: path = "DynastyLegacy/dlw_icon_metal_concentrate_v1"; break;
                case DLWSalvageInventoryState.WaterIceResourceId: path = "DynastyLegacy/dlw_icon_raw_water_ice_manual_v10"; break;
                case DLWSalvageInventoryState.GasClathrateIceResourceId: path = "DynastyLegacy/dlw_icon_raw_clathrate_ice_manual_v05"; break;
                case DLWSalvageInventoryState.AmmoniaCryoIceResourceId: path = "DynastyLegacy/dlw_icon_raw_ammonia_ice_manual_v19"; break;
                case DLWSalvageInventoryState.FuelGasConcentrateResourceId: path = "DynastyLegacy/dlw_icon_fuel_gas_concentrate_manual_v19_portrait"; break;
                case DLWSalvageInventoryState.AmmoniaRefrigerantResourceId: path = "DynastyLegacy/dlw_icon_ammonia_refrigerant_manual_v31"; break;
                case DLWSalvageInventoryState.CompressedOxygenResourceId: path = "DynastyLegacy/dlw_icon_compressed_oxygen_manual_v10"; break;
                case DLWSalvageInventoryState.CropBiomassResourceId: path = "DynastyLegacy/dlw_icon_crop_biomass_v1"; break;
                case DLWSalvageInventoryState.MedicinalBiomassResourceId: path = "DynastyLegacy/dlw_icon_medicinal_biomass_v1"; break;
                case DLWSalvageInventoryState.TechnicalBiomassResourceId: path = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_icon_technical_biomass_v02") != null ? "DynastyLegacy/dlw_icon_technical_biomass_v02" : "DynastyLegacy/dlw_icon_technical_biomass_v1"; break;
                case DLWSalvageInventoryState.FoodResourceId: path = "DynastyLegacy/dlw_icon_food_v1"; break;
                case DLWSalvageInventoryState.ExpeditionRationResourceId: path = "DynastyLegacy/dlw_icon_expedition_ration_v1"; break;
                case DLWSalvageInventoryState.StandardEnergyCellResourceId: path = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_icon_standard_energy_cell_v03") != null ? "DynastyLegacy/dlw_icon_standard_energy_cell_v03" : "DynastyLegacy/dlw_icon_standard_energy_cell_v1"; break;
                case DLWSalvageInventoryState.MedicinalConcentrateResourceId: path = "DynastyLegacy/dlw_icon_medicinal_concentrate_v1"; break;
                case DLWSalvageInventoryState.PlantFiberResourceId: path = "DynastyLegacy/dlw_icon_plant_fiber_v1"; break;
                case DLWSalvageInventoryState.MetalScrapResourceId: path = "DynastyLegacy/dlw_metal_scrap_cargo_v1"; break;
                case DLWSalvageInventoryState.AsyaRangeContainerResourceId: path = DLWSalvageInventoryState.AsyaRangeContainerIconPath; break;
                case DLWSalvageInventoryState.OutpostBlueprintResourceId: path = "DynastyLegacy/dlw_player_outpost_v3"; break;
                default: path = string.Empty; break;
            }
            path = DLWCarbonResourcePresentation.IconPath(normalized) ?? path;
            Sprite icon = string.IsNullOrEmpty(path) ? null : global::DownloadedResources.Load<Sprite>(path);
            iconCache[normalized] = icon;
            return icon;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            gameObject.transform.SetParent(parent, false);
            Image image = gameObject.GetComponent<Image>();
            image.color = color;
            DLWPhoneHudStyle.LegacyImage(image); return image;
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
            text.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(text);
            DLWPhoneHudStyle.LegacyText(text); return text;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
    }

    [RequireComponent(typeof(CanvasGroup))]
    internal sealed class DLWCargoGridDragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private DLWSalvageInventoryHud owner;
        private RectTransform rect;
        private CanvasGroup canvasGroup;
        private int slotIndex;
        private bool dragging;

        internal void Configure(DLWSalvageInventoryHud hud, int index)
        {
            owner = hud;
            slotIndex = index;
            rect = transform as RectTransform;
            canvasGroup = GetComponent<CanvasGroup>();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (owner == null || rect == null || canvasGroup == null) return;
            dragging = true;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.alpha = 0.82f;
            rect.SetAsLastSibling();
            owner.PreviewGridDrop(slotIndex, eventData.position, eventData.pressEventCamera);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!dragging || rect == null) return;
            rect.position = eventData.position;
            owner.PreviewGridDrop(slotIndex, eventData.position, eventData.pressEventCamera);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!dragging) return;
            RestoreDragState();
            if (owner != null)
                owner.CompleteGridDrop(slotIndex, eventData.position, eventData.pressEventCamera);
        }

        private void OnDisable() => RestoreDragState();

        private void RestoreDragState()
        {
            if (!dragging) return;
            dragging = false;
            if (canvasGroup == null) return;
            canvasGroup.blocksRaycasts = true;
            canvasGroup.alpha = 1f;
        }
    }

    internal sealed class DLWScrapPickupFeed : MonoBehaviour
    {
        private static DLWScrapPickupFeed current;
        private readonly List<(RectTransform row, CanvasGroup fade, float began, bool cargo)> rows = new(4);
        private DLWSalvageInventoryState inventory;
        private Dictionary<string, QuestStack> questItems;
        private readonly Dictionary<string, int> reputation = new Dictionary<string, int>(StringComparer.Ordinal);
        private string reputationOwner, reputationSession;
        private string observedCharacter, observedToken;
        private float nextBagRead;

        [Serializable] private sealed class BagResponse { public bool success; public QuestBag inventory; }
        [Serializable] private sealed class QuestBag { public QuestItem[] items; }
        [Serializable] private sealed class QuestItem
        {
            public string itemId, title, category, iconResourcePath;
            public int quantity;
        }
        private struct QuestStack
        {
            internal QuestItem item;
            internal int quantity;
        }

        internal static void RefreshQuestItems()
        {
            if (current != null) current.nextBagRead = 0f;
        }

        internal static void Bind(RectTransform parent, DLWSalvageInventoryState cargo)
        {
            if (current != null && current.transform.parent == parent)
            {
                current.inventory = cargo;
                return;
            }
            var root = new GameObject("ScrapPickupFeed", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent,false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f,0f);
            root.anchoredPosition = new Vector2(0f,DLWCharacterQuickSlotsRuntime.FlightReadoutOffset(parent) + 88f);
            root.sizeDelta = new Vector2(690f,0f);
            current = root.gameObject.AddComponent<DLWScrapPickupFeed>();
            current.inventory = cargo;
            current.StartCoroutine(current.ObserveQuestBag());
        }

        internal static void Report(int amount, int bonusAmount = 0)
        {
            if (current != null && amount > 0) current.Push(amount, bonusAmount);
        }

        internal static void ReportFull()
        {
            if (current != null && current.inventory.MetalScrapCapacity > 0)
                current.Push(0);
        }

        internal static void ReportCurrency(long delta)
        {
            if (delta != 0 && current != null)
                current.ReportDelta(delta, DLWImperialCurrencyService.CurrencyCode, DLWImperialCurrencyService.IconPath);
        }

        internal static void RefreshSlumsReputation()
        {
            if (current != null)
                current.StartCoroutine(DLWMissingChildQuest.FetchSlumsReputation(_ => { }));
        }

        internal static void ObserveReputation(string key, int points, string label, string iconPath)
        {
            if (current == null) return;
            string owner = DLWOnlineCharacterRosterService.ActiveCharacterId;
            string session = ProfileService.GetCurrentSessionToken();
            if (string.IsNullOrEmpty(owner) || string.IsNullOrEmpty(session)) return;
            if (owner != current.reputationOwner || session != current.reputationSession)
            {
                current.reputation.Clear();
                current.reputationOwner = owner;
                current.reputationSession = session;
            }
            if (current.reputation.TryGetValue(key, out int previous) && previous != points)
                current.ReportDelta((long)points - previous, label, iconPath);
            current.reputation[key] = points;
        }

        private void ReportDelta(long delta, string label, string iconPath)
        {
            string amount = delta > 0 ? $"+{delta:N0}" : $"−{-delta:N0}";
            ShowNotice($"{amount} · {label}", global::DownloadedResources.Load<Sprite>(iconPath),
                delta > 0 ? new Color(.49f,.92f,.65f) : new Color(1f,.62f,.43f), false);
        }

        internal static void ReportNotice(string message) =>
            current?.ShowNotice(message, null, new Color(1f,.77f,.45f), false);

        internal static void ReportCurrencyBonus(string message) =>
            current?.ShowNotice(message,
                global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath),
                new Color(.49f,.92f,.65f), false);

        private void Push(int amount, int bonusAmount = 0)
        {
            int capacity = inventory.MetalScrapCapacity;
            int bonus = Mathf.Clamp(bonusAmount, 0, Mathf.Max(0, amount));
            string amountText = bonus > 0 ? $"{amount - bonus}+{bonus}" : amount.ToString();
            string message = amount <= 0
                ? GameLocalization.Text("dlw.sector.scrap_hold_full")
                : capacity > 0
                    ? GameLocalization.Format("dlw.sector.scrap_pickup", amountText, inventory.TotalMetalScrap, capacity)
                    : GameLocalization.Format("dlw.sector.scrap_pickup_amount", amountText);
            ShowNotice(message, global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_metal_scrap_cargo_v1"),
                new Color(1f,.82f,.46f), true);
        }

        private void ShowNotice(string message, Sprite sprite, Color color, bool cargo)
        {
            if (rows.Count == 4)
            {
                Destroy(rows[3].row.gameObject);
                rows.RemoveAt(3);
            }
            var panel = DLWMarketUi.CreateImage(transform,"ScrapPickup",Color.white);
            DLWPhoneHudStyle.GlassPanel(panel,16f);
            panel.raycastTarget = false;
            var row = panel.rectTransform;
            row.anchorMin = row.anchorMax = row.pivot = new Vector2(.5f,0f);
            row.sizeDelta = new Vector2(690f,48f);
            var icon = DLWMarketUi.CreateImage(row,"ScrapIcon",Color.white);
            icon.rectTransform.anchorMin = new Vector2(0f,.08f);
            icon.rectTransform.anchorMax = new Vector2(0f,.92f);
            icon.rectTransform.offsetMin = new Vector2(12f,0f);
            icon.rectTransform.offsetMax = new Vector2(50f,0f);
            icon.sprite = sprite;
            if (sprite == null)
            {
                var fallback = DLWPhoneHudStyle.Icon(row, "backpack", color, 38f, 0f);
                fallback.raycastTarget = false;
                fallback.rectTransform.anchorMin = icon.rectTransform.anchorMin;
                fallback.rectTransform.anchorMax = icon.rectTransform.anchorMax;
                fallback.rectTransform.offsetMin = icon.rectTransform.offsetMin;
                fallback.rectTransform.offsetMax = icon.rectTransform.offsetMax;
            }
            icon.enabled = sprite != null;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var text = DLWObjectWindowUi.Label(row,"PickupAmount",message,27f,
                Vector2.zero,Vector2.one);
            text.rectTransform.offsetMin = new Vector2(59f,2f);
            text.rectTransform.offsetMax = new Vector2(-20f,-2f);
            float preferred = text.GetPreferredValues(message,float.PositiveInfinity,float.PositiveInfinity).x;
            float availableWidth = Mathf.Clamp(((RectTransform)transform.parent).rect.width - 40f,220f,690f);
            row.sizeDelta = new Vector2(Mathf.Clamp(preferred + 79f,180f,availableWidth),48f);
            text.color = color;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            var fade = row.gameObject.AddComponent<CanvasGroup>();
            fade.alpha = 0f;
            fade.blocksRaycasts = false;
            fade.interactable = false;
            rows.Insert(0,(row,fade,Time.unscaledTime,cargo));
            transform.SetAsLastSibling();
        }

        private void Update()
        {
            if (rows.Count == 0) return;
            bool canCarryScrap = inventory.MetalScrapCapacity > 0;
            var root = (RectTransform)transform;
            float offset = DLWCharacterQuickSlotsRuntime.FlightReadoutOffset((RectTransform)root.parent) + 88f;
            if (!Mathf.Approximately(root.anchoredPosition.y,offset)) root.anchoredPosition = new Vector2(0f,offset);
            for (int index = rows.Count - 1; index >= 0; index--)
            {
                var item = rows[index];
                float age = Time.unscaledTime - item.began;
                if (age >= 3.2f || (item.cargo && !canCarryScrap))
                {
                    Destroy(item.row.gameObject);
                    rows.RemoveAt(index);
                    continue;
                }
                float rise = Mathf.Lerp(-12f,0f,Mathf.Clamp01(age / .2f)) + index * 54f;
                item.row.anchoredPosition = Vector2.Lerp(item.row.anchoredPosition,new Vector2(0f,rise),
                    1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
                item.fade.alpha = Mathf.Min(Mathf.Clamp01(age / .15f),Mathf.Clamp01((3.2f - age) / .45f));
            }

        }

        private IEnumerator ObserveQuestBag()
        {
            var tick = new WaitForSecondsRealtime(.75f);
            while (true)
            {
                string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                string token = ProfileService.GetCurrentSessionToken();
                if (character != observedCharacter || token != observedToken)
                {
                    observedCharacter = character;
                    observedToken = token;
                    questItems = null;
                    nextBagRead = 0f;
                    for (int index = rows.Count - 1; index >= 0; index--)
                    {
                        if (rows[index].cargo) continue;
                        Destroy(rows[index].row.gameObject);
                        rows.RemoveAt(index);
                    }
                }

                if (Time.unscaledTime >= nextBagRead && !string.IsNullOrEmpty(character) &&
                    !string.IsNullOrEmpty(token) && DLWOnlineWorldRuntime.CanUseServerWorld)
                {
                    nextBagRead = float.PositiveInfinity;
                    string path = "/dynasty/world/characters/" + UnityWebRequest.EscapeURL(character) + "/characteristics";
                    using var request = UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path));
                    BackendEndpoints.ApplyClientVersionHeaders(request);
                    ProfileService.ApplySessionAuthorization(request, token);
                    request.timeout = 8;
                    yield return request.SendWebRequest();
                    if (request.result == UnityWebRequest.Result.Success &&
                        character == DLWOnlineCharacterRosterService.ActiveCharacterId &&
                        token == ProfileService.GetCurrentSessionToken())
                    {
                        BagResponse response = null;
                        try { response = JsonUtility.FromJson<BagResponse>(request.downloadHandler.text); }
                        catch (ArgumentException) { }
                        if (response?.success == true && response.inventory != null)
                            CompareQuestBag(response.inventory.items);
                    }
                    else if (questItems == null && nextBagRead == float.PositiveInfinity)
                        nextBagRead = Time.unscaledTime + 8f;
                }
                yield return tick;
            }
        }

        private void CompareQuestBag(QuestItem[] items)
        {
            var next = new Dictionary<string, QuestStack>(StringComparer.Ordinal);
            foreach (QuestItem item in items ?? Array.Empty<QuestItem>())
            {
                if (item == null || item.quantity <= 0 || string.IsNullOrEmpty(item.itemId) ||
                    !string.Equals(item.category, "quest", StringComparison.OrdinalIgnoreCase)) continue;
                next.TryGetValue(item.itemId, out QuestStack stack);
                next[item.itemId] = new QuestStack { item = item, quantity = stack.quantity + item.quantity };
            }

            if (questItems != null)
            {
                foreach (var pair in next)
                {
                    questItems.TryGetValue(pair.Key, out QuestStack previous);
                    if (pair.Value.quantity > previous.quantity)
                        ReportQuestDelta(pair.Value.item, pair.Value.quantity - previous.quantity);
                }
                foreach (var pair in questItems)
                {
                    next.TryGetValue(pair.Key, out QuestStack remaining);
                    if (pair.Value.quantity > remaining.quantity)
                        ReportQuestDelta(pair.Value.item, remaining.quantity - pair.Value.quantity);
                }
            }
            questItems = next;
        }

        private void ReportQuestDelta(QuestItem item, int delta)
        {
            string title = DLWPersonalItemPresentation.QuestTitle(item.itemId, item.title);
            string amount = delta > 0 ? $"+{delta}" : $"−{-delta}";
            ShowNotice($"{amount} · {title}", DLWPersonalItemPresentation.ResolveSprite(item.itemId, item.iconResourcePath),
                delta > 0 ? new Color(.49f,.92f,.65f) : new Color(1f,.62f,.43f), false);
        }

        private void OnDestroy()
        {
            if (current == this) current = null;
        }
    }

    internal static class DLWJettisonedCargoRegistry
    {
        private static readonly Dictionary<string, DLWJettisonedCargoView> Views = new Dictionary<string, DLWJettisonedCargoView>(StringComparer.Ordinal);
        private static readonly HashSet<string> Seen = new HashSet<string>(StringComparer.Ordinal);

        internal static void BeginSnapshot() => Seen.Clear();

        internal static void Apply(string entityId, string resourceId, int amount, float x, float y,
            double expiresAtUnix, DLWPlayerCapsuleController player, string[] resourceIds = null, int[] amounts = null)
        {
            if (string.IsNullOrWhiteSpace(entityId) || amount <= 0 ||
                (expiresAtUnix > 0d && expiresAtUnix <= DLWImperialWorldClock.UtcNowSeconds)) return;
            Seen.Add(entityId);
            if (!Views.TryGetValue(entityId, out DLWJettisonedCargoView view) || view == null)
            {
                RectTransform parent = player != null ? player.transform.parent as RectTransform : null;
                if (parent == null) return;
                GameObject root = new GameObject("JettisonedCargo_" + entityId,
                    typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
                root.transform.SetParent(parent, false);
                RectTransform rect = root.GetComponent<RectTransform>(); rect.sizeDelta = new Vector2(128f, 128f);
                Image cargoImage = root.GetComponent<Image>(); cargoImage.sprite = ResolveIcon(resourceId);
                cargoImage.preserveAspect = true; cargoImage.raycastTarget = false;
                cargoImage.color = cargoImage.sprite != null ? Color.white : new Color(0.25f, 0.86f, 1f, 0.9f);
                Outline cargoOutline = root.GetComponent<Outline>();
                cargoOutline.effectColor = new Color(0.2f, 0.9f, 1f, 0.85f);
                cargoOutline.effectDistance = new Vector2(2f, -2f);
                TMP_Text label = CreateCargoLabel(root.transform);
                view = root.AddComponent<DLWJettisonedCargoView>();
                view.Initialize(entityId, player, label); Views[entityId] = view;
            }
            view.Apply(resourceId, amount, new Vector2(x, y), expiresAtUnix, resourceIds, amounts);
        }

        internal static void EndSnapshot()
        {
            List<string> stale = null;
            foreach (KeyValuePair<string, DLWJettisonedCargoView> pair in Views)
                if (!Seen.Contains(pair.Key)) { stale ??= new List<string>(); stale.Add(pair.Key); }
            if (stale == null) return;
            foreach (string id in stale)
            {
                if (Views[id] != null) UnityEngine.Object.Destroy(Views[id].gameObject);
                Views.Remove(id);
            }
        }

        private static TMP_Text CreateCargoLabel(Transform parent)
        {
            GameObject labelObject = new GameObject("CargoLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(parent, false);
            RectTransform rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(-0.5f, -0.35f); rect.anchorMax = new Vector2(1.5f, 0.05f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            TMP_Text label = labelObject.GetComponent<TMP_Text>();
            label.alignment = TextAlignmentOptions.Center; label.fontSize = 12f; label.fontStyle = FontStyles.Bold;
            label.color = new Color(0.3f, 0.9f, 1f, 1f); label.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(label); return label;
        }

        private static Sprite ResolveIcon(string resourceId)
        {
            return global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_loot_cargo_pod_v1");
        }
    }

    internal sealed class DLWJettisonedCargoView : MonoBehaviour
    {
        private string entityId; private DLWPlayerCapsuleController player; private RectTransform rect;
        private TMP_Text label; private Vector2 serverPosition; private float pickupRetryAt; private bool pickupPending;
        private double expiresAtUnix;

        internal void Initialize(string id, DLWPlayerCapsuleController capsule, TMP_Text text)
        { entityId = id; player = capsule; label = text; rect = transform as RectTransform; }

        internal void Apply(string resourceId, int amount, Vector2 position, double expiration, string[] resourceIds, int[] amounts)
        {
            serverPosition = position;
            expiresAtUnix = expiration;
            if (label != null)
            {
                int types = 0;
                if (resourceIds != null && amounts != null)
                    for (int i = 0; i < Mathf.Min(resourceIds.Length, amounts.Length); i++)
                        if (amounts[i] > 0) types++;
                label.text = types > 1 ? "ТРОФЕЙНЫЙ КОНТЕЙНЕР · " + types + " ТИПА · " + amount + " ЕД."
                    : DLWSalvageInventoryState.GetResourceDisplayName(resourceId) + " ×" + amount;
            }
        }

        private void Update()
        {
            if (rect == null) return;
            if (expiresAtUnix > 0d && expiresAtUnix <= DLWImperialWorldClock.UtcNowSeconds)
            {
                gameObject.SetActive(false);
                return;
            }
            float bob = Mathf.Sin(Time.unscaledTime * 1.25f + entityId.GetHashCode() * 0.001f) * 10f;
            rect.anchoredPosition = serverPosition + new Vector2(0f, bob);
            rect.Rotate(0f, 0f, 9f * Time.unscaledDeltaTime);
            if (pickupPending || player == null || Time.unscaledTime < pickupRetryAt) return;
            RectTransform playerRect = player.transform as RectTransform;
            if (playerRect == null || Vector2.Distance(playerRect.anchoredPosition, serverPosition) > 205f) return;
            pickupPending = DLWOnlineWorldRuntime.TryPickupJettisonedCargo(entityId, (accepted, amount) =>
            {
                if (this == null) return;
                pickupPending = false; pickupRetryAt = Time.unscaledTime + (accepted ? 5f : 1.5f);
                if (accepted) gameObject.SetActive(false);
            });
            if (!pickupPending) pickupRetryAt = Time.unscaledTime + 1f;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWSalvageDebrisField : MonoBehaviour
    {
        private static readonly string[] ResourcePaths =
        {
            "DynastyLegacy/dlw_metal_scrap_pile_01_v1",
            "DynastyLegacy/dlw_metal_scrap_pile_02_v1",
            "DynastyLegacy/dlw_metal_scrap_pile_03_v1",
            "DynastyLegacy/dlw_metal_scrap_pile_04_v1",
            "DynastyLegacy/dlw_metal_scrap_pile_05_v1",
            "DynastyLegacy/dlw_metal_scrap_pile_06_v1"
        };

        private const int MaximumActiveDebris = 26;

        private sealed class FlyingDebris
        {
            internal RectTransform Root;
            internal Image Image;
            internal Vector2 Velocity;
            internal float RotationSpeed;
            internal Vector2 SavedVelocity;
            internal float SavedRotationSpeed;
            internal int MetalAmount;
            internal bool EnteredWorld;
            internal bool VisualCapture;
        }
        private FlyingDebris tractorTarget;
        private FlyingDebris nearbyScrap;
        private Button collectScrap;
        private RectTransform tractorBeam;
        private AudioSource tractorAudio;
        private const float TractorRadius = 360f;
        private float nextTractorScan;
        private bool onlineScrapPending;

        private readonly List<FlyingDebris> activeDebris = new List<FlyingDebris>(MaximumActiveDebris);
        internal int VisibleScrapCount
        {
            get
            {
                int count = 0;
                foreach (var debris in activeDebris)
                    if (debris.EnteredWorld && debris.Root != null)
                        count++;
                return count;
            }
        }
        private readonly Sprite[] sprites = new Sprite[ResourcePaths.Length];
        private RectTransform worldRoot;
        private RectTransform capsule;
        private DLWPlayerCapsuleController capsuleController;
        private DLWSalvageInventoryState inventory;
        private DLWSalvageInventoryHud hud;
        private float nextSpawnTime;
        private float fullNoticeCooldown;

        private RectTransform selectionPlate;
        private RectTransform selectionTarget;
        private RectTransform infoWindow;

        internal static DLWSalvageDebrisField Create(RectTransform parent, RectTransform playerCapsule, DLWSalvageInventoryState state, DLWSalvageInventoryHud inventoryHud, RectTransform uiRoot)
        {
            DLWSalvageDebrisField field = parent.gameObject.AddComponent<DLWSalvageDebrisField>();
            field.worldRoot = parent;
            field.capsule = playerCapsule;
            field.capsuleController = playerCapsule != null ? playerCapsule.GetComponent<DLWPlayerCapsuleController>() : null;
            field.inventory = state;
            field.hud = inventoryHud;
            field.BuildScrapSelection(uiRoot);
            field.collectScrap = DLWObjectActionRuntime.IconButton(uiRoot, "CollectNearbyScrap", "package",
                new Color(.44f,.91f,.66f), field.StartTractor);
            var collectRect = field.collectScrap.image.rectTransform;
            collectRect.anchorMin = collectRect.anchorMax = uiRoot.pivot;
            collectRect.sizeDelta = new Vector2(90f,90f);
            field.collectScrap.gameObject.SetActive(false);
            field.LoadSprites();
            field.nextSpawnTime = Time.unscaledTime + 0.7f;
            return field;
        }

        private void BuildScrapSelection(RectTransform uiRoot)
        {
            var plate = new GameObject("SelectedScrap", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            selectionPlate = plate.rectTransform;
            selectionPlate.SetParent(uiRoot, false);
            DLWMarketUi.SetAnchors(selectionPlate, new Vector2(.36f,.71f), new Vector2(.64f,.78f));
            DLWPhoneHudStyle.GlassPanel(plate, 20f);
            var title = DLWObjectWindowUi.Label(selectionPlate, "Title", GameLocalization.Text("dlw.sector.scrap"), 30f,
                Vector2.zero, Vector2.one);
            title.rectTransform.offsetMin = new Vector2(18f, 4f);
            title.rectTransform.offsetMax = new Vector2(-124f, -4f);
            title.alignment = TextAlignmentOptions.MidlineLeft;
            var info = DLWObjectActionRuntime.IconButton(selectionPlate, "Info", "info", new Color(.44f,.86f,.94f), () =>
            {
                if (selectionTarget == null || infoWindow != null) return;
                infoWindow = DLWObjectWindowUi.Frame(uiRoot, "ScrapInfo", GameLocalization.Text("dlw.sector.scrap"),
                    () => { Destroy(infoWindow.gameObject); infoWindow = null; });
                DLWObjectWindowUi.Label(infoWindow, "Description", GameLocalization.Text("dlw.sector.scrap_description"), 34f,
                    new Vector2(.06f,.18f), new Vector2(.94f,.82f)).alignment = TextAlignmentOptions.TopLeft;
                if(gameObject.scene.name=="DLW_ShadowsQuarter")
                {
                    Canvas canvas=infoWindow.GetComponentInParent<Canvas>();if(canvas!=null)infoWindow.SetParent(canvas.rootCanvas.transform,false);
                    infoWindow.localScale=Vector3.one;infoWindow.gameObject.AddComponent<DLWSector34InformationFullscreen>();
                    var background=infoWindow.GetComponent<Image>();background.transform.Find("GlassSurface")?.gameObject.SetActive(false);
                    background.overrideSprite=null;background.sprite=null;background.color=new Color(.125f,.153f,.161f,1);
                    foreach(Shadow edge in background.GetComponents<Shadow>())edge.enabled=false;
                    foreach(TMP_Text text in infoWindow.GetComponentsInChildren<TMP_Text>(true))
                    {DLWCharacterSelectionMenuSkin.ApplyFont(text);text.fontSize=text.fontSizeMax=text.name=="Title"?48:36;text.fontSizeMin=32;text.color=new Color(.90f,.85f,.76f);}
                }
            });
            var close = DLWObjectActionRuntime.IconButton(selectionPlate, "Close", "close", new Color(1f,.74f,.43f), () =>
            {
                selectionTarget = null;
                selectionPlate.gameObject.SetActive(false);
            });
            PositionScrapPlateButton(info, 66f);
            PositionScrapPlateButton(close, 10f);
            if(gameObject.scene.name=="DLW_ShadowsQuarter")
            {
                DLWMarketUi.SetAnchors(selectionPlate,new Vector2(.30f,.70f),new Vector2(.70f,.82f));
                ScrapPlateSurface(plate);
                DLWCharacterSelectionMenuSkin.ApplyFont(title);title.fontSize=title.fontSizeMax=40f;
                title.fontSizeMin=34f;title.enableAutoSizing=true;title.color=new Color(.90f,.85f,.76f);
                title.rectTransform.offsetMin=new Vector2(28,8);title.rectTransform.offsetMax=new Vector2(-180,-8);
                PositionScrapPlateButton(info,94f);PositionScrapPlateButton(close,16f);
                foreach(Button button in new[]{info,close})
                {
                    ScrapPlateSurface(button.image);button.image.rectTransform.sizeDelta=new Vector2(64,64);
                    if(button.transform.Find("Icon") is RectTransform iconRect)
                    {iconRect.sizeDelta=new Vector2(34,34);iconRect.GetComponent<Image>().color=new Color(.84f,.69f,.49f);}
                }
                if(close.transform.Find("Icon") is Transform oldClose)oldClose.gameObject.SetActive(false);
                var glyph=new GameObject("CloseGlyph",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWSector34CloseGlyph)).GetComponent<DLWSector34CloseGlyph>();
                glyph.transform.SetParent(close.transform,false);glyph.rectTransform.anchorMin=glyph.rectTransform.anchorMax=new Vector2(.5f,.5f);
                glyph.rectTransform.sizeDelta=new Vector2(30,30);glyph.color=new Color(.84f,.69f,.49f);glyph.raycastTarget=false;
            }
            selectionPlate.gameObject.SetActive(false);
        }

        private static void ScrapPlateSurface(Image image)
        {
            image.transform.Find("GlassSurface")?.gameObject.SetActive(false);
            image.overrideSprite=null;image.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Sector34InformationV01/button");
            image.type=Image.Type.Sliced;image.color=Color.white;
            foreach(Shadow shadow in image.GetComponents<Shadow>())shadow.enabled=false;
        }

        private static void PositionScrapPlateButton(Button button, float rightInset)
        {
            var rect = button.image.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, .5f);
            rect.sizeDelta = new Vector2(48f, 48f);
            rect.anchoredPosition = new Vector2(-rightInset, 0f);
            if (rect.Find("Icon") is RectTransform icon)
                icon.sizeDelta = new Vector2(24f, 24f);
        }

        private void LoadSprites()
        {
            for (int i = 0; i < sprites.Length; i++)
            {
                sprites[i] = global::DownloadedResources.Load<Sprite>(ResourcePaths[i]);
                if (sprites[i] == null)
                    Debug.LogError("[DynastyLegacy] Metal scrap sprite is missing: " + ResourcePaths[i]);
            }
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            if (activeDebris.Count < MaximumActiveDebris && now >= nextSpawnTime)
            {
                SpawnDebris();
                nextSpawnTime = now + UnityEngine.Random.Range(1.05f, 2.1f);
            }

            float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            bool canCollect = DLWMissingChildQuest.AsyaRangeStage is not (1 or 2) &&
                inventory.MetalScrapCapacity > 0 && capsule != null && capsule.gameObject.activeInHierarchy &&
                (capsuleController == null || !capsuleController.IsInSafeZone);
            bool collector = canCollect &&
                DLWPlayerShipHangarService.ActiveShipDefinition?.Id == DLWPlayerShipCatalog.HiveScrapCollectorId;
            if (!collector || (tractorTarget != null && !IsWithinTractorRange(tractorTarget)))
            {
                ReleaseVisualCapture(tractorTarget, true);
                tractorTarget = null;
            }
            DLWAsyaCollectorV10Visual collectorVisual = capsuleController?.AsyaCollectorVisual;
            bool canOfferPickup = collector && tractorTarget == null && !onlineScrapPending &&
                (collectorVisual == null || !collectorVisual.IsCollectionBusy) &&
                now >= fullNoticeCooldown && !DLWGameplayModalGuard.HasVisibleModal;
            if (!canOfferPickup) nearbyScrap = null;
            if (canOfferPickup && now >= nextTractorScan)
            {
                nextTractorScan = now + .15f;
                nearbyScrap = null;
                float nearest = TractorRadius * TractorRadius;
                foreach (FlyingDebris candidate in activeDebris)
                {
                    if (candidate.Root == null || !candidate.EnteredWorld) continue;
                    float distanceSquared = (candidate.Root.anchoredPosition - capsule.anchoredPosition).sqrMagnitude;
                    if (distanceSquared > nearest) continue;
                    nearest = distanceSquared;
                    nearbyScrap = candidate;
                }
            }
            for (int i = activeDebris.Count - 1; i >= 0; i--)
            {
                FlyingDebris debris = activeDebris[i];
                if (debris.Root == null)
                {
                    activeDebris.RemoveAt(i);
                    continue;
                }

                if (!debris.VisualCapture)
                {
                    debris.Root.anchoredPosition += debris.Velocity * deltaTime;
                    debris.Root.localRotation *= Quaternion.Euler(0f, 0f, debris.RotationSpeed * deltaTime);
                }
                Vector2 position = debris.Root.anchoredPosition;
                if (Mathf.Abs(position.x) <= DLWOrbitalSceneLayout.WorldHalfSize.x && Mathf.Abs(position.y) <= DLWOrbitalSceneLayout.WorldHalfSize.y)
                    debris.EnteredWorld = true;

                float pickupRadius = 82f + debris.Root.sizeDelta.x * 0.12f;
                bool pulling = collector && debris == tractorTarget && now >= fullNoticeCooldown;
                if (pulling)
                {
                    Vector2 tractorDestination = capsule.anchoredPosition;
                    if (collectorVisual != null &&
                        collectorVisual.TryGetCollectionApproachWorldPosition(out Vector3 approachWorld))
                        tractorDestination = worldRoot.InverseTransformPoint(approachWorld);
                    if (!debris.VisualCapture && tractorBeam == null)
                    {
                        var light = new GameObject("TractorBeam", typeof(RectTransform), typeof(CanvasRenderer),
                            typeof(DLWScarabTractorBeamGraphic)).GetComponent<DLWScarabTractorBeamGraphic>();
                        tractorBeam = light.rectTransform;
                        tractorBeam.SetParent(worldRoot, false);
                        tractorBeam.SetSiblingIndex(debris.Root.GetSiblingIndex());
                        light.color = Color.white;
                        light.raycastTarget = false;
                        tractorBeam.pivot = new Vector2(.5f, 0f);
                    }
                    if (!debris.VisualCapture)
                    {
                        capsuleController?.AimTractorAt(position);
                        if (!tractorBeam.gameObject.activeSelf) tractorBeam.gameObject.SetActive(true);
                        debris.Root.anchoredPosition = Vector2.MoveTowards(position, tractorDestination, 520f * deltaTime);
                        position = debris.Root.anchoredPosition;
                        Vector2 direction = tractorDestination - position;
                        collectorVisual?.PrepareForTractor(direction.magnitude);
                        Vector2 beamOrigin = capsule.anchoredPosition;
                        if (collectorVisual != null &&
                            collectorVisual.TryGetTractorEmitterWorldPosition(out Vector3 emitterWorld))
                            beamOrigin = worldRoot.InverseTransformPoint(emitterWorld);
                        Vector2 beamDirection = position - beamOrigin;
                        tractorBeam.anchoredPosition = beamOrigin;
                        tractorBeam.localRotation = Quaternion.Euler(0f, 0f,
                            Mathf.Atan2(-beamDirection.x, beamDirection.y) * Mathf.Rad2Deg);
                        tractorBeam.sizeDelta = new Vector2(9f, beamDirection.magnitude);
                        if (direction.sqrMagnitude <= 12f * 12f && collectorVisual != null &&
                            collectorVisual.TryBeginCollection(debris.Image.sprite, debris.Root.position, debris.Root.sizeDelta))
                        {
                            debris.SavedVelocity = debris.Velocity;
                            debris.SavedRotationSpeed = debris.RotationSpeed;
                            debris.VisualCapture = true;
                            debris.Velocity = Vector2.zero;
                            debris.RotationSpeed = 0f;
                            debris.Image.enabled = false;
                            tractorBeam.gameObject.SetActive(false);
                        }
                    }
                    else
                    {
                        debris.Root.anchoredPosition = tractorDestination;
                        position = tractorDestination;
                        if (tractorBeam != null && tractorBeam.gameObject.activeSelf)
                            tractorBeam.gameObject.SetActive(false);
                    }
                }
                float collectionRadius = collector ? 12f : pickupRadius;
                bool visualCollectionReady = debris.VisualCapture && collectorVisual != null &&
                    collectorVisual.IsReadyForServerRequest;
                if (canCollect && (!collector || pulling) &&
                    (debris.VisualCapture ? visualCollectionReady :
                        (position - capsule.anchoredPosition).sqrMagnitude <= collectionRadius * collectionRadius) &&
                    (!pulling || now >= fullNoticeCooldown))
                {
                    if (collector && DLWOnlineWorldRuntime.CanUseServerWorld)
                    {
                        if (!onlineScrapPending && now >= fullNoticeCooldown)
                        {
                            onlineScrapPending = DLWOnlineWorldRuntime.TryCollectAsyaScrap((success, amount, bonusAmount, error) =>
                            {
                                onlineScrapPending = false;
                                if (this == null) return;
                                fullNoticeCooldown = Time.unscaledTime + 1f;
                                if (tractorTarget == debris) tractorTarget = null;
                                if (!success)
                                {
                                    collectorVisual?.ResolveCollection(false);
                                    ReleaseVisualCapture(debris, false);
                                    if (error == "cargo-full" || error == "cargo-full-or-unavailable")
                                        DLWScrapPickupFeed.ReportFull();
                                    return;
                                }
                                collectorVisual?.ResolveCollection(true);
                                int index = activeDebris.IndexOf(debris);
                                if (index >= 0) RemoveDebris(index);
                                DLWScrapPickupFeed.Report(amount, bonusAmount);
                            });
                        }
                        continue;
                    }
                    int accepted = inventory.AddMetalScrap(debris.MetalAmount);
                    if (accepted > 0)
                    {
                        collectorVisual?.ResolveCollection(true);
                        DLWScrapPickupFeed.Report(accepted);
                        RemoveDebris(i);
                        if (pulling) tractorTarget = null;
                        continue;
                    }

                    if (now >= fullNoticeCooldown)
                    {
                        collectorVisual?.ResolveCollection(false);
                        ReleaseVisualCapture(debris, false);
                        if (tractorTarget == debris) tractorTarget = null;
                        fullNoticeCooldown = now + 1.8f;
                        DLWScrapPickupFeed.ReportFull();
                    }
                }

                if (debris.EnteredWorld && (Mathf.Abs(position.x) > DLWOrbitalSceneLayout.WorldHalfSize.x + 520f || Mathf.Abs(position.y) > DLWOrbitalSceneLayout.WorldHalfSize.y + 520f))
                    RemoveDebris(i);
            }
            if (tractorBeam != null && tractorBeam.gameObject.activeSelf &&
                (tractorTarget == null || tractorTarget.Root == null || now < fullNoticeCooldown))
                tractorBeam.gameObject.SetActive(false);
            UpdateTractorAudio();
            UpdateCollectScrapButton();
        }

        private void UpdateTractorAudio()
        {
            bool soundEnabled = AppSettings.I == null || AppSettings.I.SoundEnabled;
            bool pulling = soundEnabled && tractorBeam != null && tractorBeam.gameObject.activeInHierarchy;
            if (pulling && tractorAudio == null)
            {
                tractorAudio = gameObject.AddComponent<AudioSource>();
                tractorAudio.clip = global::DownloadedResources.Load<AudioClip>("DynastyLegacy/Audio/slums-tractor-suction-loop");
                tractorAudio.playOnAwake = false;
                tractorAudio.spatialBlend = 0f;
                tractorAudio.loop = true;
                tractorAudio.volume = 0f;
            }
            if (tractorAudio == null) return;
            if (pulling && !tractorAudio.isPlaying && tractorAudio.clip != null) tractorAudio.Play();
            tractorAudio.volume = soundEnabled
                ? Mathf.MoveTowards(tractorAudio.volume, pulling ? .32f : 0f, Time.unscaledDeltaTime * 2.8f)
                : 0f;
            if (!pulling && tractorAudio.volume == 0f && tractorAudio.isPlaying) tractorAudio.Stop();
        }

        private bool IsWithinTractorRange(FlyingDebris debris) =>
            debris?.Root != null && capsule != null &&
            (debris.Root.anchoredPosition - capsule.anchoredPosition).sqrMagnitude <= TractorRadius * TractorRadius;

        private void StartTractor()
        {
            if (!IsWithinTractorRange(nearbyScrap) || tractorTarget != null || onlineScrapPending ||
                (capsuleController?.AsyaCollectorVisual != null && capsuleController.AsyaCollectorVisual.IsCollectionBusy) ||
                DLWGameplayModalGuard.HasVisibleModal || DLWMissingChildQuest.AsyaRangeStage is 1 or 2 ||
                DLWPlayerShipHangarService.ActiveShipDefinition?.Id != DLWPlayerShipCatalog.HiveScrapCollectorId ||
                (capsuleController != null && capsuleController.IsInSafeZone)) return;
            if (inventory.GetAcceptableAmount(DLWSalvageInventoryState.MetalScrapResourceId, 1) == 0)
            {
                fullNoticeCooldown = Time.unscaledTime + 1.8f;
                DLWScrapPickupFeed.ReportFull();
                return;
            }
            tractorTarget = nearbyScrap;
            nearbyScrap = null;
            collectScrap.gameObject.SetActive(false);
        }

        private void UpdateCollectScrapButton()
        {
            if (collectScrap == null) return;
            bool visible = IsWithinTractorRange(nearbyScrap);
            if (visible)
            {
                var rect = collectScrap.image.rectTransform;
                var uiRoot = (RectTransform)rect.parent;
                Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, nearbyScrap.Root.position);
                visible = RectTransformUtility.ScreenPointToLocalPointInRectangle(uiRoot, screen, null, out Vector2 point)
                    && uiRoot.rect.Contains(point);
                if (visible) rect.anchoredPosition = point + new Vector2(0f, 64f);
            }
            if (collectScrap.gameObject.activeSelf != visible) collectScrap.gameObject.SetActive(visible);
        }

        private void OnDisable()
        {
            ReleaseVisualCapture(tractorTarget, true);
            nearbyScrap = tractorTarget = null;
            if (tractorAudio != null)
            {
                tractorAudio.Stop();
                tractorAudio.volume = 0f;
            }
            if (collectScrap != null) collectScrap.gameObject.SetActive(false);
            if (tractorBeam != null) tractorBeam.gameObject.SetActive(false);
        }

        private void ReleaseVisualCapture(FlyingDebris debris, bool cancelVisual)
        {
            if (debris != null && debris.VisualCapture)
            {
                debris.VisualCapture = false;
                debris.Velocity = debris.SavedVelocity;
                debris.RotationSpeed = debris.SavedRotationSpeed;
                if (debris.Image != null) debris.Image.enabled = true;
            }
            if (cancelVisual) capsuleController?.AsyaCollectorVisual?.CancelCollection();
        }

        private void OnDestroy()
        {
            if (collectScrap != null) Destroy(collectScrap.gameObject);
            if (selectionPlate != null) Destroy(selectionPlate.gameObject);
            if (infoWindow != null) Destroy(infoWindow.gameObject);
        }

        private void SpawnDebris()
        {
            int variant = UnityEngine.Random.Range(0, sprites.Length);
            Sprite sprite = sprites[variant];
            if (sprite == null)
                return;

            int edge = UnityEngine.Random.Range(0, 4);
            Vector2 start = CreateOutsidePoint(edge);
            bool canTargetCapsule = capsule != null && (capsuleController == null || !capsuleController.IsInSafeZone);
            Vector2 target = canTargetCapsule && UnityEngine.Random.value < 0.55f
                ? capsule.anchoredPosition + new Vector2(UnityEngine.Random.Range(-850f, 850f), UnityEngine.Random.Range(-650f, 650f))
                : new Vector2(UnityEngine.Random.Range(-3600f, 3600f), UnityEngine.Random.Range(-2200f, 2200f));
            Vector2 direction = (target - start).normalized;
            float speed = UnityEngine.Random.Range(90f, 150f);
            float size = UnityEngine.Random.Range(48f, 78f);

            GameObject debrisObject = new GameObject("FlyingMetalScrap_" + variant, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform rect = debrisObject.GetComponent<RectTransform>();
            rect.SetParent(worldRoot, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = start;
            rect.sizeDelta = new Vector2(size, size);
            rect.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));

            Image image = debrisObject.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = true;
            var select = debrisObject.AddComponent<Button>();
            select.targetGraphic = image;
            select.transition = Selectable.Transition.None;
            select.onClick.AddListener(() =>
            {
                selectionTarget = selectionTarget == rect ? null : rect;
                selectionPlate.gameObject.SetActive(selectionTarget != null);
            });
            image.color = Color.white;
            if (capsule != null && (capsuleController == null || !capsuleController.IsInSafeZone))
                capsule.SetAsLastSibling();

            activeDebris.Add(new FlyingDebris
            {
                Root = rect,
                Image = image,
                Velocity = direction * speed,
                RotationSpeed = UnityEngine.Random.Range(-24f, 24f),
                MetalAmount = UnityEngine.Random.Range(1, 4),
                EnteredWorld = false
            });
        }

        private static Vector2 CreateOutsidePoint(int edge)
        {
            Vector2 half = DLWOrbitalSceneLayout.WorldHalfSize;
            switch (edge)
            {
                case 0: return new Vector2(-half.x - 260f, UnityEngine.Random.Range(-half.y, half.y));
                case 1: return new Vector2(half.x + 260f, UnityEngine.Random.Range(-half.y, half.y));
                case 2: return new Vector2(UnityEngine.Random.Range(-half.x, half.x), half.y + 260f);
                default: return new Vector2(UnityEngine.Random.Range(-half.x, half.x), -half.y - 260f);
            }
        }

        private void RemoveDebris(int index)
        {
            FlyingDebris debris = activeDebris[index];
            if (selectionTarget == debris.Root)
            {
                selectionTarget = null;
                selectionPlate.gameObject.SetActive(false);
            }
            activeDebris.RemoveAt(index);
            if (debris.Root != null)
                Destroy(debris.Root.gameObject);
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWHiveShelterSystem : MonoBehaviour
    {
        private static readonly Color Cyan = new Color(0.2f, 0.88f, 1f, 1f);
        private static readonly Color Amber = new Color(1f, 0.63f, 0.18f, 1f);
        private const float InteractionDistance = 760f;

        private readonly List<RectTransform> hives = new List<RectTransform>(3);
        private RectTransform worldRoot;
        private RectTransform capsule;
        private DLWPlayerCapsuleController capsuleController;
        private DLWSalvageInventoryState inventory;
        private DLWSalvageInventoryHud hud;
        private GameObject promptRoot;
        private TMP_Text promptTitle;
        private TMP_Text promptProgress;
        private Button buildButton;
        private TMP_Text actionButtonText;
        private GameObject shelterInteriorRoot;
        private GameObject managementPanel;
        private GameObject storagePanel;
        private TMP_Text interiorTitle;
        private TMP_Text managementLifetimeText;
        private TMP_Text managementResourceText;
        private TMP_Text storageSummaryText;
        private TMP_Text capsuleStorageText;
        private TMP_Text[] shelterStorageSlots;
        private Button repairButton;
        private Button destroyButton;
        private TMP_Text destroyButtonText;
        private Button managementTabButton;
        private Button storageTabButton;
        private int activeInteriorTab;
        private int activeHiveIndex = -1;
        private bool isInsideHive;

        internal static DLWHiveShelterSystem Create(RectTransform parent, RectTransform uiRoot, DLWPlayerCapsuleController playerController,
            IReadOnlyList<RectTransform> hiveRoots, DLWSalvageInventoryState state, DLWSalvageInventoryHud inventoryHud)
        {
            DLWHiveShelterSystem system = parent.gameObject.AddComponent<DLWHiveShelterSystem>();
            system.worldRoot = parent;
            system.capsuleController = playerController;
            system.capsule = playerController != null ? playerController.transform as RectTransform : null;
            system.inventory = state;
            system.hud = inventoryHud;
            for (int i = 0; i < hiveRoots.Count; i++)
                system.hives.Add(hiveRoots[i]);
            system.BuildPrompt(uiRoot);
            system.BuildShelterInterior(uiRoot);
            state.Changed += system.HandleInventoryChanged;
            return system;
        }

        private void Update()
        {
            if (capsule == null || hives.Count == 0)
            {
                if (promptRoot != null)
                    promptRoot.SetActive(false);
                return;
            }

            if (DLWOnlineWorldRuntime.IsObservingContract)
            {
                activeHiveIndex = -1;
                if (promptRoot != null)
                    promptRoot.SetActive(false);
                if (shelterInteriorRoot != null && !isInsideHive)
                    shelterInteriorRoot.SetActive(false);
                return;
            }

            if (inventory.TryCompleteShelterConstruction())
                hud?.ShowNotice("УБЕЖИЩЕ ГОТОВО · ВХОД ОТКРЫТ", Amber);

            if (inventory.TryExpireShelter())
            {
                if (isInsideHive)
                    ExitHive();
                hud?.ShowNotice("СРОК УБЕЖИЩА ИСТЁК · ОНО РАЗРУШЕНО", new Color(1f, 0.32f, 0.24f, 1f));
            }

            if (isInsideHive)
            {
                activeHiveIndex = inventory.ShelterHiveIndex;
                if (activeHiveIndex >= 0 && activeHiveIndex < hives.Count && hives[activeHiveIndex] != null)
                    capsule.anchoredPosition = hives[activeHiveIndex].anchoredPosition;
                promptRoot.SetActive(false);
                shelterInteriorRoot.SetActive(true);
                RefreshShelterInterior();
                return;
            }

            if (shelterInteriorRoot != null)
                shelterInteriorRoot.SetActive(false);

            int nearestIndex = -1;
            float nearestDistance = float.MaxValue;
            for (int i = 0; i < hives.Count; i++)
            {
                if (hives[i] == null)
                    continue;
                float distance = Vector2.Distance(capsule.anchoredPosition, hives[i].anchoredPosition);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestIndex = i;
                }
            }

            activeHiveIndex = nearestDistance <= InteractionDistance ? nearestIndex : -1;
            if ((inventory.IsShelterBuilt || inventory.IsShelterUnderConstruction) && activeHiveIndex != inventory.ShelterHiveIndex)
                activeHiveIndex = -1;
            promptRoot.SetActive(activeHiveIndex >= 0 && gameObject.scene.name != "DLW_ShadowsQuarter");
            if (activeHiveIndex >= 0)
                RefreshPrompt();
        }

        private void BuildPrompt(RectTransform uiRoot)
        {
            Image panel = CreateImage(uiRoot, "TemporaryShelterPrompt", new Color(0.01f, 0.026f, 0.035f, 0.97f));
            panel.raycastTarget = true;
            Button promptInputBlocker = panel.gameObject.AddComponent<Button>();
            promptInputBlocker.targetGraphic = panel;
            promptInputBlocker.transition = Selectable.Transition.None;
            SetAnchors(panel.rectTransform, new Vector2(0.325f, 0.19f), new Vector2(0.675f, 0.35f));
            Outline outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(Amber.r, Amber.g, Amber.b, 0.8f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            promptRoot = panel.gameObject;

            promptTitle = CreateText(panel.rectTransform, "Title", "ПРИСТРОИТЬСЯ К УЛЬЮ", 18f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(promptTitle.rectTransform, new Vector2(0.05f, 0.69f), new Vector2(0.95f, 0.94f));
            promptTitle.color = Amber;

            promptProgress = CreateText(panel.rectTransform, "Progress", string.Empty, 13f, FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchors(promptProgress.rectTransform, new Vector2(0.05f, 0.43f), new Vector2(0.95f, 0.69f));
            promptProgress.color = new Color(0.75f, 0.84f, 0.88f, 1f);

            Image buttonImage = CreateImage(panel.rectTransform, "BuildShelter", new Color(0.12f, 0.08f, 0.025f, 1f));
            buttonImage.raycastTarget = true;
            SetAnchors(buttonImage.rectTransform, new Vector2(0.25f, 0.08f), new Vector2(0.75f, 0.4f));
            Outline buttonOutline = buttonImage.gameObject.AddComponent<Outline>();
            buttonOutline.effectColor = Amber;
            buttonOutline.effectDistance = new Vector2(1f, -1f);
            buildButton = buttonImage.gameObject.AddComponent<Button>();
            buildButton.targetGraphic = buttonImage;
            buildButton.transition = Selectable.Transition.None;
            buildButton.onClick.AddListener(HandlePrimaryAction);
            actionButtonText = CreateText(buttonImage.rectTransform, "Label", "СОЗДАТЬ УБЕЖИЩЕ", 14f, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(actionButtonText.rectTransform);
            actionButtonText.color = Amber;
            DLWObjectActionRuntime.Bind(promptRoot, buildButton, uiRoot,
                () => activeHiveIndex >= 0 && activeHiveIndex < hives.Count ? hives[activeHiveIndex] : null,
                "ВРЕМЕННОЕ УБЕЖИЩЕ");
            promptRoot.SetActive(false);
        }

        private void BuildShelterInterior(RectTransform uiRoot)
        {
            Image backdrop = CreateImage(uiRoot, "ShelterInteriorWindow", new Color(0.004f, 0.012f, 0.018f, 0.985f));
            backdrop.raycastTarget = true;
            SetAnchors(backdrop.rectTransform, Vector2.zero, Vector2.one);
            Button inputBlocker = backdrop.gameObject.AddComponent<Button>();
            inputBlocker.targetGraphic = backdrop;
            inputBlocker.transition = Selectable.Transition.None;
            shelterInteriorRoot = backdrop.gameObject;

            Image header = CreateImage(backdrop.rectTransform, "Header", new Color(0.025f, 0.09f, 0.115f, 1f));
            SetAnchors(header.rectTransform, new Vector2(0.025f, 0.885f), new Vector2(0.975f, 0.975f));
            Outline headerOutline = header.gameObject.AddComponent<Outline>();
            headerOutline.effectColor = Cyan;
            headerOutline.effectDistance = new Vector2(1f, -1f);

            interiorTitle = CreateText(header.rectTransform, "Title", "ВРЕМЕННОЕ УБЕЖИЩЕ", 22f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            SetAnchors(interiorTitle.rectTransform, new Vector2(0.025f, 0.08f), new Vector2(0.7f, 0.92f));
            interiorTitle.color = new Color(0.86f, 0.94f, 0.98f, 1f);

            Button exitButton = CreateButton(header.rectTransform, "ExitHive", "ПОКИНУТЬ УЛЕЙ", new Color(0.11f, 0.035f, 0.035f, 1f),
                new Color(1f, 0.35f, 0.27f, 1f), new Vector2(0.76f, 0.17f), new Vector2(0.975f, 0.83f), out _);
            exitButton.onClick.AddListener(ExitHive);

            managementTabButton = CreateButton(backdrop.rectTransform, "ManagementTab", "УПРАВЛЕНИЕ", new Color(0.16f, 0.105f, 0.025f, 1f),
                Amber, new Vector2(0.04f, 0.79f), new Vector2(0.225f, 0.86f), out _);
            managementTabButton.onClick.AddListener(ShowManagementTab);
            storageTabButton = CreateButton(backdrop.rectTransform, "StorageTab", "ХРАНИЛИЩЕ", new Color(0.025f, 0.095f, 0.12f, 1f),
                Cyan, new Vector2(0.235f, 0.79f), new Vector2(0.42f, 0.86f), out _);
            storageTabButton.onClick.AddListener(ShowStorageTab);

            Image management = CreateImage(backdrop.rectTransform, "ManagementContent", new Color(0.015f, 0.035f, 0.045f, 0.98f));
            SetAnchors(management.rectTransform, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.77f));
            Outline managementOutline = management.gameObject.AddComponent<Outline>();
            managementOutline.effectColor = new Color(Amber.r, Amber.g, Amber.b, 0.72f);
            managementOutline.effectDistance = new Vector2(1f, -1f);
            managementPanel = management.gameObject;

            TMP_Text managementTitle = CreateText(management.rectTransform, "ManagementTitle", "УПРАВЛЕНИЕ УБЕЖИЩЕМ", 27f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(managementTitle.rectTransform, new Vector2(0.08f, 0.77f), new Vector2(0.92f, 0.94f));
            managementTitle.color = Amber;
            managementLifetimeText = CreateText(management.rectTransform, "Lifetime", string.Empty, 22f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(managementLifetimeText.rectTransform, new Vector2(0.12f, 0.57f), new Vector2(0.88f, 0.75f));
            managementLifetimeText.color = new Color(0.84f, 0.94f, 0.98f, 1f);
            managementResourceText = CreateText(management.rectTransform, "Resources", string.Empty, 16f, FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchors(managementResourceText.rectTransform, new Vector2(0.12f, 0.43f), new Vector2(0.88f, 0.57f));
            managementResourceText.color = new Color(0.65f, 0.8f, 0.86f, 1f);

            repairButton = CreateButton(management.rectTransform, "Repair", "ПОЧИНИТЬ · 25 МЕТАЛЛОЛОМА · ВОССТАНОВИТЬ 24 ЧАСА",
                new Color(0.12f, 0.085f, 0.02f, 1f), Amber, new Vector2(0.17f, 0.25f), new Vector2(0.83f, 0.39f), out _);
            repairButton.onClick.AddListener(RepairShelter);
            destroyButton = CreateButton(management.rectTransform, "Destroy", "РАЗРУШИТЬ УБЕЖИЩЕ",
                new Color(0.13f, 0.025f, 0.025f, 1f), new Color(1f, 0.3f, 0.22f, 1f), new Vector2(0.3f, 0.07f), new Vector2(0.7f, 0.2f), out destroyButtonText);
            destroyButton.onClick.AddListener(DestroyShelter);

            Image storage = CreateImage(backdrop.rectTransform, "StorageContent", new Color(0.012f, 0.035f, 0.045f, 0.98f));
            SetAnchors(storage.rectTransform, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.77f));
            Outline storageOutline = storage.gameObject.AddComponent<Outline>();
            storageOutline.effectColor = new Color(Cyan.r, Cyan.g, Cyan.b, 0.72f);
            storageOutline.effectDistance = new Vector2(1f, -1f);
            storagePanel = storage.gameObject;

            storageSummaryText = CreateText(storage.rectTransform, "StorageSummary", string.Empty, 22f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(storageSummaryText.rectTransform, new Vector2(0.05f, 0.86f), new Vector2(0.95f, 0.97f));
            storageSummaryText.color = Cyan;
            shelterStorageSlots = new TMP_Text[DLWSalvageInventoryState.ShelterStorageSlotCount];
            for (int i = 0; i < shelterStorageSlots.Length; i++)
            {
                int column = i % 4;
                int row = i / 4;
                float xMin = 0.055f + column * 0.225f;
                float yMin = row == 0 ? 0.65f : 0.47f;
                Image slot = CreateImage(storage.rectTransform, "ShelterSlot" + (i + 1), new Color(0.02f, 0.075f, 0.09f, 1f));
                SetAnchors(slot.rectTransform, new Vector2(xMin, yMin), new Vector2(xMin + 0.2f, yMin + 0.14f));
                Outline slotOutline = slot.gameObject.AddComponent<Outline>();
                slotOutline.effectColor = new Color(Cyan.r, Cyan.g, Cyan.b, 0.55f);
                slotOutline.effectDistance = new Vector2(1f, -1f);
                shelterStorageSlots[i] = CreateText(slot.rectTransform, "Label", string.Empty, 13f, FontStyles.Bold, TextAlignmentOptions.Center);
                Stretch(shelterStorageSlots[i].rectTransform);
            }

            capsuleStorageText = CreateText(storage.rectTransform, "CapsuleStorage", string.Empty, 16f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(capsuleStorageText.rectTransform, new Vector2(0.05f, 0.34f), new Vector2(0.95f, 0.44f));
            capsuleStorageText.color = new Color(0.8f, 0.9f, 0.94f, 1f);

            CreateTransferButtons(storage.rectTransform);
            activeInteriorTab = 0;
            storagePanel.SetActive(false);
            shelterInteriorRoot.SetActive(false);
        }

        private void CreateTransferButtons(RectTransform parent)
        {
            string[] toShelterLabels = { "В УБЕЖИЩЕ  +1", "В УБЕЖИЩЕ  +10", "В УБЕЖИЩЕ  ВСЁ" };
            int[] amounts = { 1, 10, int.MaxValue };
            for (int i = 0; i < amounts.Length; i++)
            {
                int amount = amounts[i];
                float xMin = 0.055f + i * 0.3f;
                Button button = CreateButton(parent, "Store" + i, toShelterLabels[i], new Color(0.04f, 0.12f, 0.075f, 1f),
                    new Color(0.25f, 0.9f, 0.58f, 1f), new Vector2(xMin, 0.2f), new Vector2(xMin + 0.27f, 0.3f), out _);
                button.onClick.AddListener(() => TransferToShelter(amount));
            }

            string[] toCapsuleLabels = { "В КАПСУЛУ  +1", "В КАПСУЛУ  +10", "В КАПСУЛУ  ВСЁ" };
            for (int i = 0; i < amounts.Length; i++)
            {
                int amount = amounts[i];
                float xMin = 0.055f + i * 0.3f;
                Button button = CreateButton(parent, "Withdraw" + i, toCapsuleLabels[i], new Color(0.035f, 0.075f, 0.12f, 1f),
                    Cyan, new Vector2(xMin, 0.075f), new Vector2(xMin + 0.27f, 0.175f), out _);
                button.onClick.AddListener(() => TransferToCapsule(amount));
            }
        }

        private void RefreshPrompt()
        {
            if (promptRoot == null || activeHiveIndex < 0)
                return;

            if (isInsideHive)
                return;

            if (inventory.IsShelterBuilt)
            {
                promptTitle.text = "УЛЕЙ " + (activeHiveIndex + 1) + "  ·  ДОСТУП ОТКРЫТ";
                promptProgress.text = "Срок убежища: " + FormatLifetime(inventory.ShelterLifetimeSecondsRemaining);
                actionButtonText.text = "ВОЙТИ В УЛЕЙ";
                buildButton.interactable = true;
                return;
            }


            if (inventory.IsShelterUnderConstruction)
            {
                int remaining = inventory.ShelterConstructionSecondsRemaining;
                promptTitle.text = "УЛЕЙ " + (activeHiveIndex + 1) + "  ·  СОЗДАНИЕ УБЕЖИЩА";
                promptProgress.text = "Монтаж внутри корпуса  ·  осталось " + remaining + " сек.";
                actionButtonText.text = "СТРОИТЕЛЬСТВО...";
                buildButton.interactable = false;
                return;
            }

            int available = inventory.TotalMetalScrap;
            promptTitle.text = "УЛЕЙ " + (activeHiveIndex + 1) + "  ·  ВРЕМЕННОЕ УБЕЖИЩЕ";
            promptProgress.text = "Нужно 100 единиц металлолома  ·  собрано " + available + "/100";
            actionButtonText.text = "СОЗДАТЬ УБЕЖИЩЕ";
            buildButton.interactable = available >= DLWSalvageInventoryState.ShelterMetalCost;
        }

        private static string FormatLifetime(int totalSeconds)
        {
            int hours = totalSeconds / 3600;
            int minutes = totalSeconds % 3600 / 60;
            int seconds = totalSeconds % 60;
            return hours.ToString("00") + ":" + minutes.ToString("00") + ":" + seconds.ToString("00");
        }

        private void HandleInventoryChanged()
        {
            RefreshPrompt();
            if (isInsideHive)
                RefreshShelterInterior();
        }

        private void ShowManagementTab()
        {
            activeInteriorTab = 0;
            RefreshShelterInterior();
        }

        private void ShowStorageTab()
        {
            activeInteriorTab = 1;
            RefreshShelterInterior();
        }

        private void RefreshShelterInterior()
        {
            if (shelterInteriorRoot == null)
                return;

            if (interiorTitle != null)
                interiorTitle.text = "ВРЕМЕННОЕ УБЕЖИЩЕ  ·  УЛЕЙ " + (inventory.ShelterHiveIndex + 1) + "  ·  БЕЗОПАСНАЯ ЗОНА";
            if (managementLifetimeText != null)
                managementLifetimeText.text = "СРОК ДО РАЗРУШЕНИЯ  ·  " + FormatLifetime(inventory.ShelterLifetimeSecondsRemaining);
            if (managementResourceText != null)
                managementResourceText.text = "В капсуле: " + inventory.TotalMetalScrap + " металлолома  ·  ремонт полностью восстанавливает срок убежища";
            if (repairButton != null)
                repairButton.interactable = inventory.IsShelterBuilt && inventory.TotalMetalScrap >= DLWSalvageInventoryState.ShelterRepairMetalCost;
            if (destroyButton != null)
                destroyButton.interactable = inventory.IsShelterBuilt;
            if (destroyButtonText != null)
                destroyButtonText.text = inventory.ShelterStoredMetal > 0
                    ? "РАЗРУШИТЬ · БУДЕТ ПОТЕРЯНО: " + inventory.ShelterStoredMetal
                    : "РАЗРУШИТЬ УБЕЖИЩЕ";

            if (storageSummaryText != null)
                storageSummaryText.text = "ХРАНИЛИЩЕ УБЕЖИЩА  ·  " + inventory.ShelterStoredMetal + "/" + DLWSalvageInventoryState.ShelterStorageCapacity;
            if (capsuleStorageText != null)
                capsuleStorageText.text = "КАПСУЛА  ·  " + inventory.TotalMetalScrap + "/100  ·  ВЕС " + inventory.CurrentWeight + "/" + DLWSalvageInventoryState.MaximumWeight;
            if (shelterStorageSlots != null)
            {
                for (int i = 0; i < shelterStorageSlots.Length; i++)
                {
                    int amount = Mathf.Clamp(inventory.ShelterStoredMetal - i * DLWSalvageInventoryState.StackCapacity, 0, DLWSalvageInventoryState.StackCapacity);
                    shelterStorageSlots[i].text = "ЯЧЕЙКА " + (i + 1) + "\nМЕТАЛЛОЛОМ  " + amount + "/" + DLWSalvageInventoryState.StackCapacity;
                    shelterStorageSlots[i].color = amount > 0 ? new Color(0.46f, 0.96f, 0.74f, 1f) : new Color(0.48f, 0.62f, 0.68f, 1f);
                }
            }

            if (managementPanel != null)
                managementPanel.SetActive(activeInteriorTab == 0);
            if (storagePanel != null)
                storagePanel.SetActive(activeInteriorTab == 1);
            if (managementTabButton != null)
                managementTabButton.interactable = activeInteriorTab != 0;
            if (storageTabButton != null)
                storageTabButton.interactable = activeInteriorTab != 1;
        }

        private void RepairShelter()
        {
            if (inventory.TryRepairShelter())
                hud?.ShowNotice("УБЕЖИЩЕ ОТРЕМОНТИРОВАНО · СРОК 24 ЧАСА", Amber);
            else
                hud?.ShowNotice("НУЖНО 25 ЕДИНИЦ МЕТАЛЛОЛОМА", new Color(1f, 0.35f, 0.25f, 1f));
            RefreshShelterInterior();
        }

        private void DestroyShelter()
        {
            int lostMetal = inventory.ShelterStoredMetal;
            if (!inventory.TryDestroyShelter())
                return;

            ExitHive();
            hud?.ShowNotice(lostMetal > 0
                ? "УБЕЖИЩЕ РАЗРУШЕНО · ПОТЕРЯНО: " + lostMetal
                : "ВРЕМЕННОЕ УБЕЖИЩЕ РАЗРУШЕНО", new Color(1f, 0.35f, 0.25f, 1f));
        }

        private void TransferToShelter(int requestedAmount)
        {
            int amount = requestedAmount == int.MaxValue ? inventory.TotalMetalScrap : requestedAmount;
            int moved = inventory.TransferMetalToShelter(amount);
            hud?.ShowNotice(moved > 0 ? "В ХРАНИЛИЩЕ ПЕРЕМЕЩЕНО: " + moved : "НЕЧЕГО ПЕРЕМЕЩАТЬ",
                moved > 0 ? Cyan : new Color(1f, 0.35f, 0.25f, 1f));
            RefreshShelterInterior();
        }

        private void TransferToCapsule(int requestedAmount)
        {
            int amount = requestedAmount == int.MaxValue ? inventory.ShelterStoredMetal : requestedAmount;
            int moved = inventory.TransferMetalToCapsule(amount);
            hud?.ShowNotice(moved > 0 ? "В КАПСУЛУ ПЕРЕМЕЩЕНО: " + moved : "В КАПСУЛЕ НЕТ МЕСТА",
                moved > 0 ? Cyan : new Color(1f, 0.35f, 0.25f, 1f));
            RefreshShelterInterior();
        }

        internal bool CanUseShelterAt(RectTransform hive) =>
            !isInsideHive && activeHiveIndex >= 0 && activeHiveIndex < hives.Count &&
            hives[activeHiveIndex] == hive && !DLWOnlineWorldRuntime.IsObservingContract;

        internal void UseShelterAt(RectTransform hive)
        {
            if (CanUseShelterAt(hive)) HandlePrimaryAction();
        }

        private void HandlePrimaryAction()
        {
            if (isInsideHive || DLWOnlineWorldRuntime.IsObservingContract)
                return;

            if (inventory.IsShelterBuilt)
            {
                EnterHive();
                return;
            }

            BuildShelter();
        }

        private void BuildShelter()
        {
            if (activeHiveIndex < 0 || inventory.IsShelterBuilt || !inventory.TryConsumeMetalScrap(DLWSalvageInventoryState.ShelterMetalCost))
                return;
            inventory.BeginShelterConstruction(activeHiveIndex);
            RefreshPrompt();
            hud?.ShowNotice("СТРОИТЕЛЬСТВО НАЧАТО · 60 СЕКУНД", Amber);
        }

        private void EnterHive()
        {
            if (!inventory.IsShelterBuilt || activeHiveIndex != inventory.ShelterHiveIndex || activeHiveIndex < 0 || activeHiveIndex >= hives.Count)
                return;

            isInsideHive = true;
            capsuleController?.EnterHiveSafeZone(hives[activeHiveIndex]);
            activeInteriorTab = 0;
            promptRoot.SetActive(false);
            shelterInteriorRoot.SetActive(true);
            shelterInteriorRoot.transform.SetAsLastSibling();
            RefreshShelterInterior();
            hud?.ShowNotice("ВЫ В БЕЗОПАСНОСТИ", Cyan);
        }

        private void ExitHive()
        {
            if (!isInsideHive || activeHiveIndex < 0 || activeHiveIndex >= hives.Count)
                return;

            RectTransform hive = hives[activeHiveIndex];
            isInsideHive = false;
            capsuleController?.ExitHiveSafeZone(hive);
            promptRoot.SetActive(false);
            if (shelterInteriorRoot != null)
                shelterInteriorRoot.SetActive(false);
            activeHiveIndex = -1;
            hud?.ShowNotice("КАПСУЛА ПОКИНУЛА УЛЕЙ", Cyan);
        }

        private void OnDestroy()
        {
            if (inventory != null)
                inventory.Changed -= HandleInventoryChanged;
        }

        private static Button CreateButton(Transform parent, string name, string label, Color background, Color border,
            Vector2 anchorMin, Vector2 anchorMax, out TMP_Text labelText)
        {
            Image image = CreateImage(parent, name, background);
            image.raycastTarget = true;
            SetAnchors(image.rectTransform, anchorMin, anchorMax);
            Outline outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = border;
            outline.effectDistance = new Vector2(1f, -1f);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            labelText = CreateText(image.rectTransform, "Label", label, 14f, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(labelText.rectTransform);
            labelText.color = border;
            DLWPhoneHudStyle.LegacyButton(button); return button;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            gameObject.transform.SetParent(parent, false);
            Image image = gameObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            DLWPhoneHudStyle.LegacyImage(image); return image;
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
            text.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(text);
            DLWPhoneHudStyle.LegacyText(text); return text;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void SetCentered(RectTransform rect, Vector2 size, Vector2 position)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
