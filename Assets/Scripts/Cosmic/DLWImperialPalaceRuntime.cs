using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWImperialPalaceBootstrap : MonoBehaviour
    {
        private const string SceneName = "DLW_ImperialPalace";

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
            if (scene.name != SceneName || FindAnyObjectByType<DLWImperialPalaceBootstrap>(FindObjectsInactive.Include) != null)
                return;

            GameObject root = new GameObject("DLW_ImperialPalaceRuntime");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<DLWImperialPalaceBootstrap>().Initialize();
        }

        private void Initialize()
        {
            SceneOrientationPolicy.ApplyLandscapeOnly();
            if (EventSystem.current == null && FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            gameObject.AddComponent<DLWImperialPalaceController>();
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWImperialPalaceController : MonoBehaviour
    {
        private const string CitadelResourcePath = "DynastyLegacy/dlw_imperial_citadel_top_v3";
        private const string EmperorShipResourcePath = "DynastyLegacy/dlw_emperor_aeon_v2";
        private const string SolarisMedallionResourcePath = "DynastyLegacy/dlw_solaris_canonical_medallion_v1";
        private const string EmperorName = "Темпориан Аргемир";
        private const string EmperorShipName = "«Эон Солариса»";

        private static readonly Color Ink = new Color(0.055f, 0.08f, 0.11f, 1f);
        private static readonly Color Ivory = new Color(0.99f, 0.95f, 0.82f, 1f);
        private static readonly Color Gold = new Color(0.94f, 0.68f, 0.2f, 1f);
        private static readonly Color Violet = new Color(0.58f, 0.39f, 0.78f, 1f);
        private static readonly Color Healing = new Color(0.48f, 0.9f, 0.72f, 1f);

        private RectTransform safeAreaRoot;
        private RectTransform worldObjectsRoot;
        private RectTransform emperorShipWindow;
        private TMP_Text emperorShipStatus;
        private RectTransform councilWindow;
        private TMP_Text councilTitle;
        private TMP_Text councilDossier;
        private Button councilAction;
        private string councilSection;
        private TMP_Text councilStatus;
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
            GameObject canvasObject = new GameObject("DLWImperialPalaceCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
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
            Image backdrop = CreateImage(canvasRect, "ImperialPalaceBackdrop", Color.white);
            DLWOrbitalSceneLayout.ApplySharedBackground(backdrop);
            Stretch(backdrop.rectTransform);
            backdrop.raycastTarget = false;

            safeAreaRoot = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            safeAreaRoot.SetParent(canvasRect, false);
            Stretch(safeAreaRoot);
            worldObjectsRoot = DLWOrbitalSceneLayout.CreateWorldObjectsRoot(canvasRect, safeAreaRoot);
            BuildImperialCitadel();
            BuildHeader();
            DLWOrbitalSceneLayout.InstallNavigation(worldObjectsRoot, safeAreaRoot);
            BuildEmperorShip();
            BuildCouncil();
            DLWImperialTeleportNetwork.Create(worldObjectsRoot, safeAreaRoot, "1", new Vector2(4100f, -2050f));
        }

        private void BuildCouncil()
        {
            BuildCouncilCapsule("ImperialTreasurer01", "treasurer", "Аврелия Вейр",
                "Казначей Империи", "Меридиан казны", new Vector2(3040f, 650f), 18f, 56f,
                "Аврелия начинала ревизором на имперских складах. Во время перебоев снабжения она " +
                "сверила ведомости с грузами на причалах и выявила резервы, которые позволили сохранить " +
                "работу гражданских служб. Докладывает Императору о казне, запасах, торговле и производстве.");
            BuildCouncilCapsule("ImperialMarshal01", "marshal", "Кассиан Торн",
                "Верховный маршал", "Рубеж", new Vector2(3180f, 1250f), -35f, 62f,
                "Кассиан командовал эскортом на путях снабжения Солариса. После потери связи с гарнизоном " +
                "он вывел конвой к безопасному причалу и вернул экипажи в строй. Докладывает Императору " +
                "о флоте, гарнизонах, подготовке экипажей и безопасности маршрутов.");
            BuildCouncilCapsule("ImperialChancellor01", "chancellor", "Селеста Арвен",
                "Канцлер Империи", "Согласие", new Vector2(2900f, 1850f), -44f, 56f,
                "Селеста служила в Имперской канцелярии. Она восстановила связь между управами секторов " +
                "и закрепила за каждым распоряжением ответственного. Докладывает Императору о гражданских " +
                "службах, кадрах, дипломатии и исполнении указов.");
        }

        private void BuildCouncilCapsule(string objectId, string assetRole, string officer, string title,
            string callsign, Vector2 position, float sealHeight, float sealDiameter, string history)
        {
            const string resourcePrefix = "DynastyLegacy/dlw_imperial_council_";
            Sprite sprite = global::DownloadedResources.Load<Sprite>(resourcePrefix + assetRole + "_v1");
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Council capsule sprite is missing: " + assetRole);
                return;
            }

            Image hull = CreateImage(worldObjectsRoot, objectId, Color.white);
            hull.sprite = sprite;
            hull.preserveAspect = true;
            RectTransform berth = hull.rectTransform;
            berth.anchorMin = berth.anchorMax = berth.pivot = new Vector2(.5f, .5f);
            berth.anchoredPosition = position;
            berth.sizeDelta = new Vector2(320f, 420f);
            hull.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, new Vector2(100f, 145f));
            AddSolarisMedallion(berth, sealHeight, sealDiameter);

            Button button = hull.gameObject.AddComponent<Button>();
            button.targetGraphic = hull;
            button.onClick.AddListener(() => OpenCouncilDossier(officer, title, callsign, history, assetRole));

            TMP_Text label = CreateText(berth, "Office", title, 27f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(label.rectTransform, new Vector2(-.2f, -.1f), new Vector2(1.2f, 0f));
            label.color = Gold;
        }

        private void OpenCouncilDossier(string officer, string title, string callsign, string history, string assetRole)
        {
            if (councilWindow == null)
            {
                councilWindow = DLWObjectWindowUi.Frame(safeAreaRoot, "ImperialCouncilDossier",
                    "ИМПЕРСКИЙ СОВЕТ", () => councilWindow.gameObject.SetActive(false));
                councilTitle = DLWObjectWindowUi.Label(councilWindow, "Officer", "", 30f,
                    new Vector2(.05f, .77f), new Vector2(.95f, .88f));
                RectTransform dossier = new GameObject("Dossier", typeof(RectTransform)).GetComponent<RectTransform>();
                dossier.SetParent(councilWindow, false);
                SetAnchors(dossier, new Vector2(.035f, .18f), new Vector2(.965f, .76f));
                councilDossier = DLWObjectWindowUi.ScrollText(dossier, "OfficerDossier");
                councilAction = DLWObjectWindowUi.Button(councilWindow, "CouncilAction", "",
                    OpenCouncilSection, new Vector2(.05f, .06f), new Vector2(.39f, .16f));
                councilStatus = DLWObjectWindowUi.Label(councilWindow, "OrderStatus", "", 20f,
                    new Vector2(.42f, .06f), new Vector2(.95f, .16f));
            }
            (string section, string caption) = assetRole switch
            {
                "treasurer" => ("ЗАПАСЫ", "СВОДКА ЗАПАСОВ"),
                "marshal" => ("СЕКТОРА", "СЕКТОРА И ПРИКАЗЫ ФЛОТУ"),
                _ => ("ПЕРСОНАЛ", "СВОДКА ПЕРСОНАЛА")
            };
            councilSection = section;
            councilAction.GetComponentInChildren<TMP_Text>().text = caption;
            councilStatus.text = "";
            councilTitle.text = officer + " · " + title;
            councilDossier.text = "Личная капсула «" + callsign + "»\nИмперская цитадель, сектор №1\n\n" + history;
            councilWindow.SetAsLastSibling();
            councilWindow.gameObject.SetActive(true);
            councilDossier.GetComponentInParent<ScrollRect>().verticalNormalizedPosition = 1f;
        }

        private void OpenCouncilSection() => OpenControlCenter(councilSection, councilWindow, councilStatus);

        private void OpenControlCenter(string section, RectTransform source, TMP_Text status)
        {
            var controlCenter = FindAnyObjectByType<DLWImperialControlCenterRuntime>();
            if (controlCenter != null && controlCenter.TryOpenFromPalace(section))
            {
                source.gameObject.SetActive(false);
                return;
            }

            status.text = "Нужна подтверждённая сессия разработчика и готовый Контрольный центр.";
        }

        private void BuildEmperorShip()
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(EmperorShipResourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Emperor ship sprite is missing: " + EmperorShipResourcePath);
                return;
            }

            Image hull = CreateImage(worldObjectsRoot, "ImperialEmperorAeon01", Color.white);
            hull.sprite = sprite;
            hull.preserveAspect = true;
            RectTransform berth = hull.rectTransform;
            berth.anchorMin = berth.anchorMax = berth.pivot = new Vector2(.5f, .5f);
            berth.anchoredPosition = new Vector2(2250f, 850f);
            berth.sizeDelta = new Vector2(510f, 680f);

            Button button = hull.gameObject.AddComponent<Button>();
            button.targetGraphic = hull;
            button.onClick.AddListener(OpenEmperorShipWindow);
            hull.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, new Vector2(185f, 270f));

            AddSolarisMedallion(berth, -36.3f, 70f);

            TMP_Text label = CreateText(berth, "Callsign", EmperorShipName, 36f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(label.rectTransform, new Vector2(0f, -.12f), new Vector2(1f, 0f));
            label.color = Gold;
        }

        private static void AddSolarisMedallion(RectTransform hull, float height, float diameter)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(SolarisMedallionResourcePath);
            if (sprite == null)
                return;

            Image medallion = CreateImage(hull, "CanonicalSolarisMedallion", Color.white);
            medallion.sprite = sprite;
            medallion.preserveAspect = true;
            medallion.raycastTarget = false;
            RectTransform seal = medallion.rectTransform;
            seal.anchorMin = seal.anchorMax = seal.pivot = new Vector2(.5f, .5f);
            seal.anchoredPosition = new Vector2(0f, height);
            seal.sizeDelta = Vector2.one * diameter;
        }

        private void OpenEmperorShipWindow()
        {
            if (emperorShipWindow == null)
            {
                emperorShipWindow = DLWObjectWindowUi.Frame(safeAreaRoot, "EmperorShipWindow",
                    EmperorShipName + " · ЛИЧНОЕ СУДНО ИМПЕРАТОРА", () => emperorShipWindow.gameObject.SetActive(false));
                RectTransform dossier = new GameObject("Dossier", typeof(RectTransform)).GetComponent<RectTransform>();
                dossier.SetParent(emperorShipWindow, false);
                SetAnchors(dossier, new Vector2(.035f, .18f), new Vector2(.965f, .86f));
                DLWObjectWindowUi.Button(emperorShipWindow, "ImperialBriefing", "ДОНЕСЕНИЯ СОВЕТА",
                    () => OpenControlCenter("СОВЕТ", emperorShipWindow, emperorShipStatus),
                    new Vector2(.05f, .06f), new Vector2(.39f, .16f));
                emperorShipStatus = DLWObjectWindowUi.Label(emperorShipWindow, "BriefingStatus", "", 20f,
                    new Vector2(.42f, .06f), new Vector2(.95f, .16f));
                DLWObjectWindowUi.ScrollText(dossier, "ImperialDossier").text =
                    EmperorName + "\nПервый Император Солариса, Хранитель Разлома\n\n" +
                    "Во время восстановления Солариса Темпориан велел собрать личное судно вокруг уцелевшего " +
                    "командного ядра старой дворцовой эскадры. На первом выходе «Эон» восстановил связь " +
                    "Цитадели с отрезанными секторами.\n\n" +
                    "Теперь с его борта Император принимает донесения и координирует восстановление " +
                    "Империи, укрепление её промышленности и создание военного флота. " +
                    "Постоянная стоянка — Имперская цитадель, сектор №1.";
            }
            emperorShipStatus.text = "";
            emperorShipWindow.SetAsLastSibling();
            emperorShipWindow.gameObject.SetActive(true);
        }

        private void BuildImperialCitadel()
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(CitadelResourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Imperial Citadel sprite is missing: " + CitadelResourcePath);
                return;
            }

            RectTransform citadelRoot = new GameObject("ImperialCitadel", typeof(RectTransform)).GetComponent<RectTransform>();
            citadelRoot.SetParent(worldObjectsRoot, false);
            citadelRoot.anchorMin = new Vector2(0.5f, 0.5f);
            citadelRoot.anchorMax = new Vector2(0.5f, 0.5f);
            citadelRoot.pivot = new Vector2(0.5f, 0.5f);
            citadelRoot.anchoredPosition = Vector2.zero;
            citadelRoot.sizeDelta = new Vector2(3900f, 3250f);

            Image body = CreateImage(citadelRoot, "CitadelBody", Color.white);
            body.sprite = sprite;
            body.preserveAspect = true;
            body.raycastTarget = false;
            Stretch(body.rectTransform);

            // Несколько эллиптических зон повторяют массивные части силуэта,
            // оставляя прозрачные промежутки между внешними причалами проходимыми.
            CreateCitadelObstacle(citadelRoot, "CoreCollision", Vector2.zero, new Vector2(760f, 720f));
            CreateCitadelObstacle(citadelRoot, "LeftBastionCollision", new Vector2(-1230f, 0f), new Vector2(560f, 500f));
            CreateCitadelObstacle(citadelRoot, "RightBastionCollision", new Vector2(1230f, 0f), new Vector2(560f, 500f));
            CreateCitadelObstacle(citadelRoot, "UpperKeepCollision", new Vector2(0f, 940f), new Vector2(540f, 520f));
            CreateCitadelObstacle(citadelRoot, "LowerKeepCollision", new Vector2(0f, -980f), new Vector2(480f, 480f));
        }

        private static void CreateCitadelObstacle(RectTransform parent, string name, Vector2 position, Vector2 halfSize)
        {
            RectTransform obstacleRoot = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            obstacleRoot.SetParent(parent, false);
            obstacleRoot.anchorMin = new Vector2(0.5f, 0.5f);
            obstacleRoot.anchorMax = new Vector2(0.5f, 0.5f);
            obstacleRoot.pivot = new Vector2(0.5f, 0.5f);
            obstacleRoot.anchoredPosition = position;
            obstacleRoot.sizeDelta = halfSize * 2f;
            obstacleRoot.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, halfSize);
        }

        private void BuildHeader()
        {
            Image header = CreatePanel(safeAreaRoot, "PalaceHeader", new Color(0.012f, 0.024f, 0.04f, 0.96f), Violet);
            SetAnchors(header.rectTransform, new Vector2(0.018f, 0.905f), new Vector2(0.982f, 0.982f));
            TMP_Text title = CreateText(header.rectTransform, "Title", "ЦЕНТРАЛЬНОЕ ПРОСТРАНСТВО  ·  ИМПЕРСКАЯ ЦИТАДЕЛЬ", 22f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(title.rectTransform, new Vector2(0.18f, 0.12f), new Vector2(0.77f, 0.88f));
            title.color = Ivory;
            TMP_Text cluster = CreateText(header.rectTransform, "Cluster", "ЛОКАЦИЯ 1  ·  DLW.IMPERIAL_CITADEL", 13f, FontStyles.Bold, TextAlignmentOptions.Right);
            SetAnchors(cluster.rectTransform, new Vector2(0.71f, 0.12f), new Vector2(0.98f, 0.88f));
            cluster.color = new Color(0.76f, 0.54f, 1f, 1f);
        }

        private void BuildRoutes()
        {
            Button diplomatic = CreateButton(safeAreaRoot, "ToDiplomaticDistrict", "↑  ИМПЕРСКАЯ КАНЦЕЛЯРИЯ  ·  5", new Color(0.07f, 0.17f, 0.28f, 0.96f), Ivory, EnterDiplomaticDistrict, 15f);
            SetAnchors(diplomatic.image.rectTransform, new Vector2(0.04f, 0.46f), new Vector2(0.265f, 0.565f));

            Button garrison = CreateButton(safeAreaRoot, "ToImperialGarrison", "ГАРНИЗОН ИМПЕРИИ  ·  23  →", new Color(0.23f, 0.09f, 0.065f, 0.96f), Ivory, EnterGarrison, 15f);
            SetAnchors(garrison.image.rectTransform, new Vector2(0.74f, 0.46f), new Vector2(0.96f, 0.565f));

            Button military = CreateButton(safeAreaRoot, "ToMilitaryDistrict", "↓  ВОЕННЫЙ КОМПЛЕКС  ·  4", new Color(0.24f, 0.1f, 0.07f, 0.95f), Ivory, EnterMilitaryDistrict, 15f);
            SetAnchors(military.image.rectTransform, new Vector2(0.41f, 0.055f), new Vector2(0.59f, 0.15f));
        }

        private void BuildRearBoundary()
        {
            Image boundary = CreatePanel(safeAreaRoot, "RearCityWall", new Color(0.12f, 0.1f, 0.15f, 0.84f), Violet);
            SetAnchors(boundary.rectTransform, new Vector2(0.39f, 0.765f), new Vector2(0.62f, 0.83f));
            TMP_Text label = CreateText(boundary.rectTransform, "Label", "СТЕНА ЗА ЗАМКОМ  ·  КОНЕЦ СТОЛИЦЫ", 13f, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(label.rectTransform, new Vector2(8f, 4f), new Vector2(-8f, -4f));
            label.color = Ivory;
        }

        private void BuildPalaceStatus()
        {
            Image panel = CreatePanel(safeAreaRoot, "PalaceStatus", new Color(0.95f, 0.91f, 0.8f, 0.92f), Violet);
            SetAnchors(panel.rectTransform, new Vector2(0.315f, 0.185f), new Vector2(0.685f, 0.29f));
            TMP_Text label = CreateText(panel.rectTransform, "Label", "ГЛАВНЫЙ ЗАМОК СТОЛИЦЫ  ·  ИМПЕРСКАЯ ВЛАСТЬ", 13f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(label.rectTransform, new Vector2(0.04f, 0.57f), new Vector2(0.96f, 0.87f));
            label.color = new Color(0.42f, 0.25f, 0.62f, 1f);
            TMP_Text body = CreateText(panel.rectTransform, "Body", "За замком проходит глухая стена. Доступ в столицу открыт только через боковые и нижние районы.", 16f, FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchors(body.rectTransform, new Vector2(0.05f, 0.1f), new Vector2(0.95f, 0.57f));
            body.color = Ink;
        }

        private static void EnterDiplomaticDistrict() => LoadScene(DynastyDistrictCatalog.DiplomaticDistrictScene);
        private static void EnterGarrison() => LoadScene(DynastyDistrictCatalog.ImperialGarrisonScene);
        private static void EnterMilitaryDistrict() => LoadScene(DynastyDistrictCatalog.MilitaryDistrictScene);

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
            GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            imageObject.transform.SetParent(parent, false);
            Image image = imageObject.GetComponent<Image>();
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

        private static Button CreateButton(Transform parent, string name, string label, Color background, Color foreground, UnityEngine.Events.UnityAction action, float fontSize)
        {
            Image image = CreatePanel(parent, name, background, new Color(foreground.r, foreground.g, foreground.b, 0.86f));
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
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
}
