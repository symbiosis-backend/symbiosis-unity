using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal enum DLWGarrisonAlertLevel { Routine, Elevated, Emergency }

    internal enum DLWGarrisonResponseDestination
    {
        MainGate,
        Slums,
        ShadowsSector,
        CivilianZone,
        ImperialCitadel,
        AttackedObject
    }

    internal readonly struct DLWGarrisonEmergencyOrder
    {
        internal readonly string RequestId;
        internal readonly DLWGarrisonResponseDestination Destination;
        internal readonly string TargetScene;
        internal readonly Vector2 TargetPosition;
        internal readonly double ServerIssuedUtcSeconds;

        internal DLWGarrisonEmergencyOrder(string requestId, DLWGarrisonResponseDestination destination,
            string targetScene, Vector2 targetPosition, double serverIssuedUtcSeconds)
        {
            RequestId = requestId;
            Destination = destination;
            TargetScene = targetScene;
            TargetPosition = targetPosition;
            ServerIssuedUtcSeconds = serverIssuedUtcSeconds;
        }
    }

    internal readonly struct DLWGarrisonSnapshot
    {
        internal readonly int ActivePatrols;
        internal readonly int ReserveShips;
        internal readonly int DockedShips;
        internal readonly int RepairingShips;
        internal readonly DLWGarrisonAlertLevel AlertLevel;
        internal readonly string DefenseStatus;
        internal readonly string ActiveRoute;
        internal readonly string WingStatus;
        internal readonly bool EmergencyResponseReady;

        internal DLWGarrisonSnapshot(int activePatrols, int reserveShips, int dockedShips, int repairingShips,
            DLWGarrisonAlertLevel alertLevel, string defenseStatus, string activeRoute, string wingStatus,
            bool emergencyResponseReady)
        {
            ActivePatrols = activePatrols;
            ReserveShips = reserveShips;
            DockedShips = dockedShips;
            RepairingShips = repairingShips;
            AlertLevel = alertLevel;
            DefenseStatus = defenseStatus;
            ActiveRoute = activeRoute;
            WingStatus = wingStatus;
            EmergencyResponseReady = emergencyResponseReady;
        }
    }

    // Presentation reads through this boundary. A server-authoritative source can replace the local source
    // without changing the location, patrol interpolation or UI.
    internal interface IDLWGarrisonStateSource
    {
        DLWGarrisonSnapshot GetSnapshot();
        bool TryGetEmergencyOrder(out DLWGarrisonEmergencyOrder order);
    }

    internal static class DLWGarrisonStateHub
    {
        private static IDLWGarrisonStateSource source = new DLWLocalGarrisonStateSource();
        internal static IDLWGarrisonStateSource Source => source;

        internal static void SetSource(IDLWGarrisonStateSource stateSource)
        {
            source = stateSource ?? new DLWLocalGarrisonStateSource();
        }
    }

    internal sealed class DLWLocalGarrisonStateSource : IDLWGarrisonStateSource
    {
        public bool TryGetEmergencyOrder(out DLWGarrisonEmergencyOrder order)
        {
            order = default;
            return false;
        }

        public DLWGarrisonSnapshot GetSnapshot()
        {
            int alive = 0;
            int repairing = 0;
            for (int i = 0; i < DLWGarrisonPatrolCatalog.EntityCount; i++)
            {
                float health = DLWImperialPatrolRuntimeState.GetHealth(DLWGarrisonPatrolCatalog.FirstEntityId + i);
                if (health > 0f) alive++;
                if (health > 0f && health < DLWImperialPatrolRuntimeState.PatrolMaximumHealth) repairing++;
            }

            float phase = DLWImperialPatrolSchedule.CurrentPhase(DLWImperialWorldClock.UtcNowSeconds);
            bool outbound = phase >= 15f && phase < 55f;
            bool external = phase >= 55f && phase < 100f;
            bool returning = phase >= 100f && phase < 145f;
            string wingStatus = outbound ? "СБОР И ВЫХОД В СТРОЮ" : external ? "ПАТРУЛЬ В СОСЕДНЕМ СЕКТОРЕ" :
                returning ? "ВОЗВРАЩЕНИЕ И СТЫКОВКА" : "ДЕЖУРСТВО У ПРИЧАЛОВ";
            string route = phase < 80f ? "Цитадель №1 · западное кольцо" : "Хранилища №3 · южное кольцо";
            int activePatrols = alive >= 5 ? 2 : alive >= 2 ? 1 : 0;
            int reserve = Mathf.Max(0, Mathf.Min(4, alive - 6));
            int docked = Mathf.Max(0, alive - (external ? 5 : outbound || returning ? 8 : 2));
            return new DLWGarrisonSnapshot(activePatrols, reserve, docked, repairing,
                DLWGarrisonAlertLevel.Routine, alive >= 8 ? "ЩИТЫ И БАТАРЕИ В НОРМЕ" : "ОГРАНИЧЕННАЯ ГОТОВНОСТЬ",
                route, wingStatus, alive >= 10);
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWImperialGarrisonBootstrap : MonoBehaviour
    {
        private const string SceneName = "DLW_ImperialGarrison";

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
            if (scene.name != SceneName || FindAnyObjectByType<DLWImperialGarrisonBootstrap>(FindObjectsInactive.Include) != null)
                return;
            GameObject root = new GameObject("DLW_ImperialGarrisonRuntime");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<DLWImperialGarrisonBootstrap>().Initialize();
        }

        private void Initialize()
        {
            SceneOrientationPolicy.ApplyLandscapeOnly();
            if (EventSystem.current == null && FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            gameObject.AddComponent<DLWImperialGarrisonController>();
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWImperialGarrisonController : MonoBehaviour
    {
        private const string BastionResourcePath = "DynastyLegacy/dlw_env_military_bastion_v1";
        private const string CentralFortressResourcePath = "DynastyLegacy/dlw_central_garrison_fortress_v16";
        private const string HangarResourcePath = "DynastyLegacy/dlw_env_military_interceptor_hangar_v3";
        private const string MilitaryDockResourcePath = "DynastyLegacy/dlw_garrison_military_dock_v11";
        private static readonly Color Ivory = new Color(0.94f, 0.91f, 0.8f, 1f);
        private static readonly Color ColdBlue = new Color(0.15f, 0.78f, 1f, 1f);
        private static readonly Color MilitaryRed = new Color(0.76f, 0.16f, 0.12f, 1f);
        private static readonly Color Gold = new Color(0.92f, 0.65f, 0.2f, 1f);
        private static readonly Color Violet = new Color(0.58f, 0.28f, 1f, 1f);

        private RectTransform safeAreaRoot;
        private RectTransform worldObjectsRoot;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;

        private void Awake()
        {
            BuildLocation();
            ApplySafeArea(true);
        }

        private void Update()
        {
            if (lastSafeArea != Screen.safeArea || lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height)
                ApplySafeArea(false);
        }

        private void BuildLocation()
        {
            GameObject canvasObject = new GameObject("DLWImperialGarrisonCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            Stretch(canvasRect);
            Image backdrop = CreateImage(canvasRect, "ImperialGarrisonBackdrop", Color.white);
            DLWOrbitalSceneLayout.ApplySharedBackground(backdrop);
            Stretch(backdrop.rectTransform);

            safeAreaRoot = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            safeAreaRoot.SetParent(canvasRect, false);
            Stretch(safeAreaRoot);
            worldObjectsRoot = DLWOrbitalSceneLayout.CreateWorldObjectsRoot(canvasRect, safeAreaRoot);

            BuildAmbientSpace();
            RectTransform commandCenter = BuildGarrisonObjects(out RectTransform westernMilitaryDock,
                out RectTransform easternMilitaryDock);
            BuildHeader();
            DLWOrbitalSceneLayout.InstallNavigation(worldObjectsRoot, safeAreaRoot);
            BuildInteractionSystem(commandCenter, westernMilitaryDock);
            DLWProfessionDutyRuntime.CreateMany(commandCenter, safeAreaRoot, worldObjectsRoot,
                "СЛУЖБА ЦЕНТРАЛЬНОГО ГАРНИЗОНА",
                new[] { "command", "defense", "tactics" },
                new[] { "КОМАНДОВАНИЕ", "ОБОРОНА", "ТАКТИКА" },
                new[]
                {
                    "Успешно завершённый и оплаченный патрульный цикл с возвращением и передачей данных.",
                    "Успешная служба в завершённом патрульном цикле с сохранением боевой готовности.",
                    "Завершённый маршрут патруля, возвращение и подтверждённая передача данных гарнизону."
                });
            DLWProfessionDutyRuntime.Create(westernMilitaryDock, safeAreaRoot, worldObjectsRoot,
                "sensor-warfare", "СЕНСОРНАЯ БОРЬБА",
                "Практика подтверждается только после полного оплаченного патрульного цикла и передачи серверных сенсорных данных.");
            DLWProfessionDutyRuntime.Create(easternMilitaryDock, safeAreaRoot, worldObjectsRoot,
                "drones", "УПРАВЛЕНИЕ ДРОНАМИ",
                "Практика подтверждается только после серверного вылета, возврата дрона и оплаченной передачи результатов патруля.");

            DLWPlayerCapsuleController capsule = worldObjectsRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (capsule != null)
            {
                capsule.RefreshObstacles();
                capsule.transform.SetAsLastSibling();
            }
        }

        private void BuildAmbientSpace()
        {
            Vector2[] beaconPositions =
            {
                new Vector2(-4700f, 2350f), new Vector2(4650f, 2250f), new Vector2(-4250f, -2450f),
                new Vector2(4300f, -2300f), new Vector2(-800f, 2700f), new Vector2(1200f, -2750f)
            };
            for (int i = 0; i < beaconPositions.Length; i++)
            {
                RectTransform root = CreateWorldRect(worldObjectsRoot, "DistantSignalBeacon_" + (i + 1), beaconPositions[i], new Vector2(18f, 18f));
                Image point = root.gameObject.AddComponent<Image>();
                point.color = i == beaconPositions.Length - 1 ? new Color(Violet.r, Violet.g, Violet.b, 0.36f) :
                    new Color(ColdBlue.r, ColdBlue.g, ColdBlue.b, 0.32f);
                point.raycastTarget = false;
                Outline halo = root.gameObject.AddComponent<Outline>();
                halo.effectColor = new Color(point.color.r, point.color.g, point.color.b, 0.24f);
                halo.effectDistance = new Vector2(5f, -5f);
                root.gameObject.AddComponent<DLWFloatingObjectMotion>().Configure(3f + i, 0.18f, i * 0.9f);
            }

            CreateDebris(new Vector2(-3600f, 1700f), new Vector2(90f, 20f), -18f);
            CreateDebris(new Vector2(3750f, -1450f), new Vector2(64f, 16f), 31f);
            CreateDebris(new Vector2(-3100f, -2200f), new Vector2(48f, 14f), 67f);
        }

        private void CreateDebris(Vector2 position, Vector2 size, float angle)
        {
            RectTransform debris = CreateWorldRect(worldObjectsRoot, "StaticOrbitalDebris", position, size);
            debris.localRotation = Quaternion.Euler(0f, 0f, angle);
            Image image = debris.gameObject.AddComponent<Image>();
            image.color = new Color(0.28f, 0.34f, 0.39f, 0.28f);
            image.raycastTarget = false;
        }

        private RectTransform BuildGarrisonObjects(out RectTransform westernMilitaryDock,
            out RectTransform easternMilitaryDock)
        {
            Sprite bastion = global::DownloadedResources.Load<Sprite>(CentralFortressResourcePath);
            if (bastion == null) bastion = global::DownloadedResources.Load<Sprite>(BastionResourcePath);
            Sprite hangar = global::DownloadedResources.Load<Sprite>(MilitaryDockResourcePath);
            if (hangar == null) hangar = global::DownloadedResources.Load<Sprite>(HangarResourcePath);
            if (bastion == null) Debug.LogError("[DynastyLegacy] Garrison bastion sprite is missing: " + BastionResourcePath);
            if (hangar == null) Debug.LogError("[DynastyLegacy] Garrison hangar sprite is missing: " + HangarResourcePath);

            RectTransform commandCenter = CreateWorldSprite("CentralGarrisonFortress", Vector2.zero, new Vector2(1550f, 1430f), bastion);
            AddObstacle(commandCenter, new Vector2(600f, 560f));
            AddWorldLabel(commandCenter, "ЦЕНТРАЛЬНАЯ КРЕПОСТЬ · КОМАНДОВАНИЕ", new Vector2(0f, -785f), Gold);

            RectTransform leftDock = CreateDock("WesternMilitaryDock", new Vector2(-2620f, 730f), false, hangar);
            westernMilitaryDock = leftDock;
            RectTransform rightDock = CreateDock("EasternMilitaryDock", new Vector2(2620f, 730f), true, hangar);
            easternMilitaryDock = rightDock;
            AddWorldLabel(leftDock, "ВОЕННЫЙ ПРИЧАЛ А", new Vector2(0f, -610f), ColdBlue);
            AddWorldLabel(rightDock, "ВОЕННЫЙ ПРИЧАЛ Б", new Vector2(0f, -610f), ColdBlue);

            CreateDefensePlatform("DefenseBatteryNorthWest", new Vector2(-2150f, 2300f), MilitaryRed, 14f);
            CreateDefensePlatform("DefenseBatteryNorthEast", new Vector2(2150f, 2300f), MilitaryRed, -14f);
            CreateDefensePlatform("ShieldProjectorSouthWest", new Vector2(-2450f, -1700f), ColdBlue, 42f);
            CreateDefensePlatform("ShieldProjectorSouthEast", new Vector2(2450f, -1700f), ColdBlue, -42f);

            RectTransform relay = CreateWorldRect(worldObjectsRoot, "CommandRelay", new Vector2(3650f, 2050f), new Vector2(430f, 430f));
            relay.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Image relayBody = relay.gameObject.AddComponent<Image>();
            Sprite relayArt = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_garrison_command_relay_v02");
            relayBody.sprite = relayArt;
            relayBody.preserveAspect = true;
            relayBody.color = relayArt != null ? Color.white : new Color(0.055f, 0.075f, 0.12f, 0.96f);
            relayBody.raycastTarget = false;
            if (relayArt == null)
            {
                Outline relayOutline = relay.gameObject.AddComponent<Outline>();
                relayOutline.effectColor = new Color(Violet.r, Violet.g, Violet.b, 0.9f);
                relayOutline.effectDistance = new Vector2(4f, -4f);
                RectTransform relayCore = CreateWorldRect(relay, "RelayEnergyCore", Vector2.zero, new Vector2(140f, 140f));
                Image relayCoreImage = relayCore.gameObject.AddComponent<Image>();
                relayCoreImage.color = new Color(Violet.r, Violet.g, Violet.b, 0.68f);
                relayCoreImage.raycastTarget = false;
            }
            AddObstacle(relay, new Vector2(205f, 205f));
            AddWorldLabel(relay, "КОМАНДНЫЙ РЕТРАНСЛЯТОР", new Vector2(0f, -335f), Violet, -45f);
            return commandCenter;
        }

        private RectTransform CreateDock(string name, Vector2 position, bool mirrored, Sprite hangar)
        {
            RectTransform dock = CreateWorldRect(worldObjectsRoot, name, position, new Vector2(1120f, 1060f));
            Image dockImage = dock.gameObject.AddComponent<Image>();
            dockImage.sprite = hangar;
            dockImage.preserveAspect = true;
            dockImage.color = Color.white;
            dockImage.raycastTarget = false;
            // The source is symmetric enough for both docks; keeping the root scale positive also keeps
            // labels and obstacle coordinates readable and stable.
            AddObstacle(dock, new Vector2(430f, 390f));
            return dock;
        }

        private void CreateDefensePlatform(string name, Vector2 position, Color accent, float angle)
        {
            RectTransform root = CreateWorldRect(worldObjectsRoot, name, position, new Vector2(350f, 350f));
            root.localRotation = Quaternion.Euler(0f, 0f, angle);
            string artPath = name switch
            {
                "DefenseBatteryNorthWest" => "DynastyLegacy/dlw_garrison_battery_nw_v03",
                "DefenseBatteryNorthEast" => "DynastyLegacy/dlw_garrison_battery_ne_v03",
                "ShieldProjectorSouthWest" => "DynastyLegacy/dlw_garrison_shield_projector_sw_v03",
                "ShieldProjectorSouthEast" => "DynastyLegacy/dlw_garrison_shield_projector_se_v03",
                _ => null
            };
            Sprite platformArt = artPath != null ? global::DownloadedResources.Load<Sprite>(artPath) : null;
            Image body = root.gameObject.AddComponent<Image>();
            if (platformArt != null)
            {
                body.sprite = platformArt;
                body.color = Color.white;
                body.preserveAspect = true;
                body.raycastTarget = false;
                AddObstacle(root, new Vector2(175f, 175f));
                return;
            }
            // Preserve the procedural emitter only when the selected art is missing.
            body.color = new Color(0.045f, 0.062f, 0.078f, 0.98f);
            body.raycastTarget = false;
            Outline outline = root.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(Gold.r, Gold.g, Gold.b, 0.82f);
            outline.effectDistance = new Vector2(3f, -3f);
            RectTransform emitter = CreateWorldRect(root, "EnergyEmitter", Vector2.zero, new Vector2(210f, 70f));
            Image emitterImage = emitter.gameObject.AddComponent<Image>();
            emitterImage.color = new Color(accent.r, accent.g, accent.b, 0.74f);
            emitterImage.raycastTarget = false;
            AddObstacle(root, new Vector2(175f, 175f));
        }

        private void BuildHeader()
        {
            Image header = CreatePanel(safeAreaRoot, "GarrisonHeader", new Color(0.008f, 0.02f, 0.032f, 0.96f), Gold);
            SetAnchors(header.rectTransform, new Vector2(0.018f, 0.91f), new Vector2(0.982f, 0.982f));
            TMP_Text title = CreateText(header.rectTransform, "Title", "ИМПЕРСКИЙ ГАРНИЗОН", 24f, FontStyles.Bold, TextAlignmentOptions.Left);
            SetAnchors(title.rectTransform, new Vector2(0.025f, 0.12f), new Vector2(0.54f, 0.88f));
            title.color = Ivory;
            TMP_Text cluster = CreateText(header.rectTransform, "Cluster", "СЕКТОР 23  ·  ЦЕНТРАЛЬНЫЙ ВОЕННЫЙ РЕЗЕРВ", 14f,
                FontStyles.Bold, TextAlignmentOptions.Right);
            SetAnchors(cluster.rectTransform, new Vector2(0.5f, 0.12f), new Vector2(0.865f, 0.88f));
            cluster.color = new Color(ColdBlue.r, ColdBlue.g, ColdBlue.b, 0.9f);
        }

        private void BuildInteractionSystem(RectTransform commandCenter, RectTransform militaryDock)
        {
            DLWPlayerCapsuleController capsule = worldObjectsRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (capsule == null) return;
            DLWGarrisonInteractionSystem system = safeAreaRoot.gameObject.AddComponent<DLWGarrisonInteractionSystem>();
            system.Configure(safeAreaRoot, capsule.transform as RectTransform, commandCenter, militaryDock);
        }

        private RectTransform CreateWorldSprite(string name, Vector2 position, Vector2 size, Sprite sprite)
        {
            RectTransform root = CreateWorldRect(worldObjectsRoot, name, position, size);
            Image image = root.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.color = Color.white;
            image.raycastTarget = false;
            return root;
        }

        private static RectTransform CreateWorldRect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            RectTransform root = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = position;
            root.sizeDelta = size;
            return root;
        }

        private static void AddObstacle(RectTransform root, Vector2 halfSize)
        {
            root.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, halfSize);
        }

        private static void AddWorldLabel(RectTransform parent, string value, Vector2 position, Color color, float counterRotation = 0f)
        {
            TMP_Text label = CreateText(parent, "ObjectLabel", value, 14f, FontStyles.Bold, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = label.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            label.rectTransform.anchoredPosition = position;
            label.rectTransform.sizeDelta = new Vector2(650f, 42f);
            label.rectTransform.localRotation = Quaternion.Euler(0f, 0f, counterRotation);
            label.color = color;
        }

        private void ApplySafeArea(bool force)
        {
            if (safeAreaRoot == null || Screen.width <= 0 || Screen.height <= 0) return;
            Rect safe = Screen.safeArea;
            Vector2Int size = new Vector2Int(Screen.width, Screen.height);
            if (!force && safe == lastSafeArea && size == lastScreenSize) return;
            lastSafeArea = safe;
            lastScreenSize = size;
            DLWLandscapeSafeArea.Apply(safeAreaRoot, safe);
        }

        internal static Image CreatePanel(Transform parent, string name, Color color, Color outlineColor)
        {
            Image panel = CreateImage(parent, name, color);
            Outline outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = outlineColor;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            outline.useGraphicAlpha = true;
            DLWPhoneHudStyle.LegacyPanel(panel); return panel;
        }

        internal static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            imageObject.transform.SetParent(parent, false);
            Image image = imageObject.GetComponent<Image>();
            image.color = color;
            return image;
        }

        internal static TMP_Text CreateText(Transform parent, string name, string value, float size, FontStyles style,
            TextAlignmentOptions alignment)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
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

        internal static Button CreateButton(Transform parent, string name, string label, Color background, Color foreground,
            UnityEngine.Events.UnityAction action, float fontSize)
        {
            Image image = CreatePanel(parent, name, background, new Color(foreground.r, foreground.g, foreground.b, 0.86f));
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            TMP_Text text = CreateText(image.rectTransform, "Label", label, fontSize, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, new Vector2(10f, 5f), new Vector2(-10f, -5f));
            text.color = foreground;
            DLWPhoneHudStyle.LegacyButton(button); return button;
        }

        internal static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        internal static void Stretch(RectTransform rect) => Stretch(rect, Vector2.zero, Vector2.zero);

        internal static void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWGarrisonInteractionSystem : MonoBehaviour
    {
        private const float InteractionDistance = 820f;
        private static readonly Color Gold = new Color(0.92f, 0.65f, 0.2f, 1f);
        private static readonly Color Blue = new Color(0.15f, 0.78f, 1f, 1f);
        private RectTransform player;
        private RectTransform commandCenter;
        private RectTransform militaryDock;
        private GameObject prompt;
        private TMP_Text promptLabel;
        private GameObject details;
        private TMP_Text detailsTitle;
        private TMP_Text detailsBody;
        private bool commandSelected;
        private float nextRefresh;

        internal void Configure(RectTransform uiRoot, RectTransform playerRect, RectTransform commandTarget, RectTransform dockTarget)
        {
            player = playerRect;
            commandCenter = commandTarget;
            militaryDock = dockTarget;
            BuildUi(uiRoot);
        }

        private void BuildUi(RectTransform uiRoot)
        {
            Image promptPanel = DLWImperialGarrisonController.CreatePanel(uiRoot, "GarrisonInteractionPrompt",
                new Color(0.008f, 0.023f, 0.038f, 0.96f), Blue);
            DLWImperialGarrisonController.SetAnchors(promptPanel.rectTransform, new Vector2(0.33f, 0.095f), new Vector2(0.67f, 0.16f));
            prompt = promptPanel.gameObject;
            promptLabel = DLWImperialGarrisonController.CreateText(promptPanel.rectTransform, "Label", string.Empty, 14f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWImperialGarrisonController.SetAnchors(promptLabel.rectTransform, new Vector2(0.04f, 0.08f), new Vector2(0.7f, 0.92f));
            promptLabel.color = new Color(0.86f, 0.92f, 0.96f, 1f);
            Button open = DLWImperialGarrisonController.CreateButton(promptPanel.rectTransform, "OpenStatus", "ОТКРЫТЬ",
                new Color(0.035f, 0.08f, 0.11f, 1f), Blue, OpenDetails, 13f);
            DLWImperialGarrisonController.SetAnchors(open.image.rectTransform, new Vector2(0.72f, 0.14f), new Vector2(0.96f, 0.86f));
            DLWObjectActionRuntime.Bind(prompt, open, uiRoot,
                () => commandSelected ? commandCenter : militaryDock, "ГАРНИЗОН ИМПЕРИИ",
                "Командование и военный док. Откройте сводку выбранного объекта, чтобы увидеть его состояние.");
            prompt.SetActive(false);

            Image detailsPanel = DLWImperialGarrisonController.CreatePanel(uiRoot, "GarrisonStatusPanel",
                new Color(0.006f, 0.018f, 0.03f, 0.985f), Gold);
            DLWImperialGarrisonController.SetAnchors(detailsPanel.rectTransform, new Vector2(0.23f, 0.625f), new Vector2(0.77f, 0.895f));
            details = detailsPanel.gameObject;
            detailsTitle = DLWImperialGarrisonController.CreateText(detailsPanel.rectTransform, "Title", string.Empty, 20f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWImperialGarrisonController.SetAnchors(detailsTitle.rectTransform, new Vector2(0.045f, 0.74f), new Vector2(0.8f, 0.92f));
            detailsTitle.color = new Color(0.95f, 0.9f, 0.76f, 1f);
            detailsBody = DLWImperialGarrisonController.CreateText(detailsPanel.rectTransform, "Body", string.Empty, 15f,
                FontStyles.Normal, TextAlignmentOptions.TopLeft);
            DLWImperialGarrisonController.SetAnchors(detailsBody.rectTransform, new Vector2(0.05f, 0.1f), new Vector2(0.95f, 0.73f));
            detailsBody.color = new Color(0.75f, 0.84f, 0.9f, 1f);
            Button close = DLWImperialGarrisonController.CreateButton(detailsPanel.rectTransform, "Close", "ЗАКРЫТЬ",
                new Color(0.08f, 0.035f, 0.03f, 1f), Gold, CloseDetails, 12f);
            DLWImperialGarrisonController.SetAnchors(close.image.rectTransform, new Vector2(0.81f, 0.79f), new Vector2(0.95f, 0.92f));
            details.SetActive(false);
        }

        private void Update()
        {
            if (player == null || commandCenter == null || militaryDock == null) return;
            float commandDistance = Vector2.Distance(player.anchoredPosition, commandCenter.anchoredPosition);
            float dockDistance = Vector2.Distance(player.anchoredPosition, militaryDock.anchoredPosition);
            bool inRange = Mathf.Min(commandDistance, dockDistance) <= InteractionDistance;
            commandSelected = commandDistance <= dockDistance;
            prompt.SetActive(inRange && !details.activeSelf);
            if (prompt.activeSelf)
                promptLabel.text = commandSelected ? "КОМАНДНЫЙ ЦЕНТР · ДОСТУП К СТАТУСУ" : "ВОЕННЫЙ ПРИЧАЛ А · ДАННЫЕ ЗВЕНА";
            if (details.activeSelf && Time.unscaledTime >= nextRefresh)
            {
                RefreshDetails();
                nextRefresh = Time.unscaledTime + 1f;
            }
        }

        private void OpenDetails()
        {
            details.SetActive(true);
            details.transform.SetAsLastSibling();
            prompt.SetActive(false);
            RefreshDetails();
        }

        private void CloseDetails() => details.SetActive(false);

        private void RefreshDetails()
        {
            DLWGarrisonSnapshot state = DLWGarrisonStateHub.Source.GetSnapshot();
            StringBuilder body = new StringBuilder(280);
            if (commandSelected)
            {
                detailsTitle.text = "КОМАНДНЫЙ ЦЕНТР · СТАТУС ГАРНИЗОНА";
                body.Append("Активные патрули: ").Append(state.ActivePatrols)
                    .Append("\nКорабли в резерве: ").Append(state.ReserveShips)
                    .Append("\nУровень тревоги: ").Append(AlertText(state.AlertLevel))
                    .Append("\nОборона: ").Append(state.DefenseStatus)
                    .Append("\nЭкстренный вылет: ").Append(state.EmergencyResponseReady ? "АРХИТЕКТУРА ГОТОВА" : "ОГРАНИЧЕН");
                if (DLWGarrisonStateHub.Source.TryGetEmergencyOrder(out DLWGarrisonEmergencyOrder order))
                    body.Append("\nПриказ сервера: ").Append(order.Destination).Append(" · ").Append(order.TargetScene);
            }
            else
            {
                detailsTitle.text = "ВОЕННЫЙ ПРИЧАЛ А · СОСТОЯНИЕ ЗВЕНА";
                body.Append("Размещено кораблей: ").Append(state.DockedShips)
                    .Append("\nСостояние группы: ").Append(state.WingStatus)
                    .Append("\nТекущий маршрут: ").Append(state.ActiveRoute)
                    .Append("\nНа ремонте: ").Append(state.RepairingShips)
                    .Append("\nГотовность: ").Append(state.EmergencyResponseReady ? "ПОЛНАЯ" : "ЧАСТИЧНАЯ");
            }
            detailsBody.text = body.ToString();
        }

        private static string AlertText(DLWGarrisonAlertLevel level)
        {
            switch (level)
            {
                case DLWGarrisonAlertLevel.Emergency: return "БОЕВАЯ ТРЕВОГА";
                case DLWGarrisonAlertLevel.Elevated: return "ПОВЫШЕННЫЙ";
                default: return "ШТАТНЫЙ";
            }
        }
    }
}
