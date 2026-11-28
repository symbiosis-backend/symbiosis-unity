using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWGateGuardBootstrap : MonoBehaviour
    {
        private const string SceneName = "DLW_GateGuard";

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
            if (scene.name != SceneName || FindAnyObjectByType<DLWGateGuardBootstrap>(FindObjectsInactive.Include) != null)
                return;
            GameObject root = new GameObject("DLW_GateGuardRuntime");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<DLWGateGuardBootstrap>().Initialize();
        }

        private void Initialize()
        {
            SceneOrientationPolicy.ApplyLandscapeOnly();
            if (EventSystem.current == null && FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            gameObject.AddComponent<DLWGateGuardController>();
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWGateGuardController : MonoBehaviour
    {
        private const string GuardSceneName = "DLW_GateGuard";
        private const string ModuleResourcePath = "DynastyLegacy/dlw_gate_defense_outpost_v1";
        private const string HangarResourcePath = "DynastyLegacy/dlw_env_military_interceptor_hangar_v3";
        private static readonly Color Ice = new Color(0.2f, 0.88f, 1f, 1f);
        private static readonly Color Gold = new Color(1f, 0.68f, 0.2f, 1f);
        private RectTransform safeAreaRoot;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;
        private bool isLeftGuard;

        private void Awake()
        {
            isLeftGuard = PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey,
                DynastyOrbitCatalog.LeftGuardEntryId) == DynastyOrbitCatalog.LeftGuardEntryId;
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
            GameObject canvasObject = new GameObject("DLWGateGuardCanvas", typeof(RectTransform), typeof(Canvas),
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
            Image backdrop = CreateImage(canvasRect, "GuardSpaceBackdrop", Color.white);
            DLWOrbitalSceneLayout.ApplySharedBackground(backdrop);
            Stretch(backdrop.rectTransform);

            RectTransform worldRoot = DLWOrbitalSceneLayout.CreateWorldObjectsRoot(canvasRect, null);
            safeAreaRoot = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            safeAreaRoot.SetParent(canvasRect, false);
            Stretch(safeAreaRoot);

            BuildHeader();
            BuildPatrolOutpost(worldRoot);
            BuildArgusDefenseGarrison(worldRoot);
            DLWPlayerCapsuleController.Create(worldRoot);
            DLWOrbitalTransitSystem.Create(worldRoot, safeAreaRoot, GuardSceneName);
            DLWOrbitalZoomController.Create(worldRoot, safeAreaRoot);
            DLWImperialTeleportNetwork.Create(worldRoot, safeAreaRoot,
                isLeftGuard ? DynastyOrbitCatalog.LeftGuardEntryId : DynastyOrbitCatalog.RightGuardEntryId,
                new Vector2(isLeftGuard ? 4550f : -4550f, 0f), 940f);
            BuildContextCaption();
            safeAreaRoot.SetAsLastSibling();
        }

        private void BuildPatrolOutpost(RectTransform worldRoot)
        {
            string label = isLeftGuard
                ? "ИМПЕРСКИЙ ПАТРУЛЬНЫЙ АВАНПОСТ  ·  " + DynastyOrbitCatalog.LeftGuardDisplayName
                : "ИМПЕРСКИЙ ПАТРУЛЬНЫЙ АВАНПОСТ  ·  " + DynastyOrbitCatalog.RightGuardDisplayName;
            DLWImperialPatrolOutpostRuntime.Create(worldRoot, "ImperialPatrolOutpost", label,
                isLeftGuard ? "DLW24L.PatrolOutpost" : "DLW24P.PatrolOutpost",
                new Vector2(0f, 430f), new Vector2(1040f, 1010f), Vector2.down,
                isLeftGuard ? 0.35f : 1.65f);
        }

        private void BuildArgusDefenseGarrison(RectTransform worldRoot)
        {
            string sector = isLeftGuard
                ? DynastyOrbitCatalog.LeftGuardDisplayName
                : DynastyOrbitCatalog.RightGuardDisplayName;
            DLWArgusDefenseGarrisonRuntime.Create(worldRoot,
                "ИМПЕРСКИЙ ГАРНИЗОН ARGUS  ·  " + sector,
                isLeftGuard ? "DLW24L" : "DLW24P",
                new Vector2(isLeftGuard ? 1680f : -1680f, -720f),
                new Vector2(940f, 940f),
                isLeftGuard ? Vector2.left : Vector2.right,
                isLeftGuard ? 0.31f : 0.44f);
        }

        private void BuildHeader()
        {
            string title = isLeftGuard ? DynastyOrbitCatalog.LeftGuardDisplayName : DynastyOrbitCatalog.RightGuardDisplayName;
            TMP_Text header = CreateText(safeAreaRoot, "Title", title, 22f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(header.rectTransform, new Vector2(0.3f, 0.94f), new Vector2(0.7f, 0.985f));
            header.color = new Color(0.92f, 0.95f, 0.98f, 1f);
        }

        private void BuildContextCaption()
        {
            string text = isLeftGuard
                ? "ЗАПАДНЫЙ АГРАРНЫЙ КОРИДОР  ·  БИОМАССА  ·  БЫСТРОЕ РЕАГИРОВАНИЕ"
                : "ВОСТОЧНЫЙ РЕСУРСНЫЙ КОРИДОР  ·  РУДА  ·  ПРОМЫШЛЕННЫЕ МАРШРУТЫ";
            TMP_Text caption = CreateText(safeAreaRoot, "GuardRole", text, 13f, FontStyles.Bold,
                TextAlignmentOptions.Center);
            SetAnchors(caption.rectTransform, new Vector2(0.22f, 0.885f), new Vector2(0.78f, 0.925f));
            caption.color = new Color(Ice.r, Ice.g, Ice.b, 0.82f);
        }

        private void BuildFortress(RectTransform worldRoot)
        {
            Sprite module = global::DownloadedResources.Load<Sprite>(ModuleResourcePath);
            Sprite hangar = global::DownloadedResources.Load<Sprite>(HangarResourcePath);

            string stationLabel = isLeftGuard
                ? "ПАТРУЛЬНАЯ СТАНЦИЯ ЗАПАДНОГО КОРИДОРА"
                : "ТАМОЖЕННО-ПАТРУЛЬНАЯ СТАНЦИЯ";
            CreateFortressObject(worldRoot, "GuardPatrolStation", stationLabel,
                new Vector2(0f, 120f), new Vector2(1180f, 1180f), hangar, new Vector2(430f, 420f), Gold, 0.2f);
            CreateFortressObject(worldRoot, "LeftDefenseBattery", "ЗАЩИТНАЯ БАТАРЕЯ L",
                new Vector2(-1580f, 260f), new Vector2(560f, 820f), module, new Vector2(205f, 300f), Ice, 1.1f);
            CreateFortressObject(worldRoot, "RightDefenseBattery", "ЗАЩИТНАЯ БАТАРЕЯ R",
                new Vector2(1580f, 260f), new Vector2(560f, 820f), module, new Vector2(205f, 300f), Ice, 2.4f);

            RectTransform hangarRoot = worldRoot.Find("GuardPatrolStation") as RectTransform;
            if (hangarRoot != null)
            {
                RectTransform spawn = new GameObject("PatrolLaunchPoint", typeof(RectTransform)).GetComponent<RectTransform>();
                spawn.SetParent(hangarRoot, false);
                spawn.anchorMin = spawn.anchorMax = new Vector2(0.5f, 1f);
                spawn.pivot = new Vector2(0.5f, 0.5f);
                spawn.anchoredPosition = new Vector2(0f, 95f);
                spawn.sizeDelta = new Vector2(24f, 24f);
                spawn.gameObject.AddComponent<DLWMilitaryUnitSpawnPoint>().Configure(
                    isLeftGuard ? "DLW24L.PatrolHangar" : "DLW24P.PatrolHangar", Vector2.up);
            }

            BuildInspectionZone(worldRoot);
        }

        private void CreateFortressObject(RectTransform parent, string name, string labelValue, Vector2 position,
            Vector2 size, Sprite sprite, Vector2 collisionHalfSize, Color accent, float phase)
        {
            RectTransform root = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = position;
            root.sizeDelta = size;
            Image aura = CreateImage(root, "ShieldAura", new Color(accent.r, accent.g, accent.b, 0.1f));
            aura.sprite = sprite;
            aura.preserveAspect = true;
            aura.raycastTarget = false;
            Stretch(aura.rectTransform, new Vector2(-34f, -34f), new Vector2(34f, 34f));
            Image body = CreateImage(root, "FortressBody", Color.white);
            body.sprite = sprite;
            body.preserveAspect = true;
            body.raycastTarget = false;
            Stretch(body.rectTransform);
            TMP_Text label = CreateText(root, "Label", labelValue, 13f, FontStyles.Bold, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(0f, -12f);
            label.rectTransform.sizeDelta = new Vector2(Mathf.Max(440f, size.x), 36f);
            label.color = new Color(accent.r, accent.g, accent.b, 0.88f);
            root.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, collisionHalfSize);
            root.gameObject.AddComponent<DLWFloatingObjectMotion>().Configure(4f, 0.2f, phase);
        }

        private void BuildInspectionZone(RectTransform parent)
        {
            RectTransform zone = new GameObject("ShipInspectionZone", typeof(RectTransform)).GetComponent<RectTransform>();
            zone.SetParent(parent, false);
            zone.anchorMin = zone.anchorMax = new Vector2(0.5f, 0.5f);
            zone.pivot = new Vector2(0.5f, 0.5f);
            zone.anchoredPosition = new Vector2(0f, -880f);
            zone.sizeDelta = new Vector2(1420f, 260f);
            Image scanField = CreateImage(zone, "InspectionScanField", new Color(Ice.r, Ice.g, Ice.b, 0.045f));
            Stretch(scanField.rectTransform);
            TMP_Text label = CreateText(zone, "InspectionLabel", "ЗОНА ПРОВЕРКИ КОРАБЛЕЙ", 13f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(label.rectTransform);
            label.color = new Color(Ice.r, Ice.g, Ice.b, 0.72f);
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

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            item.transform.SetParent(parent, false);
            Image image = item.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size,
            FontStyles style, TextAlignmentOptions alignment)
        {
            GameObject item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            item.transform.SetParent(parent, false);
            TextMeshProUGUI text = item.GetComponent<TextMeshProUGUI>();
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
}
