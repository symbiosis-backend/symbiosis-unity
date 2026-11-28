using System.Collections;
using System.Collections.Generic;
using MahjongGame.Cosmic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame
{
    // Presentation-only adapter for the native-vector gender and profile-details steps.
    internal sealed class DLWProfileStepsV18 : MonoBehaviour
    {
        private const string Folder = "DynastyLegacy/ProfileStepsV18/";
        private const string CommonFolder = "DynastyLegacy/CharacterSelectionV01/";
        private const string FontPath = "DynastyLegacy/FirstPageV08/FirstPageSans";
        private const float DesignWidth = 1500f;
        private const float DesignHeight = 720f;
        private const float TransitionDuration = .72f;
        private float windowExpansion;
        private const float DetailsWindowScale = 1.13f;

        private enum PendingTransition
        {
            None,
            GenderToDetails,
            DetailsToGender
        }

        private sealed class ImageState
        {
            internal Color Color;
            internal Sprite Sprite;
            internal Sprite OverrideSprite;
            internal Material Material;
            internal bool Raycast;
            internal Image.Type Type;
            internal bool PreserveAspect;
        }

        private sealed class TextState
        {
            internal TMP_FontAsset Font;
            internal Material Material;
            internal bool AutoSize;
            internal float FontSize;
            internal FontStyles FontStyle;
            internal TextAlignmentOptions Alignment;
            internal Color Color;
            internal bool VertexGradient;
            internal TextWrappingModes Wrapping;
            internal TextOverflowModes Overflow;
            internal Vector4 Margin;
            internal float CharacterSpacing;
        }

        private sealed class GroupState
        {
            internal CanvasGroup Group;
            internal float Alpha;
            internal bool Interactable;
            internal bool BlocksRaycasts;
        }

        private RectTransform window, windowBackground, leftPane, rightPane, presentationRoot, safeFrame, designFrame;
        private RectTransform sharedCosmos;
        private TMP_Text title, subtitle, nameLabel, ageLabel, idText, stepText, errorText, avatarIndex;
        private TMP_Text maleTitle, femaleTitle, previousTitle, nextTitle, backTitle, continueTitle;
        private TMP_InputField nameInput, ageInput;
        private Image avatarPreview, avatarFrame;
        private Button previousAvatar, nextAvatar, maleButton, femaleButton, backButton, continueButton;
        private DLWVectorStationGraphic spaceDepth, stars, pageBackground;
        private DLWVectorStationGraphic maleCard, femaleCard, maleIcon, femaleIcon;
        private DLWVectorStationGraphic avatarFrameArt, previousArt, nextArt, backArt, continueArt;
        private Image previousShell, nextShell;
        private DLWVectorStationGraphic nameFieldArt, ageFieldArt;
        private Image commonPanel, maleCardShell, femaleCardShell, avatarMount, backShell, continueShell, idHintShell;
        private TMP_Text maleHelper, femaleHelper, maleSelectedLabel, femaleSelectedLabel;
        private GameObject maleCheck, femaleCheck;
        private Material vectorMaterial;
        private Sprite genderBackground, detailsBackground, neutralCard, selectedCard;
        private Sprite neutralFemaleCard, selectedFemaleCard, avatarFrameSprite, previousSprite, nextSprite;
        private Sprite primaryButtonSprite, secondaryButtonSprite, inputFieldSprite, maleIconSprite, femaleIconSprite, checkSprite;
        private Sprite commonPanelSprite, commonCardSprite, commonRowSprite, commonAvatarSprite;
        private readonly Dictionary<Image, ImageState> imageStates = new Dictionary<Image, ImageState>();
        private readonly Dictionary<TMP_Text, TextState> textStates = new Dictionary<TMP_Text, TextState>();
        private readonly Dictionary<GameObject, GroupState> groupStates = new Dictionary<GameObject, GroupState>();
        private bool active, detailsStep, maleSelected, femaleSelected;
        private float starClockOrigin;
        private PendingTransition pendingTransition;
        private Coroutine transitionRoutine;
        private Sprite transitionAvatar;
        private bool transitionMale;
        private string oldTitle, oldSubtitle, targetTitle, targetSubtitle;
        private string choiceHelper, selectedText;
        private RectTransform ghostRoot;
        private DLWVectorStationGraphic ghostCard, ghostFrame, ghostIcon;
        private Image ghostCardShell, ghostFrameImage;
        private Image ghostAvatar;
        private CanvasGroup ghostGroup;
        private static TMP_FontAsset profileFont;

        internal bool IsTransitioning => transitionRoutine != null || pendingTransition != PendingTransition.None;

        internal static DLWProfileStepsV18 TryInstall(
            RectTransform window, RectTransform windowBackground, RectTransform leftPane, RectTransform rightPane,
            TMP_Text title, TMP_Text subtitle, TMP_Text stepText,
            TMP_InputField nameInput, TMP_InputField ageInput, TMP_Text nameLabel, TMP_Text ageLabel,
            TMP_Text idText, TMP_Text errorText, Image avatarPreview, Image avatarFrame, TMP_Text avatarIndex,
            Button previousAvatar, Button nextAvatar, Button maleButton, Button femaleButton,
            Button backButton, Button continueButton)
        {
            if (!Application.isPlaying || window == null || leftPane == null || rightPane == null ||
                title == null || subtitle == null || nameInput == null || ageInput == null ||
                nameLabel == null || ageLabel == null || idText == null || errorText == null ||
                avatarPreview == null || avatarFrame == null || previousAvatar == null || nextAvatar == null ||
                maleButton == null || femaleButton == null || backButton == null || continueButton == null)
                return null;

            DLWProfileStepsV18 existing = window.GetComponent<DLWProfileStepsV18>();
            if (existing != null) return existing;
            Sprite spaceDepth = LoadRequired("space-depth");
            Sprite stars = LoadRequired("space-stars");
            Sprite gender = LoadRequired("gender-background");
            Sprite details = LoadRequired("details-background");
            Sprite card = LoadRequired("gender-card");
            Sprite cardSelected = LoadRequired("gender-card-selected");
            Sprite frame = LoadRequired("avatar-frame");
            Sprite previous = LoadRequired("avatar-prev");
            Sprite next = LoadRequired("avatar-next");
            Sprite primary = LoadRequired("button-primary");
            Sprite secondary = LoadRequired("button-secondary");
            Material material = global::DownloadedResources.Load<Material>("DynastyLegacy/Materials/dlw_station_vector_ui");
            if (spaceDepth == null || stars == null || gender == null || details == null || card == null ||
                cardSelected == null || frame == null || previous == null || next == null ||
                primary == null || secondary == null || material == null)
                return null;

            var adapter = window.gameObject.AddComponent<DLWProfileStepsV18>();
            adapter.Initialize(window, windowBackground, leftPane, rightPane, title, subtitle, stepText,
                nameInput, ageInput, nameLabel, ageLabel, idText, errorText, avatarPreview, avatarFrame,
                avatarIndex, previousAvatar, nextAvatar, maleButton, femaleButton, backButton, continueButton,
                spaceDepth, stars, gender, details, card, cardSelected, frame, previous, next, primary, secondary,
                material);
            return adapter;
        }

        internal bool PrepareStepChange(bool fromGender, bool toDetails, bool fromDetails, bool toGender,
            bool selectedMale, Sprite actualAvatar)
        {
            if (!active || IsTransitioning || !((fromGender && toDetails) || (fromDetails && toGender)))
                return false;
            pendingTransition = fromGender ? PendingTransition.GenderToDetails : PendingTransition.DetailsToGender;
            transitionMale = selectedMale;
            transitionAvatar = actualAvatar;
            oldTitle = title != null ? title.text : string.Empty;
            oldSubtitle = subtitle != null ? subtitle.text : string.Empty;
            return true;
        }

        internal void Present(bool enabled, bool showDetails, bool selectedMale, bool selectedFemale,
            string heading, string subheading, string helper, string chosen)
        {
            if(sharedCosmos!=null)sharedCosmos.gameObject.SetActive(enabled);
            if (!enabled)
            {
                if (active) RestoreLegacyPresentation();
                active = false;
                if (presentationRoot != null) presentationRoot.gameObject.SetActive(false);
                return;
            }

            active = true;
            if(pendingTransition==PendingTransition.None&&transitionRoutine==null)windowExpansion=showDetails?1f:0f;
            detailsStep = showDetails;
            maleSelected = selectedMale;
            femaleSelected = selectedFemale;
            targetTitle = heading ?? string.Empty;
            targetSubtitle = subheading ?? string.Empty;
            choiceHelper = helper ?? string.Empty;
            selectedText = chosen ?? string.Empty;
            presentationRoot.gameObject.SetActive(true);
            SetAuxiliaryVisuals(true);
            LayoutAndStyle();
            if (pendingTransition != PendingTransition.None && transitionRoutine == null)
            {
                PendingTransition direction = pendingTransition;
                pendingTransition = PendingTransition.None;
                transitionRoutine = StartCoroutine(PlayStepTransition(direction));
            }
            else if (transitionRoutine == null)
                ApplyStableVisibility();
        }

        private void Initialize(
            RectTransform owner, RectTransform legacyWindowBackground, RectTransform avatarPane, RectTransform detailsPane,
            TMP_Text header, TMP_Text subheader, TMP_Text legacyStepText,
            TMP_InputField nickname, TMP_InputField age, TMP_Text nicknameLabel, TMP_Text ageCaption,
            TMP_Text autoId, TMP_Text error, Image preview, Image frameImage, TMP_Text avatarCounter,
            Button previous, Button next, Button male, Button female, Button back, Button proceed,
            Sprite space, Sprite starLayer, Sprite genderPage, Sprite detailsPage, Sprite card,
            Sprite cardSelected, Sprite frame, Sprite previousArrow, Sprite nextArrow,
            Sprite primary, Sprite secondary, Material material)
        {
            window = owner; windowBackground = legacyWindowBackground; leftPane = avatarPane; rightPane = detailsPane;
            title = header; subtitle = subheader; stepText = legacyStepText;
            nameInput = nickname; ageInput = age; nameLabel = nicknameLabel; ageLabel = ageCaption;
            idText = autoId; errorText = error; avatarPreview = preview; avatarFrame = frameImage;
            avatarIndex = avatarCounter; previousAvatar = previous; nextAvatar = next;
            maleButton = male; femaleButton = female; backButton = back; continueButton = proceed;
            maleTitle=maleButton.GetComponentInChildren<TMP_Text>(true);
            femaleTitle=femaleButton.GetComponentInChildren<TMP_Text>(true);
            previousTitle=previousAvatar.GetComponentInChildren<TMP_Text>(true);
            nextTitle=nextAvatar.GetComponentInChildren<TMP_Text>(true);
            backTitle=backButton.GetComponentInChildren<TMP_Text>(true);
            continueTitle=continueButton.GetComponentInChildren<TMP_Text>(true);
            genderBackground = genderPage; detailsBackground = detailsPage; neutralCard = card; selectedCard = cardSelected;
            neutralFemaleCard = LoadOptional("gender-card-female");
            selectedFemaleCard = LoadOptional("gender-card-female-selected");
            avatarFrameSprite = frame; previousSprite = previousArrow; nextSprite = nextArrow;
            primaryButtonSprite = primary; secondaryButtonSprite = secondary;
            inputFieldSprite = LoadOptional("input-field"); maleIconSprite = LoadOptional("icon-male");
            femaleIconSprite = LoadOptional("icon-female"); checkSprite = LoadOptional("check-selected");
            commonPanelSprite = global::DownloadedResources.Load<Sprite>(CommonFolder + "panel-shell");
            commonCardSprite = global::DownloadedResources.Load<Sprite>(CommonFolder + "card-shell");
            commonRowSprite = global::DownloadedResources.Load<Sprite>(CommonFolder + "row-shell");
            commonAvatarSprite = global::DownloadedResources.Load<Sprite>(CommonFolder + "avatar-mount");
            vectorMaterial = material; starClockOrigin = Time.unscaledTime;

            sharedCosmos=DLWEntryCosmosV26.Attach(window,vectorMaterial).Root;sharedCosmos.SetAsFirstSibling();sharedCosmos.gameObject.SetActive(false);
            CaptureExistingPresentation();
            presentationRoot = MakeRect(window, "ProfileStepsV18Presentation");
            Stretch(presentationRoot);
            var cover = presentationRoot.gameObject.AddComponent<Image>();
            cover.color = Color.clear; cover.raycastTarget = false;
            safeFrame = MakeRect(presentationRoot, "SymmetricSafeFrame");
            spaceDepth = Graphic(safeFrame, "SpaceDepth", space, false);
            stars = Graphic(safeFrame, "SlowStars", starLayer, false);
            spaceDepth.gameObject.SetActive(false);stars.gameObject.SetActive(false);
            designFrame = MakeRect(safeFrame, "CenteredDesignFrame");
            pageBackground = Graphic(designFrame, "PageBackground", genderBackground, false);
            commonPanel = AddSlicedImage(designFrame, "CommonProfilePanel", commonPanelSprite);
            if (commonPanel != null)
                commonPanel.transform.SetAsLastSibling();

            maleCard = AddButtonVector(maleButton, "MaleCardV18", neutralCard);
            femaleCard = AddButtonVector(femaleButton, "FemaleCardV18", neutralFemaleCard ?? neutralCard);
            maleCardShell = AddButtonImage(maleButton, "MaleCardShellV18", commonCardSprite);
            femaleCardShell = AddButtonImage(femaleButton, "FemaleCardShellV18", commonCardSprite);
            maleIcon = AddButtonVector(maleButton, "MaleIconV18", maleIconSprite);
            femaleIcon = AddButtonVector(femaleButton, "FemaleIconV18", femaleIconSprite);
            if (maleIcon != null) maleIcon.transform.SetAsLastSibling();
            if (femaleIcon != null) femaleIcon.transform.SetAsLastSibling();
            maleHelper = AddLabel(maleButton.transform, "MaleHelperV18");
            femaleHelper = AddLabel(femaleButton.transform, "FemaleHelperV18");
            maleSelectedLabel = AddLabel(maleButton.transform, "MaleSelectedV18");
            femaleSelectedLabel = AddLabel(femaleButton.transform, "FemaleSelectedV18");
            maleCheck = AddCheck(maleButton.transform, "MaleCheckV18");
            femaleCheck = AddCheck(femaleButton.transform, "FemaleCheckV18");

            // The frame SVG has an opaque centre, so it is deliberately below the real avatar image.
            avatarFrameArt = Graphic(avatarFrame.transform.parent, "AvatarFrameV18", avatarFrameSprite, false);
            avatarMount = AddSlicedImage(avatarFrame.transform.parent, "AvatarMountV18", commonAvatarSprite);
            if(avatarMount!=null)avatarMount.type=Image.Type.Simple;
            avatarFrameArt.transform.SetSiblingIndex(Mathf.Max(0, avatarPreview.transform.GetSiblingIndex()));
            if (avatarMount != null) avatarMount.transform.SetSiblingIndex(Mathf.Max(0, avatarPreview.transform.GetSiblingIndex()));
            avatarPreview.transform.SetAsLastSibling();
            previousArt = AddButtonVector(previousAvatar, "PreviousV18", previousSprite);
            nextArt = AddButtonVector(nextAvatar, "NextV18", nextSprite);
            previousShell=AddButtonImage(previousAvatar,"PreviousShellV18",commonRowSprite);
            nextShell=AddButtonImage(nextAvatar,"NextShellV18",commonRowSprite);
            backArt = AddButtonVector(backButton, "BackV18", secondaryButtonSprite);
            continueArt = AddButtonVector(continueButton, "ContinueV18", primaryButtonSprite);
            backShell = AddButtonImage(backButton, "BackShellV18", commonRowSprite);
            continueShell = AddButtonImage(continueButton, "ContinueShellV18", commonRowSprite);
            nameFieldArt = AddFieldVector(nameInput, "NameFieldV18", inputFieldSprite);
            ageFieldArt = AddFieldVector(ageInput, "AgeFieldV18", inputFieldSprite);
            idHintShell = AddSlicedImage(rightPane, "IdHintShellV18", commonRowSprite);
            presentationRoot.gameObject.SetActive(false);
            SetAuxiliaryVisuals(false);
        }

        private void LateUpdate()
        {
            if (!active) return;
            LayoutAndStyle();
            float phase = (Time.unscaledTime - starClockOrigin) * (Mathf.PI * 2f / 24f);
            float x = 12f * Mathf.Sin(phase);
            float y = 4f * (1f - Mathf.Cos(phase));
            stars.rectTransform.anchoredPosition = new Vector2(x * safeFrame.rect.width / DesignWidth,
                -y * safeFrame.rect.height / DesignHeight);
        }

        private void OnDisable()
        {
            if (active)
                RestoreLegacyPresentation();
            active = false;
            if (presentationRoot != null)
                presentationRoot.gameObject.SetActive(false);
        }

        private void LayoutAndStyle()
        {
            Canvas canvas = window.GetComponentInParent<Canvas>();
            if (canvas != null) canvas = canvas.rootCanvas;
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            if(sharedCosmos!=null){SetScreenRect(sharedCosmos,new Rect(0,0,Screen.width,Screen.height),camera);sharedCosmos.SetAsFirstSibling();}
            SetScreenRect(safeFrame, LandscapeUiFrame.SymmetricSafeArea(Screen.safeArea), camera);
            float uniformScale = Mathf.Min(safeFrame.rect.width / DesignWidth, safeFrame.rect.height / DesignHeight) * Mathf.Lerp(1f,DetailsWindowScale,windowExpansion);
            designFrame.anchorMin = designFrame.anchorMax = designFrame.pivot = new Vector2(.5f, .5f);
            designFrame.anchoredPosition = Vector2.zero;
            designFrame.sizeDelta = new Vector2(DesignWidth * uniformScale, DesignHeight * uniformScale);
            presentationRoot.SetAsLastSibling();
            title.transform.SetAsLastSibling(); subtitle.transform.SetAsLastSibling();
            leftPane.SetAsLastSibling(); rightPane.SetAsLastSibling();
            if (ghostRoot != null) ghostRoot.SetAsLastSibling();
            MakeLegacySurfaceTransparent(window.GetComponent<Image>());
            MakeLegacySurfaceTransparent(windowBackground != null ? windowBackground.GetComponent<Image>() : null);
            MakeLegacySurfaceTransparent(leftPane.GetComponent<Image>());
            MakeLegacySurfaceTransparent(rightPane.GetComponent<Image>());

            pageBackground.sprite = detailsStep ? detailsBackground : genderBackground;
            pageBackground.gameObject.SetActive(commonPanel == null);
            if (commonPanel != null)
            {
                commonPanel.gameObject.SetActive(true);
                Place(commonPanel.rectTransform, 220f, 68f, 1060f, 584f);
            }
            float scale = uniformScale;
            Place(title.rectTransform, 300f, 88f, 900f, 51f);
            Place(subtitle.rectTransform, 350f, 143f, 800f, 30f);
            StyleText(title, 42f * scale, new Color(.91f, .87f, .78f), TextAlignmentOptions.Center, FontStyles.Normal);
            StyleText(subtitle, 20f * scale, new Color(.66f, .74f, .71f), TextAlignmentOptions.Center, FontStyles.Normal);
            if (transitionRoutine == null) { title.text = targetTitle; subtitle.text = targetSubtitle; }
            SetGroup(stepText != null ? stepText.gameObject : null, 0f, false);
            if (detailsStep) LayoutDetails(scale); else LayoutGender(scale);
            LayoutFooter(scale); LayoutError(scale);
        }

        private void LayoutGender(float scale)
        {
            Rect maleRect = GenderCardRect(true);
            Rect femaleRect = GenderCardRect(false);
            Place((RectTransform)maleButton.transform, maleRect.x, maleRect.y, maleRect.width, maleRect.height);
            Place((RectTransform)femaleButton.transform, femaleRect.x, femaleRect.y, femaleRect.width, femaleRect.height);
            maleCard.sprite = maleSelected ? selectedCard : neutralCard;
            femaleCard.sprite = femaleSelected ? selectedFemaleCard ?? selectedCard : neutralFemaleCard ?? neutralCard;
            maleCard.gameObject.SetActive(maleCardShell == null);
            femaleCard.gameObject.SetActive(femaleCardShell == null);
            if (maleCardShell != null) maleCardShell.color = maleSelected ? new Color(1f,.90f,.67f,1f) : Color.white;
            if (femaleCardShell != null) femaleCardShell.color = femaleSelected ? new Color(1f,.90f,.67f,1f) : Color.white;
            TMP_Text maleLabel = maleTitle;
            TMP_Text femaleLabel = femaleTitle;
            Place(maleLabel != null ? maleLabel.rectTransform : null, 467f, 273f, 205f, 46f);
            Place(femaleLabel != null ? femaleLabel.rectTransform : null, 937f, 273f, 205f, 46f);
            StyleText(maleLabel, 31f * scale, new Color(.93f, .91f, .85f), TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            StyleText(femaleLabel, 31f * scale, new Color(.93f, .91f, .85f), TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            Place(maleHelper.rectTransform, 467f, 332f, 205f, 64f);
            Place(femaleHelper.rectTransform, 937f, 332f, 205f, 64f);
            maleHelper.text = GameLocalization.Text("dlw.identity.male"); femaleHelper.text = GameLocalization.Text("dlw.identity.female");
            StyleText(maleHelper, 28f * scale, new Color(.64f, .73f, .72f), TextAlignmentOptions.TopLeft, FontStyles.Normal);
            StyleText(femaleHelper, 28f * scale, new Color(.64f, .73f, .72f), TextAlignmentOptions.TopLeft, FontStyles.Normal);
            ConfigureHelperText(maleHelper); ConfigureHelperText(femaleHelper);
            Place(maleSelectedLabel.rectTransform, 467f, 422f, 190f, 36f);
            Place(femaleSelectedLabel.rectTransform, 937f, 422f, 190f, 36f);
            maleSelectedLabel.text = femaleSelectedLabel.text = selectedText;
            StyleText(maleSelectedLabel, 21f * scale, new Color(.93f, .80f, .55f), TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            StyleText(femaleSelectedLabel, 21f * scale, new Color(.93f, .80f, .55f), TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            maleSelectedLabel.gameObject.SetActive(maleSelected); femaleSelectedLabel.gameObject.SetActive(femaleSelected);
            Place(maleIcon != null ? maleIcon.rectTransform : null, 347f, 280f, 96f, 96f);
            Place(femaleIcon != null ? femaleIcon.rectTransform : null, 817f, 280f, 96f, 96f);
            Place(maleCheck != null ? (RectTransform)maleCheck.transform : null, 664f, 264f, 28f, 28f);
            Place(femaleCheck != null ? (RectTransform)femaleCheck.transform : null, 1134f, 264f, 28f, 28f);
            if (maleCheck != null) maleCheck.SetActive(maleSelected);
            if (femaleCheck != null) femaleCheck.SetActive(femaleSelected);
            if (maleCardShell != null) maleCardShell.transform.SetAsFirstSibling(); else maleCard.transform.SetAsFirstSibling();
            if (femaleCardShell != null) femaleCardShell.transform.SetAsFirstSibling(); else femaleCard.transform.SetAsFirstSibling();
            if (maleIcon != null) maleIcon.transform.SetAsLastSibling();
            if (femaleIcon != null) femaleIcon.transform.SetAsLastSibling();
            if (maleLabel != null) maleLabel.transform.SetAsLastSibling();
            if (femaleLabel != null) femaleLabel.transform.SetAsLastSibling();
            StyleButtonHitArea(maleButton); StyleButtonHitArea(femaleButton);
            continueArt.color = maleSelected || femaleSelected ? Color.white : new Color(.52f, .58f, .58f, 1f);
            if (continueShell != null)
                continueShell.color = maleSelected || femaleSelected ? Color.white : new Color(.48f,.53f,.54f,1f);
        }

        private static Rect GenderCardRect(bool male)
        { return male ? new Rect(315f,230f,400f,290f) : new Rect(785f,230f,400f,290f); }

        private static Rect DetailsAvatarRect()
        { return new Rect(322.5f,180f,315f,315f); }

        private static void ConfigureHelperText(TMP_Text text)
        {
            if(text==null)return;
            text.enableAutoSizing=true; text.fontSizeMin=Mathf.Max(10f,text.fontSize*.72f); text.fontSizeMax=text.fontSize;
            text.textWrappingMode=TextWrappingModes.Normal; text.overflowMode=TextOverflowModes.Ellipsis;
        }

        private static void HideLegacyButtonLabel(TMP_Text label)
        {
            if(label!=null)label.color=Color.clear;
        }

        private void LayoutDetails(float scale)
        {
            Rect avatarRect = DetailsAvatarRect();
            Place(avatarFrameArt.rectTransform, avatarRect.x, avatarRect.y, avatarRect.width, avatarRect.height);
            Place(avatarFrame.rectTransform, avatarRect.x, avatarRect.y, avatarRect.width, avatarRect.height);
            Place(avatarMount != null ? avatarMount.rectTransform : null, avatarRect.x, avatarRect.y, avatarRect.width, avatarRect.height);
            Place(avatarPreview.rectTransform, avatarRect.x+28f, avatarRect.y+28f, avatarRect.width-56f, avatarRect.height-56f);
            Place((RectTransform)previousAvatar.transform, 325f, 505f, 100f, 52f);
            Place((RectTransform)nextAvatar.transform, 535f, 505f, 100f, 52f);
            Place(avatarIndex != null ? avatarIndex.rectTransform : null, 425f, 509f, 110f, 44f);
            StyleText(avatarIndex, 23f * scale, new Color(.70f, .77f, .73f), TextAlignmentOptions.Center, FontStyles.Normal);
            Place(nameLabel.rectTransform, 785f, 232f, 430f, 30f);
            Place((RectTransform)nameInput.transform, 785f, 270f, 430f, 72f);
            Place(ageLabel.rectTransform, 785f, 362f, 430f, 30f);
            Place((RectTransform)ageInput.transform, 785f, 400f, 220f, 72f);
            Place(idHintShell != null ? idHintShell.rectTransform : null, 785f, 492f, 430f, 48f);
            Place(idText.rectTransform, 805f, 499f, 390f, 34f);
            if(idHintShell!=null)idHintShell.transform.SetSiblingIndex(Mathf.Max(0,idText.transform.GetSiblingIndex()));
            idText.transform.SetAsLastSibling();
            StyleText(nameLabel, 19f * scale, new Color(.84f, .76f, .58f), TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            StyleText(ageLabel, 19f * scale, new Color(.84f, .76f, .58f), TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            nameLabel.characterSpacing = 2f * scale; ageLabel.characterSpacing = 2f * scale;
            StyleInput(nameInput, 24f * scale); StyleInput(ageInput, 24f * scale);
            StyleText(idText, 18f * scale, new Color(.76f, .83f, .82f), TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            StyleButtonHitArea(previousAvatar); StyleButtonHitArea(nextAvatar);
            previousArt.gameObject.SetActive(previousShell==null);nextArt.gameObject.SetActive(nextShell==null);
            if(previousShell!=null){previousShell.transform.SetAsFirstSibling();previousTitle.text="‹";Stretch(previousTitle.rectTransform);StyleText(previousTitle,36f*scale,new Color(.82f,.70f,.47f),TextAlignmentOptions.Center,FontStyles.Normal);previousTitle.transform.SetAsLastSibling();}
            else HideLegacyButtonLabel(previousTitle);
            if(nextShell!=null){nextShell.transform.SetAsFirstSibling();nextTitle.text="›";Stretch(nextTitle.rectTransform);StyleText(nextTitle,36f*scale,new Color(.82f,.70f,.47f),TextAlignmentOptions.Center,FontStyles.Normal);nextTitle.transform.SetAsLastSibling();}
            else HideLegacyButtonLabel(nextTitle);
            avatarFrame.color = Color.clear; avatarFrame.raycastTarget = false;
            avatarPreview.preserveAspect = true; avatarPreview.raycastTarget = false;
            avatarFrameArt.gameObject.SetActive(avatarMount == null);
            if (avatarMount != null) avatarMount.transform.SetSiblingIndex(0); else avatarFrameArt.transform.SetSiblingIndex(0);
            avatarPreview.transform.SetAsLastSibling();
            continueArt.color = Color.white;
            if (continueShell != null) continueShell.color = Color.white;
        }

        private void LayoutFooter(float scale)
        {
            Place((RectTransform)backButton.transform, 315f, 565f, 280f, 68f);
            Place((RectTransform)continueButton.transform, 905f, 565f, 280f, 68f);
            StyleButtonHitArea(backButton); StyleButtonHitArea(continueButton);
            backArt.gameObject.SetActive(backShell == null); continueArt.gameObject.SetActive(continueShell == null);
            if (backShell != null) { backShell.color=Color.white; backShell.transform.SetAsFirstSibling(); }
            if (continueShell != null) continueShell.transform.SetAsFirstSibling();
            StyleText(backTitle, 23f * scale, new Color(.89f, .86f, .78f), TextAlignmentOptions.Center, FontStyles.Bold);
            StyleText(continueTitle, 23f * scale, new Color(.93f, .86f, .70f), TextAlignmentOptions.Center, FontStyles.Bold);
            TMP_Text backLabel=backTitle;
            TMP_Text continueLabel=continueTitle;
            if(backLabel!=null)backLabel.transform.SetAsLastSibling();
            if(continueLabel!=null)continueLabel.transform.SetAsLastSibling();
        }

        private void LayoutError(float scale)
        {
            Place(errorText.rectTransform, 410f, 181f, 680f, 52f);
            StyleText(errorText, 18f * scale, new Color(1f, .48f, .42f), TextAlignmentOptions.Center, FontStyles.Bold);
        }

        private IEnumerator PlayStepTransition(PendingTransition direction)
        {
            bool forward = direction == PendingTransition.GenderToDetails;
            windowExpansion=forward?0f:1f;
            detailsStep = forward; LayoutAndStyle(); SetTemporarySourceObjects(forward, true); CreateGhost(forward);
            title.text = oldTitle ?? string.Empty; subtitle.text = oldSubtitle ?? string.Empty;
            bool headingSwapped = false;
            SetAllInteraction(false);
            if (forward) { SetGenderAlpha(1f, false); SetDetailsAlpha(0f, false); SetAvatarAlpha(0f, false); }
            else { SetGenderAlpha(0f, false); SetDetailsAlpha(1f, false); SetAvatarAlpha(0f, false); }

            for (float elapsed = 0f; elapsed < TransitionDuration; elapsed += Time.unscaledDeltaTime)
            {
                float t = Mathf.Clamp01(elapsed / TransitionDuration);
                windowExpansion=forward?Ease(t):1f-Ease(t);
                LayoutAndStyle();
                LayoutGhost(Ease(Mathf.Clamp01(t / .80f)), forward);
                float headingAlpha;
                if (t < .43f) headingAlpha = 1f - Ease(t / .32f);
                else
                {
                    if (!headingSwapped) { title.text = targetTitle; subtitle.text = targetSubtitle; headingSwapped = true; }
                    headingAlpha = Ease((t - .43f) / .34f);
                }
                SetGroup(title.gameObject, headingAlpha, false); SetGroup(subtitle.gameObject, headingAlpha, false);
                if (forward)
                {
                    SetGenderAlpha(1f - Ease(t / .36f), false);
                    float reveal = Ease((t - .58f) / .30f);
                    SetDetailsAlpha(reveal, false); SetFooterAlpha(Ease((t - .66f) / .25f), false);
                    SetAvatarAlpha(t < .82f ? 0f : Ease((t - .82f) / .15f), false);
                    if (ghostGroup != null && t > .84f) ghostGroup.alpha = 1f - Ease((t - .84f) / .16f);
                }
                else
                {
                    SetDetailsAlpha(1f - Ease(t / .34f), false);
                    SetFooterAlpha(t < .52f ? 1f - Ease(t / .28f) : Ease((t - .52f) / .34f), false);
                    SetGenderAlpha(Ease((t - .58f) / .28f), false);
                    if (ghostGroup != null && t > .86f) ghostGroup.alpha = 1f - Ease((t - .86f) / .14f);
                }
                yield return null;
            }

            windowExpansion=forward?1f:0f;LayoutAndStyle();
            title.text = targetTitle; subtitle.text = targetSubtitle;
            SetGroup(title.gameObject, 1f, false); SetGroup(subtitle.gameObject, 1f, false);
            DestroyGhost(); SetTemporarySourceObjects(forward, false);
            transitionRoutine = null; transitionAvatar = null; ApplyStableVisibility();
        }

        private void CreateGhost(bool forward)
        {
            DestroyGhost();
            ghostRoot = MakeRect(window, "ProfileStepTransitionV18");
            ghostRoot.anchorMin = ghostRoot.anchorMax = ghostRoot.pivot = new Vector2(.5f, .5f);
            ghostGroup = ghostRoot.gameObject.AddComponent<CanvasGroup>();
            ghostGroup.interactable = false; ghostGroup.blocksRaycasts = false;
            if (commonCardSprite != null)
                ghostCardShell = AddSlicedImage(ghostRoot, "Card", commonCardSprite);
            else
                ghostCard = Graphic(ghostRoot, "Card", transitionMale ? selectedCard : selectedFemaleCard ?? selectedCard, false);
            if (commonAvatarSprite != null)
            {
                ghostFrameImage = AddSlicedImage(ghostRoot, "Frame", commonAvatarSprite);
                ghostFrameImage.type=Image.Type.Simple;
            }
            else
                ghostFrame = Graphic(ghostRoot, "Frame", avatarFrameSprite, false);
            Sprite icon = transitionMale ? maleIconSprite : femaleIconSprite;
            ghostIcon = icon != null ? Graphic(ghostRoot, "Icon", icon, true) : null;
            RectTransform portraitRect = MakeRect(ghostRoot, "ActualAvatar");
            float inset=commonAvatarSprite!=null ? .085f : .05f;
            portraitRect.anchorMin = new Vector2(inset, inset); portraitRect.anchorMax = new Vector2(1f-inset, 1f-inset);
            portraitRect.offsetMin = portraitRect.offsetMax = Vector2.zero;
            ghostAvatar = portraitRect.gameObject.AddComponent<Image>();
            ghostAvatar.sprite = transitionAvatar; ghostAvatar.preserveAspect = true; ghostAvatar.raycastTarget = false;
            ghostAvatar.enabled = transitionAvatar != null;
            if(ghostCardShell!=null)ghostCardShell.transform.SetAsFirstSibling(); else ghostCard.transform.SetAsFirstSibling();
            if(ghostFrameImage!=null)ghostFrameImage.transform.SetSiblingIndex(1); else ghostFrame.transform.SetSiblingIndex(1);
            ghostAvatar.transform.SetAsLastSibling();
            LayoutGhost(0f, forward);
        }

        private void LayoutGhost(float progress, bool forward)
        {
            if (ghostRoot == null) return;
            Rect card = GenderCardRect(transitionMale);
            Rect avatar = DetailsAvatarRect();
            Rect current = LerpRect(forward ? card : avatar, forward ? avatar : card, progress);
            Place(ghostRoot, current.x, current.y, current.width, current.height);
            float avatarReveal = forward ? Ease((progress - .25f) / .55f) : 1f - Ease((progress - .25f) / .55f);
            if(ghostCardShell!=null)ghostCardShell.color = new Color(1f, .90f, .67f, 1f-avatarReveal);
            if(ghostCard!=null)ghostCard.color = new Color(1f, 1f, 1f, 1f - avatarReveal);
            if (ghostIcon != null)
            {
                ghostIcon.color = new Color(1f, 1f, 1f, 1f - avatarReveal);
                ghostIcon.rectTransform.anchorMin = new Vector2(.12f, .14f); ghostIcon.rectTransform.anchorMax = new Vector2(.31f, .42f);
                ghostIcon.rectTransform.offsetMin = ghostIcon.rectTransform.offsetMax = Vector2.zero;
            }
            if(ghostFrameImage!=null)ghostFrameImage.color = new Color(1f, 1f, 1f, avatarReveal);
            if(ghostFrame!=null)ghostFrame.color = new Color(1f, 1f, 1f, avatarReveal);
            ghostAvatar.color = new Color(1f, 1f, 1f, avatarReveal);
            ghostRoot.SetAsLastSibling();
        }

        internal void SetEntryTransitionAlpha(float alpha)
        {
            bool interactive=alpha>=.999f;
            SetGroup(title.gameObject,alpha,false);SetGroup(subtitle.gameObject,alpha,false);
            SetGroup(commonPanel!=null?commonPanel.gameObject:null,alpha,false);
            SetGenderAlpha(detailsStep?0f:alpha,interactive&&!detailsStep);
            SetDetailsAlpha(detailsStep?alpha:0f,interactive&&detailsStep);
            SetAvatarAlpha(detailsStep?alpha:0f,interactive&&detailsStep);
            SetFooterAlpha(alpha,interactive);
        }

        private void ApplyStableVisibility()
        {
            SetGroup(title.gameObject, 1f, false); SetGroup(subtitle.gameObject, 1f, false); SetFooterAlpha(1f, true);
            if (detailsStep) { SetGenderAlpha(0f, false); SetDetailsAlpha(1f, true); SetAvatarAlpha(1f, true); }
            else { SetGenderAlpha(1f, true); SetDetailsAlpha(0f, false); SetAvatarAlpha(0f, false); }
        }

        private void SetAllInteraction(bool enabled)
        {
            foreach (GameObject item in ManagedInteractiveObjects())
            {
                GroupState state = GetGroupState(item);
                if (state == null) continue;
                state.Group.interactable = enabled; state.Group.blocksRaycasts = enabled;
            }
        }

        private IEnumerable<GameObject> ManagedInteractiveObjects()
        {
            yield return maleButton.gameObject; yield return femaleButton.gameObject;
            yield return nameInput.gameObject; yield return ageInput.gameObject;
            yield return previousAvatar.gameObject; yield return nextAvatar.gameObject;
            yield return backButton.gameObject; yield return continueButton.gameObject;
        }

        private void SetGenderAlpha(float alpha, bool interactive)
        { SetGroup(maleButton.gameObject, alpha, interactive); SetGroup(femaleButton.gameObject, alpha, interactive); }

        private void SetDetailsAlpha(float alpha, bool interactive)
        {
            SetGroup(nameInput.gameObject, alpha, interactive); SetGroup(ageInput.gameObject, alpha, interactive);
            SetGroup(nameLabel.gameObject, alpha, false); SetGroup(ageLabel.gameObject, alpha, false); SetGroup(idText.gameObject, alpha, false);
            SetGroup(idHintShell!=null?idHintShell.gameObject:null,alpha,false);
        }

        private void SetAvatarAlpha(float alpha, bool interactive)
        {
            SetGroup(avatarPreview.gameObject, alpha, false); SetGroup(avatarFrame.gameObject, alpha, false);
            SetGroup(avatarFrameArt.gameObject, alpha, false);
            SetGroup(avatarMount!=null?avatarMount.gameObject:null,alpha,false);
            SetGroup(previousAvatar.gameObject, alpha, interactive); SetGroup(nextAvatar.gameObject, alpha, interactive);
            SetGroup(avatarIndex != null ? avatarIndex.gameObject : null, alpha, false);
        }

        private void SetFooterAlpha(float alpha, bool interactive)
        { SetGroup(backButton.gameObject, alpha, interactive); SetGroup(continueButton.gameObject, alpha, interactive); }

        private void SetTemporarySourceObjects(bool forward, bool visible)
        {
            if (visible)
            {
                foreach (GameObject item in new[] { maleButton.gameObject, femaleButton.gameObject, nameInput.gameObject,
                             ageInput.gameObject, nameLabel.gameObject, ageLabel.gameObject, idText.gameObject,
                             avatarPreview.gameObject, avatarFrame.gameObject,
                             previousAvatar.gameObject, nextAvatar.gameObject }) item.SetActive(true);
                if(avatarFrameArt!=null)avatarFrameArt.gameObject.SetActive(avatarMount==null);
                if(avatarMount!=null)avatarMount.gameObject.SetActive(true);
                if(idHintShell!=null)idHintShell.gameObject.SetActive(true);
                if (avatarIndex != null) avatarIndex.gameObject.SetActive(true);
                return;
            }
            if (forward) { maleButton.gameObject.SetActive(false); femaleButton.gameObject.SetActive(false); }
            else
            {
                foreach (GameObject item in new[] { nameInput.gameObject, ageInput.gameObject, nameLabel.gameObject,
                             ageLabel.gameObject, idText.gameObject, avatarPreview.gameObject, avatarFrame.gameObject,
                             previousAvatar.gameObject, nextAvatar.gameObject }) item.SetActive(false);
                if(avatarFrameArt!=null)avatarFrameArt.gameObject.SetActive(false);
                if(avatarMount!=null)avatarMount.gameObject.SetActive(false);
                if(idHintShell!=null)idHintShell.gameObject.SetActive(false);
                if (avatarIndex != null) avatarIndex.gameObject.SetActive(false);
            }
        }

        private void CancelTransition()
        {
            if (transitionRoutine != null) { StopCoroutine(transitionRoutine); transitionRoutine = null; }
            pendingTransition = PendingTransition.None; transitionAvatar = null; DestroyGhost(); RestoreGroups();
        }

        private void DestroyGhost()
        {
            if (ghostRoot != null) Destroy(ghostRoot.gameObject);
            ghostRoot = null; ghostCard = null; ghostFrame = null; ghostIcon = null; ghostAvatar = null; ghostGroup = null;
            ghostCardShell=null; ghostFrameImage=null;
        }

        private void CaptureExistingPresentation()
        {
            CaptureImage(window.GetComponent<Image>());
            CaptureImage(windowBackground != null ? windowBackground.GetComponent<Image>() : null);
            CaptureImage(leftPane.GetComponent<Image>()); CaptureImage(rightPane.GetComponent<Image>()); CaptureImage(avatarFrame);
            foreach (Button button in new[] { maleButton, femaleButton, previousAvatar, nextAvatar, backButton, continueButton })
                CaptureImage(button != null ? button.image : null);
            CaptureImage(nameInput.targetGraphic as Image); CaptureImage(ageInput.targetGraphic as Image);
            foreach (TMP_Text text in new[] { title, subtitle, stepText, nameLabel, ageLabel, idText, errorText, avatarIndex,
                         nameInput.textComponent, nameInput.placeholder as TMP_Text, ageInput.textComponent, ageInput.placeholder as TMP_Text,
                         maleButton.GetComponentInChildren<TMP_Text>(true), femaleButton.GetComponentInChildren<TMP_Text>(true),
                         previousAvatar.GetComponentInChildren<TMP_Text>(true), nextAvatar.GetComponentInChildren<TMP_Text>(true),
                         backButton.GetComponentInChildren<TMP_Text>(true), continueButton.GetComponentInChildren<TMP_Text>(true) })
                CaptureText(text);
        }

        private void RestoreLegacyPresentation()
        {
            CancelTransition();
            foreach (KeyValuePair<Image, ImageState> pair in imageStates)
            {
                if (pair.Key == null) continue;
                ImageState s = pair.Value; pair.Key.color = s.Color; pair.Key.sprite = s.Sprite;
                pair.Key.overrideSprite = s.OverrideSprite; pair.Key.material = s.Material; pair.Key.raycastTarget = s.Raycast;
                pair.Key.type = s.Type; pair.Key.preserveAspect = s.PreserveAspect;
            }
            foreach (KeyValuePair<TMP_Text, TextState> pair in textStates)
            {
                if (pair.Key == null) continue;
                TextState s = pair.Value; pair.Key.font = s.Font; pair.Key.fontSharedMaterial = s.Material;
                pair.Key.enableAutoSizing = s.AutoSize; pair.Key.fontSize = s.FontSize; pair.Key.fontStyle = s.FontStyle;
                pair.Key.alignment = s.Alignment; pair.Key.color = s.Color; pair.Key.enableVertexGradient = s.VertexGradient;
                pair.Key.textWrappingMode = s.Wrapping; pair.Key.overflowMode = s.Overflow; pair.Key.margin = s.Margin;
                pair.Key.characterSpacing = s.CharacterSpacing;
            }
            RestoreGroups(); SetAuxiliaryVisuals(false);
        }

        private void RestoreGroups()
        {
            foreach (GroupState state in groupStates.Values)
            {
                if (state.Group == null) continue;
                state.Group.alpha = state.Alpha; state.Group.interactable = state.Interactable;
                state.Group.blocksRaycasts = state.BlocksRaycasts;
            }
        }

        private void CaptureImage(Image image)
        {
            if (image == null || imageStates.ContainsKey(image)) return;
            imageStates.Add(image, new ImageState { Color = image.color, Sprite = image.sprite, OverrideSprite = image.overrideSprite,
                Material = image.material, Raycast = image.raycastTarget, Type = image.type, PreserveAspect = image.preserveAspect });
        }

        private void CaptureText(TMP_Text text)
        {
            if (text == null || textStates.ContainsKey(text)) return;
            textStates.Add(text, new TextState { Font = text.font, Material = text.fontSharedMaterial,
                AutoSize = text.enableAutoSizing, FontSize = text.fontSize, FontStyle = text.fontStyle,
                Alignment = text.alignment, Color = text.color, VertexGradient = text.enableVertexGradient,
                Wrapping = text.textWrappingMode, Overflow = text.overflowMode, Margin = text.margin,
                CharacterSpacing = text.characterSpacing });
        }

        private void SetAuxiliaryVisuals(bool visible)
        {
            foreach (DLWVectorStationGraphic art in new[] { maleCard, femaleCard, maleIcon, femaleIcon, avatarFrameArt,
                         previousArt, nextArt, backArt, continueArt, nameFieldArt, ageFieldArt })
                if (art != null) art.gameObject.SetActive(visible);
            foreach(Image image in new[] { commonPanel, maleCardShell, femaleCardShell, avatarMount, backShell,
                         continueShell, idHintShell, previousShell, nextShell })
                if(image!=null)image.gameObject.SetActive(visible);
            if(visible)
            {
                if(commonPanel!=null)pageBackground.gameObject.SetActive(false);
                if(previousShell!=null&&previousArt!=null)previousArt.gameObject.SetActive(false);
                if(nextShell!=null&&nextArt!=null)nextArt.gameObject.SetActive(false);
                if(maleCardShell!=null&&maleCard!=null)maleCard.gameObject.SetActive(false);
                if(femaleCardShell!=null&&femaleCard!=null)femaleCard.gameObject.SetActive(false);
                if(avatarMount!=null&&avatarFrameArt!=null)avatarFrameArt.gameObject.SetActive(false);
                if(backShell!=null&&backArt!=null)backArt.gameObject.SetActive(false);
                if(continueShell!=null&&continueArt!=null)continueArt.gameObject.SetActive(false);
            }
            foreach (TMP_Text label in new[] { maleHelper, femaleHelper, maleSelectedLabel, femaleSelectedLabel })
                if (label != null) label.gameObject.SetActive(visible);
            if (maleCheck != null) maleCheck.SetActive(visible && maleSelected);
            if (femaleCheck != null) femaleCheck.SetActive(visible && femaleSelected);
        }

        private DLWVectorStationGraphic AddButtonVector(Button button, string name, Sprite sprite)
        {
            if (button == null || sprite == null) return null;
            DLWVectorStationGraphic art = Graphic(button.transform, name, sprite, false); art.transform.SetAsFirstSibling();
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true); if (label != null) label.transform.SetAsLastSibling();
            return art;
        }

        private static Image AddButtonImage(Button button,string name,Sprite sprite)
        {
            if(button==null||sprite==null)return null;
            Image image=AddSlicedImage(button.transform,name,sprite);
            image.transform.SetAsFirstSibling();
            TMP_Text label=button.GetComponentInChildren<TMP_Text>(true);
            if(label!=null)label.transform.SetAsLastSibling();
            return image;
        }

        private static Image AddSlicedImage(Transform parent,string name,Sprite sprite)
        {
            if(parent==null||sprite==null)return null;
            RectTransform rect=MakeRect(parent,name); Stretch(rect);
            Image image=rect.gameObject.AddComponent<Image>();
            image.sprite=sprite; image.overrideSprite=null; image.type=Image.Type.Sliced;
            image.pixelsPerUnitMultiplier=1f; image.color=Color.white; image.raycastTarget=false;
            return image;
        }

        private DLWVectorStationGraphic AddFieldVector(TMP_InputField field, string name, Sprite sprite)
        {
            if (field == null || sprite == null) return null;
            DLWVectorStationGraphic art = Graphic(field.transform, name, sprite, false); art.transform.SetAsFirstSibling(); return art;
        }

        private TMP_Text AddLabel(Transform parent, string name)
        {
            TMP_Text label = MakeRect(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
            label.raycastTarget = false; label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis; return label;
        }

        private GameObject AddCheck(Transform parent, string name)
        {
            if (checkSprite != null) return Graphic(parent, name, checkSprite, true).gameObject;
            Image image = MakeRect(parent, name).gameObject.AddComponent<Image>();
            image.color = new Color(.90f, .80f, .60f, 1f); image.raycastTarget = false; return image.gameObject;
        }

        private void StyleInput(TMP_InputField input, float size)
        {
            // Native profile fields are much narrower than the legacy form. Its
            // 92-150px padding on each side could collapse the age text viewport.
            if(input.textViewport!=null)
            {
                RectTransform viewport=input.textViewport;
                float horizontal=Mathf.Clamp(((RectTransform)input.transform).rect.width*.06f,8f,18f);
                viewport.anchorMin=Vector2.zero;viewport.anchorMax=Vector2.one;
                viewport.offsetMin=new Vector2(horizontal,6f);viewport.offsetMax=new Vector2(-horizontal,-6f);
                if(input.textComponent!=null){Stretch(input.textComponent.rectTransform);input.textComponent.raycastTarget=false;}
                if(input.placeholder is TMP_Text hint){Stretch(hint.rectTransform);hint.raycastTarget=false;}
            }
            if(input==ageInput)input.keyboardType=TouchScreenKeyboardType.NumberPad;
            Image target = input.targetGraphic as Image;
            if (target != null) { target.color = inputFieldSprite != null ? Color.clear : new Color(.025f, .074f, .082f, .98f); target.raycastTarget = true; }
            if (input.textComponent != null) { StyleText(input.textComponent, size, new Color(.84f, .88f, .85f), TextAlignmentOptions.MidlineLeft, FontStyles.Normal); input.textComponent.margin = new Vector4(18f, 0f, 18f, 0f); }
            if (input.placeholder is TMP_Text placeholder) { StyleText(placeholder, size, new Color(.47f, .57f, .54f), TextAlignmentOptions.MidlineLeft, FontStyles.Normal); placeholder.margin = new Vector4(18f, 0f, 18f, 0f); }
        }

        private void StyleButtonHitArea(Button button)
        {
            if (button == null || button.image == null) return;
            button.image.color = Color.clear; button.image.raycastTarget = true; button.transition = Selectable.Transition.ColorTint;
        }

        private static void StyleText(TMP_Text text, float size, Color color, TextAlignmentOptions alignment, FontStyles style)
        {
            if (text == null) return; EnsureFont();
            if (profileFont != null) { text.font = profileFont; text.fontSharedMaterial = profileFont.material; }
            text.enableAutoSizing = false; text.fontSize = Mathf.Max(7f, size); text.fontStyle = style;
            text.alignment = alignment; text.color = color; text.enableVertexGradient = false;
            text.textWrappingMode = TextWrappingModes.NoWrap; text.overflowMode = TextOverflowModes.Ellipsis;
        }

        private static void EnsureFont()
        {
            if (profileFont != null) return;
            Font source = global::DownloadedResources.Load<Font>(FontPath); if (source == null) return;
            profileFont = TMP_FontAsset.CreateFontAsset(source); profileFont.name = "Profile Steps Liberation Sans Runtime";
            profileFont.atlasPopulationMode = AtlasPopulationMode.Dynamic; LocalizedTextStyle.EnsureRuntimeFallbacks(profileFont);
        }

        private static void MakeLegacySurfaceTransparent(Image image)
        { if (image != null) { image.color = Color.clear; image.raycastTarget = false; } }

        private void SetGroup(GameObject target, float alpha, bool interactive)
        {
            GroupState state = GetGroupState(target); if (state == null) return;
            state.Group.alpha = Mathf.Clamp01(alpha); state.Group.interactable = interactive; state.Group.blocksRaycasts = interactive;
        }

        private GroupState GetGroupState(GameObject target)
        {
            if (target == null) return null;
            if (groupStates.TryGetValue(target, out GroupState state)) return state;
            CanvasGroup group = target.GetComponent<CanvasGroup>(); if (group == null) group = target.AddComponent<CanvasGroup>();
            state = new GroupState { Group = group, Alpha = group.alpha, Interactable = group.interactable, BlocksRaycasts = group.blocksRaycasts };
            groupStates.Add(target, state); return state;
        }

        private void SetScreenRect(RectTransform target, Rect screen, Camera camera)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(window, screen.min, camera, out Vector2 min);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(window, screen.max, camera, out Vector2 max);
            target.anchorMin = target.anchorMax = target.pivot = new Vector2(.5f, .5f);
            target.localPosition = (min + max) * .5f; target.sizeDelta = max - min;
        }

        private void Place(RectTransform target, float x, float y, float width, float height)
        {
            if (target == null || target.parent == null) return;
            float left=x/DesignWidth*designFrame.rect.width-designFrame.rect.width*.5f;
            float right=(x+width)/DesignWidth*designFrame.rect.width-designFrame.rect.width*.5f;
            float top=designFrame.rect.height*.5f-y/DesignHeight*designFrame.rect.height;
            float bottom=designFrame.rect.height*.5f-(y+height)/DesignHeight*designFrame.rect.height;
            Vector3 localTopLeft=target.parent.InverseTransformPoint(designFrame.TransformPoint(new Vector3(left,top,0f)));
            Vector3 localBottomRight=target.parent.InverseTransformPoint(designFrame.TransformPoint(new Vector3(right,bottom,0f)));
            target.anchorMin = target.anchorMax = target.pivot = new Vector2(.5f, .5f);
            target.localScale=Vector3.one; target.localRotation=Quaternion.identity;
            target.localPosition=(localTopLeft+localBottomRight)*.5f;
            target.sizeDelta=new Vector2(Mathf.Abs(localBottomRight.x-localTopLeft.x),Mathf.Abs(localTopLeft.y-localBottomRight.y));
        }

        private DLWVectorStationGraphic Graphic(Transform parent, string name, Sprite sprite, bool preserveAspect)
        {
            RectTransform rect = MakeRect(parent, name); Stretch(rect);
            DLWVectorStationGraphic graphic = rect.gameObject.AddComponent<DLWVectorStationGraphic>();
            graphic.sprite = sprite; graphic.material = vectorMaterial; graphic.preserveAspect = preserveAspect; graphic.raycastTarget = false;
            return graphic;
        }

        private static RectTransform MakeRect(Transform parent, string name)
        { RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false); return rect; }

        private static void Stretch(RectTransform rect)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }

        private static Sprite LoadRequired(string key)
        { Sprite sprite = global::DownloadedResources.Load<Sprite>(Folder + key); return sprite != null && sprite.vertices.Length > 0 && sprite.vertices.Length < 65000 ? sprite : null; }

        private static Sprite LoadOptional(string key)
        { Sprite sprite = global::DownloadedResources.Load<Sprite>(Folder + key); return sprite != null && sprite.vertices.Length > 0 && sprite.vertices.Length < 65000 ? sprite : null; }

        private static Rect LerpRect(Rect from, Rect to, float t)
        { return new Rect(Mathf.Lerp(from.x, to.x, t), Mathf.Lerp(from.y, to.y, t), Mathf.Lerp(from.width, to.width, t), Mathf.Lerp(from.height, to.height, t)); }

        private static float Ease(float value)
        { value = Mathf.Clamp01(value); return value * value * (3f - 2f * value); }
    }
}
