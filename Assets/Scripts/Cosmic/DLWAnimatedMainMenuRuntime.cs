using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// Landscape-first animated presentation layer for the DynastyLegacy main scene.
    /// It delegates real actions to CosmicMainPrototype so profile, navigation and
    /// account authority remain owned by the existing systems.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DLWAnimatedMainMenuRuntime : MonoBehaviour
    {
        private const string SceneName = "DynastyLegacy";
        private const string WorldSceneName = "DynastyLegacyWorld";
        private const string RuntimeName = "DLWAnimatedMainMenuRuntime";
        private const string LegacyCanvasName = "DynastyLegacyMainCanvas";
        private const string PendingCosmicFocusKey = "Symbiosis.Cosmic.PendingFocus.v1";
        private const string StartupCharacterSelectionKey = "DynastyLegacy.RequireCharacterSelection";
        private const int AnimatedCanvasOrder = 31000;
        private const bool UseAuthoredSlogans = true;
        private readonly Dictionary<TMP_Text, string> menuTextKeys = new Dictionary<TMP_Text, string>();
        private static TMP_FontAsset menuSans;
        private Material titleGlintMaterial;
        private static readonly int TitleSweepId = Shader.PropertyToID("_Sweep");
        private static readonly int TitleStrengthId = Shader.PropertyToID("_Strength");
        private TMP_Text typedPhraseLead, typedPhraseEnding, projectTagline;
        private float phraseTypingStarted;
        private bool taglineRevealRequested;
        private Canvas animatedCanvas;
        private TMP_Text entryLabel;
        private RectTransform welcomeDialogue;
        private Image welcomeOverlay;
        private Button worldEntry;
        private TMP_Text creationMarker;
        private TMP_Text blackTabletGreeting, whiteTabletGreeting;
        private Image tabletGreetingOverlay;
        private Button dismissTabletGreeting;
        private TMP_Text blackGreeting, whiteGreeting;
        private Button blackGuide, whiteGuide;
        private Image blackGuideCard, whiteGuideCard;
        private bool changingGuide;
        private RectTransform safeAreaRoot;
        private RectTransform tabletFrame;
        private CanvasGroup tabletHome;
        private RectTransform settingsPage;
        private bool settingsPresentationActive;
        private float settingsHomeAlpha = 1f;
        private Vector2 settingsOriginPosition, settingsOriginSize;
        private bool settingsOriginValid;
        private bool menuRevealComplete;
        private readonly List<MenuRevealTarget> menuRevealTargets = new List<MenuRevealTarget>();
        private GameObject informationOverlay;
        private GameObject libraryPage;
        private GameObject newsPage;
        private Coroutine newsTransition;
        private GameObject dailyRewardsPage;
        private Coroutine dailyRewardsTransition;
        private GameObject shopPage;
        private bool shopViolitOpen;
        private Coroutine shopTransition;
        private bool shopPurchasePending;
        private TMP_Text shopPurchaseStatus;
        private TMP_Text shopBalance;
        private Button shopFreeBonus, shopAdBonus;
        private float nextBonusRefresh;
        private readonly System.Collections.Generic.List<Button> shopOffers = new System.Collections.Generic.List<Button>();
        private readonly System.Collections.Generic.List<string> shopProductIds = new System.Collections.Generic.List<string>();
        private readonly System.Collections.Generic.List<TMP_Text> shopOfferAmounts = new System.Collections.Generic.List<TMP_Text>();
        private readonly System.Collections.Generic.List<TMP_Text> shopOfferPrices = new System.Collections.Generic.List<TMP_Text>();
        private readonly System.Collections.Generic.List<TMP_Text> shopOfferStates = new System.Collections.Generic.List<TMP_Text>();
        private float nextShopRefresh;
        private Coroutine libraryTransition;
        private TMP_Text informationTitle;
        private TMP_Text informationBody;

        private Canvas legacyCanvas;
        private GraphicRaycaster legacyRaycaster;
        private bool legacyCanvasWasActive;
        private bool legacyRaycasterWasEnabled;
        private bool legacyCanvasOverrodeSorting;
        private int legacyCanvasSortingOrder;
        private Rect lastSafeArea = new Rect(-1f, -1f, -1f, -1f);
        private Vector2Int lastScreenSize = new Vector2Int(-1, -1);
        private bool planetActionPending;
        private bool characterPresentationActive;
        private float characterHomeAlpha = 1f;
        private RectTransform characterPage;
        private Vector2 characterOriginPosition, characterOriginSize;
        private bool characterOriginValid;

        private sealed class MenuRevealTarget
        {
            internal RectTransform Rect;
            internal CanvasGroup Group;
            internal Vector2 FinalPosition;
            internal float VerticalOffset;
            internal float Delay;
            internal float Duration;
        }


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
            if (!scene.IsValid() || !scene.isLoaded ||
                !string.Equals(scene.name, SceneName, StringComparison.Ordinal))
                return;

            if (FindAnyObjectByType<DLWAnimatedMainMenuRuntime>(FindObjectsInactive.Include) != null)
                return;

            GameObject host = new GameObject(RuntimeName);
            SceneManager.MoveGameObjectToScene(host, scene);
            host.AddComponent<DLWAnimatedMainMenuRuntime>();
        }

        private void Awake()
        {
            SceneOrientationPolicy.ApplyLandscapeOnly();
            EnsureEventSystem();
            CaptureAndLowerLegacyCanvas();
            BuildVisuals();
            AppSettings.OnLanguageChanged += RefreshMenuLanguage;
        }

        private IEnumerator Start()
        {
            // The scene-authored prototype normally exists before AfterSceneLoad,
            // but retry for two frames to remain safe with additive/test loading.
            for (int i = 0; i < 2 && legacyCanvas == null; i++)
            {
                yield return null;
                CaptureAndLowerLegacyCanvas();
            }

            ApplySafeArea(true);
            yield return DLWPostLoginTransition.RevealReadyMenu();
            while(EntryMainTransitionFx.IsTransitionActive)yield return null;
            yield return AnimateMenuReveal();
            if (!DLWOnlineCharacterRosterService.HasSnapshot &&
                !string.IsNullOrEmpty(ProfileService.GetCurrentSessionToken()))
                yield return DLWOnlineCharacterRosterService.Refresh(null);
        }

        private void Update()
        {
            FitMenuStage();
            if (characterPresentationActive && characterPage != null)
                FitCharacterSelectionHost(characterPage.parent as RectTransform);
            if (settingsPresentationActive && (settingsPage == null || !settingsPage.gameObject.activeInHierarchy))
                ResetSettingsPresentation();
            if (tabletHome != null)
            {
                bool homeVisible = true;
                foreach (Transform child in tabletFrame)
                    if (child != tabletHome.transform && child.gameObject.activeSelf)
                    {
                        homeVisible = false;
                        break;
                    }
                tabletHome.alpha = characterPresentationActive ? characterHomeAlpha : settingsPresentationActive ? settingsHomeAlpha : homeVisible ? 1f : 0f;
                tabletHome.interactable = tabletHome.blocksRaycasts = !characterPresentationActive && !settingsPresentationActive && homeVisible && menuRevealComplete;
            }
            if (Screen.width != lastScreenSize.x || Screen.height != lastScreenSize.y ||
                Screen.safeArea != lastSafeArea)
                ApplySafeArea(true);

            if (informationOverlay != null && informationOverlay.activeSelf && IsCancelPressed())
                informationOverlay.SetActive(false);
            if (shopPage != null && shopPage.activeSelf && shopViolitOpen && Time.unscaledTime >= nextShopRefresh)
            {
                nextShopRefresh = Time.unscaledTime + .5f;
                RefreshShopOffers();
                if (!shopPurchasePending && !ViolitShopBonusService.Busy && Time.unscaledTime >= nextBonusRefresh)
                {
                    nextBonusRefresh = Time.unscaledTime + 20f;
                    ViolitShopBonusService.Refresh();
                }
            }
            if (shopPage != null && shopPage.activeSelf && IsCancelPressed())
                BackFromShop();
            if (libraryPage != null && libraryPage.activeSelf && IsCancelPressed())
                CloseLibrary();
            if (dailyRewardsPage != null && dailyRewardsPage.activeSelf && IsCancelPressed())
                CloseDailyRewards();
            if (newsPage != null && newsPage.activeSelf && IsCancelPressed())
                CloseNews();
        }

        private void LateUpdate()
        {
            // Legacy section teardown can promote its base canvas again.
            // Section overlays have their own canvas and keep their order.
            if (legacyCanvas != null && legacyCanvas.sortingOrder >= AnimatedCanvasOrder)
                legacyCanvas.sortingOrder = 100;
        }

        private static bool IsCancelPressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        private void OnDestroy()
        {
            AppSettings.OnLanguageChanged -= RefreshMenuLanguage;
            if (titleGlintMaterial != null) Destroy(titleGlintMaterial);
            DLWOnlineCharacterRosterService.Changed -= RefreshEntryLabel;
            if (legacyCanvas != null)
            {
                legacyCanvas.overrideSorting = legacyCanvasOverrodeSorting;
                legacyCanvas.sortingOrder = legacyCanvasSortingOrder;
                legacyCanvas.gameObject.SetActive(legacyCanvasWasActive);
            }

            if (legacyRaycaster != null)
                legacyRaycaster.enabled = legacyRaycasterWasEnabled;

        }

        private void CaptureAndLowerLegacyCanvas()
        {
            if (legacyCanvas != null)
                return;

            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include);
            for (int i = 0; i < canvases.Length; i++)
            {
                Canvas candidate = canvases[i];
                if (candidate == null || !string.Equals(candidate.name, LegacyCanvasName, StringComparison.Ordinal))
                    continue;

                legacyCanvas = candidate;
                legacyCanvasWasActive = candidate.gameObject.activeSelf;
                legacyCanvasOverrodeSorting = candidate.overrideSorting;
                legacyCanvasSortingOrder = candidate.sortingOrder;
                legacyRaycaster = candidate.GetComponent<GraphicRaycaster>();
                legacyRaycasterWasEnabled = legacyRaycaster != null && legacyRaycaster.enabled;

                // Preserve the live prototype and all of its UnityEvents. Only its
                // presentation and base raycast layer move behind the new menu.
                candidate.gameObject.SetActive(true);
                candidate.overrideSorting = true;
                candidate.sortingOrder = 100;
                if (legacyRaycaster != null)
                    legacyRaycaster.enabled = false;
                return;
            }
        }

        private void BuildVisuals()
        {
            GameObject canvasObject = new GameObject(
                "DLWAnimatedMainMenuCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);

            animatedCanvas = canvasObject.GetComponent<Canvas>();
            animatedCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            animatedCanvas.overrideSorting = true;
            animatedCanvas.sortingOrder = AnimatedCanvasOrder;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            Stretch(canvasRect);

            Image deepSpace = CreateImage(canvasRect, "DeepSpace", null, new Color(0.003f, 0.007f, 0.022f, 1f));
            Stretch(deepSpace.rectTransform);
            deepSpace.raycastTarget = true;

            Material vectorMaterial = global::DownloadedResources.Load<Material>("DynastyLegacy/Materials/dlw_station_vector_ui");
            if (vectorMaterial != null)
            {
                // The auth flow retains these values across the scene load. Setting
                // the endpoint again makes direct scene entry deterministic without
                // rewinding a transition that is already in progress.
                if(!DLWPostLoginTransition.HasCover)
                {
                    DLWEntryCosmosV26.SetCompactProgress(1f);
                    DLWEntryCosmosV26.SetConstructionProgress(1f);
                    DLWEntryCosmosV26.SetFormSceneProgress(1f);
                    DLWEntryCosmosV26.SetMainMenuProgress(1f);
                }
                RectTransform cosmos = DLWEntryCosmosV26.Attach(canvasRect, vectorMaterial).Root;
                cosmos.SetSiblingIndex(deepSpace.transform.GetSiblingIndex() + 1);
            }

            safeAreaRoot = CreateRect(canvasRect, "SafeArea16x9");
            Stretch(safeAreaRoot);
            ApplySafeArea(true);

            tabletFrame = CreateRect(safeAreaRoot, "MainMenuStage");
            SetCentered(tabletFrame, new Vector2(1500f,720f), Vector2.zero);
            FitMenuStage();
            RectTransform frame = CreateRect(tabletFrame, "TabletHome");
            Stretch(frame);
            tabletHome = frame.gameObject.AddComponent<CanvasGroup>();
            tabletHome.interactable = false;
            tabletHome.blocksRaycasts = false;

            CreateMenuHeader(frame);
            CreatePrimaryAction(frame);

            CreateMenuSection(frame, "ProfileLauncher", "profile", "dlw.hud.profile", 0, () =>
                FindAnyObjectByType<CosmicMainPrototype>()?.OpenDynastyProfile(tabletFrame));
            CreateMenuSection(frame, "LibraryLauncher", "book", "dlw.main.library", 1, () => OpenLibrary(tabletFrame));
            CreateMenuSection(frame, "DailyRewardsLauncher", "daily-rewards", "dlw.daily_rewards.title", 2, OpenDailyRewards);
            CreateMenuSection(frame, "NewsLauncher", "news", "dlw.news.title", 3, OpenNews);
            CreateMenuSection(frame, "ShopLauncher", "shop-premium", "shop.title", 4, () => OpenShop(tabletFrame));
            CreateMenuSection(frame, "EconomyLauncher", "wallet", "dlw.hud.wallet", 5,
                () => DLWImperialWalletWindow.OpenTablet(tabletFrame));

            Image helpGlyph = CreateCornerAction(frame, "HelpLauncher", "help", .91f, () =>
                ShowInformation(GameLocalization.Text("dlw.main.help"), GameLocalization.Text("dlw.main.help_body")));
            Image settingsGlyph = CreateCornerAction(frame, "SettingsLauncher", "settings-hub", .966f, () =>
                FindAnyObjectByType<CosmicMainPrototype>()?.OpenDynastySettings(tabletFrame));
            AddRevealTarget(helpGlyph.rectTransform.parent as RectTransform, .11f, 26f);
            AddRevealTarget(settingsGlyph.rectTransform.parent as RectTransform, .17f, 26f);
            StartCoroutine(AnimateSettingsGear(settingsGlyph.rectTransform));

            // This is deliberately a solid modal layer: the guide's arrival message should
            // read as a destination, not as another translucent legacy tablet over the menu.
            tabletGreetingOverlay = CreateImage(safeAreaRoot, "TabletGreetingOverlay", null, new Color(.004f, .009f, .016f, .965f));
            Stretch(tabletGreetingOverlay.rectTransform);
            tabletGreetingOverlay.raycastTarget = true;
            DLWGameplayModalGuard.Attach(tabletGreetingOverlay.gameObject);
            Image greetingPanel = CreateImage(tabletGreetingOverlay.rectTransform, "TabletGreeting", null, Color.white);
            SetAnchors(greetingPanel.rectTransform, new Vector2(.10f, .105f), new Vector2(.90f, .895f), Vector2.zero, Vector2.zero);
            ApplyGuideSurface(greetingPanel, "panel-shell", new Color(.045f, .095f, .12f, 1f));
            TMP_Text arrivalTitle = DLWObjectWindowUi.Label(greetingPanel.rectTransform, "ArrivalTitle",
                GameLocalization.Text("dlw.main.guide_welcome_title"), 52f, new Vector2(.13f, .82f), new Vector2(.87f, .93f));
            arrivalTitle.alignment = TextAlignmentOptions.Center;
            arrivalTitle.fontStyle = FontStyles.Bold;
            arrivalTitle.fontSizeMin = 34f;
            menuTextKeys[arrivalTitle] = "dlw.main.guide_welcome_title";
            blackTabletGreeting = CreateGuideGreetingSpeaker(greetingPanel.rectTransform, "Black Yang",
                ProfileAvatarResources.GetDeveloperSprite());
            whiteTabletGreeting = CreateGuideGreetingSpeaker(greetingPanel.rectTransform, "White Yin",
                ProfileAvatarResources.GetWhiteYinSprite());
            dismissTabletGreeting = DLWObjectWindowUi.Button(greetingPanel.rectTransform, "Continue", GameLocalization.Text("dlw.main.guide_continue"), () =>
            {
                tabletGreetingOverlay.gameObject.SetActive(false);
                EventSystem.current?.SetSelectedGameObject(worldEntry.gameObject);
            }, new Vector2(.32f, .075f), new Vector2(.68f, .18f));
            ApplyGuideActionStyle(dismissTabletGreeting, false);
            menuTextKeys[dismissTabletGreeting.GetComponentInChildren<TMP_Text>(true)] = "dlw.main.guide_continue";
            tabletGreetingOverlay.gameObject.SetActive(false);

            welcomeOverlay = CreateImage(safeAreaRoot, "WelcomeOverlay", null, Color.clear);
            Stretch(welcomeOverlay.rectTransform);
            welcomeOverlay.raycastTarget = true;
            DLWGameplayModalGuard.Attach(welcomeOverlay.gameObject);
            // Guide selection is a full-screen main-menu destination.  It intentionally uses
            // CharacterSelectionV01 shell assets rather than the sector-34 copper palette.
            welcomeOverlay.color = new Color(.004f, .009f, .016f, .97f);
            Image dialogue = CreateImage(welcomeOverlay.rectTransform, "WelcomeDialogue", null, Color.white);
            welcomeDialogue = dialogue.rectTransform;
            SetAnchors(welcomeDialogue, new Vector2(.025f, .035f), new Vector2(.975f, .965f), Vector2.zero, Vector2.zero);
            ApplyGuideSurface(dialogue, "panel-shell", new Color(.045f, .095f, .12f, 1f));
            TMP_Text guideLabel = DLWObjectWindowUi.Label(welcomeDialogue, "GuideChoice",
                GameLocalization.Text("dlw.main.choose_guide"), 62f,
                new Vector2(.16f, .84f), new Vector2(.84f, .95f));
            guideLabel.alignment = TextAlignmentOptions.Center;
            guideLabel.fontStyle = FontStyles.Bold;
            guideLabel.color = new Color(.98f, .84f, .55f);
            guideLabel.fontSizeMin = 38f;
            menuTextKeys[guideLabel] = "dlw.main.choose_guide";
            blackGreeting = CreateGuideChoiceCard(welcomeDialogue, "BlackYang", "Black Yang",
                ProfileAvatarResources.GetDeveloperSprite(), "dlw.main.welcome_black", .075f, .485f,
                out blackGuide, out blackGuideCard, () => SelectGuide(1));
            whiteGreeting = CreateGuideChoiceCard(welcomeDialogue, "WhiteYin", "White Yin",
                ProfileAvatarResources.GetWhiteYinSprite(), "dlw.main.welcome_white", .515f, .925f,
                out whiteGuide, out whiteGuideCard, () => SelectGuide(2));
            TMP_Text guideHint = DLWObjectWindowUi.Label(welcomeDialogue, "GuideHint",
                GameLocalization.Text("dlw.main.guide_hint"), 30f,
                new Vector2(.12f, .045f), new Vector2(.88f, .105f));
            guideHint.alignment = TextAlignmentOptions.Center;
            guideHint.fontSizeMin = 22f;
            menuTextKeys[guideHint] = "dlw.main.guide_hint";
            RefreshEntryLabel();
            DLWOnlineCharacterRosterService.Changed += RefreshEntryLabel;
            CreateInformationOverlay(safeAreaRoot);
            RefreshWelcomeOverlay();
        }

        private void RefreshMenuLanguage(GameLanguage language)
        {
            foreach (var binding in menuTextKeys)
                if (binding.Key != null) binding.Key.text = GameLocalization.Text(binding.Value);
            LayoutSlogan();
            phraseTypingStarted = Time.unscaledTime;
            RefreshEntryLabel();
        }

        private void LayoutSlogan()
        {
            if (typedPhraseLead == null || typedPhraseEnding == null) return;
            PlaceMenu(typedPhraseLead.rectTransform,76f,184f,700f,44f);
            PlaceMenu(typedPhraseEnding.rectTransform,72f,230f,740f,88f);
        }

        private void FitMenuStage()
        {
            if (tabletFrame == null || safeAreaRoot == null) return;
            float scale = Mathf.Min(safeAreaRoot.rect.width / 1500f, safeAreaRoot.rect.height / 720f);
            if (scale > 0f) tabletFrame.localScale = Vector3.one * scale;
        }
        private static void PlaceMenu(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0,1);
            rect.pivot = new Vector2(0,1);
            rect.anchoredPosition = new Vector2(x,-y);
            rect.sizeDelta = new Vector2(width,height);
        }
        private static TMP_Text CreateMenuText(Transform parent, string name, string value, float size,
            FontStyles style, TextAlignmentOptions alignment)
        {
            TMP_Text text = CreateText(parent,name,value,size,style,alignment);
            if (menuSans == null)
            {
                Font source = global::DownloadedResources.Load<Font>("DynastyLegacy/FirstPageV08/FirstPageSans");
                if (source != null)
                {
                    menuSans = TMP_FontAsset.CreateFontAsset(source);
                    menuSans.name = "Main Menu Liberation Sans Runtime";
                    menuSans.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                    LocalizedTextStyle.EnsureRuntimeFallbacks(menuSans);
                }
            }
            if (menuSans != null) { text.font = menuSans; text.fontSharedMaterial = menuSans.material; }
            text.fontSize = size;
            return text;
        }

        private void CreateMenuHeader(RectTransform parent)
        {
            RectTransform header = CreateRect(parent, "MenuCopy");
            PlaceMenu(header, -44, 0, 1500, 390);
            AddRevealTarget(header, .02f, 34f);

            RectTransform dls = CreateRect(header, "DLSWordmark");
            PlaceMenu(dls, 75, 48, 167.746325f, 81.744402f);
            Image dlsArt = dls.gameObject.AddComponent<Image>();
            // The source SVG uses a full-screen viewport; this exact raster crop
            // preserves its authored letters without shrinking them into that margin.
            dlsArt.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/WideLogoV05/dls-compact");
            dlsArt.preserveAspect = true;
            dlsArt.raycastTarget = false;
            StartCoroutine(AnimateHorizontalTitle(header, dlsArt));
            RectTransform taglineWindow = CreateRect(header,"ProjectTaglineWindow");
            PlaceMenu(taglineWindow,75,132,1244.047619f,54);
            taglineWindow.gameObject.AddComponent<RectMask2D>();
            projectTagline = CreateMenuText(taglineWindow, "ProjectTagline",
                GameLocalization.Text("dlw.main.post_login.gateway"), 28f, FontStyles.Normal, TextAlignmentOptions.Center);
            PlaceMenu(projectTagline.rectTransform, 0, 0, 1244.047619f, 54);
            projectTagline.textWrappingMode = TextWrappingModes.NoWrap;
            menuTextKeys[projectTagline] = "dlw.main.post_login.gateway";
            projectTagline.color = new Color(.82f,.80f,.68f);
            projectTagline.maxVisibleCharacters = int.MaxValue;
            if (UseAuthoredSlogans) DLWMenuAuthoredLettering.Attach(projectTagline, "gateway", 38f, true);
            StartCoroutine(AnimateProjectTagline());

            TMP_Text lead = CreateMenuText(header, "PhraseLead", GameLocalization.Text("dlw.main.post_login.lead"), 32f,
                FontStyles.Normal, TextAlignmentOptions.Left);
            PlaceMenu(lead.rectTransform, 76, 205, 700, 70);
            typedPhraseLead = lead;
            menuTextKeys[lead] = "dlw.main.post_login.lead";
            lead.color = new Color(.79f, .85f, .85f,.80f);
            lead.enableAutoSizing = true;
            lead.fontSizeMin = 30f;
            lead.fontSizeMax = 32f;
            if (UseAuthoredSlogans) DLWMenuAuthoredLettering.Attach(lead, "lead", 40f, false);

            TMP_Text ending = CreateMenuText(header, "PhraseEnding", GameLocalization.Text("dlw.main.post_login.legacy"), 68f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            PlaceMenu(ending.rectTransform, 72, 205, 740, 70);
            typedPhraseEnding = ending;
            menuTextKeys[ending] = "dlw.main.post_login.legacy";
            ending.color = new Color(.94f, .81f, .56f,.88f);
            ending.enableAutoSizing = true;
            ending.fontSizeMin = 60f;
            ending.fontSizeMax = 68f;
            if (UseAuthoredSlogans) DLWMenuAuthoredLettering.Attach(ending, "legacy", 76f, false);
            LayoutSlogan();
            phraseTypingStarted = Time.unscaledTime;
            typedPhraseLead.maxVisibleCharacters = 0;
            typedPhraseEnding.maxVisibleCharacters = 0;
            StartCoroutine(AnimateTypedPhrase());

            Image marker = CreateImage(header,"PhraseOpeningAccent",null,new Color(.72f,.62f,.42f,.65f));
            PlaceMenu(marker.rectTransform,62,195,3,24);
            marker.raycastTarget = false;
            Image rule = CreateImage(header, "CopyRule", null, new Color(.72f, .62f, .42f, .48f));
            PlaceMenu(rule.rectTransform, 76, 335, 180, 1.5f);
            rule.raycastTarget = false;


        }

        private IEnumerator AnimateTypedPhrase()
        {
            while (typedPhraseLead != null && typedPhraseEnding != null)
            {
                float elapsed = Mathf.Max(0,Time.unscaledTime-phraseTypingStarted-.35f);
                int leadLength = typedPhraseLead.text.Length;
                int visibleLead = Mathf.Min(leadLength,Mathf.FloorToInt(elapsed/.045f));
                if (typedPhraseLead.maxVisibleCharacters != visibleLead) typedPhraseLead.maxVisibleCharacters = visibleLead;
                float endingTime = elapsed-leadLength*.045f-.16f;
                int visibleEnding = Mathf.Clamp(Mathf.FloorToInt(endingTime/.065f),0,typedPhraseEnding.text.Length);
                if (typedPhraseEnding.maxVisibleCharacters != visibleEnding) typedPhraseEnding.maxVisibleCharacters = visibleEnding;
                yield return null;
            }
        }

        private IEnumerator AnimateProjectTagline()
        {
            // Title sends a completion event only; the caption owns its motion
            // and hold clock. Its position never follows moving title letters.
            projectTagline.color = new Color(.82f,.80f,.68f,0f);
            while (projectTagline != null)
            {
                while (!taglineRevealRequested && projectTagline != null) yield return null;
                if (projectTagline == null) yield break;
                taglineRevealRequested = false;
                float started = Time.unscaledTime;
                while (projectTagline != null && Time.unscaledTime-started < 6.1f)
                {
                    float elapsed = Time.unscaledTime-started;
                    float exit = TitleEase((elapsed-5f)/1.1f);
                    projectTagline.color = new Color(.82f,.80f,.68f,TitleEase(elapsed/.65f)*(1f-exit)*.78f);
                    yield return null;
                }
                if (projectTagline != null) projectTagline.color = new Color(.82f,.80f,.68f,0f);
            }
        }

        private IEnumerator AnimateHorizontalTitle(RectTransform header, Image compact)
        {
            RectTransform clip = CreateRect(header, "HorizontalTitleReveal");
            PlaceMenu(clip,75,48,58.753789f,81.744402f);
            clip.gameObject.AddComponent<RectMask2D>();
            Image full = CreateImage(clip,"FullTitle",global::DownloadedResources.Load<Sprite>("DynastyLegacy/WideLogoV05/title-full"),Color.white);
            PlaceMenu(full.rectTransform,0,0,1244.047619f,81.744402f);
            var initials = new Image[2];
            initials[0] = CreateImage(header,"MovingL",global::DownloadedResources.Load<Sprite>("DynastyLegacy/WideLogoV05/title-l"),Color.white);
            initials[1] = CreateImage(header,"MovingS",global::DownloadedResources.Load<Sprite>("DynastyLegacy/WideLogoV05/title-s"),Color.white);
            if (full.sprite == null || initials[0].sprite == null || initials[1].sprite == null)
            {
                Destroy(clip.gameObject);
                foreach (Image letter in initials) Destroy(letter.gameObject);
                yield break;
            }
            Shader titleShader = global::DownloadedResources.Load<Shader>("DynastyLegacy/UI/MainMenuTitleGlint");
            if (titleShader != null && titleShader.isSupported)
            {
                titleGlintMaterial = new Material(titleShader) { hideFlags = HideFlags.HideAndDontSave };
                full.material = titleGlintMaterial;
                titleGlintMaterial.SetFloat(TitleStrengthId,0f);
            }
            float started = Time.unscaledTime;
            bool titleWasFullyOpen = false;
            while (compact != null)
            {
                if (characterPresentationActive)
                {
                    clip.gameObject.SetActive(false);
                    foreach (Image letter in initials) letter.gameObject.SetActive(false);
                    compact.enabled = false;
                    started = Time.unscaledTime;
                    titleWasFullyOpen = false;
                    yield return null;
                    continue;
                }
                float cycle = Mathf.Repeat(Time.unscaledTime-started,24f);
                // Full expansion at6.24s, warm sweep6.7..9.5s, then fold at9.9s.
                const float reverseAt = 9.9f;
                float local = cycle <= reverseAt ? cycle-2.5f : 3.74f-(cycle-reverseAt)/1.5f;
                if (titleGlintMaterial != null)
                {
                    float sweep = (cycle-6.7f)/2.8f;
                    bool shining = sweep >= 0f && sweep <= 1f;
                    titleGlintMaterial.SetFloat(TitleSweepId,Mathf.Lerp(-.18f,1.18f,Mathf.Clamp01(sweep)));
                    titleGlintMaterial.SetFloat(TitleStrengthId,shining ? .30f : 0f);
                }
                bool expanded = local > 0f;
                bool titleFullyOpen = local >= 3.74f;
                if (titleFullyOpen && !titleWasFullyOpen) taglineRevealRequested = true;
                titleWasFullyOpen = titleFullyOpen;
                clip.gameObject.SetActive(expanded);
                foreach (Image letter in initials) letter.gameObject.SetActive(expanded);
                compact.enabled = !expanded;
                if (expanded)
                {
                    float dynasty = TitleEase(local/1.2f);
                    float legacy = TitleEase((local-1.2f)/1.2f);
                    float symbiosis = TitleEase((local-2.54f)/1.2f);
                    float l = Mathf.Lerp(57.050781f,417.237052f,dynasty);
                    float ss = Mathf.Lerp(Mathf.Lerp(103.883511f,464.069783f,dynasty),797.007920f,legacy);
                    // S travels at the leading edge and becomes the LAST S in
                    // SYMBIOSIS, leaving the other letters behind as it moves.
                    ss = Mathf.Lerp(ss,1180.184805f,symbiosis);
                    float width = Mathf.Lerp(58.753789f,417.237052f,dynasty);
                    // The moving S is the reveal edge for LEGACY. A separate
                    // interpolated mask lagged behind S by almost a whole glyph,
                    // making the emerging letters look detached from it.
                    float legacyEdge = TitleEase((local-1.2f)/.12f);
                    width = Mathf.Lerp(width,ss,legacyEdge);
                    // Close the final glyph only after the travelling S reaches
                    // its final slot; the same edge retraces on collapse.
                    width += 52.793260f * TitleEase((symbiosis-.96f)/.04f);
                    clip.sizeDelta = new Vector2(width,81.744402f);
                    for (int i = 0; i < initials.Length; i++)
                    {
                        float x = i == 0 ? l : ss;
                        float glyphWidth = i == 0 ? 48.535739f : 52.793260f;
                        PlaceMenu(initials[i].rectTransform,75+x,48,glyphWidth,81.744402f);
                        // Keep the complete moving initial opaque. A mask crossing
                        // its leading edge is not evidence that the replacement
                        // glyph is fully present (especially during reverse travel).
                        float destination = i == 0 ? 417.237052f : 1180.184805f;
                        bool aligned = Mathf.Abs(x-destination) <= .1f;
                        bool replacementComplete = width >= destination+glyphWidth-.01f;
                        initials[i].color = Color.white;
                        initials[i].enabled = !(aligned && replacementComplete);
                    }
                }
                yield return null;
            }
        }
        private static float TitleEase(float value)
        {
            value = Mathf.Clamp01(value);
            return value*value*(3f-2f*value);
        }

        private void CreatePrimaryAction(RectTransform parent)
        {
            RectTransform actionRoot = CreateRect(parent, "PrimaryActionGroup");
            PlaceMenu(actionRoot, 22, 391, 647, 184);
            AddRevealTarget(actionRoot, .23f, 30f);

            Sprite actionShell = global::DownloadedResources.Load<Sprite>("DynastyLegacy/PostLoginV01/main-action-shell");
            Image buttonImage = CreateImage(actionRoot, "WorldEntry", actionShell,
                actionShell != null ? Color.white : new Color(.70f, .53f, .28f, 1f));
            PlaceMenu(buttonImage.rectTransform, 0, 0, 583, 120);
            buttonImage.preserveAspect = actionShell != null;
            worldEntry = buttonImage.gameObject.AddComponent<Button>();
            worldEntry.targetGraphic = buttonImage;
            ColorBlock colors = worldEntry.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.pressedColor = new Color(.82f, .82f, .82f, 1f);
            colors.selectedColor = colors.highlightedColor;
            worldEntry.colors = colors;
            worldEntry.onClick.AddListener(OpenCapitalWorld);
            DLWStationClickSound.Bind(worldEntry);
            if (actionShell == null)
            {
                AddPanelEdges(buttonImage.rectTransform, new Color(.94f, .76f, .40f, 1f), 3f);
                Image highlight = CreateImage(buttonImage.rectTransform, "Highlight", null, new Color(1f, .93f, .72f, .78f));
                SetAnchors(highlight.rectTransform, new Vector2(.04f, .91f), new Vector2(.96f, .94f), Vector2.zero, Vector2.zero);
                highlight.raycastTarget = false;
            }

            entryLabel = CreateMenuText(buttonImage.rectTransform, "Label", GameLocalization.Text("dlw.home.activity.start"),
                39f, FontStyles.Normal, TextAlignmentOptions.Left);
            PlaceMenu(entryLabel.rectTransform, 60, 20, 410, 80);
            entryLabel.color = new Color(.025f, .11f, .15f);
            entryLabel.enableAutoSizing = true;
            entryLabel.fontSizeMin = 32f;
            entryLabel.fontSizeMax = 39f;
            entryLabel.textWrappingMode = TextWrappingModes.NoWrap;

            TMP_Text arrow = CreateMenuText(buttonImage.rectTransform, "Arrow", "→", 58f,
                FontStyles.Normal, TextAlignmentOptions.Center);
            PlaceMenu(arrow.rectTransform, 475, 20, 75, 80);
            arrow.color = new Color(.05f, .20f, .25f);

            creationMarker = CreateMenuText(buttonImage.rectTransform, "CreationMarker", "!", 35f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(creationMarker.rectTransform, new Vector2(.91f, .68f), new Vector2(.99f, 1.12f), Vector2.zero, Vector2.zero);
            creationMarker.color = new Color(.08f, .20f, .22f);

            RectTransform hint = CreateRect(actionRoot, "PeriodicStartHint");
            PlaceMenu(hint,0,120,647,96);
            CanvasGroup hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
            hintGroup.alpha = 0f;
            hintGroup.interactable = hintGroup.blocksRaycasts = false;
            Image vertical = CreateImage(hint,"ConnectorFromButton",null,new Color(.74f,.66f,.45f,.8f));
            PlaceMenu(vertical.rectTransform,28,0,1.5f,20);
            vertical.raycastTarget = false;
            Image horizontal = CreateImage(hint,"ConnectorToText",null,new Color(.74f,.66f,.45f,.8f));
            PlaceMenu(horizontal.rectTransform,28,20,30,1.5f);
            horizontal.raycastTarget = false;
            TMP_Text continuation = CreateMenuText(hint,"ContinueLine",GameLocalization.Text("dlw.main.post_login.continue"),32f,
                FontStyles.Normal,TextAlignmentOptions.Left);
            PlaceMenu(continuation.rectTransform,70,5,560,84);
            menuTextKeys[continuation] = "dlw.main.post_login.continue";
            continuation.enableAutoSizing = false;
            continuation.fontSize = 32f;
            continuation.textWrappingMode = TextWrappingModes.Normal;
            StartCoroutine(AnimateStartHint(hintGroup,vertical.rectTransform,horizontal.rectTransform,continuation));


        }

        private IEnumerator AnimateStartHint(CanvasGroup group, RectTransform vertical, RectTransform horizontal, TMP_Text label)
        {
            float started = Time.unscaledTime;
            while (group != null)
            {
                float elapsed = Time.unscaledTime-started-2.5f;
                float phase = elapsed < 0 ? -1f : Mathf.Repeat(elapsed,12f);
                float visible = phase < 0 ? 0f : TitleEase(phase/.3f)*(1f-TitleEase((phase-5.2f)/.65f));
                group.alpha = visible;
                vertical.localScale = new Vector3(1,TitleEase(phase/.32f),1);
                horizontal.localScale = new Vector3(TitleEase((phase-.24f)/.32f),1,1);
                float textAlpha = TitleEase((phase-.45f)/.45f);
                label.color = new Color(.73f,.81f,.83f,textAlpha);
                yield return null;
            }
        }

        private void CreateMenuSection(RectTransform parent, string name, string icon, string labelKey, int slot,
            UnityEngine.Events.UnityAction action)
        {
            Sprite sectionShell = global::DownloadedResources.Load<Sprite>("DynastyLegacy/PostLoginV01/section-shell");
            Image panel = CreateImage(parent, name, sectionShell,
                sectionShell != null ? Color.white : new Color(.045f, .12f, .15f, .96f));
            PlaceMenu(panel.rectTransform, 22 + slot * 232, 602, 222, 94);
            panel.preserveAspect = sectionShell != null;
            Button button = panel.gameObject.AddComponent<Button>();
            button.targetGraphic = panel;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
            colors.pressedColor = new Color(.78f, .78f, .78f, 1f);
            colors.selectedColor = colors.highlightedColor;
            button.colors = colors;
            button.onClick.AddListener(action);
            DLWStationClickSound.Bind(button);
            if (sectionShell == null)
                AddPanelEdges(panel.rectTransform, new Color(.40f, .55f, .57f, .92f), 2f);

            Image accent = CreateImage(panel.rectTransform, "Accent", null, new Color(.88f, .70f, .37f, .9f));
            SetAnchors(accent.rectTransform, new Vector2(.08f, .18f), new Vector2(.085f, .82f), Vector2.zero, Vector2.zero);
            accent.raycastTarget = false;

            Image glyph = CreateImage(panel.rectTransform, "ActionIcon",
                global::DownloadedResources.Load<Sprite>("DynastyLegacy/PostLoginV01/icon-" + slot), Color.white);
            PlaceMenu(glyph.rectTransform, 14, 25, 44, 44);
            glyph.preserveAspect = true;
            glyph.raycastTarget = false;

            string sectionKey = slot == 2 ? "main.info.rewards.title" : slot == 4 ? "main.info.shop.title" : labelKey;
            string sectionName = GameLocalization.Text(sectionKey);
            TMP_Text label = CreateMenuText(panel.rectTransform, "Label", sectionName, 24f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            PlaceMenu(label.rectTransform, 65, 20, 151, 54);
            menuTextKeys[label] = sectionKey;
            label.color = new Color(.94f, .96f, .93f);
            label.enableAutoSizing = true;
            label.fontSizeMin = 22f;
            label.fontSizeMax = 24f;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.textWrappingMode = TextWrappingModes.NoWrap;

            AddRevealTarget(panel.rectTransform, .43f + slot * .075f, 24f);
        }

        private static Image CreateCornerAction(RectTransform parent, string name, string icon, float anchorX,
            UnityEngine.Events.UnityAction action)
        {
            Sprite shell = global::DownloadedResources.Load<Sprite>("DynastyLegacy/PostLoginV01/corner-shell");
            Image surface = CreateImage(parent, name, shell, Color.white);
            SetAnchored(surface.rectTransform, new Vector2(anchorX, 1f), new Vector2(66f, 66f),
                new Vector2(0f, -30f), new Vector2(.5f, 1f));
            Button button = surface.gameObject.AddComponent<Button>();
            button.targetGraphic = surface;
            if (action != null) button.onClick.AddListener(action);
            DLWStationClickSound.Bind(button);
            Image glyph = CreateImage(surface.rectTransform, "ActionIcon",
                global::DownloadedResources.Load<Sprite>("DynastyLegacy/PostLoginV01/" + (icon == "help" ? "help-glyph" : "settings-glyph")), Color.white);
            SetAnchors(glyph.rectTransform, new Vector2(.20f, .20f), new Vector2(.80f, .80f), Vector2.zero, Vector2.zero);
            glyph.preserveAspect = true;
            glyph.raycastTarget = false;
            return glyph;
        }

        private static void AddPanelEdges(RectTransform parent, Color color, float thickness)
        {
            Image top = CreateImage(parent, "TopEdge", null, color);
            SetAnchors(top.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -thickness), Vector2.zero);
            Image bottom = CreateImage(parent, "BottomEdge", null, color * new Color(1f, 1f, 1f, .72f));
            SetAnchors(bottom.rectTransform, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, thickness));
            Image left = CreateImage(parent, "LeftEdge", null, color);
            SetAnchors(left.rectTransform, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, new Vector2(thickness, 0f));
            Image right = CreateImage(parent, "RightEdge", null, color);
            SetAnchors(right.rectTransform, new Vector2(1f, 0f), Vector2.one, new Vector2(-thickness, 0f), Vector2.zero);
            top.raycastTarget = bottom.raycastTarget = left.raycastTarget = right.raycastTarget = false;
        }

        private void AddRevealTarget(RectTransform rect, float delay, float verticalOffset)
        {
            if (rect == null) return;
            CanvasGroup group = rect.GetComponent<CanvasGroup>();
            if (group == null) group = rect.gameObject.AddComponent<CanvasGroup>();
            Vector2 finalPosition = rect.anchoredPosition;
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            rect.anchoredPosition = finalPosition + Vector2.down * verticalOffset;
            menuRevealTargets.Add(new MenuRevealTarget
            {
                Rect = rect,
                Group = group,
                FinalPosition = finalPosition,
                VerticalOffset = verticalOffset,
                Delay = delay,
                Duration = .48f
            });
        }

        private IEnumerator AnimateMenuReveal()
        {
            yield return null;
            float started = Time.unscaledTime;
            float end = 0f;
            for (int i = 0; i < menuRevealTargets.Count; i++)
                end = Mathf.Max(end, menuRevealTargets[i].Delay + menuRevealTargets[i].Duration);

            while (Time.unscaledTime - started < end)
            {
                float elapsed = Time.unscaledTime - started;
                for (int i = 0; i < menuRevealTargets.Count; i++)
                {
                    MenuRevealTarget target = menuRevealTargets[i];
                    if (target.Rect == null || target.Group == null) continue;
                    float progress = Mathf.Clamp01((elapsed - target.Delay) / target.Duration);
                    float eased = 1f - Mathf.Pow(1f - progress, 3f);
                    target.Group.alpha = eased;
                    target.Rect.anchoredPosition = Vector2.Lerp(target.FinalPosition + Vector2.down * target.VerticalOffset,
                        target.FinalPosition, eased);
                }
                yield return null;
            }

            for (int i = 0; i < menuRevealTargets.Count; i++)
            {
                MenuRevealTarget target = menuRevealTargets[i];
                if (target.Rect == null || target.Group == null) continue;
                target.Rect.anchoredPosition = target.FinalPosition;
                target.Group.alpha = 1f;
                target.Group.interactable = true;
                target.Group.blocksRaycasts = true;
            }
            menuRevealComplete = true;
            if (tabletHome != null)
                tabletHome.interactable = tabletHome.blocksRaycasts = true;
            EventSystem.current?.SetSelectedGameObject(worldEntry != null ? worldEntry.gameObject : null);
        }

        private IEnumerator AnimateSettingsGear(RectTransform gear)
        {
            const float interval = 5f;
            const float duration = 1.1f;
            float nextTurn = Time.unscaledTime + interval;
            while (gear != null)
            {
                while (gear != null && Time.unscaledTime < nextTurn)
                    yield return null;
                if (gear == null) yield break;
                nextTurn = Time.unscaledTime + interval;
                if (tabletHome == null || !tabletHome.interactable)
                    continue;

                float degrees = UnityEngine.Random.value < .5f ? -360f : 360f;
                float started = Time.unscaledTime;
                while (gear != null && Time.unscaledTime - started < duration)
                {
                    if (tabletHome == null || !tabletHome.interactable) break;
                    float progress = Mathf.Clamp01((Time.unscaledTime - started) / duration);
                    gear.localRotation = Quaternion.Euler(0f, 0f,
                        degrees * Mathf.SmoothStep(0f, 1f, progress));
                    yield return null;
                }
                if (gear != null) gear.localRotation = Quaternion.identity;
            }
        }

        private void OpenDailyRewards()
        {
            if (dailyRewardsTransition != null ||
                (dailyRewardsPage != null && dailyRewardsPage.activeSelf)) return;
            if (dailyRewardsPage == null)
            {
                Image page = CreateImage(tabletFrame, "DailyRewardsPage", null, Color.white);
                dailyRewardsPage = page.gameObject;
                Stretch(page.rectTransform);
                ApplyTabletScreen(page);
                DLWGameplayModalGuard.Attach(dailyRewardsPage);
                TMP_Text title = CreateText(page.transform, "Title",
                    GameLocalization.Text("dlw.daily_rewards.title"), 42f, FontStyles.Bold, TextAlignmentOptions.Center);
                SetAnchors(title.rectTransform, new Vector2(.12f, .87f), new Vector2(.88f, .98f), Vector2.zero, Vector2.zero);
                Button close = DLWObjectWindowUi.Button(page.rectTransform, "Back", "", CloseDailyRewards,
                    Vector2.zero, Vector2.one);
                DLWCharacterSwitcherRuntime.CharacterActionIcon(close, "close", new Vector2(.917f, .856f),
                    new Vector2(.987f, .966f), new Color(1f, .78f, .35f));
                LayoutTabletCorner((RectTransform)close.transform.parent, tabletFrame.rect.height);
                Image gift = CreateImage(page.transform, "DailyRewardsIllustration",
                    DLWPhoneHudStyle.GetIcon("daily-rewards"), Color.white);
                SetAnchors(gift.rectTransform, new Vector2(.35f, .38f), new Vector2(.65f, .8f), Vector2.zero, Vector2.zero);
                gift.preserveAspect = true;
                gift.raycastTarget = false;
                TMP_Text subtitle = CreateText(page.transform, "Subtitle",
                    GameLocalization.Text("dlw.daily_rewards.subtitle"), 30f, FontStyles.Normal, TextAlignmentOptions.Center);
                SetAnchors(subtitle.rectTransform, new Vector2(.12f, .25f), new Vector2(.88f, .38f), Vector2.zero, Vector2.zero);
                TMP_Text pending = CreateText(page.transform, "PendingRewards",
                    GameLocalization.Text("dlw.daily_rewards.pending"), 25f, FontStyles.Normal, TextAlignmentOptions.Center);
                pending.color = new Color(.64f, .75f, .8f);
                SetAnchors(pending.rectTransform, new Vector2(.12f, .13f), new Vector2(.88f, .25f), Vector2.zero, Vector2.zero);
            }
            dailyRewardsPage.SetActive(true);
            dailyRewardsPage.transform.SetAsLastSibling();
            dailyRewardsTransition = StartCoroutine(TransitionDailyRewards(true));
        }

        private void CloseDailyRewards()
        {
            if (dailyRewardsTransition == null && dailyRewardsPage != null && dailyRewardsPage.activeSelf)
                dailyRewardsTransition = StartCoroutine(TransitionDailyRewards(false));
        }

        private IEnumerator TransitionDailyRewards(bool opening)
        {
            yield return AnimateTabletPage((RectTransform)dailyRewardsPage.transform, opening);
            if (!opening) dailyRewardsPage.SetActive(false);
            dailyRewardsTransition = null;
        }

        private void OpenNews()
        {
            if (newsTransition != null ||
                (newsPage != null && newsPage.activeSelf)) return;
            if (newsPage == null)
            {
                Image page = CreateImage(tabletFrame, "NewsPage", null, Color.white);
                newsPage = page.gameObject;
                Stretch(page.rectTransform);
                ApplyTabletScreen(page);
                DLWGameplayModalGuard.Attach(newsPage);
                TMP_Text title = CreateText(page.transform, "Title",
                    GameLocalization.Text("dlw.news.title"), 42f, FontStyles.Bold, TextAlignmentOptions.Center);
                SetAnchors(title.rectTransform, new Vector2(.12f, .87f), new Vector2(.88f, .98f), Vector2.zero, Vector2.zero);
                Button close = DLWObjectWindowUi.Button(page.rectTransform, "Back", "", CloseNews,
                    Vector2.zero, Vector2.one);
                DLWCharacterSwitcherRuntime.CharacterActionIcon(close, "close", new Vector2(.917f, .856f),
                    new Vector2(.987f, .966f), new Color(1f, .78f, .35f));
                LayoutTabletCorner((RectTransform)close.transform.parent, tabletFrame.rect.height);
                Image newsIcon = CreateImage(page.transform, "NewsIllustration",
                    DLWPhoneHudStyle.GetIcon("news"), Color.white);
                SetAnchors(newsIcon.rectTransform, new Vector2(.35f, .38f), new Vector2(.65f, .8f), Vector2.zero, Vector2.zero);
                newsIcon.preserveAspect = true;
                newsIcon.raycastTarget = false;
                TMP_Text pending = CreateText(page.transform, "PendingRewards",
                    GameLocalization.Text("dlw.news.pending"), 25f, FontStyles.Normal, TextAlignmentOptions.Center);
                pending.color = new Color(.64f, .75f, .8f);
                SetAnchors(pending.rectTransform, new Vector2(.12f, .13f), new Vector2(.88f, .25f), Vector2.zero, Vector2.zero);
            }
            newsPage.SetActive(true);
            newsPage.transform.SetAsLastSibling();
            newsTransition = StartCoroutine(TransitionNews(true));
        }

        private void CloseNews()
        {
            if (newsTransition == null && newsPage != null && newsPage.activeSelf)
                newsTransition = StartCoroutine(TransitionNews(false));
        }

        private IEnumerator TransitionNews(bool opening)
        {
            yield return AnimateTabletPage((RectTransform)newsPage.transform, opening);
            if (!opening) newsPage.SetActive(false);
            newsTransition = null;
        }

        private void OpenShop(RectTransform tablet)
        {
            ShowShopPage(tablet, false);
            shopTransition = StartCoroutine(OpenShopPage());
        }

        private IEnumerator OpenShopPage()
        {
            yield return AnimateTabletPage((RectTransform)shopPage.transform, true);
            shopTransition = null;
        }

        private void BackFromShop()
        {
            if (shopTransition != null || shopPurchasePending) return;
            if (shopViolitOpen) shopTransition = StartCoroutine(SwitchShopPage(false));
            else if (shopPage != null) shopTransition = StartCoroutine(CloseShopPage());
        }

        private void ShowShopPage(RectTransform tablet, bool violit)
        {
            if (shopPage != null)
            {
                shopPage.SetActive(false);
                Destroy(shopPage);
            }
            shopOffers.Clear();
            shopProductIds.Clear();
            shopOfferAmounts.Clear();
            shopOfferPrices.Clear();
            shopOfferStates.Clear();
            shopPurchaseStatus = null;
            shopBalance = null;
            shopFreeBonus = shopAdBonus = null;
            shopViolitOpen = violit;
            Image page = CreateImage(tablet, "TabletShopPage", null, new Color(.025f, .05f, .08f, 1f));
            shopPage = page.gameObject;
            Stretch(page.rectTransform);
            global::MahjongGame.DLWAccountMenuStyle.Surface(page, "panel-shell");
            DLWGameplayModalGuard.Attach(shopPage);
            Image logo = global::MahjongGame.DLWAccountMenuStyle.HeaderLogo(page.rectTransform);
            if (logo != null)
            {
                logo.gameObject.name = "ShopDLSLogo";
                SetAnchors(logo.rectTransform, new Vector2(.035f, .85f), new Vector2(.145f, .95f),
                    Vector2.zero, Vector2.zero);
            }
            TMP_Text title = CreateText(page.transform, "Title",
                GameLocalization.Text(violit ? "dlw.tablet.shop.violit" : "main.info.shop.title"),
                38f, FontStyles.Bold, TextAlignmentOptions.Left);
            global::MahjongGame.DLWAccountMenuStyle.Text(title, 38f,
                global::MahjongGame.DLWAccountMenuStyle.Ivory);
            SetAnchors(title.rectTransform, new Vector2(.16f, .84f), new Vector2(.56f, .95f), Vector2.zero, Vector2.zero);
            Button back = DLWObjectWindowUi.Button(page.rectTransform, "Back", "", BackFromShop,
                Vector2.zero, Vector2.one);
            global::MahjongGame.DLWAccountMenuStyle.Surface(back.image, "row-shell");
            Image backIcon = DLWPhoneHudStyle.Icon(back.image.rectTransform, "back",
                new Color(1f, .78f, .35f), 36f, 0f, "BackIcon");
            SetAnchors(backIcon.rectTransform, new Vector2(.18f, .18f), new Vector2(.82f, .82f),
                Vector2.zero, Vector2.zero);
            LayoutTabletCorner((RectTransform)back.transform, tablet.rect.height);
            if (!violit)
            {
                Button section = DLWObjectWindowUi.Button(page.rectTransform, "ViolitSection",
                    GameLocalization.Text("dlw.tablet.shop.violit"), () => { if (shopTransition == null) shopTransition = StartCoroutine(SwitchShopPage(true)); },
                    new Vector2(.10f, .25f), new Vector2(.90f, .72f));
                global::MahjongGame.DLWAccountMenuStyle.Surface(section.image, "card-shell");
                Image sectionIcon = CreateImage(section.transform, "ViolitIcon",
                    global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/HudPolished/dlw_currency_violit_v1"), Color.white);
                SetAnchors(sectionIcon.rectTransform, new Vector2(.07f, .22f), new Vector2(.25f, .82f),
                    Vector2.zero, Vector2.zero);
                sectionIcon.preserveAspect = true;
                sectionIcon.raycastTarget = false;
                TMP_Text sectionLabel = section.GetComponentInChildren<TMP_Text>();
                sectionLabel.margin = Vector4.zero;
                sectionLabel.alignment = TextAlignmentOptions.Left;
                global::MahjongGame.DLWAccountMenuStyle.Text(sectionLabel, 40f,
                    global::MahjongGame.DLWAccountMenuStyle.Ivory);
                SetAnchors(sectionLabel.rectTransform, new Vector2(.31f, .53f), new Vector2(.94f, .82f),
                    Vector2.zero, Vector2.zero);
                TMP_Text description = CreateText(section.transform, "ViolitDescription",
                    GameLocalization.Text("main.info.shop.body"), 23f, FontStyles.Normal,
                    TextAlignmentOptions.TopLeft);
                description.textWrappingMode = TextWrappingModes.Normal;
                global::MahjongGame.DLWAccountMenuStyle.Text(description, 23f,
                    global::MahjongGame.DLWAccountMenuStyle.Muted);
                SetAnchors(description.rectTransform, new Vector2(.31f, .18f), new Vector2(.94f, .52f),
                    Vector2.zero, Vector2.zero);
            }
            else
            {
                Image balancePill = CreateImage(page.transform, "ViolitBalancePill", null, Color.white);
                global::MahjongGame.DLWAccountMenuStyle.Surface(balancePill, "row-shell");
                SetAnchors(balancePill.rectTransform, new Vector2(.59f, .855f), new Vector2(.88f, .94f),
                    Vector2.zero, Vector2.zero);
                shopBalance = CreateText(balancePill.transform, "ViolitBalance", "", 22f,
                    FontStyles.Bold, TextAlignmentOptions.Center);
                global::MahjongGame.DLWAccountMenuStyle.Text(shopBalance, 22f,
                    global::MahjongGame.DLWAccountMenuStyle.Ivory);
                Stretch(shopBalance.rectTransform, new Vector2(12f, 5f), new Vector2(-12f, -5f));
                string[] ids = { OzAmetistShopService.ProductSmall, OzAmetistShopService.ProductMedium,
                    OzAmetistShopService.ProductBig, OzAmetistShopService.ProductLegend };
                for (int i = 0; i < ids.Length; i++)
                {
                    string id = ids[i];
                    float left = .055f + i * .225f;
                    Button offer = DLWObjectWindowUi.Button(page.rectTransform, "ViolitOffer_" + id,
                        "", () => PurchaseShopViolit(id), new Vector2(left, .38f), new Vector2(left + .21f, .75f));
                    global::MahjongGame.DLWAccountMenuStyle.Surface(offer.image, "card-shell");
                    TMP_Text amount = offer.GetComponentInChildren<TMP_Text>();
                    amount.gameObject.name = "Amount";
                    amount.margin = Vector4.zero;
                    amount.alignment = TextAlignmentOptions.Center;
                    global::MahjongGame.DLWAccountMenuStyle.Text(amount, 30f,
                        global::MahjongGame.DLWAccountMenuStyle.Ivory);
                    SetAnchors(amount.rectTransform, new Vector2(.08f, .73f), new Vector2(.92f, .95f),
                        Vector2.zero, Vector2.zero);
                    Image art = CreateImage(offer.transform, "ViolitCoin",
                        global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/HudPolished/dlw_currency_violit_v1"), Color.white);
                    art.preserveAspect = true;
                    art.raycastTarget = false;
                    SetAnchors(art.rectTransform, new Vector2(.28f, .32f), new Vector2(.72f, .74f), Vector2.zero, Vector2.zero);
                    TMP_Text price = CreateText(offer.transform, "Price", "", 23f, FontStyles.Bold,
                        TextAlignmentOptions.Center);
                    global::MahjongGame.DLWAccountMenuStyle.Text(price, 23f,
                        global::MahjongGame.DLWAccountMenuStyle.Copper);
                    SetAnchors(price.rectTransform, new Vector2(.08f, .15f), new Vector2(.92f, .32f),
                        Vector2.zero, Vector2.zero);
                    TMP_Text state = CreateText(offer.transform, "Availability", "", 15f, FontStyles.Normal,
                        TextAlignmentOptions.Center);
                    global::MahjongGame.DLWAccountMenuStyle.Text(state, 15f,
                        global::MahjongGame.DLWAccountMenuStyle.Muted);
                    state.textWrappingMode = TextWrappingModes.Normal;
                    state.overflowMode = TextOverflowModes.Ellipsis;
                    state.enableAutoSizing = true;
                    state.fontSizeMin = 11f;
                    SetAnchors(state.rectTransform, new Vector2(.06f, .02f), new Vector2(.94f, .15f),
                        Vector2.zero, Vector2.zero);
                    shopOffers.Add(offer);
                    shopProductIds.Add(id);
                    shopOfferAmounts.Add(amount);
                    shopOfferPrices.Add(price);
                    shopOfferStates.Add(state);
                }
                shopFreeBonus = DLWObjectWindowUi.Button(page.rectTransform, "FreeViolit", "",
                    () => ClaimShopBonus(false), new Vector2(.055f, .17f), new Vector2(.49f, .33f));
                shopAdBonus = DLWObjectWindowUi.Button(page.rectTransform, "AdViolit", "",
                    () => ClaimShopBonus(true), new Vector2(.51f, .17f), new Vector2(.945f, .33f));
                global::MahjongGame.DLWAccountMenuStyle.Surface(shopFreeBonus.image, "row-shell");
                global::MahjongGame.DLWAccountMenuStyle.Surface(shopAdBonus.image, "row-shell");
                global::MahjongGame.DLWAccountMenuStyle.Text(shopFreeBonus.GetComponentInChildren<TMP_Text>(), 21f,
                    global::MahjongGame.DLWAccountMenuStyle.Ivory);
                global::MahjongGame.DLWAccountMenuStyle.Text(shopAdBonus.GetComponentInChildren<TMP_Text>(), 21f,
                    global::MahjongGame.DLWAccountMenuStyle.Ivory);
                TMP_Text freeLabel = shopFreeBonus.GetComponentInChildren<TMP_Text>();
                TMP_Text adLabel = shopAdBonus.GetComponentInChildren<TMP_Text>();
                freeLabel.textWrappingMode = adLabel.textWrappingMode = TextWrappingModes.Normal;
                freeLabel.enableAutoSizing = adLabel.enableAutoSizing = true;
                freeLabel.fontSizeMin = adLabel.fontSizeMin = 13f;
                nextBonusRefresh = Time.unscaledTime + 20f;
                ViolitShopBonusService.Refresh();
                shopPurchaseStatus = CreateText(page.transform, "PurchaseStatus", "", 19f,
                    FontStyles.Normal, TextAlignmentOptions.Center);
                global::MahjongGame.DLWAccountMenuStyle.Text(shopPurchaseStatus, 19f,
                    global::MahjongGame.DLWAccountMenuStyle.Muted);
                SetAnchors(shopPurchaseStatus.rectTransform, new Vector2(.1f, .06f), new Vector2(.9f, .16f), Vector2.zero, Vector2.zero);
                RefreshShopOffers();
                MahjongGame.Monetization.MonetizationService.Ensure().RecoverPendingPurchases();
            }
        }

        private IEnumerator SwitchShopPage(bool violit)
        {
            yield return AnimateTabletPage((RectTransform)shopPage.transform, false);
            ShowShopPage(tabletFrame, violit);
            yield return AnimateTabletPage((RectTransform)shopPage.transform, true);
            shopTransition = null;
        }

        private IEnumerator CloseShopPage()
        {
            yield return AnimateTabletPage((RectTransform)shopPage.transform, false);
            shopPage.SetActive(false);
            shopTransition = null;
        }

        private void RefreshShopOffers()
        {
            bool ready = MahjongGame.Monetization.MonetizationService.Ensure().IsPurchasesReady;
            var bonus = ViolitShopBonusService.Current;
            bool bonusBusy = ViolitShopBonusService.Busy || shopPurchasePending;
            if (shopFreeBonus != null)
            {
                shopFreeBonus.GetComponentInChildren<TMP_Text>().text = GameLocalization.Text("dlw.tablet.shop.free_bonus") + "\n" +
                    GameLocalization.Text(bonus == null ? (ViolitShopBonusService.Unavailable ? "dlw.tablet.shop.unavailable" : "dlw.tablet.shop.bonus_loading") : bonus.freeAvailable
                        ? "dlw.tablet.shop.free_once" : "dlw.tablet.shop.free_done");
                shopFreeBonus.interactable = !bonusBusy && bonus?.freeAvailable == true;
            }
            if (shopAdBonus != null)
            {
                bool pending = !string.IsNullOrEmpty(bonus?.pendingAdTicket);
                bool adReady = MahjongGame.Monetization.MonetizationService.Ensure().CanShowViolitRewardedAd();
                shopAdBonus.GetComponentInChildren<TMP_Text>().text = GameLocalization.Text("dlw.tablet.shop.ad_bonus") + "\n" +
                    (bonus == null ? GameLocalization.Text(ViolitShopBonusService.Unavailable ? "dlw.tablet.shop.unavailable" : "dlw.tablet.shop.bonus_loading") :
                    pending && bonus.adVerified ? GameLocalization.Text("dlw.tablet.shop.ad_claim") :
                    string.Format(GameLocalization.Text("dlw.tablet.shop.ad_count"), bonus.adRemaining));
                shopAdBonus.interactable = !bonusBusy && bonus != null &&
                    ((pending && bonus.adVerified) || ((bonus.adRemaining > 0 || pending) && adReady));
            }
            if (shopBalance != null)
                shopBalance.text = GameLocalization.Text("dlw.tablet.shop.balance") + ": " +
                    (CurrencyService.I != null ? CurrencyService.I.GetOzAmetist().ToString("N0") : "—") + " VLT";
            for (int i = 0; i < shopOffers.Count; i++)
            {
                if (shopOffers[i] == null) continue;
                var product = OzAmetistShopService.GetProduct(shopProductIds[i]);
                bool available = ready && product != null && OzAmetistShopService.CanPurchase(shopProductIds[i]);
                if (i < shopOfferAmounts.Count && shopOfferAmounts[i] != null)
                    shopOfferAmounts[i].text = (product != null ? product.OzAmetistAmount.ToString() : "—") + " VLT";
                if (i < shopOfferPrices.Count && shopOfferPrices[i] != null)
                    shopOfferPrices[i].text = available && !string.IsNullOrWhiteSpace(product.LocalPrice)
                        ? product.LocalPrice : "—";
                if (i < shopOfferStates.Count && shopOfferStates[i] != null)
                    shopOfferStates[i].text = available ? string.Empty : GameLocalization.Text("dlw.tablet.shop.unavailable");
                shopOffers[i].interactable = !shopPurchasePending && !ViolitShopBonusService.Busy && available;
            }
        }

        private void ClaimShopBonus(bool ad)
        {
            if (shopPurchasePending || ViolitShopBonusService.Busy) return;
            if (shopPurchaseStatus != null) shopPurchaseStatus.text = GameLocalization.Text("dlw.tablet.shop.bonus_loading");
            void Complete(bool success, string error)
            {
                if (this == null) return;
                if (shopPurchaseStatus != null)
                    shopPurchaseStatus.text = success ? (ViolitShopBonusService.Current?.grantAmount > 0
                        ? "+" + ViolitShopBonusService.Current.grantAmount + " VLT" : GameLocalization.Text("dlw.tablet.shop.free_done")) :
                        GameLocalization.Text(error == "shop.violit.ad_not_verified" ? "dlw.tablet.shop.ad_pending" :
                        error == "shop.violit.ad_limit" ? "shop.ad_limit" :
                        error == "shop.free_claimed" ? "dlw.tablet.shop.free_done" :
                        error == "shop.purchase_auth_required" ? error : "dlw.tablet.shop.bonus_unavailable");
                RefreshShopOffers();
            }
            if (ad) ViolitShopBonusService.ClaimAd(Complete);
            else ViolitShopBonusService.ClaimFree(Complete);
            RefreshShopOffers();
        }

        private void PurchaseShopViolit(string id)
        {
            if (shopPurchasePending || ViolitShopBonusService.Busy || !OzAmetistShopService.CanPurchase(id)) return;
            shopPurchasePending = true;
            shopPurchaseStatus.text = GameLocalization.Text("shop.purchase_loading");
            RefreshShopOffers();
            OzAmetistShopService.TryPurchaseAmetistPackage(id, (success, amount, message) =>
            {
                if (this == null) return;
                shopPurchasePending = false;
                if (shopPurchaseStatus != null)
                    shopPurchaseStatus.text = success ? "+" + amount + " VLT" :
                        GameLocalization.Text(!string.IsNullOrEmpty(message) && message.StartsWith("shop.", System.StringComparison.Ordinal)
                            ? message : "dlw.tablet.shop.failed");
                RefreshShopOffers();
            });
        }

        private void OpenLibrary(RectTransform tablet)
        {
            if (libraryPage != null)
                Destroy(libraryPage);

            Image page = CreateImage(tablet, "LibraryPage", null, new Color(.025f, .05f, .08f, 1f));
            libraryPage = page.gameObject;
            Stretch(page.rectTransform);
            ApplyTabletScreen(page);
            DLWGameplayModalGuard.Attach(libraryPage);
            page.gameObject.AddComponent<DLWLibraryBrowser>().Build(page.rectTransform);
            Button close = DLWObjectWindowUi.Button(page.rectTransform,"LibraryClose","",CloseLibrary,new Vector2(.91f,.865f),new Vector2(.975f,.97f));
            close.image.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Sector34InformationV01/button");close.image.type=Image.Type.Sliced;close.image.color=Color.white;
            close.transform.Find("GlassSurface")?.gameObject.SetActive(false);
            var glyph=new GameObject("CloseGlyph",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWSector34CloseGlyph)).GetComponent<DLWSector34CloseGlyph>();
            glyph.transform.SetParent(close.transform,false);glyph.color=new Color(.71f,.56f,.38f);glyph.raycastTarget=false;glyph.rectTransform.anchorMin=glyph.rectTransform.anchorMax=new Vector2(.5f,.5f);glyph.rectTransform.sizeDelta=new Vector2(40,40);
            libraryTransition = StartCoroutine(TransitionLibrary(true));
        }

        private void CloseLibrary()
        {
            if (libraryTransition == null)
                libraryTransition = StartCoroutine(TransitionLibrary(false));
        }

        private System.Collections.IEnumerator TransitionLibrary(bool opening)
        {
            yield return AnimateTabletPage((RectTransform)libraryPage.transform, opening);
            if (!opening) libraryPage.SetActive(false);
            libraryTransition = null;
        }

        private void CreateInformationOverlay(RectTransform parent)
        {
            informationOverlay = new GameObject("LocalInformationOverlay",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            informationOverlay.transform.SetParent(parent, false);
            DLWGameplayModalGuard.Attach(informationOverlay);
            RectTransform overlayRect = informationOverlay.GetComponent<RectTransform>();
            Stretch(overlayRect);
            Image blocker = informationOverlay.GetComponent<Image>();
            blocker.color = new Color(0f, 0.006f, 0.02f, 0.88f);
            blocker.raycastTarget = true;

            Image window = CreateImage(overlayRect, "InformationWindow", null,
                new Color(0.018f, 0.045f, 0.085f, 0.99f));
            SetCentered(window.rectTransform, new Vector2(860f, 470f), Vector2.zero);

            Image accentLine = CreateImage(window.rectTransform, "AccentLine", null,
                new Color(0.32f, 0.9f, 1f, 0.95f));
            SetAnchors(accentLine.rectTransform, new Vector2(0f, 1f), Vector2.one,
                Vector2.zero, new Vector2(0f, 4f));
            accentLine.raycastTarget = false;

            informationTitle = CreateText(window.rectTransform, "Title", string.Empty, 28f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            SetAnchored(informationTitle.rectTransform, new Vector2(0f, 1f), new Vector2(700f, 52f),
                new Vector2(42f, -36f), new Vector2(0f, 1f));
            informationTitle.color = new Color(0.54f, 0.92f, 1f, 1f);

            informationBody = CreateText(window.rectTransform, "Body", string.Empty, 21f,
                FontStyles.Normal, TextAlignmentOptions.TopLeft);
            SetAnchors(informationBody.rectTransform, Vector2.zero, Vector2.one,
                new Vector2(44f, 92f), new Vector2(-44f, -112f));
            informationBody.color = new Color(0.82f, 0.89f, 0.95f, 1f);

            Button close = CreateTextButton(window.rectTransform, "Close", GameLocalization.Text("dlw.main.close"),
                () => informationOverlay.SetActive(false));
            SetAnchored(close.image.rectTransform, new Vector2(1f, 0f), new Vector2(220f, 58f),
                new Vector2(-38f, 28f), new Vector2(1f, 0f));

            informationOverlay.SetActive(false);
        }

        private void ShowInformation(string title, string body)
        {
            if (informationOverlay == null)
                return;

            informationTitle.text = title;
            informationBody.text = body;
            informationOverlay.SetActive(true);
            informationOverlay.transform.SetAsLastSibling();
        }

        private TMP_Text CreateWelcomeSpeaker(RectTransform parent, string name, Sprite sprite, float left, float right)
        {
            RectTransform speaker = CreateRect(parent, name + "Speaker");
            Stretch(speaker);
            RectTransform area = CreateRect(speaker, name + "PortraitArea");
            SetAnchors(area, new Vector2(left, .48f), new Vector2(right, .84f), Vector2.zero, Vector2.zero);
            RectTransform avatar = CreateRect(area, "Portrait");
            var square = avatar.gameObject.AddComponent<AspectRatioFitter>();
            square.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            square.aspectRatio = 1f;
            Image picture = CreateImage(avatar, "PictureWindow", sprite, Color.white);
            picture.preserveAspect = true;
            picture.raycastTarget = false;
            DLWDialoguePortraitFrame.Decorate(avatar);
            TMP_Text speakerName = DLWObjectWindowUi.Label(speaker, name, name, 49f,
                new Vector2(left, .385f), new Vector2(right, .48f));
            speakerName.alignment = TextAlignmentOptions.Center;
            speakerName.fontStyle = FontStyles.Bold;
            speakerName.fontSizeMin = 30f;
            TMP_Text greeting = DLWObjectWindowUi.Label(speaker, name + "Greeting", "", 41f,
                new Vector2(left + .02f, .21f), new Vector2(right - .02f, .38f));
            greeting.alignment = TextAlignmentOptions.Center;
            greeting.fontSizeMin = 25f;
            greeting.textWrappingMode = TextWrappingModes.Normal;
            return greeting;
        }

        private static Sprite GuideAsset(string assetName)
        {
            return global::DownloadedResources.Load<Sprite>("DynastyLegacy/CharacterSelectionV01/" + assetName);
        }

        private static void ApplyGuideSurface(Image surface, string assetName, Color fallback)
        {
            Sprite shell = GuideAsset(assetName);
            surface.sprite = shell;
            surface.type = shell != null && shell.border.sqrMagnitude > .001f ? Image.Type.Sliced : Image.Type.Simple;
            surface.color = shell != null ? Color.white : fallback;
            surface.raycastTarget = false;
        }

        private TMP_Text CreateGuideChoiceCard(RectTransform parent, string identifier, string guideName, Sprite portrait,
            string descriptionKey, float left, float right, out Button button, out Image card, UnityEngine.Events.UnityAction select)
        {
            card = CreateImage(parent, identifier + "Card", null, Color.white);
            SetAnchors(card.rectTransform, new Vector2(left, .17f), new Vector2(right, .76f), Vector2.zero, Vector2.zero);
            ApplyGuideSurface(card, "card-shell", new Color(.055f, .12f, .15f, 1f));

            Image portraitMount = CreateImage(card.rectTransform, "PortraitMount", GuideAsset("avatar-mount"), Color.white);
            SetAnchors(portraitMount.rectTransform, new Vector2(.065f, .25f), new Vector2(.405f, .83f), Vector2.zero, Vector2.zero);
            portraitMount.preserveAspect = true;
            portraitMount.raycastTarget = false;
            Image portraitImage = CreateImage(portraitMount.rectTransform, "Portrait", portrait, Color.white);
            SetAnchors(portraitImage.rectTransform, new Vector2(.11f, .11f), new Vector2(.89f, .89f), Vector2.zero, Vector2.zero);
            portraitImage.preserveAspect = true;
            portraitImage.raycastTarget = false;

            TMP_Text name = DLWObjectWindowUi.Label(card.rectTransform, "Name", guideName, 46f,
                new Vector2(.46f, .62f), new Vector2(.92f, .80f));
            name.fontStyle = FontStyles.Bold;
            name.fontSizeMin = 31f;
            name.color = new Color(.98f, .83f, .53f);
            name.alignment = TextAlignmentOptions.MidlineLeft;

            TMP_Text description = DLWObjectWindowUi.Label(card.rectTransform, "Description",
                GameLocalization.Text(descriptionKey), 29f, new Vector2(.46f, .28f), new Vector2(.92f, .60f));
            description.fontSizeMin = 21f;
            description.alignment = TextAlignmentOptions.TopLeft;
            description.textWrappingMode = TextWrappingModes.Normal;
            description.color = new Color(.79f, .86f, .87f);

            button = DLWObjectWindowUi.Button(card.rectTransform, "Select", guideName, select,
                new Vector2(.09f, .065f), new Vector2(.91f, .20f));
            ApplyGuideActionStyle(button, false);
            return description;
        }

        private TMP_Text CreateGuideGreetingSpeaker(RectTransform parent, string guideName, Sprite portrait)
        {
            RectTransform speaker = CreateRect(parent, guideName + "GreetingSpeaker");
            Stretch(speaker);
            Image card = CreateImage(speaker, "GuideCard", null, Color.white);
            SetAnchors(card.rectTransform, new Vector2(.10f, .245f), new Vector2(.90f, .77f), Vector2.zero, Vector2.zero);
            ApplyGuideSurface(card, "card-shell", new Color(.055f, .12f, .15f, 1f));

            Image mount = CreateImage(card.rectTransform, "PortraitMount", GuideAsset("avatar-mount"), Color.white);
            SetAnchors(mount.rectTransform, new Vector2(.065f, .14f), new Vector2(.36f, .86f), Vector2.zero, Vector2.zero);
            mount.preserveAspect = true;
            mount.raycastTarget = false;
            Image image = CreateImage(mount.rectTransform, "Portrait", portrait, Color.white);
            SetAnchors(image.rectTransform, new Vector2(.10f, .10f), new Vector2(.90f, .90f), Vector2.zero, Vector2.zero);
            image.preserveAspect = true;
            image.raycastTarget = false;

            TMP_Text name = DLWObjectWindowUi.Label(card.rectTransform, "Name", guideName, 48f,
                new Vector2(.42f, .60f), new Vector2(.91f, .80f));
            name.fontStyle = FontStyles.Bold;
            name.fontSizeMin = 32f;
            name.color = new Color(.98f, .83f, .53f);
            name.alignment = TextAlignmentOptions.MidlineLeft;
            TMP_Text message = DLWObjectWindowUi.Label(card.rectTransform, "Message", "", 34f,
                new Vector2(.42f, .20f), new Vector2(.90f, .58f));
            message.fontSizeMin = 25f;
            message.alignment = TextAlignmentOptions.TopLeft;
            message.textWrappingMode = TextWrappingModes.Normal;
            message.color = new Color(.87f, .91f, .90f);
            return message;
        }

        private static void ApplyGuideActionStyle(Button button, bool selected)
        {
            if (button == null) return;
            Image surface = button.image;
            ApplyGuideSurface(surface, "row-shell", selected ? new Color(.22f, .19f, .10f, 1f) : new Color(.055f, .12f, .15f, 1f));
            surface.raycastTarget = true;
            surface.color = selected ? new Color(1f, .92f, .72f, 1f) : Color.white;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, .96f, .79f, 1f);
            colors.pressedColor = new Color(.74f, .78f, .72f, 1f);
            colors.selectedColor = colors.highlightedColor;
            button.colors = colors;
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label == null) return;
            label.alignment = TextAlignmentOptions.Center;
            label.fontStyle = FontStyles.Bold;
            label.fontSizeMin = 27f;
            label.fontSizeMax = 42f;
            label.color = selected ? new Color(.16f, .12f, .05f) : new Color(.97f, .84f, .56f);
        }

        private static string GuidePreferenceKey()
        {
            string playerId = ProfileService.I?.Current?.PublicPlayerId;
            return string.IsNullOrWhiteSpace(playerId) ? null : "DynastyLegacy.Guide." + playerId;
        }

        internal void OpenGuideSelection()
        {
            changingGuide = true;
            RefreshEntryLabel();
        }

        private void SelectGuide(int guide)
        {
            string key = GuidePreferenceKey();
            if (key == null) return;
            PlayerPrefs.SetInt(key, guide);
            PlayerPrefs.Save();
            bool showGreeting = !changingGuide && DLWOnlineCharacterRosterService.NeedsInitialCharacter;
            changingGuide = false;
            RefreshWelcomeOverlay();
            if (showGreeting)
            {
                blackTabletGreeting.transform.parent.gameObject.SetActive(guide == 1);
                whiteTabletGreeting.transform.parent.gameObject.SetActive(guide == 2);
                blackTabletGreeting.text = whiteTabletGreeting.text = GameLocalization.Text("dlw.main.tablet_welcome");
                tabletGreetingOverlay.transform.SetAsLastSibling();
                tabletGreetingOverlay.gameObject.SetActive(true);
                EventSystem.current?.SetSelectedGameObject(dismissTabletGreeting.gameObject);
            }
        }

        private void RefreshWelcomeOverlay()
        {
            string key = GuidePreferenceKey();
            int guide = key == null ? 0 : PlayerPrefs.GetInt(key, 0);
            bool show = key != null && (changingGuide || (DLWOnlineCharacterRosterService.NeedsInitialCharacter && guide == 0));
            // Tab() keeps the normal selection mechanics, then the guide layer reapplies its
            // own visual contract because that shared helper is allowed to restyle its target.
            DLWPhoneHudStyle.Tab(blackGuide, guide == 1);
            DLWPhoneHudStyle.Tab(whiteGuide, guide == 2);
            ApplyGuideActionStyle(blackGuide, guide == 1);
            ApplyGuideActionStyle(whiteGuide, guide == 2);
            if (blackGuideCard != null) blackGuideCard.color = guide == 1 ? Color.white : new Color(.78f, .84f, .84f, 1f);
            if (whiteGuideCard != null) whiteGuideCard.color = guide == 2 ? Color.white : new Color(.78f, .84f, .84f, 1f);
            bool onboarding = DLWOnlineCharacterRosterService.NeedsInitialCharacter;
            creationMarker.gameObject.SetActive(onboarding);
            bool wasVisible = welcomeOverlay.gameObject.activeSelf;
            welcomeOverlay.gameObject.SetActive(show);
            if (show)
                welcomeOverlay.transform.SetAsLastSibling();
            if (show || wasVisible)
                EventSystem.current?.SetSelectedGameObject((show ? blackGuide : worldEntry).gameObject);
        }

        private void RefreshEntryLabel()
        {
            RefreshWelcomeOverlay();
            blackGreeting.text = GameLocalization.Text("dlw.main.welcome_black");
            whiteGreeting.text = GameLocalization.Text("dlw.main.welcome_white");
            // Selection still delegates to the existing authoritative roster flow.  The label
            // tells a new account what that flow will do instead of always saying "Start".
            entryLabel.text = GameLocalization.Text(DLWOnlineCharacterRosterService.NeedsInitialCharacter
                ? "dlw.main.create_character"
                : "dlw.home.activity.start");
        }

        private void OpenCapitalWorld()
        {
            if (planetActionPending)
                return;

            // Keep the selection presentation in the current cosmos/menu. Selection
            // still delegates to the existing authoritative roster/control transfer.
            if (tabletFrame != null)
            {
                planetActionPending = true;
                characterPresentationActive = true;
                characterHomeAlpha = 1f;
                if (DLWCharacterSwitcherRuntime.OpenFromMainMenu(tabletFrame, RestoreCharacterMenu))
                {
                    SceneNavigator.SetMainReturnSceneOverride(SceneName);
                    return;
                }
                RestoreCharacterMenu();
            }

            Button legacyButton = FindLegacyButton("DynastyLegacyButton");
            if (legacyButton != null)
            {
                planetActionPending = true;
                StartCoroutine(InvokeCapitalWorldFlow(legacyButton));
                return;
            }

            // Fallback mirrors the established action without touching profile or
            // character authority. It is used only if the scene prototype is absent.
            if (!Application.CanStreamedLevelBeLoaded(WorldSceneName))
            {
                ShowInformation(GameLocalization.Text("dlw.main.world"), GameLocalization.Text("dlw.main.world_unavailable"));
                return;
            }

            PlayerPrefs.SetInt(PendingCosmicFocusKey, 4);
            PlayerPrefs.SetInt(StartupCharacterSelectionKey, 1);
            PlayerPrefs.Save();
            SceneNavigator.SetMainReturnSceneOverride(SceneName);
            SceneManager.LoadScene(WorldSceneName);
        }

        private void RestoreCharacterMenu()
        {
            planetActionPending = false;
            characterPresentationActive = false;
            characterHomeAlpha = 1f;
            characterPage = null;
            characterOriginValid = false;
            if (tabletHome != null)
            {
                tabletHome.alpha = 1f;
                ((RectTransform)tabletHome.transform).localScale = Vector3.one;
            }
        }

        private static Image CharacterLogo(RectTransform root, string name)
        {
            if (root == null) return null;
            foreach (Image candidate in root.GetComponentsInChildren<Image>(true))
                if (candidate.name == name) return candidate;
            return null;
        }

        private static CanvasGroup EnsureCharacterGroup(GameObject target)
        {
            if (target == null) return null;
            // Unity missing/destroyed components can have a managed wrapper.
            // ?? checks CLR null and must not be used for UnityEngine.Object.
            CanvasGroup result = target.GetComponent<CanvasGroup>();
            if (result == null) result = target.AddComponent<CanvasGroup>();
            return result;
        }

        private static void CharacterBounds(RectTransform target, RectTransform parent,
            out Vector2 position, out Vector2 size)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector3 a = parent.InverseTransformPoint(corners[0]);
            Vector3 b = parent.InverseTransformPoint(corners[2]);
            position = (Vector2)((a + b) * .5f) - parent.rect.center;
            size = new Vector2(Mathf.Abs(b.x-a.x), Mathf.Abs(b.y-a.y));
        }

        private static void FitCharacterSelectionHost(RectTransform host)
        {
            if (host == null || host.name != "HostedCharacterSelection") return;
            RectTransform parent = host.parent as RectTransform;
            if (parent == null) return;
            // The menu composition fits a fixed reference stage. Its modal page
            // must cover the display instead of inheriting side letterboxing.
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,Vector2.zero,null,out Vector2 min) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,new Vector2(Screen.width,Screen.height),null,out Vector2 max)) return;
            host.anchorMin = host.anchorMax = host.pivot = new Vector2(.5f,.5f);
            host.anchoredPosition = (min+max)*.5f-parent.rect.center;
            host.sizeDelta = new Vector2(Mathf.Abs(max.x-min.x),Mathf.Abs(max.y-min.y));
        }

        internal static IEnumerator AnimateCharacterSelection(RectTransform page, bool opening)
        {
            if (page == null) yield break;
            var menu = FindAnyObjectByType<DLWAnimatedMainMenuRuntime>();
            if (menu == null || menu.tabletHome == null)
            {
                yield return AnimateTabletPage(page, opening);
                yield break;
            }
            menu.characterPage = page;
            menu.characterPresentationActive = true;
            FitCharacterSelectionHost(page.parent as RectTransform);
            Canvas.ForceUpdateCanvases();
            RectTransform parent = page.parent as RectTransform;
            if (parent == null) yield break;
            CanvasGroup group = EnsureCharacterGroup(page.gameObject);
            if (group == null) yield break;
            // Remove a stranded logo from an earlier interrupted opening.
            Transform stranded = parent.Find("CharacterTransitionLogo");
            if (stranded != null)
            {
                stranded.gameObject.SetActive(false);
                Destroy(stranded.gameObject);
            }
            Vector2 finalPosition = page.anchoredPosition;
            Vector3 finalScale = page.localScale;
            if (opening || !menu.characterOriginValid)
            {
                CharacterBounds(menu.worldEntry.image.rectTransform, parent,
                    out menu.characterOriginPosition, out menu.characterOriginSize);
                menu.characterOriginValid = true;
            }
            Image nativeLogo = CharacterLogo(page, "CharacterSelectionLogo");
            Image oldLogo = CharacterLogo((RectTransform)menu.tabletHome.transform, "DLSWordmark");
            Image floating = null;
            Vector2 logoStart = Vector2.zero, logoEnd = Vector2.zero;
            Vector2 logoStartSize = new Vector2(168f,82f), logoEndSize = new Vector2(117f,57f);
            if (nativeLogo != null && oldLogo != null)
            {
                CharacterBounds(oldLogo.rectTransform,parent,out logoStart,out logoStartSize);
                CharacterBounds(nativeLogo.rectTransform,parent,out logoEnd,out logoEndSize);
                var logoObject = new GameObject("CharacterTransitionLogo",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
                logoObject.transform.SetParent(parent,false);
                floating = logoObject.GetComponent<Image>();
                floating.sprite = oldLogo.sprite;
                floating.preserveAspect = true;
                floating.raycastTarget = false;
                floating.rectTransform.anchorMin = floating.rectTransform.anchorMax = floating.rectTransform.pivot = new Vector2(.5f,.5f);
                floating.rectTransform.anchoredPosition = opening ? logoStart : logoEnd;
                floating.rectTransform.sizeDelta = opening ? logoStartSize : logoEndSize;
                nativeLogo.enabled = false;
            }
            group.interactable = group.blocksRaycasts = false;
            // Text and controls reveal at their final size after the casing opens.
            var reveals = new List<CanvasGroup>();
            RectTransform characterViewport = null;
            foreach (RectTransform candidate in page.GetComponentsInChildren<RectTransform>(true))
                if (candidate.name == "Viewport") { characterViewport = candidate; break; }
            if (characterViewport != null)
                reveals.Add(EnsureCharacterGroup(characterViewport.gameObject));
            foreach (Button button in page.GetComponentsInChildren<Button>(true))
            {
                if (characterViewport != null && button.transform.IsChildOf(characterViewport)) continue;
                reveals.Add(EnsureCharacterGroup(button.gameObject));
            }
            foreach (TMP_Text text in page.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.GetComponentInParent<Button>() != null ||
                    (characterViewport != null && text.transform.IsChildOf(characterViewport))) continue;
                reveals.Add(EnsureCharacterGroup(text.gameObject));
            }
            Vector3 compactScale = new Vector3(
                menu.characterOriginSize.x / Mathf.Max(1f,page.rect.width),
                menu.characterOriginSize.y / Mathf.Max(1f,page.rect.height),1f);
            float started = Time.unscaledTime;
            const float duration = 1.2f;
            try
            {
                while (page != null && group != null && menu != null && Time.unscaledTime-started < duration)
                {
                    float t = Mathf.Clamp01((Time.unscaledTime-started)/duration);
                    float p = opening ? t : 1f-t;
                    float shell = TitleEase(p/.72f);
                    menu.characterHomeAlpha = 1f-TitleEase(p/.08f);
                    group.alpha = TitleEase((p-.08f)/.10f);
                    page.anchoredPosition = Vector2.Lerp(menu.characterOriginPosition,finalPosition,shell);
                    page.localScale = Vector3.Lerp(compactScale,finalScale,shell);
                    foreach (CanvasGroup reveal in reveals)
                        if (reveal != null) reveal.alpha = TitleEase((p-.72f)/.28f);
                    if (floating != null)
                    {
                        floating.rectTransform.anchoredPosition = Vector2.Lerp(logoStart,logoEnd,TitleEase(p));
                        floating.rectTransform.sizeDelta = Vector2.Lerp(logoStartSize,logoEndSize,TitleEase(p));
                    }
                    yield return null;
                }
            }
            finally
            {
                if (floating != null) Destroy(floating.gameObject);
                if (nativeLogo != null) nativeLogo.enabled = true;
                if (page != null)
                {
                    page.anchoredPosition = finalPosition;
                    page.localScale = finalScale;
                    if (group != null)
                    {
                        group.alpha = opening ? 1f : 0f;
                        group.interactable = group.blocksRaycasts = opening;
                    }
                }
                foreach (CanvasGroup reveal in reveals) if (reveal != null) reveal.alpha = 1f;
            }
            if (menu != null)
            {
                menu.characterHomeAlpha = opening ? 0f : 1f;
                if (!opening) menu.RestoreCharacterMenu();
            }
        }

        private IEnumerator InvokeCapitalWorldFlow(Button legacyButton)
        {
            legacyButton.onClick.Invoke();
            yield return null;

            if (this == null || !string.Equals(SceneManager.GetActiveScene().name, SceneName, StringComparison.Ordinal))
                yield break;

            if (legacyButton != null)
                legacyButton.onClick.Invoke();
            planetActionPending = false;
        }

        private void OpenLegacySection(string buttonName, string fallbackTitle, string fallbackBody)
        {
            CaptureAndLowerLegacyCanvas();
            Button legacyButton = FindLegacyButton(buttonName);
            if (legacyButton == null)
            {
                ShowInformation(fallbackTitle, fallbackBody);
                return;
            }

            // Section overlays created by CosmicMainPrototype use sorting 32000,
            // intentionally one layer above this animated canvas.
            legacyButton.onClick.Invoke();
        }

        private static Button FindLegacyButton(string objectName)
        {
            Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                if (button != null && string.Equals(button.name, objectName, StringComparison.Ordinal) &&
                    button.GetComponentInParent<CosmicMainPrototype>(true) != null)
                    return button;
            }

            return null;
        }

        private void ApplySafeArea(bool force)
        {
            if (safeAreaRoot == null || Screen.width <= 0 || Screen.height <= 0)
                return;

            Rect safeArea = Screen.safeArea;
            Vector2Int screenSize = new Vector2Int(Screen.width, Screen.height);
            if (!force && safeArea == lastSafeArea && screenSize == lastScreenSize)
                return;

            lastSafeArea = safeArea;
            lastScreenSize = screenSize;
            safeAreaRoot.anchorMin = new Vector2(safeArea.xMin / Screen.width, safeArea.yMin / Screen.height);
            safeAreaRoot.anchorMax = new Vector2(safeArea.xMax / Screen.width, safeArea.yMax / Screen.height);
            safeAreaRoot.offsetMin = Vector2.zero;
            safeAreaRoot.offsetMax = Vector2.zero;
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current == null && FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private static RectTransform CreateRect(Transform parent, string name)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            return gameObject.GetComponent<RectTransform>();
        }

        internal static void LayoutTabletCorner(RectTransform control, float tabletHeight,
            Vector2 parentInset = default, bool besideClose = false)
        {
            if (control == null) return;
            float size = Mathf.Clamp(tabletHeight * .085f, 64f, 86f);
            float right = 48f + (besideClose ? size + 12f : 0f);
            SetAnchored(control, Vector2.one, new Vector2(size, size),
                parentInset - new Vector2(right, 32f), Vector2.one);
        }

        internal static void ApplyTabletScreen(Image surface)
        {
            if (surface == null) return;
            surface.color = Color.clear;
            Transform glass = surface.transform.Find("GlassSurface");
            if (glass != null) glass.gameObject.SetActive(false);
        }

        private void ResetSettingsPresentation()
        {
            settingsPresentationActive = false;
            settingsPage = null;
            settingsOriginValid = false;
            settingsHomeAlpha = 1f;
            if (tabletHome != null)
            {
                var rect = (RectTransform)tabletHome.transform;
                rect.anchoredPosition = Vector2.zero;
                rect.localScale = Vector3.one;
            }
        }

        internal static System.Collections.IEnumerator AnimateSettingsPage(RectTransform page, bool opening)
        {
            if (page == null) yield break;
            var menu = FindAnyObjectByType<DLWAnimatedMainMenuRuntime>();
            if (menu == null || menu.tabletHome == null)
            {
                yield return AnimateTabletPage(page,opening);
                yield break;
            }
            menu.settingsPage = page;
            menu.settingsPresentationActive = true;
            var group = page.GetComponent<CanvasGroup>();
            if (group == null) group = page.gameObject.AddComponent<CanvasGroup>();
            group.interactable = group.blocksRaycasts = false;
            Vector2 finalPosition = page.anchoredPosition;
            RectTransform home = (RectTransform)menu.tabletHome.transform;
            if (opening || !menu.settingsOriginValid)
            {
                RectTransform trigger = home.Find("SettingsLauncher") as RectTransform;
                RectTransform parent = page.parent as RectTransform;
                if (trigger != null && parent != null)
                {
                    var corners = new Vector3[4];
                    trigger.GetWorldCorners(corners);
                    Vector3 a = parent.InverseTransformPoint(corners[0]);
                    Vector3 b = parent.InverseTransformPoint(corners[2]);
                    menu.settingsOriginPosition = (Vector2)((a+b)*.5f)-parent.rect.center;
                    menu.settingsOriginSize = new Vector2(Mathf.Abs(b.x-a.x),Mathf.Abs(b.y-a.y));
                    menu.settingsOriginValid = true;
                }
                else
                {
                    menu.settingsOriginPosition = new Vector2(699f,297f);
                    menu.settingsOriginSize = new Vector2(66f,66f);
                }
            }
            Vector3 compactScale = new Vector3(
                menu.settingsOriginSize.x/Mathf.Max(1f,page.rect.width),
                menu.settingsOriginSize.y/Mathf.Max(1f,page.rect.height),1f);
            float started = Time.unscaledTime;
            const float duration = .85f;
            while (page != null && menu != null && Time.unscaledTime-started < duration)
            {
                float t = Mathf.Clamp01((Time.unscaledTime-started)/duration);
                float direction = opening ? t : 1f-t;
                float panel = TitleEase(direction);
                float homeReveal = 1f-TitleEase(direction/.38f);
                menu.settingsHomeAlpha = homeReveal;
                home.anchoredPosition = new Vector2(-32f*(1f-homeReveal),0);
                home.localScale = Vector3.one*Mathf.Lerp(.985f,1f,homeReveal);
                group.alpha = TitleEase(direction/.22f);
                DLWMainMenuSettingsSkin.SetReveal(page,panel);
                page.anchoredPosition = Vector2.Lerp(menu.settingsOriginPosition,finalPosition,panel);
                page.localScale = Vector3.Lerp(compactScale,Vector3.one,panel);
                yield return null;
            }
            if (page != null)
            {
                page.anchoredPosition = finalPosition;
                page.localScale = Vector3.one;
                group.alpha = opening ? 1f : 0f;
                DLWMainMenuSettingsSkin.SetReveal(page,opening ? 1f : 0f);
                group.interactable = group.blocksRaycasts = opening;
            }
            if (menu != null)
            {
                menu.settingsHomeAlpha = opening ? 0f : 1f;
                home.anchoredPosition = opening ? new Vector2(-32f,0) : Vector2.zero;
                home.localScale = Vector3.one*(opening ? .985f : 1f);
                // Keep ownership until SettingsMenuUI actually deactivates its
                // panel. This avoids a one-frame visibility reset on close.
            }
        }

        internal static System.Collections.IEnumerator AnimateTabletPage(RectTransform page, bool opening)
        {
            var group = page.GetComponent<CanvasGroup>();
            if (group == null) group = page.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = true;
            for (float elapsed = 0f; page != null && page.gameObject.activeInHierarchy && elapsed < .4f;
                elapsed += Time.unscaledDeltaTime)
            {
                float progress = Mathf.SmoothStep(0f, 1f, elapsed / .4f);
                float visible = opening ? progress : 1f - progress;
                group.alpha = visible;
                page.localScale = Vector3.one * Mathf.Lerp(.96f, 1f, visible);
                yield return null;
            }
            if (page == null) yield break;
            group.alpha = opening ? 1f : 0f;
            group.interactable = opening;
            page.localScale = Vector3.one;
        }

        internal static void ApplyEntryTablet(Image surface, RectTransform root, int siblingIndex)
        {
            var backdrop = root.Find("TabletBackdrop")?.GetComponent<RawImage>();
            if (backdrop == null)
            {
                Texture2D texture = global::DownloadedResources.Load<Texture2D>("DynastyLegacy/dlw_main_menu_tablet_v1");
                if (texture == null)
                {
                    DLWPhoneHudStyle.GlassPanel(surface, 34f);
                    return;
                }
                backdrop = new GameObject("TabletBackdrop", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                backdrop.rectTransform.SetParent(root, false);
                backdrop.rectTransform.SetSiblingIndex(siblingIndex);
                Stretch(backdrop.rectTransform);
                backdrop.texture = texture;
                backdrop.uvRect = new Rect(.0108f, .035f, .9784f, .93f);
                backdrop.raycastTarget = false;
            }
            surface.color = Color.clear;
        }

        private static Image CreateImage(Transform parent, string name, Sprite sprite, Color color)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            gameObject.transform.SetParent(parent, false);
            Image image = gameObject.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            return image;
        }

        private static Button CreateButton(Transform parent, string name, Sprite sprite,
            UnityEngine.Events.UnityAction action)
        {
            Image image = CreateImage(parent, name, sprite, Color.white);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            if (action != null)
                button.onClick.AddListener(action);
            return button;
        }

        private static Button CreateTextButton(Transform parent, string name, string label,
            UnityEngine.Events.UnityAction action)
        {
            Button button = DLWMarketUi.CreateButton(parent, name, label,
                new Color(0.035f, 0.17f, 0.25f, 0.98f), new Color(0.72f, 0.94f, 1f, 1f), action, 17f);
            DLWPhoneHudStyle.StationButton(button);
            return button;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size,
            FontStyles style, TextAlignmentOptions alignment)
        {
            GameObject gameObject = new GameObject(name,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            gameObject.transform.SetParent(parent, false);
            TextMeshProUGUI text = gameObject.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(text);
            return text;
        }

        private static void SetCentered(RectTransform rect, Vector2 size, Vector2 position)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        private static void SetAnchored(RectTransform rect, Vector2 anchor, Vector2 size,
            Vector2 position, Vector2? pivot = null)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max,
            Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        private static void Stretch(RectTransform rect)
        {
            Stretch(rect, Vector2.zero, Vector2.zero);
        }

        private static void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
    }
}
