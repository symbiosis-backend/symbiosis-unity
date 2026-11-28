using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal enum DynastyOrbitBelt
    {
        Core,
        Imperial,
        Civic,
        Defense,
        Outer,
        Meta
    }

    internal enum DynastyOrbitStructure
    {
        Crystal,
        Vault,
        Bastion,
        Habitat,
        Ring,
        Dock,
        BioDome,
        IceReservoir,
        Asteroid,
        Refinery,
        Shadow,
        Beacon
    }

    internal readonly struct DynastyOrbitNodeDefinition
    {
        public readonly string LocationId;
        public readonly string SceneName;
        public readonly string Title;
        public readonly DynastyOrbitBelt Belt;
        public readonly float Angle;
        public readonly DynastyOrbitStructure Structure;
        public readonly string Role;

        public DynastyOrbitNodeDefinition(
            string locationId,
            string sceneName,
            string title,
            DynastyOrbitBelt belt,
            float angle,
            DynastyOrbitStructure structure,
            string role)
        {
            LocationId = locationId;
            SceneName = sceneName;
            Title = title;
            Belt = belt;
            Angle = angle;
            Structure = structure;
            Role = role;
        }
    }

    internal static class DynastyOrbitCatalog
    {
        public const string SelectedEntryNodeKey = "DynastyLegacy.SelectedOrbitEntryNode";
        public const string MainGateEntryId = "15";
        public const string NorthGateEntryId = "15С";
        public const string LeftGuardEntryId = "24Л";
        public const string RightGuardEntryId = "24П";

        // Канонические публичные названия защитных секторов. Числовые коды выше
        // остаются только внутренними идентификаторами маршрутов, сохранений и online API.
        public const string MainGateDisplayName = "ARGUS PRIME";
        public const string NorthGateDisplayName = "ARGUS CRYO";
        public const string LeftGuardDisplayName = "ARGUS VITA";
        public const string RightGuardDisplayName = "ARGUS FERRUM";

        public static readonly DynastyOrbitNodeDefinition Capital = N(
            "1", "DLW_ImperialPalace", "ИМПЕРСКАЯ ЦИТАДЕЛЬ", DynastyOrbitBelt.Core, 0f,
            DynastyOrbitStructure.Bastion, "Центральное космическое пространство власти и будущий огромный замок-крепость Империи.");

        public static readonly DynastyOrbitNodeDefinition[] Nodes =
        {
            N("2", "DLW_LibraryMagicHouse", "АРХИВ «КОРНИ ПАМЯТИ»", DynastyOrbitBelt.Imperial, 118f, DynastyOrbitStructure.Crystal, "Главное хранилище летописей, свидетельств и запретных знаний Империи."),
            N("5", "DLW_DiplomaticDistrict", "ИМПЕРСКАЯ КАНЦЕЛЯРИЯ", DynastyOrbitBelt.Imperial, 90f, DynastyOrbitStructure.Vault, "Центральный административный сектор Империи: лицензии, регистрация кораблей и собственности, разрешения, патенты, пошлины и государственные реестры."),
            N("6", "DLW_RichQuarter", "БОГАТЫЙ РАЙОН", DynastyOrbitBelt.Imperial, 45f, DynastyOrbitStructure.Habitat, "Орбитальные резиденции знати и влиятельных династий между Имперской канцелярией №5 и Военным комплексом №4."),
            N("28", "DLW_TreasuryMint", "КАЗНА И МОНЕТНЫЙ ДВОР", DynastyOrbitBelt.Imperial, 238f, DynastyOrbitStructure.Vault, "Валюта, стратегические резервы и имперская экономика."),
            N("7", "DLW_Market", "ТОРГОВЫЙ УЗЕЛ", DynastyOrbitBelt.Imperial, 270f, DynastyOrbitStructure.Dock, "Рынок ресурсов и общественные вклады на оранжевой орбите непосредственно над жилой зоной №12."),
            N("4", "DLW_MilitaryDistrict", "ВОЕННЫЙ КОМПЛЕКС", DynastyOrbitBelt.Imperial, 0f, DynastyOrbitStructure.Bastion, "Военное управление, подготовка войск и Военный лазарет №25 как внутренний объект комплекса; узел выровнен с №11 и ARGUS FERRUM."),
            N("23", "DLW_ImperialGarrison", "ГАРНИЗОН ИМПЕРИИ", DynastyOrbitBelt.Imperial, 180f, DynastyOrbitStructure.Bastion, "Командование патрулями и главный внутренний резерв обороны; узел выровнен по горизонтали с Академиями №8."),

            N("8", "DLW_Academies", "АКАДЕМИИ", DynastyOrbitBelt.Civic, 180f, DynastyOrbitStructure.Crystal, "Обучение, наука и подготовка специалистов Империи; узел выровнен с ARGUS VITA."),
            N("37", DynastyDistrictCatalog.SolarCrownScene, "СОЛНЕЧНЫЙ ВЕНЕЦ", DynastyOrbitBelt.Civic, 135f, DynastyOrbitStructure.Beacon, "Пустой энергетический сектор зелёного пояса между Академиями и Белым Кругом."),
            N("26", "DLW_CityHospital", "ИМПЕРСКАЯ ТЕХФОРДЖ", DynastyOrbitBelt.Civic, 315f, DynastyOrbitStructure.Refinery, "Высокотехнологичный инженерный сектор между Жилой зоной №12 и Ремесленными верфями №11: производство дронов, автоматонов, энергоячеек и всех типов корабельных модулей."),
            N("14", "DLW_Arena", "ИМПЕРСКАЯ АРЕНА", DynastyOrbitBelt.Civic, 214f, DynastyOrbitStructure.Ring, "Состязания, испытания и публичная слава династий."),
            N("13/30", "DLW_RecreationZone", "СЕКТОР БЕЛОГО КРУГА", DynastyOrbitBelt.Civic, 90f, DynastyOrbitStructure.Ring, "Собор Белого Круга и Палата Имперской Инквизиции на верхней оси между Имперской канцелярией №5 и ARGUS CRYO."),
            N("12", "DLW_ResidentialDistrict", "ЖИЛАЯ ЗОНА", DynastyOrbitBelt.Civic, 270f, DynastyOrbitStructure.Habitat, "Жилые орбитали и доступ к личным домам-модулям игроков."),
            N("11", "DLW_CraftsmenDistrict", "РЕМЕСЛЕННЫЕ ВЕРФИ", DynastyOrbitBelt.Civic, 0f, DynastyOrbitStructure.Dock, "Мастерские, производство и сборка техномагических конструкций на одной оси с ARGUS FERRUM."),
            N("35", DynastyDistrictCatalog.EngineeringSectorScene, "ИНЖЕНЕРНЫЙ СЕКТОР", DynastyOrbitBelt.Civic, 12f, DynastyOrbitStructure.Refinery, "Расширяемый промышленный контур Ремесленных верфей №11 для будущих производственных линий, испытаний и крупной инженерной сборки."),
            N("3", "DLW_ImperialStorage", "ИМПЕРСКОЕ ХРАНИЛИЩЕ", DynastyOrbitBelt.Civic, 28f, DynastyOrbitStructure.Vault, "Защищённые склады ресурсов в зелёном гражданском поясе непосредственно выше Ремесленных верфей №11."),

            N(LeftGuardEntryId, "DLW_GateGuard", LeftGuardDisplayName, DynastyOrbitBelt.Defense, 180f, DynastyOrbitStructure.Bastion, "Западный защитный сектор аграрного и биомассового коридора."),
            N(RightGuardEntryId, "DLW_GateGuard", RightGuardDisplayName, DynastyOrbitBelt.Defense, 0f, DynastyOrbitStructure.Bastion, "Восточный защитный сектор рудного и промышленного коридора."),
            N("29", "DLW_Prison", "ТЮРЕМНЫЙ СПУТНИК", DynastyOrbitBelt.Defense, 225f, DynastyOrbitStructure.Vault, "Изолированный форт для преступников и опасной магии между левым караулом и Главными воротами."),
            N(NorthGateEntryId, "DLW_Gate", NorthGateDisplayName, DynastyOrbitBelt.Defense, 90f, DynastyOrbitStructure.Ring, "Северный защитный сектор криогенного коридора и ледяных резервуаров."),
            N("17", "DLW_Docks", "ИМПЕРСКИЙ ПОРТ", DynastyOrbitBelt.Defense, 324f, DynastyOrbitStructure.Dock, "Доковая станция, таможня и контролируемый вход кораблей."),
            N(MainGateEntryId, "DLW_Gate", MainGateDisplayName, DynastyOrbitBelt.Defense, 270f, DynastyOrbitStructure.Ring, "Главный защитный сектор, пропускной шлюз и проверка права входа внутрь Империи."),

            N("16", "DLW_ResourceFields", "КАМЕННОЕ СЕРДЦЕ", DynastyOrbitBelt.Outer, 356f, DynastyOrbitStructure.Refinery, "Астероиды и шахтёрские платформы со строительным камнем, железной рудой и обычными металлами. Лёд добывается отдельно в Ледяных резервуарах №31."),
            N("31", "DLW_Vineyards", "БЕЛОЕ БЕЗМОЛВИЕ", DynastyOrbitBelt.Outer, 88f, DynastyOrbitStructure.IceReservoir, "Условно безопасный патрулируемый сектор IV пояса: три станции добывают водяной, клатратный и аммиачный лёд, а центральный криокомплекс очищает сырьё для водного резерва сектора 3."),
            N("33", "DLW_Farmlands", "АГРАРНАЯ ЗОНА", DynastyOrbitBelt.Outer, 180f, DynastyOrbitStructure.BioDome, "Орбитальные биосферы, гидропонные станции и грузовые платформы снабжают Империю обычной пищей и растительным сырьём."),
            N("34", "DLW_ShadowsQuarter", "ТРУЩОБЫ", DynastyOrbitBelt.Outer, 225f, DynastyOrbitStructure.Shadow, "Орбитальная колония с тремя жилыми ульями, временными убежищами и гильдиями шпионов и воров."),
            N("19", "DLW_Slums", "УГЛЕРОДНЫЙ ПОЯС", DynastyOrbitBelt.Outer, 268f, DynastyOrbitStructure.Asteroid, "Астероидный пояс: углеродистая порода, сульфидная руда, фосфатная порода и общая станция накопления сырья."),
            N("20", "DLW_Stables", "СТОЛИЧНЫЙ КОСМОПОРТ", DynastyOrbitBelt.Outer, 298f, DynastyOrbitStructure.Dock, "Стартовый узел капсул и челноков между центральным пространством и внешними маршрутами."),
            N("32", "DLW_Caravanserai", "МЕЖЗВЁЗДНЫЙ КАРАВАН-САРАЙ", DynastyOrbitBelt.Outer, 327f, DynastyOrbitStructure.Dock, "Внешний рейд для караванов, прибывающих из других космических пространств.")
        };

        public static readonly DynastyOrbitNodeDefinition[] MetaNodes =
        {
            N("D", DynastyDistrictCatalog.DynastyQuarterScene, "ДИНАСТИЯ", DynastyOrbitBelt.Meta, 0f, DynastyOrbitStructure.Habitat, "Древо рода, семейные роли, профили и предки."),
            N("W", DynastyDistrictCatalog.ImperialWallScene, "ИМПЕРСКАЯ СТЕНА", DynastyOrbitBelt.Meta, 0f, DynastyOrbitStructure.Bastion, "Щиты и укрепления III защитного пояса."),
            N("C", DynastyDistrictCatalog.CorrosionFrontScene, "ФРОНТ КОРРОЗИИ", DynastyOrbitBelt.Meta, 0f, DynastyOrbitStructure.Shadow, "Опасное пространство за внешними владениями."),
            N("H", DynastyDistrictCatalog.ChronicleArchiveScene, "АРХИВ ХРОНИК", DynastyOrbitBelt.Meta, 0f, DynastyOrbitStructure.Crystal, "Историческая память реальных действий игроков.")
        };

        // Пограничные online-секторы являются полноценными узлами живого мира, но не
        // входят в кольцевую топологию столицы. Переходы к ним задаются явными маршрутами.
        public static readonly DynastyOrbitNodeDefinition[] FrontierNodes =
        {
            N(DynastyDistrictCatalog.WastelandEntryId, DynastyDistrictCatalog.WastelandScene, "ПУСТОШЬ",
                DynastyOrbitBelt.Meta, 0f, DynastyOrbitStructure.Beacon,
                "Постоянный внешний online-сектор: Коррозия, боевые столкновения и серверная потеря кораблей.")
        };

        // The distant Ant Nest is now visible on the known-cosmos map, not beside Shadows.
        public static readonly DynastyOrbitNodeDefinition[] DeveloperNodes = Array.Empty<DynastyOrbitNodeDefinition>();

        public static readonly DynastyOrbitNodeDefinition AntNest = N(
            DynastyDistrictCatalog.AntNestLocationId, DynastyDistrictCatalog.AntNestScene,
            GameLocalization.Text("dlw.atlas.nest_name"), DynastyOrbitBelt.Meta, 0f, DynastyOrbitStructure.Shadow,
            "Далёкий противник Империи. Один бесшовный сектор 36 000 × 20 400; путь из Империи начинается в Каменном Сердце №16.");

        public static bool TryResolveOnlineNode(string sceneName, string preferredLocationId,
            out DynastyOrbitNodeDefinition node)
        {
            if (sceneName == DynastyDistrictCatalog.AntNestScene)
            {
                node = AntNest;
                return true;
            }
            if (DLWOuterSectorCatalog.TryGet(sceneName, out DLWOuterSectorDefinition outer))
            {
                node = new DynastyOrbitNodeDefinition(outer.Id.ToString(), outer.SceneName, outer.Title,
                    DynastyOrbitBelt.Meta, 0f, DynastyOrbitStructure.Beacon,
                    GameLocalization.Text("dlw.atlas.outer_sector"));
                return true;
            }
            if (string.Equals(Capital.SceneName, sceneName, StringComparison.Ordinal))
            {
                node = Capital;
                return true;
            }
            if (TryResolveNode(Nodes, sceneName, preferredLocationId, out node))
                return true;
            if (TryResolveNode(FrontierNodes, sceneName, preferredLocationId, out node))
                return true;
            return TryResolveNode(DeveloperNodes, sceneName, preferredLocationId, out node);
        }

        private static bool TryResolveNode(DynastyOrbitNodeDefinition[] nodes, string sceneName,
            string preferredLocationId, out DynastyOrbitNodeDefinition node)
        {
            int fallbackIndex = -1;
            for (int i = 0; i < nodes.Length; i++)
            {
                DynastyOrbitNodeDefinition candidate = nodes[i];
                if (!string.Equals(candidate.SceneName, sceneName, StringComparison.Ordinal))
                    continue;
                if (fallbackIndex < 0)
                    fallbackIndex = i;
                if (!string.IsNullOrWhiteSpace(preferredLocationId) &&
                    string.Equals(candidate.LocationId, preferredLocationId, StringComparison.Ordinal))
                {
                    node = candidate;
                    return true;
                }
            }
            if (fallbackIndex >= 0)
            {
                node = nodes[fallbackIndex];
                return true;
            }
            node = default;
            return false;
        }

        public static Color GetBeltColor(DynastyOrbitBelt belt)
        {
            switch (belt)
            {
                case DynastyOrbitBelt.Core: return new Color(1f, 0.72f, 0.2f, 1f);
                case DynastyOrbitBelt.Imperial: return new Color(1f, 0.58f, 0.2f, 1f);
                case DynastyOrbitBelt.Civic: return new Color(0.35f, 0.9f, 0.66f, 1f);
                case DynastyOrbitBelt.Defense: return new Color(0.26f, 0.88f, 1f, 1f);
                case DynastyOrbitBelt.Outer: return new Color(0.72f, 0.35f, 0.86f, 1f);
                default: return new Color(0.72f, 0.82f, 0.92f, 1f);
            }
        }

        public static string GetBeltTitle(DynastyOrbitBelt belt)
        {
            switch (belt)
            {
                case DynastyOrbitBelt.Core: return GameLocalization.Text("dlw.atlas.belt_core");
                case DynastyOrbitBelt.Imperial: return GameLocalization.Text("dlw.atlas.belt_imperial");
                case DynastyOrbitBelt.Civic: return GameLocalization.Text("dlw.atlas.belt_civic");
                case DynastyOrbitBelt.Defense: return GameLocalization.Text("dlw.atlas.belt_defense");
                case DynastyOrbitBelt.Outer: return GameLocalization.Text("dlw.atlas.belt_outer");
                default: return GameLocalization.Text("dlw.atlas.belt_meta");
            }
        }

        public static string GetStructureTitle(DynastyOrbitStructure structure)
        {
            switch (structure)
            {
                case DynastyOrbitStructure.Crystal: return "КРИСТАЛЛИЧЕСКИЙ ТЕХНОМАГИЧЕСКИЙ КОМПЛЕКС";
                case DynastyOrbitStructure.Vault: return "МНОГОСЛОЙНАЯ БРОНИРОВАННАЯ СТАНЦИЯ";
                case DynastyOrbitStructure.Bastion: return "ОРБИТАЛЬНАЯ КРЕПОСТЬ И БАСТИОН";
                case DynastyOrbitStructure.Habitat: return "СОЕДИНЁННЫЕ ЖИЛЫЕ И ТРАНСПОРТНЫЕ МОДУЛИ";
                case DynastyOrbitStructure.Ring: return "КОЛЬЦЕВАЯ СТАНЦИЯ";
                case DynastyOrbitStructure.Dock: return "РАЗВЕТВЛЁННАЯ ДОКОВАЯ КОНСТРУКЦИЯ";
                case DynastyOrbitStructure.BioDome: return "БИОСФЕРНЫЕ КУПОЛА";
                case DynastyOrbitStructure.Asteroid: return "АСТЕРОИДНАЯ КОЛОНИЯ";
                case DynastyOrbitStructure.Refinery: return "ПРОМЫШЛЕННАЯ ПЕРЕРАБАТЫВАЮЩАЯ СТАНЦИЯ";
                case DynastyOrbitStructure.Shadow: return "СКРЫТАЯ СТАНЦИЯ";
                default: return "МАЯК И ТЕХНОМАГИЧЕСКИЙ ШПИЛЬ";
            }
        }

        private static DynastyOrbitNodeDefinition N(
            string id,
            string scene,
            string title,
            DynastyOrbitBelt belt,
            float angle,
            DynastyOrbitStructure structure,
            string role)
        {
            return new DynastyOrbitNodeDefinition(id, scene, title, belt, angle, structure, role);
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DynastyLegacyOutskirtsController : MonoBehaviour
    {
        private const string CosmicHubSceneName = "DynastyLegacy";
        private const string GalaxyBackgroundResourcePath = "DynastyLegacy/dlw_orbital_galaxy_background_v1";
        private const string SlumsHiveMapIconResourcePath = "DynastyLegacy/dlw_slums_hive_01_top_v2";
        private const string ImperialCitadelMapIconResourcePath = "DynastyLegacy/dlw_imperial_citadel_top_v3";
        private const string ResourceRefineryMapIconResourcePath = "DynastyLegacy/dlw_env_resource_refinery_v2";
        private const string IceStationMapIconResourcePath = "DynastyLegacy/dlw_ice_station_water_v1";
        private const string ImperialCardAtlasResourcePath = "DynastyLegacy/UI/ImperialCardAtlas/";
        private const string CardNormalResourcePath = ImperialCardAtlasResourcePath + "card-normal";
        private const string CardSelectedResourcePath = ImperialCardAtlasResourcePath + "card-selected";
        private const string CurrentBadgeResourcePath = ImperialCardAtlasResourcePath + "current-badge";
        private const string PanelNormalResourcePath = ImperialCardAtlasResourcePath + "panel-normal";
        private const string PanelSelectedResourcePath = ImperialCardAtlasResourcePath + "panel-selected";
        private const string WindowFrameResourcePath = ImperialCardAtlasResourcePath + "window-frame";
        private const string HeroWellResourcePath = ImperialCardAtlasResourcePath + "hero-well";

        private static readonly Color Gold = new Color(0.98f, 0.7f, 0.2f, 1f);
        private static readonly Color Ice = new Color(0.28f, 0.87f, 1f, 1f);
        private static readonly Color PanelDark = new Color(0.012f, 0.025f, 0.045f, 0.96f);
        // Shared, deliberately translucent navigation surface.  The atlas must remain legible
        // over the galaxy while the header reads as one quiet, glass-like control row.
        private static Sprite bioDomeCircleSprite;

        private readonly List<OrbitNodeVisual> nodeVisuals = new List<OrbitNodeVisual>();
        private RectTransform safeAreaRoot;
        private RectTransform mapRoot;
        private DLWCosmosResourcePreview resourcePreview;
        private TMP_Text mapHeading;
        private TMP_Text selectedTitleText;
        private TMP_Text selectedRoleText;
        private TMP_Text selectedBeltText;
        private ScrollRect selectedRoleScroll;
        private Image selectedArtwork;
        private Image selectionActionPanel;
        private RectTransform selectionActionRoot;
        private Button enterButton;
        private TMP_Text enterButtonText;
        private Button connectionsButton;
        private Button developerTeleportButton;
        private readonly System.Collections.Generic.Dictionary<string, (Outline outline, Color color, Vector2 distance)> atlasMarkers =
            new System.Collections.Generic.Dictionary<string, (Outline, Color, Vector2)>();
        private DynastyOrbitNodeDefinition currentAtlasSector;
        private DynastyOrbitNodeDefinition focusedAtlasSector;
        private bool atlasOverview;
        private bool atlasDetailsOpen;
        private ScrollRect atlasOverviewScroll;
        private float atlasOverviewScrollPosition = 1f;
        private ScrollRect atlasDescriptionScroll;
        private ScrollRect atlasConnectionsScroll;
        private readonly Stack<DynastyOrbitNodeDefinition> atlasDetailHistory = new Stack<DynastyOrbitNodeDefinition>();
        private readonly Dictionary<string, (float description, float connections)> atlasDetailScroll =
            new Dictionary<string, (float, float)>();
        private DynastyOrbitNodeDefinition selectedNode;
        private bool overlayMode;
        private string overlayCurrentScene;
        private string overlayCurrentEntryNode;
        private Action overlayCloseAction;
        private bool overlayClosing;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;
        private bool Sector34MapContext =>
            string.Equals(overlayCurrentScene, "DLW_ShadowsQuarter", StringComparison.Ordinal) ||
            (!overlayMode && string.Equals(SceneManager.GetActiveScene().name, "DLW_ShadowsQuarter", StringComparison.Ordinal));

        internal static GameObject CreateOverlay(string currentScene, string currentEntryNode, Action closeAction)
        {
            GameObject overlayObject = new GameObject("DynastyImperialSpaceMapOverlay");
            DLWGameplayModalGuard.Attach(overlayObject);
            overlayObject.SetActive(false);
            SceneManager.MoveGameObjectToScene(overlayObject, SceneManager.GetActiveScene());
            DynastyLegacyOutskirtsController controller = overlayObject.AddComponent<DynastyLegacyOutskirtsController>();
            controller.overlayMode = true;
            controller.overlayCurrentScene = currentScene;
            controller.overlayCurrentEntryNode = currentEntryNode;
            controller.overlayCloseAction = closeAction;
            overlayObject.SetActive(true);
            return overlayObject;
        }

        private void Awake()
        {
            if (!overlayMode)
                CosmicPresenceService.Ensure().RecordArrival(CosmicPresenceService.DynastyLegacyWorld);
            BuildSpace();
            if (!string.IsNullOrEmpty(currentAtlasSector.LocationId)) SelectNode(currentAtlasSector);
            ApplySafeArea(true);
        }

        private void Update()
        {
            if (lastSafeArea != Screen.safeArea || lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height)
                ApplySafeArea(false);
        }

        private void BuildSpace()
        {
            GameObject canvasObject = new GameObject("DynastyLegacyOrbitCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = overlayMode ? 500 : 90;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            Stretch(canvasRect);
            Image background = CreateImage(canvasRect, "DeepSpace", new Color(0.001f, 0.004f, 0.013f, 1f));
            if (Sector34MapContext) background.color = new Color(.125f,.153f,.161f,1f);
            Stretch(background.rectTransform);
            background.raycastTarget = overlayMode;
            if (overlayMode)
            {
                Button blocker = background.gameObject.AddComponent<Button>();
                blocker.targetGraphic = background;
                blocker.transition = Selectable.Transition.None;
            }

            Image galaxyBackground = CreateImage(canvasRect, "OrbitalGalaxyBackground", new Color(0.48f, 0.57f, 0.67f, 0.16f));
            galaxyBackground.sprite = LoadLargestSprite(GalaxyBackgroundResourcePath);
            galaxyBackground.preserveAspect = false;
            Stretch(galaxyBackground.rectTransform);
            galaxyBackground.raycastTarget = false;
            if (Sector34MapContext) galaxyBackground.color = new Color(.26f,.22f,.17f,.08f);
            CreateStars(canvasRect);

            safeAreaRoot = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            safeAreaRoot.SetParent(canvasRect, false);
            Stretch(safeAreaRoot);

            BuildAtlasFrame();
            BuildHeader();
            BuildOrbitalMap();
            BuildSelectionAction();
            resourcePreview = DLWCosmosResourcePreview.Create(safeAreaRoot);
            RectTransform resourcePreviewButton = resourcePreview.transform.Find("Ресурсы · DEV") as RectTransform;
            if (resourcePreviewButton != null)
                SetAnchors(resourcePreviewButton, new Vector2(.77f, .892f), new Vector2(.90f, .936f));
            if (!overlayMode && PlayerPrefs.GetInt(
                    DLWCharacterSwitcherRuntime.StartupSelectionPreferenceKey, 0) == 1)
            {
                PlayerPrefs.DeleteKey(DLWCharacterSwitcherRuntime.StartupSelectionPreferenceKey);
                PlayerPrefs.Save();
                DLWCharacterSwitcherRuntime.CreateStartup(safeAreaRoot);
            }
        }

        private void BuildHeader()
        {
            Image header = CreateImage(safeAreaRoot, "AtlasHeader", new Color(.035f, .09f, .13f, .98f));
            ApplyAtlasSurface(header, PanelNormalResourcePath);
            if (Sector34MapContext) ApplySector34MapSurface(header);
            SetAnchors(header.rectTransform, new Vector2(.025f,.875f), new Vector2(.975f,.986f));
            var bar = header.rectTransform;

            TMP_Text brand = CreateText(bar, "SolarisBrand", GameLocalization.Text("dlw.atlas.empire"), 28f,
                FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            SetAnchors(brand.rectTransform, new Vector2(.025f,.44f), new Vector2(.235f,.91f));
            brand.color = new Color(.93f, .82f, .6f, 1f);
            brand.enableAutoSizing = true;
            brand.fontSizeMin = 18f;
            brand.fontSizeMax = 28f;
            if (Sector34MapContext) { brand.fontSizeMin = 26f; brand.fontSizeMax = 34f; brand.color = new Color(.82f,.66f,.43f,1f); }
            TMP_Text brandSubtitle = CreateText(bar, "BrandSubtitle", GameLocalization.Text("dlw.atlas.atlas"), 14f,
                FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
            SetAnchors(brandSubtitle.rectTransform, new Vector2(.025f,.10f), new Vector2(.235f,.43f));
            brandSubtitle.color = new Color(.55f, .66f, .72f, 1f);
            if (Sector34MapContext) { brandSubtitle.fontSize = 22f; brandSubtitle.color = new Color(.72f,.65f,.54f,1f); }

            mapHeading = CreateText(bar, "Title", GameLocalization.Text("dlw.atlas.empire_choice"), 38f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(mapHeading.rectTransform, new Vector2(.25f,.41f), new Vector2(.75f,.96f));
            mapHeading.color = new Color(.96f, .89f, .73f, 1f);
            mapHeading.enableAutoSizing = true;
            mapHeading.fontSizeMin = 24f;
            mapHeading.fontSizeMax = 38f;
            if (Sector34MapContext) { mapHeading.fontSizeMin = 34f; mapHeading.fontSizeMax = 48f; mapHeading.color = new Color(.89f,.85f,.78f,1f); }
            TMP_Text subtitle = CreateText(bar, "MapSubtitle", GameLocalization.Text("dlw.atlas.atlas"), 22f,
                FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchors(subtitle.rectTransform, new Vector2(.25f,.04f), new Vector2(.75f,.40f));
            subtitle.color = new Color(.68f,.77f,.82f);
            if (Sector34MapContext) { subtitle.fontSizeMin = 22f; subtitle.fontSizeMax = 30f; subtitle.color = new Color(.89f,.85f,.78f,1f); }

            string closeLabel = overlayMode ? "×" : GameLocalization.Text("dlw.atlas.back");
            Button mapClose=AtlasButton(bar, overlayMode ? "CloseMap" : "ReturnToCosmos", closeLabel,
                overlayMode ? CloseOverlay : ReturnToCosmos,
                overlayMode ? new Vector2(.94f,.18f) : new Vector2(.79f,.16f),
                overlayMode ? new Vector2(.985f,.84f) : new Vector2(.985f,.84f));
            if(Sector34MapContext && overlayMode)
            {
                header.enabled=true;brand.enabled=true;brandSubtitle.enabled=true;subtitle.enabled=true;
                DLWMenuScreenHeader.Attach(safeAreaRoot,mapHeading,mapClose);
            }

        }

        private void BuildAtlasFrame()
        {
            Image frame = CreateImage(safeAreaRoot, "ImperialAtlasFrame", Color.white);
            ApplyAtlasSurface(frame, WindowFrameResourcePath);
            if (Sector34MapContext) ApplySector34MapSurface(frame);
            SetAnchors(frame.rectTransform, new Vector2(.006f, .008f), new Vector2(.994f, .994f));
            frame.raycastTarget = false;
        }

        private Button AtlasButton(RectTransform parent, string name, string caption,
            UnityEngine.Events.UnityAction action, Vector2 min, Vector2 max)
        {
            var button = DLWObjectWindowUi.Button(parent, name, caption, action, min, max);
            button.image.color = new Color(.055f, .12f, .16f, .98f);
            ApplyAtlasSurface(button.image, PanelNormalResourcePath);
            var text = button.GetComponentInChildren<TMP_Text>();
            text.fontSizeMin = 23f;
            text.fontSizeMax = 32f;
            text.fontStyle = FontStyles.Bold;
            if (Sector34MapContext)
            {
                ApplySector34MapSurface(button.image);
                text.fontSizeMin = 24f;
                text.fontSizeMax = 34f;
                text.color = new Color(.89f,.85f,.78f,1f);
            }
            return button;
        }

        private void BuildOrbitalMap()
        {
            mapRoot = new GameObject("Belts", typeof(RectTransform)).GetComponent<RectTransform>();
            mapRoot.SetParent(safeAreaRoot, false);
            // The approved 8x4 atlas fills the landscape band above the persistent
            // selected-sector strip. All 31 destinations remain visible without scrolling.
            SetAnchors(mapRoot, new Vector2(0.025f, 0.205f), new Vector2(0.975f, 0.862f));

            if (overlayMode)
            {
                foreach (var sector in AtlasSectors())
                {
                    if (!IsCurrentLocation(sector)) continue;
                    currentAtlasSector = sector;
                    break;
                }
            }

            ShowAtlasOverview();
        }

        private void ShowAtlasOverview()
        {
            if (atlasOverviewScroll != null)
                atlasOverviewScrollPosition = atlasOverviewScroll.verticalNormalizedPosition;
            ClearAtlasMap();
            atlasDetailHistory.Clear();
            atlasOverview = true;
            atlasDetailsOpen = false;
            if (mapHeading != null)
                mapHeading.text = GameLocalization.Text("dlw.atlas.empire_choice");
            if (safeAreaRoot != null)
            {
                Image frame = safeAreaRoot.Find("ImperialAtlasFrame")?.GetComponent<Image>();
                ApplyAtlasSurface(frame, WindowFrameResourcePath);
                Image header = safeAreaRoot.Find("AtlasHeader")?.GetComponent<Image>();
                ApplyAtlasSurface(header, PanelNormalResourcePath);
                if (Sector34MapContext)
                {
                    ApplySector34MapSurface(frame);
                    ApplySector34MapSurface(header);
                }
            }
            TMP_Text prompt = CreateText(mapRoot, "SectorGridPrompt", GameLocalization.Text("dlw.atlas.hint"), 20f,
                FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
            SetAnchors(prompt.rectTransform, new Vector2(.006f, .942f), new Vector2(.72f, .998f));
            prompt.color = new Color(.72f, .8f, .84f, 1f);
            prompt.enableAutoSizing = true;
            prompt.fontSizeMin = 14f;
            prompt.fontSizeMax = 20f;
            if (Sector34MapContext)
            {
                prompt.fontSizeMin = 24f;
                prompt.fontSizeMax = 32f;
                prompt.color = new Color(.89f,.85f,.78f,1f);
            }
            BuildSectorCardGrid();
            if (atlasOverviewScroll != null)
            {
                Canvas.ForceUpdateCanvases();
                atlasOverviewScroll.verticalNormalizedPosition = atlasOverviewScrollPosition;
            }
            if (selectionActionRoot != null) selectionActionRoot.gameObject.SetActive(true);
            if (selectionActionRoot != null && !string.IsNullOrEmpty(selectedNode.LocationId))
                SelectNode(selectedNode);
        }

        private void BuildSectorCardGrid()
        {
            Sprite normalSurface = LoadLargestSprite(CardNormalResourcePath);
            Sprite selectedSurface = LoadLargestSprite(CardSelectedResourcePath);
            RectTransform parent = mapRoot;
            int columns = 8;
            if (Sector34MapContext)
            {
                Image viewport = CreateImage(mapRoot, "SectorGridViewport", Color.clear);
                SetAnchors(viewport.rectTransform, new Vector2(.004f,.005f), new Vector2(.996f,.925f));
                viewport.raycastTarget = true;
                viewport.gameObject.AddComponent<RectMask2D>();
                parent = new GameObject("SectorGridContent", typeof(RectTransform)).GetComponent<RectTransform>();
                parent.SetParent(viewport.rectTransform, false);
                parent.anchorMin = new Vector2(0f,1f); parent.anchorMax = Vector2.one;
                parent.pivot = new Vector2(.5f,1f); parent.anchoredPosition = Vector2.zero;
                columns = 4;
                int rows = Mathf.CeilToInt(32f / columns);
                parent.sizeDelta = new Vector2(0f, rows * 230f);
                atlasOverviewScroll = viewport.gameObject.AddComponent<ScrollRect>();
                atlasOverviewScroll.viewport = viewport.rectTransform;
                atlasOverviewScroll.content = parent;
                atlasOverviewScroll.horizontal = false;
                atlasOverviewScroll.vertical = true;
                atlasOverviewScroll.movementType = ScrollRect.MovementType.Clamped;
                atlasOverviewScroll.scrollSensitivity = 42f;
            }
            int index = 0;
            foreach (DynastyOrbitNodeDefinition sector in AtlasSectors())
                CreateSectorCard(sector, index++, normalSurface, selectedSurface, parent, columns);
            BuildSectorLegendCard(31, normalSurface, parent, columns);
        }

        private void CreateSectorCard(DynastyOrbitNodeDefinition definition, int index,
            Sprite normalSurface, Sprite selectedSurface, RectTransform parent, int columns)
        {
            int column = index % columns;
            int row = index / columns;
            const float horizontalInset = 0.0032f;
            const float verticalInset = 0.007f;
            float gridTop = Sector34MapContext ? 1f : .935f;
            float rowStep = Sector34MapContext ? 1f / Mathf.Max(1, Mathf.CeilToInt(32f / columns)) : gridTop / 4f;
            Vector2 min = new Vector2(column / (float)columns + horizontalInset,
                gridTop - (row + 1) * rowStep + verticalInset);
            Vector2 max = new Vector2((column + 1) / (float)columns - horizontalInset,
                gridTop - row * rowStep - verticalInset);
            bool isCurrent = IsCurrentLocation(definition);
            bool frontier = string.Equals(definition.LocationId, DynastyDistrictCatalog.WastelandEntryId,
                StringComparison.Ordinal);
            Color accent = frontier
                ? new Color(0.77f, 0.56f, 0.62f, 1f)
                : DynastyOrbitCatalog.GetBeltColor(definition.Belt);

            Image card = CreateImage(parent, "SectorCard_" + definition.LocationId.Replace('/', '-'),
                normalSurface != null ? Color.white : new Color(0.055f, 0.105f, 0.15f, 0.98f));
            card.sprite = normalSurface;
            if (normalSurface != null) card.type = Image.Type.Sliced;
            SetAnchors(card.rectTransform, min, max);
            Outline outline = card.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(accent.r, accent.g, accent.b, 0.34f);
            outline.effectDistance = new Vector2(1f, -1f);
            RememberAtlasMarker(definition, outline);

            Button button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = card;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.selectedColor = Color.white;
            button.colors = colors;

            Image beltLine = CreateImage(card.rectTransform, "BeltAccent", accent);
            SetAnchors(beltLine.rectTransform, new Vector2(.08f, .972f), new Vector2(.92f, .993f));
            beltLine.raycastTarget = false;

            string sectorCaption = frontier
                ? GameLocalization.Text("dlw.atlas.danger")
                : "№ " + definition.LocationId;
            TMP_Text number = CreateText(card.rectTransform, "SectorNumber", sectorCaption, 15f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            SetAnchors(number.rectTransform, new Vector2(.06f, .80f), new Vector2(.62f, .96f));
            number.color = accent;
            number.enableAutoSizing = true;
            number.fontSizeMin = 10f;
            number.fontSizeMax = 15f;

            Sprite artworkSprite = LoadImperialCardArtwork(definition) ?? LoadMapArtwork(definition);
            Image artwork = CreateImage(card.rectTransform, "SectorArtwork", Color.white);
            artwork.sprite = artworkSprite;
            artwork.preserveAspect = true;
            artwork.raycastTarget = false;
            SetAnchors(artwork.rectTransform, new Vector2(.16f, .27f), new Vector2(.84f, .80f));
            artwork.gameObject.SetActive(artworkSprite != null);

            TMP_Text title = CreateText(card.rectTransform, "SectorTitle", GetMapShortTitle(definition), 21f,
                FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchors(title.rectTransform, new Vector2(.055f, .035f), new Vector2(.945f, .27f));
            title.color = new Color(.89f, .93f, .96f, 1f);
            title.textWrappingMode = TextWrappingModes.Normal;
            title.enableAutoSizing = true;
            title.fontSizeMin = 12f;
            title.fontSizeMax = 21f;
            if (Sector34MapContext)
            {
                ApplySector34MapSurface(card);
                number.fontSizeMin = 20f; number.fontSizeMax = 26f;
                title.fontSizeMin = 22f; title.fontSizeMax = 30f;
                title.color = new Color(.89f,.85f,.78f,1f);
            }
            title.raycastTarget = false;

            if (isCurrent)
                BuildCurrentSectorBadge(card.rectTransform);

            DynastyOrbitNodeDefinition captured = definition;
            button.onClick.AddListener(() => OpenSectorDetails(captured));
            nodeVisuals.Add(new OrbitNodeVisual(definition.LocationId, definition.SceneName, card, outline,
                accent, isCurrent, normalSurface, selectedSurface, true, title));
        }

        private void BuildCurrentSectorBadge(RectTransform parent)
        {
            Sprite badgeSprite = LoadLargestSprite(CurrentBadgeResourcePath);
            Image badge = CreateImage(parent, "CurrentLocationBadge",
                badgeSprite != null ? Color.white : new Color(.26f, .24f, .18f, .98f));
            badge.sprite = badgeSprite;
            badge.raycastTarget = false;
            SetAnchors(badge.rectTransform, new Vector2(.64f, .80f), new Vector2(.96f, .965f));
            TMP_Text label = CreateText(badge.rectTransform, "Label", GameLocalization.Text("dlw.atlas.here"),
                13f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(label.rectTransform, new Vector2(.05f, .06f), new Vector2(.95f, .94f));
            label.color = new Color(1f, .86f, .62f, 1f);
            label.enableAutoSizing = true;
            label.fontSizeMin = 8f;
            label.fontSizeMax = 13f;
            label.raycastTarget = false;
        }

        private void BuildSectorLegendCard(int index, Sprite normalSurface, RectTransform parent, int columns)
        {
            int column = index % columns;
            int row = index / columns;
            float gridTop = Sector34MapContext ? 1f : .935f;
            float rowStep = Sector34MapContext ? 1f / Mathf.Max(1, Mathf.CeilToInt(32f / columns)) : gridTop / 4f;
            Image legend = CreateImage(parent, "SectorBeltLegend",
                normalSurface != null ? new Color(.72f, .8f, .86f, 1f) : new Color(.035f, .075f, .11f, .96f));
            legend.sprite = normalSurface;
            if (normalSurface != null) legend.type = Image.Type.Sliced;
            SetAnchors(legend.rectTransform,
                new Vector2(column / (float)columns + .0032f, gridTop - (row + 1) * rowStep + .007f),
                new Vector2((column + 1) / (float)columns - .0032f, gridTop - row * rowStep - .007f));
            legend.raycastTarget = false;

            TMP_Text heading = CreateText(legend.rectTransform, "Heading", GameLocalization.Text("dlw.atlas.empire"),
                14f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(heading.rectTransform, new Vector2(.07f, .76f), new Vector2(.93f, .95f));
            heading.color = new Color(.7f, .82f, .88f, 1f);
            heading.enableAutoSizing = true;
            heading.fontSizeMin = 9f;
            heading.fontSizeMax = 14f;
            if (Sector34MapContext)
            {
                ApplySector34MapSurface(legend);
                heading.fontSizeMin = 20f; heading.fontSizeMax = 26f;
                heading.color = new Color(.82f,.66f,.43f,1f);
            }

            DynastyOrbitBelt[] belts =
            {
                DynastyOrbitBelt.Imperial, DynastyOrbitBelt.Civic,
                DynastyOrbitBelt.Defense, DynastyOrbitBelt.Outer
            };
            for (int i = 0; i < belts.Length; i++)
            {
                float yMax = .72f - i * .16f;
                Color color = DynastyOrbitCatalog.GetBeltColor(belts[i]);
                Image dot = CreateImage(legend.rectTransform, "BeltDot_" + belts[i], color);
                dot.sprite = GetBioDomeCircleSprite();
                dot.raycastTarget = false;
                SetAnchors(dot.rectTransform, new Vector2(.08f, yMax - .095f), new Vector2(.12f, yMax - .055f));
                TMP_Text label = CreateText(legend.rectTransform, "Belt_" + belts[i],
                    DynastyOrbitCatalog.GetBeltTitle(belts[i]), 12f, FontStyles.Normal, TextAlignmentOptions.Left);
                SetAnchors(label.rectTransform, new Vector2(.16f, yMax - .13f), new Vector2(.93f, yMax));
                label.color = new Color(.72f, .79f, .84f, 1f);
                label.enableAutoSizing = true;
                label.fontSizeMin = 7f;
                label.fontSizeMax = 12f;
                if (Sector34MapContext)
                {
                    label.fontSizeMin = 17f; label.fontSizeMax = 22f;
                    label.color = new Color(.89f,.85f,.78f,1f);
                }
                label.raycastTarget = false;
            }
        }

        private void OpenSectorDetails(DynastyOrbitNodeDefinition definition)
        {
            if (atlasOverviewScroll != null)
                atlasOverviewScrollPosition = atlasOverviewScroll.verticalNormalizedPosition;
            if (atlasDetailsOpen && !string.IsNullOrEmpty(focusedAtlasSector.LocationId) &&
                !string.Equals(focusedAtlasSector.LocationId, definition.LocationId, StringComparison.Ordinal))
            {
                SaveDetailScroll(focusedAtlasSector);
                atlasDetailHistory.Push(focusedAtlasSector);
            }
            SelectNode(definition);
            BuildSectorDetails(definition);
        }

        private void ReturnFromSectorDetails()
        {
            SaveDetailScroll(focusedAtlasSector);
            if (atlasDetailHistory.Count > 0)
            {
                DynastyOrbitNodeDefinition previous = atlasDetailHistory.Pop();
                SelectNode(previous);
                BuildSectorDetails(previous);
                return;
            }
            ShowAtlasOverview();
        }

        private void SaveDetailScroll(DynastyOrbitNodeDefinition sector)
        {
            if (string.IsNullOrEmpty(sector.LocationId)) return;
            atlasDetailScroll[sector.SceneName + "|" + sector.LocationId] = (
                atlasDescriptionScroll != null ? atlasDescriptionScroll.verticalNormalizedPosition : 1f,
                atlasConnectionsScroll != null ? atlasConnectionsScroll.verticalNormalizedPosition : 1f);
        }

        private void BuildSectorDetails(DynastyOrbitNodeDefinition definition)
        {
            ClearAtlasMap();
            atlasOverview = false;
            atlasDetailsOpen = true;
            focusedAtlasSector = definition;
            if (mapHeading != null)
                mapHeading.text = GetMapShortTitle(definition);
            AtlasSectorTheme theme = ResolveSectorTheme(definition);
            if (safeAreaRoot != null)
            {
                Image outerFrame = safeAreaRoot.Find("ImperialAtlasFrame")?.GetComponent<Image>();
                ApplyAtlasSurface(outerFrame, theme.WindowSurface);
                Image header = safeAreaRoot.Find("AtlasHeader")?.GetComponent<Image>();
                ApplyAtlasSurface(header, theme.PanelSurface);
            }

            Image themedFrame = CreateImage(mapRoot, "SectorDetailsFrame", theme.PanelTint);
            ApplyAtlasSurface(themedFrame, theme.WindowSurface);
            Stretch(themedFrame.rectTransform);
            themedFrame.raycastTarget = false;

            Button detailsBack = AtlasButton(mapRoot, "ReturnToSectorGrid", GameLocalization.Text("dlw.atlas.back"),
                ReturnFromSectorDetails, new Vector2(.006f,.86f), new Vector2(.19f,.985f));
            detailsBack.image.color = theme.PanelTint;
            ApplyAtlasSurface(detailsBack.image, theme.PanelSurface);
            TMP_Text detailsBackText = detailsBack.GetComponentInChildren<TMP_Text>();
            if (detailsBackText != null) detailsBackText.color = theme.Primary;
            TMP_Text meta = CreateText(mapRoot, "DetailsMeta",
                "№ " + definition.LocationId + " · " + DynastyOrbitCatalog.GetBeltTitle(definition.Belt),
                18f, FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
            SetAnchors(meta.rectTransform, new Vector2(.215f,.875f), new Vector2(.78f,.97f));
            meta.color = theme.Muted;
            meta.enableAutoSizing = true;
            meta.fontSizeMin = 13f;
            meta.fontSizeMax = 18f;
            if (Sector34MapContext) { meta.fontSizeMin = 22f; meta.fontSizeMax = 30f; }

            Image hero = CreateImage(mapRoot, "SectorDetailsHero", theme.PanelTint);
            ApplyAtlasSurface(hero, theme.SelectedPanelSurface);
            SetAnchors(hero.rectTransform, new Vector2(.006f,.02f), new Vector2(.30f,.82f));
            Image heroWell = CreateImage(hero.rectTransform, "HeroArtworkWell", theme.PanelTint);
            ApplyAtlasSurface(heroWell, theme.HeroSurface);
            SetAnchors(heroWell.rectTransform, new Vector2(.055f,.38f), new Vector2(.945f,.90f));
            heroWell.raycastTarget = false;
            Image artwork = CreateImage(heroWell.rectTransform, "SectorArtwork", Color.white);
            artwork.sprite = LoadMapArtwork(definition);
            artwork.preserveAspect = true;
            artwork.raycastTarget = false;
            SetAnchors(artwork.rectTransform, new Vector2(.09f,.09f), new Vector2(.91f,.91f));
            artwork.gameObject.SetActive(artwork.sprite != null);
            TMP_Text sectorId = CreateText(hero.rectTransform, "SectorId", "№ " + definition.LocationId, 29f,
                FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            SetAnchors(sectorId.rectTransform, new Vector2(.065f,.90f), new Vector2(.48f,.985f));
            sectorId.color = theme.Accent;
            TMP_Text heroTitle = CreateText(hero.rectTransform, "SectorTitle", GetMapShortTitle(definition), 30f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(heroTitle.rectTransform, new Vector2(.055f,.20f), new Vector2(.945f,.35f));
            heroTitle.color = theme.Primary;
            heroTitle.enableAutoSizing = true;
            heroTitle.fontSizeMin = 20f;
            heroTitle.fontSizeMax = 30f;
            if (Sector34MapContext) { heroTitle.fontSizeMin = 28f; heroTitle.fontSizeMax = 40f; }
            TMP_Text heroBelt = CreateText(hero.rectTransform, "SectorBelt",
                DynastyOrbitCatalog.GetBeltTitle(definition.Belt), 18f,
                FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchors(heroBelt.rectTransform, new Vector2(.07f,.07f), new Vector2(.93f,.19f));
            heroBelt.color = theme.Muted;
            heroBelt.enableAutoSizing = true;
            heroBelt.fontSizeMin = 12f;
            heroBelt.fontSizeMax = 18f;
            if (Sector34MapContext) { heroBelt.fontSizeMin = 22f; heroBelt.fontSizeMax = 30f; }
            if (IsCurrentLocation(definition))
            {
                BuildCurrentSectorBadge(hero.rectTransform);
                RectTransform badge = hero.rectTransform.Find("CurrentLocationBadge") as RectTransform;
                if (badge != null)
                    SetAnchors(badge, new Vector2(.60f,.90f), new Vector2(.95f,.985f));
            }

            Image about = CreateImage(mapRoot, "SectorDetailsAbout", theme.PanelTint);
            ApplyAtlasSurface(about, theme.PanelSurface);
            SetAnchors(about.rectTransform, new Vector2(.32f,.52f), new Vector2(.994f,.82f));
            TMP_Text aboutTitle = CreateText(about.rectTransform, "Heading",
                GameLocalization.Text("dlw.hud.sector_info"), 29f,
                FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            SetAnchors(aboutTitle.rectTransform, new Vector2(.035f,.72f), new Vector2(.96f,.94f));
            aboutTitle.color = theme.Accent;
            if (Sector34MapContext) { aboutTitle.fontSizeMin = 30f; aboutTitle.fontSizeMax = 40f; aboutTitle.enableAutoSizing = true; }
            Image aboutViewport = CreateImage(about.rectTransform, "DescriptionViewport", Color.clear);
            SetAnchors(aboutViewport.rectTransform, new Vector2(.035f,.08f), new Vector2(.965f,.70f));
            aboutViewport.raycastTarget = true;
            aboutViewport.gameObject.AddComponent<RectMask2D>();
            TMP_Text description = CreateText(aboutViewport.rectTransform, "Description",
                selectedRoleText != null ? selectedRoleText.text : GetMapDescription(definition), 21f,
                FontStyles.Normal, TextAlignmentOptions.TopLeft);
            description.rectTransform.anchorMin = new Vector2(0f, 1f);
            description.rectTransform.anchorMax = Vector2.one;
            description.rectTransform.pivot = new Vector2(.5f, 1f);
            description.rectTransform.anchoredPosition = Vector2.zero;
            description.rectTransform.sizeDelta = Vector2.zero;
            description.textWrappingMode = TextWrappingModes.Normal;
            description.overflowMode = TextOverflowModes.Overflow;
            description.color = theme.Primary;
            if (Sector34MapContext)
            {
                description.fontSize = 30f;
                description.enableAutoSizing = false;
            }
            ContentSizeFitter descriptionFitter = description.gameObject.AddComponent<ContentSizeFitter>();
            descriptionFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ScrollRect descriptionScroll = aboutViewport.gameObject.AddComponent<ScrollRect>();
            descriptionScroll.viewport = aboutViewport.rectTransform;
            descriptionScroll.content = description.rectTransform;
            descriptionScroll.horizontal = false;
            descriptionScroll.movementType = ScrollRect.MovementType.Clamped;
            descriptionScroll.scrollSensitivity = 24f;
            atlasDescriptionScroll = descriptionScroll;

            BuildSectorDetailConnections(definition, theme);
            if (atlasDetailScroll.TryGetValue(definition.SceneName + "|" + definition.LocationId, out var savedScroll))
            {
                Canvas.ForceUpdateCanvases();
                atlasDescriptionScroll.verticalNormalizedPosition = savedScroll.description;
                if (atlasConnectionsScroll != null)
                    atlasConnectionsScroll.verticalNormalizedPosition = savedScroll.connections;
            }
            if (selectionActionRoot != null)
                selectionActionRoot.gameObject.SetActive(true);
            if (connectionsButton != null)
                connectionsButton.gameObject.SetActive(false);
        }

        private void BuildSectorDetailConnections(DynastyOrbitNodeDefinition sector, AtlasSectorTheme theme)
        {
            Image panel = CreateImage(mapRoot, "SectorDetailsConnections", theme.PanelTint);
            ApplyAtlasSurface(panel, theme.PanelSurface);
            SetAnchors(panel.rectTransform, new Vector2(.32f,.02f), new Vector2(.994f,.49f));
            TMP_Text heading = CreateText(panel.rectTransform, "Heading",
                GameLocalization.Text("dlw.atlas.connections"), 29f,
                FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            SetAnchors(heading.rectTransform, new Vector2(.035f,.78f), new Vector2(.96f,.95f));
            heading.color = theme.Accent;
            if (Sector34MapContext) { heading.fontSizeMin = 30f; heading.fontSizeMax = 40f; heading.enableAutoSizing = true; }

            Image viewport = CreateImage(panel.rectTransform, "ConnectionsViewport", Color.clear);
            SetAnchors(viewport.rectTransform, new Vector2(.025f,.06f), new Vector2(.975f,.76f));
            viewport.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = new GameObject("Connections", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(viewport.rectTransform, false);
            content.anchorMin = new Vector2(0f,1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(.5f,1f);
            content.anchoredPosition = Vector2.zero;
            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            atlasConnectionsScroll = scroll;

            HashSet<string> seen = new HashSet<string>();
            int count = 0;
            float rowHeight = Sector34MapContext ? 260f : 154f;
            foreach (DLWOrbitalRoute route in DLWOrbitalRouteCatalog.GetRoutes(sector.SceneName, sector.LocationId))
            {
                if (!DynastyOrbitCatalog.TryResolveOnlineNode(route.DestinationScene,
                        route.DestinationEntryNode, out DynastyOrbitNodeDefinition destination) ||
                    destination.LocationId == sector.LocationId || !seen.Add(destination.LocationId))
                    continue;

                int columns = Sector34MapContext ? 2 : 3;
                int column = count % columns;
                int row = count / columns;
                DLWTransitAccessDecision decision = DLWImperialTransitAccess.Evaluate(
                    sector.SceneName, sector.LocationId, route.DestinationScene, route.DestinationEntryNode);
                bool available = Application.CanStreamedLevelBeLoaded(route.DestinationScene) && decision.IsAllowed;
                Image card = CreateImage(content, "Connection_" + destination.LocationId, theme.PanelTint);
                ApplyAtlasSurface(card, theme.PanelSurface);
                card.rectTransform.anchorMin = new Vector2(column / (float)columns + .008f, 1f);
                card.rectTransform.anchorMax = new Vector2((column + 1) / (float)columns - .008f, 1f);
                card.rectTransform.pivot = new Vector2(.5f,1f);
                card.rectTransform.sizeDelta = new Vector2(0f, rowHeight - 8f);
                card.rectTransform.anchoredPosition = new Vector2(0f, -row * rowHeight);
                Button button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = card;
                DynastyOrbitNodeDefinition captured = destination;
                button.onClick.AddListener(() => OpenSectorDetails(captured));
                Image icon = CreateImage(card.rectTransform, "SectorArtwork", Color.white);
                icon.sprite = LoadMapArtwork(destination);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                SetAnchors(icon.rectTransform, Sector34MapContext ? new Vector2(.035f,.18f) : new Vector2(.07f,.40f),
                    Sector34MapContext ? new Vector2(.27f,.88f) : new Vector2(.93f,.92f));
                icon.gameObject.SetActive(icon.sprite != null);
                TMP_Text title = CreateText(card.rectTransform, "Title", GetMapShortTitle(destination), 22f,
                    FontStyles.Normal, TextAlignmentOptions.Center);
                SetAnchors(title.rectTransform, Sector34MapContext ? new Vector2(.31f,.60f) : new Vector2(.05f,.18f),
                    Sector34MapContext ? new Vector2(.96f,.95f) : new Vector2(.95f,.40f));
                title.color = theme.Primary;
                title.enableAutoSizing = true;
                title.fontSizeMin = 14f;
                title.fontSizeMax = 22f;
                if (Sector34MapContext) { title.fontSizeMin = 28f; title.fontSizeMax = 32f; }
                string status = !Application.CanStreamedLevelBeLoaded(route.DestinationScene)
                    ? GameLocalization.Text("dlw.atlas.unavailable")
                    : !string.IsNullOrWhiteSpace(decision.Status)
                        ? DLWTransitGateText.Localize(decision.Status)
                        : GameLocalization.Text(available ? "dlw.atlas.route_open" : "dlw.atlas.route_locked");
                TMP_Text state = CreateText(card.rectTransform, "Status", status, 15f,
                    FontStyles.Normal, TextAlignmentOptions.Center);
                SetAnchors(state.rectTransform, Sector34MapContext ? new Vector2(.31f,.08f) : new Vector2(.04f,.025f),
                    Sector34MapContext ? new Vector2(.96f,.58f) : new Vector2(.96f,.18f));
                state.color = available ? theme.Accent : new Color(.86f,.65f,.52f,1f);
                state.enableAutoSizing = true;
                state.fontSizeMin = 10f;
                state.fontSizeMax = 15f;
                if (Sector34MapContext)
                {
                    state.enableAutoSizing = false;
                    state.fontSize = 28f;
                    state.textWrappingMode = TextWrappingModes.Normal;
                    state.overflowMode = TextOverflowModes.Ellipsis;
                }
                count++;
            }
            int rows = Mathf.Max(1, Mathf.CeilToInt(count / (Sector34MapContext ? 2f : 3f)));
            content.sizeDelta = new Vector2(0f, rows * rowHeight);
            if (count == 0)
            {
                TMP_Text empty = CreateText(panel.rectTransform, "NoConnections",
                    GameLocalization.Text("dlw.atlas.no_connections"), 21f,
                    FontStyles.Normal, TextAlignmentOptions.Center);
                SetAnchors(empty.rectTransform, new Vector2(.08f,.25f), new Vector2(.92f,.65f));
                empty.color = theme.Muted;
            }
        }

        private static IEnumerable<DynastyOrbitNodeDefinition> AtlasSectors()
        {
            yield return DynastyOrbitCatalog.Capital;
            foreach (var sector in DynastyOrbitCatalog.Nodes) yield return sector;
            foreach (var sector in DynastyOrbitCatalog.FrontierNodes) yield return sector;
        }

        private void ClearAtlasMap()
        {
            for (int i = mapRoot.childCount - 1; i >= 0; i--)
            {
                var child = mapRoot.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
            atlasMarkers.Clear();
            nodeVisuals.Clear();
        }

        private void AddAtlasZoom()
        {
            if (atlasOverview) return;
            AtlasButton(mapRoot, "ReturnToSectorCards", GameLocalization.Text("dlw.atlas.back"),
                ShowAtlasOverview, new Vector2(.025f,.865f), new Vector2(.31f,.995f));
        }

        private void FocusAtlasSector(DynastyOrbitNodeDefinition sector, bool select = true)
        {
            ClearAtlasMap();
            atlasOverview = false;
            atlasDetailsOpen = false;
            focusedAtlasSector = sector;
            if (mapHeading != null)
                mapHeading.text = GetMapShortTitle(sector);
            bool here = IsCurrentLocation(sector);
            Color color = here ? Gold : Ice;
            Image focus = CreateImage(mapRoot, "FocusedSector", new Color(.025f,.05f,.08f,.96f));
            DLWPhoneHudStyle.GlassPanel(focus, 28f);
            SetAnchors(focus.rectTransform, new Vector2(.025f, here ? -.20f : .025f), new Vector2(.47f,.84f));
            focus.raycastTarget = false;

            Image artwork = CreateImage(focus.rectTransform, "SectorArtwork", Color.white);
            artwork.sprite = LoadMapArtwork(sector) ?? DLWPhoneHudStyle.GetIcon("map");
            artwork.preserveAspect = true;
            artwork.raycastTarget = false;
            SetAnchors(artwork.rectTransform, new Vector2(.08f,.32f), new Vector2(.92f,.92f));
            var title = DLWObjectWindowUi.Label(focus.rectTransform, "SectorTitle", GetMapShortTitle(sector), 50f,
                new Vector2(.06f,.20f), new Vector2(.94f,.34f));
            title.alignment = TextAlignmentOptions.Center;
            title.color = color;
            if (here)
            {
                var location = DLWObjectWindowUi.Label(focus.rectTransform, "CurrentSector",
                    GameLocalization.Text("dlw.atlas.here"), 26f, new Vector2(.06f,.89f), new Vector2(.94f,.99f));
                location.alignment = TextAlignmentOptions.Center;
                location.color = Gold;
            }
            else if (!string.IsNullOrEmpty(currentAtlasSector.LocationId))
            {
                AtlasButton(mapRoot, "FocusCurrentSector", GameLocalization.Text("dlw.atlas.here"),
                    () => FocusAtlasSector(currentAtlasSector), new Vector2(.35f,.865f), new Vector2(.60f,.995f));
            }

            if (here)
            {
                var description = DLWObjectWindowUi.Label(focus.rectTransform, "SectorDescription",
                    GetMapDescription(sector), 30f, new Vector2(.08f,.04f), new Vector2(.92f,.20f));
                description.alignment = TextAlignmentOptions.Center;
                description.textWrappingMode = TextWrappingModes.Normal;
            }

            BuildAtlasConnections(sector, here ? -.20f : .025f);
            AddAtlasZoom();
            if (select) SelectNode(sector);
        }

        private void BuildAtlasConnections(DynastyOrbitNodeDefinition sector, float bottom)
        {
            var panel = CreateImage(mapRoot, "ConnectionsPanel", Color.white);
            DLWPhoneHudStyle.GlassPanel(panel, 28f);
            panel.raycastTarget = false;
            SetAnchors(panel.rectTransform, new Vector2(.49f,bottom), new Vector2(.985f,.84f));
            var heading = DLWObjectWindowUi.Label(mapRoot, "ConnectionsTitle",
                GameLocalization.Text("dlw.atlas.connections"), 36f,
                new Vector2(.52f,.715f), new Vector2(.96f,.83f));
            heading.color = Gold;
            heading.alignment = TextAlignmentOptions.MidlineLeft;

            var viewport = CreateImage(mapRoot, "ConnectionsViewport", Color.clear);
            SetAnchors(viewport.rectTransform, new Vector2(.505f,bottom + .035f), new Vector2(.97f,.70f));
            viewport.gameObject.AddComponent<RectMask2D>();
            var rows = new GameObject("Connections", typeof(RectTransform)).GetComponent<RectTransform>();
            rows.SetParent(viewport.transform, false);
            rows.anchorMin = new Vector2(0f,1f);
            rows.anchorMax = Vector2.one;
            rows.pivot = new Vector2(.5f,1f);
            rows.anchoredPosition = Vector2.zero;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform;
            scroll.content = rows;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            var seen = new HashSet<string>();
            const float rowHeight = 140f;
            int count = 0;
            foreach (var route in DLWOrbitalRouteCatalog.GetRoutes(sector.SceneName, sector.LocationId))
            {
                if (!DynastyOrbitCatalog.TryResolveOnlineNode(route.DestinationScene, route.DestinationEntryNode, out var destination)
                    || destination.LocationId == sector.LocationId || !seen.Add(destination.LocationId)) continue;

                bool available = Application.CanStreamedLevelBeLoaded(route.DestinationScene) &&
                    DLWImperialTransitAccess.Evaluate(sector.SceneName, sector.LocationId,
                        route.DestinationScene, route.DestinationEntryNode).IsAllowed;
                var row = new GameObject("Route_" + destination.LocationId, typeof(RectTransform)).GetComponent<RectTransform>();
                row.SetParent(rows, false);
                row.anchorMin = new Vector2(0f,1f);
                row.anchorMax = Vector2.one;
                row.offsetMin = new Vector2(0f,-rowHeight * (count + 1));
                row.offsetMax = new Vector2(0f,-rowHeight * count);
                count++;
                var button = DLWObjectWindowUi.StationMenuCard(row, "Destination", GetMapShortTitle(destination),
                    GameLocalization.Text(available ? "dlw.atlas.route_open" : "dlw.atlas.route_locked"),
                    available ? "navigation" : "locked", () => FocusAtlasSector(destination), .06f, .95f);
                DLWPhoneHudStyle.GlassPanel(button.image, 15f);
                var caption = button.GetComponentInChildren<TMP_Text>();
                DLWMarketUi.SetAnchors(caption.rectTransform, new Vector2(.22f,.46f), new Vector2(.87f,.91f));
                caption.fontSizeMax = 39f;
                caption.fontSizeMin = 25f;
                var surface = button.image.rectTransform;
                var sectorArt = surface.Find("PhoneHudIcon")?.GetComponent<Image>();
                if (sectorArt != null)
                {
                    sectorArt.sprite = LoadMapArtwork(destination) ?? DLWPhoneHudStyle.GetIcon("map");
                    sectorArt.color = Color.white;
                    DLWMarketUi.SetAnchors(sectorArt.rectTransform, new Vector2(.035f,.10f), new Vector2(.19f,.90f));
                }
                if (surface.Find("Description")?.GetComponent<TMP_Text>() is TMP_Text routeStatus)
                {
                    routeStatus.color = available ? Ice : Gold;
                    DLWMarketUi.SetAnchors(routeStatus.rectTransform, new Vector2(.22f,.08f), new Vector2(.86f,.45f));
                    routeStatus.fontSizeMin = 22f;
                    routeStatus.fontSizeMax = 29f;
                }
                var chevron = DLWObjectWindowUi.Label(surface, "BrowseSector", "›", 47f,
                    new Vector2(.86f,.16f), new Vector2(.97f,.84f));
                chevron.alignment = TextAlignmentOptions.Center;
                chevron.color = Ice;
                chevron.raycastTarget = false;
            }
            rows.sizeDelta = new Vector2(0f,rowHeight * count);
            if (count == 0)
                DLWObjectWindowUi.Label(mapRoot, "NoConnections", GameLocalization.Text("dlw.atlas.no_connections"),
                    23f, new Vector2(.54f,.60f), new Vector2(.96f,.77f));
        }

        private void BuildCapitalCitadelAnchor()
        {
            DynastyOrbitNodeDefinition capital = DynastyOrbitCatalog.Capital;
            Color accent = DynastyOrbitCatalog.GetBeltColor(DynastyOrbitBelt.Core);
            Sprite citadelSprite = LoadMapArtwork(capital);
            Image anchor = CreateImage(mapRoot, "CapitalCitadelAnchor", citadelSprite != null ? Color.white : new Color(0.025f, 0.035f, 0.065f, 0.96f));
            SetAnchored(anchor.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(160f, 128f), Vector2.zero, new Vector2(0.5f, 0.5f));
            anchor.sprite = citadelSprite;
            anchor.preserveAspect = citadelSprite != null;
            Outline outline = anchor.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(accent.r, accent.g, accent.b, IsCurrentLocation(capital) ? 0.8f : 0.18f);
            outline.effectDistance = new Vector2(1f, -1f);

            RememberAtlasMarker(capital, outline);

            if (citadelSprite == null)
                Debug.LogError("[DynastyLegacy] Imperial Citadel map icon is missing: " + ImperialCitadelMapIconResourcePath);

            Button button = anchor.gameObject.AddComponent<Button>();
            button.targetGraphic = anchor;
            button.onClick.AddListener(() => SelectNode(capital));

            TMP_Text number = CreateText(anchor.rectTransform, "LocationNumber", GameLocalization.Text("dlw.atlas.1"), 21f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchored(number.rectTransform, new Vector2(0.5f, 0f), new Vector2(150f, 28f), new Vector2(0f, -8f), new Vector2(0.5f, 1f));
            number.color = new Color(1f, 0.9f, 0.58f, 1f);
        }

        private void CreateOrbitNode(DynastyOrbitNodeDefinition definition, Vector2? forcedAnchor = null,
            bool frontierNode = false, Action open = null)
        {
            Vector2 radius = GetBeltRadius(definition.Belt);
            // Presentation-only spacing; catalog angles, route IDs and world topology stay canonical.
            float displayAngle = definition.LocationId == "35" ? 19f : definition.LocationId == "3" ? 40f : definition.Angle;
            float radians = displayAngle * Mathf.Deg2Rad;
            Vector2 anchor = forcedAnchor ??
                new Vector2(0.5f + Mathf.Cos(radians) * radius.x, 0.5f + Mathf.Sin(radians) * radius.y);
            Color accent = frontierNode
                ? new Color(0.42f, 0.78f, 1f, 1f)
                : DynastyOrbitCatalog.GetBeltColor(definition.Belt);

            Image hitArea = CreateImage(mapRoot, "Node_" + definition.LocationId + "_" + definition.SceneName,
                new Color(0.016f, 0.032f, 0.045f, 0.96f));
            hitArea.sprite = GetBioDomeCircleSprite();
            SetAnchored(hitArea.rectTransform, anchor, new Vector2(58f, 58f), Vector2.zero, new Vector2(0.5f, 0.5f));
            Outline outline = hitArea.gameObject.AddComponent<Outline>();
            bool isCurrentLocation = IsCurrentLocation(definition);
            outline.effectColor = isCurrentLocation ? new Color(1f, 0.86f, 0.35f, 1f) : new Color(accent.r, accent.g, accent.b, 0.3f);
            outline.effectDistance = isCurrentLocation ? new Vector2(2f, -2f) : new Vector2(0.7f, -0.7f);

            RememberAtlasMarker(definition, outline);

            Button button = hitArea.gameObject.AddComponent<Button>();
            button.targetGraphic = hitArea;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.22f, 1.22f, 1.22f, 1f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            colors.selectedColor = colors.highlightedColor;
            button.colors = colors;

            Sprite artwork = LoadMapArtwork(definition);
            if (artwork != null)
            {
                Image icon = CreateImage(hitArea.rectTransform, "SectorArtwork", Color.white);
                icon.sprite = artwork;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                SetCentered(icon.rectTransform, new Vector2(56f, 56f), Vector2.zero);
            }
            else
                BuildStructureVisual(hitArea.rectTransform, definition.Structure, accent);
            TMP_Text label = CreateText(hitArea.rectTransform, "MarkerLabel", GetMapShortTitle(definition),
                19f, FontStyles.Bold, TextAlignmentOptions.Center);
            bool axial = Mathf.Abs(Mathf.Cos(radians)) < 0.06f && !forcedAnchor.HasValue;
            if (axial || definition.LocationId == "35" || definition.LocationId == "14")
            {
                SetAnchored(label.rectTransform, new Vector2(1f, 0.5f), new Vector2(150f, 30f), new Vector2(10f, 0f), new Vector2(0f, 0.5f));
                label.alignment = TextAlignmentOptions.Left;
            }
            else if (definition.LocationId == "3" || definition.LocationId == "6")
                SetAnchored(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(158f, 29f), new Vector2(0f, 5f), new Vector2(0.5f, 0f));
            else
                SetAnchored(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(158f, 29f), new Vector2(0f, -5f), new Vector2(0.5f, 1f));
            label.color = new Color(.91f,.95f,.98f);
            label.enableAutoSizing = true;
            label.fontSizeMin = 15f;
            label.fontSizeMax = 19f;
            var backing = CreateImage(hitArea.rectTransform, "LabelBacking", new Color(.015f,.027f,.044f,.90f));
            backing.raycastTarget = false;
            backing.rectTransform.SetSiblingIndex(label.rectTransform.GetSiblingIndex());
            backing.rectTransform.anchorMin = backing.rectTransform.anchorMax = label.rectTransform.anchorMin;
            backing.rectTransform.pivot = label.rectTransform.pivot;
            backing.rectTransform.anchoredPosition = label.rectTransform.anchoredPosition;
            backing.rectTransform.sizeDelta = new Vector2(Mathf.Min(label.preferredWidth + 12f, label.rectTransform.sizeDelta.x), 24f);

            if (isCurrentLocation)
            {
                Image dot = CreateImage(hitArea.rectTransform, "CurrentLocationMarker", Gold);
                dot.sprite = GetBioDomeCircleSprite(); dot.raycastTarget = false;
                SetAnchored(dot.rectTransform, new Vector2(0.85f, 0.85f), new Vector2(10f, 10f), Vector2.zero, new Vector2(0.5f, 0.5f));
                label.color = new Color(1f, 0.83f, 0.43f, 1f);
            }

            DynastyOrbitNodeDefinition captured = definition;
            button.onClick.AddListener(() =>
            {
                if (open != null) open();
                else SelectNode(captured);
            });
            nodeVisuals.Add(new OrbitNodeVisual(definition.LocationId, definition.SceneName, hitArea, outline, accent, isCurrentLocation));
        }

        private bool IsCurrentLocation(DynastyOrbitNodeDefinition definition)
        {
            bool sameScene = string.Equals(definition.SceneName, overlayCurrentScene, StringComparison.Ordinal);
            bool legacyBathsInsideGardens = string.Equals(overlayCurrentScene, DynastyDistrictCatalog.BathsScene, StringComparison.Ordinal)
                && string.Equals(definition.SceneName, DynastyDistrictCatalog.RecreationZoneScene, StringComparison.Ordinal);
            bool militaryInfirmaryInsideDistrict = string.Equals(overlayCurrentScene, DynastyDistrictCatalog.MilitaryInfirmaryScene, StringComparison.Ordinal)
                && string.Equals(definition.SceneName, DynastyDistrictCatalog.MilitaryDistrictScene, StringComparison.Ordinal);
            bool academyInteriorObject = (string.Equals(overlayCurrentScene, DynastyDistrictCatalog.SacredQuarterScene, StringComparison.Ordinal)
                || string.Equals(overlayCurrentScene, DynastyDistrictCatalog.TempleScene, StringComparison.Ordinal)
                || string.Equals(overlayCurrentScene, DynastyDistrictCatalog.AlchemyQuarterScene, StringComparison.Ordinal))
                && string.Equals(definition.SceneName, DynastyDistrictCatalog.AcademiesScene, StringComparison.Ordinal);
            if (!overlayMode || (!sameScene && !legacyBathsInsideGardens && !militaryInfirmaryInsideDistrict && !academyInteriorObject))
                return false;

            int sceneMatches = 0;
            for (int i = 0; i < DynastyOrbitCatalog.Nodes.Length; i++)
            {
                if (string.Equals(DynastyOrbitCatalog.Nodes[i].SceneName, overlayCurrentScene, StringComparison.Ordinal))
                    sceneMatches++;
            }
            return sceneMatches <= 1 || string.Equals(definition.LocationId, overlayCurrentEntryNode, StringComparison.Ordinal);
        }

        private static Sprite LoadMapArtwork(DynastyOrbitNodeDefinition node)
        {
            Sprite cardArtwork = LoadImperialCardArtwork(node);
            if (cardArtwork != null) return cardArtwork;
            string source = GetMapArtworkPath(node);
            if (string.IsNullOrEmpty(source)) return null;
            // Separate 256px imports keep the atlas from loading full-resolution world textures.
            return LoadLargestSprite("DynastyLegacy/UI/MapIcons/" + source.Substring(source.LastIndexOf('/') + 1));
        }

        private static Sprite LoadImperialCardArtwork(DynastyOrbitNodeDefinition node)
        {
            if (string.IsNullOrEmpty(node.LocationId)) return null;
            return LoadLargestSprite(ImperialCardAtlasResourcePath + "sector-" +
                node.LocationId.Replace('/', '-'));
        }

        private static string GetMapArtworkPath(DynastyOrbitNodeDefinition node)
        {
            switch (node.LocationId)
            {
                case "1": return ImperialCitadelMapIconResourcePath;
                case "2": return "DynastyLegacy/dlw_imperial_knowledge_archive_v1";
                case "5": return "DynastyLegacy/dlw_imperial_chancellery_station_v1";
                case "6": return "DynastyLegacy/dlw_env_civilian_residential_v2";
                case "28": return "DynastyLegacy/dlw_currency_solar_v2";
                case "7": return "DynastyLegacy/dlw_market_exchange_station_v1";
                case "4": return "DynastyLegacy/dlw_military_tactical_center_v1";
                case "23": return "DynastyLegacy/dlw_env_military_bastion_v1";
                case "8": return "DynastyLegacy/dlw_imperial_science_center_v1";
                case "26": return "DynastyLegacy/dlw_imperial_techforge_drone_station_v2";
                case "14": return "DynastyLegacy/dlw_env_arena_leisure_v1";
                case "13/30": return "DynastyLegacy/dlw_white_circle_cathedral_v38";
                case "12": return "DynastyLegacy/dlw_residential_hive_dormitory_v1";
                case "11": return "DynastyLegacy/dlw_env_imperial_industrial_shipyard_v1";
                case "35": return "DynastyLegacy/dlw_engineering_local_transit_platform_v1";
                case "3": return "DynastyLegacy/dlw_storage_core_v06";
                case DynastyOrbitCatalog.LeftGuardEntryId:
                case DynastyOrbitCatalog.RightGuardEntryId:
                case DynastyOrbitCatalog.NorthGateEntryId: return "DynastyLegacy/dlw_argus_defense_garrison_v1";
                case DynastyOrbitCatalog.MainGateEntryId: return DLWOrbitalSceneLayout.StandardTransitGateMapResourcePath;
                case "29": return "DynastyLegacy/dlw_imperial_orbital_prison_v1";
                case "17": return "DynastyLegacy/dlw_env_industrial_shipyard_v1";
                case "16": return ResourceRefineryMapIconResourcePath;
                case "31": return IceStationMapIconResourcePath;
                case "33": return "DynastyLegacy/dlw_farmlands_food_station_v1";
                case "34": return SlumsHiveMapIconResourcePath;
                case "19": return "DynastyLegacy/dlw_carbon_depot_v1";
                case "20": return "DynastyLegacy/dlw_capital_spaceport_parking_v22";
                case "32": return "DynastyLegacy/dlw_env_caravan_hub_v1";
                case DynastyDistrictCatalog.WastelandEntryId: return "DynastyLegacy/dlw_corrosion_zero_ulcer_v1";
                default: return null;
            }
        }

        private static string GetMapShortTitle(DynastyOrbitNodeDefinition node)
        {
            string canonical = DLWSectorNavigationText.Title(node.SceneName, node.LocationId, null);
            if (!string.IsNullOrWhiteSpace(canonical)) return canonical;
            switch (node.LocationId)
            {
                case "1": return GameLocalization.Text("dlw.atlas.1");
                case "2": return GameLocalization.Text("dlw.atlas.2");
                case "5": return GameLocalization.Text("dlw.atlas.5");
                case "6": return GameLocalization.Text("dlw.atlas.6");
                case "28": return GameLocalization.Text("dlw.atlas.28");
                case "7": return GameLocalization.Text("dlw.atlas.7");
                case "4": return GameLocalization.Text("dlw.atlas.4");
                case "23": return GameLocalization.Text("dlw.atlas.23");
                case "8": return GameLocalization.Text("dlw.atlas.8");
                case "37": return GameLocalization.Text("dlw.atlas.37");
                case "26": return GameLocalization.Text("dlw.atlas.26");
                case "14": return GameLocalization.Text("dlw.atlas.14");
                case "13/30": return GameLocalization.Text("dlw.atlas.13/30");
                case "12": return GameLocalization.Text("dlw.atlas.12");
                case "11": return GameLocalization.Text("dlw.atlas.11");
                case "35": return GameLocalization.Text("dlw.atlas.35");
                case "3": return GameLocalization.Text("dlw.atlas.3");
                case "29": return GameLocalization.Text("dlw.atlas.29");
                case "17": return GameLocalization.Text("dlw.atlas.17");
                case "16": return GameLocalization.Text("dlw.atlas.16");
                case "31": return GameLocalization.Text("dlw.atlas.31");
                case "33": return GameLocalization.Text("dlw.atlas.33");
                case "34": return GameLocalization.Text("dlw.atlas.34");
                case "19": return GameLocalization.Text("dlw.sector.carbon_belt");
                case "20": return GameLocalization.Text("dlw.atlas.20");
                case "32": return GameLocalization.Text("dlw.atlas.32");
                case DynastyDistrictCatalog.WastelandEntryId: return GameLocalization.Text("dlw.atlas.waste");
                case "36": return GameLocalization.Text("dlw.atlas.nest_name");
                default: return IsArgusDefenseNode(node.LocationId) ? "ARGUS " + GetArgusMarkerLabel(node.LocationId) : node.Title;
            }
        }

        private static string GetMapDescription(DynastyOrbitNodeDefinition node)
        {
            switch (node.LocationId)
            {
                case "1": return GameLocalization.Text("dlw.atlas.sector_description_1");
                case "2": return GameLocalization.Text("dlw.atlas.sector_description_2");
                case "5": return GameLocalization.Text("dlw.atlas.sector_description_5");
                case "6": return GameLocalization.Text("dlw.atlas.sector_description_6");
                case "28": return GameLocalization.Text("dlw.atlas.sector_description_28");
                case "7": return GameLocalization.Text("dlw.atlas.sector_description_7");
                case "4": return GameLocalization.Text("dlw.atlas.sector_description_4");
                case "23": return GameLocalization.Text("dlw.atlas.sector_description_23");
                case "8": return GameLocalization.Text("dlw.atlas.sector_description_8");
                case "37": return GameLocalization.Text("dlw.atlas.sector_description_37");
                case "26": return GameLocalization.Text("dlw.atlas.sector_description_26");
                case "14": return GameLocalization.Text("dlw.atlas.sector_description_14");
                case "13/30": return GameLocalization.Text("dlw.atlas.sector_description_13_30");
                case "12": return GameLocalization.Text("dlw.atlas.sector_description_12");
                case "11": return GameLocalization.Text("dlw.atlas.sector_description_11");
                case "35": return GameLocalization.Text("dlw.atlas.sector_description_35");
                case "3": return GameLocalization.Text("dlw.atlas.sector_description_3");
                case "29": return GameLocalization.Text("dlw.atlas.sector_description_29");
                case "17": return GameLocalization.Text("dlw.atlas.sector_description_17");
                case "16": return GameLocalization.Text("dlw.atlas.sector_description_16");
                case "31": return GameLocalization.Text("dlw.atlas.sector_description_31");
                case "33": return GameLocalization.Text("dlw.atlas.sector_description_33");
                case "34": return GameLocalization.Text("dlw.atlas.slums_description");
                case "19": return GameLocalization.Text("dlw.atlas.sector_description_19");
                case "20": return GameLocalization.Text("dlw.atlas.sector_description_20");
                case "32": return GameLocalization.Text("dlw.atlas.sector_description_32");
                case DynastyDistrictCatalog.WastelandEntryId: return GameLocalization.Text("dlw.atlas.sector_description_wasteland");
                case "36": return GameLocalization.Text("dlw.atlas.nest_description");
                case DynastyOrbitCatalog.MainGateEntryId: return GameLocalization.Text("dlw.atlas.guard_prime");
                case DynastyOrbitCatalog.LeftGuardEntryId: return GameLocalization.Text("dlw.atlas.guard_vita");
                case DynastyOrbitCatalog.RightGuardEntryId: return GameLocalization.Text("dlw.atlas.guard_ferrum");
                case DynastyOrbitCatalog.NorthGateEntryId: return GameLocalization.Text("dlw.atlas.guard_cryo");
                default: return node.Role;
            }
        }

        private static bool IsArgusDefenseNode(string locationId)
        {
            return string.Equals(locationId, DynastyOrbitCatalog.MainGateEntryId, StringComparison.Ordinal) ||
                   string.Equals(locationId, DynastyOrbitCatalog.NorthGateEntryId, StringComparison.Ordinal) ||
                   string.Equals(locationId, DynastyOrbitCatalog.LeftGuardEntryId, StringComparison.Ordinal) ||
                   string.Equals(locationId, DynastyOrbitCatalog.RightGuardEntryId, StringComparison.Ordinal);
        }

        private static string GetArgusMarkerLabel(string locationId)
        {
            if (string.Equals(locationId, DynastyOrbitCatalog.MainGateEntryId, StringComparison.Ordinal))
                return "PRIME";
            if (string.Equals(locationId, DynastyOrbitCatalog.NorthGateEntryId, StringComparison.Ordinal))
                return "CRYO";
            if (string.Equals(locationId, DynastyOrbitCatalog.LeftGuardEntryId, StringComparison.Ordinal))
                return "VITA";
            return "FERRUM";
        }

        private void BuildStructureVisual(RectTransform parent, DynastyOrbitStructure structure, Color accent)
        {
            RectTransform icon = new GameObject("Structure", typeof(RectTransform)).GetComponent<RectTransform>();
            icon.SetParent(parent, false);
            SetAnchored(icon, new Vector2(0.5f, 0.62f), new Vector2(42f, 40f), Vector2.zero, new Vector2(0.5f, 0.5f));

            switch (structure)
            {
                case DynastyOrbitStructure.Crystal:
                    CreateShape(icon, "Crystal", new Vector2(23f, 30f), Vector2.zero, accent, 45f);
                    CreateShape(icon, "Core", new Vector2(9f, 9f), Vector2.zero, Color.white, 45f);
                    break;
                case DynastyOrbitStructure.Vault:
                    CreateShape(icon, "VaultBody", new Vector2(30f, 30f), Vector2.zero, accent, 0f);
                    CreateShape(icon, "VaultDoor", new Vector2(17f, 17f), Vector2.zero, PanelDark, 45f);
                    break;
                case DynastyOrbitStructure.Bastion:
                    CreateShape(icon, "Bastion", new Vector2(30f, 26f), Vector2.zero, accent, 0f);
                    CreateShape(icon, "LeftTurret", new Vector2(8f, 34f), new Vector2(-15f, 0f), accent, 0f);
                    CreateShape(icon, "RightTurret", new Vector2(8f, 34f), new Vector2(15f, 0f), accent, 0f);
                    break;
                case DynastyOrbitStructure.Habitat:
                    CreateShape(icon, "Habitat", new Vector2(34f, 17f), Vector2.zero, accent, 0f);
                    CreateShape(icon, "UpperRing", new Vector2(38f, 3f), new Vector2(0f, 11f), accent, 0f);
                    CreateShape(icon, "LowerRing", new Vector2(38f, 3f), new Vector2(0f, -11f), accent, 0f);
                    break;
                case DynastyOrbitStructure.Ring:
                    CreateShape(icon, "OuterRing", new Vector2(31f, 31f), Vector2.zero, accent, 45f);
                    CreateShape(icon, "InnerVoid", new Vector2(21f, 21f), Vector2.zero, PanelDark, 45f);
                    break;
                case DynastyOrbitStructure.Dock:
                    CreateShape(icon, "Spine", new Vector2(7f, 36f), Vector2.zero, accent, 0f);
                    CreateShape(icon, "UpperDock", new Vector2(34f, 6f), new Vector2(0f, 10f), accent, 0f);
                    CreateShape(icon, "LowerDock", new Vector2(26f, 6f), new Vector2(0f, -10f), accent, 0f);
                    break;
                case DynastyOrbitStructure.BioDome:
                    Image dome = CreateImage(icon, "BioDome", accent);
                    dome.sprite = GetBioDomeCircleSprite();
                    SetCentered(dome.rectTransform, new Vector2(31f, 31f), Vector2.zero);
                    Image biosphere = CreateImage(icon, "Biosphere", new Color(0.02f, 0.12f, 0.1f, 0.75f));
                    biosphere.sprite = dome.sprite;
                    SetCentered(biosphere.rectTransform, new Vector2(20f, 20f), new Vector2(3f, 2f));
                    break;
                case DynastyOrbitStructure.IceReservoir:
                    CreateShape(icon, "IceShardLeft", new Vector2(16f, 28f), new Vector2(-10f, 1f), accent, -32f);
                    CreateShape(icon, "IceShardRight", new Vector2(14f, 24f), new Vector2(10f, -2f), new Color(0.68f, 0.94f, 1f, 1f), 28f);
                    CreateShape(icon, "ReservoirSpine", new Vector2(34f, 5f), Vector2.zero, new Color(0.82f, 0.97f, 1f, 1f), 0f);
                    break;
                case DynastyOrbitStructure.Asteroid:
                    CreateShape(icon, "RockA", new Vector2(21f, 24f), new Vector2(-7f, 2f), accent, 18f);
                    CreateShape(icon, "RockB", new Vector2(15f, 17f), new Vector2(11f, -7f), accent * 0.72f, -24f);
                    break;
                case DynastyOrbitStructure.Refinery:
                    CreateShape(icon, "RefineryCore", new Vector2(25f, 25f), Vector2.zero, accent, 45f);
                    CreateShape(icon, "HorizontalSpine", new Vector2(39f, 7f), Vector2.zero, accent, 0f);
                    CreateShape(icon, "VerticalSpine", new Vector2(7f, 39f), Vector2.zero, accent, 0f);
                    CreateShape(icon, "HotCore", new Vector2(10f, 10f), Vector2.zero, new Color(1f, 0.72f, 0.2f, 1f), 45f);
                    break;
                case DynastyOrbitStructure.Shadow:
                    CreateShape(icon, "ShadowHull", new Vector2(31f, 22f), Vector2.zero, new Color(0.04f, 0.015f, 0.07f, 1f), 45f);
                    CreateShape(icon, "HiddenSignal", new Vector2(29f, 3f), Vector2.zero, accent, -18f);
                    break;
                default:
                    CreateShape(icon, "BeaconSpine", new Vector2(6f, 36f), Vector2.zero, accent, 0f);
                    CreateShape(icon, "SignalA", new Vector2(28f, 3f), new Vector2(0f, 8f), accent, 0f);
                    CreateShape(icon, "SignalB", new Vector2(20f, 3f), new Vector2(0f, -2f), accent, 0f);
                    break;
            }
        }

        private void BuildSlumsHiveMapIcon(RectTransform parent, Color accent)
        {
            Sprite hiveSprite = LoadLargestSprite(SlumsHiveMapIconResourcePath);
            if (hiveSprite == null)
            {
                BuildStructureVisual(parent, DynastyOrbitStructure.Asteroid, accent);
                Debug.LogWarning("[DynastyLegacy] Slums hive map icon is missing: " + SlumsHiveMapIconResourcePath);
                return;
            }

            Image glow = CreateImage(parent, "SlumsHiveGlow", new Color(accent.r, accent.g, accent.b, 0.24f));
            glow.sprite = hiveSprite;
            glow.preserveAspect = true;
            glow.raycastTarget = false;
            SetAnchored(glow.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(52f, 52f), Vector2.zero, new Vector2(0.5f, 0.5f));

            Image hive = CreateImage(parent, "SlumsRoundHive", Color.white);
            hive.sprite = hiveSprite;
            hive.preserveAspect = true;
            hive.raycastTarget = false;
            SetAnchored(hive.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(46f, 46f), Vector2.zero, new Vector2(0.5f, 0.5f));
        }

        private void BuildResourceRefineryMapIcon(RectTransform parent, Color accent)
        {
            Sprite refinerySprite = LoadLargestSprite(ResourceRefineryMapIconResourcePath);
            if (refinerySprite == null)
            {
                BuildStructureVisual(parent, DynastyOrbitStructure.Refinery, accent);
                Debug.LogWarning("[DynastyLegacy] Resource refinery map icon is missing: " + ResourceRefineryMapIconResourcePath);
                return;
            }

            Image refinery = CreateImage(parent, "ArkOfAlloyMapIcon", Color.white);
            refinery.sprite = refinerySprite;
            refinery.preserveAspect = true;
            refinery.raycastTarget = false;
            SetAnchored(refinery.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(53f, 49f), Vector2.zero, new Vector2(0.5f, 0.5f));
        }

        private void BuildIceStationMapIcon(RectTransform parent, Color accent)
        {
            Sprite stationSprite = LoadLargestSprite(IceStationMapIconResourcePath);
            if (stationSprite == null)
            {
                BuildStructureVisual(parent, DynastyOrbitStructure.IceReservoir, accent);
                Debug.LogWarning("[DynastyLegacy] Ice station map icon is missing: " + IceStationMapIconResourcePath);
                return;
            }

            Image glow = CreateImage(parent, "IceStationMapGlow", new Color(accent.r, accent.g, accent.b, 0.2f));
            glow.sprite = stationSprite;
            glow.preserveAspect = true;
            glow.raycastTarget = false;
            SetAnchored(glow.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(61f, 56f), Vector2.zero, new Vector2(0.5f, 0.5f));

            Image station = CreateImage(parent, "IceStationMapIcon", Color.white);
            station.sprite = stationSprite;
            station.preserveAspect = true;
            station.raycastTarget = false;
            SetAnchored(station.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(55f, 51f), Vector2.zero, new Vector2(0.5f, 0.5f));
        }

        private void BuildMainGateMapIcon(RectTransform parent, Color accent)
        {
            Sprite gateSprite = LoadLargestSprite(DLWOrbitalSceneLayout.StandardTransitGateMapResourcePath);
            if (gateSprite == null)
            {
                BuildStructureVisual(parent, DynastyOrbitStructure.Ring, accent);
                Debug.LogWarning("[DynastyLegacy] Main gate map icon is missing: " + DLWOrbitalSceneLayout.StandardTransitGateMapResourcePath);
                return;
            }

            Image glow = CreateImage(parent, "MainGateGlow", new Color(accent.r, accent.g, accent.b, 0.22f));
            glow.sprite = gateSprite;
            glow.preserveAspect = true;
            glow.raycastTarget = false;
            SetAnchored(glow.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(53f, 53f), Vector2.zero, new Vector2(0.5f, 0.5f));

            Image gate = CreateImage(parent, "MainOrbitalGate", Color.white);
            gate.sprite = gateSprite;
            gate.preserveAspect = true;
            gate.raycastTarget = false;
            SetAnchored(gate.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(47f, 47f), Vector2.zero, new Vector2(0.5f, 0.5f));
        }

        private void BuildSelectionAction()
        {
            Image panel = CreateImage(safeAreaRoot, "SelectionAction", new Color(.035f,.09f,.13f,.98f));
            ApplyAtlasSurface(panel, PanelNormalResourcePath);
            if (Sector34MapContext) ApplySector34MapSurface(panel);
            selectionActionPanel = panel;
            selectionActionRoot = panel.rectTransform;
            SetAnchors(selectionActionRoot, new Vector2(0.025f, 0.022f), new Vector2(0.975f, 0.178f));

            selectedArtwork = CreateImage(panel.rectTransform, "SelectedArtwork", Color.white);
            selectedArtwork.preserveAspect = true; selectedArtwork.raycastTarget = false;
            SetAnchors(selectedArtwork.rectTransform, new Vector2(0.022f, 0.15f), new Vector2(0.103f, 0.87f));
            selectedBeltText = CreateText(panel.rectTransform, "BeltCaption", string.Empty, 16f, FontStyles.Normal, TextAlignmentOptions.Left);
            SetAnchors(selectedBeltText.rectTransform, new Vector2(0.125f, 0.75f), new Vector2(0.62f, 0.94f));
            selectedBeltText.color = new Color(0.54f, 0.66f, 0.73f, 1f);
            if (Sector34MapContext) { selectedBeltText.fontSize = 22f; selectedBeltText.color = new Color(.72f,.65f,.54f,1f); }

            selectedTitleText = CreateText(panel.rectTransform, "Title", string.Empty, 29f, FontStyles.Bold, TextAlignmentOptions.Left);
            SetAnchors(selectedTitleText.rectTransform, new Vector2(0.125f, 0.44f), new Vector2(0.62f, 0.75f));
            selectedTitleText.enableAutoSizing = true; selectedTitleText.fontSizeMin = 23f; selectedTitleText.fontSizeMax = 29f;
            selectedTitleText.color = Gold;
            if (Sector34MapContext) { selectedTitleText.fontSizeMin = 28f; selectedTitleText.fontSizeMax = 38f; selectedTitleText.color = new Color(.82f,.66f,.43f,1f); }
            Image roleViewport = CreateImage(panel.rectTransform, "SectorDescriptionViewport", Color.clear);
            SetAnchors(roleViewport.rectTransform, new Vector2(0.125f, 0.06f), new Vector2(0.62f, 0.43f));
            roleViewport.raycastTarget = true;
            roleViewport.gameObject.AddComponent<RectMask2D>();
            selectedRoleText = CreateText(roleViewport.rectTransform, "SectorDescription", string.Empty, 20f,
                FontStyles.Normal, TextAlignmentOptions.TopLeft);
            selectedRoleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            selectedRoleText.rectTransform.anchorMax = Vector2.one;
            selectedRoleText.rectTransform.pivot = new Vector2(.5f, 1f);
            selectedRoleText.rectTransform.anchoredPosition = Vector2.zero;
            selectedRoleText.rectTransform.sizeDelta = Vector2.zero;
            selectedRoleText.textWrappingMode = TextWrappingModes.Normal;
            selectedRoleText.overflowMode = TextOverflowModes.Overflow;
            selectedRoleText.color = new Color(0.68f, 0.77f, 0.82f, 1f);
            if (Sector34MapContext) { selectedRoleText.fontSize = 26f; selectedRoleText.color = new Color(.89f,.85f,.78f,1f); }
            ContentSizeFitter roleFitter = selectedRoleText.gameObject.AddComponent<ContentSizeFitter>();
            roleFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            selectedRoleScroll = roleViewport.gameObject.AddComponent<ScrollRect>();
            selectedRoleScroll.viewport = roleViewport.rectTransform;
            selectedRoleScroll.content = selectedRoleText.rectTransform;
            selectedRoleScroll.horizontal = false;
            selectedRoleScroll.movementType = ScrollRect.MovementType.Clamped;
            selectedRoleScroll.scrollSensitivity = 22f;
            connectionsButton = AtlasButton(panel.rectTransform, "SectorConnections",
                GameLocalization.Text("dlw.hud.sector_info"), OpenSelectedDetails,
                new Vector2(.64f,.25f), new Vector2(.795f,.75f));
            enterButton = AtlasButton(panel.rectTransform, "EnterLocation", GameLocalization.Text("dlw.sector.route"),
                EnterSelected, new Vector2(.81f,.25f), new Vector2(.98f,.75f));
            enterButtonText = enterButton.GetComponentInChildren<TMP_Text>();
            developerTeleportButton = AtlasButton(panel.rectTransform, "DeveloperTeleportLocation",
                GameLocalization.Text("dlw.atlas.teleport"), DeveloperTeleportSelected, new Vector2(.81f,.10f), new Vector2(.98f,.43f));
            developerTeleportButton.gameObject.SetActive(false);
            selectedTitleText.text = GameLocalization.Text("dlw.atlas.destination");
            selectedBeltText.text = GameLocalization.Text("dlw.atlas.explore");
            selectedRoleText.text = GameLocalization.Text("dlw.atlas.hint");
            selectedArtwork.sprite = LoadMapArtwork(DynastyOrbitCatalog.Capital);
            connectionsButton.gameObject.SetActive(false);
            enterButton.gameObject.SetActive(false);
            selectionActionRoot.gameObject.SetActive(true);
        }

        private void OpenSelectedDetails()
        {
            if (string.IsNullOrEmpty(selectedNode.LocationId))
                return;
            OpenSectorDetails(selectedNode);
        }

        private void BuildMetaSystems()
        {
            Image panel = CreatePanel(safeAreaRoot, "MetaSystems", new Color(0.012f, 0.026f, 0.043f, 0.94f), new Color(0.22f, 0.4f, 0.54f, 0.7f));
            SetAnchors(panel.rectTransform, new Vector2(0.735f, 0.075f), new Vector2(0.982f, 0.29f));

            TMP_Text caption = CreateText(panel.rectTransform, "Caption", GameLocalization.Text("dlw.atlas.world_systems"), 12f, FontStyles.Bold, TextAlignmentOptions.Left);
            SetAnchors(caption.rectTransform, new Vector2(0.055f, 0.79f), new Vector2(0.95f, 0.96f));
            caption.color = new Color(0.6f, 0.76f, 0.88f, 1f);

            for (int i = 0; i < DynastyOrbitCatalog.MetaNodes.Length; i++)
            {
                DynastyOrbitNodeDefinition definition = DynastyOrbitCatalog.MetaNodes[i];
                int column = i % 2;
                int row = i / 2;
                float xMin = column == 0 ? 0.055f : 0.515f;
                float xMax = column == 0 ? 0.485f : 0.945f;
                float yMax = row == 0 ? 0.75f : 0.42f;
                float yMin = row == 0 ? 0.45f : 0.12f;
                DynastyOrbitNodeDefinition captured = definition;
                Color accent = DynastyOrbitCatalog.GetBeltColor(definition.Belt);
                Button button = CreateButton(panel.rectTransform, "Meta_" + definition.SceneName, definition.Title, new Color(0.025f, 0.07f, 0.105f, 1f), accent, () => SelectNode(captured), 12f);
                SetAnchors(button.image.rectTransform, new Vector2(xMin, yMin), new Vector2(xMax, yMax));
            }
        }

        private void RememberAtlasMarker(DynastyOrbitNodeDefinition node, Outline outline)
        {
            atlasMarkers[node.LocationId] = (outline, outline.effectColor, outline.effectDistance);
        }

        private void HighlightAtlasSelection(DynastyOrbitNodeDefinition node)
        {
            foreach (var marker in atlasMarkers.Values)
            {
                marker.outline.effectColor = marker.color;
                marker.outline.effectDistance = marker.distance;
            }
            if (!atlasMarkers.TryGetValue(node.LocationId, out var selected)) return;
            selected.outline.effectColor = IsCurrentLocation(node) ? Gold : Ice;
            selected.outline.effectDistance = new Vector2(3f, -3f);
        }

        private bool CanShowAtlasSelection() => atlasOverview || atlasDetailsOpen || string.IsNullOrEmpty(focusedAtlasSector.LocationId) ||
            !IsCurrentLocation(focusedAtlasSector);

        private void SelectNode(DynastyOrbitNodeDefinition definition)
        {
            resourcePreview?.ShowSector(definition.LocationId);
            selectedNode = definition;
            if (atlasOverview && !string.IsNullOrEmpty(currentAtlasSector.LocationId)) focusedAtlasSector = definition;
            HighlightAtlasSelection(definition);
            if (selectionActionRoot == null)
                return;

            bool frontierNode = definition.SceneName == DynastyDistrictCatalog.WastelandScene &&
                definition.LocationId == DynastyDistrictCatalog.WastelandEntryId;
            Color accent = frontierNode
                ? new Color(0.42f, 0.78f, 1f, 1f)
                : DynastyOrbitCatalog.GetBeltColor(definition.Belt);
            AtlasSectorTheme theme = ResolveSectorTheme(definition);
            selectionActionRoot.gameObject.SetActive(CanShowAtlasSelection());
            if (selectionActionPanel != null)
            {
                selectionActionPanel.color = theme.PanelTint;
                ApplyAtlasSurface(selectionActionPanel, theme.PanelSurface);
            }
            selectedTitleText.text = GetMapShortTitle(definition);
            selectedTitleText.color = theme.Primary;
            selectedRoleText.text = GetMapDescription(definition);
            selectedRoleText.color = theme.Muted;
            selectedBeltText.text = IsCurrentLocation(definition) ? GameLocalization.Text("dlw.atlas.here") : frontierNode ? GameLocalization.Text("dlw.atlas.danger") : DynastyOrbitCatalog.GetBeltTitle(definition.Belt);
            selectedBeltText.color = theme.Muted;
            selectedArtwork.sprite = LoadMapArtwork(definition);
            selectedArtwork.color = Color.white;
            selectedArtwork.gameObject.SetActive(selectedArtwork.sprite != null);
            connectionsButton.gameObject.SetActive(true);
            enterButton.gameObject.SetActive(true);
            connectionsButton.image.color = theme.PanelTint;
            ApplyAtlasSurface(connectionsButton.image, theme.PanelSurface);
            enterButton.image.color = theme.PanelTint;
            ApplyAtlasSurface(enterButton.image, theme.SelectedPanelSurface);
            if (developerTeleportButton != null)
            {
                developerTeleportButton.image.color = theme.PanelTint;
                ApplyAtlasSurface(developerTeleportButton.image, theme.PanelSurface);
            }

            bool canLoad = Application.CanStreamedLevelBeLoaded(definition.SceneName);
            bool validGlobalEntry = definition.Belt == DynastyOrbitBelt.Outer ||
                DLWImperialTransitAccess.IsControlledPassage(definition.SceneName);
            bool isCurrentLocation = IsCurrentLocation(definition);
            bool developerTravel = HasDeveloperMapTravelAccess();
            bool showDeveloperTeleport = overlayMode && developerTravel;
            if (developerTeleportButton != null)
            {
                developerTeleportButton.gameObject.SetActive(showDeveloperTeleport);
                developerTeleportButton.interactable = canLoad && !isCurrentLocation;
            }

            SetAnchors(enterButton.image.rectTransform,
                new Vector2(0.81f, showDeveloperTeleport ? 0.52f : 0.25f),
                new Vector2(0.98f, showDeveloperTeleport ? 0.88f : 0.75f));
            if (overlayMode)
            {
                int hopCount = 0;
                string routeError = string.Empty;
                bool canRoute = !isCurrentLocation && DLWGlobalNavigationService.CanPlanRoute(
                    overlayCurrentScene, overlayCurrentEntryNode, definition, out hopCount,
                    out routeError);
                enterButton.interactable = canLoad && canRoute;
                enterButtonText.text = !canLoad ? GameLocalization.Text("dlw.atlas.unavailable")
                    : isCurrentLocation ? GameLocalization.Text("dlw.atlas.here")
                    : canRoute ? (DLWGlobalNavigationService.IsUniversalSector(overlayCurrentScene, overlayCurrentEntryNode) &&
                        DLWGlobalNavigationService.IsUniversalSector(definition.SceneName, definition.LocationId)
                        ? GameLocalization.Format("dlw.atlas.timed_passage", DLWGlobalNavigationService.PassageSeconds(hopCount))
                        : GameLocalization.Format("dlw.atlas.hop_count", hopCount))
                    : GameLocalization.Text("dlw.atlas.no_route");
                if (canLoad && !isCurrentLocation && !canRoute && !string.IsNullOrWhiteSpace(routeError))
                    selectedRoleText.text += "\n" + DLWTransitGateText.Localize(routeError);
            }
            else
            {
                enterButton.interactable = canLoad && !isCurrentLocation &&
                    (developerTravel || validGlobalEntry);
                enterButtonText.text = !canLoad ? GameLocalization.Text("dlw.atlas.unavailable")
                    : isCurrentLocation ? GameLocalization.Text("dlw.atlas.here")
                    : developerTravel ? GameLocalization.Text("dlw.atlas.go")
                    : validGlobalEntry ? GameLocalization.Text("dlw.atlas.enter") : GameLocalization.Text("dlw.atlas.argus_entry");
            }

            for (int i = 0; i < nodeVisuals.Count; i++)
            {
                OrbitNodeVisual visual = nodeVisuals[i];
                bool isSelected = string.Equals(visual.LocationId, definition.LocationId, StringComparison.Ordinal)
                    && string.Equals(visual.SceneName, definition.SceneName, StringComparison.Ordinal);
                if (visual.IsCard)
                {
                    if (Sector34MapContext)
                    {
                        visual.Background.overrideSprite = null;
                        visual.Background.sprite = null;
                        visual.Background.type = Image.Type.Simple;
                        visual.Background.color = isSelected
                            ? new Color(.22f,.21f,.18f,1f)
                            : new Color(.125f,.153f,.161f,1f);
                        visual.Outline.effectDistance = isSelected ? new Vector2(2f,-2f) : new Vector2(1f,-1f);
                        visual.Outline.effectColor = isSelected ? new Color(.82f,.66f,.43f,1f) :
                            new Color(visual.Accent.r,visual.Accent.g,visual.Accent.b,.34f);
                        if (visual.Title != null)
                        {
                            visual.Title.fontStyle = isSelected ? FontStyles.Bold : FontStyles.Normal;
                            visual.Title.color = isSelected ? new Color(.95f,.84f,.62f,1f) : new Color(.89f,.85f,.78f,1f);
                        }
                        continue;
                    }
                    visual.Background.sprite = isSelected && visual.SelectedSurface != null
                        ? visual.SelectedSurface
                        : visual.NormalSurface;
                    visual.Background.type = visual.Background.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
                    visual.Background.color = visual.Background.sprite != null
                        ? Color.white
                        : isSelected
                            ? new Color(.17f, .21f, .2f, 1f)
                            : new Color(.055f, .105f, .15f, .98f);
                    visual.Outline.effectDistance = isSelected ? new Vector2(2f, -2f) : new Vector2(1f, -1f);
                    visual.Outline.effectColor = isSelected
                        ? Gold
                        : new Color(visual.Accent.r, visual.Accent.g, visual.Accent.b, .34f);
                    if (visual.Title != null)
                    {
                        visual.Title.fontStyle = isSelected ? FontStyles.Bold : FontStyles.Normal;
                        visual.Title.color = isSelected
                            ? new Color(.95f, .84f, .62f, 1f)
                            : new Color(.89f, .93f, .96f, 1f);
                    }
                    continue;
                }
                visual.Background.color = isSelected
                    ? new Color(accent.r * 0.14f, accent.g * 0.14f, accent.b * 0.14f, 1f)
                    : new Color(0.016f, 0.032f, 0.045f, 0.96f);
                visual.Outline.effectDistance = isSelected ? new Vector2(2f, -2f) : new Vector2(0.7f, -0.7f);
                visual.Outline.effectColor = isSelected || visual.IsCurrent ? Gold
                    : new Color(visual.Accent.r, visual.Accent.g, visual.Accent.b, 0.3f);
            }
            if (selectedRoleScroll != null)
            {
                selectedRoleScroll.StopMovement();
                selectedRoleText.rectTransform.anchoredPosition = Vector2.zero;
                selectedRoleScroll.verticalNormalizedPosition = 1f;
            }
        }

        private void EnterSelected()
        {
            bool developerTravel = HasDeveloperMapTravelAccess();
            if (overlayMode)
            {
                if (DLWGlobalNavigationService.BeginRoute(overlayCurrentScene, overlayCurrentEntryNode,
                        selectedNode, out _, out string routeError, timedPassage: true))
                {
                    CloseOverlay();
                }
                else
                {
                    enterButton.interactable = false;
                    enterButtonText.text = string.IsNullOrWhiteSpace(routeError)
                        ? GameLocalization.Text("dlw.atlas.route_unavailable")
                        : DLWTransitGateText.Localize(routeError).ToUpperInvariant();
                }
                return;
            }
            if (string.IsNullOrWhiteSpace(selectedNode.SceneName) || !Application.CanStreamedLevelBeLoaded(selectedNode.SceneName))
            {
                Debug.LogError("[DynastyLegacy] Orbital location is missing from Build Settings: " + selectedNode.SceneName);
                return;
            }
            if (!developerTravel && selectedNode.Belt != DynastyOrbitBelt.Outer &&
                !DLWImperialTransitAccess.IsControlledPassage(selectedNode.SceneName))
            {
                Debug.LogWarning("[DynastyLegacy] Direct map travel blocked; use a controlled imperial passage.");
                return;
            }
            TeleportToSelectedLocation();
        }

        private void DeveloperTeleportSelected()
        {
            if (!overlayMode || !HasDeveloperMapTravelAccess())
            {
                Debug.LogWarning("[DynastyLegacy] Developer map teleport rejected: verified developer session required.");
                return;
            }
            TeleportToSelectedLocation();
        }

        private void TeleportToSelectedLocation()
        {
            if (DLWMissingChildQuest.EscortActive)
            {
                Debug.LogWarning("[DynastyLegacy] Сначала сопроводите Лину в Дом будущего.");
                return;
            }
            if (string.IsNullOrWhiteSpace(selectedNode.SceneName) ||
                !Application.CanStreamedLevelBeLoaded(selectedNode.SceneName))
            {
                Debug.LogError("[DynastyLegacy] Developer map teleport target is missing from Build Settings: " +
                    selectedNode.SceneName);
                return;
            }

            DLWGlobalNavigationService.Cancel("Служебный маршрут завершён телепортацией разработчика.");
            DLWGlobalNavigationService.SetMapOpen(false);
            PlayerPrefs.SetString(DynastyOrbitCatalog.SelectedEntryNodeKey, selectedNode.LocationId);
            PlayerPrefs.Save();
            DLWTransitArrivalMemory.Clear();
            SceneManager.LoadScene(selectedNode.SceneName);
        }

        private static bool HasDeveloperMapTravelAccess()
        {
            ProfileService service = ProfileService.I;
            return service != null && service.HasVerifiedOzkullarDeveloperSession;
        }

        private void CloseOverlay()
        {
            if (!overlayMode || overlayClosing)
                return;
            overlayClosing = true;
            Action closeAction = overlayCloseAction;
            overlayCloseAction = null;
            closeAction?.Invoke();
            Destroy(gameObject);
        }

        private static Vector2 GetBeltRadius(DynastyOrbitBelt belt)
        {
            switch (belt)
            {
                case DynastyOrbitBelt.Imperial: return new Vector2(0.17f, 0.17f);
                case DynastyOrbitBelt.Civic: return new Vector2(0.265f, 0.265f);
                case DynastyOrbitBelt.Defense: return new Vector2(0.355f, 0.355f);
                case DynastyOrbitBelt.Outer: return new Vector2(0.455f, 0.455f);
                default: return Vector2.zero;
            }
        }

        private static void CreateOrbitRing(RectTransform parent, string name, float radius, Color color, int segments, bool fortified)
        {
            RectTransform ring = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer)).GetComponent<RectTransform>();
            ring.SetParent(parent, false);
            Stretch(ring);
            var graphic = ring.gameObject.AddComponent<DLWImperialOrbitGraphic>();
            graphic.Radius = radius; graphic.color = color; graphic.raycastTarget = false;
        }

        private void CreateBeltLabel(string name, string value, Vector2 anchor, Color color)
        {
            TMP_Text label = CreateText(mapRoot, name, value, 11f, FontStyles.Bold, TextAlignmentOptions.Left);
            SetAnchored(label.rectTransform, anchor, new Vector2(310f, 24f), Vector2.zero, new Vector2(0.5f, 0.5f));
            label.color = color;
        }

        private static void CreateShape(RectTransform parent, string name, Vector2 size, Vector2 position, Color color, float rotation)
        {
            Image image = CreateImage(parent, name, color);
            SetCentered(image.rectTransform, size, position);
            image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rotation);
            image.raycastTarget = false;
        }

        private static void ReturnToCosmos()
        {
            PlayerPrefs.SetInt(CosmicMainPrototype.PendingCosmicFocusKey, 4);
            PlayerPrefs.Save();
            SceneManager.LoadScene(CosmicHubSceneName);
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
            // The atlas is a navigable full-screen surface rather than a fixed 16:9 HUD.
            // Mirror an asymmetric horizontal cutout, retain the physical vertical safe area,
            // and deliberately do not apply DLWLandscapeSafeArea's centred 16:9 cap.
            Rect atlasSafe = LandscapeUiFrame.SymmetricSafeArea(safe);
            safeAreaRoot.anchorMin = new Vector2(atlasSafe.xMin / Screen.width, atlasSafe.yMin / Screen.height);
            safeAreaRoot.anchorMax = new Vector2(atlasSafe.xMax / Screen.width, atlasSafe.yMax / Screen.height);
            safeAreaRoot.offsetMin = Vector2.zero;
            safeAreaRoot.offsetMax = Vector2.zero;
        }

        private static void CreateStars(RectTransform parent)
        {
            System.Random random = new System.Random(1701);
            for (int i = 0; i < 42; i++)
            {
                float x = (float)random.NextDouble();
                float y = (float)random.NextDouble();
                float size = 1f + (float)random.NextDouble() * 1.8f;
                float alpha = 0.1f + (float)random.NextDouble() * 0.3f;
                Image star = CreateImage(parent, "LocalStar" + i, new Color(0.68f, 0.78f, 0.86f, alpha));
                SetAnchored(star.rectTransform, new Vector2(x, y), new Vector2(size, size), Vector2.zero, new Vector2(0.5f, 0.5f));
                star.raycastTarget = false;
            }
        }

        private static Image CreatePanel(Transform parent, string name, Color color, Color outlineColor)
        {
            Image panel = CreateImage(parent, name, color);
            Outline outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = outlineColor;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            outline.useGraphicAlpha = true;
            DLWPhoneHudStyle.Round(panel, 10f, new Color(outlineColor.r, outlineColor.g, outlineColor.b, 0.22f));
            return panel;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            gameObject.transform.SetParent(parent, false);
            Image image = gameObject.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static void ApplyAtlasSurface(Image image, string resourcePath)
        {
            if (image == null || string.IsNullOrEmpty(resourcePath))
                return;
            Sprite sprite = LoadLargestSprite(resourcePath);
            if (sprite == null)
                return;
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
        }

        private static void ApplySector34MapSurface(Image image)
        {
            if (image == null) return;
            image.overrideSprite = null;
            image.sprite = null;
            image.type = Image.Type.Simple;
            image.color = new Color(.125f,.153f,.161f,1f);
            foreach (Shadow shadow in image.GetComponents<Shadow>()) shadow.enabled = false;
        }

        private AtlasSectorTheme ResolveSectorTheme(DynastyOrbitNodeDefinition definition)
        {
            if (Sector34MapContext)
                return new AtlasSectorTheme(new Color(.82f,.66f,.43f,1f),
                    new Color(.89f,.85f,.78f,1f), new Color(.72f,.65f,.54f,1f),
                    new Color(.125f,.153f,.161f,1f), string.Empty, string.Empty, string.Empty, string.Empty);
            string suffix = string.Empty;
            Color accent = DynastyOrbitCatalog.GetBeltColor(definition.Belt);
            Color primary = new Color(.89f,.93f,.96f,1f);
            Color muted = new Color(.62f,.72f,.78f,1f);
            Color fallbackPanel = new Color(.035f,.09f,.13f,.98f);
            switch (definition.LocationId)
            {
                case "34":
                    suffix = "slums";
                    accent = new Color(.824f,.635f,.408f,1f);
                    primary = new Color(.894f,.835f,.729f,1f);
                    muted = new Color(.737f,.608f,.451f,1f);
                    fallbackPanel = new Color(.12f,.075f,.055f,.98f);
                    break;
                case "12":
                    suffix = "residential";
                    accent = new Color(.878f,.867f,.757f,1f);
                    primary = new Color(.902f,.898f,.843f,1f);
                    muted = new Color(.49f,.706f,.733f,1f);
                    fallbackPanel = new Color(.075f,.115f,.12f,.98f);
                    break;
                case DynastyOrbitCatalog.MainGateEntryId:
                    suffix = "argus-prime";
                    accent = new Color(.835f,.733f,.486f,1f);
                    primary = new Color(.882f,.91f,.914f,1f);
                    muted = new Color(.569f,.706f,.788f,1f);
                    fallbackPanel = new Color(.055f,.08f,.105f,.98f);
                    break;
                case DynastyOrbitCatalog.NorthGateEntryId:
                    suffix = "argus-cryo";
                    accent = new Color(.643f,.863f,.906f,1f);
                    primary = new Color(.875f,.929f,.957f,1f);
                    muted = new Color(.467f,.714f,.812f,1f);
                    fallbackPanel = new Color(.035f,.09f,.12f,.98f);
                    break;
                case DynastyOrbitCatalog.LeftGuardEntryId:
                    suffix = "argus-vita";
                    accent = new Color(.624f,.796f,.745f,1f);
                    primary = new Color(.878f,.922f,.875f,1f);
                    muted = new Color(.502f,.71f,.753f,1f);
                    fallbackPanel = new Color(.039f,.09f,.125f,.98f);
                    break;
                case DynastyOrbitCatalog.RightGuardEntryId:
                    suffix = "argus-ferrum";
                    accent = new Color(.796f,.725f,.561f,1f);
                    primary = new Color(.914f,.886f,.835f,1f);
                    muted = new Color(.573f,.69f,.745f,1f);
                    fallbackPanel = new Color(.039f,.09f,.125f,.98f);
                    break;
            }
            return new AtlasSectorTheme(accent, primary, muted, fallbackPanel,
                ResolveThemeSurface(WindowFrameResourcePath, suffix),
                ResolveThemeSurface(PanelNormalResourcePath, suffix),
                ResolveThemeSurface(PanelSelectedResourcePath, suffix),
                ResolveThemeSurface(HeroWellResourcePath, suffix));
        }

        private static string ResolveThemeSurface(string fallback, string suffix)
        {
            if (string.IsNullOrEmpty(suffix))
                return fallback;
            string themed = fallback + "-" + suffix;
            return LoadLargestSprite(themed) != null ? themed : fallback;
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
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(text);
            return text;
        }

        private static Button CreateButton(Transform parent, string name, string label, Color background, Color foreground, UnityEngine.Events.UnityAction action, float fontSize)
        {
            Image image = CreatePanel(parent, name, background, new Color(foreground.r, foreground.g, foreground.b, 0.72f));
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            colors.disabledColor = new Color(0.42f, 0.42f, 0.42f, 0.7f);
            button.colors = colors;
            TMP_Text text = CreateText(image.rectTransform, "Label", label, fontSize, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, new Vector2(8f, 4f), new Vector2(-8f, -4f));
            text.color = foreground;
            text.enableAutoSizing = true; text.fontSizeMin = 16f; text.fontSizeMax = fontSize;
            return button;
        }

        private static Sprite LoadLargestSprite(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;
            Sprite[] sprites = global::DownloadedResources.LoadAll<Sprite>(resourcePath);
            Sprite best = null;
            float bestArea = -1f;
            for (int i = 0; i < sprites.Length; i++)
            {
                float area = sprites[i].rect.width * sprites[i].rect.height;
                if (area <= bestArea)
                    continue;
                bestArea = area;
                best = sprites[i];
            }
            return best;
        }

        private static Sprite GetBioDomeCircleSprite()
        {
            if (bioDomeCircleSprite != null)
                return bioDomeCircleSprite;

            const int textureSize = 64;
            const float radius = 30.5f;
            Texture2D texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false)
            {
                name = "DynastyBioDomeCircleTexture",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            Color[] pixels = new Color[textureSize * textureSize];
            Vector2 center = new Vector2((textureSize - 1) * 0.5f, (textureSize - 1) * 0.5f);
            for (int y = 0; y < textureSize; y++)
            {
                for (int x = 0; x < textureSize; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center);
                    float alpha = Mathf.Clamp01(radius + 1f - distance);
                    pixels[y * textureSize + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            bioDomeCircleSprite = Sprite.Create(texture, new Rect(0f, 0f, textureSize, textureSize), new Vector2(0.5f, 0.5f), textureSize, 0u, SpriteMeshType.FullRect);
            bioDomeCircleSprite.name = "DynastyBioDomeCircleSprite";
            bioDomeCircleSprite.hideFlags = HideFlags.HideAndDontSave;
            return bioDomeCircleSprite;
        }

        private static void SetCentered(RectTransform rect, Vector2 size, Vector2 position)
        {
            SetAnchored(rect, new Vector2(0.5f, 0.5f), size, position, new Vector2(0.5f, 0.5f));
        }

        private static void SetAnchored(RectTransform rect, Vector2 anchor, Vector2 size, Vector2 position, Vector2 pivot)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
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

        private readonly struct OrbitNodeVisual
        {
            public readonly string LocationId;
            public readonly string SceneName;
            public readonly Image Background;
            public readonly Outline Outline;
            public readonly Color Accent;
            public readonly bool IsCurrent;
            public readonly Sprite NormalSurface;
            public readonly Sprite SelectedSurface;
            public readonly bool IsCard;
            public readonly TMP_Text Title;

            public OrbitNodeVisual(string locationId, string sceneName, Image background, Outline outline,
                Color accent, bool isCurrent, Sprite normalSurface = null, Sprite selectedSurface = null,
                bool isCard = false, TMP_Text title = null)
            {
                LocationId = locationId;
                SceneName = sceneName;
                Background = background;
                Outline = outline;
                Accent = accent;
                IsCurrent = isCurrent;
                NormalSurface = normalSurface;
                SelectedSurface = selectedSurface;
                IsCard = isCard;
                Title = title;
            }
        }

        private readonly struct AtlasSectorTheme
        {
            public readonly Color Accent;
            public readonly Color Primary;
            public readonly Color Muted;
            public readonly Color PanelTint;
            public readonly string WindowSurface;
            public readonly string PanelSurface;
            public readonly string SelectedPanelSurface;
            public readonly string HeroSurface;

            public AtlasSectorTheme(Color accent, Color primary, Color muted, Color panelTint,
                string windowSurface, string panelSurface, string selectedPanelSurface, string heroSurface)
            {
                Accent = accent;
                Primary = primary;
                Muted = muted;
                PanelTint = panelTint;
                WindowSurface = windowSurface;
                PanelSurface = panelSurface;
                SelectedPanelSurface = selectedPanelSurface;
                HeroSurface = heroSurface;
            }
        }
    }

    // One mesh per orbit instead of hundreds of square UI markers.
    internal sealed class DLWImperialOrbitGraphic : MaskableGraphic
    {
        internal float Radius = 0.4f;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            Vector2 radii = rect.size * Radius;
            const int segments = 192;
            const float halfWidth = 0.65f;
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                float b = (i + 1) * Mathf.PI * 2f / segments;
                Vector2 p = rect.center + new Vector2(Mathf.Cos(a) * radii.x, Mathf.Sin(a) * radii.y);
                Vector2 q = rect.center + new Vector2(Mathf.Cos(b) * radii.x, Mathf.Sin(b) * radii.y);
                Vector2 tangent = (q - p).normalized;
                Vector2 normal = new Vector2(-tangent.y, tangent.x) * halfWidth;
                int start = mesh.currentVertCount;
                mesh.AddVert(p - normal, color, Vector2.zero);
                mesh.AddVert(p + normal, color, Vector2.zero);
                mesh.AddVert(q + normal, color, Vector2.zero);
                mesh.AddVert(q - normal, color, Vector2.zero);
                mesh.AddTriangle(start, start + 1, start + 2);
                mesh.AddTriangle(start, start + 2, start + 3);
            }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWImperialMapOverlayLauncher : MonoBehaviour
    {
        private static readonly Color Ice = new Color(0.28f, 0.87f, 1f, 1f);

        private RectTransform worldRoot;
        private string currentSceneName;
        private Button mapButton;
        private GameObject overlayRoot;
        private DLWPlayerCapsuleController capsule;
        private DLWOrbitalZoomController zoomController;
        private DLWOrbitalTransitSystem transitSystem;
        private Vector2 savedWorldPosition;
        private Vector3 savedWorldScale;
        private Vector2 savedCapsulePosition;

        internal static void Create(RectTransform uiRoot, RectTransform orbitalWorldRoot, string sceneName)
        {
            if (uiRoot == null || orbitalWorldRoot == null || string.IsNullOrWhiteSpace(sceneName))
                return;
            if (uiRoot.GetComponent<DLWImperialMapOverlayLauncher>() != null)
                return;

            DLWImperialMapOverlayLauncher launcher = uiRoot.gameObject.AddComponent<DLWImperialMapOverlayLauncher>();
            launcher.worldRoot = orbitalWorldRoot;
            launcher.currentSceneName = sceneName;
            launcher.capsule = orbitalWorldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            launcher.zoomController = orbitalWorldRoot.GetComponent<DLWOrbitalZoomController>();
            launcher.transitSystem = orbitalWorldRoot.GetComponent<DLWOrbitalTransitSystem>();
            launcher.BuildButton(uiRoot);
        }

        private void BuildButton(RectTransform uiRoot)
        {
            GameObject buttonObject = new GameObject("OpenImperialMap", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.SetParent(uiRoot, false);
            rect.anchorMin = new Vector2(0.025f, 0.025f);
            rect.anchorMax = new Vector2(0.235f, 0.082f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.012f, 0.035f, 0.055f, 0.9f);
            Outline outline = buttonObject.AddComponent<Outline>();
            outline.effectColor = new Color(Ice.r, Ice.g, Ice.b, 0.78f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            mapButton = buttonObject.GetComponent<Button>();
            mapButton.targetGraphic = image;
            mapButton.onClick.AddListener(OpenMap);

            GameObject textObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.SetParent(rect, false);
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(10f, 4f);
            textRect.offsetMax = new Vector2(-10f, -4f);
            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
            text.text = GameLocalization.Text("dlw.hud.map");
            text.fontSize = 15f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.76f, 0.94f, 1f, 1f);
            text.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(text);
            DLWCollapsibleHudColumns.Register(rect, DLWCollapsibleHudColumns.Side.Left);
        }

        private void OpenMap()
        {
            if (overlayRoot != null) return;
            OpenSelectedMap();
        }

        private void OpenSelectedMap()
        {
            if (overlayRoot != null)
                return;

            DLWGlobalNavigationService.SetMapOpen(true);

            if (worldRoot != null)
            {
                savedWorldPosition = worldRoot.anchoredPosition;
                savedWorldScale = worldRoot.localScale;
            }
            RectTransform capsuleRect = capsule != null ? capsule.transform as RectTransform : null;
            if (capsuleRect != null)
                savedCapsulePosition = capsuleRect.anchoredPosition;
            if (capsule != null)
            {
                capsule.HoldPosition();
                capsule.enabled = false;
            }
            if (zoomController != null)
                zoomController.enabled = false;
            if (transitSystem != null)
                transitSystem.enabled = false;
            if (mapButton != null)
                mapButton.interactable = false;

            string entryNode = PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey, string.Empty);
            overlayRoot = DynastyLegacyOutskirtsController.CreateOverlay(currentSceneName, entryNode, CloseMap);
        }

        private void CloseMap()
        {
            overlayRoot = null;
            DLWGlobalNavigationService.SetMapOpen(false);
            if (worldRoot != null)
            {
                worldRoot.anchoredPosition = savedWorldPosition;
                worldRoot.localScale = savedWorldScale;
            }
            RectTransform capsuleRect = capsule != null ? capsule.transform as RectTransform : null;
            if (capsuleRect != null)
                capsuleRect.anchoredPosition = savedCapsulePosition;
            if (capsule != null)
            {
                capsule.HoldPosition();
                capsule.enabled = true;
            }
            if (zoomController != null)
                zoomController.enabled = true;
            if (transitSystem != null)
                transitSystem.enabled = true;
            if (mapButton != null)
                mapButton.interactable = true;
        }

        private void OnDestroy()
        {
            if (overlayRoot != null)
                DLWGlobalNavigationService.SetMapOpen(false);
        }
    }
}
