using System;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using MahjongGame.Networking;

namespace MahjongGame.Cosmic
{
    internal static class DLWGameVenueTransition
    {
        private const string ReturnSceneKey = "DLW.GameVenue.ReturnScene";
        private const string SeatReturnSceneKey = "DLW.GameVenue.SeatReturnScene";
        private const string SessionIdKey = "DLW.GameVenue.SessionId";
        private const string SeatIdKey = "DLW.GameVenue.SeatId";
        private const string ReturnXKey = "DLW.GameVenue.ReturnX";
        private const string ReturnYKey = "DLW.GameVenue.ReturnY";
        private const string ReturnPositionPendingKey = "DLW.GameVenue.ReturnPositionPending";
        private const string ReturnPositionSceneKey = "DLW.GameVenue.ReturnPositionScene";
        private static bool releaseInFlight;

        [Serializable] private sealed class LeaveRequest
        {
            public string token, commandId, sessionId, seatId;
        }

        [Serializable] private sealed class LeaveResponse
        {
            public bool success, authoritative, left, maintained;
            public string error;
        }

        internal static void SetReturnSession(string sceneName, string sessionId, string seatId, float returnX, float returnY)
        {
            string target = string.IsNullOrWhiteSpace(sceneName) ? "DynastyLegacy" : sceneName;
            PlayerPrefs.SetString(ReturnSceneKey, target);
            PlayerPrefs.SetString(SeatReturnSceneKey, target);
            PlayerPrefs.SetString(SessionIdKey, sessionId ?? string.Empty);
            PlayerPrefs.SetString(SeatIdKey, seatId ?? string.Empty);
            PlayerPrefs.SetFloat(ReturnXKey, returnX);
            PlayerPrefs.SetFloat(ReturnYKey, returnY);
            PlayerPrefs.SetInt(ReturnPositionPendingKey, 1);
            PlayerPrefs.SetString(ReturnPositionSceneKey, target);
            PlayerPrefs.Save();
            SceneNavigator.SetMainReturnSceneOverride(target);
        }

        internal static string ResolveReturnScene(string fallback)
        {
            string value = PlayerPrefs.GetString(ReturnSceneKey, fallback);
            return string.IsNullOrWhiteSpace(value) ? fallback : value;
        }

        internal static bool HasPendingSeat =>
            !string.IsNullOrWhiteSpace(PlayerPrefs.GetString(SessionIdKey, string.Empty)) &&
            !string.IsNullOrWhiteSpace(PlayerPrefs.GetString(SeatIdKey, string.Empty));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void ResumePendingSession()
        {
            if (!HasPendingSeat) return;
            string returnScene = PlayerPrefs.GetString(ReturnSceneKey, string.Empty);
            if (!string.IsNullOrWhiteSpace(returnScene)) SceneNavigator.SetMainReturnSceneOverride(returnScene);
            DLWGameVenueSessionKeeper.StartTracking();
        }

        internal static void ReportArrival(MonoBehaviour runner)
        {
            if (runner == null) return;
            string currentScene = SceneManager.GetActiveScene().name;
            string positionScene = PlayerPrefs.GetString(ReturnPositionSceneKey, string.Empty);

            if (PlayerPrefs.GetInt(ReturnPositionPendingKey, 0) != 0 &&
                string.Equals(currentScene, positionScene, StringComparison.Ordinal))
            {
                DLWPlayerCapsuleController capsule = UnityEngine.Object.FindAnyObjectByType<DLWPlayerCapsuleController>();
                if (capsule != null)
                {
                    capsule.SetInitialSpawnPosition(new Vector2(PlayerPrefs.GetFloat(ReturnXKey),
                        PlayerPrefs.GetFloat(ReturnYKey)));
                    PlayerPrefs.DeleteKey(ReturnXKey);
                    PlayerPrefs.DeleteKey(ReturnYKey);
                    PlayerPrefs.DeleteKey(ReturnPositionPendingKey);
                    PlayerPrefs.DeleteKey(ReturnPositionSceneKey);
                    PlayerPrefs.Save();
                }
            }
            string expectedScene = PlayerPrefs.GetString(SeatReturnSceneKey, string.Empty);
            if (string.IsNullOrWhiteSpace(expectedScene) ||
                !string.Equals(currentScene, expectedScene, StringComparison.Ordinal)) return;
            if (releaseInFlight) return;

            // The navigation override is single-use. Seat release may retry independently if the network is unavailable.
            PlayerPrefs.DeleteKey(ReturnSceneKey);
            PlayerPrefs.Save();
            SceneNavigator.ClearMainReturnSceneOverride();
            SceneOrientationPolicy.ApplyLandscapeOnly();
            runner.StartCoroutine(ReleaseSeat());
        }

