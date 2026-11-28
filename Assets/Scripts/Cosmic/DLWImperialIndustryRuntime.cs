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
    // Read-only presentation of the authoritative Imperial industry pilot.
    // Deliberately owns neither a timer, inventory nor a production command.
    [Serializable] internal sealed class DLWIndustryStatus
    {
        public bool success, enabled;
        public string error;
        public long revision, tickSequence, lastTickUnix, catchupRemainingTicks;
        public DLWIndustryProgression progression;
        public DLWIndustryRestoration restoration;
        public DLWIndustryEnergy energy;
        public DLWIndustryInventoryRow[] inventoryRows;
        public DLWIndustryStrategicReserve strategicCivicReserve;
        public DLWImperialControlCenterStatus controlCenter;
        public DLWIndustryDemand[] demands;
        public DLWIndustryContract[] contracts;
        public DLWIndustryJob[] runningExtractions, runningProduction;
        public DLWIndustryShipment[] shipments;
        public DLWIndustryExpedition[] expeditions;
        public DLWIndustryIncident[] incidents;
        public DLWIndustryRouteSecurity[] routeSecurity;
        public DLWIndustryInterComplexLogistics interComplexLogistics;
        public DLWIndustryBrokeredProcurement brokeredProcurement;
        public DLWIndustryWorker[] workers;
        public DLWIndustryPopulation[] populationCohorts;
        public DLWIndustryPopulationIdentity[] populationIdentities;
        public DLWIndustryPopulationRegistry populationIdentityRegistry;
        public DLWIndustryPopulationAssignment[] populationAssignments;
        public DLWIndustryPopulationNeedHealth populationNeedHealth;
        public DLWIndustryClinicalCare clinicalCare;
        public DLWIndustryCapitalPriority capitalPriorityPlanner;
        public DLWIndustryPopulationGrowth populationGrowth;
        public DLWIndustryBlocker[] blockers;
        public DLWIndustryProject[] constructionProjects;
        public DLWIndustryAssignment[] equipmentAssignments, shipAssignments;
        public DLWIndustryFleetCommissioning[] fleetCommissioning;
        public DLWIndustryFleetGoal[] fleetGoalRuntime;
        public DLWIndustryFleetPersonnel[] fleetPersonnel;
        public DLWIndustryStationing[] shipStationingProgress;
        public DLWIndustryHighTechnology highTechnology;
        public DLWIndustryCommerce commerce;
        public DLWIndustryArkReadiness arkReadiness;
    }
    [Serializable] internal sealed class DLWIndustryProgression { public string currentTier; public long sustainedReserveTicks; }
    [Serializable] internal sealed class DLWIndustryRestoration { public string phase, blocker; public float infrastructureCondition; public long survivalStableTicks; }
    [Serializable] internal sealed class DLWIndustryEnergy { public string providerId, sectorId; public float stored, capacity, generated, consumed; public bool shortage; }
    [Serializable] internal sealed class DLWIndustryInventoryRow { public string itemId; public float amount, target, deficit; }
    [Serializable] internal sealed class DLWIndustryStrategicReserve { public string authority, mode; public float autonomyDays; public int currentPopulation; public long evaluatedAtUnix; public DLWIndustryStrategicReserveResource[] resources; }
    [Serializable] internal sealed class DLWIndustryStrategicReserveResource { public string itemId; public float amount, target, coverageDays; }
    [Serializable] internal sealed class DLWImperialControlCenterStatus { public string authority, locationId, accessPolicy; public DLWIndustryInventoryRow[] inventoryRows; public DLWImperialControlCenterSector[] sectors; public DLWImperialControlCenterFleetTarget[] fleetTargets; public DLWImperialControlCenterFleetOrder[] fleetTargetOrders; public DLWImperialControlCenterReinforcementOrder[] reinforcementOrders; public DLWImperialControlCenterReinforcementPatrol[] reinforcementPatrols; }
    [Serializable] internal sealed class DLWImperialControlCenterSector { public string sectorId, relation; public int threatLevel, activeFleetCount; public string[] neighbours; }
    [Serializable] internal sealed class DLWImperialControlCenterFleetTarget { public string blueprintId; public int targetCount, activeCount, deficit, desiredCount, minimumDesiredCount, maximumDesiredCount; public DLWImperialControlCenterFleetSlot[] slots; }
    [Serializable] internal sealed class DLWImperialControlCenterFleetSlot { public string slotId, status, projectId, shipInstanceId, serial, replacesShipInstanceId; public int ordinal, generation; public bool desired; }
    [Serializable] internal sealed class DLWImperialControlCenterFleetOrder { public string commandId, blueprintId, status, slotId, shipInstanceId, receiptId; public int delta; public long requestedAtUnix, startedAtUnix, completedAtUnix; }
    [Serializable] internal sealed class DLWImperialControlCenterReinforcementOrder { public string commandId, shipInstanceId, blueprintId, sourceLocationId, destinationLocationId, status, receiptId; public string[] path; public long requestedAtUnix, nextHopAtUnix, estimatedArrivalUnix, arrivedAtUnix; public bool teleportAllowed, freeSpawnAllowed; }
    [Serializable] internal sealed class DLWImperialControlCenterReinforcementPatrol { public string patrolId, commandId, shipInstanceId, blueprintId, sectorId, status, receiptId, lossReceiptId; public string[] routeSecuritySourceIds; public int threatAtStart; public long startedAtUnix, endsAtUnix, completedAtUnix, failedAtUnix; public bool teleportAllowed, freeSpawnAllowed; }
    [Serializable] internal sealed class DLWIndustryDemand { public string id, kind, itemId, blueprintId, status; public float current, target, deficit; public int priority; }
    [Serializable] internal sealed class DLWIndustryContract { public string id, demandId, kind, status, requesterAgencyId; public int priority; public long createdAtUnix; }
    [Serializable] internal sealed class DLWIndustryJob { public string id, recipeId, facilityId, itemId, status; public long startsAtUnix, endsAtUnix; public float amount; }
    [Serializable] internal sealed class DLWIndustryShipment { public string id, status, purpose; public long startsAtUnix, endsAtUnix; }
    [Serializable] internal sealed class DLWIndustryExpedition { public string id, itemId, sourceId, sectorId, shipId, phase, status; public long startsAtUnix, phaseEndsAtUnix; public float amount; }
    [Serializable] internal sealed class DLWIndustryIncident { public string id, expeditionId, sourceId, sectorId, status; public long telemetryLostAtUnix, investigationDispatchUnix, investigationEndsUnix, confirmedAtUnix; }
    [Serializable] internal sealed class DLWIndustryRouteSecurity { public string sourceId, policy, lastHostileSectorId; public int threatLevel, confirmedLosses; public long escortRequiredUntilUnix; }
    [Serializable] internal sealed class DLWIndustryInterComplexLogistics
    {
        public DLWIndustryFacilityStorage[] facilities;
        public DLWIndustryTransportVehicle[] vehicles;
        public DLWIndustryTransportMission[] missions;
        public DLWIndustryWreckManifest[] wreckManifests;
    }
    [Serializable] internal sealed class DLWIndustryFacilityStorage { public string id, locationId, kind, inventoryId, status; public float capacity, usedCapacity, availableCapacity; }
    [Serializable] internal sealed class DLWIndustryTransportVehicle { public string id, ownerFacilityId, homeLocationId, locationId, status, missionId; public float cargoCapacity; }
    [Serializable] internal sealed class DLWIndustryTransportMission { public string id, requesterFacilityId, sourceFacilityId, destinationFacilityId, itemId, status, stage, blockedReason, vehicleId; public float amount; public long requestedAtUnix, stageStartedUnix, stageEndsUnix, retryAtUnix; }
    [Serializable] internal sealed class DLWIndustryWreckManifest { public string id, missionId, locationId, status; public bool recoverable; public long destroyedAtUnix; }
    [Serializable] internal sealed class DLWIndustryBrokeredProcurement { public long revision; public DLWIndustryBrokeredOrder[] orders; }
    [Serializable] internal sealed class DLWIndustryBrokeredOrder
    {
        public string orderId, resourceId, status, buyerFactionId, sellerFactionId,
            monopolyOwnerId, sourceStationId, deliveryStationId, importDockFacilityId,
            receiverFacilityId;
        public float requestedAmount;
    }
    [Serializable] internal sealed class DLWIndustryWorker { public string id, duty, assignedJobId; public float health; public long busyUntilUnix; }
    [Serializable] internal sealed class DLWIndustryPopulation { public string id, settlementId; public int population; public float health, productivity; }
    [Serializable] internal sealed class DLWIndustryPopulationIdentity
    {
        public string npcId, name, origin, cohortId, residencyStatus, populationDutyStatus,
            activePopulationAssignmentId;
        public bool persistentNpc;
    }
    [Serializable] internal sealed class DLWIndustryPopulationRegistry { public string authority; public int residentCount, cryoRecoveryCount, targetPopulation; }
    [Serializable] internal sealed class DLWIndustryPopulationAssignment { public string assignmentId, goalId, shipInstanceId, status, rosterHash; public int generation; public string[] npcIds; }
    [Serializable] internal sealed class DLWIndustryPopulationNeedHealth { public string authority, lastAssessmentId; public int pendingAssessmentCount, processedCount; public long lastProcessedAtUnix; public DLWIndustryPopulationHealthSummary healthSummary; public DLWIndustryNeedAssessment[] recentAssessments; }
    [Serializable] internal sealed class DLWIndustryPopulationHealthSummary { public int healthy, injured, critical, unconscious, deceased, unknown; }
    [Serializable] internal sealed class DLWIndustryNeedAssessment { public string assessmentId, status; public long tickSequence, occurredAtUnix; public int affectedResidentCount, healthDamageApplied, healthEventCount; public DLWIndustryNeedShortage[] shortages; }
    [Serializable] internal sealed class DLWIndustryNeedShortage { public string itemId; public float required, consumed, deficit; }
    [Serializable] internal sealed class DLWIndustryCapitalPriority
    {
        public string phase, recommendedAction, decisionId;
        public DLWIndustryCapitalPrograms allowedPrograms;
    }
    [Serializable] internal sealed class DLWIndustryCapitalPrograms
    {
        public bool fleetCapital;
    }
    [Serializable] internal sealed class DLWIndustryClinicalCare
    {
        public string authority, hospitalEntityId, ambulanceEntityId, treatmentFacilityId;
        public int treatmentBeds, occupiedBeds, readyBeds, activeCount, queuedCount,
            awaitingSuppliesCount, treatingCount, recoveredCount, blockedCount, openProcurementCount;
        public float treasuryBalanceSol, medicalDebtSol, totalProcurementSpentSol, totalDebtRepaidSol;
        public string procurementPolicyVersion, treasuryFactionId;
        public DLWIndustryClinicalInventory[] inventory;
        public DLWIndustryBlocker[] procurementBlockers;
        public long lastUpdatedAtUnix;
    }
    [Serializable] internal sealed class DLWIndustryClinicalInventory
    { public string itemId; public float amount, minimumStock, targetStock; public int currentUnitPriceSol; }
    [Serializable] internal sealed class DLWIndustryPopulationGrowth
    {
        public string authority, facilityId, facilityLocationId, currentStage, targetRoleId, professionId;
        public int totalSlots, dormantSlots, activeSlots, activeJobs, requiredStaff, qualifiedStaff, shortage;
        public long stageEndsAtUnix, lastUpdatedAtUnix;
        public DLWIndustryBlocker[] blockers;
    }
    [Serializable] internal sealed class DLWIndustryBlocker { public string kind, itemId, shipId, status, message; }
    [Serializable] internal sealed class DLWIndustryProject { public string id, blueprintId, status, shipInstanceId; }
    [Serializable] internal sealed class DLWIndustryAssignment { public string npcId, shipInstanceId, itemId, blueprintId, duty, status, stationLocationId; public long assignedAtUnix; }
    [Serializable] internal sealed class DLWIndustryFleetCommissioning { public string shipInstanceId, blueprintId, projectId, status, stage, dockedAtLocationId; public int generation; public long startsAtUnix; }
    [Serializable] internal sealed class DLWIndustryFleetGoal { public string goalId, blueprintId, activeProjectId, activeShipInstanceId, activeSerial, activeNpcCommanderId, status; public int generation; }
    [Serializable] internal sealed class DLWIndustryFleetPersonnel { public string npcId, assignedShipInstanceId, cohortId, dutyStatus, dutyRole; }
    [Serializable] internal sealed class DLWIndustryStationing { public string shipInstanceId, blueprintId, status, sourceLocationId, destinationLocationId; public long startsAtUnix, endsAtUnix; }
    [Serializable] internal sealed class DLWIndustryHighTechnology { public DLWIndustryResearchProject[] researchProjectList; public DLWIndustryTrainingSession[] trainingSessionList; public DLWIndustryResearchEvidence[] tierEvidenceList; }
    [Serializable] internal sealed class DLWIndustryResearchProject { public string id, tier, goalId, status, receiptId; public long startsAtUnix, endsAtUnix, completedAtUnix; }
    [Serializable] internal sealed class DLWIndustryTrainingSession { public string id, goalId, workerId, skillId, status; public long startsAtUnix, endsAtUnix, completedAtUnix; }
    [Serializable] internal sealed class DLWIndustryResearchEvidence { public string receiptId, kind, tier, authority; public long completedAtUnix; }
    [Serializable] internal sealed class DLWIndustryCommerce { public string factionAccountId; public long authoritativeBalanceSol, lastBalanceSyncUnix; public DLWIndustryCapitalReservation[] capitalReservationList; }
    [Serializable] internal sealed class DLWIndustryCapitalReservation { public string reservationId, blueprintId, productionOrderId, status, receiptId; public long amountSol, reservedAtUnix; public int generation; }
    [Serializable] internal sealed class DLWIndustryArkReadiness { public bool ready; public string[] blockers; }

    internal sealed class DLWImperialIndustryRuntime : MonoBehaviour
    {
        private const string StatusPath = "/dynasty/world/industry/civilization/status";
        private const string StorageScene = "DLW_ImperialStorage";
        private const string SolarScene = "DLW_SolarCrown";
        private const string BureauId = "ImperialIndustrialCoordinationBureau";
        private const string CrownId = "SolarCrownEnergyArray37";
        private RectTransform safeArea, station, capsule;
        private GameObject frame;
        private TMP_Text body, subtitle;
        private string tab = "СВОДКА";
        private DLWIndustryStatus status;
        private UnityWebRequest pending;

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
            if ((scene.name != StorageScene && scene.name != SolarScene) ||
                FindAnyObjectByType<DLWImperialIndustryRuntime>(FindObjectsInactive.Include) != null)
                return;
            new GameObject("DLWImperialIndustryRuntime").AddComponent<DLWImperialIndustryRuntime>();
        }

        private IEnumerator Start()
        {
            for (int i = 0; i < 180; i++)
            {
                RectTransform[] all = Resources.FindObjectsOfTypeAll<RectTransform>();
                foreach (RectTransform rect in all)
                {
                    if (rect == null || rect.gameObject.scene != gameObject.scene) continue;
                    if (rect.name == "SafeArea") safeArea = rect;
                }
                if (safeArea != null) break;
                yield return null;
            }
            if (safeArea == null) yield break;
            BuildStation();
            DLWObjectActionRuntime.CreateWorldAction(safeArea, () => station, Title(), Open,
                Available, Description(), "industry");
            DLWObjectActionRuntime.CreateRestoreAction(safeArea, () => station, Title(), Restore,
                () => frame != null && !frame.activeSelf && Available(), Description());
        }

        private void BuildStation()
        {
            RectTransform world = null;
            foreach (RectTransform rect in Resources.FindObjectsOfTypeAll<RectTransform>())
                if (rect != null && rect.gameObject.scene == gameObject.scene && rect.name == "WorldObjects") { world = rect; break; }
            if (world == null) return;
            bool solar = gameObject.scene.name == SolarScene;
            station = new GameObject(solar ? CrownId : BureauId, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            station.SetParent(world, false);
            station.anchorMin = station.anchorMax = station.pivot = new Vector2(.5f, .5f);
            station.anchoredPosition = solar ? new Vector2(0f, 1500f) : new Vector2(-3200f, -1550f);
            station.sizeDelta = solar ? new Vector2(1550f, 1080f) : new Vector2(1180f, 900f);
            Image image = station.GetComponent<Image>();
            image.sprite = global::DownloadedResources.Load<Sprite>(solar
                ? "DynastyLegacy/dlw_solar_crown_energy_array_37_v21"
                : "DynastyLegacy/dlw_imperial_chancellery_station_v1");
            image.preserveAspect = true;
            image.color = image.sprite == null ? (solar ? new Color(.82f,.55f,.10f,.9f) : new Color(.07f,.38f,.46f,.9f)) : Color.white;
            station.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero,
                solar ? new Vector2(470f, 310f) : new Vector2(350f, 260f));
            capsule = world.GetComponentInChildren<DLWPlayerCapsuleController>(true)?.transform as RectTransform;
        }

        private string Title() => gameObject.scene.name == SolarScene ? "СОЛНЕЧНЫЙ ВЕНЕЦ · ЭНЕРГИЯ" : "ИМПЕРСКОЕ БЮРО ПРОМЫШЛЕННОСТИ";
        private string Description() => gameObject.scene.name == SolarScene
            ? "Серверный энергопровайдер Solar Crown; мощность распределяет планировщик Империи."
            : "Серверный обзор нужд, контрактов, производств, перевозок и флота Империи Соларис.";
        private bool Available()
        {
            if (station == null || (frame != null && frame.activeSelf)) return false;
            if (capsule == null) capsule = FindAnyObjectByType<DLWPlayerCapsuleController>(FindObjectsInactive.Include)?.transform as RectTransform;
            return capsule != null && Vector2.Distance(capsule.anchoredPosition, station.anchoredPosition) <= 1200f;
        }

        private void Open()
        {
            if (frame == null) BuildWindow();
            frame.SetActive(true);
            frame.transform.SetAsLastSibling();
            StartCoroutine(Fetch());
        }
        private void Restore() { if (frame != null) frame.SetActive(true); }
        private void Close() { if (frame != null) frame.SetActive(false); }
        private void Minimize() { if (frame != null) frame.SetActive(false); }

        private void BuildWindow()
        {
            RectTransform root = DLWObjectWindowUi.Frame(safeArea, "ImperialIndustryWindow", "ИМПЕРСКАЯ ПРОМЫШЛЕННОСТЬ", Close, Minimize);
            frame = root.gameObject;
            subtitle = DLWObjectWindowUi.Label(root, "Authority", "Загрузка server-authoritative snapshot…", 18f,
                new Vector2(.035f,.835f), new Vector2(.79f,.885f));
            string[] tabs = { "СВОДКА", "НУЖДЫ", "РАБОТЫ", "ЛОГИСТИКА", "ФЛОТ", "КОВЧЕГ" };
            for (int i = 0; i < tabs.Length; i++)
            {
                string current = tabs[i]; float left = .035f + i * .155f;
                Button button = DLWObjectWindowUi.Button(root, "IndustryTab_" + current, current, () => { tab = current; Render(); },
                    new Vector2(left,.76f), new Vector2(left+.145f,.825f));
                button.GetComponent<Image>().color = new Color(.055f,.19f,.24f,.95f);
            }
            Image host = new GameObject("IndustryScrollHost", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            host.transform.SetParent(root, false);
            Set(host.rectTransform, .035f,.045f,.965f,.735f);
            host.color = new Color(.018f,.06f,.08f,.94f);
            body = DLWObjectWindowUi.ScrollText(host.rectTransform, "IndustryBody", 21f);
            body.alignment = TextAlignmentOptions.TopLeft;
            body.enableAutoSizing = false;
            Render();
        }

        private IEnumerator Fetch()
        {
            if (pending != null || !isActiveAndEnabled) yield break;
            string token = ProfileService.I != null ? ProfileService.I.CurrentSessionToken : string.Empty;
            if (string.IsNullOrWhiteSpace(token)) { SetError("Нужна активная серверная сессия."); yield break; }
            pending = UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, StatusPath));
            pending.SetRequestHeader("Authorization", "Bearer " + token);
            BackendEndpoints.ApplyClientVersionHeaders(pending);
            pending.timeout = 8;
            yield return pending.SendWebRequest();
            if (pending != null && !BackendEndpoints.RequestFailed(pending))
            {
                status = JsonUtility.FromJson<DLWIndustryStatus>(pending.downloadHandler.text);
                if (status == null || !status.success) SetError("Сервер не вернул статус промышленной цивилизации.");
                else Render();
            }
            else SetError("Состояние промышленности временно недоступно. Локальный результат не подставляется.");
            pending.Dispose(); pending = null;
        }

        private void SetError(string value) { if (subtitle != null) subtitle.text = value; if (body != null) body.text = value; }
        private void Render()
        {
            if (body == null) return;
            if (status == null) { body.text = "Ожидание серверного снимка. Этот экран не запускает, не ускоряет и не создаёт производство на клиенте."; return; }
            subtitle.text = (status.enabled ? "АКТИВНА · " : "ПИЛОТ ВЫКЛЮЧЕН · ") + "ревизия " + status.revision +
                " · последний серверный тик: " + Time(status.lastTickUnix) +
                (status.catchupRemainingTicks > 0 ? " · offline catch-up осталось: " + status.catchupRemainingTicks : "");
            StringBuilder text = new StringBuilder(2200);
            if (tab == "СВОДКА") Summary(text);
            else if (tab == "НУЖДЫ") Needs(text);
            else if (tab == "РАБОТЫ") Work(text);
            else if (tab == "ЛОГИСТИКА") Logistics(text);
            else if (tab == "ФЛОТ") Fleet(text);
            else Ark(text);
            body.text = text.ToString();
        }

        private void Summary(StringBuilder t)
        {
            t.Append("<b>ВОССТАНОВЛЕНИЕ ИМПЕРИИ</b>\nФаза: ").Append(status.restoration?.phase ?? "—")
                .Append("\nИнфраструктура: ").Append(Pct(status.restoration?.infrastructureCondition ?? 0))
                .Append("\nБлокировка: ").Append(status.restoration?.blocker ?? "нет")
                .Append("\nТехнологический уровень: ").Append(status.progression?.currentTier ?? "—")
                .Append("\n\n<b>ЭНЕРГИЯ · СЕКТОР 37</b>\n").Append(status.energy?.providerId ?? "solar_crown_sector_37")
                .Append("\nРезерв: ").Append(N(status.energy?.stored ?? 0)).Append(" / ").Append(N(status.energy?.capacity ?? 0))
                .Append(" · аварийный дефицит: ").Append(status.energy != null && status.energy.shortage ? "ДА" : "нет")
                .Append("\n\n<b>НАСЕЛЕНИЕ И КЛЮЧЕВЫЕ СПЕЦИАЛИСТЫ</b>\n");
            if (status.populationCohorts != null) foreach (var p in status.populationCohorts) t.Append(p.settlementId).Append(": ").Append(p.population).Append(" жителей · здоровье ").Append(Pct(p.health)).Append(" · продуктивность ").Append(Pct(p.productivity)).Append('\n');
            if (status.populationIdentityRegistry != null) t.Append("Реестр личностей: ")
                .Append(status.populationIdentityRegistry.residentCount).Append(" жителей / ")
                .Append(status.populationIdentityRegistry.targetPopulation).Append(" всего · криорезерв ")
                .Append(status.populationIdentityRegistry.cryoRecoveryCount).Append('\n');
            if (status.populationNeedHealth?.healthSummary != null)
                t.Append("Сводка здоровья: здоровы ").Append(status.populationNeedHealth.healthSummary.healthy)
                    .Append(" · травмированы ").Append(status.populationNeedHealth.healthSummary.injured)
                    .Append(" · критическое состояние ").Append(status.populationNeedHealth.healthSummary.critical)
                    .Append(" · без сознания ").Append(status.populationNeedHealth.healthSummary.unconscious).Append('\n');
            if (status.workers != null) foreach (var w in status.workers) t.Append("• ").Append(w.id).Append(" — ").Append(w.duty ?? "ожидает")
                .Append(" · HP ").Append(Pct(w.health)).Append(Timed(" до", w.busyUntilUnix)).Append('\n');
            Blockers(t);
        }
        private void Needs(StringBuilder t)
        {
            t.Append("<b>СПРОС И КОНТРАКТЫ</b>\n");
            if (status.demands != null) foreach (var d in status.demands) t.Append("• ").Append(d.id).Append(" [").Append(d.status).Append("]\n  ")
                .Append(d.itemId ?? d.blueprintId).Append(": ").Append(N(d.current)).Append(" / ").Append(N(d.target)).Append("; дефицит ").Append(N(d.deficit)).Append("; приоритет ").Append(d.priority).Append('\n');
            t.Append("\n<b>АКТИВНЫЕ КОНТРАКТЫ</b>\n");
            if (status.contracts != null) foreach (var c in status.contracts) t.Append("• ").Append(c.kind).Append(" · ").Append(c.demandId).Append(" · ").Append(c.status).Append("\n  ").Append(c.requesterAgencyId).Append(" · создан ").Append(Time(c.createdAtUnix)).Append('\n');
            t.Append("\n<b>ВЛИЯНИЕ ДЕФИЦИТА НА NPC</b>\n");
            if (status.populationNeedHealth == null) t.Append("Персональный контур здоровья ещё не синхронизирован.\n");
            else
            {
                t.Append("Обработано оценок: ").Append(status.populationNeedHealth.processedCount)
                    .Append(" · ожидают: ").Append(status.populationNeedHealth.pendingAssessmentCount)
                    .Append(" · последняя обработка: ").Append(Time(status.populationNeedHealth.lastProcessedAtUnix)).Append('\n');
                DLWIndustryNeedAssessment[] recent = status.populationNeedHealth.recentAssessments;
                if (recent != null) for (int index = Math.Max(0, recent.Length - 5); index < recent.Length; index++)
                {
                    DLWIndustryNeedAssessment assessment = recent[index];
                    t.Append("• тик ").Append(assessment.tickSequence).Append(" · ").Append(assessment.status)
                        .Append(" · затронуто ").Append(assessment.affectedResidentCount)
                        .Append(" · потеря HP ").Append(assessment.healthDamageApplied).Append('\n');
                    if (assessment.shortages != null) foreach (var shortage in assessment.shortages)
                        t.Append("  ").Append(shortage.itemId).Append(": дефицит ").Append(N(shortage.deficit))
                            .Append(" из ").Append(N(shortage.required)).Append('\n');
                }
            }
            t.Append("\n<b>КЛИНИЧЕСКОЕ ЛЕЧЕНИЕ ЖИТЕЛЕЙ</b>\n");
            if (status.clinicalCare == null) t.Append("Клинический контур ещё не синхронизирован.\n");
            else t.Append("Койки: ").Append(status.clinicalCare.occupiedBeds).Append(" / ")
                .Append(status.clinicalCare.treatmentBeds).Append(" · свободно ")
                .Append(status.clinicalCare.readyBeds).Append('\n')
                .Append("В пути: ").Append(status.clinicalCare.queuedCount)
                .Append(" · ждут снабжение: ").Append(status.clinicalCare.awaitingSuppliesCount)
                .Append(" · лечатся: ").Append(status.clinicalCare.treatingCount)
                .Append(" · выписано: ").Append(status.clinicalCare.recoveredCount)
                .Append(" · блокировано: ").Append(status.clinicalCare.blockedCount).Append('\n')
                .Append("Транспорт: ").Append(status.clinicalCare.ambulanceEntityId)
                .Append(" · лазарет: ").Append(status.clinicalCare.hospitalEntityId)
                .Append(" · обновлено: ").Append(Time(status.clinicalCare.lastUpdatedAtUnix)).Append('\n')
                .Append("Казна: ").Append(N(status.clinicalCare.treasuryBalanceSol)).Append(" SOL")
                .Append(" · медицинский долг: ").Append(N(status.clinicalCare.medicalDebtSol)).Append(" SOL")
                .Append(" · оплачено всего: ").Append(N(status.clinicalCare.totalProcurementSpentSol)).Append(" SOL")
                .Append(" · погашено долга: ").Append(N(status.clinicalCare.totalDebtRepaidSol)).Append(" SOL")
                .Append(" · закупок в пути: ").Append(status.clinicalCare.openProcurementCount).Append('\n');
            if (status.clinicalCare?.inventory != null) foreach (var item in status.clinicalCare.inventory)
                t.Append("• ").Append(item.itemId).Append(": ").Append(N(item.amount))
                    .Append(" · минимум ").Append(N(item.minimumStock)).Append(" · цель ")
                    .Append(N(item.targetStock)).Append(" · рынок ").Append(item.currentUnitPriceSol)
                    .Append(" SOL/ед.\n");
            t.Append("\n<b>ГЕНЕТИЧЕСКОЕ ПОПОЛНЕНИЕ НАСЕЛЕНИЯ</b>\n");
            if (status.populationGrowth == null) t.Append("Контур биокамеры ещё не синхронизирован.\n");
            else t.Append("Слоты: ").Append(status.populationGrowth.activeSlots).Append(" активен · ")
                .Append(status.populationGrowth.dormantSlots).Append(" спит · jobs ")
                .Append(status.populationGrowth.activeJobs).Append('\n')
                .Append("Этап: ").Append(status.populationGrowth.currentStage)
                .Append(Timed(" · завершение", status.populationGrowth.stageEndsAtUnix)).Append('\n')
                .Append("Кадровый дефицит ").Append(status.populationGrowth.professionId).Append(": ")
                .Append(status.populationGrowth.qualifiedStaff).Append(" / ")
                .Append(status.populationGrowth.requiredStaff).Append(" · не хватает ")
                .Append(status.populationGrowth.shortage).Append('\n')
                .Append("Биокамера: ").Append(status.populationGrowth.facilityId)
                .Append(" · сектор ").Append(status.populationGrowth.facilityLocationId).Append('\n');
            Blockers(t);
        }
        private void Work(StringBuilder t)
        {
            t.Append("<b>ДОБЫЧА И ПРОИЗВОДСТВО</b>\n");
            Jobs(t, status.runningExtractions, "Добыча"); Jobs(t, status.runningProduction, "Линии");
            if (status.expeditions != null) { t.Append("\n<b>ЭКСПЕДИЦИИ</b>\n"); foreach (var e in status.expeditions) t.Append("• ").Append(e.itemId).Append(" · ").Append(e.phase).Append(" · ").Append(e.status).Append("\n  ").Append(e.sourceId).Append(" / сектор ").Append(e.sectorId).Append(Timed(" · ETA", e.phaseEndsAtUnix)).Append('\n'); }
            t.Append("\nВремя берётся только из server startsAtUnix/endsAtUnix. Клиент не ускоряет этапы и не выдаёт выход.");
        }
        private void Logistics(StringBuilder t)
        {
            t.Append("<b>ФИЗИЧЕСКАЯ МЕЖКОМПЛЕКСНАЯ ЛОГИСТИКА</b>\n");
            if (status.brokeredProcurement?.orders != null)
            {
                t.Append("<b>МОНОПОЛЬНЫЙ ИМПОРТ · МУРАВЕЙНИК → МЕРИДИАН → ИМПЕРИЯ</b>\n");
                foreach (var order in status.brokeredProcurement.orders)
                    t.Append("• ").Append(order.resourceId).Append(" ×").Append(N(order.requestedAmount))
                        .Append(" · ").Append(order.status).Append("\n  ")
                        .Append(order.sourceStationId).Append(" → ").Append(order.deliveryStationId)
                        .Append(" → ").Append(order.importDockFacilityId).Append(" → ")
                        .Append(order.receiverFacilityId).Append('\n');
                t.Append('\n');
            }
            DLWIndustryInterComplexLogistics network = status.interComplexLogistics;
            if (network?.missions != null)
            {
                foreach (var mission in network.missions)
                {
                    if (mission.status == "completed" || mission.status == "cancelled") continue;
                    t.Append("• ").Append(mission.itemId).Append(" ×").Append(N(mission.amount))
                        .Append(" · ").Append(mission.stage).Append(" [").Append(mission.status).Append("]\n  ")
                        .Append(mission.destinationFacilityId).Append(" отправил ").Append(mission.vehicleId)
                        .Append(" к ").Append(mission.sourceFacilityId).Append(Timed(" · ETA", mission.stageEndsUnix));
                    if (!string.IsNullOrWhiteSpace(mission.blockedReason))
                        t.Append(" · блок: ").Append(mission.blockedReason).Append(Timed(" · повтор", mission.retryAtUnix));
                    t.Append('\n');
                }
            }
            if (network?.facilities != null)
            {
                t.Append("\n<b>ЛОКАЛЬНЫЕ СКЛАДЫ</b>\n");
                foreach (var facility in network.facilities)
                    t.Append("• ").Append(facility.id).Append(" · сектор ").Append(facility.locationId)
                        .Append(" · ").Append(N(facility.usedCapacity)).Append(" / ").Append(N(facility.capacity)).Append('\n');
            }
            if (network?.wreckManifests != null)
            {
                foreach (var wreck in network.wreckManifests)
                    if (wreck.recoverable) t.Append("• ОБЛОМКИ: ").Append(wreck.id).Append(" · сектор ")
                        .Append(wreck.locationId).Append(" · груз удерживается манифестом\n");
            }
            t.Append("\n<b>ПЕРЕВОЗКИ И OFFLINE CATCH-UP</b>\n");
            if (status.shipments != null) foreach (var s in status.shipments) t.Append("• ").Append(s.id).Append(" · ").Append(s.status).Append(" · ").Append(s.purpose).Append("\n  начало ").Append(Time(s.startsAtUnix)).Append(" · ETA/конец ").Append(Time(s.endsAtUnix)).Append('\n');
            if (status.incidents != null) { t.Append("\n<b>ПРОИСШЕСТВИЯ И РАССЛЕДОВАНИЯ</b>\n"); foreach (var i in status.incidents) t.Append("• ").Append(i.id).Append(" · ").Append(i.status).Append(" · сектор ").Append(i.sectorId).Append("\n  экспедиция ").Append(i.expeditionId).Append(Timed(" · расследование до", i.investigationEndsUnix)).Append('\n'); }
            if (status.routeSecurity != null) { t.Append("\n<b>БЕЗОПАСНОСТЬ МАРШРУТОВ</b>\n"); foreach (var s in status.routeSecurity) t.Append("• ").Append(s.sourceId).Append(" · угроза ").Append(s.threatLevel).Append(" · ").Append(s.policy).Append(Timed(" до", s.escortRequiredUntilUnix)).Append('\n'); }
            t.Append("\nПоследний обработанный серверный тик: ").Append(Time(status.lastTickUnix)).Append(".\n");
            t.Append(status.catchupRemainingTicks > 0 ? "Сервер ещё догоняет offline-время: осталось тиков " + status.catchupRemainingTicks + "." : "Сервер не сообщил незавершённого offline catch-up.");
            Blockers(t);
        }
        private void Fleet(StringBuilder t)
        {
            t.Append("<b>ВООРУЖЕНИЕ, ФЛОТ И ВЕРФЬ</b>\n");
            if (status.equipmentAssignments != null) foreach (var a in status.equipmentAssignments) t.Append("• ").Append(a.npcId).Append(" ← ").Append(a.itemId).Append(" · ").Append(a.duty).Append('\n');
            if (status.fleetGoalRuntime != null) foreach (var goal in status.fleetGoalRuntime) t.Append("• ")
                .Append(goal.activeSerial ?? goal.activeShipInstanceId).Append(" · ").Append(goal.blueprintId)
                .Append(" · G").Append(goal.generation).Append(" · ").Append(goal.status).Append('\n');
            if (status.fleetCommissioning != null) foreach (var c in status.fleetCommissioning)
                if (c.status != "commissioned") t.Append("  commissioning: ").Append(c.shipInstanceId)
                    .Append(" · ").Append(c.stage).Append(" [").Append(c.status).Append("]\n");
            if (status.shipStationingProgress != null) foreach (var s in status.shipStationingProgress)
                t.Append("  перебазирование: ").Append(s.shipInstanceId).Append(" · ").Append(s.status)
                    .Append(" · ").Append(s.sourceLocationId).Append(" → ").Append(s.destinationLocationId)
                    .Append(Timed(" · ETA", s.endsAtUnix)).Append('\n');
            if (status.constructionProjects != null) foreach (var p in status.constructionProjects) t.Append("• верфь: ").Append(p.blueprintId).Append(" · ").Append(p.status).Append(" · ").Append(p.shipInstanceId).Append('\n');
            int activeCrew = 0;
            if (status.fleetPersonnel != null) foreach (var person in status.fleetPersonnel)
                if (person.dutyStatus == "active_fleet_duty") activeCrew++;
            t.Append("\nPersistent экипаж на активной службе: ").Append(activeCrew)
                .Append("; назначения finite-population: ").Append(status.populationAssignments?.Length ?? 0).Append(".\n");
            Blockers(t);
        }
        private void Ark(StringBuilder t)
        {
            t.Append("<b>КОВЧЕГ · T6 · СТРАТЕГИЧЕСКАЯ ГОТОВНОСТЬ</b>\n");
            t.Append(status.arkReadiness != null && status.arkReadiness.ready ? "Готовность подтверждена сервером." : "Ковчег ещё не допущен: ниже показаны фактические серверные блокировки.").Append('\n');
            if (status.arkReadiness?.blockers != null) foreach (string blocker in status.arkReadiness.blockers) t.Append("• ").Append(blocker).Append('\n');
            t.Append("\nТекущий технологический уровень: ").Append(status.progression?.currentTier ?? "—")
                .Append(" · research evidence: ").Append(status.highTechnology?.tierEvidenceList?.Length ?? 0).Append(" / 3.\n");
            if (status.highTechnology?.researchProjectList != null) foreach (var research in status.highTechnology.researchProjectList)
                t.Append("• исследование ").Append(research.tier).Append(" · ").Append(research.status)
                    .Append(Timed(" · ETA", research.endsAtUnix)).Append('\n');
            if (status.commerce != null) t.Append("Казна: ").Append(status.commerce.authoritativeBalanceSol)
                .Append(" SOL · синхронизация ").Append(Time(status.commerce.lastBalanceSyncUnix)).Append('\n');
            if (status.commerce?.capitalReservationList != null) foreach (var reserve in status.commerce.capitalReservationList)
                t.Append("• капитал Ковчега: ").Append(reserve.amountSol).Append(" SOL · ")
                    .Append(reserve.status).Append(" · заказ ").Append(reserve.productionOrderId).Append('\n');
            t.Append("\nДопуск требует последовательный крейсер → линкор → дредноут → Титан → Ковчег, T4–T6 research evidence, профессии 90–100, инфраструктуру ≥95%, 24 часа физически обеспеченных резервов и реальный капитал конкретного заказа.\n");
            Blockers(t);
        }
        private void Jobs(StringBuilder t, DLWIndustryJob[] jobs, string caption)
        {
            t.Append("\n<b>").Append(caption).Append("</b>\n");
            if (jobs == null || jobs.Length == 0) { t.Append("Очередь пуста.\n"); return; }
            foreach (var j in jobs) t.Append("• ").Append(j.recipeId ?? j.itemId).Append(" · ").Append(j.status).Append("\n  ").Append(j.facilityId).Append(" · старт ").Append(Time(j.startsAtUnix)).Append(" · ETA/конец ").Append(Time(j.endsAtUnix)).Append('\n');
        }
        private void Blockers(StringBuilder t)
        {
            if (status.blockers == null || status.blockers.Length == 0) return;
            t.Append("\n<b>СЕРВЕРНЫЕ БЛОКИРОВКИ</b>\n");
            foreach (var b in status.blockers) t.Append("• ").Append(b.kind).Append(" · ").Append(b.itemId ?? b.shipId ?? b.message ?? b.status ?? "ограничение").Append('\n');
        }
        private static string Time(long unix) => unix > 0 ? DateTimeOffset.FromUnixTimeSeconds(unix).ToLocalTime().ToString("dd.MM HH:mm") : "—";
        private static string Timed(string prefix, long unix) => unix > 0 ? prefix + " " + Time(unix) : "";
        private static string N(float value) => value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        private static string Pct(float value) => (value * 100f).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "%";
        private static void Set(RectTransform rect, float x0, float y0, float x1, float y1) { rect.anchorMin = new Vector2(x0,y0); rect.anchorMax = new Vector2(x1,y1); rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private void OnDestroy() { if (pending != null) { pending.Abort(); pending.Dispose(); } }
    }
}
