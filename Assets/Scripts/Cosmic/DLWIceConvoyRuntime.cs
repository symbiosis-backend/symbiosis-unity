using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Cross-scene visual for the complete sector 31 water-resource route.
    [DisallowMultipleComponent]
    internal sealed class DLWIceConvoySceneBootstrap : MonoBehaviour
    {
        private const string CargoSpritePath = "DynastyLegacy/dlw_ice_water_transport_clean_v2";
        private const float TransitSideX = 5350f;
        private const float TransitVerticalY = 3270f;
        private readonly List<DLWOrbitalObstacle> obstacles = new List<DLWOrbitalObstacle>(32);
        private DLWIceProductionService production;
        private DLWResourceLogisticsShipModel model;
        private DLWResourceLogisticsShipEntity entity;
        private RectTransform worldRoot;
        private RectTransform visualLayer;
        private TMP_Text routeLabel;
        private DLWIceShipmentRouteStage visualStage = (DLWIceShipmentRouteStage)(-1);
        private string sceneName;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureForScene(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => EnsureForScene(scene);

        private static void EnsureForScene(Scene scene)
        {
            if (!IsRouteScene(scene.name) ||
                FindAnyObjectByType<DLWIceConvoySceneBootstrap>(FindObjectsInactive.Include) != null)
                return;
            GameObject root = new GameObject("DLWIceConvoySceneRuntime");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<DLWIceConvoySceneBootstrap>();
        }

        private static bool IsRouteScene(string candidate) =>
            candidate == DynastyDistrictCatalog.GateScene ||
            candidate == DynastyDistrictCatalog.GateGuardScene ||
            candidate == DynastyDistrictCatalog.CraftsmenDistrictScene ||
            candidate == DynastyDistrictCatalog.ImperialStorageScene;

        private void Start()
        {
            sceneName = gameObject.scene.name;
            production = new DLWIceProductionService(new DLWLocalIceProductionPersistence());
            StartCoroutine(FindWorldRoot());
        }

        private System.Collections.IEnumerator FindWorldRoot()
        {
            for (int attempt = 0; attempt < 180; attempt++)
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
                if (worldRoot != null)
                    yield break;
                yield return null;
            }
        }

        private void Update()
        {
            if (production == null)
                return;
            production.Tick();
            if (worldRoot == null)
                return;
            bool useServerRoute = UseServerRoute;
            DLWIceShipmentRouteStage stage = HasServerAuthority
                ? ServerRouteStage()
                : production.ShipmentRouteStage;
            if (!BelongsToCurrentScene(stage))
            {
                if (visualLayer != null)
                    ClearVisual();
                visualStage = stage;
                return;
            }
            if (visualLayer == null || visualStage != stage)
                BuildVisual(stage);
            if (model == null || entity == null)
                return;
            float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            GetRoute(stage, out Vector2 start, out Vector2 target);
            if (useServerRoute)
            {
                float serverProgress = DLWOnlineIceCargoRuntime.Progress01;
                float serverSmooth = serverProgress * serverProgress * (3f - 2f * serverProgress);
                model.SetAuthoritativePose(Vector2.Lerp(start, target, serverSmooth), target - start);
            }
            else
            {
                model.Tick(deltaTime, true, target, obstacles, new[] { model });
            }
            entity.RefreshVisual(deltaTime);
            if (routeLabel != null)
                routeLabel.text = DLWIceProductionService.RouteDisplayName(stage) + "  ·  " +
                    Mathf.RoundToInt((useServerRoute ? DLWOnlineIceCargoRuntime.Progress01 :
                        production.ShipmentRouteProgress01) * 100f) + "%";
        }

        private static bool HasServerAuthority => DLWOnlineWorldRuntime.CanUseServerWorld &&
            DLWOnlineIceCargoRuntime.HasServerState;

        private static bool UseServerRoute => HasServerAuthority &&
            !string.Equals(DLWOnlineIceCargoRuntime.RouteStage, "waiting_ice_reservoir",
                StringComparison.Ordinal) &&
            !string.Equals(DLWOnlineIceCargoRuntime.RouteStage, "loading_ice_reservoir",
                StringComparison.Ordinal) &&
            !string.Equals(DLWOnlineIceCargoRuntime.RouteStage, "outbound_ice_ring",
                StringComparison.Ordinal) &&
            !string.Equals(DLWOnlineIceCargoRuntime.RouteStage, "return_ice_reservoir",
                StringComparison.Ordinal);

        private static DLWIceShipmentRouteStage ServerRouteStage()
        {
            switch (DLWOnlineIceCargoRuntime.RouteStage)
            {
                case "outbound_north_gate": return DLWIceShipmentRouteStage.OutboundNorthGate15C;
                case "outbound_right_guard": return DLWIceShipmentRouteStage.Teleport15CTo24P;
                case "outbound_craftsmen": return DLWIceShipmentRouteStage.OutboundCraftsmen11;
                case "delivering_water_storage": return DLWIceShipmentRouteStage.DeliveringWaterStorage3;
                case "unloading_water_storage": return DLWIceShipmentRouteStage.UnloadingWaterStorage3;
                case "leaving_water_storage": return DLWIceShipmentRouteStage.LeavingWaterStorage3;
                case "return_craftsmen": return DLWIceShipmentRouteStage.ReturnCraftsmen11;
                case "return_right_guard": return DLWIceShipmentRouteStage.ReturnTeleport24PTo15C;
                case "return_north_gate": return DLWIceShipmentRouteStage.ReturnNorthGate15C;
                default: return DLWIceShipmentRouteStage.None;
            }
        }

        private bool BelongsToCurrentScene(DLWIceShipmentRouteStage stage)
        {
            if (sceneName == DynastyDistrictCatalog.GateScene)
            {
                string entry = DLWOrbitalRouteCatalog.ResolveCurrentEntryNode(sceneName,
                    PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey, string.Empty));
                return entry == DynastyOrbitCatalog.NorthGateEntryId &&
                    (stage == DLWIceShipmentRouteStage.OutboundNorthGate15C ||
                     stage == DLWIceShipmentRouteStage.ReturnNorthGate15C);
            }
            if (sceneName == DynastyDistrictCatalog.GateGuardScene)
            {
                string entry = DLWOrbitalRouteCatalog.ResolveCurrentEntryNode(sceneName,
                    PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey, string.Empty));
                return entry == DynastyOrbitCatalog.RightGuardEntryId &&
                    (stage == DLWIceShipmentRouteStage.Teleport15CTo24P ||
                     stage == DLWIceShipmentRouteStage.ReturnTeleport24PTo15C);
            }
            if (sceneName == DynastyDistrictCatalog.CraftsmenDistrictScene)
                return stage == DLWIceShipmentRouteStage.OutboundCraftsmen11 ||
                    stage == DLWIceShipmentRouteStage.ReturnCraftsmen11;
            if (sceneName == DynastyDistrictCatalog.ImperialStorageScene)
                return stage == DLWIceShipmentRouteStage.DeliveringWaterStorage3 ||
                    stage == DLWIceShipmentRouteStage.UnloadingWaterStorage3 ||
                    stage == DLWIceShipmentRouteStage.LeavingWaterStorage3;
            return false;
        }

        private void BuildVisual(DLWIceShipmentRouteStage stage)
        {
            ClearVisual();
            Sprite sprite = global::DownloadedResources.Load<Sprite>(CargoSpritePath);
            if (sprite == null)
                return;
            obstacles.Clear();
            obstacles.AddRange(worldRoot.GetComponentsInChildren<DLWOrbitalObstacle>(true));
            GetRoute(stage, out Vector2 start, out Vector2 end);
            bool useServerRoute = UseServerRoute;
            float t = useServerRoute ? DLWOnlineIceCargoRuntime.Progress01 : production.ShipmentRouteProgress01;
            t = t * t * (3f - 2f * t);
            Vector2 initial = Vector2.Lerp(start, end, t);
            int shipId = useServerRoute && DLWOnlineIceCargoRuntime.ShipId > 0
                ? DLWOnlineIceCargoRuntime.ShipId
                : production.State.pendingCarrierShipId > 0 ? production.State.pendingCarrierShipId : 3107;
            model = new DLWResourceLogisticsShipModel(shipId, true, string.Empty, initial);
            model.SetAuthoritativePose(initial, end - start);
            bool carriesCargo = stage == DLWIceShipmentRouteStage.OutboundNorthGate15C ||
                stage == DLWIceShipmentRouteStage.Teleport15CTo24P ||
                stage == DLWIceShipmentRouteStage.OutboundCraftsmen11 ||
                stage == DLWIceShipmentRouteStage.DeliveringWaterStorage3 ||
                stage == DLWIceShipmentRouteStage.UnloadingWaterStorage3;
            if (carriesCargo)
            {
                if (useServerRoute)
                {
                    model.Cargo.Add(DLWSalvageInventoryState.WaterIceResourceId, DLWOnlineIceCargoRuntime.RawWaterIce);
                    model.Cargo.Add(DLWSalvageInventoryState.GasClathrateIceResourceId, DLWOnlineIceCargoRuntime.RawClathrateIce);
                    model.Cargo.Add(DLWSalvageInventoryState.AmmoniaCryoIceResourceId, DLWOnlineIceCargoRuntime.RawAmmoniaIce);
                }
                model.Cargo.Add(DLWSalvageInventoryState.PurifiedTechnicalWaterResourceId,
                    useServerRoute ? DLWOnlineIceCargoRuntime.PurifiedWater :
                    production.State.pendingPurifiedWater);
                model.Cargo.Add(DLWSalvageInventoryState.FuelGasConcentrateResourceId,
                    useServerRoute ? DLWOnlineIceCargoRuntime.FuelGasConcentrate :
                    production.State.pendingFuelGasConcentrate);
                model.Cargo.Add(DLWSalvageInventoryState.AmmoniaRefrigerantResourceId,
                    useServerRoute ? DLWOnlineIceCargoRuntime.AmmoniaRefrigerant :
                    production.State.pendingAmmoniaRefrigerant);
                model.Cargo.Add(DLWSalvageInventoryState.CompressedOxygenResourceId,
                    useServerRoute ? DLWOnlineIceCargoRuntime.CompressedOxygen :
                    production.State.pendingCompressedOxygen);
            }

            visualLayer = new GameObject("IceWaterConvoyTransitLayer", typeof(RectTransform)).GetComponent<RectTransform>();
            visualLayer.SetParent(worldRoot, false);
            Stretch(visualLayer);
            RectTransform shipRoot = new GameObject("IceWaterCarrier_" + shipId, typeof(RectTransform)).GetComponent<RectTransform>();
            shipRoot.SetParent(visualLayer, false);
            shipRoot.anchorMin = shipRoot.anchorMax = shipRoot.pivot = new Vector2(0.5f, 0.5f);
            shipRoot.anchoredPosition = initial;
            shipRoot.sizeDelta = new Vector2(150f, 275f);

            RectTransform trailRect = new GameObject("EngineTrail", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(DLWPatrolEngineTrailGraphic)).GetComponent<RectTransform>();
            trailRect.SetParent(shipRoot, false);
            trailRect.anchorMin = trailRect.anchorMax = new Vector2(0.5f, 0f);
            trailRect.pivot = new Vector2(0.5f, 1f);
            trailRect.anchoredPosition = new Vector2(0f, 12f);
            trailRect.sizeDelta = new Vector2(32f, 110f);
            DLWPatrolEngineTrailGraphic trail = trailRect.GetComponent<DLWPatrolEngineTrailGraphic>();
            trail.raycastTarget = false;
            trail.color = new Color(0.16f, 0.88f, 1f, 0f);

            Image body = CreateImage(shipRoot, "CarrierBody", Color.white);
            body.sprite = sprite;
            body.preserveAspect = true;
            body.raycastTarget = false;
            Stretch(body.rectTransform);
            DLWImperialWaterIceV06Visual waterIceVisual =
                DLWImperialWaterIceV06Visual.TryCreate(shipRoot, body);
            if (waterIceVisual != null)
                trail.enabled = false;
            DLWOrbitalObstacle collision = shipRoot.gameObject.AddComponent<DLWOrbitalObstacle>();
            collision.Configure(Vector2.zero, new Vector2(52f, 96f));

            TMP_Text status = CreateText(visualLayer, "CargoStatus", string.Empty, 11f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            status.rectTransform.anchorMin = status.rectTransform.anchorMax = status.rectTransform.pivot =
                new Vector2(0.5f, 0.5f);
            status.rectTransform.sizeDelta = new Vector2(470f, 38f);
            status.gameObject.AddComponent<DLWHiveLabelFollower>().Configure(shipRoot, new Vector2(0f, -165f));
            routeLabel = CreateText(visualLayer, "RouteStatus", DLWIceProductionService.RouteDisplayName(stage), 13f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            routeLabel.rectTransform.anchorMin = routeLabel.rectTransform.anchorMax = routeLabel.rectTransform.pivot =
                new Vector2(0.5f, 0.5f);
            routeLabel.rectTransform.sizeDelta = new Vector2(660f, 42f);
            routeLabel.color = new Color(0.32f, 0.88f, 1f, 1f);
            routeLabel.gameObject.AddComponent<DLWHiveLabelFollower>().Configure(shipRoot, new Vector2(0f, -200f));

            entity = shipRoot.gameObject.AddComponent<DLWResourceLogisticsShipEntity>();
            entity.Configure(model, shipRoot, body, status, trail, collision);
            visualStage = stage;
            visualLayer.SetAsLastSibling();
            DLWPlayerCapsuleController player = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (player != null)
            {
                player.transform.SetAsLastSibling();
                player.RefreshObstacles();
            }
        }

        private void GetRoute(DLWIceShipmentRouteStage stage, out Vector2 start, out Vector2 end)
        {
            RectTransform teleport = worldRoot != null ? worldRoot.Find("ImperialTeleportPlatform") as RectTransform : null;
            Vector2 teleportPosition = teleport != null ? teleport.anchoredPosition :
                sceneName == DynastyDistrictCatalog.GateGuardScene ? new Vector2(-4550f, 0f) : new Vector2(0f, 2650f);
            Vector2 iceRing = ResolveTransitRing("DLW_Vineyards", new Vector2(0f, TransitVerticalY));
            Vector2 guardRing = ResolveTransitRing(DynastyDistrictCatalog.GateGuardScene,
                new Vector2(TransitSideX, 0f));
            Vector2 craftsmenRing = ResolveTransitRing(DynastyDistrictCatalog.CraftsmenDistrictScene,
                sceneName == DynastyDistrictCatalog.GateGuardScene
                    ? new Vector2(-TransitSideX, 0f)
                    : new Vector2(0f, -TransitVerticalY));
            Vector2 storageRing = ResolveTransitRing(DynastyDistrictCatalog.ImperialStorageScene,
                new Vector2(0f, TransitVerticalY));
            if (UseServerRoute && DLWOnlineIceCargoRuntime.RawShipmentVersion > 0)
            {
                RectTransform central = worldRoot != null ? worldRoot.Find("CraftsmenStructures/CentralImperialProcessor") as RectTransform : null;
                storageRing = central != null ? central.anchoredPosition + new Vector2(0f, -450f) : new Vector2(-2500f, 450f);
            }
            switch (stage)
            {
                case DLWIceShipmentRouteStage.OutboundNorthGate15C:
                    start = iceRing; end = teleportPosition; return;
                case DLWIceShipmentRouteStage.ReturnNorthGate15C:
                    start = teleportPosition; end = iceRing; return;
                case DLWIceShipmentRouteStage.Teleport15CTo24P:
                    start = teleportPosition; end = craftsmenRing; return;
                case DLWIceShipmentRouteStage.ReturnTeleport24PTo15C:
                    start = craftsmenRing; end = teleportPosition; return;
                case DLWIceShipmentRouteStage.OutboundCraftsmen11:
                    start = guardRing; end = storageRing; return;
                case DLWIceShipmentRouteStage.ReturnCraftsmen11:
                    start = storageRing; end = guardRing; return;
                case DLWIceShipmentRouteStage.DeliveringWaterStorage3:
                    start = craftsmenRing;
                    end = DLWImperialStorageWorldCatalog.WaterReserveDockPosition; return;
                case DLWIceShipmentRouteStage.UnloadingWaterStorage3:
                    start = end = DLWImperialStorageWorldCatalog.WaterReserveDockPosition; return;
                case DLWIceShipmentRouteStage.LeavingWaterStorage3:
                    start = DLWImperialStorageWorldCatalog.WaterReserveDockPosition;
                    end = craftsmenRing; return;
                default:
                    start = end = Vector2.zero; return;
            }
        }

        private Vector2 ResolveTransitRing(string destinationScene, Vector2 fallback)
        {
            if (worldRoot == null || string.IsNullOrWhiteSpace(destinationScene))
                return fallback;
            RectTransform ring = worldRoot.Find("TransitTo_" + destinationScene) as RectTransform;
            return ring != null ? ring.anchoredPosition : fallback;
        }

        private void ClearVisual()
        {
            if (visualLayer != null)
                Destroy(visualLayer.gameObject);
            visualLayer = null;
            routeLabel = null;
            entity = null;
            model = null;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject value = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            value.transform.SetParent(parent, false);
            Image image = value.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size,
            FontStyles style, TextAlignmentOptions alignment)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            root.transform.SetParent(parent, false);
            TextMeshProUGUI text = root.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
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
