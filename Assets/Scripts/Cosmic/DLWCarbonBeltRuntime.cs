using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal static class DLWCarbonBeltBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.sceneLoaded += Loaded;
            Loaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }
        private static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != DynastyDistrictCatalog.SlumsScene) return;
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponentInChildren<DLWCarbonBeltRuntime>(true) != null) return;
            SceneOrientationPolicy.ApplyLandscapeOnly();
            if (EventSystem.current == null && UnityEngine.Object.FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            var runtime = new GameObject("DLW_CarbonBeltRuntime");
            SceneManager.MoveGameObjectToScene(runtime, scene);
            runtime.AddComponent<DLWCarbonBeltRuntime>();
        }
    }

    // Public stock is a server snapshot, never a client production timer.
    internal static class DLWOnlineCarbonDepot
    {
        private static string session;
        private static float received;
        private static bool seen, valid;
        internal static int Carbon { get; private set; }
        internal static int Sulfide { get; private set; }
        internal static int Phosphate { get; private set; }
        internal static bool Available => valid && DLWOnlineWorldRuntime.HasFreshServerSnapshot &&
            session == ProfileService.GetCurrentSessionToken() && Time.unscaledTime - received < 20f;
        internal static void BeginSnapshot() => seen = false;
        internal static void EndSnapshot() { if (!seen) valid = false; }
        internal static void Apply(int carbon, int sulfide, int phosphate)
        {
            Carbon = Math.Max(0, carbon); Sulfide = Math.Max(0, sulfide); Phosphate = Math.Max(0, phosphate);
            received = Time.unscaledTime; session = ProfileService.GetCurrentSessionToken(); seen = valid = true;
        }
    }

    internal sealed class DLWCarbonConvoyVisual : MonoBehaviour
    {
        private static readonly System.Collections.Generic.Dictionary<int, DLWCarbonConvoyVisual> Instances = new System.Collections.Generic.Dictionary<int, DLWCarbonConvoyVisual>();
        private static readonly System.Collections.Generic.HashSet<int> Seen = new System.Collections.Generic.HashSet<int>();
        private RectTransform rect;
        private Vector2 routeStart, routeEnd;
        private long starts, ends;
        private float receivedAt;
        internal static void BeginSnapshot() => Seen.Clear();
        internal static void EndSnapshot()
        {
            foreach (var pair in Instances)
                if (!Seen.Contains(pair.Key) && pair.Value != null) pair.Value.gameObject.SetActive(false);
        }
        internal static void Apply(RectTransform parent, string locationId, Vector2 position, float angle,
            Vector2 start, Vector2 end, long started, long finished, int shipId = 1903, bool miningShip = false)
        {
            if (parent == null || locationId != DLWOnlineWorldRuntime.CurrentLocationId) return;
            Seen.Add(shipId);
            if (!Instances.TryGetValue(shipId, out var instance) || instance == null || instance.transform.parent != parent)
            {
                if (instance != null) Destroy(instance.gameObject);
                var root = new GameObject((miningShip ? "CarbonMiner_" : "CarbonCargo_") + shipId, typeof(RectTransform), typeof(Image));
                root.transform.SetParent(parent, false);
                var image = root.GetComponent<Image>();
                image.sprite = global::DownloadedResources.Load<Sprite>(miningShip ? "DynastyLegacy/dlw_resource_mining_ship_v1" : "DynastyLegacy/dlw_resource_cargo_ship_v1");
                image.preserveAspect = true; image.raycastTarget = false;
                instance = root.AddComponent<DLWCarbonConvoyVisual>();
                instance.rect = (RectTransform)root.transform;
                instance.rect.anchorMin = instance.rect.anchorMax = instance.rect.pivot = new Vector2(.5f,.5f);
                instance.rect.sizeDelta = miningShip ? new Vector2(150,150) : new Vector2(185,185);
                if (!miningShip)
                    DLWImperialCargoV12Visual.TryCreate(instance.rect, image);
                Instances[shipId] = instance;
            }
            instance.gameObject.SetActive(true);
            instance.rect.anchoredPosition = position;
            instance.rect.localRotation = Quaternion.Euler(0,0,angle);
            instance.routeStart = start; instance.routeEnd = end;
            instance.starts = started; instance.ends = finished; instance.receivedAt = Time.unscaledTime;
        }
        private void Update()
        {
            if (!DLWOnlineWorldRuntime.HasFreshServerSnapshot || Time.unscaledTime - receivedAt > 20f)
            { gameObject.SetActive(false); return; }
            if (ends <= starts) return;
            float progress = Mathf.Clamp01((float)((DLWImperialWorldClock.UtcNowSeconds - starts) / (double)(ends - starts)));
            rect.anchoredPosition = Vector2.Lerp(routeStart, routeEnd, progress);
        }
    }

    // Installed automatically for sector 19. No prefab or Inspector references.
    internal sealed class DLWCarbonBeltRuntime : MonoBehaviour
    {
        internal static readonly string[] StationIds = { "CarbonStation_01_Carbon", "CarbonStation_02_Sulfide", "CarbonStation_03_Phosphate", "CarbonStation_04_Store" };
        internal static readonly string[] RawIds = { "carbonaceous_rock", "sulfide_ore", "phosphate_rock" };
        internal static readonly string[] NodeIds = { "dlw.carbon_belt.carbon", "dlw.carbon_belt.sulfide", "dlw.carbon_belt.phosphate" };
        private RectTransform safeArea, world, depot;
        private DLWPlayerCapsuleController player;
        private DLWIceStationWindow depotWindow;
        private Button depotPrompt;
        private TMP_Text stocks;
        private Rect lastSafe;
        private Vector2Int lastSize;
        private float nextRefresh;

        private void Awake()
        {
            var canvasObject = new GameObject("DLWCarbonBeltCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            var canvasRect = (RectTransform)canvasObject.transform;
            safeArea = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            safeArea.SetParent(canvasRect, false); DLWMarketUi.Stretch(safeArea, Vector2.zero, Vector2.zero);
            world = DLWOrbitalSceneLayout.CreateWorldObjectsRoot(canvasRect, safeArea);
            DLWIceStationWindow.Text(safeArea, "SectorTitle", "УГЛЕРОДНЫЙ ПОЯС · 19", 25f, new Vector2(.3f,.93f), new Vector2(.7f,.99f));
            var stations = new RectTransform[4];
            // Carbon v09 is a dedicated raster resource; the v1 asset remains a fallback/history asset.
            string[] paths = { "dlw_carbon_station_v09", "dlw_sulfide_station_v07", "dlw_phosphate_station_v04", "dlw_carbon_depot_v14" };
            Vector2[] positions = { new Vector2(-3450,1450), new Vector2(3400,1420), new Vector2(-2700,-2200), new Vector2(350,-1920) };
            for (int i = 0; i < stations.Length; i++)
                stations[i] = Station(StationIds[i], paths[i], positions[i], i == 3 ? new Vector2(1300,1000) : new Vector2(1120,950));
            depot = stations[3];
            for (int i = 0; i < 3; i++)
                DLWResourceBackdropRuntime.Add(world, global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_geology_meteorite_0" + (i + 1) + "_v1"), new Vector2(520,520), 1900 + i);
            player = DLWPlayerCapsuleController.Create(world);
            var cargo = DLWSalvageInventoryState.Load();
            var hud = DLWSalvageInventoryHud.Create(safeArea, cargo);
            DLWIceReservoirRuntime.CreateForCarbon(world, safeArea, stations, cargo, hud);
            BuildDepot();
            DLWOrbitalZoomController.Create(world, safeArea);
            player?.RefreshObstacles();
            player?.transform.SetAsLastSibling();
        }

        private RectTransform Station(string id, string path, Vector2 position, Vector2 size)
        {
            var root = new GameObject(id, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(world, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f,.5f);
            root.anchoredPosition = position; root.sizeDelta = size;
            var image = new GameObject("StationBody", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(root, false); DLWMarketUi.Stretch(image.rectTransform, Vector2.zero, Vector2.zero);
            image.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/" + path);
            if (image.sprite == null && path == "dlw_sulfide_station_v07")
                image.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_sulfide_station_v1");
            if (image.sprite == null && path == "dlw_phosphate_station_v04")
                image.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_phosphate_station_v1");
            if (image.sprite == null && path == "dlw_carbon_depot_v14")
                image.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_carbon_depot_v1");
            image.preserveAspect = true; image.raycastTarget = false;
            // Raw artwork docks face left, except the sulfide dock which faces down.
            // Rotate only the body so world/editor IDs, UI actions and roots stay stable.
            image.rectTransform.localRotation = Quaternion.Euler(0, 0,
                id == StationIds[1] ? 180f : -90f);
            DLWStationEntryRuntime.Get(root).NorthEntrance = true;
            if (image.sprite == null) Debug.LogError("[CarbonBelt] Missing station sprite: " + path);
            root.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, size * .31f);
            return root;
        }

        private void BuildDepot()
        {
            depotWindow = DLWIceStationWindow.Create(safeArea, "НАКОПИТЕЛЬ", "ОБЩИЙ СКЛАД", () => depotWindow.ExitStation());
            depotWindow.SetStation(StationIds[3]);
            stocks = DLWIceStationWindow.Text(depotWindow.Content, "PublicStocks", "", 30f, new Vector2(.06f,.18f), new Vector2(.94f,.92f));
            stocks.enableAutoSizing = true; stocks.fontSizeMin = 20; stocks.fontSizeMax = 30;
            depotPrompt = DLWIceStationWindow.Button(depot, "OpenCarbonDepot", "СКЛАД", OpenDepot);
            DLWMarketUi.SetAnchors((RectTransform)depotPrompt.transform, new Vector2(.3f,.4f), new Vector2(.7f,.6f));
            DLWObjectActionRuntime.Bind(depotPrompt.gameObject, depotPrompt, safeArea, depot,
                DLWIceStationLore.Name(StationIds[3]), DLWIceStationLore.Description(StationIds[3]), "cargo");
            depotPrompt.gameObject.SetActive(false);
        }

        private void OpenDepot()
        {
            if (!NearDepot() || depotWindow.EntryBusy || DLWOnlineWorldRuntime.IsObservingContract) return;
            depotWindow.Enter(player, depot, world, () => { RefreshStocks(); depotWindow.Show(); }, () => { });
        }
        private bool NearDepot() => player != null && Vector2.Distance(((RectTransform)player.transform).anchoredPosition, depot.anchoredPosition) <= 950f;
        private void Update()
        {
            var size = new Vector2Int(Screen.width, Screen.height);
            if (lastSafe != Screen.safeArea || lastSize != size)
            {
                lastSafe = Screen.safeArea; lastSize = size;
                DLWLandscapeSafeArea.Apply(safeArea, lastSafe);
            }
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + .25f;
            depotPrompt.gameObject.SetActive(NearDepot() && !depotWindow.Docked && !depotWindow.EntryBusy && !DLWOnlineWorldRuntime.IsObservingContract);
            if (depotWindow.gameObject.activeSelf) RefreshStocks();
        }
        private void RefreshStocks()
        {
            stocks.text = DLWOnlineCarbonDepot.Available
                ? "ОБЩИЕ ЗАПАСЫ СЕКТОРА\n\nУглеродистая порода: " + DLWOnlineCarbonDepot.Carbon +
                  "\nСульфидная руда: " + DLWOnlineCarbonDepot.Sulfide + "\nФосфатная порода: " + DLWOnlineCarbonDepot.Phosphate +
                  "\n\nСырьё накапливается для доставки в центральный переработчик №11. Личные склады добывающих станций учитываются отдельно."
                : "СВЯЗЬ СО СКЛАДОМ…\n\nОжидаем актуальные запасы станции. Личные ресурсы остаются на добывающих станциях и в трюме.";
        }
    }
}
