using System;
using System.Collections;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWDynastyOverviewRuntime : MonoBehaviour
    {
        private const string StatePath = "/dynasties/me";

        private static readonly Color Ink = new Color(0.006f, 0.015f, 0.026f, 0.995f);
        private static readonly Color Panel = new Color(0.022f, 0.052f, 0.073f, 0.985f);
        private static readonly Color PanelSoft = new Color(0.028f, 0.068f, 0.09f, 0.94f);
        private static readonly Color Gold = new Color(1f, 0.69f, 0.18f, 1f);
        private static readonly Color Cyan = new Color(0.24f, 0.84f, 1f, 1f);
        private static readonly Color Ivory = new Color(0.94f, 0.95f, 0.91f, 1f);
        private static readonly Color Green = new Color(0.3f, 0.88f, 0.55f, 1f);
        private static readonly Color Red = new Color(1f, 0.34f, 0.27f, 1f);
        private static readonly Color Sector34Background = new Color(.125f, .153f, .161f, 1f);
        private static readonly Color Sector34Panel = new Color(.105f, .13f, .13f, 1f);
        private static readonly Color Sector34PanelSoft = new Color(.13f, .15f, .145f, 1f);
        private static readonly Color Sector34Copper = new Color(.82f, .66f, .43f, 1f);
        private static readonly Color Sector34Text = new Color(.89f, .85f, .78f, 1f);

        [Serializable]
        private sealed class DynastyDto
        {
            public long id;
            public string code;
            public string name;
            public string status;
            public long founderProfileId;
            public string founderName;
            public int memberCount;
            public int taxRateBasisPoints;
            public long treasurySolars;
            public long imperialReputationPoints;
            public string createdAt;
            public DLWDynastyEmblemConfig emblem;
        }

        [Serializable]
        private sealed class DynastyStateResponse
        {
            public bool success;
            public string error;
            public bool hasDynasty;
            public DynastyDto dynasty;
        }

        private RectTransform safeArea;
        private RectTransform world;
        private DLWPlayerCapsuleController capsule;
        private DLWOrbitalZoomController zoom;
        private DLWOrbitalTransitSystem transit;
        private Button mapButton;
        private Button openButton;
        private Button refreshButton;
        private Button copyButton;
        private GameObject window;
        private TMP_Text stateBadge;
        private TMP_Text dynastyName;
        private TMP_Text dynastyCode;
        private TMP_Text governanceDetails;
        private TMP_Text economyDetails;
        private TMP_Text developmentDetails;
        private TMP_Text notice;
        private TMP_Text title;
        private TMP_Text subtitle;
        private TMP_Text governanceTitle;
        private TMP_Text economyTitle;
        private TMP_Text developmentTitle;
        private DLWDynastyEmblemView emblemView;
        private DynastyStateResponse current;
        private bool requestInFlight;
        private int requestGeneration;
        private bool controlsCaptured;
        private bool previousCapsuleEnabled;
        private bool previousZoomEnabled;
        private bool previousTransitEnabled;
        private bool sector34Style;
        private static string T(string key) => GameLocalization.Text(key);
        private static string F(string key, params object[] values) => GameLocalization.Format(key, values);

        internal static void Create(RectTransform safeAreaRoot, RectTransform worldRoot)
        {
            if (safeAreaRoot == null || worldRoot == null ||
                safeAreaRoot.GetComponent<DLWDynastyOverviewRuntime>() != null)
                return;

            DLWDynastyOverviewRuntime runtime =
                safeAreaRoot.gameObject.AddComponent<DLWDynastyOverviewRuntime>();
            runtime.Configure(safeAreaRoot, worldRoot);
        }

        private void Configure(RectTransform safeAreaRoot, RectTransform worldRoot)
        {
            safeArea = safeAreaRoot;
            world = worldRoot;
            sector34Style = safeAreaRoot.gameObject.scene.name == "DLW_ShadowsQuarter";
            ResolveRuntimeReferences();
            BuildOpenButton();
            BuildWindow();
        }

        private void OnEnable()
        {
            AppSettings.OnLanguageChanged += OnLanguageChanged;
        }

        private void OnDisable()
        {
            AppSettings.OnLanguageChanged -= OnLanguageChanged;
        }

        private void Update()
        {
            ResolveRuntimeReferences();
        }

        private void OnDestroy()
        {
            RestoreControls();
            if (window != null)
                Destroy(window);
        }

        private void ResolveRuntimeReferences()
        {
            if (world != null)
            {
                if (capsule == null)
                    capsule = world.GetComponentInChildren<DLWPlayerCapsuleController>(true);
                if (zoom == null)
                    zoom = world.GetComponent<DLWOrbitalZoomController>();
                if (transit == null)
                    transit = world.GetComponent<DLWOrbitalTransitSystem>();
            }

            if (mapButton != null || safeArea == null)
                return;
            Button[] buttons = safeArea.GetComponentsInChildren<Button>(true);
            for (int index = 0; index < buttons.Length; index++)
            {
                if (buttons[index].name != "OpenImperialMap")
                    continue;
                mapButton = buttons[index];
                break;
            }
        }

        private void BuildOpenButton()
        {
            openButton = CreateButton(safeArea, "OpenDynastyOverview", T("dlw.dynasty_overview.open"), OpenWindow, Gold);
            RectTransform rect = openButton.image.rectTransform;
            Anchor(rect, new Vector2(0.245f, 0.025f), new Vector2(0.455f, 0.082f));
            DLWCollapsibleHudColumns.Register(rect, DLWCollapsibleHudColumns.Side.Left);
        }

        private void BuildWindow()
        {
            RectTransform windowHost = ResolveWindowHost();
            RectTransform background = DLWObjectWindowUi.Frame(windowHost, "DynastyOverviewWindow",
                T("dlw.dynasty_overview.title"), CloseWindow);
            window = background.gameObject;
            if (sector34Style)
                ApplySector34Frame(background);

            title = background.Find("Title")?.GetComponent<TMP_Text>();
            if (sector34Style && title != null)
                StyleSector34Text(title, 50f, TextAlignmentOptions.MidlineLeft, Sector34Text, FontStyles.Bold);
            subtitle = CreateText(background, "Subtitle", T("dlw.dynasty_overview.subtitle"),
                sector34Style ? 30f : 16f, FontStyles.Bold, TextAlignmentOptions.Left,
                sector34Style ? Sector34Copper : Gold);
            Anchor(subtitle.rectTransform, sector34Style ? new Vector2(0.045f, 0.805f) : new Vector2(0.04f, 0.835f),
                sector34Style ? new Vector2(0.66f, 0.875f) : new Vector2(0.68f, 0.9f));

            stateBadge = CreateText(background, "StateBadge", T("dlw.dynasty_overview.loading"),
                sector34Style ? 28f : 15f, FontStyles.Bold, TextAlignmentOptions.Center,
                sector34Style ? Sector34Copper : Gold);
            Anchor(stateBadge.rectTransform, sector34Style ? new Vector2(0.68f, 0.805f) : new Vector2(0.68f, 0.82f),
                sector34Style ? new Vector2(0.885f, 0.875f) : new Vector2(0.87f, 0.89f));

            Image identity = CreatePanel(background, "Identity", sector34Style ? Sector34Panel : Panel,
                sector34Style ? Sector34Copper : Gold, 2f);
            Anchor(identity.rectTransform, sector34Style ? new Vector2(0.045f, 0.59f) : new Vector2(0.04f, 0.61f),
                sector34Style ? new Vector2(0.955f, 0.79f) : new Vector2(0.96f, 0.815f));
            RectTransform emblemHost = new GameObject("DynastyEmblem", typeof(RectTransform)).GetComponent<RectTransform>();
            emblemHost.SetParent(identity.rectTransform, false);
            Anchor(emblemHost, new Vector2(0.02f, 0.06f), new Vector2(0.18f, 0.94f));
            emblemView = DLWDynastyEmblemView.Create(emblemHost, "Emblem");
            Stretch((RectTransform)emblemView.transform, Vector2.zero, Vector2.zero);
            emblemView.Apply(DLWDynastyEmblemCatalog.Default());
            dynastyName = CreateText(identity.rectTransform, "DynastyName", T("dlw.dynasty_overview.loading"),
                sector34Style ? 46f : 31f, FontStyles.Bold, TextAlignmentOptions.TopLeft,
                sector34Style ? Sector34Text : Ivory);
            Anchor(dynastyName.rectTransform, new Vector2(0.2f, 0.38f), new Vector2(0.7f, 0.88f));
            dynastyCode = CreateText(identity.rectTransform, "DynastyCode", "", sector34Style ? 31f : 20f,
                FontStyles.Bold, TextAlignmentOptions.Left, sector34Style ? Sector34Copper : Gold);
            Anchor(dynastyCode.rectTransform, new Vector2(0.2f, 0.1f), new Vector2(0.68f, 0.4f));
            copyButton = CreateButton(identity.rectTransform, "CopyDynastyCode", T("dlw.dynasty_overview.copy"),
                CopyCode, Gold);
            Anchor(copyButton.image.rectTransform, new Vector2(0.73f, 0.1f), new Vector2(0.95f, 0.85f));

            Image governance = CreatePanel(background, "Governance", sector34Style ? Sector34PanelSoft : PanelSoft,
                sector34Style ? Sector34Copper : Cyan, 1.5f);
            Anchor(governance.rectTransform, sector34Style ? new Vector2(0.045f, 0.265f) : new Vector2(0.04f, 0.25f),
                sector34Style ? new Vector2(0.335f, 0.555f) : new Vector2(0.34f, 0.565f));
            governanceTitle = CreateText(governance.rectTransform, "Title", T("dlw.dynasty_overview.members"),
                sector34Style ? 30f : 19f, FontStyles.Bold, TextAlignmentOptions.Left,
                sector34Style ? Sector34Copper : Cyan);
            Anchor(governanceTitle.rectTransform, new Vector2(0.07f, 0.76f), new Vector2(0.92f, 0.92f));
            AddCardIcon(governance.rectTransform, "users", sector34Style ? Sector34Copper : Cyan);
            governanceDetails = CreateText(governance.rectTransform, "Details", "", sector34Style ? 30f : 20f,
                FontStyles.Normal, TextAlignmentOptions.TopLeft, sector34Style ? Sector34Text : Ivory);
            Anchor(governanceDetails.rectTransform, new Vector2(0.07f, 0.12f), new Vector2(0.92f, 0.72f));

            Image economy = CreatePanel(background, "Economy", sector34Style ? Sector34PanelSoft : PanelSoft,
                sector34Style ? Sector34Copper : Gold, 1.5f);
            Anchor(economy.rectTransform, sector34Style ? new Vector2(0.355f, 0.265f) : new Vector2(0.355f, 0.25f),
                sector34Style ? new Vector2(0.645f, 0.555f) : new Vector2(0.645f, 0.565f));
            economyTitle = CreateText(economy.rectTransform, "Title", T("dlw.dynasty_overview.treasury"),
                sector34Style ? 30f : 19f, FontStyles.Bold, TextAlignmentOptions.Left,
                sector34Style ? Sector34Copper : Gold);
            Anchor(economyTitle.rectTransform, new Vector2(0.07f, 0.76f), new Vector2(0.92f, 0.92f));
            AddCardIcon(economy.rectTransform, "wallet", sector34Style ? Sector34Copper : Gold);
            economyDetails = CreateText(economy.rectTransform, "Details", "", sector34Style ? 30f : 20f,
                FontStyles.Normal, TextAlignmentOptions.TopLeft, sector34Style ? Sector34Text : Ivory);
            Anchor(economyDetails.rectTransform, new Vector2(0.07f, 0.12f), new Vector2(0.92f, 0.72f));

            Image development = CreatePanel(background, "Development", sector34Style ? Sector34PanelSoft : PanelSoft,
                sector34Style ? Sector34Copper : Green, 1.5f);
            Anchor(development.rectTransform, sector34Style ? new Vector2(0.665f, 0.265f) : new Vector2(0.66f, 0.25f),
                sector34Style ? new Vector2(0.955f, 0.555f) : new Vector2(0.96f, 0.565f));
            developmentTitle = CreateText(development.rectTransform, "Title", T("dlw.dynasty_overview.reputation"),
                sector34Style ? 30f : 19f, FontStyles.Bold, TextAlignmentOptions.Left,
                sector34Style ? Sector34Copper : Green);
            Anchor(developmentTitle.rectTransform, new Vector2(0.07f, 0.76f), new Vector2(0.92f, 0.92f));
            AddCardIcon(development.rectTransform, "reward-star", sector34Style ? Sector34Copper : Green);
            developmentDetails = CreateText(development.rectTransform, "Details", "", sector34Style ? 29f : 18f,
                FontStyles.Normal, TextAlignmentOptions.TopLeft, sector34Style ? Sector34Text : Ivory);
            Anchor(developmentDetails.rectTransform, new Vector2(0.07f, 0.12f), new Vector2(0.92f, 0.72f));

            notice = CreateText(background, "Notice", "", sector34Style ? 28f : 16f,
                FontStyles.Bold, TextAlignmentOptions.Left, sector34Style ? Sector34Copper : Gold);
            Anchor(notice.rectTransform, sector34Style ? new Vector2(0.045f, 0.07f) : new Vector2(0.04f, 0.07f),
                sector34Style ? new Vector2(0.73f, 0.2f) : new Vector2(0.76f, 0.175f));
            refreshButton = CreateButton(background, "RefreshDynasty", T("dlw.dynasty_overview.refresh"),
                Refresh, Cyan);
            Anchor(refreshButton.image.rectTransform,
                sector34Style ? new Vector2(0.765f, 0.075f) : new Vector2(0.8f, 0.055f),
                sector34Style ? new Vector2(0.955f, 0.205f) : new Vector2(0.96f, 0.185f));
            AddButtonIcon(refreshButton, "refresh", sector34Style ? Sector34Copper : Cyan);

            window.SetActive(false);
        }

        private RectTransform ResolveWindowHost()
        {
            if (!sector34Style || safeArea == null)
                return safeArea;
            Canvas canvas = safeArea.GetComponentInParent<Canvas>();
            return canvas != null && canvas.rootCanvas.transform is RectTransform root ? root : safeArea;
        }

        private void ApplySector34Frame(RectTransform background)
        {
            if (background == null) return;
            background.SetParent(ResolveWindowHost(), false);
            background.anchorMin = Vector2.zero;
            background.anchorMax = Vector2.one;
            background.offsetMin = Vector2.zero;
            background.offsetMax = Vector2.zero;
            if (background.GetComponent<DLWSector34InformationFullscreen>() == null)
                background.gameObject.AddComponent<DLWSector34InformationFullscreen>();
            Image image = background.GetComponent<Image>();
            if (image != null)
            {
                background.Find("GlassSurface")?.gameObject.SetActive(false);
                image.overrideSprite = null;
                image.sprite = null;
                image.color = Sector34Background;
                image.raycastTarget = true;
                foreach (Shadow shadow in image.GetComponents<Shadow>()) shadow.enabled = false;
            }
            if (background.Find("Title") is RectTransform heading)
                Anchor(heading, new Vector2(.045f, .885f), new Vector2(.83f, .975f));
            if (background.Find("CloseBounds") is RectTransform bounds)
            {
                Anchor(bounds, new Vector2(.91f, .875f), new Vector2(.975f, .975f));
                Button close = bounds.GetComponentInChildren<Button>(true);
                if (close != null)
                {
                    StyleSector34Button(close, 44f);
                    close.transform.Find("ActionIcon")?.gameObject.SetActive(false);
                    DLWSector34CloseGlyph glyph = new GameObject("Sector34CloseGlyph", typeof(RectTransform),
                        typeof(CanvasRenderer), typeof(DLWSector34CloseGlyph)).GetComponent<DLWSector34CloseGlyph>();
                    glyph.transform.SetParent(close.transform, false);
                    glyph.rectTransform.anchorMin = glyph.rectTransform.anchorMax = new Vector2(.5f, .5f);
                    glyph.rectTransform.sizeDelta = new Vector2(44f, 44f);
                    glyph.color = Sector34Copper;
                    glyph.raycastTarget = false;
                }
            }
        }

        private void OnLanguageChanged(GameLanguage language)
        {
            SetButtonLabel(openButton, T("dlw.dynasty_overview.open"));
            if (title != null) title.text = T("dlw.dynasty_overview.title");
            if (subtitle != null) subtitle.text = T("dlw.dynasty_overview.subtitle");
            if (governanceTitle != null) governanceTitle.text = T("dlw.dynasty_overview.members");
            if (economyTitle != null) economyTitle.text = T("dlw.dynasty_overview.treasury");
            if (developmentTitle != null) developmentTitle.text = T("dlw.dynasty_overview.reputation");
            SetButtonLabel(copyButton, T("dlw.dynasty_overview.copy"));
            SetButtonLabel(refreshButton, T("dlw.dynasty_overview.refresh"));
            if (requestInFlight) SetLoadingState();
            else if (current != null) RenderState();
        }

        private void OpenWindow()
        {
            if (window == null || window.activeSelf)
                return;
            CaptureControls();
            window.SetActive(true);
            window.transform.SetAsLastSibling();
            if (!requestInFlight)
                StartCoroutine(LoadState());
        }

        private void CloseWindow()
        {
            requestGeneration++;
            requestInFlight = false;
            if (window != null)
                window.SetActive(false);
            RestoreControls();
        }

        private void Refresh()
        {
            if (!requestInFlight)
                StartCoroutine(LoadState());
        }

        private IEnumerator LoadState()
        {
            int generation = ++requestGeneration;
            string requestToken = ProfileService.GetCurrentSessionToken();
            requestInFlight = true;
            SetLoadingState();
            using (UnityWebRequest request = UnityWebRequest.Get(
                       BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, StatePath)))
            {
                ProfileService.ApplySessionAuthorization(request, requestToken);
                yield return request.SendWebRequest();
                if (generation != requestGeneration || requestToken != ProfileService.GetCurrentSessionToken())
                {
                    if (generation == requestGeneration) requestInFlight = false;
                    yield break;
                }
                current = ParseResponse(request);
            }
            requestInFlight = false;
            if (window != null && window.activeInHierarchy)
                RenderState();
        }

        private DynastyStateResponse ParseResponse(UnityWebRequest request)
        {
            string json = request != null && request.downloadHandler != null
                ? request.downloadHandler.text
                : string.Empty;
            if (!string.IsNullOrWhiteSpace(json))
            {
                try
                {
                    DynastyStateResponse response = JsonUtility.FromJson<DynastyStateResponse>(json);
                    if (JsonFieldIsNull(json, "dynasty")) response.dynasty = null;
                    else if (response.dynasty != null) response.hasDynasty = true;
                    return response;
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("[DynastyLegacy] Dynasty overview response parse failed: " +
                                     exception.Message);
                }
            }
            return new DynastyStateResponse
            {
                success = false,
                error = request != null ? request.error : "dynasty-state-unavailable"
            };
        }

        private void SetLoadingState()
        {
            if (stateBadge != null)
            {
                stateBadge.color = sector34Style ? Sector34Copper : Gold;
                stateBadge.text = T("dlw.dynasty_overview.loading");
            }
            if (notice != null)
            {
                notice.color = sector34Style ? Sector34Copper : Gold;
                notice.text = T("dlw.dynasty_overview.syncing");
            }
            if (refreshButton != null)
                refreshButton.interactable = false;
            if (copyButton != null)
                copyButton.interactable = false;
        }

        private void RenderState()
        {
            if (refreshButton != null)
                refreshButton.interactable = true;

            if (current == null || !current.success)
            {
                stateBadge.color = Red;
                stateBadge.text = T("dlw.dynasty_overview.offline");
                dynastyName.text = T("dlw.dynasty_overview.unavailable");
                dynastyCode.text = string.Empty;
                governanceDetails.text = T("dlw.dynasty_overview.unavailable");
                economyDetails.text = T("dlw.dynasty_overview.unavailable");
                developmentDetails.text = T("dlw.dynasty_overview.retry");
                notice.color = Red;
                notice.text = TranslateError(current != null ? current.error : string.Empty);
                copyButton.interactable = false;
                if (emblemView != null) emblemView.gameObject.SetActive(false);
                return;
            }

            if (!HasDynasty(current))
            {
                stateBadge.color = sector34Style ? Sector34Copper : Gold;
                stateBadge.text = T("dlw.dynasty_overview.state_unregistered");
                dynastyName.text = T("dlw.dynasty_overview.unregistered");
                dynastyCode.text = T("dlw.dynasty_overview.station");
                governanceDetails.text = T("dlw.dynasty_overview.no_members");
                economyDetails.text = T("dlw.dynasty_overview.no_treasury");
                developmentDetails.text = T("dlw.dynasty_overview.no_reputation");
                notice.color = sector34Style ? Sector34Copper : Gold;
                notice.text = T("dlw.dynasty_overview.after_register");
                copyButton.interactable = false;
                if (emblemView != null) emblemView.gameObject.SetActive(false);
                return;
            }

            DynastyDto dynasty = current.dynasty;
            if (emblemView != null)
            {
                emblemView.gameObject.SetActive(true);
                emblemView.Apply(dynasty.emblem);
            }
            stateBadge.color = sector34Style ? new Color(.58f, .72f, .56f, 1f) : Green;
            stateBadge.text = string.Equals(dynasty.status, "active", StringComparison.OrdinalIgnoreCase)
                ? T("dlw.dynasty_overview.active")
                : T("dlw.dynasty_overview.synced");
            dynastyName.text = "<b>" + Escape(dynasty.name) + "</b>";
            string codeColor = sector34Style ? "#D1A86E" : "#F5AD2E";
            dynastyCode.text = F("dlw.dynasty_overview.code", "<color=" + codeColor + ">" +
                Escape(dynasty.code) + "</color>");
            governanceDetails.text = T("dlw.dynasty_overview.founder") + "\n<b>" +
                                     Escape(string.IsNullOrWhiteSpace(dynasty.founderName)
                                         ? "—"
                                         : dynasty.founderName) +
                                     "</b>\n\n<b>" + F("dlw.dynasty_overview.member_count", dynasty.memberCount) + "</b>";
            economyDetails.text = "<b>" + dynasty.treasurySolars.ToString("N0") +
                                  " SOL</b>\n\n" + F("dlw.dynasty_overview.tax", (dynasty.taxRateBasisPoints / 100f).ToString("0.##"));
            developmentDetails.text = "<b>" +
                                      dynasty.imperialReputationPoints.ToString("N0") +
                                      "</b>\n\n" + T("dlw.dynasty_overview.growth");
            notice.color = sector34Style ? Sector34Copper : Gold;
            notice.text = BuildRegistrationNotice(dynasty.createdAt);
            copyButton.interactable = !string.IsNullOrWhiteSpace(dynasty.code);
        }

        private static string BuildRegistrationNotice(string createdAt)
        {
            DateTime parsed;
            if (DateTime.TryParse(createdAt, out parsed))
                return F("dlw.dynasty_overview.since", parsed.ToLocalTime().ToString("dd.MM.yyyy"));
            return T("dlw.dynasty_overview.synced");
        }

        private void CopyCode()
        {
            string code = current != null && current.dynasty != null ? current.dynasty.code : string.Empty;
            if (string.IsNullOrWhiteSpace(code))
                return;
            GUIUtility.systemCopyBuffer = code;
            notice.color = sector34Style ? new Color(.58f, .72f, .56f, 1f) : Green;
            notice.text = F("dlw.dynasty_overview.copied", Escape(code));
        }

        private void CaptureControls()
        {
            if (controlsCaptured)
                return;
            ResolveRuntimeReferences();
            controlsCaptured = true;
            previousCapsuleEnabled = capsule != null && capsule.enabled;
            previousZoomEnabled = zoom != null && zoom.enabled;
            previousTransitEnabled = transit != null && transit.enabled;
            if (capsule != null)
            {
                capsule.HoldPosition();
                capsule.enabled = false;
            }
            if (zoom != null)
                zoom.enabled = false;
            if (transit != null)
                transit.enabled = false;
            if (mapButton != null)
                mapButton.interactable = false;
            if (openButton != null)
                openButton.interactable = false;
        }

        private void RestoreControls()
        {
            if (!controlsCaptured)
                return;
            controlsCaptured = false;
            if (capsule != null)
            {
                capsule.HoldPosition();
                capsule.enabled = previousCapsuleEnabled;
            }
            if (zoom != null)
                zoom.enabled = previousZoomEnabled;
            if (transit != null)
                transit.enabled = previousTransitEnabled;
            if (mapButton != null)
                mapButton.interactable = true;
            if (openButton != null)
                openButton.interactable = true;
        }

        private static string TranslateError(string error)
        {
            string value = string.IsNullOrWhiteSpace(error) ? string.Empty : error.ToLowerInvariant();
            if (value.Contains("invalid-session"))
                return T("dlw.dynasty_overview.error_session");
            if (value.Contains("registered-account"))
                return T("dlw.dynasty_overview.error_account");
            return T("dlw.dynasty_overview.error_generic");
        }

        private static bool HasDynasty(DynastyStateResponse response)
        {
            return response != null && response.hasDynasty && response.dynasty != null;
        }

        private static bool JsonFieldIsNull(string json, string field)
        {
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(field)) return false;
            int fieldIndex = json.IndexOf("\"" + field + "\"", StringComparison.Ordinal);
            if (fieldIndex < 0) return false;
            int colonIndex = json.IndexOf(':', fieldIndex + field.Length + 2);
            if (colonIndex < 0) return false;
            int valueIndex = colonIndex + 1;
            while (valueIndex < json.Length && char.IsWhiteSpace(json[valueIndex])) valueIndex++;
            return valueIndex + 4 <= json.Length &&
                   string.Compare(json, valueIndex, "null", 0, 4, StringComparison.OrdinalIgnoreCase) == 0;
        }

        private static string Escape(string value)
        {
            return (value ?? string.Empty).Replace("&", "&amp;").Replace("<", "&lt;")
                .Replace(">", "&gt;");
        }

        private Image CreatePanel(Transform parent, string name, Color color, Color border,
            float borderWidth)
        {
            Image panel = CreateImage(parent, name, color);
            if (sector34Style)
            {
                panel.overrideSprite = null;
                panel.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Sector34InformationV01/button");
                panel.type = Image.Type.Sliced;
                panel.color = Color.white;
                foreach (Shadow shadow in panel.GetComponents<Shadow>()) shadow.enabled = false;
                return panel;
            }
            DLWPhoneHudStyle.GlassPanel(panel, Mathf.Max(12f, borderWidth * 14f));
            if (panel.GetComponent<Outline>() is Outline outline)
                outline.effectColor = new Color(border.r, border.g, border.b, .78f);
            return panel;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            Image image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image))
                .GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = color;
            return image;
        }

        private TMP_Text CreateText(Transform parent, string name, string value, float size,
            FontStyles style, TextAlignmentOptions alignment, Color color)
        {
            TMP_Text text = DLWObjectWindowUi.Label(parent, name, value, size, Vector2.zero, Vector2.one);
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = color;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            if (sector34Style)
                StyleSector34Text(text, size, alignment, color, style);
            return text;
        }

        private Button CreateButton(Transform parent, string name, string label,
            UnityEngine.Events.UnityAction action, Color accent)
        {
            Button button = DLWObjectWindowUi.Button(parent, name, label, action, Vector2.zero, Vector2.one);
            if (sector34Style)
            {
                StyleSector34Button(button, 31f);
                return button;
            }
            DLWPhoneHudStyle.StationButton(button);
            TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
            text.fontSize = text.fontSizeMax = 22f;
            text.fontSizeMin = 16f;
            text.color = Ivory;
            return button;
        }

        private void AddCardIcon(RectTransform card, string key, Color color)
        {
            Image icon = DLWPhoneHudStyle.Icon(card, key, color, sector34Style ? 42f : 28f, 0f, "HeaderIcon");
            icon.raycastTarget = false;
            Anchor(icon.rectTransform, new Vector2(.82f,.77f), new Vector2(.93f,.92f));
        }

        private void AddButtonIcon(Button button, string key, Color color)
        {
            if (button == null) return;
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null) Anchor(label.rectTransform, new Vector2(.32f,.08f), new Vector2(.94f,.92f));
            Image icon = DLWPhoneHudStyle.Icon(button.image.rectTransform, key, color,
                sector34Style ? 38f : 24f, 0f, "ButtonIcon");
            Anchor(icon.rectTransform, new Vector2(.08f,.18f), new Vector2(.27f,.82f));
        }

        private static void StyleSector34Text(TMP_Text text, float size, TextAlignmentOptions alignment,
            Color color, FontStyles style)
        {
            if (text == null) return;
            DLWCharacterSelectionMenuSkin.ApplyFont(text);
            text.fontSize = text.fontSizeMax = size;
            text.fontSizeMin = Mathf.Max(22f, size - 7f);
            text.enableAutoSizing = true;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = color;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
        }

        private static void StyleSector34Button(Button button, float size)
        {
            if (button == null || button.image == null) return;
            button.transform.Find("GlassSurface")?.gameObject.SetActive(false);
            button.image.overrideSprite = null;
            button.image.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Sector34InformationV01/button");
            button.image.type = Image.Type.Sliced;
            button.image.color = Color.white;
            button.image.raycastTarget = true;
            foreach (Shadow shadow in button.image.GetComponents<Shadow>()) shadow.enabled = false;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, .96f, .9f, 1f);
            colors.pressedColor = new Color(.72f, .69f, .65f, 1f);
            colors.disabledColor = new Color(.48f, .48f, .48f, .8f);
            button.colors = colors;
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
                StyleSector34Text(label, size, TextAlignmentOptions.Center, Sector34Text, FontStyles.Bold);
        }

        private static void SetButtonLabel(Button button, string value)
        {
            TMP_Text label = button != null ? button.GetComponentInChildren<TMP_Text>(true) : null;
            if (label != null) label.text = value;
        }

        private static void Anchor(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = min;
            rect.offsetMax = max;
        }
    }
}
