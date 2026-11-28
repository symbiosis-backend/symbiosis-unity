using System;
using System.Collections;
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
    internal sealed class DLWAntNestBootstrap : MonoBehaviour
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
            if ((scene.name != DynastyDistrictCatalog.AntNestScene && !DLWOuterSectorCatalog.TryGet(scene.name, out _)) ||
                FindAnyObjectByType<DLWAntNestBootstrap>(FindObjectsInactive.Include) != null)
                return;
            GameObject root = new GameObject("DLW_LargeSectorRuntime");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<DLWAntNestBootstrap>().Initialize();
        }

        private void Initialize()
        {
            SceneOrientationPolicy.ApplyLandscapeOnly();
            if (EventSystem.current == null && FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            gameObject.AddComponent<DLWAntNestController>();
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWAntNestController : MonoBehaviour
    {

        private static readonly Color OuterSectorAccent = new Color(0.25f, 0.72f, 0.85f, 1f);
        private static readonly Vector2 AntNestWorldHalfSize = DLWOuterSectorCatalog.WorldHalfSize;

        private RectTransform safeAreaRoot;
        private RectTransform worldRoot;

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
        }

        private void BuildLocation()
        {
            GameObject canvasObject = new GameObject("DLWLargeSectorCanvas", typeof(RectTransform), typeof(Canvas),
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
            Image backdrop = CreateImage(canvasRect, "LargeSectorBackdrop", new Color(0.003f, 0.006f, 0.003f, 1f));
            backdrop.sprite = global::DownloadedResources.Load<Sprite>(DLWOrbitalSceneLayout.SpaceBackgroundResourcePath);
            DLWOrbitalSceneLayout.ApplySharedBackground(backdrop);
            Stretch(backdrop.rectTransform);
            backdrop.color = new Color(0.16f, 0.2f, 0.13f, 1f);
            backdrop.raycastTarget = false;

            safeAreaRoot = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            safeAreaRoot.SetParent(canvasRect, false);
            Stretch(safeAreaRoot);
            worldRoot = DLWOrbitalSceneLayout.CreateWorldObjectsRoot(canvasRect, safeAreaRoot);
            DLWOrbitalSceneLayout.ConfigureWorldHalfSize(worldRoot, AntNestWorldHalfSize);

            string activeSectorId = SceneManager.GetActiveScene().name == DynastyDistrictCatalog.AntNestScene
                ? "36"
                : DLWOuterSectorCatalog.TryGet(SceneManager.GetActiveScene().name, out var activeSector)
                    ? activeSector.Id.ToString()
                    : string.Empty;
            if (activeSectorId != "36")
                DLWCosmicResourceObjectsRuntime.Create(worldRoot, activeSectorId);
            if (activeSectorId == "142" || activeSectorId == "143")
                DLWAntNestTungstenExtractionRuntime.Create(worldRoot, safeAreaRoot, activeSectorId);
            if (activeSectorId == "36" || activeSectorId == "142" || activeSectorId == "143")
                DLWEternalShadowsRuntime.Create(worldRoot, safeAreaRoot, activeSectorId);
            if (activeSectorId == "36" || activeSectorId == "142" || activeSectorId == "143")
                DLWAntNestSustainmentFleetRuntime.Create(worldRoot, activeSectorId);

            if (DLWOuterSectorCatalog.TryGet(SceneManager.GetActiveScene().name, out var outer))
                BuildHeader(outer.Title);

            DLWProfessionInfrastructureCatalog.Build(worldRoot, safeAreaRoot,
                SceneManager.GetActiveScene().name);
            if (SceneManager.GetActiveScene().name == DynastyDistrictCatalog.AntNestScene)
            {
                DLWAntNestStrategicStorageRuntime.Create(worldRoot, safeAreaRoot);
                DLWAntNestMiningTrafficRuntime.Create(worldRoot);
            }
            DLWOrbitalSceneLayout.InstallNavigation(worldRoot, safeAreaRoot);
            // Standard edge transit owns arrival memory and the matching spawn point.
        }

        private void BuildHeader(string sectorTitle)
        {
            Image header = CreatePanel(safeAreaRoot, "LargeSectorHeader", new Color(0.008f, 0.014f, 0.006f, 0.96f), OuterSectorAccent);
            SetAnchors(header.rectTransform, new Vector2(0.025f, 0.91f), new Vector2(0.975f, 0.982f));
            TMP_Text title = CreateText(header.rectTransform, "Title", sectorTitle, 25f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(title.rectTransform, new Vector2(0.3f, 0.1f), new Vector2(0.7f, 0.9f));
            title.color = new Color(0.9f, 0.94f, 0.82f, 1f);
            TMP_Text id = CreateText(header.rectTransform, "LocationId", "ВНЕШНЕЕ ПРОСТРАНСТВО", 13f,
                FontStyles.Bold, TextAlignmentOptions.Right);
            SetAnchors(id.rectTransform, new Vector2(0.7f, 0.12f), new Vector2(0.97f, 0.88f));
            id.color = OuterSectorAccent;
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
            Image image = CreateImage(parent, name, color);
            Outline outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(outlineColor.r, outlineColor.g, outlineColor.b, 0.78f);
            outline.effectDistance = new Vector2(2f, -2f);
            DLWPhoneHudStyle.LegacyPanel(image); return image;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            Image image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float fontSize,
            FontStyles style, TextAlignmentOptions alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = fontSize;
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

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWEternalShadowsRuntime : MonoBehaviour
    {
        [Serializable]
        private sealed class ShipState
        {
            public int shipId;
            public string objectId;
            public string title;
            public string shipClass;
            public string role;
            public string locationId;
            public string stage;
            public string status;
            public bool visible;
            public bool destroyed;
            public float x, y, angle, velocityX, velocityY;
            public int generation, combatEntityId, health, maximumHealth, hull, maximumHull;
            public int operationalEnergyUnits, operationalEnergyCapacity, condition;
            public int supportCharges;
            public string cargoResourceId;
            public int cargoAmount;
        }

        [Serializable]
        private sealed class Response
        {
            public bool success;
            public string error;
            public string locationId;
            public ShipState[] ships;
        }

        private sealed class ShipVisual
        {
            public string ObjectId;
            public RectTransform Rect;
            public TMP_Text Caption;
            public ShipState State;
        }

        private struct StructureDefinition
        {
            public string ObjectId, Title, SpritePath, Mechanic, Lore;
            public Vector2 Position, Size;
        }

        private const string Endpoint = "/dynasty/world/eternal-shadows/state";
        private const string HallPath = "DynastyLegacy/dlw_eternal_shadows_covenant_hall_v1";
        private const string HivePath = "DynastyLegacy/dlw_eternal_shadows_living_hive_v1";
        private const string StationPath = "DynastyLegacy/dlw_ant_nest_tungsten_extraction_station_v1";
        private const string PatrolPath = "DynastyLegacy/dlw_eternal_shadows_patrol_corvette_v1";
        private const string TransportPath = "DynastyLegacy/dlw_eternal_shadows_heavy_transport_v1";
        private const string TenderPath = "DynastyLegacy/dlw_eternal_shadows_aid_tender_v1";
        private const string MinerPath = "DynastyLegacy/dlw_ant_nest_tungsten_miner_v1";
        private const string SustainmentCollectorPath = "DynastyLegacy/dlw_ant_nest_sustainment_collector_v1";
        private const string ArkPath = "DynastyLegacy/dlw_eternal_shadows_unextinguished_ark_t6_v1";
        private const string ReclaimerPath = "DynastyLegacy/dlw_eternal_shadows_reclaimer_v1";
        private const string ReclaimerCollectorPath = "DynastyLegacy/dlw_eternal_shadows_reclaimer_collector_v1";
        private const string MainlineCarrierPath = "DynastyLegacy/dlw_eternal_shadows_mainline_carrier_v1";
        private const string WPaymentCourierPath = "DynastyLegacy/dlw_eternal_shadows_w_payment_courier_v1";
        private const string CovenantKeelworksPath = "DynastyLegacy/dlw_eternal_shadows_covenant_keelworks_v1";
        private const string CovenantGuardianPath = "DynastyLegacy/dlw_eternal_shadows_covenant_guardian_t5_v1";
        private const string RitualBioarkPath = "DynastyLegacy/dlw_eternal_shadows_ritual_bioark_v1";
        private const string FoodPath = "DynastyLegacy/dlw_ant_nest_food_works_v1";
        private const string WaterPath = "DynastyLegacy/dlw_ant_nest_water_condenser_v1";
        private const string FuelPath = "DynastyLegacy/dlw_ant_nest_fuel_works_v1";
        private const string TavernPath = "DynastyLegacy/dlw_ant_nest_tavern_v1";
        private const string DepotPath = "DynastyLegacy/dlw_ant_nest_strategic_storage_v1";
        private const string SpaceportPath = "DynastyLegacy/dlw_eternal_shadows_spaceport_v1";
        private readonly System.Collections.Generic.List<ShipVisual> ships =
            new System.Collections.Generic.List<ShipVisual>();
        private RectTransform worldRoot;
        private string locationId;
        private GameObject window;
        private TMP_Text windowTitle, windowBody;
        private TMP_Text civicNotice;
        private Button civicAction;
        private Button donationItemAction;
        private TMP_InputField donationAmountInput;
        private string activeStructureId;
        private string donationItemId;
        private DonationRequest retryDonation;
        private bool donationInFlight;
        private bool structureWindowMinimized;
        private UnityWebRequest pendingRequest;

        [Serializable] private sealed class CivicRequest
        {
            public string token, connectionId, transactionId;
        }

        [Serializable] private sealed class CivicResponse
        {
            public bool success, residentAssigned;
            public string error, characterName;
            public int food, depotFood, occupied, capacity;
        }

        [Serializable] private sealed class DonationRequest
        {
            public string connectionId, transactionId, objectId, itemId;
            public int amount;
        }

        [Serializable] private sealed class DonationResponse
        {
            public bool success;
            public string error, itemId;
            public int amount, factoryStock;
            public DLWOnlineCapsuleCargoSnapshot capsuleCargo;
        }

        internal static void Create(RectTransform worldRoot, RectTransform safeArea, string locationId)
        {
            if (worldRoot == null || safeArea == null || worldRoot.Find("EternalShadowsRuntime") != null) return;
            RectTransform root = new GameObject("EternalShadowsRuntime", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(worldRoot, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f, .5f);
            DLWEternalShadowsRuntime runtime = root.gameObject.AddComponent<DLWEternalShadowsRuntime>();
            runtime.worldRoot = worldRoot;
            runtime.locationId = locationId;
            runtime.Build(safeArea);
        }

        private void Build(RectTransform safeArea)
        {
            BuildWindow(safeArea);
            foreach (StructureDefinition definition in Definitions(locationId)) BuildStructure(safeArea, definition);
            if (locationId == "36")
            {
                BuildShip("EternalShadowsCovenantTransport3601", TransportPath, new Vector2(1320f, 1980f));
                BuildShip("EternalShadowsAidTender3601", TenderPath, new Vector2(1120f, 1680f));
                BuildShip("EternalShadowsReclaimerCollector3601", ReclaimerCollectorPath, new Vector2(1040f, 1560f));
                BuildShip("EternalShadowsMainlineCarrier3602", MainlineCarrierPath, new Vector2(1160f, 1740f));
                BuildShip("AntNestCivicInputCarrier01", MainlineCarrierPath, new Vector2(1020f, 1530f));
                BuildShip("AntNestCivicInputCarrier02", MainlineCarrierPath, new Vector2(1020f, 1530f));
                BuildShip("AntNestCivicInputCarrier03", MainlineCarrierPath, new Vector2(1020f, 1530f));
                BuildShip("EternalShadowsPowerFuelTender3604", TenderPath, new Vector2(1040f, 1560f));
                BuildShip("EternalShadowsRitualInstallationRig3605", MainlineCarrierPath, new Vector2(1080f, 1600f));
                BuildShip("EternalShadowsCovenantGuardianT5001", CovenantGuardianPath, new Vector2(1780f, 2670f));
                BuildShip("EternalShadowsGuardianSupplyTender3606", TenderPath, new Vector2(1040f, 1560f));
                BuildShip("EternalShadowsBioarkTender3607", TenderPath, new Vector2(1040f, 1560f));
                BuildShip("EternalShadowsWPaymentCourier3603", WPaymentCourierPath, new Vector2(980f, 1480f));
            }
            else if (locationId == "142")
            {
                BuildShip("EternalShadowsCovenantTransport3601", TransportPath, new Vector2(1320f, 1980f));
                BuildShip("EternalShadowsVigilPatrol14201", PatrolPath, new Vector2(950f, 1425f));
                BuildShip("EternalShadowsAidTender3601", TenderPath, new Vector2(1120f, 1680f));
                BuildShip("AntNestCivicInputCarrier02", MainlineCarrierPath, new Vector2(1020f, 1530f));
            }
            else
            {
                BuildShip("EternalShadowsCovenantTransport3601", TransportPath, new Vector2(1320f, 1980f));
                BuildShip("EternalShadowsVigilPatrol14301", PatrolPath, new Vector2(950f, 1425f));
                BuildShip("EternalShadowsAidTender3601", TenderPath, new Vector2(1120f, 1680f));
                BuildShip("AntNestCivicInputCarrier03", MainlineCarrierPath, new Vector2(1020f, 1530f));
            }
            StartCoroutine(Poll());
        }

        private static StructureDefinition[] Definitions(string sector)
        {
            if (sector == "36") return new[]
            {
                new StructureDefinition { ObjectId="EternalShadowsCovenantHall", Title="ПАЛАТА СОВЕТА ЗАВЕТА",
                    SpritePath=HallPath, Position=new Vector2(-10500f,5500f), Size=new Vector2(3300f,3300f),
                    Mechanic="Координация пяти опор Союза, общий уровень тревоги и приоритет защиты путей.",
                    Lore="Здесь голоса пяти запретных традиций связывают одной клятвой: ни одно убежище не остаётся один на один с преследователями." },
                new StructureDefinition { ObjectId="EternalShadowsLivingHive", Title="ЖИЛОЙ УЛЕЙ НЕУГАСИМЫХ",
                    SpritePath=HivePath, Position=new Vector2(-5000f,-6500f), Size=new Vector2(3200f,2960f),
                    Mechanic="Жизнеобеспечение, места жителей и резерв убежища для эвакуированных.",
                    Lore="Неугасимыми называют тех, кто сохранил имя после изгнания. Шесть камер улья принимают семьи, архивы и раненых без различия школы." },
                new StructureDefinition { ObjectId="EternalShadowsMutualAidDock", Title="ДОК ВЗАИМОПОМОЩИ",
                    SpritePath=StationPath, Position=new Vector2(4500f,-7000f), Size=new Vector2(3000f,2850f),
                    Mechanic="Три сервисных места: ремонт, пополнение и диспетчеризация особого флота.",
                    Lore="Каждый корабль Союза оставляет здесь часть припасов для следующего экипажа. Так древний обычай убежищ стал флотским законом." },
                new StructureDefinition { ObjectId="AntNestCovenantFoodWorks", Title="СТОЛ ЗАВЕТА",
                    SpritePath=FoodPath, Position=new Vector2(-12000f,-5000f), Size=new Vector2(2800f,2640f),
                    Mechanic="Перерабатывает внешний углеродный питательный субстрат: 160 единиц пищи за двухчасовой цикл.",
                    Lore="Муравейник не притворяется, будто пища растёт из железа. Старый договор убежищ доставляет углеродный субстрат, а грибные камеры превращают его в общий стол." },
                new StructureDefinition { ObjectId="AntNestLastEmberTavern", Title="ТРАПЕЗНАЯ ПОСЛЕДНЕГО ОГНЯ",
                    SpritePath=TavernPath, Position=new Vector2(-9000f,-6500f), Size=new Vector2(2800f,2800f),
                    Mechanic="Герметичная общественная трапезная получает порции из гражданского резерва Муравейника.",
                    Lore="Последний Огонь скрыт под бронёй: его свет виден только через центральное стекло. Здесь изгнанники делят пищу прежде, чем называют школу и происхождение." },
                new StructureDefinition { ObjectId="AntNestCivicSustainmentDepot", Title="ГРАЖДАНСКИЙ РЕЗЕРВ",
                    SpritePath=DepotPath, Position=new Vector2(3500f,7000f), Size=new Vector2(3300f,3300f),
                    Mechanic="Раздельно хранит пищу, водяной лёд и аммиачное топливо; обеспечивает720 жителей.",
                    Lore="Три печати резерва нельзя открыть одним приказом: пища, вода и топливо принадлежат всему убежищу, а не отдельной школе." },
                new StructureDefinition { ObjectId="EternalShadowsBoneAnchorage", Title="КОСТЯНАЯ ЯКОРНАЯ",
                    SpritePath=SpaceportPath, Position=new Vector2(11500f,6500f), Size=new Vector2(3600f,3600f),
                    Mechanic="Восемь герметичных причалов базируют и диспетчеризируют союзный флот.",
                    Lore="Корабль получает право на причал не по богатству капитана, а по пользе всему убежищу. Свободное восьмое место всегда оставляют для спасательного возвращения." },
                new StructureDefinition { ObjectId="EternalShadowsPowerHeart", Title="СЕРДЦЕ ПОДЗЕМНОГО СВЕТА",
                    SpritePath=FuelPath, Position=new Vector2(11500f,-6500f), Size=new Vector2(2800f,2800f),
                    Mechanic="Вырабатывает900 единиц энергии в час при гражданском спросе640; резерв питает аварийные контуры.",
                    Lore="Союз прячет свет внутри брони: энергия должна согревать убежище, а не выдавать его охотникам." },
                new StructureDefinition { ObjectId="EternalShadowsInfirmary", Title="ЛАЗАРЕТ ТИХОЙ КРОВИ",
                    SpritePath=HivePath, Position=new Vector2(-4500f,7000f), Size=new Vector2(2600f,2400f),
                    Mechanic="Сорок лечебных мест; медицинская готовность и резерв для экипажей и жителей.",
                    Lore="В Лазарете не спрашивают, какая школа оставила рану. Первой клятвой лекаря остаётся сохранение имени и памяти пациента." },
                new StructureDefinition { ObjectId="EternalShadowsReclaimer", Title="КУЗНЯ СБРОШЕННОГО ПАНЦИРЯ",
                    SpritePath=ReclaimerPath, Position=new Vector2(12000f,2500f), Size=new Vector2(2900f,2900f),
                    Mechanic="Возвращает44 из48 единиц отходов в час в технический оборот; эффективность92%.",
                    Lore="В изгнании нет мусора: сломанная броня становится стеной, фильтры — субстратом, а старые кости — новым причалом." },
                new StructureDefinition { ObjectId="EternalShadowsCovenantKeelworks", Title="ВЕРФЬ РЁБЕР ЗАВЕТА",
                    SpritePath=CovenantKeelworksPath, Position=new Vector2(6500f,3500f), Size=new Vector2(3300f,3300f),
                    Mechanic="Формирует автономные заявки T5, принимает только физические партии и готовит закладку корпуса после всех допусков.",
                    Lore="Пустая колыбель верфи — знак терпения Союза: сначала рёбра, специалисты и энергия, и лишь затем корабль получает имя." },
                new StructureDefinition { ObjectId="EternalShadowsRitualBioark", Title="РИТУАЛЬНЫЙ БИОКОВЧЕГ «НЕРОЖДЁННЫЙ ХОР»",
                    SpritePath=RitualBioarkPath, Position=new Vector2(-14000f,0f), Size=new Vector2(3600f,3600f),
                    Mechanic="Выращивает конечную заранее зарегистрированную личность за 26 суток: физические W, жизненные запасы, два ритуальных узла, энергия Сердца, пять специалистов, жильё и лечебная койка.",
                    Lore="Биоковчег не создаёт души из пустоты. Совет Завета разрешает пробуждение только известного спящего отпечатка; имя становится жителем после роста, стабилизации, памяти, обучения и практики." },
            };
            bool north = sector == "142";
            return new[] { new StructureDefinition {
                ObjectId=north ? "EternalShadowsVigilOutpost142" : "EternalShadowsVigilOutpost143",
                Title=north ? "СЕВЕРНЫЙ ДОЗОР" : "ЮЖНЫЙ ДОЗОР", SpritePath=HallPath,
                Position=north ? new Vector2(14000f,2000f) : new Vector2(14000f,-2000f),
                Size=new Vector2(2600f,2600f),
                Mechanic="Сенсорная готовность, контроль подхода и привязка местного патруля.",
                Lore="Дозорные слушают пустоту через резонанс костяных рёбер. Их задача — заметить охотников раньше, чем те увидят свет Муравейника." },
                new StructureDefinition {
                    ObjectId=north ? "AntNestWaterCondenser142" : "AntNestAmmoniaWorks143",
                    Title=north ? "КОЛОДЕЦ БЕЗМОЛВНОГО ЛЬДА" : "СИФОН ЧЁРНОГО ДЫХАНИЯ",
                    SpritePath=north ? WaterPath : FuelPath,
                    Position=north ? new Vector2(-11000f,5000f) : new Vector2(-11000f,-5000f),
                    Size=new Vector2(2850f,2600f),
                    Mechanic=north ? "Конденсирует240 водяного льда за двухчасовой цикл:210 в резерв,30 на синтез топлива."
                        : "Каталитически производит15 единиц аммиачного топлива за двухчасовой цикл.",
                    Lore=north ? "Северный поток богат водородом и кислородом. Костяные лопасти собирают лёд, не выдавая позицию ярким теплом."
                        : "Никелевые катализаторы юга связывают доставленный водород с азотом. Так Союз не зависит от имперского клатратного топлива." } };
        }

        private void BuildStructure(RectTransform safeArea, StructureDefinition definition)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(definition.SpritePath);
            if (sprite == null) { Debug.LogError("[DLW Eternal Shadows] Missing sprite: " + definition.SpritePath); return; }
            RectTransform rect = new GameObject(definition.ObjectId, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image)).GetComponent<RectTransform>();
            rect.SetParent(worldRoot, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f,.5f);
            rect.anchoredPosition = definition.Position;
            rect.sizeDelta = definition.Size;
            Image image = rect.GetComponent<Image>(); image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
            rect.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, definition.Size * .37f);
            TMP_Text label = DLWObjectWindowUi.Label(rect, "StructureLabel", definition.Title, 17f,
                new Vector2(0f,-.075f), new Vector2(1f,0f));
            label.alignment = TextAlignmentOptions.Center; label.fontStyle = FontStyles.Bold;
            label.color = new Color(.68f,1f,.28f,1f);
            DLWNavigationTarget.Attach(rect, definition.Title, 2050f, definition.Mechanic);
            DLWObjectActionRuntime.CreateWorldAction(safeArea, () => rect, definition.Title,
                () => Open(definition), () => Near(rect) && !window.activeSelf &&
                    !(structureWindowMinimized && activeStructureId == definition.ObjectId), definition.Mechanic, "info",
                new DLWObjectActionRuntime.InformationCard { Title=definition.Title, IconKey="info",
                    SpritePath=definition.SpritePath, Description=definition.Lore });
            DLWObjectActionRuntime.CreateRestoreAction(safeArea, () => rect, definition.Title,
                RestoreStructureWindow, () => structureWindowMinimized &&
                    activeStructureId == definition.ObjectId && Near(rect));
        }

        private void BuildShip(string objectId, string spritePath, Vector2 size)
        {
            if (FindShipVisual(objectId) != null) return;
            Sprite sprite = global::DownloadedResources.Load<Sprite>(spritePath);
            if (sprite == null) { Debug.LogError("[DLW Eternal Shadows] Missing ship sprite: " + spritePath); return; }
            RectTransform rect = new GameObject(objectId, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image)).GetComponent<RectTransform>();
            rect.SetParent(worldRoot, false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f,.5f);
            rect.sizeDelta = size;
            Image image = rect.GetComponent<Image>(); image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
            TMP_Text caption = DLWObjectWindowUi.Label(rect, "LiveShipStatus", "", 16f,
                new Vector2(-.25f,-.09f), new Vector2(1.25f,-.02f));
            caption.alignment = TextAlignmentOptions.Center; caption.fontStyle = FontStyles.Bold;
            caption.color = new Color(.68f,1f,.28f,1f);
            rect.gameObject.SetActive(false);
            ships.Add(new ShipVisual { ObjectId=objectId, Rect=rect, Caption=caption });
            // Cull graphics only; server visibility, movement and the root stay authoritative.
            DLWWorldVisualCulling.Register(rect, worldRoot);
        }

        // Expansion hulls are persistent server entities, so their object IDs—not a local
        // blueprint count—own their visuals. This lets a completed hull appear without a scene edit.
        private ShipVisual FindShipVisual(string objectId)
        {
            if (string.IsNullOrWhiteSpace(objectId)) return null;
            return ships.Find(value => value != null && value.ObjectId == objectId);
        }

        private void EnsureDynamicShipVisuals(ShipState[] online)
        {
            if (online == null) return;
            foreach (ShipState state in online)
            {
                if (state == null || string.IsNullOrWhiteSpace(state.objectId) || FindShipVisual(state.objectId) != null)
                    continue;
                ShipPresentation(state, out string spritePath, out Vector2 size);
                BuildShip(state.objectId, spritePath, size);
            }
        }

        private static void ShipPresentation(ShipState state, out string spritePath, out Vector2 size)
        {
            // role is authoritative for operations; shipClass keeps older/newer state compatible.
            if (state.role == "route_patrol" || state.shipClass == "shadow_stinger")
            {
                spritePath = PatrolPath; size = new Vector2(950f, 1425f); return;
            }
            if (state.role == "tungsten_miner" || state.shipClass == "bonegnawer")
            {
                spritePath = MinerPath; size = new Vector2(1050f, 1575f); return;
            }
            if (state.role == "sealed_transport" || state.shipClass == "ossuary_caravan")
            {
                spritePath = TransportPath; size = new Vector2(1320f, 1980f); return;
            }
            if (state.role == "repair_and_supply" || state.shipClass == "sinew_weaver")
            {
                spritePath = TenderPath; size = new Vector2(1120f, 1680f); return;
            }
            if (state.role == "nutrient_freighter" || state.role == "water_hauler" ||
                state.role == "propellant_tender")
            {
                spritePath = SustainmentCollectorPath; size = new Vector2(980f, 1470f); return;
            }
            if (state.shipClass == "covenant_guardian")
            {
                spritePath = CovenantGuardianPath; size = new Vector2(1780f, 2670f); return;
            }
            if (state.shipClass == "unextinguished_refuge_ark")
            {
                spritePath = ArkPath; size = new Vector2(2500f, 3750f); return;
            }
            spritePath = MainlineCarrierPath;
            size = new Vector2(1020f, 1530f);
        }

        private void BuildWindow(RectTransform safeArea)
        {
            RectTransform frame = DLWObjectWindowUi.Frame(safeArea, "EternalShadowsStructureWindow",
                "СОЮЗ ВЕЧНЫХ ТЕНЕЙ", CloseStructureWindow, MinimizeStructureWindow);
            window = frame.gameObject;
            windowTitle = frame.Find("Title").GetComponent<TMP_Text>();
            var content = new GameObject("StructureContent", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(frame, false);
            DLWMarketUi.SetAnchors(content, new Vector2(.035f,.22f), new Vector2(.965f,.865f));
            windowBody = DLWObjectWindowUi.ScrollText(content, "StructureBody", 21f);
            civicNotice = DLWObjectWindowUi.Label(frame, "CivicNotice", "", 19f,
                new Vector2(.05f,.14f), new Vector2(.95f,.21f));
            civicNotice.alignment = TextAlignmentOptions.Center;
            civicAction = DLWObjectWindowUi.Button(frame, "CivicAction", "", RunCivicAction,
                new Vector2(.24f,.045f), new Vector2(.76f,.13f));
            donationItemAction = DLWObjectWindowUi.Button(frame, "DonationItem", "", CycleDonationItem,
                new Vector2(.055f,.045f), new Vector2(.30f,.13f));
            donationAmountInput = CreateDonationAmountInput(frame);
            civicNotice.gameObject.SetActive(false);
            civicAction.gameObject.SetActive(false);
            donationItemAction.gameObject.SetActive(false);
            donationAmountInput.gameObject.SetActive(false);
            window.SetActive(false);
        }

        private void CloseStructureWindow()
        {
            structureWindowMinimized = false;
            activeStructureId = null;
            window.SetActive(false);
        }

        private void MinimizeStructureWindow()
        {
            structureWindowMinimized = true;
            window.SetActive(false);
        }

        private void RestoreStructureWindow()
        {
            if (!structureWindowMinimized) return;
            structureWindowMinimized = false;
            window.SetActive(true);
            window.transform.SetAsLastSibling();
        }

        private void Open(StructureDefinition definition)
        {
            structureWindowMinimized = false;
            activeStructureId = definition.ObjectId;
            windowTitle.text = definition.Title;
            windowBody.text = "МЕХАНИКА\n" + definition.Mechanic + "\n\nЛОР\n" + definition.Lore +
                "\n\nСОСТОЯНИЕ\nОбъект принадлежит Союзу Вечных Теней и существует в авторитетном состоянии общего мира.";
            bool tavern = activeStructureId == "AntNestLastEmberTavern";
            bool residence = activeStructureId == "EternalShadowsLivingHive";
            bool factory = IsDonationFactory(activeStructureId);
            civicAction.gameObject.SetActive(tavern || residence || factory);
            donationItemAction.gameObject.SetActive(factory);
            donationAmountInput.gameObject.SetActive(factory);
            civicNotice.gameObject.SetActive(tavern || residence || factory);
            donationItemId = factory ? DonationItems(activeStructureId)[0] : null;
            civicNotice.text = tavern ? "Общая трапеза: −1 пища из резерва, +30 к потребности активного персонажа."
                : residence ? "Вместимость улья: 1200 мест. Назначение хранится на сервере."
                : factory ? DonationDescription(activeStructureId) : "";
            civicAction.interactable = true;
            SetDonationItemLabel();
            SetCivicActionLayout(factory);
            SetCivicLabel(tavern ? "ПОЛУЧИТЬ ОБЩУЮ ТРАПЕЗУ" : residence ? "ПОСЕЛИТЬ АКТИВНОГО ПЕРСОНАЖА" : "ПЕРЕДАТЬ В ФАБРИКУ");
            if (factory) RestoreDonationControls();
            window.SetActive(true); window.transform.SetAsLastSibling();
        }

        private void RunCivicAction()
        {
            if (civicAction == null || !civicAction.interactable) return;
            if (IsDonationFactory(activeStructureId))
            {
                StartCoroutine(SendDonation());
                return;
            }
            string operation = activeStructureId == "AntNestLastEmberTavern" ? "meal" :
                activeStructureId == "EternalShadowsLivingHive" ? "residence" : "";
            if (!string.IsNullOrEmpty(operation)) StartCoroutine(SendCivicAction(operation));
        }

        private IEnumerator SendDonation()
        {
            if (donationInFlight || (retryDonation != null && retryDonation.objectId != activeStructureId))
                yield break;
            DonationRequest payload = retryDonation;
            if (payload == null)
            {
                if (donationAmountInput == null || !int.TryParse(donationAmountInput.text, out int amount) || amount <= 0)
                {
                    SetDonationNotice("УКАЖИТЕ ЦЕЛОЕ КОЛИЧЕСТВО БОЛЬШЕ НУЛЯ.", false);
                    yield break;
                }
                payload = new DonationRequest
                {
                    connectionId = DLWOnlineWorldRuntime.CurrentConnectionId,
                    transactionId = Guid.NewGuid().ToString("N"),
                    objectId = activeStructureId,
                    itemId = donationItemId,
                    amount = amount
                };
            }
            if (!IsAllowedDonation(payload.objectId, payload.itemId))
            {
                retryDonation = null;
                SetDonationNotice("ЭТОТ РЕСУРС НЕ ПРИНИМАЕТСЯ ДАННОЙ ФАБРИКОЙ.", false);
                yield break;
            }
            donationInFlight = true;
            RestoreDonationControls();
            SetCivicLabel(retryDonation == null ? "ПЕРЕДАЧА..." : "ПОВТОРНАЯ ОТПРАВКА...");
            string token = ProfileService.GetCurrentSessionToken();
            using var request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                "/dynasty/world/ant-nest/sustainment/donate"), "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            ProfileService.ApplySessionAuthorization(request, token);
            BackendEndpoints.ApplyClientVersionHeaders(request);
            request.timeout = 10;
            yield return request.SendWebRequest();
            DonationResponse response = null;
            try { response = JsonUtility.FromJson<DonationResponse>(request.downloadHandler.text); }
            catch (ArgumentException) { }
            donationInFlight = false;
            bool sameWindow = activeStructureId == payload.objectId;
            if (response != null && response.success)
            {
                if (response.capsuleCargo != null) DLWOnlineCapsuleCargoRuntime.Apply(response.capsuleCargo);
                retryDonation = null;
                if (sameWindow)
                {
                    donationAmountInput.text = string.Empty;
                    SetDonationNotice("ПРИНЯТО: " + ItemLabel(response.itemId) + " ×" + response.amount +
                        " · ЗАПАС ФАБРИКИ " + response.factoryStock + ".", true);
                }
            }
            else if (response != null && request.responseCode >= 400 && request.responseCode < 500)
            {
                retryDonation = null;
                if (sameWindow) SetDonationNotice(DonationError(response.error), false);
            }
            else
            {
                retryDonation = payload;
            }
            if (IsDonationFactory(activeStructureId)) RestoreDonationControls();
        }

        private void RestoreDonationControls()
        {
            bool pending = retryDonation != null;
            bool sameFactory = pending && retryDonation.objectId == activeStructureId;
            civicAction.interactable = !donationInFlight && (!pending || sameFactory);
            donationItemAction.interactable = donationAmountInput.interactable = !donationInFlight && !pending;
            if (sameFactory)
            {
                donationItemId = retryDonation.itemId;
                donationAmountInput.text = retryDonation.amount.ToString();
                SetDonationItemLabel();
                SetDonationNotice("ПОВТОРИТЕ ПЕРЕДАЧУ. НОМЕР ОПЕРАЦИИ СОХРАНЁН.", false);
            }
            else if (pending)
                SetDonationNotice("ЗАВЕРШИТЕ ПРЕДЫДУЩЕЕ ПОЖЕРТВОВАНИЕ НА ЕГО ЗАВОДЕ.", false);
            SetCivicLabel(donationInFlight ? "ПЕРЕДАЧА..." : pending ? "ПОВТОРИТЬ ОТПРАВКУ" : "ПЕРЕДАТЬ В ФАБРИКУ");
        }

        private IEnumerator SendCivicAction(string operation)
        {
            civicAction.interactable = false;
            SetCivicLabel("СИНХРОНИЗАЦИЯ...");
            var payload = new CivicRequest { token=ProfileService.GetCurrentSessionToken(),
                connectionId=DLWOnlineWorldRuntime.CurrentConnectionId, transactionId=Guid.NewGuid().ToString("N") };
            using var request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                "/dynasty/world/ant-nest/sustainment/" + operation), "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            ProfileService.ApplySessionAuthorization(request, payload.token);
            BackendEndpoints.ApplyClientVersionHeaders(request);
            request.timeout = 10;
            yield return request.SendWebRequest();
            CivicResponse response = null;
            try { response = JsonUtility.FromJson<CivicResponse>(request.downloadHandler.text); }
            catch (ArgumentException) { }
            bool success = response != null && response.success;
            civicNotice.color = success ? new Color(.42f,1f,.55f,1f) : new Color(1f,.38f,.3f,1f);
            if (success && operation == "meal")
                civicNotice.text = response.characterName + ": питание " + response.food + "/100 · в резерве " + response.depotFood + " пищи.";
            else if (success)
                civicNotice.text = response.characterName + " поселяется в Улье Неугасимых · " + response.occupied + "/" + response.capacity + ".";
            else civicNotice.text = CivicError(response != null ? response.error : request.error);
            civicAction.interactable = true;
            SetCivicLabel(operation == "meal" ? "ПОЛУЧИТЬ ОБЩУЮ ТРАПЕЗУ" : "ПОСЕЛИТЬ АКТИВНОГО ПЕРСОНАЖА");
        }

        private void SetCivicLabel(string value)
        {
            TMP_Text label = civicAction != null ? civicAction.GetComponentInChildren<TMP_Text>() : null;
            if (label != null) label.text = value;
        }

        private static TMP_InputField CreateDonationAmountInput(RectTransform parent)
        {
            Image background = new GameObject("DonationAmount", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image), typeof(TMP_InputField)).GetComponent<Image>();
            background.transform.SetParent(parent, false);
            RectTransform rect = background.rectTransform;
            rect.anchorMin = new Vector2(.32f, .045f);
            rect.anchorMax = new Vector2(.60f, .13f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            background.color = new Color(.025f, .085f, .075f, 1f);
            DLWPhoneHudStyle.GlassPanel(background, 16f);
            TMP_InputField input = background.GetComponent<TMP_InputField>();
            input.targetGraphic = background;
            input.contentType = TMP_InputField.ContentType.IntegerNumber;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.characterLimit = 9;
            input.caretColor = new Color(.84f, 1f, .76f, 1f);
            TMP_Text text = CreateDonationText(background.transform, "Text", "");
            TMP_Text placeholder = CreateDonationText(background.transform, "Placeholder", "КОЛИЧЕСТВО");
            placeholder.color = new Color(.72f, .86f, .72f, .48f);
            input.textViewport = rect;
            input.textComponent = text;
            input.placeholder = placeholder;
            return input;
        }

        private static TMP_Text CreateDonationText(Transform parent, string name, string value)
        {
            TMP_Text text = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            text.transform.SetParent(parent, false);
            MainLobbyButtonStyle.ApplyFont(text);
            text.text = value;
            text.fontSize = 22f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(.9f, 1f, .86f, 1f);
            text.raycastTarget = false;
            RectTransform rect = text.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(10f, 3f);
            rect.offsetMax = new Vector2(-10f, -3f);
            return text;
        }

        private void SetCivicActionLayout(bool donation)
        {
            if (civicAction == null) return;
            RectTransform rect = civicAction.transform as RectTransform;
            rect.anchorMin = donation ? new Vector2(.62f, .045f) : new Vector2(.24f, .045f);
            rect.anchorMax = donation ? new Vector2(.945f, .13f) : new Vector2(.76f, .13f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private void CycleDonationItem()
        {
            if (donationInFlight || retryDonation != null) return;
            string[] items = DonationItems(activeStructureId);
            if (items.Length < 2) return;
            int index = Array.IndexOf(items, donationItemId);
            donationItemId = items[(index + 1 + items.Length) % items.Length];
            SetDonationItemLabel();
        }

        private void SetDonationItemLabel()
        {
            TMP_Text label = donationItemAction != null ? donationItemAction.GetComponentInChildren<TMP_Text>() : null;
            if (label != null) label.text = ItemLabel(donationItemId);
        }

        private void SetDonationNotice(string value, bool success)
        {
            if (civicNotice == null) return;
            civicNotice.text = value;
            civicNotice.color = success ? new Color(.42f, 1f, .55f, 1f) : new Color(1f, .38f, .3f, 1f);
        }

        private static bool IsDonationFactory(string objectId) => DonationItems(objectId).Length > 0;

        private static bool IsAllowedDonation(string objectId, string itemId) =>
            Array.IndexOf(DonationItems(objectId), itemId) >= 0;

        private static string[] DonationItems(string objectId)
        {
            switch (objectId)
            {
                case "AntNestCovenantFoodWorks": return new[] { "carbonaceous_rock", "food" };
                case "AntNestWaterCondenser142": return new[] { "ammonia_propellant", "water_ice" };
                case "AntNestAmmoniaWorks143": return new[] { "water_ice", "ammonia_cryo_ice", "ammonia_propellant" };
                default: return Array.Empty<string>();
            }
        }

        private static string DonationDescription(string objectId)
        {
            switch (objectId)
            {
                case "AntNestCovenantFoodWorks": return "ПРИНИМАЕТ: УГЛЕРОДИСТАЯ ПОРОДА · ВЫПУСК: ПИЩА. ВКЛАДЫ ХРАНЯТСЯ В ФИЗИЧЕСКОМ УЧЁТЕ ФАБРИКИ.";
                case "AntNestWaterCondenser142": return "ПРИНИМАЕТ: АММИАЧНОЕ ТОПЛИВО · ВЫПУСК: ВОДЯНОЙ ЛЁД. ВКЛАДЫ ХРАНЯТСЯ В ФИЗИЧЕСКОМ УЧЁТЕ ФАБРИКИ.";
                case "AntNestAmmoniaWorks143": return "ПРИНИМАЕТ: ВОДЯНОЙ ЛЁД И КРИО-ЛЁД · ВЫПУСК: АММИАЧНОЕ ТОПЛИВО. ВКЛАДЫ ХРАНЯТСЯ В ФИЗИЧЕСКОМ УЧЁТЕ ФАБРИКИ.";
                default: return string.Empty;
            }
        }

        private static string ItemLabel(string itemId)
        {
            switch (itemId)
            {
                case "carbonaceous_rock": return "УГЛЕРОДИСТАЯ ПОРОДА";
                case "food": return "ПИЩА";
                case "water_ice": return "ВОДЯНОЙ ЛЁД";
                case "ammonia_cryo_ice": return "АММИАЧНЫЙ КРИО-ЛЁД";
                case "ammonia_propellant": return "АММИАЧНОЕ ТОПЛИВО";
                default: return "РЕСУРС";
            }
        }

        private static string DonationError(string error)
        {
            switch (error)
            {
                case "ant-nest-presence-required": return "ПОДЛЕТИТЕ БЛИЖЕ К ФАБРИКЕ И ПОВТОРИТЕ.";
                case "ant-nest-donation-insufficient-cargo": return "В КАПСУЛЕ НЕДОСТАТОЧНО ВЫБРАННОГО РЕСУРСА.";
                case "ant-nest-donation-storage-full": return "ФИЗИЧЕСКИЙ СКЛАД ЭТОГО РЕСУРСА ПОЛОН.";
                case "transaction-identity-conflict": return "НОМЕР ОПЕРАЦИИ НЕ СОВПАДАЕТ С ЕЁ СОСТАВОМ. СОЗДАЙТЕ НОВЫЙ ВКЛАД.";
                default: return "СЕРВЕР НЕ ПОДТВЕРДИЛ ПЕРЕДАЧУ.";
            }
        }

        private static string CivicError(string error)
        {
            switch (error)
            {
                case "character-need-full": return "Персонаж не голоден.";
                case "ant-nest-food-empty": return "В гражданском резерве закончилась пища.";
                case "ant-nest-residence-full": return "В жилом улье нет свободных мест.";
                case "ant-nest-presence-required": return "Подлетите ближе и повторите действие.";
                case "active-character-required": return "Не найден активный персонаж.";
                default: return "Серверная операция не подтверждена.";
            }
        }

        private bool Near(RectTransform target)
        {
            DLWPlayerCapsuleController capsule = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            RectTransform player = capsule != null ? capsule.transform as RectTransform : null;
            return player != null && target != null && Vector2.Distance(player.anchoredPosition,target.anchoredPosition) <= 2050f;
        }

        private IEnumerator Poll()
        {
            while (this != null)
            {
                string token = ProfileService.GetCurrentSessionToken();
                if (!string.IsNullOrWhiteSpace(token)) yield return Load(token);
                yield return new WaitForSecondsRealtime(5f);
            }
        }

        private IEnumerator Load(string token)
        {
            string url = BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                Endpoint + "?locationId=" + UnityWebRequest.EscapeURL(locationId));
            using (UnityWebRequest request = UnityWebRequest.Get(url))
            {
                pendingRequest = request; BackendEndpoints.ApplyClientVersionHeaders(request);
                ProfileService.ApplySessionAuthorization(request,token); request.timeout=12;
                yield return request.SendWebRequest(); pendingRequest=null;
                if (BackendEndpoints.RequestFailed(request)) yield break;
                Response response = null;
                try { response = JsonUtility.FromJson<Response>(request.downloadHandler.text); }
                catch (ArgumentException) { }
                if (response == null || !response.success) yield break;
                ApplyShips(response.ships);
            }
        }

        private void ApplyShips(ShipState[] online)
        {
            EnsureDynamicShipVisuals(online);
            foreach (ShipVisual visual in ships)
            {
                ShipState state = online == null ? null : Array.Find(online, value => value != null && value.objectId == visual.ObjectId);
                visual.State = state;
                bool shown = state != null && state.visible && state.locationId == locationId;
                visual.Rect.gameObject.SetActive(shown);
                if (!shown) continue;
                visual.Rect.anchoredPosition = new Vector2(state.x,state.y);
                visual.Rect.localRotation = Quaternion.Euler(0f,0f,state.angle);
                visual.Rect.SetAsLastSibling();
                if (visual.Caption != null) visual.Caption.text = ShipTitle(state) + " · " + FleetStage(state.stage) +
                    (state.status != state.stage ? " · " + FleetStatus(state.status) : "") + FleetIntegrity(state) + FleetCargo(state) +
                    (state.supportCharges > 0 ? " · КОМПЛЕКТЫ " + state.supportCharges : "");
            }
        }

        private static string ShipTitle(ShipState state)
        {
            if (!string.IsNullOrWhiteSpace(state.title)) return state.title;
            switch (state.shipClass)
            {
                case "shadow_stinger": return "ЖАЛО ТЕНИ";
                case "bonegnawer": return "КОСТЕГРЫЗ";
                case "ossuary_caravan": return "КОСТЯНОЙ КАРАВАН";
                case "sinew_weaver": return "ТКАЧ ЖИЛ";
                case "covenant_guardian": return "СТРАЖ ЗАВЕТА";
                case "unextinguished_refuge_ark": return "КОВЧЕГ НЕУГАСИМЫХ";
                default: return "КОРАБЛЬ СОЮЗА";
            }
        }

        private static string FleetCargo(ShipState state)
        {
            if (state.cargoAmount <= 0) return "";
            switch (state.cargoResourceId)
            {
                case "tungsten_ore": return " · ГРУЗ " + state.cargoAmount + " W";
                case "metal_ore": return " · РУДА " + state.cargoAmount;
                case "mineral_regolith": return " · РЕГОЛИТ " + state.cargoAmount;
                default: return " · ГРУЗ " + state.cargoResourceId + " ×" + state.cargoAmount;
            }
        }

        private static string FleetIntegrity(ShipState state)
        {
            string generation = state.generation > 0 ? " · G" + state.generation : "";
            string hull = state.maximumHull > 0 ? " · КОРПУС " + state.hull + "/" + state.maximumHull : "";
            string energy = state.operationalEnergyCapacity > 0 ?
                " · ЭНЕРГИЯ " + state.operationalEnergyUnits + "/" + state.operationalEnergyCapacity : "";
            string condition = state.condition > 0 ? " · ИЗНОС " + state.condition + "%" : "";
            return generation + hull + energy + condition;
        }

        private static string FleetStage(string value)
        {
            switch (value)
            {
                case "local_patrol": return "ПАТРУЛЬ";
                case "sector_transit": return "МЕЖСЕКТОРНЫЙ РЕЙС";
                case "service_dock": return "ОБСЛУЖИВАНИЕ";
                case "docked_reclaimer": return "У КУЗНИ";
                case "outbound_to_storage": return "ЗА ВОЛЬФРАМОМ";
                case "loading_payment": return "ПОГРУЗКА ОПЛАТЫ";
                case "returning_payment_to_storage": return "ВОЗВРАТ ОПЛАТЫ";
                case "unloading_payment": return "ВОЗВРАТ W НА СКЛАД";
                case "returning_empty_to_reclaimer": return "ПУСТОЙ ВОЗВРАТ";
                case "outbound_to_station": return "К СТАНЦИИ";
                case "loading_station": return "ПОГРУЗКА";
                case "returning_to_reclaimer": return "ВОЗВРАЩЕНИЕ";
                case "unloading_reclaimer": return "РАЗГРУЗКА";
                case "recovery_payment_queued": return "АВАРИЙНАЯ ОПЛАТА";
                case "recovery_payment_to_storage": return "К СКЛАДУ W";
                case "recovery_payment_loading": return "ПОГРУЗКА W";
                case "recovery_payment_to_station": return "ОПЛАТА В ПУТИ";
                case "recovery_payment_unloading": return "ПЕРЕДАЧА W";
                case "awaiting_recovery_payment_settlement": return "РАСЧЁТ ЗА РЕЗЕРВ";
                case "deployment_to_station": return "СО СТАПЕЛЯ К СТАНЦИИ";
                case "destroyed": return "УНИЧТОЖЕН";
                default: return "В РАБОТЕ";
            }
        }

        private static string FleetStatus(string value)
        {
            switch (value)
            {
                case "commissioned_docked": return "У ВЕРФИ";
                case "stationed": return "НА ПОЗИЦИИ";
                case "deployment_in_transit": return "В ПЕРЕБРОСКЕ";
                case "demobilized_reserve": return "В РЕЗЕРВЕ";
                case "operational": return "ГОТОВ";
                case "awaiting_payment_storage_capacity": return "ОЖИДАЕТ МЕСТО ДЛЯ W";
                case "blocked_recovery_payment_crew_missing": return "НЕТ ЭКИПАЖА ДЛЯ РЕЗЕРВА";
                case "blocked_recovery_payment_needs": return "НЕТ СНАБЖЕНИЯ ЭКИПАЖА";
                case "blocked_recovery_payment_strategic_reserve": return "НЕПРИКОСНОВЕННЫЙ ЗАПАС W";
                case "blocked_utility_service_required": return "НУЖНО ОБСЛУЖИВАНИЕ";
                case "blocked_crew_medical": return "ЭКИПАЖ В МЕДИЦИНСКОМ ВОССТАНОВЛЕНИИ";
                case "awaiting_utility_service_inputs": return "ОЖИДАЕТ РЕМКОМПЛЕКТЫ";
                case "undergoing_utility_service": return "ОБСЛУЖИВАЕТСЯ";
                case "destroyed": return "ПОТЕРЯН · ЖДЁТ РАССЛЕДОВАНИЯ";
                default: return string.IsNullOrWhiteSpace(value) ? "В РАБОТЕ" : value.ToUpperInvariant();
            }
        }

        private void Update()
        {
            foreach (ShipVisual visual in ships)
                if (visual.Rect != null && visual.Rect.gameObject.activeSelf && visual.State != null)
                    visual.Rect.anchoredPosition += new Vector2(visual.State.velocityX,visual.State.velocityY) * Time.unscaledDeltaTime;
        }

        private void OnDestroy()
        {
            if (pendingRequest != null) pendingRequest.Abort();
            StopAllCoroutines();
        }
    }
}

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWAntNestStrategicStorageRuntime : MonoBehaviour
    {
        [Serializable]
        private sealed class StorageState
        {
            public string status;
            public string resourceId;
            public string resourceSymbol;
            public string resourceTitle;
            public long amount;
            public long capacity;
            public int extractionCycleSeconds;
            public int extractionYield;
            public long nextCycleUnix;
            public long totalExtracted;
        }

        [Serializable]
        private sealed class Response
        {
            public bool success;
            public string error;
            public StorageState storage;
        }

        private const string ObjectId = "AntNestStrategicStorage";
        private const string ResourcePath = "DynastyLegacy/dlw_ant_nest_strategic_storage_v1";
        private const string Endpoint = "/dynasty/world/ant-nest/strategic-storage/state";
        private static readonly Vector2 Position = new Vector2(8500f, 0f);
        private static readonly Vector2 Size = new Vector2(4200f, 4200f);

        private RectTransform worldRoot;
        private RectTransform station;
        private GameObject window;
        private TMP_Text body;
        private TMP_Text status;
        private TMP_Text liveLabel;
        private UnityWebRequest pendingRequest;
        private bool opened;
        private bool minimized;

        internal static void Create(RectTransform worldRoot, RectTransform safeArea)
        {
            if (worldRoot == null || safeArea == null || worldRoot.Find(ObjectId) != null) return;
            Sprite sprite = global::DownloadedResources.Load<Sprite>(ResourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DLW Ant Nest] Missing strategic storage sprite: " + ResourcePath);
                return;
            }

            RectTransform station = new GameObject(ObjectId, typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            station.SetParent(worldRoot, false);
            station.anchorMin = station.anchorMax = station.pivot = new Vector2(.5f, .5f);
            station.anchoredPosition = Position;
            station.sizeDelta = Size;
            station.localRotation = Quaternion.identity;
            station.SetSiblingIndex(Mathf.Min(2, worldRoot.childCount - 1));
            Image image = station.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;

            TMP_Text label = DLWObjectWindowUi.Label(station, "StationLabel",
                "ЦЕНТРАЛЬНОЕ ХРАНИЛИЩЕ МУРАВЕЙНИКА", 18f,
                new Vector2(0f, -.075f), new Vector2(1f, 0f));
            label.alignment = TextAlignmentOptions.Center;
            label.fontStyle = FontStyles.Bold;
            label.color = new Color(.68f, 1f, .28f, 1f);
            TMP_Text liveLabel = DLWObjectWindowUi.Label(station, "LiveStorageLabel",
                "LIVE · W: СИНХРОНИЗАЦИЯ...", 18f, new Vector2(0f,-.15f), new Vector2(1f,-.085f));
            liveLabel.alignment = TextAlignmentOptions.Center;
            liveLabel.fontStyle = FontStyles.Bold;
            liveLabel.color = new Color(.35f,1f,.55f,1f);
            station.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, Size * .34f);
            DLWNavigationTarget.Attach(station, "ЦЕНТРАЛЬНОЕ ХРАНИЛИЩЕ МУРАВЕЙНИКА", 2450f,
                "Защищённый накопитель стратегического вольфрама. Добыча и объём принадлежат серверному миру.");

            var runtime = station.gameObject.AddComponent<DLWAntNestStrategicStorageRuntime>();
            runtime.worldRoot = worldRoot;
            runtime.station = station;
            runtime.liveLabel = liveLabel;
            runtime.BuildWindow(safeArea);
        }

        private void BuildWindow(RectTransform safeArea)
        {
            DLWObjectActionRuntime.CreateWorldAction(safeArea, () => station,
                "ЦЕНТРАЛЬНОЕ ХРАНИЛИЩЕ", Open, () => !opened && Near(),
                "Стратегический запас вольфрама Муравейника накапливается автоматически по серверному времени.",
                "activity", new DLWObjectActionRuntime.InformationCard
                {
                    Title = "СТРАТЕГИЧЕСКИЙ РЕСУРС", IconKey = "info",
                    SpritePath = ResourcePath,
                    Description = "Вольфрамовая руда W. Фракционная монополия Муравейника; независима от склада Вольного Меридиана."
                });
            RectTransform frame = DLWObjectWindowUi.Frame(safeArea, "AntNestStrategicStorageWindow",
                "ЦЕНТРАЛЬНОЕ ХРАНИЛИЩЕ МУРАВЕЙНИКА", Close, Minimize);
            window = frame.gameObject;
            status = DLWObjectWindowUi.Label(frame, "StorageStatus", "ОЖИДАНИЕ СЕРВЕРА", 22f,
                new Vector2(.05f, .80f), new Vector2(.95f, .90f));
            status.alignment = TextAlignmentOptions.Center;
            status.fontStyle = FontStyles.Bold;
            status.color = new Color(.68f, 1f, .28f, 1f);
            body = DLWObjectWindowUi.ScrollText(frame, "StorageBody", 22f);
            body.text = "Серверное состояние стратегического хранилища ещё не получено.";
            DLWObjectActionRuntime.CreateRestoreAction(safeArea, () => station,
                "ЦЕНТРАЛЬНОЕ ХРАНИЛИЩЕ", Restore,
                () => opened && minimized && Near(), "Развернуть состояние стратегического запаса.");
            window.SetActive(false);
            StartCoroutine(Poll());
        }

        private IEnumerator Poll()
        {
            while (this != null)
            {
                Load();
                yield return new WaitForSecondsRealtime(5f);
            }
        }

        private bool Near()
        {
            DLWPlayerCapsuleController capsule = worldRoot != null
                ? worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true) : null;
            RectTransform player = capsule != null ? capsule.transform as RectTransform : null;
            return player != null && station != null &&
                Vector2.Distance(player.anchoredPosition, station.anchoredPosition) <= 2450f;
        }

        private void Open()
        {
            if (!Near()) return;
            opened = true;
            minimized = false;
            window.SetActive(true);
            window.transform.SetAsLastSibling();
            Load();
        }

        private void Close()
        {
            opened = minimized = false;
            window.SetActive(false);
            CancelRequest();
        }

        private void Minimize()
        {
            if (!opened) return;
            minimized = true;
            window.SetActive(false);
        }

        private void Restore()
        {
            if (!opened || !Near()) return;
            minimized = false;
            window.SetActive(true);
            window.transform.SetAsLastSibling();
            Load();
        }

        private void Load()
        {
            if (pendingRequest != null) return;
            string token = ProfileService.GetCurrentSessionToken();
            if (string.IsNullOrWhiteSpace(token))
            {
                status.text = "НЕТ АКТИВНОЙ СЕССИИ";
                return;
            }
            StartCoroutine(LoadState(token));
        }

        private IEnumerator LoadState(string token)
        {
            using (var request = UnityWebRequest.Get(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, Endpoint)))
            {
                pendingRequest = request;
                BackendEndpoints.ApplyClientVersionHeaders(request);
                ProfileService.ApplySessionAuthorization(request, token);
                request.timeout = 12;
                yield return request.SendWebRequest();
                pendingRequest = null;
                if (!opened || token != ProfileService.GetCurrentSessionToken()) yield break;
                Response response = null;
                if (!BackendEndpoints.RequestFailed(request))
                {
                    try { response = JsonUtility.FromJson<Response>(request.downloadHandler.text); }
                    catch (ArgumentException) { }
                }
                Apply(response);
            }
        }

        private void Apply(Response response)
        {
            StorageState value = response != null && response.success ? response.storage : null;
            if (value == null)
            {
                status.text = "СЕРВЕРНОЕ СОСТОЯНИЕ НЕДОСТУПНО";
                body.text = "Ошибка: " + (response?.error ?? "нет ответа") +
                    "\n\nЛокальный клиент не создаёт ресурс и не подменяет серверный запас.";
                return;
            }
            if (liveLabel != null)
                liveLabel.text = "LIVE · W " + value.amount.ToString("N0") + " / " + value.capacity.ToString("N0") +
                    " · +2 ЗА РАЗГРУЗОЧНЫЙ ЦИКЛ";
            status.text = value.status == "full" ? "ХРАНИЛИЩЕ ЗАПОЛНЕНО" : "ПРИЁМ РЕЙСОВ АКТИВЕН";
            float percent = value.capacity > 0 ? value.amount * 100f / value.capacity : 0f;
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            long remaining = Math.Max(0, value.nextCycleUnix - now);
            body.text = "СТРАТЕГИЧЕСКИЙ РЕСУРС\n" + value.resourceTitle + " (" +
                value.resourceSymbol + ")\n\nЗАПАС\n" + value.amount.ToString("N0") + " / " +
                value.capacity.ToString("N0") + " · " + percent.ToString("0.00") + "%\n\n" +
                "ИСТОЧНИКИ\nСеверный и Южный «Клыки Глубины» в секторах 142 и 143. " +
                "Вольфрам поступает только после завершённого рейса корабля-добытчика.\n\n" +
                "СЛЕДУЮЩЕЕ ОБНОВЛЕНИЕ\n" + (remaining > 0 ? "через " + remaining + " сек." :
                    "по фактической разгрузке") + "\n\nВСЕГО ПРИНЯТО\n" + value.totalExtracted.ToString("N0") +
                "\n\nЗапас принадлежит Муравейнику и не входит в груз или склад Вольного Меридиана.";
        }

        private void CancelRequest()
        {
            UnityWebRequest request = pendingRequest;
            pendingRequest = null;
            if (request != null) request.Abort();
        }

        private void OnDisable() { CancelRequest(); StopAllCoroutines(); }
    }
}

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWAntNestTungstenExtractionRuntime : MonoBehaviour
    {
        [Serializable]
        private sealed class StationState
        {
            public string title;
            public string status;
            public long completedRuns;
            public long totalDelivered;
            public long lastDeliveryUnix;
        }

        [Serializable]
        private sealed class ShipState
        {
            public int shipId;
            public string title;
            public string locationId;
            public string stage;
            public string status;
            public float x;
            public float y;
            public float angle;
            public float velocityX;
            public float velocityY;
            public int cargoAmount;
        }

        [Serializable]
        private sealed class CentralState { public long amount; public long capacity; }

        [Serializable]
        private sealed class Response
        {
            public bool success;
            public string error;
            public string sectorId;
            public StationState station;
            public ShipState ship;
            public CentralState centralStorage;
        }

        private const string StationPath = "DynastyLegacy/dlw_ant_nest_tungsten_extraction_station_v1";
        private const string ShipPath = "DynastyLegacy/dlw_ant_nest_tungsten_miner_v1";
        private const string Endpoint = "/dynasty/world/ant-nest/tungsten-extraction/state";
        private RectTransform worldRoot, station, ship;
        private TMP_Text shipLiveLabel;
        private GameObject window;
        private TMP_Text status, body;
        private string sectorId;
        private ShipState onlineShip;
        private UnityWebRequest pendingRequest;
        private bool opened, minimized;

        internal static void Create(RectTransform worldRoot, RectTransform safeArea, string sectorId)
        {
            if (worldRoot == null || safeArea == null || (sectorId != "142" && sectorId != "143")) return;
            string objectId = "AntNestTungstenStation" + sectorId;
            if (worldRoot.Find(objectId) != null) return;
            Sprite stationSprite = global::DownloadedResources.Load<Sprite>(StationPath);
            Sprite shipSprite = global::DownloadedResources.Load<Sprite>(ShipPath);
            if (stationSprite == null || shipSprite == null)
            {
                Debug.LogError("[DLW Ant Nest] Missing tungsten extraction sprite.");
                return;
            }
            Vector2 position = sectorId == "142" ? new Vector2(11000f, 5000f) : new Vector2(11000f, -5000f);
            RectTransform station = new GameObject(objectId, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image)).GetComponent<RectTransform>();
            station.SetParent(worldRoot, false);
            station.anchorMin = station.anchorMax = station.pivot = new Vector2(.5f, .5f);
            station.anchoredPosition = position;
            station.sizeDelta = new Vector2(3600f, 3420f);
            Image stationImage = station.GetComponent<Image>();
            stationImage.sprite = stationSprite;
            stationImage.preserveAspect = true;
            stationImage.raycastTarget = false;
            TMP_Text label = DLWObjectWindowUi.Label(station, "StationLabel",
                sectorId == "142" ? "КЛЫК ГЛУБИНЫ · СЕВЕР" : "КЛЫК ГЛУБИНЫ · ЮГ",
                18f, new Vector2(0f, -.075f), new Vector2(1f, 0f));
            label.alignment = TextAlignmentOptions.Center;
            label.fontStyle = FontStyles.Bold;
            label.color = new Color(.68f, 1f, .28f, 1f);
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(Vector2.zero, new Vector2(1220f, 1160f));
            DLWNavigationTarget.Attach(station, "ВОЛЬФРАМОВАЯ СТАНЦИЯ", 2150f,
                "«Клык Глубины» обслуживает корабль-добытчик и его рейсы к центральному хранилищу36.");

            RectTransform ship = new GameObject("AntNestTungstenMiner", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            ship.SetParent(worldRoot, false);
            ship.anchorMin = ship.anchorMax = ship.pivot = new Vector2(.5f, .5f);
            ship.anchoredPosition = position;
            ship.sizeDelta = new Vector2(1050f, 1575f);
            Image shipImage = ship.GetComponent<Image>();
            shipImage.sprite = shipSprite;
            shipImage.preserveAspect = true;
            shipImage.raycastTarget = false;
            DLWNavigationTarget.Attach(ship, "КОСТЕГРЫЗ · ДОБЫТЧИК ВОЛЬФРАМА", 900f,
                "Корабль вскрывает тяжёлые рудные тела и доставляет запечатанный груз в Муравейник36.");
            TMP_Text shipLiveLabel = DLWObjectWindowUi.Label(ship, "LiveMiningStatus", "LIVE · СИНХРОНИЗАЦИЯ...", 16f,
                new Vector2(-.25f,-.09f), new Vector2(1.25f,-.02f));
            shipLiveLabel.alignment = TextAlignmentOptions.Center;
            shipLiveLabel.fontStyle = FontStyles.Bold;
            shipLiveLabel.color = new Color(.68f,1f,.28f,1f);

            var runtime = station.gameObject.AddComponent<DLWAntNestTungstenExtractionRuntime>();
            runtime.worldRoot = worldRoot;
            runtime.station = station;
            runtime.ship = ship;
            runtime.shipLiveLabel = shipLiveLabel;
            runtime.sectorId = sectorId;
            runtime.BuildWindow(safeArea);
        }

        private void BuildWindow(RectTransform safeArea)
        {
            string direction = sectorId == "142" ? "СЕВЕР" : "ЮГ";
            DLWObjectActionRuntime.CreateWorldAction(safeArea, () => station,
                "КЛЫК ГЛУБИНЫ · " + direction, Open, () => !opened && Near(),
                "Вольфрамовый промысел Союза Вечных Теней. Серверный корабль выполняет полный добывающий рейс.",
                "activity", new DLWObjectActionRuntime.InformationCard
                {
                    Title = "КЛЫК ГЛУБИНЫ", IconKey = "info", SpritePath = StationPath,
                    Description = "Древний промысловый узел на костяном каркасе, пробуждённый для снабжения Муравейника вольфрамом."
                });
            RectTransform frame = DLWObjectWindowUi.Frame(safeArea, "AntNestTungstenExtractionWindow",
                "КЛЫК ГЛУБИНЫ · " + direction, Close, Minimize);
            window = frame.gameObject;
            status = DLWObjectWindowUi.Label(frame, "ExtractionStatus", "ОЖИДАНИЕ СЕРВЕРА", 22f,
                new Vector2(.05f, .80f), new Vector2(.95f, .90f));
            status.alignment = TextAlignmentOptions.Center;
            status.fontStyle = FontStyles.Bold;
            status.color = new Color(.68f, 1f, .28f, 1f);
            body = DLWObjectWindowUi.ScrollText(frame, "ExtractionBody", 21f);
            body.text = Lore() + "\n\nСерверное состояние ещё не получено.";
            DLWObjectActionRuntime.CreateRestoreAction(safeArea, () => station,
                "КЛЫК ГЛУБИНЫ", Restore, () => opened && minimized && Near());
            window.SetActive(false);
            StartCoroutine(Poll());
        }

        private string Lore() => "ЛОР\nПосле изгнания Теней старые шахтные ордены укрыли два промысла у северного и " +
            "южного входов в Муравейник. Их назвали Клыками Глубины. Корабли «Костегрыз» " +
            "не берут руду для личной наживы: каждый запечатанный груз отмечается костяной " +
            "печатью и принадлежит общему запасу Союза Вечных Теней.";

        private IEnumerator Poll()
        {
            while (this != null)
            {
                Load();
                yield return new WaitForSecondsRealtime(5f);
            }
        }

        private void Load()
        {
            if (pendingRequest != null) return;
            string token = ProfileService.GetCurrentSessionToken();
            if (string.IsNullOrWhiteSpace(token)) return;
            StartCoroutine(LoadState(token));
        }

        private IEnumerator LoadState(string token)
        {
            string url = BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, Endpoint) +
                "?sectorId=" + UnityWebRequest.EscapeURL(sectorId);
            using (var request = UnityWebRequest.Get(url))
            {
                pendingRequest = request;
                BackendEndpoints.ApplyClientVersionHeaders(request);
                ProfileService.ApplySessionAuthorization(request, token);
                request.timeout = 12;
                yield return request.SendWebRequest();
                pendingRequest = null;
                if (token != ProfileService.GetCurrentSessionToken()) yield break;
                Response response = null;
                if (!BackendEndpoints.RequestFailed(request))
                {
                    try { response = JsonUtility.FromJson<Response>(request.downloadHandler.text); }
                    catch (ArgumentException) { }
                }
                Apply(response);
            }
        }

        private void Apply(Response response)
        {
            if (response == null || !response.success || response.station == null || response.ship == null)
            {
                if (opened) status.text = "СЕРВЕРНОЕ СОСТОЯНИЕ НЕДОСТУПНО";
                return;
            }
            onlineShip = response.ship;
            ApplyShipTransform();
            if (shipLiveLabel != null) shipLiveLabel.text = "LIVE · " + Stage(response.ship.stage, response.ship.status).ToUpperInvariant() +
                " · ГРУЗ " + response.ship.cargoAmount + " W · СКЛАД " +
                (response.centralStorage?.amount ?? 0).ToString("N0");
            if (!opened) return;
            status.text = response.ship.status == "blocked_storage_full" ? "ЦЕНТРАЛЬНЫЙ СКЛАД ЗАПОЛНЕН" :
                "КОСТЕГРЫЗ · " + Stage(response.ship.stage, response.ship.status);
            long centralAmount = response.centralStorage?.amount ?? 0;
            long centralCapacity = response.centralStorage?.capacity ?? 0;
            body.text = Lore() + "\n\nРЕЙС\n" + Stage(response.ship.stage, response.ship.status) +
                "\nГруз на борту: " + response.ship.cargoAmount + " ед. W" +
                "\nЗавершено рейсов: " + response.station.completedRuns.ToString("N0") +
                "\nДоставлено станцией: " + response.station.totalDelivered.ToString("N0") +
                "\n\nЦЕНТРАЛЬНОЕ ХРАНИЛИЩЕ36\n" + centralAmount.ToString("N0") + " / " +
                centralCapacity.ToString("N0") +
                "\n\nРесурс начисляется только после серверно подтверждённой разгрузки. Клиент не создаёт W.";
        }

        private void Update()
        {
            if (onlineShip == null || ship == null) return;
            if (onlineShip.locationId != sectorId) { ship.gameObject.SetActive(false); return; }
            ship.gameObject.SetActive(true);
            ship.anchoredPosition += new Vector2(onlineShip.velocityX, onlineShip.velocityY) * Time.unscaledDeltaTime;
        }

        private void ApplyShipTransform()
        {
            if (ship == null || onlineShip == null) return;
            ship.gameObject.SetActive(onlineShip.locationId == sectorId);
            ship.anchoredPosition = new Vector2(onlineShip.x, onlineShip.y);
            ship.localEulerAngles = new Vector3(0f, 0f, onlineShip.angle);
        }

        private static string Stage(string value, string shipStatus)
        {
            if (value == "miner_service_dock")
                return shipStatus == "awaiting_miner_service_inputs"
                    ? "ожидание деталей в доке 36" : "обслуживание в доке 36";
            if (value == "miner_service_transit")
                return shipStatus == "returning_to_mine"
                    ? "возвращение после обслуживания" : "полёт на обслуживание";
            switch (value)
            {
                case "station_departure": return "подготовка на станции";
                case "outbound_to_field": return "полёт к рудному телу";
                case "extracting": return "добыча вольфрама";
                case "inbound_to_gate": return "полёт к переходу";
                case "inbound_to_ant_nest": return "доставка в Муравейник";
                case "holding_central": return "ожидание разгрузки у склада";
                case "unloading_central": return "разгрузка центрального склада";
                case "returning_to_gate": return "возвращение к промыслу";
                case "returning_to_station": return "возвращение на базу";
                default: return "рейс выполняется";
            }
        }

        private bool Near()
        {
            DLWPlayerCapsuleController capsule = worldRoot != null
                ? worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true) : null;
            RectTransform player = capsule != null ? capsule.transform as RectTransform : null;
            return player != null && station != null &&
                Vector2.Distance(player.anchoredPosition, station.anchoredPosition) <= 2150f;
        }

        private void Open() { if (!Near()) return; opened = true; minimized = false;
            window.SetActive(true); window.transform.SetAsLastSibling(); Load(); }
        private void Close() { opened = minimized = false; window.SetActive(false); }
        private void Minimize() { if (!opened) return; minimized = true; window.SetActive(false); }
        private void Restore() { if (!opened || !Near()) return; minimized = false;
            window.SetActive(true); window.transform.SetAsLastSibling(); Load(); }

        private void OnDestroy()
        {
            UnityWebRequest request = pendingRequest;
            pendingRequest = null;
            if (request != null) request.Abort();
            StopAllCoroutines();
            if (ship != null) Destroy(ship.gameObject);
        }
    }
}



