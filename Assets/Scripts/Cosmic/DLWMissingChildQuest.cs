using MahjongGame.Networking;
using MahjongGame.Monetization;
using UnityEngine.Networking;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Lightweight, non-interactive sunlight sweep, clipped to the capsule shape.
    internal sealed class DLWRewardButtonSheen : MaskableGraphic
    {
        internal Button Target;
        private float sweep = -1f;
        private float startedAt;
        private bool wasReady;

        protected override void OnEnable()
        {
            base.OnEnable();
            startedAt = Time.unscaledTime;
            sweep = -1f;
            wasReady = false;
            raycastTarget = false;
        }

        private void Update()
        {
            bool ready = Target != null && Target.IsInteractable();
            if (ready && !wasReady) startedAt = Time.unscaledTime;
            wasReady = ready;
            float phase = (Time.unscaledTime - startedAt) % 4.5f;
            float next = ready && phase < 1.2f ? phase / 1.2f : -1f;
            if (Mathf.Approximately(next, sweep)) return;
            sweep = next;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (sweep < 0f) return;
            Rect r = rectTransform.rect;
            float radius = Mathf.Min(r.height, r.width) * .5f;
            if (radius <= 0f) return;
            const int columns = 24, rows = 8;
            float center = Mathf.Lerp(-r.width * .2f, r.width * 1.2f, sweep);
            for (int y = 0; y <= rows; y++)
            {
                float py = Mathf.Lerp(r.yMin + 2f, r.yMax - 2f, y / (float)rows);
                float dy = py - r.center.y;
                float inset = radius - Mathf.Sqrt(Mathf.Max(0f, radius * radius - dy * dy));
                for (int x = 0; x <= columns; x++)
                {
                    float px = Mathf.Lerp(r.xMin + inset + 2f, r.xMax - inset - 2f, x / (float)columns);
                    float distance = Mathf.Abs(px - r.xMin - dy * .35f - center);
                    float strength = Mathf.Clamp01(1f - distance / Mathf.Max(32f, r.width * .16f));
                    Color tint = new Color(1f, .86f, .48f, strength * strength * .26f);
                    mesh.AddVert(new Vector3(px, py), tint, Vector2.zero);
                    if (x == 0 || y == 0) continue;
                    int index = y * (columns + 1) + x;
                    mesh.AddTriangle(index - columns - 2, index - columns - 1, index);
                    mesh.AddTriangle(index - columns - 2, index, index - 1);
                }
            }
        }
    }

    internal sealed class MailLinkClick : MonoBehaviour, UnityEngine.EventSystems.IPointerClickHandler
    {
        internal Action<string> Opened;

        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData data)
        {
            var label = GetComponent<TMP_Text>();
            int index = TMP_TextUtilities.FindIntersectingLink(label, data.position, data.pressEventCamera);
            if (index >= 0) Opened?.Invoke(label.textInfo.linkInfo[index].GetLinkID());
        }
    }

    internal sealed class MailParcelGesture : MonoBehaviour,
        UnityEngine.EventSystems.IPointerClickHandler, UnityEngine.EventSystems.IBeginDragHandler,
        UnityEngine.EventSystems.IDragHandler, UnityEngine.EventSystems.IEndDragHandler
    {
        internal Button Pickup;
        internal RectTransform Destination;
        internal RectTransform DragLayer;
        internal RawImage SourceIcon;
        internal Action TransferOverride;
        private RawImage preview;
        private int dragPointer;
        private float lastClick = float.NegativeInfinity;

        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData data)
        {
            if (data.button != UnityEngine.EventSystems.PointerEventData.InputButton.Left) return;
            if (Time.unscaledTime - lastClick <= .35f) Transfer();
            lastClick = Time.unscaledTime;
        }

        public void OnBeginDrag(UnityEngine.EventSystems.PointerEventData data)
        {
            if (preview != null || DragLayer == null || SourceIcon == null || SourceIcon.texture == null ||
                Pickup == null || !Pickup.interactable ||
                data.button != UnityEngine.EventSystems.PointerEventData.InputButton.Left) return;
            dragPointer = data.pointerId;
            lastClick = float.NegativeInfinity;
            preview = new GameObject("DraggedParcel", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            preview.rectTransform.SetParent(DragLayer, false);
            preview.rectTransform.anchorMin = preview.rectTransform.anchorMax = DragLayer.pivot;
            preview.rectTransform.sizeDelta = SourceIcon.rectTransform.rect.size;
            preview.texture = SourceIcon.texture;
            preview.uvRect = SourceIcon.uvRect;
            preview.raycastTarget = false;
            SourceIcon.enabled = false;
            OnDrag(data);
        }

        public void OnDrag(UnityEngine.EventSystems.PointerEventData data)
        {
            if (preview != null && data.pointerId == dragPointer &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(DragLayer, data.position,
                    data.pressEventCamera, out Vector2 position))
                preview.rectTransform.anchoredPosition = position;
        }
        public void OnEndDrag(UnityEngine.EventSystems.PointerEventData data)
        {
            if (preview == null || data.pointerId != dragPointer) return;
            ClearPreview();
            if (Destination != null && RectTransformUtility.RectangleContainsScreenPoint(Destination,
                data.position, data.pressEventCamera)) Transfer();
        }

        private void OnDisable() => ClearPreview();

        private void ClearPreview()
        {
            if (preview == null) return;
            preview.gameObject.SetActive(false);
            Destroy(preview.gameObject);
            preview = null;
            if (SourceIcon != null) SourceIcon.enabled = true;
        }

        private void Transfer()
        {
            if (Pickup == null || !Pickup.interactable) return;
            if (TransferOverride != null) TransferOverride();
            else Pickup.onClick.Invoke();
        }
    }

    internal sealed partial class DLWMissingChildQuest : MonoBehaviour
    {
        [Serializable] private sealed class Line { public string speaker, text, localizationKey;
            public string LocalizedText => string.IsNullOrEmpty(localizationKey) ? text :
                localizationKey.StartsWith("dlw.family.",StringComparison.Ordinal)
                    ? DLWFamilyBusinessLocalization.Text(localizationKey.Substring("dlw.family.".Length))
                    : GameLocalization.Text(localizationKey); }
        [Serializable] private sealed class Step
        {
            public string scene, station, name, portrait, objective, objectiveKey, action, npcId;
            public string LocalizedObjective => string.IsNullOrEmpty(objectiveKey) ? objective :
                objectiveKey.StartsWith("dlw.family.",StringComparison.Ordinal)
                    ? DLWFamilyBusinessLocalization.Text(objectiveKey.Substring("dlw.family.".Length))
                    : GameLocalization.Text(objectiveKey);
            public Line[] lines;
        }
        [Serializable] private sealed class Story { public int questVersion; public Step[] steps; public Line[] truth, lie; }

        private const string Residential = "DLW_ResidentialDistrict";
        private const string Techforge = "DLW_CityHospital";
        private const string Resource = "DynastyLegacy/missing_child_quest";
        private static Story story, slumsStory, lanterStory;
        private Story campaign;
        private bool slums, lanter;
        internal const int FamilyStart = 8;
        private string CampaignKey => lanter ? LanterKey : slums && SaveKey != null ? SaveKey + ".slums" : SaveKey;
        private static string LanterKey => SaveKey == null ? null : SaveKey + ".lanter";
        internal static int LanterProgress => LanterKey == null ? 0 : PlayerPrefs.GetInt(LanterKey, 0);
        internal static bool LanterDone => LanterProgress >= 7;
        internal static string LanterObjective => LoadLanterStory()?.steps is Step[] steps &&
            LanterProgress < steps.Length ? steps[LanterProgress].LocalizedObjective : "";
        private static Story LoadLanterStory()
        {
            if (lanterStory != null) return lanterStory;
            TextAsset asset = global::DownloadedResources.Load<TextAsset>("DynastyLegacy/lanter_story_quest");
            return lanterStory = asset != null ? JsonUtility.FromJson<Story>(asset.text) : null;
        }
        private int CampaignProgress => CampaignKey == null ? -1 : PlayerPrefs.GetInt(CampaignKey, 0);
        private Step CampaignStep => CampaignProgress >= 0 && CampaignProgress < campaign.steps.Length
            ? campaign.steps[CampaignProgress] : null;
        internal static int SlumsProgress { get { EnsureSector34IntroVersion();return SaveKey == null ? 0 : PlayerPrefs.GetInt(SaveKey + ".slums", 0); } }
        internal static bool SlumsIntroDone => SlumsProgress >= FamilyStart;
        internal static bool FamilyDone => SlumsProgress >= FamilyStart + 5;
        internal static bool CancelSlumsStory(bool family, int expectedProgress)
        {
            string key = SaveKey;
            if (key == null || SlumsProgress != expectedProgress ||
                !(family ? expectedProgress > FamilyStart && !FamilyDone :
                    expectedProgress > 0 && !SlumsIntroDone)) return false;
            PlayerPrefs.SetInt(key + ".slums", family ? FamilyStart : 0);
            // Abandoning the introduction is not a new-character tutorial reset.
            // Do not forge the reward acknowledgement: keep cancellation separate.
            if (!family) PlayerPrefs.SetInt(key + ".slums.introAbandoned", 1);
            PlayerPrefs.Save();
            if (storyRouteKey == key + ".slums" && storyRouteSerial != 0)
            {
                if (storyRouteSerial == DLWGlobalNavigationService.ActiveRouteSerial)
                    DLWGlobalNavigationService.Cancel("Задание отменено.");
                storyRouteSerial = 0;
            }
            return true;
        }
        internal static bool SlumsStoryAt(string station)
        {
            var steps = LoadSlumsStory()?.steps;
            int progress = SlumsProgress;
            return steps != null && progress < steps.Length && steps[progress].station == station;
        }
        internal static string SlumsObjective
        {
            get
            {
                var data = LoadSlumsStory();
                int progress = SlumsProgress;
                if(progress>=FamilyStart && progress<FamilyStart+4)return DLWFamilyBusinessLocalization.Text("objective."+progress);
                return data?.steps != null && progress < data.steps.Length ? data.steps[progress].LocalizedObjective : "";
            }
        }

        private static Story LoadSlumsStory()
        {
            EnsureSector34IntroVersion();
            if (slumsStory != null && slumsStory.questVersion>=2) return slumsStory;
            TextAsset asset = global::DownloadedResources.Load<TextAsset>("DynastyLegacy/slums_story_quests");
            return slumsStory = asset != null ? JsonUtility.FromJson<Story>(asset.text) : null;
        }
        private RectTransform world, ui, window, embedded;
        private DLWPlayerCapsuleController capsule;
        private RectTransform follower;
        private RectTransform escortOrigin;
        private TMP_Text objective;
        private ScrollRect dialogueScroll;
        private DLWStationEntryRuntime storyDock;
        private RectTransform objectivePlate;
        private RectTransform objectiveGroup;
        private Button objectiveNavigation;
        private const float ObjectiveActionSize = 100f;
        private const float ObjectiveActionGutter = ObjectiveActionSize + 10f;
        private const float ObjectiveActionsWidth = ObjectiveActionGutter * 2f;
        private static int storyRouteSerial;
        private static string storyRouteKey;
        private static int storyRouteProgress;
        private TMP_Text dialogue, speakerName, speakerRole;
        private Button next, truth, lie;
        private DLWControlSuspension capsuleSuspension, zoomSuspension, transitSuspension;
        private Image portrait;
        private Line[] lines;
        private string openKey, pendingChoice;
        private int lineIndex, openedStep;
        private bool docking;
        private bool spyHudOnly;

        private static string SaveKey
        {
            get
            {
                string id = DLWOnlineCharacterRosterService.ActiveCharacterId;
                return string.IsNullOrEmpty(id) ? null : "DLW.MissingChild." + id;
            }
        }

        private static int Progress => SaveKey == null ? -1 : PlayerPrefs.GetInt(SaveKey, 0);
        private static Step Current => story?.steps != null && Progress >= 0 && Progress < story.steps.Length
            ? story.steps[Progress] : null;
        internal static bool EscortActive => Current?.action == "handoff";
        internal static bool Started => Progress > 0;
        internal static bool Completed => Started && story?.steps != null && Progress >= story.steps.Length;
        internal static string Objective => Current?.LocalizedObjective ?? "";
        internal static string FinalChoice => SaveKey == null ? "" : PlayerPrefs.GetString(SaveKey + ".choice", "");
        internal static bool AllowsTravel(string from, string to) =>
            !EscortActive || (from == Techforge && to == Residential);
        internal static bool EscortReady(DLWPlayerCapsuleController player)
        {
            if (!EscortActive) return true;
            var quest = player != null ? player.GetComponentInParent<DLWMissingChildQuest>() : null;
            return quest != null && quest.follower != null &&
                Vector2.Distance(quest.follower.anchoredPosition, player.CurrentPosition) <= 800f;
        }

        internal static void Install(RectTransform world, RectTransform ui)
        {
            if (story == null)
            {
                TextAsset asset = global::DownloadedResources.Load<TextAsset>(Resource);
                if (asset == null) return;
                story = JsonUtility.FromJson<Story>(asset.text);
            }
            string scene = SceneManager.GetActiveScene().name;
            bool isSlums = scene == "DLW_ShadowsQuarter";
            bool isLanter = scene == DynastyDistrictCatalog.PlanetarySpaceportScene;
            Story data = isSlums ? LoadSlumsStory() : isLanter ? LoadLanterStory() : story;
            if (data?.steps == null) return;
            bool hasStory = Array.Exists(data.steps, step => step.scene == scene);
            if (!hasStory && !DLWSpyContracts.SupportsIntroHud(scene)) return;
            if (world.GetComponent<DLWMissingChildQuest>() != null) return;
            var runtime = world.gameObject.AddComponent<DLWMissingChildQuest>();
            runtime.world = world;
            runtime.ui = ui;
            runtime.campaign = data;
            runtime.slums = isSlums;
            runtime.lanter = isLanter;
            runtime.spyHudOnly = !hasStory;
        }

        private IEnumerator Start()
        {
            // Some station builders append their objects later in the scene initialization frame.
            yield return null;
            capsule = world.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            string scene = gameObject.scene.name;
            if (slums)
            {
                StartCoroutine(RestoreRadaProgress());
                InstallSlumsConversations();
                InstallShadowFoxVisitClient();
                DLWMiranVisitRuntime.Create(world);
                DLWBoboTavernLogisticsRuntime.Create(world,"34");
                DLWThievesWaterRuntime.Create(world,"34");
                InstallAsyaFieldRepair();
                StartCoroutine(InstallSlumsAnnex(BlindBeaconStationId, OpenBlindBeacon));
                StartCoroutine(InstallSlumsAnnex(PersonalHangarStationId, () => ShowPersonalHome(hangar: true)));
                StartCoroutine(NewHomeAction("status", null, null, false));
                StartCoroutine(RefreshSlumsWorkLoop());
                StartCoroutine(FetchSlumsReputation(_ => { }));
                StartCoroutine(RefreshOldSign());
                StartCoroutine(RefreshMiranJournal());
                StartCoroutine(DLWWarmCircuitMentorService.Status("electronics", _ => { }));
                InstallAsyaRangeTarget();
            }
            foreach (Step step in campaign.steps)
            {
                if (slums || step.scene != scene) continue;
                RectTransform target = string.IsNullOrEmpty(step.station) ? null :
                    Array.Find(world.GetComponentsInChildren<RectTransform>(true), item => item.name == step.station);
                if (target == null && !string.IsNullOrEmpty(step.station))
                {
                    Debug.LogWarning("[MissingChild] Missing station: " + step.station);
                    continue;
                }
                if (step.action == "escort") escortOrigin = target;
                if (step.station == "FutureHomeStation" || step.station == "ResidentialHiveDormitory" ||
                    step.station == "ImperialEmploymentBureau" || step.station == "ResidentStatusApplicationStation") continue;
                if (target != null && DLWObjectActionRuntime.TryBindStoryQuest(target,
                    "MissingChild_" + Array.IndexOf(campaign.steps, step), () => CanTalk(step, target),
                    () => Open(step, target), slums ? (Func<bool>)(() => IsNewSlumsQuest) : null))
                    continue;
                Button stationAction = DLWObjectActionRuntime.CreateWorldAction(ui, () => target != null ? target : capsule?.transform as RectTransform,
                    slums ? SlumsStationTitle(step.station) : step.name,
                    () => Open(step, target), () => CanTalk(step, target),
                    slums ? "Войти и поговорить" : "Сюжетный разговор", slums ? "enter" : "quest-active");
                if (slums && stationAction != null)
                    DLWObjectActionRuntime.BindQuests(stationAction.gameObject,
                        () => CanTalk(step, target) && IsNewSlumsQuest,
                        () => CanTalk(step, target) && !IsNewSlumsQuest,
                        () => Open(step, target), () => Open(step, target));
            }
            var plate = new GameObject("QuestObjectivePlate", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            objectiveGroup = new GameObject("QuestObjectiveGroup", typeof(RectTransform)).GetComponent<RectTransform>();
            objectiveGroup.SetParent(ui, false);
            objectiveGroup.anchorMin = objectiveGroup.anchorMax = new Vector2(.5f, .84f);
            objectiveGroup.pivot = new Vector2(.5f, 1f);
            objectivePlate = plate.rectTransform;
            objectivePlate.SetParent(objectiveGroup, false);
            DLWMarketUi.SetAnchors(objectivePlate, Vector2.zero, Vector2.one);
            objectivePlate.offsetMin = new Vector2(ObjectiveActionGutter, 0f);
            objectivePlate.offsetMax = new Vector2(-ObjectiveActionGutter, 0f);
            DLWPhoneHudStyle.GlassPanel(plate, 24f);
            foreach (Graphic graphic in plate.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
            objective = DLWObjectWindowUi.Label(objectivePlate, "MissingChildObjective", "", 34, Vector2.zero, Vector2.one);
            objective.rectTransform.offsetMin = new Vector2(20f, 10f);
            objective.rectTransform.offsetMax = new Vector2(-20f, -10f);
            objective.enableAutoSizing = false;
            objective.overflowMode = TextOverflowModes.Overflow;
            objective.raycastTarget = false;
            objective.alignment = TextAlignmentOptions.Center;
            Color iconColor = new Color(.44f,.86f,.94f);
            objectiveNavigation = AddObjectiveAction("QuestAutopilot", "navigation", false, iconColor, NavigateToStoryGoal);
            AddObjectiveAction("ExpandQuestJournal", "quest", true, iconColor, () =>
            {
                var journal = ui.GetComponent<DLWQuestLogRuntime>();
                if (HasAsyaFieldRepair) journal?.OpenAsyaFieldRepair();
                else if (DLWSpyContracts.CourierNavigationActive) journal?.OpenSpyIntro();
                else if (HasAsyaRangeFlightObjective) journal?.OpenAsyaRange();
                else if (HasOldSignFlightObjective) journal?.OpenOldSign();
                else if (MiranFlightSkill is string skill) journal?.OpenMiranQuest(skill);
                else if (WarmCircuitFlightSkill is string warmSkill) journal?.OpenWarmCircuitQuest(warmSkill);
                else if (ActiveLogisticsSeconds > 0) journal?.OpenSemLogistics();
                else if (NewHomeDestination != null) journal?.OpenNewHome();
                else journal?.OpenStory(slums, SlumsIntroDone, lanter);
            });
            if (slums) BuildSlumsHintSkin();
            objectiveGroup.gameObject.SetActive(false);
        }

        private Button AddObjectiveAction(string name, string icon, bool right, Color color, UnityEngine.Events.UnityAction action)
        {
            var button = DLWObjectActionRuntime.IconButton(objectiveGroup, name, icon, color, action);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(right ? 1f : 0f, .5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(ObjectiveActionSize, ObjectiveActionSize);
            if (rect.Find("Icon") is RectTransform glyph)
                glyph.sizeDelta = new Vector2(84f, 84f);
            return button;
        }

        private RectTransform FindStoryTarget(string station) =>
            Array.Find(world.GetComponentsInChildren<RectTransform>(true), target => target.name == station);

        private bool HasOldSignFlightObjective => slums && OldSignStage is >= 1 and <= 3;
        private bool HasAsyaRangeFlightObjective => slums && AsyaRangeStage is 1 or 2;

        internal bool NavigateToAsyaRangeGoal()
        {
            if (!HasAsyaRangeFlightObjective || capsule == null || !capsule.isActiveAndEnabled ||
                capsule.IsMovementLocked || DLWOnlineWorldRuntime.IsObservingContract) return false;
            var target = FindStoryTarget(AsyaRangeTargetId);
            var navigation = ui.GetComponent<DLWObjectNavigationRuntime>();
            return target != null && navigation != null && navigation.NavigateToSectorQuest(target);
        }

        internal bool NavigateToOldSignGoal()
        {
            if (!HasOldSignFlightObjective || capsule == null || !capsule.isActiveAndEnabled ||
                capsule.IsMovementLocked || DLWOnlineWorldRuntime.IsObservingContract) return false;
            var target = FindStoryTarget(OldSignStation);
            var navigation = ui.GetComponent<DLWObjectNavigationRuntime>();
            return target != null && navigation != null && navigation.NavigateToSectorQuest(target);
        }

        internal bool NavigateToMiranQuest()
        {
            if (!slums || !HasActiveMiranQuest() || capsule == null || !capsule.isActiveAndEnabled ||
                capsule.IsMovementLocked || DLWOnlineWorldRuntime.IsObservingContract) return false;
            var target = FindStoryTarget(AsyaWorkshopStationId);
            var navigation = ui.GetComponent<DLWObjectNavigationRuntime>();
            return target != null && navigation != null && navigation.NavigateToSectorQuest(target);
        }

        private string NewHomeDestination => !slums || !FamilyDone ? null : NewHomeGiftActive ? (HomeRestoredRoomCount<3?"SlumsHive01":null) : NewHomeStage switch
        {
            1 or 2 => "SlumsHive02",
            3 => "SlumsHive01",
            4 => "SlumsHive03",
            6 or 8 => "SlumsHive01",
            7 => "SlumsHive03",
            _ => null
        };

        private bool CanOfferNewHome(string station) =>
            station == "SlumsHive01" && FamilyDone && NewHomeStage == 0 && NewHomeGiftStage==1;

        private string CurrentSlumsWorkTarget
        {
            get
            {
                SlumsWorkActive active = HasCurrentSlumsWorkStatus ? slumsWorkStatus.active : null;
                if (active == null) return null;
                if (!string.IsNullOrEmpty(active.nextTargetId)) return active.nextTargetId;
                if (active.navigationTargets == null) return null;
                return Array.Find(active.navigationTargets, target => !string.IsNullOrEmpty(target) &&
                    (active.completedStops == null || !Array.Exists(active.completedStops, done => done == target)));
            }
        }

        private bool IsCurrentSlumsWorkTarget(string station)
        {
            SlumsWorkActive active = HasCurrentSlumsWorkStatus ? slumsWorkStatus.active : null;
            return active != null && !string.IsNullOrEmpty(station) &&
                (active.navigationTargets != null && Array.Exists(active.navigationTargets, target => target == station) ||
                    active.nextTargetId == station) &&
                (active.completedStops == null || !Array.Exists(active.completedStops, target => target == station));
        }

        internal void NavigateToStoryGoal()
        {
            if (capsule == null || !capsule.isActiveAndEnabled || capsule.IsMovementLocked ||
                DLWOnlineWorldRuntime.IsObservingContract) return;
            if (HasAsyaFieldRepair)
            {
                NavigateToSlumsWorkTarget(AsyaFieldRepairDestination);
                return;
            }
            if (DLWSpyContracts.CourierNavigationActive)
            {
                DLWSpyContracts.NavigateIntro();
                return;
            }
            if (HasAsyaRangeFlightObjective)
            {
                NavigateToAsyaRangeGoal();
                return;
            }
            if (HasOldSignFlightObjective)
            {
                NavigateToOldSignGoal();
                return;
            }
            if (MiranFlightSkill != null)
            {
                NavigateToMiranQuest();
                return;
            }
            if (WarmCircuitFlightSkill != null)
            {
                NavigateToWarmCircuitMentor();
                return;
            }
            string workTarget = CurrentSlumsWorkTarget;
            if (workTarget != null)
            {
                NavigateToSlumsWorkTarget(workTarget);
                return;
            }
            string homeDestination = ActiveLogisticsSeconds > 0
                ? BlindBeaconStationId : NewHomeDestination;
            if (homeDestination != null)
            {
                RectTransform target = FindStoryTarget(homeDestination);
                if (target != null)
                {
                    var navigation = target.GetComponent<DLWNavigationTarget>();
                    capsule.NavigateTo(target, SlumsStationTitle(homeDestination),
                        navigation != null && navigation.StopDistance > 0f ? navigation.StopDistance : 600f);
                }
                return;
            }
            Step step = CampaignStep;
            if (step == null) return;
            if (step.scene == gameObject.scene.name)
            {
                RectTransform target = FindStoryTarget(step.station);
                if (target == null) return;
                var navigation = target.GetComponent<DLWNavigationTarget>();
                capsule.NavigateTo(target, navigation?.DisplayName ?? step.name,
                    navigation != null && navigation.StopDistance > 0f ? navigation.StopDistance : 600f);
                return;
            }
            string entry = PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey, "");
            var destination = Array.Find(DynastyOrbitCatalog.Nodes, node => node.SceneName == step.scene);
            if (DLWGlobalNavigationService.BeginRoute(gameObject.scene.name,
                DLWOrbitalRouteCatalog.ResolveCurrentEntryNode(gameObject.scene.name, entry),
                destination, out _, out _))
            {
                storyRouteSerial = DLWGlobalNavigationService.ActiveRouteSerial;
                storyRouteKey = CampaignKey;
                storyRouteProgress = CampaignProgress;
            }
        }

        internal static bool TryGetSectorObjective(RectTransform world, out string key, out string stationId, out bool available)
        {
            key = stationId = null;
            available = false;
            var runtime = world != null ? world.GetComponent<DLWMissingChildQuest>() : null;
            if (runtime != null && runtime.HasAsyaFieldRepair)
            {
                stationId = runtime.AsyaFieldRepairDestination;
                key = "dlw.slums.asya_field_repair.title";
                return !string.IsNullOrEmpty(stationId);
            }
            var step = runtime?.CampaignStep;
            if (step == null || step.scene != world.gameObject.scene.name || string.IsNullOrEmpty(step.station))
                return false;

            int progress = runtime.CampaignProgress;
            bool firstStep = runtime.slums && FirstStepPending;
            available = !firstStep && (progress == 0 || (runtime.slums && progress == FamilyStart));
            stationId = step.station;
            key = firstStep ? "dlw.slums.quest.first_step" : runtime.slums ? (progress < FamilyStart ? "dlw.sector.quest.slums_intro" : "dlw.sector.quest.slums_family")
                : runtime.lanter ? "dlw.sector.quest.lanter" : "dlw.sector.quest.missing_child";
            return true;
        }

        internal static bool TryGetLogisticsObjective(RectTransform world, out string key, out string station, out bool available)
        {
            var runtime = world != null ? world.GetComponent<DLWMissingChildQuest>() : null;
            string marker = runtime?.SemLogisticsMarker("SlumsHive02");
            available = marker == "!";
            key = runtime?.logisticsIntroductory == false ? "dlw.slums.logistics.repeat" : "dlw.slums.logistics.first";
            station = available ? "SlumsHive02" : runtime != null && runtime.ActiveLogisticsSeconds > 0 ? BlindBeaconStationId : null;
            return station != null;
        }

        private bool CanTalk(Step step, RectTransform target)
        {
            if (CampaignStep != step || capsule == null || (window != null && window != embedded && window.gameObject.activeSelf)) return false;
            if (step.action == "handoff" && follower == null) return false;
            if (target == null) return true;
            Vector2 position = world.InverseTransformPoint(target.position);
            float range = Mathf.Max(target.rect.width, target.rect.height) * .5f + 500f;
            return Vector2.Distance(position, capsule.CurrentPosition) <= range &&
                (step.action != "handoff" || Vector2.Distance(position, follower.anchoredPosition) <= range);
        }

        private void LateUpdate()
        {
            if (capsule == null) return;
            UpdateAsyaRepairReturn();
            TickNewHomeGift();
            if(slums && slumsIntroResult==null)QueueFirstCounterLesson();
            if (storyRouteSerial != 0 && storyRouteSerial == DLWGlobalNavigationService.CompletedRouteSerial &&
                storyRouteKey == CampaignKey && storyRouteProgress == CampaignProgress &&
                CampaignStep?.scene == gameObject.scene.name && capsule.isActiveAndEnabled && !capsule.IsMovementLocked)
            {
                storyRouteSerial = 0;
                NavigateToStoryGoal();
            }
            if (window != null && window != embedded && window.gameObject.activeSelf && openKey != CampaignKey) LeaveDialogue();
            if (objective != null)
            {
                string target = CampaignProgress > 0 && !(slums && IsNewSlumsQuest) ? CampaignStep?.LocalizedObjective : null;
                if (slums && FirstStepPending)
                    target = GameLocalization.Text("dlw.slums.quest.first_step_objective");
                bool home = NewHomeDestination != null;
                if (home) target = NewHomeObjectiveText;
                int logisticsSeconds = ActiveLogisticsSeconds;
                bool logistics = logisticsSeconds > 0;
                if (logistics) target = LogisticsTimer(logisticsSeconds);
                bool repeatableWork = HasCurrentSlumsWorkStatus && slumsWorkStatus.active != null;
                if (repeatableWork) target = SlumsWorkActiveText(slumsWorkStatus.active);
                bool spyIntro = DLWSpyContracts.CourierNavigationActive;
                if (spyIntro) target = DLWSpyContracts.CourierObjective;
                else if (HasAsyaRangeFlightObjective) target = AsyaRangeObjective;
                else if (HasOldSignFlightObjective) target = OldSignObjective;
                else if (MiranFlightSkill is string skill) target = MiranObjective(skill);
                else if (WarmCircuitFlightSkill is string warmSkill) target = DLWEnergyStationStaffLocalization.Text(warmSkill + ".objective");
                else if (spyHudOnly) target = null;
                if (HasAsyaFieldRepair) target = AsyaFieldRepairObjective;
                bool visible = !string.IsNullOrWhiteSpace(target);
                objectiveGroup.gameObject.SetActive(visible);
                if (visible)
                {
                    objective.text = target;
                    if (!slums || !LayoutSlumsQuestHint(target))
                    {
                    float maxWidth = Mathf.Max(1f, ui.rect.width * .8f - ObjectiveActionsWidth - 41f);
                    float width = Mathf.Min(maxWidth, objective.GetPreferredValues(target).x);
                    float height = objective.GetPreferredValues(target, width + 1f, 0f).y;
                    objectiveGroup.sizeDelta = new Vector2(width + ObjectiveActionsWidth + 41f, Mathf.Max(50f, height + 20f));
                    }
                    objectiveNavigation.interactable = HasAsyaFieldRepair || (spyIntro ? DLWSpyContracts.CanNavigateIntro : HasAsyaRangeFlightObjective || HasOldSignFlightObjective || MiranFlightSkill != null || WarmCircuitFlightSkill != null || repeatableWork || logistics || (home
                        ? NewHomeStage != 6 || DLWOnlineCapsuleCargoRuntime.MetalScrapInHold >= 50
                        : CampaignStep != null && (CampaignStep.scene != gameObject.scene.name || !string.IsNullOrEmpty(CampaignStep.station))));
                }
            }
            if (!spyHudOnly) UpdateFollower();
        }

        private void UpdateFollower()
        {
            if (!EscortActive)
            {
                if (follower != null) Destroy(follower.gameObject);
                docking = false;
                return;
            }
            if (follower == null)
            {
                var image = new GameObject("Lina_DB04", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                follower = image.rectTransform;
                follower.SetParent(world, false);
                follower.sizeDelta = new Vector2(175f, 125f);
                image.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_player_emergency_capsule_v2");
                image.color = new Color(.66f,.88f,1f);
                image.preserveAspect = true;
                image.raycastTarget = false;
                follower.anchoredPosition = escortOrigin != null
                    ? (Vector2)world.InverseTransformPoint(escortOrigin.position) + Vector2.down * (escortOrigin.rect.height * .5f + 110f)
                    : capsule.CurrentPosition + new Vector2(-230f, -110f);
            }
            if (docking) return;
            Vector2 velocity = capsule.CurrentVelocity;
            Vector2 behind = velocity.sqrMagnitude > 1f ? -velocity.normalized : Vector2.left;
            Vector2 destination = capsule.CurrentPosition + behind * 230f;
            follower.anchoredPosition = Vector2.MoveTowards(follower.anchoredPosition, destination,
                Mathf.Max(700f, velocity.magnitude * 1.15f) * Time.unscaledDeltaTime);
        }

        private void Open(Step step, RectTransform target)
        {
            if (!CanTalk(step, target)) return;
            if (target != null)
            {
                var dock = DLWStationEntryRuntime.Get(target);
                if (dock.Begin(capsule, target, world, null, () => { if (slums) OpenSlumsStation(step); else OpenDialogue(step); },
                    () => { storyDock = null; LeaveDialogue(); }))
                    storyDock = dock;
                return;
            }
            if (step.action == "handoff")
                StartCoroutine(DockAtHome(step, target));
            else
                OpenDialogue(step);
        }

        private IEnumerator DockAtHome(Step step, RectTransform target)
        {
            if (docking || target == null) yield break;
            docking = true;
            string character = CampaignKey;
            capsule.HoldPosition();
            using (DLWControlSuspension.Acquire(capsule))
            {
                Vector2 port = (Vector2)world.InverseTransformPoint(target.position) +
                    Vector2.down * target.rect.height * .3f;
                while (follower != null && character == CampaignKey &&
                    Vector2.Distance(follower.anchoredPosition, port) > 1f)
                {
                    follower.anchoredPosition = Vector2.MoveTowards(follower.anchoredPosition, port,
                        900f * Time.unscaledDeltaTime);
                    yield return null;
                }
                if (character == CampaignKey && CampaignStep == step && follower != null && window.gameObject.activeInHierarchy) OpenDialogue(step);
                else docking = false;
            }
        }

        private void OpenDialogue(Step step)
        {
            if (CampaignStep != step || CampaignKey == null) return;
            
            if (window == null || (window != embedded && slums && SlumsProgress == FamilyStart))
            {
                if (window != null) Destroy(window.gameObject);
                BuildWindow();
            }
            openKey = CampaignKey;
            openedStep = CampaignProgress;
            lines = step.lines;
            lineIndex = 0;
            pendingChoice = null;
            if (slums) SetSlumsSpeaker(step);
            else
            {
                speakerName.text = step.name;
                speakerRole.text = step.station == "FutureHomeStation" && step.name == "Нора"
                    ? "Воспитательница Дома будущего" : "";
            }
            SetStationPortrait(portrait, step);
            window.SetAsLastSibling();
            window.gameObject.SetActive(true);
            if (window == embedded) { Render(); return; }
            capsule.HoldPosition();
            capsuleSuspension ??= DLWControlSuspension.Acquire(capsule);
            zoomSuspension ??= DLWControlSuspension.Acquire(world.GetComponent<DLWOrbitalZoomController>());
            transitSuspension ??= DLWControlSuspension.Acquire(world.GetComponent<DLWOrbitalTransitSystem>());
            Render();
        }

        internal bool HomeQuestAvailable => CampaignStep?.station == "FutureHomeStation";
        internal bool HiveQuestAvailable => CampaignStep?.station == "ResidentialHiveDormitory";
        internal bool BureauQuestAvailable => CampaignStep?.station == "ImperialEmploymentBureau";
        internal bool StatusQuestAvailable => CampaignStep?.station == "ResidentStatusApplicationStation";
        private Action embeddedCompleted;
        private RectTransform slumsStationWindow, slumsContactWindow;
        private Button stationRestoreButton;
        private RectTransform slumsQuestWindow;
        private Step slumsStationStep;

        internal void ShowBureauQuest(RectTransform page, Action completed)
        {
            if (!BureauQuestAvailable && !StatusQuestAvailable) return;
            embedded = window = page;
            embeddedCompleted = completed;
            foreach (Transform child in page)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            BuildDialogueContent();
            OpenDialogue(CampaignStep);
        }

        internal string HiveQuestReply(int index) => HiveQuestAvailable &&
            CampaignStep.lines != null && index >= 0 && index < CampaignStep.lines.Length
                ? CampaignStep.lines[index].text : null;

        internal void FinishHiveQuest()
        {
            if (!HiveQuestAvailable || CampaignKey == null) return;
            PlayerPrefs.SetInt(CampaignKey, CampaignProgress + 1);
            PlayerPrefs.Save();
        }
        internal static bool CanEnterDuringEscort(RectTransform target)
        {
            if (!EscortActive) return true;
            if (target == null || target.name != "FutureHomeStation" || target.gameObject.scene.name != Residential)
                return false;
            var quest = target.GetComponentInParent<DLWMissingChildQuest>();
            return quest != null && EscortReady(quest.capsule);
        }

        internal void ShowHomeQuest(RectTransform page)
        {
            embeddedCompleted = null;
            Close();
            if (window != null && window != embedded) Destroy(window.gameObject);
            embedded = window = page;
            foreach (Transform child in page) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            BuildDialogueContent();
            page.gameObject.SetActive(true);
            if (HomeQuestAvailable && CampaignStep.action == "handoff")
            {
                ShowHomeQuestSummary();
                StartCoroutine(DockAtHome(CampaignStep, Array.Find(world.GetComponentsInChildren<RectTransform>(true), item => item.name == "FutureHomeStation")));
            }
            else ShowNoraMenu();
        }

        private void ShowNoraMenu()
        {
            ShowHomeQuestSummary();
            showingNoraMenu = true;
            DLWMarketUi.SetAnchors(next.image.rectTransform, new Vector2(.045f,.20f), new Vector2(.955f,.27f));
            DLWMarketUi.SetAnchors(truth.image.rectTransform, new Vector2(.045f,.12f), new Vector2(.955f,.19f));
            DLWMarketUi.SetAnchors(lie.image.rectTransform, new Vector2(.045f,.04f), new Vector2(.955f,.11f));
            dialogue.text = "Я Нора, воспитательница. Если впервые у нас, спрашивай. Когда дети вернутся к ужину, у меня будет меньше времени.";
            NoraOption(next, "Что такое Дом будущего?", () => ShowNoraAnswer(
                "home", "Здесь дети живут, учатся и ждут, когда у них появится семья. Иногда им нужен человек, который просто придёт ещё раз и сдержит обещание."), UnreadNoraMarker("home"));
            NoraOption(truth, "Как устроена опека?", () => ShowNoraAnswer(
                "guardianship", "Сначала познакомься с ребёнком. Потом выбери взрослого опекуна из своего рода и проверь, есть ли для ребёнка место в Сотах. Нэя поможет с оформлением во вкладке «Опека»."), UnreadNoraMarker("guardianship"));
            NoraOption(lie, "Задания", ShowNoraJobs);
        }

        private string UnreadNoraMarker(string topic) =>
            CampaignKey != null && PlayerPrefs.GetInt(CampaignKey + ".nora." + topic, 0) == 0 ? "?" : "";

        private void MarkNoraTopicRead(string topic)
        {
            if (UnreadNoraMarker(topic) == "") return;
            PlayerPrefs.SetInt(CampaignKey + ".nora." + topic, 1);
            PlayerPrefs.Save();
        }

        private void ShowNoraAnswer(string topic, string answer)
        {
            MarkNoraTopicRead(topic);
            showingNoraMenu = false;
            dialogue.text = answer;
            truth.gameObject.SetActive(false);
            lie.gameObject.SetActive(false);
            NoraOption(next, "Вернуться к вопросам", ShowNoraMenu);
        }

        private void ShowNoraJobs()
        {
            ShowHomeQuestSummary();
            NoraOption(next, "Назад", ShowNoraMenu);
            if (HomeQuestAvailable && CampaignStep.action != "handoff")
            {
                dialogue.text = "Выбери задание, о котором хочешь поговорить.";
                NoraOption(truth, "Пропавший ребёнок", () =>
                {
                    DLWMarketUi.SetAnchors(next.image.rectTransform, new Vector2(.52f,.06f), new Vector2(.955f,.22f));
                    DLWMarketUi.SetAnchors(truth.image.rectTransform, new Vector2(.045f,.06f), new Vector2(.49f,.22f));
                    DLWMarketUi.SetAnchors(lie.image.rectTransform, new Vector2(.52f,.06f), new Vector2(.955f,.22f));
                    next.onClick.RemoveAllListeners();
                    next.onClick.AddListener(Advance);
                    truth.onClick.RemoveAllListeners();
                    truth.onClick.AddListener(() => Choose("truth", campaign.truth));
                    lie.onClick.RemoveAllListeners();
                    lie.onClick.AddListener(() => Choose("lie", campaign.lie));
                    OpenDialogue(CampaignStep);
                });
            }
        }

        private static void NoraOption(Button button, string caption, UnityEngine.Events.UnityAction action, string marker = "")
        {
            button.gameObject.SetActive(true);
            button.GetComponentInChildren<TMP_Text>(true).text = caption;
            SetAnswerMarker(button, caption == "Пропавший ребёнок" ? "!" : marker);
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
            DLWStationClickSound.Bind(button);
            button.GetComponentInParent<DLWRadaMobileDialogue>()?.ApplyChoices();
        }
        private const float AnswerMarkerGutter = 54f;
        private const string ActiveQuestMarker = "active-quest";
        private const string ActiveWorkMarker = "active-work";

        private static void SetAnswerMarker(Button button, string marker)
        {
            var badge = button.transform.Find("AnswerMarker")?.GetComponent<TMP_Text>();
            if (badge == null && marker.Length == 0)
            {
                DLWStationNpcDialogueTemplate.ApplyChoice(button, marker);
                return;
            }
            if (badge == null)
            {
                badge = DLWObjectWindowUi.Label(button.transform, "AnswerMarker", "", 54,
                    new Vector2(1f, 0f), new Vector2(1f, 1f));
                badge.rectTransform.offsetMin = new Vector2(6f, 0f);
                badge.rectTransform.offsetMax = new Vector2(AnswerMarkerGutter, 0f);
                badge.enableAutoSizing = true;
                badge.fontSizeMin = 24f;
                badge.fontSizeMax = 54f;
                badge.alignment = TextAlignmentOptions.Center;
                badge.raycastTarget = false;
                badge.fontStyle = FontStyles.Bold;
            }
            bool exclamation = marker == "!";
            badge.text = exclamation ? "" : marker is ActiveQuestMarker or ActiveWorkMarker ? "?" : marker;
            badge.color = marker switch
            {
                ActiveWorkMarker => DLWObjectActionRuntime.WorkMarkerColor,
                "!" or ActiveQuestMarker => new Color(1f,.78f,.3f),
                _ => new Color(.44f,.86f,.94f)
            };
            var glyph = badge.transform.Find("ExclamationIcon");
            if (exclamation && glyph == null)
            {
                var icon = DLWPhoneHudStyle.Icon(badge.rectTransform, "quest-available", badge.color,
                    50f, 0f, "ExclamationIcon");
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = icon.rectTransform.pivot = new Vector2(.5f,.5f);
                glyph = icon.transform;
            }
            if (glyph != null) glyph.gameObject.SetActive(exclamation);
            bool visible = marker.Length != 0;
            badge.gameObject.SetActive(visible);
            var rect = (RectTransform)button.transform;
            Vector2 offset = rect.offsetMax;
            offset.x = visible ? -AnswerMarkerGutter : 0f;
            rect.offsetMax = offset;
            DLWStationNpcDialogueTemplate.ApplyChoice(button, marker);
        }

        private void ShowHomeQuestSummary()
        {
            showingNoraMenu = false;
            Step introduction = campaign.steps[0];
            portrait.sprite = ProfileAvatarBuilderCatalog.GetPortraitSprite(introduction.portrait);
            speakerName.text = introduction.name;
            speakerRole.text = "Воспитательница Дома будущего";
            dialogue.text = Completed ? "Пропавший ребёнок · завершено" :
                Started ? Objective : "На этой станции сейчас нет доступных заданий.";
            next.gameObject.SetActive(false);
            truth.gameObject.SetActive(false);
            lie.gameObject.SetActive(false);
        }

        internal const string BlindBeaconStationId = "DerelictHabitat_3";
        internal const string AsyaRangeContainerId = "AsyaRangeContainer";
        private RectTransform asyaContainerTarget;
        private AsyaContainerHover asyaContainerVisual;
        private bool pullingAsyaContainer;
        internal const string AsyaWorkshopStationId = "SlumsHive03";
        internal static int AsyaRangeStage => DLWPlayerShipHangarService.AsyaRangeStage;
        internal static string AsyaRangeTargetId => AsyaRangeStage switch
        {
            0 or 2 => AsyaWorkshopStationId,
            1 => IsAsyaCollectorActive ? AsyaRangeContainerId : AsyaWorkshopStationId,
            _ => null
        };
        internal static string AsyaRangeObjective => AsyaRangeStage == 1 && !IsAsyaCollectorActive
            ? GameLocalization.Text("dlw.slums.asya_range.boarding")
            : AsyaRangeStage is >= 1 and <= 3
                ? GameLocalization.Text("dlw.slums.asya_range.objective_" + AsyaRangeStage) : "";

        private void InstallAsyaRangeTarget()
        {
            var target = new GameObject(AsyaRangeContainerId, typeof(RectTransform)).GetComponent<RectTransform>();
            target.SetParent(world, false);
            target.anchorMin = target.anchorMax = target.pivot = new Vector2(.5f,.5f);
            target.sizeDelta = new Vector2(157.5f,157.5f);
            var item = new GameObject("FloatingContainer", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            item.rectTransform.SetParent(target, false);
            item.rectTransform.sizeDelta = target.sizeDelta;
            asyaContainerTarget = target;
            asyaContainerVisual = item.gameObject.AddComponent<AsyaContainerHover>();
            item.sprite = global::DownloadedResources.Load<Sprite>(DLWSalvageInventoryState.AsyaRangeContainerIconPath);
            item.preserveAspect = true;
            item.raycastTarget = false;
            DLWNavigationTarget.Attach(target, GameLocalization.Text("dlw.slums.asya_range.container"), 280f);
            bool Near() => AsyaRangeStage == 1 && IsAsyaCollectorActive && capsule != null &&
                Vector2.Distance(capsule.CurrentPosition, target.anchoredPosition) <= 620f;
            DLWObjectActionRuntime.CreateWorldAction(ui, () => target, GameLocalization.Text("dlw.slums.asya_range.container"),
                () => OpenAsyaRangeWindow(ui, "collect_asya_range", "pickup"), Near,
                GameLocalization.Text("dlw.slums.asya_range.container_description"), "quest-active");
            StartCoroutine(UpdateTarget());

            IEnumerator UpdateTarget()
            {
                while (target != null)
                {
                    bool active = pullingAsyaContainer || AsyaRangeStage == 1 && IsAsyaCollectorActive;
                    if (active && !pullingAsyaContainer) target.anchoredPosition = DLWPlayerShipHangarService.AsyaRangeTarget;
                    target.gameObject.SetActive(active);
                    yield return new WaitForSecondsRealtime(.25f);
                }
            }
        }

        private IEnumerator PullAsyaContainer()
        {
            if (asyaContainerTarget == null || asyaContainerVisual == null || capsule == null) yield break;
            pullingAsyaContainer = true;
            var art = (RectTransform)asyaContainerVisual.transform;
            asyaContainerVisual.enabled = false;
            asyaContainerTarget.gameObject.SetActive(true);
            var beam = new GameObject("ContainerTractorBeam", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            beam.rectTransform.SetParent(world, false);
            beam.rectTransform.SetSiblingIndex(asyaContainerTarget.GetSiblingIndex());
            beam.rectTransform.pivot = new Vector2(.5f, 0f);
            beam.color = new Color(.32f,.89f,1f,.65f);
            beam.raycastTarget = false;
            DLWGameplayModalGuard.HoldFlight(beam.gameObject);
            Vector2 start = asyaContainerTarget.anchoredPosition;
            float began = Time.unscaledTime;
            while (capsule != null && asyaContainerTarget != null && Time.unscaledTime - began < .65f)
            {
                float progress = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - began) / .65f);
                Vector2 ship = capsule.CurrentPosition;
                Vector2 position = Vector2.Lerp(start, ship, progress);
                asyaContainerTarget.anchoredPosition = position;
                art.localScale = Vector3.one * Mathf.Lerp(1f, .12f, progress);
                Vector2 direction = ship - position;
                beam.rectTransform.anchoredPosition = position;
                beam.rectTransform.sizeDelta = new Vector2(10f, direction.magnitude);
                beam.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-direction.x, direction.y) * Mathf.Rad2Deg);
                yield return null;
            }
            beam.gameObject.SetActive(false);
            Destroy(beam.gameObject);
            pullingAsyaContainer = false;
            if (asyaContainerTarget != null) asyaContainerTarget.gameObject.SetActive(false);
            if (asyaContainerVisual != null)
            {
                art.localScale = Vector3.one;
                asyaContainerVisual.enabled = true;
            }
        }

        private sealed class AsyaContainerHover : MonoBehaviour
        {
            private RectTransform item;

            private void Awake() => item = (RectTransform)transform;

            private void Update()
            {
                float phase = Time.unscaledTime * 1.8f;
                item.anchoredPosition = new Vector2(0f, Mathf.Sin(phase) * 14f);
                item.localRotation = Quaternion.Euler(0f, 0f, Mathf.Cos(phase) * 3f);
            }
        }

        private static bool IsAsyaCollectorActive =>
            DLWPlayerShipHangarService.ActiveShip?.instanceId == "asya-collector-" + DLWOnlineCharacterRosterService.ActiveCharacterId;

        internal const string CollectorQuestLocked = "asya-collector-quest-locked";

        internal static bool BlockCollectorQuestAcceptance()
        {
            if (!IsAsyaCollectorActive) return false;
            ShowCollectorQuestLock();
            return true;
        }

        internal static void ShowCollectorQuestLock() =>
            DLWScrapPickupFeed.ReportNotice(GameLocalization.Text("dlw.slums.asya_range.quest_locked"));

        private const float AsyaRepairThreshold = .15f;
        private RectTransform asyaRepairDestination;
        private Func<bool> enterAsyaRepair;
        private bool asyaRepairOpened;
        private float nextAsyaRepairCheck;

        private static bool AsyaCollectorNeedsRepair(DLWPlayerShipSlotRecord ship, DLWPlayerShipDefinition definition) =>
            ship != null && definition != null && ship.health <= definition.MaximumHealth * AsyaRepairThreshold;

        private void UpdateAsyaRepairReturn()
        {
            if (!slums || asyaRepairDestination == null || Time.unscaledTime < nextAsyaRepairCheck) return;
            nextAsyaRepairCheck = Time.unscaledTime + .4f;
            var ship = DLWPlayerShipHangarService.ActiveShip;
            if (!IsAsyaCollectorActive || !AsyaCollectorNeedsRepair(ship,DLWPlayerShipCatalog.Find(ship?.definitionId)))
            {
                asyaRepairOpened = false;
                return;
            }
            if (asyaRepairOpened || !capsule.isActiveAndEnabled || capsule.IsMovementLocked ||
                DLWOnlineWorldRuntime.IsObservingContract || DLWGameplayModalGuard.HasVisibleModal || storyDock != null) return;
            if (enterAsyaRepair?.Invoke() == true)
            {
                asyaRepairOpened = true;
                return;
            }
            string destination = SlumsStationTitle(AsyaWorkshopStationId);
            if (!capsule.IsAutoNavigating || capsule.NavigationTargetName != destination)
                capsule.NavigateTo(asyaRepairDestination,destination,600f);
        }

        private void ShowAsyaRange()
        {
            var parent = slumsStationWindow;
            if (parent == null) return;
            switch (AsyaRangeStage)
            {
                case 0: OpenAsyaRangeWindow(parent, "start_asya_range", "offer"); break;
                case 1:
                    if (IsAsyaCollectorActive) OpenAsyaRangeWindow(parent, null, "objective_1");
                    else ShowAsyaWorkshop(2);
                    break;
                case 2: OpenAsyaRangeWindow(parent, "finish_asya_range", "return"); break;
                case 3: ShowSlumsConversation(); break;
                default: OpenAsyaRangeWindow(parent, null, "locked"); break;
            }
        }

        private void OpenAsyaRangeWindow(RectTransform parent, string operation, string page)
        {
            if (parent == null || parent.Find("AsyaRangeQuest") != null) return;
            RectTransform panel = null;
            void Close()
            {
                if (panel == null) return;
                panel.gameObject.SetActive(false);
                Destroy(panel.gameObject);
            }
            panel = FullStationOverlay(parent, "AsyaRangeQuest", GameLocalization.Text("dlw.slums.asya_range.title"), Close);
            DLWObjectWindowUi.CenterStationTitle(panel);
            DLWGameplayModalGuard.HoldFlight(panel.gameObject);
            var message = DLWObjectWindowUi.Label(panel, "Dialogue", GameLocalization.Text("dlw.slums.asya_range." + page),
                41f, new Vector2(.10f,.34f), new Vector2(.90f,.84f));
            message.alignment = TextAlignmentOptions.Center;
            if (operation == null) return;
            var notice = DLWObjectWindowUi.Label(panel, "Status", "", 28f, new Vector2(.08f,.20f), new Vector2(.92f,.31f));
            notice.alignment = TextAlignmentOptions.Center;
            Button button = null;
            button = CompactWorkButton(panel, "AsyaRangeAction", GameLocalization.Text("dlw.slums.asya_range.action_" + page),
                RunAction, .5f, .075f, .55f, .11f, fontSize: 40f, minimumWidth: 340f);
            var label = button.GetComponentInChildren<TMP_Text>(true);
            label.fontStyle = FontStyles.Bold;
            label.color = new Color(1f,.78f,.30f);

            void RunAction()
            {
                if (operation == "start_asya_range" && BlockCollectorQuestAcceptance()) return;
                button.interactable = false;
                if (DLWOnlineWorldRuntime.TryAsyaRangeAction(operation, (success, _, error) =>
                {
                    if (panel == null || !panel.gameObject.activeInHierarchy) return;
                    if (!success)
                    {
                        notice.text = GameLocalization.Text(error switch
                        {
                            CollectorQuestLocked => "dlw.slums.asya_range.quest_locked",
                            "cargo-full" => "dlw.slums.asya_range.cargo_full",
                            _ => "dlw.slums.quest.retry"
                        });
                        button.interactable = true;
                        return;
                    }
                    if (operation == "start_asya_range")
                    {
                        message.text = GameLocalization.Text("dlw.slums.asya_range.departure_hangar");
                        button.onClick.RemoveAllListeners();
                        button.onClick.AddListener(() => { Close(); ShowAsyaWorkshop(2); });
                        button.GetComponentInChildren<TMP_Text>(true).text = GameLocalization.Text("dlw.slums.workshop.hangar");
                        button.interactable = true;
                        return;
                    }
                    if (operation == "finish_asya_range")
                    {
                        var heading = panel.Find("Title")?.GetComponent<TMP_Text>();
                        if (heading != null) heading.text = GameLocalization.Text("dlw.slums.asya_range.completed");
                        message.text = AsyaRangeObjective;
                        button.onClick.RemoveAllListeners();
                        button.onClick.AddListener(() => { Close(); ShowSlumsConversation(); });
                        button.GetComponentInChildren<TMP_Text>(true).text = GameLocalization.Text("common.continue");
                        button.interactable = true;
                        var clip = global::DownloadedResources.Load<AudioClip>("DynastyLegacy/quest_completion");
                        if (clip != null && (AppSettings.I == null || AppSettings.I.SoundEnabled))
                            panel.gameObject.AddComponent<AudioSource>().PlayOneShot(clip);
                        return;
                    }
                    Close();
                    if (operation == "collect_asya_range") StartCoroutine(PullAsyaContainer());
                })) return;
                notice.text = GameLocalization.Text("dlw.slums.quest.retry");
                button.interactable = true;
            }
        }
        internal const string OldSignBuyerStation = "DerelictHabitat_1";
        private const string OldSignSellerStation = "ThievesGuildStation";
        private static string oldSignCharacter, oldSignSession;
        private static int oldSignStage = -1;
        private static int oldSignSolars, oldSignReputation, oldSignAdSolars, oldSignAdReputation;
        private static bool oldSignRewardPending, oldSignAdVerified;
        private static int oldSignRequestSerial;
        private bool oldSignWriting;
        internal static int OldSignStage => oldSignCharacter == DLWOnlineCharacterRosterService.ActiveCharacterId &&
            oldSignSession == ProfileService.GetCurrentSessionToken() ? oldSignStage : -1;
        internal static string OldSignStation => OldSignStage switch
        {
            0 or 3 => BlindBeaconStationId,
            4 when oldSignRewardPending => BlindBeaconStationId,
            1 => OldSignBuyerStation,
            2 => OldSignSellerStation,
            _ => null
        };
        internal static string OldSignObjective => OldSignStage is >= 1 and <= 4
            ? GameLocalization.Text("dlw.slums.old_sign.objective_" + OldSignStage) : "";

        [Serializable] private sealed class OldSignRequest { public string characterId, operation; }
        [Serializable] private sealed class OldSignResponse
        {
            public bool success, rewardPending, adVerified;
            public int stage, rewardSolars, rewardReputation, adRewardSolars, adRewardReputation;
            public string error, adTicket;
        }

        private IEnumerator RefreshOldSign()
        {
            while (true)
            {
                if (!oldSignWriting) yield return SendOldSign("status", _ =>
                {
                    if (slumsStationWindow != null && slumsStationWindow.name == "BlindBeaconWindow" &&
                        next != null && next.GetComponentInChildren<TMP_Text>(true)?.text == GameLocalization.Text("dlw.slums.ui.jobs"))
                        SetAnswerMarker(next, SlumsQuestMarker(BlindBeaconStationId));
                });
                yield return new WaitForSecondsRealtime(5f);
            }
        }

        private static IEnumerator SendOldSign(string operation, Action<OldSignResponse> completed)
        {
            string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            string session = ProfileService.GetCurrentSessionToken();
            if (string.IsNullOrEmpty(character) || string.IsNullOrEmpty(session)) { completed?.Invoke(null); yield break; }
            if (operation == "accept" && BlockCollectorQuestAcceptance())
            {
                completed?.Invoke(new OldSignResponse { error = CollectorQuestLocked });
                yield break;
            }
            int serial = ++oldSignRequestSerial;
            using var request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                "/dynasty/world/characters/slums-old-sign"), "POST");
            request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(
                new OldSignRequest { characterId = character, operation = operation })));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, session);
            request.timeout = 8;
            yield return request.SendWebRequest();
            if (character != DLWOnlineCharacterRosterService.ActiveCharacterId || session != ProfileService.GetCurrentSessionToken())
            { completed?.Invoke(null); yield break; }
            OldSignResponse response = null;
            try { response = JsonUtility.FromJson<OldSignResponse>(request.downloadHandler.text); }
            catch (ArgumentException) { }
            if (response?.success == true && serial == oldSignRequestSerial)
            {
                oldSignCharacter = character;
                oldSignSession = session;
                oldSignStage = response.stage;
                if (operation is "claim" or "report") DLWScrapPickupFeed.RefreshSlumsReputation();
                oldSignSolars = response.rewardSolars;
                oldSignReputation = response.rewardReputation;
                oldSignAdSolars = response.adRewardSolars;
                oldSignAdReputation = response.adRewardReputation;
                oldSignRewardPending = response.rewardPending;
                oldSignAdVerified = response.adVerified;
            }
            completed?.Invoke(response);
        }

        internal void OpenOldSign(RectTransform parent, string station, Action closed = null)
        {
            int stage = OldSignStage;
            if (parent == null || parent.Find("OldSignQuest") != null || station != OldSignStation) return;
            if (stage == 4)
            {
                OpenOldSignReward(parent, closed);
                return;
            }
            string operation = stage switch { 0 => "accept", 1 => "buyer", 2 => "seller", _ => "report" };
            RectTransform panel = null;
            void Close()
            {
                if (panel == null) return;
                panel.gameObject.SetActive(false);
                Destroy(panel.gameObject);
                closed?.Invoke();
            }
            panel = FullStationOverlay(parent, "OldSignQuest", GameLocalization.Text("dlw.slums.old_sign.title"), Close);
            DLWObjectWindowUi.CenterStationTitle(panel);
            DLWGameplayModalGuard.HoldFlight(panel.gameObject);
            var line = DLWObjectWindowUi.Label(panel, "QuestDialogue", GameLocalization.Text("dlw.slums.old_sign." + operation),
                40f, new Vector2(.10f,.41f), new Vector2(.90f,.82f));
            line.alignment = TextAlignmentOptions.Center;
            line.textWrappingMode = TextWrappingModes.Normal;
            var reward = new GameObject("TradeUnlock", typeof(RectTransform)).GetComponent<RectTransform>();
            reward.SetParent(panel, false);
            DLWMarketUi.SetAnchors(reward, new Vector2(.10f,.23f), new Vector2(.90f,.41f));
            AddRewardValueRow(reward, "Solars", 0f, .19f, global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath),
                oldSignSolars.ToString(), new Color(1f,.78f,.30f), 76f);
            AddRewardValueRow(reward, "Reputation", .19f, .36f, global::DownloadedResources.Load<Sprite>(SlumsReputationIconPath),
                $"+{oldSignReputation}", DLWObjectActionRuntime.WorkMarkerColor, 76f);
            AddRewardValueRow(reward, "Trade", .36f, 1f, global::DownloadedResources.Load<Sprite>("DynastyLegacy/SkillIcons/trade"),
                GameLocalization.Format("dlw.slums.old_sign.unlock", GameLocalization.Text("dlw.professions.skill.trade")),
                new Color(1f,.78f,.30f), 82f);
            reward.gameObject.SetActive(stage == 0 || stage == 3);
            var notice = DLWObjectWindowUi.Label(panel, "Notice", "", 27f,
                new Vector2(.10f,.15f), new Vector2(.90f,.23f));
            notice.alignment = TextAlignmentOptions.Center;
            Button action = null;
            TMP_Text actionLabel = null;
            action = CompactWorkButton(panel, "QuestAction", GameLocalization.Text(stage == 0
                ? "dlw.slums.quest.accept" : "dlw.slums.old_sign.action_" + operation),
                () => StartCoroutine(Advance()), .5f, .04f, .56f, .10f, fontSize: 38f, minimumWidth: 365f);
            actionLabel = action.GetComponentInChildren<TMP_Text>(true);
            actionLabel.color = new Color(1f,.78f,.30f);
            actionLabel.fontStyle = FontStyles.Bold;

            IEnumerator Advance()
            {
                if (oldSignWriting) yield break;
                oldSignWriting = true;
                action.interactable = false;
                OldSignResponse response = null;
                try { yield return SendOldSign(operation, result => response = result); }
                finally { oldSignWriting = false; }
                if (response?.success == true && response.stage == 4)
                    StartCoroutine(DLWOnlineCharacterRosterService.Refresh(null));
                if (panel == null || !panel.gameObject.activeInHierarchy) yield break;
                if (response?.success != true)
                {
                    notice.text = GameLocalization.Text(response?.error == CollectorQuestLocked
                        ? "dlw.slums.asya_range.quest_locked" : "dlw.slums.quest.retry");
                    action.interactable = true;
                    yield break;
                }
                if (response.stage != 4) { PlayQuestSound(); Close(); yield break; }
                if (response.rewardPending)
                {
                    panel.gameObject.SetActive(false);
                    Destroy(panel.gameObject);
                    OpenOldSignReward(parent, closed, playCompletionSound: true);
                    yield break;
                }
                line.text = GameLocalization.Text("dlw.slums.old_sign.objective_4");
                actionLabel.text = GameLocalization.Text("common.continue");
                action.onClick.RemoveAllListeners();
                action.onClick.AddListener(Close);
                DLWStationClickSound.Bind(action);
                action.interactable = true;
                var clip = global::DownloadedResources.Load<AudioClip>("DynastyLegacy/quest_completion");
                if (clip != null && (AppSettings.I == null || AppSettings.I.SoundEnabled))
                    panel.gameObject.AddComponent<AudioSource>().PlayOneShot(clip);
            }
        }

        private void OpenOldSignReward(RectTransform parent, Action closed, bool playCompletionSound = false)
        {
            if (parent == null || parent.Find("OldSignReward") != null || OldSignStage != 4 || !oldSignRewardPending) return;
            string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            string session = ProfileService.GetCurrentSessionToken();
            var panel = FullStationOverlay(parent, "OldSignReward",
                GameLocalization.Format("dlw.slums.old_sign.reward_title", GameLocalization.Text("dlw.slums.old_sign.title")), null);
            DLWObjectWindowUi.CenterStationTitle(panel);
            DLWGameplayModalGuard.HoldFlight(panel.gameObject);
            if (playCompletionSound && (AppSettings.I == null || AppSettings.I.SoundEnabled))
            {
                var clip = global::DownloadedResources.Load<AudioClip>("DynastyLegacy/quest_completion");
                if (clip != null) panel.gameObject.AddComponent<AudioSource>().PlayOneShot(clip);
            }

            var unlock = new GameObject("TradeUnlocked", typeof(RectTransform)).GetComponent<RectTransform>();
            unlock.SetParent(panel, false);
            DLWMarketUi.SetAnchors(unlock, new Vector2(.12f,.80f), new Vector2(.88f,.91f));
            AddRewardValueRow(unlock, "Trade", 0f, 1f, global::DownloadedResources.Load<Sprite>("DynastyLegacy/SkillIcons/trade"),
                GameLocalization.Format("dlw.slums.old_sign.unlocked", GameLocalization.Text("dlw.professions.skill.trade")),
                new Color(1f,.78f,.30f), 72f);
            var status = DLWObjectWindowUi.Label(panel, "Status", "", 28f, new Vector2(.08f,.02f), new Vector2(.92f,.085f));
            status.alignment = TextAlignmentOptions.Center;
            var standard = AddBlock("StandardReward", .46f, .79f);
            var advertising = AddBlock("AdPreview", .10f, .43f);
            var boosted = AddBlock("AdReward", .21f, .75f);
            AddValues(standard, "dlw.slums.work.reward_standard", oldSignSolars, oldSignReputation, .41f, .73f, .74f, .96f);
            AddValues(advertising, "dlw.spy.reward.ad", oldSignAdSolars, oldSignAdReputation, .07f, .38f, .39f, .56f);
            AddValues(boosted, "dlw.slums.work.reward_ad", oldSignAdSolars, oldSignAdReputation, .40f, .72f, .73f, .94f);
            bool busy = false;
            float verifyUntil = 0f;
            Button claim = null, ad = null, claimBoosted = null;
            claim = MakeClaim(standard, "Claim", .34f);
            claimBoosted = MakeClaim(boosted, "ClaimBoosted", .25f);
            ad = CompactWorkButton(advertising, "WatchAd", GameLocalization.Text("dlw.spy.reward.watch"),
                () => StartCoroutine(Watch()), .5f, .59f, .72f, .33f, fontSize: 42f, minimumWidth: 560f);
            AddRewardedVideoButtonIcon(ad);
            RefreshButtons();
            StartCoroutine(RefreshReward());

            bool IsCurrent() => panel != null && panel.gameObject.activeInHierarchy &&
                character == DLWOnlineCharacterRosterService.ActiveCharacterId && session == ProfileService.GetCurrentSessionToken();

            void Close()
            {
                panel.gameObject.SetActive(false);
                Destroy(panel.gameObject);
                closed?.Invoke();
            }

            RectTransform AddBlock(string name, float bottom, float top)
            {
                var block = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                block.transform.SetParent(panel, false);
                DLWMarketUi.SetAnchors(block.rectTransform, new Vector2(.10f,bottom), new Vector2(.90f,top));
                DLWPhoneHudStyle.GlassPanel(block, 20f);
                return block.rectTransform;
            }

            void AddValues(RectTransform block, string caption, int solars, int reputation,
                float rowBottom, float rowTop, float labelBottom, float labelTop)
            {
                var label = DLWObjectWindowUi.Label(block, "Caption", GameLocalization.Text(caption), 37f,
                    new Vector2(.05f,labelBottom), new Vector2(.95f,labelTop));
                label.alignment = TextAlignmentOptions.Center;
                label.fontStyle = FontStyles.Bold;
                var row = new GameObject("Values", typeof(RectTransform)).GetComponent<RectTransform>();
                row.SetParent(block, false);
                DLWMarketUi.SetAnchors(row, new Vector2(.08f,rowBottom), new Vector2(.92f,rowTop));
                AddRewardValueRow(row, "Solars", .02f, .50f, global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath),
                    solars.ToString(), new Color(1f,.78f,.30f), 82f);
                AddRewardValueRow(row, "Reputation", .50f, .98f, global::DownloadedResources.Load<Sprite>(SlumsReputationIconPath),
                    $"+{reputation}", DLWObjectActionRuntime.WorkMarkerColor, 82f);
            }

            Button MakeClaim(RectTransform block, string name, float height)
            {
                var button = CompactWorkButton(block, name, GameLocalization.Text("dlw.slums.work.claim"),
                    () => StartCoroutine(Claim()), .5f, .07f, .50f, height, fontSize: 42f, minimumWidth: 350f);
                var label = button.GetComponentInChildren<TMP_Text>(true);
                label.color = new Color(1f,.82f,.35f);
                label.fontStyle = FontStyles.Bold;
                return button;
            }

            void RefreshButtons()
            {
                if (oldSignAdVerified && verifyUntil > 0f)
                {
                    verifyUntil = 0f;
                    status.text = "";
                }
                else if (verifyUntil > 0f && Time.unscaledTime >= verifyUntil)
                {
                    verifyUntil = 0f;
                    status.text = GameLocalization.Text("dlw.slums.work.ad_pending");
                }
                standard.gameObject.SetActive(!oldSignAdVerified);
                advertising.gameObject.SetActive(!oldSignAdVerified && oldSignAdSolars > oldSignSolars);
                boosted.gameObject.SetActive(oldSignAdVerified);
                claim.interactable = !busy && verifyUntil == 0f;
                claimBoosted.interactable = !busy;
                ad.interactable = claim.interactable && MonetizationService.Ensure().CanShowSemWorkRewardedAd();
            }

            IEnumerator RefreshReward()
            {
                var interval = new WaitForSecondsRealtime(.25f);
                while (IsCurrent())
                {
                    if (!oldSignRewardPending && !busy) { Close(); yield break; }
                    RefreshButtons();
                    yield return interval;
                }
            }

            IEnumerator Watch()
            {
                if (busy || oldSignWriting || !ad.interactable) yield break;
                busy = true;
                RefreshButtons();
                OldSignResponse response = null;
                oldSignWriting = true;
                try { yield return SendOldSign("prepare_ad", value => response = value); }
                finally { oldSignWriting = false; }
                if (!IsCurrent()) yield break;
                RewardedAdResult? result = null;
                if (response?.success == true && !string.IsNullOrEmpty(response.adTicket))
                {
                    MonetizationService.Ensure().ShowSemWorkRewardedAd(response.adTicket, value => result = value);
                    yield return new WaitUntil(() => result.HasValue || !IsCurrent());
                }
                if (!IsCurrent()) yield break;
                if (result?.IsCompleted == true) verifyUntil = Time.unscaledTime + 30f;
                status.text = GameLocalization.Text(verifyUntil > 0f
                    ? "dlw.spy.reward.verifying" : "dlw.slums.work.ad_unavailable");
                busy = false;
                RefreshButtons();
            }

            IEnumerator Claim()
            {
                if (busy || oldSignWriting || verifyUntil > 0f) yield break;
                busy = oldSignWriting = true;
                RefreshButtons();
                OldSignResponse response = null;
                try { yield return SendOldSign("claim", value => response = value); }
                finally { oldSignWriting = false; }
                if (!IsCurrent()) yield break;
                if (response?.success == true && !response.rewardPending)
                {
                    StartCoroutine(DLWOnlineCharacterRosterService.Refresh(null));
                    Close();
                    yield break;
                }
                busy = false;
                status.text = GameLocalization.Text("dlw.slums.quest.retry");
                RefreshButtons();
            }
        }
        internal const string PersonalHangarStationId = "DerelictHabitat_2";
        internal const int HangarReputationRequired = 100;

        internal static string SlumsStationLore(string station) => station switch
        {
            "DerelictHabitat_1" => DLWCrewTavernRuntime.LastLightLore,
            BlindBeaconStationId => GameLocalization.Text("dlw.slums.info.beacon_lore"),
            PersonalHangarStationId => GameLocalization.Text("dlw.slums.info.airlock_lore"),
            "SlumsHive01" => GameLocalization.Text("dlw.slums.ui.warm_lore"),
            "SlumsHive02" => GameLocalization.Text("dlw.slums.ui.dock_lore"),
            "SlumsHive03" => GameLocalization.Text("dlw.slums.ui.tower_lore"),
            "SpyGuildStation" => GameLocalization.Text("dlw.slums.ui.spy_lore"),
            _ => GameLocalization.Text("dlw.slums.ui.thief_lore")
        };

        private void InstallSlumsConversations()
        {
            foreach (string id in new[] { "SlumsHive01", "SlumsHive02", "SlumsHive03", "SpyGuildStation", "ThievesGuildStation" })
            {
                Step resident = Array.Find(campaign.steps, item => item.station == id);
                if(id=="SpyGuildStation")resident=new Step{scene="DLW_ShadowsQuarter",station=id,name="Лев Ордан",portrait="male_18"};
                if(id=="ThievesGuildStation")resident=new Step{scene="DLW_ShadowsQuarter",station=id,name="Мира Севин",portrait="female_17"};
                RectTransform target = Array.Find(world.GetComponentsInChildren<RectTransform>(true), item => item.name == id);
                if (resident == null || target == null) continue;
                bool Near() => capsule != null && !DLWOnlineWorldRuntime.IsObservingContract &&
                    Vector2.Distance(capsule.CurrentPosition, world.InverseTransformPoint(target.position)) <= 760f;
                void Visit() => EnterStation(false);
                bool EnterStation(bool housing, bool letters = false, bool work = false, bool quests = false,
                    bool repair = false, bool miran = false)
                {
                    if (!Near()) return false;
                    Step step = CampaignStep?.station == id && (string.IsNullOrEmpty(CampaignStep.npcId) || id.StartsWith("SlumsHive",StringComparison.Ordinal)) ? CampaignStep : resident;
                    var dock = DLWStationEntryRuntime.Get(target);
                    if (dock.Begin(capsule, target, world, null, () =>
                    {
                        OpenSlumsStation(step, housing && !letters);
                        if (id == "SlumsHive01" && FirstStepPending) ShowSlumsIntroCompleted(firstStep: true);
                        if (letters) ShowLetters();
                        if (quests && (id=="SpyGuildStation" || id==OldSignSellerStation))
                        {
                            // The world shortcut opens the quest, not the guild host.
                            if(!FirstStepPending && SlumsProgress<FamilyStart && CampaignStep?.station==id)
                                OpenSector34Introduction();
                            else ShowSlumsJobs();
                        }
                        else if (quests)
                        {
                            ShowSlumsConversation();
                            if (window != null && window.GetComponent<DLWSlumsDialogueStandard>() is DLWSlumsDialogueStandard hub)
                                hub.InvokeQuests();
                            else ShowSlumsJobs();
                        }
                        if (repair) ShowAsyaWorkshop(inspectAtOpen:true);
                        if (work) ShowSlumsWorkWindow(id, openBoard: true);
                        if (miran) ShowSlumsWorkWindow(id, openProfessions: true);
                    },
                        () => { storyDock = null; LeaveDialogue(); }))
                    {
                        storyDock = dock;
                        if (id == "SlumsHive01") target.GetComponent<DLWFirstHiveQuestContour>()?.StopForCurrentCharacter();
                        return true;
                    }
                    return false;
                }
                if (id == AsyaWorkshopStationId)
                {
                    asyaRepairDestination = target;
                    enterAsyaRepair = () => EnterStation(false,repair:true);
                }

                DLWNavigationTarget.Attach(target, SlumsStationTitle(id), 600f, SlumsStationLore(id));
                if (!id.StartsWith("SlumsHive", StringComparison.Ordinal))
                {
                    Button guildAction = DLWObjectActionRuntime.CreateWorldAction(ui, () => target,
                        SlumsStationTitle(id), Visit, Near, SlumsStationLore(id));
                    bool spyGuild = id == DLWSpyContracts.GuildStationId;
                    void OpenGuildQuests() => EnterStation(false, quests: true);
                    DLWObjectActionRuntime.BindQuests(guildAction.gameObject,
                        () => (spyGuild && DLWSpyContracts.GuildQuestMarker == "!") || SlumsStoryAt(id) && IsNewSlumsQuest,
                        () => id == OldSignStation || (spyGuild && DLWSpyContracts.GuildQuestMarker == "?") || SlumsStoryAt(id) && !IsNewSlumsQuest,
                        spyGuild ? OpenGuildQuests : Visit, OpenGuildQuests);
                    void OpenGuildWork() => EnterStation(false, work: true);
                    if (spyGuild)
                        DLWObjectActionRuntime.BindWorkAction(guildAction, DLWSpyContracts.WorkIconKey,
                            () => DLWSpyContracts.HasStationWork(id), () => DLWSpyContracts.HasDailyStationWork(id), OpenGuildWork);
                    else
                        DLWObjectActionRuntime.TryBindStoryQuest(target, "GuildWork",
                            () => Near() && DLWSpyContracts.HasStationWork(id), Visit,
                            icon: "work-available", description: GameLocalization.Text("dlw.slums.ui.work"));
                    continue;
                }

                Button action = DLWObjectActionRuntime.CreateWorldAction(ui, () => target,
                    SlumsStationTitle(id), Visit, Near, SlumsStationLore(id), "enter");
                if (id == AsyaWorkshopStationId)
                    DLWObjectActionRuntime.TryBindStoryQuest(target, "MiranProfessionQuest",
                        () => Near() && HasActiveMiranQuest(), () => EnterStation(false, miran: true),
                        icon: "quest-active", description: GameLocalization.Text("dlw.slums.miran.quest"));
                DLWObjectActionRuntime.BindQuests(action.gameObject,
                    () => CanOfferNewHome(id) || (SlumsStoryAt(id) && IsNewSlumsQuest) || SemLogisticsMarker(id) == "!" ||
                        (id == AsyaWorkshopStationId && AsyaRangeStage == 0),
                    () => (SlumsStoryAt(id) && !IsNewSlumsQuest) || NewHomeDestination == id ||
                        SemLogisticsMarker(id) == ActiveQuestMarker ||
                        (id == AsyaWorkshopStationId && AsyaRangeStage is 1 or 2),
                    () => EnterStation(false, quests: true),
                    () => EnterStation(false, quests: true));
                BindSlumsWorkHandoffMarker(target, id, Near, Visit);
                DLWObjectActionRuntime.TryBindStoryQuest(target, "StationWork",
                    () => Near() && HasStationWork(id) && !HasDailyStationWork(id), () => EnterStation(false, work: true),
                    icon: "work-available", description: GameLocalization.Text("dlw.slums.ui.work"));
                if (id == "SlumsHive02")
                    DLWObjectActionRuntime.TryBindStoryQuest(target, "StationDailyWork",
                        () => Near() && HasDailyStationWork(id), () => EnterStation(false, work: true),
                        icon: "work-available", description: GameLocalization.Text("dlw.slums.ui.work"),
                        markerColor: DLWObjectActionRuntime.DailyWorkMarkerColor);
                if (id == "SlumsHive01")
                    DLWObjectActionRuntime.TryBindStoryQuest(target, "HousingShortcut", Near,
                        () => EnterStation(true), icon: "need-privacy", description: GameLocalization.Text("dlw.slums.service.housing"));
                else if (id == "SlumsHive02")
                {
                    StartCoroutine(RefreshSemLogisticsMarkers(Near));
                    DLWObjectActionRuntime.TryBindStoryQuest(target, "MailShortcut", Near,
                        () => EnterStation(true), icon: "postal-envelope", description: GameLocalization.Text("dlw.slums.home.mail_storage"));
                    DLWObjectActionRuntime.TryBindStoryQuest(target, "UnreadLetters",
                        () => Near() && ((MailboxService.I?.GetUnreadCount() ?? 0) > 0 ||
                            (NewHomeStage >= 9 && !NewHomeGiftActive && !PlayerPrefs.HasKey(CampaignKey + ".guideLetterRead"))),
                        () => EnterStation(true, letters: true), icon: "quest-available",
                        description: GameLocalization.Text("dlw.mail.unread"));
                }
                else if (id == "SlumsHive03")
                    DLWObjectActionRuntime.TryBindStoryQuest(target, "WorkshopShortcut", Near,
                        () => EnterStation(true), icon: "wrench", description: GameLocalization.Text("dlw.slums.service.repair"));
            }
        }

        private IEnumerator InstallSlumsAnnex(string station, Action open)
        {
            RectTransform target = null;
            for (int frame = 0; frame < 360 && target == null; frame++)
            {
                target = FindStoryTarget(station);
                if (target == null) yield return null;
            }
            if (target == null) yield break;
            bool Near() => capsule != null && !DLWOnlineWorldRuntime.IsObservingContract &&
                Vector2.Distance(capsule.CurrentPosition, world.InverseTransformPoint(target.position)) <= 760f;
            void Visit() => Enter(open);

            void VisitBeaconContact() => Enter(() =>
            {
                open();
                OpenBlindBeaconConversation();
            });

            void Enter(Action show)
            {
                if (!Near()) return;
                var dock = DLWStationEntryRuntime.Get(target);
                if (dock.Begin(capsule, target, world, null, show,
                    () => { storyDock = null; LeaveDialogue(); })) storyDock = dock;
            }

            string title = SlumsStationTitle(station);
            string lore = SlumsStationLore(station);
            DLWNavigationTarget.Attach(target, title, 600f, lore);
            if (station == PersonalHangarStationId)
            {
                string restoredCharacter = null;
                string restoredSession = null;
                bool IsRestored() => restoredCharacter != null &&
                    restoredCharacter == DLWOnlineCharacterRosterService.ActiveCharacterId &&
                    restoredSession == ProfileService.GetCurrentSessionToken();

                Button action = null;
                action = DLWObjectActionRuntime.CreateWorldAction(ui, () => target, title, () =>
                {
                    if (IsRestored()) Visit();
                    else OpenHangarRestoration(Visit, MarkRestored);
                }, Near, lore, "restore-available");
                StartCoroutine(CheckRestorationOnApproach());

                void MarkRestored()
                {
                    restoredCharacter = DLWOnlineCharacterRosterService.ActiveCharacterId;
                    restoredSession = ProfileService.GetCurrentSessionToken();
                    DLWObjectActionRuntime.SetPrimaryIcon(action, "enter", new Color(1f, .78f, .3f));
                }

                IEnumerator CheckRestorationOnApproach()
                {
                    string checkedCharacter = null;
                    string checkedSession = null;
                    while (target != null && action != null)
                    {
                        string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                        string session = ProfileService.GetCurrentSessionToken();
                        if (Near() && !string.IsNullOrEmpty(character) && !string.IsNullOrEmpty(session) &&
                            (character != checkedCharacter || session != checkedSession))
                        {
                            checkedCharacter = character;
                            checkedSession = session;
                            if (!IsRestored())
                            {
                                DLWObjectActionRuntime.SetPrimaryIcon(action, "quest-available", new Color(.42f, .91f, .54f));
                                using var request = CreateHangarRequest(new NewHomeRequest
                                {
                                    characterId = character, stationId = PersonalHangarStationId, action = "hangar_status"
                                }, session);
                                yield return request.SendWebRequest();
                                if (target == null || action == null) yield break;
                                if (character == DLWOnlineCharacterRosterService.ActiveCharacterId &&
                                    session == ProfileService.GetCurrentSessionToken() &&
                                    ReadHangarResponse(request) is { success: true, hangarReady: true })
                                    MarkRestored();
                            }
                        }
                        yield return new WaitForSecondsRealtime(.5f);
                    }
                }
            }
            else
            {
                var action = DLWObjectActionRuntime.CreateWorldAction(ui, () => target, title, Visit, Near, lore, "enter");
                if (station == BlindBeaconStationId)
                {
                    DLWObjectActionRuntime.BindQuests(action.gameObject, null,
                        () => ActiveLogisticsSeconds > 0 || Sector34IntroductionAt(BlindBeaconStationId,"kerem-var"), null, VisitBeaconContact);
                    DLWObjectActionRuntime.TryBindStoryQuest(target, "OldSignAtBeacon",
                        () => OldSignStation == BlindBeaconStationId, VisitBeaconContact, () => OldSignStage == 0);
                    BindSlumsWorkHandoffMarker(target, station, Near, VisitBeaconContact);
                }
            }
        }

        private string watchedHangarRepairTicket;

        private static UnityWebRequest CreateHangarRequest(NewHomeRequest payload, string token)
        {
            var request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                "/dynasty/world/characters/new-home"), "POST");
            request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, token);
            request.timeout = 8;
            return request;
        }

        private static NewHomeResponse ReadHangarResponse(UnityWebRequest request)
        {
            try { return JsonUtility.FromJson<NewHomeResponse>(request.downloadHandler.text); }
            catch (ArgumentException) { return null; }
        }

        private void OpenHangarRestoration(Action dock, Action restored)
        {
            if (ui.Find("HangarRestoration") != null) return;
            RectTransform panel = null;
            void ClosePanel()
            {
                panel.gameObject.SetActive(false);
                Destroy(panel.gameObject);
            }

            panel = FullStationOverlay(ui, "HangarRestoration",
                SlumsStationTitle(PersonalHangarStationId), ClosePanel, copper: true);
            if (!panel.TryGetComponent<CanvasGroup>(out var presentation))
                presentation = panel.gameObject.AddComponent<CanvasGroup>();
            presentation.alpha = 0f;
            presentation.blocksRaycasts = false;
            DLWObjectWindowUi.CenterStationTitle(panel);
            var preview = Card("AirlockPreview", new Vector2(.05f,.68f), new Vector2(.32f,.85f));
            var station = DLWMarketUi.CreateImage(preview, "StationSprite", Color.white);
            station.sprite = DLWPersonalAirlockExteriorArt.LoadFallbackSprite();
            station.preserveAspect = true;
            station.raycastTarget = false;
            DLWMarketUi.SetAnchors(station.rectTransform, new Vector2(.045f,.055f), new Vector2(.955f,.945f));
            DLWPersonalAirlockExteriorArt.Apply(station);

            var overview = Card("AirlockOverview", new Vector2(.34f,.68f), new Vector2(.95f,.85f));
            var loreArea = new GameObject("LoreArea", typeof(RectTransform)).GetComponent<RectTransform>();
            loreArea.SetParent(overview, false);
            DLWMarketUi.SetAnchors(loreArea, new Vector2(.045f,.055f), new Vector2(.955f,.94f));
            var lore = DLWObjectWindowUi.ScrollText(loreArea, "RestorationLore", 28f);
            lore.text = SlumsStationLore(PersonalHangarStationId);
            DLWObjectWindowUi.AddAirlockBenefits(panel, new Vector2(.05f,.54f), new Vector2(.95f,.665f));

            Color teal = new Color(.37f,.81f,.95f);
            Color gold = new Color(1f,.77f,.33f);
            var reputation = RequirementCard("Reputation", "dlw.slums.reputation", SlumsReputationIconPath, .05f, .49f);
            var scrap = RequirementCard("RepairScrap", "dlw.hangar.scrap.label", "DynastyLegacy/dlw_metal_scrap_cargo_v1", .51f, .95f);
            var status = DLWObjectWindowUi.Label(panel, "Status", "", 29f,
                new Vector2(.06f,.125f), new Vector2(.94f,.175f));
            status.alignment = TextAlignmentOptions.Center;
            var partSlotButtons = new Dictionary<string, Button>();
            var partSlotStates = new Dictionary<string, TMP_Text>();

            RectTransform Card(string key, Vector2 min, Vector2 max)
            {
                var card = DLWMarketUi.CreateImage(panel, key, Color.white);
                DLWPhoneHudStyle.GlassPanel(card, 20f);
                card.raycastTarget = false;
                DLWMarketUi.SetAnchors(card.rectTransform, min, max);
                return card.rectTransform;
            }

            (RectTransform root, TMP_Text value, Image fill) RequirementCard(string key, string caption, string spritePath, float left, float right)
            {
                var card = Card(key, new Vector2(left,.18f), new Vector2(right,.35f));
                var icon = DLWMarketUi.CreateImage(card, "RequirementIcon", Color.white);
                icon.sprite = global::DownloadedResources.Load<Sprite>(spritePath);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.06f,.30f), new Vector2(.23f,.88f));
                var label = DLWObjectWindowUi.Label(card, "Label", GameLocalization.Text(caption), 29f,
                    new Vector2(.27f,.57f), new Vector2(.61f,.94f));
                label.alignment = TextAlignmentOptions.MidlineLeft;
                TMP_Text value = DLWObjectWindowUi.Label(card, "Value", "—", 41f,
                    new Vector2(.27f,.27f), new Vector2(.61f,.59f));
                value.alignment = TextAlignmentOptions.MidlineLeft;
                value.fontStyle = FontStyles.Bold;
                var track = DLWMarketUi.CreateImage(card, "Track", new Color(.11f,.19f,.25f));
                track.raycastTarget = false;
                DLWMarketUi.SetAnchors(track.rectTransform, new Vector2(.06f,.14f), new Vector2(.94f,.23f));
                var fill = DLWMarketUi.CreateImage(track.rectTransform, "Progress", Color.clear);
                fill.raycastTarget = false;
                return (card, value, fill);
            }

            void AddPartSlot(string itemId, string key, string spritePath, float left, float right)
            {
                var card = Card("PartSlot_" + itemId, new Vector2(left, .37f), new Vector2(right, .525f));
                var icon = DLWMarketUi.CreateImage(card, "ItemSprite", Color.white);
                icon.sprite = LoadBlindBeaconCatalogSprite(spritePath);
                icon.preserveAspect = true;
                DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.04f, .37f), new Vector2(.23f, .91f));
                var title = DLWObjectWindowUi.Label(card, "Name", GameLocalization.Text(key + ".name"), 22f,
                    new Vector2(.25f, .57f), new Vector2(.95f, .91f));
                title.alignment = TextAlignmentOptions.MidlineLeft;
                title.fontStyle = FontStyles.Bold;
                var state = DLWObjectWindowUi.Label(card, "State", "", 20f,
                    new Vector2(.25f, .31f), new Vector2(.95f, .58f));
                state.alignment = TextAlignmentOptions.MidlineLeft;
                state.color = new Color(.72f, .83f, .90f);
                var install = DLWObjectWindowUi.Button(card, "Install", "", null,
                    new Vector2(.05f, .055f), new Vector2(.95f, .30f));
                DLWPhoneHudStyle.StationButton(install);
                install.gameObject.SetActive(false);
                partSlotButtons[itemId] = install;
                partSlotStates[itemId] = state;
            }

            void RenderRequirement((RectTransform root, TMP_Text value, Image fill) card, int current, int required, Color accent)
            {
                if (required <= 0) return;
                card.value.text = $"{current} / {required}";
                card.value.color = card.fill.color = current >= required ? new Color(.45f,.91f,.59f) : accent;
                DLWMarketUi.SetAnchors(card.fill.rectTransform, Vector2.zero,
                    new Vector2(Mathf.Clamp01((float)current / required), 1f));
            }

            string pendingDeposit = null;
            NewHomeResponse hangarStatus = null;
            void Deposit() => StartCoroutine(ReadStatus(false, pendingDeposit ??= Guid.NewGuid().ToString("N")));
            Button deposit = null, button = null;
            deposit = DLWObjectWindowUi.Button(scrap.root, "DepositScrap", GameLocalization.Text("dlw.hangar.scrap.empty_hold"),
                null, new Vector2(.62f,.55f), new Vector2(.96f,.94f));
            DLWPhoneHudStyle.StationButton(deposit);
            button = DLWObjectWindowUi.Button(panel, "Restore", GameLocalization.Text("dlw.hangar.repair.start"),
                null, new Vector2(.26f,.04f), new Vector2(.74f,.12f));
            DLWPhoneHudStyle.StationButton(button);
            var reputationAd = BonusButton(reputation.root, "ReputationAd",
                "dlw.hangar.ad.reputation", new Vector2(.62f,.34f), new Vector2(.96f,.80f));
            var scrapAd = BonusButton(scrap.root, "ScrapAd",
                "dlw.hangar.ad.scrap", new Vector2(.62f,.23f), new Vector2(.96f,.53f));
            deposit.onClick.AddListener(Deposit);
            button.onClick.AddListener(() => StartCoroutine(ReadStatus(true)));
            reputationAd.onClick.AddListener(() => StartCoroutine(WatchHangarBonus("reputation")));
            scrapAd.onClick.AddListener(() => StartCoroutine(WatchHangarBonus("scrap")));
            AddPartSlot("blind-beacon-life-support-regulator", "dlw.slums.beacon.part.life_support",
                "DynastyLegacy/dlw_hangar_life_support_v1", .05f, .345f);
            AddPartSlot("blind-beacon-power-core", "dlw.slums.beacon.part.power_core",
                "DynastyLegacy/dlw_hangar_power_core_v1", .355f, .645f);
            AddPartSlot("blind-beacon-docking-controller", "dlw.slums.beacon.part.docking_controller",
                "DynastyLegacy/dlw_hangar_docking_controller_v1", .655f, .95f);
            StartCoroutine(ReadStatus(false));

            Button BonusButton(RectTransform parent, string name, string key, Vector2 min, Vector2 max)
            {
                var action = DLWObjectWindowUi.Button(parent, name, GameLocalization.Text(key), null, min, max);
                DLWPhoneHudStyle.StationButton(action);
                AddRewardedVideoButtonIcon(action);
                action.gameObject.SetActive(false);
                return action;
            }

            void DisableRepairControls()
            {
                deposit.interactable = false;
                button.interactable = false;
                reputationAd.interactable = false;
                scrapAd.interactable = false;
                foreach (Button slot in partSlotButtons.Values) slot.interactable = false;
            }

            IEnumerator ReadStatus(bool repair, string depositId = null, string installPartId = null)
            {
                DisableRepairControls();
                status.text = GameLocalization.Text("dlw.home.activity.loading");
                string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                string token = ProfileService.GetCurrentSessionToken();
                while (panel != null && panel.gameObject.activeInHierarchy)
                {
                    using var request = CreateHangarRequest(new NewHomeRequest
                    {
                        characterId = character, stationId = PersonalHangarStationId,
                        action = installPartId != null ? "hangar_part_install" :
                            depositId != null ? "hangar_repair_deposit" : repair ? "hangar_repair" : "hangar_parts_status",
                        transactionId = depositId ?? (installPartId != null ? Guid.NewGuid().ToString("N") : null),
                        itemId = installPartId
                    }, token);
                    yield return request.SendWebRequest();
                    if (panel == null || !panel.gameObject.activeInHierarchy) yield break;
                    if (character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                        token != ProfileService.GetCurrentSessionToken())
                    {
                        ClosePanel();
                        yield break;
                    }

                    NewHomeResponse response = ReadHangarResponse(request);
                    if (response is { success: true, hangarReady: true })
                    {
                        restored();
                        ClosePanel();
                        dock();
                        yield break;
                    }
                    presentation.alpha = 1f;
                    presentation.blocksRaycasts = true;
                    bool reputationBlocked = response != null && response.requiredSectorReputation > 0 &&
                        response.sectorReputation < response.requiredSectorReputation;
                    bool scrapBlocked = response != null && response.hangarScrap < response.requiredHangarScrap;
                    if (response != null)
                    {
                        if (response.success) hangarStatus = response;
                        RenderRequirement(reputation, response.sectorReputation, response.requiredSectorReputation, teal);
                        RenderRequirement(scrap, response.hangarScrap, response.requiredHangarScrap, gold);
                        RenderPartSlots(response.hangarParts ?? response.parts);
                        bool open = response.success && !response.hangarReady && !response.hangarRepairing;
                        reputationAd.gameObject.SetActive(open && response.hangarRepairAdReputationAvailable);
                        scrapAd.gameObject.SetActive(open && response.hangarRepairAdScrapAvailable);
                        reputationAd.interactable = reputationAd.gameObject.activeSelf;
                        scrapAd.interactable = scrapAd.gameObject.activeSelf;
                        if (reputationAd.interactable || scrapAd.interactable)
                            MonetizationService.Ensure().CanShowAsyaRepairRewardedAd();
                    }
                    if (response?.shipCargo != null)
                        DLWOnlineCapsuleCargoRuntime.Apply(response.shipCargo);
                    if (response?.success == true && depositId != null)
                    {
                        pendingDeposit = depositId = null;
                        continue;
                    }
                    if (response?.success == true && installPartId != null)
                    {
                        installPartId = null;
                        continue;
                    }
                    if (response?.success != true && !(repair && (reputationBlocked || scrapBlocked)))
                    {
                        button.gameObject.SetActive(true);
                        status.text = GameLocalization.Text("dlw.slums.quest.retry");
                        NoraOption(button, status.text, () => StartCoroutine(ReadStatus(repair, depositId)));
                        button.interactable = true;
                        yield break;
                    }

                    if (!response.hangarRepairing)
                    {
                        button.gameObject.SetActive(true);
                        status.text = GameLocalization.Text("dlw.hangar.repair.closed");
                        int amount = Mathf.Clamp(response.availableHangarScrap, 0,
                            Mathf.Max(0, response.requiredHangarScrap - response.hangarScrap));
                        string depositCaption = amount > 0 ? GameLocalization.Format("dlw.hangar.scrap.deposit", amount)
                            : GameLocalization.Text(scrapBlocked ? "dlw.hangar.scrap.empty_hold" : "dlw.hangar.scrap.complete");
                        NoraOption(deposit, depositCaption, Deposit);
                        deposit.interactable = amount > 0;
                        NoraOption(button, GameLocalization.Text("dlw.hangar.repair.start"),
                            () => StartCoroutine(ReadStatus(true)));
                        button.interactable = response.requiredHangarScrap > 0 && !scrapBlocked && !reputationBlocked &&
                            response.hangarParts?.complete == true;
                        yield break;
                    }

                    repair = false;
                    deposit.gameObject.SetActive(false);
                    foreach (Button slot in partSlotButtons.Values) slot.interactable = false;
                    depositId = null;
                    button.gameObject.SetActive(false);
                    float end = Time.realtimeSinceStartup + response.hangarRepairSeconds;
                    while (panel != null && panel.gameObject.activeInHierarchy && Time.realtimeSinceStartup < end)
                    {
                        int seconds = Mathf.CeilToInt(end - Time.realtimeSinceStartup);
                        status.text = string.Format(GameLocalization.Text("dlw.hangar.repair.countdown"), seconds);
                        yield return new WaitForSecondsRealtime(.25f);
                    }
                }
            }

            IEnumerator WatchHangarBonus(string benefit)
            {
                DisableRepairControls();
                string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                string token = ProfileService.GetCurrentSessionToken();
                status.text = GameLocalization.Text("dlw.home.activity.loading");
                NewHomeResponse prepared = null;
                if (hangarStatus?.hangarRepairAdVerified == true && hangarStatus.hangarRepairAdBenefit == benefit)
                    prepared = hangarStatus;
                else
                    yield return RequestAd("hangar_repair_ad_prepare", null, value => prepared = value);
                if (!StillHere()) yield break;
                string ticket = prepared?.hangarRepairAdTicket;
                bool rewarded = prepared?.hangarRepairAdVerified == true ||
                    (!string.IsNullOrEmpty(ticket) && watchedHangarRepairTicket == ticket);
                if (!string.IsNullOrEmpty(ticket) && !rewarded)
                {
                    MonetizationService monetization = MonetizationService.Ensure();
                    status.text = GameLocalization.Text("shop.ad_loading");
                    float loadDeadline = Time.unscaledTime + 12f;
                    bool ready = monetization.CanShowAsyaRepairRewardedAd();
                    while (!ready && StillHere() && Time.unscaledTime < loadDeadline)
                    {
                        yield return new WaitForSecondsRealtime(.25f);
                        if (!StillHere()) yield break;
                        ready = monetization.CanShowAsyaRepairRewardedAd();
                    }
                    if (!StillHere()) yield break;
                    if (ready)
                    {
                        RewardedAdResult? result = null;
                        monetization.ShowAsyaRepairRewardedAd(ticket, value => result = value);
                        yield return new WaitUntil(() => !StillHere() || result.HasValue);
                        if (!StillHere()) yield break;
                        rewarded = result?.IsCompleted == true;
                        if (rewarded) watchedHangarRepairTicket = ticket;
                    }
                }
                NewHomeResponse claimed = null;
                if (rewarded)
                {
                    status.text = GameLocalization.Text("dlw.spy.reward.verifying");
                    float deadline = Time.unscaledTime + 25f;
                    do
                    {
                        yield return RequestAd("hangar_repair_ad_claim", ticket, value => claimed = value);
                        if (!StillHere()) yield break;
                        if (claimed?.success == true) break;
                        yield return new WaitForSecondsRealtime(2f);
                    }
                    while (StillHere() && Time.unscaledTime < deadline);
                }
                if (!StillHere()) yield break;
                yield return ReadStatus(false);
                if (StillHere() && claimed?.success != true)
                    status.text = GameLocalization.Text(rewarded ? "dlw.slums.work.ad_pending" : "dlw.tavern.ad_unavailable");

                bool StillHere() => panel != null && panel.gameObject.activeInHierarchy &&
                    character == DLWOnlineCharacterRosterService.ActiveCharacterId && token == ProfileService.GetCurrentSessionToken();

                IEnumerator RequestAd(string action, string adTicket, Action<NewHomeResponse> result)
                {
                    using var request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                        "/dynasty/world/characters/new-home"), "POST");
                    var body = new NewHomeRequest { characterId = character, stationId = PersonalHangarStationId,
                        action = action, benefit = benefit, adTicket = adTicket, transactionId = Guid.NewGuid().ToString("N") };
                    request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(body)));
                    request.downloadHandler = new DownloadHandlerBuffer();
                    request.SetRequestHeader("Content-Type", "application/json");
                    BackendEndpoints.ApplyClientVersionHeaders(request);
                    ProfileService.ApplySessionAuthorization(request, token);
                    request.timeout = 8;
                    yield return request.SendWebRequest();
                    NewHomeResponse response = null;
                    try { response = JsonUtility.FromJson<NewHomeResponse>(request.downloadHandler.text); }
                    catch (ArgumentException) { }
                    result(response);
                }
            }

            void RenderPartSlots(HangarPartsPayload parts)
            {
                if (parts?.required == null) return;
                foreach (HangarPartRequirement part in parts.required)
                {
                    if (!partSlotButtons.TryGetValue(part.itemId, out Button install) ||
                        !partSlotStates.TryGetValue(part.itemId, out TMP_Text state)) continue;
                    install.gameObject.SetActive(!part.installed);
                    install.interactable = !part.installed;
                    if (part.installed)
                    {
                        state.text = GameLocalization.Text("dlw.hangar.parts.installed");
                    }
                    else if (part.owned)
                    {
                        NoraOption(install, GameLocalization.Text("dlw.hangar.parts.install"),
                            () => StartCoroutine(ReadStatus(false, null, part.itemId)));
                        state.text = "";
                    }
                    else
                    {
                        NoraOption(install, GameLocalization.Text("dlw.hangar.parts.fly_to_kerem"), FlyToKerem);
                        state.text = "";
                    }
                }
            }

            void FlyToKerem()
            {
                RectTransform target = FindStoryTarget(BlindBeaconStationId);
                var navigation = target != null ? target.GetComponent<DLWNavigationTarget>() : null;
                if (capsule != null && capsule.isActiveAndEnabled && !DLWOnlineWorldRuntime.IsObservingContract &&
                    target != null && target.gameObject.activeInHierarchy &&
                    capsule.NavigateTo(target, SlumsStationTitle(BlindBeaconStationId),
                        navigation != null && navigation.StopDistance > 0f ? navigation.StopDistance : 600f))
                    ClosePanel();
                else
                    status.text = GameLocalization.Text("dlw.sector.unavailable");
            }
        }

        private void OpenBlindBeacon()
        {
            slumsStationWindow = DLWObjectWindowUi.Frame(ui, "BlindBeaconWindow",
                GameLocalization.Text("dlw.slums.beacon.market_title"), LeaveDialogue, copper: true);
            DLWObjectWindowUi.CenterStationTitle(slumsStationWindow);
            ConfigureStationRoot();
            var marketArt = DLWBlindBeaconMarketArt.Build(slumsStationWindow);
            if(marketArt!=null)DLWStationEntranceTitle.Attach(slumsStationWindow);
            var contact = AddCard("Contact", "dlw.slums.beacon.trader", "contact_description", "contacts", .615f,
                OpenBlindBeaconConversation);
            AddCard("Market", "dlw.slums.beacon.market", "market_description", "wallet", .355f, OpenBlindBeaconMarket);
            AddCard("Work", "dlw.slums.station.work_professions", "work_description", "work-available", .095f,
                () => ShowSlumsWorkWindow(BlindBeaconStationId));
            DLWObjectActionRuntime.BindQuestTab(contact,
                () => OldSignStation == BlindBeaconStationId && OldSignStage == 0,
                () => (OldSignStation == BlindBeaconStationId && OldSignStage > 0) || ActiveLogisticsSeconds > 0 || Sector34IntroductionAt(BlindBeaconStationId,"kerem-var"),
                rightAligned: true);
            DLWObjectActionRuntime.BindActiveWorkCard(contact, () => IsCurrentSlumsWorkTarget(BlindBeaconStationId));

            Button AddCard(string name, string captionKey, string descriptionKey, string iconKey, float bottom,
                UnityEngine.Events.UnityAction openSection)
            {
                if (marketArt != null)
                    return DLWBlindBeaconMarketArt.Interaction(marketArt, name, GameLocalization.Text(captionKey), openSection,
                        name == "Contact" ? () => Sector34IntroductionAt(BlindBeaconStationId,"kerem-var") ||
                            SlumsQuestMarker(BlindBeaconStationId) == ActiveQuestMarker : null);
                return DLWObjectWindowUi.StationMenuCard(slumsStationWindow, name, GameLocalization.Text(captionKey),
                    GameLocalization.Text("dlw.slums.beacon." + descriptionKey), iconKey, openSection, bottom, bottom + .225f);
            }
        }

        private static void SetKeremPortrait(Image image)
        {
            image.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_npc_kerem_var_slums_v1");
            var rect = image.rectTransform;
            rect.pivot = new Vector2(.5f, 0f);
            rect.anchorMax -= new Vector2(0f, .075f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private void OpenBlindBeaconConversation()
        {
            var station = slumsStationWindow;
            if (station == null || station.Find("BeaconContactWindow") != null) return;
            RectTransform contact = null;
            contact = StationSection(station, "BeaconContactWindow",
                GameLocalization.Text("dlw.slums.ui.contact"), () =>
                {
                    contact.gameObject.SetActive(false);
                    window = embedded = null;
                    Destroy(contact.gameObject);
                });
            DLWObjectWindowUi.CenterStationTitle(contact);
            var page = new GameObject("BeaconConversation", typeof(RectTransform)).GetComponent<RectTransform>();
            page.SetParent(contact, false);
            DLWMarketUi.SetAnchors(page, new Vector2(.02f,.025f), new Vector2(.98f,.865f));
            embedded = window = page;
            BuildDialogueContent(largePortrait: true);
            DLWStationNpcDialogueTemplate.ApplyHeader(contact);
            SetKeremPortrait(portrait);
            speakerName.text = GameLocalization.Text("dlw.slums.beacon.trader");
            speakerRole.text = GameLocalization.Text("dlw.slums.beacon.trader_role");
            void ShowKeremTopics()
            {
                LayoutSlumsAnswers();
                dialogue.text = GameLocalization.Text("dlw.slums.beacon.greeting");
                NoraOption(truth, GameLocalization.Text("dlw.slums.beacon.topic_board"), () => ShowKeremReply("board"));
                NoraOption(lie, GameLocalization.Text("dlw.slums.beacon.topic_hives"), () => ShowKeremReply("hives"));
                NoraOption(next, GameLocalization.Text("dlw.slums.ui.jobs"), ShowKeremJobs,
                    SlumsQuestMarker(BlindBeaconStationId));
                if (ActiveLogisticsSeconds > 0)
                    NoraOption(lie, GameLocalization.Text("dlw.slums.logistics.deliver"),
                        () => OpenSemParcelTransfer(contact), ActiveQuestMarker);
                else if (semIntroBonusAvailable)
                    NoraOption(lie, GameLocalization.Text("dlw.slums.logistics.reward_ui.open"),
                        () => OpenSemLogisticsReward(contact), ActiveQuestMarker);
                FitSlumsConversationButtons();
                if (dialogueScroll != null) dialogueScroll.verticalNormalizedPosition = 1f;
            }

            void ShowKeremReply(string topic)
            {
                dialogue.text = GameLocalization.Text("dlw.slums.beacon.reply_" + topic);
                if (dialogueScroll != null) dialogueScroll.verticalNormalizedPosition = 1f;
                truth.gameObject.SetActive(false);
                lie.gameObject.SetActive(false);
                NoraOption(next, GameLocalization.Text("dlw.slums.ui.back"), ShowKeremTopics);
                FitSlumsConversationButtons();
            }

            void ShowKeremJobs()
            {
                LayoutSlumsAnswers();
                truth.gameObject.SetActive(false);
                lie.gameObject.SetActive(false);
                NoraOption(next, GameLocalization.Text("dlw.slums.ui.back"), ShowKeremTopics);
                FitSlumsConversationButtons();
                dialogue.text = GameLocalization.Text("dlw.home.activity.loading");
                StartCoroutine(LoadKeremJobs());
            }

            IEnumerator LoadKeremJobs()
            {
                var requestedDialogue = dialogue;
                string loading = requestedDialogue.text;
                if (OldSignStage < 0 && !oldSignWriting)
                {
                    oldSignWriting = true;
                    try { yield return SendOldSign("status", null); }
                    finally { oldSignWriting = false; }
                    if (contact == null || !contact.gameObject.activeInHierarchy || requestedDialogue == null ||
                        requestedDialogue.text != loading) yield break;
                }
                if (OldSignStation == BlindBeaconStationId)
                {
                    requestedDialogue.text = GameLocalization.Text("dlw.slums.ui.pick");
                    NoraOption(truth, GameLocalization.Text("dlw.slums.old_sign.title"),
                        () => OpenOldSign(contact, BlindBeaconStationId, ShowKeremTopics), OldSignStage == 0 ? "!" : ActiveQuestMarker);
                    if (ActiveLogisticsSeconds > 0)
                        NoraOption(lie, GameLocalization.Text(logisticsIntroductory ? "dlw.slums.logistics.first" : "dlw.slums.logistics.repeat"),
                            () => OpenLogisticsWork(contact, true), ActiveQuestMarker);
                    else AddWorkHandoffOption(lie, BlindBeaconStationId, ShowKeremJobs);
                    FitSlumsQuestListButtons();
                    yield break;
                }
                string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                string token = ProfileService.GetCurrentSessionToken();
                LogisticsResponse response = null;
                yield return SendLogisticsRequest(character, token, "status", result => response = result);
                if (contact == null || !contact.gameObject.activeInHierarchy || requestedDialogue == null ||
                    requestedDialogue.text != loading || character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                    token != ProfileService.GetCurrentSessionToken()) yield break;
                if (response?.success != true)
                {
                    requestedDialogue.text = GameLocalization.Text("dlw.slums.quest.retry");
                    NoraOption(truth, requestedDialogue.text, ShowKeremJobs);
                    AddWorkHandoffOption(lie, BlindBeaconStationId, ShowKeremJobs);
                    FitSlumsQuestListButtons();
                    yield break;
                }
                ApplySemLogisticsStatus(character, token, response);
                requestedDialogue.text = GameLocalization.Text(response.active
                    ? "dlw.slums.logistics.handoff" : "dlw.slums.logistics.no_parcel");
                if (response.active)
                    NoraOption(truth, GameLocalization.Text(response.deliveries == 0 ?
                        "dlw.slums.logistics.first" : "dlw.slums.logistics.repeat"),
                        () => OpenLogisticsWork(contact, true), ActiveQuestMarker);
                if (AddWorkHandoffOption(lie, BlindBeaconStationId, ShowKeremJobs))
                    requestedDialogue.text = GameLocalization.Text("dlw.slums.ui.pick");
                FitSlumsQuestListButtons();
            }

            page.GetComponent<DLWSlumsDialogueStandard>()?.SetActions(ShowKeremJobs,null);
            BindSector34IntroductionTab(page.GetComponent<DLWSlumsDialogueStandard>(), BlindBeaconStationId, "kerem-var");
            ShowKeremTopics();
        }

        private void OpenBlindBeaconMarket()
        {
            var station = slumsStationWindow;
            if (station == null || station.Find("BeaconMarket") != null) return;
            RectTransform market = null;
            market = StationSection(station, "BeaconMarket",
                GameLocalization.Text("dlw.slums.beacon.market_title"), () =>
                {
                    market.gameObject.SetActive(false);
                    Destroy(market.gameObject);
                });
            DLWObjectWindowUi.CenterStationTitle(market);
            DLWGameplayModalGuard.HoldFlight(market.gameObject);

            AddMarketCard(true, .52f, .77f);
            AddMarketCard(false, .22f, .47f);

            void AddMarketCard(bool buy, float bottom, float top)
            {
                string key = buy ? "buy" : "sell";
                DLWObjectWindowUi.StationMenuCard(market, buy ? "Buy" : "Sell",
                    GameLocalization.Text("dlw.slums.beacon." + key + "_action"),
                    GameLocalization.Text("dlw.slums.beacon." + key + "_description"),
                    buy ? "shop-buy" : "shop-sell", () => OpenMarketSection(buy), bottom, top);
            }

            void OpenMarketSection(bool buy)
            {
                if (market.Find("BeaconMarketSection") != null) return;
                RectTransform section = null;
                section = StationSection(market, "BeaconMarketSection",
                    GameLocalization.Text(buy ? "dlw.slums.beacon.buy" : "dlw.slums.beacon.sell"), () =>
                    {
                        section.gameObject.SetActive(false);
                        Destroy(section.gameObject);
                    });
                DLWObjectWindowUi.CenterStationTitle(section);
                if (buy)
                {
                    AddOption("BuyEquipment", "dlw.slums.beacon.buy_equipment", "shield", .68f,.84f,
                        "dlw.slums.beacon.no_offers");
                    AddOption("BuyMaterials", "dlw.slums.beacon.buy_materials", "package", .49f,.65f,
                        OldSignStage == 4 ? "dlw.slums.old_sign.market_buy" : "dlw.slums.beacon.no_offers");
                    DLWObjectWindowUi.StationMenuCard(section, "BuyParts",
                        GameLocalization.Text("dlw.slums.beacon.buy_parts"),
                        GameLocalization.Text("dlw.slums.beacon.buy_parts_description"), "wrench",
                        () => ShowPartsCatalog(false), .30f, .46f);
                    DLWObjectWindowUi.StationMenuCard(section, "BuyBlueprints",
                        GameLocalization.Text("dlw.slums.beacon.buy_blueprints"), null, "book",
                        () => ShowPartsCatalog(true), .11f, .27f);
                    return;
                }
                AddOption("SellFromHold", "dlw.slums.beacon.sell_hold", "package", .52f,.77f,
                    "dlw.slums.beacon.no_buy_orders", requiresHold: true);
                AddOption("SellFromBag", "dlw.slums.beacon.sell_bag", "backpack", .22f,.47f,
                    OldSignStage == 4 ? "dlw.slums.old_sign.market_sell" : "dlw.slums.beacon.no_buy_orders");

                void AddOption(string name, string titleKey, string icon, float bottom, float top, string stockKey,
                    bool requiresHold = false)
                {
                    string title = GameLocalization.Text(titleKey);
                    bool available = !requiresHold || CanSellFromHold();
                    string description = available ? null : GameLocalization.Text("dlw.slums.beacon.sell_hold_capsule");
                    var card = DLWObjectWindowUi.StationMenuCard(section, name, title, description, icon, OpenStock, bottom, top);
                    if (!available)
                    {
                        card.interactable = false;
                        card.gameObject.AddComponent<CanvasGroup>().alpha = .62f;
                    }

                    void OpenStock()
                    {
                        if ((requiresHold && !CanSellFromHold()) || section.Find("BeaconMarketStock") != null) return;
                        RectTransform stock = null;
                        stock = StationSection(section, "BeaconMarketStock", title,
                            () => { stock.gameObject.SetActive(false); Destroy(stock.gameObject); });
                        if (requiresHold || name == "BuyMaterials") ShowBeaconScrapTrade(stock, buy);
                        else ShowStock(stock, stockKey);
                    }
                }

                void ShowPartsCatalog(bool blueprints)
                {
                    if (section.Find("BeaconPartsCatalog") != null) return;
                    RectTransform catalog = null;
                    catalog = StationSection(section, "BeaconPartsCatalog",
                        GameLocalization.Text(blueprints ? "dlw.slums.beacon.buy_blueprints" : "dlw.slums.beacon.buy_parts"),
                        () => Destroy(catalog.gameObject));
                    DLWObjectWindowUi.CenterStationTitle(catalog);

                    var notice = DLWObjectWindowUi.Label(catalog, "CatalogNotice",
                        GameLocalization.Text(blueprints ? "dlw.hangar.blueprint.notice" : "dlw.slums.beacon.parts_catalog_notice"), 30f,
                        new Vector2(.07f, .755f), new Vector2(.93f, .84f));
                    notice.alignment = TextAlignmentOptions.Center;
                    notice.color = new Color(.72f, .83f, .90f);

                    var purchaseStatus = DLWObjectWindowUi.Label(catalog, "PurchaseStatus", "", 26f,
                        new Vector2(.07f,.115f), new Vector2(.93f,.195f));
                    purchaseStatus.alignment = TextAlignmentOptions.Center;
                    NewHomeRequest pendingPurchase = null;
                    long cargoRevision = 0;
                    HangarPartsPayload currentParts = null, currentEquipment = null;
                    var retry = DLWObjectWindowUi.Button(catalog, "RetryPurchase", GameLocalization.Text("dlw.slums.quest.retry"),
                        null, new Vector2(.36f,.025f),new Vector2(.64f,.108f));
                    DLWPhoneHudStyle.StationButton(retry);
                    retry.gameObject.SetActive(false);
                    var purchaseButtons = new Dictionary<string, Button>();
                    int rowIndex = 0;
                    var viewport = new GameObject("CatalogViewport", typeof(RectTransform), typeof(Image),
                        typeof(RectMask2D), typeof(ScrollRect)).GetComponent<RectTransform>();
                    viewport.SetParent(catalog, false);
                    DLWMarketUi.SetAnchors(viewport, new Vector2(.055f,.205f), new Vector2(.945f,.755f));
                    viewport.GetComponent<Image>().color = Color.clear;
                    var rows = new GameObject("CatalogRows", typeof(RectTransform)).GetComponent<RectTransform>();
                    rows.SetParent(viewport, false);
                    rows.anchorMin = new Vector2(0f, 1f);
                    rows.anchorMax = Vector2.one;
                    rows.pivot = new Vector2(.5f, 1f);
                    rows.anchoredPosition = Vector2.zero;
                    var scroll = viewport.GetComponent<ScrollRect>();
                    scroll.viewport = viewport;
                    scroll.content = rows;
                    scroll.horizontal = false;
                    scroll.movementType = ScrollRect.MovementType.Clamped;
                    scroll.scrollSensitivity = 40f;
                    const float rowHeight = 154f;
                    const float rowGap = 14f;
                    if (blueprints)
                    {
                        AddPartCard("SmallShip", "slums-small-ship-blueprint", "dlw.hangar.blueprint.small",
                            "DynastyLegacy/dlw_slums_small_ship_blueprint_v1");
                        AddPartCard("MediumShip", "slums-medium-ship-blueprint", "dlw.hangar.blueprint.medium",
                            "DynastyLegacy/dlw_slums_medium_ship_blueprint_v1");
                    }
                    else
                    {
                        AddPartCard("MagneticSeparator", "blind-beacon-magnetic-separator", "dlw.slums.beacon.salvage.magnetic_separator",
                            "DynastyLegacy/dlw_salvage_magnetic_separator_v1", equipment: true);
                        AddPartCard("DismantlingManipulator", "blind-beacon-dismantling-manipulator", "dlw.slums.beacon.salvage.dismantling_manipulator",
                            "DynastyLegacy/dlw_salvage_dismantling_manipulator_v1", equipment: true);
                        AddPartCard("DiagnosticBench", "blind-beacon-diagnostic-bench", "dlw.slums.beacon.salvage.diagnostic_bench",
                            "DynastyLegacy/dlw_salvage_diagnostic_bench_v1", equipment: true);
                        AddPartCard("LifeSupport", "blind-beacon-life-support-regulator", "dlw.slums.beacon.part.life_support",
                            "DynastyLegacy/dlw_hangar_life_support_v1");
                        AddPartCard("PowerCore", "blind-beacon-power-core", "dlw.slums.beacon.part.power_core",
                            "DynastyLegacy/dlw_hangar_power_core_v1");
                        AddPartCard("DockingController", "blind-beacon-docking-controller", "dlw.slums.beacon.part.docking_controller",
                            "DynastyLegacy/dlw_hangar_docking_controller_v1");
                    }
                    rows.sizeDelta = new Vector2(0f, rowIndex * (rowHeight + rowGap) - rowGap);
                    retry.onClick.AddListener(() => StartCoroutine(RequestParts("hangar_parts_status")));
                    StartCoroutine(RequestParts("hangar_parts_status"));

                    void AddPartCard(string name, string itemId, string key, string spritePath, bool equipment = false)
                    {
                        var image = DLWMarketUi.CreateImage(rows, name, Color.white);
                        DLWPhoneHudStyle.GlassPanel(image, 18f);
                        var card = image.rectTransform;
                        card.anchorMin = new Vector2(.01f, 1f);
                        card.anchorMax = new Vector2(.99f, 1f);
                        card.pivot = new Vector2(.5f, 1f);
                        card.anchoredPosition = new Vector2(0f, -rowIndex++ * (rowHeight + rowGap));
                        card.sizeDelta = new Vector2(0f, rowHeight);

                        var art = DLWMarketUi.CreateImage(card, "ItemSprite", Color.white);
                        art.sprite = LoadBlindBeaconCatalogSprite(spritePath);
                        art.preserveAspect = true;
                        art.raycastTarget = false;
                        DLWMarketUi.SetAnchors(art.rectTransform, new Vector2(.025f, .09f), new Vector2(.165f, .91f));

                        var title = DLWObjectWindowUi.Label(card, "Name",
                            GameLocalization.Text(key + (equipment ? ".title" : ".name")), 30f,
                            new Vector2(.19f, .55f), new Vector2(.68f, .96f));
                        title.alignment = TextAlignmentOptions.MidlineLeft;
                        title.fontStyle = FontStyles.Bold;
                        title.textWrappingMode = TextWrappingModes.Normal;

                        string description = GameLocalization.Text(key + (equipment ? ".description" : ".details"));
                        if (equipment) description += "\n" + GameLocalization.Text("dlw.slums.beacon.salvage.cargo_cell");
                        var details = DLWObjectWindowUi.Label(card, "Details", description, 24f,
                            new Vector2(.19f, .09f), new Vector2(.68f, .57f));
                        details.alignment = TextAlignmentOptions.MidlineLeft;
                        details.textWrappingMode = TextWrappingModes.Normal;
                        details.color = new Color(.72f, .83f, .90f);

                        var purchase = DLWObjectWindowUi.Button(card, "Purchase",
                            GameLocalization.Text("dlw.home.activity.loading"), null,
                            new Vector2(.70f, .24f), new Vector2(.97f, .76f));
                        DLWPhoneHudStyle.StationButton(purchase);
                        purchase.interactable = false;
                        purchaseButtons[itemId] = purchase;
                    }

                    IEnumerator RequestParts(string action, string itemId = null, int expectedPrice = 0)
                    {
                        foreach (Button purchase in purchaseButtons.Values) purchase.interactable = false;
                        retry.gameObject.SetActive(false);
                        purchaseStatus.text = GameLocalization.Text("dlw.home.activity.loading");
                        string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                        string token = ProfileService.GetCurrentSessionToken();
                        if (pendingPurchase != null && pendingPurchase.characterId != character) pendingPurchase = null;
                        if (action == "hangar_part_purchase")
                            pendingPurchase ??= new NewHomeRequest { characterId = character, action = action,
                                stationId = BlindBeaconStationId, itemId = itemId, expectedPrice = expectedPrice,
                                expectedCargoRevision = cargoRevision,
                                transactionId = Guid.NewGuid().ToString("N") };
                        var payload = pendingPurchase ?? new NewHomeRequest { characterId = character,
                            action = action, stationId = BlindBeaconStationId };
                        using var request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                            "/dynasty/world/characters/new-home"), "POST");
                        request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
                        request.downloadHandler = new DownloadHandlerBuffer();
                        request.SetRequestHeader("Content-Type", "application/json");
                        BackendEndpoints.ApplyClientVersionHeaders(request);
                        ProfileService.ApplySessionAuthorization(request, token);
                        request.timeout = 8;
                        yield return request.SendWebRequest();
                        if (character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                            token != ProfileService.GetCurrentSessionToken()) yield break;

                        NewHomeResponse response = null;
                        try { response = JsonUtility.FromJson<NewHomeResponse>(request.downloadHandler.text); }
                        catch (ArgumentException) { }
                        if (character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                            token != ProfileService.GetCurrentSessionToken()) yield break;
                        if (response?.shipCargo != null)
                        {
                            cargoRevision = response.shipCargo.revision;
                            DLWOnlineCapsuleCargoRuntime.Apply(response.shipCargo);
                        }
                        if (response?.wallet != null) DLWImperialCurrencyService.ApplyServer(response.wallet);
                        if (response?.success == true && payload.action == "hangar_part_purchase")
                            DLWScrapPickupFeed.RefreshQuestItems();
                        if (catalog == null || !catalog.gameObject.activeInHierarchy) yield break;
                        if (response?.success == true || request.responseCode is >= 400 and < 500) pendingPurchase = null;
                        var parts = blueprints ? response?.blueprints : response?.hangarParts ?? response?.parts;
                        if (parts != null) currentParts = parts;
                        if (response?.salvageEquipment != null) currentEquipment = response.salvageEquipment;
                        if (response?.success == true)
                        {
                            purchaseStatus.text = currentParts == null ? GameLocalization.Text("dlw.slums.beacon.scrap.unavailable") : "";
                            RenderPurchases(currentParts);
                            if (!blueprints) RenderPurchases(currentEquipment, equipment: true);
                            yield break;
                        }
                        purchaseStatus.text = GameLocalization.Text(response?.error switch
                        {
                            "not-enough-solars" => "dlw.home.activity.no_sol",
                            "character-inventory-full" => "dlw.slums.beacon.parts_bag_full",
                            "active-ship-required" => "dlw.slums.beacon.scrap.ship_required",
                            "ship-cargo-full" => "dlw.hangar.cargo.hold_full",
                            "cargo-revision-conflict" => "dlw.slums.beacon.scrap.changed",
                            "hangar-blueprint-already-owned" => "dlw.hangar.blueprint.owned",
                            "salvage-equipment-already-owned" => "dlw.slums.beacon.salvage.owned",
                            "hangar-part-price-changed" => "dlw.slums.beacon.scrap.changed",
                            _ => "dlw.slums.beacon.scrap.unavailable"
                        });
                        retry.gameObject.SetActive(true);
                        if (pendingPurchase == null && (parts != null ||
                            response?.error is "not-enough-solars" or "character-inventory-full"))
                        {
                            RenderPurchases(currentParts);
                            if (!blueprints) RenderPurchases(currentEquipment, equipment: true);
                        }
                    }

                    void RenderPurchases(HangarPartsPayload parts, bool equipment = false)
                    {
                        if (parts?.required == null) return;
                        foreach (HangarPartRequirement part in parts.required)
                        {
                            if (!purchaseButtons.TryGetValue(part.itemId, out Button purchase)) continue;
                            if (part.installed)
                            {
                                NoraOption(purchase, GameLocalization.Text("dlw.slums.beacon.part.installed"), null);
                                purchase.interactable = false;
                            }
                            else if (part.owned)
                            {
                                string ownedKey = equipment ? (part.inShipCargo ? "dlw.hangar.workshop.construction.device_in_cargo" :
                                    "dlw.slums.beacon.salvage.owned") :
                                    blueprints ? "dlw.hangar.blueprint.owned" : "dlw.slums.beacon.part.owned";
                                NoraOption(purchase, GameLocalization.Text(ownedKey), null);
                                purchase.interactable = false;
                            }
                            else
                            {
                                NoraOption(purchase, GameLocalization.Format("dlw.slums.beacon.part.buy", part.price),
                                    () => StartCoroutine(RequestParts("hangar_part_purchase", part.itemId, part.price)));
                                purchase.interactable = true;
                            }
                        }
                    }
                }
            }

            bool CanSellFromHold() => capsule != null && !capsule.IsUsingCapsule &&
                DLWPlayerShipHangarService.ActiveShipDefinition?.CargoSlots > 0;

            void ShowStock(RectTransform section, string key)
            {
                var stock = DLWObjectWindowUi.Label(section, "MarketStock", GameLocalization.Text(key), 36f,
                    new Vector2(.08f,.16f), new Vector2(.92f,.81f));
                stock.alignment = TextAlignmentOptions.Center;
                stock.textWrappingMode = TextWrappingModes.Normal;
            }
        }

        private static Sprite LoadBlindBeaconCatalogSprite(string resourcePath)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(resourcePath);
            if (sprite != null) return sprite;

            Texture2D texture = global::DownloadedResources.Load<Texture2D>(resourcePath);
            return texture == null ? null : Sprite.Create(texture,
                new Rect(0f, 0f, texture.width, texture.height), new Vector2(.5f, .5f));
        }

        [Serializable]
        private sealed class BeaconTradeRequest
        {
            public string operation, transactionId, characterId;
            public int expectedPrice, slotIndex;
        }

        [Serializable]
        private sealed class NeedPriceBreakdown { public int baseTotalSolars,needPriceAdjustmentSolars,totalSolars; public float purchasePricePercent; }
        [Serializable]
        private sealed class BeaconTradeResponse
        {
            public bool success, canBuy, canBuyRepairKit, canBuyQuestRepairKit, canSell, requiresActiveShip;
            public string error;
            public int stock, buyPrice, repairKitPrice, repairKitStock, repairKitSellPrice, sellPrice, sellStacks, stackSize;
            public NeedPriceBreakdown buyPriceBreakdown,repairKitPriceBreakdown;
            public int[] sellableSlotIndexes, repairKitSellableSlotIndexes;
            public bool qualificationAvailable, qualificationActive;
            public int qualificationSold, qualificationTarget, qualificationNextCeiling;
            public DLWOnlineCapsuleCargoSnapshot shipCargo;
            public DLWOnlineImperialWalletSnapshot wallet;
        }

        private BeaconTradeRequest pendingBeaconTrade;
        private string pendingBeaconTradeToken;
        private bool beaconTradeBusy;

        private void ShowBeaconScrapTrade(RectTransform page, bool buy)
        {
            const string loc = "dlw.slums.beacon.scrap.";
            const string buyRepairKit = "buy-repair-kit";
            const string sellRepairKit = "sell-repair-kit";
            Sprite scrapIcon = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_metal_scrap_cargo_v1");
            var tradeGold = new Color(1f,.78f,.43f);
            var details = DLWObjectWindowUi.Label(page,"ScrapDetails","",33f,
                new Vector2(.07f,.77f),new Vector2(.93f,.86f));
            details.alignment = TextAlignmentOptions.Center;
            var viewport = new GameObject("TradeStacks", typeof(RectTransform), typeof(Image),
                typeof(RectMask2D), typeof(ScrollRect), typeof(CanvasGroup)).GetComponent<RectTransform>();
            viewport.SetParent(page, false);
            DLWMarketUi.SetAnchors(viewport, new Vector2(.07f,.35f), new Vector2(.93f,.77f));
            viewport.GetComponent<Image>().color = Color.clear;
            var stackControls = viewport.GetComponent<CanvasGroup>();
            var stackList = new GameObject("Stacks", typeof(RectTransform)).GetComponent<RectTransform>();
            stackList.SetParent(viewport, false);
            stackList.anchorMin = new Vector2(0f, 1f);
            stackList.anchorMax = Vector2.one;
            stackList.pivot = new Vector2(.5f, 1f);
            stackList.anchoredPosition = Vector2.zero;
            var scroll = viewport.GetComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = stackList;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 38f;
            var status = DLWObjectWindowUi.Label(page,"TradeStatus","",28f,
                new Vector2(.09f,.26f),new Vector2(.91f,.34f));
            status.alignment = TextAlignmentOptions.Center;
            var button = DLWObjectWindowUi.Button(page,"Trade", "", null,
                new Vector2(.32f,.05f),new Vector2(.68f,.15f));
            DLWPhoneHudStyle.StationButton(button);
            var label = button.GetComponentInChildren<TMP_Text>(true);
            label.color = tradeGold;
            var qualification = DLWObjectWindowUi.Button(page,"TradeQualification", "", null,
                new Vector2(.27f,.16f),new Vector2(.73f,.25f));
            DLWPhoneHudStyle.StationButton(qualification);
            qualification.gameObject.SetActive(false);
            var qualificationLabel = qualification.GetComponentInChildren<TMP_Text>(true);
            BeaconTradeResponse current = null;
            string operation = buy ? "buy" : "sell";
            button.onClick.AddListener(() => StartCoroutine(Fetch(null)));
            qualification.onClick.AddListener(() => StartCoroutine(Fetch(current.qualificationActive
                ? "qualification-claim" : "qualification-start")));
            RenderStacks(null);
            button.gameObject.SetActive(false);
            StartCoroutine(Fetch(null));

            void RenderStacks(BeaconTradeResponse quote)
            {
                foreach (Transform row in stackList)
                {
                    row.gameObject.SetActive(false);
                    Destroy(row.gameObject);
                }

                var slots = new List<int>();
                int amount = quote?.stackSize ?? DLWSalvageInventoryState.GetStackCapacity("metal_scrap");
                if (buy)
                    slots.Add(-1);
                else if (quote != null)
                    slots.AddRange(quote.sellableSlotIndexes ?? Array.Empty<int>());
                else
                {
                    var cargo = DLWSalvageInventoryState.Load();
                    for (int i = 0; i < cargo.ActiveSlotCount; i++)
                        if (cargo.GetSlotResourceId(i) == "metal_scrap" && cargo.GetSlotAmount(i) >= amount)
                            slots.Add(i);
                }

                float rowHeight = buy && ((quote?.buyPriceBreakdown?.needPriceAdjustmentSolars??0)!=0 || (quote?.repairKitPriceBreakdown?.needPriceAdjustmentSolars??0)!=0) ? 170f : 124f;
                const float spacing = 12f;
                details.text = buy
                    ? quote == null ? "" : GameLocalization.Format(loc + "stock", quote.stock)
                    : GameLocalization.Format(loc + "stacks", slots.Count);
                int[] kits = buy ? Array.Empty<int>() : quote?.repairKitSellableSlotIndexes ?? Array.Empty<int>();
                int rowCount = slots.Count + (buy ? 1 : kits.Length);
                stackList.sizeDelta = new Vector2(0f, Mathf.Max(0f, rowCount * (rowHeight + spacing) - spacing));
                for (int i = 0; i < slots.Count; i++)
                {
                    AddRow(i, slots[i], operation, scrapIcon, GameLocalization.Format(loc + "stack_item", amount),
                        GameLocalization.Text(loc + operation), quote == null ? 0 : buy ? quote.buyPrice : quote.sellPrice,
                        buy ? quote?.canBuy == true : quote?.canSell == true);
                }
                if (buy)
                    AddRow(slots.Count, -1, buyRepairKit, DLWSalvageInventoryHud.ResolveResourceIcon("repair_kit"),
                        GameLocalization.Format("dlw.slums.beacon.repair_kit.stock", quote == null ? "—" : quote.repairKitStock.ToString()),
                        GameLocalization.Text("dlw.slums.beacon.repair_kit.buy"), quote?.repairKitPrice ?? 0,
                        quote?.canBuyRepairKit == true);
                for (int i = 0; i < kits.Length; i++)
                    AddRow(slots.Count + i, kits[i], sellRepairKit, DLWSalvageInventoryHud.ResolveResourceIcon("repair_kit"),
                        GameLocalization.Text("dlw.slums.miran.repair_kit") + " ×1",
                        GameLocalization.Text("dlw.slums.beacon.repair_kit.sell"), quote?.repairKitSellPrice ?? 0, true);
                stackControls.interactable = buy
                    ? quote?.canBuy == true || quote?.canBuyRepairKit == true : quote?.canSell == true || kits.Length > 0;

                void AddRow(int index, int slot, string action, Sprite icon, string itemText, string buttonText,
                    int priceInSol, bool tradable)
                {
                    var row = DLWObjectWindowUi.Button(stackList, action + slot, "", null, Vector2.up, Vector2.one);
                    DLWPhoneHudStyle.StationButton(row);
                    row.interactable = false;
                    row.transition = Selectable.Transition.None;
                    var rect = (RectTransform)row.transform;
                    rect.pivot = new Vector2(.5f, 1f);
                    rect.anchoredPosition = new Vector2(0f, -index * (rowHeight + spacing));
                    rect.sizeDelta = new Vector2(0f, rowHeight);

                    var art = DLWMarketUi.CreateImage(rect, "ItemIcon", Color.white);
                    DLWMarketUi.SetAnchors(art.rectTransform, new Vector2(.02f,.13f), new Vector2(.13f,.87f));
                    art.sprite = icon;
                    art.preserveAspect = true;
                    art.raycastTarget = false;
                    var breakdown=action==buyRepairKit?quote?.repairKitPriceBreakdown:buy && action==operation?quote?.buyPriceBreakdown:null;
                    if(breakdown!=null && breakdown.needPriceAdjustmentSolars!=0)
                    {
                        string adjustment=(breakdown.needPriceAdjustmentSolars>0?"+":"")+breakdown.needPriceAdjustmentSolars;
                        itemText+="\n"+GameLocalization.Format("dlw.active_effects.price_breakdown",breakdown.baseTotalSolars,adjustment,breakdown.totalSolars);
                    }
                    var item = DLWObjectWindowUi.Label(rect, "Item", itemText,
                        30f, new Vector2(.15f,.10f), new Vector2(.60f,.90f));
                    item.alignment = TextAlignmentOptions.MidlineLeft;
                    item.raycastTarget = false;
                    var price = DLWObjectWindowUi.Label(rect, "Price", priceInSol > 0 ? priceInSol + " SOL" : "—",
                        32f, new Vector2(.60f,.12f), new Vector2(.74f,.88f));
                    price.color = tradeGold;
                    price.alignment = TextAlignmentOptions.Center;
                    price.raycastTarget = false;
                    var trade = DLWObjectWindowUi.Button(rect, "TradeStack", buttonText,
                        () => StartCoroutine(Fetch(action, slot)), new Vector2(.75f,.18f), new Vector2(.97f,.82f));
                    DLWPhoneHudStyle.StationButton(trade);
                    trade.interactable = tradable;
                    trade.GetComponentInChildren<TMP_Text>(true).color = tradeGold;
                }
            }

            IEnumerator Fetch(string action, int slotIndex = -1)
            {
                button.interactable = false;
                qualification.interactable = false;
                stackControls.interactable = false;
                while (beaconTradeBusy && page != null) yield return null;
                if (page == null) yield break;
                beaconTradeBusy = true;
                string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                string token = ProfileService.GetCurrentSessionToken();
                string path = "/dynasty/world/blind-beacon/trade";
                string url = BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path);
                if (pendingBeaconTrade?.characterId != character || pendingBeaconTradeToken != token)
                    pendingBeaconTrade = null;
                bool sendTrade = action != null;
                if (sendTrade && (pendingBeaconTrade?.operation != action || pendingBeaconTrade.slotIndex != slotIndex))
                {
                    pendingBeaconTrade = new BeaconTradeRequest { operation = action, characterId = character,
                        expectedPrice = action == buyRepairKit ? current.repairKitPrice : action == sellRepairKit ? current.repairKitSellPrice :
                            action == operation ? (buy ? current.buyPrice : current.sellPrice) : 0,
                        slotIndex = slotIndex, transactionId = Guid.NewGuid().ToString("N") };
                    pendingBeaconTradeToken = token;
                }
                using var request = sendTrade ? new UnityWebRequest(url,"POST") :
                    UnityWebRequest.Get(url + "?characterId=" + UnityWebRequest.EscapeURL(character ?? ""));
                if (sendTrade)
                {
                    request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(pendingBeaconTrade)));
                    request.downloadHandler = new DownloadHandlerBuffer();
                    request.SetRequestHeader("Content-Type","application/json");
                }
                BackendEndpoints.ApplyClientVersionHeaders(request);
                ProfileService.ApplySessionAuthorization(request,token);
                request.timeout = 8;
                status.text = GameLocalization.Text("dlw.home.activity.loading");
                try { yield return request.SendWebRequest(); }
                finally { beaconTradeBusy = false; }
                if (character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                    token != ProfileService.GetCurrentSessionToken()) yield break;
                BeaconTradeResponse response = null;
                try { response = JsonUtility.FromJson<BeaconTradeResponse>(request.downloadHandler.text); }
                catch (ArgumentException) { }
                bool success = response?.success == true;
                if (sendTrade && (success || request.responseCode is >= 400 and < 500)) pendingBeaconTrade = null;
                if (success && sendTrade)
                {
                    DLWCharacterCharacteristicsRuntime.RefreshInventoryIfOpen();
                    if (response.shipCargo != null) DLWOnlineCapsuleCargoRuntime.Apply(response.shipCargo);
                    if (response.wallet != null) DLWImperialCurrencyService.ApplyServer(response.wallet);
                }
                if (page == null) yield break;
                current = success ? response : null;
                if (!success)
                {
                    RenderStacks(null);
                    qualification.gameObject.SetActive(false);
                    string error = response?.error switch
                    {
                        "Dock an active ship at Blind Beacon first" => "ship_required",
                        "Enter Blind Beacon first" or "Approach Blind Beacon dock first" => "approach",
                        _ => sendTrade && request.responseCode == 409 ? "changed" : "unavailable"
                    };
                    status.text = GameLocalization.Text(loc + error);
                    label.text = GameLocalization.Text("dlw.slums.quest.retry");
                    button.gameObject.SetActive(true);
                    button.interactable = true;
                    yield break;
                }
                RenderStacks(current);
                bool available = buy ? current.canBuy || current.canBuyRepairKit :
                    current.canSell || current.repairKitSellableSlotIndexes?.Length > 0;
                bool showQualification = !buy && (current.qualificationAvailable || current.qualificationActive);
                qualification.gameObject.SetActive(showQualification);
                status.text = GameLocalization.Text(loc + (current.requiresActiveShip ? "ship_required" :
                    sendTrade ? "done" : available ? (buy ? "cargo_purchase" :
                        current.repairKitSellableSlotIndexes?.Length > 0 ? "single_kit_sale" : "whole") :
                        buy ? "cannot_buy" : "cannot_sell"));
                if (showQualification)
                {
                    status.text = GameLocalization.Format(loc + "qualification", current.qualificationSold,
                        current.qualificationTarget, current.qualificationNextCeiling);
                    qualificationLabel.text = GameLocalization.Text(loc + (current.qualificationActive ? "claim" : "start"));
                    qualification.interactable = !current.qualificationActive ||
                        current.qualificationSold >= current.qualificationTarget;
                }
                button.gameObject.SetActive(false);
            }
        }

        internal static string SlumsStationTitle(string station) =>
            station switch
            {
                "DerelictHabitat_1" => DLWCrewTavernRuntime.LastLightTitle,
                BlindBeaconStationId => GameLocalization.Text("dlw.slums.info.beacon"),
                PersonalHangarStationId => GameLocalization.Text("dlw.slums.info.airlock"),
                "SlumsHive01" => GameLocalization.Text("dlw.slums.ui.warm"),
                "SlumsHive02" => GameLocalization.Text("dlw.slums.ui.dock"),
                "SlumsHive03" => GameLocalization.Text("dlw.slums.ui.tower"),
                "SpyGuildStation" => WarmCircuitStationTitle,
                _ => GameLocalization.Text("dlw.slums.ui.thief_title")
            };

        private void OpenSlumsStation(Step step, bool housing = false)
        {
            slumsStationStep = step;
            slumsStationWindow = DLWObjectWindowUi.Frame(ui, "SlumsStationWindow",
                SlumsStationTitle(step.station), () =>
                {
                    var activeShip = DLWPlayerShipHangarService.ActiveShip;
                    if (step.station == AsyaWorkshopStationId && IsAsyaCollectorActive &&
                        AsyaCollectorNeedsRepair(activeShip,DLWPlayerShipCatalog.Find(activeShip?.definitionId)))
                    {
                        ShowAsyaWorkshop(inspectAtOpen:true);
                        return;
                    }
                    LeaveDialogue();
                }, copper: step.station is "SlumsHive01" or "SlumsHive02" or "SlumsHive03" or "SpyGuildStation",
                spyGuild: false,
                thievesGuild: step.station == OldSignSellerStation);
            DLWObjectWindowUi.CenterStationTitle(slumsStationWindow);
            if (step.station == "SlumsHive01")
                SceneMusicController.SetHiveAmbience(this, true);
            Texture2D backdrop = global::DownloadedResources.Load<Texture2D>("DynastyLegacy/dlw_slums_background_v1");
            if (backdrop != null)
            {
                var art = new GameObject("StationBackdrop", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                art.transform.SetParent(slumsStationWindow, false);
                art.transform.SetAsFirstSibling();
                DLWMarketUi.SetAnchors(art.rectTransform, Vector2.zero, Vector2.one);
                art.texture = backdrop;
                art.color = new Color(.42f,.48f,.56f);
                art.raycastTarget = false;
            }
            ConfigureStationRoot();
            var station = slumsStationWindow;
            var warmSeamArt = step.station == "SlumsHive01" ? DLWWarmSeamLobbyArt.Build(station) : null;
            if (warmSeamArt != null) DLWWarmSeamModalBackdrop.Attach(station);
            var copperTowerArt = step.station == "SlumsHive03" ? DLWCopperTowerLobbyArt.Build(station) : null;
            if(copperTowerArt!=null)DLWStationEntranceTitle.Attach(station);
            var oldDockArt = step.station == "SlumsHive02" ? DLWOldDockLobbyArt.Build(station) : null;
            if(oldDockArt!=null)DLWStationEntranceTitle.Attach(station);
            var quietDrainArt = step.station == "ThievesGuildStation" ? DLWQuietDrainEntryArt.Build(station) : null;
            if(quietDrainArt!=null)DLWStationEntranceTitle.Attach(station);
            RectTransform contact = null;
            contact = StationSection(station, "StationContactWindow", GameLocalization.Text("dlw.slums.ui.contact"), HideContact);
            slumsContactWindow = contact;
            var page = new GameObject("StationConversation", typeof(RectTransform)).GetComponent<RectTransform>();
            page.SetParent(contact, false);
            DLWMarketUi.SetAnchors(page, new Vector2(.02f,.025f), new Vector2(.98f,.865f));
            embedded = window = page;
            embeddedCompleted = ShowSlumsConversation;
            BuildDialogueContent(largePortrait: true);
            DLWStationNpcDialogueTemplate.ApplyHeader(contact);
            var dialogueStandard=page.GetComponent<DLWSlumsDialogueStandard>();
            if(dialogueStandard!=null && step.station!="SlumsHive01")
            {
                string stationId=step.station;
                BindSector34IntroductionTab(dialogueStandard, stationId, stationId == "SlumsHive02" ? "sem-kel" : stationId == "SlumsHive03" ? "asya-kel" : "");
                dialogueStandard.SetActions(ShowSlumsJobs,HasStationWork(stationId)
                    ? (System.Action)(()=>ShowSlumsWorkWindow(stationId,openBoard:true)) : null);
            }
            if (oldDockArt != null) BuildSemRoomParcel(oldDockArt);
            bool spyGuild = step.station == DLWSpyContracts.GuildStationId;
            if (spyGuild) AddSpyGuildReputation((RectTransform)speakerName.transform.parent);
            RefreshSlumsContactIdentity();

            if (spyGuild)
            {
                BuildEnergyStationRoot(station);
                HideContact();
                return;
            }

            string serviceKey = step.station switch
            {
                "SlumsHive01" => "dlw.slums.service.housing",
                "SlumsHive02" => "dlw.slums.home.mail_storage",
                "SlumsHive03" => "dlw.slums.service.repair",
                "ThievesGuildStation" when DLWSpyContracts.ThievesUnlocked => "dlw.slums.ui.enter_guild",
                _ => null
            };
            bool hasLetters = step.station == "SlumsHive02";
            bool hasMiran = step.station == AsyaWorkshopStationId;
            bool hasShadowFoxVisit = step.station == "SpyGuildStation" || step.station == "ThievesGuildStation";
            bool hasGuildWater = step.station == "ThievesGuildStation";
            int sections = 2 + (serviceKey != null ? 1 : 0) + (hasLetters ? 1 : 0) + (hasGuildWater ? 1 : 0);
            int index = 0;
            const float gap = .025f;
            float height = (.75f - (sections - 1) * gap) / sections;
            var conversation = AddCard("Conversation", "dlw.slums.ui.contact", "contacts",
                "dlw.slums.station.contact_description", () =>
                {
                    if (hasMiran) ShowCopperTowerContacts();
                    else if (hasShadowFoxVisit) ShowGuildContacts();
                    else OpenAsyaContact();
                });
            if (hasGuildWater) BindQuietDrainSummary(conversation);
            // Old Dock shows Sem's quest state on his plaque, not as a duplicate
            // marker on the invisible Conversation hotspot.
            if (oldDockArt == null && copperTowerArt == null)
                DLWObjectActionRuntime.BindQuestTab(conversation,
                    () => SlumsQuestMarker(step.station) == "!",
                    () => SlumsQuestMarker(step.station) == ActiveQuestMarker, rightAligned: true);
            DLWObjectActionRuntime.BindActiveWorkCard(conversation, () => IsCurrentSlumsWorkTarget(step.station) ||
                (spyGuild && DLWSpyContracts.CourierTurnInAtLev));
            if (serviceKey != null)
            {
                var service = AddCard("HiveService", serviceKey, step.station == "SlumsHive03" ? "repair-station" : "house",
                    null, OpenService);

            }
            if (copperTowerArt != null)
            {
                DLWCopperTowerLobbyArt.Interaction(copperTowerArt, "AsyaCollector",
                    GameLocalization.Text(IsAsyaCollectorActive
                        ? "dlw.slums.asya_range.action_park" : "dlw.slums.workshop.board_collector"), () =>
                    {
                        if (NewHomeStage >= 5) ShowAsyaWorkshop(initialTab: 2, boardAtOpen: true);
                        else OpenService();
                    });
            }
            if (hasGuildWater)
            {
                if (quietDrainArt != null)
                {
                    DLWQuietDrainEntryArt.Interaction(quietDrainArt, "Workshop", QuietDrainText("workshop"),
                        () => OpenQuietDrainRoom(station, 0));
                    DLWQuietDrainEntryArt.Interaction(quietDrainArt, "Storage", QuietDrainText("warehouse"),
                        () => OpenQuietDrainRoom(station, 1));
                }
                else AddCard("Rooms", "dlw.quietdrain.rooms", "rooms", null, () => ShowQuietDrainRooms(station));
            }
            var work = AddCard("Work", "dlw.slums.station.work_professions", spyGuild ? DLWSpyContracts.WorkIconKey : "work-available",
                "dlw.slums.beacon.work_description", () => ShowSlumsWorkWindow(step.station));
            if (copperTowerArt == null) DLWObjectActionRuntime.BindWorkTab(work,
                () => HasStationWork(step.station) || DLWSpyContracts.HasStationWork(step.station),
                () => HasDailyStationWork(step.station) || DLWSpyContracts.HasDailyStationWork(step.station),
                spyGuild ? DLWSpyContracts.WorkIconKey : "work-available", preserveLayout: true);
            if (warmSeamArt != null)
            {
                conversation.GetComponent<DLWQuestTabIndicators>().CompactBadges = false;
                work.GetComponent<DLWQuestTabIndicators>().CompactBadges = false;
            }
            if (hasLetters)
                AddCard("Letters", "dlw.slums.service.mail", "postal-envelope", null, ShowLetters);
            HideContact();
            if (housing && serviceKey != null && (warmSeamArt == null || NewHomeStage >= 9)) OpenService();

            Button AddCard(string name, string title, string icon, string description, UnityEngine.Events.UnityAction onClick)
            {
                if (warmSeamArt != null)
                    return DLWWarmSeamLobbyArt.Card(warmSeamArt, name,
                        name == "Conversation" ? speakerName.text : GameLocalization.Text(title), icon, onClick,
                        available: name == "HiveService" ? () => NewHomeStage >= 9 :
                            name == "Work" ? () => HasStationWork(step.station) || HasDailyStationWork(step.station) ||
                                IsCurrentSlumsWorkTarget(step.station) : (Func<bool>)null,
                        questAvailable: name == "Conversation" ? () => SlumsQuestMarker(step.station) is "!" or ActiveQuestMarker :
                            name == "HiveService" ? () => NewHomeGiftDoorPending : (Func<bool>)null);
                if (oldDockArt != null)
                    return DLWOldDockLobbyArt.Interaction(oldDockArt, name,
                        name == "Conversation" ? GameLocalization.Text("dlw.slums.ui.sem") : GameLocalization.Text(title),
                        onClick, name == "Conversation" ? (UnityEngine.Events.UnityAction)ShowPostalWorkLicense : null,
                        name == "Conversation" ? () => SlumsQuestMarker(step.station) == "!" : null,
                        name == "Conversation" ? () => SlumsQuestMarker(step.station) == ActiveQuestMarker : null,
                        name == "Conversation" ? () => CampaignStep?.station == step.station ||
                            NewHomeDestination == step.station || IsCurrentSlumsWorkTarget(step.station) : null);
                if (copperTowerArt != null)
                    return DLWCopperTowerLobbyArt.Interaction(copperTowerArt, name,
                        name == "Conversation" ? GameLocalization.Text("dlw.slums.ui.contacts") : GameLocalization.Text(title),
                        name == "Conversation" ? (UnityEngine.Events.UnityAction)OpenAsyaContact : onClick,
                        name == "Conversation" ? () => SlumsQuestMarker(step.station) == "!" : null,
                        name == "Conversation" ? () => SlumsQuestMarker(step.station) == ActiveQuestMarker : null,
                        name == "Conversation" ? () => CampaignStep?.station == step.station ||
                            AsyaRangeStage is >= 0 and <= 2 || IsCurrentSlumsWorkTarget(step.station) : null,
                        name == "Work" ? () => HasStationWork(step.station) : null,
                        name == "Conversation" ? () =>
                        {
                            if (DLWMiranVisitRuntime.IsAtStation(AsyaWorkshopStationId)) ShowMiranMentor(station);
                        } : null);
                if (quietDrainArt != null)
                {
                    var plaque = DLWQuietDrainEntryArt.Interaction(quietDrainArt,
                        name == "Conversation" ? "Contact" : name == "HiveService" ? "Service" : "Work",
                        name == "Conversation" ? GameLocalization.Text("dlw.slums.ui.contacts") : GameLocalization.Text(title), onClick,
                        name == "Work" ? () => HasStationWork(step.station) || DLWSpyContracts.HasStationWork(step.station) : null,
                        name == "Conversation" ? () => Sector34IntroductionAt(step.station,"lina-voss") || CampaignStep?.station == step.station ||
                            SlumsQuestMarker(step.station) == ActiveQuestMarker : null);
                    if (name == "Conversation") BindQuietDrainLobbyNames(plaque, station);
                    return plaque;
                }
                float top = .85f - index++ * (height + gap);
                return DLWObjectWindowUi.StationMenuCard(station, name, GameLocalization.Text(title),
                    description == null ? null : GameLocalization.Text(description), icon, onClick, top - height, top);
            }

            void ShowCopperTowerContacts()
            {
                if (station.Find("CopperTowerContacts") != null) return;
                RectTransform contacts = null;
                contacts = StationSection(station, "CopperTowerContacts", GameLocalization.Text("dlw.slums.ui.contacts"), () =>
                {
                    contacts.gameObject.SetActive(false);
                    Destroy(contacts.gameObject);
                });
                var asya = DLWObjectWindowUi.StationMenuCard(contacts, "Asya", GameLocalization.Text("dlw.slums.ui.asya"),
                    GameLocalization.Text("dlw.slums.miran.asya_role"), "contacts", OpenAsyaContact, .53f, .77f);
                DLWObjectActionRuntime.BindQuestTab(asya, () => SlumsQuestMarker(step.station) == "!",
                    () => SlumsQuestMarker(step.station) == ActiveQuestMarker, rightAligned: true);
                var miranCard = DLWObjectWindowUi.StationMenuCard(contacts, "Miran", GameLocalization.Text("dlw.slums.miran.name"),
                    GameLocalization.Text("dlw.slums.miran.role"), "wrench", () => { if (DLWMiranVisitRuntime.IsAtStation(AsyaWorkshopStationId)) ShowMiranMentor(contacts); }, .23f, .47f);
                contacts.gameObject.AddComponent<DLWMiranContactPresence>().Configure(miranCard, () => contacts.Find("MiranMentorWindow"));
                foreach (var card in new[] { asya, miranCard })
                {
                    var caption = card.GetComponentInChildren<TMP_Text>();
                    DLWRadaMobileDialogue.StyleButton(card);
                    if (caption != null)
                    {
                        caption.enableAutoSizing = false;
                        caption.fontSize = 48f;
                        caption.margin = new Vector4(0f, 4f, 8f, 4f);
                    }
                    if (card.transform.Find("Description")?.GetComponent<TMP_Text>() is TMP_Text description)
                    {
                        description.fontSize = 36f;
                        description.color = new Color(.86f, .82f, .71f);
                    }
                }
            }

            void ShowGuildContacts()
            {
                if (hasGuildWater) { ShowQuietDrainContacts(station); return; }
                if (station.Find("GuildContacts") is RectTransform existing)
                {
                    existing.gameObject.SetActive(true);
                    existing.SetAsLastSibling();
                    return;
                }
                RectTransform contacts = null;
                contacts = StationSection(station,"GuildContacts",GameLocalization.Text("dlw.slums.ui.contact"),()=>
                {
                    contacts.gameObject.SetActive(false);
                    Destroy(contacts.gameObject);
                });
                DLWShadowFoxGuildContactCard presence = contacts.gameObject.AddComponent<DLWShadowFoxGuildContactCard>();
                DLWObjectWindowUi.StationMenuCard(contacts,"GuildHost",GameLocalization.Text(step.station == "SpyGuildStation" ? "dlw.slums.ui.lev" : "dlw.slums.ui.mira"),
                    null,"contacts",()=> { presence.DialogueClosed(); OpenAsyaContact(); },.53f,.78f);
                var fox = DLWObjectWindowUi.StationMenuCard(contacts,"ShadowFox",GameLocalization.Text("dlw.lastlight.fox.name"),
                    GameLocalization.Text("dlw.lastlight.fox.role"),"contacts",null,.23f,.48f);
                void ReturnToContacts()
                {
                    presence.DialogueClosed();
                    contact.gameObject.SetActive(false);
                    contacts.SetAsLastSibling();
                }
                presence.Configure(step.station,fox,()=>
                {
                    contact.SetAsLastSibling();
                    ShowShadowFoxGuildConversation(step.station,ReturnToContacts);
                },ReturnToContacts);
            }

            void OpenAsyaContact()
            {
                contact.SetAsLastSibling();
                ShowSlumsConversation();
                if(step.station=="SlumsHive01")SelectRadaHubCategory(3);
                else page.GetComponent<DLWSlumsDialogueStandard>()?.ShowCharacter();
            }

            void HideContact()
            {
                ++slumsJobsRequest;
                contact.gameObject.SetActive(false);
            }

            void OpenService()
            {
                switch (step.station)
                {
                    case "SlumsHive03" when NewHomeStage >= 5: ShowAsyaWorkshop(); return;
                    case "SlumsHive03" when NewHomeStage == 4: ShowAsyaIntroduction(); return;
                    case "SlumsHive02" when MailRegistered: ShowPostalStorageRoom(); return;
                    case "SlumsHive01" when NewHomeStage >= 9: ShowPersonalHome(); return;
                    case "ThievesGuildStation": DLWShadowsQuarterController.EnterThievesGuild(); return;
                }
                if (station.Find("HiveServiceWindow") != null) return;
                RectTransform service = null;
                service = StationSection(station, "HiveServiceWindow", GameLocalization.Text(serviceKey),
                    () => { service.gameObject.SetActive(false); Destroy(service.gameObject); });
                string message = step.station switch
                {
                    "SlumsHive03" => "dlw.slums.home.workshop_locked",
                    "SlumsHive02" => "dlw.slums.home.mail_locked",
                    _ => serviceKey + (FamilyDone ? "_description" : "_locked")
                };
                var body = DLWObjectWindowUi.Label(service, "ServiceDescription", GameLocalization.Text(message),
                    36f, new Vector2(.10f,.34f), new Vector2(.90f,.81f));
                body.alignment = TextAlignmentOptions.Center;
                if (step.station == "SlumsHive01" && FamilyDone)
                    DLWObjectWindowUi.Button(service, "DiscussHousing", GameLocalization.Text("dlw.slums.home.discuss"),
                        ShowNewHomeDiscussion, new Vector2(.27f,.15f), new Vector2(.73f,.27f));
            }
        }

        [Serializable] private sealed class LogisticsResponse
        {
            public long questResetRevision;
            public SemIntroAd introAd;
            public bool success, active, expired, unlocked;
            public int requiredSectorReputation, sectorReputation;
            public int deliveries, remainingSeconds, awarded, deliveryRemainingSeconds;
            public string error;
        }

        [Serializable] private sealed class SlumsWorkReward
        {
            public int solars, reputation;
            public float logistics, logisticsExperience, logisticsXp;
        }

        [Serializable] private sealed class SlumsWorkOffer
        {
            public string workId, id, kind;
            public string title;
            public bool timed, available;
            public int durationSeconds, cooldownRemainingSeconds, dailyBonusSolars;
            public string[] targets;
            public SlumsWorkReward reward, adReward, @base, ad;
        }

        [Serializable] private sealed class SlumsWorkActive
        {
            public string workId, id, runId, title, state, nextTargetId;
            public int progress, total, remainingSeconds;
            public bool rewardPending, timed;
            public long deadlineUnix;
            public string phase;
            public string[] navigationTargets, completedStops;
        }

        [Serializable] private sealed class SlumsWorkPendingReward
        {
            public string workId, runId, title;
            public bool adAvailable;
            public int dailyBonusSolars;
            public SlumsWorkReward @base, ad;
        }

        [Serializable] private sealed class SlumsWorkResponse
        {
            public bool success, unlocked, adAvailable, dailyBonusEnabled, perWorkDailyBonus;
            public string characterId, error, ticket, pendingAdTicket;
            public int cooldownRemainingSeconds, dailyBonusSolars;
            public long cooldownUntilUnix, serverTimeUnix;
            public bool lastExpired;
            public SlumsWorkOffer[] offers;
            public SlumsWorkActive active;
            public SlumsWorkPendingReward pendingReward;
            public SlumsWorkReward reward;
        }

        [Serializable] private sealed class SlumsWorkRequest
        {
            public string characterId, workId, runId, targetId, bonusTicket, adTicket, language;
        }

        private string semLogisticsCharacter, semLogisticsToken, semLogisticsMarker = "";
        private int semLogisticsRevision;
        private double logisticsDeadline;
        private bool logisticsIntroductory;
        private string slumsWorkCharacter, slumsWorkToken;
        private SlumsWorkResponse slumsWorkStatus;
        private double slumsWorkDeadline;
        private int slumsWorkRevision;

        private bool HasCurrentSlumsWorkStatus => slums && slumsWorkStatus?.success == true &&
            slumsWorkCharacter == DLWOnlineCharacterRosterService.ActiveCharacterId &&
            slumsWorkToken == ProfileService.GetCurrentSessionToken();

        private bool HasStationWork(string station) => (station == AsyaWorkshopStationId && HasAsyaFieldRepairStatus &&
            asyaFieldRepair.phase == "available") || HasCurrentSlumsWorkStatus &&
            station == "SlumsHive02" && slumsWorkStatus.unlocked &&
            slumsWorkStatus.active == null && slumsWorkStatus.pendingReward == null &&
            slumsWorkStatus.offers != null && Array.Exists(slumsWorkStatus.offers, offer => offer.cooldownRemainingSeconds <= 0);

        private bool HasDailyStationWork(string station) => station != AsyaWorkshopStationId && HasStationWork(station) &&
            slumsWorkStatus?.offers != null &&
            Array.Exists(slumsWorkStatus.offers, offer => offer.cooldownRemainingSeconds <= 0 &&
                DailyBonusForOffer(offer, slumsWorkStatus) > 0);

        private static int DailyBonusForOffer(SlumsWorkOffer offer, SlumsWorkResponse response) =>
            response.perWorkDailyBonus ? Mathf.Max(0, offer.dailyBonusSolars) :
            response.dailyBonusEnabled ? Mathf.Max(0, response.dailyBonusSolars) : 0;

        private int ActiveSlumsWorkSeconds => HasCurrentSlumsWorkStatus && slumsWorkStatus.active != null &&
            slumsWorkDeadline > 0 ? Mathf.Max(0, Mathf.CeilToInt((float)(slumsWorkDeadline - Time.realtimeSinceStartupAsDouble))) : 0;

        private static float SlumsWorkLogistics(SlumsWorkReward reward) =>
            reward == null ? 0f : reward.logistics != 0f ? reward.logistics :
                reward.logisticsXp != 0f ? reward.logisticsXp : reward.logisticsExperience;

        private static string SlumsWorkId(SlumsWorkActive active) =>
            active == null ? null : !string.IsNullOrEmpty(active.workId) ? active.workId : active.id;

        private static string SlumsWorkId(SlumsWorkOffer offer) =>
            offer == null ? null : !string.IsNullOrEmpty(offer.workId) ? offer.workId : offer.id;

        private void ApplySlumsWorkStatus(string character, string token, SlumsWorkResponse response)
        {
            if (HasCurrentSlumsWorkStatus && response?.lastExpired == true && !slumsWorkStatus.lastExpired)
            {
                DLWScrapPickupFeed.RefreshQuestItems();
                DLWScrapPickupFeed.RefreshSlumsReputation();
            }
            if (HasCurrentSlumsWorkStatus && slumsWorkStatus.pendingReward != null && response?.pendingReward == null)
                DLWScrapPickupFeed.RefreshSlumsReputation();
            slumsWorkRevision++;
            slumsWorkCharacter = character;
            slumsWorkToken = token;
            slumsWorkStatus = response;
            slumsWorkDeadline = response?.active != null && response.active.remainingSeconds > 0
                ? Time.realtimeSinceStartupAsDouble + response.active.remainingSeconds : 0;
            if (slumsStationWindow == null || next == null || !next.gameObject.activeInHierarchy ||
                next.GetComponentInChildren<TMP_Text>(true).text != GameLocalization.Text("dlw.slums.ui.jobs")) return;

            string station = slumsStationWindow.name == "BlindBeaconWindow" ? BlindBeaconStationId : slumsStationStep?.station;
            if (string.IsNullOrEmpty(station)) return;
            SetAnswerMarker(next, SlumsQuestMarker(station));
            FitSlumsConversationButtons();
        }

        private static IEnumerator SendSlumsWorkRequest(string character, string token, string operation,
            SlumsWorkRequest body, Action<SlumsWorkResponse> completed)
        {
            if (operation == "accept" && BlockCollectorQuestAcceptance())
            {
                completed(new SlumsWorkResponse { error = CollectorQuestLocked });
                yield break;
            }
            string path = "/dynasty/world/characters/slums-work/" + operation;
            string url = BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path);
            body ??= new SlumsWorkRequest();
            body.characterId = character;
            using var request = new UnityWebRequest(url, "POST");
            request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(body)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, token);
            request.timeout = 8;
            yield return request.SendWebRequest();
            SlumsWorkResponse response = null;
            try { response = JsonUtility.FromJson<SlumsWorkResponse>(request.downloadHandler.text); }
            catch (ArgumentException) { }
            if (response != null)
            {
                // JsonUtility can materialize a JSON null as an empty serializable object.
                if (response.active?.workId is not ("timed_shift" or "return_run"))
                    response.active = null;
                if (response.pendingReward?.workId is not ("timed_shift" or "return_run") ||
                    string.IsNullOrEmpty(response.pendingReward.runId))
                    response.pendingReward = null;
            }
            if (response?.success == true && character == DLWOnlineCharacterRosterService.ActiveCharacterId &&
                token == ProfileService.GetCurrentSessionToken())
            {
                if (operation is "accept" or "handoff") DLWScrapPickupFeed.RefreshQuestItems();
                if (operation == "claim") DLWScrapPickupFeed.RefreshSlumsReputation();
            }
            completed(response);
        }

        private IEnumerator RefreshSlumsWorkStatus(string character, string token, Action<SlumsWorkResponse> completed)
        {
            SlumsWorkResponse response = null;
            yield return SendSlumsWorkRequest(character, token, "status", null, result => response = result);
            if (response?.success == true && character == DLWOnlineCharacterRosterService.ActiveCharacterId &&
                token == ProfileService.GetCurrentSessionToken())
                ApplySlumsWorkStatus(character, token, response);
            completed?.Invoke(response);
        }

        private bool HasCurrentLogisticsStatus => slums &&
            semLogisticsCharacter == DLWOnlineCharacterRosterService.ActiveCharacterId &&
            semLogisticsToken == ProfileService.GetCurrentSessionToken();

        private int ActiveLogisticsSeconds => HasCurrentLogisticsStatus
            ? Mathf.Max(0, Mathf.CeilToInt((float)(logisticsDeadline - Time.realtimeSinceStartupAsDouble))) : 0;

        private string SemLogisticsMarker(string station) =>
            station == "SlumsHive02" && HasCurrentLogisticsStatus ? semLogisticsMarker : "";

        private static string LogisticsTimer(int seconds) =>
            GameLocalization.Format("dlw.slums.logistics.timer", $"{seconds / 60}:{seconds % 60:00}");

        private static string LogisticsCooldown(LogisticsResponse response)
        {
            string wait = GameLocalization.Format("dlw.slums.logistics.cooldown", (response.remainingSeconds + 59) / 60);
            return response.expired ? GameLocalization.Text("dlw.slums.logistics.expired") + "\n" + wait : wait;
        }

        private IEnumerator RefreshSemLogisticsMarkers(Func<bool> nearby)
        {
            while (this != null)
            {
                string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                string token = ProfileService.GetCurrentSessionToken();
                bool atBeacon = slumsStationWindow != null && slumsStationWindow.name == "BlindBeaconWindow";
                bool atSem = !atBeacon && slumsStationWindow != null && slumsStationStep?.station == "SlumsHive02";
                if (string.IsNullOrEmpty(character) || string.IsNullOrEmpty(token))
                {
                    semLogisticsMarker = "";
                    yield return new WaitForSecondsRealtime(.5f);
                    continue;
                }

                int revision = semLogisticsRevision;
                yield return SendLogisticsRequest(character, token, "status", response =>
                {
                    if (revision != semLogisticsRevision || response?.success != true ||
                        character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                        token != ProfileService.GetCurrentSessionToken()) return;

                    string previous = SemLogisticsMarker("SlumsHive02");
                    ApplySemLogisticsStatus(character, token, response);

                    if (slumsStationWindow == null || next == null || !next.gameObject.activeInHierarchy ||
                        next.GetComponentInChildren<TMP_Text>(true).text != GameLocalization.Text("dlw.slums.ui.jobs")) return;

                    if (slumsStationWindow.name == "BlindBeaconWindow")
                        SetAnswerMarker(next, SlumsQuestMarker(BlindBeaconStationId));
                    else if (slumsStationStep?.station == "SlumsHive02" && previous != semLogisticsMarker)
                        SetAnswerMarker(next, SlumsQuestMarker("SlumsHive02"));
                    else return;
                    FitSlumsConversationButtons();
                });
                yield return new WaitForSecondsRealtime(nearby() || atSem || atBeacon || ActiveLogisticsSeconds > 0 ? 5f : 15f);
            }
        }

        private IEnumerator RefreshSlumsWorkLoop()
        {
            while (this != null)
            {
                string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                string token = ProfileService.GetCurrentSessionToken();
                if (!string.IsNullOrEmpty(character) && !string.IsNullOrEmpty(token))
                    yield return RefreshSlumsWorkStatus(character, token, null);
                else
                {
                    slumsWorkStatus = null;
                    slumsWorkCharacter = slumsWorkToken = null;
                }
                yield return new WaitForSecondsRealtime(HasCurrentSlumsWorkStatus &&
                    (slumsWorkStatus.active != null || slumsWorkStatus.pendingReward != null) ? 5f : 20f);
            }
        }

        private void ApplySemLogisticsStatus(string character, string token, LogisticsResponse response)
        {
            if(ApplySemQuestReset(response.questResetRevision))
            {
                slumsWorkStatus=null;
                if(slumsStationWindow!=null || window!=null) LeaveDialogue();
                StartCoroutine(DLWOnlineCharacterRosterService.Refresh((_,__)=>{}));
            }
            if (response.awarded > 0 || (response.expired && HasCurrentLogisticsStatus && logisticsDeadline > 0))
                DLWScrapPickupFeed.RefreshSlumsReputation();
            semLogisticsRevision++;
            semLogisticsCharacter = character;
            semLogisticsToken = token;
            semIntroBonusAvailable = response.deliveries > 0 && response.introAd?.claimed != true;
            semLogisticsDeliveries = response.deliveries;
            semLogisticsUnlocked = response.unlocked;
            logisticsIntroductory = response.deliveries == 0;
            logisticsDeadline = response.active && response.deliveryRemainingSeconds > 0
                ? Time.realtimeSinceStartupAsDouble + response.deliveryRemainingSeconds : 0;
            semLogisticsMarker = response.deliveries != 0 ? "" : response.active ? ActiveQuestMarker :
                response.remainingSeconds == 0 ? "!" : "";
        }

        private static IEnumerator SendLogisticsRequest(string character, string token, string operation,
            Action<LogisticsResponse> completed)
        {
            if (operation == "accept" && BlockCollectorQuestAcceptance())
            {
                completed(new LogisticsResponse { error = CollectorQuestLocked });
                yield break;
            }
            string url = BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, "/dynasty/world/characters/slums-logistics");
            using var request = new UnityWebRequest(url, "POST");
            request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(
                new NewHomeRequest { characterId = character, action = operation })));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, token);
            request.timeout = 8;
            yield return request.SendWebRequest();
            LogisticsResponse response = null;
            try { response = JsonUtility.FromJson<LogisticsResponse>(request.downloadHandler.text); }
            catch (ArgumentException) { }
            if (response?.success == true && operation != "status") DLWScrapPickupFeed.RefreshQuestItems();
            completed(response);
        }

        private void OpenLogisticsWork(RectTransform parent, bool receiving)
        {
            if (receiving) { OpenSemParcelTransfer(parent); return; }
            if (parent == null || parent.Find("LogisticsWork") != null) return;
            RectTransform panel = null;
            void CloseWork()
            {
                panel.gameObject.SetActive(false);
                Destroy(panel.gameObject);
            }
            panel = FullStationOverlay(parent, "LogisticsWork",
                GameLocalization.Text(receiving ? "dlw.slums.ui.jobs" : "dlw.slums.ui.work"), CloseWork);
            var content = panel;
            if (receiving)
            {
                var speakerCard = new GameObject("KeremSpeaker", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                speakerCard.transform.SetParent(panel, false);
                DLWPhoneHudStyle.GlassPanel(speakerCard, 22f);
                speakerCard.raycastTarget = false;
                DLWMarketUi.SetAnchors(speakerCard.rectTransform, new Vector2(.035f,.085f), new Vector2(.30f,.86f));
                var portraitArea = new GameObject("PortraitArea", typeof(RectTransform)).GetComponent<RectTransform>();
                portraitArea.SetParent(speakerCard.transform, false);
                DLWMarketUi.SetAnchors(portraitArea, new Vector2(.10f,.26f), new Vector2(.90f,.93f));
                var avatar = new GameObject("Avatar", typeof(RectTransform), typeof(AspectRatioFitter))
                    .GetComponent<RectTransform>();
                avatar.SetParent(portraitArea, false);
                var fit = avatar.GetComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fit.aspectRatio = 1f;
                var picture = new GameObject("PictureWindow", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                picture.transform.SetParent(avatar, false);
                picture.preserveAspect = true;
                picture.raycastTarget = false;
                DLWDialoguePortraitFrame.Decorate(avatar);
                SetKeremPortrait(picture);
                var speaker = DLWObjectWindowUi.Label(speakerCard.transform, "Speaker",
                    GameLocalization.Text("dlw.slums.beacon.trader"), 40f, new Vector2(.06f,.12f), new Vector2(.94f,.27f));
                speaker.alignment = TextAlignmentOptions.Center;
                speaker.fontStyle = FontStyles.Bold;
                speaker.color = new Color(1f,.78f,.43f);

                content = new GameObject("DeliveryContent", typeof(RectTransform)).GetComponent<RectTransform>();
                content.SetParent(panel, false);
                DLWMarketUi.SetAnchors(content, new Vector2(.33f,.085f), new Vector2(.95f,.86f));
            }

            var title = DLWObjectWindowUi.Label(content, "QuestTitle", "", receiving ? 52f : 44f,
                new Vector2(.06f,receiving ? .79f : .68f), new Vector2(.94f,receiving ? .98f : .87f));
            title.alignment = TextAlignmentOptions.Center;
            if (receiving) title.fontStyle = FontStyles.Bold;
            var detail = DLWObjectWindowUi.Label(content, "Instructions", "", receiving ? 42f : 32f,
                new Vector2(.07f,receiving ? .43f : .33f), new Vector2(.93f,receiving ? .78f : .67f));
            detail.alignment = TextAlignmentOptions.Center;
            detail.textWrappingMode = TextWrappingModes.Normal;
            var status = DLWObjectWindowUi.Label(content, "Status", "", receiving ? 38f : 28f,
                new Vector2(.07f,receiving ? .24f : .20f), new Vector2(.93f,receiving ? .40f : .32f));
            status.alignment = TextAlignmentOptions.Center;
            var button = DLWObjectWindowUi.Button(content, "Action", "", () => { },
                receiving ? new Vector2(.19f,.025f) : new Vector2(.31f,.07f),
                receiving ? new Vector2(.81f,.16f) : new Vector2(.69f,.18f));
            DLWPhoneHudStyle.StationButton(button);
            if (receiving)
            {
                var caption = button.GetComponentInChildren<TMP_Text>(true);
                caption.fontSizeMin = 28f;
                caption.fontSizeMax = 38f;
                caption.fontStyle = FontStyles.Bold;
            }
            int requestRevision = 0;
            StartCoroutine(Send("status"));

            IEnumerator Send(string operation)
            {
                int revision = ++requestRevision;
                button.interactable = false;
                status.text = GameLocalization.Text("dlw.home.activity.loading");
                string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                string token = ProfileService.GetCurrentSessionToken();
                LogisticsResponse response = null;
                yield return SendLogisticsRequest(character, token, operation, result => response = result);
                if (panel == null || !panel.gameObject.activeInHierarchy) yield break;
                if (character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                    token != ProfileService.GetCurrentSessionToken())
                {
                    CloseWork();
                    yield break;
                }
                if (response?.success != true)
                {
                    status.text = GameLocalization.Text(response?.error switch
                    {
                        CollectorQuestLocked => "dlw.slums.asya_range.quest_locked",
                        "character-inventory-full" => "dlw.slums.logistics.inventory_full",
                        _ => "dlw.slums.quest.retry"
                    });
                    NoraOption(button, GameLocalization.Text("dlw.slums.quest.retry"), () => StartCoroutine(Send(operation)));
                    button.interactable = true;
                    yield break;
                }
                ApplySemLogisticsStatus(character, token, response);
                bool introductory = response.deliveries == 0 || (response.deliveries == 1 && response.awarded > 0);
                title.text = receiving && !response.active && response.awarded == 0 ? "" :
                    GameLocalization.Text(introductory ? "dlw.slums.logistics.first" : "dlw.slums.logistics.repeat");
                if (!receiving && response.deliveries == 0)
                {
                    title.text = "";
                    detail.text = GameLocalization.Text("dlw.slums.logistics.ask_sem");
                    status.text = "";
                    NoraOption(button, GameLocalization.Text("dlw.slums.ui.back"), CloseWork);
                    button.interactable = true;
                    yield break;
                }
                if (response.awarded > 0)
                {
                    detail.text = GameLocalization.Text(introductory ? "dlw.slums.logistics.unlocked" : "dlw.slums.logistics.completed");
                    DLWMarketUi.SetAnchors(detail.rectTransform, new Vector2(.07f,.50f), new Vector2(.93f,.76f));
                    status.gameObject.SetActive(false);
                    Sprite coin = global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath);
                    AddLogisticsRewardRow(content, "Payment", introductory ? .32f : .24f,
                        introductory ? .46f : .43f, coin, 58f,
                        coin != null ? "dlw.slums.logistics.offer_reward" : "dlw.slums.logistics.reward",
                        new Color(1f,.78f,.30f), 36f);
                    if (introductory)
                        AddLogisticsRewardRow(content, "Profession", .17f, .32f,
                            global::DownloadedResources.Load<Sprite>("DynastyLegacy/SkillIcons/logistics"), 84f,
                            "dlw.professions.skill.logistics", new Color(.88f,.94f,1f), 38f);
                    NoraOption(button, GameLocalization.Text("dlw.slums.ui.back"), CloseWork);
                    button.interactable = true;
                    AudioClip clip = global::DownloadedResources.Load<AudioClip>("DynastyLegacy/quest_completion");
                    if (clip != null && (AppSettings.I == null || AppSettings.I.SoundEnabled))
                        panel.gameObject.AddComponent<AudioSource>().PlayOneShot(clip);
                    StartCoroutine(DLWOnlineCharacterRosterService.Refresh((_, __) => { }));
                    yield break;
                }
                status.text = response.active || (!receiving && response.remainingSeconds == 0)
                    ? GameLocalization.Text("dlw.slums.logistics.reward") : "";
                if (receiving)
                {
                    detail.text = response.expired && response.remainingSeconds > 0 ? LogisticsCooldown(response) :
                        GameLocalization.Text(response.active ? "dlw.slums.logistics.handoff" : "dlw.slums.logistics.no_parcel");
                    NoraOption(button, GameLocalization.Text(response.active ? "dlw.slums.logistics.deliver" : "dlw.slums.ui.back"),
                        () => { if (response.active) StartCoroutine(Send("deliver")); else CloseWork(); },
                        response.active ? ActiveQuestMarker : "");
                }
                else
                {
                    detail.text = GameLocalization.Text(response.active ? "dlw.slums.logistics.in_transit" :
                        introductory ? "dlw.slums.logistics.offer_first" : "dlw.slums.logistics.offer_repeat");
                    bool available = !response.active && response.remainingSeconds == 0;
                    if (available) detail.text += "\n\n" + GameLocalization.Text("dlw.slums.logistics.urgent_rules");
                    NoraOption(button, GameLocalization.Text(available ? "dlw.slums.logistics.accept" : "dlw.slums.ui.back"),
                        () => { if (available) StartCoroutine(Send("accept")); else CloseWork(); },
                        available ? "!" : "");
                    if (!response.active && response.remainingSeconds > 0)
                        status.text = LogisticsCooldown(response);
                    if (operation == "accept" && response.active) PlayQuestSound();
                }
                button.interactable = true;
                if (!response.active) yield break;
                while (panel != null && panel.gameObject.activeInHierarchy && requestRevision == revision &&
                    HasCurrentLogisticsStatus && ActiveLogisticsSeconds > 0)
                {
                    status.text = LogisticsTimer(ActiveLogisticsSeconds);
                    yield return new WaitForSecondsRealtime(.25f);
                }
                if (panel != null && panel.gameObject.activeInHierarchy && requestRevision == revision &&
                    HasCurrentLogisticsStatus)
                    StartCoroutine(Send("status"));
            }
        }

        private void ShowLetters()
        {
            if (slumsStationWindow == null || slumsStationWindow.Find("Letters") != null) return;
            MailboxBootstrap.EnsureForCurrentScene();
            var mailbox = MailboxService.I;
            RectTransform panel = null;
            panel = StationSection(slumsStationWindow, "Letters", GameLocalization.Text("mail.inbox"),
                () => { panel.gameObject.SetActive(false); Destroy(panel.gameObject); });
            var readingArea = new GameObject("LetterReadingArea", typeof(RectTransform)).GetComponent<RectTransform>();
            readingArea.SetParent(panel, false);
            DLWMarketUi.SetAnchors(readingArea, new Vector2(.10f,.23f), new Vector2(.90f,.79f));
            var letter = DLWObjectWindowUi.ScrollText(readingArea, "Letter", 36f);
            var reader = FullStationOverlay(panel, "LetterReader", GameLocalization.Text("mail.inbox"), CloseReader);
            readingArea.SetParent(reader, false);
            DLWMarketUi.SetAnchors(readingArea, new Vector2(.08f,.38f), new Vector2(.92f,.85f));
            reader.gameObject.SetActive(false);

            var work = DLWObjectWindowUi.Button(panel, "PostalWorkTab", GameLocalization.Text("dlw.slums.ui.work"),
                () => OpenLogisticsWork(panel, false), new Vector2(.66f,.77f), new Vector2(.945f,.86f));
            DLWPhoneHudStyle.StationButton(work);
            DLWPhoneHudStyle.Tab(work, false);
            void CloseReader() => readingArea.parent.gameObject.SetActive(false);
            var columns = new TMP_Text[2];
            var mailPages = new RectTransform[2];
            var mailTabs = new Button[2];
            string[] mailTabKeys = { "dlw.mail.unread", "dlw.mail.read" };
            for (int i = 0; i < 2; i++)
            {
                int tabIndex = i;
                float x = .05f + i * .305f;
                mailTabs[i] = DLWObjectWindowUi.Button(panel, "MailTab_" + i, GameLocalization.Text(mailTabKeys[i]),
                    () => SelectMailTab(tabIndex), new Vector2(x,.77f), new Vector2(x+.285f,.86f));
                DLWPhoneHudStyle.StationButton(mailTabs[i]);
                var surface = new GameObject("MailColumn", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                var area = surface.rectTransform;
                mailPages[i] = area;
                area.SetParent(panel, false);
                DLWMarketUi.SetAnchors(area, new Vector2(.05f,.08f), new Vector2(.95f,.75f));
                DLWPhoneHudStyle.GlassPanel(surface, 22f);
                columns[i] = DLWObjectWindowUi.ScrollText(area, "Messages", 30f);
                columns[i].richText = true;
                columns[i].raycastTarget = true;
            }
            HomeLetter home = null;
            MailboxMessageData selected = null;
            bool guide = false, busy = false;
            var attachments = new GameObject("LetterAttachments", typeof(RectTransform)).GetComponent<RectTransform>();
            attachments.SetParent(reader, false);
            DLWMarketUi.SetAnchors(attachments, new Vector2(.19f,.15f), new Vector2(.81f,.26f));
            var coupon = new GameObject("Coupon", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            coupon.rectTransform.SetParent(attachments, false);
            DLWMarketUi.SetAnchors(coupon.rectTransform, new Vector2(.07f,.10f), new Vector2(.30f,.90f));
            coupon.texture = global::DownloadedResources.Load<Texture2D>("DynastyLegacy/dlw_home_ration_coupon");
            coupon.raycastTarget = false;
            if (coupon.texture != null)
            {
                var aspect = coupon.gameObject.AddComponent<AspectRatioFitter>();
                aspect.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
                aspect.aspectRatio = (float)coupon.texture.width / coupon.texture.height;
            }
            DLWObjectWindowUi.Label(attachments, "CouponCount", "×5", 30f,
                new Vector2(.32f,0f), new Vector2(.46f,1f));
            var coin = new GameObject("SOL", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            coin.rectTransform.SetParent(attachments, false);
            DLWMarketUi.SetAnchors(coin.rectTransform, new Vector2(.55f,.08f), new Vector2(.67f,.92f));
            coin.sprite = global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath);
            coin.preserveAspect = true;
            coin.raycastTarget = false;
            DLWObjectWindowUi.Label(attachments, "Money", "100 SOL", 30f,
                new Vector2(.69f,0f), new Vector2(.95f,1f));
            var claim = DLWObjectWindowUi.Button(reader, "Claim", GameLocalization.Text("mail.claim"),
                () => { }, new Vector2(.33f,.05f), new Vector2(.67f,.15f));
            var claimLabel = claim.GetComponentInChildren<TMP_Text>();
            DLWPhoneHudStyle.StationButton(claim);
            DLWMarketUi.SetAnchors(claimLabel.rectTransform, Vector2.zero, Vector2.one);
            claimLabel.margin = new Vector4(16f, 4f, 16f, 4f);
            claimLabel.alignment = TextAlignmentOptions.Center;
            claimLabel.fontStyle = FontStyles.Bold;
            claimLabel.enableAutoSizing = false;
            claimLabel.textWrappingMode = TextWrappingModes.NoWrap;
            claimLabel.fontSize = 42f;
            claimLabel.fontSizeMin = 30f;
            claimLabel.fontSizeMax = 42f;
            var delete = DLWObjectWindowUi.Button(reader, "Delete", GameLocalization.Text("dlw.mail.delete"), () => { },
                new Vector2(.33f,.05f), new Vector2(.67f,.15f));
            claim.onClick.AddListener(() => StartCoroutine(Request("home_letter_claim")));
            delete.onClick.AddListener(Delete);
            foreach (var column in columns)
                column.gameObject.AddComponent<MailLinkClick>().Opened = Open;
            SelectMailTab(0);
            reader.SetAsLastSibling();
            letter.richText = false;
            mailbox?.RefreshFromServer();
            StartCoroutine(Request("home_letter"));
            StartCoroutine(Refresh());

            void SelectMailTab(int index)
            {
                for (int i = 0; i < mailTabs.Length; i++)
                {
                    mailPages[i].gameObject.SetActive(i == index);
                    DLWPhoneHudStyle.Tab(mailTabs[i], i == index);
                }
            }

            void Open(string id)
            {
                if (busy) return;
                guide = id == "guide";
                selected = guide ? null : mailbox?.GetMailbox()?.FindInboxMessage(id);
                if (!guide && selected == null) return;
                reader.gameObject.SetActive(true);
                readingArea.GetComponent<ScrollRect>().verticalNormalizedPosition = 1f;
                if (guide && home?.read != true) StartCoroutine(Request("home_letter_read"));
                if (selected != null) mailbox.MarkRead(selected.Id);
                Render();
            }

            void Delete()
            {
                if (busy) return;
                if (guide) StartCoroutine(Request("home_letter_delete"));
                else if (selected != null && mailbox.DeleteInboxMessage(selected.Id, out string _))
                { selected = null; CloseReader(); Render(); }
            }

            IEnumerator Refresh()
            {
                while (panel != null && panel.gameObject.activeInHierarchy)
                {
                    Render();
                    yield return new WaitForSecondsRealtime(.5f);
                }
            }

            void Render()
            {
                DLWMarketUi.SetAnchors(claim.image.rectTransform, new Vector2(.33f,.05f), new Vector2(.67f,.15f));
                attachments.gameObject.SetActive(guide && home?.visible == true);
                claim.gameObject.SetActive(guide && home?.visible == true && !home.claimed);
                delete.gameObject.SetActive(guide ? home?.visible == true && home.claimed : selected != null);
                var lists = new[] { new System.Text.StringBuilder(), new System.Text.StringBuilder() };
                string guideDate = home != null && home.receivedAt > 0
                    ? DateTimeOffset.FromUnixTimeMilliseconds(home.receivedAt).ToLocalTime().ToString("g") : "";
                if (home?.visible == true) Add(home.read, "guide", GameLocalization.Text("dlw.mail.home_subject"), guideDate);
                var inbox = mailbox?.GetMailbox()?.Inbox;
                if (inbox != null)
                    foreach (var message in inbox)
                        if (message != null) Add(message.IsRead, message.Id, message.Subject, FormatMailDate(message.CreatedAtUtc));
                for (int i = 0; i < 2; i++)
                    columns[i].text = lists[i].Length == 0 ? GameLocalization.Text("mail.inbox_empty") : lists[i].ToString();
                letter.text = guide && home?.visible == true
                    ? MailHeading(GameLocalization.Text("dlw.mail.home_subject"), GameLocalization.Text("dlw.mail.guide"), guideDate) + GameLocalization.Text("dlw.mail.home_body")
                    : selected != null ? MailHeading(selected.Subject, selected.SenderName, FormatMailDate(selected.CreatedAtUtc)) + selected.Body
                        : GameLocalization.Text("mail.select_message");

                void Add(bool read, string id, string subject, string date)
                {
                    var list = lists[read ? 1 : 0];
                    if (list.Length > 0) list.Append("\n\n");
                    list.Append("<link=\"").Append(id.Replace("\"", "")).Append("\"><u>")
                        .Append(subject.Replace("<", "‹").Replace(">", "›")).Append("</u></link>");
                    if (!string.IsNullOrEmpty(date)) list.Append("  ·  ").Append(date);
                }
            }

            IEnumerator Request(string action)
            {
                if (busy) yield break;
                busy = true;
                string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                string token = ProfileService.GetCurrentSessionToken();
                using var request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                    "/dynasty/world/characters/new-home"), "POST");
                request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(
                    new NewHomeRequest { action = action, characterId = character })));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                BackendEndpoints.ApplyClientVersionHeaders(request);
                ProfileService.ApplySessionAuthorization(request, token);
                request.timeout = 8;
                yield return request.SendWebRequest();
                busy = false;
                if (panel == null || character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                    token != ProfileService.GetCurrentSessionToken()) yield break;
                if (!BackendEndpoints.RequestFailed(request))
                {
                    home = JsonUtility.FromJson<HomeLetterResponse>(request.downloadHandler.text)?.letter;
                    if (action == "home_letter_delete" && home?.visible == false) CloseReader();
                }
                if (home?.read == true && CampaignKey != null)
                {
                    PlayerPrefs.SetInt(CampaignKey + ".guideLetterRead", 1);
                    PlayerPrefs.Save();
                }
                Render();
            }
        }

        private static string FormatMailDate(string value) =>
            DateTimeOffset.TryParse(value, out var date) ? date.ToLocalTime().ToString("g") : "";

        private static string MailHeading(string subject, string sender, string date) =>
            subject + "\n" + GameLocalization.Text("mail.from") + " " + sender +
            (string.IsNullOrEmpty(date) ? "" : "\n" + GameLocalization.Text("dlw.mail.received") + " " + date) + "\n\n";

        [Serializable] private sealed class HomeLetter { public bool visible, read, claimed; public long receivedAt; }
        [Serializable] private sealed class HomeLetterResponse { public HomeLetter letter; }

        internal static string NewHomeObjectiveText
        {
            get
            {
                if(NewHomeGiftActive)return NewHomeGiftStage==1?HomeGiftText("rada_objective"):NewHomeGiftStage==3?HomeGiftText("door_objective"):HomeGiftText(HomeRestoredRoomCount==3?"restoration_done":"restore_rooms");
                if (NewHomeCompleted) return "";
                int scrap = DLWOnlineCapsuleCargoRuntime.MetalScrapInHold;
                return NewHomeStage == 6 && scrap < 50
                    ? GameLocalization.Format("dlw.slums.home.scrap_progress", scrap)
                    : GameLocalization.Text(NewHomeObjectiveKey);
            }
        }

        private static string NewHomeObjectiveKey => NewHomeStage switch
        {
            1 => "dlw.slums.home.prepare",
            2 => "dlw.slums.home.pickup_objective",
            3 => "dlw.slums.home.deliver",
            6 => "dlw.slums.home.scrap_delivery",
            7 => "dlw.slums.home.return_ship",
            8 => "dlw.slums.home.claim_home",
            _ => "dlw.slums.home.visit_workshop"
        };

        internal static int NewHomeStage => SaveKey == null ? 0 :
            PlayerPrefs.GetInt(SaveKey + ".slums.newHomeStage", 0);
        internal static bool NewHomeCompleted => NewHomeStage >= 9 && (!NewHomeGiftActive || HomeRestoredRoomCount==3);

        private bool MailRegistered => CampaignKey != null && PlayerPrefs.GetInt(CampaignKey + ".mailRegistered", 0) != 0;

        private void ShowMiranMentor(RectTransform station)
        {
            if (!DLWMiranVisitRuntime.IsAtStation(AsyaWorkshopStationId) || station.Find("MiranMentorWindow") != null) return;
            RectTransform mentor = null;
            mentor = StationSection(station, "MiranMentorWindow", GameLocalization.Text("dlw.slums.miran.name"),
                () => CloseMiranPage(mentor));
            var portraitPanel = DLWMarketUi.CreateImage(mentor, "PortraitPanel", Color.white);
            DLWPhoneHudStyle.GlassPanel(portraitPanel, 20f);
            var portraitRect = portraitPanel.rectTransform;
            DLWMarketUi.SetAnchors(portraitRect, new Vector2(.05f,.15f), new Vector2(.33f,.84f));
            var portraitArea = new GameObject("MiranPortraitArea", typeof(RectTransform)).GetComponent<RectTransform>();
            portraitArea.SetParent(portraitRect, false);
            DLWMarketUi.SetAnchors(portraitArea, new Vector2(.035f,.20f), new Vector2(.965f,.97f));
            var square = new GameObject("MiranPortrait", typeof(RectTransform), typeof(AspectRatioFitter)).GetComponent<RectTransform>();
            square.SetParent(portraitArea, false);
            var fit = square.GetComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 1f;
            var portrait = DLWMarketUi.CreateImage(square, "PictureWindow", Color.white);
            portrait.sprite = LoadBlindBeaconCatalogSprite("DynastyLegacy/dlw_npc_miran_sar_v1");
            portrait.preserveAspect = true;
            portrait.enabled = portrait.sprite != null;
            portrait.raycastTarget = false;
            DLWDialoguePortraitFrame.Decorate(square);
            var role = DLWObjectWindowUi.Label(portraitRect, "Role", GameLocalization.Text("dlw.slums.miran.role"), 26f,
                new Vector2(.06f,.035f), new Vector2(.94f,.21f));
            role.alignment = TextAlignmentOptions.Center;
            role.textWrappingMode = TextWrappingModes.Normal;
            var dialoguePanel = DLWMarketUi.CreateImage(mentor, "MiranDialogue", Color.white);
            DLWPhoneHudStyle.GlassPanel(dialoguePanel, 20f);
            var profile = dialoguePanel.rectTransform;
            DLWMarketUi.SetAnchors(profile, new Vector2(.36f,.15f), new Vector2(.97f,.84f));
            var readingArea = new GameObject("DialogueReadingArea", typeof(RectTransform)).GetComponent<RectTransform>();
            readingArea.SetParent(profile, false);
            DLWMarketUi.SetAnchors(readingArea, new Vector2(.045f,.43f), new Vector2(.955f,.96f));
            var dialogue = DLWObjectWindowUi.ScrollText(readingArea, "Dialogue", 30f);
            var dialogueScroll = readingArea.GetComponent<ScrollRect>();
            Say("greeting");
            var askWorkshop = CompactWorkButton(profile, "AskWorkshop", GameLocalization.Text("dlw.slums.ui.place"),
                () => Say("dialogue_workshop"), .5f, .25f, .86f, .14f);
            var askProfessions = CompactWorkButton(profile, "AskProfessions", GameLocalization.Text("dlw.slums.miran.ask_training"),
                () => Say("dialogue_training"), .5f, .08f, .86f, .14f);
            var npcName = DLWObjectWindowUi.Label(portraitRect, "NpcName", GameLocalization.Text("dlw.slums.miran.name"), 48f,
                new Vector2(.06f,.21f), new Vector2(.94f,.34f));
            var content = new GameObject("MiranDialogueContent", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(mentor, false);
            DLWMarketUi.SetAnchors(content, Vector2.zero, new Vector2(1f,.865f));
            portraitPanel.transform.SetParent(content, false);
            dialoguePanel.transform.SetParent(content, false);
            var standard = content.gameObject.AddComponent<DLWSlumsDialogueStandard>();
            standard.Configure(content, portraitPanel, dialoguePanel, portraitArea, npcName, role, dialogue,
                new[] { askWorkshop, askProfessions });

            void Say(string line)
            {
                dialogue.text = GameLocalization.Text("dlw.slums.miran." + line);
                Canvas.ForceUpdateCanvases();
                dialogueScroll.StopMovement();
                dialogueScroll.verticalNormalizedPosition = 1f;
            }
        }

        [Serializable] private sealed class MiranProfessionState
        {
            public bool unlocked, questAccepted, practiceStarted, practiceCompleted, adVerified;
            public string adTicket;
            public DLWProfessionSkillProgress progress;
            internal bool RewardPending => practiceCompleted && !unlocked;
            internal bool QuestActive => (questAccepted || practiceStarted) && !practiceCompleted;
        }

        [Serializable] private sealed class MiranProfessions
        {
            public MiranProfessionState processing, mechanics;
        }

        [Serializable] private sealed class MiranResponse
        {
            public bool success;
            public string error, adTicket;
            public int sectorReputation, requiredSectorReputation, solCost;
            public MiranProfessions professions;
            public DLWOnlineImperialWalletSnapshot wallet;
            public DLWProfessionSkillProgress progress;
        }

        [Serializable] private sealed class MiranRequest
        {
            public string characterId, professionId, stationId, method, transactionId, adTicket;
        }

        private static MiranProfessions miranJournal;
        private static string miranJournalCharacter, miranJournalToken;
        private static int miranRequestSequence, miranAppliedSequence;

        internal static int MiranJournalStage(string skillId)
        {
            if (miranJournalCharacter != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                miranJournalToken != ProfileService.GetCurrentSessionToken()) return 0;
            var state = skillId switch
            {
                "processing" => miranJournal?.processing,
                "mechanics" => miranJournal?.mechanics,
                _ => null
            };
            if (state == null) return 0;
            if (state.practiceCompleted) return state.unlocked ? 4 : 3;
            if (state.practiceStarted) return 2;
            return state.questAccepted ? 1 : 0;
        }

        private string MiranFlightSkill => !slums ? null :
            MiranJournalStage("processing") is >= 1 and <= 3 ? "processing" :
            MiranJournalStage("mechanics") is >= 1 and <= 3 ? "mechanics" : null;

        internal static string MiranObjective(string skillId)
        {
            if (skillId == "processing" && MiranJournalStage(skillId) == 1)
            {
                int amount = DLWOnlineCapsuleCargoRuntime.MetalScrapInHold;
                if (amount < 8) return GameLocalization.Format("dlw.slums.miran.collect_scrap_objective", amount);
            }
            return GameLocalization.Text("dlw.slums.miran.station_required");
        }

        private static bool HasActiveMiranQuest() =>
            MiranJournalStage("processing") is >= 1 and <= 3 || MiranJournalStage("mechanics") is >= 1 and <= 3;

        internal static IEnumerator RefreshMiranJournal(Action completed = null)
        {
            if (!string.IsNullOrEmpty(ProfileService.GetCurrentSessionToken()) &&
                !string.IsNullOrEmpty(DLWOnlineCharacterRosterService.ActiveCharacterId))
                yield return SendMiranRequest("/status", null, null, null, _ => { });
            completed?.Invoke();
        }

        private void ShowMiranUnlock(RectTransform professions, string skillId)
        {
            if (professions.Find("MiranUnlock") != null) return;
            const string loc = "dlw.slums.miran.";
            string title = GameLocalization.Text("dlw.professions.skill." + skillId);
            RectTransform page = null;
            page = StationSection(professions, "MiranUnlock", title, () => CloseMiranPage(page));
            var professionIcon = DLWMarketUi.CreateImage(page, "UnlockedProfessionIcon", Color.white);
            professionIcon.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/SkillIcons/" + skillId);
            professionIcon.preserveAspect = true;
            professionIcon.raycastTarget = false;
            DLWMarketUi.SetAnchors(professionIcon.rectTransform, new Vector2(.31f,.25f), new Vector2(.69f,.69f));
            professionIcon.gameObject.SetActive(false);
            var intro = DLWObjectWindowUi.Label(page, "Description", GameLocalization.Text(loc + skillId + "_description"), 31f,
                new Vector2(.10f,.70f), new Vector2(.90f,.86f));
            intro.alignment = TextAlignmentOptions.Center;
            intro.textWrappingMode = TextWrappingModes.Normal;
            var requirements = DLWObjectWindowUi.Label(page, "Requirements", GameLocalization.Text(loc + "entry_requirements"), 28f,
                new Vector2(.09f,.58f), new Vector2(.91f,.70f));
            requirements.alignment = TextAlignmentOptions.Center;
            requirements.textWrappingMode = TextWrappingModes.Normal;
            var (solCard, balance, sol) = AddOption("SOL", DLWImperialCurrencyService.IconPath,
                GameLocalization.Text(loc + "unlock_balance"), "—", GameLocalization.Format(loc + "unlock_sol", 1000), .09f);
            var (repCard, reputation, free) = AddOption("Reputation", SlumsReputationIconPath,
                GameLocalization.Text("dlw.slums.reputation"), "— / 50", GameLocalization.Text(loc + "unlock_free"), .515f);
            var status = DLWObjectWindowUi.Label(page, "Status", "", 28f,
                new Vector2(.10f,.20f), new Vector2(.90f,.28f));
            status.alignment = TextAlignmentOptions.Center;
            status.textWrappingMode = TextWrappingModes.Normal;
            MiranProfessionState state = null;
            var next = CompactWorkButton(page, "Continue", GameLocalization.Text("dlw.slums.quest.retry"),
                null, .5f, .08f, .58f);
            var nextLabel = next.GetComponentInChildren<TMP_Text>(true);
            var solLabel = sol.GetComponentInChildren<TMP_Text>(true);
            bool busy = false;
            sol.onClick.AddListener(() => Send("sol"));
            free.onClick.AddListener(() => Send("reputation"));
            next.onClick.AddListener(Continue);
            Send(openPractice: true);

            (RectTransform card, TMP_Text value, Button button) AddOption(string name, string iconPath,
                string title, string value, string action, float left)
            {
                var surface = DLWMarketUi.CreateImage(page, name, Color.white);
                DLWPhoneHudStyle.GlassPanel(surface, 20f);
                var card = surface.rectTransform;
                DLWMarketUi.SetAnchors(card, new Vector2(left,.30f), new Vector2(left + .395f,.59f));
                var icon = DLWMarketUi.CreateImage(card, "Icon", Color.white);
                icon.sprite = global::DownloadedResources.Load<Sprite>(iconPath);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.06f,.42f), new Vector2(.27f,.92f));
                var caption = DLWObjectWindowUi.Label(card, "Caption", title, 27f,
                    new Vector2(.31f,.69f), new Vector2(.94f,.92f));
                caption.alignment = TextAlignmentOptions.MidlineLeft;
                var amount = DLWObjectWindowUi.Label(card, "Value", value, 38f,
                    new Vector2(.31f,.41f), new Vector2(.94f,.69f));
                amount.alignment = TextAlignmentOptions.MidlineLeft;
                amount.fontStyle = FontStyles.Bold;
                var button = DLWObjectWindowUi.Button(card, "Action", action, null,
                    new Vector2(.06f,.08f), new Vector2(.94f,.36f));
                DLWPhoneHudStyle.StationButton(button);
                return (card, amount, button);
            }

            void Continue()
            {
                if (state?.RewardPending == true) ShowMiranReward(page, skillId, state, () => Send());
                else if (state?.QuestActive == true)
                    ShowMiranPractice(page, skillId, () => Send(openReward: true));
                else Send();
            }

            void Send(string method = null, bool openReward = false, bool openPractice = false)
            {
                if (busy || page == null) return;
                busy = true;
                sol.interactable = free.interactable = next.interactable = false;
                status.text = GameLocalization.Text("dlw.home.activity.loading");
                StartCoroutine(SendMiranRequest(method == null ? "/status" : "/offer", skillId, method, null, response =>
                {
                    if (page == null) return;
                    busy = false;
                    state = skillId == "processing" ? response?.professions?.processing : response?.professions?.mechanics;
                    bool choose = state is null or { unlocked: false, QuestActive: false, RewardPending: false };
                    solCard.gameObject.SetActive(choose);
                    repCard.gameObject.SetActive(choose);
                    requirements.gameObject.SetActive(choose);
                    DLWMarketUi.SetAnchors(status.rectTransform,
                        new Vector2(.10f, choose ? .20f : .48f), new Vector2(.90f, choose ? .28f : .59f));
                    DLWMarketUi.SetAnchors(next.image.rectTransform,
                        new Vector2(.31f, choose ? .08f : .32f), new Vector2(.69f, choose ? .20f : .46f));
                    if (choose && state != null)
                    {
                        long availableSol = response.wallet?.solars ?? 0;
                        solLabel.text = GameLocalization.Format(loc + "unlock_sol", response.solCost);
                        balance.text = availableSol + " SOL";
                        reputation.text = $"{response.sectorReputation} / {response.requiredSectorReputation}";
                        sol.interactable = availableSol >= response.solCost;
                        free.interactable = response.sectorReputation >= response.requiredSectorReputation;
                        balance.color = sol.interactable ? new Color(1f,.78f,.43f) : new Color(1f,.54f,.45f);
                        reputation.color = free.interactable ? new Color(.44f,.90f,.56f) : new Color(1f,.54f,.45f);
                    }
                    else if (choose)
                    {
                        balance.text = "—";
                        reputation.text = "— / 50";
                    }
                    string message = response?.success != true ? MiranUnlockError(response?.error) :
                        state?.RewardPending == true ? "dlw.slums.work.completed" :
                        state?.QuestActive == true ? loc + "quest_issued" :
                        state?.unlocked == true ? loc + "unlocked" : null;
                    professionIcon.gameObject.SetActive(state?.unlocked == true && professionIcon.sprite != null);
                    bool unlocked = state?.unlocked == true;
                    DLWMarketUi.SetAnchors(status.rectTransform, new Vector2(.10f, unlocked ? .77f : .20f),
                        new Vector2(.90f, unlocked ? .87f : .28f));
                    status.fontSize = unlocked ? 42f : 28f;
                    status.fontStyle = unlocked ? FontStyles.Bold : FontStyles.Normal;
                    status.color = unlocked ? new Color(.44f,.90f,.56f) : Color.white;
                    DLWMarketUi.SetAnchors(professionIcon.rectTransform, new Vector2(.07f,.20f), new Vector2(.40f,.73f));
                    intro.text = GameLocalization.Text(loc + skillId + (unlocked ? "_unlocked_description" : "_description"));
                    DLWMarketUi.SetAnchors(intro.rectTransform, unlocked ? new Vector2(.45f,.23f) : new Vector2(.10f,.70f),
                        unlocked ? new Vector2(.93f,.73f) : new Vector2(.90f,.86f));
                    intro.fontSize = unlocked ? 38f : 31f;
                    intro.alignment = unlocked ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;
                    status.text = message == null ? "" : GameLocalization.Text(message);
                    next.gameObject.SetActive(state == null || state.QuestActive || state.RewardPending);
                    next.interactable = true;
                    nextLabel.text = GameLocalization.Text(state?.RewardPending == true ? loc + "reward" :
                        state?.QuestActive == true ? loc + "quest" : "dlw.slums.quest.retry");
                    if (openReward && state?.RewardPending == true)
                    {
                        PlayQuestSound();
                        Continue();
                    }
                    else if ((openPractice || method != null) && state?.QuestActive == true)
                        Continue();
                }));
            }
        }

        private void ShowMiranReward(RectTransform parent, string skillId, MiranProfessionState state, Action claimed)
        {
            if (parent.Find("MiranReward") != null) return;
            const string loc = "dlw.slums.miran.";
            RectTransform panel = null;
            panel = StationSection(parent, "MiranReward", GameLocalization.Text(loc + "reward"), () => CloseMiranPage(panel));
            var result = DLWObjectWindowUi.Label(panel, "Result", GameLocalization.Text("dlw.slums.work.completed"),
                42f, new Vector2(.07f,.77f), new Vector2(.93f,.88f));
            result.alignment = TextAlignmentOptions.Center;
            result.fontStyle = FontStyles.Bold;
            result.color = new Color(.44f,.90f,.56f);
            var notice = DLWObjectWindowUi.Label(panel, "Notice", "", 26f,
                new Vector2(.08f,.11f), new Vector2(.92f,.20f));
            notice.alignment = TextAlignmentOptions.Center;
            var claim = AddRewardChoice(false, .07f);
            var ad = AddRewardChoice(true, .515f);
            AddRewardedVideoButtonIcon(ad);
            var sheen = new GameObject("GoldenSheen", typeof(RectTransform), typeof(CanvasRenderer), typeof(DLWRewardButtonSheen))
                .GetComponent<DLWRewardButtonSheen>();
            sheen.transform.SetParent(ad.transform, false);
            sheen.transform.SetAsFirstSibling();
            DLWMarketUi.SetAnchors(sheen.rectTransform, Vector2.zero, Vector2.one);
            sheen.Target = ad;
            sheen.raycastTarget = false;
            StartCoroutine(FitRewardButton(claim));
            StartCoroutine(FitRewardButton(ad));
            var once = DLWObjectWindowUi.Label(panel, "OneTimeReward",
                GameLocalization.Text(loc + "reward_once"), 38f,
                new Vector2(.06f,.015f), new Vector2(.94f,.11f));
            once.alignment = TextAlignmentOptions.Center;
            once.fontStyle = FontStyles.Italic;
            once.color = new Color(1f,.78f,.43f);
            bool busy = false;
            claim.onClick.AddListener(() => StartCoroutine(Receive(false)));
            ad.onClick.AddListener(() => StartCoroutine(Receive(true)));

            IEnumerator FitRewardButton(Button button)
            {
                var rect = (RectTransform)button.transform;
                var card = (RectTransform)rect.parent;
                var text = button.GetComponentInChildren<TMP_Text>(true);
                var icon = button.transform.Find("AdIcon") as RectTransform;
                float previousWidth = -1f;
                string previousText = null;
                var interval = new WaitForSecondsRealtime(.25f);
                while (panel != null && button != null)
                {
                    float available = card.rect.width;
                    if (available > 0f && (!Mathf.Approximately(available, previousWidth) || previousText != text.text))
                    {
                        previousWidth = available;
                        previousText = text.text;
                        text.fontSize = text.fontSizeMax;
                        float iconWidth = icon != null ? 88f : 0f;
                        float desired = text.GetPreferredValues(text.text, float.PositiveInfinity, float.PositiveInfinity).x + 72f + iconWidth;
                        float half = Mathf.Min(available * .91f, Mathf.Max(180f, desired)) / available * .5f;
                        DLWMarketUi.SetAnchors(rect, new Vector2(.5f-half,.045f), new Vector2(.5f+half,.31f));
                        DLWMarketUi.SetAnchors(text.rectTransform, Vector2.zero, Vector2.one);
                        text.rectTransform.offsetMin = new Vector2(24f + iconWidth, 0f);
                        text.rectTransform.offsetMax = new Vector2(-24f, 0f);
                        if (icon != null)
                        {
                            DLWMarketUi.SetAnchors(icon, new Vector2(0f,.10f), new Vector2(0f,.90f));
                            icon.offsetMin = new Vector2(24f, 0f);
                            icon.offsetMax = new Vector2(100f, 0f);
                        }
                    }
                    yield return interval;
                }
            }

            Button AddRewardChoice(bool boosted, float left)
            {
                var surface = DLWMarketUi.CreateImage(panel, boosted ? "AdReward" : "StandardReward", Color.white);
                DLWPhoneHudStyle.GlassPanel(surface, 20f);
                var card = surface.rectTransform;
                DLWMarketUi.SetAnchors(card, new Vector2(left,.23f), new Vector2(left + .415f,.64f));
                var iconBlock = DLWMarketUi.CreateImage(card, "ProfessionBlock", Color.white);
                DLWMarketUi.SetAnchors(iconBlock.rectTransform, new Vector2(.04f,.35f), new Vector2(.32f,.93f));
                DLWPhoneHudStyle.GlassPanel(iconBlock, 12f);
                iconBlock.raycastTarget = false;
                var icon = DLWMarketUi.CreateImage(iconBlock.rectTransform, "ProfessionIcon", Color.white);
                icon.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/SkillIcons/" + skillId);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.08f,.08f), new Vector2(.92f,.92f));
                var caption = DLWObjectWindowUi.Label(card, "Benefit", GameLocalization.Text(boosted
                    ? loc + "reward_ad_benefit" : loc + "reward_standard"), 25f,
                    new Vector2(.34f,.73f), new Vector2(.96f,.94f));
                caption.alignment = TextAlignmentOptions.MidlineLeft;
                var title = DLWObjectWindowUi.Label(card, "Profession", GameLocalization.Text("dlw.professions.skill." + skillId), 30f,
                    new Vector2(.34f,.49f), new Vector2(.96f,.74f));
                title.alignment = TextAlignmentOptions.Center;
                title.fontStyle = FontStyles.Bold;
                if (!boosted)
                {
                    DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(.34f,.73f), new Vector2(.96f,.94f));
                    DLWMarketUi.SetAnchors(caption.rectTransform, new Vector2(.34f,.46f), new Vector2(.96f,.70f));
                    caption.alignment = TextAlignmentOptions.Center;
                }
                if (boosted)
                {
                    DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(.34f,.73f), new Vector2(.96f,.94f));
                    DLWMarketUi.SetAnchors(caption.rectTransform, new Vector2(.34f,.52f), new Vector2(.96f,.72f));
                    caption.alignment = TextAlignmentOptions.Center;
                    var plus = DLWObjectWindowUi.Label(card, "ProfessionPlus", "+", 58f,
                        new Vector2(.23f,.67f), new Vector2(.35f,.91f));
                    plus.alignment = TextAlignmentOptions.Center;
                    plus.fontStyle = FontStyles.Bold;
                    plus.color = new Color(1f,.78f,.30f);
                    var bonus = DLWObjectWindowUi.Label(card, "Bonus", "+5.0", 54f,
                        new Vector2(.34f,.33f), new Vector2(.65f,.50f));
                    bonus.alignment = TextAlignmentOptions.MidlineLeft;
                    bonus.fontStyle = FontStyles.Bold;
                    bonus.color = new Color(1f,.78f,.30f);
                    var units = DLWObjectWindowUi.Label(card, "BonusUnits", GameLocalization.Text(loc + "reward_skill_points"), 30f,
                        new Vector2(.59f,.33f), new Vector2(.97f,.50f));
                    units.alignment = TextAlignmentOptions.MidlineLeft;
                    units.color = new Color(1f,.88f,.63f);
                }
                var button = DLWObjectWindowUi.Button(card, "Claim", GameLocalization.Text(boosted
                    ? "dlw.slums.work.watch_ad" : "dlw.slums.work.claim"), null,
                    new Vector2(.045f,.045f), new Vector2(.955f,.31f));
                DLWPhoneHudStyle.StationButton(button);
                var buttonText = button.GetComponentInChildren<TMP_Text>(true);
                buttonText.enableAutoSizing = true;
                buttonText.fontSize = buttonText.fontSizeMax = 42f;
                buttonText.fontSizeMin = 28f;
                buttonText.fontStyle = FontStyles.Bold;
                buttonText.textWrappingMode = TextWrappingModes.NoWrap;
                buttonText.color = boosted ? new Color(1f,.78f,.30f) : new Color(.84f,.89f,.94f);
                buttonText.margin = new Vector4(12f, 2f, 12f, 2f);
                return button;
            }

            IEnumerator Receive(bool boosted)
            {
                if (busy || panel == null) yield break;
                busy = true;
                claim.interactable = ad.interactable = false;
                string token = ProfileService.GetCurrentSessionToken();
                string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                bool Current() => token == ProfileService.GetCurrentSessionToken() &&
                    character == DLWOnlineCharacterRosterService.ActiveCharacterId;
                string ticket = null;
                notice.text = GameLocalization.Text("dlw.home.activity.loading");
                if (boosted)
                {
                    ticket = state.adVerified ? state.adTicket : null;
                    if (string.IsNullOrEmpty(ticket))
                    {
                        if (!MonetizationService.Ensure().CanShowSemWorkRewardedAd())
                        {
                            Reset("dlw.slums.work.ad_unavailable");
                            yield break;
                        }
                        MiranResponse preparation = null;
                        yield return SendMiranRequest("/ad-prepare", skillId, null, null, response => preparation = response);
                        var preparedState = skillId == "processing" ? preparation?.professions?.processing : preparation?.professions?.mechanics;
                        ticket = preparation?.adTicket ?? preparedState?.adTicket;
                        if (panel == null || !Current()) yield break;
                        if (preparation?.success != true || string.IsNullOrEmpty(ticket))
                        {
                            Reset(MiranUnlockError(preparation?.error));
                            yield break;
                        }
                        if (preparedState?.adVerified != true)
                        {
                            RewardedAdResult? result = null;
                            MonetizationService.Ensure().ShowSemWorkRewardedAd(ticket, value => result = value);
                            yield return new WaitUntil(() => result.HasValue || !Current() || panel == null);
                            if (panel == null || !Current()) yield break;
                            if (result?.IsCompleted != true)
                            {
                                Reset("dlw.slums.work.ad_unavailable");
                                yield break;
                            }
                        }
                    }
                }
                MiranResponse receipt = null;
                for (int attempt = 0; attempt < (boosted ? 5 : 1) && Current(); attempt++)
                {
                    yield return SendMiranRequest("/claim",
                        skillId, boosted ? "ad" : "standard", ticket, response => receipt = response);
                    if (panel == null || !Current()) yield break;
                    if (receipt?.success == true)
                    {
                        if (AppSettings.I == null || AppSettings.I.SoundEnabled)
                        {
                            var completion = global::DownloadedResources.Load<AudioClip>("DynastyLegacy/quest_completion");
                            if (completion != null)
                            {
                                var audio = GetComponent<AudioSource>();
                                if (audio == null) audio = gameObject.AddComponent<AudioSource>();
                                audio.spatialBlend = 0f;
                                audio.PlayOneShot(completion);
                            }
                        }
                        CloseMiranPage(panel);
                        claimed?.Invoke();
                        yield break;
                    }
                    if (receipt?.error != "ad-verification-pending") break;
                    yield return new WaitForSecondsRealtime(2f);
                }
                Reset(receipt?.error == "ad-verification-pending" ? "dlw.slums.work.ad_pending" : MiranUnlockError(receipt?.error));
            }

            void Reset(string key)
            {
                if (panel == null) return;
                busy = false;
                claim.interactable = ad.interactable = true;
                notice.text = GameLocalization.Text(key);
            }
        }

        private static IEnumerator SendMiranRequest(string path, string skillId, string method, string ticket,
            Action<MiranResponse> completed)
        {
            int sequence = ++miranRequestSequence;
            string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            string token = ProfileService.GetCurrentSessionToken();
            var payload = new MiranRequest { characterId = character, professionId = skillId, stationId = AsyaWorkshopStationId, method = method,
                adTicket = ticket, transactionId = Guid.NewGuid().ToString("N") };
            using var request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                "/dynasty/world/professions/miran-sar" + path), "POST");
            request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, token);
            request.timeout = 8;
            yield return request.SendWebRequest();
            if (character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                token != ProfileService.GetCurrentSessionToken())
            {
                completed(null);
                yield break;
            }
            MiranResponse result = null;
            try { result = JsonUtility.FromJson<MiranResponse>(request.downloadHandler.text); }
            catch (ArgumentException) { }
            if (result?.success == true && result.professions != null && sequence > miranAppliedSequence)
            {
                miranAppliedSequence = sequence;
                miranJournal = result.professions;
                miranJournalCharacter = character;
                miranJournalToken = token;
            }
            if (result?.wallet != null) DLWImperialCurrencyService.ApplyServer(result.wallet);
            var state = skillId == "processing" ? result?.professions?.processing :
                skillId == "mechanics" ? result?.professions?.mechanics : null;
            var progress = result?.progress ?? state?.progress;
            if (progress != null) DLWOnlineCharacterRosterService.ApplyProfessionProgress(character, progress, token);
            completed(result);
        }

        private static string MiranUnlockError(string error) => error switch
        {
            "insufficient-solars" or "not-enough-solars" => "dlw.home.activity.no_sol",
            "sector-reputation-required" => "dlw.slums.miran.unlock_reputation_low",
            "station-out-of-range" => "dlw.slums.miran.station_required",
            _ => "dlw.sector.unavailable"
        };

        private void ShowMiranPractice(RectTransform professions, string skillId, Action completed)
        {
            if (professions.Find("MiranPractice") != null) return;
            const string loc = "dlw.slums.miran.";
            string definitionId = "slums-" + skillId + "-apprentice";
            RectTransform page = null;
            page = StationSection(professions, "MiranPractice", GameLocalization.Text(loc + skillId + "_quest_title"),
                () => CloseMiranPage(page));
            var briefing = DLWMarketUi.CreateImage(page, "QuestBriefing", Color.white);
            DLWPhoneHudStyle.GlassPanel(briefing, 20f);
            DLWMarketUi.SetAnchors(briefing.rectTransform, new Vector2(.05f,.63f), new Vector2(.95f,.85f));
            var speaker = DLWObjectWindowUi.Label(briefing.rectTransform, "Speaker",
                GameLocalization.Text(loc + "name"), 32f, new Vector2(.035f,.68f), new Vector2(.96f,.94f));
            speaker.alignment = TextAlignmentOptions.MidlineLeft;
            speaker.color = new Color(1f,.78f,.43f);
            var description = DLWObjectWindowUi.Label(briefing.rectTransform, "QuestText",
                GameLocalization.Text(loc + skillId + "_quest_text"), 30f,
                new Vector2(.035f,.10f), new Vector2(.965f,.67f));
            description.alignment = TextAlignmentOptions.MidlineLeft;
            description.textWrappingMode = TextWrappingModes.Normal;
            description.richText = true;
            var (inputIcon, inputValue) = AddPracticeTile("Input", "quest_input", .05f);
            var (outputIcon, outputValue) = AddPracticeTile("Output", "quest_output", .355f);
            var (_, durationValue) = AddPracticeTile("Duration", "quest_duration", .66f, clock: true);
            var status = DLWObjectWindowUi.Label(page, "Status", "", 25f,
                new Vector2(.09f,.252f), new Vector2(.91f,.344f));
            status.alignment = TextAlignmentOptions.Center;
            status.textWrappingMode = TextWrappingModes.Normal;
            var progressTrack = DLWMarketUi.CreateImage(page, "PracticeProgress", new Color(.16f,.19f,.20f));
            progressTrack.raycastTarget = false;
            DLWMarketUi.SetAnchors(progressTrack.rectTransform, new Vector2(.29f,.226f), new Vector2(.71f,.243f));
            var progressFill = DLWMarketUi.CreateImage(progressTrack.rectTransform, "Fill", new Color(.46f,.87f,.62f));
            progressFill.raycastTarget = false;
            progressTrack.gameObject.SetActive(false);
            DLWProfessionWorkOrdersService.Definition definition = null;
            DLWProfessionWorkOrdersService.Order order = null;
            bool produced = false;
            bool busy = false;
            double deadline = 0;
            string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            string token = ProfileService.GetCurrentSessionToken();
            Button action = null;
            TMP_Text caption = null;
            BeaconTradeResponse repairKitQuote = null;
            BeaconTradeRequest pendingKitPurchase = null;
            int kitQuoteRevision = 0;
            action = DLWObjectWindowUi.Button(page, "PracticeAction", "", null,
                new Vector2(.29f,.08f), new Vector2(.71f,.21f));
            DLWPhoneHudStyle.StationButton(action);
            caption = action.GetComponentInChildren<TMP_Text>();
            var buyKit = DLWObjectWindowUi.Button(page, "QuestRepairKit", "", null,
                new Vector2(.52f,.08f), new Vector2(.88f,.21f));
            DLWPhoneHudStyle.StationButton(buyKit);
            buyKit.gameObject.SetActive(false);
            var buyKitLabel = buyKit.GetComponentInChildren<TMP_Text>();
            action.onClick.AddListener(Primary);
            buyKit.onClick.AddListener(() => StartCoroutine(QuestRepairKit(purchase: true)));
            Load();

            (Image icon, TMP_Text value) AddPracticeTile(string name, string captionKey, float left, bool clock = false)
            {
                var surface = DLWMarketUi.CreateImage(page, name, Color.white);
                DLWPhoneHudStyle.GlassPanel(surface, 16f);
                var tile = surface.rectTransform;
                DLWMarketUi.SetAnchors(tile, new Vector2(left,.36f), new Vector2(left + .29f,.60f));
                var icon = clock ? DLWPhoneHudStyle.Icon(tile, "clock", new Color(.91f,.76f,.52f), 62f, 0f) :
                    DLWMarketUi.CreateImage(tile, "Icon", Color.white);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.04f,.12f), new Vector2(.32f,.88f));
                var title = DLWObjectWindowUi.Label(tile, "Caption", GameLocalization.Text(loc + captionKey), 25f,
                    new Vector2(.34f,.58f), new Vector2(.95f,.88f));
                title.alignment = TextAlignmentOptions.MidlineLeft;
                var amount = DLWObjectWindowUi.Label(tile, "Value", "—", 32f,
                    new Vector2(.34f,.13f), new Vector2(.95f,.57f));
                amount.alignment = TextAlignmentOptions.MidlineLeft;
                amount.fontStyle = FontStyles.Bold;
                amount.textWrappingMode = TextWrappingModes.Normal;
                return (icon, amount);
            }

            bool Current() => page != null && page.gameObject.activeInHierarchy &&
                character == DLWOnlineCharacterRosterService.ActiveCharacterId && token == ProfileService.GetCurrentSessionToken();

            void Load(string errorKey = null)
            {
                if (!Current()) return;
                busy = true;
                action.interactable = false;
                buyKit.interactable = false;
                kitQuoteRevision++;
                repairKitQuote = null;
                status.text = GameLocalization.Text("dlw.home.activity.loading");
                StartCoroutine(DLWProfessionWorkOrdersService.State(response =>
                {
                    if (!Current()) return;
                    busy = false;
                    definition = Array.Find(response?.availableOrders ?? Array.Empty<DLWProfessionWorkOrdersService.Definition>(),
                        item => item?.definitionId == definitionId && item.stationId == AsyaWorkshopStationId);
                    order = Array.Find(response?.activeOrders ?? Array.Empty<DLWProfessionWorkOrdersService.Order>(),
                        item => item?.definitionId == definitionId && item.stationId == AsyaWorkshopStationId);
                    deadline = order == null ? 0 : Time.realtimeSinceStartupAsDouble +
                        Math.Max(0L, order.completesAtUnix - response.serverTime);
                    RenderMaterials();
                    Render(errorKey);
                    if (NeedsRepairKit() && errorKey == null)
                        StartCoroutine(QuestRepairKit(purchase: false));
                    if (order != null && errorKey == null)
                        StartCoroutine(Tick(deadline));
                }));
            }

            bool NeedsRepairKit() =>
                skillId == "mechanics" && order == null && definition?.unavailableReason == "insufficient-resource:repair_kit";

            IEnumerator QuestRepairKit(bool purchase)
            {
                const string operation = "buy-quest-repair-kit";
                if (!Current() || !NeedsRepairKit() || (purchase && (busy || repairKitQuote?.canBuyQuestRepairKit != true)))
                    yield break;
                int quoteRevision = kitQuoteRevision;
                string path = "/dynasty/world/blind-beacon/trade";
                string url = BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path);
                using var request = purchase ? new UnityWebRequest(url, "POST") :
                    UnityWebRequest.Get(url + "?mode=mechanics&characterId=" + UnityWebRequest.EscapeURL(character));
                if (purchase)
                {
                    busy = true;
                    action.interactable = buyKit.interactable = false;
                    status.text = GameLocalization.Text("dlw.home.activity.loading");
                    pendingKitPurchase ??= new BeaconTradeRequest { operation = operation, characterId = character,
                        expectedPrice = repairKitQuote.repairKitPrice, transactionId = Guid.NewGuid().ToString("N") };
                    request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(pendingKitPurchase)));
                    request.downloadHandler = new DownloadHandlerBuffer();
                    request.SetRequestHeader("Content-Type", "application/json");
                }
                BackendEndpoints.ApplyClientVersionHeaders(request);
                ProfileService.ApplySessionAuthorization(request, token);
                request.timeout = 8;
                yield return request.SendWebRequest();
                if (!Current() || quoteRevision != kitQuoteRevision) yield break;
                BeaconTradeResponse response = null;
                try { response = JsonUtility.FromJson<BeaconTradeResponse>(request.downloadHandler.text); }
                catch (ArgumentException) { }
                if (purchase)
                {
                    busy = false;
                    if (response?.success == true)
                    {
                        pendingKitPurchase = null;
                        if (response.shipCargo != null) DLWOnlineCapsuleCargoRuntime.Apply(response.shipCargo);
                        if (response.wallet != null) DLWImperialCurrencyService.ApplyServer(response.wallet);
                        Load();
                        yield break;
                    }
                    if (request.responseCode is >= 400 and < 500) pendingKitPurchase = null;
                    if (request.responseCode == 409)
                    {
                        Load();
                        yield break;
                    }
                }
                if (!NeedsRepairKit()) yield break;
                if (response?.success == true) repairKitQuote = response;
                Render(purchase && response?.success != true ? response?.error ?? "action-failed" : null);
            }

            void RenderMaterials()
            {
                var input = (order?.inputs ?? definition?.inputs) is { Length: > 0 } inputs ? inputs[0] : null;
                var output = (order?.outputs ?? definition?.outputs) is { Length: > 0 } outputs ? outputs[0] : null;
                inputIcon.sprite = DLWSalvageInventoryHud.ResolveResourceIcon(input?.resourceId);
                inputIcon.enabled = inputIcon.sprite != null;
                inputValue.text = input == null ? "—" : FormatResource(input);
                outputIcon.sprite = output == null
                    ? global::DownloadedResources.Load<Sprite>("DynastyLegacy/SkillIcons/" + skillId)
                    : DLWSalvageInventoryHud.ResolveResourceIcon(output.resourceId);
                outputIcon.enabled = outputIcon.sprite != null;
                outputValue.text = output == null ? GameLocalization.Text(loc + "profession_reward") : FormatResource(output);
                int seconds = definition == null ? 0 : Mathf.CeilToInt(definition.durationSeconds);
                durationValue.text = seconds > 0 ? GameLocalization.Format(loc + "duration_seconds", seconds) : "—";
            }

            IEnumerator Tick(double expectedDeadline)
            {
                while (Current() && order != null && !busy && deadline == expectedDeadline &&
                       Time.realtimeSinceStartupAsDouble < expectedDeadline)
                {
                    Render();
                    yield return new WaitForSecondsRealtime(.25f);
                }
                if (Current() && order != null && !busy && deadline == expectedDeadline) Primary();
            }

            void Render(string errorKey = null)
            {
                bool ready = order != null && Time.realtimeSinceStartupAsDouble >= deadline;
                int remaining = Mathf.Max(0, Mathf.CeilToInt((float)(deadline - Time.realtimeSinceStartupAsDouble)));
                progressTrack.gameObject.SetActive(order != null);
                if (order != null)
                {
                    float duration = Mathf.Max(1f, order.completesAtUnix - order.startedAtUnix);
                    float fraction = Mathf.Clamp01(1f - Mathf.Max(0f, (float)(deadline - Time.realtimeSinceStartupAsDouble)) / duration);
                    DLWMarketUi.SetAnchors(progressFill.rectTransform, Vector2.zero, new Vector2(fraction, 1f));
                }
                status.text = errorKey != null ? ExplainBlock(errorKey) : order != null
                    ? ready ? GameLocalization.Text("dlw.slums.miran.ready") :
                        GameLocalization.Format("dlw.slums.miran.remaining", $"{remaining / 60:00}:{remaining % 60:00}")
                    : GameLocalization.Text(produced ? loc + "ready" : definition == null ? "dlw.sector.unavailable" :
                        definition.unlocked ? "dlw.slums.miran.unlocked" :
                        definition.available ? loc + "quest_ready_to_start" : loc + "requirements");
                if (!produced && errorKey == null && order == null && definition is { available: false, unlocked: false })
                    status.text = ExplainBlock(definition.unavailableReason);
                caption.text = GameLocalization.Text(produced ? "dlw.slums.miran.complete" : order != null ?
                    errorKey != null ? "dlw.slums.quest.retry" : loc + (skillId == "processing" ? "producing" : "inspecting") :
                    definition?.available == true ? "dlw.slums.miran.start" :
                    definition?.unavailableReason == "insufficient-resource:metal_scrap"
                        ? "dlw.slums.miran.bring_scrap" : "dlw.slums.quest.retry");
                action.interactable = !busy && (produced || order == null || (ready && errorKey != null));
                bool showKit = NeedsRepairKit() && repairKitQuote is { repairKitPrice: > 0, repairKitStock: 0 };
                buyKit.gameObject.SetActive(showKit);
                DLWMarketUi.SetAnchors(action.image.rectTransform, new Vector2(showKit ? .12f : .29f,.08f),
                    new Vector2(showKit ? .48f : .71f,.21f));
                if (showKit)
                {
                    buyKitLabel.text = GameLocalization.Format(loc + "quest_kit_buy", repairKitQuote.repairKitPrice);
                    buyKit.interactable = !busy && repairKitQuote.canBuyQuestRepairKit;
                    if (errorKey == null)
                        status.text = GameLocalization.Text(repairKitQuote.requiresActiveShip
                            ? "dlw.slums.beacon.scrap.ship_required"
                            : repairKitQuote.wallet != null && repairKitQuote.wallet.solars < repairKitQuote.repairKitPrice
                                ? "dlw.home.activity.no_sol" : loc + "quest_kit_fallback");
                }
            }

            void Primary()
            {
                if (busy || !Current()) return;
                if (produced)
                {
                    CloseMiranPage(page);
                    completed?.Invoke();
                    return;
                }
                if (order == null && definition?.available != true)
                {
                    Load();
                    return;
                }
                busy = true;
                action.interactable = false;
                status.text = GameLocalization.Text("dlw.home.activity.loading");
                StartCoroutine(order == null
                    ? DLWProfessionWorkOrdersService.Start(definitionId, AsyaWorkshopStationId, OnMutation)
                    : DLWProfessionWorkOrdersService.Complete(order.orderId, definitionId, AsyaWorkshopStationId, OnMutation));
            }

            void OnMutation(DLWProfessionWorkOrdersService.MutationResponse response)
            {
                if (character != DLWOnlineCharacterRosterService.ActiveCharacterId || token != ProfileService.GetCurrentSessionToken())
                    return;
                if (response?.success == true)
                {
                    if (response.capsuleCargo != null) DLWOnlineCapsuleCargoRuntime.Apply(response.capsuleCargo);
                    var progress = response.professionReward?.progress ?? response.progress;
                    if (progress != null) DLWOnlineCharacterRosterService.ApplyProfessionProgress(character, progress, token);
                    if (order != null)
                    {
                        produced = true;
                        busy = false;
                        order = null;
                        StartCoroutine(RefreshMiranJournal());
                        if (Current()) Render();
                        return;
                    }
                    StartCoroutine(RefreshMiranJournal());
                }
                Load(response?.success == true ? null : response?.error ?? "action-failed");
            }

            string ExplainBlock(string reason)
            {
                const string missing = "insufficient-resource:";
                if (reason?.StartsWith(missing, StringComparison.Ordinal) == true)
                {
                    string id = reason.Substring(missing.Length);
                    var resource = Array.Find(definition?.inputs ?? Array.Empty<DLWProfessionWorkOrdersService.ResourceAmount>(),
                        input => input?.resourceId == id);
                    if (id == "repair_kit") return GameLocalization.Text(loc + "buy_repair_kit_at_kerem");
                    if (resource != null) return GameLocalization.Format(loc + "missing_cargo", FormatResource(resource));
                }
                if (reason?.StartsWith("output-cargo-full:", StringComparison.Ordinal) == true)
                    return GameLocalization.Text("dlw.hangar.cargo.hold_full");
                return GameLocalization.Text(reason switch
                {
                    "station-out-of-range" => loc + "station_required",
                    "character-busy" => loc + "busy_other_work",
                    "profession-quest-required" => loc + "quest_not_accepted",
                    "work-order-not-ready" => loc + "quest_in_progress",
                    "action-failed" => loc + "action_failed",
                    _ => loc + "requirements"
                });
            }

            static string FormatResource(DLWProfessionWorkOrdersService.ResourceAmount resource)
            {
                string title = resource.resourceId switch
                {
                    "metal_scrap" => GameLocalization.Text("dlw.sector.scrap"),
                    "repair_kit" => GameLocalization.Text("dlw.slums.miran.repair_kit"),
                    _ => DLWSalvageInventoryState.GetResourceDisplayName(resource.resourceId)
                };
                return $"{title} ×{resource.amount}";
            }
        }

        private static void CloseMiranPage(RectTransform page)
        {
            page.gameObject.SetActive(false);
            Destroy(page.gameObject);
        }

        private void ShowAsyaIntroduction()
        {
            if (slumsStationWindow == null || slumsStationWindow.Find("AsyaIntroduction") != null) return;
            RectTransform panel = null;
            panel = StationSection(slumsStationWindow, "AsyaIntroduction",
                GameLocalization.Text("dlw.slums.ui.asya"), () => Destroy(panel.gameObject));
            var avatar = new GameObject("SpeakerPortrait", typeof(RectTransform)).GetComponent<RectTransform>();
            avatar.SetParent(panel, false);
            var portrait = new GameObject("PictureWindow", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            portrait.rectTransform.SetParent(avatar, false);
            SetStationPortrait(portrait, slumsStationStep);
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;
            DLWDialoguePortraitFrame.Decorate(avatar);
            var speaker = DLWObjectWindowUi.Label(avatar, "Speaker", GameLocalization.Text("dlw.slums.ui.asya"), 35f,
                Vector2.zero, Vector2.one);
            speaker.alignment = TextAlignmentOptions.Center;
            speaker.fontStyle = FontStyles.Bold;
            speaker.color = new Color(1f, .78f, .3f);
            var speech = DLWObjectWindowUi.Label(panel, "Speech", GameLocalization.Text("dlw.slums.home.asya_intro"),
                40f, new Vector2(.08f,.30f), new Vector2(.92f,.82f));
            speech.alignment = TextAlignmentOptions.TopLeft;
            Button answer = null;
            answer = DLWObjectWindowUi.Button(panel, "Answer", GameLocalization.Text("dlw.slums.home.asya_answer"),
                () => StartCoroutine(NewHomeAction("workshop", panel, answer, false)),
                new Vector2(.23f,.10f), new Vector2(.77f,.23f));
            ApplySlumsBespokeDialogue(panel, avatar, speaker, speech, answer);
        }

        private void ShowAsyaWorkshop(int initialTab = -1, bool inspectAtOpen = false, bool boardAtOpen = false)
        {
            if (slumsStationWindow == null || slumsStationWindow.Find("AsyaWorkshop") != null) return;
            RectTransform panel = null;
            panel = StationSection(slumsStationWindow, "AsyaWorkshop",
                GameLocalization.Text("dlw.slums.service.repair"), () => Destroy(panel.gameObject));
            DLWObjectWindowUi.CenterStationTitle(panel);
            var hangar = new GameObject("CollectorCard", typeof(RectTransform)).GetComponent<RectTransform>();
            hangar.SetParent(panel, false);
            DLWMarketUi.SetAnchors(hangar, new Vector2(.06f,.08f), new Vector2(.94f,.68f));
            RectTransform Card(string key, Vector2 min, Vector2 max)
            {
                var card = DLWMarketUi.CreateImage(hangar, key, Color.white);
                DLWPhoneHudStyle.GlassPanel(card, 22f);
                card.raycastTarget = false;
                DLWMarketUi.SetAnchors(card.rectTransform, min, max);
                return card.rectTransform;
            }
            var previewCard = Card("CollectorPreviewCard", new Vector2(0f,.22f), new Vector2(.38f,1f));
            var infoCard = Card("CollectorInformationCard", new Vector2(.41f,.22f), Vector2.one);
            var ship = DLWPlayerShipCatalog.Find(DLWPlayerShipCatalog.HiveScrapCollectorId);
            var artwork = new GameObject("CollectorArtwork", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            artwork.rectTransform.SetParent(previewCard, false);
            DLWMarketUi.SetAnchors(artwork.rectTransform, new Vector2(.07f,.06f), new Vector2(.93f,.94f));
            var texture = global::DownloadedResources.Load<Texture2D>(ship.SpriteResourcePath);
            artwork.texture = texture;
            artwork.raycastTarget = false;
            if (texture != null)
            {
                var aspect = artwork.gameObject.AddComponent<AspectRatioFitter>();
                aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                aspect.aspectRatio = (float)texture.width / texture.height;
                var preview = new GameObject("CollectorPreview", typeof(RectTransform)).GetComponent<RectTransform>();
                preview.SetParent(previewCard, false);
                DLWMarketUi.SetAnchors(preview, new Vector2(.07f,.06f), new Vector2(.93f,.94f));
                artwork.rectTransform.SetParent(preview, false);
            }
            var name = DLWObjectWindowUi.Label(infoCard, "ShipName", GameLocalization.Text("dlw.slums.workshop.ship"),
                40f, new Vector2(.05f,.78f), new Vector2(.95f,.97f));
            name.color = new Color(1f,.78f,.3f);
            var details = DLWObjectWindowUi.Label(infoCard, "ShipDetails", "",
                29f, new Vector2(.05f,.15f), new Vector2(.95f,.77f));
            details.alignment = TextAlignmentOptions.TopLeft;
            var hullTrack = DLWMarketUi.CreateImage(infoCard, "HullTrack", new Color(.12f,.20f,.25f));
            DLWMarketUi.SetAnchors(hullTrack.rectTransform, new Vector2(.05f,.08f), new Vector2(.95f,.115f));
            hullTrack.raycastTarget = false;
            var hullFill = DLWMarketUi.CreateImage(hullTrack.rectTransform, "HullFill", Color.white);
            hullFill.raycastTarget = false;
            var status = DLWObjectWindowUi.Label(panel, "WorkshopStatus", "",
                24f, new Vector2(.12f,.17f), new Vector2(.88f,.235f));
            status.alignment = TextAlignmentOptions.Center;
            var dock = DLWObjectWindowUi.Button(hangar, "DockCollector", GameLocalization.Text("dlw.slums.workshop.dock"),
                () => { }, new Vector2(.43f,0f), new Vector2(.99f,.15f));
            DLWPhoneHudStyle.StationButton(dock);
            var repair = DLWObjectWindowUi.Button(panel, "RepairCollector", GameLocalization.Text("dlw.slums.workshop.repairs"),
                () => { }, new Vector2(.33f,.08f), new Vector2(.67f,.16f));
            bool inspectRepair = false;
            bool repairingCollector = false;
            int displayedCondition = 30;
            int solPrice = 0, scrapPrice = 0;
            string watchedRepairTicket = null;
            Button paySol = null, payScrap = null, payAd = null;
            paySol = PaymentButton("RepairCollectorSol", "repair_asya_sol", "dlw_currency_solar_v2", 35, .25f);
            payScrap = PaymentButton("RepairCollectorScrap", "repair_asya_scrap", "dlw_metal_scrap_cargo_v1", 25, .50f);
            payAd = DLWObjectWindowUi.Button(panel, "RepairCollectorAd",
                GameLocalization.Text("dlw.slums.work.watch_ad"), () => StartCoroutine(WatchRepairAd()),
                new Vector2(.64f,.065f), new Vector2(.91f,.165f));
            DLWPhoneHudStyle.StationButton(payAd);
            AddRewardedVideoButtonIcon(payAd);
            Button PaymentButton(string key, string operation, string sprite, int cost, float center)
            {
                var control = DLWObjectWindowUi.Button(panel, key, cost.ToString(), () => PayForRepair(operation),
                    new Vector2(center - .095f,.065f), new Vector2(center + .095f,.165f));
                DLWPhoneHudStyle.StationButton(control);
                var icon = DLWMarketUi.CreateImage(control.image.rectTransform, "PaymentIcon", Color.white);
                icon.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/" + sprite);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.15f,.10f), new Vector2(.44f,.90f));
                var label = control.GetComponentInChildren<TMP_Text>(true);
                DLWMarketUi.SetAnchors(label.rectTransform, new Vector2(.44f,0f), new Vector2(.86f,1f));
                label.color = new Color(1f,.78f,.30f);
                label.fontSize = 42f;
                label.fontStyle = FontStyles.Bold;
                return control;
            }
            dock.onClick.AddListener(() =>
            {
                if (NewHomeStage >= 9)
                {
                    bool parked = !IsAsyaCollectorActive;
                    if (!DLWOnlineWorldRuntime.TryAsyaRangeAction(parked ? "borrow_asya_range" : "park_asya_range",
                        (success, _, error) =>
                        {
                            if (panel == null) return;
                            if (success && parked) { LeaveDialogue(); return; }
                            RefreshCollector();
                            if (!success) status.text = error == "asya-collector-repair-required"
                                ? GameLocalization.Text("dlw.slums.asya_range.repair")
                                : string.IsNullOrEmpty(error) ? GameLocalization.Text("dlw.slums.quest.retry") : error;
                        })) return;
                    dock.interactable = false;
                    return;
                }
                if (NewHomeStage == 7) { ShowHomeHandoff(true); return; }
                if (NewHomeStage >= 6) RunCollectorAction(false);
                else ShowAsyaTraining(panel);
            });
            repair.onClick.AddListener(OpenRepairDetails);
            void OpenRepairDetails()
            {
                if (repairingCollector) return;
                if (inspectRepair) { StartCoroutine(AnimateCollectorRepair()); return; }
                inspectRepair = true;
                hangar.gameObject.SetActive(true);
                dock.gameObject.SetActive(false);
                repair.GetComponentInChildren<TMP_Text>().text = GameLocalization.Text("dlw.slums.workshop.repair_confirm");
                bool paidRepair = NewHomeStage >= 9;
                repair.gameObject.SetActive(!paidRepair);
                paySol.gameObject.SetActive(paidRepair);
                payScrap.gameObject.SetActive(paidRepair);
                payAd.gameObject.SetActive(paidRepair);
                RefreshCollector();
            }
            DLWPhoneHudStyle.StationButton(repair);
            void RefreshCollector()
            {
                string id = "asya-collector-" + DLWOnlineCharacterRosterService.ActiveCharacterId;
                DLWPlayerShipSlotRecord collector = null;
                for (int i = 0; i < DLWPlayerShipHangarService.SlotCount; i++)
                {
                    var slot = DLWPlayerShipHangarService.GetSlot(i);
                    if (slot?.instanceId == id) { collector = slot; break; }
                }
                int condition = collector == null ? 30 : Mathf.RoundToInt(100f * collector.health / ship.MaximumHealth);
                displayedCondition = condition;
                float missing = collector == null ? 0f : Mathf.Max(0f, ship.MaximumHealth - collector.health);
                solPrice = Mathf.CeilToInt(35f * missing / ship.MaximumHealth);
                scrapPrice = Mathf.CeilToInt(25f * missing / ship.MaximumHealth);
                paySol.GetComponentInChildren<TMP_Text>(true).text = solPrice.ToString();
                payScrap.GetComponentInChildren<TMP_Text>(true).text = scrapPrice.ToString();
                RenderCondition(condition);
                bool ready = collector != null && collector.health >= ship.MaximumHealth;
                paySol.interactable = payScrap.interactable = !repairingCollector && collector != null && !ready;
                payAd.interactable = paySol.interactable;
                bool returning = NewHomeStage == 7 &&
                    DLWPlayerShipHangarService.ActiveShip?.instanceId == id;
                if (NewHomeStage >= 9)
                {
                    bool aboard = IsAsyaCollectorActive;
                    bool needsRepair = AsyaCollectorNeedsRepair(collector,ship);
                    bool available = aboard ? AsyaRangeStage == 3 :
                        (AsyaRangeStage is 1 or 3) && collector != null && !needsRepair;
                    var caption = dock.GetComponentInChildren<TMP_Text>(true);
                    caption.text = GameLocalization.Text(aboard
                        ? "dlw.slums.asya_range.action_park" : "dlw.slums.asya_range.action_depart");
                    caption.color = new Color(1f,.78f,.30f);
                    caption.fontStyle = FontStyles.Bold;
                    caption.enableAutoSizing = true;
                    caption.fontSizeMin = 31f;
                    caption.fontSizeMax = 42f;
                    caption.fontSize = 42f;
                    if (hangar.rect.width > 0f)
                    {
                        float width = caption.GetPreferredValues(caption.text, float.PositiveInfinity, float.PositiveInfinity).x + 80f;
                        float half = Mathf.Min(.28f, width / (2f * hangar.rect.width));
                        DLWMarketUi.SetAnchors(dock.image.rectTransform, new Vector2(.71f-half,0f), new Vector2(.71f+half,.15f));
                    }
                    dock.interactable = !repairingCollector && available;
                    repair.interactable = !repairingCollector && (!inspectRepair || !ready);
                    status.text = inspectRepair ? GameLocalization.Text(ready
                        ? "dlw.slums.workshop.repair_ready" : "dlw.slums.workshop.repair_payment")
                        : !hangar.gameObject.activeSelf || available ? "" :
                        AsyaRangeStage < 1 ? GameLocalization.Text("dlw.slums.asya_range.hangar_locked") :
                        !aboard && needsRepair ? GameLocalization.Text("dlw.slums.asya_range.repair") : "";
                    return;
                }
                dock.GetComponentInChildren<TMP_Text>().text = GameLocalization.Text(returning
                    ? "dlw.slums.home.return_ship" : "dlw.slums.workshop.dock");
                dock.interactable = !repairingCollector && (returning || (ready && NewHomeStage < 7));
                repair.interactable = !repairingCollector && (!inspectRepair || !ready);
                status.text = ready || !hangar.gameObject.activeSelf ? "" : GameLocalization.Text("dlw.slums.workshop.dock_locked");
            }
            void RenderCondition(int condition)
            {
                DLWMarketUi.SetAnchors(hullFill.rectTransform, Vector2.zero, new Vector2(condition / 100f, 1f));
                hullFill.color = condition <= 15 ? new Color(.95f,.34f,.30f) :
                    condition < 50 ? new Color(1f,.75f,.29f) : new Color(.33f,.83f,.57f);
                details.text = GameLocalization.Text("dlw.slums.workshop.ship_description") + "\n\n" +
                    GameLocalization.Text("dlw.slums.workshop.hull") + $"  {condition}% / 100%\n" +
                    GameLocalization.Text("dlw.slums.workshop.cargo") + $"  {ship.CargoSlots}\n" +
                    GameLocalization.Text("dlw.slums.workshop.speed") + $"  {ship.MaximumSpeed:0}";
            }
            IEnumerator AnimateCollectorRepair(bool confirmed = false)
            {
                repairingCollector = true;
                dock.interactable = repair.interactable = false;
                paySol.interactable = payScrap.interactable = payAd.interactable = false;
                status.text = "";
                string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                int initial = displayedCondition;
                float start = Time.unscaledTime;
                while (panel != null && panel.gameObject.activeInHierarchy &&
                    character == DLWOnlineCharacterRosterService.ActiveCharacterId)
                {
                    float progress = Mathf.Clamp01((Time.unscaledTime - start) / 7f);
                    RenderCondition(Mathf.RoundToInt(Mathf.Lerp(initial, 99f, progress)));
                    if (progress >= 1f)
                    {
                        if (confirmed)
                        {
                            repairingCollector = false;
                            RefreshCollector();
                        }
                        else RunCollectorAction(true);
                        yield break;
                    }
                    yield return null;
                }
                repairingCollector = false;
            }
            void PayForRepair(string operation, string ticket = null)
            {
                if (repairingCollector || !inspectRepair) return;
                repairingCollector = true;
                paySol.interactable = payScrap.interactable = payAd.interactable = false;
                status.text = GameLocalization.Text("dlw.home.activity.loading");
                int price = operation == "repair_asya_sol" ? solPrice :
                    operation == "repair_asya_scrap" ? scrapPrice : -1;
                if (DLWOnlineWorldRuntime.TryAsyaRepair(operation, price, ticket, (success, _, error) =>
                {
                    if (panel == null || !panel.gameObject.activeInHierarchy) return;
                    if (success)
                    {
                        StartCoroutine(AnimateCollectorRepair(confirmed:true));
                        return;
                    }
                    repairingCollector = false;
                    RefreshCollector();
                    status.text = GameLocalization.Text(error switch
                    {
                        "asya-repair-insufficient-sol" or "not-enough-sol" or "Not enough SOL" => "dlw.home.activity.no_sol",
                        "asya-collector-repair-scrap-required" => "dlw.home.maintenance.no_scrap",
                        "asya-repair-price-changed" => "dlw.slums.workshop.repair_price_changed",
                        _ => "dlw.slums.quest.retry"
                    });
                }, (solars, scrap) =>
                {
                    if (panel == null) return;
                    solPrice = solars;
                    scrapPrice = scrap;
                    paySol.GetComponentInChildren<TMP_Text>(true).text = solPrice.ToString();
                    payScrap.GetComponentInChildren<TMP_Text>(true).text = scrapPrice.ToString();
                })) return;
                repairingCollector = false;
                RefreshCollector();
                status.text = GameLocalization.Text("dlw.slums.quest.retry");
            }
            IEnumerator WatchRepairAd()
            {
                if (repairingCollector || !inspectRepair) yield break;
                repairingCollector = true;
                RefreshCollector();
                string ticket = null;
                bool verified = false;
                yield return DLWOnlineWorldRuntime.PrepareAsyaRepairAd((value, isVerified) =>
                { ticket = value; verified = isVerified; }, watchedRepairTicket);
                if (panel == null) yield break;
                bool watched = !string.IsNullOrEmpty(ticket) && ticket == watchedRepairTicket;
                if (!verified && !watched && !string.IsNullOrEmpty(ticket) &&
                    MonetizationService.Ensure().CanShowAsyaRepairRewardedAd())
                {
                    RewardedAdResult? result = null;
                    MonetizationService.Ensure().ShowAsyaRepairRewardedAd(ticket, value => result = value);
                    yield return new WaitUntil(() => panel == null || result.HasValue);
                    if (panel == null) yield break;
                    watched = result?.IsCompleted == true;
                    if (watched) watchedRepairTicket = ticket;
                }
                if (watched && !verified)
                {
                    status.text = GameLocalization.Text("dlw.spy.reward.verifying");
                    float deadline = Time.unscaledTime + 30f;
                    while (panel != null && !verified && Time.unscaledTime < deadline)
                    {
                        yield return new WaitForSecondsRealtime(2f);
                        yield return DLWOnlineWorldRuntime.PrepareAsyaRepairAd((value, isVerified) =>
                        { if (value == ticket) verified = isVerified; }, ticket);
                    }
                }
                if (panel == null) yield break;
                repairingCollector = false;
                if (verified) PayForRepair("repair_asya_ad", ticket);
                else
                {
                    RefreshCollector();
                    status.text = GameLocalization.Text(watched ? "dlw.slums.work.ad_pending" : "dlw.tavern.ad_unavailable");
                }
            }
            void RunCollectorAction(bool fix)
            {
                if (!DLWOnlineWorldRuntime.TryUseAsyaCollector(fix, (success, _, error) =>
                {
                    repairingCollector = false;
                    if (panel == null) return;
                    if (success && !fix) { LeaveDialogue(); return; }
                    RefreshCollector();
                    if (!success) status.text = string.IsNullOrEmpty(error) ?
                        GameLocalization.Text("dlw.slums.quest.retry") : error;
                }))
                {
                    repairingCollector = false;
                    RefreshCollector();
                    status.text = GameLocalization.Text("dlw.slums.quest.retry");
                    return;
                }
                dock.interactable = repair.interactable = false;
            }
            string[] services = { "repairs", "upgrades", "hangar" };
            string[] icons = { "wrench", "sliders", "ship" };
            RectTransform detailWindow = null;
            void Select(int index)
            {
                if (repairingCollector || detailWindow != null) return;
                inspectRepair = false;
                hangar.gameObject.SetActive(false);
                dock.gameObject.SetActive(false);
                repair.gameObject.SetActive(false);
                paySol.gameObject.SetActive(false);
                payScrap.gameObject.SetActive(false);
                payAd.gameObject.SetActive(false);
                status.gameObject.SetActive(false);
                if (index < 0 || index >= services.Length) return;

                string windowName = index switch
                {
                    0 => "AsyaWorkshopRepair",
                    1 => "AsyaWorkshopUpgrades",
                    _ => "AsyaWorkshopHangar"
                };
                detailWindow = StationSection(panel, windowName,
                    GameLocalization.Text("dlw.slums.workshop." + services[index]), CloseDetails);
                if (index == 1)
                {
                    var description = DLWObjectWindowUi.Label(detailWindow, "ServiceDetails",
                        GameLocalization.Text("dlw.slums.workshop.upgrades_info"), 36f,
                        new Vector2(.10f,.26f), new Vector2(.90f,.76f));
                    description.alignment = TextAlignmentOptions.Center;
                    description.textWrappingMode = TextWrappingModes.Normal;
                    return;
                }

                MoveDetails(detailWindow);
                hangar.gameObject.SetActive(true);
                status.gameObject.SetActive(true);
                if (index == 0) OpenRepairDetails();
                else
                {
                    dock.gameObject.SetActive(true);
                    RefreshCollector();
                }

                void CloseDetails()
                {
                    if (repairingCollector) return;
                    var closing = detailWindow;
                    detailWindow = null;
                    if (index != 1) MoveDetails(panel);
                    closing.gameObject.SetActive(false);
                    Destroy(closing.gameObject);
                    Select(-1);
                }
            }
            void MoveDetails(RectTransform parent)
            {
                hangar.SetParent(parent,false);
                DLWMarketUi.SetAnchors(hangar,new Vector2(.06f,.08f),new Vector2(.94f,.82f));
                status.rectTransform.SetParent(parent,false);
                repair.image.rectTransform.SetParent(parent,false);
                paySol.image.rectTransform.SetParent(parent,false);
                payScrap.image.rectTransform.SetParent(parent,false);
                payAd.image.rectTransform.SetParent(parent,false);
            }
            for (int i = 0; i < services.Length; i++)
            {
                int index = i;
                float top = .84f - i * .25f;
                DLWObjectWindowUi.StationMenuCard(panel, services[i],
                    GameLocalization.Text("dlw.slums.workshop." + services[i]), null, icons[i],
                    () => Select(index), top - .21f, top);
            }
            Select(inspectAtOpen ? 0 : initialTab);
            // Reuse the existing refreshed availability and server-owned boarding callback.
            // If boarding is locked, the hangar stays visible with its normal explanation.
            if (boardAtOpen && dock.gameObject.activeInHierarchy && dock.interactable)
                dock.onClick.Invoke();
        }

        private void ShowNewHomeDiscussion()
        {
            if(NewHomeGiftStage>=3)
            {
                if(slumsQuestWindow!=null)ReturnToSlumsConversation();
                if(slumsContactWindow!=null)slumsContactWindow.gameObject.SetActive(false);
                return;
            }
            if(NewHomeStage==0 || NewHomeGiftActive){ShowNewHomeGiftDialogue(false);return;}
            if (!FamilyDone || slumsStationWindow == null) return;
            RectTransform discussion = null;
            void CloseDiscussion() => Destroy(discussion.gameObject);
            discussion = StationSection(slumsStationWindow, "NewHomeDiscussion", "", CloseDiscussion);
            var title = DLWObjectWindowUi.Label(discussion, "QuestTitle",
                GameLocalization.Text("dlw.slums.home.title"), 56f,
                new Vector2(.15f,.85f), new Vector2(.85f,.98f));
            title.alignment = TextAlignmentOptions.Center;
            title.fontStyle = FontStyles.Bold;
            title.color = new Color(1f,.78f,.3f);

            bool postOffice = slumsStationStep.station == "SlumsHive02";
            var avatar = new GameObject("SpeakerPortrait", typeof(RectTransform))
                .GetComponent<RectTransform>();
            avatar.SetParent(discussion, false);
            DLWMarketUi.SetAnchors(avatar, new Vector2(.195f,.54f), new Vector2(.195f,.54f));
            avatar.sizeDelta = new Vector2(320f, 320f);

            var picture = new GameObject("PictureWindow", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            picture.rectTransform.SetParent(avatar, false);
            SetStationPortrait(picture, slumsStationStep);
            picture.preserveAspect = true;
            picture.raycastTarget = false;
            DLWDialoguePortraitFrame.Decorate(avatar);
            // Keep the portrait above the backing and inside the frame opening.
            DLWMarketUi.SetAnchors(picture.rectTransform, new Vector2(.155f,.155f), new Vector2(.845f,.845f));
            picture.transform.SetAsLastSibling();
            Transform portraitBorder = avatar.Find("DialogueProfileBorder");
            if (portraitBorder != null) portraitBorder.SetAsLastSibling();

            var speaker = DLWObjectWindowUi.Label(discussion, "Speaker",
                GameLocalization.Text(postOffice ? "dlw.slums.ui.sem" : "dlw.slums.ui.rada"), 40f,
                new Vector2(.06f,.23f), new Vector2(.33f,.33f));
            speaker.alignment = TextAlignmentOptions.Center;
            speaker.rectTransform.SetParent(avatar, false);
            speaker.rectTransform.anchorMin = new Vector2(-.22f, 0f);
            speaker.rectTransform.anchorMax = new Vector2(1.22f, 0f);
            speaker.rectTransform.offsetMin = new Vector2(0f, -62f);
            speaker.rectTransform.offsetMax = new Vector2(0f, -8f);
            speaker.fontStyle = FontStyles.Bold;
            speaker.color = new Color(1f,.78f,.3f);

            var body = DLWObjectWindowUi.Label(discussion, "Request",
                GameLocalization.Text(postOffice ? "dlw.slums.home.sem" : "dlw.slums.home.opening"), 46f,
                new Vector2(.35f,.25f), new Vector2(.93f,.81f));
            body.alignment = TextAlignmentOptions.TopLeft;
            Button action = DLWObjectWindowUi.Button(discussion, "HomeAction", "", () => { },
                new Vector2(.35f,.09f), new Vector2(.93f,.21f));
            var actionLabel = action.GetComponentInChildren<TMP_Text>();
            actionLabel.fontSizeMax = 38f;
            ApplySlumsBespokeDialogue(discussion, avatar, speaker, body, action);
            if (!postOffice && NewHomeStage >= 3)
            {
                body.text = GameLocalization.Text(NewHomeStage == 3 ? "dlw.slums.home.rada_delivery" : "dlw.slums.home.rada_after_delivery");
                StartCoroutine(NewHomeAction("status", discussion, action, false));
                return;
            }
            if (!postOffice)
            {
                NoraOption(action, GameLocalization.Text("dlw.slums.home.ask"), () =>
                {
                    body.text = GameLocalization.Text("dlw.slums.home.request");
                    StartCoroutine(NewHomeAction("status", discussion, action, false));
                });
                return;
            }
            StartCoroutine(NewHomeAction("status", discussion, action, postOffice));
        }

        private void ShowPostalWorkLicense()
        {
            if (slumsStationWindow == null || slumsStationStep?.station != "SlumsHive02") return;
            if (slumsStationWindow.Find("PostalWorkLicense") is RectTransform existing)
            {
                existing.gameObject.SetActive(true);
                existing.SetAsLastSibling();
                return;
            }
            RectTransform page = null;
            page = StationSection(slumsStationWindow, "PostalWorkLicense",
                GameLocalization.Text("dlw.slums.postal_license.title"), () =>
                {
                    if (page != null) { page.gameObject.SetActive(false); Destroy(page.gameObject); }
                });
            DLWObjectWindowUi.StationMenuCard(page, "LicenseProfile",
                GameLocalization.Text("dlw.slums.postal_license.level1"),
                GameLocalization.Text("dlw.slums.postal_license.requirement"), "contract", null, .58f, .83f);
            var status = DLWObjectWindowUi.Label(page, "ReputationStatus",
                GameLocalization.Text("dlw.slums.postal_license.loading"), 32f,
                new Vector2(.10f,.33f), new Vector2(.90f,.44f));
            status.alignment = TextAlignmentOptions.Center;
            var logistics = DLWObjectWindowUi.Label(page, "LogisticsRequirement", "", 30f,
                new Vector2(.10f,.45f), new Vector2(.90f,.56f));
            logistics.alignment = TextAlignmentOptions.Center;
            bool ReadLogisticsRequirement()
            {
                bool known = DLWOnlineCharacterRosterService.TryGetActive(out var character) &&
                    character.professionSkills != null;
                bool unlocked = known && DLWProfessionProgress.IsUnlocked(character.professionSkills, "logistics");
                logistics.text = GameLocalization.Text(!known ? "dlw.slums.postal_license.logistics_unknown" :
                    unlocked ? "dlw.slums.postal_license.logistics_open" : "dlw.slums.postal_license.logistics_locked");
                logistics.color = unlocked ? new Color(.44f,.90f,.55f) : new Color(1f,.78f,.43f);
                return unlocked;
            }
            ReadLogisticsRequirement();
            var note = DLWObjectWindowUi.Label(page, "PurchaseStatus",
                GameLocalization.Text("dlw.slums.postal_license.pending"), 28f,
                new Vector2(.10f,.22f), new Vector2(.90f,.35f));
            note.alignment = TextAlignmentOptions.Center;
            var buy = DLWObjectWindowUi.Button(page, "PurchaseLicense",
                GameLocalization.Text("dlw.slums.postal_license.purchase"), null,
                new Vector2(.25f,.09f), new Vector2(.75f,.20f));
            buy.interactable = false; // No price or server issuance contract has been defined.
            bool received = false;
            StartCoroutine(FetchSlumsReputation(_ =>
            {
                if (page != null && !received)
                    status.text = GameLocalization.Text("dlw.slums.postal_license.unavailable");
            }, points =>
            {
                if (page == null) return;
                received = true;
                bool eligible = points >= 50 && ReadLogisticsRequirement();
                status.text = string.Format(GameLocalization.Text(eligible
                    ? "dlw.slums.postal_license.eligible" : "dlw.slums.postal_license.locked"), points);
                status.color = eligible ? new Color(.44f,.90f,.55f) : new Color(1f,.78f,.43f);
            }));
        }

        private void ShowPostalStorageRoom()
        {
            if (!FamilyDone || slumsStationWindow == null) return;
            if (slumsStationWindow.Find("PostalStorageRoom") is RectTransform existing)
            {
                existing.gameObject.SetActive(true);
                existing.SetAsLastSibling();
                return;
            }
            RectTransform room = null;
            room = StationSection(slumsStationWindow, "PostalStorageRoom",
                GameLocalization.Text("dlw.slums.home.mail_storage"), () => Destroy(room.gameObject));
            RectTransform art = DLWPostalStorageArt.Build(room, authorId =>
            {
                // authorId identifies the touched v114 parcel for future content mapping.
                // The current server contract exposes only confirmed mail inventory, so
                // inspection continues into the existing authoritative mail screen.
                ShowNewHomeDiscussion();
            });
            if (art == null)
            {
                Destroy(room.gameObject);
                ShowNewHomeDiscussion();
            }
        }

        [Serializable] private sealed class NewHomeRequest { public string characterId, action, direction, instanceId, activityId, transactionId, stationId, itemId, benefit, adTicket, workshopAction; public int expectedPrice, cargoSlotIndex, slotIndex, amount; public long expectedCargoRevision, expectedHangarCargoRevision; public bool cargoStorage; }
        [Serializable] private sealed class AsyaSkillReward { public bool unlocked; public int gained; }
        [Serializable] private sealed class AsyaTrainingReward { public AsyaSkillReward piloting, navigation; }
        [Serializable] private sealed class HomeActivityReceipt
        {
            public string activityId, needId, transactionId;
            public int gain, durationSeconds;
            public float remainingSeconds;
        }
        [Serializable] private sealed class HomeMaintenanceReceipt
        {
            public int capacity, remainingSeconds, availableScrap;
            public int upgradeLevel, upgradeCost, upgradeScrap, nextCapacity, solRefillUnits, solRefillCost;
            public int installingUpgradeLevel, upgradeRemainingSeconds, upgradeDurationSeconds;
            public float stock, condition;
        }
        [Serializable] private sealed class HomeMaintenancePurchase
        {
            public string characterId, action, transactionId;
            public int amount, upgradeLevel;
        }
        [Serializable] private sealed class HangarPartRequirement { public string itemId, slotId, title; public int price; public bool owned, installed, inShipCargo; }
        [Serializable] private sealed class HangarPartsPayload { public HangarPartRequirement[] required; public int installedCount, requiredCount; public bool complete; }
        [Serializable] private sealed class WorkshopResource { public string resourceId; public int amount; }
        [Serializable] private sealed class WorkshopRecipe { public string action, shipSize, definitionId; public WorkshopResource[] ingredients; public WorkshopResource output; }
        [Serializable] private sealed class WorkshopCargo { public WorkshopResource[] resources; }
        [Serializable] private sealed class WorkshopPlayerHangar { public int freeSlots; }
        [Serializable] private sealed class PersonalHangarBay { public int slotIndex, repairCostScrap, depositedScrap, remainingScrap, buildSeconds, remainingSeconds; public long readyAtUnix, buildStartedAtUnix; public bool ready, blueprintOwned, building; public string shipSize, shipInstanceId, shipDefinitionId; public WorkshopRecipe recipe; }
        [Serializable] private sealed class AssemblyConstruction
        {
            public int depositedScrap, requiredScrap, availableScrap, buildSeconds, remainingSeconds;
            public bool ready, processingUnlocked, equipmentReady;
            public SalvageEquipment[] equipment;
        }
        [Serializable] private sealed class SalvageEquipment
        {
            public string itemId;
            public bool owned, installed, inShipCargo;
        }
        [Serializable] private sealed class WorkshopStatus { public AssemblyConstruction assemblyConstruction, salvageConstruction; public bool hangarReady; public WorkshopCargo cargo; public PersonalHangarBay[] physicalSlots; public WorkshopRecipe[] craftRecipes; public WorkshopPlayerHangar playerHangar; }
        [Serializable] private sealed class NewHomeResponse { public bool success, homeOwned, homeGiftGranted, hangarReady, hangarRepairing, hangarRepairAdVerified, hangarRepairAdReputationAvailable, hangarRepairAdScrapAvailable, activeShipDocked; public int hangarRepairSeconds, sectorReputation, requiredSectorReputation, hangarScrap, requiredHangarScrap, availableHangarScrap; public string error, hangarRepairAdTicket, hangarRepairAdBenefit; public HomeActivityReceipt activity; public HomeMaintenanceReceipt maintenance; public DLWOnlineCapsuleCargoSnapshot shipCargo, hangarCargo; public PersonalHangarBay[] hangarSlots; public DLWOnlinePlayerHangarSnapshot playerHangar; public WorkshopStatus workshop; public DLWOnlineImperialWalletSnapshot wallet; public HomeRoomRestoration homeRoomRestoration; public int stage, homeGiftStage; public long readyAt; public MailInventory inventory, storage; public AsyaTrainingReward training; public HangarPartsPayload hangarParts, parts, blueprints, salvageEquipment; }

        private void ConfigureStationRoot()
        {
            var station = slumsStationWindow;
            station.gameObject.AddComponent<CanvasGroup>();
            if (station.TryGetComponent<DLWGameplayModalGuard>(out var guard))
            {
                guard.enabled = false;
                guard.enabled = true;
            }
            DLWObjectWindowUi.EnlargeStationClose(station);
            DLWObjectWindowUi.AddStationHeaderAction(station, "Minimize", "minimize", 122f, MinimizeStation);
            StyleSlumsStationHeader(station);
        }

        private RectTransform StationSection(RectTransform parent, string name, string title,
            UnityEngine.Events.UnityAction back)
        {
            var section = FullStationOverlay(parent, name, title, LeaveDialogue);
            ConfigureStationSection(section, back);
            DLWRoomBlinkTransition.Reveal(ui, section);
            return section;
        }

        private void ConfigureStationSection(RectTransform section, UnityEngine.Events.UnityAction back)
        {
            if (section.Find("BackBounds") != null) return;
            if (section.Find("CloseBounds/Close")?.GetComponent<Button>() is Button close)
            {
                close.onClick.RemoveAllListeners();
                close.onClick.AddListener(LeaveDialogue);
                DLWStationClickSound.Bind(close);
            }
            DLWObjectWindowUi.CenterStationTitle(section);
            DLWObjectWindowUi.EnlargeStationClose(section);
            DLWObjectWindowUi.AddStationHeaderAction(section, "Minimize", "minimize", 122f, MinimizeStation);
            DLWObjectWindowUi.AddStationHeaderAction(section, "Back", "back", 224f,
                () => DLWRoomBlinkTransition.Play(ui, () => back?.Invoke()));
            if (section.Find("Title") is RectTransform heading)
                DLWMarketUi.SetAnchors(heading, new Vector2(.23f,.89f), new Vector2(.77f,.985f));
            StyleSlumsStationHeader(section);
        }

        private static void StyleSlumsStationHeader(RectTransform root)
        {
            if(!DLWStationNpcDialogueTemplate.Supports(root))return;
            if(root.GetComponent<Image>() is Image rootSurface)DLWRadaMobileDialogue.StylePanel(rootSurface);
            string[] names={"Back","Minimize","Close"};
            for(int i=0;i<names.Length;i++)
            {
                if(root.Find(names[i]+"Bounds") is not RectTransform bounds)continue;
                DLWMarketUi.SetAnchors(bounds,new Vector2(.755f+i*.076f,.885f),new Vector2(.819f+i*.076f,.975f));
                var button=bounds.GetComponentInChildren<Button>(true);if(button==null)continue;
                if(button.TryGetComponent<AspectRatioFitter>(out var fit))fit.enabled=false;
                DLWMarketUi.SetAnchors(button.image.rectTransform,Vector2.zero,Vector2.one);
                DLWRadaMobileDialogue.StyleButton(button,true);
                if(button.transform.Find("ActionIcon") is RectTransform glyph)
                {
                    glyph.anchorMin=glyph.anchorMax=glyph.pivot=new Vector2(.5f,.5f);
                    glyph.anchoredPosition=Vector2.zero;glyph.sizeDelta=new Vector2(42,42);
                    if(glyph.GetComponent<Image>() is Image icon)icon.color=new Color(1f,.80f,.49f);
                }
                bounds.SetAsLastSibling();
            }
        }
        private void MinimizeStation()
        {
            if (slumsStationWindow == null || !slumsStationWindow.TryGetComponent<CanvasGroup>(out var group)) return;
            group.alpha = 0f;
            group.interactable = group.blocksRaycasts = false;
            if (stationRestoreButton != null) return;
            var stationWindow = slumsStationWindow;
            var dock = storyDock;
            dock?.SetWindowMinimized(true);
            string stationId = stationWindow.name switch
            {
                "PersonalHangar" => PersonalHangarStationId,
                "BlindBeaconWindow" => BlindBeaconStationId,
                _ => slumsStationStep?.station
            };
            stationRestoreButton = DLWObjectActionRuntime.CreateRestoreAction(ui,
                () => dock != null ? dock.transform as RectTransform :
                    string.IsNullOrEmpty(stationId) ? null : FindStoryTarget(stationId),
                GameLocalization.Text("dlw.slums.station.restore"), () =>
                {
                    if (stationWindow == null || slumsStationWindow != stationWindow) return;
                    dock?.SetWindowMinimized(false);
                    group.alpha = 1f;
                    group.interactable = group.blocksRaycasts = true;
                    stationWindow.SetAsLastSibling();
                    Destroy(stationRestoreButton.gameObject);
                    stationRestoreButton = null;
                }, () => stationWindow != null && slumsStationWindow == stationWindow &&
                    group.alpha == 0f && (dock == null || dock.IsDockedFor(capsule)));
        }

        internal static RectTransform FullStationOverlay(RectTransform parent, string name,
            string title, UnityEngine.Events.UnityAction close, bool copper = false)
        {
            RectTransform panel = DLWObjectWindowUi.Frame(parent, name, title, close, copper: copper);
            DLWMarketUi.SetAnchors(panel, Vector2.zero, Vector2.one);
            panel.SetAsLastSibling();

            Image backdrop = panel.GetComponent<Image>();
            backdrop.raycastTarget = true;
            return panel;
        }

        private void ShowPersonalHome(bool hangar = false)
        {
            RectTransform panel = null;
            if (hangar)
            {
                if (slumsStationWindow != null) return;
                panel = DLWObjectWindowUi.Frame(ui, "PersonalHangar",
                    GameLocalization.Text("dlw.slums.info.airlock"), LeaveDialogue, copper: true);
                slumsStationWindow = panel;
                ConfigureStationRoot();
            }
            else
            {
                if (slumsStationWindow == null || slumsStationWindow.Find("PersonalHome") != null) return;
                panel = StationSection(slumsStationWindow, "PersonalHome",
                    GameLocalization.Text("dlw.slums.service.housing"), () => Destroy(panel.gameObject));
            }
            DLWObjectWindowUi.CenterStationTitle(panel);
            if(!hangar && NewHomeGiftDoorPending && CampaignKey!=null)
            {
                PlayerPrefs.SetInt(CampaignKey+".newHomeGiftStage",4);PlayerPrefs.Save();
                ui.GetComponent<DLWQuestLogRuntime>()?.UpdateQuestCards();
            }
            RectTransform menu = panel;
            RectTransform sectionWindow = null;
            RectTransform booksWindow = null;
            TMP_Text status = null;
            int tab = -1;
            RectTransform content = null;
            bool restChoicesVisible = false;
            int restActivityChoice = -1;
            Image restChoicesShade = null;
            string[] sections = hangar ? new[] { "hangar", "storage", "workshop" } :
                new[] { "rest", "hygiene", "storage", "management" };
            bool busy = false;
            string pendingActivityTransaction = null, pendingActivityId = null, pendingActivityCharacter = null;
            const float gap = .025f;
            float height = (.75f - (sections.Length - 1) * gap) / sections.Length;
            // The residential root is an interior, not a generic card list. The four actions
            // retain their existing callbacks and open the same child sections as before.
            RectTransform homeEntryArt = hangar ? DLWHangarEntryArt.Build(menu) : DLWHomeEntryArt.Build(menu);
            if(!hangar)StartCoroutine(SyncHomeRoomRestoration(menu));
            if(!hangar && homeEntryArt!=null)
                DLWHomeEntryArt.Interaction(homeEntryArt,"residence",HomeGiftText("residents_title"),()=>OpenHomeResidentsWindow(menu));
            for (int i = 0; i < sections.Length; i++)
            {
                int index = i;
                string key = sections[i];
                string title = key=="hygiene"?HomeGiftText("bathroom"):GameLocalization.Text(key == "rest" ? "dlw.home.personal_room" : "dlw.home." + key);
                string icon = key switch
                {
                    "rest" => "need-rest", "hygiene" => "need-hygiene", "storage" => "package",
                    "management" => "sliders", "workshop" => "wrench", "hangar" => "ship", _ => "enter"
                };
                float top = .85f - i * (height + gap);
                if (homeEntryArt != null)
                {
                    if (hangar) DLWHangarEntryArt.Interaction(homeEntryArt, key, title, OpenSection);
                    else DLWHomeEntryArt.Interaction(homeEntryArt, key,
                        title,
                        OpenSection,available:()=>!NewHomeGiftActive || key=="management" || HomeRoomRestored(key=="rest"?"bedroom":key=="hygiene"?"hygiene_room":"personal_storage"));
                }
                else
                    DLWObjectWindowUi.StationMenuCard(menu, key, title, null, icon, OpenSection, top - height, top);

                void OpenSection()
                {
                    if (busy || sectionWindow != null) return;
                    if(!hangar && NewHomeGiftActive && key!="management" && !HomeRoomRestored(key=="rest"?"bedroom":key=="hygiene"?"hygiene_room":"personal_storage"))return;
                    if (key == "management") { OpenHomeManagement(menu); return; }
                    sectionWindow = StationSection(menu, "PersonalHomeSection", title, () =>
                    {
                        if (busy) return;
                        sectionWindow.gameObject.SetActive(false);
                        Destroy(sectionWindow.gameObject);
                        sectionWindow = null;
                        panel = menu;
                        content = null;
                        tab = -1;
                    });
                    panel = sectionWindow;
                    if (key == "hangar")
                    {
                        ShowHangarMenu();
                        return;
                    }
                    restChoicesVisible = false;
                    restChoicesShade = key == "rest"
                        ? DLWRestRoomArt.Build(panel, () =>
                        {
                            restChoicesVisible = !restChoicesVisible;
                            ApplyRestChoicesVisibility();
                        }, key == "hygiene"
                            ? "DynastyLegacy/dlw_slums_hygiene_interior_v173"
                            : "DynastyLegacy/dlw_lastlight_rest_interior_v117", "dlw.home." + key,
                            key == "rest" ? (UnityEngine.Events.UnityAction<int>)(choice =>
                            {
                                if(choice==3 || choice==4){OpenMyBooks();return;}
                                restActivityChoice = choice;
                                string activityId = choice == 1 ? "sleep" : choice == 2 ? "full_sleep" : "nap";
                                // The start endpoint validates condition and availability atomically.
                                if (!busy)
                                {
                                    restChoicesVisible = false;
                                    ApplyRestChoicesVisibility();
                                    StartCoroutine(Request("home_activity", activityId: activityId));
                                }
                                else
                                {
                                    ShowRestNotice(GameLocalization.Text("dlw.home.activity.loading"));
                                }
                            }) : null) : null;
                    if(key=="rest")DLWHomeHygieneMeter.AttachRest(panel.Find("RestRoomArt/Interior") as RectTransform);
                    if(key=="hygiene")
                    {
                        // Replace the legacy single choice button with real object interactions.
                        var oldArt=panel.Find("RestRoomArt");
                        if(oldArt!=null){oldArt.gameObject.SetActive(false);Destroy(oldArt.gameObject);}
                        panel.Find("RestChoices")?.gameObject.SetActive(false);
                        panel.Find("RestTitlePlate")?.gameObject.SetActive(false);
                        restChoicesShade=DLWHomeHygieneArt.Build(panel,choice=>
                        {
                            if(busy)return;restChoicesVisible=false;ApplyRestChoicesVisibility();
                            string activity=choice==0?"wash":choice==1?"shower":"hygiene_full";
                            StartCoroutine(Request("home_activity",activityId:activity));
                        },()=>!busy);
                    }
                    status = DLWObjectWindowUi.Label(panel, "Status", "", 29f,
                        new Vector2(.08f,.02f), new Vector2(.92f,.085f));
                    Select(index);
                    if (key == "rest" && !hangar)
                    {
                        sectionWindow.Find("RestTitlePlate")?.gameObject.SetActive(false);
                        DLWStationEntranceTitle.Attach(sectionWindow);
                    }
                }
            }

            void OpenMyBooks()
            {
                if(busy || booksWindow!=null)return;
                booksWindow=StationSection(panel,"PersonalHomeBooks",GameLocalization.Text("dlw.home.books.title"),()=>
                {
                    if(booksWindow!=null)Destroy(booksWindow.gameObject);booksWindow=null;
                });
                StyleHomeInspectionFrame(booksWindow);
                var book=DLWReadingBookCatalog.Current;
                if(book==null)
                {
                    RepairLabel(booksWindow,"EmptyLibrary",GameLocalization.Text("dlw.home.books.empty"),40,
                        new Vector2(.10f,.35f),new Vector2(.90f,.65f)).alignment=TextAlignmentOptions.Center;
                    return;
                }
                var card=RepairCard(booksWindow,"Sector34LoreBook",new Vector2(.055f,.36f),new Vector2(.945f,.82f)).rectTransform;
                var icon=DLWPhoneHudStyle.Icon(card,"book",new Color(1f,.8f,.48f),140f,0f);
                DLWMarketUi.SetAnchors(icon.rectTransform,new Vector2(.045f,.18f),new Vector2(.20f,.82f));
                icon.preserveAspect=true;icon.raycastTarget=false;
                var title=RepairLabel(card,"BookTitle",book.title.Value,48,new Vector2(.245f,.58f),new Vector2(.95f,.91f));
                title.color=new Color(1f,.8f,.48f);
                RepairLabel(card,"BookDescription",GameLocalization.Text("dlw.home.books.description"),36,
                    new Vector2(.245f,.27f),new Vector2(.95f,.57f));
                RepairLabel(card,"BookPages",GameLocalization.Format("dlw.home.books.page_count",book.pages?.Length??0),32,
                    new Vector2(.245f,.07f),new Vector2(.95f,.25f));
                var read=RepairButton(booksWindow,"ReadBook",GameLocalization.Text("dlw.home.books.read"),
                    new Vector2(.35f,.17f),new Vector2(.65f,.29f),()=>
                    {
                        if(busy)return;
                        Destroy(booksWindow.gameObject);booksWindow=null;
                        restActivityChoice=3;restChoicesVisible=false;ApplyRestChoicesVisibility();
                        StartCoroutine(Request("home_activity",activityId:"nap"));
                    });
                var caption=read.GetComponentInChildren<TMP_Text>(true);caption.fontSize=44;
                var readRect=read.image.rectTransform;readRect.anchorMin=readRect.anchorMax=new Vector2(.5f,.23f);
                readRect.pivot=new Vector2(.5f,.5f);readRect.anchoredPosition=Vector2.zero;
                readRect.sizeDelta=new Vector2(Mathf.Ceil(caption.GetPreferredValues(caption.text).x)+88f,110f);
            }

            void Select(int index)
            {
                if (busy) return;
                tab = index;
                status.text = "";
                var retry = panel.Find("RetryHomeStatus");
                if (retry != null) retry.gameObject.SetActive(false);
                ReplaceContent();
                if (sections[index] is "storage" or "hangar") StartCoroutine(Request("home_storage"));
                else if (sections[index] == "workshop") ShowWorkshop();
                else
                {
                    if(!hangar && NewHomeGiftActive){ShowActivityChoices(verified:true);return;}
                    ShowActivityChoices(verified: false);
                    StartCoroutine(Request("home_maintenance_status"));
                }
            }

            void ShowActivityChoices(bool verified)
            {
                if (sections[tab] == "rest")
                {
                    ActivityCard(0,"nap","need-rest",60,20,0,0,verified);
                    ActivityCard(1,"sleep","need-rest",300,60,0,0,verified);
                    ActivityCard(2,"full_sleep","need-rest",240,80,0,0,verified);
                }
                else
                {
                    ActivityCard(0,"wash","need-hygiene",10,20,12,1,verified);
                    ActivityCard(1,"shower","need-hygiene",20,50,24,2,verified);
                    ActivityCard(2,"hygiene_full","need-hygiene",40,80,35,3,verified);
                }
            }

            void ShowHomeActivities(HomeMaintenanceReceipt maintenance)
            {
                bool rest = sections[tab] == "rest";
                if (maintenance == null)
                {
                    status.text = GameLocalization.Text("dlw.sector.unavailable");
                    CompactWorkButton(content, "RetryHomeCondition", GameLocalization.Text("dlw.slums.quest.retry"),
                        () => Select(tab), .5f, .4f, .45f);
                    return;
                }
                if (!NewHomeGiftActive && (rest ? maintenance.condition <= 20f : maintenance.condition < 50f))
                {
                    var title = DLWObjectWindowUi.Label(content, "RepairRequired",
                        GameLocalization.Text("dlw.home.maintenance.repair_required"), 45f,
                        new Vector2(.08f,.56f), new Vector2(.92f,.77f));
                    title.alignment = TextAlignmentOptions.Center;
                    title.color = new Color(1f,.78f,.30f);
                    DLWObjectWindowUi.Label(content, "RepairThreshold", GameLocalization.Text(rest
                        ? "dlw.home.maintenance.rest_locked" : "dlw.home.maintenance.hygiene_locked"), 32f,
                        new Vector2(.08f,.39f), new Vector2(.92f,.55f)).alignment = TextAlignmentOptions.Center;
                    CompactWorkButton(content, "OpenRepairSupplies", GameLocalization.Text("dlw.home.management.condition"),
                        () => OpenHomeManagement(panel, showCondition: true, closed: () => Select(tab)),
                        .5f, .17f, .45f);
                    return;
                }
                ShowActivityChoices(verified: true);
            }

            void ShowHangarMenu()
            {
                RectTransform hangarMenu = panel;
                void OpenHangarBays()
                {
                    if (busy || hangarMenu.Find("HangarBaysSection") != null) return;
                    RectTransform bays = null;
                    bays = StationSection(hangarMenu, "HangarBaysSection", GameLocalization.Text("dlw.home.hangar"), () =>
                    {
                        if (busy) return;
                        bays.gameObject.SetActive(false);
                        Destroy(bays.gameObject);
                        panel = hangarMenu;
                        content = null;
                        status = null;
                        tab = -1;
                    });
                    panel = bays;
                    status = DLWObjectWindowUi.Label(panel, "Status", "", 29f,
                        new Vector2(.08f,.02f), new Vector2(.92f,.085f));
                    Select(Array.IndexOf(sections, "hangar"));
                }

                RectTransform hangarArt = DLWHangarSectionsArt.Build(hangarMenu);
                if (hangarArt != null)
                {
                    DLWHangarSectionsArt.Interaction(hangarArt, "hangar",
                        GameLocalization.Text("dlw.home.hangar"), OpenHangarBays);
                    DLWHangarSectionsArt.Interaction(hangarArt, "assembly",
                        GameLocalization.Text("dlw.hangar.workshop.assembly"), () =>
                            OpenWorkshopService(hangarMenu, "assembly",
                                GameLocalization.Text("dlw.hangar.workshop.assembly")));
                    return;
                }

                DLWObjectWindowUi.StationMenuCard(hangarMenu, "HangarBays",
                    GameLocalization.Text("dlw.home.hangar"), null, "ship", OpenHangarBays, .53f, .81f);
                AddWorkshopService(hangarMenu, "assembly", "ship-assembly", .17f, .45f);
            }

            void ShowWorkshop()
            {
                RectTransform workshopMenu = panel;
                RectTransform workshopArt = DLWWorkshopSectionsArt.Build(workshopMenu);
                if (workshopArt != null)
                {
                    DLWWorkshopSectionsArt.Interaction(workshopArt, "salvage",
                        GameLocalization.Text("dlw.hangar.workshop.salvage"), () =>
                            OpenWorkshopService(workshopMenu, "salvage",
                                GameLocalization.Text("dlw.hangar.workshop.salvage")));
                    DLWWorkshopSectionsArt.Interaction(workshopArt, "crafting",
                        GameLocalization.Text("dlw.hangar.workshop.crafting"), () =>
                            OpenWorkshopService(workshopMenu, "crafting",
                                GameLocalization.Text("dlw.hangar.workshop.crafting")));
                    return;
                }
                AddWorkshopService(workshopMenu, "salvage", "salvage", .53f, .81f, "dlw.hangar.workshop.salvage_description");
                AddWorkshopService(workshopMenu, "crafting", "crafting", .17f, .45f, "dlw.hangar.workshop.crafting_description");
            }

            void AddWorkshopService(RectTransform parent, string key, string icon, float bottom, float top, string descriptionKey = null)
            {
                string title = GameLocalization.Text("dlw.hangar.workshop." + key);
                DLWObjectWindowUi.StationMenuCard(parent, key, title,
                    descriptionKey == null ? null : GameLocalization.Text(descriptionKey), icon, () =>
                        OpenWorkshopService(parent, key, title), bottom, top);
            }

            void OpenWorkshopService(RectTransform parent, string key, string title)
            {
                if (parent.Find("WorkshopService") != null) return;
                RectTransform service = null;
                service = StationSection(parent, "WorkshopService", title, () =>
                {
                    service.gameObject.SetActive(false);
                    Destroy(service.gameObject);
                });
                DLWObjectWindowUi.CenterStationTitle(service);
                if (key == "salvage") DLWWorkshopRoomArt.Install(service);
                StartCoroutine(RequestWorkshop(service, key));
            }

            IEnumerator RequestWorkshop(RectTransform service, string section, string operation = "status",
                long expectedCargoRevision = 0)
            {
                var prior = service.Find("WorkshopContent");
                if (prior != null) { prior.gameObject.SetActive(false); Destroy(prior.gameObject); }
                var body = new GameObject("WorkshopContent", typeof(RectTransform)).GetComponent<RectTransform>();
                body.SetParent(service, false);
                DLWMarketUi.SetAnchors(body, new Vector2(.05f,.12f), new Vector2(.95f,.83f));
                service.GetComponent<DLWWorkshopRoomArt>()?.SetContent(body);
                var notice = DLWObjectWindowUi.Label(body, "Notice", GameLocalization.Text("dlw.home.activity.loading"),
                    28f, new Vector2(.03f,0f), new Vector2(.97f,.15f));
                notice.alignment = TextAlignmentOptions.Center;
                TMP_Text constructionCountdown = null;
                RectTransform constructionTimeFill = null;
                int constructionDuration = 1;
                string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                string token = ProfileService.GetCurrentSessionToken();
                using var request = CreateHangarRequest(new NewHomeRequest
                {
                    characterId = character, stationId = PersonalHangarStationId, action = "hangar_workshop",
                    workshopAction = operation, expectedCargoRevision = expectedCargoRevision,
                    transactionId = operation == "status" ? null : Guid.NewGuid().ToString("N")
                }, token);
                yield return request.SendWebRequest();
                if (character != DLWOnlineCharacterRosterService.ActiveCharacterId || token != ProfileService.GetCurrentSessionToken()) yield break;
                NewHomeResponse response = ReadHangarResponse(request);
                if (response?.shipCargo != null) DLWOnlineCapsuleCargoRuntime.Apply(response.shipCargo);
                if (response?.success == true && operation != "status")
                    DLWCharacterCharacteristicsRuntime.RefreshInventoryIfOpen();
                if (response?.playerHangar != null) DLWPlayerShipHangarService.ApplyServer(response.playerHangar);
                if (response?.success == true && operation.StartsWith("install_salvage_", StringComparison.Ordinal))
                    DLWScrapPickupFeed.RefreshQuestItems();
                if (service == null || body == null || !body.gameObject.activeSelf) yield break;
                if (response?.workshop is not WorkshopStatus workshopStatus)
                {
                    Debug.LogWarning($"[PersonalHangar] Workshop {operation}: HTTP {request.responseCode}, {response?.error ?? request.result.ToString()}");
                    notice.text = GameLocalization.Text(response?.error switch
                    {
                        "new-home-station-required" => "dlw.hangar.workshop.station_required",
                        "hangar-repair-required" => "dlw.hangar.repair.closed",
                        "cargo-revision-conflict" => "dlw.slums.beacon.scrap.changed",
                        "assembly-construction-required" or "assembly-construction-scrap-required" => "dlw.hangar.workshop.construction.description",
                        "salvage-construction-required" or "salvage-construction-scrap-required" => "dlw.hangar.workshop.construction.salvage_description",
                        "salvage-equipment-required" => "dlw.hangar.workshop.construction.equipment_required",
                        "processing-profession-required" => "dlw.hangar.workshop.construction.processing_required",
                        "workshop-materials-required" => "dlw.hangar.workshop.materials_required",
                        "personal-hangar-cargo-full" => "dlw.hangar.cargo.storage_full",
                        _ => "dlw.sector.unavailable"
                    });
                    CompactWorkButton(body, "RefreshWorkshop", GameLocalization.Text("dlw.slums.quest.retry"),
                        () => StartCoroutine(RequestWorkshop(service, section)), .5f, .35f, .40f);
                    yield break;
                }
                notice.text = operation == "status" ? "" : GameLocalization.Text("dlw.hangar.workshop.complete");
                if (section is "assembly" or "salvage")
                {
                    bool assembly = section == "assembly";
                    var construction = assembly ? workshopStatus.assemblyConstruction : workshopStatus.salvageConstruction;
                    if (construction == null)
                    {
                        notice.text = GameLocalization.Text("dlw.sector.unavailable");
                        if (!assembly) ShowSalvageSetup(null);
                        yield break;
                    }
                    if (!assembly && !construction.ready && construction.remainingSeconds <= 0)
                    {
                        ShowSalvageSetup(construction);
                        yield break;
                    }
                    if (!construction.ready)
                    {
                        ShowConstruction(construction);
                        if (construction.remainingSeconds > 0)
                        {
                            double deadline = Time.realtimeSinceStartupAsDouble + construction.remainingSeconds;
                            while (service != null && service.gameObject.activeInHierarchy && body.gameObject.activeInHierarchy &&
                                   character == DLWOnlineCharacterRosterService.ActiveCharacterId && token == ProfileService.GetCurrentSessionToken())
                            {
                                int remaining = Mathf.CeilToInt((float)(deadline - Time.realtimeSinceStartupAsDouble));
                                if (remaining <= 0)
                                {
                                    StartCoroutine(RequestWorkshop(service, section));
                                    break;
                                }
                                UpdateConstructionTimer(remaining);
                                yield return new WaitForSecondsRealtime(0.25f);
                            }
                        }
                        yield break;
                    }
                    if (!assembly && !construction.equipmentReady)
                    {
                        ShowSalvageSetup(construction);
                        yield break;
                    }

                }
                if (section == "assembly")
                {
                    var bays = workshopStatus.physicalSlots ?? Array.Empty<PersonalHangarBay>();
                    for (int i = 0; i < bays.Length; i++)
                    {
                        var bay = bays[i];
                        if (bay?.recipe == null || bay.shipSize is not ("small" or "medium")) continue;
                        string reason = !bay.ready ? "dlw.hangar.workshop.repair_bay" :
                            !string.IsNullOrEmpty(bay.shipInstanceId) ? "dlw.hangar.workshop.bay_occupied" :
                            !bay.blueprintOwned ? "dlw.hangar.workshop.blueprint_required" :
                            workshopStatus.playerHangar?.freeSlots == 0 ? "dlw.hangar.workshop.hangar_full" : null;
                        ShowRecipe(bay.recipe, "assemble_" + bay.shipSize,
                            GameLocalization.Text("dlw.hangar.ship." + bay.shipSize), bay.slotIndex, true, reason);
                    }
                }
                else
                {
                    string action = section == "salvage" ? "sort_scrap" : "craft_energy_cell";
                    var recipe = Array.Find(workshopStatus.craftRecipes ?? Array.Empty<WorkshopRecipe>(), item => item?.action == action);
                    string reason = section == "salvage" && !workshopStatus.salvageConstruction.processingUnlocked
                        ? "dlw.hangar.workshop.construction.processing_required" : null;
                    if (recipe != null) ShowRecipe(recipe, action, GameLocalization.Text("dlw.hangar.workshop." + action), 0, false, reason);
                }

                void ShowSalvageSetup(AssemblyConstruction construction)
                {
                    const string key = "dlw.hangar.workshop.construction.";
                    var items = construction?.equipment ?? Array.Empty<SalvageEquipment>();
                    bool statusAvailable = construction != null && construction.requiredScrap > 0;
                    int index = 0;
                    foreach (string itemId in new[] { "blind-beacon-magnetic-separator",
                        "blind-beacon-dismantling-manipulator", "blind-beacon-diagnostic-bench" })
                    {
                        var item = Array.Find(items, entry => entry?.itemId == itemId);
                        string titleKey = DLWPersonalItemPresentation.QuestLocalizationKey(itemId);
                        float left = .035f + index++ * .315f;
                        var image = DLWMarketUi.CreateImage(body, itemId, Color.white);
                        DLWPhoneHudStyle.GlassPanel(image, 16f);
                        var row = image.rectTransform;
                        DLWMarketUi.SetAnchors(row, new Vector2(left,.46f), new Vector2(left + .30f,.99f));
                        var itemIcon = DLWMarketUi.CreateImage(row, "Device", Color.white);
                        itemIcon.sprite = DLWPersonalItemPresentation.ResolveSprite(itemId, null);
                        itemIcon.preserveAspect = true;
                        itemIcon.raycastTarget = false;
                        DLWMarketUi.SetAnchors(itemIcon.rectTransform, new Vector2(.20f,.49f), new Vector2(.80f,.96f));
                        var title = DLWObjectWindowUi.Label(row, "Name", GameLocalization.Text(titleKey + ".title"), 30f,
                            new Vector2(.04f,.28f), new Vector2(.96f,.49f));
                        title.alignment = TextAlignmentOptions.Center;
                        title.textWrappingMode = TextWrappingModes.Normal;
                        string caption = item == null ? null : key +
                            (item.installed ? "installed" : !item.owned ? "buy_at_kerem" :
                            "install");
                        string command = "install_salvage_" + itemId.Substring("blind-beacon-".Length).Replace('-', '_');
                        var install = DLWObjectWindowUi.Button(row, "Install",
                            caption == null ? "—" : GameLocalization.Text(caption),
                            () => StartCoroutine(RequestWorkshop(service, section, command, response?.shipCargo?.revision ?? 0)),
                            new Vector2(.07f,.06f), new Vector2(.93f,.26f));
                        DLWPhoneHudStyle.StationButton(install);
                        install.interactable = statusAvailable && item is { owned: true, installed: false };
                    }

                    if (construction?.ready == true)
                    {
                        notice.text = GameLocalization.Text(key + "equipment_required");
                        return;
                    }
                    var scrapCard = DLWMarketUi.CreateImage(body, "ScrapContribution", Color.white);
                    DLWPhoneHudStyle.GlassPanel(scrapCard, 16f);
                    var card = scrapCard.rectTransform;
                    DLWMarketUi.SetAnchors(card, new Vector2(.035f,.15f), new Vector2(.965f,.415f));
                    var scrapArt = DLWMarketUi.CreateImage(card, "ScrapIcon", Color.white);
                    scrapArt.sprite = DLWSalvageInventoryHud.ResolveResourceIcon("metal_scrap");
                    scrapArt.preserveAspect = true;
                    scrapArt.raycastTarget = false;
                    DLWMarketUi.SetAnchors(scrapArt.rectTransform, new Vector2(.02f,.16f), new Vector2(.17f,.84f));
                    int shipScrap = 0;
                    var shipCargo = response?.shipCargo;
                    int slots = Mathf.Min(shipCargo?.resourceIds?.Length ?? 0, shipCargo?.amounts?.Length ?? 0);
                    for (int slot = 0; slot < slots; slot++)
                        if (shipCargo.resourceIds[slot] == "metal_scrap")
                            shipScrap += Mathf.Max(0, shipCargo.amounts[slot]);
                    string balance = statusAvailable
                        ? GameLocalization.Format(key + "salvage_scrap_balance", construction.depositedScrap, construction.requiredScrap, construction.availableScrap, shipScrap)
                        : GameLocalization.Text(key + "salvage_scrap_requirement");
                    var amount = DLWObjectWindowUi.Label(card, "ScrapBalance", balance, 31f,
                        new Vector2(.19f,.40f), new Vector2(.66f,.85f));
                    amount.alignment = TextAlignmentOptions.MidlineLeft;
                    var track = DLWMarketUi.CreateImage(card, "ScrapProgressTrack", new Color(.12f,.21f,.28f));
                    DLWMarketUi.SetAnchors(track.rectTransform, new Vector2(.19f,.22f), new Vector2(.65f,.31f));
                    if (!statusAvailable)
                    {
                        var retry = DLWObjectWindowUi.Button(card, "RefreshWorkshop", GameLocalization.Text("dlw.slums.quest.retry"),
                            () => StartCoroutine(RequestWorkshop(service, section)),
                            new Vector2(.67f,.22f), new Vector2(.98f,.78f));
                        DLWPhoneHudStyle.StationButton(retry);
                        return;
                    }
                    notice.text = GameLocalization.Text(key + "salvage_description");
                    if (construction.depositedScrap > 0)
                    {
                        float progress = Mathf.Clamp01((float)construction.depositedScrap / Mathf.Max(1, construction.requiredScrap));
                        var fill = DLWMarketUi.CreateImage(track.rectTransform, "Progress", new Color(.35f,.82f,.92f));
                        DLWMarketUi.SetAnchors(fill.rectTransform, Vector2.zero, new Vector2(progress, 1f));
                    }
                    int remaining = Mathf.Max(0, construction.requiredScrap - construction.depositedScrap);
                    int deposit = Mathf.Min(remaining, construction.availableScrap + shipScrap);
                    string action = remaining == 0 ? "build_salvage" : shipScrap > 0 ? "deposit_salvage_scrap_from_cargo" : "deposit_salvage_scrap";
                    string actionText = remaining == 0 ? GameLocalization.Text(key + "salvage_start") :
                        GameLocalization.Format(key + "deposit", deposit);
                    var prepare = DLWObjectWindowUi.Button(card, "PrepareSalvage", actionText,
                        () => StartCoroutine(RequestWorkshop(service, section, action, response?.shipCargo?.revision ?? 0)),
                        new Vector2(.67f,.22f), new Vector2(.98f,.78f));
                    DLWPhoneHudStyle.StationButton(prepare);
                    prepare.interactable = remaining == 0 || deposit > 0;
                }

                void UpdateConstructionTimer(int remaining)
                {
                    float progress = Mathf.Clamp01(1f - (float)remaining / constructionDuration);
                    if (constructionCountdown != null)
                        constructionCountdown.text = $"{remaining / 60:00}:{remaining % 60:00}  ·  {Mathf.FloorToInt(progress * 100f)}%";
                    if (constructionTimeFill != null)
                        DLWMarketUi.SetAnchors(constructionTimeFill, Vector2.zero, new Vector2(progress, 1f));
                }

                void ShowConstruction(AssemblyConstruction construction)
                {
                    const string key = "dlw.hangar.workshop.construction.";
                    bool assembly = section == "assembly";
                    bool building = construction.remainingSeconds > 0;
                    var surface = DLWMarketUi.CreateImage(body, "AssemblyConstruction", Color.white);
                    DLWPhoneHudStyle.GlassPanel(surface, 26f);
                    var card = surface.rectTransform;
                    DLWMarketUi.SetAnchors(card, new Vector2(.04f,.02f), new Vector2(.96f,.98f));
                    var icon = DLWPhoneHudStyle.Icon(card, assembly ? "repair-station" : "wrench",
                        new Color(1f,.76f,.52f), 110f, 0f);
                    DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.055f,.70f), new Vector2(.20f,.94f));
                    icon.preserveAspect = true;
                    icon.raycastTarget = false;
                    var title = Label("Title", GameLocalization.Text(key + (assembly ? "title" : "salvage_title")),
                        43f, new Vector2(.24f,.79f), new Vector2(.95f,.96f));
                    title.fontStyle = FontStyles.Bold;
                    title.color = new Color(1f,.78f,.46f);
                    Label("Description", GameLocalization.Text(key + (assembly ? "description" : "salvage_build_description")),
                        28f, new Vector2(.24f,.64f), new Vector2(.95f,.79f));

                    Metric("Deposited", "deposited", construction.depositedScrap + " / " + construction.requiredScrap,
                        .055f, .49f, new Color(1f,.79f,.42f));
                    Metric("Warehouse", "warehouse", construction.availableScrap.ToString(),
                        .51f, .945f, new Color(.89f,.84f,.75f));

                    var phase = Label("Phase", GameLocalization.Text(key + (building ? "building" : "materials")),
                        27f, new Vector2(.075f,.25f), new Vector2(.55f,.36f));
                    phase.fontStyle = FontStyles.Bold;
                    var progressLabel = Label("ProgressValue", "", 30f,
                        new Vector2(.55f,.25f), new Vector2(.925f,.36f));
                    progressLabel.alignment = TextAlignmentOptions.Right;
                    progressLabel.color = building ? new Color(.49f,.91f,.66f) : new Color(1f,.79f,.42f);
                    var track = DLWMarketUi.CreateImage(card, "ProgressTrack", new Color(.12f,.09f,.075f,1f));
                    DLWMarketUi.SetAnchors(track.rectTransform, new Vector2(.075f,.20f), new Vector2(.925f,.23f));
                    var fill = DLWMarketUi.CreateImage(track.rectTransform, "Progress", building
                        ? new Color(.42f,.82f,.54f) : new Color(.90f,.63f,.34f));
                    if (building)
                    {
                        constructionCountdown = progressLabel;
                        constructionTimeFill = fill.rectTransform;
                        constructionDuration = Mathf.Max(construction.buildSeconds, construction.remainingSeconds, 1);
                        UpdateConstructionTimer(construction.remainingSeconds);
                    }
                    else
                    {
                        float progress = Mathf.Clamp01((float)construction.depositedScrap / Mathf.Max(1, construction.requiredScrap));
                        DLWMarketUi.SetAnchors(fill.rectTransform, Vector2.zero, new Vector2(progress, 1f));
                        progressLabel.text = Mathf.FloorToInt(progress * 100f) + "%";
                    }
                    notice.text = "";
                    if (building) return;
                    int needed = Mathf.Max(0, construction.requiredScrap - construction.depositedScrap);
                    int deposit = Mathf.Min(needed, construction.availableScrap);
                    string caption = needed > 0 ? GameLocalization.Format(key + "deposit", deposit) :
                        GameLocalization.Format(key + "build", (construction.buildSeconds + 59) / 60);
                    string action = needed == 0 ? "build_assembly" : "deposit_assembly_scrap";
                    var button = DLWObjectWindowUi.Button(card, "ConstructionAction", caption,
                        () => StartCoroutine(RequestWorkshop(service, section, action, response?.shipCargo?.revision ?? 0)),
                        new Vector2(.20f,.035f), new Vector2(.80f,.16f));
                    DLWPhoneHudStyle.StationButton(button);
                    button.interactable = needed == 0 || deposit > 0;

                    TMP_Text Label(string name, string text, float size, Vector2 min, Vector2 max)
                    {
                        var label = DLWObjectWindowUi.Label(card, name, text, size, min, max);
                        label.alignment = TextAlignmentOptions.MidlineLeft;
                        label.textWrappingMode = TextWrappingModes.Normal;
                        label.raycastTarget = false;
                        return label;
                    }
                    void Metric(string name, string captionKey, string value, float left, float right, Color color)
                    {
                        var metric = DLWMarketUi.CreateImage(card, name + "Card", Color.white);
                        DLWMarketUi.SetAnchors(metric.rectTransform, new Vector2(left,.40f), new Vector2(right,.61f));
                        DLWPhoneHudStyle.GlassPanel(metric, 18f);
                        var caption = DLWObjectWindowUi.Label(metric.rectTransform, "Caption", GameLocalization.Text(key + captionKey),
                            25f, new Vector2(.06f,.56f), new Vector2(.94f,.94f));
                        caption.alignment = TextAlignmentOptions.Left;
                        var amount = DLWObjectWindowUi.Label(metric.rectTransform, "Value", value, 43f,
                            new Vector2(.06f,.05f), new Vector2(.94f,.59f));
                        amount.fontStyle = FontStyles.Bold;
                        amount.alignment = TextAlignmentOptions.Left;
                        amount.color = color;
                    }
                }

                void ShowRecipe(WorkshopRecipe recipe, string action, string title, int column, bool halfWidth, string unavailableKey)
                {
                    var surface = DLWMarketUi.CreateImage(body, action, Color.white);
                    DLWPhoneHudStyle.GlassPanel(surface, 22f);
                    var rect = surface.rectTransform;
                    float left = halfWidth ? column * .52f : .18f;
                    float width = halfWidth ? .48f : .64f;
                    DLWMarketUi.SetAnchors(rect, new Vector2(left,.16f), new Vector2(left + width,.98f));
                    DLWObjectWindowUi.Label(rect, "RecipeTitle", title, 35f,
                        new Vector2(.04f,.82f), new Vector2(.96f,.98f)).alignment = TextAlignmentOptions.Center;
                    var inputs = new System.Text.StringBuilder();
                    bool sufficient = true;
                    var stock = workshopStatus.cargo?.resources ?? Array.Empty<WorkshopResource>();
                    foreach (var ingredient in recipe.ingredients ?? Array.Empty<WorkshopResource>())
                    {
                        int available = Array.Find(stock, item => item?.resourceId == ingredient.resourceId)?.amount ?? 0;
                        sufficient &= available >= ingredient.amount;
                        inputs.AppendLine(DLWSalvageInventoryState.GetResourceDisplayName(ingredient.resourceId) +
                            $" · {available} / {ingredient.amount}");
                    }
                    if (recipe.output != null)
                        inputs.Append("→ ").Append(DLWSalvageInventoryState.GetResourceDisplayName(recipe.output.resourceId)).Append($" ×{recipe.output.amount}");
                    float materialLeft = .07f;
                    if (section == "assembly" && DLWPlayerShipCatalog.Find(recipe.definitionId) is { } ship)
                    {
                        var art = DLWMarketUi.CreateImage(rect, "ShipPreview", Color.white);
                        art.sprite = LoadBlindBeaconCatalogSprite(ship.SpriteResourcePath);
                        art.preserveAspect = true;
                        art.raycastTarget = false;
                        DLWMarketUi.SetAnchors(art.rectTransform, new Vector2(.03f,.28f), new Vector2(.34f,.79f));
                        materialLeft = .37f;
                    }
                    var materials = DLWObjectWindowUi.Label(rect, "Materials", inputs.ToString(), 27f,
                        new Vector2(materialLeft,.25f), new Vector2(.96f,.82f));
                    materials.alignment = TextAlignmentOptions.MidlineLeft;
                    materials.textWrappingMode = TextWrappingModes.Normal;
                    string caption = unavailableKey != null ? GameLocalization.Text(unavailableKey) :
                        GameLocalization.Text(section == "assembly" ? "dlw.hangar.workshop.assemble" : "dlw.hangar.workshop." + action);
                    var start = DLWObjectWindowUi.Button(rect, "Start", caption,
                        () => StartCoroutine(RequestWorkshop(service, section, action, response?.shipCargo?.revision ?? 0)),
                        new Vector2(.08f,.06f), new Vector2(.92f,.23f));
                    DLWPhoneHudStyle.StationButton(start);
                    start.interactable = sufficient && unavailableKey == null && workshopStatus.hangarReady;
                }
            }

            void ShowHangarBays(NewHomeResponse response)
            {
                ReplaceContent();
                DLWMarketUi.SetAnchors(content, new Vector2(.05f,.07f), new Vector2(.95f,.86f));
                int availableScrap = 0;
                var storage = response.hangarCargo;
                int cargoCount = Math.Min(storage?.resourceIds?.Length ?? 0, storage?.amounts?.Length ?? 0);
                for (int slot = 0; slot < cargoCount; slot++)
                    if (storage.resourceIds[slot] == DLWSalvageInventoryState.MetalScrapResourceId)
                        availableScrap += storage.amounts[slot];

                var shipCargo = response.shipCargo;
                int shipScrap = 0;
                for (int j = 0; j < Math.Min(shipCargo?.resourceIds?.Length ?? 0, shipCargo?.amounts?.Length ?? 0); j++)
                    if (shipCargo.resourceIds[j] == DLWSalvageInventoryState.MetalScrapResourceId)
                        shipScrap += Mathf.Max(0, shipCargo.amounts[j]);

                var leftBay = Array.Find(response.hangarSlots ?? Array.Empty<PersonalHangarBay>(), item => item?.slotIndex == 0);
                var rightBay = Array.Find(response.hangarSlots ?? Array.Empty<PersonalHangarBay>(), item => item?.slotIndex == 1);
                RectTransform hangarArt = DLWHangarBaysArt.Build(content, leftBay?.ready == true, rightBay?.ready == true);
                if (hangarArt != null)
                {
                    DLWMarketUi.SetAnchors(content, Vector2.zero, Vector2.one);
                    if (status != null) status.transform.SetAsLastSibling();
                    foreach (string header in new[] { "Title", "BackBounds", "CloseBounds", "MinimizeBounds" })
                        panel.Find(header)?.SetAsLastSibling();
                    AddBayInteraction(0, leftBay);
                    AddBayInteraction(1, rightBay);
                    if (leftBay != null && !leftBay.ready && leftBay.remainingSeconds > 0)
                        StartCoroutine(BayArtCountdown(hangarArt, leftBay));
                    if (rightBay != null && !rightBay.ready && rightBay.remainingSeconds > 0)
                        StartCoroutine(BayArtCountdown(hangarArt, rightBay));
                    return;
                }

                void AddBayInteraction(int index, PersonalHangarBay bay)
                {
                    string size = index == 0 ? "small" : "medium";
                    DLWHangarBaysArt.Interaction(hangarArt, index,
                        GameLocalization.Text("dlw.hangar.bay.platform_" + size), () => ShowBayDetails(index, bay));
                }

                for (int i = 0; i < 2; i++)
                {
                    int index = i;
                    var bay = Array.Find(response.hangarSlots ?? Array.Empty<PersonalHangarBay>(), item => item?.slotIndex == index);
                    var card = CreateStorageCard("HangarBay", i);
                    float cardLeft = i * .52f;
                    DLWMarketUi.SetAnchors(card, new Vector2(cardLeft,.035f), new Vector2(cardLeft + .48f,.86f));
                    string size = index == 0 ? "small" : "medium";
                    string title = GameLocalization.Text("dlw.hangar.bay.platform_" + size);
                    var heading = DLWObjectWindowUi.Label(content, "BayTitle_" + i, title, 38f,
                        new Vector2(cardLeft + .01f,.875f), new Vector2(cardLeft + .47f,.99f));
                    heading.alignment = TextAlignmentOptions.Center;
                    heading.fontStyle = FontStyles.Bold;
                    heading.color = new Color(1f,.78f,.48f);
                    var icon = DLWPhoneHudStyle.Icon(card, "hangar-" + size + (bay?.ready == true ? "" : "-locked"),
                        Color.white, 80f, 0f);
                    icon.rectTransform.pivot = new Vector2(.5f,.5f);
                    DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.06f,.33f), new Vector2(.94f,.97f));
                    icon.preserveAspect = true;
                    icon.raycastTarget = false;
                    var definition = DLWPlayerShipCatalog.Find(bay?.shipDefinitionId);
                    if (definition != null && bay?.ready == true)
                    {
                        icon.sprite = LoadBlindBeaconCatalogSprite(definition.SpriteResourcePath);
                        icon.color = Color.white;
                        DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.06f,.33f), new Vector2(.94f,.97f));
                    }
                    if (bay?.ready != true)
                    {
                        var lockIcon = DLWPhoneHudStyle.Icon(card, "hangar-padlock", Color.white, 100f, 0f, "BayLocked");
                        lockIcon.rectTransform.pivot = new Vector2(.5f,.5f);
                        DLWMarketUi.SetAnchors(lockIcon.rectTransform, new Vector2(.36f,.47f), new Vector2(.64f,.69f));
                        lockIcon.raycastTarget = false;
                    }
                    bool building = bay != null && !bay.ready && bay.remainingSeconds > 0;
                    string state = definition?.DisplayName ?? (bay == null ? GameLocalization.Format("dlw.hangar.bay.build_requirement", "—", index == 0 ? 200 : 500, index == 0 ? 5 : 15) : building
                        ? GameLocalization.Text("dlw.hangar.bay.building") : bay.ready
                        ? GameLocalization.Text("dlw.hangar.bay.empty")
                        : GameLocalization.Format("dlw.hangar.bay.build_requirement", bay.depositedScrap,
                            bay.repairCostScrap, Mathf.CeilToInt(bay.buildSeconds / 60f)));
                    var stateLabel = DLWObjectWindowUi.Label(card, "BayState", state, 30f,
                        new Vector2(.05f,.18f), new Vector2(.95f,.31f));
                    stateLabel.alignment = TextAlignmentOptions.Center;
                    stateLabel.color = bay?.ready == true ? new Color(.47f,.89f,.59f) : new Color(.89f,.83f,.73f);
                    if (definition != null && bay?.ready == true && !string.IsNullOrEmpty(bay.shipInstanceId))
                    {
                        bool activeShip = DLWPlayerShipHangarService.ActiveShip?.instanceId == bay.shipInstanceId;
                        int shipSlot = -1;
                        for (int j = 0; j < DLWPlayerShipHangarService.SlotCount; j++)
                            if (DLWPlayerShipHangarService.GetSlot(j)?.instanceId == bay.shipInstanceId) { shipSlot = j; break; }
                        var move = DLWObjectWindowUi.Button(card, "UseShip", GameLocalization.Text(activeShip
                            ? "dlw.hangar.bay.park" : "dlw.hangar.bay.board"),
                            () => UseShip(shipSlot, activeShip), new Vector2(.18f,.025f), new Vector2(.82f,.135f));
                        DLWPhoneHudStyle.StationButton(move);
                        move.interactable = shipSlot >= 0 && (activeShip || capsule.IsUsingCapsule);
                    }
                    if (building)
                    {
                        var timer = DLWObjectWindowUi.Label(card, "ConstructionTimer", "", 29f,
                            new Vector2(.07f,.025f), new Vector2(.93f,.13f));
                        timer.alignment = TextAlignmentOptions.Center;
                        timer.color = new Color(1f,.78f,.48f);
                        var track = DLWMarketUi.CreateImage(card, "ConstructionTrack", new Color(.13f,.09f,.07f));
                        DLWMarketUi.SetAnchors(track.rectTransform, new Vector2(.10f,.135f), new Vector2(.90f,.15f));
                        var fill = DLWMarketUi.CreateImage(track.rectTransform, "ConstructionProgress", new Color(.87f,.60f,.35f));
                        StartCoroutine(BayCountdown(card, timer, fill.rectTransform, bay));
                        continue;
                    }
                    if (bay?.ready == true) continue;
                    bool funded = bay != null && bay.remainingScrap <= 0;
                    if (funded) stateLabel.text = GameLocalization.Text("dlw.hangar.bay.materials_ready");
                    string caption = funded ? GameLocalization.Format("dlw.hangar.bay.start_build", Mathf.CeilToInt(bay.buildSeconds / 60f)) :
                        GameLocalization.Text("dlw.hangar.bay.topup");
                    Button repair = DLWObjectWindowUi.Button(card, "RepairBay", caption,
                        () =>
                        {
                            if (busy || bay == null) return;
                            if (funded) StartCoroutine(Request("hangar_slot_build", slotIndex: index));
                            else OpenScrapSource(index, bay);
                        }, new Vector2(.18f,.025f), new Vector2(.82f,.15f));
                    DLWPhoneHudStyle.StationButton(repair);
                    repair.interactable = bay != null;
                }

                void ShowBayDetails(int index, PersonalHangarBay bay)
                {
                    if (panel == null || busy || panel.Find("HangarBayDetails") != null) return;
                    string size = index == 0 ? "small" : "medium";
                    string title = GameLocalization.Text("dlw.hangar.bay.platform_" + size);
                    RectTransform details = null;
                    details = StationSection(panel, "HangarBayDetails", title, () =>
                    {
                        details.gameObject.SetActive(false);
                        Destroy(details.gameObject);
                    });
                    var card = DLWMarketUi.CreateImage(details, "HangarBayDetailsCard", Color.white).rectTransform;
                    DLWMarketUi.SetAnchors(card, new Vector2(.18f,.14f), new Vector2(.82f,.82f));
                    DLWPhoneHudStyle.GlassPanel(card.GetComponent<Image>(), 30f);
                    var definition = DLWPlayerShipCatalog.Find(bay?.shipDefinitionId);
                    var icon = DLWPhoneHudStyle.Icon(card, "hangar-" + size + (bay?.ready == true ? "" : "-locked"), Color.white, 80f, 0f);
                    DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.06f,.34f), new Vector2(.94f,.94f));
                    icon.preserveAspect = true;
                    icon.raycastTarget = false;
                    if (definition != null && bay?.ready == true)
                    {
                        icon.sprite = LoadBlindBeaconCatalogSprite(definition.SpriteResourcePath);
                        icon.color = Color.white;
                    }
                    if (bay?.ready != true)
                    {
                        var lockIcon = DLWPhoneHudStyle.Icon(card, "hangar-padlock", Color.white, 100f, 0f, "BayLocked");
                        DLWMarketUi.SetAnchors(lockIcon.rectTransform, new Vector2(.36f,.49f), new Vector2(.64f,.71f));
                        lockIcon.raycastTarget = false;
                    }
                    bool building = bay != null && !bay.ready && bay.remainingSeconds > 0;
                    string state = definition?.DisplayName ?? (bay == null
                        ? GameLocalization.Format("dlw.hangar.bay.build_requirement", "—", index == 0 ? 200 : 500, index == 0 ? 5 : 15)
                        : building ? GameLocalization.Text("dlw.hangar.bay.building")
                        : bay.ready ? GameLocalization.Text("dlw.hangar.bay.empty")
                        : GameLocalization.Format("dlw.hangar.bay.build_requirement", bay.depositedScrap,
                            bay.repairCostScrap, Mathf.CeilToInt(bay.buildSeconds / 60f)));
                    var stateLabel = DLWObjectWindowUi.Label(card, "BayState", state, 30f,
                        new Vector2(.05f,.19f), new Vector2(.95f,.32f));
                    stateLabel.alignment = TextAlignmentOptions.Center;
                    stateLabel.color = bay?.ready == true ? new Color(.47f,.89f,.59f) : new Color(.89f,.83f,.73f);
                    void CloseDetails()
                    {
                        if (details == null) return;
                        details.gameObject.SetActive(false);
                        Destroy(details.gameObject);
                    }
                    if (definition != null && bay?.ready == true && !string.IsNullOrEmpty(bay.shipInstanceId))
                    {
                        bool activeShip = DLWPlayerShipHangarService.ActiveShip?.instanceId == bay.shipInstanceId;
                        int shipSlot = -1;
                        for (int j = 0; j < DLWPlayerShipHangarService.SlotCount; j++)
                            if (DLWPlayerShipHangarService.GetSlot(j)?.instanceId == bay.shipInstanceId) { shipSlot = j; break; }
                        var move = DLWObjectWindowUi.Button(card, "UseShip", GameLocalization.Text(activeShip
                            ? "dlw.hangar.bay.park" : "dlw.hangar.bay.board"), () => { CloseDetails(); UseShip(shipSlot, activeShip); },
                            new Vector2(.18f,.035f), new Vector2(.82f,.15f));
                        DLWPhoneHudStyle.StationButton(move);
                        move.interactable = shipSlot >= 0 && (activeShip || capsule.IsUsingCapsule);
                    }
                    if (building)
                    {
                        var timer = DLWObjectWindowUi.Label(card, "ConstructionTimer", "", 29f,
                            new Vector2(.07f,.035f), new Vector2(.93f,.14f));
                        timer.alignment = TextAlignmentOptions.Center;
                        timer.color = new Color(1f,.78f,.48f);
                        var track = DLWMarketUi.CreateImage(card, "ConstructionTrack", new Color(.13f,.09f,.07f));
                        DLWMarketUi.SetAnchors(track.rectTransform, new Vector2(.10f,.15f), new Vector2(.90f,.165f));
                        var fill = DLWMarketUi.CreateImage(track.rectTransform, "ConstructionProgress", new Color(.87f,.60f,.35f));
                        StartCoroutine(BayCountdown(card, timer, fill.rectTransform, bay, refreshWhenComplete: false));
                        return;
                    }
                    if (bay?.ready == true) return;
                    bool funded = bay != null && bay.remainingScrap <= 0;
                    if (funded) stateLabel.text = GameLocalization.Text("dlw.hangar.bay.materials_ready");
                    string caption = funded ? GameLocalization.Format("dlw.hangar.bay.start_build", Mathf.CeilToInt(bay.buildSeconds / 60f))
                        : GameLocalization.Text("dlw.hangar.bay.topup");
                    var repair = DLWObjectWindowUi.Button(card, "RepairBay", caption, () =>
                    {
                        if (busy || bay == null) return;
                        CloseDetails();
                        if (funded) StartCoroutine(Request("hangar_slot_build", slotIndex: index));
                        else OpenScrapSource(index, bay);
                    }, new Vector2(.18f,.035f), new Vector2(.82f,.15f));
                    DLWPhoneHudStyle.StationButton(repair);
                    repair.interactable = bay != null;
                }

                void OpenScrapSource(int index, PersonalHangarBay bay)
                {
                    if (panel == null || busy || panel.Find("BayScrapSource") != null) return;
                    RectTransform sourcePage = null;
                    sourcePage = StationSection(panel, "BayScrapSource",
                        GameLocalization.Text("dlw.hangar.bay.choose_source"), () =>
                        {
                            sourcePage.gameObject.SetActive(false);
                            Destroy(sourcePage.gameObject);
                        });
                    DLWObjectWindowUi.Label(sourcePage, "Needed",
                        GameLocalization.Format("dlw.hangar.bay.needed_scrap", bay.remainingScrap), 34f,
                        new Vector2(.12f,.76f), new Vector2(.88f,.86f)).alignment = TextAlignmentOptions.Center;
                    AddSource(false, "warehouse", availableScrap, storage != null, .46f, .69f);
                    AddSource(true, "ship-hold", shipScrap, shipCargo != null && response.activeShipDocked, .17f, .40f);

                    void AddSource(bool fromShip, string icon, int available, bool accessible, float bottom, float top)
                    {
                        int amount = Mathf.Min(Mathf.Max(0, available), bay.remainingScrap);
                        string title = GameLocalization.Text(fromShip ? "dlw.hangar.bay.source_ship" : "dlw.hangar.bay.source_station");
                        string details = GameLocalization.Format("dlw.hangar.bay.source_amount", available, amount);
                        if (fromShip && !response.activeShipDocked)
                            details = GameLocalization.Text("dlw.hangar.bay.source_dock");
                        Button source = DLWObjectWindowUi.StationMenuCard(sourcePage, fromShip ? "ShipScrap" : "StationScrap",
                            title, details, icon, () =>
                            {
                                if (busy || amount <= 0 || !accessible) return;
                                sourcePage.gameObject.SetActive(false);
                                Destroy(sourcePage.gameObject);
                                StartCoroutine(Request("hangar_slot_repair_deposit", fromShip ? "ship_to_slot" : "warehouse_to_slot",
                                    slotIndex: index, amount: amount, cargoRevision: shipCargo?.revision ?? 0,
                                    hangarRevision: storage?.revision ?? 0));
                            }, bottom, top);
                        source.interactable = accessible && amount > 0;
                    }
                }

                IEnumerator BayArtCountdown(RectTransform artRoot, PersonalHangarBay bay)
                {
                    string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                    string session = ProfileService.GetCurrentSessionToken();
                    double deadline = Time.realtimeSinceStartupAsDouble + bay.remainingSeconds;
                    while (artRoot != null && panel != null && character == DLWOnlineCharacterRosterService.ActiveCharacterId &&
                        session == ProfileService.GetCurrentSessionToken())
                    {
                        if (Time.realtimeSinceStartupAsDouble >= deadline && !busy && panel.gameObject.activeInHierarchy && tab >= 0 && tab < sections.Length && sections[tab] == "hangar")
                        {
                            var details = panel.Find("HangarBayDetails");
                            if (details != null) Destroy(details.gameObject);
                            // Only the next server receipt may select an open dock variant.
                            yield return Request("home_storage");
                            yield break;
                        }
                        yield return new WaitForSecondsRealtime(.25f);
                    }
                }

                IEnumerator BayCountdown(RectTransform card, TMP_Text timer, RectTransform fill, PersonalHangarBay bay,
                    bool refreshWhenComplete = true)
                {
                    string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                    string session = ProfileService.GetCurrentSessionToken();
                    double deadline = Time.realtimeSinceStartupAsDouble + bay.remainingSeconds;
                    int duration = Mathf.Max(1, bay.buildSeconds, bay.remainingSeconds);
                    while (card != null && panel != null && character == DLWOnlineCharacterRosterService.ActiveCharacterId &&
                        session == ProfileService.GetCurrentSessionToken())
                    {
                        int remaining = Mathf.Max(0, Mathf.CeilToInt((float)(deadline - Time.realtimeSinceStartupAsDouble)));
                        timer.text = GameLocalization.Format("dlw.hangar.bay.build_timer", $"{remaining / 60:00}:{remaining % 60:00}");
                        DLWMarketUi.SetAnchors(fill, Vector2.zero, new Vector2(Mathf.Clamp01(1f - (float)remaining / duration), 1f));
                        if (remaining == 0 && refreshWhenComplete && !busy && panel.gameObject.activeInHierarchy && tab >= 0 && tab < sections.Length && sections[tab] == "hangar")
                        {
                            // Only a fresh server response can unlock a finished bay.
                            yield return Request("home_storage");
                            yield break;
                        }
                        yield return new WaitForSecondsRealtime(.25f);
                    }
                }

                void UseShip(int shipSlot, bool park)
                {
                    if (busy || shipSlot < 0) return;
                    busy = true;
                    if (!DLWOnlineWorldRuntime.TryUsePersonalHangarShip(shipSlot, park, (success, _, error) =>
                    {
                        busy = false;
                        if (panel == null) return;
                        if (success && !park) LeaveDialogue();
                        else if (success) StartCoroutine(Request("home_storage"));
                        else status.text = error == "personal-hangar-slot-not-ready" ? GameLocalization.Text("dlw.hangar.bay.not_built") :
                            string.IsNullOrWhiteSpace(error) ? GameLocalization.Text("dlw.slums.quest.retry") : error;
                    })) busy = false;
                }
            }

            RectTransform CreateStorageCard(string name, int side)
            {
                var surface = DLWMarketUi.CreateImage(content, name, Color.white);
                var rect = surface.rectTransform;
                DLWMarketUi.SetAnchors(rect, new Vector2(side * .52f, 0f), new Vector2(side * .52f + .48f, 1f));
                DLWPhoneHudStyle.GlassPanel(surface, 30f);
                return rect;
            }

            void ActivityCard(int column, string activity, string iconKey, int seconds, int gain, int sol, int water, bool verified = true)
            {
                var surface = new GameObject(activity + "Card", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                RectTransform card = surface.rectTransform;
                card.SetParent(content, false);
                float x = column * .34f;
                DLWMarketUi.SetAnchors(card, new Vector2(x,.02f), new Vector2(x+.32f,.98f));
                DLWPhoneHudStyle.GlassPanel(surface, 24f);
                Image icon = DLWPhoneHudStyle.Icon(card, iconKey, new Color(.47f,.87f,.96f), 64f, 0f, "ActivityIcon");
                DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.38f,.72f), new Vector2(.62f,.94f));
                icon.preserveAspect = true;
                icon.raycastTarget = false;

                string key = "dlw.home.activity." + activity;
                DLWObjectWindowUi.Label(card, "Title", GameLocalization.Text(key), 40f,
                    new Vector2(.06f,.58f), new Vector2(.94f,.72f)).alignment = TextAlignmentOptions.Center;
                var description = DLWObjectWindowUi.Label(card, "Description", GameLocalization.Text(key + ".description"), 32f,
                    new Vector2(.07f,.36f), new Vector2(.93f,.58f));
                description.textWrappingMode = TextWrappingModes.Normal;
                description.alignment = TextAlignmentOptions.Center;

                string details = string.Format(GameLocalization.Text(sol == 0 ? "dlw.home.activity.rest_details" :
                    "dlw.home.activity.hygiene_details"), sol == 0 ? seconds / 60 : seconds, gain, sol, water);
                var stats = DLWObjectWindowUi.Label(card, "Details", details, 30f,
                    new Vector2(.05f,.19f), new Vector2(.95f,.36f));
                stats.alignment = TextAlignmentOptions.Center;
                stats.textWrappingMode = TextWrappingModes.Normal;
                var start = DLWObjectWindowUi.Button(card, "Start", GameLocalization.Text("dlw.home.activity.start"),
                    () => { if (!busy) StartCoroutine(Request("home_activity", activityId: activity)); },
                    new Vector2(.25f,.05f), new Vector2(.75f,.18f));
                DLWPhoneHudStyle.StationButton(start);
                start.interactable = verified;
                var startLabel = start.GetComponentInChildren<TMP_Text>();
                startLabel.fontSizeMax = 34f;
                if (sections[tab] == "rest" && restActivityChoice >= 0) ApplyRestChoicesVisibility();
            }

            void ShowRestNotice(string message)
            {
                restChoicesVisible = false;
                ApplyRestChoicesVisibility();
                if (status == null) return;
                status.text = message;
                if (!status.TryGetComponent<CanvasGroup>(out var visibility))
                    visibility = status.gameObject.AddComponent<CanvasGroup>();
                visibility.alpha = 1f;
            }

            void ApplyRestChoicesVisibility()
            {
                if (restChoicesShade == null) return;
                restChoicesShade.gameObject.SetActive(restChoicesVisible);
                if (content != null)
                {
                    if (!content.TryGetComponent<CanvasGroup>(out var visibility))
                        visibility = content.gameObject.AddComponent<CanvasGroup>();
                    visibility.alpha = restChoicesVisible ? 1f : 0f;
                    visibility.interactable = visibility.blocksRaycasts = restChoicesVisible;
                    if (sections[tab] == "rest" && restActivityChoice >= 0)
                    {
                        string selected = new[] { "napCard", "sleepCard", "full_sleepCard" }[restActivityChoice == 3 ? 0 : restActivityChoice];
                        foreach (Transform child in content)
                        {
                            if (child.name != "napCard" && child.name != "sleepCard" && child.name != "full_sleepCard") continue;
                            child.gameObject.SetActive(child.name == selected);
                            if (child.name == selected)
                            {
                                DLWMarketUi.SetAnchors((RectTransform)child, new Vector2(.28f,.02f), new Vector2(.72f,.98f));
                                string activityKey = restActivityChoice == 3 ? "read" : restActivityChoice == 0 ? "nap" : restActivityChoice == 1 ? "sleep" : "full_sleep";
                                if (child.Find("Title")?.GetComponent<TMP_Text>() is TMP_Text label)
                                    label.text = GameLocalization.Text("dlw.home.activity." + activityKey);
                                if (child.Find("Description")?.GetComponent<TMP_Text>() is TMP_Text description)
                                    description.text = GameLocalization.Text("dlw.home.activity." + activityKey + ".description");
                            }
                        }
                    }
                }
                if (status != null)
                {
                    if (!status.TryGetComponent<CanvasGroup>(out var visibility))
                        visibility = status.gameObject.AddComponent<CanvasGroup>();
                    visibility.alpha = restChoicesVisible ? 1f : 0f;
                }
            }

            void ReplaceContent()
            {
                var storageViewport = panel?.Find("PersonalStorageViewport");
                if (storageViewport != null) { storageViewport.gameObject.SetActive(false); Destroy(storageViewport.gameObject); }
                if (content != null) { content.gameObject.SetActive(false); Destroy(content.gameObject); }
                content = new GameObject("HomeContent", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
                content.SetParent(panel, false);
                bool activityTab = sections[tab] == "rest" || sections[tab] == "hygiene";
                DLWMarketUi.SetAnchors(content, new Vector2(.05f, activityTab ? .09f : .18f), new Vector2(.95f,.72f));
                ApplyRestChoicesVisibility();
            }

            IEnumerator Request(string operation, string direction = null, string instanceId = null, string activityId = null,
                int cargoSlot = 0, long cargoRevision = 0, long hangarRevision = 0, int slotIndex = 0, int amount = 0)
            {
                busy = true;
                status.text = GameLocalization.Text("dlw.home.activity.loading");
                string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                string token = ProfileService.GetCurrentSessionToken();
                if (operation == "home_activity" && (pendingActivityTransaction == null ||
                    pendingActivityId != activityId || pendingActivityCharacter != character))
                {
                    pendingActivityTransaction = Guid.NewGuid().ToString("N");
                    pendingActivityId = activityId;
                    pendingActivityCharacter = character;
                }
                using var request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                    "/dynasty/world/characters/new-home"), "POST");
                request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(
                    new NewHomeRequest { action = operation, characterId = character, direction = direction,
                        instanceId = instanceId, activityId = activityId,
                        transactionId = operation == "home_activity" ? pendingActivityTransaction : Guid.NewGuid().ToString("N"),
                        cargoSlotIndex = cargoSlot, expectedCargoRevision = cargoRevision, expectedHangarCargoRevision = hangarRevision,
                        slotIndex = slotIndex, amount = amount,
                        stationId = hangar ? PersonalHangarStationId : null, cargoStorage = hangar })));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                BackendEndpoints.ApplyClientVersionHeaders(request);
                ProfileService.ApplySessionAuthorization(request, token);
                request.timeout = 8;
                yield return request.SendWebRequest();
                busy = false;
                if (panel == null || character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                    token != ProfileService.GetCurrentSessionToken()) yield break;
                NewHomeResponse response = null;
                if (!string.IsNullOrWhiteSpace(request.downloadHandler.text))
                {
                    try { response = JsonUtility.FromJson<NewHomeResponse>(request.downloadHandler.text); }
                    catch (ArgumentException) { }
                }
                if (!NewHomeGiftActive && (operation == "home_maintenance_status" ||
                    response?.error is "home-condition-hygiene-required" or "home-condition-rest-required"))
                {
                    if (response?.maintenance == null || (operation == "home_maintenance_status" && response?.success != true))
                    {
                        status.text = GameLocalization.Text("dlw.home.activity.load_failed");
                        var retry = panel.Find("RetryHomeStatus");
                        if (retry == null)
                            CompactWorkButton(panel,"RetryHomeStatus",GameLocalization.Text("dlw.slums.quest.retry"),
                                () => { if (!busy) Select(tab); },.5f,.76f,.32f,.10f);
                        else retry.gameObject.SetActive(true);
                        yield break;
                    }
                    var priorRetry = panel.Find("RetryHomeStatus");
                    if (priorRetry != null) priorRetry.gameObject.SetActive(false);
                    ReplaceContent();
                    status.text = "";
                    ShowHomeActivities(response?.maintenance);
                    yield break;
                }
                if (response?.success != true)
                {
                    if(operation=="home_activity" && sections[tab]=="rest" && restActivityChoice==3 && response?.error=="character-need-full")
                    {
                        pendingActivityTransaction=null;busy=true;
                        yield return ShowActivityProgress(new HomeActivityReceipt{activityId="read_free",needId="rest",durationSeconds=60,remainingSeconds=0f},character,token,null);
                        busy=false;yield break;
                    }
                    if (operation == "home_activity" && (sections[tab] is "rest" or "hygiene"))
                    {
                        Debug.LogWarning($"[HomeActivity] {activityId}: HTTP {request.responseCode}, {response?.error ?? request.result.ToString()}");
                        ShowRestNotice("");
                    }
                    if (operation == "home_activity" && request.responseCode is >= 400 and < 500)
                        pendingActivityTransaction = null;
                    status.text = GameLocalization.Text(response?.error switch
                    {
                        "hangar-repair-required" => "dlw.hangar.repair.closed",
                        "ship-cargo-full" => "dlw.hangar.cargo.hold_full",
                        "hangar-cargo-full" => "dlw.hangar.cargo.storage_full",
                        "active-ship-required" => "dlw.slums.beacon.sell_hold_capsule",
                        "character-need-full" => sections[tab]=="hygiene"?"dlw.home.hygiene.already_full":"dlw.home.activity.full",
                        "home-room-restoration-required"=>"dlw.home.activity.room_restore_first",
                        "home-room-maintenance-required"=>"dlw.home.activity.room_restore_first",
                        "home-condition-hygiene-required" => "dlw.home.maintenance.hygiene_locked",
                        "home-condition-rest-required" => "dlw.home.maintenance.rest_locked",
                        "not-enough-sol" => "dlw.home.activity.no_sol",
                        "water-stock-empty" => sections[tab]=="hygiene" && NewHomeGiftActive?"dlw.home.hygiene.plant_empty":"dlw.home.activity.no_water",
                        "character-busy" or "character-busy-hive" or "character-busy-tavern" => "dlw.home.activity.busy",
                        _ => sections[tab]=="hygiene"?"dlw.home.hygiene.failed":"dlw.slums.quest.retry"
                    });
                    if(operation=="home_activity" && sections[tab]=="hygiene")
                    {
                        if(response?.error=="character-need-full")DLWHomeHygieneMeter.ApplyConfirmed(character,100f);
                        ShowHomeHygieneNotice(panel,status.text);
                    }
                    yield break;
                }
                if (operation == "home_activity")
                {
                    if (response.activity == null || response.activity.activityId != activityId ||
                        response.activity.durationSeconds <= 0)
                    {
                        ShowRestNotice("");
                        Debug.LogWarning("[HomeActivity] Server returned no matching activity receipt.");
                        status.text = GameLocalization.Text("dlw.slums.quest.retry");
                        yield break;
                    }
                    busy = true;
                    string runningTransaction = !string.IsNullOrEmpty(response.activity.transactionId)
                        ? response.activity.transactionId : pendingActivityTransaction;
                    pendingActivityTransaction = null;
                    yield return ShowActivityProgress(response.activity, character, token, runningTransaction);
                    busy = false;
                    yield break;
                }
                if (response.shipCargo != null) DLWOnlineCapsuleCargoRuntime.Apply(response.shipCargo);
                if (sections[tab] == "hangar")
                {
                    status.text = "";
                    ShowHangarBays(response);
                }
                else if (sections[tab] == "storage")
                {
                    status.text = GameLocalization.Text(hangar ? "dlw.hangar.cargo.transfer_hint" : "dlw.home.transfer_hint");
                    if (hangar) ShowCargoStorage(response);
                    else ShowStorage(response);
                }
            }

            IEnumerator ShowActivityProgress(HomeActivityReceipt activity, string character, string token, string activityTransaction)
            {
                RectTransform root = panel.GetComponentInParent<Canvas>()?.rootCanvas.transform as RectTransform;
                var shade = new GameObject("HomeActivityShade", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                shade.rectTransform.SetParent(root != null ? root : ui, false);
                DLWMarketUi.SetAnchors(shade.rectTransform, Vector2.zero, Vector2.one);
                shade.color = new Color(0f, 0f, 0f, .86f);
                shade.raycastTarget = true;
                shade.gameObject.AddComponent<DLWSlumsCopperWindowStyle>();
                var canvas = shade.gameObject.AddComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = 32767;
                shade.gameObject.AddComponent<GraphicRaycaster>();
                DLWGameplayModalGuard.Attach(shade.gameObject);

                try
                {
                    bool sleeping = activity.activityId is "sleep" or "full_sleep";
                    bool lounging = activity.activityId == "nap" && restActivityChoice != 3;
                    bool reading = restActivityChoice == 3 && (activity.activityId == "nap" || activity.activityId == "read_free");
                    bool immersive = sleeping || lounging || reading;
                    bool hygiene=activity.needId=="hygiene";
                    var readingEffect = reading ? DLWReadingPresentation.Build(shade.rectTransform) : null;
                    var windowRest = lounging ? DLWWindowRestPresentation.Build(shade.rectTransform,character,token,activityTransaction) : null;
                    var sleepEffect = sleeping ? DLWSleepPresentation.Build(shade.rectTransform) : null;
                    bool cancelRequested = false;
                    Button interrupt = null;
                    DLWSleepSkipActions sleepSkip = null;
                    DLWSleepCancelProgress cancelRing = null;
                    TMP_Text interruptStatus = null;
                    if (immersive)
                    {
                        interrupt = DLWObjectWindowUi.Button(shade.rectTransform, "InterruptSleep", "", () =>
                        {
                            if (sleepSkip != null && sleepSkip.Busy) return;
                            cancelRequested = true;
                            interrupt.interactable = false;
                        }, new Vector2(.90f,.895f), new Vector2(.975f,.98f));
                        DLWCharacterSwitcherRuntime.CharacterActionIcon(interrupt, "close", new Vector2(.90f,.895f),
                            new Vector2(.975f,.98f), new Color(.94f,.73f,.35f));
                        var cancelBounds = interrupt.transform.parent as RectTransform;
                        cancelBounds.SetParent(shade.transform, false);
                        cancelBounds.anchorMin = cancelBounds.anchorMax = new Vector2(.5f,.09f);
                        cancelBounds.pivot = new Vector2(.5f,.5f);
                        cancelBounds.sizeDelta = new Vector2(84f,84f);
                        cancelBounds.anchoredPosition = Vector2.zero;
                        DLWSleepUiReveal.Attach(cancelBounds.gameObject);
                        interrupt.image.overrideSprite = null;
                        interrupt.image.color = new Color(.085f,.060f,.038f,.98f);
                        DLWPhoneHudStyle.Round(interrupt.image, 42f, new Color(.74f,.50f,.26f));
                        if(!reading)
                        {
                        var ring = new GameObject("SleepProgressRing", typeof(RectTransform), typeof(CanvasRenderer), typeof(DLWSleepCancelProgress));
                        ring.transform.SetParent(interrupt.transform, false);
                        var ringRect = (RectTransform)ring.transform;
                        DLWMarketUi.SetAnchors(ringRect, Vector2.zero, Vector2.one);
                        ringRect.offsetMin = new Vector2(-8f,-8f);
                        ringRect.offsetMax = new Vector2(8f,8f);
                        cancelRing = ring.GetComponent<DLWSleepCancelProgress>();
                        cancelRing.raycastTarget = false;
                        }
                        shade.gameObject.AddComponent<DLWSleepInputLock>().Lock(interrupt);
                        interruptStatus = DLWObjectWindowUi.Label(shade.rectTransform, "InterruptStatus", "", 28f,
                            new Vector2(.15f,.33f), new Vector2(.85f,.40f));
                        interruptStatus.alignment = TextAlignmentOptions.Center;
                        if(reading)DLWMarketUi.SetAnchors(interruptStatus.rectTransform,new Vector2(.22f,.14f),new Vector2(.78f,.20f));
                    }
                    string title = GameLocalization.Text(reading ? "dlw.home.activity.read" : lounging ? "dlw.home.activity.window_rest" : "dlw.home.activity." + activity.activityId);
                    var activityHeading = DLWObjectWindowUi.Label(shade.rectTransform, "Activity", title, 54f,
                        new Vector2(.15f,.61f), new Vector2(.85f,.76f));
                    activityHeading.alignment = TextAlignmentOptions.Center;
                    if (immersive)
                    {
                        DLWMarketUi.SetAnchors(activityHeading.rectTransform, new Vector2(.15f,.85f), new Vector2(.85f,.97f));
                        activityHeading.color=new Color(.93f,.77f,.45f);
                        DLWSleepUiReveal.Attach(activityHeading.gameObject);
                    }
                    var timer = DLWObjectWindowUi.Label(shade.rectTransform, "Countdown", "", 66f,
                        new Vector2(.15f,.42f), new Vector2(.85f,.60f));
                    timer.alignment = TextAlignmentOptions.Center;
                    var track = new GameObject("ProgressTrack", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    track.rectTransform.SetParent(shade.transform, false);
                    DLWMarketUi.SetAnchors(track.rectTransform, new Vector2(.22f,.36f), new Vector2(.78f,.39f));
                    track.color = new Color(.16f,.21f,.27f);
                    if (immersive)
                    {
                        timer.gameObject.SetActive(false);
                        track.gameObject.SetActive(false);
                    }
                    var fill = new GameObject("ProgressFill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    fill.rectTransform.SetParent(track.transform, false);
                    fill.color = new Color(.43f,.85f,.94f);
                    TMP_Text hygienePercent=null,hygieneStatus=null;
                    RectTransform hygieneCard=null;
                    if(hygiene)
                    {
                        hygieneCard=RepairCard(shade.rectTransform,"HygieneProcedure",new Vector2(.14f,.14f),new Vector2(.86f,.86f)).rectTransform;
                        activityHeading.transform.SetParent(hygieneCard,false);
                        DLWMarketUi.SetAnchors(activityHeading.rectTransform,new Vector2(.07f,.78f),new Vector2(.93f,.95f));
                        activityHeading.fontSize=54;activityHeading.color=new Color(1f,.8f,.48f);
                        RepairLabel(hygieneCard,"ProcedureDescription",GameLocalization.Text("dlw.home.activity."+activity.activityId+".description"),36,
                            new Vector2(.07f,.60f),new Vector2(.93f,.78f)).alignment=TextAlignmentOptions.Center;
                        timer.transform.SetParent(hygieneCard,false);
                        DLWMarketUi.SetAnchors(timer.rectTransform,new Vector2(.07f,.39f),new Vector2(.93f,.59f));
                        track.transform.SetParent(hygieneCard,false);
                        DLWMarketUi.SetAnchors(track.rectTransform,new Vector2(.08f,.30f),new Vector2(.92f,.35f));
                        hygienePercent=RepairLabel(hygieneCard,"Percent","0%",34,new Vector2(.07f,.20f),new Vector2(.93f,.29f));
                        hygienePercent.alignment=TextAlignmentOptions.Center;
                        hygieneStatus=RepairLabel(hygieneCard,"ProcedureStatus",GameLocalization.Text("dlw.home.hygiene.in_progress"),30,
                            new Vector2(.07f,.04f),new Vector2(.93f,.19f));hygieneStatus.alignment=TextAlignmentOptions.Center;
                        if(gameObject.scene.name=="DLW_ShadowsQuarter")
                            DLWHygieneProcedurePresentation.Apply(hygieneCard,activityHeading,timer,track,fill,hygienePercent,hygieneStatus);
                    }
                    if (activity.activityId == "sleep")
                        sleepSkip = DLWSleepSkipActions.Build(shade.rectTransform,character,token,activityTransaction,activity.activityId);
                    var sleepQuiz = activity.activityId == "sleep" ? DLWSleepQuiz.Build(shade.rectTransform,character,token,activityTransaction,sleepSkip) : null;
                    float deadline = Time.realtimeSinceStartup + Mathf.Max(0f, activity.remainingSeconds);
                    bool readingRewardSettled=activity.activityId=="read_free",readingRewardPending=false;
                    float readingRetryAt=0f;
                    while (panel != null && character == DLWOnlineCharacterRosterService.ActiveCharacterId &&
                        token == ProfileService.GetCurrentSessionToken())
                    {
                        if (sleepSkip != null && sleepSkip.Completed) { if (cancelRing != null) cancelRing.SetProgress(1f); break; }
                        if (interrupt != null) interrupt.interactable = !cancelRequested && (sleepSkip == null || !sleepSkip.Busy);
                        float remaining = Mathf.Max(0f, deadline - Time.realtimeSinceStartup);
                        int seconds = Mathf.CeilToInt(remaining);
                        if (cancelRing != null) cancelRing.SetProgress(1f - remaining / activity.durationSeconds);
                        timer.text = $"{seconds / 60:00}:{seconds % 60:00}";
                        if(hygienePercent!=null)hygienePercent.text=Mathf.RoundToInt(Mathf.Clamp01(1f-remaining/activity.durationSeconds)*100f)+"%";
                        DLWMarketUi.SetAnchors(fill.rectTransform, Vector2.zero,
                            new Vector2(Mathf.Clamp01(1f - remaining / activity.durationSeconds), 1f));
                        if(reading && remaining<=0f && !readingRewardSettled && !readingRewardPending && Time.realtimeSinceStartup>=readingRetryAt)
                        {
                            readingRewardPending=true;
                            StartCoroutine(DLWCharacterNeedsService.Fetch(character,result=>
                            {
                                readingRewardPending=false;readingRetryAt=Time.realtimeSinceStartup+5f;
                                if(result?.success!=true || result.needs==null)return;
                                readingRewardSettled=true;
                                if(shade!=null && interruptStatus!=null && character==DLWOnlineCharacterRosterService.ActiveCharacterId && token==ProfileService.GetCurrentSessionToken())
                                    interruptStatus.text=GameLocalization.Text("dlw.home.books.reward_done");
                            }));
                        }
                        if (remaining <= 0f && !reading && (sleepSkip == null || !sleepSkip.Busy)) break;
                        if (cancelRequested)
                        {
                            if(reading && remaining<=0f)break;
                            interruptStatus.text = GameLocalization.Text(!sleeping ? "dlw.home.activity.interrupting_rest" : "dlw.home.activity.interrupting");
                            using var cancel = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                                "/dynasty/world/characters/new-home"), "POST");
                            cancel.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(
                                new NewHomeRequest { action = "home_activity_cancel", characterId = character,
                                    transactionId = activityTransaction, activityId = activity.activityId })));
                            cancel.downloadHandler = new DownloadHandlerBuffer();
                            cancel.SetRequestHeader("Content-Type", "application/json");
                            BackendEndpoints.ApplyClientVersionHeaders(cancel);
                            ProfileService.ApplySessionAuthorization(cancel, token);
                            cancel.timeout = 8;
                            yield return cancel.SendWebRequest();
                            if (panel == null || character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                                token != ProfileService.GetCurrentSessionToken()) yield break;
                            NewHomeResponse cancellation = null;
                            try { cancellation = JsonUtility.FromJson<NewHomeResponse>(cancel.downloadHandler.text); }
                            catch (ArgumentException) { }
                            if (cancellation?.success == true) break;
                            Debug.LogWarning($"[HomeSleep] Cancel HTTP {cancel.responseCode}: {cancellation?.error ?? cancel.result.ToString()}");
                            interruptStatus.text = GameLocalization.Text(!sleeping ? "dlw.home.activity.interrupt_rest_failed" : "dlw.home.activity.interrupt_failed");
                            cancelRequested = false;
                            interrupt.interactable = true;
                        }
                        yield return null;
                    }
                    if (interrupt != null) interrupt.interactable = false;
                    if (panel == null || character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                        token != ProfileService.GetCurrentSessionToken()) yield break;
                    if (sleepQuiz != null) sleepQuiz.StopInteraction();
                    if (sleepSkip != null) sleepSkip.Finish();
                    if (readingEffect != null)
                    {
                        readingEffect.StopInteraction();
                        yield return DLWSleepUiReveal.HideInterface(shade.rectTransform,readingEffect.transform);
                        yield return readingEffect.ReturnToRoom();
                    }
                    else if (sleepEffect != null)
                    {
                        sleepEffect.StopSound();
                        yield return DLWSleepUiReveal.HideInterface(shade.rectTransform,sleepEffect.transform);
                        yield return sleepEffect.ReturnToRoom();
                    }
                    else if (windowRest != null)
                    {
                        windowRest.StopInteraction();
                        yield return DLWSleepUiReveal.HideInterface(shade.rectTransform,windowRest.transform);
                        yield return windowRest.ReturnToRoom();
                    }
                    if (panel == null || character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                        token != ProfileService.GetCurrentSessionToken()) yield break;
                    timer.text = GameLocalization.Text("dlw.home.activity.loading");
                    if(hygieneStatus!=null)hygieneStatus.text=GameLocalization.Text("dlw.home.hygiene.confirming");
                    bool confirmed = false;
                    for (int attempt = 0; attempt < 3 && !confirmed; attempt++)
                    {
                        yield return DLWCharacterNeedsService.Fetch(character, result =>
                        {
                            if (panel == null || character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                                token != ProfileService.GetCurrentSessionToken()) return;
                            if (result?.success != true || result.needs == null) return;
                            var need = Array.Find(result.needs, item => item != null && item.needId == activity.needId);
                            if (need == null) return;
                            confirmed = true;
                            DLWHomeHygieneMeter.ApplyConfirmedNeed(character,activity.needId,need.value);
                            status.text = GameLocalization.Format(activity.needId == "rest"
                                ? "dlw.home.activity.rest_done" : "dlw.home.activity.hygiene_done", need.value);
                        });
                        if (panel == null || character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                            token != ProfileService.GetCurrentSessionToken()) yield break;
                        if (!confirmed && attempt < 2) yield return new WaitForSecondsRealtime(1f);
                    }
                    if (!confirmed) status.text = GameLocalization.Text("dlw.home.activity.result_pending");
                    if(hygieneCard!=null)
                    {
                        timer.text=GameLocalization.Text(confirmed?"dlw.home.hygiene.done":"dlw.home.hygiene.confirming");
                        hygienePercent.gameObject.SetActive(false);hygieneStatus.text=status.text;
                        fill.color=confirmed?new Color(.43f,.90f,.62f):new Color(1f,.80f,.35f);
                        DLWMarketUi.SetAnchors(hygieneStatus.rectTransform,new Vector2(.07f,.16f),new Vector2(.93f,.28f));
                        bool dismissed=false;
                        RepairButton(hygieneCard,"ReturnToBathroom",GameLocalization.Text("dlw.home.hygiene.return"),
                            new Vector2(.24f,.025f),new Vector2(.76f,.15f),()=>dismissed=true);
                        while(!dismissed && panel!=null && character==DLWOnlineCharacterRosterService.ActiveCharacterId && token==ProfileService.GetCurrentSessionToken())yield return null;
                    }
                }
                finally
                {
                    if (shade != null) Destroy(shade.gameObject);
                }
            }
            void ShowCargoStorage(NewHomeResponse response)
            {
                ReplaceContent();
                RectTransform warehouse = CreateStorageCard("CargoWarehouse", 0);
                RectTransform hold = CreateStorageCard("ShipHold", 1);
                ShowSide(warehouse, hold, response.hangarCargo, false);
                ShowSide(hold, warehouse, response.shipCargo, true);

                void ShowSide(RectTransform card, RectTransform destination, DLWOnlineCapsuleCargoSnapshot cargo, bool fromShip)
                {
                    DLWObjectWindowUi.Label(card, "Title", GameLocalization.Text(fromShip ? "dlw.hangar.cargo.hold" : "dlw.hangar.cargo.warehouse"),
                        33f, new Vector2(.04f,.84f), new Vector2(.96f,.98f)).alignment = TextAlignmentOptions.Center;
                    var gridArea = new GameObject("CargoGridArea", typeof(RectTransform)).GetComponent<RectTransform>();
                    gridArea.SetParent(card, false);
                    DLWMarketUi.SetAnchors(gridArea, new Vector2(.04f,.055f), new Vector2(.96f,.83f));
                    var grid = DLWMarketUi.CreateImage(gridArea, "CargoGrid", Color.white);
                    DLWPhoneHudStyle.GlassPanel(grid, 20f);
                    string shipId = DLWPlayerShipHangarService.ActiveShipDefinition?.Id;
                    bool collector = fromShip && shipId == DLWPlayerShipCatalog.HiveScrapCollectorId;
                    bool largeGrid = !fromShip || shipId == DLWPlayerShipCatalog.CivilianCargoTransitId;
                    int columns = collector ? 2 : largeGrid ? 10 : 6;
                    int rows = collector ? 2 : largeGrid ? 6 : 4;
                    var aspect = grid.gameObject.AddComponent<AspectRatioFitter>();
                    aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                    aspect.aspectRatio = (float)columns / rows;

                    for (int y = 0; y < rows; y++)
                    for (int x = 0; x < columns; x++)
                    {
                        var cell = DLWMarketUi.CreateImage(grid.rectTransform, "Cell", new Color(.29f,.42f,.52f));
                        DLWPhoneHudStyle.ApplyGlass(cell);
                        cell.raycastTarget = false;
                        Place(cell.rectTransform, x, y, 1, 1);
                    }

                    int count = Mathf.Min(cargo?.resourceIds?.Length ?? 0, cargo?.amounts?.Length ?? 0);
                    var occupied = new bool[columns, rows];
                    var placements = new RectInt[count];
                    for (int slot = 0; slot < count; slot++)
                    {
                        if (string.IsNullOrEmpty(cargo.resourceIds[slot]) || cargo.amounts[slot] <= 0) continue;
                        DLWSalvageInventoryState.GetGridFootprint(cargo.resourceIds[slot], out int width, out int height);
                        if (cargo.gridRotated != null && slot < cargo.gridRotated.Length && cargo.gridRotated[slot])
                            (width, height) = (height, width);
                        int x = cargo.gridX != null && slot < cargo.gridX.Length ? cargo.gridX[slot] : -1;
                        int y = cargo.gridY != null && slot < cargo.gridY.Length ? cargo.gridY[slot] : -1;
                        placements[slot] = Fits(x, y, width, height)
                            ? Reserve(x, y, width, height) : new RectInt(-1, -1, width, height);
                    }

                    for (int i = 0; i < count; i++)
                    {
                        int slot = i;
                        RectInt placement = placements[i];
                        if (placement.width <= 0) continue;
                        if (placement.x < 0)
                        {
                            for (int y = 0; y < rows && placement.x < 0; y++)
                            for (int x = 0; x < columns && placement.x < 0; x++)
                                if (Fits(x, y, placement.width, placement.height))
                                    placement = Reserve(x, y, placement.width, placement.height);
                        }
                        if (placement.x < 0) continue;
                        string resource = cargo.resourceIds[i];
                        int amount = cargo.amounts[i];
                        var iconButton = DLWObjectWindowUi.Button(grid.rectTransform, "Cargo_" + slot, "", () => { },
                            Vector2.zero, Vector2.one);
                        Place(iconButton.GetComponent<RectTransform>(), placement.x, placement.y, placement.width, placement.height);
                        iconButton.interactable = response.activeShipDocked;
                        Sprite sprite = DLWSalvageInventoryHud.ResolveResourceIcon(resource) ?? DLWPhoneHudStyle.GetIcon("package");
                        var raw = new GameObject("Icon", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                        raw.rectTransform.SetParent(iconButton.transform, false);
                        DLWMarketUi.SetAnchors(raw.rectTransform, new Vector2(.08f,.08f), new Vector2(.92f,.92f));
                        raw.texture = sprite.texture;
                        Rect region = sprite.textureRect;
                        raw.uvRect = new Rect(region.x / sprite.texture.width, region.y / sprite.texture.height,
                            region.width / sprite.texture.width, region.height / sprite.texture.height);
                        raw.raycastTarget = false;
                        var quantity = DLWObjectWindowUi.Label(iconButton.transform, "Amount", amount.ToString(), 18f,
                            new Vector2(.04f,.01f), new Vector2(.95f,.40f));
                        quantity.alignment = TextAlignmentOptions.BottomRight;
                        quantity.raycastTarget = false;
                        var transfer = DLWObjectWindowUi.Button(iconButton.GetComponent<RectTransform>(), "Transfer",
                            fromShip ? "←" : "→", MoveStack, new Vector2(.52f,.53f), new Vector2(.99f,.99f));
                        transfer.interactable = response.activeShipDocked;
                        var gesture = iconButton.gameObject.AddComponent<MailParcelGesture>();
                        gesture.Pickup = iconButton;
                        gesture.SourceIcon = raw;
                        gesture.DragLayer = panel;
                        gesture.Destination = destination;
                        gesture.TransferOverride = MoveStack;

                        void MoveStack()
                        {
                            if (!busy) StartCoroutine(Request("home_transfer", fromShip ? "ship_to_storage" : "storage_to_ship",
                                cargoSlot: slot, cargoRevision: response.shipCargo?.revision ?? 0,
                                hangarRevision: response.hangarCargo?.revision ?? 0));
                        }
                    }
                    bool Fits(int x, int y, int width, int height)
                    {
                        if (x < 0 || y < 0 || x + width > columns || y + height > rows) return false;
                        for (int row = y; row < y + height; row++)
                        for (int column = x; column < x + width; column++)
                            if (occupied[column, row]) return false;
                        return true;
                    }

                    RectInt Reserve(int x, int y, int width, int height)
                    {
                        for (int row = y; row < y + height; row++)
                        for (int column = x; column < x + width; column++)
                            occupied[column, row] = true;
                        return new RectInt(x, y, width, height);
                    }

                    void Place(RectTransform rect, int x, int y, int width, int height)
                    {
                        const float inset = .04f;
                        DLWMarketUi.SetAnchors(rect,
                            new Vector2((x + inset) / columns, 1f - (y + height - inset) / rows),
                            new Vector2((x + width - inset) / columns, 1f - (y + inset) / rows));
                    }
                }
            }

            void ShowStorage(NewHomeResponse response)
            {
                ReplaceContent();
                DLWPersonalStorageArt.Build(panel);
                var sides = new RectTransform[2];
                for (int side = 0; side < sides.Length; side++)
                {
                    var surface = new GameObject("StorageSide", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    surface.rectTransform.SetParent(content, false);
                    sides[side] = surface.rectTransform;
                    DLWMarketUi.SetAnchors(sides[side], new Vector2(side*.52f,0f), new Vector2(side*.52f+.48f,1f));
                    DLWPhoneHudStyle.GlassPanel(surface, 30f);
                }
                for (int side = 0; side < sides.Length; side++)
                {
                    bool personal = side == 1;
                    var items = personal ? response.inventory : response.storage;
                    DLWObjectWindowUi.Label(sides[side], "Title", GameLocalization.Text(personal ? "dlw.inventory.personal" : "dlw.home.storage"),
                        30f, new Vector2(.04f,.86f), new Vector2(.96f,1f));
                    int capacity = personal ? Mathf.Clamp(items?.slotCount ?? 6, 6, 24) : 6;
                    bool cashShown = false;
                    for (int i = 0; i < 24; i++)
                    {
                        int slot = i;
                        var item = items?.items == null ? null : Array.Find(items.items, value => value != null && value.slotIndex == slot);
                        bool cashCell = !cashShown && i < capacity && item == null && (items?.cashSolars ?? 0) > 0;
                        if (cashCell)
                        {
                            cashShown = true;
                            item = new MailItem { instanceId = "home-cash-solars", title = items.cashSolars + " SOL" };
                        }
                        float x = .035f + i % 6 * .155f, y = .83f - i / 6 * .20f;
                        var cell = DLWObjectWindowUi.Button(sides[side], "Slot_" + i, item?.title ?? "", () => { },
                            new Vector2(x,y-.18f), new Vector2(x+.14f,y));
                        cell.interactable = item != null && i < capacity;
                        if (i >= capacity)
                            DLWPhoneHudStyle.Icon(cell.image.rectTransform, "locked", Color.gray, 26f, 0f, "Lock");
                        if (item == null || i >= capacity) continue;
                        var gesture = cell.gameObject.AddComponent<MailParcelGesture>();
                        gesture.Destination = sides[1-side];
                        gesture.DragLayer = panel;
                        gesture.Pickup = cell;
                        cell.onClick.RemoveAllListeners();
                        gesture.TransferOverride = () =>
                        {
                            if (!busy) StartCoroutine(Request("home_transfer", personal ? "character_to_storage" : "storage_to_character", item.instanceId));
                        };
                        var icon = new GameObject("ItemIcon", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                        icon.rectTransform.SetParent(cell.transform, false);
                        DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.12f,.12f), new Vector2(.88f,.88f));
                        var coin = cashCell ? global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath) : null;
                        icon.texture = cashCell ? coin?.texture :
                            string.IsNullOrEmpty(item.iconResourcePath) ? null : global::DownloadedResources.Load<Texture2D>(item.iconResourcePath);
                        if (coin != null)
                        {
                            Rect region = coin.textureRect;
                            icon.uvRect = new Rect(region.x / coin.texture.width, region.y / coin.texture.height,
                                region.width / coin.texture.width, region.height / coin.texture.height);
                            DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.18f,.32f), new Vector2(.82f,.94f));
                            cell.GetComponentInChildren<TMP_Text>().alignment = TextAlignmentOptions.Bottom;
                        }
                        icon.raycastTarget = false;
                        icon.enabled = icon.texture != null;
                        if (icon.enabled && !cashCell) cell.GetComponentInChildren<TMP_Text>().text = "";
                        gesture.SourceIcon = icon;
                    }
                }
            }
        }

        private void OpenHomeManagement(RectTransform home, bool showCondition = false, Action closed = null)
        {
            if (home.Find("HomeManagement") != null) return;
            RectTransform menu = null;
            menu = StationSection(home, "HomeManagement", GameLocalization.Text("dlw.home.management"),
                () =>
                {
                    menu.gameObject.SetActive(false);
                    Destroy(menu.gameObject);
                    closed?.Invoke();
                });
            DLWObjectWindowUi.CenterStationTitle(menu);
            var managementArt = DLWHomeManagementArt.Build(menu);
            if (managementArt != null)
            {
                DLWHomeManagementArt.Interaction(managementArt, "back",
                    GameLocalization.Text("dlw.slums.service.housing"),
                    () => menu.Find("BackBounds/Back")?.GetComponent<Button>()?.onClick.Invoke());
                DLWHomeManagementArt.Interaction(managementArt, "condition",
                    HomeGiftText("control_panel"), () => OpenHomeControlPanel(menu));
                DLWHomeManagementArt.Interaction(managementArt, "supplies",
                    GameLocalization.Text("dlw.home.maintenance.scrap_title"), () => OpenHomeScrapShelf(menu));
                DLWHomeManagementArt.Interaction(managementArt, "upgrades",
                    NewHomeGiftActive && HomeRestoredRoomCount<3?HomeGiftText("upgrades_locked"):RepairText("upgrade_workbench"),
                    () => OpenSection("upgrades_tab"),available:()=>!NewHomeGiftActive || HomeRestoredRoomCount==3);
            }
            else
            {
                AddSectionCard("Condition", "condition", "condition_description", "wrench",
                    .54f, .82f, new Color(.46f,.85f,.97f));
                AddSectionCard("Upgrades", "upgrades_tab", "upgrades_description", "package",
                    .18f, .46f, new Color(1f,.79f,.38f));
            }
            if (showCondition) OpenSection("condition");

            void AddSectionCard(string name, string section, string descriptionKey, string iconKey,
                float bottom, float top, Color accent)
            {
                const string localization = "dlw.home.management.";
                Button button = DLWObjectWindowUi.Button(menu, name, GameLocalization.Text(localization + section),
                    () => OpenSection(section), new Vector2(.10f,bottom), new Vector2(.90f,top));
                DLWPhoneHudStyle.StationButton(button);
                RectTransform card = button.image.rectTransform;
                TMP_Text caption = button.GetComponentInChildren<TMP_Text>(true);
                DLWMarketUi.SetAnchors(caption.rectTransform, new Vector2(.22f,.50f), new Vector2(.95f,.88f));
                caption.margin = Vector4.zero;
                caption.alignment = TextAlignmentOptions.MidlineLeft;
                caption.fontSizeMin = 28f;
                caption.fontSizeMax = 54f;
                caption.fontStyle = FontStyles.Bold;
                caption.textWrappingMode = TextWrappingModes.NoWrap;
                caption.raycastTarget = false;

                var description = DLWObjectWindowUi.Label(card, "Description", GameLocalization.Text(localization + descriptionKey),
                    34f, new Vector2(.22f,.13f), new Vector2(.95f,.50f));
                description.alignment = TextAlignmentOptions.MidlineLeft;
                description.textWrappingMode = TextWrappingModes.Normal;
                description.color = new Color(.70f,.81f,.87f);
                description.raycastTarget = false;

                var icon = DLWPhoneHudStyle.Icon(card, iconKey, accent, 96f, 0f);
                DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.055f,.20f), new Vector2(.165f,.80f));
                icon.preserveAspect = true;
                icon.raycastTarget = false;
            }

            void OpenSection(string section)
            {
                if(NewHomeGiftActive && section=="condition"){OpenHomeControlPanel(menu);return;}
                if(section=="upgrades_tab" && NewHomeGiftActive && HomeRestoredRoomCount<3)return;
                if(section=="upgrades_tab" && NewHomeGiftActive){OpenHomeUpgradeWorkbench(menu);return;}
                if (menu.Find("HomeManagementDetails") != null) return;
                RectTransform page = null;
                page = StationSection(menu, "HomeManagementDetails",
                    GameLocalization.Text("dlw.home.management." + section), () => Destroy(page.gameObject));
                DLWObjectWindowUi.CenterStationTitle(page);
                if(NewHomeGiftActive)
                {
                    StyleHomeInspectionFrame(page);
                    RepairLabel(page,"UpcomingUpgrades",RepairText("upgrades_coming"),44,new Vector2(.10f,.30f),new Vector2(.90f,.70f)).alignment=TextAlignmentOptions.Center;
                }
                else BuildHomeMaintenance(page, section == "upgrades_tab");
            }
        }

        private void BuildHomeRegistration(RectTransform page)
        {
            Image panel = DLWMarketUi.CreatePanel(page, "RegistrationCard", new Color(.055f,.034f,.025f,.98f), new Color(1f,.76f,.52f));
            DLWMarketUi.SetAnchors(panel.rectTransform, new Vector2(.075f,.20f), new Vector2(.925f,.80f));
            DLWPhoneHudStyle.GlassPanel(panel, 24f);
            Image emblem = DLWPhoneHudStyle.Icon(panel.rectTransform, "profile", Color.white, 120f, 0f);
            DLWMarketUi.SetAnchors(emblem.rectTransform, new Vector2(.045f,.40f), new Vector2(.22f,.85f));
            TMP_Text name = DLWObjectWindowUi.Label(panel.rectTransform, "CharacterName", "", 42f,
                new Vector2(.27f,.68f), new Vector2(.95f,.90f));
            name.color = new Color(1f,.78f,.45f);
            name.fontStyle = FontStyles.Bold;
            TMP_Text status = DLWObjectWindowUi.Label(panel.rectTransform, "RegistrationStatus",
                GameLocalization.Text("dlw.home.activity.loading"), 32f, new Vector2(.27f,.43f), new Vector2(.95f,.68f));
            TMP_Text address = DLWObjectWindowUi.Label(panel.rectTransform, "RegistrationAddress", "", 30f,
                new Vector2(.27f,.20f), new Vector2(.95f,.43f));
            TMP_Text hint = DLWObjectWindowUi.Label(page, "RegistrationHint",
                GameLocalization.Text("dlw.home.management.registration_hint"), 27f,
                new Vector2(.10f,.075f), new Vector2(.90f,.17f));
            hint.alignment = TextAlignmentOptions.Center;
            string session = ProfileService.GetCurrentSessionToken();
            StartCoroutine(Load());

            IEnumerator Load()
            {
                bool refreshed = false;
                yield return DLWOnlineCharacterRosterService.Refresh((success, error) => refreshed = success);
                if (page == null || session != ProfileService.GetCurrentSessionToken()) yield break;
                if (!refreshed || !DLWOnlineCharacterRosterService.TryGetActive(out var character))
                {
                    status.text = GameLocalization.Text("dlw.home.management.registration_unavailable");
                    yield break;
                }
                name.text = character.nickname;
                bool registered = character.slumsResidence || character.homeLocationId == "34";
                status.text = GameLocalization.Text(registered
                    ? "dlw.home.management.registration_confirmed" : "dlw.home.management.registration_missing");
                status.color = registered ? new Color(.44f,.90f,.56f) : new Color(1f,.76f,.52f);
                address.text = registered ? GameLocalization.Text("dlw.home.management.registration_address") : "";
            }
        }

        private void BuildHomeMaintenance(RectTransform page, bool showUpgrades)
        {
            const string statusAction = "home_maintenance_status";
            const string scrapAction = "home_maintenance_refill";
            const string solAction = "home_maintenance_refill_sol";
            const string upgradeAction = "home_maintenance_upgrade";
            const string depositUpgradeAction = "home_maintenance_deposit_upgrade";
            var gold = new Color(1f,.78f,.30f);
            var block = new GameObject("HomeMaintenanceBlock",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            block.rectTransform.SetParent(page,false);
            DLWMarketUi.SetAnchors(block.rectTransform,new Vector2(.045f,.23f),new Vector2(.955f,.81f));
            if (showUpgrades) DLWPhoneHudStyle.GlassPanel(block,24f);
            else block.color = Color.clear;
            block.raycastTarget = false;
            var conditionCard = Region("HomeCondition", showUpgrades ? .015f : 0f, showUpgrades ? .46f : .485f);
            var supplyCard = Region("RepairSupplies", showUpgrades ? .48f : .515f, showUpgrades ? .985f : 1f);
            var conditionIcon = DLWPhoneHudStyle.Icon(conditionCard, "wrench", new Color(.47f,.87f,.96f), 100f, 0f);
            DLWMarketUi.SetAnchors(conditionIcon.rectTransform,new Vector2(.055f,.48f),new Vector2(.26f,.83f));
            conditionIcon.preserveAspect = true;
            conditionIcon.raycastTarget = false;
            var scrapIcon = new GameObject("ScrapIcon",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            scrapIcon.rectTransform.SetParent(supplyCard,false);
            DLWMarketUi.SetAnchors(scrapIcon.rectTransform,new Vector2(.04f,.48f),new Vector2(.23f,.83f));
            scrapIcon.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_metal_scrap_cargo_v1");
            scrapIcon.preserveAspect = true;
            scrapIcon.raycastTarget = false;
            Metric(conditionCard,"ConditionTitle",GameLocalization.Text(showUpgrades
                ? "dlw.home.maintenance.capacity_upgrade" : "dlw.home.maintenance.condition_title"),38f,.72f,.87f);
            var suppliesTitle = Metric(supplyCard,"SuppliesTitle",GameLocalization.Text(showUpgrades
                ? "dlw.home.maintenance.upgrade_materials" : "dlw.home.maintenance.scrap_title"),38f,.72f,.87f);
            var heading = Metric(conditionCard,"ConditionValue","",showUpgrades ? 58f : 68f,.49f,.72f);
            var supplies = Metric(supplyCard,"SuppliesValue","",showUpgrades ? 54f : 64f,.49f,.72f);
            heading.fontStyle = supplies.fontStyle = FontStyles.Bold;
            supplies.color = gold;
            var fill = Bar(conditionCard, "Condition");
            var stockFill = Bar(supplyCard, "Stock");
            stockFill.color = gold;
            if (showUpgrades)
                fill.transform.parent.gameObject.SetActive(false);
            var details = Text(supplyCard,"ReserveDetails",GameLocalization.Text("dlw.home.activity.loading"),31f,.21f,.38f);
            details.textWrappingMode = TextWrappingModes.Normal;
            var notice = Text(conditionCard,"MaintenanceStatus","",32f,.10f,.34f);
            notice.textWrappingMode = TextWrappingModes.Normal;
            var actionStatus = Text(supplyCard,"ActionStatus","",25f,.155f,.215f);
            HomeMaintenanceReceipt current = null;
            float receivedAt = 0f;
            bool busy = false;
            HomeMaintenancePurchase pendingPurchase = null;
            Button refill = null;
            Button paySol = null;
            Button adRepair = null;
            TMP_Text adNote = null;
            string watchedConditionTicket = null;
            refill = CompactWorkButton(supplyCard,"RefillSupplies",GameLocalization.Text(showUpgrades
                ? "dlw.home.maintenance.deposit_upgrade" : "dlw.home.maintenance.refill_scrap"),
                () => StartCoroutine(RequestMaintenance(PrimaryAction())),
                showUpgrades ? .5f : .265f,.035f,showUpgrades ? .86f : .44f,.12f,fontSize:32f,minimumWidth:180f);
            refill.GetComponentInChildren<TMP_Text>(true).color = gold;
            if (!showUpgrades)
            {
                paySol = CompactWorkButton(supplyCard,"RefillWithSol",GameLocalization.Text("dlw.home.maintenance.refill_sol_unavailable"),
                    () => StartCoroutine(RequestMaintenance(solAction)),.735f,.035f,.44f,.12f,fontSize:32f,minimumWidth:180f);
                paySol.GetComponentInChildren<TMP_Text>(true).color = gold;
                paySol.interactable = false;
                var priceLabel = paySol.GetComponentInChildren<TMP_Text>(true);
                priceLabel.text = "—";
                priceLabel.fontSize = priceLabel.fontSizeMax = 38f;
                priceLabel.enableAutoSizing = false;
                priceLabel.fontStyle = FontStyles.Bold;
                var priceRow = new GameObject("PriceRow",typeof(RectTransform),typeof(HorizontalLayoutGroup),typeof(ContentSizeFitter))
                    .GetComponent<RectTransform>();
                priceRow.SetParent(paySol.transform,false);
                priceRow.anchorMin = new Vector2(.5f,0f);
                priceRow.anchorMax = new Vector2(.5f,1f);
                priceRow.pivot = new Vector2(.5f,.5f);
                priceRow.sizeDelta = Vector2.zero;
                var layout = priceRow.GetComponent<HorizontalLayoutGroup>();
                layout.childAlignment = TextAnchor.MiddleCenter;
                layout.spacing = 12f;
                layout.childControlWidth = layout.childControlHeight = true;
                layout.childForceExpandWidth = layout.childForceExpandHeight = false;
                priceRow.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                var currency = new GameObject("CurrencyIcon",typeof(RectTransform),typeof(Image),typeof(LayoutElement)).GetComponent<Image>();
                currency.transform.SetParent(priceRow,false);
                currency.sprite = global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath);
                currency.preserveAspect = true;
                currency.raycastTarget = false;
                var currencySize = currency.GetComponent<LayoutElement>();
                currencySize.preferredWidth = currencySize.preferredHeight = 42f;
                priceLabel.transform.SetParent(priceRow,false);
                var adCard = new GameObject("InstantHomeRepair", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                adCard.transform.SetParent(page, false);
                DLWMarketUi.SetAnchors(adCard.rectTransform, new Vector2(.045f,.025f), new Vector2(.955f,.215f));
                DLWPhoneHudStyle.GlassPanel(adCard, 24f);
                var icon = DLWPhoneHudStyle.Icon(adCard.rectTransform,"wrench",gold,64f,0f,"RepairIcon");
                DLWMarketUi.SetAnchors(icon.rectTransform,new Vector2(.025f,.20f),new Vector2(.115f,.80f));
                var adTitle = DLWObjectWindowUi.Label(adCard.transform,"Title",GameLocalization.Text("dlw.home.maintenance.ad_title"),42f,
                    new Vector2(.14f,.54f),new Vector2(.62f,.94f));
                adTitle.color = gold;
                adTitle.fontStyle = FontStyles.Bold;
                adTitle.alignment = TextAlignmentOptions.MidlineLeft;
                adNote = DLWObjectWindowUi.Label(adCard.transform,"Description",GameLocalization.Text("dlw.home.maintenance.ad_description"),32f,
                    new Vector2(.14f,.08f),new Vector2(.62f,.53f));
                adNote.fontSizeMin = 24f;
                adNote.alignment = TextAlignmentOptions.MidlineLeft;
                adRepair = DLWObjectWindowUi.Button(adCard.rectTransform,"WatchRepairAd",GameLocalization.Text("dlw.tavern.ad_watch"),
                    () => StartCoroutine(RepairHomeWithAd()),new Vector2(.645f,.18f),new Vector2(.975f,.82f));
                DLWPhoneHudStyle.StationButton(adRepair);
                AddRewardedVideoButtonIcon(adRepair);
                var adCaption = adRepair.GetComponentInChildren<TMP_Text>(true);
                adCaption.color = gold;
                adCaption.fontStyle = FontStyles.Bold;
                adCaption.fontSize = adCaption.fontSizeMax = 36f;
                adCaption.fontSizeMin = 26f;
                adCaption.enableAutoSizing = true;
                adRepair.interactable = false;
            }
            StartCoroutine(Refresh());

            string PrimaryAction()
            {
                if (current == null) return statusAction;
                if (!showUpgrades) return scrapAction;
                if (current.installingUpgradeLevel > 0) return statusAction;
                return current.upgradeScrap >= current.upgradeCost ? upgradeAction : depositUpgradeAction;
            }

            RectTransform Region(string name, float left, float right)
            {
                var region = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
                region.SetParent(block.rectTransform,false);
                DLWMarketUi.SetAnchors(region,new Vector2(left,.02f),new Vector2(right,.98f));
                if (!showUpgrades)
                {
                    var surface = region.gameObject.AddComponent<Image>();
                    DLWPhoneHudStyle.GlassPanel(surface,24f);
                    surface.raycastTarget = false;
                }
                return region;
            }

            TMP_Text Text(RectTransform card,string name,string value,float size,float bottom,float top)
            {
                var label = DLWObjectWindowUi.Label(card,name,value,size,new Vector2(.08f,bottom),new Vector2(.92f,top));
                label.alignment = TextAlignmentOptions.Center;
                return label;
            }

            TMP_Text Metric(RectTransform region,string name,string value,float size,float bottom,float top)
            {
                var label = DLWObjectWindowUi.Label(region,name,value,size,new Vector2(.29f,bottom),new Vector2(.95f,top));
                label.alignment = TextAlignmentOptions.MidlineLeft;
                return label;
            }

            Image Bar(RectTransform card, string name)
            {
                var track = new GameObject(name + "Track",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                track.rectTransform.SetParent(card,false);
                DLWMarketUi.SetAnchors(track.rectTransform,
                    showUpgrades ? new Vector2(.12f,.365f) : new Vector2(.08f,.405f),
                    showUpgrades ? new Vector2(.88f,.405f) : new Vector2(.92f,.46f));
                track.color = new Color(.05f,.13f,.19f,1f);
                track.raycastTarget = false;
                var bar = new GameObject(name + "Fill",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                bar.rectTransform.SetParent(track.rectTransform,false);
                bar.raycastTarget = false;
                DLWMarketUi.SetAnchors(bar.rectTransform,Vector2.zero,new Vector2(0f,1f));
                return bar;
            }

            IEnumerator Refresh()
            {
                float nextRefresh = 0f;
                while (page != null && page.gameObject.activeInHierarchy)
                {
                    if (!busy && Time.unscaledTime >= nextRefresh)
                    {
                        yield return RequestMaintenance(statusAction);
                        int remaining = current?.upgradeRemainingSeconds ?? 0;
                        nextRefresh = Time.unscaledTime + (showUpgrades && remaining > 0 ? Mathf.Min(remaining,30) : 30);
                    }
                    if (page != null && current != null) RenderMaintenance();
                    yield return new WaitForSecondsRealtime(1f);
                }
            }

            void RenderMaintenance()
            {
                float elapsed = Mathf.Max(0f, Time.unscaledTime - receivedAt);
                int remaining = Mathf.Max(0,current.remainingSeconds - Mathf.FloorToInt(elapsed));
                float stock = Mathf.Min(current.stock,remaining / 288f);
                const float recoveryPerSecond = 20f / 3600f;
                const float decayPerSecond = 10f / 3600f;
                float supplied = Mathf.Min(elapsed, current.remainingSeconds);
                float condition = Mathf.Clamp(Mathf.Min(100f, current.condition + supplied * recoveryPerSecond) -
                    (elapsed - supplied) * decayPerSecond, 0f, 100f);
                if (showUpgrades)
                {
                    bool installing = current.installingUpgradeLevel > 0;
                    bool hasUpgrade = current.upgradeCost > 0 || installing;
                    bool funded = hasUpgrade && current.upgradeScrap >= current.upgradeCost;
                    int timeLeft = Mathf.Max(0,current.upgradeRemainingSeconds - Mathf.FloorToInt(Time.unscaledTime - receivedAt));
                    float progress = installing ? 1f - (float)timeLeft / Mathf.Max(1,current.upgradeDurationSeconds) :
                        hasUpgrade ? (float)current.upgradeScrap / Mathf.Max(1,current.upgradeCost) : 0f;
                    heading.text = hasUpgrade ? $"{current.capacity} → {current.nextCapacity}" : current.capacity.ToString();
                    heading.color = gold;
                    suppliesTitle.text = GameLocalization.Text(installing
                        ? "dlw.home.maintenance.upgrade_installing" : hasUpgrade
                            ? "dlw.home.maintenance.upgrade_materials" : "dlw.home.maintenance.upgrade_complete");
                    supplies.text = installing ? TimeSpan.FromSeconds(timeLeft).ToString(@"mm\:ss") :
                        hasUpgrade ? $"{current.upgradeScrap} / {current.upgradeCost}" : "";
                    supplies.color = funded && !installing ? new Color(.37f,.88f,.59f) : gold;
                    stockFill.color = supplies.color;
                    stockFill.transform.parent.gameObject.SetActive(hasUpgrade);
                    DLWMarketUi.SetAnchors(stockFill.rectTransform,Vector2.zero,new Vector2(Mathf.Clamp01(progress),1f));
                    details.text = hasUpgrade && !installing ? GameLocalization.Format("dlw.home.maintenance.upgrade_requirements",
                        current.availableScrap, current.upgradeDurationSeconds / 60) : "";
                    var label = refill.GetComponentInChildren<TMP_Text>(true);
                    string caption = GameLocalization.Text(funded
                        ? "dlw.home.maintenance.upgrade" : "dlw.home.maintenance.deposit_upgrade");
                    if (label.text != caption && supplyCard.rect.width > 0f)
                    {
                        label.text = caption;
                        label.fontSize = label.fontSizeMax;
                        float width = label.GetPreferredValues(caption,float.PositiveInfinity,float.PositiveInfinity).x + 70f;
                        float half = Mathf.Min(.43f,Mathf.Max(180f,width) / (2f * supplyCard.rect.width));
                        DLWMarketUi.SetAnchors(refill.image.rectTransform,new Vector2(.5f-half,.035f),new Vector2(.5f+half,.155f));
                    }
                    else label.text = caption;
                    refill.gameObject.SetActive(hasUpgrade && !installing);
                    refill.interactable = !busy && hasUpgrade && !installing && (funded || current.availableScrap > 0);
                    return;
                }
                heading.text = GameLocalization.Format("dlw.home.maintenance.percent",condition.ToString("0.#"));
                fill.color = condition <= 20f ? new Color(1f,.34f,.30f) :
                    condition < 50f ? gold : new Color(.37f,.88f,.59f);
                heading.color = fill.color;
                DLWMarketUi.SetAnchors(fill.rectTransform,Vector2.zero,new Vector2(condition / 100f,1f));
                supplies.text = $"{Mathf.CeilToInt(stock)} / {current.capacity}";
                DLWMarketUi.SetAnchors(stockFill.rectTransform,Vector2.zero,
                    new Vector2(current.capacity > 0 ? Mathf.Clamp01(stock / current.capacity) : 0f,1f));
                details.text = GameLocalization.Format("dlw.home.maintenance.details",
                    TimeSpan.FromSeconds(remaining).ToString(@"hh\:mm\:ss"),current.availableScrap);
                int secondsToRest = Mathf.FloorToInt(Mathf.Max(0f, 20f - condition) / recoveryPerSecond) + 1;
                notice.text = condition <= 20f
                    ? remaining >= secondsToRest
                        ? GameLocalization.Format("dlw.home.maintenance.rest_recovery",
                            TimeSpan.FromSeconds(secondsToRest).ToString(@"mm\:ss"))
                        : GameLocalization.Text("dlw.home.maintenance.rest_locked")
                    : condition < 50f ? GameLocalization.Text("dlw.home.maintenance.hygiene_locked") :
                        GameLocalization.Text("dlw.home.maintenance.ready");
                notice.color = fill.color;
                refill.GetComponentInChildren<TMP_Text>(true).text = GameLocalization.Text("dlw.home.maintenance.refill_scrap");
                refill.interactable = !busy && current.capacity - stock >= 1f && current.availableScrap > 0;
                paySol.GetComponentInChildren<TMP_Text>(true).text = current.solRefillUnits > 0
                    ? current.solRefillCost.ToString()
                    : "—";
                paySol.interactable = !busy && current.solRefillUnits > 0;
                if (adRepair != null)
                    adRepair.interactable = !busy && condition < 100f &&
                        (watchedConditionTicket != null || MonetizationService.Ensure().CanShowAsyaRepairRewardedAd());
            }

            IEnumerator RepairHomeWithAd()
            {
                if (busy || current == null || page == null) yield break;
                string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                string token = ProfileService.GetCurrentSessionToken();
                bool StillHere() => page != null && page.gameObject.activeInHierarchy &&
                    character == DLWOnlineCharacterRosterService.ActiveCharacterId && token == ProfileService.GetCurrentSessionToken();
                busy = true;
                RenderMaintenance();
                adNote.text = GameLocalization.Text("dlw.home.activity.loading");
                try
                {
                    NewHomeResponse prepared = null;
                    yield return ConditionAdRequest("home_maintenance_ad_prepare",null,value => prepared=value);
                    if (!StillHere()) yield break;
                    string ticket = prepared?.hangarRepairAdTicket;
                    if (prepared?.success != true || string.IsNullOrEmpty(ticket))
                    {
                        adNote.text = GameLocalization.Text("dlw.slums.quest.retry");
                        yield break;
                    }
                    bool verified = prepared.hangarRepairAdVerified || watchedConditionTicket == ticket;
                    if (!verified)
                    {
                        RewardedAdResult? result = null;
                        MonetizationService.Ensure().ShowAsyaRepairRewardedAd(ticket,value => result=value);
                        yield return new WaitUntil(() => !StillHere() || result.HasValue);
                        if (!StillHere()) yield break;
                        if (result?.IsCompleted != true)
                        {
                            adNote.text = GameLocalization.Text("dlw.tavern.ad_unavailable");
                            yield break;
                        }
                        watchedConditionTicket = ticket;
                    }
                    adNote.text = GameLocalization.Text("dlw.spy.reward.verifying");
                    NewHomeResponse claimed = null;
                    float deadline = Time.unscaledTime + 30f;
                    do
                    {
                        yield return ConditionAdRequest("home_maintenance_ad_claim",ticket,value => claimed=value);
                        if (!StillHere()) yield break;
                        if (claimed?.success == true || claimed?.error != "ad-verification-pending") break;
                        yield return new WaitForSecondsRealtime(2f);
                    } while (StillHere() && Time.unscaledTime < deadline);
                    if (claimed?.success == true && claimed.maintenance != null)
                    {
                        current = claimed.maintenance;
                        receivedAt = Time.unscaledTime;
                        watchedConditionTicket = null;
                        adNote.text = GameLocalization.Text("dlw.home.maintenance.ad_done");
                    }
                    else adNote.text = GameLocalization.Text("dlw.home.maintenance.ad_pending");
                }
                finally
                {
                    busy = false;
                    if (StillHere() && current != null) RenderMaintenance();
                }
            }

            IEnumerator ConditionAdRequest(string action,string ticket,Action<NewHomeResponse> completed)
            {
                string token = ProfileService.GetCurrentSessionToken();
                string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                using var request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                    "/dynasty/world/characters/new-home"),"POST");
                request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(
                    new NewHomeRequest { action=action,characterId=character,adTicket=ticket,transactionId=Guid.NewGuid().ToString("N") })));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type","application/json");
                BackendEndpoints.ApplyClientVersionHeaders(request);
                ProfileService.ApplySessionAuthorization(request,token);
                request.timeout = 10;
                yield return request.SendWebRequest();
                if (page == null || token != ProfileService.GetCurrentSessionToken() || character != DLWOnlineCharacterRosterService.ActiveCharacterId) yield break;
                NewHomeResponse response = null;
                try { response=JsonUtility.FromJson<NewHomeResponse>(request.downloadHandler.text); }
                catch (ArgumentException) { }
                completed(response);
            }

            IEnumerator RequestMaintenance(string action)
            {
                if (busy || page == null) yield break;
                bool mutation = action != statusAction;
                if (mutation && current == null) yield break;
                busy = true;
                refill.interactable = false;
                if (paySol != null) paySol.interactable = false;
                if (mutation) actionStatus.text = "";
                string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                string token = ProfileService.GetCurrentSessionToken();
                if (mutation && (pendingPurchase == null || pendingPurchase.action != action ||
                    pendingPurchase.characterId != character))
                    pendingPurchase = new HomeMaintenancePurchase
                    {
                        characterId = character, action = action, transactionId = Guid.NewGuid().ToString("N"),
                        amount = current.solRefillUnits, upgradeLevel = current.upgradeLevel + 1,
                    };
                string payload = action is solAction or upgradeAction or depositUpgradeAction ? JsonUtility.ToJson(pendingPurchase) :
                    JsonUtility.ToJson(new NewHomeRequest { characterId = character, action = action,
                        transactionId = mutation ? pendingPurchase.transactionId : null });
                using var request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                    "/dynasty/world/characters/new-home"),"POST");
                request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(payload));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type","application/json");
                BackendEndpoints.ApplyClientVersionHeaders(request);
                ProfileService.ApplySessionAuthorization(request,token);
                request.timeout = 8;
                yield return request.SendWebRequest();
                busy = false;
                if (character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                    token != ProfileService.GetCurrentSessionToken()) yield break;
                NewHomeResponse response = null;
                try { response = JsonUtility.FromJson<NewHomeResponse>(request.downloadHandler.text); }
                catch (ArgumentException) { }
                if (mutation && (response?.success == true || (response != null && request.responseCode is >= 400 and < 500)))
                    pendingPurchase = null;
                if (response?.success == true && response.shipCargo != null)
                    DLWOnlineCapsuleCargoRuntime.Apply(response.shipCargo);
                if (response?.success == true && response.wallet != null)
                    DLWImperialCurrencyService.ApplyServer(response.wallet, playCreditSound: false);
                if (page == null) yield break;
                if (mutation && response?.success != true)
                    actionStatus.text = GameLocalization.Text(response?.error switch
                    {
                        "not-enough-sol" or "maintenance-solars-required" => "dlw.home.activity.no_sol",
                        "maintenance-scrap-required" => "dlw.home.maintenance.no_scrap",
                        _ => "dlw.slums.quest.retry"
                    });
                // Error DTOs may contain default-valued nested objects. Keep the last confirmed state.
                if (response?.success == true && response.maintenance != null && response.maintenance.capacity > 0)
                {
                    current = response.maintenance;
                    receivedAt = Time.unscaledTime;
                }
                if (current != null)
                {
                    RenderMaintenance();
                }
                else
                {
                    details.text = GameLocalization.Text("dlw.sector.unavailable");
                    refill.gameObject.SetActive(true);
                    refill.GetComponentInChildren<TMP_Text>(true).text = GameLocalization.Text("dlw.slums.quest.retry");
                    refill.interactable = true;
                }
            }
        }

        private void ShowHomeHandoff(bool returnShip)
        {
            if (slumsStationWindow == null || slumsStationWindow.Find("HomeHandoff") != null) return;
            RectTransform panel = null;
            panel = FullStationOverlay(slumsStationWindow, "HomeHandoff", GameLocalization.Text("dlw.slums.home.title"),
                () => Destroy(panel.gameObject));
            string key = returnShip ? "dlw.slums.home.return_ship" : "dlw.slums.home.scrap_delivery";
            var avatar = new GameObject("SpeakerPortrait", typeof(RectTransform)).GetComponent<RectTransform>();
            avatar.SetParent(panel, false);
            var center = new Vector2(.21f, .57f);
            DLWMarketUi.SetAnchors(avatar, center, center);
            avatar.sizeDelta = new Vector2(320f, 320f);
            var portrait = new GameObject("PictureWindow", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            portrait.rectTransform.SetParent(avatar, false);
            SetStationPortrait(portrait, slumsStationStep);
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;
            DLWDialoguePortraitFrame.Decorate(avatar);
            portrait.transform.SetAsLastSibling();
            avatar.Find("DialogueProfileBorder")?.SetAsLastSibling();
            var speaker = DLWObjectWindowUi.Label(avatar, "Speaker",
                GameLocalization.Text(returnShip ? "dlw.slums.ui.asya" : "dlw.slums.ui.rada"), 35f,
                new Vector2(-.22f, 0f), new Vector2(1.22f, 0f));
            speaker.rectTransform.offsetMin = new Vector2(0f, -62f);
            speaker.rectTransform.offsetMax = new Vector2(0f, -8f);
            speaker.alignment = TextAlignmentOptions.Center;
            speaker.fontStyle = FontStyles.Bold;
            speaker.color = new Color(1f, .78f, .3f);
            var body = DLWObjectWindowUi.Label(panel, "Request", GameLocalization.Text(key), 38f,
                new Vector2(.39f,.30f), new Vector2(.92f,.83f));
            body.alignment = TextAlignmentOptions.TopLeft;
            Button button = null;
            button = DLWObjectWindowUi.Button(panel, "Continue", GameLocalization.Text(key), () =>
            {
                if (!DLWOnlineWorldRuntime.TryFinishAsyaDelivery(returnShip, (success, _, error) =>
                {
                    if (panel == null) return;
                    if (!success)
                    {
                        body.text = error == "new-home-scrap-required"
                            ? GameLocalization.Text("dlw.slums.home.server_scrap_required")
                            : string.IsNullOrWhiteSpace(error) ? GameLocalization.Text("dlw.slums.quest.retry") : error;
                        button.interactable = true;
                        return;
                    }
                    PlayerPrefs.SetInt(CampaignKey + ".newHomeStage", returnShip ? 8 : 7);
                    PlayerPrefs.Save();
                    PlayQuestSound();
                    body.text = GameLocalization.Text(returnShip ? "dlw.slums.home.claim_home" : "dlw.slums.home.scrap_received");
                    button.interactable = true;
                    NoraOption(button, GameLocalization.Text("dlw.asya.next"), LeaveDialogue);
                })) return;
                button.interactable = false;
            }, new Vector2(.39f,.11f), new Vector2(.92f,.24f));
            ApplySlumsBespokeDialogue(panel, avatar, speaker, body, button);
        }

        private void ShowAsyaTraining(RectTransform parent)
        {
            if (parent.Find("AsyaTraining") != null) return;
            RectTransform panel = null;
            panel = FullStationOverlay(parent, "AsyaTraining", GameLocalization.Text("dlw.slums.ui.asya"),
                () => Destroy(panel.gameObject));
            var avatar = new GameObject("SpeakerPortrait", typeof(RectTransform)).GetComponent<RectTransform>();
            avatar.SetParent(panel, false);
            DLWMarketUi.SetAnchors(avatar, new Vector2(.21f,.57f), new Vector2(.21f,.57f));
            avatar.sizeDelta = new Vector2(320f, 320f);
            var picture = new GameObject("PictureWindow", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            picture.rectTransform.SetParent(avatar, false);
            SetStationPortrait(picture, slumsStationStep);
            picture.preserveAspect = true;
            picture.raycastTarget = false;
            DLWDialoguePortraitFrame.Decorate(avatar);
            DLWMarketUi.SetAnchors(picture.rectTransform, new Vector2(.155f,.155f), new Vector2(.845f,.845f));
            var speaker = DLWObjectWindowUi.Label(panel, "Speaker", GameLocalization.Text("dlw.slums.ui.asya"),
                35f, new Vector2(.06f,.21f), new Vector2(.36f,.34f));
            picture.transform.SetAsLastSibling();
            avatar.Find("DialogueProfileBorder")?.SetAsLastSibling();
            speaker.alignment = TextAlignmentOptions.Center;
            speaker.rectTransform.SetParent(avatar, false);
            speaker.rectTransform.anchorMin = new Vector2(-.22f, 0f);
            speaker.rectTransform.anchorMax = new Vector2(1.22f, 0f);
            speaker.rectTransform.offsetMin = new Vector2(0f, -62f);
            speaker.rectTransform.offsetMax = new Vector2(0f, -8f);
            speaker.fontStyle = FontStyles.Bold;
            speaker.color = new Color(1f,.78f,.3f);
            var text = DLWObjectWindowUi.Label(panel, "Lesson", GameLocalization.Text("dlw.asya.lesson"), 38f,
                new Vector2(.39f,.32f), new Vector2(.92f,.82f));
            text.alignment = TextAlignmentOptions.TopLeft;
            Button button = null;
            button = DLWObjectWindowUi.Button(panel, "Continue", GameLocalization.Text("dlw.asya.learn"),
                () => StartCoroutine(NewHomeAction("asya_training", panel, button, false)),
                new Vector2(.39f,.10f), new Vector2(.92f,.23f));
            ApplySlumsBespokeDialogue(panel, avatar, speaker, text, button);
        }

        private void ShowAsyaSkillRewards(RectTransform panel, Button button, AsyaTrainingReward reward)
        {
            var text = FindSlumsBespokeDialogueElement(panel, "Lesson")?.GetComponent<TMP_Text>();
            if (text == null) return;
            void Show(bool navigation)
            {
                var skill = navigation ? reward.navigation : reward.piloting;
                string key = navigation ? "navigation" : "piloting";
                text.text = GameLocalization.Text("dlw.asya." + key + (skill.unlocked ? "_unlocked" : "_improved"))
                    + "\n\n" + GameLocalization.Format("dlw.asya.mastery", skill.gained)
                    + "\n\n" + GameLocalization.Text("dlw.asya." + key + "_quip");
                NoraOption(button, GameLocalization.Text(navigation ? "dlw.slums.workshop.hangar" : "dlw.asya.next"),
                    () => { if (navigation) Destroy(panel.gameObject); else Show(true); });
            }
            Show(false);
        }

        [Serializable] private sealed class MailInventory { public int slotCount; public long cashSolars; public MailItem[] items; }
        [Serializable] private sealed class MailItem { public int slotIndex; public string instanceId, title, iconResourcePath; }

        private void RenderMailSlots(RectTransform panel, NewHomeResponse response, Button pickup)
        {
            Transform old = panel.Find("MailSlots");
            if (old != null) { old.gameObject.SetActive(false); Destroy(old.gameObject); }
            var grid = new GameObject("MailSlots", typeof(RectTransform)).GetComponent<RectTransform>();
            grid.SetParent(panel, false);
            DLWMarketUi.SetAnchors(grid, new Vector2(.05f,.24f), new Vector2(.95f,.79f));
            RectTransform inventoryPanel = null;
            MailParcelGesture parcelGesture = null;
            for (int side = 0; side < 2; side++)
            {
                float left = side * .52f;
                var surface = new GameObject("StoragePanel", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                surface.rectTransform.SetParent(grid, false);
                DLWMarketUi.SetAnchors(surface.rectTransform, new Vector2(left,0f), new Vector2(left+.48f,1f));
                DLWPhoneHudStyle.GlassPanel(surface, 30f);
                surface.raycastTarget = false;
                if (side == 1) inventoryPanel = surface.rectTransform;
                DLWObjectWindowUi.Label(surface.transform, "Heading",
                    GameLocalization.Text(side == 0 ? "dlw.slums.home.mail_storage" : "dlw.inventory.personal"), 30f,
                    new Vector2(.04f,.87f), new Vector2(.96f,1f));
                int capacity = side == 0 ? 6 : Mathf.Clamp(response.inventory?.slotCount ?? 6, 6, 24);
                for (int i = 0; i < 24; i++)
                {
                    float x = .035f + i % 6 * .155f;
                    float y = .83f - i / 6 * .20f;
                    MailItem item = side == 1 && response.inventory?.items != null
                        ? Array.Find(response.inventory.items, entry => entry != null && entry.slotIndex == i) : null;
                    bool parcel = side == 0 && i == 0 && response.stage == 2;
                    var cell = DLWObjectWindowUi.Button(surface.transform, "Slot_" + side + "_" + i, "", () => { },
                        new Vector2(x,y-.18f), new Vector2(x+.14f,y));
                    cell.interactable = parcel;
                    if (parcel)
                    {
                        parcelGesture = cell.gameObject.AddComponent<MailParcelGesture>();
                        parcelGesture.Pickup = pickup;
                    }
                    if (i >= capacity)
                    {
                        cell.image.color = new Color(.45f,.45f,.45f,1f);
                        DLWPhoneHudStyle.Icon(cell.image.rectTransform, i == capacity ? "unlocked" : "locked",
                            Color.gray, 26f, 0f, "Lock");
                    }
                    else if (parcel || item != null)
                    {
                        string path = parcel ? "DynastyLegacy/dlw_quest_oxygen_parts_v1" : item.iconResourcePath;
                        var icon = new GameObject("ItemIcon", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                        icon.rectTransform.SetParent(cell.transform, false);
                        DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.12f,.12f), new Vector2(.88f,.88f));
                        icon.texture = string.IsNullOrEmpty(path) ? null : global::DownloadedResources.Load<Texture2D>(path);
                        icon.enabled = icon.texture != null;
                        icon.raycastTarget = false;
                        if (parcel)
                        {
                            parcelGesture.SourceIcon = icon;
                            parcelGesture.DragLayer = panel;
                        }
                        if (icon.texture == null)
                            cell.GetComponentInChildren<TMP_Text>().text = item?.title ?? "";
                    }
                }
            }
            if (parcelGesture != null) parcelGesture.Destination = inventoryPanel;
        }

        private IEnumerator NewHomeAction(string operation, RectTransform panel, Button button, bool postOffice,
            Action<bool> statusReceived = null)
        {
            if (operation == "accept" && BlockCollectorQuestAcceptance()) yield break;
            bool syncOnly = operation == "status" && panel == null && button == null;
            if (!syncOnly) button.interactable = false;
            string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            string token = ProfileService.GetCurrentSessionToken();
            int requestedStage = NewHomeStage;
            if (syncOnly && (string.IsNullOrEmpty(character) || string.IsNullOrEmpty(token)))
            {
                statusReceived?.Invoke(false);
                yield break;
            }
            string url = BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                "/dynasty/world/characters/new-home");
            using var request = new UnityWebRequest(url, "POST");
            request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(
                new NewHomeRequest { characterId = character, action = operation })));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, token);
            request.timeout = 8;
            yield return request.SendWebRequest();
            if ((!syncOnly && (panel == null || button == null)) || character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                token != ProfileService.GetCurrentSessionToken()) yield break;
            NewHomeResponse response = null;
            if (!string.IsNullOrWhiteSpace(request.downloadHandler?.text))
            {
                try { response = JsonUtility.FromJson<NewHomeResponse>(request.downloadHandler.text); }
                catch (ArgumentException) { }
            }
            if (response?.error == CollectorQuestLocked) ShowCollectorQuestLock();
            ApplyNewHomeGiftResponse(response);
            bool received = response != null && response.success && CampaignKey != null;
            if (received && !syncOnly) DLWScrapPickupFeed.RefreshQuestItems();
            if (received && (NewHomeStage == requestedStage || response.stage >= NewHomeStage))
            {
                bool stageChanged = NewHomeStage != response.stage;
                PlayerPrefs.SetInt(CampaignKey + ".newHomeStage", response.stage);
                if (response.stage == 0) PlayerPrefs.DeleteKey(CampaignKey + ".mailRegistered");
                PlayerPrefs.Save();
                if (stageChanged && ui != null) ui.GetComponent<DLWQuestLogRuntime>()?.UpdateQuestCards();
            }
            if (syncOnly)
            {
                statusReceived?.Invoke(received);
                yield break;
            }
            if (response != null && response.success && response.stage < NewHomeStage)
            {
                button.interactable = true;
                yield break;
            }
            if (response == null || !response.success)
            {
                NoraOption(button, GameLocalization.Text("dlw.slums.quest.retry"),
                    () => StartCoroutine(NewHomeAction(operation, panel, button, postOffice)));
            }
            else
            {
                if (operation == "asya_training" && response.training?.piloting != null && response.training.navigation != null)
                {
                    button.interactable = true;
                    ShowAsyaSkillRewards(panel, button, response.training);
                    yield break;
                }
                if (operation == "workshop")
                {
                    panel.gameObject.SetActive(false);
                    Destroy(panel.gameObject);
                    PlayQuestSound();
                    ShowAsyaWorkshop();
                    yield break;
                }
                if (!postOffice && response.stage >= 7)
                {
                    var message = FindSlumsBespokeDialogueElement(panel, "Request")?.GetComponent<TMP_Text>();
                    if (message == null) yield break;
                    if (response.stage >= 9)
                    {
                        if (requestedStage < 9 && slumsStationWindow != null && embedded != null)
                            ShowSlumsConversation();
                        message.text = GameLocalization.Text("dlw.slums.home.ready");
                        NoraOption(button, GameLocalization.Text("dlw.slums.service.housing"), () =>
                        {
                            panel.gameObject.SetActive(false);
                            Destroy(panel.gameObject);
                            ShowPersonalHome();
                        });
                        button.interactable = true;
                        yield break;
                    }
                    float until = Time.unscaledTime + Mathf.Clamp(
                        (response.readyAt - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()) / 1000f, 0f, 60f);
                    NoraOption(button, GameLocalization.Text("dlw.slums.home.claim_home"),
                        () => StartCoroutine(NewHomeAction("claim_home", panel, button, false)),
                        response.stage == 8 ? ActiveQuestMarker : "");
                    while (panel != null && button != null)
                    {
                        int seconds = Mathf.CeilToInt(Mathf.Max(0f, until - Time.unscaledTime));
                        message.text = (response.stage == 7 ? GameLocalization.Text("dlw.slums.home.scrap_received") :
                            GameLocalization.Text("dlw.slums.home.claim_home")) + $"\n\n{seconds / 60:00}:{seconds % 60:00}";
                        button.interactable = response.stage == 8 && seconds == 0;
                        if (seconds == 0) yield break;
                        yield return new WaitForSecondsRealtime(.25f);
                    }
                    yield break;
                }
                string nextAction = postOffice ? (response.stage == 1 ? "prepare" : response.stage == 2 ? "pickup" : null) :
                    response.stage == 0 ? "accept" : response.stage == 3 ? "deliver" : null;
                if (postOffice && response.stage >= 2)
                {
                    FindSlumsBespokeDialogueElement(panel, "SpeakerPortrait")?.gameObject.SetActive(false);
                    FindSlumsBespokeDialogueElement(panel, "Speaker")?.gameObject.SetActive(false);
                    FindSlumsBespokeDialogueElement(panel, "Request")?.gameObject.SetActive(false);
                    panel.Find("QuestTitle").GetComponent<TMP_Text>().text = GameLocalization.Text("dlw.slums.home.mail_storage");
                    DLWMarketUi.SetAnchors(button.image.rectTransform, new Vector2(.32f,.08f), new Vector2(.68f,.20f));
                    RenderMailSlots(panel, response, button);
                }
                NoraOption(button, GameLocalization.Text(nextAction == "prepare" ? "dlw.slums.home.open_mail" : nextAction == "pickup" ? "dlw.slums.home.take_all" : nextAction == null ? "dlw.slums.ui.back" : "dlw.slums.home." + nextAction),
                    () =>
                    {
                        if (nextAction == null) Destroy(panel.gameObject);
                        else StartCoroutine(NewHomeAction(nextAction, panel, button, postOffice));
                    }, nextAction == "accept" ? "!" : nextAction != null ? ActiveQuestMarker : "");
                if (postOffice && response.stage >= 2 && CampaignKey != null)
                {
                    PlayerPrefs.SetInt(CampaignKey + ".mailRegistered", 1);
                    PlayerPrefs.Save();
                }
                if (!postOffice && response.stage >= 3)
                {
                    var text = FindSlumsBespokeDialogueElement(panel, "Request")?.GetComponent<TMP_Text>();
                    if (text != null)
                        text.text = GameLocalization.Text(response.stage == 3 ? "dlw.slums.home.rada_delivery" : "dlw.slums.home.rada_after_delivery");
                }
                if (operation != "status") PlayQuestSound();
            }
            button.interactable = true;
        }

        private bool IsNewSlumsQuest => CampaignProgress == 0 || CampaignProgress == FamilyStart;

        private static void SetStationPortrait(Image image, Step step)
        {
            image.sprite = ResolveStationPortrait(step);
            image.enabled = image.sprite != null;
            image.rectTransform.localScale = image.sprite != null && image.sprite.name == "dlw_npc_sem_kel_slums_v1"
                ? new Vector3(.91f, .91f, 1f) : Vector3.one;
        }

        private static Sprite ResolveStationPortrait(Step step)
        {
            string npcPortrait=step.npcId switch
            {
                "oren-valt"=>"DynastyLegacy/dlw_npc_oren_valt_slums_v1",
                "lina-voss"=>"DynastyLegacy/dlw_npc_lina_voss_slums_v1",
                "kerem-var"=>"DynastyLegacy/dlw_npc_kerem_var_slums_v1",
                "illar-vek"=>"DynastyLegacy/dlw_npc_illar_vek_slums_v1",
                _=>null
            };
            if(npcPortrait!=null)return global::DownloadedResources.Load<Sprite>(npcPortrait);
            string customPortrait = step.station switch
            {
                "SlumsHive01" when step.portrait == "female_11" => "DynastyLegacy/dlw_npc_rada_kel_slums_v1",
                "SlumsHive02" when step.portrait == "male_16" => "DynastyLegacy/dlw_npc_sem_kel_slums_v1",
                AsyaWorkshopStationId when step.portrait == "female_12" => "DynastyLegacy/dlw_npc_asya_kel_slums_v2",
                DLWSpyContracts.GuildStationId => "DynastyLegacy/dlw_npc_lev_ordan_v1",
                OldSignSellerStation => "DynastyLegacy/dlw_npc_mira_sevin_v1",
                _ => null
            };
            if (customPortrait != null && global::DownloadedResources.Load<Sprite>(customPortrait) is Sprite sprite) return sprite;
            return string.IsNullOrEmpty(step.portrait) ? null : ProfileAvatarBuilderCatalog.GetPortraitSprite(step.portrait);
        }

        private void SetSlumsSpeaker(Step step)
        {
            string nameKey = step.station switch
            {
                "SlumsHive01" => "dlw.slums.ui.rada",
                "SlumsHive02" => "dlw.slums.ui.sem",
                "SlumsHive03" => "dlw.slums.ui.asya",
                "SpyGuildStation" => "dlw.slums.ui.lev",
                "ThievesGuildStation" => "dlw.slums.ui.mira",
                _ => null
            };
            string roleKey = step.station switch
            {
                "SpyGuildStation" => "dlw.slums.ui.spy_role",
                "ThievesGuildStation" => "dlw.slums.ui.thief_role",
                _ => "dlw.slums.ui.owner"
            };
            speakerName.text = nameKey == null ? step.name : GameLocalization.Text(nameKey);
            speakerRole.text = GameLocalization.Text(roleKey);
        }

        private void RefreshSlumsContactIdentity()
        {
            if (slumsStationStep == null || portrait == null || speakerName == null || speakerRole == null) return;
            SetSlumsSpeaker(slumsStationStep);
            SetStationPortrait(portrait, slumsStationStep);
            if (slumsContactWindow != null && slumsContactWindow.Find("Title")?.GetComponent<TMP_Text>() is TMP_Text title)
                title.text = slumsStationStep.station == "SlumsHive01"
                    ? GameLocalization.Text("dlw.slums.ui.warm") : speakerName.text;
        }

        private int slumsJobsRequest;

        private void AddSpyGuildReputation(RectTransform card)
        {
            var row = new GameObject("SpyGuildReputationRow", typeof(RectTransform), typeof(HorizontalLayoutGroup))
                .GetComponent<HorizontalLayoutGroup>();
            row.transform.SetParent(card, false);
            DLWMarketUi.SetAnchors((RectTransform)row.transform, new Vector2(.08f,.025f), new Vector2(.92f,.11f));
            row.childAlignment = TextAnchor.MiddleCenter;
            row.spacing = 10f;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;

            var icon = new GameObject("SpyGuildEmblem", typeof(RectTransform), typeof(Image), typeof(LayoutElement))
                .GetComponent<Image>();
            icon.transform.SetParent(row.transform, false);
            var iconLayout = icon.GetComponent<LayoutElement>();
            iconLayout.preferredWidth = iconLayout.preferredHeight = 60f;
            icon.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_spy_guild_reputation_emblem");
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var label = DLWObjectWindowUi.Label(row.transform, "SpyGuildReputation", "", 29f, Vector2.zero, Vector2.one);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.enableAutoSizing = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.richText = true;
            StartCoroutine(UpdateReputation());

            IEnumerator UpdateReputation()
            {
                var interval = new WaitForSecondsRealtime(.5f);
                while (label != null)
                {
                    int? points = DLWSpyContracts.GuildReputation;
                    string value = points > 0 ? $"<color=#71E68C>+{points}</color>" :
                        points < 0 ? $"<color=#FF7676>{points}</color>" : points?.ToString() ?? "—";
                    label.text = value;
                    yield return interval;
                }
            }
        }

        private void ShowSlumsConversation()
        {
            if(slumsStationStep?.station=="SpyGuildStation" && !DLWSpyContracts.IntroCompleted)
            {ShowLockedGuildSpeaker(slumsStationWindow,false);return;}
            SelectRadaHubCategory(0);
            if (slumsStationStep?.station == OldSignSellerStation)
            {
                ++slumsJobsRequest;
                ShowQuietDrainMiraConversation();
                return;
            }
            if (slumsContactWindow != null)
            {
                slumsContactWindow.gameObject.SetActive(true);
            }
            slumsJobsRequest++;
            if (CampaignProgress == FamilyStart && slumsStationStep.station == "SlumsHive01" &&
                PlayerPrefs.GetInt(CampaignKey + ".introResultSeen", 0) == 0)
                ShowSlumsIntroCompleted();
            if (FamilyDone && slumsStationStep.station == "SlumsHive01" &&
                PlayerPrefs.GetInt(CampaignKey + ".familyResultSeen", 0) == 0)
                ShowSlumsIntroCompleted(family: true);

            LayoutSlumsAnswers();
            RefreshSlumsContactIdentity();
            dialogue.text = slumsStationStep.station switch
            {
                "SlumsHive01" => GameLocalization.Text("dlw.slums.ui.greet1"),
                "SlumsHive02" => GameLocalization.Text("dlw.slums.ui.greet2"),
                "SlumsHive03" => GameLocalization.Text("dlw.slums.ui.greet3"),
                _ => GameLocalization.Text("dlw.slums.ui.greet4")
            };
            NoraOption(truth, GameLocalization.Text("dlw.slums.ui.place"), () =>
            {
                dialogue.text = SlumsStationLore(slumsStationStep.station);
                truth.gameObject.SetActive(false);
                lie.gameObject.SetActive(false);
                NoraOption(next, GameLocalization.Text("dlw.slums.ui.back"), ShowSlumsConversation);
            }, "?");
            string family = slumsStationStep.station switch
            {
                "SlumsHive01" => GameLocalization.Text("dlw.slums.ui.family1"),
                "SlumsHive02" => GameLocalization.Text("dlw.slums.ui.family2"),
                "SlumsHive03" => GameLocalization.Text("dlw.slums.ui.family3"),
                _ => null
            };
            lie.gameObject.SetActive(family != null);
            if (family != null)
                NoraOption(lie, GameLocalization.Text("dlw.slums.ui.kin"), () =>
                {
                    dialogue.text = family;
                    truth.gameObject.SetActive(false);
                    lie.gameObject.SetActive(false);
                    NoraOption(next, GameLocalization.Text("dlw.slums.ui.back"), ShowSlumsConversation);
                }, "?");
            NoraOption(next, GameLocalization.Text("dlw.slums.ui.jobs"), ShowSlumsJobs,
                SlumsQuestMarker(slumsStationStep.station));
            if (slumsStationStep.station == "SlumsHive01" && FamilyDone && NewHomeStage == 3)
                NoraOption(lie, GameLocalization.Text("dlw.slums.home.deliver"), ShowNewHomeDiscussion, ActiveQuestMarker);
            if (slumsStationStep.station == "SlumsHive03" && FamilyDone && NewHomeStage == 4)
                NoraOption(lie, GameLocalization.Text("dlw.slums.home.asya_topic"), ShowAsyaIntroduction, ActiveQuestMarker);
            if (slumsStationStep.station == "SlumsHive01" && NewHomeStage == 6)
                NoraOption(lie, GameLocalization.Text("dlw.slums.home.scrap_delivery"), () => ShowHomeHandoff(false), ActiveQuestMarker);
            if (slumsStationStep.station == "SlumsHive03" && NewHomeStage == 7)
                NoraOption(lie, GameLocalization.Text("dlw.slums.home.return_ship"), () => ShowHomeHandoff(true), ActiveQuestMarker);
            FitSlumsConversationButtons();
            if(slumsStationStep.station=="SlumsHive01")
            {
                next.gameObject.SetActive(false); // Quests are reached through the permanent edge tab.
                truth.GetComponentInParent<DLWRadaMobileDialogue>()?.ApplyChoices();
            }
        }

        private void FitSlumsConversationButtons()
        {
            if (slumsStationStep?.station == "SlumsHive01") { ApplyRadaMobileDialogue(); return; }
            if (window != null && window.GetComponent<DLWSlumsDialogueStandard>() is DLWSlumsDialogueStandard standard)
            { standard.RefreshPresentation(); return; }
            foreach (Button button in new[] { truth, lie, next })
            {
                if (!button.gameObject.activeSelf) continue;

                RectTransform rect = button.image.rectTransform;
                float parentWidth = ((RectTransform)rect.parent).rect.width;
                if (parentWidth <= 0f) continue;

                var label = button.GetComponentInChildren<TMP_Text>(true);
                // Slums badges sit outside the button, so the caption can use its full width.
                DLWMarketUi.SetAnchors(label.rectTransform, Vector2.zero, Vector2.one);
                label.enableAutoSizing = false;
                label.fontSize = label.fontSizeMax = 34f;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Ellipsis;
                var badge = button.transform.Find("AnswerMarker")?.GetComponent<TMP_Text>();

                float captionWidth = label.GetPreferredValues(label.text, float.PositiveInfinity, float.PositiveInfinity).x;
                float markerMargin = badge != null && badge.gameObject.activeSelf ? AnswerMarkerGutter : 0f;
                float maxWidth = Mathf.Max(1f, parentWidth * .91f - 2f * markerMargin);
                float preferredWidth = Mathf.Max(168f, captionWidth + label.margin.x + label.margin.z + 44f);
                float width = Mathf.Min(maxWidth, preferredWidth);
                label.fontSizeMin = 24f;
                label.enableAutoSizing = preferredWidth > maxWidth;
                float halfWidth = width / parentWidth * .5f;
                DLWMarketUi.SetAnchors(rect,
                    new Vector2(.5f - halfWidth, rect.anchorMin.y),
                    new Vector2(.5f + halfWidth, rect.anchorMax.y));
            }
        }

        private void BindSlumsWorkHandoffMarker(RectTransform target, string station, Func<bool> nearby, Action visit)
        {
            DLWObjectActionRuntime.TryBindStoryQuest(target, "ActiveStationWork",
                () => nearby() && IsCurrentSlumsWorkTarget(station), visit,
                description: GameLocalization.Text("dlw.slums.work.handoff"),
                markerColor: DLWObjectActionRuntime.WorkMarkerColor);
        }

        private string SlumsQuestMarker(string station)
        {
            if (station == OldSignStation) return OldSignStage == 0 ? "!" : ActiveQuestMarker;
            if (station == AsyaWorkshopStationId && AsyaRangeStage is >= 0 and <= 2)
                return AsyaRangeStage == 0 ? "!" : ActiveQuestMarker;
            if (station == DLWSpyContracts.GuildStationId && DLWSpyContracts.CourierTurnInAtLev) return ActiveWorkMarker;
            if (station == "SpyGuildStation" && DLWSpyContracts.ScanQuestAtLev)
                return DLWSpyContracts.ScanQuestAvailable ? "!" : ActiveQuestMarker;
            string spyQuest = DLWSpyContracts.IntroQuestMarker(station);
            if (spyQuest.Length != 0) return spyQuest == "!" ? spyQuest : ActiveQuestMarker;
            if (station == "SpyGuildStation" && WarmCircuitFlightSkill != null) return ActiveQuestMarker;
            if (station == BlindBeaconStationId && ActiveLogisticsSeconds > 0)
                return ActiveQuestMarker;
            string logistics = SemLogisticsMarker(station);
            if ((NewHomeDestination == station && NewHomeGiftStage<3) || (FirstStepPending && station == "SlumsHive01"))
                return ActiveQuestMarker;
            if (logistics == ActiveQuestMarker) return logistics;
            if (CanOfferNewHome(station)) return "!";
            if(station=="SlumsHive01" && SlumsProgress>0 && SlumsProgress<FamilyStart)return ActiveQuestMarker;
            if (CampaignStep?.station == station) return IsNewSlumsQuest ? "!" : ActiveQuestMarker;
            return !string.IsNullOrEmpty(logistics) ? logistics :
                IsCurrentSlumsWorkTarget(station) ? ActiveWorkMarker : "";
        }

        [Serializable] private sealed class SlumsReputationResponse
        {
            public long questResetRevision;
            public bool success;
            public string characterId;
            public int points;
        }

        private static int slumsReputationRequest, lastAppliedSlumsReputationRequest;

        internal static IEnumerator FetchSlumsReputation(Action<string> completed, Action<int> pointsReceived = null)
        {
            string label = GameLocalization.Text("dlw.slums.reputation");
            string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            string token = ProfileService.GetCurrentSessionToken();
            if (string.IsNullOrEmpty(character) || string.IsNullOrEmpty(token))
            {
                completed(label + " · —");
                yield break;
            }
            int requestId = ++slumsReputationRequest;
            string path = "/dynasty/world/characters/slums-reputation?characterId=" + UnityWebRequest.EscapeURL(character);
            using var request = UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path));
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, token);
            request.timeout = 8;
            yield return request.SendWebRequest();
            if (character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                token != ProfileService.GetCurrentSessionToken()) yield break;

            SlumsReputationResponse response = null;
            if (!BackendEndpoints.RequestFailed(request))
            {
                try { response = JsonUtility.FromJson<SlumsReputationResponse>(request.downloadHandler.text); }
                catch (ArgumentException) { }
            }
            if (response?.success != true || response.characterId != character)
            {
                completed(label + " · —");
                yield break;
            }
            ApplySemQuestReset(response.questResetRevision);
            int points = response.points;
            pointsReceived?.Invoke(points);
            if (requestId >= lastAppliedSlumsReputationRequest)
            {
                lastAppliedSlumsReputationRequest = requestId;
                DLWScrapPickupFeed.ObserveReputation("slums", points, label, SlumsReputationIconPath);
            }
            string value = points > 0 ? $"<color=#71E68C>+{points}</color>" :
                points < 0 ? $"<color=#FF7676>{points}</color>" : "0";
            completed(label + " · " + value);
        }

        private void ShowSlumsWorkWindow(string stationOverride = null, bool openBoard = false, bool openProfessions = false)
        {
            if (slumsStationWindow == null || slumsStationWindow.Find("WorkWindow") != null) return;
            string station = stationOverride ?? slumsStationStep?.station;
            RectTransform menu = null;
            menu = StationSection(slumsStationWindow, "WorkWindow",
                GameLocalization.Text("dlw.slums.station.work_professions"), () => ClosePage(menu));
            bool guild = station == DLWSpyContracts.GuildStationId;
            var workCard = DLWObjectWindowUi.StationMenuCard(menu, "Work", GameLocalization.Text("dlw.slums.ui.work"),
                null, guild ? DLWSpyContracts.WorkIconKey : "work-available", OpenWork, .615f,.84f);
            DLWObjectActionRuntime.BindWorkTab(workCard,
                () => HasStationWork(station) || DLWSpyContracts.HasStationWork(station),
                () => HasDailyStationWork(station) || DLWSpyContracts.HasDailyStationWork(station),
                guild ? DLWSpyContracts.WorkIconKey : "work-available", preserveLayout: true);
            DLWObjectWindowUi.StationMenuCard(menu, "Contracts", GameLocalization.Text("dlw.wallet.contracts"),
                null, "contract", OpenContracts, .355f,.58f);
            DLWObjectWindowUi.StationMenuCard(menu, "Professions", GameLocalization.Text("dlw.professions.title"),
                null, "professions", OpenProfessions, .095f,.32f);
            if (openBoard) OpenWork();
            else if (openProfessions) OpenProfessions();

            void OpenWork()
            {
                if (station == AsyaWorkshopStationId)
                {
                    OpenAsyaFieldRepair(menu);
                    return;
                }
                if (!DLWSpyContracts.TryOpenStationWork(station, menu, ConfigureStationSection))
                    OpenSlumsWorkBoard(menu, station);
            }

            void OpenContracts()
            {
                RectTransform contracts = OpenSection("StationContracts", "dlw.wallet.contracts");
                if (contracts == null) return;
                var message = DLWObjectWindowUi.Label(contracts, "ContractsStatus",
                    GameLocalization.Text("dlw.slums.ui.contracts_empty"), 36f,
                    new Vector2(.10f,.32f), new Vector2(.90f,.68f));
                message.alignment = TextAlignmentOptions.Center;
            }

            void OpenProfessions()
            {
                RectTransform page = OpenSection("StationProfessions", "dlw.professions.title");
                if (page == null) return;
                if (station == AsyaWorkshopStationId)
                {
                    AddMiranProfessionCard(page, "processing", "factory", .49f,.84f);
                    AddMiranProfessionCard(page, "mechanics", "wrench", .095f,.445f);
                    return;
                }
                EmbedProfessions(page);
            }

            void AddMiranProfessionCard(RectTransform page, string skillId, string fallbackIcon, float bottom, float top)
            {
                var card = DLWObjectWindowUi.StationMenuCard(page, skillId, GameLocalization.Text("dlw.professions.skill." + skillId),
                    GameLocalization.Text("dlw.slums.miran." + skillId), fallbackIcon,
                    () => ShowMiranUnlock(page, skillId), bottom, top);
                if (MiranJournalStage(skillId) is >= 1 and <= 3)
                {
                    var marker = DLWMarketUi.CreateImage(card.transform, "ActiveQuest", Color.white);
                    marker.sprite = DLWPhoneHudStyle.GetIcon("quest-active");
                    marker.preserveAspect = true;
                    marker.raycastTarget = false;
                    DLWMarketUi.SetAnchors(marker.rectTransform, new Vector2(.87f,.28f), new Vector2(.96f,.73f));
                }
                var icon = card.transform.Find("PhoneHudIcon")?.GetComponent<Image>();
                var sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/SkillIcons/" + skillId);
                if (icon == null || sprite == null) return;
                icon.sprite = sprite;
                icon.color = Color.white;
                DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.025f,.025f), new Vector2(.255f,.975f));
                var title = card.GetComponentInChildren<TMP_Text>();
                DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(.28f,.48f), new Vector2(.84f,.88f));
                if (card.transform.Find("Description") is RectTransform description)
                    DLWMarketUi.SetAnchors(description, new Vector2(.28f,.10f), new Vector2(.84f,.48f));
            }

            void EmbedProfessions(RectTransform page)
            {
                var body = new GameObject("ProfessionsBody", typeof(RectTransform)).GetComponent<RectTransform>();
                body.SetParent(page, false);
                DLWMarketUi.SetAnchors(body, new Vector2(.025f,.035f), new Vector2(.975f,.86f));
                DLWProfessionsPanel.Create(body, embedded: true).Show();
            }

            RectTransform OpenSection(string name, string title)
            {
                if (menu.Find(name) != null) return null;
                RectTransform page = null;
                page = StationSection(menu, name, GameLocalization.Text(title), () => ClosePage(page));
                return page;
            }

            void ClosePage(RectTransform page)
            {
                page.gameObject.SetActive(false);
                Destroy(page.gameObject);
            }
        }

        private void OpenSlumsWorkBoard(RectTransform menu, string station)
        {
            if (menu.Find("StationWorkBoard") != null) return;
            RectTransform panel = null;
            void CloseWork()
            {
                panel.gameObject.SetActive(false);
                Destroy(panel.gameObject);
            }
            panel = StationSection(menu, "StationWorkBoard", GameLocalization.Text("dlw.slums.ui.work"), CloseWork);
            var workPage = new GameObject("WorkPage", typeof(RectTransform)).GetComponent<RectTransform>();
            workPage.SetParent(panel, false);
            DLWMarketUi.SetAnchors(workPage, new Vector2(0f,.06f), new Vector2(1f,.78f));
            var message = DLWObjectWindowUi.Label(workPage, "WorkStatus",
                GameLocalization.Text("dlw.home.activity.loading"), 36f,
                new Vector2(.12f,.47f), new Vector2(.88f,.66f));
            message.alignment = TextAlignmentOptions.Center;
            var reputation = AddSlumsReputationLabel(panel, 28f, new Vector2(.12f,.79f),
                new Vector2(.88f,.865f), TextAnchor.MiddleCenter);
            StartCoroutine(FetchSlumsReputation(value => { if (reputation != null) reputation.text = value; }));

            int loadRevision = 0;
            void ClearWorkContent()
            {
                for (int i = workPage.childCount - 1; i >= 0; i--)
                {
                    Transform child = workPage.GetChild(i);
                    if (child == message.transform) continue;
                    child.gameObject.SetActive(false);
                    Destroy(child.gameObject);
                }
            }

            void LoadWork()
            {
                StartCoroutine(Load());
                IEnumerator Load()
                {
                    int revision = ++loadRevision;
                    ClearWorkContent();
                    message.gameObject.SetActive(true);
                    message.text = GameLocalization.Text("dlw.home.activity.loading");
                    string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                    string token = ProfileService.GetCurrentSessionToken();
                    SlumsWorkResponse response = null;
                    if (!string.IsNullOrEmpty(character) && !string.IsNullOrEmpty(token))
                        yield return SendSlumsWorkRequest(character, token, "status", null, result => response = result);
                    if (panel == null || !panel.gameObject.activeInHierarchy || revision != loadRevision ||
                        character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                        token != ProfileService.GetCurrentSessionToken()) yield break;
                    if (response?.success == true) ApplySlumsWorkStatus(character, token, response);
                    RenderWork(response);
                }
            }

            void RenderWork(SlumsWorkResponse response)
            {
                if (panel == null || !panel.gameObject.activeInHierarchy) return;
                ClearWorkContent();
                bool repeatable = response?.success == true && response.unlocked;
                if (response?.success != true)
                {
                    message.gameObject.SetActive(true);
                    message.text = GameLocalization.Text("dlw.slums.work.offline");
                    var retry = CompactWorkButton(workPage, "RetryWork", GameLocalization.Text("dlw.slums.quest.retry"),
                        LoadWork, .5f, .27f, .22f);
                    retry.interactable = true;
                    return;
                }

                if (repeatable && station == "SlumsHive02")
                {
                    RenderOffers(response);
                    return;
                }

                if (repeatable && response.pendingReward != null)
                {
                    string rewardWorkId = response.pendingReward.workId;
                    message.gameObject.SetActive(true);
                    message.text = GameLocalization.Text("dlw.slums.work.completed");
                    CompactWorkButton(workPage, "OpenPendingReward", GameLocalization.Text("dlw.slums.work.claim"),
                        () => ShowSlumsWorkReward(panel, rewardWorkId, response, LoadWork), .5f, .26f, .40f);
                    return;
                }

                if (repeatable && response.active != null)
                {
                    RenderActive(response);
                    return;
                }

                message.gameObject.SetActive(true);
                message.text = GameLocalization.Text(repeatable ? "dlw.slums.work.return_sem" : "dlw.slums.work.locked");
            }

            void RenderOffers(SlumsWorkResponse response)
            {
                message.gameObject.SetActive(false);
                SlumsWorkOffer[] offers = response.offers;
                if (offers == null || offers.Length == 0)
                {
                    // Older servers omit the catalog while a run or the shared cooldown is active.
                    offers = new[]
                    {
                        new SlumsWorkOffer { workId = "timed_shift", cooldownRemainingSeconds = response.cooldownRemainingSeconds },
                        new SlumsWorkOffer { workId = "return_run", cooldownRemainingSeconds = response.cooldownRemainingSeconds }
                    };
                }
                for (int i = 0; i < offers.Length; i++)
                {
                    SlumsWorkOffer offer = offers[i];
                    double readyAt = Time.realtimeSinceStartupAsDouble + offer.cooldownRemainingSeconds;
                    AddOfferRow(offer, .72f - i * .25f, response, readyAt);
                }
            }

            int RemainingUntil(double deadline) =>
                Mathf.Max(0, Mathf.CeilToInt((float)(deadline - Time.realtimeSinceStartupAsDouble)));

            string WorkTime(int seconds) => $"{seconds / 60}:{seconds % 60:00}";

            void AddOfferRow(SlumsWorkOffer offer, float bottom, SlumsWorkResponse response, double readyAt)
            {
                string id = SlumsWorkId(offer);
                var surface = new GameObject("Offer_" + id, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                surface.transform.SetParent(workPage, false);
                DLWMarketUi.SetAnchors(surface.rectTransform, new Vector2(.045f,bottom), new Vector2(.955f,bottom + .20f));
                DLWPhoneHudStyle.GlassPanel(surface, 20f);
                var title = DLWObjectWindowUi.Label(surface.transform, "Title", SlumsWorkTitle(id), 32f,
                    new Vector2(.04f,.10f), new Vector2(.37f,.90f));
                title.alignment = TextAlignmentOptions.MidlineLeft;
                title.fontStyle = FontStyles.Bold;
                bool isActive = response.active != null && SlumsWorkId(response.active) == id;
                bool isPending = response.pendingReward?.workId == id;
                bool onCooldown = offer.cooldownRemainingSeconds > 0 && !isActive && !isPending;
                if (isActive || isPending)
                {
                    DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(.04f,.46f), new Vector2(.37f,.96f));
                    var state = DLWObjectWindowUi.Label(surface.transform, "State", "", 26f,
                        new Vector2(.04f,.06f), new Vector2(.37f,.45f));
                    state.alignment = TextAlignmentOptions.MidlineLeft;
                    StartCoroutine(UpdateRow());
                    IEnumerator UpdateRow()
                    {
                        while (state != null && surface.gameObject.activeSelf && panel != null && panel.gameObject.activeInHierarchy)
                        {
                            int seconds = ActiveSlumsWorkSeconds;
                            state.text = isPending ? GameLocalization.Text("dlw.slums.work.completed") :
                                !response.active.timed ? GameLocalization.Text("dlw.slums.work.in_progress") :
                                GameLocalization.Format("dlw.slums.work.timer", WorkTime(seconds));
                            if (isPending || !response.active.timed) yield break;
                            if (seconds == 0)
                            {
                                LoadWork();
                                yield break;
                            }
                            yield return new WaitForSecondsRealtime(.25f);
                        }
                    }
                }
                SlumsWorkReward reward = offer.@base ?? offer.reward ?? DefaultSlumsWorkReward(id, false);
                int dailyBonus = DailyBonusForOffer(offer, response);
                AddWorkRowRewards(surface.rectTransform, reward);
                Button view = CompactWorkButton(surface.rectTransform, "View",
                    onCooldown ? WorkTime(RemainingUntil(readyAt)) : GameLocalization.Text("dlw.slums.work.view"),
                    () =>
                    {
                        if (isPending) ShowSlumsWorkReward(panel, id, response, LoadWork);
                        else ShowOfferDetails(offer, response, readyAt, isActive);
                    }, .97f, .18f, .22f, .64f, alignRight: true);
                if (onCooldown)
                {
                    foreach (TMP_Text text in surface.GetComponentsInChildren<TMP_Text>())
                        text.color = new Color(.62f,.66f,.71f);
                    StartCoroutine(UpdateViewCountdown(view.GetComponentInChildren<TMP_Text>(true)));
                }
                if (dailyBonus > 0)
                {
                    var star = DLWPhoneHudStyle.Icon(view.image.rectTransform, "reward-star", new Color(1f,.78f,.30f), 30f, 0f, "DailyBonusStar");
                    star.rectTransform.anchorMin = star.rectTransform.anchorMax = new Vector2(0f,.5f);
                    star.rectTransform.sizeDelta = new Vector2(30f,30f);
                    star.rectTransform.anchoredPosition = new Vector2(-38f,0f);
                    star.preserveAspect = true;
                    star.raycastTarget = false;
                }

                IEnumerator UpdateViewCountdown(TMP_Text caption)
                {
                    while (caption != null && surface.gameObject.activeSelf && panel != null && panel.gameObject.activeInHierarchy)
                    {
                        int seconds = RemainingUntil(readyAt);
                        if (seconds == 0)
                        {
                            LoadWork();
                            yield break;
                        }
                        caption.text = WorkTime(seconds);
                        yield return new WaitForSecondsRealtime(.25f);
                    }
                }
            }

            void ShowOfferDetails(SlumsWorkOffer offer, SlumsWorkResponse response, double readyAt, bool isActive)
            {
                if (panel == null || panel.Find("OfferDetails") != null) return;
                string id = SlumsWorkId(offer);
                RectTransform details = null;
                void CloseDetails()
                {
                    details.gameObject.SetActive(false);
                    Destroy(details.gameObject);
                }
                details = StationSection(panel, "OfferDetails", SlumsWorkTitle(id), CloseDetails);
                var description = DLWObjectWindowUi.Label(details, "Description", SlumsWorkDescription(id), 38f,
                    new Vector2(.09f,.54f), new Vector2(.91f,.84f));
                description.alignment = TextAlignmentOptions.Center;
                description.textWrappingMode = TextWrappingModes.Normal;
                description.fontSizeMin = 27f;
                SlumsWorkReward reward = offer.@base ?? offer.reward ?? DefaultSlumsWorkReward(id, false);
                AddDetailedWorkRewards(details, reward);
                int dailyBonus = DailyBonusForOffer(offer, response);
                if (dailyBonus > 0) AddDailyWorkBonus(details, dailyBonus, .19f, .26f);
                var notice = DLWObjectWindowUi.Label(details, "Notice", "", 27f,
                    new Vector2(.09f,.13f), new Vector2(.91f,.19f));
                notice.alignment = TextAlignmentOptions.Center;
                if (isActive)
                {
                    description.text = SlumsWorkActiveText(response.active);
                    string target = CurrentSlumsWorkTarget;
                    if (!string.IsNullOrEmpty(target) && !IsCurrentSlumsWorkTarget(station))
                        CompactWorkButton(details, "Route", GameLocalization.Text("dlw.slums.work.route"), () =>
                        {
                            CloseWork();
                            LeaveDialogue();
                            NavigateToSlumsWorkTarget(target);
                        }, .5f, .018f, .46f);
                    StartCoroutine(UpdateActiveDetail());
                    IEnumerator UpdateActiveDetail()
                    {
                        while (details != null && details.gameObject.activeInHierarchy &&
                            HasCurrentSlumsWorkStatus && slumsWorkStatus.active != null &&
                            SlumsWorkId(slumsWorkStatus.active) == id)
                        {
                            description.text = SlumsWorkActiveText(slumsWorkStatus.active);
                            if (response.active.timed && ActiveSlumsWorkSeconds == 0) break;
                            yield return new WaitForSecondsRealtime(.25f);
                        }
                        if (details != null && details.gameObject.activeInHierarchy) CloseDetails();
                    }
                    return;
                }

                bool busy = response.active != null || response.pendingReward != null;
                int cooldown = RemainingUntil(readyAt);
                string acceptCaption = GameLocalization.Text("dlw.slums.work.accept");
                Button accept = null;
                accept = CompactWorkButton(details, "Accept",
                    cooldown > 0 ? WorkTime(cooldown) : acceptCaption,
                    () => StartCoroutine(AcceptWork(offer, details, accept, notice, CloseDetails)), .5f, .018f, .46f,
                    fontSize: 42f, minimumWidth: 220f);
                var acceptLabel = accept.GetComponentInChildren<TMP_Text>(true);
                acceptLabel.fontStyle = FontStyles.Bold;
                acceptLabel.color = new Color(1f,.78f,.30f);
                accept.interactable = !busy && cooldown == 0;
                if (busy)
                    notice.text = GameLocalization.Text("dlw.slums.work.finish_current");
                if (cooldown > 0)
                    StartCoroutine(UpdateCooldown());

                IEnumerator UpdateCooldown()
                {
                    while (details != null && details.gameObject.activeInHierarchy)
                    {
                        int seconds = RemainingUntil(readyAt);
                        acceptLabel.text = seconds > 0 ? WorkTime(seconds) : acceptCaption;
                        if (seconds == 0)
                        {
                            accept.interactable = !busy;
                            yield break;
                        }
                        yield return new WaitForSecondsRealtime(.25f);
                    }
                }
            }

            IEnumerator AcceptWork(SlumsWorkOffer offer, RectTransform details, Button accept, TMP_Text notice, Action closeDetails)
            {
                accept.interactable = false;
                notice.text = GameLocalization.Text("dlw.home.activity.loading");
                string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                string token = ProfileService.GetCurrentSessionToken();
                SlumsWorkResponse response = null;
                yield return SendSlumsWorkRequest(character, token, "accept",
                    new SlumsWorkRequest { workId = SlumsWorkId(offer) }, result => response = result);
                if (panel == null || !panel.gameObject.activeInHierarchy ||
                    character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                    token != ProfileService.GetCurrentSessionToken()) yield break;
                if (response?.success == true)
                {
                    if (details != null && details.gameObject.activeSelf) closeDetails();
                    ApplySlumsWorkStatus(character, token, response);
                    if (response.active != null)
                    {
                        if (SlumsWorkId(response.active) == "timed_shift") PlayWorkCargoSound();
                        else PlayQuestSound();
                    }
                    RenderWork(response);
                }
                else if (details != null && details.gameObject.activeInHierarchy)
                {
                    notice.text = SlumsWorkError(response?.error);
                    accept.interactable = true;
                }
            }

            void RenderActive(SlumsWorkResponse response)
            {
                message.gameObject.SetActive(false);
                SlumsWorkActive active = response.active;
                string id = SlumsWorkId(active);
                var surface = new GameObject("ActiveWork", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                surface.transform.SetParent(workPage, false);
                DLWMarketUi.SetAnchors(surface.rectTransform, new Vector2(.12f,.055f), new Vector2(.88f,.65f));
                DLWPhoneHudStyle.GlassPanel(surface, 22f);
                var title = DLWObjectWindowUi.Label(surface.transform, "Title", SlumsWorkTitle(id), 34f,
                    new Vector2(.04f,.79f), new Vector2(.96f,.96f));
                title.alignment = TextAlignmentOptions.Center;
                title.fontStyle = FontStyles.Bold;
                var detail = DLWObjectWindowUi.Label(surface.transform, "Detail", SlumsWorkActiveText(active), 29f,
                    new Vector2(.06f,.35f), new Vector2(.94f,.78f));
                detail.alignment = TextAlignmentOptions.Center;
                detail.textWrappingMode = TextWrappingModes.Normal;
                if (active.timed) StartCoroutine(UpdateActiveTimer());
                string target = CurrentSlumsWorkTarget;
                if (!IsCurrentSlumsWorkTarget(station) && !string.IsNullOrEmpty(target))
                    CompactWorkButton(surface.rectTransform, "ActiveAction", GameLocalization.Text("dlw.slums.work.route"), () =>
                    {
                        CloseWork();
                        LeaveDialogue();
                        NavigateToSlumsWorkTarget(target);
                    }, .5f, .12f, .30f);

                IEnumerator UpdateActiveTimer()
                {
                    while (surface != null && surface.gameObject.activeInHierarchy && ActiveSlumsWorkSeconds > 0)
                    {
                        detail.text = SlumsWorkActiveText(active);
                        yield return new WaitForSecondsRealtime(.25f);
                    }
                    if (surface != null && surface.gameObject.activeInHierarchy) LoadWork();
                }
            }

            LoadWork();
        }

        internal static Button CompactWorkButton(RectTransform parent, string name, string caption,
            UnityEngine.Events.UnityAction action, float centerX, float centerY, float width, float height = .12f,
            bool alignRight = false, float fontSize = 30f, float minimumWidth = 160f)
        {
            float half = Mathf.Clamp(width, .18f, .62f) * .5f;
            float left = alignRight ? centerX - 2f * half : centerX - half;
            float right = alignRight ? centerX : centerX + half;
            var button = DLWObjectWindowUi.Button(parent, name, caption, action,
                new Vector2(left,centerY), new Vector2(right,centerY+height));
            DLWPhoneHudStyle.StationButton(button);
            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.enableAutoSizing = true;
                label.fontSizeMin = fontSize - 8f;
                label.fontSizeMax = fontSize;
                if (parent.rect.width > 0f)
                {
                    label.fontSize = label.fontSizeMax;
                    float preferred = label.GetPreferredValues(caption, float.PositiveInfinity, float.PositiveInfinity).x;
                    half = Mathf.Min(half, Mathf.Max(minimumWidth, preferred + 64f) / (2f * parent.rect.width));
                    left = alignRight ? centerX - 2f * half : centerX - half;
                    right = alignRight ? centerX : centerX + half;
                    DLWMarketUi.SetAnchors(button.image.rectTransform, new Vector2(left,centerY),
                        new Vector2(right,centerY+height));
                }
            }
            return button;
        }

        private static bool IsEmptyReturnWork(string id) => id == "return_run" || id == "empty-return" || id == "empty_containers";

        private static string SlumsWorkTitle(string id) => GameLocalization.Text(
            IsEmptyReturnWork(id) ? "dlw.slums.work.empty.title" : "dlw.slums.work.shift.title");

        private static string SlumsWorkDescription(string id) => GameLocalization.Text(
            IsEmptyReturnWork(id) ? "dlw.slums.work.empty.description" : "dlw.slums.work.shift.description");

        private static SlumsWorkReward DefaultSlumsWorkReward(string id, bool ad)
        {
            bool empty = IsEmptyReturnWork(id);
            return new SlumsWorkReward
            {
                solars = ad ? (empty ? 23 : 38) : (empty ? 15 : 25),
                reputation = ad ? (empty ? 3 : 5) : (empty ? 1 : 3),
                logistics = ad ? .15f : .10f
            };
        }

        private static string SlumsWorkRewardText(SlumsWorkReward reward, bool ad)
        {
            reward ??= DefaultSlumsWorkReward(null, ad);
            string reputation = reward.reputation >= 0
                ? $"<color=#71E68C>+{reward.reputation}</color>"
                : $"<color=#FF7676>{reward.reputation}</color>";
            return GameLocalization.Format("dlw.slums.work.reward_line", reward.solars, reputation,
                SlumsWorkLogistics(reward).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
        }

        private string SlumsWorkActiveText(SlumsWorkActive active)
        {
            string targetId = !string.IsNullOrEmpty(active.nextTargetId) ? active.nextTargetId : CurrentSlumsWorkTarget;
            int progressValue = active.completedStops?.Length ?? active.progress;
            int totalValue = active.total > 0 ? active.total : 2;
            string progress = GameLocalization.Format("dlw.slums.work.progress", progressValue, totalValue);
            if (active.timed && ActiveSlumsWorkSeconds > 0)
                progress += "\n" + GameLocalization.Format("dlw.slums.work.timer", $"{ActiveSlumsWorkSeconds / 60}:{ActiveSlumsWorkSeconds % 60:00}");
            if (active.timed && active.navigationTargets?.Length > 1)
                return progress + "\n" + GameLocalization.Format("dlw.slums.work.remaining_stops",
                    string.Join(" / ", Array.ConvertAll(active.navigationTargets, SlumsStationTitle)));
            return progress + "\n" + GameLocalization.Format("dlw.slums.work.destination",
                string.IsNullOrEmpty(targetId) ? "—" : SlumsStationTitle(targetId));
        }

        private static string SlumsWorkError(string error) => GameLocalization.Text(error switch
        {
            CollectorQuestLocked => "dlw.slums.asya_range.quest_locked",
            "work-expired" => "dlw.slums.work.expired",
            "inventory-full" => "dlw.slums.logistics.inventory_full",
            "qualification-cap" => "dlw.slums.work.cap",
            _ => "dlw.slums.quest.retry"
        });

        private void NavigateToSlumsWorkTarget(string targetId)
        {
            if (string.IsNullOrEmpty(targetId) || capsule == null || !capsule.isActiveAndEnabled ||
                capsule.IsMovementLocked || DLWOnlineWorldRuntime.IsObservingContract) return;
            RectTransform target = FindStoryTarget(targetId);
            if (target == null) return;
            var navigation = target.GetComponent<DLWNavigationTarget>();
            capsule.NavigateTo(target, SlumsStationTitle(targetId),
                navigation != null && navigation.StopDistance > 0f ? navigation.StopDistance : 600f);
        }

        private void ShowSlumsWorkReward(RectTransform parent, string workId, SlumsWorkResponse status, Action closed)
        {
            if (parent == null || parent.Find("SlumsWorkReward") != null) return;
            RectTransform panel = null;
            void CloseReward()
            {
                if (panel == null) return;
                panel.gameObject.SetActive(false);
                Destroy(panel.gameObject);
                closed?.Invoke();
            }
            panel = FullStationOverlay(parent, "SlumsWorkReward", "", CloseReward);
            SlumsWorkReward ordinary = status?.pendingReward?.@base ?? status?.reward ?? DefaultSlumsWorkReward(workId, false);
            SlumsWorkReward bonus = status?.pendingReward?.ad ?? DefaultSlumsWorkReward(workId, true);
            int dailyBonus = status?.pendingReward?.dailyBonusSolars ?? 0;
            string runId = status?.pendingReward?.runId;
            bool showAd = status?.pendingReward?.adAvailable == true || status?.adAvailable == true;
            var heading = DLWObjectWindowUi.Label(panel, "WorkTitle", SlumsWorkTitle(workId), 50f,
                new Vector2(.08f,.80f), new Vector2(.92f,.92f));
            heading.alignment = TextAlignmentOptions.Center;
            heading.fontStyle = FontStyles.Bold;
            var completion = DLWObjectWindowUi.Label(panel, "Completion",
                GameLocalization.Text("dlw.slums.work.completed"), 38f,
                new Vector2(.08f,.73f), new Vector2(.92f,.80f));
            completion.alignment = TextAlignmentOptions.Center;
            if (dailyBonus > 0) AddDailyWorkBonus(panel, dailyBonus, .66f, .73f);

            Button claim = null;
            Button ad = null;
            TMP_Text notice = null;
            var ordinaryBlock = CreateRewardBlock("StandardReward", showAd ? .39f : .28f, .65f);
            AddRewardRow(ordinaryBlock, ordinary, .51f, .97f);
            claim = CompactWorkButton(ordinaryBlock, "Claim", GameLocalization.Text("dlw.slums.work.claim"),
                () => StartCoroutine(Claim(null)), .5f, .09f, .48f, .36f,
                fontSize: 38f, minimumWidth: 310f);
            if (showAd)
            {
                var adBlock = CreateRewardBlock("AdReward", .095f, .355f);
                ad = CompactWorkButton(adBlock, "ClaimAd", GameLocalization.Text("dlw.slums.work.watch_ad"),
                    () => StartCoroutine(ClaimBonus()), .5f, .54f, .62f, .37f,
                    fontSize: 38f, minimumWidth: 560f);
                AddRewardedVideoButtonIcon(ad);
                AddRewardRow(adBlock, bonus, .04f, .50f);
                ad.interactable = MonetizationService.Ensure().CanShowSemWorkRewardedAd();
            }

            notice = DLWObjectWindowUi.Label(panel, "Notice", "", 25f,
                new Vector2(.10f,.02f), new Vector2(.90f,.085f));
            notice.alignment = TextAlignmentOptions.Center;
            AudioClip clip = global::DownloadedResources.Load<AudioClip>("DynastyLegacy/quest_completion");
            if (clip != null && (AppSettings.I == null || AppSettings.I.SoundEnabled))
                panel.gameObject.AddComponent<AudioSource>().PlayOneShot(clip);
            if (ad != null) StartCoroutine(RefreshAdReadiness());

            IEnumerator RefreshAdReadiness()
            {
                while (panel != null && panel.gameObject.activeInHierarchy && ad != null)
                {
                    ad.interactable = claim.interactable && MonetizationService.Ensure().CanShowSemWorkRewardedAd();
                    yield return new WaitForSecondsRealtime(1f);
                }
            }

            RectTransform CreateRewardBlock(string name, float bottom, float top)
            {
                var surface = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                surface.transform.SetParent(panel, false);
                DLWMarketUi.SetAnchors(surface.rectTransform, new Vector2(.12f,bottom), new Vector2(.88f,top));
                DLWPhoneHudStyle.GlassPanel(surface, 22f);
                return surface.rectTransform;
            }

            void AddRewardRow(RectTransform block, SlumsWorkReward reward, float bottom, float top)
            {
                var row = new GameObject("Payout", typeof(RectTransform)).GetComponent<RectTransform>();
                row.SetParent(block, false);
                DLWMarketUi.SetAnchors(row, new Vector2(0f,bottom), new Vector2(1f,top));

                AddRewardValueRow(row, "Solars", .14f, .38f, global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath),
                    (reward.solars + dailyBonus).ToString(), new Color(1f,.78f,.3f));
                AddRewardValueRow(row, "Reputation", .38f, .62f, global::DownloadedResources.Load<Sprite>(SlumsReputationIconPath),
                    reward.reputation.ToString("+0;-0;0"), new Color(.44f,.90f,.55f));
                AddRewardValueRow(row, "Logistics", .62f, .86f, global::DownloadedResources.Load<Sprite>("DynastyLegacy/SkillIcons/logistics"),
                    "+" + SlumsWorkLogistics(reward).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                    new Color(.58f,.88f,1f));
            }

            IEnumerator Claim(string ticket)
            {
                claim.interactable = false;
                if (ad != null) ad.interactable = false;
                notice.text = GameLocalization.Text("dlw.home.activity.loading");
                string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                string token = ProfileService.GetCurrentSessionToken();
                SlumsWorkResponse response = null;
                yield return SendSlumsWorkRequest(character, token, "claim",
                    new SlumsWorkRequest { runId = runId, bonusTicket = ticket }, result => response = result);
                if (panel == null || !panel.gameObject.activeInHierarchy ||
                    character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                    token != ProfileService.GetCurrentSessionToken()) yield break;
                if (response?.success == true)
                {
                    ApplySlumsWorkStatus(character, token, response);
                    StartCoroutine(DLWOnlineCharacterRosterService.Refresh((_, __) => { }));
                    CloseReward();
                    yield break;
                }
                notice.text = SlumsWorkError(response?.error);
                claim.interactable = true;
                if (ad != null) ad.interactable = MonetizationService.Ensure().CanShowSemWorkRewardedAd();
            }

            IEnumerator ClaimBonus()
            {
                claim.interactable = false;
                if (ad != null) ad.interactable = false;
                notice.text = GameLocalization.Text("dlw.home.activity.loading");
                string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                string token = ProfileService.GetCurrentSessionToken();
                bool SamePlayer() => character == DLWOnlineCharacterRosterService.ActiveCharacterId &&
                    token == ProfileService.GetCurrentSessionToken();
                SlumsWorkResponse prepared = null;
                yield return SendSlumsWorkRequest(character, token, "prepare-bonus",
                    new SlumsWorkRequest { runId = runId }, result => prepared = result);
                string ticket = !string.IsNullOrEmpty(prepared?.pendingAdTicket) ? prepared.pendingAdTicket : prepared?.ticket;
                bool alreadyVerified = !string.IsNullOrEmpty(prepared?.pendingAdTicket);
                if (panel == null || !panel.gameObject.activeInHierarchy || !SamePlayer()) yield break;
                if (prepared?.success != true || string.IsNullOrEmpty(ticket) ||
                    (!alreadyVerified && (!prepared.adAvailable || !MonetizationService.Ensure().CanShowSemWorkRewardedAd())))
                {
                    notice.text = GameLocalization.Text("dlw.slums.work.ad_unavailable");
                    claim.interactable = true;
                    if (ad != null) ad.interactable = MonetizationService.Ensure().CanShowSemWorkRewardedAd();
                    yield break;
                }
                if (!alreadyVerified)
                {
                    RewardedAdResult? result = null;
                    MonetizationService.Ensure().ShowSemWorkRewardedAd(ticket, value => result = value);
                    yield return new WaitUntil(() => result.HasValue || !SamePlayer());
                    if (!SamePlayer() || result?.IsCompleted != true)
                    {
                        if (panel != null && panel.gameObject.activeInHierarchy)
                        {
                            notice.text = GameLocalization.Text("dlw.slums.work.ad_unavailable");
                            claim.interactable = true;
                            if (ad != null) ad.interactable = MonetizationService.Ensure().CanShowSemWorkRewardedAd();
                        }
                        yield break;
                    }
                }
                for (int attempt = 0; attempt < 5 && SamePlayer(); attempt++)
                {
                    SlumsWorkResponse response = null;
                    yield return SendSlumsWorkRequest(character, token, "claim",
                        new SlumsWorkRequest { runId = runId, bonusTicket = ticket }, value => response = value);
                    if (response?.success == true)
                    {
                        ApplySlumsWorkStatus(character, token, response);
                        StartCoroutine(DLWOnlineCharacterRosterService.Refresh((_, __) => { }));
                        CloseReward();
                        yield break;
                    }
                    if (response?.error != "ad-verification-pending") break;
                    yield return new WaitForSecondsRealtime(2f);
                }
                if (panel != null && panel.gameObject.activeInHierarchy)
                {
                    notice.text = GameLocalization.Text("dlw.slums.work.ad_pending");
                    claim.interactable = true;
                    if (ad != null) ad.interactable = MonetizationService.Ensure().CanShowSemWorkRewardedAd();
                }
            }
        }

        internal static void AddRewardValueRow(RectTransform parent, string name, float left, float right,
            Sprite sprite, string text, Color color, float iconSize = 68f)
        {
            var row = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup)).GetComponent<HorizontalLayoutGroup>();
            row.transform.SetParent(parent, false);
            DLWMarketUi.SetAnchors((RectTransform)row.transform, new Vector2(left,.15f), new Vector2(right,.85f));
            row.spacing = 10f;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            if (sprite != null)
            {
                var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image), typeof(LayoutElement)).GetComponent<Image>();
                icon.transform.SetParent(row.transform, false);
                icon.sprite = sprite;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                icon.GetComponent<LayoutElement>().preferredWidth = icon.GetComponent<LayoutElement>().preferredHeight = iconSize;
            }
            var label = DLWObjectWindowUi.Label(row.transform, "Value", text, 42f, Vector2.zero, Vector2.one);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.color = color;
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private static void AddDailyWorkBonus(RectTransform parent, int amount, float bottom, float top)
        {
            if (amount <= 0) return;
            var label = DLWObjectWindowUi.Label(parent, "DailyBonus",
                GameLocalization.Format("dlw.slums.work.daily_bonus", amount),
                31f, new Vector2(.06f,bottom), new Vector2(.94f,top));
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(1f,.78f,.30f);
        }

        private const string SlumsReputationIconPath = "DynastyLegacy/dlw_slums_reputation_emblem_v7";

        internal static TMP_Text AddSlumsReputationLabel(Transform parent, float fontSize, Vector2 min, Vector2 max,
            TextAnchor alignment)
        {
            var row = new GameObject("SectorReputation", typeof(RectTransform), typeof(HorizontalLayoutGroup))
                .GetComponent<HorizontalLayoutGroup>();
            row.transform.SetParent(parent, false);
            DLWMarketUi.SetAnchors((RectTransform)row.transform, min, max);
            row.childAlignment = alignment;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            row.spacing = 10f;
            Sprite sprite = global::DownloadedResources.Load<Sprite>(SlumsReputationIconPath);
            if (sprite != null)
            {
                var icon = new GameObject("Medallion", typeof(RectTransform), typeof(Image), typeof(LayoutElement))
                    .GetComponent<Image>();
                icon.transform.SetParent(row.transform, false);
                icon.sprite = sprite;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                var size = icon.GetComponent<LayoutElement>();
                size.preferredWidth = size.preferredHeight = fontSize * 1.35f;
            }
            var label = DLWObjectWindowUi.Label(row.transform, "Value", GameLocalization.Text("dlw.slums.reputation") + " · —",
                fontSize, Vector2.zero, Vector2.one);
            label.fontSize = fontSize;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return label;
        }

        private static void AddWorkRowRewards(RectTransform parent, SlumsWorkReward reward)
        {
            Color gold = new Color(1f,.78f,.30f);
            Color reputationColor = reward.reputation >= 0 ? new Color(.44f,.90f,.55f) : new Color(1f,.46f,.46f);
            Color logisticsColor = new Color(.58f,.88f,1f);
            AddValue("Solars", .37f, .52f, global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath),
                reward.solars.ToString(), gold);
            AddValue("Reputation", .52f, .625f, global::DownloadedResources.Load<Sprite>(SlumsReputationIconPath),
                reward.reputation.ToString("+0;-0;0"), reputationColor);
            AddValue("Logistics", .625f, .75f, global::DownloadedResources.Load<Sprite>("DynastyLegacy/SkillIcons/logistics"),
                "+" + SlumsWorkLogistics(reward).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                logisticsColor);

            RectTransform AddValue(string name, float left, float right, Sprite sprite, string value, Color color)
            {
                var cell = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
                cell.SetParent(parent, false);
                DLWMarketUi.SetAnchors(cell, new Vector2(left,.10f), new Vector2(right,.90f));
                var icon = sprite == null ? DLWPhoneHudStyle.Icon(cell, "shield", color, 30f, 0f, "Icon") :
                    new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                icon.transform.SetParent(cell, false);
                if (sprite != null) icon.sprite = sprite;
                DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.02f,.16f), new Vector2(.32f,.84f));
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                var number = DLWObjectWindowUi.Label(cell, "Value", value, 28f,
                    new Vector2(.36f,0f), new Vector2(1f,1f));
                number.alignment = TextAlignmentOptions.MidlineLeft;
                number.color = color;
                number.textWrappingMode = TextWrappingModes.NoWrap;
                return cell;
            }
        }

        private static void AddDetailedWorkRewards(RectTransform parent, SlumsWorkReward reward)
        {
            AddDetailedWorkRewardTile(parent, "Solars", .075f, global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath),
                "SOL", reward.solars.ToString(), new Color(1f,.78f,.30f));
            AddDetailedWorkRewardTile(parent, "Reputation", .36f, global::DownloadedResources.Load<Sprite>(SlumsReputationIconPath), GameLocalization.Text("dlw.slums.reputation"),
                $"+{reward.reputation}", new Color(.44f,.90f,.55f));
            AddDetailedWorkRewardTile(parent, "Logistics", .645f, global::DownloadedResources.Load<Sprite>("DynastyLegacy/SkillIcons/logistics"),
                GameLocalization.Text("dlw.professions.skill.logistics"),
                "+" + SlumsWorkLogistics(reward).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                new Color(.58f,.88f,1f));
        }

        internal static void AddDetailedWorkRewardTile(RectTransform parent, string name, float left, Sprite sprite, string caption, string value, Color color)
        {
                var tile = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
                tile.SetParent(parent, false);
                DLWMarketUi.SetAnchors(tile, new Vector2(left,.27f), new Vector2(left+.28f,.53f));
                var icon = sprite != null
                    ? new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>()
                    : DLWPhoneHudStyle.Icon(tile, "shield", color, 70f, 0f, "Icon");
                icon.transform.SetParent(tile, false);
                if (sprite != null) icon.sprite = sprite;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.27f,.42f), new Vector2(.73f,.99f));
                var label = DLWObjectWindowUi.Label(tile, "Value", value, 46f,
                    new Vector2(.02f,.13f), new Vector2(.98f,.38f));
                label.alignment = TextAlignmentOptions.Center;
                label.fontStyle = FontStyles.Bold;
                label.color = color;
                var description = DLWObjectWindowUi.Label(tile, "Caption", caption, 26f,
                    new Vector2(.02f,0f), new Vector2(.98f,.17f));
                description.alignment = TextAlignmentOptions.Center;
        }

        private void ShowSlumsJobs()
        {
            SelectRadaHubCategory(1);
            // Quest markers enter here directly, without opening the conversation first.
            RefreshSlumsContactIdentity();
            if (slumsContactWindow != null)
            {
                slumsContactWindow.gameObject.SetActive(true);
                slumsContactWindow.SetAsLastSibling();
            }
            if(slumsStationStep?.station=="SlumsHive01" && !SlumsIntroDone)
            {
                ++slumsJobsRequest;
                if(embedded!=null) { embedded.gameObject.SetActive(true);window=embedded; }
                LayoutSlumsAnswers();
                dialogue.text="";
                truth.gameObject.SetActive(false);lie.gameObject.SetActive(false);
                NoraOption(next,GameLocalization.Text("dlw.slums.quest.intro"),SelectSlumsQuest,
                    CampaignProgress==0?"!":ActiveQuestMarker);
                next.interactable=true;
                FitSlumsQuestListButtons();
                return;
            }
            if (slumsStationStep.station == AsyaWorkshopStationId && AsyaRangeStage is >= 0 and <= 2)
            {
                slumsJobsRequest++;
                LayoutSlumsAnswers();
                dialogue.text = GameLocalization.Text("dlw.slums.ui.pick");
                NoraOption(truth, GameLocalization.Text("dlw.slums.asya_range.title"), ShowAsyaRange,
                    AsyaRangeStage == 0 ? "!" : ActiveQuestMarker);
                lie.gameObject.SetActive(false);
                NoraOption(next, GameLocalization.Text("dlw.slums.ui.back"), ShowSlumsConversation);
                return;
            }
            if (slumsStationStep.station == OldSignSellerStation && OldSignStation == OldSignSellerStation)
            {
                slumsJobsRequest++;
                LayoutSlumsAnswers();
                dialogue.text = GameLocalization.Text("dlw.slums.ui.pick");
                NoraOption(truth, GameLocalization.Text("dlw.slums.old_sign.title"),
                    () => OpenOldSign(slumsStationWindow, OldSignSellerStation, ShowSlumsConversation), ActiveQuestMarker);
                lie.gameObject.SetActive(false);
                if (SlumsStoryAt(OldSignSellerStation))
                    NoraOption(lie, GameLocalization.Text(IsNewSlumsQuest ? "dlw.slums.quest.intro" : "dlw.slums.quest.family"),
                        SelectSlumsQuest, IsNewSlumsQuest ? "!" : ActiveQuestMarker);
                NoraOption(next, GameLocalization.Text("dlw.slums.ui.back"), ShowSlumsConversation);
                FitSlumsQuestListButtons();
                return;
            }
            string spyQuest = DLWSpyContracts.IntroQuestMarker(slumsStationStep.station);
            if (slumsStationStep.station == DLWSpyContracts.GuildStationId && DLWSpyContracts.CourierTurnInAtLev)
            {
                slumsJobsRequest++;
                LayoutSlumsAnswers();
                dialogue.text = DLWSpyContracts.CourierObjective;
                lie.gameObject.SetActive(false);
                NoraOption(truth, DLWSpyContracts.CourierWorkTitle,
                    () => DLWSpyContracts.OpenCourierTurnIn(slumsStationWindow), ActiveWorkMarker);
                NoraOption(next, GameLocalization.Text("dlw.slums.ui.back"), ShowSlumsConversation);
                FitSlumsQuestListButtons();
                return;
            }
            if (slumsStationStep.station == "SpyGuildStation" &&
                (DLWSpyContracts.ScanQuestAtLev || DLWSpyContracts.IntroRewardAvailable))
            {
                slumsJobsRequest++;
                LayoutSlumsAnswers();
                dialogue.text = GameLocalization.Text("dlw.slums.ui.pick");
                truth.gameObject.SetActive(false);
                lie.gameObject.SetActive(false);
                if (DLWSpyContracts.ScanQuestAtLev)
                    NoraOption(truth, GameLocalization.Text("dlw.spy.station.scan"), ShowSpyScanQuest,
                        DLWSpyContracts.ScanQuestAvailable ? "!" : ActiveQuestMarker);
                if (DLWSpyContracts.IntroRewardAvailable)
                    NoraOption(DLWSpyContracts.ScanQuestAtLev ? lie : truth,
                        GameLocalization.Text("dlw.spy.reward.title"), () => ShowSpyIntroReward());
                NoraOption(next, GameLocalization.Text("dlw.slums.ui.back"), ShowSlumsConversation);
                FitSlumsQuestListButtons();
                return;
            }
            if (slumsStationStep.station == "SpyGuildStation" && DLWSpyContracts.HasIntroQuest)
            {
                slumsJobsRequest++;
                LayoutSlumsAnswers();
                dialogue.text = GameLocalization.Text("dlw.slums.ui.pick");
                lie.gameObject.SetActive(false);
                NoraOption(truth, GameLocalization.Text("dlw.spy.station.intro_title"),
                    ShowSpyGuildIntroQuest, spyQuest == "?" ? ActiveQuestMarker : spyQuest);
                NoraOption(next, GameLocalization.Text("dlw.slums.ui.back"), ShowSlumsConversation);
                FitSlumsQuestListButtons();
                return;
            }
            RectTransform stationWindow = slumsStationWindow;
            Button jobsButton = next;
            int request = ++slumsJobsRequest;
            jobsButton.interactable = false;
            StartCoroutine(RefreshJobs());

            IEnumerator RefreshJobs()
            {
                bool success = !FamilyDone;
                if (FamilyDone) yield return NewHomeAction("status", null, null, false, ok => success = ok);
                LogisticsResponse logistics = null;
                string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                string token = ProfileService.GetCurrentSessionToken();
                if (slumsStationStep?.station == "SlumsHive02")
                    yield return SendLogisticsRequest(character, token, "status", result => logistics = result);
                if (stationWindow == null || stationWindow != slumsStationWindow || jobsButton != next) yield break;
                jobsButton.interactable = true;
                if (request != slumsJobsRequest || character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                    token != ProfileService.GetCurrentSessionToken()) yield break;
                if (embedded == null || !embedded.gameObject.activeInHierarchy) yield break;
                if (success || logistics?.success == true)
                {
                    RenderSlumsJobs();
                    if (slumsStationStep.station == "SlumsHive02" && FamilyDone && !NewHomeGiftActive && NewHomeStage>0 && !MailRegistered)
                    {
                        dialogue.text = GameLocalization.Text("dlw.slums.ui.pick");
                        NoraOption(lie, GameLocalization.Text("dlw.slums.home.prepare"), ShowNewHomeDiscussion, ActiveQuestMarker);
                    }
                    if (SemIntroQuestListed && logistics?.success == true && logistics.deliveries == 0)
                    {
                        ApplySemLogisticsStatus(character, token, logistics);
                        dialogue.text = GameLocalization.Text("dlw.slums.ui.pick");
                        NoraOption(truth, GameLocalization.Text("dlw.slums.logistics.first"),
                            () => ShowSemLogistics(logistics), logistics.active ? ActiveQuestMarker :
                                logistics.remainingSeconds == 0 ? "!" : "");
                    }
                    else if (slumsStationStep.station == "SlumsHive02" && logistics?.success != true)
                        NoraOption(truth, GameLocalization.Text("dlw.slums.quest.retry"), ShowSlumsJobs);
                }
                else
                {
                    dialogue.text = GameLocalization.Text("dlw.slums.quest.retry");
                    NoraOption(jobsButton, GameLocalization.Text("dlw.slums.quest.retry"), ShowSlumsJobs);
                }
                if (AddWorkHandoffOption(slumsStationStep.station == "SlumsHive02" ? lie : truth,
                    slumsStationStep.station, ShowSlumsJobs))
                    dialogue.text = GameLocalization.Text("dlw.slums.ui.pick");
                FitSlumsQuestListButtons();
            }
        }

        private void ShowSpyGuildIntroQuest()
        {
            string marker = DLWSpyContracts.IntroQuestMarker(slumsStationStep.station);
            if (marker == "!")
            {
                ShowSpyGuildIntroOffer();
                return;
            }
            LayoutSlumsAnswers();
            bool report = DLWSpyContracts.IntroReportReady;
            bool depart = DLWSpyContracts.IntroDeparturePending;
            dialogue.text = GameLocalization.Text(marker.Length == 0 ?
                (!FamilyDone ? "dlw.spy.station.first_locked" : "dlw.spy.station.intro_locked") :
                report ? "dlw.spy.station.report" : "dlw.spy.station.intro_active");
            if (marker.Length == 0 && FamilyDone) dialogue.text += "\n\n" + DLWSpyContracts.IntroRequirement;
            lie.gameObject.SetActive(false);
            truth.gameObject.SetActive(report || depart);
            if (depart)
                NoraOption(truth, GameLocalization.Text("dlw.spy.station.intro_depart"),
                    DepartSpyGuild, ActiveQuestMarker);
            else if (report)
                NoraOption(truth, GameLocalization.Text("dlw.spy.station.report"),
                    () => StartCoroutine(Submit()), ActiveQuestMarker);
            NoraOption(next, GameLocalization.Text("dlw.slums.ui.back"), ShowSlumsJobs);
            FitSlumsQuestListButtons();

            IEnumerator Submit()
            {
                int request = ++slumsJobsRequest;
                var stationWindow = slumsStationWindow;
                truth.interactable = false;
                next.interactable = false;
                yield return DLWSpyContracts.DoIntroQuestAction();
                if (stationWindow == null || stationWindow != slumsStationWindow) yield break;
                truth.interactable = true;
                next.interactable = true;
                if (request != slumsJobsRequest) yield break;
                if (DLWSpyContracts.HasIntroQuest)
                {
                    ShowSpyGuildIntroQuest();
                    yield break;
                }
                dialogue.text = GameLocalization.Text("dlw.spy.station.intro_complete");
                truth.gameObject.SetActive(false);
                NoraOption(next, GameLocalization.Text("dlw.slums.ui.back"), ShowSlumsConversation);
                FitSlumsQuestListButtons();
                if (DLWSpyContracts.IntroRewardAvailable) ShowSpyIntroReward(playCompletionSound: true);
            }
        }

        private void ShowSpyIntroReward(bool playCompletionSound = false)
        {
            var station = slumsStationWindow;
            if (station == null || !DLWSpyContracts.IntroRewardAvailable || station.Find("SpyIntroReward") != null) return;
            var character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            var token = ProfileService.GetCurrentSessionToken();
            RectTransform panel = null;
            void CloseReward()
            {
                if (panel == null) return;
                panel.gameObject.SetActive(false);
                Destroy(panel.gameObject);
            }
            panel = FullStationOverlay(station, "SpyIntroReward",
                GameLocalization.Text("dlw.spy.reward.title"), null);
            DLWObjectWindowUi.CenterStationTitle(panel);
            DLWGameplayModalGuard.HoldFlight(panel.gameObject);
            if (playCompletionSound && (AppSettings.I == null || AppSettings.I.SoundEnabled))
            {
                var completion = global::DownloadedResources.Load<AudioClip>("DynastyLegacy/quest_completion");
                if (completion != null) panel.gameObject.AddComponent<AudioSource>().PlayOneShot(completion);
            }
            bool busy = false;
            float verifyUntil = 0f;
            int solars = DLWSpyContracts.IntroRewardSolars;
            int bonusSolars = DLWSpyContracts.IntroAdBonusSolars;
            int bonusReputation = DLWSpyContracts.IntroAdBonusReputation;
            AddIntelligenceUnlock(panel, .81f, .92f);
            bool showAd = bonusSolars > 0;
            var standard = CreateRewardBlock("StandardReward", .45f, .78f);
            AddCaption(standard, "dlw.spy.reward.standard", .75f, .95f);
            AddRewardRow(standard, solars, 10, .41f, .75f);
            string claimCaption = GameLocalization.Text("dlw.slums.work.claim");
            var status = DLWObjectWindowUi.Label(panel, "RewardStatus", "", 29f, new Vector2(.10f,.02f), new Vector2(.90f,.09f));
            status.alignment = TextAlignmentOptions.Center;
            Button ad = null;
            RectTransform advertising = null;
            RectTransform boosted = null;
            Button claimBoosted = null;
            Button claim = null;
            claim = CompactWorkButton(standard, "Claim", claimCaption,
                () => StartCoroutine(Claim()), .5f, .07f, .49f, .34f, fontSize: 42f, minimumWidth: 350f);
            StyleClaimLabel(claim);
            if (showAd)
            {
                advertising = CreateRewardBlock("AdReward", .10f, .42f);
                ad = CompactWorkButton(advertising, "AdBonus", GameLocalization.Text("dlw.spy.reward.watch"),
                    () => StartCoroutine(Watch()), .5f, .58f, .72f, .34f, fontSize: 42f, minimumWidth: 560f);
                AddRewardedVideoButtonIcon(ad);
                AddRewardRow(advertising, solars + bonusSolars, 10 + bonusReputation, .07f, .40f);
                AddCaption(advertising, "dlw.spy.reward.ad", .40f, .57f);
                boosted = CreateRewardBlock("BoostedReward", .22f, .74f);
                AddCaption(boosted, "dlw.spy.reward.ad", .73f, .93f);
                AddRewardRow(boosted, solars + bonusSolars, 10 + bonusReputation, .39f, .72f);
                claimBoosted = CompactWorkButton(boosted, "ClaimBoosted", claimCaption,
                    () => StartCoroutine(Claim()), .5f, .09f, .50f, .25f, fontSize: 44f, minimumWidth: 390f);
                StyleClaimLabel(claimBoosted);
            }
            RefreshRewardControls();
            StartCoroutine(RefreshReward());

            bool IsOpen() => panel != null && panel.gameObject.activeInHierarchy &&
                character == DLWOnlineCharacterRosterService.ActiveCharacterId && token == ProfileService.GetCurrentSessionToken();

            static void StyleClaimLabel(Button button)
            {
                var label = button.GetComponentInChildren<TMP_Text>(true);
                label.color = new Color(1f,.82f,.35f);
                label.fontStyle = FontStyles.Bold;
            }

            RectTransform CreateRewardBlock(string name, float bottom, float top)
            {
                var card = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                card.transform.SetParent(panel, false);
                DLWMarketUi.SetAnchors(card.rectTransform, new Vector2(.10f,bottom), new Vector2(.90f,top));
                DLWPhoneHudStyle.GlassPanel(card, 20f);
                return card.rectTransform;
            }

            TMP_Text AddCaption(RectTransform card, string key, float bottom, float top)
            {
                var label = DLWObjectWindowUi.Label(card, "Caption", GameLocalization.Text(key),
                    37f, new Vector2(.06f,bottom), new Vector2(.94f,top));
                label.alignment = TextAlignmentOptions.Center;
                label.fontStyle = FontStyles.Bold;
                return label;
            }

            void AddRewardRow(RectTransform card, int amount, int reputation, float bottom, float top)
            {
                var row = new GameObject("RewardValues", typeof(RectTransform)).GetComponent<RectTransform>();
                row.SetParent(card, false);
                DLWMarketUi.SetAnchors(row, new Vector2(.08f,bottom), new Vector2(.92f,top));
                AddRewardValueRow(row, "Solars", .05f, .50f, global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath),
                    amount.ToString(), new Color(1f,.78f,.3f), iconSize: 85f);
                AddRewardValueRow(row, "GuildReputation", .50f, .95f,
                    global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_spy_guild_reputation_emblem"),
                    "+" + reputation, new Color(.44f,.90f,.55f), iconSize: 85f);
            }

            void RefreshRewardControls()
            {
                bool verified = DLWSpyContracts.IntroAdVerified || DLWSpyContracts.IntroBonusPaid;
                bool waiting = !verified && Time.unscaledTime < verifyUntil;
                standard.gameObject.SetActive(!verified || boosted == null);
                claim.interactable = !busy && !waiting;
                if (advertising == null) return;
                advertising.gameObject.SetActive(!verified);
                ad.interactable = !busy && !waiting && MonetizationService.Ensure().CanShowSemWorkRewardedAd();
                boosted.gameObject.SetActive(verified);
                claimBoosted.interactable = !busy;
                if (verified && verifyUntil > 0f)
                {
                    verifyUntil = 0f;
                    status.text = "";
                }
                else if (verifyUntil > 0f && !waiting)
                {
                    verifyUntil = 0f;
                    status.text = GameLocalization.Text("dlw.slums.work.ad_pending");
                }
            }

            IEnumerator RefreshReward()
            {
                var interval = new WaitForSecondsRealtime(.25f);
                while (IsOpen())
                {
                    RefreshRewardControls();
                    yield return interval;
                }
            }

            IEnumerator Watch()
            {
                if (busy || !ad.interactable) yield break;
                busy = true;
                RefreshRewardControls();
                string ticket = null;
                yield return DLWSpyContracts.PrepareIntroBonus(value => ticket = value);
                if (!IsOpen()) yield break;
                RewardedAdResult? result = null;
                if (!string.IsNullOrEmpty(ticket))
                {
                    MonetizationService.Ensure().ShowSemWorkRewardedAd(ticket, value => result = value);
                    yield return new WaitUntil(() => result.HasValue || !IsOpen());
                }
                if (!IsOpen()) yield break;
                if (result?.IsCompleted == true) verifyUntil = Time.unscaledTime + 30f;
                status.text = GameLocalization.Text(verifyUntil > 0f ? "dlw.spy.reward.verifying" : "dlw.slums.work.ad_unavailable");
                busy = false;
                RefreshRewardControls();
            }

            IEnumerator Claim()
            {
                if (busy) yield break;
                busy = true;
                RefreshRewardControls();
                yield return DLWSpyContracts.ClaimIntroReward();
                if (!IsOpen()) yield break;
                if (!DLWSpyContracts.IntroRewardPending)
                {
                    CloseReward();
                    ShowSlumsConversation();
                    yield break;
                }
                busy = false;
                status.text = GameLocalization.Text("dlw.slums.quest.retry");
                RefreshRewardControls();
            }
        }

        internal static void AddRewardedVideoButtonIcon(Button button)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_icon_rewarded_video_v2");
            if (sprite == null) return;
            var icon = new GameObject("AdIcon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            icon.transform.SetParent(button.transform, false);
            icon.sprite = sprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.07f,.07f), new Vector2(.30f,.93f));
            var label = button.GetComponentInChildren<TMP_Text>(true);
            DLWMarketUi.SetAnchors(label.rectTransform, new Vector2(.31f,0f), new Vector2(.97f,1f));
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private void ShowSpyScanQuest()
        {
            LayoutSlumsAnswers();
            bool available = DLWSpyContracts.ScanQuestAvailable;
            bool training = DLWSpyContracts.ScanTrainingReady;
            bool report = DLWSpyContracts.ScanReportReady;
            dialogue.text = GameLocalization.Text(available ? "dlw.spy.scan.offer" :
                training ? "dlw.spy.station.train" : report ? "dlw.spy.station.report" : "dlw.spy.scan.objective");
            if (available || training)
                dialogue.text += "\n\n" + GameLocalization.Format("dlw.spy.intelligence.practice",
                    GameLocalization.Text("dlw.professions.skill.intelligence"));
            lie.gameObject.SetActive(false);
            truth.gameObject.SetActive(available || training || report);
            if (available || training || report)
                NoraOption(truth, GameLocalization.Text(available ? "dlw.slums.quest.accept" :
                    training ? "dlw.spy.station.train_button" : "dlw.spy.station.report"),
                    () => StartCoroutine(AdvanceScan()), available ? "!" : ActiveQuestMarker);
            NoraOption(next, GameLocalization.Text("dlw.slums.ui.back"), ShowSlumsJobs);
            FitSlumsQuestListButtons();

            IEnumerator AdvanceScan()
            {
                int request = ++slumsJobsRequest;
                var station = slumsStationWindow;
                truth.interactable = false;
                next.interactable = false;
                yield return DLWSpyContracts.DoScanQuestAction();
                if (station == null || station != slumsStationWindow) yield break;
                truth.interactable = next.interactable = true;
                if (request != slumsJobsRequest) yield break;
                if (available && DLWSpyContracts.ScanQuestActive) PlayQuestSound();
                if (DLWSpyContracts.ScanQuestAtLev) ShowSpyScanQuest();
                else ShowSlumsJobs();
            }
        }

        private void ShowSpyGuildIntroOffer()
        {
            var station = slumsStationWindow;
            if (station == null || station.Find("SpyGuildIntroOffer") != null) return;
            RectTransform panel = null;
            void CloseOffer()
            {
                panel.gameObject.SetActive(false);
                Destroy(panel.gameObject);
            }
            panel = FullStationOverlay(station, "SpyGuildIntroOffer",
                GameLocalization.Text("dlw.spy.station.intro_title"), CloseOffer);
            DLWObjectWindowUi.CenterStationTitle(panel);
            var textArea = new GameObject("LevDialogue", typeof(RectTransform)).GetComponent<RectTransform>();
            textArea.SetParent(panel, false);
            DLWMarketUi.SetAnchors(textArea, new Vector2(.09f,.47f), new Vector2(.91f,.86f));
            var line = DLWObjectWindowUi.ScrollText(textArea, "Offer", 37f);
            var offerText = GameLocalization.Text("dlw.spy.station.intro_offer");
            line.text = offerText;
            var rewards = new GameObject("Rewards", typeof(RectTransform)).GetComponent<RectTransform>();
            rewards.SetParent(panel, false);
            DLWMarketUi.SetAnchors(rewards, new Vector2(.13f,.31f), new Vector2(.87f,.45f));
            AddRewardValueRow(rewards, "Solars", 0f, .40f, global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath),
                "100 SOL", new Color(1f,.78f,.3f), iconSize: 100f);
            AddRewardValueRow(rewards, "GuildReputation", .40f, 1f,
                global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_spy_guild_reputation_emblem"), "+10", new Color(.44f,.90f,.55f), iconSize: 100f);
            AddIntelligenceUnlock(panel, .19f, .31f);
            Button accept = null;
            accept = DLWObjectWindowUi.Button(panel, "Accept", GameLocalization.Text("dlw.slums.quest.accept"),
                () => StartCoroutine(Accept()), new Vector2(.35f,.075f), new Vector2(.65f,.19f));
            DLWPhoneHudStyle.StationButton(accept);
            var acceptLabel = accept.GetComponentInChildren<TMP_Text>(true);
            acceptLabel.color = new Color(1f,.78f,.30f);
            acceptLabel.fontStyle = FontStyles.Bold;
            acceptLabel.enableAutoSizing = true;
            acceptLabel.fontSizeMin = 28f;
            acceptLabel.fontSizeMax = 40f;
            acceptLabel.fontSize = 40f;
            acceptLabel.textWrappingMode = TextWrappingModes.NoWrap;
            IEnumerator Accept()
            {
                accept.interactable = false;
                yield return DLWSpyContracts.DoIntroQuestAction();
                if (panel == null || !panel.gameObject.activeSelf || station != slumsStationWindow) yield break;
                if (DLWSpyContracts.IntroQuestMarker("SpyGuildStation") == "?")
                {
                    PlayQuestSound();
                    CloseOffer();
                    if (DLWSpyContracts.IntroDeparturePending) DepartSpyGuild();
                    else ShowSpyGuildIntroQuest();
                    yield break;
                }
                bool canRetry = DLWSpyContracts.IntroQuestMarker("SpyGuildStation") == "!";
                var feedback = canRetry ? GameLocalization.Text("dlw.slums.quest.retry") : DLWSpyContracts.IntroRequirement;
                line.text = offerText + "\n\n" + feedback;
                accept.interactable = canRetry;
            }
        }

        private static void AddIntelligenceUnlock(RectTransform panel, float bottom, float top)
        {
            var row = new GameObject("IntelligenceUnlock", typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(panel, false);
            DLWMarketUi.SetAnchors(row, new Vector2(.08f,bottom), new Vector2(.92f,top));
            AddRewardValueRow(row, "Intelligence", 0f, 1f, global::DownloadedResources.Load<Sprite>("DynastyLegacy/SkillIcons/intelligence"),
                GameLocalization.Format("dlw.spy.intelligence.unlock", GameLocalization.Text("dlw.professions.skill.intelligence")),
                new Color(1f,.78f,.3f), iconSize: 72f);
        }

        private void DepartSpyGuild()
        {
            if (!DLWSpyContracts.TryDepartIntro(storyDock)) return;
            storyDock = null;
            LeaveDialogue();
        }

        private bool AddWorkHandoffOption(Button option, string station, Action back)
        {
            if (!IsCurrentSlumsWorkTarget(station)) return false;
            string workId = SlumsWorkId(slumsWorkStatus.active);
            NoraOption(option, SlumsWorkTitle(workId), ShowHandoff, ActiveWorkMarker);
            return true;

            void ShowHandoff()
            {
                if (!IsCurrentSlumsWorkTarget(station))
                {
                    back();
                    return;
                }

                var stationWindow = slumsStationWindow;
                var currentDialogue = dialogue;
                var action = truth;
                var active = slumsWorkStatus.active;
                dialogue.text = SlumsWorkTitle(workId) + "\n\n" + SlumsWorkActiveText(active);
                lie.gameObject.SetActive(false);
                NoraOption(action, GameLocalization.Text(active.phase == "return_rada" ? "dlw.slums.work.pickup" : "dlw.slums.work.handoff"),
                    () => StartCoroutine(Handoff()), ActiveWorkMarker);
                NoraOption(next, GameLocalization.Text("dlw.slums.ui.back"), () => back());
                FitSlumsQuestListButtons();

                IEnumerator Handoff()
                {
                    action.interactable = false;
                    next.interactable = false;
                    string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                    string token = ProfileService.GetCurrentSessionToken();
                    SlumsWorkResponse response = null;
                    yield return SendSlumsWorkRequest(character, token, "handoff",
                        new SlumsWorkRequest
                        {
                            targetId = station,
                            language = (AppSettings.I != null ? AppSettings.I.Language : GameLanguage.Turkish).ToString()
                        }, result => response = result);
                    bool sameSession = character == DLWOnlineCharacterRosterService.ActiveCharacterId &&
                        token == ProfileService.GetCurrentSessionToken();
                    if (sameSession && response?.success == true)
                        ApplySlumsWorkStatus(character, token, response);

                    if (stationWindow == null || stationWindow != slumsStationWindow || action != truth ||
                        currentDialogue == null) yield break;
                    action.interactable = next.interactable = true;
                    if (!sameSession || embedded == null || !embedded.gameObject.activeInHierarchy) yield break;
                    if (response?.success != true)
                    {
                        currentDialogue.text = SlumsWorkError(response?.error);
                        yield break;
                    }
                    PlayWorkCargoSound();
                    if (response.pendingReward != null)
                        ShowSlumsWorkReward(stationWindow, response.pendingReward.workId ?? workId, response, back);
                    else
                    {
                        action.gameObject.SetActive(false);
                        currentDialogue.text = response.active != null ? SlumsWorkActiveText(response.active) :
                            GameLocalization.Text(response.lastExpired ? "dlw.slums.work.expired" : "dlw.slums.ui.empty");
                        FitSlumsQuestListButtons();
                    }
                }
            }
        }

        private void FitSlumsQuestListButtons()
        {
            if(slumsStationStep?.station=="SlumsHive01")
            {
                FitSlumsConversationButtons();
                // The permanent side category already identifies this screen.
                // Keep genuine empty/error messages, remove only the list instruction.
                if(dialogue.text==GameLocalization.Text("dlw.slums.ui.pick"))
                {
                    dialogue.text="";
                    if(dialogueScroll!=null)dialogueScroll.gameObject.SetActive(false);
                }
                truth.GetComponentInParent<DLWRadaMobileDialogue>()?.ShowQuestList();
                return;
            }
            float bottom = .04f;
            foreach (var option in new[] { next, lie, truth })
            {
                if (!option.gameObject.activeSelf) continue;
                var rect = option.image.rectTransform;
                DLWMarketUi.SetAnchors(rect, new Vector2(rect.anchorMin.x, bottom),
                    new Vector2(rect.anchorMax.x, bottom + .12f));
                bottom += .14f;
            }
            FitSlumsConversationButtons();
        }

        private void ShowSemLogisticsLegacy(LogisticsResponse logistics)
        {
            LayoutSlumsAnswers();
            truth.gameObject.SetActive(false);
            lie.gameObject.SetActive(false);
            dialogue.text = GameLocalization.Text(logistics.active
                ? "dlw.slums.logistics.in_transit" : "dlw.slums.logistics.offer_first");
            if (logistics.active)
            {
                dialogue.text += "\n\n" + LogisticsTimer(ActiveLogisticsSeconds);
                NoraOption(next, GameLocalization.Text("dlw.slums.ui.back"), ShowSlumsConversation);
                FitSlumsConversationButtons();
                return;
            }
            if (logistics.remainingSeconds > 0)
            {
                dialogue.text = LogisticsCooldown(logistics);
                NoraOption(next, GameLocalization.Text("dlw.slums.ui.back"), ShowSlumsConversation);
                FitSlumsConversationButtons();
                return;
            }
            var card = (RectTransform)next.transform.parent;
            var rewards = card.Find("LogisticsOfferRewards") as RectTransform;
            if (rewards == null)
            {
                rewards = new GameObject("LogisticsOfferRewards", typeof(RectTransform)).GetComponent<RectTransform>();
                rewards.SetParent(card, false);
                DLWMarketUi.SetAnchors(rewards, new Vector2(.045f,.37f), new Vector2(.955f,.74f));
                Sprite coin = global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath);
                AddLogisticsRewardRow(rewards, "Payment", .73f, 1f, coin, 48f,
                    coin != null ? "dlw.slums.logistics.offer_reward" : "dlw.slums.logistics.reward",
                    new Color(1f,.78f,.30f), 30f);
                AddLogisticsRewardRow(rewards, "Profession", .36f, .70f, global::DownloadedResources.Load<Sprite>("DynastyLegacy/SkillIcons/logistics"),
                    82f, "dlw.slums.logistics.unlock_preview", new Color(.88f,.94f,1f), 30f);
                var rules = DLWObjectWindowUi.Label(rewards, "DeliveryRules",
                    GameLocalization.Text("dlw.slums.logistics.urgent_rules"), 27f,
                    new Vector2(.02f,0f), new Vector2(.98f,.35f));
                rules.alignment = TextAlignmentOptions.Center;
                rules.enableAutoSizing = true;
                rules.fontSizeMin = 22f;
                rules.fontSizeMax = 27f;
                rules.textWrappingMode = TextWrappingModes.Normal;

            }
            rewards.gameObject.SetActive(true);
            if (dialogueScroll != null)
                DLWMarketUi.SetAnchors((RectTransform)dialogueScroll.transform,
                    new Vector2(.035f,.75f), new Vector2(.965f,.97f));

            NoraOption(truth, GameLocalization.Text("dlw.slums.logistics.accept"),
                () => StartCoroutine(Accept()), "!");
            NoraOption(next, GameLocalization.Text("dlw.slums.ui.back"), ShowSlumsConversation);
            DLWMarketUi.SetAnchors(truth.image.rectTransform, new Vector2(.045f,.23f), new Vector2(.955f,.35f));
            DLWMarketUi.SetAnchors(next.image.rectTransform, new Vector2(.045f,.09f), new Vector2(.955f,.21f));
            FitSlumsConversationButtons();

            IEnumerator Accept()
            {
                truth.interactable = false;
                next.interactable = false;
                var stationWindow = slumsStationWindow;
                string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
                string token = ProfileService.GetCurrentSessionToken();
                LogisticsResponse response = null;
                yield return SendLogisticsRequest(character, token, "accept", result => response = result);
                if (stationWindow == null || stationWindow != slumsStationWindow) yield break;
                truth.interactable = true;
                next.interactable = true;
                if (character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                    token != ProfileService.GetCurrentSessionToken()) yield break;
                if (response?.success == true)
                {
                    ApplySemLogisticsStatus(character, token, response);
                    if (response.active) PlayQuestSound();
                    ShowSemLogistics(response);
                }
                else dialogue.text = GameLocalization.Text(response?.error switch
                {
                    CollectorQuestLocked => "dlw.slums.asya_range.quest_locked",
                    "character-inventory-full" => "dlw.slums.logistics.inventory_full",
                    _ => "dlw.slums.quest.retry"
                });
            }
        }

        private static void AddLogisticsRewardRow(RectTransform parent, string name, float bottom, float top,
            Sprite sprite, float iconSize, string key, Color color, float fontSize)
        {
            var row = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup))
                .GetComponent<HorizontalLayoutGroup>();
            row.transform.SetParent(parent, false);
            DLWMarketUi.SetAnchors((RectTransform)row.transform, new Vector2(0f,bottom), new Vector2(1f,top));
            row.spacing = 12f;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            if (sprite != null)
            {
                var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image), typeof(LayoutElement))
                    .GetComponent<Image>();
                icon.transform.SetParent(row.transform, false);
                icon.sprite = sprite;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                var size = icon.GetComponent<LayoutElement>();
                size.preferredWidth = size.preferredHeight = iconSize;
            }
            var label = DLWObjectWindowUi.Label(row.transform, "Label", GameLocalization.Text(key),
                fontSize, Vector2.zero, Vector2.one);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.color = color;
        }

        private void RenderSlumsJobs()
        {
            LayoutSlumsAnswers();
            if(SlumsProgress>0 && SlumsProgress<FamilyStart && slumsStationStep?.station=="SlumsHive01")
            {
                dialogue.text=GameLocalization.Text("dlw.slums.ui.pick");
                truth.gameObject.SetActive(false);lie.gameObject.SetActive(false);
                NoraOption(next,Sector34Text("title")+" — "+Sector34Text("in_progress"),
                    ()=>OpenSector34Introduction(overview:!AtSector34IntroductionStation()),ActiveQuestMarker);
                return;
            }
            string station = slumsStationStep.station;
            if (CanOfferNewHome(station) || NewHomeDestination == station)
            {
                dialogue.text = GameLocalization.Text("dlw.slums.ui.pick");
                truth.gameObject.SetActive(false);
                lie.gameObject.SetActive(false);
                NoraOption(next, GameLocalization.Text("dlw.slums.home.title"), () =>
                {
                    if (NewHomeStage == 4) ShowAsyaIntroduction();
                    else if (NewHomeStage == 6 || NewHomeStage == 7) ShowHomeHandoff(NewHomeStage == 7);
                    else ShowNewHomeDiscussion();
                }, SlumsQuestMarker(station));
                return;
            }
            bool available = CampaignStep?.station == slumsStationStep.station;
            if (available) slumsStationStep = CampaignStep;
            dialogue.text = available ? GameLocalization.Text("dlw.slums.ui.pick") : GameLocalization.Text("dlw.slums.ui.empty");
            truth.gameObject.SetActive(false);
            lie.gameObject.SetActive(false);
            NoraOption(next, available ? (SlumsIntroDone ? GameLocalization.Text("dlw.slums.quest.family") : GameLocalization.Text("dlw.slums.quest.intro")) : GameLocalization.Text("dlw.slums.ui.back"),
                available ? (UnityEngine.Events.UnityAction)SelectSlumsQuest : ShowSlumsConversation, available ? SlumsQuestMarker(station) : "");
        }

        private void SelectSlumsQuest()
        {
            // A click already belongs to this live controller. Do not search for it again
            // or suppress the offer using the separate first-arrival UI acknowledgement.
            if(slums && SlumsProgress>=0 && SlumsProgress<FamilyStart)
            {
                campaign=LoadSlumsStory();
                OpenSector34Introduction(overview:!AtSector34IntroductionStation());
                return;
            }
            if(slums && SlumsProgress>=FamilyStart && !FamilyDone)
            {
                OpenFamilyBusinessStage();
                return;
            }
            if (IsNewSlumsQuest) OpenDialogue(slumsStationStep);
            else StartSlumsDialogue();
        }

        private void StartSlumsDialogue()
        {
            if (slumsQuestWindow != null || CampaignStep != slumsStationStep) return;
            slumsQuestWindow = DLWObjectWindowUi.Frame(ui, "SlumsQuestWindow",
                SlumsIntroDone ? GameLocalization.Text("dlw.slums.quest.family") : GameLocalization.Text("dlw.slums.quest.intro"), ReturnToSlumsConversation);
            DLWGameplayModalGuard.HoldFlight(slumsQuestWindow.gameObject);
            slumsQuestWindow.offsetMin = slumsQuestWindow.offsetMax = Vector2.zero;
            embedded.SetParent(slumsQuestWindow, false);
            DLWMarketUi.SetAnchors(embedded, new Vector2(.02f,.025f), new Vector2(.98f,.88f));
            slumsStationWindow.gameObject.SetActive(false);
            embeddedCompleted = ReturnToSlumsConversation;
            LayoutSlumsAnswers();
            next.onClick.RemoveAllListeners();
            next.onClick.AddListener(Advance);
            OpenDialogue(slumsStationStep);
        }

        internal static bool FirstStepPending => SaveKey != null && SlumsProgress == 0 &&
            PlayerPrefs.GetInt(SaveKey + ".slums.introAbandoned", 0) == 0 &&
            PlayerPrefs.GetInt(SaveKey + ".slums.firstStepResultSeen", 0) == 0;

        private RectTransform slumsIntroResult;

        private void ShowSlumsIntroCompleted(bool family = false, bool firstStep = false)
        {
            if (slumsIntroResult != null || CampaignKey == null) return;
            string acknowledgmentKey = CampaignKey + (firstStep ? ".firstStepResultSeen" : family ? ".familyResultSeen" : ".introResultSeen");
            if (PlayerPrefs.GetInt(acknowledgmentKey, 0) != 0) return;
            if (firstStep) { ShowFirstHiveArrivalResult(acknowledgmentKey); return; }
            void Dismiss()
            {
                PlayerPrefs.SetInt(acknowledgmentKey, 1);
                PlayerPrefs.Save();
                Destroy(slumsIntroResult.gameObject);
                slumsIntroResult = null;
                if (!firstStep)
                {
                    if(slumsQuestWindow!=null)ReturnToSlumsConversation();
                    else if(slumsContactWindow!=null && slumsStationStep?.station=="SlumsHive01")ShowSlumsConversation();
                }
            }

            RectTransform result;

            result = DLWObjectWindowUi.Frame(ui, "SlumsIntroResult",
                "", null);
            result.gameObject.AddComponent<DLWSlumsFullscreenFrame>();
            DLWRadaMobileDialogue.StylePanel(result.GetComponent<Image>());
            DLWGameplayModalGuard.HoldFlight(result.gameObject);
            void RewardPanel(string name,Vector2 min,Vector2 max)
            {
                var image=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                image.transform.SetParent(result,false);DLWMarketUi.SetAnchors(image.rectTransform,min,max);
                DLWRadaMobileDialogue.StylePanel(image);image.raycastTarget=false;
            }
            RewardPanel("SummaryPanel",new Vector2(.045f,.47f),new Vector2(.955f,.76f));
            RewardPanel("RewardPanel",new Vector2(.045f,.28f),new Vector2(.955f,.45f));
            slumsIntroResult = result;
            result.SetAsLastSibling();
            Canvas canvas = result.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 32764;
            result.gameObject.AddComponent<GraphicRaycaster>();
            var message = DLWObjectWindowUi.Label(result, "ResultMessage",
                GameLocalization.Text("dlw.slums.quest.result_title"), 56f,
                new Vector2(.055f, .85f), new Vector2(.945f, .97f));
            message.alignment = TextAlignmentOptions.Center;
            message.fontStyle = FontStyles.Bold;
            message.color = new Color(.98f,.78f,.38f);
            var questName = DLWObjectWindowUi.Label(result, "QuestName",
                GameLocalization.Text(firstStep ? "dlw.slums.quest.first_step" : family ? "dlw.slums.quest.family" : "dlw.slums.quest.intro"), 38f,
                new Vector2(.055f,.76f), new Vector2(.945f,.85f));
            questName.alignment = TextAlignmentOptions.Center;
            var thanks = DLWObjectWindowUi.Label(result, "RadaThanks",
                GameLocalization.Text(firstStep ? "dlw.slums.quest.first_step_arrived" : family ? "dlw.slums.quest.family_thanks" : "dlw.slums.quest.rada_thanks"), 48f,
                new Vector2(.075f, .49f), new Vector2(.925f, .74f));
            thanks.alignment = TextAlignmentOptions.Center;
            var followUp = DLWObjectWindowUi.Label(result, "FollowUp",
                firstStep ? "" : GameLocalization.Text(family ? "dlw.slums.service.housing_description" : "dlw.slums.quest.rada_followup"), 38f,
                new Vector2(.07f, .17f), new Vector2(.93f, .27f));
            followUp.alignment = TextAlignmentOptions.Center;
            var reward = DLWObjectWindowUi.Label(result, "QuestReward",
                GameLocalization.Text("dlw.hud.map_quest_reward") + ":", 44f,
                new Vector2(.07f,.30f), new Vector2(.40f,.43f));
            reward.alignment = TextAlignmentOptions.MidlineRight;
            var amount = DLWObjectWindowUi.Label(result, "RewardAmount", family?"50 SOL":"50 SOL   ·   +10 "+GameLocalization.Text("dlw.slums.reputation"), 44f,
                new Vector2(.49f,.30f), new Vector2(.93f,.43f));
            amount.alignment = TextAlignmentOptions.MidlineLeft;
            amount.color = new Color(.98f,.78f,.38f);
            reward.color = new Color(.98f,.78f,.38f);
            var coin = new GameObject("SolarIcon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            coin.rectTransform.SetParent(result, false);
            DLWMarketUi.SetAnchors(coin.rectTransform, new Vector2(.42f,.315f), new Vector2(.475f,.415f));
            coin.sprite = global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath);
            coin.enabled = coin.sprite != null;
            coin.preserveAspect = true;
            coin.raycastTarget = false;
            Button claim = null;
            claim = DLWObjectWindowUi.Button(result, "ClaimReward", GameLocalization.Text("dlw.slums.quest.claim"),
                () => StartCoroutine(SaveRadaStep(firstStep ? -1 : family ? FamilyStart+5 : FamilyStart, Dismiss, claim)), new Vector2(.29f,.045f), new Vector2(.71f,.155f));
            DLWRadaMobileDialogue.StyleButton(claim);
            DLWStationClickSound.Bind(claim);
            foreach(var label in result.GetComponentsInChildren<TMP_Text>(true))
            {label.enableAutoSizing=false;label.textWrappingMode=TextWrappingModes.Normal;}
            var claimText = claim.GetComponentInChildren<TMP_Text>();
            claimText.fontSize=48f;
            claimText.enableAutoSizing=false;
            claimText.alignment=TextAlignmentOptions.Center;
            claimText.margin=new Vector4(20,8,20,8);
            claimText.fontStyle = FontStyles.Bold;
            if (AppSettings.I == null || AppSettings.I.SoundEnabled)
            {
                AudioClip completion = global::DownloadedResources.Load<AudioClip>("DynastyLegacy/quest_completion");
                if (completion != null)
                {
                    var source = result.gameObject.AddComponent<AudioSource>();
                    source.spatialBlend = 0f;
                    source.PlayOneShot(completion);
                }
            }
        }

        private void ReturnToSlumsConversation()
        {
            if (slumsQuestWindow == null) return;
            slumsQuestWindow.gameObject.SetActive(false);
            embedded.SetParent(slumsContactWindow != null ? slumsContactWindow : slumsStationWindow, false);
            DLWMarketUi.SetAnchors(embedded, new Vector2(.02f,.025f), new Vector2(.98f,.865f));
            Destroy(slumsQuestWindow.gameObject);
            slumsQuestWindow = null;
            slumsStationWindow.gameObject.SetActive(true);
            embeddedCompleted = ShowSlumsConversation;
            if(slumsStationStep?.station=="SpyGuildStation" || slumsStationStep?.station==OldSignSellerStation)
            {
                if(slumsContactWindow!=null)slumsContactWindow.gameObject.SetActive(false);
                ReturnToFullscreenStationLobby(slumsStationWindow);
                return;
            }
            ShowSlumsConversation();
        }

        private void LayoutSlumsAnswers()
        {
            if (slumsStationStep?.station == "SlumsHive01") { ApplyRadaMobileDialogue(); return; }
            if (window != null && window.GetComponent<DLWSlumsDialogueStandard>() is DLWSlumsDialogueStandard standard)
            { standard.RefreshPresentation(); return; }
            next.transform.parent.Find("LogisticsOfferRewards")?.gameObject.SetActive(false);
            if (dialogueScroll != null)
                DLWMarketUi.SetAnchors((RectTransform)dialogueScroll.transform,
                    new Vector2(.035f,.48f), new Vector2(.965f,.95f));
            DLWMarketUi.SetAnchors(truth.image.rectTransform, new Vector2(.045f,.32f), new Vector2(.955f,.44f));
            DLWMarketUi.SetAnchors(lie.image.rectTransform, new Vector2(.045f,.18f), new Vector2(.955f,.30f));
            DLWMarketUi.SetAnchors(next.image.rectTransform, new Vector2(.045f,.04f), new Vector2(.955f,.16f));
            TMP_Text nextLabel = next.GetComponentInChildren<TMP_Text>(true);
            nextLabel.enableAutoSizing = false;
            nextLabel.fontSize = 34f;
            nextLabel.textWrappingMode = TextWrappingModes.NoWrap;
            foreach (Button choice in new[] { truth, lie, next })
                DLWStationNpcDialogueTemplate.ApplyChoice(choice);
            nextLabel.overflowMode = TextOverflowModes.Ellipsis;
        }

        private void BuildWindow()
        {
            string stationTitle = storyDock != null ? storyDock.GetComponent<DLWNavigationTarget>()?.DisplayName : null;
            window = DLWObjectWindowUi.Frame(ui, "StoryDialogue", stationTitle ??
                (lanter ? "Готов к вылету" : slums ? (SlumsIntroDone ? GameLocalization.Text("dlw.slums.quest.family") : GameLocalization.Text("dlw.slums.quest.intro")) : "Пропавший ребёнок"),
                LeaveDialogue, spyGuild: slums && CampaignStep?.station == DLWSpyContracts.GuildStationId,
                thievesGuild: slums && CampaignStep?.station == OldSignSellerStation);
            DLWGameplayModalGuard.HoldFlight(window.gameObject);
            BuildDialogueContent();
        }

        private bool showingNoraMenu;

        private void BuildDialogueContent(bool largePortrait = false)
        {
            float cardBottom = slums ? .02f : .12f;
            RectTransform left = DialogueCard("SpeakerCard", new Vector2(.015f,cardBottom), new Vector2(.30f,.96f));
            RectTransform right = DialogueCard("ConversationCard", new Vector2(.32f,cardBottom), new Vector2(.985f,.96f));
            var area = new GameObject("PortraitArea", typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(left, false);
            DLWMarketUi.SetAnchors(area,
                largePortrait ? new Vector2(-.015f,.325f) : new Vector2(.13f,.34f),
                largePortrait ? new Vector2(1.015f,1.025f) : new Vector2(.87f,.94f));
            speakerName = DLWObjectWindowUi.Label(left, "SpeakerName", "", largePortrait ? 44 : slums ? 32 : 26,
                new Vector2(.06f,largePortrait ? .20f : .19f), new Vector2(.94f,largePortrait ? .30f : .31f));
            speakerName.alignment = TextAlignmentOptions.Center;
            speakerName.color = new Color(1f,.78f,.43f);
            if (slums) speakerName.fontStyle = FontStyles.Bold;
            speakerRole = DLWObjectWindowUi.Label(left, "SpeakerRole", "", largePortrait ? 35 : slums ? 24 : 22,
                new Vector2(.06f,largePortrait ? .12f : .04f), new Vector2(.94f,largePortrait ? .20f : .17f));
            speakerRole.alignment = TextAlignmentOptions.Center;
            var avatar = new GameObject("Avatar", typeof(RectTransform), typeof(AspectRatioFitter))
                .GetComponent<RectTransform>();
            avatar.SetParent(area, false);
            avatar.anchorMin = new Vector2(.05f,.23f);
            avatar.anchorMax = new Vector2(.31f,.79f);
            var fit = avatar.GetComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 1f;
            portrait = new GameObject("PictureWindow", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            portrait.transform.SetParent(avatar, false);
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;
            DLWDialoguePortraitFrame.Decorate(avatar);
            var content = new GameObject("Dialogue", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(right, false);
            DLWMarketUi.SetAnchors(content, new Vector2(.035f,slums ? .48f : .27f), new Vector2(.965f,.95f));
            dialogue = DLWObjectWindowUi.ScrollText(content, "Line", 34);
            dialogueScroll = content.GetComponent<ScrollRect>();
            dialogue.enableAutoSizing = false;
            dialogue.fontSize = 34f;
            next = DLWObjectWindowUi.Button(right, "Next", "Далее", Advance,
                new Vector2(.52f,.06f), new Vector2(.955f,.22f));
            truth = DLWObjectWindowUi.Button(right, "Truth", "Сказать правду", () => Choose("truth", campaign.truth),
                new Vector2(.045f,.06f), new Vector2(.49f,.22f));
            lie = DLWObjectWindowUi.Button(right, "Lie", "Солгать", () => Choose("lie", campaign.lie),
                new Vector2(.52f,.06f), new Vector2(.955f,.22f));
            foreach (Button choice in new[] { next, truth, lie })
            {
                DLWPhoneHudStyle.StationButton(choice);
                TMP_Text label = choice.GetComponentInChildren<TMP_Text>(true);
                label.enableAutoSizing = false;
                label.fontSize = 30f;
                label.fontStyle = FontStyles.Bold;
            }
            if (window == embedded)
                DLWObjectActionRuntime.BindQuestTab(lie,
                    () => showingNoraMenu && HomeQuestAvailable && !Started,
                    () => showingNoraMenu && HomeQuestAvailable && Started, nudge: true);
            DLWStationNpcDialogueTemplate.Apply(window, left.GetComponent<Image>(), right.GetComponent<Image>(),
                area, speakerName, speakerRole, dialogue, truth, lie, next);
        }

        private RectTransform DialogueCard(string name, Vector2 min, Vector2 max)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(window, false);
            DLWMarketUi.SetAnchors(image.rectTransform, min, max);
            image.color = new Color(.025f,.05f,.075f,.96f);
            image.raycastTarget = false;
            DLWPhoneHudStyle.GlassPanel(image, 26f);
            return image.rectTransform;
        }

        private void Close()
        {
            docking = false;
            if (window != null && window != embedded) window.gameObject.SetActive(false);
            capsuleSuspension?.Dispose();
            zoomSuspension?.Dispose();
            transitSuspension?.Dispose();
            capsuleSuspension = zoomSuspension = transitSuspension = null;
        }

        private void LeaveDialogue()
        {
            SceneMusicController.SetHiveAmbience(this, false);
            if (slumsQuestWindow != null) ReturnToSlumsConversation();
            CloseSector34Introduction();
            Close();
            if (slumsStationWindow != null)
            {
                slumsStationWindow.gameObject.SetActive(false);
                Destroy(slumsStationWindow.gameObject);
                slumsStationWindow = null;
                slumsContactWindow = null;
                if (stationRestoreButton != null) Destroy(stationRestoreButton.gameObject);
                stationRestoreButton = null;
                embedded = window = null;
            }
            if (storyDock != null && !storyDock.Exit()) storyDock.Cancel();
        }

        private void Render()
        {
            SetAnswerMarker(next, "");
            SetAnswerMarker(truth, "");
            bool noraOffer = !slums && window == embedded && openedStep == 0 && CampaignProgress == 0;
            if (noraOffer && lines != null && lines.Length == 4)
            {
                dialogue.text = lineIndex == 0 ? lines[0].text : lines[2].text + "\n\n" + lines[3].text;
                if (dialogueScroll != null) dialogueScroll.verticalNormalizedPosition = 1f;
                truth.gameObject.SetActive(lineIndex == 0);
                truth.GetComponentInChildren<TMP_Text>(true).text = lines[1].text;
                lie.gameObject.SetActive(false);
                next.gameObject.SetActive(true);
                next.GetComponentInChildren<TMP_Text>(true).text = "Я найду Лину";
                SetAnswerMarker(next, "!");
                SetAnswerMarker(truth, lineIndex == 0 ? UnreadNoraMarker("last-seen") : "");
                return;
            }
            truth.GetComponentInChildren<TMP_Text>(true).text = "Сказать правду";
            if (slums)
            {
                RenderSlumsQuest();
                return;
            }
            bool atEnd = lines == null || lineIndex >= lines.Length;
            if (!atEnd)
            {
                Line line = lines[lineIndex];
                dialogue.text = string.IsNullOrEmpty(line.speaker) ? line.text : "<b>" + line.speaker + "</b>\n\n" + line.text;
                if (dialogueScroll != null) dialogueScroll.verticalNormalizedPosition = 1f;
            }
            bool choose = atEnd && CampaignStep?.action == "choice" && pendingChoice == null;
            truth.gameObject.SetActive(choose);
            lie.gameObject.SetActive(choose);
            next.gameObject.SetActive(!choose);
            next.GetComponentInChildren<TMP_Text>(true).text = atEnd ? ((slums || lanter) && CampaignProgress == 0 || slums && CampaignProgress == FamilyStart ? GameLocalization.Text("dlw.slums.quest.accept") : GameLocalization.Text("dlw.slums.quest.finish")) : "Далее";
        }

        private void PlayWorkCargoSound()
        {
            if (AppSettings.I != null && !AppSettings.I.SoundEnabled) return;
            AudioClip clip = global::DownloadedResources.Load<AudioClip>("DynastyLegacy/Audio/mixkit-electric-pop-2365");
            if (clip == null) return;
            AudioSource source = GetComponent<AudioSource>();
            if (source == null) source = gameObject.AddComponent<AudioSource>();
            source.spatialBlend = 0f;
            source.PlayOneShot(clip, .7f);
        }

        private void PlayQuestSound()
        {
            if (AppSettings.I != null && !AppSettings.I.SoundEnabled) return;
            AudioClip clip = global::DownloadedResources.Load<AudioClip>("DynastyLegacy/forquests");
            if (clip == null) return;
            AudioSource source = GetComponent<AudioSource>();
            if (source == null) source = gameObject.AddComponent<AudioSource>();
            source.spatialBlend = 0f;
            source.Stop();
            source.PlayOneShot(clip);
        }

        private void RenderSlumsQuest()
        {
            LayoutSlumsAnswers();
            bool offer = slumsQuestWindow == null && (openedStep == 0 || openedStep == FamilyStart);
            string title = openedStep < FamilyStart ? GameLocalization.Text("dlw.slums.quest.intro") : GameLocalization.Text("dlw.slums.quest.family");
            var text = new System.Text.StringBuilder("<b>").Append(title).Append("</b>");
            if (openedStep == FamilyStart && offer)
                text.Append("\n<color=#FFC74D>").Append(GameLocalization.Text("dlw.slums.service.housing_reward")).Append("</color>");
            if (openedStep == 0)
                text.Append("\n<color=#FFC74D>").Append(GameLocalization.Text("dlw.slums.quest.reward")).Append("</color>");
            if (offer)
            {
                dialogue.text = text.Append("\n\n").Append(GameLocalization.Text(openedStep == 0
                    ? "dlw.slums.quest.intro_offer" : "dlw.slums.quest.family_offer")).ToString();
                if (dialogueScroll != null)
                {
                    DLWMarketUi.SetAnchors((RectTransform)dialogueScroll.transform,
                        new Vector2(.035f,.36f), new Vector2(.965f,.95f));
                    dialogueScroll.verticalNormalizedPosition = 1f;
                }
                lie.gameObject.SetActive(false);
                DLWMarketUi.SetAnchors(next.image.rectTransform, new Vector2(.045f,.21f), new Vector2(.955f,.33f));
                DLWMarketUi.SetAnchors(truth.image.rectTransform, new Vector2(.045f,.07f), new Vector2(.955f,.19f));
                NoraOption(next, GameLocalization.Text("dlw.slums.quest.accept"), () =>
                {
                    if (BlockCollectorQuestAcceptance()) return;
                    PlayQuestSound();
                    StartSlumsDialogue();
                }, "!");
                NoraOption(truth, GameLocalization.Text("dlw.slums.quest.back"), ShowSlumsConversation);
                ShowRadaQuestDetails(title);
                return;
            }
            string reply = null;
            while (lines != null && lineIndex < lines.Length)
            {
                Line line = lines[lineIndex++];
                if (string.Equals(line.speaker, "Игрок", StringComparison.Ordinal))
                {
                    reply = line.LocalizedText;
                    break;
                }
                text.Append("\n\n").Append(line.LocalizedText);
            }
            dialogue.text = text.ToString();
            if (dialogueScroll != null) dialogueScroll.verticalNormalizedPosition = 1f;
            truth.gameObject.SetActive(false);
            lie.gameObject.SetActive(false);
            if (reply == null)
            {
                string actionKey = openedStep == FamilyStart + 1 ? "dlw.slums.quest.take_cartridge" :
                    openedStep == FamilyStart + 2 ? "dlw.slums.quest.give_cartridge" :
                    "dlw.slums.quest.finish";
                NoraOption(next, GameLocalization.Text(actionKey), Advance, ActiveQuestMarker);
            }
            else
            {
                NoraOption(next, reply, RenderSlumsQuest);
                DLWMarketUi.SetAnchors(next.image.rectTransform, new Vector2(.045f,.04f), new Vector2(.955f,.32f));
                TMP_Text replyLabel = next.GetComponentInChildren<TMP_Text>(true);
                replyLabel.textWrappingMode = TextWrappingModes.Normal;
                replyLabel.overflowMode = TextOverflowModes.Overflow;
                replyLabel.enableAutoSizing = true;
                replyLabel.fontSizeMin = 18f;
                replyLabel.fontSizeMax = 30f;
            }
        }

        private void Choose(string choice, Line[] branch)
        {
            if (!slums && window == embedded && openedStep == 0 && CampaignProgress == 0)
            {
                MarkNoraTopicRead("last-seen");
                lineIndex = 1;
                Render();
                return;
            }
            pendingChoice = choice;
            lines = branch;
            lineIndex = 0;
            Render();
        }

        [Serializable] private sealed class RadaRequest { public string characterId; public int step; public int questVersion=2; }
        [Serializable] private sealed class NeedRewardBreakdown { public int baseSolars,bonusSolars,totalSolars; public float questRewardPercent; }
        [Serializable] private sealed class RadaResponse
        {
            public long questResetRevision;
            public string firstStepResetRevision;
            public string familyBusinessResetRevision;
            public bool success;
            public string characterId;
            public int radaQuestProgress;
            public int questVersion;
            public bool slumsFirstStepRewardClaimed, familyRewardPending;
            public NeedRewardBreakdown rewardPreview,needReward;
            public DLWOnlineImperialWalletSnapshot wallet;
        }

        private IEnumerator RestoreRadaProgress()
        {
            float deadline = Time.realtimeSinceStartup + 12f;
            while (SaveKey == null && Time.realtimeSinceStartup < deadline) yield return null;
            string key = SaveKey;
            string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            string token = ProfileService.GetCurrentSessionToken();
            if (key == null || string.IsNullOrEmpty(token)) yield break;
            string url = BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, "/dynasty/world/characters/rada-quest?questVersion=2");
            using var request = UnityWebRequest.Get(url);
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, token);
            request.timeout = 8;
            yield return request.SendWebRequest();
            if (SaveKey != key || token != ProfileService.GetCurrentSessionToken() ||
                BackendEndpoints.RequestFailed(request)) yield break;
            RadaResponse response;
            try { response = JsonUtility.FromJson<RadaResponse>(request.downloadHandler.text); }
            catch (ArgumentException) { yield break; }
            if (response?.success != true || response.characterId != character) yield break;
            ApplySemQuestReset(response.questResetRevision);
            ApplyFirstStepReplay(response.firstStepResetRevision);
            if(!string.IsNullOrEmpty(response.familyBusinessResetRevision) &&
                PlayerPrefs.GetString(key+".familyResetRevision","")!=response.familyBusinessResetRevision)
            {
                PlayerPrefs.SetInt(key+".slums",FamilyStart);
                PlayerPrefs.DeleteKey(key+".slums.familyResultSeen");
                PlayerPrefs.SetString(key+".familyResetRevision",response.familyBusinessResetRevision);
            }
            int serverStep = response.radaQuestProgress;
            // The server reserves FamilyStart for the intro reward claim; later steps include that gate.
            int dialogueStep = response.familyRewardPending && serverStep==FamilyStart+5 ? FamilyStart+3 :
                serverStep >= FamilyStart+6 ? FamilyStart+5 :
                Mathf.Clamp(serverStep > FamilyStart ? serverStep - 1 : serverStep, 0, campaign.steps.Length);
            string slumsKey = key + ".slums";
            if (dialogueStep > PlayerPrefs.GetInt(slumsKey, 0)) PlayerPrefs.SetInt(slumsKey, dialogueStep);
            // A replay revision resets the client tutorial while keeping the paid reward receipt.
            // Do not let that historical receipt immediately hide navigation again.
            if (response.slumsFirstStepRewardClaimed &&
                !(response.radaQuestProgress == 0 && !string.IsNullOrEmpty(response.firstStepResetRevision)))
                PlayerPrefs.SetInt(slumsKey + ".firstStepResultSeen", 1);
            if (serverStep > FamilyStart) PlayerPrefs.SetInt(slumsKey + ".introResultSeen", 1);
            if (serverStep >= FamilyStart+6 && !response.familyRewardPending) PlayerPrefs.SetInt(slumsKey + ".familyResultSeen", 1);
            PlayerPrefs.Save();
        }

        private IEnumerator SaveRadaStep(int step, Action confirmed, Button button)
        {
            if (button == null || !button.interactable) yield break;
            button.interactable = false;
            string key = CampaignKey;
            string token = ProfileService.GetCurrentSessionToken();
            string url = BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, "/dynasty/world/characters/rada-quest");
            using var request = new UnityWebRequest(url, "POST");
            request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(
                new RadaRequest { characterId = DLWOnlineCharacterRosterService.ActiveCharacterId, step = step, questVersion=2 })));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, token);
            request.timeout = 8;
            yield return request.SendWebRequest();
            if (button == null) yield break;
            button.interactable = true;
            if (CampaignKey != key || token != ProfileService.GetCurrentSessionToken()) yield break;
            if (!BackendEndpoints.RequestFailed(request))
            {
                var response = JsonUtility.FromJson<RadaResponse>(request.downloadHandler.text);
                if (response != null && response.success)
                {
                    DLWImperialCurrencyService.ApplyServer(response.wallet);
                    DLWScrapPickupFeed.RefreshQuestItems();
                    if(step==FamilyStart)StartCoroutine(FetchSlumsReputation(_=>{}));
                    confirmed();
                    if(response.needReward!=null && response.needReward.bonusSolars>0)
                        DLWNeedEffectNotice.Show(ui,GameLocalization.Format("dlw.active_effects.quest_bonus",response.needReward.bonusSolars));
                    yield break;
                }
            }
            var caption = button.GetComponentInChildren<TMP_Text>();
            if (caption != null) caption.text = GameLocalization.Text("dlw.slums.quest.retry");
        }

        private void Advance()
        {
            if (openKey != CampaignKey || openedStep != CampaignProgress || CampaignStep == null) { Close(); return; }
            if (!slums && !(window == embedded && openedStep == 0) && lines != null && lineIndex < lines.Length)
            {
                lineIndex++;
                Render();
                return;
            }
            if (CampaignStep.action == "choice" && pendingChoice == null) return;
            if (slums)
            {
                StartCoroutine(SaveRadaStep(openedStep < FamilyStart ? openedStep : openedStep + 1, CompleteStep, next));
                return;
            }
            CompleteStep();
        }

        private void CompleteStep()
        {
            if (pendingChoice != null) PlayerPrefs.SetString(openKey + ".choice", pendingChoice);
            if ((slums && openedStep > 0 && openedStep < FamilyStart - 1) ||
                (slums && openedStep > FamilyStart && openedStep < campaign.steps.Length - 1) ||
                (lanter && openedStep == 0))
                PlayQuestSound();
            PlayerPrefs.SetInt(openKey, openedStep + 1);
            PlayerPrefs.Save();
            if (slums && openedStep == FamilyStart - 1)
            {
                ShowSlumsIntroCompleted();
                return;
            }
            if (slums && openedStep == campaign.steps.Length - 1)
            {
                ShowSlumsIntroCompleted(family: true);
                return;
            }
            if (window == embedded && embeddedCompleted != null)
            {
                embeddedCompleted();
                return;
            }
            if (window == embedded) ShowNoraJobs();
            LeaveDialogue();
        }

        private void OnDestroy()
        {
            if(newHomeGiftWindow!=null)Destroy(newHomeGiftWindow.gameObject);
            DLWWorldInteractionSelection.Selected -= CollapseSlumsHintForSelection;
            CloseSector34Introduction();
            if(familyBusinessWindow!=null)Destroy(familyBusinessWindow.gameObject);
            if(familyBusinessRewardWindow!=null)Destroy(familyBusinessRewardWindow.gameObject);
            ReleaseAsyaRepairPresentation();
            SceneMusicController.SetHiveAmbience(this, false);
            if (slumsIntroResult != null) Destroy(slumsIntroResult.gameObject);
            if (slumsQuestWindow != null) Destroy(slumsQuestWindow.gameObject);
            if (storyDock != null) storyDock.Cancel();
            if (slumsStationWindow != null) Destroy(slumsStationWindow.gameObject);
            Close();
            if (window != null && window != embedded) Destroy(window.gameObject);
            if (objectiveGroup != null) Destroy(objectiveGroup.gameObject);
        }
    }
}
