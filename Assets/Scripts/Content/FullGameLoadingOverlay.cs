using System;
using System.Collections;
using System.Collections.Generic;
using MahjongGame;
using MahjongGame.Cosmic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace MahjongGame.Content
{
    /// <summary>Landscape-first loading gate for the full downloadable game client.</summary>
    internal sealed class FullGameLoadingOverlay : MonoBehaviour
    {
        private const string GalleryResource = "Content/loading-gallery";
        private const string GalleryFrameResource = "DynastyLegacy/CharacterSelectionV01/card-shell";
        private const float AutoSlideSeconds = 5f;
        private const float CrossfadeSeconds = .45f;
        private const float DlsHeaderBottomPerWidth = 48f / 1280f + 81.744402f / 1500f;

        [Serializable]
        private sealed class GalleryCatalog
        {
            public GalleryItem[] items;
        }

        [Serializable]
        private sealed class GalleryItem
        {
            public string id;
            public string imageResource;
            public string titleRu;
            public string titleEn;
            public string titleTr;
            public string titleDe;
            public string descriptionRu;
            public string descriptionEn;
            public string descriptionTr;
            public string descriptionDe;
            public bool dedication;
            public bool emblem;
            public bool station;
            public bool cutout;
        }

        private RectTransform safeFrame;
        private RectTransform galleryPanel;
        private RectTransform imageWindow;
        private RectTransform copyRoot;
        private CanvasScaler canvasScaler;
        private TMP_Text galleryTitle;
        private TMP_Text galleryDescription;
        private TMP_Text galleryCounter;
        private TMP_Text statusTitle;
        private TMP_Text statusDetail;
        private TMP_Text packageStats;
        private TMP_Text progressStats;
        private TMP_Text percent;
        private TMP_Text previousLabel;
        private TMP_Text nextLabel;
        private TMP_Text retryLabel;
        private Image fill;
        private Image progressSheen;
        private Button previous;
        private Button next;
        private Button retry;
        private readonly RawImage[] galleryImages = new RawImage[2];
        private readonly CanvasGroup[] galleryGroups = new CanvasGroup[2];
        private readonly AspectRatioFitter[] galleryFitters = new AspectRatioFitter[2];
        private readonly Image[] galleryFrames = new Image[2];
        private readonly Texture2D[] galleryTextures = new Texture2D[2];
        private GalleryItem[] galleryItems = Array.Empty<GalleryItem>();
        private readonly List<int> galleryOrder = new List<int>();
        private int galleryPosition;
        private int activeImage;
        private float nextSlideAt;
        private Coroutine crossfade;
        private Action retryAction;
        private RemoteContentDownloadProgress displayedProgress;
        private RemoteContentText displayedStatusTitle;
        private RemoteContentText displayedStatusDetail;
        private bool displayingStatus;
        private bool displayingError;
        private float retainedProgressFill;
        private int lastScreenWidth = -1;
        private int lastScreenHeight = -1;
        private Rect lastSafeArea;
        private bool tabletLayout;

        public static FullGameLoadingOverlay Create(Transform parent)
        {
            GameObject root = new GameObject("FullGameLoadingOverlay", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(FullGameLoadingOverlay));
            root.transform.SetParent(parent, false);
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32767;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = .5f;
            EnsureEventSystem();
            return root.GetComponent<FullGameLoadingOverlay>().Build();
        }

        private FullGameLoadingOverlay Build()
        {
            RectTransform root = (RectTransform)transform;
            Stretch(root);
            canvasScaler = GetComponent<CanvasScaler>();

            CreateForwardStarfield(root);
            Image backdrop = ImageNode(transform, "InputGuard", new Color(0f, 0f, 0f, .72f));
            Stretch(backdrop.rectTransform);
            backdrop.raycastTarget = true;

            safeFrame = RectNode(transform, "LandscapeSafeFrame");
            Stretch(safeFrame);
            DlsLoadingLogo.Create(safeFrame);

            BuildGallery();
            BuildProgressArea();
            AppSettings.OnLanguageChanged += OnLanguageChanged;
            RefreshScreenLayout(true);
            LoadGallery();
            RefreshLocalizedUi();
            return this;
        }

        // Reuses Sector 34's procedural forward-flight field: no downloaded texture or
        // extra startup asset is needed before the content gate is ready.
        private static void CreateForwardStarfield(RectTransform root)
        {
            GameObject field = new GameObject("ForwardFlightStarfield", typeof(RectTransform), typeof(CanvasRenderer), typeof(DLWForwardStarfield));
            field.transform.SetParent(root, false);
            RectTransform rect = (RectTransform)field.transform;
            Stretch(rect);
            field.GetComponent<DLWForwardStarfield>().ConfigureLoadingFlight(root);
        }

        private void BuildGallery()
        {
            // The gallery is intentionally structural only: the old yellow panel frame
            // surrounded unrelated image and text with a single distracting rectangle.
            galleryPanel = RectNode(safeFrame, "GalleryPanel");
            Place(galleryPanel, .055f, .205f, .945f, .825f);

            imageWindow = RectNode(galleryPanel.transform, "ArtworkWindow");
            Place(imageWindow, .065f, .22f, .465f, .92f);
            Sprite frameSprite = UnityEngine.Resources.Load<Sprite>(GalleryFrameResource);
            for (int i = 0; i < galleryImages.Length; i++)
            {
                // Every crossfade layer owns its fitted frame. Thus each source keeps its
                // natural aspect throughout the fade instead of inheriting the next image's shape.
                GameObject layer = new GameObject("ArtworkLayer" + i, typeof(RectTransform), typeof(CanvasGroup), typeof(AspectRatioFitter));
                layer.transform.SetParent(imageWindow, false);
                RectTransform rect = (RectTransform)layer.transform;
                Stretch(rect);
                galleryGroups[i] = layer.GetComponent<CanvasGroup>();
                galleryGroups[i].alpha = i == 0 ? 1f : 0f;
                galleryFitters[i] = layer.GetComponent<AspectRatioFitter>();
                galleryFitters[i].aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                galleryFitters[i].aspectRatio = 16f / 9f;

                RawImage image = new GameObject("Artwork" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
                image.transform.SetParent(layer.transform, false);
                Stretch(image.rectTransform);
                galleryImages[i] = image;
                galleryImages[i].color = Color.white;
                galleryImages[i].raycastTarget = false;

                Image frame = ImageNode(layer.transform, "ArtworkFrame", Color.white);
                Stretch(frame.rectTransform);
                frame.sprite = frameSprite;
                frame.type = frame.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
                // Frame sprites have an opaque panel center; only their border may
                // overlay the picture or the artwork would be hidden completely.
                frame.fillCenter = false;
                frame.enabled = frame.sprite != null;
                frame.pixelsPerUnitMultiplier = 1.5f;
                frame.raycastTarget = false;
                galleryFrames[i] = frame;
            }

            copyRoot = RectNode(galleryPanel.transform, "GalleryCopy");
            galleryTitle = TextNode(copyRoot, "Title", 45f, FontStyles.Bold, TextAlignmentOptions.TopLeft,
                new Color(.91f, .78f, .48f, 1f));
            // A restrained printed italic gives the body a human note without turning it
            // into handwriting; TMP falls back safely when no dedicated italic face exists.
            galleryDescription = TextNode(copyRoot, "Description", 25f, FontStyles.Italic,
                TextAlignmentOptions.TopLeft, new Color(.86f, .89f, .85f, 1f));
            galleryDescription.enableWordWrapping = true;
            galleryCounter = TextNode(galleryPanel.transform, "Counter", 21f, FontStyles.Normal,
                TextAlignmentOptions.BottomRight, new Color(.58f, .66f, .62f, 1f));

            previous = ButtonNode(galleryPanel.transform, "Previous", out previousLabel);
            next = ButtonNode(galleryPanel.transform, "Next", out nextLabel);
            ApplyBareArrow(previous);
            ApplyBareArrow(next);
            previousLabel.fontSize = 44f;
            nextLabel.fontSize = 44f;
            previousLabel.color = nextLabel.color = new Color(.76f, .86f, .88f, 1f);
            previousLabel.raycastTarget = nextLabel.raycastTarget = false;
            previous.onClick.AddListener(() => ChangeSlide(-1));
            next.onClick.AddListener(() => ChangeSlide(1));
            ApplyGalleryLayout();
            RefreshNavigationState();
        }

        private void BuildProgressArea()
        {
            RectTransform area = RectNode(safeFrame, "DownloadStatus");
            Place(area, .07f, .02f, .93f, .185f);

            statusTitle = TextNode(area, "StatusTitle", 34f, FontStyles.Bold, TextAlignmentOptions.TopLeft,
                new Color(.91f, .78f, .48f, 1f));
            Place(statusTitle.rectTransform, 0f, .62f, .68f, 1f);
            statusDetail = TextNode(area, "StatusDetail", 24f, FontStyles.Normal,
                TextAlignmentOptions.BottomLeft, new Color(.78f, .84f, .81f, 1f));
            Place(statusDetail.rectTransform, 0f, .34f, .72f, .67f);
            progressStats = TextNode(area, "TransferStats", 23f, FontStyles.Normal,
                TextAlignmentOptions.BottomRight, new Color(.70f, .78f, .79f, 1f));
            Place(progressStats.rectTransform, .52f, 0f, 1f, .28f);
            packageStats = TextNode(area, "PackageStats", 22f, FontStyles.Normal,
                TextAlignmentOptions.BottomLeft, new Color(.68f, .76f, .74f, 1f));
            Place(packageStats.rectTransform, 0f, 0f, .51f, .28f);
            percent = TextNode(area, "Percent", 42f, FontStyles.Bold, TextAlignmentOptions.TopRight,
                new Color(.92f, .83f, .58f, 1f));
            Place(percent.rectTransform, .78f, .58f, 1f, 1f);

            Image track = ImageNode(area, "ProgressTrack", new Color(.035f, .071f, .094f, 1f));
            Place(track.rectTransform, 0f, .285f, 1f, .365f);
            track.gameObject.AddComponent<RectMask2D>();
            AddOutline(track.gameObject, new Color(.28f, .46f, .54f, .8f), new Vector2(1f, -1f));
            fill = ImageNode(track.transform, "Fill", new Color(.25f, .48f, .59f, 1f));
            progressSheen = ImageNode(fill.transform, "SteelSheen", new Color(.76f, .91f, .94f, .12f));
            progressSheen.raycastTarget = false;
            progressSheen.rectTransform.pivot = new Vector2(.5f, .5f);
            progressSheen.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -12f);
            SetFillAmount(0f);

            retry = ButtonNode(area, "Retry", out retryLabel);
            Place(retry.transform as RectTransform, .78f, 0f, 1f, .26f);
            retry.onClick.AddListener(() => retryAction?.Invoke());
            retry.gameObject.SetActive(false);
        }

        private void LoadGallery()
        {
            TextAsset catalogAsset = UnityEngine.Resources.Load<TextAsset>(GalleryResource);
            if (catalogAsset == null) return;
            try
            {
                GalleryCatalog catalog = JsonUtility.FromJson<GalleryCatalog>(catalogAsset.text);
                galleryItems = catalog?.items ?? Array.Empty<GalleryItem>();
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[FullGameLoadingOverlay] Invalid loading gallery: " + exception.Message);
                galleryItems = Array.Empty<GalleryItem>();
            }
            if (galleryItems.Length == 0) return;

            BuildInitialOrder();
            galleryPosition = 0;
            activeImage = 0;
            ShowCurrentSlide(false);
            nextSlideAt = Time.unscaledTime + AutoSlideSeconds;
            RefreshNavigationState();
        }

        private void BuildInitialOrder()
        {
            galleryOrder.Clear();
            int dedication = Array.FindIndex(galleryItems, item => item != null && item.dedication);
            if (dedication < 0) dedication = 0;
            galleryOrder.Add(dedication);
            List<int> remainder = new List<int>(galleryItems.Length - 1);
            for (int i = 0; i < galleryItems.Length; i++)
                if (i != dedication) remainder.Add(i);
            Shuffle(remainder);
            galleryOrder.AddRange(remainder);
        }

        private void BuildRepeatOrder()
        {
            galleryOrder.Clear();
            for (int i = 0; i < galleryItems.Length; i++)
                if (galleryItems[i] != null && !galleryItems[i].dedication) galleryOrder.Add(i);
            if (galleryOrder.Count == 0)
                for (int i = 0; i < galleryItems.Length; i++) galleryOrder.Add(i);
            Shuffle(galleryOrder);
        }

        private static void Shuffle(List<int> values)
        {
            for (int i = values.Count - 1; i > 0; i--)
            {
                int swap = UnityEngine.Random.Range(0, i + 1);
                (values[i], values[swap]) = (values[swap], values[i]);
            }
        }

        private void ChangeSlide(int direction)
        {
            if (galleryOrder.Count <= 1) return;
            if (direction < 0)
            {
                galleryPosition--;
                if (galleryPosition < 0) galleryPosition = galleryOrder.Count - 1;
            }
            else
            {
                galleryPosition++;
                if (galleryPosition >= galleryOrder.Count)
                {
                    BuildRepeatOrder();
                    galleryPosition = 0;
                }
            }
            ShowCurrentSlide(true);
            nextSlideAt = Time.unscaledTime + AutoSlideSeconds;
        }

        private void ShowCurrentSlide(bool animate)
        {
            if (galleryOrder.Count == 0 || galleryPosition < 0 || galleryPosition >= galleryOrder.Count) return;
            GalleryItem item = galleryItems[galleryOrder[galleryPosition]];
            if (item == null) return;

            if (crossfade != null)
            {
                StopCoroutine(crossfade);
                crossfade = null;
                ConsolidateGalleryImages();
            }

            int incoming = animate ? 1 - activeImage : activeImage;
            Texture2D texture = DecodeGalleryTexture(item);
            if (texture != null)
            {
                ReleaseTexture(incoming);
                galleryTextures[incoming] = texture;
                galleryImages[incoming].texture = texture;
                galleryFitters[incoming].aspectRatio = Mathf.Max(.01f, (float)texture.width / texture.height);
                if (galleryFrames[incoming] != null)
                    galleryFrames[incoming].enabled = ShouldUseCardShell(item) && galleryFrames[incoming].sprite != null;
                galleryGroups[incoming].alpha = animate ? 0f : 1f;
                if (animate) crossfade = StartCoroutine(Crossfade(activeImage, incoming));
                else activeImage = incoming;
            }

            ApplyGalleryCopy(item);
        }

        private Texture2D DecodeGalleryTexture(GalleryItem item)
        {
            string resource = string.IsNullOrWhiteSpace(item.imageResource)
                ? "Content/LoadingPreview/" + item.id : item.imageResource;
            TextAsset payload = UnityEngine.Resources.Load<TextAsset>(resource);
            if (payload == null)
            {
                Debug.LogWarning("[FullGameLoadingOverlay] Missing gallery image: " + resource);
                return null;
            }

            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false)
            {
                name = "LoadingPreview_" + item.id,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            bool loaded = texture.LoadImage(payload.bytes, true);
            UnityEngine.Resources.UnloadAsset(payload);
            if (loaded) return texture;
            Destroy(texture);
            return null;
        }

        private IEnumerator Crossfade(int outgoing, int incoming)
        {
            float started = Time.unscaledTime;
            while (Time.unscaledTime - started < CrossfadeSeconds)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - started) / CrossfadeSeconds);
                t = t * t * (3f - 2f * t);
                galleryGroups[outgoing].alpha = 1f - t;
                galleryGroups[incoming].alpha = t;
                yield return null;
            }
            galleryGroups[outgoing].alpha = 0f;
            galleryGroups[incoming].alpha = 1f;
            ReleaseTexture(outgoing);
            activeImage = incoming;
            crossfade = null;
        }

        private void ConsolidateGalleryImages()
        {
            int keep = galleryGroups[0].alpha >= galleryGroups[1].alpha ? 0 : 1;
            int discard = 1 - keep;
            galleryGroups[keep].alpha = 1f;
            galleryGroups[discard].alpha = 0f;
            ReleaseTexture(discard);
            activeImage = keep;
        }

        private void ApplyGalleryCopy(GalleryItem item)
        {
            GameLanguage language = ResolveGalleryLanguage();
            galleryTitle.text = Pick(language, item.titleRu, item.titleEn, item.titleTr, item.titleDe);
            galleryDescription.text = Pick(language, item.descriptionRu, item.descriptionEn,
                item.descriptionTr, item.descriptionDe);
            galleryCounter.text = (galleryPosition + 1) + " / " + galleryOrder.Count;
        }

        private void ApplyGalleryLayout()
        {
            if (galleryPanel == null || imageWindow == null || copyRoot == null) return;
            Place(copyRoot, .50f, .09f, .94f, .91f);
            galleryTitle.alignment = TextAlignmentOptions.TopLeft;
            galleryTitle.enableAutoSizing = true;
            galleryTitle.maxVisibleLines = 2;
            galleryTitle.textWrappingMode = TextWrappingModes.Normal;
            Place(galleryTitle.rectTransform, 0f, .65f, 1f, 1f);
            galleryDescription.gameObject.SetActive(true);
            galleryDescription.alignment = TextAlignmentOptions.TopLeft;
            galleryDescription.textWrappingMode = TextWrappingModes.Normal;
            Place(galleryDescription.rectTransform, 0f, .08f, 1f, .65f);
            AnchorFixed(previous.transform as RectTransform, new Vector2(.018f, .52f), new Vector2(72f, 148f));
            AnchorFixed(next.transform as RectTransform, new Vector2(.982f, .52f), new Vector2(72f, 148f));
            AnchorFixed(galleryCounter.rectTransform, new Vector2(.265f, .14f), new Vector2(150f, 44f));
            galleryCounter.alignment = TextAlignmentOptions.Center;
        }

        private void RefreshNavigationState()
        {
            bool canNavigate = galleryOrder.Count > 1;
            if (previous != null) previous.interactable = canNavigate;
            if (next != null) next.interactable = canNavigate;
        }

        public void ShowProgress(RemoteContentDownloadProgress progress)
        {
            if (progress == null) return;
            displayedProgress = progress;
            displayingError = false;
            displayingStatus = false;
            retry.gameObject.SetActive(false);
            statusTitle.text = RemoteContentLocalization.Text(progress.HasKnownSize
                ? RemoteContentText.Downloading : RemoteContentText.Preparing);
            retainedProgressFill = progress.HasKnownSize ? (float)progress.Progress01 : 0f;
            SetFillAmount(retainedProgressFill);
            percent.text = progress.HasKnownSize ? Math.Round(progress.Progress01 * 100d) + "%" : "—";
            // Keep byte/rate measurements internal: show players completion, packages, and ETA.
            statusDetail.text = FormatPackages(progress);
            packageStats.text = string.Empty;
            progressStats.text = progress.EstimatedRemaining.HasValue
                ? RemoteContentLocalization.Text(RemoteContentText.Remaining) + " " +
                  FormatRemaining(progress.EstimatedRemaining.Value)
                : RemoteContentLocalization.EstimatingTime();
        }

        public void ShowStatus(RemoteContentText title, RemoteContentText detail)
        {
            displayedProgress = null;
            displayingError = false;
            displayingStatus = true;
            displayedStatusTitle = title;
            displayedStatusDetail = detail;
            retry.gameObject.SetActive(false);
            statusTitle.text = RemoteContentLocalization.Text(title);
            statusDetail.text = RemoteContentLocalization.Text(detail);
            progressStats.text = string.Empty;
            percent.text = retainedProgressFill > 0f ? Math.Round(retainedProgressFill * 100d) + "%" : string.Empty;
            SetFillAmount(retainedProgressFill);
        }

        public void ShowError(Action onRetry)
        {
            retryAction = onRetry;
            displayedProgress = null;
            displayingError = true;
            displayingStatus = false;
            statusTitle.text = RemoteContentLocalization.Text(RemoteContentText.Error);
            statusDetail.text = string.Empty;
            progressStats.text = string.Empty;
            percent.text = string.Empty;
            SetFillAmount(retainedProgressFill);
            percent.text = retainedProgressFill > 0f ? Math.Round(retainedProgressFill * 100d) + "%" : string.Empty;
            retry.gameObject.SetActive(true);
        }

        private void Update()
        {
            RefreshScreenLayout(false);
            AnimateProgressBar();
            if (galleryOrder.Count > 1 && Time.unscaledTime >= nextSlideAt) ChangeSlide(1);
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            RefreshLocalizedUi();
            if (displayingError) ShowError(retryAction);
            else if (displayedProgress != null) ShowProgress(displayedProgress);
            else if (displayingStatus) ShowStatus(displayedStatusTitle, displayedStatusDetail);
        }

        private void RefreshLocalizedUi()
        {
            previousLabel.text = "‹";
            nextLabel.text = "›";
            previous.gameObject.name = LocalText("Предыдущий слайд", "Previous slide", "Önceki slayt", "Vorherige Folie");
            next.gameObject.name = LocalText("Следующий слайд", "Next slide", "Sonraki slayt", "Nächste Folie");
            retryLabel.text = RemoteContentLocalization.Text(RemoteContentText.Retry);
            if (galleryOrder.Count > 0) ApplyGalleryCopy(galleryItems[galleryOrder[galleryPosition]]);
        }

        private void RefreshScreenLayout(bool force)
        {
            int width = Screen.width;
            int height = Screen.height;
            Rect safeArea = Screen.safeArea;
            if (!force && width == lastScreenWidth && height == lastScreenHeight && safeArea == lastSafeArea) return;
            lastScreenWidth = width;
            lastScreenHeight = height;
            lastSafeArea = safeArea;
            tabletLayout = IsTabletOrDesktop();
            if (canvasScaler != null)
                canvasScaler.referenceResolution = tabletLayout ? new Vector2(1600f, 900f) : new Vector2(1280f, 720f);
            ApplySafeArea(safeFrame, safeArea, width, height);
            if (galleryPanel != null)
            {
                float safeAspect = safeArea.width / Mathf.Max(1f, safeArea.height);
                float galleryTop = Mathf.Clamp(1f - safeAspect * DlsHeaderBottomPerWidth - .02f, .65f, .88f);
                Place(galleryPanel, .055f, .205f, .945f, galleryTop);
            }
            ApplyAdaptiveTypography();
        }

        private void ApplyAdaptiveTypography()
        {
            if (galleryTitle == null || galleryDescription == null) return;
            galleryTitle.fontSizeMax = 42f;
            galleryTitle.fontSizeMin = tabletLayout ? 34f : 32f;
            galleryDescription.enableAutoSizing = true;
            galleryDescription.fontSizeMax = tabletLayout ? 30f : 32f;
            galleryDescription.fontSizeMin = 28f;
            galleryDescription.fontSize = galleryDescription.fontSizeMax;
            statusTitle.fontSize = tabletLayout ? 34f : 32f;
            statusDetail.fontSize = tabletLayout ? 26f : 27f;
            progressStats.fontSize = tabletLayout ? 24f : 25f;
            packageStats.fontSize = tabletLayout ? 22f : 23f;
            percent.fontSize = tabletLayout ? 42f : 40f;
            previousLabel.fontSize = nextLabel.fontSize = tabletLayout ? 46f : 44f;
            Vector2 arrowSize = tabletLayout ? new Vector2(80f, 156f) : new Vector2(72f, 148f);
            if (previous != null) (previous.transform as RectTransform).sizeDelta = arrowSize;
            if (next != null) (next.transform as RectTransform).sizeDelta = arrowSize;
        }

        private static bool IsTabletOrDesktop()
        {
#if UNITY_ANDROID || UNITY_IOS
            float dpi = Screen.dpi;
            if (dpi >= 120f && dpi <= 1000f)
            {
                float diagonalPixels = Mathf.Sqrt(Screen.width * (float)Screen.width + Screen.height * (float)Screen.height);
                return diagonalPixels / dpi >= 7.2f;
            }
            return Mathf.Min(Screen.width, Screen.height) >= 1200;
#else
            return true;
#endif
        }

        private void OnDestroy()
        {
            AppSettings.OnLanguageChanged -= OnLanguageChanged;
            for (int i = 0; i < galleryTextures.Length; i++) ReleaseTexture(i);
        }

        private void ReleaseTexture(int index)
        {
            if (galleryImages[index] != null) galleryImages[index].texture = null;
            if (galleryTextures[index] != null) Destroy(galleryTextures[index]);
            galleryTextures[index] = null;
        }

        private void SetFillAmount(float amount)
        {
            RectTransform rect = fill.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(Mathf.Clamp01(amount), 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void AnimateProgressBar()
        {
            if (fill == null || progressSheen == null) return;
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 1.25f);
            fill.color = Color.Lerp(new Color(.20f, .39f, .50f, 1f),
                new Color(.34f, .57f, .66f, 1f), pulse * .34f);

            float phase = Mathf.Repeat(Time.unscaledTime, 4.5f) / 4.5f;
            float travel = Mathf.SmoothStep(-.18f, 1.18f, phase);
            float visible = Mathf.SmoothStep(0f, .18f, phase) *
                            (1f - Mathf.SmoothStep(.72f, 1f, phase));
            RectTransform rect = progressSheen.rectTransform;
            rect.anchorMin = new Vector2(travel - .10f, -.18f);
            rect.anchorMax = new Vector2(travel + .10f, 1.18f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Color sheen = progressSheen.color;
            sheen.a = .13f * visible;
            progressSheen.color = sheen;
        }

        private static bool ShouldUseCardShell(GalleryItem item) =>
            item != null && !item.emblem && !item.station && !item.cutout;

        private static GameLanguage ResolveGalleryLanguage()
        {
            if (AppSettings.I != null && AppSettings.I.HasLanguagePreference) return AppSettings.I.Language;
            switch (Application.systemLanguage)
            {
                case SystemLanguage.Russian: return GameLanguage.Russian;
                case SystemLanguage.Turkish: return GameLanguage.Turkish;
                case SystemLanguage.German: return GameLanguage.German;
                default: return GameLanguage.English;
            }
        }

        private static string LocalText(string ru, string en, string tr, string de)
        {
            return Pick(ResolveGalleryLanguage(), ru, en, tr, de);
        }

        private static string Pick(GameLanguage language, string ru, string en, string tr, string de)
        {
            switch (language)
            {
                case GameLanguage.English: return string.IsNullOrEmpty(en) ? ru : en;
                case GameLanguage.Turkish: return string.IsNullOrEmpty(tr) ? en : tr;
                case GameLanguage.German: return string.IsNullOrEmpty(de) ? en : de;
                default: return string.IsNullOrEmpty(ru) ? en : ru;
            }
        }

        private static string FormatPackages(RemoteContentDownloadProgress progress)
        {
            if (progress == null || progress.TotalPackages <= 0) return string.Empty;
            string counts = progress.CompletedPackages + " / " + progress.TotalPackages;
            switch (ResolveGalleryLanguage())
            {
                case GameLanguage.English:
                    return "Packages: " + counts + " · " + progress.RemainingPackages + " remaining";
                case GameLanguage.Turkish:
                    return "Paketler: " + counts + " · " + progress.RemainingPackages + " kaldı";
                case GameLanguage.German:
                    return "Pakete: " + counts + " · " + progress.RemainingPackages + " übrig";
                default:
                    return "Пакеты: " + counts + " · осталось " + progress.RemainingPackages;
            }
        }

        private static string FormatRemaining(TimeSpan remaining)
        {
            return remaining.TotalHours >= 1d
                ? string.Format("{0:0}:{1:00}:{2:00}", (int)remaining.TotalHours, remaining.Minutes, remaining.Seconds)
                : string.Format("{0}:{1:00}", (int)remaining.TotalMinutes, remaining.Seconds);
        }

        private static RectTransform RectNode(Transform parent, string name)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static Image ImageNode(Transform parent, string name, Color color)
        {
            Image image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image))
                .GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = color;
            return image;
        }

        private static TMP_Text TextNode(Transform parent, string name, float size, FontStyles style,
            TextAlignmentOptions alignment, Color color)
        {
            TMP_Text text = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            text.transform.SetParent(parent, false);
            text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = color;
            text.overflowMode = TextOverflowModes.Ellipsis;
            return text;
        }

        private static Button ButtonNode(Transform parent, string name, out TMP_Text label)
        {
            Image surface = ImageNode(parent, name, new Color(.16f, .22f, .20f, 1f));
            AddOutline(surface.gameObject, new Color(.55f, .42f, .24f, 1f), new Vector2(2f, -2f));
            Button button = surface.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.02f, 1f);
            colors.pressedColor = new Color(.78f, .78f, .72f, 1f);
            button.colors = colors;
            label = TextNode(surface.transform, "Label", 22f, FontStyles.Bold,
                TextAlignmentOptions.Center, new Color(.91f, .83f, .62f, 1f));
            Stretch(label.rectTransform);
            return button;
        }

        private static void ApplyBareArrow(Button button)
        {
            if (button == null) return;
            button.image.overrideSprite = null;
            button.image.sprite = null;
            button.image.color = Color.clear;
            foreach (Outline outline in button.GetComponents<Outline>()) outline.enabled = false;
            button.transition = Selectable.Transition.None;
        }

        private static void AddOutline(GameObject target, Color color, Vector2 distance)
        {
            Outline outline = target.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = distance;
            outline.useGraphicAlpha = true;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rect, float xMin, float yMin, float xMax, float yMax)
        {
            rect.anchorMin = new Vector2(xMin, yMin);
            rect.anchorMax = new Vector2(xMax, yMax);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void AnchorFixed(RectTransform rect, Vector2 anchor, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
        }

        private static void ApplySafeArea(RectTransform rect, Rect safeArea, int screenWidth, int screenHeight)
        {
            if (rect == null || screenWidth <= 0 || screenHeight <= 0) return;
            if (safeArea.width <= 0f || safeArea.height <= 0f)
                safeArea = new Rect(0f, 0f, screenWidth, screenHeight);
            rect.anchorMin = new Vector2(safeArea.xMin / screenWidth, safeArea.yMin / screenHeight);
            rect.anchorMax = new Vector2(safeArea.xMax / screenWidth, safeArea.yMax / screenHeight);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) != null) return;
            GameObject eventSystem = new GameObject("FullContentEventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            InputSystemUIInputModule input = eventSystem.AddComponent<InputSystemUIInputModule>();
            input.AssignDefaultActions();
#else
            eventSystem.AddComponent<StandaloneInputModule>();
#endif
            PersistentObjectUtility.DontDestroyOnLoad(eventSystem);
        }
    }
}
