using System;
using System.Collections;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed partial class DLWQuestLogRuntime : MonoBehaviour
    {
        private const string CitizenshipStatePath = "/imperial/citizenship";
        private const string CivicDutyStatePath = "/imperial/unity-share";
        private static readonly Color Ink = new Color(0.006f, 0.014f, 0.024f, 0.995f);
        private static readonly Color Panel = new Color(0.018f, 0.047f, 0.062f, 0.985f);
        private static readonly Color Gold = new Color(.82f, .72f, .49f, 1f);
        private static readonly Color Cyan = new Color(0.24f, 0.84f, 1f, 1f);
        private static readonly Color Ivory = new Color(0.94f, 0.95f, 0.91f, 1f);
        private static readonly Color Green = new Color(0.3f, 0.88f, 0.55f, 1f);
        private static readonly Color Red = new Color(1f, 0.34f, 0.27f, 1f);
        private static readonly Color Muted = new Color(0.45f, 0.55f, 0.61f, 1f);

        [Serializable] private sealed class CitizenshipRequirements
        {
            public long currentReputation;
            public long requiredReputation;
            public long currentContracts;
            public long requiredContracts;
            public long currentEarnedSolars;
            public long currentEarnedMilliSolars;
            public long requiredEarnedSolars;
            public long currentDeliveries;
            public long requiredDeliveries;
            public long currentMiningCycles;
            public long requiredMiningCycles;
            public long currentPatrolCycles;
            public long requiredPatrolCycles;
            public bool hasResidentialHive;
            public bool applicantAvailable;
            public bool reputationMet;
            public bool contractsMet;
            public bool earnedSolarsMet;
            public bool deliveriesMet;
            public bool miningMet;
            public bool patrolMet;
            public bool allRequirementsMet;
        }

        [Serializable] private sealed class CitizenshipState
        {
            public bool success;
            public string error;
            public string status;
            public string displayStatus;
            public bool isCitizen;
            public bool isResident;
            public bool canApply;
            public string citizenshipGrantedAt;
            public CitizenshipRequirements requirements;
        }

        [Serializable] private sealed class DutyWeights
        {
            public int delivery;
            public int mining;
            public int patrol;
        }

        [Serializable] private sealed class CivicDutyState
        {
            public bool success;
            public string error;
            public bool isCitizen;
            public int characterCount;
            public int requiredDutyPoints;
            public int earnedDutyPoints;
            public int claimUnits;
            public bool dutyMet;
            public bool timeReady;
            public bool canClaim;
            public long nextClaimUnix;
            public string lastClaimedAt;
            public int secondsUntilClaim;
            public DutyWeights dutyWeights;
        }

        private enum QuestPage
        {
            Citizenship,
            CivicDuty,
            IceTraining, OreTraining, AgrarianTraining, Geology,
            CivicDutyHistory,
            MissingChild, SlumsIntro, FamilyBusiness, NewHome, Lanter, SpyIntro, SpyCourierWork, OldSign, AsyaRange,
            MiranProcessing, MiranMechanics, AsyaFieldRepair, SemLogistics, WarmCircuitElectronics, WarmCircuitDiagnostics, WarmCircuitMaterials,
        }

        private RectTransform safeArea;
        private RectTransform world;
        private GameObject window;
        private Button openButton;
        private Button refreshButton;
        private Button citizenshipCardButton;
        private Button civicDutyCardButton;
        private TMP_Text citizenshipCard;
        private Button missingChildCard, slumsIntroCard, familyBusinessCard, newHomeCard, lanterCard, spyIntroCard;
        private Button spyCourierCard, oldSignCard, asyaRangeCard, miranProcessingCard, miranMechanicsCard;
        private Button asyaFieldRepairCard, semLogisticsCard;
        private TMP_Text civicDutyCard;
        private Button iceTrainingCardButton;
        private TMP_Text iceTrainingCard;
        private DLWIceTrainingResponse iceTraining;
        private bool iceTrainingInFlight;
        private int iceTrainingGeneration;
        private string iceTrainingCharacter, iceTrainingSession;
        private Button oreTrainingCardButton;
        private TMP_Text oreTrainingCard;
        private Button geologyCardButton; private TMP_Text geologyCard; private bool geologyReading;
        private Button navigateQuestButton;
        private bool questNavigationReading;
        private static string routeCharacter,routeSession,routeScene,routeStation,routeMentor;
        private static int questRouteSerial;
        private DLWIceTrainingResponse oreTraining;
        private bool oreTrainingInFlight;
        private int oreTrainingGeneration;
        private string oreTrainingCharacter, oreTrainingSession;
        private DLWIceTrainingResponse agrarianTraining;
        private bool agrarianTrainingInFlight;
        private int agrarianTrainingGeneration;
        private string agrarianTrainingCharacter, agrarianTrainingSession;
        private Button agrarianTrainingCardButton;
        private TMP_Text agrarianTrainingCard;
        private TMP_Text questTitle;
        private TMP_Text objectiveTitle;
        private TMP_Text questState;
        private TMP_Text description;
        private TMP_Text checklist;
        private TMP_Text objective;
        private TMP_Text notice;
        private DLWPlayerCapsuleController capsule;
        private DLWOrbitalZoomController zoom;
        private DLWOrbitalTransitSystem transit;
        private bool requestInFlight;
        private bool controlsCaptured;
        private DLWControlSuspension capsuleSuspension,zoomSuspension,transitSuspension;
        private float nextTimerRefresh;
        private QuestPage selectedPage;
        private CitizenshipState citizenship;
        private CivicDutyState civicDuty;
        private bool showingCompleted;
        private bool hasVisibleQuest;
        private Button activeTab, completedTab, dutyHistoryCardButton;
        private TMP_Text activeTabLabel, completedTabLabel, listHeading, emptyList, dutyHistoryCard;
        private GameObject detailPanel;
        private ScrollRect detailScroll;
        private int stateGeneration;
        private string stateSession;
        private Button cancelQuestButton, confirmCancelButton;
        private GameObject cancelConfirmation;
        private TMP_Text cancelMessage;
        private bool cancellationInFlight;
        private string cancelCharacter, cancelSession, cancelTransaction;
        private long cancelRevision;
        private bool miranJournalReading;

        internal static void Create(RectTransform safeAreaRoot, RectTransform worldRoot)
        {
            if (safeAreaRoot == null || worldRoot == null) return;
            DLWQuestLogRuntime existing = safeAreaRoot.GetComponent<DLWQuestLogRuntime>();
            if (existing != null)
            {
                existing.RebindWorld(worldRoot);
                return;
            }
            DLWQuestLogRuntime runtime = safeAreaRoot.gameObject.AddComponent<DLWQuestLogRuntime>();
            runtime.safeArea = safeAreaRoot;
            runtime.world = worldRoot;
            runtime.ResolveControls();
            runtime.BuildLauncher();
            DLWGeologyService.Changed+=runtime.UpdateQuestCards;
            DLWGeologyRuntime.Create(worldRoot,safeAreaRoot);
        }

        private void RebindWorld(RectTransform worldRoot)
        {
            if (world == worldRoot) return;
            world = worldRoot;
            ResolveControls();
            InvalidateCachedWindowForThemeChange();
        }

        private void Update()
        {
            if (controlsCaptured && (window == null || !window.activeInHierarchy)) RestoreControls();
            ContinueQuestRoute();
            if (cancelConfirmation != null && cancelConfirmation.activeSelf &&
                (cancelCharacter != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                 cancelSession != ProfileService.GetCurrentSessionToken()))
                CloseCancelConfirmation();
            if (window != null && window.activeSelf && EnsureSession()) Refresh();
            if (window != null && window.activeSelf &&
                (iceTrainingCharacter != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                 iceTrainingSession != ProfileService.GetCurrentSessionToken()))
            {
                InvalidateIceTraining(); InvalidateOreTraining(); InvalidateAgrarianTraining();
                LoadIceTraining(); LoadOreTraining(); LoadAgrarianTraining(); LoadGeology();
            }
            if (window == null || !window.activeSelf || Time.unscaledTime < nextTimerRefresh) return;
            nextTimerRefresh = Time.unscaledTime + 1f;
            if (civicDuty?.success == true) RefreshCivicDutyTimer(civicDuty);
            UpdateQuestCards();
        }

        private void OnDestroy() { DLWGeologyService.Changed-=UpdateQuestCards; RestoreControls(); }
        private void OnDisable() => RestoreControls();

        private void BuildLauncher()
        {
            openButton = CreateButton(safeArea, "OpenQuestLog", GameLocalization.Text("dlw.hud.quests"), OpenWindow, Gold);
            DLWCollapsibleHudColumns.RegisterPersistentShortcut(openButton.image.rectTransform,
                DLWCollapsibleHudColumns.Side.Left, 4, true);
        }

        private void BuildWindow()
        {
            Image root = CreatePanel(safeArea, "QuestLogWindow", Ink, Gold, 2f);
            bool slumsSkin = ShouldUseSlumsJournalSkin();
            Stretch(root.rectTransform, slumsSkin ? Vector2.zero : new Vector2(32f, 26f),
                slumsSkin ? Vector2.zero : new Vector2(-32f, -26f));
            window = root.gameObject;
            DLWGameplayModalGuard.Attach(window);
            TMP_Text title = CreateText(root.rectTransform, "Title", GameLocalization.Text("dlw.journal.0"), 36f,
                FontStyles.Bold, TextAlignmentOptions.Left, Ivory);
            Anchor(title.rectTransform, new Vector2(.035f, .90f), new Vector2(.74f, .975f));
            Button close = HeaderIcon(root.rectTransform, "CloseQuestLog", "close", CloseWindow, Red, -24f);
            refreshButton = HeaderIcon(root.rectTransform, "RefreshQuest", "refresh", Refresh, Cyan, -108f);

            activeTab = CreateButton(root.rectTransform, "ActiveTab", GameLocalization.Text("dlw.journal.1"), () => SelectTab(false), Cyan);
            completedTab = CreateButton(root.rectTransform, "CompletedTab", GameLocalization.Text("dlw.journal.2"), () => SelectTab(true), Gold);
            Anchor(activeTab.image.rectTransform, new Vector2(.035f, .775f), new Vector2(.35f, slumsSkin ? .85f : .88f));
            Anchor(completedTab.image.rectTransform, new Vector2(.37f, .775f), new Vector2(.70f, slumsSkin ? .85f : .88f));
            activeTabLabel = activeTab.GetComponentInChildren<TMP_Text>();
            completedTabLabel = completedTab.GetComponentInChildren<TMP_Text>();
            TabIcon(activeTab, "quest");
            TabIcon(completedTab, "check");

            Image list = CreatePanel(root.rectTransform, "QuestList", Panel, Cyan);
            Anchor(list.rectTransform, new Vector2(.035f, .13f), new Vector2(.335f, .75f));
            listHeading = CreateText(list.rectTransform, "Title", GameLocalization.Text("dlw.journal.3"), 24f,
                FontStyles.Bold, TextAlignmentOptions.Left, Cyan);
            Anchor(listHeading.rectTransform, new Vector2(.065f, .87f), new Vector2(.94f, .975f));
            citizenshipCardButton = QuestCard(list.rectTransform, "CitizenshipQuest", QuestPage.Citizenship, out citizenshipCard);
            civicDutyCardButton = QuestCard(list.rectTransform, "CivicDutyQuest", QuestPage.CivicDuty, out civicDutyCard);
            iceTrainingCardButton = QuestCard(list.rectTransform, "IceTrainingQuest", QuestPage.IceTraining, out iceTrainingCard);
            oreTrainingCardButton = QuestCard(list.rectTransform, "OreTrainingQuest", QuestPage.OreTraining, out oreTrainingCard);
            agrarianTrainingCardButton = QuestCard(list.rectTransform, "AgrarianTrainingQuest", QuestPage.AgrarianTraining, out agrarianTrainingCard);
            geologyCardButton=QuestCard(list.rectTransform,"GeologyQuest",QuestPage.Geology,out geologyCard);
            dutyHistoryCardButton = QuestCard(list.rectTransform, "CivicDutyHistory", QuestPage.CivicDutyHistory, out dutyHistoryCard);
            missingChildCard = QuestCard(list.rectTransform, "MissingChildQuest", QuestPage.MissingChild, out TMP_Text missingChildLabel);
            missingChildLabel.text = "Пропавший ребёнок";
            slumsIntroCard = QuestCard(list.rectTransform, "SlumsIntro", QuestPage.SlumsIntro, out TMP_Text introLabel);
            introLabel.text = GameLocalization.Text(DLWMissingChildQuest.FirstStepPending ? "dlw.slums.quest.first_step" : "dlw.slums.quest.intro");
            familyBusinessCard = QuestCard(list.rectTransform, "FamilyBusiness", QuestPage.FamilyBusiness, out TMP_Text familyLabel);
            familyLabel.text = GameLocalization.Text("dlw.slums.quest.family");
            newHomeCard = QuestCard(list.rectTransform, "NewHome", QuestPage.NewHome, out TMP_Text homeLabel);
            homeLabel.text = GameLocalization.Text("dlw.slums.home.title");
            lanterCard = QuestCard(list.rectTransform, "LanterStory", QuestPage.Lanter, out TMP_Text lanterLabel);
            lanterLabel.text = "Готов к вылету";
            spyIntroCard = QuestCard(list.rectTransform, "SpyIntroQuest", QuestPage.SpyIntro, out TMP_Text spyLabel);
            oldSignCard = QuestCard(list.rectTransform, "OldSignQuest", QuestPage.OldSign, out TMP_Text oldSignLabel);
            oldSignLabel.text = GameLocalization.Text("dlw.slums.old_sign.title");
            asyaRangeCard = QuestCard(list.rectTransform, "AsyaRangeQuest", QuestPage.AsyaRange, out TMP_Text asyaRangeLabel);
            asyaRangeLabel.text = GameLocalization.Text("dlw.slums.asya_range.title");
            asyaFieldRepairCard = QuestCard(list.rectTransform, "AsyaFieldRepairQuest", QuestPage.AsyaFieldRepair, out _);
            semLogisticsCard = QuestCard(list.rectTransform, "SemLogisticsQuest", QuestPage.SemLogistics, out _);
            miranProcessingCard = QuestCard(list.rectTransform, "MiranProcessingQuest", QuestPage.MiranProcessing, out _);
            miranMechanicsCard = QuestCard(list.rectTransform, "MiranMechanicsQuest", QuestPage.MiranMechanics, out _);
            CreateWarmCircuitQuestCards(list.rectTransform);
            spyLabel.text = GameLocalization.Text("dlw.spy.station.intro_title");
            spyCourierCard = QuestCard(list.rectTransform, "SpyCourierWork", QuestPage.SpyCourierWork, out _);
            emptyList = CreateText(list.rectTransform, "EmptyList", "", 26f,
                FontStyles.Normal, TextAlignmentOptions.Center, Muted);
            Anchor(emptyList.rectTransform, new Vector2(.08f, .25f), new Vector2(.92f, .78f));

            Image detail = CreatePanel(root.rectTransform, "QuestDetail", Panel, Gold);
            detailPanel = detail.gameObject;
            Anchor(detail.rectTransform, new Vector2(.355f, .13f), new Vector2(.965f, .75f));
            questTitle = CreateText(detail.rectTransform, "Title", "", 30f,
                FontStyles.Bold, TextAlignmentOptions.Left, Gold);
            Anchor(questTitle.rectTransform, new Vector2(.04f, .83f), new Vector2(.96f, .975f));
            navigateQuestButton=HeaderIcon(detail.rectTransform,"NavigateToQuestMentor","navigation",NavigateToQuestMentor,Cyan,-18f);
            navigateQuestButton.gameObject.SetActive(false);
            questState = CreateText(detail.rectTransform, "State", "", 22f,
                FontStyles.Bold, TextAlignmentOptions.Left, Cyan);
            Anchor(questState.rectTransform, new Vector2(.04f, .745f), new Vector2(.96f, .83f));

            Image viewport = CreateImage(detail.rectTransform, "ReadingViewport", new Color(0, 0, 0, .12f));
            Anchor(viewport.rectTransform, new Vector2(.04f, .04f), new Vector2(.96f, .72f));
            viewport.gameObject.AddComponent<RectMask2D>();
            detailScroll = viewport.gameObject.AddComponent<ScrollRect>();
            detailScroll.horizontal = false;
            detailScroll.movementType = ScrollRect.MovementType.Clamped;
            detailScroll.scrollSensitivity = 35f;
            detailScroll.viewport = viewport.rectTransform;
            RectTransform content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(viewport.transform, false);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one;
            content.pivot = new Vector2(.5f, 1); content.sizeDelta = Vector2.zero;
            content.offsetMin = new Vector2(12, 0); content.offsetMax = new Vector2(-22, 0);
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 12, 20);
            layout.spacing = 18f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            detailScroll.content = content;
            description = ReadingBlock(content, "Description", Ivory, false);
            checklist = ReadingBlock(content, "Checklist", Ivory, false);
            objectiveTitle = ReadingBlock(content, "ObjectiveTitle", Gold, true);
            objective = ReadingBlock(content, "Text", Ivory, false);
            Image track = CreateImage(viewport.transform, "ScrollTrack", new Color(.08f,.15f,.19f,.8f));
            Anchor(track.rectTransform, new Vector2(1,0), Vector2.one);
            track.rectTransform.offsetMin = new Vector2(-8, 4); track.rectTransform.offsetMax = new Vector2(0,-4);
            Image handle = CreateImage(track.transform, "Handle", Gold);
            Stretch(handle.rectTransform, Vector2.zero, Vector2.zero);
            var scrollbar = track.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect = handle.rectTransform; scrollbar.targetGraphic = handle;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            detailScroll.verticalScrollbar = scrollbar;
            detailScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            notice = CreateText(root.rectTransform, "Notice", "", 22f, FontStyles.Normal,
                TextAlignmentOptions.Left, Muted);
            Anchor(notice.rectTransform, new Vector2(.035f, .025f), new Vector2(.66f, .105f));
            cancelQuestButton = CreateButton(root.rectTransform, "CancelQuest", GameLocalization.Text("dlw.journal.ui.cancel"), OpenCancelConfirmation, Red);
            Anchor(cancelQuestButton.image.rectTransform, new Vector2(.68f, .025f), new Vector2(.965f, .105f));
            BuildCancelConfirmation(root.rectTransform);
            if (slumsSkin)
            {
                ApplySlumsJournalSkin(root.rectTransform, title, close, list, detail, viewport, content);
                DLWMenuScreenHeader.Attach(root.rectTransform, title, close, null, refreshButton);
            }
            selectedPage = QuestPage.Citizenship;
            UpdateQuestCards();
            window.SetActive(false);
        }

        private static TMP_Text ReadingBlock(Transform parent, string name, Color color, bool bold)
        {
            TMP_Text text = CreateText(parent, name, "", 26f,
                bold ? FontStyles.Bold : FontStyles.Normal, TextAlignmentOptions.TopLeft, color);
            text.enableAutoSizing = false;
            text.overflowMode = TextOverflowModes.Overflow;
            return text;
        }

        private Button QuestCard(RectTransform parent, string name, QuestPage page, out TMP_Text label)
        {
            Button card = CreateButton(parent, name, "", () => SelectQuest(page), Cyan);
            label = card.GetComponentInChildren<TMP_Text>();
            label.alignment = TextAlignmentOptions.Left;
            label.fontSize = 26f; label.fontSizeMin = 20f; label.fontSizeMax = 26f;
            label.enableAutoSizing = true;
            Stretch(label.rectTransform, new Vector2(22,14), new Vector2(-22,-14));
            return card;
        }

        private static Button HeaderIcon(RectTransform parent, string name, string iconKey,
            UnityEngine.Events.UnityAction action, Color color, float right)
        {
            Button button = CreateButton(parent, name, "", action, color);
            DLWPhoneHudStyle.ApplyGlass(button.image);
            var rect = button.image.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.sizeDelta = new Vector2(72,72); rect.anchoredPosition = new Vector2(right,-18);
            var icon = DLWPhoneHudStyle.Icon(rect, iconKey, color, 30f, 0f, "ControlIcon");
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = icon.rectTransform.pivot = new Vector2(.5f,.5f);
            icon.rectTransform.anchoredPosition = Vector2.zero;
            return button;
        }

        private static void TabIcon(Button button, string key)
        {
            var icon = DLWPhoneHudStyle.Icon(button.image.rectTransform, key, Cyan, 28f, 0f, "TabIcon");
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0,.5f);
            icon.rectTransform.anchoredPosition = new Vector2(30,0);
            Stretch(button.GetComponentInChildren<TMP_Text>().rectTransform, new Vector2(54,8), new Vector2(-12,-8));
        }

        private void OpenWindow()
        {
            InvalidateCachedWindowForThemeChange();
            if (window == null) BuildWindow();
            if (window.activeSelf) return;
            showingCompleted = false;
            CaptureControls();
            window.SetActive(true);
            window.transform.SetAsLastSibling();
            EnsureSession();
            Refresh();
        }

        internal void OpenNewHome()
        {
            OpenWindow();
            SelectTab(DLWMissingChildQuest.NewHomeCompleted);
            SelectQuest(QuestPage.NewHome);
        }

        internal void OpenAsyaRange()
        {
            OpenWindow();
            SelectTab(DLWMissingChildQuest.AsyaRangeStage == 3);
            SelectQuest(QuestPage.AsyaRange);
        }

        internal void OpenAsyaFieldRepair()
        {
            if (!DLWMissingChildQuest.TryGetAsyaFieldRepairJournal(world, out var state)) return;
            OpenWindow();
            SelectTab(state.completed);
            SelectQuest(QuestPage.AsyaFieldRepair);
        }

        internal void OpenSemLogistics()
        {
            if (!DLWMissingChildQuest.TryGetSemLogisticsJournal(world, out bool completed, out _)) return;
            OpenWindow();
            SelectTab(completed);
            SelectQuest(QuestPage.SemLogistics);
        }

        internal void OpenOldSign()
        {
            OpenWindow();
            SelectTab(DLWMissingChildQuest.OldSignStage == 4);
            SelectQuest(QuestPage.OldSign);
        }

        internal void OpenMiranQuest(string skillId)
        {
            QuestPage page = skillId == "mechanics" ? QuestPage.MiranMechanics : QuestPage.MiranProcessing;
            OpenWindow();
            int stage = MiranStage(page);
            SelectTab(stage == 4);
            SelectQuest(page);
        }

        internal void OpenSpyIntro()
        {
            OpenWindow();
            bool work = DLWSpyContracts.CourierWorkActive;
            SelectTab(!work && DLWSpyContracts.IntroCompleted);
            SelectQuest(work ? QuestPage.SpyCourierWork : QuestPage.SpyIntro);
        }

        internal void OpenStory(bool slums, bool family, bool lanter)
        {
            OpenWindow();
            SelectTab(false);
            SelectQuest(lanter ? QuestPage.Lanter : !slums ? QuestPage.MissingChild :
                family ? QuestPage.FamilyBusiness : QuestPage.SlumsIntro);
        }

        private void CloseWindow()
        {
            if (cancellationInFlight) return;
            CloseCancelConfirmation();
            if (window != null) window.SetActive(false);
            InvalidateIceTraining(); InvalidateOreTraining(); InvalidateAgrarianTraining();
            RestoreControls();
        }

        private void Refresh()
        {
            if (cancellationInFlight) return;
            if (!requestInFlight) StartCoroutine(LoadState());
            LoadIceTraining(); LoadOreTraining(); LoadAgrarianTraining(); LoadGeology();
            RefreshMiranJournal();
            RefreshWarmCircuitJournal();
        }

        private void RefreshMiranJournal()
        {
            if (miranJournalReading || cancellationInFlight) return;
            miranJournalReading = true;
            StartCoroutine(DLWMissingChildQuest.RefreshMiranJournal(() =>
            {
                if (this == null) return;
                miranJournalReading = false;
                UpdateQuestCards();
                if (selectedPage is QuestPage.MiranProcessing or QuestPage.MiranMechanics)
                    RenderSelectedQuest();
            }));
        }

        private bool EnsureSession()
        {
            string session = ProfileService.GetCurrentSessionToken();
            if (stateSession == session) return false;
            stateSession = session;
            stateGeneration++;
            requestInFlight = false;
            citizenship = null;
            civicDuty = null;
            InvalidateIceTraining(); InvalidateOreTraining(); InvalidateAgrarianTraining();
            return true;
        }

        private void InvalidateIceTraining()
        {
            iceTrainingGeneration++;
            iceTrainingInFlight = false;
            iceTraining = null;
            iceTrainingCharacter = DLWOnlineCharacterRosterService.ActiveCharacterId;
            iceTrainingSession = ProfileService.GetCurrentSessionToken();
            UpdateQuestCards();
            if (selectedPage == QuestPage.IceTraining) RenderIceTraining();
        }

        private void LoadIceTraining()
        {
            if (cancellationInFlight) return;
            if (iceTrainingCharacter != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                iceTrainingSession != ProfileService.GetCurrentSessionToken()) InvalidateIceTraining();
            if (iceTrainingInFlight) return;
            iceTrainingInFlight = true;
            int generation = ++iceTrainingGeneration;
            string character = iceTrainingCharacter;
            string session = iceTrainingSession;
            UpdateQuestCards();
            StartCoroutine(DLWIceTrainingService.Send("state", null, null, null, null, response =>
            {
                if (this == null || generation != iceTrainingGeneration ||
                    character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                    session != ProfileService.GetCurrentSessionToken()) return;
                iceTrainingInFlight = false;
                iceTraining = response != null && response.success && response.quest != null &&
                    response.quest.characterId == character ? response : null;
                UpdateQuestCards();
                if (selectedPage == QuestPage.IceTraining) RenderIceTraining();
            }));
        }

        private IEnumerator LoadState()
        {
            int generation = ++stateGeneration;
            string session = ProfileService.GetCurrentSessionToken();
            requestInFlight = true;
            refreshButton.interactable = false;
            notice.color = Gold;
            notice.text = GameLocalization.Text("dlw.journal.ui.sync");
            using UnityWebRequest citizenshipRequest = UnityWebRequest.Get(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, CitizenshipStatePath));
            using UnityWebRequest civicDutyRequest = UnityWebRequest.Get(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, CivicDutyStatePath));
            PrepareRequest(citizenshipRequest);
            PrepareRequest(civicDutyRequest);
            UnityWebRequestAsyncOperation citizenshipOperation = citizenshipRequest.SendWebRequest();
            UnityWebRequestAsyncOperation civicDutyOperation = civicDutyRequest.SendWebRequest();
            yield return citizenshipOperation;
            yield return civicDutyOperation;
            if (this == null || generation != stateGeneration ||
                session != ProfileService.GetCurrentSessionToken()) yield break;
            citizenship = ParseCitizenship(citizenshipRequest);
            civicDuty = ParseCivicDuty(civicDutyRequest);
            requestInFlight = false;
            refreshButton.interactable = true;
            UpdateQuestCards();
            if ((citizenship == null || !citizenship.success) &&
                (civicDuty == null || !civicDuty.success) && selectedPage != QuestPage.IceTraining)
            {
                notice.color = Red;
                notice.text = IsInvalidSession(citizenship, civicDuty)
                    ? GameLocalization.Text("dlw.journal.ui.session_expired")
                    : GameLocalization.Text("dlw.journal.ui.online_unavailable");
                yield break;
            }
            RenderSelectedQuest();
        }

        private void SelectQuest(QuestPage page)
        {
            if (cancellationInFlight) return;
            CloseCancelConfirmation();
            selectedPage = page;
            UpdateSelectionVisuals();
            RenderSelectedQuest();
            if (detailScroll != null) detailScroll.verticalNormalizedPosition = 1f;
        }

        private void SelectTab(bool completed)
        {
            if (cancellationInFlight) return;
            CloseCancelConfirmation();
            showingCompleted = completed;
            UpdateQuestCards();
            if (detailScroll != null) detailScroll.verticalNormalizedPosition = 1f;
        }

        private bool IsCompleted(QuestPage page)
        {
            if (page == QuestPage.SemLogistics)
                return DLWMissingChildQuest.TryGetSemLogisticsJournal(world, out var completed, out _) && completed;
            if (page == QuestPage.AsyaFieldRepair)
                return DLWMissingChildQuest.TryGetAsyaFieldRepairJournal(world, out var repair) && repair.completed;
            if (page == QuestPage.SpyIntro) return DLWSpyContracts.IntroCompleted;
            if (page == QuestPage.OldSign) return DLWMissingChildQuest.OldSignStage == 4;
            if (page == QuestPage.AsyaRange) return DLWMissingChildQuest.AsyaRangeStage == 3;
            if (page is QuestPage.MiranProcessing or QuestPage.MiranMechanics) return MiranStage(page) == 4;
            if (IsWarmCircuitPage(page)) return WarmCircuitStage(page) == 4;
            if (page == QuestPage.NewHome) return DLWMissingChildQuest.NewHomeCompleted;
            if(page==QuestPage.Geology)return DLWGeologyService.Current?.completed==true;
            if (page == QuestPage.Citizenship) return citizenship != null && citizenship.success && citizenship.isCitizen;
            if (page == QuestPage.CivicDutyHistory) return civicDuty != null && civicDuty.success &&
                !string.IsNullOrEmpty(civicDuty.lastClaimedAt);
            if (page == QuestPage.IceTraining) return iceTraining != null && iceTraining.success && iceTraining.quest != null &&
                iceTrainingCharacter == DLWOnlineCharacterRosterService.ActiveCharacterId &&
                iceTrainingSession == ProfileService.GetCurrentSessionToken() &&
                (iceTraining.quest.completed || iceTraining.quest.phase == "completed");
            if (page == QuestPage.OreTraining) return oreTraining != null && oreTraining.success && oreTraining.quest != null &&
                oreTrainingCharacter == DLWOnlineCharacterRosterService.ActiveCharacterId &&
                oreTrainingSession == ProfileService.GetCurrentSessionToken() &&
                (oreTraining.quest.completed || oreTraining.quest.phase == "completed");
            if (page == QuestPage.AgrarianTraining) return agrarianTraining != null && agrarianTraining.success && agrarianTraining.quest != null &&
                agrarianTrainingCharacter == DLWOnlineCharacterRosterService.ActiveCharacterId &&
                agrarianTrainingSession == ProfileService.GetCurrentSessionToken() &&
                (agrarianTraining.quest.completed || agrarianTraining.quest.phase == "completed");
            // Meeting the daily quota does not mean the reward has been collected.
            return false;
        }

        private static int MiranStage(QuestPage page) => DLWMissingChildQuest.MiranJournalStage(
            page == QuestPage.MiranMechanics ? "mechanics" : "processing");

        private static string MiranSkillId(QuestPage page) =>
            page == QuestPage.MiranMechanics ? "mechanics" : "processing";

        private void RenderAsyaFieldRepairJournal(DLWMissingChildQuest.AsyaFieldRepairJournalProjection state)
        {
            if (state == null)
            {
                RenderUnavailable(GameLocalization.Text("dlw.home.activity.loading"));
                return;
            }
            questTitle.text = GameLocalization.Text("dlw.slums.asya_field_repair.title");
            questState.text = GameLocalization.Text(state.completed ? "dlw.journal.9" : "dlw.journal.10");
            questState.color = state.completed ? Green : state.phase == "reward" ? Gold : Cyan;
            description.text = GameLocalization.Text("dlw.slums.asya_field_repair.description");
            checklist.text = GameLocalization.Format("dlw.slums.asya_field_repair.journal_progress",
                state.completedTargets, state.totalTargets);
            objectiveTitle.text = GameLocalization.Text(state.completed
                ? "dlw.journal.citizen.result" : "dlw.journal.citizen.objective");
            objective.text = state.objective;
            notice.color = state.completed ? Green : state.phase == "reward" ? Gold : Cyan;
            notice.text = state.rewardLine;
        }

        private void RenderMiranQuest(QuestPage page)
        {
            string skillId = MiranSkillId(page);
            string prefix = "dlw.slums.miran." + skillId;
            int stage = MiranStage(page);
            bool complete = stage == 4;
            questTitle.text = GameLocalization.Text(prefix + "_quest_title");
            questState.text = GameLocalization.Text(complete ? "dlw.journal.9" : "dlw.journal.10");
            questState.color = complete ? Green : stage == 3 ? Gold : Cyan;
            description.text = GameLocalization.Text(prefix + "_quest_text");
            objectiveTitle.text = GameLocalization.Text(complete ? "dlw.journal.citizen.result" : "dlw.journal.citizen.objective");
            switch (stage)
            {
                case 1:
                    checklist.text = GameLocalization.Text("dlw.slums.miran.quest_issued");
                    objective.text = DLWMissingChildQuest.MiranObjective(skillId);
                    notice.color = Cyan;
                    notice.text = "";
                    break;
                case 2:
                    checklist.text = GameLocalization.Text("dlw.slums.miran.quest_in_progress");
                    objective.text = GameLocalization.Text("dlw.slums.miran.station_required");
                    notice.color = Gold;
                    notice.text = "";
                    break;
                case 3:
                    checklist.text = GameLocalization.Text("dlw.slums.miran.journal_reward_ready");
                    objective.text = GameLocalization.Text("dlw.slums.miran.reward");
                    notice.color = Gold;
                    notice.text = "";
                    break;
                case 4:
                    checklist.text = GameLocalization.Text("dlw.slums.miran.unlocked");
                    objective.text = GameLocalization.Text("dlw.slums.miran.profession_reward");
                    notice.color = Green;
                    notice.text = "";
                    break;
                default:
                    RenderUnavailable("");
                    break;
            }
        }

        private void FilterQuestCards()
        {
            int active = 0, completed = 0;
            var visibleCards = new System.Collections.Generic.List<Button>();
            bool selectedVisible = false;
            QuestPage first = QuestPage.Citizenship;
            void Place(Button card, QuestPage page)
            {
                bool done = page == QuestPage.MissingChild ? DLWMissingChildQuest.Completed : IsCompleted(page);
                bool exists = page != QuestPage.CivicDutyHistory || done;
                // These are services/eligibility projections, not automatically accepted quests.
                // Citizenship has no acceptance state today: keep its completed record only.
                if(page==QuestPage.Citizenship)exists=citizenship?.success==true && citizenship.isCitizen;
                if(page==QuestPage.CivicDuty)exists=civicDuty?.success==true && civicDuty.isCitizen &&
                    civicDuty.earnedDutyPoints>0;
                if (page == QuestPage.MissingChild) exists = DLWMissingChildQuest.Started;
                if (page == QuestPage.SlumsIntro)
                {
                    exists = DLWMissingChildQuest.FirstStepPending || DLWMissingChildQuest.SlumsProgress > 0;
                    done = DLWMissingChildQuest.SlumsIntroDone;
                }
                if (page == QuestPage.FamilyBusiness)
                {
                    exists = DLWMissingChildQuest.SlumsProgress > DLWMissingChildQuest.FamilyStart;
                    done = DLWMissingChildQuest.FamilyDone;
                }
                if (page == QuestPage.NewHome) exists = DLWMissingChildQuest.NewHomeStage > 0 || DLWMissingChildQuest.NewHomeGiftActive;
                if (page == QuestPage.SpyIntro) exists = DLWSpyContracts.IntroActive || done;
                if (page == QuestPage.SpyCourierWork) exists = DLWSpyContracts.CourierWorkActive;
                if (page == QuestPage.OldSign) exists = DLWMissingChildQuest.OldSignStage > 0;
                if (page == QuestPage.AsyaRange) exists = DLWMissingChildQuest.AsyaRangeStage > 0;
                if (page == QuestPage.AsyaFieldRepair)
                    exists = DLWMissingChildQuest.TryGetAsyaFieldRepairJournal(world, out _);
                if (page == QuestPage.SemLogistics)
                    exists = DLWMissingChildQuest.TryGetSemLogisticsJournal(world, out _, out _);
                if (page is QuestPage.MiranProcessing or QuestPage.MiranMechanics) exists = MiranStage(page) > 0;
                if (IsWarmCircuitPage(page)) exists = WarmCircuitStage(page) > 0;
                if (page == QuestPage.Lanter)
                {
                    exists = DLWMissingChildQuest.LanterProgress > 0;
                    done = DLWMissingChildQuest.LanterDone;
                }
                if(page==QuestPage.Geology)exists=DLWGeologyService.Current?.started==true;
                if (page == QuestPage.IceTraining && iceTraining != null && iceTraining.success &&
                    iceTraining.quest != null && iceTraining.quest.phase == "not_started") exists = false;
                if (page == QuestPage.OreTraining && oreTraining != null && oreTraining.success &&
                    oreTraining.quest != null && oreTraining.quest.phase == "not_started") exists = false;
                if (page == QuestPage.AgrarianTraining) exists = agrarianTraining?.success == true && agrarianTraining.quest != null && agrarianTraining.quest.phase != "not_started";
                if (exists) { if (done) completed++; else active++; }
                bool visible = exists && done == showingCompleted;
                card.gameObject.SetActive(visible);
                if (!visible) return;
                if (visibleCards.Count == 0) first = page;
                selectedVisible |= selectedPage == page;
                visibleCards.Add(card);
            }
            Place(citizenshipCardButton, QuestPage.Citizenship);
            Place(civicDutyCardButton, QuestPage.CivicDuty);
            Place(iceTrainingCardButton, QuestPage.IceTraining);
            Place(oreTrainingCardButton, QuestPage.OreTraining);
            Place(agrarianTrainingCardButton, QuestPage.AgrarianTraining);
            Place(geologyCardButton, QuestPage.Geology);
            Place(dutyHistoryCardButton, QuestPage.CivicDutyHistory);
            Place(missingChildCard, QuestPage.MissingChild);
            Place(slumsIntroCard, QuestPage.SlumsIntro);
            Place(familyBusinessCard, QuestPage.FamilyBusiness);
            Place(newHomeCard, QuestPage.NewHome);
            Place(lanterCard, QuestPage.Lanter);
            Place(spyIntroCard, QuestPage.SpyIntro);
            spyCourierCard.GetComponentInChildren<TMP_Text>(true).text = DLWSpyContracts.CourierWorkTitle;
            Place(spyCourierCard, QuestPage.SpyCourierWork);
            Place(oldSignCard, QuestPage.OldSign);
            Place(asyaRangeCard, QuestPage.AsyaRange);
            Place(asyaFieldRepairCard, QuestPage.AsyaFieldRepair);
            Place(semLogisticsCard, QuestPage.SemLogistics);
            Place(miranProcessingCard, QuestPage.MiranProcessing);
            Place(miranMechanicsCard, QuestPage.MiranMechanics);
            Place(warmCircuitElectronicsCard, QuestPage.WarmCircuitElectronics);
            Place(warmCircuitDiagnosticsCard, QuestPage.WarmCircuitDiagnostics);
            Place(warmCircuitMaterialsCard, QuestPage.WarmCircuitMaterials);
            bool reserveSlumsCancel = slumsJournalArt != null && CanCancelSelectedQuest() &&
                !(selectedPage == QuestPage.SlumsIntro && DLWMissingChildQuest.FirstStepPending && !showingCompleted);
            float listBottom = reserveSlumsCancel ? .17f : .03f;
            float spacing = Mathf.Min(.13f, (.85f - listBottom) / Mathf.Max(1, visibleCards.Count));
            if(slumsJournalArt!=null)LayoutSlumsQuestCards(visibleCards,reserveSlumsCancel);
            else
            {
            for (int row = 0; row < visibleCards.Count; row++)
            {
                float top = .85f - row * spacing;
                Anchor(visibleCards[row].image.rectTransform, new Vector2(.045f, top - spacing + .015f), new Vector2(.955f, top));
            }
            }
            hasVisibleQuest = visibleCards.Count > 0;
            if (!selectedVisible && hasVisibleQuest)
            {
                selectedPage = first;
                if (detailScroll != null) detailScroll.verticalNormalizedPosition = 1f;
            }
            activeTabLabel.text = ("" + GameLocalization.Text("dlw.journal.1") + " · ") + active;
            completedTabLabel.text = ("" + GameLocalization.Text("dlw.journal.2") + " · ") + completed;
            listHeading.text = showingCompleted ? GameLocalization.Text("dlw.journal.4") : GameLocalization.Text("dlw.journal.3");
            emptyList.gameObject.SetActive(!hasVisibleQuest);
            emptyList.text = requestInFlight || iceTrainingInFlight ? GameLocalization.Text("dlw.journal.ui.sync") :
                showingCompleted ? GameLocalization.Text("dlw.journal.ui.history_empty") :
                GameLocalization.Text("dlw.journal.ui.active_empty");
            detailPanel.SetActive(hasVisibleQuest);
            SetCardSelected(activeTab, !showingCompleted, Cyan);
            SetCardSelected(completedTab, showingCompleted, Gold);
            UpdateSelectionVisuals();
            RenderSelectedQuest();
            if (cancelQuestButton != null)
            {
                cancelQuestButton.gameObject.SetActive(CanCancelSelectedQuest());
                cancelQuestButton.interactable = !cancellationInFlight && !iceTrainingInFlight;
            }
        }

        private void RenderSelectedQuest()
        {
            bool asyaRepairCanNavigate = DLWMissingChildQuest.TryGetAsyaFieldRepairJournal(world, out var asyaRepair) &&
                !asyaRepair.completed && !string.IsNullOrEmpty(asyaRepair.destinationId);
            bool semLogisticsCanNavigate = DLWMissingChildQuest.TryGetSemLogisticsJournal(world, out var semLogisticsCompleted,
                out _) && !semLogisticsCompleted && world != null && world.GetComponent<DLWMissingChildQuest>() != null;
            bool canNavigate = hasVisibleQuest && !showingCompleted &&
                (((selectedPage == QuestPage.SpyIntro || selectedPage == QuestPage.SpyCourierWork) && DLWSpyContracts.CanNavigateIntro) ||
                 (selectedPage == QuestPage.AsyaFieldRepair && asyaRepairCanNavigate) ||
                 (selectedPage == QuestPage.SemLogistics && semLogisticsCanNavigate) ||
                 (selectedPage == QuestPage.SlumsIntro && DLWMissingChildQuest.FirstStepPending &&
                    gameObject.scene.name == "DLW_ShadowsQuarter") ||
                 (selectedPage == QuestPage.OldSign && DLWMissingChildQuest.OldSignStage is >= 1 and <= 3 &&
                    gameObject.scene.name == DynastyDistrictCatalog.SlumsScene) ||
                 (selectedPage == QuestPage.AsyaRange && DLWMissingChildQuest.AsyaRangeStage is 1 or 2 &&
                    gameObject.scene.name == DynastyDistrictCatalog.SlumsScene) ||
                 (selectedPage is QuestPage.MiranProcessing or QuestPage.MiranMechanics && MiranStage(selectedPage) is >= 1 and <= 3 &&
                    gameObject.scene.name == DynastyDistrictCatalog.SlumsScene) ||
                 (IsWarmCircuitPage(selectedPage) && WarmCircuitStage(selectedPage) is >= 1 and <= 3 &&
                    gameObject.scene.name == DynastyDistrictCatalog.SlumsScene) ||
                 (selectedPage == QuestPage.Geology && DLWGeologyService.Current?.started == true &&
                    DLWGeologyService.Current?.completed != true));
            navigateQuestButton.gameObject.SetActive(canNavigate);
            navigateQuestButton.interactable=!questNavigationReading;
            if (slumsJournalArt == null)
                questTitle.rectTransform.anchorMax = new Vector2(canNavigate ? .80f : .96f, .975f);
            if (!hasVisibleQuest)
            {
                notice.text = showingCompleted ? GameLocalization.Text("dlw.journal.ui.history_notice") : GameLocalization.Text("dlw.journal.0");
                notice.color = Muted;
                return;
            }
            if (selectedPage == QuestPage.AsyaFieldRepair)
            {
                RenderAsyaFieldRepairJournal(asyaRepair);
                return;
            }
            if (selectedPage == QuestPage.SemLogistics)
            {
                DLWMissingChildQuest.TryGetSemLogisticsJournal(world, out bool completed, out string semLogisticsObjective);
                questTitle.text = GameLocalization.Text("dlw.slums.logistics.first");
                questState.text = GameLocalization.Text(completed ? "dlw.journal.9" : "dlw.journal.10");
                questState.color = completed ? Green : Cyan;
                description.text = GameLocalization.Text("dlw.slums.logistics.quest_offer");
                checklist.text = "";
                objectiveTitle.text = GameLocalization.Text(completed ? "dlw.journal.citizen.result" : "dlw.journal.citizen.objective");
                objective.text = semLogisticsObjective;
                notice.color = completed ? Green : Gold;
                notice.text = GameLocalization.Text("dlw.slums.logistics.unlock_preview");
                return;
            }
            if (selectedPage == QuestPage.SpyIntro)
            {
                bool done = DLWSpyContracts.IntroCompleted;
                questTitle.text = GameLocalization.Text("dlw.spy.station.intro_title");
                questState.text = GameLocalization.Text(done ? "dlw.journal.9" : "dlw.journal.10");
                questState.color = done ? Green : Cyan;
                description.text = GameLocalization.Text("dlw.spy.objective.summary");
                checklist.text = "";
                objectiveTitle.text = "";
                objective.text = done ? GameLocalization.Text("dlw.spy.station.intro_complete") : DLWSpyContracts.IntroObjective;
                notice.text = "";
                return;
            }
            if (selectedPage == QuestPage.AsyaRange)
            {
                bool done = DLWMissingChildQuest.AsyaRangeStage == 3;
                questTitle.text = GameLocalization.Text("dlw.slums.asya_range.title");
                questState.text = GameLocalization.Text(done ? "dlw.journal.9" : "dlw.journal.10");
                questState.color = done ? Green : Cyan;
                description.text = GameLocalization.Text("dlw.slums.asya_range.summary");
                checklist.text = notice.text = "";
                objectiveTitle.text = GameLocalization.Text(done ? "dlw.journal.citizen.result" : "dlw.journal.citizen.objective");
                objective.text = DLWMissingChildQuest.AsyaRangeObjective;
                return;
            }
            if (selectedPage is QuestPage.MiranProcessing or QuestPage.MiranMechanics)
            {
                RenderMiranQuest(selectedPage);
                return;
            }
            if (IsWarmCircuitPage(selectedPage))
            {
                RenderWarmCircuitQuest(selectedPage);
                return;
            }
            if (selectedPage == QuestPage.OldSign)
            {
                bool done = DLWMissingChildQuest.OldSignStage == 4;
                questTitle.text = GameLocalization.Text("dlw.slums.old_sign.title");
                questState.text = GameLocalization.Text(done ? "dlw.journal.9" : "dlw.journal.10");
                questState.color = done ? Green : Cyan;
                description.text = GameLocalization.Text("dlw.slums.old_sign.summary");
                checklist.text = notice.text = "";
                objectiveTitle.text = GameLocalization.Text(done ? "dlw.journal.citizen.result" : "dlw.journal.citizen.objective");
                objective.text = DLWMissingChildQuest.OldSignObjective;
                return;
            }
            if (selectedPage == QuestPage.SpyCourierWork)
            {
                questTitle.text = DLWSpyContracts.CourierWorkTitle;
                questState.text = GameLocalization.Text("dlw.journal.10");
                questState.color = Cyan;
                description.text = DLWSpyContracts.CourierObjective;
                checklist.text = objectiveTitle.text = objective.text = notice.text = "";
                return;
            }
            if (selectedPage == QuestPage.Lanter)
            {
                bool done = DLWMissingChildQuest.LanterDone;
                questTitle.text = "Готов к вылету";
                questState.text = done ? "ЗАВЕРШЕНО" : "В ХОДЕ";
                questState.color = done ? Green : Cyan;
                description.text = "Подготовьте план рейса вместе с диспетчером космопорта «Лантер».";
                checklist.text = "";
                objectiveTitle.text = done ? "ИТОГ" : "ТЕКУЩАЯ ЗАДАЧА";
                objective.text = done ? "Диспетчер принял план рейса." : DLWMissingChildQuest.LanterObjective;
                notice.text = "";
                return;
            }
            if (selectedPage == QuestPage.NewHome)
            {
                bool done = DLWMissingChildQuest.NewHomeCompleted;
                questTitle.text = GameLocalization.Text("dlw.slums.home.title");
                questState.text = GameLocalization.Text(done ? "dlw.journal.9" : "dlw.journal.10");
                questState.color = done ? Green : Cyan;
                description.text = DLWMissingChildQuest.NewHomeGiftActive ? DLWMissingChildQuest.HomeGiftText("journal") : GameLocalization.Text(done ? "dlw.slums.home.journal_completed" : "dlw.slums.home.request");
                checklist.text = "";
                objectiveTitle.text = "";
                objective.text = DLWMissingChildQuest.NewHomeObjectiveText;
                if(DLWMissingChildQuest.NewHomeGiftStage>=4)
                {
                    description.text=DLWMissingChildQuest.HomeGiftText("restoration_description");
                    checklist.text=DLWMissingChildQuest.HomeRestorationChecklist();
                    objective.text="";
                }
                notice.text = "";
                return;
            }
            if (selectedPage == QuestPage.SlumsIntro || selectedPage == QuestPage.FamilyBusiness)
            {
                bool family = selectedPage == QuestPage.FamilyBusiness;
                bool done = family ? DLWMissingChildQuest.FamilyDone : DLWMissingChildQuest.SlumsIntroDone;
                bool firstStep = !family && DLWMissingChildQuest.FirstStepPending;
                questTitle.text = GameLocalization.Text(firstStep ? "dlw.slums.quest.first_step" :
                    family ? "dlw.slums.quest.family" : "dlw.slums.quest.intro");
                questState.text = GameLocalization.Text(done ? "dlw.journal.9" : "dlw.journal.10");
                questState.color = done ? Green : Cyan;
                description.text = firstStep ? GameLocalization.Text("dlw.journal.slums.first_step_description") : family
                    ? DLWFamilyBusinessLocalization.Text("journal_description")
                    : GameLocalization.Text("dlw.slums.quest.intro_offer") + "\n\n" + GameLocalization.Text("dlw.slums.quest.reward");
                checklist.text = "";
                objectiveTitle.text = GameLocalization.Text(done ? "dlw.journal.citizen.result" : "dlw.journal.citizen.objective");
                objective.text = firstStep ? GameLocalization.Text("dlw.slums.quest.first_step_objective")
                    : !done ? DLWMissingChildQuest.SlumsObjective
                    : family ? DLWFamilyBusinessLocalization.Text("result") : GameLocalization.Text("dlw.journal.slums.intro.result");
                notice.text = "";
                return;
            }
            if (selectedPage == QuestPage.MissingChild)
            {
                bool done = DLWMissingChildQuest.Completed;
                questTitle.text = "Пропавший ребёнок";
                questState.text = done ? "ЗАВЕРШЕНО" : "В ХОДЕ";
                questState.color = done ? Green : Cyan;
                description.text = done
                    ? "Лина в Доме будущего. Дан Рейн числится пропавшим после нападения Чёрной Орбиты."
                    : "Нора попросила разыскать Лину, вылетевшую из Дома будущего на служебной капсуле.";
                checklist.text = done && DLWMissingChildQuest.FinalChoice == "lie"
                    ? "Лине сказали, что Дан задержался. Нора знает о нападении." : "";
                objectiveTitle.text = done ? "ЗАЦЕПКА" : "ТЕКУЩАЯ ЗАДАЧА";
                objective.text = done ? "Спасательная капсула Дана · СК-711" : DLWMissingChildQuest.Objective;
                notice.text = "";
                return;
            }
            if (selectedPage == QuestPage.CivicDutyHistory) { RenderDutyHistory(); return; }
            if(selectedPage==QuestPage.Geology)RenderGeology();
            else if (selectedPage == QuestPage.OreTraining) RenderOreTraining();
            else if (selectedPage == QuestPage.AgrarianTraining) RenderAgrarianTraining();
            else if (selectedPage == QuestPage.IceTraining) RenderIceTraining();
            else if (selectedPage == QuestPage.CivicDuty) RenderCivicDuty();
            else RenderCitizenship();
        }

        private static string JournalDate(string value)
        {
            return DateTimeOffset.TryParse(value, out var date)
                ? date.ToLocalTime().ToString("dd.MM.yyyy · HH:mm") : "Дата не указана";
        }

        private QuestPage cancelPageRequested;
        private bool IsSlumsStory => selectedPage == QuestPage.SlumsIntro || selectedPage == QuestPage.FamilyBusiness;

        private bool CanCancelSelectedQuest()
        {
            if (hasVisibleQuest && !showingCompleted && IsSlumsStory)
                return selectedPage == QuestPage.FamilyBusiness
                    ? DLWMissingChildQuest.SlumsProgress > DLWMissingChildQuest.FamilyStart && !DLWMissingChildQuest.FamilyDone
                    : DLWMissingChildQuest.SlumsProgress > 0 && !DLWMissingChildQuest.SlumsIntroDone;
            if (!hasVisibleQuest || showingCompleted || (selectedPage != QuestPage.IceTraining && selectedPage != QuestPage.OreTraining && selectedPage != QuestPage.AgrarianTraining) ||
                SelectedTraining == null || !SelectedTraining.success || SelectedTraining.quest == null ||
                SelectedTrainingCharacter != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                SelectedTrainingSession != ProfileService.GetCurrentSessionToken()) return false;
            var quest = SelectedTraining.quest;
            return !quest.completed && (quest.phase == "lessons" || quest.phase == "exam" || quest.phase == "ready");
        }

        private void BuildCancelConfirmation(RectTransform parent)
        {
            Image shade = CreateImage(parent, "CancelQuestConfirmation", new Color(0,0,0,.85f));
            Stretch(shade.rectTransform, Vector2.zero, Vector2.zero);
            cancelConfirmation = shade.gameObject;
            shade.gameObject.AddComponent<DLWQuestConfirmationViewport>();
            Image dialog = CreatePanel(shade.transform, "Dialog", Ink, Red);
            Anchor(dialog.rectTransform, new Vector2(.17f,.21f), new Vector2(.83f,.79f));
            TMP_Text heading = CreateText(dialog.transform, "Title", GameLocalization.Text("dlw.journal.ui.cancel_title"), 32f,
                FontStyles.Bold, TextAlignmentOptions.Left, Gold);
            Anchor(heading.rectTransform, new Vector2(.06f,.79f), new Vector2(.94f,.94f));
            cancelMessage = CreateText(dialog.transform, "Message", "", 26f,
                FontStyles.Normal, TextAlignmentOptions.TopLeft, Ivory);
            Anchor(cancelMessage.rectTransform, new Vector2(.06f,.29f), new Vector2(.94f,.76f));
            confirmCancelButton = CreateButton(dialog.transform, "ConfirmCancel", GameLocalization.Text("dlw.journal.ui.cancel"), ConfirmCancelQuest, Red);
            Anchor(confirmCancelButton.image.rectTransform, new Vector2(.06f,.07f), new Vector2(.49f,.24f));
            Button keep = CreateButton(dialog.transform, "KeepQuest", GameLocalization.Text("dlw.journal.ui.continue"), () =>
            {
                if (!cancellationInFlight) CloseCancelConfirmation();
            }, Cyan);
            Anchor(keep.image.rectTransform, new Vector2(.51f,.07f), new Vector2(.94f,.24f));
            cancelConfirmation.SetActive(false);
        }

        private void OpenCancelConfirmation()
        {
            if (!CanCancelSelectedQuest() || cancellationInFlight || (!IsSlumsStory && SelectedTrainingInFlight)) return;
            string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            string session = ProfileService.GetCurrentSessionToken();
            long revision = IsSlumsStory ? DLWMissingChildQuest.SlumsProgress : SelectedTraining.quest.revision;
            cancelPageRequested = selectedPage;
            if (cancelCharacter != character || cancelSession != session || cancelRevision != revision)
                cancelTransaction = null;
            cancelCharacter = character; cancelSession = session; cancelRevision = revision;
            cancelMessage.color = Ivory;
            cancelMessage.text = GameLocalization.Text("dlw.journal.ui.cancel_training");
            confirmCancelButton.interactable = true;
            if (IsSlumsStory)
                cancelMessage.text = GameLocalization.Text("dlw.journal.ui.cancel_slums");
            cancelConfirmation.SetActive(true);
            cancelConfirmation.transform.SetAsLastSibling();
        }

        private void CloseCancelConfirmation()
        {
            if (cancelConfirmation != null) cancelConfirmation.SetActive(false);
        }

        private void ConfirmCancelQuest()
        {
            if (cancellationInFlight || cancelPageRequested != selectedPage || !CanCancelSelectedQuest() ||
                cancelCharacter != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                cancelSession != ProfileService.GetCurrentSessionToken()) return;
            if (IsSlumsStory)
            {
                bool canceled = DLWMissingChildQuest.CancelSlumsStory(selectedPage == QuestPage.FamilyBusiness, (int)cancelRevision);
                CloseCancelConfirmation();
                UpdateQuestCards();
                if (canceled)
                {
                    notice.text = GameLocalization.Text("dlw.journal.ui.canceled_slums");
                    // A successful cancellation ends this modal interaction and releases
                    // only the journal's own control suspension immediately.
                    CloseWindow();
                }
                return;
            }
            if (cancelRevision != SelectedTraining.quest.revision)
            {
                CloseCancelConfirmation();
                Refresh();
                return;
            }
            cancellationInFlight = true;
            iceTrainingGeneration++; oreTrainingGeneration++; agrarianTrainingGeneration++; // Ignore a state request started before this mutation.
            iceTrainingInFlight=false; oreTrainingInFlight=false; agrarianTrainingInFlight=false;
            confirmCancelButton.interactable = false;
            cancelQuestButton.interactable = false;
            if (string.IsNullOrEmpty(cancelTransaction)) cancelTransaction = Guid.NewGuid().ToString("N");
            QuestPage cancelPage=selectedPage;
            string character = cancelCharacter, session = cancelSession;
            cancelMessage.text = "Сервер подтверждает отмену задания…";
            StartCoroutine(SendTrainingCancel(cancelPage,"cancel", null, null, null, null, response =>
            {
                if (this == null) return;
                cancellationInFlight = false;
                if (character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                    session != ProfileService.GetCurrentSessionToken())
                {
                    CloseCancelConfirmation();
                    if (window.activeSelf) Refresh();
                    return;
                }
                if (response != null && response.success && response.quest != null && response.quest.characterId == character)
                {
                    cancelTransaction = null;
                    if(cancelPage==QuestPage.AgrarianTraining) agrarianTraining=response; else if(cancelPage==QuestPage.OreTraining) oreTraining=response; else iceTraining=response;
                    CloseCancelConfirmation();
                    UpdateQuestCards();
                    notice.color = Green;
                    notice.text = response.quest.phase == "not_started"
                        ? "ЗАДАНИЕ ОТМЕНЕНО · МОЖНО СНОВА ВЗЯТЬ У РУКОВОДИТЕЛЯ СЕКТОРА"
                        : "СОСТОЯНИЕ ЗАДАНИЯ ОБНОВЛЕНО";
                    LoadIceTraining(); LoadOreTraining(); LoadAgrarianTraining(); LoadGeology(); // A replay receipt may predate a new attempt on another device.
                    return;
                }
                confirmCancelButton.interactable = true;
                cancelMessage.color = Red;
                string error = response?.error;
                bool conflict = error == "quest-revision-conflict" || error == "quest-completed" || error == "quest-not-started";
                if (conflict)
                {
                    cancelTransaction = null;
                    CloseCancelConfirmation();
                    Refresh();
                    notice.color = Red;
                    notice.text = "ЗАДАНИЕ УЖЕ ИЗМЕНИЛОСЬ · ОБНОВЛЯЕМ ЖУРНАЛ";
                }
                else cancelMessage.text = error == "character-unavailable"
                    ? "Персонаж занят. Завершите текущую работу и повторите отмену."
                    : "Отмена не подтверждена. Проверьте соединение и повторите запрос. До подтверждения задание остаётся в журнале.";
            }, expectedRevision: cancelRevision, transactionId: cancelTransaction));
        }

        private DLWIceTrainingResponse SelectedTraining => selectedPage==QuestPage.AgrarianTraining ? agrarianTraining : selectedPage==QuestPage.OreTraining ? oreTraining : iceTraining;
        private bool SelectedTrainingInFlight => selectedPage==QuestPage.AgrarianTraining ? agrarianTrainingInFlight : selectedPage==QuestPage.OreTraining ? oreTrainingInFlight : iceTrainingInFlight;
        private string SelectedTrainingCharacter => selectedPage==QuestPage.AgrarianTraining ? agrarianTrainingCharacter : selectedPage==QuestPage.OreTraining ? oreTrainingCharacter : iceTrainingCharacter;
        private string SelectedTrainingSession => selectedPage==QuestPage.AgrarianTraining ? agrarianTrainingSession : selectedPage==QuestPage.OreTraining ? oreTrainingSession : iceTrainingSession;
        private IEnumerator SendTrainingCancel(QuestPage page,string action,string station,string lesson,string question,string answer,Action<DLWIceTrainingResponse> done,long expectedRevision,string transactionId)
            => page==QuestPage.AgrarianTraining ? DLWAgrarianTrainingService.Send(action,station,lesson,question,answer,done,expectedRevision:expectedRevision,transactionId:transactionId) : page==QuestPage.OreTraining ? DLWOreTrainingService.Send(action,station,lesson,question,answer,done,expectedRevision:expectedRevision,transactionId:transactionId) : DLWIceTrainingService.Send(action,station,lesson,question,answer,done,expectedRevision:expectedRevision,transactionId:transactionId);
        private void InvalidateOreTraining()
        {
            oreTrainingGeneration++;
            oreTrainingInFlight = false;
            oreTraining = null;
            oreTrainingCharacter = DLWOnlineCharacterRosterService.ActiveCharacterId;
            oreTrainingSession = ProfileService.GetCurrentSessionToken();
            UpdateQuestCards();
            if (selectedPage == QuestPage.OreTraining) RenderOreTraining();
        }
        private void LoadOreTraining()
        {
            if (cancellationInFlight) return;
            if (oreTrainingCharacter != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                oreTrainingSession != ProfileService.GetCurrentSessionToken()) InvalidateOreTraining();
            if (oreTrainingInFlight) return;
            oreTrainingInFlight = true;
            int generation = ++oreTrainingGeneration;
            string character = oreTrainingCharacter;
            string session = oreTrainingSession;
            UpdateQuestCards();
            StartCoroutine(DLWOreTrainingService.Send("state", null, null, null, null, response =>
            {
                if (this == null || generation != oreTrainingGeneration ||
                    character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                    session != ProfileService.GetCurrentSessionToken()) return;
                oreTrainingInFlight = false;
                oreTraining = response != null && response.success && response.quest != null &&
                    response.quest.characterId == character ? response : null;
                UpdateQuestCards();
                if (selectedPage == QuestPage.OreTraining) RenderOreTraining();
            }));
        }
        private void InvalidateAgrarianTraining()
        {
            agrarianTrainingGeneration++;
            agrarianTrainingInFlight = false;
            agrarianTraining = null;
            agrarianTrainingCharacter = DLWOnlineCharacterRosterService.ActiveCharacterId;
            agrarianTrainingSession = ProfileService.GetCurrentSessionToken();
            UpdateQuestCards();
            if (selectedPage == QuestPage.AgrarianTraining) RenderAgrarianTraining();
        }
        private void LoadAgrarianTraining()
        {
            if (cancellationInFlight) return;
            if (agrarianTrainingCharacter != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                agrarianTrainingSession != ProfileService.GetCurrentSessionToken()) InvalidateAgrarianTraining();
            if (agrarianTrainingInFlight) return;
            agrarianTrainingInFlight = true;
            int generation = ++agrarianTrainingGeneration;
            string character = agrarianTrainingCharacter;
            string session = agrarianTrainingSession;
            UpdateQuestCards();
            StartCoroutine(DLWAgrarianTrainingService.Send("state", null, null, null, null, response =>
            {
                if (this == null || generation != agrarianTrainingGeneration ||
                    character != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                    session != ProfileService.GetCurrentSessionToken()) return;
                agrarianTrainingInFlight = false;
                agrarianTraining = response != null && response.success && response.quest != null &&
                    response.quest.characterId == character ? response : null;
                UpdateQuestCards();
                if (selectedPage == QuestPage.AgrarianTraining) RenderAgrarianTraining();
            }));
        }
        private void LoadGeology()
        {
            if(geologyReading)return;geologyReading=true;
            StartCoroutine(DLWGeologyService.Send("state",r=>{if(this==null)return;geologyReading=false;UpdateQuestCards();}));
        }
        private void RenderGeology()
        {
            var s=DLWGeologyService.Current;
            questTitle.text="ОТ СИГНАЛА ДО МЕСТОРОЖДЕНИЯ";
            questState.text=s?.completed==true?"ЗАВЕРШЕНО":"БЕСЕДЫ С НАСТАВНИКАМИ";
            questState.color=s?.completed==true?Green:Gold;
            description.text="Выслушайте шесть наставников, затем вернитесь к Нике Сай на Литос за рабочим геосканером «Контур I».";
            checklist.text=DLWGeologyService.Describe(s);
            objectiveTitle.text="СЛЕДУЮЩИЙ ШАГ";
            objective.text=s?.completed==true?"Перетащите геосканер из профессий в панель игрока.":s==null?"Обновите журнал.":s.mentor+" · сектор "+s.locationId+" · "+s.stepTitle;
            notice.text="НАГРАДА У НИКИ: РАБОЧИЙ ГЕОСКАНЕР «КОНТУР I» И ДОПУСК К ГЕОЛОГОРАЗВЕДКЕ";
        }

        internal bool TryNavigateSectorQuest()
        {
            var state = DLWGeologyService.Current;
            if (state == null || !state.started || state.completed ||
                state.locationId != DLWOnlineWorldRuntime.CurrentLocationId) return false;
            OpenWindow();
            showingCompleted = false;
            selectedPage = QuestPage.Geology;
            RenderSelectedQuest();
            NavigateToQuestMentor();
            return true;
        }

        private void NavigateToQuestMentor()
        {
            if (IsWarmCircuitPage(selectedPage))
            {
                if (questNavigationReading || cancellationInFlight || WarmCircuitStage(selectedPage) is not (>= 1 and <= 3)) return;
                var story = world != null ? world.GetComponent<DLWMissingChildQuest>() : null;
                if (story != null)
                {
                    CloseWindow();
                    if (story.NavigateToWarmCircuitMentor()) return;
                    OpenWarmCircuitQuest(WarmCircuitSkill(selectedPage));
                }
                return;
            }
            if(questNavigationReading||cancellationInFlight)return;
            if (selectedPage == QuestPage.AsyaFieldRepair)
            {
                if (!DLWMissingChildQuest.TryGetAsyaFieldRepairJournal(world, out var repair) ||
                    repair.completed || string.IsNullOrEmpty(repair.destinationId)) return;
                var story = world != null ? world.GetComponent<DLWMissingChildQuest>() : null;
                if (story != null)
                {
                    CloseWindow();
                    story.NavigateToStoryGoal();
                    return;
                }
                ResolveControls();
                if (capsule == null || capsule.IsMovementLocked || !DLWOnlineWorldRuntime.HasFreshServerSnapshot ||
                    DLWOnlineWorldRuntime.IsObservingContract) return;
                string scene = gameObject.scene.name;
                var destination = Array.Find(DynastyOrbitCatalog.Nodes,
                    node => node.SceneName == "DLW_ShadowsQuarter");
                string entry = PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey, string.Empty);
                string error = null;
                bool routed = !string.IsNullOrEmpty(destination.SceneName) && DLWGlobalNavigationService.BeginRoute(scene,
                    DLWOrbitalRouteCatalog.ResolveCurrentEntryNode(scene, entry), destination, out _, out error);
                if (!routed)
                {
                    notice.color = Red;
                    notice.text = string.IsNullOrEmpty(error)
                        ? GameLocalization.Text("dlw.spy.objective.navigation_unavailable") : error;
                    return;
                }
                CloseWindow();
                return;
            }
            if (selectedPage == QuestPage.SemLogistics)
            {
                var story = world != null ? world.GetComponent<DLWMissingChildQuest>() : null;
                if (story == null)
                {
                    notice.color = Red;
                    notice.text = GameLocalization.Text("dlw.spy.objective.navigation_unavailable");
                    return;
                }
                CloseWindow(); // Release only this journal's control suspensions before requesting the route.
                if (story.NavigateToSemLogisticsTarget()) return;
                OpenSemLogistics();
                notice.color = Red;
                notice.text = GameLocalization.Text("dlw.spy.objective.navigation_unavailable");
                return;
            }
            if (selectedPage == QuestPage.SpyIntro || selectedPage == QuestPage.SpyCourierWork)
            {
                if (!DLWSpyContracts.CanNavigateIntro) return;
                CloseWindow();
                if (!DLWSpyContracts.NavigateIntro())
                {
                    OpenSpyIntro();
                    notice.text = GameLocalization.Text("dlw.spy.objective.navigation_unavailable");
                }
                return;
            }
            if (selectedPage is QuestPage.OldSign or QuestPage.AsyaRange)
            {
                bool asya = selectedPage == QuestPage.AsyaRange;
                var story = world != null ? world.GetComponent<DLWMissingChildQuest>() : null;
                if (story != null)
                {
                    CloseWindow();
                    if (asya ? story.NavigateToAsyaRangeGoal() : story.NavigateToOldSignGoal()) return;
                    if (asya) OpenAsyaRange();
                    else OpenOldSign();
                }
                notice.text = GameLocalization.Text("dlw.spy.objective.navigation_unavailable");
                return;
            }
            if (selectedPage is QuestPage.MiranProcessing or QuestPage.MiranMechanics)
            {
                var story = world != null ? world.GetComponent<DLWMissingChildQuest>() : null;
                if (story != null && MiranStage(selectedPage) is >= 1 and <= 3)
                {
                    CloseWindow();
                    if (story.NavigateToMiranQuest()) return;
                    OpenMiranQuest(MiranSkillId(selectedPage));
                }
                notice.color = Red;
                notice.text = GameLocalization.Text("dlw.spy.objective.navigation_unavailable");
                return;
            }
            if (selectedPage == QuestPage.SlumsIntro && DLWMissingChildQuest.FirstStepPending)
            {
                var story = FindAnyObjectByType<DLWMissingChildQuest>();
                if (story == null || story.gameObject.scene != gameObject.scene) return;
                CloseWindow();
                story.NavigateToStoryGoal();
                return;
            }
            questNavigationReading=true;navigateQuestButton.interactable=false;
            string cid=DLWOnlineCharacterRosterService.ActiveCharacterId,session=ProfileService.GetCurrentSessionToken();
            notice.text="УТОЧНЯЕМ ТЕКУЩЕГО НАСТАВНИКА…";
            StartCoroutine(DLWGeologyService.Send("state",r=>{
                if(this==null)return;questNavigationReading=false;
                if(cid!=DLWOnlineCharacterRosterService.ActiveCharacterId||session!=ProfileService.GetCurrentSessionToken()||!window.activeSelf)return;
                navigateQuestButton.interactable=true;
                if(r?.success!=true){notice.text=DLWGeologyService.Error(r?.error);return;}
                var s=r.state;
                if(!s.started||s.completed){UpdateQuestCards();return;}
                ResolveControls();
                if(capsule==null||capsule.IsMovementLocked||!DLWOnlineWorldRuntime.HasFreshServerSnapshot||DLWOnlineWorldRuntime.IsObservingContract){notice.text="Для автополёта выйдите со станции и завершите текущее действие.";return;}
                var destination=Array.Find(DynastyOrbitCatalog.Nodes,n=>n.LocationId==s.locationId);
                string scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                if(string.IsNullOrEmpty(destination.SceneName)){notice.text="Маршрут к наставнику пока недоступен.";return;}
                if(scene==destination.SceneName)
                {
                    var station=FindQuestStation(s.stationId);
                    if(station==null){notice.text="Станция наставника ещё не загружена.";return;}
                    CancelQuestRoute();DLWGlobalNavigationService.Cancel();CloseWindow();
                    if(!capsule.NavigateTo(station,s.mentor+" · "+DLWIceStationLore.Name(s.stationId),900f)){OpenWindow();notice.text="Не удалось начать автополёт.";}
                    return;
                }
                if(!DLWGlobalNavigationService.BeginRoute(scene,PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey,string.Empty),destination,out _,out string error)){notice.text=error;return;}
                routeCharacter=cid;routeSession=session;routeScene=destination.SceneName;routeStation=s.stationId;routeMentor=s.mentor;
                questRouteSerial=DLWGlobalNavigationService.ActiveRouteSerial;
                CloseWindow();
            }));
        }

        private RectTransform FindQuestStation(string id)
        {
            if(world==null)return null;
            foreach(var root in world.GetComponentsInChildren<RectTransform>(true))if(root.name==id&&root.gameObject.activeInHierarchy)return root;
            return null;
        }

        private static void CancelQuestRoute()
        {
            if(questRouteSerial!=0&&DLWGlobalNavigationService.ActiveRouteSerial==questRouteSerial)DLWGlobalNavigationService.Cancel();
            questRouteSerial=0;routeCharacter=routeSession=routeScene=routeStation=routeMentor=null;
        }

        private void ContinueQuestRoute()
        {
            if(questRouteSerial==0)return;
            if(routeCharacter!=DLWOnlineCharacterRosterService.ActiveCharacterId||routeSession!=ProfileService.GetCurrentSessionToken()){CancelQuestRoute();return;}
            var s=DLWGeologyService.Current;
            if(s!=null&&(s.completed||s.stationId!=routeStation)){CancelQuestRoute();return;}
            if(DLWGlobalNavigationService.IsActive){if(DLWGlobalNavigationService.ActiveRouteSerial!=questRouteSerial)CancelQuestRoute();return;}
            if(DLWGlobalNavigationService.CompletedRouteSerial!=questRouteSerial||UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!=routeScene){CancelQuestRoute();return;}
            if ((window != null && window.activeSelf) || !DLWOnlineWorldRuntime.HasFreshServerSnapshot) return;
            ResolveControls();
            if(capsule==null||!capsule.isActiveAndEnabled||capsule.IsMovementLocked)return;
            var target=FindQuestStation(routeStation);if(target==null)return;
            string title=routeMentor+" · "+DLWIceStationLore.Name(routeStation);
            CancelQuestRoute();capsule.NavigateTo(target,title,900f);
        }
        private void RenderOreTraining()
        {
            questTitle.text = "ДОПУСК КАМЕННОГО СЕРДЦА";
            objectiveTitle.text = showingCompleted ? "ИТОГ ЗАДАНИЯ" : "ТЕКУЩАЯ ЦЕЛЬ";
            if (oreTraining == null || oreTraining.quest == null ||
                oreTrainingCharacter != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                oreTrainingSession != ProfileService.GetCurrentSessionToken())
            {
                RenderUnavailable("");
                if (oreTrainingInFlight)
                {
                    questState.text = "ЗАГРУЗКА";
                    checklist.text = "СИНХРОНИЗАЦИЯ ЛИЧНОГО ДОПУСКА...";
                }
                return;
            }
            var quest = oreTraining.quest;
            bool complete = quest.completed || quest.phase == "completed";
            questState.text = complete ? "ЗАВЕРШЕНО" : quest.phase == "not_started" ? "НЕ НАЧАТО" : GameLocalization.Text("dlw.journal.10");
            questState.color = complete ? Green : Cyan;
            description.text = "Личное обучение работе с сырьём сектора 16. Задание и экзамен проходят в разговорах с сотрудниками станций.";
            DLWPhoneHudStyle.BindQuestStepIcons(checklist);
            checklist.text = DLWOreTrainingService.Describe(quest);
            objective.text = complete ? "ДОПУСК ПОЛУЧЕН\n\nОбучение завершено." :
                quest.phase == "not_started" ? "ВСТРЕТИТЬ МАРТУ КЕРН\n\n«Ковчег Сплава», сектор 16." :
                quest.phase == "lessons" ? "ПРОЙТИ ТРИ УРОКА\n\nГлеб — «Монолит».\nИлья — «Феррум».\nНика — «Литос»." :
                quest.phase == "ready" ? "ВЕРНУТЬСЯ К МАРТЕ\n\nОформите допуск в «Ковчеге Сплава»." :
                "СДАТЬ ЭКЗАМЕН МАРТЕ\n\nПродолжите разговор в «Ковчеге Сплава».";
            notice.color = complete ? Green : Gold;
            notice.text = "ЛИЧНЫЙ ПРОГРЕСС ПЕРСОНАЖА · ОБУЧЕНИЕ И ЭКЗАМЕН У СОБЕСЕДНИКОВ СТАНЦИЙ";
        }
        private void RenderAgrarianTraining()
        {
            questTitle.text = "ДОПУСК АГРАРНОЙ ЗОНЫ";
            objectiveTitle.text = showingCompleted ? "ИТОГ ЗАДАНИЯ" : "ТЕКУЩАЯ ЦЕЛЬ";
            if (agrarianTraining == null || agrarianTraining.quest == null ||
                agrarianTrainingCharacter != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                agrarianTrainingSession != ProfileService.GetCurrentSessionToken())
            {
                RenderUnavailable("");
                if (agrarianTrainingInFlight)
                {
                    questState.text = "ЗАГРУЗКА";
                    checklist.text = "СИНХРОНИЗАЦИЯ ЛИЧНОГО ДОПУСКА...";
                }
                return;
            }
            var quest = agrarianTraining.quest;
            bool complete = quest.completed || quest.phase == "completed";
            questState.text = complete ? "ЗАВЕРШЕНО" : quest.phase == "not_started" ? "НЕ НАЧАТО" : GameLocalization.Text("dlw.journal.10");
            questState.color = complete ? Green : Cyan;
            description.text = "Личное обучение сбору сырья сектора 33. Выслушайте трёх наставников и вернитесь за допуском на «Житницу».";
            DLWPhoneHudStyle.BindQuestStepIcons(checklist);
            checklist.text = DLWAgrarianTrainingService.Describe(quest);
            objective.text = complete ? "ДОПУСК ПОЛУЧЕН\n\nОбучение завершено." :
                quest.phase == "not_started" ? "ВСТРЕТИТЬ ДИНУ ВЕРЕС\n\n«Житница», сектор 33." :
                quest.phase == "lessons" ? "ПРОЙТИ ТРИ УРОКА\n\nОрест — пищевые культуры.\nМира — лекарственные культуры.\nБран — технические культуры." :
                quest.phase == "ready" ? "ВЕРНУТЬСЯ К ДИНЕ\n\nПолучите допуск на «Житнице»." :
                "ПРОДОЛЖИТЬ ОБУЧЕНИЕ\n\nВыслушайте наставников станций.";
            notice.color = complete ? Green : Gold;
            notice.text = "ЛИЧНЫЙ ПРОГРЕСС ПЕРСОНАЖА · ТРИ БЕСЕДЫ И ДОПУСК К СБОРУ СЫРЬЯ";
        }
        private void RenderDutyHistory()
        {
            questTitle.text = GameLocalization.Text("dlw.journal.5");
            questState.text = "СДАНО · " + JournalDate(civicDuty.lastClaimedAt);
            questState.color = Green;
            description.text = "Последняя подтверждённая сдача ежедневного гражданского долга.";
            checklist.text = "✓ Норма гражданской службы выполнена\n✓ Доля Единства получена";
            objectiveTitle.text = "ЗАПИСЬ ЖУРНАЛА";
            objective.text = "Новый цикл находится во вкладке «Активные». Сервер возвращает дату последней сдачи; более ранние сдачи здесь пока не отображаются.";
            notice.color = Muted;
            notice.text = "ИСТОРИЯ РОДА · ПОСЛЕДНЯЯ ПОЛУЧЕННАЯ НАГРАДА";
        }

        private void RenderIceTraining()
        {
            questTitle.text = GameLocalization.Text("dlw.journal.17");
            objectiveTitle.text = showingCompleted ? "ИТОГ ЗАДАНИЯ" : "ТЕКУЩАЯ ЦЕЛЬ";
            if (iceTraining == null || iceTraining.quest == null ||
                iceTrainingCharacter != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                iceTrainingSession != ProfileService.GetCurrentSessionToken())
            {
                RenderUnavailable("");
                if (iceTrainingInFlight)
                {
                    questState.text = "ЗАГРУЗКА";
                    checklist.text = "СИНХРОНИЗАЦИЯ ЛИЧНОГО ДОПУСКА...";
                }
                return;
            }
            var quest = iceTraining.quest;
            bool complete = quest.completed || quest.phase == "completed";
            questState.text = complete ? "ЗАВЕРШЕНО" : quest.phase == "not_started" ? "НЕ НАЧАТО" : GameLocalization.Text("dlw.journal.10");
            questState.color = complete ? Green : Cyan;
            description.text = "Личное обучение работе с сырьём сектора 31. Задание и экзамен проходят в разговорах с сотрудниками станций.";
            DLWPhoneHudStyle.BindQuestStepIcons(checklist);
            checklist.text = DLWIceTrainingService.Describe(quest);
            objective.text = complete ? "ДОПУСК ПОЛУЧЕН\n\nОбучение завершено." :
                quest.phase == "not_started" ? "ВСТРЕТИТЬ ВЕРУ СОЛМ\n\nКриокомплекс «Оттепель», сектор 31." :
                quest.phase == "lessons" ? "ПРОЙТИ ТРИ УРОКА\n\nАрсен — «Белый исток».\nЛея — «Спящий огонь».\nТаир — «Холодный контур»." :
                quest.phase == "ready" ? "ВЕРНУТЬСЯ К ВЕРЕ\n\nОформите допуск в «Оттепели»." :
                "СДАТЬ ЭКЗАМЕН ВЕРЕ\n\nПродолжите разговор в «Оттепели».";
            notice.color = complete ? Green : Gold;
            notice.text = "ЛИЧНЫЙ ПРОГРЕСС ПЕРСОНАЖА · ОБУЧЕНИЕ И ЭКЗАМЕН У СОБЕСЕДНИКОВ СТАНЦИЙ";
        }

        private void RenderCitizenship()
        {
            CitizenshipState state = citizenship;
            questTitle.text = GameLocalization.Text("dlw.journal.citizen.title");
            objectiveTitle.text = showingCompleted ? GameLocalization.Text("dlw.journal.citizen.result") : GameLocalization.Text("dlw.journal.citizen.objective");
            if (state == null || !state.success || state.requirements == null)
            {
                RenderUnavailable(state != null ? state.error : "");
                return;
            }
            CitizenshipRequirements value = state.requirements;
            bool complete = state.isCitizen;
            questState.text = complete ? "ЗАВЕРШЕНО" : state.canApply ? "ФИНАЛЬНЫЙ ЭТАП" : GameLocalization.Text("dlw.journal.10");
            questState.color = complete ? Green : state.canApply ? Gold : Cyan;
            if (complete && !string.IsNullOrEmpty(state.citizenshipGrantedAt))
                questState.text += " · " + JournalDate(state.citizenshipGrantedAt);
            description.text = complete
                ? "Ваш род признан гражданским родом Империи. Запись сохранена в архиве заданий."
                : GameLocalization.Text("dlw.journal.citizen.summary");
            checklist.text =
                Line(state.isResident, GameLocalization.Text("dlw.journal.citizen.resident"), state.isResident ? 1 : 0, 1) + "\n" +
                Line(value.hasResidentialHive, GameLocalization.Text("dlw.journal.citizen.hive"), value.hasResidentialHive ? 1 : 0, 1) + "\n" +
                Line(value.reputationMet, GameLocalization.Text("dlw.journal.citizen.reputation"), value.currentReputation, value.requiredReputation) + "\n" +
                Line(value.contractsMet, GameLocalization.Text("dlw.journal.citizen.contracts"), value.currentContracts, value.requiredContracts) + "\n" +
                LineSol(value.earnedSolarsMet, GameLocalization.Text("dlw.journal.citizen.earnings"),
                    value.currentEarnedMilliSolars > 0 ? value.currentEarnedMilliSolars :
                    value.currentEarnedSolars * 1000L, value.requiredEarnedSolars * 1000L) + "\n" +
                Line(value.deliveriesMet, GameLocalization.Text("dlw.journal.citizen.deliveries"), value.currentDeliveries, value.requiredDeliveries) + "\n" +
                Line(value.miningMet, GameLocalization.Text("dlw.journal.citizen.mining"), value.currentMiningCycles, value.requiredMiningCycles) + "\n" +
                Line(value.patrolMet, GameLocalization.Text("dlw.journal.citizen.patrol"), value.currentPatrolCycles, value.requiredPatrolCycles);
            objective.text = complete ? "ЗАДАНИЕ ВЫПОЛНЕНО\n\nГражданство Империи подтверждено." :
                !state.isResident ? GameLocalization.Text("dlw.journal.citizen.residency_goal") :
                !value.hasResidentialHive ? GameLocalization.Text("dlw.journal.citizen.hive_goal") :
                state.canApply ? "ПРИНЕСТИ ПРИСЯГУ\n\nПодлетите к Бюро статуса в секторе 12 и откройте терминал гражданства." :
                !value.applicantAvailable ? "ОСВОБОДИТЬ ЗАЯВИТЕЛЯ\n\nАктивный персонаж должен завершить текущий контракт." :
                GameLocalization.Text("dlw.journal.citizen.service_goal");
            notice.color = complete ? Green : Gold;
            notice.text = complete ? "АРХИВ · ПУТЬ ГРАЖДАНИНА ЗАВЕРШЁН" :
                GameLocalization.Text("dlw.journal.citizen.online");
        }

        private void RenderCivicDuty()
        {
            CivicDutyState state = civicDuty;
            questTitle.text = GameLocalization.Text("dlw.journal.5");
            objectiveTitle.text = GameLocalization.Text("dlw.journal.6");
            if (state == null || !state.success)
            {
                RenderUnavailable(state != null ? state.error : "");
                return;
            }
            RefreshCivicDutyTimer(state);
            bool locked = !state.isCitizen;
            questState.text = locked ? GameLocalization.Text("dlw.journal.8") : state.canClaim ? GameLocalization.Text("dlw.journal.7") :
                state.dutyMet ? GameLocalization.Text("dlw.journal.9") : GameLocalization.Text("dlw.journal.10");
            questState.color = locked ? Muted : state.canClaim || state.dutyMet ? Green : Cyan;
            description.text = locked
                ? GameLocalization.Text("dlw.journal.12")
                : GameLocalization.Text("dlw.journal.11");
            int deliveryWeight = state.dutyWeights != null ? Math.Max(1, state.dutyWeights.delivery) : 1;
            int miningWeight = state.dutyWeights != null ? Math.Max(1, state.dutyWeights.mining) : 1;
            int patrolWeight = state.dutyWeights != null ? Math.Max(1, state.dutyWeights.patrol) : 2;
            checklist.text =
                Line(state.dutyMet, GameLocalization.Text("dlw.journal.13"),
                    state.earnedDutyPoints, state.requiredDutyPoints) + "\n\n" +
                "<color=#36CFEF>" + GameLocalization.Text("dlw.journal.delivery") + " · +" + deliveryWeight + (" " + GameLocalization.Text("dlw.journal.18") + "</color>\n") +
                "<color=#36CFEF>" + GameLocalization.Text("dlw.journal.mining") + " · +" + miningWeight + (" " + GameLocalization.Text("dlw.journal.19") + "</color>\n") +
                "<color=#36CFEF>" + GameLocalization.Text("dlw.journal.patrol") + " · +" + patrolWeight + (" " + GameLocalization.Text("dlw.journal.20") + "</color>\n\n") +
                "<color=#F2A92E>" + GameLocalization.Text("dlw.journal.reward") + " · " + state.claimUnits + (" " + GameLocalization.Text("dlw.journal.21") + "</color>");
            if (locked)
                objective.text = "ПОЛУЧИТЬ ГРАЖДАНСТВО\n\nЗавершите задание «Путь гражданина Империи».";
            else if (!state.dutyMet)
                objective.text = "ИСПОЛНИТЬ НОРМУ\n\nЗавершайте доставку, добычу или патруль. Осталось: " +
                    Math.Max(0, state.requiredDutyPoints - state.earnedDutyPoints) + " очк.";
            else if (!state.timeReady)
                objective.text = "НОРМА ВЫПОЛНЕНА\n\nДо следующей выдачи Доли Единства: " +
                    FormatDuration(state.secondsUntilClaim) + ".";
            else
                objective.text = GameLocalization.Text("dlw.journal.14");
            notice.color = state.canClaim || state.dutyMet ? Green : locked ? Muted : Gold;
            notice.text = locked ? "ЗАДАНИЕ ЗАКРЫТО · ТРЕБУЕТСЯ ГРАЖДАНСТВО ИМПЕРИИ" :
                state.canClaim ? GameLocalization.Text("dlw.journal.15") :
                state.dutyMet ? "ЕЖЕДНЕВНАЯ НОРМА ИСПОЛНЕНА · ОЖИДАЕТСЯ ВЫДАЧА" :
                "ONLINE · ПРОГРЕСС ОБЩИЙ ДЛЯ ВСЕХ ПЕРСОНАЖЕЙ РОДА";
        }

        internal void UpdateQuestCards()
        {
            if (window == null) return;
            if (iceTrainingCard != null)
            {
                bool valid = iceTraining != null && iceTraining.quest != null &&
                    iceTrainingCharacter == DLWOnlineCharacterRosterService.ActiveCharacterId &&
                    iceTrainingSession == ProfileService.GetCurrentSessionToken();
                string status = iceTrainingInFlight ? "СИНХРОНИЗАЦИЯ..." : !valid ? "ONLINE НЕДОСТУПЕН" :
                    iceTraining.quest.completed || iceTraining.quest.phase == "completed" ? "ЗАВЕРШЕНО" :
                    iceTraining.quest.phase == "not_started" ? "ВСТРЕТИТЬ ВЕРУ СОЛМ" : "ОБУЧЕНИЕ · АКТИВНО";
                iceTrainingCard.text = ("" + GameLocalization.Text("dlw.journal.17") + "\n") + status;
            }
            if(geologyCard!=null)geologyCard.text="ГЕОЛОГОРАЗВЕДКА\n"+(DLWGeologyService.Current?.completed==true?"ЗАВЕРШЕНО":"ОТ СИГНАЛА ДО МЕСТОРОЖДЕНИЯ");
            if (oreTrainingCard != null)
            {
                bool valid = oreTraining != null && oreTraining.quest != null &&
                    oreTrainingCharacter == DLWOnlineCharacterRosterService.ActiveCharacterId &&
                    oreTrainingSession == ProfileService.GetCurrentSessionToken();
                string status = oreTrainingInFlight ? "СИНХРОНИЗАЦИЯ..." : !valid ? "ONLINE НЕДОСТУПЕН" :
                    oreTraining.quest.completed || oreTraining.quest.phase == "completed" ? "ЗАВЕРШЕНО" :
                    oreTraining.quest.phase == "not_started" ? "ВСТРЕТИТЬ МАРТУ КЕРН" : "ОБУЧЕНИЕ · АКТИВНО";
                oreTrainingCard.text = "ДОПУСК КАМЕННОГО СЕРДЦА\n" + status;
            }
            if (agrarianTrainingCard != null)
            {
                bool valid = agrarianTraining != null && agrarianTraining.quest != null &&
                    agrarianTrainingCharacter == DLWOnlineCharacterRosterService.ActiveCharacterId &&
                    agrarianTrainingSession == ProfileService.GetCurrentSessionToken();
                string status = agrarianTrainingInFlight ? "СИНХРОНИЗАЦИЯ..." : !valid ? "ONLINE НЕДОСТУПЕН" :
                    agrarianTraining.quest.completed || agrarianTraining.quest.phase == "completed" ? "ЗАВЕРШЕНО" :
                    agrarianTraining.quest.phase == "not_started" ? "ВСТРЕТИТЬ ДИНУ ВЕРЕС" : "ОБУЧЕНИЕ · АКТИВНО";
                agrarianTrainingCard.text = "ДОПУСК АГРАРНОЙ ЗОНЫ\n" + status;
            }
            if (asyaFieldRepairCard != null &&
                DLWMissingChildQuest.TryGetAsyaFieldRepairJournal(world, out var repair))
            {
                string status = repair.completed
                    ? "<color=#45C77A>" + GameLocalization.Text("dlw.journal.9") + "</color>"
                    : "<color=#36CFEF>" + GameLocalization.Format(
                        "dlw.slums.asya_field_repair.journal_progress", repair.completedTargets, repair.totalTargets) + "</color>";
                asyaFieldRepairCard.GetComponentInChildren<TMP_Text>(true).text =
                    GameLocalization.Text("dlw.slums.asya_field_repair.title") + "\n" + status;
            }
            if (semLogisticsCard != null &&
                DLWMissingChildQuest.TryGetSemLogisticsJournal(world, out bool semLogisticsCompleted, out _))
            {
                semLogisticsCard.GetComponentInChildren<TMP_Text>(true).text =
                    GameLocalization.Text("dlw.slums.logistics.first") + "\n" +
                    GameLocalization.Text(semLogisticsCompleted ? "dlw.journal.9" : "dlw.journal.10");
            }
            if (miranProcessingCard != null)
                miranProcessingCard.GetComponentInChildren<TMP_Text>(true).text =
                    GameLocalization.Text("dlw.slums.miran.processing_quest_title") + "\n" + MiranJournalCardStatus(MiranStage(QuestPage.MiranProcessing));
            if (miranMechanicsCard != null)
                miranMechanicsCard.GetComponentInChildren<TMP_Text>(true).text =
                    GameLocalization.Text("dlw.slums.miran.mechanics_quest_title") + "\n" + MiranJournalCardStatus(MiranStage(QuestPage.MiranMechanics));
            UpdateWarmCircuitQuestCards();
            if (citizenshipCard != null)
            {
                string status = citizenship == null || !citizenship.success ? "<color=#FF5745>ONLINE НЕДОСТУПЕН</color>" :
                    citizenship.isCitizen ? "<color=#45C77A>ЗАВЕРШЕНО</color>" :
                    citizenship.canApply ? "<color=#F2A92E>ГОТОВО К ПРИСЯГЕ</color>" :
                    "<color=#36CFEF>АКТИВНО</color>";
                citizenshipCard.text = GameLocalization.Text("dlw.journal.citizen.title") + "\n" + status;
            }
            if (civicDutyCard != null)
            {
                string status = civicDuty == null || !civicDuty.success ? "<color=#FF5745>ONLINE НЕДОСТУПЕН</color>" :
                    !civicDuty.isCitizen ? "<color=#718C9B>ТРЕБУЕТСЯ ГРАЖДАНСТВО</color>" :
                    civicDuty.canClaim ? "<color=#45C77A>НАГРАДА ГОТОВА</color>" :
                    civicDuty.dutyMet ? "<color=#45C77A>НОРМА ВЫПОЛНЕНА</color>" :
                    "<color=#36CFEF>ПРОГРЕСС · " + civicDuty.earnedDutyPoints + "/" +
                        civicDuty.requiredDutyPoints + "</color>";
                civicDutyCard.text = ("" + GameLocalization.Text("dlw.journal.16") + "\n") + status;
            }
            if (dutyHistoryCard != null)
                dutyHistoryCard.text = "ГРАЖДАНСКИЙ ДОЛГ\n<color=#45C77A>НАГРАДА ПОЛУЧЕНА</color>\n" +
                    (civicDuty != null ? JournalDate(civicDuty.lastClaimedAt) : "");
            if (detailPanel != null) FilterQuestCards();
        }

        private void UpdateSelectionVisuals()
        {
            SetCardSelected(citizenshipCardButton, selectedPage == QuestPage.Citizenship, Gold);
            SetCardSelected(civicDutyCardButton, selectedPage == QuestPage.CivicDuty, Cyan);
            SetCardSelected(iceTrainingCardButton, selectedPage == QuestPage.IceTraining, Cyan);
            SetCardSelected(oreTrainingCardButton, selectedPage == QuestPage.OreTraining, Cyan);
            SetCardSelected(agrarianTrainingCardButton, selectedPage == QuestPage.AgrarianTraining, Cyan);
            SetCardSelected(geologyCardButton,selectedPage==QuestPage.Geology,Cyan);
            SetCardSelected(dutyHistoryCardButton, selectedPage == QuestPage.CivicDutyHistory, Gold);
            SetCardSelected(missingChildCard, selectedPage == QuestPage.MissingChild, Cyan);
            SetCardSelected(slumsIntroCard, selectedPage == QuestPage.SlumsIntro, Cyan);
            SetCardSelected(newHomeCard, selectedPage == QuestPage.NewHome, Cyan);
            SetCardSelected(familyBusinessCard, selectedPage == QuestPage.FamilyBusiness, Cyan);
            SetCardSelected(lanterCard, selectedPage == QuestPage.Lanter, Cyan);
            SetCardSelected(spyIntroCard, selectedPage == QuestPage.SpyIntro, Cyan);
            SetCardSelected(oldSignCard, selectedPage == QuestPage.OldSign, Cyan);
            SetCardSelected(asyaRangeCard, selectedPage == QuestPage.AsyaRange, Cyan);
            SetCardSelected(asyaFieldRepairCard, selectedPage == QuestPage.AsyaFieldRepair, Cyan);
            SetCardSelected(semLogisticsCard, selectedPage == QuestPage.SemLogistics, Cyan);
            SetCardSelected(miranProcessingCard, selectedPage == QuestPage.MiranProcessing, Cyan);
            SetCardSelected(miranMechanicsCard, selectedPage == QuestPage.MiranMechanics, Cyan);
            SetCardSelected(warmCircuitElectronicsCard, selectedPage == QuestPage.WarmCircuitElectronics, Cyan);
            SetCardSelected(warmCircuitDiagnosticsCard, selectedPage == QuestPage.WarmCircuitDiagnostics, Cyan);
            SetCardSelected(warmCircuitMaterialsCard, selectedPage == QuestPage.WarmCircuitMaterials, Cyan);
            SetCardSelected(spyCourierCard, selectedPage == QuestPage.SpyCourierWork, Cyan);
        }

        private static string MiranJournalCardStatus(int stage) => stage switch
        {
            1 => "<color=#36CFEF>" + GameLocalization.Text("dlw.slums.miran.journal_issued") + "</color>",
            2 => "<color=#F2A92E>" + GameLocalization.Text("dlw.slums.miran.journal_running") + "</color>",
            3 => "<color=#F2A92E>" + GameLocalization.Text("dlw.slums.miran.journal_reward_ready") + "</color>",
            4 => "<color=#45C77A>" + GameLocalization.Text("dlw.journal.9") + "</color>",
            _ => "<color=#718C9B>" + GameLocalization.Text("dlw.journal.8") + "</color>"
        };

        private void SetCardSelected(Button button, bool selected, Color accent)
        {
            if (button == null || button.image == null) return;
            if (slumsJournalArt != null && button.transform.IsChildOf(slumsJournalArt))
            {
                button.image.color = selected ? new Color(.66f, .55f, .37f, 1f) : Color.white;
                Outline warmOutline = button.GetComponent<Outline>();
                if (warmOutline != null)
                    warmOutline.effectColor = selected ? new Color(.96f, .76f, .43f, 1f) : new Color(.42f, .34f, .23f, .9f);
                return;
            }
            button.image.color = selected ? new Color(1f, .92f, .77f, 1f) : new Color(.78f, .85f, .9f, 1f);
            Outline outline = button.GetComponent<Outline>();
            if (outline != null) outline.effectColor = new Color(accent.r, accent.g, accent.b,
                selected ? 1f : 0.45f);
        }

        private void RenderUnavailable(string error)
        {
            questState.text = GameLocalization.Text("dlw.journal.8");
            questState.color = Red;
            description.text = GameLocalization.Text("dlw.journal.ui.state_unavailable");
            checklist.text = GameLocalization.Text("dlw.journal.ui.service_unavailable");
            objective.text = GameLocalization.Text("dlw.journal.ui.retry_sync");
            notice.color = Red;
            notice.text = error == "invalid-session" ? GameLocalization.Text("dlw.journal.ui.session_expired") :
                GameLocalization.Text("dlw.journal.ui.online_unavailable");
        }

        private static void RefreshCivicDutyTimer(CivicDutyState state)
        {
            if (state == null) return;
            long remaining = state.nextClaimUnix > 0
                ? Math.Max(0L, state.nextClaimUnix - DateTimeOffset.UtcNow.ToUnixTimeSeconds()) : 0L;
            state.secondsUntilClaim = (int)Math.Min(int.MaxValue, remaining);
            state.timeReady = remaining == 0L;
            state.canClaim = state.isCitizen && state.dutyMet && state.timeReady;
        }

        private static string FormatDuration(long seconds)
        {
            long safe = Math.Max(0L, seconds);
            return (safe / 3600L).ToString("00") + ":" +
                ((safe % 3600L) / 60L).ToString("00") + ":" + (safe % 60L).ToString("00");
        }

        private static string Line(bool ready, string label, long current, long required, string suffix = "")
        {
            return ready ? "<color=#45C77A>✓ " + label + " · " + current + "/" + required + suffix + "</color>" :
                "<color=#D8DEE0>○ " + label + " · " + current + "/" + required + suffix + "</color>";
        }

        private static string LineSol(bool ready, string label, long currentMilli, long requiredMilli)
        {
            string color = ready ? "#45C77A" : "#D8DEE0";
            return "<color=" + color + ">" + (ready ? "✓ " : "○ ") + label + " · " +
                FormatSol(currentMilli) + "/" + FormatSol(requiredMilli) + "</color>";
        }

        private static string FormatSol(long milliSolars)
        {
            long safe = Math.Max(0L, milliSolars);
            return (safe / 1000L).ToString("N0") + "." + (safe % 1000L).ToString("000") + " SOL";
        }

        private static void PrepareRequest(UnityWebRequest request)
        {
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, ProfileService.GetCurrentSessionToken());
            request.timeout = 8;
        }

        private static CitizenshipState ParseCitizenship(UnityWebRequest request)
        {
            if (request == null || BackendEndpoints.RequestFailed(request) || request.downloadHandler == null)
                return null;
            try { return JsonUtility.FromJson<CitizenshipState>(request.downloadHandler.text); }
            catch (ArgumentException) { return null; }
        }

        private static CivicDutyState ParseCivicDuty(UnityWebRequest request)
        {
            if (request == null || BackendEndpoints.RequestFailed(request) || request.downloadHandler == null)
                return null;
            try { return JsonUtility.FromJson<CivicDutyState>(request.downloadHandler.text); }
            catch (ArgumentException) { return null; }
        }

        private static bool IsInvalidSession(CitizenshipState citizenshipState,
            CivicDutyState civicDutyState)
        {
            return citizenshipState != null && citizenshipState.error == "invalid-session" ||
                civicDutyState != null && civicDutyState.error == "invalid-session";
        }

        private void ResolveControls()
        {
            capsule = world != null ? world.GetComponentInChildren<DLWPlayerCapsuleController>(true) : null;
            zoom = world != null ? world.GetComponent<DLWOrbitalZoomController>() : null;
            transit = world != null ? world.GetComponent<DLWOrbitalTransitSystem>() : null;
        }

        private void CaptureControls()
        {
            if (controlsCaptured) return;
            ResolveControls();
            controlsCaptured = true;
            if (capsule != null) capsule.HoldPosition();
            capsuleSuspension=DLWControlSuspension.Acquire(capsule);
            zoomSuspension=DLWControlSuspension.Acquire(zoom);
            transitSuspension=DLWControlSuspension.Acquire(transit);
            if (openButton != null) openButton.interactable = false;
        }

        private void RestoreControls()
        {
            if (!controlsCaptured) return;
            controlsCaptured = false;
            if (capsule != null) capsule.HoldPosition();
            capsuleSuspension?.Dispose();capsuleSuspension=null;
            zoomSuspension?.Dispose();zoomSuspension=null;
            transitSuspension?.Dispose();transitSuspension=null;
            if (openButton != null) openButton.interactable = true;
        }

        private static Image CreatePanel(Transform parent, string name, Color color, Color border, float width = 1f)
        {
            Image panel = CreateImage(parent, name, color);
            Outline outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(border.r, border.g, border.b, 0.8f);
            outline.effectDistance = new Vector2(width, -width);
            DLWPhoneHudStyle.GlassPanel(panel, 34f); return panel;
        }

        private static Button CreateButton(Transform parent, string name, string label,
            UnityEngine.Events.UnityAction action, Color border)
        {
            Image image = CreatePanel(parent, name, new Color(border.r * 0.13f, border.g * 0.13f,
                border.b * 0.13f, 0.98f), border);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image; DLWPhoneHudStyle.StationButton(button);
            button.onClick.AddListener(action);
            TMP_Text text = CreateText(image.rectTransform, "Label", label, 26f,
                FontStyles.Bold, TextAlignmentOptions.Center, Ivory);
            Stretch(text.rectTransform, new Vector2(8f, 5f), new Vector2(-8f, -5f));
            return button;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size,
            FontStyles style, TextAlignmentOptions alignment, Color color)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            MainLobbyButtonStyle.ApplyFont(text);
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = color;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.enableAutoSizing = true;
            text.fontSizeMin = Mathf.Min(size, 22f);
            text.fontSizeMax = size;
            return text;
        }

        private static void Anchor(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = min; rect.offsetMax = max;
        }
    }
}
