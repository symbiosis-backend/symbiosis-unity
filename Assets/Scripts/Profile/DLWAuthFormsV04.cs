using MahjongGame.Cosmic;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame
{
    // Presentation-only adapter for the account email/password step.
    internal sealed class DLWAuthFormsV04 : MonoBehaviour
    {
        private const string Folder = "DynastyLegacy/AuthFormsV04/";
        private const string FontPath = "DynastyLegacy/FirstPageV08/FirstPageSans";
        private const float DesignWidth = 1500f;
        private const float DesignHeight = 720f;
        private const float SceneFormCenterX = 750f;
        private const float SceneFormCenterY = 411f;
        private const float SceneWordmarkShiftX = 1110f;
        private const string CompactWordmarkPath = "DynastyLegacy/AuthChoiceV22/wordmark-compact";
        private static readonly string[] Slogans =
        {
            "Твой путь. Твои решения. Твоё наследие.",
            "Your path. Your choices. Your legacy.",
            "Yolun. Kararların. Mirasın.",
            "Dein Weg. Deine Entscheidungen. Dein Vermächtnis."
        };

        private RectTransform window, rightPane, backgroundRoot, safeFrame, cosmosRoot, wordmarkRoot, wordmarkStage;
        private TMP_Text title, subtitle, emailLabel, passwordLabel, error, slogan;
        private TMP_InputField email, password;
        private Toggle remember, terms;
        private Button termsButton, recoverButton, backButton, continueButton, loginButton;
        private DLWVectorStationGraphic background, compactBranding;
        private Image frameBranding;
        private Image frameBrandingHeaderPatch;
        private CanvasGroup formArtGroup;
        private CanvasGroup[] managedGroups;
        private CanvasGroupState[] managedGroupStates;
        private readonly List<LegacyObjectState> hiddenLegacyObjects = new List<LegacyObjectState>();
        private Image windowSurface;
        private bool windowSurfaceWasEnabled;
        private bool legacyStateCaptured;
        private Image rightPaneImage;
        private Color rightPaneColor;
        private Sprite rightPaneSprite;
        private Material rightPaneMaterial;
        private bool rightPaneRaycast;
        private Material vectorMaterial;
        private Sprite loginBackground, registrationBackground;
        private Sprite primaryButtonSprite, secondaryButtonSprite, rulesButtonSprite;
        private Sprite emailFieldSprite, passwordFieldSprite, passwordEyeSprite;
        private readonly GameObject[] fieldFrames = new GameObject[2];
        private readonly GameObject[] buttonVisuals = new GameObject[4];
        private readonly NativeToggleVisual[] toggleVisuals = new NativeToggleVisual[2];
        private GameObject passwordEyeVisual;
        private Button passwordEyeButton;
        private Button googleButton;
        private Button[] styledButtons;
        private Color[] buttonImageColors;
        private Sprite[] buttonSprites, buttonOverrideSprites;
        private Material[] buttonMaterials;
        private bool[] buttonRaycasts;
        private Selectable.Transition[] buttonTransitions;
        private ColorBlock[] buttonColorBlocks;
        private bool active, loginMode;
        private float activatedAt;
        private float transitionAlpha = 1f;
        private float successCollapse;
        internal void SetSuccessCollapse(float value) { successCollapse = Mathf.Clamp01(value); }
        private float sceneProgress;
        private Vector3 rightPaneBaseScale, titleBaseScale, subtitleBaseScale;
        private static TMP_FontAsset authFont;

        private struct CanvasGroupState
        {
            internal float Alpha;
            internal bool Interactable;
            internal bool BlocksRaycasts;
        }

        private struct LegacyObjectState
        {
            internal GameObject Target;
            internal bool WasActive;
        }

        // The imported toggle SVGs require DLWVectorStationGraphic. A regular Image cannot
        // render them reliably on the device shader path, so the live Toggle keeps its real
        // hit target/state while these native UI layers provide the visible frame/check.
        private sealed class NativeToggleVisual
        {
            internal Toggle Toggle;
            internal RectTransform Box;
            internal Image BoxImage;
            internal Image OriginalCheckImage;
            internal RectTransform Root;
            internal RectTransform CheckRoot;
            internal RectTransform ShortBar;
            internal RectTransform LongBar;
            internal Vector2 BoxAnchorMin;
            internal Vector2 BoxAnchorMax;
            internal Vector2 BoxPivot;
            internal Vector2 BoxPosition;
            internal Vector2 BoxSize;
            internal Color BoxColor;
            internal Sprite BoxSprite;
            internal Material BoxMaterial;
            internal Color CheckColor;
            internal Sprite CheckSprite;
            internal Material CheckMaterial;

            internal void ApplyLayout(float side)
            {
                if (Box == null) return;
                Box.anchorMin = Box.anchorMax = Box.pivot = new Vector2(0f, .5f);
                Box.anchoredPosition = Vector2.zero;
                Box.sizeDelta = Vector2.one * side;
                if (BoxImage != null)
                {
                    BoxImage.sprite = null;
                    BoxImage.material = null;
                    BoxImage.color = Color.clear;
                }
                if (OriginalCheckImage != null)
                {
                    OriginalCheckImage.sprite = null;
                    OriginalCheckImage.material = null;
                    OriginalCheckImage.color = Color.clear;
                }
                float thickness = Mathf.Max(2f, side * .105f);
                ShortBar.sizeDelta = new Vector2(side * .34f, thickness);
                ShortBar.anchoredPosition = new Vector2(-side * .12f, -side * .04f);
                LongBar.sizeDelta = new Vector2(side * .58f, thickness);
                LongBar.anchoredPosition = new Vector2(side * .10f, side * .04f);
                Root.gameObject.SetActive(true);
                ApplyState(Toggle != null && Toggle.isOn);
            }

            internal void ApplyState(bool isOn)
            {
                if (CheckRoot != null) CheckRoot.gameObject.SetActive(isOn);
            }

            internal void SetVisible(bool visible)
            {
                if (Root != null) Root.gameObject.SetActive(visible);
                if (visible) ApplyState(Toggle != null && Toggle.isOn);
            }

            internal void Restore()
            {
                SetVisible(false);
                if (Box != null)
                {
                    Box.anchorMin = BoxAnchorMin;
                    Box.anchorMax = BoxAnchorMax;
                    Box.pivot = BoxPivot;
                    Box.anchoredPosition = BoxPosition;
                    Box.sizeDelta = BoxSize;
                }
                if (BoxImage != null)
                {
                    BoxImage.color = BoxColor;
                    BoxImage.sprite = BoxSprite;
                    BoxImage.material = BoxMaterial;
                }
                if (OriginalCheckImage != null)
                {
                    OriginalCheckImage.color = CheckColor;
                    OriginalCheckImage.sprite = CheckSprite;
                    OriginalCheckImage.material = CheckMaterial;
                }
            }
        }

        internal bool IsActive => active;

        internal static DLWAuthFormsV04 TryInstall(
            RectTransform window,
            RectTransform rightPane,
            TMP_Text title,
            TMP_Text subtitle,
            TMP_InputField email,
            TMP_InputField password,
            TMP_Text emailLabel,
            TMP_Text passwordLabel,
            Toggle remember,
            Toggle terms,
            Button termsButton,
            Button recoverButton,
            Button backButton,
            Button continueButton,
            Button loginButton,
            TMP_Text error)
        {
            if (!Application.isPlaying || window == null || rightPane == null || title == null || subtitle == null ||
                email == null || password == null || emailLabel == null || passwordLabel == null ||
                remember == null || terms == null || termsButton == null || recoverButton == null ||
                backButton == null || continueButton == null || loginButton == null || error == null)
                return null;

            DLWAuthFormsV04 existing = window.GetComponent<DLWAuthFormsV04>();
            if (existing != null) return existing;
            Sprite loginArt = LoadRequired("login-background-cosmos");
            Sprite registrationArt = LoadRequired("registration-background-cosmos");
            Sprite compactWordmark = global::DownloadedResources.Load<Sprite>(CompactWordmarkPath);
            Material material = global::DownloadedResources.Load<Material>("DynastyLegacy/Materials/dlw_station_vector_ui");
            if (loginArt == null || registrationArt == null || compactWordmark == null ||
                compactWordmark.vertices.Length == 0 || compactWordmark.vertices.Length >= 65000 || material == null)
                return null;

            var adapter = window.gameObject.AddComponent<DLWAuthFormsV04>();
            adapter.Initialize(window, rightPane, title, subtitle, email, password, emailLabel, passwordLabel,
                remember, terms, termsButton, recoverButton, backButton, continueButton, loginButton, error,
                loginArt, registrationArt, compactWordmark, material);
            return adapter;
        }

        private static Sprite LoadRequired(string key)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(Folder + key);
            return sprite != null && sprite.vertices.Length > 0 && sprite.vertices.Length < 65000 ? sprite : null;
        }

        private static Sprite LoadOptional(string key)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(Folder + key);
            return sprite != null && sprite.vertices.Length > 0 && sprite.vertices.Length < 65000 ? sprite : null;
        }

        private void Initialize(
            RectTransform owner,
            RectTransform pane,
            TMP_Text header,
            TMP_Text subheader,
            TMP_InputField emailField,
            TMP_InputField passwordField,
            TMP_Text emailCaption,
            TMP_Text passwordCaption,
            Toggle rememberControl,
            Toggle termsControl,
            Button rules,
            Button recover,
            Button back,
            Button next,
            Button login,
            TMP_Text errorText,
            Sprite loginArt,
            Sprite registrationArt,
            Sprite compactWordmark,
            Material material)
        {
            window = owner; rightPane = pane; title = header; subtitle = subheader;
            rightPaneBaseScale = rightPane.localScale;
            titleBaseScale = title.rectTransform.localScale;
            subtitleBaseScale = subtitle.rectTransform.localScale;
            email = emailField; password = passwordField; emailLabel = emailCaption; passwordLabel = passwordCaption;
            remember = rememberControl; terms = termsControl; termsButton = rules; recoverButton = recover;
            backButton = back; continueButton = next; loginButton = login; error = errorText;
            loginBackground = loginArt; registrationBackground = registrationArt; vectorMaterial = material;
            primaryButtonSprite = LoadOptional("v02-button-primary");
            secondaryButtonSprite = LoadOptional("v02-button-back");
            rulesButtonSprite = LoadOptional("v02-button-rules");
            emailFieldSprite = LoadOptional("v02-field-email");
            passwordFieldSprite = LoadOptional("v02-field-password");
            passwordEyeSprite = LoadOptional("v02-eye");

            rightPaneImage = rightPane.GetComponent<Image>();
            if (rightPaneImage != null)
            {
                rightPaneColor = rightPaneImage.color; rightPaneSprite = rightPaneImage.sprite;
                rightPaneMaterial = rightPaneImage.material; rightPaneRaycast = rightPaneImage.raycastTarget;
            }

            windowSurface = window.GetComponent<Image>();
            cosmosRoot = DLWEntryCosmosV26.Attach(window, vectorMaterial).Root;
            cosmosRoot.SetAsFirstSibling();

            backgroundRoot = MakeRect(window, "AuthFormsV04Presentation");
            Stretch(backgroundRoot);
            safeFrame = MakeRect(backgroundRoot, "SymmetricSafeFrame");
            formArtGroup = safeFrame.gameObject.AddComponent<CanvasGroup>();
            formArtGroup.interactable = false; formArtGroup.blocksRaycasts = false;
            background = Graphic(safeFrame, "VectorBackground", loginBackground, false);
            Sprite frameLogo = global::DownloadedResources.Load<Sprite>("DynastyLegacy/WideLogoV05/dls-compact");
            if (frameLogo != null)
            {
                // Replace the old entry pictogram with branding in the header.
                frameBrandingHeaderPatch = MakeRect(safeFrame, "FrameDLSHeaderWell").gameObject.AddComponent<Image>();
                frameBrandingHeaderPatch.color = new Color(41f/255f,62f/255f,69f/255f,1f);
                frameBrandingHeaderPatch.raycastTarget = false;
                frameBranding = MakeRect(safeFrame, "FrameDLSLetterPrint").gameObject.AddComponent<Image>();
                frameBranding.sprite = frameLogo;
                frameBranding.type = Image.Type.Filled;
                frameBranding.fillMethod = Image.FillMethod.Horizontal;
                frameBranding.fillOrigin = 0;
                frameBranding.fillAmount = 0f;
                frameBranding.raycastTarget = false;
                frameBranding.color = new Color(.88f,.87f,.76f,1f);
            }

            wordmarkRoot = MakeRect(window, "AuthFormsV04PersistentBranding");
            Stretch(wordmarkRoot);
            wordmarkStage = MakeRect(wordmarkRoot, "WordmarkStage1500x720");
            compactBranding = Graphic(wordmarkStage, "WordmarkCompact", compactWordmark, false);
            slogan = Label(wordmarkStage, "PersistentAuthSlogan", string.Empty);
            slogan.alignment = TextAlignmentOptions.Center;
            slogan.gameObject.SetActive(false); // Packed into the selected card; no detached screen-bottom slogan.

            fieldFrames[0] = AddFieldFrame(email.transform, "EmailV04Frame", emailFieldSprite);
            fieldFrames[1] = AddFieldFrame(password.transform, "PasswordV04Frame", passwordFieldSprite);
            toggleVisuals[0] = AddNativeToggleVisual(remember, "RememberNativeV04");
            toggleVisuals[1] = AddNativeToggleVisual(terms, "TermsNativeV04");
            passwordEyeVisual = AddPasswordEye(password.transform);
            buttonVisuals[0] = AddButtonVisual(loginButton, "LoginV04Art", primaryButtonSprite);
            buttonVisuals[1] = AddButtonVisual(continueButton, "ContinueV04Art", primaryButtonSprite);
            buttonVisuals[2] = AddButtonVisual(backButton, "BackV04Art", secondaryButtonSprite);
            buttonVisuals[3] = AddButtonVisual(termsButton, "RulesV04Art", rulesButtonSprite);
            CaptureButtonStates();
            backgroundRoot.gameObject.SetActive(false);
            wordmarkRoot.gameObject.SetActive(false);
            cosmosRoot.gameObject.SetActive(false);
            SetAuxiliaryVisuals(false);
        }

        internal void Present(bool enabled, bool showLogin)
        {
            if (!enabled)
            {
                if (active) RestoreLegacyPresentation();
                ResetPasswordVisibility();
                active = false;
                backgroundRoot.gameObject.SetActive(false);
                wordmarkRoot.gameObject.SetActive(false);
                cosmosRoot.gameObject.SetActive(false);
                SetAuxiliaryVisuals(false);
                return;
            }
            if (!active)
            {
                CaptureManagedGroups();
                CaptureAndHideLegacyFrame();
            }
            bool resetPassword = !active || loginMode != showLogin;
            if (resetPassword) { activatedAt = Time.unscaledTime; successCollapse = 0f; DLWEntryCosmosV26.SetMainMenuProgress(0f); }
            active = true; loginMode = showLogin;
            if (resetPassword) ResetPasswordVisibility();
            DLWEntryCosmosV26.SetCompactProgress(1f);
            background.sprite = loginMode ? loginBackground : registrationBackground;
            cosmosRoot.gameObject.SetActive(true);
            backgroundRoot.gameObject.SetActive(true);
            wordmarkRoot.gameObject.SetActive(true);
            SetAuxiliaryVisuals(true);
            LayoutAndStyle();
            ApplyTransitionAlpha();
        }

        // The form and real controls fade together. Shared cosmos, DLS and the landed slogan stay opaque.
        internal void SetTransitionAlpha(float value)
        {
            transitionAlpha = Mathf.Clamp01(value);
            if (active) ApplyTransitionAlpha();
        }

        // Driven by the owning auth transition. No autonomous timing is applied here.
        internal void SetSceneProgress(float value)
        {
            sceneProgress = Mathf.Clamp01(value);
            if (active) LayoutAndStyle();
        }

        private void OnDisable()
        {
            if (!active) return;
            RestoreLegacyPresentation();
            active = false;
            if (backgroundRoot != null) backgroundRoot.gameObject.SetActive(false);
            if (wordmarkRoot != null) wordmarkRoot.gameObject.SetActive(false);
            if (cosmosRoot != null) cosmosRoot.gameObject.SetActive(false);
            ResetPasswordVisibility();
            SetAuxiliaryVisuals(false);
        }

        private void OnDestroy()
        {
            foreach (NativeToggleVisual visual in toggleVisuals)
                if (visual?.Toggle != null) visual.Toggle.onValueChanged.RemoveListener(visual.ApplyState);
        }

        private void LateUpdate()
        {
            if (!active) return;
            LayoutAndStyle();
            float reveal = Ease((Time.unscaledTime - activatedAt) / .32f);
            formArtGroup.alpha = reveal * transitionAlpha;
            background.color = Color.Lerp(new Color(.72f, .78f, .76f), Color.white, reveal);
        }

        private GameObject AddFieldFrame(Transform parent, string name, Sprite sprite)
        {
            RectTransform rect = MakeRect(parent, name); Stretch(rect); rect.SetAsFirstSibling();
            if (sprite != null)
            {
                DLWVectorStationGraphic art = rect.gameObject.AddComponent<DLWVectorStationGraphic>();
                art.sprite = sprite; art.material = vectorMaterial; art.preserveAspect = false; art.raycastTarget = false;
                return rect.gameObject;
            }
            AddSolidLayer(rect, "OuterWell", 0f, new Color(.025f, .058f, .066f, .99f));
            AddSolidLayer(rect, "InsetLip", 2f, new Color(.14f, .22f, .22f, 1f));
            AddSolidLayer(rect, "InputWell", 4f, new Color(.018f, .061f, .070f, .99f));

            // Keep every edge inside the input rect. The previous Outline expanded beyond
            // this rect and could be clipped by the TMP input hierarchy, leaving open sides.
            AddFrameEdges(rect, "OuterEdge", 0f, 2f,
                new Color(.49f, .58f, .53f, 1f), new Color(.38f, .48f, .45f, 1f),
                new Color(.035f, .075f, .079f, 1f), new Color(.028f, .064f, .070f, 1f));
            AddFrameEdges(rect, "RecessEdge", 3f, 1.5f,
                new Color(.015f, .041f, .047f, 1f), new Color(.012f, .036f, .042f, 1f),
                new Color(.30f, .39f, .37f, 1f), new Color(.25f, .34f, .33f, 1f));
            return rect.gameObject;
        }

        private GameObject AddPasswordEye(Transform parent)
        {
            if (passwordEyeSprite == null) return null;
            RectTransform rect = MakeRect(parent, "PasswordVisibilityV02");
            Image hit = rect.gameObject.AddComponent<Image>();
            hit.color = Color.clear; hit.raycastTarget = true;
            passwordEyeButton = rect.gameObject.AddComponent<Button>();
            passwordEyeButton.targetGraphic = hit;
            passwordEyeButton.onClick.AddListener(TogglePasswordVisibility);
            RectTransform artRect = MakeRect(rect, "EyeArt");
            artRect.anchorMin = new Vector2(.18f,.18f); artRect.anchorMax = new Vector2(.82f,.82f);
            artRect.offsetMin = artRect.offsetMax = Vector2.zero;
            DLWVectorStationGraphic art = artRect.gameObject.AddComponent<DLWVectorStationGraphic>();
            art.sprite = passwordEyeSprite; art.material = vectorMaterial; art.preserveAspect = true; art.raycastTarget = false;
            return rect.gameObject;
        }

        private NativeToggleVisual AddNativeToggleVisual(Toggle toggle, string name)
        {
            if (toggle == null) return null;
            RectTransform box = toggle.transform.Find("Box") as RectTransform;
            if (box == null) return null;

            Image boxImage = box.GetComponent<Image>();
            Image originalCheck = toggle.graphic as Image;
            var visual = new NativeToggleVisual
            {
                Toggle = toggle,
                Box = box,
                BoxImage = boxImage,
                OriginalCheckImage = originalCheck,
                BoxAnchorMin = box.anchorMin,
                BoxAnchorMax = box.anchorMax,
                BoxPivot = box.pivot,
                BoxPosition = box.anchoredPosition,
                BoxSize = box.sizeDelta,
                BoxColor = boxImage != null ? boxImage.color : Color.white,
                BoxSprite = boxImage != null ? boxImage.sprite : null,
                BoxMaterial = boxImage != null ? boxImage.material : null,
                CheckColor = originalCheck != null ? originalCheck.color : Color.white,
                CheckSprite = originalCheck != null ? originalCheck.sprite : null,
                CheckMaterial = originalCheck != null ? originalCheck.material : null
            };

            visual.Root = MakeRect(box, name);
            Stretch(visual.Root);
            AddSolidLayer(visual.Root, "Well", 0f, new Color(.018f, .055f, .063f, .99f));
            AddSolidLayer(visual.Root, "Inset", 3f, new Color(.08f, .13f, .13f, 1f));
            AddFrameEdges(visual.Root, "Outer", 0f, 2f,
                new Color(.82f, .73f, .51f, 1f), new Color(.56f, .61f, .53f, 1f),
                new Color(.10f, .16f, .16f, 1f), new Color(.08f, .13f, .14f, 1f));
            AddFrameEdges(visual.Root, "Inner", 3f, 1f,
                new Color(.03f, .07f, .075f, 1f), new Color(.03f, .07f, .075f, 1f),
                new Color(.45f, .43f, .31f, 1f), new Color(.39f, .42f, .36f, 1f));

            visual.CheckRoot = MakeRect(visual.Root, "Check");
            Stretch(visual.CheckRoot);
            visual.ShortBar = AddCheckBar(visual.CheckRoot, "Short", -45f);
            visual.LongBar = AddCheckBar(visual.CheckRoot, "Long", 45f);
            visual.Root.gameObject.SetActive(false);
            toggle.onValueChanged.AddListener(visual.ApplyState);
            return visual;
        }

        private static RectTransform AddCheckBar(Transform parent, string name, float rotation)
        {
            RectTransform bar = MakeRect(parent, name);
            bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(.5f, .5f);
            bar.localRotation = Quaternion.Euler(0f, 0f, rotation);
            Image image = bar.gameObject.AddComponent<Image>();
            image.color = new Color(.96f, .79f, .42f, 1f);
            image.raycastTarget = false;
            return bar;
        }

        private void TogglePasswordVisibility()
        {
            if (password == null) return;
            password.contentType = password.contentType == TMP_InputField.ContentType.Password
                ? TMP_InputField.ContentType.Standard
                : TMP_InputField.ContentType.Password;
            password.ForceLabelUpdate();
        }

        private void ResetPasswordVisibility()
        {
            if (password == null || password.contentType == TMP_InputField.ContentType.Password) return;
            password.contentType = TMP_InputField.ContentType.Password;
            password.ForceLabelUpdate();
        }

        private GameObject AddButtonVisual(Button button, string name, Sprite sprite)
        {
            RectTransform rect = MakeRect(button.transform, name); Stretch(rect); rect.SetAsFirstSibling();
            bool primary = button == loginButton || button == continueButton;
            bool compact = button == termsButton;
            if (sprite != null)
            {
                DLWVectorStationGraphic art = rect.gameObject.AddComponent<DLWVectorStationGraphic>();
                art.sprite = sprite; art.material = vectorMaterial; art.preserveAspect = false; art.raycastTarget = false;
            }
            else
            {
                AddSolidLayer(rect, "FallbackFace", 0f, compact ? new Color(.07f,.13f,.15f,.99f) :
                    primary ? new Color(.62f,.47f,.25f,.99f) : new Color(.075f,.145f,.165f,.99f));
                AddSolidLayer(rect, "InsetFace", 3f, primary
                    ? new Color(.16f, .11f, .055f, .13f)
                    : new Color(.015f, .045f, .052f, .22f));
                Color warmLight = primary ? new Color(.96f,.82f,.53f,.96f) : new Color(.68f,.67f,.55f,.92f);
                Color coolLight = primary ? new Color(.73f,.55f,.29f,.96f) : new Color(.43f,.54f,.52f,.92f);
                Color deep = primary ? new Color(.22f,.14f,.065f,.98f) : new Color(.025f,.070f,.078f,.98f);
                AddFrameEdges(rect, "OuterBevel", 0f, 2f, warmLight, coolLight, deep, deep);
                AddFrameEdges(rect, "InsetBevel", 3f, 1.25f, deep, deep,
                    primary ? new Color(.82f,.65f,.38f,.90f) : new Color(.38f,.48f,.46f,.90f),
                    primary ? new Color(.68f,.50f,.27f,.90f) : new Color(.31f,.42f,.41f,.90f));
            }
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.transform.SetAsLastSibling();
            return rect.gameObject;
        }

        private static Image AddSolidLayer(RectTransform parent, string name, float inset, Color color)
        {
            RectTransform layer = MakeRect(parent, name);
            layer.anchorMin = Vector2.zero; layer.anchorMax = Vector2.one;
            layer.offsetMin = new Vector2(inset, inset);
            layer.offsetMax = new Vector2(-inset, -inset);
            Image image = layer.gameObject.AddComponent<Image>();
            image.color = color; image.raycastTarget = false;
            return image;
        }

        private static void AddFrameEdges(
            RectTransform parent,
            string prefix,
            float inset,
            float thickness,
            Color top,
            Color left,
            Color bottom,
            Color right)
        {
            AddEdge(parent, prefix + "Top", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(inset, -inset - thickness), new Vector2(-inset, -inset), top);
            AddEdge(parent, prefix + "Left", new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(inset, inset + thickness), new Vector2(inset + thickness, -inset - thickness), left);
            AddEdge(parent, prefix + "Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(inset, inset), new Vector2(-inset, inset + thickness), bottom);
            AddEdge(parent, prefix + "Right", new Vector2(1f, 0f), new Vector2(1f, 1f),
                new Vector2(-inset - thickness, inset + thickness), new Vector2(-inset, -inset - thickness), right);
        }

        private static void AddEdge(
            RectTransform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            Color color)
        {
            RectTransform edge = MakeRect(parent, name);
            edge.anchorMin = anchorMin; edge.anchorMax = anchorMax;
            edge.offsetMin = offsetMin; edge.offsetMax = offsetMax;
            Image image = edge.gameObject.AddComponent<Image>();
            image.color = color; image.raycastTarget = false;
        }

        private void LayoutAndStyle()
        {
            safeFrame.localScale = Vector3.one;
            rightPane.localScale = rightPaneBaseScale;
            title.rectTransform.localScale = titleBaseScale;
            subtitle.rectTransform.localScale = subtitleBaseScale;
            foreach (LegacyObjectState state in hiddenLegacyObjects)
                if (state.Target != null && state.Target.activeSelf) state.Target.SetActive(false);
            Canvas canvas = window.GetComponentInParent<Canvas>();
            if (canvas != null) canvas = canvas.rootCanvas;
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            SetScreenRect(safeFrame, LandscapeUiFrame.SymmetricSafeArea(Screen.safeArea), camera);
            SetScreenRect(cosmosRoot, new Rect(0f, 0f, Screen.width, Screen.height), camera);
            SetScreenRect(wordmarkRoot, new Rect(0f, 0f, Screen.width, Screen.height), camera);
            cosmosRoot.SetAsFirstSibling();
            backgroundRoot.SetSiblingIndex(Mathf.Min(1, window.childCount - 1));
            wordmarkRoot.SetSiblingIndex(Mathf.Min(2, window.childCount - 1));
            rightPane.SetAsLastSibling();
            title.gameObject.SetActive(true);
            subtitle.gameObject.SetActive(true);
            // The legacy title used Truncate; a short v02 header rect could discard
            // its entire first line on the physical phone's font metrics.
            title.overflowMode = TextOverflowModes.Overflow;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.maxVisibleCharacters = int.MaxValue;
            title.transform.SetAsLastSibling();
            subtitle.transform.SetAsLastSibling();
            rightPane.anchorMin = rightPane.anchorMax = rightPane.pivot = new Vector2(.5f,.5f);
            rightPane.localPosition = safeFrame.localPosition;
            rightPane.sizeDelta = safeFrame.rect.size;
            if (rightPaneImage != null)
            {
                rightPaneImage.color = Color.clear;
                rightPaneImage.raycastTarget = false;
            }

            float scale = Mathf.Min(safeFrame.rect.width / DesignWidth, safeFrame.rect.height / DesignHeight);
            wordmarkStage.anchorMin = wordmarkStage.anchorMax = wordmarkStage.pivot = new Vector2(.5f,.5f);
            wordmarkStage.anchoredPosition = Vector2.zero;
            wordmarkStage.sizeDelta = new Vector2(DesignWidth * scale, DesignHeight * scale);
            ResolveGoogleButton();
            LayoutAuthForm();
            if (frameBranding != null)
            {
                // This mark belongs to the form's frame, so it shares the form
                // transform instead of the departing screen-wide branding.
                Region(frameBrandingHeaderPatch.rectTransform, 360f, 155f, 68f, 70f);
                Region(frameBranding.rectTransform, 352f, 167f, 110f, 53.60f);
                float progress = sceneProgress;
                frameBranding.fillAmount = progress < .35f ? 0f : progress < .52f
                    ? 57.050781f / 167.746325f : progress < .69f
                    ? 103.883511f / 167.746325f : 1f;
            }
            // Separate header lanes: the former 159..211 title overlapped
            // the 195..217 subtitle before any scene transform was applied.
            float headerTextX = frameBranding != null ? 480f : 433f;
            PlaceInFrame(title.rectTransform, headerTextX, 151f, 513f, 43f);
            PlaceInFrame(subtitle.rectTransform, headerTextX, 202f, 513f, 28f);
            StyleText(title, 36f * scale, new Color(.91f,.87f,.78f), TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            StyleText(subtitle, 18f * scale, new Color(.66f,.74f,.71f), TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            title.enableAutoSizing = true;
            title.fontSizeMin = 28f * scale; title.fontSizeMax = 36f * scale;
            title.overflowMode = TextOverflowModes.Ellipsis;
            subtitle.enableAutoSizing = true;
            subtitle.fontSizeMin = 14f * scale; subtitle.fontSizeMax = 18f * scale;
            subtitle.textWrappingMode = TextWrappingModes.NoWrap;
            subtitle.overflowMode = TextOverflowModes.Ellipsis;
            StyleText(emailLabel, 18f * scale, new Color(.84f,.76f,.58f), TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            StyleText(passwordLabel, 18f * scale, new Color(.84f,.76f,.58f), TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            StyleInput(email, 24f * scale);
            StyleInput(password, 24f * scale);
            StyleToggle(remember, 20f * scale, false);
            StyleToggle(terms, 20f * scale, true);
            StyleButton(backButton, 20f * scale, false);
            StyleButton(loginButton, 20f * scale, true);
            StyleButton(continueButton, 20f * scale, true);
            StyleButton(termsButton, 19f * scale, false);
            StyleLink(recoverButton, 20f * scale);
            StyleText(error, 18f * scale, new Color(1f,.48f,.42f), TextAlignmentOptions.Center, FontStyles.Bold);
            int language = AppSettings.I != null ? Mathf.Clamp((int)AppSettings.I.Language, 0, Slogans.Length - 1) : 2;
            slogan.text = Slogans[language];
            Region(slogan.rectTransform, 560f, 700f, 380f, 18f);
            StyleText(slogan, 12.5f * scale, new Color(.76f,.79f,.75f,.94f), TextAlignmentOptions.Center, FontStyles.Normal);
            ApplySceneProgress(scale);
        }

        private void ApplySceneProgress(float designScale)
        {
            float progress = sceneProgress;
            // Both auth forms fill the same left-hand area with a 24-unit safe inset.
            Vector2 formScale = Vector2.Lerp(Vector2.one,
                new Vector2(1056f / 847f, 672f / 572.4f), progress);
            float xUnit = safeFrame.rect.width / DesignWidth;
            float yUnit = safeFrame.rect.height / DesignHeight;
            Vector2 centerOffset = new Vector2(
                (SceneFormCenterX - DesignWidth * .5f) * xUnit,
                (DesignHeight * .5f - SceneFormCenterY) * yUnit);
            Vector2 translation = new Vector2(
                -198f * xUnit,
                51.4f * yUnit) * progress;
            Vector2 stageShift = Vector2.Scale(Vector2.one - formScale, centerOffset) + translation;

            float foldY = Mathf.Lerp(1f, .025f, Ease(successCollapse / .7f));
            float foldX = Mathf.Lerp(1f, .08f, Ease((successCollapse - .65f) / .35f));
            formScale = Vector2.Scale(formScale, new Vector2(foldX, foldY));
            stageShift = Vector2.Scale(Vector2.one - formScale, centerOffset) + translation;
            Vector3 stageScale = new Vector3(formScale.x, formScale.y, 1f);
            safeFrame.localScale = stageScale;
            safeFrame.localPosition += (Vector3)stageShift;
            rightPane.localScale = Vector3.Scale(rightPaneBaseScale, stageScale);
            rightPane.localPosition += (Vector3)stageShift;

            Vector3 formCenter = rightPane.localPosition - (Vector3)stageShift + (Vector3)centerOffset;
            TransformIndependentRect(title.rectTransform, titleBaseScale, formCenter, translation, formScale);
            TransformIndependentRect(subtitle.rectTransform, subtitleBaseScale, formCenter, translation, formScale);

            // The compact SVG occupies x=75..219 in its 1500-wide stage. At progress 1
            // it lands at x=1185..1329, retaining its original upper-edge position and size.
            wordmarkStage.anchoredPosition = new Vector2(SceneWordmarkShiftX * designScale * DLWEntryCosmosV26.FormSceneProgress, 0f);
            DLWEntryCosmosV26.ApplyBrandingDeparture(wordmarkStage, designScale);
            if (compactBranding != null)
                compactBranding.color = new Color(1f, 1f, 1f, DLWEntryCosmosV26.BrandingVisibility);
        }

        private static void TransformIndependentRect(
            RectTransform target,
            Vector3 baseScale,
            Vector3 formCenter,
            Vector2 translation,
            Vector2 scale)
        {
            Vector3 position = target.localPosition;
            Vector3 scale3 = new Vector3(scale.x, scale.y, 1f);
            target.localPosition = formCenter + Vector3.Scale(position - formCenter, scale3) + (Vector3)translation;
            target.localScale = Vector3.Scale(baseScale, scale3);
        }

        private void LayoutAuthForm()
        {
            // Inverse of the final login scene transform. At progress 1 these land on
            // the approved 1500x720 composition without changing the transition geometry.
            Region(emailLabel.rectTransform, 373.82f, 244.95f, 749.16f, 25.55f);
            Region((RectTransform)email.transform, 367.41f, 278.97f, 755.56f, 70.70f);
            Region(passwordLabel.rectTransform, 373.82f, 355.68f, 749.16f, 25.55f);
            Region((RectTransform)password.transform, 367.41f, 389.70f, 755.56f, 70.70f);
            Region((RectTransform)remember.transform, 374.62f, 478.29f, 272.71f, 32.37f);
            Region((RectTransform)recoverButton.transform, 884.84f, 477.44f, 238.22f, 32.37f);
            Region((RectTransform)terms.transform, 374.62f, 528.55f, 542.20f, 49.40f);
            Region((RectTransform)termsButton.transform, 990.63f, 528.55f, 123.45f, 49.40f);
            Region((RectTransform)backButton.transform, 369.18f, 615.42f, 216.65f, 47.70f);
            if (googleButton != null) Region((RectTransform)googleButton.transform, 620f, 615.42f, 205f, 47.70f);
            Region((RectTransform)loginButton.transform, 859.87f, 612.87f, 259.84f, 54.51f);
            Region((RectTransform)continueButton.transform, 859.87f, 612.87f, 259.84f, 54.51f);
            Region(error.rectTransform, 374.62f, 218.55f, 748f, 24f);
            if (passwordEyeVisual != null)
            {
                RectTransform eye = (RectTransform)passwordEyeVisual.transform;
                eye.anchorMin = new Vector2(1f,0f); eye.anchorMax = new Vector2(1f,1f); eye.pivot = new Vector2(1f,.5f);
                float unit = rightPane.rect.width / DesignWidth;
                eye.anchoredPosition = new Vector2(-12f * unit, 0f);
                eye.sizeDelta = new Vector2(58f * unit, 0f);
            }
        }

        private void StyleInput(TMP_InputField input, float size)
        {
            if (input == null) return;
            if (input.image != null) input.image.color = Color.clear;
            if (input.textViewport != null)
            {
                float xUnit = rightPane.rect.width / DesignWidth;
                float yUnit = rightPane.rect.height / DesignHeight;
                input.textViewport.anchorMin = Vector2.zero; input.textViewport.anchorMax = Vector2.one;
                input.textViewport.offsetMin = new Vector2(72.2f * xUnit, 7f * yUnit);
                input.textViewport.offsetMax = new Vector2(-35f * xUnit, -7f * yUnit);
            }
            if (input.textComponent != null)
            {
                StyleText(input.textComponent, size, new Color(.84f,.88f,.85f), TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            }
            if (input.placeholder is TMP_Text placeholder)
            {
                StyleText(placeholder, size, new Color(.47f,.57f,.54f), TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            }
        }

        private void StyleToggle(Toggle toggle, float size, bool legal)
        {
            if (toggle == null) return;
            float unit = Mathf.Min(rightPane.rect.width / DesignWidth, rightPane.rect.height / DesignHeight);
            NativeToggleVisual visual = FindToggleVisual(toggle);
            if (visual != null) visual.ApplyLayout(Mathf.Max(18f, 24f * unit));
            TMP_Text label = toggle.GetComponentInChildren<TMP_Text>(true);
            if (label == null) return;
            StyleText(label, size, new Color(.83f,.87f,.84f), TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            label.margin = new Vector4(36f,0f,0f,0f);
            label.textWrappingMode = legal ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
        }

        private NativeToggleVisual FindToggleVisual(Toggle toggle)
        {
            foreach (NativeToggleVisual visual in toggleVisuals)
                if (visual != null && visual.Toggle == toggle) return visual;
            return null;
        }

        private void ResolveGoogleButton()
        {
            if (googleButton == null)
            {
                Transform button = rightPane.Find("GoogleProfileAuthUI/GoogleSignInButton");
                if (button != null) googleButton = button.GetComponent<Button>();
            }
            if (googleButton != null) googleButton.transform.SetAsLastSibling();
        }

        private void StyleButton(Button button, float size, bool primary)
        {
            if (button == null) return;
            button.transition = Selectable.Transition.ColorTint;
            if (button.image != null)
            {
                button.image.color = Color.clear;
                button.image.raycastTarget = true;
            }
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
                StyleText(label, size, primary ? new Color(.10f,.14f,.15f) : new Color(.89f,.86f,.78f),
                    TextAlignmentOptions.Center, primary ? FontStyles.Bold : FontStyles.Normal);
        }

        private void StyleLink(Button button, float size)
        {
            if (button == null) return;
            if (button.image != null) { button.image.color = Color.clear; button.image.raycastTarget = true; }
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null) StyleText(label, size, new Color(.85f,.75f,.51f), TextAlignmentOptions.Center, FontStyles.Normal);
        }

        private static void StyleText(TMP_Text text, float size, Color color, TextAlignmentOptions alignment, FontStyles style)
        {
            if (text == null) return;
            EnsureFont();
            if (authFont != null) { text.font = authFont; text.fontSharedMaterial = authFont.material; }
            text.enableAutoSizing = false; text.fontSize = Mathf.Max(8f,size); text.fontStyle = style;
            text.alignment = alignment; text.color = color; text.enableVertexGradient = false;
        }

        private static void EnsureFont()
        {
            if (authFont != null) return;
            Font source = global::DownloadedResources.Load<Font>(FontPath);
            if (source == null) return;
            authFont = TMP_FontAsset.CreateFontAsset(source);
            authFont.name = "Auth Forms Liberation Sans Runtime";
            authFont.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            LocalizedTextStyle.EnsureRuntimeFallbacks(authFont);
        }

        private void RestoreLegacyPresentation()
        {
            RestoreManagedGroups();
            RestoreLegacyFrame();
            if (rightPaneImage != null)
            {
                rightPaneImage.color = rightPaneColor; rightPaneImage.sprite = rightPaneSprite;
                rightPaneImage.material = rightPaneMaterial; rightPaneImage.raycastTarget = rightPaneRaycast;
            }
            title.alignment = TextAlignmentOptions.Center;
            subtitle.alignment = TextAlignmentOptions.Center;
            emailLabel.alignment = TextAlignmentOptions.MidlineRight;
            passwordLabel.alignment = TextAlignmentOptions.MidlineRight;
            foreach (TMP_Text text in new[] { title, subtitle, emailLabel, passwordLabel, error })
                if (text != null) { text.enableAutoSizing = true; LocalizedTextStyle.Apply(text); }
            MainLobbyButtonStyle.ApplySilverTextEffect(title);
            subtitle.color = new Color(.76f,.84f,.94f,1f);
            emailLabel.color = passwordLabel.color = new Color(.84f,.90f,1f,.94f);
            RestoreInput(email); RestoreInput(password);
            RestoreToggle(remember); RestoreToggle(terms);
            foreach (NativeToggleVisual visual in toggleVisuals) visual?.Restore();
            for (int i = 0; i < styledButtons.Length; i++)
            {
                Button button = styledButtons[i];
                if (button == null) continue;
                button.transition = buttonTransitions[i]; button.colors = buttonColorBlocks[i];
                if (button.image != null)
                {
                    button.image.color = buttonImageColors[i]; button.image.sprite = buttonSprites[i];
                    button.image.overrideSprite = buttonOverrideSprites[i]; button.image.material = buttonMaterials[i];
                    button.image.raycastTarget = buttonRaycasts[i];
                }
                TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    label.enableAutoSizing = true; label.alignment = TextAlignmentOptions.Center;
                    label.color = Color.white; LocalizedTextStyle.Apply(label);
                }
            }
        }

        private void CaptureButtonStates()
        {
            styledButtons = new[] { termsButton, recoverButton, backButton, continueButton, loginButton };
            int count = styledButtons.Length;
            buttonImageColors = new Color[count]; buttonSprites = new Sprite[count];
            buttonOverrideSprites = new Sprite[count]; buttonMaterials = new Material[count];
            buttonRaycasts = new bool[count]; buttonTransitions = new Selectable.Transition[count];
            buttonColorBlocks = new ColorBlock[count];
            for (int i = 0; i < count; i++)
            {
                Button button = styledButtons[i];
                buttonTransitions[i] = button.transition; buttonColorBlocks[i] = button.colors;
                if (button.image == null) continue;
                buttonImageColors[i] = button.image.color; buttonSprites[i] = button.image.sprite;
                buttonOverrideSprites[i] = button.image.overrideSprite; buttonMaterials[i] = button.image.material;
                buttonRaycasts[i] = button.image.raycastTarget;
            }
        }

        private static void RestoreInput(TMP_InputField input)
        {
            if (input == null) return;
            if (input.textComponent != null) input.textComponent.enableAutoSizing = true;
            if (input.placeholder is TMP_Text placeholder) placeholder.enableAutoSizing = true;
        }

        private static void RestoreToggle(Toggle toggle)
        {
            if (toggle == null) return;
            RectTransform box = toggle.transform.Find("Box") as RectTransform;
            if (box != null)
            {
                box.sizeDelta = new Vector2(40f,40f);
                Image boxImage = box.GetComponent<Image>();
                if (boxImage != null) boxImage.color = new Color(.13f,.16f,.22f,1f);
            }
            if (toggle.graphic != null) toggle.graphic.color = new Color(.22f,.52f,.86f,1f);
            TMP_Text label = toggle.GetComponentInChildren<TMP_Text>(true);
            if (label == null) return;
            label.enableAutoSizing = true; label.textWrappingMode = TextWrappingModes.Normal;
            label.margin = new Vector4(56f,0f,0f,0f); label.alignment = TextAlignmentOptions.MidlineLeft;
        }

        private void SetAuxiliaryVisuals(bool visible)
        {
            foreach (GameObject visual in fieldFrames) if (visual != null) visual.SetActive(visible);
            foreach (GameObject visual in buttonVisuals) if (visual != null) visual.SetActive(visible);
            foreach (NativeToggleVisual visual in toggleVisuals) visual?.SetVisible(visible);
            if (passwordEyeVisual != null) passwordEyeVisual.SetActive(visible);
        }

        private void CaptureManagedGroups()
        {
            RectTransform[] targets = { title.rectTransform, subtitle.rectTransform, rightPane };
            managedGroups = new CanvasGroup[targets.Length];
            managedGroupStates = new CanvasGroupState[targets.Length];
            for (int i = 0; i < targets.Length; i++)
            {
                CanvasGroup group = targets[i].GetComponent<CanvasGroup>();
                if (group == null) group = targets[i].gameObject.AddComponent<CanvasGroup>();
                managedGroups[i] = group;
                managedGroupStates[i] = new CanvasGroupState
                {
                    // Auth-choice transitions may leave a stale zero alpha on the native
                    // header. The form owns its own transition, so headers start from the
                    // visible localized state and fade with transitionAlpha below.
                    Alpha = i < 2 ? 1f : group.alpha,
                    Interactable = group.interactable,
                    BlocksRaycasts = group.blocksRaycasts
                };
            }
        }

        private void ApplyTransitionAlpha()
        {
            if (managedGroups == null || managedGroupStates == null) return;
            if (formArtGroup != null)
                formArtGroup.alpha = Ease((Time.unscaledTime - activatedAt) / .32f) * transitionAlpha;
            for (int i = 0; i < managedGroups.Length; i++)
            {
                CanvasGroup group = managedGroups[i];
                if (group == null) continue;
                CanvasGroupState state = managedGroupStates[i];
                group.alpha = state.Alpha * transitionAlpha;
                group.interactable = state.Interactable && transitionAlpha >= .999f;
                group.blocksRaycasts = state.BlocksRaycasts && transitionAlpha >= .999f;
            }
        }

        private void RestoreManagedGroups()
        {
            if (managedGroups == null || managedGroupStates == null) return;
            for (int i = 0; i < managedGroups.Length; i++)
            {
                CanvasGroup group = managedGroups[i];
                if (group == null) continue;
                CanvasGroupState state = managedGroupStates[i];
                group.alpha = state.Alpha;
                group.interactable = state.Interactable;
                group.blocksRaycasts = state.BlocksRaycasts;
            }
            transitionAlpha = 1f;
        }

        private void CaptureAndHideLegacyFrame()
        {
            if (legacyStateCaptured) return;
            legacyStateCaptured = true;
            hiddenLegacyObjects.Clear();
            windowSurfaceWasEnabled = windowSurface != null && windowSurface.enabled;
            if (windowSurface != null) windowSurface.enabled = false;
            string[] names =
            {
                "WindowBackground", "AvatarPane", "LanguageRuButton", "LanguageEnButton",
                "LanguageTrButton", "LanguageDeButton", "RegisterTabButton", "LoginTabButton"
            };
            Transform localTablet = window.Find("TabletBackdrop");
            Transform outerTablet = window.parent != null ? window.parent.Find("TabletBackdrop") : null;
            foreach (Transform tablet in new[] { localTablet, outerTablet })
            {
                if (tablet == null) continue;
                hiddenLegacyObjects.Add(new LegacyObjectState { Target = tablet.gameObject, WasActive = tablet.gameObject.activeSelf });
                tablet.gameObject.SetActive(false);
            }
            for (int i = 0; i < names.Length; i++)
            {
                Transform found = window.Find(names[i]);
                if (found == null || found == backgroundRoot || found == wordmarkRoot || found == cosmosRoot) continue;
                hiddenLegacyObjects.Add(new LegacyObjectState { Target = found.gameObject, WasActive = found.gameObject.activeSelf });
                found.gameObject.SetActive(false);
            }
        }

        private void RestoreLegacyFrame()
        {
            if (!legacyStateCaptured) return;
            if (windowSurface != null) windowSurface.enabled = windowSurfaceWasEnabled;
            for (int i = 0; i < hiddenLegacyObjects.Count; i++)
            {
                LegacyObjectState state = hiddenLegacyObjects[i];
                if (state.Target != null) state.Target.SetActive(state.WasActive);
            }
            hiddenLegacyObjects.Clear();
            legacyStateCaptured = false;
        }

        private void SetScreenRect(RectTransform target, Rect screen, Camera camera)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(window, screen.min, camera, out Vector2 min);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(window, screen.max, camera, out Vector2 max);
            target.anchorMin = target.anchorMax = target.pivot = new Vector2(.5f,.5f);
            target.localPosition = (min + max) * .5f; target.sizeDelta = max - min;
        }

        private void PlaceInFrame(RectTransform target, float x, float y, float width, float height)
        {
            Vector3 center = new Vector3((x + width * .5f) / DesignWidth * safeFrame.rect.width - safeFrame.rect.width * .5f,
                safeFrame.rect.height * .5f - (y + height * .5f) / DesignHeight * safeFrame.rect.height);
            target.anchorMin = target.anchorMax = target.pivot = new Vector2(.5f,.5f);
            target.localPosition = window.InverseTransformPoint(safeFrame.TransformPoint(center));
            target.sizeDelta = new Vector2(width / DesignWidth * safeFrame.rect.width,
                height / DesignHeight * safeFrame.rect.height);
        }

        private DLWVectorStationGraphic Graphic(Transform parent, string name, Sprite sprite, bool preserveAspect)
        {
            RectTransform rect = MakeRect(parent, name); Stretch(rect);
            var graphic = rect.gameObject.AddComponent<DLWVectorStationGraphic>();
            graphic.sprite = sprite; graphic.material = vectorMaterial; graphic.preserveAspect = preserveAspect;
            graphic.raycastTarget = false; return graphic;
        }

        private static TMP_Text Label(Transform parent, string name, string value)
        {
            TMP_Text label = MakeRect(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
            label.text = value;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            return label;
        }

        private static RectTransform MakeRect(Transform parent, string name)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Region(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(x / DesignWidth, 1f - (y + height) / DesignHeight);
            rect.anchorMax = new Vector2((x + width) / DesignWidth, 1f - y / DesignHeight);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static float Ease(float value)
        {
            value = Mathf.Clamp01(value); return value * value * (3f - 2f * value);
        }
    }
}
