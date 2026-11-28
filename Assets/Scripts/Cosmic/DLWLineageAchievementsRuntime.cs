using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWLineageAchievementsRuntime : MonoBehaviour
    {
        private const string StatePath = "/dynasty/world/lineage-achievements";
        private static readonly Color Ink = new Color(0.006f, 0.014f, 0.024f, 0.995f);
        private static readonly Color Panel = new Color(0.018f, 0.045f, 0.063f, 0.985f);
        private static readonly Color Gold = new Color(.82f, .72f, .49f, 1f);
        private static readonly Color Cyan = new Color(0.24f, 0.84f, 1f, 1f);
        private static readonly Color Ivory = new Color(0.94f, 0.95f, 0.91f, 1f);
        private static readonly Color Green = new Color(0.3f, 0.88f, 0.55f, 1f);
        private static readonly Color Red = new Color(1f, 0.34f, 0.27f, 1f);
        private static readonly Color Muted = new Color(0.45f, 0.55f, 0.61f, 1f);

        [Serializable]
        private sealed class AchievementStats
        {
            public long playerPoints;
            public long completedContracts;
            public long earnedSolars;
            public long earnedMilliSolars;
            public long miningPayouts;
            public long deliveryPayouts;
            public long employedCharacters;
            public long activeContracts;
            public long dynastyContributionPoints;
            public long dynastyPoints;
            public string dynastyName;
        }

        [Serializable]
        private sealed class StateResponse
        {
            public bool success;
            public string error;
            public AchievementStats achievements;
        }

        [Serializable] private sealed class ActivityResource { public string resourceId; public float amount; }
        [Serializable] private sealed class ActivityEntry
        {
            public string id, occurredAt, characterId, characterName, action, homeRoom, homeReason;
            public double spentSolars, earnedSolars;
            public ActivityResource[] resources;
        }
        [Serializable] private sealed class ActivityResponse
        {
            public bool success;
            public string error, serverTime, nextCursor;
            public ActivityEntry[] entries;
        }
        private RectTransform achievementsPane, logPane, logContent;
        private ScrollRect logScroll;
        private Button achievementsTab, logTab, logMore, logRefresh;
        private TMP_Text logStatus;
        private bool showingLog, logInFlight;
        private string logCursor;
        private int logGeneration;
        private readonly HashSet<string> logIds = new HashSet<string>();

        private RectTransform safeArea;
        private RectTransform world;
        private GameObject window;
        private Button openButton;
        private Button refreshButton;
        private TMP_Text status;
        private TMP_Text reputation;
        private TMP_Text contracts;
        private TMP_Text economy;
        private TMP_Text work;
        private TMP_Text dynasty;
        private readonly TMP_Text[] achievementTitles = new TMP_Text[4];
        private readonly TMP_Text[] achievementDetails = new TMP_Text[4];
        private readonly Image[] achievementCards = new Image[4];
        private DLWPlayerCapsuleController capsule;
        private DLWOrbitalZoomController zoom;
        private DLWOrbitalTransitSystem transit;
        private bool requestInFlight;
        private GameLanguage windowLanguage;
        private bool controlsCaptured;
        private bool previousCapsuleEnabled;
        private bool previousZoomEnabled;
        private bool previousTransitEnabled;

        internal static void Create(RectTransform safeAreaRoot, RectTransform worldRoot)
        {
            if (safeAreaRoot == null || worldRoot == null ||
                safeAreaRoot.GetComponent<DLWLineageAchievementsRuntime>() != null) return;
            DLWLineageAchievementsRuntime runtime =
                safeAreaRoot.gameObject.AddComponent<DLWLineageAchievementsRuntime>();
            runtime.safeArea = safeAreaRoot;
            runtime.world = worldRoot;
            runtime.ResolveControls();
            runtime.BuildLauncher();
        }

        private void OnDestroy() => RestoreControls();

        private void OnDisable()
        {
            ++logGeneration;
            logInFlight = false;
            RestoreControls();
        }

        private void BuildLauncher()
        {
            openButton = CreateButton(safeArea, "OpenLineageAchievements", GameLocalization.Text("dlw.lineage.ui.title"),
                OpenWindow, Gold);
            DLWCollapsibleHudColumns.RegisterPersistentShortcut(openButton.image.rectTransform,
                DLWCollapsibleHudColumns.Side.Left, 3, true);
        }

        private void BuildWindow()
        {
            windowLanguage=AppSettings.I!=null?AppSettings.I.Language:GameLanguage.Russian;
            Canvas owner=safeArea.GetComponentInParent<Canvas>();
            Transform host=owner!=null?owner.rootCanvas.transform:safeArea;
            Image root = CreatePanel(host, "LineageAchievementsWindow", Ink, Gold, 2f);
            Stretch(root.rectTransform,Vector2.zero,Vector2.zero);
            root.gameObject.AddComponent<DLWSector34InformationFullscreen>();
            window = root.gameObject;
            DLWGameplayModalGuard.Attach(window);

            TMP_Text title = CreateText(root.rectTransform, "Title", GameLocalization.Text("dlw.lineage.ui.title"), 50f,
                FontStyles.Bold, TextAlignmentOptions.Left, Ivory);
            Anchor(title.rectTransform, new Vector2(.04f,.89f),new Vector2(.84f,.975f));
            TMP_Text subtitle = CreateText(root.rectTransform, "Subtitle",
                GameLocalization.Text("dlw.lineage.ui.subtitle"), 28f,
                FontStyles.Bold, TextAlignmentOptions.Left, Gold);
            Anchor(subtitle.rectTransform, new Vector2(0.04f, 0.835f), new Vector2(0.72f, 0.9f));
            Button close = CreateButton(root.rectTransform, "CloseLineageAchievements", GameLocalization.Text("dlw.lineage.ui.close"),
                CloseWindow, Red);
            close.GetComponentInChildren<TMP_Text>().text="×";
            Anchor(close.image.rectTransform, new Vector2(.91f,.865f),new Vector2(.975f,.97f));

            achievementsTab = CreateButton(root.rectTransform, "AchievementsTab", GameLocalization.Text("dlw.lineage.ui.tab_achievements"), () => SelectTab(false), Gold);
            Anchor(achievementsTab.image.rectTransform, new Vector2(.04f, .745f), new Vector2(.48f, .825f));
            logTab = CreateButton(root.rectTransform, "ActivityLogTab", GameLocalization.Text("dlw.lineage.ui.tab_journal"), () => SelectTab(true), Cyan);
            Anchor(logTab.image.rectTransform, new Vector2(.50f, .745f), new Vector2(.96f, .825f));
            achievementsPane = new GameObject("Achievements", typeof(RectTransform)).GetComponent<RectTransform>();
            achievementsPane.SetParent(root.transform, false);
            Anchor(achievementsPane,new Vector2(.04f,.18f),new Vector2(.96f,.70f));
            Image primary = CreatePanel(achievementsPane, "Primary", Panel, Gold, 2f);
            Anchor(primary.rectTransform, new Vector2(0f,.69f),new Vector2(1f,1f));
            reputation = CreateMetric(primary.rectTransform, "Reputation", GameLocalization.Text("dlw.lineage.ui.metric_reputation"),
                new Vector2(0.025f, 0.1f), new Vector2(0.32f, 0.9f), Gold);
            contracts = CreateMetric(primary.rectTransform, "Contracts", GameLocalization.Text("dlw.lineage.ui.metric_contracts"),
                new Vector2(0.35f, 0.1f), new Vector2(0.65f, 0.9f), Cyan);
            dynasty = CreateMetric(primary.rectTransform, "Dynasty", GameLocalization.Text("dlw.lineage.ui.metric_dynasty"),
                new Vector2(0.68f, 0.1f), new Vector2(0.975f, 0.9f), Green);

            Image stats = CreatePanel(achievementsPane, "Statistics", Panel, Cyan, 1.5f);
            Anchor(stats.rectTransform, new Vector2(0f,.40f),new Vector2(1f,.66f));
            economy = CreateText(stats.rectTransform, "Economy", "", 19f,
                FontStyles.Normal, TextAlignmentOptions.MidlineLeft, Ivory);
            Anchor(economy.rectTransform, new Vector2(0.035f, 0.12f), new Vector2(0.49f, 0.88f));
            work = CreateText(stats.rectTransform, "Work", "", 19f,
                FontStyles.Normal, TextAlignmentOptions.MidlineLeft, Ivory);
            Anchor(work.rectTransform, new Vector2(0.52f, 0.12f), new Vector2(0.965f, 0.88f));

            string[] names = new[] { GameLocalization.Text("dlw.lineage.ui.achievement_first_contract"), GameLocalization.Text("dlw.lineage.ui.achievement_empire_service"), GameLocalization.Text("dlw.lineage.ui.achievement_reliable_lineage"), GameLocalization.Text("dlw.lineage.ui.achievement_empire_support") };
            string[] goals = new[] { GameLocalization.Text("dlw.lineage.ui.goal_1"), GameLocalization.Text("dlw.lineage.ui.goal_5"), GameLocalization.Text("dlw.lineage.ui.goal_10"), GameLocalization.Text("dlw.lineage.ui.goal_25") };
            for (int i = 0; i < 4; i++)
            {
                float left=i*.255f;
                achievementCards[i] = CreatePanel(achievementsPane, "Achievement" + i,
                    new Color(0.014f, 0.032f, 0.046f, 0.98f), Muted, 1f);
                Anchor(achievementCards[i].rectTransform, new Vector2(left,0f),new Vector2(left+.235f,.36f));
                achievementTitles[i] = CreateText(achievementCards[i].rectTransform, "Title", names[i], 17f,
                    FontStyles.Bold, TextAlignmentOptions.Center, Muted);
                Anchor(achievementTitles[i].rectTransform, new Vector2(0.06f, 0.49f), new Vector2(0.94f, 0.88f));
                achievementDetails[i] = CreateText(achievementCards[i].rectTransform, "Goal", goals[i], 15f,
                    FontStyles.Normal, TextAlignmentOptions.Center, Muted);
                Anchor(achievementDetails[i].rectTransform, new Vector2(0.06f, 0.12f), new Vector2(0.94f, 0.49f));
            }

            status = CreateText(root.rectTransform, "Status", "", 16f,
                FontStyles.Bold, TextAlignmentOptions.Left, Gold);
            Anchor(status.rectTransform, new Vector2(.04f,.035f),new Vector2(.75f,.14f));
            refreshButton = CreateButton(root.rectTransform, "RefreshLineageAchievements", GameLocalization.Text("dlw.lineage.ui.refresh"),
                Refresh, Cyan);
            Anchor(refreshButton.image.rectTransform, new Vector2(.80f,.045f),new Vector2(.96f,.135f));
            DLWMenuScreenHeader.Attach(root.rectTransform,title,close,null,refreshButton);
            BuildActivityLog(root.rectTransform);
            SelectTab(false, false);
            window.SetActive(false);
        }

        private void BuildActivityLog(RectTransform parent)
        {
            logPane = new GameObject("ActivityLog", typeof(RectTransform)).GetComponent<RectTransform>();
            logPane.SetParent(parent, false);
            Stretch(logPane, Vector2.zero, Vector2.zero);
            Image viewport = CreatePanel(logPane, "ActivityViewport", Panel, Cyan, 1f);
            Anchor(viewport.rectTransform, new Vector2(.04f, .18f), new Vector2(.96f, .72f));
            viewport.gameObject.AddComponent<RectMask2D>();
            logContent = new GameObject("Entries", typeof(RectTransform)).GetComponent<RectTransform>();
            logContent.SetParent(viewport.transform, false);
            logContent.anchorMin = new Vector2(0f, 1f);
            logContent.anchorMax = Vector2.one;
            logContent.pivot = new Vector2(.5f, 1f);
            logContent.offsetMin = logContent.offsetMax = Vector2.zero;
            var layout = logContent.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 12, 12);
            layout.spacing = 2;
            layout.childControlHeight = layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            var fitter = logContent.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            logScroll = viewport.gameObject.AddComponent<ScrollRect>();
            logScroll.viewport = viewport.rectTransform;
            logScroll.content = logContent;
            logScroll.horizontal = false;
            logScroll.movementType = ScrollRect.MovementType.Clamped;
            logScroll.scrollSensitivity = 35f;
            logStatus = CreateText(logPane, "LogState", "", 22f, FontStyles.Normal, TextAlignmentOptions.Left, Gold);
            logStatus.fontSize = 28f;
            logStatus.richText = false;
            Anchor(logStatus.rectTransform, new Vector2(.04f, .10f), new Vector2(.60f, .17f));
            logMore = CreateButton(logPane, "MoreActivity", GameLocalization.Text("dlw.lineage.ui.more"), () => { if (!logInFlight && !string.IsNullOrEmpty(logCursor)) StartCoroutine(LoadLog(false)); }, Cyan);
            Anchor(logMore.image.rectTransform, new Vector2(.63f, .07f), new Vector2(.77f, .145f));
            logRefresh = CreateButton(logPane, "RefreshActivity", GameLocalization.Text("dlw.lineage.ui.refresh"), RefreshLog, Cyan);
            Anchor(logRefresh.image.rectTransform, new Vector2(.80f, .07f), new Vector2(.96f, .145f));
            logMore.interactable = false;
        }

        private void SelectTab(bool journal, bool load = true)
        {
            showingLog = journal;
            achievementsPane.gameObject.SetActive(!journal);
            logPane.gameObject.SetActive(journal);
            if(status!=null)status.gameObject.SetActive(!journal);
            if(refreshButton!=null)refreshButton.gameObject.SetActive(!journal);
            achievementsTab.interactable = journal;
            logTab.interactable = !journal;
            if(gameObject.scene.name=="DLW_ShadowsQuarter")
            {
                achievementsTab.GetComponentInChildren<TMP_Text>().color=journal?new Color(.77f,.76f,.70f):new Color(.86f,.69f,.44f);
                logTab.GetComponentInChildren<TMP_Text>().color=journal?new Color(.86f,.69f,.44f):new Color(.77f,.76f,.70f);
            }
            if (load && window.activeSelf) { if (journal) RefreshLog(); else Refresh(); }
        }

        private void RefreshLog()
        {
            if (!logInFlight) StartCoroutine(LoadLog(true));
        }

        private IEnumerator LoadLog(bool reset)
        {
            logInFlight = true;
            int generation = ++logGeneration;
            logRefresh.interactable = logMore.interactable = false;
            logStatus.color = Gold;
            logStatus.text = GameLocalization.Text("dlw.lineage.ui.loading_log");
            string token = ProfileService.GetCurrentSessionToken();
            string path = "/dynasty/world/lineage/activity-log?limit=50" +
                (!reset && !string.IsNullOrEmpty(logCursor) ? "&before=" + UnityWebRequest.EscapeURL(logCursor) : "");
            using var request = UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path));
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, token);
            request.timeout = 10;
            yield return request.SendWebRequest();
            ActivityResponse response = null;
            try { response = JsonUtility.FromJson<ActivityResponse>(request.downloadHandler.text); }
            catch (ArgumentException) { }
            if (generation != logGeneration) yield break;
            logInFlight = false;
            logRefresh.interactable = true;
            bool sameSession = string.Equals(token, ProfileService.GetCurrentSessionToken(), StringComparison.Ordinal);
            if (!sameSession || BackendEndpoints.RequestFailed(request) || response == null || !response.success || response.entries == null)
            {
                logStatus.color = Red;
                logStatus.text = !sameSession || response?.error == "invalid-session" ? GameLocalization.Text("dlw.lineage.ui.session_ended") : GameLocalization.Text("dlw.lineage.ui.log_unavailable");
                logMore.interactable = !string.IsNullOrEmpty(logCursor);
                yield break;
            }
            if (reset)
            {
                logIds.Clear();
                for (int i = logContent.childCount - 1; i >= 0; i--)
                { var child = logContent.GetChild(i).gameObject; child.SetActive(false); Destroy(child); }
            }
            foreach (ActivityEntry entry in response.entries)
            {
                if (entry == null || string.IsNullOrEmpty(entry.id) || !logIds.Add(entry.id)) continue;
                TMP_Text text = CreateText(logContent, "Entry", FormatEntry(entry), 24f, FontStyles.Normal, TextAlignmentOptions.Left, Ivory);
                text.fontSize = 32f;
                text.richText = true;
                text.margin = new Vector4(8f, 6f, 8f, 6f);
                text.gameObject.AddComponent<LayoutElement>().minHeight = 42f;
            }
            logCursor = response.nextCursor;
            logMore.interactable = !string.IsNullOrEmpty(logCursor);
            logStatus.color = logIds.Count == 0 ? Gold : Green;
            logStatus.text = logIds.Count == 0 ? GameLocalization.Text("dlw.lineage.ui.log_empty") : GameLocalization.Format("dlw.lineage.ui.log_count_utc", logIds.Count);
            if (reset) logScroll.verticalNormalizedPosition = 1f;
        }

        private static string FormatEntry(ActivityEntry entry)
        {
            string date = DateTimeOffset.TryParse(entry.occurredAt, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time)
                ? time.UtcDateTime.ToString("dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture) + " UTC" : GameLocalization.Text("dlw.lineage.ui.time_unspecified");
            string action=entry.action;
            if(!string.IsNullOrEmpty(entry.homeReason))
            {
                string room=entry.homeRoom=="hygiene"?"hygiene_room":entry.homeRoom=="personalStorage"?"personal_storage":entry.homeRoom=="bedroom"?"bedroom":entry.homeRoom=="all"?"all":"shelf";
                string reason=entry.homeReason switch
                {"shelf_upgrade"=>"log_shelf_upgrade","home_contract_start"=>"log_home_contract_start","home_contract_auto"=>"log_home_contract_auto","service_once"=>"log_service_once","contract_start"=>"log_contract_start","contract_auto"=>"log_contract_auto",
                 "market_buy"=>"log_scrap_purchase","repair_start"=>"restore_room",_=>"maintenance_repair"};
                action=DLWHomeRoomRepairLocalization.Text(reason)+" · "+(room=="all"?DLWHomeRoomRepairLocalization.Text("home_contract_rooms"):room=="shelf"?DLWHomeRoomRepairLocalization.Text("shelf_title"):DLWMissingChildQuest.HomeGiftText(room));
            }
            var text = new StringBuilder(date).Append(" · <color=#FFD166>").Append(LogPlainText(string.IsNullOrEmpty(entry.characterName) ? entry.characterId : entry.characterName))
                .Append("</color> · ").Append(LogPlainText(action));
            if (entry.spentSolars != 0) text.Append(" · <color=#FF675A>").Append(GameLocalization.Format("dlw.lineage.ui.expense",entry.spentSolars.ToString("0.###",CultureInfo.InvariantCulture))).Append("</color>");
            if (entry.earnedSolars != 0) text.Append(" · <color=#4DE296>").Append(GameLocalization.Format("dlw.lineage.ui.income",entry.earnedSolars.ToString("0.###",CultureInfo.InvariantCulture))).Append("</color>");
            bool hasResourceCost = false;
            if (entry.resources != null) foreach (var resource in entry.resources)
            {
                if (resource == null || resource.amount == 0) continue;
                hasResourceCost = true;
                string title = resource.resourceId switch
                {
                    "purified_technical_water" => GameLocalization.Text("dlw.lineage.ui.resource_water"), "expedition_ration" => GameLocalization.Text("dlw.lineage.ui.resource_rations"), "metal_scrap"=>DLWHomeRoomRepairLocalization.Text("scrap_resource"), _ => resource.resourceId
                };
                text.Append(" · <color=#FF675A>").Append(LogPlainText(title)).Append(": ").Append(resource.amount.ToString("0.###", CultureInfo.InvariantCulture)).Append("</color>");
            }
            if (entry.spentSolars == 0 && entry.earnedSolars == 0 && !hasResourceCost) text.Append(" · " + GameLocalization.Text("dlw.lineage.ui.no_expenses"));
            return text.ToString().Replace('\r', ' ').Replace('\n', ' ');
        }

        private static string LogPlainText(string value) => (value ?? "").Replace('<', '‹').Replace('>', '›');

        private TMP_Text CreateMetric(RectTransform parent, string name, string caption,
            Vector2 min, Vector2 max, Color color)
        {
            TMP_Text metric = CreateText(parent, name, "—\n<size=75%>" + caption + "</size>", 42f,
                FontStyles.Bold, TextAlignmentOptions.Center, color);
            Anchor(metric.rectTransform, min, max);
            return metric;
        }

        private void OpenWindow()
        {
            GameLanguage language=AppSettings.I!=null?AppSettings.I.Language:GameLanguage.Russian;
            if(window!=null&&windowLanguage!=language)
            {
                StopAllCoroutines();requestInFlight=false;logInFlight=false;++logGeneration;
                window.SetActive(false);Destroy(window);window=null;logIds.Clear();logCursor=null;
            }
            if (window == null) BuildWindow();
            if (window.activeSelf) return;
            CaptureControls();
            window.SetActive(true);
            window.transform.SetAsLastSibling();
            if (showingLog) RefreshLog(); else Refresh();
        }

        private void CloseWindow()
        {
            if (window != null) window.SetActive(false);
            RestoreControls();
        }

        private void Refresh()
        {
            if (!requestInFlight) StartCoroutine(LoadState());
        }

        private IEnumerator LoadState()
        {
            requestInFlight = true;
            refreshButton.interactable = false;
            status.color = Gold;
            status.text = GameLocalization.Text("dlw.lineage.ui.syncing");
            using UnityWebRequest request = UnityWebRequest.Get(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, StatePath));
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, ProfileService.GetCurrentSessionToken());
            request.timeout = 8;
            yield return request.SendWebRequest();
            StateResponse response = Parse(request);
            requestInFlight = false;
            refreshButton.interactable = true;
            if (response == null || !response.success || response.achievements == null)
            {
                status.color = Red;
                status.text = response != null && response.error == "invalid-session"
                    ? GameLocalization.Text("dlw.lineage.ui.session_ended_caps")
                    : GameLocalization.Text("dlw.lineage.ui.online_unavailable");
                yield break;
            }
            Render(response.achievements);
        }

        private void Render(AchievementStats value)
        {
            reputation.text = value.playerPoints.ToString("N0") +
                "\n<size=75%>" + GameLocalization.Text("dlw.lineage.ui.metric_reputation") + "</size>";
            contracts.text = value.completedContracts.ToString("N0") +
                "\n<size=75%>" + GameLocalization.Text("dlw.lineage.ui.metric_contracts") + "</size>";
            dynasty.text = value.dynastyContributionPoints.ToString("N0") +
                "\n<size=75%>" + GameLocalization.Text("dlw.lineage.ui.metric_dynasty") + "</size>";
            long earnedMilli = value.earnedMilliSolars > 0
                ? value.earnedMilliSolars : value.earnedSolars * 1000L;
            economy.text = GameLocalization.Format("dlw.lineage.ui.economy", FormatSol(earnedMilli), value.miningPayouts.ToString("N0"));
            work.text = GameLocalization.Format("dlw.lineage.ui.work", value.deliveryPayouts.ToString("N0"), value.employedCharacters.ToString("N0"), value.activeContracts.ToString("N0"));
            int[] thresholds = { 1, 5, 10, 25 };
            for (int i = 0; i < thresholds.Length; i++)
            {
                bool unlocked = value.completedContracts >= thresholds[i];
                Color color = unlocked ? Green : Muted;
                achievementCards[i].color = unlocked
                    ? new Color(0.02f, 0.11f, 0.075f, 0.98f)
                    : new Color(0.014f, 0.032f, 0.046f, 0.98f);
                if(window!=null&&window.scene.name=="DLW_ShadowsQuarter")
                {
                    achievementCards[i].color=unlocked?new Color(1f,.91f,.72f,1):Color.white;
                    color=unlocked?new Color(.88f,.72f,.48f,1):new Color(.66f,.65f,.60f,1);
                }
                achievementTitles[i].color = color;
                achievementDetails[i].color = color;
                achievementDetails[i].text = unlocked ? GameLocalization.Text("dlw.lineage.ui.complete") : value.completedContracts + " / " + thresholds[i];
            }
            status.color = Green;
            status.text = string.IsNullOrWhiteSpace(value.dynastyName)
                ? GameLocalization.Text("dlw.lineage.ui.no_dynasty")
                : GameLocalization.Format("dlw.lineage.ui.dynasty_status", Escape(value.dynastyName).ToUpperInvariant(), value.dynastyPoints.ToString("N0"));
        }

        private static string FormatSol(long milliSolars)
        {
            long safe = Math.Max(0L, milliSolars);
            return (safe / 1000L).ToString("N0") + "." + (safe % 1000L).ToString("000") + " SOL";
        }

        private static StateResponse Parse(UnityWebRequest request)
        {
            if (request == null || BackendEndpoints.RequestFailed(request) || request.downloadHandler == null) return null;
            try { return JsonUtility.FromJson<StateResponse>(request.downloadHandler.text); }
            catch (ArgumentException) { return null; }
        }

        private void ResolveControls()
        {
            capsule = world != null ? world.GetComponentInChildren<DLWPlayerCapsuleController>(true) : null;
            zoom = world != null ? world.GetComponent<DLWOrbitalZoomController>() : null;
            transit = world != null ? world.GetComponent<DLWOrbitalTransitSystem>() : null;
        }

        private void CaptureControls()
        {
            if (controlsCaptured) return;
            ResolveControls();
            controlsCaptured = true;
            previousCapsuleEnabled = capsule != null && capsule.enabled;
            previousZoomEnabled = zoom != null && zoom.enabled;
            previousTransitEnabled = transit != null && transit.enabled;
            if (capsule != null) { capsule.HoldPosition(); capsule.enabled = false; }
            if (zoom != null) zoom.enabled = false;
            if (transit != null) transit.enabled = false;
            if (openButton != null) openButton.interactable = false;
        }

        private void RestoreControls()
        {
            if (!controlsCaptured) return;
            controlsCaptured = false;
            if (capsule != null) { capsule.HoldPosition(); capsule.enabled = previousCapsuleEnabled; }
            if (zoom != null) zoom.enabled = previousZoomEnabled;
            if (transit != null) transit.enabled = previousTransitEnabled;
            if (openButton != null) openButton.interactable = true;
        }

        private static string Escape(string value) => (value ?? string.Empty).Replace("&", "&amp;")
            .Replace("<", "&lt;").Replace(">", "&gt;");

        private static Image CreatePanel(Transform parent, string name, Color color, Color border, float width)
        {
            Image panel = CreateImage(parent, name, color);
            Outline outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(border.r, border.g, border.b, 0.78f);
            outline.effectDistance = new Vector2(width, -width);
            DLWPhoneHudStyle.GlassPanel(panel, 34f);
            ApplyPageSurface(panel);return panel;
        }

        private static Button CreateButton(Transform parent, string name, string label,
            UnityEngine.Events.UnityAction action, Color border)
        {
            Image image = CreatePanel(parent, name, new Color(border.r * 0.15f, border.g * 0.15f,
                border.b * 0.15f, 0.98f), border, 1f);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image; DLWPhoneHudStyle.StationButton(button);
            button.onClick.AddListener(action);
            TMP_Text text = CreateText(image.rectTransform, "Label", label, 15f,
                FontStyles.Bold, TextAlignmentOptions.Center, Ivory);
            Stretch(text.rectTransform, new Vector2(18f, 8f), new Vector2(-18f, -8f));
            ApplyPageSurface(image);
            return button;
        }

        private static void ApplyPageSurface(Image image)
        {
            if(image.gameObject.scene.name!="DLW_ShadowsQuarter"||image.name=="OpenLineageAchievements")return;
            image.transform.Find("GlassSurface")?.gameObject.SetActive(false);
            foreach(Shadow edge in image.GetComponents<Shadow>())edge.enabled=false;
            image.overrideSprite=null;image.color=Color.white;
            bool flat=image.name=="LineageAchievementsWindow"||image.name=="Primary"||image.name=="Statistics"||image.name=="ActivityViewport";
            if(flat){image.sprite=null;image.color=image.name=="LineageAchievementsWindow"?new Color(.125f,.153f,.161f,1):new Color(.105f,.13f,.14f,1);}
            else{image.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Sector34InformationV01/button");image.type=Image.Type.Sliced;}
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size,
            FontStyles style, TextAlignmentOptions alignment, Color color)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            MainLobbyButtonStyle.ApplyFont(text);
            if(parent.gameObject.scene.name=="DLW_ShadowsQuarter")DLWCharacterSelectionMenuSkin.ApplyFont(text);
            text.text = value;
            text.fontSize = Mathf.Max(32f, size);
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = color;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            if (name == "CaptainDetails" || name == "Details" || name == "List" || name == "Summary" ||
                name == "Description" || name == "Checklist" || name == "Text" || name == "Notice" || name == "Hint" || name == "Status")
                DLWPhoneHudStyle.ReadingText(text);
            if(parent.gameObject.scene.name=="DLW_ShadowsQuarter")
            {
                DLWCharacterSelectionMenuSkin.ApplyFont(text);text.fontSize=Mathf.Max(30f,size);text.enableAutoSizing=true;text.fontSizeMax=Mathf.Max(30f,size);text.fontSizeMin=26f;
                text.color=new Color(.89f,.85f,.78f);
            }
            return text;
        }

        private static void Anchor(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = min; rect.offsetMax = max;
        }
    }
}
