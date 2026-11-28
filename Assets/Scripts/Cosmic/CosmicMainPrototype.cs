using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    public sealed class CosmicMainPrototype : MonoBehaviour
    {
        private const int StarCount = 96;
        private const int LinkPulseCount = 5;
        private const int CosmicForegroundSortingOrder = short.MaxValue - 1;
        private const int CosmicSectionBackdropSortingOrder = 9000;
        private const float CoreIntroLockSeconds = 5f;
        private const string CoreIntroSeenKey = "Symbiosis.CosmicCoreIntro.Seen.v1";
        private const string GalacticBackgroundResourcePath = "Cosmic/galactic_main_background_v1";
        private const string PlatformLogoResourcePath = "IntroSprites/SymbiosisLogo";
        private const string SunSpriteResourcePath = "DynastyLegacy/symbiosis_tech_sun_core_v2";
        private const string MahjongPlanetSpriteResourcePath = "DynastyLegacy/mahjong_unified_world_planet_v3";
        private const string SymbiGridPlanetSpriteResourcePath = "DynastyLegacy/symbigrid_logic_planet_v1";
        private const string DynastyPlanetSpriteResourcePath = "DynastyLegacy/dynasty_legacy_capital_planet_v1";
        private const string MahjongSatelliteAtlasResourcePath = "DynastyLegacy/mahjong_satellite_functions_v1";
        private const string SymbiGridSatelliteAtlasResourcePath = "DynastyLegacy/symbigrid_satellite_functions_v1";
        private const string DynastySatelliteAtlasResourcePath = "DynastyLegacy/dynasty_legacy_satellite_functions_v1";
        private const string SunInnerSatelliteAtlasResourcePath = "DynastyLegacy/sun_satellite_inner_functions_v1";
        private const string SunOuterSatelliteAtlasResourcePath = "DynastyLegacy/sun_satellite_outer_functions_v1";
        private const string MahjongWorldLogoResourcePath = "Mahjong/Sprites/MainSettings/MainMahjongWorldButton";
        private const string SymbiGridWorldLogoResourcePath = "SymbiGrid/SymbiGridTitleLogo";
        private const string DynastyWorldLogoResourcePath = "DynastyLegacy/dynasty_legacy_world_logo_v9";
        private const string CosmicMainSceneName = "DynastyLegacy";
        private const string DynastyWorldSceneName = "DynastyLegacyWorld";
        internal const string PendingCosmicFocusKey = "Symbiosis.Cosmic.PendingFocus.v1";

        private readonly List<StarVisual> stars = new List<StarVisual>(StarCount);
        private readonly List<LinkPulseVisual> linkPulses = new List<LinkPulseVisual>(LinkPulseCount * 2);
        private readonly List<CanvasGroup> satelliteGlows = new List<CanvasGroup>(12);
        private readonly List<Sprite> generatedSprites = new List<Sprite>(10);
        private readonly List<Texture2D> generatedTextures = new List<Texture2D>(10);
        private readonly List<MountedSectionRoot> mountedSectionRoots = new List<MountedSectionRoot>(8);
        private readonly List<GameObject> hiddenSectionCloseButtons = new List<GameObject>(8);
        private readonly List<Button> disabledSectionBackdropButtons = new List<Button>(8);

        private Canvas canvas;
        private CosmicPresenceService presenceService;
        private RectTransform safeAreaRoot;
        private RectTransform systemMap;
        private RectTransform sunSystemRoot;
        private RectTransform mahjongSystemRoot;
        private RectTransform symbiGridSystemRoot;
        private RectTransform dynastySystemRoot;
        private GameObject platformLogoRoot;
        private RectTransform sunRoot;
        private GameObject solarSatelliteOrbit;
        private GameObject solarSatelliteMenuRoot;
        private RectTransform planetRoot;
        private RectTransform planetOrbiters;
        private RectTransform symbiGridRoot;
        private RectTransform symbiGridOrbiters;
        private RectTransform dynastyRoot;
        private RectTransform dynastyOrbiters;
        private GameObject mahjongFunctionSatellitesRoot;
        private GameObject symbiGridFunctionSatellitesRoot;
        private GameObject dynastyFunctionSatellitesRoot;
        private CanvasGroup sunSystemCanvasGroup;
        private CanvasGroup mahjongSystemCanvasGroup;
        private CanvasGroup symbiGridSystemCanvasGroup;
        private CanvasGroup dynastySystemCanvasGroup;
        private CanvasGroup neuralLinksCanvasGroup;
        private CanvasGroup sunGlow;
        private GameObject corePanel;
        private TMP_Text coreBody;
        private TMP_Text coreCountdown;
        private Button coreCloseButton;
        private Coroutine coreIntroRoutine;
        private bool corePanelShowingIntro;
        private GameObject sectionReturnCanvas;
        private GameObject sectionOverlayCanvas;
        private RectTransform sectionOverlayRoot;
        private TMP_Text mahjongPlanetLabel;
        private TMP_Text symbiGridPlanetLabel;
        private TMP_Text dynastyPlanetLabel;
        private RectTransform mahjongPlanetLogo;
        private RectTransform symbiGridPlanetLogo;
        private RectTransform dynastyPlanetLogo;
        private TMP_Text chronicleText;
        private GameObject chroniclePanel;
        private TMP_Text chronicleListText;
        private GameObject dynastyHubPanel;
        private GameObject selectedWorldIdentityRoot;
        private Image selectedWorldIdentityImage;
        private TMP_Text dynastyHubTitleText;
        private TMP_Text dynastyHubSummaryText;
        private TMP_Text dynastyEventProgressText;
        private RectTransform dynastyEventProgressFill;
        private readonly TMP_Text[] dynastySlotNameTexts = new TMP_Text[3];
        private readonly TMP_Text[] dynastySlotRoleTexts = new TMP_Text[3];
        private readonly TMP_Text[] dynastySlotDetailTexts = new TMP_Text[3];
        private readonly Image[] dynastySlotPanelImages = new Image[3];
        private readonly TMP_Text[] dynastyExpansionSlotTexts = new TMP_Text[8];
        private Rect lastSafeArea = new Rect(-1f, -1f, -1f, -1f);
        private Vector2Int lastScreenSize = new Vector2Int(-1, -1);
        private float nextSafeAreaCheck;
        private float nextPresenceVisualRefresh;
        private bool sunSelected;
        private CelestialFocus celestialFocus;
        private Vector2 sunTargetPosition;
        private Vector2 mahjongTargetPosition;
        private Vector2 symbiGridTargetPosition;
        private Vector2 dynastyTargetPosition;
        private float sunTargetScale = 1f;
        private float mahjongTargetScale = 1f;
        private float symbiGridTargetScale = 1f;
        private float dynastyTargetScale = 1f;
        private float sunTargetAlpha = 1f;
        private float mahjongTargetAlpha = 1f;
        private float symbiGridTargetAlpha = 1f;
        private float dynastyTargetAlpha = 1f;
        private float neuralLinksTargetAlpha = 1f;
        private bool celestialGestureDragging;
        private Vector2 celestialGestureStartPointer;
        private Vector2 celestialGestureDelta;

        private Sprite softCircleSprite;
        private Sprite hardCircleSprite;
        private Sprite ringSprite;
        private Sprite sunSprite;
        private Sprite mahjongPlanetSprite;
        private Sprite symbiGridPlanetSprite;
        private Sprite dynastyPlanetSprite;
        private Sprite mahjongChatSprite;
        private Sprite mahjongChronicleSprite;
        private Sprite mahjongCitizenshipSprite;
        private Sprite symbiGridChatSprite;
        private Sprite symbiGridChronicleSprite;
        private Sprite symbiGridModesSprite;
        private Sprite dynastyHouseSprite;
        private Sprite dynastyLegacySprite;
        private Sprite dynastyEmpireSprite;
        private Sprite dynastyChronicleSprite;
        private Sprite mahjongWorldLogoSprite;
        private Sprite symbiGridWorldLogoSprite;
        private Sprite dynastyWorldLogoSprite;
        private Sprite solarProfileSprite;
        private Sprite solarSettingsSprite;
        private Sprite solarMailSprite;
        private Sprite solarFriendsSprite;
        private Sprite solarChatSprite;
        private Sprite solarAllianceSprite;
        private Sprite solarVaultSprite;
        private Sprite solarBankSprite;
        private Sprite solarExchangeSprite;
        private Sprite solarWeeklySprite;
        private Sprite solarShopSprite;
        private Sprite solarSupportSprite;

        private void Awake()
        {
            presenceService = CosmicPresenceService.Ensure();
            BuildVisuals();
        }

        private void OnEnable()
        {
            BindPresenceService();
        }

        private void OnDisable()
        {
            UnbindPresenceService();
        }

        private IEnumerator Start()
        {
            yield return null;
            MainSceneResponsiveLayout.ForceRefreshCurrentScene();
            yield return null;
            int pendingFocus = PlayerPrefs.GetInt(PendingCosmicFocusKey, -1);
            if (pendingFocus >= (int)CelestialFocus.None && pendingFocus <= (int)CelestialFocus.DynastyLegacy)
            {
                PlayerPrefs.DeleteKey(PendingCosmicFocusKey);
                PlayerPrefs.Save();
                SetCelestialFocus((CelestialFocus)pendingFocus, true);
            }
            if (presenceService != null)
            {
                presenceService.RefreshSnapshotNow();
            }
            RefreshPresenceVisuals();
        }

        private void Update()
        {
            if (sectionReturnCanvas != null && sectionReturnCanvas.activeSelf && !HasVisibleMountedSection())
                ReturnFromCosmicSection();

            float time = Time.unscaledTime;
            float delta = Time.unscaledDeltaTime;

            UpdateCelestialFocusVisuals(delta);
            UpdatePlanetLogoVisuals(delta);

            if (dynastyHubPanel != null && dynastyHubPanel.activeSelf && Input.GetKeyDown(KeyCode.Escape))
            {
                CloseDynastyHub();
            }

            if (sunRoot != null)
            {
                sunRoot.Rotate(0f, 0f, -2.4f * delta);
            }

            if (planetRoot != null)
            {
                planetRoot.Rotate(0f, 0f, 1.25f * delta);
            }

            if (planetOrbiters != null)
            {
                planetOrbiters.Rotate(0f, 0f, 8f * delta);
            }

            if (symbiGridRoot != null)
            {
                symbiGridRoot.Rotate(0f, 0f, -1.7f * delta);
            }

            if (symbiGridOrbiters != null)
            {
                symbiGridOrbiters.Rotate(0f, 0f, -6f * delta);
            }

            if (dynastyRoot != null)
            {
                dynastyRoot.Rotate(0f, 0f, 0.7f * delta);
            }

            if (dynastyOrbiters != null)
            {
                dynastyOrbiters.Rotate(0f, 0f, 4f * delta);
            }

            if (sunGlow != null)
            {
                float baseAlpha = sunSelected ? 0.82f : 0.62f;
                sunGlow.alpha = baseAlpha + Mathf.Sin(time * 1.15f) * 0.12f;
            }

            for (int i = 0; i < stars.Count; i++)
            {
                StarVisual star = stars[i];
                float pulse = 0.5f + Mathf.Sin(time * star.Speed + star.Phase) * 0.5f;
                Color color = star.Image.color;
                color.a = Mathf.Lerp(star.MinAlpha, star.MaxAlpha, pulse * pulse);
                star.Image.color = color;
            }

            for (int i = 0; i < linkPulses.Count; i++)
            {
                LinkPulseVisual linkPulse = linkPulses[i];
                RectTransform pulse = linkPulse.Rect;
                if (pulse == null)
                {
                    continue;
                }

                float progress = Mathf.Repeat(time * 0.105f + linkPulse.Offset, 1f);
                pulse.anchoredPosition = Vector2.LerpUnclamped(linkPulse.Start, linkPulse.End, progress);
                float scale = Mathf.Sin(progress * Mathf.PI);
                pulse.localScale = Vector3.one * Mathf.Lerp(0.45f, 1.15f, scale);
            }

            for (int i = 0; i < satelliteGlows.Count; i++)
            {
                CanvasGroup glow = satelliteGlows[i];
                if (glow != null)
                {
                    glow.alpha = 0.58f + Mathf.Sin(time * 1.35f + i * 0.73f) * 0.18f;
                }
            }

            if (Time.unscaledTime >= nextSafeAreaCheck)
            {
                nextSafeAreaCheck = Time.unscaledTime + 0.5f;
                ApplySafeArea();
            }

            if (Time.unscaledTime >= nextPresenceVisualRefresh)
            {
                nextPresenceVisualRefresh = Time.unscaledTime + 0.5f;
                RefreshPresenceVisuals();
            }
        }

        private void OnDestroy()
        {
            UnbindPresenceService();
            if (coreIntroRoutine != null)
            {
                StopCoroutine(coreIntroRoutine);
                coreIntroRoutine = null;
            }

            for (int i = 0; i < generatedSprites.Count; i++)
            {
                if (generatedSprites[i] != null)
                {
                    Destroy(generatedSprites[i]);
                }
            }

            for (int i = 0; i < generatedTextures.Count; i++)
            {
                if (generatedTextures[i] != null)
                {
                    Destroy(generatedTextures[i]);
                }
            }

        }

        private void BuildVisuals()
        {
            EnsureEventSystem();
            CreateProceduralSprites();

            GameObject canvasObject = new GameObject("DynastyLegacyMainCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);

            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = CosmicForegroundSortingOrder;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            MainLobbyUiCoordinator.ConfigureOverlayScaler(scaler);

            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            Stretch(canvasRect);

            Image background = CreateImage(canvasRect, "DeepSpace", LoadLargestSprite(GalacticBackgroundResourcePath), Color.white);
            Stretch(background.rectTransform);
            background.preserveAspect = false;
            background.raycastTarget = true;

            Image backgroundShade = CreateImage(canvasRect, "GalacticBackgroundShade", null, new Color(0f, 0.008f, 0.025f, 0.22f));
            Stretch(backgroundShade.rectTransform);
            backgroundShade.raycastTarget = false;

            CreateAtmosphere(canvasRect);
            CreateStarField(canvasRect);

            safeAreaRoot = CreateRect(canvasRect, "SafeArea");
            Stretch(safeAreaRoot);
            ApplySafeArea(true);

            CreateSystemMap(safeAreaRoot);
            CreateChronicleCard(safeAreaRoot);
            CreateCorePanel(safeAreaRoot);
            CreateChroniclePanel(safeAreaRoot);
            CreateDynastyHub(safeAreaRoot);
            CreateSectionOverlayCanvas();
            CreateSectionReturnCanvas();
        }

        private void CreateAtmosphere(RectTransform parent)
        {
            Image blueHaze = CreateImage(parent, "BlueHaze", softCircleSprite, new Color(0.05f, 0.22f, 0.5f, 0.08f));
            SetAnchored(blueHaze.rectTransform, new Vector2(0.18f, 0.46f), new Vector2(1050f, 1050f), new Vector2(-130f, 0f));
            blueHaze.raycastTarget = false;

            Image greenHaze = CreateImage(parent, "MahjongHaze", softCircleSprite, new Color(0.08f, 0.5f, 0.32f, 0.05f));
            SetAnchored(greenHaze.rectTransform, new Vector2(0.82f, 0.48f), new Vector2(760f, 760f), new Vector2(60f, 0f));
            greenHaze.raycastTarget = false;
        }

        private void CreateStarField(RectTransform parent)
        {
            System.Random random = new System.Random(260825);
            for (int i = 0; i < StarCount; i++)
            {
                float x = (float)random.NextDouble();
                float y = (float)random.NextDouble();
                float size = Mathf.Lerp(2f, 8f, Mathf.Pow((float)random.NextDouble(), 3f));
                float minAlpha = Mathf.Lerp(0.08f, 0.28f, (float)random.NextDouble());
                float maxAlpha = Mathf.Min(0.88f, minAlpha + Mathf.Lerp(0.12f, 0.48f, (float)random.NextDouble()));

                Image star = CreateImage(parent, "BackgroundStar", hardCircleSprite, new Color(0.72f, 0.9f, 1f, minAlpha));
                SetAnchored(star.rectTransform, new Vector2(x, y), new Vector2(size, size), Vector2.zero);
                star.raycastTarget = false;
                stars.Add(new StarVisual
                {
                    Image = star,
                    MinAlpha = minAlpha,
                    MaxAlpha = maxAlpha,
                    Speed = Mathf.Lerp(0.35f, 1.35f, (float)random.NextDouble()),
                    Phase = Mathf.Lerp(0f, Mathf.PI * 2f, (float)random.NextDouble())
                });
            }
        }

        private void CreateSelectedWorldIdentity(RectTransform parent)
        {
            RectTransform root = CreateRect(parent, "SelectedWorldIdentity");
            SetAnchored(root, new Vector2(0.5f, 1f), new Vector2(660f, 210f), new Vector2(0f, -12f), new Vector2(0.5f, 1f));
            selectedWorldIdentityRoot = root.gameObject;

            selectedWorldIdentityImage = CreateImage(root, "WorldLogo", null, Color.white);
            Stretch(selectedWorldIdentityImage.rectTransform, new Vector2(18f, 10f), new Vector2(-18f, -10f));
            selectedWorldIdentityImage.preserveAspect = true;
            selectedWorldIdentityImage.raycastTarget = false;

            selectedWorldIdentityRoot.SetActive(false);
        }

        private void CreateSystemMap(RectTransform parent)
        {
            RectTransform map = CreateRect(parent, "SolarSystemMap");
            map.anchorMin = Vector2.zero;
            map.anchorMax = Vector2.one;
            map.pivot = new Vector2(0.5f, 0.5f);
            map.offsetMin = Vector2.zero;
            map.offsetMax = Vector2.zero;
            map.anchoredPosition = Vector2.zero;
            map.sizeDelta = Vector2.zero;
            systemMap = map;

            Image gestureSpace = CreateImage(map, "CosmicGestureSpace", null, new Color(0f, 0f, 0f, 0.002f));
            Stretch(gestureSpace.rectTransform);
            AttachCelestialGesture(gestureSpace.gameObject, CelestialFocus.None, true);

            Image orbit = CreateImage(map, "SolarSatelliteOrbit", ringSprite, new Color(0.2f, 0.56f, 0.78f, 0.18f));
            SetCentered(orbit.rectTransform, new Vector2(540f, 540f), Vector2.zero);
            orbit.raycastTarget = false;
            solarSatelliteOrbit = orbit.gameObject;

            RectTransform neuralLinks = CreateRect(map, "PlanetNeuralLinks");
            Stretch(neuralLinks);
            neuralLinksCanvasGroup = neuralLinks.gameObject.AddComponent<CanvasGroup>();
            CreateNeuralLink(neuralLinks, new Vector2(118f, 104f), new Vector2(505f, -110f), new Color(0.28f, 0.86f, 0.68f, 0.42f), "Mahjong");
            CreateNeuralLink(neuralLinks, new Vector2(-118f, 104f), new Vector2(-505f, -110f), new Color(0.32f, 0.76f, 1f, 0.46f), "SymbiGrid");
            CreateNeuralLink(neuralLinks, new Vector2(0f, 52f), new Vector2(0f, -110f), new Color(1f, 0.72f, 0.28f, 0.5f), "DynastyLegacy");
            CreateSun(map);
            CreateSolarSatellites(map);
            CreateMahjongPlanet(map);
            CreateSymbiGridPlanet(map);
            CreateDynastyPlanet(map);
            SetCelestialFocus(CelestialFocus.None, true);
        }

        private void CreateNeuralLink(RectTransform parent, Vector2 start, Vector2 end, Color color, string prefix)
        {
            Vector2 delta = end - start;

            Image neuralLink = CreateImage(parent, prefix + "ChronicleLink", hardCircleSprite, color);
            RectTransform linkRect = neuralLink.rectTransform;
            linkRect.anchorMin = new Vector2(0.5f, 0.5f);
            linkRect.anchorMax = new Vector2(0.5f, 0.5f);
            linkRect.pivot = new Vector2(0.5f, 0.5f);
            linkRect.anchoredPosition = (start + end) * 0.5f;
            linkRect.sizeDelta = new Vector2(delta.magnitude, 3f);
            linkRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            neuralLink.raycastTarget = false;

            for (int i = 0; i < LinkPulseCount; i++)
            {
                Image pulse = CreateImage(parent, prefix + "ChroniclePulse", softCircleSprite, color + new Color(0.2f, 0.2f, 0.2f, 0.42f));
                RectTransform pulseRect = pulse.rectTransform;
                pulseRect.anchorMin = new Vector2(0.5f, 0.5f);
                pulseRect.anchorMax = new Vector2(0.5f, 0.5f);
                pulseRect.pivot = new Vector2(0.5f, 0.5f);
                pulseRect.sizeDelta = new Vector2(18f, 18f);
                pulse.raycastTarget = false;
                linkPulses.Add(new LinkPulseVisual
                {
                    Rect = pulseRect,
                    Start = start,
                    End = end,
                    Offset = i / (float)LinkPulseCount
                });
            }
        }

        private void CreateSun(RectTransform parent)
        {
            RectTransform root = CreateRect(parent, "SymbiosisSun");
            SetCentered(root, new Vector2(390f, 390f), new Vector2(0f, 180f));
            sunSystemRoot = root;
            sunSystemCanvasGroup = root.gameObject.AddComponent<CanvasGroup>();

            Image outerGlow = CreateImage(root, "SolarAura", softCircleSprite, new Color(0.98f, 0.48f, 0.08f, 0.68f));
            SetCentered(outerGlow.rectTransform, new Vector2(390f, 390f), Vector2.zero);
            outerGlow.raycastTarget = false;
            sunGlow = outerGlow.gameObject.AddComponent<CanvasGroup>();

            Image innerGlow = CreateImage(root, "SolarGlow", softCircleSprite, new Color(1f, 0.78f, 0.2f, 0.9f));
            SetCentered(innerGlow.rectTransform, new Vector2(300f, 300f), Vector2.zero);
            innerGlow.raycastTarget = false;

            Button button = CreateButton(root, "SolarCoreButton", sunSprite, OpenCorePanel);
            AttachCelestialGesture(button.gameObject, CelestialFocus.Sun, false);
            SetCentered(button.image.rectTransform, new Vector2(218f, 218f), Vector2.zero);
            button.image.color = Color.white;
            sunRoot = button.image.rectTransform;

            RectTransform logoRoot = CreateRect(root, "SymbiosisPlatformLogo");
            SetCentered(logoRoot, new Vector2(650f, 142f), new Vector2(0f, 246f));
            platformLogoRoot = logoRoot.gameObject;

            Image logoGlow = CreateImage(logoRoot, "Glow", softCircleSprite, new Color(0.24f, 0.52f, 1f, 0.16f));
            Stretch(logoGlow.rectTransform);
            logoGlow.raycastTarget = false;

            Image logo = CreateImage(logoRoot, "Logo", LoadLargestSprite(PlatformLogoResourcePath), Color.white);
            Stretch(logo.rectTransform);
            logo.preserveAspect = true;
            logo.raycastTarget = false;

            Shadow logoShadow = logo.gameObject.AddComponent<Shadow>();
            logoShadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
            logoShadow.effectDistance = new Vector2(4f, -5f);
            logoShadow.useGraphicAlpha = true;

        }

        private void CreateSolarSatellites(RectTransform parent)
        {
            RectTransform menuRoot = CreateRect(parent, "SolarSatelliteMenu");
            Stretch(menuRoot);
            solarSatelliteMenuRoot = menuRoot.gameObject;

            Image topRail = CreateImage(menuRoot, "TopSatelliteRail", null, new Color(0.55f, 0.76f, 0.9f, 0.22f));
            SetCentered(topRail.rectTransform, new Vector2(1120f, 2f), new Vector2(0f, 238f));
            topRail.raycastTarget = false;
            Image bottomRail = CreateImage(menuRoot, "BottomSatelliteRail", null, new Color(0.55f, 0.76f, 0.9f, 0.22f));
            SetCentered(bottomRail.rectTransform, new Vector2(1120f, 2f), new Vector2(0f, -238f));
            bottomRail.raycastTarget = false;

            CreateSolarSatellite(menuRoot, "ProfileSatellite", solarProfileSprite, "ПРОФИЛЬ", -475f, 238f, new Color(1f, 0.69f, 0.24f, 1f), CosmicSection.Profile);
            CreateSolarSatellite(menuRoot, "SettingsSatellite", solarSettingsSprite, "НАСТРОЙКИ", -285f, 238f, new Color(1f, 0.72f, 0.28f, 1f), CosmicSection.Settings);
            CreateSolarSatellite(menuRoot, "MailSatellite", solarMailSprite, "ПОЧТА", -95f, 238f, new Color(0.9f, 0.58f, 0.24f, 1f), CosmicSection.Mail);
            CreateSolarSatellite(menuRoot, "FriendsSatellite", solarFriendsSprite, "ДРУЗЬЯ", 95f, 238f, new Color(1f, 0.68f, 0.24f, 1f), CosmicSection.Friends);
            CreateSolarSatellite(menuRoot, "ChatSatellite", solarChatSprite, "ЧАТ", 285f, 238f, new Color(0.4f, 0.84f, 1f, 1f), CosmicSection.Chat);
            CreateSolarSatellite(menuRoot, "AllianceSatellite", solarAllianceSprite, "КЛАНЫ", 475f, 238f, new Color(1f, 0.7f, 0.28f, 1f), CosmicSection.Alliance);

            CreateSolarSatellite(menuRoot, "VaultSatellite", solarVaultSprite, "ХРАНИЛИЩЕ", -475f, -238f, new Color(0.76f, 0.48f, 1f, 1f), CosmicSection.Vault);
            CreateSolarSatellite(menuRoot, "BankSatellite", solarBankSprite, "БАНК", -285f, -238f, new Color(1f, 0.67f, 0.2f, 1f), CosmicSection.Bank);
            CreateSolarSatellite(menuRoot, "ExchangeSatellite", solarExchangeSprite, "ОБМЕН", -95f, -238f, new Color(0.9f, 0.5f, 1f, 1f), CosmicSection.Exchange);
            CreateSolarSatellite(menuRoot, "WeeklySatellite", solarWeeklySprite, "НЕДЕЛЯ", 95f, -238f, new Color(1f, 0.72f, 0.24f, 1f), CosmicSection.Weekly);
            CreateSolarSatellite(menuRoot, "ShopSatellite", solarShopSprite, "МАГАЗИН", 285f, -238f, new Color(1f, 0.61f, 0.2f, 1f), CosmicSection.Shop);
            CreateSolarSatellite(menuRoot, "SupportSatellite", solarSupportSprite, "ПОДДЕРЖКА", 475f, -238f, new Color(0.34f, 0.86f, 1f, 1f), CosmicSection.Support);
        }

        private void CreateSolarSatellite(
            RectTransform parent,
            string objectName,
            Sprite sprite,
            string caption,
            float positionX,
            float positionY,
            Color color,
            CosmicSection section,
            bool locked = false)
        {
            Vector2 position = new Vector2(positionX, positionY);
            RectTransform root = CreateRect(parent, objectName);
            SetCentered(root, new Vector2(164f, 128f), position);

            UnityEngine.Events.UnityAction action = locked
                ? () => ShowFormationStatus(caption)
                : () => OpenCosmicSection(section);

            // Catch clicks on the caption and the space around the sphere so the
            // entire satellite remains a reliable touch target on landscape phones.
            Button hitArea = CreateButton(root, objectName + "HitArea", null, action);
            Stretch(hitArea.image.rectTransform);
            hitArea.image.preserveAspect = false;
            hitArea.image.color = new Color(0f, 0f, 0f, 0.002f);

            Image glow = CreateImage(root, "Glow", softCircleSprite, new Color(color.r, color.g, color.b, locked ? 0.18f : 0.35f));
            SetCentered(glow.rectTransform, new Vector2(116f, 116f), new Vector2(0f, 13f));
            glow.raycastTarget = false;
            satelliteGlows.Add(glow.gameObject.AddComponent<CanvasGroup>());

            Image iconMask = CreateImage(root, "IconMask", hardCircleSprite, Color.white);
            SetCentered(iconMask.rectTransform, new Vector2(96f, 96f), new Vector2(0f, 13f));
            iconMask.raycastTarget = false;
            Mask mask = iconMask.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            Button button = CreateButton(iconMask.rectTransform, objectName + "Button", sprite != null ? sprite : hardCircleSprite, action);
            Stretch(button.image.rectTransform);
            button.image.preserveAspect = true;
            button.image.color = sprite != null
                ? (locked ? new Color(1f, 1f, 1f, 0.5f) : Color.white)
                : (locked ? new Color(color.r, color.g, color.b, 0.52f) : color);

            TMP_Text label = CreateText(root, "Caption", locked ? caption + " · …" : caption, 17f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchored(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(164f, 34f), new Vector2(0f, 0f), new Vector2(0.5f, 0f));
            label.color = locked ? new Color(0.63f, 0.71f, 0.79f, 0.9f) : new Color(0.86f, 0.94f, 1f, 1f);
        }

        private void CreateMahjongPlanet(RectTransform parent)
        {
            RectTransform root = CreateRect(parent, "MahjongBattlePlanet");
            SetCentered(root, new Vector2(340f, 340f), new Vector2(505f, -110f));
            mahjongSystemRoot = root;
            mahjongSystemCanvasGroup = root.gameObject.AddComponent<CanvasGroup>();

            Image aura = CreateImage(root, "PlanetAura", softCircleSprite, new Color(0.05f, 0.92f, 0.49f, 0.22f));
            SetCentered(aura.rectTransform, new Vector2(330f, 330f), Vector2.zero);
            aura.raycastTarget = false;

            Button button = CreateButton(root, "MahjongBattleButton", mahjongPlanetSprite, SelectMahjongPlanet);
            AttachCelestialGesture(button.gameObject, CelestialFocus.Mahjong, false);
            SetCentered(button.image.rectTransform, new Vector2(184f, 184f), Vector2.zero);
            button.image.color = Color.white;
            planetRoot = button.image.rectTransform;

            planetOrbiters = CreateRect(root, "MahjongOrbiters");
            SetCentered(planetOrbiters, new Vector2(280f, 280f), Vector2.zero);
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 90f + 18f;
                Vector2 position = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * 128f;
                Image tile = CreateImage(planetOrbiters, "MahjongTileSatellite", hardCircleSprite, new Color(0.78f, 1f, 0.72f, 0.88f));
                SetCentered(tile.rectTransform, new Vector2(13f, 13f), position);
                tile.raycastTarget = false;
            }
            RectTransform functionSatellites = CreateRect(root, "MahjongFunctionSatellites");
            Stretch(functionSatellites);
            mahjongFunctionSatellitesRoot = functionSatellites.gameObject;
            Color mahjongAccent = new Color(0.43f, 1f, 0.68f, 1f);
            CreatePlanetFunctionSatellite(functionSatellites, "MahjongChatSatellite", new Vector2(104f, 104f), mahjongChatSprite, "ЧАТ", mahjongAccent, () => OpenPlanetChat(GlobalChatService.ChannelMahjong));
            CreatePlanetFunctionSatellite(functionSatellites, "MahjongChronicleSatellite", new Vector2(104f, -104f), mahjongChronicleSprite, "ХРОНИКА", mahjongAccent, OpenChroniclePanel);
            CreatePlanetFunctionSatellite(functionSatellites, "MahjongCitizenshipSatellite", new Vector2(-104f, -104f), mahjongCitizenshipSprite, "ГРАЖДАНСТВО", mahjongAccent, ShowMahjongCitizenship);
            mahjongFunctionSatellitesRoot.SetActive(false);

            Image worldLogo = CreateImage(root, "MahjongWorldLogo", mahjongWorldLogoSprite, Color.white);
            SetCentered(worldLogo.rectTransform, new Vector2(260f, 92f), new Vector2(0f, -205f));
            worldLogo.preserveAspect = true;
            worldLogo.raycastTarget = false;
            mahjongPlanetLogo = worldLogo.rectTransform;
        }

        private void CreateSymbiGridPlanet(RectTransform parent)
        {
            RectTransform root = CreateRect(parent, "SymbiGridPlanet");
            SetCentered(root, new Vector2(340f, 340f), new Vector2(-505f, -110f));
            symbiGridSystemRoot = root;
            symbiGridSystemCanvasGroup = root.gameObject.AddComponent<CanvasGroup>();

            Image aura = CreateImage(root, "PlanetAura", softCircleSprite, new Color(0.08f, 0.58f, 1f, 0.28f));
            SetCentered(aura.rectTransform, new Vector2(330f, 330f), Vector2.zero);
            aura.raycastTarget = false;

            Button button = CreateButton(root, "SymbiGridButton", symbiGridPlanetSprite, SelectSymbiGridPlanet);
            AttachCelestialGesture(button.gameObject, CelestialFocus.SymbiGrid, false);
            SetCentered(button.image.rectTransform, new Vector2(184f, 184f), Vector2.zero);
            button.image.color = Color.white;
            symbiGridRoot = button.image.rectTransform;

            symbiGridOrbiters = CreateRect(root, "SymbiGridOrbiters");
            SetCentered(symbiGridOrbiters, new Vector2(280f, 280f), Vector2.zero);
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 90f + 44f;
                Vector2 position = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * 128f;
                Image node = CreateImage(symbiGridOrbiters, "LogicNodeSatellite", hardCircleSprite, new Color(0.66f, 0.91f, 1f, 0.92f));
                SetCentered(node.rectTransform, new Vector2(13f, 13f), position);
                node.raycastTarget = false;
            }
            RectTransform functionSatellites = CreateRect(root, "SymbiGridFunctionSatellites");
            Stretch(functionSatellites);
            symbiGridFunctionSatellitesRoot = functionSatellites.gameObject;
            Color symbiGridAccent = new Color(0.42f, 0.86f, 1f, 1f);
            CreatePlanetFunctionSatellite(functionSatellites, "SymbiGridChatSatellite", new Vector2(104f, 104f), symbiGridChatSprite, "ЧАТ", symbiGridAccent, () => OpenPlanetChat(GlobalChatService.ChannelSymbiGrid));
            CreatePlanetFunctionSatellite(functionSatellites, "SymbiGridChronicleSatellite", new Vector2(104f, -104f), symbiGridChronicleSprite, "ХРОНИКА", symbiGridAccent, OpenChroniclePanel);
            CreatePlanetFunctionSatellite(functionSatellites, "SymbiGridModesSatellite", new Vector2(-104f, -104f), symbiGridModesSprite, "РЕЖИМЫ", symbiGridAccent, ShowSymbiGridModes);
            symbiGridFunctionSatellitesRoot.SetActive(false);

            Image worldLogo = CreateImage(root, "SymbiGridWorldLogo", symbiGridWorldLogoSprite, Color.white);
            SetCentered(worldLogo.rectTransform, new Vector2(300f, 106f), new Vector2(0f, -205f));
            worldLogo.preserveAspect = true;
            worldLogo.raycastTarget = false;
            symbiGridPlanetLogo = worldLogo.rectTransform;
        }

        private void CreateDynastyPlanet(RectTransform parent)
        {
            RectTransform root = CreateRect(parent, "DynastyLegacyPlanet");
            SetCentered(root, new Vector2(320f, 320f), new Vector2(0f, -110f));
            dynastySystemRoot = root;
            dynastySystemCanvasGroup = root.gameObject.AddComponent<CanvasGroup>();

            Image aura = CreateImage(root, "PlanetAura", softCircleSprite, new Color(1f, 0.58f, 0.14f, 0.28f));
            SetCentered(aura.rectTransform, new Vector2(280f, 280f), Vector2.zero);
            aura.raycastTarget = false;

            Button button = CreateButton(root, "DynastyLegacyButton", dynastyPlanetSprite, SelectDynastyPlanet);
            AttachCelestialGesture(button.gameObject, CelestialFocus.DynastyLegacy, false);
            SetCentered(button.image.rectTransform, new Vector2(170f, 170f), Vector2.zero);
            button.image.color = Color.white;
            dynastyRoot = button.image.rectTransform;

            dynastyOrbiters = CreateRect(root, "DynastyLegacyOrbiters");
            SetCentered(dynastyOrbiters, new Vector2(250f, 250f), Vector2.zero);
            for (int i = 0; i < 5; i++)
            {
                float angle = i * 72f + 18f;
                Vector2 position = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * 116f;
                Image node = CreateImage(dynastyOrbiters, "LineageNodeSatellite", hardCircleSprite, new Color(1f, 0.78f, 0.32f, 0.9f));
                SetCentered(node.rectTransform, new Vector2(11f, 11f), position);
                node.raycastTarget = false;
            }

            RectTransform functionSatellites = CreateRect(root, "DynastyLegacyFunctionSatellites");
            Stretch(functionSatellites);
            dynastyFunctionSatellitesRoot = functionSatellites.gameObject;
            Color dynastyAccent = new Color(1f, 0.75f, 0.3f, 1f);
            CreatePlanetFunctionSatellite(functionSatellites, "DynastyHouseSatellite", new Vector2(-104f, 104f), dynastyHouseSprite, "ДИНАСТИЯ", dynastyAccent, ShowDynastyHouse);
            CreatePlanetFunctionSatellite(functionSatellites, "DynastyLegacySatellite", new Vector2(104f, 104f), dynastyLegacySprite, "НАСЛЕДИЕ", dynastyAccent, ShowDynastyLegacy);
            CreatePlanetFunctionSatellite(functionSatellites, "DynastyEmpireSatellite", new Vector2(-104f, -104f), dynastyEmpireSprite, "ИМПЕРИЯ СОЛАРИС", dynastyAccent, ShowDynastyEmpire);
            CreatePlanetFunctionSatellite(functionSatellites, "DynastyChronicleSatellite", new Vector2(104f, -104f), dynastyChronicleSprite, "ХРОНИКА", dynastyAccent, OpenChroniclePanel);
            CreatePlanetFunctionSatellite(functionSatellites, "DynastyIntroSatellite", new Vector2(0f, -300f), dynastyLegacySprite, "ИНТРО", dynastyAccent, OpenStoryIntroTest);
            dynastyFunctionSatellitesRoot.SetActive(false);

            RectTransform worldLogoRoot = CreateRect(root, "DynastyLegacyWorldLogo");
            SetCentered(worldLogoRoot, new Vector2(380f, 160f), new Vector2(0f, -190f));

            Image logoGlow = CreateImage(worldLogoRoot, "LogoGlow", softCircleSprite, new Color(0.92f, 0.48f, 0.08f, 0.26f));
            Stretch(logoGlow.rectTransform);
            logoGlow.raycastTarget = false;

            Image worldLogo = CreateImage(worldLogoRoot, "Logo", dynastyWorldLogoSprite, Color.white);
            Stretch(worldLogo.rectTransform);
            worldLogo.preserveAspect = true;
            worldLogo.raycastTarget = false;
            dynastyPlanetLogo = worldLogoRoot;
            functionSatellites.SetAsLastSibling();
        }

        private void CreatePlanetFunctionSatellite(
            RectTransform parent,
            string objectName,
            Vector2 position,
            Sprite sprite,
            string captionText,
            Color color,
            UnityEngine.Events.UnityAction action)
        {
            RectTransform root = CreateRect(parent, objectName);
            SetCentered(root, new Vector2(118f, 100f), position);

            Button hitArea = CreateButton(root, objectName + "HitArea", null, action);
            Stretch(hitArea.image.rectTransform);
            hitArea.image.preserveAspect = false;
            hitArea.image.color = new Color(0f, 0f, 0f, 0.002f);

            Image glow = CreateImage(root, "Glow", softCircleSprite, new Color(color.r, color.g, color.b, 0.42f));
            SetCentered(glow.rectTransform, new Vector2(86f, 86f), new Vector2(0f, 10f));
            glow.raycastTarget = false;

            Button button = CreateButton(root, objectName + "Button", sprite != null ? sprite : hardCircleSprite, action);
            SetCentered(button.image.rectTransform, new Vector2(72f, 72f), new Vector2(0f, 10f));
            button.image.color = sprite != null ? Color.white : color;
            button.image.preserveAspect = true;

            TMP_Text caption = CreateText(root, "Caption", captionText, 12f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchored(caption.rectTransform, new Vector2(0.5f, 0f), new Vector2(118f, 26f), Vector2.zero, new Vector2(0.5f, 0f));
            caption.color = new Color(color.r, color.g, color.b, 0.96f);
        }

        private void RefreshPresenceVisuals()
        {
            if (presenceService == null)
                presenceService = CosmicPresenceService.Ensure();
            if (presenceService == null)
                return;

            RefreshMahjongCitizenshipLabel();

            IReadOnlyList<CosmicChronicleEntry> chronicles = presenceService.Chronicles;
            if (chronicleText != null && chronicles.Count > 0)
            {
                CosmicChronicleEntry latest = chronicles[0];
                chronicleText.text = "<color=#68D7FF><b>ХРОНИКА · " + EscapeRichText(latest.title) + "</b></color>\n" +
                                     EscapeRichText(latest.body) + "\n<size=17><color=#91A9C2>" +
                                     EscapeRichText(FormatWorldName(latest.worldKey)) + " · " + EscapeRichText(FormatChronicleTime(latest.occurredAt)) +
                                     "</color></size>";
            }
            RefreshChroniclePanel();
        }

        private void OpenChroniclePanel()
        {
            if (chroniclePanel == null)
                return;
            RefreshChroniclePanel();
            chroniclePanel.SetActive(true);
            chroniclePanel.transform.SetAsLastSibling();
        }

        private void CloseChroniclePanel()
        {
            if (chroniclePanel != null)
                chroniclePanel.SetActive(false);
        }

        private void RefreshChroniclePanel()
        {
            if (chronicleListText == null || presenceService == null)
                return;

            IReadOnlyList<CosmicChronicleEntry> entries = presenceService.Chronicles;
            if (entries.Count == 0)
            {
                chronicleListText.text = "Хроника ожидает первый подтверждённый факт…";
                return;
            }

            StringBuilder builder = new StringBuilder(1800);
            int count = Mathf.Min(8, entries.Count);
            for (int i = 0; i < count; i++)
            {
                CosmicChronicleEntry entry = entries[i];
                if (entry == null)
                    continue;
                if (builder.Length > 0)
                    builder.Append("\n\n");
                builder.Append("<color=#69D9FF><b>")
                    .Append(EscapeRichText(entry.title))
                    .Append("</b></color>  <size=15><color=#7891AA>")
                    .Append(EscapeRichText(FormatChronicleTime(entry.occurredAt)))
                    .Append("</color></size>\n")
                    .Append(EscapeRichText(entry.body));
                if (!string.IsNullOrWhiteSpace(entry.dynastyName))
                {
                    builder.Append("\n<size=16><color=#B79BFF>Династия: ")
                        .Append(EscapeRichText(entry.dynastyName))
                        .Append("</color></size>");
                }
            }
            chronicleListText.text = builder.ToString();
        }

        private void BindPresenceService()
        {
            presenceService ??= CosmicPresenceService.Ensure();
            if (presenceService == null)
                return;
            presenceService.StateChanged -= OnPresenceStateChanged;
            presenceService.StateChanged += OnPresenceStateChanged;
            presenceService.SnapshotChanged -= OnPresenceSnapshotChanged;
            presenceService.SnapshotChanged += OnPresenceSnapshotChanged;
        }

        private void UnbindPresenceService()
        {
            if (presenceService == null)
                return;
            presenceService.StateChanged -= OnPresenceStateChanged;
            presenceService.SnapshotChanged -= OnPresenceSnapshotChanged;
        }

        private void OnPresenceStateChanged()
        {
            RefreshPresenceVisuals();
        }

        private void OnPresenceSnapshotChanged()
        {
            RefreshPresenceVisuals();
        }

        private void RefreshMahjongCitizenshipLabel()
        {
            if (mahjongPlanetLabel == null || presenceService == null)
                return;

            CosmicPlanetJourney journey = presenceService.MahjongBattleJourney;
            int target = Mathf.Max(1, journey.target);
            int progress = Mathf.Clamp(journey.progress, 0, target);
            if (string.Equals(journey.citizenshipStatus, "citizen", StringComparison.OrdinalIgnoreCase))
            {
                mahjongPlanetLabel.text = "MAHJONG WORLD\n<size=18>ГРАЖДАНИН · РЕПУТАЦИЯ " + journey.reputationPoints + "</size>";
                return;
            }

            mahjongPlanetLabel.text = "MAHJONG WORLD\n<size=18>ПУТЬ ГРАЖДАНИНА · " + progress + "/" + target + " СОПЕРНИКОВ</size>";
        }

        private string BuildMahjongJourneyDetails()
        {
            if (presenceService == null)
                return string.Empty;

            CosmicPlanetJourney journey = presenceService.MahjongBattleJourney;
            int target = Mathf.Max(1, journey.target);
            int progress = Mathf.Clamp(journey.progress, 0, target);
            string citizenship = string.Equals(journey.citizenshipStatus, "citizen", StringComparison.OrdinalIgnoreCase)
                ? "гражданин"
                : progress > 0 ? "кандидат" : "странник";
            return "\n\nMAHJONG BATTLE" +
                   "\nСтатус: " + citizenship +
                   "\nРазные побеждённые соперники: " + progress + "/" + target +
                   "\nРепутация: " + journey.reputationPoints +
                   "\nПопулярность: " + journey.popularityPoints;
        }

        private static int StableHash(string value)
        {
            unchecked
            {
                int hash = 17;
                string safe = value ?? string.Empty;
                for (int i = 0; i < safe.Length; i++)
                    hash = hash * 31 + safe[i];
                return hash;
            }
        }

        private static string FormatWorldName(string worldKey)
        {
            if (string.Equals(worldKey, CosmicPresenceService.MahjongWorld, StringComparison.Ordinal)) return "Mahjong Battle";
            if (string.Equals(worldKey, CosmicPresenceService.SymbiGridWorld, StringComparison.Ordinal)) return "SymbiGrid";
            if (string.Equals(worldKey, CosmicPresenceService.DynastyLegacyWorld, StringComparison.Ordinal)) return "Dynasty: Legacy";
            return "Ядро Symbiosis";
        }

        private static string FormatDuration(double seconds)
        {
            TimeSpan duration = TimeSpan.FromSeconds(Math.Max(0d, seconds));
            return duration.TotalHours >= 1d
                ? Mathf.FloorToInt((float)duration.TotalHours) + " ч " + duration.Minutes + " мин"
                : Math.Max(0, duration.Minutes) + " мин " + duration.Seconds + " сек";
        }

        private static string FormatChronicleTime(string value)
        {
            return DateTime.TryParse(value, out DateTime parsed)
                ? parsed.ToLocalTime().ToString("dd.MM.yyyy HH:mm")
                : "только что";
        }

        private static string EscapeRichText(string value)
        {
            return (value ?? string.Empty).Replace("<", "‹").Replace(">", "›");
        }

        private void CreateChronicleCard(RectTransform parent)
        {
            Button button = CreateTextButton(parent, "OpenChronicle", "ХРОНИКА", OpenChroniclePanel);
            SetAnchored(button.image.rectTransform, new Vector2(0f, 0f), new Vector2(280f, 68f),
                new Vector2(68f, 52f), new Vector2(0f, 0f));
        }

        private void CreateChroniclePanel(RectTransform parent)
        {
            chroniclePanel = new GameObject("ChronicleModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            DLWGameplayModalGuard.Attach(chroniclePanel);
            chroniclePanel.transform.SetParent(parent, false);
            RectTransform modal = chroniclePanel.GetComponent<RectTransform>();
            Stretch(modal);
            Image blocker = chroniclePanel.GetComponent<Image>();
            blocker.color = new Color(0.002f, 0.008f, 0.022f, 0.86f);
            blocker.raycastTarget = true;

            Image window = CreateImage(modal, "ChronicleWindow", null, new Color(0.012f, 0.042f, 0.08f, 0.985f));
            SetAnchored(window.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1120f, 720f), Vector2.zero);

            TMP_Text title = CreateText(window.rectTransform, "Title", "ЖИВАЯ ХРОНИКА SYMBIOSIS", 36f, FontStyles.Bold, TextAlignmentOptions.Left);
            SetAnchored(title.rectTransform, new Vector2(0f, 1f), new Vector2(760f, 58f), new Vector2(46f, -40f), new Vector2(0f, 1f));
            title.color = new Color(0.42f, 0.86f, 1f, 1f);

            TMP_Text subtitle = CreateText(window.rectTransform, "Subtitle", "Подтверждённые события миров и династий", 18f, FontStyles.Normal, TextAlignmentOptions.Left);
            SetAnchored(subtitle.rectTransform, new Vector2(0f, 1f), new Vector2(760f, 36f), new Vector2(48f, -92f), new Vector2(0f, 1f));
            subtitle.color = new Color(0.61f, 0.73f, 0.84f, 0.9f);

            Image listBackground = CreateImage(window.rectTransform, "ChronicleList", null, new Color(0.018f, 0.065f, 0.115f, 0.82f));
            SetAnchored(listBackground.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1020f, 520f), new Vector2(0f, -34f));

            chronicleListText = CreateText(listBackground.rectTransform, "Entries", "Хроника ожидает первый подтверждённый факт…", 20f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            Stretch(chronicleListText.rectTransform, new Vector2(30f, 24f), new Vector2(-30f, -24f));
            chronicleListText.color = new Color(0.78f, 0.88f, 0.96f, 1f);
            chronicleListText.overflowMode = TextOverflowModes.Ellipsis;

            Button close = CreateTextButton(window.rectTransform, "CloseChronicle", "ЗАКРЫТЬ ХРОНИКУ", CloseChroniclePanel);
            SetAnchored(close.image.rectTransform, new Vector2(1f, 0f), new Vector2(280f, 58f), new Vector2(-46f, 34f), new Vector2(1f, 0f));

            chroniclePanel.SetActive(false);
        }

        private void CreateDynastyHub(RectTransform parent)
        {
            dynastyHubPanel = new GameObject("DynastyLegacyHub", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            dynastyHubPanel.transform.SetParent(parent, false);
            RectTransform modal = dynastyHubPanel.GetComponent<RectTransform>();
            Stretch(modal);
            Image blocker = dynastyHubPanel.GetComponent<Image>();
            blocker.color = new Color(0.002f, 0.006f, 0.018f, 0.94f);
            blocker.raycastTarget = true;

            Image window = CreateImage(modal, "DynastyHubWindow", null, new Color(0.018f, 0.025f, 0.045f, 0.995f));
            SetAnchored(window.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1700f, 900f), Vector2.zero);

            Image topLine = CreateImage(window.rectTransform, "ImperialTopLine", null, new Color(0.82f, 0.58f, 0.2f, 0.95f));
            SetAnchored(topLine.rectTransform, new Vector2(0.5f, 1f), new Vector2(1600f, 3f), new Vector2(0f, -96f), new Vector2(0.5f, 1f));
            topLine.raycastTarget = false;

            dynastyHubTitleText = CreateText(window.rectTransform, "Title", "DYNASTY: LEGACY", 42f, FontStyles.Bold, TextAlignmentOptions.Left);
            SetAnchored(dynastyHubTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(920f, 60f), new Vector2(54f, -28f), new Vector2(0f, 1f));
            dynastyHubTitleText.color = new Color(1f, 0.8f, 0.42f, 1f);

            TMP_Text subtitle = CreateText(window.rectTransform, "Subtitle", "СТОЛИЧНЫЙ ЦЕНТР РОДА · ЖИВОЕ НАСЛЕДИЕ", 17f, FontStyles.Bold, TextAlignmentOptions.Left);
            SetAnchored(subtitle.rectTransform, new Vector2(0f, 1f), new Vector2(880f, 34f), new Vector2(57f, -72f), new Vector2(0f, 1f));
            subtitle.color = new Color(0.4f, 0.84f, 1f, 0.84f);
            subtitle.characterSpacing = 3f;

            Button close = CreateTextButton(window.rectTransform, "CloseDynastyHub", "ВЕРНУТЬСЯ В КОСМОС", CloseDynastyHub);
            SetAnchored(close.image.rectTransform, new Vector2(1f, 1f), new Vector2(300f, 58f), new Vector2(-48f, -30f), new Vector2(1f, 1f));
            close.image.color = new Color(0.16f, 0.105f, 0.04f, 0.98f);
            TMP_Text closeLabel = close.GetComponentInChildren<TMP_Text>();
            if (closeLabel != null) closeLabel.color = new Color(1f, 0.82f, 0.48f, 1f);

            Image summaryPanel = CreateImage(window.rectTransform, "DynastySummary", null, new Color(0.025f, 0.075f, 0.105f, 0.9f));
            SetCentered(summaryPanel.rectTransform, new Vector2(320f, 700f), new Vector2(-650f, -48f));
            CreateDynastyPanelHeading(summaryPanel.rectTransform, "ПЕЧАТЬ ДИНАСТИИ", new Color(0.43f, 0.87f, 1f, 1f));
            dynastyHubSummaryText = CreateText(summaryPanel.rectTransform, "Summary", string.Empty, 20f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            SetAnchored(dynastyHubSummaryText.rectTransform, new Vector2(0.5f, 1f), new Vector2(270f, 430f), new Vector2(0f, -104f), new Vector2(0.5f, 1f));
            dynastyHubSummaryText.color = new Color(0.78f, 0.88f, 0.95f, 1f);

            TMP_Text inheritance = CreateText(summaryPanel.rectTransform, "InheritanceRule",
                "<color=#E9B85B><b>ЗАКОН НАСЛЕДИЯ</b></color>\n<size=17>Активные профили усиливают род. Завершённые жизни позднее оставят постоянные черты династии.</size>",
                19f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            SetAnchored(inheritance.rectTransform, new Vector2(0.5f, 0f), new Vector2(270f, 150f), new Vector2(0f, 28f), new Vector2(0.5f, 0f));
            inheritance.color = new Color(0.74f, 0.82f, 0.9f, 1f);

            Image treePanel = CreateImage(window.rectTransform, "LineageTree", null, new Color(0.025f, 0.035f, 0.058f, 0.96f));
            SetCentered(treePanel.rectTransform, new Vector2(760f, 700f), new Vector2(-80f, -48f));
            CreateDynastyPanelHeading(treePanel.rectTransform, "ЖИВОЕ ДРЕВО РОДА", new Color(1f, 0.78f, 0.35f, 1f));

            CreateDynastyConnection(treePanel.rectTransform, new Vector2(0f, 138f), new Vector2(-215f, -62f));
            CreateDynastyConnection(treePanel.rectTransform, new Vector2(0f, 138f), new Vector2(215f, -62f));
            CreateDynastyConnection(treePanel.rectTransform, new Vector2(-215f, -62f), new Vector2(215f, -62f));

            CreateDynastyProfileNode(treePanel.rectTransform, 0, new Vector2(0f, 138f));
            CreateDynastyProfileNode(treePanel.rectTransform, 1, new Vector2(-215f, -62f));
            CreateDynastyProfileNode(treePanel.rectTransform, 2, new Vector2(215f, -62f));

            TMP_Text expansionTitle = CreateText(treePanel.rectTransform, "ExpansionTitle", "РАСШИРЕНИЕ ДИНАСТИИ · 3 БЕСПЛАТНЫХ МЕСТА / 8 СТАРТОВЫХ", 16f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetCentered(expansionTitle.rectTransform, new Vector2(700f, 30f), new Vector2(0f, -224f));
            expansionTitle.color = new Color(0.72f, 0.8f, 0.9f, 0.9f);

            for (int i = 0; i < 8; i++)
            {
                int slotNumber = i + 1;
                bool free = slotNumber <= 3;
                float x = -315f + i * 90f;
                Button slot = CreateTextButton(treePanel.rectTransform, "ExpansionSlot" + slotNumber,
                    free ? slotNumber + "\nСВОБОДНО" : slotNumber + "\nРАСШИРИТЬ",
                    free ? () => ShowDynastyProfileSlot(slotNumber - 1) : () => ShowDynastyExpansion(slotNumber));
                SetCentered(slot.image.rectTransform, new Vector2(78f, 58f), new Vector2(x, -278f));
                slot.image.color = free
                    ? new Color(0.14f, 0.105f, 0.045f, 0.98f)
                    : new Color(0.035f, 0.09f, 0.115f, 0.92f);
                TMP_Text slotLabel = slot.GetComponentInChildren<TMP_Text>();
                dynastyExpansionSlotTexts[i] = slotLabel;
                if (slotLabel != null)
                {
                    slotLabel.fontSize = 12f;
                    slotLabel.color = free ? new Color(1f, 0.8f, 0.42f, 1f) : new Color(0.45f, 0.78f, 0.9f, 0.88f);
                }
            }

            Image eventPanel = CreateImage(window.rectTransform, "ImperialEvent", null, new Color(0.07f, 0.035f, 0.04f, 0.94f));
            SetCentered(eventPanel.rectTransform, new Vector2(400f, 700f), new Vector2(585f, -48f));
            CreateDynastyPanelHeading(eventPanel.rectTransform, "ИМПЕРСКОЕ СОБЫТИЕ", new Color(1f, 0.58f, 0.34f, 1f));

            TMP_Text eventTitle = CreateText(eventPanel.rectTransform, "EventTitle", "ВОССТАНОВЛЕНИЕ СТЕНЫ", 25f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchored(eventTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(350f, 70f), new Vector2(0f, -105f), new Vector2(0.5f, 1f));
            eventTitle.color = new Color(1f, 0.77f, 0.42f, 1f);

            TMP_Text eventBody = CreateText(eventPanel.rectTransform, "EventBody",
                "После выброса коррозии Империя Соларис укрепляет внешнюю стену.\n\nТребуются камни и активность граждан. Присутствие на платформе заряжает вклад вашей династии.",
                20f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            SetAnchored(eventBody.rectTransform, new Vector2(0.5f, 1f), new Vector2(340f, 250f), new Vector2(0f, -190f), new Vector2(0.5f, 1f));
            eventBody.color = new Color(0.84f, 0.82f, 0.85f, 1f);

            Image progressTrack = CreateImage(eventPanel.rectTransform, "ContributionTrack", null, new Color(0.015f, 0.025f, 0.04f, 1f));
            SetCentered(progressTrack.rectTransform, new Vector2(310f, 22f), new Vector2(0f, -160f));
            Image progressFill = CreateImage(progressTrack.rectTransform, "ContributionFill", null, new Color(0.22f, 0.82f, 0.9f, 1f));
            dynastyEventProgressFill = progressFill.rectTransform;
            dynastyEventProgressFill.anchorMin = new Vector2(0f, 0.5f);
            dynastyEventProgressFill.anchorMax = new Vector2(0f, 0.5f);
            dynastyEventProgressFill.pivot = new Vector2(0f, 0.5f);
            dynastyEventProgressFill.anchoredPosition = Vector2.zero;
            dynastyEventProgressFill.sizeDelta = new Vector2(0f, 16f);
            progressFill.raycastTarget = false;

            dynastyEventProgressText = CreateText(eventPanel.rectTransform, "ContributionText", "ВКЛАД: 0%", 17f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetCentered(dynastyEventProgressText.rectTransform, new Vector2(330f, 34f), new Vector2(0f, -198f));
            dynastyEventProgressText.color = new Color(0.48f, 0.9f, 1f, 1f);

            TMP_Text reward = CreateText(eventPanel.rectTransform, "Reward",
                "<color=#E9B85B><b>НАГРАДА ЭТАПА</b></color>\nСлава рода +25\nИмперская репутация +10\nПраво безопасной орбиты",
                19f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            SetAnchored(reward.rectTransform, new Vector2(0.5f, 0f), new Vector2(340f, 150f), new Vector2(0f, 36f), new Vector2(0.5f, 0f));
            reward.color = new Color(0.82f, 0.86f, 0.9f, 1f);

            dynastyHubPanel.SetActive(false);
        }

        private void CreateDynastyPanelHeading(RectTransform parent, string textValue, Color color)
        {
            TMP_Text heading = CreateText(parent, "Heading", textValue, 19f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchored(heading.rectTransform, new Vector2(0.5f, 1f), new Vector2(parent.sizeDelta.x - 36f, 38f), new Vector2(0f, -34f), new Vector2(0.5f, 1f));
            heading.color = color;
            heading.characterSpacing = 2f;
        }

        private void CreateDynastyConnection(RectTransform parent, Vector2 start, Vector2 end)
        {
            Vector2 delta = end - start;
            Image line = CreateImage(parent, "LineageConnection", null, new Color(0.78f, 0.55f, 0.2f, 0.48f));
            SetCentered(line.rectTransform, new Vector2(delta.magnitude, 3f), (start + end) * 0.5f);
            line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            line.raycastTarget = false;
        }

        private void CreateDynastyProfileNode(RectTransform parent, int slotIndex, Vector2 position)
        {
            RectTransform root = CreateRect(parent, "DynastyProfileSlot" + (slotIndex + 1));
            SetCentered(root, new Vector2(230f, 184f), position);

            Image glow = CreateImage(root, "Glow", softCircleSprite, new Color(1f, 0.64f, 0.18f, 0.2f));
            SetCentered(glow.rectTransform, new Vector2(244f, 206f), Vector2.zero);
            glow.raycastTarget = false;

            int capturedSlot = slotIndex;
            Button panelButton = CreateButton(root, "ProfileButton", null, () => ShowDynastyProfileSlot(capturedSlot));
            Stretch(panelButton.image.rectTransform);
            panelButton.image.preserveAspect = false;
            panelButton.image.color = new Color(0.045f, 0.07f, 0.095f, 0.98f);
            dynastySlotPanelImages[slotIndex] = panelButton.image;

            Image portrait = CreateImage(root, "Portrait", hardCircleSprite, new Color(0.18f, 0.68f, 0.82f, 1f));
            SetCentered(portrait.rectTransform, new Vector2(66f, 66f), new Vector2(0f, 38f));
            portrait.raycastTarget = false;

            TMP_Text number = CreateText(root, "SlotNumber", (slotIndex + 1).ToString(), 28f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetCentered(number.rectTransform, new Vector2(60f, 60f), new Vector2(0f, 38f));
            number.color = new Color(0.02f, 0.035f, 0.055f, 1f);

            dynastySlotRoleTexts[slotIndex] = CreateText(root, "Role", string.Empty, 13f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetCentered(dynastySlotRoleTexts[slotIndex].rectTransform, new Vector2(210f, 24f), new Vector2(0f, -4f));
            dynastySlotRoleTexts[slotIndex].color = new Color(1f, 0.76f, 0.34f, 1f);

            dynastySlotNameTexts[slotIndex] = CreateText(root, "Name", string.Empty, 21f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetCentered(dynastySlotNameTexts[slotIndex].rectTransform, new Vector2(210f, 34f), new Vector2(0f, -34f));
            dynastySlotNameTexts[slotIndex].color = new Color(0.88f, 0.95f, 1f, 1f);

            dynastySlotDetailTexts[slotIndex] = CreateText(root, "Details", string.Empty, 13f, FontStyles.Normal, TextAlignmentOptions.Center);
            SetCentered(dynastySlotDetailTexts[slotIndex].rectTransform, new Vector2(210f, 42f), new Vector2(0f, -72f));
            dynastySlotDetailTexts[slotIndex].color = new Color(0.58f, 0.75f, 0.86f, 0.92f);
        }

        private void CreateCorePanel(RectTransform parent)
        {
            corePanel = new GameObject("SolarCoreModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            DLWGameplayModalGuard.Attach(corePanel);
            corePanel.transform.SetParent(parent, false);
            RectTransform modal = corePanel.GetComponent<RectTransform>();
            Stretch(modal);
            Image blocker = corePanel.GetComponent<Image>();
            blocker.color = new Color(0.002f, 0.008f, 0.022f, 0.74f);
            blocker.raycastTarget = true;

            Image panelImage = CreateImage(modal, "SolarCorePanel", null, new Color(0.015f, 0.045f, 0.09f, 0.98f));
            RectTransform panel = panelImage.rectTransform;
            SetAnchored(panel, new Vector2(0.5f, 0.5f), new Vector2(660f, 460f), Vector2.zero);

            TMP_Text title = CreateText(panel, "Title", "ЯДРО SYMBIOSIS", 38f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchored(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(560f, 64f), new Vector2(0f, -62f), new Vector2(0.5f, 1f));
            title.color = new Color(1f, 0.83f, 0.42f, 1f);

            coreBody = CreateText(panel, "Body",
                "Центральная точка связи с платформой.\n\nПрофиль и гражданство  ·  Настройки\nСвязь с разработчиками  ·  Глобальные хроники\nИмперские события  ·  Состояние Вселенной",
                25f, FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchored(coreBody.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(570f, 220f), new Vector2(0f, 4f));
            coreBody.color = new Color(0.79f, 0.88f, 0.96f, 1f);

            coreCountdown = CreateText(panel, "Countdown", string.Empty, 17f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchored(coreCountdown.rectTransform, new Vector2(0.5f, 0f), new Vector2(460f, 34f), new Vector2(0f, 102f), new Vector2(0.5f, 0f));
            coreCountdown.color = new Color(0.46f, 0.78f, 1f, 0.9f);

            coreCloseButton = CreateTextButton(panel, "Close", "ЗАКРЫТЬ СООБЩЕНИЕ", CloseCorePanel);
            SetAnchored(coreCloseButton.image.rectTransform, new Vector2(0.5f, 0f), new Vector2(360f, 64f), new Vector2(0f, 34f), new Vector2(0.5f, 0f));
            coreCloseButton.gameObject.SetActive(false);

            corePanel.SetActive(false);
        }

        private void OpenCorePanel()
        {
            SetCelestialFocus(CelestialFocus.Sun);
            string introSeenKey = ResolveCoreIntroSeenKey();
            bool introSeen = PlayerPrefs.GetInt(introSeenKey, 0) == 1;
            if (introSeen || corePanel == null)
                return;

            corePanel.SetActive(true);
            corePanel.transform.SetAsLastSibling();

            if (coreIntroRoutine != null)
            {
                StopCoroutine(coreIntroRoutine);
                coreIntroRoutine = null;
            }

            corePanelShowingIntro = true;
            coreBody.fontSize = 25f;
            coreBody.text = "Центральная точка связи с платформой.\n\nПрофиль и гражданство  ·  Настройки\nСвязь с разработчиками  ·  Глобальные хроники\nИмперские события  ·  Состояние Вселенной";
            coreCloseButton.gameObject.SetActive(false);
            coreIntroRoutine = StartCoroutine(CoreIntroCountdown());
        }

        private void SelectMahjongPlanet()
        {
            SetCelestialFocus(CelestialFocus.Mahjong);
        }

        private void SelectSymbiGridPlanet()
        {
            SetCelestialFocus(CelestialFocus.SymbiGrid);
        }

        private void SelectDynastyPlanet()
        {
            if (celestialFocus == CelestialFocus.DynastyLegacy)
            {
                OpenDynastyLegacyWorld();
                return;
            }
            SetCelestialFocus(CelestialFocus.DynastyLegacy);
        }

        private void OpenDynastyLegacyWorld()
        {
            if (!Application.CanStreamedLevelBeLoaded(DynastyWorldSceneName))
            {
                ShowFormationStatus("DYNASTY: LEGACY");
                return;
            }

            PlayerPrefs.SetInt(PendingCosmicFocusKey, (int)CelestialFocus.DynastyLegacy);
            PlayerPrefs.SetInt(DLWCharacterSwitcherRuntime.StartupSelectionPreferenceKey, 1);
            PlayerPrefs.Save();
            SceneNavigator.SetMainReturnSceneOverride(CosmicMainSceneName);
            SceneManager.LoadScene(DynastyWorldSceneName);
        }

        private void OpenStoryIntroTest()
        {
            Debug.Log("[StoryAwakeningIntro] Main-menu preview requested.");
            StartCoroutine(PlayStoryIntroTestRoutine());
        }

        private IEnumerator PlayStoryIntroTestRoutine()
        {
            StoryAwakeningIntro intro = FindAnyObjectByType<StoryAwakeningIntro>(FindObjectsInactive.Include);
            if (intro == null)
                intro = gameObject.AddComponent<StoryAwakeningIntro>();

            yield return intro.PlayPreview();
        }

        private void AttachCelestialGesture(GameObject target, CelestialFocus source, bool emptySpace)
        {
            if (target == null)
                return;

            CosmicMapGestureSurface gesture = target.GetComponent<CosmicMapGestureSurface>();
            if (gesture == null)
                gesture = target.AddComponent<CosmicMapGestureSurface>();
            gesture.Configure(this, (int)source, emptySpace);
        }

        internal void BeginCelestialGesture(int sourceValue, Vector2 pointerPosition)
        {
            celestialGestureDragging = true;
            celestialGestureStartPointer = pointerPosition;
            celestialGestureDelta = Vector2.zero;
        }

        internal void UpdateCelestialGesture(Vector2 pointerPosition)
        {
            if (!celestialGestureDragging)
                return;

            float scaleFactor = canvas != null ? Mathf.Max(0.01f, canvas.scaleFactor) : 1f;
            celestialGestureDelta = Vector2.ClampMagnitude((pointerPosition - celestialGestureStartPointer) / scaleFactor, 460f);

        }

        internal void EndCelestialGesture(Vector2 pointerPosition)
        {
            if (!celestialGestureDragging)
                return;

            UpdateCelestialGesture(pointerPosition);
            const float activationDistance = 72f;
            CelestialFocus destination = celestialFocus;

            if (celestialGestureDelta.magnitude >= activationDistance)
                destination = ResolveGestureDestination(celestialGestureDelta);

            celestialGestureDragging = false;
            celestialGestureDelta = Vector2.zero;
            FocusCelestialBodyFromGesture(destination);
        }

        internal void CancelCelestialGesture()
        {
            if (!celestialGestureDragging)
                return;

            celestialGestureDragging = false;
            celestialGestureDelta = Vector2.zero;
            SetCelestialFocus(celestialFocus);
        }

        internal void ReturnToCosmicOverview()
        {
            if (celestialGestureDragging)
                return;
            SetCelestialFocus(CelestialFocus.None);
        }

        private void FocusCelestialBodyFromGesture(CelestialFocus focus)
        {
            SetCelestialFocus(focus);
        }

        private CelestialFocus ResolveGestureDestination(Vector2 delta)
        {
            if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y))
                return ResolveHorizontalCelestialNeighbour(delta.x < 0f);
            return delta.y >= 0f ? CelestialFocus.DynastyLegacy : CelestialFocus.Sun;
        }

        private CelestialFocus ResolveHorizontalCelestialNeighbour(bool swipeLeft)
        {
            return celestialFocus switch
            {
                CelestialFocus.SymbiGrid => swipeLeft ? CelestialFocus.Sun : CelestialFocus.DynastyLegacy,
                CelestialFocus.Mahjong => swipeLeft ? CelestialFocus.DynastyLegacy : CelestialFocus.Sun,
                CelestialFocus.DynastyLegacy => swipeLeft ? CelestialFocus.SymbiGrid : CelestialFocus.Mahjong,
                _ => swipeLeft ? CelestialFocus.Mahjong : CelestialFocus.SymbiGrid
            };
        }

        private void SetCelestialFocus(CelestialFocus focus, bool immediate = false)
        {
            celestialFocus = focus;
            SetSunSelected(focus == CelestialFocus.Sun);
            RefreshSelectedWorldIdentity(focus);

            if (mahjongFunctionSatellitesRoot != null)
                mahjongFunctionSatellitesRoot.SetActive(focus == CelestialFocus.Mahjong);
            if (symbiGridFunctionSatellitesRoot != null)
                symbiGridFunctionSatellitesRoot.SetActive(focus == CelestialFocus.SymbiGrid);
            if (dynastyFunctionSatellitesRoot != null)
                dynastyFunctionSatellitesRoot.SetActive(focus == CelestialFocus.DynastyLegacy);
            if (platformLogoRoot != null)
                platformLogoRoot.SetActive(focus == CelestialFocus.None || focus == CelestialFocus.Sun);

            switch (focus)
            {
                case CelestialFocus.Sun:
                    sunTargetPosition = Vector2.zero;
                    mahjongTargetPosition = new Vector2(940f, 82f);
                    symbiGridTargetPosition = new Vector2(-940f, 82f);
                    dynastyTargetPosition = new Vector2(0f, -620f);
                    sunTargetScale = 1.1f;
                    mahjongTargetScale = 0.46f;
                    symbiGridTargetScale = 0.46f;
                    dynastyTargetScale = 0.44f;
                    sunTargetAlpha = 1f;
                    mahjongTargetAlpha = 0.16f;
                    symbiGridTargetAlpha = 0.16f;
                    dynastyTargetAlpha = 0.12f;
                    neuralLinksTargetAlpha = 0.06f;
                    break;
                case CelestialFocus.Mahjong:
                    sunTargetPosition = new Vector2(-470f, 12f);
                    mahjongTargetPosition = new Vector2(0f, 34f);
                    symbiGridTargetPosition = new Vector2(-790f, 70f);
                    dynastyTargetPosition = new Vector2(0f, -470f);
                    sunTargetScale = 0.64f;
                    mahjongTargetScale = 1.32f;
                    symbiGridTargetScale = 0.54f;
                    dynastyTargetScale = 0.52f;
                    sunTargetAlpha = 0.4f;
                    mahjongTargetAlpha = 1f;
                    symbiGridTargetAlpha = 0.2f;
                    dynastyTargetAlpha = 0.15f;
                    neuralLinksTargetAlpha = 0f;
                    break;
                case CelestialFocus.SymbiGrid:
                    sunTargetPosition = new Vector2(470f, 12f);
                    mahjongTargetPosition = new Vector2(790f, 70f);
                    symbiGridTargetPosition = new Vector2(0f, 34f);
                    dynastyTargetPosition = new Vector2(0f, -470f);
                    sunTargetScale = 0.64f;
                    mahjongTargetScale = 0.54f;
                    symbiGridTargetScale = 1.32f;
                    dynastyTargetScale = 0.52f;
                    sunTargetAlpha = 0.4f;
                    mahjongTargetAlpha = 0.2f;
                    symbiGridTargetAlpha = 1f;
                    dynastyTargetAlpha = 0.15f;
                    neuralLinksTargetAlpha = 0f;
                    break;
                case CelestialFocus.DynastyLegacy:
                    sunTargetPosition = new Vector2(0f, 350f);
                    mahjongTargetPosition = new Vector2(800f, 82f);
                    symbiGridTargetPosition = new Vector2(-800f, 82f);
                    dynastyTargetPosition = new Vector2(0f, 28f);
                    sunTargetScale = 1.35f;
                    mahjongTargetScale = 0.5f;
                    symbiGridTargetScale = 0.5f;
                    dynastyTargetScale = 1.4f;
                    sunTargetAlpha = 0.82f;
                    mahjongTargetAlpha = 0.16f;
                    symbiGridTargetAlpha = 0.16f;
                    dynastyTargetAlpha = 1f;
                    neuralLinksTargetAlpha = 0f;
                    break;
                default:
                    sunTargetPosition = new Vector2(0f, 180f);
                    mahjongTargetPosition = new Vector2(505f, -110f);
                    symbiGridTargetPosition = new Vector2(-505f, -110f);
                    dynastyTargetPosition = new Vector2(0f, -110f);
                    sunTargetScale = 1f;
                    mahjongTargetScale = 1f;
                    symbiGridTargetScale = 1f;
                    dynastyTargetScale = 1f;
                    sunTargetAlpha = 1f;
                    mahjongTargetAlpha = 1f;
                    symbiGridTargetAlpha = 1f;
                    dynastyTargetAlpha = 1f;
                    neuralLinksTargetAlpha = 1f;
                    break;
            }

            if (immediate)
                ApplyCelestialFocusVisualsImmediately();
        }

        private void RefreshSelectedWorldIdentity(CelestialFocus focus)
        {
            if (selectedWorldIdentityRoot == null || selectedWorldIdentityImage == null)
                return;

            Sprite logo = focus switch
            {
                CelestialFocus.Mahjong => mahjongWorldLogoSprite,
                CelestialFocus.SymbiGrid => symbiGridWorldLogoSprite,
                CelestialFocus.DynastyLegacy => dynastyWorldLogoSprite,
                _ => null
            };

            selectedWorldIdentityImage.sprite = logo;
            selectedWorldIdentityImage.material = null;
            selectedWorldIdentityRoot.SetActive(logo != null);
            if (logo != null)
                selectedWorldIdentityRoot.transform.SetAsLastSibling();
        }

        private void UpdateCelestialFocusVisuals(float delta)
        {
            float blend = 1f - Mathf.Exp(-6.5f * Mathf.Max(0f, delta));
            AnimateCelestialBody(sunSystemRoot, sunSystemCanvasGroup, sunTargetPosition, sunTargetScale, sunTargetAlpha, blend);
            AnimateCelestialBody(mahjongSystemRoot, mahjongSystemCanvasGroup, mahjongTargetPosition, mahjongTargetScale, mahjongTargetAlpha, blend);
            AnimateCelestialBody(symbiGridSystemRoot, symbiGridSystemCanvasGroup, symbiGridTargetPosition, symbiGridTargetScale, symbiGridTargetAlpha, blend);
            AnimateCelestialBody(dynastySystemRoot, dynastySystemCanvasGroup, dynastyTargetPosition, dynastyTargetScale, dynastyTargetAlpha, blend);
            if (neuralLinksCanvasGroup != null)
                neuralLinksCanvasGroup.alpha = Mathf.Lerp(neuralLinksCanvasGroup.alpha, neuralLinksTargetAlpha, blend);
        }

        private void UpdatePlanetLogoVisuals(float delta)
        {
            float blend = 1f - Mathf.Exp(-7.5f * Mathf.Max(0f, delta));
            AnimatePlatformLogo(blend);
            AnimatePlanetLogo(mahjongPlanetLogo, celestialFocus == CelestialFocus.Mahjong,
                new Vector2(0f, -205f), new Vector2(260f, 92f), new Vector2(0f, 245f), new Vector2(500f, 170f), blend);
            AnimatePlanetLogo(symbiGridPlanetLogo, celestialFocus == CelestialFocus.SymbiGrid,
                new Vector2(0f, -205f), new Vector2(300f, 106f), new Vector2(0f, 245f), new Vector2(540f, 190f), blend);
            AnimatePlanetLogo(dynastyPlanetLogo, celestialFocus == CelestialFocus.DynastyLegacy,
                new Vector2(0f, -190f), new Vector2(380f, 160f), new Vector2(0f, 255f), new Vector2(620f, 235f), blend);
        }

        private void AnimatePlatformLogo(float blend)
        {
            RectTransform logo = platformLogoRoot != null ? platformLogoRoot.transform as RectTransform : null;
            if (logo == null)
                return;

            // When the Sun is focused its satellites occupy the upper row. Move
            // the large platform mark completely beyond the viewport instead of
            // letting it sit behind their readable labels.
            Vector2 target = celestialFocus == CelestialFocus.Sun
                ? new Vector2(0f, 760f)
                : new Vector2(0f, 246f);
            logo.anchoredPosition = Vector2.Lerp(logo.anchoredPosition, target, blend);
        }

        private static void AnimatePlanetLogo(RectTransform logo, bool selected, Vector2 restingPosition, Vector2 restingSize, Vector2 selectedPosition, Vector2 selectedSize, float blend)
        {
            if (logo == null)
                return;

            logo.anchoredPosition = Vector2.Lerp(logo.anchoredPosition, selected ? selectedPosition : restingPosition, blend);
            logo.sizeDelta = Vector2.Lerp(logo.sizeDelta, selected ? selectedSize : restingSize, blend);
        }

        private void ApplyCelestialFocusVisualsImmediately()
        {
            SetCelestialBodyState(sunSystemRoot, sunSystemCanvasGroup, sunTargetPosition, sunTargetScale, sunTargetAlpha);
            SetCelestialBodyState(mahjongSystemRoot, mahjongSystemCanvasGroup, mahjongTargetPosition, mahjongTargetScale, mahjongTargetAlpha);
            SetCelestialBodyState(symbiGridSystemRoot, symbiGridSystemCanvasGroup, symbiGridTargetPosition, symbiGridTargetScale, symbiGridTargetAlpha);
            SetCelestialBodyState(dynastySystemRoot, dynastySystemCanvasGroup, dynastyTargetPosition, dynastyTargetScale, dynastyTargetAlpha);
            if (neuralLinksCanvasGroup != null)
                neuralLinksCanvasGroup.alpha = neuralLinksTargetAlpha;

            RectTransform platformLogo = platformLogoRoot != null ? platformLogoRoot.transform as RectTransform : null;
            if (platformLogo != null)
                platformLogo.anchoredPosition = celestialFocus == CelestialFocus.Sun
                    ? new Vector2(0f, 760f)
                    : new Vector2(0f, 246f);

            SetPlanetLogoState(mahjongPlanetLogo, celestialFocus == CelestialFocus.Mahjong,
                new Vector2(0f, -205f), new Vector2(260f, 92f), new Vector2(0f, 245f), new Vector2(500f, 170f));
            SetPlanetLogoState(symbiGridPlanetLogo, celestialFocus == CelestialFocus.SymbiGrid,
                new Vector2(0f, -205f), new Vector2(300f, 106f), new Vector2(0f, 245f), new Vector2(540f, 190f));
            SetPlanetLogoState(dynastyPlanetLogo, celestialFocus == CelestialFocus.DynastyLegacy,
                new Vector2(0f, -190f), new Vector2(380f, 160f), new Vector2(0f, 255f), new Vector2(620f, 235f));
        }

        private static void SetPlanetLogoState(RectTransform logo, bool selected, Vector2 restingPosition, Vector2 restingSize, Vector2 selectedPosition, Vector2 selectedSize)
        {
            if (logo == null)
                return;
            logo.anchoredPosition = selected ? selectedPosition : restingPosition;
            logo.sizeDelta = selected ? selectedSize : restingSize;
        }

        private static void AnimateCelestialBody(RectTransform root, CanvasGroup group, Vector2 targetPosition, float targetScale, float targetAlpha, float blend)
        {
            if (root != null)
            {
                root.anchoredPosition = Vector2.Lerp(root.anchoredPosition, targetPosition, blend);
                root.localScale = Vector3.Lerp(root.localScale, Vector3.one * targetScale, blend);
            }
            if (group != null)
                group.alpha = Mathf.Lerp(group.alpha, targetAlpha, blend);
        }

        private static void SetCelestialBodyState(RectTransform root, CanvasGroup group, Vector2 position, float scale, float alpha)
        {
            if (root != null)
            {
                root.anchoredPosition = position;
                root.localScale = Vector3.one * scale;
            }
            if (group != null)
                group.alpha = alpha;
        }

        private void SetSunSelected(bool selected)
        {
            sunSelected = selected;
            if (solarSatelliteOrbit != null)
                solarSatelliteOrbit.SetActive(selected);
            if (solarSatelliteMenuRoot != null)
                solarSatelliteMenuRoot.SetActive(selected);
        }

        private IEnumerator CoreIntroCountdown()
        {
            float unlockAt = Time.unscaledTime + CoreIntroLockSeconds;
            while (Time.unscaledTime < unlockAt)
            {
                int seconds = Mathf.Max(1, Mathf.CeilToInt(unlockAt - Time.unscaledTime));
                if (coreCountdown != null)
                {
                    coreCountdown.text = "СООБЩЕНИЕ МОЖНО ЗАКРЫТЬ ЧЕРЕЗ " + seconds + " СЕК.";
                }

                yield return null;
            }

            if (coreCountdown != null)
            {
                coreCountdown.text = "СООБЩЕНИЕ ПРОЧИТАНО";
            }

            if (coreCloseButton != null)
            {
                coreCloseButton.gameObject.SetActive(true);
            }

            coreIntroRoutine = null;
        }

        private void CloseCorePanel()
        {
            if (corePanel != null)
            {
                string introSeenKey = ResolveCoreIntroSeenKey();
                if (corePanelShowingIntro && PlayerPrefs.GetInt(introSeenKey, 0) == 0)
                {
                    PlayerPrefs.SetInt(introSeenKey, 1);
                    PlayerPrefs.Save();
                }

                corePanel.SetActive(false);
            }
        }

        private void ShowMahjongCitizenship()
        {
            string details = string.IsNullOrWhiteSpace(BuildMahjongJourneyDetails())
                ? "Данные пути гражданина загружаются…"
                : BuildMahjongJourneyDetails().Trim();
            ShowPlanetInformation("ГРАЖДАНСТВО MAHJONG", details);
        }

        private void ShowSymbiGridModes()
        {
            ShowPlanetInformation(
                "РЕЖИМЫ SYMBIGRID",
                "CLASSIC GRID  ·  RETRO GRID  ·  SYMBIMINE\n\nСпутник режимов синхронизирован с логическим ядром планеты.");
        }

        private void ShowDynastyHouse()
        {
            OpenDynastyHub();
        }

        private void ShowDynastyLegacy()
        {
            ShowPlanetInformation(
                "НАСЛЕДИЕ",
                "Каждая жизнь профиля оставляет династии славу, черты и историю. Наследники продолжают путь, сохраняя достижения рода.");
        }

        private void ShowDynastyEmpire()
        {
            ShowPlanetInformation(
                "ИМПЕРИЯ СОЛАРИС",
                "Граждане выполняют имперские нормы и события, укрепляют безопасные зоны и увеличивают вклад династии в общий фонд мира.");
        }

        private void OpenDynastyHub()
        {
            if (dynastyHubPanel == null)
                return;

            RefreshDynastyHub();
            dynastyHubPanel.SetActive(true);
            dynastyHubPanel.transform.SetAsLastSibling();
        }

        private void CloseDynastyHub()
        {
            if (dynastyHubPanel != null)
                dynastyHubPanel.SetActive(false);
        }

        private void RefreshDynastyHub()
        {
            PlayerProfile profile = ProfileService.I != null ? ProfileService.I.Current : null;
            string dynastyName = profile != null && !string.IsNullOrWhiteSpace(profile.DynastyName)
                ? profile.DynastyName.Trim()
                : "НЕИМЕНОВАННЫЙ РОД";

            if (dynastyHubTitleText != null)
                dynastyHubTitleText.text = "DYNASTY: LEGACY · " + EscapeRichText(dynastyName.ToUpperInvariant());

            int occupiedCount = 0;
            for (int i = 0; i < 3; i++)
            {
                ResolveDynastySlot(i, out string name, out string details, out PlayerGender gender, out bool occupied);
                if (occupied) occupiedCount++;

                if (dynastySlotNameTexts[i] != null)
                    dynastySlotNameTexts[i].text = occupied ? EscapeRichText(name) : "СВОБОДНЫЙ ПРОФИЛЬ";
                if (dynastySlotRoleTexts[i] != null)
                    dynastySlotRoleTexts[i].text = ResolveDynastyRole(i, gender, occupied);
                if (dynastySlotDetailTexts[i] != null)
                    dynastySlotDetailTexts[i].text = details;
                if (dynastySlotPanelImages[i] != null)
                    dynastySlotPanelImages[i].color = occupied
                        ? new Color(0.075f, 0.065f, 0.075f, 0.99f)
                        : new Color(0.025f, 0.075f, 0.1f, 0.96f);
                if (dynastyExpansionSlotTexts[i] != null)
                    dynastyExpansionSlotTexts[i].text = (i + 1) + (occupied ? "\nАКТИВЕН" : "\nСВОБОДНО");
            }

            int accountLevel = profile != null ? Mathf.Max(1, profile.AccountLevel) : 1;
            int rankPoints = profile != null ? Mathf.Max(0, profile.GlobalRankPoints) : 0;
            int reputation = presenceService != null && presenceService.MahjongBattleJourney != null
                ? Mathf.Max(0, presenceService.MahjongBattleJourney.reputationPoints)
                : 0;
            int glory = accountLevel * 10 + rankPoints;

            if (dynastyHubSummaryText != null)
            {
                dynastyHubSummaryText.text =
                    "<color=#E9B85B><b>" + EscapeRichText(dynastyName.ToUpperInvariant()) + "</b></color>\n\n" +
                    "Активные профили:  <b>" + occupiedCount + "/3</b>\n" +
                    "Стартовая ёмкость:  <b>3/8</b>\n" +
                    "Слава рода:  <b>" + glory + "</b>\n" +
                    "Репутация:  <b>" + reputation + "</b>\n\n" +
                    "<color=#68D7FF>АКТИВНЫЕ БОНУСЫ</color>\n" +
                    "+" + accountLevel + " к развитию рода\n" +
                    "+" + occupiedCount * 3 + "% к наследию\n" +
                    "+" + Mathf.Max(0, reputation / 10) + " к влиянию";
            }

            float progress = presenceService != null
                ? Mathf.Clamp01((float)(presenceService.TotalPresenceSeconds / 3600d))
                : 0f;
            if (dynastyEventProgressFill != null)
                dynastyEventProgressFill.sizeDelta = new Vector2(304f * progress, 16f);
            if (dynastyEventProgressText != null)
                dynastyEventProgressText.text = "ВКЛАД ДИНАСТИИ: " + Mathf.RoundToInt(progress * 100f) + "%";
        }

        private void ResolveDynastySlot(int slotIndex, out string name, out string details, out PlayerGender gender, out bool occupied)
        {
            name = string.Empty;
            details = "НАЖМИТЕ, ЧТОБЫ СОЗДАТЬ";
            gender = PlayerGender.NotSpecified;
            occupied = false;

            ProfileService service = ProfileService.I;
            ProfileService.AccountSlotInfo[] slots = service != null ? service.LastAccountSlots : null;
            if (slots != null && slotIndex >= 0 && slotIndex < slots.Length && slots[slotIndex].Occupied)
            {
                ProfileService.AccountSlotInfo slot = slots[slotIndex];
                name = string.IsNullOrWhiteSpace(slot.Nickname) ? "ПРОФИЛЬ " + (slotIndex + 1) : slot.Nickname;
                gender = slot.Gender;
                occupied = true;
                details = "ВОЗРАСТ " + Mathf.Max(0, slot.Age) + " · ПРОФИЛЬ " + (slotIndex + 1);
                return;
            }

            PlayerProfile current = service != null ? service.Current : null;
            int currentSlot = current != null ? Mathf.Clamp(current.ProfileSlotIndex, 1, 3) - 1 : -1;
            if (current != null && (currentSlot == slotIndex || (slotIndex == 0 && currentSlot < 0)))
            {
                name = string.IsNullOrWhiteSpace(current.Name) ? "СТРАННИК" : current.Name;
                gender = current.Gender;
                occupied = true;
                details = "УРОВЕНЬ " + Mathf.Max(1, current.AccountLevel) + " · ВОЗРАСТ " + Mathf.Max(0, current.Age);
            }
        }

        private static string ResolveDynastyRole(int slotIndex, PlayerGender gender, bool occupied)
        {
            if (slotIndex == 0)
                return occupied ? "ГЛАВА РОДА" : "МЕСТО ГЛАВЫ РОДА";
            if (slotIndex == 2)
                return occupied ? "НАСЛЕДНИК" : "МЕСТО НАСЛЕДНИКА";
            if (!occupied)
                return "ВТОРОЙ РОДИТЕЛЬ";
            if (gender == PlayerGender.Female)
                return "МАТЬ РОДА";
            if (gender == PlayerGender.Male)
                return "ОТЕЦ РОДА";
            return "ХРАНИТЕЛЬ РОДА";
        }

        private void ShowDynastyProfileSlot(int slotIndex)
        {
            ResolveDynastySlot(slotIndex, out string name, out string details, out PlayerGender gender, out bool occupied);
            string role = ResolveDynastyRole(slotIndex, gender, occupied);
            ShowPlanetInformation(
                occupied ? "ПРОФИЛЬ ДИНАСТИИ" : "СВОБОДНОЕ МЕСТО ДИНАСТИИ",
                occupied
                    ? EscapeRichText(name) + "\nРоль: " + role + "\n" + details + "\n\nПассивный вклад профиля уже учитывается в характеристиках рода."
                    : "Стартовое место №" + (slotIndex + 1) + " доступно бесплатно. Создание нового серверного профиля будет подключено следующим этапом.");
        }

        private void ShowDynastyExpansion(int slotNumber)
        {
            ShowPlanetInformation(
                "РАСШИРЕНИЕ ДИНАСТИИ",
                "Место №" + slotNumber + " входит в первые пять расширений рода. Оно будет приобретаться за золото или поддержку проекта после подключения экономики наследия.");
        }

        private void ShowPlanetInformation(string title, string body)
        {
            if (corePanel == null)
                return;

            if (coreIntroRoutine != null)
            {
                StopCoroutine(coreIntroRoutine);
                coreIntroRoutine = null;
            }

            corePanel.SetActive(true);
            corePanel.transform.SetAsLastSibling();
            corePanelShowingIntro = false;
            coreBody.fontSize = 24f;
            coreBody.text = title + "\n\n" + body;
            coreCountdown.text = string.Empty;
            coreCloseButton.gameObject.SetActive(true);
        }

        private void OpenPlanetChat(string channel)
        {
            StartCoroutine(OpenPlanetChatRoutine(channel));
        }

        private IEnumerator OpenPlanetChatRoutine(string channel)
        {
            GlobalChatBootstrap.EnsureForCurrentScene();
            yield return null;

            GlobalChatUI chat = FindAnyObjectByType<GlobalChatUI>(FindObjectsInactive.Include);
            if (chat == null)
            {
                ShowFormationStatus("ЧАТ ПЛАНЕТЫ");
                yield break;
            }

            HashSet<GameObject> activeObjectsBeforeOpen = CaptureActiveSceneObjects();
            EnterCosmicSection();
            chat.OpenChannel(channel);
            yield return null;
            MountOpenedSectionRoots(activeObjectsBeforeOpen);
            BindSectionCloseButtons(activeObjectsBeforeOpen);
        }

        private static SceneNavigator ResolveSceneNavigator()
        {
            SceneNavigator navigator = FindAnyObjectByType<SceneNavigator>(FindObjectsInactive.Include);
            if (navigator != null)
            {
                return navigator;
            }

            GameObject host = new GameObject("SceneNavigator");
            SceneManager.MoveGameObjectToScene(host, SceneManager.GetActiveScene());
            return host.AddComponent<SceneNavigator>();
        }

        private static string ResolveCoreIntroSeenKey()
        {
            PlayerProfile profile = ProfileService.I != null ? ProfileService.I.Current : null;
            return profile != null && !string.IsNullOrWhiteSpace(profile.Id)
                ? CoreIntroSeenKey + "." + profile.Id
                : CoreIntroSeenKey + ".device";
        }

        internal void OpenDynastyProfile(RectTransform tablet)
        {
            EnsureCosmicProfileRuntime();
            var profile = FindAnyObjectByType<ProfileMainView>(FindObjectsInactive.Include);
            if (profile != null)
                profile.OpenOnTablet(tablet);
        }

        internal void OpenDynastySettings(RectTransform tablet)
        {
            EnsureSectionRuntime(CosmicSection.Settings);
            var settings = FindAnyObjectByType<SettingsMenuUI>(FindObjectsInactive.Include);
            if (settings != null)
                settings.OpenOnTablet(tablet);
        }

        private void OpenCosmicSection(CosmicSection section)
        {
            StartCoroutine(OpenCosmicSectionRoutine(section));
        }

        private IEnumerator OpenCosmicSectionRoutine(CosmicSection section)
        {
            MainSceneResponsiveLayout.ForceRefreshCurrentScene();
            EnsureSectionRuntime(section);
            yield return null;

            if (section == CosmicSection.Settings)
            {
                SettingsMenuUI settings = FindAnyObjectByType<SettingsMenuUI>(FindObjectsInactive.Include);
                if (settings != null)
                {
                    HashSet<GameObject> activeObjectsBeforeOpen = CaptureActiveSceneObjects();
                    EnterCosmicSection();
                    settings.Open();
                    yield return null;
                    MountOpenedSectionRoots(activeObjectsBeforeOpen);
                    yield return null;
                    RefreshMountedSectionLayouts();
                    BindSectionCloseButtons(activeObjectsBeforeOpen);
                    yield break;
                }
            }

            HashSet<GameObject> activeObjectsBeforeSectionOpen = CaptureActiveSceneObjects();

            if (TryOpenCosmicSectionDirectly(section))
            {
                yield return null;
                MountOpenedSectionRoots(activeObjectsBeforeSectionOpen);
                yield return null;
                RefreshMountedSectionLayouts();
                BindSectionCloseButtons(activeObjectsBeforeSectionOpen);
                yield break;
            }

            ShowFormationStatus(GetSectionTitle(section));
        }

        private void EnsureSectionRuntime(CosmicSection section)
        {
            switch (section)
            {
                case CosmicSection.Profile:
                    EnsureCosmicProfileRuntime();
                    break;
                case CosmicSection.Settings:
                    if (FindAnyObjectByType<SettingsMenuUI>(FindObjectsInactive.Include) == null)
                    {
                        GameObject settingsRoot = new GameObject("CosmicSettingsUI", typeof(RectTransform));
                        SceneManager.MoveGameObjectToScene(settingsRoot, SceneManager.GetActiveScene());
                        settingsRoot.AddComponent<SettingsMenuUI>();
                    }
                    break;
                case CosmicSection.Mail:
                    MailboxBootstrap.EnsureForCurrentScene();
                    break;
                case CosmicSection.Friends:
                    FriendsBootstrap.EnsureForCurrentScene();
                    break;
                case CosmicSection.Chat:
                    GlobalChatBootstrap.EnsureForCurrentScene();
                    break;
                case CosmicSection.Alliance:
                    AllianceBootstrap.EnsureForCurrentScene();
                    break;
                case CosmicSection.Vault:
                case CosmicSection.Bank:
                    DynastyCentralEconomyBootstrap.EnsureForCurrentScene();
                    break;
                case CosmicSection.Exchange:
                    MainExchangeMonitorBootstrap.EnsureForCurrentScene();
                    break;
                case CosmicSection.Weekly:
                    MainWeeklyRewardBootstrap.EnsureForCurrentScene();
                    break;
                case CosmicSection.Shop:
                    MainShopBootstrap.EnsureForCurrentScene();
                    break;
                case CosmicSection.Support:
                    MahjongGame.Monetization.MainRewardedBonusBootstrap.EnsureForCurrentScene();
                    break;
            }
        }

        private void EnsureCosmicProfileRuntime()
        {
            if (FindAnyObjectByType<ProfileMainView>(FindObjectsInactive.Include) != null)
                return;

            GameObject profileRoot = new GameObject("CosmicProfileUI", typeof(RectTransform));
            Canvas targetCanvas = canvas != null ? canvas : CentralPointLayout.ResolveMainCanvas();
            if (targetCanvas != null)
                profileRoot.transform.SetParent(targetCanvas.transform, false);
            else
                SceneManager.MoveGameObjectToScene(profileRoot, SceneManager.GetActiveScene());
            profileRoot.AddComponent<ProfileMainView>();
        }

        private bool TryOpenCosmicSectionDirectly(CosmicSection section)
        {
            switch (section)
            {
                case CosmicSection.Profile:
                {
                    ProfileMainView profile = FindAnyObjectByType<ProfileMainView>(FindObjectsInactive.Include);
                    if (profile == null)
                        return false;

                    EnterCosmicSection();
                    profile.OpenFromCosmic();
                    return true;
                }
                case CosmicSection.Mail:
                {
                    MailboxUI mailbox = FindAnyObjectByType<MailboxUI>(FindObjectsInactive.Include);
                    if (mailbox == null)
                        return false;

                    EnterCosmicSection();
                    mailbox.OpenFromCosmic();
                    return true;
                }
                case CosmicSection.Friends:
                {
                    FriendsUI friends = FindAnyObjectByType<FriendsUI>(FindObjectsInactive.Include);
                    if (friends == null)
                        return false;

                    EnterCosmicSection();
                    friends.OpenFromCosmic();
                    return true;
                }
                case CosmicSection.Chat:
                {
                    GlobalChatUI chat = FindAnyObjectByType<GlobalChatUI>(FindObjectsInactive.Include);
                    if (chat == null)
                        return false;

                    EnterCosmicSection();
                    chat.OpenChannel(GlobalChatService.ChannelGlobal);
                    return true;
                }
                case CosmicSection.Alliance:
                {
                    AllianceUI alliance = FindAnyObjectByType<AllianceUI>(FindObjectsInactive.Include);
                    if (alliance == null)
                        return false;

                    EnterCosmicSection();
                    alliance.OpenFromCosmic();
                    return true;
                }
                case CosmicSection.Vault:
                {
                    DynastyVaultUI vault = FindAnyObjectByType<DynastyVaultUI>(FindObjectsInactive.Include);
                    if (vault == null)
                        return false;

                    EnterCosmicSection();
                    vault.OpenFromCosmic();
                    return true;
                }
                case CosmicSection.Bank:
                {
                    DynastyBankUI bank = FindAnyObjectByType<DynastyBankUI>(FindObjectsInactive.Include);
                    if (bank == null)
                        return false;

                    EnterCosmicSection();
                    bank.OpenFromCosmic();
                    return true;
                }
                case CosmicSection.Exchange:
                {
                    MainExchangeMonitorUI exchange = FindAnyObjectByType<MainExchangeMonitorUI>(FindObjectsInactive.Include);
                    if (exchange == null)
                        return false;

                    EnterCosmicSection();
                    exchange.OpenFromCosmic();
                    return true;
                }
                case CosmicSection.Weekly:
                {
                    MainWeeklyRewardUI weekly = FindAnyObjectByType<MainWeeklyRewardUI>(FindObjectsInactive.Include);
                    if (weekly == null)
                        return false;

                    EnterCosmicSection();
                    weekly.OpenFromCosmic();
                    return true;
                }
                case CosmicSection.Shop:
                {
                    MainShopUI shop = FindAnyObjectByType<MainShopUI>(FindObjectsInactive.Include);
                    if (shop == null)
                        return false;

                    EnterCosmicSection();
                    shop.OpenFromCosmic();
                    return true;
                }
                case CosmicSection.Support:
                {
                    MahjongGame.Monetization.MainRewardedBonusUI support =
                        FindAnyObjectByType<MahjongGame.Monetization.MainRewardedBonusUI>(FindObjectsInactive.Include);
                    if (support == null)
                        return false;

                    EnterCosmicSection();
                    support.OpenFromCosmic();
                    return true;
                }
                default:
                    return false;
            }
        }

        private void EnterCosmicSection()
        {
            SceneNavigator.SetMainReturnSceneOverride(CosmicMainSceneName);
            if (canvas != null)
            {
                canvas.sortingOrder = CosmicSectionBackdropSortingOrder;
            }

            if (safeAreaRoot != null)
            {
                safeAreaRoot.gameObject.SetActive(false);
            }

            if (sectionReturnCanvas != null)
            {
                // The return button belongs to an opened section, not to the lobby.
                sectionReturnCanvas.SetActive(false);
            }

            if (sectionOverlayCanvas != null)
            {
                sectionOverlayCanvas.SetActive(true);
            }

        }

        private bool HasVisibleMountedSection()
        {
            foreach (MountedSectionRoot root in mountedSectionRoots)
                if (root.Rect != null && root.Rect.gameObject.activeInHierarchy)
                    return true;
            return false;
        }

        private void ReturnFromCosmicSection()
        {
            MainSceneResponsiveLayout.ForceRefreshCurrentScene();
            SetCelestialFocus(CelestialFocus.Sun, true);

            RestoreMountedSectionRoots();

            if (canvas != null)
            {
                canvas.sortingOrder = CosmicForegroundSortingOrder;
            }

            if (safeAreaRoot != null)
            {
                safeAreaRoot.gameObject.SetActive(true);
            }

            if (sectionReturnCanvas != null)
            {
                sectionReturnCanvas.SetActive(false);
            }

            if (sectionOverlayCanvas != null)
            {
                sectionOverlayCanvas.SetActive(false);
            }

        }

        private void MountOpenedSectionRoots(HashSet<GameObject> activeObjectsBeforeOpen)
        {
            RestoreMountedSectionRoots();
            if (activeObjectsBeforeOpen == null || sectionOverlayRoot == null)
                return;

            HashSet<RectTransform> rootsToMount = new HashSet<RectTransform>();
            GameObject[] allObjects = FindObjectsByType<GameObject>(FindObjectsInactive.Include);
            for (int i = 0; i < allObjects.Length; i++)
            {
                GameObject candidate = allObjects[i];
                if (candidate == null || !candidate.activeInHierarchy)
                    continue;
                if (activeObjectsBeforeOpen.Contains(candidate) || candidate.transform.IsChildOf(transform))
                    continue;

                Transform root = candidate.transform;
                while (root.parent != null && !activeObjectsBeforeOpen.Contains(root.parent.gameObject) &&
                       !root.parent.IsChildOf(transform))
                {
                    root = root.parent;
                }

                RectTransform rootRect = root as RectTransform;
                if (rootRect == null || rootRect == sectionOverlayRoot || rootRect.IsChildOf(sectionOverlayRoot))
                    continue;
                if (rootRect.GetComponentInParent<Canvas>(true) == null)
                    continue;

                rootsToMount.Add(rootRect);
            }

            List<RectTransform> orderedRoots = new List<RectTransform>(rootsToMount);
            orderedRoots.Sort((left, right) =>
            {
                if (left == null || right == null)
                    return left == right ? 0 : (left == null ? -1 : 1);

                bool leftIsBackdrop = left.name.Contains("backdrop", StringComparison.OrdinalIgnoreCase);
                bool rightIsBackdrop = right.name.Contains("backdrop", StringComparison.OrdinalIgnoreCase);
                if (leftIsBackdrop != rightIsBackdrop)
                    return leftIsBackdrop ? -1 : 1;

                if (left.parent == right.parent)
                    return left.GetSiblingIndex().CompareTo(right.GetSiblingIndex());

                Canvas leftCanvas = left.GetComponentInParent<Canvas>(true);
                Canvas rightCanvas = right.GetComponentInParent<Canvas>(true);
                int sortingComparison = (leftCanvas != null ? leftCanvas.sortingOrder : 0)
                    .CompareTo(rightCanvas != null ? rightCanvas.sortingOrder : 0);
                return sortingComparison != 0
                    ? sortingComparison
                    : string.CompareOrdinal(left.name, right.name);
            });

            foreach (RectTransform root in orderedRoots)
            {
                if (root == null || root.parent == null)
                    continue;

                mountedSectionRoots.Add(new MountedSectionRoot
                {
                    Rect = root,
                    OriginalParent = root.parent,
                    OriginalSiblingIndex = root.GetSiblingIndex(),
                    OriginalAnchorMin = root.anchorMin,
                    OriginalAnchorMax = root.anchorMax,
                    OriginalPivot = root.pivot,
                    OriginalAnchoredPosition = root.anchoredPosition,
                    OriginalSizeDelta = root.sizeDelta,
                    OriginalLocalScale = root.localScale
                });
                root.SetParent(sectionOverlayRoot, false);
                root.SetAsLastSibling();
            }

            if (mountedSectionRoots.Count == 0)
            {
                ReturnFromCosmicSection();
                return;
            }

            if (sectionReturnCanvas != null)
                sectionReturnCanvas.SetActive(true);
            HideMountedSectionCloseControls();
            RefreshMountedSectionLayouts();
        }

        private void HideMountedSectionCloseControls()
        {
            hiddenSectionCloseButtons.Clear();
            disabledSectionBackdropButtons.Clear();

            for (int rootIndex = 0; rootIndex < mountedSectionRoots.Count; rootIndex++)
            {
                RectTransform root = mountedSectionRoots[rootIndex].Rect;
                if (root == null)
                    continue;

                Button rootButton = root.GetComponent<Button>();
                if (rootButton != null && rootButton.enabled)
                {
                    rootButton.enabled = false;
                    disabledSectionBackdropButtons.Add(rootButton);
                }

                Button[] buttons = root.GetComponentsInChildren<Button>(true);
                for (int i = 0; i < buttons.Length; i++)
                {
                    Button button = buttons[i];
                    if (button == null || button == rootButton || !button.gameObject.activeSelf)
                        continue;

                    string buttonName = button.name ?? string.Empty;
                    if (!buttonName.Contains("close", StringComparison.OrdinalIgnoreCase) &&
                        !buttonName.Contains("dismiss", StringComparison.OrdinalIgnoreCase))
                        continue;

                    button.gameObject.SetActive(false);
                    hiddenSectionCloseButtons.Add(button.gameObject);
                }
            }
        }

        private void RefreshMountedSectionLayouts()
        {
            Canvas.ForceUpdateCanvases();
            for (int i = 0; i < mountedSectionRoots.Count; i++)
            {
                RectTransform root = mountedSectionRoots[i].Rect;
                if (root != null && root.gameObject.activeInHierarchy)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(root);
            }
            Canvas.ForceUpdateCanvases();
        }

        private void RestoreMountedSectionRoots()
        {
            for (int i = 0; i < hiddenSectionCloseButtons.Count; i++)
            {
                GameObject closeButton = hiddenSectionCloseButtons[i];
                if (closeButton != null)
                    closeButton.SetActive(true);
            }
            hiddenSectionCloseButtons.Clear();

            for (int i = 0; i < disabledSectionBackdropButtons.Count; i++)
            {
                Button backdropButton = disabledSectionBackdropButtons[i];
                if (backdropButton != null)
                    backdropButton.enabled = true;
            }
            disabledSectionBackdropButtons.Clear();

            for (int i = mountedSectionRoots.Count - 1; i >= 0; i--)
            {
                MountedSectionRoot mounted = mountedSectionRoots[i];
                if (mounted.Rect == null)
                    continue;

                mounted.Rect.gameObject.SetActive(false);
                if (mounted.OriginalParent != null)
                {
                    mounted.Rect.SetParent(mounted.OriginalParent, false);
                    mounted.Rect.anchorMin = mounted.OriginalAnchorMin;
                    mounted.Rect.anchorMax = mounted.OriginalAnchorMax;
                    mounted.Rect.pivot = mounted.OriginalPivot;
                    mounted.Rect.anchoredPosition = mounted.OriginalAnchoredPosition;
                    mounted.Rect.sizeDelta = mounted.OriginalSizeDelta;
                    mounted.Rect.localScale = mounted.OriginalLocalScale;
                    mounted.Rect.SetSiblingIndex(Mathf.Clamp(
                        mounted.OriginalSiblingIndex,
                        0,
                        Mathf.Max(0, mounted.OriginalParent.childCount - 1)));
                }
            }

            mountedSectionRoots.Clear();
        }

        private static HashSet<GameObject> CaptureActiveSceneObjects()
        {
            HashSet<GameObject> activeObjects = new HashSet<GameObject>();
            GameObject[] objects = FindObjectsByType<GameObject>(FindObjectsInactive.Include);
            for (int i = 0; i < objects.Length; i++)
            {
                GameObject candidate = objects[i];
                if (candidate != null && candidate.activeInHierarchy)
                    activeObjects.Add(candidate);
            }
            return activeObjects;
        }

        private void BindSectionCloseButtons(HashSet<GameObject> activeObjectsBeforeOpen)
        {
            if (activeObjectsBeforeOpen == null)
                return;

            Scene activeScene = SceneManager.GetActiveScene();
            Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Exclude);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                if (button == null || button.gameObject.scene != activeScene || activeObjectsBeforeOpen.Contains(button.gameObject))
                    continue;
                if (sectionReturnCanvas != null && button.transform.IsChildOf(sectionReturnCanvas.transform))
                    continue;
                if (!LooksLikeSectionCloseButton(button))
                    continue;

                button.onClick.RemoveListener(ReturnFromCosmicSection);
                button.onClick.AddListener(ReturnFromCosmicSection);
            }
        }

        private static bool LooksLikeSectionCloseButton(Button button)
        {
            StringBuilder label = new StringBuilder(button.name ?? string.Empty);
            TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
            if (text != null)
                label.Append(' ').Append(text.text);
            string value = label.ToString().ToLowerInvariant();
            return value.Contains("close") || value.Contains("back") || value.Contains("return")
                || value.Contains("dismiss") || value.Contains("exit") || value.Contains("cancel")
                || value.Contains("закры") || value.Contains("назад") || value.Contains("вернут");
        }

        private void CreateSectionOverlayCanvas()
        {
            sectionOverlayCanvas = new GameObject(
                "CosmicSectionOverlayCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            sectionOverlayCanvas.transform.SetParent(transform, false);

            Canvas overlayCanvas = sectionOverlayCanvas.GetComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.overrideSorting = true;
            overlayCanvas.sortingOrder = 32000;

            CanvasScaler scaler = sectionOverlayCanvas.GetComponent<CanvasScaler>();
            MainLobbyUiCoordinator.ConfigureOverlayScaler(scaler);

            RectTransform overlayCanvasRect = sectionOverlayCanvas.GetComponent<RectTransform>();
            Stretch(overlayCanvasRect);
            sectionOverlayRoot = overlayCanvasRect;
            sectionOverlayCanvas.SetActive(false);
        }

        private void CreateSectionReturnCanvas()
        {
            sectionReturnCanvas = new GameObject("CosmicSectionReturnCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            sectionReturnCanvas.transform.SetParent(transform, false);

            Canvas returnCanvas = sectionReturnCanvas.GetComponent<Canvas>();
            returnCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            returnCanvas.overrideSorting = true;
            returnCanvas.sortingOrder = short.MaxValue;

            CanvasScaler scaler = sectionReturnCanvas.GetComponent<CanvasScaler>();
            MainLobbyUiCoordinator.ConfigureOverlayScaler(scaler);

            RectTransform root = sectionReturnCanvas.GetComponent<RectTransform>();
            Stretch(root);

            Button back = DLWObjectWindowUi.Button(root, "ReturnToCosmosButton", "", ReturnFromCosmicSection,
                Vector2.zero, Vector2.one);
            DLWCharacterSwitcherRuntime.CharacterActionIcon(back, "back",
                new Vector2(.885f, .86f), new Vector2(.945f, .965f), new Color(.56f, .86f, .94f));

            sectionReturnCanvas.SetActive(false);
        }

        private void ShowFormationStatus(string sectionTitle)
        {
            if (corePanel == null)
            {
                return;
            }

            if (coreIntroRoutine != null)
            {
                StopCoroutine(coreIntroRoutine);
                coreIntroRoutine = null;
            }

            corePanel.SetActive(true);
            corePanel.transform.SetAsLastSibling();
            corePanelShowingIntro = false;
            coreBody.fontSize = 25f;
            coreBody.text = sectionTitle + "\n\nСпутник уже находится на орбите. Канал взаимодействия ещё формируется.";
            coreCountdown.text = string.Empty;
            coreCloseButton.gameObject.SetActive(true);
        }

        private static string GetSectionTitle(CosmicSection section)
        {
            return section switch
            {
                CosmicSection.Profile => "ПРОФИЛЬ",
                CosmicSection.Settings => "НАСТРОЙКИ",
                CosmicSection.Mail => "ПОЧТА",
                CosmicSection.Friends => "ДРУЗЬЯ",
                CosmicSection.Chat => "ЧАТ",
                CosmicSection.Alliance => "КЛАНЫ",
                CosmicSection.Vault => "ХРАНИЛИЩЕ",
                CosmicSection.Bank => "БАНК",
                CosmicSection.Exchange => "ОБМЕН",
                CosmicSection.Weekly => "НЕДЕЛЬНЫЕ НАГРАДЫ",
                CosmicSection.Shop => "МАГАЗИН",
                CosmicSection.Support => "ПОДДЕРЖКА",
                _ => "РАЗДЕЛ"
            };
        }

        private void ApplySafeArea(bool force = false)
        {
            if (safeAreaRoot == null || Screen.width <= 0 || Screen.height <= 0)
            {
                return;
            }

            Rect safeArea = Screen.safeArea;
            Vector2Int screenSize = new Vector2Int(Screen.width, Screen.height);
            if (!force && safeArea == lastSafeArea && screenSize == lastScreenSize)
            {
                return;
            }

            lastSafeArea = safeArea;
            lastScreenSize = screenSize;
            DLWLandscapeSafeArea.Apply(safeAreaRoot, safeArea);

        }

        private void CreateProceduralSprites()
        {
            hardCircleSprite = CreateRadialSprite("CosmicHardCircle", 64, 0.82f, 1f, false, Color.white);
            softCircleSprite = CreateRadialSprite("CosmicSoftCircle", 128, 0.08f, 1f, false, Color.white);
            ringSprite = CreateRadialSprite("CosmicRing", 256, 0.83f, 0.91f, true, Color.white);
            sunSprite = LoadLargestSprite(SunSpriteResourcePath) ?? CreateSunSprite();
            mahjongPlanetSprite = LoadLargestSprite(MahjongPlanetSpriteResourcePath) ?? CreateMahjongPlanetSprite();
            symbiGridPlanetSprite = LoadLargestSprite(SymbiGridPlanetSpriteResourcePath) ?? CreateSymbiGridPlanetSprite();
            dynastyPlanetSprite = LoadLargestSprite(DynastyPlanetSpriteResourcePath) ?? CreateSymbiGridPlanetSprite();
            mahjongWorldLogoSprite = LoadLogoSprite(MahjongWorldLogoResourcePath, "MahjongWorldLogoRuntime");
            symbiGridWorldLogoSprite = LoadLogoSprite(SymbiGridWorldLogoResourcePath, "SymbiGridWorldLogoRuntime");
            dynastyWorldLogoSprite = LoadLogoSprite(DynastyWorldLogoResourcePath, "DynastyWorldLogoRuntime");

            Texture2D mahjongAtlas = global::DownloadedResources.Load<Texture2D>(MahjongSatelliteAtlasResourcePath);
            mahjongChatSprite = CreateAtlasCellSprite(mahjongAtlas, "MahjongChatSatelliteSprite", 2, 2, 1, 1) ?? hardCircleSprite;
            mahjongChronicleSprite = CreateAtlasCellSprite(mahjongAtlas, "MahjongChronicleSatelliteSprite", 2, 2, 0, 0) ?? hardCircleSprite;
            mahjongCitizenshipSprite = CreateAtlasCellSprite(mahjongAtlas, "MahjongCitizenshipSatelliteSprite", 2, 2, 1, 0) ?? hardCircleSprite;

            Texture2D symbiGridAtlas = global::DownloadedResources.Load<Texture2D>(SymbiGridSatelliteAtlasResourcePath);
            symbiGridChatSprite = CreateAtlasCellSprite(symbiGridAtlas, "SymbiGridChatSatelliteSprite", 2, 2, 1, 1) ?? hardCircleSprite;
            symbiGridChronicleSprite = CreateAtlasCellSprite(symbiGridAtlas, "SymbiGridChronicleSatelliteSprite", 2, 2, 0, 0) ?? hardCircleSprite;
            symbiGridModesSprite = CreateAtlasCellSprite(symbiGridAtlas, "SymbiGridModesSatelliteSprite", 2, 2, 1, 0) ?? hardCircleSprite;

            Texture2D dynastyAtlas = global::DownloadedResources.Load<Texture2D>(DynastySatelliteAtlasResourcePath);
            dynastyHouseSprite = CreateAtlasCellSprite(dynastyAtlas, "DynastyHouseSatelliteSprite", 2, 2, 0, 1) ?? hardCircleSprite;
            dynastyLegacySprite = CreateAtlasCellSprite(dynastyAtlas, "DynastyLegacySatelliteSprite", 2, 2, 1, 1) ?? hardCircleSprite;
            dynastyEmpireSprite = CreateAtlasCellSprite(dynastyAtlas, "DynastyEmpireSatelliteSprite", 2, 2, 0, 0) ?? hardCircleSprite;
            dynastyChronicleSprite = CreateAtlasCellSprite(dynastyAtlas, "DynastyChronicleSatelliteSprite", 2, 2, 1, 0) ?? hardCircleSprite;

            Texture2D sunInnerAtlas = global::DownloadedResources.Load<Texture2D>(SunInnerSatelliteAtlasResourcePath);
            solarProfileSprite = CreateAtlasCellSprite(sunInnerAtlas, "SolarProfileSatelliteSprite", 3, 2, 0, 1);
            solarSettingsSprite = CreateAtlasCellSprite(sunInnerAtlas, "SolarSettingsSatelliteSprite", 3, 2, 1, 1);
            solarMailSprite = CreateAtlasCellSprite(sunInnerAtlas, "SolarMailSatelliteSprite", 3, 2, 2, 1);
            solarFriendsSprite = CreateAtlasCellSprite(sunInnerAtlas, "SolarFriendsSatelliteSprite", 3, 2, 0, 0);
            solarChatSprite = CreateAtlasCellSprite(sunInnerAtlas, "SolarChatSatelliteSprite", 3, 2, 1, 0);
            solarAllianceSprite = CreateAtlasCellSprite(sunInnerAtlas, "SolarAllianceSatelliteSprite", 3, 2, 2, 0);

            Texture2D sunOuterAtlas = global::DownloadedResources.Load<Texture2D>(SunOuterSatelliteAtlasResourcePath);
            solarVaultSprite = CreateAtlasCellSprite(sunOuterAtlas, "SolarVaultSatelliteSprite", 3, 2, 0, 1);
            solarBankSprite = CreateAtlasCellSprite(sunOuterAtlas, "SolarBankSatelliteSprite", 3, 2, 1, 1);
            solarExchangeSprite = CreateAtlasCellSprite(sunOuterAtlas, "SolarExchangeSatelliteSprite", 3, 2, 2, 1);
            solarWeeklySprite = CreateAtlasCellSprite(sunOuterAtlas, "SolarWeeklySatelliteSprite", 3, 2, 0, 0);
            solarShopSprite = CreateAtlasCellSprite(sunOuterAtlas, "SolarShopSatelliteSprite", 3, 2, 1, 0);
            solarSupportSprite = CreateAtlasCellSprite(sunOuterAtlas, "SolarSupportSatelliteSprite", 3, 2, 2, 0);
        }

        private Sprite CreateAtlasCellSprite(Texture2D atlas, string spriteName, int columns, int rows, int column, int row)
        {
            if (atlas == null || columns <= 0 || rows <= 0)
                return null;

            float cellWidth = atlas.width / (float)columns;
            float cellHeight = atlas.height / (float)rows;
            Rect rect = new Rect(column * cellWidth, row * cellHeight, cellWidth, cellHeight);
            Sprite sprite = Sprite.Create(atlas, rect, new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);
            sprite.name = spriteName;
            generatedSprites.Add(sprite);
            return sprite;
        }

        private static Sprite LoadLargestSprite(string resourcePath)
        {
            Sprite[] sprites = global::DownloadedResources.LoadAll<Sprite>(resourcePath);
            Sprite largest = null;
            float largestArea = 0f;

            for (int i = 0; i < sprites.Length; i++)
            {
                Sprite candidate = sprites[i];
                if (candidate == null)
                    continue;

                float area = candidate.rect.width * candidate.rect.height;
                if (area <= largestArea)
                    continue;

                largest = candidate;
                largestArea = area;
            }

            return largest;
        }

        private Sprite LoadLogoSprite(string resourcePath, string runtimeName)
        {
            Sprite sprite = LoadLargestSprite(resourcePath);
            if (sprite != null)
                return sprite;

            Texture2D texture = global::DownloadedResources.Load<Texture2D>(resourcePath);
            if (texture == null)
                return null;

            sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);
            sprite.name = runtimeName;
            generatedSprites.Add(sprite);
            return sprite;
        }

        private Sprite CreateSunSprite()
        {
            const int size = 256;
            Texture2D texture = CreateTexture("SymbiosisSunTexture", size, size);
            Color core = new Color(1f, 0.96f, 0.64f, 1f);
            Color edge = new Color(1f, 0.28f, 0.015f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    float radius = Mathf.Sqrt(nx * nx + ny * ny);
                    float alpha = 1f - Mathf.SmoothStep(0.88f, 1f, radius);
                    float noise = Mathf.PerlinNoise((nx + 2f) * 5.5f, (ny + 2f) * 5.5f);
                    float blend = Mathf.Clamp01(radius * 0.92f + noise * 0.13f);
                    Color color = Color.Lerp(core, edge, blend);
                    color.a = alpha;
                    texture.SetPixel(x, y, color);
                }
            }

            texture.Apply(false, true);
            return RegisterSprite(texture, "SymbiosisSunSprite");
        }

        private Sprite CreateMahjongPlanetSprite()
        {
            const int size = 256;
            Texture2D texture = CreateTexture("MahjongPlanetTexture", size, size);
            Color shadow = new Color(0.015f, 0.09f, 0.07f, 1f);
            Color bamboo = new Color(0.16f, 0.58f, 0.29f, 1f);
            Color jade = new Color(0.46f, 0.88f, 0.53f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    float radiusSquared = nx * nx + ny * ny;
                    if (radiusSquared > 1f)
                    {
                        texture.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float z = Mathf.Sqrt(1f - radiusSquared);
                    float light = Mathf.Clamp01(nx * -0.45f + ny * 0.28f + z * 0.88f);
                    float bands = Mathf.Sin((nx + 1f) * 28f + Mathf.Sin(ny * 9f) * 1.4f) * 0.5f + 0.5f;
                    float knots = Mathf.PerlinNoise((nx + 1.5f) * 5f, (ny + 1.5f) * 8f);
                    Color surface = Color.Lerp(bamboo, jade, bands * 0.34f + knots * 0.26f);
                    Color color = Color.Lerp(shadow, surface, light);
                    color *= 0.82f + knots * 0.3f;
                    color.a = 1f - Mathf.SmoothStep(0.94f, 1f, Mathf.Sqrt(radiusSquared));
                    texture.SetPixel(x, y, color);
                }
            }

            texture.Apply(false, true);
            return RegisterSprite(texture, "MahjongPlanetSprite");
        }

        private Sprite CreateSymbiGridPlanetSprite()
        {
            const int size = 256;
            Texture2D texture = CreateTexture("SymbiGridPlanetTexture", size, size);
            Color shadow = new Color(0.008f, 0.035f, 0.11f, 1f);
            Color ocean = new Color(0.03f, 0.28f, 0.66f, 1f);
            Color grid = new Color(0.35f, 0.92f, 1f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    float radiusSquared = nx * nx + ny * ny;
                    if (radiusSquared > 1f)
                    {
                        texture.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float z = Mathf.Sqrt(1f - radiusSquared);
                    float light = Mathf.Clamp01(nx * -0.4f + ny * 0.32f + z * 0.9f);
                    float longitude = Mathf.Abs(Mathf.Sin(Mathf.Atan2(nx, z) * 8f));
                    float latitude = Mathf.Abs(Mathf.Sin(ny * 23f));
                    float line = Mathf.Pow(Mathf.Max(longitude, latitude), 16f);
                    float noise = Mathf.PerlinNoise((nx + 1.4f) * 4.5f, (ny + 1.2f) * 4.5f);
                    Color surface = Color.Lerp(shadow, ocean, light * (0.82f + noise * 0.18f));
                    Color color = Color.Lerp(surface, grid, line * (0.35f + light * 0.55f));
                    color.a = 1f - Mathf.SmoothStep(0.94f, 1f, Mathf.Sqrt(radiusSquared));
                    texture.SetPixel(x, y, color);
                }
            }

            texture.Apply(false, true);
            return RegisterSprite(texture, "SymbiGridPlanetSprite");
        }

        private Sprite CreateRadialSprite(string name, int size, float inner, float outer, bool ring, Color color)
        {
            Texture2D texture = CreateTexture(name + "Texture", size, size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    float radius = Mathf.Sqrt(nx * nx + ny * ny);
                    float alpha;
                    if (ring)
                    {
                        alpha = Mathf.SmoothStep(inner - 0.03f, inner, radius) * (1f - Mathf.SmoothStep(outer, outer + 0.03f, radius));
                    }
                    else
                    {
                        alpha = 1f - Mathf.SmoothStep(inner, outer, radius);
                    }

                    Color pixel = color;
                    pixel.a *= alpha;
                    texture.SetPixel(x, y, pixel);
                }
            }

            texture.Apply(false, true);
            return RegisterSprite(texture, name + "Sprite");
        }

        private Texture2D CreateTexture(string name, int width, int height)
        {
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            generatedTextures.Add(texture);
            return texture;
        }

        private Sprite RegisterSprite(Texture2D texture, string name)
        {
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = name;
            generatedSprites.Add(sprite);
            return sprite;
        }

        private Button CreateButton(Transform parent, string name, Sprite sprite, UnityEngine.Events.UnityAction action)
        {
            GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            Image image = buttonObject.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            Button button = buttonObject.GetComponent<Button>();
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
            colors.pressedColor = new Color(0.82f, 0.92f, 1f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.fadeDuration = 0.1f;
            button.colors = colors;
            button.onClick.AddListener(action);
            return button;
        }

        private Button CreateTextButton(Transform parent, string name, string label, UnityEngine.Events.UnityAction action)
        {
            Button button = CreateButton(parent, name, null, action);
            button.image.color = new Color(0.045f, 0.15f, 0.24f, 0.94f);
            TMP_Text text = CreateText(button.transform, "Label", label, 19f, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, new Vector2(12f, 6f), new Vector2(-12f, -6f));
            text.color = new Color(0.74f, 0.91f, 1f, 1f);
            return button;
        }

        private static Image CreateImage(Transform parent, string name, Sprite sprite, Color color)
        {
            GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            imageObject.transform.SetParent(parent, false);
            Image image = imageObject.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size, FontStyles style, TextAlignmentOptions alignment)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(text);
            return text;
        }

        private static RectTransform CreateRect(Transform parent, string name)
        {
            GameObject rectObject = new GameObject(name, typeof(RectTransform));
            rectObject.transform.SetParent(parent, false);
            return rectObject.GetComponent<RectTransform>();
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) != null)
            {
                return;
            }

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private static void SetCentered(RectTransform rect, Vector2 size, Vector2 position)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        private static void SetAnchored(RectTransform rect, Vector2 anchor, Vector2 size, Vector2 position, Vector2? pivot = null)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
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

        private struct StarVisual
        {
            public Image Image;
            public float MinAlpha;
            public float MaxAlpha;
            public float Speed;
            public float Phase;
        }

        private struct LinkPulseVisual
        {
            public RectTransform Rect;
            public Vector2 Start;
            public Vector2 End;
            public float Offset;
        }

        private struct MountedSectionRoot
        {
            public RectTransform Rect;
            public Transform OriginalParent;
            public int OriginalSiblingIndex;
            public Vector2 OriginalAnchorMin;
            public Vector2 OriginalAnchorMax;
            public Vector2 OriginalPivot;
            public Vector2 OriginalAnchoredPosition;
            public Vector2 OriginalSizeDelta;
            public Vector3 OriginalLocalScale;
        }

        private enum CosmicSection
        {
            Profile,
            Settings,
            Mail,
            Friends,
            Chat,
            Alliance,
            Vault,
            Bank,
            Exchange,
            Weekly,
            Shop,
            Support
        }

        private enum CelestialFocus
        {
            None,
            Sun,
            Mahjong,
            SymbiGrid,
            DynastyLegacy
        }
    }

    internal sealed class DynastyLegacyWorldBootstrap : MonoBehaviour
    {
        private const string WorldSceneName = "DynastyLegacyWorld";
        private const string CosmicMainSceneName = "DynastyLegacy";
        private const string LogoResourcePath = "DynastyLegacy/dynasty_legacy_world_logo_v9";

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
            if (!string.Equals(scene.name, WorldSceneName, StringComparison.Ordinal))
                return;
            if (FindAnyObjectByType<DynastyLegacyWorldBootstrap>(FindObjectsInactive.Include) != null)
                return;

            GameObject root = new GameObject("DynastyLegacyWorldRuntime");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<DynastyLegacyWorldBootstrap>();
        }

        private void Awake()
        {
            SceneOrientationPolicy.ApplyLandscapeOnly();
            EnsureEventSystem();
            if (GetComponent<DynastyLegacyOutskirtsController>() == null)
                gameObject.AddComponent<DynastyLegacyOutskirtsController>();
        }

        private void BuildWorld()
        {
            GameObject canvasObject = new GameObject("DynastyLegacyWorldCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            Stretch(canvasRect);
            Image background = CreateImage(canvasRect, "DeepSpace", new Color(0.002f, 0.006f, 0.018f, 1f));
            Stretch(background.rectTransform);

            Image leftAtmosphere = CreateImage(canvasRect, "DynastyAtmosphere", new Color(0.22f, 0.12f, 0.015f, 0.42f));
            SetAnchors(leftAtmosphere.rectTransform, new Vector2(0f, 0f), new Vector2(0.52f, 1f), Vector2.zero, Vector2.zero);
            Image rightAtmosphere = CreateImage(canvasRect, "CorrosionAtmosphere", new Color(0.015f, 0.055f, 0.07f, 0.46f));
            SetAnchors(rightAtmosphere.rectTransform, new Vector2(0.48f, 0f), Vector2.one, Vector2.zero, Vector2.zero);

            Button back = CreateButton(canvasRect, "ReturnToCosmos", "<  ВЕРНУТЬСЯ В КОСМОС", new Color(0.06f, 0.12f, 0.18f, 0.96f), new Color(0.8f, 0.92f, 1f, 1f), ReturnToCosmos);
            SetAnchored(back.image.rectTransform, new Vector2(0f, 1f), new Vector2(330f, 62f), new Vector2(38f, -34f), new Vector2(0f, 1f));

            TMP_Text worldCaption = CreateText(canvasRect, "WorldCaption", "СТОЛИЧНЫЙ МИР · ПРОТОТИП НАСЛЕДИЯ", 21f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchored(worldCaption.rectTransform, new Vector2(0.5f, 1f), new Vector2(720f, 44f), new Vector2(0f, -28f), new Vector2(0.5f, 1f));
            worldCaption.color = new Color(0.74f, 0.82f, 0.9f, 0.86f);

            Image logo = CreateImage(canvasRect, "DynastyLegacyLogo", Color.white);
            logo.sprite = LoadLargestSprite(LogoResourcePath);
            logo.preserveAspect = true;
            logo.raycastTarget = false;
            SetAnchored(logo.rectTransform, new Vector2(0.5f, 1f), new Vector2(940f, 390f), new Vector2(0f, -72f), new Vector2(0.5f, 1f));

            CreateWorldPanel(canvasRect, "DynastyTreePanel", new Vector2(0.055f, 0.12f), new Vector2(0.475f, 0.53f),
                new Color(0.16f, 0.105f, 0.025f, 0.94f), new Color(1f, 0.73f, 0.2f, 1f),
                "ДРЕВО ДИНАСТИИ", "Три стартовых профиля рода\nГлава · Родитель · Наследник\n\nХарактеристики поколений формируют наследие и пассивную силу династии.");
            CreateWorldPanel(canvasRect, "CorrosionFrontPanel", new Vector2(0.525f, 0.12f), new Vector2(0.945f, 0.53f),
                new Color(0.035f, 0.09f, 0.105f, 0.94f), new Color(0.25f, 0.92f, 1f, 1f),
                "ФРОНТ КОРРОЗИИ", "Имперское событие: восстановление стены\nТребуемый ресурс: камень\n\nВклад граждан сдерживает выброс коррозии и укрепляет безопасную зону.");

            Image conflict = CreateImage(canvasRect, "ConflictStatus", new Color(0.055f, 0.065f, 0.085f, 0.98f));
            SetAnchored(conflict.rectTransform, new Vector2(0.5f, 0f), new Vector2(920f, 76f), new Vector2(0f, 35f), new Vector2(0.5f, 0f));
            TMP_Text conflictText = CreateText(conflict.rectTransform, "Status", "ДРЕВО РАСТЁТ  ⇄  КОРРОЗИЯ НАСТУПАЕТ · БАЛАНС МИРА ФОРМИРУЕТСЯ", 20f, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(conflictText.rectTransform, new Vector2(24f, 10f), new Vector2(-24f, -10f));
            conflictText.color = new Color(1f, 0.83f, 0.49f, 1f);
        }

        private static void CreateWorldPanel(RectTransform parent, string name, Vector2 min, Vector2 max, Color background, Color accent, string title, string body)
        {
            Image panel = CreateImage(parent, name, background);
            SetAnchors(panel.rectTransform, min, max, Vector2.zero, Vector2.zero);
            TMP_Text titleText = CreateText(panel.rectTransform, "Title", title, 30f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(titleText.rectTransform, new Vector2(0f, 0.72f), Vector2.one, new Vector2(28f, 0f), new Vector2(-28f, -18f));
            titleText.color = accent;
            TMP_Text bodyText = CreateText(panel.rectTransform, "Body", body, 22f, FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchors(bodyText.rectTransform, Vector2.zero, new Vector2(1f, 0.74f), new Vector2(38f, 26f), new Vector2(-38f, -8f));
            bodyText.color = new Color(0.86f, 0.91f, 0.95f, 0.96f);
        }

        private static void ReturnToCosmos()
        {
            PlayerPrefs.SetInt(CosmicMainPrototype.PendingCosmicFocusKey, 4);
            PlayerPrefs.Save();
            SceneManager.LoadScene(CosmicMainSceneName);
        }

        private static Sprite LoadLargestSprite(string resourcePath)
        {
            Sprite[] sprites = global::DownloadedResources.LoadAll<Sprite>(resourcePath);
            Sprite best = null;
            float bestArea = -1f;
            for (int i = 0; i < sprites.Length; i++)
            {
                float area = sprites[i].rect.width * sprites[i].rect.height;
                if (area > bestArea)
                {
                    bestArea = area;
                    best = sprites[i];
                }
            }
            return best;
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
            text.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(text);
            return text;
        }

        private static Button CreateButton(Transform parent, string name, string label, Color background, Color foreground, UnityEngine.Events.UnityAction action)
        {
            Image image = CreateImage(parent, name, background);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            TMP_Text text = CreateText(image.rectTransform, "Label", label, 21f, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, new Vector2(12f, 6f), new Vector2(-12f, -6f));
            text.color = foreground;
            return button;
        }

        internal static void EnsureEventSystem()
        {
            if (EventSystem.current == null && FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private static void SetAnchored(RectTransform rect, Vector2 anchor, Vector2 size, Vector2 position, Vector2 pivot)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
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

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = min;
            rect.offsetMax = max;
        }
    }

    internal sealed class DLWCapitalCenterBootstrap : MonoBehaviour
    {
        private const string CapitalSceneName = "DLW_CapitalCenter";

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
            if (!string.Equals(scene.name, CapitalSceneName, StringComparison.Ordinal))
                return;
            if (FindAnyObjectByType<DLWCapitalCenterBootstrap>(FindObjectsInactive.Include) != null)
                return;

            GameObject root = new GameObject("DLW_CapitalCenterRuntime");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<DLWCapitalCenterBootstrap>();
        }

        private void Awake()
        {
            SceneOrientationPolicy.ApplyLandscapeOnly();
            DynastyLegacyWorldBootstrap.EnsureEventSystem();
            if (GetComponent<DLWCapitalCenterController>() == null)
                gameObject.AddComponent<DLWCapitalCenterController>();
        }
    }

    internal sealed class CosmicMapGestureSurface : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        private CosmicMainPrototype owner;
        private int sourceValue;
        private bool emptySpace;
        private bool dragging;
        private bool moved;
        private Vector2 startPointer;

        internal void Configure(CosmicMainPrototype targetOwner, int targetSourceValue, bool isEmptySpace)
        {
            owner = targetOwner;
            sourceValue = targetSourceValue;
            emptySpace = isEmptySpace;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (owner == null || eventData == null || eventData.button != PointerEventData.InputButton.Left)
                return;

            dragging = true;
            moved = false;
            startPointer = eventData.position;
            owner.BeginCelestialGesture(sourceValue, eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!dragging || owner == null || eventData == null)
                return;

            if ((eventData.position - startPointer).sqrMagnitude >= 64f)
                moved = true;
            owner.UpdateCelestialGesture(eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!dragging || owner == null || eventData == null)
                return;

            moved = true;
            dragging = false;
            owner.EndCelestialGesture(eventData.position);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (owner == null || eventData == null || eventData.button != PointerEventData.InputButton.Left)
                return;
            if (emptySpace && !moved)
                owner.ReturnToCosmicOverview();
            moved = false;
        }

        private void OnDisable()
        {
            if (dragging && owner != null)
                owner.CancelCelestialGesture();
            dragging = false;
            moved = false;
        }
    }
}
