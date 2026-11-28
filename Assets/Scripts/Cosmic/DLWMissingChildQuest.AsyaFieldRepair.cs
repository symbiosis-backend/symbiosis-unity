using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using MahjongGame.Networking;
using MahjongGame.Monetization;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWMissingChildQuest
    {
        [Serializable] private sealed class AsyaFieldRepairTarget
        {
            public string stationId;
            public bool completed;
        }

        [Serializable] private sealed class AsyaFieldRepairReward
        {
            public int solars, reputation;
            public float mechanicsPractice;
        }

        [Serializable] private sealed class AsyaFieldRepairPendingReward
        {
            public string runId;
            public AsyaFieldRepairReward @base, ad;
        }

        [Serializable] private sealed class AsyaFieldRepairResponse
        {
            public bool success, claimed;
            public string error, phase, runId, repairTargetId, adTicket;
            public int repairRemainingSeconds, cooldownRemainingSeconds, kitsRemaining;
            public long serverTimeUnix;
            public AsyaFieldRepairTarget[] targets;
            public AsyaFieldRepairReward reward;
            public AsyaFieldRepairPendingReward pendingReward;
            [NonSerialized] public bool unknownOutcome;
        }

        [Serializable] private sealed class AsyaFieldRepairRequest
        {
            public string characterId, runId, targetId, transactionId, adTicket;
        }

        internal sealed class AsyaFieldRepairJournalProjection
        {
            internal bool completed;
            internal string runId, phase, destinationId, objective, rewardLine;
            internal int completedTargets, totalTargets;
        }

        private const string AsyaFieldRepairPath = "/dynasty/world/asya-field-repair/";
        private static readonly string[] AsyaFieldRepairStationIds =
        {
            "SlumsHive01", "SlumsHive02", "SpyGuildStation", "ThievesGuildStation",
            "DerelictHabitat_1", "DerelictHabitat_3"
        };

        private string asyaFieldRepairCharacter, asyaFieldRepairToken;
        private AsyaFieldRepairResponse asyaFieldRepair;
        private double asyaFieldRepairDeadline;
        private RectTransform asyaFieldRepairWindow;
        private Action asyaFieldRepairClose;
        private bool asyaFieldRepairEmbedded;
        private bool asyaFieldRepairDetails;
        private string asyaFieldRepairSignature;
        private string asyaFieldRepairRewardSoundRunId;
        private int asyaFieldRepairRevision;
        private bool asyaFieldRepairMutation;
        private readonly Dictionary<string, string> asyaFieldRepairTransactions = new();
        private static AsyaFieldRepairJournalProjection asyaFieldRepairJournalSnapshot;
        private static string asyaFieldRepairJournalCharacter, asyaFieldRepairJournalToken;

        private bool HasAsyaFieldRepairStatus => slums && asyaFieldRepair?.success == true &&
            asyaFieldRepairCharacter == DLWOnlineCharacterRosterService.ActiveCharacterId &&
            asyaFieldRepairToken == ProfileService.GetCurrentSessionToken();

        private bool HasAsyaFieldRepair => HasAsyaFieldRepairStatus &&
            asyaFieldRepair.phase is "travel" or "repairing" or "return" or "reward";

        private int AsyaFieldRepairSeconds => HasAsyaFieldRepairStatus &&
            asyaFieldRepair.phase == "repairing" && asyaFieldRepairDeadline > 0
                ? Mathf.Max(0, Mathf.CeilToInt((float)(asyaFieldRepairDeadline - Time.realtimeSinceStartupAsDouble))) : 0;

        private string AsyaFieldRepairDestination
        {
            get
            {
                if (!HasAsyaFieldRepair) return null;
                if (asyaFieldRepair.phase is "return" or "reward") return null;
                if (asyaFieldRepair.phase == "repairing") return asyaFieldRepair.repairTargetId;
                AsyaFieldRepairTarget target = Array.Find(asyaFieldRepair.targets ?? Array.Empty<AsyaFieldRepairTarget>(),
                    entry => entry != null && !entry.completed);
                return target?.stationId;
            }
        }

        private string AsyaFieldRepairObjective
        {
            get
            {
                if (!HasAsyaFieldRepair) return "";
                if (asyaFieldRepair.phase == "return")
                    return GameLocalization.Text("dlw.slums.asya_field_repair.objective_return");
                if (asyaFieldRepair.phase == "reward")
                    return GameLocalization.Text("dlw.slums.asya_field_repair.objective_reward");
                string destination = AsyaFieldRepairDestination;
                if (asyaFieldRepair.phase == "repairing")
                    return GameLocalization.Format(AsyaFieldRepairSeconds > 0
                        ? "dlw.slums.asya_field_repair.objective_repairing"
                        : "dlw.slums.asya_field_repair.objective_finish",
                        string.IsNullOrEmpty(destination) ? "—" : SlumsStationTitle(destination), AsyaFieldRepairSeconds);
                int complete = Array.FindAll(asyaFieldRepair.targets ?? Array.Empty<AsyaFieldRepairTarget>(),
                    target => target != null && target.completed).Length;
                return GameLocalization.Format("dlw.slums.asya_field_repair.objective_travel", complete, 3,
                    string.IsNullOrEmpty(destination) ? "—" : SlumsStationTitle(destination));
            }
        }

        internal static bool TryGetAsyaFieldRepairJournal(RectTransform worldRoot,
            out AsyaFieldRepairJournalProjection projection)
        {
            projection = null;
            string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            string token = ProfileService.GetCurrentSessionToken();
            if (asyaFieldRepairJournalCharacter != character || asyaFieldRepairJournalToken != token)
            {
                asyaFieldRepairJournalSnapshot = null;
                asyaFieldRepairJournalCharacter = character;
                asyaFieldRepairJournalToken = token;
            }
            var runtime = worldRoot != null ? worldRoot.GetComponent<DLWMissingChildQuest>() : null;
            if (runtime == null || !runtime.HasAsyaFieldRepairStatus)
            {
                projection = asyaFieldRepairJournalSnapshot;
                return projection != null;
            }
            bool active = runtime.HasAsyaFieldRepair;
            bool completed = (runtime.asyaFieldRepair.phase == "reported" ||
                runtime.asyaFieldRepair.phase == "cooldown" && runtime.asyaFieldRepair.claimed) &&
                !string.IsNullOrEmpty(runtime.asyaFieldRepair.runId);
            if (!active && !completed)
            {
                asyaFieldRepairJournalSnapshot = null;
                return false;
            }
            AsyaFieldRepairTarget[] targets = runtime.asyaFieldRepair.targets ?? Array.Empty<AsyaFieldRepairTarget>();
            int complete = Array.FindAll(targets, target => target != null && target.completed).Length;
            projection = new AsyaFieldRepairJournalProjection
            {
                completed = completed,
                runId = runtime.asyaFieldRepair.runId,
                phase = runtime.asyaFieldRepair.phase,
                destinationId = completed ? null : runtime.AsyaFieldRepairDestination,
                objective = completed
                    ? GameLocalization.Text("dlw.slums.asya_field_repair.journal_completed")
                    : runtime.AsyaFieldRepairObjective,
                rewardLine = AsyaFieldRepairRewardLine(runtime.asyaFieldRepair.reward),
                completedTargets = complete,
                totalTargets = Mathf.Max(3, targets.Length)
            };
            asyaFieldRepairJournalSnapshot = projection;
            return true;
        }

        private void InstallAsyaFieldRepair()
        {
            StartCoroutine(RefreshAsyaFieldRepairLoop());
            StartCoroutine(RefreshAsyaFieldRepairTimer());
            StartCoroutine(RunAsyaRepairPresentation());
            foreach (string stationId in AsyaFieldRepairStationIds)
                StartCoroutine(BindAsyaFieldRepairAction(stationId));
        }

        private IEnumerator BindAsyaFieldRepairAction(string stationId)
        {
            RectTransform target = null;
            for (int frame = 0; frame < 360 && target == null; frame++)
            {
                target = FindStoryTarget(stationId);
                if (target == null) yield return null;
            }
            if (target == null) yield break;
            bool Near() => capsule != null && !DLWOnlineWorldRuntime.IsObservingContract &&
                Vector2.Distance(capsule.CurrentPosition, world.InverseTransformPoint(target.position)) <= 1200f;
            bool Available()
            {
                if (!Near() || !HasAsyaFieldRepairStatus) return false;
                AsyaFieldRepairTarget assigned = Array.Find(asyaFieldRepair.targets ?? Array.Empty<AsyaFieldRepairTarget>(),
                    entry => entry != null && entry.stationId == stationId && !entry.completed);
                return assigned != null && (asyaFieldRepair.phase == "travel" ||
                    asyaFieldRepair.phase == "repairing" && asyaFieldRepair.repairTargetId == stationId &&
                    AsyaFieldRepairSeconds == 0);
            }
            void Repair()
            {
                if (!Available() || asyaFieldRepairMutation) return;
                string operation = asyaFieldRepair.phase == "repairing" ? "repair-complete" : "repair-start";
                StartCoroutine(MutateAsyaFieldRepair(operation, stationId, null));
            }
            bool Assigned()
            {
                if (!Near() || !HasAsyaFieldRepairStatus) return false;
                return Array.Exists(asyaFieldRepair.targets ?? Array.Empty<AsyaFieldRepairTarget>(),
                    entry => entry != null && entry.stationId == stationId && !entry.completed) &&
                    (asyaFieldRepair.phase == "travel" || asyaFieldRepair.phase == "repairing");
            }
            void OpenRepair()
            {
                if (Available()) Repair();
                // During repair the dedicated progress panel is already visible.
            }
            // Station action rows can be installed after their world objects.
            // Bind to their real row instead of creating a competing fallback row.
            while (target != null)
            {
                // A station may own separate far/near rows, installed at different times.
                // Idempotently attach the repair action to every matching row.
                DLWObjectActionRuntime.TryBindStoryQuest(target,
                    "AsyaFieldRepair_" + stationId, Assigned, OpenRepair, icon: "wrench",
                    description: GameLocalization.Text("dlw.slums.asya_field_repair.world_action"),
                    markerColor: DLWObjectActionRuntime.WorkMarkerColor, extendAvailability: true);
                yield return new WaitForSecondsRealtime(1f);
            }
        }

        private IEnumerator RefreshAsyaFieldRepairLoop()
        {
            while (this != null)
            {
                string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                string token = ProfileService.GetCurrentSessionToken();
                if (!string.IsNullOrEmpty(character) && !string.IsNullOrEmpty(token) && !asyaFieldRepairMutation)
                {
                    AsyaFieldRepairResponse response = null;
                    yield return SendAsyaFieldRepairRequest(character, token, "state", null, value => response = value);
                    if (response?.success == true && character == DLWOnlineCharacterRosterService.ActiveCharacterId &&
                        token == ProfileService.GetCurrentSessionToken())
                        ApplyAsyaFieldRepairStatus(character, token, response);
                }
                yield return new WaitForSecondsRealtime(HasAsyaFieldRepair ? 4f : 20f);
            }
        }

        private IEnumerator RefreshAsyaFieldRepairTimer()
        {
            while (this != null)
            {
                if (asyaFieldRepairWindow != null && HasAsyaFieldRepairStatus &&
                    asyaFieldRepair.phase == "repairing" && !string.IsNullOrEmpty(asyaFieldRepair.repairTargetId))
                {
                    TMP_Text status = asyaFieldRepairWindow.Find("AsyaFieldRepairBody/Target_" +
                        asyaFieldRepair.repairTargetId + "/Status")?.GetComponent<TMP_Text>();
                    if (status != null) status.text = GameLocalization.Format(
                        "dlw.slums.asya_field_repair.repairing", AsyaFieldRepairSeconds);
                }
                yield return new WaitForSecondsRealtime(.25f);
            }
        }

        private RectTransform asyaRepairProgressWindow;
        private DLWControlSuspension asyaRepairControlHold;
        private AudioSource asyaRepairAudio;
        private void ReleaseAsyaRepairPresentation()
        {
            if (asyaRepairAudio != null) { asyaRepairAudio.Stop(); Destroy(asyaRepairAudio); asyaRepairAudio = null; }
            asyaRepairControlHold?.Dispose();
            asyaRepairControlHold = null;
            if (asyaRepairProgressWindow != null) Destroy(asyaRepairProgressWindow.gameObject);
            asyaRepairProgressWindow = null;
        }

        private IEnumerator RunAsyaRepairPresentation()
        {
            float nextCompleteAttempt = 0f;
            while (this != null)
            {
                bool repairing = HasAsyaFieldRepairStatus && asyaFieldRepair.phase == "repairing";
                if (!repairing) ReleaseAsyaRepairPresentation();
                else
                {
                    if (asyaRepairProgressWindow == null)
                    {
                        capsule?.HoldPosition();
                        asyaRepairControlHold = DLWControlSuspension.Acquire(capsule);
                        asyaRepairProgressWindow = DLWObjectWindowUi.Frame(ui, "AsyaRepairProgress",
                            GameLocalization.Text("dlw.slums.asya_field_repair.title"), null, copper: true);
                        asyaRepairProgressWindow.anchorMin = new Vector2(.23f,.27f);
                        asyaRepairProgressWindow.anchorMax = new Vector2(.77f,.73f);
                        asyaRepairProgressWindow.offsetMin = asyaRepairProgressWindow.offsetMax = Vector2.zero;
                        DLWObjectWindowUi.CenterStationTitle(asyaRepairProgressWindow);
                        var icon = new GameObject("RepairIcon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                        icon.transform.SetParent(asyaRepairProgressWindow, false);
                        DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.07f,.46f), new Vector2(.19f,.73f));
                        icon.sprite = DLWPhoneHudStyle.GetIcon("wrench");
                        icon.preserveAspect = true;
                        icon.raycastTarget = false;
                        icon.color = new Color(1f,.78f,.43f);
                        var label = DLWObjectWindowUi.Label(asyaRepairProgressWindow, "RepairStatus", "", 34f,
                            new Vector2(.23f,.47f), new Vector2(.93f,.76f));
                        label.alignment = TextAlignmentOptions.MidlineLeft;
                        label.fontStyle = FontStyles.Bold;
                        Image track = new GameObject("Track", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                        track.transform.SetParent(asyaRepairProgressWindow, false);
                        DLWMarketUi.SetAnchors(track.rectTransform, new Vector2(.07f,.24f), new Vector2(.93f,.32f));
                        track.color = new Color(.035f,.10f,.14f);
                        Image barImage = new GameObject("Fill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                        barImage.transform.SetParent(track.transform, false);
                        barImage.color = new Color(.44f,.90f,.55f);
                        var timer = DLWObjectWindowUi.Label(asyaRepairProgressWindow, "Countdown", "", 30f,
                            new Vector2(.07f,.07f), new Vector2(.93f,.21f));
                        timer.alignment = TextAlignmentOptions.Center;
                        timer.color = new Color(.44f,.90f,.55f);
                        asyaRepairAudio = gameObject.AddComponent<AudioSource>();
                        asyaRepairAudio.playOnAwake = false;
                        asyaRepairAudio.spatialBlend = 0f;
                        asyaRepairAudio.volume = .65f;
                        asyaRepairAudio.clip = global::DownloadedResources.Load<AudioClip>("DynastyLegacy/Audio/FieldRepairWork10s");
                        if (asyaRepairAudio.clip != null && (AppSettings.I == null || AppSettings.I.SoundEnabled))
                        {
                            asyaRepairAudio.time = Mathf.Clamp(10f - AsyaFieldRepairSeconds, 0f, 9.9f);
                            asyaRepairAudio.Play();
                        }
                        nextCompleteAttempt = 0f;
                    }
                    if (asyaRepairAudio != null && AppSettings.I != null && !AppSettings.I.SoundEnabled) asyaRepairAudio.Stop();
                    int seconds = AsyaFieldRepairSeconds;
                    asyaRepairProgressWindow.SetAsLastSibling();
                    var status = asyaRepairProgressWindow.Find("RepairStatus").GetComponent<TMP_Text>();
                    status.text = SlumsStationTitle(asyaFieldRepair.repairTargetId);
                    asyaRepairProgressWindow.Find("Countdown").GetComponent<TMP_Text>().text =
                        GameLocalization.Format("dlw.slums.asya_field_repair.repairing", seconds);
                    var fill = (RectTransform)asyaRepairProgressWindow.Find("Track/Fill");
                    float remaining = (float)System.Math.Max(0, asyaFieldRepairDeadline - Time.realtimeSinceStartupAsDouble);
                    DLWMarketUi.SetAnchors(fill, Vector2.zero, new Vector2(1f - Mathf.Clamp01(remaining / 10f), 1f));
                    if (seconds == 0 && !asyaFieldRepairMutation && Time.unscaledTime >= nextCompleteAttempt)
                    {
                        nextCompleteAttempt = Time.unscaledTime + 3f;
                        yield return MutateAsyaFieldRepair("repair-complete", asyaFieldRepair.repairTargetId, null);
                    }
                }
                yield return new WaitForSecondsRealtime(.1f);
            }
        }

        private void ApplyAsyaFieldRepairStatus(string character, string token, AsyaFieldRepairResponse response)
        {
            if (asyaFieldRepairCharacter != character || asyaFieldRepairToken != token)
                asyaFieldRepairTransactions.Clear();
            string signature = AsyaFieldRepairStatusSignature(character, token, response);
            bool changed = signature != asyaFieldRepairSignature;
            bool rewardJustOpened = response?.phase == "reward" && asyaFieldRepair?.phase != "reward" &&
                asyaFieldRepairRewardSoundRunId != response.runId;
            asyaFieldRepairCharacter = character;
            asyaFieldRepairToken = token;
            asyaFieldRepair = response;
            asyaFieldRepairDeadline = response.phase == "repairing" && response.repairRemainingSeconds > 0
                ? Time.realtimeSinceStartupAsDouble + response.repairRemainingSeconds : 0;
            asyaFieldRepairRevision++;
            asyaFieldRepairSignature = signature;
            TryGetAsyaFieldRepairJournal(world, out _);
            if (rewardJustOpened)
            {
                ReleaseAsyaRepairPresentation();
                OpenAsyaFieldRepair();
                asyaFieldRepairRewardSoundRunId = response.runId;
                AudioClip clip = global::DownloadedResources.Load<AudioClip>("DynastyLegacy/quest_completion");
                if (clip != null && (AppSettings.I == null || AppSettings.I.SoundEnabled))
                {
                    AudioSource source = gameObject.AddComponent<AudioSource>();
                    source.PlayOneShot(clip);
                    Destroy(source, clip.length + .2f);
                }
            }
            if (changed)
            {
                ui?.GetComponent<DLWQuestLogRuntime>()?.UpdateQuestCards();
                RenderAsyaFieldRepairWindow();
            }
        }

        private static string AsyaFieldRepairStatusSignature(string character, string token,
            AsyaFieldRepairResponse response)
        {
            var value = new StringBuilder(character).Append('|').Append(token).Append('|')
                .Append(response?.phase).Append('|').Append(response?.runId).Append('|')
                .Append(response?.repairTargetId).Append('|').Append(response?.kitsRemaining).Append('|')
                .Append(response?.pendingReward?.runId).Append('|').Append(response?.claimed).Append('|')
                .Append((response?.cooldownRemainingSeconds ?? 0) / 60);
            foreach (AsyaFieldRepairTarget target in response?.targets ?? Array.Empty<AsyaFieldRepairTarget>())
                value.Append('|').Append(target?.stationId).Append(':').Append(target?.completed == true);
            return value.ToString();
        }

        private static IEnumerator SendAsyaFieldRepairRequest(string character, string token, string operation,
            AsyaFieldRepairRequest body, Action<AsyaFieldRepairResponse> completed)
        {
            body ??= new AsyaFieldRepairRequest();
            body.characterId = character;
            string url = BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, AsyaFieldRepairPath + operation);
            using var request = new UnityWebRequest(url, "POST");
            request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(body)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, token);
            request.timeout = 8;
            yield return request.SendWebRequest();
            AsyaFieldRepairResponse response = null;
            try { response = JsonUtility.FromJson<AsyaFieldRepairResponse>(request.downloadHandler.text); }
            catch (ArgumentException) { }
            if (response == null)
                response = new AsyaFieldRepairResponse { error = "asya-field-repair-unavailable", unknownOutcome = true };
            else if (BackendEndpoints.RequestFailed(request) && string.IsNullOrEmpty(response.error))
                response.unknownOutcome = true;
            completed(response);
        }

        private IEnumerator MutateAsyaFieldRepair(string operation, string targetId, Action completed,
            string adTicket = null, Action<AsyaFieldRepairResponse> responseCompleted = null)
        {
            if (asyaFieldRepairMutation || !HasAsyaFieldRepairStatus) yield break;
            string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            string token = ProfileService.GetCurrentSessionToken();
            if (string.IsNullOrEmpty(character) || string.IsNullOrEmpty(token)) yield break;
            string transactionKey = operation + ":" + (targetId ?? "") + ":" + (adTicket ?? "");
            if (!asyaFieldRepairTransactions.TryGetValue(transactionKey, out string transactionId))
                asyaFieldRepairTransactions[transactionKey] = transactionId = Guid.NewGuid().ToString("N");
            asyaFieldRepairMutation = true;
            AsyaFieldRepairResponse response = null;
            yield return SendAsyaFieldRepairRequest(character, token, operation, new AsyaFieldRepairRequest
            {
                runId = asyaFieldRepair?.runId,
                targetId = targetId,
                transactionId = transactionId,
                adTicket = adTicket
            }, value => response = value);
            asyaFieldRepairMutation = false;
            if (character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                token != ProfileService.GetCurrentSessionToken()) yield break;
            if (response?.success == true)
            {
                asyaFieldRepairTransactions.Remove(transactionKey);
                ApplyAsyaFieldRepairStatus(character, token, response);
                if (operation is "accept" or "repair-start" or "cancel" or "report" or "claim")
                {
                    DLWScrapPickupFeed.RefreshQuestItems();
                    DLWCharacterCharacteristicsRuntime.RefreshInventoryIfOpen();
                }
                if (operation is "accept" or "repair-complete") PlayQuestSound();
                if (operation == "claim")
                {
                    DLWScrapPickupFeed.RefreshSlumsReputation();
                    StartCoroutine(DLWOnlineCharacterRosterService.Refresh((_, __) => { }));
                }
                completed?.Invoke();
                responseCompleted?.Invoke(response);
                yield break;
            }
            if (response?.unknownOutcome != true && response?.error != "ad-verification-pending")
                asyaFieldRepairTransactions.Remove(transactionKey);
            responseCompleted?.Invoke(response);
            if (asyaFieldRepairWindow != null)
            {
                TMP_Text notice = asyaFieldRepairWindow.Find("AsyaFieldRepairBody/Notice")?.GetComponent<TMP_Text>();
                if (notice != null) notice.text = AsyaFieldRepairError(response?.error, response?.unknownOutcome == true);
            }
        }

        private void OpenAsyaFieldRepair(RectTransform parent = null)
        {
            if (HasAsyaFieldRepairStatus && asyaFieldRepair.phase is "travel" or "repairing" or "return")
            {
                ui?.GetComponent<DLWQuestLogRuntime>()?.OpenAsyaFieldRepair();
                return;
            }
            if (asyaFieldRepairWindow != null)
            {
                asyaFieldRepairWindow.SetAsLastSibling();
                return;
            }
            bool embeddedInStation = parent != null;
            RectTransform panel = null;
            void CloseOwnWindow()
            {
                if (panel == null) return;
                panel.gameObject.SetActive(false);
                Destroy(panel.gameObject);
                if (asyaFieldRepairWindow == panel) asyaFieldRepairWindow = null;
                asyaFieldRepairClose = null;
                asyaFieldRepairEmbedded = false;
                asyaFieldRepairDetails = false;
            }
            panel = embeddedInStation
                ? StationSection(parent, "AsyaFieldRepair", GameLocalization.Text("dlw.slums.asya_field_repair.title"), CloseOwnWindow)
                : DLWObjectWindowUi.Frame(ui, "AsyaFieldRepairHud", GameLocalization.Text("dlw.slums.asya_field_repair.title"),
                    CloseOwnWindow, copper: true);
            asyaFieldRepairWindow = panel;
            asyaFieldRepairClose = CloseOwnWindow;
            asyaFieldRepairEmbedded = embeddedInStation;
            asyaFieldRepairDetails = false;
            DLWObjectWindowUi.CenterStationTitle(panel);
            RenderAsyaFieldRepairWindow();
            if (embeddedInStation && IsCurrentSlumsWorkTarget(AsyaWorkshopStationId))
            {
                Button sem = DLWObjectWindowUi.Button(panel, "SemHandoff",
                    GameLocalization.Text("dlw.slums.asya_field_repair.sem_handoff"), () =>
                    {
                        CloseOwnWindow();
                        OpenSlumsWorkBoard(parent, AsyaWorkshopStationId);
                    }, new Vector2(.72f,.015f), new Vector2(.96f,.085f));
                DLWPhoneHudStyle.StationButton(sem);
            }
        }

        private void RenderAsyaFieldRepairWindow()
        {
            RectTransform panel = asyaFieldRepairWindow;
            if (panel == null) return;
            Transform old = panel.Find("AsyaFieldRepairBody");
            if (old != null)
            {
                old.gameObject.SetActive(false);
                Destroy(old.gameObject);
            }
            var body = new GameObject("AsyaFieldRepairBody", typeof(RectTransform)).GetComponent<RectTransform>();
            body.SetParent(panel, false);
            DLWMarketUi.SetAnchors(body, new Vector2(.035f,.07f), new Vector2(.965f,.875f));
            var notice = DLWObjectWindowUi.Label(body, "Notice", "", 25f,
                new Vector2(.07f,.01f), new Vector2(.93f,.08f));
            notice.alignment = TextAlignmentOptions.Center;
            if (!HasAsyaFieldRepairStatus)
            {
                ConfigureAsyaFieldRepairHeader(false, GameLocalization.Text("dlw.slums.ui.work"));
                var loading = DLWObjectWindowUi.Label(body, "Loading",
                    GameLocalization.Text("dlw.home.activity.loading"), 36f,
                    new Vector2(.10f,.38f), new Vector2(.90f,.62f));
                loading.alignment = TextAlignmentOptions.Center;
                return;
            }

            if (asyaFieldRepair.phase == "reward")
            {
                ConfigureAsyaFieldRepairHeader(false, GameLocalization.Text("dlw.slums.asya_field_repair.title"));
                RenderAsyaFieldRepairReward(body);
                return;
            }
            if (asyaFieldRepair.phase is "available" or "reported" or "cancelled" or "cooldown")
            {
                if (asyaFieldRepairDetails) RenderAsyaFieldRepairDetails(body);
                else RenderAsyaFieldRepairBoard(body);
                return;
            }

            ConfigureAsyaFieldRepairHeader(false, GameLocalization.Text("dlw.slums.asya_field_repair.title"));

            var summary = DLWObjectWindowUi.Label(body, "Summary", AsyaFieldRepairSummary(), 30f,
                new Vector2(.06f,.82f), new Vector2(.94f,.98f));
            summary.alignment = TextAlignmentOptions.Center;
            summary.textWrappingMode = TextWrappingModes.Normal;
            if (asyaFieldRepair.phase is "travel" or "repairing" or "return") RenderTargetCards(body);

            if (asyaFieldRepair.phase == "return")
                AddAction("Report", "dlw.slums.asya_field_repair.report", () =>
                    StartCoroutine(MutateAsyaFieldRepair("report", null, null)), .33f, .67f);
            else if (asyaFieldRepair.phase is "active" or "travel" or "repairing")
                AddAction("Cancel", "dlw.slums.asya_field_repair.cancel", () =>
                    StartCoroutine(MutateAsyaFieldRepair("cancel", null, null)), .39f, .61f);

            void AddAction(string name, string key, UnityEngine.Events.UnityAction action, float left, float right)
            {
                Button button = DLWObjectWindowUi.Button(body, name, GameLocalization.Text(key), action,
                    new Vector2(left,.09f), new Vector2(right,.18f));
                DLWPhoneHudStyle.StationButton(button);
                button.interactable = !asyaFieldRepairMutation;
            }
        }

        private void ConfigureAsyaFieldRepairHeader(bool details, string title)
        {
            RectTransform panel = asyaFieldRepairWindow;
            if (panel == null) return;
            TMP_Text heading = panel.Find("Title")?.GetComponent<TMP_Text>();
            if (heading != null) heading.text = title;
            Button back = panel.Find("BackBounds/Back")?.GetComponent<Button>();
            if (asyaFieldRepairEmbedded && back != null)
            {
                back.onClick.RemoveAllListeners();
                back.onClick.AddListener(details ? (UnityEngine.Events.UnityAction)(() =>
                {
                    asyaFieldRepairDetails = false;
                    RenderAsyaFieldRepairWindow();
                }) : () => asyaFieldRepairClose?.Invoke());
                return;
            }
            if (!asyaFieldRepairEmbedded && details && back == null)
            {
                DLWObjectWindowUi.AddStationHeaderAction(panel, "Back", "back", 122f, () =>
                {
                    asyaFieldRepairDetails = false;
                    RenderAsyaFieldRepairWindow();
                });
            }
            else if (!asyaFieldRepairEmbedded && !details && panel.Find("BackBounds") is Transform bounds)
            {
                bounds.gameObject.SetActive(false);
                Destroy(bounds.gameObject);
            }
        }

        private void RenderAsyaFieldRepairBoard(RectTransform body)
        {
            ConfigureAsyaFieldRepairHeader(false, GameLocalization.Text("dlw.slums.ui.work"));
            var reputation = AddSlumsReputationLabel(body, 28f, new Vector2(.12f,.88f),
                new Vector2(.88f,.98f), TextAnchor.MiddleCenter);
            StartCoroutine(FetchSlumsReputation(value =>
            {
                if (reputation != null && body != null && body.gameObject.activeInHierarchy) reputation.text = value;
            }));
            AsyaFieldRepairReward reward = asyaFieldRepair.reward;
            if (reward == null)
            {
                var unavailable = DLWObjectWindowUi.Label(body, "Unavailable",
                    GameLocalization.Text("dlw.slums.work.offline"), 34f,
                    new Vector2(.12f,.40f), new Vector2(.88f,.62f));
                unavailable.alignment = TextAlignmentOptions.Center;
                return;
            }
            var surface = new GameObject("Offer_field_repair", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            surface.transform.SetParent(body, false);
            DLWMarketUi.SetAnchors(surface.rectTransform, new Vector2(.045f,.48f), new Vector2(.955f,.70f));
            DLWPhoneHudStyle.GlassPanel(surface, 20f);
            var title = DLWObjectWindowUi.Label(surface.transform, "Title",
                GameLocalization.Text("dlw.slums.asya_field_repair.title"), 32f,
                new Vector2(.04f,.10f), new Vector2(.34f,.90f));
            title.alignment = TextAlignmentOptions.MidlineLeft;
            title.fontStyle = FontStyles.Bold;
            AddAsyaFieldRepairRowRewards(surface.rectTransform, reward);
            bool cooldown = asyaFieldRepair.phase != "available";
            string caption = cooldown
                ? GameLocalization.Format("dlw.slums.asya_field_repair.ready_in_short",
                    Mathf.Max(1, (asyaFieldRepair.cooldownRemainingSeconds + 59) / 60))
                : GameLocalization.Text("dlw.slums.work.view");
            Button inspect = CompactWorkButton(surface.rectTransform, "Inspect", caption, () =>
            {
                asyaFieldRepairDetails = true;
                RenderAsyaFieldRepairWindow();
            }, .97f, .18f, .22f, .64f, alignRight: true);
            inspect.interactable = !cooldown;
        }

        private static void AddAsyaFieldRepairRowRewards(RectTransform parent, AsyaFieldRepairReward reward)
        {
            AddValue("Solars", .34f, .49f, global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath),
                reward.solars.ToString(), new Color(1f,.78f,.30f));
            AddValue("Reputation", .49f, .62f, global::DownloadedResources.Load<Sprite>(SlumsReputationIconPath),
                reward.reputation.ToString("+0;-0;0"), new Color(.44f,.90f,.55f));
            AddValue("Mechanics", .62f, .75f, global::DownloadedResources.Load<Sprite>("DynastyLegacy/SkillIcons/mechanics"),
                "+" + reward.mechanicsPractice.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                new Color(.58f,.88f,1f));

            void AddValue(string name, float left, float right, Sprite sprite, string value, Color color)
            {
                var cell = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
                cell.SetParent(parent, false);
                DLWMarketUi.SetAnchors(cell, new Vector2(left,.10f), new Vector2(right,.90f));
                var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                icon.transform.SetParent(cell, false);
                icon.sprite = sprite;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.02f,.16f), new Vector2(.32f,.84f));
                var number = DLWObjectWindowUi.Label(cell, "Value", value, 28f,
                    new Vector2(.36f,0f), new Vector2(1f,1f));
                number.alignment = TextAlignmentOptions.MidlineLeft;
                number.color = color;
                number.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }

        private void RenderAsyaFieldRepairDetails(RectTransform body)
        {
            ConfigureAsyaFieldRepairHeader(true, GameLocalization.Text("dlw.slums.asya_field_repair.title"));
            AsyaFieldRepairReward reward = asyaFieldRepair.reward;
            if (reward == null) return;
            var description = DLWObjectWindowUi.Label(body, "Description",
                GameLocalization.Text("dlw.slums.asya_field_repair.description"), 38f,
                new Vector2(.09f,.57f), new Vector2(.91f,.84f));
            description.alignment = TextAlignmentOptions.Center;
            description.textWrappingMode = TextWrappingModes.Normal;
            description.fontSizeMin = 27f;
            AddDetailedWorkRewardTile(body, "Solars", .075f,
                global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath), "SOL", reward.solars.ToString(),
                new Color(1f,.78f,.30f));
            AddDetailedWorkRewardTile(body, "Reputation", .36f, global::DownloadedResources.Load<Sprite>(SlumsReputationIconPath),
                GameLocalization.Text("dlw.slums.reputation"), reward.reputation.ToString("+0;-0;0"),
                new Color(.44f,.90f,.55f));
            AddDetailedWorkRewardTile(body, "Mechanics", .645f,
                global::DownloadedResources.Load<Sprite>("DynastyLegacy/SkillIcons/mechanics"),
                GameLocalization.Text("dlw.professions.skill.mechanics"),
                "+" + reward.mechanicsPractice.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                new Color(.58f,.88f,1f));
            var notice = body.Find("Notice")?.GetComponent<TMP_Text>();
            if (notice != null)
                DLWMarketUi.SetAnchors(notice.rectTransform, new Vector2(.09f,.13f), new Vector2(.91f,.19f));
            Button accept = CompactWorkButton(body, "Accept", GameLocalization.Text("dlw.slums.work.accept"), () =>
            {
                if (notice != null) notice.text = GameLocalization.Text("dlw.home.activity.loading");
                StartCoroutine(MutateAsyaFieldRepair("accept", null, () => { asyaFieldRepairDetails = false; asyaFieldRepairClose?.Invoke(); }));
            }, .5f, .018f, .46f, fontSize: 42f, minimumWidth: 220f);
            TMP_Text label = accept.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.fontStyle = FontStyles.Bold;
                label.color = new Color(1f,.78f,.30f);
            }
            accept.interactable = !asyaFieldRepairMutation && asyaFieldRepair.phase == "available";
        }

        private void RenderTargetCards(RectTransform body)
        {
            AsyaFieldRepairTarget[] targets = asyaFieldRepair.targets ?? Array.Empty<AsyaFieldRepairTarget>();
            for (int i = 0; i < targets.Length && i < 3; i++)
            {
                AsyaFieldRepairTarget target = targets[i];
                if (target == null) continue;
                float top = .78f - i * .19f;
                var surface = DLWMarketUi.CreateImage(body, "Target_" + target.stationId, Color.white);
                DLWPhoneHudStyle.GlassPanel(surface, 18f);
                DLWMarketUi.SetAnchors(surface.rectTransform, new Vector2(.08f,top - .16f), new Vector2(.92f,top));
                var title = DLWObjectWindowUi.Label(surface.transform, "Title", SlumsStationTitle(target.stationId),
                    31f, new Vector2(.04f,.42f), new Vector2(.70f,.92f));
                title.fontStyle = FontStyles.Bold;
                title.alignment = TextAlignmentOptions.MidlineLeft;
                string state = target.completed ? GameLocalization.Text("dlw.slums.asya_field_repair.completed") :
                    asyaFieldRepair.phase == "repairing" && asyaFieldRepair.repairTargetId == target.stationId
                        ? GameLocalization.Format("dlw.slums.asya_field_repair.repairing", AsyaFieldRepairSeconds)
                        : GameLocalization.Text("dlw.slums.asya_field_repair.pending");
                var status = DLWObjectWindowUi.Label(surface.transform, "Status", state, 25f,
                    new Vector2(.04f,.08f), new Vector2(.70f,.43f));
                status.alignment = TextAlignmentOptions.MidlineLeft;
                status.color = target.completed ? new Color(.44f,.90f,.57f) : new Color(.72f,.82f,.89f);
                if (!target.completed)
                {
                    Button route = DLWObjectWindowUi.Button(surface.transform, "Route",
                        GameLocalization.Text("dlw.slums.work.route"), () => RouteToAsyaFieldRepairTarget(target.stationId),
                        new Vector2(.73f,.18f), new Vector2(.97f,.82f));
                    DLWPhoneHudStyle.StationButton(route);
                }
            }
        }

        private void RouteToAsyaFieldRepairTarget(string stationId)
        {
            bool leaveStation = asyaFieldRepairEmbedded;
            asyaFieldRepairClose?.Invoke();
            if (leaveStation) LeaveDialogue();
            NavigateToSlumsWorkTarget(stationId);
        }

        private string AsyaFieldRepairSummary()
        {
            if (asyaFieldRepair.phase == "available")
                return GameLocalization.Text("dlw.slums.asya_field_repair.offer") + "\n" +
                    GameLocalization.Text("dlw.slums.asya_field_repair.reward");
            if (asyaFieldRepair.phase is "reported" or "cancelled")
                return asyaFieldRepair.cooldownRemainingSeconds > 0
                    ? GameLocalization.Format("dlw.slums.asya_field_repair.cooldown", asyaFieldRepair.cooldownRemainingSeconds / 60 + 1)
                    : GameLocalization.Text("dlw.slums.asya_field_repair.offer");
            int complete = Array.FindAll(asyaFieldRepair.targets ?? Array.Empty<AsyaFieldRepairTarget>(),
                target => target != null && target.completed).Length;
            return GameLocalization.Format("dlw.slums.asya_field_repair.progress", complete, 3, asyaFieldRepair.kitsRemaining) +
                "\n" + AsyaFieldRepairRewardLine(asyaFieldRepair.reward);
        }

        private static string AsyaFieldRepairRewardLine(AsyaFieldRepairReward reward) => reward == null ? "" :
            GameLocalization.Format("dlw.slums.asya_field_repair.reward_format", reward.solars,
                reward.reputation.ToString("+0;-0;0"),
                reward.mechanicsPractice.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));

        private void ShowAsyaFieldRepairReward()
        {
            if (asyaFieldRepairWindow != null && asyaFieldRepair?.phase == "reward")
                RenderAsyaFieldRepairWindow();
        }

        private void RenderAsyaFieldRepairReward(RectTransform body)
        {
            AsyaFieldRepairPendingReward pending = asyaFieldRepair?.pendingReward;
            if (body == null || pending?.@base == null || pending.ad == null) return;
            string pendingAdTicket = null;
            var completion = DLWObjectWindowUi.Label(body, "Completion",
                GameLocalization.Text("dlw.slums.work.completed"), 38f,
                new Vector2(.08f,.84f), new Vector2(.92f,.97f));
            completion.alignment = TextAlignmentOptions.Center;
            Button claim = null, ad = null;
            TMP_Text notice = body.Find("Notice")?.GetComponent<TMP_Text>() ??
                DLWObjectWindowUi.Label(body, "Notice", "", 25f,
                new Vector2(.10f,.02f), new Vector2(.90f,.085f));
            notice.alignment = TextAlignmentOptions.Center;
            RectTransform ordinary = RewardBlock("StandardReward", .45f, .75f);
            RewardRow(ordinary, pending.@base);
            claim = CompactWorkButton(ordinary, "Claim", GameLocalization.Text("dlw.slums.work.claim"),
                () => StartCoroutine(Claim(null)), .5f, .09f, .48f, .36f, fontSize: 38f, minimumWidth: 310f);
            RectTransform bonus = RewardBlock("AdReward", .10f, .40f);
            RewardRow(bonus, pending.ad);
            ad = CompactWorkButton(bonus, "ClaimAd", GameLocalization.Text("dlw.slums.work.watch_ad"),
                () => StartCoroutine(ClaimBonus()), .5f, .09f, .48f, .37f, fontSize: 38f, minimumWidth: 560f);
            AddRewardedVideoButtonIcon(ad);
            ad.interactable = MonetizationService.Ensure().CanShowSemWorkRewardedAd();
            StartCoroutine(RefreshAdReadiness());

            RectTransform RewardBlock(string name, float bottom, float top)
            {
                var surface = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                surface.transform.SetParent(body, false);
                DLWMarketUi.SetAnchors(surface.rectTransform, new Vector2(.12f,bottom), new Vector2(.88f,top));
                DLWPhoneHudStyle.GlassPanel(surface, 22f);
                return surface.rectTransform;
            }

            void RewardRow(RectTransform block, AsyaFieldRepairReward reward)
            {
                var row = new GameObject("Payout", typeof(RectTransform)).GetComponent<RectTransform>();
                row.SetParent(block, false);
                DLWMarketUi.SetAnchors(row, new Vector2(0f,.51f), new Vector2(1f,.97f));
                AddRewardValueRow(row, "Solars", .14f, .38f, global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath),
                    reward.solars.ToString(), new Color(1f,.78f,.3f));
                AddRewardValueRow(row, "Reputation", .38f, .62f, global::DownloadedResources.Load<Sprite>(SlumsReputationIconPath),
                    reward.reputation.ToString("+0;-0;0"), new Color(.44f,.90f,.55f));
                AddRewardValueRow(row, "Mechanics", .62f, .86f, global::DownloadedResources.Load<Sprite>("DynastyLegacy/SkillIcons/mechanics"),
                    "+" + reward.mechanicsPractice.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                    new Color(.58f,.88f,1f));
            }

            IEnumerator RefreshAdReadiness()
            {
                while (body != null && body.gameObject.activeInHierarchy && ad != null)
                {
                    ad.interactable = claim.interactable && (pendingAdTicket != null ||
                        MonetizationService.Ensure().CanShowSemWorkRewardedAd());
                    yield return new WaitForSecondsRealtime(1f);
                }
            }

            IEnumerator Claim(string ticket)
            {
                claim.interactable = false;
                ad.interactable = false;
                notice.text = GameLocalization.Text("dlw.home.activity.loading");
                AsyaFieldRepairResponse claimed = null;
                yield return MutateAsyaFieldRepair("claim", null, null, ticket, response => claimed = response);
                if (body == null || !body.gameObject.activeInHierarchy) yield break;
                if (claimed?.success == true)
                {
                    pendingAdTicket = null;
                    yield break;
                }
                notice.text = AsyaFieldRepairError(claimed?.error, claimed?.unknownOutcome == true);
                claim.interactable = true;
                ad.interactable = pendingAdTicket != null || MonetizationService.Ensure().CanShowSemWorkRewardedAd();
            }

            IEnumerator ClaimBonus()
            {
                if (!string.IsNullOrEmpty(pendingAdTicket))
                {
                    yield return Claim(pendingAdTicket);
                    yield break;
                }
                claim.interactable = false;
                ad.interactable = false;
                notice.text = GameLocalization.Text("dlw.home.activity.loading");
                AsyaFieldRepairResponse prepared = null;
                yield return MutateAsyaFieldRepair("ad-prepare", null, null, null, response => prepared = response);
                if (body == null || !body.gameObject.activeInHierarchy) yield break;
                string ticket = prepared?.adTicket;
                if (prepared?.success != true || string.IsNullOrEmpty(ticket))
                {
                    notice.text = GameLocalization.Text("dlw.slums.work.ad_unavailable");
                    claim.interactable = true;
                    ad.interactable = MonetizationService.Ensure().CanShowSemWorkRewardedAd();
                    yield break;
                }
                // A prior viewing may have been verified after its window closed.
                // Claiming first lets the server settle that same ticket without
                // asking the player to watch a second advertisement.
                AsyaFieldRepairResponse alreadyVerified = null;
                yield return MutateAsyaFieldRepair("claim", null, null, ticket,
                    response => alreadyVerified = response);
                if (body == null || !body.gameObject.activeInHierarchy || alreadyVerified?.success == true)
                    yield break;
                if (alreadyVerified?.error != "ad-verification-pending" ||
                    !MonetizationService.Ensure().CanShowSemWorkRewardedAd())
                {
                    notice.text = AsyaFieldRepairError(alreadyVerified?.error,
                        alreadyVerified?.unknownOutcome == true);
                    claim.interactable = true;
                    ad.interactable = MonetizationService.Ensure().CanShowSemWorkRewardedAd();
                    yield break;
                }
                RewardedAdResult? result = null;
                MonetizationService.Ensure().ShowSemWorkRewardedAd(ticket, value => result = value);
                yield return new WaitUntil(() => result.HasValue || body == null);
                if (body == null || result?.IsCompleted != true)
                {
                    if (body != null)
                    {
                        notice.text = GameLocalization.Text("dlw.slums.work.ad_unavailable");
                        claim.interactable = true;
                        ad.interactable = MonetizationService.Ensure().CanShowSemWorkRewardedAd();
                    }
                    yield break;
                }
                pendingAdTicket = ticket;
                yield return Claim(ticket);
            }
        }

        private static string AsyaFieldRepairError(string error, bool unknown) => unknown
            ? GameLocalization.Text("dlw.slums.asya_field_repair.unknown")
            : GameLocalization.Text(error switch
            {
                "asya-field-repair-mechanics-required" => "dlw.slums.asya_field_repair.mechanics_required",
                "asya-field-repair-station-required" => "dlw.slums.asya_field_repair.station_required",
                "asya-field-repair-cooldown" => "dlw.slums.asya_field_repair.cooldown_active",
                "ad-verification-pending" => "dlw.slums.work.ad_pending",
                "character-busy" or "asya-field-repair-other-work-active" or "asya-collector-quest-locked" =>
                    "dlw.slums.asya_field_repair.busy",
                _ => "dlw.slums.quest.retry"
            });
    }
}
