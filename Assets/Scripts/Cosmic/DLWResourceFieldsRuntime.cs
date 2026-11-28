using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal static class DLWResourceFieldsBootstrap
    {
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
            if (scene.name != DynastyDistrictCatalog.ResourceFieldsScene)
                return;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].GetComponentInChildren<DLWResourceFieldsController>(true) != null)
                    return;
            }

            GameObject runtime = new GameObject("DLW_ResourceFieldsRuntime");
            SceneManager.MoveGameObjectToScene(runtime, scene);
            SceneOrientationPolicy.ApplyLandscapeOnly();
            if (EventSystem.current == null && UnityEngine.Object.FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            runtime.AddComponent<DLWResourceFieldsController>();
        }
    }

    internal interface IDLWResourceNodePersistence
    {
        DLWResourceNodeState Load(string nodeId, string resourceId, int capacity);
        void Save(DLWResourceNodeState state);
    }

    internal static class DLWOnlineResourceNodeRegistry
    {
        private static readonly Dictionary<string, DLWResourceNodeService> Services =
            new Dictionary<string, DLWResourceNodeService>(StringComparer.Ordinal);

        internal static void Bind(DLWResourceNodeService service)
        {
            if (service?.State == null || string.IsNullOrWhiteSpace(service.State.NodeId)) return;
            Services[service.State.NodeId] = service;
        }

        internal static void Apply(string nodeId, int remainingAmount, long depletedUntilUnix, long revision)
        {
            if (string.IsNullOrWhiteSpace(nodeId) || !Services.TryGetValue(nodeId, out DLWResourceNodeService service))
                return;
            service.ApplyServerSnapshot(remainingAmount, depletedUntilUnix, revision);
        }
    }

    internal sealed class DLWResourceNodeState
    {
        internal event Action Changed;

        internal string NodeId { get; }
        internal string ResourceId { get; }
        internal int Capacity { get; }
        internal int RemainingAmount { get; private set; }
        internal long DepletedUntilUnix { get; private set; }
        internal long Revision { get; private set; }
        internal bool IsAvailable => RemainingAmount > 0;

        internal DLWResourceNodeState(string nodeId, string resourceId, int capacity, int remainingAmount, long depletedUntilUnix, long revision)
        {
            NodeId = nodeId;
            ResourceId = string.IsNullOrWhiteSpace(resourceId) ? DLWSalvageInventoryState.StoneResourceId : resourceId.Trim().ToLowerInvariant();
            Capacity = Mathf.Max(1, capacity);
            RemainingAmount = Mathf.Clamp(remainingAmount, 0, Capacity);
            DepletedUntilUnix = Math.Max(0L, depletedUntilUnix);
            Revision = Math.Max(0L, revision);
        }

        internal bool Refresh(long nowUnix)
        {
            if (RemainingAmount > 0 || DepletedUntilUnix <= 0L || nowUnix < DepletedUntilUnix)
                return false;
            RemainingAmount = Capacity;
            DepletedUntilUnix = 0L;
            Revision++;
            Changed?.Invoke();
            return true;
        }

        internal int CommitExtraction(int requestedAmount, long nowUnix, int recoverySeconds)
        {
            int extracted = Mathf.Clamp(requestedAmount, 0, RemainingAmount);
            if (extracted <= 0)
                return 0;
            RemainingAmount -= extracted;
            if (RemainingAmount <= 0)
                DepletedUntilUnix = nowUnix + Mathf.Max(1, recoverySeconds);
            Revision++;
            Changed?.Invoke();
            return extracted;
        }

        // Серверный transport сможет применять авторитетный snapshot без зависимости от визуального объекта.
        internal bool ApplyServerSnapshot(int remainingAmount, long depletedUntilUnix, long revision)
        {
            if (!DLWOnlineWorldRuntime.CanUseServerWorld && revision < Revision)
                return false;
            RemainingAmount = Mathf.Clamp(remainingAmount, 0, Capacity);
            DepletedUntilUnix = Math.Max(0L, depletedUntilUnix);
            Revision = Math.Max(0L, revision);
            Changed?.Invoke();
            return true;
        }
    }

    internal sealed class DLWLocalResourceNodePersistence : IDLWResourceNodePersistence
    {
        private const string KeyPrefix = "DynastyLegacy.ResourceBelt.Node.";

        public DLWResourceNodeState Load(string nodeId, string resourceId, int capacity)
        {
            string prefix = KeyPrefix + nodeId + ".";
            int remaining = Mathf.Clamp(PlayerPrefs.GetInt(prefix + "Remaining", capacity), 0, capacity);
            long.TryParse(PlayerPrefs.GetString(prefix + "DepletedUntil", "0"), out long depletedUntil);
            long.TryParse(PlayerPrefs.GetString(prefix + "Revision", "0"), out long revision);
            return new DLWResourceNodeState(nodeId, resourceId, capacity, remaining, depletedUntil, revision);
        }

        public void Save(DLWResourceNodeState state)
        {
            if (state == null)
                return;
            string prefix = KeyPrefix + state.NodeId + ".";
            PlayerPrefs.SetInt(prefix + "Remaining", state.RemainingAmount);
            PlayerPrefs.SetString(prefix + "DepletedUntil", state.DepletedUntilUnix.ToString());
            PlayerPrefs.SetString(prefix + "Revision", state.Revision.ToString());
            PlayerPrefs.Save();
        }
    }

    internal sealed class DLWResourceNodeService
    {
        private const int RecoverySeconds = 180;
        private readonly IDLWResourceNodePersistence persistence;
        private readonly bool allowLocalRecoveryWhileOnline;

        internal DLWResourceNodeState State { get; }

        internal DLWResourceNodeService(DLWResourceNodeState state, IDLWResourceNodePersistence storage,
            bool allowOnlineLocalRecovery = false)
        {
            State = state;
            persistence = storage;
            allowLocalRecoveryWhileOnline = allowOnlineLocalRecovery;
            DLWOnlineResourceNodeRegistry.Bind(this);
        }

        internal void Tick()
        {
            if (DLWOnlineWorldRuntime.CanUseServerWorld && !allowLocalRecoveryWhileOnline)
                return;
            if (State.Refresh(DateTimeOffset.UtcNow.ToUnixTimeSeconds()))
                persistence.Save(State);
        }

        internal int TryExtract(int requestedAmount, Func<int, int> cargoSink)
        {
            Tick();
            if (!State.IsAvailable || cargoSink == null)
                return 0;
            int offer = Mathf.Min(Mathf.Max(0, requestedAmount), State.RemainingAmount);
            int accepted = Mathf.Clamp(cargoSink(offer), 0, offer);
            int extracted = State.CommitExtraction(accepted, DateTimeOffset.UtcNow.ToUnixTimeSeconds(), RecoverySeconds);
            if (extracted > 0)
                persistence.Save(State);
            return extracted;
        }

        internal bool ApplyServerSnapshot(int remainingAmount, long depletedUntilUnix, long revision)
        {
            if (!State.ApplyServerSnapshot(remainingAmount, depletedUntilUnix, revision))
                return false;
            persistence.Save(State);
            return true;
        }
    }

    internal sealed class DLWResourceSpaceIndex
    {
        private sealed class OccupiedArea
        {
            internal RectTransform Root;
            internal Vector2 HalfSize;
        }

        private readonly List<OccupiedArea> occupiedAreas = new List<OccupiedArea>(24);

        internal void Register(RectTransform root, Vector2 halfSize)
        {
            if (root != null)
                occupiedAreas.Add(new OccupiedArea { Root = root, HalfSize = halfSize });
        }

        internal bool IsFree(Vector2 position, Vector2 clearance)
        {
            for (int i = 0; i < occupiedAreas.Count; i++)
            {
                OccupiedArea area = occupiedAreas[i];
                if (area.Root == null || !area.Root.gameObject.activeInHierarchy)
                    continue;
                Vector2 delta = position - area.Root.anchoredPosition;
                Vector3 local = Quaternion.Inverse(area.Root.localRotation) * new Vector3(delta.x, delta.y, 0f);
                Vector2 radii = area.HalfSize + clearance;
                float normalized = local.x * local.x / (radii.x * radii.x) + local.y * local.y / (radii.y * radii.y);
                if (normalized < 1f)
                    return false;
            }
            return true;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWResourceNodeView : MonoBehaviour
    {
        private DLWResourceNodeState state;
        private Image body;
        private TMP_Text status;
        private RectTransform sourceStation;

        internal RectTransform Root => sourceStation != null ? sourceStation : transform as RectTransform;
        internal DLWResourceNodeState State => state;

        internal void BindStation(RectTransform station) => sourceStation = station;

        internal void Configure(DLWResourceNodeState nodeState, Image asteroidBody, TMP_Text statusText)
        {
            state = nodeState;
            body = asteroidBody;
            status = statusText;
            state.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (state != null)
                state.Changed -= Refresh;
        }

        private void Refresh()
        {
            if (state == null)
                return;
            if (body != null)
                body.color = state.IsAvailable ? Color.white : new Color(0.3f, 0.34f, 0.38f, 1f);
            if (status != null)
            {
                status.text = state.IsAvailable
                    ? DLWSalvageInventoryState.GetResourceDisplayName(state.ResourceId) + "  ·  ЗАПАС " + state.RemainingAmount + "/" + state.Capacity
                    : "УЗЕЛ ИСТОЩЁН  ·  ОЖИДАЕТ ОБНОВЛЕНИЯ";
                status.color = state.IsAvailable
                    ? new Color(0.96f, 0.67f, 0.27f, 0.94f)
                    : new Color(0.58f, 0.68f, 0.74f, 0.94f);
            }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWResourceFieldsController : MonoBehaviour
    {
        private const string StoneAsteroidResourcePath = "DynastyLegacy/dlw_resource_stone_asteroid_v1";
        private const string MetalOreAsteroidResourcePath = "DynastyLegacy/dlw_resource_metal_ore_asteroid_v1";
        private const string MineralAsteroidResourcePath = "DynastyLegacy/dlw_resource_mineral_asteroid_v1";
        private const string ExtractorResourcePath = "DynastyLegacy/dlw_env_resource_extractor_v1";
        // Lithos owns the approved v15 raster; leave the generic extractor available to other stations.
        private const string LithosExtractorResourcePath = "DynastyLegacy/dlw_lithos_extractor_v15";
        private const string RefineryResourcePath = "DynastyLegacy/dlw_env_resource_refinery_v2";
        private const string ArkOfAlloyResourcePath = "DynastyLegacy/dlw_ark_of_alloy_v14";
        private const string RigResourcePath = "DynastyLegacy/dlw_env_resource_asteroid_rig_v3";
        private const string FerrumResourcePath = "DynastyLegacy/dlw_ferrum_v11";
        private const string StoneQuarryResourcePath = "DynastyLegacy/dlw_env_resource_stone_quarry_v1";
        private const string MonolithResourcePath = "DynastyLegacy/dlw_monolith_v07";
        private static readonly Color Amber = new Color(1f, 0.63f, 0.18f, 1f);
        private static readonly Color Cyan = new Color(0.2f, 0.88f, 1f, 1f);
        private const float StationMiningRadius = 950f;

        private readonly List<DLWResourceNodeView> nodeViews = new List<DLWResourceNodeView>(8);
        private readonly Dictionary<DLWResourceNodeState, DLWResourceNodeService> nodeServices = new Dictionary<DLWResourceNodeState, DLWResourceNodeService>();
        private readonly List<RectTransform> trafficStations = new List<RectTransform>(4);
        private readonly DLWResourceSpaceIndex spaceIndex = new DLWResourceSpaceIndex();
        private RectTransform safeAreaRoot;
        private RectTransform worldRoot;
        private DLWPlayerCapsuleController capsuleController;
        private RectTransform capsuleRoot;
        private DLWSalvageInventoryState inventory;
        private DLWSalvageInventoryHud inventoryHud;
        private GameObject miningPanel;
        private TMP_Text miningTitle;
        private TMP_Text miningStatus;
        private TMP_Text miningButtonLabel;
        private Image miningProgress;
        private Button miningButton;
        private DLWResourceNodeView activeNode;
        private Coroutine miningRoutine;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;

        private void Awake()
        {
            BuildLocation();
            ApplySafeArea(true);
        }

        private void Update()
        {
            if (lastSafeArea != Screen.safeArea || lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height)
                ApplySafeArea(false);
            for (int i = 0; i < nodeViews.Count; i++)
                nodeServices[nodeViews[i].State].Tick();
            if (DLWOnlineWorldRuntime.IsObservingContract)
            {
                return;
            }
            // Station runtime owns player mining; legacy nodes remain for the ecosystem.
        }

        private void BuildLocation()
        {
            GameObject canvasObject = new GameObject("DLWResourceFieldsCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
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

            safeAreaRoot = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            safeAreaRoot.SetParent(canvasRect, false);
            Stretch(safeAreaRoot);
            worldRoot = DLWOrbitalSceneLayout.CreateWorldObjectsRoot(canvasRect, safeAreaRoot);

            BuildHeader();
            BuildWorld();
            DLWCosmicResourceObjectsRuntime.Create(worldRoot, "16", .33f);
            capsuleController = DLWPlayerCapsuleController.Create(worldRoot);
            capsuleRoot = capsuleController != null ? capsuleController.transform as RectTransform : null;
            inventory = DLWSalvageInventoryState.Load();
            inventoryHud = DLWSalvageInventoryHud.Create(safeAreaRoot, inventory);
            DLWIceReservoirRuntime.CreateForOre(worldRoot, safeAreaRoot, trafficStations.ToArray(), inventory, inventoryHud);

            DLWOrbitalZoomController.Create(worldRoot, safeAreaRoot);
            AdjustRuntimeLayout();
            DLWResourceBeltEcosystemController ecosystem = gameObject.AddComponent<DLWResourceBeltEcosystemController>();
            ecosystem.Configure(worldRoot, safeAreaRoot, trafficStations.ToArray());
            if (capsuleController != null)
            {
                capsuleController.RefreshObstacles();
                capsuleController.transform.SetAsLastSibling();
            }
        }

        private void AdjustRuntimeLayout()
        {
            Transform transitPrompt = safeAreaRoot != null ? safeAreaRoot.Find("OrbitalTransitPrompt") : null;
            if (transitPrompt is RectTransform promptRect)
                SetAnchors(promptRect, new Vector2(0.31f, 0.46f), new Vector2(0.69f, 0.7f));
        }

        private void BuildHeader()
        {
            Image header = CreatePanel(safeAreaRoot, "Header", new Color(0.008f, 0.02f, 0.03f, 0.88f), new Color(Amber.r, Amber.g, Amber.b, 0.58f));
            SetAnchors(header.rectTransform, new Vector2(0.015f, 0.92f), new Vector2(0.985f, 0.99f));
            Button orbit = CreateButton(header.rectTransform, "ReturnToOrbit", "‹  ОРБИТАЛЬНАЯ КАРТА", new Color(0.02f, 0.055f, 0.07f, 0.94f), Cyan,
                () => DLWTransitArrivalMemory.LoadScene(DynastyDistrictCatalog.WorldScene), 14f);
            SetAnchors(orbit.image.rectTransform, new Vector2(0.015f, 0.14f), new Vector2(0.22f, 0.86f));
            TMP_Text title = CreateText(header.rectTransform, "Title", "КАМЕННОЕ СЕРДЦЕ  ·  16", 20f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(title.rectTransform, new Vector2(0.29f, 0.12f), new Vector2(0.61f, 0.88f));
            title.color = new Color(0.94f, 0.91f, 0.84f, 1f);
            TMP_Text cluster = CreateText(header.rectTransform, "Cluster", "СЫРЬЁ  ·  КАМЕННАЯ МАССА / МЕТАЛЛИЧЕСКАЯ РУДА / МИНЕРАЛЬНЫЙ РЕГОЛИТ", 13f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(cluster.rectTransform, new Vector2(0.61f, 0.14f), new Vector2(0.865f, 0.86f));
            cluster.color = Amber;
        }

        private void BuildWorld()
        {
            RectTransform structures = new GameObject("LocationStructures", typeof(RectTransform)).GetComponent<RectTransform>();
            structures.SetParent(worldRoot, false);
            SetAnchored(structures, Vector2.zero, DLWOrbitalSceneLayout.WorldHalfSize * 2f, Vector2.zero);
            structures.SetSiblingIndex(Mathf.Min(1, worldRoot.childCount - 1));

            CreateStation(structures, "ResourceStation_01_Lithos", "ЭКСТРАКТОР «ЛИТОС»", LithosExtractorResourcePath, new Vector2(-3450f, 1450f), new Vector2(1180f, 790f), new Vector2(390f, 255f), 0.07f, 0.08f);
            CreateStation(structures, "ResourceStation_02_ArkOfAlloy", "СТАНЦИЯ ОБСЛУЖИВАНИЯ «КОВЧЕГ СПЛАВА»", ArkOfAlloyResourcePath, new Vector2(350f, -1920f), new Vector2(980f, 900f), new Vector2(330f, 300f), 1.8f, -0.055f);
            CreateStation(structures, "ResourceStation_03_Ferrum", "ДОБЫВАЮЩАЯ ПЛАТФОРМА «ФЕРРУМ»", FerrumResourcePath, new Vector2(3400f, 1420f), new Vector2(1120f, 1120f), new Vector2(385f, 385f), 3.4f, 0.045f);
            CreateStation(structures, "ResourceStation_04_Monolith", "АСТРОКАРЬЕР «МОНОЛИТ»", MonolithResourcePath, new Vector2(-2700f, -2200f), new Vector2(1120f, 1080f), new Vector2(380f, 365f), 5.2f, -0.04f);

            IDLWResourceNodePersistence persistence = new DLWLocalResourceNodePersistence();
            CreateResourceNode(structures, persistence, "stone_alpha", DLWSalvageInventoryState.StoneResourceId, StoneAsteroidResourcePath, new Vector2(-2050f, -500f), new Vector2(700f, 700f), 48, 7, 0.28f, 0.12f);
            CreateResourceNode(structures, persistence, "stone_beta", DLWSalvageInventoryState.StoneResourceId, StoneAsteroidResourcePath, new Vector2(250f, 620f), new Vector2(900f, 900f), 72, 11, 2.05f, -0.08f);
            CreateResourceNode(structures, persistence, "stone_gamma", DLWSalvageInventoryState.StoneResourceId, StoneAsteroidResourcePath, new Vector2(2350f, -720f), new Vector2(620f, 620f), 40, 6, 3.6f, 0.15f);
            CreateResourceNode(structures, persistence, "stone_delta", DLWSalvageInventoryState.StoneResourceId, StoneAsteroidResourcePath, new Vector2(-4200f, -1500f), new Vector2(540f, 540f), 32, 5, 5.15f, -0.11f);
            CreateResourceNode(structures, persistence, "mineral_alpha", DLWSalvageInventoryState.MineralRegolithResourceId, MineralAsteroidResourcePath, new Vector2(-3150f, -200f), new Vector2(680f, 680f), 55, 8, 1.2f, 0.09f);
            CreateResourceNode(structures, persistence, "mineral_beta", DLWSalvageInventoryState.MineralRegolithResourceId, MineralAsteroidResourcePath, new Vector2(-1100f, 1500f), new Vector2(620f, 620f), 42, 6, 4.4f, -0.1f);
            CreateResourceNode(structures, persistence, "ore_alpha", DLWSalvageInventoryState.MetalOreResourceId, MetalOreAsteroidResourcePath, new Vector2(3900f, -100f), new Vector2(740f, 740f), 60, 8, 2.8f, -0.08f);
            CreateResourceNode(structures, persistence, "ore_beta", DLWSalvageInventoryState.MetalOreResourceId, MetalOreAsteroidResourcePath, new Vector2(4700f, 1900f), new Vector2(600f, 600f), 45, 6, 5.7f, 0.11f);
            CreateAmbientFragments(structures);
        }

        private void CreateStation(RectTransform parent, string name, string displayName, string resourcePath, Vector2 position, Vector2 size,
            Vector2 collisionHalfSize, float phase, float rotationSpeed)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(resourcePath);
            if (sprite == null && resourcePath == ArkOfAlloyResourcePath)
                sprite = global::DownloadedResources.Load<Sprite>(RefineryResourcePath);
            if (sprite == null && resourcePath == FerrumResourcePath)
                sprite = global::DownloadedResources.Load<Sprite>(RigResourcePath);
            if (sprite == null && resourcePath == MonolithResourcePath)
                sprite = global::DownloadedResources.Load<Sprite>(StoneQuarryResourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Resource Belt station sprite is missing: " + resourcePath);
                return;
            }
            RectTransform root = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            SetAnchored(root, position, size, Vector2.zero);
            Image body = CreateImage(root, "StationBody", Color.white);
            body.sprite = sprite;
            body.preserveAspect = true;
            body.raycastTarget = false;
            Stretch(body.rectTransform);
            root.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, collisionHalfSize);
            root.gameObject.AddComponent<DLWEnvironmentDrift>().Configure(position, 18f, 0.045f + phase * 0.002f, phase, rotationSpeed);
            TMP_Text label = CreateText(parent, name + "_LoreName", displayName, 18f, FontStyles.Bold, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = label.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            label.rectTransform.sizeDelta = new Vector2(Mathf.Max(650f, size.x * 0.78f), 54f);
            label.color = new Color(0.95f, 0.73f, 0.3f, 0.94f);
            label.gameObject.AddComponent<DLWHiveLabelFollower>().Configure(root, new Vector2(0f, -size.y * 0.52f));
            trafficStations.Add(root);
            spaceIndex.Register(root, collisionHalfSize);
        }

        private void CreateResourceNode(RectTransform parent, IDLWResourceNodePersistence persistence, string nodeId,
            string resourceId, string spritePath, Vector2 position, Vector2 size, int capacity, int yieldPerCycle,
            float phase, float rotationSpeed)
        {
            string stationName = resourceId == DLWSalvageInventoryState.StoneResourceId
                ? "ResourceStation_04_Monolith"
                : resourceId == DLWSalvageInventoryState.MetalOreResourceId
                    ? "ResourceStation_03_Ferrum" : "ResourceStation_01_Lithos";
            RectTransform station = parent.Find(stationName) as RectTransform;
            if (station == null)
                return;
            DLWResourceBackdropRuntime.Add(worldRoot, global::DownloadedResources.Load<Sprite>(spritePath), size, nodeViews.Count + 1600);
            DLWResourceNodeState state = persistence.Load(nodeId, resourceId, capacity);
            DLWResourceNodeService service = new DLWResourceNodeService(state, persistence);
            service.Tick();
            // Existing IDs remain stock slots of the station, preserving saves and server depletion.
            RectTransform root = new GameObject("StationStock_" + nodeId, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(station, false);
            SetAnchored(root, Vector2.zero, Vector2.zero, Vector2.zero);
            DLWResourceNodeView view = root.gameObject.AddComponent<DLWResourceNodeView>();
            view.BindStation(station);
            view.Configure(state, null, null);
            nodeViews.Add(view);
            nodeServices[state] = service;
            root.gameObject.AddComponent<DLWResourceNodeYield>().Configure(yieldPerCycle);
        }

        private void CreateAmbientFragments(RectTransform parent)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(StoneAsteroidResourcePath);
            for (int i = 0; i < 18; i++)
                DLWResourceBackdropRuntime.Add(worldRoot, sprite, Vector2.one * (65f + i * 4f), 16100 + i);
        }

        private void BuildMiningPanel()
        {
            Image panel = CreatePanel(safeAreaRoot, "MiningInteraction", new Color(0.01f, 0.028f, 0.038f, 0.97f), Amber);
            SetAnchors(panel.rectTransform, new Vector2(0.34f, 0.2f), new Vector2(0.66f, 0.405f));
            miningPanel = panel.gameObject;
            miningTitle = CreateText(panel.rectTransform, "Title", "ДОБЫВАЮЩАЯ СТАНЦИЯ", 20f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(miningTitle.rectTransform, new Vector2(0.06f, 0.72f), new Vector2(0.94f, 0.92f));
            miningTitle.color = Amber;
            miningStatus = CreateText(panel.rectTransform, "Status", string.Empty, 14f, FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchors(miningStatus.rectTransform, new Vector2(0.08f, 0.43f), new Vector2(0.92f, 0.72f));
            miningStatus.color = new Color(0.78f, 0.86f, 0.9f, 1f);
            Image progressBack = CreateImage(panel.rectTransform, "ProgressBack", new Color(0.04f, 0.075f, 0.085f, 1f));
            SetAnchors(progressBack.rectTransform, new Vector2(0.12f, 0.32f), new Vector2(0.88f, 0.39f));
            miningProgress = CreateImage(progressBack.rectTransform, "Progress", Amber);
            Stretch(miningProgress.rectTransform);
            miningProgress.type = Image.Type.Filled;
            miningProgress.fillMethod = Image.FillMethod.Horizontal;
            miningProgress.fillAmount = 0f;
            miningButton = CreateButton(panel.rectTransform, "MineResource", "ДОБЫТЬ РЕСУРС", new Color(0.08f, 0.09f, 0.075f, 1f), Amber, BeginMining, 15f);
            SetAnchors(miningButton.image.rectTransform, new Vector2(0.29f, 0.065f), new Vector2(0.71f, 0.285f));
            miningButtonLabel = miningButton.GetComponentInChildren<TMP_Text>(true);
            DLWObjectActionRuntime.Bind(miningPanel, miningButton, safeAreaRoot, () => activeNode?.Root,
                "ДОБЫВАЮЩАЯ СТАНЦИЯ", "Добыча сырья на станции. Текущий запас и доступность показаны в информации объекта.", "package");
            miningPanel.SetActive(false);
        }

        private void UpdateMiningProximity()
        {
            if (capsuleRoot == null)
                return;
            DLWResourceNodeView nearest = null;
            float nearestDistance = float.MaxValue;
            for (int i = 0; i < nodeViews.Count; i++)
            {
                DLWResourceNodeView node = nodeViews[i];
                float distance = Vector2.Distance(capsuleRoot.anchoredPosition, node.Root.anchoredPosition);
                if (distance < nearestDistance || (Mathf.Approximately(distance, nearestDistance) &&
                    nearest != null && !nearest.State.IsAvailable && node.State.IsAvailable))
                {
                    nearest = node;
                    nearestDistance = distance;
                }
            }
            SetActiveNode(nearestDistance <= StationMiningRadius ? nearest : null);
        }

        private void SetActiveNode(DLWResourceNodeView node)
        {
            if (activeNode == node && miningPanel.activeSelf == (node != null))
            {
                if (node != null)
                    RefreshMiningPanel();
                return;
            }
            activeNode = node;
            miningPanel.SetActive(node != null);
            if (node != null)
            {
                RefreshMiningPanel();
            }
        }

        private void RefreshMiningPanel()
        {
            if (activeNode == null)
                return;
            DLWResourceNodeState state = activeNode.State;
            string displayName = DLWSalvageInventoryState.GetResourceDisplayName(state.ResourceId);
            int unitWeight = DLWSalvageInventoryState.GetUnitWeight(state.ResourceId);
            miningStatus.text = state.IsAvailable
                ? displayName + "  ·  ЗАПАС " + state.RemainingAmount + "/" + state.Capacity + "  ·  ВЕС ЕДИНИЦЫ " + unitWeight
                : "Запас станции восстанавливается.";
            miningButton.interactable = state.IsAvailable;
            if (miningRoutine == null)
                miningButtonLabel.text = state.IsAvailable ? "ДОБЫТЬ: " + displayName : "ИСТОЩЕНО";
        }

        private void BeginMining()
        {
            if (activeNode == null || miningRoutine != null || !activeNode.State.IsAvailable)
                return;
            miningRoutine = StartCoroutine(MineResource(activeNode));
        }

        private IEnumerator MineResource(DLWResourceNodeView node)
        {
            string miningCharacterId = DLWOnlineCharacterRosterService.ActiveCharacterId;
            capsuleController?.HoldPosition();
            if (capsuleController != null)
                capsuleController.enabled = false;
            miningButton.interactable = false;
            miningButtonLabel.text = "ДОБЫЧА...";
            miningProgress.fillAmount = 0f;
            float duration = DLWCharacterEfficiencyService.ExtractionDuration(2.35f);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                miningProgress.fillAmount = Mathf.Clamp01(elapsed / duration);
                yield return null;
            }

            bool stillInRange = capsuleRoot != null && node != null &&
                Vector2.Distance(capsuleRoot.anchoredPosition, node.Root.anchoredPosition) <= StationMiningRadius + 20f;
            int added = 0;
            if (stillInRange)
            {
                int requested = node.GetComponent<DLWResourceNodeYield>()?.Amount ?? 6;
                string resourceId = node.State.ResourceId;
                if (DLWOnlineWorldRuntime.CanUseServerWorld)
                {
                    if (miningCharacterId != DLWOnlineCharacterRosterService.ActiveCharacterId)
                    {
                        FinishMining(node, 0, false, "ДОБЫЧА ОТМЕНЕНА: ПЕРСОНАЖ СМЕНИЛСЯ");
                        yield break;
                    }
                    // Ответ добычи должен применяться к тому же экземпляру, который отображает HUD этой сцены.
                    DLWOnlineCapsuleCargoRuntime.Bind(inventory);
                    bool started = DLWOnlineWorldRuntime.TryMineResource(node.State.NodeId, requested,
                        (accepted, serverAdded) => FinishMining(node, accepted ? serverAdded : 0, accepted,
                            accepted ? string.Empty : "СЕРВЕР ОТКЛОНИЛ ДОБЫЧУ ИЛИ УЗЕЛ УЖЕ ЗАНЯТ"));
                    if (started)
                        yield break;
                    FinishMining(node, 0, false, "СЕРВЕР ДОБЫЧИ ВРЕМЕННО ЗАНЯТ");
                    yield break;
                }
                added = nodeServices[node.State].TryExtract(requested, amount => inventory.AddResource(resourceId, amount));
            }
            if (!stillInRange)
                inventoryHud.ShowNotice("ДОБЫЧА ОТМЕНЕНА: КАПСУЛА ПОКИНУЛА ЗОНУ СТАНЦИИ", new Color(1f, 0.38f, 0.25f, 1f));
            else if (added > 0)
                inventoryHud.ShowNotice("ДОБЫТО: " + DLWSalvageInventoryState.GetResourceDisplayName(node.State.ResourceId) + " +" + added +
                    "  ·  ВЕС +" + added * DLWSalvageInventoryState.GetUnitWeight(node.State.ResourceId), Amber);
            else
                inventoryHud.ShowNotice("В ГРУЗОВОМ ОТСЕКЕ НЕТ МЕСТА ИЛИ ПРЕВЫШЕН ВЕС", new Color(1f, 0.38f, 0.25f, 1f));
            miningProgress.fillAmount = 0f;
            miningRoutine = null;
            if (capsuleController != null)
                capsuleController.enabled = true;
            RefreshMiningPanel();
        }

        private void FinishMining(DLWResourceNodeView node, int added, bool accepted, string failureMessage)
        {
            if (this == null) return;
            if (!accepted)
                inventoryHud.ShowNotice(failureMessage, new Color(1f, 0.38f, 0.25f, 1f));
            else if (added > 0 && node != null)
                inventoryHud.ShowNotice("ДОБЫТО: " + DLWSalvageInventoryState.GetResourceDisplayName(node.State.ResourceId) + " +" + added +
                    "  ·  СЕРВЕР ПОДТВЕРДИЛ", Amber);
            else
                inventoryHud.ShowNotice("В ГРУЗОВОМ ОТСЕКЕ НЕТ МЕСТА ИЛИ ПРЕВЫШЕН ВЕС", new Color(1f, 0.38f, 0.25f, 1f));
            miningProgress.fillAmount = 0f;
            miningRoutine = null;
            if (capsuleController != null)
                capsuleController.enabled = true;
            RefreshMiningPanel();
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
            DLWPhoneHudStyle.LegacyPanel(panel); return panel;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject value = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            value.transform.SetParent(parent, false);
            Image image = value.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size, FontStyles style, TextAlignmentOptions alignment)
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

        private static Button CreateButton(Transform parent, string name, string label, Color background, Color foreground,
            UnityEngine.Events.UnityAction action, float fontSize)
        {
            Image image = CreatePanel(parent, name, background, new Color(foreground.r, foreground.g, foreground.b, 0.8f));
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            TMP_Text text = CreateText(image.rectTransform, "Label", label, fontSize, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, new Vector2(8f, 4f), new Vector2(-8f, -4f));
            text.color = foreground;
            DLWPhoneHudStyle.LegacyButton(button); return button;
        }

        private static void SetAnchored(RectTransform rect, Vector2 position, Vector2 size, Vector2 pivot)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = pivot == Vector2.zero ? new Vector2(0.5f, 0.5f) : pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rect) => Stretch(rect, Vector2.zero, Vector2.zero);

        private static void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
    }

    internal sealed class DLWResourceNodeYield : MonoBehaviour
    {
        internal int Amount { get; private set; }
        internal void Configure(int amount) => Amount = Mathf.Max(1, amount);
    }

    [DisallowMultipleComponent]
    internal sealed class DLWResourceBeltTrafficController : MonoBehaviour
    {
        private const string CargoSpriteResourcePath = "DynastyLegacy/dlw_resource_cargo_ship_v1";
        private const string MinerSpriteResourcePath = "DynastyLegacy/dlw_resource_mining_ship_v1";
        private const int ShipCount = 5;
        private readonly List<DLWOrbitalObstacle> obstacles = new List<DLWOrbitalObstacle>(24);
        private readonly DLWAgrarianCargoAgentModel[] models = new DLWAgrarianCargoAgentModel[ShipCount];
        private readonly DLWAgrarianCargoShipEntity[] entities = new DLWAgrarianCargoShipEntity[ShipCount];
        private RectTransform worldRoot;
        private RectTransform[] stations;
        private Vector2[] dockingPoints;
        private bool built;

        internal void Configure(RectTransform root, RectTransform[] resourceStations)
        {
            worldRoot = root;
            stations = resourceStations;
            StartCoroutine(BuildWhenTransitReady());
        }

        private IEnumerator BuildWhenTransitReady()
        {
            yield return null;
            List<RectTransform> routePoints = new List<RectTransform>(stations ?? Array.Empty<RectTransform>());
            if (worldRoot != null)
            {
                for (int i = 0; i < worldRoot.childCount; i++)
                {
                    if (worldRoot.GetChild(i) is RectTransform child && child.name.StartsWith("TransitTo_", StringComparison.Ordinal))
                        routePoints.Add(child);
                }
            }
            stations = routePoints.ToArray();
            if (worldRoot == null || stations.Length < 3)
            {
                Debug.LogWarning("[DynastyLegacy] Resource Belt traffic has no docking network.");
                yield break;
            }
            BuildTraffic();
        }

        private void BuildTraffic()
        {
            Sprite cargoSprite = global::DownloadedResources.Load<Sprite>(CargoSpriteResourcePath);
            Sprite minerSprite = global::DownloadedResources.Load<Sprite>(MinerSpriteResourcePath);
            if (cargoSprite == null || minerSprite == null)
            {
                Debug.LogError("[DynastyLegacy] Resource Belt traffic sprite is missing.");
                return;
            }
            obstacles.Clear();
            DLWOrbitalObstacle[] allObstacles = worldRoot.GetComponentsInChildren<DLWOrbitalObstacle>(true);
            for (int i = 0; i < allObstacles.Length; i++)
                obstacles.Add(allObstacles[i]);
            dockingPoints = new Vector2[stations.Length];
            UpdateDockingPoints();
            RectTransform layer = new GameObject("ResourceBeltNpcTraffic", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(worldRoot, false);
            Stretch(layer);

            for (int i = 0; i < ShipCount; i++)
            {
                int start = i % stations.Length;
                int target = (start + ((i & 1) == 0 ? 1 : stations.Length - 1)) % stations.Length;
                Vector2 direction = dockingPoints[target] - dockingPoints[start];
                Vector2 side = direction.sqrMagnitude > 0.001f ? new Vector2(-direction.y, direction.x).normalized : Vector2.right;
                DLWAgrarianCargoAgentModel model = new DLWAgrarianCargoAgentModel();
                model.Configure(1600 + i, dockingPoints[start] + side * (90f + i * 26f), target);
                models[i] = model;
                bool miner = i < 2;
                entities[i] = CreateShip(layer, miner ? minerSprite : cargoSprite, model, i, miner);
            }
            layer.SetAsLastSibling();
            DLWPlayerCapsuleController player = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (player != null)
            {
                player.transform.SetAsLastSibling();
                player.RefreshObstacles();
            }
            built = true;
        }

        private void Update()
        {
            if (!built)
                return;
            float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            UpdateDockingPoints();
            for (int i = 0; i < models.Length; i++)
                models[i].Tick(deltaTime, dockingPoints, obstacles, models);
            for (int i = 0; i < entities.Length; i++)
                entities[i].RefreshVisual(deltaTime);
        }

        private void UpdateDockingPoints()
        {
            for (int i = 0; i < stations.Length; i++)
            {
                RectTransform station = stations[i];
                Vector2 center = station.anchoredPosition;
                Vector2 inward = center.sqrMagnitude > 0.001f ? -center.normalized : Vector2.up;
                float clearance = station.name.StartsWith("TransitTo_", StringComparison.Ordinal)
                    ? 260f
                    : Mathf.Max(station.sizeDelta.x, station.sizeDelta.y) * 0.4f + 230f;
                dockingPoints[i] = center + inward * clearance;
            }
        }

        private static DLWAgrarianCargoShipEntity CreateShip(RectTransform parent, Sprite sprite,
            DLWAgrarianCargoAgentModel model, int index, bool miner)
        {
            RectTransform root = new GameObject((miner ? "MiningShip_" : "CargoShip_") + (index + 1).ToString("00"), typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = model.Position;
            root.sizeDelta = miner ? new Vector2(96f, 146f) : new Vector2(112f, 168f);

            RectTransform trailRect = new GameObject("EngineTrail", typeof(RectTransform), typeof(CanvasRenderer), typeof(DLWPatrolEngineTrailGraphic)).GetComponent<RectTransform>();
            trailRect.SetParent(root, false);
            trailRect.anchorMin = new Vector2(0.5f, 0f);
            trailRect.anchorMax = new Vector2(0.5f, 0f);
            trailRect.pivot = new Vector2(0.5f, 1f);
            trailRect.anchoredPosition = new Vector2(0f, 11f);
            trailRect.sizeDelta = new Vector2(24f, 92f);
            DLWPatrolEngineTrailGraphic trail = trailRect.GetComponent<DLWPatrolEngineTrailGraphic>();
            trail.raycastTarget = false;
            trail.color = new Color(miner ? 1f : 0.16f, miner ? 0.62f : 0.88f, miner ? 0.18f : 1f, 0f);

            Image body = CreateImage(root, "ShipBody", Color.white);
            body.sprite = sprite;
            body.preserveAspect = true;
            body.raycastTarget = false;
            Stretch(body.rectTransform);
            if (!miner)
            {
                DLWImperialCargoV12Visual cargoVisual = DLWImperialCargoV12Visual.TryCreate(root, body);
                if (cargoVisual != null)
                    trail.enabled = false;
            }
            DLWOrbitalObstacle obstacle = root.gameObject.AddComponent<DLWOrbitalObstacle>();
            obstacle.Configure(Vector2.zero, new Vector2(34f, 52f));
            DLWAgrarianCargoShipEntity entity = root.gameObject.AddComponent<DLWAgrarianCargoShipEntity>();
            entity.Configure(model, root, body, trail, obstacle);
            return entity;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject value = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            value.transform.SetParent(parent, false);
            Image image = value.GetComponent<Image>();
            image.color = color;
            return image;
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
