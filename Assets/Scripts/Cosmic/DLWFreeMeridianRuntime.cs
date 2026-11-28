using System;
using System.Collections;
using System.Collections.Generic;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWFreeMeridianStationSnapshot
    {
        internal string EntityId, LocationId, Status;
        internal int StoredUnits, StorageCapacity;
        internal string[] ResourceIds = Array.Empty<string>();
        internal int[] Amounts = Array.Empty<int>();
    }

    internal sealed class DLWFreeMeridianCaravanSnapshot
    {
        internal int ShipId, SegmentIndex, CargoWeight, CargoCapacity;
        internal string LocationId, Status, Phase, RouteLabel, CurrentStationId, DestinationStationId;
        internal long RouteStartedUnix, RouteEndsUnix;
        internal Vector2 Position, RouteStart, RouteEnd;
        internal string[] CargoResourceIds = Array.Empty<string>();
        internal int[] CargoAmounts = Array.Empty<int>();
    }

    internal sealed class DLWFreeMeridianEscortSnapshot
    {
        internal string EntityId, EscortId, LocationId, Status, CaptainId, CaptainName;
        internal int CombatEntityId;
        internal float Health, MaximumHealth, Angle;
        internal Vector2 Position;
        internal bool Visible;
    }

    internal static class DLWFreeMeridianOnlineRegistry
    {
        private static readonly Dictionary<string, DLWFreeMeridianStationSnapshot> Stations = new();
        private static readonly Dictionary<int, DLWFreeMeridianCaravanSnapshot> Caravans = new();
        private static readonly Dictionary<string, DLWFreeMeridianEscortSnapshot> Escorts = new();
        private static readonly HashSet<string> SeenStations = new();
        private static readonly HashSet<int> SeenCaravans = new();
        private static readonly HashSet<string> SeenEscorts = new();
        private static bool applying, changed;
        internal static event Action Changed;
        internal static IReadOnlyDictionary<int, DLWFreeMeridianCaravanSnapshot> AllCaravans => Caravans;
        internal static IReadOnlyDictionary<string, DLWFreeMeridianEscortSnapshot> AllEscorts => Escorts;

        internal static void BeginSnapshot()
        {
            SeenStations.Clear(); SeenCaravans.Clear(); SeenEscorts.Clear(); applying = true; changed = false;
        }

        internal static void ApplyStation(string entityId, string locationId, string status,
            int storedUnits, int storageCapacity, string[] resourceIds, int[] amounts)
        {
            if (string.IsNullOrWhiteSpace(entityId)) return;
            SeenStations.Add(entityId);
            Stations[entityId] = new DLWFreeMeridianStationSnapshot
            {
                EntityId = entityId, LocationId = locationId ?? string.Empty, Status = status ?? string.Empty,
                StoredUnits = Mathf.Max(0, storedUnits), StorageCapacity = Mathf.Max(1, storageCapacity),
                ResourceIds = resourceIds ?? Array.Empty<string>(), Amounts = amounts ?? Array.Empty<int>()
            };
            Notify();
        }

        internal static void ApplyCaravan(int shipId, string locationId, string status, string phase,
            int segmentIndex, string routeLabel, string currentStationId, string destinationStationId,
            long routeStartedUnix, long routeEndsUnix, float routeStartX, float routeStartY,
            float routeEndX, float routeEndY, float x, float y, int cargoWeight, int cargoCapacity,
            string[] cargoResourceIds, int[] cargoAmounts)
        {
            if (shipId <= 0) return;
            SeenCaravans.Add(shipId);
            Caravans[shipId] = new DLWFreeMeridianCaravanSnapshot
            {
                ShipId = shipId, LocationId = locationId ?? string.Empty, Status = status ?? string.Empty,
                Phase = phase ?? string.Empty, SegmentIndex = Mathf.Max(0, segmentIndex),
                RouteLabel = routeLabel ?? string.Empty, CurrentStationId = currentStationId ?? string.Empty,
                DestinationStationId = destinationStationId ?? string.Empty,
                RouteStartedUnix = Math.Max(0L, routeStartedUnix), RouteEndsUnix = Math.Max(routeStartedUnix, routeEndsUnix),
                RouteStart = new Vector2(routeStartX, routeStartY), RouteEnd = new Vector2(routeEndX, routeEndY),
                Position = new Vector2(x, y), CargoWeight = Mathf.Max(0, cargoWeight),
                CargoCapacity = Mathf.Max(1, cargoCapacity), CargoResourceIds = cargoResourceIds ?? Array.Empty<string>(),
                CargoAmounts = cargoAmounts ?? Array.Empty<int>()
            };
            Notify();
        }

        internal static void ApplyEscort(string entityId, string escortId, string locationId, string status,
            string captainId, string captainName, int combatEntityId, float health, float maximumHealth,
            bool visible, float x, float y, float angle)
        {
            if (string.IsNullOrWhiteSpace(entityId)) return;
            SeenEscorts.Add(entityId);
            Escorts[entityId] = new DLWFreeMeridianEscortSnapshot
            {
                EntityId = entityId, EscortId = escortId ?? string.Empty,
                LocationId = locationId ?? string.Empty, Status = status ?? string.Empty,
                CaptainId = captainId ?? string.Empty, CaptainName = captainName ?? string.Empty,
                CombatEntityId = combatEntityId, Health = Mathf.Max(0f, health),
                MaximumHealth = Mathf.Max(1f, maximumHealth), Visible = visible,
                Position = new Vector2(x, y), Angle = angle
            };
            Notify();
        }

        private static void Notify()
        {
            if (applying) changed = true; else Changed?.Invoke();
        }

        internal static void EndSnapshot()
        {
            changed |= RemoveUnseen(Stations, SeenStations) | RemoveUnseen(Caravans, SeenCaravans) |
                RemoveUnseen(Escorts, SeenEscorts);
            applying = false;
            if (changed) Changed?.Invoke();
            changed = false;
        }

        private static bool RemoveUnseen<TKey, TValue>(Dictionary<TKey, TValue> source, HashSet<TKey> seen)
        {
            List<TKey> stale = null;
            foreach (TKey key in source.Keys)
                if (!seen.Contains(key)) (stale ??= new List<TKey>()).Add(key);
            if (stale == null) return false;
            for (int i = 0; i < stale.Count; i++) source.Remove(stale[i]);
            return true;
        }

        internal static bool TryStation(string entityId, out DLWFreeMeridianStationSnapshot station) =>
            Stations.TryGetValue(entityId, out station);
    }

    internal static class DLWFreeMeridianCatalog
    {
        internal const string FactionId = "free_meridian";
        internal const string FactionName = "ВОЛЬНЫЙ МЕРИДИАН";
        internal const string CaravanseraiScene = "DLW_Caravanserai";
        internal const string AntNestScene = "DLW_AntNest";
        internal const string CrestPath = "DynastyLegacy/UI/Heraldry/free_meridian_crest_approved";
        internal const string StationPath = "DynastyLegacy/dlw_free_meridian_caravan_station_v1";
        internal const string ShipPath = "DynastyLegacy/dlw_free_meridian_long_range_caravan_v1";
        internal const string EscortPath = "DynastyLegacy/dlw_free_meridian_aegis_cutter_v1";
        internal const string Route = "32 → 16 → 114 → 101 → 102 → 103 → 116 → 129 → 130 → 131 → 118 → 105 → 106 → 107 → 120 → 133 → 134 → 135 → 122 → 109 → 110 → 111 → 124 → 137 → 138 → 139 → 126 → 36";
        private static readonly string[] RouteLocations =
        {
            "32", "16", "114", "101", "102", "103", "116", "129", "130", "131", "118", "105",
            "106", "107", "120", "133", "134", "135", "122", "109", "110", "111", "124", "137",
            "138", "139", "126", "36"
        };
        private static readonly HashSet<string> RouteLocationSet = new HashSet<string>(RouteLocations);
        private static readonly HashSet<string> DangerousLocationSet =
            new HashSet<string> { "115", "117", "119", "121", "123", "125" };

        internal static bool IsRouteLocation(string locationId) => RouteLocationSet.Contains(locationId);
        internal static bool IsDangerousLocation(string locationId) => DangerousLocationSet.Contains(locationId);
        internal static bool IsRouteEdge(string first, string second)
        {
            for (int i = 1; i < RouteLocations.Length; i++)
                if ((RouteLocations[i - 1] == first && RouteLocations[i] == second) ||
                    (RouteLocations[i - 1] == second && RouteLocations[i] == first)) return true;
            return false;
        }

        internal static bool TryScene(string scene, out string locationId, out string stationId,
            out string objectId, out Vector2 position)
        {
            if (scene == CaravanseraiScene)
            {
                locationId = "32"; stationId = "free-meridian-station-32";
                objectId = "FreeMeridianCaravanseraiStation"; position = new Vector2(0f, -1800f); return true;
            }
            if (scene == AntNestScene)
            {
                locationId = "36"; stationId = "free-meridian-station-36";
                objectId = "FreeMeridianAntNestStation"; position = new Vector2(-8500f, 0f); return true;
            }
            locationId = stationId = objectId = string.Empty; position = Vector2.zero; return false;
        }

        internal static bool TryRouteScene(string scene, out string locationId, out string stationId,
            out string objectId, out Vector2 position)
        {
            if (TryScene(scene, out locationId, out stationId, out objectId, out position)) return true;
            string preferred = PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey, string.Empty);
            if (DynastyOrbitCatalog.TryResolveOnlineNode(scene, preferred, out DynastyOrbitNodeDefinition node) &&
                IsRouteLocation(node.LocationId))
            {
                locationId = node.LocationId; stationId = objectId = string.Empty;
                position = Vector2.zero; return true;
            }
            locationId = stationId = objectId = string.Empty; position = Vector2.zero; return false;
        }
    }

    internal static class DLWFreeMeridianPassengerService
    {
        internal const string StatePath = "/dynasty/world/free-meridian/passenger/state";
        internal const string PurchasePath = "/dynasty/world/free-meridian/passenger/tickets/purchase";

        [Serializable] internal sealed class Tier { public string id, title; public int ticketDiscountPercent; }
        [Serializable] internal sealed class Reputation { public bool hasDynasty; public int points; public Tier tier; }
        [Serializable] internal sealed class Wallet { public long solars, revision; }
        [Serializable] internal sealed class BoardingPoint
        { public string stationId, objectId, locationId; public float x, y, radius; }
        [Serializable] internal sealed class Destination
        {
            public string targetLocationId, reputationTierId;
            public int legCount, basePriceSol, priceSol, discountPercent;
            public long estimatedDepartureAtUnix, estimatedArrivalAtUnix;
        }
        [Serializable] internal sealed class Caravan
        {
            public string caravanId, lineId, phase, status, locationId, direction, providerObjectId;
            public int shipId;
            public bool boardingOpen, tradeOpen;
            public BoardingPoint boardingStation;
            public Destination[] destinations;
        }
        [Serializable] internal sealed class Journey
        {
            public string journeyId, status, targetLocationId, routeDirection;
            public int legCount, basePriceSol, priceSol, discountPercent;
        }
        [Serializable] internal sealed class Response
        {
            public bool success, authoritative, replayed;
            public string error, serverTime;
            public Reputation reputation;
            public Wallet wallet;
            public Caravan[] caravans;
            public Journey journey, ticket;
        }
        [Serializable] private sealed class PurchasePayload
        { public string transactionId, caravanId, targetLocationId, providerObjectId, stationObjectId; }

        internal static IEnumerator Load(Action<Response> completed)
        {
            using UnityWebRequest request = UnityWebRequest.Get(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, StatePath));
            Prepare(request);
            yield return request.SendWebRequest();
            completed?.Invoke(Parse(request));
        }

        internal static IEnumerator Purchase(Caravan caravan, Destination destination, Action<Response> completed)
        {
            string provider = caravan?.providerObjectId;
            if (string.IsNullOrWhiteSpace(provider)) provider = caravan?.boardingStation?.objectId;
            var payload = new PurchasePayload
            {
                transactionId = "fmt-unity-" + Guid.NewGuid().ToString("N"),
                caravanId = caravan?.caravanId,
                targetLocationId = destination?.targetLocationId,
                providerObjectId = provider,
                stationObjectId = provider
            };
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
            using var request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, PurchasePath), "POST")
            { uploadHandler = new UploadHandlerRaw(bytes), downloadHandler = new DownloadHandlerBuffer() };
            request.SetRequestHeader("Content-Type", "application/json");
            Prepare(request);
            yield return request.SendWebRequest();
            completed?.Invoke(Parse(request));
        }

        private static void Prepare(UnityWebRequest request)
        {
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, ProfileService.GetCurrentSessionToken());
            request.timeout = 10;
        }

        private static Response Parse(UnityWebRequest request)
        {
            try
            {
                if (request.downloadHandler != null && !string.IsNullOrWhiteSpace(request.downloadHandler.text))
                    return JsonUtility.FromJson<Response>(request.downloadHandler.text);
            }
            catch { }
            return new Response { success = false, error = request.result == UnityWebRequest.Result.ConnectionError
                ? "connection-error" : "free-meridian-request-failed" };
        }
    }

    internal static class DLWFreeMeridianTradeService
    {
        internal const string StatePath = "/dynasty/world/free-meridian/trade/state";
        internal const string TransactionPath = "/dynasty/world/free-meridian/trade/transactions";
        [Serializable] internal sealed class Provider { public string providerId, objectId, locationId; }
        [Serializable] internal sealed class Quote
        { public string resourceId; public int buyUnitPriceSol, sellUnitPriceSol, caravanAvailable, caravanFreeCapacity; }
        [Serializable] internal sealed class Caravan
        {
            public string caravanId, locationId; public int shipId, revision;
            public bool tradeOpen; public Provider tradeProvider; public Quote[] quotes;
        }
        [Serializable] internal sealed class Response
        { public bool success, authoritative, replayed; public string error; public Caravan[] caravans; }
        [Serializable] private sealed class Payload
        {
            public string transactionId, caravanId, providerId, locationId, operation, resourceId;
            public int amount, expectedUnitPriceSol, expectedCaravanRevision;
        }

        internal static IEnumerator Load(Action<Response> completed)
        {
            using var request = UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, StatePath));
            Prepare(request); yield return request.SendWebRequest(); completed?.Invoke(Parse(request));
        }

        internal static IEnumerator Transact(Caravan caravan, Quote quote, string operation, int amount,
            Action<Response> completed)
        {
            var payload = new Payload
            {
                transactionId = "fmtr-unity-" + Guid.NewGuid().ToString("N"), caravanId = caravan?.caravanId,
                providerId = caravan?.tradeProvider?.providerId, locationId = caravan?.locationId,
                operation = operation, resourceId = quote?.resourceId, amount = Mathf.Max(1, amount),
                expectedUnitPriceSol = operation == "sell" ? quote?.sellUnitPriceSol ?? 0 : quote?.buyUnitPriceSol ?? 0,
                expectedCaravanRevision = caravan?.revision ?? 0
            };
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
            using var request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, TransactionPath), "POST")
            { uploadHandler = new UploadHandlerRaw(bytes), downloadHandler = new DownloadHandlerBuffer() };
            request.SetRequestHeader("Content-Type", "application/json"); Prepare(request);
            yield return request.SendWebRequest(); completed?.Invoke(Parse(request));
        }

        private static void Prepare(UnityWebRequest request)
        {
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, ProfileService.GetCurrentSessionToken());
            request.timeout = 10;
        }

        private static Response Parse(UnityWebRequest request)
        {
            try
            {
                if (request.downloadHandler != null && !string.IsNullOrWhiteSpace(request.downloadHandler.text))
                    return JsonUtility.FromJson<Response>(request.downloadHandler.text);
            }
            catch { }
            return new Response { success = false, error = request.result == UnityWebRequest.Result.ConnectionError
                ? "connection-error" : "free-meridian-trade-request-failed" };
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWFreeMeridianSceneRuntime : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded;
            Ensure(SceneManager.GetActiveScene());
        }

        private static void Loaded(Scene scene, LoadSceneMode mode) => Ensure(scene);

        private static void Ensure(Scene scene)
        {
            if (!scene.IsValid() || !DLWFreeMeridianCatalog.TryRouteScene(scene.name, out _, out _, out _, out _)) return;
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.GetComponentInChildren<DLWFreeMeridianSceneRuntime>(true) != null) return;
            GameObject host = new GameObject("DLW_FreeMeridianRuntime");
            SceneManager.MoveGameObjectToScene(host, scene);
            host.AddComponent<DLWFreeMeridianSceneRuntime>();
        }

        private IEnumerator Start()
        {
            RectTransform world = null, safe = null;
            float expires = Time.unscaledTime + 8f;
            while (Time.unscaledTime < expires && (world == null || safe == null))
            {
                RectTransform[] all = FindObjectsByType<RectTransform>(FindObjectsInactive.Include);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i].name == "WorldObjects") world = all[i];
                    else if (all[i].name == "SafeArea") safe = all[i];
                }
                if (world == null || safe == null) yield return null;
            }
            if (world == null || safe == null) yield break;
            if (!DLWFreeMeridianCatalog.TryRouteScene(SceneManager.GetActiveScene().name,
                    out string locationId, out string stationId, out string objectId, out Vector2 position)) yield break;
            gameObject.AddComponent<DLWFreeMeridianSceneController>().Initialize(world, safe, locationId, stationId, objectId, position);
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWFreeMeridianSceneController : MonoBehaviour
    {
        private readonly Dictionary<int, RectTransform> ships = new();
        private readonly Dictionary<int, Vector2> shipVelocities = new();
        private readonly Dictionary<string, RectTransform> escorts = new();
        private readonly Dictionary<string, Vector2> escortVelocities = new();
        private readonly Dictionary<Vector2Int, Vector2> transitAnchors = new();
        private RectTransform world, safe, layer, station;
        private string locationId, stationId;
        private DLWFreeMeridianStationWindow stationWindow;
        private Sprite shipSprite;
        private Sprite escortSprite;

        internal void Initialize(RectTransform worldRoot, RectTransform safeArea, string location,
            string stationEntityId, string objectId, Vector2 stationPosition)
        {
            world = worldRoot; safe = safeArea; locationId = location; stationId = stationEntityId;
            layer = new GameObject("FreeMeridianObjects", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(world, false); layer.anchorMin = Vector2.zero; layer.anchorMax = Vector2.one;
            layer.offsetMin = layer.offsetMax = Vector2.zero;
            if (!string.IsNullOrWhiteSpace(objectId)) station = BuildStation(objectId, stationPosition);
            shipSprite = global::DownloadedResources.Load<Sprite>(DLWFreeMeridianCatalog.ShipPath);
            escortSprite = global::DownloadedResources.Load<Sprite>(DLWFreeMeridianCatalog.EscortPath);
            if (station != null)
                stationWindow = DLWFreeMeridianStationWindow.Create(safe, world, station, stationId, locationId);
            DLWFreeMeridianOnlineRegistry.Changed += Sync;
            Sync();
        }

        private RectTransform BuildStation(string objectId, Vector2 position)
        {
            RectTransform root = new GameObject(objectId, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(layer, false); root.anchorMin = root.anchorMax = new Vector2(.5f, .5f);
            root.pivot = new Vector2(.5f, .5f); root.sizeDelta = new Vector2(3400f, 2267f);
            root.anchoredPosition = position;
            Image image = root.gameObject.AddComponent<Image>();
            image.sprite = global::DownloadedResources.Load<Sprite>(DLWFreeMeridianCatalog.StationPath);
            if (objectId == "FreeMeridianCaravanseraiStation" && root.gameObject.scene.name == "DLW_Caravanserai")
                image.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_free_meridian_caravan_station_v06") ?? image.sprite;
            image.preserveAspect = true; image.raycastTarget = false;
            DLWOrbitalObstacle obstacle = root.gameObject.AddComponent<DLWOrbitalObstacle>();
            obstacle.Configure(Vector2.zero, new Vector2(1450f, 760f));
            DLWNavigationTarget.Attach(root, "СТАНЦИЯ «ВОЛЬНЫЙ МЕРИДИАН»", 1750f);
            return root;
        }

        private void OnDestroy() => DLWFreeMeridianOnlineRegistry.Changed -= Sync;

        private void Update()
        {
            foreach (KeyValuePair<int, RectTransform> pair in ships)
            {
                if (!DLWFreeMeridianOnlineRegistry.AllCaravans.TryGetValue(pair.Key, out var state)) continue;
                Vector2 position = Evaluate(state, ResolveTransitAnchor);
                bool inView = DLWWorldViewBudget.IsVisible(layer, position,
                    new Vector2(500f, 750f), pair.Value.gameObject.activeSelf);
                if (pair.Value.gameObject.activeSelf != inView)
                {
                    pair.Value.gameObject.SetActive(inView);
                    if (inView) { pair.Value.anchoredPosition = position; shipVelocities[pair.Key] = Vector2.zero; }
                }
                if (!inView) continue;
                Vector2 direction = ResolveTransitAnchor(state.RouteEnd) - ResolveTransitAnchor(state.RouteStart);
                Vector2 velocity = shipVelocities.TryGetValue(pair.Key, out Vector2 knownVelocity)
                    ? knownVelocity : Vector2.zero;
                pair.Value.anchoredPosition = Vector2.SmoothDamp(pair.Value.anchoredPosition, position,
                    ref velocity, 0.22f, 9000f, Mathf.Max(0.0001f, Time.unscaledDeltaTime));
                shipVelocities[pair.Key] = velocity;
                CanvasGroup visibility = pair.Value.GetComponent<CanvasGroup>();
                if (visibility != null)
                    visibility.alpha = Mathf.MoveTowards(visibility.alpha, TransitionVisibility(state),
                        Time.unscaledDeltaTime * 4f);
                if (direction.sqrMagnitude > 4f)
                    pair.Value.localRotation = Quaternion.Euler(0f, 0f,
                        Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
            }
            foreach (KeyValuePair<string, RectTransform> pair in escorts)
            {
                if (!DLWFreeMeridianOnlineRegistry.AllEscorts.TryGetValue(pair.Key, out var state)) continue;
                bool inView = DLWWorldViewBudget.IsVisible(layer, state.Position,
                    new Vector2(150f, 220f), pair.Value.gameObject.activeSelf);
                if (pair.Value.gameObject.activeSelf != inView)
                {
                    pair.Value.gameObject.SetActive(inView);
                    if (inView) { pair.Value.anchoredPosition = state.Position; escortVelocities[pair.Key] = Vector2.zero; }
                }
                if (!inView) continue;
                Vector2 velocity = escortVelocities.TryGetValue(pair.Key, out Vector2 knownVelocity)
                    ? knownVelocity : Vector2.zero;
                pair.Value.anchoredPosition = Vector2.SmoothDamp(pair.Value.anchoredPosition, state.Position,
                    ref velocity, 0.16f, 2400f, Mathf.Max(0.0001f, Time.unscaledDeltaTime));
                escortVelocities[pair.Key] = velocity;
                pair.Value.localRotation = Quaternion.Euler(0f, 0f, state.Angle * Mathf.Rad2Deg - 90f);
            }
        }

        private void Sync()
        {
            if (layer == null) return;
            HashSet<int> current = new();
            foreach (KeyValuePair<int, DLWFreeMeridianCaravanSnapshot> pair in DLWFreeMeridianOnlineRegistry.AllCaravans)
            {
                if (pair.Value.LocationId != locationId) continue;
                current.Add(pair.Key);
                if (!ships.ContainsKey(pair.Key) && DLWWorldViewBudget.IsVisible(layer,
                    Evaluate(pair.Value, ResolveTransitAnchor), new Vector2(500f, 750f), false))
                    ships[pair.Key] = BuildShip(pair.Key);
            }
            foreach (KeyValuePair<string, DLWFreeMeridianEscortSnapshot> pair in DLWFreeMeridianOnlineRegistry.AllEscorts)
            {
                DLWFreeMeridianEscortSnapshot state = pair.Value;
                if (state == null || !state.Visible || state.Health <= 0f || state.LocationId != locationId) continue;
                if (!escorts.ContainsKey(pair.Key) && DLWWorldViewBudget.IsVisible(layer,
                    state.Position, new Vector2(150f, 220f), false)) escorts[pair.Key] = BuildEscort(state);
            }
            List<int> stale = null;
            foreach (int id in ships.Keys) if (!current.Contains(id)) (stale ??= new List<int>()).Add(id);
            if (stale != null) for (int i = 0; i < stale.Count; i++)
            {
                if (ships[stale[i]] != null) Destroy(ships[stale[i]].gameObject);
                ships.Remove(stale[i]);
                shipVelocities.Remove(stale[i]);
            }
            List<string> staleEscorts = null;
            foreach (string id in escorts.Keys)
                if (!DLWFreeMeridianOnlineRegistry.AllEscorts.TryGetValue(id, out var state) || state == null ||
                    !state.Visible || state.Health <= 0f || state.LocationId != locationId)
                    (staleEscorts ??= new List<string>()).Add(id);
            if (staleEscorts != null) for (int i = 0; i < staleEscorts.Count; i++)
            {
                if (escorts[staleEscorts[i]] != null) Destroy(escorts[staleEscorts[i]].gameObject);
                escorts.Remove(staleEscorts[i]); escortVelocities.Remove(staleEscorts[i]);
            }
            stationWindow?.Refresh();
            DLWPlayerCapsuleController capsule = world.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            capsule?.RefreshObstacles();
            if (capsule != null) capsule.transform.SetAsLastSibling();
        }

        private RectTransform BuildShip(int shipId)
        {
            RectTransform root = new GameObject("FreeMeridianCaravan_" + shipId, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(layer, false); root.anchorMin = root.anchorMax = new Vector2(.5f, .5f);
            root.pivot = new Vector2(.5f, .5f); root.sizeDelta = new Vector2(840f, 1260f);
            if (DLWFreeMeridianOnlineRegistry.AllCaravans.TryGetValue(shipId, out var initialState))
                root.anchoredPosition = Evaluate(initialState, ResolveTransitAnchor);
            CanvasGroup visibility = root.gameObject.AddComponent<CanvasGroup>();
            visibility.alpha = initialState != null ? TransitionVisibility(initialState) : 1f;
            Image image = root.gameObject.AddComponent<Image>(); image.sprite = shipSprite;
            image.preserveAspect = true; image.raycastTarget = false;
            DLWOrbitalObstacle obstacle = root.gameObject.AddComponent<DLWOrbitalObstacle>();
            obstacle.Configure(Vector2.zero, new Vector2(330f, 540f));
            DLWNavigationTarget.Attach(root, "ДАЛЬНИЙ КАРАВАН «ВОЛЬНОГО МЕРИДИАНА»", 690f);
            DLWFreeMeridianCaravanWindow.Create(safe, world, root, shipId, locationId);
            return root;
        }

        private RectTransform BuildEscort(DLWFreeMeridianEscortSnapshot state)
        {
            RectTransform root = new GameObject("FreeMeridianEscort_" + state.EntityId,
                typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(layer, false); root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f, .5f);
            root.sizeDelta = new Vector2(210f, 330f); root.anchoredPosition = state.Position;
            root.localRotation = Quaternion.Euler(0f, 0f, state.Angle * Mathf.Rad2Deg - 90f);
            Image image = root.gameObject.AddComponent<Image>(); image.sprite = escortSprite;
            image.preserveAspect = true; image.raycastTarget = false;
            root.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, new Vector2(72f, 118f));
            string captain = string.IsNullOrWhiteSpace(state.CaptainName) ? "не назначен" : state.CaptainName;
            DLWWorldInteractionTarget target = DLWWorldInteractionTarget.Attach(root, DLWInteractionTargetKind.Npc,
                state.EntityId, "СТОРОЖЕВОЙ КАТЕР «ЭГИДА МЕРИДИАНА»",
                DLWFreeMeridianCatalog.FactionName, new Vector2(250f, 350f), null,
                "Эскорт дальнего каравана", "Капитан: " + captain + ". Статус: " + state.Status + ".");
            if (!string.IsNullOrWhiteSpace(state.CaptainId)) target.SetPersistentNpc(state.CaptainId);
            return root;
        }

        private Vector2 ResolveTransitAnchor(Vector2 nominal)
        {
            if (!IsServerBoundary(nominal) || world == null) return nominal;
            Vector2Int key = new Vector2Int(Mathf.RoundToInt(nominal.x), Mathf.RoundToInt(nominal.y));
            if (transitAnchors.TryGetValue(key, out Vector2 cached)) return cached;

            RectTransform closest = null;
            float closestDistance = float.MaxValue;
            RectTransform[] candidates = world.GetComponentsInChildren<RectTransform>(true);
            for (int i = 0; i < candidates.Length; i++)
            {
                RectTransform candidate = candidates[i];
                if (candidate == null || !candidate.name.StartsWith("TransitTo_", StringComparison.Ordinal)) continue;
                float distance = (candidate.anchoredPosition - nominal).sqrMagnitude;
                if (distance >= closestDistance) continue;
                closest = candidate;
                closestDistance = distance;
            }

            if (closest == null) return nominal;
            Vector2 resolved = closest.anchoredPosition;
            transitAnchors[key] = resolved;
            return resolved;
        }

        private static bool IsServerBoundary(Vector2 point)
        {
            float x = Mathf.Abs(point.x), y = Mathf.Abs(point.y);
            return Mathf.Abs(x - 4920f) < 2f || Mathf.Abs(y - 2940f) < 2f ||
                   Mathf.Abs(x - 17800f) < 2f || Mathf.Abs(y - 10000f) < 2f;
        }

        private static float TransitionVisibility(DLWFreeMeridianCaravanSnapshot state)
        {
            if (state == null || state.RouteEndsUnix <= state.RouteStartedUnix) return 1f;
            double duration = Math.Max(1d, state.RouteEndsUnix - state.RouteStartedUnix);
            float progress = Mathf.Clamp01((float)((DLWImperialWorldClock.UtcNowSeconds -
                state.RouteStartedUnix) / duration));
            const float portalFraction = 0.09f;
            if (IsServerBoundary(state.RouteStart) && progress < portalFraction)
                return Mathf.SmoothStep(0f, 1f, progress / portalFraction);
            if (IsServerBoundary(state.RouteEnd) && progress > 1f - portalFraction)
                return Mathf.SmoothStep(1f, 0f, (progress - (1f - portalFraction)) / portalFraction);
            return 1f;
        }

        private static Vector2 Evaluate(DLWFreeMeridianCaravanSnapshot state, Func<Vector2, Vector2> resolve)
        {
            if (state.RouteEndsUnix <= state.RouteStartedUnix) return resolve(state.Position);
            double duration = Math.Max(1d, state.RouteEndsUnix - state.RouteStartedUnix);
            float t = Mathf.Clamp01((float)((DLWImperialWorldClock.UtcNowSeconds - state.RouteStartedUnix) / duration));
            t = t * t * (3f - 2f * t);
            return Vector2.LerpUnclamped(resolve(state.RouteStart), resolve(state.RouteEnd), t);
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWFreeMeridianCaravanWindow : MonoBehaviour
    {
        private RectTransform world, ship;
        private int shipId;
        private string locationId;
        private GameObject panel;
        private TMP_Text status, body;
        private Button previousButton, nextButton, buyButton, refreshButton;
        private Button previousResourceButton, nextResourceButton, tradeBuyButton, tradeSellButton;
        private DLWFreeMeridianPassengerService.Response passengerState;
        private DLWFreeMeridianPassengerService.Caravan passengerCaravan;
        private int selectedDestination;
        private DLWFreeMeridianTradeService.Response tradeState;
        private DLWFreeMeridianTradeService.Caravan tradeCaravan;
        private int selectedResource;
        private bool requestInFlight;
        private string notice = string.Empty;
        private bool opened, minimized;

        internal static DLWFreeMeridianCaravanWindow Create(RectTransform safe, RectTransform world,
            RectTransform ship, int shipId, string locationId)
        {
            var runtime = ship.gameObject.AddComponent<DLWFreeMeridianCaravanWindow>();
            runtime.world = world; runtime.ship = ship; runtime.shipId = shipId; runtime.locationId = locationId;
            RectTransform frame = DLWObjectWindowUi.Frame(safe, "FreeMeridianCaravanWindow_" + shipId,
                "КАРАВАН-КОВЧЕГ · " + shipId, runtime.Close, runtime.Minimize);
            runtime.panel = frame.gameObject;
            Image crest = DLWMarketUi.CreateImage(frame, "FreeMeridianCrest", Color.white);
            crest.sprite = global::DownloadedResources.Load<Sprite>(DLWFreeMeridianCatalog.CrestPath); crest.preserveAspect = true;
            crest.raycastTarget = false;
            DLWMarketUi.SetAnchors(crest.rectTransform, new Vector2(.035f, .72f), new Vector2(.22f, .96f));
            runtime.status = DLWObjectWindowUi.Label(frame, "Status", string.Empty, 20f,
                new Vector2(.24f, .80f), new Vector2(.96f, .91f));
            runtime.body = DLWObjectWindowUi.ScrollText(frame, "FreeMeridianCaravanBody", 19f);
            RectTransform bodyRect = runtime.body.transform.parent as RectTransform;
            if (bodyRect != null) DLWMarketUi.SetAnchors(bodyRect, new Vector2(.035f, .37f), new Vector2(.965f, .70f));
            runtime.previousButton = DLWMarketUi.CreateButton(frame, "PreviousDestination", "◀ СЕКТОР",
                new Color(.04f, .08f, .09f, 1f), new Color(.25f, .92f, .82f, 1f), runtime.Previous, 14f);
            DLWMarketUi.SetAnchors(runtime.previousButton.image.rectTransform, new Vector2(.035f, .08f), new Vector2(.22f, .21f));
            runtime.nextButton = DLWMarketUi.CreateButton(frame, "NextDestination", "СЕКТОР ▶",
                new Color(.04f, .08f, .09f, 1f), new Color(.25f, .92f, .82f, 1f), runtime.Next, 14f);
            DLWMarketUi.SetAnchors(runtime.nextButton.image.rectTransform, new Vector2(.23f, .08f), new Vector2(.415f, .21f));
            runtime.buyButton = DLWMarketUi.CreateButton(frame, "BuyTicket", "КУПИТЬ БИЛЕТ",
                new Color(.11f, .075f, .02f, 1f), new Color(1f, .70f, .15f, 1f), runtime.Buy, 15f);
            DLWMarketUi.SetAnchors(runtime.buyButton.image.rectTransform, new Vector2(.425f, .08f), new Vector2(.79f, .21f));
            runtime.refreshButton = DLWMarketUi.CreateButton(frame, "Refresh", "ОБНОВИТЬ",
                new Color(.04f, .08f, .09f, 1f), new Color(.35f, .95f, .48f, 1f), runtime.Load, 14f);
            DLWMarketUi.SetAnchors(runtime.refreshButton.image.rectTransform, new Vector2(.80f, .08f), new Vector2(.965f, .21f));
            runtime.previousResourceButton = DLWMarketUi.CreateButton(frame, "PreviousResource", "◀ ТОВАР",
                new Color(.04f, .08f, .09f, 1f), new Color(.25f, .92f, .82f, 1f), runtime.PreviousResource, 14f);
            DLWMarketUi.SetAnchors(runtime.previousResourceButton.image.rectTransform, new Vector2(.035f, .225f), new Vector2(.22f, .35f));
            runtime.nextResourceButton = DLWMarketUi.CreateButton(frame, "NextResource", "ТОВАР ▶",
                new Color(.04f, .08f, .09f, 1f), new Color(.25f, .92f, .82f, 1f), runtime.NextResource, 14f);
            DLWMarketUi.SetAnchors(runtime.nextResourceButton.image.rectTransform, new Vector2(.23f, .225f), new Vector2(.415f, .35f));
            runtime.tradeBuyButton = DLWMarketUi.CreateButton(frame, "TradeBuy", "КУПИТЬ 1",
                new Color(.04f, .10f, .06f, 1f), new Color(.35f, .95f, .48f, 1f), runtime.BuyResource, 14f);
            DLWMarketUi.SetAnchors(runtime.tradeBuyButton.image.rectTransform, new Vector2(.425f, .225f), new Vector2(.69f, .35f));
            runtime.tradeSellButton = DLWMarketUi.CreateButton(frame, "TradeSell", "ПРОДАТЬ 1",
                new Color(.12f, .075f, .02f, 1f), new Color(1f, .70f, .15f, 1f), runtime.SellResource, 14f);
            DLWMarketUi.SetAnchors(runtime.tradeSellButton.image.rectTransform, new Vector2(.70f, .225f), new Vector2(.965f, .35f));
            runtime.panel.SetActive(false);
            DLWObjectActionRuntime.CreateWorldAction(safe, () => ship, "КАРАВАН-КОВЧЕГ «ВОЛЬНОГО МЕРИДИАНА»",
                runtime.Open, () => !runtime.opened && runtime.Near(),
                "Мобильный торговый дом. На остановке доступны торговля и посадка по билету.",
                "activity", new DLWObjectActionRuntime.InformationCard
                {
                    Title = "ВЕСЫ И МЕРИДИАНЫ", IconKey = "info",
                    SpritePath = DLWFreeMeridianCatalog.CrestPath,
                    Description = "Ковчег следует двусторонним безопасным зигзагом и входит в центр каждого сектора."
                });
            DLWObjectActionRuntime.CreateRestoreAction(safe, () => ship, "КАРАВАН-КОВЧЕГ",
                runtime.Restore, () => runtime.opened && runtime.minimized && runtime.Near());
            runtime.Refresh();
            return runtime;
        }

        private void Update() { if (opened && !minimized) Refresh(); }

        private void Refresh()
        {
            if (status == null || body == null) return;
            if (!DLWFreeMeridianOnlineRegistry.AllCaravans.TryGetValue(shipId, out var state))
            {
                status.text = "ОЖИДАНИЕ СЕРВЕРНОГО СОСТОЯНИЯ"; return;
            }
            bool stopped = !string.Equals(state.Phase, "transit", StringComparison.OrdinalIgnoreCase);
            status.text = stopped ? "ОСТАНОВКА В СЕКТОРЕ " + locationId : "КАРАВАН В ПЕРЕЛЁТЕ";
            string ticket = "\n\nБИЛЕТЫ\nСерверное расписание ещё не загружено.";
            var destinations = passengerCaravan?.destinations;
            if (passengerState != null && passengerState.journey != null &&
                (passengerState.journey.status == "booked" || passengerState.journey.status == "in_transit"))
                ticket = "\n\nВАШ РЕЙС\nСектор " + passengerState.journey.targetLocationId + " · " +
                    passengerState.journey.status + " · оплачено " + passengerState.journey.priceSol + " SOL";
            else if (destinations != null && destinations.Length > 0)
            {
                selectedDestination = Mathf.Clamp(selectedDestination, 0, destinations.Length - 1);
                var selected = destinations[selectedDestination];
                ticket = "\n\nБИЛЕТ " + (selectedDestination + 1) + "/" + destinations.Length +
                    "\nСектор " + selected.targetLocationId + " · " + selected.legCount + " переходов · " +
                    selected.priceSol + " SOL" + (selected.discountPercent > 0
                        ? " (скидка рода " + selected.discountPercent + "%)" : string.Empty);
            }
            string standing = passengerState?.reputation != null
                ? "\n\nРЕПУТАЦИЯ РОДА\n" + (passengerState.reputation.hasDynasty
                    ? passengerState.reputation.tier?.title + " · " + passengerState.reputation.points + " очков"
                    : "Род не создан — очки маршрута не начисляются") : string.Empty;
            string trade = "\n\nТОРГОВЛЯ\nСерверные цены ещё не загружены.";
            var quotes = tradeCaravan?.quotes;
            if (quotes != null && quotes.Length > 0)
            {
                selectedResource = Mathf.Clamp(selectedResource, 0, quotes.Length - 1);
                var quote = quotes[selectedResource];
                trade = "\n\nТОРГОВЛЯ " + (selectedResource + 1) + "/" + quotes.Length +
                    "\n" + quote.resourceId + " · купить " + quote.buyUnitPriceSol + " SOL · продать " +
                    quote.sellUnitPriceSol + " SOL · у ковчега " + quote.caravanAvailable;
            }
            body.text = "КАРАВАН-КОВЧЕГ\nАвтономный дом Вольного Меридиана: пассажирские палубы, рынки, склады и ремонтные доки.\n\n" +
                "СОСТОЯНИЕ\n" + state.Status + " · фаза " + state.Phase + "\nГруз " + state.CargoWeight + "/" + state.CargoCapacity + "\n\n" +
                (stopped
                    ? "СТОЯНКА ОТКРЫТА\nМожно торговать, выбрать следующую точку маршрута и купить билет. Промежуточная остановка длится 1 минуту; конечная — 10 минут."
                    : "ТОРГОВЛЯ И ПОСАДКА ЗАКРЫТЫ\nДождитесь входа ковчега в центр сектора.") +
                ticket + trade + standing + (string.IsNullOrWhiteSpace(notice) ? string.Empty : "\n\n" + notice);
            bool selectable = !requestInFlight && stopped && destinations != null && destinations.Length > 0 &&
                (passengerState == null || passengerState.journey == null || passengerState.journey.status == "completed");
            if (previousButton != null) previousButton.interactable = selectable && selectedDestination > 0;
            if (nextButton != null) nextButton.interactable = selectable && selectedDestination + 1 < destinations.Length;
            if (buyButton != null) buyButton.interactable = selectable;
            if (refreshButton != null) refreshButton.interactable = !requestInFlight;
            bool canTrade = !requestInFlight && stopped && tradeCaravan != null && tradeCaravan.tradeOpen &&
                quotes != null && quotes.Length > 0;
            if (previousResourceButton != null) previousResourceButton.interactable = canTrade && selectedResource > 0;
            if (nextResourceButton != null) nextResourceButton.interactable = canTrade && selectedResource + 1 < quotes.Length;
            if (tradeBuyButton != null) tradeBuyButton.interactable = canTrade && quotes[selectedResource].caravanAvailable > 0;
            if (tradeSellButton != null) tradeSellButton.interactable = canTrade && quotes[selectedResource].caravanFreeCapacity > 0;
        }

        private void Previous() { if (selectedDestination > 0) selectedDestination--; Refresh(); }
        private void Next()
        {
            int length = passengerCaravan?.destinations?.Length ?? 0;
            if (selectedDestination + 1 < length) selectedDestination++;
            Refresh();
        }
        private void Load()
        {
            if (requestInFlight) return;
            requestInFlight = true; notice = "СИНХРОНИЗАЦИЯ С МАНИФЕСТОМ..."; Refresh();
            StartCoroutine(DLWFreeMeridianPassengerService.Load(ApplyPassengerState));
        }
        private void ApplyPassengerState(DLWFreeMeridianPassengerService.Response response)
        {
            passengerState = response; passengerCaravan = null;
            if (response != null && response.caravans != null)
                for (int i = 0; i < response.caravans.Length; i++)
                    if (response.caravans[i] != null && response.caravans[i].shipId == shipId)
                    { passengerCaravan = response.caravans[i]; break; }
            notice = response != null && response.success ? string.Empty : "ОШИБКА БИЛЕТОВ: " + (response?.error ?? "нет ответа");
            StartCoroutine(DLWFreeMeridianTradeService.Load(ApplyTradeState));
        }
        private void ApplyTradeState(DLWFreeMeridianTradeService.Response response)
        {
            requestInFlight = false; tradeState = response; tradeCaravan = null;
            if (response != null && response.caravans != null)
                for (int i = 0; i < response.caravans.Length; i++)
                    if (response.caravans[i] != null && response.caravans[i].shipId == shipId)
                    { tradeCaravan = response.caravans[i]; break; }
            if (response == null || !response.success)
                notice = "ОШИБКА ТОРГОВЛИ: " + (response?.error ?? "нет ответа");
            Refresh();
        }
        private void Buy()
        {
            var destinations = passengerCaravan?.destinations;
            if (requestInFlight || destinations == null || destinations.Length == 0) return;
            selectedDestination = Mathf.Clamp(selectedDestination, 0, destinations.Length - 1);
            requestInFlight = true; notice = "ОФОРМЛЕНИЕ БИЛЕТА..."; Refresh();
            StartCoroutine(DLWFreeMeridianPassengerService.Purchase(passengerCaravan,
                destinations[selectedDestination], Purchased));
        }
        private void Purchased(DLWFreeMeridianPassengerService.Response response)
        {
            requestInFlight = false;
            notice = response != null && response.success ? "БИЛЕТ КУПЛЕН · ПОСАДКА ПОДТВЕРЖДЕНА"
                : "БИЛЕТ НЕ ОФОРМЛЕН: " + (response?.error ?? "нет ответа");
            if (response != null && response.success) Load(); else Refresh();
        }
        private void PreviousResource() { if (selectedResource > 0) selectedResource--; Refresh(); }
        private void NextResource()
        {
            int length = tradeCaravan?.quotes?.Length ?? 0;
            if (selectedResource + 1 < length) selectedResource++;
            Refresh();
        }
        private void BuyResource() => Trade("buy");
        private void SellResource() => Trade("sell");
        private void Trade(string operation)
        {
            var quotes = tradeCaravan?.quotes;
            if (requestInFlight || quotes == null || quotes.Length == 0) return;
            selectedResource = Mathf.Clamp(selectedResource, 0, quotes.Length - 1);
            requestInFlight = true; notice = operation == "buy" ? "ПОКУПКА..." : "ПРОДАЖА..."; Refresh();
            StartCoroutine(DLWFreeMeridianTradeService.Transact(tradeCaravan, quotes[selectedResource],
                operation, 1, Traded));
        }
        private void Traded(DLWFreeMeridianTradeService.Response response)
        {
            requestInFlight = false;
            notice = response != null && response.success ? "СДЕЛКА ПОДТВЕРЖДЕНА СЕРВЕРОМ"
                : "СДЕЛКА ОТКЛОНЕНА: " + (response?.error ?? "нет ответа");
            if (response != null && response.success) Load(); else Refresh();
        }

        private bool Near()
        {
            DLWPlayerCapsuleController capsule = world != null
                ? world.GetComponentInChildren<DLWPlayerCapsuleController>(true) : null;
            RectTransform player = capsule != null ? capsule.transform as RectTransform : null;
            return player != null && ship != null &&
                Vector2.Distance(player.anchoredPosition, ship.anchoredPosition) <= 900f;
        }

        private void Open() { if (!Near()) return; opened = true; minimized = false; panel.SetActive(true); panel.transform.SetAsLastSibling(); Refresh(); Load(); }
        private void Close() { opened = minimized = false; panel.SetActive(false); }
        private void Minimize() { if (!opened) return; minimized = true; panel.SetActive(false); }
        private void Restore() { if (!opened || !Near()) return; minimized = false; panel.SetActive(true); panel.transform.SetAsLastSibling(); Refresh(); }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWFreeMeridianStationWindow : MonoBehaviour
    {
        private RectTransform world, station;
        private string stationId, locationId;
        private GameObject panel;
        private TMP_Text body, status;
        private Button tradeTab, logisticsTab, contactTab;
        private GameObject portraitCard;
        private readonly List<Button> tradeButtons = new();
        private readonly List<Button> logisticsButtons = new();
        private readonly List<Button> contactButtons = new();
        private DLWFreeMeridianLogisticsService.StorageResponse storageState;
        private DLWFreeMeridianLogisticsService.ShipmentResponse shipmentState;
        private DLWFreeMeridianTradeService.Response tradeState;
        private int tab, selectedPlan, selectedResource, dialogueTopic;
        private bool opened, minimized, requestInFlight;
        private string notice = "ГОТОВО К ОБСЛУЖИВАНИЮ";
        private static readonly string[] ResourceIds = { "food", "water_ice", "metal_ore", "mineral_regolith" };

        internal static DLWFreeMeridianStationWindow Create(RectTransform safe, RectTransform world,
            RectTransform station, string stationId, string locationId)
        {
            var runtime = station.gameObject.AddComponent<DLWFreeMeridianStationWindow>();
            runtime.world = world; runtime.station = station; runtime.stationId = stationId; runtime.locationId = locationId;
            RectTransform frame = DLWObjectWindowUi.Frame(safe, "FreeMeridianStationWindow",
                "ВОЛЬНЫЙ МЕРИДИАН · УЗЕЛ " + locationId, runtime.Close, runtime.Minimize);
            runtime.panel = frame.gameObject;
            runtime.status = DLWObjectWindowUi.Label(frame, "Status", string.Empty, 20f,
                new Vector2(.035f, .875f), new Vector2(.79f, .915f));
            runtime.tradeTab = DLWObjectWindowUi.Button(frame, "TradeTab", "ТОРГОВЛЯ И МАРШРУТ",
                () => runtime.SelectTab(0), new Vector2(.035f,.785f), new Vector2(.335f,.865f));
            runtime.logisticsTab = DLWObjectWindowUi.Button(frame, "LogisticsTab", "СКЛАД И ГРУЗ",
                () => runtime.SelectTab(1), new Vector2(.35f,.785f), new Vector2(.65f,.865f));
            runtime.contactTab = DLWObjectWindowUi.Button(frame, "ContactTab", "СОБЕСЕДНИК",
                () => runtime.SelectTab(2), new Vector2(.665f,.785f), new Vector2(.965f,.865f));
            runtime.body = DLWObjectWindowUi.ScrollText(frame, "FreeMeridianBody", 19f);
            RectTransform bodyRect = runtime.body.transform.parent as RectTransform;
            if (bodyRect != null) DLWMarketUi.SetAnchors(bodyRect, new Vector2(.035f, .055f), new Vector2(.965f, .755f));
            runtime.portraitCard = BuildPortraitCard(frame, locationId).gameObject;
            runtime.portraitCard.SetActive(false);
            runtime.AddTradeButton(frame, "TradeResourcePrevious", "◀ ТОВАР", () => runtime.ChangeResource(-1), .035f, .225f);
            runtime.AddTradeButton(frame, "BuyOne", "КУПИТЬ 1", () => runtime.Trade("buy"), .235f, .425f);
            runtime.AddTradeButton(frame, "SellOne", "ПРОДАТЬ 1", () => runtime.Trade("sell"), .435f, .625f);
            runtime.AddTradeButton(frame, "TradeResourceNext", "ТОВАР ▶", () => runtime.ChangeResource(1), .635f, .825f);
            runtime.AddTradeButton(frame, "RefreshTrade", "ОБНОВИТЬ", runtime.LoadTrade, .835f, .965f);
            runtime.AddLogisticsButton(frame, "PlanPrevious", "◀ ТАРИФ", () => runtime.ChangePlan(-1), .035f, .225f, .18f, .285f);
            runtime.AddLogisticsButton(frame, "RentStorage", "АРЕНДОВАТЬ", runtime.RentStorage, .19f, .38f, .18f, .285f);
            runtime.AddLogisticsButton(frame, "PlanNext", "ТАРИФ ▶", () => runtime.ChangePlan(1), .39f, .58f, .18f, .285f);
            runtime.AddLogisticsButton(frame, "ResourcePrevious", "◀ РЕСУРС", () => runtime.ChangeResource(-1), .035f, .225f, .105f, .165f);
            runtime.AddLogisticsButton(frame, "Deposit", "+1 В ХРАНИЛИЩЕ", () => runtime.Transfer("deposit"), .235f, .435f, .105f, .165f);
            runtime.AddLogisticsButton(frame, "Withdraw", "−1 ИЗ ХРАНИЛИЩА", () => runtime.Transfer("withdraw"), .445f, .645f, .105f, .165f);
            runtime.AddLogisticsButton(frame, "ResourceNext", "РЕСУРС ▶", () => runtime.ChangeResource(1), .655f, .845f, .105f, .165f);
            runtime.AddLogisticsButton(frame, "RefreshLogistics", "ОБНОВИТЬ", runtime.LoadLogistics, .855f, .965f, .105f, .165f);
            runtime.AddLogisticsButton(frame, "SendCargo", "ОТПРАВИТЬ 1 ЕД.", runtime.SendCargo, .59f, .77f, .18f, .285f);
            runtime.AddLogisticsButton(frame, "PickupCargo", "ПОЛУЧИТЬ ГРУЗ", runtime.PickupCargo, .78f, .965f, .18f, .285f);
            runtime.AddContactButton(frame, "AskFaction", "О СОЮЗЕ", () => runtime.SetDialogue(0), .39f, .57f);
            runtime.AddContactButton(frame, "AskRoute", "О МАРШРУТЕ", () => runtime.SetDialogue(1), .58f, .77f);
            runtime.AddContactButton(frame, "AskServices", "ОБ УСЛУГАХ", () => runtime.SetDialogue(2), .78f, .965f);
            runtime.panel.SetActive(false);
            DLWObjectActionRuntime.CreateWorldAction(safe, () => station, "СТАНЦИЯ «ВОЛЬНЫЙ МЕРИДИАН»",
                runtime.Open, () => !runtime.opened && runtime.Near(),
                "Свободный торговый узел и диспетчерская безопасного зигзага через внешнюю космосетку.",
                "activity", new DLWObjectActionRuntime.InformationCard
                {
                    Title = "ВЕСЫ И МЕРИДИАНЫ", IconKey = "info",
                    SpritePath = DLWFreeMeridianCatalog.CrestPath,
                    Description = "Весы означают честный обмен, меридианы — свободный путь между мирами."
                });
            DLWObjectActionRuntime.CreateRestoreAction(safe, () => station, "ВОЛЬНЫЙ МЕРИДИАН",
                runtime.Restore, () => runtime.opened && runtime.minimized && runtime.Near());
            runtime.Refresh();
            return runtime;
        }

        internal void Refresh()
        {
            if (body == null) return;
            bool online = DLWFreeMeridianOnlineRegistry.TryStation(stationId, out var state);
            status.text = online ? $"СЕТЕВОЙ СТАТУС: {state.Status.ToUpperInvariant()}  ·  СКЛАД {state.StoredUnits}/{state.StorageCapacity}"
                : "ОЖИДАНИЕ СЕРВЕРНОГО СОСТОЯНИЯ";
            string cargo = "данные ещё не получены";
            if (online && state.ResourceIds.Length > 0)
            {
                List<string> rows = new();
                for (int i = 0; i < state.ResourceIds.Length; i++)
                    rows.Add(state.ResourceIds[i] + ": " + (i < state.Amounts.Length ? state.Amounts[i] : 0));
                cargo = string.Join("  ·  ", rows);
            }
            if (portraitCard != null) portraitCard.SetActive(tab == 2);
            if (tab == 1)
                body.text = LogisticsText(cargo);
            else if (tab == 2)
                body.text = DialogueText();
            else
                body.text = TradeText() + "\n\nФРАКЦИЯ\nВольный Меридиан — независимый торговый союз. Герб: золотые весы на системе меридианов.\n\n" +
                    "ЛИНИЯ 32 ↔ 36\nДальний безопасный зигзаг: 28 локаций, 27 переходов. Опасные сектора 115, 117, 119, 121, 123 и 125 исключены.\n\n" +
                    DLWFreeMeridianCatalog.Route + "\n\nКАРАВАНЫ-КОВЧЕГИ\nВосемь ковчегов ходят в обоих направлениях. Полный цикл — 2:40:04, средний интервал — около 20 минут. Торговля и посадка открываются на остановках.";
            if (tradeTab != null) tradeTab.interactable = tab != 0;
            if (logisticsTab != null) logisticsTab.interactable = tab != 1;
            if (contactTab != null) contactTab.interactable = tab != 2;
            SetButtonsActive(tradeButtons, tab == 0);
            SetButtonsActive(logisticsButtons, tab == 1);
            SetButtonsActive(contactButtons, tab == 2);
        }

        private void SelectTab(int value)
        {
            tab = Mathf.Clamp(value, 0, 2);
            RectTransform viewport = body != null ? body.transform.parent as RectTransform : null;
            if (viewport != null) DLWMarketUi.SetAnchors(viewport,
                tab == 2 ? new Vector2(.39f,.30f) : tab == 1 ? new Vector2(.035f,.30f) : new Vector2(.035f,.055f),
                new Vector2(.965f,.755f));
            Refresh();
            if (tab == 1 && storageState == null) LoadLogistics();
            if (tab == 0 && tradeState == null) LoadTrade();
        }

        private void AddTradeButton(RectTransform parent, string name, string title, Action action,
            float minX, float maxX)
        {
            Button button = DLWObjectWindowUi.Button(parent, name, title, () => action?.Invoke(),
                new Vector2(minX, .075f), new Vector2(maxX, .145f));
            button.gameObject.SetActive(false); tradeButtons.Add(button);
        }

        private void AddLogisticsButton(RectTransform parent, string name, string title, Action action,
            float minX, float maxX, float minY, float maxY)
        {
            Button button = DLWObjectWindowUi.Button(parent, name, title, () => action?.Invoke(),
                new Vector2(minX, minY), new Vector2(maxX, maxY));
            button.gameObject.SetActive(false); logisticsButtons.Add(button);
        }

        private void AddContactButton(RectTransform parent, string name, string title, Action action,
            float minX, float maxX)
        {
            Button button = DLWObjectWindowUi.Button(parent, name, title, () => action?.Invoke(),
                new Vector2(minX, .075f), new Vector2(maxX, .145f));
            button.gameObject.SetActive(false); contactButtons.Add(button);
        }

        private static void SetButtonsActive(List<Button> buttons, bool active)
        {
            for (int i = 0; i < buttons.Count; i++)
            {
                buttons[i].gameObject.SetActive(active);
                buttons[i].interactable = active;
            }
        }

        private string LogisticsText(string stationCargo)
        {
            string plan = "тарифы загружаются";
            if (storageState?.plans != null && storageState.plans.Length > 0)
            {
                selectedPlan = Mathf.Clamp(selectedPlan, 0, storageState.plans.Length - 1);
                var value = storageState.plans[selectedPlan];
                plan = $"{value.id.ToUpperInvariant()} · {value.capacity} ед. / {value.slots} типов · {value.discountedPriceSol} сол. на {value.termDays} дней";
            }
            var lease = CurrentLease();
            string leaseText = lease != null && lease.active
                ? $"активно: {lease.usedCapacity}/{lease.capacity} ед., ревизия {lease.revision}\n{InventoryText(lease.inventory)}"
                : "не арендовано";
            string shipmentText = "нет активных отправлений";
            if (shipmentState?.shipments != null && shipmentState.shipments.Length > 0)
            {
                List<string> rows = new();
                for (int i = 0; i < shipmentState.shipments.Length && rows.Count < 4; i++)
                {
                    var item = shipmentState.shipments[i];
                    rows.Add($"{item.shipmentId}: {item.resourceId} ×{item.amount} → {item.targetLocationId} [{item.status}]");
                }
                shipmentText = string.Join("\n", rows);
            }
            return $"СКЛАД СТАНЦИИ\n{stationCargo}\n\nЛИЧНОЕ ХРАНИЛИЩЕ\nВыбран: {plan}\n{leaseText}\n\nКАРГО-ДОСТАВКА · РЕСУРС: {ResourceIds[selectedResource]}\n{shipmentText}\n\n{notice}";
        }

        private string TradeText()
        {
            var caravan = TradeCaravan();
            if (caravan?.quotes == null || caravan.quotes.Length == 0)
                return "ТОРГОВЫЙ ТЕРМИНАЛ\nУ причала сейчас нет ковчега с открытым рынком. Расписание маршрута остаётся доступным.";
            var quote = caravan.quotes[Mathf.Clamp(selectedResource, 0, caravan.quotes.Length - 1)];
            return $"ТОРГОВЫЙ ТЕРМИНАЛ · КОВЧЕГ {caravan.shipId}\n{quote.resourceId}: купить {quote.buyUnitPriceSol} сол. · продать {quote.sellUnitPriceSol} сол. · на борту {quote.caravanAvailable}\n{notice}";
        }

        private string DialogueText()
        {
            string name = locationId == "32" ? "ЛИАРА ВОСС\nСтаршая распорядительница караванов"
                : "ТАРЕК НОМ\nКомиссар Муравьиного узла";
            string[] female = {
                "«Мы не служим трону или улью. Наш закон — честные весы, исполненный договор и открытый меридиан».",
                "«Ковчеги идут безопасным зигзагом и входят в центр каждого сектора. Там открывается минутная остановка для торговли и посадки».",
                "«Здесь можно арендовать хранение, внести товар и оформить доставку. Репутация рода снижает цены и открывает лучшие условия»." };
            string[] male = {
                "«Муравейник признаёт наш нейтралитет, потому что мы одинаково строго считаем товар, риск и слово каждой стороны».",
                "«Опасные сектора исключены. Но безопасность — это расчёт, а не обещание: следи за статусом ковчега и его эскортом».",
                "«Груз выдаётся только в целевом узле. Страховка покрывает путь, а личное хранилище отделено от склада станции»." };
            string reply = (locationId == "32" ? female : male)[Mathf.Clamp(dialogueTopic, 0, 2)];
            return name + "\n\n" + reply + "\n\nВыберите тему разговора внизу окна.";
        }

        private string InventoryText(DLWFreeMeridianLogisticsService.Inventory value) => value == null
            ? "хранилище пусто"
            : $"food {value.food} · water_ice {value.water_ice} · metal_ore {value.metal_ore} · mineral_regolith {value.mineral_regolith}";

        private DLWFreeMeridianLogisticsService.StorageLease CurrentLease()
        {
            if (storageState?.lease != null && storageState.lease.stationId == stationId) return storageState.lease;
            if (storageState?.leases == null) return null;
            for (int i = 0; i < storageState.leases.Length; i++)
                if (storageState.leases[i] != null && storageState.leases[i].stationId == stationId) return storageState.leases[i];
            return null;
        }

        private string StationObjectId => locationId == "32" ? "FreeMeridianCaravanseraiStation" : "FreeMeridianAntNestStation";
        private void SetDialogue(int value) { dialogueTopic = Mathf.Clamp(value, 0, 2); Refresh(); }
        private void ChangePlan(int direction)
        {
            int count = storageState?.plans?.Length ?? 0;
            if (count > 0) selectedPlan = (selectedPlan + direction + count) % count;
            Refresh();
        }
        private void ChangeResource(int direction)
        { selectedResource = (selectedResource + direction + ResourceIds.Length) % ResourceIds.Length; Refresh(); }

        private void LoadTrade()
        {
            if (requestInFlight) return;
            requestInFlight = true; notice = "ОБНОВЛЕНИЕ ТОРГОВЫХ КОТИРОВОК..."; Refresh();
            StartCoroutine(DLWFreeMeridianTradeService.Load(TradeLoaded));
        }
        private void TradeLoaded(DLWFreeMeridianTradeService.Response response)
        {
            requestInFlight = false; tradeState = response;
            notice = response != null && response.success ? "КОТИРОВКИ ПОЛУЧЕНЫ" : "РЫНОК НЕДОСТУПЕН: " + (response?.error ?? "нет ответа");
            Refresh();
        }
        private DLWFreeMeridianTradeService.Caravan TradeCaravan()
        {
            if (tradeState?.caravans == null) return null;
            for (int i = 0; i < tradeState.caravans.Length; i++)
            {
                var value = tradeState.caravans[i];
                if (value != null && value.tradeOpen && value.tradeProvider != null &&
                    value.tradeProvider.providerId == stationId && value.tradeProvider.locationId == locationId) return value;
            }
            return null;
        }
        private void Trade(string operation)
        {
            var caravan = TradeCaravan();
            if (requestInFlight || caravan?.quotes == null || caravan.quotes.Length == 0) return;
            selectedResource = Mathf.Clamp(selectedResource, 0, caravan.quotes.Length - 1);
            requestInFlight = true; notice = operation == "buy" ? "ПОКУПКА..." : "ПРОДАЖА..."; Refresh();
            StartCoroutine(DLWFreeMeridianTradeService.Transact(caravan, caravan.quotes[selectedResource], operation, 1, TradeCompleted));
        }
        private void TradeCompleted(DLWFreeMeridianTradeService.Response response)
        {
            requestInFlight = false;
            notice = response != null && response.success ? "СДЕЛКА ПОДТВЕРЖДЕНА" : "СДЕЛКА ОТКЛОНЕНА: " + (response?.error ?? "нет ответа");
            if (response != null && response.success) LoadTrade(); else Refresh();
        }

        private void LoadLogistics()
        {
            if (requestInFlight) return;
            requestInFlight = true; notice = "СИНХРОНИЗАЦИЯ С СЕРВЕРОМ..."; Refresh();
            StartCoroutine(DLWFreeMeridianLogisticsService.LoadStorage(StorageLoaded));
        }
        private void StorageLoaded(DLWFreeMeridianLogisticsService.StorageResponse response)
        {
            storageState = response; StartCoroutine(DLWFreeMeridianLogisticsService.LoadShipments(ShipmentsLoaded));
        }
        private void ShipmentsLoaded(DLWFreeMeridianLogisticsService.ShipmentResponse response)
        {
            shipmentState = response; requestInFlight = false;
            notice = storageState != null && storageState.success && response != null && response.success
                ? "ДАННЫЕ ПОДТВЕРЖДЕНЫ СЕРВЕРОМ" : "НЕ УДАЛОСЬ ПОЛУЧИТЬ ВСЕ ДАННЫЕ";
            Refresh();
        }
        private void RentStorage()
        {
            if (requestInFlight || storageState?.plans == null || storageState.plans.Length == 0) return;
            var plan = storageState.plans[Mathf.Clamp(selectedPlan, 0, storageState.plans.Length - 1)];
            requestInFlight = true; notice = "ОФОРМЛЕНИЕ АРЕНДЫ..."; Refresh();
            StartCoroutine(DLWFreeMeridianLogisticsService.Rent(stationId, StationObjectId, locationId,
                plan.id, plan.discountedPriceSol, StorageMutationCompleted));
        }
        private void Transfer(string operation)
        {
            var lease = CurrentLease(); if (requestInFlight || lease == null || !lease.active) return;
            requestInFlight = true; notice = operation == "deposit" ? "ПРИЁМ ТОВАРА..." : "ВЫДАЧА ТОВАРА..."; Refresh();
            StartCoroutine(DLWFreeMeridianLogisticsService.Transfer(stationId, StationObjectId, locationId,
                operation, ResourceIds[selectedResource], 1, lease.revision, StorageMutationCompleted));
        }
        private void StorageMutationCompleted(DLWFreeMeridianLogisticsService.StorageResponse response)
        {
            requestInFlight = false; storageState = response;
            notice = response != null && response.success ? "ОПЕРАЦИЯ ПОДТВЕРЖДЕНА" : "ОТКАЗ: " + (response?.error ?? "нет ответа");
            Refresh();
        }

        private void SendCargo()
        {
            var lease = CurrentLease(); var caravan = DockedCaravan();
            if (requestInFlight || lease == null || caravan == null) { notice = "НУЖНЫ АКТИВНОЕ ХРАНИЛИЩЕ И КОВЧЕГ У ПРИЧАЛА"; Refresh(); return; }
            int discount = shipmentState?.reputation?.tier?.ticketDiscountPercent ?? 0;
            var request = new DLWFreeMeridianLogisticsService.ShipmentCreateRequest
            {
                caravanId = "free-meridian-caravan-" + caravan.ShipId, providerId = stationId,
                providerObjectId = StationObjectId, locationId = locationId, targetLocationId = locationId == "32" ? "36" : "32",
                resourceId = ResourceIds[selectedResource], sourceType = "station_storage", sourceStationId = stationId,
                insuranceId = "basic", amount = 1, expectedStorageRevision = lease.revision,
                expectedPriceSol = DLWFreeMeridianLogisticsService.EstimateShipmentPrice(1, 27, discount, "basic")
            };
            requestInFlight = true; notice = "ОФОРМЛЕНИЕ ГРУЗА НА КОВЧЕГ..."; Refresh();
            StartCoroutine(DLWFreeMeridianLogisticsService.CreateShipment(request, ShipmentMutationCompleted));
        }
        private DLWFreeMeridianCaravanSnapshot DockedCaravan()
        {
            foreach (var pair in DLWFreeMeridianOnlineRegistry.AllCaravans)
                if (pair.Value != null && pair.Value.CurrentStationId == stationId &&
                    (pair.Value.Phase == "docked" || pair.Value.Phase == "station_stop")) return pair.Value;
            return null;
        }
        private void ShipmentMutationCompleted(DLWFreeMeridianLogisticsService.ShipmentResponse response)
        {
            requestInFlight = false; shipmentState = response;
            notice = response != null && response.success ? "ГРУЗ ПРИНЯТ К ПЕРЕВОЗКЕ" : "ОТКАЗ: " + (response?.error ?? "нет ответа");
            Refresh();
        }

        private void PickupCargo()
        {
            if (requestInFlight || shipmentState?.shipments == null) return;
            DLWFreeMeridianLogisticsService.Shipment arrived = null;
            for (int i = 0; i < shipmentState.shipments.Length; i++)
                if (shipmentState.shipments[i] != null && shipmentState.shipments[i].status == "arrived" &&
                    shipmentState.shipments[i].targetLocationId == locationId) { arrived = shipmentState.shipments[i]; break; }
            if (arrived == null) { notice = "В ЭТОМ УЗЛЕ НЕТ ГРУЗА, ГОТОВОГО К ВЫДАЧЕ"; Refresh(); return; }
            requestInFlight = true; notice = "ВЫДАЧА ГРУЗА..."; Refresh();
            StartCoroutine(DLWFreeMeridianLogisticsService.Pickup(arrived, stationId, StationObjectId,
                locationId, ShipmentMutationCompleted));
        }

        private static RectTransform BuildPortraitCard(RectTransform parent, string location)
        {
            RectTransform slot = new GameObject("FreeMeridianPortraitCard", typeof(RectTransform)).GetComponent<RectTransform>();
            slot.SetParent(parent, false); DLWMarketUi.SetAnchors(slot, new Vector2(.035f,.075f), new Vector2(.365f,.735f));
            RectTransform root = new GameObject("Square", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(slot, false);
            AspectRatioFitter aspect = root.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectRatio = 1f; aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            RectTransform viewport = new GameObject("ClippedPortraitViewport", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            viewport.SetParent(root, false); DLWMarketUi.SetAnchors(viewport, new Vector2(.105f,.105f), new Vector2(.895f,.895f));
            AddPortraitLayer(viewport, "Background", "DynastyLegacy/UI/Avatars/dlw_free_meridian_navigation_background_v1");
            AddPortraitLayer(viewport, "Pilot", "DynastyLegacy/UI/Avatars/dlw_free_meridian_pilot_" + (location == "32" ? "female" : "male") + "_v1");
            AddPortraitLayer(root, "Frame", "DynastyLegacy/UI/dlw_free_meridian_avatar_frame_v1");
            return slot;
        }

        private static void AddPortraitLayer(RectTransform parent, string name, string path)
        {
            Image image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false); DLWMarketUi.Stretch(image.rectTransform, Vector2.zero, Vector2.zero);
            image.sprite = global::DownloadedResources.Load<Sprite>(path); image.preserveAspect = false; image.raycastTarget = false;
        }

        private bool Near()
        {
            DLWPlayerCapsuleController capsule = world.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            RectTransform player = capsule != null ? capsule.transform as RectTransform : null;
            return player != null && Vector2.Distance(player.anchoredPosition, station.anchoredPosition) <= 2300f;
        }
        private void Open()
        {
            if (!Near()) return;
            opened = true; minimized = false; panel.SetActive(true); panel.transform.SetAsLastSibling(); Refresh();
            if (tab == 0) LoadTrade(); else if (tab == 1) LoadLogistics();
        }
        private void Close() { opened = minimized = false; panel.SetActive(false); }
        private void Minimize() { if (!opened) return; minimized = true; panel.SetActive(false); }
        private void Restore() { if (!opened || !Near()) return; minimized = false; panel.SetActive(true); panel.transform.SetAsLastSibling(); Refresh(); }
    }
}
