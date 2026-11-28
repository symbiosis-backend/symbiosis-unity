using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal static class DLWOnlineConstructionMaterialsStorageRuntime
    {
        internal static event Action Changed;
        internal static bool HasServerState { get; private set; }
        internal static long Revision { get; private set; }
        internal static int VacuumGeocement { get; private set; }
        internal static int ImperialFerrocrete { get; private set; }
        internal static int VacuumQuartzGlass { get; private set; }
        internal static int GeocementCapacity { get; private set; } = 50000;
        internal static int FerrocreteCapacity { get; private set; } = 20000;
        internal static int QuartzGlassCapacity { get; private set; } = 50000;
        internal static long LastDeliveryUnix { get; private set; }
        private static bool seen;

        internal static void BeginSnapshot() => seen = false;

        internal static void Apply(long revision, int geocement, int ferrocrete, int quartzGlass,
            int geocementCapacity, int ferrocreteCapacity, int quartzGlassCapacity, long lastDeliveryUnix)
        {
            seen = true;
            bool changed = !HasServerState || Revision != revision || VacuumGeocement != geocement ||
                ImperialFerrocrete != ferrocrete || VacuumQuartzGlass != quartzGlass;
            HasServerState = true;
            Revision = Math.Max(0, revision);
            VacuumGeocement = Mathf.Max(0, geocement);
            ImperialFerrocrete = Mathf.Max(0, ferrocrete);
            VacuumQuartzGlass = Mathf.Max(0, quartzGlass);
            GeocementCapacity = Mathf.Max(1, geocementCapacity);
            FerrocreteCapacity = Mathf.Max(1, ferrocreteCapacity);
            QuartzGlassCapacity = Mathf.Max(1, quartzGlassCapacity);
            LastDeliveryUnix = Math.Max(0, lastDeliveryUnix);
            if (changed) Changed?.Invoke();
        }

        internal static void EndSnapshot()
        {
            if (seen || !HasServerState) return;
            HasServerState = false;
            Changed?.Invoke();
        }
    }

    internal static class DLWOnlineVacuumGlassProductionRuntime
    {
        internal static event Action Changed;
        internal static bool HasServerState { get; private set; }
        internal static long Revision { get; private set; }
        internal static int ConstructionStone { get; private set; }
        internal static int MineralConcentrate { get; private set; }
        internal static int CapacityPerResource { get; private set; } = 5000;
        internal static int VacuumQuartzGlassReady { get; private set; }
        internal static int OutputCapacity { get; private set; } = 2000;
        internal static string ProcessingResourceId { get; private set; } = string.Empty;
        internal static long ProcessingStartedUnix { get; private set; }
        internal static long ProcessingEndsUnix { get; private set; }
        internal static int ProcessingDurationSeconds { get; private set; } = 3600;
        internal static int CompletedBatches { get; private set; }
        private static bool seen;

        internal static void BeginSnapshot() => seen = false;

        internal static void Apply(long revision, int stone, int mineral, int capacity,
            int ready, int outputCapacity, string processingResourceId, long startedUnix,
            long endsUnix, int duration, int completedBatches)
        {
            seen = true;
            bool changed = !HasServerState || Revision != revision || ConstructionStone != stone ||
                MineralConcentrate != mineral || VacuumQuartzGlassReady != ready ||
                ProcessingEndsUnix != endsUnix;
            HasServerState = true;
            Revision = Math.Max(0, revision);
            ConstructionStone = Mathf.Max(0, stone);
            MineralConcentrate = Mathf.Max(0, mineral);
            CapacityPerResource = Mathf.Max(1, capacity);
            VacuumQuartzGlassReady = Mathf.Max(0, ready);
            OutputCapacity = Mathf.Max(1, outputCapacity);
            ProcessingResourceId = processingResourceId ?? string.Empty;
            ProcessingStartedUnix = Math.Max(0, startedUnix);
            ProcessingEndsUnix = Math.Max(ProcessingStartedUnix, endsUnix);
            ProcessingDurationSeconds = Mathf.Max(1, duration > 0 ? duration : 3600);
            CompletedBatches = Mathf.Max(0, completedBatches);
            if (changed) Changed?.Invoke();
        }

        internal static void EndSnapshot()
        {
            if (seen || !HasServerState) return;
            HasServerState = false;
            Changed?.Invoke();
        }

        internal static float Progress01
        {
            get
            {
                if (string.IsNullOrEmpty(ProcessingResourceId) || ProcessingEndsUnix <= 0) return 0f;
                double remaining = ProcessingEndsUnix - DLWImperialWorldClock.UtcNowSeconds;
                return Mathf.Clamp01(1f - (float)(remaining / ProcessingDurationSeconds));
            }
        }
    }

    internal static class DLWOnlineConstructionMaterialsProcessorRuntime
    {
        internal static event Action Changed;
        internal static bool HasServerState { get; private set; }
        internal static int ConstructionStone { get; private set; }
        internal static int MetalConcentrate { get; private set; }
        internal static int MineralConcentrate { get; private set; }
        internal static int VacuumGeocementReady { get; private set; }
        internal static int ImperialFerrocreteReady { get; private set; }
        internal static string ProcessingResourceId { get; private set; } = string.Empty;
        internal static long ProcessingEndsUnix { get; private set; }
        internal static int ProcessingDurationSeconds { get; private set; }
        private static bool seen;

        internal static void BeginSnapshot() => seen = false;

        internal static void Apply(long revision, int stone, int metal, int mineral, int geocement,
            int ferrocrete, string processingResourceId, long processingEndsUnix, int duration)
        {
            seen = true;
            HasServerState = true;
            ConstructionStone = Mathf.Max(0, stone);
            MetalConcentrate = Mathf.Max(0, metal);
            MineralConcentrate = Mathf.Max(0, mineral);
            VacuumGeocementReady = Mathf.Max(0, geocement);
            ImperialFerrocreteReady = Mathf.Max(0, ferrocrete);
            ProcessingResourceId = processingResourceId ?? string.Empty;
            ProcessingEndsUnix = Math.Max(0, processingEndsUnix);
            ProcessingDurationSeconds = Mathf.Max(0, duration);
            Changed?.Invoke();
        }

        internal static void EndSnapshot()
        {
            if (seen || !HasServerState) return;
            HasServerState = false;
            Changed?.Invoke();
        }

        internal static int ProgressPercent
        {
            get
            {
                if (ProcessingDurationSeconds <= 0 || ProcessingEndsUnix <= 0) return 0;
                double remaining = ProcessingEndsUnix - DLWImperialWorldClock.UtcNowSeconds;
                return Mathf.RoundToInt(Mathf.Clamp01(1f - (float)(remaining / ProcessingDurationSeconds)) * 100f);
            }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWConstructionMaterialsProcessorStatus : MonoBehaviour
    {
        private TMP_Text label;
        private float nextRefresh;

        private void Awake()
        {
            RectTransform rect = new GameObject("ConstructionMaterialsStatus", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(TextMeshProUGUI)).GetComponent<RectTransform>();
            rect.SetParent(transform.parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            RectTransform owner = transform as RectTransform;
            rect.anchoredPosition = (owner != null ? owner.anchoredPosition : Vector2.zero) + new Vector2(0f, -760f);
            rect.sizeDelta = new Vector2(1650f, 130f);
            label = rect.GetComponent<TMP_Text>();
            MainLobbyButtonStyle.ApplyFont(label);
            label.fontSize = 18f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.92f, 0.48f, 0.16f, 1f);
            label.raycastTarget = false;
            Refresh();
        }

        private void OnEnable() => DLWOnlineConstructionMaterialsProcessorRuntime.Changed += Refresh;
        private void OnDisable() => DLWOnlineConstructionMaterialsProcessorRuntime.Changed -= Refresh;

        private void Update()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + 0.5f;
            Refresh();
        }

        private void Refresh()
        {
            if (label == null) return;
            if (!DLWOnlineConstructionMaterialsProcessorRuntime.HasServerState)
            {
                label.text = "ЛИНИЯ ГЕОЦЕМЕНТА И ФЕРРОКРИТА · ОЖИДАНИЕ ДАННЫХ";
                return;
            }
            string process = string.IsNullOrEmpty(DLWOnlineConstructionMaterialsProcessorRuntime.ProcessingResourceId)
                ? "ОЖИДАНИЕ СЫРЬЯ"
                : (DLWOnlineConstructionMaterialsProcessorRuntime.ProcessingResourceId == "vacuum_geocement"
                    ? "ГЕОЦЕМЕНТ" : "ФЕРРОКРИТ") + "  " +
                  DLWOnlineConstructionMaterialsProcessorRuntime.ProgressPercent + "%";
            label.text = "ПЕРЕРАБОТЧИК №11 · " + process + "\nКАМЕНЬ " +
                DLWOnlineConstructionMaterialsProcessorRuntime.ConstructionStone.ToString("N0") +
                " · МЕТАЛЛ " + DLWOnlineConstructionMaterialsProcessorRuntime.MetalConcentrate.ToString("N0") +
                " · МИНЕРАЛЫ " + DLWOnlineConstructionMaterialsProcessorRuntime.MineralConcentrate.ToString("N0") +
                " · ГОТОВО " + DLWOnlineConstructionMaterialsProcessorRuntime.VacuumGeocementReady.ToString("N0") +
                "/" + DLWOnlineConstructionMaterialsProcessorRuntime.ImperialFerrocreteReady.ToString("N0");
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWConstructionMaterialsTransportRuntime : MonoBehaviour
    {
        private const int ShipId = 3116;
        private RectTransform worldRoot;
        private RectTransform ship;
        private TMP_Text label;
        private Vector2 velocity;
        private float turnVelocity;
        private float nextLabelRefresh;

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
            if ((scene.name != DynastyDistrictCatalog.ImperialStorageScene &&
                 scene.name != DynastyDistrictCatalog.CraftsmenDistrictScene) ||
                FindAnyObjectByType<DLWConstructionMaterialsTransportRuntime>(FindObjectsInactive.Include) != null)
                return;
            GameObject host = new GameObject("DLWConstructionMaterialsTransportRuntime");
            SceneManager.MoveGameObjectToScene(host, scene);
            host.AddComponent<DLWConstructionMaterialsTransportRuntime>();
        }

        private void Update()
        {
            if (worldRoot == null)
            {
                RectTransform[] roots = Resources.FindObjectsOfTypeAll<RectTransform>();
                for (int i = 0; i < roots.Length; i++)
                    if (roots[i] != null && roots[i].name == "WorldObjects" && roots[i].gameObject.scene == gameObject.scene)
                    { worldRoot = roots[i]; break; }
                if (worldRoot == null) return;
            }
            if (!DLWOnlineFuelTransportRuntime.TryGet(ShipId, out var state) || state == null ||
                !state.Visible || state.LocationId != (gameObject.scene.name ==
                    DynastyDistrictCatalog.ImperialStorageScene ? "3" : "11"))
            {
                if (ship != null) Destroy(ship.gameObject);
                ship = null;
                return;
            }
            if (ship == null) Build(state);
            if (ship == null) return;
            float age = Mathf.Clamp((float)(DLWImperialWorldClock.UtcNowSeconds - state.LastMovementUnix), 0f, 1.25f);
            Vector2 target = state.Position + state.Velocity * age;
            ship.anchoredPosition = Vector2.SmoothDamp(ship.anchoredPosition, target, ref velocity,
                0.22f, 1050f, Time.unscaledDeltaTime);
            float angle = Mathf.SmoothDampAngle(ship.localEulerAngles.z, state.Angle,
                ref turnVelocity, 0.18f, 180f, Time.unscaledDeltaTime);
            ship.localEulerAngles = new Vector3(0f, 0f, angle);
            if (label != null)
                label.rectTransform.localEulerAngles = new Vector3(0f, 0f, -angle);
            if (label != null && Time.unscaledTime >= nextLabelRefresh)
            {
                nextLabelRefresh = Time.unscaledTime + 0.25f;
                label.text = "ГРУЗОВОЙ ТРАНСПОРТ «МОНОЛИТ» · " + state.CargoAmount + "/" +
                    state.CargoCapacity + " · " + StageLabel(state.RouteStage);
            }
        }

        private void Build(DLWOnlineFuelTransportSnapshot state)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_resource_cargo_ship_v1");
            if (sprite == null) return;
            ship = new GameObject("ConstructionMaterialsTransport_3116", typeof(RectTransform)).GetComponent<RectTransform>();
            ship.SetParent(worldRoot, false);
            ship.anchorMin = ship.anchorMax = ship.pivot = new Vector2(0.5f, 0.5f);
            ship.sizeDelta = new Vector2(250f, 300f);
            ship.anchoredPosition = state.Position;
            Image image = new GameObject("Body", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(ship, false);
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            if (state.FactionId == "empire")
                DLWImperialCargoV12Visual.TryCreate(ship, image);
            RectTransform labelRect = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(TextMeshProUGUI)).GetComponent<RectTransform>();
            labelRect.SetParent(ship, false);
            labelRect.anchorMin = labelRect.anchorMax = new Vector2(0.5f, 0f);
            labelRect.pivot = new Vector2(0.5f, 1f);
            labelRect.anchoredPosition = new Vector2(0f, -18f);
            labelRect.sizeDelta = new Vector2(620f, 55f);
            label = labelRect.GetComponent<TMP_Text>();
            MainLobbyButtonStyle.ApplyFont(label);
            label.fontSize = 15f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.92f, 0.65f, 0.25f, 1f);
            label.raycastTarget = false;
            DLWWorldInteractionTarget target = DLWWorldInteractionTarget.Attach(ship, DLWInteractionTargetKind.Npc,
                "imperial-transport-" + state.ShipId, "ТРАНСПОРТ «МОНОЛИТ»", "СТРОИТЕЛЬНАЯ ЛОГИСТИКА",
                new Vector2(280f, 340f), null, "Грузовой транспорт",
                "Доставка сырья и строительной продукции между Имперским хранилищем и Ремесленными верфями.");
            if (state.FactionId == "empire")
                DLWImperialNpcProfile.RegisterTransport(target, state.ShipId, "Грузовой транспорт");
            ship.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, new Vector2(75f, 100f));
            worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true)?.RefreshObstacles();
        }

        private static string StageLabel(string stage)
        {
            if (stage == "loading_storage") return "ЗАГРУЗКА СЫРЬЯ · №3";
            if (stage == "delivering_processor" || stage == "departing_storage") return "К ПЕРЕРАБОТЧИКУ · №11";
            if (stage == "servicing_processor") return "ОБМЕН ГРУЗА · №11";
            if (stage == "delivering_storage" || stage == "departing_processor") return "ГОТОВАЯ ПРОДУКЦИЯ · №3";
            if (stage == "unloading_storage") return "РАЗГРУЗКА · №3";
            return "СТОЯНКА · №3";
        }
    }
}
