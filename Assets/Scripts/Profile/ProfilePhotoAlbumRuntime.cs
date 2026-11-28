using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using MahjongGame.Cosmic;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame
{
    [DisallowMultipleComponent]
    public sealed class ProfilePhotoAlbumRuntime : MonoBehaviour
    {
        private const string StatePath = "/profile/photos";
        private const string UploadPath = "/profile/photos/upload";
        private const string SelectPath = "/profile/photos/select";
        private const string DeletePath = "/profile/photos/delete";
        private const string BuySlotPath = "/profile/photos/buy-slot";
        private const int MaxPhotoBytes = 1024 * 1024;
        private const int MaxAvatarBytes = 128 * 1024;
        private const int MaxPhotoSide = 1280;
        private const int AvatarSide = 256;
        private const int DecodeSide = 2048;
        private const int MaxPickerFileBytes = 24 * 1024 * 1024;
        private const int MaxSafeSourceSide = 4096;
        private const long MaxSafeSourcePixels = 20L * 1024L * 1024L;

        [Serializable]
        private sealed class PhotoRecord
        {
            public string photoId;
            public string createdAt;
            public bool selected;
        }

        [Serializable]
        private sealed class AlbumState
        {
            public bool success;
            public string error;
            public int capacity = 3;
            public int freeSlots;
            public int additionalSlotPrice = 10;
            public bool canBuySlot;
            public PhotoRecord[] photos;
            public string selectedPhotoId;
            public int amethystBalance;
            public bool replayed;
        }

        [Serializable]
        private sealed class ErrorResponse
        {
            public bool success;
            public string error;
        }

        [Serializable]
        private class TokenRequest { public string token; }

        [Serializable]
        private sealed class PhotoRequest : TokenRequest { public string photoId; }

        [Serializable]
        private sealed class UploadRequest : TokenRequest
        {
            public string photoBase64;
            public string avatarBase64;
        }

        [Serializable]
        private sealed class BuySlotRequest : TokenRequest { public string transactionId; }

        private static ProfilePhotoAlbumRuntime instance;
        private static Sprite selectedAvatarSprite;
        private static string selectedAvatarPhotoId = string.Empty;
        private static string selectedAvatarScope = string.Empty;

        public static event Action Changed;

        private readonly Dictionary<string, Sprite> thumbnails = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private readonly Dictionary<string, Texture2D> thumbnailTextures = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
        private AlbumState state;
        private string session = string.Empty;
        private string profileScope = string.Empty;
        private int generation;
        private bool requestInFlight;
        private float nextSessionCheckAt;

        private RectTransform overlay;
        private RectTransform window;
        private TMP_Text titleText;
        private TMP_Text statusText;
        private Button closeButton;
        private Button builtInButton;
        private Button addButton;
        private Button refreshButton;
        private bool tabletPage;
        private bool sector34Fullscreen;
        private Transform sector34Owner;
        private GameLanguage builtLanguage;
        private Coroutine albumTransition;
        private bool albumTransitioning;
        private CanvasGroup profilePageGroup;
        private float profilePageAlpha;
        private bool profilePageInteractable, profilePageRaycasts;
        private TMP_Text albumSummary;
        private readonly List<Image> slotGlyphs = new List<Image>();
        private readonly List<Button> slotButtons = new List<Button>();
        private readonly List<Image> slotImages = new List<Image>();
        private readonly List<TMP_Text> slotLabels = new List<TMP_Text>();

        private RectTransform previewPanel;
        private RawImage previewImage;
        private TMP_Text previewStatus;
        private Button previewSelectButton;
        private Button previewDeleteButton;
        private Button previewBackButton;
        private Button previewCloseButton;
        private string previewPhotoId = string.Empty;
        private Texture2D previewTexture;

        private RectTransform cropPanel;
        private RawImage cropImage;
        private ProfilePhotoCropGesture cropGesture;
        private TMP_Text cropStatus;
        private Button cropConfirmButton;
        private Button cropCancelButton;
        private Button cropBackButton;
        private Button cropCloseButton;
        private Texture2D cropSource;

        private RectTransform confirmationPanel;
        private TMP_Text confirmationText;
        private Button confirmationAcceptButton;
        private Button confirmationCancelButton;
        private Action confirmationAction;

        private readonly object pickerLock = new object();
        private string pendingPickedPath;
        private string pendingPickerError;
        private bool pendingPickerCancelled;
        private int pendingPickerGeneration;
        private string pendingPickerSession;
        private int cropGeneration;
        private string cropSession;

        public static ProfilePhotoAlbumRuntime Ensure()
        {
            if (instance != null)
            {
                instance.EnsureSession();
                return instance;
            }

            instance = FindAnyObjectByType<ProfilePhotoAlbumRuntime>(FindObjectsInactive.Include);
            if (instance == null)
            {
                GameObject host = new GameObject("ProfilePhotoAlbumRuntime");
                DontDestroyOnLoad(host);
                instance = host.AddComponent<ProfilePhotoAlbumRuntime>();
            }
            instance.EnsureSession();
            return instance;
        }

        public static Sprite GetSelectedAvatarSprite(PlayerProfile profile)
        {
            Ensure();
            if (profile == null || selectedAvatarSprite == null ||
                !string.Equals(instance.state?.selectedPhotoId, selectedAvatarPhotoId, StringComparison.Ordinal) ||
                !string.Equals(CurrentScope(profile), selectedAvatarScope, StringComparison.Ordinal))
                return null;
            return selectedAvatarSprite;
        }

        public static void Open(RectTransform parent, RectTransform profilePage = null, bool onTablet = false)
        {
            ProfilePhotoAlbumRuntime runtime = Ensure();
            runtime.OpenInternal(parent, profilePage, onTablet);
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Update()
        {
            if (sector34Fullscreen && overlay != null && overlay.gameObject.activeSelf && sector34Owner == null)
                SetOverlayVisible(false);
            if (Time.unscaledTime >= nextSessionCheckAt)
            {
                nextSessionCheckAt = Time.unscaledTime + 1f;
                EnsureSession();
            }

            string path = null;
            string error = null;
            bool cancelled = false;
            int pickedGeneration = 0;
            string pickedSession = null;
            lock (pickerLock)
            {
                if (!string.IsNullOrWhiteSpace(pendingPickedPath) || !string.IsNullOrWhiteSpace(pendingPickerError) || pendingPickerCancelled)
                {
                    path = pendingPickedPath;
                    error = pendingPickerError;
                    cancelled = pendingPickerCancelled;
                    pickedGeneration = pendingPickerGeneration;
                    pickedSession = pendingPickerSession;
                    pendingPickedPath = null;
                    pendingPickerError = null;
                    pendingPickerCancelled = false;
                    pendingPickerGeneration = 0;
                    pendingPickerSession = null;
                }
            }

            if (!string.IsNullOrWhiteSpace(path))
            {
                bool temporaryAndroidFile = Application.platform == RuntimePlatform.Android;
                if (IsCurrent(pickedGeneration, pickedSession))
                    BeginCrop(path, temporaryAndroidFile, pickedGeneration, pickedSession);
                else if (temporaryAndroidFile)
                    TryDeleteFile(path);
            }
            else if (!string.IsNullOrWhiteSpace(error) && IsCurrent(pickedGeneration, pickedSession))
            {
                Debug.LogWarning("Profile photo picker failed: " + error);
                SetStatus(T("Не удалось открыть фотографию.", "Could not open the photo.", "Fotoğraf açılamadı.", "Foto konnte nicht geöffnet werden."), true);
            }
            else if (cancelled && IsCurrent(pickedGeneration, pickedSession))
                SetStatus(string.Empty, false);

            if (overlay != null && overlay.gameObject.activeSelf && BackPressed())
            {
                if (confirmationPanel != null && confirmationPanel.gameObject.activeSelf)
                    HideConfirmation();
                else if (cropPanel != null && cropPanel.gameObject.activeSelf)
                    HideCrop(true);
                else if (previewPanel != null && previewPanel.gameObject.activeSelf)
                    HidePreview();
                else
                    CloseAlbum();
            }
        }

        private void OnDestroy()
        {
            RestoreProfilePage();
            if (overlay != null)
                Destroy(overlay.gameObject);
            if (instance == this)
                instance = null;
            ReleaseAllRuntimeImages();
        }

        private void EnsureSession()
        {
            string currentSession = ProfileService.GetCurrentSessionToken() ?? string.Empty;
            PlayerProfile profile = ProfileRuntimeBootstrap.TryGetProfile();
            string currentScope = CurrentScope(profile);
            if (string.Equals(currentSession, session, StringComparison.Ordinal) &&
                string.Equals(currentScope, profileScope, StringComparison.Ordinal))
                return;

            generation++;
            StopAllCoroutines();
            requestInFlight = false;
            session = currentSession;
            profileScope = currentScope;
            state = null;
            ReleaseAllRuntimeImages();
            HideConfirmation();
            lock (pickerLock)
            {
                if (!string.IsNullOrWhiteSpace(pendingPickedPath))
                    TryDeleteFile(pendingPickedPath);
                pendingPickedPath = null;
                pendingPickerError = null;
                pendingPickerCancelled = false;
                pendingPickerGeneration = 0;
                pendingPickerSession = null;
            }
            SetOverlayVisible(false);
            TryLoadSelectedThumbnailFromCache(profile);
            Changed?.Invoke();

            if (!string.IsNullOrWhiteSpace(session))
                StartCoroutine(LoadState(generation, session));
        }

        private static string CurrentScope(PlayerProfile profile)
        {
            if (profile == null)
                return string.Empty;
            if (!string.IsNullOrWhiteSpace(profile.PublicPlayerId))
                return SafePathSegment(profile.PublicPlayerId);
            return SafePathSegment(profile.Id);
        }

        private static bool BackPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return UnityEngine.InputSystem.Keyboard.current != null &&
                UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Escape);
#else
            return false;
#endif
        }

        private void RestoreProfilePage()
        {
            if (profilePageGroup == null) return;
            profilePageGroup.alpha = profilePageAlpha;
            profilePageGroup.interactable = profilePageInteractable;
            profilePageGroup.blocksRaycasts = profilePageRaycasts;
            profilePageGroup = null;
        }

        private void OpenInternal(RectTransform parent, RectTransform profilePage, bool onTablet)
        {
            EnsureSession();
            if (parent == null)
                return;
            if (albumTransition != null)
            {
                StopCoroutine(albumTransition);
                albumTransition = null;
                albumTransitioning = false;
            }
            RestoreProfilePage();
            bool useSector34 = parent.gameObject.scene.name == "DLW_ShadowsQuarter";
            sector34Owner = useSector34 ? parent : null;
            RectTransform presentationRoot = parent;
            if (useSector34)
            {
                Canvas ownerCanvas = parent.GetComponentInParent<Canvas>();
                if (ownerCanvas != null && ownerCanvas.rootCanvas != null)
                    presentationRoot = ownerCanvas.rootCanvas.transform as RectTransform ?? parent;
            }
            BuildUi(presentationRoot, onTablet, useSector34);
            if (useSector34)
                PromoteSector34Overlay();
            if (onTablet) DLWAccountMenuStyle.FitDisplay(overlay);
            if (profilePage != null)
            {
                profilePageGroup = profilePage.GetComponent<CanvasGroup>();
                if (profilePageGroup == null) profilePageGroup = profilePage.gameObject.AddComponent<CanvasGroup>();
                profilePageAlpha = profilePageGroup.alpha;
                profilePageInteractable = profilePageGroup.interactable;
                profilePageRaycasts = profilePageGroup.blocksRaycasts;
                profilePageGroup.alpha = 0f;
                profilePageGroup.interactable = profilePageGroup.blocksRaycasts = false;
            }
            SetOverlayVisible(true);
            overlay.SetAsLastSibling();
            HidePreview();
            HideCrop(true);
            HideConfirmation();
            RefreshUi();
            if (tabletPage)
                albumTransition = StartCoroutine(AnimateAlbumPage(true));
            if (!requestInFlight && !string.IsNullOrWhiteSpace(session))
                StartCoroutine(LoadState(generation, session));
        }

        private IEnumerator LoadState(int expectedGeneration, string expectedSession)
        {
            requestInFlight = true;
            SetStatus(T("Загрузка фотоальбома…", "Loading photo album…", "Fotoğraf albümü yükleniyor…", "Fotoalbum wird geladen…"), false);
            using UnityWebRequest request = UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, StatePath));
            ProfileService.ApplySessionAuthorization(request, expectedSession);
            request.timeout = 15;
            yield return request.SendWebRequest();
            if (!IsCurrent(expectedGeneration, expectedSession))
                yield break;
            requestInFlight = false;
            if (BackendEndpoints.RequestFailed(request))
            {
                SetStatus(ResolveError(ParseError(request)), true);
                yield break;
            }
            AlbumState loaded = ParseState(request.downloadHandler != null ? request.downloadHandler.text : string.Empty);
            if (loaded == null || !loaded.success)
            {
                SetStatus(ResolveError(loaded != null ? loaded.error : "photo.invalid_response"), true);
                yield break;
            }
            ApplyState(loaded, expectedGeneration, expectedSession);
        }

        private void ApplyState(AlbumState loaded, int expectedGeneration, string expectedSession)
        {
            if (!IsCurrent(expectedGeneration, expectedSession))
                return;
            loaded.photos ??= Array.Empty<PhotoRecord>();
            loaded.capacity = Mathf.Clamp(loaded.capacity <= 0 ? 3 : loaded.capacity, 3, 4);
            loaded.freeSlots = Mathf.Clamp(loaded.freeSlots, 0, loaded.capacity);
            state = loaded;
            PlayerProfile profile = ProfileRuntimeBootstrap.TryGetProfile();
            if (profile != null)
            {
                profile.CustomAvatarPhotoId = loaded.selectedPhotoId ?? string.Empty;
                ProfileService.I?.Save();
            }
            SetStatus(string.Empty, false);
            RefreshUi();
            if (string.IsNullOrWhiteSpace(loaded.selectedPhotoId))
            {
                ClearSelectedAvatar();
                Changed?.Invoke();
            }
            else
            {
                StartCoroutine(LoadPhotoImage(loaded.selectedPhotoId, true, expectedGeneration, expectedSession, null));
            }
            for (int i = 0; i < loaded.photos.Length; i++)
            {
                string id = loaded.photos[i]?.photoId;
                if (!string.IsNullOrWhiteSpace(id) &&
                    !string.Equals(id, loaded.selectedPhotoId, StringComparison.Ordinal) &&
                    !thumbnails.ContainsKey(id))
                    StartCoroutine(LoadPhotoImage(id, true, expectedGeneration, expectedSession, null));
            }
            CurrencyService.I?.SetOzAmetist(Mathf.Max(0, loaded.amethystBalance));
        }

        private bool IsCurrent(int expectedGeneration, string expectedSession)
        {
            return expectedGeneration == generation &&
                   string.Equals(expectedSession, session, StringComparison.Ordinal) &&
                   string.Equals(expectedSession, ProfileService.GetCurrentSessionToken() ?? string.Empty, StringComparison.Ordinal);
        }

        private void BuildUi(RectTransform parent, bool onTablet, bool useSector34)
        {
            bool fullPage = onTablet || useSector34;
            if (overlay != null && overlay.parent == parent && tabletPage == fullPage && sector34Fullscreen == useSector34)
            {
                // An open editor is preserved. A closed cached page can rebuild even while its
                // background state request is completing; the request/session generation is unchanged.
                if (builtLanguage == CurrentLanguage() || overlay.gameObject.activeSelf)
                    return;
            }
            if (overlay != null)
                Destroy(overlay.gameObject);

            slotButtons.Clear(); slotImages.Clear(); slotLabels.Clear(); slotGlyphs.Clear();
            tabletPage = fullPage;
            sector34Fullscreen = useSector34;
            builtLanguage = CurrentLanguage();
            Image blocker = CreateImage(parent, "ProfilePhotoAlbumOverlay", useSector34
                ? new Color(.125f, .153f, .161f, 1f)
                : onTablet ? Color.clear : new Color(0f, 0.01f, 0.025f, 0.97f));
            overlay = blocker.rectTransform;
            Stretch(overlay);
            if (useSector34 && overlay.GetComponent<DLWSector34InformationFullscreen>() == null)
                overlay.gameObject.AddComponent<DLWSector34InformationFullscreen>();
            if (onTablet) DLWAccountMenuStyle.FitDisplay(overlay);
            blocker.raycastTarget = true;
            DLWGameplayModalGuard.Attach(overlay.gameObject);

            Image panel = CreateImage(overlay, "ProfilePhotoAlbumWindow", useSector34
                ? new Color(.125f, .153f, .161f, 1f) : new Color(0.025f, 0.045f, 0.065f, 1f));
            window = panel.rectTransform;
            if (fullPage)
            {
                Stretch(window);
                if (useSector34) ApplySector34Surface(panel);
                else DLWAccountMenuStyle.Surface(panel);
            }
            else
            {
                SetAnchors(window, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f));
                DLWPhoneHudStyle.GlassPanel(panel, 30f);
                ClipRoundedSurface(panel);
            }

            titleText = CreateText(window, "Title", GameLocalization.Text("profile.photos.title"), 38f, FontStyles.Bold, TextAlignmentOptions.Left);
            titleText.color = new Color(1f,.83f,.53f);
            SetAnchors(titleText.rectTransform, new Vector2(0.055f, 0.865f), new Vector2(0.79f, 0.97f));
            if (fullPage)
            {
                if (!useSector34) AlbumHeaderLogo(window);
                SetAnchors(titleText.rectTransform, useSector34 ? new Vector2(.055f,.89f) : new Vector2(.16f,.92f),
                    useSector34 ? new Vector2(.84f,.975f) : new Vector2(.85f,.985f));
                if (useSector34) ConfigureSector34Text(titleText, 48f);
            }
            albumSummary = CreateText(window, "AlbumSummary", string.Empty, 26f, FontStyles.Normal, TextAlignmentOptions.Left);
            SetAnchors(albumSummary.rectTransform, new Vector2(.055f,.765f), new Vector2(.92f,.85f));
            if (fullPage) SetAnchors(albumSummary.rectTransform, useSector34 ? new Vector2(.055f,.81f) : new Vector2(.16f,.865f),
                useSector34 ? new Vector2(.88f,.85f) : new Vector2(.89f,.91f));
            if (useSector34) ConfigureSector34Text(albumSummary, 32f);
            statusText = useSector34
                ? CreateScrollableText(window, "Status", string.Empty, 32f, new Vector2(.055f,.155f), new Vector2(.945f,.245f), TextAlignmentOptions.Center)
                : CreateText(window, "Status", string.Empty, 24f, FontStyles.Normal, TextAlignmentOptions.Center);
            statusText.color = new Color(0.72f, 0.84f, 0.94f, 1f);
            if (!useSector34) SetAnchors(statusText.rectTransform, new Vector2(0.055f, 0.175f), new Vector2(0.94f, 0.25f));

            closeButton = CreateButton(window, "Close", string.Empty, CloseAlbum);
            SetAnchors(closeButton.image.rectTransform, new Vector2(0.91f, 0.875f), new Vector2(0.975f, 0.965f));
            DLWPhoneHudStyle.Icon(closeButton.image.rectTransform, "close", new Color(1f,.78f,.43f), 38f, 0f, "CloseGlyph");
            if (fullPage) SetAnchors(closeButton.image.rectTransform, useSector34 ? new Vector2(.91f,.885f) : new Vector2(.922f,.88f),
                useSector34 ? new Vector2(.975f,.975f) : new Vector2(.975f,.965f));
            if (useSector34) ApplySector34Button(closeButton);

            builtInButton = CreateButton(window, "UseBuiltInAvatar", T("ВСТРОЕННЫЙ АВАТАР", "BUILT-IN AVATAR", "HAZIR AVATAR", "STANDARDAVATAR"), SelectBuiltInAvatar);
            SetAnchors(builtInButton.image.rectTransform, new Vector2(0.055f, 0.035f), new Vector2(0.355f, 0.145f));
            addButton = CreateButton(window, "AddPhoto", T("+ ДОБАВИТЬ ФОТО", "+ ADD PHOTO", "+ FOTOĞRAF EKLE", "+ FOTO HINZUFÜGEN"), BeginPick);
            SetAnchors(addButton.image.rectTransform, new Vector2(0.385f, 0.035f), new Vector2(0.685f, 0.145f));
            refreshButton = CreateButton(window, "Refresh", T("ОБНОВИТЬ", "REFRESH", "YENİLE", "AKTUALISIEREN"), RefreshFromServer);
            SetAnchors(refreshButton.image.rectTransform, new Vector2(0.715f, 0.035f), new Vector2(0.94f, 0.145f));
            addButton.GetComponentInChildren<TMP_Text>().color = new Color(1f,.80f,.40f);
            if (useSector34)
            {
                ApplySector34Button(builtInButton);
                ApplySector34Button(addButton);
                ApplySector34Button(refreshButton);
            }

            for (int i = 0; i < 4; i++)
            {
                int captured = i;
                var mount = new GameObject("PhotoMount" + (i+1), typeof(RectTransform)).GetComponent<RectTransform>();
                mount.SetParent(window, false);
                float left = .055f + i * .23f;
                SetAnchors(mount, new Vector2(left,.27f), new Vector2(left+.205f,.745f));
                Image surface = CreateImage(mount, "PhotoSlot" + (i+1), new Color(.035f,.075f,.10f,.96f));
                Stretch(surface.rectTransform);
                var square = surface.gameObject.AddComponent<AspectRatioFitter>();
                square.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                square.aspectRatio = 1f;
                Button slot = surface.gameObject.AddComponent<Button>();
                slot.targetGraphic = surface;
                slot.onClick.AddListener(() => OnSlotPressed(captured));
                if (useSector34) ApplySector34Surface(surface);
                else if (onTablet) DLWAccountMenuStyle.Surface(surface,"card-shell");
                else
                {
                    DLWPhoneHudStyle.GlassPanel(surface, 18f);
                    ClipRoundedSurface(slot.image);
                }
                Image thumb = CreateImage(slot.image.rectTransform, "Thumbnail", Color.white);
                SetAnchors(thumb.rectTransform, new Vector2(.06f,useSector34 ? .39f : .24f), new Vector2(.94f,.97f));
                thumb.preserveAspect = true;
                thumb.raycastTarget = false;
                Image glyph = DLWPhoneHudStyle.Icon(surface.rectTransform, i == 3 ? "locked" : "photo-add",
                    i == 3 ? new Color(1f,.78f,.40f) : new Color(.40f,.83f,1f), 62f, 0f, "SlotGlyph");
                SetAnchors(glyph.rectTransform, new Vector2(.34f,.43f), new Vector2(.66f,.75f));
                TMP_Text label = CreateText(slot.image.rectTransform, "Label", string.Empty, 27f, FontStyles.Bold, TextAlignmentOptions.Center);
                SetAnchors(label.rectTransform, new Vector2(.06f,useSector34 ? .025f : .045f), new Vector2(.94f,useSector34 ? .36f : .31f));
                if (useSector34) ConfigureSector34Text(label, 32f);
                slotGlyphs.Add(glyph);
                slotButtons.Add(slot);
                slotImages.Add(thumb);
                slotLabels.Add(label);
            }

            BuildPreview();
            BuildCrop();
            BuildConfirmation();
            if (onTablet) ApplyAlbumMenuStyle();
            if (useSector34)
            {
                ApplySector34AlbumStyle();
                DLWMenuScreenHeader.Attach(window, titleText, closeButton, null, refreshButton);
            }
            overlay.gameObject.SetActive(false);
        }

        private void ApplyAlbumMenuStyle()
        {
            foreach (TMP_Text text in overlay.GetComponentsInChildren<TMP_Text>(true))
                DLWAccountMenuStyle.Text(text,Mathf.Min(26f,text.fontSize),new Color(.84f,.89f,.85f));
            DLWAccountMenuStyle.Text(titleText,34f);
            DLWAccountMenuStyle.Text(albumSummary,21f,new Color(.64f,.73f,.69f));
            DLWAccountMenuStyle.Text(statusText,18f);
            foreach (Button button in overlay.GetComponentsInChildren<Button>(true))
            {
                if (slotButtons.Contains(button)) continue;
                DLWAccountMenuStyle.Surface(button.image,"row-shell");
            }
            if (previewDeleteButton != null)
                previewDeleteButton.GetComponentInChildren<TMP_Text>(true).color = new Color(.79f,.57f,.45f);
            if (addButton != null)
                addButton.GetComponentInChildren<TMP_Text>(true).color = new Color(.84f,.74f,.53f);
        }

        private static void AlbumHeaderLogo(RectTransform parent)
        {
            Image logo = DLWAccountMenuStyle.HeaderLogo(parent);
            if (logo != null)
                SetAnchors(logo.rectTransform, new Vector2(.035f,.88f), new Vector2(.135f,.97f));
        }

        private void BuildPreview()
        {
            Image panel = CreateImage(overlay, "PhotoPreview", sector34Fullscreen
                ? new Color(.125f, .153f, .161f, 1f) : new Color(0f, 0.01f, 0.025f, 0.985f));
            previewPanel = panel.rectTransform;
            Stretch(previewPanel);
            if (sector34Fullscreen) ApplySector34Surface(panel);
            else if (tabletPage) { DLWAccountMenuStyle.Surface(panel); AlbumHeaderLogo(previewPanel); }
            TMP_Text heading = null;
            if (sector34Fullscreen)
            {
                heading = CreateText(previewPanel, "PreviewTitle", T("ПРОСМОТР ФОТО", "PHOTO PREVIEW", "FOTOĞRAF ÖNİZLEME", "FOTOVORSCHAU"), 44f, FontStyles.Bold, TextAlignmentOptions.Left);
                SetAnchors(heading.rectTransform, new Vector2(.055f,.89f), new Vector2(.84f,.975f));
                ConfigureSector34Text(heading, 44f);
            }
            previewImage = CreateRawImage(previewPanel, "FullPhoto", Color.white);
            SquarePhotoArea(previewPanel, previewImage.rectTransform, new Vector2(.08f,.16f), new Vector2(.66f,tabletPage ? .82f : .88f));
            previewImage.enabled = false;
            previewImage.uvRect = new Rect(0f, 0f, 1f, 1f);
            previewStatus = sector34Fullscreen
                ? CreateScrollableText(previewPanel, "PreviewStatus", string.Empty, 32f, new Vector2(.70f,.65f), new Vector2(.95f,.84f), TextAlignmentOptions.Center)
                : CreateText(previewPanel, "PreviewStatus", string.Empty, 22f, FontStyles.Bold, TextAlignmentOptions.Center);
            if (!sector34Fullscreen) SetAnchors(previewStatus.rectTransform, new Vector2(0.70f, 0.65f), new Vector2(0.95f, 0.84f));
            previewSelectButton = CreateButton(previewPanel, "SelectPhoto", T("СДЕЛАТЬ АВАТАРОМ", "USE AS AVATAR", "AVATAR YAP", "ALS AVATAR"), SelectPreviewPhoto);
            SetAnchors(previewSelectButton.image.rectTransform, new Vector2(0.72f, 0.48f), new Vector2(0.94f, 0.59f));
            previewDeleteButton = CreateButton(previewPanel, "DeletePhoto", T("УДАЛИТЬ", "DELETE", "SİL", "LÖSCHEN"), ConfirmDeletePreview);
            SetAnchors(previewDeleteButton.image.rectTransform, new Vector2(0.72f, 0.33f), new Vector2(0.94f, 0.44f));
            previewBackButton = CreateButton(previewPanel, "BackToAlbum", T("НАЗАД", "BACK", "GERİ", "ZURÜCK"), HidePreview);
            SetAnchors(previewBackButton.image.rectTransform, new Vector2(0.72f, 0.18f), new Vector2(0.94f, 0.29f));
            if (sector34Fullscreen)
            {
                previewCloseButton = CreateButton(previewPanel, "ClosePreviewAlbum", string.Empty, CloseAlbum);
                SetAnchors(previewCloseButton.image.rectTransform, new Vector2(.91f,.885f), new Vector2(.975f,.975f));
                ApplySector34Button(previewSelectButton);
                ApplySector34Button(previewDeleteButton);
                ApplySector34Button(previewBackButton);
                ApplySector34Button(previewCloseButton);
                // This view returns to the album rather than closing it, so it occupies
                // the shared header's back slot; the distinct close uses CloseAlbum.
                previewCloseButton.gameObject.SetActive(false);
            }
            previewPanel.gameObject.SetActive(false);
        }

        private void BuildCrop()
        {
            Image panel = CreateImage(overlay, "PhotoCrop", sector34Fullscreen
                ? new Color(.125f, .153f, .161f, 1f) : new Color(0f, 0.01f, 0.025f, 0.99f));
            cropPanel = panel.rectTransform;
            Stretch(cropPanel);
            if (sector34Fullscreen) ApplySector34Surface(panel);
            else if (tabletPage) { DLWAccountMenuStyle.Surface(panel); AlbumHeaderLogo(cropPanel); }
            TMP_Text heading = CreateText(cropPanel, "CropTitle", T("ВЫБЕРИТЕ КВАДРАТ", "CHOOSE SQUARE CROP", "KARE ALANI SEÇ", "QUADRAT WÄHLEN"), 34f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(heading.rectTransform, new Vector2(0.20f, 0.90f), new Vector2(0.80f, 0.98f));
            cropImage = CreateRawImage(cropPanel, "CropImage", Color.white);
            SquarePhotoArea(cropPanel, cropImage.rectTransform, new Vector2(.24f,.19f), new Vector2(.76f,sector34Fullscreen ? .85f : .87f));
            cropGesture = cropImage.gameObject.AddComponent<ProfilePhotoCropGesture>();
            Button zoomOut = CreateButton(cropPanel, "ZoomOut", "−", () => cropGesture.AdjustZoom(0.9f));
            SetAnchors(zoomOut.image.rectTransform, new Vector2(0.08f, 0.43f), new Vector2(0.16f, 0.55f));
            Button zoomIn = CreateButton(cropPanel, "ZoomIn", "+", () => cropGesture.AdjustZoom(1.12f));
            SetAnchors(zoomIn.image.rectTransform, new Vector2(0.84f, 0.43f), new Vector2(0.92f, 0.55f));
            cropConfirmButton = CreateButton(cropPanel, "ConfirmCrop", T("СОХРАНИТЬ КВАДРАТ", "SAVE SQUARE", "KAREYİ KAYDET", "QUADRAT SPEICHERN"), ConfirmCrop);
            SetAnchors(cropConfirmButton.image.rectTransform, new Vector2(0.58f, 0.035f), new Vector2(0.84f, 0.125f));
            cropCancelButton = CreateButton(cropPanel, "CancelCrop", T("ОТМЕНА", "CANCEL", "İPTAL", "ABBRECHEN"), () => HideCrop(true));
            SetAnchors(cropCancelButton.image.rectTransform, new Vector2(0.16f, 0.035f), new Vector2(0.42f, 0.125f));
            string cropHint = T("Перетаскивайте фото и используйте +/− для масштаба.", "Drag the photo and use +/− to zoom.", "Fotoğrafı sürükleyin, yakınlaştırmak için +/− kullanın.", "Foto ziehen und mit +/− zoomen.");
            cropStatus = sector34Fullscreen
                ? CreateScrollableText(cropPanel, "CropStatus", cropHint, 32f, new Vector2(.19f,.115f), new Vector2(.81f,.20f), TextAlignmentOptions.Center)
                : CreateText(cropPanel, "CropStatus", cropHint, 19f, FontStyles.Normal, TextAlignmentOptions.Center);
            if (!sector34Fullscreen) SetAnchors(cropStatus.rectTransform, new Vector2(0.19f, 0.125f), new Vector2(0.81f, 0.185f));
            if (sector34Fullscreen)
            {
                cropBackButton = CreateButton(cropPanel, "BackFromCrop", string.Empty, () => HideCrop(true));
                SetAnchors(cropBackButton.image.rectTransform, new Vector2(.025f,.885f), new Vector2(.09f,.975f));
                cropCloseButton = CreateButton(cropPanel, "CloseCropAlbum", string.Empty, CloseAlbum);
                SetAnchors(cropCloseButton.image.rectTransform, new Vector2(.91f,.885f), new Vector2(.975f,.975f));
                ConfigureSector34Text(heading, 44f);
                ConfigureSector34Text(cropStatus, 32f);
                ApplySector34Button(zoomOut);
                ApplySector34Button(zoomIn);
                ApplySector34Button(cropConfirmButton);
                ApplySector34Button(cropCancelButton);
                ApplySector34Button(cropBackButton);
                ApplySector34Button(cropCloseButton);
                cropCloseButton.gameObject.SetActive(false);
                cropBackButton.gameObject.SetActive(false);
            }
            cropPanel.gameObject.SetActive(false);
        }

        private void BuildConfirmation()
        {
            Image blocker = CreateImage(overlay, "AlbumConfirmation", sector34Fullscreen
                ? new Color(.125f, .153f, .161f, 1f) : new Color(0f, 0f, 0f, 0.92f));
            confirmationPanel = blocker.rectTransform;
            Stretch(confirmationPanel);
            Image card = CreateImage(confirmationPanel, "ConfirmationCard", sector34Fullscreen
                ? new Color(.09f, .115f, .12f, 1f) : new Color(0.03f, 0.06f, 0.09f, 1f));
            SetAnchors(card.rectTransform, sector34Fullscreen ? Vector2.zero : new Vector2(0.25f, 0.28f),
                sector34Fullscreen ? Vector2.one : new Vector2(0.75f, 0.72f));
            if (sector34Fullscreen) { card.color = Color.clear; card.raycastTarget = false; }
            else if (tabletPage) DLWAccountMenuStyle.Surface(card,"card-shell");
            else DLWPhoneHudStyle.GlassPanel(card, 24f);
            confirmationText = sector34Fullscreen
                ? CreateScrollableText(card.rectTransform, "ConfirmationText", string.Empty, 36f, new Vector2(.08f,.42f), new Vector2(.92f,.90f), TextAlignmentOptions.Center)
                : CreateText(card.rectTransform, "ConfirmationText", string.Empty, 26f, FontStyles.Bold, TextAlignmentOptions.Center);
            if (!sector34Fullscreen) SetAnchors(confirmationText.rectTransform, new Vector2(0.08f, 0.42f), new Vector2(0.92f, 0.90f));
            confirmationAcceptButton = CreateButton(card.rectTransform, "Confirm", T("ПОДТВЕРДИТЬ", "CONFIRM", "ONAYLA", "BESTÄTIGEN"), AcceptConfirmation);
            SetAnchors(confirmationAcceptButton.image.rectTransform, new Vector2(0.53f, 0.10f), new Vector2(0.92f, 0.34f));
            confirmationCancelButton = CreateButton(card.rectTransform, "Cancel", T("ОТМЕНА", "CANCEL", "İPTAL", "ABBRECHEN"), HideConfirmation);
            SetAnchors(confirmationCancelButton.image.rectTransform, new Vector2(0.08f, 0.10f), new Vector2(0.47f, 0.34f));
            if (sector34Fullscreen)
            {
                ConfigureSector34Text(confirmationText, 36f);
                ApplySector34Button(confirmationAcceptButton);
                ApplySector34Button(confirmationCancelButton);
            }
            confirmationPanel.gameObject.SetActive(false);
        }

        private void RefreshUi()
        {
            if (overlay == null)
                return;
            int capacity = state != null ? Mathf.Clamp(state.capacity, 3, 4) : 3;
            PhotoRecord[] photos = state?.photos ?? Array.Empty<PhotoRecord>();
            if (albumSummary != null)
                albumSummary.text = string.Format(GameLocalization.Text("profile.photos.summary"), photos.Length, capacity);
            bool busy = requestInFlight;
            if (addButton != null)
                addButton.interactable = !busy && photos.Length < capacity;
            if (refreshButton != null)
                refreshButton.interactable = !busy;
            if (builtInButton != null)
                builtInButton.interactable = !busy && state != null && !string.IsNullOrWhiteSpace(state.selectedPhotoId);

            for (int i = 0; i < slotButtons.Count; i++)
            {
                Button button = slotButtons[i];
                Image image = slotImages[i];
                TMP_Text label = slotLabels[i];
                image.sprite = null;
                image.enabled = false;
                slotGlyphs[i].enabled = true;
                slotGlyphs[i].sprite = DLWPhoneHudStyle.GetIcon(i < capacity ? "photo-add" : "locked");
                button.interactable = !busy;

                if (i < photos.Length && photos[i] != null && !string.IsNullOrWhiteSpace(photos[i].photoId))
                {
                    PhotoRecord photo = photos[i];
                    if (thumbnails.TryGetValue(photo.photoId, out Sprite sprite) && sprite != null)
                    {
                        image.sprite = sprite;
                        image.enabled = true;
                        slotGlyphs[i].enabled = false;
                    }
                    label.text = photo.selected
                        ? T("ВЫБРАНО", "SELECTED", "SEÇİLDİ", "AUSGEWÄHLT")
                        : T("ОТКРЫТЬ", "OPEN", "AÇ", "ÖFFNEN");
                    label.color = photo.selected ? new Color(0.45f, 1f, 0.72f, 1f) : Color.white;
                }
                else if (i < capacity)
                {
                    label.text = GameLocalization.Text("profile.photos.add");
                    label.color = new Color(0.66f, 0.86f, 1f, 1f);
                    button.interactable = !busy && photos.Length < capacity;
                }
                else if (i == 3 && capacity == 3 && state != null && state.canBuySlot)
                {
                    int price = Mathf.Max(0, state.additionalSlotPrice);
                    label.text = string.Format(GameLocalization.Text("profile.photos.extra"), price);
                    label.color = new Color(1f, 0.74f, 0.34f, 1f);
                    button.interactable = !busy;
                }
                else
                {
                    label.text = T("НЕДОСТУПНО", "UNAVAILABLE", "KULLANILAMAZ", "NICHT VERFÜGBAR");
                    label.color = new Color(0.5f, 0.56f, 0.62f, 1f);
                    button.interactable = false;
                }
                if (tabletPage)
                {
                    bool selected = i < photos.Length && photos[i] != null && photos[i].selected;
                    label.color = i >= capacity ? DLWAccountMenuStyle.Copper
                        : selected ? new Color(.67f,.84f,.73f) : DLWAccountMenuStyle.Ivory;
                    slotGlyphs[i].color = i >= capacity ? DLWAccountMenuStyle.Copper : DLWAccountMenuStyle.Muted;
                }
            }
        }

        private void OnSlotPressed(int index)
        {
            if (requestInFlight || state == null)
                return;
            PhotoRecord[] photos = state.photos ?? Array.Empty<PhotoRecord>();
            if (index < photos.Length && photos[index] != null && !string.IsNullOrWhiteSpace(photos[index].photoId))
            {
                ShowPreview(photos[index].photoId);
                return;
            }
            if (index < state.capacity && photos.Length < state.capacity)
            {
                BeginPick();
                return;
            }
            if (index == 3 && state.capacity == 3 && state.canBuySlot)
                ConfirmBuySlot();
        }

        private void RefreshFromServer()
        {
            if (!requestInFlight && !string.IsNullOrWhiteSpace(session))
                StartCoroutine(LoadState(generation, session));
        }

        private void CloseAlbum()
        {
            if (albumTransitioning) return;
            HidePreview();
            HideCrop(true);
            HideConfirmation();
            if (tabletPage && overlay != null && overlay.gameObject.activeInHierarchy)
                albumTransition = StartCoroutine(AnimateAlbumPage(false));
            else SetOverlayVisible(false);
        }

        private IEnumerator AnimateAlbumPage(bool opening)
        {
            albumTransitioning = true;
            CanvasGroup group = overlay != null ? overlay.GetComponent<CanvasGroup>() : null;
            if (group == null && overlay != null) group = overlay.gameObject.AddComponent<CanvasGroup>();
            if (group == null) { albumTransitioning = false; yield break; }
            group.interactable = group.blocksRaycasts = false;
            float started = Time.unscaledTime;
            const float duration = .28f;
            try
            {
                while (group != null && Time.unscaledTime-started < duration)
                {
                    float t = Mathf.Clamp01((Time.unscaledTime-started)/duration);
                    float p = opening ? t : 1f-t;
                    group.alpha = p*p*(3f-2f*p);
                    yield return null;
                }
                if (group != null)
                {
                    group.alpha = opening ? 1f : 0f;
                    group.interactable = group.blocksRaycasts = opening;
                }
                if (!opening) SetOverlayVisible(false);
            }
            finally
            {
                albumTransitioning = false;
                albumTransition = null;
            }
        }

        private void SelectBuiltInAvatar()
        {
            if (state == null || string.IsNullOrWhiteSpace(state.selectedPhotoId))
                return;
            ShowConfirmation(
                T("Вернуть встроенный аватар? Выбранные фотографии останутся в альбоме.",
                  "Return to the built-in avatar? Your photos will remain in the album.",
                  "Hazır avatara dönülsün mü? Fotoğraflar albümde kalır.",
                  "Zum Standardavatar zurückkehren? Die Fotos bleiben im Album."),
                () => StartCoroutine(SelectPhoto(string.Empty)));
        }

        private void ConfirmBuySlot()
        {
            if (state == null || !state.canBuySlot)
                return;
            int price = Mathf.Max(0, state.additionalSlotPrice);
            ShowConfirmation(
                T("Одно дополнительное место навсегда стоит ", "One permanent extra slot costs ",
                  "Kalıcı bir ek yerin fiyatı ", "Ein dauerhafter Zusatzplatz kostet ") +
                price + " Oz Ametist. " +
                T("Подтвердить покупку?", "Confirm purchase?", "Satın alma onaylansın mı?", "Kauf bestätigen?"),
                () => StartCoroutine(BuySlot()));
        }

        private IEnumerator BuySlot()
        {
            int expectedGeneration = generation;
            string expectedSession = session;
            BuySlotRequest payload = new BuySlotRequest
            {
                token = expectedSession,
                transactionId = Guid.NewGuid().ToString("N")
            };
            yield return SendStateMutation(BuySlotPath, JsonUtility.ToJson(payload), expectedGeneration, expectedSession);
        }

        private IEnumerator SelectPhoto(string photoId)
        {
            int expectedGeneration = generation;
            string expectedSession = session;
            PhotoRequest payload = new PhotoRequest { token = expectedSession, photoId = photoId ?? string.Empty };
            yield return SendStateMutation(SelectPath, JsonUtility.ToJson(payload), expectedGeneration, expectedSession);
            HidePreview();
        }

        private IEnumerator DeletePhoto(string photoId)
        {
            int expectedGeneration = generation;
            string expectedSession = session;
            PhotoRequest payload = new PhotoRequest { token = expectedSession, photoId = photoId ?? string.Empty };
            yield return SendStateMutation(DeletePath, JsonUtility.ToJson(payload), expectedGeneration, expectedSession);
            HidePreview();
        }

        private IEnumerator SendStateMutation(string path, string json, int expectedGeneration, string expectedSession)
        {
            if (requestInFlight || string.IsNullOrWhiteSpace(expectedSession) || !IsCurrent(expectedGeneration, expectedSession))
                yield break;
            requestInFlight = true;
            RefreshUi();
            SetStatus(T("Сохранение…", "Saving…", "Kaydediliyor…", "Speichern…"), false);
            using UnityWebRequest request = CreateJsonRequest(path, json, expectedSession);
            yield return request.SendWebRequest();
            if (!IsCurrent(expectedGeneration, expectedSession))
                yield break;
            requestInFlight = false;
            if (BackendEndpoints.RequestFailed(request))
            {
                SetStatus(ResolveError(ParseError(request)), true);
                RefreshUi();
                yield break;
            }
            AlbumState response = ParseState(request.downloadHandler != null ? request.downloadHandler.text : string.Empty);
            if (response == null || !response.success)
            {
                SetStatus(ResolveError(response != null ? response.error : "photo.invalid_response"), true);
                RefreshUi();
                yield break;
            }
            ApplyState(response, expectedGeneration, expectedSession);
        }

        private void ShowPreview(string photoId)
        {
            if (previewPanel == null || string.IsNullOrWhiteSpace(photoId))
                return;
            previewPhotoId = photoId;
            previewImage.texture = null;
            previewImage.enabled = false;
            previewStatus.text = T("Загрузка…", "Loading…", "Yükleniyor…", "Laden…");
            previewPanel.gameObject.SetActive(true);
            previewPanel.SetAsLastSibling();
            RefreshAlbumPageVisibility();
            previewSelectButton.interactable = state == null || !string.Equals(state.selectedPhotoId, photoId, StringComparison.Ordinal);
            StartCoroutine(LoadPhotoImage(photoId, false, generation, session, texture =>
            {
                if (previewPanel != null && previewPanel.gameObject.activeSelf && string.Equals(previewPhotoId, photoId, StringComparison.Ordinal))
                {
                    ReleasePreviewTexture();
                    previewTexture = texture;
                    previewImage.texture = texture;
                    previewImage.enabled = texture != null;
                    previewStatus.text = string.Empty;
                }
                else if (texture != null)
                    Destroy(texture);
            }));
        }

        private void HidePreview()
        {
            previewPhotoId = string.Empty;
            ReleasePreviewTexture();
            if (previewPanel != null)
                previewPanel.gameObject.SetActive(false);
            RefreshAlbumPageVisibility();
        }

        private void SelectPreviewPhoto()
        {
            if (!string.IsNullOrWhiteSpace(previewPhotoId))
                StartCoroutine(SelectPhoto(previewPhotoId));
        }

        private void ConfirmDeletePreview()
        {
            string id = previewPhotoId;
            if (string.IsNullOrWhiteSpace(id))
                return;
            ShowConfirmation(
                T("Удалить фотографию из личного альбома?", "Delete this photo from your private album?",
                  "Bu fotoğraf özel albümden silinsin mi?", "Dieses Foto aus dem privaten Album löschen?"),
                () => StartCoroutine(DeletePhoto(id)));
        }

        private void ShowConfirmation(string text, Action action)
        {
            if (confirmationPanel == null)
                return;
            confirmationText.text = text ?? string.Empty;
            confirmationAction = action;
            confirmationPanel.gameObject.SetActive(true);
            confirmationPanel.SetAsLastSibling();
        }

        private void AcceptConfirmation()
        {
            Action action = confirmationAction;
            HideConfirmation();
            action?.Invoke();
        }

        private void HideConfirmation()
        {
            confirmationAction = null;
            if (confirmationPanel != null)
                confirmationPanel.gameObject.SetActive(false);
        }

        private void BeginPick()
        {
            if (requestInFlight || state == null || (state.photos?.Length ?? 0) >= state.capacity)
                return;
            SetStatus(string.Empty, false);
#if UNITY_EDITOR
            int expectedGeneration = generation;
            string expectedSession = session;
            string path = UnityEditor.EditorUtility.OpenFilePanel(
                T("Выберите фотографию", "Choose a photo", "Fotoğraf seç", "Foto auswählen"),
                string.Empty,
                "png,jpg,jpeg");
            if (!string.IsNullOrWhiteSpace(path))
                BeginCrop(path, false, expectedGeneration, expectedSession);
#elif UNITY_ANDROID
            try
            {
                using AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                using AndroidJavaClass bridge = new AndroidJavaClass("com.ozkullar.symbiosis.profile.PhotoPickerBridge");
                bridge.CallStatic("pickImage", activity, new AndroidPhotoPickerCallback(this, generation, session));
            }
            catch (Exception error)
            {
                Debug.LogWarning("Profile photo gallery failed: " + error.Message);
                SetStatus(T("Системная галерея недоступна.", "System gallery is unavailable.",
                    "Sistem galerisi kullanılamıyor.", "Systemgalerie ist nicht verfügbar."), true);
            }
#else
            SetStatus(T("Выбор файлов на этой платформе пока недоступен.", "File selection is not available on this platform yet.",
                "Bu platformda dosya seçimi henüz kullanılamıyor.", "Dateiauswahl ist auf dieser Plattform noch nicht verfügbar."), true);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private sealed class AndroidPhotoPickerCallback : AndroidJavaProxy
        {
            private readonly ProfilePhotoAlbumRuntime owner;
            private readonly int expectedGeneration;
            private readonly string expectedSession;

            internal AndroidPhotoPickerCallback(ProfilePhotoAlbumRuntime owner, int expectedGeneration, string expectedSession)
                : base("com.ozkullar.symbiosis.profile.PhotoPickerBridge$Callback")
            {
                this.owner = owner;
                this.expectedGeneration = expectedGeneration;
                this.expectedSession = expectedSession;
            }

            public void onSuccess(string path)
            {
                lock (owner.pickerLock)
                {
                    owner.pendingPickedPath = path;
                    owner.pendingPickerGeneration = expectedGeneration;
                    owner.pendingPickerSession = expectedSession;
                }
            }

            public void onCancelled()
            {
                lock (owner.pickerLock)
                {
                    owner.pendingPickerCancelled = true;
                    owner.pendingPickerGeneration = expectedGeneration;
                    owner.pendingPickerSession = expectedSession;
                }
            }

            public void onError(string code, string message)
            {
                lock (owner.pickerLock)
                {
                    owner.pendingPickerError = string.IsNullOrWhiteSpace(message) ? code : message;
                    owner.pendingPickerGeneration = expectedGeneration;
                    owner.pendingPickerSession = expectedSession;
                }
            }
        }
#endif

        private void BeginCrop(string path, bool deleteSourceFile, int expectedGeneration, string expectedSession)
        {
            try
            {
                if (!IsCurrent(expectedGeneration, expectedSession))
                    return;
                FileInfo sourceInfo = new FileInfo(path);
                if (!sourceInfo.Exists || sourceInfo.Length <= 0 || sourceInfo.Length > MaxPickerFileBytes)
                {
                    SetStatus(T("Файл слишком большой или недоступен.", "The file is too large or unavailable.",
                        "Dosya çok büyük veya kullanılamıyor.", "Die Datei ist zu groß oder nicht verfügbar."), true);
                    return;
                }
                byte[] bytes = File.ReadAllBytes(path);
                if (!TryReadImageDimensions(bytes, out int sourceWidth, out int sourceHeight) ||
                    sourceWidth <= 0 || sourceHeight <= 0 || sourceWidth > MaxSafeSourceSide || sourceHeight > MaxSafeSourceSide ||
                    (long)sourceWidth * sourceHeight > MaxSafeSourcePixels)
                {
                    SetStatus(T("Размер исходного изображения небезопасен для обработки.", "The source image dimensions are unsafe to process.",
                        "Kaynak görüntü boyutları işlemek için güvenli değil.", "Die Abmessungen des Quellbilds sind nicht sicher verarbeitbar."), true);
                    return;
                }
                Texture2D loaded = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(loaded, bytes, false))
                {
                    Destroy(loaded);
                    SetStatus(ResolveError("photo.jpeg_malformed"), true);
                    return;
                }
                if (Mathf.Max(loaded.width, loaded.height) > DecodeSide)
                {
                    float scale = DecodeSide / (float)Mathf.Max(loaded.width, loaded.height);
                    Texture2D resized = ResizeTexture(loaded, Mathf.Max(1, Mathf.RoundToInt(loaded.width * scale)), Mathf.Max(1, Mathf.RoundToInt(loaded.height * scale)));
                    Destroy(loaded);
                    loaded = resized;
                }
                HideCrop(true);
                cropSource = loaded;
                cropGeneration = expectedGeneration;
                cropSession = expectedSession;
                cropImage.texture = cropSource;
                cropGesture.Initialize(cropImage, cropSource);
                cropStatus.text = T("Перетаскивайте фото и используйте +/− для масштаба.", "Drag the photo and use +/− to zoom.",
                    "Fotoğrafı sürükleyin, yakınlaştırmak için +/− kullanın.", "Foto ziehen und mit +/− zoomen.");
                cropConfirmButton.interactable = true;
                cropPanel.gameObject.SetActive(true);
                cropPanel.SetAsLastSibling();
                RefreshAlbumPageVisibility();
            }
            catch (Exception error)
            {
                Debug.LogWarning("Profile photo read failed: " + error.Message);
                SetStatus(T("Не удалось прочитать фотографию.", "Could not read the photo.",
                    "Fotoğraf okunamadı.", "Foto konnte nicht gelesen werden."), true);
            }
            finally
            {
                if (deleteSourceFile)
                {
                    try { File.Delete(path); }
                    catch (Exception) { }
                }
            }
        }

        private void ConfirmCrop()
        {
            if (cropSource == null || cropGesture == null || requestInFlight || !IsCurrent(cropGeneration, cropSession))
                return;
            cropConfirmButton.interactable = false;
            cropStatus.text = T("Подготовка квадратного фото…", "Preparing square photo…", "Kare fotoğraf hazırlanıyor…", "Quadratisches Foto wird vorbereitet…");
            StartCoroutine(EncodeAndUploadCrop(cropGeneration, cropSession));
        }

        private IEnumerator EncodeAndUploadCrop(int expectedGeneration, string expectedSession)
        {
            yield return null;
            Rect uv = cropGesture.CurrentUv;
            int photoSide = Mathf.Clamp(Mathf.Min(cropSource.width, cropSource.height), AvatarSide, MaxPhotoSide);
            Texture2D photo = RenderCrop(cropSource, uv, photoSide);
            Texture2D avatar = RenderCrop(cropSource, uv, AvatarSide);
            byte[] photoBytes = EncodeJpegUnderLimit(photo, MaxPhotoBytes, 90);
            byte[] avatarBytes = EncodeJpegUnderLimit(avatar, MaxAvatarBytes, 88);
            Destroy(photo);
            Destroy(avatar);

            if (photoBytes == null || photoBytes.Length == 0 || photoBytes.Length > MaxPhotoBytes ||
                avatarBytes == null || avatarBytes.Length == 0 || avatarBytes.Length > MaxAvatarBytes)
            {
                cropConfirmButton.interactable = true;
                cropStatus.text = T("Не удалось уложить фотографию в допустимый размер.", "Could not fit the photo into the allowed size.",
                    "Fotoğraf izin verilen boyuta sığmadı.", "Das Foto passt nicht in die zulässige Größe.");
                yield break;
            }

            if (!IsCurrent(expectedGeneration, expectedSession))
                yield break;

            HideCrop(true);
            UploadRequest payload = new UploadRequest
            {
                token = expectedSession,
                photoBase64 = Convert.ToBase64String(photoBytes),
                avatarBase64 = Convert.ToBase64String(avatarBytes)
            };
            yield return SendStateMutation(UploadPath, JsonUtility.ToJson(payload), expectedGeneration, expectedSession);
            if (IsCurrent(expectedGeneration, expectedSession))
                RefreshUi();
        }

        private void HideCrop(bool releaseSource)
        {
            if (cropPanel != null)
                cropPanel.gameObject.SetActive(false);
            if (releaseSource && cropSource != null)
            {
                Destroy(cropSource);
                cropSource = null;
            }
            if (releaseSource)
            {
                cropGeneration = 0;
                cropSession = null;
            }
            if (cropImage != null)
                cropImage.texture = null;
            RefreshAlbumPageVisibility();
        }

        private void RefreshAlbumPageVisibility()
        {
            if (window != null)
                window.gameObject.SetActive(!(previewPanel != null && previewPanel.gameObject.activeSelf) &&
                    !(cropPanel != null && cropPanel.gameObject.activeSelf));
        }

        private static void SquarePhotoArea(RectTransform parent, RectTransform picture, Vector2 min, Vector2 max)
        {
            var area = new GameObject(picture.name + "Area", typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(parent, false);
            SetAnchors(area, min, max);
            picture.SetParent(area, false);
            Stretch(picture);
            var fit = picture.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 1f;
        }

        private static Texture2D RenderCrop(Texture source, Rect uv, int size)
        {
            RenderTexture target = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture previous = RenderTexture.active;
            Graphics.Blit(source, target, new Vector2(uv.width, uv.height), new Vector2(uv.x, uv.y));
            RenderTexture.active = target;
            Texture2D output = new Texture2D(size, size, TextureFormat.RGB24, false);
            output.ReadPixels(new Rect(0f, 0f, size, size), 0, 0, false);
            output.Apply(false, false);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            return output;
        }

        private static Texture2D ResizeTexture(Texture source, int width, int height)
        {
            RenderTexture target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture previous = RenderTexture.active;
            Graphics.Blit(source, target);
            RenderTexture.active = target;
            Texture2D output = new Texture2D(width, height, TextureFormat.RGB24, false);
            output.ReadPixels(new Rect(0f, 0f, width, height), 0, 0, false);
            output.Apply(false, false);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            return output;
        }

        private static byte[] EncodeJpegUnderLimit(Texture2D texture, int byteLimit, int initialQuality)
        {
            if (texture == null)
                return null;
            byte[] best = null;
            for (int quality = initialQuality; quality >= 40; quality -= 6)
            {
                byte[] encoded = ImageConversion.EncodeToJPG(texture, quality);
                if (best == null || encoded.Length < best.Length)
                    best = encoded;
                if (encoded.Length <= byteLimit)
                    return encoded;
            }
            return best;
        }

        private IEnumerator LoadPhotoImage(string photoId, bool thumbnail, int expectedGeneration,
            string expectedSession, Action<Texture2D> completed)
        {
            if (string.IsNullOrWhiteSpace(photoId) || !IsCurrent(expectedGeneration, expectedSession))
                yield break;
            if (thumbnail && thumbnails.TryGetValue(photoId, out Sprite cached) && cached != null)
            {
                if (state != null && string.Equals(state.selectedPhotoId, photoId, StringComparison.Ordinal))
                {
                    selectedAvatarSprite = cached;
                    selectedAvatarPhotoId = photoId;
                    selectedAvatarScope = profileScope;
                    Changed?.Invoke();
                }
                completed?.Invoke(cached.texture);
                yield break;
            }

            string variant = thumbnail ? "thumbnail" : "full";
            string path = StatePath + "/" + UnityWebRequest.EscapeURL(photoId) + "?variant=" + variant;
            using UnityWebRequest request = UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path));
            ProfileService.ApplySessionAuthorization(request, expectedSession);
            request.timeout = 20;
            yield return request.SendWebRequest();
            if (!IsCurrent(expectedGeneration, expectedSession))
                yield break;
            if (BackendEndpoints.RequestFailed(request) || request.downloadHandler == null || request.downloadHandler.data == null)
            {
                if (!thumbnail && previewStatus != null)
                    previewStatus.text = ResolveError(ParseError(request));
                yield break;
            }

            byte[] bytes = request.downloadHandler.data;
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (!ImageConversion.LoadImage(texture, bytes, false))
            {
                Destroy(texture);
                yield break;
            }

            if (!thumbnail)
            {
                completed?.Invoke(texture);
                yield break;
            }

            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            thumbnails[photoId] = sprite;
            thumbnailTextures[photoId] = texture;
            if (state != null && string.Equals(state.selectedPhotoId, photoId, StringComparison.Ordinal))
            {
                selectedAvatarSprite = sprite;
                selectedAvatarPhotoId = photoId;
                selectedAvatarScope = profileScope;
                SaveSelectedThumbnailCache(photoId, bytes);
                Changed?.Invoke();
            }
            RefreshUi();
            completed?.Invoke(texture);
        }

        private void TryLoadSelectedThumbnailFromCache(PlayerProfile profile)
        {
            if (profile == null || string.IsNullOrWhiteSpace(profile.CustomAvatarPhotoId) || string.IsNullOrWhiteSpace(profileScope))
                return;
            string path = GetSelectedThumbnailCachePath(profile.CustomAvatarPhotoId);
            if (!File.Exists(path))
                return;
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                Texture2D texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
                if (!ImageConversion.LoadImage(texture, bytes, false))
                {
                    Destroy(texture);
                    return;
                }
                Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
                thumbnails[profile.CustomAvatarPhotoId] = sprite;
                thumbnailTextures[profile.CustomAvatarPhotoId] = texture;
                selectedAvatarSprite = sprite;
                selectedAvatarPhotoId = profile.CustomAvatarPhotoId;
                selectedAvatarScope = profileScope;
            }
            catch (Exception)
            {
                try { File.Delete(path); }
                catch (Exception) { }
            }
        }

        private void SaveSelectedThumbnailCache(string photoId, byte[] bytes)
        {
            if (string.IsNullOrWhiteSpace(profileScope) || string.IsNullOrWhiteSpace(photoId) || bytes == null)
                return;
            try
            {
                string directory = GetCacheDirectory();
                Directory.CreateDirectory(directory);
                foreach (string oldFile in Directory.GetFiles(directory, "*.jpg", SearchOption.TopDirectoryOnly))
                {
                    if (!string.Equals(oldFile, GetSelectedThumbnailCachePath(photoId), StringComparison.OrdinalIgnoreCase))
                        File.Delete(oldFile);
                }
                File.WriteAllBytes(GetSelectedThumbnailCachePath(photoId), bytes);
            }
            catch (Exception error)
            {
                Debug.LogWarning("[ProfilePhotoAlbum] Thumbnail cache write failed: " + error.Message);
            }
        }

        private string GetCacheDirectory()
        {
            return Path.Combine(Application.persistentDataPath, "ProfilePhotoCache", SafePathSegment(profileScope));
        }

        private string GetSelectedThumbnailCachePath(string photoId)
        {
            return Path.Combine(GetCacheDirectory(), SafePathSegment(photoId) + ".jpg");
        }

        private void ClearSelectedAvatar()
        {
            selectedAvatarSprite = null;
            selectedAvatarPhotoId = string.Empty;
            selectedAvatarScope = profileScope;
            PlayerProfile profile = ProfileRuntimeBootstrap.TryGetProfile();
            if (profile != null)
            {
                profile.CustomAvatarPhotoId = string.Empty;
                ProfileService.I?.Save();
            }
        }

        private void ReleaseAllRuntimeImages()
        {
            ReleasePreviewTexture();
            HideCrop(true);
            foreach (Sprite sprite in thumbnails.Values)
                if (sprite != null) Destroy(sprite);
            foreach (Texture2D texture in thumbnailTextures.Values)
                if (texture != null) Destroy(texture);
            thumbnails.Clear();
            thumbnailTextures.Clear();
            selectedAvatarSprite = null;
            selectedAvatarPhotoId = string.Empty;
            selectedAvatarScope = string.Empty;
        }

        private void ReleasePreviewTexture()
        {
            if (previewImage != null)
                previewImage.texture = null;
            if (previewTexture != null)
            {
                Destroy(previewTexture);
                previewTexture = null;
            }
        }

        private static UnityWebRequest CreateJsonRequest(string path, string json, string token)
        {
            UnityWebRequest request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path), UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json ?? "{}")),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = 30
            };
            request.SetRequestHeader("Content-Type", "application/json");
            ProfileService.ApplySessionAuthorization(request, token);
            return request;
        }

        private static AlbumState ParseState(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;
            try { return JsonUtility.FromJson<AlbumState>(json); }
            catch (Exception) { return null; }
        }

        private static string ParseError(UnityWebRequest request)
        {
            string json = request?.downloadHandler != null ? request.downloadHandler.text : string.Empty;
            if (!string.IsNullOrWhiteSpace(json))
            {
                try
                {
                    ErrorResponse response = JsonUtility.FromJson<ErrorResponse>(json);
                    if (response != null && !string.IsNullOrWhiteSpace(response.error))
                        return response.error;
                }
                catch (Exception) { }
            }
            return request != null && !string.IsNullOrWhiteSpace(request.error) ? request.error : "photo.request_failed";
        }

        private static string ResolveError(string error)
        {
            switch ((error ?? string.Empty).Trim())
            {
                case "photo.account_required": return T("Фотоальбом доступен после регистрации аккаунта.", "The photo album requires a registered account.", "Fotoğraf albümü için kayıtlı hesap gerekir.", "Das Fotoalbum erfordert ein registriertes Konto.");
                case "photo.capacity_reached": return T("В альбоме нет свободных мест.", "The album has no free slots.", "Albümde boş yer yok.", "Das Album hat keinen freien Platz.");
                case "photo.upload_cooldown": return T("Подождите перед следующей загрузкой.", "Wait before uploading again.", "Yeni yüklemeden önce bekleyin.", "Bitte vor dem nächsten Upload warten.");
                case "photo.invalid_base64":
                case "photo.jpeg_required":
                case "photo.jpeg_malformed":
                case "photo.invalid_dimensions":
                case "photo.jpeg_trailing_data": return T("Фотография не прошла проверку JPEG.", "The photo failed JPEG validation.", "Fotoğraf JPEG doğrulamasından geçemedi.", "Das Foto hat die JPEG-Prüfung nicht bestanden.");
                case "photo.insufficient_amethyst": return T("Недостаточно Oz Ametist.", "Not enough Oz Amethyst.", "Yeterli Oz Ametist yok.", "Nicht genug Oz-Amethyst.");
                case "photo.next_price_unavailable": return T("Следующее расширение пока недоступно.", "The next expansion is not available yet.", "Sonraki genişletme henüz kullanılamıyor.", "Die nächste Erweiterung ist noch nicht verfügbar.");
                case "photo.not_found": return T("Фотография не найдена.", "Photo not found.", "Fotoğraf bulunamadı.", "Foto nicht gefunden.");
                default: return T("Операция с фото не выполнена.", "Photo operation failed.", "Fotoğraf işlemi başarısız.", "Fotoaktion fehlgeschlagen.");
            }
        }

        private void SetStatus(string message, bool error)
        {
            if (statusText == null)
                return;
            statusText.text = message ?? string.Empty;
            statusText.color = error ? new Color(1f, 0.48f, 0.42f, 1f) : new Color(0.72f, 0.84f, 0.94f, 1f);
        }

        private void SetOverlayVisible(bool visible)
        {
            if (!visible) RestoreProfilePage();
            if (overlay != null)
                overlay.gameObject.SetActive(visible);
        }

        private static string SafePathSegment(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return "profile";
            char[] chars = value.Trim().ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                if (!char.IsLetterOrDigit(chars[i]) && chars[i] != '-' && chars[i] != '_')
                    chars[i] = '_';
            }
            return new string(chars);
        }

        private static void TryDeleteFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return;
            try { File.Delete(path); }
            catch (Exception) { }
        }

        private static void ClipRoundedSurface(Image image)
        {
            if (image == null)
                return;
            Mask mask = image.GetComponent<Mask>();
            if (mask == null)
                mask = image.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;
        }

        private static bool TryReadImageDimensions(byte[] bytes, out int width, out int height)
        {
            width = 0;
            height = 0;
            if (bytes == null || bytes.Length < 24)
                return false;

            bool png = bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 &&
                       bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A;
            if (png)
            {
                width = ReadInt32BigEndian(bytes, 16);
                height = ReadInt32BigEndian(bytes, 20);
                return width > 0 && height > 0;
            }

            if (bytes[0] != 0xFF || bytes[1] != 0xD8)
                return false;
            int offset = 2;
            while (offset + 8 < bytes.Length)
            {
                while (offset < bytes.Length && bytes[offset] != 0xFF)
                    offset++;
                while (offset < bytes.Length && bytes[offset] == 0xFF)
                    offset++;
                if (offset >= bytes.Length)
                    return false;
                int marker = bytes[offset++];
                if (marker == 0xD9 || marker == 0xDA)
                    return false;
                if (marker == 0x01 || (marker >= 0xD0 && marker <= 0xD7))
                    continue;
                if (offset + 1 >= bytes.Length)
                    return false;
                int segmentLength = (bytes[offset] << 8) | bytes[offset + 1];
                if (segmentLength < 2 || offset + segmentLength > bytes.Length)
                    return false;
                bool startOfFrame = (marker >= 0xC0 && marker <= 0xC3) ||
                                    (marker >= 0xC5 && marker <= 0xC7) ||
                                    (marker >= 0xC9 && marker <= 0xCB) ||
                                    (marker >= 0xCD && marker <= 0xCF);
                if (startOfFrame && segmentLength >= 7)
                {
                    height = (bytes[offset + 3] << 8) | bytes[offset + 4];
                    width = (bytes[offset + 5] << 8) | bytes[offset + 6];
                    return width > 0 && height > 0;
                }
                offset += segmentLength;
            }
            return false;
        }

        private static int ReadInt32BigEndian(byte[] bytes, int offset)
        {
            if (bytes == null || offset < 0 || offset + 3 >= bytes.Length)
                return 0;
            uint value = ((uint)bytes[offset] << 24) | ((uint)bytes[offset + 1] << 16) |
                         ((uint)bytes[offset + 2] << 8) | bytes[offset + 3];
            return value > int.MaxValue ? 0 : (int)value;
        }

        private static string T(string ru, string en, string tr, string de)
        {
            GameLanguage language = CurrentLanguage();
            return language switch
            {
                GameLanguage.Russian => ru,
                GameLanguage.English => en,
                GameLanguage.German => de,
                _ => tr
            };
        }

        private static GameLanguage CurrentLanguage() => AppSettings.I != null ? AppSettings.I.Language : GameLanguage.Turkish;

        private void PromoteSector34Overlay()
        {
            if (overlay == null) return;
            Canvas canvas = overlay.GetComponent<Canvas>() ?? overlay.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 32746;
            if (overlay.GetComponent<GraphicRaycaster>() == null)
                overlay.gameObject.AddComponent<GraphicRaycaster>();
            overlay.SetAsLastSibling();
        }

        private static void ApplySector34Surface(Image image)
        {
            if (image == null) return;
            image.transform.Find("GlassSurface")?.gameObject.SetActive(false);
            image.sprite = null;
            image.overrideSprite = null;
            image.type = Image.Type.Simple;
            image.color = new Color(.125f, .153f, .161f, 1f);
            // Opaque page backgrounds must also intercept clicks aimed at the album beneath.
            image.raycastTarget = true;
            Outline outline = image.GetComponent<Outline>() ?? image.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(.70f, .52f, .30f, .82f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        private static void ApplySector34Button(Button button)
        {
            if (button == null) return;
            ApplySector34Surface(button.image);
            button.image.raycastTarget = true;
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null) ConfigureSector34Text(label, Mathf.Max(36f, label.fontSize));
        }

        private static void ConfigureSector34Text(TMP_Text text, float size)
        {
            if (text == null) return;
            DLWCharacterSelectionMenuSkin.ApplyFont(text);
            text.enableAutoSizing = false;
            text.fontSize = text.fontSizeMin = text.fontSizeMax = size;
            text.overflowMode = TextOverflowModes.Overflow;
            text.textWrappingMode = TextWrappingModes.Normal;
        }

        private static TMP_Text CreateScrollableText(RectTransform parent, string name, string value, float size,
            Vector2 min, Vector2 max, TextAlignmentOptions alignment)
        {
            RectTransform viewport = new GameObject(name + "Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect)).GetComponent<RectTransform>();
            viewport.SetParent(parent, false);
            SetAnchors(viewport, min, max);
            viewport.GetComponent<Image>().color=new Color(0f,0f,0f,.01f);
            viewport.GetComponent<Image>().raycastTarget=true;
            ScrollRect scroll = viewport.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.viewport = viewport;
            TMP_Text text = CreateText(viewport, name, value, size, FontStyles.Normal, alignment);
            RectTransform content = text.rectTransform;
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, size * 1.6f);
            ContentSizeFitter fitter = text.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ConfigureSector34Text(text, size);
            scroll.content = content;
            return text;
        }

        private void ApplySector34AlbumStyle()
        {
            if (overlay == null) return;
            foreach (Button button in overlay.GetComponentsInChildren<Button>(true))
            {
                if(slotButtons.Contains(button))ApplySector34Surface(button.image);
                else ApplySector34Button(button);
            }
            foreach (TMP_Text text in overlay.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text == statusText || text == previewStatus || text == cropStatus || text == confirmationText)
                    continue;
                ConfigureSector34Text(text, Mathf.Max(32f, text.fontSize));
            }
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            Image image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = color;
            return image;
        }

        private static RawImage CreateRawImage(Transform parent, string name, Color color)
        {
            RawImage image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(parent, false);
            image.color = color;
            return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size, FontStyles style, TextAlignmentOptions alignment)
        {
            TextMeshProUGUI text = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            text.text = value ?? string.Empty;
            text.fontSize = size;
            text.fontSizeMax = size;
            text.fontSizeMin = Mathf.Max(12f, size * 0.58f);
            text.enableAutoSizing = true;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = Color.white;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateButton(Transform parent, string name, string label, UnityEngine.Events.UnityAction action)
        {
            Button button = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button)).GetComponent<Button>();
            button.transform.SetParent(parent, false);
            button.targetGraphic = button.GetComponent<Image>();
            button.image.color = new Color(0.035f, 0.10f, 0.15f, 0.98f);
            DLWPhoneHudStyle.StationButton(button);
            TMP_Text text = CreateText(button.transform, "Label", label, 29f, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(text.rectTransform);
            if (action != null)
                button.onClick.AddListener(action);
            return button;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            if (rect == null)
                return;
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rect)
        {
            SetAnchors(rect, Vector2.zero, Vector2.one);
        }
    }

    public sealed class ProfilePhotoCropGesture : MonoBehaviour, IBeginDragHandler, IDragHandler, IScrollHandler
    {
        private RawImage image;
        private Rect baseUv;
        private Vector2 center = new Vector2(0.5f, 0.5f);
        private float zoom = 1f;

        public Rect CurrentUv { get; private set; } = new Rect(0f, 0f, 1f, 1f);

        public void Initialize(RawImage target, Texture texture)
        {
            image = target;
            center = new Vector2(0.5f, 0.5f);
            zoom = 1f;
            if (texture == null || texture.width <= 0 || texture.height <= 0)
                baseUv = new Rect(0f, 0f, 1f, 1f);
            else if (texture.width > texture.height)
                baseUv = new Rect(0f, 0f, texture.height / (float)texture.width, 1f);
            else
                baseUv = new Rect(0f, 0f, 1f, texture.width / (float)texture.height);
            Apply();
        }

        public void AdjustZoom(float multiplier)
        {
            zoom = Mathf.Clamp(zoom * multiplier, 1f, 5f);
            Apply();
        }

        public void OnBeginDrag(PointerEventData eventData) { }

        public void OnDrag(PointerEventData eventData)
        {
            RectTransform rect = transform as RectTransform;
            if (rect == null || rect.rect.width <= 1f || rect.rect.height <= 1f)
                return;
            float width = baseUv.width / zoom;
            float height = baseUv.height / zoom;
            center.x -= eventData.delta.x / rect.rect.width * width;
            center.y -= eventData.delta.y / rect.rect.height * height;
            Apply();
        }

        public void OnScroll(PointerEventData eventData)
        {
            if (Mathf.Abs(eventData.scrollDelta.y) > 0.01f)
                AdjustZoom(eventData.scrollDelta.y > 0f ? 1.12f : 0.9f);
        }

        private void Apply()
        {
            float width = baseUv.width / zoom;
            float height = baseUv.height / zoom;
            center.x = Mathf.Clamp(center.x, width * 0.5f, 1f - width * 0.5f);
            center.y = Mathf.Clamp(center.y, height * 0.5f, 1f - height * 0.5f);
            CurrentUv = new Rect(center.x - width * 0.5f, center.y - height * 0.5f, width, height);
            if (image != null)
                image.uvRect = CurrentUv;
        }
    }
}





