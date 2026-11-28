using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWImperialWorkContractsRuntime : MonoBehaviour
    {
        private const float InteractionDistance = 1500f;
        private const string StatePath = "/dynasty/world/work-contracts";
        private const string AssignPath = "/dynasty/world/work-contracts/assign";
        private const string CancelPath = "/dynasty/world/work-contracts/cancel";
        private const string PromoteQualificationPath = "/dynasty/world/work-qualifications/promote";
        private static readonly Color Ink = new Color(0.008f, 0.022f, 0.032f, 0.995f);
        private static readonly Color Panel = new Color(0.025f, 0.065f, 0.075f, 0.98f);
        private static readonly Color Gold = new Color(0.95f, 0.66f, 0.18f, 1f);
        private static readonly Color Cyan = new Color(0.2f, 0.82f, 0.95f, 1f);
        private static readonly Color Green = new Color(0.28f, 0.78f, 0.48f, 1f);
        private static readonly Color Red = new Color(0.85f, 0.25f, 0.2f, 1f);
        private static readonly Color Ivory = new Color(0.92f, 0.94f, 0.9f, 1f);

        [Serializable] private sealed class DirectionDto
        {
            public string sectorId;
            public string title;
            public string resource;
        }
        [Serializable] private sealed class CharacterDto
        {
            public string characterId;
            public string nickname;
            public string role;
            public string locationId;
            public bool isActive;
            public bool availableForContract;
        }
        [Serializable] private sealed class ContractDto
        {
            public string contractId;
            public string characterId;
            public string sectorId;
            public string workType;
            public string status;
            public string phase;
            public string locationId;
            public string vehicleType;
            public int completedCycles;
            public int deliveredUnits;
            public int earnedSolars;
            public long earnedMilliSolars;
            public int creditedSolars;
            public long creditedMilliSolars;
            public int taxedSolars;
            public int lastRewardSolars;
            public long lastRewardMilliSolars;
            public int patrolHealth;
            public int patrolMaximumHealth;
            public int patrolShipsLost;
            public int lastLostSortieServiceSeconds;
            public int qualificationLevel;
            public string qualificationTitle;
            public int citizenIncomeBonusPercent;
        }
        [Serializable] private sealed class PaymentDto
        {
            public int deliveryAllowanceSolars;
            public int miningBatchUnits;
            public int miningAllowanceSolars;
            public int patrolAllowanceSolars;
            public int patrolSeconds;
            public int citizenIncomeBonusPercent;
        }
        [Serializable] private sealed class WalletDto
        {
            public int solars;
            public long milliSolars;
        }
        [Serializable] private sealed class ReputationDto
        {
            public int playerPoints;
            public int completedContracts;
            public int rewardPerPaidCycle;
            public int rewardPerCompletedContract;
            public int dynastySharePercent;
            public string dynastyName;
            public int dynastyPoints;
        }
        [Serializable] private sealed class QualificationBonusesDto
        {
            public int incomeBonusPercent;
            public int cargoBonusPercent;
            public int miningYieldBonusPercent;
            public int patrolHealthBonusPercent;
        }
        [Serializable] private sealed class WorkQualificationDto
        {
            public string workType;
            public int level;
            public string title;
            public string nextTitle;
            public int completedCycles;
            public int requiredCycles;
            public int promotionPriceSolars;
            public int promotionEarningCycles;
            public bool canPromote;
            public int maximumLevel;
            public QualificationTierDto[] tiers;
            public QualificationBonusesDto bonuses;
        }
        [Serializable] private sealed class QualificationTierDto
        {
            public int level;
            public string title;
            public int requiredCycles;
            public bool obtained;
            public bool next;
            public QualificationBonusesDto bonuses;
        }
        [Serializable] private sealed class QualificationSummaryDto
        {
            public string characterId;
            public int requiredCycles;
            public bool tabUnlocked;
            public int bestProgress;
            public WorkQualificationDto[] qualifications;
        }
        [Serializable] private sealed class StateResponse
        {
            public bool success;
            public string error;
            public DirectionDto[] directions;
            public CharacterDto[] characters;
            public ContractDto[] contracts;
            public PaymentDto payment;
            public WalletDto wallet;
            public ReputationDto reputation;
            public QualificationSummaryDto qualification;
        }
        [Serializable] private sealed class MutationResponse
        {
            public bool success;
            public string error;
            public ContractDto contract;
        }
        [Serializable] private sealed class ContractRequest
        {
            public string token;
            public string operationId;
            public string connectionId;
            public string characterId;
            public string sectorId;
            public string workType;
        }
        [Serializable] private sealed class QualificationRequest
        {
            public string token;
            public string operationId;
            public string connectionId;
            public string workType;
        }
        [Serializable] private sealed class QualificationMutationResponse
        {
            public bool success;
            public string error;
            public QualificationSummaryDto qualification;
            public WalletDto wallet;
            public string promotedWorkType;
            public int promotedLevel;
            public string promotedTitle;
            public int paidSolars;
        }

        private RectTransform bureau;
        private RectTransform safeArea;
        private RectTransform world;
        private DLWPlayerCapsuleController capsule;
        private DLWOrbitalZoomController zoom;
        private DLWOrbitalTransitSystem transit;
        private GameObject proximityButton;
        private GameObject window;
        private RectTransform characterList;
        private RectTransform contractList;
        private GameObject resourceDirections;
        private GameObject patrolDirections;
        private TMP_Text selectionText;
        private TMP_Text notice;
        private Button qualificationTabButton;
        private TMP_Text qualificationTabLabel;
        private GameObject qualificationPanel;
        private RectTransform storyPage;
        private readonly List<GameObject> hiddenForStory = new List<GameObject>();
        private DLWMissingChildQuest Story => world?.GetComponent<DLWMissingChildQuest>();
        private RectTransform qualificationList;
        private TMP_Text qualificationHeader;
        private GameObject confirmation;
        private TMP_Text confirmationText;
        private string selectedSector = "31";
        private string selectedWorkType = "mining";
        private string pendingCancelCharacterId = string.Empty;
        private string pendingCancelCharacterName = string.Empty;
        private string noticeLocalizationKey = string.Empty;
        private object[] noticeLocalizationArgs = Array.Empty<object>();
        private bool requestInFlight;
        private float nextRefreshAt;
        private StateResponse current;

        internal void Configure(RectTransform bureauRoot, RectTransform safeAreaRoot, RectTransform worldRoot)
        {
            bureau = bureauRoot;
            safeArea = safeAreaRoot;
            world = worldRoot;
            ResolveReferences();
            BuildProximityButton();
            BuildWindow();
        }

        private void OnEnable() => AppSettings.OnLanguageChanged += OnLanguageChanged;

        private void OnDisable() => AppSettings.OnLanguageChanged -= OnLanguageChanged;

        private void Update()
        {
            ResolveReferences();
            if (bureau == null || capsule == null || proximityButton == null || window == null) return;
            RectTransform player = capsule.transform as RectTransform;
            bool nearby = player != null &&
                (player.anchoredPosition - bureau.anchoredPosition).sqrMagnitude <= InteractionDistance * InteractionDistance;
            bool show = nearby && !window.activeSelf && !DLWOnlineWorldRuntime.IsObservingContract;
            if (proximityButton.activeSelf != show) proximityButton.SetActive(show);
            if (window.activeSelf && !requestInFlight && Time.unscaledTime >= nextRefreshAt)
            {
                nextRefreshAt = Time.unscaledTime + 4f;
                StartCoroutine(LoadState());
            }
        }

        private void OnDestroy()
        {
            AppSettings.OnLanguageChanged -= OnLanguageChanged;
            RestoreControls();
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            if (window == null) return;
            RefreshSelection();
            if (!requestInFlight && current != null && current.success)
                RefreshStateNotice();
            else
                RefreshNotice();
            RefreshQualificationTab();
            if (current != null)
                RebuildLists();
            if (qualificationPanel != null && qualificationPanel.activeSelf)
                RebuildQualifications();
            RefreshConfirmationText();
        }

        private void ResolveReferences()
        {
            if (world == null) return;
            if (capsule == null) capsule = world.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (zoom == null) zoom = world.GetComponent<DLWOrbitalZoomController>();
            if (transit == null) transit = world.GetComponent<DLWOrbitalTransitSystem>();
        }

        private void BuildProximityButton()
        {
            Button button = CreateLocalizedButton(safeArea, "OpenImperialWorkContracts", "dlw.work_contract.contracts",
                OpenWindow, Gold);
            RectTransform rect = button.image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 120f);
            rect.sizeDelta = new Vector2(390f, 72f);
            proximityButton = button.gameObject;
            DLWObjectActionRuntime.Bind(proximityButton, button, safeArea, bureau,
                L("dlw.work_contract.bureau_title"), L("dlw.work_contract.bureau_description"));
            proximityButton.SetActive(false);
        }

        private void BuildWindow()
        {
            Image root = CreatePanel(safeArea, "ImperialWorkContractsWindow", Ink, Gold);
            Stretch(root.rectTransform, new Vector2(24f, 20f), new Vector2(-24f, -20f));
            window = root.gameObject;
            DLWGameplayModalGuard.Attach(window);
            TMP_Text title = CreateLocalizedText(root.rectTransform, "Title", "dlw.work_contract.window_title",
                30f, FontStyles.Bold, TextAlignmentOptions.Left, Gold);
            Anchor(title.rectTransform, new Vector2(0.035f, 0.9f), new Vector2(0.56f, 0.965f));
            Button storyTab = CreateButton(root.rectTransform, "StoryTab", "Задания", OpenStoryTab, Cyan);
            Anchor(storyTab.image.rectTransform, new Vector2(.35f,.86f), new Vector2(.57f,.965f));
            DLWObjectActionRuntime.BindQuestTab(storyTab, () => false, () => Story?.BureauQuestAvailable == true);
            qualificationTabButton = CreateButton(root.rectTransform, "QualificationsTab",
                F("dlw.work_contract.qualification.tab_progress", 0, 100), OpenQualificationTab, Cyan);
            Anchor(qualificationTabButton.image.rectTransform, new Vector2(0.59f, 0.86f),
                new Vector2(0.80f, 0.965f));
            qualificationTabLabel = qualificationTabButton.GetComponentInChildren<TMP_Text>();
            qualificationTabButton.interactable = false;
            Button close = CreateLocalizedButton(root.rectTransform, "Close", "dlw.work_contract.close", CloseWindow, Red);
            Anchor(close.image.rectTransform, new Vector2(0.81f, 0.85f), new Vector2(0.965f, 0.965f));

            Image sectors = CreatePanel(root.rectTransform, "Directions", Panel, Cyan);
            Anchor(sectors.rectTransform, new Vector2(0.035f, 0.54f), new Vector2(0.965f, 0.835f));
            resourceDirections = CreateRect(sectors.rectTransform, "ResourceDirections").gameObject;
            Anchor(resourceDirections.GetComponent<RectTransform>(), new Vector2(0.015f, 0.38f), new Vector2(0.985f, 0.94f));
            string[] ids = { "33", "31", "16" };
            string[] labelKeys = { "dlw.work_contract.sector.33", "dlw.work_contract.sector.31",
                "dlw.work_contract.sector.16" };
            for (int i = 0; i < ids.Length; i++)
            {
                int index = i;
                Button sector = CreateLocalizedButton(resourceDirections.transform, "Sector" + ids[i], labelKeys[i],
                    () => SelectSector(ids[index]), Cyan);
                Anchor(sector.image.rectTransform, new Vector2(0.01f + i * 0.333f, 0.08f),
                    new Vector2(0.31f + i * 0.333f, 0.92f));
            }
            patrolDirections = CreateRect(sectors.rectTransform, "PatrolDirections").gameObject;
            Anchor(patrolDirections.GetComponent<RectTransform>(), new Vector2(0.015f, 0.38f), new Vector2(0.985f, 0.94f));
            string[] argusIds = { "15", "15С", "24Л", "24П" };
            string[] argusLabelKeys = { "dlw.work_contract.sector.argus_15",
                "dlw.work_contract.sector.argus_15c", "dlw.work_contract.sector.argus_24l",
                "dlw.work_contract.sector.argus_24p" };
            for (int i = 0; i < argusIds.Length; i++)
            {
                int index = i;
                Button sector = CreateLocalizedButton(patrolDirections.transform, "Argus" + i, argusLabelKeys[i],
                    () => SelectSector(argusIds[index]), Cyan);
                Anchor(sector.image.rectTransform, new Vector2(0.008f + i * 0.248f, 0.08f),
                    new Vector2(0.238f + i * 0.248f, 0.92f));
            }
            Button mining = CreateLocalizedButton(sectors.rectTransform, "Mining", "dlw.work_contract.work_type.mining",
                () => SelectWorkType("mining"), Green);
            Anchor(mining.image.rectTransform, new Vector2(0.025f, 0.035f), new Vector2(0.335f, 0.37f));
            Button delivery = CreateLocalizedButton(sectors.rectTransform, "Delivery", "dlw.work_contract.work_type.delivery",
                () => SelectWorkType("delivery"), Gold);
            Anchor(delivery.image.rectTransform, new Vector2(0.345f, 0.035f), new Vector2(0.655f, 0.37f));
            Button patrol = CreateLocalizedButton(sectors.rectTransform, "Patrol", "dlw.work_contract.work_type.patrol_argus",
                () => SelectWorkType("patrol"), Cyan);
            Anchor(patrol.image.rectTransform, new Vector2(0.665f, 0.035f), new Vector2(0.975f, 0.37f));

            selectionText = CreateText(root.rectTransform, "Selection", "", 17f, FontStyles.Bold,
                TextAlignmentOptions.Left, Ivory);
            Anchor(selectionText.rectTransform, new Vector2(0.04f, 0.465f), new Vector2(0.96f, 0.535f));
            Image characters = CreatePanel(root.rectTransform, "CharactersPanel", Panel, Cyan);
            Anchor(characters.rectTransform, new Vector2(0.035f, 0.17f), new Vector2(0.485f, 0.45f));
            characterList = CreateRect(characters.rectTransform, "Characters"); ConfigureList(characterList);
            Image contracts = CreatePanel(root.rectTransform, "ContractsPanel", Panel, Gold);
            Anchor(contracts.rectTransform, new Vector2(0.515f, 0.17f), new Vector2(0.965f, 0.45f));
            contractList = CreateRect(contracts.rectTransform, "Contracts"); ConfigureList(contractList);
            notice = CreateText(root.rectTransform, "Notice", "", 15f, FontStyles.Bold,
                TextAlignmentOptions.Center, Gold);
            Anchor(notice.rectTransform, new Vector2(0.05f, 0.055f), new Vector2(0.95f, 0.135f));
            BuildConfirmation(root.rectTransform);
            BuildQualificationPanel(root.rectTransform);
            RefreshSelection();
            window.SetActive(false);
        }

        private void BuildQualificationPanel(RectTransform parent)
        {
            Image panel = CreatePanel(parent, "WorkQualificationsPanel", Ink, Cyan);
            Anchor(panel.rectTransform, new Vector2(0.035f, 0.17f), new Vector2(0.965f, 0.835f));
            qualificationPanel = panel.gameObject;
            qualificationHeader = CreateLocalizedText(panel.rectTransform, "Header",
                "dlw.work_contract.qualification.heading", 23f, FontStyles.Bold,
                TextAlignmentOptions.Left, Cyan);
            Anchor(qualificationHeader.rectTransform, new Vector2(0.035f, 0.87f),
                new Vector2(0.7f, 0.97f));
            Button contracts = CreateLocalizedButton(panel.rectTransform, "BackToContracts", "dlw.work_contract.contracts",
                CloseQualificationTab, Gold);
            Anchor(contracts.image.rectTransform, new Vector2(0.77f, 0.88f), new Vector2(0.96f, 0.96f));
            qualificationList = CreateRect(panel.rectTransform, "Qualifications");
            Anchor(qualificationList, new Vector2(0.025f, 0.045f), new Vector2(0.975f, 0.84f));
            qualificationPanel.SetActive(false);
        }

        private void BuildConfirmation(RectTransform parent)
        {
            Image shade = CreatePanel(parent, "CancelConfirmation", new Color(0.005f, 0.012f, 0.018f, 0.995f), Red);
            Anchor(shade.rectTransform, new Vector2(0.25f, 0.28f), new Vector2(0.75f, 0.72f));
            confirmation = shade.gameObject;
            confirmationText = CreateText(shade.rectTransform, "Question",
                L("dlw.work_contract.cancel.question"), 23f,
                FontStyles.Bold, TextAlignmentOptions.Center, Ivory);
            Anchor(confirmationText.rectTransform, new Vector2(0.08f, 0.48f), new Vector2(0.92f, 0.88f));
            Button yes = CreateLocalizedButton(shade.rectTransform, "Confirm", "dlw.work_contract.cancel.yes", ConfirmCancel, Red);
            Anchor(yes.image.rectTransform, new Vector2(0.08f, 0.12f), new Vector2(0.48f, 0.35f));
            Button no = CreateLocalizedButton(shade.rectTransform, "Keep", "dlw.work_contract.cancel.no_keep", CloseConfirmation, Green);
            Anchor(no.image.rectTransform, new Vector2(0.52f, 0.12f), new Vector2(0.92f, 0.35f));
            confirmation.SetActive(false);
        }

        private void OpenWindow()
        {
            if (requestInFlight || capsule == null || DLWOnlineWorldRuntime.IsObservingContract) return;
            RectTransform player = capsule.transform as RectTransform;
            if (player == null || (player.anchoredPosition - bureau.anchoredPosition).sqrMagnitude >
                InteractionDistance * InteractionDistance) return;
            capsule.HoldPosition(); capsule.enabled = false;
            if (zoom != null) zoom.enabled = false;
            if (transit != null) transit.enabled = false;
            window.SetActive(true); window.transform.SetAsLastSibling();
            nextRefreshAt = Time.unscaledTime + 4f;
            SetNotice("dlw.work_contract.syncing");
            StartCoroutine(LoadState());
        }

        private void CloseWindow()
        {
            if (requestInFlight) return;
            CloseStoryTab();
            CloseConfirmation();
            CloseQualificationTab();
            window.SetActive(false);
            RestoreControls();
        }

        private void OpenStoryTab()
        {
            if (requestInFlight || storyPage != null) return;
            var root = (RectTransform)window.transform;
            foreach (Transform child in root)
            {
                if (!child.gameObject.activeSelf || child.name == "Title" || child.name == "GlassSurface") continue;
                hiddenForStory.Add(child.gameObject);
                child.gameObject.SetActive(false);
            }
            storyPage = CreateRect(root, "StationStoryPage");
            Anchor(storyPage, new Vector2(.035f,.03f), new Vector2(.965f,.85f));
            if (Story?.BureauQuestAvailable == true) Story.ShowBureauQuest(storyPage, CloseStoryTab);
            else DLWObjectWindowUi.Label(storyPage, "Empty", "У Радана сейчас нет сюжетных заданий.", 30,
                new Vector2(.04f,.55f), new Vector2(.96f,.8f));
            Button back = CreateButton(storyPage, "ReturnToContracts", "Контракты", CloseStoryTab, Gold);
            Anchor(back.image.rectTransform, new Vector2(.72f,.88f), new Vector2(.965f,.99f));
        }

        private void CloseStoryTab()
        {
            if (storyPage == null) return;
            storyPage.gameObject.SetActive(false);
            Destroy(storyPage.gameObject);
            storyPage = null;
            foreach (GameObject item in hiddenForStory) if (item != null) item.SetActive(true);
            hiddenForStory.Clear();
        }

        private void OpenQualificationTab()
        {
            if (requestInFlight || current?.qualification == null ||
                !current.qualification.tabUnlocked) return;
            qualificationPanel.SetActive(true);
            qualificationPanel.transform.SetAsLastSibling();
            RebuildQualifications();
        }

        private void CloseQualificationTab()
        {
            if (qualificationPanel != null) qualificationPanel.SetActive(false);
        }

        private void RestoreControls()
        {
            if (capsule != null) capsule.enabled = true;
            if (zoom != null) zoom.enabled = true;
            if (transit != null) transit.enabled = true;
        }

        private void SelectSector(string sectorId) { selectedSector = sectorId; RefreshSelection(); }
        private void SelectWorkType(string type)
        {
            selectedWorkType = type;
            if (type == "patrol" && selectedSector != "15" && selectedSector != "15С" &&
                selectedSector != "24Л" && selectedSector != "24П") selectedSector = "15";
            if (type != "patrol" && selectedSector != "16" && selectedSector != "31" &&
                selectedSector != "33") selectedSector = "31";
            RefreshSelection();
        }
        private void RefreshSelection()
        {
            if (resourceDirections != null) resourceDirections.SetActive(selectedWorkType != "patrol");
            if (patrolDirections != null) patrolDirections.SetActive(selectedWorkType == "patrol");
            if (selectionText != null)
                selectionText.text = F("dlw.work_contract.selection", SectorLabel(selectedSector),
                    WorkTypeLabel(selectedWorkType));
        }

        private IEnumerator LoadState()
        {
            requestInFlight = true;
            string path = StatePath + "?connectionId=" + UnityWebRequest.EscapeURL(DLWOnlineWorldRuntime.CurrentConnectionId);
            using UnityWebRequest request = UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path));
            Authorize(request); yield return request.SendWebRequest();
            current = Parse<StateResponse>(request);
            requestInFlight = false;
            if (current == null || !current.success) { SetNotice(ErrorKey(current?.error)); yield break; }
            RefreshStateNotice();
            RebuildLists();
            RefreshQualificationTab();
            if (qualificationPanel != null && qualificationPanel.activeSelf)
                RebuildQualifications();
        }

        private void RefreshQualificationTab()
        {
            if (qualificationTabButton == null || qualificationTabLabel == null) return;
            QualificationSummaryDto value = current?.qualification;
            bool unlocked = value != null && value.tabUnlocked;
            qualificationTabButton.interactable = !requestInFlight && unlocked;
            int progress = value != null ? Mathf.Clamp(value.bestProgress, 0,
                Mathf.Max(100, value.requiredCycles)) : 0;
            qualificationTabLabel.text = unlocked ? L("dlw.work_contract.qualification.tab") :
                F("dlw.work_contract.qualification.tab_progress", progress,
                    value != null ? value.requiredCycles : 100);
        }

        private void RebuildQualifications()
        {
            if (qualificationList == null) return;
            Clear(qualificationList);
            QualificationSummaryDto summary = current?.qualification;
            WorkQualificationDto[] values = summary?.qualifications ?? Array.Empty<WorkQualificationDto>();
            CharacterDto active = Array.Find(current?.characters ?? Array.Empty<CharacterDto>(), value => value.isActive);
            string characterName = active != null ? active.nickname : summary?.characterId ?? L("dlw.work_contract.character");
            if (qualificationHeader != null)
                qualificationHeader.text = F("dlw.work_contract.qualification.heading_character",
                    characterName.ToUpperInvariant());
            for (int i = 0; i < values.Length; i++)
            {
                WorkQualificationDto value = values[i];
                if (value == null) continue;
                float left = 0.01f + i * 0.333f;
                Image card = CreatePanel(qualificationList, "Qualification_" + value.workType,
                    new Color(0.02f, 0.065f, 0.075f, 0.99f), value.level > 0 ? Green : Cyan);
                Anchor(card.rectTransform, new Vector2(left, 0.05f), new Vector2(left + 0.31f, 0.96f));
                TMP_Text title = CreateText(card.rectTransform, "Title", WorkTypeLabel(value.workType),
                    21f, FontStyles.Bold, TextAlignmentOptions.Center, value.level > 0 ? Green : Gold);
                Anchor(title.rectTransform, new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.97f));
                string bonus = QualificationBonus(value);
                TMP_Text details = CreateText(card.rectTransform, "Details",
                    F("dlw.work_contract.qualification.current", QualificationTitle(value.workType, value.level)) + "\n" +
                    F("dlw.work_contract.qualification.experience", value.completedCycles) + "\n\n" +
                    QualificationRoadmap(value) + "\n\n" +
                    (value.level >= value.maximumLevel ? L("dlw.work_contract.qualification.complete") :
                    F("dlw.work_contract.qualification.next", value.promotionPriceSolars,
                        Mathf.Max(1, value.promotionEarningCycles))) +
                    "\n" + bonus,
                    12.5f, FontStyles.Bold, TextAlignmentOptions.TopLeft, Ivory);
                Anchor(details.rectTransform, new Vector2(0.055f, 0.235f), new Vector2(0.945f, 0.865f));
                bool enoughMoney = current?.wallet != null && current.wallet.solars >= value.promotionPriceSolars;
                bool characterAvailable = active != null && active.availableForContract;
                bool available = value.canPromote && enoughMoney && characterAvailable &&
                    value.level < value.maximumLevel;
                string label = value.level >= value.maximumLevel ? L("dlw.work_contract.qualification.highest") :
                    !characterAvailable ? L("dlw.work_contract.qualification.character_free") :
                    !value.canPromote ? F("dlw.work_contract.qualification.cycles_required", value.requiredCycles) :
                    !enoughMoney ? F("dlw.work_contract.qualification.sol_required", value.promotionPriceSolars) :
                    F("dlw.work_contract.qualification.obtain", Roman(value.level + 1));
                Button promote = CreateButton(card.rectTransform, "Promote", label,
                    () => PromoteQualification(value.workType), available ? Green : Red);
                Anchor(promote.image.rectTransform, new Vector2(0.07f, 0.07f), new Vector2(0.93f, 0.22f));
                promote.interactable = available;
            }
        }

        private static string QualificationRoadmap(WorkQualificationDto value)
        {
            QualificationTierDto[] tiers = value?.tiers ?? Array.Empty<QualificationTierDto>();
            StringBuilder result = new StringBuilder(L("dlw.work_contract.qualification.roadmap"));
            for (int i = 0; i < tiers.Length; i++)
            {
                QualificationTierDto tier = tiers[i];
                if (tier == null) continue;
                string color = tier.obtained ? "#45C77A" : tier.next ? "#F2A92E" : "#78909A";
                string mark = tier.obtained ? "✓" : tier.next ? "→" : "·";
                result.Append("\n<color=").Append(color).Append(">")
                    .Append(mark).Append(' ').Append(Roman(tier.level)).Append(" · ")
                    .Append(tier.requiredCycles).Append(" · ").Append(QualificationTitle(value.workType, tier.level))
                    .Append("</color>");
            }
            return result.ToString();
        }

        private static string QualificationBonus(WorkQualificationDto value)
        {
            QualificationTierDto target = null;
            QualificationTierDto[] tiers = value?.tiers ?? Array.Empty<QualificationTierDto>();
            for (int i = 0; i < tiers.Length; i++)
            {
                if (tiers[i] != null && (tiers[i].next || value.level >= value.maximumLevel &&
                    tiers[i].level == value.maximumLevel)) { target = tiers[i]; break; }
            }
            QualificationBonusesDto bonus = target?.bonuses ?? value?.bonuses;
            if (bonus == null) return string.Empty;
            string profession = value.workType == "delivery"
                ? F("dlw.work_contract.qualification.bonus_delivery", bonus.cargoBonusPercent)
                : value.workType == "patrol"
                    ? F("dlw.work_contract.qualification.bonus_patrol", bonus.patrolHealthBonusPercent)
                    : F("dlw.work_contract.qualification.bonus_mining", bonus.miningYieldBonusPercent);
            return F("dlw.work_contract.qualification.bonus", bonus.incomeBonusPercent, profession);
        }

        private static string Roman(int level) => level switch
        {
            1 => "I", 2 => "II", 3 => "III", 4 => "IV", 5 => "V", _ => "—"
        };

        private static string FormatSol(long milliSolars)
        {
            long safe = Math.Max(0L, milliSolars);
            return (safe / 1000L).ToString("N0") + "." + (safe % 1000L).ToString("000") + " SOL";
        }

        private void RebuildLists()
        {
            Clear(characterList); Clear(contractList);
            CharacterDto[] characters = current?.characters ?? Array.Empty<CharacterDto>();
            int visible = 0;
            for (int i = 0; i < characters.Length; i++)
            {
                CharacterDto character = characters[i];
                if (character == null) continue;
                float top = 0.94f - visible * 0.29f; visible++;
                Button assign = CreateButton(characterList, "Assign_" + character.characterId,
                    F("dlw.work_contract.character_row", character.nickname, character.locationId,
                        character.availableForContract
                            ? L("dlw.work_contract.character.available")
                            : character.isActive ? L("dlw.work_contract.character.busy")
                            : L("dlw.work_contract.character.switch")),
                    () => Assign(character.characterId), character.availableForContract ? Green : Red);
                Anchor(assign.image.rectTransform, new Vector2(0.04f, top - 0.23f), new Vector2(0.96f, top));
                assign.gameObject.AddComponent<LayoutElement>().preferredHeight = 180f;
                assign.interactable = character.availableForContract;
            }
            if (visible == 0) AddEmpty(characterList, L("dlw.work_contract.character.empty"));

            ContractDto[] contracts = current?.contracts ?? Array.Empty<ContractDto>();
            for (int i = 0; i < contracts.Length; i++)
            {
                ContractDto contract = contracts[i];
                CharacterDto character = Array.Find(characters, value => value.characterId == contract.characterId);
                string name = character != null ? character.nickname : contract.characterId;
                long receivedMilliSolars = contract.creditedMilliSolars > 0 || contract.taxedSolars > 0
                    ? contract.creditedMilliSolars : contract.earnedMilliSolars;
                if (receivedMilliSolars <= 0)
                    receivedMilliSolars = Math.Max(contract.creditedSolars, contract.earnedSolars) * 1000L;
                float top = 0.94f - i * 0.29f;
                Image contractCard = CreatePanel(contractList, "Contract_" + contract.characterId,
                    new Color(0.12f, 0.055f, 0.035f, 0.98f), Gold);
                contractCard.gameObject.AddComponent<LayoutElement>().preferredHeight = 240f;
                TMP_Text contractText = CreateText(contractCard.rectTransform, "Status",
                    name + " · " + SectorLabel(contract.sectorId) + " · " + WorkTypeLabel(contract.workType) +
                    (contract.qualificationLevel > 0 ? " · " + QualificationTitle(contract.workType,
                        contract.qualificationLevel) : string.Empty) +
                    "\n" + Phase(contract) + " · " + F("dlw.work_contract.contract.completed", contract.completedCycles) +
                    " · " + F("dlw.work_contract.contract.received", FormatSol(receivedMilliSolars)) +
                    (contract.workType == "patrol" && contract.patrolMaximumHealth > 0
                        ? " · HP " + contract.patrolHealth + "/" + contract.patrolMaximumHealth : "") +
                    (contract.patrolShipsLost > 0 ? " · " + F("dlw.work_contract.contract.ships_lost", contract.patrolShipsLost) : "") +
                    (contract.taxedSolars > 0 ? " · " + F("dlw.work_contract.contract.tax", contract.taxedSolars) : "") +
                    "\n" + L("dlw.work_contract.contract.cancel_in_hud"),
                    14f, FontStyles.Bold, TextAlignmentOptions.Center, Ivory);
                Anchor(contractCard.rectTransform, new Vector2(0.04f, top - 0.23f), new Vector2(0.96f, top));
                Stretch(contractText.rectTransform, new Vector2(8f, 5f), new Vector2(-8f, -5f));
            }
            if (contracts.Length == 0) AddEmpty(contractList, L("dlw.work_contract.contract.empty"));
        }

        private void Assign(string characterId)
        {
            if (requestInFlight) return;
            if (characterId == DLWOnlineCharacterRosterService.ActiveCharacterId &&
                DLWMissingChildQuest.BlockCollectorQuestAcceptance()) return;
            StartCoroutine(Mutate(AssignPath, new ContractRequest { token = ProfileService.GetCurrentSessionToken(),
                operationId = "assign-" + Guid.NewGuid().ToString("N"),
                connectionId = DLWOnlineWorldRuntime.CurrentConnectionId, characterId = characterId,
                sectorId = selectedSector, workType = selectedWorkType }, "dlw.work_contract.contract.accepted"));
        }

        private void PromoteQualification(string workType)
        {
            if (requestInFlight || string.IsNullOrWhiteSpace(workType)) return;
            QualificationRequest payload = new QualificationRequest
            {
                token = ProfileService.GetCurrentSessionToken(),
                operationId = "qualification-" + Guid.NewGuid().ToString("N"),
                connectionId = DLWOnlineWorldRuntime.CurrentConnectionId,
                workType = workType
            };
            StartCoroutine(SendQualificationPromotion(payload));
        }

        private IEnumerator SendQualificationPromotion(QualificationRequest payload)
        {
            requestInFlight = true;
            SetNotice("dlw.work_contract.qualification.checking");
            RefreshQualificationTab();
            using UnityWebRequest request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, PromoteQualificationPath), "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            Authorize(request);
            yield return request.SendWebRequest();
            QualificationMutationResponse response = Parse<QualificationMutationResponse>(request);
            requestInFlight = false;
            if (response == null || !response.success)
            {
                SetNotice(ErrorKey(response?.error));
                RefreshQualificationTab();
                yield break;
            }
            if (current != null)
            {
                current.qualification = response.qualification;
                if (response.wallet != null) current.wallet = response.wallet;
            }
            SetNotice("dlw.work_contract.qualification.promoted", Roman(response.promotedLevel),
                QualificationTitle(payload.workType, response.promotedLevel), response.paidSolars);
            RefreshQualificationTab();
            RebuildQualifications();
        }

        private void AskCancel(string characterId, string name)
        {
            pendingCancelCharacterId = characterId;
            pendingCancelCharacterName = name ?? string.Empty;
            RefreshConfirmationText();
            confirmation.SetActive(true); confirmation.transform.SetAsLastSibling();
        }

        private void CloseConfirmation()
        {
            if (confirmation != null) confirmation.SetActive(false);
            pendingCancelCharacterId = string.Empty;
            pendingCancelCharacterName = string.Empty;
        }

        private void RefreshStateNotice()
        {
            PaymentDto payment = current?.payment;
            ReputationDto reputation = current?.reputation;
            if (payment == null)
            {
                SetNotice("dlw.work_contract.synced");
                return;
            }
            long balance = current.wallet != null && current.wallet.milliSolars > 0
                ? current.wallet.milliSolars : (current.wallet != null ? current.wallet.solars * 1000L : 0L);
            string summary = F("dlw.work_contract.summary", FormatSol(balance),
                payment.deliveryAllowanceSolars, payment.miningAllowanceSolars,
                payment.miningBatchUnits, payment.patrolAllowanceSolars, payment.patrolSeconds);
            if (payment.citizenIncomeBonusPercent > 0)
                summary += F("dlw.work_contract.citizen_bonus", payment.citizenIncomeBonusPercent);
            if (reputation != null)
                summary += F("dlw.work_contract.reputation_summary", reputation.rewardPerPaidCycle,
                    reputation.rewardPerCompletedContract, reputation.dynastySharePercent);
            SetNoticeText(summary);
        }
        private void ConfirmCancel()
        {
            if (string.IsNullOrWhiteSpace(pendingCancelCharacterId) || requestInFlight) return;
            string id = pendingCancelCharacterId; CloseConfirmation();
            StartCoroutine(Mutate(CancelPath, new ContractRequest { token = ProfileService.GetCurrentSessionToken(),
                connectionId = DLWOnlineWorldRuntime.CurrentConnectionId, characterId = id },
                "dlw.work_contract.cancel.accepted"));
        }

        private IEnumerator Mutate(string path, ContractRequest payload, string successTextKey)
        {
            requestInFlight = true; SetNotice("dlw.work_contract.server.processing");
            MutationResponse response = null;
            for (int attempt = 0; attempt < 2 && response == null; attempt++)
            {
                using UnityWebRequest request = new UnityWebRequest(
                    BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path), "POST");
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                Authorize(request); yield return request.SendWebRequest();
                response = Parse<MutationResponse>(request);
                bool transientFailure = response == null &&
                    (request.result == UnityWebRequest.Result.ConnectionError ||
                     request.result == UnityWebRequest.Result.DataProcessingError ||
                     request.responseCode >= 500);
                if (!transientFailure || attempt > 0) break;
                SetNotice("dlw.work_contract.server.retry");
                yield return new WaitForSecondsRealtime(0.75f);
            }
            requestInFlight = false;
            if (response == null || !response.success) { SetNotice(ErrorKey(response?.error)); yield break; }
            SetNotice(successTextKey); yield return LoadState();
        }

        private static T Parse<T>(UnityWebRequest request) where T : class
        {
            if (request == null || request.downloadHandler == null ||
                string.IsNullOrWhiteSpace(request.downloadHandler.text)) return null;
            // Сервер возвращает полезное поле error и при HTTP 4xx. Его нельзя
            // отбрасывать как сетевой сбой, иначе штатный 409 выглядит как отказ сервиса.
            try { return JsonUtility.FromJson<T>(request.downloadHandler.text); }
            catch (ArgumentException) { return null; }
        }
        private static void Authorize(UnityWebRequest request)
        {
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, ProfileService.GetCurrentSessionToken()); request.timeout = 8;
        }
        private static string ErrorKey(string error) => error switch
        {
            DLWMissingChildQuest.CollectorQuestLocked => "dlw.slums.asya_range.quest_locked",
            "selected-character-required" => "dlw.work_contract.error.selected_character_required",
            "character-already-working" => "dlw.work_contract.error.character_already_working",
            "resident-status-required" => "dlw.work_contract.error.resident_status_required",
            "employment-bureau-too-far" => "dlw.work_contract.error.too_far",
            "employment-bureau-docking-required" => "dlw.work_contract.error.docking_required",
            "invalid-session" => "dlw.work_contract.error.invalid_session",
            "invalid-operation-identity" => "dlw.work_contract.error.identity",
            "invalid-work-contract" => "dlw.work_contract.error.invalid_contract",
            "invalid-qualification-promotion" => "dlw.work_contract.error.invalid_promotion",
            "qualification-cycles-required" => "dlw.work_contract.error.cycles_required",
            "qualification-maximum-level" => "dlw.work_contract.error.maximum_level",
            "not-enough-sol" => "dlw.work_contract.error.not_enough_sol",
            "work-qualification-unavailable" => "dlw.work_contract.error.qualification_unavailable",
            _ => "dlw.work_contract.error.unavailable"
        };
        private static string Phase(ContractDto contract)
        {
            return contract.status == "cancelling"
                ? L("dlw.work_contract.phase.cancelling")
                : ContractPhaseLabel(contract.phase);
        }

        internal static string ContractPhaseLabel(string phase)
        {
            string key = phase switch
            {
                "to_aurion" => "to_aurion",
                "outfitting" => "outfitting",
                "deploying" => "deploying",
                "extracting" => "extracting",
                "local_unloading" => "local_unloading",
                "loading" => "loading",
                "delivery_cycle" => "delivery_cycle",
                "to_patrol_transit" => "to_patrol_transit",
                "to_patrol_teleport" => "to_patrol_teleport",
                "to_patrol_outpost" => "to_patrol_outpost",
                "patrol_emergency_exiting" => "patrol_emergency_exiting",
                "patrol_emergency_return" => "patrol_emergency_return",
                "patrol_emergency_refitting" => "patrol_emergency_refitting",
                "patrol_docking" => "patrol_docking",
                "patrol_launching" => "patrol_launching",
                "patrol_departing" => "patrol_departing",
                "patrol_deploying" => "patrol_deploying",
                "patrolling" => "patrolling",
                "patrol_exiting" => "patrol_exiting",
                "patrol_returning" => "patrol_returning",
                "patrol_handover" => "patrol_handover",
                "patrol_cancel_return" => "patrol_cancel_return",
                "patrol_cancel_exiting" => "patrol_cancel_exiting",
                "patrol_cancel_handover" => "patrol_cancel_handover",
                "return_to_aurion" => "return_to_aurion",
                "handover" => "handover",
                _ => "unknown"
            };
            return L("dlw.work_contract.phase." + key);
        }

        internal static string WorkTypeLabel(string workType) => workType switch
        {
            "delivery" => L("dlw.work_contract.work_type.delivery"),
            "patrol" => L("dlw.work_contract.work_type.patrol"),
            _ => L("dlw.work_contract.work_type.mining")
        };

        private static string SectorLabel(string sectorId) => sectorId switch
        {
            "15" => "ARGUS PRIME",
            "15С" => "ARGUS CRYO",
            "24Л" => "ARGUS VITA",
            "24П" => "ARGUS FERRUM",
            _ => F("dlw.work_contract.sector.default", sectorId)
        };

        private static string QualificationTitle(string workType, int level)
        {
            if (level <= 0) return L("dlw.work_contract.qualification.none");
            string normalizedWorkType = workType == "delivery" || workType == "patrol" ? workType : "mining";
            return L("dlw.work_contract.qualification.title." + normalizedWorkType + "." + Mathf.Clamp(level, 1, 5));
        }

        private void SetNotice(string key, params object[] args)
        {
            noticeLocalizationKey = key ?? string.Empty;
            noticeLocalizationArgs = args ?? Array.Empty<object>();
            RefreshNotice();
        }

        private void SetNoticeText(string value)
        {
            noticeLocalizationKey = string.Empty;
            noticeLocalizationArgs = Array.Empty<object>();
            if (notice != null) notice.text = value ?? string.Empty;
        }

        private void RefreshNotice()
        {
            if (notice == null || string.IsNullOrWhiteSpace(noticeLocalizationKey)) return;
            notice.text = noticeLocalizationArgs.Length == 0
                ? L(noticeLocalizationKey) : F(noticeLocalizationKey, noticeLocalizationArgs);
        }

        private void RefreshConfirmationText()
        {
            if (confirmationText == null) return;
            confirmationText.text = string.IsNullOrWhiteSpace(pendingCancelCharacterId)
                ? L("dlw.work_contract.cancel.question")
                : F("dlw.work_contract.cancel.question_named", pendingCancelCharacterName.ToUpperInvariant());
        }

        private static string L(string key) => GameLocalization.Text(key);
        private static string F(string key, params object[] args) => GameLocalization.Format(key, args);

        private static void AddEmpty(RectTransform parent, string value)
        {
            TMP_Text text = CreateText(parent, "Empty", value, 17f, FontStyles.Bold, TextAlignmentOptions.Center, Ivory);
            Anchor(text.rectTransform, new Vector2(0.08f, 0.35f), new Vector2(0.92f, 0.65f));
        }
        private static void Clear(RectTransform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(parent.GetChild(i).gameObject);
        }
        private static RectTransform CreateRect(Transform parent, string name)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); return rect;
        }
        private static void ConfigureList(RectTransform content)
        {
            RectTransform viewport = (RectTransform)content.parent;
            viewport.gameObject.AddComponent<RectMask2D>();
            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport; scroll.content = content;
            scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            content.anchorMin = new Vector2(0f, 1f); content.anchorMax = Vector2.one;
            content.pivot = new Vector2(.5f, 1f); content.sizeDelta = Vector2.zero;
            content.anchoredPosition = Vector2.zero;
            VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 18, 18); layout.spacing = 14f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        private static Image CreatePanel(Transform parent, string name, Color color, Color border)
        {
            Image image = CreateRect(parent, name).gameObject.AddComponent<Image>(); image.color = color;
            Outline outline = image.gameObject.AddComponent<Outline>(); outline.effectColor = border; outline.effectDistance = new Vector2(1f, -1f);
            DLWPhoneHudStyle.GlassPanel(image, 34f); return image;
        }
        private static Button CreateButton(Transform parent, string name, string label, UnityEngine.Events.UnityAction action, Color color)
        {
            Image image = CreatePanel(parent, name, new Color(color.r * 0.18f, color.g * 0.18f, color.b * 0.18f, 0.98f), color);
            Button button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image; DLWPhoneHudStyle.StationButton(button); button.onClick.AddListener(action);
            TMP_Text text = CreateText(image.rectTransform, "Label", label, 15f, FontStyles.Bold, TextAlignmentOptions.Center, Ivory);
            Stretch(text.rectTransform, new Vector2(8f, 5f), new Vector2(-8f, -5f)); return button;
        }
        private static Button CreateLocalizedButton(Transform parent, string name, string key,
            UnityEngine.Events.UnityAction action, Color color)
        {
            Button button = CreateButton(parent, name, L(key), action, color);
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.gameObject.AddComponent<LocalizedText>().SetKey(key);
            return button;
        }
        private static TMP_Text CreateLocalizedText(Transform parent, string name, string key, float size,
            FontStyles style, TextAlignmentOptions alignment, Color color)
        {
            TMP_Text text = CreateText(parent, name, L(key), size, style, alignment, color);
            text.gameObject.AddComponent<LocalizedText>().SetKey(key);
            return text;
        }
        private static TMP_Text CreateText(Transform parent, string name, string value, float size,
            FontStyles style, TextAlignmentOptions alignment, Color color)
        {
            TextMeshProUGUI text = CreateRect(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
            MainLobbyButtonStyle.ApplyFont(text);
            text.text = value; text.fontSize = Mathf.Max(32f, size); text.fontStyle = style; text.alignment = alignment;
            text.color = color; text.textWrappingMode = TextWrappingModes.Normal; text.raycastTarget = false;
            if (name == "CaptainDetails" || name == "Details" || name == "List" || name == "Summary" ||
                name == "Description" || name == "Checklist" || name == "Text" || name == "Notice" || name == "Hint" || name == "Status")
                DLWPhoneHudStyle.ReadingText(text);
            return text;
        }
        private static void Anchor(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
        private static void Stretch(RectTransform rect) => Stretch(rect, Vector2.zero, Vector2.zero);
        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = min; rect.offsetMax = max;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWWorkContractHudRuntime : MonoBehaviour
    {
        private const string ActivePath = "/dynasty/world/work-contracts/active";
        private const string CancelPath = "/dynasty/world/work-contracts/cancel";
        private static readonly Color Gold = new Color(0.95f, 0.66f, 0.18f, 1f);
        private static readonly Color Red = new Color(0.85f, 0.25f, 0.2f, 1f);
        private static readonly Color Green = new Color(0.24f, 0.72f, 0.43f, 1f);

        [Serializable] private sealed class ContractDto
        {
            public string characterId;
            public string sectorId;
            public string workType;
            public string status;
            public string phase;
            public int creditedSolars;
            public int earnedSolars;
            public int patrolHealth;
            public int patrolMaximumHealth;
            public int patrolShipsLost;
        }
        [Serializable] private sealed class ActiveResponse
        {
            public bool success;
            public string error;
            public string activeCharacterId;
            public string characterName;
            public int contractCount;
            public ContractDto contract;
        }
        [Serializable] private sealed class CancelRequest
        {
            public string token;
            public string characterId;
        }
        [Serializable] private sealed class CancelResponse
        {
            public bool success;
            public string error;
            public ContractDto contract;
        }

        private Button cancelButton;
        private TMP_Text cancelLabel;
        private GameObject confirmation;
        private TMP_Text confirmationText;
        private ContractDto activeContract;
        private string characterName = string.Empty;
        private string confirmationCharacterId = string.Empty;
        private int contractCount;
        private bool requestInFlight;
        private float nextRefreshAt;
        private string sessionToken = string.Empty;
        private string selectedCharacterId = string.Empty;

        internal static void Create(RectTransform safeArea)
        {
            if (safeArea == null || safeArea.GetComponent<DLWWorkContractHudRuntime>() != null) return;
            DLWWorkContractHudRuntime runtime = safeArea.gameObject.AddComponent<DLWWorkContractHudRuntime>();
            runtime.Build(safeArea);
        }

        private void Start() { nextRefreshAt = 0f; }

        private void OnEnable() => AppSettings.OnLanguageChanged += OnLanguageChanged;

        private void OnDisable() => AppSettings.OnLanguageChanged -= OnLanguageChanged;

        private void OnLanguageChanged(GameLanguage _)
        {
            RefreshButton();
            if (confirmation != null && confirmation.activeSelf)
                RefreshConfirmationText();
        }

        private void Update()
        {
            string currentToken = ProfileService.GetCurrentSessionToken() ?? string.Empty;
            if (!string.Equals(sessionToken, currentToken, StringComparison.Ordinal))
            {
                sessionToken = currentToken;
                selectedCharacterId = string.Empty;
                ClearContractView();
                nextRefreshAt = 0f;
            }
            string currentCharacterId = DLWOnlineCharacterRosterService.ActiveCharacterId ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(currentCharacterId) &&
                !string.Equals(selectedCharacterId, currentCharacterId, StringComparison.Ordinal))
            {
                selectedCharacterId = currentCharacterId;
                ClearContractView();
                nextRefreshAt = 0f;
            }
            if (string.IsNullOrWhiteSpace(sessionToken)) return;
            if (requestInFlight || Time.unscaledTime < nextRefreshAt) return;
            nextRefreshAt = Time.unscaledTime + 3f;
            StartCoroutine(Refresh());
        }

        private void Build(RectTransform safeArea)
        {
            cancelButton = MakeButton(safeArea, "ActiveWorkContractCancel", "", OpenConfirmation, Red);
            RectTransform buttonRect = cancelButton.image.rectTransform;
            buttonRect.anchorMin = new Vector2(0.28f, 0.025f);
            buttonRect.anchorMax = new Vector2(0.72f, 0.115f);
            buttonRect.offsetMin = buttonRect.offsetMax = Vector2.zero;
            cancelLabel = cancelButton.GetComponentInChildren<TMP_Text>();
            cancelButton.gameObject.SetActive(false);
            // Contract cancellation must remain reachable while the Systems drawer is closed.

            Image shade = MakePanel(safeArea, "ContractCancelConfirmation",
                new Color(0.002f, 0.008f, 0.014f, 0.985f), Red);
            RectTransform rect = shade.rectTransform;
            rect.anchorMin = new Vector2(0.25f, 0.31f);
            rect.anchorMax = new Vector2(0.75f, 0.69f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            confirmation = shade.gameObject;
            confirmationText = MakeText(rect, "Question",
                GameLocalization.Text("dlw.work_contract.cancel.question"), 23f);
            SetAnchors(confirmationText.rectTransform, new Vector2(0.07f, 0.48f), new Vector2(0.93f, 0.9f));
            Button yes = MakeButton(rect, "Confirm", GameLocalization.Text("dlw.work_contract.cancel.yes"), ConfirmCancel, Red);
            yes.GetComponentInChildren<TMP_Text>(true).gameObject.AddComponent<LocalizedText>()
                .SetKey("dlw.work_contract.cancel.yes");
            SetAnchors(yes.image.rectTransform, new Vector2(0.07f, 0.12f), new Vector2(0.48f, 0.36f));
            Button no = MakeButton(rect, "Keep", GameLocalization.Text("dlw.work_contract.cancel.no_continue"), CloseConfirmation, Green);
            no.GetComponentInChildren<TMP_Text>(true).gameObject.AddComponent<LocalizedText>()
                .SetKey("dlw.work_contract.cancel.no_continue");
            SetAnchors(no.image.rectTransform, new Vector2(0.52f, 0.12f), new Vector2(0.93f, 0.36f));
            confirmation.SetActive(false);
        }

        private IEnumerator Refresh()
        {
            requestInFlight = true;
            string requestSessionToken = sessionToken;
            string requestCharacterId = DLWOnlineCharacterRosterService.ActiveCharacterId ?? string.Empty;
            using UnityWebRequest request = UnityWebRequest.Get(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, ActivePath));
            Authorize(request);
            yield return request.SendWebRequest();
            ActiveResponse response = Parse<ActiveResponse>(request);
            requestInFlight = false;
            if (!string.Equals(requestSessionToken, ProfileService.GetCurrentSessionToken(),
                StringComparison.Ordinal))
                yield break;
            string currentCharacterId = DLWOnlineCharacterRosterService.ActiveCharacterId ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(requestCharacterId) &&
                !string.Equals(requestCharacterId, currentCharacterId, StringComparison.Ordinal))
            {
                nextRefreshAt = 0f;
                yield break;
            }
            if (response == null || !response.success)
            {
                // A timeout/503 says nothing about whether the last confirmed contract ended.
                if (request.responseCode == 401 || request.responseCode == 403 ||
                    response?.error == "invalid-session")
                    ClearContractView();
                yield break;
            }
            string responseCharacterId = response.activeCharacterId ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(currentCharacterId) &&
                !string.Equals(responseCharacterId, currentCharacterId, StringComparison.Ordinal))
            {
                nextRefreshAt = 0f;
                yield break;
            }
            selectedCharacterId = !string.IsNullOrWhiteSpace(currentCharacterId)
                ? currentCharacterId : responseCharacterId;
            bool belongsToSelectedCharacter = response.contract != null &&
                !string.IsNullOrWhiteSpace(selectedCharacterId) &&
                string.Equals(response.contract.characterId, selectedCharacterId, StringComparison.Ordinal);
            activeContract = belongsToSelectedCharacter ? response.contract : null;
            characterName = belongsToSelectedCharacter ? response.characterName ?? string.Empty : string.Empty;
            contractCount = Mathf.Max(0, response.contractCount);
            RefreshButton();
        }

        private void ClearContractView()
        {
            activeContract = null;
            characterName = string.Empty;
            contractCount = 0;
            cancelButton.gameObject.SetActive(false);
            CloseConfirmation();
        }

        private void RefreshButton()
        {
            bool visible = activeContract != null && !string.IsNullOrWhiteSpace(activeContract.characterId);
            cancelButton.gameObject.SetActive(visible);
            if (!visible)
            {
                CloseConfirmation();
                return;
            }
            bool cancelling = activeContract.status == "cancelling";
            if (cancelling || (confirmation.activeSelf &&
                !string.Equals(confirmationCharacterId, activeContract.characterId, StringComparison.Ordinal)))
                CloseConfirmation();
            int received = activeContract.creditedSolars > 0
                ? activeContract.creditedSolars : activeContract.earnedSolars;
            cancelLabel.text = cancelling
                ? GameLocalization.Text("dlw.work_contract.hud.returning")
                : (contractCount > 1 ? GameLocalization.Format("dlw.work_contract.hud.multiple", contractCount) : "") +
                  (activeContract.workType == "patrol" ? ArgusLabel(activeContract.sectorId) :
                      GameLocalization.Format("dlw.work_contract.hud.sector_number", activeContract.sectorId)) + " · " +
                  DLWImperialWorkContractsRuntime.WorkTypeLabel(activeContract.workType) +
                  " · " + DLWImperialWorkContractsRuntime.ContractPhaseLabel(activeContract.phase) +
                  (activeContract.workType == "patrol" && activeContract.patrolMaximumHealth > 0
                      ? " · " + GameLocalization.Format("dlw.work_contract.hud.hp",
                          activeContract.patrolHealth, activeContract.patrolMaximumHealth) : "") +
                  "\n" + GameLocalization.Format("dlw.work_contract.hud.received", received) +
                  (activeContract.patrolShipsLost > 0
                      ? " · " + GameLocalization.Format("dlw.work_contract.hud.ships_lost",
                          activeContract.patrolShipsLost) : "") + " · " +
                  GameLocalization.Text("dlw.work_contract.hud.cancel");
            cancelButton.interactable = !cancelling && !requestInFlight;
        }

        private static string ArgusLabel(string sectorId) => sectorId switch
        {
            "15" => "ARGUS PRIME",
            "15С" => "ARGUS CRYO",
            "24Л" => "ARGUS VITA",
            "24П" => "ARGUS FERRUM",
            _ => sectorId
        };

        private void OpenConfirmation()
        {
            if (activeContract == null || activeContract.status == "cancelling") return;
            confirmationCharacterId = activeContract.characterId;
            RefreshConfirmationText();
            confirmation.SetActive(true);
            confirmation.transform.SetAsLastSibling();
        }

        private void RefreshConfirmationText()
        {
            if (confirmationText == null) return;
            string name = string.IsNullOrWhiteSpace(characterName)
                ? GameLocalization.Text("dlw.work_contract.character") : characterName.ToUpperInvariant();
            confirmationText.text = GameLocalization.Format("dlw.work_contract.cancel.question_hud", name);
        }

        private void CloseConfirmation()
        {
            confirmationCharacterId = string.Empty;
            confirmation.SetActive(false);
        }

        private void ConfirmCancel()
        {
            if (activeContract == null || requestInFlight) return;
            if (!string.Equals(confirmationCharacterId, activeContract.characterId, StringComparison.Ordinal))
            {
                CloseConfirmation();
                return;
            }
            string characterId = confirmationCharacterId;
            CloseConfirmation();
            StartCoroutine(Cancel(characterId));
        }

        private IEnumerator Cancel(string characterId)
        {
            requestInFlight = true;
            string requestSessionToken = sessionToken;
            RefreshButton();
            CancelRequest payload = new CancelRequest
            {
                token = ProfileService.GetCurrentSessionToken(), characterId = characterId
            };
            using UnityWebRequest request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, CancelPath), "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            Authorize(request);
            yield return request.SendWebRequest();
            CancelResponse response = Parse<CancelResponse>(request);
            requestInFlight = false;
            if (!string.Equals(requestSessionToken, ProfileService.GetCurrentSessionToken(),
                StringComparison.Ordinal))
                yield break;
            if (response != null && response.success) activeContract = response.contract;
            nextRefreshAt = 0f;
            RefreshButton();
        }

        private static void Authorize(UnityWebRequest request)
        {
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, ProfileService.GetCurrentSessionToken());
            request.timeout = 8;
        }

        private static T Parse<T>(UnityWebRequest request) where T : class
        {
            if (request == null || BackendEndpoints.RequestFailed(request) || request.downloadHandler == null)
                return null;
            try { return JsonUtility.FromJson<T>(request.downloadHandler.text); }
            catch (ArgumentException) { return null; }
        }

        private static Image MakePanel(Transform parent, string name, Color fill, Color border)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            Image image = go.GetComponent<Image>(); image.color = fill;
            Outline outline = go.AddComponent<Outline>(); outline.effectColor = border;
            outline.effectDistance = new Vector2(1f, -1f);
            DLWPhoneHudStyle.LegacyPanel(image); return image;
        }

        private static Button MakeButton(Transform parent, string name, string label,
            UnityEngine.Events.UnityAction action, Color accent)
        {
            Image image = MakePanel(parent, name,
                new Color(accent.r * 0.18f, accent.g * 0.18f, accent.b * 0.18f, 0.98f), accent);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image; button.onClick.AddListener(action);
            TMP_Text text = MakeText(image.rectTransform, "Label", label, 14f);
            text.fontStyle = FontStyles.Bold;
            SetAnchors(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(8f, 5f), new Vector2(-8f, -5f));
            DLWPhoneHudStyle.LegacyButton(button); return button;
        }

        private static TMP_Text MakeText(Transform parent, string name, string value, float size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
            MainLobbyButtonStyle.ApplyFont(text);
            text.text = value; text.fontSize = size; text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white; text.textWrappingMode = TextWrappingModes.Normal;
            DLWPhoneHudStyle.LegacyText(text); return text;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
            => SetAnchors(rect, min, max, Vector2.zero, Vector2.zero);

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max,
            Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
        }
    }
}
