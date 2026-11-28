using System;
using System.Collections;
using System.Collections.Generic;
using MahjongGame.Cosmic;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame
{
    [DisallowMultipleComponent]
    public sealed class ProfileMainView : MonoBehaviour
    {
        private const string ProfileAvatarFrameResourcePath = "ProfileAvatars/ProfileAvatarFrameGenerated";
        private const int PaidProfileRenameCost = 300;
        private const int DynastyRenameCost = 400;

        [Header("UI")]
        [SerializeField] private Image avatarImage;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI publicIdText;
        [SerializeField] private TextMeshProUGUI ageGenderText;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI rankText;
        [SerializeField] private TextMeshProUGUI dynastyText;
        [SerializeField] private TextMeshProUGUI slotText;

        [Header("Avatar Data")]
        [SerializeField] private Sprite[] avatarSprites;
        [SerializeField] private Sprite fallbackAvatar;

        [Header("Fallback Text")]
        [SerializeField] private string fallbackName = "Player";

        private RectTransform rootRect;
        private RectTransform compactButtonRect;
        private RectTransform compactAvatarFrameRect;
        private TextMeshProUGUI openProfileText;
        private Canvas modalOverlayCanvas;
        private GraphicRaycaster modalOverlayRaycaster;
        private Image modalOverlayImage;
        private RectTransform modalOverlayRect;
        private RectTransform modalWindowRect;
        private RectTransform modalBackgroundRect;
        private Image modalBackgroundImage;
        private RectTransform modalFrameRect;
        private Image modalFrameImage;
        private RectTransform modalAvatarFrameRect;
        private RectTransform identityCardRect;
        private Image identityCardImage;
        private RectTransform detailsCardRect;
        private Image detailsCardImage;
        private TextMeshProUGUI modalHeaderText;
        private TextMeshProUGUI tabletSubtitleText;
        private TextMeshProUGUI tabletPersonalCaption;
        private TextMeshProUGUI tabletAccountCaption;
        private TextMeshProUGUI tabletPublicIdCaption;
        private TextMeshProUGUI tabletTitleCaption;
        private TextMeshProUGUI tabletPrivacyCaption;
        private TextMeshProUGUI tabletFooterText;
        private Image tabletLogo;
        private RectTransform privacyToggleRect;
        private Image privacyToggleImage;
        private Button compactButton;
        private Button overlayCloseButton;
        private Button modalWindowClickBlocker;
        private Button closeButton;
        private Button privacyToggleButton;
        private TextMeshProUGUI privacyToggleText;
        private Button profileRenameButton;
        private Button photoAlbumButton;
        private Button dynastyRenameButton;
        private RectTransform renameEditorRect;
        private Image renameEditorImage;
        private RectTransform renameWindowRect;
        private Image renameWindowImage;
        private TMP_InputField renameInput;
        private TextMeshProUGUI renameInputPlaceholder;
        private TextMeshProUGUI renameHeaderText;
        private TextMeshProUGUI renameCostText;
        private TextMeshProUGUI renameStatusText;
        private Button renameConfirmButton;
        private Button renameCancelButton;
        private TextMeshProUGUI titleSelectHeaderText;
        private readonly List<Button> titleButtons = new List<Button>();
        private readonly List<TextMeshProUGUI> titleButtonLabels = new List<TextMeshProUGUI>();
        private readonly List<string> titleButtonIds = new List<string>();
        private static Sprite cachedProfileAvatarFrameSprite;
        private Transform uiParent;
        private bool expanded;
        private bool renameEditorActive;
        private bool renamePending;
        private ProfileRenameTarget activeRenameTarget;
        private string renameError = string.Empty;
        private int registeredDynastySyncGeneration;

        private void OnEnable()
        {
            ProfileRuntimeBootstrap.EnsureServices();
            ProfilePhotoAlbumRuntime.Ensure();
            FriendsBootstrap.EnsureForCurrentScene();
            GlobalChatBootstrap.EnsureForCurrentScene();
            AllianceBootstrap.EnsureForCurrentScene();
            EnsureGeneratedProfileInfo();
            EnsureRuntimeUi();
            ProfileService.ProfileChanged += Refresh;
            CurrencyService.CurrencyChanged += Refresh;
            ProfilePhotoAlbumRuntime.Changed += Refresh;
            GameCharacterProfileOverlay.RegisteredDynastyChanged += Refresh;
            if (AllianceService.I != null)
                AllianceService.I.AllianceChanged += Refresh;
            AppSettings.OnLanguageChanged += OnLanguageChanged;
            if (AllianceService.I != null && AllianceService.I.Current == null)
                StartCoroutine(AllianceService.I.Refresh());
            Refresh();
        }

        private void OnDisable()
        {
            expanded = false;
            registeredDynastySyncGeneration++;
            ResetRenameEditor();
            SetObjectActive(modalOverlayRect != null ? modalOverlayRect.gameObject : null, false);
            ProfileService.ProfileChanged -= Refresh;
            CurrencyService.CurrencyChanged -= Refresh;
            ProfilePhotoAlbumRuntime.Changed -= Refresh;
            GameCharacterProfileOverlay.RegisteredDynastyChanged -= Refresh;
            if (AllianceService.I != null)
                AllianceService.I.AllianceChanged -= Refresh;
            AppSettings.OnLanguageChanged -= OnLanguageChanged;
            MainLobbyUiCoordinator.SetRightStackSuppressed(false);
            SettingsMenuUI.SetMainSettingsButtonSuppressed(false);
            UnbindButtons();
            MainGameLaunchBootstrap.RefreshVisibilityNow();
        }

        private void OnRectTransformDimensionsChange()
        {
            LayoutProfileInfo();
        }

        public void Refresh()
        {
            PlayerProfile profile = ProfileRuntimeBootstrap.TryGetProfile();

            if (profile == null)
            {
                ApplyFallback();
                LayoutProfileInfo();
                return;
            }

            profile.EnsureData();

            ApplyName(profile);
            ApplyPublicId(profile);
            ApplyAgeGender(profile);
            ApplyAvatar(profile);
            ApplyGlobalTitle(profile);
            ApplyRegisteredDynasty();
            RefreshTitleButtons();
            RefreshRenameControls(profile);
            LayoutProfileInfo();
        }

        private void ApplyName(PlayerProfile profile)
        {
            if (nameText == null)
                return;

            nameText.text = AllianceIdentityFormatter.FormatOwnName(profile, GetFallbackName());
        }

        private void ApplyAvatar(PlayerProfile profile)
        {
            if (avatarImage == null)
                return;

            Sprite spriteToUse = fallbackAvatar;
            Sprite resourceSprite = ProfilePhotoAlbumRuntime.GetSelectedAvatarSprite(profile);
            resourceSprite ??= ProfileAvatarResources.GetDisplaySprite(profile);
            if (resourceSprite != null)
                spriteToUse = resourceSprite;

            if (resourceSprite == null &&
                avatarSprites != null &&
                avatarSprites.Length > 0 &&
                profile.AvatarId >= 0 &&
                profile.AvatarId < avatarSprites.Length)
            {
                spriteToUse = avatarSprites[profile.AvatarId];
            }

            avatarImage.sprite = spriteToUse;
            avatarImage.enabled = spriteToUse != null;
            avatarImage.preserveAspect = true;
        }

        private void ApplyGlobalTitle(PlayerProfile profile)
        {
            if (titleText == null)
                return;

            string title = BuildServerProfileTitleLine(profile);
            if (string.IsNullOrWhiteSpace(title))
            {
                title = MahjongTitleService.I != null
                    ? MahjongTitleService.I.GetProfileDisplayTitle(profile)
                    : ResolveSelectedTitleFallback(profile);
            }

            titleText.text = string.IsNullOrWhiteSpace(title)
                ? GameLocalization.Text("common.title_empty")
                : GameLocalization.Format("profile.title", title);
        }

        private string BuildServerProfileTitleLine(PlayerProfile profile)
        {
            if (profile == null || profile.ServerProfileTitleIds == null || profile.ServerProfileTitleIds.Count == 0)
                return string.Empty;

            var displayNames = new List<string>(profile.ServerProfileTitleIds.Count);
            for (int i = 0; i < profile.ServerProfileTitleIds.Count; i++)
            {
                string titleId = profile.ServerProfileTitleIds[i];
                if (!MahjongTitleService.IsServerProfileTitle(titleId))
                    continue;

                string displayName = GetTitleDisplayName(titleId);
                if (!string.IsNullOrWhiteSpace(displayName))
                    displayNames.Add(displayName);
            }

            return string.Join(" • ", displayNames);
        }

        private void ApplyRegisteredDynasty()
        {
            if (dynastyText == null)
                return;

            bool hasDynasty = GameCharacterProfileOverlay.TryGetRegisteredDynastyName(out string dynastyName);
            dynastyText.text = hasDynasty
                ? GameLocalization.Format("profile.dynasty", dynastyName.Replace("<", "‹").Replace(">", "›"))
                : string.Empty;
            SetObjectActive(dynastyText.gameObject, hasDynasty);
        }

        private void ApplyPublicId(PlayerProfile profile)
        {
            if (publicIdText == null)
                return;

            string publicId = profile != null ? profile.PublicPlayerId : string.Empty;
            publicIdText.text = string.IsNullOrWhiteSpace(publicId)
                ? "ID: -"
                : "ID: " + publicId;
        }

        private void ApplyAgeGender(PlayerProfile profile)
        {
            if (ageGenderText == null)
                return;

            string age = profile != null && profile.Age > 0 ? profile.Age.ToString() : "-";
            string genderIcon = profile != null
                ? profile.Gender switch
                {
                    PlayerGender.Male => "♂",
                    PlayerGender.Female => "♀",
                    _ => string.Empty
                }
                : string.Empty;
            ageGenderText.text = GameLocalization.Format("profile.age", age) +
                                 (string.IsNullOrEmpty(genderIcon) ? string.Empty : "  " + genderIcon);
        }

        private void ApplyFallback()
        {
            if (nameText != null)
                nameText.text = GetFallbackName();

            if (titleText != null)
                titleText.text = GameLocalization.Text("common.title_empty");

            if (publicIdText != null)
                publicIdText.text = "ID: -";

            if (ageGenderText != null)
                ageGenderText.text = GameLocalization.Format("profile.age", "-");

            SetObjectActive(dynastyText != null ? dynastyText.gameObject : null, false);

            if (avatarImage != null)
            {
                avatarImage.sprite = fallbackAvatar;
                avatarImage.enabled = fallbackAvatar != null;
                avatarImage.preserveAspect = true;
            }

            RefreshTitleButtons();
            RefreshRenameControls(null);
        }

        private void OnLanguageChanged(GameLanguage language)
        {
            Refresh();
        }

        private RectTransform profileTablet;
        private Transform profileOriginalParent;
        private Coroutine profileTabletTransition;

        internal void OpenOnTablet(RectTransform tablet)
        {
            if (tablet == null || expanded || modalOverlayRect == null) return;
            profileTablet = tablet;
            profileOriginalParent = modalOverlayRect.parent;
            modalOverlayRect.SetParent(tablet, false);
            OpenProfile();
            if (expanded)
                profileTabletTransition = StartCoroutine(TransitionTabletProfile(true));
            else
                RestoreProfileParent();
        }

        private IEnumerator TransitionTabletProfile(bool opening)
        {
            yield return DLWAnimatedMainMenuRuntime.AnimateTabletPage(modalWindowRect, opening);
            profileTabletTransition = null;
            if (!opening) FinishCloseProfile();
        }

        private void RestoreProfileParent()
        {
            if (profileTablet == null) return;
            modalOverlayRect.SetParent(profileOriginalParent, false);
            profileTablet = null;
            if (modalWindowRect.TryGetComponent<CanvasGroup>(out var group))
            {
                group.alpha = 1f;
                group.interactable = true;
            }
            var screen = modalBackgroundRect.Find("TabletScreen");
            if (screen != null) screen.gameObject.SetActive(false);
            var glass = modalBackgroundRect.Find("GlassSurface");
            if (glass != null) glass.gameObject.SetActive(true);
            PlayerProfile profile = ProfileService.I != null ? ProfileService.I.Current : null;
            if (profile != null)
            {
                ApplyPublicId(profile);
                ApplyGlobalTitle(profile);
            }
        }

        public void OpenFromCosmic()
        {
            OpenProfile();
        }

        private void OpenProfile()
        {
            if (!MainHubStateController.CanOpenMainWindow("Profile"))
                return;

            StartRegisteredDynastySynchronization();
            expanded = true;
            SettingsMenuUI.ForceCloseAllSettingsMenus();
            MainLobbyUiCoordinator.SetRightStackSuppressed(true);
            SettingsMenuUI.SetMainSettingsButtonSuppressed(true);
            if (modalOverlayRect != null)
                modalOverlayRect.SetAsLastSibling();
            RaiseAuxiliaryMenuRoots();
            LayoutProfileInfo();
            MainGameLaunchBootstrap.RefreshVisibilityNow();

        }

        private void StartRegisteredDynastySynchronization()
        {
            string session = ProfileService.GetCurrentSessionToken() ?? string.Empty;
            int generation = ++registeredDynastySyncGeneration;
            StartCoroutine(GameCharacterProfileOverlay.SynchronizeRegisteredDynasty(
                session,
                () => generation == registeredDynastySyncGeneration));
        }

        private void CloseProfile()
        {
            if (profileTablet == null)
            {
                FinishCloseProfile();
                return;
            }
            if (profileTabletTransition == null)
                profileTabletTransition = StartCoroutine(TransitionTabletProfile(false));
        }

        private void FinishCloseProfile()
        {
            expanded = false;
            RestoreProfileParent();
            ResetRenameEditor();
            MainLobbyUiCoordinator.SetRightStackSuppressed(false);
            SettingsMenuUI.SetMainSettingsButtonSuppressed(false);
            LayoutProfileInfo();
            MainGameLaunchBootstrap.RefreshVisibilityNow();
        }

        private void SelectTitle(string titleId)
        {
            PlayerProfile profile = ProfileService.I != null ? ProfileService.I.Current : null;
            if (profile == null || string.IsNullOrWhiteSpace(titleId))
                return;

            if (MahjongTitleService.I != null)
            {
                MahjongTitleService.I.SelectTitle(profile, titleId);
            }
            else if (profile.Mahjong != null && profile.Mahjong.HasUnlockedTitle(titleId))
            {
                profile.Mahjong.SetSelectedTitle(titleId);
                profile.SetGlobalTitle(titleId);
                ProfileService.I.Save();
                ProfileService.I.NotifyProfileChanged();
            }

            RefreshTitleButtons();
            Refresh();
        }

        private string GetFallbackName()
        {
            return string.IsNullOrWhiteSpace(fallbackName)
                ? GameLocalization.Text("common.player")
                : fallbackName;
        }

        private void EnsureGeneratedProfileInfo()
        {
            Transform parent = ResolveUiParent();

            if (avatarImage == null)
            {
                GameObject avatar = new GameObject("ProfileAvatar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                avatar.transform.SetParent(parent, false);
                avatarImage = avatar.GetComponent<Image>();
                avatarImage.color = Color.white;
                avatarImage.raycastTarget = false;
                avatarImage.preserveAspect = true;
            }

            if (nameText == null)
                nameText = CreateGeneratedText(parent, "ProfileNameText", fallbackName, 34f, FontStyles.Bold);

            if (titleText == null)
                titleText = CreateGeneratedText(parent, "ProfileTitleText", GameLocalization.Text("common.title_empty"), 24f, FontStyles.Normal);

            if (publicIdText == null)
                publicIdText = CreateGeneratedText(parent, "PublicIdText", "ID: -", 24f, FontStyles.Normal);

            if (ageGenderText == null)
                ageGenderText = CreateGeneratedText(parent, "AgeGenderText", GameLocalization.Format("profile.age", "-"), 24f, FontStyles.Normal);

            if (dynastyText == null)
                dynastyText = CreateGeneratedText(parent, "RegisteredDynastyText", string.Empty, 28f, FontStyles.Bold);

            SetObjectActive(rankText != null ? rankText.gameObject : null, false);
            SetObjectActive(slotText != null ? slotText.gameObject : null, false);
            SetObjectActive(dynastyText != null ? dynastyText.gameObject : null, false);
        }

        private void EnsureRuntimeUi()
        {
            Canvas canvas = CentralPointLayout.ResolveMainCanvas();
            RectTransform leftMenuRoot = CentralPointLayout.ResolveLeftMenuRoot(canvas);
            Transform compactParent = leftMenuRoot != null ? leftMenuRoot : ResolveUiParent();
            Transform overlayParent = profileTablet != null ? profileTablet : (canvas != null ? canvas.transform : compactParent);
            rootRect = overlayParent as RectTransform;
            if (rootRect == null)
                return;

            if (compactButtonRect == null)
            {
                GameObject compact = new GameObject("ProfileOpenButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                compact.transform.SetParent(compactParent, false);
                compact.transform.SetAsFirstSibling();
                compactButtonRect = compact.GetComponent<RectTransform>();

                Image image = compact.GetComponent<Image>();
                image.color = Color.white;
                image.raycastTarget = true;

                compactButton = compact.GetComponent<Button>();
                compactButton.targetGraphic = image;
                MainLobbyButtonStyle.Apply(compactButton);
                compactButton.image.preserveAspect = false;
                MainInfoHintTarget.Attach(compactButton, "main.info.profile.title", "main.info.profile.body");

                openProfileText = CreateGeneratedText(compact.transform, "OpenProfileText", GameLocalization.Text("menu.profile"), 24f, FontStyles.Bold);
            }
            else if (compactParent != null && compactButtonRect.parent != compactParent)
            {
                compactButtonRect.SetParent(compactParent, false);
                compactButtonRect.SetAsFirstSibling();
            }

            if (compactAvatarFrameRect == null)
            {
                GameObject frame = new GameObject("CompactAvatarFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                frame.transform.SetParent(compactParent, false);
                frame.transform.SetAsFirstSibling();
                compactAvatarFrameRect = frame.GetComponent<RectTransform>();

                Image frameImage = frame.GetComponent<Image>();
                frameImage.color = Color.white;
                frameImage.raycastTarget = false;
                ApplyProfileAvatarFrame(frameImage);
            }
            else if (compactParent != null && compactAvatarFrameRect.parent != compactParent)
            {
                compactAvatarFrameRect.SetParent(compactParent, false);
                compactAvatarFrameRect.SetAsFirstSibling();
            }

            if (compactAvatarFrameRect != null)
                ApplyProfileAvatarFrame(compactAvatarFrameRect.GetComponent<Image>());

            if (modalOverlayRect == null)
            {
                GameObject overlay = new GameObject("ProfileModalOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(GraphicRaycaster));
                overlay.transform.SetParent(overlayParent, false);
                overlay.transform.SetAsLastSibling();
                modalOverlayRect = overlay.GetComponent<RectTransform>();
                modalOverlayCanvas = overlay.GetComponent<Canvas>();
                modalOverlayRaycaster = overlay.GetComponent<GraphicRaycaster>();
                ConfigureModalOverlayCanvas();
                modalOverlayImage = overlay.GetComponent<Image>();
                modalOverlayImage.color = new Color(0f, 0f, 0f, 0.68f);
                modalOverlayImage.raycastTarget = true;
                overlayCloseButton = overlay.GetComponent<Button>();
                overlayCloseButton.targetGraphic = modalOverlayImage;

                GameObject window = new GameObject("ProfileModalWindow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                window.transform.SetParent(overlay.transform, false);
                modalWindowRect = window.GetComponent<RectTransform>();
                Image windowImage = window.GetComponent<Image>();
                ConfigureModalWindowRoot(windowImage);
                modalWindowClickBlocker = window.GetComponent<Button>();
                modalWindowClickBlocker.targetGraphic = windowImage;
                EnsureModalWindowLayers();
                EnsureModalDecorations();

                GameObject modalAvatarFrame = new GameObject("ModalAvatarFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                modalAvatarFrame.transform.SetParent(window.transform, false);
                modalAvatarFrameRect = modalAvatarFrame.GetComponent<RectTransform>();
                Image avatarFrameImage = modalAvatarFrame.GetComponent<Image>();
                avatarFrameImage.color = Color.white;
                avatarFrameImage.raycastTarget = false;
                ApplyProfileAvatarFrame(avatarFrameImage);

                closeButton = CreateTextButton(window.transform, "CloseProfileButton", GameLocalization.Text("settings.close"), 24f);
                MainLobbyButtonStyle.ApplyCloseIconButton(closeButton);
                privacyToggleButton = CreateTextButton(window.transform, "ProfilePrivacyToggle", GameLocalization.Text("profile.privacy.public"), 22f);
                privacyToggleRect = privacyToggleButton.transform as RectTransform;
                privacyToggleImage = privacyToggleButton.GetComponent<Image>();
                privacyToggleText = privacyToggleButton.GetComponentInChildren<TextMeshProUGUI>(true);

                titleSelectHeaderText = CreateGeneratedText(window.transform, "TitleSelectHeader", GameLocalization.Text("profile.titles"), 24f, FontStyles.Bold);
                SetObjectActive(titleSelectHeaderText.gameObject, false);
            }
            else if (overlayParent != null && modalOverlayRect.parent != overlayParent)
            {
                modalOverlayRect.SetParent(overlayParent, false);
            }

            ConfigureModalOverlayCanvas();

            if (modalAvatarFrameRect != null)
                ApplyProfileAvatarFrame(modalAvatarFrameRect.GetComponent<Image>());

            if (modalWindowRect != null)
            {
                ConfigureModalWindowRoot(modalWindowRect.GetComponent<Image>());
                EnsureModalWindowLayers();
                EnsureModalDecorations();
            }

            BindButtons();
        }

        private Transform ResolveUiParent()
        {
            if (uiParent != null)
                return uiParent;

            RectTransform leftMenuRoot = CentralPointLayout.ResolveLeftMenuRoot();
            if (leftMenuRoot != null)
                uiParent = leftMenuRoot;
            else if (avatarImage != null && avatarImage.transform.parent != null)
                uiParent = avatarImage.transform.parent;
            else if (nameText != null && nameText.transform.parent != null)
                uiParent = nameText.transform.parent;
            else
                uiParent = transform;

            return uiParent;
        }

        private void ConfigureModalWindowRoot(Image image)
        {
            if (image == null)
                return;

            image.sprite = null;
            image.color = new Color(0f, 0f, 0f, 0f);
            image.raycastTarget = true;
        }

        private void ConfigureModalOverlayCanvas()
        {
            if (modalOverlayRect == null)
                return;

            if (modalOverlayCanvas == null)
                modalOverlayCanvas = modalOverlayRect.GetComponent<Canvas>();
            if (modalOverlayCanvas == null)
                modalOverlayCanvas = modalOverlayRect.gameObject.AddComponent<Canvas>();

            modalOverlayCanvas.overrideSorting = true;
            Canvas parentCanvas = modalOverlayRect.parent != null
                ? modalOverlayRect.parent.GetComponentInParent<Canvas>()
                : null;
            modalOverlayCanvas.sortingLayerID = parentCanvas != null ? parentCanvas.sortingLayerID : 0;
            modalOverlayCanvas.sortingOrder = 32760;

            if (modalOverlayRaycaster == null)
                modalOverlayRaycaster = modalOverlayRect.GetComponent<GraphicRaycaster>();
            if (modalOverlayRaycaster == null)
                modalOverlayRaycaster = modalOverlayRect.gameObject.AddComponent<GraphicRaycaster>();
        }

        private void EnsureModalWindowLayers()
        {
            if (modalWindowRect == null)
                return;

            if (modalBackgroundRect == null)
            {
                Transform existing = modalWindowRect.Find("ProfileModalBackground");
                if (existing != null)
                {
                    modalBackgroundRect = existing as RectTransform;
                    modalBackgroundImage = existing.GetComponent<Image>();
                }
            }

            if (modalBackgroundRect == null)
            {
                GameObject background = new GameObject("ProfileModalBackground", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                background.transform.SetParent(modalWindowRect, false);
                modalBackgroundRect = background.transform as RectTransform;
                modalBackgroundImage = background.GetComponent<Image>();
            }

            if (modalBackgroundImage == null && modalBackgroundRect != null)
                modalBackgroundImage = modalBackgroundRect.GetComponent<Image>();

            if (modalBackgroundImage != null)
            {
                ApplyProfilePanel(modalBackgroundImage, 34f);
                modalBackgroundImage.raycastTarget = false;
            }

            if (modalBackgroundRect != null)
            {
                SetObjectActive(modalBackgroundRect.gameObject, true);
                modalBackgroundRect.SetAsFirstSibling();
            }

            if (modalFrameRect == null)
            {
                Transform existing = modalWindowRect.Find("ProfileModalFrame");
                if (existing != null)
                {
                    modalFrameRect = existing as RectTransform;
                    modalFrameImage = existing.GetComponent<Image>();
                }
            }

            if (modalFrameRect != null)
                SetObjectActive(modalFrameRect.gameObject, false);
        }

        private void EnsureModalDecorations()
        {
            if (modalWindowRect == null)
                return;

            identityCardRect = EnsureSolidPanel(
                modalWindowRect,
                "ProfileIdentityCard",
                identityCardRect,
                ref identityCardImage,
                new Color(0.012f, 0.045f, 0.078f, 0.7f));
            detailsCardRect = EnsureSolidPanel(
                modalWindowRect,
                "ProfileDetailsCard",
                detailsCardRect,
                ref detailsCardImage,
                new Color(0.012f, 0.045f, 0.078f, 0.56f));

            if (gameObject.scene.name == "DynastyLegacy")
            {
                ApplyProfilePanel(identityCardImage, 22f);
                ApplyProfilePanel(detailsCardImage, 22f);
                ClipProfilePanelSurface(identityCardImage);
                ClipProfilePanelSurface(detailsCardImage);
            }

            if (modalHeaderText == null)
            {
                Transform existing = modalWindowRect.Find("ProfileModalHeader");
                modalHeaderText = existing != null ? existing.GetComponent<TextMeshProUGUI>() : null;
            }

            if (modalHeaderText == null)
                modalHeaderText = CreateGeneratedText(modalWindowRect, "ProfileModalHeader", GameLocalization.Text("menu.profile"), 38f, FontStyles.Bold);

            EnsureRenameControls();

            if (modalBackgroundRect != null)
                modalBackgroundRect.SetAsFirstSibling();
            if (identityCardRect != null)
                identityCardRect.SetSiblingIndex(Mathf.Min(1, modalWindowRect.childCount - 1));
            if (detailsCardRect != null)
                detailsCardRect.SetSiblingIndex(Mathf.Min(2, modalWindowRect.childCount - 1));
        }

        private void EnsureRenameControls()
        {
            if (modalWindowRect == null || modalOverlayRect == null)
                return;

            if (profileRenameButton == null)
                profileRenameButton = CreateTextButton(modalWindowRect, "ProfileNameChangeButton", string.Empty, 20f);
            EnsureProfileRenameIcon();
            if (photoAlbumButton == null)
                photoAlbumButton = CreateTextButton(modalWindowRect, "ProfilePhotoAlbumButton", string.Empty, 20f);
            EnsurePhotoAlbumIcon();
            SetObjectActive(dynastyRenameButton != null ? dynastyRenameButton.gameObject : null, false);

            if (renameEditorRect == null)
            {
                GameObject editor = new GameObject("ProfileRenameFullscreenOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                editor.transform.SetParent(modalOverlayRect, false);
                renameEditorRect = editor.transform as RectTransform;
                renameEditorImage = editor.GetComponent<Image>();
                renameEditorImage.color = new Color(0f, 0.01f, 0.025f, 0.94f);
                renameEditorImage.raycastTarget = true;

                GameObject window = new GameObject("ProfileRenameFullscreenWindow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                window.transform.SetParent(editor.transform, false);
                renameWindowRect = window.transform as RectTransform;
                renameWindowImage = window.GetComponent<Image>();
                renameWindowImage.raycastTarget = true;
                ApplyProfilePanel(renameWindowImage, 34f);

                renameHeaderText = CreateGeneratedText(window.transform, "RenameHeader", string.Empty, 42f, FontStyles.Bold);
                renameCostText = CreateGeneratedText(window.transform, "RenameCost", string.Empty, 25f, FontStyles.Normal);
                renameStatusText = CreateGeneratedText(window.transform, "RenameStatus", string.Empty, 21f, FontStyles.Bold);
                renameInput = CreateRenameInput(window.transform);
                renameConfirmButton = CreateTextButton(window.transform, "RenameConfirmButton", GameLocalization.Text("profile.rename.confirm"), 24f);
                renameCancelButton = CreateTextButton(window.transform, "RenameCancelButton", GameLocalization.Text("profile.rename.cancel"), 24f);
                SetObjectActive(editor, false);
            }
            else if (renameEditorRect.parent != modalOverlayRect)
            {
                renameEditorRect.SetParent(modalOverlayRect, false);
            }

            RefreshRenameControls(ProfileService.I != null ? ProfileService.I.Current : null);
        }

        private void EnsureProfileRenameIcon()
        {
            if (profileRenameButton == null || profileRenameButton.image == null)
                return;

            if (profileTablet != null)
            {
                SetTextButtonLabel(profileRenameButton, GameLocalization.Text("profile.account.rename"));
                Transform oldIcon = profileRenameButton.transform.Find("ProfileNameEditIcon");
                if (oldIcon != null) oldIcon.gameObject.SetActive(false);
                return;
            }

            SetTextButtonLabel(profileRenameButton, string.Empty);
            Image icon = DLWPhoneHudStyle.Icon(
                profileRenameButton.image.rectTransform,
                "edit",
                new Color(0.72f, 0.9f, 1f, 1f),
                30f,
                0f,
                "ProfileNameEditIcon");
            RectTransform iconRect = icon.rectTransform;
            iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = Vector2.zero;
            iconRect.sizeDelta = new Vector2(30f, 30f);
        }

        private void EnsurePhotoAlbumIcon()
        {
            if (photoAlbumButton == null || photoAlbumButton.image == null)
                return;
            if (profileTablet != null)
            {
                SetTextButtonLabel(photoAlbumButton, GameLocalization.Text("profile.account.photo_album"));
                Transform oldIcon = photoAlbumButton.transform.Find("ProfilePhotoAlbumIcon");
                if (oldIcon != null) oldIcon.gameObject.SetActive(false);
                return;
            }
            SetTextButtonLabel(photoAlbumButton, string.Empty);
            Image icon = DLWPhoneHudStyle.Icon(photoAlbumButton.image.rectTransform, "camera",
                new Color(1f, 0.78f, 0.36f, 1f), 30f, 0f, "ProfilePhotoAlbumIcon");
            RectTransform iconRect = icon.rectTransform;
            iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = Vector2.zero;
            iconRect.sizeDelta = new Vector2(30f, 30f);
        }

        private TMP_InputField CreateRenameInput(Transform parent)
        {
            GameObject root = new GameObject(
                "RenameInput",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(SafeProfileInputField));
            root.transform.SetParent(parent, false);

            Image image = root.GetComponent<Image>();
            image.color = new Color(0.02f, 0.04f, 0.075f, 1f);
            image.raycastTarget = true;
            if (gameObject.scene.name == "DynastyLegacy")
                DLWPhoneHudStyle.GlassPanel(image, 12f);

            GameObject textArea = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
            textArea.transform.SetParent(root.transform, false);
            RectTransform textAreaRect = textArea.GetComponent<RectTransform>();
            Stretch(textAreaRect);
            textAreaRect.offsetMin = new Vector2(18f, 8f);
            textAreaRect.offsetMax = new Vector2(-18f, -8f);

            renameInputPlaceholder = CreateGeneratedText(
                textArea.transform,
                "Placeholder",
                GameLocalization.Text("profile.rename.placeholder"),
                22f,
                FontStyles.Italic);
            Stretch(renameInputPlaceholder.rectTransform);
            ConfigureText(renameInputPlaceholder, 22f, 14f, FontStyles.Italic, TextAlignmentOptions.MidlineLeft, new Color(0.55f, 0.68f, 0.82f, 1f));

            TextMeshProUGUI inputText = CreateGeneratedText(textArea.transform, "Text", string.Empty, 24f, FontStyles.Normal);
            Stretch(inputText.rectTransform);
            ConfigureText(inputText, 24f, 15f, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, Color.white);

            TMP_InputField input = root.GetComponent<TMP_InputField>();
            input.textViewport = textAreaRect;
            input.textComponent = inputText;
            input.placeholder = renameInputPlaceholder;
            input.targetGraphic = image;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.contentType = TMP_InputField.ContentType.Standard;
            input.characterLimit = 48;
            input.shouldHideMobileInput = false;
            input.shouldHideSoftKeyboard = false;
            input.resetOnDeActivation = false;
            input.navigation = new Navigation { mode = Navigation.Mode.None };
            return input;
        }

        private static RectTransform EnsureSolidPanel(
            Transform parent,
            string objectName,
            RectTransform cachedRect,
            ref Image cachedImage,
            Color color)
        {
            if (cachedRect == null && parent != null)
            {
                Transform existing = parent.Find(objectName);
                cachedRect = existing as RectTransform;
            }

            if (cachedRect == null)
            {
                GameObject panel = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                panel.transform.SetParent(parent, false);
                cachedRect = panel.transform as RectTransform;
            }

            if (cachedImage == null)
                cachedImage = cachedRect.GetComponent<Image>();
            if (cachedImage == null)
                cachedImage = cachedRect.gameObject.AddComponent<Image>();

            cachedImage.sprite = null;
            cachedImage.color = color;
            cachedImage.raycastTarget = false;
            return cachedRect;
        }

        private void BindButtons()
        {
            if (compactButton != null)
            {
                compactButton.onClick.RemoveListener(OpenProfile);
                compactButton.onClick.AddListener(OpenProfile);
            }

            if (overlayCloseButton != null)
            {
                overlayCloseButton.onClick.RemoveListener(CloseProfile);
                overlayCloseButton.onClick.AddListener(CloseProfile);
            }

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(CloseProfile);
                closeButton.onClick.AddListener(CloseProfile);
            }

            if (privacyToggleButton != null)
            {
                privacyToggleButton.onClick.RemoveListener(ToggleProfilePrivacy);
                privacyToggleButton.onClick.AddListener(ToggleProfilePrivacy);
            }

            if (profileRenameButton != null)
            {
                profileRenameButton.onClick.RemoveListener(OpenProfileRenameEditor);
                profileRenameButton.onClick.AddListener(OpenProfileRenameEditor);
            }

            if (photoAlbumButton != null)
            {
                photoAlbumButton.onClick.RemoveListener(OpenPhotoAlbum);
                photoAlbumButton.onClick.AddListener(OpenPhotoAlbum);
            }

            if (renameConfirmButton != null)
            {
                renameConfirmButton.onClick.RemoveListener(ConfirmRename);
                renameConfirmButton.onClick.AddListener(ConfirmRename);
            }

            if (renameCancelButton != null)
            {
                renameCancelButton.onClick.RemoveListener(CancelRename);
                renameCancelButton.onClick.AddListener(CancelRename);
            }

            if (modalWindowClickBlocker != null)
                modalWindowClickBlocker.onClick.RemoveAllListeners();

            BindTitleButtons();
        }

        private void UnbindButtons()
        {
            if (compactButton != null)
                compactButton.onClick.RemoveListener(OpenProfile);

            if (overlayCloseButton != null)
                overlayCloseButton.onClick.RemoveListener(CloseProfile);

            if (closeButton != null)
                closeButton.onClick.RemoveListener(CloseProfile);

            if (privacyToggleButton != null)
                privacyToggleButton.onClick.RemoveListener(ToggleProfilePrivacy);

            if (profileRenameButton != null)
                profileRenameButton.onClick.RemoveListener(OpenProfileRenameEditor);

            if (photoAlbumButton != null)
                photoAlbumButton.onClick.RemoveListener(OpenPhotoAlbum);

            if (dynastyRenameButton != null)
                dynastyRenameButton.onClick.RemoveListener(OpenDynastyRenameEditor);

            if (renameConfirmButton != null)
                renameConfirmButton.onClick.RemoveListener(ConfirmRename);

            if (renameCancelButton != null)
                renameCancelButton.onClick.RemoveListener(CancelRename);

            if (modalWindowClickBlocker != null)
                modalWindowClickBlocker.onClick.RemoveAllListeners();

            for (int i = 0; i < titleButtons.Count; i++)
            {
                if (titleButtons[i] != null)
                    titleButtons[i].onClick.RemoveAllListeners();
            }
        }

        private void LayoutProfileInfo()
        {
            if (rootRect == null)
                rootRect = ResolveUiParent() as RectTransform;

            if (rootRect == null)
                return;

            EnsureRuntimeUi();

            bool showCompact = !expanded && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "DynastyLegacy";
            SetObjectActive(compactButtonRect != null ? compactButtonRect.gameObject : null, showCompact);
            SetObjectActive(modalOverlayRect != null ? modalOverlayRect.gameObject : null, expanded);

            LayoutCompact(showCompact);

            if (expanded)
            {
                LayoutModal();
                RaiseAuxiliaryMenuRoots();
            }
        }

        private void LayoutCompact(bool showCompact)
        {
            MainLobbyUiCoordinator.LayoutProfileAvatarFrame(compactAvatarFrameRect);
            SetObjectActive(compactAvatarFrameRect != null ? compactAvatarFrameRect.gameObject : null, showCompact);

            MainLobbyUiCoordinator.LayoutLeftMenuButton(compactButtonRect, MainLobbyLeftMenuSlot.Profile);

            if (avatarImage != null)
            {
                SetObjectActive(avatarImage.gameObject, showCompact || expanded);
                Transform avatarParent = compactAvatarFrameRect != null && compactAvatarFrameRect.parent != null
                    ? compactAvatarFrameRect.parent
                    : compactButtonRect;
                avatarImage.transform.SetParent(avatarParent, false);
                MainLobbyUiCoordinator.LayoutProfileAvatar(avatarImage.rectTransform);
                avatarImage.preserveAspect = false;
                PlaceBehindFrame(avatarImage.rectTransform, compactAvatarFrameRect);
            }

            ConfigureText(openProfileText, 38f, 22f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
            if (openProfileText != null)
                openProfileText.text = GameLocalization.Text("menu.profile");
            if (openProfileText != null && compactButtonRect != null && openProfileText.transform.parent != compactButtonRect)
                openProfileText.transform.SetParent(compactButtonRect, false);
            MainLobbyButtonStyle.ApplyButtonLabelLayout(openProfileText);

            SetTextVisible(false);
        }

        private void LayoutModal()
        {
            Stretch(modalOverlayRect);

            RectTransform layoutRoot = profileTablet != null ? profileTablet : rootRect;
            float rootWidth = layoutRoot.rect.width > 0f ? layoutRoot.rect.width : Screen.width;
            float rootHeight = layoutRoot.rect.height > 0f ? layoutRoot.rect.height : Screen.height;
            float marginX = profileTablet != null ? 0f : Mathf.Clamp(rootWidth * 0.025f, 18f, 56f);
            float marginY = profileTablet != null ? 0f : Mathf.Clamp(rootHeight * 0.035f, 16f, 42f);
            float windowWidth = rootWidth - marginX * 2f;
            float windowHeight = rootHeight - marginY * 2f;
            if (windowWidth <= 0f || windowHeight <= 0f)
                return;

            bool compactModal = windowWidth < 1350f || windowHeight < 700f;
            SetTopLeftRect(modalWindowRect, marginX, -marginY, windowWidth, windowHeight);
            EnsureModalWindowLayers();
            EnsureModalDecorations();
            if (modalOverlayImage != null)
                modalOverlayImage.color = profileTablet != null ? Color.clear : new Color(0f, 0f, 0f, .68f);
            SetStretchRect(modalBackgroundRect, 0f, 0f, 0f, 0f);
            SetStretchRect(modalFrameRect, 0f, 0f, 0f, 0f);
            if (profileTablet != null)
            {
                LayoutTabletAccountProfile(windowWidth, windowHeight);
                return;
            }

            float closeSize = Mathf.Clamp(windowHeight * 0.085f, 64f, 86f);
            SetTextButtonLabel(closeButton, string.Empty);
            if (profileTablet != null && closeButton != null)
            {
                DLWPhoneHudStyle.ApplyGlass(closeButton.image);
                var icon = closeButton.transform.Find("TabletCloseIcon");
                if (icon == null)
                    icon = DLWPhoneHudStyle.Icon((RectTransform)closeButton.transform, "close",
                        new Color(1f, .78f, .43f), 38f, 0f, "TabletCloseIcon").transform;
                var iconRect = (RectTransform)icon;
                iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(.5f, .5f);
                iconRect.anchoredPosition = Vector2.zero;
                icon.gameObject.SetActive(true);
            }
            else
            {
                Transform icon = closeButton != null ? closeButton.transform.Find("TabletCloseIcon") : null;
                if (icon != null) icon.gameObject.SetActive(false);
                MainLobbyButtonStyle.ApplyCloseIconButton(closeButton);
            }
            RectTransform closeRect = closeButton != null ? closeButton.transform as RectTransform : null;
            if (profileTablet != null)
                DLWAnimatedMainMenuRuntime.LayoutTabletCorner(closeRect, windowHeight, Vector2.left * 16f);
            else
                SetTopLeftRect(closeRect, windowWidth - closeSize - 32f, -32f, closeSize, closeSize);

            if (modalHeaderText != null)
            {
                modalHeaderText.text = GameLocalization.Text("menu.profile");
                ConfigureText(modalHeaderText, compactModal ? 40f : 48f, 26f, FontStyles.Bold, TextAlignmentOptions.Center, new Color(1f, .83f, .53f));
                SetTopLeftRect(modalHeaderText.rectTransform, windowWidth * 0.5f - 240f, -34f, 480f, 58f);
                modalHeaderText.transform.SetAsLastSibling();
            }

            float cardTop = compactModal ? 104f : 122f;
            float cardBottom = compactModal ? 54f : 68f;
            float outerX = Mathf.Clamp(windowWidth * 0.038f, 34f, 74f);
            float cardGap = Mathf.Clamp(windowWidth * 0.022f, 22f, 40f);
            float contentWidth = windowWidth - outerX * 2f;
            float cardHeight = Mathf.Max(300f, windowHeight - cardTop - cardBottom);
            float minimumDetailsWidth = compactModal ? 430f : 620f;
            float preferredIdentityWidth = Mathf.Clamp(contentWidth * 0.32f, compactModal ? 300f : 390f, 590f);
            float identityWidth = Mathf.Min(preferredIdentityWidth, Mathf.Max(270f, contentWidth - cardGap - minimumDetailsWidth));
            float detailsX = outerX + identityWidth + cardGap;
            float detailsWidth = Mathf.Max(300f, windowWidth - detailsX - outerX);

            SetTopLeftRect(identityCardRect, outerX, -cardTop, identityWidth, cardHeight);
            SetTopLeftRect(detailsCardRect, detailsX, -cardTop, detailsWidth, cardHeight);

            float frameSize = Mathf.Clamp(
                Mathf.Min(identityWidth * 0.68f, cardHeight * 0.54f),
                compactModal ? 178f : 220f,
                350f);
            float avatarSize = frameSize * 0.79f;
            float avatarInset = (frameSize - avatarSize) * 0.5f;
            float avatarFrameX = outerX + (identityWidth - frameSize) * 0.5f;
            float avatarFrameY = -cardTop - Mathf.Clamp(cardHeight * 0.055f, 20f, 34f);

            SetTopLeftRect(modalAvatarFrameRect, avatarFrameX, avatarFrameY, frameSize, frameSize);

            float albumButtonSize = compactModal ? 54f : 60f;
            SetTopLeftRect(
                photoAlbumButton != null ? photoAlbumButton.transform as RectTransform : null,
                avatarFrameX + frameSize - albumButtonSize * 0.78f,
                avatarFrameY - frameSize + albumButtonSize * 0.78f,
                albumButtonSize,
                albumButtonSize);
            EnsurePhotoAlbumIcon();

            if (avatarImage != null)
            {
                avatarImage.transform.SetParent(modalWindowRect, false);
                SetTopLeftRect(avatarImage.rectTransform, avatarFrameX + avatarInset, avatarFrameY - avatarInset, avatarSize, avatarSize);
                avatarImage.preserveAspect = false;
                PlaceBehindFrame(avatarImage.rectTransform, modalAvatarFrameRect);
            }

            SetTextVisible(true);
            MoveTextToModalWindow();
            ApplyRegisteredDynasty();

            float identityPadding = Mathf.Clamp(identityWidth * 0.07f, 20f, 34f);
            float nameY = avatarFrameY - frameSize - 18f;
            float profileRenameSize = compactModal ? 54f : 60f;
            float profileRenameGap = compactModal ? 8f : 12f;
            float identityInnerWidth = identityWidth - identityPadding * 2f;
            ConfigureText(nameText, compactModal ? 34f : 42f, compactModal ? 20f : 26f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
            SetTopLeftRect(nameText != null ? nameText.rectTransform : null, outerX + identityPadding, nameY,
                identityInnerWidth - profileRenameSize - profileRenameGap, profileRenameSize);

            SetTopLeftRect(
                profileRenameButton != null ? profileRenameButton.transform as RectTransform : null,
                outerX + identityWidth - identityPadding - profileRenameSize,
                nameY,
                profileRenameSize,
                profileRenameSize);
            EnsureProfileRenameIcon();

            ConfigureText(ageGenderText, compactModal ? 21f : 25f, compactModal ? 14f : 17f,
                FontStyles.Normal, TextAlignmentOptions.Center, new Color(0.68f, 0.79f, 0.92f, 1f));
            SetTopLeftRect(ageGenderText != null ? ageGenderText.rectTransform : null,
                outerX + identityPadding, nameY - profileRenameSize - 4f, identityInnerWidth, compactModal ? 38f : 44f);

            float detailsPadding = Mathf.Clamp(detailsWidth * 0.045f, 28f, 48f);
            float detailsTopY = -cardTop - Mathf.Clamp(cardHeight * 0.065f, 24f, 40f);
            bool showRegisteredDynasty = dynastyText != null && dynastyText.gameObject.activeSelf;

            if (showRegisteredDynasty)
            {
                ConfigureText(dynastyText, compactModal ? 25f : 31f, compactModal ? 17f : 21f,
                    FontStyles.Bold, TextAlignmentOptions.Left, new Color(0.88f, 0.95f, 1f, 1f), TextWrappingModes.Normal);
                SetTopLeftRect(dynastyText.rectTransform, detailsX + detailsPadding, detailsTopY,
                    detailsWidth - detailsPadding * 2f, compactModal ? 54f : 62f);
            }
            float infoFontSize = compactModal ? 29f : 35f;
            float infoLineHeight = compactModal ? 49f : 58f;
            float infoGap = compactModal ? 8f : 12f;
            float infoStartY = showRegisteredDynasty
                ? detailsTopY - (compactModal ? 68f : 78f)
                : detailsTopY;
            float infoWidth = detailsWidth - detailsPadding * 2f;
            Color primaryInfoColor = new Color(0.8f, 0.89f, 1f, 1f);
            Color secondaryInfoColor = new Color(0.68f, 0.79f, 0.92f, 1f);

            ConfigureText(titleText, infoFontSize, compactModal ? 15f : 19f, FontStyles.Normal, TextAlignmentOptions.Left, primaryInfoColor);
            SetTopLeftRect(titleText != null ? titleText.rectTransform : null, detailsX + detailsPadding, infoStartY, infoWidth, infoLineHeight);

            ConfigureText(publicIdText, infoFontSize, compactModal ? 15f : 19f, FontStyles.Normal, TextAlignmentOptions.Left, secondaryInfoColor);
            SetTopLeftRect(publicIdText != null ? publicIdText.rectTransform : null, detailsX + detailsPadding, infoStartY - (infoLineHeight + infoGap), infoWidth, infoLineHeight);

            LayoutRenameEditor(rootWidth, rootHeight, compactModal);
            SetObjectActive(renameEditorRect != null ? renameEditorRect.gameObject : null, renameEditorActive);

            HideTitleSelector();
            bool profilePublic = ProfileService.I == null || ProfileService.I.Current == null || ProfileService.I.Current.IsProfilePublic;
            SetTextButtonLabel(privacyToggleButton, profilePublic ? GameLocalization.Text("profile.privacy.public") : GameLocalization.Text("profile.privacy.private"));
            bool dynastyStyle = gameObject.scene.name == "DynastyLegacy";
            Color privacyLabelColor = dynastyStyle
                ? (profilePublic ? new Color(0.65f, 0.96f, 0.82f, 1f) : new Color(1f, 0.71f, 0.66f, 1f))
                : Color.white;
            ConfigureText(privacyToggleText, compactModal ? 20f : 24f, compactModal ? 13f : 15f, FontStyles.Bold, TextAlignmentOptions.Center, privacyLabelColor);
            if (!dynastyStyle && privacyToggleImage != null)
                privacyToggleImage.color = profilePublic ? new Color(0.12f, 0.42f, 0.32f, 1f) : new Color(0.42f, 0.18f, 0.18f, 1f);
            float privacyWidth = Mathf.Max(190f, identityWidth - identityPadding * 2f);
            float privacyHeight = compactModal ? 54f : 62f;
            float privacyY = -cardTop - cardHeight + privacyHeight + Mathf.Clamp(cardHeight * 0.055f, 20f, 34f);
            SetTopLeftRect(privacyToggleRect, outerX + identityPadding, privacyY, privacyWidth, privacyHeight);
            if (privacyToggleButton != null)
                privacyToggleButton.transform.SetAsLastSibling();

            if (profileRenameButton != null)
                profileRenameButton.transform.SetAsLastSibling();
            if (photoAlbumButton != null)
                photoAlbumButton.transform.SetAsLastSibling();
            SetObjectActive(dynastyRenameButton != null ? dynastyRenameButton.gameObject : null, false);
            if (renameEditorActive && renameEditorRect != null)
                renameEditorRect.SetAsLastSibling();

            if (closeButton != null)
                closeButton.transform.SetAsLastSibling();
        }

        private void LayoutTabletAccountProfile(float width, float height)
        {
            float sx = width / 1500f;
            float sy = height / 720f;
            float X(float value) => value * sx;
            float Y(float value) => -value * sy;
            float W(float value) => value * sx;
            float H(float value) => value * sy;
            PlayerProfile accountProfile = ProfileService.I != null ? ProfileService.I.Current : null;

            DLWAccountMenuStyle.Surface(modalBackgroundImage, "panel-shell");
            DLWAccountMenuStyle.Surface(identityCardImage, "card-shell");
            DLWAccountMenuStyle.Surface(detailsCardImage, "card-shell");
            DLWAccountMenuStyle.FitDisplay(modalOverlayRect);
            if (profileTabletTransition == null)
                DLWAccountMenuStyle.FitDisplay(modalWindowRect);
            SetStretchRect(modalBackgroundRect, 0f, 0f, 0f, 0f);

            if (tabletLogo == null)
                tabletLogo = DLWAccountMenuStyle.HeaderLogo(modalWindowRect);
            SetTopLeftRect(tabletLogo != null ? tabletLogo.rectTransform : null,
                X(51f), Y(47f), W(117f), H(57f));

            EnsureTabletAccountLabels();
            if (modalHeaderText != null)
            {
                modalHeaderText.text = GameLocalization.Text("menu.profile");
                ConfigureText(modalHeaderText, 34f, 22f, FontStyles.Bold,
                    TextAlignmentOptions.Left, DLWAccountMenuStyle.Ivory);
                DLWAccountMenuStyle.Text(modalHeaderText, 34f, DLWAccountMenuStyle.Ivory);
                SetTopLeftRect(modalHeaderText.rectTransform, X(222f), Y(43f), W(620f), H(48f));
            }
            PlaceTabletLabel(tabletSubtitleText, "profile.account.subtitle", 20f,
                X(224f), Y(91f), W(720f), H(30f), DLWAccountMenuStyle.Muted);
            PlaceTabletLabel(tabletPersonalCaption, "profile.account.personal_data", 13f,
                X(66f), Y(160f), W(400f), H(24f), DLWAccountMenuStyle.Copper);
            PlaceTabletLabel(tabletAccountCaption, "profile.account.account_data", 15f,
                X(515f), Y(201f), W(500f), H(26f), DLWAccountMenuStyle.Muted);

            SetTopLeftRect(identityCardRect, X(60f), Y(190f), W(410f), H(432f));
            SetTopLeftRect(detailsCardRect, X(510f), Y(236f), W(930f), H(312f));
            SetTopLeftRect(modalAvatarFrameRect, X(145f), Y(219f), W(240f), H(240f));
            if (modalAvatarFrameRect != null)
                ApplyProfileAvatarFrame(modalAvatarFrameRect.GetComponent<Image>());
            if (avatarImage != null)
            {
                avatarImage.transform.SetParent(modalWindowRect, false);
                SetTopLeftRect(avatarImage.rectTransform, X(161f), Y(235f), W(208f), H(208f));
                avatarImage.preserveAspect = true;
                PlaceBehindFrame(avatarImage.rectTransform, modalAvatarFrameRect);
            }

            SetTextVisible(true);
            MoveTextToModalWindow();
            ApplyRegisteredDynasty();
            ConfigureText(nameText, 34f, 22f, FontStyles.Bold, TextAlignmentOptions.Center,
                DLWAccountMenuStyle.Ivory, TextWrappingModes.Normal);
            DLWAccountMenuStyle.Text(nameText, 34f, DLWAccountMenuStyle.Ivory);
            SetTopLeftRect(nameText != null ? nameText.rectTransform : null,
                X(86f), Y(480f), W(358f), H(46f));
            ConfigureText(ageGenderText, 20f, 15f, FontStyles.Normal, TextAlignmentOptions.Center,
                DLWAccountMenuStyle.Muted);
            DLWAccountMenuStyle.Text(ageGenderText, 20f, DLWAccountMenuStyle.Muted);
            SetTopLeftRect(ageGenderText != null ? ageGenderText.rectTransform : null,
                X(86f), Y(526f), W(358f), H(32f));

            EnsureProfileRenameIcon();
            DLWAccountMenuStyle.Surface(profileRenameButton != null ? profileRenameButton.image : null, "row-shell");
            SetTopLeftRect(profileRenameButton != null ? profileRenameButton.transform as RectTransform : null,
                X(86f), Y(568f), W(358f), H(44f));
            StyleTabletButtonText(profileRenameButton, 21f);

            PlaceTabletLabel(tabletPublicIdCaption, "profile.account.public_id", 13f,
                X(535f), Y(255f), W(400f), H(24f), DLWAccountMenuStyle.Muted);
            if (publicIdText != null)
                publicIdText.text = accountProfile != null && !string.IsNullOrWhiteSpace(accountProfile.PublicPlayerId)
                    ? accountProfile.PublicPlayerId : "—";
            ConfigureText(publicIdText, 25f, 17f, FontStyles.Normal, TextAlignmentOptions.Left,
                DLWAccountMenuStyle.Ivory);
            DLWAccountMenuStyle.Text(publicIdText, 25f, DLWAccountMenuStyle.Ivory);
            SetTopLeftRect(publicIdText != null ? publicIdText.rectTransform : null,
                X(535f), Y(282f), W(800f), H(36f));

            PlaceTabletLabel(tabletTitleCaption, "profile.account.title", 13f,
                X(535f), Y(351f), W(400f), H(24f), DLWAccountMenuStyle.Muted);
            if (titleText != null && accountProfile != null)
            {
                string accountTitle = BuildServerProfileTitleLine(accountProfile);
                if (string.IsNullOrWhiteSpace(accountTitle))
                    accountTitle = MahjongTitleService.I != null
                        ? MahjongTitleService.I.GetProfileDisplayTitle(accountProfile)
                        : ResolveSelectedTitleFallback(accountProfile);
                titleText.text = string.IsNullOrWhiteSpace(accountTitle)
                    ? GameLocalization.Text("common.title_empty") : accountTitle;
            }
            ConfigureText(titleText, 25f, 17f, FontStyles.Normal, TextAlignmentOptions.Left,
                DLWAccountMenuStyle.Ivory, TextWrappingModes.Normal);
            DLWAccountMenuStyle.Text(titleText, 25f, DLWAccountMenuStyle.Ivory);
            SetTopLeftRect(titleText != null ? titleText.rectTransform : null,
                X(535f), Y(382f), W(820f), H(46f));

            PlaceTabletLabel(tabletPrivacyCaption, "profile.account.visibility", 13f,
                X(535f), Y(456f), W(500f), H(24f), DLWAccountMenuStyle.Muted);
            bool profilePublic = ProfileService.I == null || ProfileService.I.Current == null ||
                ProfileService.I.Current.IsProfilePublic;
            SetTextButtonLabel(privacyToggleButton, profilePublic
                ? GameLocalization.Text("profile.privacy.public")
                : GameLocalization.Text("profile.privacy.private"));
            DLWAccountMenuStyle.Surface(privacyToggleImage, "row-shell");
            SetTopLeftRect(privacyToggleRect, X(1120f), Y(470f), W(292f), H(51f));
            StyleTabletButtonText(privacyToggleButton, 21f);

            EnsurePhotoAlbumIcon();
            DLWAccountMenuStyle.Surface(photoAlbumButton != null ? photoAlbumButton.image : null, "row-shell");
            SetTopLeftRect(photoAlbumButton != null ? photoAlbumButton.transform as RectTransform : null,
                X(510f), Y(570f), W(930f), H(52f));
            StyleTabletButtonText(photoAlbumButton, 22f);

            PlaceTabletLabel(tabletFooterText, "profile.account.footer", 17f,
                X(66f), Y(660f), W(900f), H(28f), DLWAccountMenuStyle.Muted);

            SetTextButtonLabel(closeButton, string.Empty);
            DLWAccountMenuStyle.Surface(closeButton != null ? closeButton.image : null, "row-shell");
            SetTopLeftRect(closeButton != null ? closeButton.transform as RectTransform : null,
                X(1394f), Y(54f), W(54f), H(54f));
            if (closeButton != null)
            {
                Transform icon = closeButton.transform.Find("TabletCloseIcon");
                if (icon == null)
                    icon = DLWPhoneHudStyle.Icon((RectTransform)closeButton.transform, "close",
                        DLWAccountMenuStyle.Ivory, 32f, 0f, "TabletCloseIcon").transform;
                RectTransform iconRect = icon as RectTransform;
                if (iconRect != null)
                {
                    iconRect.anchorMin = Vector2.zero;
                    iconRect.anchorMax = Vector2.one;
                    iconRect.offsetMin = new Vector2(10f, 10f);
                    iconRect.offsetMax = new Vector2(-10f, -10f);
                }
                closeButton.transform.SetAsLastSibling();
            }

            LayoutRenameEditor(width, height, width < 1350f || height < 700f);
            SetObjectActive(renameEditorRect != null ? renameEditorRect.gameObject : null, renameEditorActive);
            if (renameEditorActive)
            {
                DLWAccountMenuStyle.Surface(renameWindowImage, "panel-shell");
                if (renameEditorRect != null) renameEditorRect.SetAsLastSibling();
            }
            SetObjectActive(dynastyRenameButton != null ? dynastyRenameButton.gameObject : null, false);
        }

        private void EnsureTabletAccountLabels()
        {
            EnsureTabletLabel(ref tabletSubtitleText, "AccountSubtitle");
            EnsureTabletLabel(ref tabletPersonalCaption, "PersonalDataCaption");
            EnsureTabletLabel(ref tabletAccountCaption, "AccountDataCaption");
            EnsureTabletLabel(ref tabletPublicIdCaption, "PublicIdCaption");
            EnsureTabletLabel(ref tabletTitleCaption, "TitleCaption");
            EnsureTabletLabel(ref tabletPrivacyCaption, "PrivacyCaption");
            EnsureTabletLabel(ref tabletFooterText, "AccountFooter");
        }

        private void EnsureTabletLabel(ref TextMeshProUGUI label, string name)
        {
            if (label == null)
                label = CreateGeneratedText(modalWindowRect, name, string.Empty, 18f, FontStyles.Normal);
            label.gameObject.SetActive(profileTablet != null);
        }

        private void PlaceTabletLabel(TextMeshProUGUI label, string key, float size,
            float x, float y, float width, float height, Color color)
        {
            if (label == null) return;
            label.text = GameLocalization.Text(key);
            ConfigureText(label, size, Mathf.Max(11f, size - 5f), FontStyles.Normal,
                TextAlignmentOptions.Left, color);
            DLWAccountMenuStyle.Text(label, size, color);
            SetTopLeftRect(label.rectTransform, x, y, width, height);
        }

        private static void StyleTabletButtonText(Button button, float size)
        {
            if (button == null) return;
            TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
            if (text == null) return;
            text.alignment = TextAlignmentOptions.Center;
            text.enableAutoSizing = true;
            text.fontSizeMin = Mathf.Max(14f, size - 6f);
            DLWAccountMenuStyle.Text(text, size, DLWAccountMenuStyle.Ivory);
        }

        private void ApplyProfilePanel(Image image, float radius)
        {
            if (image == null)
                return;

            if (gameObject.scene.name != "DynastyLegacy")
                MainLobbyButtonStyle.ApplyDlsWindow(image);
            else if (image.transform.Find("GlassSurface") == null)
                DLWPhoneHudStyle.GlassPanel(image, radius);
        }

        private static void ClipProfilePanelSurface(Image image)
        {
            if (image == null)
                return;

            Mask mask = image.GetComponent<Mask>();
            if (mask == null)
                mask = image.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;
        }

        private void ToggleProfilePrivacy()
        {
            PlayerProfile profile = ProfileService.I != null ? ProfileService.I.Current : null;
            if (profile == null || ProfileService.I == null)
                return;

            profile.EnsureData();
            ProfileService.I.SetProfilePublic(!profile.IsProfilePublic);
            Refresh();
        }

        private void OpenPhotoAlbum()
        {
            if (modalOverlayRect != null)
                ProfilePhotoAlbumRuntime.Open(modalOverlayRect, modalWindowRect, profileTablet != null);
        }

        private void RefreshRenameControls(PlayerProfile profile)
        {
            bool firstProfileRenameIsFree = profile != null && !profile.HasUsedFreeProfileRename;
            SetTextButtonLabel(profileRenameButton, string.Empty);
            EnsureProfileRenameIcon();
            if (renameInputPlaceholder != null)
                renameInputPlaceholder.text = GameLocalization.Text("profile.rename.placeholder");
            SetTextButtonLabel(renameConfirmButton, GameLocalization.Text("profile.rename.confirm"));
            SetTextButtonLabel(renameCancelButton, GameLocalization.Text("profile.rename.cancel"));

            bool profileAvailable = profile != null && ProfileService.I != null;
            if (profileRenameButton != null)
                profileRenameButton.interactable = profileAvailable && !renamePending;
            SetObjectActive(dynastyRenameButton != null ? dynastyRenameButton.gameObject : null, false);
            if (renameConfirmButton != null)
                renameConfirmButton.interactable = profileAvailable && !renamePending;
            if (renameCancelButton != null)
                renameCancelButton.interactable = !renamePending;
            if (renameInput != null)
                renameInput.interactable = profileAvailable && !renamePending;

            if (renameHeaderText != null)
            {
                renameHeaderText.text = activeRenameTarget == ProfileRenameTarget.DynastyName
                    ? GameLocalization.Text("profile.rename.dynasty.title")
                    : GameLocalization.Text("profile.rename.profile.title");
            }

            if (renameCostText != null)
            {
                int cost = activeRenameTarget == ProfileRenameTarget.DynastyName
                    ? DynastyRenameCost
                    : (firstProfileRenameIsFree ? 0 : PaidProfileRenameCost);
                renameCostText.text = cost <= 0
                    ? GameLocalization.Text("profile.rename.cost.free")
                    : GameLocalization.Format("profile.rename.cost.paid", cost);
            }

            if (renameStatusText != null)
            {
                renameStatusText.text = renamePending
                    ? GameLocalization.Text("profile.rename.saving")
                    : ResolveRenameError(renameError);
            }
        }

        private void LayoutRenameEditor(float width, float height, bool compactModal)
        {
            if (renameEditorRect == null || renameWindowRect == null)
                return;

            Stretch(renameEditorRect);

            float marginX = Mathf.Clamp(width * 0.035f, 24f, 64f);
            float marginY = Mathf.Clamp(height * 0.05f, 22f, 54f);
            float windowWidth = Mathf.Max(0f, width - marginX * 2f);
            float windowHeight = Mathf.Max(0f, height - marginY * 2f);
            SetTopLeftRect(renameWindowRect, marginX, -marginY, windowWidth, windowHeight);

            float contentWidth = Mathf.Clamp(windowWidth * 0.64f, 520f, 1080f);
            contentWidth = Mathf.Min(contentWidth, Mathf.Max(0f, windowWidth - 80f));
            float contentX = (windowWidth - contentWidth) * 0.5f;
            float headerY = compactModal ? -44f : -58f;
            float headerHeight = compactModal ? 58f : 72f;

            ConfigureText(renameHeaderText, compactModal ? 34f : 44f, 22f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
            SetTopLeftRect(renameHeaderText != null ? renameHeaderText.rectTransform : null, contentX, headerY, contentWidth, headerHeight);

            float costY = headerY - headerHeight - (compactModal ? 12f : 18f);
            ConfigureText(renameCostText, compactModal ? 22f : 28f, 16f, FontStyles.Normal, TextAlignmentOptions.Center, new Color(0.72f, 0.86f, 1f, 1f));
            SetTopLeftRect(renameCostText != null ? renameCostText.rectTransform : null, contentX, costY, contentWidth, 42f);

            float inputY = costY - (compactModal ? 62f : 78f);
            float inputHeight = compactModal ? 66f : 82f;
            SetTopLeftRect(renameInput != null ? renameInput.transform as RectTransform : null, contentX, inputY, contentWidth, inputHeight);
            if (renameInput != null && renameInput.textComponent is TextMeshProUGUI inputText)
                ConfigureText(inputText, compactModal ? 27f : 34f, 18f, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, Color.white);
            ConfigureText(renameInputPlaceholder, compactModal ? 25f : 31f, 17f, FontStyles.Italic, TextAlignmentOptions.MidlineLeft, new Color(0.55f, 0.68f, 0.82f, 1f));

            float statusY = inputY - inputHeight - 14f;
            ConfigureText(renameStatusText, compactModal ? 19f : 23f, 14f, FontStyles.Bold, TextAlignmentOptions.Center, new Color(1f, 0.64f, 0.58f, 1f));
            SetTopLeftRect(renameStatusText != null ? renameStatusText.rectTransform : null, contentX, statusY, contentWidth, 38f);

            float buttonGap = compactModal ? 16f : 24f;
            float buttonWidth = (contentWidth - buttonGap) * 0.5f;
            float buttonHeight = compactModal ? 58f : 70f;
            float buttonY = statusY - 54f;
            SetTopLeftRect(renameConfirmButton != null ? renameConfirmButton.transform as RectTransform : null, contentX, buttonY, buttonWidth, buttonHeight);
            SetTopLeftRect(renameCancelButton != null ? renameCancelButton.transform as RectTransform : null, contentX + buttonWidth + buttonGap, buttonY, buttonWidth, buttonHeight);
            RefreshRenameControls(ProfileService.I != null ? ProfileService.I.Current : null);
        }

        private void OpenProfileRenameEditor()
        {
            OpenRenameEditor(ProfileRenameTarget.ProfileName);
        }

        private void OpenDynastyRenameEditor()
        {
            OpenRenameEditor(ProfileRenameTarget.DynastyName);
        }

        private void OpenRenameEditor(ProfileRenameTarget target)
        {
            PlayerProfile profile = ProfileService.I != null ? ProfileService.I.Current : null;
            if (profile == null || renamePending)
                return;

            activeRenameTarget = target;
            renameEditorActive = true;
            renameError = string.Empty;
            if (renameInput != null)
            {
                renameInput.text = target == ProfileRenameTarget.DynastyName
                    ? profile.DynastyName ?? string.Empty
                    : profile.DisplayName ?? string.Empty;
            }

            RefreshRenameControls(profile);
            LayoutProfileInfo();
            if (renameInput != null)
            {
                renameInput.Select();
                renameInput.ActivateInputField();
            }
        }

        private void ConfirmRename()
        {
            if (renamePending)
                return;

            PlayerProfile profile = ProfileService.I != null ? ProfileService.I.Current : null;
            string newName = renameInput != null ? renameInput.text.Trim() : string.Empty;
            if (profile == null)
            {
                renameError = "profile.rename.profile_unavailable";
                RefreshRenameControls(null);
                return;
            }
            if (newName.Length < 2)
            {
                renameError = "profile.rename.invalid_name";
                RefreshRenameControls(profile);
                return;
            }

            string currentName = activeRenameTarget == ProfileRenameTarget.DynastyName
                ? profile.DynastyName
                : profile.DisplayName;
            if (string.Equals(newName, currentName != null ? currentName.Trim() : string.Empty, System.StringComparison.Ordinal))
            {
                renameError = "profile.rename.same_name";
                RefreshRenameControls(profile);
                return;
            }

            renameError = string.Empty;
            renamePending = true;
            RefreshRenameControls(profile);
            StartCoroutine(ProfileService.I.RenameIdentityOnServer(activeRenameTarget, newName, OnRenameCompleted));
        }

        private void OnRenameCompleted(bool success, string error, int _)
        {
            renamePending = false;
            if (success)
            {
                ResetRenameEditor();
                Refresh();
                return;
            }

            renameError = string.IsNullOrWhiteSpace(error) ? "profile.rename.request_failed" : error.Trim();
            RefreshRenameControls(ProfileService.I != null ? ProfileService.I.Current : null);
            LayoutProfileInfo();
        }

        private void CancelRename()
        {
            if (renamePending)
                return;

            ResetRenameEditor();
            LayoutProfileInfo();
        }

        private void ResetRenameEditor()
        {
            renameEditorActive = false;
            renamePending = false;
            renameError = string.Empty;
            if (renameInput != null)
            {
                renameInput.DeactivateInputField();
                renameInput.text = string.Empty;
            }
            SetObjectActive(renameEditorRect != null ? renameEditorRect.gameObject : null, false);
        }

        private static string ResolveRenameError(string error)
        {
            if (string.IsNullOrWhiteSpace(error))
                return string.Empty;

            string key = error.Trim();
            switch (key)
            {
                case "profile.rename.invalid_name":
                case "profile.rename.same_name":
                case "profile.rename.insufficient_amethyst":
                case "profile.rename.dynasty_taken":
                case "profile.rename.dynasty_reserved":
                case "profile.rename.account_required":
                case "profile.rename.invalid_session":
                case "profile.rename.profile_unavailable":
                    return GameLocalization.Text(key);
                default:
                    return GameLocalization.Text("profile.rename.request_failed");
            }
        }

        private void MoveTextToModalWindow()
        {
            if (modalWindowRect == null)
                return;

            MoveTextToParent(nameText, modalWindowRect);
            MoveTextToParent(publicIdText, modalWindowRect);
            MoveTextToParent(ageGenderText, modalWindowRect);
            MoveTextToParent(titleText, modalWindowRect);
            MoveTextToParent(rankText, modalWindowRect);
            MoveTextToParent(dynastyText, modalWindowRect);
            MoveTextToParent(slotText, modalWindowRect);
            MoveTextToParent(titleSelectHeaderText, modalWindowRect);
        }

        private static void MoveTextToParent(TextMeshProUGUI text, Transform parent)
        {
            if (text != null && text.transform.parent != parent)
                text.transform.SetParent(parent, false);
        }

        private void SetTextVisible(bool visible)
        {
            SetObjectActive(nameText != null ? nameText.gameObject : null, visible);
            SetObjectActive(publicIdText != null ? publicIdText.gameObject : null, visible);
            SetObjectActive(ageGenderText != null ? ageGenderText.gameObject : null, visible);
            SetObjectActive(titleText != null ? titleText.gameObject : null, visible);
            SetObjectActive(rankText != null ? rankText.gameObject : null, false);
            SetObjectActive(dynastyText != null ? dynastyText.gameObject : null, false);
            SetObjectActive(slotText != null ? slotText.gameObject : null, false);
            SetObjectActive(titleSelectHeaderText != null ? titleSelectHeaderText.gameObject : null, false);

            for (int i = 0; i < titleButtons.Count; i++)
                SetObjectActive(titleButtons[i] != null ? titleButtons[i].gameObject : null, false);
        }

        private void HideTitleSelector()
        {
            SetObjectActive(titleSelectHeaderText != null ? titleSelectHeaderText.gameObject : null, false);
            for (int i = 0; i < titleButtons.Count; i++)
                SetObjectActive(titleButtons[i] != null ? titleButtons[i].gameObject : null, false);
        }

        private void CreateTitleButtons(Transform parent, int count)
        {
            while (titleButtons.Count < count)
            {
                int index = titleButtons.Count;
                Button button = CreateTextButton(parent, "TitleSelectButton" + index, "-", 18f);
                TextMeshProUGUI label = button != null ? button.GetComponentInChildren<TextMeshProUGUI>(true) : null;
                titleButtons.Add(button);
                titleButtonLabels.Add(label);
                titleButtonIds.Add(string.Empty);
            }
        }

        private void BindTitleButtons()
        {
            for (int i = 0; i < titleButtons.Count; i++)
            {
                Button button = titleButtons[i];
                if (button == null)
                    continue;

                int capturedIndex = i;
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() =>
                {
                    if (capturedIndex >= 0 && capturedIndex < titleButtonIds.Count)
                        SelectTitle(titleButtonIds[capturedIndex]);
                });
            }
        }

        private void RefreshTitleButtons()
        {
            PlayerProfile profile = ProfileService.I != null ? ProfileService.I.Current : null;
            string selectedTitleId = string.Empty;
            IReadOnlyList<string> unlockedTitles = null;

            if (profile != null)
            {
                profile.EnsureData();
                if (profile.Mahjong != null)
                {
                    selectedTitleId = profile.Mahjong.SelectedTitleId ?? string.Empty;
                    unlockedTitles = profile.Mahjong.Titles;
                }
            }

            for (int i = 0; i < titleButtons.Count; i++)
            {
                bool hasTitle = unlockedTitles != null && i < unlockedTitles.Count && !string.IsNullOrWhiteSpace(unlockedTitles[i]);
                string titleId = hasTitle ? unlockedTitles[i].Trim() : string.Empty;
                titleButtonIds[i] = titleId;

                Button button = titleButtons[i];
                TextMeshProUGUI label = i < titleButtonLabels.Count ? titleButtonLabels[i] : null;

                if (button != null)
                    button.interactable = hasTitle && titleId != selectedTitleId;

                if (label == null)
                    continue;

                if (!hasTitle)
                {
                    label.text = "-";
                    label.color = new Color(0.55f, 0.62f, 0.72f, 1f);
                    continue;
                }

                bool selected = titleId == selectedTitleId;
                label.text = selected
                    ? GetTitleDisplayName(titleId) + "  " + GameLocalization.Text("profile.title_selected")
                    : GetTitleDisplayName(titleId);
                label.color = selected ? new Color(0.95f, 0.86f, 0.42f, 1f) : Color.white;
            }
        }

        private void LayoutTitleSelector(float x, float y, float width)
        {
            ConfigureText(titleSelectHeaderText, 22f, 14f, FontStyles.Bold, TextAlignmentOptions.Left, new Color(0.86f, 0.93f, 1f, 1f));
            SetTopLeftRect(titleSelectHeaderText != null ? titleSelectHeaderText.rectTransform : null, x, y, width, 30f);

            const int columns = 2;
            float buttonHeight = 36f;
            float gap = 10f;
            float buttonWidth = Mathf.Max(120f, (width - gap * (columns - 1)) / columns);
            float startY = y - 36f;

            for (int i = 0; i < titleButtons.Count; i++)
            {
                RectTransform rect = titleButtons[i] != null ? titleButtons[i].transform as RectTransform : null;
                int row = i / columns;
                int column = i % columns;
                float rowY = startY - row * (buttonHeight + gap);
                float columnX = x + column * (buttonWidth + gap);

                SetObjectActive(titleButtons[i] != null ? titleButtons[i].gameObject : null, expanded);
                SetTopLeftRect(rect, columnX, rowY, buttonWidth, buttonHeight);

                if (i < titleButtonLabels.Count && titleButtonLabels[i] != null)
                    ConfigureText(titleButtonLabels[i], 17f, 11f, FontStyles.Bold, TextAlignmentOptions.Center, titleButtonLabels[i].color);
            }
        }

        private string GetTitleDisplayName(string titleId)
        {
            if (MahjongTitleService.I != null)
                return MahjongTitleService.I.GetTitleDisplayName(titleId);

            return string.IsNullOrWhiteSpace(titleId) ? string.Empty : titleId.Trim();
        }

        private static string ResolveSelectedTitleFallback(PlayerProfile profile)
        {
            if (profile == null)
                return string.Empty;

            if (profile.Mahjong != null && !string.IsNullOrWhiteSpace(profile.Mahjong.SelectedTitleId))
                return profile.Mahjong.SelectedTitleId.Trim();

            return string.IsNullOrWhiteSpace(profile.GlobalTitleId) ? string.Empty : profile.GlobalTitleId.Trim();
        }

        private TextMeshProUGUI CreateGeneratedText(Transform parent, string objectName, string text, float fontSize, FontStyles style)
        {
            GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);

            RectTransform rect = textObject.GetComponent<RectTransform>();
            SetTopLeftRect(rect, 0f, 0f, 220f, 32f);

            TextMeshProUGUI label = textObject.GetComponent<TextMeshProUGUI>();
            label.text = text;
            ConfigureText(label, fontSize, Mathf.Max(10f, fontSize * 0.58f), style, TextAlignmentOptions.Left, new Color(0.88f, 0.94f, 1f, 1f));
            return label;
        }

        private Button CreateTextButton(Transform parent, string objectName, string label, float fontSize)
        {
            GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);

            Image image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.16f, 0.22f, 0.32f, 1f);
            image.raycastTarget = true;

            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            MainLobbyButtonStyle.Apply(button);
            if (gameObject.scene.name == "DynastyLegacy")
                DLWPhoneHudStyle.StationButton(button);

            TextMeshProUGUI text = CreateGeneratedText(buttonObject.transform, "Label", label, fontSize, FontStyles.Bold);
            ConfigureText(text, fontSize, 16f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
            MainLobbyButtonStyle.ApplyButtonLabelLayout(text);
            return button;
        }

        private static void SetTextButtonLabel(Button button, string label)
        {
            if (button == null)
                return;

            TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
            if (text != null)
                text.text = label;
        }

        private static void ConfigureText(
            TextMeshProUGUI label,
            float maxSize,
            float minSize,
            FontStyles style,
            TextAlignmentOptions alignment,
            Color color,
            TextWrappingModes wrappingMode = TextWrappingModes.NoWrap,
            TextOverflowModes overflowMode = TextOverflowModes.Truncate)
        {
            if (label == null)
                return;

            label.fontSize = maxSize;
            MainLobbyButtonStyle.ApplyFont(label);
            label.fontSizeMax = maxSize;
            label.fontSizeMin = minSize;
            label.enableAutoSizing = true;
            label.fontStyle = style;
            label.alignment = alignment;
            label.color = color;
            label.textWrappingMode = wrappingMode;
            label.overflowMode = overflowMode;
            label.margin = Vector4.zero;
            label.raycastTarget = false;
        }

        private static void SetTopLeftRect(RectTransform rect, float x, float y, float width, float height)
        {
            if (rect == null)
                return;

            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void Stretch(RectTransform rect)
        {
            if (rect == null)
                return;

            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void SetStretchRect(RectTransform rect, float left, float bottom, float right, float top)
        {
            if (rect == null)
                return;

            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(right, top);
        }

        private static void PlaceBehindFrame(RectTransform content, RectTransform frame)
        {
            if (content == null || frame == null || content.parent != frame.parent)
                return;

            int frameIndex = frame.GetSiblingIndex();
            content.SetSiblingIndex(frameIndex);
            frame.SetSiblingIndex(Mathf.Min(content.GetSiblingIndex() + 1, frame.parent.childCount - 1));
        }

        private static void ApplyProfileAvatarFrame(Image image)
        {
            if (image == null)
                return;

            if (cachedProfileAvatarFrameSprite == null)
            {
                cachedProfileAvatarFrameSprite = global::DownloadedResources.Load<Sprite>(ProfileAvatarFrameResourcePath);
                if (cachedProfileAvatarFrameSprite == null)
                {
                    Sprite[] sprites = global::DownloadedResources.LoadAll<Sprite>(ProfileAvatarFrameResourcePath);
                    if (sprites != null && sprites.Length > 0)
                        cachedProfileAvatarFrameSprite = sprites[0];
                }
            }

            if (cachedProfileAvatarFrameSprite != null)
            {
                image.sprite = cachedProfileAvatarFrameSprite;
                image.type = Image.Type.Simple;
                image.preserveAspect = false;
                image.color = Color.white;
            }
            else
            {
                MainLobbyButtonStyle.ApplyAvatarCard(image);
            }

            image.raycastTarget = false;
        }

        private static void RaiseAuxiliaryMenuRoots()
        {
            FriendsBootstrap.EnsureForCurrentScene();
            GlobalChatBootstrap.EnsureForCurrentScene();

            FriendsUI friends = FindAnyObjectByType<FriendsUI>(FindObjectsInactive.Include);
            if (friends != null)
            {
                friends.LayoutToggleButton();
                friends.transform.SetAsLastSibling();
            }

            GlobalChatUI chat = FindAnyObjectByType<GlobalChatUI>(FindObjectsInactive.Include);
            if (chat != null)
            {
                chat.LayoutToggleButton();
                chat.transform.SetAsLastSibling();
            }
        }

        private static void SetObjectActive(GameObject target, bool active)
        {
            if (target != null && target.activeSelf != active)
                target.SetActive(active);
        }
    }

    [Serializable]
    public sealed class GameCharacterProfileData
    {
        public string CharacterId;
        public string Nickname;
        public string GivenName;
        public string FamilyName;
        public int Age;
        public PlayerGender Gender;
        public string Biography;
        public string DynastyName;
        public string GameCode;
        public string Role;
        public string Rank;
        public int Level;
        public string PortraitId;
        public string BackgroundId;
        public string FrameId;
    }

    [Serializable]
    public sealed class GameCharacterProfileCollection
    {
        public string ActiveCharacterId;
        public List<GameCharacterProfileData> Characters = new List<GameCharacterProfileData>();
    }

    public static class GameCharacterProfileStore
    {
        private const string LegacyStorageKey = "Symbiosis.GameCharacterProfile.v1";
        private const string StorageKey = "Symbiosis.GameCharacterProfiles.v2";
        private const int MaximumCharacters = 12;
        private static GameCharacterProfileCollection collection;

        public static event Action Changed;

        public static IReadOnlyList<GameCharacterProfileData> All
        {
            get
            {
                EnsureLoaded();
                return collection.Characters;
            }
        }

        public static string ActiveCharacterId
        {
            get
            {
                EnsureLoaded();
                return collection.ActiveCharacterId;
            }
        }

        public static GameCharacterProfileData Current
        {
            get
            {
                EnsureLoaded();
                for (int i = 0; i < collection.Characters.Count; i++)
                    if (string.Equals(collection.Characters[i].CharacterId,
                            collection.ActiveCharacterId, StringComparison.Ordinal))
                        return collection.Characters[i];
                collection.ActiveCharacterId = collection.Characters[0].CharacterId;
                SaveCollection();
                return collection.Characters[0];
            }
        }

        public static void SaveAppearance(string portraitId, string backgroundId, string frameId)
        {
            GameCharacterProfileData profile = Current;
            profile.PortraitId = ProfileAvatarBuilderCatalog.ResolvePortraitId(portraitId);
            profile.BackgroundId = ProfileAvatarBuilderCatalog.ResolveBackgroundId(backgroundId);
            profile.FrameId = ProfileAvatarBuilderCatalog.ResolveFrameId(frameId);
            if (string.IsNullOrWhiteSpace(profile.Role))
                profile.Role = ProfileAvatarBuilderCatalog.GetPortraitLabel(profile.PortraitId);
            SaveCollection();
            Changed?.Invoke();
        }

        public static void SaveIdentity(ImperialGeneratedIdentity identity)
        {
            if (identity == null)
                return;

            GameCharacterProfileData profile = Current;
            profile.GivenName = identity.GivenName ?? string.Empty;
            profile.FamilyName = identity.FamilyName ?? string.Empty;
            profile.Nickname = string.IsNullOrWhiteSpace(identity.FullName) ? "НОВЫЙ ПЕРСОНАЖ" : identity.FullName;
            profile.Age = Mathf.Clamp(identity.Age, 0, 120);
            profile.Gender = identity.Gender;
            profile.Role = string.IsNullOrWhiteSpace(identity.Role) ? "НЕ ОПРЕДЕЛЕНА" : identity.Role.Trim();
            profile.Biography = identity.Biography ?? string.Empty;
            profile.PortraitId = ProfileAvatarBuilderCatalog.ResolvePortraitId(identity.PortraitId);
            profile.BackgroundId = ProfileAvatarBuilderCatalog.ResolveBackgroundId(identity.BackgroundId);
            profile.FrameId = ProfileAvatarBuilderCatalog.ResolveFrameId(identity.FrameId);
            SaveCollection();
            Changed?.Invoke();
        }

        public static bool Select(string characterId, out string error)
        {
            EnsureLoaded();
            for (int i = 0; i < collection.Characters.Count; i++)
            {
                GameCharacterProfileData candidate = collection.Characters[i];
                if (!string.Equals(candidate.CharacterId, characterId, StringComparison.Ordinal))
                    continue;
                if (string.Equals(collection.ActiveCharacterId, candidate.CharacterId,
                        StringComparison.Ordinal))
                {
                    error = "Этот персонаж уже активен.";
                    return false;
                }
                collection.ActiveCharacterId = candidate.CharacterId;
                SaveCollection();
                Changed?.Invoke();
                error = string.Empty;
                return true;
            }
            error = "Персонаж не найден.";
            return false;
        }

        public static bool CreatePrototypeCharacter(out GameCharacterProfileData created, out string error)
        {
            EnsureLoaded();
            created = null;
            if (collection.Characters.Count >= MaximumCharacters)
            {
                error = "Достигнут технический лимит персонажей: " + MaximumCharacters + ".";
                return false;
            }

            GameCharacterProfileData source = Current;
            string[] portraits = ProfileAvatarBuilderCatalog.PortraitIds;
            int portraitIndex = collection.Characters.Count % Mathf.Max(1, portraits.Length);
            created = new GameCharacterProfileData
            {
                CharacterId = CreateCharacterId(),
                Nickname = "ПЕРСОНАЖ " + (collection.Characters.Count + 1),
                DynastyName = source.DynastyName,
                GameCode = CreateGameCode(),
                Role = portraits.Length > 0
                    ? ProfileAvatarBuilderCatalog.GetPortraitLabel(portraits[portraitIndex])
                    : "ПИЛОТ",
                Rank = "НОВОБРАНЕЦ",
                Level = 1,
                PortraitId = portraits.Length > 0 ? portraits[portraitIndex] : source.PortraitId,
                BackgroundId = source.BackgroundId,
                FrameId = source.FrameId
            };
            EnsureValid(created);
            collection.Characters.Add(created);
            SaveCollection();
            Changed?.Invoke();
            error = string.Empty;
            return true;
        }

        private static void EnsureLoaded()
        {
            if (collection != null)
                return;

            string storageKey = ClientProfileScope.AppendToKey(StorageKey);
            string json = PlayerPrefs.GetString(storageKey, string.Empty);
            if (!string.IsNullOrWhiteSpace(json))
            {
                try
                {
                    collection = JsonUtility.FromJson<GameCharacterProfileCollection>(json);
                }
                catch (Exception error)
                {
                    Debug.LogWarning("[GameCharacterProfileStore] Invalid character collection: " +
                        error.GetType().Name);
                }
            }

            if (collection == null)
            {
                GameCharacterProfileData legacy = LoadLegacy();
                collection = new GameCharacterProfileCollection();
                collection.Characters.Add(legacy ?? new GameCharacterProfileData());
            }

            EnsureCollectionValid();
            SaveCollection();
        }

        private static void EnsureValid(GameCharacterProfileData profile)
        {
            if (string.IsNullOrWhiteSpace(profile.CharacterId))
                profile.CharacterId = CreateCharacterId();
            if (string.IsNullOrWhiteSpace(profile.Nickname))
                profile.Nickname = "НОВЫЙ ПЕРСОНАЖ";
            profile.GivenName = profile.GivenName ?? string.Empty;
            profile.FamilyName = profile.FamilyName ?? string.Empty;
            profile.Age = Mathf.Clamp(profile.Age, 0, 120);
            if (!Enum.IsDefined(typeof(PlayerGender), profile.Gender))
                profile.Gender = PlayerGender.NotSpecified;
            profile.Biography = profile.Biography ?? string.Empty;
            if (string.IsNullOrWhiteSpace(profile.DynastyName))
                profile.DynastyName = "НЕ СОСТОИТ";
            if (string.IsNullOrWhiteSpace(profile.GameCode))
                profile.GameCode = CreateGameCode();
            if (string.IsNullOrWhiteSpace(profile.Rank))
                profile.Rank = "НОВОБРАНЕЦ";

            profile.Level = Mathf.Max(1, profile.Level);
            profile.PortraitId = ProfileAvatarBuilderCatalog.ResolvePortraitId(profile.PortraitId);
            profile.BackgroundId = ProfileAvatarBuilderCatalog.ResolveBackgroundId(profile.BackgroundId);
            profile.FrameId = ProfileAvatarBuilderCatalog.ResolveFrameId(profile.FrameId);
            if (string.IsNullOrWhiteSpace(profile.Role))
                profile.Role = ProfileAvatarBuilderCatalog.GetPortraitLabel(profile.PortraitId);
        }

        private static void EnsureCollectionValid()
        {
            collection.Characters ??= new List<GameCharacterProfileData>();
            if (collection.Characters.Count == 0)
                collection.Characters.Add(new GameCharacterProfileData());
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = collection.Characters.Count - 1; i >= 0; i--)
            {
                GameCharacterProfileData profile = collection.Characters[i];
                if (profile == null)
                {
                    collection.Characters.RemoveAt(i);
                    continue;
                }
                EnsureValid(profile);
                while (!ids.Add(profile.CharacterId))
                    profile.CharacterId = CreateCharacterId();
            }
            if (collection.Characters.Count == 0)
            {
                GameCharacterProfileData profile = new GameCharacterProfileData();
                EnsureValid(profile);
                collection.Characters.Add(profile);
            }
            bool activeExists = false;
            for (int i = 0; i < collection.Characters.Count; i++)
                activeExists |= string.Equals(collection.Characters[i].CharacterId,
                    collection.ActiveCharacterId, StringComparison.Ordinal);
            if (!activeExists)
                collection.ActiveCharacterId = collection.Characters[0].CharacterId;
        }

        private static GameCharacterProfileData LoadLegacy()
        {
            string scopedKey = ClientProfileScope.AppendToKey(LegacyStorageKey);
            string json = PlayerPrefs.GetString(scopedKey,
                PlayerPrefs.GetString(LegacyStorageKey, string.Empty));
            if (string.IsNullOrWhiteSpace(json))
                return null;
            try
            {
                return JsonUtility.FromJson<GameCharacterProfileData>(json);
            }
            catch (Exception error)
            {
                Debug.LogWarning("[GameCharacterProfileStore] Invalid legacy game profile: " +
                    error.GetType().Name);
                return null;
            }
        }

        private static void SaveCollection()
        {
            PlayerPrefs.SetString(ClientProfileScope.AppendToKey(StorageKey),
                JsonUtility.ToJson(collection));
            PlayerPrefs.Save();
        }

        private static string CreateCharacterId() =>
            "CHAR-" + Guid.NewGuid().ToString("N").Substring(0, 12).ToUpperInvariant();

        private static string CreateGameCode() =>
            "GAME-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
    }

    [DisallowMultipleComponent]
    public sealed class GameCharacterProfileOverlay : MonoBehaviour
    {
        private const string ObjectName = "GameCharacterProfileFullscreen";
        private const string DynastyStatePath = "/dynasties/me";
        private const string ImperialReputationPath = "/dynasty/world/imperial-reputation";

        [Serializable]
        private sealed class ProfileDynastyData
        {
            public string code;
            public string name;
            public string status;
            public string founderName;
            public string memberRole;
            public int memberCount;
            public int taxRateBasisPoints;
            public long treasurySolars;
            public DLWDynastyEmblemConfig emblem;
        }

        [Serializable]
        private sealed class ProfileDynastyResponse
        {
            public bool success;
            public string error;
            public bool hasDynasty;
            public ProfileDynastyData dynasty;
        }

        [Serializable]
        private sealed class LineageReputationData
        {
            public int playerPoints;
            public int completedContracts;
        }

        [Serializable]
        private sealed class LineageReputationResponse
        {
            public bool success;
            public string error;
            public LineageReputationData reputation;
        }

        private RectTransform rootRect;
        private RectTransform safeAreaRect;
        private RectTransform documentViewRect;
        private RectTransform editorViewRect;
        private Image fullscreenBackground;
        private Image documentBackground;
        private Image documentPortrait;
        private Image documentFrame;
        private Image previewBackground;
        private Image previewPortrait;
        private Image previewFrame;
        private TextMeshProUGUI summaryText;
        private TextMeshProUGUI profileNameText;
        private TextMeshProUGUI profileDynastyText;
        private TextMeshProUGUI profileDetailsText;
        private TextMeshProUGUI dynastyCrestEmptyText;
        private TextMeshProUGUI dynastyCrestInfoText;
        private DLWDynastyEmblemView dynastyCrestView;
        private Image[] portraitChoicePanels;
        private Image[] backgroundChoicePanels;
        private Image[] frameChoicePanels;
        private Image femalePortraitTabSurface;
        private Image malePortraitTabSurface;
        private Image firstFramePageSurface;
        private Image secondFramePageSurface;
        private string draftPortraitId;
        private string draftBackgroundId;
        private string draftFrameId;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;
        private bool editorActive;
        private bool showingFemalePortraits = true;
        private bool showingFirstFramePage = true;
        private bool dynastyRequestInFlight;
        private int dynastySyncGeneration;
        private ProfileDynastyResponse dynastyState;
        private LineageReputationResponse lineageReputationState;
        private static string registeredDynastySession = string.Empty;
        private static string registeredDynastyName = string.Empty;
        private static string registeredDynastyStateSession = string.Empty;
        private static ProfileDynastyResponse registeredDynastyState;

        internal static event Action RegisteredDynastyChanged;

        internal static bool TryGetRegisteredDynastyName(out string dynastyName)
        {
            string currentSession = ProfileService.GetCurrentSessionToken() ?? string.Empty;
            bool available = !string.IsNullOrWhiteSpace(currentSession) &&
                             string.Equals(currentSession, registeredDynastySession, StringComparison.Ordinal) &&
                             !string.IsNullOrWhiteSpace(registeredDynastyName);
            dynastyName = available ? registeredDynastyName : string.Empty;
            return available;
        }

        private static void PublishRegisteredDynasty(ProfileDynastyResponse state, string session)
        {
            session ??= string.Empty;
            string currentSession = ProfileService.GetCurrentSessionToken() ?? string.Empty;
            if (!string.Equals(session, currentSession, StringComparison.Ordinal))
                return;

            string name = state != null && state.success && state.hasDynasty && state.dynasty != null
                ? state.dynasty.name?.Trim() ?? string.Empty
                : string.Empty;
            if (string.IsNullOrWhiteSpace(session))
                name = string.Empty;

            bool changed = !string.Equals(registeredDynastySession, session, StringComparison.Ordinal) ||
                           !string.Equals(registeredDynastyName, name, StringComparison.Ordinal);
            registeredDynastySession = session;
            registeredDynastyName = name;
            registeredDynastyStateSession = session;
            registeredDynastyState = state;
            if (changed)
                RegisteredDynastyChanged?.Invoke();
        }

        internal static IEnumerator SynchronizeRegisteredDynasty(string session, Func<bool> generationIsCurrent)
        {
            session ??= string.Empty;
            if (generationIsCurrent == null || !generationIsCurrent() ||
                !string.Equals(session, ProfileService.GetCurrentSessionToken() ?? string.Empty, StringComparison.Ordinal))
                yield break;

            PublishRegisteredDynasty(null, session);
            if (string.IsNullOrWhiteSpace(session))
                yield break;

            using UnityWebRequest request = UnityWebRequest.Get(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, DynastyStatePath));
            ProfileService.ApplySessionAuthorization(request, session);
            yield return request.SendWebRequest();

            if (!generationIsCurrent() ||
                !string.Equals(session, ProfileService.GetCurrentSessionToken() ?? string.Empty, StringComparison.Ordinal))
                yield break;

            PublishRegisteredDynasty(ParseDynastyResponse(request), session);
        }

        public static void Show(RectTransform parent)
        {
            if (parent == null)
                return;

            Transform existing = parent.Find(ObjectName);
            GameCharacterProfileOverlay overlay = existing != null
                ? existing.GetComponent<GameCharacterProfileOverlay>()
                : null;

            if (overlay == null)
            {
                GameObject root = new GameObject(
                    ObjectName,
                    typeof(RectTransform),
                    typeof(Canvas),
                    typeof(CanvasRenderer),
                    typeof(Image),
                    typeof(GraphicRaycaster));
                root.transform.SetParent(parent, false);
                DLWGameplayModalGuard.Attach(root);
                overlay = root.AddComponent<GameCharacterProfileOverlay>();
            }

            overlay.Open();
        }

        public static void Hide(RectTransform parent)
        {
            if (parent == null)
                return;

            Transform existing = parent.Find(ObjectName);
            if (existing != null && existing.gameObject.activeSelf)
                existing.gameObject.SetActive(false);
        }

        private void Awake()
        {
            rootRect = transform as RectTransform;
            BuildUi();
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            bool escapePressed = UnityEngine.InputSystem.Keyboard.current != null &&
                UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            bool escapePressed = Input.GetKeyDown(KeyCode.Escape);
#else
            bool escapePressed = false;
#endif
            if (escapePressed)
            {
                if (editorActive)
                    ShowDocumentView();
                else
                    Close();
                return;
            }

            if (lastScreenSize.x != Screen.width ||
                lastScreenSize.y != Screen.height ||
                lastSafeArea != Screen.safeArea)
            {
                ApplySafeArea();
            }
        }

        private void Open()
        {
            StopAllCoroutines();
            dynastyRequestInFlight = false;
            dynastySyncGeneration++;
            BuildUi();
            GameCharacterProfileData profile = GameCharacterProfileStore.Current;
            draftPortraitId = ProfileAvatarBuilderCatalog.ResolvePortraitId(profile.PortraitId);
            draftBackgroundId = ProfileAvatarBuilderCatalog.ResolveBackgroundId(profile.BackgroundId);
            draftFrameId = ProfileAvatarBuilderCatalog.ResolveFrameId(profile.FrameId);
            SetPortraitGroup(IsFemalePortraitId(draftPortraitId));
            SetFramePage(IsFirstFramePage(draftFrameId));
            dynastyState = null;
            PublishRegisteredDynasty(null, ProfileService.GetCurrentSessionToken());
            lineageReputationState = null;
            RefreshProfileData(profile);
            RefreshPreview();
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            ApplySafeArea();
            ShowDocumentView();
            StartDynastySynchronization();
        }

        private void Close()
        {
            StopAllCoroutines();
            dynastySyncGeneration++;
            dynastyRequestInFlight = false;
            gameObject.SetActive(false);
        }

        private void SaveAndReturn()
        {
            GameCharacterProfileStore.SaveAppearance(draftPortraitId, draftBackgroundId, draftFrameId);
            RefreshProfileData(GameCharacterProfileStore.Current);
            RefreshPreview();
            ShowDocumentView();
        }

        private void ShowDocumentView()
        {
            editorActive = false;
            if (documentViewRect != null)
                documentViewRect.gameObject.SetActive(true);
            if (editorViewRect != null)
                editorViewRect.gameObject.SetActive(false);
        }

        private void ShowEditorView()
        {
            editorActive = true;
            if (documentViewRect != null)
                documentViewRect.gameObject.SetActive(false);
            if (editorViewRect != null)
                editorViewRect.gameObject.SetActive(true);
            SetPortraitGroup(IsFemalePortraitId(draftPortraitId));
            SetFramePage(IsFirstFramePage(draftFrameId));
            RefreshPreview();
        }

        private void BuildUi()
        {
            if (rootRect == null)
                rootRect = transform as RectTransform;
            if (rootRect == null || safeAreaRect != null)
                return;

            Stretch(rootRect);
            Canvas overlayCanvas = GetComponent<Canvas>();
            if (overlayCanvas != null)
            {
                overlayCanvas.overrideSorting = true;
                overlayCanvas.sortingOrder = 32766;
            }

            fullscreenBackground = GetComponent<Image>();
            fullscreenBackground.sprite = ProfileAvatarBuilderCatalog.GetBackgroundSprite(ProfileAvatarBuilderCatalog.DefaultBackgroundId);
            fullscreenBackground.color = new Color(0.32f, 0.42f, 0.58f, 1f);
            fullscreenBackground.raycastTarget = true;
            fullscreenBackground.preserveAspect = false;

            GameObject shade = CreateImage(transform, "ProfileShade", null, new Color(0f, 0.008f, 0.022f, 0.82f), false).gameObject;
            Stretch(shade.transform as RectTransform);

            safeAreaRect = CreateRect(transform, "GameProfileSafeArea");
            documentViewRect = BuildDocumentView(safeAreaRect);
            editorViewRect = BuildEditorView(safeAreaRect);

            ApplySafeArea();
        }

        private RectTransform BuildDocumentView(RectTransform parent)
        {
            RectTransform view = CreateRect(parent, "ProfileDocumentView");
            Stretch(view);

            RectTransform document = CreateRect(view, "ProfileDocumentCard");
            SetNormalizedRect(document, 0.025f, 0.035f, 0.975f, 0.965f);
            Image surface = document.gameObject.AddComponent<Image>();
            surface.color = new Color(0.018f, 0.035f, 0.055f, 0.985f);
            surface.raycastTarget = true;
            AddTechnicalOutline(surface, new Color(0.76f, 0.58f, 0.22f, 0.95f));

            TextMeshProUGUI header = CreateText(document, "DocumentHeader", "Игровой профиль персонажа", 44f, FontStyles.Bold);
            header.color = new Color(0.94f, 0.82f, 0.52f, 1f);
            SetNormalizedRect(header.rectTransform, 0.04f, 0.865f, 0.96f, 0.95f);

            TextMeshProUGUI documentType = CreateText(document, "DocumentType", "Данные персонажа и династии", 28f, FontStyles.Normal);
            documentType.color = new Color(0.54f, 0.66f, 0.76f, 1f);
            SetNormalizedRect(documentType.rectTransform, 0.04f, 0.82f, 0.96f, 0.865f);

            RectTransform avatarSlot = CreateRect(document, "DocumentAvatar");
            SetNormalizedRect(avatarSlot, 0.045f, 0.17f, 0.35f, 0.79f);
            RectTransform avatarBounds = avatarSlot;
            avatarSlot = CreateRect(avatarBounds, "SquarePortrait");
            AspectRatioFitter avatarAspect = avatarSlot.gameObject.AddComponent<AspectRatioFitter>();
            avatarAspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            avatarAspect.aspectRatio = 1f;
            Image avatarSurface = avatarSlot.gameObject.AddComponent<Image>();
            avatarSurface.color = Color.clear;
            avatarSurface.raycastTarget = false;

            RectTransform avatarWindow = CreateRect(avatarSlot, "RectangularPictureWindow");
            SetNormalizedRect(avatarWindow, 0.15f, 0.15f, 0.85f, 0.85f);
            avatarWindow.gameObject.AddComponent<RectMask2D>();

            documentBackground = CreateImage(avatarWindow, "Background", null, Color.white, false);
            documentPortrait = CreateImage(avatarWindow, "Portrait", null, Color.white, false);
            documentFrame = CreateImage(avatarSlot, "Frame", null, Color.white, false);
            Stretch(documentBackground.rectTransform);
            SetNormalizedRect(documentPortrait.rectTransform, 0.02f, 0f, 0.98f, 0.96f);
            Stretch(documentFrame.rectTransform);
            documentFrame.transform.SetAsLastSibling();
            documentBackground.preserveAspect = false;
            documentPortrait.preserveAspect = true;
            documentFrame.preserveAspect = true;

            RectTransform dataPanel = CreateRect(document, "CharacterData");
            SetNormalizedRect(dataPanel, 0.39f, 0.22f, 0.70f, 0.77f);
            Image dataSurface = dataPanel.gameObject.AddComponent<Image>();
            dataSurface.color = new Color(0.025f, 0.052f, 0.076f, 0.94f);
            dataSurface.raycastTarget = false;
            AddTechnicalOutline(dataSurface, new Color(0.24f, 0.42f, 0.54f, 0.8f));

            TextMeshProUGUI dataHeader = CreateText(dataPanel, "DataHeader", "ДАННЫЕ ПЕРСОНАЖА", 19f, FontStyles.Bold);
            dataHeader.alignment = TextAlignmentOptions.MidlineLeft;
            dataHeader.color = new Color(0.62f, 0.82f, 0.94f, 1f);
            SetNormalizedRect(dataHeader.rectTransform, 0.07f, 0.82f, 0.93f, 0.94f);

            profileNameText = CreateText(dataPanel, "ProfileName", "НОВЫЙ ПЕРСОНАЖ", 30f, FontStyles.Bold);
            profileNameText.alignment = TextAlignmentOptions.MidlineLeft;
            SetNormalizedRect(profileNameText.rectTransform, 0.07f, 0.68f, 0.93f, 0.82f);

            profileDynastyText = CreateText(dataPanel, "ProfileDynasty", "Игровая династия: НЕ СОСТОИТ", 19f, FontStyles.Bold);
            profileDynastyText.alignment = TextAlignmentOptions.MidlineLeft;
            profileDynastyText.color = new Color(0.78f, 0.86f, 0.92f, 1f);
            profileDynastyText.textWrappingMode = TextWrappingModes.Normal;
            SetNormalizedRect(profileDynastyText.rectTransform, 0.07f, 0.55f, 0.93f, 0.68f);

            profileDetailsText = CreateText(dataPanel, "ProfileDetails", "Код: —", 17f, FontStyles.Normal);
            profileDetailsText.alignment = TextAlignmentOptions.TopLeft;
            profileDetailsText.color = new Color(0.64f, 0.74f, 0.82f, 1f);
            profileDetailsText.textWrappingMode = TextWrappingModes.Normal;
            profileDetailsText.overflowMode = TextOverflowModes.Ellipsis;
            SetNormalizedRect(profileDetailsText.rectTransform, 0.07f, 0.08f, 0.93f, 0.55f);

            RectTransform crestPanel = CreateRect(document, "DynastyCrestPlaceholder");
            SetNormalizedRect(crestPanel, 0.745f, 0.22f, 0.955f, 0.77f);
            Image crestSurface = crestPanel.gameObject.AddComponent<Image>();
            crestSurface.color = new Color(0.022f, 0.038f, 0.06f, 0.95f);
            crestSurface.raycastTarget = false;
            AddTechnicalOutline(crestSurface, new Color(0.76f, 0.58f, 0.22f, 0.8f));

            TextMeshProUGUI crestHeader = CreateText(crestPanel, "CrestHeader", "ГЕРБ ДИНАСТИИ", 21f, FontStyles.Bold);
            crestHeader.color = new Color(0.94f, 0.82f, 0.52f, 1f);
            SetNormalizedRect(crestHeader.rectTransform, 0.06f, 0.77f, 0.94f, 0.92f);

            RectTransform crestHost = CreateRect(crestPanel, "DynastyCrest");
            SetNormalizedRect(crestHost, 0.08f, 0.16f, 0.92f, 0.76f);
            dynastyCrestView = DLWDynastyEmblemView.Create(crestHost, "Emblem");
            Stretch(dynastyCrestView.transform as RectTransform);
            dynastyCrestView.Apply(DLWDynastyEmblemCatalog.Default());
            dynastyCrestView.gameObject.SetActive(false);

            dynastyCrestEmptyText = CreateText(crestPanel, "CrestEmptyState", "СИНХРОНИЗАЦИЯ\nС ИМПЕРСКИМ РЕЕСТРОМ...", 17f, FontStyles.Normal);
            dynastyCrestEmptyText.color = new Color(0.52f, 0.62f, 0.7f, 1f);
            dynastyCrestEmptyText.textWrappingMode = TextWrappingModes.Normal;
            SetNormalizedRect(dynastyCrestEmptyText.rectTransform, 0.10f, 0.18f, 0.90f, 0.72f);

            dynastyCrestInfoText = CreateText(crestPanel, "CrestDynastyInfo", string.Empty, 15f, FontStyles.Bold);
            dynastyCrestInfoText.color = new Color(0.94f, 0.82f, 0.52f, 1f);
            dynastyCrestInfoText.textWrappingMode = TextWrappingModes.Normal;
            SetNormalizedRect(dynastyCrestInfoText.rectTransform, 0.06f, 0.035f, 0.94f, 0.18f);

            Button editButton = CreateTextButton(document, "EditAvatar", "Настроить аватар", 32f);
            SetNormalizedRect(editButton.transform as RectTransform, 0.39f, 0.055f, 0.66f, 0.18f);
            editButton.onClick.AddListener(ShowEditorView);

            Button closeButton = CreateTextButton(document, "CloseProfile", "Закрыть ×", 32f);
            SetNormalizedRect(closeButton.transform as RectTransform, 0.70f, 0.055f, 0.94f, 0.18f);
            closeButton.onClick.AddListener(Close);
            return view;
        }

        private RectTransform BuildEditorView(RectTransform parent)
        {
            RectTransform view = CreateRect(parent, "AvatarEditorView");
            Stretch(view);

            RectTransform card = CreateRect(view, "AvatarEditorCard");
            SetNormalizedRect(card, 0.06f, 0.08f, 0.94f, 0.91f);
            Image cardSurface = card.gameObject.AddComponent<Image>();
            cardSurface.color = new Color(0.014f, 0.032f, 0.052f, 0.985f);
            cardSurface.raycastTarget = true;
            AddTechnicalOutline(cardSurface, new Color(0.28f, 0.68f, 0.82f, 0.9f));

            TextMeshProUGUI title = CreateText(card, "EditorTitle", "ТЕХНИЧЕСКИЙ КОНСТРУКТОР АВАТАРА", 31f, FontStyles.Bold);
            SetNormalizedRect(title.rectTransform, 0.04f, 0.88f, 0.96f, 0.96f);

            TextMeshProUGUI hint = CreateText(card, "EditorHint", "Три независимых слоя: персонаж, фон и рамка", 17f, FontStyles.Normal);
            hint.color = new Color(0.62f, 0.76f, 0.86f, 1f);
            SetNormalizedRect(hint.rectTransform, 0.04f, 0.835f, 0.96f, 0.885f);

            RectTransform previewSlot = CreateRect(card, "AvatarPreviewSlot");
            SetNormalizedRect(previewSlot, 0.04f, 0.16f, 0.40f, 0.82f);
            AspectRatioFitter previewAspect = previewSlot.gameObject.AddComponent<AspectRatioFitter>();
            previewAspect.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
            previewAspect.aspectRatio = 1f;
            Image previewSurface = previewSlot.gameObject.AddComponent<Image>();
            previewSurface.color = Color.clear;
            previewSurface.raycastTarget = false;

            RectTransform previewWindow = CreateRect(previewSlot, "RectangularPictureWindow");
            SetNormalizedRect(previewWindow, 0.15f, 0.15f, 0.85f, 0.85f);
            previewWindow.gameObject.AddComponent<RectMask2D>();

            previewBackground = CreateImage(previewWindow, "PreviewBackground", null, Color.white, false);
            previewPortrait = CreateImage(previewWindow, "PreviewPortrait", null, Color.white, false);
            previewFrame = CreateImage(previewSlot, "PreviewFrame", null, Color.white, false);
            Stretch(previewBackground.rectTransform);
            SetNormalizedRect(previewPortrait.rectTransform, 0.02f, 0f, 0.98f, 0.96f);
            Stretch(previewFrame.rectTransform);
            previewFrame.transform.SetAsLastSibling();
            previewBackground.preserveAspect = false;
            previewPortrait.preserveAspect = true;
            previewFrame.preserveAspect = true;

            summaryText = CreateText(card, "BuilderSummary", string.Empty, 18f, FontStyles.Bold);
            summaryText.color = new Color(0.7f, 0.84f, 0.92f, 1f);
            SetNormalizedRect(summaryText.rectTransform, 0.04f, 0.08f, 0.40f, 0.145f);

            RectTransform selectorPanel = CreateRect(card, "AvatarSelectorPanel");
            SetNormalizedRect(selectorPanel, 0.445f, 0.16f, 0.96f, 0.82f);
            Image selectorSurface = selectorPanel.gameObject.AddComponent<Image>();
            selectorSurface.color = new Color(0.022f, 0.046f, 0.068f, 0.96f);
            selectorSurface.raycastTarget = false;
            AddTechnicalOutline(selectorSurface, new Color(0.2f, 0.38f, 0.48f, 0.8f));

            CreateSectionHeader(selectorPanel, "PortraitHeader", "ПЕРСОНАЖ", 0.94f, 0.99f);

            Button femaleTab = CreateTextButton(selectorPanel, "FemalePortraitTab", "ДЕВУШКИ 20", 15f);
            femalePortraitTabSurface = femaleTab.image;
            SetNormalizedRect(femaleTab.transform as RectTransform, 0.045f, 0.855f, 0.49f, 0.93f);
            femaleTab.onClick.AddListener(() => SetPortraitGroup(true));

            Button maleTab = CreateTextButton(selectorPanel, "MalePortraitTab", "ПАРНИ 20", 15f);
            malePortraitTabSurface = maleTab.image;
            SetNormalizedRect(maleTab.transform as RectTransform, 0.51f, 0.855f, 0.955f, 0.93f);
            maleTab.onClick.AddListener(() => SetPortraitGroup(false));

            portraitChoicePanels = CreatePortraitChoices(selectorPanel, 0.61f, 0.84f);
            CreateSectionHeader(selectorPanel, "BackgroundHeader", "ФОН", 0.51f, 0.59f);
            backgroundChoicePanels = CreateBackgroundChoices(selectorPanel, 0.29f, 0.50f);
            CreateSectionHeader(selectorPanel, "FrameHeader", "РАМКА", 0.22f, 0.28f);

            Button firstFramePage = CreateTextButton(selectorPanel, "FirstFramePage", "РАМКИ 1–10", 14f);
            firstFramePageSurface = firstFramePage.image;
            SetNormalizedRect(firstFramePage.transform as RectTransform, 0.045f, 0.155f, 0.49f, 0.215f);
            firstFramePage.onClick.AddListener(() => SetFramePage(true));

            Button secondFramePage = CreateTextButton(selectorPanel, "SecondFramePage", "РАМКИ 11–20", 14f);
            secondFramePageSurface = secondFramePage.image;
            SetNormalizedRect(secondFramePage.transform as RectTransform, 0.51f, 0.155f, 0.955f, 0.215f);
            secondFramePage.onClick.AddListener(() => SetFramePage(false));

            frameChoicePanels = CreateFrameChoices(selectorPanel, 0.01f, 0.145f);

            Button backButton = CreateTextButton(card, "AvatarBuilderBack", "НАЗАД К ПРОФИЛЮ", 20f);
            SetNormalizedRect(backButton.transform as RectTransform, 0.49f, 0.055f, 0.70f, 0.13f);
            backButton.onClick.AddListener(ShowDocumentView);

            Button saveButton = CreateTextButton(card, "AvatarBuilderSave", "СОХРАНИТЬ", 20f);
            SetNormalizedRect(saveButton.transform as RectTransform, 0.74f, 0.055f, 0.94f, 0.13f);
            saveButton.onClick.AddListener(SaveAndReturn);
            view.gameObject.SetActive(false);
            return view;
        }

        private Image[] CreatePortraitChoices(RectTransform parent, float minY, float maxY)
        {
            string[] ids = ProfileAvatarBuilderCatalog.PortraitIds;
            Image[] panels = new Image[ids.Length];
            int femaleCount = 0;
            int maleCount = 0;
            for (int i = 0; i < ids.Length; i++)
            {
                if (IsFemalePortraitId(ids[i]))
                    femaleCount++;
                else
                    maleCount++;
            }

            int femaleIndex = 0;
            int maleIndex = 0;
            for (int i = 0; i < ids.Length; i++)
            {
                int index = i;
                bool isFemale = IsFemalePortraitId(ids[i]);
                int groupIndex = isFemale ? femaleIndex++ : maleIndex++;
                int groupCount = isFemale ? femaleCount : maleCount;
                Button choice = CreateChoiceButton(
                    parent,
                    "Portrait_" + ids[i],
                    ProfileAvatarBuilderCatalog.GetPortraitLabel(ids[i]),
                    ProfileAvatarBuilderCatalog.GetPortraitSprite(ids[i]));
                SetChoiceRect(choice.transform as RectTransform, groupIndex, groupCount, minY, maxY);
                panels[i] = choice.image;
                choice.gameObject.SetActive(isFemale == showingFemalePortraits);
                choice.onClick.AddListener(() =>
                {
                    draftPortraitId = ids[index];
                    RefreshPreview();
                });
            }

            return panels;
        }

        private void SetPortraitGroup(bool showFemale)
        {
            showingFemalePortraits = showFemale;
            if (portraitChoicePanels != null)
            {
                int count = Mathf.Min(portraitChoicePanels.Length, ProfileAvatarBuilderCatalog.PortraitIds.Length);
                for (int i = 0; i < count; i++)
                {
                    if (portraitChoicePanels[i] != null)
                    {
                        portraitChoicePanels[i].gameObject.SetActive(
                            IsFemalePortraitId(ProfileAvatarBuilderCatalog.PortraitIds[i]) == showFemale);
                    }
                }
            }

            Color activeColor = new Color(0.08f, 0.48f, 0.72f, 1f);
            Color inactiveColor = new Color(0.04f, 0.19f, 0.32f, 0.98f);
            if (femalePortraitTabSurface != null)
                femalePortraitTabSurface.color = showFemale ? activeColor : inactiveColor;
            if (malePortraitTabSurface != null)
                malePortraitTabSurface.color = showFemale ? inactiveColor : activeColor;
        }

        private static bool IsFemalePortraitId(string id)
        {
            return !string.IsNullOrEmpty(id) && id.StartsWith("female_", StringComparison.Ordinal);
        }

        private Image[] CreateBackgroundChoices(RectTransform parent, float minY, float maxY)
        {
            string[] ids = ProfileAvatarBuilderCatalog.BackgroundIds;
            Image[] panels = new Image[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                int index = i;
                Button choice = CreateChoiceButton(
                    parent,
                    "Background_" + ids[i],
                    ProfileAvatarBuilderCatalog.GetBackgroundLabel(ids[i]),
                    ProfileAvatarBuilderCatalog.GetBackgroundSprite(ids[i]));
                SetChoiceRect(choice.transform as RectTransform, index, ids.Length, minY, maxY);
                panels[i] = choice.image;
                choice.onClick.AddListener(() =>
                {
                    draftBackgroundId = ids[index];
                    RefreshPreview();
                });
            }

            return panels;
        }

        private Image[] CreateFrameChoices(RectTransform parent, float minY, float maxY)
        {
            string[] ids = ProfileAvatarBuilderCatalog.FrameIds;
            Image[] panels = new Image[ids.Length];
            const int pageSize = 10;
            for (int i = 0; i < ids.Length; i++)
            {
                int index = i;
                int pageStart = (i / pageSize) * pageSize;
                int pageCount = Mathf.Min(pageSize, ids.Length - pageStart);
                Button choice = CreateChoiceButton(
                    parent,
                    "Frame_" + ids[i],
                    ProfileAvatarBuilderCatalog.GetFrameLabel(ids[i]),
                    ProfileAvatarBuilderCatalog.GetFrameSprite(ids[i]));
                SetChoiceRect(choice.transform as RectTransform, i % pageSize, pageCount, minY, maxY);
                panels[i] = choice.image;
                choice.gameObject.SetActive((i < pageSize) == showingFirstFramePage);
                choice.onClick.AddListener(() =>
                {
                    draftFrameId = ids[index];
                    RefreshPreview();
                });
            }

            return panels;
        }

        private void SetFramePage(bool showFirstPage)
        {
            showingFirstFramePage = showFirstPage;
            if (frameChoicePanels != null)
            {
                int count = Mathf.Min(frameChoicePanels.Length, ProfileAvatarBuilderCatalog.FrameIds.Length);
                for (int i = 0; i < count; i++)
                {
                    if (frameChoicePanels[i] != null)
                        frameChoicePanels[i].gameObject.SetActive((i < 10) == showFirstPage);
                }
            }

            Color activeColor = new Color(0.08f, 0.48f, 0.72f, 1f);
            Color inactiveColor = new Color(0.04f, 0.19f, 0.32f, 0.98f);
            if (firstFramePageSurface != null)
                firstFramePageSurface.color = showFirstPage ? activeColor : inactiveColor;
            if (secondFramePageSurface != null)
                secondFramePageSurface.color = showFirstPage ? inactiveColor : activeColor;
        }

        private static bool IsFirstFramePage(string id)
        {
            string[] ids = ProfileAvatarBuilderCatalog.FrameIds;
            for (int i = 0; i < ids.Length; i++)
            {
                if (string.Equals(ids[i], id, StringComparison.Ordinal))
                    return i < 10;
            }

            return true;
        }

        private void RefreshPreview()
        {
            if (previewPortrait == null)
                return;

            previewBackground.sprite = ProfileAvatarBuilderCatalog.GetBackgroundSprite(draftBackgroundId);
            previewPortrait.sprite = ProfileAvatarBuilderCatalog.GetPortraitSprite(draftPortraitId);
            previewFrame.sprite = ProfileAvatarBuilderCatalog.GetFrameSprite(draftFrameId);

            if (documentBackground != null)
                documentBackground.sprite = previewBackground.sprite;
            if (documentPortrait != null)
                documentPortrait.sprite = previewPortrait.sprite;
            if (documentFrame != null)
                documentFrame.sprite = previewFrame.sprite;

            if (summaryText != null)
            {
                summaryText.text = string.Format(
                    "{0}  •  {1}  •  {2}",
                    ProfileAvatarBuilderCatalog.GetPortraitLabel(draftPortraitId),
                    ProfileAvatarBuilderCatalog.GetBackgroundLabel(draftBackgroundId),
                    ProfileAvatarBuilderCatalog.GetFrameLabel(draftFrameId));
            }

            RefreshChoiceColors(portraitChoicePanels, ProfileAvatarBuilderCatalog.PortraitIds, draftPortraitId);
            RefreshChoiceColors(backgroundChoicePanels, ProfileAvatarBuilderCatalog.BackgroundIds, draftBackgroundId);
            RefreshChoiceColors(frameChoicePanels, ProfileAvatarBuilderCatalog.FrameIds, draftFrameId);
        }

        private void RefreshProfileData(GameCharacterProfileData profile)
        {
            if (profileNameText == null)
                return;

            if (profile == null)
            {
                profileNameText.text = "НОВЫЙ ПЕРСОНАЖ";
                profileDynastyText.text = "Игровая династия: НЕ СОСТОИТ";
                profileDetailsText.text = "Код: —  •  Уровень: 1  •  Ранг: НОВОБРАНЕЦ";
                return;
            }

            profileNameText.text = profile.Nickname;
            ApplyDynastyState(profile);
        }

        private void StartDynastySynchronization()
        {
            if (dynastyRequestInFlight)
                return;

            string session = ProfileService.GetCurrentSessionToken() ?? string.Empty;
            int generation = ++dynastySyncGeneration;
            StartCoroutine(SynchronizeDynasty(session, generation));
        }

        private IEnumerator SynchronizeDynasty(string session, int generation)
        {
            dynastyRequestInFlight = true;
            ShowDynastyLoadingState();

            yield return SynchronizeRegisteredDynasty(session, () => generation == dynastySyncGeneration);
            if (generation != dynastySyncGeneration ||
                !string.Equals(session, ProfileService.GetCurrentSessionToken() ?? string.Empty, StringComparison.Ordinal))
            {
                dynastyRequestInFlight = false;
                yield break;
            }
            dynastyState = string.Equals(session, registeredDynastyStateSession, StringComparison.Ordinal)
                ? registeredDynastyState
                : null;

            using (UnityWebRequest request = UnityWebRequest.Get(
                       BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, ImperialReputationPath)))
            {
                ProfileService.ApplySessionAuthorization(request, session);
                yield return request.SendWebRequest();
                if (generation != dynastySyncGeneration ||
                    !string.Equals(session, ProfileService.GetCurrentSessionToken() ?? string.Empty, StringComparison.Ordinal))
                {
                    dynastyRequestInFlight = false;
                    yield break;
                }
                try
                {
                    lineageReputationState = request.downloadHandler != null
                        ? JsonUtility.FromJson<LineageReputationResponse>(request.downloadHandler.text)
                        : null;
                }
                catch (Exception)
                {
                    lineageReputationState = null;
                }
            }

            dynastyRequestInFlight = false;
            RefreshProfileData(GameCharacterProfileStore.Current);
        }

        private void ShowDynastyLoadingState()
        {
            if (profileDynastyText != null)
            {
                profileDynastyText.color = new Color(0.94f, 0.82f, 0.52f, 1f);
                profileDynastyText.text = "Игровая династия: СИНХРОНИЗАЦИЯ...";
            }

            if (dynastyCrestView != null)
                dynastyCrestView.gameObject.SetActive(false);
            if (dynastyCrestInfoText != null)
                dynastyCrestInfoText.text = string.Empty;
            if (dynastyCrestEmptyText != null)
            {
                dynastyCrestEmptyText.gameObject.SetActive(true);
                dynastyCrestEmptyText.color = new Color(0.94f, 0.69f, 0.28f, 1f);
                dynastyCrestEmptyText.text = "СИНХРОНИЗАЦИЯ\nС ИМПЕРСКИМ РЕЕСТРОМ...";
            }
        }

        private void ApplyDynastyState(GameCharacterProfileData profile)
        {
            string characterDetails = string.Format(
                "Код: {0}  •  Уровень: {1}  •  Ранг: {2}  •  Роль: {3}",
                EscapeRichText(profile.GameCode),
                Mathf.Max(1, profile.Level),
                EscapeRichText(profile.Rank),
                EscapeRichText(profile.Role));
            if (lineageReputationState != null && lineageReputationState.success &&
                lineageReputationState.reputation != null)
            {
                characterDetails += "\nРепутация рода перед Империей: <b>" +
                    Mathf.Max(0, lineageReputationState.reputation.playerPoints) +
                    "</b>  •  Закрыто контрактов: " +
                    Mathf.Max(0, lineageReputationState.reputation.completedContracts);
            }

            if (dynastyState == null)
            {
                profileDynastyText.color = new Color(0.78f, 0.86f, 0.92f, 1f);
                profileDynastyText.text = "Игровая династия: СИНХРОНИЗАЦИЯ...";
                profileDetailsText.text = characterDetails;
                SetCrestEmpty("ОТКРОЙТЕ ПРОФИЛЬ, ЧТОБЫ\nСИНХРОНИЗИРОВАТЬ ДИНАСТИЮ", false);
                return;
            }

            if (!dynastyState.success)
            {
                profileDynastyText.color = new Color(1f, 0.48f, 0.38f, 1f);
                profileDynastyText.text = "Игровая династия: НЕТ СВЯЗИ С РЕЕСТРОМ";
                profileDetailsText.text = characterDetails + "\nСтатус династии: " +
                                          TranslateDynastyError(dynastyState.error);
                SetCrestEmpty("ДАННЫЕ ГЕРБА\nВРЕМЕННО НЕДОСТУПНЫ", true);
                return;
            }

            if (!dynastyState.hasDynasty || dynastyState.dynasty == null)
            {
                profileDynastyText.color = new Color(0.78f, 0.86f, 0.92f, 1f);
                profileDynastyText.text = "Игровая династия: НЕ СОСТОИТ";
                profileDetailsText.text = characterDetails +
                                          "\nДинастия: не зарегистрирована";
                SetCrestEmpty("ДИНАСТИЯ НЕ\nЗАРЕГИСТРИРОВАНА", false);
                return;
            }

            ProfileDynastyData dynasty = dynastyState.dynasty;
            string dynastyName = EscapeRichText(dynasty.name);
            string dynastyCode = EscapeRichText(dynasty.code);
            string dynastyRole = FormatDynastyRole(dynasty.memberRole);
            string founderName = EscapeRichText(string.IsNullOrWhiteSpace(dynasty.founderName)
                ? "—"
                : dynasty.founderName);

            profileDynastyText.color = new Color(0.94f, 0.82f, 0.52f, 1f);
            profileDynastyText.text = "Игровая династия: <b>" + dynastyName + "</b>";
            profileDetailsText.text = characterDetails + string.Format(
                "\nДинастия: {0}  •  Роль: {1}\nОснователь: {2}  •  Участников: {3}\nКазна: {4:N0} SOL  •  Налог: {5:0.##}%",
                dynastyCode,
                dynastyRole,
                founderName,
                Mathf.Max(0, dynasty.memberCount),
                Math.Max(0L, dynasty.treasurySolars),
                Mathf.Max(0, dynasty.taxRateBasisPoints) / 100f);

            if (dynastyCrestView != null)
            {
                dynastyCrestView.Apply(dynasty.emblem);
                dynastyCrestView.gameObject.SetActive(true);
            }
            if (dynastyCrestEmptyText != null)
                dynastyCrestEmptyText.gameObject.SetActive(false);
            if (dynastyCrestInfoText != null)
            {
                dynastyCrestInfoText.gameObject.SetActive(true);
                dynastyCrestInfoText.text = dynastyName + "\n<color=#8FA7B8>" + dynastyCode + "</color>";
            }
        }

        private void SetCrestEmpty(string message, bool error)
        {
            if (dynastyCrestView != null)
                dynastyCrestView.gameObject.SetActive(false);
            if (dynastyCrestInfoText != null)
                dynastyCrestInfoText.text = string.Empty;
            if (dynastyCrestEmptyText == null)
                return;

            dynastyCrestEmptyText.gameObject.SetActive(true);
            dynastyCrestEmptyText.color = error
                ? new Color(1f, 0.42f, 0.34f, 1f)
                : new Color(0.52f, 0.62f, 0.7f, 1f);
            dynastyCrestEmptyText.text = message;
        }

        private static ProfileDynastyResponse ParseDynastyResponse(UnityWebRequest request)
        {
            string json = request != null && request.downloadHandler != null
                ? request.downloadHandler.text
                : string.Empty;
            if (!string.IsNullOrWhiteSpace(json))
            {
                try
                {
                    ProfileDynastyResponse response = JsonUtility.FromJson<ProfileDynastyResponse>(json);
                    if (response == null)
                        throw new InvalidOperationException("Empty dynasty response");
                    if (JsonFieldIsNull(json, "dynasty"))
                        response.dynasty = null;
                    else if (response.dynasty != null)
                        response.hasDynasty = true;
                    return response;
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("[GameProfile] Dynasty response parse failed: " + exception.Message);
                }
            }

            return new ProfileDynastyResponse
            {
                success = false,
                error = request != null ? request.error : "dynasty-state-unavailable"
            };
        }

        private static string FormatDynastyRole(string role)
        {
            switch ((role ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "founder": return "ОСНОВАТЕЛЬ";
                case "heir": return "НАСЛЕДНИК";
                case "officer": return "СОВЕТНИК";
                case "commander": return "КОМАНДИР";
                case "member": return "УЧАСТНИК";
                default: return "УЧАСТНИК";
            }
        }

        private static string TranslateDynastyError(string error)
        {
            string value = (error ?? string.Empty).ToLowerInvariant();
            if (value.Contains("invalid-session"))
                return "сессия завершена";
            if (value.Contains("registered-account"))
                return "требуется постоянный аккаунт";
            return "сервис временно недоступен";
        }

        private static bool JsonFieldIsNull(string json, string field)
        {
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(field))
                return false;
            int fieldIndex = json.IndexOf("\"" + field + "\"", StringComparison.Ordinal);
            if (fieldIndex < 0)
                return false;
            int colonIndex = json.IndexOf(':', fieldIndex + field.Length + 2);
            if (colonIndex < 0)
                return false;
            int valueIndex = colonIndex + 1;
            while (valueIndex < json.Length && char.IsWhiteSpace(json[valueIndex]))
                valueIndex++;
            return valueIndex + 4 <= json.Length &&
                   string.Compare(json, valueIndex, "null", 0, 4,
                       StringComparison.OrdinalIgnoreCase) == 0;
        }

        private static string EscapeRichText(string value)
        {
            return (value ?? string.Empty).Replace("&", "&amp;").Replace("<", "&lt;")
                .Replace(">", "&gt;");
        }

        private static void RefreshChoiceColors(Image[] panels, string[] ids, string selectedId)
        {
            if (panels == null || ids == null)
                return;

            int count = Mathf.Min(panels.Length, ids.Length);
            for (int i = 0; i < count; i++)
            {
                if (panels[i] == null)
                    continue;

                panels[i].color = string.Equals(ids[i], selectedId, StringComparison.Ordinal)
                    ? new Color(0.08f, 0.48f, 0.72f, 1f)
                    : new Color(0.035f, 0.08f, 0.14f, 0.96f);
            }
        }

        private void ApplySafeArea()
        {
            if (safeAreaRect == null || Screen.width <= 0 || Screen.height <= 0)
                return;

            Rect safe = Screen.safeArea;
            safeAreaRect.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            safeAreaRect.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            safeAreaRect.offsetMin = Vector2.zero;
            safeAreaRect.offsetMax = Vector2.zero;
            lastSafeArea = safe;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);
        }

        private static void CreateSectionHeader(Transform parent, string objectName, string value, float minY, float maxY)
        {
            TextMeshProUGUI label = CreateText(parent, objectName, value, 23f, FontStyles.Bold);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.color = new Color(0.76f, 0.9f, 1f, 1f);
            SetNormalizedRect(label.rectTransform, 0.045f, minY, 0.955f, maxY);
        }

        private static Button CreateChoiceButton(Transform parent, string objectName, string labelValue, Sprite sprite)
        {
            GameObject root = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            root.transform.SetParent(parent, false);
            Image surface = root.GetComponent<Image>();
            surface.color = new Color(0.035f, 0.08f, 0.14f, 0.96f);
            surface.raycastTarget = true;

            Button button = root.GetComponent<Button>();
            button.targetGraphic = surface;
            ApplyTechnicalButton(button);
            DLWPhoneHudStyle.StationButton(button);

            Image preview = CreateImage(root.transform, "Thumbnail", sprite, Color.white, false);
            SetNormalizedRect(preview.rectTransform, 0.06f, 0.22f, 0.94f, 0.95f);
            preview.preserveAspect = true;

            TextMeshProUGUI label = CreateText(root.transform, "Label", labelValue, 16f, FontStyles.Bold);
            SetNormalizedRect(label.rectTransform, 0.03f, 0.01f, 0.97f, 0.23f);
            return button;
        }

        private static Button CreateTextButton(Transform parent, string objectName, string labelValue, float fontSize)
        {
            GameObject root = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            root.transform.SetParent(parent, false);
            Image surface = root.GetComponent<Image>();
            surface.color = new Color(0.04f, 0.19f, 0.32f, 0.98f);
            surface.raycastTarget = true;

            Button button = root.GetComponent<Button>();
            button.targetGraphic = surface;
            ApplyTechnicalButton(button);
            MahjongGame.Cosmic.DLWPhoneHudStyle.StationButton(button);

            TextMeshProUGUI label = CreateText(root.transform, "Label", labelValue, fontSize, FontStyles.Bold);
            Stretch(label.rectTransform);
            return button;
        }

        private static TextMeshProUGUI CreateText(Transform parent, string objectName, string value, float fontSize, FontStyles style)
        {
            GameObject root = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            root.transform.SetParent(parent, false);
            TextMeshProUGUI text = root.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = fontSize;
            text.fontSizeMax = fontSize;
            text.fontSizeMin = Mathf.Max(12f, fontSize * 0.58f);
            text.enableAutoSizing = true;
            text.fontStyle = style;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Truncate;
            text.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(text);
            if (objectName == "ProfileDetails" || objectName == "ProfileDynasty" || objectName == "ProfileLineage" ||
                objectName == "ProfileName" || objectName == "DataHeader" || objectName == "CrestDynastyInfo")
            {
                text.enableAutoSizing = false;
                text.fontSize = Mathf.Max(32f, fontSize);
                text.textWrappingMode = TextWrappingModes.Normal;
                if (objectName == "ProfileDetails" || objectName == "ProfileDynasty" || objectName == "ProfileLineage")
                    MahjongGame.Cosmic.DLWPhoneHudStyle.ReadingText(text);
            }
            return text;
        }

        private static Image CreateImage(Transform parent, string objectName, Sprite sprite, Color color, bool raycastTarget)
        {
            GameObject root = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            root.transform.SetParent(parent, false);
            Image image = root.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = raycastTarget;
            return image;
        }

        private static void ApplyTechnicalButton(Button button)
        {
            if (button == null)
                return;

            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.82f, 0.94f, 1f, 1f);
            colors.pressedColor = new Color(0.55f, 0.72f, 0.82f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(0.32f, 0.36f, 0.4f, 0.55f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
        }

        private static void AddTechnicalOutline(Image image, Color color)
        {
            if (image == null)
                return;

            Outline outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            outline.useGraphicAlpha = true;
            MahjongGame.Cosmic.DLWPhoneHudStyle.GlassPanel(image, 34f);
        }

        private static RectTransform CreateRect(Transform parent, string objectName)
        {
            GameObject root = new GameObject(objectName, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            return root.transform as RectTransform;
        }

        private static void SetChoiceRect(RectTransform rect, int index, int count, float minY, float maxY)
        {
            int columns = Mathf.Min(10, Mathf.Max(1, count));
            int rows = Mathf.Max(1, Mathf.CeilToInt(count / (float)columns));
            int column = index % columns;
            int row = index / columns;
            float horizontalGap = 0.008f;
            float verticalGap = rows > 1 ? 0.018f : 0f;
            float width = (0.91f - horizontalGap * (columns - 1)) / columns;
            float height = (maxY - minY - verticalGap * (rows - 1)) / rows;
            float cellMinX = 0.045f + column * (width + horizontalGap);
            float cellMaxY = maxY - row * (height + verticalGap);
            SetNormalizedRect(rect, cellMinX, cellMaxY - height, cellMinX + width, cellMaxY);
        }

        private static void SetNormalizedRect(RectTransform rect, float minX, float minY, float maxX, float maxY)
        {
            if (rect == null)
                return;

            rect.anchorMin = new Vector2(minX, minY);
            rect.anchorMax = new Vector2(maxX, maxY);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rect)
        {
            if (rect == null)
                return;

            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
