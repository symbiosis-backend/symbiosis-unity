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
    internal readonly struct DynastyDistrictConfig
    {
        public readonly string SceneName;
        public readonly string ClusterId;
        public readonly string Title;
        public readonly string Subtitle;
        public readonly string Description;
        public readonly Color Accent;
        public readonly bool IsGate;
        public readonly string ParentSceneName;
        public readonly string ParentLabel;

        public DynastyDistrictConfig(string sceneName, string clusterId, string title, string subtitle, string description, Color accent, bool isGate = false, string parentSceneName = null, string parentLabel = null)
        {
            SceneName = sceneName;
            ClusterId = clusterId;
            Title = title;
            Subtitle = subtitle;
            Description = description;
            Accent = accent;
            IsGate = isGate;
            ParentSceneName = parentSceneName;
            ParentLabel = parentLabel;
        }
    }

    internal static class DynastyDistrictCatalog
    {
        public const string WorldScene = "DynastyLegacyWorld";
        public const string SlumsScene = "DLW_Slums";
        public const string WastelandScene = "DLW_Wasteland";
        public const string WastelandEntryId = "WASTELAND";
        public const string GateScene = "DLW_Gate";
        public const string GateGuardScene = "DLW_GateGuard";
        public const string ResidentialDistrictScene = "DLW_ResidentialDistrict";
        public const string RecreationZoneScene = "DLW_RecreationZone";
        public const string ArenaScene = "DLW_Arena";
        public const string DocksScene = "DLW_Docks";
        public const string PrisonScene = "DLW_Prison";
        public const string BathsScene = "DLW_Baths";
        public const string TreasuryMintScene = "DLW_TreasuryMint";
        public const string AcademiesScene = "DLW_Academies";
        public const string SolarCrownScene = "DLW_SolarCrown";
        public const string SacredQuarterScene = "DLW_SacredQuarter";
        public const string AlchemyQuarterScene = "DLW_AlchemyQuarter";
        public const string TempleScene = "DLW_Temple";
        public const string CraftsmenDistrictScene = "DLW_CraftsmenDistrict";
        public const string EngineeringSectorScene = "DLW_EngineeringSector";
        public const string AntNestScene = "DLW_AntNest";
        public const string AntNestLocationId = "36";
        public const string MilitaryDistrictScene = "DLW_MilitaryDistrict";
        public const string MilitaryInfirmaryScene = "DLW_MilitaryInfirmary";
        public const string ImperialStorageScene = "DLW_ImperialStorage";
        public const string ResourceFieldsScene = "DLW_ResourceFields";
        public const string ImperialGarrisonScene = "DLW_ImperialGarrison";
        public const string PlanetarySpaceportScene = "DLW_Stables";
        public const string InterstellarCaravanseraiScene = "DLW_Caravanserai";
        public const string DiplomaticDistrictScene = "DLW_DiplomaticDistrict";
        public const string CapitalCenterScene = "DLW_CapitalCenter";
        public const string DynastyQuarterScene = "DLW_DynastyQuarter";
        public const string ImperialPalaceScene = "DLW_ImperialPalace";
        public const string MarketScene = "DLW_Market";
        public const string ImperialWallScene = "DLW_ImperialWall";
        public const string CorrosionFrontScene = "DLW_CorrosionFront";
        public const string ChronicleArchiveScene = "DLW_ChronicleArchive";

        private static readonly DynastyDistrictConfig[] Districts =
        {
            new DynastyDistrictConfig(WastelandScene, "WASTELAND", "ПУСТОШЬ", "ПОСТОЯННЫЙ ВНЕШНИЙ БОЕВОЙ ONLINE-СЕКТОР", "Опасная общая online-локация за Имперской границей. Здесь действуют силы Коррозии, серверный бой и безвозвратная потеря уничтоженного корабля. В центре удерживается первичный автономный очаг К-0 «Нулевая Язва». Единственный подтверждённый маршрут ведёт обратно к Углеродному поясу №19.", new Color(0.42f, 0.64f, 0.72f, 1f), parentSceneName: SlumsScene, parentLabel: "УГЛЕРОДНЫЙ ПОЯС"),
            new DynastyDistrictConfig("DLW_LibraryMagicHouse", "dlw.library_magic_house", "АРХИВ «КОРНИ ПАМЯТИ»", "ЛОКАЦИЯ 2 · ПАМЯТЬ И ЗНАНИЕ", "Главное хранилище летописей, свидетельств и запретных знаний Империи.", new Color(0.54f, 0.45f, 1f, 1f)),
            new DynastyDistrictConfig("DLW_MilitaryDistrict", "dlw.military_district", "ВОЕННЫЙ КОМПЛЕКС", "ЛОКАЦИЯ 4 · ВОЕННОЕ КОРАБЛЕСТРОЕНИЕ", "Центральная военная верфь для средних, тяжёлых и сверхкрупных кораблей. Производственные системы готовятся к подключению.", new Color(0.92f, 0.31f, 0.25f, 1f)),
            new DynastyDistrictConfig("DLW_MilitaryInfirmary", "dlw.military_district.infirmary", "ВОЕННЫЙ ЛАЗАРЕТ", "ОБЪЕКТ 25 ЛОКАЦИИ 4", "Полевое лечение, протезирование и техномагическая реабилитация воинов внутри Военного комплекса.", new Color(0.47f, 0.9f, 0.72f, 1f), parentSceneName: MilitaryDistrictScene, parentLabel: "ВОЕННЫЙ КОМПЛЕКС"),
            new DynastyDistrictConfig("DLW_MercenaryGuild", "dlw.mercenary_guild", "ГИЛЬДИЯ НАЁМНИКОВ", "ЛОКАЦИЯ 4.2 · КОНТРАКТЫ", "Военные контракты, набор отрядов и опасные поручения Империи.", new Color(0.92f, 0.42f, 0.2f, 1f)),
            new DynastyDistrictConfig("DLW_DiplomaticDistrict", "dlw.imperial_chancellery", "ИМПЕРСКАЯ КАНЦЕЛЯРИЯ", "ЛОКАЦИЯ 5 · ЗАКОН, УЧЁТ И ЛИЦЕНЗИИ", "Центральный административный сектор Империи. Здесь регистрируют корабли, имущество и организации, выдают лицензии, торговые патенты, строительные разрешения и пропуска в закрытые зоны.", new Color(0.93f, 0.72f, 0.31f, 1f)),
            new DynastyDistrictConfig("DLW_RichQuarter", "dlw.rich_quarter", "БОГАТЫЙ РАЙОН", "ЛОКАЦИЯ 6 · ЭЛИТА", "Дома знати, сенаторов и династий, находящихся рядом с властью.", new Color(0.95f, 0.73f, 0.3f, 1f)),
            new DynastyDistrictConfig("DLW_MerchantsGuild", "dlw.merchants_guild", "ГИЛЬДИЯ ТОРГОВЦЕВ", "ЛОКАЦИЯ 7.1 · ТОРГОВОЕ ПРАВО", "Лицензии, крупные сделки, караванные договоры и управление торговыми местами.", new Color(0.35f, 0.9f, 0.62f, 1f)),
            new DynastyDistrictConfig("DLW_Academies", "dlw.academies", "АКАДЕМИЧЕСКАЯ ЗОНА", "ЛОКАЦИЯ 8 · ЗНАНИЕ, ВЕРА И АЛХИМИЯ", "Единая зона науки и подготовки специалистов; Священный санктум №9, Храм №27 и Алхимические лаборатории №10 расположены внутри отдельными объектами.", new Color(0.45f, 0.7f, 1f, 1f)),
            new DynastyDistrictConfig(SolarCrownScene, "dlw.solar_crown", "СОЛНЕЧНЫЙ ВЕНЕЦ", "ЗЕЛЁНЫЙ ПОЯС · ЭНЕРГЕТИЧЕСКИЙ СЕКТОР", "Пустой энергетический сектор между Академиями и Белым Кругом. Производственные объекты будут размещены отдельным решением.", new Color(0.32f, 0.9f, 0.72f, 1f)),
            new DynastyDistrictConfig("DLW_SacredQuarter", "dlw.academies.sanctum", "СВЯЩЕННЫЙ САНКТУМ", "ОБЪЕКТ 9 ЛОКАЦИИ 8", "Объект Академий, где служители очищают магические и коррозионные следы.", new Color(0.86f, 0.82f, 0.54f, 1f), parentSceneName: AcademiesScene, parentLabel: "АКАДЕМИИ"),
            new DynastyDistrictConfig("DLW_AlchemyQuarter", "dlw.academies.alchemy", "АЛХИМИЧЕСКИЕ ЛАБОРАТОРИИ", "ОБЪЕКТ 10 ЛОКАЦИИ 8", "Лабораторный объект Академий для реагентов, лечебных составов и нестабильных техномагических смесей.", new Color(0.52f, 0.94f, 0.55f, 1f), parentSceneName: AcademiesScene, parentLabel: "АКАДЕМИИ"),
            new DynastyDistrictConfig("DLW_DoctorsGuild", "dlw.doctors_guild", "ГИЛЬДИЯ ВРАЧЕЙ", "ЛОКАЦИЯ 10.1 · ЛЕЧЕНИЕ", "Медицинские контракты, диагностика и помощь династиям столицы.", new Color(0.55f, 0.95f, 0.82f, 1f)),
            new DynastyDistrictConfig("DLW_AlchemistsGuild", "dlw.alchemists_guild", "ГИЛЬДИЯ АЛХИМИКОВ", "ЛОКАЦИЯ 10.2 · РЕАГЕНТЫ", "Создание составов, работа с Магической Пылью и контроль опасных экспериментов.", new Color(0.6f, 0.92f, 0.35f, 1f)),
            new DynastyDistrictConfig("DLW_CraftsmenGuild", "dlw.craftsmen_guild", "ГИЛЬДИЯ РЕМЕСЛЕННИКОВ", "ЛОКАЦИЯ 11.1 · МАСТЕРСТВО", "Заказы, чертежи, лицензии мастерских и качество имперских изделий.", new Color(0.95f, 0.66f, 0.3f, 1f)),
            new DynastyDistrictConfig(EngineeringSectorScene, "dlw.engineering_sector", "ИНЖЕНЕРНЫЙ СЕКТОР", "ЛОКАЦИЯ 35 · ПРОМЫШЛЕННЫЙ КОНТУР", "Расширяемая инженерная зона Империи, связанная малым пространственным переходом с Ремесленными верфями №11. Сектор подготовлен под будущие производственные линии, испытательные стенды и сборочные комплексы.", new Color(0.22f, 0.84f, 1f, 1f), parentSceneName: CraftsmenDistrictScene, parentLabel: "РЕМЕСЛЕННЫЕ ВЕРФИ"),
            new DynastyDistrictConfig(AntNestScene, "dlw.ant_nest", "МУРАВЕЙНИК", "АНТИИМПЕРСКИЙ КОНТУР · ЛОКАЦИЯ 36", "Далёкий противник Империи. Один бесшовный сектор 36 000 × 20 400, равный по площади девяти стандартным секторам. Путь из Империи проходит через Каменное Сердце №16 и внешнее пространство.", new Color(0.5f, 0.78f, 0.22f, 1f)),
            new DynastyDistrictConfig("DLW_RecreationZone", "dlw.white_circle", "СЕКТОР БЕЛОГО КРУГА", "ЛОКАЦИЯ 13/30 · ВЕРА, ОЧИЩЕНИЕ И ИМПЕРСКИЙ НАДЗОР", "Священный орбитальный сектор, где Собор Белого Круга соседствует с Палатой Имперской Инквизиции.", new Color(0.52f, 0.78f, 1f, 1f)),
            new DynastyDistrictConfig("DLW_Arena", "dlw.arena", "АРЕНА", "ЛОКАЦИЯ 14 · ИСПЫТАНИЯ", "Имперские состязания, зрелища и публичные испытания силы династий.", new Color(1f, 0.42f, 0.18f, 1f)),
            new DynastyDistrictConfig("DLW_ResourceFields", "dlw.resource_fields", "КАМЕННОЕ СЕРДЦЕ", "ЛОКАЦИЯ 16 · БАЗОВОЕ СЫРЬЁ", "Строительный камень, железная руда и обычные металлы поступают отсюда в мастерские столицы. Лёд добывается в Ледяных резервуарах №31, а редкие ресурсы находятся за пределами контролируемого пространства.", new Color(0.72f, 0.67f, 0.55f, 1f)),
            new DynastyDistrictConfig("DLW_MinersGuild", "dlw.miners_guild", "ГИЛЬДИЯ ШАХТЁРОВ", "ЛОКАЦИЯ 16.1 · ДОБЫЧА", "Разрешения на разработки, безопасность шахт и распределение добычи.", new Color(0.82f, 0.68f, 0.4f, 1f)),
            new DynastyDistrictConfig("DLW_Docks", "dlw.docks", "ПОРТ", "ЛОКАЦИЯ 17 · ВОДНЫЙ ПУТЬ", "Корабли, грузы и водная связь с внешними территориями Империи.", new Color(0.25f, 0.72f, 1f, 1f)),
            new DynastyDistrictConfig("DLW_SailorsGuild", "dlw.sailors_guild", "ГИЛЬДИЯ МОРЯКОВ", "ЛОКАЦИЯ 17.1 · НАВИГАЦИЯ", "Морские контракты, экипажи и право выхода по водным маршрутам.", new Color(0.25f, 0.82f, 0.92f, 1f)),
            new DynastyDistrictConfig("DLW_HerbFields", "dlw.farmlands.gardens", "АГРАРНЫЕ БИОСФЕРЫ", "ОБЪЕКТ ЛОКАЦИИ 33 · РАСТИТЕЛЬНОЕ СЫРЬЁ", "Совместимый садовый сектор единой Аграрной зоны: обычные пищевые культуры, технические растения и сырьё для внутреннего снабжения Империи.", new Color(0.38f, 0.92f, 0.5f, 1f), parentSceneName: "DLW_Farmlands", parentLabel: "АГРАРНАЯ ЗОНА"),
            new DynastyDistrictConfig("DLW_HerbalistsGuild", "dlw.herbalists_guild", "ГИЛЬДИЯ ТРАВНИКОВ", "ЛОКАЦИЯ 18.1 · СБОР", "Знания растений, квоты на сбор и поставки для алхимиков и врачей.", new Color(0.48f, 0.94f, 0.42f, 1f)),
            new DynastyDistrictConfig(PlanetarySpaceportScene, "dlw.stables", "СТОЛИЧНЫЙ КОСМОПОРТ «ЛАНТЕР»", "ЛОКАЦИЯ 20 · ВНЕШНИЙ СТАРТ", "Общественный транспортный узел столицы: отсюда капсулы и челноки выходят из центральных секторов на внешние орбитальные маршруты.", new Color(0.9f, 0.62f, 0.27f, 1f), parentSceneName: SlumsScene, parentLabel: "УГЛЕРОДНЫЙ ПОЯС"),
            new DynastyDistrictConfig("DLW_GateGuard", "dlw.gate_guard", "СЕКТОРЫ ARGUS", "ЗАЩИТНАЯ СЕТЬ · БЫСТРОЕ РЕАГИРОВАНИЕ", "Стража контролирует ресурсные коридоры, внешний город и подходы к защитному поясу.", new Color(0.9f, 0.38f, 0.24f, 1f)),
            new DynastyDistrictConfig("DLW_CityHospital", "dlw.imperial_techforge", "ИМПЕРСКАЯ ТЕХФОРДЖ", "ЛОКАЦИЯ 26 · ИНЖЕНЕРИЯ, ДРОНЫ И ВЫСОКИЕ ТЕХНОЛОГИИ", "Главный инженерный сектор Империи: проектирование, сборка и испытание дронов, универсальных корабельных модулей, энергоячеек, автоматонов и экспериментальных технологий.", new Color(0.2f, 0.84f, 1f, 1f)),
            new DynastyDistrictConfig("DLW_Temple", "dlw.academies.temple", "ХРАМ И СОБОР", "ОБЪЕКТ 27 ЛОКАЦИИ 8", "Храмовый объект Академий хранит ритуалы памяти, очищения и защиты от Коррозии.", new Color(0.92f, 0.82f, 0.46f, 1f), parentSceneName: AcademiesScene, parentLabel: "АКАДЕМИИ"),
            new DynastyDistrictConfig("DLW_TreasuryMint", "dlw.treasury_mint", "КАЗНА И МОНЕТНЫЙ ДВОР", "ЛОКАЦИЯ 28 · ЦЕНА ИМПЕРИИ", "Имперская валюта, резервы и контроль крупных экономических потоков.", new Color(1f, 0.72f, 0.18f, 1f)),
            new DynastyDistrictConfig("DLW_Prison", "dlw.prison", "ТЮРЕМНЫЙ СПУТНИК", "ЛОКАЦИЯ 29 · ИЗОЛЯЦИЯ И НАДЗОР", "Орбитальная тюрьма-крепость для преступников, опасных магов, заражённых артефактов и иных угроз Империи.", new Color(0.55f, 0.68f, 0.76f, 1f)),
            new DynastyDistrictConfig("DLW_Baths", "dlw.white_circle.inquisition", "ПАЛАТА ИМПЕРСКОЙ ИНКВИЗИЦИИ", "ОБЪЕКТ ЛОКАЦИИ 13/30", "Орбитальная судебно-следственная крепость Империи: трибунал, архивы доказательств, камеры и залы очищения.", new Color(0.9f, 0.38f, 0.24f, 1f), parentSceneName: RecreationZoneScene, parentLabel: "СЕКТОР БЕЛОГО КРУГА"),
            new DynastyDistrictConfig("DLW_Vineyards", "dlw.ice_reservoirs", "БЕЛОЕ БЕЗМОЛВИЕ", "ЛОКАЦИЯ 31 · УСЛОВНО БЕЗОПАСНЫЙ ВНЕШНИЙ РЕСУРС", "Три станции добывают водяной, клатратный и аммиачный лёд. Станция обслуживания «Оттепель» хранит и накапливает сырьё для доставки в Центральный имперский переработчик сектора 11.", new Color(0.35f, 0.82f, 1f, 1f)),
            new DynastyDistrictConfig(InterstellarCaravanseraiScene, "dlw.caravanserai", "МЕЖЗВЁЗДНЫЙ КАРАВАН-САРАЙ", "ЛОКАЦИЯ 32 · ВНЕШНИЙ КАРАВАННЫЙ РЕЙД", "Внешняя стоянка, куда прибывают торговые караваны из других космических пространств перед досмотром, разгрузкой и проходом к центральным секторам Империи.", new Color(0.9f, 0.61f, 0.3f, 1f), parentSceneName: PlanetarySpaceportScene, parentLabel: "СТОЛИЧНЫЙ КОСМОПОРТ"),
            new DynastyDistrictConfig("DLW_Farmlands", "dlw.farmlands", "АГРАРНАЯ ЗОНА", "ЛОКАЦИЯ 33 · РАСТИТЕЛЬНОЕ СЫРЬЁ", "Три аграрные станции собирают пищевую, лекарственную и техническую биомассу. Станция обслуживания «Житница» хранит сырьё и отправляет его в Центральный имперский переработчик сектора 11.", new Color(0.54f, 0.9f, 0.42f, 1f)),
            new DynastyDistrictConfig("DLW_FarmersGuild", "dlw.farmers_guild", "ГИЛЬДИЯ ФЕРМЕРОВ", "ЛОКАЦИЯ 33.1 · СНАБЖЕНИЕ", "Посевы, продовольственные квоты и договоры поставок для столицы.", new Color(0.72f, 0.88f, 0.32f, 1f)),
            new DynastyDistrictConfig("DLW_ThievesGuild", "dlw.thieves_guild", GameLocalization.Text("dlw.slums.ui.thief_title"), GameLocalization.Text("dlw.quiet_drain.subtitle"), GameLocalization.Text("dlw.quiet_drain.description"), new Color(0.72f, 0.18f, 0.5f, 1f), parentSceneName: "DLW_ShadowsQuarter", parentLabel: "ТРУЩОБЫ"),
            new DynastyDistrictConfig(DynastyQuarterScene, "dlw.dynasty_quarter", "КВАРТАЛ ДИНАСТИЙ", "ЗОЛОТОЕ ДРЕВО", "Дома родов, семейные роли, наследие предков и решения, определяющие будущее поколений.", new Color(1f, 0.7f, 0.2f, 1f)),
            new DynastyDistrictConfig(ImperialWallScene, "dlw.imperial_wall", "ИМПЕРСКАЯ СТЕНА", "ЗАЩИТА БЕЗОПАСНОЙ ЗОНЫ", "Камень и труд граждан восстанавливают рубеж после каждого выброса Коррозии.", new Color(1f, 0.56f, 0.16f, 1f)),
            new DynastyDistrictConfig(CorrosionFrontScene, "dlw.corrosion_front", "ФРОНТ КОРРОЗИИ", "ГРАНИЦА ЖИВОГО МИРА", "Опасный внешний сектор для событий, разведки и решений с последствиями для всей столицы.", new Color(0.92f, 0.17f, 0.23f, 1f)),
            new DynastyDistrictConfig(ChronicleArchiveScene, "dlw.chronicle_archive", "АРХИВ ХРОНИК", "ПАМЯТЬ ПОКОЛЕНИЙ", "Здесь сохраняются подтверждённые поступки героев, династий и всей Империи.", new Color(0.32f, 0.78f, 1f, 1f))
        };

        public static bool TryGet(string sceneName, out DynastyDistrictConfig config)
        {
            if (DLWOuterSectorCatalog.TryGet(sceneName, out DLWOuterSectorDefinition outer))
            {
                config = new DynastyDistrictConfig(outer.SceneName, "dlw.outer_sector_" + outer.Id,
                    outer.Title, "ИЗВЕСТНЫЙ КОСМОС · СЕКТОР " + outer.Id,
                    "Один бесшовный сектор 36 000 × 20 400. Назначение и объекты будут определены позже.",
                    new Color(0.4f, 0.7f, 0.9f, 1f));
                return true;
            }
            for (int i = 0; i < Districts.Length; i++)
            {
                if (!string.Equals(Districts[i].SceneName, sceneName, StringComparison.Ordinal))
                    continue;
                config = Districts[i];
                return true;
            }
            config = default;
            return false;
        }
    }

    internal sealed class DynastyLegacyDistrictBootstrap : MonoBehaviour
    {
        private DynastyDistrictConfig config;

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
            if (DLWOuterSectorCatalog.TryGet(scene.name, out _) ||
                scene.name == DynastyDistrictCatalog.SlumsScene ||
                scene.name == DynastyDistrictCatalog.ResourceFieldsScene ||
                scene.name == DynastyDistrictCatalog.CraftsmenDistrictScene ||
                scene.name == DynastyDistrictCatalog.AntNestScene ||
                scene.name == "DLW_GateGuard")
                return;
            if (!DynastyDistrictCatalog.TryGet(scene.name, out DynastyDistrictConfig district))
                return;
            if (FindAnyObjectByType<DynastyLegacyDistrictBootstrap>(FindObjectsInactive.Include) != null)
                return;

            GameObject root = new GameObject(scene.name + "Runtime");
            SceneManager.MoveGameObjectToScene(root, scene);
            DynastyLegacyDistrictBootstrap bootstrap = root.AddComponent<DynastyLegacyDistrictBootstrap>();
            bootstrap.config = district;
            bootstrap.Initialize();
        }

        private void Initialize()
        {
            SceneOrientationPolicy.ApplyLandscapeOnly();
            if (EventSystem.current == null && FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            DynastyLegacyDistrictController controller = GetComponent<DynastyLegacyDistrictController>();
            if (controller == null)
                controller = gameObject.AddComponent<DynastyLegacyDistrictController>();
            controller.Configure(config);
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWEnergyCellFactoryStatus : MonoBehaviour
    {
        private TMP_Text label;
        private float nextRefreshAt;

        internal void Configure(TMP_Text target)
        {
            label = target;
            Refresh();
        }

        private void Update()
        {
            if (Time.unscaledTime < nextRefreshAt) return;
            nextRefreshAt = Time.unscaledTime + 0.25f;
            Refresh();
        }

        private void Refresh()
        {
            if (label == null) return;
            if (!DLWOnlineEnergyCellProductionRuntime.HasServerState)
            {
                label.text = "ЗАВОД ЭНЕРГОЯЧЕЕК 26-В\nОЖИДАНИЕ ONLINE-СОСТОЯНИЯ";
                return;
            }
            string production = string.IsNullOrEmpty(DLWOnlineEnergyCellProductionRuntime.ProcessingResourceId)
                ? DLWOnlineEnergyCellProductionRuntime.EnergyCells >=
                    DLWOnlineEnergyCellProductionRuntime.OutputCapacity
                    ? "СКЛАД ЗАПОЛНЕН" : "ОЖИДАНИЕ СЫРЬЯ"
                : "ПРОИЗВОДСТВО  " +
                  Mathf.RoundToInt(DLWOnlineEnergyCellProductionRuntime.Progress01 * 100f) + "%";
            label.text = "ЗАВОД ЭНЕРГОЯЧЕЕК 26-В  ·  " + production + "\n" +
                "МЕТАЛЛ  " + DLWOnlineEnergyCellProductionRuntime.MetalConcentrate.ToString("N0") +
                "/10 000  ·  МИНЕРАЛЫ  " +
                DLWOnlineEnergyCellProductionRuntime.MineralConcentrate.ToString("N0") +
                "/10 000  ·  ЯЧЕЙКИ  " +
                DLWOnlineEnergyCellProductionRuntime.EnergyCells.ToString("N0") + "/" +
                DLWOnlineEnergyCellProductionRuntime.OutputCapacity.ToString("N0");
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DynastyLegacyDistrictController : MonoBehaviour
    {
        private const string CapitalSpaceportResourcePath = "DynastyLegacy/dlw_capital_spaceport_parking_v22";
        private const string ShipDealershipResourcePath = "DynastyLegacy/dlw_ship_dealership_lanter_v11";
        private const string ShipExchangeResourcePath = "DynastyLegacy/dlw_lanter_ship_exchange_v18";
        private const string RepairStationResourcePath = "DynastyLegacy/dlw_lanter_civilian_repair_station_v15";
        private const string ModuleWorkshopResourcePath = "DynastyLegacy/dlw_lanter_module_workshop_v12";
        private const string CapitalPublicFuelStationResourcePath = "DynastyLegacy/dlw_capital_public_fuel_station_v1";
        private const string ImperialSpaceportFuelStationResourcePath = "DynastyLegacy/dlw_imperial_spaceport_fuel_station_v07";
        private const string KnowledgeArchiveResourcePath = "DynastyLegacy/dlw_imperial_knowledge_archive_v08";
        private const string DynastyStationResourcePath = "DynastyLegacy/dlw_dynasty_station_v1";
        private const string ZeroUlcerResourcePath = "DynastyLegacy/dlw_corrosion_zero_ulcer_v1";
        private const string WhiteCircleCathedralResourcePath = "DynastyLegacy/dlw_white_circle_cathedral_v38";
        private const string InquisitionChamberResourcePath = "DynastyLegacy/dlw_imperial_inquisition_chamber_v27";
        private const string OrbitalPrisonResourcePath = "DynastyLegacy/dlw_imperial_orbital_prison_v07";
        private const string ImperialTechforgeDroneStationResourcePath = "DynastyLegacy/dlw_imperial_techforge_drone_station_v2";
        private const string ImperialTechforgeModuleFoundryResourcePath = "DynastyLegacy/dlw_imperial_techforge_module_foundry_v35";
        private const string ImperialTechforgeEnergyCellPlantResourcePath = "DynastyLegacy/dlw_imperial_techforge_energy_cell_plant_v30";
        private const string ImperialTechforgeMechatronicsStationResourcePath =
            "DynastyLegacy/dlw_imperial_techforge_mechatronics_station_v19";
        private const string VacuumGlassworksResourcePath =
            "DynastyLegacy/dlw_engineering_vacuum_glassworks_v65";
        private const string ImperialGenomicArchiveResourcePath = "DynastyLegacy/dlw_imperial_genomic_archive_v17";
        private const string ImperialScientificSynthesisLabResourcePath = "DynastyLegacy/dlw_imperial_scientific_synthesis_lab_v23";
        private const string DroneNitrideCompositeIconResourcePath =
            "DynastyLegacy/dlw_icon_drone_nitride_composite_v1";
        private const string ImperialScienceCenterResourcePath = "DynastyLegacy/dlw_imperial_science_center_v21";
        private const string FivePathsArcanumResourcePath =
            "DynastyLegacy/MobileRaster/FivePathsArcanum/dlw_five_paths_arcanum_v29_runtime";
        private static readonly Vector2 AcademiesWorldHalfSize = DLWElementProcessingComplexCatalog.ExpandedWorldHalfSize;
        private static readonly Vector2 FivePathsArcanumWorldSize = new Vector2(3200f, 3200f);
        private static readonly Vector2 CapitalSpaceportWorldSize = new Vector2(2800f, 1866.5f);
        private static readonly Vector2 ShipDealershipWorldSize = new Vector2(1350f, 1012.5f);
        private static readonly Vector2 ShipDealershipPosition = new Vector2(2250f, -120f);
        private static readonly Vector2 ShipExchangeWorldSize = new Vector2(1150f, 766.7f);
        private static readonly Vector2 ShipExchangePosition = new Vector2(-2250f, -120f);
        private static readonly Vector2 RepairStationWorldSize = new Vector2(1700f, 1700f);
        // The north axis must stay clear for the bidirectional route to Imperial Port #17.
        internal static readonly Vector2 RepairStationPosition = new Vector2(0f, -2050f);
        private static readonly Vector2 ModuleWorkshopWorldSize = new Vector2(1200f, 1183f);
        // Close enough to be discovered from the capital platform at the normal far zoom,
        // while keeping clear of the western exchange and the central docking corridor.
        private static readonly Vector2 ModuleWorkshopPosition = new Vector2(-2100f, 1600f);

        private DynastyDistrictConfig config;
        private bool configured;
        private RectTransform safeAreaRoot;
        private RectTransform worldObjectsRoot;
        private RectTransform militaryInfirmaryObject;
        private RectTransform playerCapsule;
        private GameObject militaryInfirmaryPanel;
        private readonly List<AcademyInteriorObject> academyObjects = new List<AcademyInteriorObject>(3);
        private GameObject academyObjectPanel;
        private TMP_Text academyObjectTitle;
        private TMP_Text academyObjectBody;
        private AcademyInteriorObject activeAcademyObject;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;

        private sealed class AcademyInteriorObject
        {
            internal RectTransform Root;
            internal string SceneName;
            internal string Title;
            internal string Description;
            internal Color Accent;
        }

        private enum TechforgeStationLayout
        {
            Drone,
            Module,
            EnergyCell,
            Mechatronics
        }

        internal void Configure(DynastyDistrictConfig district)
        {
            if (configured)
                return;
            config = district;
            configured = true;
            BuildDistrict();
            ApplySafeArea(true);
        }

        private void Update()
        {
            if (lastSafeArea != Screen.safeArea || lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height)
                ApplySafeArea(false);
            UpdateMilitaryInfirmaryObject();
            UpdateAcademyObjects();
        }

        private void BuildDistrict()
        {
            GameObject canvasObject = new GameObject(config.SceneName + "Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            Stretch(canvasRect);
            Image background = CreateImage(canvasRect, "DistrictBackground", Color.white);
            DLWOrbitalSceneLayout.ApplySharedBackground(background);
            Stretch(background.rectTransform);

            safeAreaRoot = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            safeAreaRoot.SetParent(canvasRect, false);
            Stretch(safeAreaRoot);
            worldObjectsRoot = DLWOrbitalSceneLayout.CreateWorldObjectsRoot(canvasRect, safeAreaRoot);
            DLWElementProcessingComplexRuntime.ConfigureWorld(worldObjectsRoot, config.SceneName);

            Image header = CreatePanel(safeAreaRoot, "DistrictHeader", new Color(0.018f, 0.027f, 0.044f, 0.97f), config.Accent);
            SetAnchors(header.rectTransform, new Vector2(0.025f, 0.89f), new Vector2(0.975f, 0.975f));
            string parentLabel = config.IsGate ? "УГЛЕРОДНЫЙ ПОЯС" : string.IsNullOrWhiteSpace(config.ParentLabel) ? "ЦЕНТР СТОЛИЦЫ" : config.ParentLabel;
            bool unsafeOuterShortcut = IsOuterOrbitNode(config.SceneName) &&
                string.IsNullOrWhiteSpace(config.ParentSceneName);
            bool isFrontierOnlineSector = config.SceneName == DynastyDistrictCatalog.WastelandScene;
            if (config.SceneName != DynastyDistrictCatalog.MilitaryDistrictScene &&
                config.SceneName != DynastyDistrictCatalog.EngineeringSectorScene &&
                config.SceneName != DynastyDistrictCatalog.SolarCrownScene && !unsafeOuterShortcut &&
                !isFrontierOnlineSector)
            {
                Button back = CreateButton(header.rectTransform, "Back", "‹  В " + parentLabel, new Color(0.045f, 0.075f, 0.105f, 1f), config.Accent, ReturnBack, 17f);
                SetAnchors(back.image.rectTransform, new Vector2(0.012f, 0.14f), new Vector2(0.24f, 0.86f));
            }
            else
            {
                string orbitLabel = isFrontierOnlineSector ? "ВНЕШНИЙ ONLINE-СЕКТОР" :
                    config.SceneName == DynastyDistrictCatalog.EngineeringSectorScene
                        ? "ИНЖЕНЕРНЫЙ ПРОМЫШЛЕННЫЙ КОНТУР"
                        : config.SceneName == DynastyDistrictCatalog.SolarCrownScene
                            ? "ЗЕЛЁНЫЙ ПОЯС · СОЛНЕЧНЫЙ ВЕНЕЦ"
                        : "I ИМПЕРСКАЯ ОРБИТА";
                TMP_Text orbit = CreateText(header.rectTransform, "Orbit", orbitLabel, 16f, FontStyles.Bold, TextAlignmentOptions.Left);
                SetAnchors(orbit.rectTransform, new Vector2(0.025f, 0.14f), new Vector2(0.25f, 0.86f));
                orbit.color = isFrontierOnlineSector ? config.Accent : new Color(1f, 0.62f, 0.24f, 1f);
            }
            if (isFrontierOnlineSector || config.SceneName == DynastyDistrictCatalog.MilitaryDistrictScene)
            {
                TMP_Text locationTitle = CreateText(header.rectTransform, "LocationTitle", config.Title, 19f,
                    FontStyles.Bold, TextAlignmentOptions.Center);
                SetAnchors(locationTitle.rectTransform, new Vector2(0.28f, 0.14f), new Vector2(0.62f, 0.86f));
                locationTitle.color = new Color(0.9f, 0.94f, 0.97f, 1f);
            }
            TMP_Text cluster = CreateText(header.rectTransform, "Cluster", "СЕКТОР  ·  " + config.ClusterId.ToUpperInvariant(), 15f, FontStyles.Bold, TextAlignmentOptions.Right);
            SetAnchors(cluster.rectTransform, new Vector2(0.65f, 0.15f), new Vector2(0.975f, 0.85f));
            cluster.color = config.Accent;

            if (config.SceneName == "DLW_Vineyards")
                BuildIceReservoirs(worldObjectsRoot, header.rectTransform);
            else
            {
                // Install only the approved shipyard, never the legacy military composition.
                if (config.SceneName == DynastyDistrictCatalog.MilitaryDistrictScene)
                {
                    BuildMilitaryShipyard();
                    BuildMedicalRecoveryDock();
                }
                else if (config.SceneName == DynastyDistrictCatalog.MilitaryInfirmaryScene)
                    DLWMilitaryInfirmaryController.Create(worldObjectsRoot, safeAreaRoot, header.rectTransform);
                else if (config.SceneName == DynastyDistrictCatalog.AcademiesScene)
                    BuildAcademyObjects(header.rectTransform);
                else if (config.SceneName == DynastyDistrictCatalog.DiplomaticDistrictScene)
                    BuildChancelleryStation(header.rectTransform);
                else if (config.SceneName == DynastyDistrictCatalog.PlanetarySpaceportScene)
                {
                    BuildCapitalSpaceport(header.rectTransform);
                    BuildFuelStation(CapitalPublicFuelStationResourcePath, "CapitalPublicFuelStation",
                        "СТОЛИЧНАЯ ПУБЛИЧНАЯ ЗАПРАВКА", new Vector2(2550f, -2050f),
                        new Vector2(1500f, 1400f), new Color(1f, 0.62f, 0.24f, 1f), 0.8f, 500000);
                }
                else if (config.SceneName == DynastyDistrictCatalog.DocksScene)
                {
                    BuildFuelStation(ImperialSpaceportFuelStationResourcePath, "ImperialSpaceportFuelStation",
                        "ИМПЕРСКАЯ ЗАПРАВОЧНАЯ СТАНЦИЯ", Vector2.zero,
                        new Vector2(1750f, 1750f), new Color(0.32f, 0.88f, 1f, 1f), 2.4f, 1000000);
                }
                else if (config.SceneName == "DLW_LibraryMagicHouse")
                    BuildKnowledgeArchiveStation(header.rectTransform);
                else if (config.SceneName == DynastyDistrictCatalog.RecreationZoneScene)
                    BuildWhiteCircleSector(header.rectTransform);
                else if (config.SceneName == DynastyDistrictCatalog.PrisonScene)
                    BuildOrbitalPrison(header.rectTransform);
                else if (config.SceneName == DynastyDistrictCatalog.WastelandScene)
                    BuildZeroUlcer();
                else if (config.SceneName == "DLW_CityHospital")
                    BuildImperialTechforgeProductionCluster(header.rectTransform);
                else if (config.SceneName == DynastyDistrictCatalog.EngineeringSectorScene)
                    BuildVacuumQuartzGlassworks(header.rectTransform);
            }
            DLWElementProcessingComplexRuntime.Build(worldObjectsRoot, safeAreaRoot, config.SceneName);
            DLWProfessionInfrastructureCatalog.Build(worldObjectsRoot, safeAreaRoot, config.SceneName);
            if (config.SceneName == DynastyDistrictCatalog.MilitaryDistrictScene)
            {
                DLWPlayerCapsuleController capsule = worldObjectsRoot
                    .GetComponentInChildren<DLWPlayerCapsuleController>(true);
                if (capsule == null)
                    capsule = DLWPlayerCapsuleController.Create(worldObjectsRoot);
                // Assign the direct-entry fallback before navigation applies gate arrival memory.
                capsule?.SetInitialSpawnPosition(new Vector2(0f, -1450f));
            }
            DLWOrbitalSceneLayout.InstallNavigation(worldObjectsRoot, safeAreaRoot);
            DLWElementProcessingComplexRuntime.InstallTerminals(worldObjectsRoot, safeAreaRoot, config.SceneName);
            DLWProfessionWorkOrdersRuntime.Install(worldObjectsRoot, safeAreaRoot);
            if (config.SceneName == DynastyDistrictCatalog.AcademiesScene)
            {
                DLWPlayerCapsuleController capsule = worldObjectsRoot
                    .GetComponentInChildren<DLWPlayerCapsuleController>(true);
                capsule?.SetInitialSpawnPosition(new Vector2(0f, -3600f));
            }
            if (config.SceneName == DynastyDistrictCatalog.DiplomaticDistrictScene)
            {
                DLWPlayerCapsuleController capsule = worldObjectsRoot
                    .GetComponentInChildren<DLWPlayerCapsuleController>(true);
                capsule?.SetInitialSpawnPosition(new Vector2(0f, -1650f));
            }
            if (config.SceneName == "DLW_Vineyards")
            {
                DLWIceReservoirRuntime iceRuntime = worldObjectsRoot.GetComponent<DLWIceReservoirRuntime>();
                iceRuntime?.InstallRefineryInteraction();
            }
        }

        private void BuildMilitaryShipyard()
        {
            const string resourcePath = "DynastyLegacy/dlw_imperial_military_shipyard_v12";
            Sprite sprite = global::DownloadedResources.Load<Sprite>(resourcePath) ??
                global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_imperial_military_shipyard_v1");
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Military shipyard sprite is missing: " + resourcePath);
                return;
            }

            RectTransform station = new GameObject("ImperialMilitaryShipyard",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            station.SetParent(worldObjectsRoot, false);
            station.anchorMin = station.anchorMax = station.pivot = new Vector2(0.5f, 0.5f);
            station.anchoredPosition = Vector2.zero;
            station.sizeDelta = new Vector2(3000f, 2000f);
            station.SetSiblingIndex(Mathf.Min(1, worldObjectsRoot.childCount - 1));
            Image visual = station.GetComponent<Image>();
            visual.sprite = sprite;
            visual.color = Color.white;
            visual.preserveAspect = true;
            visual.raycastTarget = false;

            // Collision follows structural beams, leaving the three transparent dock interiors clear.
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(0f, 550f), new Vector2(1470f, 210f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(0f, 600f), new Vector2(200f, 360f));
            for (int side = -1; side <= 1; side += 2)
            {
                station.gameObject.AddComponent<DLWOrbitalObstacle>()
                    .Configure(new Vector2(side * 1280f, -20f), new Vector2(100f, 390f));
                station.gameObject.AddComponent<DLWOrbitalObstacle>()
                    .Configure(new Vector2(side * 790f, -20f), new Vector2(100f, 390f));
                station.gameObject.AddComponent<DLWOrbitalObstacle>()
                    .Configure(new Vector2(side * 1035f, -380f), new Vector2(290f, 110f));
                station.gameObject.AddComponent<DLWOrbitalObstacle>()
                    .Configure(new Vector2(side * 345f, -170f), new Vector2(115f, 660f));
            }
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(0f, -820f), new Vector2(400f, 130f));
            DLWMilitaryShipyardRuntime.Create(station, worldObjectsRoot, safeAreaRoot);
        }

        private void BuildMedicalRecoveryDock()
        {
            const string resourcePath = "DynastyLegacy/dlw_military_medical_recovery_dock_v15";
            Sprite sprite = global::DownloadedResources.Load<Sprite>(resourcePath) ??
                global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_military_infirmary_v1");
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Medical recovery dock sprite is missing: " + resourcePath);
                return;
            }

            RectTransform dock = new GameObject("ImperialMedicalRecoveryDock4",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            dock.SetParent(worldObjectsRoot, false);
            dock.anchorMin = dock.anchorMax = dock.pivot = new Vector2(0.5f, 0.5f);
            dock.anchoredPosition = new Vector2(-3900f, 1250f);
            dock.sizeDelta = new Vector2(1500f, 1050f);
            dock.SetSiblingIndex(Mathf.Min(1, worldObjectsRoot.childCount - 1));
            Image image = dock.GetComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;
            dock.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(Vector2.zero, new Vector2(620f, 390f));
            DLWWorldInteractionTarget.Attach(dock, DLWInteractionTargetKind.Npc,
                "imperial-medical-recovery-dock-4", "МЕДИЦИНСКИЙ ПРИЁМНЫЙ ДОК №25",
                "ИМПЕРСКАЯ СЛУЖБА СПАСЕНИЯ · 40 МЕСТ", new Vector2(1350f, 930f), null,
                "Орбитальный лазарет и капсульный приёмник",
                "Принимает только физически доставленные спасательным челноком капсулы. " +
                "Лечение начинается после подвоза лекарств, воды, кислорода, гигиенических материалов и энергии.");
        }

        private void BuildVacuumQuartzGlassworks(RectTransform header)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(VacuumGlassworksResourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Vacuum quartz glassworks sprite is missing: " +
                    VacuumGlassworksResourcePath);
                return;
            }
            Color accent = new Color(0.28f, 0.9f, 1f, 1f);
            RectTransform station = new GameObject("VacuumQuartzGlassworks", typeof(RectTransform))
                .GetComponent<RectTransform>();
            station.SetParent(worldObjectsRoot, false);
            station.anchorMin = station.anchorMax = station.pivot = new Vector2(0.5f, 0.5f);
            station.anchoredPosition = new Vector2(2100f, 650f);
            station.sizeDelta = new Vector2(1500f, 1000f);
            station.SetSiblingIndex(Mathf.Min(1, worldObjectsRoot.childCount - 1));

            Image aura = CreateImage(station, "VacuumQuartzGlassworksAura",
                new Color(accent.r, accent.g, accent.b, 0.14f));
            aura.sprite = sprite;
            aura.preserveAspect = true;
            aura.raycastTarget = false;
            Stretch(aura.rectTransform, new Vector2(-20f, -20f), new Vector2(20f, 20f));
            Image body = CreateImage(station, "VacuumQuartzGlassworksBody", Color.white);
            body.sprite = sprite;
            body.preserveAspect = true;
            body.raycastTarget = false;
            Stretch(body.rectTransform);

            TMP_Text label = CreateText(station, "VacuumQuartzGlassworksLabel",
                "ВАКУУМНЫЙ СТЕКОЛЬНЫЙ КОМПЛЕКС 35-А\nПЛАВКА · ОЧИСТКА · ФОРМОВАНИЕ",
                17f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchored(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1000f, 72f),
                new Vector2(0f, -570f), new Vector2(0.5f, 0.5f));
            label.color = accent;

            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(0f, 105f), new Vector2(285f, 255f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(-500f, 70f), new Vector2(190f, 220f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(500f, 70f), new Vector2(190f, 220f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(0f, -245f), new Vector2(280f, 105f));
            station.gameObject.AddComponent<DLWFloatingObjectMotion>().Configure(3f, 0.3f, 2.6f);
            DLWVacuumGlassworksTerminal.Create(safeAreaRoot, station);

            TMP_Text locationTitle = CreateText(header, "LocationTitle",
                "ИНЖЕНЕРНЫЙ СЕКТОР 35 · ВАКУУМНОЕ СТЕКЛО", 18f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(locationTitle.rectTransform, new Vector2(0.25f, 0.14f), new Vector2(0.7f, 0.86f));
            locationTitle.color = accent;
        }

        private void BuildImperialTechforgeProductionCluster(RectTransform header)
        {
            BuildTechforgeStation(
                ImperialTechforgeDroneStationResourcePath,
                "ImperialDroneManufacturingStation",
                "ДРОНОВАЯ МАНУФАКТУРА 26-А\nСБОРКА · ИСПЫТАНИЯ · ЗАПУСК ДРОНОВ",
                new Vector2(-2200f, 700f),
                new Vector2(1650f, 1100f),
                new Color(0.16f, 0.82f, 1f, 1f),
                1.7f,
                TechforgeStationLayout.Drone);

            BuildTechforgeStation(
                ImperialTechforgeModuleFoundryResourcePath,
                "ImperialUniversalModuleFoundry",
                "УНИВЕРСАЛЬНЫЙ МОДУЛЬНЫЙ ЗАВОД 26-Б\nВСЕ ТИПЫ КОРАБЕЛЬНЫХ МОДУЛЕЙ",
                new Vector2(0f, 700f),
                new Vector2(1500f, 1000f),
                new Color(0.22f, 0.75f, 1f, 1f),
                3.4f,
                TechforgeStationLayout.Module);

            BuildTechforgeStation(
                ImperialTechforgeEnergyCellPlantResourcePath,
                "ImperialEnergyCellManufacturingPlant",
                "ЗАВОД ЭНЕРГОЯЧЕЕК 26-В\nСИНТЕЗ · СТАБИЛИЗАЦИЯ · ЭНЕРГОХРАНЕНИЕ",
                new Vector2(2200f, 700f),
                new Vector2(1650f, 1100f),
                new Color(0.28f, 0.94f, 0.95f, 1f),
                5.1f,
                TechforgeStationLayout.EnergyCell);

            BuildTechforgeStation(
                ImperialTechforgeMechatronicsStationResourcePath,
                "ImperialMechatronicsKitStation",
                "СТАНЦИЯ МЕХАТРОННЫХ КОМПЛЕКТОВ 26-Г\nТОЧНАЯ СБОРКА · ПРИВОДЫ · АВТОМАТИКА",
                new Vector2(0f, -1150f),
                new Vector2(1200f, 800f),
                new Color(0.3f, 0.9f, 1f, 1f),
                6.8f,
                TechforgeStationLayout.Mechatronics);

            TMP_Text locationTitle = CreateText(header, "LocationTitle", "ИМПЕРСКАЯ ТЕХФОРДЖ · 26", 18f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(locationTitle.rectTransform, new Vector2(0.25f, 0.14f), new Vector2(0.65f, 0.86f));
            locationTitle.color = new Color(0.35f, 0.86f, 1f, 1f);
        }

        private void BuildTechforgeStation(string resourcePath, string objectName, string labelText,
            Vector2 position, Vector2 size, Color accent, float motionPhase, TechforgeStationLayout layout)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(resourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Imperial Techforge station sprite is missing: " + resourcePath);
                return;
            }

            RectTransform station = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
            station.SetParent(worldObjectsRoot, false);
            station.anchorMin = station.anchorMax = station.pivot = new Vector2(0.5f, 0.5f);
            station.anchoredPosition = position;
            station.sizeDelta = size;
            station.SetSiblingIndex(Mathf.Min(1, worldObjectsRoot.childCount - 1));

            Image aura = CreateImage(station, objectName + "Aura", new Color(accent.r, accent.g, accent.b, 0.16f));
            aura.sprite = sprite;
            aura.preserveAspect = true;
            aura.raycastTarget = false;
            Stretch(aura.rectTransform, new Vector2(-20f, -20f), new Vector2(20f, 20f));

            Image body = CreateImage(station, objectName + "Body", Color.white);
            body.sprite = sprite;
            body.preserveAspect = true;
            body.raycastTarget = false;
            Stretch(body.rectTransform);

            TMP_Text label = CreateText(station, objectName + "Label", labelText, 16f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchored(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1000f, 64f),
                new Vector2(0f, -size.y * 0.56f), new Vector2(0.5f, 0.5f));
            label.color = new Color(accent.r, accent.g, accent.b, 0.96f);

            if (layout == TechforgeStationLayout.Drone)
            {
                station.gameObject.AddComponent<DLWOrbitalObstacle>()
                    .Configure(Vector2.zero, new Vector2(340f, 280f));
                station.gameObject.AddComponent<DLWOrbitalObstacle>()
                    .Configure(new Vector2(-540f, 0f), new Vector2(250f, 175f));
                station.gameObject.AddComponent<DLWOrbitalObstacle>()
                    .Configure(new Vector2(540f, 0f), new Vector2(250f, 175f));
                station.gameObject.AddComponent<DLWOrbitalObstacle>()
                    .Configure(new Vector2(0f, 350f), new Vector2(145f, 165f));
                station.gameObject.AddComponent<DLWOrbitalObstacle>()
                    .Configure(new Vector2(0f, -350f), new Vector2(145f, 165f));
            }
            else if (layout == TechforgeStationLayout.Module)
            {
                station.gameObject.AddComponent<DLWOrbitalObstacle>()
                    .Configure(Vector2.zero, new Vector2(430f, 330f));
                station.gameObject.AddComponent<DLWOrbitalObstacle>()
                    .Configure(new Vector2(-480f, 0f), new Vector2(230f, 205f));
                station.gameObject.AddComponent<DLWOrbitalObstacle>()
                    .Configure(new Vector2(480f, 0f), new Vector2(230f, 205f));
                DLWModuleFoundryRuntime.Create(station, worldObjectsRoot, safeAreaRoot);
            }
            else if (layout == TechforgeStationLayout.EnergyCell)
            {
                station.gameObject.AddComponent<DLWOrbitalObstacle>()
                    .Configure(Vector2.zero, new Vector2(390f, 300f));
                station.gameObject.AddComponent<DLWOrbitalObstacle>()
                    .Configure(new Vector2(-500f, 0f), new Vector2(270f, 235f));
                station.gameObject.AddComponent<DLWOrbitalObstacle>()
                    .Configure(new Vector2(500f, 0f), new Vector2(270f, 235f));
                station.gameObject.AddComponent<DLWEnergyCellFactoryStatus>().Configure(label);
            }
            else
            {
                station.gameObject.AddComponent<DLWOrbitalObstacle>()
                    .Configure(new Vector2(0f, 20f), new Vector2(235f, 175f));
                station.gameObject.AddComponent<DLWOrbitalObstacle>()
                    .Configure(new Vector2(-385f, 5f), new Vector2(115f, 125f));
                station.gameObject.AddComponent<DLWOrbitalObstacle>()
                    .Configure(new Vector2(385f, 5f), new Vector2(115f, 125f));
                station.gameObject.AddComponent<DLWOrbitalObstacle>()
                    .Configure(new Vector2(0f, -245f), new Vector2(80f, 65f));
                DLWMechatronicsProductionTerminal.Create(safeAreaRoot, station);
            }

            station.gameObject.AddComponent<DLWFloatingObjectMotion>().Configure(3f, 0.34f, motionPhase);
        }

        private void BuildCapitalSpaceport(RectTransform header)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(CapitalSpaceportResourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Capital spaceport sprite is missing: " + CapitalSpaceportResourcePath);
                return;
            }

            RectTransform platform = new GameObject("CapitalSpaceportParking", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            platform.SetParent(worldObjectsRoot, false);
            platform.anchorMin = new Vector2(0.5f, 0.5f);
            platform.anchorMax = new Vector2(0.5f, 0.5f);
            platform.pivot = new Vector2(0.5f, 0.5f);
            platform.anchoredPosition = Vector2.zero;
            platform.sizeDelta = CapitalSpaceportWorldSize;
            platform.SetSiblingIndex(Mathf.Min(1, worldObjectsRoot.childCount - 1));

            Image visual = platform.GetComponent<Image>();
            visual.sprite = sprite;
            visual.color = Color.white;
            visual.preserveAspect = true;
            visual.raycastTarget = false;

            platform.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(Vector2.zero, new Vector2(242.5f, 242.5f));
            DLWCapitalSpaceportDockingRuntime.Create(platform, worldObjectsRoot, safeAreaRoot);
            BuildShipDealership();
            BuildRepairStation();
            DLWRescueSalvageRuntime.Create(worldObjectsRoot, safeAreaRoot,
                worldObjectsRoot.Find("LanterCivilianRepairStation") as RectTransform, platform);
            BuildModuleWorkshop();
            BuildTransportTrainingCenter();

            TMP_Text locationTitle = CreateText(header, "LocationTitle", "СТОЛИЧНЫЙ КОСМОПОРТ «ЛАНТЕР»", 18f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(locationTitle.rectTransform, new Vector2(0.25f, 0.14f), new Vector2(0.65f, 0.86f));
            locationTitle.color = new Color(1f, 0.72f, 0.32f, 1f);
        }

        private void BuildFuelStation(string resourcePath, string objectName, string labelText,
            Vector2 position, Vector2 size, Color accent, float phase, int reserveCapacity)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(resourcePath);
            if (sprite == null && objectName == "ImperialSpaceportFuelStation")
                sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_imperial_spaceport_fuel_station_v1");
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Fuel station sprite is missing: " + resourcePath);
                return;
            }

            RectTransform station = new GameObject(objectName, typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            station.SetParent(worldObjectsRoot, false);
            station.anchorMin = station.anchorMax = station.pivot = new Vector2(0.5f, 0.5f);
            station.anchoredPosition = position;
            station.sizeDelta = size;
            Image visual = station.GetComponent<Image>();
            visual.sprite = sprite;
            visual.color = Color.white;
            visual.preserveAspect = true;
            visual.raycastTarget = false;
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(Vector2.zero, size * 0.31f);
            station.gameObject.AddComponent<DLWStorageAnchoredDrift>()
                .Configure(new Vector2(7f, 4f), 0.025f, phase);

            TMP_Text label = CreateText(station, "FuelStationLabel", labelText + "\nГОТОВОЕ ТОПЛИВО · ВЫДАЧА КОРАБЛЯМ",
                18f, FontStyles.Bold, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(0f, -24f);
            label.rectTransform.sizeDelta = new Vector2(950f, 86f);
            label.color = accent;
            station.gameObject.AddComponent<DLWFuelStationStatusLabel>()
                .Configure(label, labelText, reserveCapacity);
        }

        private void BuildTransportTrainingCenter()
        {
            const string resource = "DynastyLegacy/dlw_lanter_training_center_v15";
            Sprite sprite = global::DownloadedResources.Load<Sprite>(resource);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Training center sprite is missing: " + resource);
                return;
            }
            var station = new GameObject(DLWTransportTrainingRuntime.StationId, typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            station.SetParent(worldObjectsRoot, false);
            station.anchorMin = station.anchorMax = station.pivot = new Vector2(.5f, .5f);
            // Clear of both the default layout and the current saved Lanter layout,
            // including the lower entrance and the automatic approach arc.
            station.anchoredPosition = new Vector2(2150f, 1850f);
            station.sizeDelta = new Vector2(1500f, 1150f);
            var visual = station.GetComponent<Image>();
            visual.sprite = sprite; visual.color = Color.white;
            visual.preserveAspect = true; visual.raycastTarget = false;
            TMP_Text label = CreateText(station, "TrainingCenterLabel", "УЧЕБНЫЙ ЦЕНТР «ЛАНТЕР»", 18f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.5f, 0f);
            label.rectTransform.pivot = new Vector2(.5f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(0f, -28f);
            label.rectTransform.sizeDelta = new Vector2(880f, 56f);
            label.color = new Color(.32f, .88f, 1f, .96f);
            // Classroom wings and the upper dome are solid; leave the lower pad open.
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(-510f, 0f), new Vector2(200f, 220f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(510f, 0f), new Vector2(200f, 220f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(0f, 330f), new Vector2(295f, 190f));
            DLWTransportTrainingRuntime.Create(station, worldObjectsRoot, safeAreaRoot);
        }

        private void BuildShipDealership()
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(ShipDealershipResourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Lanter ship dealership sprite is missing: " +
                    ShipDealershipResourcePath);
                return;
            }

            RectTransform dealership = new GameObject("LanterShipDealership", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            dealership.SetParent(worldObjectsRoot, false);
            dealership.anchorMin = new Vector2(0.5f, 0.5f);
            dealership.anchorMax = new Vector2(0.5f, 0.5f);
            dealership.pivot = new Vector2(0.5f, 0.5f);
            dealership.anchoredPosition = ShipDealershipPosition;
            dealership.sizeDelta = ShipDealershipWorldSize;

            Image visual = dealership.GetComponent<Image>();
            visual.sprite = sprite;
            visual.color = Color.white;
            visual.preserveAspect = true;
            visual.raycastTarget = false;

            TMP_Text label = CreateText(dealership, "DealershipLabel", "КОРАБЕЛЬНЫЙ САЛОН", 18f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(0f, -34f);
            label.rectTransform.sizeDelta = new Vector2(760f, 54f);
            label.color = new Color(0.32f, 0.88f, 1f, 0.96f);

            dealership.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(Vector2.zero, new Vector2(540f, 390f));
            DLWShipDealershipStoreRuntime.Create(dealership, worldObjectsRoot, safeAreaRoot);
            BuildShipExchange();
        }

        private void BuildShipExchange()
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(ShipExchangeResourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Lanter ship exchange sprite is missing: " +
                    ShipExchangeResourcePath);
                return;
            }

            RectTransform exchange = new GameObject("LanterShipExchange", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            exchange.SetParent(worldObjectsRoot, false);
            exchange.anchorMin = new Vector2(0.5f, 0.5f);
            exchange.anchorMax = new Vector2(0.5f, 0.5f);
            exchange.pivot = new Vector2(0.5f, 0.5f);
            exchange.anchoredPosition = ShipExchangePosition;
            exchange.sizeDelta = ShipExchangeWorldSize;

            Image visual = exchange.GetComponent<Image>();
            visual.sprite = sprite;
            visual.color = Color.white;
            visual.preserveAspect = true;
            visual.raycastTarget = false;

            TMP_Text label = CreateText(exchange, "ShipExchangeLabel", "КОРАБЕЛЬНАЯ БИРЖА «ЛАНТЕР»", 17f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(0f, -28f);
            label.rectTransform.sizeDelta = new Vector2(760f, 52f);
            label.color = new Color(0.32f, 0.88f, 1f, 0.96f);

            exchange.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(Vector2.zero, new Vector2(445f, 295f));
        }

        private void BuildRepairStation()
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(RepairStationResourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Lanter civilian repair station sprite is missing: " +
                    RepairStationResourcePath);
                return;
            }

            RectTransform station = new GameObject("LanterCivilianRepairStation", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            station.SetParent(worldObjectsRoot, false);
            station.anchorMin = station.anchorMax = new Vector2(0.5f, 0.5f);
            station.pivot = new Vector2(0.5f, 0.5f);
            station.anchoredPosition = RepairStationPosition;
            station.sizeDelta = RepairStationWorldSize;

            Image visual = station.GetComponent<Image>();
            visual.sprite = sprite;
            visual.color = Color.white;
            visual.preserveAspect = true;
            visual.raycastTarget = false;

            TMP_Text label = CreateText(station, "RepairStationLabel", "РЕМОНТНЫЙ ДОК «ЛАНТЕР»", 18f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(0f, -38f);
            label.rectTransform.sizeDelta = new Vector2(820f, 56f);
            label.color = new Color(0.32f, 0.88f, 1f, 0.96f);

            // Solid service wings are collision geometry. The lower center and repair cradle
            // deliberately remain open for the automatic docking corridor.
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(0f, 650f), new Vector2(720f, 130f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(-700f, 30f), new Vector2(125f, 500f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(700f, 30f), new Vector2(125f, 500f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(-510f, -650f), new Vector2(205f, 130f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(510f, -650f), new Vector2(205f, 130f));

            DLWCivilianRepairStationRuntime.Create(station, worldObjectsRoot, safeAreaRoot);
        }

        private void BuildModuleWorkshop()
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(ModuleWorkshopResourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Lanter module workshop sprite is missing: " +
                    ModuleWorkshopResourcePath);
                return;
            }

            RectTransform station = new GameObject("LanterModuleWorkshop", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            station.SetParent(worldObjectsRoot, false);
            station.anchorMin = station.anchorMax = station.pivot = new Vector2(0.5f, 0.5f);
            station.anchoredPosition = ModuleWorkshopPosition;
            station.sizeDelta = ModuleWorkshopWorldSize;

            Image visual = station.GetComponent<Image>();
            visual.sprite = sprite;
            visual.color = Color.white;
            visual.preserveAspect = true;
            visual.raycastTarget = false;

            TMP_Text label = CreateText(station, "ModuleWorkshopLabel",
                "КОРАБЕЛЬНАЯ МОДУЛЬНАЯ МАСТЕРСКАЯ «ЛАНТЕР»", 18f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(0f, -34f);
            label.rectTransform.sizeDelta = new Vector2(920f, 56f);
            label.color = new Color(1f, 0.68f, 0.25f, 0.98f);

            // The hull is solid, while the central mounting cradle and its lower approach
            // stay open for the future module-installation docking interaction.
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(-620f, 0f), new Vector2(190f, 590f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(620f, 0f), new Vector2(190f, 590f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(0f, 620f), new Vector2(430f, 145f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(-390f, -620f), new Vector2(180f, 140f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(390f, -620f), new Vector2(180f, 140f));
            DLWModuleWorkshopRuntime.Create(station, worldObjectsRoot, safeAreaRoot);
        }

        private void BuildChancelleryStation(RectTransform header)
        {
            Color gold = new Color(0.93f, 0.72f, 0.31f, 1f);
            TMP_Text locationTitle = CreateText(header, "LocationTitle", LocalizedChancelleryTitle(), 18f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(locationTitle.rectTransform, new Vector2(0.27f, 0.14f), new Vector2(0.64f, 0.86f));
            locationTitle.color = gold;

            RectTransform station = new GameObject("ImperialChancelleryCentralBureau", typeof(RectTransform))
                .GetComponent<RectTransform>();
            station.SetParent(worldObjectsRoot, false);
            SetAnchored(station, new Vector2(0.5f, 0.5f), new Vector2(2450f, 2240f), Vector2.zero,
                new Vector2(0.5f, 0.5f));

            Image visual = CreateImage(station, "CentralBureauStation", Color.white);
            visual.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_chancellery_central_bureau_v08") ??
                global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_imperial_chancellery_station_v1");
            visual.preserveAspect = true;
            visual.raycastTarget = false;
            Stretch(visual.rectTransform);

            TMP_Text label = CreateText(station, "StationLabel", LocalizedCentralBureauTitle(), 18f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchored(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(1040f, 54f),
                new Vector2(0f, -70f), new Vector2(0.5f, 1f));
            label.color = new Color(1f, 0.82f, 0.42f, 0.96f);

            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(Vector2.zero, new Vector2(650f, 650f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(-835f, 0f), new Vector2(390f, 285f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(835f, 0f), new Vector2(390f, 285f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(0f, 745f), new Vector2(310f, 430f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(0f, -745f), new Vector2(310f, 430f));
            station.gameObject.AddComponent<DLWFloatingObjectMotion>().Configure(3.5f, 0.025f, 0.8f);

            DLWProfessionDutyRuntime.Create(station, safeAreaRoot, worldObjectsRoot,
                "negotiation", "ИМПЕРСКАЯ МЕДИАЦИЯ",
                "Завершённый двусторонний бартер: обе стороны подтвердили условия и реально передали ценность. Одна пара участников учитывается не чаще одного раза в сутки.");

            BuildDynastyStation();
        }

        private void BuildDynastyStation()
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(DynastyStationResourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Dynasty Station sprite is missing: " +
                    DynastyStationResourcePath);
                return;
            }

            Color dynastyGold = new Color(1f, 0.72f, 0.2f, 1f);
            RectTransform station = new GameObject("DynastyStation", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            station.SetParent(worldObjectsRoot, false);
            station.anchorMin = station.anchorMax = new Vector2(0.5f, 0.5f);
            station.pivot = new Vector2(0.5f, 0.5f);
            station.anchoredPosition = new Vector2(3300f, -1250f);
            station.sizeDelta = new Vector2(2500f, 2000f);

            Image visual = station.GetComponent<Image>();
            visual.sprite = sprite;
            visual.color = Color.white;
            visual.preserveAspect = true;
            visual.raycastTarget = false;

            TMP_Text label = CreateText(station, "StationLabel", LocalizedDynastyStationTitle(), 19f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchored(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(1040f, 58f),
                new Vector2(0f, -46f), new Vector2(0.5f, 1f));
            label.color = dynastyGold;

            // The radial hull is solid, but the circular docking atrium remains open.
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(0f, 405f), new Vector2(700f, 235f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(0f, -405f), new Vector2(700f, 235f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(-455f, 0f), new Vector2(225f, 570f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(455f, 0f), new Vector2(225f, 570f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(-920f, 0f), new Vector2(430f, 300f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(920f, 0f), new Vector2(430f, 300f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(0f, 770f), new Vector2(320f, 270f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(0f, -770f), new Vector2(320f, 270f));
            station.gameObject.AddComponent<DLWFloatingObjectMotion>().Configure(2.4f, 0.012f, 2.6f);
            DLWDynastyStationRuntime.Create(station, worldObjectsRoot, safeAreaRoot);
        }

        private void BuildKnowledgeArchiveStation(RectTransform header)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(KnowledgeArchiveResourcePath) ??
                global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_imperial_knowledge_archive_v1");
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Knowledge archive sprite is missing: " +
                    KnowledgeArchiveResourcePath);
                return;
            }

            Color archiveGold = new Color(0.94f, 0.72f, 0.3f, 1f);
            TMP_Text locationTitle = CreateText(header, "LocationTitle", "АРХИВ «КОРНИ ПАМЯТИ» · 2", 18f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(locationTitle.rectTransform, new Vector2(0.25f, 0.14f), new Vector2(0.65f, 0.86f));
            locationTitle.color = archiveGold;

            RectTransform station = new GameObject("ImperialKnowledgeArchive", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            station.SetParent(worldObjectsRoot, false);
            station.anchorMin = station.anchorMax = new Vector2(0.5f, 0.5f);
            station.pivot = new Vector2(0.5f, 0.5f);
            station.anchoredPosition = Vector2.zero;
            station.sizeDelta = new Vector2(2360f, 2360f);
            station.SetSiblingIndex(Mathf.Min(1, worldObjectsRoot.childCount - 1));

            Image visual = station.GetComponent<Image>();
            visual.sprite = sprite;
            visual.color = Color.white;
            visual.preserveAspect = true;
            visual.raycastTarget = false;

            TMP_Text label = CreateText(station, "ArchiveLabel", "ИМПЕРСКИЙ АРХИВ «КОРНИ ПАМЯТИ»", 19f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(0f, -42f);
            label.rectTransform.sizeDelta = new Vector2(1000f, 58f);
            label.color = new Color(1f, 0.8f, 0.38f, 0.96f);

            // Central Hall of Memory and the four sealed archive wings are solid world geometry.
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(Vector2.zero, new Vector2(510f, 510f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(-760f, 0f), new Vector2(340f, 390f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(760f, 0f), new Vector2(340f, 390f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(0f, 755f), new Vector2(360f, 355f));
            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(new Vector2(0f, -755f), new Vector2(360f, 355f));
            station.gameObject.AddComponent<DLWFloatingObjectMotion>().Configure(3f, 0.018f, 1.15f);
            DLWKnowledgeArchiveRuntime.Create(station, worldObjectsRoot, safeAreaRoot);
        }

        private void BuildWhiteCircleSector(RectTransform header)
        {
            Sprite cathedralSprite = global::DownloadedResources.Load<Sprite>(WhiteCircleCathedralResourcePath);
            Sprite inquisitionSprite = global::DownloadedResources.Load<Sprite>(InquisitionChamberResourcePath);
            if (cathedralSprite == null || inquisitionSprite == null)
            {
                Debug.LogError("[DynastyLegacy] White Circle sector sprites are missing: " +
                    WhiteCircleCathedralResourcePath + " / " + InquisitionChamberResourcePath);
                return;
            }

            TMP_Text locationTitle = CreateText(header, "LocationTitle", "СЕКТОР БЕЛОГО КРУГА · 13/30", 18f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(locationTitle.rectTransform, new Vector2(0.25f, 0.14f), new Vector2(0.65f, 0.86f));
            locationTitle.color = new Color(0.76f, 0.9f, 1f, 1f);

            BuildWhiteCircleStation(
                "WhiteCircleCathedral",
                cathedralSprite,
                new Vector2(-1500f, 260f),
                new Vector2(1580f, 1528f),
                "СОБОР БЕЛОГО КРУГА",
                new Color(0.67f, 0.9f, 1f, 0.97f),
                525f,
                0.012f,
                0.2f);

            BuildWhiteCircleStation(
                "ImperialInquisitionChamber",
                inquisitionSprite,
                new Vector2(1500f, -260f),
                new Vector2(1500f, 1500f),
                "ПАЛАТА ИМПЕРСКОЙ ИНКВИЗИЦИИ",
                new Color(1f, 0.42f, 0.24f, 0.97f),
                535f,
                -0.01f,
                2.1f);

            DLWWhiteCircleProfessionRuntime.Create(
                worldObjectsRoot.Find("WhiteCircleCathedral") as RectTransform,
                worldObjectsRoot.Find("ImperialInquisitionChamber") as RectTransform,
                safeAreaRoot,
                worldObjectsRoot);
        }

        private void BuildWhiteCircleStation(
            string objectName,
            Sprite sprite,
            Vector2 position,
            Vector2 size,
            string labelText,
            Color labelColor,
            float obstacleRadius,
            float rotationSpeed,
            float motionPhase)
        {
            RectTransform station = new GameObject(objectName, typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            station.SetParent(worldObjectsRoot, false);
            station.anchorMin = station.anchorMax = station.pivot = new Vector2(0.5f, 0.5f);
            station.anchoredPosition = position;
            station.sizeDelta = size;
            station.SetSiblingIndex(Mathf.Min(1, worldObjectsRoot.childCount - 1));

            Image visual = station.GetComponent<Image>();
            visual.sprite = sprite;
            visual.color = Color.white;
            visual.preserveAspect = true;
            visual.raycastTarget = false;

            TMP_Text label = CreateText(station, objectName + "Label", labelText, 18f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(0f, -32f);
            label.rectTransform.sizeDelta = new Vector2(980f, 56f);
            label.color = labelColor;

            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(Vector2.zero, new Vector2(obstacleRadius, obstacleRadius));
            station.gameObject.AddComponent<DLWFloatingObjectMotion>()
                .Configure(3f, rotationSpeed, motionPhase);
        }

        private void BuildOrbitalPrison(RectTransform header)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(OrbitalPrisonResourcePath) ??
                global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_imperial_orbital_prison_v1");
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Orbital prison sprite is missing: " + OrbitalPrisonResourcePath);
                return;
            }

            TMP_Text locationTitle = CreateText(header, "LocationTitle", "ТЮРЕМНЫЙ СПУТНИК · 29", 18f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(locationTitle.rectTransform, new Vector2(0.25f, 0.14f), new Vector2(0.65f, 0.86f));
            locationTitle.color = new Color(0.72f, 0.86f, 0.94f, 1f);

            RectTransform station = new GameObject("ImperialOrbitalPrison", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            station.SetParent(worldObjectsRoot, false);
            station.anchorMin = station.anchorMax = station.pivot = new Vector2(0.5f, 0.5f);
            station.anchoredPosition = Vector2.zero;
            station.sizeDelta = new Vector2(2100f, 2100f);
            station.SetSiblingIndex(Mathf.Min(1, worldObjectsRoot.childCount - 1));

            Image visual = station.GetComponent<Image>();
            visual.sprite = sprite;
            visual.color = Color.white;
            visual.preserveAspect = true;
            visual.raycastTarget = false;

            TMP_Text label = CreateText(station, "OrbitalPrisonLabel", "ИМПЕРСКАЯ ОРБИТАЛЬНАЯ ТЮРЬМА", 18f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(0f, -38f);
            label.rectTransform.sizeDelta = new Vector2(980f, 56f);
            label.color = new Color(0.72f, 0.86f, 0.94f, 0.97f);

            station.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(Vector2.zero, new Vector2(760f, 760f));
            station.gameObject.AddComponent<DLWFloatingObjectMotion>()
                .Configure(2.5f, 0.004f, 1.4f);
        }

        private void BuildZeroUlcer()
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(ZeroUlcerResourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Zero Ulcer sprite is missing: " + ZeroUlcerResourcePath);
                return;
            }

            RectTransform ulcer = new GameObject("CorrosionZeroUlcer_K0", typeof(RectTransform))
                .GetComponent<RectTransform>();
            ulcer.SetParent(worldObjectsRoot, false);
            SetAnchored(ulcer, new Vector2(0.5f, 0.5f), new Vector2(920f, 920f), Vector2.zero,
                new Vector2(0.5f, 0.5f));
            ulcer.SetSiblingIndex(Mathf.Min(1, worldObjectsRoot.childCount - 1));

            Image visual = CreateImage(ulcer, "ZeroUlcerBody", Color.white);
            visual.sprite = sprite;
            visual.preserveAspect = true;
            visual.raycastTarget = false;
            Stretch(visual.rectTransform);

            RectTransform spawnMouth = new GameObject("CorrosionSpawnMouth", typeof(RectTransform))
                .GetComponent<RectTransform>();
            spawnMouth.SetParent(ulcer, false);
            SetAnchored(spawnMouth, new Vector2(0.5f, 0.5f), new Vector2(40f, 40f), Vector2.zero,
                new Vector2(0.5f, 0.5f));

            TMP_Text label = CreateText(ulcer, "ZeroUlcerLabel",
                "НУЛЕВАЯ ЯЗВА · К-0\nПЕРВИЧНЫЙ ОЧАГ · ФОРМИРУЕТ К-1 / К-2", 17f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchored(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(720f, 74f),
                new Vector2(0f, -54f), new Vector2(0.5f, 1f));
            label.color = new Color(0.88f, 0.42f, 0.68f, 0.96f);

            DLWOrbitalObstacle obstacle = ulcer.gameObject.AddComponent<DLWOrbitalObstacle>();
            obstacle.Configure(Vector2.zero, new Vector2(285f, 285f));
            ulcer.gameObject.AddComponent<DLWZeroUlcerSpawnerRuntime>()
                .Configure(visual.rectTransform, spawnMouth, obstacle, worldObjectsRoot, 600f);
        }

        private static string LocalizedChancelleryTitle()
        {
            GameLanguage language = AppSettings.I != null ? AppSettings.I.Language : GameLanguage.Russian;
            return language switch
            {
                GameLanguage.English => "IMPERIAL CHANCELLERY · 5",
                GameLanguage.Turkish => "İMPARATORLUK BÜROSU · 5",
                GameLanguage.German => "KAISERLICHE KANZLEI · 5",
                _ => "ИМПЕРСКАЯ КАНЦЕЛЯРИЯ · 5",
            };
        }

        private static string LocalizedCentralBureauTitle()
        {
            GameLanguage language = AppSettings.I != null ? AppSettings.I.Language : GameLanguage.Russian;
            return language switch
            {
                GameLanguage.English => "CENTRAL BUREAU · LICENSING CHAMBER",
                GameLanguage.Turkish => "MERKEZ BÜRO · LİSANS DAİRESİ",
                GameLanguage.German => "ZENTRALBÜRO · LIZENZKAMMER",
                _ => "ЦЕНТРАЛЬНОЕ БЮРО · ПАЛАТА ЛИЦЕНЗИЙ",
            };
        }

        private static string LocalizedDynastyStationTitle()
        {
            GameLanguage language = AppSettings.I != null ? AppSettings.I.Language : GameLanguage.Russian;
            return language switch
            {
                GameLanguage.English => "DYNASTY STATION",
                GameLanguage.Turkish => "HANEDANLAR İSTASYONU",
                GameLanguage.German => "DYNASTIENSTATION",
                _ => "СТАНЦИЯ ДИНАСТИЙ",
            };
        }

        private static bool IsOuterOrbitNode(string sceneName)
        {
            for (int i = 0; i < DynastyOrbitCatalog.Nodes.Length; i++)
            {
                DynastyOrbitNodeDefinition node = DynastyOrbitCatalog.Nodes[i];
                if (node.SceneName == sceneName && node.Belt == DynastyOrbitBelt.Outer)
                    return true;
            }
            return false;
        }

        private void BuildAcademyObjects(RectTransform header)
        {
            TMP_Text locationTitle = CreateText(header, "LocationTitle", "АКАДЕМИИ · 8 · АРКАНУМ ПЯТИ ПУТЕЙ", 18f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(locationTitle.rectTransform, new Vector2(0.28f, 0.14f), new Vector2(0.64f, 0.86f));
            locationTitle.color = new Color(0.58f, 0.8f, 1f, 1f);

            CreateFivePathsArcanumStation();
            CreateAcademyStation("ImperialGenomicArchive", ImperialGenomicArchiveResourcePath,
                "ИМПЕРСКИЙ ГЕНОМНЫЙ АРХИВ", new Vector2(-6000f, 1700f),
                new Color(0.45f, 0.82f, 1f, 1f));
            CreateAcademyStation("ImperialScienceCenter", ImperialScienceCenterResourcePath,
                "ИМПЕРСКИЙ НАУЧНО-ИССЛЕДОВАТЕЛЬСКИЙ ЦЕНТР", new Vector2(-6000f, -1700f),
                new Color(0.96f, 0.76f, 0.28f, 1f));
            CreateAcademyStation("ImperialScientificSynthesisLaboratory",
                ImperialScientificSynthesisLabResourcePath,
                "ИМПЕРСКАЯ ЛАБОРАТОРИЯ НАУЧНОГО СИНТЕЗА", new Vector2(6000f, 1700f),
                new Color(0.38f, 0.94f, 0.72f, 1f));
            DLWArcanumSynthesisProfessionRuntime.Create(
                worldObjectsRoot.Find("FivePathsArcanum") as RectTransform,
                worldObjectsRoot.Find("ImperialScientificSynthesisLaboratory") as RectTransform,
                safeAreaRoot, worldObjectsRoot);
        }

        private void CreateFivePathsArcanumStation()
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(FivePathsArcanumResourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Five Paths Arcanum sprite is missing: " +
                    FivePathsArcanumResourcePath);
                return;
            }

            RectTransform root = new GameObject("FivePathsArcanum", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            root.SetParent(worldObjectsRoot, false);
            SetAnchored(root, new Vector2(0.5f, 0.5f), FivePathsArcanumWorldSize, Vector2.zero,
                new Vector2(0.5f, 0.5f));
            Image visual = root.GetComponent<Image>();
            visual.color = Color.white;
            DLWArcanumRasterPlacement.Apply(root, visual, sprite);

            TMP_Text label = CreateText(root, "StationLabel", "АРКАНУМ ПЯТИ ПУТЕЙ",
                20f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchored(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(1900f, 64f),
                new Vector2(0f, -24f), new Vector2(0.5f, 1f));
            label.color = new Color(0.98f, 0.73f, 0.28f, 1f);

            root.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(Vector2.zero, new Vector2(700f, 700f));
            Vector2[] wingCenters =
            {
                new Vector2(-1080f, 1080f), new Vector2(1080f, 1080f),
                new Vector2(-1080f, -1080f), new Vector2(1080f, -1080f)
            };
            for (int i = 0; i < wingCenters.Length; i++)
                root.gameObject.AddComponent<DLWOrbitalObstacle>()
                    .Configure(wingCenters[i], new Vector2(400f, 400f));

            CreateArcanumBridgeObstacle(root, "NorthWestBridge", new Vector2(-540f, 540f), -45f);
            CreateArcanumBridgeObstacle(root, "NorthEastBridge", new Vector2(540f, 540f), 45f);
            CreateArcanumBridgeObstacle(root, "SouthWestBridge", new Vector2(-540f, -540f), 45f);
            CreateArcanumBridgeObstacle(root, "SouthEastBridge", new Vector2(540f, -540f), -45f);
            DLWNavigationTarget.Attach(root, "АРКАНУМ ПЯТИ ПУТЕЙ", 1800f);
            DLWFivePathsArcanumRuntime.Create(root, worldObjectsRoot, safeAreaRoot);
        }

        private static void CreateArcanumBridgeObstacle(RectTransform parent, string name,
            Vector2 position, float angle)
        {
            RectTransform bridge = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            bridge.SetParent(parent, false);
            bridge.anchorMin = bridge.anchorMax = bridge.pivot = new Vector2(0.5f, 0.5f);
            bridge.sizeDelta = new Vector2(850f, 230f);
            bridge.anchoredPosition = position;
            bridge.localRotation = Quaternion.Euler(0f, 0f, angle);
            bridge.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(Vector2.zero, bridge.sizeDelta * 0.5f);
        }

        private void CreateAcademyStation(string objectId, string resourcePath, string title,
            Vector2 position, Color accent)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(resourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Academy station sprite is missing: " + resourcePath);
                return;
            }

            RectTransform root = new GameObject(objectId, typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            root.SetParent(worldObjectsRoot, false);
            SetAnchored(root, new Vector2(0.5f, 0.5f), new Vector2(1700f, 1700f), position,
                new Vector2(0.5f, 0.5f));
            Image visual = root.GetComponent<Image>();
            visual.sprite = sprite;
            visual.color = Color.white;
            visual.preserveAspect = true;
            visual.raycastTarget = false;

            TMP_Text label = CreateText(root, "StationLabel", title, 17f, FontStyles.Bold,
                TextAlignmentOptions.Center);
            bool isSynthesisLaboratory = objectId == "ImperialScientificSynthesisLaboratory";
            SetAnchored(label.rectTransform, new Vector2(0.5f, 0f),
                isSynthesisLaboratory ? new Vector2(1220f, 92f) : new Vector2(1120f, 52f),
                new Vector2(0f, -22f), new Vector2(0.5f, 1f));
            label.color = accent;

            if (isSynthesisLaboratory)
            {
                label.gameObject.AddComponent<DLWScientificSynthesisStorageLabel>().Configure(label, title);
                DLWScientificSynthesisTerminal.Create(safeAreaRoot, root);
                Sprite resourceIcon = global::DownloadedResources.Load<Sprite>(DroneNitrideCompositeIconResourcePath);
                if (resourceIcon != null)
                {
                    Image cargoIcon = new GameObject("SynthesisResourceIcon", typeof(RectTransform),
                        typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
                    cargoIcon.transform.SetParent(root, false);
                    SetAnchored(cargoIcon.rectTransform, new Vector2(0.5f, 0f), new Vector2(92f, 92f),
                        new Vector2(-620f, -20f), new Vector2(0.5f, 1f));
                    cargoIcon.sprite = resourceIcon;
                    cargoIcon.preserveAspect = true;
                    cargoIcon.raycastTarget = false;
                }
            }
            else if (objectId == "ImperialGenomicArchive")
            {
                DLWProfessionDutyRuntime.Create(root, safeAreaRoot, worldObjectsRoot,
                    "biotechnology", "БИОТЕХНОЛОГИЧЕСКИЙ ДОПУСК",
                    "Практика подтверждается только архивированной сервером партией после расхода реального лекарственного биоматериала.");
                DLWScienceLabRuntime.Create(root, safeAreaRoot, worldObjectsRoot,
                    "biotechnology", "БИОТЕХНОЛОГИЧЕСКИЙ ЦИКЛ", "ПОДГОТОВИТЬ БИОПАРТИЮ",
                    "ГЕНОМНЫЙ АРХИВ", "Чистая культура → секвенирование → запись в архив.",
                    "1 ед. лекарственной биомассы.", "ПЕРЕДАТЬ ОБРАЗЕЦ", "АРХИВИРОВАТЬ РЕЗУЛЬТАТ",
                    "БИОТЕХНОЛОГИЧЕСКАЯ ПАРТИЯ АРХИВИРОВАНА");
            }
            else if (objectId == "ImperialScienceCenter")
            {
                DLWProfessionDutyRuntime.CreateMany(root, safeAreaRoot, worldObjectsRoot,
                    "НАУЧНЫЕ ДОПУСКИ", new[] { "anomalies", "ecology" },
                    new[] { "ИССЛЕДОВАНИЕ АНОМАЛИЙ", "ЭКОЛОГИЧЕСКАЯ ОЦЕНКА" },
                    new[]
                    {
                        "Практика подтверждается только завершённым серверным циклом наблюдения, анализа и сдачи научного отчёта.",
                        "Практика подтверждается только принятой сервером оценкой модели из трёх реальных потоков биомассы."
                    });
                DLWAnomalyResearchRuntime.Create(root, safeAreaRoot, worldObjectsRoot);
                DLWScienceLabRuntime.Create(root, safeAreaRoot, worldObjectsRoot,
                    "ecology", "ЭКОЛОГИЧЕСКАЯ ОЦЕНКА", "СОБРАТЬ МИКРОЭКОСИСТЕМУ",
                    "НАУЧНЫЙ ЦЕНТР", "Сбор модели → наблюдение баланса → контрольная оценка.",
                    "По 1 ед. пищевой, лекарственной и технической биомассы.",
                    "ПЕРЕДАТЬ МАТЕРИАЛЫ", "СДАТЬ ОЦЕНКУ", "ЭКОЛОГИЧЕСКАЯ ОЦЕНКА ПРИНЯТА");
            }

            root.gameObject.AddComponent<DLWOrbitalObstacle>()
                .Configure(Vector2.zero, new Vector2(620f, 620f));
            DLWNavigationTarget.Attach(root, title, 720f);
        }

        private void CreateAcademyObject(string title, string sceneName, string description, Vector2 position, Color accent, string symbol)
        {
            RectTransform root = new GameObject(title, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(worldObjectsRoot, false);
            SetAnchored(root, new Vector2(0.5f, 0.5f), new Vector2(820f, 560f), position, new Vector2(0.5f, 0.5f));

            Image spine = CreatePanel(root, "StationSpine", new Color(0.035f, 0.065f, 0.11f, 1f), new Color(accent.r, accent.g, accent.b, 0.9f));
            SetAnchored(spine.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(560f, 135f), Vector2.zero, new Vector2(0.5f, 0.5f));
            spine.raycastTarget = false;
            for (int side = -1; side <= 1; side += 2)
            {
                Image wing = CreatePanel(root, side < 0 ? "LeftModule" : "RightModule", new Color(accent.r * 0.16f, accent.g * 0.16f, accent.b * 0.16f, 1f), new Color(accent.r, accent.g, accent.b, 0.72f));
                SetAnchored(wing.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(180f, 260f), new Vector2(side * 245f, 0f), new Vector2(0.5f, 0.5f));
                wing.rectTransform.localRotation = Quaternion.Euler(0f, 0f, side * 12f);
                wing.raycastTarget = false;
            }
            TMP_Text emblem = CreateText(root, "Emblem", symbol, 104f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchored(emblem.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(180f, 180f), Vector2.zero, new Vector2(0.5f, 0.5f));
            emblem.color = accent;
            TMP_Text label = CreateText(root, "ObjectLabel", title, 15f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchored(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(780f, 44f), new Vector2(0f, -18f), new Vector2(0.5f, 1f));
            label.color = new Color(accent.r, accent.g, accent.b, 0.92f);

            root.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, new Vector2(350f, 215f));
            root.gameObject.AddComponent<DLWFloatingObjectMotion>().Configure(8f, 0.065f, academyObjects.Count * 1.4f);
            academyObjects.Add(new AcademyInteriorObject { Root = root, SceneName = sceneName, Title = title, Description = description, Accent = accent });
        }

        private void UpdateAcademyObjects()
        {
            if (academyObjects.Count == 0 || academyObjectPanel == null)
                return;
            DLWPlayerCapsuleController controller = null;
            if (playerCapsule == null && worldObjectsRoot != null)
            {
                controller = worldObjectsRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
                if (controller != null)
                    playerCapsule = controller.transform as RectTransform;
            }
            if (playerCapsule == null)
                return;

            if (controller == null)
                controller = playerCapsule.GetComponent<DLWPlayerCapsuleController>();
            if (controller != null && DLWTransitArrivalMemory.TryConsume(DynastyDistrictCatalog.AcademiesScene, out string sourceScene, out _))
            {
                for (int i = 0; i < academyObjects.Count; i++)
                {
                    if (academyObjects[i].SceneName != sourceScene)
                        continue;
                    controller.SetInitialSpawnPosition(academyObjects[i].Root.anchoredPosition + new Vector2(0f, -620f));
                    DLWTransitArrivalMemory.Clear();
                    break;
                }
            }

            AcademyInteriorObject nearest = null;
            float nearestDistance = float.MaxValue;
            for (int i = 0; i < academyObjects.Count; i++)
            {
                float distance = Vector2.Distance(playerCapsule.anchoredPosition, academyObjects[i].Root.anchoredPosition);
                if (distance < nearestDistance)
                {
                    nearest = academyObjects[i];
                    nearestDistance = distance;
                }
            }
            SetActiveAcademyObject(nearestDistance <= 430f ? nearest : null);
        }

        private void SetActiveAcademyObject(AcademyInteriorObject value)
        {
            if (activeAcademyObject == value)
                return;
            activeAcademyObject = value;
            if (value == null)
            {
                academyObjectPanel.SetActive(false);
                return;
            }
            academyObjectTitle.text = value.Title;
            academyObjectTitle.color = value.Accent;
            academyObjectBody.text = value.Description;
            academyObjectPanel.SetActive(true);
        }

        private void EnterActiveAcademyObject()
        {
            if (activeAcademyObject != null)
                LoadScene(activeAcademyObject.SceneName);
        }

        private void BuildMilitaryInfirmaryObject(RectTransform header)
        {
            TMP_Text locationTitle = CreateText(header, "LocationTitle", "ВОЕННЫЙ КОМПЛЕКС · 4", 18f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(locationTitle.rectTransform, new Vector2(0.28f, 0.14f), new Vector2(0.64f, 0.86f));
            locationTitle.color = new Color(1f, 0.68f, 0.46f, 1f);

            RectTransform root = new GameObject("MilitaryInfirmaryObject25", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(worldObjectsRoot, false);
            SetAnchored(root, new Vector2(0.5f, 0.5f), new Vector2(900f, 620f), new Vector2(1650f, 520f), new Vector2(0.5f, 0.5f));
            militaryInfirmaryObject = root;

            Image spine = CreatePanel(root, "ArmoredSpine", new Color(0.045f, 0.11f, 0.12f, 1f), new Color(0.47f, 0.9f, 0.72f, 0.92f));
            SetAnchored(spine.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(590f, 150f), Vector2.zero, new Vector2(0.5f, 0.5f));
            spine.raycastTarget = false;

            Image medicalAxis = CreatePanel(root, "MedicalAxis", new Color(0.12f, 0.42f, 0.35f, 1f), new Color(0.72f, 1f, 0.88f, 0.9f));
            SetAnchored(medicalAxis.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(120f, 420f), Vector2.zero, new Vector2(0.5f, 0.5f));
            medicalAxis.raycastTarget = false;

            for (int side = -1; side <= 1; side += 2)
            {
                Image ward = CreatePanel(root, side < 0 ? "LeftWard" : "RightWard", new Color(0.075f, 0.19f, 0.2f, 1f), new Color(0.38f, 0.78f, 0.67f, 0.8f));
                SetAnchored(ward.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(210f, 280f), new Vector2(side * 265f, 0f), new Vector2(0.5f, 0.5f));
                ward.raycastTarget = false;
            }

            TMP_Text cross = CreateText(root, "MedicalCross", "+", 112f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchored(cross.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(160f, 160f), Vector2.zero, new Vector2(0.5f, 0.5f));
            cross.color = new Color(0.72f, 1f, 0.88f, 0.96f);

            TMP_Text label = CreateText(root, "ObjectLabel", "ОБЪЕКТ 25 · ВОЕННЫЙ ЛАЗАРЕТ", 16f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchored(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(720f, 44f), new Vector2(0f, -20f), new Vector2(0.5f, 1f));
            label.color = new Color(0.55f, 0.95f, 0.8f, 0.92f);

            root.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, new Vector2(390f, 235f));
            root.gameObject.AddComponent<DLWFloatingObjectMotion>().Configure(7f, 0.07f, 1.25f);

            Image panel = CreatePanel(safeAreaRoot, "MilitaryInfirmaryInteraction", new Color(0.012f, 0.035f, 0.04f, 0.98f), new Color(0.47f, 0.9f, 0.72f, 0.95f));
            SetAnchors(panel.rectTransform, new Vector2(0.31f, 0.22f), new Vector2(0.69f, 0.46f));
            TMP_Text title = CreateText(panel.rectTransform, "Title", "ВОЕННЫЙ ЛАЗАРЕТ · ОБЪЕКТ 25", 22f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(title.rectTransform, new Vector2(0.06f, 0.67f), new Vector2(0.94f, 0.9f));
            title.color = new Color(0.55f, 0.95f, 0.8f, 1f);
            TMP_Text body = CreateText(panel.rectTransform, "Body", "Медицинский модуль Военного комплекса: лечение, протезирование и восстановление защитников Империи.", 15f, FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchors(body.rectTransform, new Vector2(0.08f, 0.34f), new Vector2(0.92f, 0.66f));
            body.color = new Color(0.82f, 0.9f, 0.9f, 1f);
            Button enter = CreateButton(panel.rectTransform, "EnterMilitaryInfirmary", "ВОЙТИ В ЛАЗАРЕТ", new Color(0.04f, 0.13f, 0.12f, 1f), new Color(0.55f, 0.95f, 0.8f, 1f), () => LoadScene(DynastyDistrictCatalog.MilitaryInfirmaryScene), 16f);
            SetAnchors(enter.image.rectTransform, new Vector2(0.25f, 0.075f), new Vector2(0.75f, 0.3f));
            militaryInfirmaryPanel = panel.gameObject;
            militaryInfirmaryPanel.SetActive(false);
        }

        private void UpdateMilitaryInfirmaryObject()
        {
            if (militaryInfirmaryObject == null || militaryInfirmaryPanel == null)
                return;
            if (playerCapsule == null && worldObjectsRoot != null)
            {
                DLWPlayerCapsuleController controller = worldObjectsRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
                if (controller != null)
                {
                    playerCapsule = controller.transform as RectTransform;
                    if (DLWTransitArrivalMemory.TryConsume(DynastyDistrictCatalog.MilitaryDistrictScene, out string sourceScene, out _) && sourceScene == DynastyDistrictCatalog.MilitaryInfirmaryScene)
                    {
                        controller.SetInitialSpawnPosition(militaryInfirmaryObject.anchoredPosition + new Vector2(0f, -650f));
                        DLWTransitArrivalMemory.Clear();
                    }
                }
            }
            bool nearby = playerCapsule != null && Vector2.Distance(playerCapsule.anchoredPosition, militaryInfirmaryObject.anchoredPosition) <= 430f;
            if (militaryInfirmaryPanel.activeSelf != nearby)
                militaryInfirmaryPanel.SetActive(nearby);
        }

        private void BuildPlaceholderMonument(string parentLabel)
        {
            Image monument = CreatePanel(worldObjectsRoot, "DistrictMonument", new Color(0.025f, 0.034f, 0.054f, 0.78f), config.Accent);
            SetAnchors(monument.rectTransform, new Vector2(0.19f, 0.19f), new Vector2(0.81f, 0.82f));
            TMP_Text eyebrow = CreateText(monument.rectTransform, "Subtitle", config.Subtitle, 17f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(eyebrow.rectTransform, new Vector2(0.08f, 0.76f), new Vector2(0.92f, 0.86f));
            eyebrow.color = config.Accent;
            TMP_Text title = CreateText(monument.rectTransform, "Title", config.Title, 38f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(title.rectTransform, new Vector2(0.07f, 0.57f), new Vector2(0.93f, 0.76f));
            title.color = new Color(0.9f, 0.94f, 0.98f, 1f);
            TMP_Text description = CreateText(monument.rectTransform, "Description", config.Description, 21f, FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchors(description.rectTransform, new Vector2(0.11f, 0.34f), new Vector2(0.89f, 0.56f));
            description.color = new Color(0.78f, 0.85f, 0.92f, 1f);
            TMP_Text status = CreateText(monument.rectTransform, "Status", config.IsGate ? "ВРАТА ОТКРЫТЫ ДЛЯ ПЕРВОГО ВХОДА" : "РАЙОН ВЫДЕЛЕН В ОТДЕЛЬНОЕ ПРОСТРАНСТВО", 15f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(status.rectTransform, new Vector2(0.1f, 0.24f), new Vector2(0.9f, 0.33f));
            status.color = new Color(config.Accent.r, config.Accent.g, config.Accent.b, 0.82f);
            string primaryLabel = config.IsGate ? "ВОЙТИ В СТОЛИЦУ" : "ВЕРНУТЬСЯ В " + parentLabel;
            Button primary = CreateButton(monument.rectTransform, "PrimaryTransition", primaryLabel, new Color(config.Accent.r * 0.18f, config.Accent.g * 0.13f, config.Accent.b * 0.1f, 1f), config.Accent, PrimaryTransition, 20f);
            SetAnchors(primary.image.rectTransform, new Vector2(0.31f, 0.075f), new Vector2(0.69f, 0.21f));
        }

        private void BuildIceReservoirs(RectTransform parent, RectTransform header)
        {
            TMP_Text locationTitle = CreateText(header, "LocationTitle", "БЕЛОЕ БЕЗМОЛВИЕ · 31", 18f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(locationTitle.rectTransform, new Vector2(0.28f, 0.14f), new Vector2(0.64f, 0.86f));
            locationTitle.color = new Color(0.78f, 0.94f, 1f, 1f);

            DLWIceReservoirRuntime.Create(parent, safeAreaRoot);
        }

        private void CreateIceReservoir(RectTransform parent, string label, Vector2 position, Vector2 size, float phase)
        {
            RectTransform root = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            SetAnchored(root, new Vector2(0.5f, 0.5f), size, position, new Vector2(0.5f, 0.5f));

            Image glow = CreateImage(root, "ColdAura", new Color(0.26f, 0.82f, 1f, 0.24f));
            SetAnchored(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(size.x * 0.9f, 5f), Vector2.zero, new Vector2(0.5f, 0.5f));
            glow.raycastTarget = false;

            Image spine = CreatePanel(root, "StationSpine", new Color(0.035f, 0.095f, 0.14f, 0.98f), new Color(0.34f, 0.84f, 1f, 0.9f));
            SetAnchors(spine.rectTransform, new Vector2(0.17f, 0.42f), new Vector2(0.83f, 0.58f));
            spine.raycastTarget = false;

            RectTransform leftCrystal = CreateIceCrystal(root, "LeftIceMass", new Vector2(-size.x * 0.28f, 15f), size.y * 0.44f, -16f);
            RectTransform rightCrystal = CreateIceCrystal(root, "RightIceMass", new Vector2(size.x * 0.28f, -10f), size.y * 0.4f, 18f);
            RectTransform coreCrystal = CreateIceCrystal(root, "PurificationCore", Vector2.zero, size.y * 0.3f, 45f);

            for (int i = -2; i <= 2; i++)
            {
                Image tank = CreatePanel(root, "CryoTank" + (i + 3), new Color(0.12f, 0.36f, 0.48f, 0.98f), new Color(0.58f, 0.93f, 1f, 0.88f));
                SetAnchored(tank.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(66f, 116f), new Vector2(i * 98f, i % 2 == 0 ? 8f : -8f), new Vector2(0.5f, 0.5f));
                tank.raycastTarget = false;
            }

            TMP_Text name = CreateText(root, "ReservoirLabel", label, 15f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchored(name.rectTransform, new Vector2(0.5f, 0f), new Vector2(size.x, 42f), new Vector2(0f, -18f), new Vector2(0.5f, 1f));
            name.color = new Color(0.55f, 0.9f, 1f, 0.88f);

            root.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(new Vector2(-size.x * 0.26f, 0f), new Vector2(size.x * 0.22f, size.y * 0.3f));
            root.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(new Vector2(size.x * 0.26f, 0f), new Vector2(size.x * 0.22f, size.y * 0.3f));
            root.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, new Vector2(size.x * 0.25f, size.y * 0.18f));
            root.gameObject.AddComponent<DLWFloatingObjectMotion>().Configure(10f, 0.055f, phase);
            root.gameObject.AddComponent<DLWGrandGateRotation>().Configure(leftCrystal, rightCrystal, 0.55f + phase * 0.08f);
            coreCrystal.gameObject.AddComponent<DLWGrandGateRotation>().Configure(coreCrystal, null, -0.32f);
        }

        private RectTransform CreateIceCrystal(RectTransform parent, string name, Vector2 position, float size, float angle)
        {
            Image crystal = CreatePanel(parent, name, new Color(0.24f, 0.72f, 0.92f, 0.82f), new Color(0.75f, 0.96f, 1f, 0.9f));
            SetAnchored(crystal.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(size * 0.64f, size), position, new Vector2(0.5f, 0.5f));
            crystal.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
            crystal.raycastTarget = false;
            Image inner = CreateImage(crystal.rectTransform, "FrozenCore", new Color(0.76f, 0.96f, 1f, 0.48f));
            SetAnchors(inner.rectTransform, new Vector2(0.28f, 0.18f), new Vector2(0.72f, 0.82f));
            inner.raycastTarget = false;
            return crystal.rectTransform;
        }

        private void PrimaryTransition()
        {
            LoadScene(config.IsGate ? DynastyDistrictCatalog.CapitalCenterScene : ResolveParentScene());
        }

        private void ReturnBack()
        {
            LoadScene(config.IsGate ? DynastyDistrictCatalog.SlumsScene : ResolveParentScene());
        }

        private string ResolveParentScene()
        {
            return string.IsNullOrWhiteSpace(config.ParentSceneName) ? DynastyDistrictCatalog.CapitalCenterScene : config.ParentSceneName;
        }

        private static void LoadScene(string sceneName)
        {
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError("[DynastyLegacy] District scene is missing from Build Settings: " + sceneName);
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

        private static void CreateStars(RectTransform parent)
        {
            System.Random random = new System.Random(9341);
            for (int i = 0; i < 52; i++)
            {
                Image star = CreateImage(parent, "DistrictStar" + i, new Color(0.65f, 0.84f, 1f, 0.18f + (float)random.NextDouble() * 0.55f));
                float size = 1.5f + (float)random.NextDouble() * 2.5f;
                SetAnchored(star.rectTransform, new Vector2((float)random.NextDouble(), (float)random.NextDouble()), new Vector2(size, size), Vector2.zero, new Vector2(0.5f, 0.5f));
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
            Image image = CreatePanel(parent, name, background, new Color(foreground.r, foreground.g, foreground.b, 0.72f));
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            TMP_Text text = CreateText(image.rectTransform, "Label", label, fontSize, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, new Vector2(10f, 5f), new Vector2(-10f, -5f));
            text.color = foreground;
            DLWPhoneHudStyle.LegacyButton(button); return button;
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
    }

    [DisallowMultipleComponent]
    internal sealed class DLWZeroUlcerSpawnerRuntime : MonoBehaviour
    {
        private const int CutterCount = 3;
        private const int NeedlerCount = 2;
        private const float FirstSpawnDelay = 1.2f;
        private const float SpawnInterval = 1.45f;
        private RectTransform body;
        private RectTransform spawnMouth;
        private DLWOrbitalObstacle obstacle;
        private RectTransform worldRoot;
        private readonly DLWCorrosionCutterEntity[] cutters = new DLWCorrosionCutterEntity[CutterCount];
        private readonly DLWCorrosionNeedlerEntity[] needlers = new DLWCorrosionNeedlerEntity[NeedlerCount];
        private float baseAngle;
        private float phase;
        private float nextSpawnAt;
        private int nextSlot;

        internal float CurrentHealth { get; private set; }
        internal float MaximumHealth { get; private set; }
        internal bool SpawningEnabled { get; private set; }
        internal RectTransform SpawnMouth => spawnMouth;

        internal void Configure(RectTransform bodyVisual, RectTransform spawnOrigin,
            DLWOrbitalObstacle collisionObstacle, RectTransform movementRoot, float maximumHealth)
        {
            body = bodyVisual;
            spawnMouth = spawnOrigin;
            obstacle = collisionObstacle;
            worldRoot = movementRoot;
            MaximumHealth = Mathf.Max(1f, maximumHealth);
            CurrentHealth = MaximumHealth;
            SpawningEnabled = true;
            phase = 1.73f;
            baseAngle = body != null ? body.localEulerAngles.z : 0f;
            nextSpawnAt = Time.unscaledTime + FirstSpawnDelay;
            nextSlot = 0;
        }

        internal void SetSpawningEnabled(bool enabled)
        {
            SpawningEnabled = enabled && CurrentHealth > 0f;
        }

        internal void ApplyRuntimeHealth(float health)
        {
            CurrentHealth = Mathf.Clamp(health, 0f, MaximumHealth);
            if (CurrentHealth <= 0f)
            {
                SpawningEnabled = false;
                if (obstacle != null)
                    obstacle.enabled = false;
            }
        }

        private void Update()
        {
            if (body == null || CurrentHealth <= 0f)
                return;

            float time = Time.unscaledTime;
            float breath = 1f + Mathf.Sin(time * 0.72f + phase) * 0.012f;
            body.localScale = Vector3.one * breath;
            body.localRotation = Quaternion.Euler(0f, 0f,
                baseAngle + Mathf.Sin(time * 0.19f + phase) * 1.1f);

            if (!SpawningEnabled || worldRoot == null || nextSlot >= CutterCount + NeedlerCount ||
                time < nextSpawnAt)
                return;

            SpawnNext(nextSlot++);
            nextSpawnAt = time + SpawnInterval;
        }

        private void SpawnNext(int spawnIndex)
        {
            if (spawnIndex < CutterCount)
            {
                if (cutters[spawnIndex] == null)
                    cutters[spawnIndex] = DLWCorrosionCutterEntity.Create(
                        worldRoot, spawnMouth, obstacle, spawnIndex);
                return;
            }
            int needlerSlot = spawnIndex - CutterCount;
            if (needlerSlot >= 0 && needlerSlot < needlers.Length && needlers[needlerSlot] == null)
                needlers[needlerSlot] = DLWCorrosionNeedlerEntity.Create(
                    worldRoot, spawnMouth, obstacle, needlerSlot);
        }
    }

    internal enum DLWCorrosionCutterState
    {
        Emerging,
        Hunting,
        Telegraphing,
        Lunging,
        Recovering,
        Destroyed
    }

    [DisallowMultipleComponent]
    internal sealed class DLWCorrosionCutterEntity : MonoBehaviour, IDLWCombatTarget
    {
        private const string SpriteResourcePath = "DynastyLegacy/dlw_corrosion_cutter_k1_v1";
        private const float Health = 96f;
        private const float PatrolSpeed = 285f;
        private const float HuntSpeed = 410f;
        private const float LungeSpeed = 1120f;
        private const float Acceleration = 360f;
        private const float TurnSpeed = 210f;
        private const float AggressionRadius = 1700f;
        private const float AttackStartDistance = 720f;
        private const float ImpactDistance = 92f;
        private const float TelegraphSeconds = 0.72f;
        private const float LungeSeconds = 0.72f;
        private const float RecoverSeconds = 1.35f;
        private const float AttackCooldown = 2.7f;
        private static readonly Vector2 CollisionHalfSize = new Vector2(44f, 62f);

        private int slot;
        private RectTransform root;
        private RectTransform worldRoot;
        private RectTransform spawnMouth;
        private Image body;
        private Image healthBackground;
        private Image healthFill;
        private CanvasGroup canvasGroup;
        private DLWOrbitalObstacle ownObstacle;
        private DLWOrbitalObstacle ulcerObstacle;
        private DLWPlayerCapsuleController player;
        private DLWPlayerCorrosionDamageRuntime playerDamage;
        private readonly List<DLWOrbitalObstacle> obstacles = new List<DLWOrbitalObstacle>(32);
        private Vector2 velocity;
        private Vector2 lungeDirection = Vector2.up;
        private float currentHealth = Health;
        private float heading;
        private float stateTime;
        private float attackCooldown;
        private float damageFlash;
        private float obstacleRefreshAt;
        private bool impactApplied;
        private DLWCorrosionCutterState state;
        private bool hasOnlineState;
        private Vector2 onlinePosition;
        private Vector2 onlineVelocity;
        private float onlineAngle;
        private float onlineUpdatedAt;
        private long onlineRevision = -1;

        public int CombatEntityId => 91001 + slot;
        public float CurrentHealth => currentHealth;
        public float MaximumHealth => Health;
        public bool IsDestroyed => state == DLWCorrosionCutterState.Destroyed || currentHealth <= 0f;

        internal static DLWCorrosionCutterEntity Create(RectTransform parent, RectTransform spawnOrigin,
            DLWOrbitalObstacle sourceObstacle, int formationSlot)
        {
            if (parent == null)
                return null;
            Sprite sprite = global::DownloadedResources.Load<Sprite>(SpriteResourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Corrosion K-1 sprite is missing: " + SpriteResourcePath);
                return null;
            }

            RectTransform root = new GameObject("CorrosionCutter_K1_" + (formationSlot + 1),
                typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(118f, 178f);
            root.anchoredPosition = ResolveSpawnPosition(parent, spawnOrigin);
            root.localScale = Vector3.zero;
            root.SetAsLastSibling();

            Image image = new GameObject("CutterBody", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(root, false);
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = Vector2.zero;
            image.rectTransform.offsetMax = Vector2.zero;

            Image barBackground = CreateBar(root, "HealthBackground",
                new Color(0.055f, 0.015f, 0.026f, 0.9f));
            barBackground.rectTransform.anchorMin = barBackground.rectTransform.anchorMax =
                new Vector2(0.5f, 0f);
            barBackground.rectTransform.pivot = new Vector2(0.5f, 1f);
            barBackground.rectTransform.anchoredPosition = new Vector2(0f, -13f);
            barBackground.rectTransform.sizeDelta = new Vector2(112f, 7f);
            Image fill = CreateBar(barBackground.rectTransform, "HealthFill",
                new Color(0.92f, 0.13f, 0.22f, 0.96f));
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = new Vector2(1f, 1f);
            fill.rectTransform.offsetMax = new Vector2(-1f, -1f);

            DLWOrbitalObstacle collision = root.gameObject.AddComponent<DLWOrbitalObstacle>();
            collision.Configure(Vector2.zero, CollisionHalfSize);
            DLWCorrosionCutterEntity entity = root.gameObject.AddComponent<DLWCorrosionCutterEntity>();
            entity.slot = formationSlot;
            entity.root = root;
            entity.worldRoot = parent;
            entity.spawnMouth = spawnOrigin;
            entity.body = image;
            entity.healthBackground = barBackground;
            entity.healthFill = fill;
            entity.canvasGroup = root.GetComponent<CanvasGroup>();
            entity.ownObstacle = collision;
            entity.ulcerObstacle = sourceObstacle;
            entity.state = DLWCorrosionCutterState.Emerging;
            entity.stateTime = 0f;
            entity.heading = formationSlot * 120f;
            root.localRotation = Quaternion.Euler(0f, 0f, entity.heading);
            DLWWorldInteractionTarget.Attach(root, DLWInteractionTargetKind.Npc,
                "corrosion-cutter-k1-" + formationSlot,
                "ПОРОЖДЕНИЕ КОРРОЗИИ · К-1 «РЕЗАК»",
                "БЛИЖНЯЯ БОЕВАЯ ФОРМА · 96 HP", new Vector2(218f, 258f));
            DLWCorrosionOnlineRegistry.Register(entity, parent);
            DLWCombatTargetRegistry.Register(entity);
            return entity;
        }

        private static Vector2 ResolveSpawnPosition(RectTransform parent, RectTransform spawnOrigin)
        {
            if (spawnOrigin == null)
                return Vector2.zero;
            Vector3 world = spawnOrigin.TransformPoint(Vector3.zero);
            Vector3 local = parent.InverseTransformPoint(world);
            return new Vector2(local.x, local.y);
        }

        private static Image CreateBar(RectTransform parent, string objectName, Color color)
        {
            Image image = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private void Update()
        {
            if (root == null)
                return;
            float deltaTime = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            if (deltaTime <= 0f)
                return;
            stateTime += deltaTime;
            attackCooldown = Mathf.Max(0f, attackCooldown - deltaTime);
            damageFlash = Mathf.MoveTowards(damageFlash, 0f, deltaTime * 3.4f);

            if (hasOnlineState && Time.unscaledTime - onlineUpdatedAt <= 3.5f)
            {
                SimulateOnline(deltaTime);
                return;
            }

            if (IsDestroyed)
            {
                SimulateDestruction(deltaTime);
                return;
            }

            ResolvePlayer();
            RefreshObstacles();
            switch (state)
            {
                case DLWCorrosionCutterState.Emerging:
                    SimulateEmergence(deltaTime);
                    break;
                case DLWCorrosionCutterState.Telegraphing:
                    SimulateTelegraph(deltaTime);
                    break;
                case DLWCorrosionCutterState.Lunging:
                    SimulateLunge(deltaTime);
                    break;
                case DLWCorrosionCutterState.Recovering:
                    SimulateRecovery(deltaTime);
                    break;
                default:
                    SimulateHunt(deltaTime);
                    break;
            }
            UpdateVisuals(deltaTime);
        }

        private void ResolvePlayer()
        {
            if (player == null)
                player = FindAnyObjectByType<DLWPlayerCapsuleController>();
            if (player != null && playerDamage == null)
                playerDamage = DLWPlayerCorrosionDamageRuntime.GetOrCreate(player);
        }

        private void RefreshObstacles()
        {
            if (Time.unscaledTime < obstacleRefreshAt || worldRoot == null)
                return;
            obstacleRefreshAt = Time.unscaledTime + 1.2f;
            obstacles.Clear();
            obstacles.AddRange(worldRoot.GetComponentsInChildren<DLWOrbitalObstacle>(true));
        }

        private void SimulateEmergence(float deltaTime)
        {
            float progress = Mathf.Clamp01(stateTime / 1.35f);
            root.localScale = Vector3.one * Mathf.SmoothStep(0.08f, 1f, progress);
            Vector2 direction = Quaternion.Euler(0f, 0f, slot * 120f) * Vector2.up;
            velocity = Vector2.MoveTowards(velocity, direction * 390f, 520f * deltaTime);
            MoveAndTurn(deltaTime, false);
            if (progress >= 1f)
                ChangeState(DLWCorrosionCutterState.Hunting);
        }

        private void SimulateHunt(float deltaTime)
        {
            root.localScale = Vector3.one;
            RectTransform playerRoot = player != null ? player.transform as RectTransform : null;
            bool canAttack = playerRoot != null && !player.IsInSafeZone;
            Vector2 playerPosition = canAttack ? playerRoot.anchoredPosition : Vector2.zero;
            float playerDistance = canAttack ? Vector2.Distance(root.anchoredPosition, playerPosition) : float.MaxValue;
            if (canAttack && playerDistance <= AttackStartDistance && attackCooldown <= 0f)
            {
                lungeDirection = (playerPosition - root.anchoredPosition).normalized;
                if (lungeDirection.sqrMagnitude < 0.01f)
                    lungeDirection = Vector2.up;
                impactApplied = false;
                ChangeState(DLWCorrosionCutterState.Telegraphing);
                return;
            }

            Vector2 destination;
            float speed;
            if (canAttack && playerDistance <= AggressionRadius)
            {
                destination = playerPosition;
                speed = HuntSpeed;
            }
            else
            {
                double clock = DLWImperialWorldClock.UtcNowSeconds;
                float angle = (float)(clock * 7.5d + slot * 120d) * Mathf.Deg2Rad;
                float radius = 880f + slot * 185f;
                destination = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * radius;
                speed = PatrolSpeed;
            }

            Vector2 desired = destination - root.anchoredPosition;
            Vector2 desiredVelocity = desired.sqrMagnitude > 16f ? desired.normalized * speed : Vector2.zero;
            desiredVelocity += CalculateAvoidance(desiredVelocity) * 680f;
            velocity = Vector2.MoveTowards(velocity, Vector2.ClampMagnitude(desiredVelocity, HuntSpeed),
                Acceleration * deltaTime);
            MoveAndTurn(deltaTime, true);
        }

        private void SimulateTelegraph(float deltaTime)
        {
            velocity = Vector2.MoveTowards(velocity, Vector2.zero, 780f * deltaTime);
            heading = Mathf.MoveTowardsAngle(heading, DirectionToAngle(lungeDirection),
                TurnSpeed * 1.45f * deltaTime);
            root.localRotation = Quaternion.Euler(0f, 0f, heading);
            if (stateTime >= TelegraphSeconds)
            {
                velocity = lungeDirection * LungeSpeed;
                ChangeState(DLWCorrosionCutterState.Lunging);
            }
        }

        private void SimulateLunge(float deltaTime)
        {
            velocity = Vector2.MoveTowards(velocity, lungeDirection * LungeSpeed, 920f * deltaTime);
            MoveAndTurn(deltaTime, false);
            RectTransform playerRoot = player != null ? player.transform as RectTransform : null;
            if (!impactApplied && playerRoot != null && !player.IsInSafeZone &&
                Vector2.Distance(root.anchoredPosition, playerRoot.anchoredPosition) <= ImpactDistance)
            {
                impactApplied = true;
                playerDamage?.ApplyImpact(14f, lungeDirection * 540f);
            }
            if (stateTime >= LungeSeconds)
                ChangeState(DLWCorrosionCutterState.Recovering);
        }

        private void SimulateRecovery(float deltaTime)
        {
            velocity = Vector2.MoveTowards(velocity, Vector2.zero, 620f * deltaTime);
            MoveAndTurn(deltaTime, true);
            if (stateTime >= RecoverSeconds)
            {
                attackCooldown = AttackCooldown + slot * 0.42f;
                ChangeState(DLWCorrosionCutterState.Hunting);
            }
        }

        private void MoveAndTurn(float deltaTime, bool avoidObstacles)
        {
            if (avoidObstacles)
                velocity += CalculateAvoidance(velocity) * 520f * deltaTime;
            Vector2 position = root.anchoredPosition + velocity * deltaTime;
            ResolveCollisions(ref position);
            Vector2 half = DLWOrbitalSceneLayout.WorldHalfSize - new Vector2(105f, 125f);
            position.x = Mathf.Clamp(position.x, -half.x, half.x);
            position.y = Mathf.Clamp(position.y, -half.y, half.y);
            root.anchoredPosition = position;
            if (velocity.sqrMagnitude > 64f)
            {
                heading = Mathf.MoveTowardsAngle(heading, DirectionToAngle(velocity), TurnSpeed * deltaTime);
                root.localRotation = Quaternion.Euler(0f, 0f, heading);
            }
        }

        private Vector2 CalculateAvoidance(Vector2 intendedVelocity)
        {
            if (intendedVelocity.sqrMagnitude < 16f)
                return Vector2.zero;
            Vector2 result = Vector2.zero;
            for (int i = 0; i < obstacles.Count; i++)
            {
                DLWOrbitalObstacle candidate = obstacles[i];
                if (candidate == null || candidate == ownObstacle || !candidate.IsActive)
                    continue;
                if (candidate == ulcerObstacle && state == DLWCorrosionCutterState.Emerging)
                    continue;
                if (candidate.TryGetAvoidance(root.anchoredPosition, intendedVelocity, CollisionHalfSize,
                    270f, CombatEntityId, out Vector2 steering))
                    result += steering;
            }
            return Vector2.ClampMagnitude(result, 1f);
        }

        private void ResolveCollisions(ref Vector2 position)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                bool resolved = false;
                for (int i = 0; i < obstacles.Count; i++)
                {
                    DLWOrbitalObstacle candidate = obstacles[i];
                    if (candidate == null || candidate == ownObstacle || !candidate.IsActive)
                        continue;
                    if (candidate == ulcerObstacle && state == DLWCorrosionCutterState.Emerging)
                        continue;
                    if (candidate.ResolveCollision(ref position, CollisionHalfSize, ref velocity))
                        resolved = true;
                }
                if (!resolved)
                    break;
            }
        }

        private void UpdateVisuals(float deltaTime)
        {
            float health01 = Mathf.Clamp01(currentHealth / MaximumHealth);
            if (healthFill != null)
            {
                healthFill.rectTransform.anchorMax = new Vector2(
                    health01, 1f);
                healthFill.color = Color.Lerp(new Color(0.94f, 0.1f, 0.08f, 0.98f),
                    new Color(0.18f, 0.92f, 0.24f, 0.98f), health01);
            }
            if (healthBackground != null)
                healthBackground.gameObject.SetActive(health01 < 0.999f && health01 > 0f);
            if (body == null)
                return;
            Color baseColor = Color.white;
            if (state == DLWCorrosionCutterState.Telegraphing)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 24f);
                baseColor = Color.Lerp(new Color(1f, 0.2f, 0.25f, 1f),
                    new Color(0.38f, 0.86f, 1f, 1f), pulse);
                root.localScale = Vector3.one * Mathf.Lerp(1f, 1.09f, pulse);
            }
            else if (state == DLWCorrosionCutterState.Lunging)
                root.localScale = Vector3.one * 1.06f;
            else
                root.localScale = Vector3.MoveTowards(root.localScale, Vector3.one, deltaTime * 0.45f);
            body.color = Color.Lerp(baseColor, Color.white, damageFlash);
        }

        internal void ApplyOnlineState(Vector2 position, Vector2 serverVelocity, float angle,
            string aiState, float health, float maximumHealth, long serverRevision)
        {
            hasOnlineState = true;
            onlinePosition = position;
            onlineVelocity = serverVelocity;
            onlineAngle = angle;
            if (serverRevision != onlineRevision)
            {
                onlineRevision = serverRevision;
                onlineUpdatedAt = Time.unscaledTime;
            }
            float previous = currentHealth;
            currentHealth = Mathf.Clamp(health, 0f, MaximumHealth);
            if (previous <= 0f && currentHealth > 0f)
            {
                if (canvasGroup != null)
                    canvasGroup.alpha = 1f;
                root.localScale = Vector3.one;
                if (body != null)
                    body.color = Color.white;
                if (ownObstacle != null)
                    ownObstacle.enabled = true;
            }
            if (currentHealth < previous - 0.01f)
                damageFlash = 1f;
            if (previous > 0f && currentHealth <= 0f)
                ClearInteractionSelection();
            state = aiState switch
            {
                "telegraph" => DLWCorrosionCutterState.Telegraphing,
                "lunge" => DLWCorrosionCutterState.Lunging,
                "recover" => DLWCorrosionCutterState.Recovering,
                "destroyed" => DLWCorrosionCutterState.Destroyed,
                _ => DLWCorrosionCutterState.Hunting,
            };
            if (currentHealth <= 0f)
                state = DLWCorrosionCutterState.Destroyed;
        }

        private void SimulateOnline(float deltaTime)
        {
            if (currentHealth <= 0f || state == DLWCorrosionCutterState.Destroyed)
            {
                if (healthBackground != null)
                    healthBackground.gameObject.SetActive(false);
                SimulateDestruction(deltaTime);
                return;
            }
            float velocityResponse = DLWFishNetWastelandRuntime.HasFreshSnapshot ? 10f : 7f;
            velocity = Vector2.Lerp(velocity, onlineVelocity,
                1f - Mathf.Exp(-deltaTime * velocityResponse));
            float predictionLimit = DLWFishNetWastelandRuntime.HasFreshSnapshot ? 0.32f : 0.58f;
            float prediction = Mathf.Min(predictionLimit, Time.unscaledTime - onlineUpdatedAt);
            Vector2 presentedPosition = onlinePosition + velocity * prediction;
            float positionResponse = Vector2.SqrMagnitude(presentedPosition - root.anchoredPosition) > 500f * 500f
                ? 13f : DLWFishNetWastelandRuntime.HasFreshSnapshot ? 9f : 7f;
            root.anchoredPosition = Vector2.Lerp(root.anchoredPosition, presentedPosition,
                1f - Mathf.Exp(-deltaTime * positionResponse));
            heading = Mathf.LerpAngle(heading, onlineAngle, 1f - Mathf.Exp(-deltaTime * 7.5f));
            root.localRotation = Quaternion.Euler(0f, 0f, heading);
            root.localScale = Vector3.MoveTowards(root.localScale, Vector3.one, deltaTime * 2.8f);
            if (ownObstacle != null)
                ownObstacle.enabled = true;
            UpdateVisuals(deltaTime);
        }

        private void ClearInteractionSelection()
        {
            if (root == null)
                return;
            DLWWorldInteractionTarget interaction =
                root.GetComponentInChildren<DLWWorldInteractionTarget>(true);
            if (interaction != null)
                DLWWorldInteractionSelection.Clear(interaction);
        }

        private void ChangeState(DLWCorrosionCutterState next)
        {
            state = next;
            stateTime = 0f;
        }

        private void SimulateDestruction(float deltaTime)
        {
            state = DLWCorrosionCutterState.Destroyed;
            velocity = Vector2.MoveTowards(velocity, Vector2.zero, 380f * deltaTime);
            root.anchoredPosition += velocity * deltaTime;
            root.Rotate(0f, 0f, (slot % 2 == 0 ? 1f : -1f) * 85f * deltaTime);
            if (canvasGroup != null)
                canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 0f, deltaTime * 0.48f);
            root.localScale = Vector3.MoveTowards(root.localScale, Vector3.zero, deltaTime * 0.32f);
            if (ownObstacle != null)
                ownObstacle.enabled = false;
        }

        public bool ApplyDamage(float amount)
        {
            if (amount <= 0f || IsDestroyed)
                return false;
            currentHealth = Mathf.Max(0f, currentHealth - amount);
            damageFlash = 1f;
            if (currentHealth <= 0f)
            {
                state = DLWCorrosionCutterState.Destroyed;
                stateTime = 0f;
                ClearInteractionSelection();
                return true;
            }
            return false;
        }

        public void Repair(float amount)
        {
            if (amount <= 0f || IsDestroyed)
                return;
            currentHealth = Mathf.Min(MaximumHealth, currentHealth + amount);
        }

        private static float DirectionToAngle(Vector2 direction)
        {
            return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWPlayerCorrosionDamageRuntime : MonoBehaviour
    {
        private DLWPlayerCapsuleController controller;
        private RectTransform root;
        private Image body;
        private Image healthFill;
        private float health;
        private float maximumHealth;
        private float flash;
        private float invulnerableUntil;
        private float reviveAt;

        internal static DLWPlayerCorrosionDamageRuntime GetOrCreate(DLWPlayerCapsuleController player)
        {
            if (player == null)
                return null;
            DLWPlayerCorrosionDamageRuntime runtime = player.GetComponent<DLWPlayerCorrosionDamageRuntime>();
            if (runtime == null)
                runtime = player.gameObject.AddComponent<DLWPlayerCorrosionDamageRuntime>();
            runtime.EnsureInitialized(player);
            return runtime;
        }

        private void EnsureInitialized(DLWPlayerCapsuleController player)
        {
            if (controller != null)
                return;
            controller = player;
            root = transform as RectTransform;
            body = root != null ? root.Find("CapsuleBody")?.GetComponent<Image>() : null;
            DLWPlayerShipDefinition definition = DLWPlayerShipHangarService.ActiveShipDefinition;
            maximumHealth = definition != null ? Mathf.Max(1f, definition.MaximumHealth) : 120f;
            health = maximumHealth;
            CreateHealthBar();
        }

        private void CreateHealthBar()
        {
            if (root == null || root.Find("CorrosionHullBar") != null)
                return;
            Image background = new GameObject("CorrosionHullBar", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            background.transform.SetParent(root, false);
            background.color = new Color(0.01f, 0.025f, 0.045f, 0.9f);
            background.raycastTarget = false;
            background.rectTransform.anchorMin = background.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            background.rectTransform.pivot = new Vector2(0.5f, 1f);
            background.rectTransform.anchoredPosition = new Vector2(0f, -12f);
            background.rectTransform.sizeDelta = new Vector2(82f, 6f);
            healthFill = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image)).GetComponent<Image>();
            healthFill.transform.SetParent(background.transform, false);
            healthFill.color = new Color(0.22f, 0.9f, 1f, 0.96f);
            healthFill.raycastTarget = false;
            healthFill.rectTransform.anchorMin = Vector2.zero;
            healthFill.rectTransform.anchorMax = Vector2.one;
            healthFill.rectTransform.offsetMin = Vector2.one;
            healthFill.rectTransform.offsetMax = -Vector2.one;
        }

        internal void ApplyImpact(float damage, Vector2 impulse)
        {
            if (DLWOnlineWorldRuntime.HasFreshServerSnapshot)
                return;
            if (controller == null || controller.IsInSafeZone || Time.unscaledTime < invulnerableUntil ||
                health <= 0f)
                return;
            DLWPlayerShipHangarService.ApplyOfflineDamage(damage);
            DLWPlayerShipSlotRecord active = DLWPlayerShipHangarService.ActiveShip;
            health = active != null ? Mathf.Max(0f, active.health) :
                Mathf.Max(0f, health - Mathf.Max(0f, damage));
            flash = 1f;
            invulnerableUntil = Time.unscaledTime + 0.55f;
            controller.ApplyExternalImpulse(impulse);
            if (health <= 0f)
            {
                controller.SetMovementLocked(true);
                reviveAt = Time.unscaledTime + 4f;
            }
        }

        private void Update()
        {
            if (controller == null)
                return;
            float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (DLWOnlineWorldRuntime.HasFreshServerSnapshot)
            {
                DLWPlayerShipSlotRecord active = DLWPlayerShipHangarService.ActiveShip;
                DLWPlayerShipDefinition definition = DLWPlayerShipHangarService.ActiveShipDefinition;
                if (active != null && definition != null)
                {
                    maximumHealth = Mathf.Max(1f, definition.MaximumHealth);
                    float serverHealth = Mathf.Clamp(active.health, 0f, maximumHealth);
                    if (serverHealth < health - 0.01f)
                        flash = 1f;
                    health = serverHealth;
                }
            }
            flash = Mathf.MoveTowards(flash, 0f, deltaTime * 3.8f);
            if (body != null)
                body.color = Color.Lerp(Color.white, new Color(1f, 0.18f, 0.12f, 1f), flash);
            if (healthFill != null)
                healthFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(health / maximumHealth), 1f);
            if (health <= 0f && reviveAt > 0f && Time.unscaledTime >= reviveAt)
            {
                health = maximumHealth * 0.35f;
                reviveAt = 0f;
                invulnerableUntil = Time.unscaledTime + 2.5f;
                controller.SetMovementLocked(false);
            }
        }
    }

    internal enum DLWCorrosionNeedlerState
    {
        Emerging,
        Ranging,
        Charging,
        Recovering,
        Destroyed
    }

    [DisallowMultipleComponent]
    internal sealed class DLWCorrosionNeedlerEntity : MonoBehaviour, IDLWCombatTarget
    {
        private const string SpriteResourcePath = "DynastyLegacy/dlw_corrosion_needler_k2_v1";
        private const float Health = 72f;
        private const float PatrolSpeed = 245f;
        private const float CombatSpeed = 335f;
        private const float Acceleration = 310f;
        private const float TurnSpeed = 175f;
        private const float AggressionRadius = 2200f;
        private const float MinimumRange = 720f;
        private const float PreferredRange = 1040f;
        private const float MaximumFireRange = 1650f;
        private const float ChargeSeconds = 0.58f;
        private const float RecoverySeconds = 0.62f;
        private const float FireCooldown = 2.25f;
        private static readonly Vector2 CollisionHalfSize = new Vector2(39f, 57f);

        private int slot;
        private RectTransform root;
        private RectTransform worldRoot;
        private Image body;
        private Image healthBackground;
        private Image healthFill;
        private CanvasGroup canvasGroup;
        private DLWOrbitalObstacle ownObstacle;
        private DLWOrbitalObstacle ulcerObstacle;
        private DLWPlayerCapsuleController player;
        private readonly List<DLWOrbitalObstacle> obstacles = new List<DLWOrbitalObstacle>(32);
        private Vector2 velocity;
        private Vector2 aimDirection = Vector2.up;
        private float currentHealth = Health;
        private float heading;
        private float stateTime;
        private float fireCooldown;
        private float damageFlash;
        private float obstacleRefreshAt;
        private DLWCorrosionNeedlerState state;
        private bool hasOnlineState;
        private Vector2 onlinePosition;
        private Vector2 onlineVelocity;
        private float onlineAngle;
        private float onlineUpdatedAt;
        private long onlineRevision = -1;

        public int CombatEntityId => 91101 + slot;
        public float CurrentHealth => currentHealth;
        public float MaximumHealth => Health;
        public bool IsDestroyed => state == DLWCorrosionNeedlerState.Destroyed || currentHealth <= 0f;

        internal static DLWCorrosionNeedlerEntity Create(RectTransform parent, RectTransform spawnOrigin,
            DLWOrbitalObstacle sourceObstacle, int formationSlot)
        {
            if (parent == null)
                return null;
            Sprite sprite = global::DownloadedResources.Load<Sprite>(SpriteResourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Corrosion K-2 sprite is missing: " + SpriteResourcePath);
                return null;
            }

            RectTransform root = new GameObject("CorrosionNeedler_K2_" + (formationSlot + 1),
                typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(110f, 165f);
            root.anchoredPosition = ResolveSpawnPosition(parent, spawnOrigin);
            root.localScale = Vector3.zero;
            root.SetAsLastSibling();

            Image image = CreateImage(root, "NeedlerBody", sprite, Color.white);
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = Vector2.zero;
            image.rectTransform.offsetMax = Vector2.zero;

            Image bar = CreateImage(root, "HealthBackground", null,
                new Color(0.055f, 0.015f, 0.026f, 0.9f));
            bar.rectTransform.anchorMin = bar.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            bar.rectTransform.pivot = new Vector2(0.5f, 1f);
            bar.rectTransform.anchoredPosition = new Vector2(0f, -13f);
            bar.rectTransform.sizeDelta = new Vector2(106f, 7f);
            Image fill = CreateImage(bar.rectTransform, "HealthFill", null,
                new Color(0.76f, 0.19f, 0.96f, 0.96f));
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = Vector2.one;
            fill.rectTransform.offsetMax = -Vector2.one;

            DLWOrbitalObstacle collision = root.gameObject.AddComponent<DLWOrbitalObstacle>();
            collision.Configure(Vector2.zero, CollisionHalfSize);
            DLWCorrosionNeedlerEntity entity = root.gameObject.AddComponent<DLWCorrosionNeedlerEntity>();
            entity.slot = formationSlot;
            entity.root = root;
            entity.worldRoot = parent;
            entity.body = image;
            entity.healthBackground = bar;
            entity.healthFill = fill;
            entity.canvasGroup = root.GetComponent<CanvasGroup>();
            entity.ownObstacle = collision;
            entity.ulcerObstacle = sourceObstacle;
            entity.heading = formationSlot == 0 ? -72f : 72f;
            entity.state = DLWCorrosionNeedlerState.Emerging;
            root.localRotation = Quaternion.Euler(0f, 0f, entity.heading);
            DLWWorldInteractionTarget.Attach(root, DLWInteractionTargetKind.Npc,
                "corrosion-needler-k2-" + formationSlot,
                "ПОРОЖДЕНИЕ КОРРОЗИИ · К-2 «ИГЛОВИК»",
                "ДАЛЬНОБОЙНАЯ БОЕВАЯ ФОРМА · 72 HP", new Vector2(214f, 252f));
            DLWCorrosionOnlineRegistry.Register(entity, parent);
            DLWCombatTargetRegistry.Register(entity);
            return entity;
        }

        private static Vector2 ResolveSpawnPosition(RectTransform parent, RectTransform spawnOrigin)
        {
            if (spawnOrigin == null)
                return Vector2.zero;
            Vector3 world = spawnOrigin.TransformPoint(Vector3.zero);
            Vector3 local = parent.InverseTransformPoint(world);
            return new Vector2(local.x, local.y);
        }

        private static Image CreateImage(RectTransform parent, string objectName, Sprite sprite, Color color)
        {
            Image image = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = sprite;
            image.preserveAspect = sprite != null;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private void Update()
        {
            if (root == null)
                return;
            float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (deltaTime <= 0f)
                return;
            stateTime += deltaTime;
            fireCooldown = Mathf.Max(0f, fireCooldown - deltaTime);
            damageFlash = Mathf.MoveTowards(damageFlash, 0f, deltaTime * 3.4f);
            if (hasOnlineState && Time.unscaledTime - onlineUpdatedAt <= 3.5f)
            {
                SimulateOnline(deltaTime);
                return;
            }
            if (IsDestroyed)
            {
                SimulateDestruction(deltaTime);
                return;
            }
            ResolvePlayer();
            RefreshObstacles();
            if (state == DLWCorrosionNeedlerState.Emerging)
                SimulateEmergence(deltaTime);
            else if (state == DLWCorrosionNeedlerState.Charging)
                SimulateCharge(deltaTime);
            else if (state == DLWCorrosionNeedlerState.Recovering)
                SimulateRecovery(deltaTime);
            else
                SimulateRanging(deltaTime);
            UpdateVisuals(deltaTime);
        }

        private void ResolvePlayer()
        {
            if (player == null)
                player = FindAnyObjectByType<DLWPlayerCapsuleController>();
        }

        private void RefreshObstacles()
        {
            if (worldRoot == null || Time.unscaledTime < obstacleRefreshAt)
                return;
            obstacleRefreshAt = Time.unscaledTime + 1.15f;
            obstacles.Clear();
            obstacles.AddRange(worldRoot.GetComponentsInChildren<DLWOrbitalObstacle>(true));
        }

        private void SimulateEmergence(float deltaTime)
        {
            float progress = Mathf.Clamp01(stateTime / 1.28f);
            root.localScale = Vector3.one * Mathf.SmoothStep(0.08f, 1f, progress);
            Vector2 direction = Quaternion.Euler(0f, 0f, slot == 0 ? -72f : 72f) * Vector2.up;
            velocity = Vector2.MoveTowards(velocity, direction * 350f, 470f * deltaTime);
            MoveAndTurn(deltaTime, false);
            if (progress >= 1f)
                ChangeState(DLWCorrosionNeedlerState.Ranging);
        }

        private void SimulateRanging(float deltaTime)
        {
            RectTransform playerRoot = player != null ? player.transform as RectTransform : null;
            bool hasTarget = playerRoot != null && !player.IsInSafeZone;
            Vector2 targetPosition = hasTarget ? playerRoot.anchoredPosition : Vector2.zero;
            Vector2 toTarget = targetPosition - root.anchoredPosition;
            float distance = hasTarget ? toTarget.magnitude : float.MaxValue;
            Vector2 desiredVelocity;
            if (hasTarget && distance <= AggressionRadius)
            {
                aimDirection = distance > 0.01f ? toTarget / distance : Vector2.up;
                Vector2 tangent = new Vector2(-aimDirection.y, aimDirection.x) * (slot == 0 ? 1f : -1f);
                if (distance < MinimumRange)
                    desiredVelocity = -aimDirection * CombatSpeed + tangent * 105f;
                else if (distance > PreferredRange + 170f)
                    desiredVelocity = aimDirection * CombatSpeed + tangent * 82f;
                else
                    desiredVelocity = tangent * 215f + aimDirection * ((distance - PreferredRange) * 0.42f);

                float aimError = Mathf.Abs(Mathf.DeltaAngle(heading, DirectionToAngle(aimDirection)));
                if (fireCooldown <= 0f && distance >= MinimumRange * 0.82f &&
                    distance <= MaximumFireRange && aimError <= 9f)
                {
                    velocity = Vector2.MoveTowards(velocity, Vector2.zero, 180f * deltaTime);
                    ChangeState(DLWCorrosionNeedlerState.Charging);
                    return;
                }
            }
            else
            {
                double clock = DLWImperialWorldClock.UtcNowSeconds;
                float angle = (float)(clock * 5.6d + 205d + slot * 180d) * Mathf.Deg2Rad;
                Vector2 destination = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * (1250f + slot * 170f);
                Vector2 delta = destination - root.anchoredPosition;
                desiredVelocity = delta.sqrMagnitude > 16f ? delta.normalized * PatrolSpeed : Vector2.zero;
                aimDirection = desiredVelocity.sqrMagnitude > 4f ? desiredVelocity.normalized : Vector2.up;
            }
            desiredVelocity += CalculateAvoidance(desiredVelocity) * 610f;
            velocity = Vector2.MoveTowards(velocity, Vector2.ClampMagnitude(desiredVelocity, CombatSpeed),
                Acceleration * deltaTime);
            MoveAndTurn(deltaTime, true);
        }

        private void SimulateCharge(float deltaTime)
        {
            RectTransform playerRoot = player != null ? player.transform as RectTransform : null;
            if (playerRoot == null || player.IsInSafeZone)
            {
                fireCooldown = FireCooldown;
                ChangeState(DLWCorrosionNeedlerState.Ranging);
                return;
            }
            Vector2 toTarget = playerRoot.anchoredPosition - root.anchoredPosition;
            if (toTarget.sqrMagnitude > 0.01f)
                aimDirection = toTarget.normalized;
            velocity = Vector2.MoveTowards(velocity, Vector2.zero, 520f * deltaTime);
            heading = Mathf.MoveTowardsAngle(heading, DirectionToAngle(aimDirection), TurnSpeed * 1.8f * deltaTime);
            root.localRotation = Quaternion.Euler(0f, 0f, heading);
            if (stateTime < ChargeSeconds)
                return;
            DLWCorrosionNeedleProjectile.Create(worldRoot, root.anchoredPosition + aimDirection * 98f,
                aimDirection, ownObstacle, player);
            fireCooldown = FireCooldown + slot * 0.28f;
            ChangeState(DLWCorrosionNeedlerState.Recovering);
        }

        private void SimulateRecovery(float deltaTime)
        {
            velocity = Vector2.MoveTowards(velocity, -aimDirection * 95f, 260f * deltaTime);
            MoveAndTurn(deltaTime, true);
            if (stateTime >= RecoverySeconds)
                ChangeState(DLWCorrosionNeedlerState.Ranging);
        }

        private void MoveAndTurn(float deltaTime, bool avoid)
        {
            if (avoid)
                velocity += CalculateAvoidance(velocity) * 460f * deltaTime;
            Vector2 position = root.anchoredPosition + velocity * deltaTime;
            ResolveCollisions(ref position);
            Vector2 half = DLWOrbitalSceneLayout.WorldHalfSize - new Vector2(105f, 125f);
            position.x = Mathf.Clamp(position.x, -half.x, half.x);
            position.y = Mathf.Clamp(position.y, -half.y, half.y);
            root.anchoredPosition = position;
            Vector2 facing = state == DLWCorrosionNeedlerState.Charging ? aimDirection :
                velocity.sqrMagnitude > 36f ? velocity.normalized : aimDirection;
            if (facing.sqrMagnitude > 0.01f)
            {
                heading = Mathf.MoveTowardsAngle(heading, DirectionToAngle(facing), TurnSpeed * deltaTime);
                root.localRotation = Quaternion.Euler(0f, 0f, heading);
            }
        }

        private Vector2 CalculateAvoidance(Vector2 intendedVelocity)
        {
            if (intendedVelocity.sqrMagnitude < 16f)
                return Vector2.zero;
            Vector2 result = Vector2.zero;
            for (int i = 0; i < obstacles.Count; i++)
            {
                DLWOrbitalObstacle candidate = obstacles[i];
                if (candidate == null || candidate == ownObstacle || !candidate.IsActive)
                    continue;
                if (candidate == ulcerObstacle && state == DLWCorrosionNeedlerState.Emerging)
                    continue;
                if (candidate.TryGetAvoidance(root.anchoredPosition, intendedVelocity, CollisionHalfSize,
                    285f, CombatEntityId, out Vector2 steering))
                    result += steering;
            }
            return Vector2.ClampMagnitude(result, 1f);
        }

        private void ResolveCollisions(ref Vector2 position)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                bool resolved = false;
                for (int i = 0; i < obstacles.Count; i++)
                {
                    DLWOrbitalObstacle candidate = obstacles[i];
                    if (candidate == null || candidate == ownObstacle || !candidate.IsActive)
                        continue;
                    if (candidate == ulcerObstacle && state == DLWCorrosionNeedlerState.Emerging)
                        continue;
                    if (candidate.ResolveCollision(ref position, CollisionHalfSize, ref velocity))
                        resolved = true;
                }
                if (!resolved)
                    break;
            }
        }

        private void UpdateVisuals(float deltaTime)
        {
            float health01 = Mathf.Clamp01(currentHealth / Health);
            if (healthFill != null)
            {
                healthFill.rectTransform.anchorMax = new Vector2(health01, 1f);
                healthFill.color = Color.Lerp(new Color(0.94f, 0.1f, 0.08f, 0.98f),
                    new Color(0.18f, 0.92f, 0.24f, 0.98f), health01);
            }
            if (healthBackground != null)
                healthBackground.gameObject.SetActive(health01 < 0.999f && health01 > 0f);
            if (body == null)
                return;
            Color baseColor = Color.white;
            if (state == DLWCorrosionNeedlerState.Charging)
            {
                float charge = Mathf.Clamp01(stateTime / ChargeSeconds);
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 28f);
                baseColor = Color.Lerp(Color.white, new Color(0.82f, 0.23f, 1f, 1f),
                    charge * Mathf.Lerp(0.55f, 1f, pulse));
                root.localScale = Vector3.one * Mathf.Lerp(1f, 1.1f, charge);
            }
            else
                root.localScale = Vector3.MoveTowards(root.localScale, Vector3.one, deltaTime * 0.5f);
            body.color = Color.Lerp(baseColor, Color.white, damageFlash);
        }

        internal void ApplyOnlineState(Vector2 position, Vector2 serverVelocity, float angle,
            string aiState, float health, float maximumHealth, long serverRevision)
        {
            hasOnlineState = true;
            onlinePosition = position;
            onlineVelocity = serverVelocity;
            onlineAngle = angle;
            if (serverRevision != onlineRevision)
            {
                onlineRevision = serverRevision;
                onlineUpdatedAt = Time.unscaledTime;
            }
            float previous = currentHealth;
            currentHealth = Mathf.Clamp(health, 0f, MaximumHealth);
            if (previous <= 0f && currentHealth > 0f)
            {
                if (canvasGroup != null)
                    canvasGroup.alpha = 1f;
                root.localScale = Vector3.one;
                if (body != null)
                    body.color = Color.white;
                if (ownObstacle != null)
                    ownObstacle.enabled = true;
            }
            if (currentHealth < previous - 0.01f)
                damageFlash = 1f;
            if (previous > 0f && currentHealth <= 0f)
                ClearInteractionSelection();
            state = aiState switch
            {
                "charging" => DLWCorrosionNeedlerState.Charging,
                "recover" => DLWCorrosionNeedlerState.Recovering,
                "destroyed" => DLWCorrosionNeedlerState.Destroyed,
                _ => DLWCorrosionNeedlerState.Ranging,
            };
            if (currentHealth <= 0f)
                state = DLWCorrosionNeedlerState.Destroyed;
        }

        private void SimulateOnline(float deltaTime)
        {
            if (currentHealth <= 0f || state == DLWCorrosionNeedlerState.Destroyed)
            {
                if (healthBackground != null)
                    healthBackground.gameObject.SetActive(false);
                SimulateDestruction(deltaTime);
                return;
            }
            float velocityResponse = DLWFishNetWastelandRuntime.HasFreshSnapshot ? 10f : 7f;
            velocity = Vector2.Lerp(velocity, onlineVelocity,
                1f - Mathf.Exp(-deltaTime * velocityResponse));
            float predictionLimit = DLWFishNetWastelandRuntime.HasFreshSnapshot ? 0.32f : 0.58f;
            float prediction = Mathf.Min(predictionLimit, Time.unscaledTime - onlineUpdatedAt);
            Vector2 presentedPosition = onlinePosition + velocity * prediction;
            float positionResponse = Vector2.SqrMagnitude(presentedPosition - root.anchoredPosition) > 500f * 500f
                ? 13f : DLWFishNetWastelandRuntime.HasFreshSnapshot ? 9f : 7f;
            root.anchoredPosition = Vector2.Lerp(root.anchoredPosition, presentedPosition,
                1f - Mathf.Exp(-deltaTime * positionResponse));
            heading = Mathf.LerpAngle(heading, onlineAngle, 1f - Mathf.Exp(-deltaTime * 7.5f));
            root.localRotation = Quaternion.Euler(0f, 0f, heading);
            root.localScale = Vector3.MoveTowards(root.localScale, Vector3.one, deltaTime * 2.8f);
            if (ownObstacle != null)
                ownObstacle.enabled = true;
            UpdateVisuals(deltaTime);
        }

        private void ClearInteractionSelection()
        {
            if (root == null)
                return;
            DLWWorldInteractionTarget interaction =
                root.GetComponentInChildren<DLWWorldInteractionTarget>(true);
            if (interaction != null)
                DLWWorldInteractionSelection.Clear(interaction);
        }

        private void SimulateDestruction(float deltaTime)
        {
            state = DLWCorrosionNeedlerState.Destroyed;
            velocity = Vector2.MoveTowards(velocity, Vector2.zero, 340f * deltaTime);
            root.anchoredPosition += velocity * deltaTime;
            root.Rotate(0f, 0f, (slot == 0 ? -1f : 1f) * 72f * deltaTime);
            if (canvasGroup != null)
                canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 0f, deltaTime * 0.5f);
            root.localScale = Vector3.MoveTowards(root.localScale, Vector3.zero, deltaTime * 0.3f);
            if (ownObstacle != null)
                ownObstacle.enabled = false;
        }

        private void ChangeState(DLWCorrosionNeedlerState next)
        {
            state = next;
            stateTime = 0f;
        }

        public bool ApplyDamage(float amount)
        {
            if (amount <= 0f || IsDestroyed)
                return false;
            currentHealth = Mathf.Max(0f, currentHealth - amount);
            damageFlash = 1f;
            if (currentHealth <= 0f)
            {
                state = DLWCorrosionNeedlerState.Destroyed;
                stateTime = 0f;
                ClearInteractionSelection();
                return true;
            }
            return false;
        }

        public void Repair(float amount)
        {
            if (amount > 0f && !IsDestroyed)
                currentHealth = Mathf.Min(Health, currentHealth + amount);
        }

        private static float DirectionToAngle(Vector2 direction)
        {
            return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWCorrosionNeedleProjectile : MonoBehaviour
    {
        private const string SpriteResourcePath = "DynastyLegacy/dlw_corrosion_needle_projectile_v1";
        private const float Speed = 880f;
        private const float Lifetime = 3.4f;
        private const float Damage = 9f;
        private const float HitRadius = 54f;
        private static readonly Vector2 CollisionHalfSize = new Vector2(10f, 25f);
        private RectTransform root;
        private RectTransform worldRoot;
        private Image body;
        private DLWOrbitalObstacle shooterObstacle;
        private DLWPlayerCapsuleController player;
        private DLWPlayerCorrosionDamageRuntime playerDamage;
        private DLWOrbitalObstacle[] obstacles;
        private Vector2 direction;
        private float age;
        private bool finished;
        private bool onlineAuthoritative;
        private Vector2 onlinePosition;
        private Vector2 onlineVelocity;
        private float onlineAngle;
        private float lastOnlineUpdate;
        private long onlineRevision = -1;

        internal static DLWCorrosionNeedleProjectile Create(RectTransform parent, Vector2 position,
            Vector2 shotDirection, DLWOrbitalObstacle sourceObstacle, DLWPlayerCapsuleController target)
        {
            if (parent == null)
                return null;
            Sprite sprite = global::DownloadedResources.Load<Sprite>(SpriteResourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Corrosion needle projectile sprite is missing: " +
                    SpriteResourcePath);
                return null;
            }
            RectTransform root = new GameObject("CorrosionNeedleProjectile", typeof(RectTransform),
                typeof(CanvasGroup)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(28f, 72f);
            root.anchoredPosition = position;
            root.SetAsLastSibling();
            Image image = new GameObject("NeedleBody", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(root, false);
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = Vector2.zero;
            image.rectTransform.offsetMax = Vector2.zero;

            DLWCorrosionNeedleProjectile projectile = root.gameObject.AddComponent<DLWCorrosionNeedleProjectile>();
            projectile.root = root;
            projectile.worldRoot = parent;
            projectile.body = image;
            projectile.shooterObstacle = sourceObstacle;
            projectile.player = target;
            projectile.playerDamage = DLWPlayerCorrosionDamageRuntime.GetOrCreate(target);
            projectile.obstacles = parent.GetComponentsInChildren<DLWOrbitalObstacle>(true);
            projectile.direction = shotDirection.sqrMagnitude > 0.001f ? shotDirection.normalized : Vector2.up;
            root.localRotation = Quaternion.Euler(0f, 0f, DirectionToAngle(projectile.direction));
            return projectile;
        }

        internal static DLWCorrosionNeedleProjectile CreateOnline(RectTransform parent,
            string entityId, Vector2 position, Vector2 velocity, float angle, long revision)
        {
            DLWCorrosionNeedleProjectile projectile = Create(parent, position,
                velocity.sqrMagnitude > 0.001f ? velocity.normalized : Vector2.up, null, null);
            if (projectile == null)
                return null;
            projectile.gameObject.name = "OnlineCorrosionNeedle_" + entityId;
            projectile.onlineAuthoritative = true;
            projectile.ApplyOnlineState(position, velocity, angle, revision);
            return projectile;
        }

        internal void ApplyOnlineState(Vector2 position, Vector2 velocity, float angle, long revision)
        {
            onlineAuthoritative = true;
            onlinePosition = position;
            onlineVelocity = velocity;
            onlineAngle = angle;
            if (revision != onlineRevision)
            {
                onlineRevision = revision;
                lastOnlineUpdate = Time.unscaledTime;
            }
        }

        private void Update()
        {
            if (finished || root == null)
                return;
            float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (onlineAuthoritative)
            {
                SimulateOnline(deltaTime);
                return;
            }
            age += deltaTime;
            Vector2 previous = root.anchoredPosition;
            Vector2 next = previous + direction * Speed * deltaTime;
            Vector2 collisionVelocity = direction * Speed;
            if (obstacles != null)
            {
                for (int i = 0; i < obstacles.Length; i++)
                {
                    DLWOrbitalObstacle obstacle = obstacles[i];
                    if (obstacle == null || obstacle == shooterObstacle || !obstacle.IsActive)
                        continue;
                    Vector2 resolved = next;
                    if (obstacle.ResolveCollision(ref resolved, CollisionHalfSize, ref collisionVelocity))
                    {
                        Finish();
                        return;
                    }
                }
            }
            root.anchoredPosition = next;
            RectTransform playerRoot = player != null ? player.transform as RectTransform : null;
            if (playerRoot != null && !player.IsInSafeZone &&
                SegmentDistance(previous, next, playerRoot.anchoredPosition) <= HitRadius)
            {
                playerDamage?.ApplyImpact(Damage, direction * 185f);
                Finish();
                return;
            }
            Vector2 half = DLWOrbitalSceneLayout.WorldHalfSize + new Vector2(180f, 180f);
            if (age >= Lifetime || Mathf.Abs(next.x) > half.x || Mathf.Abs(next.y) > half.y)
                Finish();
            else if (body != null)
            {
                float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 30f);
                body.color = new Color(1f, pulse, 1f, 1f);
            }
        }

        private void SimulateOnline(float deltaTime)
        {
            if (Time.unscaledTime - lastOnlineUpdate > 2.6f)
            {
                Finish();
                return;
            }
            float prediction = Mathf.Min(1.15f, Time.unscaledTime - lastOnlineUpdate);
            Vector2 predicted = onlinePosition + onlineVelocity * prediction;
            root.anchoredPosition = Vector2.Lerp(root.anchoredPosition, predicted,
                1f - Mathf.Exp(-deltaTime * 12f));
            root.localRotation = Quaternion.Euler(0f, 0f, onlineAngle);
            if (body != null)
            {
                float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 30f);
                body.color = new Color(1f, pulse, 1f, 1f);
            }
        }

        private void Finish()
        {
            if (finished)
                return;
            finished = true;
            Destroy(gameObject);
        }

        private static float SegmentDistance(Vector2 start, Vector2 end, Vector2 point)
        {
            Vector2 segment = end - start;
            float lengthSquared = segment.sqrMagnitude;
            if (lengthSquared <= 0.001f)
                return Vector2.Distance(start, point);
            float t = Mathf.Clamp01(Vector2.Dot(point - start, segment) / lengthSquared);
            return Vector2.Distance(start + segment * t, point);
        }

        private static float DirectionToAngle(Vector2 direction)
        {
            return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        }
    }

    internal static class DLWCorrosionOnlineRegistry
    {
        private readonly struct UnitSnapshot
        {
            internal readonly Vector2 Position;
            internal readonly Vector2 Velocity;
            internal readonly float Angle;
            internal readonly string AiState;
            internal readonly float Health;
            internal readonly float MaximumHealth;
            internal readonly long Revision;

            internal UnitSnapshot(Vector2 position, Vector2 velocity, float angle,
                string aiState, float health, float maximumHealth, long revision)
            {
                Position = position;
                Velocity = velocity;
                Angle = angle;
                AiState = aiState;
                Health = health;
                MaximumHealth = maximumHealth;
                Revision = revision;
            }
        }

        private sealed class ProjectileSnapshot
        {
            internal Vector2 Position;
            internal Vector2 Velocity;
            internal float Angle;
            internal float SeenAt;
            internal long Revision;
        }

        private static readonly Dictionary<int, UnitSnapshot> UnitStates =
            new Dictionary<int, UnitSnapshot>();
        private static readonly Dictionary<int, DLWCorrosionCutterEntity> Cutters =
            new Dictionary<int, DLWCorrosionCutterEntity>();
        private static readonly Dictionary<int, DLWCorrosionNeedlerEntity> Needlers =
            new Dictionary<int, DLWCorrosionNeedlerEntity>();
        private static readonly Dictionary<string, ProjectileSnapshot> ProjectileStates =
            new Dictionary<string, ProjectileSnapshot>(StringComparer.Ordinal);
        private static readonly Dictionary<string, DLWCorrosionNeedleProjectile> Projectiles =
            new Dictionary<string, DLWCorrosionNeedleProjectile>(StringComparer.Ordinal);
        private static RectTransform worldRoot;

        internal static void Register(DLWCorrosionCutterEntity entity, RectTransform root)
        {
            if (entity == null)
                return;
            worldRoot = root != null ? root : worldRoot;
            Cutters[entity.CombatEntityId] = entity;
            if (UnitStates.TryGetValue(entity.CombatEntityId, out UnitSnapshot snapshot))
                entity.ApplyOnlineState(snapshot.Position, snapshot.Velocity, snapshot.Angle,
                    snapshot.AiState, snapshot.Health, snapshot.MaximumHealth, snapshot.Revision);
            MaterializePendingProjectiles();
        }

        internal static void Register(DLWCorrosionNeedlerEntity entity, RectTransform root)
        {
            if (entity == null)
                return;
            worldRoot = root != null ? root : worldRoot;
            Needlers[entity.CombatEntityId] = entity;
            if (UnitStates.TryGetValue(entity.CombatEntityId, out UnitSnapshot snapshot))
                entity.ApplyOnlineState(snapshot.Position, snapshot.Velocity, snapshot.Angle,
                    snapshot.AiState, snapshot.Health, snapshot.MaximumHealth, snapshot.Revision);
            MaterializePendingProjectiles();
        }

        internal static void ApplyUnit(int combatEntityId, string archetype, float x, float y,
            float velocityX, float velocityY, float angle, string aiState,
            float health, float maximumHealth, long revision)
        {
            UnitSnapshot snapshot = new UnitSnapshot(new Vector2(x, y),
                new Vector2(velocityX, velocityY), angle, aiState ?? string.Empty,
                health, maximumHealth, revision);
            UnitStates[combatEntityId] = snapshot;
            if (Cutters.TryGetValue(combatEntityId, out DLWCorrosionCutterEntity cutter) && cutter != null)
                cutter.ApplyOnlineState(snapshot.Position, snapshot.Velocity, snapshot.Angle,
                    snapshot.AiState, snapshot.Health, snapshot.MaximumHealth, snapshot.Revision);
            if (Needlers.TryGetValue(combatEntityId, out DLWCorrosionNeedlerEntity needler) && needler != null)
                needler.ApplyOnlineState(snapshot.Position, snapshot.Velocity, snapshot.Angle,
                    snapshot.AiState, snapshot.Health, snapshot.MaximumHealth, snapshot.Revision);
        }

        internal static void ApplyProjectile(string entityId, float x, float y,
            float velocityX, float velocityY, float angle, long revision)
        {
            if (string.IsNullOrWhiteSpace(entityId))
                return;
            ProjectileSnapshot snapshot = new ProjectileSnapshot
            {
                Position = new Vector2(x, y),
                Velocity = new Vector2(velocityX, velocityY),
                Angle = angle,
                SeenAt = Time.unscaledTime,
                Revision = revision,
            };
            ProjectileStates[entityId] = snapshot;
            if (!Projectiles.TryGetValue(entityId, out DLWCorrosionNeedleProjectile projectile) ||
                projectile == null)
            {
                if (worldRoot == null)
                    return;
                projectile = DLWCorrosionNeedleProjectile.CreateOnline(worldRoot, entityId,
                    snapshot.Position, snapshot.Velocity, snapshot.Angle, snapshot.Revision);
                Projectiles[entityId] = projectile;
            }
            else
            {
                projectile.ApplyOnlineState(snapshot.Position, snapshot.Velocity, snapshot.Angle,
                    snapshot.Revision);
            }
            PruneProjectileCache();
        }

        private static void MaterializePendingProjectiles()
        {
            if (worldRoot == null)
                return;
            foreach (KeyValuePair<string, ProjectileSnapshot> pair in ProjectileStates)
            {
                if (Time.unscaledTime - pair.Value.SeenAt > 2.6f ||
                    (Projectiles.TryGetValue(pair.Key, out DLWCorrosionNeedleProjectile existing) &&
                     existing != null))
                    continue;
                Projectiles[pair.Key] = DLWCorrosionNeedleProjectile.CreateOnline(worldRoot, pair.Key,
                    pair.Value.Position, pair.Value.Velocity, pair.Value.Angle, pair.Value.Revision);
            }
        }

        private static void PruneProjectileCache()
        {
            List<string> stale = null;
            foreach (KeyValuePair<string, ProjectileSnapshot> pair in ProjectileStates)
            {
                if (Time.unscaledTime - pair.Value.SeenAt <= 6f)
                    continue;
                stale ??= new List<string>();
                stale.Add(pair.Key);
            }
            if (stale == null)
                return;
            for (int i = 0; i < stale.Count; i++)
            {
                ProjectileStates.Remove(stale[i]);
                Projectiles.Remove(stale[i]);
            }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWKnowledgeArchiveRuntime : MonoBehaviour
    {
        private const float InteractionDistance = 1460f;
        private static readonly Color Gold = new Color(0.95f, 0.73f, 0.3f, 1f);
        private static readonly Color Violet = new Color(0.66f, 0.36f, 1f, 1f);
        private static readonly Color Cyan = new Color(0.26f, 0.82f, 1f, 1f);
        private static readonly Color Pale = new Color(0.89f, 0.93f, 0.97f, 1f);
        private static readonly Color Dark = new Color(0.006f, 0.014f, 0.028f, 0.997f);

        private RectTransform archive;
        private RectTransform worldRoot;
        private RectTransform safeArea;
        private DLWPlayerCapsuleController capsule;
        private RectTransform capsuleRect;
        private RectTransform capsuleTrailRect;
        private DLWOrbitalZoomController zoom;
        private DLWOrbitalTransitSystem transit;
        private GameObject prompt;
        private GameObject archiveWindow;
        private Vector2 approachPosition;
        private bool entering;
        private bool visiting;
        private bool leaving;
        private bool controlsCaptured;
        private bool previousZoomEnabled;
        private bool previousTransitEnabled;

        internal static void Create(RectTransform archiveRoot, RectTransform orbitalWorld, RectTransform uiRoot)
        {
            if (archiveRoot == null || orbitalWorld == null || uiRoot == null ||
                archiveRoot.GetComponent<DLWKnowledgeArchiveRuntime>() != null)
                return;

            DLWKnowledgeArchiveRuntime runtime =
                archiveRoot.gameObject.AddComponent<DLWKnowledgeArchiveRuntime>();
            runtime.archive = archiveRoot;
            runtime.worldRoot = orbitalWorld;
            runtime.safeArea = uiRoot;
            runtime.StartCoroutine(runtime.InitializeWhenReady());
        }

        private IEnumerator InitializeWhenReady()
        {
            for (int attempt = 0; attempt < 240; attempt++)
            {
                capsule = worldRoot != null
                    ? worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true)
                    : null;
                capsuleRect = capsule != null ? capsule.transform as RectTransform : null;
                if (capsuleRect != null && safeArea != null)
                    break;
                yield return null;
            }

            if (capsuleRect == null || safeArea == null)
            {
                Debug.LogWarning("[DynastyLegacy] Knowledge archive could not find the player capsule or SafeArea.");
                yield break;
            }

            zoom = worldRoot.GetComponent<DLWOrbitalZoomController>();
            transit = worldRoot.GetComponent<DLWOrbitalTransitSystem>();
            DLWCapsuleLightTrail trail = worldRoot.GetComponentInChildren<DLWCapsuleLightTrail>(true);
            capsuleTrailRect = trail != null ? trail.transform as RectTransform : null;
            BuildInterface();
        }

        private void Update()
        {
            if (prompt == null || capsuleRect == null || archive == null)
                return;
            bool nearby = Vector2.Distance(capsuleRect.anchoredPosition, archive.anchoredPosition) <=
                InteractionDistance;
            prompt.SetActive(nearby && !entering && !visiting && !leaving);
        }

        private void BuildInterface()
        {
            RectTransform layer = new GameObject("KnowledgeArchiveInterface", typeof(RectTransform))
                .GetComponent<RectTransform>();
            layer.SetParent(safeArea, false);
            DLWMarketUi.Stretch(layer, Vector2.zero, Vector2.zero);
            Canvas canvas = layer.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 1250;
            layer.gameObject.AddComponent<GraphicRaycaster>();

            Image approach = DLWMarketUi.CreatePanel(layer, "ArchiveApproachPrompt",
                new Color(0.015f, 0.025f, 0.06f, 0.98f), Violet);
            prompt = approach.gameObject;
            approach.raycastTarget = true;
            DLWMarketUi.SetAnchors(approach.rectTransform, new Vector2(0.36f, 0.14f), new Vector2(0.64f, 0.265f));
            TMP_Text promptTitle = DLWMarketUi.CreateText(approach.rectTransform, "Title",
                "ИМПЕРСКИЙ АРХИВ «КОРНИ ПАМЯТИ»", 16f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(promptTitle.rectTransform, new Vector2(0.04f, 0.59f), new Vector2(0.96f, 0.9f));
            promptTitle.color = Gold;
            Button visit = DLWMarketUi.CreateButton(approach.rectTransform, "VisitArchive", "ПОСЕТИТЬ",
                new Color(0.19f, 0.08f, 0.31f, 1f), Pale, BeginVisit, 18f);
            DLWMarketUi.SetAnchors(visit.image.rectTransform, new Vector2(0.16f, 0.1f), new Vector2(0.84f, 0.52f));
            DLWObjectActionRuntime.Bind(prompt, visit, layer, archive, "АРХИВ «КОРНИ ПАМЯТИ»");
            prompt.SetActive(false);

            BuildArchiveWindow(layer);
        }

        private void BuildArchiveWindow(RectTransform layer)
        {
            Image overlay = DLWMarketUi.CreatePanel(layer, "KnowledgeArchiveFullscreen", Dark, Gold);
            archiveWindow = overlay.gameObject;
            DLWGameplayModalGuard.Attach(archiveWindow);
            overlay.raycastTarget = true;
            DLWMarketUi.SetAnchors(overlay.rectTransform, new Vector2(0.012f, 0.018f), new Vector2(0.988f, 0.982f));
            overlay.gameObject.AddComponent<RectMask2D>();

            TMP_Text eyebrow = DLWMarketUi.CreateText(overlay.rectTransform, "Eyebrow",
                "ИМПЕРСКИЙ АРХИВ · СЕКТОР 2 · ОТКРЫТЫЙ ЧИТАЛЬНЫЙ ЗАЛ", 14f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(eyebrow.rectTransform, new Vector2(0.035f, 0.925f), new Vector2(0.72f, 0.97f));
            eyebrow.color = Gold;
            TMP_Text title = DLWMarketUi.CreateText(overlay.rectTransform, "Title", "КОРНИ ПАМЯТИ",
                30f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.035f, 0.845f), new Vector2(0.66f, 0.925f));
            title.color = Pale;
            TMP_Text subtitle = DLWMarketUi.CreateText(overlay.rectTransform, "Subtitle",
                "ХРАНИЛИЩЕ ЛЕТОПИСЕЙ, СВИДЕТЕЛЬСТВ И ЗАПРЕТНЫХ ЗНАНИЙ ИМПЕРИИ",
                14f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(subtitle.rectTransform, new Vector2(0.035f, 0.8f), new Vector2(0.7f, 0.845f));
            subtitle.color = Cyan;
            Button leave = DLWMarketUi.CreateButton(overlay.rectTransform, "LeaveArchive", "ПОКИНУТЬ АРХИВ  ×",
                new Color(0.2f, 0.055f, 0.07f, 1f), Pale, BeginLeave, 17f);
            DLWMarketUi.SetAnchors(leave.image.rectTransform, new Vector2(0.79f, 0.855f), new Vector2(0.965f, 0.975f));

            Image navigation = DLWMarketUi.CreatePanel(overlay.rectTransform, "ArchiveSections",
                new Color(0.012f, 0.027f, 0.052f, 1f), new Color(Violet.r, Violet.g, Violet.b, 0.72f));
            DLWMarketUi.SetAnchors(navigation.rectTransform, new Vector2(0.035f, 0.075f), new Vector2(0.225f, 0.77f));
            TMP_Text navigationTitle = DLWMarketUi.CreateText(navigation.rectTransform, "NavigationTitle",
                "КАТАЛОГ", 17f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(navigationTitle.rectTransform, new Vector2(0.08f, 0.88f), new Vector2(0.92f, 0.96f));
            navigationTitle.color = Gold;
            string[] names =
            {
                "ИМПЕРИЯ СОЛАРИС",
                "СОЮЗ ВЕЧНЫХ ТЕНЕЙ",
                "КОРРОЗИЯ",
                "ЧЁРНАЯ ОРБИТА",
                "СОЛНЕЧНЫЙ ВЕКТОР"
            };
            string[] crests = { "imperial", "shadows", "corrosion", "black_orbit", "solar_vector" };
            Color[] accents =
            {
                Gold,
                Violet,
                new Color(0.76f, 0.86f, 0.22f, 1f),
                new Color(0.95f, 0.22f, 0.19f, 1f),
                new Color(1f, 0.68f, 0.18f, 1f)
            };
            string[] articles =
            {
                "<b>ГОСУДАРСТВО И НАСЛЕДИЕ</b>\nИмперия Соларис объединяет центральные миры, орбитальные сектора и родовые династии под властью престола. Её жители — соларианцы; краткое название государства — Соларис. Её порядок опирается на гражданство, законы, государственные учреждения и память поколений.\n\n" +
                "<b>ОПОРА ИМПЕРИИ</b>\nПески Времени, техномагические знания и производственные цепи поддерживают жизнь Империи. Канцелярия ведёт регистрацию, гарнизоны защищают маршруты, хранилища принимают стратегические запасы, а архив сохраняет летописи и свидетельства. Легальная магия находится под имперским контролем.\n\n" +
                "<b>ПРОТИВОСТОЯНИЕ</b>\nСоюз Вечных Теней выступает против имперского порядка и действует из Муравейника. Коррозия угрожает самому существованию Империи и всех известных форм жизни.\n\n" +
                "<b>ГЕРБ</b>\nЗолотое древо с ветвями, напоминающими техномагические цепи, соединяет корни и крону. В центре расположен красный камень со звездой; обод украшен красными кристаллами.",
                "<b>СОЮЗ ВЕЧНЫХ ТЕНЕЙ</b>\nТени — краткое имя объединения сил, отвергающих власть Империи. В него входят мутанты, маги, отшельники и изгои. Союз является главным противником Империи.\n\n" +
                "<b>МУРАВЕЙНИК И ПОДПОЛЬЕ</b>\nМуравейник служит средоточием антиимперских сил, а Трущобы — порогом подпольного мира. Здесь пересекаются скрытые пути, чёрный рынок, запрещённые магические практики и интересы разных общин. Союз и Муравейник связаны, но название объединения не заменяет название территории.\n\n" +
                "<b>ПРОТИВОСТОЯНИЕ</b>\nТени стремятся подорвать имперскую власть изнутри. Их объединяет конфликт с престолом, хотя происхождение и интересы участников различаются. Коррозия представляет угрозу и для обитателей этого мира.\n\n" +
                "<b>ГЕРБ</b>\nВ центре серебряного медальона горит фиолетовое кристаллическое пламя. Его окружают пять узорчатых сегментов и обод с аметистовыми кристаллами.",
                "<b>ВСЕПОГЛОЩАЮЩИЙ ОРГАНИЗМ</b>\nКоррозия — народное название всепоглощающего организма. Она не завоёвывает территории и не приспосабливает их под себя: она разрушает и поглощает всё, с чем соприкасается.\n\n" +
                "Живые формы, искусственные конструкции и техномагические системы для неё являются лишь веществом. Там, где Коррозия прошла полностью, не остаётся ничего живого и пригодного для восстановления.\n\n" +
                "<b>ГИПОТЕЗА ПРОИСХОЖДЕНИЯ</b>\nСреди техномагов существует версия: Коррозия возникла как ответ самой Вселенной на насильственное смешение технологии и магии. Империя научилась запирать свободную магическую энергию в созданных сосудах. Возможно, Коррозия стала реакцией на нарушение естественного равновесия.\n\nДоказательств недостаточно. Архив хранит эту версию как предупреждение, а не как установленный факт.\n\n" +
                "<b>АРХИВНОЕ ЗАКЛЮЧЕНИЕ</b>\nКоррозия признана абсолютным врагом всех известных народов и форм жизни. Возможность дипломатии, сдерживания или сосуществования не подтверждена. При обнаружении её следов приоритетны оповещение, изоляция района и сохранение данных.\n\n" +
                "<b>ГЕРБ</b>\nИскривлённые лезвия и разрушенная поверхность образуют тёмную спираль. В трещинах и наростах медальона видны жёлто-зелёные светящиеся включения.",
                "<b>КОАЛИЦИЯ НАЛЁТЧИКОВ</b>\nЧёрная Орбита — независимое объединение капитанов, рейдерских домов и экипажей внешнего космоса. Империя считает их пиратами. Они не являются частью Союза Вечных Теней и не подчиняются Муравейнику.\n\n" +
                "<b>ЦЕЛИ</b>\nОрбита охотится за грузами, кораблями, маршрутными кодами и технологиями. Её капитаны стремятся не занять имперский престол, а подчинить внешние пути своей власти и превратить успешные налёты в источник богатства и влияния.\n\n" +
                "<b>ПРОТИВОСТОЯНИЕ</b>\nГлавными целями Орбиты являются пограничные сектора Солариса и караваны Вольного Меридиана. Будущие нападения должны проходить через реальные маршруты мира: разведку, сбор сил, налёт и вывоз добычи, а не случайное появление внутри защищённого сектора.\n\n" +
                "<b>ГЕРБ</b>\nЧёрное затмение окружено семью красными узлами и расколотыми металлическими орбитами. Ромбовидный обод напоминает одновременно карту окружения и запертую ловушку.",
                "<b>ИМПЕРСКИЙ ПЕРЕХВАТ</b>\nСолнечный Вектор — особая организация Империи Соларис, объединяющая лицензированных охотников, пилотов сопровождения и экипажи дальнего перехвата. Это не отдельное государство: Вектор действует по имперскому мандату.\n\n" +
                "<b>МАНДАТ</b>\nЕго участники защищают маршруты, обнаруживают подготовку налётов, преследуют разыскиваемые корабли, освобождают пленников и возвращают похищенные ресурсы. Право на захват действует только против подтверждённой враждебной цели; нападение на нейтральный корабль является преступлением.\n\n" +
                "<b>ПРОТИВОСТОЯНИЕ</b>\nСолнечный Вектор создан как подвижный ответ Чёрной Орбите. Гарнизон и врата удерживают территорию, а Вектор должен находить угрозу за пределами стены, сопровождать гражданские суда и перехватывать добычу до её ухода во внешний космос.\n\n" +
                "<b>ГЕРБ</b>\nЧетыре золотые траектории сходятся вокруг красного солнечного ядра. Звёздные схемы и белые навигационные узлы обозначают наблюдение, точный расчёт и согласованный перехват."
            };
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                Button tab = DLWMarketUi.CreateButton(navigation.rectTransform, crests[i] + "Tab",
                    names[i], new Color(0.045f, 0.04f, 0.075f, 1f), accents[i],
                    () => ShowArchiveArticle(index), 17f);
                float tabTop = 0.86f - i * 0.155f;
                DLWMarketUi.SetAnchors(tab.image.rectTransform, new Vector2(0.07f, tabTop - 0.12f),
                    new Vector2(0.93f, tabTop));
                archiveTabs[i] = tab;
                Image page = DLWMarketUi.CreatePanel(overlay.rectTransform, crests[i] + "Article",
                    new Color(0.014f, 0.024f, 0.043f, 1f), accents[i]);
                DLWMarketUi.SetAnchors(page.rectTransform, new Vector2(0.245f, 0.075f), new Vector2(0.965f, 0.77f));
                archivePages[i] = page.gameObject;
                BuildFactionArticle(page.rectTransform, names[i], crests[i], articles[i], accents[i]);
            }
            // This window owns its layout and scrolling; legacy text wrappers would
            // reparent article content and introduce a second competing ScrollRect.
            foreach (DLWLegacyTextLayout legacy in overlay.GetComponentsInChildren<DLWLegacyTextLayout>(true))
                legacy.enabled = false;
            ShowArchiveArticle(0);
            archiveWindow.SetActive(false);
        }

        private readonly GameObject[] archivePages = new GameObject[5];
        private readonly Button[] archiveTabs = new Button[5];

        private static void BuildFactionArticle(RectTransform article, string name, string crest, string body, Color accent)
        {
            TMP_Text title = DLWMarketUi.CreateText(article, "ArticleTitle", name,
                28f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.04f, 0.81f), new Vector2(0.96f, 0.97f));
            title.color = accent;
            title.enableAutoSizing = true;
            title.fontSizeMin = 20f;
            title.fontSizeMax = 28f;

            Image emblem = new GameObject("FactionEmblem", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            emblem.transform.SetParent(article, false);
            DLWMarketUi.SetAnchors(emblem.rectTransform, new Vector2(0.035f, 0.19f), new Vector2(0.38f, 0.78f));
            emblem.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Heraldry/" + crest + "_crest_approved");
            emblem.preserveAspect = true;
            emblem.raycastTarget = false;
            emblem.enabled = emblem.sprite != null;

            Image viewport = DLWMarketUi.CreatePanel(article, "ArticleViewport", new Color(0.01f, 0.02f, 0.035f, 1f), Color.clear);
            DLWMarketUi.SetAnchors(viewport.rectTransform, new Vector2(0.41f, 0.07f), new Vector2(0.96f, 0.79f));
            viewport.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 32f;
            TMP_Text text = DLWMarketUi.CreateText(viewport.rectTransform, "ArticleBody", body,
                21f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            text.color = Pale;
            text.enableAutoSizing = false;
            text.fontSize = 21f;
            text.overflowMode = TextOverflowModes.Overflow;
            text.margin = new Vector4(12f, 12f, 12f, 18f);
            text.rectTransform.anchorMin = new Vector2(0f, 1f);
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.pivot = new Vector2(0.5f, 1f);
            text.rectTransform.anchoredPosition = Vector2.zero;
            text.rectTransform.sizeDelta = Vector2.zero;
            ContentSizeFitter fitter = text.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = text.rectTransform;
        }

        private void ShowArchiveArticle(int index)
        {
            for (int i = 0; i < archivePages.Length; i++)
            {
                archivePages[i].SetActive(i == index);
                archiveTabs[i].interactable = i != index;
            }
        }

        private void ShowCorrosion()
        {
            ShowArchiveArticle(2);
        }
        private void BeginVisit()
        {
            if (entering || visiting || leaving || capsule == null || capsuleRect == null || archive == null ||
                Vector2.Distance(capsuleRect.anchoredPosition, archive.anchoredPosition) > InteractionDistance)
                return;
            StartCoroutine(EnterArchive());
        }

        private IEnumerator EnterArchive()
        {
            entering = true;
            prompt?.SetActive(false);
            approachPosition = capsuleRect.anchoredPosition;
            CaptureControls();
            PlaceCapsuleAboveArchive();
            yield return MoveCapsule(archive.anchoredPosition, 1.15f, 0.18f, true);
            capsuleRect.gameObject.SetActive(false);
            if (capsuleTrailRect != null)
                capsuleTrailRect.gameObject.SetActive(false);
            entering = false;
            visiting = true;
            archiveWindow.SetActive(true);
            archiveWindow.transform.SetAsLastSibling();
        }

        private void BeginLeave()
        {
            if (!visiting || leaving)
                return;
            archiveWindow.SetActive(false);
            StartCoroutine(LeaveArchive());
        }

        private IEnumerator LeaveArchive()
        {
            leaving = true;
            visiting = false;
            Vector2 center = archive.anchoredPosition;
            Vector2 direction = approachPosition - center;
            if (direction.sqrMagnitude < 1f)
                direction = Vector2.down;
            Vector2 exitPosition = center + direction.normalized * InteractionDistance;
            PlaceCapsuleBelowArchive();
            if (capsuleTrailRect != null)
                capsuleTrailRect.gameObject.SetActive(true);
            capsuleRect.gameObject.SetActive(true);
            capsuleRect.anchoredPosition = center;
            capsuleRect.localScale = Vector3.one * 0.18f;
            yield return MoveCapsule(exitPosition, 1.05f, 1f, false);
            PlaceCapsuleAboveArchive();
            capsuleRect.localScale = Vector3.one;
            capsule.SetInitialSpawnPosition(exitPosition);
            capsule.HoldPosition();
            leaving = false;
            RestoreControls();
        }

        private IEnumerator MoveCapsule(Vector2 destination, float duration, float destinationScale,
            bool enterBelow)
        {
            Vector2 start = capsuleRect.anchoredPosition;
            Vector2 travel = destination - start;
            float angle = travel.sqrMagnitude > 1f
                ? Mathf.Atan2(travel.y, travel.x) * Mathf.Rad2Deg - 90f
                : capsuleRect.localEulerAngles.z;
            capsule.SetVisualHeading(angle);
            float startScale = capsuleRect.localScale.x;
            bool layerChanged = false;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                float normalized = Mathf.Clamp01(elapsed / duration);
                float t = Mathf.SmoothStep(0f, 1f, normalized);
                capsuleRect.anchoredPosition = Vector2.LerpUnclamped(start, destination, t);
                capsuleRect.localScale = Vector3.one * Mathf.Lerp(startScale, destinationScale, t);
                if (!layerChanged && normalized >= 0.52f)
                {
                    if (enterBelow)
                        PlaceCapsuleBelowArchive();
                    else
                        PlaceCapsuleAboveArchive();
                    layerChanged = true;
                }
                yield return null;
            }
            capsuleRect.anchoredPosition = destination;
            capsuleRect.localScale = Vector3.one * destinationScale;
        }

        private void CaptureControls()
        {
            if (controlsCaptured)
                return;
            controlsCaptured = true;
            capsule.HoldPosition();
            capsule.SetMovementLocked(true);
            previousZoomEnabled = zoom != null && zoom.enabled;
            previousTransitEnabled = transit != null && transit.enabled;
            if (zoom != null) zoom.enabled = false;
            if (transit != null) transit.enabled = false;
        }

        private void RestoreControls()
        {
            if (!controlsCaptured)
                return;
            controlsCaptured = false;
            capsule?.SetMovementLocked(false);
            if (zoom != null) zoom.enabled = previousZoomEnabled;
            if (transit != null) transit.enabled = previousTransitEnabled;
        }

        private void PlaceCapsuleBelowArchive()
        {
            PlaceBelowArchive(capsuleTrailRect);
            PlaceBelowArchive(capsuleRect);
        }

        private void PlaceBelowArchive(RectTransform visual)
        {
            if (visual == null || archive == null || visual.parent != archive.parent)
                return;
            visual.SetSiblingIndex(Mathf.Max(0, archive.GetSiblingIndex()));
        }

        private void PlaceCapsuleAboveArchive()
        {
            if (capsuleTrailRect != null)
                capsuleTrailRect.SetAsLastSibling();
            if (capsuleRect != null)
                capsuleRect.SetAsLastSibling();
        }

        private void OnDestroy()
        {
            StopAllCoroutines();
            if (capsuleRect != null)
            {
                capsuleRect.gameObject.SetActive(true);
                capsuleRect.localScale = Vector3.one;
                if (entering || visiting || leaving)
                    capsuleRect.anchoredPosition = approachPosition;
            }
            if (capsuleTrailRect != null)
                capsuleTrailRect.gameObject.SetActive(true);
            PlaceCapsuleAboveArchive();
            RestoreControls();
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWCapitalSpaceportDockingRuntime : MonoBehaviour
    {
        private const float InteractionDistance = 490f;
        private static readonly Vector2 StagingOffset = new Vector2(0f, -725f);
        private static readonly Vector2 BerthOffset = new Vector2(0f, -415f);
        private static readonly Vector2 ExitOffset = new Vector2(0f, -1050f);
        private static readonly Color Cyan = new Color(0.2f, 0.88f, 1f, 1f);
        private static readonly Color Amber = new Color(1f, 0.58f, 0.18f, 1f);
        private static readonly Color Pale = new Color(0.9f, 0.94f, 0.97f, 1f);
        private static readonly Color Dark = new Color(0.008f, 0.022f, 0.034f, 0.995f);

        private RectTransform platform;
        private RectTransform worldRoot;
        private RectTransform safeArea;
        private DLWPlayerCapsuleController capsule;
        private RectTransform capsuleRect;
        private RectTransform capsuleTrailRect;
        private DLWOrbitalZoomController zoom;
        private DLWOrbitalTransitSystem transit;
        private GameObject prompt;
        private GameObject hangarWindow;
        private GameObject hangarRestoreButton;
        private DLWCrewTavernRuntime captainRecruitment;
        private readonly Image[] hangarShipPreviews =
            new Image[DLWPlayerShipHangarService.SlotCount];
        private readonly TMP_Text[] hangarSlotMarkers =
            new TMP_Text[DLWPlayerShipHangarService.SlotCount];
        private readonly TMP_Text[] hangarSlotStates =
            new TMP_Text[DLWPlayerShipHangarService.SlotCount];
        private readonly Image[] hangarSlotBackgrounds =
            new Image[DLWPlayerShipHangarService.SlotCount];
        private readonly Outline[] hangarSlotOutlines =
            new Outline[DLWPlayerShipHangarService.SlotCount];
        private readonly Button[] hangarSlotButtons =
            new Button[DLWPlayerShipHangarService.SlotCount];
        private Image activeShipPreview;
        private TMP_Text activeShipText;
        private TMP_Text selectedShipText;
        private TMP_Text hangarNoticeText;
        private Button selectShipButton;
        private Button leaveShipButton;
        private Button sellShipButton;
        private TMP_Text sellShipButtonLabel;
        private int selectedHangarSlot = -1;
        private bool sellConfirmationPending;
        private bool docking;
        private bool docked;
        private bool undocking;
        private bool controlsCaptured;
        private bool previousZoomEnabled;
        private bool previousTransitEnabled;

        internal static void Create(RectTransform platformRoot, RectTransform worldObjectsRoot, RectTransform uiRoot)
        {
            if (platformRoot == null || worldObjectsRoot == null || uiRoot == null ||
                platformRoot.GetComponent<DLWCapitalSpaceportDockingRuntime>() != null)
                return;

            DLWCapitalSpaceportDockingRuntime runtime =
                platformRoot.gameObject.AddComponent<DLWCapitalSpaceportDockingRuntime>();
            DLWNavigationTarget.Attach(platformRoot, "Capital Spaceport Parking",
                InteractionDistance - 50f);
            runtime.platform = platformRoot;
            runtime.worldRoot = worldObjectsRoot;
            runtime.safeArea = uiRoot;
            runtime.StartCoroutine(runtime.InitializeWhenReady());
        }

        private IEnumerator InitializeWhenReady()
        {
            for (int attempt = 0; attempt < 240; attempt++)
            {
                capsule = worldRoot != null
                    ? worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true)
                    : null;
                capsuleRect = capsule != null ? capsule.transform as RectTransform : null;
                if (capsuleRect != null && safeArea != null)
                    break;
                yield return null;
            }

            if (capsuleRect == null || safeArea == null)
            {
                Debug.LogWarning("[DynastyLegacy] Capital spaceport docking could not find the player capsule or SafeArea.");
                yield break;
            }

            zoom = worldRoot.GetComponent<DLWOrbitalZoomController>();
            transit = worldRoot.GetComponent<DLWOrbitalTransitSystem>();
            DLWCapsuleLightTrail capsuleTrail = worldRoot.GetComponentInChildren<DLWCapsuleLightTrail>(true);
            capsuleTrailRect = capsuleTrail != null ? capsuleTrail.transform as RectTransform : null;
            BuildPrompt();
            BuildHangarWindow();
            BuildHangarRestoreButton();
            captainRecruitment = DLWCrewTavernRuntime.CreateTerminal(platform, safeArea, worldRoot,
                () => this != null && docked && !undocking,
                () => { if (this != null && docked && !undocking) RestoreHangar(); });
            DLWPlayerShipHangarService.Changed += RefreshHangarSlots;
            DLWPilotingService.Changed += RefreshHangarActions;
            DLWOnlineCharacterRosterService.Changed += RefreshHangarActions;
        }

        private void Update()
        {
            if (prompt == null || capsuleRect == null || platform == null)
                return;

            bool inRange = Vector2.Distance(capsuleRect.anchoredPosition, platform.anchoredPosition) <=
                InteractionDistance;
            prompt.SetActive(inRange && !docking && !docked && !undocking &&
                (hangarWindow == null || !hangarWindow.activeSelf));
        }

        private void BuildPrompt()
        {
            Image panel = CreatePanel(safeArea, "CapitalSpaceportDockingPrompt",
                new Color(0.008f, 0.035f, 0.052f, 0.98f), Cyan);
            prompt = panel.gameObject;
            SetAnchors(panel.rectTransform, new Vector2(0.325f, 0.18f), new Vector2(0.675f, 0.33f));

            TMP_Text title = CreateText(panel.rectTransform, "Title", "ЦЕНТРАЛЬНЫЙ ДОК · АВТОМАТИЧЕСКАЯ СТЫКОВКА",
                15f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(title.rectTransform, new Vector2(0.04f, 0.62f), new Vector2(0.96f, 0.91f));
            title.color = Cyan;

            Button dock = CreateButton(panel.rectTransform, "RequestDocking", "ЗАПРОСИТЬ СТЫКОВКУ",
                new Color(0.06f, 0.24f, 0.29f, 1f), Pale, BeginDocking, 17f);
            SetAnchors(dock.image.rectTransform, new Vector2(0.13f, 0.1f), new Vector2(0.87f, 0.55f));
            DLWObjectActionRuntime.Bind(prompt, dock, safeArea, platform, "КОСМОПОРТ «ЛАНТЕР»");
            prompt.SetActive(false);
        }

        private void BuildHangarWindow()
        {
            Image overlay = CreatePanel(safeArea, "CapitalSpaceportHangarFullscreen", Dark, Amber);
            hangarWindow = overlay.gameObject;
            DLWGameplayModalGuard.Attach(hangarWindow);
            overlay.raycastTarget = true;
            SetAnchors(overlay.rectTransform, new Vector2(0.012f, 0.018f), new Vector2(0.988f, 0.982f));
            Canvas modalCanvas = overlay.gameObject.AddComponent<Canvas>();
            modalCanvas.overrideSorting = true;
            modalCanvas.sortingOrder = 1200;
            overlay.gameObject.AddComponent<GraphicRaycaster>();
            overlay.gameObject.AddComponent<RectMask2D>();

            TMP_Text eyebrow = CreateText(overlay.rectTransform, "Eyebrow",
                "СТОЛИЧНЫЙ КОСМОПОРТ · ЦЕНТРАЛЬНАЯ ДИСПЕТЧЕРСКАЯ", 15f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            SetAnchors(eyebrow.rectTransform, new Vector2(0.035f, 0.925f), new Vector2(0.60f, 0.97f));
            eyebrow.color = Amber;

            TMP_Text title = CreateText(overlay.rectTransform, "Title", "ХРАНИЛИЩЕ КОРАБЛЕЙ",
                29f, FontStyles.Bold, TextAlignmentOptions.Left);
            SetAnchors(title.rectTransform, new Vector2(0.035f, 0.845f), new Vector2(0.60f, 0.925f));
            title.color = Pale;

            TMP_Text status = CreateText(overlay.rectTransform, "Status",
                "5 ПАРКОВОЧНЫХ СЛОТОВ · ВЫБЕРИТЕ КОРАБЛЬ ДЛЯ ВЫЛЕТА",
                15f, FontStyles.Bold, TextAlignmentOptions.Left);
            SetAnchors(status.rectTransform, new Vector2(0.035f, 0.79f), new Vector2(0.69f, 0.84f));
            status.color = Cyan;

            Button recruitment = CreateButton(overlay.rectTransform, "RecruitCaptains", "НАЙМ КАПИТАНОВ",
                new Color(.035f,.11f,.15f,1f), Amber, OpenCaptainRecruitment, 17f);
            SetAnchors(recruitment.image.rectTransform, new Vector2(.71f,.765f), new Vector2(.965f,.84f));

            Button exit = CreateButton(overlay.rectTransform, "LeaveHangar", "ПОКИНУТЬ АНГАР  ×",
                new Color(0.2f, 0.065f, 0.04f, 1f), Pale, BeginUndocking, 17f);
            SetAnchors(exit.image.rectTransform, new Vector2(0.79f, 0.855f), new Vector2(0.965f, 0.975f));

            Button minimize = CreateButton(overlay.rectTransform, "MinimizeHangar", "СВЕРНУТЬ  —",
                new Color(0.035f, 0.11f, 0.15f, 1f), Cyan, MinimizeHangar, 16f);
            SetAnchors(minimize.image.rectTransform, new Vector2(0.625f, 0.855f),
                new Vector2(0.78f, 0.975f));

            const float startX = 0.035f;
            const float gap = 0.012f;
            const float width = 0.176f;
            for (int i = 0; i < DLWPlayerShipHangarService.SlotCount; i++)
            {
                float xMin = startX + i * (width + gap);
                Image slot = CreatePanel(overlay.rectTransform, "ShipStorageSlot_" + (i + 1),
                    new Color(0.018f, 0.055f, 0.072f, 1f), new Color(Cyan.r, Cyan.g, Cyan.b, 0.62f));
                SetAnchors(slot.rectTransform, new Vector2(xMin, 0.33f), new Vector2(xMin + width, 0.745f));
                int slotIndex = i;
                Button slotButton = slot.gameObject.AddComponent<Button>();
                slotButton.targetGraphic = slot;
                slotButton.onClick.AddListener(() => SelectHangarSlot(slotIndex));

                TMP_Text slotNumber = CreateText(slot.rectTransform, "SlotNumber", "СЛОТ " + (i + 1),
                    16f, FontStyles.Bold, TextAlignmentOptions.Center);
                SetAnchors(slotNumber.rectTransform, new Vector2(0.08f, 0.82f), new Vector2(0.92f, 0.95f));
                slotNumber.color = Amber;

                Image berth = CreatePanel(slot.rectTransform, "EmptyBerth",
                    new Color(0.01f, 0.028f, 0.04f, 1f), new Color(Amber.r, Amber.g, Amber.b, 0.5f));
                SetAnchors(berth.rectTransform, new Vector2(0.12f, 0.27f), new Vector2(0.88f, 0.78f));
                TMP_Text marker = CreateText(berth.rectTransform, "Marker", "+", 74f,
                    FontStyles.Normal, TextAlignmentOptions.Center);
                Stretch(marker.rectTransform);
                marker.color = new Color(Cyan.r, Cyan.g, Cyan.b, 0.52f);

                Image shipPreview = CreateImage(berth.rectTransform, "StoredShipPreview", Color.clear);
                SetAnchors(shipPreview.rectTransform, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f));
                shipPreview.preserveAspect = true;
                shipPreview.raycastTarget = false;

                TMP_Text empty = CreateText(slot.rectTransform, "State", "СВОБОДНО",
                    16f, FontStyles.Bold, TextAlignmentOptions.Center);
                SetAnchors(empty.rectTransform, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.22f));
                empty.color = new Color(0.55f, 0.9f, 0.8f, 1f);

                hangarShipPreviews[i] = shipPreview;
                hangarSlotMarkers[i] = marker;
                hangarSlotStates[i] = empty;
                hangarSlotBackgrounds[i] = slot;
                hangarSlotOutlines[i] = slot.GetComponent<Outline>();
                hangarSlotButtons[i] = slotButton;
            }

            Image activePanel = CreatePanel(overlay.rectTransform, "ActiveShipSlot",
                new Color(0.035f, 0.075f, 0.085f, 1f), new Color(Amber.r, Amber.g, Amber.b, 0.9f));
            SetAnchors(activePanel.rectTransform, new Vector2(0.035f, 0.17f), new Vector2(0.40f, 0.30f));
            activeShipPreview = CreateImage(activePanel.rectTransform, "ActiveShipPreview", Color.white);
            SetAnchors(activeShipPreview.rectTransform, new Vector2(0.025f, 0.08f), new Vector2(0.25f, 0.92f));
            activeShipPreview.preserveAspect = true;
            activeShipPreview.raycastTarget = false;
            activeShipText = CreateText(activePanel.rectTransform, "ActiveShipText", string.Empty, 14f,
                FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            SetAnchors(activeShipText.rectTransform, new Vector2(0.28f, 0.08f), new Vector2(0.97f, 0.92f));
            activeShipText.color = Pale;

            Image selectionPanel = CreatePanel(overlay.rectTransform, "SelectedShipActions",
                new Color(0.012f, 0.04f, 0.055f, 1f), new Color(Cyan.r, Cyan.g, Cyan.b, 0.65f));
            SetAnchors(selectionPanel.rectTransform, new Vector2(0.42f, 0.17f), new Vector2(0.965f, 0.30f));
            selectedShipText = CreateText(selectionPanel.rectTransform, "SelectedShipText", string.Empty, 14f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(selectedShipText.rectTransform, new Vector2(0.025f, 0.48f), new Vector2(0.975f, 0.92f));
            selectedShipText.color = Cyan;
            hangarNoticeText = CreateText(selectionPanel.rectTransform, "Notice", string.Empty, 12f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(hangarNoticeText.rectTransform, new Vector2(0.025f, 0.08f), new Vector2(0.975f, 0.46f));
            hangarNoticeText.color = Amber;

            selectShipButton = CreateButton(overlay.rectTransform, "SelectActiveShip", "ВЫБРАТЬ КОРАБЛЬ",
                new Color(0.035f, 0.28f, 0.18f, 1f), Pale, ChooseSelectedShip, 16f);
            SetAnchors(selectShipButton.image.rectTransform, new Vector2(0.035f, 0.035f),
                new Vector2(0.33f, 0.15f));
            leaveShipButton = CreateButton(overlay.rectTransform, "LeaveActiveShip", "ПОКИНУТЬ КОРАБЛЬ",
                new Color(0.075f, 0.095f, 0.12f, 1f), Cyan, LeaveActiveShip, 14f);
            SetAnchors(leaveShipButton.image.rectTransform, new Vector2(0.35f, 0.035f),
                new Vector2(0.65f, 0.15f));
            sellShipButton = CreateButton(overlay.rectTransform, "SellShip", "ПРОДАТЬ КОРАБЛЬ",
                new Color(0.24f, 0.065f, 0.04f, 1f), Pale, SellSelectedShip, 14f);
            SetAnchors(sellShipButton.image.rectTransform, new Vector2(0.67f, 0.035f),
                new Vector2(0.965f, 0.15f));
            sellShipButtonLabel = sellShipButton.GetComponentInChildren<TMP_Text>();

            RefreshHangarSlots();
            hangarWindow.SetActive(false);
        }

        private void BuildHangarRestoreButton()
        {
            Button restore = CreateButton(safeArea, "RestoreCapitalSpaceportHangar", "РАЗВЕРНУТЬ АНГАР  □",
                new Color(0.025f, 0.13f, 0.17f, 0.98f), Pale, RestoreHangar, 16f);
            hangarRestoreButton = restore.gameObject;
            SetAnchors(restore.image.rectTransform, new Vector2(0.765f, 0.84f), new Vector2(0.965f, 0.905f));
            Canvas restoreCanvas = restore.gameObject.AddComponent<Canvas>();
            restoreCanvas.overrideSorting = true;
            restoreCanvas.sortingOrder = 1200;
            restore.gameObject.AddComponent<GraphicRaycaster>();
            hangarRestoreButton.SetActive(false);
        }

        private void MinimizeHangar()
        {
            if (!docked || hangarWindow == null || !hangarWindow.activeSelf)
                return;
            sellConfirmationPending = false;
            hangarWindow.SetActive(false);
            if (zoom != null)
                zoom.enabled = true;
            if (hangarRestoreButton != null)
            {
                hangarRestoreButton.SetActive(true);
                hangarRestoreButton.transform.SetAsLastSibling();
            }
        }

        private void RestoreHangar()
        {
            if (!docked || hangarWindow == null)
                return;
            if (hangarRestoreButton != null)
                hangarRestoreButton.SetActive(false);
            if (zoom != null)
                zoom.enabled = false;
            RefreshHangarSlots();
            hangarWindow.SetActive(true);
            hangarWindow.transform.SetAsLastSibling();
        }

        private void RefreshHangarSlots()
        {
            int activeSlotIndex = DLWPlayerShipHangarService.ActiveSlotIndex;
            if (selectedHangarSlot >= 0 && DLWPlayerShipHangarService.GetSlot(selectedHangarSlot) == null)
                selectedHangarSlot = -1;

            for (int i = 0; i < DLWPlayerShipHangarService.SlotCount; i++)
            {
                Image preview = hangarShipPreviews[i];
                TMP_Text marker = hangarSlotMarkers[i];
                TMP_Text state = hangarSlotStates[i];
                if (preview == null || marker == null || state == null)
                    continue;

                DLWPlayerShipSlotRecord record = DLWPlayerShipHangarService.GetSlot(i);
                DLWPlayerShipDefinition definition = record != null
                    ? DLWPlayerShipCatalog.Find(record.definitionId)
                    : null;
                bool occupied = definition != null;
                marker.gameObject.SetActive(!occupied);
                preview.sprite = occupied ? global::DownloadedResources.Load<Sprite>(definition.SpriteResourcePath) : null;
                preview.color = occupied && preview.sprite != null ? Color.white : Color.clear;
                state.text = occupied
                    ? (i == activeSlotIndex ? "АКТИВНЫЙ · " : string.Empty) + definition.DisplayName +
                      "\nHP " + Mathf.RoundToInt(record.health) + "/" +
                      Mathf.RoundToInt(definition.MaximumHealth)
                    : "СВОБОДНО";
                state.color = i == activeSlotIndex
                    ? Amber
                    : occupied ? new Color(0.3f, 0.9f, 1f, 1f)
                    : new Color(0.55f, 0.9f, 0.8f, 1f);
                if (hangarSlotBackgrounds[i] != null)
                    hangarSlotBackgrounds[i].color = i == selectedHangarSlot
                        ? new Color(0.035f, 0.11f, 0.14f, 1f)
                        : new Color(0.018f, 0.055f, 0.072f, 1f);
                if (hangarSlotOutlines[i] != null)
                {
                    hangarSlotOutlines[i].effectColor = i == activeSlotIndex
                        ? Amber
                        : i == selectedHangarSlot ? Pale : new Color(Cyan.r, Cyan.g, Cyan.b, 0.62f);
                    hangarSlotOutlines[i].effectDistance = i == selectedHangarSlot || i == activeSlotIndex
                        ? new Vector2(3f, -3f)
                        : new Vector2(2f, -2f);
                }
                if (hangarSlotButtons[i] != null)
                    hangarSlotButtons[i].interactable = occupied;
            }

            DLWPlayerShipSlotRecord activeRecord = DLWPlayerShipHangarService.ActiveShip;
            DLWPlayerShipDefinition activeDefinition = activeRecord != null
                ? DLWPlayerShipCatalog.Find(activeRecord.definitionId)
                : null;
            if (activeShipPreview != null)
            {
                activeShipPreview.sprite = global::DownloadedResources.Load<Sprite>(activeDefinition != null
                    ? activeDefinition.SpriteResourcePath
                    : "DynastyLegacy/dlw_player_emergency_capsule_v2");
                activeShipPreview.color = activeShipPreview.sprite != null ? Color.white : Color.clear;
            }
            if (activeShipText != null)
            {
                activeShipText.text = activeDefinition != null
                    ? "АКТИВНЫЙ КОРАБЛЬ\n" + activeDefinition.DisplayName + " · СЛОТ " +
                      (activeSlotIndex + 1) + "\nHP " + Mathf.RoundToInt(activeRecord.health) + "/" +
                      Mathf.RoundToInt(activeDefinition.MaximumHealth)
                    : "АКТИВНЫЙ АППАРАТ\nАВАРИЙНАЯ КАПСУЛА\nКОРАБЛЬ НЕ ВЫБРАН";
            }
            RefreshHangarActions();
        }

        private void SelectHangarSlot(int slotIndex)
        {
            if (DLWPlayerShipHangarService.GetSlot(slotIndex) == null)
                return;
            selectedHangarSlot = slotIndex;
            sellConfirmationPending = false;
            if (hangarNoticeText != null)
                hangarNoticeText.text = string.Empty;
            RefreshHangarSlots();
        }

        private void SelectDefaultHangarSlot()
        {
            selectedHangarSlot = DLWPlayerShipHangarService.ActiveSlotIndex;
            if (selectedHangarSlot >= 0)
                return;
            for (int i = 0; i < DLWPlayerShipHangarService.SlotCount; i++)
            {
                if (DLWPlayerShipHangarService.GetSlot(i) == null)
                    continue;
                selectedHangarSlot = i;
                return;
            }
        }

        private void ChooseSelectedShip()
        {
            var selected = DLWPlayerShipHangarService.GetSlot(selectedHangarSlot);
            if (selected == null || !DLWPilotingService.CanControl(selected.definitionId, out _))
            { RefreshHangarActions(); return; }
            sellConfirmationPending = false;
            if (DLWOnlineWorldRuntime.CanUseServerWorld)
            {
                if (!DLWOnlineWorldRuntime.TrySelectPlayerShip(selectedHangarSlot,
                    (success, _, error) =>
                    {
                        if (hangarNoticeText != null)
                        {
                            hangarNoticeText.text = success ? "КОРАБЛЬ НАЗНАЧЕН АКТИВНЫМ В ONLINE-МИРЕ" : error;
                            hangarNoticeText.color = success ? new Color(0.36f, 1f, 0.66f, 1f) :
                                new Color(1f, 0.4f, 0.28f, 1f);
                        }
                        RefreshHangarSlots();
                    }) && hangarNoticeText != null)
                    hangarNoticeText.text = "ONLINE-МИР СИНХРОНИЗИРУЕТСЯ";
                return;
            }
            if (DLWPlayerShipHangarService.TrySetActiveShip(selectedHangarSlot, out string error))
            {
                if (hangarNoticeText != null)
                {
                    hangarNoticeText.text = "КОРАБЛЬ НАЗНАЧЕН АКТИВНЫМ";
                    hangarNoticeText.color = new Color(0.36f, 1f, 0.66f, 1f);
                }
            }
            else if (hangarNoticeText != null)
            {
                hangarNoticeText.text = error;
                hangarNoticeText.color = new Color(1f, 0.4f, 0.28f, 1f);
            }
            RefreshHangarSlots();
        }

        private void SellSelectedShip()
        {
            DLWPlayerShipSlotRecord record = DLWPlayerShipHangarService.GetSlot(selectedHangarSlot);
            DLWPlayerShipDefinition definition = record != null
                ? DLWPlayerShipCatalog.Find(record.definitionId)
                : null;
            if (definition == null)
                return;

            if (selectedHangarSlot == DLWPlayerShipHangarService.ActiveSlotIndex)
            {
                sellConfirmationPending = false;
                if (hangarNoticeText != null)
                {
                    hangarNoticeText.text = "СНАЧАЛА ПОКИНЬТЕ АКТИВНЫЙ КОРАБЛЬ";
                    hangarNoticeText.color = new Color(1f, 0.65f, 0.25f, 1f);
                }
                RefreshHangarActions();
                return;
            }

            if (!sellConfirmationPending)
            {
                sellConfirmationPending = true;
                if (hangarNoticeText != null)
                {
                    hangarNoticeText.text = "ПОДТВЕРДИТЕ ПРОДАЖУ · НАЖМИТЕ ЕЩЁ РАЗ";
                    hangarNoticeText.color = Amber;
                }
                RefreshHangarActions();
                return;
            }

            if (DLWOnlineWorldRuntime.CanUseServerWorld)
            {
                sellConfirmationPending = false;
                bool started = DLWOnlineWorldRuntime.TrySellPlayerShip(selectedHangarSlot,
                    (success, _, error) =>
                    {
                        if (success) selectedHangarSlot = -1;
                        if (hangarNoticeText != null)
                        {
                            hangarNoticeText.text = success
                                ? "КОРАБЛЬ ПРОДАН В ONLINE-МИРЕ · ПОЛУЧЕНО 0 SOL" : error;
                            hangarNoticeText.color = success ? new Color(0.36f, 1f, 0.66f, 1f) :
                                new Color(1f, 0.4f, 0.28f, 1f);
                        }
                        RefreshHangarSlots();
                    });
                if (hangarNoticeText != null)
                {
                    hangarNoticeText.text = started
                        ? "ЗАПРОС ПРОДАЖИ ОТПРАВЛЕН · ОЖИДАНИЕ СЕРВЕРА"
                        : DLWOnlineWorldRuntime.IsHangarActionInFlight
                            ? "ОПЕРАЦИЯ АНГАРА УЖЕ ВЫПОЛНЯЕТСЯ"
                            : "ONLINE-СЕРВИС АНГАРА НЕДОСТУПЕН";
                    hangarNoticeText.color = started
                        ? new Color(0.34f, 0.86f, 1f, 1f)
                        : new Color(1f, 0.65f, 0.25f, 1f);
                }
                RefreshHangarActions();
                return;
            }

            if (DLWPlayerShipHangarService.TrySellShip(selectedHangarSlot, out long salePrice,
                    out string error))
            {
                selectedHangarSlot = -1;
                sellConfirmationPending = false;
                if (hangarNoticeText != null)
                {
                    hangarNoticeText.text = "КОРАБЛЬ ПРОДАН · ПОЛУЧЕНО " + salePrice + " SOL";
                    hangarNoticeText.color = new Color(0.36f, 1f, 0.66f, 1f);
                }
            }
            else if (hangarNoticeText != null)
            {
                sellConfirmationPending = false;
                hangarNoticeText.text = error;
                hangarNoticeText.color = new Color(1f, 0.4f, 0.28f, 1f);
            }
            RefreshHangarSlots();
        }

        private void LeaveActiveShip()
        {
            sellConfirmationPending = false;
            if (DLWOnlineWorldRuntime.CanUseServerWorld)
            {
                if (!DLWOnlineWorldRuntime.TryLeavePlayerShip((success, _, error) =>
                    {
                        if (hangarNoticeText != null)
                        {
                            hangarNoticeText.text = success
                                ? "КОРАБЛЬ ОСТАВЛЕН В ONLINE-АНГАРЕ · АКТИВНА АВАРИЙНАЯ КАПСУЛА" : error;
                            hangarNoticeText.color = success ? new Color(0.36f, 1f, 0.66f, 1f) :
                                new Color(1f, 0.4f, 0.28f, 1f);
                        }
                        RefreshHangarSlots();
                    }) && hangarNoticeText != null)
                    hangarNoticeText.text = "ONLINE-МИР СИНХРОНИЗИРУЕТСЯ";
                return;
            }
            if (DLWPlayerShipHangarService.TryReturnToEmergencyCapsule(out string error))
            {
                if (hangarNoticeText != null)
                {
                    hangarNoticeText.text = "КОРАБЛЬ ОСТАВЛЕН В АНГАРЕ · АКТИВНА АВАРИЙНАЯ КАПСУЛА";
                    hangarNoticeText.color = new Color(0.36f, 1f, 0.66f, 1f);
                }
            }
            else if (hangarNoticeText != null)
            {
                hangarNoticeText.text = error;
                hangarNoticeText.color = new Color(1f, 0.4f, 0.28f, 1f);
            }
            RefreshHangarSlots();
        }

        private void RefreshHangarActions()
        {
            DLWPlayerShipSlotRecord selectedRecord = selectedHangarSlot >= 0
                ? DLWPlayerShipHangarService.GetSlot(selectedHangarSlot)
                : null;
            DLWPlayerShipDefinition selectedDefinition = selectedRecord != null
                ? DLWPlayerShipCatalog.Find(selectedRecord.definitionId)
                : null;
            bool hasSelection = selectedDefinition != null;
            string accessReason = string.Empty;
            bool canControl = hasSelection && DLWPilotingService.CanControl(selectedDefinition.Id, out accessReason);
            bool selectedIsActive = hasSelection && selectedHangarSlot ==
                DLWPlayerShipHangarService.ActiveSlotIndex;

            if (selectedShipText != null)
                selectedShipText.text = hasSelection
                    ? "ВЫБРАН СЛОТ " + (selectedHangarSlot + 1) + " · " + selectedDefinition.DisplayName +
                      (!canControl ? "\n" + accessReason : selectedIsActive ? "\nЭТОТ КОРАБЛЬ УЖЕ АКТИВЕН" : "\nГОТОВ К НАЗНАЧЕНИЮ")
                    : "ВЫБЕРИТЕ ЗАНЯТЫЙ СЛОТ";
            if (selectShipButton != null)
                selectShipButton.interactable = canControl && !selectedIsActive;
            if (leaveShipButton != null)
                leaveShipButton.interactable = DLWPlayerShipHangarService.ActiveShip != null;
            if (sellShipButton != null)
                sellShipButton.interactable = hasSelection && !selectedIsActive;
            if (sellShipButtonLabel != null)
            {
                long price = selectedDefinition != null ? Math.Max(0L, selectedDefinition.PriceSolars / 2L) : 0L;
                sellShipButtonLabel.text = selectedIsActive
                    ? "СНАЧАЛА ПОКИНЬТЕ КОРАБЛЬ"
                    : sellConfirmationPending
                        ? "ПОДТВЕРДИТЬ ПРОДАЖУ · " + price + " SOL"
                        : "ПРОДАТЬ КОРАБЛЬ · " + price + " SOL";
            }
        }

        private void BeginDocking()
        {
            if (docking || docked || undocking || capsule == null || capsuleRect == null ||
                Vector2.Distance(capsuleRect.anchoredPosition, platform.anchoredPosition) > InteractionDistance)
                return;
            StartCoroutine(DockSequence());
        }

        private IEnumerator DockSequence()
        {
            docking = true;
            prompt?.SetActive(false);
            CaptureControls();
            PlaceDockingVisualsAbovePlatform();
            yield return MoveCapsule(DockingPoint(StagingOffset), 0.8f, 1f, 0f);
            PlaceDockingVisualsBelowPlatform();
            DLWWorldAudioRuntime.PlayAirlock();
            yield return MoveCapsule(DockingPoint(BerthOffset), 0.92f, 0.58f, 0f);
            capsuleRect.gameObject.SetActive(false);
            if (capsuleTrailRect != null)
                capsuleTrailRect.gameObject.SetActive(false);
            docking = false;
            docked = true;
            sellConfirmationPending = false;
            if (hangarRestoreButton != null)
                hangarRestoreButton.SetActive(false);
            if (hangarNoticeText != null)
                hangarNoticeText.text = string.Empty;
            SelectDefaultHangarSlot();
            RefreshHangarSlots();
            hangarWindow.transform.SetAsLastSibling();
            hangarWindow.SetActive(true);
        }

        private void OpenCaptainRecruitment()
        {
            if (!docked || undocking || captainRecruitment == null) return;
            hangarWindow.SetActive(false);
            if (hangarRestoreButton != null) hangarRestoreButton.SetActive(false);
            captainRecruitment.ShowTerminal();
        }

        private void BeginUndocking()
        {
            if (!docked || undocking)
                return;
            captainRecruitment?.HideTerminal();
            if (hangarRestoreButton != null)
                hangarRestoreButton.SetActive(false);
            hangarWindow.SetActive(false);
            StartCoroutine(UndockSequence());
        }

        private IEnumerator UndockSequence()
        {
            undocking = true;
            DLWWorldAudioRuntime.PlayAirlock();
            PlaceDockingVisualsBelowPlatform();
            if (capsuleTrailRect != null)
                capsuleTrailRect.gameObject.SetActive(true);
            capsuleRect.gameObject.SetActive(true);
            capsuleRect.anchoredPosition = DockingPoint(BerthOffset);
            capsuleRect.localRotation = Quaternion.Euler(0f, 0f, 180f);
            capsuleRect.localScale = Vector3.one * 0.58f;
            capsule.SetVisualHeading(180f);
            yield return MoveCapsule(DockingPoint(StagingOffset), 0.92f, 1f, 180f);
            yield return MoveCapsule(DockingPoint(ExitOffset), 0.55f, 1f, 180f);
            PlaceDockingVisualsAbovePlatform();
            capsule.SetVisualHeading(180f);
            docked = false;
            undocking = false;
            RestoreControls();
        }

        private IEnumerator MoveCapsule(Vector2 destination, float duration, float destinationScale,
            float destinationAngle)
        {
            Vector2 start = capsuleRect.anchoredPosition;
            Quaternion startRotation = capsuleRect.localRotation;
            Quaternion destinationRotation = Quaternion.Euler(0f, 0f, destinationAngle);
            float startScale = capsuleRect.localScale.x;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                capsuleRect.anchoredPosition = Vector2.LerpUnclamped(start, destination, t);
                capsuleRect.localRotation = Quaternion.Slerp(startRotation, destinationRotation, t);
                capsuleRect.localScale = Vector3.one * Mathf.Lerp(startScale, destinationScale, t);
                yield return null;
            }
            capsuleRect.anchoredPosition = destination;
            capsuleRect.localRotation = destinationRotation;
            capsuleRect.localScale = Vector3.one * destinationScale;
        }

        private Vector2 DockingPoint(Vector2 localOffset) =>
            platform != null ? platform.anchoredPosition + localOffset : localOffset;

        private void PlaceDockingVisualsBelowPlatform()
        {
            PlaceBelowPlatform(capsuleTrailRect);
            PlaceBelowPlatform(capsuleRect);
        }

        private void PlaceBelowPlatform(RectTransform visual)
        {
            if (visual == null || platform == null || visual.parent != platform.parent)
                return;
            if (visual.GetSiblingIndex() > platform.GetSiblingIndex())
                visual.SetSiblingIndex(platform.GetSiblingIndex());
        }

        private void PlaceDockingVisualsAbovePlatform()
        {
            if (capsuleTrailRect != null)
                capsuleTrailRect.SetAsLastSibling();
            if (capsuleRect != null)
                capsuleRect.SetAsLastSibling();
        }

        private void CaptureControls()
        {
            if (controlsCaptured)
                return;
            controlsCaptured = true;
            capsule.HoldPosition();
            capsule.SetMovementLocked(true);
            previousZoomEnabled = zoom != null && zoom.enabled;
            previousTransitEnabled = transit != null && transit.enabled;
            if (zoom != null) zoom.enabled = false;
            if (transit != null) transit.enabled = false;
        }

        private void RestoreControls()
        {
            if (!controlsCaptured)
                return;
            controlsCaptured = false;
            if (capsuleRect != null)
            {
                capsuleRect.gameObject.SetActive(true);
                capsuleRect.localScale = Vector3.one;
            }
            if (capsuleTrailRect != null)
                capsuleTrailRect.gameObject.SetActive(true);
            PlaceDockingVisualsAbovePlatform();
            capsule?.SetMovementLocked(false);
            if (zoom != null) zoom.enabled = previousZoomEnabled;
            if (transit != null) transit.enabled = previousTransitEnabled;
        }

        private void OnDestroy()
        {
            DLWPlayerShipHangarService.Changed -= RefreshHangarSlots;
            DLWPilotingService.Changed -= RefreshHangarActions;
            DLWOnlineCharacterRosterService.Changed -= RefreshHangarActions;
            if (capsuleRect != null && (docking || docked || undocking))
                capsuleRect.anchoredPosition = DockingPoint(StagingOffset);
            RestoreControls();
        }

        private static Image CreatePanel(Transform parent, string name, Color fill, Color outlineColor)
        {
            Image image = CreateImage(parent, name, fill);
            Outline outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = outlineColor;
            outline.effectDistance = new Vector2(2f, -2f);
            outline.useGraphicAlpha = true;
            DLWPhoneHudStyle.LegacyPanel(image); return image;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            root.transform.SetParent(parent, false);
            Image image = root.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size,
            FontStyles style, TextAlignmentOptions alignment)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            root.transform.SetParent(parent, false);
            TextMeshProUGUI text = root.GetComponent<TextMeshProUGUI>();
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

        private static Button CreateButton(Transform parent, string name, string label, Color background,
            Color foreground, UnityEngine.Events.UnityAction action, float fontSize)
        {
            Image image = CreatePanel(parent, name, background,
                new Color(foreground.r, foreground.g, foreground.b, 0.72f));
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            TMP_Text text = CreateText(image.rectTransform, "Label", label, fontSize, FontStyles.Bold,
                TextAlignmentOptions.Center);
            Stretch(text.rectTransform);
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
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
