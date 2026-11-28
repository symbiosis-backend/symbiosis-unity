using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MahjongGame.Cosmic
{
    [Serializable]
    internal sealed class DLWOnlineCharacterRecord
    {
        public DLWCharacterAptitudes aptitudes;
        public string characterId;
        public string kind;
        public string nickname;
        public string role;
        public string rank;
        public bool slumsResidence;
        public bool customIdentity;
        public int interfaceTutorialGuide;
        public bool cargoScannerUnlocked;
        public int level;
        public string portraitId;
        public string backgroundId;
        public string frameId;
        public string gender;
        public string ageStage, guardianId;
        public long adultAtUnix;
        public int age;
        public bool controllable;
        public string homeLocationId;
        public string homeSceneName;
        public string locationId;
        public string sceneName;
        public float x;
        public float y;
        public float facing;
        public string activityState;
        public string busyReason;
        public bool isBusy;
        public string contractPhase;
        public string contractSectorId;
        public string contractWorkType;
        public string visualMode;
        public string vehicleType;
        public long returnEndsUnix;
        // Server-owned mastery and XP, isolated per character.
        public DLWProfessionSkillProgress[] professionSkills;
    }

    internal static class DLWCharacterControlTransfer
    {
        private static string pendingScene = string.Empty;
        private static Vector2 pendingPosition;
        private static bool pendingObserverMode;
        private static string pendingVehicleType = string.Empty;
        private static string pendingContractSectorId = string.Empty;
        private static string pendingContractWorkType = string.Empty;
        private static string pendingContractPhase = string.Empty;
        private static bool pendingEchoArrival;
        private static bool pending;

        internal static bool Begin(DLWOnlineCharacterRecord character, out string error,
            bool echoArrival = false, bool useDoors = false)
        {
            error = string.Empty;
            if (DLWFamilyPresentation.IsChild(character))
            { error = "Ребёнок находится под опекой и не управляет кораблём."; return false; }
            if (character == null || string.IsNullOrWhiteSpace(character.sceneName))
            {
                error = "Сервер не вернул местонахождение персонажа.";
                return false;
            }
            if (!Application.CanStreamedLevelBeLoaded(character.sceneName))
            {
                error = "Сцена персонажа отсутствует в сборке: " + character.sceneName;
                return false;
            }

            pendingScene = character.sceneName;
            pendingPosition = new Vector2(character.x, character.y);
            pendingObserverMode = character.busyReason == "imperial-contract" || character.busyReason == "social" || character.busyReason == "selfcare";
            pendingVehicleType = character.vehicleType ?? string.Empty;
            pendingContractSectorId = character.contractSectorId ?? string.Empty;
            pendingContractWorkType = character.contractWorkType ?? string.Empty;
            pendingContractPhase = character.contractPhase ?? string.Empty;
            pendingEchoArrival = echoArrival;
            pending = true;
            if (string.Equals(SceneManager.GetActiveScene().name, pendingScene, StringComparison.Ordinal))
            {
                DLWPlayerCapsuleController capsule = UnityEngine.Object.FindAnyObjectByType<DLWPlayerCapsuleController>();
                return TryApply(pendingScene, capsule);
            }
            DLWTransitArrivalMemory.Clear();
            // Startup character selection uses a full black fade; no airlock leaves.
            if (!useDoors || !EntryMainTransitionFx.TryPlayBlackFade(pendingScene))
                SceneManager.LoadScene(pendingScene);
            return true;
        }

        internal static bool TryApply(string sceneName, DLWPlayerCapsuleController capsule)
        {
            if (!pending || capsule == null ||
                !string.Equals(sceneName, pendingScene, StringComparison.Ordinal)) return false;
            capsule.HoldPosition();
            capsule.ApplyServerPositionCorrection(pendingPosition, true);
            capsule.SetContractObserverMode(pendingObserverMode, pendingVehicleType,
                pendingContractSectorId, pendingContractWorkType, pendingContractPhase);
            if (pendingEchoArrival)
                DLWEchoPortalVisualRegistry.PlayLocalArrival(capsule);
            pending = false;
            pendingScene = string.Empty;
            pendingObserverMode = false;
            pendingVehicleType = string.Empty;
            pendingContractSectorId = string.Empty;
            pendingContractWorkType = string.Empty;
            pendingContractPhase = string.Empty;
            pendingEchoArrival = false;
            DLWOnlineWorldRuntime.NotifyLocalCharacterSelectionChanged();
            return true;
        }
    }

    [Serializable]
    internal sealed class DLWOnlineCharacterRosterResponse
    {
        public bool success;
        public bool needsInitialCharacter;
        public string error;
        public string activeCharacterId;
        public long revision;
        public DLWOnlineCharacterRecord[] characters;
    }

    [Serializable]
    internal sealed class DLWOnlineCharacterSelectionRequest
    {
        public string token;
        public string characterId;
    }

    internal static class DLWOnlineCharacterRosterService
    {
        private const string RosterPath = "/dynasty/world/characters";
        private const string SelectPath = "/dynasty/world/characters/select";
        private static DLWOnlineCharacterRosterResponse snapshot;
        private static string snapshotSession;
        private static long requestGeneration;
        private static bool selectionInFlight;

        internal static event Action Changed;
        internal static event Action ProgressChanged;
        internal static bool HasSnapshot => snapshot != null && snapshot.success &&
            snapshotSession == ProfileService.GetCurrentSessionToken();
        internal static string ActiveCharacterId => HasSnapshot ? snapshot.activeCharacterId : string.Empty;
        internal static bool NeedsInitialCharacter => HasSnapshot && snapshot.needsInitialCharacter;
        internal static IReadOnlyList<DLWOnlineCharacterRecord> Characters =>
            HasSnapshot && snapshot.characters != null ? snapshot.characters : Array.Empty<DLWOnlineCharacterRecord>();

        internal static bool TryGetActive(out DLWOnlineCharacterRecord character)
        {
            character = null;
            if (!HasSnapshot || snapshot.characters == null)
                return false;
            for (int i = 0; i < snapshot.characters.Length; i++)
            {
                DLWOnlineCharacterRecord candidate = snapshot.characters[i];
                if (candidate != null && string.Equals(candidate.characterId,
                        snapshot.activeCharacterId, StringComparison.Ordinal))
                {
                    character = candidate;
                    return true;
                }
            }
            return false;
        }

        internal static IEnumerator Refresh(Action<bool, string> completed)
        {
            if (selectionInFlight) { completed?.Invoke(false, "character-selection-in-flight"); yield break; }
            long generation = ++requestGeneration;
            string authenticationError = string.Empty;
            const int maxTransportRetries = 3;
            int transportRetries = 0;
            bool attemptedSessionRecovery = false;
            while (true)
            {
                string requestSession = ProfileService.GetCurrentSessionToken();
                string url = BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, RosterPath + "?initialCharacter=1");
                using UnityWebRequest request = UnityWebRequest.Get(url);
                BackendEndpoints.ApplyClientVersionHeaders(request);
                ProfileService.ApplySessionAuthorization(request, requestSession);
                request.timeout = 8;
                long requestStarted = global::Dynasty.Legacy.DLWRequestTimingDiagnostics.Begin();
                yield return request.SendWebRequest();
                global::Dynasty.Legacy.DLWRequestTimingDiagnostics.End(RosterPath, requestStarted, request);

                if (generation != requestGeneration || requestSession != ProfileService.GetCurrentSessionToken())
                {
                    completed?.Invoke(false, "character-roster-superseded");
                    yield break;
                }

                bool attemptSucceeded = false;
                string attemptError = string.Empty;
                Complete(request, (success, error) =>
                {
                    attemptSucceeded = success;
                    attemptError = error;
                }, generation, requestSession);
                if (attemptSucceeded)
                {
                    completed?.Invoke(true, string.Empty);
                    yield break;
                }

                if (transportRetries < maxTransportRetries && (request.result == UnityWebRequest.Result.ConnectionError ||
                    request.responseCode >= 500))
                {
                    yield return new WaitForSecondsRealtime(1 << transportRetries++);
                    if (generation != requestGeneration || requestSession != ProfileService.GetCurrentSessionToken())
                    {
                        completed?.Invoke(false, "stale-response");
                        yield break;
                    }
                    continue;
                }

                if (!attemptedSessionRecovery && ProfileService.IsSessionAuthenticationError(attemptError) &&
                    ProfileService.I != null)
                {
                    attemptedSessionRecovery = true;
                    authenticationError = attemptError;
                    bool recovered = false;
                    yield return ProfileService.I.RecoverServerSession(requestSession,
                        (success, _) => recovered = success);
                    if (recovered)
                        continue;
                }

                completed?.Invoke(false, !string.IsNullOrWhiteSpace(authenticationError)
                    ? authenticationError : attemptError);
                yield break;
            }
        }

        [Serializable]
        private sealed class InitialIdentity
        {
            public string nickname;
            public string portraitId;
            public string biography;
            public int tutorialGuide;
        }

        internal static IEnumerator CreateInitial(string nickname, string portraitId, string biography, Action<bool, string> completed)
        {
            string session = ProfileService.GetCurrentSessionToken();
            string url = BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, RosterPath + "/create");
            using var request = new UnityWebRequest(url, "POST");
            string playerId = ProfileService.I?.Current?.PublicPlayerId;
            int tutorialGuide = PlayerPrefs.GetInt("DynastyLegacy.Guide." + playerId, 1) == 2 ? 2 : 1;
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(
                new InitialIdentity { nickname = nickname, portraitId = portraitId, biography = biography,
                    tutorialGuide = tutorialGuide })));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, session);
            request.timeout = 12;
            yield return request.SendWebRequest();
            if (session != ProfileService.GetCurrentSessionToken())
            {
                completed(false, "invalid-session");
                yield break;
            }
            if (BackendEndpoints.RequestFailed(request))
            {
                completed(false, "character-create-failed");
                yield break;
            }
            yield return Refresh(completed);
        }

        internal static IEnumerator Select(string characterId, Action<bool, string> completed)
        {
            if (selectionInFlight) { completed?.Invoke(false, "character-selection-in-flight"); yield break; }
            selectionInFlight = true;
            try
            {
            long generation = ++requestGeneration;
            string requestSession = ProfileService.GetCurrentSessionToken();
            DLWOnlineCharacterSelectionRequest payload = new DLWOnlineCharacterSelectionRequest
            {
                token = ProfileService.GetCurrentSessionToken(),
                characterId = characterId
            };
            string url = BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, SelectPath);
            using UnityWebRequest request = new UnityWebRequest(url, "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, ProfileService.GetCurrentSessionToken());
            request.timeout = 8;
            long requestStarted = global::Dynasty.Legacy.DLWRequestTimingDiagnostics.Begin();
            yield return request.SendWebRequest();
            global::Dynasty.Legacy.DLWRequestTimingDiagnostics.End(SelectPath, requestStarted, request);
            Complete(request, completed, generation, requestSession);
            }
            finally { selectionInFlight = false; }
        }

        internal static void ApplyProfessionProgress(string characterId, DLWProfessionSkillProgress progress,
            string requestSession)
        {
            if (requestSession != ProfileService.GetCurrentSessionToken() || progress == null ||
                !TryGetActive(out var character) || character.characterId != characterId) return;
            var entries = character.professionSkills ?? Array.Empty<DLWProfessionSkillProgress>();
            for (int i = 0; i < entries.Length; i++)
            {
                var old = entries[i];
                if (old == null || old.skillId != progress.skillId) continue;
                if (old.revision > progress.revision || (old.revision == progress.revision &&
                    old.mastery == progress.mastery && old.xp == progress.xp &&
                    old.nextPointXp == progress.nextPointXp && old.connected == progress.connected && old.unlocked == progress.unlocked)) return;
                entries[i] = progress;
                ProgressChanged?.Invoke();
                return;
            }
            Array.Resize(ref entries, entries.Length + 1);
            entries[entries.Length - 1] = progress;
            character.professionSkills = entries;
            ProgressChanged?.Invoke();
        }

        private static void Complete(UnityWebRequest request, Action<bool, string> completed,
            long generation, string requestSession)
        {
            if (generation != requestGeneration || requestSession != ProfileService.GetCurrentSessionToken())
            { completed?.Invoke(false, "character-roster-superseded"); return; }
            DLWOnlineCharacterRosterResponse response = null;
            string json = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;
            if (!string.IsNullOrWhiteSpace(json))
            {
                try { response = JsonUtility.FromJson<DLWOnlineCharacterRosterResponse>(json); }
                catch (ArgumentException) { }
            }
            bool success = !BackendEndpoints.RequestFailed(request) && response != null && response.success;
            if (success)
            {
                response.characters ??= Array.Empty<DLWOnlineCharacterRecord>();
                // A GET started before a practice result must not roll its newer mastery back.
                if (HasSnapshot)
                    foreach (var incoming in response.characters)
                        foreach (var previous in snapshot.characters ?? Array.Empty<DLWOnlineCharacterRecord>())
                        {
                            if (incoming == null || previous == null || incoming.characterId != previous.characterId ||
                                previous.professionSkills == null) continue;
                            var merged = new List<DLWProfessionSkillProgress>(incoming.professionSkills ??
                                Array.Empty<DLWProfessionSkillProgress>());
                            foreach (var old in previous.professionSkills)
                            {
                                if (old == null) continue;
                                int index = merged.FindIndex(value => value != null && value.skillId == old.skillId);
                                if (index < 0) merged.Add(old);
                                else if (merged[index].revision < old.revision) merged[index] = old;
                            }
                            incoming.professionSkills = merged.ToArray();
                        }
                snapshot = response;
                snapshotSession = requestSession;
                Changed?.Invoke();
                completed?.Invoke(true, string.Empty);
                return;
            }
            string error = response != null && !string.IsNullOrWhiteSpace(response.error)
                ? response.error : request.error;
            completed?.Invoke(false, string.IsNullOrWhiteSpace(error)
                ? "character-roster-unavailable" : error);
        }
    }

    [Serializable]
    internal sealed class DLWCharacterRelationshipRecord
    {
        public string characterId;
        public string nickname;
        public string kind;
        public string role;
        public int score;
    }

    [Serializable]
    internal sealed class DLWCharacterRelationshipsResponse
    {
        public bool success;
        public string error;
        public DLWOnlineCharacterRecord character;
        public DLWCharacterRelationshipRecord[] relationships;
    }

    internal static class DLWCharacterRelationshipsService
    {
        internal static IEnumerator Fetch(string characterId, Action<DLWCharacterRelationshipsResponse> completed)
        {
            string path = "/dynasty/world/characters/" + UnityWebRequest.EscapeURL(characterId) + "/relationships";
            using UnityWebRequest request = UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path));
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, ProfileService.GetCurrentSessionToken());
            request.timeout = 8;
            yield return request.SendWebRequest();
            DLWCharacterRelationshipsResponse response = null;
            try
            {
                if (request.downloadHandler != null && !string.IsNullOrWhiteSpace(request.downloadHandler.text))
                    response = JsonUtility.FromJson<DLWCharacterRelationshipsResponse>(request.downloadHandler.text);
            }
            catch (ArgumentException) { }
            if (BackendEndpoints.RequestFailed(request) || response == null || !response.success ||
                response.character == null || !string.Equals(response.character.characterId, characterId, StringComparison.Ordinal) ||
                response.relationships == null)
                response = new DLWCharacterRelationshipsResponse { success = false, error = response?.error ?? "character-relationships-unavailable" };
            completed?.Invoke(response);
        }
    }

    [Serializable]
    internal sealed class DLWCharacterSocialTarget
    {
        public string characterId, nickname, reason;
        public bool canTalk;
        public int cooldownSeconds;
    }

    [Serializable]
    internal sealed class DLWCharacterSocialActivity
    {
        public string sourceCharacterId, targetCharacterId, phase, transactionId;
        public float remainingSeconds, durationSeconds;
        public double endsAtUnix, talkStartsAtUnix, approachEndsAtUnix, talkEndsAtUnix;
    }

    [Serializable]
    internal sealed class DLWCharacterSocialResponse
    {
        public bool success;
        public string error, characterId, targetCharacterId;
        public DLWCharacterSocialTarget[] targets;
        public DLWCharacterSocialActivity currentActivity;
        public bool cancelled;
        public bool HasCurrentActivity => success && currentActivity != null &&
            !string.IsNullOrWhiteSpace(currentActivity.transactionId) &&
            !string.IsNullOrWhiteSpace(currentActivity.sourceCharacterId) &&
            !string.IsNullOrWhiteSpace(currentActivity.targetCharacterId) &&
            (currentActivity.phase == "approach" || currentActivity.phase == "talk");
    }

    [Serializable]
    internal sealed class DLWCharacterSocialRequest
    {
        public string targetCharacterId, transactionId;
    }

    internal static class DLWCharacterSocialService
    {
        internal static IEnumerator Send(string characterId, string targetId, string transactionId,
            Action<DLWCharacterSocialResponse> completed, bool cancel = false)
        {
            string requestSessionToken = ProfileService.GetCurrentSessionToken();
            bool talk = targetId != null;
            string path = "/dynasty/world/characters/" + UnityWebRequest.EscapeURL(characterId) +
                (cancel ? "/social/cancel" : talk ? "/social/talk" : "/social");
            using var request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path), talk || cancel ? "POST" : "GET");
            request.downloadHandler = new DownloadHandlerBuffer();
            if (talk || cancel)
            {
                request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(
                    new DLWCharacterSocialRequest { targetCharacterId = targetId, transactionId = transactionId })));
                request.SetRequestHeader("Content-Type", "application/json");
            }
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, requestSessionToken);
            request.timeout = 8;
            yield return request.SendWebRequest();
            DLWCharacterSocialResponse response = null;
            try { response = JsonUtility.FromJson<DLWCharacterSocialResponse>(request.downloadHandler.text); }
            catch (ArgumentException) { }
            if (!string.Equals(requestSessionToken, ProfileService.GetCurrentSessionToken(), StringComparison.Ordinal))
                response = new DLWCharacterSocialResponse { error = "invalid-session" };
            if (BackendEndpoints.RequestFailed(request) || response == null || !response.success ||
                response.characterId != characterId || (!cancel && (talk ? response.targetCharacterId != targetId : response.targets == null)))
                response = new DLWCharacterSocialResponse { error = response?.error ?? "social-unavailable" };
            if (!response.HasCurrentActivity) response.currentActivity = null;
            completed(response);
        }
    }

    [Serializable]
    internal sealed class DLWCharacterNeedRecord
    {
        public string needId;
        public int value;
        public int maximum;
        public float decayPerHour;
    }

    [Serializable]
    internal sealed class DLWCharacterHousingRecord
    {
        public string kind;
        public bool verified;
        public int moodPenalty;
    }

    [Serializable]
    internal sealed class DLWCharacterComfortRecord
    {
        public string setting;
        public int target;
    }

    [Serializable]
    internal sealed class DLWCharacterMoodRecord
    {
        public bool verified;
        public float value;
        public DLWCharacterMoodConsequences consequences;
    }

    [Serializable]
    internal sealed class DLWCharacterMoodConsequences
    {
        public string severity;
        public int moodPenalty;
        public float physicalEfficiency;
        public float pilotingEfficiency;
    }

    [Serializable]
    internal sealed class DLWCharacterNeedsResponse
    {
        public bool success;
        public string error;
        public DLWOnlineCharacterRecord character;
        public DLWCharacterNeedRecord[] needs;
        public int livingConditionsVersion;
        public int needBalanceVersion;
        public DLWCharacterHousingRecord housing;
        public DLWCharacterComfortRecord comfort;
        public DLWCharacterMoodRecord mood;
        public DLWCharacterEfficiencySnapshot efficiency;
    }

    internal static class DLWCharacterNeedsService
    {
        internal static readonly string[] Ids = { "food", "rest", "social", "recreation", "comfort", "hygiene", "safety", "privacy" };
        internal static readonly string[] Titles = { "Питание", "Сон и отдых", "Общение", "Досуг", "Комфорт", "Гигиена", "Безопасность", "Личное пространство" };

        internal static IEnumerator Fetch(string characterId, Action<DLWCharacterNeedsResponse> completed)
        {
            string requestSessionToken = ProfileService.GetCurrentSessionToken();
            string path = "/dynasty/world/characters/" + UnityWebRequest.EscapeURL(characterId) + "/needs";
            using UnityWebRequest request = UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path));
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, requestSessionToken);
            request.timeout = 8;
            yield return request.SendWebRequest();
            DLWCharacterNeedsResponse response = null;
            try
            {
                if (request.downloadHandler != null && !string.IsNullOrWhiteSpace(request.downloadHandler.text))
                    response = JsonUtility.FromJson<DLWCharacterNeedsResponse>(request.downloadHandler.text);
            }
            catch (ArgumentException) { }
            bool valid = !BackendEndpoints.RequestFailed(request) && response != null && response.success &&
                response.character != null && response.character.characterId == characterId && response.needs != null &&
                response.needs.Length == Ids.Length;
            if (valid)
            {
                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (var need in response.needs)
                    if (need == null || Array.IndexOf(Ids, need.needId) < 0 || !seen.Add(need.needId) ||
                        need.maximum != 100 || need.value < 0 || need.value > 100 ||
                        (response.needBalanceVersion >= 1 && (float.IsNaN(need.decayPerHour) ||
                            float.IsInfinity(need.decayPerHour) || need.decayPerHour < 0f))) { valid = false; break; }
            }
            if (valid && response.efficiency != null && string.Equals(characterId,
                    DLWOnlineCharacterRosterService.ActiveCharacterId, StringComparison.Ordinal))
                DLWCharacterEfficiencyService.Apply(response.efficiency, requestSessionToken);
            completed?.Invoke(valid ? response : new DLWCharacterNeedsResponse {
                success = false, error = response?.error ?? "character-needs-unavailable" });
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWCharacterSwitcherRuntime : MonoBehaviour
    {
        internal const string StartupSelectionPreferenceKey = "DynastyLegacy.RequireCharacterSelection";
        private static DLWCharacterSwitcherRuntime startupPicker;
        private static DLWCharacterSwitcherRuntime hostedPicker;
        internal static bool IsStartupSelectionPending(Scene scene) =>
            startupPicker != null && startupPicker.isActiveAndEnabled && startupPicker.startupSelectionRequired &&
            startupPicker.gameObject.scene == scene;
        private RectTransform uiRoot;
        private RectTransform listContent;
        private GameObject window;
        private GameObject characterSectionWindow;
        private bool restoreRosterAfterSection;
        private int characterSectionGeneration;
        private int relationshipsRequestGeneration;
        private bool socialActionInFlight;
        private int socialOperationVersion;
        private sealed class RelationshipRowView
        {
            internal string TargetId;
            internal Image Root, Progress;
            internal LayoutElement Size;
            internal Button Talk, Cancel;
            internal TMP_Text TalkLabel, Availability, Opinion;
            internal GameObject Track;
            internal DLWCharacterSocialActivity Activity;
            internal float ReceivedAt;
        }
        private RectTransform relationshipRowsBody;
        private readonly List<RelationshipRowView> relationshipRowViews = new List<RelationshipRowView>();
        private readonly Dictionary<string, string> socialTransactions = new Dictionary<string, string>();
        private int needsRequestGeneration;
        // Keep a confirmed snapshot visible while a manual refresh is in progress or fails.
        // Self-care commonly updates world state while an outing is active, so replacing a
        // useful screen with a transient transport error is especially confusing here.
        private readonly Dictionary<string, DLWCharacterNeedsResponse> needsSnapshots =
            new Dictionary<string, DLWCharacterNeedsResponse>();
        private string needsSnapshotSession;
        private readonly Dictionary<string, Button> moodButtons = new Dictionary<string, Button>();
        private readonly Dictionary<string, int> moodVersions = new Dictionary<string, int>();
        private Button closeButton;
        private Button reauthenticateButton;
        private TMP_Text titleText;
        private TMP_Text hintText;
        private Button refreshRosterButton;
        private TMP_Text statusText;
        private TMP_Text launcherText;
        private bool requestInFlight;
        private bool startupSelectionRequired;
        private bool selectionInFlight;
        private GridLayoutGroup characterGrid;
        private GameObject initialCharacterPanel;
        private ScrollRect characterScroll;
        private Coroutine characterLayoutRefresh;
        private Vector2 gridViewportSize;
        private bool hostedStartupPicker;
        private bool runtimeStarted;
        private bool hostedTransitionInFlight;
        private Action hostedClosed;
        private bool startupListMode;
        private int startupPage;
        private RectTransform startupPager;
        private TMP_Text startupPageLabel;
        private Button startupPreviousPage;
        private Button startupNextPage;
        private Button startupListModeButton;

        internal static bool OpenFromMainMenu(RectTransform host, Action closed)
        {
            if (host == null) return false;
            if (hostedPicker == null)
            {
                GameObject rootObject = new GameObject("HostedCharacterSelection",
                    typeof(RectTransform), typeof(CanvasGroup));
                rootObject.SetActive(false);
                RectTransform root = rootObject.GetComponent<RectTransform>();
                root.SetParent(host, false);
                Stretch(root);
                hostedPicker = rootObject.AddComponent<DLWCharacterSwitcherRuntime>();
                hostedPicker.uiRoot = root;
                hostedPicker.hostedStartupPicker = true;
                hostedPicker.startupSelectionRequired = true;
                startupPicker = hostedPicker;
                hostedPicker.BuildWindow();
            }
            else if (hostedPicker.transform.parent != host)
            {
                hostedPicker.transform.SetParent(host, false);
                Stretch((RectTransform)hostedPicker.transform);
            }
            if (hostedPicker.hostedTransitionInFlight || hostedPicker.gameObject.activeSelf)
                return false;
            hostedPicker.hostedClosed = closed;
            hostedPicker.gameObject.SetActive(true);
            if (hostedPicker.runtimeStarted)
                hostedPicker.Open();
            return true;
        }

        internal static void Create(RectTransform safeArea)
        {
            if (safeArea == null || safeArea.GetComponent<DLWCharacterSwitcherRuntime>() != null)
                return;
            DLWCharacterSwitcherRuntime runtime = safeArea.gameObject.AddComponent<DLWCharacterSwitcherRuntime>();
            runtime.uiRoot = safeArea;
            runtime.BuildLauncher();
            runtime.BuildWindow();
        }

        internal static void CreateStartup(RectTransform safeArea)
        {
            if (safeArea == null || safeArea.GetComponent<DLWCharacterSwitcherRuntime>() != null)
                return;
            DLWCharacterSwitcherRuntime runtime = safeArea.gameObject.AddComponent<DLWCharacterSwitcherRuntime>();
            runtime.uiRoot = safeArea;
            runtime.startupSelectionRequired = true;
            startupPicker = runtime;
            runtime.BuildWindow();
        }

        private void OnEnable()
        {
            DLWCharacterQuickSlotsRuntime.Ready += RegisterQuickActions;
            GameCharacterProfileStore.Changed += OnCharactersChanged;
            DLWOnlineCharacterRosterService.Changed += OnOnlineRosterChanged;
        }

        private void OnDisable()
        {
            // Unity stops coroutines when this host is deactivated. Keep the receipt ID,
            // but release the local request latch so reopening can reconcile/retry it.
            socialActionInFlight = false;
            socialOperationVersion++;
            CloseCharacterSectionWithoutRestore();
            DLWCharacterQuickSlotsRuntime.Ready -= RegisterQuickActions;
            GameCharacterProfileStore.Changed -= OnCharactersChanged;
            DLWOnlineCharacterRosterService.Changed -= OnOnlineRosterChanged;
        }

        private void OnDestroy()
        {
            // Sector 34 hosts the fullscreen roster on the root canvas. It is no
            // longer a child of this HUD owner, so explicitly remove it (and any
            // guarded subpage) when the owner scene/UI is torn down.
            CloseQuickCharacter();
            characterSectionGeneration++;
            if (characterSectionWindow != null) Destroy(characterSectionWindow);
            characterSectionWindow = null;
            if (window != null) Destroy(window);
            window = null;
            if (startupPicker == this) startupPicker = null;
            if (hostedPicker == this) hostedPicker = null;
        }

        private void Start()
        {
            runtimeStarted = true;
            if (startupSelectionRequired)
            {
                titleText.text = GameLocalization.Text("dlw.identity.select");
                hintText.text = GameLocalization.Text("dlw.identity.select_hint");
                closeButton.interactable = true;
                closeButton.GetComponentInChildren<TMP_Text>(true).text = "×";
                Open();
                return;
            }
            RefreshOnlineRoster(false);
            RegisterQuickActions();
        }

        private void RegisterQuickActions()
        {
            if (startupSelectionRequired) return;
            DLWCharacterQuickSlotsRuntime.RegisterAction("character-inventory", GameLocalization.Text("dlw.hud.inventory"), "backpack", () =>
            {
                if (DLWOnlineCharacterRosterService.TryGetActive(out var active))
                    DLWCharacterCharacteristicsRuntime.Open(uiRoot, active, true);
            });
            foreach (var character in DLWOnlineCharacterRosterService.Characters)
            {
                if (character == null || !character.controllable || DLWFamilyPresentation.IsChild(character)) continue;
                string id = character.characterId;
                ResolveQuickAppearance(character, out string portrait, out string frame, out string background);
                DLWCharacterQuickSlotsRuntime.RegisterAction("character:" + id, character.nickname, "profile", () =>
                {
                    if (id == DLWOnlineCharacterRosterService.ActiveCharacterId)
                        OpenNeedsForActiveShortcut(character);
                    else OpenQuickCharacter(character);
                }, ProfileAvatarBuilderCatalog.GetPortraitSprite(portrait),
                    ProfileAvatarBuilderCatalog.GetFrameSprite(frame),
                    ProfileAvatarBuilderCatalog.GetBackgroundSprite(background));
            }
        }

        private void OpenNeedsForActiveShortcut(DLWOnlineCharacterRecord character)
        {
            OpenCharacterSection(character.characterId, character.nickname, "Needs", GameLocalization.Text("dlw.roster.needs"));
        }

        internal static void ResolveQuickAppearance(DLWOnlineCharacterRecord character,
            out string portrait, out string frame, out string background)
        {
            var local = GameCharacterProfileStore.Current;
            bool owner = !character.customIdentity && string.Equals(character.kind, "player", StringComparison.OrdinalIgnoreCase);
            portrait = ProfileAvatarBuilderCatalog.ResolvePortraitId(owner && local != null &&
                !string.IsNullOrEmpty(local.PortraitId) ? local.PortraitId : character.portraitId);
            frame = ProfileAvatarBuilderCatalog.ResolveFrameId(owner && local != null &&
                !string.IsNullOrEmpty(local.FrameId) ? local.FrameId : character.frameId);
            background = ProfileAvatarBuilderCatalog.ResolveBackgroundId(owner && local != null &&
                !string.IsNullOrEmpty(local.BackgroundId) ? local.BackgroundId : character.backgroundId);
        }

        private GameObject quickCharacterPopup;
        private RectTransform rendezvousWaypoint;
        private DLWPlayerCapsuleController rendezvousCapsule;
        private static string rendezvousTargetId, rendezvousPilotId;
        private static int rendezvousRouteSerial;

        private static bool StartupCancelPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Escape);
#else
            return false;
#endif
        }

        private void Update()
        {
            if (hostedStartupPicker && window != null && window.activeSelf &&
                !hostedTransitionInFlight && StartupCancelPressed())
            {
                Close();
                return;
            }
            if (rendezvousWaypoint != null &&
                (rendezvousCapsule == null || !rendezvousCapsule.IsAutoNavigating))
                Destroy(rendezvousWaypoint.gameObject);

            if (startupSelectionRequired || rendezvousRouteSerial == 0 ||
                !DLWOnlineWorldRuntime.CanUseServerWorld) return;
            if (DLWGlobalNavigationService.ActiveRouteSerial == rendezvousRouteSerial) return;
            string targetId = rendezvousTargetId;
            string pilotId = rendezvousPilotId;
            bool arrived = DLWGlobalNavigationService.CompletedRouteSerial == rendezvousRouteSerial;
            rendezvousRouteSerial = 0;
            rendezvousTargetId = rendezvousPilotId = null;
            if (arrived && pilotId == DLWOnlineCharacterRosterService.ActiveCharacterId)
                StartCoroutine(NavigateToCharacter(targetId, null, false));
        }

        private void CloseQuickCharacter()
        {
            if (quickCharacterPopup == null) return;
            quickCharacterPopup.SetActive(false);
            Destroy(quickCharacterPopup);
            quickCharacterPopup = null;
        }

        private void OpenQuickCharacter(DLWOnlineCharacterRecord character)
        {
            CloseQuickCharacter();
            var dismiss = CreateImage(uiRoot, "QuickCharacterDismiss", Color.clear);
            quickCharacterPopup = dismiss.gameObject;
            Stretch(dismiss.rectTransform);
            dismiss.raycastTarget = true;
            dismiss.gameObject.AddComponent<Button>().onClick.AddListener(CloseQuickCharacter);
            var panel = CreatePanel(dismiss.transform, "QuickCharacterCard", new Color(.025f,.06f,.08f,.98f),
                new Color(.8f,.65f,.3f));
            bool canRendezvous = character.characterId != DLWOnlineCharacterRosterService.ActiveCharacterId;
            SetAnchors(panel.rectTransform, new Vector2(.32f,canRendezvous ? .52f : .61f), new Vector2(.68f,.85f));
            panel.raycastTarget = true;
            // Consume clicks inside the card rather than forwarding them to dismiss.
            panel.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
            var name = CreateText(panel.transform, "Name", character.nickname, 28f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(name.rectTransform, new Vector2(.05f,canRendezvous ? .69f : .52f), new Vector2(.95f,.94f));
            name.enableAutoSizing = true; name.fontSizeMin = 14f; name.fontSizeMax = 28f;
            var select = CreateButton(panel.transform, "SwitchCharacter", GameLocalization.Text("dlw.roster.switch"),
                new Color(.04f,.12f,.15f,1f), new Color(.5f,.88f,.94f), 24f);
            SetAnchors(select.image.rectTransform, new Vector2(.08f,canRendezvous ? .39f : .08f),
                new Vector2(.92f,canRendezvous ? .67f : .47f));
            string id = character.characterId;
            select.onClick.AddListener(() => { CloseQuickCharacter(); SelectCharacter(id, true); });
            if (!canRendezvous) return;
            var fly = CreateButton(panel.transform, "FlyToCharacter", "ЛЕТЕТЬ К ПЕРСОНАЖУ",
                new Color(.04f,.12f,.15f,1f), new Color(.5f,.88f,.94f), 22f);
            SetAnchors(fly.image.rectTransform, new Vector2(.08f,.08f), new Vector2(.92f,.35f));
            fly.onClick.AddListener(() =>
            {
                fly.interactable = false;
                StartCoroutine(NavigateToCharacter(id, fly, true));
            });
        }

        private IEnumerator NavigateToCharacter(string targetId, Button button, bool allowSectorRoute)
        {
            string pilotId = DLWOnlineCharacterRosterService.ActiveCharacterId;
            bool refreshed = false;
            yield return DLWOnlineCharacterRosterService.Refresh((success, _) => refreshed = success);
            if (allowSectorRoute && (button == null || !button.gameObject.activeInHierarchy)) yield break;
            if (refreshed && pilotId == DLWOnlineCharacterRosterService.ActiveCharacterId &&
                TryNavigateToCharacter(targetId, pilotId, allowSectorRoute))
            {
                CloseQuickCharacter();
                yield break;
            }
            if (button != null)
            {
                button.interactable = true;
                button.GetComponentInChildren<TMP_Text>().text = "МАРШРУТ НЕДОСТУПЕН · ПОВТОРИТЬ";
            }
        }

        private bool TryNavigateToCharacter(string targetId, string pilotId, bool allowSectorRoute)
        {
            if (!DLWOnlineWorldRuntime.CanUseServerWorld || DLWOnlineWorldRuntime.IsObservingContract ||
                string.IsNullOrEmpty(pilotId) || targetId == pilotId) return false;
            DLWOnlineCharacterRecord target = null;
            foreach (var character in DLWOnlineCharacterRosterService.Characters)
                if (character?.characterId == targetId) { target = character; break; }
            var capsule = FindAnyObjectByType<DLWPlayerCapsuleController>();
            if (target == null || capsule == null || capsule.IsMovementLocked ||
                string.IsNullOrEmpty(target.sceneName) || string.IsNullOrEmpty(target.locationId)) return false;
            string scene = capsule.gameObject.scene.name;
            string location = DLWOnlineWorldRuntime.CurrentLocationId;
            if (scene != target.sceneName || location != target.locationId)
            {
                if (!allowSectorRoute) return false;
                var destination = new DynastyOrbitNodeDefinition(target.locationId, target.sceneName, target.nickname,
                    default, 0f, default, "");
                if (!DLWGlobalNavigationService.BeginRoute(scene, location, destination, out _, out _)) return false;
                capsule.HoldPosition();
                rendezvousTargetId = targetId;
                rendezvousPilotId = pilotId;
                rendezvousRouteSerial = DLWGlobalNavigationService.ActiveRouteSerial;
                return true;
            }
            if (float.IsNaN(target.x) || float.IsInfinity(target.x) ||
                float.IsNaN(target.y) || float.IsInfinity(target.y)) return false;
            if (DLWGlobalNavigationService.IsActive) DLWGlobalNavigationService.Cancel();
            if (rendezvousWaypoint != null) Destroy(rendezvousWaypoint.gameObject);
            rendezvousWaypoint = new GameObject("CharacterRendezvous", typeof(RectTransform))
                .GetComponent<RectTransform>();
            rendezvousWaypoint.SetParent(capsule.transform.parent, false);
            rendezvousWaypoint.anchorMin = rendezvousWaypoint.anchorMax = new Vector2(.5f,.5f);
            rendezvousWaypoint.anchoredPosition = new Vector2(target.x, target.y);
            rendezvousCapsule = capsule;
            return capsule.NavigateTo(rendezvousWaypoint, target.nickname, 350f);
        }

        private void BuildLauncher()
        {
            Button launcher = CreateButton(uiRoot, "CharacterSwitcherButton", GameLocalization.Text("dlw.roster.characters"),
                new Color(0.13f, 0.09f, 0.025f, 0.98f), new Color(1f, 0.75f, 0.32f, 1f), 15f);
            launcherText = launcher.GetComponentInChildren<TMP_Text>();
            launcher.onClick.AddListener(Open);
            DLWCollapsibleHudColumns.RegisterPersistentShortcut(launcher.image.rectTransform,
                DLWCollapsibleHudColumns.Side.Left, 2, true);
            RefreshLauncher();
            Button inventoryShortcut = CreateButton(uiRoot, "CharacterInventoryShortcut", "Инвентарь",
                new Color(.035f,.08f,.14f,1f), new Color(.48f,.74f,1f,1f), 15f);
            inventoryShortcut.onClick.AddListener(() =>
            {
                if (DLWOnlineCharacterRosterService.TryGetActive(out var active))
                    DLWCharacterCharacteristicsRuntime.Open(uiRoot, active, true);
            });
            DLWCollapsibleHudColumns.Register(inventoryShortcut.image.rectTransform, DLWCollapsibleHudColumns.Side.Left);
            DLWCharacterQuickSlotsRuntime.BindSource(inventoryShortcut, "character-inventory");
            Button abilitiesShortcut = CreateButton(uiRoot, "CharacterAbilitiesShortcut", "Способности",
                new Color(.08f,.045f,.14f,1f), new Color(.72f,.48f,1f,1f), 15f);
            abilitiesShortcut.onClick.AddListener(() =>
            {
                if (DLWOnlineCharacterRosterService.TryGetActive(out var active))
                    DLWCharacterCharacteristicsRuntime.Open(uiRoot, active, openAbilities: true);
            });
            DLWCollapsibleHudColumns.Register(abilitiesShortcut.image.rectTransform, DLWCollapsibleHudColumns.Side.Right);
            DLWCharacterQuickSlotsRuntime.BindSource(abilitiesShortcut, "character-abilities");
        }

        private void BuildWindow()
        {
            bool sector34 = !startupSelectionRequired && IsSector34Page;
            Image shade = CreateImage(uiRoot, "CharacterSwitcherShade",
                sector34 ? new Color(.125f, .153f, .161f, 1f) : new Color(0f, 0.008f, 0.018f, 0.82f));
            if (sector34)
            {
                RectTransform rootCanvas = ResolveRootCanvas(uiRoot);
                if (rootCanvas != null) shade.transform.SetParent(rootCanvas, false);
                shade.gameObject.AddComponent<DLWSector34InformationFullscreen>();
            }
            Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            window = shade.gameObject;
            if (startupSelectionRequired && shade.GetComponent<CanvasGroup>() == null)
                shade.gameObject.AddComponent<CanvasGroup>();

            Color cardColor = new Color(0.012f, 0.03f, 0.048f, 0.99f);
            Image card = startupSelectionRequired
                ? CreateImage(shade.rectTransform, "CharacterSwitcherCard", cardColor)
                : CreatePanel(shade.rectTransform, "CharacterSwitcherCard", cardColor,
                    new Color(0.95f, 0.65f, 0.2f, 0.92f));
            if (startupSelectionRequired)
            {
                if (!hostedStartupPicker)
                {
                    RectTransform canvasRoot = uiRoot.parent as RectTransform;
                    if (canvasRoot != null)
                    {
                        shade.transform.SetParent(canvasRoot, false);
                        Stretch(shade.rectTransform);
                    }
                    DLWAnimatedMainMenuRuntime.ApplyEntryTablet(card, shade.rectTransform, 0);
                }
                DLWCharacterSelectionMenuSkin.ApplySurface(card, "panel-shell", cardColor);
            }
            if (sector34) StyleSector34Surface(card, true);
            SetAnchors(card.rectTransform, sector34 ? Vector2.zero : new Vector2(0.025f, 0.025f),
                sector34 ? Vector2.one : new Vector2(0.975f, 0.975f));

            titleText = CreateText(card.rectTransform, "Title", GameLocalization.Text("dlw.roster.characters"),
                44f, FontStyles.Bold, TextAlignmentOptions.Left);
            titleText.color = new Color(0.96f, 0.8f, 0.44f, 1f);
            if (sector34)
            {
                DLWCharacterSelectionMenuSkin.ApplyFont(titleText);
                titleText.fontSize = titleText.fontSizeMax = 50f;
                titleText.fontSizeMin = 36f;
                titleText.color = new Color(.89f, .85f, .78f, 1f);
            }
            if (startupSelectionRequired)
            {
                titleText.color = DLWCharacterSelectionMenuSkin.Ivory;
                titleText.fontSize = titleText.fontSizeMax = 34f;
                titleText.fontSizeMin = 22f;
            }
            SetAnchors(titleText.rectTransform, sector34 ? new Vector2(.045f, .89f) : new Vector2(startupSelectionRequired ? .16f : .035f, .88f),
                sector34 ? new Vector2(.70f, .975f) : new Vector2(startupSelectionRequired ? .64f : .7f, .96f));
            if (startupSelectionRequired)
                SetAnchors(titleText.rectTransform,new Vector2(.16f,.92f),new Vector2(.64f,.985f));

            if (startupSelectionRequired)
                BuildStartupChrome(card.rectTransform);

            hintText = CreateText(card.rectTransform, "Hint",
                "Выберите, кем вы управляете в игровом мире. Профиль аккаунта при этом не изменяется.",
                30f, FontStyles.Normal, TextAlignmentOptions.Left);
            hintText.color = new Color(0.68f, 0.8f, 0.88f, 1f);
            if (startupSelectionRequired)
            {
                hintText.fontSize = hintText.fontSizeMax = 20f;
                hintText.fontSizeMin = 15f;
            }
            hintText.gameObject.SetActive(startupSelectionRequired);
            SetAnchors(hintText.rectTransform, new Vector2(0.035f, 0.825f), new Vector2(0.78f, 0.88f));
            if (startupSelectionRequired)
                SetAnchors(hintText.rectTransform,new Vector2(.16f,.865f),new Vector2(.74f,.91f));

            closeButton = CreateButton(card.rectTransform, "Close", "Закрыть ×",
                new Color(0.14f, 0.055f, 0.025f, 1f), new Color(.84f, .89f, .91f, 1f), 34f);
            SetAnchors(closeButton.image.rectTransform, sector34 ? new Vector2(.885f, .89f) : new Vector2(0.79f, 0.865f),
                sector34 ? new Vector2(.97f, .975f) : new Vector2(0.965f, 0.975f));
            closeButton.onClick.AddListener(Close);

            Image viewportImage = CreatePanel(card.rectTransform, "Viewport",
                new Color(0.007f, 0.02f, 0.034f, 0.96f), new Color(0.18f, 0.55f, 0.68f, 0.65f));
            if (startupSelectionRequired)
            {
                Transform oldViewportGlass = viewportImage.transform.Find("GlassSurface");
                if (oldViewportGlass != null) oldViewportGlass.gameObject.SetActive(false);
                viewportImage.overrideSprite = null;
                viewportImage.sprite = null;
                viewportImage.color = new Color(.035f,.10f,.14f,.96f);
                foreach (Shadow effect in viewportImage.GetComponents<Shadow>()) effect.enabled = false;
            }
            RectTransform viewport = viewportImage.rectTransform;
            if (sector34) StyleSector34Surface(viewportImage, true);
            SetAnchors(viewport, new Vector2(0.035f, 0.18f), new Vector2(0.965f, startupSelectionRequired ? 0.81f : 0.855f));
            viewport.gameObject.AddComponent<RectMask2D>();

            listContent = new GameObject("CharacterCards", typeof(RectTransform), typeof(GridLayoutGroup),
                typeof(ContentSizeFitter)).GetComponent<RectTransform>();
            listContent.SetParent(viewport, false);
            listContent.anchorMin = new Vector2(0f, 1f);
            listContent.anchorMax = new Vector2(1f, 1f);
            listContent.pivot = new Vector2(0.5f, 1f);
            listContent.anchoredPosition = Vector2.zero;
            listContent.sizeDelta = Vector2.zero;
            GridLayoutGroup grid = listContent.GetComponent<GridLayoutGroup>();
            grid.padding = new RectOffset(16, 16, 16, 16);
            grid.spacing = new Vector2(14f, 14f);
            grid.cellSize = new Vector2(720f, 600f);
            characterGrid = grid;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            ContentSizeFitter fitter = listContent.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = listContent;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 38f;
            characterScroll = scroll;

            statusText = CreateText(card.rectTransform, "Status", string.Empty, 28f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            statusText.color = new Color(0.55f, 0.86f, 0.96f, 1f);
            SetAnchors(statusText.rectTransform, new Vector2(0.035f, 0.07f), new Vector2(0.68f, 0.15f));

            refreshRosterButton = CreateButton(card.rectTransform, "RefreshOnlineCharacters",
                GameLocalization.Text("dlw.character_selection.refresh"), new Color(0.03f, 0.18f, 0.2f, 1f),
                new Color(.56f, .79f, .84f, 1f), 32f);
            SetAnchors(refreshRosterButton.image.rectTransform, new Vector2(0.7f, 0.035f), new Vector2(0.965f, 0.155f));
            refreshRosterButton.onClick.AddListener(() => RefreshOnlineRoster(true));
            if (sector34)
            {
                SetAnchors(viewport, new Vector2(.035f, .115f), new Vector2(.965f, .855f));
                SetAnchors(statusText.rectTransform, new Vector2(.045f, .03f), new Vector2(.74f, .095f));
                SetAnchors(refreshRosterButton.image.rectTransform, new Vector2(.77f, .025f), new Vector2(.86f, .10f));
                StyleSector34Button(closeButton, 34f);
                StyleSector34Button(refreshRosterButton, 30f);
                DLWCharacterSelectionMenuSkin.ApplyFont(statusText);
                statusText.fontSize = statusText.fontSizeMax = 30f;
                statusText.fontSizeMin = 24f;
                statusText.color = new Color(.89f, .85f, .78f, 1f);
            }
            CharacterActionIcon(refreshRosterButton, "refresh", new Vector2(.79f,.865f), new Vector2(.87f,.975f), new Color(.56f,.79f,.84f));
            refreshRosterButton.gameObject.SetActive(false);
            CharacterActionIcon(closeButton, "close", new Vector2(.885f,.865f), new Vector2(.965f,.975f), new Color(.95f,.55f,.43f));
            if (startupSelectionRequired && !hostedStartupPicker)
            {
                Canvas.ForceUpdateCanvases();
                Vector2 tabletSize = shade.rectTransform.rect.size;
                // The profile host sits 24 units inside the canvas horizontally and 20 vertically.
                Vector2 cardInset = tabletSize * .025f - new Vector2(24f, 20f);
                DLWAnimatedMainMenuRuntime.LayoutTabletCorner((RectTransform)closeButton.transform.parent,
                    tabletSize.y - 40f, cardInset);
                DLWAnimatedMainMenuRuntime.LayoutTabletCorner((RectTransform)refreshRosterButton.transform.parent,
                    tabletSize.y - 40f, cardInset, besideClose: true);
            }
            reauthenticateButton = CreateButton(card.rectTransform, "Reauthenticate",
                GameLocalization.Text("dlw.character_selection.sign_in"), new Color(.18f,.055f,.025f,1f), new Color(1f,.62f,.34f,1f), 24f);
            SetAnchors(reauthenticateButton.image.rectTransform,
                new Vector2(.76f,.012f), new Vector2(.965f,.073f));
            reauthenticateButton.onClick.AddListener(Reauthenticate);
            reauthenticateButton.gameObject.SetActive(false);
            if (sector34) StyleSector34Button(reauthenticateButton, 28f);
            SetAnchors(viewport, new Vector2(.035f,.08f), new Vector2(.965f, startupSelectionRequired ? .81f : .855f));
            SetAnchors(statusText.rectTransform, new Vector2(.035f,.015f), new Vector2(.745f,.07f));
            if (sector34)
            {
                SetAnchors(viewport, new Vector2(.035f, .115f), new Vector2(.965f, .855f));
                SetAnchors(statusText.rectTransform, new Vector2(.045f, .03f), new Vector2(.74f, .095f));
            }
            if (startupSelectionRequired)
            {
                DLWCharacterSelectionMenuSkin.ApplySurface(closeButton.image, "row-shell", Color.clear);
                DLWCharacterSelectionMenuSkin.ApplySurface(refreshRosterButton.image, "row-shell", Color.clear);
                DLWCharacterSelectionMenuSkin.ApplySurface(reauthenticateButton.image, "row-shell", Color.clear);
                foreach (TMP_Text text in shade.GetComponentsInChildren<TMP_Text>(true))
                    DLWCharacterSelectionMenuSkin.ApplyFont(text);
            }
            if (!startupSelectionRequired && DLWMenuScreenHeaderRoutes.IsSector34(card.rectTransform))
                DLWMenuScreenHeader.Attach(card.rectTransform, titleText, closeButton,
                    refresh: refreshRosterButton);
            window.SetActive(false);
        }

        private void BuildStartupChrome(RectTransform card)
        {
            Image logo = CreateImage(card, "CharacterSelectionLogo", Color.white);
            DLWCharacterSelectionMenuSkin.ApplyIcon(logo, "dls-compact", Color.white);
            SetAnchors(logo.rectTransform, new Vector2(.035f, .875f), new Vector2(.145f, .965f));

            startupListModeButton = CreateButton(card, "ViewModeToggle",
                GameLocalization.Text("dlw.character_selection.list"), Color.clear,
                DLWCharacterSelectionMenuSkin.Blue, 18f);
            SetAnchors(startupListModeButton.image.rectTransform, new Vector2(.67f, .88f), new Vector2(.785f, .96f));
            startupListModeButton.onClick.AddListener(() => SetStartupListMode(!startupListMode));
            AddStartupControlIcon(startupListModeButton, "icon-list");
            DLWCharacterSelectionMenuSkin.ApplySurface(startupListModeButton.image, "row-shell", Color.clear);

            startupPager = new GameObject("CharacterSelectionPager", typeof(RectTransform))
                .GetComponent<RectTransform>();
            startupPager.SetParent(card, false);
            SetAnchors(startupPager, new Vector2(.34f, .018f), new Vector2(.66f, .078f));
            startupPreviousPage = CreateButton(startupPager, "PreviousPage", "‹", Color.clear,
                DLWCharacterSelectionMenuSkin.Ivory, 32f);
            SetAnchors(startupPreviousPage.image.rectTransform, new Vector2(0f, 0f), new Vector2(.24f, 1f));
            startupPreviousPage.onClick.AddListener(() => ChangeStartupPage(-1));
            DLWCharacterSelectionMenuSkin.ApplySurface(startupPreviousPage.image, "row-shell", Color.clear);
            startupPageLabel = CreateText(startupPager, "Page", string.Empty, 19f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            startupPageLabel.color = DLWCharacterSelectionMenuSkin.Ivory;
            SetAnchors(startupPageLabel.rectTransform, new Vector2(.25f, 0f), new Vector2(.75f, 1f));
            startupNextPage = CreateButton(startupPager, "NextPage", "›", Color.clear,
                DLWCharacterSelectionMenuSkin.Ivory, 32f);
            SetAnchors(startupNextPage.image.rectTransform, new Vector2(.76f, 0f), new Vector2(1f, 1f));
            startupNextPage.onClick.AddListener(() => ChangeStartupPage(1));
            DLWCharacterSelectionMenuSkin.ApplySurface(startupNextPage.image, "row-shell", Color.clear);
            RefreshStartupChrome(0);
        }

        private static void AddStartupControlIcon(Button button, string spriteName)
        {
            Image icon = CreateImage(button.image.rectTransform, "ModeIcon", Color.white);
            DLWCharacterSelectionMenuSkin.ApplyIcon(icon, spriteName, Color.white);
            SetAnchors(icon.rectTransform, new Vector2(.06f, .2f), new Vector2(.34f, .8f));
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null) SetAnchors(label.rectTransform, new Vector2(.34f, 0f), new Vector2(.98f, 1f));
        }

        private void SetStartupListMode(bool listMode)
        {
            if (!startupSelectionRequired || startupListMode == listMode) return;
            int anchor = startupPage * (startupListMode ? 4 : 2);
            startupListMode = listMode;
            startupPage = anchor / (startupListMode ? 4 : 2);
            Rebuild();
        }

        private void ChangeStartupPage(int delta)
        {
            int pageCount = StartupPageCount();
            if (pageCount <= 1) return;
            startupPage = Mathf.Clamp(startupPage + delta, 0, pageCount - 1);
            Rebuild();
        }

        private int StartupPageCount()
        {
            if (!startupSelectionRequired || !DLWOnlineCharacterRosterService.HasSnapshot) return 1;
            int perPage = startupListMode ? 4 : 2;
            return Mathf.Max(1, Mathf.CeilToInt(DLWOnlineCharacterRosterService.Characters.Count / (float)perPage));
        }

        private void LayoutStartupHeaderActions()
        {
            if(startupListModeButton==null||closeButton==null||refreshRosterButton==null)return;
            SetAnchors(startupListModeButton.image.rectTransform,new Vector2(.665f,.875f),new Vector2(.805f,.975f));
            AlignIcon(refreshRosterButton,new Vector2(.82f,.875f),new Vector2(.885f,.975f));
            AlignIcon(closeButton,new Vector2(.90f,.875f),new Vector2(.965f,.975f));
            void AlignIcon(Button button,Vector2 min,Vector2 max)
            {
                if(button.transform.parent is RectTransform bounds)
                {
                    bounds.anchorMin=min;bounds.anchorMax=max;bounds.pivot=new Vector2(.5f,.5f);bounds.offsetMin=bounds.offsetMax=Vector2.zero;
                    SetAnchors(button.image.rectTransform,Vector2.zero,Vector2.one);
                }
            }
        }

        private void RefreshStartupChrome(int rosterCount)
        {
            if (!startupSelectionRequired || startupPager == null) return;
            int pageCount = Mathf.Max(1, Mathf.CeilToInt(rosterCount / (float)(startupListMode ? 4 : 2)));
            startupPage = Mathf.Clamp(startupPage, 0, pageCount - 1);
            bool paged = rosterCount > (startupListMode ? 4 : 2);
            startupPager.gameObject.SetActive(paged);
            if (startupPageLabel != null)
                startupPageLabel.text = string.Format(GameLocalization.Text("dlw.character_selection.page"),
                    startupPage + 1, pageCount);
            if (startupPreviousPage != null) startupPreviousPage.interactable = startupPage > 0;
            if (startupNextPage != null) startupNextPage.interactable = startupPage + 1 < pageCount;
            if (startupListModeButton != null)
            {
                TMP_Text label = startupListModeButton.GetComponentInChildren<TMP_Text>(true);
                label.text = GameLocalization.Text(startupListMode
                    ? "dlw.character_selection.cards" : "dlw.character_selection.list");
                label.color = DLWCharacterSelectionMenuSkin.Blue;
                Transform icon = startupListModeButton.transform.Find("ModeIcon");
                if (icon != null)
                    DLWCharacterSelectionMenuSkin.ApplyIcon(icon.GetComponent<Image>(),
                        startupListMode ? "icon-cards" : "icon-list", Color.white);
            }
        }

        private void Open()
        {
            if (hostedTransitionInFlight) return;
            CloseCharacterSectionWithoutRestore();
            window.SetActive(true);
            window.transform.SetAsLastSibling();
            Canvas.ForceUpdateCanvases();
            Rebuild();
            SetStatus(startupSelectionRequired ? GameLocalization.Text(DLWOnlineCharacterRosterService.HasSnapshot
                    ? "dlw.character_selection.online" : "dlw.character_selection.loading")
                : DLWOnlineCharacterRosterService.HasSnapshot
                    ? "ONLINE-СОСТАВ · активный персонаж отмечен золотым цветом."
                    : "ЗАГРУЗКА ONLINE-СОСТАВА...", false);
            RefreshOnlineRoster(false);
            if (hostedStartupPicker)
                StartCoroutine(AnimateHostedPicker(true));
        }

        private IEnumerator AnimateHostedPicker(bool opening)
        {
            hostedTransitionInFlight = true;
            RectTransform page = window != null ? window.GetComponent<RectTransform>() : null;
            try
            {
                if (page != null)
                    yield return DLWAnimatedMainMenuRuntime.AnimateCharacterSelection(page, opening);
            }
            finally
            {
                hostedTransitionInFlight = false;
            }
            if (opening) yield break;
            if (window != null) window.SetActive(false);
            Action completed = hostedClosed;
            hostedClosed = null;
            gameObject.SetActive(false);
            completed?.Invoke();
        }

        private void LateUpdate()
        {
            if(startupSelectionRequired)LayoutStartupHeaderActions();
            if (characterGrid == null || listContent == null) return;
            Vector2 size = ((RectTransform)listContent.parent).rect.size;
            if (size == gridViewportSize || size.x <= 0f) return;
            gridViewportSize = size;
            RefreshCharacterListLayout(false);
        }

        private void Close()
        {
            if (selectionInFlight || hostedTransitionInFlight) return;
            CloseCharacterSectionWithoutRestore();
            if (hostedStartupPicker)
            {
                StartCoroutine(AnimateHostedPicker(false));
                return;
            }
            if (startupSelectionRequired)
            {
                PlayerPrefs.DeleteKey(StartupSelectionPreferenceKey);
                PlayerPrefs.SetInt(CosmicMainPrototype.PendingCosmicFocusKey, 4);
                PlayerPrefs.Save();
                SceneManager.LoadScene("DynastyLegacy");
                return;
            }
            if (window != null)
                window.SetActive(false);
        }

        private void CompleteStartupSelection()
        {
            startupSelectionRequired = false;
            if (window != null)
                window.SetActive(false);
        }

        private void Rebuild(bool forceLocalFallback = false)
        {
            if (listContent == null)
                return;
            moodButtons.Clear();
            for (int i = listContent.childCount - 1; i >= 0; i--)
            {
                Transform child = listContent.GetChild(i);
                child.SetParent(null, false);
                Destroy(child.gameObject);
            }

            bool showCreation = startupSelectionRequired && !forceLocalFallback &&
                DLWOnlineCharacterRosterService.NeedsInitialCharacter;
            if (refreshRosterButton != null)
                refreshRosterButton.gameObject.SetActive(!showCreation && !forceLocalFallback &&
                    DLWOnlineCharacterRosterService.Characters.Count > 0);
            if (startupSelectionRequired && titleText != null)
                titleText.text = showCreation ? GameLocalization.Text("dlw.identity.first") : GameLocalization.Text("dlw.identity.select");
            if (showCreation && initialCharacterPanel == null)
                BuildInitialCharacterPanel();
            if (initialCharacterPanel != null)
                initialCharacterPanel.SetActive(showCreation);
            if (hintText != null && startupSelectionRequired)
                hintText.gameObject.SetActive(!showCreation);

            int startupRosterCount = 0;
            if (DLWOnlineCharacterRosterService.HasSnapshot && !forceLocalFallback)
            {
                IReadOnlyList<DLWOnlineCharacterRecord> characters =
                    DLWOnlineCharacterRosterService.Characters;
                startupRosterCount = characters.Count;
                string activeId = DLWOnlineCharacterRosterService.ActiveCharacterId;
                int first = 0;
                int last = characters.Count;
                if (startupSelectionRequired && !showCreation)
                {
                    int perPage = startupListMode ? 4 : 2;
                    int pageCount = Mathf.Max(1, Mathf.CeilToInt(characters.Count / (float)perPage));
                    startupPage = Mathf.Clamp(startupPage, 0, pageCount - 1);
                    first = startupPage * perPage;
                    last = Mathf.Min(first + perPage, characters.Count);
                }
                for (int i = first; i < last; i++)
                {
                    DLWOnlineCharacterRecord entry = characters[i];
                    if (entry == null) continue;
                    CreateOnlineCharacterCard(entry, string.Equals(entry.characterId,
                        activeId, StringComparison.Ordinal));
                }
                if (startupSelectionRequired && !showCreation && characters.Count == 0)
                    CreateStartupEmptyRoster();
            }
            else if (!startupSelectionRequired)
            {
                IReadOnlyList<GameCharacterProfileData> characters = GameCharacterProfileStore.All;
                string activeId = GameCharacterProfileStore.ActiveCharacterId;
                for (int i = 0; i < characters.Count; i++)
                    CreateCharacterCard(characters[i], string.Equals(characters[i].CharacterId,
                        activeId, StringComparison.Ordinal));
            }
            RefreshLauncher();
            RefreshStartupChrome(showCreation ? 0 : startupRosterCount);
            if (startupListModeButton != null)
                startupListModeButton.gameObject.SetActive(!showCreation);
            RefreshCharacterListLayout(true);
        }

        private void CreateStartupEmptyRoster()
        {
            Image empty = CreatePanel(listContent, "EmptyRoster",
                new Color(.015f, .035f, .055f, .94f), DLWCharacterSelectionMenuSkin.Blue);
            LayoutElement size = empty.gameObject.AddComponent<LayoutElement>();
            size.preferredWidth = 900f;
            size.preferredHeight = 300f;
            TMP_Text message = CreateText(empty.rectTransform, "Message",
                GameLocalization.Text("dlw.character_selection.empty"), 30f,
                FontStyles.Normal, TextAlignmentOptions.Center);
            message.color = DLWCharacterSelectionMenuSkin.Ivory;
            DLWCharacterSelectionMenuSkin.ApplyFont(message);
            Stretch(message.rectTransform, new Vector2(40f, 24f), new Vector2(-40f, -24f));
        }

        private void BuildInitialCharacterPanel()
        {
            Color panelColor = new Color(.018f, .038f, .065f, 1f);
            Color cyan = new Color(.47f, .86f, .9f);
            Color gold = new Color(.86f, .73f, .45f);
            Transform viewport = listContent.parent;
            Image panel = CreatePanel(viewport, "FirstCharacter", panelColor, cyan);
            initialCharacterPanel = panel.gameObject;
            DLWCharacterSelectionMenuSkin.ApplySurface(panel,"panel-shell",panelColor);
            SetAnchors(panel.rectTransform, new Vector2(.03f, .05f), new Vector2(.97f, .95f));

            TMP_Text heading = CreateText(panel.rectTransform, "Title", GameLocalization.Text("dlw.identity.gender"),
                46f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(heading.rectTransform, new Vector2(.08f, .72f), new Vector2(.92f, .93f));
            Button male = CreateButton(panel.rectTransform, "Male", GameLocalization.Text("dlw.identity.male"), panelColor, gold, 40f);
            Button female = CreateButton(panel.rectTransform, "Female", GameLocalization.Text("dlw.identity.female"), panelColor, gold, 40f);
            SetAnchors(male.image.rectTransform, new Vector2(.08f, .24f), new Vector2(.48f, .65f));
            SetAnchors(female.image.rectTransform, new Vector2(.52f, .24f), new Vector2(.92f, .65f));

            TMP_InputField nameInput = DLWCharacterCharacteristicsRuntime.CreateTextInput(panel.rectTransform, "CharacterName", GameLocalization.Text("dlw.identity.given"));
            nameInput.characterLimit = 32;
            SetAnchors((RectTransform)nameInput.transform, new Vector2(.39f, .735f), new Vector2(.575f, .865f));
            TMP_InputField familyInput = DLWCharacterCharacteristicsRuntime.CreateTextInput(panel.rectTransform, "FamilyName", GameLocalization.Text("dlw.identity.family"));
            familyInput.characterLimit = 32;
            SetAnchors((RectTransform)familyInput.transform, new Vector2(.66f, .735f), new Vector2(.845f, .865f));
            TMP_Text givenLabel=CreateText(panel.rectTransform,"GivenLabel",GameLocalization.Text("dlw.identity.given"),28f,FontStyles.Normal,TextAlignmentOptions.MidlineLeft);
            SetAnchors(givenLabel.rectTransform,new Vector2(.39f,.875f),new Vector2(.64f,.97f));
            TMP_Text familyLabel=CreateText(panel.rectTransform,"FamilyLabel",GameLocalization.Text("dlw.identity.family"),28f,FontStyles.Normal,TextAlignmentOptions.MidlineLeft);
            SetAnchors(familyLabel.rectTransform,new Vector2(.66f,.875f),new Vector2(.91f,.97f));
            foreach(var input in new[]{nameInput,familyInput})
            {
                if(input.targetGraphic is Image surface)DLWCharacterSelectionMenuSkin.ApplySurface(surface,"row-shell",panelColor);
                if(input.textComponent!=null){input.textComponent.fontSize=32;input.textComponent.enableAutoSizing=false;input.textComponent.color=new Color(.91f,.9f,.84f);input.textComponent.raycastTarget=false;DLWCharacterSelectionMenuSkin.ApplyFont(input.textComponent);}
                if(input.placeholder is TMP_Text hint){hint.fontSize=30;hint.raycastTarget=false;DLWCharacterSelectionMenuSkin.ApplyFont(hint);}
            }
            Image biographyViewport=CreateImage(panel.rectTransform,"BiographyViewport",new Color(.015f,.03f,.04f,1f));
            DLWCharacterSelectionMenuSkin.ApplySurface(biographyViewport,"card-shell",panelColor);
            SetAnchors(biographyViewport.rectTransform,new Vector2(.39f,.23f),new Vector2(.94f,.70f));
            biographyViewport.raycastTarget=true;biographyViewport.gameObject.AddComponent<RectMask2D>();
            var biographyScroll=biographyViewport.gameObject.AddComponent<ScrollRect>();biographyScroll.horizontal=false;biographyScroll.viewport=biographyViewport.rectTransform;biographyScroll.movementType=ScrollRect.MovementType.Clamped;biographyScroll.scrollSensitivity=44;
            TMP_Text biography = CreateText(biographyViewport.rectTransform,"Biography","",34f,FontStyles.Normal,TextAlignmentOptions.TopLeft);
            biography.enableAutoSizing=false;biography.textWrappingMode=TextWrappingModes.Normal;biography.overflowMode=TextOverflowModes.Overflow;biography.raycastTarget=false;biography.margin=new Vector4(22,18,22,18);
            RectTransform biographyContent=biography.rectTransform;biographyContent.anchorMin=new Vector2(0,1);biographyContent.anchorMax=Vector2.one;biographyContent.pivot=new Vector2(.5f,1);biographyContent.sizeDelta=Vector2.zero;
            biography.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;biographyScroll.content=biographyContent;

            var portraitFrame = new GameObject("PortraitFrame", typeof(RectTransform)).GetComponent<RectTransform>();
            var square = portraitFrame.gameObject.AddComponent<AspectRatioFitter>();
            square.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            square.aspectRatio = 1f;
            RectTransform portraitArea = new GameObject("PortraitArea", typeof(RectTransform)).GetComponent<RectTransform>();
            portraitArea.SetParent(panel.rectTransform, false);
            SetAnchors(portraitArea, new Vector2(.045f, .22f), new Vector2(.355f, .98f));
            portraitFrame.SetParent(portraitArea, false);
            Image portrait = CreateImage(portraitFrame, "PictureWindow", Color.white);
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;
            DLWDialoguePortraitFrame.Decorate(portraitFrame);
            Button previous = CreateButton(panel.rectTransform, "PreviousPortrait", "‹", panelColor, cyan, 32f);
            Button next = CreateButton(panel.rectTransform, "NextPortrait", "›", panelColor, cyan, 32f);
            SetAnchors(previous.image.rectTransform, new Vector2(.07f, .07f), new Vector2(.19f, .21f));
            SetAnchors(next.image.rectTransform, new Vector2(.21f, .07f), new Vector2(.33f, .21f));

            Button reroll = CreateButton(panel.rectTransform, "GenerateIdentity", GameLocalization.Text("dlw.identity.reroll"), panelColor, cyan, 25f);
            Button create = CreateButton(panel.rectTransform, "CreateFirstCharacter", GameLocalization.Text("dlw.identity.create"), panelColor, gold, 28f);
            SetAnchors(reroll.image.rectTransform, new Vector2(.39f, .05f), new Vector2(.63f, .19f));
            SetAnchors(create.image.rectTransform, new Vector2(.66f, .05f), new Vector2(.91f, .19f));

            foreach(Button action in new[]{male,female,previous,next,reroll,create})
            {
                DLWCharacterSelectionMenuSkin.ApplySurface(action.image,action==male||action==female?"card-shell":"row-shell",panelColor);
                TMP_Text caption=action.GetComponentInChildren<TMP_Text>(true);
                if(caption!=null){caption.color=new Color(.90f,.86f,.77f);caption.fontSizeMax=action==male||action==female?40f:34f;caption.fontSizeMin=28f;}
            }
            foreach(var choice in new[]{male,female})
            {
                var icon=DLWPhoneHudStyle.Icon(choice.image.rectTransform,choice==male?"gender-male":"gender-female",gold,96f,0f,"GenderChoiceIcon");
                SetAnchors(icon.rectTransform,new Vector2(.37f,.40f),new Vector2(.63f,.83f));
                TMP_Text caption=choice.GetComponentInChildren<TMP_Text>(true);
                SetAnchors(caption.rectTransform,new Vector2(.08f,.12f),new Vector2(.92f,.40f));caption.alignment=TextAlignmentOptions.Center;
            }

            ImperialGeneratedIdentity identity = null;
            string[] portraits = Array.Empty<string>();
            int index = 0;
            previous.onClick.AddListener(() => ChangePortrait(-1));
            next.onClick.AddListener(() => ChangePortrait(1));
            Button rollName = CreateButton(panel.rectTransform, "RollGivenName", "", panelColor, cyan, 26f);
            Button rollFamily = CreateButton(panel.rectTransform, "RollFamilyName", "", panelColor, cyan, 26f);
            CharacterActionIcon(rollName, "dice", new Vector2(.583f, .735f), new Vector2(.64f, .865f), cyan);
            CharacterActionIcon(rollFamily, "dice", new Vector2(.853f, .735f), new Vector2(.91f, .865f), cyan);
            foreach(var dice in new[]{rollName,rollFamily})
            {
                DLWCharacterSelectionMenuSkin.ApplySurface(dice.image,"row-shell",panelColor);
                if(dice.transform.Find("ActionIcon")?.GetComponent<Image>() is Image glyph)glyph.color=gold;
            }
            rollName.onClick.AddListener(() =>
            {
                if (!requestInFlight && identity != null)
                    nameInput.text = LocalizeGeneratedName(ImperialIdentityGenerator.RollGivenName(identity.Gender));
            });
            rollFamily.onClick.AddListener(() =>
            {
                if (!requestInFlight && identity != null)
                    familyInput.text = LocalizeGeneratedName(ImperialIdentityGenerator.RollFamilyName(identity.Gender));
            });
            GameObject[] details = { rollName.gameObject, rollFamily.gameObject, nameInput.gameObject, familyInput.gameObject, givenLabel.gameObject, familyLabel.gameObject, biographyViewport.gameObject, portraitFrame.gameObject,
                previous.gameObject, next.gameObject, reroll.gameObject, create.gameObject };
            foreach (GameObject detail in details) detail.SetActive(false);
            male.onClick.AddListener(() => Generate(PlayerGender.Male));
            female.onClick.AddListener(() => Generate(PlayerGender.Female));
            reroll.onClick.AddListener(() => Generate(identity.Gender));
            create.interactable = false;
            string FullName() => nameInput.text.Trim() + " " + familyInput.text.Trim();
            bool ValidName() => !string.IsNullOrWhiteSpace(nameInput.text) &&
                !string.IsNullOrWhiteSpace(familyInput.text) && FullName().Length <= 32;
            nameInput.onValueChanged.AddListener(_ => create.interactable = ValidName() && !requestInFlight);
            familyInput.onValueChanged.AddListener(_ => create.interactable = ValidName() && !requestInFlight);
            foreach (TMP_Text label in panel.GetComponentsInChildren<TMP_Text>(true))
            {
                LocalizedTextStyle.Apply(label);DLWCharacterSelectionMenuSkin.ApplyFont(label);
            }
            create.onClick.AddListener(() =>
            {
                if (requestInFlight || !ValidName()) return;
                requestInFlight = true;
                create.interactable = false;
                closeButton.interactable = false;
                SetStatus("Создаём персонажа…", false);
                StartCoroutine(DLWOnlineCharacterRosterService.CreateInitial(FullName(), portraits[index], identity.Biography, (success, error) =>
                {
                    requestInFlight = false;
                    closeButton.interactable = true;
                    create.interactable = ValidName();
                    SetStatus(success ? "" : error == "invalid-session"
                        ? LocalizeOnlineError(error) : "Не удалось создать персонажа. Попробуйте снова.", !success);
                }));
            });

            void Generate(PlayerGender gender)
            {
                if (requestInFlight) return;
                identity = ImperialIdentityGenerator.Generate(gender, 0, 0, 0, 0);
                identity.Biography = ImperialIdentityGenerator.BuildLocalizedBiography(
                    AppSettings.I != null ? AppSettings.I.Language : GameLanguage.Russian);
                string prefix = gender == PlayerGender.Female ? "female_" : "male_";
                portraits = Array.FindAll(ProfileAvatarBuilderCatalog.PortraitIds,
                    id => id.StartsWith(prefix, StringComparison.Ordinal));
                index = Mathf.Max(0, Array.IndexOf(portraits, identity.PortraitId));
                heading.gameObject.SetActive(false);
                male.gameObject.SetActive(false);
                female.gameObject.SetActive(false);
                foreach (GameObject detail in details) detail.SetActive(true);
                nameInput.text = LocalizeGeneratedName(identity.GivenName);
                familyInput.text = LocalizeGeneratedName(identity.FamilyName);
                create.interactable = ValidName();
                biography.text = identity.Biography;
                LayoutRebuilder.ForceRebuildLayoutImmediate(biography.rectTransform);biographyScroll.StopMovement();biographyScroll.verticalNormalizedPosition=1f;
                ChangePortrait(0);
            }

            string LocalizeGeneratedName(string value)
            {
                GameLanguage language = AppSettings.I != null ? AppSettings.I.Language : GameLanguage.Russian;
                if (language == GameLanguage.Russian) return value;
                const string alphabet = "абвгдеёжзийклмнопрстуфхцчшщъыьэюя";
                string[] latin = { "a", "b", "v", "g", "d", "e", "yo", "zh", "z", "i", "y", "k", "l",
                    "m", "n", "o", "p", "r", "s", "t", "u", "f", "kh", "ts", "ch", "sh", "shch",
                    "", "y", "", "e", "yu", "ya" };
                var result = new StringBuilder(value.Length);
                foreach (char letter in value)
                {
                    int index = alphabet.IndexOf(char.ToLowerInvariant(letter));
                    if (index < 0)
                    {
                        result.Append(letter);
                        continue;
                    }
                    string part = latin[index];
                    if (language == GameLanguage.Turkish)
                        part = part.Replace("zh", "j").Replace("shch", "şç").Replace("sh", "ş").Replace("ch", "ç");
                    if (char.IsUpper(letter) && part.Length > 0)
                        result.Append(char.ToUpperInvariant(part[0])).Append(part.Substring(1));
                    else
                        result.Append(part);
                }
                return result.ToString();
            }

            void ChangePortrait(int step)
            {
                if (requestInFlight) return;
                index = (index + step + portraits.Length) % portraits.Length;
                portrait.sprite = ProfileAvatarBuilderCatalog.GetPortraitSprite(portraits[index]);
            }
        }

        private void RefreshCharacterListLayout(bool scheduleNextFrame)
        {
            if (listContent == null) return;
            bool singleStartupCard = startupSelectionRequired && listContent.childCount == 1;
            Vector2 available = ((RectTransform)listContent.parent).rect.size;
            float innerWidth = Mathf.Max(1f, available.x-characterGrid.padding.horizontal);
            float innerHeight = Mathf.Max(1f, available.y-characterGrid.padding.vertical);
            if (startupSelectionRequired)
            {
                characterGrid.cellSize = startupListMode
                    ? new Vector2(innerWidth, Mathf.Max(1f,(innerHeight-characterGrid.spacing.y*3f)/4f))
                    : new Vector2(singleStartupCard ? Mathf.Min(900f,innerWidth) : Mathf.Max(1f,(innerWidth-characterGrid.spacing.x)/2f),innerHeight);
            }
            else
                characterGrid.cellSize = new Vector2((available.x-46f)/2f,Mathf.Max(IsSector34Page ? 520f : 440f,available.y-32f));
            characterGrid.constraintCount = startupSelectionRequired && startupListMode ? 1 : singleStartupCard ? 1 : 2;
            characterGrid.childAlignment = startupSelectionRequired && (startupListMode || singleStartupCard)
                ? TextAnchor.UpperCenter : TextAnchor.UpperLeft;
            if (characterScroll != null)
                characterScroll.vertical = !startupSelectionRequired;
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(listContent);
            listContent.anchoredPosition = Vector2.zero;
            if (characterScroll != null)
            {
                characterScroll.StopMovement();
                characterScroll.verticalNormalizedPosition = 1f;
            }
            if (!scheduleNextFrame || !isActiveAndEnabled) return;
            if (characterLayoutRefresh != null)
                StopCoroutine(characterLayoutRefresh);
            characterLayoutRefresh = StartCoroutine(RefreshCharacterListLayoutNextFrame());
        }

        private IEnumerator RefreshCharacterListLayoutNextFrame()
        {
            yield return null;
            characterLayoutRefresh = null;
            RefreshCharacterListLayout(false);
        }

        private void CreateOnlineCharacterCard(DLWOnlineCharacterRecord character, bool active)
        {
            if (character == null)
                return;
            GameCharacterProfileData local = GameCharacterProfileStore.Current;
            bool owner = !character.customIdentity && string.Equals(character.kind, "player", StringComparison.OrdinalIgnoreCase);
            bool useOnlineAppearance = startupSelectionRequired;
            GameCharacterProfileData view = new GameCharacterProfileData
            {
                CharacterId = character.characterId,
                Nickname = character.nickname,
                DynastyName = local != null ? local.DynastyName : "НЕ СОСТОИТ",
                GameCode = owner && local != null ? local.GameCode : character.characterId,
                Role = character.role,
                Rank = character.rank,
                Level = Mathf.Max(1, character.level),
                Gender = !useOnlineAppearance && owner && local != null && local.Gender != PlayerGender.NotSpecified
                    ? local.Gender : ParseCharacterGender(character.gender),
                PortraitId = !useOnlineAppearance && owner && local != null ? local.PortraitId : character.portraitId,
                BackgroundId = !useOnlineAppearance && owner && local != null ? local.BackgroundId : character.backgroundId,
                FrameId = !useOnlineAppearance && owner && local != null ? local.FrameId : character.frameId
            };
            CreateCharacterCard(view, active, character.controllable && !DLWFamilyPresentation.IsChild(character), true, character);
        }

        private void CreateCharacterCard(GameCharacterProfileData character, bool active)
        {
            CreateCharacterCard(character, active, true, false, null);
        }

        private void CreateCharacterCard(GameCharacterProfileData character, bool active,
            bool controllable, bool online, DLWOnlineCharacterRecord onlineCharacter)
        {
            // slumsResidence is the server-owned completed-home registration flag.
            // homeLocationId is also a return/spawn point and may still contain the
            // Imperial default; it must never override confirmed Slums registration.
            bool slumsRegistered = onlineCharacter?.slumsResidence == true || onlineCharacter?.homeLocationId == "34";
            Color accent = active
                ? new Color(1f, 0.7f, 0.22f, 1f)
                : slumsRegistered ? new Color(1f, .76f, .52f, 1f) : new Color(0.22f, 0.7f, 0.82f, 1f);
            Image card = CreatePanel(listContent, "Character_" + character.CharacterId,
                new Color(0.02f, 0.055f, 0.078f, 0.99f), accent);
            bool sector34Roster = !startupSelectionRequired && IsSector34Page;
            if (sector34Roster)
            {
                StyleSector34Surface(card, false);
                Outline outline = card.GetComponent<Outline>();
                if (outline != null) outline.enabled = false;
            }
            if (startupSelectionRequired)
                DLWCharacterSelectionMenuSkin.ApplySurface(card,
                    startupListMode ? "row-shell" : "card-shell", DLWCharacterSelectionMenuSkin.Graphite);
            if (slumsRegistered)
            {
                if (!startupSelectionRequired && !sector34Roster)
                {
                    card.gameObject.AddComponent<DLWSlumsCopperWindowStyle>();
                    DLWPhoneHudStyle.GlassPanel(card, 34f);
                }
            }

            RectTransform avatarSlot = new GameObject("Avatar", typeof(RectTransform)).GetComponent<RectTransform>();
            avatarSlot.SetParent(card.rectTransform, false);
            SetAnchors(avatarSlot, startupSelectionRequired ? new Vector2(0.045f, 0.27f) : new Vector2(0.025f, 0.17f),
                startupSelectionRequired ? new Vector2(0.43f, 0.94f) : new Vector2(0.43f, 0.94f));
            RectTransform avatarBounds = avatarSlot;
            avatarSlot = new GameObject("SquarePortrait", typeof(RectTransform), typeof(AspectRatioFitter))
                .GetComponent<RectTransform>();
            avatarSlot.SetParent(avatarBounds, false);
            AspectRatioFitter aspect = avatarSlot.GetComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 1f;

            Image startupMount = null;
            if (startupSelectionRequired)
            {
                startupMount = CreateImage(avatarSlot, "AvatarMount", Color.white);
                DLWCharacterSelectionMenuSkin.ApplyIcon(startupMount, "avatar-mount", Color.white);
                Stretch(startupMount.rectTransform);
            }

            RectTransform avatarWindow = new GameObject("PictureWindow", typeof(RectTransform),
                typeof(RectMask2D)).GetComponent<RectTransform>();
            avatarWindow.SetParent(avatarSlot, false);
            // Aperture begins at27/320. Extend three pixels behind the opaque
            // mount instead of leaving a gap from .09 (28.8/320) insets.
            SetAnchors(avatarWindow, startupSelectionRequired ? new Vector2(.075f, .075f) : new Vector2(.15f, .15f),
                startupSelectionRequired ? new Vector2(.925f, .925f) : new Vector2(.85f, .85f));
            Image background = CreateImage(avatarWindow, "Background", Color.white);
            background.sprite = ProfileAvatarBuilderCatalog.GetBackgroundSprite(character.BackgroundId);
            background.preserveAspect = false;
            Stretch(background.rectTransform);
            Image portrait = CreateImage(avatarWindow, "Portrait", Color.white);
            portrait.sprite = ProfileAvatarBuilderCatalog.GetPortraitSprite(character.PortraitId);
            DLWFamilyPresentation.ApplyPortrait(portrait, onlineCharacter);
            portrait.preserveAspect = true;
            SetAnchors(portrait.rectTransform, new Vector2(0.02f, 0f), new Vector2(0.98f, 0.96f));
            if (startupSelectionRequired)
            {
                DLWCharacterSelectionMenuSkin.FillAperture(background);
                DLWCharacterSelectionMenuSkin.FillAperture(portrait);
            }
            background.enabled = background.sprite != null;
            portrait.enabled = portrait.sprite != null;
            if (startupMount != null) startupMount.transform.SetAsLastSibling();
            if (!startupSelectionRequired)
            {
                if (onlineCharacter?.customIdentity == true)
                    DLWDialoguePortraitFrame.Decorate(avatarSlot);
                else
                {
                    Image frame = CreateImage(avatarSlot, "Frame", Color.white);
                    frame.sprite = ProfileAvatarBuilderCatalog.GetFrameSprite(character.FrameId);
                    frame.preserveAspect = true;
                    Stretch(frame.rectTransform);
                    frame.transform.SetAsLastSibling();
                    frame.enabled = frame.sprite != null;
                }
            }

            TMP_Text name = CreateText(card.rectTransform, "Name", character.Nickname, 38f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            name.color = accent;
            SetAnchors(name.rectTransform, startupSelectionRequired ? new Vector2(0.46f, 0.66f) : new Vector2(0.45f, 0.80f),
                startupSelectionRequired ? new Vector2(0.94f, 0.81f) : new Vector2(0.97f, 0.96f));

            string rank = string.Equals(character.Rank, "НЕУЧТЁННЫЙ", StringComparison.OrdinalIgnoreCase)
                ? GameLocalization.Text("dlw.identity.unregistered") : character.Rank;
            string residence = slumsRegistered
                ? GameLocalization.Text("dlw.identity.slums_resident") : rank;
            TMP_Text details = CreateText(card.rectTransform, "Details",
                startupSelectionRequired ? residence + "\n\n" + GameLocalization.Text("dlw.roster.sector") + " " + (string.IsNullOrWhiteSpace(onlineCharacter?.locationId) ? "—" : onlineCharacter.locationId) : rank +
                "\n" + (character.Role == "ПЕРСОНАЖ" ? GameLocalization.Text("dlw.roster.role") : character.Role) +
                (online ? "\n" + GameLocalization.Text("dlw.roster.sector") + " " + OnlineLocation(character.CharacterId) : string.Empty),
                32f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            details.color = slumsRegistered ? new Color(.87f, .82f, .73f, 1f) : new Color(0.68f, 0.8f, 0.88f, 1f);
            if (DLWFamilyPresentation.IsChild(onlineCharacter)) details.text = DLWFamilyPresentation.Summary(onlineCharacter);
            details.textWrappingMode = TextWrappingModes.Normal;
            SetAnchors(details.rectTransform, startupSelectionRequired ? new Vector2(0.46f, 0.43f) : new Vector2(0.45f, 0.47f),
                startupSelectionRequired ? new Vector2(0.94f, 0.64f) : new Vector2(0.97f, 0.80f));

            string actionLabel = DLWFamilyPresentation.IsChild(onlineCharacter) ? GameLocalization.Text("dlw.character_selection.under_guardianship") : startupSelectionRequired && online
                ? GameLocalization.Text("dlw.identity.select_character_action")
                : active ? GameLocalization.Text("dlw.roster.active_character") : controllable ? GameLocalization.Text("dlw.roster.switch") : GameLocalization.Text("dlw.roster.unavailable");
            Button select = CreateButton(card.rectTransform, "Select", actionLabel,
                active ? new Color(0.25f, 0.16f, 0.035f, 1f) : new Color(0.025f, 0.18f, 0.22f, 1f),
                accent, 32f);
            SetAnchors(select.image.rectTransform, new Vector2(0.45f, 0.04f), new Vector2(0.97f, 0.24f));
            select.interactable = controllable && (!active || (startupSelectionRequired && online));
            string capturedId = character.CharacterId;
            select.onClick.AddListener(() => SelectCharacter(capturedId, online));
            if (startupSelectionRequired)
                DLWCharacterSelectionMenuSkin.ApplySurface(select.image, "row-shell",
                    new Color(.025f, .12f, .16f, 1f));
            else if (slumsRegistered) DLWPhoneHudStyle.StationButton(select);

            if (startupSelectionRequired)
            {
                // Entry is only a character picker; gameplay tools belong inside the world.
                Button favorite = CreateStartupFavorite(card.rectTransform, capturedId);
                foreach (TMP_Text text in card.GetComponentsInChildren<TMP_Text>(true))
                    DLWCharacterSelectionMenuSkin.ApplyFont(text);
                if (startupListMode)
                {
                    SetAnchors(avatarBounds, new Vector2(.025f,.08f), new Vector2(.19f,.92f));
                    SetAnchors(name.rectTransform, new Vector2(.21f,.56f), new Vector2(.61f,.91f));
                    SetAnchors(details.rectTransform, new Vector2(.21f,.08f), new Vector2(.64f,.56f));
                    name.fontSizeMax = 30f;
                    details.fontSizeMax = 23f;
                    SetAnchors(favorite.image.rectTransform, new Vector2(.64f,.31f), new Vector2(.71f,.69f));
                    RectTransform rowButton = select.image.rectTransform;
                    SetAnchors(rowButton, new Vector2(.73f,.18f), new Vector2(.97f,.82f));
                    TMP_Text rowCaption = select.GetComponentInChildren<TMP_Text>(true);
                    rowCaption.fontSize = rowCaption.fontSizeMax = 25f;
                    rowCaption.fontSizeMin = 16f;
                    rowCaption.textWrappingMode = TextWrappingModes.Normal;
                    return;
                }
                SetAnchors(avatarBounds, new Vector2(.035f,.25f), new Vector2(.37f,.90f));
                SetAnchors(name.rectTransform, new Vector2(.40f,.64f), new Vector2(.86f,.88f));
                name.fontSize = name.fontSizeMax = 30f;
                name.fontSizeMin = 24f;
                SetAnchors(details.rectTransform, new Vector2(.40f,.30f), new Vector2(.96f,.62f));
                details.fontSize = details.fontSizeMax = 24f;
                details.fontSizeMin = 20f;
                SetAnchors(favorite.image.rectTransform, new Vector2(.88f,.84f), new Vector2(.96f,.96f));
                TMP_Text caption = select.GetComponentInChildren<TMP_Text>(true);
                caption.fontSize = caption.fontSizeMax = 27f;
                caption.fontSizeMin = 18f;
                caption.textWrappingMode = TextWrappingModes.NoWrap;
                RectTransform buttonRect = select.image.rectTransform;
                SetAnchors(buttonRect,new Vector2(.5f,.115f),new Vector2(.5f,.115f));
                buttonRect.pivot=new Vector2(.5f,.5f);
                select.gameObject.AddComponent<DLWCharacterSelectionButtonFit>();
                return;
            }

            SetAnchors(details.rectTransform, new Vector2(.45f,.54f), new Vector2(.97f,.80f));
            SetAnchors(select.image.rectTransform, new Vector2(.45f,.035f), new Vector2(.97f,.215f));

            Button shortcut = CreateButton(card.rectTransform, "DragCharacterShortcut", "В быстрый слот",
                new Color(.035f, .13f, .16f, 1f), accent, 23f);
            SetAnchors(shortcut.image.rectTransform, new Vector2(.025f, .035f), new Vector2(.43f, .215f));
            bool canPin = online && controllable && onlineCharacter != null && !startupSelectionRequired;
            shortcut.interactable = canPin;
            shortcut.onClick.AddListener(() => SetStatus("Удерживайте значок переноса и перетащите персонажа в свободный слот.", false));
            if (canPin) DLWCharacterQuickSlotsRuntime.BindSource(shortcut, "character:" + capturedId);

            Button characteristics = CreateButton(card.rectTransform, "Characteristics",
                "Характеристики", new Color(0.035f, 0.13f, 0.16f, 1f),
                new Color(.56f, .79f, .84f, 1f), 23f);
            SetAnchors(characteristics.image.rectTransform,
                new Vector2(0.45f, 0.385f), new Vector2(0.97f, 0.525f));
            characteristics.interactable = online && onlineCharacter != null && !startupSelectionRequired;
            characteristics.onClick.AddListener(() =>
                DLWCharacterCharacteristicsRuntime.Open(uiRoot, onlineCharacter));

            Button inventory = CreateButton(card.rectTransform, "Inventory", "Инвентарь",
                new Color(0.07f, 0.09f, 0.18f, 1f), new Color(.48f, .74f, 1f, 1f), 23f);
            SetAnchors(inventory.image.rectTransform,
                new Vector2(0.45f, 0.23f), new Vector2(0.97f, 0.37f));
            inventory.interactable = online && onlineCharacter != null && !startupSelectionRequired;
            inventory.onClick.AddListener(() =>
                DLWCharacterCharacteristicsRuntime.Open(uiRoot, onlineCharacter, true));
            if (online && !startupSelectionRequired)
                DLWCharacterQuickSlotsRuntime.BindSource(inventory, "character-inventory");
            CharacterActionIcon(characteristics, "activity", new Vector2(.45f,.28f), new Vector2(.61f,.49f), accent);
            CharacterActionIcon(inventory, "package", new Vector2(.63f,.28f), new Vector2(.79f,.49f), accent);
            CharacterActionIcon(shortcut, "move", new Vector2(.81f,.28f), new Vector2(.97f,.49f), accent);

            SetAnchors(avatarBounds, new Vector2(.025f, .34f), new Vector2(.43f, .82f));
            PlayerGender gender = character.Gender;
            if (gender == PlayerGender.NotSpecified && !string.IsNullOrEmpty(character.PortraitId))
            {
                if (character.PortraitId.StartsWith("male_", StringComparison.OrdinalIgnoreCase)) gender = PlayerGender.Male;
                else if (character.PortraitId.StartsWith("female_", StringComparison.OrdinalIgnoreCase)) gender = PlayerGender.Female;
            }
            string genderKey = gender == PlayerGender.Male ? "gender-male" :
                gender == PlayerGender.Female ? "gender-female" : "gender-unknown";
            Image genderIcon = DLWPhoneHudStyle.Icon(card.rectTransform, genderKey,
                new Color(.68f, .8f, .88f, 1f), 38f, 0f, "GenderIcon");
            genderIcon.rectTransform.anchorMin = genderIcon.rectTransform.anchorMax = new Vector2(.225f, .90f);
            genderIcon.rectTransform.pivot = new Vector2(.5f, .5f);
            genderIcon.rectTransform.anchoredPosition = Vector2.zero;
            Button needs = CreateButton(card.rectTransform, "NeedsTab", GameLocalization.Text("dlw.roster.needs"),
                new Color(.035f, .13f, .16f, 1f), accent, 26f);
            SetAnchors(needs.image.rectTransform, new Vector2(.025f, .23f), new Vector2(.43f, .315f));
            needs.onClick.AddListener(() => OpenCharacterSection(character, "Needs", GameLocalization.Text("dlw.roster.needs")));
            Button relationships = CreateButton(card.rectTransform, "RelationshipsTab", GameLocalization.Text("dlw.roster.relationships"),
                new Color(.035f, .13f, .16f, 1f), accent, 26f);
            SetAnchors(relationships.image.rectTransform, new Vector2(.025f, .132f), new Vector2(.43f, .217f));
            relationships.onClick.AddListener(() => OpenCharacterSection(character, "Relationships", GameLocalization.Text("dlw.roster.relationships")));
            Button traits = CreateButton(card.rectTransform, "TraitsTab", GameLocalization.Text("dlw.roster.traits"),
                new Color(.035f, .13f, .16f, 1f), accent, 26f);
            SetAnchors(traits.image.rectTransform, new Vector2(.025f, .035f), new Vector2(.43f, .12f));
            traits.onClick.AddListener(() => OpenCharacterSection(character, "Traits", GameLocalization.Text("dlw.roster.character_traits")));
            SetAnchors(name.rectTransform, new Vector2(.45f, .80f), new Vector2(.835f, .96f));
            Button mood = CreateButton(card.rectTransform, "Mood", "Состояние загружается",
                Color.clear, new Color(.55f, .62f, .68f), 20f);
            CharacterActionIcon(mood, "info", new Vector2(.85f, .815f), new Vector2(.975f, .96f),
                new Color(.55f, .62f, .68f));
            mood.image.color = Color.clear;
            mood.onClick.AddListener(() => OpenCharacterSection(character, "Needs", GameLocalization.Text("dlw.roster.needs")));
            moodButtons[capturedId] = mood;
            int moodVersion = NextMoodVersion(capturedId);
            if (online)
                StartCoroutine(DLWCharacterNeedsService.Fetch(capturedId, response =>
                {
                    if (mood == null || !moodButtons.TryGetValue(capturedId, out var current) || current != mood) return;
                    if (response.success) RefreshMood(capturedId, response, moodVersion);
                }));
            if (sector34Roster)
            {
                DLWCharacterSelectionMenuSkin.ApplyFont(name);
                name.fontSize = name.fontSizeMax = 42f;
                name.fontSizeMin = 30f;
                name.color = new Color(.89f, .85f, .78f, 1f);
                DLWCharacterSelectionMenuSkin.ApplyFont(details);
                details.fontSize = details.fontSizeMax = 30f;
                details.fontSizeMin = 24f;
                details.color = new Color(.78f, .74f, .67f, 1f);
                StyleSector34Button(select, 30f);
                StyleSector34Button(needs, 28f);
                StyleSector34Button(relationships, 28f);
                StyleSector34Button(traits, 28f);
                genderIcon.color = new Color(.82f, .66f, .43f, 1f);
                foreach (Button action in new[] { characteristics, inventory, shortcut, mood })
                {
                    StyleSector34Surface(action.image, false);
                    ColorBlock colors = action.colors;
                    colors.normalColor = Color.white;
                    colors.highlightedColor = new Color(1f, .95f, .85f, 1f);
                    colors.pressedColor = new Color(.72f, .61f, .46f, 1f);
                    colors.selectedColor = Color.white;
                    action.colors = colors;
                    // Mood keeps its server-confirmed status colour.
                    if (action == mood) continue;
                    Transform icon = action.transform.Find("ActionIcon");
                    if (icon != null && icon.TryGetComponent(out Image glyph))
                        glyph.color = action.interactable ? new Color(.82f, .66f, .43f, 1f)
                            : new Color(.48f, .46f, .41f, .65f);
                }
            }
        }

        private Button CreateStartupFavorite(RectTransform card, string characterId)
        {
            Image surface = CreateImage(card, "Favorite", Color.clear);
            surface.raycastTarget = true;
            Button button = surface.gameObject.AddComponent<Button>();
            button.targetGraphic = surface;
            Image icon = CreateImage(surface.rectTransform, "FavoriteIcon", Color.white);
            Stretch(icon.rectTransform, new Vector2(5f, 5f), new Vector2(-5f, -5f));
            void RefreshIcon()
            {
                bool selected = DLWCharacterSelectionMenuSkin.IsFavorite(characterId);
                DLWCharacterSelectionMenuSkin.ApplyIcon(icon,
                    selected ? "icon-favorite-selected" : "icon-favorite",
                    Color.white);
                button.gameObject.name = selected ? "FavoriteSelected" : "Favorite";
            }
            button.onClick.AddListener(() =>
            {
                DLWCharacterSelectionMenuSkin.ToggleFavorite(characterId);
                RefreshIcon();
            });
            RefreshIcon();
            return button;
        }

        private static PlayerGender ParseCharacterGender(string gender)
        {
            if (string.Equals(gender, "male", StringComparison.OrdinalIgnoreCase)) return PlayerGender.Male;
            if (string.Equals(gender, "female", StringComparison.OrdinalIgnoreCase)) return PlayerGender.Female;
            return PlayerGender.NotSpecified;
        }

        private int NextMoodVersion(string characterId)
        {
            moodVersions.TryGetValue(characterId, out int version);
            moodVersions[characterId] = ++version;
            return version;
        }

        private void RefreshMood(string characterId, DLWCharacterNeedsResponse response, int version)
        {
            if (!moodVersions.TryGetValue(characterId, out int currentVersion) || currentVersion != version ||
                !moodButtons.TryGetValue(characterId, out Button button) || button == null) return;
            float total = 0f;
            foreach (var need in response.needs) total += need.value;
            float average = response.livingConditionsVersion > 0 && response.mood != null && response.mood.verified
                ? response.mood.value : total / response.needs.Length;
            if (response.livingConditionsVersion > 0 && (response.mood == null || !response.mood.verified))
            {
                DLWPhoneHudStyle.Icon(button.image.rectTransform, "info", new Color(.65f, .7f, .75f), 42f, 0f, "ActionIcon");
                button.GetComponentInChildren<TMP_Text>(true).text = "Жильё ещё не подтверждено";
                return;
            }
            string key = average >= 60f ? "mood-happy" : average >= 30f ? "mood-neutral" : "mood-angry";
            string title = average >= 60f ? "Доволен" : average >= 30f ? "Нейтральное состояние" : "Недоволен";
            Color color = average >= 60f ? new Color(.3f, .88f, .55f, 1f) :
                average >= 30f ? new Color(1f, .82f, .2f, 1f) : new Color(1f, .34f, .27f, 1f);
            var icon = DLWPhoneHudStyle.Icon(button.image.rectTransform, key, color, 42f, 0f, "ActionIcon");
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = icon.rectTransform.pivot = new Vector2(.5f, .5f);
            icon.rectTransform.anchoredPosition = Vector2.zero;
            button.GetComponentInChildren<TMP_Text>(true).text = title;
        }

        private void OpenCharacterSection(GameCharacterProfileData character, string sectionId, string caption)
        {
            if (character != null)
                OpenCharacterSection(character.CharacterId, character.Nickname, sectionId, caption);
        }

        private void OpenCharacterSection(string characterId, string nickname, string sectionId, string caption)
        {
            if (string.IsNullOrEmpty(characterId) || selectionInFlight) return;
            bool sector34 = IsSector34Page || sectionId == "Needs" &&
                SceneManager.GetActiveScene().name == "DLW_ShadowsQuarter";
            bool returnToRoster = sector34 && window != null &&
                (window.activeSelf || restoreRosterAfterSection);
            CloseCharacterSectionWithoutRestore();
            RectTransform pageHost = sector34 ? ResolveRootCanvas(uiRoot) : uiRoot;
            Image shade = CreateImage(pageHost, "Character" + sectionId + "Shade",
                sector34 ? new Color(.125f, .153f, .161f, 1f) : new Color(0f, .008f, .018f, .82f));
            Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            characterSectionWindow = shade.gameObject;
            if (sector34)
            {
                shade.gameObject.AddComponent<DLWSector34InformationFullscreen>();
                restoreRosterAfterSection = returnToRoster;
                if (window != null) window.SetActive(false);
            }
            DLWGameplayModalGuard.Attach(characterSectionWindow);
            Image card = CreatePanel(shade.rectTransform, "Character_" + sectionId + "_" + characterId,
                new Color(.012f, .03f, .048f, .99f), new Color(.95f, .65f, .2f, .92f));
            if (sector34)
            {
                SetAnchors(card.rectTransform, Vector2.zero, Vector2.one);
                card.enabled = false;
                foreach (Outline outline in card.GetComponents<Outline>()) outline.enabled = false;
            }
            else
            {
                RectTransform source = (RectTransform)window.transform.Find("CharacterSwitcherCard");
                card.rectTransform.anchorMin = source.anchorMin;
                card.rectTransform.anchorMax = source.anchorMax;
                card.rectTransform.pivot = source.pivot;
                card.rectTransform.offsetMin = source.offsetMin;
                card.rectTransform.offsetMax = source.offsetMax;
            }

            TMP_Text title = CreateText(card.rectTransform, "Title", caption, sector34 ? 52f : 44f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            title.color = sector34 ? new Color(.89f, .85f, .78f) : new Color(.96f, .8f, .44f, 1f);
            SetAnchors(title.rectTransform, sector34 ? new Vector2(.045f, .88f) : new Vector2(.035f, .88f),
                sector34 ? new Vector2(.68f, .97f) : new Vector2(.78f, .96f));
            TMP_Text characterName = CreateText(card.rectTransform, "CharacterName", nickname, sector34 ? 32f : 30f,
                FontStyles.Normal, TextAlignmentOptions.Left);
            characterName.richText = false;
            characterName.color = sector34 ? new Color(.82f, .66f, .43f) : new Color(.68f, .8f, .88f, 1f);
            SetAnchors(characterName.rectTransform, sector34 ? new Vector2(.047f, .81f) : new Vector2(.035f, .805f),
                sector34 ? new Vector2(.68f, .875f) : new Vector2(.78f, .87f));
            Image body = CreatePanel(card.rectTransform, "Content",
                new Color(.007f, .02f, .034f, .96f), new Color(.18f, .55f, .68f, .65f));
            SetAnchors(body.rectTransform, sector34 ? new Vector2(.045f, .07f) : new Vector2(.035f, .08f),
                sector34 ? new Vector2(.955f, .79f) : new Vector2(.965f, .785f));
            if (sector34) StyleSector34Surface(body, false);
            Button close = CreateButton(card.rectTransform, "CloseSection",
                GameLocalization.Text(sector34 ? "common.back" : "dlw.roster.close"),
                new Color(.14f, .055f, .025f, 1f), new Color(.95f, .55f, .43f, 1f), 34f);
            if (sector34)
            {
                SetAnchors(close.image.rectTransform, new Vector2(.82f, .87f), new Vector2(.955f, .97f));
                StyleSector34Button(close, 34f);
            }
            else
            {
                CharacterActionIcon(close, "close", new Vector2(.885f, .865f), new Vector2(.965f, .975f),
                    new Color(.94f,.73f,.35f));
                DLWObjectWindowUi.PositionHeaderAction(close, 20f);
            }
            close.onClick.AddListener(CloseCharacterSection);
            characterSectionWindow.transform.SetAsLastSibling();
            if (sectionId == "Relationships")
            {
                Button refresh = CreateButton(card.rectTransform, "RefreshRelationships", GameLocalization.Text("dlw.needs.refresh"),
                    new Color(.03f, .18f, .2f, 1f), new Color(.56f, .79f, .84f, 1f), 32f);
                CharacterActionIcon(refresh, "refresh", new Vector2(.79f, .865f), new Vector2(.87f, .975f),
                    new Color(.56f, .79f, .84f, 1f));
                DLWObjectWindowUi.PositionHeaderAction(refresh, 112f);
                if (sector34) StyleSector34HeaderAction(refresh, .70f, .80f);
                int generation = characterSectionGeneration;
                refresh.onClick.AddListener(() => LoadRelationships(characterId, body.rectTransform, refresh, generation));
                LoadRelationships(characterId, body.rectTransform, refresh, generation);
            }
            else if (sectionId == "Traits")
            {
                int generation = characterSectionGeneration;
                Button refresh = CreateButton(card.rectTransform, "RefreshTraits", GameLocalization.Text("dlw.needs.refresh"), Color.white, new Color(.56f, .79f, .84f), 26f);
                CharacterActionIcon(refresh, "refresh", new Vector2(.79f, .865f), new Vector2(.87f, .975f), new Color(.56f, .79f, .84f));
                DLWObjectWindowUi.PositionHeaderAction(refresh, 112f);
                if (sector34) StyleSector34HeaderAction(refresh, .70f, .80f);
                refresh.onClick.AddListener(() => LoadTraits(characterId, body.rectTransform, refresh, generation));
                LoadTraits(characterId, body.rectTransform, refresh, generation);
            }
            else if (sectionId == "Needs")
            {
                Button refresh = CreateButton(card.rectTransform, "RefreshNeeds", GameLocalization.Text("dlw.needs.refresh"),
                    new Color(.03f, .18f, .2f, 1f), new Color(.56f, .79f, .84f, 1f), 32f);
                CharacterActionIcon(refresh, "refresh", new Vector2(.79f, .865f), new Vector2(.87f, .975f),
                    new Color(.56f, .79f, .84f, 1f));
                DLWObjectWindowUi.PositionHeaderAction(refresh, 112f);
                if (sector34)
                {
                    body.name = "Sector34NeedsContent";
                    StyleNeedsPage(card, title, characterName, body, refresh, close);
                    Button pin = CreateButton(card.rectTransform, "PlaceNeedsMonitor",
                        GameLocalization.Text("dlw.needs.monitor.place"), Color.white, new Color(.82f,.66f,.43f), 28f);
                    SetAnchors(pin.image.rectTransform, new Vector2(.64f,.795f), new Vector2(.96f,.86f));
                    StyleSector34Button(pin, 28f);
                    pin.interactable = characterId == DLWOnlineCharacterRosterService.ActiveCharacterId;
                    CanvasGroup pageGroup = shade.GetComponent<CanvasGroup>();
                    if (pageGroup == null) pageGroup = shade.gameObject.AddComponent<CanvasGroup>();
                    pin.gameObject.AddComponent<DLWNeedsHudDragSource>().Configure(
                        DLWCharacterQuickSlotsRuntime.WorkspaceRoot, pageGroup, characterId, Close);
                }
                int generation = characterSectionGeneration;
                refresh.onClick.AddListener(() => LoadNeeds(characterId, body.rectTransform, refresh, generation));
                LoadNeeds(characterId, body.rectTransform, refresh, generation);
                SetAnchors(body.rectTransform, sector34 ? new Vector2(.045f, .25f) : new Vector2(.035f, .235f),
                    sector34 ? new Vector2(.955f, .79f) : new Vector2(.965f, .785f));
                BuildSelfCareFooter(characterId, card.rectTransform, body.rectTransform, refresh, generation);
            }

        }

        private void LoadTraits(string characterId, RectTransform body, Button refresh, int generation)
        {
            refresh.interactable = false;
            ShowRelationshipMessage(body, GameLocalization.Text("dlw.roster.traits.loading"));
            StartCoroutine(DLWCharacterTraitsService.Fetch(characterId, response =>
            {
                if (generation != characterSectionGeneration || body == null) return;
                refresh.interactable = true;
                if (!response.success)
                {
                    ShowRelationshipMessage(body, GameLocalization.Text(response.error == "invalid-session"
                        ? "dlw.roster.sections.session_expired" : "dlw.roster.traits.load_failed"));
                    return;
                }
                ClearRelationshipBody(body);
                if (response.traits.Length == 0)
                {
                    ShowRelationshipMessage(body, GameLocalization.Text("dlw.roster.traits.empty"));
                    return;
                }
                for (int i = 0; i < response.traits.Length && i < 3; i++)
                {
                    var trait = response.traits[i];
                    if (trait == null || string.IsNullOrEmpty(trait.id)) continue;
                    string traitTitle = LocalizedTraitText(trait, "title");
                    string traitGroup = LocalizedTraitText(trait, "group");
                    string traitDescription = LocalizedTraitText(trait, "description");
                    float top = .97f - i * .31f;
                    Image row = CreatePanel(body, "Trait_" + trait.id, new Color(.02f, .055f, .078f, .99f), new Color(.22f, .34f, .4f, .7f));
                    SetAnchors(row.rectTransform, new Vector2(.02f, top - .285f), new Vector2(.98f, top));
                    Image icon = DLWPhoneHudStyle.Icon(row.rectTransform, trait.icon, new Color(.3f, .85f, .94f), 52f, 0f);
                    icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(.065f, .5f);
                    icon.rectTransform.anchoredPosition = Vector2.zero;
                    TMP_Text title = CreateText(row.transform, "TraitTitle", traitTitle + " · " + traitGroup, 32f, FontStyles.Bold, TextAlignmentOptions.Left);
                    title.richText = false;
                    title.color = new Color(.96f, .8f, .44f);
                    SetAnchors(title.rectTransform, new Vector2(.13f, .55f), new Vector2(.97f, .94f));
                    TMP_Text description = CreateText(row.transform, "TraitDescription", traitDescription, 26f, FontStyles.Normal, TextAlignmentOptions.Left);
                    description.richText = false;
                    description.enableAutoSizing = true;
                    description.fontSizeMin = 20f;
                    description.fontSizeMax = 26f;
                    SetAnchors(description.rectTransform, new Vector2(.13f, .08f), new Vector2(.97f, .55f));
                }
            }));
        }

        private static string LocalizedTraitText(DLWCharacterTraitRecord trait, string field)
        {
            string fallback = field == "title" ? trait.title : field == "group" ? trait.group : trait.description;
            string key = "dlw.trait." + trait.id + "." + field;
            string localized = GameLocalization.Text(key);
            return string.IsNullOrEmpty(localized) || string.Equals(localized, key, StringComparison.Ordinal)
                ? fallback : localized;
        }

        private sealed class SelfCareView
        {
            public Button Start, Observe, Cancel;
            public TMP_Text Status, ModeLabel;
            public DLWCharacterSelfCareResponse State;
            public bool InFlight;
            public int Revision;
            public string TransactionId, Error;
        }

        private readonly Dictionary<string, string> selfCareTransactions = new Dictionary<string, string>();

        private void BuildSelfCareFooter(string characterId, RectTransform card, RectTransform body, Button refresh, int generation)
        {
            var view = new SelfCareView();
            bool sector34 = body.name == "Sector34NeedsContent";
            Color accent = sector34 ? new Color(.82f,.66f,.43f) : new Color(.3f, .85f, .94f, 1f);
            view.Status = CreateText(card, "SelfCareStatus", GameLocalization.Text("dlw.selfcare.checking"), 22f, FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchors(view.Status.rectTransform, new Vector2(.04f, .155f), new Vector2(.96f, .225f));
            view.Status.enableAutoSizing = true;
            view.Status.fontSizeMin = 17f;
            view.Start = CreateButton(card, "StartSelfCare", GameLocalization.Text("dlw.selfcare.enable"), new Color(.02f, .1f, .13f, 1f), accent, 27f);
            CharacterActionIcon(view.Start, "selfcare-manual", new Vector2(.885f, .035f), new Vector2(.965f, .145f), accent);
            view.Observe = CreateButton(card, "ObserveSelfCare", GameLocalization.Text("dlw.selfcare.observe"), new Color(.02f, .1f, .13f, 1f), accent, 27f);
            SetAnchors(view.Observe.GetComponent<RectTransform>(), new Vector2(.30f, .035f), new Vector2(.64f, .145f));
            view.Cancel = CreateButton(card, "CancelSelfCare", GameLocalization.Text("dlw.selfcare.disable"), new Color(.14f, .055f, .025f, 1f), new Color(.95f, .55f, .43f, 1f), 27f);
            CharacterActionIcon(view.Cancel, "selfcare-auto", new Vector2(.885f, .035f), new Vector2(.965f, .145f), new Color(.3f, .88f, .55f, 1f));
            view.ModeLabel = CreateText(card, "SelfCareMode", GameLocalization.Text("dlw.selfcare.manual"), 20f, FontStyles.Bold, TextAlignmentOptions.Right);
            SetAnchors(view.ModeLabel.rectTransform, new Vector2(.70f, .04f), new Vector2(.875f, .14f));
            view.ModeLabel.enableAutoSizing = true;
            view.ModeLabel.fontSizeMin = 17f;
            view.ModeLabel.fontSizeMax = 22f;
            if (sector34)
            {
                foreach (TMP_Text text in new[] { view.Status, view.ModeLabel })
                {
                    DLWCharacterSelectionMenuSkin.ApplyFont(text);
                    text.fontSize = text.fontSizeMax = 28f;
                    text.fontSizeMin = 24f;
                    text.color = new Color(.87f,.82f,.72f);
                }
                StyleSector34Surface(view.Start.image, false);
                StyleSector34Surface(view.Cancel.image, false);
                StyleSector34Button(view.Observe, 30f);
            }
            view.Start.interactable = false;
            view.Observe.gameObject.SetActive(false);
            view.Cancel.gameObject.SetActive(false);
            view.Start.onClick.AddListener(() => ChangeSelfCare(characterId, "mode", view, body, refresh, generation));
            view.Cancel.onClick.AddListener(() => ChangeSelfCare(characterId, "mode", view, body, refresh, generation));
            view.Observe.onClick.AddListener(() =>
            {
                if (view.InFlight || requestInFlight) return;
                if (DLWOnlineCharacterRosterService.ActiveCharacterId == characterId)
                {
                    Close();
                    DLWOnlineWorldRuntime.NotifyLocalCharacterSelectionChanged();
                }
                else SelectCharacter(characterId, true);
            });
            StartCoroutine(PollSelfCare(characterId, view, body, refresh, generation));
        }

        private IEnumerator PollSelfCare(string characterId, SelfCareView view, RectTransform body, Button refresh, int generation)
        {
            var delay = new WaitForSecondsRealtime(2f);
            while (generation == characterSectionGeneration && body != null)
            {
                if (!view.InFlight)
                {
                    int revision = view.Revision;
                    yield return DLWCharacterSelfCareService.Send(characterId, null, null, response =>
                    {
                        if (generation != characterSectionGeneration || body == null || revision != view.Revision) return;
                        bool completed = view.State?.HasCurrentActivity == true && response.success && !response.HasCurrentActivity;
                        // Do not discard an active, confirmed outing after a temporary poll failure.
                        // The next bounded poll retries and a successful response replaces it.
                        if (response.success)
                        {
                            view.State = response;
                            view.Error = null;
                        }
                        else view.Error = response.error;
                        RenderSelfCare(view);
                        if (completed) LoadNeeds(characterId, body, refresh, generation);
                    });
                }
                yield return delay;
            }
        }

        private static void RenderSelfCare(SelfCareView view)
        {
            var state = view.State;
            var activity = state?.currentActivity;
            bool active = state?.HasCurrentActivity == true;
            bool automatic = state?.autoEnabled == true;
            view.ModeLabel.text = GameLocalization.Text(automatic ? "dlw.selfcare.auto" : "dlw.selfcare.manual");
            view.ModeLabel.color = automatic ? new Color(.3f, .88f, .55f, 1f) : new Color(.3f, .85f, .94f, 1f);
            view.Start.gameObject.SetActive(!automatic);
            view.Observe.gameObject.SetActive(active);
            view.Cancel.gameObject.SetActive(automatic);
            view.Start.interactable = !view.InFlight && state != null && state.success;
            view.Observe.interactable = !view.InFlight;
            view.Cancel.interactable = !view.InFlight && state != null && state.success;
            if (view.InFlight) { view.Status.text = GameLocalization.Text("dlw.selfcare.sending"); return; }
            if (!string.IsNullOrEmpty(view.Error)) { view.Status.text = SelfCareErrorText(view.Error); return; }
            if (state == null || !state.success) { view.Status.text = SelfCareErrorText(state?.error); return; }
            if (active)
                view.Status.text = activity.cancelRequested ? GameLocalization.Text("dlw.selfcare.finishing") :
                    GameLocalization.Format(activity.phase == "approach" || activity.phase == "travel"
                        ? "dlw.selfcare.travelling" : "dlw.selfcare.active", LocalizedSelfCareActivityTitle(activity),
                        Mathf.CeilToInt(activity.remainingSeconds));
            else if (automatic)
                view.Status.text = state.autoWaitReason == "character-busy" ? GameLocalization.Text("dlw.selfcare.auto_busy") :
                    string.IsNullOrEmpty(state.autoWaitReason) || state.autoWaitReason == "selfcare-not-needed" ? GameLocalization.Text("dlw.selfcare.auto_monitoring") :
                    GameLocalization.Format("dlw.selfcare.auto_reason", SelfCareErrorText(state.autoWaitReason));
            else if (state.plan?.steps == null || state.plan.steps.Length == 0)
                view.Status.text = state.lastResult != null && !string.IsNullOrEmpty(state.lastResult.error) ?
                    SelfCareErrorText(state.lastResult.error) : GameLocalization.Text("dlw.selfcare.not_needed");
            else
                view.Status.text = GameLocalization.Format("dlw.selfcare.plan", state.plan.priceSolars,
                    state.plan.waterCost, state.plan.rationCost);
        }

        private void ChangeSelfCare(string characterId, string action, SelfCareView view, RectTransform body, Button refresh, int generation)
        {
            if (view.InFlight || generation != characterSectionGeneration || body == null) return;
            string transactionId;
            if (action == "cancel") transactionId = view.State?.currentActivity?.transactionId;
            else if (!selfCareTransactions.TryGetValue(characterId, out transactionId))
                selfCareTransactions[characterId] = transactionId = Guid.NewGuid().ToString("N");
            if (string.IsNullOrEmpty(transactionId)) return;
            view.InFlight = true;
            bool enableAuto = view.State?.autoEnabled != true;
            int modeRevision = view.State?.modeRevision ?? 0;
            view.Error = null;
            ++view.Revision;
            RenderSelfCare(view);
            StartCoroutine(DLWCharacterSelfCareService.Send(characterId, action, transactionId, response =>
            {
                if (response.success)
                {
                    selfCareTransactions.Remove(characterId);
                    DLWOnlineWorldRuntime.NotifyLocalCharacterSelectionChanged();
                }
                else if (response.error != "selfcare-unavailable") selfCareTransactions.Remove(characterId);
                if (generation != characterSectionGeneration || body == null) return;
                view.InFlight = false;
                view.Error = response.success ? null : response.error;
                if (response.success) view.State = response;
                RenderSelfCare(view);
                if (response.success) LoadNeeds(characterId, body, refresh, generation);
            }, enableAuto, modeRevision));
        }

        private void LoadNeeds(string characterId, RectTransform body, Button refresh, int generation)
        {
            if (generation != characterSectionGeneration || body == null) return;
            string session = ProfileService.GetCurrentSessionToken();
            if (needsSnapshotSession != session)
            {
                needsSnapshots.Clear();
                needsSnapshotSession = session;
            }
            int requestGeneration = ++needsRequestGeneration;
            int moodVersion = NextMoodVersion(characterId);
            refresh.interactable = false;
            bool hasSnapshot = needsSnapshots.TryGetValue(characterId, out DLWCharacterNeedsResponse snapshot) &&
                snapshot != null && snapshot.success;
            // Preserve confirmed values during refresh. The disabled refresh control is enough
            // feedback and avoids a full-window "loading" state while a character is eating.
            if (hasSnapshot) RenderNeeds(body, snapshot);
            else ShowRelationshipMessage(body, GameLocalization.Text("dlw.needs.loading"));
            StartCoroutine(DLWCharacterNeedsService.Fetch(characterId, response =>
            {
                if (response.success) RefreshMood(characterId, response, moodVersion);
                if (generation != characterSectionGeneration || requestGeneration != needsRequestGeneration || body == null) return;
                refresh.interactable = true;
                if (!response.success)
                {
                    if (!hasSnapshot)
                        ShowRelationshipMessage(body, GameLocalization.Text(response.error == "invalid-session"
                            ? "dlw.roster.sections.session_expired" : response.error == "character-not-owned"
                                ? "dlw.roster.relationships.not_owned" : "dlw.needs.load_failed"));
                    return;
                }
                needsSnapshots[characterId] = response;
                RenderNeeds(body, response);
            }));
        }

        private static void RenderNeeds(RectTransform body, DLWCharacterNeedsResponse response)
        {
            var needs = response.needs;
            bool sector34 = body.name == "Sector34NeedsContent";
            ClearRelationshipBody(body);
            for (int i = 0; i < DLWCharacterNeedsService.Ids.Length; i++)
            {
                string id = DLWCharacterNeedsService.Ids[i];
                DLWCharacterNeedRecord need = Array.Find(needs, entry => entry.needId == id);
                bool unverified = id == "privacy" && response.livingConditionsVersion > 0 &&
                    (response.housing == null || !response.housing.verified);
                Color accent = unverified ? new Color(.65f, .7f, .75f) : need.value >= 60 ? new Color(.3f, .88f, .55f, 1f) :
                    need.value >= 30 ? new Color(1f, .72f, .25f, 1f) : new Color(1f, .34f, .27f, 1f);
                float x = .02f + (i % 2) * .49f;
                float top = .975f - (i / 2) * .24f;
                Image card = CreatePanel(body, "Need_" + id, new Color(.02f, .055f, .078f, .99f),
                    new Color(.22f, .34f, .4f, .7f));
                SetAnchors(card.rectTransform, new Vector2(x, top - .22f), new Vector2(x + .47f, top));
                string iconKey = id switch
                {
                    "food" => "food", "rest" => "need-rest", "social" => "users",
                    "recreation" => "mood-happy", "comfort" => "need-comfort",
                    "hygiene" => "need-hygiene", "safety" => "shield",
                    "privacy" => "need-privacy", _ => "info"
                };
                RectTransform iconArea = new GameObject("NeedIconArea", typeof(RectTransform)).GetComponent<RectTransform>();
                iconArea.SetParent(card.transform, false);
                SetAnchors(iconArea, new Vector2(.025f, .1f), new Vector2(.18f, .9f));
                if (sector34) StyleSector34Surface(card, false);
                Image iconSurface = CreateImage(iconArea, "NeedIconSurface", Color.white);
                if (sector34) StyleSector34Surface(iconSurface, false);
                else DLWPhoneHudStyle.ApplyGlass(iconSurface);
                iconSurface.raycastTarget = false;
                var iconAspect = iconSurface.gameObject.AddComponent<AspectRatioFitter>();
                iconAspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                iconAspect.aspectRatio = 1f;
                Image icon = DLWPhoneHudStyle.Icon(iconSurface.rectTransform, iconKey,
                    sector34 ? new Color(.82f,.66f,.43f) : new Color(.3f, .85f, .94f, 1f), 42f, 0f);
                SetAnchors(icon.rectTransform, new Vector2(.23f, .23f), new Vector2(.77f, .77f));
                TMP_Text name = CreateText(card.transform, "Name", GameLocalization.Text("dlw.needs." + id), 28f,
                    FontStyles.Bold, TextAlignmentOptions.Left);
                name.color = new Color(.86f, .92f, .96f, 1f);
                SetAnchors(name.rectTransform, new Vector2(.21f, .53f), new Vector2(.74f, .95f));
                name.enableAutoSizing = true; name.fontSizeMin = 22f; name.fontSizeMax = 28f;
                TMP_Text value = CreateText(card.transform, "Value", unverified ? "—" : need.value + "/" + need.maximum, 28f,
                    FontStyles.Bold, TextAlignmentOptions.Right);
                value.color = accent;
                SetAnchors(value.rectTransform, new Vector2(.74f, .53f), new Vector2(.965f, .95f));
                Image track = CreateImage(card.transform, "NeedTrack", new Color(.07f, .13f, .17f, 1f));
                SetAnchors(track.rectTransform, new Vector2(.21f, .35f), new Vector2(.96f, .47f));
                Image fill = CreateImage(track.transform, "NeedFill", accent);
                SetAnchors(fill.rectTransform, Vector2.zero, new Vector2(unverified ? 0f : need.value / (float)need.maximum, 1f));
                bool showDecay = response.needBalanceVersion >= 1 &&
                    (id == "food" || id == "rest" || id == "hygiene" || id == "social" || id == "recreation");
                TMP_Text state = CreateText(card.transform, "State", showDecay ? NeedDecayCaption(need) :
                    unverified ? GameLocalization.Text("dlw.needs.housing_unverified") :
                    id == "privacy" && response.housing != null ? HousingCaption(response.housing.kind) :
                    id == "comfort" && response.comfort != null ? GameLocalization.Format("dlw.needs.comfort_caption", response.comfort.target) :
                    id == "social" ? GameLocalization.Text("dlw.needs.social_hint") :
                    id == "safety" ? GameLocalization.Text("dlw.needs.safety_hint") :
                    NeedStateText(need.value), 21f,
                    FontStyles.Normal, TextAlignmentOptions.Left);
                state.color = accent;
                SetAnchors(state.rectTransform, new Vector2(.21f, .025f), new Vector2(.96f, .31f));
                if (sector34)
                {
                    foreach (TMP_Text text in card.GetComponentsInChildren<TMP_Text>(true))
                        DLWCharacterSelectionMenuSkin.ApplyFont(text);
                    name.color = new Color(.91f,.87f,.79f);
                    name.fontSize = name.fontSizeMax = 34f; name.fontSizeMin = 27f;
                    value.fontSize = 32f;
                    track.color = new Color(.085f,.105f,.107f);
                    state.fontSize = state.fontSizeMax = 26f; state.fontSizeMin = 24f;
                    state.enableAutoSizing = true;
                    state.textWrappingMode = TextWrappingModes.Normal;
                }
                else if (showDecay)
                {
                    state.textWrappingMode = TextWrappingModes.NoWrap;
                    state.enableAutoSizing = true;
                    state.fontSizeMin = 14f;
                    state.fontSizeMax = 21f;
                }
            }
        }

        private static void StyleNeedsPage(Image card, TMP_Text title, TMP_Text characterName,
            Image body, Button refresh, Button back)
        {
            StyleSector34Surface(card, true);
            card.enabled = true;
            StyleSector34Surface(body, true);
            foreach (TMP_Text text in new[] { title, characterName })
                DLWCharacterSelectionMenuSkin.ApplyFont(text);
            title.fontSize = 48f;
            characterName.fontSize = 32f;
            SetAnchors(title.rectTransform, new Vector2(.045f,.885f), new Vector2(.60f,.97f));
            SetAnchors(characterName.rectTransform, new Vector2(.047f,.81f), new Vector2(.60f,.88f));
            StyleNeedsAction(refresh, .64f, .80f);
            StyleNeedsAction(back, .82f, .96f);
        }

        private static void StyleNeedsAction(Button button, float left, float right)
        {
            RectTransform rect = button.transform as RectTransform;
            RectTransform parent = rect.parent as RectTransform;
            if (parent != null && parent.name.EndsWith("Bounds", StringComparison.Ordinal))
            {
                SetAnchors(parent, new Vector2(left,.875f), new Vector2(right,.97f));
                SetAnchors(rect, Vector2.zero, Vector2.one);
            }
            else SetAnchors(rect, new Vector2(left,.875f), new Vector2(right,.97f));
            foreach (AspectRatioFitter fitter in button.GetComponents<AspectRatioFitter>()) fitter.enabled = false;
            foreach (Transform child in button.transform)
                if (child.name.Contains("ActionIcon")) child.gameObject.SetActive(false);
            StyleSector34Button(button, 32f);
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                SetAnchors(label.rectTransform, new Vector2(.05f,.08f), new Vector2(.95f,.92f));
                label.enableAutoSizing = true;
                label.fontSizeMin = 26f;
                label.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }

        private static string NeedDecayCaption(DLWCharacterNeedRecord need)
        {
            string rate = need.decayPerHour == 0f ? GameLocalization.Text("dlw.needs.decay_zero") :
                GameLocalization.Format("dlw.needs.decay_rate", need.decayPerHour.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
            return GameLocalization.Format("dlw.needs.decay_caption", rate, NeedStateText(need.value));
        }

        private static string HousingCaption(string kind) => kind switch
        {
            "basic_hive" => GameLocalization.Text("dlw.needs.housing_hive"),
            "temporary_shelter" => GameLocalization.Text("dlw.needs.housing_shelter"),
            "none" => GameLocalization.Text("dlw.needs.housing_none"),
            _ => GameLocalization.Text("dlw.needs.housing_unverified")
        };

        private static string NeedStateText(int value) => GameLocalization.Text(value < 15 ? "dlw.needs.critical" :
            value < 30 ? "dlw.needs.severe" : value < 60 ? "dlw.needs.attention" : "dlw.needs.satisfied");

        private static string LocalizedSelfCareActivityTitle(DLWCharacterSelfCareActivity activity)
        {
            string key = activity?.station == "tavern" && activity.title == "Сытный паёк" ? "dlw.selfcare.activity.meal" :
                activity?.station == "tavern" && activity.title == "Роскошный паёк" ? "dlw.selfcare.activity.luxury_meal" :
                activity?.station == "hive" && activity.title == "Освежиться" ? "dlw.selfcare.activity.wash" :
                activity?.station == "hive" && activity.title == "Принять душ" ? "dlw.selfcare.activity.shower" : string.Empty;
            return string.IsNullOrEmpty(key) ? activity?.title ?? string.Empty : GameLocalization.Text(key);
        }

        private static string SelfCareErrorText(string error)
        {
            if (error == "selfcare-no-route" || error == "social-route-unavailable")
                return GameLocalization.Text("dlw.selfcare.error.no_route");
            string key = error switch
            {
                "invalid-session" => "dlw.roster.sections.session_expired",
                "character-not-owned" => "dlw.roster.relationships.not_owned",
                "character-busy" => "dlw.selfcare.error.character_busy",
                "social-presence-required" => "dlw.selfcare.error.presence_required",
                "selfcare-not-needed" => "dlw.selfcare.not_needed",
                "selfcare-mode-conflict" => "dlw.selfcare.error.mode_conflict",
                "not-enough-sol" => "dlw.selfcare.error.not_enough_sol",
                "water-stock-empty" => "dlw.selfcare.error.water_empty",
                "ration-stock-empty" => "dlw.selfcare.error.rations_empty",
                "resident-status-required" => "dlw.selfcare.error.resident_required",
                "selfcare-housing-required" => "dlw.selfcare.error.housing_required",
                "character-busy-selfcare" => "dlw.selfcare.error.already_active",
                "selfcare-not-found" => "dlw.selfcare.error.not_found",
                _ => "dlw.selfcare.error.unavailable"
            };
            return GameLocalization.Text(key);
        }

        private void LoadRelationships(string characterId, RectTransform body, Button refresh, int generation)
        {
            if (generation != characterSectionGeneration || body == null) return;
            int requestGeneration = ++relationshipsRequestGeneration;
            refresh.interactable = false;
            ShowRelationshipMessage(body, GameLocalization.Text("dlw.roster.relationships.loading"));
            StartCoroutine(DLWCharacterRelationshipsService.Fetch(characterId, response =>
            {
                if (generation != characterSectionGeneration || requestGeneration != relationshipsRequestGeneration || body == null) return;
                refresh.interactable = true;
                if (!response.success)
                {
                    string message = GameLocalization.Text(response.error switch
                    {
                        "invalid-session" => "dlw.roster.sections.session_expired",
                        "character-not-owned" => "dlw.roster.relationships.not_owned",
                        _ => "dlw.roster.relationships.load_failed",
                    });
                    ShowRelationshipMessage(body, message);
                    return;
                }
                RenderRelationships(body, characterId, response.relationships, null, refresh, generation);
                StartCoroutine(PollRelationshipSocial(characterId, body, response.relationships,
                    refresh, generation, requestGeneration));
            }));
        }

        private IEnumerator PollRelationshipSocial(string characterId, RectTransform body,
            DLWCharacterRelationshipRecord[] relationships, Button refresh, int generation, int requestGeneration)
        {
            DLWCharacterSocialActivity lastActivity = null;
            bool refreshOpinions = true;
            float nextOpinionRefresh = 0f;
            while (generation == characterSectionGeneration && requestGeneration == relationshipsRequestGeneration &&
                body != null && body.gameObject.activeInHierarchy)
            {
                DLWCharacterSocialResponse social = null;
                yield return DLWCharacterSocialService.Send(characterId, null, null, value => social = value);
                if (generation != characterSectionGeneration || requestGeneration != relationshipsRequestGeneration ||
                    body == null || !body.gameObject.activeInHierarchy) yield break;
                if (social != null && social.success)
                {
                    if (lastActivity != null && social.currentActivity == null)
                    {
                        RefreshSocialMood(lastActivity.sourceCharacterId);
                        RefreshSocialMood(lastActivity.targetCharacterId);
                        refreshOpinions = true;
                    }
                    lastActivity = social.currentActivity;
                }
                if (social?.success == true && (refreshOpinions || Time.unscaledTime >= nextOpinionRefresh))
                {
                    DLWCharacterRelationshipsResponse updated = null;
                    yield return DLWCharacterRelationshipsService.Fetch(characterId, value => updated = value);
                    if (generation != characterSectionGeneration || requestGeneration != relationshipsRequestGeneration ||
                        body == null || !body.gameObject.activeInHierarchy) yield break;
                    if (updated?.success == true && updated.relationships != null)
                    {
                        relationships = updated.relationships;
                        refreshOpinions = false;
                        nextOpinionRefresh = Time.unscaledTime + 10f;
                    }
                }
                RenderRelationships(body, characterId, relationships, social, refresh, generation);
                yield return new WaitForSecondsRealtime(2f);
            }
        }

        private static void ClearRelationshipBody(RectTransform body)
        {
            for (int i = body.childCount - 1; i >= 0; i--)
            {
                GameObject child = body.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }

        private static void ShowRelationshipMessage(RectTransform body, string message)
        {
            ClearRelationshipBody(body);
            TMP_Text text = CreateText(body, "Message", message, 30f, FontStyles.Normal, TextAlignmentOptions.Center);
            text.color = new Color(.68f, .8f, .88f, 1f);
            SetAnchors(text.rectTransform, new Vector2(.06f, .25f), new Vector2(.94f, .75f));
        }

        private void RenderRelationships(RectTransform body, string sourceId, DLWCharacterRelationshipRecord[] relationships,
            DLWCharacterSocialResponse social, Button refresh, int generation)
        {
            if (relationshipRowsBody == body && relationshipRowViews.Count > 0 &&
                relationshipRowViews[0].Root != null && relationshipRowViews[0].Root.gameObject.activeInHierarchy)
            {
                foreach (var view in relationshipRowViews)
                {
                    var relation = Array.Find(relationships, entry => entry != null && entry.characterId == view.TargetId);
                    if (relation == null || view.Opinion == null) continue;
                    view.Opinion.text = relation.score > 0 ? "+" + relation.score : relation.score.ToString();
                    view.Opinion.color = relation.score > 0 ? new Color(.3f, .88f, .55f, 1f) :
                        relation.score < 0 ? new Color(1f, .34f, .27f, 1f) : new Color(.68f, .8f, .88f, 1f);
                }
                UpdateRelationshipRows(sourceId, social);
                return;
            }
            relationshipRowsBody = body;
            relationshipRowViews.Clear();
            ScrollRect previousScroll = body.GetComponentInChildren<ScrollRect>();
            float scrollPosition = previousScroll != null ? previousScroll.verticalNormalizedPosition : 1f;
            ClearRelationshipBody(body);
            var entries = new List<DLWCharacterRelationshipRecord>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in relationships)
                if (entry != null && !string.IsNullOrWhiteSpace(entry.characterId) &&
                    entry.characterId != sourceId && seen.Add(entry.characterId)) entries.Add(entry);
            if (entries.Count == 0)
            {
                ShowRelationshipMessage(body, GameLocalization.Text("dlw.roster.relationships.empty"));
                return;
            }
            TMP_Text heading = CreateText(body, "Heading", "Отношение к персонажам рода", 28f,
                FontStyles.Normal, TextAlignmentOptions.Left);
            heading.color = new Color(.68f, .8f, .88f, 1f);
            SetAnchors(heading.rectTransform, new Vector2(.025f, .88f), new Vector2(.975f, .98f));
            Image viewportImage = CreateImage(body, "RelationshipsViewport", Color.clear);
            viewportImage.raycastTarget = true;
            RectTransform viewport = viewportImage.rectTransform;
            SetAnchors(viewport, new Vector2(.02f, .025f), new Vector2(.98f, .86f));
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = new GameObject("RelationshipsList", typeof(RectTransform), typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter)).GetComponent<RectTransform>();
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0f, 1f); content.anchorMax = Vector2.one;
            content.pivot = new Vector2(.5f, 1f); content.sizeDelta = Vector2.zero;
            var layout = content.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 12f; layout.padding = new RectOffset(8, 8, 8, 8);
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport; scroll.content = content;
            scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 38f;
            foreach (var entry in entries)
            {
                Image row = CreatePanel(content, "Relationship_" + entry.characterId,
                    new Color(.02f, .055f, .078f, .99f), new Color(.22f, .34f, .4f, .7f));
                var size = row.gameObject.AddComponent<LayoutElement>();
                size.minHeight = size.preferredHeight = 142f;
                TMP_Text name = CreateText(row.transform, "Name", entry.nickname, 34f,
                    FontStyles.Bold, TextAlignmentOptions.Left);
                name.richText = false; name.color = new Color(.86f, .92f, .96f, 1f);
                SetAnchors(name.rectTransform, new Vector2(.025f, .55f), new Vector2(.60f, .94f));
                TMP_Text role = CreateText(row.transform, "Role", entry.role, 23f,
                    FontStyles.Normal, TextAlignmentOptions.Left);
                role.richText = false; role.color = new Color(.68f, .8f, .88f, 1f);
                SetAnchors(role.rectTransform, new Vector2(.025f, .33f), new Vector2(.60f, .56f));
                TMP_Text score = CreateText(row.transform, "Opinion", entry.score > 0 ? "+" + entry.score : entry.score.ToString(),
                    42f, FontStyles.Bold, TextAlignmentOptions.Center);
                score.color = entry.score > 0 ? new Color(.3f, .88f, .55f, 1f) :
                    entry.score < 0 ? new Color(1f, .34f, .27f, 1f) : new Color(.68f, .8f, .88f, 1f);
                SetAnchors(score.rectTransform, new Vector2(.61f, .39f), new Vector2(.74f, .92f));
                Button talk = CreateButton(row.transform, "Talk", "Поговорить",
                    new Color(.035f, .13f, .16f, 1f), new Color(.56f, .79f, .84f), 25f);
                SetAnchors(talk.image.rectTransform, new Vector2(.76f, .36f), new Vector2(.975f, .90f));
                TMP_Text availability = CreateText(row.transform, "TalkAvailability", "", 21f,
                    FontStyles.Normal, TextAlignmentOptions.Left);
                availability.color = new Color(.68f, .8f, .88f, 1f);
                availability.raycastTarget = false;
                SetAnchors(availability.rectTransform, new Vector2(.025f, .025f), new Vector2(.975f, .30f));
                Button cancel = CreateButton(row.transform, "CancelConversation", "Отменить",
                    new Color(.16f, .045f, .035f, 1f), new Color(1f, .57f, .42f), 25f);
                SetAnchors(cancel.image.rectTransform, new Vector2(.76f, .27f), new Vector2(.975f, .59f));
                Image track = CreateImage(row.transform, "ConversationProgressTrack", new Color(.04f, .10f, .14f, 1f));
                track.raycastTarget = false;
                SetAnchors(track.rectTransform, new Vector2(.025f, .04f), new Vector2(.975f, .09f));
                Image fill = CreateImage(track.transform, "ConversationProgress", new Color(.3f, .8f, .7f, 1f));
                fill.raycastTarget = false;
                SetAnchors(fill.rectTransform, Vector2.zero, Vector2.one);
                var view = new RelationshipRowView { Root = row, TargetId = entry.characterId, Size = size,
                    Talk = talk, TalkLabel = talk.GetComponentInChildren<TMP_Text>(), Cancel = cancel,
                    Availability = availability, Opinion = score, Progress = fill, Track = track.gameObject };
                relationshipRowViews.Add(view);
                talk.onClick.AddListener(() =>
                {
                    if (view.Activity != null) ObserveConversation(sourceId, view.Activity);
                    else TalkToCharacter(sourceId, view.TargetId, body, refresh, generation);
                });
                cancel.onClick.AddListener(() => CancelConversation(sourceId, view.Activity, body, refresh, generation));
                StartCoroutine(AnimateConversationProgress(view, generation));
            }
            UpdateRelationshipRows(sourceId, social);
            scroll.verticalNormalizedPosition = scrollPosition;
        }

        private void UpdateRelationshipRows(string sourceId, DLWCharacterSocialResponse social)
        {
            foreach (RelationshipRowView view in relationshipRowViews)
            {
                if (view.Root == null) continue;
                DLWCharacterSocialTarget option = social?.success == true && social.targets != null ?
                    Array.Find(social.targets, target => target != null && target.characterId == view.TargetId) : null;
                DLWCharacterSocialActivity activity = social?.success == true ? social.currentActivity : null;
                bool talking = activity != null &&
                    ((activity.sourceCharacterId == sourceId && activity.targetCharacterId == view.TargetId) ||
                     (activity.targetCharacterId == sourceId && activity.sourceCharacterId == view.TargetId));
                view.Activity = talking ? activity : null;
                view.ReceivedAt = Time.unscaledTime;
                view.Size.minHeight = view.Size.preferredHeight = talking ? 180f : 142f;
                view.TalkLabel.text = talking ? "Наблюдать" : "Поговорить";
                view.Talk.interactable = !socialActionInFlight && (talking ? !requestInFlight :
                    activity == null && option != null && option.canTalk);
                SetAnchors(view.Talk.image.rectTransform, new Vector2(.76f, talking ? .62f : .36f),
                    new Vector2(.975f, talking ? .94f : .90f));
                view.Cancel.gameObject.SetActive(talking);
                view.Cancel.interactable = talking && !socialActionInFlight && !string.IsNullOrWhiteSpace(activity.transactionId);
                view.Track.SetActive(talking);
                SetAnchors(view.Availability.rectTransform, new Vector2(.025f, talking ? .095f : .025f),
                    new Vector2(talking ? .735f : .975f, .30f));
                if (!talking)
                    view.Availability.text = social == null ? "Проверяем возможность разговора…" :
                        !social.success ? SocialMessage(social.error) : option == null ? "Разговор недоступен" :
                        option.canTalk ? "" : SocialMessage(option.reason, option.cooldownSeconds);
            }
        }

        private void ObserveConversation(string sourceId, DLWCharacterSocialActivity activity)
        {
            if (socialActionInFlight || requestInFlight || activity == null) return;
            string activeId = DLWOnlineCharacterRosterService.ActiveCharacterId;
            if (activeId == activity.sourceCharacterId || activeId == activity.targetCharacterId)
            {
                Close();
                DLWOnlineWorldRuntime.NotifyLocalCharacterSelectionChanged();
            }
            else
                SelectCharacter(sourceId, true);
        }

        private void CancelConversation(string sourceId, DLWCharacterSocialActivity activity,
            RectTransform body, Button refresh, int generation)
        {
            if (socialActionInFlight || activity == null || string.IsNullOrWhiteSpace(activity.transactionId) ||
                generation != characterSectionGeneration || body == null) return;
            socialActionInFlight = true;
            int operationVersion = ++socialOperationVersion;
            ++relationshipsRequestGeneration;
            refresh.interactable = false;
            ShowRelationshipMessage(body, "Отменяем встречу…");
            StartCoroutine(DLWCharacterSocialService.Send(activity.sourceCharacterId, null, activity.transactionId, response =>
            {
                if (operationVersion != socialOperationVersion) return;
                socialActionInFlight = false;
                if (response.success)
                    DLWOnlineWorldRuntime.NotifyLocalCharacterSelectionChanged();
                if (generation != characterSectionGeneration || body == null) return;
                refresh.interactable = true;
                if (response.success) LoadRelationships(sourceId, body, refresh, generation);
                else ShowRelationshipMessage(body, SocialMessage(response.error));
            }, true));
        }

        private IEnumerator AnimateConversationProgress(RelationshipRowView view, int generation)
        {
            var refreshDelay = new WaitForSecondsRealtime(.1f);
            while (generation == characterSectionGeneration && view.Root != null && view.Root.gameObject.activeInHierarchy)
            {
                if (view.Activity != null)
                {
                    float left = Mathf.Max(0f, view.Activity.remainingSeconds - (Time.unscaledTime - view.ReceivedAt));
                    float duration = Mathf.Max(1f, view.Activity.durationSeconds);
                    view.Progress.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(1f - left / duration), 1f);
                    bool approaching = view.Activity.phase == "approach";
                    view.Availability.text = left > 0f ? (approaching ? "Летят на встречу" : "Беседа") +
                        " · осталось " + Mathf.CeilToInt(left) + " сек." :
                        approaching ? "Ожидаем прибытия и начала беседы" : "Завершаем беседу · ожидаем подтверждения";
                }
                yield return refreshDelay;
            }
        }

        internal static string SocialMessage(string reason, int cooldownSeconds = 0)
        {
            switch (reason)
            {
                case "invalid-session": return "Сессия завершена. Войдите снова.";
                case "character-not-owned": return "Персонаж больше не входит в ваш род.";
                case "active-character-required":
                case "social-active-character-required": return "Переключитесь на одного из участников разговора.";
                case "social-presence-required": return "Ожидаем текущую позицию персонажа. Нажмите «Обновить».";
                case "social-character-busy": return "Один из персонажей занят.";
                case "social-character-returning": return "Персонаж возвращается домой.";
                case "social-in-progress": return "Идёт беседа.";
                case "social-conversation-active": return "Персонаж уже разговаривает.";
                case "social-different-place": return "Персонажи находятся в разных местах.";
                case "social-too-far": return "Подойдите ближе к персонажу.";
                case "social-cooldown": return cooldownSeconds > 0 ?
                    "Следующий разговор через " + Mathf.CeilToInt(cooldownSeconds / 60f) + " мин. Нажмите «Обновить»." :
                    "Нужно немного подождать перед следующим разговором.";
                case "social-need-full": return "Потребность в общении уже удовлетворена.";
                default: return "Разговор недоступен. Нажмите «Обновить».";
            }
        }

        private void TalkToCharacter(string sourceId, string targetId, RectTransform body, Button refresh, int generation)
        {
            if (socialActionInFlight || generation != characterSectionGeneration || body == null) return;
            socialActionInFlight = true;
            int operationVersion = ++socialOperationVersion;
            refresh.interactable = false;
            string key = sourceId + ":" + targetId;
            if (!socialTransactions.TryGetValue(key, out string transactionId))
                socialTransactions[key] = transactionId = Guid.NewGuid().ToString("N");
            ++relationshipsRequestGeneration;
            ShowRelationshipMessage(body, "Разговор…");
            StartCoroutine(DLWCharacterSocialService.Send(sourceId, targetId, transactionId, response =>
            {
                if (operationVersion != socialOperationVersion) return;
                socialActionInFlight = false;
                if (response.success)
                {
                    socialTransactions.Remove(key);
                    if (response.currentActivity == null)
                    {
                        RefreshSocialMood(sourceId);
                        RefreshSocialMood(targetId);
                    }
                }
                else if (response.error != "social-unavailable" && response.error != "character-social-unavailable")
                    socialTransactions.Remove(key);
                if (generation != characterSectionGeneration || body == null) return;
                refresh.interactable = true;
                if (response.success) LoadRelationships(sourceId, body, refresh, generation);
                else ShowRelationshipMessage(body, SocialMessage(response.error));
            }));
        }

        private void RefreshSocialMood(string characterId)
        {
            int version = NextMoodVersion(characterId);
            StartCoroutine(DLWCharacterNeedsService.Fetch(characterId, needs =>
            {
                if (needs.success) RefreshMood(characterId, needs, version);
            }));
        }

        private void CloseCharacterSection()
        {
            characterSectionGeneration++;
            if (characterSectionWindow != null)
            {
                characterSectionWindow.SetActive(false);
                Destroy(characterSectionWindow);
                characterSectionWindow = null;
            }
            bool restore = restoreRosterAfterSection;
            restoreRosterAfterSection = false;
            if (restore && isActiveAndEnabled && window != null)
            {
                window.SetActive(true);
                window.transform.SetAsLastSibling();
            }
        }

        private void CloseCharacterSectionWithoutRestore()
        {
            restoreRosterAfterSection = false;
            CloseCharacterSection();
        }

        private bool IsSector34Page => uiRoot != null && uiRoot.gameObject.scene.name == "DLW_ShadowsQuarter";

        private static RectTransform ResolveRootCanvas(RectTransform source)
        {
            Canvas canvas = source != null ? source.GetComponentInParent<Canvas>() : null;
            return canvas != null && canvas.rootCanvas.transform is RectTransform root ? root : source;
        }

        private static void StyleSector34Surface(Image image, bool root)
        {
            if (image == null) return;
            image.transform.Find("GlassSurface")?.gameObject.SetActive(false);
            image.overrideSprite = null;
            image.sprite = root ? null : global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Sector34InformationV01/button");
            image.type = Image.Type.Sliced;
            image.color = root ? new Color(.125f, .153f, .161f, 1f) : Color.white;
            foreach (Shadow shadow in image.GetComponents<Shadow>()) shadow.enabled = false;
        }

        private static void StyleSector34Button(Button button, float fontSize)
        {
            if (button == null || button.image == null) return;
            StyleSector34Surface(button.image, false);
            button.image.raycastTarget = true;
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                DLWCharacterSelectionMenuSkin.ApplyFont(label);
                label.gameObject.SetActive(true);
                label.fontSize = label.fontSizeMax = fontSize;
                label.fontSizeMin = Mathf.Max(24f, fontSize - 7f);
                label.color = new Color(.89f, .85f, .78f, 1f);
                label.textWrappingMode = TextWrappingModes.Normal;
            }
        }

        private static void StyleSector34HeaderAction(Button button, float left, float right)
        {
            if (button == null) return;
            RectTransform bounds = button.transform.parent as RectTransform;
            if (bounds != null) SetAnchors(bounds, new Vector2(left, .87f), new Vector2(right, .97f));
            StyleSector34Button(button, 30f);
        }

        internal static void CharacterActionIcon(Button button, string iconKey, Vector2 min, Vector2 max, Color accent)
        {
            button.GetComponentInChildren<TMP_Text>().gameObject.SetActive(false);
            var bounds = new GameObject(button.name + "Bounds", typeof(RectTransform)).GetComponent<RectTransform>();
            bounds.SetParent(button.transform.parent, false);
            SetAnchors(bounds, min, max);
            button.transform.SetParent(bounds, false);
            // The button was laid out in the card before it became an icon-only
            // control. Reset its anchors after reparenting so the old card-space
            // anchors cannot stretch it across the profile text and tab rows.
            SetAnchors(button.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
            var aspect = button.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 1f;
            button.transition = Selectable.Transition.ColorTint;
            button.image.overrideSprite = null;
            DLWPhoneHudStyle.ApplyGlass(button.image);
            button.image.color = Color.white;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.3f,1.3f,1.3f,1f);
            colors.pressedColor = new Color(.55f,.8f,.9f,1f);
            colors.selectedColor = Color.white;
            button.colors = colors;
            Image icon = DLWPhoneHudStyle.Icon(button.image.rectTransform, iconKey,
                button.interactable ? accent : new Color(.35f,.40f,.43f,.6f), 42f, 0f, "ActionIcon");
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = icon.rectTransform.pivot = new Vector2(.5f,.5f);
            icon.rectTransform.anchoredPosition = Vector2.zero;
        }

        private void SelectCharacter(string characterId, bool online)
        {
            if (requestInFlight || EntryMainTransitionFx.IsTransitionActive)
                return;
            if (online)
                foreach (var candidate in DLWOnlineCharacterRosterService.Characters)
                    if (candidate != null && candidate.characterId == characterId && DLWFamilyPresentation.IsChild(candidate))
                    { SetStatus("Ребёнок находится под опекой. Полёты и работа недоступны.", true); return; }
            DLWPlayerCapsuleController capsule = FindAnyObjectByType<DLWPlayerCapsuleController>();
            capsule?.HoldPosition();
            if (DLWGlobalNavigationService.IsActive)
                DLWGlobalNavigationService.Cancel("Маршрут остановлен при смене персонажа.");

            if (online)
            {
                requestInFlight = true;
                selectionInFlight = true;
                closeButton.interactable = false;
                SetStatus(startupSelectionRequired
                    ? GameLocalization.Text("dlw.character_selection.transferring")
                    : "СЕРВЕР ПЕРЕДАЁТ УПРАВЛЕНИЕ...", false);
                StartCoroutine(DLWOnlineCharacterRosterService.Select(characterId, (success, error) =>
                {
                    requestInFlight = false;
                    selectionInFlight = false;
                    closeButton.interactable = true;
                    if (success)
                    {
                        DLWOnlineWorldRuntime.NotifyLocalCharacterSelectionChanged();
                        DLWOnlineCharacterRosterService.TryGetActive(out DLWOnlineCharacterRecord active);
                        bool observing = active != null &&
                            (active.busyReason == "imperial-contract" || active.busyReason == "social");
                        SetStatus((observing ? "РЕЖИМ НАБЛЮДЕНИЯ: " : "УПРАВЛЕНИЕ ПЕРЕДАНО: ") +
                            (active != null ? active.nickname : characterId), false);
                        if (!DLWCharacterControlTransfer.Begin(active, out string transferError, useDoors: startupSelectionRequired))
                            SetStatus(transferError, true);
                        else if (startupSelectionRequired)
                            CompleteStartupSelection();
                        else
                            Close();
                    }
                    else SetStatus(LocalizeOnlineError(error), true);
                }));
                return;
            }

            bool alreadyActive = string.Equals(GameCharacterProfileStore.ActiveCharacterId,
                characterId, StringComparison.Ordinal);
            if (alreadyActive || GameCharacterProfileStore.Select(characterId, out string error))
            {
                GameCharacterProfileData active = GameCharacterProfileStore.Current;
                SetStatus("Управление передано персонажу: " + active.Nickname, false);
                if (startupSelectionRequired)
                    CompleteStartupSelection();
            }
            else
                SetStatus(error, true);
        }

        private static string OnlineLocation(string characterId)
        {
            IReadOnlyList<DLWOnlineCharacterRecord> characters = DLWOnlineCharacterRosterService.Characters;
            for (int i = 0; i < characters.Count; i++)
            {
                DLWOnlineCharacterRecord entry = characters[i];
                if (entry == null || !string.Equals(entry.characterId, characterId, StringComparison.Ordinal)) continue;
                string state = entry.activityState == "returning_home" ? " · ВОЗВРАЩАЕТСЯ ДОМОЙ" :
                    entry.isBusy ? " · ЗАНЯТ" : entry.activityState == "active" ? " · " + GameLocalization.Text("dlw.roster.active") : "";
                return (string.IsNullOrWhiteSpace(entry.locationId) ? "?" : entry.locationId) + state;
            }
            return "?";
        }

        private void OnCharactersChanged()
        {
            RegisterQuickActions();
            RefreshLauncher();
            if (window != null && window.activeSelf)
                Rebuild();
        }

        private void OnOnlineRosterChanged()
        {
            RegisterQuickActions();
            DLWOnlineWorldRuntime.NotifyLocalCharacterSelectionChanged();
            RefreshLauncher();
            if (window != null && window.activeSelf)
                Rebuild();
        }

        private void RefreshOnlineRoster(bool userRequested)
        {
            if (requestInFlight)
                return;
            requestInFlight = true;
            if (userRequested)
                SetStatus(startupSelectionRequired
                    ? GameLocalization.Text("dlw.character_selection.refreshing")
                    : "ОБНОВЛЕНИЕ ONLINE-СОСТАВА...", false);
            StartCoroutine(DLWOnlineCharacterRosterService.Refresh((success, error) =>
            {
                requestInFlight = false;
                if (success)
                {
                    SetReauthenticationVisible(false);
                    if (window != null && window.activeSelf)
                        SetStatus(startupSelectionRequired
                            ? GameLocalization.Text("dlw.character_selection.synced")
                            : "ONLINE-СОСТАВ СИНХРОНИЗИРОВАН.", false);
                }
                else if (window != null && window.activeSelf)
                {
                    SetReauthenticationVisible(error == "invalid-session");
                    Rebuild(true);
                    SetStatus(startupSelectionRequired
                        ? LocalizeOnlineError(error) + (error == "invalid-session"
                            ? " · НАЖМИТЕ «ВОЙТИ СНОВА»" : " · НАЖМИТЕ «ОБНОВИТЬ»")
                        : "ONLINE НЕДОСТУПЕН · ПОКАЗАН ЛОКАЛЬНЫЙ РЕЗЕРВ: " + LocalizeOnlineError(error), true);
                }
            }));
        }

        private void SetReauthenticationVisible(bool visible)
        {
            if (reauthenticateButton != null)
                reauthenticateButton.gameObject.SetActive(visible);
        }

        private void Reauthenticate()
        {
            if (requestInFlight || selectionInFlight) return;
            SetReauthenticationVisible(false);
            ProfileService.I?.PrepareForInteractiveLogin();
            PlayerPrefs.SetInt(StartupSelectionPreferenceKey, 1);
            PlayerPrefs.Save();
            SceneManager.LoadScene("Entry");
        }

        private static string LocalizeOnlineError(string error)
        {
            return error switch
            {
                "invalid-session" => "СЕССИЯ ЗАВЕРШЕНА",
                "character-not-owned" => "ПЕРСОНАЖ БОЛЬШЕ НЕ ПРИНАДЛЕЖИТ ИГРОКУ",
                "invalid-character-id" => "НЕВЕРНЫЙ КОД ПЕРСОНАЖА",
                _ => "СЕРВИС ПЕРСОНАЖЕЙ ВРЕМЕННО НЕДОСТУПЕН"
            };
        }

        private void RefreshLauncher()
        {
            if (launcherText == null)
                return;
            if (DLWOnlineCharacterRosterService.TryGetActive(out DLWOnlineCharacterRecord online))
            {
                launcherText.text = GameLocalization.Text("dlw.roster.characters") + " · " + online.nickname;
                return;
            }
            GameCharacterProfileData active = GameCharacterProfileStore.Current;
            launcherText.text = GameLocalization.Text("dlw.roster.characters") + " · " + (active != null ? active.Nickname : "—");
        }

        private void SetStatus(string value, bool error)
        {
            if (statusText == null)
                return;
            statusText.text = !error && value.StartsWith("ONLINE-СОСТАВ", StringComparison.Ordinal) ? "" : value;
            statusText.color = error
                ? new Color(1f, 0.42f, 0.34f, 1f)
                : new Color(0.55f, 0.86f, 0.96f, 1f);
        }

        private static Image CreatePanel(Transform parent, string name, Color fill, Color border)
        {
            Image image = CreateImage(parent, name, fill);
            Outline outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = border;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            if (name == "CharacterSwitcherCard" || name.StartsWith("Character_"))
                DLWPhoneHudStyle.GlassPanel(image, 34f);
            else DLWPhoneHudStyle.Round(image, 28f, new Color(.22f, .34f, .4f, .7f));
            return image;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            Image image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image))
                .GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Button CreateButton(Transform parent, string name, string label, Color fill,
            Color foreground, float fontSize)
        {
            Image image = CreatePanel(parent, name, fill, foreground);
            image.raycastTarget = true;
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            TMP_Text text = CreateText(image.rectTransform, "Label", label, fontSize,
                FontStyles.Bold, TextAlignmentOptions.Center);
            text.color = foreground;
            Stretch(text.rectTransform, new Vector2(8f, 4f), new Vector2(-8f, -4f));
            DLWPhoneHudStyle.ApplyGlass(image);
            image.pixelsPerUnitMultiplier /= 2.7f;
            return button;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float fontSize,
            FontStyles style, TextAlignmentOptions alignment)
        {
            TMP_Text text = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = alignment;
            text.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(text);
            text.enableAutoSizing = true;
            text.fontSizeMin = 14f; text.fontSizeMax = fontSize;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Truncate;
            return text;
        }

        private static void Stretch(RectTransform rect, Vector2? minimum = null, Vector2? maximum = null)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = minimum ?? Vector2.zero;
            rect.offsetMax = maximum ?? Vector2.zero;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }

    [DisallowMultipleComponent]
    internal sealed partial class DLWCharacterCharacteristicsRuntime : MonoBehaviour
    {
        private const string CharacteristicsPath = "/dynasty/world/characters/";

        internal static IEnumerator LoadSpyManifest(string character, Action<string> completed)
        {
            string token = ProfileService.GetCurrentSessionToken();
            if (string.IsNullOrEmpty(character) || string.IsNullOrEmpty(token)) { completed(null); yield break; }
            string url = BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                CharacteristicsPath + UnityWebRequest.EscapeURL(character) + "/characteristics");
            using var request = UnityWebRequest.Get(url);
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, token);
            request.timeout = 8;
            yield return request.SendWebRequest();
            var response = Parse(request);
            var items = token == ProfileService.GetCurrentSessionToken() && response?.success == true &&
                response.character?.characterId == character ? response.inventory?.items : null;
            completed(items == null ? null : Array.Find(items,
                item => item?.itemId == DLWPersonalItemPresentation.SpyManifestItemId)?.instanceId);
        }
        private static readonly Color Ink = new Color(0.005f, 0.014f, 0.024f, 0.995f);
        private static readonly Color Panel = new Color(0.018f, 0.047f, 0.062f, 0.99f);
        private static readonly Color Gold = new Color(1f, 0.69f, 0.18f, 1f);
        private static readonly Color Cyan = new Color(0.24f, 0.84f, 1f, 1f);
        private static readonly Color Green = new Color(0.3f, 0.88f, 0.55f, 1f);
        private static readonly Color Ivory = new Color(0.94f, 0.95f, 0.91f, 1f);
        private static readonly Color Muted = new Color(0.45f, 0.55f, 0.61f, 1f);
        private static readonly Color Red = new Color(1f, 0.34f, 0.27f, 1f);
        private static readonly Color Sector34Background = new Color(.125f, .153f, .161f, 1f);
        private static readonly Color Sector34Copper = new Color(.82f, .66f, .43f, 1f);
        private static readonly Color Sector34Text = new Color(.89f, .85f, .78f, 1f);

        [Serializable] private sealed class QualificationBonuses
        {
            public int incomeBonusPercent;
            public int cargoBonusPercent;
            public int miningYieldBonusPercent;
            public int patrolHealthBonusPercent;
        }

        [Serializable] private sealed class QualificationTier
        {
            public int level;
            public string title;
            public int requiredCycles;
            public bool obtained;
            public bool next;
        }

        [Serializable] private sealed class WorkQualification
        {
            public string workType;
            public int level;
            public string title;
            public string nextTitle;
            public int completedCycles;
            public int requiredCycles;
            public bool canPromote;
            public int maximumLevel;
            public QualificationTier[] tiers;
            public QualificationBonuses bonuses;
        }

        [Serializable] private sealed class QualificationSummary
        {
            public string characterId;
            public int bestProgress;
            public WorkQualification[] qualifications;
        }

        [Serializable] private sealed class CharacteristicsResponse
        {
            public bool success;
            public string error;
            public DLWOnlineCharacterRecord character;
            public QualificationSummary qualification;
            public CharacterInventorySnapshot inventory;
            public CharacterAbility[] abilities;
            public DLWCharacterAptitudes aptitudes;
        }

        [Serializable] private sealed class CharacterAbility
        {
            public string abilityId;
            public string title;
            public string pathTitle;
            public string pathId;
            public string sourceType;
            public string sourceItemId;
            public string category;
            public string sourceTitle;
            public string status;
            public string description;
            public int charge;
            public int maximumCharge;
            public int chargePerJump;
        }

        [Serializable] private sealed class EchoAnchorState
        {
            public string state;
            public string locationId;
            public string sceneName;
            public float x;
            public float y;
            public float facing;
            public string recordedAt;
            public string title;
            public string name;
            public string sourceInstanceId;
        }

        [Serializable] private sealed class EchoSphereState
        {
            public int capacity;
            public EchoAnchorState[] anchors;
            public int charge;
            public int maximumCharge;
            public int chargePerJump;
        }

        [Serializable] private sealed class CharacterInventoryItem
        {
            public string instanceId;
            public string itemId;
            public string title;
            public string category;
            public string rarity;
            public string iconResourcePath;
            public int quantity;
            public int slotIndex;
            public int protectedSlotIndex;
            public EchoAnchorState echoAnchor;
            public EchoSphereState echoSphere;
        }

        [Serializable] private sealed class CharacterEquipmentSlot
        {
            public string slotId;
            public string instanceId;
            public CharacterInventoryItem item;
        }

        [Serializable] private sealed class CharacterInventorySnapshot
        {
            public long revision;
            public int slotCount;
            public int usedSlots;
            public long cashSolars;
            public CharacterInventoryItem[] items;
            public CharacterEquipmentSlot[] equipment;
            public int protectedCapacity, protectedSlotCount;
            public int cashSlotIndex;
            public bool cashOccupiesSlot, cashSlotOverflow;
            public long protectedSolars;
            public CharacterInventoryItem[] protectedItems;
        }

        [Serializable] private sealed class EchoImprintRequest
        {
            public string token;
            public string connectionId;
            public string operation;
            public string anchorInstanceId;
        }

        [Serializable] private sealed class EchoBindRequest
        {
            public string token;
            public string sphereInstanceId;
            public string anchorInstanceId;
            public long expectedRevision;
        }

        [Serializable] private sealed class EchoReturnRequest
        {
            public string token;
            public string connectionId;
            public string sphereInstanceId;
            public int anchorIndex;
            public long expectedRevision;
            public float portalDiameter;
        }

        [Serializable] private sealed class EchoTransitRequest
        {
            public string token;
            public string connectionId;
            public string transitId;
        }

        [Serializable] private sealed class EchoAnchorNameRequest
        {
            public string token;
            public string characterId;
            public string sphereInstanceId;
            public string anchorSourceInstanceId;
            public string name;
            public long expectedRevision;
        }

        [Serializable] private sealed class EchoOperationResponse
        {
            public bool success;
            public string error;
            public CharacterInventorySnapshot inventory;
            public EchoAnchorState destination;
            public int charge;
            public string transitId;
            public long startedAtUnix;
            public long completesAtUnix;
            public long startedAtUnixMs;
            public long completesAtUnixMs;
            public int durationSeconds;
        }

        private RectTransform uiRoot;
        private GameObject window;
        private RectTransform portraitRoot;
        private Button switchCharacterButton;
        private Action switchCharacterAction;
        private RectTransform qualificationsRoot;
        private RectTransform inventoryRoot;
        private RectTransform abilitiesRoot;
        private RectTransform aptitudesRoot;
        private TMP_Text title;
        private TMP_Text identity;
        private TMP_Text serviceSummary;
        private TMP_Text status;
        private Button refreshButton;
        private Button characteristicsTabButton;
        private Button inventoryTabButton;
        private Button abilitiesTabButton;
        private Button aptitudesTabButton;
        private string quickAbilityId;
        private string abilityCategory = "Магия";
        private string abilityPath;
        private DLWOnlineCharacterRecord selectedCharacter;
        private DLWIceTrainingQuest profileTrainingQuest;
        private bool profileTrainingLoaded;
        private DLWIceTrainingQuest profileOreQuest;
        private bool profileOreLoaded;
        private QualificationSummary qualificationSnapshot;
        private CharacterInventorySnapshot inventorySnapshot;
        private CharacterAbility[] abilitySnapshot = Array.Empty<CharacterAbility>();
        private DLWCharacterAptitudes aptitudeSnapshot;
        private int activeTab;
        private bool requestInFlight;
        private bool teleportAbilityTab;
        private Coroutine imprintRoutine;
        private Coroutine echoTransitRoutine;
        private bool echoTransitCancelRequested;
        private GameObject modalOverlay;
        private int dossierGeneration;
        private bool sector34Style;

        internal static void Open(RectTransform root, DLWOnlineCharacterRecord character,
            bool openInventory = false, Action switchAction = null, bool openAbilities = false, string abilityId = null)
        {
            if (root == null || character == null || string.IsNullOrWhiteSpace(character.characterId)) return;
            // Quick slots live in a scaled child HUD. Reuse the window on the canonical SafeArea.
            var characterUi = root.GetComponentInParent<DLWCharacterSwitcherRuntime>();
            if (characterUi != null) root = characterUi.transform as RectTransform;
            DLWCharacterCharacteristicsRuntime runtime =
                root.GetComponent<DLWCharacterCharacteristicsRuntime>();
            if (runtime == null)
            {
                runtime = root.gameObject.AddComponent<DLWCharacterCharacteristicsRuntime>();
                runtime.uiRoot = root;
                runtime.sector34Style = root.gameObject.scene.name == "DLW_ShadowsQuarter";
                runtime.BuildWindow();
            }
            runtime.switchCharacterAction = switchAction;
            runtime.quickAbilityId = abilityId;
            runtime.abilityCategory = "Магия";
            runtime.abilityPath = null;
            runtime.Show(character, openInventory);
            if (openAbilities)
            {
                runtime.teleportAbilityTab = abilityId == "echo-return";
                runtime.ShowTab(2);
            }
        }

        private void BuildWindow()
        {
            RectTransform pageHost = sector34Style ? ResolveDossierRootCanvas(uiRoot) : uiRoot;
            Image shade = CreateImage(pageHost, "CharacterCharacteristicsShade",
                sector34Style ? Sector34Background : new Color(0f, 0.006f, 0.012f, 0.9f));
            Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            window = shade.gameObject;
            if (sector34Style)
                shade.gameObject.AddComponent<DLWSector34InformationFullscreen>();

            Image card = CreatePanel(shade.rectTransform, "CharacterCharacteristicsWindow", Ink, Gold, 2f);
            DLWGameplayModalGuard.Attach(card.gameObject);
            SetAnchors(card.rectTransform, sector34Style ? Vector2.zero : new Vector2(0.035f, 0.04f),
                sector34Style ? Vector2.one : new Vector2(0.965f, 0.96f));
            if (sector34Style)
            {
                card.enabled = false;
                foreach (Outline outline in card.GetComponents<Outline>()) outline.enabled = false;
            }
            title = CreateText(card.rectTransform, "Title", DossierUi("Досье персонажа","Character dossier","Karakter dosyası","Charakterakte"), sector34Style ? 50f : 34f,
                FontStyles.Bold, TextAlignmentOptions.Left, Gold);
            // Window headings are fixed, not scrolling prose.
            var titleLayout = title.GetComponent<DLWLegacyTextLayout>();
            if (titleLayout != null) titleLayout.enabled = false;
            title.enableAutoSizing = true;
            title.fontSizeMin = sector34Style ? 40f : 18f; title.fontSizeMax = sector34Style ? 50f : 34f;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Truncate;
            SetAnchors(title.rectTransform, sector34Style ? new Vector2(.14f,.905f) : new Vector2(0.15f, 0.88f),
                sector34Style ? new Vector2(.70f,.975f) : new Vector2(0.7f, 0.955f));
            if (sector34Style) StyleDossierText(title, 50f, Sector34Text);
            identity = CreateText(card.rectTransform, "Identity", "СИНХРОНИЗАЦИЯ...", sector34Style ? 26f : 15f,
                FontStyles.Bold, TextAlignmentOptions.TopLeft, Ivory);
            SetAnchors(identity.rectTransform, sector34Style ? new Vector2(.14f,.815f) : new Vector2(0.15f, 0.77f),
                sector34Style ? new Vector2(.72f,.905f) : new Vector2(0.72f, 0.88f));
            // Keep the three-line identity block inside its header lane. A long
            // role/rank must never push text into the tab row below it.
            identity.enableAutoSizing = true;
            identity.fontSizeMin = sector34Style ? 22f : 10f;
            identity.fontSizeMax = sector34Style ? 26f : 15f;
            identity.textWrappingMode = TextWrappingModes.NoWrap;
            identity.overflowMode = TextOverflowModes.Ellipsis;
            if (sector34Style) StyleDossierText(identity, 26f, Sector34Text);
            portraitRoot = new GameObject("Portrait", typeof(RectTransform)).GetComponent<RectTransform>();
            portraitRoot.SetParent(card.rectTransform, false);
            SetAnchors(portraitRoot, sector34Style ? new Vector2(.045f,.815f) : new Vector2(0.045f, 0.77f),
                sector34Style ? new Vector2(.125f,.975f) : new Vector2(0.13f, 0.95f));

            Button close = CreateButton(card.rectTransform, "CloseCharacteristics", GameLocalization.Text("dlw.roster.close"),
                new Color(0.14f, 0.04f, 0.025f, 1f), Red, 14f);
            SetAnchors(close.image.rectTransform, new Vector2(0.82f, 0.89f), new Vector2(0.955f, 0.95f));
            close.onClick.AddListener(Close);
            DLWCharacterSwitcherRuntime.CharacterActionIcon(close, "close", new Vector2(.90f,.87f), new Vector2(.97f,.97f), Red);
            PlaceInventoryHeaderButton(close, 20f);
            if (sector34Style) StyleDossierHeaderButton(close, .91f, .975f, 40f, true);

            switchCharacterButton = CreateButton(card.rectTransform, "SwitchFromProfile", GameLocalization.Text("dlw.roster.switch"),
                new Color(.025f,.14f,.17f,1f), Cyan, 14f);
            SetAnchors(switchCharacterButton.image.rectTransform, new Vector2(.73f,.79f), new Vector2(.955f,.87f));
            switchCharacterButton.onClick.AddListener(() => { Close(); switchCharacterAction?.Invoke(); });
            if (sector34Style) StyleDossierButton(switchCharacterButton, 28f);

            characteristicsTabButton = CreateButton(card.rectTransform, "CharacteristicsTab",
                DossierUi("Характеристики","Characteristics","Özellikler","Eigenschaften"), new Color(0.025f, 0.14f, 0.17f, 1f), Cyan, 13f);
            SetAnchors(characteristicsTabButton.image.rectTransform,
                new Vector2(0.045f, 0.695f), new Vector2(0.245f, 0.755f));
            characteristicsTabButton.onClick.AddListener(() => ShowTab(0));
            if (sector34Style) StyleDossierButton(characteristicsTabButton, 30f);
            inventoryTabButton = CreateButton(card.rectTransform, "InventoryTab", GameLocalization.Text("dlw.inventory.title"),
                new Color(0.055f, 0.07f, 0.15f, 1f), new Color(.48f, .74f, 1f, 1f), 13f);
            SetAnchors(inventoryTabButton.image.rectTransform,
                new Vector2(0.255f, 0.695f), new Vector2(0.425f, 0.755f));
            inventoryTabButton.onClick.AddListener(() => ShowTab(1));
            if (sector34Style) StyleDossierButton(inventoryTabButton, 30f);
            abilitiesTabButton = CreateButton(card.rectTransform, "AbilitiesTab", DossierUi("Способности","Abilities","Yetenekler","Fähigkeiten"),
                new Color(0.08f, 0.045f, 0.14f, 1f), new Color(.72f, .48f, 1f, 1f), 13f);
            SetAnchors(abilitiesTabButton.image.rectTransform,
                new Vector2(0.435f, 0.695f), new Vector2(0.605f, 0.755f));
            abilitiesTabButton.onClick.AddListener(() => ShowTab(2));
            abilitiesTabButton.gameObject.SetActive(sector34Style);
            if (sector34Style) StyleDossierButton(abilitiesTabButton, 30f);

            aptitudesTabButton = CreateButton(card.rectTransform, "AptitudesTab", DossierUi("Склонности","Aptitudes","Yatkınlıklar","Neigungen"),
                new Color(.045f, .07f, .10f, 1f), Gold, 13f);
            aptitudesTabButton.onClick.AddListener(() => ShowTab(3));
            if (sector34Style) StyleDossierButton(aptitudesTabButton, 30f);

            serviceSummary = CreateText(card.rectTransform, "ServiceSummary",
                DossierUi("Личные разряды имперской службы","Personal imperial service ranks","Kişisel imparatorluk hizmet kademeleri","Persönliche Stufen im imperialen Dienst"), 13f, FontStyles.Bold,
                TextAlignmentOptions.Right, Cyan);
            SetAnchors(serviceSummary.rectTransform, new Vector2(0.615f, 0.695f), new Vector2(0.955f, 0.755f));

            Image qualifications = CreatePanel(card.rectTransform, "Qualifications", Panel, Cyan, 1f);
            SetAnchors(qualifications.rectTransform, new Vector2(0.045f, 0.12f), new Vector2(0.955f, 0.675f));
            qualificationsRoot = qualifications.rectTransform;
            if (sector34Style) StyleDossierSurface(qualifications);
            Image inventory = CreatePanel(card.rectTransform, "CharacterInventory", Panel,
                new Color(.48f, .74f, 1f, 1f), 1f);
            SetAnchors(inventory.rectTransform, new Vector2(0.045f, 0.12f), new Vector2(0.955f, 0.675f));
            inventoryRoot = inventory.rectTransform;
            if (sector34Style) StyleDossierSurface(inventory);
            inventory.gameObject.SetActive(false);
            Image abilities = CreatePanel(card.rectTransform, "CharacterAbilities", Panel,
                new Color(.72f, .48f, 1f, 1f), 1f);
            SetAnchors(abilities.rectTransform, new Vector2(0.045f, 0.12f), new Vector2(0.955f, 0.675f));
            abilitiesRoot = abilities.rectTransform;
            if (sector34Style) StyleDossierSurface(abilities);
            abilities.gameObject.SetActive(false);

            Image aptitudes = CreatePanel(card.rectTransform, "CharacterAptitudes", Panel, Gold, 1f);
            SetAnchors(aptitudes.rectTransform, new Vector2(.045f, .12f), new Vector2(.955f, .675f));
            aptitudesRoot = aptitudes.rectTransform;
            if (sector34Style) StyleDossierSurface(aptitudes);
            aptitudes.gameObject.SetActive(false);

            status = CreateText(card.rectTransform, "Status", "", 14f, FontStyles.Bold,
                TextAlignmentOptions.Left, Gold);
            SetAnchors(status.rectTransform, new Vector2(0.045f, 0.055f), new Vector2(0.7f, 0.145f));
            refreshButton = CreateButton(card.rectTransform, "RefreshCharacteristics",
                DossierUi("Обновить","Refresh","Yenile","Aktualisieren"), new Color(0.025f, 0.14f, 0.17f, 1f), Cyan, 13f);
            SetAnchors(refreshButton.image.rectTransform,
                new Vector2(0.72f, 0.065f), new Vector2(0.955f, 0.14f));
            refreshButton.onClick.AddListener(Refresh);
            DLWCharacterSwitcherRuntime.CharacterActionIcon(refreshButton, "refresh", new Vector2(.81f,.87f), new Vector2(.88f,.97f), Cyan);
            PlaceInventoryHeaderButton(refreshButton, 112f);
            if (sector34Style) StyleDossierHeaderButton(refreshButton, .79f, .90f, 28f, false);
            window.SetActive(false);
        }

        private void OnDestroy()
        {
            dossierGeneration++;
            if (modalOverlay != null) Destroy(modalOverlay);
            if (window != null) Destroy(window);
        }

        private void Show(DLWOnlineCharacterRecord character, bool openInventory)
        {
            dossierGeneration++;
            selectedCharacter = character;
            profileTrainingQuest = null; profileOreQuest=null; profileOreLoaded=false;
            profileTrainingLoaded = false;
            bool isCurrent = character.characterId == DLWOnlineCharacterRosterService.ActiveCharacterId;
            switchCharacterButton.gameObject.SetActive(switchCharacterAction != null);
            switchCharacterButton.interactable = !isCurrent && character.controllable && !DLWFamilyPresentation.IsChild(character);
            switchCharacterButton.GetComponentInChildren<TMP_Text>().text = isCurrent ? GameLocalization.Text("dlw.roster.active_character") : GameLocalization.Text("dlw.roster.switch");
            activeTab = openInventory ? 1 : 0;
            qualificationSnapshot = null;
            inventorySnapshot = null;
            aptitudeSnapshot = null;
            window.SetActive(true);
            window.transform.SetAsLastSibling();
            RenderIdentity(character);
            RenderLoadingState();
            ApplyTabVisibility();
            Refresh();
        }

        private void Close()
        {
            if (window != null) window.SetActive(false);
        }

        private static void PlaceInventoryHeaderButton(Button button, float rightInset)
        {
            var bounds = (RectTransform)button.transform.parent;
            bounds.anchorMin = bounds.anchorMax = bounds.pivot = Vector2.one;
            bounds.sizeDelta = new Vector2(76f, 76f);
            bounds.anchoredPosition = new Vector2(-rightInset, -20f);
        }

        internal static void RefreshInventoryIfOpen()
        {
            foreach (var runtime in UnityEngine.Object.FindObjectsByType<DLWCharacterCharacteristicsRuntime>(
                FindObjectsInactive.Include))
            {
                if (runtime.window == null || !runtime.window.activeInHierarchy || runtime.selectedCharacter == null ||
                    runtime.selectedCharacter.characterId != DLWOnlineCharacterRosterService.ActiveCharacterId) continue;
                runtime.dossierGeneration++; // An older dossier response must not hide a newly awarded item.
                if (runtime.modalOverlay != null) Destroy(runtime.modalOverlay);
                runtime.Refresh(); // An in-flight response retries after detecting the changed generation.
            }
        }

        private void Refresh()
        {
            if (requestInFlight || selectedCharacter == null) return;
            StartCoroutine(LoadCharacteristics(selectedCharacter.characterId, dossierGeneration));
            int generation = dossierGeneration;
            string characterId = selectedCharacter.characterId;
            StartCoroutine(DLWOreTrainingService.Send("state", null, null, null, null, response =>
            {
                if(this==null || generation!=dossierGeneration || selectedCharacter?.characterId!=characterId) return;
                profileOreLoaded=response!=null && response.success && response.quest?.characterId==characterId;
                profileOreQuest=profileOreLoaded ? response.quest : null; RenderIdentity(selectedCharacter);
            }, characterId));
            StartCoroutine(DLWIceTrainingService.Send("state", null, null, null, null, response =>
            {
                if (this == null || generation != dossierGeneration || selectedCharacter?.characterId != characterId) return;
                profileTrainingLoaded = response != null && response.success && response.quest?.characterId == characterId;
                profileTrainingQuest = profileTrainingLoaded ? response.quest : null;
                RenderIdentity(selectedCharacter);
            }, characterId));
        }

        private string ProfessionalTitles()
        {
            var titles=new System.Collections.Generic.List<string>();
            if(profileTrainingLoaded && profileTrainingQuest.completed) titles.Add(DossierUi("Ледодобытчик","Ice miner","Buz madencisi","Eisbergbauer"));
            if(profileOreLoaded && profileOreQuest.completed) titles.Add(DossierUi("Рудознатец","Ore prospector","Cevher arayıcısı","Erzkundiger"));
            if(titles.Count>0) return string.Join(" · ",titles);
            return profileTrainingLoaded && profileOreLoaded ? DossierUi("Не получен","Not earned","Kazanılmadı","Nicht erworben") : DossierUi("Не синхронизирован","Not synchronized","Eşitlenmedi","Nicht synchronisiert");
        }
        private IEnumerator LoadCharacteristics(string characterId, int generation)
        {
            requestInFlight = true;
            refreshButton.interactable = false;
            SetStatus(DossierUi("Синхронизация досье и инвентаря…","Synchronizing dossier and inventory…","Dosya ve envanter eşitleniyor…","Akte und Inventar werden synchronisiert…"), Gold);
            string escapedId = UnityWebRequest.EscapeURL(characterId ?? string.Empty);
            string url = BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                CharacteristicsPath + escapedId + "/characteristics");
            string requestSession = ProfileService.GetCurrentSessionToken();
            CharacteristicsResponse response = null;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                using UnityWebRequest request = UnityWebRequest.Get(url);
                BackendEndpoints.ApplyClientVersionHeaders(request);
                ProfileService.ApplySessionAuthorization(request, requestSession);
                request.timeout = 8;
                yield return request.SendWebRequest();
                response = Parse(request);
                bool transient = request.result == UnityWebRequest.Result.ConnectionError ||
                    request.responseCode == 502 || request.responseCode == 503 || request.responseCode == 504;
                if (!transient || attempt != 0 || requestSession != ProfileService.GetCurrentSessionToken() ||
                    generation != dossierGeneration) break;
                yield return new WaitForSecondsRealtime(.5f);
                if (requestSession != ProfileService.GetCurrentSessionToken() || generation != dossierGeneration) break;
            }
            requestInFlight = false;
            refreshButton.interactable = true;
            if (requestSession != ProfileService.GetCurrentSessionToken())
            { inventorySnapshot = null; aptitudeSnapshot = null; RenderError("session-changed"); yield break; }
            if (generation != dossierGeneration || selectedCharacter == null ||
                !string.Equals(selectedCharacter.characterId, characterId, StringComparison.Ordinal))
            {
                if (window != null && window.activeSelf && selectedCharacter != null)
                    Refresh();
                yield break;
            }
            if (response == null || !response.success || response.character == null ||
                response.character.characterId != characterId || response.qualification == null)
            {
                RenderError(response != null ? response.error : string.Empty);
                yield break;
            }
            selectedCharacter = response.character;
            aptitudeSnapshot = response.aptitudes != null && response.aptitudes.version > 0
                ? response.aptitudes : response.character.aptitudes;
            qualificationSnapshot = response.qualification;
            inventorySnapshot = response.inventory ?? EmptyInventory();
            abilitySnapshot = response.abilities ?? Array.Empty<CharacterAbility>();
            RenderIdentity(response.character);
            RenderActiveTab();
            SetStatus(activeTab == 1
                ? DossierUi("Инвентарь синхронизирован","Inventory synchronized","Envanter eşitlendi","Inventar synchronisiert")
                : DossierUi("Досье обновлено","Dossier updated","Dosya güncellendi","Akte aktualisiert"), Green);
        }

        private void RenderIdentity(DLWOnlineCharacterRecord character)
        {
            if (activeTab == 2) { title.text = DossierUi("Способности","Abilities","Yetenekler","Fähigkeiten"); return; }
            if (activeTab == 3) { title.text = DossierUi("Склонности","Aptitudes","Yatkınlıklar","Neigungen"); return; }
            if (activeTab == 1) { title.text = GameLocalization.Text("dlw.inventory.title"); return; }
            title.text = string.IsNullOrWhiteSpace(character.nickname)
                ? DossierUi("Досье персонажа","Character dossier","Karakter dosyası","Charakterakte") : character.nickname.ToUpperInvariant();
            string activity = character.busyReason == "imperial-contract" ? DossierUi("На имперской службе","On imperial duty","İmparatorluk görevinde","Im imperialen Dienst") :
                character.busyReason == "social" ? (character.contractPhase == "social_approach" ? DossierUi("Летит на встречу","Travelling to a meeting","Görüşmeye gidiyor","Unterwegs zum Treffen") : DossierUi("Беседует","In conversation","Sohbet ediyor","Im Gespräch")) :
                character.activityState == "returning_home" ? DossierUi("Возвращается домой","Returning home","Eve dönüyor","Auf dem Heimweg") :
                character.activityState == "active" ? DossierUi("Под управлением","Under control","Kontrol altında","Gesteuert") : DossierUi("Свободен","Available","Müsait","Verfügbar");
            identity.text = (string.IsNullOrWhiteSpace(character.role) ? GameLocalization.Text("dlw.roster.role") : character.role) +
                " · " + (string.IsNullOrWhiteSpace(character.rank) ? DossierUi("Без статуса","No rank","Statü yok","Ohne Status") : character.rank) +
                "\n" +
                GameLocalization.Text("dlw.roster.sector")+": " + (string.IsNullOrWhiteSpace(character.locationId) ? "—" : character.locationId) +
                " · " + DossierUi("Состояние: ","Status: ","Durum: ","Status: ") + activity +
                "\n" + DossierUi("Профессия: ","Profession: ","Meslek: ","Beruf: ") + ProfessionalTitles();
            if (DLWFamilyPresentation.IsChild(character)) identity.text = DLWFamilyPresentation.Summary(character) + "\n"+DossierUi("Живёт в семье · полёты и работа недоступны","Lives with family · flight and work unavailable","Ailesiyle yaşıyor · uçuş ve çalışma kullanılamaz","Lebt bei der Familie · Flüge und Arbeit nicht verfügbar");
            BuildPortrait(character);
        }

        private void BuildPortrait(DLWOnlineCharacterRecord character)
        {
            DLWCharacterSwitcherRuntime.ResolveQuickAppearance(character, out string portraitId,
                out string frameId, out string backgroundId);
            Clear(portraitRoot);
            Image background = CreateImage(portraitRoot, "Background", Color.white);
            background.sprite = ProfileAvatarBuilderCatalog.GetBackgroundSprite(backgroundId);
            background.preserveAspect = false;
            Stretch(background.rectTransform);
            Image portrait = CreateImage(portraitRoot, "Portrait", Color.white);
            portrait.sprite = ProfileAvatarBuilderCatalog.GetPortraitSprite(portraitId);
            DLWFamilyPresentation.ApplyPortrait(portrait, character);
            portrait.preserveAspect = true;
            SetAnchors(portrait.rectTransform, new Vector2(0.02f, 0f), new Vector2(0.98f, 0.96f));
            Image frame = CreateImage(portraitRoot, "Frame", Color.white);
            frame.sprite = ProfileAvatarBuilderCatalog.GetFrameSprite(frameId);
            frame.preserveAspect = true;
            Stretch(frame.rectTransform);
        }

        private void ShowTab(int tab)
        {
            activeTab = Mathf.Clamp(tab, 0, 3);
            if (activeTab != 2) teleportAbilityTab = false;
            ApplyTabVisibility();
            RenderActiveTab();
        }

        private void ApplyTabVisibility()
        {
            if (sector34Style)
            {
                ApplySector34TabVisibility();
                return;
            }
            bool abilitiesOnly = activeTab == 2;
            bool standalone = activeTab == 1 || abilitiesOnly;
            portraitRoot.gameObject.SetActive(!standalone);
            identity.gameObject.SetActive(!standalone);
            characteristicsTabButton.gameObject.SetActive(!standalone);
            inventoryTabButton.gameObject.SetActive(!standalone);
            aptitudesTabButton.gameObject.SetActive(!standalone);
            serviceSummary.gameObject.SetActive(activeTab == 0);
            status.gameObject.SetActive(activeTab == 0);
            if (!abilitiesOnly) SetAnchors(status.rectTransform, new Vector2(.045f,.055f), new Vector2(.7f,.145f));
            refreshButton.gameObject.SetActive(!abilitiesOnly);
            switchCharacterButton.gameObject.SetActive(!standalone && switchCharacterAction != null);
            SetAnchors(title.rectTransform, new Vector2(standalone ? .20f : .15f,.87f), new Vector2(standalone ? .80f : .7f,.97f));
            title.alignment = standalone ? TextAlignmentOptions.Center : TextAlignmentOptions.Left;
            if (abilitiesOnly) title.text = "СПОСОБНОСТИ";
            else if (activeTab == 1) title.text = GameLocalization.Text("dlw.inventory.title");
            SetAnchors(abilitiesRoot, new Vector2(.045f,.08f), new Vector2(.955f,.67f));
            SetAnchors(inventoryRoot, new Vector2(.035f,.075f), new Vector2(.965f,.67f));
            SetAnchors(characteristicsTabButton.image.rectTransform, new Vector2(.045f,.685f), new Vector2(.34f,.765f));
            SetAnchors(inventoryTabButton.image.rectTransform, new Vector2(.355f,.685f), new Vector2(.61f,.765f));
            SetAnchors(aptitudesTabButton.image.rectTransform, new Vector2(.625f,.685f), new Vector2(.955f,.765f));
            SetAnchors(serviceSummary.rectTransform, new Vector2(.72f,.055f), new Vector2(.955f,.145f));
            serviceSummary.alignment = TextAlignmentOptions.Right;
            characteristicsTabButton.image.color = activeTab == 0 ? new Color(1f,.85f,.5f) : Color.white;
            inventoryTabButton.image.color = activeTab == 1 ? new Color(1f,.85f,.5f) : Color.white;
            aptitudesTabButton.image.color = activeTab == 3 ? new Color(1f,.85f,.5f) : Color.white;
            if (qualificationsRoot != null) qualificationsRoot.gameObject.SetActive(activeTab == 0);
            if (inventoryRoot != null) inventoryRoot.gameObject.SetActive(activeTab == 1);
            if (abilitiesRoot != null) abilitiesRoot.gameObject.SetActive(activeTab == 2);
            if (aptitudesRoot != null) aptitudesRoot.gameObject.SetActive(activeTab == 3);
            if (serviceSummary != null)
            {
                serviceSummary.color = activeTab == 1 ? new Color(.48f, .74f, 1f, 1f) :
                    activeTab == 2 ? new Color(.72f, .48f, 1f, 1f) : Cyan;
                serviceSummary.text = activeTab == 1 ? "ЛИЧНОЕ СНАРЯЖЕНИЕ · СЕТКА 6×4" :
                    activeTab == 2 ? "МАГИЯ И АРТЕФАКТНЫЕ СПОСОБНОСТИ" :
                    "ЛИЧНЫЕ РАЗРЯДЫ ИМПЕРСКОЙ СЛУЖБЫ";
            }
            if (characteristicsTabButton != null) characteristicsTabButton.interactable = activeTab != 0;
            if (inventoryTabButton != null) inventoryTabButton.interactable = activeTab != 1;
            if (abilitiesTabButton != null) abilitiesTabButton.interactable = activeTab != 2;
            aptitudesTabButton.interactable = activeTab != 3;
            bool slumsInventory = UseSlumsInventory;
            var dossierCard = inventoryRoot != null ? inventoryRoot.parent as RectTransform : null;
            if (dossierCard != null)
            {
                SetAnchors(dossierCard, slumsInventory ? Vector2.zero : new Vector2(.035f,.04f),
                    slumsInventory ? Vector2.one : new Vector2(.965f,.96f));
                if (dossierCard.TryGetComponent<Image>(out var oldFrame)) oldFrame.enabled = !slumsInventory;
                foreach (var outline in dossierCard.GetComponents<Outline>()) outline.enabled = !slumsInventory;
            }
            title.gameObject.SetActive(!slumsInventory);
            Transform standardClose = window != null ? window.transform.Find("CharacterCharacteristicsWindow/CloseCharacteristics") : null;
            if (standardClose != null) standardClose.gameObject.SetActive(!slumsInventory);
            if (slumsInventory) refreshButton.gameObject.SetActive(false);
            TMP_Text refreshLabel = refreshButton != null ? refreshButton.GetComponentInChildren<TMP_Text>() : null;
            if (refreshLabel != null)
                refreshLabel.text = activeTab == 1 ? "ОБНОВИТЬ ИНВЕНТАРЬ" :
                    activeTab == 2 ? "ОБНОВИТЬ СПОСОБНОСТИ" : activeTab == 3 ? "ОБНОВИТЬ СКЛОННОСТИ" : "ОБНОВИТЬ ХАРАКТЕРИСТИКИ";
        }

        private void ApplySector34TabVisibility()
        {
            SetDossierTabCaption(characteristicsTabButton,DossierUi("Характеристики","Characteristics","Özellikler","Eigenschaften"));
            SetDossierTabCaption(inventoryTabButton,GameLocalization.Text("dlw.inventory.title"));
            SetDossierTabCaption(abilitiesTabButton,DossierUi("Способности","Abilities","Yetenekler","Fähigkeiten"));
            SetDossierTabCaption(aptitudesTabButton,DossierUi("Склонности","Aptitudes","Yatkınlıklar","Neigungen"));
            portraitRoot.gameObject.SetActive(true);
            identity.gameObject.SetActive(true);
            characteristicsTabButton.gameObject.SetActive(true);
            inventoryTabButton.gameObject.SetActive(true);
            abilitiesTabButton.gameObject.SetActive(true);
            aptitudesTabButton.gameObject.SetActive(true);
            switchCharacterButton.gameObject.SetActive(switchCharacterAction != null);
            serviceSummary.gameObject.SetActive(activeTab == 0);
            status.gameObject.SetActive(activeTab == 0);
            refreshButton.gameObject.SetActive(activeTab != 2);

            SetAnchors(title.rectTransform, new Vector2(.14f,.905f), new Vector2(.70f,.975f));
            title.alignment = TextAlignmentOptions.MidlineLeft;
            SetAnchors(portraitRoot, new Vector2(.045f,.815f), new Vector2(.125f,.975f));
            SetAnchors(identity.rectTransform, new Vector2(.14f,.815f), new Vector2(.72f,.905f));
            SetAnchors(switchCharacterButton.image.rectTransform, new Vector2(.73f,.815f), new Vector2(.895f,.89f));
            SetAnchors(characteristicsTabButton.image.rectTransform, new Vector2(.045f,.725f), new Vector2(.255f,.80f));
            SetAnchors(inventoryTabButton.image.rectTransform, new Vector2(.265f,.725f), new Vector2(.475f,.80f));
            SetAnchors(abilitiesTabButton.image.rectTransform, new Vector2(.485f,.725f), new Vector2(.695f,.80f));
            SetAnchors(aptitudesTabButton.image.rectTransform, new Vector2(.705f,.725f), new Vector2(.955f,.80f));
            SetAnchors(qualificationsRoot, new Vector2(.045f,.09f), new Vector2(.955f,.70f));
            SetAnchors(inventoryRoot, new Vector2(.025f,.04f), new Vector2(.975f,.70f));
            SetAnchors(abilitiesRoot, new Vector2(.045f,.09f), new Vector2(.955f,.70f));
            SetAnchors(aptitudesRoot, new Vector2(.045f,.09f), new Vector2(.955f,.70f));
            SetAnchors(status.rectTransform, new Vector2(.045f,.015f), new Vector2(.45f,.08f));
            StyleDossierText(status,28,status.color);
            if (refreshButton.transform.parent is RectTransform refreshBounds)
                SetAnchors(refreshBounds, new Vector2(.79f,.87f), new Vector2(.90f,.97f));
            SetAnchors(serviceSummary.rectTransform, new Vector2(.48f,.015f), new Vector2(.955f,.08f));
            StyleDossierText(serviceSummary,28,Sector34Text);

            title.text = activeTab == 1 ? GameLocalization.Text("dlw.inventory.title") :
                activeTab == 2 ? DossierUi("Способности","Abilities","Yetenekler","Fähigkeiten") : activeTab == 3 ? DossierUi("Склонности","Aptitudes","Yatkınlıklar","Neigungen") :
                string.IsNullOrWhiteSpace(selectedCharacter?.nickname) ? DossierUi("Досье персонажа","Character dossier","Karakter dosyası","Charakterakte") :
                selectedCharacter.nickname.ToUpperInvariant();
            characteristicsTabButton.interactable = activeTab != 0;
            inventoryTabButton.interactable = activeTab != 1;
            abilitiesTabButton.interactable = activeTab != 2;
            aptitudesTabButton.interactable = activeTab != 3;
            StyleDossierSelected(characteristicsTabButton, activeTab == 0);
            StyleDossierSelected(inventoryTabButton, activeTab == 1);
            StyleDossierSelected(abilitiesTabButton, activeTab == 2);
            StyleDossierSelected(aptitudesTabButton, activeTab == 3);
            qualificationsRoot.gameObject.SetActive(activeTab == 0);
            inventoryRoot.gameObject.SetActive(activeTab == 1);
            abilitiesRoot.gameObject.SetActive(activeTab == 2);
            aptitudesRoot.gameObject.SetActive(activeTab == 3);
            TMP_Text refreshLabel = refreshButton.GetComponentInChildren<TMP_Text>(true);
            if (refreshLabel != null)
                refreshLabel.text = DossierUi("Обновить","Refresh","Yenile","Aktualisieren");
            if (UseSlumsInventory) ConfigureFullscreenSlumsHeaderControls(null);
            if(inventoryRoot.parent is RectTransform headerRoot)
                DLWMenuScreenHeader.Attach(headerRoot,title,
                    DLWMenuScreenHeaderRoutes.FindButton(headerRoot,"CloseCharacteristics"),refresh:refreshButton);
        }

        private static void SetDossierTabCaption(Button button,string caption)
        {
            if(button==null)return;
            var label=button.GetComponentInChildren<TMP_Text>(true);
            if(label!=null){label.text=caption;StyleDossierText(label,36,Sector34Text);}
        }

        private void RenderLoadingState()
        {
            if (UseSlumsInventory && RenderSlumsInventory(EmptyInventory()))
            {
                SlumsText(slumsArt,"NetworkState",GameLocalization.Text("dlw.inventory.sync"),220,829,1100,30,20);
                return;
            }
            Clear(qualificationsRoot);
            Clear(inventoryRoot);
            Clear(abilitiesRoot);
            Clear(aptitudesRoot);
            RenderAptitudesMessage(DossierUi("Синхронизация склонностей…","Synchronizing aptitudes…","Yatkınlıklar eşitleniyor…","Neigungen werden synchronisiert…"));
            RenderLoadingCards();
            Image loading = CreatePanel(inventoryRoot, "InventoryLoading",
                new Color(0.02f, 0.06f, 0.072f, 1f), Muted, 1f);
            SetAnchors(loading.rectTransform, new Vector2(.12f, .2f), new Vector2(.88f, .8f));
            TMP_Text text = CreateText(loading.rectTransform, "Text",
                GameLocalization.Text("dlw.inventory.sync"), 17f, FontStyles.Bold,
                TextAlignmentOptions.Center, Muted);
            Stretch(text.rectTransform, new Vector2(15f, 15f), new Vector2(-15f, -15f));
            if(sector34Style){StyleDossierSurface(loading);StyleDossierText(text,34,Sector34Text);}
        }

        private void RenderActiveTab()
        {
            ApplyTabVisibility();
            if (activeTab == 1)
            {
                if (inventorySnapshot != null) RenderInventory(inventorySnapshot);
            }
            else if (activeTab == 2) RenderAbilities(abilitySnapshot);
            else if (activeTab == 3) RenderAptitudes();
            else if (qualificationSnapshot != null)
                RenderQualifications(qualificationSnapshot);
        }

        private void RenderAptitudesMessage(string message)
        {
            TMP_Text text = CreateText(aptitudesRoot, "AptitudesMessage", message, 19f,
                FontStyles.Normal, TextAlignmentOptions.Center, Muted);
            SetAnchors(text.rectTransform, new Vector2(.06f, .30f), new Vector2(.94f, .80f));
            if(sector34Style)StyleDossierText(text,34f,Sector34Text);
        }

        private void RenderAptitudes()
        {
            Clear(aptitudesRoot);
            if (aptitudeSnapshot == null || aptitudeSnapshot.version != 1)
            {
                RenderAptitudesMessage(requestInFlight ? DossierUi("Синхронизация склонностей…","Synchronizing aptitudes…","Yatkınlıklar eşitleniyor…","Neigungen werden synchronisiert…") : DossierUi("Данные о склонностях пока недоступны.","Aptitude data is unavailable.","Yatkınlık verileri henüz kullanılamıyor.","Daten zu Neigungen sind derzeit nicht verfügbar."));
                return;
            }

            var entries = aptitudeSnapshot.entries ?? Array.Empty<DLWCharacterAptitudeEntry>();
            int visible = 0;
            var skills = new HashSet<string>();
            foreach (var entry in entries)
            {
                if (entry == null || string.IsNullOrEmpty(entry.skillId) || !skills.Add(entry.skillId)) continue;
                if (visible >= 3) break;
                float top = .95f - visible * .265f;
                Color tint = DLWCharacterAptitudePresentation.TierColor(entry.tier);
                Image row = CreatePanel(aptitudesRoot, "Aptitude_" + entry.skillId, Panel, tint, 1f);
                SetAnchors(row.rectTransform, new Vector2(.025f, top - .24f), new Vector2(.975f, top));
                Image icon = DLWPhoneHudStyle.Icon(row.rectTransform,
                    DLWCharacterAptitudePresentation.IconKey(entry.tier), tint, 38f, 16f);
                icon.raycastTarget = false;
                TMP_Text skill = CreateText(row.rectTransform, "Skill",
                    DLWCharacterAptitudePresentation.SkillName(entry.skillId), 21f,
                    FontStyles.Bold, TextAlignmentOptions.MidlineLeft, Ivory);
                SetAnchors(skill.rectTransform, new Vector2(.10f, .46f), new Vector2(.70f, .91f));
                TMP_Text tier = CreateText(row.rectTransform, "Tier",
                    DLWCharacterAptitudePresentation.TierName(entry.tier), 16f,
                    FontStyles.Normal, TextAlignmentOptions.MidlineLeft, tint);
                SetAnchors(tier.rectTransform, new Vector2(.10f, .09f), new Vector2(.70f, .46f));
                TMP_Text bonus = CreateText(row.rectTransform, "PracticeBonus",
                    "+" + entry.bonusPercent + DossierUi("% опыта","% experience","% deneyim","% Erfahrung"), 20f,
                    FontStyles.Bold, TextAlignmentOptions.MidlineRight, tint);
                SetAnchors(bonus.rectTransform, new Vector2(.71f, .12f), new Vector2(.975f, .88f));
                if(sector34Style)
                {
                    StyleDossierSurface(row);StyleDossierText(skill,36,Sector34Text);
                    StyleDossierText(tier,30,tint);StyleDossierText(bonus,34,tint);
                    SetAnchors(icon.rectTransform,new Vector2(.025f,.24f),new Vector2(.085f,.76f));
                }
                visible++;
            }
            if (visible == 0) RenderAptitudesMessage(DossierUi("Нет выраженных склонностей.\nНавыки развиваются с обычной скоростью.","No pronounced aptitudes.\nSkills develop at the normal rate.","Belirgin bir yatkınlık yok.\nBeceriler normal hızda gelişir.","Keine ausgeprägten Neigungen.\nFertigkeiten entwickeln sich mit normaler Geschwindigkeit."));
            TMP_Text hint = CreateText(aptitudesRoot, "PracticeOnly",
                DossierUi("Бонус к опыту за практику. Платное обучение — на общих условиях.","Practice grants bonus experience. Paid training uses the standard terms.","Pratik ek deneyim kazandırır. Ücretli eğitim standart koşullara tabidir.","Bonus-Erfahrung durch Praxis. Bezahlte Ausbildung erfolgt zu den üblichen Bedingungen."), 13f,
                FontStyles.Normal, TextAlignmentOptions.Center, Muted);
            SetAnchors(hint.rectTransform, new Vector2(.035f, .015f), new Vector2(.965f, .12f));
            if(sector34Style)StyleDossierText(hint,28,Sector34Text);
        }

        private static CharacterInventorySnapshot EmptyInventory()
        {
            return new CharacterInventorySnapshot
            {
                revision = 1,
                slotCount = 24,
                usedSlots = 0,
                items = Array.Empty<CharacterInventoryItem>(),
                equipment = Array.Empty<CharacterEquipmentSlot>()
            };
        }

        private void RenderInventory(CharacterInventorySnapshot snapshot)
        {
            if (UseSlumsInventory && RenderSlumsInventory(snapshot)) return;
            Clear(inventoryRoot);
            CharacterInventoryItem[] items = snapshot.items ?? Array.Empty<CharacterInventoryItem>();
            CharacterEquipmentSlot[] equipment = snapshot.equipment ?? Array.Empty<CharacterEquipmentSlot>();

            Image equipmentPanel = CreatePanel(inventoryRoot, "EquipmentPanel",
                new Color(.012f, .035f, .055f, 1f), Gold, 1f);
            SetAnchors(equipmentPanel.rectTransform, new Vector2(.012f, .035f), new Vector2(.415f, .965f));
            TMP_Text equipmentTitle = CreateText(equipmentPanel.rectTransform, "Title",
                GameLocalization.Text("dlw.inventory.equipment"), sector34Style ? 25f : 20f, FontStyles.Bold, TextAlignmentOptions.Center, Gold);
            SetAnchors(equipmentTitle.rectTransform, new Vector2(.2f, .91f), new Vector2(.8f, .985f));
            BuildBodySilhouette(equipmentPanel.rectTransform);
            CreateEquipmentSlot(equipmentPanel.rectTransform, equipment, "head", InventorySlotCaption("head"),
                new Vector2(.38f, .78f), new Vector2(.62f, .89f));
            CreateEquipmentSlot(equipmentPanel.rectTransform, equipment, "left_ear", InventorySlotCaption("left_ear"),
                new Vector2(.04f, .69f), new Vector2(.29f, .79f));
            CreateEquipmentSlot(equipmentPanel.rectTransform, equipment, "right_ear", InventorySlotCaption("right_ear"),
                new Vector2(.71f, .69f), new Vector2(.96f, .79f));
            CreateEquipmentSlot(equipmentPanel.rectTransform, equipment, "neck", InventorySlotCaption("neck"),
                new Vector2(.38f, .64f), new Vector2(.62f, .74f));
            CreateEquipmentSlot(equipmentPanel.rectTransform, equipment, "body", InventorySlotCaption("body"),
                new Vector2(.38f, .48f), new Vector2(.62f, .59f));
            CreateEquipmentSlot(equipmentPanel.rectTransform, equipment, "left_wrist", InventorySlotCaption("left_wrist"),
                new Vector2(.02f, .43f), new Vector2(.29f, .53f));
            CreateEquipmentSlot(equipmentPanel.rectTransform, equipment, "right_wrist", InventorySlotCaption("right_wrist"),
                new Vector2(.71f, .43f), new Vector2(.98f, .53f));
            CreateEquipmentSlot(equipmentPanel.rectTransform, equipment, "left_ring", InventorySlotCaption("left_ring"),
                new Vector2(.02f, .30f), new Vector2(.29f, .40f));
            CreateEquipmentSlot(equipmentPanel.rectTransform, equipment, "right_ring", InventorySlotCaption("right_ring"),
                new Vector2(.71f, .30f), new Vector2(.98f, .40f));
            CreateEquipmentSlot(equipmentPanel.rectTransform, equipment, "belt", InventorySlotCaption("belt"),
                new Vector2(.38f, .33f), new Vector2(.62f, .43f));
            CreateEquipmentSlot(equipmentPanel.rectTransform, equipment, "artifact_left", InventorySlotCaption("artifact_left"),
                new Vector2(.08f, .055f), new Vector2(.45f, .17f));
            CreateEquipmentSlot(equipmentPanel.rectTransform, equipment, "artifact_right", InventorySlotCaption("artifact_right"),
                new Vector2(.55f, .055f), new Vector2(.92f, .17f));

            Image bag = CreatePanel(inventoryRoot, "PersonalBag",
                new Color(.006f, .022f, .032f, 1f), new Color(.48f, .74f, 1f, 1f), 1f);
            SetAnchors(bag.rectTransform, new Vector2(.43f, .035f), new Vector2(.988f, .965f));
            TMP_Text bagTitle = CreateText(bag.rectTransform, "Title",
                GameLocalization.Text("dlw.inventory.personal"), sector34Style ? 25f : 20f, FontStyles.Bold, TextAlignmentOptions.Left,
                new Color(.48f, .74f, 1f, 1f));
            SetAnchors(bagTitle.rectTransform, new Vector2(.04f, .9f), new Vector2(.68f, .985f));
            int slotCount = Mathf.Clamp(snapshot.slotCount, 6, 24);
            TMP_Text count = CreateText(bag.rectTransform, "Count",
                Mathf.Clamp(snapshot.usedSlots, 0, 24) + "/" + slotCount,
                sector34Style ? 20f : 16f, FontStyles.Bold, TextAlignmentOptions.Right, Cyan);
            SetAnchors(count.rectTransform, new Vector2(.55f, .9f), new Vector2(.96f, .985f));
            Image cashIcon = CreateImage(bag.rectTransform, "CashIcon", Color.white);
            cashIcon.sprite = global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath);
            cashIcon.enabled = cashIcon.sprite != null;
            cashIcon.preserveAspect = true;
            cashIcon.raycastTarget = false;
            SetAnchors(cashIcon.rectTransform, new Vector2(.55f, .91f), new Vector2(.61f, .98f));
            TMP_Text cash = CreateText(bag.rectTransform, "CashBalance", snapshot.cashSolars + " SOL",
                sector34Style ? 20f : 16f, FontStyles.Bold, TextAlignmentOptions.Right, Gold);
            SetAnchors(cash.rectTransform, new Vector2(.61f, .9f), new Vector2(.83f, .985f));
            SetAnchors(count.rectTransform, new Vector2(.85f, .9f), new Vector2(.96f, .985f));
            SetAnchors(bagTitle.rectTransform, new Vector2(.04f, .9f), new Vector2(.54f, .985f));
            BuildInventoryGrid(bag.rectTransform, items, snapshot.cashSolars, slotCount);
            TMP_Text hint = CreateText(bag.rectTransform, "Hint",
                items.Length == 0
                    ? DossierUi("Личные вещи пока не получены","No personal items yet","Henüz kişisel eşya yok","Noch keine persönlichen Gegenstände")
                    : DossierUi("Выберите предмет, чтобы просмотреть его","Select an item to inspect it","İncelemek için bir eşya seçin","Wählen Sie einen Gegenstand zur Ansicht"),
                sector34Style ? 22f : 16f, FontStyles.Bold, TextAlignmentOptions.Center, items.Length == 0 ? Muted : Ivory);
            hint.enableAutoSizing = false;
            hint.fontSizeMin = hint.fontSizeMax = hint.fontSize;
            SetAnchors(hint.rectTransform, new Vector2(.05f, .025f), new Vector2(.95f, .105f));
            hint.gameObject.SetActive(false);
        }

        private void BuildInventoryGrid(RectTransform parent, CharacterInventoryItem[] items, long cashSolars, int slotCount)
        {
            Image grid = CreatePanel(parent, "InventoryGrid", new Color(.004f, .015f, .025f, 1f), Cyan, 1f);
            SetAnchors(grid.rectTransform, new Vector2(.035f, .04f), new Vector2(.965f, .86f));
            const int columns = 6;
            const int rows = 4;
            const float gap = .009f;
            bool cashShown = false;
            for (int i = 0; i < columns * rows; i++)
            {
                int column = i % columns;
                int row = i / columns;
                float x0 = gap + column * ((1f - gap * 2f) / columns);
                float x1 = gap + (column + 1) * ((1f - gap * 2f) / columns) - gap;
                float y1 = 1f - gap - row * ((1f - gap * 2f) / rows);
                float y0 = 1f - gap - (row + 1) * ((1f - gap * 2f) / rows) + gap;
                CharacterInventoryItem item = Array.Find(items, value => value != null && value.slotIndex == i);
                bool locked = i >= slotCount && item == null;
                bool cashCell = !locked && item == null && cashSolars > 0 && !cashShown;
                string label = cashCell ? cashSolars.ToString() : item != null && item.quantity > 1 ? "×" + item.quantity : string.Empty;
                Button cell = CreateButton(grid.rectTransform, "InventorySlot_" + i, label,
                    item == null ? new Color(.02f, .06f, .072f, .96f) : new Color(.06f, .08f, .18f, 1f),
                    item == null ? new Color(.18f, .32f, .38f, 1f) : RarityColor(item.rarity), sector34Style ? 15f : 12f);
                SetAnchors(cell.image.rectTransform, new Vector2(x0, y0), new Vector2(x1, y1));
                SquareInventoryCell(cell);
                cell.interactable = item != null;
                if (locked)
                {
                    cell.image.color = new Color(.45f,.45f,.45f,1f);
                    Image lockIcon = DLWPhoneHudStyle.Icon(cell.image.rectTransform,
                        i == slotCount ? "unlocked" : "locked", i == slotCount ? Gold : Muted, 26f, 0f, "SlotLock");
                    SetAnchors(lockIcon.rectTransform, new Vector2(.29f,.25f), new Vector2(.71f,.75f));
                }
                if (cashCell)
                {
                    cashShown = true;
                    Image coin = CreateImage(cell.image.rectTransform, "Cash", Color.white);
                    coin.sprite = global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath);
                    coin.enabled = coin.sprite != null;
                    coin.preserveAspect = true;
                    coin.raycastTarget = false;
                    SetAnchors(coin.rectTransform, new Vector2(.18f,.3f), new Vector2(.82f,.92f));
                    TMP_Text amount = cell.GetComponentInChildren<TMP_Text>();
                    amount.alignment = TextAlignmentOptions.BottomRight;
                    amount.transform.SetAsLastSibling();
                }
                if (item != null)
                {
                    CharacterInventoryItem captured = item;
                    cell.onClick.AddListener(() => HandleInventoryItem(captured));
                    Image icon = DLWPhoneHudStyle.Icon(cell.image.rectTransform, DLWPersonalItemPresentation.IconKey(item.itemId), Ivory, 32f, 0f, "Icon");
                    Sprite sprite = DLWPersonalItemPresentation.ResolveSprite(item.itemId, item.iconResourcePath);
                    if (sprite != null) icon.sprite = sprite;
                    SetAnchors(icon.rectTransform, new Vector2(.12f,.16f), new Vector2(.88f,.92f));
                    var countLabel = cell.GetComponentInChildren<TMP_Text>();
                    countLabel.alignment = TextAlignmentOptions.BottomRight;
                    countLabel.transform.SetAsLastSibling();
                }
            }
        }

        private Button AbilityNavigation(string name, string label, Vector2 min, Vector2 max, Action action,
            Transform parent = null)
        {
            Button button = CreateButton(parent != null ? parent : abilitiesRoot, name, label,
                new Color(.03f,.07f,.11f,1f), Cyan, 22f);
            SetAnchors(button.image.rectTransform, min, max);
            if (!sector34Style)
            {
                var original = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Buttons/dlw_button_smoked_glass_v1");
                if (original != null) { button.image.sprite = original; button.image.overrideSprite = null; }
                button.image.type = Image.Type.Simple;
                button.image.preserveAspect = true;
            }
            var text = button.GetComponentInChildren<TMP_Text>();
            text.enableAutoSizing = true;
            text.fontSizeMin = sector34Style ? 22f : 12f;
            text.fontSizeMax = sector34Style ? 30f : 22f;
            if (sector34Style) StyleDossierButton(button, 30f);
            button.onClick.AddListener(() => action());
            return button;
        }

        private static string AbilityDisplayTitle(CharacterAbility ability)
        {
            return ability?.abilityId == "echo-return" ?
                DossierUi("Возврат по Эху","Echo Return","Yankı Dönüşü","Echo-Rückkehr") :
                ability?.title ?? string.Empty;
        }

        private static string AbilityDisplayPath(CharacterAbility ability)
        {
            return ability?.abilityId == "echo-return" ?
                GameLocalization.Text("dlw.professions.skill.space-path") : ability?.pathTitle ?? string.Empty;
        }

        private static string AbilityDisplaySource(CharacterAbility ability)
        {
            return ability?.abilityId == "echo-return" || ability?.sourceItemId == "echo_sphere_standard" ?
                DossierUi("Сфера Эха","Echo Sphere","Yankı Küresi","Echosphäre") :
                ability?.sourceTitle ?? string.Empty;
        }

        private static string AbilityDisplayDescription(CharacterAbility ability)
        {
            return ability?.abilityId == "echo-return" ? DossierUi(
                "Сфера Эха позволяет немагу открыть личный переход к загруженному Эхо-якорю.",
                "The Echo Sphere allows a non-mage to open a personal passage to a loaded Echo Anchor.",
                "Yankı Küresi, büyü kullanmayan birinin yüklü bir Yankı Çapasına kişisel geçit açmasını sağlar.",
                "Die Echosphäre ermöglicht einem Nichtmagier, eine persönliche Passage zu einem geladenen Echo-Anker zu öffnen.") :
                ability?.description ?? string.Empty;
        }

        private void RenderAbilities(CharacterAbility[] abilities)
        {
            Clear(abilitiesRoot);
            var values = abilities ?? Array.Empty<CharacterAbility>();
            if (!string.IsNullOrEmpty(quickAbilityId))
            {
                var quick = Array.Find(values, a => a != null && a.abilityId == quickAbilityId);
                if (quick != null)
                {
                    teleportAbilityTab = quick.abilityId == "echo-return";
                    RenderAbilityDetails(new[] { quick });
                    return;
                }
            }
            string[] categories = { "Магия", "Навыки", "Прочее" };
            for (int i = 0; i < categories.Length; i++)
            {
                string category = categories[i];
                string categoryLabel = category == "Магия" ? DossierUi("Магия","Magic","Büyü","Magie") :
                    category == "Навыки" ? DossierUi("Навыки","Skills","Beceriler","Fertigkeiten") :
                    DossierUi("Прочее","Other","Diğer","Sonstiges");
                var categoryButton = AbilityNavigation("Category" + i, categoryLabel, new Vector2(.015f+i*.33f,.79f),
                    new Vector2(.315f+i*.33f,.98f), () => {
                        abilityCategory = category; abilityPath = null; quickAbilityId = null;
                        teleportAbilityTab = false; RenderAbilities(abilitySnapshot);
                    });
                bool selectedCategory = category == abilityCategory;
                categoryButton.GetComponentInChildren<TMP_Text>().color = selectedCategory ? Gold : Cyan;
                categoryButton.image.color = selectedCategory ? new Color(1f,.82f,.48f,1f) : Color.white;
                categoryButton.transition = Selectable.Transition.None;
            }
            values = Array.FindAll(values, a => a != null &&
                (a.category == "skill" ? "Навыки" : !string.IsNullOrEmpty(a.pathTitle) ? "Магия" : "Прочее") == abilityCategory);
            if (!string.IsNullOrEmpty(quickAbilityId))
            {
                var selected = Array.Find(values, a => a.abilityId == quickAbilityId);
                if (selected != null) abilityPath = selected.pathTitle;
            }
            if (abilityCategory == "Магия" && abilityPath == null)
            {
                var paths = new List<string>();
                foreach (var value in values) if (!paths.Contains(value.pathTitle)) paths.Add(value.pathTitle);
                Transform listParent = abilitiesRoot;
                if (sector34Style) listParent = CreateScrollableList(Mathf.Max(1, Mathf.CeilToInt(paths.Count / 3f)));
                for (int i = 0; i < paths.Count; i++)
                {
                    string path = paths[i];
                    int rows = Mathf.Max(1, Mathf.CeilToInt(paths.Count / 3f));
                    float x = .02f + (i % 3)*.33f;
                    float y = sector34Style ? 1f - (i / 3) / (float)rows : .74f - (i / 3)*.23f;
                    float height = sector34Style ? .82f / rows : .19f;
                    AbilityNavigation("MagicPath"+i, path, new Vector2(x,y-height), new Vector2(x+.30f,y),
                        () => { abilityPath = path; RenderAbilities(abilitySnapshot); }, listParent);
                }
                if (paths.Count > 0) return;
            }
            else
            {
                if (abilityCategory == "Магия") values = Array.FindAll(values, a => a.pathTitle == abilityPath);
                Transform listParent = abilitiesRoot;
                if (sector34Style) listParent = CreateScrollableList(Mathf.Max(1, Mathf.CeilToInt(values.Length / 3f)));
                for (int i = 0; i < values.Length; i++)
                {
                    var ability = values[i];
                    int rows = Mathf.Max(1, Mathf.CeilToInt(values.Length / 3f));
                    float x = .02f + (i % 3)*.33f;
                    float y = sector34Style ? 1f - (i / 3) / (float)rows : .72f - (i / 3)*.24f;
                    float height = sector34Style ? .82f / rows : .20f;
                    string displayTitle = AbilityDisplayTitle(ability);
                    var button = AbilityNavigation("Ability"+i, displayTitle, new Vector2(x,y-height), new Vector2(x+.30f,y),
                        () => { quickAbilityId = ability.abilityId; teleportAbilityTab = ability.abilityId == "echo-return"; RenderAbilityDetails(new[] { ability }); }, listParent);
                    DLWCharacterQuickSlotsRuntime.BindAbility(button, ability.abilityId, displayTitle);
                }
                if (values.Length > 0) return;
            }
            var empty = CreateText(abilitiesRoot, "Empty",
                DossierUi("Нет доступных способностей","No abilities available","Kullanılabilir yetenek yok","Keine Fähigkeiten verfügbar"),
                22f, FontStyles.Normal, TextAlignmentOptions.Center, Muted);
            SetAnchors(empty.rectTransform, new Vector2(.1f,.3f), new Vector2(.9f,.65f));
            if (sector34Style) StyleDossierText(empty, 32f, Sector34Text);

            Transform CreateScrollableList(int rows)
            {
                Image viewport = CreateImage(abilitiesRoot, "AbilityListViewport", Color.clear);
                viewport.raycastTarget = true;
                SetAnchors(viewport.rectTransform, new Vector2(.015f,.02f), new Vector2(.985f,.76f));
                viewport.gameObject.AddComponent<RectMask2D>();
                RectTransform content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
                content.SetParent(viewport.rectTransform, false);
                content.anchorMin = new Vector2(0f,1f); content.anchorMax = Vector2.one;
                content.pivot = new Vector2(.5f,1f); content.anchoredPosition = Vector2.zero;
                content.sizeDelta = new Vector2(0f, Mathf.Max(430f, rows * 164f));
                ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
                scroll.viewport = viewport.rectTransform; scroll.content = content;
                scroll.horizontal = false; scroll.vertical = true;
                scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 42f;
                return content;
            }
        }

        private void RenderAbilityDetails(CharacterAbility[] abilities)
        {
            Clear(abilitiesRoot);
            AbilityNavigation("BackToAbilities", DossierUi("НАЗАД","BACK","GERİ","ZURÜCK"), new Vector2(.035f,.84f), new Vector2(.32f,.99f),
                () => { quickAbilityId = null; teleportAbilityTab = false; RenderAbilities(abilitySnapshot); });
            CharacterAbility[] values = abilities ?? Array.Empty<CharacterAbility>();
            if (!string.IsNullOrEmpty(quickAbilityId) && quickAbilityId != "echo-return")
                values = Array.FindAll(values, value => value != null && value.abilityId == quickAbilityId);
            if (values.Length == 0)
            {
                TMP_Text empty = CreateText(abilitiesRoot, "Empty",
                    DossierUi("СПОСОБНОСТИ ЕЩЁ НЕ ОТКРЫТЫ\n\nИЗУЧАЙТЕ ПЯТЬ ПУТЕЙ ИЛИ ИСПОЛЬЗУЙТЕ ТЕХНОМАГИЧЕСКИЕ АРТЕФАКТЫ",
                        "ABILITIES ARE NOT UNLOCKED YET\n\nSTUDY THE FIVE PATHS OR USE TECHNOMAGICAL ARTIFACTS",
                        "YETENEKLER HENÜZ AÇILMADI\n\nBEŞ YOLU ÇALIŞIN VEYA TEKNOMAJİK ESERLER KULLANIN",
                        "FÄHIGKEITEN SIND NOCH NICHT FREIGESCHALTET\n\nERLERNE DIE FÜNF PFADE ODER NUTZE TECHNOMAGISCHE ARTEFAKTE"),
                    18f, FontStyles.Bold, TextAlignmentOptions.Center, Muted);
                SetAnchors(empty.rectTransform, new Vector2(.12f, .18f), new Vector2(.88f, .82f));
                if (sector34Style) StyleDossierText(empty, 32f, Sector34Text);
                return;
            }
            CharacterAbility echoAbility = Array.Find(values,
                value => value != null && value.abilityId == "echo-return");
            if (echoAbility != null)
            {
                Button overviewTab = CreateButton(abilitiesRoot, "AbilityOverviewTab", "НАЗАД",
                    new Color(.045f, .025f, .09f, 1f), new Color(.72f, .48f, 1f, 1f), 12f);
                SetAnchors(overviewTab.image.rectTransform, new Vector2(.035f, .86f), new Vector2(.25f, .965f));
                overviewTab.interactable = true;
                overviewTab.gameObject.SetActive(false);
                overviewTab.image.type = Image.Type.Simple;
                overviewTab.image.preserveAspect = true;
                overviewTab.onClick.AddListener(() => { teleportAbilityTab = false; RenderAbilities(abilitySnapshot); });
                Button teleportTab = CreateButton(abilitiesRoot, "TeleportTab", "ТЕЛЕПОРТ",
                    new Color(.025f, .09f, .13f, 1f), Cyan, 12f);
                SetAnchors(teleportTab.image.rectTransform, new Vector2(.26f, .86f), new Vector2(.475f, .965f));
                teleportTab.interactable = true;
                DLWCharacterQuickSlotsRuntime.BindAbility(teleportTab, "echo-return", AbilityDisplayTitle(echoAbility));
                teleportTab.onClick.AddListener(() => { teleportAbilityTab = true; RenderAbilities(abilitySnapshot); });
                teleportTab.gameObject.SetActive(false);
                if (teleportAbilityTab) { RenderTeleportAbilityList(); return; }
            }
            Transform detailsParent = abilitiesRoot;
            if (sector34Style)
            {
                Image viewport = CreateImage(abilitiesRoot, "AbilityDetailsViewport", Color.clear);
                viewport.raycastTarget = true;
                SetAnchors(viewport.rectTransform, new Vector2(.02f,.02f), new Vector2(.98f,.81f));
                viewport.gameObject.AddComponent<RectMask2D>();
                RectTransform content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
                content.SetParent(viewport.rectTransform, false);
                content.anchorMin = new Vector2(0f,1f); content.anchorMax = Vector2.one;
                content.pivot = new Vector2(.5f,1f); content.anchoredPosition = Vector2.zero;
                content.sizeDelta = new Vector2(0f, Mathf.Max(430f, values.Length * 300f));
                ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
                scroll.viewport = viewport.rectTransform; scroll.content = content;
                scroll.horizontal = false; scroll.vertical = true;
                scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 42f;
                detailsParent = content;
            }
            for (int i = 0; i < values.Length; i++)
            {
                CharacterAbility ability = values[i];
                float y1 = sector34Style ? 1f - i / (float)values.Length : .82f - i * .27f;
                float cardHeight = sector34Style ? .90f / values.Length : .23f;
                Image card = CreatePanel(detailsParent, "Ability_" + ability.abilityId,
                    new Color(.045f, .025f, .09f, 1f), new Color(.72f, .48f, 1f, 1f), 1f);
                SetAnchors(card.rectTransform, new Vector2(.035f, y1 - cardHeight), new Vector2(.965f, y1));
                string state = ability.status == "ready" ? DossierUi("ГОТОВА","READY","HAZIR","BEREIT") :
                    ability.status == "charge-required" ? DossierUi("ТРЕБУЕТСЯ ЗАРЯД","CHARGE REQUIRED","ŞARJ GEREKLİ","LADUNG ERFORDERLICH") :
                    DossierUi("ТРЕБУЕТСЯ ЗАГРУЖЕННЫЙ ЭХО-ЯКОРЬ","LOADED ECHO ANCHOR REQUIRED","YÜKLÜ YANKI ÇAPASI GEREKLİ","GELADENER ECHO-ANKER ERFORDERLICH");
                TMP_Text text = CreateText(card.rectTransform, "Text",
                    AbilityDisplayTitle(ability).ToUpperInvariant() + " · " + state + "\n" + AbilityDisplayPath(ability) +
                    " · " + DossierUi("ИСТОЧНИК: ","SOURCE: ","KAYNAK: ","QUELLE: ") + AbilityDisplaySource(ability) + "\n" + AbilityDisplayDescription(ability),
                    15f, FontStyles.Bold, TextAlignmentOptions.TopLeft, Ivory);
                SetAnchors(text.rectTransform, new Vector2(.035f, .18f), new Vector2(.72f, .9f));
                TMP_Text charge = CreateText(card.rectTransform, "Charge",
                    DossierUi("ЗАРЯД ","CHARGE ","ŞARJ ","LADUNG ") + ability.charge + "/" + Mathf.Max(100, ability.maximumCharge) +
                    "\n" + (ability.charge / Mathf.Max(1, ability.chargePerJump)) + " " + DossierUi("ПЕРЕХОДОВ","JUMPS","GEÇİŞ","SPRÜNGE"),
                    16f, FontStyles.Bold, TextAlignmentOptions.Center, Cyan);
                SetAnchors(charge.rectTransform, new Vector2(.75f, .18f), new Vector2(.965f, .9f));
                Button pin = CreateButton(card.rectTransform, "PinAbility", DossierUi("В быстрый слот","Quick slot","Hızlı yuva","Schnellzugriff"),
                    new Color(.03f,.09f,.13f,1f), Cyan, 12f);
                SetAnchors(pin.image.rectTransform, new Vector2(.035f,.01f), new Vector2(.45f,.19f));
                DLWCharacterQuickSlotsRuntime.BindAbility(pin, ability.abilityId, AbilityDisplayTitle(ability));
                if (sector34Style)
                {
                    StyleDossierSurface(card);
                    StyleDossierText(text, 28f, Sector34Text);
                    StyleDossierText(charge, 24f, Sector34Copper);
                    StyleDossierButton(pin, 26f);
                    EnableDossierScrolling(text);
                }
            }
        }

        private void RenderTeleportAbilityList()
        {
            CharacterInventoryItem sphere = Array.Find(inventorySnapshot != null && inventorySnapshot.items != null
                ? inventorySnapshot.items : Array.Empty<CharacterInventoryItem>(),
                item => item != null && item.itemId == "echo_sphere_standard");
            if (sphere == null || sphere.echoSphere == null)
            {
                TMP_Text unavailable = CreateText(abilitiesRoot, "TeleportUnavailable",
                    DossierUi("СТАНДАРТНАЯ СФЕРА ЭХА НЕ НАЙДЕНА","STANDARD ECHO SPHERE NOT FOUND","STANDART YANKI KÜRESİ BULUNAMADI","STANDARD-ECHOSPHÄRE NICHT GEFUNDEN"), 17f, FontStyles.Bold,
                    TextAlignmentOptions.Center, Muted);
                SetAnchors(unavailable.rectTransform, new Vector2(.12f, .2f), new Vector2(.88f, .72f));
                if (sector34Style) StyleDossierText(unavailable, 32f, Sector34Text);
                return;
            }
            EchoSphereState state = sphere.echoSphere;
            TMP_Text charge = CreateText(abilitiesRoot, "TeleportCharge",
                DossierUi("ЗАРЯД СФЕРЫ: ","SPHERE CHARGE: ","KÜRE ŞARJI: ","SPHÄRENLADUNG: ") + state.charge +
                "/100 · " + DossierUi("ДОСТУПНО ПЕРЕХОДОВ: ","AVAILABLE JUMPS: ","KULLANILABİLİR GEÇİŞ: ","VERFÜGBARE SPRÜNGE: ") + (state.charge / 10),
                15f, FontStyles.Bold, TextAlignmentOptions.Right, Cyan);
            SetAnchors(charge.rectTransform, new Vector2(.5f, .86f), new Vector2(.965f, .965f));
            if (sector34Style) StyleDossierText(charge, 28f, Sector34Copper);
            EchoAnchorState[] anchors = state.anchors ?? Array.Empty<EchoAnchorState>();
            if (anchors.Length == 0)
            {
                TMP_Text empty = CreateText(abilitiesRoot, "NoAnchors",
                    DossierUi("В СФЕРЕ НЕТ АКТИВНЫХ ЭХО-ЯКОРЕЙ\n\nОткройте Сферу в инвентаре и перенесите в неё загруженный якорь.",
                        "THE SPHERE HAS NO ACTIVE ECHO ANCHORS\n\nOpen the Sphere in the inventory and move a loaded anchor into it.",
                        "KÜREDE ETKİN YANKI ÇAPASI YOK\n\nEnvanterde Küreyi açın ve yüklü bir çapayı içine taşıyın.",
                        "DIE SPHÄRE HAT KEINE AKTIVEN ECHO-ANKER\n\nÖffne die Sphäre im Inventar und verschiebe einen geladenen Anker hinein."),
                    17f, FontStyles.Bold, TextAlignmentOptions.Center, Muted);
                SetAnchors(empty.rectTransform, new Vector2(.12f, .18f), new Vector2(.88f, .75f));
                if (sector34Style) StyleDossierText(empty, 30f, Sector34Text);
                return;
            }
            for (int i = 0; i < anchors.Length && i < 3; i++)
            {
                int capturedIndex = i;
                EchoAnchorState anchor = anchors[i];
                Image row = CreatePanel(abilitiesRoot, "TeleportAnchor_" + i,
                    new Color(.018f, .055f, .085f, 1f), Cyan, 1f);
                float y1 = .8f - i * .22f;
                SetAnchors(row.rectTransform, new Vector2(.035f, y1 - .18f), new Vector2(.965f, y1));
                TMP_Text coordinates = CreateText(row.rectTransform, "Coordinates",
                    (string.IsNullOrWhiteSpace(anchor.name) ? "ЭХО-ЯКОРЬ " + (i + 1) :
                        anchor.name.ToUpperInvariant()) + " · СЕКТОР " + anchor.locationId + "\n" +
                    anchor.sceneName + " · [" + Mathf.RoundToInt(anchor.x) + "; " + Mathf.RoundToInt(anchor.y) + "]",
                    14f, FontStyles.Bold, TextAlignmentOptions.Left, Ivory);
                bool canRename = selectedCharacter != null &&
                    string.Equals(selectedCharacter.characterId,
                        DLWOnlineCharacterRosterService.ActiveCharacterId, StringComparison.Ordinal) &&
                    !string.IsNullOrWhiteSpace(anchor.sourceInstanceId);
                SetAnchors(coordinates.rectTransform, new Vector2(.035f, .15f),
                    new Vector2(canRename ? .6f : .68f, .88f));
                if (canRename)
                {
                    Button rename = CreateButton(row.rectTransform, "RenameAnchor", string.Empty,
                        new Color(.025f, .09f, .13f, 1f), Cyan, 12f);
                    SetAnchors(rename.image.rectTransform, new Vector2(.61f, .2f), new Vector2(.7f, .8f));
                    Image editIcon = DLWPhoneHudStyle.Icon(rename.image.rectTransform, "edit", Cyan,
                        21f, 0f, "RenameAnchorIcon");
                    editIcon.rectTransform.anchorMin = editIcon.rectTransform.anchorMax =
                        editIcon.rectTransform.pivot = new Vector2(.5f, .5f);
                    editIcon.rectTransform.anchoredPosition = Vector2.zero;
                    rename.onClick.AddListener(() => ShowEchoAnchorNameEditor(sphere, capturedIndex, anchor));
                }
                Button teleport = CreateButton(row.rectTransform, "Teleport", DossierUi("ТЕЛЕПОРТ","TELEPORT","IŞINLAN","TELEPORT"),
                    new Color(.025f, .14f, .17f, 1f), state.charge >= 10 ? Cyan : Muted, 13f);
                SetAnchors(teleport.image.rectTransform, new Vector2(.72f, .2f), new Vector2(.96f, .8f));
                teleport.interactable = state.charge >= 10;
                teleport.onClick.AddListener(() => ConfirmEchoReturn(sphere, capturedIndex, anchor));
                if (sector34Style)
                {
                    StyleDossierSurface(row);
                    StyleDossierText(coordinates, 26f, Sector34Text);
                    if (canRename) StyleDossierButton(row.transform.Find("RenameAnchor")?.GetComponent<Button>(), 24f);
                    StyleDossierButton(teleport, 26f);
                }
            }
        }

        private void ShowEchoAnchorNameEditor(CharacterInventoryItem sphere, int anchorIndex,
            EchoAnchorState anchor)
        {
            if (sphere == null || anchor == null || inventorySnapshot == null) return;
            if (modalOverlay != null) Destroy(modalOverlay);
            Image shade = CreateImage(window.transform, "EchoAnchorNameEditor", new Color(0f, 0f, 0f, .9f));
            Stretch(shade.rectTransform); shade.raycastTarget = true; modalOverlay = shade.gameObject;
            Image card = CreatePanel(shade.rectTransform, "Card", new Color(.015f, .035f, .065f, 1f), Cyan, 2f);
            SetAnchors(card.rectTransform, new Vector2(.27f, .27f), new Vector2(.73f, .73f));
            TMP_Text heading = CreateText(card.rectTransform, "Title", DossierUi("ДАТЬ ИМЯ ПРОХОДУ","NAME PASSAGE","GEÇİŞİ ADLANDIR","PASSAGE BENENNEN"), 24f,
                FontStyles.Bold, TextAlignmentOptions.Center, Cyan);
            SetAnchors(heading.rectTransform, new Vector2(.07f, .76f), new Vector2(.93f, .92f));
            TMP_Text destination = CreateText(card.rectTransform, "Destination",
                DossierUi("ЭХО-ЯКОРЬ ","ECHO ANCHOR ","YANKI ÇAPASI ","ECHO-ANKER ") + (anchorIndex + 1) + " · " + DossierUi("СЕКТОР ","SECTOR ","SEKTÖR ","SEKTOR ") + anchor.locationId, 14f,
                FontStyles.Bold, TextAlignmentOptions.Center, Ivory);
            SetAnchors(destination.rectTransform, new Vector2(.08f, .61f), new Vector2(.92f, .75f));
            TMP_InputField input = CreateTextInput(card.rectTransform, "PassageName", DossierUi("НАЗВАНИЕ ПРОХОДА","PASSAGE NAME","GEÇİŞ ADI","PASSAGENAME"));
            SetAnchors(input.GetComponent<RectTransform>(), new Vector2(.08f, .39f), new Vector2(.92f, .58f));
            input.characterLimit = 32;
            input.text = anchor.name ?? string.Empty;
            Button cancel = CreateButton(card.rectTransform, "Cancel", DossierUi("ОТМЕНА","CANCEL","İPTAL","ABBRECHEN"),
                new Color(.12f, .035f, .03f, 1f), Red, 14f);
            SetAnchors(cancel.image.rectTransform, new Vector2(.08f, .1f), new Vector2(.46f, .3f));
            cancel.onClick.AddListener(() => { Destroy(shade.gameObject); modalOverlay = null; });
            Button save = CreateButton(card.rectTransform, "Save", DossierUi("СОХРАНИТЬ","SAVE","KAYDET","SPEICHERN"),
                new Color(.025f, .14f, .17f, 1f), Cyan, 14f);
            SetAnchors(save.image.rectTransform, new Vector2(.54f, .1f), new Vector2(.92f, .3f));
            save.onClick.AddListener(() =>
            {
                string value = (input.text ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(value))
                {
                    SetStatus("ВВЕДИТЕ ИМЯ ПРОХОДА", Red);
                    return;
                }
                Destroy(shade.gameObject); modalOverlay = null;
                StartCoroutine(RenameEchoAnchor(sphere, anchor, value));
            });
            input.Select();
            input.ActivateInputField();
            if (sector34Style)
            {
                PrepareSector34Modal(shade, card);
                SetAnchors(heading.rectTransform, new Vector2(.06f,.82f), new Vector2(.76f,.95f));
                SetAnchors(destination.rectTransform, new Vector2(.08f,.64f), new Vector2(.92f,.78f));
                SetAnchors(input.GetComponent<RectTransform>(), new Vector2(.15f,.42f), new Vector2(.85f,.58f));
                SetAnchors(cancel.image.rectTransform, new Vector2(.18f,.10f), new Vector2(.46f,.23f));
                SetAnchors(save.image.rectTransform, new Vector2(.54f,.10f), new Vector2(.82f,.23f));
                StyleDossierText(heading, 48f, Sector34Text);
                StyleDossierText(destination, 30f, Sector34Copper);
                StyleDossierInput(input);
                StyleDossierButton(cancel, 30f);
                StyleDossierButton(save, 30f);
            }
        }

        private IEnumerator RenameEchoAnchor(CharacterInventoryItem sphere, EchoAnchorState anchor, string name)
        {
            string characterId = selectedCharacter != null ? selectedCharacter.characterId : string.Empty;
            if (string.IsNullOrWhiteSpace(characterId) || anchor == null ||
                string.IsNullOrWhiteSpace(anchor.sourceInstanceId) ||
                !string.Equals(characterId, DLWOnlineCharacterRosterService.ActiveCharacterId,
                    StringComparison.Ordinal))
            {
                SetStatus("ПЕРЕКЛЮЧИТЕСЬ НА ЭТОГО ПЕРСОНАЖА", Red);
                yield break;
            }
            EchoOperationResponse response = null;
            yield return PostEcho("/dynasty/world/echo-sphere/anchor-name", new EchoAnchorNameRequest {
                token = ProfileService.GetCurrentSessionToken(), characterId = characterId,
                sphereInstanceId = sphere.instanceId, anchorSourceInstanceId = anchor.sourceInstanceId,
                name = name, expectedRevision = inventorySnapshot.revision },
                value => response = value);
            if (selectedCharacter == null ||
                !string.Equals(selectedCharacter.characterId, characterId, StringComparison.Ordinal) ||
                !string.Equals(DLWOnlineCharacterRosterService.ActiveCharacterId, characterId,
                    StringComparison.Ordinal))
                yield break;
            if (response != null && response.success && response.inventory != null)
            {
                inventorySnapshot = response.inventory;
                RenderAbilities(abilitySnapshot);
                SetStatus("ИМЯ ПРОХОДА СОХРАНЕНО", Green);
            }
            else SetStatus(response != null && response.error == "character-inventory-revision-conflict"
                ? "ИНВЕНТАРЬ ИЗМЕНИЛСЯ · ОБНОВИТЕ ДАННЫЕ" : "НЕ УДАЛОСЬ СОХРАНИТЬ ИМЯ ПРОХОДА", Red);
        }

        private void HandleInventoryItem(CharacterInventoryItem item)
        {
            if (item == null) return;
            if (item.itemId == "echo_anchor_blank") ShowImprintConfirmation(item);
            else if (item.itemId == "echo_sphere_standard") OpenSphere(item);
            else ShowItemDetails(item);
        }

        private void ShowItemDetails(CharacterInventoryItem item, bool readOnly = false)
        {
            if (modalOverlay != null) Destroy(modalOverlay);
            Image shade = CreateImage(window.transform, "ItemDetailsShade", new Color(0f, 0f, 0f, .72f));
            Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            modalOverlay = shade.gameObject;
            Image overlay = CreatePanel(shade.transform, "ItemDetails", new Color(.01f,.025f,.04f,.99f), Cyan, 1f);
            SetAnchors(overlay.rectTransform, new Vector2(.16f,.18f), new Vector2(.84f,.82f));
            string detailKey = DLWPersonalItemPresentation.QuestLocalizationKey(item.itemId);
            string title = DLWPersonalItemPresentation.QuestTitle(item.itemId, item.title);
            var heading = CreateText(overlay.transform, "ItemName", title, 32f, FontStyles.Bold, TextAlignmentOptions.Center, Gold);
            SetAnchors(heading.rectTransform, new Vector2(.06f,.79f), new Vector2(.84f,.95f));
            string description = detailKey == null ? ItemDetails(item) : GameLocalization.Text(detailKey + ".description");
            if (string.Equals(item.category, "quest", StringComparison.OrdinalIgnoreCase))
                description = GameLocalization.Text("dlw.inventory.quest_item") +
                    (detailKey == null ? string.Empty : "\n\n" + description);
            var body = CreateText(overlay.transform, "Description", description, 26f, FontStyles.Normal, TextAlignmentOptions.TopLeft, Ivory);
            SetAnchors(body.rectTransform, new Vector2(.06f,.09f), new Vector2(.94f,.74f));
            var close = CreateButton(overlay.transform, "CloseItem", "", Panel, Red, 22f);
            DLWCharacterSwitcherRuntime.CharacterActionIcon(close, "close", new Vector2(.87f,.81f), new Vector2(.96f,.96f), Red);
            close.onClick.AddListener(() => Destroy(shade.gameObject));
            if (sector34Style)
            {
                PrepareSector34Modal(shade, overlay);
                SetAnchors(heading.rectTransform, new Vector2(.06f,.84f), new Vector2(.78f,.96f));
                StyleDossierText(heading, 48f, Sector34Text);
                StyleDossierText(body, 30f, Sector34Text);
                StyleDossierHeaderButton(close, .88f, .97f, 40f, true);
            }
            if (readOnly)
            {
                if (sector34Style) EnableDossierScrolling(body);
                return;
            }
            if(item.itemId == "orhan-last-light-meal")
            {
                var art=CreateImage(overlay.transform,"OrhanMeal",Color.white);
                art.sprite=DLWPersonalItemPresentation.ResolveSprite(item.itemId,item.iconResourcePath);
                art.preserveAspect=true; art.raycastTarget=false;
                SetAnchors(art.rectTransform,new Vector2(.05f,.26f),new Vector2(.37f,.74f));
                SetAnchors(body.rectTransform,new Vector2(.40f,.26f),new Vector2(.94f,.74f));
                var eat=DLWObjectWindowUi.Button(overlay.transform,"EatMeal",GameLocalization.Text("dlw.lastlight.orhan_meal.eat"),()=>
                {
                    Destroy(shade.gameObject);
                    DLWOrhanMealRuntime.Consume(uiRoot);
                },new Vector2(.30f,.045f),new Vector2(.70f,.21f));
                eat.interactable=selectedCharacter?.characterId == DLWOnlineCharacterRosterService.ActiveCharacterId;
                DLWPhoneHudStyle.StationButton(eat);
                if (sector34Style) StyleDossierButton(eat, 28f);
            }
            else if (DLWPersonalItemPresentation.IsBlindBeaconHangarPart(item.itemId) ||
                DLWPersonalItemPresentation.IsSalvageWorkshopEquipment(item.itemId))
            {
                var itemIcon = CreateImage(overlay.transform, "HangarPartIcon", Color.white);
                itemIcon.sprite = DLWPersonalItemPresentation.ResolveSprite(item.itemId, item.iconResourcePath);
                itemIcon.enabled = itemIcon.sprite != null;
                itemIcon.preserveAspect = true;
                itemIcon.raycastTarget = false;
                SetAnchors(itemIcon.rectTransform, new Vector2(.06f,.20f), new Vector2(.35f,.73f));
                SetAnchors(heading.rectTransform, new Vector2(.06f,.79f), new Vector2(.84f,.95f));
                SetAnchors(body.rectTransform, new Vector2(.40f,.20f), new Vector2(.94f,.73f));
            }
            else if (item.itemId is DLWPersonalItemPresentation.SpyManifestItemId or DLWPersonalItemPresentation.SpyPassItemId)
            {
                var itemIcon = CreateImage(overlay.transform, "SealedCaseIcon", Color.white);
                itemIcon.sprite = DLWPersonalItemPresentation.ResolveSprite(item.itemId, item.iconResourcePath);
                itemIcon.preserveAspect = true;
                itemIcon.raycastTarget = false;
                SetAnchors(itemIcon.rectTransform, new Vector2(.06f,.24f), new Vector2(.35f,.73f));
                SetAnchors(body.rectTransform, new Vector2(.39f,.24f), new Vector2(.94f,.74f));
            }
            else if (DLWPersonalItemPresentation.IsGeoscanner(item.itemId))
            {
                var scannerIcon = DLWPhoneHudStyle.Icon(overlay.rectTransform, "scan", Cyan, 42f, 0f, "ScannerItemIcon");
                var scannerSprite = DLWPersonalItemPresentation.ResolveSprite(item.itemId, item.iconResourcePath);
                if (scannerSprite != null) { scannerIcon.sprite = scannerSprite; scannerIcon.color = Color.white; }
                scannerIcon.preserveAspect = true;
                SetAnchors(scannerIcon.rectTransform, new Vector2(.045f,.78f), new Vector2(.17f,.97f));
                SetAnchors(heading.rectTransform, new Vector2(.19f,.79f), new Vector2(.84f,.95f));
                body.fontSize = 18f;
                SetAnchors(body.rectTransform, new Vector2(.06f,.25f), new Vector2(.94f,.74f));
                var use = CreateButton(overlay.transform, "UseGeoscanner", DossierUi("ОТКРЫТЬ СКАНЕР","OPEN SCANNER","TARAYICIYI AÇ","SCANNER ÖFFNEN"), Panel, Cyan, 20f);
                SetAnchors(use.image.rectTransform, new Vector2(.29f,.055f), new Vector2(.71f,.20f));
                use.interactable = selectedCharacter?.characterId == DLWOnlineCharacterRosterService.ActiveCharacterId;
                if (!use.interactable) use.GetComponentInChildren<TMP_Text>().text = DossierUi("ПЕРЕКЛЮЧИТЕСЬ НА ПЕРСОНАЖА","SWITCH TO THIS CHARACTER","BU KARAKTERE GEÇ","ZU DIESER FIGUR WECHSELN");
                use.onClick.AddListener(() => StartCoroutine(OpenInventoryGeoscanner(item, use, overlay.gameObject)));
                if (sector34Style) StyleDossierButton(use, 28f);
            }
            if (sector34Style) EnableDossierScrolling(body);
        }

        private IEnumerator OpenInventoryGeoscanner(CharacterInventoryItem item, Button button, GameObject overlay)
        {
            string character = selectedCharacter?.characterId;
            string session = ProfileService.GetCurrentSessionToken();
            int generation = dossierGeneration;
            if (character != DLWOnlineCharacterRosterService.ActiveCharacterId || string.IsNullOrEmpty(session) ||
                inventorySnapshot?.items == null || !Array.Exists(inventorySnapshot.items,
                    value => value != null && value.instanceId == item.instanceId &&
                        DLWPersonalItemPresentation.IsGeoscanner(value.itemId) && value.quantity > 0)) yield break;
            button.interactable = false;
            DLWGeologyService.InvalidateScannerInventory();
            yield return DLWGeologyService.Send("state", response =>
            {
                if (this == null || generation != dossierGeneration || selectedCharacter?.characterId != character ||
                    DLWOnlineCharacterRosterService.ActiveCharacterId != character ||
                    ProfileService.GetCurrentSessionToken() != session || window == null || !window.activeInHierarchy ||
                    overlay == null || modalOverlay != overlay) return;
                button.interactable = true;
                if (response?.success == true && DLWGeologyService.ScannerAvailable)
                {
                    Destroy(overlay); Close(); DLWGeologyRuntime.Open();
                }
                else
                {
                    SetStatus(response?.success == true ? "СКАНЕР НЕДОСТУПЕН · ПРОВЕРЬТЕ ПРЕДМЕТ И ДОПУСК" :
                        "НЕ УДАЛОСЬ ПРОВЕРИТЬ СКАНЕР · ОБНОВИТЕ ДАННЫЕ", Gold);
                    RefreshInventoryIfOpen();
                }
            });
        }

        private void ShowImprintConfirmation(CharacterInventoryItem anchor)
        {
            ShowConfirmation(DossierUi("ЗАПИСАТЬ КООРДИНАТЫ?","RECORD COORDINATES?","KOORDİNATLAR KAYDEDİLSİN Mİ?","KOORDINATEN AUFZEICHNEN?"),
                DossierUi("Эхо-якорь должен оставаться неподвижным 30 секунд. Перемещение прервёт запись.","The Echo Anchor must remain still for 30 seconds. Movement interrupts recording.","Yankı Çapası 30 saniye sabit kalmalıdır. Hareket kaydı keser.","Der Echo-Anker muss 30 Sekunden stillstehen. Bewegung unterbricht die Aufzeichnung."),
                DossierUi("НАЧАТЬ ЗАПИСЬ","START RECORDING","KAYDI BAŞLAT","AUFZEICHNUNG STARTEN"), () =>
                {
                    if (imprintRoutine != null) StopCoroutine(imprintRoutine);
                    imprintRoutine = StartCoroutine(ImprintAnchor(anchor));
                });
        }

        private IEnumerator ImprintAnchor(CharacterInventoryItem anchor)
        {
            EchoOperationResponse startResponse = null;
            yield return PostEcho("/dynasty/world/echo-anchor/imprint", new EchoImprintRequest {
                token = ProfileService.GetCurrentSessionToken(),
                connectionId = DLWOnlineWorldRuntime.CurrentConnectionId,
                operation = "start", anchorInstanceId = anchor.instanceId }, value => startResponse = value);
            if (startResponse == null || !startResponse.success)
            {
                imprintRoutine = null;
                SetStatus("НЕ УДАЛОСЬ НАЧАТЬ ЗАПИСЬ ЭХО-ЯКОРЯ", Red);
                yield break;
            }
            if (modalOverlay != null) Destroy(modalOverlay);
            Image overlay = CreatePanel(window.transform, "EchoImprintProgress",
                new Color(0f, .008f, .018f, .96f), Cyan, 2f);
            Stretch(overlay.rectTransform); modalOverlay = overlay.gameObject;
            TMP_Text label = CreateText(overlay.rectTransform, "Title", DossierUi("ЗАПИСЬ КООРДИНАТ ЭХА","RECORDING ECHO COORDINATES","YANKI KOORDİNATLARI KAYDEDİLİYOR","ECHO-KOORDINATEN WERDEN AUFGEZEICHNET"),
                28f, FontStyles.Bold, TextAlignmentOptions.Center, Gold);
            SetAnchors(label.rectTransform, new Vector2(.2f, .58f), new Vector2(.8f, .72f));
            Image track = CreateImage(overlay.rectTransform, "Track", new Color(.03f, .08f, .1f, 1f));
            SetAnchors(track.rectTransform, new Vector2(.2f, .44f), new Vector2(.8f, .49f));
            Image fill = CreateImage(track.rectTransform, "Fill", Cyan);
            SetAnchors(fill.rectTransform, Vector2.zero, new Vector2(0f, 1f));
            TMP_Text timer = CreateText(overlay.rectTransform, "Timer", "30 " + DossierUi("СЕКУНД","SECONDS","SANİYE","SEKUNDEN"),
                18f, FontStyles.Bold, TextAlignmentOptions.Center, Ivory);
            SetAnchors(timer.rectTransform, new Vector2(.2f, .32f), new Vector2(.8f, .42f));
            if (sector34Style)
            {
                overlay.overrideSprite = null;
                overlay.sprite = null;
                overlay.color = Sector34Background;
                foreach (Shadow shadow in overlay.GetComponents<Shadow>()) shadow.enabled = false;
                SetAnchors(label.rectTransform, new Vector2(.08f,.66f), new Vector2(.92f,.82f));
                SetAnchors(track.rectTransform, new Vector2(.12f,.45f), new Vector2(.88f,.51f));
                SetAnchors(timer.rectTransform, new Vector2(.2f,.29f), new Vector2(.8f,.42f));
                StyleDossierText(label, 48f, Sector34Text);
                StyleDossierText(timer, 34f, Sector34Copper);
                track.color = new Color(.08f,.10f,.10f,1f);
                fill.color = Sector34Copper;
            }
            float elapsed = 0f;
            while (elapsed < 30f)
            {
                elapsed += Time.unscaledDeltaTime;
                float ratio = Mathf.Clamp01(elapsed / 30f);
                fill.rectTransform.anchorMax = new Vector2(ratio, 1f);
                timer.text = Mathf.CeilToInt(30f - elapsed) + " " + DossierUi("СЕКУНД","SECONDS","SANİYE","SEKUNDEN");
                yield return null;
            }
            EchoOperationResponse response = null;
            yield return PostEcho("/dynasty/world/echo-anchor/imprint", new EchoImprintRequest {
                token = ProfileService.GetCurrentSessionToken(),
                connectionId = DLWOnlineWorldRuntime.CurrentConnectionId,
                operation = "complete", anchorInstanceId = anchor.instanceId }, value => response = value);
            if (modalOverlay != null) Destroy(modalOverlay);
            modalOverlay = null; imprintRoutine = null;
            if (response != null && response.success && response.inventory != null)
            {
                inventorySnapshot = response.inventory; RenderInventory(inventorySnapshot);
                SetStatus("КООРДИНАТЫ ЗАПИСАНЫ · ЭХО-ЯКОРЬ ЗАГРУЖЕН", Green);
            }
            else SetStatus("ЗАПИСЬ ЭХО-ЯКОРЯ ПРЕРВАНА", Red);
        }

        private IEnumerator PostEcho(string path, object payload, Action<EchoOperationResponse> completed)
        {
            string url = BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path);
            byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
            using UnityWebRequest request = new UnityWebRequest(url, "POST") {
                uploadHandler = new UploadHandlerRaw(bytes), downloadHandler = new DownloadHandlerBuffer() };
            request.SetRequestHeader("Content-Type", "application/json");
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, ProfileService.GetCurrentSessionToken());
            request.timeout = 10;
            yield return request.SendWebRequest();
            EchoOperationResponse response = null;
            if (request.downloadHandler != null && !string.IsNullOrWhiteSpace(request.downloadHandler.text))
                try { response = JsonUtility.FromJson<EchoOperationResponse>(request.downloadHandler.text); }
                catch (ArgumentException) { }
            completed?.Invoke(response);
        }

        private void ShowConfirmation(string heading, string message, string acceptLabel, Action accepted)
        {
            if (modalOverlay != null) Destroy(modalOverlay);
            Image shade = CreateImage(window.transform, "EchoConfirmation", new Color(0f, 0f, 0f, .88f));
            Stretch(shade.rectTransform); shade.raycastTarget = true; modalOverlay = shade.gameObject;
            Image card = CreatePanel(shade.rectTransform, "Card", new Color(.015f, .035f, .065f, 1f), Gold, 2f);
            SetAnchors(card.rectTransform, new Vector2(.26f, .28f), new Vector2(.74f, .72f));
            TMP_Text titleText = CreateText(card.rectTransform, "Title", heading, 25f,
                FontStyles.Bold, TextAlignmentOptions.Center, Gold);
            SetAnchors(titleText.rectTransform, new Vector2(.07f, .68f), new Vector2(.93f, .91f));
            TMP_Text body = CreateText(card.rectTransform, "Body", message, 16f,
                FontStyles.Bold, TextAlignmentOptions.Center, Ivory);
            SetAnchors(body.rectTransform, new Vector2(.08f, .35f), new Vector2(.92f, .67f));
            Button cancel = CreateButton(card.rectTransform, "Cancel", DossierUi("ОТМЕНА","CANCEL","İPTAL","ABBRECHEN"),
                new Color(.12f, .035f, .03f, 1f), Red, 14f);
            SetAnchors(cancel.image.rectTransform, new Vector2(.08f, .09f), new Vector2(.46f, .28f));
            cancel.onClick.AddListener(() => { Destroy(shade.gameObject); modalOverlay = null; });
            Button accept = CreateButton(card.rectTransform, "Accept", acceptLabel,
                new Color(.025f, .14f, .17f, 1f), Cyan, 14f);
            SetAnchors(accept.image.rectTransform, new Vector2(.54f, .09f), new Vector2(.92f, .28f));
            accept.onClick.AddListener(() =>
            {
                Destroy(shade.gameObject); modalOverlay = null; accepted?.Invoke();
            });
            if (sector34Style)
            {
                PrepareSector34Modal(shade, card);
                SetAnchors(titleText.rectTransform, new Vector2(.06f,.82f), new Vector2(.80f,.96f));
                SetAnchors(body.rectTransform, new Vector2(.10f,.30f), new Vector2(.90f,.76f));
                SetAnchors(cancel.image.rectTransform, new Vector2(.18f,.09f), new Vector2(.46f,.22f));
                SetAnchors(accept.image.rectTransform, new Vector2(.54f,.09f), new Vector2(.82f,.22f));
                StyleDossierText(titleText, 48f, Sector34Text);
                StyleDossierText(body, 30f, Sector34Text);
                StyleDossierButton(cancel, 30f);
                StyleDossierButton(accept, 30f);
                EnableDossierScrolling(body);
            }
        }

        internal static TMP_InputField CreateTextInput(Transform parent, string name, string placeholderValue)
        {
            Image background = CreatePanel(parent, name, new Color(.008f, .025f, .04f, 1f), Cyan, 1f);
            background.raycastTarget = true;
            TMP_Text text = CreateText(background.rectTransform, "Text", string.Empty, 18f,
                FontStyles.Normal, TextAlignmentOptions.MidlineLeft, Ivory);
            Stretch(text.rectTransform, new Vector2(16f, 6f), new Vector2(-16f, -6f));
            TMP_Text placeholder = CreateText(background.rectTransform, "Placeholder", placeholderValue, 17f,
                FontStyles.Italic, TextAlignmentOptions.MidlineLeft, Muted);
            Stretch(placeholder.rectTransform, new Vector2(16f, 6f), new Vector2(-16f, -6f));
            TMP_InputField input = background.gameObject.AddComponent<TMP_InputField>();
            input.textComponent = text;
            input.placeholder = placeholder;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.contentType = TMP_InputField.ContentType.Standard;
            input.targetGraphic = background;
            return input;
        }

        private void OpenSphere(CharacterInventoryItem sphere)
        {
            if (sphere == null || inventorySnapshot == null) return;
            if (modalOverlay != null) Destroy(modalOverlay);
            Image shade = CreateImage(window.transform, "EchoSphereInventory", new Color(0f, .005f, .015f, .97f));
            Stretch(shade.rectTransform); shade.raycastTarget = true; modalOverlay = shade.gameObject;
            TMP_Text heading = CreateText(shade.rectTransform, "Title", DossierUi("СТАНДАРТНАЯ СФЕРА ЭХА","STANDARD ECHO SPHERE","STANDART YANKI KÜRESİ","STANDARD-ECHOSPHÄRE"),
                28f, FontStyles.Bold, TextAlignmentOptions.Center, Gold);
            SetAnchors(heading.rectTransform, new Vector2(.2f, .89f), new Vector2(.8f, .97f));
            Button close = CreateButton(shade.rectTransform, "Close", DossierUi("ЗАКРЫТЬ ×","CLOSE ×","KAPAT ×","SCHLIESSEN ×"),
                new Color(.12f, .035f, .03f, 1f), Red, 13f);
            SetAnchors(close.image.rectTransform, new Vector2(.82f, .9f), new Vector2(.96f, .96f));
            close.onClick.AddListener(() => { Destroy(shade.gameObject); modalOverlay = null; });

            Image bag = CreatePanel(shade.rectTransform, "Bag", new Color(.008f, .025f, .04f, 1f), Cyan, 1f);
            SetAnchors(bag.rectTransform, new Vector2(.04f, .08f), new Vector2(.49f, .86f));
            TMP_Text bagTitle = CreateText(bag.rectTransform, "Title", DossierUi("СУМКА ПЕРСОНАЖА · ЗАГРУЖЕННЫЕ ЯКОРЯ","CHARACTER BAG · LOADED ANCHORS","KARAKTER ÇANTASI · YÜKLÜ ÇAPALAR","FIGURENTASCHE · GELADENE ANKER"),
                15f, FontStyles.Bold, TextAlignmentOptions.Center, Cyan);
            SetAnchors(bagTitle.rectTransform, new Vector2(.04f, .9f), new Vector2(.96f, .98f));

            Image spherePanel = CreatePanel(shade.rectTransform, "Sphere", new Color(.035f, .02f, .07f, 1f), Gold, 1f);
            SetAnchors(spherePanel.rectTransform, new Vector2(.51f, .08f), new Vector2(.96f, .86f));
            Image sphereIcon = CreateImage(spherePanel.rectTransform, "Icon", Color.white);
            sphereIcon.sprite = global::DownloadedResources.Load<Sprite>(sphere.iconResourcePath);
            sphereIcon.preserveAspect = true;
            SetAnchors(sphereIcon.rectTransform, new Vector2(.08f, .38f), new Vector2(.52f, .86f));
            EchoSphereState state = sphere.echoSphere ?? new EchoSphereState { capacity = 3,
                anchors = Array.Empty<EchoAnchorState>(), charge = 0, maximumCharge = 100, chargePerJump = 10 };
            TMP_Text chargeLabel = CreateText(spherePanel.rectTransform, "ChargeLabel",
                DossierUi("ЗАРЯД ","CHARGE ","ŞARJ ","LADUNG ") + state.charge + "/100 · " + (state.charge / 10) + " " + DossierUi("ПЕРЕХОДОВ","JUMPS","GEÇİŞ","SPRÜNGE"),
                14f, FontStyles.Bold, TextAlignmentOptions.Center, Cyan);
            SetAnchors(chargeLabel.rectTransform, new Vector2(.06f, .29f), new Vector2(.94f, .37f));
            Image chargeTrack = CreateImage(spherePanel.rectTransform, "ChargeTrack", new Color(.03f, .07f, .1f, 1f));
            SetAnchors(chargeTrack.rectTransform, new Vector2(.08f, .24f), new Vector2(.92f, .285f));
            Image chargeFill = CreateImage(chargeTrack.rectTransform, "ChargeFill", Cyan);
            SetAnchors(chargeFill.rectTransform, Vector2.zero, new Vector2(Mathf.Clamp01(state.charge / 100f), 1f));

            RectTransform[] slots = new RectTransform[3];
            for (int i = 0; i < 3; i++)
            {
                EchoAnchorState bound = state.anchors != null && i < state.anchors.Length ? state.anchors[i] : null;
                Button slot = CreateButton(spherePanel.rectTransform, "AnchorSlot_" + i,
                    bound == null ? DossierUi("ЯКОРЬ ","ANCHOR ","ÇAPA ","ANKER ") + (i + 1) + "\n" + DossierUi("ПЕРЕТАЩИТЕ СЮДА","DRAG HERE","BURAYA SÜRÜKLEYİN","HIERHER ZIEHEN") :
                    (string.IsNullOrWhiteSpace(bound.name) ? DossierUi("ЯКОРЬ ","ANCHOR ","ÇAPA ","ANKER ") + (i + 1) :
                        bound.name.ToUpperInvariant()) + "\n" + GameLocalization.Text("dlw.roster.sector") + " " + bound.locationId,
                    new Color(.02f, .05f, .08f, 1f), bound == null ? Muted : Green, 11f);
                SetAnchors(slot.image.rectTransform, new Vector2(.56f, .68f - i * .2f),
                    new Vector2(.94f, .84f - i * .2f));
                slot.interactable = bound != null && state.charge >= Mathf.Max(1, state.chargePerJump);
                slots[i] = slot.image.rectTransform;
                if (bound != null)
                {
                    int capturedIndex = i;
                    EchoAnchorState capturedAnchor = bound;
                    slot.onClick.AddListener(() => ConfirmEchoReturn(sphere, capturedIndex, capturedAnchor));
                }
            }

            CharacterInventoryItem[] loaded = Array.FindAll(inventorySnapshot.items ?? Array.Empty<CharacterInventoryItem>(),
                item => item != null && item.itemId == "echo_anchor_loaded");
            for (int i = 0; i < loaded.Length && i < 12; i++)
            {
                CharacterInventoryItem anchor = loaded[i];
                int col = i % 3, row = i / 3;
                Button itemButton = CreateButton(bag.rectTransform, "LoadedAnchor_" + i,
                    DossierUi("СЕКТОР ","SECTOR ","SEKTÖR ","SEKTOR ") + (anchor.echoAnchor != null ? anchor.echoAnchor.locationId : "—"),
                    new Color(.04f, .08f, .15f, 1f), new Color(.35f, .65f, 1f, 1f), 10f);
                float x0 = .04f + col * .32f, y1 = .87f - row * .21f;
                SetAnchors(itemButton.image.rectTransform, new Vector2(x0, y1 - .18f), new Vector2(x0 + .28f, y1));
                EventTrigger trigger = itemButton.gameObject.AddComponent<EventTrigger>();
                EventTrigger.Entry beginDrag = new EventTrigger.Entry { eventID = EventTriggerType.BeginDrag };
                beginDrag.callback.AddListener(_ => SetStatus("ПЕРЕНЕСИТЕ ЯКОРЬ В СВОБОДНЫЙ СЛОТ СФЕРЫ", Cyan));
                trigger.triggers.Add(beginDrag);
                EventTrigger.Entry endDrag = new EventTrigger.Entry { eventID = EventTriggerType.EndDrag };
                endDrag.callback.AddListener(data =>
                {
                    PointerEventData pointer = data as PointerEventData;
                    if (pointer == null) return;
                    for (int slotIndex = 0; slotIndex < slots.Length; slotIndex++)
                        if (RectTransformUtility.RectangleContainsScreenPoint(slots[slotIndex], pointer.position, pointer.pressEventCamera))
                        {
                            ConfirmSphereBinding(sphere, anchor); break;
                        }
                });
                trigger.triggers.Add(endDrag);
                if (sector34Style) StyleDossierButton(itemButton, 22f);
            }
            TMP_Text hint = CreateText(bag.rectTransform, "Hint",
                loaded.Length == 0 ? DossierUi("В СУМКЕ НЕТ ЗАГРУЖЕННЫХ ЭХО-ЯКОРЕЙ","NO LOADED ECHO ANCHORS IN THE BAG","ÇANTADA YÜKLÜ YANKI ÇAPASI YOK","KEINE GELADENEN ECHO-ANKER IN DER TASCHE") :
                DossierUi("УДЕРЖИВАЙТЕ ЯКОРЬ И ПЕРЕТАЩИТЕ ЕГО В ОДИН ИЗ ТРЁХ СЛОТОВ","HOLD THE ANCHOR AND DRAG IT TO ONE OF THREE SLOTS","ÇAPAYI TUTUP ÜÇ YUVADAN BİRİNE SÜRÜKLEYİN","ANKER HALTEN UND IN EINEN DER DREI PLÄTZE ZIEHEN"),
                12f, FontStyles.Bold, TextAlignmentOptions.Center, loaded.Length == 0 ? Muted : Ivory);
            SetAnchors(hint.rectTransform, new Vector2(.05f, .03f), new Vector2(.95f, .13f));
            if (sector34Style)
            {
                shade.color = Sector34Background;
                SetAnchors(heading.rectTransform, new Vector2(.05f,.87f), new Vector2(.76f,.97f));
                SetAnchors(close.image.rectTransform, new Vector2(.84f,.88f), new Vector2(.96f,.97f));
                StyleDossierText(heading, 46f, Sector34Text);
                StyleDossierButton(close, 28f);
                StyleDossierSurface(bag);
                StyleDossierSurface(spherePanel);
                StyleDossierText(bagTitle, 28f, Sector34Copper);
                StyleDossierText(chargeLabel, 26f, Sector34Copper);
                StyleDossierText(hint, 24f, Sector34Text);
                for (int i = 0; i < slots.Length; i++)
                    if (slots[i] != null) StyleDossierButton(slots[i].GetComponent<Button>(), 22f);
            }
        }

        private void ConfirmSphereBinding(CharacterInventoryItem sphere, CharacterInventoryItem anchor)
        {
            if (modalOverlay != null) Destroy(modalOverlay);
            modalOverlay = null;
            string sector = anchor.echoAnchor != null ? anchor.echoAnchor.locationId : "—";
            ShowConfirmation(DossierUi("ЗАКРЕПИТЬ ЭХО-ЯКОРЬ?","BIND ECHO ANCHOR?","YANKI ÇAPASI BAĞLANSIN MI?","ECHO-ANKER BINDEN?"),
                DossierUi("Вы уверены, что хотите закрепить за этой Сферой якорь сектора ","Bind this Sphere to the anchor in sector ","Bu Küre sektör çapasına bağlansın mı: ","Diese Sphäre an den Anker in Sektor ") + sector + DossierUi("? Якорь исчезнет из сумки.","? The anchor will leave the bag.","? Çapa çantadan çıkar."," binden? Der Anker verschwindet aus der Tasche."),
                DossierUi("ЗАКРЕПИТЬ","BIND","BAĞLA","BINDEN"), () => StartCoroutine(BindSphereAnchor(sphere, anchor)));
        }

        private IEnumerator BindSphereAnchor(CharacterInventoryItem sphere, CharacterInventoryItem anchor)
        {
            EchoOperationResponse response = null;
            yield return PostEcho("/dynasty/world/echo-sphere/bind", new EchoBindRequest {
                token = ProfileService.GetCurrentSessionToken(), sphereInstanceId = sphere.instanceId,
                anchorInstanceId = anchor.instanceId, expectedRevision = inventorySnapshot.revision },
                value => response = value);
            if (response != null && response.success && response.inventory != null)
            {
                inventorySnapshot = response.inventory; RenderInventory(inventorySnapshot);
                SetStatus("ЭХО-ЯКОРЬ ЗАКРЕПЛЁН ЗА СФЕРОЙ", Green);
            }
            else SetStatus("НЕ УДАЛОСЬ ЗАКРЕПИТЬ ЭХО-ЯКОРЬ", Red);
        }

        private void ConfirmEchoReturn(CharacterInventoryItem sphere, int anchorIndex, EchoAnchorState anchor)
        {
            if (modalOverlay != null) Destroy(modalOverlay);
            modalOverlay = null;
            ShowConfirmation(DossierUi("ОТКРЫТЬ ПЕРЕХОД ПО ЭХУ?","OPEN ECHO PASSAGE?","YANKI GEÇİŞİ AÇILSIN MI?","ECHO-PASSAGE ÖFFNEN?"),
                DossierUi("Назначение: сектор ","Destination: sector ","Hedef: sektör ","Ziel: Sektor ") + anchor.locationId + DossierUi(". Будет израсходовано 10 единиц заряда Сферы.",". This consumes 10 Sphere charge.",". 10 Küre şarjı tüketilir.",". Dies verbraucht 10 Sphärenladung."),
                DossierUi("ПЕРЕЙТИ","TRAVEL","GEÇ","REISEN"), () => StartCoroutine(ReturnByEcho(sphere, anchorIndex)));
        }

        private IEnumerator ReturnByEcho(CharacterInventoryItem sphere, int anchorIndex)
        {
            if (echoTransitRoutine != null) yield break;
            EchoOperationResponse response = null;
            yield return PostEcho("/dynasty/world/echo-sphere/return/start", new EchoReturnRequest {
                token = ProfileService.GetCurrentSessionToken(),
                connectionId = DLWOnlineWorldRuntime.CurrentConnectionId,
                sphereInstanceId = sphere.instanceId, anchorIndex = anchorIndex,
                expectedRevision = inventorySnapshot.revision,
                portalDiameter = ResolveEchoPortalDiameter() }, value => response = value);
            if (response == null || !response.success || response.destination == null ||
                string.IsNullOrWhiteSpace(response.transitId))
            {
                SetStatus("ПЕРЕХОД ПО ЭХУ НЕ ОТКРЫТ · " + ErrorMessage(response?.error), Red); yield break;
            }
            Close();
            echoTransitRoutine = StartCoroutine(RunEchoTransit(response));
        }

        private IEnumerator RunEchoTransit(EchoOperationResponse start)
        {
            echoTransitCancelRequested = false;
            DLWPlayerCapsuleController capsule = FindAnyObjectByType<DLWPlayerCapsuleController>();
            RectTransform capsuleRect = capsule != null ? capsule.GetComponent<RectTransform>() : null;
            CanvasGroup capsuleGroup = capsule != null
                ? capsule.GetComponent<CanvasGroup>() ?? capsule.gameObject.AddComponent<CanvasGroup>() : null;
            Vector3 originalScale = capsuleRect != null ? capsuleRect.localScale : Vector3.one;
            float originalAlpha = capsuleGroup != null ? capsuleGroup.alpha : 1f;
            capsule?.HoldPosition();
            capsule?.SetMovementLocked(true);

            Image shade = CreateImage(uiRoot, "EchoTransitCountdown", new Color(0f, .01f, .025f, .24f));
            Stretch(shade.rectTransform); shade.raycastTarget = true; shade.transform.SetAsLastSibling();
            Image card = CreatePanel(shade.rectTransform, "CountdownCard",
                new Color(.008f, .025f, .045f, .96f), Cyan, 2f);
            SetAnchors(card.rectTransform, new Vector2(.31f, .78f), new Vector2(.69f, .965f));
            TMP_Text countdown = CreateText(card.rectTransform, "Countdown",
                DossierUi("ОТКРЫТИЕ ПЕРЕХОДА","OPENING PASSAGE","GEÇİŞ AÇILIYOR","PASSAGE WIRD GEÖFFNET"),
                20f, FontStyles.Bold, TextAlignmentOptions.Center, Ivory);
            SetAnchors(countdown.rectTransform, new Vector2(.05f, .58f), new Vector2(.95f, .94f));
            Image track = CreateImage(card.rectTransform, "Track", new Color(.03f, .08f, .11f, 1f));
            SetAnchors(track.rectTransform, new Vector2(.07f, .42f), new Vector2(.93f, .54f));
            Image fill = CreateImage(track.rectTransform, "Fill", Cyan);
            SetAnchors(fill.rectTransform, Vector2.zero, new Vector2(.001f, 1f));
            Button cancel = CreateButton(card.rectTransform, "CancelEchoTransit",
                DossierUi("ОТМЕНИТЬ ПЕРЕХОД","CANCEL PASSAGE","GEÇİŞİ İPTAL ET","PASSAGE ABBRECHEN"),
                new Color(.15f, .035f, .025f, 1f), Red, 13f);
            SetAnchors(cancel.image.rectTransform, new Vector2(.24f, .07f), new Vector2(.76f, .34f));
            cancel.onClick.AddListener(() =>
            {
                if (echoTransitCancelRequested) return;
                echoTransitCancelRequested = true;
                cancel.interactable = false;
                cancel.GetComponentInChildren<TMP_Text>().text =
                    DossierUi("ОТМЕНА...","CANCELLING...","İPTAL EDİLİYOR...","WIRD ABGEBROCHEN...");
            });

            float localStartedAt = Time.unscaledTime;
            float transitDuration = Mathf.Max(10f, start.durationSeconds);
            while (!echoTransitCancelRequested)
            {
                float elapsed = Time.unscaledTime - localStartedAt;
                float progress = Mathf.Clamp01(elapsed / transitDuration);
                float remaining = Mathf.Max(0f, transitDuration - elapsed);
                countdown.text = DossierUi("ПРОСТРАНСТВЕННЫЙ КОРИДОР ОТКРОЕТСЯ ЧЕРЕЗ ",
                    "SPATIAL CORRIDOR OPENS IN ","UZAMSAL KORİDORUN AÇILMASINA ",
                    "RAUMKORRIDOR ÖFFNET SICH IN ") + Mathf.CeilToInt(remaining) + " " +
                    DossierUi("СЕК.","SEC.","SN.","SEK.");
                fill.rectTransform.anchorMax = new Vector2(Mathf.Max(.001f, progress), 1f);
                if (progress >= .78f && capsuleRect != null)
                {
                    float entry = Mathf.SmoothStep(0f, 1f, (progress - .78f) / .22f);
                    capsuleRect.localScale = Vector3.Lerp(originalScale, originalScale * .08f, entry);
                    if (capsuleGroup != null) capsuleGroup.alpha = Mathf.Lerp(originalAlpha, .04f, entry);
                }
                if (elapsed >= transitDuration + .25f) break;
                yield return null;
            }

            if (echoTransitCancelRequested)
            {
                EchoOperationResponse cancelled = null;
                yield return PostEcho("/dynasty/world/echo-sphere/return/cancel", new EchoTransitRequest {
                    token = ProfileService.GetCurrentSessionToken(),
                    connectionId = DLWOnlineWorldRuntime.CurrentConnectionId,
                    transitId = start.transitId }, value => cancelled = value);
                RestoreAfterEchoTransit(capsule, capsuleRect, capsuleGroup, originalScale, originalAlpha);
                Destroy(shade.gameObject);
                echoTransitRoutine = null;
                window.SetActive(true); window.transform.SetAsLastSibling();
                SetStatus(cancelled != null && cancelled.success
                    ? "ПЕРЕХОД ОТМЕНЁН · ЗАРЯД НЕ ИЗРАСХОДОВАН"
                    : "ПЕРЕХОД ОСТАНОВЛЕН ЛОКАЛЬНО", cancelled != null && cancelled.success ? Gold : Red);
                yield break;
            }

            EchoOperationResponse response = null;
            countdown.text = DossierUi("СТАБИЛИЗАЦИЯ ПРОСТРАНСТВЕННОГО КОРИДОРА",
                "STABILIZING SPATIAL CORRIDOR","UZAMSAL KORİDOR DENGELENİYOR",
                "RAUMKORRIDOR WIRD STABILISIERT");
            for (int attempt = 0; attempt < 5; attempt++)
            {
                yield return PostEcho("/dynasty/world/echo-sphere/return/complete", new EchoTransitRequest {
                    token = ProfileService.GetCurrentSessionToken(),
                    connectionId = DLWOnlineWorldRuntime.CurrentConnectionId,
                    transitId = start.transitId }, value => response = value);
                if (response != null && response.success) break;
                if (response == null || response.error != "echo-return-still-charging") break;
                yield return new WaitForSecondsRealtime(.6f);
            }
            Destroy(shade.gameObject);
            echoTransitRoutine = null;
            if (response == null || !response.success || response.destination == null)
            {
                RestoreAfterEchoTransit(capsule, capsuleRect, capsuleGroup, originalScale, originalAlpha);
                window.SetActive(true); window.transform.SetAsLastSibling();
                SetStatus("ПЕРЕХОД ПО ЭХУ НЕ ЗАВЕРШЁН · " + ErrorMessage(response?.error), Red);
                yield break;
            }
            if (response.inventory != null) inventorySnapshot = response.inventory;
            DLWOnlineCharacterRecord destination = new DLWOnlineCharacterRecord {
                characterId = selectedCharacter != null ? selectedCharacter.characterId : string.Empty,
                nickname = selectedCharacter != null ? selectedCharacter.nickname : string.Empty,
                sceneName = response.destination.sceneName, locationId = response.destination.locationId,
                x = response.destination.x, y = response.destination.y, facing = response.destination.facing,
                activityState = "active", busyReason = string.Empty };
            RestoreAfterEchoTransit(capsule, capsuleRect, capsuleGroup, originalScale, originalAlpha);
            if (!DLWCharacterControlTransfer.Begin(destination, out string error, true))
            {
                SetStatus(string.IsNullOrWhiteSpace(error) ? "НЕ УДАЛОСЬ ЗАВЕРШИТЬ ПЕРЕХОД" : error, Red);
            }
        }

        private static void RestoreAfterEchoTransit(DLWPlayerCapsuleController capsule,
            RectTransform capsuleRect, CanvasGroup capsuleGroup, Vector3 scale, float alpha)
        {
            if (capsuleRect != null) capsuleRect.localScale = scale;
            if (capsuleGroup != null) capsuleGroup.alpha = alpha;
            capsule?.HoldPosition();
            capsule?.SetMovementLocked(false);
        }

        private static float ResolveEchoPortalDiameter()
        {
            DLWPlayerShipDefinition ship = DLWPlayerShipHangarService.ActiveShipDefinition;
            Vector2 objectSize = ship != null ? ship.WorldSize : new Vector2(64f, 100f);
            DLWPlayerCapsuleController capsule = FindAnyObjectByType<DLWPlayerCapsuleController>();
            RectTransform capsuleRect = capsule != null ? capsule.GetComponent<RectTransform>() : null;
            if (ship == null && capsuleRect != null)
            {
                Vector2 rectSize = capsuleRect.rect.size;
                if (rectSize.x > 1f && rectSize.y > 1f) objectSize = rectSize;
            }
            return Mathf.Clamp(Mathf.Max(objectSize.x, objectSize.y) * 1.24f, 110f, 420f);
        }

        private void CreateEquipmentSlot(RectTransform parent, CharacterEquipmentSlot[] equipment,
            string slotId, string label, Vector2 min, Vector2 max)
        {
            CharacterEquipmentSlot slot = Array.Find(equipment,
                value => value != null && string.Equals(value.slotId, slotId, StringComparison.Ordinal));
            CharacterInventoryItem item = slot != null ? slot.item : null;
            if (item != null && string.IsNullOrEmpty(item.instanceId)) item = null;
            Button button = CreateButton(parent, "Equipment_" + slotId,
                item == null ? label + "\n—" : label + "\n" + ItemLabel(item),
                item == null ? new Color(.025f, .055f, .07f, .98f) : new Color(.12f, .08f, .035f, 1f),
                item == null ? Muted : RarityColor(item.rarity), sector34Style ? 14f : 12f);
            SetAnchors(button.image.rectTransform, min, max);
            SquareInventoryCell(button);
            var itemLabel = button.GetComponentInChildren<TMP_Text>();
            itemLabel.text = "";
            itemLabel.enableAutoSizing = false;
            itemLabel.fontSize = itemLabel.fontSizeMin = itemLabel.fontSizeMax = sector34Style ? 14f : 12f;
            {
                string type = slotId.Contains("ear") ? "earring" : slotId.Contains("wrist") ? "bracelet" :
                    slotId.Contains("ring") ? "ring" : slotId.Contains("artifact") ? "artifact" : slotId;
                var icon = DLWPhoneHudStyle.Icon(button.image.rectTransform, "equip-" + type,
                    item != null ? Ivory : Cyan, 30f, 0f, "ItemIcon");
                var sprite = item == null || string.IsNullOrEmpty(item.iconResourcePath) ? null : global::DownloadedResources.Load<Sprite>(item.iconResourcePath);
                if (sprite != null) icon.sprite = sprite;
                SetAnchors(icon.rectTransform, new Vector2(.12f,.12f), new Vector2(.88f,.88f));
            }
            button.interactable = item != null;
            if (item != null)
            {
                CharacterInventoryItem captured = item;
                button.onClick.AddListener(() => ShowItemDetails(captured));
            }
        }

        private static void SquareInventoryCell(Button button)
        {
            RectTransform rect = button.image.rectTransform;
            var bounds = new GameObject(button.name + "Bounds", typeof(RectTransform)).GetComponent<RectTransform>();
            bounds.SetParent(rect.parent, false);
            SetAnchors(bounds, rect.anchorMin, rect.anchorMax);
            rect.SetParent(bounds, false);
            var aspect = button.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent; aspect.aspectRatio = 1f;
            DLWPhoneHudStyle.ApplyGlass(button.image);
            button.image.color = Color.white;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.disabledColor = new Color(.82f,.88f,.92f,1f);
            colors.highlightedColor = new Color(.8f,.94f,1f,1f);
            colors.pressedColor = new Color(.55f,.78f,.9f,1f);
            button.colors = colors;
        }

        private static Material equipmentHologramMaterial;
        private void BuildBodySilhouette(RectTransform parent)
        {
            string portraitId = selectedCharacter != null ? selectedCharacter.portraitId : "";
            bool female = portraitId != null && portraitId.StartsWith("female_", StringComparison.OrdinalIgnoreCase);
            if (selectedCharacter != null && selectedCharacter.kind == "player")
            {
                var local = GameCharacterProfileStore.Current;
                if (local != null)
                    female = local.Gender == PlayerGender.Female ||
                        (local.Gender != PlayerGender.Male && local.PortraitId != null && local.PortraitId.StartsWith("female_", StringComparison.OrdinalIgnoreCase));
            }
            var sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Equipment/equipment_silhouette_" + (female ? "female" : "male") + "_v1");
            if (sprite != null)
            {
                var silhouetteImage = CreateImage(parent, "EquipmentSilhouette", new Color(1f,1f,1f,.6f));
                silhouetteImage.sprite = sprite; silhouetteImage.preserveAspect = true;
                if (equipmentHologramMaterial == null)
                {
                    var shader = global::DownloadedResources.Load<Shader>("DynastyLegacy/UI/Equipment/EquipmentHologram");
                    if (shader != null) equipmentHologramMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                }
                if (equipmentHologramMaterial != null) silhouetteImage.material = equipmentHologramMaterial;
                SetAnchors(silhouetteImage.rectTransform, new Vector2(.17f,.04f), new Vector2(.83f,.90f));
                return;
            }
            Color silhouette = new Color(.12f, .28f, .34f, .7f);
            CreateSilhouettePart(parent, "Head", new Vector2(.43f, .70f), new Vector2(.57f, .82f), silhouette, 60f);
            CreateSilhouettePart(parent, "Torso", new Vector2(.39f, .36f), new Vector2(.61f, .70f), silhouette, 34f);
            CreateSilhouettePart(parent, "ArmLeft", new Vector2(.31f, .38f), new Vector2(.39f, .66f), silhouette, 28f);
            CreateSilhouettePart(parent, "ArmRight", new Vector2(.61f, .38f), new Vector2(.69f, .66f), silhouette, 28f);
            CreateSilhouettePart(parent, "LegLeft", new Vector2(.41f, .17f), new Vector2(.49f, .38f), silhouette, 24f);
            CreateSilhouettePart(parent, "LegRight", new Vector2(.51f, .17f), new Vector2(.59f, .38f), silhouette, 24f);
        }

        private static void CreateSilhouettePart(Transform parent, string name, Vector2 min,
            Vector2 max, Color color, float radius)
        {
            Image part = CreateImage(parent, name, color);
            SetAnchors(part.rectTransform, min, max);
            DLWPhoneHudStyle.Round(part, radius, new Color(.2f, .6f, .7f, .45f));
        }

        private static string ItemLabel(CharacterInventoryItem item)
        {
            string title = item.itemId switch
            {
                "slums-logistics-parcel" => GameLocalization.Text("dlw.slums.logistics.parcel.title"),
                "sem-delivery-container" => GameLocalization.Text("dlw.slums.work.container.title"),
                DLWPersonalItemPresentation.SpyManifestItemId => GameLocalization.Text("dlw.spy.manifest.title"),
                DLWPersonalItemPresentation.SpyPassItemId => GameLocalization.Text("dlw.spy.pass.title"),
                _ => string.IsNullOrWhiteSpace(item.title) ? item.itemId : item.title
            };
            return title + (item.quantity > 1 ? " ×" + item.quantity : string.Empty);
        }

        private static string ItemDetails(CharacterInventoryItem item)
        {
            string description = DLWPersonalItemPresentation.Description(item.itemId);
            return !string.IsNullOrEmpty(description) ? description : ItemLabel(item).ToUpperInvariant() + " · " +
                (string.IsNullOrWhiteSpace(item.category) ? "ЛИЧНЫЙ ПРЕДМЕТ" : item.category.ToUpperInvariant());
        }

        private static Color RarityColor(string rarity)
        {
            return rarity switch
            {
                "legendary" => Gold,
                "epic" => new Color(.72f, .45f, 1f, 1f),
                "rare" => new Color(.35f, .65f, 1f, 1f),
                "uncommon" => Green,
                _ => Ivory,
            };
        }

        private void RenderLoadingCards()
        {
            string[] types = { WorkTypeLabel("delivery"), WorkTypeLabel("mining"), WorkTypeLabel("patrol") };
            for (int i = 0; i < types.Length; i++)
            {
                float left = 0.018f + i * 0.329f;
                Image card = CreatePanel(qualificationsRoot, "Loading_" + i,
                    new Color(0.02f, 0.06f, 0.072f, 1f), Muted, 1f);
                SetAnchors(card.rectTransform, new Vector2(left, 0.045f),
                    new Vector2(left + 0.305f, 0.955f));
                TMP_Text text = CreateText(card.rectTransform, "Text", types[i] +
                    "\n\n"+DossierUi("Синхронизация…","Synchronizing…","Eşitleniyor…","Synchronisierung…"), 17f, FontStyles.Bold,
                    TextAlignmentOptions.Center, Muted);
                Stretch(text.rectTransform, new Vector2(15f, 15f), new Vector2(-15f, -15f));
                if(sector34Style){StyleDossierSurface(card);StyleDossierText(text,32,Sector34Text);}
            }
        }

        private void RenderQualifications(QualificationSummary summary)
        {
            Clear(qualificationsRoot);
            WorkQualification[] values = summary.qualifications ?? Array.Empty<WorkQualification>();
            for (int i = 0; i < 3; i++)
            {
                string type = i == 0 ? "delivery" : i == 1 ? "mining" : "patrol";
                WorkQualification value = Array.Find(values, item => item != null && item.workType == type) ??
                    new WorkQualification { workType = type, title = "БЕЗ КВАЛИФИКАЦИИ",
                        maximumLevel = 5, requiredCycles = 100, tiers = Array.Empty<QualificationTier>(),
                        bonuses = new QualificationBonuses() };
                RenderQualificationCard(value, i);
            }
            int earnedRanks = 0;
            for (int i = 0; i < values.Length; i++) earnedRanks += Math.Max(0, values[i]?.level ?? 0);
            serviceSummary.text = DossierUi("Получено ступеней: ","Ranks earned: ","Kazanılan kademeler: ","Erreichte Stufen: ") +
                earnedRanks + "/15 · " + DossierUi("Лучший опыт: ","Best experience: ","En yüksek deneyim: ","Beste Erfahrung: ") + Math.Max(0, summary.bestProgress) + " " + DossierUi("циклов","cycles","döngü","Zyklen");
        }

        private void RenderQualificationCard(WorkQualification value, int index)
        {
            float left = 0.018f + index * 0.329f;
            Color accent = value.level > 0 ? Green : Cyan;
            Image card = CreatePanel(qualificationsRoot, "Qualification_" + value.workType,
                new Color(0.02f, 0.06f, 0.072f, 1f), accent, 1f);
            SetAnchors(card.rectTransform, new Vector2(left, 0.045f),
                new Vector2(left + 0.305f, 0.955f));
            TMP_Text type = CreateText(card.rectTransform, "Type", WorkTypeLabel(value.workType), 20f,
                FontStyles.Bold, TextAlignmentOptions.Center, accent);
            SetAnchors(type.rectTransform, new Vector2(0.05f, 0.87f), new Vector2(0.95f, 0.97f));
            TMP_Text rank = CreateText(card.rectTransform, "Rank",
                DossierUi("Разряд ","Rank ","Kademe ","Stufe ") + Roman(value.level) + " · " +
                QualificationDisplayTitle(value.title),
                14f, FontStyles.Bold, TextAlignmentOptions.Center, value.level > 0 ? Gold : Muted);
            SetAnchors(rank.rectTransform, new Vector2(0.05f, 0.76f), new Vector2(0.95f, 0.87f));

            Image track = CreateImage(card.rectTransform, "ProgressTrack",
                new Color(0.05f, 0.08f, 0.09f, 1f));
            SetAnchors(track.rectTransform, new Vector2(0.07f, 0.69f), new Vector2(0.93f, 0.735f));
            Image fill = CreateImage(track.rectTransform, "ProgressFill", value.level >= value.maximumLevel ? Green : Gold);
            float ratio = value.level >= value.maximumLevel ? 1f : Mathf.Clamp01(
                value.completedCycles / (float)Mathf.Max(1, value.requiredCycles));
            SetAnchors(fill.rectTransform, Vector2.zero, new Vector2(ratio, 1f));

            TMP_Text progress = CreateText(card.rectTransform, "Progress",
                value.level >= value.maximumLevel ? DossierUi("Высший разряд · ","Highest rank · ","En yüksek kademe · ","Höchste Stufe · ") + value.completedCycles + " " + DossierUi("циклов","cycles","döngü","Zyklen") :
                DossierUi("Опыт: ","Experience: ","Deneyim: ","Erfahrung: ") + value.completedCycles + "/" + value.requiredCycles + " " + DossierUi("циклов","cycles","döngü","Zyklen"),
                12.5f, FontStyles.Bold, TextAlignmentOptions.Center, Ivory);
            SetAnchors(progress.rectTransform, new Vector2(0.05f, 0.625f), new Vector2(0.95f, 0.69f));

            TMP_Text roadmap = CreateText(card.rectTransform, "Roadmap", QualificationRoadmap(value),
                11.5f, FontStyles.Bold, TextAlignmentOptions.TopLeft, Ivory);
            SetAnchors(roadmap.rectTransform, new Vector2(0.065f, 0.25f), new Vector2(0.935f, 0.61f));
            TMP_Text bonuses = CreateText(card.rectTransform, "Bonuses", QualificationBonusesText(value),
                11.5f, FontStyles.Bold, TextAlignmentOptions.TopLeft, Gold);
            SetAnchors(bonuses.rectTransform, new Vector2(0.065f, 0.065f), new Vector2(0.935f, 0.23f));
            if(sector34Style)
            {
                StyleDossierSurface(card);StyleDossierText(type,34,Sector34Text);
                StyleDossierText(rank,28,value.level>0?Sector34Copper:Muted);
                SetAnchors(rank.rectTransform,new Vector2(.05f,.74f),new Vector2(.95f,.87f));
                SetAnchors(track.rectTransform,new Vector2(.07f,.685f),new Vector2(.93f,.72f));
                StyleDossierText(progress,26,Sector34Text);
                SetAnchors(progress.rectTransform,new Vector2(.05f,.59f),new Vector2(.95f,.68f));
                StyleDossierText(roadmap,28,Sector34Text);
                SetAnchors(roadmap.rectTransform,new Vector2(.065f,.25f),new Vector2(.935f,.57f));
                EnableDossierScrolling(roadmap);
                StyleDossierText(bonuses,26,Sector34Copper);
                SetAnchors(bonuses.rectTransform,new Vector2(.065f,.035f),new Vector2(.935f,.23f));
                EnableDossierScrolling(bonuses);
            }
        }

        private void RenderError(string error)
        {
            if (UseSlumsInventory && RenderSlumsInventory(inventorySnapshot ?? EmptyInventory()))
            {
                SlumsText(slumsArt,"NetworkState",GameLocalization.Text("dlw.inventory.transfer_failed"),220,829,1100,30,20);
                return;
            }
            RectTransform target = activeTab == 1 ? inventoryRoot : activeTab == 2 ? abilitiesRoot : activeTab == 3 ? aptitudesRoot : qualificationsRoot;
            Clear(target);
            Image panel = CreatePanel(target, "Error", new Color(0.09f, 0.025f, 0.02f, 1f),
                Red, 1f);
            SetAnchors(panel.rectTransform, new Vector2(0.12f, 0.2f), new Vector2(0.88f, 0.8f));
            TMP_Text text = CreateText(panel.rectTransform, "Text",
                DossierUi("Досье временно недоступно","Dossier temporarily unavailable","Dosya geçici olarak kullanılamıyor","Akte vorübergehend nicht verfügbar")+"\n\n" + ErrorMessage(error), 18f,
                FontStyles.Bold, TextAlignmentOptions.Center, Ivory);
            Stretch(text.rectTransform, new Vector2(20f, 20f), new Vector2(-20f, -20f));
            if(sector34Style){StyleDossierSurface(panel);StyleDossierText(text,34,Sector34Text);}
            SetStatus(ErrorMessage(error), Red);
        }

        private static string QualificationRoadmap(WorkQualification value)
        {
            StringBuilder result = new StringBuilder(DossierUi("Ступени разрядов:","Rank progression:","Kademe ilerleyişi:","Stufenaufstieg:"));
            QualificationTier[] tiers = value.tiers ?? Array.Empty<QualificationTier>();
            for (int i = 0; i < tiers.Length; i++)
            {
                QualificationTier tier = tiers[i];
                if (tier == null) continue;
                string color = tier.obtained ? "#45C77A" : tier.next ? "#F2A92E" : "#78909A";
                string marker = tier.obtained ? DossierUi("Получен","Earned","Kazanıldı","Erworben") : tier.next ? "→" : "·";
                result.Append("\n<color=").Append(color).Append(">").Append(marker).Append(' ')
                    .Append(Roman(tier.level)).Append(" · ").Append(QualificationDisplayTitle(tier.title))
                    .Append(" · ").Append(tier.requiredCycles).Append("</color>");
            }
            if (tiers.Length == 0) result.Append("\n").Append(DossierUi("Данные не получены","Data unavailable","Veri alınamadı","Keine Daten erhalten"));
            return result.ToString();
        }

        private static string QualificationBonusesText(WorkQualification value)
        {
            QualificationBonuses bonus = value.bonuses ?? new QualificationBonuses();
            string profession = value.workType == "delivery" ? "+" + bonus.cargoBonusPercent + "% К ГРУЗУ" :
                value.workType == "mining" ? "+" + bonus.miningYieldBonusPercent + "% К ДОБЫЧЕ" :
                "+" + bonus.patrolHealthBonusPercent + "% К HP КОРАБЛЯ";
            return "ДЕЙСТВУЮЩИЕ БОНУСЫ:\n+" + bonus.incomeBonusPercent + "% К ДОХОДУ\n" + profession +
                (value.canPromote ? "\n<color=#45C77A>ДОСТУПНА АТТЕСТАЦИЯ В БЮРО ТРУДА</color>" : string.Empty);
        }

        private static string WorkTypeLabel(string workType)
        {
            return workType == "delivery" ? DossierUi("Доставка","Delivery","Teslimat","Lieferung") : workType == "mining" ? DossierUi("Добыча","Mining","Madencilik","Abbau") : DossierUi("Патруль","Patrol","Devriye","Patrouille");
        }

        // Exact canonical titles from imperial-residency.js; authored future titles are preserved.
        private static string QualificationDisplayTitle(string source)
        {
            if(string.IsNullOrWhiteSpace(source))source="БЕЗ КВАЛИФИКАЦИИ";
            return source switch
            {
                "БЕЗ КВАЛИФИКАЦИИ"=>DossierUi("Без квалификации","Unqualified","Yeterlilik yok","Ohne Qualifikation"),
                "ИМПЕРСКИЙ КУРЬЕР"=>DossierUi(source,"Imperial courier","İmparatorluk kuryesi","Imperialer Kurier"),
                "ЛИНЕЙНЫЙ ПЕРЕВОЗЧИК"=>DossierUi(source,"Line carrier","Hat taşımacısı","Linientransporteur"),
                "МАГИСТРАЛЬНЫЙ ЛОГИСТ"=>DossierUi(source,"Trunk-route logistician","Ana hat lojistikçisi","Fernroutenlogistiker"),
                "СТАРШИЙ СНАБЖЕНЕЦ"=>DossierUi(source,"Senior supplier","Kıdemli tedarikçi","Leitender Versorger"),
                "МАСТЕР ИМПЕРСКИХ ПУТЕЙ"=>DossierUi(source,"Master of imperial routes","İmparatorluk yolları ustası","Meister der imperialen Routen"),
                "АТТЕСТОВАННЫЙ ДОБЫТЧИК"=>DossierUi(source,"Certified miner","Belgeli madenci","Zertifizierter Bergarbeiter"),
                "ПРОМЫСЛОВЫЙ ОПЕРАТОР"=>DossierUi(source,"Extraction operator","Çıkarma operatörü","Förderoperator"),
                "РЕСУРСНЫЙ ИНЖЕНЕР"=>DossierUi(source,"Resource engineer","Kaynak mühendisi","Ressourceningenieur"),
                "СТАРШИЙ МАСТЕР НЕДР"=>DossierUi(source,"Senior mining master","Kıdemli maden ustası","Leitender Bergbaumeister"),
                "ХРАНИТЕЛЬ ИМПЕРСКИХ НЕДР"=>DossierUi(source,"Keeper of imperial mineral wealth","İmparatorluk madenlerinin koruyucusu","Hüter der imperialen Bodenschätze"),
                "ДОЗОРНЫЙ АРГУСА"=>DossierUi(source,"Argus lookout","Argus gözcüsü","Argus-Späher"),
                "СТРАЖ РУБЕЖА"=>DossierUi(source,"Frontier guard","Sınır muhafızı","Grenzwächter"),
                "СТАРШИЙ СТРАЖ"=>DossierUi(source,"Senior guard","Kıdemli muhafız","Leitender Wächter"),
                "ЦЕНТУРИОН ДОЗОРА"=>DossierUi(source,"Patrol centurion","Devriye yüzbaşısı","Patrouillenzenturio"),
                "ПРЕФЕКТ АРГУСА"=>DossierUi(source,"Prefect of Argus","Argus prefekti","Präfekt von Argus"),
                _=>source
            };
        }

        private static string DossierUi(string ru,string en,string tr,string de)
        {
            return (AppSettings.I!=null?AppSettings.I.Language:GameLanguage.Russian) switch
            {GameLanguage.English=>en,GameLanguage.Turkish=>tr,GameLanguage.German=>de,_=>ru};
        }

        private static string InventorySlotCaption(string slotId)
        {
            return slotId switch
            {
                "head" => DossierUi("Голова", "Head", "Baş", "Kopf"),
                "left_ear" => DossierUi("Серьга Л", "Left earring", "Sol küpe", "Linker Ohrring"),
                "right_ear" => DossierUi("Серьга П", "Right earring", "Sağ küpe", "Rechter Ohrring"),
                "neck" => DossierUi("Шея", "Neck", "Boyun", "Hals"),
                "body" => DossierUi("Корпус", "Body", "Gövde", "Körper"),
                "left_wrist" => DossierUi("Браслет Л", "Left bracelet", "Sol bileklik", "Linkes Armband"),
                "right_wrist" => DossierUi("Браслет П", "Right bracelet", "Sağ bileklik", "Rechtes Armband"),
                "left_ring" => DossierUi("Кольцо Л", "Left ring", "Sol yüzük", "Linker Ring"),
                "right_ring" => DossierUi("Кольцо П", "Right ring", "Sağ yüzük", "Rechter Ring"),
                "belt" => DossierUi("Пояс", "Belt", "Kemer", "Gürtel"),
                "artifact_left" => DossierUi("Артефакт I", "Artifact I", "Artefakt I", "Artefakt I"),
                "artifact_right" => DossierUi("Артефакт II", "Artifact II", "Artefakt II", "Artefakt II"),
                _ => slotId
            };
        }

        private static string Roman(int level)
        {
            return level switch { 1 => "I", 2 => "II", 3 => "III", 4 => "IV", 5 => "V", _ => "—" };
        }

        private static string ErrorMessage(string error)
        {
            return error switch
            {
                "invalid-session" => DossierUi("Сессия завершена · войдите снова","Session expired · sign in again","Oturum sona erdi · tekrar giriş yapın","Sitzung abgelaufen · erneut anmelden"),
                "character-not-owned" => DossierUi("Персонаж больше не принадлежит роду","Character no longer belongs to this lineage","Karakter artık bu soya ait değil","Der Charakter gehört nicht mehr zu dieser Linie"),
                "invalid-character-id" => DossierUi("Неверный код персонажа","Invalid character ID","Geçersiz karakter kimliği","Ungültige Charakter-ID"),
                "active-world-presence-required" => DossierUi("Нет связи с текущей точкой мира","Current world position is unavailable","Geçerli dünya konumuna erişilemiyor","Die aktuelle Weltposition ist nicht verfügbar"),
                "echo-return-source-changed" => DossierUi("Объект сместился во время открытия","The object moved while opening","Nesne açılış sırasında yer değiştirdi","Das Objekt hat sich beim Öffnen bewegt"),
                "echo-return-still-charging" => DossierUi("Коридор ещё формируется","The corridor is still forming","Koridor hâlâ oluşuyor","Der Korridor bildet sich noch"),
                "echo-return-not-active" => DossierUi("Переход уже закрыт","The passage is already closed","Geçit zaten kapalı","Der Übergang ist bereits geschlossen"),
                "character-inventory-revision-conflict" => DossierUi("Инвентарь изменился · обновите его","Inventory changed · refresh it","Envanter değişti · yenileyin","Inventar geändert · bitte aktualisieren"),
                "echo-path-capsule-required" => DossierUi("Для этого пути нужна капсула","This route requires a capsule","Bu rota için kapsül gerekli","Für diese Route wird eine Kapsel benötigt"),
                _ => DossierUi("Сервис характеристик временно недоступен","Character service is temporarily unavailable","Karakter hizmeti geçici olarak kullanılamıyor","Der Charakterdienst ist vorübergehend nicht verfügbar"),
            };
        }

        private void SetStatus(string value, Color color)
        {
            if (status == null) return;
            if (activeTab == 2 || activeTab == 1)
            {
                status.gameObject.SetActive(color == Red);
                SetAnchors(status.rectTransform, new Vector2(.045f,.005f), new Vector2(.955f,.055f));
            }
            status.text = DossierStatusText(value);
            status.color = color;
        }

        private static string DossierStatusText(string value)
        {
            if(value==null)return "";
            string translated=value switch
            {
                "ВВЕДИТЕ ИМЯ ПРОХОДА"=>DossierUi("Введите имя прохода","Enter a passage name","Geçit adını girin","Namen des Übergangs eingeben"),
                "ПЕРЕКЛЮЧИТЕСЬ НА ЭТОГО ПЕРСОНАЖА"=>DossierUi("Переключитесь на этого персонажа","Switch to this character","Bu karaktere geçin","Zu diesem Charakter wechseln"),
                "ИМЯ ПРОХОДА СОХРАНЕНО"=>DossierUi("Имя прохода сохранено","Passage name saved","Geçit adı kaydedildi","Name des Übergangs gespeichert"),
                "ИНВЕНТАРЬ ИЗМЕНИЛСЯ · ОБНОВИТЕ ДАННЫЕ"=>DossierUi("Инвентарь изменился · обновите данные","Inventory changed · refresh data","Envanter değişti · verileri yenileyin","Inventar geändert · Daten aktualisieren"),
                "НЕ УДАЛОСЬ СОХРАНИТЬ ИМЯ ПРОХОДА"=>DossierUi("Не удалось сохранить имя прохода","Could not save passage name","Geçit adı kaydedilemedi","Name des Übergangs konnte nicht gespeichert werden"),
                "СКАНЕР НЕДОСТУПЕН · ПРОВЕРЬТЕ ПРЕДМЕТ И ДОПУСК"=>DossierUi("Сканер недоступен · проверьте предмет и допуск","Scanner unavailable · check the item and permit","Tarayıcı kullanılamıyor · eşyayı ve izni kontrol edin","Scanner nicht verfügbar · Gegenstand und Freigabe prüfen"),
                "НЕ УДАЛОСЬ СВЯЗАТЬСЯ С ГЕОСКАНЕРОМ"=>DossierUi("Не удалось связаться с геосканером","Could not connect to the geoscanner","Jeotarayıcıya bağlanılamadı","Keine Verbindung zum Geoscanner"),
                "НЕ УДАЛОСЬ ПРОВЕРИТЬ СКАНЕР · ОБНОВИТЕ ДАННЫЕ"=>DossierUi("Не удалось проверить сканер · обновите данные","Could not verify scanner · refresh data","Tarayıcı doğrulanamadı · verileri yenileyin","Scanner konnte nicht geprüft werden · Daten aktualisieren"),
                "НЕ УДАЛОСЬ НАЧАТЬ ЗАПИСЬ ЭХО-ЯКОРЯ"=>DossierUi("Не удалось начать запись Эхо-якоря","Could not start recording the Echo anchor","Yankı çapasının kaydı başlatılamadı","Aufzeichnung des Echo-Ankers konnte nicht gestartet werden"),
                "КООРДИНАТЫ ЗАПИСАНЫ · ЭХО-ЯКОРЬ ЗАГРУЖЕН"=>DossierUi("Координаты записаны · Эхо-якорь загружен","Coordinates recorded · Echo anchor loaded","Koordinatlar kaydedildi · Yankı çapası yüklendi","Koordinaten gespeichert · Echo-Anker geladen"),
                "ЗАПИСЬ ЭХО-ЯКОРЯ ПРЕРВАНА"=>DossierUi("Запись Эхо-якоря прервана","Echo anchor recording interrupted","Yankı çapası kaydı kesildi","Echo-Anker-Aufzeichnung unterbrochen"),
                "ПЕРЕНЕСИТЕ ЯКОРЬ В СВОБОДНЫЙ СЛОТ СФЕРЫ"=>DossierUi("Перенесите якорь в свободный слот сферы","Drag the anchor to a free sphere slot","Çapayı kürenin boş yuvasına sürükleyin","Anker in einen freien Kugelplatz ziehen"),
                "ЭХО-ЯКОРЬ ЗАКРЕПЛЁН ЗА СФЕРОЙ"=>DossierUi("Эхо-якорь закреплён за сферой","Echo anchor bound to sphere","Yankı çapası küreye bağlandı","Echo-Anker mit Kugel verbunden"),
                "НЕ УДАЛОСЬ ЗАКРЕПИТЬ ЭХО-ЯКОРЬ"=>DossierUi("Не удалось закрепить Эхо-якорь","Could not bind Echo anchor","Yankı çapası bağlanamadı","Echo-Anker konnte nicht verbunden werden"),
                "НЕ УДАЛОСЬ ЗАВЕРШИТЬ ПЕРЕХОД"=>DossierUi("Не удалось завершить переход","Could not complete the passage","Geçiş tamamlanamadı","Übergang konnte nicht abgeschlossen werden"),
                "ПЕРЕХОД ПО ЭХУ ОТМЕНЁН"=>DossierUi("Переход по Эху отменён","Echo passage cancelled","Yankı geçişi iptal edildi","Echo-Übergang abgebrochen"),
                "ПЕРЕХОД ОТМЕНЁН · ЗАРЯД НЕ ИЗРАСХОДОВАН"=>DossierUi("Переход отменён · заряд не израсходован","Passage cancelled · charge preserved","Geçiş iptal edildi · şarj harcanmadı","Übergang abgebrochen · Ladung nicht verbraucht"),
                "ПЕРЕХОД ОСТАНОВЛЕН ЛОКАЛЬНО"=>DossierUi("Переход остановлен локально","Passage stopped locally","Geçiş yerel olarak durduruldu","Übergang lokal gestoppt"),
                _=>value
            };
            foreach(var prefix in new[]{"ПЕРЕХОД ПО ЭХУ НЕ ОТКРЫТ · ","ПЕРЕХОД ПО ЭХУ НЕ ЗАВЕРШЁН · "})
                if(value.StartsWith(prefix,StringComparison.Ordinal))
                    return DossierUi("Переход по Эху не выполнен · ","Echo passage failed · ","Yankı geçişi başarısız · ","Echo-Übergang fehlgeschlagen · ")+value.Substring(prefix.Length);
            return translated;
        }

        private static CharacteristicsResponse Parse(UnityWebRequest request)
        {
            if (request == null || BackendEndpoints.RequestFailed(request) || request.downloadHandler == null)
                return null;
            try { return JsonUtility.FromJson<CharacteristicsResponse>(request.downloadHandler.text); }
            catch (ArgumentException) { return null; }
        }

        private static void Clear(RectTransform root)
        {
            if (root == null) return;
            for (int i = root.childCount - 1; i >= 0; i--) Destroy(root.GetChild(i).gameObject);
        }

        private static RectTransform ResolveDossierRootCanvas(RectTransform source)
        {
            Canvas canvas = source != null ? source.GetComponentInParent<Canvas>() : null;
            return canvas != null && canvas.rootCanvas.transform is RectTransform root ? root : source;
        }

        private static void StyleDossierSurface(Image image)
        {
            if (image == null) return;
            image.transform.Find("GlassSurface")?.gameObject.SetActive(false);
            image.overrideSprite = null;
            image.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Sector34InformationV01/button");
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            foreach (Shadow shadow in image.GetComponents<Shadow>()) shadow.enabled = false;
        }

        private static void PrepareSector34Modal(Image shade, Image innerCard)
        {
            if (shade != null)
            {
                shade.overrideSprite = null;
                shade.sprite = null;
                shade.color = Sector34Background;
                shade.raycastTarget = true;
            }
            if (innerCard == null) return;
            SetAnchors(innerCard.rectTransform, Vector2.zero, Vector2.one);
            innerCard.enabled = false;
            foreach (Shadow shadow in innerCard.GetComponents<Shadow>()) shadow.enabled = false;
            foreach (Outline outline in innerCard.GetComponents<Outline>()) outline.enabled = false;
        }

        private static void StyleDossierInput(TMP_InputField input)
        {
            if (input == null) return;
            StyleDossierSurface(input.GetComponent<Image>());
            StyleDossierText(input.textComponent, 30f, Sector34Text);
            if (input.placeholder is TMP_Text placeholder)
                StyleDossierText(placeholder, 28f, new Color(.64f,.61f,.53f,1f));
        }

        private static void EnableDossierScrolling(TMP_Text body)
        {
            if (body == null || body.transform.parent is not RectTransform parent ||
                body.transform.parent.GetComponent<ScrollRect>() != null) return;
            body.enableAutoSizing = false;
            body.fontSize = body.fontSizeMax;
            Vector2 anchorMin = body.rectTransform.anchorMin;
            Vector2 anchorMax = body.rectTransform.anchorMax;
            int sibling = body.transform.GetSiblingIndex();
            Image viewport = CreateImage(parent, body.gameObject.name + "Viewport", Color.clear);
            viewport.transform.SetSiblingIndex(sibling);
            viewport.raycastTarget = true;
            SetAnchors(viewport.rectTransform, anchorMin, anchorMax);
            viewport.gameObject.AddComponent<RectMask2D>();
            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            body.transform.SetParent(viewport.rectTransform, false);
            body.rectTransform.anchorMin = new Vector2(0f,1f);
            body.rectTransform.anchorMax = new Vector2(1f,1f);
            body.rectTransform.pivot = new Vector2(.5f,1f);
            body.rectTransform.anchoredPosition = Vector2.zero;
            body.rectTransform.sizeDelta = Vector2.zero;
            body.overflowMode = TextOverflowModes.Overflow;
            ContentSizeFitter fitter = body.gameObject.GetComponent<ContentSizeFitter>() ??
                body.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport.rectTransform;
            scroll.content = body.rectTransform;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 42f;
            scroll.movementType = ScrollRect.MovementType.Clamped;
        }

        private static void StyleDossierText(TMP_Text text, float size, Color color)
        {
            if (text == null) return;
            DLWCharacterSelectionMenuSkin.ApplyFont(text);
            text.fontSize = text.fontSizeMax = size;
            text.fontSizeMin = Mathf.Max(22f, size - 7f);
            text.enableAutoSizing = true;
            text.color = color;
            text.raycastTarget = false;
        }

        private static void StyleDossierButton(Button button, float size)
        {
            if (button == null || button.image == null) return;
            StyleDossierSurface(button.image);
            button.image.raycastTarget = true;
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.gameObject.SetActive(true);
                StyleDossierText(label, size, Sector34Text);
                label.alignment = TextAlignmentOptions.Center;
                label.textWrappingMode = TextWrappingModes.Normal;
            }
        }

        private static void StyleDossierHeaderButton(Button button, float left, float right, float size,
            bool closeGlyph)
        {
            if (button == null) return;
            if (button.transform.parent is RectTransform bounds)
                SetAnchors(bounds, new Vector2(left,.87f), new Vector2(right,.97f));
            StyleDossierButton(button, size);
            Transform actionIcon = button.transform.Find("ActionIcon");
            if (actionIcon != null) actionIcon.gameObject.SetActive(false);
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (closeGlyph)
            {
                if (label != null) label.gameObject.SetActive(false);
                if (button.transform.Find("Sector34CloseGlyph") == null)
                {
                    DLWSector34CloseGlyph glyph = new GameObject("Sector34CloseGlyph", typeof(RectTransform),
                        typeof(CanvasRenderer), typeof(DLWSector34CloseGlyph)).GetComponent<DLWSector34CloseGlyph>();
                    glyph.transform.SetParent(button.transform, false);
                    glyph.rectTransform.anchorMin = glyph.rectTransform.anchorMax = new Vector2(.5f,.5f);
                    glyph.rectTransform.sizeDelta = new Vector2(44f,44f);
                    glyph.color = Sector34Copper;
                    glyph.raycastTarget = false;
                }
            }
        }

        private static void StyleDossierSelected(Button button, bool selected)
        {
            if (button == null || button.image == null) return;
            button.image.color = selected ? new Color(1f,.92f,.76f,1f) : Color.white;
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.color = selected ? Sector34Copper : Sector34Text;
        }

        private static Image CreatePanel(Transform parent, string name, Color fill, Color border,
            float width = 1.5f)
        {
            Image image = CreateImage(parent, name, fill);
            Outline outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = border;
            outline.effectDistance = new Vector2(width, -width);
            DLWPhoneHudStyle.LegacyPanel(image); return image;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            Image image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image))
                .GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Button CreateButton(Transform parent, string name, string label, Color fill,
            Color foreground, float fontSize)
        {
            Image image = CreatePanel(parent, name, fill, foreground);
            image.raycastTarget = true;
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            TMP_Text text = CreateText(image.rectTransform, "Label", label, fontSize,
                FontStyles.Bold, TextAlignmentOptions.Center, foreground);
            Stretch(text.rectTransform, new Vector2(8f, 4f), new Vector2(-8f, -4f));
            DLWPhoneHudStyle.LegacyButton(button); return button;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size,
            FontStyles style, TextAlignmentOptions alignment, Color color)
        {
            TMP_Text text = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            MainLobbyButtonStyle.ApplyFont(text);
            text.enableAutoSizing = true;
            text.fontSizeMin = 12f; text.fontSizeMax = Mathf.Max(28f, size);
            text.overflowMode = TextOverflowModes.Truncate;
            return text;
        }

        private static void Stretch(RectTransform rect, Vector2? minimum = null,
            Vector2? maximum = null)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = minimum ?? Vector2.zero;
            rect.offsetMax = maximum ?? Vector2.zero;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
    internal sealed class DLWCharacterSelectionButtonFit : MonoBehaviour
    {
        private RectTransform rect;
        private TMP_Text caption;
        private void Awake(){rect=(RectTransform)transform;caption=GetComponentInChildren<TMP_Text>(true);}
        private void LateUpdate()
        {
            if(rect==null||caption==null||rect.parent is not RectTransform card)return;
            float available=Mathf.Max(120f,card.rect.width*.80f);
            float width=Mathf.Min(available,Mathf.Max(180f,caption.GetPreferredValues(caption.text).x+96f));
            float height=Mathf.Max(48f,card.rect.height*.13f);
            Vector2 size=new Vector2(width,height);
            if((rect.sizeDelta-size).sqrMagnitude>.1f)rect.sizeDelta=size;
        }
    }

}
