using System;
using System.Collections;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Presentation only: stock, HP, cargo and every route boundary belong to the server.
    internal sealed class DLWBoboTavernLogisticsRuntime : MonoBehaviour
    {
        [Serializable] internal sealed class Point { public float x, y; internal Vector2 Value => new Vector2(x,y); }
        [Serializable] internal sealed class Cargo { public string resourceId; public int amount; }
        [Serializable] internal sealed class Pilot { public bool talkable; }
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
            public Warehouse warehouse;
        }
        private static State state;
        private static string session;
        private static float expires;
        internal static State Current => session == ProfileService.GetCurrentSessionToken() && Time.unscaledTime <= expires ? state : null;
        internal static State LastKnown => session == ProfileService.GetCurrentSessionToken() ? state : null;
        internal static bool IsHome => Current?.pilot?.talkable == true && Current.currentLocationId == "34" && Current.currentStationId == "DerelictHabitat_1";
        private RectTransform world, marker;
        private DLWBoboFreighterV29Visual freighterVisual;
        private RectTransform homeTavern;
        private string location;
        private float observedAt;
        private DLWWorldInteractionTarget interaction;
        internal static void Create(RectTransform root, string locationId)
        {
            if (root == null || root.GetComponent<DLWBoboTavernLogisticsRuntime>() != null) return;
            var runtime = root.gameObject.AddComponent<DLWBoboTavernLogisticsRuntime>();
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
                    using var request = UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                        "/dynasty/world/npc-visits/bobo"));
                    BackendEndpoints.ApplyClientVersionHeaders(request);
                    ProfileService.ApplySessionAuthorization(request, token);
                    request.timeout = 8;
                    yield return request.SendWebRequest();
                    if (token == ProfileService.GetCurrentSessionToken() && !BackendEndpoints.RequestFailed(request))
                    {
                        State response = null;
                        try { response = JsonUtility.FromJson<State>(request.downloadHandler.text); } catch (ArgumentException) { }
                        if (response?.success == true && response.ship != null && response.warehouse != null)
                        {
                            state = response; session = token; observedAt = Time.unscaledTime; expires = observedAt + 15f;
                        }
                    }
                }
                float delay = Current?.phase == "travelling" ? 1f : 5f;
                if (Current != null && Current.remainingSeconds > 0f) delay = Mathf.Min(delay, Current.remainingSeconds + .1f);
                yield return new WaitForSecondsRealtime(Mathf.Max(.25f,delay));
            }
        }
        internal static string StatusText(State value)
        {
            if (value == null) return GameLocalization.Text("dlw.home.activity.loading");
            string key = value.phase == "travelling" ? "flight" : value.phase == "repairing" ? "repair" :
                value.phase == "loading" ? "loading" : value.phase == "unloading" ? "unloading" : "home";
            return GameLocalization.Text("dlw.lastlight.freighter." + key);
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
            State value = LastKnown;
            bool visible = value != null && value.currentLocationId == location && !value.intersectorTravel &&
                value.renderMode != "sector_gate_hop";
            if (!visible) { if (marker != null) marker.gameObject.SetActive(false); return; }
            if (marker == null)
            {
                marker = new GameObject("BoboTavernFreighter",typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();
                marker.SetParent(world,false);
                marker.anchorMin = marker.anchorMax = marker.pivot = new Vector2(.5f,.5f);
                marker.sizeDelta = new Vector2(154f,232f);
                var image = marker.GetComponent<Image>();
                image.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_slums_cargo_freighter_8_v1");
                image.preserveAspect = true; image.raycastTarget = false;
                freighterVisual = DLWBoboFreighterV29Visual.TryCreate(marker, image);
                interaction = DLWWorldInteractionTarget.Attach(marker,DLWInteractionTargetKind.Npc,
                    "last-light-freighter-bobo",GameLocalization.Text("dlw.lastlight.bobo.name"),"",new Vector2(184f,262f));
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
                marker.anchoredPosition = (value.position?.Value ?? to) + new Vector2(700f,-400f);
            Vector2 direction = to-from;
            if (direction.sqrMagnitude > 1f) marker.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg-90f);
            // Only the home presentation follows the new drawn pad; server travel stays authoritative.
            if (value.phase != "travelling" && value.currentLocationId == "34" &&
                value.currentStationId == DLWLastLightExteriorArt.StationId)
            {
                if (homeTavern == null)
                    homeTavern = world.Find("LocationStructures/" + DLWLastLightExteriorArt.StationId) as RectTransform;
                if (homeTavern != null)
                {
                    marker.anchoredPosition = (Vector2)world.InverseTransformPoint(
                        homeTavern.TransformPoint(DLWLastLightExteriorArt.PadLocalPosition(homeTavern)));
                    marker.localRotation = Quaternion.Inverse(world.rotation) * homeTavern.rotation;
                }
            }
            interaction.UpdateIdentity(GameLocalization.Text("dlw.lastlight.bobo.name"), StatusText(value));
            interaction.UpdateDetails(GameLocalization.Text("dlw.lastlight.freighter.name"),ShipText(value));
        }
        private void OnDisable() { if(marker != null) marker.gameObject.SetActive(false); }
        private void OnDestroy() { if(marker != null) Destroy(marker.gameObject); }
    }

    internal sealed class DLWTavernWarehousePresentation : MonoBehaviour
    {
        private TMP_Text amount, status, ship;
        internal void Configure(TMP_Text stock, TMP_Text activity, TMP_Text details) { amount=stock; status=activity; ship=details; }
        private void Update()
        {
            var current = DLWBoboTavernLogisticsRuntime.LastKnown;
            if (current?.warehouse == null) { if(amount != null) amount.text=GameLocalization.Text("dlw.home.activity.loading"); return; }
            amount.text=GameLocalization.Format("dlw.lastlight.freighter.stock",current.warehouse.amount,current.warehouse.capacity,current.warehouse.reservedInTransit);
            status.text=DLWBoboTavernLogisticsRuntime.StatusText(current) + (DLWBoboTavernLogisticsRuntime.Current == null ? " · " + GameLocalization.Text("dlw.lastlight.freighter.stale") : "");
            ship.text=DLWBoboTavernLogisticsRuntime.ShipText(current);
        }
    }
    internal sealed class DLWTavernKitchenPresentation : MonoBehaviour
    {
        [Serializable] private sealed class Kitchen { public int pantryPortions,pantryCapacity,rawWarehouseAmount,batchInput,batchOutput,batchCookSeconds,remainingSeconds; public string phase; }
        [Serializable] private sealed class Response { public bool success; public Kitchen kitchen; }
        private TMP_Text text;
        internal void Configure(TMP_Text target) { text=target; }
        private void OnEnable() => StartCoroutine(Poll());
        private void OnDisable() => StopAllCoroutines();
        private IEnumerator Poll()
        {
            while(true)
            {
                string token=ProfileService.GetCurrentSessionToken();
                if(!string.IsNullOrEmpty(token))
                {
                    using var request=UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                        "/dynasty/world/crew-tavern/orhan-meals"));
                    BackendEndpoints.ApplyClientVersionHeaders(request);
                    ProfileService.ApplySessionAuthorization(request,token);
                    request.timeout=8;
                    yield return request.SendWebRequest();
                    if(token == ProfileService.GetCurrentSessionToken() && !BackendEndpoints.RequestFailed(request))
                    {
                        Response value=null;
                        try { value=JsonUtility.FromJson<Response>(request.downloadHandler.text); } catch(ArgumentException) { }
                        if(value?.success == true && value.kitchen != null && text != null)
                        {
                            var kitchen=value.kitchen;
                            text.text=GameLocalization.Format("dlw.lastlight.kitchen.production",kitchen.batchInput,kitchen.batchOutput,
                                kitchen.batchCookSeconds,kitchen.rawWarehouseAmount,kitchen.pantryPortions,kitchen.pantryCapacity) + "\n" +
                                GameLocalization.Format("dlw.lastlight.orhan_meal.kitchen_"+kitchen.phase,kitchen.remainingSeconds,
                                    kitchen.rawWarehouseAmount,kitchen.batchInput,kitchen.batchOutput);
                        }
                    }
                }
                yield return new WaitForSecondsRealtime(3f);
            }
        }
    }

}
