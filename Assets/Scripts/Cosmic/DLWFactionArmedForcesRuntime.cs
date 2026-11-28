using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal enum DLWFactionCombatReadinessState
    {
        Unknown,
        Offline,
        Ready,
        NotReady
    }

    // Immutable client heartbeat. It only describes the latest accepted server
    // projection and never grants authority or infers readiness locally.
    internal sealed class DLWFactionCombatReadinessHeartbeat
    {
        internal string Scope { get; }
        internal DLWFactionCombatReadinessState State { get; }
        internal int Total { get; }
        internal int CombatReady { get; }
        internal int Uncrewed { get; }
        internal string IdentityState { get; }
        internal string[] CombatReadyEntityIds { get; }
        internal string Reason { get; }
        internal float ReceivedAtRealtime { get; }

        internal bool IsAuthoritative =>
            State == DLWFactionCombatReadinessState.Ready || State == DLWFactionCombatReadinessState.NotReady;

        internal DLWFactionCombatReadinessHeartbeat(string scope, DLWFactionCombatReadinessState state,
            int total, int combatReady, int uncrewed, string identityState,
            string[] combatReadyEntityIds, string reason, float receivedAtRealtime)
        {
            Scope = scope;
            State = state;
            Total = total;
            CombatReady = combatReady;
            Uncrewed = uncrewed;
            IdentityState = identityState ?? "unknown";
            CombatReadyEntityIds = combatReadyEntityIds != null
                ? (string[])combatReadyEntityIds.Clone()
                : Array.Empty<string>();
            Reason = reason ?? string.Empty;
            ReceivedAtRealtime = receivedAtRealtime;
        }
    }

    // Read-only client for the authoritative cross-faction forces projection.
    // No local fleet state, readiness inference, or command is owned here.
    internal sealed class DLWFactionArmedForcesRuntime : MonoBehaviour
    {
        private const string ArmedForcesPath = "/dynasty/world/factions/armed-forces";
        private const float RefreshSeconds = 20f;
        private const float HeartbeatFreshSeconds = 45f;
        internal const string EmpireSolarisScope = "empire_solaris";
        internal const string EternalShadowsScope = "eternal_shadows_union";
        internal const string BlackOrbitScope = "black_orbit";
        internal const string SolarVectorScope = "solar_vector";
        internal const string FreeMeridianScope = "free_meridian";
        internal const string ImperialInquisitionScope = "imperial_inquisition";

        private static readonly string[] CombatScopes =
        {
            EmpireSolarisScope, EternalShadowsScope, BlackOrbitScope,
            SolarVectorScope, FreeMeridianScope, ImperialInquisitionScope
        };
        private static readonly Dictionary<string, DLWFactionCombatReadinessHeartbeat> CombatHeartbeats =
            new Dictionary<string, DLWFactionCombatReadinessHeartbeat>(StringComparer.Ordinal);
        private static DLWFactionArmedForcesRuntime instance;

        internal static event Action CombatReadinessChanged;

        [Serializable] private sealed class Response
        {
            public bool success, authoritative, readOnly;
            public int schemaVersion;
            public string authority, error;
            public Factions factions;
        }
        [Serializable] private sealed class Factions
        {
            public Faction empire_solaris, eternal_shadows_union, black_orbit, solar_vector,
                free_meridian, imperial_inquisition;
        }
        [Serializable] private sealed class Faction
        {
            public string factionId, organizationId, parentFactionId;
            public ShipGroup ships, combatShips, supportShips;
            public Personnel personnel;
        }
        [Serializable] private sealed class ShipGroup
        {
            public string state, reason, constructionQueueReason;
            public int total, combatReady, transit, damagedOrService, constructionQueue, uncrewed, lost, unclassified;
            public IdentityLists identities;
        }
        [Serializable] private sealed class IdentityLists
        {
            public string state, reason;
            public int identified, unidentified;
            public string[] combatReadyEntityIds, transitEntityIds, damagedOrServiceEntityIds,
                uncrewedEntityIds, lostEntityIds, unclassifiedEntityIds;
        }
        [Serializable] private sealed class Personnel
        {
            public string state, reason;
            public int available, reserved, assigned, missing, captive, deceased, medicalHold, training, unavailable;
        }

        private GameObject panel;
        private Button openButton;
        private TextMeshProUGUI status;
        private TextMeshProUGUI[] cards;
        private bool requestPending;
        private float nextRefresh;

        internal static bool TryGetFreshCombatHeartbeat(string factionScope,
            out DLWFactionCombatReadinessHeartbeat heartbeat)
        {
            string scope = NormalizeCombatScope(factionScope);
            if (scope.Length == 0 || !CombatHeartbeats.TryGetValue(scope, out heartbeat) ||
                heartbeat == null || Time.realtimeSinceStartup - heartbeat.ReceivedAtRealtime > HeartbeatFreshSeconds)
            {
                heartbeat = null;
                return false;
            }
            return true;
        }

        internal static bool IsCombatVisualActive(string factionScope)
        {
            return TryGetFreshCombatHeartbeat(factionScope, out DLWFactionCombatReadinessHeartbeat heartbeat) &&
                heartbeat.IsAuthoritative && heartbeat.State == DLWFactionCombatReadinessState.Ready &&
                heartbeat.CombatReady > 0;
        }

        internal static bool IsCombatVisualActive(string factionScope, int readinessOrdinal)
        {
            return readinessOrdinal >= 0 &&
                TryGetFreshCombatHeartbeat(factionScope, out DLWFactionCombatReadinessHeartbeat heartbeat) &&
                heartbeat.IsAuthoritative && heartbeat.State == DLWFactionCombatReadinessState.Ready &&
                readinessOrdinal < heartbeat.CombatReady;
        }

        internal static bool IsCombatEntityVisualActive(string factionScope, string canonicalEntityId,
            int readinessOrdinal)
        {
            if (!TryGetFreshCombatHeartbeat(factionScope, out DLWFactionCombatReadinessHeartbeat heartbeat) ||
                !heartbeat.IsAuthoritative || heartbeat.State != DLWFactionCombatReadinessState.Ready)
                return false;

            string entityId = (canonicalEntityId ?? string.Empty).Trim();
            if (entityId.Length == 0)
                return readinessOrdinal >= 0 && readinessOrdinal < heartbeat.CombatReady;

            if (heartbeat.IdentityState != "authoritative" && heartbeat.IdentityState != "partial")
                return false;
            return Array.IndexOf(heartbeat.CombatReadyEntityIds, entityId) >= 0;
        }

        internal static string NormalizeCombatScope(string factionScope)
        {
            switch ((factionScope ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "empire":
                case EmpireSolarisScope:
                    return EmpireSolarisScope;
                case "eternal_shadows":
                case EternalShadowsScope:
                    return EternalShadowsScope;
                case BlackOrbitScope:
                    return BlackOrbitScope;
                case SolarVectorScope:
                    return SolarVectorScope;
                case FreeMeridianScope:
                    return FreeMeridianScope;
                case ImperialInquisitionScope:
                    return ImperialInquisitionScope;
                default:
                    return string.Empty;
            }
        }

        internal static void EnsureInstalled()
        {
            if (instance != null || Application.isBatchMode) return;
            GameObject host = new GameObject("DLW_FactionArmedForcesRuntime");
            PersistentObjectUtility.DontDestroyOnLoad(host);
            instance = host.AddComponent<DLWFactionArmedForcesRuntime>();
        }

        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            PublishUnavailable(DLWFactionCombatReadinessState.Offline, "runtime-awaiting-authorized-session");
            BuildUi();
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
                PublishUnavailable(DLWFactionCombatReadinessState.Offline, "runtime-destroyed");
            }
        }

        private void Update()
        {
            // The projection is also the world-visual heartbeat, so polling must not
            // depend on whether the read-only panel happens to be open.
            if (!requestPending && Time.unscaledTime >= nextRefresh)
                StartCoroutine(Refresh());
        }

        private void LateUpdate()
        {
            if (panel == null || openButton == null) return;
            bool canShow = CanOpenPanel();
            if (!canShow && panel.activeSelf) panel.SetActive(false);
            openButton.gameObject.SetActive(canShow && !panel.activeSelf);
        }

        private bool CanOpenPanel() => DLWOnlineWorldRuntime.HasBoundRealtimeLocation &&
            DLWOnlineWorldRuntime.CurrentLocationId == "1" &&
            !DLWGameplayModalGuard.HasVisibleModalExcept(panel);

        private void BuildUi()
        {
            GameObject canvasObject = new GameObject("FactionForcesCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            openButton = MakeButton(canvasObject.transform, "FactionForcesOpen", "СИЛЫ", new Vector2(.895f, .91f), new Vector2(.985f, .975f));
            openButton.onClick.AddListener(() =>
            {
                if (!CanOpenPanel()) return;
                panel.SetActive(true);
                nextRefresh = 0f;
            });
            openButton.gameObject.SetActive(false);

            panel = MakeBox(canvasObject.transform, "FactionForcesPanel", new Vector2(.045f, .095f), new Vector2(.955f, .89f), new Color(.025f, .04f, .075f, .97f));
            DLWGameplayModalGuard.Attach(panel);
            TextMeshProUGUI title = MakeText(panel.transform, "Title", "ВООРУЖЁННЫЕ СИЛЫ ФРАКЦИЙ · SERVER READ-ONLY", 30, TextAlignmentOptions.Left,
                new Vector2(.03f, .91f), new Vector2(.78f, .985f));
            title.fontStyle = FontStyles.Bold;
            Button close = MakeButton(panel.transform, "Close", "×", new Vector2(.94f, .91f), new Vector2(.985f, .98f));
            close.onClick.AddListener(() => panel.SetActive(false));
            status = MakeText(panel.transform, "Status", "Ожидание серверной сводки.", 17, TextAlignmentOptions.Left,
                new Vector2(.03f, .865f), new Vector2(.92f, .91f));
            cards = new TextMeshProUGUI[6];
            string[] names = { "ИМПЕРИЯ СОЛАРИС", "СОЮЗ ВЕЧНЫХ ТЕНЕЙ", "ЧЁРНАЯ ОРБИТА", "СОЛНЕЧНЫЙ ВЕКТОР", "СВОБОДНЫЙ МЕРИДИАН", "ИМПЕРСКАЯ ИНКВИЗИЦИЯ" };
            for (int i = 0; i < cards.Length; i++)
            {
                int row = i / 3, column = i % 3;
                float left = .03f + column * .32f, right = left + .295f;
                float top = row == 0 ? .84f : .47f, bottom = row == 0 ? .49f : .12f;
                GameObject card = MakeBox(panel.transform, "FactionCard_" + i, new Vector2(left, bottom), new Vector2(right, top),
                    new Color(.075f, .12f, .19f, .98f));
                cards[i] = MakeText(card.transform, "Text", names[i] + "\nЗагрузка…", 18, TextAlignmentOptions.TopLeft,
                    new Vector2(.045f, .06f), new Vector2(.955f, .94f));
            }
            panel.SetActive(false);
        }

        private IEnumerator Refresh()
        {
            if (!DLWOnlineWorldRuntime.CanUseServerWorld)
            {
                SetUnavailable("Нет авторизованной online-сессии.", DLWFactionCombatReadinessState.Offline);
                yield break;
            }
            requestPending = true;
            using (UnityWebRequest request = UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, ArmedForcesPath)))
            {
                BackendEndpoints.ApplyClientVersionHeaders(request);
                ProfileService.ApplySessionAuthorization(request);
                request.timeout = 8;
                yield return request.SendWebRequest();
                if (BackendEndpoints.RequestFailed(request))
                    SetUnavailable("Сводка недоступна · HTTP " + request.responseCode,
                        DLWFactionCombatReadinessState.Unknown);
                else
                {
                    Response response = null;
                    try { response = JsonUtility.FromJson<Response>(request.downloadHandler.text); } catch (ArgumentException) { }
                    if (response == null || !response.success || !response.authoritative || response.schemaVersion < 2 || response.factions == null)
                        SetUnavailable("Сервер не подтвердил schema v2: " + (response?.error ?? "некорректный ответ"),
                            DLWFactionCombatReadinessState.Unknown);
                    else
                    {
                        PublishAuthoritative(response);
                        Render(response);
                        nextRefresh = Time.unscaledTime + RefreshSeconds;
                    }
                }
            }
            requestPending = false;
        }

        private static void PublishAuthoritative(Response response)
        {
            Faction[] values =
            {
                response.factions.empire_solaris, response.factions.eternal_shadows_union,
                response.factions.black_orbit, response.factions.solar_vector,
                response.factions.free_meridian, response.factions.imperial_inquisition
            };
            float receivedAt = Time.realtimeSinceStartup;
            for (int i = 0; i < CombatScopes.Length; i++)
                CombatHeartbeats[CombatScopes[i]] = BuildHeartbeat(CombatScopes[i], values[i], receivedAt);
            CombatReadinessChanged?.Invoke();
        }

        private static DLWFactionCombatReadinessHeartbeat BuildHeartbeat(string scope, Faction faction,
            float receivedAt)
        {
            ShipGroup group = faction?.combatShips;
            if (!MatchesScope(scope, faction) || group == null ||
                !string.Equals(group.state, "authoritative", StringComparison.Ordinal) ||
                group.total < 0 || group.combatReady < 0 || group.uncrewed < 0 ||
                group.combatReady > group.total || group.uncrewed > group.total)
            {
                return new DLWFactionCombatReadinessHeartbeat(scope,
                    DLWFactionCombatReadinessState.Unknown, 0, 0, 0, "unknown", Array.Empty<string>(),
                    group?.reason ?? "combat-force-source-not-authoritative", receivedAt);
            }

            bool ready = group.combatReady > 0;
            string reason = ready ? "combat-ready" : group.uncrewed > 0 ? "uncrewed" : "no-combat-ready-hulls";
            string identityState = group.identities?.state ?? "unknown";
            string[] readyIds = ValidEntityIds(group.identities?.combatReadyEntityIds);
            return new DLWFactionCombatReadinessHeartbeat(scope,
                ready ? DLWFactionCombatReadinessState.Ready : DLWFactionCombatReadinessState.NotReady,
                group.total, group.combatReady, group.uncrewed, identityState, readyIds, reason, receivedAt);
        }

        private static string[] ValidEntityIds(string[] source)
        {
            if (source == null || source.Length == 0) return Array.Empty<string>();
            var result = new List<string>(source.Length);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < source.Length; i++)
            {
                string value = (source[i] ?? string.Empty).Trim();
                if (value.Length > 0 && seen.Add(value)) result.Add(value);
            }
            return result.ToArray();
        }

        private static bool MatchesScope(string scope, Faction faction)
        {
            if (faction == null) return false;
            if (scope == EmpireSolarisScope)
                return string.Equals(faction.factionId, "empire", StringComparison.Ordinal);
            if (scope == SolarVectorScope)
                return string.Equals(faction.factionId, "empire", StringComparison.Ordinal) &&
                    string.Equals(faction.organizationId, SolarVectorScope, StringComparison.Ordinal);
            return string.Equals(faction.factionId, scope, StringComparison.Ordinal);
        }

        private static void PublishUnavailable(DLWFactionCombatReadinessState state, string reason)
        {
            float receivedAt = Time.realtimeSinceStartup;
            for (int i = 0; i < CombatScopes.Length; i++)
                CombatHeartbeats[CombatScopes[i]] = new DLWFactionCombatReadinessHeartbeat(
                    CombatScopes[i], state, 0, 0, 0, "unknown", Array.Empty<string>(), reason, receivedAt);
            CombatReadinessChanged?.Invoke();
        }

        private void Render(Response response)
        {
            Faction[] values = { response.factions.empire_solaris, response.factions.eternal_shadows_union,
                response.factions.black_orbit, response.factions.solar_vector, response.factions.free_meridian,
                response.factions.imperial_inquisition };
            for (int i = 0; i < cards.Length; i++) cards[i].text = RenderFaction(cards[i].text, values[i]);
            status.text = "AUTHORITATIVE · schema v" + response.schemaVersion + " · только существующие серверные активы · обновление " + DateTime.Now.ToString("HH:mm:ss");
        }

        private static string RenderFaction(string previous, Faction faction)
        {
            string title = previous.Split('\n')[0];
            if (faction == null) return title + "\nНЕИЗВЕСТНО · источник отсутствует";
            var text = new StringBuilder(title);
            AppendShipGroup(text, "БОЙ", faction.combatShips);
            AppendShipGroup(text, "ПОДДЕРЖКА", faction.supportShips);
            if (faction.personnel == null || faction.personnel.state == "unknown") text.Append("\nКАДРЫ: НЕИЗВЕСТНО");
            else if (faction.personnel.state == "unsupported") text.Append("\nКАДРЫ: НЕ ПОДДЕРЖИВАЕТСЯ");
            else text.Append("\nКАДРЫ: свободно ").Append(faction.personnel.available).Append(" · назначено ").Append(faction.personnel.assigned)
                .Append(" · резерв ").Append(faction.personnel.reserved).Append(" · недоступно ").Append(faction.personnel.unavailable);
            return text.ToString();
        }

        private static void AppendShipGroup(StringBuilder text, string label, ShipGroup group)
        {
            if (group == null || group.state == "unknown") { text.Append("\n").Append(label).Append(": НЕИЗВЕСТНО"); return; }
            text.Append("\n").Append(label).Append(": всего ").Append(group.total)
                .Append(" · готово ").Append(group.combatReady)
                .Append(" · в пути ").Append(group.transit)
                .Append(" · сервис ").Append(group.damagedOrService)
                .Append(" · без экипажа ").Append(group.uncrewed)
                .Append(" · потеряно ").Append(group.lost);
            if (group.constructionQueue >= 0) text.Append(" · очередь ").Append(group.constructionQueue);
        }

        private void SetUnavailable(string message, DLWFactionCombatReadinessState state)
        {
            PublishUnavailable(state, message);
            if (status != null) status.text = message;
            if (cards != null) for (int i = 0; i < cards.Length; i++)
                if (cards[i] != null) cards[i].text = cards[i].text.Split('\n')[0] + "\nНЕИЗВЕСТНО · нет авторитетной сводки";
            nextRefresh = Time.unscaledTime + 3f;
        }

        private static GameObject MakeBox(Transform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            GameObject result = new GameObject(name, typeof(RectTransform), typeof(Image));
            result.transform.SetParent(parent, false);
            RectTransform rect = result.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
            result.GetComponent<Image>().color = color; return result;
        }
        private static TextMeshProUGUI MakeText(Transform parent, string name, string value, float size, TextAlignmentOptions alignment, Vector2 min, Vector2 max)
        {
            GameObject result = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)); result.transform.SetParent(parent, false);
            RectTransform rect = result.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
            TextMeshProUGUI text = result.GetComponent<TextMeshProUGUI>(); text.text = value; text.fontSize = size; text.alignment = alignment; text.textWrappingMode = TextWrappingModes.Normal; text.color = Color.white; return text;
        }
        private static Button MakeButton(Transform parent, string name, string label, Vector2 min, Vector2 max)
        {
            GameObject result = MakeBox(parent, name, min, max, new Color(.14f, .3f, .47f, 1f));
            TextMeshProUGUI text = MakeText(result.transform, "Label", label, 24, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            text.fontStyle = FontStyles.Bold; return result.AddComponent<Button>();
        }
    }
}
