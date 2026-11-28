using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWFuelStationStatusLabel : MonoBehaviour
    {
        private TMP_Text label;
        private string baseTitle;
        private int offlineCapacity;
        private float nextRefreshAt;

        internal void Configure(TMP_Text target, string title, int capacity)
        {
            label = target;
            baseTitle = title;
            offlineCapacity = Mathf.Max(1, capacity);
            Refresh();
        }

        private void Update()
        {
            if (Time.unscaledTime < nextRefreshAt) return;
            nextRefreshAt = Time.unscaledTime + 0.25f;
            Refresh();
        }

        private void Refresh()
        {
            if (label == null) return;
            int amount = 0;
            int capacity = offlineCapacity;
            string transport = "ТРАНСПОРТ ГОТОВИТСЯ К РЕЙСУ";
            if (DLWOnlineFuelStationRuntime.HasServerState && DLWOnlineFuelStationRuntime.Current != null)
            {
                DLWOnlineFuelStationSnapshot state = DLWOnlineFuelStationRuntime.Current;
                amount = state.ReserveAmount;
                capacity = state.ReserveCapacity;
                transport = amount >= capacity ? "«АРТЕРИЯ» ВНУТРИ СТАНЦИИ" : "«АРТЕРИЯ» ПОПОЛНЯЕТ РЕЗЕРВ";
            }
            label.text = baseTitle + "\nТОПЛИВО  " + amount.ToString("N0") + " / " +
                capacity.ToString("N0") + "  ·  " + transport;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWFuelDistributionSceneRuntime : MonoBehaviour
    {
        private const string SpritePath = "DynastyLegacy/dlw_imperial_fuel_transport_artery_v1";
        private const string RationTransportSpritePath = "DynastyLegacy/dlw_imperial_ration_transport_v1";
        private const string ResourceCargoSpritePath = "DynastyLegacy/dlw_resource_cargo_ship_v1";
        private const string SolarisDroneSpritePath = "DynastyLegacy/dlw_solaris_emergency_logistics_drone_v1";
        private const string ShadowsDroneSpritePath = "DynastyLegacy/dlw_eternal_shadows_emergency_logistics_drone_v1";
        private const float SideX = 5350f;
        private const float VerticalY = 3270f;

        private sealed class Visual
        {
            internal RectTransform Root;
            internal Image Body;
            internal DLWPatrolEngineTrailGraphic Trail;
            internal TMP_Text Label;
            internal Vector2 SmoothVelocity;
            internal float TurnVelocity;
            internal bool InView = true;
            internal string ShownCallsign;
            internal int ShownAmount = -1, ShownCapacity = -1;
        }

        private readonly Dictionary<int, Visual> visuals = new Dictionary<int, Visual>();
        private readonly HashSet<int> activeShipIds = new HashSet<int>();
        private readonly List<int> staleShipIds = new List<int>();
        private RectTransform worldRoot;
        private RectTransform layer;
        private Sprite sprite;
        private Sprite rationTransportSprite;
        private Sprite resourceCargoSprite;
        private Sprite solarisDroneSprite;
        private Sprite shadowsDroneSprite;
        private string sceneName;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Ensure(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Ensure(scene);

        private static void Ensure(Scene scene)
        {
            if (!IsRouteScene(scene.name) ||
                FindAnyObjectByType<DLWFuelDistributionSceneRuntime>(FindObjectsInactive.Include) != null)
                return;
            GameObject host = new GameObject("DLWFuelDistributionRuntime");
            SceneManager.MoveGameObjectToScene(host, scene);
            host.AddComponent<DLWFuelDistributionSceneRuntime>();
        }

        private static bool IsRouteScene(string candidate)
        {
            return DynastyOrbitCatalog.TryResolveOnlineNode(candidate,
                PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey, string.Empty), out _);
        }

        private void Start()
        {
            sceneName = gameObject.scene.name;
            sprite = global::DownloadedResources.Load<Sprite>(SpritePath);
            rationTransportSprite = global::DownloadedResources.Load<Sprite>(RationTransportSpritePath);
            resourceCargoSprite = global::DownloadedResources.Load<Sprite>(ResourceCargoSpritePath);
            StartCoroutine(FindWorldRoot());
        }

        private IEnumerator FindWorldRoot()
        {
            for (int attempt = 0; attempt < 180 && worldRoot == null; attempt++)
            {
                RectTransform[] candidates = Resources.FindObjectsOfTypeAll<RectTransform>();
                for (int i = 0; i < candidates.Length; i++)
                {
                    RectTransform candidate = candidates[i];
                    if (candidate != null && candidate.name == "WorldObjects" &&
                        candidate.gameObject.scene == gameObject.scene)
                    {
                        worldRoot = candidate;
                        break;
                    }
                }
                if (worldRoot == null) yield return null;
            }
            if (worldRoot != null)
            {
                layer = new GameObject("FuelTransportLayer", typeof(RectTransform)).GetComponent<RectTransform>();
                layer.SetParent(worldRoot, false);
                Stretch(layer);
                layer.SetAsLastSibling();
            }
        }

        private void Update()
        {
            if (worldRoot == null || layer == null || sprite == null) return;
            activeShipIds.Clear();
            foreach (DLWOnlineFuelTransportSnapshot state in DLWOnlineFuelTransportRuntime.All)
            {
                if (state == null || state.ShipId == 803 || state.HomeLocationId == "8" ||
                    (state.ShipId >= 1600 && state.ShipId <= 1602) ||
                    state.ShipId == 3116 || state.HomeStationId == "construction-materials-storage-3" ||
                    !state.Visible || !IsCurrentLocation(state.LocationId)) continue;
                activeShipIds.Add(state.ShipId);
                visuals.TryGetValue(state.ShipId, out Visual visual);
                Vector2 currentPosition = PresentationPosition(state);
                bool inView = DLWWorldViewBudget.IsVisible(layer, currentPosition,
                    new Vector2(150f, 230f), visual?.InView == true);
                if (visual == null)
                {
                    if (!inView) continue;
                    visual = CreateVisual(state);
                    visuals[state.ShipId] = visual;
                }
                if (visual.InView != inView)
                {
                    visual.Root.gameObject.SetActive(inView);
                    visual.Label.gameObject.SetActive(inView);
                    visual.InView = inView;
                    if (inView) { visual.Root.anchoredPosition = currentPosition; visual.SmoothVelocity = Vector2.zero; }
                }
                if (!inView) continue;
                UpdateVisual(visual, state);
            }
            staleShipIds.Clear();
            foreach (KeyValuePair<int, Visual> pair in visuals)
            {
                if (!activeShipIds.Contains(pair.Key)) staleShipIds.Add(pair.Key);
            }
            for (int i = 0; i < staleShipIds.Count; i++)
            {
                Visual stale = visuals[staleShipIds[i]];
                Destroy(stale.Label.gameObject);
                Destroy(stale.Root.gameObject);
                visuals.Remove(staleShipIds[i]);
            }
        }

        private Vector2 PresentationPosition(DLWOnlineFuelTransportSnapshot state)
        {
            if (state.IsAuthoritativeNpc)
            {
                float age = Mathf.Clamp((float)(DLWImperialWorldClock.UtcNowSeconds - state.LastMovementUnix), 0f, 1.25f);
                return state.Position + state.Velocity * age;
            }
            GetRoute(state, out Vector2 start, out Vector2 end);
            double duration = Math.Max(1d, state.RouteEndsUnix - state.RouteStartedUnix);
            float progress = state.RouteEndsUnix <= 0 ? 0f : Mathf.Clamp01((float)
                ((DLWImperialWorldClock.UtcNowSeconds - state.RouteStartedUnix) / duration));
            return Vector2.Lerp(start, end, progress);
        }

        private bool IsCurrentLocation(string locationId)
        {
            if (string.IsNullOrWhiteSpace(locationId)) return false;
            string authoritativeLocationId = DLWOnlineWorldRuntime.CurrentLocationId;
            if (!string.IsNullOrWhiteSpace(authoritativeLocationId))
                return string.Equals(authoritativeLocationId, locationId, StringComparison.Ordinal);
            string preferredLocationId = PlayerPrefs.GetString(
                DynastyOrbitCatalog.SelectedEntryNodeKey, string.Empty);
            return DynastyOrbitCatalog.TryResolveOnlineNode(sceneName, preferredLocationId,
                       out DynastyOrbitNodeDefinition node) &&
                   string.Equals(node.LocationId, locationId, StringComparison.Ordinal);
        }

        private Visual CreateVisual(DLWOnlineFuelTransportSnapshot state)
        {
            bool emergencyDrone = state.IsEmergencyLogisticsDrone;
            bool shadowDrone = emergencyDrone && state.FactionId == "eternal_shadows_union";
            RectTransform root = new GameObject("FuelTransport_" + state.ShipId,
                typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(layer, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = emergencyDrone ? new Vector2(116f, 128f) : new Vector2(205f, 330f);
            if (state.IsAuthoritativeNpc)
            {
                root.anchoredPosition = state.Position;
                root.localEulerAngles = new Vector3(0f, 0f, state.Angle);
            }

            RectTransform trailRect = new GameObject("EngineTrail", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(DLWPatrolEngineTrailGraphic)).GetComponent<RectTransform>();
            trailRect.SetParent(root, false);
            trailRect.anchorMin = trailRect.anchorMax = new Vector2(0.5f, 0f);
            trailRect.pivot = new Vector2(0.5f, 1f);
            trailRect.anchoredPosition = new Vector2(0f, 18f);
            DLWPatrolEngineTrailGraphic trail = trailRect.GetComponent<DLWPatrolEngineTrailGraphic>();
            trail.raycastTarget = false;
            trail.color = new Color(0.16f, 0.86f, 1f, 0f);

            Image body = new GameObject("Body", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image)).GetComponent<Image>();
            body.transform.SetParent(root, false);
            Stretch(body.rectTransform);
            body.sprite = emergencyDrone
                ? (shadowDrone ? (shadowsDroneSprite ??= global::DownloadedResources.Load<Sprite>(ShadowsDroneSpritePath))
                    : (solarisDroneSprite ??= global::DownloadedResources.Load<Sprite>(SolarisDroneSpritePath))) ?? sprite
                : state.Callsign == "Провиант" && rationTransportSprite != null
                ? rationTransportSprite
                : (state.Callsign == "Проводник" || state.Callsign == "Сборщик" ||
                    state.Callsign == "Стекловоз") && resourceCargoSprite != null
                    ? resourceCargoSprite : sprite;
            body.preserveAspect = true;
            body.raycastTarget = false;

            bool imperialResourceCargo = !emergencyDrone && state.FactionId == "empire" &&
                resourceCargoSprite != null && body.sprite == resourceCargoSprite;
            if (imperialResourceCargo)
            {
                DLWImperialCargoV12Visual cargoVisual = DLWImperialCargoV12Visual.TryCreate(root, body);
                if (cargoVisual != null)
                    trail.enabled = false;
            }

            bool freeMeridian = state.FactionId == "free_meridian";
            bool medicalRescue = state.ShipId == 4101;
            bool clinicalTransport = state.ShipId == 4102;
            string captain = string.IsNullOrWhiteSpace(state.CaptainName)
                ? string.Empty : " Капитан: " + state.CaptainName + ".";
            DLWWorldInteractionTarget target = DLWWorldInteractionTarget.Attach(root, DLWInteractionTargetKind.Npc,
                (emergencyDrone ? "emergency-logistics-drone-" :
                    freeMeridian ? "free-meridian-transport-" : "imperial-transport-") + state.ShipId,
                (emergencyDrone ? "АВАРИЙНЫЙ ДРОН «" : freeMeridian ? "ЧЕЛНОК МЕРИДИАНА «" : medicalRescue ? "МЕДИЦИНСКИЙ ЧЕЛНОК «" :
                    clinicalTransport ? "КЛИНИЧЕСКИЙ ТРАНСПОРТ «" : "ТРАНСПОРТ «") + state.Callsign + "»",
                emergencyDrone ? (shadowDrone ? "СОЮЗ ВЕЧНЫХ ТЕНЕЙ" : "ИМПЕРИЯ СОЛАРИС") :
                    freeMeridian ? "ВОЛЬНЫЙ МЕРИДИАН" : medicalRescue ? "ИМПЕРСКАЯ СЛУЖБА СПАСЕНИЯ" :
                    clinicalTransport ? "ИМПЕРСКИЙ ВОЕННЫЙ ЛАЗАРЕТ" : "СЛУЖБА СНАБЖЕНИЯ",
                emergencyDrone ? new Vector2(135f, 150f) : new Vector2(245f, 350f), null,
                    emergencyDrone ? "Автономный грузовой дрон" : freeMeridian ? "Торговый грузовой челнок" :
                    medicalRescue ? "Капсульно-медицинский спасатель" :
                    clinicalTransport ? "Транспорт пациентов" : "Грузовой транспорт",
                (medicalRescue ? "Физически разыскивает отключённые капсулы, буксирует их в медицинский док и ждёт снабжения лечения."
                    : clinicalTransport ? "Физически забирает травмированных жителей, доставляет их в лазарет и возвращается только по существующим маршрутам."
                    : "Перевозка грузов между производственными станциями и резервами.") + captain);
            if (!emergencyDrone && state.FactionId == "empire")
                DLWImperialNpcProfile.RegisterTransport(target, state.ShipId, "Грузовой транспорт");
            if (freeMeridian && !string.IsNullOrWhiteSpace(state.CaptainId))
                target.SetPersistentNpc(state.CaptainId);

            TMP_Text label = CreateText(layer, "FuelTransportLabel", string.Empty);
            label.gameObject.AddComponent<DLWHiveLabelFollower>().Configure(root, new Vector2(0f, emergencyDrone ? -83f : -188f));
            root.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero,
                emergencyDrone ? new Vector2(44f, 48f) : new Vector2(68f, 118f));
            if (state.ShipId == 3901 || state.ShipId == 323609 ||
                (state.ShipId >= 4001 && state.ShipId <= 4099))
            {
                int combatEntityId = state.ShipId == 3901 ? 38901 :
                    state.ShipId == 323609 ? 38909 : 39010 + (state.ShipId - 4000);
                DLWImperialExpeditionCombatEntity combat = root.gameObject
                    .AddComponent<DLWImperialExpeditionCombatEntity>().Configure(combatEntityId);
                combat.ApplySnapshot(state.Health, state.MaximumHealth);
            }
            DLWPlayerCapsuleController player = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            player?.RefreshObstacles();
            if (player != null) player.transform.SetAsLastSibling();
            return new Visual { Root = root, Body = body, Trail = trail, Label = label };
        }

        private void UpdateVisual(Visual visual, DLWOnlineFuelTransportSnapshot state)
        {
            visual.Root.GetComponent<DLWImperialExpeditionCombatEntity>()?.ApplySnapshot(state.Health, state.MaximumHealth);
            Vector2 direction;
            if (state.IsAuthoritativeNpc)
            {
                float snapshotAge = Mathf.Clamp((float)(DLWImperialWorldClock.UtcNowSeconds -
                    state.LastMovementUnix), 0f, 1.25f);
                Vector2 predicted = state.Position + state.Velocity * snapshotAge;
                visual.Root.anchoredPosition = Vector2.SmoothDamp(visual.Root.anchoredPosition,
                    predicted, ref visual.SmoothVelocity, 0.22f, 900f, Time.unscaledDeltaTime);
                float angle = Mathf.SmoothDampAngle(visual.Root.localEulerAngles.z, state.Angle,
                    ref visual.TurnVelocity, 0.18f, 160f, Time.unscaledDeltaTime);
                visual.Root.localEulerAngles = new Vector3(0f, 0f, angle);
                direction = state.Velocity;
            }
            else
            {
                GetRoute(state, out Vector2 start, out Vector2 end);
                double duration = Math.Max(1d, state.RouteEndsUnix - state.RouteStartedUnix);
                float progress = state.RouteEndsUnix <= 0 ? 0f : Mathf.Clamp01((float)
                    ((DLWImperialWorldClock.UtcNowSeconds - state.RouteStartedUnix) / duration));
                visual.Root.anchoredPosition = Vector2.Lerp(start, end, progress);
                direction = end - start;
                if (direction.sqrMagnitude > 1f)
                    visual.Root.localEulerAngles = new Vector3(0f, 0f,
                        Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
            }
            bool moving = state.Status == "in_transit" && direction.sqrMagnitude > 1f;
            visual.Trail.SetThrust(moving ? 0.72f : 0f);
            if (visual.ShownCallsign == state.Callsign && visual.ShownAmount == state.CargoAmount &&
                visual.ShownCapacity == state.CargoCapacity) return;
            visual.ShownCallsign = state.Callsign;
            visual.ShownAmount = state.CargoAmount; visual.ShownCapacity = state.CargoCapacity;
            string displayCallsign = string.IsNullOrWhiteSpace(state.Callsign)
                ? (state.IsEmergencyLogisticsDrone ? "АВАРИЙНЫЙ ДРОН" : "ГРУЗОВИК") : state.Callsign;
            if (displayCallsign == "Артерия" && (state.HomeLocationId == "17" || state.HomeLocationId == "20"))
                displayCallsign += "-" + state.HomeLocationId;
            string cargoName = state.IsEmergencyLogisticsDrone ? "ГРУЗА" : state.Callsign == "Дыхание" ? "ВОДЫ" :
                state.Callsign == "Атмосфера" ? "КИСЛОРОДА" :
                state.Callsign == "Катализатор" ? "КЛАТРАТА" :
                state.Callsign == "Провиант" ? "СНАБЖЕНИЯ" :
                state.Callsign == "Проводник" ? "МАТЕРИАЛОВ" :
                state.Callsign == "Сборщик" ? "КОМПОНЕНТОВ" :
                state.Callsign == "Стекловоз" ? "СТЕКЛА" : "ТОПЛИВА";
            visual.Label.text = "«" + displayCallsign.ToUpperInvariant() + "» · " +
                state.CargoAmount.ToString("N0") + " / " + state.CargoCapacity.ToString("N0") + " " + cargoName;
            visual.Label.color = state.CargoAmount > 0
                ? new Color(1f, 0.63f, 0.18f, 1f) : new Color(0.35f, 0.86f, 1f, 1f);
        }

        private void GetRoute(DLWOnlineFuelTransportSnapshot state, out Vector2 start, out Vector2 end)
        {
            string stage = state.RouteStage;
            if (sceneName == DynastyDistrictCatalog.ImperialStorageScene)
            {
                Vector2 ring = Ring(DynastyDistrictCatalog.CraftsmenDistrictScene, new Vector2(0f, -VerticalY));
                Vector2 dock = DLWImperialStorageWorldCatalog.FuelReserveDockPosition +
                    (state.HomeLocationId == "17" ? new Vector2(-210f, 0f) : new Vector2(210f, 0f));
                if (stage == "waiting_storage")
                {
                    start = dock;
                    end = dock;
                    return;
                }
                start = ring;
                end = dock;
                return;
            }
            if (sceneName == DynastyDistrictCatalog.CraftsmenDistrictScene)
            {
                Vector2 guard = Ring(DynastyDistrictCatalog.GateGuardScene, new Vector2(SideX, 0f));
                Vector2 storage = Ring(DynastyDistrictCatalog.ImperialStorageScene, new Vector2(0f, VerticalY));
                bool returning = stage == "return_craftsmen";
                start = returning ? storage : guard;
                end = returning ? guard : storage;
                return;
            }
            if (sceneName == DynastyDistrictCatalog.GateGuardScene)
            {
                Vector2 port = Ring(DynastyDistrictCatalog.DocksScene, new Vector2(0f, -VerticalY));
                Vector2 craftsmen = Ring(DynastyDistrictCatalog.CraftsmenDistrictScene, new Vector2(-SideX, 0f));
                start = stage == "return_right_guard" ? craftsmen : port;
                end = start == craftsmen ? port : craftsmen;
                return;
            }
            if (sceneName == DynastyDistrictCatalog.DocksScene)
            {
                Vector2 station = StaticObjectPosition("ImperialSpaceportFuelStation", Vector2.zero);
                Vector2 capital = Ring(DynastyDistrictCatalog.PlanetarySpaceportScene, new Vector2(0f, -VerticalY));
                Vector2 guard = Ring(DynastyDistrictCatalog.GateGuardScene, new Vector2(SideX, 0f));
                if (state.HomeLocationId == "17" &&
                    (stage == "departing_station" || stage == "unloading_station" || stage == "return_station"))
                {
                    if (stage == "departing_station") { start = station; end = guard; }
                    else if (stage == "return_station") { start = guard; end = station; }
                    else { start = station; end = station; }
                    return;
                }
                start = stage == "return_imperial_port" ? guard : capital;
                end = stage == "return_imperial_port" ? capital : guard;
                return;
            }
            Vector2 capitalStation = StaticObjectPosition("CapitalPublicFuelStation",
                new Vector2(2550f, -2050f));
            Vector2 portRing = Ring(DynastyDistrictCatalog.DocksScene, new Vector2(0f, VerticalY));
            start = stage == "departing_station" ? capitalStation : portRing;
            end = stage == "departing_station" ? portRing : capitalStation;
        }

        private Vector2 Ring(string destinationScene, Vector2 fallback)
        {
            RectTransform ring = worldRoot.Find("TransitTo_" + destinationScene) as RectTransform;
            return ring != null ? ring.anchoredPosition : fallback;
        }

        private Vector2 StaticObjectPosition(string objectName, Vector2 fallback)
        {
            RectTransform rect = worldRoot != null ? worldRoot.Find(objectName) as RectTransform : null;
            return rect != null ? rect.anchoredPosition : fallback;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value)
        {
            TextMeshProUGUI text = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            text.text = value;
            text.fontSize = 12f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = text.rectTransform.pivot =
                new Vector2(0.5f, 0.5f);
            text.rectTransform.sizeDelta = new Vector2(540f, 38f);
            MainLobbyButtonStyle.ApplyFont(text);
            DLWPhoneHudStyle.LegacyText(text); return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
