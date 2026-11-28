using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using MahjongGame.Networking;

namespace MahjongGame.Cosmic
{
    // Server-authoritative visit presentation for Miran. The client never
    // rolls a destination or persists a visit; it only renders the latest DTO.
    [DisallowMultipleComponent]
    internal sealed class DLWMiranVisitRuntime : MonoBehaviour
    {
        private const string Endpoint = "/dynasty/world/npc-visits/miran";
        private const float PollSeconds = 10f;
        private const string Tavern = "DerelictHabitat_1";
        private const string SpyGuild = "SpyGuildStation";
        private const string ThievesGuild = "ThievesGuildStation";

        [Serializable]
        internal sealed class VisitDto
        {
            public bool success;
            // Contract from /npc-visits/miran: phase is docked, repairing or travelling;
            // currentStationId is null while travelling.  The clock fields let the client
            // refresh exactly across the server-owned transition rather than inventing
            // local movement state.
            public string phase, currentStationId, fromStationId, toStationId;
            public float remainingSeconds, travelSeconds;
            public long serverTimeUnix;
        }

        private static VisitDto current;
        private static string currentSession;
        private static float snapshotExpiresAt;
        private static DLWMiranVisitRuntime owner;
        internal static event Action<VisitDto> Changed;
        internal static bool HasSnapshot => current != null &&
            currentSession == ProfileService.GetCurrentSessionToken() && Time.unscaledTime <= snapshotExpiresAt;
        private RectTransform world;
        private RectTransform flightFrom, flightTo;
        private GameObject marker;
        private DLWWorldInteractionTarget flightInteraction;
        private bool requestRunning;
        private float observedAt;
        private float observedRemainingSeconds;
        private float observedTravelSeconds = 30f;

        internal static bool IsAtStation(string stationId)
        {
            if (!HasSnapshot) return false;
            string currentStation = CurrentStationId;
            return !IsTravelling && !string.IsNullOrEmpty(currentStation) &&
                string.Equals(currentStation, stationId, StringComparison.Ordinal);
        }

        internal static bool IsTravelling => HasSnapshot &&
            string.Equals(current.phase, "travelling", StringComparison.OrdinalIgnoreCase);

        internal static string CurrentStationId => current?.currentStationId ?? string.Empty;

        internal static DLWMiranVisitRuntime Create(RectTransform worldRoot)
        {
            if (worldRoot == null) return null;
            DLWMiranVisitRuntime existing = worldRoot.GetComponent<DLWMiranVisitRuntime>();
            if (existing != null) return existing;
            DLWMiranVisitRuntime runtime = worldRoot.gameObject.AddComponent<DLWMiranVisitRuntime>();
            runtime.world = worldRoot;
            return runtime;
        }

        private void OnEnable()
        {
            owner = this;
            ClearIfWrongSession();
            StartCoroutine(PollLoop());
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            requestRunning = false;
            if (marker != null) marker.SetActive(false);
        }

        private void OnDestroy()
        {
            if (marker != null) Destroy(marker);
            if (owner != this) return;
            owner = null;
            current = null;
            currentSession = null;
            snapshotExpiresAt = 0f;
            Changed?.Invoke(null);
        }

        private IEnumerator PollLoop()
        {
            while (true)
            {
                yield return Refresh();
                yield return new WaitForSecondsRealtime(NextPollDelay());
            }
        }

        private static float NextPollDelay()
        {
            // The normal cadence remains ten seconds.  A short server-provided
            // remainder schedules one extra request just after dock/departure.
            if (current == null || current.remainingSeconds <= 0f || current.remainingSeconds >= PollSeconds)
                return PollSeconds;
            return Mathf.Max(.25f, current.remainingSeconds + .15f);
        }

