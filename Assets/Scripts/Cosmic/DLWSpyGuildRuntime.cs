using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWSpyGuildBootstrap : MonoBehaviour
    {
        private const string SceneName = "DLW_SpyGuild";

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
            if (scene.name != SceneName || FindAnyObjectByType<DLWSpyGuildBootstrap>(FindObjectsInactive.Include) != null)
                return;

            GameObject root = new GameObject("DLW_SpyGuildRuntime");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<DLWSpyGuildBootstrap>().Initialize();
        }

        private void Initialize()
        {
            SceneOrientationPolicy.ApplyLandscapeOnly();
            if (EventSystem.current == null && FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            gameObject.AddComponent<DLWSpyGuildController>();
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWSpyGuildController : MonoBehaviour
    {
        private const string BackgroundResourcePath = DLWOrbitalSceneLayout.SpaceBackgroundResourcePath;
        private const string ShadowsQuarterScene = "DLW_ShadowsQuarter";

        private static readonly Color Cyan = new Color(0.22f, 0.86f, 1f, 1f);
        private static readonly Color Violet = new Color(0.66f, 0.36f, 1f, 1f);
        private static readonly Color Amber = new Color(1f, 0.62f, 0.2f, 1f);

        private RectTransform safeAreaRoot;
        private RectTransform worldObjectsRoot;
        private Image entrancePulse;
        private GameObject guildNotice;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;

        private void Awake()
        {
            BuildLocation();
            ApplySafeArea(true);
        }

        private void Update()
        {
            if (entrancePulse != null)
            {
                Color color = entrancePulse.color;
                color.a = 0.08f + Mathf.PingPong(Time.unscaledTime * 0.08f, 0.11f);
                entrancePulse.color = color;
            }

            if (lastSafeArea != Screen.safeArea || lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height)
                ApplySafeArea(false);
        }

        private void BuildLocation()
        {
            GameObject canvasObject = new GameObject("DLWSpyGuildCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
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
            Image backdrop = CreateImage(canvasRect, "ShadowAlleyBackdrop", Color.white);
            backdrop.sprite = global::DownloadedResources.Load<Sprite>(BackgroundResourcePath);
            DLWOrbitalSceneLayout.ApplySharedBackground(backdrop);
            Stretch(backdrop.rectTransform);
            backdrop.raycastTarget = false;

            Image lowerShade = CreateImage(canvasRect, "LowerShade", new Color(0.004f, 0.006f, 0.012f, 0.48f));
            SetAnchors(lowerShade.rectTransform, Vector2.zero, new Vector2(1f, 0.24f));
            lowerShade.raycastTarget = false;
            entrancePulse = CreateImage(canvasRect, "SpyEntrancePulse", new Color(Violet.r, Violet.g, Violet.b, 0.12f));
            SetAnchors(entrancePulse.rectTransform, new Vector2(0.245f, 0.42f), new Vector2(0.39f, 0.7f));
            entrancePulse.raycastTarget = false;

            safeAreaRoot = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            safeAreaRoot.SetParent(canvasRect, false);
            Stretch(safeAreaRoot);
            worldObjectsRoot = DLWOrbitalSceneLayout.CreateWorldObjectsRoot(canvasRect, safeAreaRoot);
            BuildHeader();
            BuildHotspots();
            BuildGuildNotice();
        }

        private void BuildHeader()
        {
            Image header = CreatePanel(safeAreaRoot, "ShadowAlleyHeader", new Color(0.01f, 0.014f, 0.022f, 0.92f), new Color(0.35f, 0.27f, 0.48f, 0.85f));
            SetAnchors(header.rectTransform, new Vector2(0.018f, 0.9f), new Vector2(0.982f, 0.982f));
            Button back = CreateButton(header.rectTransform, "ReturnToShadowSector", "‹  В ТРУЩОБЫ", new Color(0.035f, 0.055f, 0.07f, 0.96f), Cyan, EnterShadowsQuarter, 17f);
            SetAnchors(back.image.rectTransform, new Vector2(0.012f, 0.14f), new Vector2(0.205f, 0.86f));
            TMP_Text title = CreateText(header.rectTransform, "Title", "ГИЛЬДИЯ ШПИОНОВ  ·  ВНУТРЕННИЙ УЗЕЛ", 23f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(title.rectTransform, new Vector2(0.22f, 0.12f), new Vector2(0.78f, 0.88f));
            title.color = new Color(0.91f, 0.9f, 0.96f, 1f);
            TMP_Text cluster = CreateText(header.rectTransform, "Cluster", "ОБЪЕКТ СЕКТОРА 34  ·  DLW.SPY_GUILD", 14f, FontStyles.Bold, TextAlignmentOptions.Right);
            SetAnchors(cluster.rectTransform, new Vector2(0.73f, 0.12f), new Vector2(0.98f, 0.88f));
            cluster.color = Violet;
        }

        private void BuildHotspots()
        {
            Button guild = CreateButton(worldObjectsRoot, "HiddenGuildEntrance", "СКРЫТЫЙ ВХОД", new Color(0.075f, 0.035f, 0.11f, 0.9f), Violet, InspectGuildEntrance, 16f);
            SetAnchors(guild.image.rectTransform, new Vector2(0.24f, 0.43f), new Vector2(0.405f, 0.53f));

        }

        private void BuildContextPanel()
        {
            Image panel = CreatePanel(safeAreaRoot, "AlleyContext", new Color(0.01f, 0.014f, 0.021f, 0.91f), Violet);
            SetAnchors(panel.rectTransform, new Vector2(0.18f, 0.025f), new Vector2(0.82f, 0.19f));
            TMP_Text label = CreateText(panel.rectTransform, "Label", "ВНУТРЕННЯЯ СТАНЦИЯ СЕКТОРА ТЕНЕЙ", 14f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(label.rectTransform, new Vector2(0.05f, 0.67f), new Vector2(0.95f, 0.9f));
            label.color = Amber;
            TMP_Text body = CreateText(panel.rectTransform, "Body", "За бронированными переборками анализируют сведения со всего внешнего пояса. Здесь наблюдают за каждым, но никто не признаётся, кому служит.", 18f, FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchors(body.rectTransform, new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.66f));
            body.color = new Color(0.86f, 0.88f, 0.92f, 1f);
            TMP_Text hint = CreateText(panel.rectTransform, "Hint", "Фиолетовый контур выдаёт дверь, которой будто бы нет", 13f, FontStyles.Italic, TextAlignmentOptions.Center);
            SetAnchors(hint.rectTransform, new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.25f));
            hint.color = new Color(Violet.r, Violet.g, Violet.b, 0.86f);
        }

        private void BuildGuildNotice()
        {
            Image panel = CreatePanel(safeAreaRoot, "GuildNotice", new Color(0.012f, 0.009f, 0.022f, 0.98f), Violet);
            SetAnchors(panel.rectTransform, new Vector2(0.32f, 0.3f), new Vector2(0.68f, 0.7f));
            TMP_Text title = CreateText(panel.rectTransform, "Title", "ВАС УЖЕ ЗАМЕТИЛИ", 24f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(title.rectTransform, new Vector2(0.08f, 0.68f), new Vector2(0.92f, 0.86f));
            title.color = Violet;
            TMP_Text body = CreateText(panel.rectTransform, "Body", "На двери нет вывески. Механический глаз изучает герб вашей династии. Доступ в Гильдию будет зависеть от репутации, гражданства и поручителя.", 18f, FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchors(body.rectTransform, new Vector2(0.1f, 0.31f), new Vector2(0.9f, 0.67f));
            body.color = new Color(0.88f, 0.9f, 0.94f, 1f);
            Button close = CreateButton(panel.rectTransform, "StepAway", "ОТОЙТИ ОТ ДВЕРИ", new Color(0.07f, 0.04f, 0.1f, 1f), Violet, CloseGuildNotice, 16f);
            SetAnchors(close.image.rectTransform, new Vector2(0.24f, 0.08f), new Vector2(0.76f, 0.25f));
            guildNotice = panel.gameObject;
            guildNotice.SetActive(false);
        }

        private void InspectGuildEntrance()
        {
            if (guildNotice != null)
                guildNotice.SetActive(true);
        }

        private void CloseGuildNotice()
        {
            if (guildNotice != null)
                guildNotice.SetActive(false);
        }

        private static void EnterShadowsQuarter() => LoadScene(ShadowsQuarterScene);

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
}
