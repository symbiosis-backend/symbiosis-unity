using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.DynastyCards
{
    public static class DynastyCardsAccess
    {
        public const string LobbyScene = "DynastyCouncilLobby";
        public const string GameScene = "DynastyCouncilGame";

        public static bool IsVerified => ProfileService.I != null && ProfileService.I.HasVerifiedOzkullarDeveloperSession;

        public static void ApplyLandscape()
        {
            SceneOrientationPolicy.ApplyLandscapeOnly();
        }

        public static bool CanLoad(string sceneName)
        {
            return IsVerified && Application.CanStreamedLevelBeLoaded(sceneName);
        }

        public static void Load(string sceneName)
        {
            if (!IsVerified)
            {
                Debug.LogWarning("[DynastyCards] Access rejected: verified Ozkullar session is required.");
                SceneManager.LoadScene("DynastyLegacy");
                return;
            }
            ApplyLandscape();
            if (Application.CanStreamedLevelBeLoaded(sceneName))
                SceneManager.LoadScene(sceneName);
            else
                Debug.LogError("[DynastyCards] Scene is missing from Build Settings: " + sceneName);
        }
    }

    public static class DynastyCardsTheme
    {
        public static readonly Color Background = Hex("#000307");
        public static readonly Color Panel = Hex("#07111F");
        public static readonly Color PanelSoft = Hex("#0C1B2D");
        public static readonly Color Cyan = Hex("#14B8FF");
        public static readonly Color Gold = Hex("#E9B85B");
        public static readonly Color Text = Hex("#EBFAFF");
        public static readonly Color Muted = Hex("#94B7C8");
        public static readonly Color Danger = Hex("#D75B52");
        public static readonly Color Purple = Hex("#8261C9");

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString(value, out Color color);
            return color;
        }
    }

    public static class DynastyCardsUi
    {
        public static Canvas CreateCanvas(string name, Vector2 referenceResolution)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = referenceResolution;
            scaler.matchWidthOrHeight = 0.55f;
            EnsureEventSystem();
            return canvas;
        }

        public static RectTransform Panel(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            go.GetComponent<Image>().color = color;
            return rt;
        }

        public static TMP_Text Text(Transform parent, string name, string value, float size, Color color, TextAlignmentOptions alignment,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            TMP_Text text = go.GetComponent<TMP_Text>();
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            if (LocalizedTextStyle.TmpFont != null)
                text.font = LocalizedTextStyle.TmpFont;
            return text;
        }

        public static Button Button(Transform parent, string name, string label, Color background, Action onClick,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, float fontSize = 30f)
        {
            RectTransform rt = Panel(parent, name, background, anchorMin, anchorMax, offsetMin, offsetMax);
            Button button = rt.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = Color.Lerp(background, Color.white, 0.16f);
            colors.pressedColor = Color.Lerp(background, Color.black, 0.18f);
            colors.disabledColor = new Color(background.r, background.g, background.b, 0.35f);
            button.colors = colors;
            if (onClick != null)
                button.onClick.AddListener(() => onClick());
            Text(rt, "Label", label, fontSize, DynastyCardsTheme.Text, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(12f, 6f), new Vector2(-12f, -6f));
            return button;
        }

        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null)
                return;
            GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            eventSystem.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            eventSystem.AddComponent<StandaloneInputModule>();
#endif
        }
    }
}
