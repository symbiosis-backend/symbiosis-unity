using System;
using System.Collections;
using System.Text;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Developer-facing projection of the server-authoritative Imperial civilization state.
    // This window owns no inventory, fleet or sector state and cannot simulate a successful order locally.
    [DisallowMultipleComponent]
    internal sealed class DLWImperialControlCenterRuntime : MonoBehaviour
    {
        private const string SceneName = "DLW_ImperialPalace";
        private const string StatusPath = "/dynasty/world/industry/civilization/status";
        private const string LiveStatusPath = "/dynasty/world/civilization/live-status";
        private const string CouncilBriefingsPath = "/dynasty/world/industry/civilization/dev/control-center/council-briefings";
        private const string ControlStatusPath = "/dynasty/world/civilization/control/status";
        private const string ControlAuditPath = "/dynasty/world/civilization/control/audit?limit=30";
        private const string ControlCommandPath = "/dynasty/world/civilization/control/commands";
        private const string ReinforcementPath = "/dynasty/world/industry/civilization/dev/control-center/reinforcement";
        private const string SpritePath = "DynastyLegacy/dlw_imperial_control_center_v05";
        private const string EmblemPath = "DynastyLegacy/dlw_solaris_canonical_medallion_v1";
        private RectTransform safeArea, station, capsule, fleetControls, sectorControls, liveControls, controlControls;
        private GameObject frame;
        private TMP_Text subtitle, body, fleetSelection, sectorSelection;
        private Button fleetPrevious, fleetMinus, fleetPlus, fleetNext, liveRefresh, controlFlag, controlPriority,
            controlReserveMinus, controlReservePlus, controlReview, controlSubmitReview;
        private Button sectorPrevious, sectorDispatch, sectorNext;
        private DLWIndustryStatus status;
        private UnityWebRequest pending, livePending, controlPending;
        private UnityWebRequest councilPending;
        private Button councilRefresh;
        private CouncilBriefings councilBriefings;
        private string councilError = "";
        private string councilSessionToken;
        private float nextCouncilRefresh;

        [Serializable] private sealed class CouncilBriefings
        {
            public bool success;
            public long lastTickUnix;
            public CouncilReports reports;
            public CouncilFreight[] deliveries;
            public CouncilOrder[] orders;
            public CouncilPersonnelRequest[] personnelRequests;
        }
        [Serializable] private sealed class CouncilPersonnelRequest
        {
            public string id, officer, facilityId, profession, status, candidateNpcId, trainingSessionId;
            public int minimumLevel, affectedCases, qualifiedTeams;
        }
        [Serializable] private sealed class CouncilFreight
        {
            public string id, itemId, stage, blocker, captainName, sourceSector, destinationSector, unloadTxId, orderId;
            public float amount;
            public long stageEndsUnix, acknowledgedAtUnix, elapsedSeconds;
            public long estimatedDeliveryUnix, unloadedAtUnix, deliveryVarianceSeconds;
            public bool developmentReviewPending;
            public CouncilDevelopmentTask developmentTask;
        }
        [Serializable] private sealed class CouncilDevelopmentTask
        {
            public string id;
            public long issuedAtUnix;
            public CouncilStageTiming stageVarianceSeconds;
        }
        [Serializable] private sealed class CouncilStageTiming
        {
            public int beforeLoading, loading, loadedTransit, unloading;
        }
        [Serializable] private sealed class CouncilReports { public CouncilReport treasurer, marshal, chancellor; }
        [Serializable] private sealed class CouncilReport { public long observedAtUnix; public CouncilFacts facts; }
        [Serializable] private sealed class CouncilFacts
        {
            public string status, shipInstanceId, sectorId, commandId, receiptId, lossReceiptId;
            public long lastUpdatedAtUnix;
            public int readyBeds, queuedCount, treatingCount, awaitingSuppliesCount, openProcurementCount;
            public CouncilDemand demand;
            public CouncilReserveProjection reserveProjection;
            public CouncilOrder order;
            public CouncilInput[] inputs;
            public CouncilProduction[] production;
            public DLWIndustryBlocker[] procurementBlockers;
            public CouncilPopulationGrowth populationGrowth;
            public CouncilFleetAssignment[] fleetAssignments;
        }
        [Serializable] private sealed class CouncilFleetAssignment
        {
            public string shipInstanceId, fleetId, duty, stationLocationId;
        }
        [Serializable] private sealed class CouncilPopulationGrowth
        {
            public string currentStage, professionId, mandateStatus;
            public int shortage;
            public long stageEndsAtUnix;
            public DLWIndustryBlocker[] executionBlockers, planningBlockers;
            public CouncilGrowthProgramStatus[] programStatuses;
            public CouncilGrowthSupplyReview supplyReview;
            public CouncilGrowthSupplyRequest[] activeSupplyRequests;
            public CouncilGrowthSupplyOrder lastSupplyOrder;
        }
        [Serializable] private sealed class CouncilGrowthSupplyOrder
        {
            public string missionId, itemId, sourceFacilityId, destinationFacilityId, stage;
            public float amount;
            public long atUnix;
            public long deliveryAcknowledgedAtUnix;
        }
        [Serializable] private sealed class CouncilGrowthProgramStatus
        {
            public string slotId, programId, jobId, status;
            public long stageEndsAtUnix;
            public CouncilGrowthProgramBlocker[] blockers;
        }
        [Serializable] private sealed class CouncilGrowthProgramBlocker
        {
            public string kind, activeProgramId, activeJobId;
        }
        [Serializable] private sealed class CouncilGrowthSupplyRequest
        {
            public string itemId, targetFacilityId;
            public float amount;
            public CouncilGrowthSupplyProgress progress;
        }
        [Serializable] private sealed class CouncilGrowthSupplyProgress
        {
            public bool ready, acted;
            public string blocker;
        }
        [Serializable] private sealed class CouncilGrowthSupplyReview
        {
            public string status, forecastFacilityId;
            public int availableQualifiedPilots;
            public CouncilPilotCapacity pilotCapacity;
            public CouncilGrowthSupplyItem[] items;
            public CouncilGrowthTransportMission[] activeTransportMissions;
        }
        [Serializable] private sealed class CouncilPilotCapacity
        {
            public int activeRequestCount;
            public CouncilAcademyBlocker[] academyBlockers;
            public CouncilAssignedPilot[] assignedPilots;
            public CouncilInstructorAssignment instructorAssignment;
            public string readyCandidateNpcId;
            public bool instructorAvailable;
            public CouncilAcademySupply[] missingTrainingSupplies;
        }
        [Serializable] private sealed class CouncilAcademySupply
        {
            public string itemId;
            public float amount;
        }
        [Serializable] private sealed class CouncilInstructorAssignment
        {
            public string jobId;
            public long endsAtUnix;
        }
        [Serializable] private sealed class CouncilAssignedPilot
        {
            public string npcId, name, missionId, vehicleId, stage;
            public long stageEndsAtUnix;
        }
        [Serializable] private sealed class CouncilAcademyBlocker
        {
            public string kind;
            public int currentPilots, maximumPilots;
        }
        [Serializable] private sealed class CouncilGrowthTransportMission
        {
            public string id, vehicleId, itemId, stage;
            public long stageEndsUnix;
        }
        [Serializable] private sealed class CouncilGrowthSupplyItem
        {
            public string itemId, candidateSourceFacilityId, candidateVehicleId, transportBlocker;
            public string[] candidateRouteToSource;
            public float required, availableSurplus, protectedReserve;
        }
        [Serializable] private sealed class CouncilDemand { public float deficit; }
        [Serializable] private sealed class CouncilReserveProjection
        {
            public float current, target, loadedInbound, remainingDeficit;
        }
        [Serializable] private sealed class CouncilOrder
        {
            public string id, recipient, contractStatus, status, issuer, itemId, shipInstanceId, receiptId;
            public long issuedAtUnix;
            public CouncilExecution execution;
        }
        [Serializable] private sealed class CouncilExecution { public string status, blocker, missionId; }
        [Serializable] private sealed class CouncilInput { public string itemId; public float available, required; public CouncilDelivery[] inbound; }
        [Serializable] private sealed class CouncilDelivery { public string id, status; public float amount; }
        [Serializable] private sealed class CouncilProduction { public string id; public long endsAtUnix; }
        private LiveStatusResponse liveStatus;
        private ControlStatusResponse controlStatus;
        private ControlAuditResponse controlAudit;
        private string tab = "СВОДКА", liveStatusError = "Ожидание authoritative live-снимка.",
            controlError = "Ожидание server-authoritative control state.", selectedReviewOrder = "review_dispatch";
        private string feedback = string.Empty, retryReinforcementCommandId = string.Empty,
            retryReinforcementDestinationId = string.Empty;
        private int selectedFleetIndex, selectedSectorIndex;

        private static readonly string[] PriorityIds = { "food", "water", "energy", "medical", "transport", "reinvestment" };
        private static readonly string[] ReviewOrders = { "review_dispatch", "review_production", "review_fleet", "review_incident" };

        [Serializable]
        private sealed class ReinforcementCommand
        {
            public string commandId, destinationLocationId;
        }

        // Kept local so the Control Center compiles independently of the optional HUD observer.
        // JsonUtility matches this read-only projection by field name.
        [Serializable]
        private sealed class LiveMetric
        {
            public string label, value, status, progressLabel;
            public double progress;
            public bool hasProgress;
        }

        [Serializable]
        private sealed class LiveSection { public string id, label; public LiveMetric[] items; }

        [Serializable]
        private sealed class LiveDomain
        {
            public string label;
            public LiveSection[] sections;
            public LiveMetric[] physical, production, transport, wBarter, needsHealth,
                incidentsBlockers, population, reinvestment;

            public LiveMetric[] Rows(string id)
            {
                string key = Normalize(id);
                if (sections != null) foreach (LiveSection section in sections)
                    if (section != null && Normalize(section.id) == key) return section.items;
                switch (key)
                {
                    case "physical": return physical;
                    case "production": return production;
                    case "transport": return transport;
                    case "wbarter": return wBarter;
                    case "needshealth": return needsHealth;
                    case "incidentsblockers": return incidentsBlockers;
                    case "population": return population;
                    case "reinvestment": return reinvestment;
                    default: return null;
                }
            }

            private static string Normalize(string value) => string.IsNullOrWhiteSpace(value) ? string.Empty :
                value.Replace("-", string.Empty).Replace("_", string.Empty).Replace("/", string.Empty).Trim().ToLowerInvariant();
        }

        [Serializable]
        private sealed class LiveStatusResponse
        {
            public bool success, authoritative;
            public string serverTime;
            public LiveDomain empire, shadows, world;
        }

        [Serializable] private sealed class ControlFeatureFlags { public bool civilization_control_plane_enabled; }
        [Serializable] private sealed class ControlTargets { public int reserve_days; }
        [Serializable] private sealed class ControlState
        {
            public string authority, updatedAt;
            public long revision;
            public ControlFeatureFlags featureFlags;
            public string[] priorities;
            public ControlTargets targets;
        }
        [Serializable] private sealed class ControlStatusResponse
        {
            public bool success, authoritative;
            public string error;
            public ControlState control;
        }
        [Serializable] private sealed class ControlAuditEntry
        {
            public long auditId, createdAtUnix;
            public string commandId, eventType;
        }
        [Serializable] private sealed class ControlAuditResponse
        {
            public bool success, authoritative;
            public string error;
            public ControlAuditEntry[] audit;
        }
        [Serializable] private sealed class ControlCommand
        {
            public string kind, idempotencyKey, flag;
            public bool enabled;
            public string[] priorities;
            public string target, order, scope, note;
            public int value;
        }
        [Serializable] private sealed class ControlFleetTargetValue { public string blueprintId; public int targetCount; }
        [Serializable] private sealed class ControlFleetTargetCommand
        {
            public string kind, idempotencyKey, target;
            public ControlFleetTargetValue value;
        }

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
            if (scene.name != SceneName ||
                FindAnyObjectByType<DLWImperialControlCenterRuntime>(FindObjectsInactive.Include) != null) return;
            GameObject root = new GameObject("DLWImperialControlCenterRuntime");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<DLWImperialControlCenterRuntime>();
        }

        private IEnumerator Start()
        {
            for (int attempt = 0; attempt < 180 && (safeArea == null || station == null); attempt++)
            {
                RectTransform world = null;
                foreach (RectTransform rect in Resources.FindObjectsOfTypeAll<RectTransform>())
                {
                    if (rect == null || rect.gameObject.scene != gameObject.scene) continue;
                    if (rect.name == "SafeArea") safeArea = rect;
                    else if (rect.name == "WorldObjects") world = rect;
                }
                if (world != null && station == null) BuildStation(world);
                yield return null;
            }
            if (safeArea == null || station == null) yield break;
            DLWObjectActionRuntime.CreateWorldAction(safeArea, () => station, "ИМПЕРСКИЙ КОНТРОЛЬНЫЙ ЦЕНТР",
                Open, Available, "Стратегические запасы, флот, подконтрольные и соседние сектора.", "industry");
            DLWObjectActionRuntime.CreateRestoreAction(safeArea, () => station, "ИМПЕРСКИЙ КОНТРОЛЬНЫЙ ЦЕНТР",
                Restore, () => frame != null && !frame.activeSelf && Available(), "Развернуть контрольный центр.");
        }

        private void BuildStation(RectTransform world)
        {
            station = new GameObject("ImperialControlCenter01", typeof(RectTransform), typeof(Image))
                .GetComponent<RectTransform>();
            station.SetParent(world, false);
            station.anchorMin = station.anchorMax = station.pivot = new Vector2(.5f, .5f);
            station.anchoredPosition = new Vector2(-2200f, -1200f);
            station.sizeDelta = new Vector2(1120f, 1120f);
            Image image = station.GetComponent<Image>();
            image.sprite = global::DownloadedResources.Load<Sprite>(SpritePath) ??
                global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_imperial_control_center_v2");
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.color = image.sprite == null ? new Color(.85f, .58f, .12f, .9f) : Color.white;
            RectTransform emblem = new GameObject("CanonicalSolarisMedallion", typeof(RectTransform), typeof(Image))
                .GetComponent<RectTransform>();
            emblem.SetParent(station, false);
            emblem.anchorMin = emblem.anchorMax = emblem.pivot = new Vector2(.5f, .5f);
            emblem.anchoredPosition = Vector2.zero;
            emblem.sizeDelta = new Vector2(382f, 382f);
            Image emblemImage = emblem.GetComponent<Image>();
            emblemImage.sprite = global::DownloadedResources.Load<Sprite>(EmblemPath);
            emblemImage.preserveAspect = true;
            emblemImage.raycastTarget = false;
            emblemImage.color = emblemImage.sprite == null ? Color.clear : Color.white;
            station.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, new Vector2(340f, 340f));
            capsule = world.GetComponentInChildren<DLWPlayerCapsuleController>(true)?.transform as RectTransform;
        }

        private bool Available()
        {
            if (station == null || (frame != null && frame.activeSelf) ||
                ProfileService.I == null || !ProfileService.I.HasVerifiedOzkullarDeveloperSession) return false;
            if (capsule == null)
                capsule = FindAnyObjectByType<DLWPlayerCapsuleController>(FindObjectsInactive.Include)?.transform as RectTransform;
            return capsule != null && Vector2.Distance(capsule.anchoredPosition, station.anchoredPosition) <= 1250f;
        }

        private void Open()
        {
            if (frame == null) BuildWindow();
            frame.SetActive(true);
            frame.transform.SetAsLastSibling();
            if (tab == "СОВЕТ") StartCoroutine(FetchCouncilBriefings());
            StartCoroutine(Fetch());
            StartCoroutine(FetchLiveStatus());
            StartCoroutine(RefreshControlAfterCommand());
        }

        internal bool TryOpenFromPalace(string section)
        {
            if (safeArea == null || ProfileService.I == null ||
                !ProfileService.I.HasVerifiedOzkullarDeveloperSession)
                return false;

            tab = section;
            Open();
            Render();
            return true;
        }

        private void Restore() { if (frame != null) frame.SetActive(true); }
        private void Close() { if (frame != null) frame.SetActive(false); }
        private void Minimize() { if (frame != null) frame.SetActive(false); }

        private void BuildWindow()
        {
            RectTransform root = DLWObjectWindowUi.Frame(safeArea, "ImperialControlCenterWindow",
                "ИМПЕРСКИЙ КОНТРОЛЬНЫЙ ЦЕНТР · ЛОКАЦИЯ 1", Close, Minimize);
            frame = root.gameObject;
            subtitle = DLWObjectWindowUi.Label(root, "Authority", "Загрузка server-authoritative snapshot…", 18f,
                new Vector2(.035f, .835f), new Vector2(.79f, .885f));
            string[] tabs = { "СВОДКА", "ЦИВИЛИЗАЦИЯ", "УПРАВЛЕНИЕ", "ЗАПАСЫ", "ПЕРСОНАЛ", "ФЛОТ", "СЕКТОРА", "АУДИТ", "СОВЕТ" };
            for (int index = 0; index < tabs.Length; index++)
            {
                string selected = tabs[index];
                float left = .035f + index * .104f;
                Button button = DLWObjectWindowUi.Button(root, "ControlCenterTab_" + selected, selected,
                    () => { tab = selected; if (selected == "ЦИВИЛИЗАЦИЯ") StartCoroutine(FetchLiveStatus()); if (selected == "УПРАВЛЕНИЕ") StartCoroutine(RefreshControlAfterCommand()); if (selected == "СОВЕТ") StartCoroutine(FetchCouncilBriefings()); Render(); }, new Vector2(left, .76f), new Vector2(left + .097f, .825f));
                button.GetComponent<Image>().color = new Color(.19f, .105f, .035f, .96f);
            }
            Image host = new GameObject("ControlCenterScrollHost", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            host.transform.SetParent(root, false);
            Set(host.rectTransform, .035f, .14f, .965f, .735f);
            host.color = new Color(.018f, .04f, .07f, .95f);
            body = DLWObjectWindowUi.ScrollText(host.rectTransform, "ControlCenterBody", 21f);
            body.alignment = TextAlignmentOptions.TopLeft;
            body.enableAutoSizing = false;
            Image controls = new GameObject("FleetTargetControls", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            controls.transform.SetParent(root, false);
            fleetControls = controls.rectTransform;
            Set(fleetControls, .035f, .045f, .965f, .125f);
            controls.color = new Color(.04f, .075f, .105f, .98f);
            fleetPrevious = DLWObjectWindowUi.Button(fleetControls, "FleetPrevious", "◀",
                () => ChangeFleetSelection(-1), new Vector2(.01f, .12f), new Vector2(.09f, .88f));
            fleetMinus = DLWObjectWindowUi.Button(fleetControls, "FleetMinus", "−",
                () => SubmitFleetDelta(-1), new Vector2(.105f, .12f), new Vector2(.205f, .88f));
            fleetSelection = DLWObjectWindowUi.Label(fleetControls, "FleetSelection", "—", 17f,
                new Vector2(.22f, .08f), new Vector2(.78f, .92f));
            fleetSelection.alignment = TextAlignmentOptions.Center;
            fleetPlus = DLWObjectWindowUi.Button(fleetControls, "FleetPlus", "+",
                () => SubmitFleetDelta(1), new Vector2(.795f, .12f), new Vector2(.895f, .88f));
            fleetNext = DLWObjectWindowUi.Button(fleetControls, "FleetNext", "▶",
                () => ChangeFleetSelection(1), new Vector2(.91f, .12f), new Vector2(.99f, .88f));
            Image sectorHost = new GameObject("SectorReinforcementControls", typeof(RectTransform), typeof(Image))
                .GetComponent<Image>();
            sectorHost.transform.SetParent(root, false);
            sectorControls = sectorHost.rectTransform;
            Set(sectorControls, .035f, .045f, .965f, .125f);
            sectorHost.color = new Color(.04f, .075f, .105f, .98f);
            sectorPrevious = DLWObjectWindowUi.Button(sectorControls, "SectorPrevious", "◀",
                () => ChangeSectorSelection(-1), new Vector2(.01f, .12f), new Vector2(.09f, .88f));
            sectorSelection = DLWObjectWindowUi.Label(sectorControls, "SectorSelection", "—", 17f,
                new Vector2(.105f, .08f), new Vector2(.68f, .92f));
            sectorSelection.alignment = TextAlignmentOptions.Center;
            sectorDispatch = DLWObjectWindowUi.Button(sectorControls, "SectorDispatch", "ОТПРАВИТЬ 1 РЕЗЕРВ",
                SubmitReinforcement, new Vector2(.695f, .12f), new Vector2(.895f, .88f));
            sectorNext = DLWObjectWindowUi.Button(sectorControls, "SectorNext", "▶",
                () => ChangeSectorSelection(1), new Vector2(.91f, .12f), new Vector2(.99f, .88f));
            Image liveHost = new GameObject("LiveCivilizationControls", typeof(RectTransform), typeof(Image))
                .GetComponent<Image>();
            liveHost.transform.SetParent(root, false);
            liveControls = liveHost.rectTransform;
            Set(liveControls, .035f, .045f, .965f, .125f);
            liveHost.color = new Color(.04f, .075f, .105f, .98f);
            liveRefresh = DLWObjectWindowUi.Button(liveControls, "LiveCivilizationRefresh", "ОБНОВИТЬ LIVE-СНИМОК",
                () => StartCoroutine(FetchLiveStatus()), new Vector2(.32f, .12f), new Vector2(.68f, .88f));
            Image controlHost = new GameObject("CivilizationControlControls", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            controlHost.transform.SetParent(root, false); controlControls = controlHost.rectTransform;
            Set(controlControls, .035f, .045f, .965f, .125f); controlHost.color = new Color(.08f, .055f, .02f, .98f);
            controlFlag = DLWObjectWindowUi.Button(controlControls, "ControlPlaneFlag", "ВКЛЮЧИТЬ", ToggleControlPlane, new Vector2(.01f,.12f),new Vector2(.17f,.88f));
            controlPriority = DLWObjectWindowUi.Button(controlControls, "ControlPriority", "ПРИОРИТЕТЫ", CyclePriorities, new Vector2(.18f,.12f),new Vector2(.36f,.88f));
            controlReserveMinus = DLWObjectWindowUi.Button(controlControls, "ControlReserveMinus", "− ДНИ", () => SubmitReserveDelta(-1), new Vector2(.37f,.12f),new Vector2(.48f,.88f));
            controlReservePlus = DLWObjectWindowUi.Button(controlControls, "ControlReservePlus", "+ ДНИ", () => SubmitReserveDelta(1), new Vector2(.49f,.12f),new Vector2(.60f,.88f));
            controlReview = DLWObjectWindowUi.Button(controlControls, "ControlReviewType", "ОБЗОР", CycleReviewOrder, new Vector2(.61f,.12f),new Vector2(.78f,.88f));
            controlSubmitReview = DLWObjectWindowUi.Button(controlControls, "ControlSubmitReview", "В ОЧЕРЕДЬ", SubmitReviewOrder, new Vector2(.79f,.12f),new Vector2(.99f,.88f));
            councilRefresh = DLWObjectWindowUi.Button(root, "CouncilRefresh", "ОБНОВИТЬ ДОНЕСЕНИЯ",
                () => StartCoroutine(FetchCouncilBriefings()), new Vector2(.32f, .055f), new Vector2(.68f, .125f));
            Render();
        }

        private IEnumerator FetchCouncilBriefings()
        {
            if (councilPending != null || !isActiveAndEnabled) yield break;
            nextCouncilRefresh = Time.unscaledTime + 60f;
            string token = ProfileService.I != null ? ProfileService.I.CurrentSessionToken : "";
            if (string.IsNullOrWhiteSpace(token))
            {
                councilBriefings = null;
                councilError = "Нужна подтверждённая серверная сессия.";
                Render();
                yield break;
            }

            councilPending = UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, CouncilBriefingsPath));
            councilPending.SetRequestHeader("Authorization", "Bearer " + token);
            BackendEndpoints.ApplyClientVersionHeaders(councilPending);
            councilPending.timeout = 8;
            councilError = "Запрашиваю донесения Совета…";
            Render();
            yield return councilPending.SendWebRequest();

            bool denied = councilPending.responseCode == 401 || councilPending.responseCode == 403;
            councilBriefings = null;
            if (!BackendEndpoints.RequestFailed(councilPending) && ProfileService.I?.CurrentSessionToken == token)
            {
                try
                {
                    councilBriefings = JsonUtility.FromJson<CouncilBriefings>(councilPending.downloadHandler.text);
                    councilSessionToken = token;
                }
                catch (ArgumentException) { councilBriefings = null; }
            }
            councilPending.Dispose();
            councilPending = null;
            councilError = denied ? "Сервер отклонил доступ к донесениям." : "Сервер не вернул донесения Совета.";
            Render();
        }

        private void Update()
        {
            if (tab != "СОВЕТ" || frame == null || !frame.activeInHierarchy)
                return;
            if (councilBriefings != null && ProfileService.I?.CurrentSessionToken != councilSessionToken)
            {
                councilBriefings = null;
                councilError = "Сессия изменилась. Обновите донесения.";
                Render();
            }
            if (councilPending == null && Time.unscaledTime >= nextCouncilRefresh)
                StartCoroutine(FetchCouncilBriefings());
        }

        private IEnumerator Fetch()
        {
            if (pending != null || !isActiveAndEnabled) yield break;
            string token = ProfileService.I != null ? ProfileService.I.CurrentSessionToken : string.Empty;
            if (string.IsNullOrWhiteSpace(token)) { SetError("Нужна активная серверная сессия разработчика."); yield break; }
            UnityWebRequest request = UnityWebRequest.Get(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, StatusPath));
            pending = request;
            request.SetRequestHeader("Authorization", "Bearer " + token);
            BackendEndpoints.ApplyClientVersionHeaders(request);
            request.timeout = 8;
            yield return request.SendWebRequest();
            bool failed = BackendEndpoints.RequestFailed(request);
            string response = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;
            request.Dispose(); pending = null;
            if (!failed)
            {
                status = JsonUtility.FromJson<DLWIndustryStatus>(response);
                if (status == null || !status.success) SetError("Сервер не вернул состояние Империи.");
                else Render();
            }
            else SetError("Контрольный центр не получил серверный снимок. Локальные данные не подставляются.");
        }

        // This is deliberately a separate read model from the controllable Imperial snapshot.
        // It contains Empire, Shadows and world facts; it is never used as a client-side command source.
        private IEnumerator FetchLiveStatus()
        {
            if (livePending != null || !isActiveAndEnabled) yield break;
            string token = ProfileService.I != null ? ProfileService.I.CurrentSessionToken : string.Empty;
            if (string.IsNullOrWhiteSpace(token))
            {
                liveStatus = null;
                liveStatusError = "LIVE OFFLINE · нужна активная серверная сессия разработчика.";
                Render();
                yield break;
            }
            UnityWebRequest request = UnityWebRequest.Get(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, LiveStatusPath));
            livePending = request;
            request.SetRequestHeader("Authorization", "Bearer " + token);
            BackendEndpoints.ApplyClientVersionHeaders(request);
            request.timeout = 8;
            yield return request.SendWebRequest();
            bool failed = BackendEndpoints.RequestFailed(request);
            string response = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;
            request.Dispose();
            livePending = null;
            LiveStatusResponse received = null;
            if (!failed && !string.IsNullOrWhiteSpace(response))
                received = JsonUtility.FromJson<LiveStatusResponse>(response);
            if (received != null && received.success && received.authoritative)
            {
                liveStatus = received;
                liveStatusError = string.Empty;
            }
            else
            {
                liveStatus = null;
                liveStatusError = "LIVE DATA UNAVAILABLE · сервер не дал authoritative снимок.";
            }
            Render();
        }

        private IEnumerator FetchControlStatus()
        {
            if (controlPending != null || !isActiveAndEnabled) yield break;
            string token = ProfileService.I != null ? ProfileService.I.CurrentSessionToken : string.Empty;
            if (string.IsNullOrWhiteSpace(token)) { controlStatus = null; controlError = "CONTROL UNAVAILABLE · нужна developer-сессия."; Render(); yield break; }
            UnityWebRequest request = UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, ControlStatusPath));
            controlPending = request; request.SetRequestHeader("Authorization", "Bearer " + token); BackendEndpoints.ApplyClientVersionHeaders(request); request.timeout = 8;
            yield return request.SendWebRequest(); bool failed = BackendEndpoints.RequestFailed(request);
            string json = request.downloadHandler != null ? request.downloadHandler.text : string.Empty; request.Dispose(); controlPending = null;
            ControlStatusResponse received = !failed && !string.IsNullOrWhiteSpace(json) ? JsonUtility.FromJson<ControlStatusResponse>(json) : null;
            if (received != null && received.success && received.authoritative && received.control != null) { controlStatus = received; controlError = string.Empty; }
            else { controlStatus = null; controlError = "CONTROL UNAVAILABLE · " + (received?.error ?? "server response отсутствует"); }
            Render();
        }

        private IEnumerator FetchControlAudit()
        {
            if (controlPending != null || !isActiveAndEnabled) yield break;
            string token = ProfileService.I != null ? ProfileService.I.CurrentSessionToken : string.Empty; if (string.IsNullOrWhiteSpace(token)) yield break;
            UnityWebRequest request = UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, ControlAuditPath));
            controlPending = request; request.SetRequestHeader("Authorization", "Bearer " + token); BackendEndpoints.ApplyClientVersionHeaders(request); request.timeout = 8;
            yield return request.SendWebRequest(); bool failed = BackendEndpoints.RequestFailed(request);
            string json = request.downloadHandler != null ? request.downloadHandler.text : string.Empty; request.Dispose(); controlPending = null;
            ControlAuditResponse received = !failed && !string.IsNullOrWhiteSpace(json) ? JsonUtility.FromJson<ControlAuditResponse>(json) : null;
            if (received != null && received.success && received.authoritative) controlAudit = received;
            Render();
        }

        private void SetError(string message)
        {
            if (subtitle != null) subtitle.text = message;
            if (body != null) body.text = message;
        }

        private void Render()
        {
            if (body == null) return;
            bool councilTab = tab == "СОВЕТ";
            if (councilRefresh != null)
            {
                councilRefresh.gameObject.SetActive(councilTab);
                councilRefresh.interactable = councilPending == null;
            }
            if (councilTab)
            {
                fleetControls?.gameObject.SetActive(false);
                sectorControls?.gameObject.SetActive(false);
                liveControls?.gameObject.SetActive(false);
                controlControls?.gameObject.SetActive(false);
                subtitle.text = "СЕРВЕРНЫЕ ДОНЕСЕНИЯ СОЛАРИСА";
                body.text = RenderCouncilBriefings();
                return;
            }
            if (status == null)
            {
                if (tab == "ЦИВИЛИЗАЦИЯ")
                {
                    StringBuilder liveText = new StringBuilder(1800);
                    RenderLiveCivilization(liveText);
                    body.text = liveText.ToString();
                }
                else body.text = "Ожидание подтверждённой сервером статистики.";
                if (fleetControls != null) fleetControls.gameObject.SetActive(false);
                if (sectorControls != null) sectorControls.gameObject.SetActive(false);
                if (liveControls != null) liveControls.gameObject.SetActive(tab == "ЦИВИЛИЗАЦИЯ");
                if (controlControls != null) controlControls.gameObject.SetActive(tab == "УПРАВЛЕНИЕ");
                return;
            }
            subtitle.text = "ДОСТУП РАЗРАБОТЧИКА · ревизия " + status.revision + " · тик " + status.tickSequence +
                (string.IsNullOrWhiteSpace(feedback) ? string.Empty : " · " + feedback);
            if (fleetControls != null) fleetControls.gameObject.SetActive(tab == "ФЛОТ");
            if (liveControls != null) liveControls.gameObject.SetActive(tab == "ЦИВИЛИЗАЦИЯ");
            if (controlControls != null) controlControls.gameObject.SetActive(tab == "УПРАВЛЕНИЕ");
            StringBuilder text = new StringBuilder(2600);
            if (tab == "ЦИВИЛИЗАЦИЯ") RenderLiveCivilization(text);
            else if (tab == "УПРАВЛЕНИЕ") RenderControlPlane(text);
            else if (tab == "ЗАПАСЫ") RenderReserves(text);
            else if (tab == "ПЕРСОНАЛ") RenderPersonnel(text);
            else if (tab == "ФЛОТ") RenderFleet(text);
            else if (tab == "СЕКТОРА") RenderSectors(text);
            else if (tab == "АУДИТ") RenderOrders(text);
            else RenderSummary(text);
            body.text = text.ToString();
            RefreshFleetControls();
            RefreshSectorControls();
            RefreshControlControls();
        }

        private string RenderCouncilBriefings()
        {
            if (councilBriefings?.success != true || councilBriefings.reports == null)
                return councilError;

            var reports = councilBriefings.reports;
            var text = new StringBuilder(1200);
            text.Append("Тик мира ").Append(CouncilTime(councilBriefings.lastTickUnix)).Append("\n\n");
            text.Append("<b>РАСПОРЯЖЕНИЯ</b>\n");
            if (councilBriefings.orders == null || councilBriefings.orders.Length == 0)
                text.Append("В серверном снимке нет распоряжений.\n");
            else foreach (var order in councilBriefings.orders)
            {
                if (order == null) continue;
                text.Append(order.id).Append(" · ").Append(order.status)
                    .Append(" · ").Append(CouncilTime(order.issuedAtUnix)).Append('\n');
                if (order.issuer == "ImperialTreasurer01")
                    text.Append("Аврелия Вейр · ").Append(order.itemId).Append('\n');
                text.Append("Адресат ").Append(order.recipient).Append('\n');
                if (!string.IsNullOrEmpty(order.shipInstanceId))
                    text.Append("Корабль ").Append(order.shipInstanceId).Append('\n');
                if (!string.IsNullOrEmpty(order.execution?.missionId))
                    text.Append("Доставка ").Append(order.execution.missionId).Append('\n');
                if (!string.IsNullOrEmpty(order.execution?.blocker))
                    text.Append("Причина задержки ").Append(order.execution.blocker).Append('\n');
                if (!string.IsNullOrEmpty(order.receiptId))
                    text.Append("Подтверждение ").Append(order.receiptId).Append('\n');
            }
            text.Append('\n');
            text.Append("<b>ДОСТАВКИ</b>\n");
            if (councilBriefings.deliveries == null || councilBriefings.deliveries.Length == 0)
                text.Append("Нет записей о доставках в серверном снимке.\n");
            else foreach (var freight in councilBriefings.deliveries)
            {
                if (freight == null) continue;
                text.Append(freight.itemId).Append(" · ").Append(N(freight.amount)).Append(" ед. · сектор ")
                    .Append(freight.sourceSector).Append(" → ").Append(freight.destinationSector).Append('\n');
                text.Append(freight.id).Append(" · ").Append(freight.captainName)
                    .Append(" · ").Append(CouncilFreightStage(freight.stage)).Append('\n');
                if (!string.IsNullOrEmpty(freight.orderId))
                    text.Append("Распоряжение ").Append(freight.orderId).Append('\n');
                if (freight.stageEndsUnix > 0)
                    text.Append("Следующий этап ").Append(CouncilTime(freight.stageEndsUnix)).Append('\n');
                if (freight.estimatedDeliveryUnix > 0)
                    text.Append("Первоначальный прогноз разгрузки ").Append(CouncilTime(freight.estimatedDeliveryUnix)).Append('\n');
                if (!string.IsNullOrEmpty(freight.blocker))
                    text.Append("Причина задержки ").Append(freight.blocker).Append('\n');
                if (!string.IsNullOrEmpty(freight.unloadTxId))
                    text.Append("Разгрузка подтверждена ").Append(freight.unloadTxId).Append('\n');
                if (freight.acknowledgedAtUnix > 0)
                    text.Append("Склад подтвердил приём ").Append(CouncilTime(freight.acknowledgedAtUnix)).Append('\n');
                if (freight.elapsedSeconds > 0)
                    text.Append("От заявки до приёма ").Append(N(freight.elapsedSeconds / 60f)).Append(" мин.\n");
                if (freight.estimatedDeliveryUnix > 0 && freight.unloadedAtUnix > 0 &&
                    !string.IsNullOrEmpty(freight.unloadTxId))
                    text.Append("Разгрузка относительно прогноза ")
                        .Append(freight.deliveryVarianceSeconds.ToString("+0;-0;0")).Append(" сек.\n");
                if (!string.IsNullOrEmpty(freight.developmentTask?.id))
                {
                    text.Append("Аврелии поручен разбор опоздания ")
                        .Append(CouncilTime(freight.developmentTask.issuedAtUnix)).Append('\n');
                    var variance = freight.developmentTask.stageVarianceSeconds;
                    if (variance != null)
                        text.Append("Отклонение от плана, сек. · до погрузки ")
                            .Append(variance.beforeLoading.ToString("+0;-0;0"))
                            .Append(" · погрузка ").Append(variance.loading.ToString("+0;-0;0"))
                            .Append(" · путь с грузом ").Append(variance.loadedTransit.ToString("+0;-0;0"))
                            .Append(" · разгрузка ").Append(variance.unloading.ToString("+0;-0;0")).Append('\n');
                }
                else if (freight.developmentReviewPending)
                    text.Append("Задача Аврелии ожидает обработки игровым тиком\n");
                text.Append('\n');
            }
            text.Append("\n<b>КАДРОВЫЕ ЗАЯВКИ</b>\n");
            if (councilBriefings.personnelRequests == null || councilBriefings.personnelRequests.Length == 0)
                text.Append("В серверном снимке нет кадровых заявок.\n");
            else foreach (var request in councilBriefings.personnelRequests)
            {
                if (request == null) continue;
                string officer = request.officer switch
                {
                    "marshal" => "Кассиан Торн",
                    "treasurer" => "Аврелия Вейр",
                    "chancellor" => "Селеста Арвен",
                    _ => request.officer,
                };
                text.Append(officer).Append(" · ").Append(request.facilityId).Append('\n');
                if (request.status == "staffing_review_required")
                    text.Append("Клиника: нужна проверка доступности бригад. Пациентов ждут специалиста ")
                        .Append(request.affectedCases).Append(" · квалифицированных бригад ")
                        .Append(request.qualifiedTeams).Append('\n');
                else
                    text.Append(request.profession).Append(" · уровень от ").Append(request.minimumLevel)
                        .Append(" · ").Append(request.status).Append('\n');
                if (!string.IsNullOrEmpty(request.candidateNpcId))
                    text.Append("Кандидат ").Append(request.candidateNpcId).Append('\n');
                if (!string.IsNullOrEmpty(request.trainingSessionId))
                    text.Append("Обучение ").Append(request.trainingSessionId).Append('\n');
            }
            CouncilFacts treasury = AppendCouncilReport(text, "Аврелия Вейр · Казначей", reports.treasurer);
            if (treasury != null)
            {
                if (treasury.order != null)
                {
                    var order = treasury.order;
                    text.Append("Распоряжение ").Append(order.id).Append(" · ").Append(CouncilTime(order.issuedAtUnix))
                        .Append("\nАдресат ").Append(order.recipient == "AetherionGasChemicalComplex" ? "Аэтерион" : order.recipient)
                        .Append(" · контракт ").Append(order.contractStatus).Append('\n');
                    if (order.execution != null)
                    {
                        text.Append("Исполнение ").Append(order.execution.status).Append('\n');
                        if (!string.IsNullOrEmpty(order.execution.blocker))
                            text.Append("Причина задержки ").Append(order.execution.blocker).Append('\n');
                        if (!string.IsNullOrEmpty(order.execution.missionId))
                            text.Append("Транспортная миссия ").Append(order.execution.missionId).Append('\n');
                    }
                }
                if (treasury.reserveProjection != null)
                {
                    var reserve = treasury.reserveProjection;
                    text.Append("Кислород в резерве ").Append(N(reserve.current)).Append(" из ").Append(N(reserve.target))
                        .Append(" ед. · на борту ").Append(N(reserve.loadedInbound))
                        .Append(" ед.\nДефицит после доставки ").Append(N(reserve.remainingDeficit)).Append(" ед.\n");
                }
                else if (treasury.demand != null)
                    text.Append("Дефицит кислорода ").Append(N(treasury.demand.deficit)).Append(" ед.\n");
                foreach (var input in treasury.inputs ?? Array.Empty<CouncilInput>())
                {
                    string item = input.itemId == "purified_technical_water" ? "Очищенная вода" : input.itemId;
                    text.Append(item).Append(" на Аэтерионе ").Append(N(input.available))
                        .Append(" из ").Append(N(input.required)).Append(" ед. на партию\n");
                    if (input.inbound == null || input.inbound.Length == 0)
                        text.Append("Активных поставок нет.\n");
                    else foreach (var delivery in input.inbound)
                        text.Append("Поставка ").Append(delivery.id).Append(" · ").Append(N(delivery.amount))
                            .Append(" ед. · ").Append(delivery.status).Append('\n');
                }
                foreach (var job in treasury.production ?? Array.Empty<CouncilProduction>())
                    text.Append("Партия ").Append(job.id).Append(" · окончание ").Append(CouncilTime(job.endsAtUnix)).Append('\n');
            }
            CouncilFacts marshal = AppendCouncilReport(text, "Кассиан Торн · Верховный маршал", reports.marshal);
            if (marshal != null)
            {
                if (marshal.status == "no_recorded_reinforcement_patrol")
                    text.Append("Патрули по приказам о подкреплении не зарегистрированы.\n");
                else
                    text.Append(marshal.shipInstanceId).Append(" · сектор ").Append(marshal.sectorId)
                        .Append(" · ").Append(marshal.status).Append("\nПриказ ").Append(marshal.commandId).Append('\n');
                if (!string.IsNullOrEmpty(marshal.receiptId))
                    text.Append("Подтверждение патруля ").Append(marshal.receiptId).Append('\n');
                if (!string.IsNullOrEmpty(marshal.lossReceiptId))
                    text.Append("Подтверждение потери ").Append(marshal.lossReceiptId).Append('\n');
                if (marshal.fleetAssignments is { Length: 0 })
                    text.Append("Действующих назначений кораблей нет.\n");
                foreach (var assignment in marshal.fleetAssignments ?? Array.Empty<CouncilFleetAssignment>())
                {
                    if (assignment == null) continue;
                    text.Append(assignment.shipInstanceId).Append(" · флот ").Append(assignment.fleetId)
                        .Append(" · ").Append(assignment.duty).Append(" · база ")
                        .Append(assignment.stationLocationId).Append('\n');
                }
            }
            CouncilFacts chancellor = AppendCouncilReport(text, "Селеста Арвен · Канцлер", reports.chancellor);
            if (chancellor != null)
            {
                var growth = chancellor.populationGrowth;
                if (growth != null)
                {
                    text.Append("Архив генов · ").Append(growth.currentStage)
                        .Append(" · профессия ").Append(growth.professionId)
                        .Append(" · дефицит ").Append(growth.shortage)
                        .Append(" · мандат ").Append(growth.mandateStatus).Append('\n');
                    if (growth.stageEndsAtUnix > 0)
                        text.Append("Плановое завершение этапа ").Append(CouncilTime(growth.stageEndsAtUnix)).Append('\n');
                    var order = growth.lastSupplyOrder;
                    if (order != null && !string.IsNullOrEmpty(order.missionId))
                    {
                        text.Append("Последнее распоряжение Аврелии · ").Append(CouncilTime(order.atUnix))
                            .Append(" · ").Append(order.missionId)
                            .Append("\n").Append(order.itemId).Append(" · ").Append(N(order.amount))
                            .Append(" · ").Append(order.sourceFacilityId).Append(" → ")
                            .Append(order.destinationFacilityId).Append('\n');
                        if (!string.IsNullOrEmpty(order.stage))
                            text.Append("Стадия рейса · ").Append(CouncilFreightStage(order.stage)).Append('\n');
                        if (order.deliveryAcknowledgedAtUnix > 0)
                            text.Append("Склад подтвердил приём ").Append(CouncilTime(order.deliveryAcknowledgedAtUnix)).Append('\n');
                    }
                    if (growth.executionBlockers != null)
                        text.Append("Препятствий текущему этапу: ").Append(growth.executionBlockers.Length).Append('\n');
                    foreach (var risk in growth.planningBlockers ?? Array.Empty<DLWIndustryBlocker>())
                        if (risk != null) text.Append("Риск планирования · ").Append(risk.kind).Append('\n');
                    foreach (var program in growth.programStatuses ?? Array.Empty<CouncilGrowthProgramStatus>())
                    {
                        if (program == null) continue;
                        text.Append(string.IsNullOrEmpty(program.programId) ? program.slotId : program.programId)
                            .Append(" · ").Append(string.IsNullOrEmpty(program.jobId) ? "задание не создано" : program.status);
                        if (program.stageEndsAtUnix > 0)
                            text.Append(" · конец этапа ")
                                .Append(DateTimeOffset.FromUnixTimeSeconds(program.stageEndsAtUnix).ToLocalTime().ToString("dd.MM HH:mm"));
                        text.Append('\n');
                        foreach (var blocker in program.blockers ?? Array.Empty<CouncilGrowthProgramBlocker>())
                        {
                            if (blocker == null) continue;
                            if (blocker.kind == "growth_waiting_for_active_program")
                                text.Append("  Ожидает завершения · ")
                                    .Append(string.IsNullOrEmpty(blocker.activeProgramId) ? blocker.activeJobId : blocker.activeProgramId);
                            else
                                text.Append("  ").Append(blocker.kind);
                            text.Append('\n');
                        }
                    }
                    if (growth.supplyReview?.status == "review_required")
                    {
                        text.Append("Аврелии поручена проверка снабжения\n");
                        var supplyReview = growth.supplyReview;
                        text.Append("Свободные квалифицированные пилоты · ")
                            .Append(supplyReview.availableQualifiedPilots).Append('\n');
                        if (supplyReview.pilotCapacity != null)
                        {
                            text.Append("Кадровые заявки · ").Append(supplyReview.pilotCapacity.activeRequestCount).Append('\n');
                            var academy = supplyReview.pilotCapacity;
                            if (academy.missingTrainingSupplies != null)
                            {
                                text.Append(academy.instructorAvailable ? "Инструктор доступен" : "Инструктор недоступен")
                                    .Append('\n');
                                text.Append(string.IsNullOrEmpty(academy.readyCandidateNpcId)
                                    ? "Годного кандидата нет" : "Кандидат · " + academy.readyCandidateNpcId).Append('\n');
                                foreach (var supply in academy.missingTrainingSupplies)
                                    if (supply != null)
                                        text.Append("Академии не хватает · ").Append(supply.itemId switch
                                            {
                                                "food" => "еда",
                                                "purified_technical_water" => "очищенная вода",
                                                "compressed_oxygen" => "сжатый кислород",
                                                "hygiene_supply" => "гигиенические припасы",
                                                _ => supply.itemId
                                            })
                                            .Append(" × ").Append(N(supply.amount)).Append('\n');
                            }
                            var instructor = supplyReview.pilotCapacity.instructorAssignment;
                            if (!string.IsNullOrEmpty(instructor?.jobId))
                            {
                                text.Append("Задание инструктора · ").Append(instructor.jobId);
                                if (instructor.endsAtUnix > 0)
                                    text.Append(" · плановое окончание ")
                                        .Append(DateTimeOffset.FromUnixTimeSeconds(instructor.endsAtUnix).ToLocalTime().ToString("dd.MM HH:mm"));
                                text.Append('\n');
                            }
                            foreach (var pilot in supplyReview.pilotCapacity.assignedPilots ?? Array.Empty<CouncilAssignedPilot>())
                            {
                                if (pilot == null) continue;
                                text.Append(string.IsNullOrEmpty(pilot.name) ? pilot.npcId : pilot.name);
                                if (!string.IsNullOrEmpty(pilot.missionId)) text.Append(" · рейс ").Append(pilot.missionId);
                                if (!string.IsNullOrEmpty(pilot.vehicleId)) text.Append(" · судно ").Append(pilot.vehicleId);
                                if (!string.IsNullOrEmpty(pilot.stage)) text.Append(" · этап ").Append(pilot.stage);
                                if (pilot.stageEndsAtUnix > 0)
                                    text.Append(" · конец этапа ").Append(DateTimeOffset.FromUnixTimeSeconds(pilot.stageEndsAtUnix).ToLocalTime().ToString("dd.MM HH:mm"));
                                text.Append('\n');
                            }
                            foreach (var blocker in supplyReview.pilotCapacity.academyBlockers ?? Array.Empty<CouncilAcademyBlocker>())
                            {
                                if (blocker?.kind != "industrial_transport_pilot_capacity_limit") continue;
                                text.Append("Набор отложен · лимит пилотов ")
                                    .Append(blocker.currentPilots).Append(" из ").Append(blocker.maximumPilots).Append('\n');
                            }
                        }
                        var facility = growth.supplyReview.forecastFacilityId;
                        if (!string.IsNullOrEmpty(facility))
                            text.Append("Источник прогноза · ")
                                .Append(facility == "ImperialCentralWarehouse" ? "Имперский центральный склад" : facility)
                                .Append('\n');
                        foreach (var item in growth.supplyReview.items ?? Array.Empty<CouncilGrowthSupplyItem>())
                        {
                            if (item == null) continue;
                            text.Append(item.itemId).Append(" · доступно ")
                                .Append(N(item.availableSurplus)).Append(" из ").Append(N(item.required))
                                .Append(" · не хватает ").Append(N(Math.Max(0f, item.required - item.availableSurplus)))
                                .Append(" · защищённый резерв ").Append(N(item.protectedReserve)).Append('\n');
                            if (string.IsNullOrEmpty(item.candidateSourceFacilityId)) continue;
                            text.Append("Возможный поставщик · ").Append(item.candidateSourceFacilityId).Append('\n');
                            if (item.candidateRouteToSource?.Length > 0)
                                text.Append("Путь к поставщику · ").Append(string.Join(" → ", item.candidateRouteToSource)).Append('\n');
                            else
                                text.Append("Путь к поставщику отсутствует\n");
                            if (!string.IsNullOrEmpty(item.candidateVehicleId))
                                text.Append("Подходящий транспорт · ").Append(item.candidateVehicleId).Append('\n');
                            else if (item.transportBlocker == "receiver_vehicle_unavailable")
                                text.Append("Свободного транспорта Центрального склада нет\n");
                            else if (item.transportBlocker == "receiver_vehicle_capacity_insufficient")
                                text.Append("Вместимости доступного судна недостаточно\n");
                        }
                        foreach (var mission in growth.supplyReview.activeTransportMissions ?? Array.Empty<CouncilGrowthTransportMission>())
                        {
                            if (mission == null) continue;
                            text.Append("Рейс ").Append(mission.id).Append(" · ").Append(mission.vehicleId)
                                .Append(" · ").Append(mission.itemId).Append(" · ").Append(CouncilFreightStage(mission.stage));
                            if (mission.stageEndsUnix > 0)
                                text.Append(" · до ").Append(CouncilTime(mission.stageEndsUnix));
                            text.Append('\n');
                        }
                    }
                    foreach (var request in growth.activeSupplyRequests ?? Array.Empty<CouncilGrowthSupplyRequest>())
                    {
                        if (request == null) continue;
                        var progress = request.progress;
                        string status = progress == null ? "ожидает обработки" :
                            progress.ready ? "ресурс на складе" :
                            !string.IsNullOrEmpty(progress.blocker) ? progress.blocker :
                            progress.acted ? "планировщик начал исполнение" : "ожидает ресурс";
                        text.Append(request.itemId).Append(" · ").Append(N(request.amount))
                            .Append(" → ").Append(request.targetFacilityId).Append(" · ").Append(status).Append('\n');
                    }
                }
            }
            if (chancellor != null && chancellor.lastUpdatedAtUnix > 0)
            {
                text.Append("Сводка клиники от ").Append(CouncilTime(chancellor.lastUpdatedAtUnix))
                    .Append("\nОчередь ").Append(chancellor.queuedCount).Append(" · лечатся ").Append(chancellor.treatingCount)
                    .Append(" · ждут снабжение ").Append(chancellor.awaitingSuppliesCount)
                    .Append(" · свободно коек ").Append(chancellor.readyBeds)
                    .Append(" · открытые закупки ").Append(chancellor.openProcurementCount).Append('\n');
                foreach (var blocker in chancellor.procurementBlockers ?? Array.Empty<DLWIndustryBlocker>())
                    if (blocker != null) text.Append(blocker.itemId).Append(" · ").Append(blocker.kind).Append('\n');
            }
            return text.ToString();
        }

        private static CouncilFacts AppendCouncilReport(StringBuilder text, string name, CouncilReport report)
        {
            text.Append("\n<b>").Append(name).Append("</b>\n");
            if (report?.facts == null)
            {
                text.Append("Сервер ещё не сохранил донесение.\n");
                return null;
            }
            text.Append("Донесение от ").Append(CouncilTime(report.observedAtUnix)).Append('\n');
            return report.facts;
        }

        private static string CouncilTime(long unix) => unix > 0 && unix <= 253402300799L
            ? DateTimeOffset.FromUnixTimeSeconds(unix).ToString("yyyy-MM-dd HH:mm:ss") + " UTC" : "—";

        private static string CouncilFreightStage(string stage) => stage switch
        {
            "source_stock_reserved" => "Груз зарезервирован",
            "receiver_vehicle_to_source" => "Корабль летит за грузом",
            "loading_at_source" => "Погрузка",
            "returning_loaded" => "Груз в пути",
            "unloading_at_requester" => "Разгрузка",
            "delivery_unloaded" => "Разгружено, ожидается приём",
            "delivery_acknowledged" => "Склад принял груз",
            "transport_destroyed" => "Корабль потерян",
            "cancelled_before_source_reservation" => "Рейс отменён",
            _ => string.IsNullOrEmpty(stage) ? "Этап не указан" : stage,
        };

        private void RenderSummary(StringBuilder text)
        {
            text.Append("<b>СОСТОЯНИЕ ИМПЕРИИ СОЛАРИС</b>\nРежим запасов: ")
                .Append(status.strategicCivicReserve?.mode ?? "—").Append(" · автономность ")
                .Append(N(status.strategicCivicReserve?.autonomyDays ?? 0)).Append(" суток\nНаселение: ")
                .Append(status.strategicCivicReserve?.currentPopulation ?? 0).Append("\nЭнергия: ")
                .Append(N(status.energy?.stored ?? 0)).Append(" / ").Append(N(status.energy?.capacity ?? 0))
                .Append("\nАктивных требований: ").Append(status.demands?.Length ?? 0)
                .Append(" · производств: ").Append(status.runningProduction?.Length ?? 0)
                .Append(" · экспедиций: ").Append(status.expeditions?.Length ?? 0)
                .Append("\n\nВсе числа получены с сервера. Центр не создаёт ресурсы, корабли или гарнизоны на клиенте.");
        }

        private void RenderLiveCivilization(StringBuilder text)
        {
            text.Append("<b>ЖИВАЯ ЦИВИЛИЗАЦИЯ · AUTHORITATIVE OBSERVER</b>\n");
            if (liveStatus == null || !liveStatus.success || !liveStatus.authoritative)
            {
                text.Append(liveStatusError).Append("\n\n")
                    .Append("Ни запасы, ни NPC, ни очередь не заменяются локальными данными. ")
                    .Append("Управление флотом и переброской остаётся недоступно без отдельного подтверждённого server snapshot.");
                if (liveRefresh != null) liveRefresh.interactable = livePending == null;
                return;
            }
            if (liveRefresh != null) liveRefresh.interactable = livePending == null;
            text.Append("Время сервера: ").Append(Escape(liveStatus.serverTime)).Append("\n\n");
            string[] sections = { "physical", "production", "transport", "w-barter", "needs-health", "incidents-blockers", "population", "reinvestment" };
            for (int index = 0; index < sections.Length; index++)
            {
                AppendLiveRows(text, liveStatus.empire, "ИМПЕРИЯ СОЛАРИС", sections[index]);
                AppendLiveRows(text, liveStatus.shadows, "СОЮЗ ВЕЧНЫХ ТЕНЕЙ", sections[index]);
                AppendLiveRows(text, liveStatus.world, "МИР", sections[index]);
            }
            text.Append("<b>ГРАНИЦА УПРАВЛЕНИЯ</b>\n")
                .Append("Live-снимок остаётся физическим read model. Intent-команды доступны только во вкладке «Управление» через отдельный developer control plane; ")
                .Append("они не mint-ят ресурс, NPC, корпус и не заменяют scheduler receipts.\n");
        }

        private void RenderControlPlane(StringBuilder text)
        {
            text.Append("<b>ONLINE CONTROL PLANE · DEVELOPER ONLY</b>\n");
            if (controlStatus == null || controlStatus.control == null)
            {
                text.Append(controlError).Append("\n\nКоманды отключены: клиент не хранит fallback-control state.");
                return;
            }
            ControlState state = controlStatus.control;
            bool enabled = state.featureFlags != null && state.featureFlags.civilization_control_plane_enabled;
            text.Append("Authority: ").Append(Escape(state.authority)).Append(" · revision ").Append(state.revision)
                .Append("\nControl plane: ").Append(enabled ? "<b>ENABLED</b>" : "<b>DISABLED</b>")
                .Append("\nPriorities: ").Append(state.priorities == null ? "—" : string.Join(" → ", state.priorities))
                .Append("\nReserve target: ").Append(state.targets?.reserve_days ?? 0).Append(" days\n\n")
                .Append("Каждая кнопка создаёт только server command с уникальным idempotencyKey. После POST экран перечитывает status и immutable audit; ресурсы, NPC, грузы и тики клиент не меняет.\n\n")
                .Append("<b>IMMUTABLE AUDIT</b>\n");
            if (controlAudit?.audit == null || controlAudit.audit.Length == 0) text.Append("Записей пока нет.\n");
            else foreach (ControlAuditEntry entry in controlAudit.audit)
                text.Append("• #").Append(entry.auditId).Append(" · ").Append(entry.eventType)
                    .Append(" · ").Append(entry.commandId).Append(" · ").Append(entry.createdAtUnix).Append('\n');
        }

        private void RefreshControlControls()
        {
            if (controlControls == null) return;
            bool visible = tab == "УПРАВЛЕНИЕ"; controlControls.gameObject.SetActive(visible); if (!visible) return;
            bool idle = controlPending == null && controlStatus?.control != null;
            bool enabled = controlStatus?.control?.featureFlags != null && controlStatus.control.featureFlags.civilization_control_plane_enabled;
            if (controlFlag != null) { controlFlag.interactable = idle; SetButtonText(controlFlag, enabled ? "ВЫКЛЮЧИТЬ" : "ВКЛЮЧИТЬ"); }
            if (controlPriority != null) { controlPriority.interactable = idle && enabled; SetButtonText(controlPriority, "ПРИОРИТЕТ ↑"); }
            if (controlReserveMinus != null) controlReserveMinus.interactable = idle && enabled && (controlStatus.control.targets?.reserve_days ?? 0) > 1;
            if (controlReservePlus != null) controlReservePlus.interactable = idle && enabled && (controlStatus.control.targets?.reserve_days ?? 0) < 90;
            if (controlReview != null) { controlReview.interactable = idle && enabled; SetButtonText(controlReview, selectedReviewOrder); }
            if (controlSubmitReview != null) controlSubmitReview.interactable = idle && enabled;
        }

        private static void SetButtonText(Button button, string value)
        {
            TMP_Text label = button != null ? button.GetComponentInChildren<TMP_Text>() : null; if (label != null) label.text = value;
        }

        private static void AppendLiveRows(StringBuilder text, LiveDomain domain,
            string fallbackLabel, string sectionId)
        {
            LiveMetric[] rows = domain != null ? domain.Rows(sectionId) : null;
            if (rows == null || rows.Length == 0) return;
            string heading = domain != null && !string.IsNullOrWhiteSpace(domain.label) ? domain.label : fallbackLabel;
            text.Append("<b>").Append(Escape(heading)).Append(" · ").Append(sectionId.ToUpperInvariant()).Append("</b>\n");
            for (int index = 0; index < rows.Length; index++)
            {
                LiveMetric row = rows[index];
                if (row == null) continue;
                text.Append("• ").Append(Escape(row.label));
                if (!string.IsNullOrWhiteSpace(row.value)) text.Append(": ").Append(Escape(row.value));
                if (!string.IsNullOrWhiteSpace(row.status)) text.Append(" · ").Append(Escape(row.status));
                if (!string.IsNullOrWhiteSpace(row.progressLabel)) text.Append(" · ").Append(Escape(row.progressLabel));
                else if (row.hasProgress) text.Append(" · ").Append(row.progress.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture));
                text.Append('\n');
            }
            text.Append('\n');
        }

        private void RenderReserves(StringBuilder text)
        {
            DLWIndustryCapitalPriority priority = status.capitalPriorityPlanner;
            if (!string.IsNullOrEmpty(priority?.decisionId) && priority.allowedPrograms != null)
            {
                text.Append("<b>ПРИОРИТЕТ КАЗНЫ</b>\n")
                    .Append("Фаза: ").Append(priority.phase)
                    .Append(" · расширение флота: ")
                    .Append(priority.allowedPrograms.fleetCapital ? "разрешено" : "приостановлено")
                    .Append("\nДействие планировщика: ").Append(priority.recommendedAction).Append("\n\n");
            }
            text.Append("<b>СТРАТЕГИЧЕСКИЙ РЕЗЕРВ</b>\nРежим: ")
                .Append(status.strategicCivicReserve?.mode ?? "—").Append(" · норматив: ")
                .Append(N(status.strategicCivicReserve?.autonomyDays ?? 0)).Append(" суток\n\n");
            DLWIndustryStrategicReserveResource[] rows = status.strategicCivicReserve?.resources;
            if (rows == null || rows.Length == 0) { text.Append("Норматив ещё не рассчитан сервером.\n"); return; }
            foreach (var row in rows)
                text.Append("• ").Append(row.itemId).Append(": ").Append(N(row.amount)).Append(" / ")
                    .Append(N(row.target)).Append(" · покрытие ")
                    .Append(row.coverageDays < 0 ? "служебный минимум" : N(row.coverageDays) + " суток").Append('\n');
        }

        private void RenderPersonnel(StringBuilder text)
        {
            DLWIndustryPopulationRegistry registry = status.populationIdentityRegistry;
            DLWIndustryPopulationIdentity[] identities = status.populationIdentities;
            text.Append("<b>РЕЕСТР ПЕРСОНАЛА ИМПЕРИИ</b>\n")
                .Append("Жителей: ").Append(registry?.residentCount ?? 0)
                .Append(" · криорезерв: ").Append(registry?.cryoRecoveryCount ?? 0)
                .Append(" · целевая численность: ").Append(registry?.targetPopulation ?? 0).Append('\n');

            DLWIndustryPopulationHealthSummary health = status.populationNeedHealth?.healthSummary;
            if (health != null)
                text.Append("Здоровы: ").Append(health.healthy)
                    .Append(" · травмированы: ").Append(health.injured)
                    .Append(" · критические: ").Append(health.critical)
                    .Append(" · без сознания: ").Append(health.unconscious)
                    .Append(" · погибли: ").Append(health.deceased).Append('\n');

            DLWIndustryClinicalCare care = status.clinicalCare;
            if (care != null)
            {
                text.Append("\n<b>КЛИНИКА</b>\n");
                if (care.lastUpdatedAtUnix > 0 && care.lastUpdatedAtUnix <= 253402300799L)
                    text.Append("Обновлено: ")
                        .Append(DateTimeOffset.FromUnixTimeSeconds(care.lastUpdatedAtUnix).ToString("yyyy-MM-dd HH:mm:ss"))
                        .Append(" UTC\n");
                text.Append("Лечение: ").Append(care.treatingCount)
                    .Append(" · очередь: ").Append(care.queuedCount)
                    .Append(" · ждут снабжение: ").Append(care.awaitingSuppliesCount)
                    .Append(" · свободно коек: ").Append(care.readyBeds)
                    .Append(" · медицинский долг: ").Append(N(care.medicalDebtSol)).Append(" SOL\n");
                text.Append("Выздоровели: ").Append(care.recoveredCount)
                    .Append(" · заблокировано: ").Append(care.blockedCount)
                    .Append(" · открытые закупки: ").Append(care.openProcurementCount).Append('\n');
                foreach (var blocker in care.procurementBlockers ?? Array.Empty<DLWIndustryBlocker>())
                {
                    if (blocker == null)
                        continue;
                    text.Append("Закупки: ").Append(blocker.message ?? blocker.kind).Append('\n');
                }
            }

            text.Append("\n<b>ЛИЧНОСТИ</b>\n");
            if (identities == null || identities.Length == 0)
            {
                text.Append("Серверный реестр пока пуст. Локальные NPC не создаются.\n");
                return;
            }

            DLWIndustryPopulationIdentity[] ordered = (DLWIndustryPopulationIdentity[])identities.Clone();
            Array.Sort(ordered, (left, right) => string.Compare(
                left?.npcId ?? string.Empty, right?.npcId ?? string.Empty, StringComparison.Ordinal));
            foreach (DLWIndustryPopulationIdentity person in ordered)
            {
                if (person == null) continue;
                string displayName = string.IsNullOrWhiteSpace(person.name) ? person.npcId : person.name;
                text.Append("• ").Append(displayName);
                if (!string.Equals(displayName, person.npcId, StringComparison.Ordinal))
                    text.Append(" · ").Append(person.npcId);
                text.Append("\n  ").Append(string.IsNullOrWhiteSpace(person.residencyStatus) ? "—" : person.residencyStatus)
                    .Append(" · ").Append(string.IsNullOrWhiteSpace(person.populationDutyStatus)
                        ? "без назначения" : person.populationDutyStatus);
                if (!string.IsNullOrWhiteSpace(person.activePopulationAssignmentId))
                    text.Append(" · назначение ").Append(person.activePopulationAssignmentId);
                text.Append('\n');
            }
            text.Append("\nПерсональные HP остаются закрытыми; центр показывает только агрегат здоровья. ")
                .Append("Личности и назначения поступают из серверного реестра.");
        }

        private void RenderFleet(StringBuilder text)
        {
            text.Append("<b>ФЛОТ И ЦЕЛЕВАЯ ЧИСЛЕННОСТЬ</b>\n");
            DLWImperialControlCenterFleetTarget[] targets = status.controlCenter?.fleetTargets;
            if (targets != null) foreach (var target in targets)
            {
                text.Append("• ").Append(target.blueprintId).Append(": ").Append(target.activeCount)
                    .Append(" / цель ").Append(target.targetCount).Append(" · дефицит ")
                    .Append(target.deficit).Append('\n');
                if (target.slots == null) continue;
                foreach (var slot in target.slots)
                {
                    text.Append("  └ #").Append(slot.ordinal).Append(" · ")
                        .Append(string.IsNullOrWhiteSpace(slot.status) ? "—" : slot.status);
                    if (!string.IsNullOrWhiteSpace(slot.serial))
                        text.Append(" · ").Append(slot.serial);
                    if (!slot.desired) text.Append(" · вне целевого состава");
                    text.Append('\n');
                }
            }
            text.Append("\nКнопки изменяют цель только серверным приказом. Новый корпус требует отдельные BOM, казну, верфь, энергию, профессии, капитана и экипаж. Активный корпус физически возвращается на верфь; законсервированный — возвращается тем же экипажем через кадровый шаттл.");
        }

        private void RenderSectors(StringBuilder text)
        {
            text.Append("<b>СЕКТОРА С ИМПЕРСКИМ ПРИСУТСТВИЕМ И ОКРЕСТНОСТИ</b>\n");
            DLWImperialControlCenterSector[] sectors = status.controlCenter?.sectors;
            if (sectors == null) return;
            DLWImperialControlCenterSector selected = SelectedSector();
            foreach (var sector in sectors)
                text.Append(ReferenceEquals(sector, selected) ? "▶ сектор " : "• сектор ")
                    .Append(sector.sectorId).Append(" · ").Append(sector.relation)
                    .Append(" · угроза ").Append(sector.threatLevel).Append(" · флот ")
                    .Append(sector.activeFleetCount).Append("\n  маршруты: ")
                    .Append(sector.neighbours == null ? "—" : string.Join(", ", sector.neighbours)).Append('\n');
            text.Append("\nОдин приказ выбирает один существующий исправный резервный корабль. ")
                .Append("Сервер сам проверяет экипаж, энергию, происхождение корпуса и физический маршрут.");
        }

        private void RenderOrders(StringBuilder text)
        {
            text.Append("<b>АУДИТ ПРИКАЗОВ И SERVER QUEUES</b>\n")
                .Append("Ниже — server-authoritative следы. Повтор команды сохраняет commandId; клиент не подтверждает её сам.\n\n")
                .Append("<b>ПРИКАЗЫ ФЛОТА</b>\n");
            DLWImperialControlCenterFleetOrder[] orders = status.controlCenter?.fleetTargetOrders;
            if (orders == null || orders.Length == 0) text.Append("Приказов целевой численности пока нет.\n");
            else for (int index = orders.Length - 1; index >= 0; index--)
            {
                var order = orders[index];
                text.Append("• ").Append(order.blueprintId).Append(' ')
                    .Append(order.delta > 0 ? "+" : order.delta < 0 ? "−" : "=")
                    .Append(" · ").Append(order.status).Append(" · ")
                    .Append(order.commandId).Append('\n');
            }
            text.Append("\n<b>ФИЗИЧЕСКИЕ ПЕРЕБРОСКИ</b>\n");
            DLWImperialControlCenterReinforcementOrder[] reinforcements = status.controlCenter?.reinforcementOrders;
            if (reinforcements == null || reinforcements.Length == 0)
            {
                text.Append("Приказов на переброску пока нет.\n");
                return;
            }
            for (int index = reinforcements.Length - 1; index >= 0; index--)
            {
                var order = reinforcements[index];
                text.Append("• ").Append(order.shipInstanceId).Append(" · ")
                    .Append(order.sourceLocationId).Append("→").Append(order.destinationLocationId)
                    .Append(" · ").Append(order.status).Append("\n  маршрут: ")
                    .Append(order.path == null ? "—" : string.Join("→", order.path)).Append('\n');
            }
            text.Append("\n<b>ПАТРУЛЬНЫЕ МАНДАТЫ</b>\n");
            DLWImperialControlCenterReinforcementPatrol[] patrols = status.controlCenter?.reinforcementPatrols;
            if (patrols == null || patrols.Length == 0)
            {
                text.Append("Патрулей пока нет.\n");
                return;
            }
            for (int index = patrols.Length - 1; index >= 0; index--)
            {
                var patrol = patrols[index];
                text.Append("• ").Append(patrol.shipInstanceId).Append(" · сектор ")
                    .Append(patrol.sectorId).Append(" · ").Append(patrol.status)
                    .Append(" · угроза на старте ").Append(patrol.threatAtStart).Append('\n');
                if (!string.IsNullOrEmpty(patrol.commandId))
                    text.Append("  Приказ ").Append(patrol.commandId).Append('\n');
                if (!string.IsNullOrEmpty(patrol.receiptId))
                    text.Append("  Подтверждение патруля ").Append(patrol.receiptId).Append('\n');
                if (!string.IsNullOrEmpty(patrol.lossReceiptId))
                    text.Append("  Подтверждение потери ").Append(patrol.lossReceiptId).Append('\n');
            }
            text.Append("\n<b>ДЕФИЦИТЫ И ОЧЕРЕДИ (READ-ONLY)</b>\n");
            if (status.demands == null || status.demands.Length == 0) text.Append("Активных требований нет.\n");
            else foreach (DLWIndustryDemand demand in status.demands)
                text.Append("• ").Append(demand.id).Append(" · ").Append(demand.status)
                    .Append(" · priority ").Append(demand.priority).Append(" · deficit ")
                    .Append(N(demand.deficit)).Append('\n');
            if (status.runningProduction != null) foreach (DLWIndustryJob job in status.runningProduction)
                text.Append("• очередь ").Append(job.recipeId ?? job.itemId).Append(" · ")
                    .Append(job.status).Append(" · ETA ").Append(job.endsAtUnix).Append('\n');
            if (status.incidents != null) foreach (DLWIndustryIncident incident in status.incidents)
                text.Append("• инцидент ").Append(incident.id).Append(" · ").Append(incident.status)
                    .Append(" · сектор ").Append(incident.sectorId).Append('\n');
        }

        private DLWImperialControlCenterFleetTarget SelectedFleetTarget()
        {
            DLWImperialControlCenterFleetTarget[] targets = status?.controlCenter?.fleetTargets;
            if (targets == null || targets.Length == 0) return null;
            selectedFleetIndex = Mathf.Clamp(selectedFleetIndex, 0, targets.Length - 1);
            return targets[selectedFleetIndex];
        }

        private void ChangeFleetSelection(int direction)
        {
            DLWImperialControlCenterFleetTarget[] targets = status?.controlCenter?.fleetTargets;
            if (targets == null || targets.Length == 0 || pending != null) return;
            selectedFleetIndex = (selectedFleetIndex + direction + targets.Length) % targets.Length;
            Render();
        }

        private void RefreshFleetControls()
        {
            if (fleetControls == null) return;
            bool fleetTab = tab == "ФЛОТ";
            fleetControls.gameObject.SetActive(fleetTab);
            if (!fleetTab) return;
            DLWImperialControlCenterFleetTarget target = SelectedFleetTarget();
            bool idle = pending == null && target != null;
            if (fleetSelection != null) fleetSelection.text = target == null ? "Нет программ флота" :
                target.blueprintId + "\nактивно " + target.activeCount + " · цель " + target.targetCount +
                " · дефицит " + target.deficit;
            if (fleetPrevious != null) fleetPrevious.interactable = idle;
            if (fleetNext != null) fleetNext.interactable = idle;
            if (fleetMinus != null) fleetMinus.interactable = idle &&
                target.targetCount > target.minimumDesiredCount;
            if (fleetPlus != null) fleetPlus.interactable = idle &&
                target.targetCount < target.maximumDesiredCount;
        }

        private DLWImperialControlCenterSector SelectedSector()
        {
            DLWImperialControlCenterSector[] sectors = status?.controlCenter?.sectors;
            if (sectors == null || sectors.Length == 0) return null;
            selectedSectorIndex = Mathf.Clamp(selectedSectorIndex, 0, sectors.Length - 1);
            return sectors[selectedSectorIndex];
        }

        private void ChangeSectorSelection(int direction)
        {
            DLWImperialControlCenterSector[] sectors = status?.controlCenter?.sectors;
            if (sectors == null || sectors.Length == 0 || pending != null) return;
            selectedSectorIndex = (selectedSectorIndex + direction + sectors.Length) % sectors.Length;
            Render();
        }

        private void RefreshSectorControls()
        {
            if (sectorControls == null) return;
            bool sectorsTab = tab == "СЕКТОРА";
            sectorControls.gameObject.SetActive(sectorsTab);
            if (!sectorsTab) return;
            DLWImperialControlCenterSector sector = SelectedSector();
            bool idle = pending == null && sector != null;
            if (sectorSelection != null) sectorSelection.text = sector == null ? "Нет доступных секторов" :
                "сектор " + sector.sectorId + " · " + sector.relation +
                " · угроза " + sector.threatLevel + " · флот " + sector.activeFleetCount;
            if (sectorPrevious != null) sectorPrevious.interactable = idle;
            if (sectorNext != null) sectorNext.interactable = idle;
            if (sectorDispatch != null) sectorDispatch.interactable = idle;
        }

        private void SubmitReinforcement()
        {
            DLWImperialControlCenterSector sector = SelectedSector();
            if (sector == null || pending != null) return;
            StartCoroutine(SendReinforcement(sector.sectorId));
        }

        private IEnumerator SendReinforcement(string destinationLocationId)
        {
            if (pending != null || !isActiveAndEnabled) yield break;
            string token = ProfileService.I != null ? ProfileService.I.CurrentSessionToken : string.Empty;
            if (string.IsNullOrWhiteSpace(token)) { feedback = "нет серверной сессии"; Render(); yield break; }
            bool retry = retryReinforcementDestinationId == destinationLocationId &&
                !string.IsNullOrWhiteSpace(retryReinforcementCommandId);
            string commandId = retry ? retryReinforcementCommandId :
                "unity-control-center-reinforcement:" + Guid.NewGuid().ToString("N");
            retryReinforcementCommandId = commandId;
            retryReinforcementDestinationId = destinationLocationId;
            ReinforcementCommand payload = new ReinforcementCommand
            {
                commandId = commandId,
                destinationLocationId = destinationLocationId
            };
            byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
            UnityWebRequest request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, ReinforcementPath), "POST");
            request.uploadHandler = new UploadHandlerRaw(bytes);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + token);
            BackendEndpoints.ApplyClientVersionHeaders(request);
            request.timeout = 10;
            pending = request;
            feedback = "приказ на переброску отправляется…";
            Render();
            yield return request.SendWebRequest();
            bool failed = BackendEndpoints.RequestFailed(request);
            string response = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;
            DLWIndustryStatus received = null;
            if (!string.IsNullOrWhiteSpace(response))
                received = JsonUtility.FromJson<DLWIndustryStatus>(response);
            request.Dispose();
            pending = null;
            if (!failed && received != null && received.success)
            {
                status = received;
                retryReinforcementCommandId = retryReinforcementDestinationId = string.Empty;
                feedback = "физическая переброска подтверждена сервером";
            }
            else feedback = received != null && !string.IsNullOrWhiteSpace(received.error)
                ? received.error + " · повтор использует тот же commandId"
                : "нет подтверждения сервера · повтор использует тот же commandId";
            Render();
        }

        private void SubmitFleetDelta(int delta)
        {
            DLWImperialControlCenterFleetTarget target = SelectedFleetTarget();
            if (target == null || controlPending != null) return;
            int desired = target.targetCount + delta;
            if (desired < target.minimumDesiredCount || desired > target.maximumDesiredCount) return;
            ControlFleetTargetCommand command = new ControlFleetTargetCommand
            {
                kind = "set_target",
                idempotencyKey = "unity-control-fleet-" + Guid.NewGuid().ToString("N"),
                target = "fleet_blueprint",
                value = new ControlFleetTargetValue { blueprintId = target.blueprintId, targetCount = desired }
            };
            StartCoroutine(SendControlCommand(JsonUtility.ToJson(command), command.idempotencyKey));
        }

        private void ToggleControlPlane()
        {
            bool enabled = controlStatus?.control?.featureFlags != null && controlStatus.control.featureFlags.civilization_control_plane_enabled;
            ControlCommand command = NewControlCommand("set_feature_flag"); command.flag = "civilization_control_plane_enabled"; command.enabled = !enabled;
            StartCoroutine(SendControlCommand(command));
        }

        private void CyclePriorities()
        {
            if (controlStatus?.control == null) return;
            string[] current = controlStatus.control.priorities;
            string[] next = current != null && current.Length == PriorityIds.Length ? (string[])current.Clone() : (string[])PriorityIds.Clone();
            if (next.Length > 1) { string first = next[0]; Array.Copy(next, 1, next, 0, next.Length - 1); next[next.Length - 1] = first; }
            ControlCommand command = NewControlCommand("set_priority"); command.priorities = next; StartCoroutine(SendControlCommand(command));
        }

        private void SubmitReserveDelta(int delta)
        {
            int current = controlStatus?.control?.targets?.reserve_days ?? 0;
            int next = Mathf.Clamp(current + delta, 1, 90); if (next == current) return;
            ControlCommand command = NewControlCommand("set_target"); command.target = "reserve_days"; command.value = next; StartCoroutine(SendControlCommand(command));
        }

        private void CycleReviewOrder()
        {
            int index = Array.IndexOf(ReviewOrders, selectedReviewOrder); selectedReviewOrder = ReviewOrders[(Mathf.Max(0, index) + 1) % ReviewOrders.Length]; Render();
        }

        private void SubmitReviewOrder()
        {
            ControlCommand command = NewControlCommand("issue_order"); command.order = selectedReviewOrder; command.scope = "global"; command.note = "Imperial Control Center developer review";
            StartCoroutine(SendControlCommand(command));
        }

        private static ControlCommand NewControlCommand(string kind) => new ControlCommand
        {
            kind = kind,
            idempotencyKey = "unity-control-" + Guid.NewGuid().ToString("N")
        };

        private IEnumerator SendControlCommand(ControlCommand command)
        {
            if (command == null) yield break;
            yield return SendControlCommand(JsonUtility.ToJson(command), command.idempotencyKey);
        }

        private IEnumerator SendControlCommand(string payloadJson, string idempotencyKey)
        {
            if (controlPending != null || string.IsNullOrWhiteSpace(payloadJson) || string.IsNullOrWhiteSpace(idempotencyKey) || !isActiveAndEnabled) yield break;
            string token = ProfileService.I != null ? ProfileService.I.CurrentSessionToken : string.Empty;
            if (string.IsNullOrWhiteSpace(token)) { controlError = "CONTROL OFFLINE · нужна developer-сессия."; Render(); yield break; }
            UnityWebRequest request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, ControlCommandPath), "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(payloadJson)); request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json"); request.SetRequestHeader("Authorization", "Bearer " + token); BackendEndpoints.ApplyClientVersionHeaders(request); request.timeout = 10;
            controlPending = request; controlError = "Команда отправляется: " + idempotencyKey; Render(); yield return request.SendWebRequest();
            bool failed = BackendEndpoints.RequestFailed(request); string json = request.downloadHandler != null ? request.downloadHandler.text : string.Empty; request.Dispose(); controlPending = null;
            ControlStatusResponse received = !failed && !string.IsNullOrWhiteSpace(json) ? JsonUtility.FromJson<ControlStatusResponse>(json) : null;
            if (received != null && received.success && received.authoritative && received.control != null) { controlStatus = received; controlError = "Команда принята сервером; обновляется immutable audit."; }
            else controlError = "Команда не подтверждена · " + (received?.error ?? "network/server error") + " · key " + idempotencyKey;
            StartCoroutine(RefreshControlAfterCommand()); Render();
        }

        private IEnumerator RefreshControlAfterCommand()
        {
            yield return FetchControlStatus();
            yield return FetchControlAudit();
        }

        private static string N(float value) => value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        private static string Escape(string value) => string.IsNullOrEmpty(value) ? string.Empty :
            value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
        private static void Set(RectTransform rect, float x0, float y0, float x1, float y1)
        { rect.anchorMin = new Vector2(x0, y0); rect.anchorMax = new Vector2(x1, y1); rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private void OnDestroy()
        {
            if (pending != null) { pending.Abort(); pending.Dispose(); }
            if (livePending != null) { livePending.Abort(); livePending.Dispose(); }
            if (councilPending != null) { councilPending.Abort(); councilPending.Dispose(); }
        }
    }
}