        private static IEnumerator ReleaseSeat()
        {
            releaseInFlight = true;
            string sessionId = PlayerPrefs.GetString(SessionIdKey, string.Empty);
            string seatId = PlayerPrefs.GetString(SeatIdKey, string.Empty);
            for (int attempt = 0; attempt < 3; attempt++)
            {
                string token = ProfileService.GetCurrentSessionToken();
                if (string.IsNullOrWhiteSpace(token)) break;
                var payload = new LeaveRequest
                {
                    token = token,
                    commandId = "venue_leave_" + Guid.NewGuid().ToString("N"),
                    sessionId = sessionId,
                    seatId = seatId
                };
                byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
                using var request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                    "/dynasty/world/game-venues/leave"), "POST");
                request.uploadHandler = new UploadHandlerRaw(body);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                ProfileService.ApplySessionAuthorization(request, token);
                BackendEndpoints.ApplyClientVersionHeaders(request);
                request.timeout = 12;
                yield return request.SendWebRequest();
                LeaveResponse response = null;
                if (request.result == UnityWebRequest.Result.Success)
                    try { response = JsonUtility.FromJson<LeaveResponse>(request.downloadHandler.text); }
                    catch (ArgumentException) { }
                if (response != null && response.success && response.authoritative && response.left)
                {
                    PlayerPrefs.DeleteKey(SeatReturnSceneKey);
                    PlayerPrefs.DeleteKey(SessionIdKey);
                    PlayerPrefs.DeleteKey(SeatIdKey);
                    PlayerPrefs.Save();
                    releaseInFlight = false;
                    DLWGameVenueSessionKeeper.StopTracking();
                    yield break;
                }
                if (attempt < 2) yield return new WaitForSecondsRealtime(1 << attempt);
            }
            releaseInFlight = false;
            Debug.LogWarning("[DLWGameVenue] Seat release is pending; the server expiry remains authoritative.");
        }

        internal static IEnumerator MaintainSeat()
        {
            while (HasPendingSeat)
            {
                yield return new WaitForSecondsRealtime(60f);
                if (!HasPendingSeat || releaseInFlight) continue;
                string token = ProfileService.GetCurrentSessionToken();
                if (string.IsNullOrWhiteSpace(token)) continue;
                var payload = new LeaveRequest
                {
                    token = token,
                    commandId = "venue_heartbeat_" + Guid.NewGuid().ToString("N"),
                    sessionId = PlayerPrefs.GetString(SessionIdKey, string.Empty),
                    seatId = PlayerPrefs.GetString(SeatIdKey, string.Empty)
                };
                byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
                using var request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                    "/dynasty/world/game-venues/heartbeat"), "POST");
                request.uploadHandler = new UploadHandlerRaw(body);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                ProfileService.ApplySessionAuthorization(request, token);
                BackendEndpoints.ApplyClientVersionHeaders(request);
                request.timeout = 12;
                yield return request.SendWebRequest();
                LeaveResponse response = null;
                try { response = JsonUtility.FromJson<LeaveResponse>(request.downloadHandler.text); }
                catch (ArgumentException) { }
                if (response != null && response.success && response.authoritative && response.maintained) continue;
                if (response != null && (response.error == "game-venue-seat-expired" ||
                    response.error == "game-venue-seat-conflict"))
                {
                    PlayerPrefs.DeleteKey(SeatReturnSceneKey);
                    PlayerPrefs.DeleteKey(SessionIdKey);
                    PlayerPrefs.DeleteKey(SeatIdKey);
                    PlayerPrefs.Save();
                    yield break;
                }
                Debug.LogWarning("[DLWGameVenue] Seat heartbeat failed; retrying while the local receipt remains active.");
            }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWGameVenueSessionKeeper : MonoBehaviour
    {
        private static DLWGameVenueSessionKeeper instance;

        internal static void StartTracking()
        {
            if (instance != null) return;
            var root = new GameObject("DLWGameVenueSessionKeeper");
            DontDestroyOnLoad(root);
            instance = root.AddComponent<DLWGameVenueSessionKeeper>();
        }

        internal static void StopTracking()
        {
            if (instance == null) return;
            Destroy(instance.gameObject);
            instance = null;
        }

        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
            StartCoroutine(DLWGameVenueTransition.MaintainSeat());
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (instance == this) instance = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) =>
            DLWGameVenueTransition.ReportArrival(this);
    }

    [DisallowMultipleComponent]
    internal sealed class DLWGameVenueRuntime : MonoBehaviour
    {
        private const string ArenaTitle = "ИМПЕРСКАЯ ОРБИТАЛЬНАЯ АРЕНА";
        private const string ArenaDescription = "Здесь пилоты встречаются за столами Battle Mahjong. " +
            "Собирайте комбинации плиток и следите за ходами соперника. В ангаре можно открыть чат или поговорить с распорядителем. " +
            "На время игры капсула остаётся в ангаре, а после выхода из Battle Mahjong вы вернётесь в сектор 14.";
        [Serializable] private sealed class ArenaHost
        {
            public string name, role, portrait, background;
            public HostTopic[] topics;
        }
        [Serializable] private sealed class HostTopic
        {
            public string label, text;
        }
        [Serializable] private sealed class JoinRequest
        {
            public string token, connectionId, commandId, tableId, role;
        }
        [Serializable] private sealed class JoinResponse
        {
            public bool success, authoritative, launchAuthorized;
            public string error, sceneName, returnSceneName, sessionId, seatId, gameId, orientation;
            public float returnX, returnY;
        }

        private RectTransform safeArea;
        private RectTransform arena;
        private RectTransform worldRoot;
        private GameObject arenaWindow;
        private TMP_Text notice;
        private bool requestInFlight;
        private string pendingJoinCommand;
        private bool arenaMinimized;
        internal bool IsJoining => requestInFlight;

        internal static void BindBattleArena(RectTransform world, RectTransform safeArea, RectTransform arena)
        {
            if (world == null || safeArea == null || arena == null) return;
            var host = new GameObject("ImperialArenaBattleMahjongTerminal01Runtime").AddComponent<DLWGameVenueRuntime>();
            host.transform.SetParent(safeArea, false);
            host.safeArea = safeArea;
            host.arena = arena;
            host.worldRoot = world;
            DLWStationEntryRuntime entry = DLWStationEntryRuntime.Get(arena);
            entry.OmnidirectionalEntrance = true;
            DLWNavigationTarget.Attach(arena, ArenaTitle, 1050f, ArenaDescription);
            DLWGameVenueTransition.ReportArrival(host);
            DLWObjectActionRuntime.CreateWorldAction(safeArea, () => arena, ArenaTitle,
                host.EnterArena, () => !entry.Busy, ArenaDescription, "enter");
            DLWObjectActionRuntime.CreateRestoreAction(safeArea, () => arena, ArenaTitle,
                host.ShowArenaWindow, () => entry.Docked && host.arenaMinimized);
        }

        private void EnterArena()
        {
            var player = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>();
            DLWStationEntryRuntime.Get(arena).Begin(player, arena, worldRoot, null, ShowArenaWindow,
                () =>
                {
                    arenaMinimized = false;
                    if (arenaWindow != null) arenaWindow.SetActive(false);
                });
        }

        private void ShowArenaWindow()
        {
            if (arenaWindow == null)
            {
                var panel = DLWObjectWindowUi.Frame(safeArea, "OrbitalArenaWindow", ArenaTitle, LeaveArena, MinimizeArena);
                arenaWindow = panel.gameObject;
                DLWMarketUi.SetAnchors((RectTransform)panel.Find("CloseBounds"), new Vector2(.93f, .895f), new Vector2(.988f, .98f));
                DLWMarketUi.SetAnchors((RectTransform)panel.Find("MinimizeBounds"), new Vector2(.86f, .895f), new Vector2(.918f, .98f));
                var game = CreateSection(panel, "BattleMahjong");
                var chat = CreateSection(panel, "ArenaChat");
                var host = CreateSection(panel, "ArenaHost");
                chat.gameObject.SetActive(false);
                DLWArenaChatPanel.Bind(chat);
                BuildHost(host);
                Button gameTab = null, chatTab = null, hostTab = null;
                gameTab = DLWObjectWindowUi.Button(panel, "GameTab", "BATTLE MAHJONG",
                    () => SelectTab(game), new Vector2(.035f, .785f), new Vector2(.335f, .875f));
                chatTab = DLWObjectWindowUi.Button(panel, "ChatTab", "ЧАТ",
                    () => SelectTab(chat), new Vector2(.35f, .785f), new Vector2(.65f, .875f));
                hostTab = DLWObjectWindowUi.Button(panel, "HostTab", "РАСПОРЯДИТЕЛЬ",
                    () => SelectTab(host), new Vector2(.665f, .785f), new Vector2(.965f, .875f));
                void SelectTab(RectTransform selected)
                {
                    game.gameObject.SetActive(selected == game);
                    chat.gameObject.SetActive(selected == chat);
                    host.gameObject.SetActive(selected == host);
                    gameTab.interactable = selected != game;
                    chatTab.interactable = selected != chat;
                    hostTab.interactable = selected != host;
                }
                notice = DLWObjectWindowUi.Label(game, "ArenaNotice", string.Empty, 24,
                    new Vector2(.08f, .04f), new Vector2(.92f, .17f));
                notice.alignment = TextAlignmentOptions.Center;
                DLWObjectWindowUi.ScrollText(CreateSection(game, "GameDescription", new Vector2(.10f, .42f),
                    new Vector2(.90f, .96f)), "Description").text = ArenaDescription;
                DLWObjectWindowUi.Button(game, "PlayBattleMahjong", "ИГРАТЬ В BATTLE MAHJONG",
                    () => BeginJoin("battle_mahjong_arena_table_01"), new Vector2(.24f, .20f), new Vector2(.76f, .39f));
                SelectTab(game);
            }
            if (!arenaMinimized) notice.text = "Капсула в ангаре Имперской орбитальной арены.";
            arenaMinimized = false;
            arenaWindow.transform.SetAsLastSibling();
            arenaWindow.SetActive(true);
        }

        private static RectTransform CreateSection(RectTransform parent, string name) =>
            CreateSection(parent, name, new Vector2(.035f, .045f), new Vector2(.965f, .755f));

        private static RectTransform CreateSection(RectTransform parent, string name, Vector2 min, Vector2 max)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            DLWMarketUi.SetAnchors(rect, min, max);
            return rect;
        }

        private static void BuildHost(RectTransform panel)
        {
            TextAsset data = global::DownloadedResources.Load<TextAsset>("DynastyLegacy/arena_host_dialogue");
            ArenaHost host = data == null ? null : JsonUtility.FromJson<ArenaHost>(data.text);
            if (host == null || host.topics == null || host.topics.Length == 0) return;
            var portraitArea = CreateSection(panel, "PortraitArea", new Vector2(.015f, .25f), new Vector2(.31f, .99f));
            var square = CreateSection(portraitArea, "Avatar", Vector2.zero, Vector2.one);
            var aspect = square.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 1f;
            var picture = CreateSection(square, "PictureWindow", Vector2.zero, Vector2.one);
            picture.gameObject.AddComponent<RectMask2D>();
            foreach (Sprite sprite in new[] { ProfileAvatarBuilderCatalog.GetBackgroundSprite(host.background),
                ProfileAvatarBuilderCatalog.GetPortraitSprite(host.portrait) })
            {
                if (sprite == null) continue;
                var layer = CreateSection(picture, sprite.name, Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
                layer.sprite = sprite;
                layer.preserveAspect = true;
                layer.raycastTarget = false;
            }
            DLWDialoguePortraitFrame.Decorate(square);
            var hostName = DLWObjectWindowUi.Label(panel, "HostName", host.name, 28, new Vector2(.02f, .15f),
                new Vector2(.31f, .25f));
            hostName.alignment = TextAlignmentOptions.Center;
            var hostRole = DLWObjectWindowUi.Label(panel, "HostRole", host.role, 22, new Vector2(.02f, .03f),
                new Vector2(.31f, .15f));
            hostRole.alignment = TextAlignmentOptions.Center;
            var body = CreateSection(panel, "HostDialogue", new Vector2(.34f, .33f), new Vector2(.98f, .98f));
            TMP_Text dialogue = DLWObjectWindowUi.ScrollText(body, "Dialogue");
            dialogue.text = host.topics[0].text;
            float width = .64f / host.topics.Length;
            var topicButtons = new Button[host.topics.Length];
            for (int i = 0; i < host.topics.Length; i++)
            {
                HostTopic topic = host.topics[i];
                topicButtons[i] = DLWObjectWindowUi.Button(panel, "HostTopic" + i, topic.label, () =>
                {
                    dialogue.text = topic.text;
                    Canvas.ForceUpdateCanvases();
                    body.GetComponent<ScrollRect>().verticalNormalizedPosition = 1f;
                }, new Vector2(.34f + i * width, .09f), new Vector2(.33f + (i + 1) * width, .25f));
            }
        }

        private void MinimizeArena()
        {
            if (requestInFlight) return;
            arenaMinimized = true;
            arenaWindow.SetActive(false);
        }

        private void LeaveArena()
        {
            if (requestInFlight) return;
            arenaMinimized = false;
            arenaWindow.SetActive(false);
            DLWStationEntryRuntime.Get(arena).Exit();
        }

        internal static DLWGameVenueRuntime BindSymbiGridTab(RectTransform safeArea, RectTransform tavern,
            RectTransform tab)
        {
            var host = new GameObject("SymbiGridTavernTable01Runtime").AddComponent<DLWGameVenueRuntime>();
            host.transform.SetParent(safeArea, false);
            host.arena = tavern;
            DLWObjectWindowUi.ScrollText(CreateSection(tab, "SymbiGridDescription", new Vector2(.12f, .40f),
                new Vector2(.88f, .94f)), "Description").text =
                GameLocalization.Text("dlw.lastlight.grid_desc");
            host.notice = DLWObjectWindowUi.Label(tab, "SymbiGridNotice", "", 22,
                new Vector2(.09f, .03f), new Vector2(.91f, .16f));
            host.notice.alignment = TextAlignmentOptions.Center;
            DLWObjectWindowUi.Button(tab, "PlaySymbiGrid", GameLocalization.Text("dlw.lastlight.grid_play"), () =>
            {
                if (tab.gameObject.activeInHierarchy) host.BeginJoin("symbigrid_tavern_table_01");
            }, new Vector2(.26f, .18f), new Vector2(.74f, .37f));
            DLWGameVenueTransition.ReportArrival(host);
            return host;
        }

        private void BeginJoin(string tableId)
        {
            if (!requestInFlight && arena != null && DLWStationEntryRuntime.Get(arena).Docked)
                StartCoroutine(Join(tableId));
        }

        private IEnumerator Join(string tableId)
        {
            requestInFlight = true;
            if (notice != null) notice.text = "Проверяем свободное место…";
            string token = ProfileService.GetCurrentSessionToken();
            pendingJoinCommand ??= "venue_join_" + Guid.NewGuid().ToString("N");
            var payload = new JoinRequest { token = token, connectionId = DLWOnlineWorldRuntime.CurrentConnectionId,
                commandId = pendingJoinCommand, tableId = tableId, role = "player" };
            byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
            using var request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                "/dynasty/world/game-venues/join"), "POST");
            request.uploadHandler = new UploadHandlerRaw(body); request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            ProfileService.ApplySessionAuthorization(request, token); BackendEndpoints.ApplyClientVersionHeaders(request);
            request.timeout = 12;
            yield return request.SendWebRequest();
            JoinResponse response = null;
            try { response = JsonUtility.FromJson<JoinResponse>(request.downloadHandler.text); } catch (ArgumentException) { }
            requestInFlight = false;
            if (response == null || !response.success || !response.authoritative || !response.launchAuthorized ||
                string.IsNullOrWhiteSpace(response.sceneName))
            {
                if (request.responseCode >= 400 && request.responseCode < 500 && response != null)
                    pendingJoinCommand = null;
                if (notice != null) notice.text = response?.error == "game-venue-table-full" ?
                    "Все игровые места заняты." : "Не удалось занять место. Повторите попытку.";
                Debug.LogWarning("[DLWGameVenue] Join rejected: " + (response?.error ?? request.error));
                yield break;
            }
            pendingJoinCommand = null;
            DLWGameVenueTransition.SetReturnSession(response.returnSceneName, response.sessionId, response.seatId,
                response.returnX, response.returnY);
            DLWGameVenueSessionKeeper.StartTracking();
            SceneOrientationPolicy.ApplyLandscapeOnly();
            SceneManager.LoadScene(response.sceneName);
        }
    }
}
