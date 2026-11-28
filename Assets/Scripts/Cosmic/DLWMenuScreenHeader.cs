using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// Shared presentation-only header for menu and settings screens. The owner keeps
    /// all button callbacks and visibility decisions; this component only lays out and
    /// skins the supplied controls.
    /// </summary>
    [DefaultExecutionOrder(9000)]
    internal sealed class DLWMenuScreenHeader : MonoBehaviour
    {
        private const string BandName = "DLWSharedMenuHeaderBand";
        private const string OverlayName = "DLWSharedMenuHeaderOverlay";
        private const string TitleName = "DLWSharedMenuHeaderTitle";
        private const string SeamName = "DLWSharedMenuHeaderSeam";
        private const string OwnedPrefix = "DLWSharedMenuHeader";

        private const float HeaderHeight = 112f;
        private const float HorizontalPadding = 24f;
        private const float ControlGap = 12f;
        private const float ControlSize = 80f;
        private const float RefreshWidth = 224f;

        private static readonly Color Graphite = new Color32(0x20, 0x28, 0x29, 0xff);
        private static readonly Color Copper = new Color32(0xc4, 0x99, 0x69, 0xff);
        private static readonly Color Ivory = new Color32(0xee, 0xe1, 0xcb, 0xff);
        private static readonly Color Muted = new Color(.42f, .43f, .42f, .78f);

        private RectTransform ownerRoot;
        private TMP_Text sourceTitle;
        private Button closeButton;
        private Button backButton;
        private Button refreshButton;
        private Button utilityButton;

        private RectTransform bandRoot;
        private RectTransform overlayRoot;
        private TMP_Text headerTitle;
        private Image seam;

        private readonly List<ButtonBinding> buttonBindings = new List<ButtonBinding>(3);
        private readonly List<Transform> renderOrder = new List<Transform>(5);
        private readonly List<SiblingState> originalActionOrder = new List<SiblingState>(3);
        private bool configured;
        private bool bindingsCaptured;
        private bool sourceTitleOriginalEnabled;

        internal static DLWMenuScreenHeader Attach(RectTransform root, TMP_Text title, Button close,
            Button back = null, Button refresh = null, Button utility = null)
        {
            // Retired by user request on 2026-11-27. Keep adapters source-compatible,
            // but restore an existing instance and never create a shared header.
            if (root != null)
            {
                DLWMenuScreenHeader existing = root.GetComponent<DLWMenuScreenHeader>();
                if (existing != null) existing.enabled = false;
            }
            return null;
        }

        private void Configure(RectTransform root, TMP_Text title, Button close, Button back, Button refresh, Button utility)
        {
            bool sameBinding = ownerRoot == root && sourceTitle == title && closeButton == close &&
                               backButton == back && refreshButton == refresh && utilityButton == utility;

            if (!sameBinding)
                RestoreBindings();

            ownerRoot = root;
            sourceTitle = title;
            closeButton = close;
            backButton = back;
            refreshButton = refresh;
            utilityButton = utility;
            configured = ownerRoot != null;

            if (!configured)
                return;

            EnsureVisuals();
            if (!bindingsCaptured)
                CaptureBindings();

            if (bandRoot != null)
                bandRoot.gameObject.SetActive(true);
            if (overlayRoot != null)
                overlayRoot.gameObject.SetActive(true);

            ApplyHeader();
        }

        private void OnEnable()
        {
            // Parent activation is still in progress here. LateUpdate performs
            // presentation setup and sibling ordering after that traversal ends.
        }

        private void OnDisable()
        {
            // Unity forbids sibling changes while traversing SetActive. Keep the
            // saved order for a later explicit rebind, outside this callback.
            RestoreBindings(false);
            if (bandRoot != null)
                bandRoot.gameObject.SetActive(false);
            if (overlayRoot != null)
                overlayRoot.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (configured && ownerRoot != null)
            {
                if (bandRoot == null || overlayRoot == null || headerTitle == null)
                    EnsureVisuals();
                if (bandRoot != null && !bandRoot.gameObject.activeSelf)
                    bandRoot.gameObject.SetActive(true);
                if (overlayRoot != null && !overlayRoot.gameObject.activeSelf)
                    overlayRoot.gameObject.SetActive(true);
                ApplyHeader(true);
            }
        }

        private void OnRectTransformDimensionsChange()
        {
            // Layout callbacks may also run during activation. LateUpdate already
            // refreshes the current dimensions without mutating that traversal.
        }

        private void EnsureVisuals()
        {
            if (ownerRoot == null)
                return;

            bandRoot = EnsureRect(ownerRoot, BandName);
            Image band = bandRoot.GetComponent<Image>();
            if (band == null)
                band = bandRoot.gameObject.AddComponent<Image>();
            band.sprite = null;
            band.color = Graphite;
            band.raycastTarget = false;

            Transform seamTransform = bandRoot.Find(SeamName);
            if (seamTransform != null)
                seam = seamTransform.GetComponent<Image>();
            if (seam == null)
            {
                GameObject seamObject = new GameObject(SeamName, typeof(RectTransform),
                    typeof(CanvasRenderer), typeof(Image));
                seamObject.transform.SetParent(bandRoot, false);
                seam = seamObject.GetComponent<Image>();
            }
            seam.sprite = null;
            seam.color = new Color(Copper.r, Copper.g, Copper.b, .78f);
            seam.raycastTarget = false;

            overlayRoot = EnsureRect(ownerRoot, OverlayName);
            Transform titleTransform = overlayRoot.Find(TitleName);
            if (titleTransform != null)
                headerTitle = titleTransform.GetComponent<TMP_Text>();
            if (headerTitle == null)
            {
                GameObject titleObject = new GameObject(TitleName, typeof(RectTransform),
                    typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                titleObject.transform.SetParent(overlayRoot, false);
                headerTitle = titleObject.GetComponent<TMP_Text>();
            }

            DLWCharacterSelectionMenuSkin.ApplyFont(headerTitle);
            headerTitle.color = Ivory;
            headerTitle.fontStyle = FontStyles.Bold;
            headerTitle.fontSize = 44f;
            headerTitle.fontSizeMin = 34f;
            headerTitle.fontSizeMax = 44f;
            headerTitle.enableAutoSizing = true;
            headerTitle.alignment = TextAlignmentOptions.MidlineLeft;
            headerTitle.textWrappingMode = TextWrappingModes.NoWrap;
            headerTitle.overflowMode = TextOverflowModes.Ellipsis;
            headerTitle.raycastTarget = false;
        }

        private void CaptureBindings()
        {
            if (bindingsCaptured)
                return;

            bindingsCaptured = true;
            sourceTitleOriginalEnabled = sourceTitle != null && sourceTitle.enabled;
            if (sourceTitle != null)
                sourceTitle.enabled = false;

            buttonBindings.Clear();
            CaptureButton(backButton, HeaderControlKind.Back);
            CaptureButton(refreshButton, HeaderControlKind.Refresh);
            CaptureButton(closeButton, HeaderControlKind.Close);
            CaptureButton(utilityButton, HeaderControlKind.Utility);
            CaptureActionOrder();
        }

        private void CaptureButton(Button button, HeaderControlKind kind)
        {
            if (button == null)
                return;

            ButtonBinding binding = new ButtonBinding(button, kind);
            binding.CaptureAndApply();
            buttonBindings.Add(binding);
        }

        private void RestoreBindings(bool restoreActionOrder = true)
        {
            if (!bindingsCaptured)
            {
                if (restoreActionOrder)
                    RestoreActionOrder();
                return;
            }

            if (sourceTitle != null)
                sourceTitle.enabled = sourceTitleOriginalEnabled;

            for (int i = 0; i < buttonBindings.Count; i++)
                buttonBindings[i].Restore();
            buttonBindings.Clear();
            if (restoreActionOrder)
                RestoreActionOrder();
            bindingsCaptured = false;
        }

        private void CaptureActionOrder()
        {
            // Reopening the same window must not replace the original indices
            // with the header's temporary render order from its previous opening.
            if (originalActionOrder.Count != 0)
                return;
            CaptureActionAncestor(backButton);
            CaptureActionAncestor(refreshButton);
            CaptureActionAncestor(closeButton);
            CaptureActionAncestor(utilityButton);
        }

        private void CaptureActionAncestor(Button button)
        {
            Transform ancestor = TopLevelButtonAncestor(button);
            if (ancestor == null)
                return;
            for (int i = 0; i < originalActionOrder.Count; i++)
                if (originalActionOrder[i].Transform == ancestor)
                    return;
            originalActionOrder.Add(new SiblingState(ancestor, ancestor.GetSiblingIndex()));
        }

        private void RestoreActionOrder()
        {
            // Ascending target indices keep each following saved index stable.
            for (int i = 0; i < originalActionOrder.Count - 1; i++)
            {
                for (int j = i + 1; j < originalActionOrder.Count; j++)
                {
                    if (originalActionOrder[j].Index >= originalActionOrder[i].Index)
                        continue;
                    SiblingState swap = originalActionOrder[i];
                    originalActionOrder[i] = originalActionOrder[j];
                    originalActionOrder[j] = swap;
                }
            }
            for (int i = 0; i < originalActionOrder.Count; i++)
            {
                SiblingState state = originalActionOrder[i];
                if (state.Transform != null && state.Transform.parent == ownerRoot)
                    state.Transform.SetSiblingIndex(Mathf.Clamp(state.Index, 0, ownerRoot.childCount - 1));
            }
            originalActionOrder.Clear();
        }

        private void ApplyHeader(bool arrangeRenderOrder = false)
        {
            if (ownerRoot == null || bandRoot == null || overlayRoot == null || headerTitle == null)
                return;

            if (!bindingsCaptured)
                CaptureBindings();

            if (sourceTitle != null)
            {
                sourceTitle.enabled = false;
                if (headerTitle.text != sourceTitle.text)
                    headerTitle.text = sourceTitle.text;
            }
            else if (headerTitle.text.Length != 0)
            {
                headerTitle.text = string.Empty;
            }

            Rect safe = ResolveSafeRect(ownerRoot);
            // Every owner has a different local canvas size. Use one normalized
            // 900-high design grid instead of treating local units as screen pixels.
            float scale = Mathf.Max(.001f, safe.height / 900f);
            float padding = HorizontalPadding * scale;
            float gap = ControlGap * scale;
            float control = ControlSize * scale;
            float height = HeaderHeight * scale;
            float inset = 28f * scale;
            Rect headerRect = new Rect(safe.xMin + inset, safe.yMax - 8f * scale - height,
                Mathf.Max(1f, safe.width - inset * 2f), height);
            SetRootLocalRect(bandRoot, headerRect);
            SetRootLocalRect(overlayRoot, headerRect);
            if (arrangeRenderOrder)
                ArrangeRenderOrder();
            SetLocalRect(seam.rectTransform, new Rect(padding, 0f,
                Mathf.Max(0f, headerRect.width - padding * 2f), 1.5f * scale));
            float left = padding;
            float right = headerRect.width - padding;
            float controlY = (height - control) * .5f;
            if (backButton != null)
                PositionButton(backButton, new Rect(headerRect.xMin + left,
                    headerRect.yMin + controlY, control, control));
            left += control + gap;
            float closeLeft = right - control;
            if (closeButton != null)
                PositionButton(closeButton, new Rect(headerRect.xMin + closeLeft,
                    headerRect.yMin + controlY, control, control));
            float titleRight = closeButton != null ? closeLeft - gap : right;
            if (utilityButton != null && utilityButton.gameObject.activeSelf)
            {
                float utilityLeft = titleRight - control;
                PositionButton(utilityButton, new Rect(headerRect.xMin + utilityLeft,
                    headerRect.yMin + controlY, control, control));
                titleRight = utilityLeft - gap;
            }
            if (refreshButton != null && refreshButton.gameObject.activeSelf)
            {
                float refreshLeft = titleRight - RefreshWidth * scale;
                PositionButton(refreshButton, new Rect(headerRect.xMin + refreshLeft,
                    headerRect.yMin + controlY, RefreshWidth * scale, control));
                titleRight = refreshLeft - gap;
            }
            headerTitle.fontSize = 44f * scale;
            headerTitle.fontSizeMin = 34f * scale;
            headerTitle.fontSizeMax = 44f * scale;
            SetLocalRect(headerTitle.rectTransform, new Rect(left, controlY,
                Mathf.Max(0f, titleRight - left), control));
            for (int i = 0; i < buttonBindings.Count; i++)
                buttonBindings[i].RefreshPresentation();
        }

        private void ArrangeRenderOrder()
        {
            // The opaque band must paint above page content, while the real controls
            // must remain above the band without being reparented (their hierarchy paths
            // are used elsewhere). Move only their existing top-level ancestors.
            renderOrder.Clear();
            AddRenderTarget(bandRoot);
            AddRenderTarget(overlayRoot);
            AddRenderTarget(TopLevelButtonAncestor(backButton));
            AddRenderTarget(TopLevelButtonAncestor(refreshButton));
            AddRenderTarget(TopLevelButtonAncestor(closeButton));
            AddRenderTarget(TopLevelButtonAncestor(utilityButton));

            int first = ownerRoot.childCount - renderOrder.Count;
            bool alreadyOrdered = first >= 0;
            for (int i = 0; alreadyOrdered && i < renderOrder.Count; i++)
                alreadyOrdered = ownerRoot.GetChild(first + i) == renderOrder[i];
            if (alreadyOrdered)
                return;

            for (int i = 0; i < renderOrder.Count; i++)
                renderOrder[i].SetAsLastSibling();
        }

        private Transform TopLevelButtonAncestor(Button button)
        {
            if (button == null || ownerRoot == null || !button.transform.IsChildOf(ownerRoot))
                return null;

            Transform ancestor = button.transform;
            while (ancestor.parent != null && ancestor.parent != ownerRoot)
                ancestor = ancestor.parent;
            return ancestor.parent == ownerRoot ? ancestor : null;
        }

        private void AddRenderTarget(Transform value)
        {
            if (value != null && !renderOrder.Contains(value))
                renderOrder.Add(value);
        }

        private static Rect ResolveSafeRect(RectTransform root)
        {
            Rect bounds = root.rect;
            if (Screen.width <= 0 || Screen.height <= 0)
                return bounds;

            Rect screenSafe = Screen.safeArea;
            Canvas canvas = root.GetComponentInParent<Canvas>();
            Camera camera = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.rootCanvas.worldCamera : null;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root,
                    new Vector2(screenSafe.xMin, screenSafe.yMin), camera, out Vector2 localMin) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(root,
                    new Vector2(screenSafe.xMax, screenSafe.yMax), camera, out Vector2 localMax))
            {
                return bounds;
            }

            float xMin = Mathf.Clamp(Mathf.Min(localMin.x, localMax.x), bounds.xMin, bounds.xMax);
            float xMax = Mathf.Clamp(Mathf.Max(localMin.x, localMax.x), bounds.xMin, bounds.xMax);
            float yMin = Mathf.Clamp(Mathf.Min(localMin.y, localMax.y), bounds.yMin, bounds.yMax);
            float yMax = Mathf.Clamp(Mathf.Max(localMin.y, localMax.y), bounds.yMin, bounds.yMax);
            return xMax - xMin > 1f && yMax - yMin > 1f
                ? Rect.MinMaxRect(xMin, yMin, xMax, yMax)
                : bounds;
        }

        private void PositionButton(Button button, Rect rootLocalRect)
        {
            if (button == null || button.transform is not RectTransform rect ||
                rect.parent is not RectTransform parent)
                return;

            RectTransform root = ownerRoot;
            if (root == null)
                return;

            if (parent.parent == root && parent.name.EndsWith("Bounds", System.StringComparison.Ordinal))
            {
                SetRootLocalRect(parent, rootLocalRect);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.pivot = new Vector2(.5f, .5f);
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                return;
            }

            Vector3 world0 = root.TransformPoint(new Vector3(rootLocalRect.xMin, rootLocalRect.yMin));
            Vector3 world1 = root.TransformPoint(new Vector3(rootLocalRect.xMin, rootLocalRect.yMax));
            Vector3 world2 = root.TransformPoint(new Vector3(rootLocalRect.xMax, rootLocalRect.yMin));
            Vector3 world3 = root.TransformPoint(new Vector3(rootLocalRect.xMax, rootLocalRect.yMax));
            Vector3 local0 = parent.InverseTransformPoint(world0);
            Vector3 local1 = parent.InverseTransformPoint(world1);
            Vector3 local2 = parent.InverseTransformPoint(world2);
            Vector3 local3 = parent.InverseTransformPoint(world3);

            float xMin = Mathf.Min(Mathf.Min(local0.x, local1.x), Mathf.Min(local2.x, local3.x));
            float xMax = Mathf.Max(Mathf.Max(local0.x, local1.x), Mathf.Max(local2.x, local3.x));
            float yMin = Mathf.Min(Mathf.Min(local0.y, local1.y), Mathf.Min(local2.y, local3.y));
            float yMax = Mathf.Max(Mathf.Max(local0.y, local1.y), Mathf.Max(local2.y, local3.y));

            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2((xMin + xMax) * .5f - parent.rect.xMin,
                (yMin + yMax) * .5f - parent.rect.yMin);
            rect.sizeDelta = new Vector2(xMax - xMin, yMax - yMin);
        }

        private static RectTransform EnsureRect(RectTransform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null && existing.TryGetComponent(out RectTransform found))
                return found;

            GameObject value = new GameObject(name, typeof(RectTransform));
            value.transform.SetParent(parent, false);
            return value.GetComponent<RectTransform>();
        }

        private static void SetRootLocalRect(RectTransform rect, Rect value)
        {
            if (rect == null || rect.parent is not RectTransform parent)
                return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = value.min - parent.rect.min;
            rect.sizeDelta = value.size;
        }

        private static void SetLocalRect(RectTransform rect, Rect value)
        {
            if (rect == null)
                return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = value.min;
            rect.sizeDelta = value.size;
        }

        private enum HeaderControlKind
        {
            Back,
            Refresh,
            Close,
            Utility
        }

        private sealed class ButtonBinding
        {
            private readonly Button button;
            private readonly HeaderControlKind kind;
            private readonly RectTransform rect;
            private readonly List<BehaviourState> hidden = new List<BehaviourState>(4);
            private readonly HashSet<Behaviour> hiddenSet = new HashSet<Behaviour>();
            private readonly List<FitterState> fitters = new List<FitterState>(1);
            private readonly List<TMP_Text> scannedLabels = new List<TMP_Text>(4);
            private readonly List<Graphic> scannedGraphics = new List<Graphic>(4);
            private readonly List<Shadow> scannedEffects = new List<Shadow>(2);

            private RectTransform wrapper;
            private Vector2 wrapperMin, wrapperMax, wrapperPivot, wrapperSize;
            private Vector3 wrapperPosition;
            private Vector2 anchorMin;
            private Vector2 anchorMax;
            private Vector2 pivot;
            private Vector2 sizeDelta;
            private Vector3 anchoredPosition;
            private Selectable.Transition transition;
            private ColorBlock colors;
            private ColorBlock headerColors;
            private Graphic targetGraphic;
            private Image image;
            private Color imageColor;
            private Sprite imageSprite;
            private Sprite imageOverrideSprite;
            private Image.Type imageType;
            private bool imagePreserveAspect;
            private TMP_Text sourceRefreshLabel;
            private TMP_Text ownedRefreshLabel;
            private DLWMenuScreenHeaderGlyph ownedGlyph;

            internal ButtonBinding(Button button, HeaderControlKind kind)
            {
                this.button = button;
                this.kind = kind;
                rect = button != null ? button.transform as RectTransform : null;
            }

            internal void CaptureAndApply()
            {
                if (button == null || rect == null)
                    return;

                wrapper = rect.parent as RectTransform;
                if (wrapper != null && wrapper.name.EndsWith("Bounds", System.StringComparison.Ordinal))
                {
                    wrapperMin = wrapper.anchorMin; wrapperMax = wrapper.anchorMax;
                    wrapperPivot = wrapper.pivot; wrapperSize = wrapper.sizeDelta;
                    wrapperPosition = wrapper.anchoredPosition3D;
                }
                else wrapper = null;
                anchorMin = rect.anchorMin;
                anchorMax = rect.anchorMax;
                pivot = rect.pivot;
                sizeDelta = rect.sizeDelta;
                anchoredPosition = rect.anchoredPosition3D;
                transition = button.transition;
                colors = button.colors;
                targetGraphic = button.targetGraphic;
                image = button.image;
                if (image != null)
                {
                    imageColor = image.color;
                    imageSprite = image.sprite;
                    imageOverrideSprite = image.overrideSprite;
                    imageType = image.type;
                    imagePreserveAspect = image.preserveAspect;
                }

                AspectRatioFitter[] currentFitters = button.GetComponents<AspectRatioFitter>();
                for (int i = 0; i < currentFitters.Length; i++)
                {
                    fitters.Add(new FitterState(currentFitters[i], currentFitters[i].enabled));
                    currentFitters[i].enabled = false;
                }

                CaptureLegacyVisuals();

                button.transition = Selectable.Transition.ColorTint;
                if (image != null)
                {
                    image.sprite = null;
                    image.overrideSprite = null;
                    image.type = Image.Type.Simple;
                    image.preserveAspect = false;
                    image.color = Color.white;
                    button.targetGraphic = image;
                }
                ColorBlock palette = button.colors;
                palette.normalColor = Graphite;
                palette.highlightedColor = new Color(.16f, .10f, .065f, 1f);
                palette.pressedColor = Copper;
                palette.selectedColor = new Color(.12f, .075f, .05f, 1f);
                palette.disabledColor = new Color(.19f, .21f, .22f, .64f);
                palette.colorMultiplier = 1f;
                palette.fadeDuration = .08f;
                headerColors = palette;
                button.colors = palette;

                EnsureOwnedPresentation();
                RefreshPresentation();
            }

            internal void RefreshPresentation()
            {
                if (button == null)
                    return;

                // Some existing skins regenerate ActionIcon/TMP children after Attach.
                // Capture them lazily so they are hidden now and restored on disable.
                CaptureLegacyVisuals();
                Color foreground = button.interactable ? Copper : Muted;
                if (ownedGlyph != null)
                {
                    ownedGlyph.color = foreground;
                    ownedGlyph.gameObject.SetActive(true);
                    ownedGlyph.enabled = true;
                }
                if (image != null)
                {
                    image.sprite = null;
                    image.overrideSprite = null;
                    image.type = Image.Type.Simple;
                    image.color = Color.white;
                    button.targetGraphic = image;
                }
                button.transition = Selectable.Transition.ColorTint;
                button.colors = headerColors;
                if (ownedRefreshLabel != null)
                {
                    string value = sourceRefreshLabel != null ? sourceRefreshLabel.text : string.Empty;
                    if (ownedRefreshLabel.text != value)
                        ownedRefreshLabel.text = value;
                    ownedRefreshLabel.color = foreground;
                    float textScale = rect.rect.height / ControlSize;
                    ownedRefreshLabel.fontSize = 30f * textScale;
                    ownedRefreshLabel.margin = new Vector4(8f * textScale, 0f, 8f * textScale, 0f);
                    ownedRefreshLabel.gameObject.SetActive(true);
                    ownedRefreshLabel.enabled = true;
                }

                for (int i = 0; i < fitters.Count; i++)
                    if (fitters[i].Fitter != null)
                        fitters[i].Fitter.enabled = false;
                for (int i = 0; i < hidden.Count; i++)
                    if (hidden[i].Behaviour != null)
                        hidden[i].Behaviour.enabled = false;
            }

            internal void Restore()
            {
                if (button == null || rect == null)
                    return;

                if (ownedGlyph != null)
                    ownedGlyph.enabled = false;
                if (ownedRefreshLabel != null)
                    ownedRefreshLabel.enabled = false;

                for (int i = 0; i < hidden.Count; i++)
                    if (hidden[i].Behaviour != null)
                        hidden[i].Behaviour.enabled = hidden[i].Enabled;
                for (int i = 0; i < fitters.Count; i++)
                    if (fitters[i].Fitter != null)
                        fitters[i].Fitter.enabled = fitters[i].Enabled;

                if (wrapper != null)
                {
                    wrapper.anchorMin = wrapperMin; wrapper.anchorMax = wrapperMax;
                    wrapper.pivot = wrapperPivot; wrapper.sizeDelta = wrapperSize;
                    wrapper.anchoredPosition3D = wrapperPosition;
                }
                rect.anchorMin = anchorMin;
                rect.anchorMax = anchorMax;
                rect.pivot = pivot;
                rect.sizeDelta = sizeDelta;
                rect.anchoredPosition3D = anchoredPosition;
                button.transition = transition;
                button.colors = colors;
                button.targetGraphic = targetGraphic;
                if (image != null)
                {
                    image.sprite = imageSprite;
                    image.overrideSprite = imageOverrideSprite;
                    image.type = imageType;
                    image.preserveAspect = imagePreserveAspect;
                    image.color = imageColor;
                }
                hiddenSet.Clear();
                scannedLabels.Clear();
                scannedGraphics.Clear();
                scannedEffects.Clear();
            }

            private void CaptureLegacyVisuals()
            {
                scannedLabels.Clear();
                button.GetComponentsInChildren(true, scannedLabels);
                for (int i = 0; i < scannedLabels.Count; i++)
                {
                    TMP_Text label = scannedLabels[i];
                    if (label == null || IsOwned(label.transform))
                        continue;
                    if (kind == HeaderControlKind.Refresh && sourceRefreshLabel == null)
                        sourceRefreshLabel = label;
                    if (hiddenSet.Add(label))
                        hidden.Add(new BehaviourState(label, label.enabled));
                    label.enabled = false;
                }

                scannedGraphics.Clear();
                button.GetComponentsInChildren(true, scannedGraphics);
                for (int i = 0; i < scannedGraphics.Count; i++)
                {
                    Graphic graphic = scannedGraphics[i];
                    if (graphic == null || graphic == image || graphic is TMP_Text ||
                        IsOwned(graphic.transform) || !IsLegacyGlyph(graphic, button.transform))
                        continue;
                    if (hiddenSet.Add(graphic))
                        hidden.Add(new BehaviourState(graphic, graphic.enabled));
                    graphic.enabled = false;
                }

                scannedEffects.Clear();
                button.GetComponentsInChildren(true, scannedEffects);
                for (int i = 0; i < scannedEffects.Count; i++)
                {
                    Shadow effect = scannedEffects[i];
                    if (effect == null || IsOwned(effect.transform))
                        continue;
                    if (hiddenSet.Add(effect))
                        hidden.Add(new BehaviourState(effect, effect.enabled));
                    effect.enabled = false;
                }
            }

            private void EnsureOwnedPresentation()
            {
                if (kind == HeaderControlKind.Utility) return;
                if (kind == HeaderControlKind.Refresh)
                {
                    Transform existing = button.transform.Find(OwnedPrefix + "RefreshLabel");
                    ownedRefreshLabel = existing != null ? existing.GetComponent<TMP_Text>() : null;
                    if (ownedRefreshLabel == null)
                    {
                        GameObject labelObject = new GameObject(OwnedPrefix + "RefreshLabel",
                            typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                        labelObject.transform.SetParent(button.transform, false);
                        ownedRefreshLabel = labelObject.GetComponent<TMP_Text>();
                    }
                    RectTransform labelRect = ownedRefreshLabel.rectTransform;
                    labelRect.anchorMin = Vector2.zero;
                    labelRect.anchorMax = Vector2.one;
                    labelRect.pivot = new Vector2(.5f, .5f);
                    labelRect.offsetMin = Vector2.zero;
                    labelRect.offsetMax = Vector2.zero;
                    DLWCharacterSelectionMenuSkin.ApplyFont(ownedRefreshLabel);
                    ownedRefreshLabel.fontSize = 30f;
                    ownedRefreshLabel.fontSizeMin = 30f;
                    ownedRefreshLabel.fontSizeMax = 30f;
                    ownedRefreshLabel.enableAutoSizing = false;
                    ownedRefreshLabel.fontStyle = FontStyles.Bold;
                    ownedRefreshLabel.alignment = TextAlignmentOptions.Center;
                    ownedRefreshLabel.textWrappingMode = TextWrappingModes.NoWrap;
                    ownedRefreshLabel.overflowMode = TextOverflowModes.Ellipsis;
                    ownedRefreshLabel.raycastTarget = false;
                    ownedRefreshLabel.enabled = true;
                }

                string name = OwnedPrefix + (kind == HeaderControlKind.Back ? "BackGlyph" : kind == HeaderControlKind.Refresh ? "RefreshFrame" : "CloseGlyph");
                Transform glyphTransform = button.transform.Find(name);
                ownedGlyph = glyphTransform != null ? glyphTransform.GetComponent<DLWMenuScreenHeaderGlyph>() : null;
                if (ownedGlyph == null)
                {
                    GameObject glyphObject = new GameObject(name, typeof(RectTransform),
                        typeof(CanvasRenderer), typeof(DLWMenuScreenHeaderGlyph));
                    glyphObject.transform.SetParent(button.transform, false);
                    ownedGlyph = glyphObject.GetComponent<DLWMenuScreenHeaderGlyph>();
                }
                RectTransform glyphRect = ownedGlyph.rectTransform;
                glyphRect.anchorMin = Vector2.zero;
                glyphRect.anchorMax = Vector2.one;
                glyphRect.pivot = new Vector2(.5f, .5f);
                glyphRect.offsetMin = Vector2.zero;
                glyphRect.offsetMax = Vector2.zero;
                ownedGlyph.Kind = kind == HeaderControlKind.Refresh
                    ? DLWMenuScreenHeaderGlyph.GlyphKind.Frame
                    : kind == HeaderControlKind.Back ? DLWMenuScreenHeaderGlyph.GlyphKind.Back
                    : DLWMenuScreenHeaderGlyph.GlyphKind.Close;
                ownedGlyph.raycastTarget = false;
                ownedGlyph.enabled = true;
            }

            private static bool IsOwned(Transform value) =>
                value != null && value.name.StartsWith(OwnedPrefix, System.StringComparison.Ordinal);

            private static bool IsLegacyGlyph(Graphic graphic, Transform buttonRoot)
            {
                if (graphic.GetType().Name.IndexOf("Glyph", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;

                Transform current = graphic.transform;
                while (current != null && current != buttonRoot)
                {
                    string value = current.name;
                    if (value.IndexOf("ActionIcon", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                        value.IndexOf("GlassSurface", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                        value.IndexOf("CloseIcon", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                        value.IndexOf("BackIcon", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                        value.IndexOf("RefreshIcon", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        return true;
                    current = current.parent;
                }
                return false;
            }
        }

        private readonly struct BehaviourState
        {
            internal readonly Behaviour Behaviour;
            internal readonly bool Enabled;

            internal BehaviourState(Behaviour behaviour, bool enabled)
            {
                Behaviour = behaviour;
                Enabled = enabled;
            }
        }

        private readonly struct FitterState
        {
            internal readonly AspectRatioFitter Fitter;
            internal readonly bool Enabled;

            internal FitterState(AspectRatioFitter fitter, bool enabled)
            {
                Fitter = fitter;
                Enabled = enabled;
            }
        }

        private readonly struct SiblingState
        {
            internal readonly Transform Transform;
            internal readonly int Index;

            internal SiblingState(Transform transform, int index)
            {
                Transform = transform;
                Index = index;
            }
        }
    }

    /// <summary>Font-independent close and back marks shared by every standard header.</summary>
    internal sealed class DLWMenuScreenHeaderGlyph : MaskableGraphic
    {
        internal enum GlyphKind
        {
            Close,
            Back,
            Frame
        }

        private GlyphKind kind;

        internal GlyphKind Kind
        {
            get => kind;
            set
            {
                if (kind == value)
                    return;
                kind = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect value = rectTransform.rect;
            Vector2 center = value.center;
            float unit = Mathf.Min(value.width, value.height);
            float extent = unit * .22f;
            float thickness = unit * .034f;
            float edge = unit * .035f;
            float cut = unit * .11f;
            Vector2[] border = {
                new Vector2(value.xMin + edge + cut, value.yMin + edge),
                new Vector2(value.xMax - edge - cut, value.yMin + edge),
                new Vector2(value.xMax - edge, value.yMin + edge + cut),
                new Vector2(value.xMax - edge, value.yMax - edge - cut),
                new Vector2(value.xMax - edge - cut, value.yMax - edge),
                new Vector2(value.xMin + edge + cut, value.yMax - edge),
                new Vector2(value.xMin + edge, value.yMax - edge - cut),
                new Vector2(value.xMin + edge, value.yMin + edge + cut)
            };
            for (int i = 0; i < border.Length; i++)
                AddLine(vh, border[i], border[(i + 1) % border.Length], unit * .016f);

            if (kind == GlyphKind.Frame) return;
            if (kind == GlyphKind.Close)
            {
                AddLine(vh, center + new Vector2(-extent, -extent),
                    center + new Vector2(extent, extent), thickness);
                AddLine(vh, center + new Vector2(-extent, extent),
                    center + new Vector2(extent, -extent), thickness);
                return;
            }

            Vector2 point = center + new Vector2(-extent, 0f);
            float arrow = extent * .72f;
            AddLine(vh, point, point + new Vector2(arrow, arrow), thickness);
            AddLine(vh, point, point + new Vector2(arrow, -arrow), thickness);
            AddLine(vh, point, center + new Vector2(extent, 0f), thickness);
        }

        private void AddLine(VertexHelper vh, Vector2 start, Vector2 end, float thickness)
        {
            Vector2 direction = end - start;
            if (direction.sqrMagnitude <= .0001f)
                return;
            Vector2 normal = new Vector2(-direction.y, direction.x).normalized * thickness * .5f;
            int first = vh.currentVertCount;
            vh.AddVert(start - normal, color, Vector2.zero);
            vh.AddVert(start + normal, color, Vector2.zero);
            vh.AddVert(end + normal, color, Vector2.zero);
            vh.AddVert(end - normal, color, Vector2.zero);
            vh.AddTriangle(first, first + 1, first + 2);
            vh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
