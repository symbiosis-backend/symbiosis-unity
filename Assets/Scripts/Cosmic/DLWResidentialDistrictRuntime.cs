using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWResidentialDistrictBootstrap : MonoBehaviour
    {
        private const string SceneName = "DLW_ResidentialDistrict";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Ensure(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Ensure(scene);

        private static void Ensure(Scene scene)
        {
            if (scene.name != SceneName || FindAnyObjectByType<DLWResidentialDistrictBootstrap>(FindObjectsInactive.Include) != null)
                return;
            GameObject root = new GameObject("DLW_ResidentialDistrictRuntime");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<DLWResidentialDistrictBootstrap>().Initialize();
        }

        private void Initialize()
        {
            SceneOrientationPolicy.ApplyLandscapeOnly();
            EventSystemInputModeGuard.EnsureCompatibleEventSystems();
            ProfileRuntimeBootstrap.EnsureServices();
            gameObject.AddComponent<DLWResidentialDistrictController>();
        }
    }

    internal enum DLWResidentialPropertyType { PrivateModule, FamilyStation, ApartmentCluster }
    internal enum DLWResidentialCondition { Excellent, Good, NeedsMaintenance }
    internal enum DLWResidentialAccessMode { Private, Dynasty, Friends, Public }

    [Serializable]
    internal sealed class DLWResidentialPropertyRecord
    {
        public string PropertyId;
        public string OwnerDynastyId;
        public string OwnerProfileId;
        public DLWResidentialPropertyType PropertyType;
        public string DistrictId;
        public int PurchasePrice;
        public DLWResidentialCondition Condition;
        public DLWResidentialAccessMode AccessMode;
        public int UpgradeLevel;
        public int StorageCapacity;
        public long CreatedAt;
        public long LastMaintainedAt;
        internal bool IsAvailable => string.IsNullOrWhiteSpace(OwnerProfileId);
    }

    [Serializable]
    internal sealed class DLWResidentialPropertyCollection
    {
        public List<DLWResidentialPropertyRecord> Properties = new List<DLWResidentialPropertyRecord>();
    }

    internal interface IDLWResidentialPropertyRepository
    {
        bool TryGet(string propertyId, out DLWResidentialPropertyRecord property);
        void Save(DLWResidentialPropertyRecord property);
    }

    internal interface IDLWResidentialPropertySyncGateway
    {
        void RequestRefresh(string districtId);
        void QueueUpload(DLWResidentialPropertyRecord property);
    }

    internal interface IDLWResidentialPropertyPurchaseService
    {
        bool TryPurchase(string propertyId, out DLWResidentialPropertyRecord property, out string result);
    }

    internal sealed class DLWNoopResidentialPropertySyncGateway : IDLWResidentialPropertySyncGateway
    {
        public void RequestRefresh(string districtId) { }
        public void QueueUpload(DLWResidentialPropertyRecord property) { }
    }

    internal sealed class DLWLocalResidentialPropertyRepository : IDLWResidentialPropertyRepository
    {
        internal const string TestPropertyId = "res-12-private-001";
        private const string StoragePrefix = "DynastyLegacy.Residential.Properties.v1.";
        private readonly DLWResidentialPropertyCollection state;
        private readonly string storageKey;

        internal DLWLocalResidentialPropertyRepository()
        {
            PlayerProfile profile = ProfileRuntimeBootstrap.TryGetProfile();
            storageKey = StoragePrefix + (profile != null && !string.IsNullOrWhiteSpace(profile.Id) ? profile.Id : "device");
            string json = PlayerPrefs.GetString(storageKey, string.Empty);
            state = string.IsNullOrWhiteSpace(json)
                ? new DLWResidentialPropertyCollection()
                : JsonUtility.FromJson<DLWResidentialPropertyCollection>(json) ?? new DLWResidentialPropertyCollection();
            EnsureTestProperty();
        }

        public bool TryGet(string propertyId, out DLWResidentialPropertyRecord property)
        {
            for (int i = 0; i < state.Properties.Count; i++)
            {
                DLWResidentialPropertyRecord candidate = state.Properties[i];
                if (candidate != null && string.Equals(candidate.PropertyId, propertyId, StringComparison.Ordinal))
                {
                    property = candidate;
                    return true;
                }
            }
            property = null;
            return false;
        }

        public void Save(DLWResidentialPropertyRecord property)
        {
            if (property == null || string.IsNullOrWhiteSpace(property.PropertyId))
                return;
            int existingIndex = -1;
            for (int i = 0; i < state.Properties.Count; i++)
            {
                if (state.Properties[i] != null &&
                    string.Equals(state.Properties[i].PropertyId, property.PropertyId, StringComparison.Ordinal))
                {
                    existingIndex = i;
                    break;
                }
            }
            if (existingIndex >= 0)
                state.Properties[existingIndex] = property;
            else
                state.Properties.Add(property);
            PlayerPrefs.SetString(storageKey, JsonUtility.ToJson(state));
            PlayerPrefs.Save();
        }

        private void EnsureTestProperty()
        {
            if (TryGet(TestPropertyId, out _))
                return;
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            DLWResidentialPropertyRecord property = new DLWResidentialPropertyRecord
            {
                PropertyId = TestPropertyId,
                OwnerDynastyId = string.Empty,
                OwnerProfileId = string.Empty,
                PropertyType = DLWResidentialPropertyType.PrivateModule,
                DistrictId = "12-AURORA",
                PurchasePrice = 12500,
                Condition = DLWResidentialCondition.Excellent,
                AccessMode = DLWResidentialAccessMode.Private,
                UpgradeLevel = 0,
                StorageCapacity = 24,
                CreatedAt = now,
                LastMaintainedAt = now
            };
            state.Properties.Add(property);
            Save(property);
        }
    }

    internal sealed class DLWLocalResidentialPropertyPurchaseService : IDLWResidentialPropertyPurchaseService
    {
        private readonly IDLWResidentialPropertyRepository repository;
        private readonly IDLWResidentialPropertySyncGateway sync;

        internal DLWLocalResidentialPropertyPurchaseService(IDLWResidentialPropertyRepository repository,
            IDLWResidentialPropertySyncGateway sync)
        {
            this.repository = repository;
            this.sync = sync;
        }

        public bool TryPurchase(string propertyId, out DLWResidentialPropertyRecord property, out string result)
        {
            if (!repository.TryGet(propertyId, out property) || property == null)
            {
                result = "Объект жилья не найден.";
                return false;
            }
            if (!property.IsAvailable)
            {
                result = "У этого модуля уже есть владелец.";
                return false;
            }
            PlayerProfile profile = ProfileRuntimeBootstrap.TryGetProfile();
            if (profile == null || CurrencyService.I == null)
            {
                result = "Профиль или служба валюты ещё не готовы.";
                return false;
            }
            if (!CurrencyService.I.CanSpendOzAltin(property.PurchasePrice))
            {
                result = "Недостаточно Öz Altın для покупки.";
                return false;
            }
            if (!CurrencyService.I.SpendOzAltin(property.PurchasePrice))
            {
                result = "Платёж не был подтверждён.";
                return false;
            }

            string previousOwnerProfileId = property.OwnerProfileId;
            string previousOwnerDynastyId = property.OwnerDynastyId;
            long previousMaintenance = property.LastMaintainedAt;
            try
            {
                property.OwnerProfileId = string.IsNullOrWhiteSpace(profile.OnlinePlayerId) ? profile.Id : profile.OnlinePlayerId;
                property.OwnerDynastyId = profile.DynastyId ?? string.Empty;
                property.LastMaintainedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                repository.Save(property);
                sync.QueueUpload(property);
                result = "Право собственности зарегистрировано. Серверная синхронизация подготовлена через отдельный шлюз.";
                return true;
            }
            catch (Exception exception)
            {
                property.OwnerProfileId = previousOwnerProfileId;
                property.OwnerDynastyId = previousOwnerDynastyId;
                property.LastMaintainedAt = previousMaintenance;
                try { repository.Save(property); }
                catch (Exception rollbackException) { Debug.LogError("[DynastyLegacy] Property rollback persistence failed: " + rollbackException.Message); }
                CurrencyService.I.TryAddOzAltin(property.PurchasePrice);
                result = "Регистрация не завершена, валюта возвращена: " + exception.Message;
                return false;
            }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWResidentialDistrictController : MonoBehaviour
    {
        private const float InteractionDistance = 620f;
        private const string Habitat = "DynastyLegacy/dlw_env_civilian_habitat_v1";
        private const string Residence = "DynastyLegacy/dlw_env_civilian_residential_v2";
        private const string Plaza = "DynastyLegacy/dlw_env_civilian_communal_plaza_v3";
        private const string CrewTavern = "DynastyLegacy/dlw_station_crew_tavern_v1";
        private const string ImperialEmploymentBureau =
            "DynastyLegacy/dlw_imperial_employment_bureau_v1";
        private const string HiveDormitory = "DynastyLegacy/dlw_residential_hive_dormitory_v1";
        private const string FamilyCryoArchive = "DynastyLegacy/dlw_family_cryo_archive_v1";
        private const string StatusApplicationStation =
            "DynastyLegacy/dlw_resident_status_application_station_v3";
        private const string UnityChamber =
            "DynastyLegacy/dlw_imperial_unity_chamber_v1";
        private static readonly Color Ink = new Color(0.008f, 0.025f, 0.045f, 0.985f);
        private static readonly Color Panel = new Color(0.02f, 0.075f, 0.105f, 0.97f);
        private static readonly Color Ivory = new Color(0.93f, 0.94f, 0.9f, 1f);
        private static readonly Color Gold = new Color(0.96f, 0.68f, 0.2f, 1f);
        private static readonly Color Cyan = new Color(0.2f, 0.82f, 1f, 1f);
        private static readonly Color Green = new Color(0.38f, 0.9f, 0.65f, 1f);

        private RectTransform safeArea;
        private RectTransform world;
        private RectTransform testProperty;
        private DLWPlayerCapsuleController capsule;
        private DLWOrbitalZoomController zoom;
        private DLWOrbitalTransitSystem transit;
        private Button mapButton;
        private IDLWResidentialPropertyRepository repository;
        private IDLWResidentialPropertyPurchaseService purchases;
        private GameObject prompt;
        private GameObject window;
        private TMP_Text details;
        private TMP_Text notice;
        private Button buyButton;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;

        private void Awake()
        {
            repository = new DLWLocalResidentialPropertyRepository();
            IDLWResidentialPropertySyncGateway sync = new DLWNoopResidentialPropertySyncGateway();
            sync.RequestRefresh("12");
            purchases = new DLWLocalResidentialPropertyPurchaseService(repository, sync);
            Build();
            ApplySafeArea(true);
        }

        private void OnDestroy() => RestoreControls();

        private void Update()
        {
            if (lastSafeArea != Screen.safeArea || lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height)
                ApplySafeArea(false);
            UpdateProximity();
        }

        private void Build()
        {
            GameObject canvasObject = new GameObject("DLWResidentialDistrictCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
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

            safeArea = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            safeArea.SetParent(canvasRect, false);
            Stretch(safeArea);
            world = DLWOrbitalSceneLayout.CreateWorldObjectsRoot(canvasRect, safeArea);

            BuildHiveDormitory();
            BuildFamilyCryoArchive();
            BuildStatusApplicationStation();
            BuildUnityChamber();
            BuildCrewTavern();
            BuildFutureHome();
            BuildImperialEmploymentBureau();
            DLWOrbitalSceneLayout.InstallNavigation(world, safeArea);
            capsule = world.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            zoom = world.GetComponent<DLWOrbitalZoomController>();
            transit = world.GetComponent<DLWOrbitalTransitSystem>();
            if (capsule != null && capsule.transform is RectTransform player && player.anchoredPosition.sqrMagnitude < 25f)
                player.anchoredPosition = new Vector2(0f, -1500f);
            Button[] uiButtons = safeArea.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < uiButtons.Length; i++)
            {
                if (uiButtons[i].name == "OpenImperialMap")
                {
                    mapButton = uiButtons[i];
                    break;
                }
            }
            capsule?.RefreshObstacles();
            BuildHeader();
        }

        private void BuildCrewTavern()
        {
            RectTransform structures = Layer("CrewInfrastructure", 2);
            RectTransform tavern = Station(structures, "CrewHiringTavern", CrewTavern,
                new Vector2(-3200f, -1500f), new Vector2(1700f, 1700f),
                GameLocalization.Text("dlw.sector12.tavern.title"), Gold, 0.34f);
            gameObject.AddComponent<DLWCrewTavernRuntime>().Configure(tavern, safeArea, world);
        }

        private void BuildFutureHome()
        {
            RectTransform structures = Layer("FamilyGuardianshipInfrastructure", 2);
            RectTransform station = Station(structures, "FutureHomeStation",
                "DynastyLegacy/dlw_future_home_station_v1", new Vector2(1900f, 2450f),
                new Vector2(800f, 800f), GameLocalization.Text("dlw.sector12.home.nav"), Green, 0.3f);
            DLWFamilyGuardianshipRuntime.Create(station, world, safeArea);
        }

        private void BuildImperialEmploymentBureau()
        {
            RectTransform structures = Layer("ImperialEmploymentInfrastructure", 2);
            RectTransform bureau = Station(structures, "ImperialEmploymentBureau",
                ImperialEmploymentBureau, new Vector2(3200f, -1500f), new Vector2(1700f, 1700f),
                GameLocalization.Text("dlw.work_contract.bureau_title"), Gold, 0.34f);
            DLWNavigationTarget.Attach(bureau, GameLocalization.Text("dlw.work_contract.bureau_title"), 680f);
            gameObject.AddComponent<DLWImperialWorkContractsRuntime>().Configure(bureau, safeArea, world);
        }

        private void BuildHiveDormitory()
        {
            RectTransform structures = Layer("ResidentialHiveInfrastructure", 2);
            RectTransform hive = Station(structures, "ResidentialHiveDormitory", HiveDormitory,
                new Vector2(0f, 300f), new Vector2(2600f, 2600f),
                GameLocalization.Text("dlw.sector12.hive.nav"), Cyan, 0.4f);
            DLWResidentialHiveRuntime.Create(hive, world, safeArea);
        }

        private void BuildFamilyCryoArchive()
        {
            RectTransform structures = Layer("FamilyCryoInfrastructure", 2);
            RectTransform archive = Station(structures, "FamilyCryoArchive", FamilyCryoArchive,
                new Vector2(-2850f, 1050f), new Vector2(1700f, 1700f),
                GameLocalization.Text("dlw.sector12.cryo.title"), Cyan, 0.36f);
            DLWNavigationTarget.Attach(archive, GameLocalization.Text("dlw.sector12.cryo.title"), 700f, GameLocalization.Text("dlw.sector12.cryo.description"));
        }

        private void BuildStatusApplicationStation()
        {
            RectTransform structures = Layer("CivicStatusInfrastructure", 2);
            RectTransform station = Station(structures, "ResidentStatusApplicationStation", StatusApplicationStation,
                new Vector2(2850f, 1050f), new Vector2(1250f, 1250f),
                GameLocalization.Text("dlw.sector12.status.nav"), Green, 0.3f);
            DLWNavigationTarget.Attach(station, GameLocalization.Text("dlw.sector12.status.title"), 640f);
            DLWImperialCitizenshipStationRuntime.Create(station, world, safeArea);
        }

        private void BuildUnityChamber()
        {
            RectTransform structures = Layer("UnityShareInfrastructure", 2);
            RectTransform station = Station(structures, "ImperialUnityChamber", UnityChamber,
                new Vector2(0f, -2350f), new Vector2(900f, 900f),
                GameLocalization.Text("dlw.sector12.unity.nav"), Gold, 0.33f);
            DLWNavigationTarget.Attach(station, GameLocalization.Text("dlw.sector12.unity.title"), 520f);
            DLWImperialUnityChamberRuntime.Create(station, world, safeArea);
        }

        private void BuildWorld()
        {
            RectTransform routes = Layer("CivilianEnergyRoutes", 1);
            Route(routes, new Vector2(0f, 400f), new Vector2(-2850f, 1450f));
            Route(routes, new Vector2(0f, 400f), new Vector2(2600f, 1700f));
            Route(routes, new Vector2(0f, 400f), new Vector2(-3200f, -1300f));
            Route(routes, new Vector2(0f, 400f), new Vector2(2500f, -1750f));
            Route(routes, new Vector2(-2850f, 1450f), new Vector2(-4550f, 350f));
            Route(routes, new Vector2(2600f, 1700f), new Vector2(4450f, 650f));
            Route(routes, new Vector2(-900f, 2350f), new Vector2(650f, -2350f));

            RectTransform structures = Layer("ResidentialStructures", 2);
            Station(structures, "GrandResidentialHabitat", Habitat, new Vector2(0f, 400f), new Vector2(1680f, 1530f), "БОЛЬШОЙ ЖИЛОЙ КОМПЛЕКС · АУРЕЛИЯ", Gold, 0.32f);
            Station(structures, "MunicipalStation", Plaza, new Vector2(-2850f, 1450f), new Vector2(1080f, 1080f), "МУНИЦИПАЛЬНАЯ СТАНЦИЯ", Cyan, 0.31f);
            Station(structures, "FamilyStationNorth", Residence, new Vector2(2600f, 1700f), new Vector2(1030f, 950f), "СЕМЕЙНАЯ СТАНЦИЯ · СЕВЕРНЫЙ КРУГ", Green, 0.31f);
            Station(structures, "FamilyStationWest", Residence, new Vector2(-3200f, -1300f), new Vector2(960f, 890f), "СЕМЕЙНАЯ СТАНЦИЯ · ТИХАЯ ОРБИТА", Green, 0.31f);
            testProperty = Station(structures, "PrivateProperty_Aurora_001", Residence, new Vector2(2500f, -1750f), new Vector2(680f, 625f), "ЧАСТНЫЙ МОДУЛЬ · AURORA-001", Gold, 0.3f);
            Station(structures, "PrivateProperty_West_014", Residence, new Vector2(-4550f, 350f), new Vector2(610f, 560f), "ЧАСТНЫЙ МОДУЛЬ · WEST-014", Cyan, 0.3f);
            Station(structures, "PrivateProperty_East_027", Residence, new Vector2(4450f, 650f), new Vector2(630f, 580f), "ЧАСТНЫЙ МОДУЛЬ · EAST-027", Cyan, 0.3f);
            Station(structures, "RecoveryGarden", Plaza, new Vector2(-900f, 2350f), new Vector2(760f, 760f), "ОБЩЕСТВЕННЫЙ САД · ЗЕЛЁНЫЙ КРУГ", Green, 0.3f);
            Station(structures, "CivicDock", Plaza, new Vector2(650f, -2350f), new Vector2(780f, 780f), "ГРАЖДАНСКИЙ ДОК · ЮЖНАЯ ЛИНИЯ", Cyan, 0.29f);
            Station(structures, "WestEnergyNode", Habitat, new Vector2(-1550f, -2450f), new Vector2(390f, 355f), "ЭНЕРГЕТИЧЕСКИЙ УЗЕЛ W-3", Cyan, 0.29f);
            Station(structures, "EastTransitStop", Plaza, new Vector2(1550f, 2500f), new Vector2(400f, 400f), "ТРАНСПОРТНАЯ ОСТАНОВКА E-8", Gold, 0.29f);
        }

        private RectTransform Layer(string name, int sibling)
        {
            RectTransform layer = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(world, false);
            layer.anchorMin = layer.anchorMax = layer.pivot = new Vector2(0.5f, 0.5f);
            layer.sizeDelta = DLWOrbitalSceneLayout.WorldHalfSize * 2f;
            layer.SetSiblingIndex(Mathf.Min(sibling, world.childCount - 1));
            return layer;
        }

        private static RectTransform Station(RectTransform parent, string name, string resource, Vector2 position,
            Vector2 size, string label, Color accent, float collisionScale)
        {
            RectTransform root = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = position;
            root.sizeDelta = size;
            bool vectorBuilt = name == "ResidentialHiveDormitory" &&
                TryBuildResidentialStationVector(root, "DynastyLegacy/ResidentialHiveV16", 21);
            if (name == "CrewHiringTavern")
                vectorBuilt = TryBuildResidentialStationVector(root, "DynastyLegacy/LongStopTavernV12", 10);
            if (name == "FutureHomeStation")
                vectorBuilt = TryBuildResidentialStationVector(root, "DynastyLegacy/FutureHomeV12", 8);
            if (name == "ImperialEmploymentBureau")
                vectorBuilt = TryBuildResidentialStationVector(root, "DynastyLegacy/EmploymentBureauV10", 5);
            if (name == "ImperialUnityChamber")
                vectorBuilt = TryBuildResidentialStationVector(root, "DynastyLegacy/UnityChamberV14", 3);
            if (name == "ResidentStatusApplicationStation")
                vectorBuilt = TryBuildResidentialStationVector(root, "DynastyLegacy/CitizenshipChamberV18", 3);
            if (name == "FamilyCryoArchive")
                vectorBuilt = TryBuildResidentialStationVector(root, "DynastyLegacy/FamilyCryoArchiveV10", 4);
            if (!vectorBuilt)
            {
                Image body = Image(root, "StationBody", Color.white);
                body.sprite = global::DownloadedResources.Load<Sprite>(resource);
                body.preserveAspect = true;
                Stretch(body.rectTransform);
                if (body.sprite == null)
                    Debug.LogError("[DynastyLegacy] Residential structure sprite is missing: " + resource);
            }
            // Keep the localized navigation name without a permanent world-space plate.
            DLWNavigationTarget.Attach(root, label);
            root.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, size * collisionScale);
            root.gameObject.AddComponent<DLWFloatingObjectMotion>().Configure(2.5f, 0.18f, position.x * 0.001f);
            return root;
        }

        // Presentation-only replacement. The original station root owns docking,
        // navigation, floating motion, collision and the existing station services.
        private static bool TryBuildResidentialStationVector(RectTransform station, string folder, int expectedLayerCount)
        {
            Sprite raster = global::DownloadedResources.Load<Sprite>(folder + "/runtime_raster");
            if (raster != null)
            {
                Image body = Image(station, "StationBody", Color.white);
                body.sprite = raster;
                body.preserveAspect = true;
                body.raycastTarget = false;
                Stretch(body.rectTransform);
                return true;
            }

            Sprite[] layers = global::DownloadedResources.LoadAll<Sprite>(folder);
            Array.Sort(layers, (a, b) => string.CompareOrdinal(a.name, b.name));
            Material material = global::DownloadedResources.Load<Material>("DynastyLegacy/Materials/dlw_station_vector_ui");
            bool valid = expectedLayerCount > 0 && layers.Length == expectedLayerCount && material != null;
            for (int i = 0; i < layers.Length && valid; i++)
            {
                Sprite layer = layers[i];
                string expected = "layer-" + i.ToString("D2");
                valid = layer != null && layer.vertices.Length > 0 && layer.vertices.Length < 65000 &&
                    (layer.name == expected || layer.name == expected + "Sprite");
            }
            if (!valid)
            {
                Debug.LogWarning("[DynastyLegacy] " + folder + " vector layers/material unavailable, incomplete or oversized; using preserved original PNG.");
                return false;
            }
            // Retain the StationBody name/Image component for existing presentation consumers.
            Image container = Image(station, "StationBody", Color.clear);
            container.enabled = false;
            container.raycastTarget = false;
            Stretch(container.rectTransform);
            foreach (Sprite layer in layers)
            {
                var rect = new GameObject(layer.name, typeof(RectTransform)).GetComponent<RectTransform>();
                rect.SetParent(container.transform, false);
                Stretch(rect);
                var art = rect.gameObject.AddComponent<DLWVectorStationGraphic>();
                art.sprite = layer;
                art.material = material;
                art.color = Color.white;
                art.preserveAspect = true;
                art.raycastTarget = false;
            }
            return true;
        }

        private static void Route(RectTransform parent, Vector2 from, Vector2 to)
        {
            Vector2 delta = to - from;
            Image line = Image(parent, "CivilianEnergyLink", new Color(0.18f, 0.7f, 0.82f, 0.12f));
            RectTransform rect = line.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = (from + to) * 0.5f;
            rect.sizeDelta = new Vector2(delta.magnitude, 18f);
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }

        private void BuildHeader()
        {
            Image header = PanelImage(safeArea, "ResidentialHeader", new Color(0.012f, 0.05f, 0.08f, 0.95f), Gold);
            Anchors(header.rectTransform, new Vector2(0.018f, 0.91f), new Vector2(0.982f, 0.982f));
            TMP_Text title = Text(header.rectTransform, "Title", "ЖИЛАЯ ОРБИТАЛЬНАЯ ЗОНА", 25f, FontStyles.Bold, TextAlignmentOptions.Left);
            Anchors(title.rectTransform, new Vector2(0.025f, 0.12f), new Vector2(0.5f, 0.88f));
            title.color = Ivory;
            TMP_Text cluster = Text(header.rectTransform, "Cluster", "СЕКТОР №12  ·  II ГРАЖДАНСКАЯ ОРБИТА  ·  ЗАЩИЩЁННОЕ ПРОСТРАНСТВО", 14f, FontStyles.Bold, TextAlignmentOptions.Right);
            Anchors(cluster.rectTransform, new Vector2(0.45f, 0.12f), new Vector2(0.975f, 0.88f));
            cluster.color = Green;
        }

        private void BuildPropertyUi()
        {
            Image promptPanel = PanelImage(safeArea, "PropertyInteractionPrompt", new Color(0.01f, 0.04f, 0.065f, 0.97f), Gold);
            prompt = promptPanel.gameObject;
            Anchors(promptPanel.rectTransform, new Vector2(0.33f, 0.1f), new Vector2(0.67f, 0.225f));
            TMP_Text status = Text(promptPanel.rectTransform, "Status", "ЧАСТНЫЙ МОДУЛЬ AURORA-001  ·  ДОСТУПЕН ДЛЯ ОСМОТРА", 14f, FontStyles.Bold, TextAlignmentOptions.Center);
            Anchors(status.rectTransform, new Vector2(0.04f, 0.58f), new Vector2(0.96f, 0.9f));
            status.color = Gold;
            Button open = Button(promptPanel.rectTransform, "OpenProperty", "ОТКРЫТЬ КАРТОЧКУ ЖИЛЬЯ", new Color(0.08f, 0.22f, 0.24f, 1f), OpenWindow, 16f);
            Anchors(open.image.rectTransform, new Vector2(0.18f, 0.1f), new Vector2(0.82f, 0.55f));
            DLWObjectActionRuntime.Bind(prompt, open, safeArea, testProperty, "ЧАСТНЫЙ ЖИЛОЙ МОДУЛЬ");
            prompt.SetActive(false);

            Image windowPanel = PanelImage(safeArea, "ResidentialPropertyWindow", Ink, Gold);
            DLWGameplayModalGuard.Attach(windowPanel.gameObject);
            window = windowPanel.gameObject;
            Anchors(windowPanel.rectTransform, new Vector2(0.16f, 0.12f), new Vector2(0.84f, 0.88f));
            TMP_Text title = Text(windowPanel.rectTransform, "WindowTitle", "МУНИЦИПАЛЬНЫЙ РЕЕСТР ЖИЛЬЯ", 28f, FontStyles.Bold, TextAlignmentOptions.Left);
            Anchors(title.rectTransform, new Vector2(0.05f, 0.865f), new Vector2(0.72f, 0.955f));
            title.color = Ivory;
            Button close = Button(windowPanel.rectTransform, "Close", "ЗАКРЫТЬ  ×", new Color(0.18f, 0.07f, 0.06f, 1f), CloseWindow, 16f);
            Anchors(close.image.rectTransform, new Vector2(0.78f, 0.88f), new Vector2(0.95f, 0.95f));
            Image card = PanelImage(windowPanel.rectTransform, "PropertyCard", Panel, Cyan);
            Anchors(card.rectTransform, new Vector2(0.05f, 0.25f), new Vector2(0.95f, 0.84f));
            details = Text(card.rectTransform, "Details", string.Empty, 21f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            Anchors(details.rectTransform, new Vector2(0.05f, 0.12f), new Vector2(0.95f, 0.91f));
            details.color = Ivory;
            Button inspect = Button(windowPanel.rectTransform, "Inspect", "ОСМОТРЕТЬ", new Color(0.04f, 0.19f, 0.24f, 1f), Inspect, 18f);
            Anchors(inspect.image.rectTransform, new Vector2(0.08f, 0.1f), new Vector2(0.38f, 0.205f));
            buyButton = Button(windowPanel.rectTransform, "Purchase", "КУПИТЬ ЗА ÖZ ALTIN", new Color(0.16f, 0.19f, 0.08f, 1f), Purchase, 18f);
            Anchors(buyButton.image.rectTransform, new Vector2(0.62f, 0.1f), new Vector2(0.92f, 0.205f));
            notice = Text(windowPanel.rectTransform, "Notice", string.Empty, 15f, FontStyles.Bold, TextAlignmentOptions.Center);
            Anchors(notice.rectTransform, new Vector2(0.08f, 0.025f), new Vector2(0.92f, 0.09f));
            notice.color = Gold;
            window.SetActive(false);
        }

        private void UpdateProximity()
        {
            if (prompt == null || window == null || testProperty == null || capsule == null)
                return;
            RectTransform player = capsule.transform as RectTransform;
            bool nearby = player != null &&
                (player.anchoredPosition - testProperty.anchoredPosition).sqrMagnitude <= InteractionDistance * InteractionDistance;
            bool shouldShow = nearby && !window.activeSelf;
            if (prompt.activeSelf != shouldShow)
                prompt.SetActive(shouldShow);
        }

        private void OpenWindow()
        {
            RectTransform player = capsule != null ? capsule.transform as RectTransform : null;
            if (player == null ||
                (player.anchoredPosition - testProperty.anchoredPosition).sqrMagnitude > InteractionDistance * InteractionDistance)
                return;
            capsule.HoldPosition();
            capsule.enabled = false;
            if (zoom != null) zoom.enabled = false;
            if (transit != null) transit.enabled = false;
            if (mapButton != null) mapButton.interactable = false;
            window.SetActive(true);
            window.transform.SetAsLastSibling();
            prompt.SetActive(false);
            notice.text = string.Empty;
            RefreshWindow();
        }

        private void CloseWindow()
        {
            window.SetActive(false);
            RestoreControls();
        }

        private void Inspect() => notice.text = "Интерьер будет загружаться отдельным приватным экземпляром общего шаблона, а не отдельной сценой владельца.";

        private void Purchase()
        {
            bool success = purchases.TryPurchase(DLWLocalResidentialPropertyRepository.TestPropertyId, out _, out string result);
            notice.color = success ? Green : new Color(1f, 0.38f, 0.28f, 1f);
            notice.text = result;
            RefreshWindow();
        }

        private void RefreshWindow()
        {
            if (!repository.TryGet(DLWLocalResidentialPropertyRepository.TestPropertyId, out DLWResidentialPropertyRecord property))
                return;
            PlayerProfile current = ProfileRuntimeBootstrap.TryGetProfile();
            string currentOwnerId = current == null ? string.Empty :
                (string.IsNullOrWhiteSpace(current.OnlinePlayerId) ? current.Id : current.OnlinePlayerId);
            string owner = property.IsAvailable ? "Свободно" :
                string.Equals(property.OwnerProfileId, currentOwnerId, StringComparison.Ordinal) && current != null ? current.Name : property.OwnerProfileId;
            details.text = "<b>ЧАСТНЫЙ ЖИЛОЙ МОДУЛЬ «АВРОРА»</b>\n\n" +
                "PropertyId:  " + property.PropertyId + "\nТип:  частный автономный модуль\nРайон:  " + property.DistrictId +
                "\nСтатус:  " + (property.IsAvailable ? "доступен для покупки" : "зарегистрирован") +
                "\nВладелец:  " + owner + "\nСостояние:  " + property.Condition +
                "\nУровень улучшения:  " + property.UpgradeLevel + "\nХранилище:  " + property.StorageCapacity +
                " ячейки\nСтоимость:  " + property.PurchasePrice.ToString("N0") + " Öz Altın";
            buyButton.gameObject.SetActive(property.IsAvailable);
            buyButton.interactable = property.IsAvailable && CurrencyService.I != null && CurrencyService.I.CanSpendOzAltin(property.PurchasePrice);
        }

        private void RestoreControls()
        {
            if (capsule != null)
            {
                capsule.HoldPosition();
                capsule.enabled = true;
            }
            if (zoom != null) zoom.enabled = true;
            if (transit != null) transit.enabled = true;
            if (mapButton != null) mapButton.interactable = true;
        }

        private void ApplySafeArea(bool force)
        {
            if (safeArea == null || Screen.width <= 0 || Screen.height <= 0)
                return;
            Rect safe = Screen.safeArea;
            Vector2Int size = new Vector2Int(Screen.width, Screen.height);
            if (!force && safe == lastSafeArea && size == lastScreenSize)
                return;
            lastSafeArea = safe;
            lastScreenSize = size;
            DLWLandscapeSafeArea.Apply(safeArea, safe);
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
            GameObject value = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            value.transform.SetParent(parent, false);
            Image image = value.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text Text(Transform parent, string name, string value, float size, FontStyles style, TextAlignmentOptions alignment)
        {
            GameObject valueObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            valueObject.transform.SetParent(parent, false);
            TextMeshProUGUI text = valueObject.GetComponent<TextMeshProUGUI>();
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

        private static Button Button(Transform parent, string name, string label, Color background,
            UnityEngine.Events.UnityAction action, float fontSize)
        {
            Image image = PanelImage(parent, name, background, new Color(Gold.r, Gold.g, Gold.b, 0.82f));
            image.raycastTarget = true;
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            TMP_Text text = Text(image.rectTransform, "Label", label, fontSize, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, new Vector2(8f, 4f), new Vector2(-8f, -4f));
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
    internal sealed class DLWResidentialTrafficController : MonoBehaviour
    {
        private const string CivilianSprite = "DynastyLegacy/dlw_imperial_patrol_ship_v1";
        private const string ServiceSprite = "DynastyLegacy/dlw_agrarian_cargo_transport_v1";
        private readonly List<DLWOrbitalObstacle> obstacles = new List<DLWOrbitalObstacle>(48);
        private readonly List<DLWCraftsmenTrafficEntity> entities = new List<DLWCraftsmenTrafficEntity>(5);
        private readonly List<DLWPatrolEngineTrailGraphic> trails = new List<DLWPatrolEngineTrailGraphic>(5);
        private readonly List<CanvasGroup> visibilityGroups = new List<CanvasGroup>(5);
        private RectTransform worldRoot;

        internal static void Create(RectTransform parent)
        {
            if (parent == null || parent.GetComponentInChildren<DLWResidentialTrafficController>(true) != null)
                return;
            RectTransform layer = new GameObject("ResidentialCivilianTraffic", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(parent, false);
            layer.anchorMin = layer.anchorMax = layer.pivot = new Vector2(0.5f, 0.5f);
            layer.sizeDelta = DLWOrbitalSceneLayout.WorldHalfSize * 2f;
            DLWResidentialTrafficController controller = layer.gameObject.AddComponent<DLWResidentialTrafficController>();
            controller.worldRoot = parent;
        }

        private IEnumerator Start()
        {
            for (int i = 0; i < 4; i++) yield return null;
            Sprite civilian = global::DownloadedResources.Load<Sprite>(CivilianSprite);
            Sprite service = global::DownloadedResources.Load<Sprite>(ServiceSprite);
            if (civilian == null || service == null)
            {
                Debug.LogError("[DynastyLegacy] Residential traffic sprites are missing.");
                yield break;
            }
            entities.Add(Entity(0, DLWCraftsmenNpcKind.InspectionShuttle, "ГРАЖДАНСКАЯ КАПСУЛА", civilian, new Vector2(58f, 88f), new Color(0.5f, 0.9f, 1f, 1f), CivilianLoop()));
            entities.Add(Entity(1, DLWCraftsmenNpcKind.PartsTransport, "СЕМЕЙНЫЙ ЧЕЛНОК", civilian, new Vector2(72f, 108f), new Color(1f, 0.78f, 0.38f, 1f), FamilyLoop(new Vector2(-70f, -55f))));
            entities.Add(Entity(2, DLWCraftsmenNpcKind.PartsTransport, "СЕМЕЙНЫЙ ЧЕЛНОК", civilian, new Vector2(68f, 102f), new Color(0.72f, 0.95f, 1f, 1f), FamilyLoop(new Vector2(70f, 55f))));
            entities.Add(Entity(3, DLWCraftsmenNpcKind.RepairDrone, "СЕРВИСНЫЙ КОРАБЛЬ", service, new Vector2(92f, 132f), new Color(0.46f, 1f, 0.72f, 1f), ServiceLoop()));
            entities.Add(Entity(4, DLWCraftsmenNpcKind.CargoShip, "МУНИЦИПАЛЬНЫЙ ТРАНСПОРТ", service, new Vector2(105f, 150f), new Color(1f, 0.67f, 0.28f, 1f), MunicipalLoop()));
            obstacles.AddRange(worldRoot.GetComponentsInChildren<DLWOrbitalObstacle>(true));
            DLWPlayerCapsuleController player = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (player != null)
            {
                player.transform.SetAsLastSibling();
                player.RefreshObstacles();
            }
        }

        private void Update()
        {
            float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            for (int i = 0; i < entities.Count; i++)
            {
                DLWCraftsmenTrafficEntity entity = entities[i];
                entity.Simulate(deltaTime, obstacles, entities);
                trails[i].SetThrust(Mathf.InverseLerp(25f, 430f, entity.Velocity.magnitude));
                Vector2 position = entity.Root.anchoredPosition;
                float edgeClearance = Mathf.Min(
                    DLWOrbitalSceneLayout.WorldHalfSize.x - Mathf.Abs(position.x),
                    DLWOrbitalSceneLayout.WorldHalfSize.y - Mathf.Abs(position.y));
                visibilityGroups[i].alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(120f, 620f, edgeClearance));
            }
        }

        private DLWCraftsmenTrafficEntity Entity(int id, DLWCraftsmenNpcKind kind, string displayName,
            Sprite sprite, Vector2 size, Color tint, DLWTrafficWaypoint[] route)
        {
            RectTransform root = new GameObject("ResidentialTraffic_" + id, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(transform, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = size;
            root.anchoredPosition = route[0].Position;
            CanvasGroup visibility = root.gameObject.AddComponent<CanvasGroup>();
            visibility.blocksRaycasts = false;
            visibility.interactable = false;
            visibilityGroups.Add(visibility);
            RectTransform trailRect = new GameObject("EngineTrail", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(DLWPatrolEngineTrailGraphic)).GetComponent<RectTransform>();
            trailRect.SetParent(root, false);
            trailRect.anchorMin = trailRect.anchorMax = new Vector2(0.5f, 0f);
            trailRect.pivot = new Vector2(0.5f, 1f);
            trailRect.anchoredPosition = new Vector2(0f, 6f);
            trailRect.sizeDelta = new Vector2(18f, 70f);
            DLWPatrolEngineTrailGraphic trail = trailRect.GetComponent<DLWPatrolEngineTrailGraphic>();
            trail.raycastTarget = false;
            trail.color = new Color(tint.r, tint.g, tint.b, 0f);
            trails.Add(trail);
            Image body = ShipImage(root, "Body", sprite, size, Color.Lerp(Color.white, tint, 0.22f));
            DLWOrbitalObstacle obstacle = root.gameObject.AddComponent<DLWOrbitalObstacle>();
            obstacle.Configure(Vector2.zero, size * 0.28f);
            DLWCraftsmenTrafficEntity entity = root.gameObject.AddComponent<DLWCraftsmenTrafficEntity>();
            entity.Configure(2200 + id, kind, displayName, root, body, null, obstacle, route);
            return entity;
        }

        private static Image ShipImage(RectTransform parent, string name, Sprite sprite, Vector2 size, Color color)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            Image image = rect.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.color = color;
            return image;
        }

        private static DLWTrafficWaypoint[] CivilianLoop() => new[]
        {
            new DLWTrafficWaypoint(new Vector2(-5580f,-400f)), new DLWTrafficWaypoint(new Vector2(-3500f,900f)),
            new DLWTrafficWaypoint(new Vector2(-900f,1950f),2f), new DLWTrafficWaypoint(new Vector2(1800f,2150f)),
            new DLWTrafficWaypoint(new Vector2(4450f,250f),1.5f), new DLWTrafficWaypoint(new Vector2(5580f,-450f)),
            new DLWTrafficWaypoint(new Vector2(3200f,-2350f)), new DLWTrafficWaypoint(new Vector2(-2600f,-2350f))
        };

        private static DLWTrafficWaypoint[] FamilyLoop(Vector2 o) => new[]
        {
            new DLWTrafficWaypoint(new Vector2(-5400f,1950f)+o), new DLWTrafficWaypoint(new Vector2(-2850f,1000f)+o,1.8f),
            new DLWTrafficWaypoint(new Vector2(0f,1850f)+o), new DLWTrafficWaypoint(new Vector2(2600f,1250f)+o,2.2f),
            new DLWTrafficWaypoint(new Vector2(5350f,2050f)+o), new DLWTrafficWaypoint(new Vector2(3650f,-850f)+o),
            new DLWTrafficWaypoint(new Vector2(0f,-2700f)+o), new DLWTrafficWaypoint(new Vector2(-3600f,-950f)+o)
        };

        private static DLWTrafficWaypoint[] ServiceLoop() => new[]
        {
            new DLWTrafficWaypoint(new Vector2(-1550f,-2630f),2f), new DLWTrafficWaypoint(new Vector2(-3200f,-1750f),1.5f),
            new DLWTrafficWaypoint(new Vector2(-2850f,1000f),2f), new DLWTrafficWaypoint(new Vector2(0f,-250f),2.5f),
            new DLWTrafficWaypoint(new Vector2(2500f,-2050f),1.5f), new DLWTrafficWaypoint(new Vector2(650f,-2800f),2f)
        };

        private static DLWTrafficWaypoint[] MunicipalLoop() => new[]
        {
            new DLWTrafficWaypoint(new Vector2(-5550f,2550f)), new DLWTrafficWaypoint(new Vector2(-2850f,1000f),3f),
            new DLWTrafficWaypoint(new Vector2(0f,-250f),2f), new DLWTrafficWaypoint(new Vector2(2600f,1250f),2f),
            new DLWTrafficWaypoint(new Vector2(5550f,2550f)), new DLWTrafficWaypoint(new Vector2(4600f,-2050f)),
            new DLWTrafficWaypoint(new Vector2(-4200f,-2200f))
        };
    }
}
