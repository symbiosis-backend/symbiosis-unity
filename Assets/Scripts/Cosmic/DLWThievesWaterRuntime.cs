using System;
using System.Collections;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Independent guild freighter; presentation reads persisted server state only.
    internal sealed class DLWThievesWaterRuntime : MonoBehaviour
    {
        [Serializable] internal sealed class Point { public float x, y; internal Vector2 Value => new Vector2(x,y); }
        [Serializable] internal sealed class Cargo { public string resourceId; public int amount; }
        [Serializable] internal sealed class Pilot { public bool talkable; }
        [Serializable] internal sealed class StaffMember
        {
            public string id, name, role;
            public bool talkable;
        }
        [Serializable] internal sealed class Ship
        {
            public string hullInstanceId, definitionId, spriteResourcePath;
            public float health, maximumHealth, maximumSpeed;
            public int cargoSlots, cargoSlotCapacity, cargoCapacity;
            public Cargo cargo;
        }
        [Serializable] internal sealed class Warehouse { public int amount, capacity, reservedInTransit, target; }
        [Serializable] internal sealed class State
        {
            public bool success, intersectorTravel;
            public string phase, routeStage, currentLocationId, currentStationId, fromLocationId, toLocationId, renderMode;
            public float remainingSeconds, phaseDurationSeconds;
            public long phaseStartedAtUnix, phaseEndsAtUnix;
            public Point position, positionFrom, positionTo;
            public Ship ship;
            public Pilot pilot;
            public StaffMember[] staff;
            public Warehouse warehouse, rawWarehouse, waterWarehouse;
            public Production production;
        }
        [Serializable] internal sealed class Production
        { public string phase, blockedReason; public float remainingSeconds; public int batchInput, batchOutput, batchSeconds; }
        private static State state;
        private static string session;
        private static float expires;
        private static string lastRequestSession;
        private static bool requestInFlight, lastRequestFailed, refreshRequested;
        private const float SnapshotTtlSeconds = 15f;
        private const string HomeStationId = "ThievesGuildStation";
        private const string HomeLocationId = "34";
        private const string RenTarId = "thieves-water-hauler-ren-tar";
        private const string LinaVossId = "thieves-water-operator-lina-voss";
        internal static State Current => session == ProfileService.GetCurrentSessionToken() && Time.unscaledTime <= expires ? state : null;
        // Kept for existing callers; never expose an expired snapshot to world presentation.
        internal static State LastKnown => Current;
        internal static bool IsHome => IsStaffPresent(RenTarId) && CanTalkTo(RenTarId);
        private RectTransform world, marker, homeStation;
        private DLWBoboFreighterV29Visual freighterVisual;
        private string location;
        private static float observedAt;
        internal static float SnapshotAge => Mathf.Max(0f, Time.unscaledTime - observedAt);
        internal static string DataStatusText
        {
            get
            {
                string token = ProfileService.GetCurrentSessionToken();
                if (string.IsNullOrEmpty(token) || lastRequestSession != token || requestInFlight)
                    return GameLocalization.Text("dlw.quietdrain.loading");
                if (session == token && state != null && Time.unscaledTime > expires)
                    return GameLocalization.Text("dlw.quietdrain.stale");
                return lastRequestFailed ? GameLocalization.Text("dlw.quietdrain.error") :
                    GameLocalization.Text("dlw.quietdrain.loading");
            }
        }
        internal static string RetryText => GameLocalization.Text("dlw.quietdrain.retry");
        internal static void RequestRefresh() { refreshRequested = true; }
        internal static bool IsStaffPresent(string id)
        {
            State snapshot = Current;
            if (snapshot == null || string.IsNullOrEmpty(id)) return false;
            if (FindStaff(snapshot, id) == null) return false;
            if (id == RenTarId)
                return snapshot.currentStationId == HomeStationId && snapshot.currentLocationId == HomeLocationId;
            if (id == LinaVossId) return true;
            return true;
        }
        internal static bool CanTalkTo(string id)
        {
            State snapshot = Current;
            StaffMember member = FindStaff(snapshot, id);
            return member != null && IsStaffPresent(id) && member.talkable;
        }
        internal static string StaffStatusText(string id)
        {
            if (!IsStaffPresent(id)) return GameLocalization.Text("dlw.quietdrain.away");
            return CanTalkTo(id) ? string.Empty : GameLocalization.Text("dlw.quietdrain.busy");
        }
        internal static string ProductionStatusText(State value)
        {
            Production production = value?.production;
            if (production == null) return DataStatusText;
            if (production.phase == "processing")
                return GameLocalization.Format("dlw.quietdrain.production_active",
                    Mathf.CeilToInt(Mathf.Max(0f, production.remainingSeconds - SnapshotAge)));
            if (production.blockedReason == "awaiting_water_ice")
                return GameLocalization.Text("dlw.quietdrain.production_waiting_input");
            if (production.blockedReason == "water_warehouse_full")
                return GameLocalization.Text("dlw.quietdrain.production_waiting_space");
            return string.IsNullOrEmpty(production.blockedReason) ?
                GameLocalization.Text("dlw.quietdrain.production_idle") :
                GameLocalization.Text("dlw.quietdrain.production_blocked");
        }
        private static StaffMember FindStaff(State snapshot, string id)
        {
            if (snapshot?.staff == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < snapshot.staff.Length; i++)
                if (snapshot.staff[i] != null && snapshot.staff[i].id == id) return snapshot.staff[i];
            return null;
        }
        private DLWWorldInteractionTarget interaction;
        internal static void Create(RectTransform root, string locationId)
        {
            if (root == null || root.GetComponent<DLWThievesWaterRuntime>() != null) return;
            var runtime = root.gameObject.AddComponent<DLWThievesWaterRuntime>();
            runtime.world = root;
            runtime.location = locationId;
        }
        private IEnumerator Start()
        {
            while (true)
            {
                string token = ProfileService.GetCurrentSessionToken();
                if (!string.IsNullOrEmpty(token))
                {
                    if (session != token) state = null;
                    lastRequestSession = token;
                    requestInFlight = true;
                    using var request = UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                        "/dynasty/world/thieves-guild/water"));
                    BackendEndpoints.ApplyClientVersionHeaders(request);
                    ProfileService.ApplySessionAuthorization(request, token);
                    request.timeout = 8;
                    yield return request.SendWebRequest();
                    if (token == ProfileService.GetCurrentSessionToken())
                    {
                        requestInFlight = false;
                        State response = null;
                        if (!BackendEndpoints.RequestFailed(request))
                            try { response = JsonUtility.FromJson<State>(request.downloadHandler.text); } catch (ArgumentException) { }
                        if (response?.success == true && response.ship != null && response.rawWarehouse != null)
                        {
                            state = response; session = token; observedAt = Time.unscaledTime;
                            expires = observedAt + SnapshotTtlSeconds; lastRequestFailed = false;
                        }
                        else lastRequestFailed = true;
                    }
                }
                float delay = Current?.phase == "travelling" ? 1f : 5f;
                if (Current != null && Current.remainingSeconds > 0f) delay = Mathf.Min(delay, Current.remainingSeconds + .1f);
                if (Current?.production?.remainingSeconds > 0f) delay = Mathf.Min(delay, Current.production.remainingSeconds + .1f);
                float until = Time.unscaledTime + Mathf.Max(.25f,delay);
                while (!refreshRequested && Time.unscaledTime < until) yield return null;
                refreshRequested = false;
            }
        }
        internal static string StatusText(State value)
        {
            if (value == null) return GameLocalization.Text("dlw.home.activity.loading");
            string key = value.phase == "travelling" ? "flight" : value.phase == "repairing" ? "repair" :
                value.phase == "loading" ? "loading" : value.phase == "unloading" ? "unloading" : "home";
            return GameLocalization.Text("dlw.guildwater.status." + key);
        }
        internal static string ShipText(State value)
        {
            if (value?.ship == null) return GameLocalization.Text("dlw.home.activity.loading");
            return GameLocalization.Format("dlw.lastlight.freighter.stats", value.ship.health.ToString("0"),
                value.ship.maximumHealth.ToString("0"), value.ship.maximumSpeed.ToString("0"),
                value.ship.cargoSlots, value.ship.cargo?.amount ?? 0, value.ship.cargoCapacity);
        }
        private void Update()
        {
            State value = Current;
            bool visible = value != null && value.currentLocationId == location && !value.intersectorTravel &&
                value.renderMode != "sector_gate_hop";
            if (!visible) { if (marker != null) marker.gameObject.SetActive(false); return; }
            if (marker == null)
            {
                marker = new GameObject("ThievesWaterFreighter",typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();
                marker.SetParent(world,false);
                marker.anchorMin = marker.anchorMax = marker.pivot = new Vector2(.5f,.5f);
                marker.sizeDelta = new Vector2(154f,232f);
                var image = marker.GetComponent<Image>();
                image.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_slums_cargo_freighter_8_v1");
                image.preserveAspect = true; image.raycastTarget = false;
                freighterVisual = DLWBoboFreighterV29Visual.TryCreate(marker, image);
                interaction = DLWWorldInteractionTarget.Attach(marker,DLWInteractionTargetKind.Npc,
                    "thieves-water-hauler-ren-tar",GameLocalization.Text("dlw.guildwater.hauler"),"",new Vector2(184f,262f));
                interaction.SetPlayerCombatEligible(false);
            }
            marker.gameObject.SetActive(true);
            if (freighterVisual != null) freighterVisual.SetTravelling(value.phase == "travelling");
            Vector2 from = value.positionFrom?.Value ?? value.position?.Value ?? Vector2.zero;
            Vector2 to = value.positionTo?.Value ?? from;
            float elapsed = Mathf.Max(0f,Time.unscaledTime - observedAt);
            float fraction = value.phaseDurationSeconds > 0f ? 1f - Mathf.Clamp01((value.remainingSeconds-elapsed)/value.phaseDurationSeconds) : 0f;
            marker.anchoredPosition = Vector2.Lerp(from,to,fraction);
            if(value.phase != "travelling")
                marker.anchoredPosition = (value.position?.Value ?? to);
            Vector2 direction = to-from;
            if (direction.sqrMagnitude > 1f) marker.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg-90f);
            if (value.phase != "travelling" && value.currentLocationId == HomeLocationId &&
                value.currentStationId == HomeStationId)
            {
                if (homeStation == null)
                    homeStation = (world.Find(HomeStationId) ?? world.Find("LocationStructures/" + HomeStationId)) as RectTransform;
                if (homeStation != null)
                {
                    // Authored v68 pad centre (718.88,498.88) on a 1536x1024 source.
                    // Match the station transform and the fixed orientation used for its ship fit.
                    var pad = new Vector3(homeStation.rect.width * (718.88f / 1536f - .5f),
                        homeStation.rect.height * (.5f - 498.88f / 1024f), 0f);
                    marker.anchoredPosition = world.InverseTransformPoint(homeStation.TransformPoint(pad));
                    marker.localRotation = Quaternion.Inverse(world.rotation) * homeStation.rotation;
                }
            }
            interaction.UpdateIdentity(GameLocalization.Text("dlw.guildwater.hauler"), StatusText(value));
            interaction.UpdateDetails(GameLocalization.Text("dlw.guildwater.ship"),ShipText(value));
        }
        private void OnDisable() { if(marker != null) marker.gameObject.SetActive(false); }
        private void OnDestroy() { if(marker != null) Destroy(marker.gameObject); }
    }

    internal sealed class DLWGuildWaterPresentation : MonoBehaviour
    {
        private TMP_Text text;
        private int section;
        internal void Configure(TMP_Text label, int value) { text = label; section = value; }
        private void Update()
        {
            if (text == null) return;
            var state = DLWThievesWaterRuntime.Current;
            if (state == null)
            {
                text.text = DLWThievesWaterRuntime.DataStatusText + "\n" +
                    DLWThievesWaterRuntime.RetryText;
                return;
            }
            if (section == 0)
                text.text = GameLocalization.Text("dlw.guildwater.recipe") + "\n\n" +
                    DLWThievesWaterRuntime.ProductionStatusText(state);
            else if (section == 1)
                text.text = GameLocalization.Format("dlw.guildwater.stocks", state.rawWarehouse?.amount ?? 0,
                    state.rawWarehouse?.capacity ?? 0, state.rawWarehouse?.reservedInTransit ?? 0,
                    state.waterWarehouse?.amount ?? 0, state.waterWarehouse?.capacity ?? 0);
            else if (section == 2)
                text.text = GameLocalization.Text("dlw.guildwater.hauler") + "\n" +
                    GameLocalization.Text("dlw.guildwater.hauler_role") + "\n\n" +
                    DLWThievesWaterRuntime.StatusText(state) + "\n" + DLWThievesWaterRuntime.ShipText(state);
            else
                text.text = GameLocalization.Text("dlw.guildwater.operator") + "\n" +
                    GameLocalization.Text("dlw.guildwater.operator_role") + "\n\n" + GameLocalization.Text("dlw.guildwater.recipe");
        }
    }
}
