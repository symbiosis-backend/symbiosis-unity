using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [Serializable]
    internal sealed class DLWOnlineImperialWalletSnapshot
    {
        public long solars;
        public long revision;
    }

    internal static class DLWImperialCurrencyService
    {
        internal const string CurrencyName = "ИМПЕРСКИЙ СОЛАР";
        internal const string CurrencyCode = "SOL";
        internal const string IconPath = "DynastyLegacy/dlw_currency_solar_v2";
        internal static event Action CurrencyChanged;
        internal static long Solars { get; private set; }
        internal static long Revision { get; private set; }

        private static string walletSession;

        internal static bool TryGetCurrent(out long solars,out long revision)
        {
            solars=0;revision=0;
            if(Revision<=0 || !string.Equals(walletSession,ProfileService.GetCurrentSessionToken(),StringComparison.Ordinal))return false;
            solars=Solars;revision=Revision;return true;
        }

        internal static void ApplyServer(DLWOnlineImperialWalletSnapshot snapshot, bool playCreditSound = true)
        {
            if (snapshot == null || snapshot.revision <= 0)
                return;
            string session = ProfileService.GetCurrentSessionToken();
            if (string.IsNullOrWhiteSpace(session))
                return;
            // SOL belongs to the profile wallet; switching characters does not open a new wallet.
            bool sameWallet = string.Equals(walletSession, session, StringComparison.Ordinal);
            if (sameWallet && snapshot.revision <= Revision)
                return;

            long value = Math.Max(0L, snapshot.solars);
            long delta = sameWallet && Revision > 0 && snapshot.revision > Revision
                ? value - Solars : 0L;
            bool changed = !sameWallet || value != Solars || snapshot.revision != Revision;
            walletSession = session;
            Solars = value;
            Revision = Math.Max(0L, snapshot.revision);
            if (changed)
                CurrencyChanged?.Invoke();
            if (delta != 0) DLWScrapPickupFeed.ReportCurrency(delta);
            if (playCreditSound && delta > 0 && (AppSettings.I == null || AppSettings.I.SoundEnabled))
            {
                AudioClip clip = global::DownloadedResources.Load<AudioClip>("DynastyLegacy/moneysound");
                if (clip != null)
                {
                    var playback = new GameObject("SolCreditSound");
                    var source = playback.AddComponent<AudioSource>();
                    source.spatialBlend = 0f;
                    source.PlayOneShot(clip);
                    UnityEngine.Object.Destroy(playback, clip.length);
                }
            }
        }
    }

    internal sealed class DLWMerchantBuyerSnapshot
    {
        internal int ShipId;
        internal string HomeLocationId;
        internal string LocationId;
        internal string Status;
        internal string RouteStage;
        internal string StationObjectId;
        internal string RouteDirection;
        internal int RouteIndex;
        internal string RouteLabel;
        internal string RouteMode;
        internal long RouteStartedUnix;
        internal long RouteEndsUnix;
        internal Vector2 Position;
        internal Vector2 RouteStart;
        internal Vector2 RouteEnd;
        internal float Health;
        internal float MaximumHealth;
        internal int CargoWeight;
        internal int CargoCapacity;
        internal string[] AcceptedResources = Array.Empty<string>();
        internal string[] CargoResourceIds = Array.Empty<string>();
        internal int[] CargoAmounts = Array.Empty<int>();
    }

    internal static class DLWOnlineMerchantBuyerRegistry
    {
        private static readonly Dictionary<int, DLWMerchantBuyerSnapshot> States =
            new Dictionary<int, DLWMerchantBuyerSnapshot>();
        private static readonly HashSet<int> Seen = new HashSet<int>();
        private static bool applyingSnapshot;
        private static bool snapshotChanged;
        internal static event Action Changed;

        internal static void BeginSnapshot()
        {
            Seen.Clear();
            applyingSnapshot = true;
            snapshotChanged = false;
        }

        internal static void Apply(int shipId, string homeLocationId, string locationId, string status,
            string routeStage, string routeDirection, int routeIndex, string routeLabel, string routeMode,
            long routeStartedUnix, long routeEndsUnix,
            float routeStartX, float routeStartY, float routeEndX, float routeEndY, float x, float y,
            float health, float maximumHealth, int cargoWeight, int cargoCapacity,
            string[] acceptedResources, string[] cargoResourceIds, int[] cargoAmounts, string stationObjectId = null)
        {
            if (shipId <= 0)
                return;
            Seen.Add(shipId);
            States[shipId] = new DLWMerchantBuyerSnapshot
            {
                ShipId = shipId,
                HomeLocationId = homeLocationId ?? string.Empty,
                LocationId = locationId ?? string.Empty,
                Status = status ?? string.Empty,
                RouteStage = routeStage ?? string.Empty,
                StationObjectId = stationObjectId ?? string.Empty,
                RouteDirection = routeDirection ?? string.Empty,
                RouteIndex = Mathf.Max(0, routeIndex),
                RouteLabel = routeLabel ?? string.Empty,
                RouteMode = routeMode ?? string.Empty,
                RouteStartedUnix = Math.Max(0L, routeStartedUnix),
                RouteEndsUnix = Math.Max(routeStartedUnix, routeEndsUnix),
                Position = new Vector2(x, y),
                RouteStart = new Vector2(routeStartX, routeStartY),
                RouteEnd = new Vector2(routeEndX, routeEndY),
                Health = Mathf.Max(0f, health),
                MaximumHealth = Mathf.Max(1f, maximumHealth),
                CargoWeight = Mathf.Max(0, cargoWeight),
                CargoCapacity = Mathf.Max(1, cargoCapacity),
                AcceptedResources = acceptedResources ?? Array.Empty<string>(),
                CargoResourceIds = cargoResourceIds ?? Array.Empty<string>(),
                CargoAmounts = cargoAmounts ?? Array.Empty<int>()
            };
            if (applyingSnapshot)
                snapshotChanged = true;
            else
                Changed?.Invoke();
        }

        internal static IReadOnlyDictionary<int, DLWMerchantBuyerSnapshot> All => States;

        internal static void EndSnapshot()
        {
            List<int> stale = null;
            foreach (int shipId in States.Keys)
            {
                if (Seen.Contains(shipId)) continue;
                stale ??= new List<int>();
                stale.Add(shipId);
            }
            if (stale != null)
            {
                for (int i = 0; i < stale.Count; i++) States.Remove(stale[i]);
                snapshotChanged = true;
            }
            applyingSnapshot = false;
            if (snapshotChanged)
                Changed?.Invoke();
            snapshotChanged = false;
        }
    }

    internal static class DLWMerchantFactionCatalog
    {
        internal const string FactionId = "imperial_suppliers_league";
        internal const string FactionName = "ЛИГА ИМПЕРСКИХ СНАБЖЕНЦЕВ";
        internal const string UnitName = "СКУПЩИК";
        internal const string ShipSpritePath = "DynastyLegacy/dlw_imperial_suppliers_buyer_v1";

        internal static string LocationId(string sceneName)
        {
            if (sceneName == DynastyDistrictCatalog.ResourceFieldsScene) return "16";
            if (sceneName == DynastyDistrictCatalog.SlumsScene) return "19";
            if (sceneName == "DLW_Vineyards") return "31";
            if (sceneName == "DLW_Farmlands") return "33";
            if (sceneName == DynastyDistrictCatalog.MarketScene) return "7";
            if (sceneName == DynastyDistrictCatalog.CraftsmenDistrictScene) return "11";
            if (sceneName == DynastyDistrictCatalog.MilitaryDistrictScene) return "4";
            if (sceneName == DynastyDistrictCatalog.GateScene ||
                sceneName == DynastyDistrictCatalog.GateGuardScene)
            {
                string remembered = PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey, string.Empty);
                string entry = DLWOrbitalRouteCatalog.ResolveCurrentEntryNode(sceneName, remembered);
                if (entry == DynastyOrbitCatalog.NorthGateEntryId ||
                    entry == DynastyOrbitCatalog.LeftGuardEntryId ||
                    entry == DynastyOrbitCatalog.RightGuardEntryId)
                    return entry;
            }
            return string.Empty;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWMerchantFactionSceneBootstrap : MonoBehaviour
    {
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
            if (!scene.IsValid() || scene.name == DynastyDistrictCatalog.WorldScene)
                return;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].GetComponentInChildren<DLWMerchantFactionSceneBootstrap>(true) != null)
                    return;
            }
            GameObject host = new GameObject("DLW_MerchantFactionSceneRuntime");
            SceneManager.MoveGameObjectToScene(host, scene);
            host.AddComponent<DLWMerchantFactionSceneBootstrap>();
        }

        private IEnumerator Start()
        {
            float expires = Time.unscaledTime + 8f;
            RectTransform world = null;
            RectTransform safe = null;
            while (Time.unscaledTime < expires && (world == null || safe == null))
            {
                RectTransform[] rects = FindObjectsByType<RectTransform>(FindObjectsInactive.Include);
                for (int i = 0; i < rects.Length; i++)
                {
                    if (rects[i].name == "WorldObjects") world = rects[i];
                    else if (rects[i].name == "SafeArea") safe = rects[i];
                }
                if (world == null || safe == null) yield return null;
            }
            if (safe != null)
                DLWImperialWalletWindow.Create(safe);
            string locationId = DLWMerchantFactionCatalog.LocationId(SceneManager.GetActiveScene().name);
            if (world != null && safe != null && !string.IsNullOrEmpty(locationId))
                gameObject.AddComponent<DLWMerchantBuyerSceneController>().Initialize(world, safe, locationId);
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWMerchantBuyerSceneController : MonoBehaviour
    {
        private readonly Dictionary<int, DLWMerchantBuyerEntity> entities =
            new Dictionary<int, DLWMerchantBuyerEntity>();
        private readonly List<DLWOrbitalObstacle> navigationObstacles = new List<DLWOrbitalObstacle>(48);
        private RectTransform worldRoot;
        private RectTransform safeArea;
        private RectTransform layer;
        private RectTransform player;
        private string locationId;
        private Sprite shipSprite;
        private DLWMerchantTradeWindow tradeWindow;
        private float nextObstacleRefreshTime;

        internal void Initialize(RectTransform world, RectTransform safe, string id)
        {
            worldRoot = world;
            safeArea = safe;
            locationId = id;
            shipSprite = global::DownloadedResources.Load<Sprite>(DLWMerchantFactionCatalog.ShipSpritePath);
            layer = new GameObject("ImperialSuppliersLeague", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(worldRoot, false);
            Stretch(layer);
            DLWPlayerCapsuleController capsule = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            player = capsule != null ? capsule.transform as RectTransform : null;
            if (player != null) player.SetAsLastSibling();
            tradeWindow = DLWMerchantTradeWindow.Create(safeArea, player);
            DLWOnlineMerchantBuyerRegistry.Changed += Synchronize;
            Synchronize();
        }

        private void OnDestroy() => DLWOnlineMerchantBuyerRegistry.Changed -= Synchronize;

        private void Update()
        {
            if (player == null && worldRoot != null)
            {
                DLWPlayerCapsuleController capsule = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
                player = capsule != null ? capsule.transform as RectTransform : null;
                if (player != null) player.SetAsLastSibling();
            }
            if (worldRoot != null && Time.unscaledTime >= nextObstacleRefreshTime)
            {
                navigationObstacles.Clear();
                navigationObstacles.AddRange(worldRoot.GetComponentsInChildren<DLWOrbitalObstacle>(true));
                nextObstacleRefreshTime = Time.unscaledTime + 1.1f;
            }
            foreach (DLWMerchantBuyerEntity entity in entities.Values)
                entity.Tick(player, tradeWindow, navigationObstacles);
        }

        private void Synchronize()
        {
            if (layer == null) return;
            bool obstacleHierarchyChanged = false;
            HashSet<int> current = new HashSet<int>();
            foreach (KeyValuePair<int, DLWMerchantBuyerSnapshot> pair in DLWOnlineMerchantBuyerRegistry.All)
            {
                if (pair.Value.LocationId != locationId) continue;
                current.Add(pair.Key);
                if (!entities.TryGetValue(pair.Key, out DLWMerchantBuyerEntity entity))
                {
                    entity = DLWMerchantBuyerEntity.Create(layer, shipSprite, pair.Value);
                    entities.Add(pair.Key, entity);
                    obstacleHierarchyChanged = true;
                }
                entity.Apply(pair.Value);
            }
            List<int> stale = null;
            foreach (int shipId in entities.Keys)
            {
                if (current.Contains(shipId)) continue;
                stale ??= new List<int>();
                stale.Add(shipId);
            }
            if (stale != null)
            {
                for (int i = 0; i < stale.Count; i++)
                {
                    if (entities[stale[i]] != null) Destroy(entities[stale[i]].gameObject);
                    entities.Remove(stale[i]);
                }
                obstacleHierarchyChanged = true;
            }
            if (!obstacleHierarchyChanged) return;
            navigationObstacles.Clear();
            navigationObstacles.AddRange(worldRoot.GetComponentsInChildren<DLWOrbitalObstacle>(true));
            nextObstacleRefreshTime = Time.unscaledTime + 1.1f;
            DLWPlayerCapsuleController capsule = worldRoot != null
                ? worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true) : null;
            capsule?.RefreshObstacles();
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        }
    }

    internal sealed class DLWMerchantBuyerEntity : MonoBehaviour
    {
        private RectTransform rect;
        private RectTransform body;
        private Button tradeButton;
        private TMP_Text statusText;
        private Image healthFill;
        private DLWPatrolEngineTrailGraphic engineTrail;
        private DLWOrbitalObstacle ownObstacle;
        private DLWWorldInteractionTarget interactionTarget;
        private DLWMerchantBuyerSnapshot state;
        private bool hasInitialPosition;
        private bool interactionEnabled;
        private DLWMerchantTradeWindow activeTradeWindow;
        private Vector2 patrolVelocity;
        private CanvasGroup vesselVisibility;

        internal static DLWMerchantBuyerEntity Create(RectTransform parent, Sprite sprite,
            DLWMerchantBuyerSnapshot snapshot)
        {
            RectTransform root = new GameObject("MerchantBuyer_" + snapshot.ShipId, typeof(RectTransform))
                .GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(430f, 600f);
            DLWMerchantBuyerEntity entity = root.gameObject.AddComponent<DLWMerchantBuyerEntity>();
            entity.rect = root;
            entity.vesselVisibility = root.gameObject.AddComponent<CanvasGroup>();

            RectTransform visual = new GameObject("FlightVisual", typeof(RectTransform)).GetComponent<RectTransform>();
            visual.SetParent(root, false);
            visual.anchorMin = Vector2.zero; visual.anchorMax = Vector2.one;
            visual.offsetMin = Vector2.zero; visual.offsetMax = Vector2.zero;
            entity.body = visual;

            GameObject trailObject = new GameObject("EngineTrail", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(DLWPatrolEngineTrailGraphic));
            RectTransform trailRect = trailObject.GetComponent<RectTransform>();
            trailRect.SetParent(visual, false);
            trailRect.anchorMin = trailRect.anchorMax = new Vector2(0.5f, 0f);
            trailRect.pivot = new Vector2(0.5f, 1f);
            trailRect.anchoredPosition = new Vector2(0f, 92f);
            trailRect.sizeDelta = new Vector2(30f, 120f);
            entity.engineTrail = trailObject.GetComponent<DLWPatrolEngineTrailGraphic>();
            entity.engineTrail.raycastTarget = false;
            entity.engineTrail.color = new Color(0.18f, 0.86f, 1f, 0f);

            Image ship = DLWMarketUi.CreateImage(visual, "BuyerShip", Color.white);
            ship.sprite = sprite; ship.preserveAspect = true; ship.raycastTarget = false;
            ship.rectTransform.anchorMin = Vector2.zero; ship.rectTransform.anchorMax = Vector2.one;
            ship.rectTransform.offsetMin = Vector2.zero; ship.rectTransform.offsetMax = Vector2.zero;
            entity.ownObstacle = root.gameObject.AddComponent<DLWOrbitalObstacle>();
            entity.ownObstacle.Configure(Vector2.zero, new Vector2(145f, 230f));

            TMP_Text label = DLWMarketUi.CreateText(root, "UnitLabel", "СКУПЩИК  ·  ЛИГА СНАБЖЕНЦЕВ",
                19f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(label.rectTransform, new Vector2(-0.3f, -0.12f), new Vector2(1.3f, 0.02f));
            label.color = new Color(1f, 0.67f, 0.18f, 1f);
            entity.statusText = DLWMarketUi.CreateText(root, "Status", string.Empty, 14f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(entity.statusText.rectTransform, new Vector2(-0.2f, -0.21f), new Vector2(1.2f, -0.09f));
            entity.statusText.color = new Color(0.28f, 0.88f, 1f, 1f);

            Image health = DLWMarketUi.CreatePanel(root, "Health", new Color(0.02f, 0.05f, 0.06f, 0.95f),
                new Color(0.22f, 0.76f, 0.86f, 0.9f));
            DLWMarketUi.SetAnchors(health.rectTransform, new Vector2(0.16f, -0.29f), new Vector2(0.84f, -0.25f));
            entity.healthFill = DLWMarketUi.CreateImage(health.rectTransform, "Fill",
                new Color(0.2f, 0.85f, 0.62f, 1f));
            entity.healthFill.rectTransform.anchorMin = Vector2.zero;
            entity.healthFill.rectTransform.anchorMax = Vector2.one;
            entity.healthFill.rectTransform.offsetMin = Vector2.zero;
            entity.healthFill.rectTransform.offsetMax = Vector2.zero;

            entity.tradeButton = DLWMarketUi.CreateButton(root, "Trade", "ТОРГОВАТЬ",
                new Color(0.08f, 0.18f, 0.14f, 0.98f), new Color(1f, 0.72f, 0.24f, 1f), () => { }, 18f);
            entity.tradeButton.onClick.RemoveAllListeners();
            entity.tradeButton.onClick.AddListener(entity.OpenTradeWindow);
            DLWMarketUi.SetAnchors(entity.tradeButton.image.rectTransform,
                new Vector2(0.13f, 0.39f), new Vector2(0.87f, 0.52f));
            entity.tradeButton.gameObject.SetActive(false);
            entity.interactionTarget = DLWWorldInteractionTarget.Attach(root, DLWInteractionTargetKind.Npc,
                "merchant-buyer-" + snapshot.ShipId, "СКУПЩИК №" + snapshot.ShipId,
                DLWMerchantFactionCatalog.FactionName, new Vector2(470f, 610f));
            entity.Apply(snapshot);
            return entity;
        }

        internal void Apply(DLWMerchantBuyerSnapshot snapshot)
        {
            state = snapshot;
            activeTradeWindow?.UpdateBuyer(snapshot);
            if (rect != null && !hasInitialPosition)
            {
                rect.anchoredPosition = EvaluatePosition(snapshot);
                hasInitialPosition = true;
            }
            if (healthFill != null)
                healthFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(snapshot.Health / snapshot.MaximumHealth), 1f);
            if (statusText != null)
                statusText.text = snapshot.RouteStage == "buying"
                    ? "ПРИНИМАЕТ ГРУЗ  ·  " + snapshot.CargoWeight + "/" + snapshot.CargoCapacity
                    : !string.IsNullOrWhiteSpace(snapshot.RouteLabel)
                        ? snapshot.RouteLabel
                        : snapshot.RouteStage == "unloading_market" ? "РАЗГРУЗКА В УЗЛЕ №7" : "В РЕЙСЕ";
        }

        internal void Tick(RectTransform player, DLWMerchantTradeWindow window,
            List<DLWOrbitalObstacle> obstacles)
        {
            if (state == null || rect == null) return;
            bool entering = state.RouteStage == "station_enter";
            bool exiting = state.RouteStage == "station_exit";
            bool inside = state.RouteStage == "station_inside";
            float dockProgress = Mathf.Clamp01((float)((DLWImperialWorldClock.UtcNowSeconds -
                state.RouteStartedUnix) / Math.Max(1d, state.RouteEndsUnix - state.RouteStartedUnix)));
            dockProgress = dockProgress * dockProgress * (3f - 2f * dockProgress);
            float vesselScale = entering ? Mathf.Lerp(1f, .18f, dockProgress)
                : exiting ? Mathf.Lerp(.18f, 1f, dockProgress) : inside ? .18f : 1f;
            if (body != null) body.localScale = Vector3.one * vesselScale;
            if (vesselVisibility != null)
            {
                vesselVisibility.alpha = inside ? 0f : 1f;
                vesselVisibility.blocksRaycasts = !inside && !entering && !exiting;
            }
            if (ownObstacle != null) ownObstacle.enabled = !inside && !entering && !exiting;
            float time = Time.unscaledTime + state.ShipId * 0.013f;
            bool routeFlight = state.RouteMode == "flight" && state.RouteEndsUnix > state.RouteStartedUnix &&
                (state.RouteEnd - state.RouteStart).sqrMagnitude > 4f;
            bool tradeHold = state.RouteMode == "trade_hold" ||
                (window != null && window.IsTradingShip(state.ShipId));
            bool patrol = state.RouteStage == "buying" && state.RouteMode == "patrol" && !tradeHold;
            if (patrol)
                SimulatePatrol(Time.unscaledDeltaTime, obstacles);
            else if (tradeHold)
            {
                patrolVelocity = Vector2.MoveTowards(patrolVelocity, Vector2.zero, 240f * Time.unscaledDeltaTime);
                rect.anchoredPosition = Vector2.Lerp(rect.anchoredPosition, EvaluatePosition(state),
                    1f - Mathf.Exp(-2.8f * Time.unscaledDeltaTime));
            }
            else
            {
                patrolVelocity = Vector2.zero;
                rect.anchoredPosition = EvaluatePosition(state);
            }
            if (body != null)
            {
                Vector2 facingVelocity = patrol ? patrolVelocity : routeFlight ? state.RouteEnd - state.RouteStart : Vector2.zero;
                if (facingVelocity.sqrMagnitude > 9f)
                {
                    float heading = Mathf.Atan2(facingVelocity.y, facingVelocity.x) * Mathf.Rad2Deg - 90f;
                    body.localRotation = Quaternion.Slerp(body.localRotation,
                        Quaternion.Euler(0f, 0f, heading), 1f - Mathf.Exp(-2.4f * Time.unscaledDeltaTime));
                }
            }
            if (engineTrail != null)
                engineTrail.SetThrust(routeFlight ? 0.72f + Mathf.Sin(time * 4.2f) * 0.08f
                    : patrol ? 0.25f + Mathf.Sin(time * 2.5f) * 0.035f : 0f);
            bool close = player != null && state.RouteStage == "buying" &&
                Vector2.Distance(player.anchoredPosition, rect.anchoredPosition) <= 560f;
            activeTradeWindow = window;
            bool canInteract = close && window != null;
            bool showButton = close && (window == null || !window.IsOpen);
            if (tradeButton.gameObject.activeSelf != showButton)
                tradeButton.gameObject.SetActive(showButton);
            if (interactionEnabled != canInteract)
            {
                interactionEnabled = canInteract;
                interactionTarget?.SetPrimaryAction(canInteract ? OpenTradeWindow : null);
            }
        }

        private void OpenTradeWindow()
        {
            if (interactionEnabled && activeTradeWindow != null && state != null)
                activeTradeWindow.Open(state);
        }

        private void SimulatePatrol(float deltaTime, List<DLWOrbitalObstacle> obstacles)
        {
            if (deltaTime <= 0f) return;
            Vector2 serverPosition = EvaluatePosition(state);
            Vector2 routeDirection = state.RouteEnd - state.RouteStart;
            Vector2 forward = routeDirection.sqrMagnitude > 1f ? routeDirection.normalized : Vector2.up;
            Vector2 followTarget = Vector2.Lerp(serverPosition, state.RouteEnd, 0.08f);
            Vector2 delta = followTarget - rect.anchoredPosition;
            float desiredSpeed = Mathf.Clamp(delta.magnitude * 0.72f + 34f, 48f, 122f);
            Vector2 desiredVelocity = delta.sqrMagnitude > 1f ? delta.normalized * desiredSpeed : forward * 42f;
            desiredVelocity += CalculateAvoidance(obstacles, patrolVelocity.sqrMagnitude > 9f
                ? patrolVelocity : desiredVelocity) * 235f;
            desiredVelocity = Vector2.ClampMagnitude(desiredVelocity, 128f);
            patrolVelocity = Vector2.MoveTowards(patrolVelocity, desiredVelocity, 62f * deltaTime);
            Vector2 next = rect.anchoredPosition + patrolVelocity * deltaTime;
            ResolveCollisions(ref next, obstacles);
            next.x = Mathf.Clamp(next.x, -4780f, 4780f);
            next.y = Mathf.Clamp(next.y, -2580f, 2580f);
            rect.anchoredPosition = next;
        }

        private Vector2 CalculateAvoidance(List<DLWOrbitalObstacle> obstacles, Vector2 velocity)
        {
            if (obstacles == null || velocity.sqrMagnitude < 1f) return Vector2.zero;
            Vector2 steering = Vector2.zero;
            for (int i = 0; i < obstacles.Count; i++)
            {
                DLWOrbitalObstacle obstacle = obstacles[i];
                if (obstacle == null || obstacle == ownObstacle || !obstacle.IsActive) continue;
                if (obstacle.TryGetAvoidance(rect.anchoredPosition, velocity, new Vector2(155f, 240f),
                        470f, state.ShipId, out Vector2 candidate))
                    steering += candidate;
            }
            return Vector2.ClampMagnitude(steering, 1f);
        }

        private void ResolveCollisions(ref Vector2 position, List<DLWOrbitalObstacle> obstacles)
        {
            if (obstacles == null) return;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < obstacles.Count; i++)
                {
                    DLWOrbitalObstacle obstacle = obstacles[i];
                    if (obstacle == null || obstacle == ownObstacle || !obstacle.IsActive) continue;
                    obstacle.ResolveCollision(ref position, new Vector2(155f, 240f), ref patrolVelocity);
                }
            }
        }

        private static Vector2 EvaluatePosition(DLWMerchantBuyerSnapshot snapshot)
        {
            if (snapshot == null) return Vector2.zero;
            if ((snapshot.RouteMode != "flight" && snapshot.RouteMode != "patrol") ||
                snapshot.RouteEndsUnix <= snapshot.RouteStartedUnix)
                return snapshot.Position;
            double duration = Math.Max(1d, snapshot.RouteEndsUnix - snapshot.RouteStartedUnix);
            float progress = Mathf.Clamp01((float)((DLWImperialWorldClock.UtcNowSeconds -
                snapshot.RouteStartedUnix) / duration));
            progress = progress * progress * (3f - 2f * progress);
            return Vector2.LerpUnclamped(snapshot.RouteStart, snapshot.RouteEnd, progress);
        }
    }

    internal sealed class DLWMerchantTradeWindow : MonoBehaviour
    {
        private GameObject root;
        private RectTransform player;
        private DLWMerchantBuyerSnapshot buyer;
        private DLWSalvageInventoryState inventory;
        private TMP_Text balance;
        private TMP_Text capacity;
        private TMP_Text result;
        private float nextHoldRefreshTime;
        private readonly TMP_Text[] slotLabels = new TMP_Text[DLWSalvageInventoryState.SlotCount];
        private readonly Button[] slotButtons = new Button[DLWSalvageInventoryState.SlotCount];
        internal bool IsOpen => root != null && root.activeSelf;
        internal bool IsTradingShip(int shipId) => IsOpen && buyer != null && buyer.ShipId == shipId;

        internal static DLWMerchantTradeWindow Create(RectTransform parent, RectTransform player)
        {
            Image panel = DLWMarketUi.CreatePanel(parent, "MerchantBuyerTradeWindow",
                new Color(0.008f, 0.027f, 0.035f, 0.99f), new Color(1f, 0.66f, 0.16f, 1f));
            DLWGameplayModalGuard.Attach(panel.gameObject);
            DLWMarketUi.SetAnchors(panel.rectTransform, new Vector2(0.12f, 0.12f), new Vector2(0.88f, 0.88f));
            panel.raycastTarget = true;
            DLWMerchantTradeWindow window = panel.gameObject.AddComponent<DLWMerchantTradeWindow>();
            window.root = panel.gameObject;
            window.player = player;
            window.inventory = DLWSalvageInventoryState.Load();
            window.Build(panel.rectTransform);
            panel.gameObject.SetActive(false);
            return window;
        }

        private void Build(RectTransform parent)
        {
            TMP_Text title = DLWMarketUi.CreateText(parent, "Title", "СКУПЩИК  ·  ЛИГА ИМПЕРСКИХ СНАБЖЕНЦЕВ",
                25f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.035f, 0.88f), new Vector2(0.72f, 0.97f));
            title.color = new Color(1f, 0.71f, 0.22f, 1f);
            balance = DLWMarketUi.CreateText(parent, "Balance", string.Empty, 19f,
                FontStyles.Bold, TextAlignmentOptions.Right);
            DLWMarketUi.SetAnchors(balance.rectTransform, new Vector2(0.61f, 0.88f), new Vector2(0.83f, 0.97f));
            balance.color = new Color(0.25f, 0.86f, 1f, 1f);
            Button close = DLWMarketUi.CreateButton(parent, "Close", "ЗАКРЫТЬ  ×",
                new Color(0.13f, 0.04f, 0.035f, 1f), Color.white, Close, 16f);
            DLWMarketUi.SetAnchors(close.image.rectTransform, new Vector2(0.84f, 0.89f), new Vector2(0.965f, 0.96f));
            capacity = DLWMarketUi.CreateText(parent, "Capacity", string.Empty, 17f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(capacity.rectTransform, new Vector2(0.08f, 0.77f), new Vector2(0.92f, 0.85f));
            capacity.color = new Color(0.74f, 0.9f, 0.94f, 1f);
            for (int i = 0; i < slotButtons.Length; i++)
            {
                int captured = i;
                Image card = DLWMarketUi.CreatePanel(parent, "CargoSlot_" + (i + 1),
                    new Color(0.02f, 0.065f, 0.07f, 1f), new Color(0.18f, 0.7f, 0.66f, 1f));
                float top = 0.72f - i * 0.145f;
                DLWMarketUi.SetAnchors(card.rectTransform, new Vector2(0.08f, top - 0.11f), new Vector2(0.92f, top));
                slotLabels[i] = DLWMarketUi.CreateText(card.rectTransform, "Label", string.Empty, 18f,
                    FontStyles.Bold, TextAlignmentOptions.Left);
                DLWMarketUi.SetAnchors(slotLabels[i].rectTransform, new Vector2(0.035f, 0.08f), new Vector2(0.69f, 0.92f));
                slotLabels[i].color = Color.white;
                slotButtons[i] = DLWMarketUi.CreateButton(card.rectTransform, "Sell", "ПРОДАТЬ СЛОТ",
                    new Color(0.12f, 0.17f, 0.07f, 1f), new Color(1f, 0.72f, 0.24f, 1f),
                    () => SellSlot(captured), 16f);
                DLWMarketUi.SetAnchors(slotButtons[i].image.rectTransform, new Vector2(0.72f, 0.16f), new Vector2(0.97f, 0.84f));
            }
            result = DLWMarketUi.CreateText(parent, "Result", "Выберите грузовой слот.", 16f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(result.rectTransform, new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.12f));
            result.color = new Color(0.3f, 0.88f, 1f, 1f);
        }

        internal void Open(DLWMerchantBuyerSnapshot snapshot)
        {
            buyer = snapshot;
            inventory = DLWSalvageInventoryState.Load();
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            DLWPlayerCapsuleController capsule = player != null ? player.GetComponent<DLWPlayerCapsuleController>() : null;
            capsule?.HoldPosition(); capsule?.SetMovementLocked(true);
            DLWOnlineWorldRuntime.TrySetMerchantBuyerInteraction(snapshot.ShipId, true);
            nextHoldRefreshTime = Time.unscaledTime + 3f;
            Refresh();
        }

        internal void UpdateBuyer(DLWMerchantBuyerSnapshot snapshot)
        {
            if (!IsTradingShip(snapshot.ShipId)) return;
            buyer = snapshot;
            if (snapshot.RouteStage != "buying") Close();
            else Refresh();
        }

        private void Update()
        {
            if (!IsOpen || buyer == null || Time.unscaledTime < nextHoldRefreshTime) return;
            if (DLWOnlineWorldRuntime.TrySetMerchantBuyerInteraction(buyer.ShipId, true))
                nextHoldRefreshTime = Time.unscaledTime + 3f;
            else
                nextHoldRefreshTime = Time.unscaledTime + 0.5f;
        }

        private void Close()
        {
            if (buyer != null)
                DLWOnlineWorldRuntime.TrySetMerchantBuyerInteraction(buyer.ShipId, false);
            root.SetActive(false);
            DLWPlayerCapsuleController capsule = player != null ? player.GetComponent<DLWPlayerCapsuleController>() : null;
            capsule?.HoldPosition(); capsule?.SetMovementLocked(false);
            buyer = null;
        }

        private void SellSlot(int index)
        {
            if (buyer == null || inventory == null) return;
            string resourceId = inventory.GetSlotResourceId(index);
            int amount = inventory.GetSlotAmount(index);
            if (amount <= 0 || !Accepts(resourceId)) return;
            for (int i = 0; i < slotButtons.Length; i++) slotButtons[i].interactable = false;
            result.text = "ПЕРЕДАЧА ГРУЗА…";
            bool started = DLWOnlineWorldRuntime.TrySellToMerchantBuyer(buyer.ShipId, resourceId, amount,
                (success, sold, paid) =>
                {
                    result.text = success ? "ПРОДАНО " + sold + " ЕД.  ·  +" + paid.ToString("0.###") + " SOL"
                        : "СДЕЛКА НЕ ПОДТВЕРЖДЕНА СЕРВЕРОМ";
                    result.color = success ? new Color(0.3f, 0.9f, 0.55f, 1f) : new Color(1f, 0.35f, 0.22f, 1f);
                    Refresh();
                });
            if (!started)
            {
                result.text = "ТРЕБУЕТСЯ АКТИВНОЕ ПОДКЛЮЧЕНИЕ К МИРУ";
                Refresh();
            }
        }

        private bool Accepts(string resourceId)
        {
            if (buyer?.AcceptedResources == null) return false;
            for (int i = 0; i < buyer.AcceptedResources.Length; i++)
                if (buyer.AcceptedResources[i] == resourceId) return true;
            return false;
        }

        private void Refresh()
        {
            if (buyer == null || inventory == null) return;
            balance.text = DLWImperialCurrencyService.Solars + " SOL";
            capacity.text = "ТРЮМ СКУПЩИКА  ·  " + buyer.CargoWeight + "/" + buyer.CargoCapacity +
                "     КУРС ФИКСИРУЕТСЯ ЛИГОЙ";
            for (int i = 0; i < slotButtons.Length; i++)
            {
                string resourceId = inventory.GetSlotResourceId(i);
                int amount = inventory.GetSlotAmount(i);
                bool accepted = amount > 0 && Accepts(resourceId);
                slotLabels[i].text = "СЛОТ " + (i + 1) + "  ·  " +
                    DLWSalvageInventoryState.GetResourceDisplayName(resourceId) + "  ·  " + amount +
                    (accepted ? "" : amount > 0 ? "  ·  НЕ ПРИНИМАЕТСЯ" : "");
                slotButtons[i].interactable = accepted && buyer.RouteStage == "buying";
            }
        }
    }

    internal sealed class DLWImperialWalletWindow : MonoBehaviour
    {
        private const string SummaryPath = "/dynasty/world/economy/summary";
        private static readonly Color Ink = new Color(0.005f, 0.016f, 0.026f, 0.997f);
        private static readonly Color Panel = new Color(0.018f, 0.052f, 0.068f, 0.985f);
        private static readonly Color Gold = new Color(1f, 0.72f, 0.22f, 1f);
        private static readonly Color Cyan = new Color(0.22f, 0.87f, 1f, 1f);
        private static readonly Color Green = new Color(0.3f, 0.9f, 0.56f, 1f);
        private static readonly Color Red = new Color(1f, 0.36f, 0.29f, 1f);
        private static readonly Color Ivory = new Color(0.91f, 0.95f, 0.95f, 1f);
        private static readonly Color Muted = new Color(0.58f, 0.7f, 0.74f, 1f);

        [Serializable] private sealed class EconomyWallet
        {
            public long solars, milliSolars, revision;
        }
        [Serializable] private sealed class EconomyOperation
        {
            public string id, occurredAt, direction, title;
            public long amountMilliSolars;
        }
        [Serializable] private sealed class EconomySummary
        {
            public bool success;
            public string error, serverTime;
            public int periodDays, hiredCount;
            public long incomeMilliSolars, expenseMilliSolars, netMilliSolars;
            public long contractIncomeMilliSolars, tradeIncomeMilliSolars;
            public long serviceExpenseMilliSolars, payrollPaidMilliSolars;
            public long hourlySalarySolars, salaryDebtSolars;
            public EconomyWallet wallet;
            public EconomyOperation[] recent;
        }

        private GameObject window;
        private bool tabletHosted;
        private TMP_Text balance;
        private TMP_Text income;
        private TMP_Text expenses;
        private TMP_Text net;
        private TMP_Text incomeBreakdown;
        private TMP_Text expenseBreakdown;
        private TMP_Text payroll;
        private TMP_Text status;
        private RectTransform operationContent;
        private ScrollRect operationScroll;
        private GameObject summaryPage, detailsPage, historyPage;
        private Button summaryTab, detailsTab, historyTab;
        private int activeTab;
        private Button refreshButton;
        private Button openButton;
        private Image buttonImage;
        private DLWPlayerCapsuleController capsule;
        private DLWOrbitalZoomController zoom;
        private DLWOrbitalTransitSystem transit;
        private bool controlsCaptured, previousCapsuleEnabled, previousZoomEnabled, previousTransitEnabled;
        private bool requestInFlight;
        private int requestGeneration;
        private float operationLayoutWidth = -1f;

        internal static void Create(RectTransform parent)
        {
            if (parent == null || parent.GetComponentInChildren<DLWImperialWalletWindow>(true) != null)
                return;
            RectTransform host = new GameObject("ImperialWalletUI", typeof(RectTransform)).GetComponent<RectTransform>();
            host.SetParent(parent, false);
            host.anchorMin = Vector2.zero; host.anchorMax = Vector2.one;
            host.offsetMin = Vector2.zero; host.offsetMax = Vector2.zero;
            DLWImperialWalletWindow ui = host.gameObject.AddComponent<DLWImperialWalletWindow>();
            ui.Build(host);
        }

        internal static void OpenTablet(RectTransform tablet)
        {
            if (tablet == null) return;
            Transform existing = tablet.Find("TabletEconomyPage");
            DLWImperialWalletWindow ui;
            if (existing != null)
            {
                existing.gameObject.SetActive(true);
                ui = existing.GetComponent<DLWImperialWalletWindow>();
            }
            else
            {
                RectTransform host = new GameObject("TabletEconomyPage", typeof(RectTransform)).GetComponent<RectTransform>();
                host.SetParent(tablet, false);
                host.anchorMin = Vector2.zero; host.anchorMax = Vector2.one;
                host.offsetMin = host.offsetMax = Vector2.zero;
                ui = host.gameObject.AddComponent<DLWImperialWalletWindow>();
                ui.tabletHosted = true;
                ui.Build(host);
                ui.openButton.gameObject.SetActive(false);
            }
            if (!ui.window.activeSelf) ui.Toggle();
            ui.transform.SetAsLastSibling();
        }

        private void Build(RectTransform parent)
        {
            openButton = DLWMarketUi.CreateButton(parent, "WalletTab", "     " + GameLocalization.Text("dlw.wallet.title"),
                new Color(0.018f, 0.07f, 0.085f, 0.96f), new Color(1f, 0.72f, 0.22f, 1f), Toggle, 15f);
            DLWMarketUi.SetAnchors(openButton.image.rectTransform, new Vector2(0.105f, 0.018f), new Vector2(0.225f, 0.072f));
            if (!tabletHosted)
                DLWCollapsibleHudColumns.Register(openButton.image.rectTransform,
                    DLWCollapsibleHudColumns.Side.Left);
            Sprite icon = global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath);
            buttonImage = DLWMarketUi.CreateImage(openButton.image.rectTransform, "SolarIcon", Color.white);
            buttonImage.sprite = icon; buttonImage.preserveAspect = true;
            DLWMarketUi.SetAnchors(buttonImage.rectTransform, new Vector2(0.05f, 0.1f), new Vector2(0.23f, 0.9f));

            Image root = DLWMarketUi.CreatePanel(parent, "WalletWindow", Ink, Gold);
            DLWMarketUi.Stretch(root.rectTransform, tabletHosted ? Vector2.zero : new Vector2(28f, 24f),
                tabletHosted ? Vector2.zero : new Vector2(-28f, -24f));
            root.raycastTarget = true;
            global::MahjongGame.DLWAccountMenuStyle.Surface(root, "panel-shell");
            window = root.gameObject;
            DLWGameplayModalGuard.Attach(window);

            Image logo = global::MahjongGame.DLWAccountMenuStyle.HeaderLogo(root.rectTransform);
            if (logo != null)
            {
                logo.gameObject.name = "WalletDLSLogo";
                DLWMarketUi.SetAnchors(logo.rectTransform, new Vector2(.025f,.875f), new Vector2(.135f,.965f));
            }
            Image largeIcon = DLWMarketUi.CreateImage(root.rectTransform, "SolarIcon", Color.white);
            largeIcon.sprite = icon; largeIcon.preserveAspect = true;
            DLWMarketUi.SetAnchors(largeIcon.rectTransform, new Vector2(.615f,.885f), new Vector2(.655f,.955f));
            TMP_Text title = Text(root.rectTransform, "Title", GameLocalization.Text("dlw.wallet.title"), 34f, Ivory,
                TextAlignmentOptions.Left, new Vector2(.15f,.91f), new Vector2(.52f,.965f), FontStyles.Bold);
            Text(root.rectTransform, "Subtitle", GameLocalization.Text("dlw.wallet.subtitle"), 18f, Muted,
                TextAlignmentOptions.Left, new Vector2(.15f,.865f), new Vector2(.56f,.91f), FontStyles.Normal);
            Image balancePill = Card(root.rectTransform, "BalancePill", new Vector2(.605f,.875f), new Vector2(.855f,.965f), Gold);
            largeIcon.transform.SetParent(balancePill.transform, false);
            largeIcon.raycastTarget = false;
            DLWMarketUi.SetAnchors(largeIcon.rectTransform, new Vector2(.025f,.18f), new Vector2(.17f,.82f));
            balance = Text(balancePill.rectTransform, "Balance", string.Empty, 24f, Cyan,
                TextAlignmentOptions.Center, new Vector2(.18f,.34f), new Vector2(.96f,.9f), FontStyles.Bold);
            Text(balancePill.rectTransform, "BalanceCaption", GameLocalization.Text("dlw.wallet.balance"), 12f, Muted,
                TextAlignmentOptions.Center, new Vector2(.18f,.06f), new Vector2(.96f,.36f), FontStyles.Normal);
            Button close = DLWMarketUi.CreateButton(root.rectTransform, "CloseWallet", "",
                new Color(.13f,.035f,.035f,.98f), Red, Close, 14f);
            global::MahjongGame.DLWAccountMenuStyle.Surface(close.image, "row-shell");
            IconButton(close, "close", Red);
            close.image.rectTransform.anchorMin = close.image.rectTransform.anchorMax = Vector2.one;
            close.image.rectTransform.pivot = Vector2.one;
            close.image.rectTransform.anchoredPosition = new Vector2(-22f,-22f);
            close.image.rectTransform.sizeDelta = new Vector2(64f,64f);

            summaryTab = WalletTab(root.rectTransform, "SummaryTab", "dlw.wallet.tab.summary", .025f, 0);
            detailsTab = WalletTab(root.rectTransform, "DetailsTab", "dlw.wallet.tab.details", .205f, 1);
            historyTab = WalletTab(root.rectTransform, "HistoryTab", "dlw.wallet.tab.history", .385f, 2);
            refreshButton = DLWMarketUi.CreateButton(root.rectTransform, "RefreshWallet", "",
                new Color(.015f,.09f,.115f,.98f), Cyan, RefreshFromServer, 14f);
            global::MahjongGame.DLWAccountMenuStyle.Surface(refreshButton.image, "row-shell");
            DLWMarketUi.SetAnchors(refreshButton.image.rectTransform, new Vector2(.82f,.755f), new Vector2(.88f,.835f));
            IconButton(refreshButton, "refresh", Cyan);

            summaryPage = TabPage(root.rectTransform, "SummaryPage");
            detailsPage = TabPage(root.rectTransform, "DetailsPage");
            historyPage = TabPage(root.rectTransform, "HistoryPage");

            income = Metric(summaryPage.transform, "Income", GameLocalization.Text("dlw.wallet.income"), new Vector2(.02f,.65f), new Vector2(.32f,.96f), Green);
            expenses = Metric(summaryPage.transform, "Expenses", GameLocalization.Text("dlw.wallet.expenses"), new Vector2(.35f,.65f), new Vector2(.65f,.96f), Red);
            net = Metric(summaryPage.transform, "Net", GameLocalization.Text("dlw.wallet.net"), new Vector2(.68f,.65f), new Vector2(.98f,.96f), Cyan);
            Image explanation = Card(summaryPage.transform, "EconomyNote", new Vector2(.02f,.05f), new Vector2(.98f,.59f), Cyan);
            Text(explanation.rectTransform, "Title", GameLocalization.Text("dlw.wallet.note"), 19f, Cyan,
                TextAlignmentOptions.Left, new Vector2(.035f,.78f), new Vector2(.965f,.94f), FontStyles.Bold);
            Text(explanation.rectTransform, "Body",
                GameLocalization.Text("dlw.wallet.note1") + "\n" +
                GameLocalization.Text("dlw.wallet.note2") + "\n" +
                GameLocalization.Text("dlw.wallet.note3"), 22f, Ivory,
                TextAlignmentOptions.TopLeft, new Vector2(.035f,.1f), new Vector2(.965f,.75f), FontStyles.Normal);

            Image incomeCard = Card(detailsPage.transform, "IncomeBreakdown", new Vector2(.02f,.08f), new Vector2(.32f,.96f), Green);
            Text(incomeCard.rectTransform, "Caption", GameLocalization.Text("dlw.wallet.income_breakdown"), 18f, Green,
                TextAlignmentOptions.Left, new Vector2(.06f,.83f), new Vector2(.94f,.95f), FontStyles.Bold);
            incomeBreakdown = Text(incomeCard.rectTransform, "Details", "—", 22f, Ivory,
                TextAlignmentOptions.TopLeft, new Vector2(.06f,.1f), new Vector2(.94f,.8f), FontStyles.Normal);
            incomeBreakdown.overflowMode = TextOverflowModes.Overflow;
            Image expenseCard = Card(detailsPage.transform, "ExpenseBreakdown", new Vector2(.35f,.08f), new Vector2(.65f,.96f), Red);
            Text(expenseCard.rectTransform, "Caption", GameLocalization.Text("dlw.wallet.expense_breakdown"), 18f, Red,
                TextAlignmentOptions.Left, new Vector2(.06f,.83f), new Vector2(.94f,.95f), FontStyles.Bold);
            expenseBreakdown = Text(expenseCard.rectTransform, "Details", "—", 22f, Ivory,
                TextAlignmentOptions.TopLeft, new Vector2(.06f,.1f), new Vector2(.94f,.8f), FontStyles.Normal);
            expenseBreakdown.overflowMode = TextOverflowModes.Overflow;
            Image payrollCard = Card(detailsPage.transform, "Payroll", new Vector2(.68f,.08f), new Vector2(.98f,.96f), Gold);
            payroll = Text(payrollCard.rectTransform, "Value", GameLocalization.Text("dlw.wallet.payroll")+"\n—", 15f, Ivory,
                TextAlignmentOptions.TopLeft, new Vector2(.06f,.1f), new Vector2(.94f,.92f), FontStyles.Normal);
            payroll.overflowMode = TextOverflowModes.Overflow;

            Image history = Card(historyPage.transform, "OperationHistory", new Vector2(.02f,.04f), new Vector2(.98f,.96f), Cyan);
            Text(history.rectTransform, "Caption", GameLocalization.Text("dlw.wallet.recent"), 19f, Cyan,
                TextAlignmentOptions.Left, new Vector2(.035f,.91f), new Vector2(.965f,.98f), FontStyles.Bold);
            BuildHistory(history.rectTransform);
            AddOperation(GameLocalization.Text("dlw.wallet.load"), Muted);

            status = Text(root.rectTransform, "Status", "", 13f, Muted, TextAlignmentOptions.Left,
                new Vector2(.025f,.015f), new Vector2(.88f,.07f), FontStyles.Normal);
            ShowTab(0);
            if (gameObject.scene.name == "DLW_ShadowsQuarter" && !tabletHosted)
            {
                ApplySector34Page(root);
                // Balance remains page content; the standard header owns only navigation.
                DLWMarketUi.SetAnchors(balancePill.rectTransform,new Vector2(.48f,.65f),new Vector2(.96f,.735f));
                foreach(GameObject page in new[]{summaryPage,detailsPage,historyPage})
                    if(page!=null)DLWMarketUi.SetAnchors((RectTransform)page.transform,new Vector2(.025f,.09f),new Vector2(.975f,.64f));
                TMP_Text refreshCaption=refreshButton.GetComponentInChildren<TMP_Text>(true);
                if(refreshCaption!=null)refreshCaption.text=GameLocalization.Text("dlw.wallet.refresh");
                DLWMenuScreenHeader.Attach(root.rectTransform,title,close,refresh:refreshButton);
            }
            window.SetActive(false);
            DLWImperialCurrencyService.CurrencyChanged += Refresh;
            Refresh();
        }

        private void ApplySector34Page(Image root)
        {
            Canvas canvas = root.GetComponentInParent<Canvas>();
            if (canvas != null) root.transform.SetParent(canvas.rootCanvas.transform, false);
            root.transform.localScale = Vector3.one;
            root.gameObject.AddComponent<DLWSector34InformationFullscreen>();
            foreach (Image surface in root.GetComponentsInChildren<Image>(true))
            {
                if (surface.name == "GlassSurface") { surface.gameObject.SetActive(false); continue; }
                if (surface == root)
                { surface.overrideSprite = null; surface.sprite = null; surface.color = new Color(.125f,.153f,.161f,1f); }
                else if (surface.GetComponent<Button>() != null || surface.name == "BalancePill" ||
                    surface.name == "Income" || surface.name == "Expenses" || surface.name == "Net" ||
                    surface.name == "EconomyNote" || surface.name == "IncomeBreakdown" ||
                    surface.name == "ExpenseBreakdown" || surface.name == "Payroll" || surface.name == "OperationHistory")
                {
                    surface.overrideSprite = null;
                    surface.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Sector34InformationV01/button");
                    surface.type = Image.Type.Sliced; surface.color = Color.white;
                }
                foreach (Shadow edge in surface.GetComponents<Shadow>()) edge.enabled = false;
            }
            root.transform.Find("WalletDLSLogo")?.gameObject.SetActive(false);
            root.transform.Find("Subtitle")?.gameObject.SetActive(false);
            var title = root.transform.Find("Title") as RectTransform;
            if (title != null) DLWMarketUi.SetAnchors(title,new Vector2(.04f,.865f),new Vector2(.48f,.97f));
            var pill = root.transform.Find("BalancePill") as RectTransform;
            if (pill != null) DLWMarketUi.SetAnchors(pill,new Vector2(.53f,.865f),new Vector2(.86f,.97f));
            var close = root.transform.Find("CloseWallet") as RectTransform;
            if (close != null) DLWMarketUi.SetAnchors(close,new Vector2(.91f,.865f),new Vector2(.975f,.97f));
            float[] lefts = { .04f,.285f,.53f };
            Button[] tabs = { summaryTab,detailsTab,historyTab };
            for(int i=0;i<tabs.Length;i++) DLWMarketUi.SetAnchors(tabs[i].image.rectTransform,
                new Vector2(lefts[i],.745f),new Vector2(lefts[i]+.225f,.84f));
            DLWMarketUi.SetAnchors(refreshButton.image.rectTransform,new Vector2(.87f,.745f),new Vector2(.96f,.84f));
            foreach(TMP_Text label in root.GetComponentsInChildren<TMP_Text>(true))
            {
                DLWCharacterSelectionMenuSkin.ApplyFont(label);
                float size=label.name=="Title"&&label.transform.parent==root.transform?48f:
                    label.name=="Value"?48f:label.name=="BalanceCaption"?26f:label.name=="Status"?28f:34f;
                label.fontSize=label.fontSizeMax=size;label.fontSizeMin=size-4f;label.enableAutoSizing=true;
                label.color=new Color(.90f,.85f,.76f);
            }
            foreach(TMP_Text detail in new[]{incomeBreakdown,expenseBreakdown,payroll})
            {
                detail.fontSize=detail.fontSizeMax=30f;detail.fontSizeMin=30f;detail.enableAutoSizing=false;
                var viewport=new GameObject(detail.name+"Scroll",typeof(RectTransform),typeof(Image),typeof(RectMask2D),typeof(ScrollRect)).GetComponent<RectTransform>();
                viewport.SetParent(detail.transform.parent,false);
                DLWMarketUi.SetAnchors(viewport,detail.rectTransform.anchorMin,detail.rectTransform.anchorMax);
                viewport.GetComponent<Image>().color=new Color(0,0,0,.03f);
                detail.transform.SetParent(viewport,false);
                detail.rectTransform.anchorMin=new Vector2(0,1);detail.rectTransform.anchorMax=Vector2.one;
                detail.rectTransform.pivot=new Vector2(.5f,1);detail.rectTransform.sizeDelta=Vector2.zero;detail.rectTransform.anchoredPosition=Vector2.zero;
                detail.overflowMode=TextOverflowModes.Overflow;
                detail.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
                var scroll=viewport.GetComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=detail.rectTransform;
                scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;
            }
        }

        private Button WalletTab(RectTransform parent, string name, string key, float left, int index)
        {
            Button button = DLWMarketUi.CreateButton(parent, name, GameLocalization.Text(key), Panel, Cyan,
                () => ShowTab(index), 20f);
            global::MahjongGame.DLWAccountMenuStyle.Surface(button.image, "row-shell");
            DLWMarketUi.SetAnchors(button.image.rectTransform, new Vector2(left,.755f), new Vector2(left+.165f,.835f));
            foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
                global::MahjongGame.DLWAccountMenuStyle.Text(label, 20f, Ivory);
            return button;
        }

        private static GameObject TabPage(RectTransform parent, string name)
        {
            RectTransform page = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            page.SetParent(parent, false);
            DLWMarketUi.SetAnchors(page, new Vector2(.025f,.075f), new Vector2(.975f,.72f));
            return page.gameObject;
        }

        private void ShowTab(int index)
        {
            activeTab = Mathf.Clamp(index, 0, 2);
            if (summaryPage != null) summaryPage.SetActive(activeTab == 0);
            if (detailsPage != null) detailsPage.SetActive(activeTab == 1);
            if (historyPage != null) historyPage.SetActive(activeTab == 2);
            SetTabState(summaryTab, activeTab == 0);
            SetTabState(detailsTab, activeTab == 1);
            SetTabState(historyTab, activeTab == 2);
        }

        private static void SetTabState(Button button, bool selected)
        {
            if (button == null) return;
            bool sector34=button.gameObject.scene.name=="DLW_ShadowsQuarter";
            button.image.color = selected ? new Color(.22f,.16f,.075f,1f) : Color.white;
            foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
                label.color = sector34 ? (selected ? new Color(.84f,.69f,.49f) : new Color(.90f,.85f,.76f)) : selected ? Gold : Ivory;
        }

        private void BuildHistory(RectTransform parent)
        {
            Image viewport = DLWMarketUi.CreateImage(parent, "Viewport", new Color(.006f,.022f,.03f,.7f));
            viewport.raycastTarget = true;
            DLWMarketUi.SetAnchors(viewport.rectTransform, new Vector2(.045f,.06f), new Vector2(.955f,.88f));
            viewport.gameObject.AddComponent<RectMask2D>();
            operationContent = new GameObject("Entries", typeof(RectTransform)).GetComponent<RectTransform>();
            operationContent.SetParent(viewport.transform, false);
            operationContent.anchorMin = new Vector2(0f,1f); operationContent.anchorMax = Vector2.one;
            operationContent.pivot = new Vector2(.5f,1f); operationContent.offsetMin = operationContent.offsetMax = Vector2.zero;
            VerticalLayoutGroup layout = operationContent.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10,10,8,8); layout.spacing = 5f;
            layout.childControlHeight = layout.childControlWidth = true;
            layout.childForceExpandHeight = false; layout.childForceExpandWidth = true;
            operationContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            operationScroll = viewport.gameObject.AddComponent<ScrollRect>();
            operationScroll.viewport = viewport.rectTransform; operationScroll.content = operationContent;
            operationScroll.horizontal = false; operationScroll.movementType = ScrollRect.MovementType.Clamped;
            operationScroll.scrollSensitivity = 30f;
        }

        private static Image Card(Transform parent, string name, Vector2 min, Vector2 max, Color accent)
        {
            Image card = DLWMarketUi.CreatePanel(parent, name, Panel, new Color(accent.r,accent.g,accent.b,.68f));
            global::MahjongGame.DLWAccountMenuStyle.Surface(card, "card-shell");
            DLWMarketUi.SetAnchors(card.rectTransform,min,max); return card;
        }

        private static void IconButton(Button button, string key, Color color)
        {
            foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true)) label.gameObject.SetActive(false);
            Image glyph = DLWPhoneHudStyle.Icon(button.image.rectTransform,key,color,32f,0f);
            glyph.rectTransform.anchorMin = glyph.rectTransform.anchorMax = glyph.rectTransform.pivot = new Vector2(.5f,.5f);
            glyph.rectTransform.anchoredPosition = Vector2.zero;
        }

        private static TMP_Text Text(Transform parent, string name, string value, float size, Color color,
            TextAlignmentOptions alignment, Vector2 min, Vector2 max, FontStyles style)
        {
            // This responsive dashboard owns its typography; legacy sector text
            // upscaling/automatic scrolling would overflow the compact summary cards.
            TMP_Text text=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            text.transform.SetParent(parent,false);
            text.text=value; text.fontStyle=style; text.alignment=alignment;
            float maximum=Mathf.Max(12f,size);
            text.fontSize=maximum; text.enableAutoSizing=true;
            text.fontSizeMin=Mathf.Min(maximum,Mathf.Max(11f,size*.62f)); text.fontSizeMax=maximum;
            text.textWrappingMode=TextWrappingModes.Normal; text.overflowMode=TextOverflowModes.Ellipsis;
            text.raycastTarget=false;
            global::MahjongGame.DLWAccountMenuStyle.Text(text,maximum,color);
            text.fontStyle=style; text.alignment=alignment; text.enableAutoSizing=true;
            text.fontSizeMin=Mathf.Min(maximum,Mathf.Max(11f,size*.62f)); text.fontSizeMax=maximum;
            text.color=color; text.richText=true; DLWMarketUi.SetAnchors(text.rectTransform,min,max); return text;
        }

        private static TMP_Text Metric(Transform parent, string name, string caption, Vector2 min, Vector2 max, Color color)
        {
            Image card=Card(parent,name,min,max,color);
            TMP_Text value=Text(card.rectTransform,"Value","—\n<size=55%>"+caption+"</size>",36f,color,
                TextAlignmentOptions.Center, new Vector2(.04f,.08f), new Vector2(.96f,.92f), FontStyles.Bold);
            return value;
        }

        private void Toggle()
        {
            if(window.activeSelf){Close();return;}
            CaptureControls(); window.SetActive(true); window.transform.SetAsLastSibling(); ClearSummary(); Refresh(); RefreshFromServer();
            DLWCollapsibleHudColumns.NotifyGuideWalletOpened();
        }

        private void Close()
        {
            ++requestGeneration; requestInFlight=false;
            if(window!=null)window.SetActive(false); RestoreControls();
            if (tabletHosted) gameObject.SetActive(false);
        }

        private void Refresh()
        {
            if(balance!=null)balance.text=DLWImperialCurrencyService.Solars.ToString("N0",WalletCulture())+" SOL";
        }

        private void RefreshFromServer()
        {
            if(!requestInFlight)StartCoroutine(LoadSummary());
        }

        private IEnumerator LoadSummary()
        {
            requestInFlight=true; int generation=++requestGeneration;
            refreshButton.interactable=false; status.color=Gold; status.text=GameLocalization.Text("dlw.wallet.syncing");
            string token=ProfileService.GetCurrentSessionToken();
            using UnityWebRequest request=UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,SummaryPath));
            BackendEndpoints.ApplyClientVersionHeaders(request); ProfileService.ApplySessionAuthorization(request,token);
            request.timeout=10; yield return request.SendWebRequest();
            EconomySummary response=null;
            try{if(request.downloadHandler!=null)response=JsonUtility.FromJson<EconomySummary>(request.downloadHandler.text);}catch(ArgumentException){}
            if(generation!=requestGeneration)yield break;
            requestInFlight=false; refreshButton.interactable=true;
            bool sameSession=string.Equals(token,ProfileService.GetCurrentSessionToken(),StringComparison.Ordinal);
            if(!sameSession||BackendEndpoints.RequestFailed(request)||response==null||!response.success)
            {
                status.color=Red;
                ClearSummary();
                status.text=!sameSession||request.responseCode==401||response?.error=="invalid-session"
                    ?GameLocalization.Text("dlw.wallet.session_expired")
                    :request.responseCode==404
                        ?GameLocalization.Text("dlw.wallet.server_not_ready")
                        :GameLocalization.Text("dlw.wallet.connection_failed");
                if(!sameSession)balance.text="—";
                yield break;
            }
            Render(response);
        }

        private void Render(EconomySummary value)
        {
            if(value.wallet!=null)
            {
                DLWImperialCurrencyService.ApplyServer(new DLWOnlineImperialWalletSnapshot
                    {solars=value.wallet.solars,revision=value.wallet.revision});
                balance.text=FormatSol(value.wallet.milliSolars);
            }
            income.text=FormatSol(value.incomeMilliSolars)+"\n<size=55%>" + GameLocalization.Text("dlw.wallet.income") + "</size>";
            expenses.text=FormatSol(value.expenseMilliSolars)+"\n<size=55%>" + GameLocalization.Text("dlw.wallet.expenses") + "</size>";
            net.color=value.netMilliSolars>=0?Green:Red;
            net.text=SignedSol(value.netMilliSolars)+"\n<size=55%>" + GameLocalization.Text("dlw.wallet.net") + "</size>";
            incomeBreakdown.text=GameLocalization.Text("dlw.wallet.contracts") + "  <b>"+FormatSol(value.contractIncomeMilliSolars)+"</b>\n"+
                GameLocalization.Text("dlw.wallet.trade") + "  <b>"+FormatSol(value.tradeIncomeMilliSolars)+"</b>\n"+
                GameLocalization.Text("dlw.wallet.other_income") + "  <b>"+FormatSol(Math.Max(0,value.incomeMilliSolars-value.contractIncomeMilliSolars-value.tradeIncomeMilliSolars))+"</b>";
            expenseBreakdown.text=GameLocalization.Text("dlw.wallet.services") + "  <b>"+FormatSol(value.serviceExpenseMilliSolars)+"</b>\n"+
                GameLocalization.Text("dlw.wallet.staff_paid") + "  <b>"+FormatSol(value.payrollPaidMilliSolars)+"</b>\n"+
                GameLocalization.Text("dlw.wallet.purchases") + "  <b>"+FormatSol(Math.Max(0,value.expenseMilliSolars-value.serviceExpenseMilliSolars-value.payrollPaidMilliSolars))+"</b>";
            payroll.text="<color=#FFD166><b>" + GameLocalization.Text("dlw.wallet.payroll") + "</b></color>\n" + GameLocalization.Text("dlw.wallet.staff") + ": <b>"+value.hiredCount+"</b>\n"+
                GameLocalization.Text("dlw.wallet.rate") + ": <b>"+value.hourlySalarySolars.ToString("N0",WalletCulture())+" "+GameLocalization.Text("dlw.wallet.salary_unit")+"</b>\n" + GameLocalization.Text("dlw.wallet.debt") + ": <b><color="+(value.salaryDebtSolars>0?"#FF675A":"#4DE296")+">"+
                value.salaryDebtSolars.ToString("N0",WalletCulture())+" SOL</color></b>";
            RenderOperations(value.recent);
            status.color=Green; status.text=GameLocalization.Format("dlw.wallet.online", Math.Max(1,value.periodDays),
                DateTime.Now.ToString("HH:mm",CultureInfo.InvariantCulture));
        }

        private void RenderOperations(EconomyOperation[] operations)
        {
            for(int i=operationContent.childCount-1;i>=0;i--)Destroy(operationContent.GetChild(i).gameObject);
            if(operations==null||operations.Length==0)
            {
                AddOperation(GameLocalization.Text("dlw.wallet.empty"),Muted); return;
            }
            foreach(EconomyOperation operation in operations)
            {
                bool expense=operation.direction=="expense"; Color color=expense?Red:Green;
                string date=DateTimeOffset.TryParse(operation.occurredAt,CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out var time)
                    ?time.ToLocalTime().ToString("dd.MM · HH:mm",CultureInfo.InvariantCulture):"—";
                AddOperation("<color=#8FAEB7>"+date+"</color>\n"+Escape(LocalizedOperationTitle(operation))+
                    "  <b>"+(expense?"−":"+")+FormatSol(operation.amountMilliSolars)+"</b>",color);
            }
            operationScroll.verticalNormalizedPosition=1f;
        }

        private void AddOperation(string value,Color color)
        {
            TMP_Text text=Text(operationContent,"Operation",value,22f,color,TextAlignmentOptions.TopLeft,Vector2.zero,Vector2.one,FontStyles.Normal);
            if(gameObject.scene.name=="DLW_ShadowsQuarter"&&!tabletHosted)
            { DLWCharacterSelectionMenuSkin.ApplyFont(text);text.fontSize=32f; }
            text.enableAutoSizing=false; text.overflowMode=TextOverflowModes.Overflow;
            text.color=color; text.richText=true; text.margin=new Vector4(6f,4f,6f,4f);
            LayoutElement row=text.gameObject.AddComponent<LayoutElement>();
            row.minHeight=64f; row.preferredHeight=76f;
            operationLayoutWidth=-1f;
        }

        private void LateUpdate()
        {
            if(operationContent==null||!operationContent.gameObject.activeInHierarchy)return;
            float width=operationContent.rect.width;
            if(width<=1f||Mathf.Abs(width-operationLayoutWidth)<.5f)return;
            operationLayoutWidth=width;
            float available=Mathf.Max(1f,width-20f);
            for(int i=0;i<operationContent.childCount;i++)
            {
                TMP_Text text=operationContent.GetChild(i).GetComponent<TMP_Text>();
                LayoutElement row=operationContent.GetChild(i).GetComponent<LayoutElement>();
                if(text==null||row==null)continue;
                row.preferredHeight=Mathf.Max(64f,Mathf.Ceil(text.GetPreferredValues(text.text,available,0f).y+12f));
            }
            LayoutRebuilder.MarkLayoutForRebuild(operationContent);
        }

        private void ClearSummary()
        {
            income.text="—\n<size=55%>" + GameLocalization.Text("dlw.wallet.income") + "</size>";
            expenses.text="—\n<size=55%>" + GameLocalization.Text("dlw.wallet.expenses") + "</size>";
            net.text="—\n<size=55%>" + GameLocalization.Text("dlw.wallet.net") + "</size>";
            incomeBreakdown.text=expenseBreakdown.text=GameLocalization.Text("dlw.wallet.unavailable");
            payroll.text=GameLocalization.Text("dlw.wallet.payroll")+"\n" + GameLocalization.Text("dlw.wallet.unavailable");
            for(int i=operationContent.childCount-1;i>=0;i--)Destroy(operationContent.GetChild(i).gameObject);
            AddOperation(GameLocalization.Text("dlw.wallet.failed"),Muted);
        }

        private void CaptureControls()
        {
            if(controlsCaptured)return;
            capsule=FindAnyObjectByType<DLWPlayerCapsuleController>(FindObjectsInactive.Include);
            zoom=FindAnyObjectByType<DLWOrbitalZoomController>(FindObjectsInactive.Include);
            transit=FindAnyObjectByType<DLWOrbitalTransitSystem>(FindObjectsInactive.Include);
            controlsCaptured=true;
            previousCapsuleEnabled=capsule!=null&&capsule.enabled; previousZoomEnabled=zoom!=null&&zoom.enabled;
            previousTransitEnabled=transit!=null&&transit.enabled;
            if(capsule!=null){capsule.HoldPosition();capsule.enabled=false;} if(zoom!=null)zoom.enabled=false; if(transit!=null)transit.enabled=false;
            if(openButton!=null)openButton.interactable=false;
        }

        private void RestoreControls()
        {
            if(!controlsCaptured)return; controlsCaptured=false;
            if(capsule!=null){capsule.HoldPosition();capsule.enabled=previousCapsuleEnabled;}
            if(zoom!=null)zoom.enabled=previousZoomEnabled; if(transit!=null)transit.enabled=previousTransitEnabled;
            if(openButton!=null)openButton.interactable=true;
        }

        private static string LocalizedOperationTitle(EconomyOperation operation)
        {
            if (operation == null) return string.Empty;
            string id=operation.id??string.Empty;
            int separator=id.IndexOf(':');
            string prefix=(separator>=0?id.Substring(0,separator):id).Trim().ToLowerInvariant();
            string key=prefix switch
            {
                "guide"=>"dlw.wallet.guide_reward",
                "contract"=>"dlw.wallet.operation.contract",
                "trade"=>"dlw.wallet.operation.trade",
                "hive"=>"dlw.wallet.operation.hive",
                "tavern"=>"dlw.wallet.operation.tavern",
                "payroll"=>"dlw.wallet.operation.payroll",
                "arcanum"=>"dlw.wallet.operation.arcanum",
                _=>null
            };
            if(!string.IsNullOrEmpty(key))return GameLocalization.Text(key);
            return operation.title switch
            {
                "Наём специалиста"=>GameLocalization.Text("dlw.wallet.operation.hire"),
                "Покупка чертежа"=>GameLocalization.Text("dlw.wallet.operation.blueprint"),
                "Покупка навыка"=>GameLocalization.Text("dlw.wallet.operation.skill"),
                _=>operation.title??string.Empty
            };
        }

        private static CultureInfo WalletCulture()
        {
            GameLanguage language=AppSettings.I!=null?AppSettings.I.Language:GameLanguage.Russian;
            return CultureInfo.GetCultureInfo(language switch
            {
                GameLanguage.English=>"en-US",
                GameLanguage.Turkish=>"tr-TR",
                GameLanguage.German=>"de-DE",
                _=>"ru-RU"
            });
        }

        private static string FormatSol(long milli)
        {
            decimal total=Math.Abs((decimal)milli/1000m);
            return total.ToString("N3",WalletCulture())+" SOL";
        }
        private static string SignedSol(long milli)=>(milli>=0?"+":"−")+FormatSol(milli);
        private static string Escape(string value)=>(value??string.Empty).Replace("&","&amp;").Replace("<","&lt;").Replace(">","&gt;");

        private void OnDestroy()
        {
            ++requestGeneration; DLWImperialCurrencyService.CurrencyChanged-=Refresh; RestoreControls();
            if(window!=null && window.transform.parent!=transform) Destroy(window);
        }
    }
}
