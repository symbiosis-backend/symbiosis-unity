using System;
using System.Collections;
using System.Text;
using MahjongGame.Monetization;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Server owns all quest, inventory, reputation and detention decisions. This component
    // only exposes the currently valid action near the relevant world object.
    [DisallowMultipleComponent]
    internal sealed class DLWSpyContracts : MonoBehaviour
    {
        internal const string WorkIconKey = "spy-work";
        internal const string GuildStationId = "SpyGuildStation";
        private const string Path = "/dynasty/spy-contracts";
        private const string Slums = "DLW_ShadowsQuarter";
        private const string Residential = "DLW_ResidentialDistrict";
        private const string Academies = "DLW_Academies";
        private const string Gate = "DLW_Gate";
        private const string Guard = "DLW_GateGuard";
        private const string Prison = "DLW_Prison";
        private const float Range = 940f;
        private const string IntroRiftSpritePath = "DynastyLegacy/dlw_antnest_spatial_rift_v1";
        private const string IrinaPortraitPath = "DynastyLegacy/UI/Avatars/dlw_imperial_pilot_female_v2";
        private const float IntroRiftSize = 220f;

        [Serializable] private sealed class Request { public string token, characterId, action, job, instanceId, recipientId, locationId; public bool introTransit, introInspection, introHandoffScene, manualCourierTransit, claimIntroReward; }
        [Serializable] private sealed class State
        {
            public bool success, releaseReady, thievesUnlocked, story, introTransit, introInspection; public string error, phase, job, instanceId, recipientId, outcome, permitLocation, forcedLocation;
            public long inspectionEndsAt;
            public bool introBonusPaid;
            public bool introRewardPending, introAdVerified;
            public bool handoffDeparturePending;
            public bool scanStoryUnlocked, scanStoryCompleted;
            public bool courierDailyBonusAvailable;
            public bool intelligenceUnlocked;
            public bool courierBonusPaid;
            public string courierRewardReceipt, courierBonusTicket;
            public int courierRewardSolars, courierAdSolars, courierAdReputation;
            public float courierAdPractice;
            public int courierDurationSeconds, courierLatePenalty;
            public long courierDeadlineUnix, courierReadyAtUnix, serverUnix;
            public string introBonusTicket;
            public int introRewardSolars, introAdBonusSolars, introAdBonusReputation;
            public int reputation, sectorReputation, introRequiredSectorReputation; public long untilUnix;
        }

        private RectTransform world, safe, anchor, panel, transferWindow;
        private RectTransform interceptShip, prisonTransport;
        private static DLWSpyContracts active;
        private DLWPlayerCapsuleController capsule;
        private State state;
        private bool reading, installedAction;
        private bool inspectingArrival;
        private bool playingHandoffDeparture;
        private string residencySession;
        private bool hasResidentialStationAccess;
        private float nextResidencyRead;

        [Serializable] private sealed class ResidencyStatus
        {
            public bool success;
            public string status;
        }
        private bool showCourierReward, watchingCourierAd;
        private float courierVerificationUntil;
        private string courierAdStatus;
        private Button courierRewardButton, courierAdButton, courierContinueButton;

        private static string CourierDismissKey(string receipt) =>
            "dlw.spy.courier.reward.closed." + DLWOnlineCharacterRosterService.ActiveCharacterId + "." + receipt;

        private static bool CourierRewardDismissed(State reward) => !string.IsNullOrEmpty(reward?.courierRewardReceipt) &&
            PlayerPrefs.GetInt(CourierDismissKey(reward.courierRewardReceipt),0) == 1;

        private void DismissCourierReward()
        {
            if (watchingCourierAd || reading || (state?.courierBonusPaid != true &&
                Time.unscaledTime < courierVerificationUntil)) return;
            if (!string.IsNullOrEmpty(state?.courierRewardReceipt))
            {
                PlayerPrefs.SetInt(CourierDismissKey(state.courierRewardReceipt),1);
                PlayerPrefs.Save();
            }
            showCourierReward = false;
            RefreshPanel();
        }
        private RectTransform courierPayout;
        private TMP_Text courierPayoutStatus;
        private readonly TMP_Text[] courierPayoutValues = new TMP_Text[6];
        private float nextPoll;
        private static State cached;
        private static double serverClockOffset;
        private static string cachedCharacter;
        private static int introRouteSerial;
        private static string introRouteCharacter;
        internal static void InvalidateQuestCache()
        { cached=null;cachedCharacter=null;introRouteSerial=0;introRouteCharacter=null; }
        private static State Current => cachedCharacter == DLWOnlineCharacterRosterService.ActiveCharacterId ? cached : null;
        internal static bool ThievesUnlocked => Current?.thievesUnlocked == true;
        internal static int? GuildReputation => Current?.reputation;
        internal static bool UsesImperialQuestCapsule => IntroActive || CourierWorkActive;
        internal static bool IntroDeparturePending => Current?.introTransit == true &&
            Current.phase == "courier_ready" && string.IsNullOrEmpty(Current.permitLocation);
        internal static bool IntroActive => Current?.story == true && Current.job == "courier_delivery" &&
            !IntroCompleted && Current.phase != "idle";
        internal static bool CourierWorkActive => Current != null && !Current.story &&
            (Current.job == "courier_delivery" || Current.job == "courier_pickup") && Current.phase != "idle";
        internal static bool CourierTurnInAtLev => CourierWorkActive && !CourierDeadlinePassed &&
            (Current.phase == "report" || Current.phase == "courier_contact" && Current.recipientId == "lev");
        internal static bool CourierNavigationActive => IntroActive || CourierWorkActive;
        internal static string CourierWorkTitle => GameLocalization.Text("dlw.spy.work.courier_run");
        internal static bool ScanQuestActive => Current?.story == true && Current.job == "scan" && Current.phase != "idle";
        internal static bool ScanQuestAvailable => IntroCompleted && Current.phase == "idle" && !Current.scanStoryCompleted &&
            (Current.scanStoryUnlocked || Current.reputation < 20);
        internal static bool ScanQuestAtLev => ScanQuestAvailable || ScanQuestActive;
        internal static bool ScanReportReady => ScanQuestActive && Current.phase == "report";
        internal static bool ScanTrainingReady => ScanQuestActive && Current.phase == "scan_training";
        internal static IEnumerator DoScanQuestAction()
        {
            var runtime = active;
            if (runtime == null) yield break;
            while (runtime != null && runtime.reading) yield return null;
            if (runtime == null) yield break;
            if (ScanQuestAvailable) yield return runtime.Send("accept", "scan");
            else if (ScanTrainingReady) yield return runtime.Send("train", null);
            else if (ScanReportReady) yield return runtime.Send("report", null);
        }
        internal static string CourierObjective => IntroActive ? IntroObjective :
            !CourierWorkActive ? "" : GameLocalization.Text(Current.phase == "report" ? "dlw.spy.objective.report" :
                Current.recipientId == "lev" ? "dlw.spy.objective.return_case" :
                Current.phase == "courier_pickup" ? "dlw.spy.objective.collect" :
                Current.phase == "courier_contact" ? "dlw.spy.objective.handover" : "dlw.spy.objective.regular_contact") + CourierTimer(Current);
        internal static bool IntroCompleted => Current != null && (Current.scanStoryUnlocked || Current.intelligenceUnlocked || Current.reputation >= 10);
        private static string CourierTimer(State run)
        {
            if (run.courierDeadlineUnix <= 0) return "";
            return "\n" + GameLocalization.Format("dlw.spy.courier.time_left", FormatCountdown(SecondsUntil(run.courierDeadlineUnix)));
        }
        private static int SecondsUntil(long timestamp) =>
            Mathf.Max(0, Mathf.CeilToInt((float)(timestamp - serverClockOffset - Time.realtimeSinceStartupAsDouble)));
        private static int CourierCooldownSeconds => SecondsUntil(Current?.courierReadyAtUnix ?? 0);
        private static string FormatCountdown(int seconds) => $"{seconds / 60}:{seconds % 60:00}";
        internal static bool IntroBonusPaid => Current?.introBonusPaid == true;
        internal static bool IntroRewardPending => Current?.introRewardPending == true;
        internal static bool IntroAdVerified => Current?.introAdVerified == true;
        internal static bool IntroRewardAvailable => IntroCompleted && IntroRewardPending;
        internal static int IntroRewardSolars => Current?.introRewardSolars > 0 ? Current.introRewardSolars : 100;
        internal static int IntroAdBonusSolars => Current?.introAdBonusSolars ?? 0;
        internal static int IntroAdBonusReputation => Current?.introAdBonusReputation ?? 0;

        internal static IEnumerator PrepareIntroBonus(Action<string> completed)
        {
            var runtime = active;
            if (runtime == null) { completed(null); yield break; }
            while (runtime != null && runtime.reading) yield return null;
            if (runtime == null || !IntroRewardAvailable || IntroAdVerified) { completed(null); yield break; }
            yield return runtime.Send("prepare_intro_bonus", null);
            completed(Current?.success == true ? Current.introBonusTicket : null);
        }

        internal static IEnumerator ClaimIntroReward()
        {
            var runtime = active;
            while (runtime != null && runtime.reading) yield return null;
            if (runtime != null && IntroRewardPending) yield return runtime.Send("claim_intro_reward", null);
        }
        internal static bool SupportsIntroHud(string scene) => scene == Slums || scene == Residential || scene == Gate || scene == Guard;
        internal static string IntroObjective
        {
            get
            {
                if (!IntroActive) return "";
                string key = Current.handoffDeparturePending ? "leave" : Current.phase == "report" ? "report" :
                    IntroDeparturePending ? "departure" :
                    Current.forcedLocation == "12" || active?.inspectingArrival == true ? "inspection" :
                    Current.phase == "courier_contact" ? "handover" : "contact";
                return GameLocalization.Text("dlw.spy.objective." + key);
            }
        }

        private static string CourierDestination => Current?.phase == "report" || Current?.recipientId == "lev" ||
            IntroDeparturePending ? Slums : Residential;
        internal static bool CanNavigateIntro => CourierNavigationActive && Current.forcedLocation != "12" &&
            !Current.handoffDeparturePending && active?.inspectingArrival != true && active?.capsule != null;

        internal static bool NavigateIntro()
        {
            if (!CanNavigateIntro || active.capsule.IsMovementLocked || DLWOnlineWorldRuntime.IsObservingContract) return false;
            string scene = active.gameObject.scene.name;
            if (scene == CourierDestination)
            {
                RectTransform target = active.ResolveAnchor() ?? active.anchor;
                if (target == null || !target.gameObject.activeInHierarchy) return false;
                return active.capsule.NavigateTo(target, active.ActionTitle(), 600f);
            }
            string entry = PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey, "");
            var destination = Array.Find(DynastyOrbitCatalog.Nodes, node => node.SceneName == CourierDestination);
            if (!DLWGlobalNavigationService.BeginRoute(scene,
                    DLWOrbitalRouteCatalog.ResolveCurrentEntryNode(scene, entry), destination, out _, out _)) return false;
            introRouteSerial = DLWGlobalNavigationService.ActiveRouteSerial;
            introRouteCharacter = DLWOnlineCharacterRosterService.ActiveCharacterId;
            return true;
        }

        internal static bool TryDepartIntro(DLWStationEntryRuntime dock)
        {
            if (active == null || !IntroDeparturePending || dock == null || !dock.Docked) return false;
            var runtime = active;
            return dock.Exit(() => { if (runtime != null) runtime.StartCoroutine(runtime.FlyThroughIntroRift()); },
                minimumDuration: 2.4f);
        }
        // Temporarily remove Murky Business from new quest offers during redesign.
        internal static bool IntroQuestOfferEnabled => false;
        internal static bool HasIntroQuest => Current != null && !IntroCompleted &&
            (IntroQuestOfferEnabled || Current.phase != "idle");
        internal static string IntroRequirement => string.Format(GameLocalization.Text("dlw.spy.station.intro_requirement"),
            Current?.sectorReputation.ToString() ?? "—", Current?.introRequiredSectorReputation > 0 ? Current.introRequiredSectorReputation : 30);
        internal static string IntroQuestMarker(string station)
        {
            if (station != "SpyGuildStation" || Current == null || IntroCompleted) return "";
            if (Current.phase != "idle") return "?";
            if (!IntroQuestOfferEnabled) return "";
            return DLWMissingChildQuest.FamilyDone && Current.introRequiredSectorReputation > 0 &&
                Current.sectorReputation >= Current.introRequiredSectorReputation ? "!" : "";
        }

        internal static bool IntroReportReady => Current?.phase == "report" && !IntroCompleted;
        internal static string GuildQuestMarker => IntroQuestMarker(GuildStationId) is { Length: > 0 } introMarker
            ? introMarker : ScanQuestAvailable ? "!" : ScanTrainingReady || ScanReportReady || IntroRewardPending ? "?" : "";

        internal static IEnumerator DoIntroQuestAction()
        {
            var runtime = active;
            if (runtime == null) yield break;
            while (runtime != null && runtime.reading) yield return null;
            if (runtime == null) yield break;
            if (IntroReportReady) yield return runtime.Send("report", null);
            else if (IntroQuestMarker("SpyGuildStation") == "!")
                yield return runtime.Send("accept", "courier_delivery");
        }
        internal static bool HasPermit(string destination) => Current != null && !CourierDeadlinePassed &&
            ((Current.permitLocation == "12" && destination == Residential) ||
            (Current.permitLocation == "8" && destination == Academies));
        internal static bool HasCourierGateAccess => CourierWorkActive && HasPermit(Residential);
        private static bool CourierDeadlinePassed => Current?.courierDeadlineUnix > 0 &&
            Time.realtimeSinceStartupAsDouble + serverClockOffset >= Current.courierDeadlineUnix;
        internal static bool BlocksTravel(string from, string to) =>
            Current?.phase is "prison" or "intercept" ||
            (from == Residential && to != Gate && to != Residential &&
                (Current?.permitLocation == "12" || BlocksStationInteraction()));
        private TMP_Text body;
        private Button primary, thieves;
        private RectTransform courierDetails;
        private RectTransform courierOffer;
        private TMP_Text guildReputation, courierOfferTitle, courierOfferStatus;
        private Image courierWorkEye;
        private TMP_Text courierViewLabel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            InstallForScene(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => InstallForScene(scene);

        private static void InstallForScene(Scene scene)
        {
            if (scene.name != Slums && scene.name != Residential && scene.name != Academies && scene.name != Prison && scene.name != Gate && scene.name != Guard) return;
            if (FindAnyObjectByType<DLWSpyContracts>(FindObjectsInactive.Include) != null) return;
            var host = new GameObject("DLWSpyContracts");
            SceneManager.MoveGameObjectToScene(host, scene);
            host.AddComponent<DLWSpyContracts>();
        }

        private IEnumerator Start()
        {
            // Sector runtime builders create their world objects during the first frame.
            yield return null;
            safe = FindNamed("SafeArea");
            world = FindNamed("WorldObjects");
            capsule = world != null ? world.GetComponentInChildren<DLWPlayerCapsuleController>(true) : null;
            if (safe == null || world == null || capsule == null) { enabled = false; yield break; }
            active = this;
            anchor = ResolveAnchor();
            if (anchor == null && gameObject.scene.name != Gate && gameObject.scene.name != Guard) anchor = CreateQuestAnchor();
            if (anchor != null && (gameObject.scene.name == Residential || gameObject.scene.name == Academies || gameObject.scene.name == Prison)) anchor.gameObject.SetActive(false);
            if (gameObject.scene.name == Residential && Current?.forcedLocation == "12" && Current.introInspection)
            {
                state = Current;
                BeginArrivalInspection();
            }
            if (gameObject.scene.name == Residential)
                RequestResidentialAccess();
            StartCoroutine(Send("status", null));
        }

        private RectTransform FindNamed(string name)
        {
            foreach (var rect in FindObjectsByType<RectTransform>(FindObjectsInactive.Include))
                if (rect.name == name && rect.gameObject.scene == gameObject.scene) return rect;
            return null;
        }

        private RectTransform ResolveAnchor()
        {
            string scene = gameObject.scene.name;
            string name = scene == Slums && state?.phase == "thieves_intro" ? "ThievesGuildStation" :
                scene == Slums ? "SpyGuildStation" : scene == Residential ? "SpyInspectorMerka" :
                scene == Academies ? "SpyScanTarget" : "SpyPrisonCell";
            var found = Array.Find(world.GetComponentsInChildren<RectTransform>(true), value => value.name == name);
            return found;
        }

        private RectTransform CreateQuestAnchor()
        {
            string scene = gameObject.scene.name;
            var image = new GameObject(scene == Residential ? "SpyInspectorMerka" : scene == Academies ? "SpyScanTarget" : "SpyPrisonCell",
                typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(world, false);
            image.color = scene == Academies ? new Color(.32f,.8f,1f,.72f) : new Color(.9f,.75f,.3f,.82f);
            image.raycastTarget = false;
            image.rectTransform.sizeDelta = scene == Prison ? new Vector2(740f, 420f) : new Vector2(300f, 210f);
            image.rectTransform.anchoredPosition = scene == Residential ? new Vector2(2200f, -900f) :
                scene == Academies ? new Vector2(-6000f, -1700f) : Vector2.zero;
            if (scene == Residential)
            {
                image.sprite = global::DownloadedResources.Load<Sprite>(DLWMerkaV11Visual.RestResource);
                image.color = Color.white;
                DLWMerkaV11Visual.TryCreate(image.rectTransform, image);
                image.preserveAspect = true;
            }
            DLWNavigationTarget.Attach(image.rectTransform, scene == Residential ? "КАТЕР «МЕРКА»" :
                scene == Academies ? "ИЗМЕРИТЕЛЬНЫЙ БЛОК" : "ТЮРЕМНАЯ КАМЕРА", Range);
            var label = DLWObjectWindowUi.Label(image.transform, "Label", scene == Residential ? "КАТЕР «МЕРКА» · ИНСПЕКТОР ИРИНА ВЕЙЛ" :
                scene == Academies ? "ИЗМЕРИТЕЛЬНЫЙ БЛОК · НАУЧНЫЙ ЦЕНТР" : "ТЮРЕМНАЯ КАМЕРА · ПРОВЕРКА МАТЕРИАЛОВ", 18,
                new Vector2(-.8f,-.7f), new Vector2(1.8f,-.35f));
            label.alignment = TextAlignmentOptions.Center;
            return image.rectTransform;
        }

        private void Update()
        {
            if (capsule == null) return;
            if (gameObject.scene.name == Residential && Time.unscaledTime >= nextResidencyRead &&
                residencySession != ProfileService.GetCurrentSessionToken())
                RequestResidentialAccess();
            if (introRouteSerial != 0 && introRouteCharacter == DLWOnlineCharacterRosterService.ActiveCharacterId &&
                introRouteSerial == DLWGlobalNavigationService.CompletedRouteSerial &&
                gameObject.scene.name == CourierDestination && NavigateIntro())
                introRouteSerial = 0;
            if (!reading && Time.unscaledTime >= nextPoll)
            {
                nextPoll = Time.unscaledTime + 1f;
                StartCoroutine(Send("status", null));
            }
            if (anchor == null || state == null) return;
            if (gameObject.scene.name == Slums)
            {
                var destination = ResolveAnchor();
                if (destination != null) anchor = destination;
            }
            else if (!playingHandoffDeparture)
            {
                if (gameObject.scene.name == Residential && anchor.name == "SpyInspectorMerka")
                    anchor.anchoredPosition = state.introTransit ? new Vector2(-1800f,-900f) : new Vector2(2200f,-900f);
                anchor.gameObject.SetActive(CanInteract());
            }
            if (Vector2.Distance(capsule.CurrentPosition, anchor.anchoredPosition) <= Range && !installedAction)
                InstallAction();
            if (state.phase == "intercept" || state.phase == "prison") capsule.HoldPosition();
            if (gameObject.scene.name == Academies && state.phase == "intercept") AnimateIntercept();
            if (state.phase == "prison" && state.releaseReady && (panel == null || !panel.gameObject.activeSelf)) Open();
        }

        private void AnimateIntercept()
        {
            float remaining = Mathf.Max(0f, (float)(state.untilUnix - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000d));
            Vector2 target = capsule.CurrentPosition;
            if (interceptShip == null)
            {
                interceptShip = CreateEscortShip("ЗАВЕТ · ПЕРЕХВАТ", new Color(.9f,.93f,1f));
                interceptShip.anchoredPosition = target + new Vector2(1100f, 700f);
            }
            interceptShip.anchoredPosition = Vector2.MoveTowards(interceptShip.anchoredPosition,
                target + new Vector2(230f, 120f), 620f * Time.unscaledDeltaTime);
            if (remaining > 2f || prisonTransport != null) return;
            prisonTransport = CreateEscortShip("ТЮРЕМНЫЙ ТРАНСПОРТ", new Color(.77f,.64f,1f));
            prisonTransport.anchoredPosition = target + new Vector2(-220f, 0f);
        }

        private RectTransform CreateEscortShip(string title, Color tint, bool outerPatrol = false)
        {
            var image = new GameObject(outerPatrol ? "SpyCinematicPatrolShip" : title, typeof(RectTransform), typeof(Image))
                .GetComponent<Image>();
            image.transform.SetParent(world, false);
            image.rectTransform.sizeDelta = new Vector2(260f, 180f) * (outerPatrol ? 1.2f : 1f);
            image.sprite = global::DownloadedResources.Load<Sprite>(outerPatrol ? "DynastyLegacy/dlw_imperial_patrol_ship_v1" :
                DLWMerkaV11Visual.RestResource);
            image.preserveAspect = true;
            image.color = tint;
            image.raycastTarget = false;
            if (outerPatrol)
            {
                DLWImperialPatrolV27Visual visual = DLWImperialPatrolV27Visual.TryCreate(image.rectTransform, image);
                if (visual != null)
                {
                    visual.SetTint(tint);
                    visual.SetSpeed(0f);
                }
            }
            if (!outerPatrol)
                DLWMerkaV11Visual.TryCreate(image.rectTransform, image);
            if (!outerPatrol)
                DLWObjectWindowUi.Label(image.transform, "Callsign", title, 18,
                    new Vector2(-.7f,-.32f), new Vector2(1.7f,-.03f));
            return image.rectTransform;
        }

        private void BeginArrivalInspection()
        {
            if (inspectingArrival || capsule == null) return;
            inspectingArrival = true;
            capsule.SetInitialSpawnPosition(new Vector2(-1100f,-2500f));
            StartCoroutine(ArrivalInspection());
        }

        private IEnumerator PlayCourierHandoffDeparture(string character, string token)
        {
            try
            {
                CloseQuestTransfer();
                Close();
                DLWWorldInteractionSelection.Clear();
                if (anchor != null)
                {
                    anchor.gameObject.SetActive(true);
                    Vector2 start = anchor.anchoredPosition;
                    Vector2 bounds = DLWOrbitalSceneLayout.ResolveWorldHalfSize(world);
                    float side = start.x >= 0f ? 1f : -1f;
                    Vector2 end = new Vector2(side * (bounds.x + anchor.sizeDelta.x), start.y + 500f);
                    anchor.localRotation = PatrolHeading(end - start);
                    const float duration = 3.2f;
                    for (float elapsed = 0f; elapsed < duration && anchor != null;
                        elapsed += Mathf.Min(Time.unscaledDeltaTime, .05f))
                    {
                        float time = elapsed / duration;
                        anchor.anchoredPosition = Vector2.LerpUnclamped(start, end, time * time);
                        yield return null;
                    }
                    if (anchor != null)
                    {
                        anchor.anchoredPosition = end;
                        anchor.gameObject.SetActive(false);
                    }
                }

                if (character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                    token != ProfileService.GetCurrentSessionToken() || DLWOnlineWorldRuntime.IsObservingContract) yield break;
                string entry = PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey, "");
                var exit = Array.Find(DynastyOrbitCatalog.Nodes, node => node.LocationId == "15");
                if (!DLWGlobalNavigationService.BeginRoute(Residential,
                        DLWOrbitalRouteCatalog.ResolveCurrentEntryNode(Residential, entry), exit, out _, out string error))
                    Debug.LogWarning("[SpyContracts] Could not route courier out of sector 12: " + error);
            }
            finally
            {
                playingHandoffDeparture = false;
            }
        }

        private IEnumerator PlayIntroHandoffDeparture()
        {
            capsule.SetMovementLocked(true);
            using var transitLock = DLWControlSuspension.Acquire(world.GetComponent<DLWOrbitalTransitSystem>());
            var camera = world.GetComponent<DLWOrbitalZoomController>();
            RectTransform result = null;
            var blocker = new GameObject("SpyHandoffInputBlock", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            blocker.transform.SetParent(safe, false);
            DLWMarketUi.SetAnchors(blocker.rectTransform, Vector2.zero, Vector2.one);
            blocker.color = Color.clear;
            try
            {
                DLWWorldInteractionSelection.Clear();
                if (anchor != null)
                {
                    anchor.gameObject.SetActive(true);
                    Vector2 start = anchor.anchoredPosition = new Vector2(-1800f,-900f);
                    Vector2 end = start + new Vector2(-1400f,850f);
                    anchor.localRotation = PatrolHeading(end - start);
                    for (float elapsed = 0f; elapsed < 3f; elapsed += Mathf.Min(Time.unscaledDeltaTime,.05f))
                    {
                        anchor.anchoredPosition = Vector2.Lerp(start,end,Mathf.SmoothStep(0f,1f,elapsed / 3f));
                        if (camera != null) camera.QuestCameraFocus = anchor.anchoredPosition;
                        yield return null;
                    }
                    anchor.gameObject.SetActive(false);
                }
                if (camera != null) camera.QuestCameraFocus = null;
                result = DLWObjectWindowUi.Frame(safe, "SpyHandoffResult",
                    GameLocalization.Text("dlw.spy.handoff.title"), null);
                DLWObjectWindowUi.CenterStationTitle(result);
                var message = DLWObjectWindowUi.Label(result, "DepartureMessage", GameLocalization.Text("dlw.spy.handoff.message"),
                    54f, new Vector2(.09f,.33f), new Vector2(.91f,.82f));
                message.alignment = TextAlignmentOptions.Center;
                message.lineSpacing = 8f;
                bool confirmed = false;
                var button = DLWObjectWindowUi.Button(result, "Depart", GameLocalization.Text("dlw.spy.handoff.depart"),
                    () => confirmed = true, new Vector2(.33f,.12f), new Vector2(.67f,.25f));
                DLWPhoneHudStyle.StationButton(button);
                var departLabel = button.GetComponentInChildren<TMP_Text>(true);
                departLabel.enableAutoSizing = true;
                departLabel.fontSizeMin = 32f;
                departLabel.fontSizeMax = departLabel.fontSize = 46f;
                departLabel.fontStyle = FontStyles.Bold;
                departLabel.color = new Color(1f,.82f,.35f);
                while (state.handoffDeparturePending)
                {
                    yield return new WaitUntil(() => confirmed);
                    confirmed = false;
                    button.interactable = false;
                    while (reading) yield return null;
                    yield return Send("depart_handoff", null);
                    if (state.handoffDeparturePending)
                    {
                        message.text = GameLocalization.Text("dlw.slums.quest.retry");
                        button.interactable = true;
                    }
                }
            }
            finally
            {
                if (result != null) Destroy(result.gameObject);
                if (blocker != null) Destroy(blocker.gameObject);
                if (camera != null) camera.QuestCameraFocus = null;
                if (capsule != null) capsule.SetMovementLocked(false);
                playingHandoffDeparture = false;
            }
        }

        private IEnumerator ArrivalInspection()
        {
            capsule.SetMovementLocked(true);
            using var transitLock = DLWControlSuspension.Acquire(world.GetComponent<DLWOrbitalTransitSystem>());
            var camera = world.GetComponent<DLWOrbitalZoomController>();
            var blocker = new GameObject("SpyInspectionInputBlock", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            blocker.transform.SetParent(safe, false);
            DLWMarketUi.SetAnchors(blocker.rectTransform, Vector2.zero, Vector2.one);
            blocker.color = Color.clear;
            string title = GameLocalization.Text("dlw.spy.inspection.title");
            Vector2 playerPosition = capsule.CurrentPosition;
            RectTransform first = null, second = null;
            RectTransform dialoguePanel = null;
            try
            {
                yield return ExitArrivalRift(camera, playerPosition);
                first = CreateEscortShip(title, Color.white, outerPatrol: true);
                second = CreateEscortShip(title, Color.white, outerPatrol: true);
                float beyondScreen = Mathf.Max(1400f, world.rect.width * .65f + 260f);
                Vector2 firstStart = playerPosition + new Vector2(beyondScreen,440f);
                Vector2 secondStart = playerPosition + new Vector2(beyondScreen + 300f,740f);
                Vector2 firstStop = playerPosition + new Vector2(280f,190f);
                Vector2 secondStop = playerPosition + new Vector2(-250f,215f);
                first.anchoredPosition = firstStart;
                second.anchoredPosition = secondStart;
                first.localRotation = PatrolHeading(firstStop - firstStart);
                second.localRotation = PatrolHeading(secondStop - secondStart);
                if (camera != null) camera.QuestCameraFocus = playerPosition;
                yield return new WaitForSecondsRealtime(1.2f);
                yield return MovePatrol(firstStart, secondStart, firstStop, secondStop, 5f, entering: true);
                if (camera != null) camera.QuestCameraFocus = playerPosition + new Vector2(0f,120f);
                yield return new WaitForSecondsRealtime(1f);

                dialoguePanel = DLWObjectWindowUi.Frame(safe, "SpyPatrolInspection", title, null);
                var close = dialoguePanel.Find("Close");
                if (close != null) close.gameObject.SetActive(false);
                DLWObjectWindowUi.CenterStationTitle(dialoguePanel);
                DLWDialoguePortraitFrame.CreateImperialForPanel(dialoguePanel,
                    global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Avatars/dlw_imperial_pilot_male_v2"));
                var message = DLWObjectWindowUi.Label(dialoguePanel, "InspectionDialogue",
                    GameLocalization.Text("dlw.spy.inspection.request"), 40f, new Vector2(.34f,.43f), new Vector2(.94f,.82f));
                message.alignment = TextAlignmentOptions.Center;
                var pass = new GameObject("Sector12Pass", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                pass.transform.SetParent(dialoguePanel, false);
                DLWMarketUi.SetAnchors(pass.rectTransform, new Vector2(.51f,.21f), new Vector2(.77f,.46f));
                pass.sprite = DLWPersonalItemPresentation.ResolveSprite(DLWPersonalItemPresentation.SpyPassItemId, null);
                pass.preserveAspect = true;
                pass.raycastTarget = false;
                bool present = false;
                var button = DLWObjectWindowUi.Button(dialoguePanel, "PresentPass",
                    GameLocalization.Text("dlw.spy.inspection.present"), () => present = true,
                    new Vector2(.49f,.08f), new Vector2(.79f,.19f));
                DLWPhoneHudStyle.StationButton(button);
                var presentLabel = button.GetComponentInChildren<TMP_Text>(true);
                presentLabel.color = new Color(1f,.78f,.30f);
                presentLabel.fontStyle = FontStyles.Bold;
                presentLabel.fontSizeMax = 40f;
                presentLabel.fontSizeMin = 26f;
                presentLabel.fontSize = 40f;
                while (state.inspectionEndsAt == 0)
                {
                    yield return new WaitUntil(() => present);
                    button.interactable = false;
                    while (reading) yield return null;
                    yield return Send("inspect_intro", null);
                    if (state.inspectionEndsAt == 0)
                    {
                        message.text = GameLocalization.Text("dlw.slums.quest.retry");
                        present = false;
                        button.interactable = true;
                    }
                }
                button.gameObject.SetActive(false);
                message.text = GameLocalization.Text("dlw.spy.inspection.checking");
                var track = new GameObject("InspectionProgressTrack", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                track.transform.SetParent(dialoguePanel, false);
                DLWMarketUi.SetAnchors(track.rectTransform, new Vector2(.39f,.10f), new Vector2(.89f,.17f));
                DLWPhoneHudStyle.GlassPanel(track, 16f);
                track.raycastTarget = false;
                var fill = new GameObject("InspectionProgressFill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                fill.transform.SetParent(track.transform, false);
                fill.color = new Color(.12f,.57f,.67f);
                fill.raycastTarget = false;
                var percent = DLWObjectWindowUi.Label(track.transform, "ProgressPercent", "0%", 34f, Vector2.zero, Vector2.one);
                percent.alignment = TextAlignmentOptions.Center;
                percent.fontStyle = FontStyles.Bold;
                SetProgress(0f);
                while (state.forcedLocation == "12")
                {
                    long remaining = state.inspectionEndsAt - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    SetProgress(Mathf.Clamp01(1f - remaining / 5000f));
                    if (remaining > 0) { yield return null; continue; }
                    while (reading) yield return null;
                    yield return Send("ack", null);
                    if (state.forcedLocation == "12") yield return new WaitForSecondsRealtime(.5f);
                }
                SetProgress(1f);
                message.text = GameLocalization.Text("dlw.spy.inspection.cleared");
                yield return new WaitForSecondsRealtime(2f);
                dialoguePanel.gameObject.SetActive(false);
                yield return MovePatrol(firstStop, secondStop, playerPosition + new Vector2(1450f,650f),
                    playerPosition + new Vector2(950f,1100f), 2.5f);

                void SetProgress(float progress)
                {
                    DLWMarketUi.SetAnchors(fill.rectTransform, new Vector2(.012f,.13f),
                        new Vector2(Mathf.Lerp(.012f,.988f,progress),.87f));
                    percent.text = Mathf.FloorToInt(progress * 100f) + "%";
                }
            }
            finally
            {
                if (camera != null) camera.QuestCameraFocus = null;
                if (dialoguePanel != null) Destroy(dialoguePanel.gameObject);
                if (first != null) Destroy(first.gameObject);
                if (second != null) Destroy(second.gameObject);
                if (blocker != null) Destroy(blocker.gameObject);
                if (capsule != null) capsule.SetMovementLocked(false);
                inspectingArrival = false;
            }

            IEnumerator MovePatrol(Vector2 firstFrom, Vector2 secondFrom, Vector2 firstTo, Vector2 secondTo,
                float duration, bool entering = false)
            {
                DLWImperialPatrolV27Visual firstVisual = first != null
                    ? first.GetComponent<DLWImperialPatrolV27Visual>()
                    : null;
                DLWImperialPatrolV27Visual secondVisual = second != null
                    ? second.GetComponent<DLWImperialPatrolV27Visual>()
                    : null;
                Quaternion firstStartHeading = first.localRotation;
                Quaternion secondStartHeading = second.localRotation;
                Quaternion firstHeading = PatrolHeading(firstTo - firstFrom);
                Quaternion secondHeading = PatrolHeading(secondTo - secondFrom);
                if (!entering)
                {
                    for (float elapsed = 0f; elapsed < .65f; elapsed += Mathf.Min(Time.unscaledDeltaTime, .05f))
                    {
                        float turn = Mathf.SmoothStep(0f, 1f, elapsed / .65f);
                        first.localRotation = Quaternion.Slerp(firstStartHeading, firstHeading, turn);
                        second.localRotation = Quaternion.Slerp(secondStartHeading, secondHeading, turn);
                        firstVisual?.SetSpeed(0f);
                        secondVisual?.SetSpeed(0f);
                        yield return null;
                    }
                }
                first.localRotation = firstHeading;
                second.localRotation = secondHeading;
                for (float elapsed = 0f; elapsed < duration; elapsed += Mathf.Min(Time.unscaledDeltaTime, .05f))
                {
                    Vector2 firstPrevious = first.anchoredPosition;
                    Vector2 secondPrevious = second.anchoredPosition;
                    float progress = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                    first.anchoredPosition = Vector2.Lerp(firstFrom, firstTo, progress);
                    second.anchoredPosition = Vector2.Lerp(secondFrom, secondTo, progress);
                    float frameTime = Mathf.Max(.001f, Mathf.Min(Time.unscaledDeltaTime, .05f));
                    firstVisual?.SetSpeed((first.anchoredPosition - firstPrevious).magnitude / frameTime);
                    secondVisual?.SetSpeed((second.anchoredPosition - secondPrevious).magnitude / frameTime);
                    if (camera != null)
                    {
                        Vector2 formation = (first.anchoredPosition + second.anchoredPosition) * .5f;
                        float tracking = entering ? Mathf.SmoothStep(0f,.72f,Mathf.InverseLerp(.12f,.6f, elapsed / duration)) : 1f;
                        camera.QuestCameraFocus = Vector2.Lerp(playerPosition, formation, tracking);
                    }
                    yield return null;
                }
                first.anchoredPosition = firstTo;
                second.anchoredPosition = secondTo;
                firstVisual?.SetSpeed(0f);
                secondVisual?.SetSpeed(0f);
            }
        }

        private static Quaternion PatrolHeading(Vector2 direction) =>
            Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);

        private IEnumerator ExitArrivalRift(DLWOrbitalZoomController camera, Vector2 exitPosition)
        {
            var ship = (RectTransform)capsule.transform;
            if (!ship.TryGetComponent<CanvasGroup>(out var visibility))
                visibility = ship.gameObject.AddComponent<CanvasGroup>();
            float originalAlpha = visibility.alpha;
            Vector3 originalScale = ship.localScale;
            Vector2 portalPosition = exitPosition + new Vector2(-420f,0f);
            var rift = new GameObject("SpyCinematicArrivalRift", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            rift.transform.SetParent(world, false);
            rift.rectTransform.anchoredPosition = portalPosition;
            rift.rectTransform.sizeDelta = Vector2.one * IntroRiftSize;
            rift.sprite = global::DownloadedResources.Load<Sprite>(IntroRiftSpritePath);
            rift.preserveAspect = true;
            rift.raycastTarget = false;
            visibility.alpha = 0f;
            ship.anchoredPosition = portalPosition;
            capsule.SetVisualHeading(-90f);
            if (camera != null) camera.QuestCameraFocus = Vector2.Lerp(portalPosition, exitPosition, .38f);
            try
            {
                yield return ScaleRift(0f,1f,1.8f);
                yield return new WaitForSecondsRealtime(.6f);
                for (float elapsed = 0f; elapsed < 2.4f; elapsed += Mathf.Min(Time.unscaledDeltaTime,.05f))
                {
                    float progress = Mathf.SmoothStep(0f,1f,elapsed / 2.4f);
                    ship.anchoredPosition = Vector2.Lerp(portalPosition, exitPosition, progress);
                    ship.localScale = originalScale * Mathf.Lerp(.65f,1f,progress);
                    visibility.alpha = originalAlpha * Mathf.InverseLerp(0f,.38f,progress);
                    yield return null;
                }
                capsule.SetInitialSpawnPosition(exitPosition);
                yield return ScaleRift(1f,0f,1.5f);
            }
            finally
            {
                if (ship != null) ship.localScale = originalScale;
                if (visibility != null) visibility.alpha = originalAlpha;
                if (rift != null) Destroy(rift.gameObject);
            }

            IEnumerator ScaleRift(float from, float to, float duration)
            {
                for (float elapsed = 0f; elapsed < duration; elapsed += Mathf.Min(Time.unscaledDeltaTime,.05f))
                {
                    float progress = Mathf.SmoothStep(from,to,elapsed / duration);
                    rift.rectTransform.localScale = Vector3.one * Mathf.Lerp(.03f,1f,progress);
                    rift.color = new Color(1f,1f,1f,progress);
                    yield return null;
                }
                rift.rectTransform.localScale = Vector3.one * Mathf.Lerp(.03f,1f,to);
                rift.color = new Color(1f,1f,1f,to);
            }
        }

        private void InstallAction()
        {
            if (gameObject.scene.name == Slums)
            {
                installedAction = true;
                return;
            }
            installedAction = true;
            bool contact = gameObject.scene.name == Residential;
            Action open = contact ? () => StartCoroutine(OpenIrinaContact()) : Open;
            Button action = DLWObjectActionRuntime.CreateWorldAction(safe, () => anchor, ActionTitle(), open, () => CanInteract(),
                ActionDescription(), "quest-active");
            if (contact)
            {
                var ship = DLWWorldInteractionTarget.Attach(anchor, DLWInteractionTargetKind.Npc,
                    "spy-merka", GameLocalization.Text("dlw.spy.station.contact_ship"), string.Empty,
                    anchor.sizeDelta, description: ActionDescription());
                DLWObjectActionRuntime.BindQuestShipInformation(action, ship, open,
                    global::DownloadedResources.Load<Sprite>(IrinaPortraitPath));
            }
        }

        private IEnumerator OpenIrinaContact()
        {
            while (reading) yield return null;
            if (!CanInteract()) yield break;
            if (state.phase == "courier_ready")
                yield return Send("contact", null);
            if (CanInteract() && (state.phase == "courier_pickup" || state.phase == "courier_contact")) Open();
        }

        private IEnumerator FlyThroughIntroRift()
        {
            if (capsule == null || !IntroDeparturePending) yield break;
            string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            capsule.SetMovementLocked(true);
            using var transitLock = DLWControlSuspension.Acquire(world.GetComponent<DLWOrbitalTransitSystem>());
            var camera = world.GetComponent<DLWOrbitalZoomController>();
            var blocker = new GameObject("SpyIntroInputBlock", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            blocker.transform.SetParent(safe, false);
            DLWMarketUi.SetAnchors(blocker.rectTransform, Vector2.zero, Vector2.one);
            blocker.color = Color.clear;
            var vessel = (RectTransform)capsule.transform;
            var vesselVisibility = vessel.GetComponent<CanvasGroup>();
            float originalAlpha = vesselVisibility != null ? vesselVisibility.alpha : 1f;
            Vector3 originalScale = vessel.localScale;
            Vector2 start = capsule.CurrentPosition;
            Vector2 direction = (start - anchor.anchoredPosition).normalized;
            if (direction.sqrMagnitude < .5f) direction = Vector2.down;
            Vector2 end = start + direction * 420f;
            var rift = new GameObject("SpyCinematicDepartureRift", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            rift.transform.SetParent(world, false);
            rift.rectTransform.anchoredPosition = end;
            rift.rectTransform.sizeDelta = Vector2.one * IntroRiftSize;
            rift.sprite = global::DownloadedResources.Load<Sprite>(IntroRiftSpritePath);
            rift.preserveAspect = true;
            rift.raycastTarget = false;
            rift.rectTransform.localScale = Vector3.one * .03f;
            rift.color = new Color(1f,1f,1f,0f);
            try
            {
                if (camera != null) camera.QuestCameraFocus = Vector2.Lerp(start, end, .36f);
                yield return new WaitForSecondsRealtime(1.25f);
                float elapsed = 0f;
                while (elapsed < 2.3f)
                {
                    elapsed += Mathf.Min(Time.unscaledDeltaTime, .05f);
                    float progress = Mathf.Clamp01(elapsed / 2.3f);
                    float scale = Mathf.SmoothStep(.03f, 1f, progress);
                    rift.rectTransform.localScale = Vector3.one * scale;
                    rift.color = new Color(1f,1f,1f,progress);
                    yield return null;
                }
                yield return new WaitForSecondsRealtime(2f);
                if (character != DLWOnlineCharacterRosterService.ActiveCharacterId) yield break;
                capsule.SetVisualHeading(Mathf.Atan2(-direction.x, direction.y) * Mathf.Rad2Deg);
                elapsed = 0f;
                while (elapsed < 2.8f)
                {
                    elapsed += Mathf.Min(Time.unscaledDeltaTime, .05f);
                    float progress = Mathf.SmoothStep(0f, 1f, elapsed / 2.8f);
                    vessel.anchoredPosition = Vector2.Lerp(start, end, progress);
                    float crossing = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.65f,1f,progress));
                    vessel.localScale = originalScale * Mathf.Lerp(1f,.65f,crossing);
                    if (vesselVisibility != null) vesselVisibility.alpha = originalAlpha * (1f - crossing);
                    if (camera != null) camera.QuestCameraFocus = Vector2.Lerp(start, end, .36f + .64f * progress);
                    yield return null;
                }
                while (reading) yield return null;
                if (character == DLWOnlineCharacterRosterService.ActiveCharacterId)
                    yield return Send("depart_intro", null);
            }
            finally
            {
                if (camera != null) camera.QuestCameraFocus = null;
                if (vessel != null) vessel.localScale = originalScale;
                if (vesselVisibility != null) vesselVisibility.alpha = originalAlpha;
                if (blocker != null) Destroy(blocker.gameObject);
                if (rift != null) Destroy(rift.gameObject);
                if (capsule != null) capsule.SetMovementLocked(false);
            }
        }

        internal static bool HasStationWork(string station)
        {
            if (!IntroCompleted) return false;
            if (station == GuildStationId)
                return Current.phase == "idle" && CourierCooldownSeconds == 0 ||
                    CourierWorkActive && !CourierDeadlinePassed;
            return active != null && active.gameObject.scene.name == Slums && active.ResolveAnchor()?.name == station &&
                active.CanInteract() && !DLWMissingChildQuest.SlumsStoryAt(station);
        }

        internal static bool HasDailyStationWork(string station) =>
            station == GuildStationId && HasStationWork(station) && Current.courierDailyBonusAvailable;

        internal static bool TryOpenStationWork(string station, RectTransform parent,
            Action<RectTransform, UnityEngine.Events.UnityAction> configure = null)
        {
            if (active == null || Current == null || active.ResolveAnchor()?.name != station) return false;
            active.Open(parent);
            configure?.Invoke(active.panel, active.Close);
            return true;
        }

        internal static void OpenCourierTurnIn(RectTransform parent)
        {
            if (!CourierTurnInAtLev || !TryOpenStationWork(GuildStationId, parent)) return;
            active.OpenCourierDetails();
        }

        internal static bool TryGetSectorObjective(RectTransform world, out RectTransform target, out bool available)
        {
            target = null;
            available = false;
            if (active == null || world == null || active.world != world || Current == null || !active.CanInteract())
                return false;
            if (HasIntroQuest && Current.phase == "idle" && IntroQuestMarker("SpyGuildStation") != "!")
                return false;

            target = active.ResolveAnchor() ?? active.anchor;
            available = active.state.phase == "idle" || active.state.phase == "thieves_intro";
            return target != null && target.gameObject.activeInHierarchy;
        }

        private bool CanInteract()
        {
            if (state == null) return false;
            string scene = gameObject.scene.name;
            if (scene == Slums) return state.phase == "idle" || state.phase == "report" || state.phase == "scan_training" || state.phase == "thieves_intro" || (state.phase == "courier_contact" && state.recipientId == "lev");
            if (scene == Residential) return !inspectingArrival && !CourierDeadlinePassed &&
                (state.phase == "courier_ready" || state.phase == "courier_pickup" ||
                 state.phase == "courier_contact" && state.recipientId == "irina");
            if (scene == Academies) return state.phase == "scan_ready" || state.phase == "scanning" || state.phase == "intercept";
            return scene == Prison && state.phase == "prison";
        }

        private string ActionTitle() => gameObject.scene.name == Slums
            ? DLWMissingChildQuest.SlumsStationTitle(ResolveAnchor()?.name ?? "SpyGuildStation") :
            gameObject.scene.name == Residential ? GameLocalization.Text("dlw.spy.station.contact_title") :
            gameObject.scene.name == Academies ? "ИЗМЕРИТЕЛЬНЫЙ БЛОК" : "ПРОВЕРКА МАТЕРИАЛОВ";
        private string ActionDescription() => gameObject.scene.name == Residential
            ? GameLocalization.Text(state?.introTransit == true ? "dlw.spy.station.contact_info" : "dlw.spy.station.courier_contact_info")
            : gameObject.scene.name == Academies ? "Скрытое сканирование. Патруль может прервать операцию." : "Сюжетное действие Гильдии шпионов.";

        private void Open() => Open(safe);

        private void Open(RectTransform parent)
        {
            if (panel == null) BuildPanel(parent);
            else if (panel.parent != parent && parent != safe)
            {
                panel.SetParent(parent, false);
                DLWMarketUi.SetAnchors(panel, Vector2.zero, Vector2.one);
                var title = panel.Find("Title")?.GetComponent<TMP_Text>();
                if (title != null) title.text = GameLocalization.Text("dlw.slums.ui.work");
            }
            CloseCourierDetails();
            showCourierReward = false;
            panel.gameObject.SetActive(true);
            panel.SetAsLastSibling();
            RefreshPanel();
        }

        private void BuildPanel(RectTransform parent)
        {
            panel = DLWObjectWindowUi.Frame(parent, "SpyContractWindow", parent != safe
                ? GameLocalization.Text("dlw.slums.ui.work") : ActionTitle(), Close);
            DLWGameplayModalGuard.HoldFlight(panel.gameObject);
            if (parent != safe) DLWMarketUi.SetAnchors(panel, Vector2.zero, Vector2.one);
            bool atGuild = gameObject.scene.name == Slums;
            bool irinaDialogue = gameObject.scene.name == Residential;
            if (atGuild || irinaDialogue) DLWObjectWindowUi.CenterStationTitle(panel);
            if (irinaDialogue)
                DLWDialoguePortraitFrame.CreateImperialForPanel(panel, global::DownloadedResources.Load<Sprite>(IrinaPortraitPath));
            var content = new GameObject("ContractText", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(panel, false);
            DLWMarketUi.SetAnchors(content, new Vector2(irinaDialogue ? .34f : .07f,.24f),
                new Vector2(.93f,atGuild ? .76f : .84f));
            body = DLWObjectWindowUi.ScrollText(content, "Body", irinaDialogue ? 40f : 26f);
            if (irinaDialogue) body.lineSpacing = 6f;
            thieves = DLWObjectWindowUi.Button(panel, "Thieves", GameLocalization.Text("dlw.spy.station.thieves"), () => StartCoroutine(Send("accept", "thieves_intro")), new Vector2(.06f,.08f), new Vector2(.68f,.19f));
            primary = DLWObjectWindowUi.Button(panel, "Primary", "", Perform, new Vector2(.70f,.08f), new Vector2(.94f,.19f));
            if (irinaDialogue)
            {
                DLWMarketUi.SetAnchors((RectTransform)primary.transform, new Vector2(.45f,.08f), new Vector2(.82f,.19f));
                DLWPhoneHudStyle.StationButton(primary);
            }
            if (atGuild)
            {
                BuildCourierOffer();
                courierRewardButton = DLWObjectWindowUi.Button(panel, "CourierReward", GameLocalization.Text("dlw.spy.reward.title"),
                    () => { showCourierReward = true; RefreshPanel(); }, new Vector2(.72f,.08f), new Vector2(.95f,.19f));
                courierAdButton = DLWObjectWindowUi.Button(panel, "CourierAdBonus", GameLocalization.Text("dlw.spy.reward.watch"),
                    () => StartCoroutine(WatchCourierAd()), new Vector2(.30f,.08f), new Vector2(.70f,.19f));
                DLWPhoneHudStyle.StationButton(courierRewardButton);
                DLWPhoneHudStyle.StationButton(courierAdButton);
                BuildCourierPayout();
            }
        }

        private void BuildCourierPayout()
        {
            courierPayout = new GameObject("CourierPayout", typeof(RectTransform)).GetComponent<RectTransform>();
            courierPayout.SetParent(panel, false);
            DLWMarketUi.SetAnchors(courierPayout, new Vector2(.06f,.04f), new Vector2(.94f,.86f));
            var title = DLWObjectWindowUi.Label(courierPayout, "Title", CourierWorkTitle, 50f,
                new Vector2(.04f,.86f), new Vector2(.96f,.99f));
            title.alignment = TextAlignmentOptions.Center;
            title.fontStyle = FontStyles.Bold;
            var completed = DLWObjectWindowUi.Label(courierPayout, "Completed",
                GameLocalization.Text("dlw.slums.work.completed"), 36f,
                new Vector2(.04f,.77f), new Vector2(.96f,.86f));
            completed.alignment = TextAlignmentOptions.Center;
            for (int i = 0; i < 2; i++)
            {
                var image = new GameObject(i == 0 ? "StandardReward" : "AdReward", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                image.transform.SetParent(courierPayout, false);
                DLWMarketUi.SetAnchors(image.rectTransform, new Vector2(.06f,i == 0 ? .43f : .09f), new Vector2(.94f,i == 0 ? .75f : .41f));
                DLWPhoneHudStyle.GlassPanel(image, 22f);
                var row = new GameObject("Values", typeof(RectTransform)).GetComponent<RectTransform>();
                row.SetParent(image.transform, false);
                DLWMarketUi.SetAnchors(row, new Vector2(.02f,.46f), new Vector2(.98f,.98f));
                string[] names = { "Solars", "Reputation", "Intelligence" };
                string[] icons = { DLWImperialCurrencyService.IconPath, "DynastyLegacy/dlw_spy_guild_reputation_emblem", "DynastyLegacy/SkillIcons/intelligence" };
                Color[] colors = { new Color(1f,.78f,.3f), new Color(.44f,.90f,.55f), new Color(.58f,.88f,1f) };
                for (int j = 0; j < 3; j++)
                {
                    DLWMissingChildQuest.AddRewardValueRow(row, names[j], .08f + j * .28f, .36f + j * .28f,
                        global::DownloadedResources.Load<Sprite>(icons[j]), "", colors[j]);
                    courierPayoutValues[i * 3 + j] = row.Find(names[j] + "/Value").GetComponent<TMP_Text>();
                }
                if (i == 0)
                {
                    courierContinueButton = DLWObjectWindowUi.Button(image.rectTransform, "Continue", GameLocalization.Text("dlw.spy.courier.reward_received"),
                        DismissCourierReward, new Vector2(.24f,.07f), new Vector2(.76f,.43f));
                    DLWPhoneHudStyle.StationButton(courierContinueButton);
                }
                else
                {
                    courierAdButton.transform.SetParent(image.transform, false);
                    DLWMarketUi.SetAnchors((RectTransform)courierAdButton.transform, new Vector2(.18f,.07f), new Vector2(.82f,.43f));
                    DLWMissingChildQuest.AddRewardedVideoButtonIcon(courierAdButton);
                }
            }
            courierPayoutStatus = DLWObjectWindowUi.Label(courierPayout, "Status", "", 27f,
                new Vector2(.04f,0f), new Vector2(.96f,.09f));
            courierPayoutStatus.alignment = TextAlignmentOptions.Center;
            courierPayout.gameObject.SetActive(false);
        }

        private void BuildCourierOffer()
        {
            var card = new GameObject("CourierOffer", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            courierOffer = card.rectTransform;
            courierOffer.SetParent(panel, false);
            DLWMarketUi.SetAnchors(courierOffer, new Vector2(.045f,.54f), new Vector2(.955f,.68f));
            DLWPhoneHudStyle.GlassPanel(card, 20f);
            guildReputation = DLWObjectWindowUi.Label(panel, "GuildReputation", "", 30f,
                new Vector2(.10f,.69f), new Vector2(.90f,.79f));
            guildReputation.alignment = TextAlignmentOptions.Center;
            courierOfferTitle = DLWObjectWindowUi.Label(courierOffer, "Title", CourierWorkTitle, 38f,
                new Vector2(.04f,.15f), new Vector2(.37f,.95f));
            courierOfferTitle.alignment = TextAlignmentOptions.MidlineLeft;
            courierOfferTitle.fontStyle = FontStyles.Bold;
            courierOfferStatus = DLWObjectWindowUi.Label(courierOffer, "Status", "", 27f,
                new Vector2(.04f,.04f), new Vector2(.37f,.44f));
            courierOfferStatus.alignment = TextAlignmentOptions.MidlineLeft;
            DLWMissingChildQuest.AddRewardValueRow(courierOffer, "Solars", .37f, .49f,
                global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath), "40", new Color(1f,.78f,.30f), 49f);
            DLWMissingChildQuest.AddRewardValueRow(courierOffer, "Reputation", .50f, .62f,
                global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_spy_guild_reputation_emblem"), "+1", new Color(.44f,.9f,.55f), 49f);
            DLWMissingChildQuest.AddRewardValueRow(courierOffer, "Intelligence", .62f, .77f,
                global::DownloadedResources.Load<Sprite>("DynastyLegacy/SkillIcons/intelligence"), "+0.10", new Color(.48f,.85f,1f), 49f);
            var view = DLWMissingChildQuest.CompactWorkButton(courierOffer, "View", GameLocalization.Text("dlw.slums.work.view"),
                OpenCourierDetails, .97f, .18f, .18f, .64f, alignRight: true);
            courierViewLabel = view.GetComponentInChildren<TMP_Text>(true);
            courierWorkEye = DLWPhoneHudStyle.Icon(view.image.rectTransform, WorkIconKey,
                DLWObjectActionRuntime.WorkMarkerColor, 30f, 0f, "CourierWorkEye");
            courierWorkEye.rectTransform.anchorMin = courierWorkEye.rectTransform.anchorMax = new Vector2(0f,.5f);
            courierWorkEye.rectTransform.sizeDelta = new Vector2(30f,30f);
            courierWorkEye.rectTransform.anchoredPosition = new Vector2(-38f,0f);
            courierWorkEye.raycastTarget = false;
        }

        private void OpenCourierDetails()
        {
            if (courierDetails != null || state == null || state.phase != "idle" && !CourierWorkActive) return;
            bool activeRun = CourierWorkActive;
            courierDetails = DLWMissingChildQuest.FullStationOverlay(panel, "CourierOfferDetails", CourierWorkTitle, CloseCourierDetails);
            var details = courierDetails;
            var description = DLWObjectWindowUi.Label(details, "Description", "", 38f,
                new Vector2(.09f,.54f), new Vector2(.91f,.84f));
            description.alignment = TextAlignmentOptions.Center;
            description.textWrappingMode = TextWrappingModes.Normal;
            description.fontSizeMin = 27f;
            description.text = activeRun ? CourierObjective : GameLocalization.Text("dlw.spy.work.courier_summary") +
                (state.courierDurationSeconds > 0 ? "\n" + GameLocalization.Format("dlw.spy.courier.deadline",
                    state.courierDurationSeconds / 60, state.courierLatePenalty) : "");
            DLWMissingChildQuest.AddDetailedWorkRewardTile(details, "Solars", .075f,
                global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath), "SOL", "40", new Color(1f,.78f,.30f));
            DLWMissingChildQuest.AddDetailedWorkRewardTile(details, "Reputation", .36f,
                global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_spy_guild_reputation_emblem"),
                GameLocalization.Text("dlw.spy.station.reputation"), "+1", new Color(.44f,.90f,.55f));
            DLWMissingChildQuest.AddDetailedWorkRewardTile(details, "Intelligence", .645f,
                global::DownloadedResources.Load<Sprite>("DynastyLegacy/SkillIcons/intelligence"),
                GameLocalization.Text("dlw.professions.skill.intelligence"), "+0.10", new Color(.58f,.88f,1f));
            var daily = DLWObjectWindowUi.Label(details, "DailyBonus", GameLocalization.Text("dlw.spy.work.courier_daily"), 27f,
                new Vector2(.09f,.19f), new Vector2(.91f,.26f));
            daily.alignment = TextAlignmentOptions.Center;
            daily.gameObject.SetActive(state.courierDailyBonusAvailable);
            if (activeRun)
            {
                if (state.phase == "report" || state.phase == "courier_contact" && state.recipientId == "lev")
                    DLWMissingChildQuest.CompactWorkButton(details, "WorkAction", PrimaryCaption(),
                        () => { CloseCourierDetails(); Perform(); }, .5f, .018f, .46f, fontSize: 42f, minimumWidth: 220f);
                StartCoroutine(UpdateActiveDetails());
                return;
            }
            var notice = DLWObjectWindowUi.Label(details, "Notice",
                state.outcome == "courier_expired" ? GameLocalization.Text("dlw.spy.courier.expired") : "", 27f,
                new Vector2(.09f,.13f), new Vector2(.91f,.19f));
            notice.alignment = TextAlignmentOptions.Center;
            bool submitting = false;
            Button accept = null;
            TMP_Text label = null;
            accept = DLWMissingChildQuest.CompactWorkButton(details, "Accept", GameLocalization.Text("dlw.slums.work.accept"),
                () => StartCoroutine(Accept()), .5f, .018f, .46f, fontSize: 42f, minimumWidth: 220f);
            label = accept.GetComponentInChildren<TMP_Text>(true);
            label.fontStyle = FontStyles.Bold;
            label.color = new Color(1f,.78f,.30f);
            RefreshAccept();
            StartCoroutine(UpdateAvailability());

            IEnumerator Accept()
            {
                if (submitting || CourierCooldownSeconds > 0) yield break;
                submitting = true;
                accept.interactable = false;
                while (reading && details == courierDetails) yield return null;
                if (details != courierDetails) yield break;
                yield return Send("accept", "courier_run");
                if (details != courierDetails) yield break;
                if (CourierWorkActive) { CloseCourierDetails(); yield break; }
                submitting = false;
                if (CourierCooldownSeconds == 0) notice.text = GameLocalization.Text("dlw.slums.quest.retry");
                RefreshAccept();
            }

            void RefreshAccept()
            {
                int remaining = CourierCooldownSeconds;
                label.text = remaining > 0 ? FormatCountdown(remaining) : GameLocalization.Text("dlw.slums.work.accept");
                label.color = remaining > 0 ? new Color(.62f,.66f,.71f) : new Color(1f,.78f,.30f);
                accept.interactable = !submitting && remaining == 0 && state.phase == "idle";
            }

            IEnumerator UpdateAvailability()
            {
                var interval = new WaitForSecondsRealtime(.25f);
                while (details == courierDetails && details != null && details.gameObject.activeInHierarchy)
                {
                    RefreshAccept();
                    yield return interval;
                }
            }

            IEnumerator UpdateActiveDetails()
            {
                while (details == courierDetails && details != null && details.gameObject.activeInHierarchy)
                {
                    if (!CourierWorkActive) { CloseCourierDetails(); yield break; }
                    description.text = CourierObjective;
                    daily.gameObject.SetActive(state.courierDailyBonusAvailable);
                    yield return new WaitForSecondsRealtime(.25f);
                }
            }
        }

        private void CloseCourierDetails()
        {
            if (courierDetails == null) return;
            courierDetails.gameObject.SetActive(false);
            Destroy(courierDetails.gameObject);
            courierDetails = null;
        }

        private void RefreshPanel()
        {
            if (state == null || panel == null) return;
            bool atGuild = gameObject.scene.name == Slums;
            bool locked = atGuild && !IntroCompleted;
            bool idle = atGuild && state.phase == "idle";
            bool showOffer = atGuild && !locked && !showCourierReward && (idle || CourierWorkActive);
            body.text = locked ? GameLocalization.Text("dlw.spy.station.work_locked") :
                atGuild && ScanQuestActive ? GameLocalization.Text("dlw.spy.work.finish_scan") :
                showOffer ? "" : gameObject.scene.name == Residential ? Narrative() + CourierTimer(state) :
                CourierWorkActive ? CourierObjective : Narrative();
            thieves.gameObject.SetActive(idle && state.reputation >= 100 && !state.thievesUnlocked);
            primary.gameObject.SetActive(!locked && state.phase != "idle" &&
                (!atGuild || CanInteract() && !ScanQuestActive));
            var label = primary.GetComponentInChildren<TMP_Text>(true);
            bool transfer = state.phase == "courier_contact";
            bool contactAction = transfer || state.phase == "courier_pickup";
            label.text = PrimaryCaption();
            label.fontSize = label.fontSizeMax = contactAction ? 44f : 28f;
            label.fontSizeMin = contactAction ? 30f : 18f;
            label.color = contactAction ? new Color(1f,.82f,.35f) : new Color(.88f,.95f,1f);
            label.fontStyle = contactAction ? FontStyles.Bold : FontStyles.Normal;
            primary.interactable = transfer ? CanTransferInventoryItem(DLWPersonalItemPresentation.SpyManifestItemId) :
                state.phase != "prison" || state.releaseReady;
            if (!atGuild) return;
            courierOffer.gameObject.SetActive(showOffer);
            guildReputation.gameObject.SetActive(showOffer);
            guildReputation.text = GameLocalization.Format("dlw.spy.station.status", $"<color=#71E68C>{state.reputation}</color>");
            courierOfferStatus.gameObject.SetActive(CourierWorkActive);
            courierOfferStatus.text = CourierWorkActive ? CourierTimer(state).TrimStart() : "";
            DLWMarketUi.SetAnchors(courierOfferTitle.rectTransform, new Vector2(.04f,CourierWorkActive ? .43f : .05f), new Vector2(.37f,.95f));
            courierWorkEye.color = state.courierDailyBonusAvailable
                ? DLWObjectActionRuntime.DailyWorkMarkerColor : DLWObjectActionRuntime.WorkMarkerColor;
            int cooldown = CourierCooldownSeconds;
            courierWorkEye.gameObject.SetActive(cooldown == 0);
            courierViewLabel.text = cooldown > 0 ? FormatCountdown(cooldown) : GameLocalization.Text("dlw.slums.work.view");
            courierOfferTitle.color = courierViewLabel.color = cooldown > 0 ? new Color(.62f,.66f,.71f) : new Color(.88f,.95f,1f);
            if (showOffer) primary.gameObject.SetActive(false);
            bool hasReward = state.courierRewardSolars > 0 && state.courierAdSolars > 0 && !CourierRewardDismissed(state);
            if (!hasReward) showCourierReward = false;
            courierPayout.gameObject.SetActive(hasReward && showCourierReward && idle);
            courierRewardButton.gameObject.SetActive(hasReward && !showCourierReward && state.phase == "idle");
            courierAdButton.gameObject.SetActive(hasReward && showCourierReward && !state.courierBonusPaid);
            if (!hasReward || !showCourierReward) return;
            body.text = "";
            thieves.gameObject.SetActive(false);
            primary.gameObject.SetActive(false);
            bool verifying = Time.unscaledTime < courierVerificationUntil && !state.courierBonusPaid;
            if (courierContinueButton != null)
                courierContinueButton.interactable = !reading && !watchingCourierAd && !verifying;
            courierAdButton.interactable = !reading && !watchingCourierAd && !verifying &&
                MonetizationService.Ensure().CanShowSemWorkRewardedAd();
            for (int i = 0; i < 2; i++)
            {
                bool boosted = i == 1 || state.courierBonusPaid;
                courierPayoutValues[i * 3].text = (state.courierRewardSolars + (boosted ? state.courierAdSolars : 0)).ToString();
                courierPayoutValues[i * 3 + 1].text = "+" + (1 + (boosted ? state.courierAdReputation : 0));
                courierPayoutValues[i * 3 + 2].text = "+" + (.10f + (boosted ? state.courierAdPractice : 0f)).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            }
            courierPayout.Find("AdReward").gameObject.SetActive(!state.courierBonusPaid);
            string status = state.courierBonusPaid ? "dlw.spy.reward.bonus_paid" :
                verifying ? "dlw.spy.reward.verifying" : courierAdStatus;
            courierPayoutStatus.text = string.IsNullOrEmpty(status) ? "" : GameLocalization.Text(status);
        }

        private IEnumerator WatchCourierAd()
        {
            if (reading || watchingCourierAd || !courierAdButton.interactable) yield break;
            watchingCourierAd = true;
            courierAdStatus = null;
            RefreshPanel();
            string receipt = state.courierRewardReceipt;
            yield return Send("prepare_courier_bonus", null);
            RewardedAdResult? result = null;
            if (state.success && state.courierRewardReceipt == receipt && !string.IsNullOrEmpty(state.courierBonusTicket))
            {
                MonetizationService.Ensure().ShowSemWorkRewardedAd(state.courierBonusTicket, value => result = value);
                yield return new WaitUntil(() => result.HasValue);
            }
            watchingCourierAd = false;
            if (result?.IsCompleted == true) courierVerificationUntil = Time.unscaledTime + 30f;
            else courierAdStatus = "dlw.slums.work.ad_unavailable";
            RefreshPanel();
        }

        private string Narrative()
        {
            switch (state.phase)
            {
                case "courier_contact": return GameLocalization.Text(state.recipientId == "lev"
                    ? "dlw.spy.station.to_lev" : "dlw.spy.station.contact_dialogue");
                case "courier_pickup": return GameLocalization.Text("dlw.spy.station.pickup_dialogue");
                case "courier_ready": return state.introTransit ? GameLocalization.Text("dlw.spy.station.intro_contact") :
                    "Катер «Мерка» ждёт в Жилой зоне. Подлетите к нему и вызовите инспектора.";
                case "scan_training": return GameLocalization.Text("dlw.spy.station.train");
                case "scan_ready": return "Измерительный блок ждёт в Академиях. Любой патруль, заметивший сигнал, задержит вас даже после отмены скана.";
                case "scanning": return "Идёт сканирование. После начала операции отмена не отменяет ответственность.";
                case "intercept": return "Патруль прервал сигнал. Тюремный транспорт вызван к вашей капсуле.";
                case "prison": if (state.releaseReady) return state.outcome == "evidence" ? "Срок отбыт. Дежурный выпускает вас к ARGUS VITA." : "Пропуск аннулирован. Вас выпускают за недостатком улик."; return "Материалы дела проверяются. Освобождение: " + DateTimeOffset.FromUnixTimeSeconds(state.untilUnix).ToLocalTime().ToString("HH:mm:ss") + ".";
                case "report": return GameLocalization.Text("dlw.spy.station.report");
                case "thieves_intro": return GameLocalization.Text("dlw.spy.station.thieves_intro");
                default: return GameLocalization.Text(!IntroCompleted
                    ? (DLWMissingChildQuest.FamilyDone ? "dlw.spy.station.first" : "dlw.spy.station.first_locked")
                    : state.reputation < 20 ? "dlw.spy.station.scan_ready"
                    : state.reputation < 100 ? "dlw.spy.station.regular" : "dlw.spy.station.advanced");
            }
        }

        private string PrimaryCaption()
        {
            switch (state.phase)
            {
                case "courier_pickup": return GameLocalization.Text("dlw.spy.station.take_case");
                case "courier_ready": return "ВЫЗВАТЬ ИРИНУ";
                case "courier_contact": return GameLocalization.Text("dlw.spy.station.inventory");
                case "scan_training": return GameLocalization.Text("dlw.spy.station.train_button");
                case "scan_ready": return "НАЧАТЬ СКАН";
                case "scanning": return "ПРЕРВАТЬ СКАН";
                case "intercept": return "ЖДАТЬ КОНВОЙ";
                case "prison": return state.releaseReady ? "ПОКИНУТЬ ТЮРЬМУ" : "ПРОВЕРКА МАТЕРИАЛОВ";
                case "report": return GameLocalization.Text("dlw.spy.station.report");
                case "thieves_intro": return GameLocalization.Text("dlw.spy.station.thieves_contact");
                default: return "ОБНОВИТЬ";
            }
        }

        private void Perform()
        {
            if (gameObject.scene.name == Residential && state.phase == "courier_pickup")
            {
                StartCoroutine(TakeCase());
                return;
            }
            if (state.phase == "courier_contact")
            {
                if (CanTransferInventoryItem(DLWPersonalItemPresentation.SpyManifestItemId))
                {
                    Close();
                    OpenQuestTransfer();
                }
                return;
            }
            string action = state.phase == "courier_ready" || state.phase == "courier_pickup" || state.phase == "thieves_intro" ? "contact" :
                state.phase == "scan_training" ? "train" : state.phase == "scan_ready" ? "scan" :
                state.phase == "scanning" ? "cancel" : state.phase == "report" ? "report" : state.phase == "prison" && state.releaseReady ? "release" : "status";
            if (action == "report") StartCoroutine(ReportCourier());
            else StartCoroutine(Send(action, null));
        }

        private IEnumerator ReportCourier()
        {
            // A status poll may already own the request slot when the player taps.
            // Wait for it rather than silently dropping the turn-in action.
            while (reading) yield return null;
            if (state?.phase != "report") yield break;
            yield return Send("report", null);
        }

        private IEnumerator TakeCase()
        {
            primary.interactable = false;
            while (reading) yield return null;
            if (state.phase != "courier_pickup" || !CanInteract()) yield break;
            yield return Send("contact", null);
            if (state.phase == "courier_contact" && state.recipientId == "lev") Close();
        }

        private static bool CanTransferInventoryItem(string itemId)
        {
            return active != null && active.state?.phase == "courier_contact" &&
                itemId == DLWPersonalItemPresentation.SpyManifestItemId && active.anchor != null &&
                Vector2.Distance(active.capsule.CurrentPosition, active.anchor.anchoredPosition) <= 700f &&
                (active.state.recipientId == "irina" && active.gameObject.scene.name == Residential ||
                 active.state.recipientId == "lev" && active.gameObject.scene.name == Slums);
        }

        internal static bool BlocksStationInteraction()
        {
            if (SceneManager.GetActiveScene().name != Residential) return false;
            string session = ProfileService.GetCurrentSessionToken();
            if (string.IsNullOrEmpty(session))
            {
                var profile = DLWTransitAccessProfileProvider.GetLocalTestProfile();
                return !profile.IsResident && !profile.IsCitizen;
            }
            return active == null || active.residencySession != session || !active.hasResidentialStationAccess;
        }

        internal static bool AllowsObjectAction(RectTransform target) =>
            !BlocksStationInteraction() || target != null &&
            (target.name == "SpyInspectorMerka" || target.name == "TransitTo_" + Gate);

        private void RequestResidentialAccess()
        {
            nextResidencyRead = Time.unscaledTime + 12f;
            string token = ProfileService.GetCurrentSessionToken();
            if (string.IsNullOrEmpty(token)) return;
            if (residencySession != token) hasResidentialStationAccess = false;
            StartCoroutine(ReadResidentialAccess(token));
        }

        private IEnumerator ReadResidentialAccess(string token)
        {
            string url = BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, "/imperial/residency");
            using var request = UnityWebRequest.Get(url);
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, token);
            request.timeout = 8;
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success || token != ProfileService.GetCurrentSessionToken())
                yield break;
            ResidencyStatus response = null;
            try { response = JsonUtility.FromJson<ResidencyStatus>(request.downloadHandler.text); }
            catch (ArgumentException) { }
            if (response?.success != true) yield break;
            residencySession = token;
            hasResidentialStationAccess = response.status is "resident" or "citizen";
        }

        private void OpenQuestTransfer()
        {
            if (transferWindow != null) return;
            string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            string recipient = state.recipientId;
            string instanceId = null;
            bool staged = false;
            var window = transferWindow = DLWObjectWindowUi.Frame(safe, "SpyQuestInventoryTransfer",
                GameLocalization.Text("dlw.spy.trade.title"), CloseQuestTransfer);
            DLWGameplayModalGuard.HoldFlight(window.gameObject);
            DLWObjectWindowUi.CenterStationTitle(window);
            var inventoryPane = AddPane("InventoryPane", .07f, .44f);
            var recipientPane = AddPane("RecipientPane", .56f, .93f);
            AddHeading("Inventory", "dlw.inventory.title", .07f, .44f);
            AddHeading("Recipient", recipient == "lev" ? "dlw.slums.ui.lev" : "dlw.spy.trade.irina", .56f, .93f);
            var hint = DLWObjectWindowUi.Label(window, "TransferHint", GameLocalization.Text("dlw.spy.trade.select"),
                33f, new Vector2(.08f,.19f), new Vector2(.92f,.29f));
            hint.alignment = TextAlignmentOptions.Center;
            Color arrowGold = new Color(1f,.78f,.30f);
            var arrows = new Image[3];
            for (int i = 0; i < arrows.Length; i++)
            {
                var arrow = DLWPhoneHudStyle.Icon(window, "chevron", arrowGold, 44f, 0f, "TransferArrow" + i);
                var rect = arrow.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f + (i - 1) * .034f,.54f);
                rect.pivot = new Vector2(.5f,.5f);
                rect.anchoredPosition = Vector2.zero;
                rect.localRotation = Quaternion.Euler(0f,0f,-90f);
                arrows[i] = arrow;
            }
            var manifestSprite = DLWPersonalItemPresentation.ResolveSprite(DLWPersonalItemPresentation.SpyManifestItemId, null);
            var item = CreateItemSlot("InventoryItem", .105f, .405f);
            var offer = CreateItemSlot("OfferedItem", .595f, .895f);
            var emptyInventory = CreateEmptySlot("EmptyInventory", "dlw.spy.trade.staged", .105f, .405f);
            emptyInventory.gameObject.SetActive(false);
            var emptyOffer = CreateEmptySlot("EmptyOffer", "dlw.spy.trade.empty", .595f, .895f);
            Button confirm = null;
            confirm = DLWObjectWindowUi.Button(window, "ConfirmTransfer", GameLocalization.Text("dlw.spy.manifest.transfer"),
                () => StartCoroutine(Submit()), new Vector2(.36f,.065f), new Vector2(.64f,.17f));
            DLWPhoneHudStyle.StationButton(confirm);
            var confirmLabel = confirm.GetComponentInChildren<TMP_Text>();
            confirmLabel.fontSize = confirmLabel.fontSizeMax = 40f;
            confirmLabel.fontSizeMin = 25f;
            confirmLabel.fontStyle = FontStyles.Bold;
            confirmLabel.color = new Color(1f,.78f,.30f);
            confirm.interactable = false;
            item.gameObject.SetActive(false);
            offer.gameObject.SetActive(false);
            item.onClick.AddListener(() => SetOffer(true));
            offer.onClick.AddListener(() => SetOffer(false));
            item.gameObject.AddComponent<DLWQuestTransferDrag>()
                .Configure(window, recipientPane, manifestSprite, () => SetOffer(true));
            offer.gameObject.AddComponent<DLWQuestTransferDrag>()
                .Configure(window, inventoryPane, manifestSprite, () => SetOffer(false));
            StartCoroutine(LoadItem());
            StartCoroutine(AnimateDirection());

            IEnumerator AnimateDirection()
            {
                const float pulseDuration = .24f;
                while (window != null && window.gameObject.activeInHierarchy)
                {
                    float time = Mathf.Repeat(Time.unscaledTime, pulseDuration * arrows.Length + .28f);
                    for (int i = 0; i < arrows.Length; i++)
                    {
                        float phase = Mathf.Clamp01((time - i * pulseDuration) / pulseDuration);
                        float pulse = Mathf.Sin(phase * Mathf.PI);
                        Color color = arrowGold;
                        color.a = staged ? .35f : Mathf.Lerp(.34f, 1f, pulse);
                        arrows[i].color = color;
                    }
                    yield return null;
                }
            }

            RectTransform AddPane(string name, float left, float right)
            {
                var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                image.transform.SetParent(window, false);
                DLWMarketUi.SetAnchors(image.rectTransform, new Vector2(left,.31f), new Vector2(right,.86f));
                DLWPhoneHudStyle.GlassPanel(image, 22f);
                image.raycastTarget = false;
                return image.rectTransform;
            }

            void AddHeading(string name, string key, float left, float right)
            {
                var label = DLWObjectWindowUi.Label(window, name, GameLocalization.Text(key), 35f,
                    new Vector2(left,.74f), new Vector2(right,.85f));
                label.alignment = TextAlignmentOptions.Center;
                label.color = new Color(1f,.78f,.30f);
                label.fontStyle = FontStyles.Bold;
            }

            Button CreateItemSlot(string name, float left, float right)
            {
                var slot = DLWObjectWindowUi.Button(window, name, GameLocalization.Text("dlw.spy.manifest.title"),
                    null, new Vector2(left,.35f), new Vector2(right,.73f));
                var icon = new GameObject("ManifestIcon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                icon.transform.SetParent(slot.transform, false);
                DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.08f,.23f), new Vector2(.92f,.96f));
                icon.sprite = manifestSprite;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                DLWMarketUi.SetAnchors(slot.GetComponentInChildren<TMP_Text>().rectTransform,
                    new Vector2(.04f,.03f), new Vector2(.96f,.25f));
                return slot;
            }

            RectTransform CreateEmptySlot(string name, string key, float left, float right)
            {
                var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                image.transform.SetParent(window, false);
                DLWMarketUi.SetAnchors(image.rectTransform, new Vector2(left,.35f), new Vector2(right,.73f));
                DLWPhoneHudStyle.GlassPanel(image, 16f);
                image.raycastTarget = false;
                var label = DLWObjectWindowUi.Label(image.rectTransform, "SlotStatus", GameLocalization.Text(key),
                    30f, new Vector2(.08f,.15f), new Vector2(.92f,.85f));
                label.alignment = TextAlignmentOptions.Center;
                return image.rectTransform;
            }

            IEnumerator LoadItem()
            {
                yield return DLWCharacterCharacteristicsRuntime.LoadSpyManifest(character, value => instanceId = value);
                if (window == null) yield break;
                if (character != DLWOnlineCharacterRosterService.ActiveCharacterId) { Destroy(window.gameObject); yield break; }
                if (string.IsNullOrEmpty(instanceId)) hint.text = GameLocalization.Text("dlw.slums.quest.retry");
                else SetOffer(false);
            }

            void SetOffer(bool offered)
            {
                staged = offered;
                item.gameObject.SetActive(!offered);
                offer.gameObject.SetActive(offered);
                emptyInventory.gameObject.SetActive(offered);
                emptyOffer.gameObject.SetActive(!offered);
                hint.text = GameLocalization.Text(offered ? "dlw.spy.trade.confirm" : "dlw.spy.trade.select");
                confirm.interactable = offered;
            }

            IEnumerator Submit()
            {
                if (!staged || state.recipientId != recipient || character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                    !CanTransferInventoryItem(DLWPersonalItemPresentation.SpyManifestItemId)) yield break;
                confirm.interactable = offer.interactable = false;
                while (reading) yield return null;
                if (window == null || state?.recipientId != recipient ||
                    character != DLWOnlineCharacterRosterService.ActiveCharacterId) yield break;
                yield return Send("transfer", null, instanceId);
                if (window == null) yield break;
                if (state.phase != "courier_contact") Destroy(window.gameObject);
                else
                {
                    hint.text = GameLocalization.Text("dlw.slums.quest.retry");
                    confirm.interactable = offer.interactable = true;
                }
            }
        }

        private IEnumerator Send(string action, string job, string itemInstance = null)
        {
            if (action == "accept" && DLWMissingChildQuest.BlockCollectorQuestAcceptance()) yield break;
            if (reading) yield break;
            string token = ProfileService.GetCurrentSessionToken();
            string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(character)) yield break;
            string previousPhase = state?.phase;
            bool previousCourier = state?.story == false && state.job is "courier_delivery" or "courier_pickup";
            reading = true;
            var requestState = new Request { token = token, characterId = character, action = action, job = job,
                introTransit = true, introInspection = true, introHandoffScene = true, manualCourierTransit = true, claimIntroReward = true,
                instanceId = itemInstance ?? state?.instanceId, recipientId = state?.recipientId, locationId = DLWOrbitalRouteCatalog.ResolveCurrentEntryNode(gameObject.scene.name, PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey, "")) };
            string url = BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, Path + "?characterId=" + UnityWebRequest.EscapeURL(character));
            using var request = action == "status" ? UnityWebRequest.Get(url) : new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, Path), "POST");
            if (action != "status") { request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(requestState))); request.SetRequestHeader("Content-Type", "application/json"); }
            request.downloadHandler = new DownloadHandlerBuffer(); request.timeout = 10;
            BackendEndpoints.ApplyClientVersionHeaders(request); ProfileService.ApplySessionAuthorization(request, token);
            yield return request.SendWebRequest();
            reading = false;
            State next = null; try { next = JsonUtility.FromJson<State>(request.downloadHandler.text); } catch (ArgumentException) { }
            if (character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                token != ProfileService.GetCurrentSessionToken()) yield break;
            if (next?.error == DLWMissingChildQuest.CollectorQuestLocked)
                DLWMissingChildQuest.ShowCollectorQuestLock();
            if (next != null && !string.IsNullOrEmpty(next.phase))
            {
                bool usedQuestCapsule = UsesImperialQuestCapsule;
                if (next.serverUnix > 0) serverClockOffset = next.serverUnix - Time.realtimeSinceStartupAsDouble;
                bool courierExpired = next.outcome == "courier_expired" && Current?.outcome != "courier_expired";
                if ((next.success && action != "status") || courierExpired) DLWScrapPickupFeed.RefreshQuestItems();
                bool unlockedIntelligence = next.intelligenceUnlocked && Current?.intelligenceUnlocked != true;
                bool paidCourierBonus = next.courierBonusPaid && Current?.courierBonusPaid != true;
                if (next.courierRewardReceipt != Current?.courierRewardReceipt)
                {
                    courierVerificationUntil = 0f;
                    courierAdStatus = null;
                    if (next.success && action == "report" && !CourierRewardDismissed(next)) showCourierReward = true;
                }
                if (next.success && token == ProfileService.GetCurrentSessionToken())
                    DLWScrapPickupFeed.ObserveReputation("spies", next.reputation,
                        GameLocalization.Text("dlw.slums.ui.spy_title"), "DynastyLegacy/dlw_spy_guild_reputation_emblem");
                bool courierHandoff = next.success && !next.story && gameObject.scene.name == Residential &&
                    ((action == "contact" && state?.phase == "courier_pickup" && next.recipientId == "lev") ||
                     (action == "transfer" && state?.recipientId == "irina" && next.phase == "report"));
                state = cached = next;
                if (next.success && action == "accept" && previousPhase == "idle" && !next.story &&
                    next.phase != "idle" && next.job is "courier_delivery" or "courier_pickup")
                    PlayCourierNotification(false);
                else if (next.success && action == "report" && previousPhase == "report" &&
                    previousCourier && next.phase == "idle")
                    PlayCourierNotification(true);
                // Reporting a courier run always opens its server-backed reward page,
                // including a retried report whose receipt was already observed by polling.
                if (next.success && action == "report" && previousCourier && next.phase == "idle" &&
                    !string.IsNullOrEmpty(next.courierRewardReceipt) && next.courierRewardSolars > 0 && !CourierRewardDismissed(next))
                {
                    CloseCourierDetails();
                    if (panel == null) BuildPanel(safe);
                    showCourierReward = true;
                    panel.gameObject.SetActive(true);
                    panel.SetAsLastSibling();
                }
                if (next.success && (action == "accept" || action == "transfer" || action == "contact")) DLWCharacterCharacteristicsRuntime.RefreshInventoryIfOpen();
                if (courierExpired)
                {
                    DLWCharacterCharacteristicsRuntime.RefreshInventoryIfOpen();
                    CloseQuestTransfer();
                    if (gameObject.scene.name == Residential) Close();
                }
                cachedCharacter = character;
                if (next.success && next.intelligenceUnlocked && (unlockedIntelligence || paidCourierBonus || action == "report" || action == "train"))
                    StartCoroutine(DLWOnlineCharacterRosterService.Refresh(null));
                if (gameObject.scene.name == Residential && state.handoffDeparturePending && !playingHandoffDeparture)
                {
                    playingHandoffDeparture = true;
                    StartCoroutine(PlayIntroHandoffDeparture());
                }
                if (courierHandoff && !playingHandoffDeparture)
                {
                    playingHandoffDeparture = true;
                    StartCoroutine(PlayCourierHandoffDeparture(character, token));
                }
                if (usedQuestCapsule != UsesImperialQuestCapsule) capsule?.ApplyActiveShipVisual();
                if (!string.IsNullOrEmpty(state.forcedLocation))
                {
                    string destination = state.forcedLocation switch
                    {
                        "12" => Residential,
                        "29" => Prison,
                        "15" => Gate,
                        _ => Guard
                    };
                    if (destination != gameObject.scene.name)
                    {
                        PlayerPrefs.SetString(DynastyOrbitCatalog.SelectedEntryNodeKey, state.forcedLocation);
                        PlayerPrefs.Save();
                        DLWTransitArrivalMemory.Clear();
                        SceneManager.LoadScene(destination);
                        yield break;
                    }
                    if (state.forcedLocation == "12" && state.introInspection)
                        BeginArrivalInspection();
                    else if (state.phase != "prison" && action != "ack")
                    {
                        if (state.forcedLocation == "12") capsule?.SetInitialSpawnPosition(new Vector2(-1100f,-2500f));
                        StartCoroutine(Send("ack", null));
                    }
                }
            }
            else if (next != null) Debug.LogWarning("[SpyContracts] " + next.error);
            RefreshPanel();
        }

        private void CloseQuestTransfer()
        {
            if (transferWindow == null) return;
            transferWindow.gameObject.SetActive(false);
            Destroy(transferWindow.gameObject);
            transferWindow = null;
        }

        private void PlayCourierNotification(bool completed)
        {
            if (AppSettings.I != null && !AppSettings.I.SoundEnabled) return;
            AudioClip clip = global::DownloadedResources.Load<AudioClip>(completed ? "DynastyLegacy/quest_completion" : "DynastyLegacy/forquests");
            if (clip == null) return;
            AudioSource source = GetComponent<AudioSource>();
            if (source == null) source = gameObject.AddComponent<AudioSource>();
            source.spatialBlend = 0f;
            source.PlayOneShot(clip);
        }

        private void Close() { if (panel != null) panel.gameObject.SetActive(false); }

        private void OnDestroy()
        {
            if (active == this) active = null;
        }
    }

    internal sealed class DLWQuestTransferDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private RectTransform window, dropArea;
        private Image preview;
        private Sprite sprite;
        private Button source;
        private Action moveItem;
        private int pointerId;

        internal void Configure(RectTransform window, RectTransform dropArea, Sprite sprite, Action moveItem)
        {
            this.window = window;
            this.dropArea = dropArea;
            this.sprite = sprite;
            this.moveItem = moveItem;
            source = GetComponent<Button>();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (preview != null || window == null || source == null || !source.IsInteractable() ||
                eventData.button != PointerEventData.InputButton.Left) return;
            eventData.eligibleForClick = false;
            pointerId = eventData.pointerId;
            preview = new GameObject("DraggedManifest", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            preview.transform.SetParent(window, false);
            preview.rectTransform.anchorMin = preview.rectTransform.anchorMax = window.pivot;
            preview.rectTransform.sizeDelta = Vector2.one * 126f;
            preview.raycastTarget = false;
            preview.sprite = sprite;
            preview.preserveAspect = true;
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (preview == null || pointerId != eventData.pointerId) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(window, eventData.position,
                    eventData.pressEventCamera, out Vector2 position))
                preview.rectTransform.anchoredPosition = position;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (preview == null || pointerId != eventData.pointerId) return;
            ClearPreview();
            if (source.IsInteractable() && dropArea != null &&
                RectTransformUtility.RectangleContainsScreenPoint(dropArea, eventData.position, eventData.pressEventCamera))
                moveItem?.Invoke();
        }

        private void ClearPreview()
        {
            if (preview != null) Destroy(preview.gameObject);
            preview = null;
        }

        private void OnDisable() => ClearPreview();
    }
}
