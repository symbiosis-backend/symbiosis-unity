using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using MahjongGame.Networking;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    public sealed class CosmicPresenceService : MonoBehaviour
    {
        public const string CoreWorld = "symbiosis";
        public const string MahjongWorld = "mahjong_battle";
        public const string SymbiGridWorld = "symbigrid";
        public const string DynastyLegacyWorld = "dynasty_legacy";

        private const string SnapshotPath = "/cosmic/snapshot";
        private const string EventPath = "/cosmic/events";
        private const string StoragePrefix = "Symbiosis.CosmicPresence.v1.";
        private const float SaveIntervalSeconds = 30f;
        private const float SnapshotIntervalSeconds = 12f;
        private const float LevelDurationSeconds = 300f;

        public static CosmicPresenceService I { get; private set; }

        public event Action StateChanged;
        public event Action SnapshotChanged;

        private CosmicProfileState state;
        private string loadedProfileId = string.Empty;
        private bool appFocused = true;
        private bool snapshotRequestRunning;
        private bool eventSyncRunning;
        private float nextSaveAt;
        private float nextSnapshotAt;
        private float nextEventSyncAt;
        private readonly List<CosmicOnlineStar> onlineStars = new List<CosmicOnlineStar>();
        private readonly List<CosmicChronicleEntry> serverChronicles = new List<CosmicChronicleEntry>();
        private CosmicJourneyCollection journeys = new CosmicJourneyCollection();

        public string CurrentWorldKey => state != null ? NormalizeWorldKey(state.worldKey) : CoreWorld;
        public double TotalPresenceSeconds => state != null ? Math.Max(0d, state.totalPresenceSeconds) : 0d;
        public int StarLevel => 1 + Mathf.FloorToInt((float)(TotalPresenceSeconds / LevelDurationSeconds));
        public float StarCharge01 => Mathf.Repeat((float)TotalPresenceSeconds, LevelDurationSeconds) / LevelDurationSeconds;
        public IReadOnlyList<CosmicOnlineStar> OnlineStars => onlineStars;
        public CosmicPlanetJourney MahjongBattleJourney => journeys != null && journeys.mahjongBattle != null
            ? journeys.mahjongBattle
            : CosmicPlanetJourney.EmptyMahjong;
        public IReadOnlyList<CosmicChronicleEntry> Chronicles => serverChronicles.Count > 0
            ? serverChronicles
            : state != null && state.localChronicles != null
                ? state.localChronicles
                : Array.Empty<CosmicChronicleEntry>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            Ensure();
        }

        public static CosmicPresenceService Ensure()
        {
            if (I != null)
                return I;

            CosmicPresenceService existing = FindAnyObjectByType<CosmicPresenceService>(FindObjectsInactive.Include);
            if (existing != null)
            {
                I = existing;
                return existing;
            }

            GameObject host = new GameObject("CosmicPresenceService");
            PersistentObjectUtility.DontDestroyOnLoad(host);
            return host.AddComponent<CosmicPresenceService>();
        }

        private void Awake()
        {
            if (I != null && I != this)
            {
                Destroy(gameObject);
                return;
            }

            I = this;
            PersistentObjectUtility.DontDestroyOnLoad(gameObject);
            ResolveProfile(true);
        }

        private void Update()
        {
            ResolveProfile(false);
            if (state == null)
                return;

            bool isCosmicMain = string.Equals(
                SceneManager.GetActiveScene().name,
                "DynastyLegacy",
                StringComparison.Ordinal);
            if (appFocused && !Application.isBatchMode && !isCosmicMain)
            {
                double delta = Math.Min(1d, Math.Max(0d, Time.unscaledDeltaTime));
                state.totalPresenceSeconds += delta;
            }

            if (Time.unscaledTime >= nextSaveAt)
            {
                nextSaveAt = Time.unscaledTime + SaveIntervalSeconds;
                SaveState();
                StateChanged?.Invoke();
            }

            if (!snapshotRequestRunning &&
                Time.unscaledTime >= nextSnapshotAt &&
                string.Equals(SceneManager.GetActiveScene().name, "DynastyLegacy", StringComparison.Ordinal))
            {
                nextSnapshotAt = Time.unscaledTime + SnapshotIntervalSeconds;
                StartCoroutine(FetchSnapshot());
            }

            if (!eventSyncRunning && Time.unscaledTime >= nextEventSyncAt)
            {
                nextEventSyncAt = Time.unscaledTime + 15f;
                StartCoroutine(SyncPendingChronicleEvents());
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            appFocused = hasFocus;
            if (!hasFocus)
                SaveState(true);
        }

        private void OnApplicationPause(bool paused)
        {
            appFocused = !paused;
            if (paused)
                SaveState(true);
        }

        private void OnDestroy()
        {
            if (I == this)
            {
                SaveState(true);
                I = null;
            }
        }

        public void RecordArrival(string worldKey)
        {
            ResolveProfile(false);
            if (state == null)
                return;

            string normalizedWorld = NormalizeWorldKey(worldKey);
            state.worldKey = normalizedWorld;
            bool firstVisit = !state.visitedWorlds.Contains(normalizedWorld);
            if (firstVisit)
            {
                state.visitedWorlds.Add(normalizedWorld);
                CosmicChronicleEntry entry = new CosmicChronicleEntry
                {
                    worldKey = normalizedWorld,
                    eventKey = "first_arrival",
                    title = BuildFirstArrivalTitle(normalizedWorld),
                    body = BuildPlayerDisplayName() + " впервые вошёл в пространство планеты.",
                    nickname = BuildPlayerDisplayName(),
                    dynastyName = ResolveDynastyName(),
                    occurredAt = DateTime.UtcNow.ToString("O"),
                    serverSynced = false
                };
                state.localChronicles.Insert(0, entry);
                nextEventSyncAt = 0f;
            }

            SaveState();
            StateChanged?.Invoke();
        }

        public void RecordChronicleEvent(string worldKey, string eventKey, string title, string body)
        {
            ResolveProfile(false);
            if (state == null || string.IsNullOrWhiteSpace(eventKey))
                return;

            string normalizedWorld = NormalizeWorldKey(worldKey);
            state.worldKey = normalizedWorld;
            state.localChronicles.Insert(0, new CosmicChronicleEntry
            {
                worldKey = normalizedWorld,
                eventKey = eventKey.Trim(),
                title = string.IsNullOrWhiteSpace(title) ? "ХРОНИКА ДИНАСТИИ" : title.Trim(),
                body = string.IsNullOrWhiteSpace(body) ? "Решение сохранено в памяти мира." : body.Trim(),
                nickname = BuildPlayerDisplayName(),
                dynastyName = ResolveDynastyName(),
                occurredAt = DateTime.UtcNow.ToString("O"),
                serverSynced = false
            });

            if (state.localChronicles.Count > 64)
                state.localChronicles.RemoveRange(64, state.localChronicles.Count - 64);

            nextEventSyncAt = 0f;
            SaveState();
            StateChanged?.Invoke();
        }

        public bool HasVisited(string worldKey)
        {
            return state != null && state.visitedWorlds.Contains(NormalizeWorldKey(worldKey));
        }

        public void RefreshSnapshotNow()
        {
            nextSnapshotAt = 0f;
        }

        public void ApplyServerState(string worldKey, double activeSeconds, int starLevel)
        {
            ResolveProfile(false);
            if (state == null || starLevel < 1 || activeSeconds < 0d)
                return;
            state.worldKey = NormalizeWorldKey(worldKey);
            state.totalPresenceSeconds = activeSeconds;
            SaveState();
            StateChanged?.Invoke();
        }

        private void ResolveProfile(bool force)
        {
            PlayerProfile profile = ProfileService.I != null ? ProfileService.I.Current : null;
            string profileId = profile != null && !string.IsNullOrWhiteSpace(profile.Id)
                ? profile.Id.Trim()
                : "device";

            if (!force && string.Equals(profileId, loadedProfileId, StringComparison.Ordinal))
                return;

            SaveState(true);
            loadedProfileId = profileId;
            string json = PlayerPrefs.GetString(StoragePrefix + loadedProfileId, string.Empty);
            state = string.IsNullOrWhiteSpace(json) ? null : JsonUtility.FromJson<CosmicProfileState>(json);
            if (state == null)
                state = new CosmicProfileState();
            state.EnsureValid();
            StateChanged?.Invoke();
            nextSnapshotAt = 0f;
        }

        private void SaveState(bool flushToDisk = false)
        {
            if (state == null || string.IsNullOrWhiteSpace(loadedProfileId))
                return;

            state.EnsureValid();
            PlayerPrefs.SetString(StoragePrefix + loadedProfileId, JsonUtility.ToJson(state));
            if (flushToDisk)
                PlayerPrefs.Save();
        }

        private IEnumerator FetchSnapshot()
        {
            string token = ProfileService.I != null ? ProfileService.I.CurrentSessionToken : string.Empty;
            if (string.IsNullOrWhiteSpace(token))
                yield break;

            snapshotRequestRunning = true;
            string path = SnapshotPath + "?limit=24";
            using UnityWebRequest request = UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path));
            request.SetRequestHeader("Authorization", "Bearer " + token);
            BackendEndpoints.ApplyClientVersionHeaders(request);
            request.timeout = 8;
            yield return request.SendWebRequest();

            if (!BackendEndpoints.RequestFailed(request))
            {
                CosmicSnapshotResponse response = JsonUtility.FromJson<CosmicSnapshotResponse>(request.downloadHandler.text);
                if (response != null && response.success)
                {
                    onlineStars.Clear();
                    if (response.players != null)
                        onlineStars.AddRange(response.players);
                    serverChronicles.Clear();
                    if (response.chronicles != null)
                        serverChronicles.AddRange(response.chronicles);
                    journeys = response.journeys ?? new CosmicJourneyCollection();
                    SnapshotChanged?.Invoke();
                }
            }

            snapshotRequestRunning = false;
        }

        private IEnumerator SyncPendingChronicleEvents()
        {
            if (state == null || state.localChronicles == null)
                yield break;

            string token = ProfileService.I != null ? ProfileService.I.CurrentSessionToken : string.Empty;
            if (string.IsNullOrWhiteSpace(token))
                yield break;

            eventSyncRunning = true;
            string syncingProfileId = loadedProfileId;
            for (int i = 0; i < state.localChronicles.Count; i++)
            {
                CosmicChronicleEntry entry = state.localChronicles[i];
                if (entry == null || entry.serverSynced)
                    continue;
                yield return PostChronicleEvent(entry, token, syncingProfileId);
                if (!string.Equals(loadedProfileId, syncingProfileId, StringComparison.Ordinal))
                    break;
                if (!entry.serverSynced)
                    break;
            }
            eventSyncRunning = false;
        }

        private IEnumerator PostChronicleEvent(CosmicChronicleEntry entry, string token, string profileId)
        {
            if (string.IsNullOrWhiteSpace(token) || entry == null)
                yield break;

            CosmicEventPayload payload = new CosmicEventPayload
            {
                token = token,
                worldKey = entry.worldKey,
                eventKey = entry.eventKey,
                title = entry.title,
                body = entry.body
            };
            byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
            using UnityWebRequest request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, EventPath), "POST");
            request.uploadHandler = new UploadHandlerRaw(bytes);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + token);
            BackendEndpoints.ApplyClientVersionHeaders(request);
            request.timeout = 8;
            yield return request.SendWebRequest();
            if (!BackendEndpoints.RequestFailed(request) && string.Equals(loadedProfileId, profileId, StringComparison.Ordinal))
            {
                CosmicEventResponse response = JsonUtility.FromJson<CosmicEventResponse>(request.downloadHandler.text);
                entry.serverSynced = response != null && response.success;
                SaveState();
                nextSnapshotAt = 0f;
            }
        }

        private static string NormalizeWorldKey(string worldKey)
        {
            if (string.Equals(worldKey, MahjongWorld, StringComparison.OrdinalIgnoreCase))
                return MahjongWorld;
            if (string.Equals(worldKey, SymbiGridWorld, StringComparison.OrdinalIgnoreCase))
                return SymbiGridWorld;
            if (string.Equals(worldKey, DynastyLegacyWorld, StringComparison.OrdinalIgnoreCase))
                return DynastyLegacyWorld;
            return CoreWorld;
        }

        private static string BuildFirstArrivalTitle(string worldKey)
        {
            return worldKey == MahjongWorld
                ? "ПЕРВЫЙ ШАГ В MAHJONG BATTLE"
                : worldKey == SymbiGridWorld
                    ? "ПЕРВЫЙ ШАГ В SYMBIGRID"
                    : worldKey == DynastyLegacyWorld
                        ? "ПЕРВОЕ ПРИБЫТИЕ В СТОЛИЦУ"
                        : "ПЕРВЫЙ СВЕТ У ЯДРА";
        }

        private static string BuildPlayerDisplayName()
        {
            PlayerProfile profile = ProfileService.I != null ? ProfileService.I.Current : null;
            return profile != null && !string.IsNullOrWhiteSpace(profile.Name) ? profile.Name.Trim() : "Новый странник";
        }

        private static string ResolveDynastyName()
        {
            PlayerProfile profile = ProfileService.I != null ? ProfileService.I.Current : null;
            return profile != null ? profile.DynastyName ?? string.Empty : string.Empty;
        }

        [Serializable]
        private sealed class CosmicProfileState
        {
            public string worldKey = CoreWorld;
            public double totalPresenceSeconds;
            public List<string> visitedWorlds = new List<string>();
            public List<CosmicChronicleEntry> localChronicles = new List<CosmicChronicleEntry>();

            public void EnsureValid()
            {
                worldKey = NormalizeWorldKey(worldKey);
                totalPresenceSeconds = Math.Max(0d, totalPresenceSeconds);
                visitedWorlds ??= new List<string>();
                localChronicles ??= new List<CosmicChronicleEntry>();
            }
        }

        [Serializable]
        private sealed class CosmicEventPayload
        {
            public string token;
            public string worldKey;
            public string eventKey;
            public string title;
            public string body;
        }

        [Serializable]
        private sealed class CosmicSnapshotResponse
        {
            public bool success;
            public CosmicOnlineStar[] players;
            public CosmicChronicleEntry[] chronicles;
            public CosmicJourneyCollection journeys;
        }

        [Serializable]
        private sealed class CosmicEventResponse
        {
            public bool success;
        }
    }

    [Serializable]
    public sealed class CosmicOnlineStar
    {
        public string publicPlayerId;
        public string nickname;
        public string dynastyName;
        public string worldKey;
        public int starLevel;
        public float starCharge;
        public double totalPresenceSeconds;
        public int lastSeenSecondsAgo;
    }

    [Serializable]
    public sealed class CosmicChronicleEntry
    {
        public long id;
        public string worldKey;
        public string eventKey;
        public string title;
        public string body;
        public string nickname;
        public string dynastyName;
        public string occurredAt;
        public bool serverSynced;
    }

    [Serializable]
    public sealed class CosmicJourneyCollection
    {
        public CosmicPlanetJourney mahjongBattle = new CosmicPlanetJourney();
    }

    [Serializable]
    public sealed class CosmicPlanetJourney
    {
        public static readonly CosmicPlanetJourney EmptyMahjong = new CosmicPlanetJourney
        {
            worldKey = CosmicPresenceService.MahjongWorld,
            achievementKey = "mahjong_ten_unique_opponents",
            target = 10,
            citizenshipStatus = "visitor"
        };

        public string worldKey;
        public string achievementKey;
        public int progress;
        public int target = 10;
        public bool completed;
        public string citizenshipStatus = "visitor";
        public int reputationPoints;
        public int popularityPoints;
        public string grantedAt;
    }
}
