using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal static class DLWVirtualShipControls
    {
        internal static Vector2 Movement { get; private set; }
        internal static Vector2 Aim { get; private set; }

        internal static void SetMovement(Vector2 value) => Movement = Vector2.ClampMagnitude(value, 1f);
        internal static void SetAim(Vector2 value) => Aim = Vector2.ClampMagnitude(value, 1f);
        internal static void ResetInput() { Movement = Vector2.zero; Aim = Vector2.zero; }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWControlSettingsRuntime : MonoBehaviour
    {
        private static readonly Color Cyan = new Color(.28f, .9f, 1f, 1f);
        private static readonly Color Gold = new Color(.92f, .71f, .3f, 1f);
        private static readonly Color Ink = new Color(.86f, .92f, .96f, 1f);
        private readonly Button[] styleButtons = new Button[3];
        private readonly TMP_Text[] styleTitles = new TMP_Text[3];
        private readonly TMP_Text[] styleHints = new TMP_Text[3];
        private Button swapButton;
        private TMP_Text swapLabel;
        private DLWVirtualJoystick leftJoystick;
        private DLWVirtualJoystick rightJoystick;
        private RectTransform controlsOverlay;

        internal static void Create(RectTransform safeArea)
        {
            if (safeArea == null) return;
            DLWCollapsibleHudColumns.Create(safeArea);
            if (DLWCollapsibleHudColumns.FindPanel(safeArea, "ControlsPanel") != null) return;
            EnsureSettings();
            RectTransform panel = new GameObject("ControlsPanel", typeof(RectTransform)).GetComponent<RectTransform>();
            panel.SetParent(safeArea, false);
            DLWControlSettingsRuntime runtime = panel.gameObject.AddComponent<DLWControlSettingsRuntime>();
            runtime.Build(panel, safeArea);
            DLWCollapsibleHudColumns.RegisterLocalizedPanel(safeArea, panel, "Управление", "dlw.hud.controls");
        }

        private void Build(RectTransform panel, RectTransform safeArea)
        {
            CreateStyleButton(panel, ShipControlStyle.Direct, 0f, out styleButtons[0], out styleTitles[0], out styleHints[0]);
            CreateStyleButton(panel, ShipControlStyle.TapToMove, -59f, out styleButtons[1], out styleTitles[1], out styleHints[1]);
            CreateStyleButton(panel, ShipControlStyle.TwinStick, -118f, out styleButtons[2], out styleTitles[2], out styleHints[2]);

            Image swapImage = MakePanel(panel, "SwapJoysticks");
            swapButton = swapImage.gameObject.AddComponent<Button>();
            swapButton.targetGraphic = swapImage;
            swapButton.onClick.AddListener(SwapJoysticks);
            Place(swapImage.rectTransform, new Vector2(0f, -180f), new Vector2(336f, 42f));
            swapLabel = MakeText(swapImage.transform, "Label", string.Empty, 12f, Gold,
                TextAlignmentOptions.Center);
            Stretch(swapLabel.rectTransform, new Vector2(10f, 2f), new Vector2(-10f, -2f));

            controlsOverlay = new GameObject("TwinStickControls", typeof(RectTransform)).GetComponent<RectTransform>();
            controlsOverlay.SetParent(safeArea, false);
            Stretch(controlsOverlay, Vector2.zero, Vector2.zero);
            leftJoystick = DLWVirtualJoystick.Create(controlsOverlay, "LeftJoystick", true);
            rightJoystick = DLWVirtualJoystick.Create(controlsOverlay, "RightJoystick", false);
            controlsOverlay.gameObject.SetActive(false);
            Refresh();
        }

        private void CreateStyleButton(Transform parent, ShipControlStyle style, float y,
            out Button button, out TMP_Text title, out TMP_Text hint)
        {
            Image image = MakePanel(parent, style + "ControlStyle");
            button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => SelectStyle(style));
            Place(image.rectTransform, new Vector2(0f, y), new Vector2(336f, 54f));
            title = MakeText(image.transform, "Title", string.Empty, 13f, Ink, TextAlignmentOptions.MidlineLeft);
            Place(title.rectTransform, new Vector2(15f, -5f), new Vector2(306f, 22f));
            title.fontStyle = FontStyles.Bold;
            hint = MakeText(image.transform, "Hint", string.Empty, 10f, new Color(.62f, .73f, .78f, 1f),
                TextAlignmentOptions.MidlineLeft);
            Place(hint.rectTransform, new Vector2(15f, -27f), new Vector2(306f, 20f));
            hint.enableAutoSizing = true;
            hint.fontSizeMin = 8f;
            hint.fontSizeMax = 10f;
        }

        private void SelectStyle(ShipControlStyle style)
        {
            EnsureSettings();
            AppSettings.I?.SetShipControlStyle(style);
            AppSettings.I?.VibrateLight();
            Refresh();
        }

        private void SwapJoysticks()
        {
            EnsureSettings();
            if (AppSettings.I == null) return;
            AppSettings.I.SetShipControlsSwapped(!AppSettings.I.ShipControlsSwapped);
            AppSettings.I.VibrateLight();
            Refresh();
        }

        private void OnEnable()
        {
            AppSettings.OnShipControlStyleChanged += OnStyleChanged;
            AppSettings.OnShipControlsSwappedChanged += OnSwapChanged;
            AppSettings.OnLanguageChanged += OnLanguageChanged;
            Refresh();
        }

        private void OnDisable()
        {
            AppSettings.OnShipControlStyleChanged -= OnStyleChanged;
            AppSettings.OnShipControlsSwappedChanged -= OnSwapChanged;
            AppSettings.OnLanguageChanged -= OnLanguageChanged;
            if (controlsOverlay != null) controlsOverlay.gameObject.SetActive(false);
            ResetJoysticks();
        }

        private void Update()
        {
            if (controlsOverlay == null) return;
            bool visible = DLWCollapsibleHudColumns.AllowsWorldControls(gameObject.scene) &&
                AppSettings.I != null && AppSettings.I.ShipControlStyle == ShipControlStyle.TwinStick &&
                !DLWCharacterQuickSlotsRuntime.IsMenuOverlayOpen && !DLWGameplayModalGuard.HasVisibleModal;
            if (controlsOverlay.gameObject.activeSelf != visible)
            {
                controlsOverlay.gameObject.SetActive(visible);
                if (!visible) ResetJoysticks();
            }
        }

        private void OnStyleChanged(ShipControlStyle style) { ResetJoysticks(); Refresh(); }
        private void OnSwapChanged(bool swapped) { ResetJoysticks(); Refresh(); }
        private void OnLanguageChanged(GameLanguage language) => Refresh();

        private void ResetJoysticks()
        {
            leftJoystick?.ResetValue();
            rightJoystick?.ResetValue();
            DLWVirtualShipControls.ResetInput();
        }

        private void Refresh()
        {
            if (AppSettings.I == null || styleButtons[0] == null) return;
            string[] titleKeys = { "dlw.controls.direct", "dlw.controls.tap", "dlw.controls.twin" };
            string[] hintKeys = { "dlw.controls.direct_hint", "dlw.controls.tap_hint", "dlw.controls.twin_hint" };
            for (int i = 0; i < styleButtons.Length; i++)
            {
                bool selected = (int)AppSettings.I.ShipControlStyle == i;
                styleButtons[i].image.color = selected
                    ? new Color(.055f, .19f, .23f, .98f) : new Color(.025f, .065f, .09f, .94f);
                styleTitles[i].text = GameLocalization.Text(titleKeys[i]);
                styleTitles[i].color = selected ? Cyan : Ink;
                styleHints[i].text = GameLocalization.Text(hintKeys[i]);
            }
            bool twin = AppSettings.I.ShipControlStyle == ShipControlStyle.TwinStick;
            swapButton.interactable = twin;
            swapButton.image.color = twin ? new Color(.14f, .105f, .04f, .96f) : new Color(.04f, .055f, .065f, .75f);
            swapLabel.text = GameLocalization.Text("dlw.controls.swap") + "\n" +
                GameLocalization.Text(AppSettings.I.ShipControlsSwapped ? "dlw.controls.left_fire" : "dlw.controls.left_move") +
                "  ·  " + GameLocalization.Text(AppSettings.I.ShipControlsSwapped ? "dlw.controls.right_move" : "dlw.controls.right_fire");
            leftJoystick?.RefreshRole();
            rightJoystick?.RefreshRole();
        }

        private static void EnsureSettings()
        {
            if (AppSettings.I == null) new GameObject("AppSettings").AddComponent<AppSettings>();
        }

        private static Image MakePanel(Transform parent, string name)
        {
            Image image = DLWMarketUi.CreatePanel(parent, name, new Color(.025f, .065f, .09f, .94f),
                new Color(.22f, .56f, .66f, .72f));
            // DLWMarketUi panels are decorative by default. These panels back actual Buttons,
            // so they must participate in GraphicRaycaster hit testing.
            image.raycastTarget = true;
            DLWPhoneHudStyle.ApplyGlass(image, true);
            return image;
        }

        private static TMP_Text MakeText(Transform parent, string name, string value, float size, Color color,
            TextAlignmentOptions alignment)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            TMP_Text text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = value; text.fontSize = size; text.color = color; text.alignment = alignment;
            text.raycastTarget = false; MainLobbyButtonStyle.ApplyFont(text); return text;
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position; rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = min; rect.offsetMax = max;
        }
    }

    internal sealed class DLWVirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private const float Radius = 62f;
        private bool isLeft;
        private int pointerId = int.MinValue;
        private RectTransform root;
        private RectTransform knob;
        private TMP_Text label;

        internal static DLWVirtualJoystick Create(RectTransform parent, string name, bool left)
        {
            Image baseImage = DLWMarketUi.CreatePanel(parent, name, new Color(.015f, .05f, .075f, .42f),
                new Color(.3f, .86f, .96f, .72f));
            // The joystick handles pointer events on this same object.
            baseImage.raycastTarget = true;
            RectTransform rect = baseImage.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(left ? 0f : 1f, 0f);
            rect.anchoredPosition = new Vector2(left ? 112f : -112f, 116f);
            rect.sizeDelta = new Vector2(164f, 164f);
            DLWPhoneHudStyle.ApplyGlass(baseImage, true);
            DLWVirtualJoystick joystick = rect.gameObject.AddComponent<DLWVirtualJoystick>();
            joystick.isLeft = left; joystick.root = rect;

            Image knobImage = DLWMarketUi.CreatePanel(rect, "Knob", new Color(.12f, .7f, .82f, .62f),
                new Color(.62f, .95f, 1f, .9f));
            joystick.knob = knobImage.rectTransform;
            joystick.knob.anchorMin = joystick.knob.anchorMax = joystick.knob.pivot = new Vector2(.5f, .5f);
            joystick.knob.anchoredPosition = Vector2.zero;
            joystick.knob.sizeDelta = new Vector2(66f, 66f);
            knobImage.raycastTarget = false;

            RectTransform labelRect = new GameObject("Role", typeof(RectTransform)).GetComponent<RectTransform>();
            labelRect.SetParent(rect, false);
            labelRect.anchorMin = new Vector2(0f, 1f); labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(4f, -25f); labelRect.offsetMax = new Vector2(-4f, -4f);
            joystick.label = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
            joystick.label.fontSize = 11f; joystick.label.fontStyle = FontStyles.Bold;
            joystick.label.alignment = TextAlignmentOptions.Center; joystick.label.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(joystick.label);
            joystick.RefreshRole();
            return joystick;
        }

        internal void RefreshRole()
        {
            if (label == null || AppSettings.I == null) return;
            bool movement = isLeft != AppSettings.I.ShipControlsSwapped;
            label.text = movement ? GameLocalization.Text("dlw.controls.left_move").Split(':')[1].Trim()
                : GameLocalization.Text("dlw.controls.right_fire").Split(':')[1].Trim();
            label.color = movement ? new Color(.35f, .92f, 1f, 1f) : new Color(1f, .67f, .35f, 1f);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (pointerId != int.MinValue) return;
            pointerId = eventData.pointerId;
            UpdatePointer(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (pointerId == eventData.pointerId) UpdatePointer(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (pointerId != eventData.pointerId) return;
            ResetValue();
        }

        internal void ResetValue()
        {
            pointerId = int.MinValue;
            if (knob != null) knob.anchoredPosition = Vector2.zero;
            SetValue(Vector2.zero);
        }

        private void UpdatePointer(PointerEventData eventData)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, eventData.position,
                eventData.pressEventCamera, out Vector2 point)) return;
            Vector2 value = Vector2.ClampMagnitude(point / Radius, 1f);
            knob.anchoredPosition = value * Radius;
            SetValue(value);
        }

        private void SetValue(Vector2 value)
        {
            bool movement = AppSettings.I == null || isLeft != AppSettings.I.ShipControlsSwapped;
            if (movement) DLWVirtualShipControls.SetMovement(value);
            else DLWVirtualShipControls.SetAim(value);
        }
    }
}