        private IEnumerator Refresh()
        {
            if (requestRunning) yield break;
            string requestSession = ProfileService.GetCurrentSessionToken();
            if (string.IsNullOrEmpty(requestSession)) { ClearSnapshot(); yield break; }
            requestRunning = true;
            using UnityWebRequest request = UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, Endpoint));
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, requestSession);
            request.timeout = 8;
            yield return request.SendWebRequest();
            requestRunning = false;
            if (requestSession != ProfileService.GetCurrentSessionToken()) { ClearSnapshot(); yield break; }
            if (BackendEndpoints.RequestFailed(request)) yield break;
            VisitDto received = null;
            try { received = JsonUtility.FromJson<VisitDto>(request.downloadHandler.text); }
            catch (ArgumentException) { }
            if (received == null || !received.success) yield break;
            bool docked = (string.Equals(received.phase, "docked", StringComparison.OrdinalIgnoreCase) || string.Equals(received.phase, "repairing", StringComparison.OrdinalIgnoreCase)) &&
                !string.IsNullOrEmpty(received.currentStationId);
            bool travelling = string.Equals(received.phase, "travelling", StringComparison.OrdinalIgnoreCase) &&
                string.IsNullOrEmpty(received.currentStationId) && !string.IsNullOrEmpty(received.fromStationId) &&
                !string.IsNullOrEmpty(received.toStationId);
            if (!docked && !travelling) { ClearSnapshot(); yield break; }
            current = received;
            currentSession = requestSession;
            snapshotExpiresAt = Time.unscaledTime + Mathf.Max(.25f, received.remainingSeconds + .25f);
            ApplyMarker();
            Changed?.Invoke(current);
        }

        private void ApplyMarker()
        {
            if (world == null) { HideMarker(); return; }
            if (IsTravelling)
            {
                RectTransform from = FindStation(current.fromStationId);
                RectTransform to = FindStation(current.toStationId);
                if (from == null || to == null) { HideMarker(); return; }
                flightFrom = from;
                flightTo = to;
                EnsureMarker();
                Image image = marker.GetComponent<Image>();
                image.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_slums_scrap_capsule_v4");
                image.preserveAspect = true;
                if (marker.transform.parent != world) marker.transform.SetParent(world, false);
                RectTransform rect = marker.transform as RectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
                rect.pivot = new Vector2(.5f, .5f);
                rect.sizeDelta = DLWPlayerCapsuleController.StandardCapsuleWorldSize;
                string route = GameLocalization.Format("dlw.lastlight.fox.flight_route",
                    DLWMissingChildQuest.SlumsStationTitle(current.fromStationId),
                    DLWMissingChildQuest.SlumsStationTitle(current.toStationId));
                if (flightInteraction == null)
                    flightInteraction = DLWWorldInteractionTarget.Attach(rect,DLWInteractionTargetKind.Npc,
                        "miran-travelling",GameLocalization.Text("dlw.slums.miran.name"),route,
                        rect.sizeDelta + new Vector2(28f,28f),description:route);
                flightInteraction.UpdateIdentity(GameLocalization.Text("dlw.slums.miran.name"),route);
                flightInteraction.UpdateDetails("",route);
                observedAt = Time.unscaledTime;
                observedTravelSeconds = current.travelSeconds > 0f ? current.travelSeconds : 30f;
                observedRemainingSeconds = Mathf.Clamp(current.remainingSeconds, 0f, observedTravelSeconds);
                UpdateTravellingMarker();
                marker.SetActive(true);
                return;
            }
            // Docked Miran is represented by the station contact card, never by a
            // duplicate portrait floating above the world object.
            HideMarker();
        }

        private void Update()
        {
            if (!HasSnapshot)
            {
                ClearSnapshot();
                return;
            }
            if (marker != null && marker.activeSelf && IsTravelling)
                UpdateTravellingMarker();
        }

        private void UpdateTravellingMarker()
        {
            if (marker == null || world == null || current == null) return;
            RectTransform from = flightFrom;
            RectTransform to = flightTo;
            if (from == null || to == null) { HideMarker(); return; }
            // Travel remains server-authoritative: the response duration turns
            // the server's remainingSeconds into an in-between position.
            float remaining = Mathf.Max(0f, observedRemainingSeconds - (Time.unscaledTime - observedAt));
            float progress = 1f - Mathf.Clamp01(remaining / observedTravelSeconds);
            Vector2 start = world.InverseTransformPoint(from.position);
            Vector2 end = world.InverseTransformPoint(to.position);
            Vector2 position = Vector2.Lerp(start, end, progress);
            RectTransform rect = marker.transform as RectTransform;
            rect.anchoredPosition = position;
            Vector2 direction = end - start;
            if (direction.sqrMagnitude > .1f)
                rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
        }

        private RectTransform FindStation(string stationId)
        {
            foreach (RectTransform item in world.GetComponentsInChildren<RectTransform>(true))
                if (item.name == stationId) return item;
            return null;
        }

        private void EnsureMarker()
        {
            if (marker != null) return;
            marker = new GameObject("MiranVisitNpc", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            Image portrait = marker.GetComponent<Image>();
            portrait.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_slums_scrap_capsule_v4");
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;
            (marker.transform as RectTransform).sizeDelta = DLWPlayerCapsuleController.StandardCapsuleWorldSize;
            DLWScrapCapsuleV33Visual.TryCreate(marker.transform as RectTransform, portrait);
        }

        private void HideMarker()
        {
            if (marker != null) marker.SetActive(false);
        }

        private void ClearIfWrongSession()
        {
            if (current != null && currentSession != ProfileService.GetCurrentSessionToken()) ClearSnapshot();
        }

        private void ClearSnapshot()
        {
            bool hadSnapshot = current != null;
            current = null;
            currentSession = null;
            snapshotExpiresAt = 0f;
            HideMarker();
            if (hadSnapshot) Changed?.Invoke(null);
        }
    }
    internal sealed class DLWMiranContactPresence : MonoBehaviour
    {
        private Button card;
        private System.Func<Transform> resolveDialogue;
        internal void Configure(Button source, System.Func<Transform> findDialogue) { card = source; resolveDialogue = findDialogue; Refresh(); }
        private void Update() => Refresh();
        private void Refresh()
        {
            bool present = DLWMiranVisitRuntime.IsAtStation("SlumsHive03");
            if (card != null && card.gameObject.activeSelf != present) card.gameObject.SetActive(present);
            if (!present && resolveDialogue?.Invoke() is Transform dialogue)
            { dialogue.gameObject.SetActive(false); Destroy(dialogue.gameObject); }
        }
    }

}
