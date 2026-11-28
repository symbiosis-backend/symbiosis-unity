using System;
using System.Collections;
using System.Text;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWResidentialHiveRuntime : MonoBehaviour
    {
        private const float InteractionDistance = 1600f;
        private const string StatePath = "/imperial/residency/hive";
        private const string UpgradePath = "/imperial/residency/hive/upgrade";
        private const string TransferPath = "/imperial/residency/hive/transfer";
        private static readonly Color Ink = new Color(0.008f, 0.018f, 0.03f, 0.998f);
        private static readonly Color Panel = new Color(0.025f, 0.065f, 0.085f, 0.985f);
        private static readonly Color Gold = new Color(.82f, .72f, .49f, 1f);
        private static readonly Color Cyan = new Color(.56f, .79f, .84f, 1f);
        private static readonly Color Ivory = new Color(0.94f, 0.95f, 0.91f, 1f);
        private static readonly Color Green = new Color(.56f, .83f, .71f, 1f);
        private static readonly Color Red = new Color(1f, 0.34f, 0.27f, 1f);

        [Serializable] private sealed class HiveRequest
        {
            public string token;
            public string connectionId;
            public string transactionId;
            public string operation;
        }

        [Serializable] private sealed class OccupantDto
        {
            public int slotIndex;
            public bool occupied;
            public string kind;
            public string characterId;
            public string displayName;
            public string role;
            public string guardianId, ageStage, gender, portraitId;
            public long adultAtUnix;
            public int age;
        }

        [Serializable] private sealed class StorageItemDto
        {
            public string instanceId;
            public string itemId;
            public string title;
            public string category;
            public string rarity;
            public string iconResourcePath;
            public string[] allowedSlots;
            public int amount;
            public float unitWeight;
            public int slotIndex;
        }

        [Serializable] private sealed class CharacterInventoryItemDto
        {
            public string instanceId;
            public string itemId;
            public string title;
            public string category;
            public string rarity;
            public string iconResourcePath;
            public string[] allowedSlots;
            public int quantity;
            public float unitWeight;
            public int slotIndex;
        }

        [Serializable] private sealed class CharacterInventoryDto
        {
            public long revision;
            public int slotCount;
            public int usedSlots;
            public CharacterInventoryItemDto[] items;
        }

        [Serializable] private sealed class ShipCargoDto
        {
            public string[] resourceIds;
            public int[] amounts;
            public int[] gridX;
            public int[] gridY;
            public bool[] gridRotated;
            public long revision;
            public int slotCount;
            public int currentWeight;
            public int maximumWeight;
        }

        [Serializable] private sealed class StorageDto
        {
            public StorageItemDto[] items;
            public int usedSlots;
            public int slotCount;
            public float currentWeight;
            public float maximumWeight;
            public int upgradeLevel;
            public int maximumUpgradeLevel;
            public int slotsPerUpgrade;
            public int weightPerUpgrade;
            public int upgradePriceSolars;
            public bool canUpgrade;
        }

        [Serializable] private sealed class WalletDto { public long solars; public long revision; }

        [Serializable] private sealed class HiveTransferRequest
        {
            public string connectionId;
            public string transactionId;
            public string characterId;
            public string instanceId;
            public string direction;
            public long expectedHiveRevision;
            public long expectedInventoryRevision;
            public long expectedCargoRevision;
            public int sourceSlotIndex;
        }

        [Serializable] private sealed class HiveResponse
        {
            public bool success;
            public string error;
            public string unitCode;
            public long revision;
            public OccupantDto[] occupants;
            public int occupantSlots;
            public int maximumOccupantSlots;
            public int citizenshipBonusSlots;
            public int characterSlotPriceSolars;
            public bool canBuyCharacterSlot;
            public StorageDto storage;
            public string activeCharacterId;
            public string activeCharacterName;
            public CharacterInventoryDto characterInventory;
            public string activeShipDefinitionId;
            public ShipCargoDto shipCargo;
            public WalletDto wallet;
            public string operation;
            public int chargedSolars;
        }

        private RectTransform hive;
        private RectTransform world;
        private RectTransform safeArea;
        private DLWPlayerCapsuleController capsule;
        private DLWStationEntryRuntime entry;
        private Button restoreWindow;
        private DLWOrbitalZoomController zoom;
        private DLWOrbitalTransitSystem transit;
        private Button mapButton;
        private GameObject prompt;
        private GameObject window;
        private GameObject residentsPanel;
        private RectTransform honeycombBounds;
        private RectTransform honeycombLayout;
        private Vector2 honeycombAvailableSize = new Vector2(-1f, -1f);
        private GameObject storagePanel;
        private TMP_Text unitText;
        private TMP_Text residentSummary;
        private TMP_Text ownerCard;
        private TMP_Text secondSlotCard;
        private TMP_Text thirdSlotCard;
        private sealed class ResidentAvatar
        {
            internal GameObject root;
            internal TMP_Text heading;
            internal TMP_Text details;
            internal Image portrait, frame, background;
        }
        private readonly ResidentAvatar[] residentAvatars = new ResidentAvatar[3];
        private readonly TMP_Text[] cellCaptions = new TMP_Text[10];
        private GameObject selectedCellPanel;
        private RectTransform selectedCellInterior;
        private readonly GameObject[] expansionBlocks = new GameObject[4];
        private TMP_Text selectedCellTitle, selectedCellDetails;
        private int selectedCellIndex = -1;
        private TMP_Text storageSummary;
        private TMP_Text notice;
        private RectTransform storageGrid;
        private RectTransform characterGrid;
        private RectTransform shipCargoGrid;
        private GameObject characterInventoryPanel;
        private GameObject shipCargoPanel;
        private TMP_Text characterInventorySummary;
        private TMP_Text shipCargoSummary;
        private Button characterInventoryTab;
        private Button shipCargoTab;
        private Button residentsTab;
        private Button storageTab;
        private Button characterSlotButton;
        private Button storageUpgradeButton;
        private HiveResponse current;
        private bool requestInFlight;
        private IDisposable scannerInventoryLease;
        private bool storageSelected;
        private bool shipCargoSelected;
        private bool transferViewChosen;
        private GameObject managerPanel;
        private Button managerTab;
        private bool managerSelected;
        private readonly GameObject[] tabBackdrops = new GameObject[2];
        [Serializable] private sealed class ManagerConversation
        {
            public string name, role, portrait, background, frame;
            public ManagerDialogueNode[] nodes;
        }
        [Serializable] private sealed class ManagerDialogueNode
        {
            public string id, text;
            public ManagerDialogueChoice[] choices;
        }
        [Serializable] private sealed class ManagerDialogueChoice { public string label, target; }
        private ManagerConversation managerConversation;
        private TMP_Text managerDialogueText;
        private ScrollRect managerDialogueScroll;
        private readonly Button[] managerChoices = new Button[4];
        private DLWMissingChildQuest ManagerQuest => world != null ? world.GetComponent<DLWMissingChildQuest>() : null;
        private bool ManagerQuestAvailable => ManagerQuest?.HiveQuestAvailable == true;
        private GameObject wellbeingPanel;
        private Button wellbeingTab;
        private bool wellbeingSelected;
        [Serializable] private sealed class WellbeingRequest
        {
            public string token, connectionId, characterId, activityId, transactionId;
        }
        [Serializable] private sealed class WellbeingActivity
        {
            public string activityId, title, needId;
            public int gain, durationSeconds, priceSolars, waterCost;
        }
        [Serializable] private sealed class WellbeingCurrentActivity
        {
            public string activityId, characterId, transactionId;
            public long endsUnix;
            public int remainingSeconds;
        }
        [Serializable] private sealed class WellbeingResponse
        {
            public bool success;
            public string error, characterId, characterName, lastCompletedTransactionId, completedActivityId;
            public int hygiene, rest;
            public long waterStock;
            public long walletSolars;
            public string waterResourceId;
            public WellbeingActivity[] activities;
            public WellbeingCurrentActivity currentActivity;
        }
        private sealed class WellbeingCard
        {
            internal GameObject root;
            internal string activityId;
            internal WellbeingActivity activity;
            internal TMP_Text text;
            internal Button button;
            internal Image progress;
        }
        private readonly WellbeingCard[] wellbeingCards = new WellbeingCard[6];
        private Button hygieneTab, restTab;
        private bool hygieneSelected = true;
        private WellbeingResponse wellbeing;
        private TMP_Text wellbeingSummary, wellbeingStatus;
        private Coroutine wellbeingPoll, wellbeingStart;
        private bool wellbeingRequestInFlight, wellbeingStartInFlight;
        private int wellbeingGeneration;
        private string pendingWellbeingTransaction, pendingWellbeingActivity, pendingWellbeingCharacter;
        private string wellbeingError, observedCompletion;
        private float wellbeingErrorUntil;

        internal static void Create(RectTransform hiveRoot, RectTransform worldRoot, RectTransform safeAreaRoot)
        {
            if (hiveRoot == null || worldRoot == null || safeAreaRoot == null) return;
            DLWResidentialHiveRuntime runtime = hiveRoot.gameObject.AddComponent<DLWResidentialHiveRuntime>();
            runtime.hive = hiveRoot;
            DLWStationEntryRuntime.Get(hiveRoot).OmnidirectionalEntrance = true;
            runtime.world = worldRoot;
            runtime.safeArea = safeAreaRoot;
            runtime.BuildPrompt();
            runtime.BuildWindow();
        }

        private void Update()
        {
            ResolveReferences();
            if (wellbeingSelected && wellbeing != null && wellbeing.success && wellbeing.characterId != DLWOnlineCharacterRosterService.ActiveCharacterId)
            {
                wellbeing = null;
                RenderWellbeing();
            }
            if (hive == null || capsule == null || prompt == null || window == null) return;
            RectTransform player = capsule.transform as RectTransform;
            bool nearby = player != null &&
                (player.anchoredPosition - hive.anchoredPosition).sqrMagnitude <= InteractionDistance * InteractionDistance;
            bool minimizedInside = entry != null && entry.Docked && restoreWindow != null && restoreWindow.gameObject.activeSelf;
            bool show = minimizedInside || (nearby && capsule.enabled && !capsule.IsMovementLocked && !window.activeSelf && (entry == null || !entry.Busy));
            prompt.GetComponent<Button>().interactable = !minimizedInside;
            if (prompt.activeSelf != show) prompt.SetActive(show);
            // Keep contextual actions below windows that were opened above the HUD.
        }

        private void OnDestroy()
        {
            scannerInventoryLease?.Dispose(); scannerInventoryLease = null;
            SceneMusicController.SetHiveAmbience(this, false);
            RestoreControls();
        }

        private void OnEnable()
        {
            DLWOnlineCharacterRosterService.Changed += RefreshResidentAvatars;
            GameCharacterProfileStore.Changed += RefreshResidentAvatars;
            if (window != null && window.activeSelf) SceneMusicController.SetHiveAmbience(this, true);
            if (window != null && window.activeSelf) StartWellbeingPolling();
        }

        private void OnDisable()
        {
            scannerInventoryLease?.Dispose(); scannerInventoryLease = null;
            entry?.Cancel();
            DLWOnlineCharacterRosterService.Changed -= RefreshResidentAvatars;
            GameCharacterProfileStore.Changed -= RefreshResidentAvatars;
            SceneMusicController.SetHiveAmbience(this, false);
            StopWellbeingRequests();
        }

        private void ResolveReferences()
        {
            if (world == null) return;
            if (capsule == null) capsule = world.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (zoom == null) zoom = world.GetComponent<DLWOrbitalZoomController>();
            if (transit == null) transit = world.GetComponent<DLWOrbitalTransitSystem>();
            if (mapButton != null || safeArea == null) return;
            Button[] buttons = safeArea.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i].name != "OpenImperialMap") continue;
                mapButton = buttons[i];
                break;
            }
        }

        private void BuildPrompt()
        {
            Button open = CreateButton(safeArea, "DockResidentialHive", "Войти в соты", OpenWindow, Gold, 18f);
            prompt = open.gameObject;
            DLWObjectActionRuntime.Bind(prompt, open, safeArea, hive, GameLocalization.Text("dlw.sector12.hive.title"),
                GameLocalization.Text("dlw.sector12.hive.lore"));
            DLWObjectActionRuntime.SetInformationCards(prompt,
                new DLWObjectActionRuntime.InformationCard { Title = GameLocalization.Text("dlw.sector12.hive.residents.title"), IconKey = "users",
                    Description = GameLocalization.Text("dlw.sector12.hive.residents") },
                new DLWObjectActionRuntime.InformationCard { Title = GameLocalization.Text("dlw.sector12.hive.storage.title"), IconKey = "package",
                    Description = GameLocalization.Text("dlw.sector12.hive.storage") },
                new DLWObjectActionRuntime.InformationCard { Title = GameLocalization.Text("dlw.sector12.hive.manager.title"), IconKey = "profile",
                    Description = GameLocalization.Text("dlw.sector12.hive.manager") },
                new DLWObjectActionRuntime.InformationCard { Title = GameLocalization.Text("dlw.sector12.hive.hygiene.title"), IconKey = "need-hygiene",
                    Description = GameLocalization.Text("dlw.sector12.hive.hygiene") },
                new DLWObjectActionRuntime.InformationCard { Title = GameLocalization.Text("dlw.sector12.hive.rest.title"), IconKey = "need-rest",
                    Description = GameLocalization.Text("dlw.sector12.hive.rest") });
            prompt.SetActive(false);
        }

        private void BuildWindow()
        {
            Image background = CreatePanel(safeArea, "ResidentialHiveWindow", Ink, Gold);
            Stretch(background.rectTransform, new Vector2(24f, 20f), new Vector2(-24f, -20f));
            window = background.gameObject;
            DLWGameplayModalGuard.Attach(window);
            BuildTabBackdrop(background.rectTransform, 0, "dlw_hive_residents_window_v1");
            BuildTabBackdrop(background.rectTransform, 1, "dlw_hive_storage_window_v1");

            TMP_Text title = CreateText(background.rectTransform, "Title", "Личная жилая сота", 44f,
                FontStyles.Bold, TextAlignmentOptions.Left, Ivory);
            Anchor(title.rectTransform, new Vector2(0.035f, 0.9f), new Vector2(0.58f, 0.975f));
            unitText = CreateText(background.rectTransform, "Unit", "СЕКТОР 12 · МОДУЛЬ —", 15f,
                FontStyles.Bold, TextAlignmentOptions.Left, Cyan);
            Anchor(unitText.rectTransform, new Vector2(0.035f, 0.855f), new Vector2(0.58f, 0.91f));
            title.gameObject.SetActive(false);
            unitText.gameObject.SetActive(false);
            Button close = CreateButton(background.rectTransform, "Close", "Закрыть ×", CloseWindow, Red, 16f);
            DLWCharacterSwitcherRuntime.CharacterActionIcon(close, "close", new Vector2(.905f,.865f), new Vector2(.97f,.98f), Red);
            Button minimize = CreateButton(background.rectTransform, "MinimizeHive", "Свернуть", MinimizeWindow, Cyan, 16f);
            DLWCharacterSwitcherRuntime.CharacterActionIcon(minimize, "minimize", new Vector2(.82f,.865f), new Vector2(.885f,.98f), Cyan);
            restoreWindow = CreateButton(safeArea, "RestoreHive", "В СОТАХ · РАЗВЕРНУТЬ", RestoreWindow, Cyan, 28f);
            Anchor(restoreWindow.image.rectTransform, new Vector2(.34f,.025f), new Vector2(.66f,.12f));
            restoreWindow.gameObject.SetActive(false);
            restoreWindow.transform.SetParent(prompt.transform, false);
            DLWObjectActionRuntime.BindAdditional(prompt, restoreWindow, "expand", GameLocalization.Text("dlw.sector12.hive.restore"),
                () => entry != null && entry.Docked && restoreWindow != null && restoreWindow.gameObject.activeSelf);

            residentsTab = CreateButton(background.rectTransform, "ResidentsTab", "Проживающие",
                ShowResidents, Gold, 18f);
            Anchor(residentsTab.image.rectTransform, new Vector2(.80f, .70f), new Vector2(.98f, .82f));
            storageTab = CreateButton(background.rectTransform, "StorageTab", "Хранилище",
                ShowStorage, Cyan, 18f);
            Anchor(storageTab.image.rectTransform, new Vector2(.80f, .56f), new Vector2(.98f, .68f));
            wellbeingTab = CreateButton(background.rectTransform, "WellbeingTab", "Быт", ShowWellbeing, Cyan, 32f);
            Anchor(wellbeingTab.image.rectTransform, new Vector2(.80f, .42f), new Vector2(.98f, .54f));
            managerTab = CreateButton(background.rectTransform, "ManagerTab", "Управляющая", ShowManager, Cyan, 32f);
            Anchor(managerTab.image.rectTransform, new Vector2(.80f, .28f), new Vector2(.98f, .40f));
            DLWObjectActionRuntime.BindQuestTab(managerTab, () => false, () => ManagerQuestAvailable);
            foreach (Button tab in new[] { residentsTab, storageTab, wellbeingTab, managerTab })
            {
                TMP_Text label = tab.GetComponentInChildren<TMP_Text>();
                label.enableAutoSizing = true;
                label.fontSizeMin = 20f;
                label.fontSizeMax = 32f;
            }

            residentsPanel = BuildResidentsPanel(background.rectTransform);
            storagePanel = BuildStoragePanel(background.rectTransform);
            BuildManagerPanel(background.rectTransform);
            BuildWellbeingPanel(background.rectTransform);
            for (int i = 0; i < tabBackdrops.Length; i++)
            {
                if (tabBackdrops[i] == null) continue;
                Image surface = (i == 0 ? residentsPanel : storagePanel).GetComponent<Image>();
                surface.color = Color.clear;
                var border = surface.GetComponent<Outline>();
                if (border != null) border.enabled = false;
            }
            Anchor(residentsPanel.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
            residentsPanel.GetComponent<Image>().raycastTarget = false;
            Anchor(storagePanel.GetComponent<RectTransform>(), new Vector2(.015f,.02f), new Vector2(.775f,.98f));
            notice = CreateText(background.rectTransform, "Notice", "", 16f, FontStyles.Bold,
                TextAlignmentOptions.Center, Gold);
            Anchor(notice.rectTransform, new Vector2(.02f, .025f), new Vector2(.77f, .09f));
            notice.gameObject.SetActive(false);
            // Keep window navigation above the focused-cell overlay.
            foreach (Button navigation in new[] { residentsTab, storageTab, wellbeingTab, managerTab, close, minimize })
                navigation.transform.SetAsLastSibling();
            window.SetActive(false);
            ShowResidents();
        }

        private GameObject BuildResidentsPanel(RectTransform parent)
        {
            Image panel = CreatePanel(parent, "ResidentsPanel", Panel, Gold);
            Anchor(panel.rectTransform, new Vector2(0.035f, 0.115f), new Vector2(0.965f, 0.70f));
            TMP_Text heading = CreateText(panel.rectTransform, "Heading", "Кто проживает в соте", 24f,
                FontStyles.Bold, TextAlignmentOptions.Left, Gold);
            Anchor(heading.rectTransform, new Vector2(0.035f, 0.84f), new Vector2(0.62f, 0.95f));
            heading.gameObject.SetActive(false);
            residentSummary = CreateText(panel.rectTransform, "Summary", "ЖИЛЫЕ МЕСТА: —", 17f,
                FontStyles.Bold, TextAlignmentOptions.Right, Cyan);
            Anchor(residentSummary.rectTransform, new Vector2(.80f, .14f), new Vector2(.98f, .26f));
            residentSummary.alignment = TextAlignmentOptions.Center;
            residentSummary.enableAutoSizing = true;
            residentSummary.fontSizeMin = 20f;
            residentSummary.fontSizeMax = 32f;

            honeycombBounds = CreateRect(panel.rectTransform, "HoneycombBounds");
            Anchor(honeycombBounds, new Vector2(0f, .012f), new Vector2(.705f, .988f));
            honeycombBounds.offsetMin = new Vector2(4f, 16f);
            honeycombBounds.offsetMax = new Vector2(0f, -16f);
            RectTransform honeycomb = CreateRect(honeycombBounds, "Honeycomb");
            honeycombLayout = honeycomb;
            honeycomb.anchorMin = honeycomb.anchorMax = honeycomb.pivot = new Vector2(0f, .5f);
            FitHoneycombToLeftEdge();
            RectTransform owner = CreateResidentHex(honeycomb, "OwnerSlot", 0, Green);
            ownerCard = CreateText(owner, "Owner", "СЛОТ 01\nСИНХРОНИЗАЦИЯ...", 38f,
                FontStyles.Bold, TextAlignmentOptions.Center, Ivory);
            Anchor(ownerCard.rectTransform, new Vector2(0.07f, 0.12f), new Vector2(0.93f, 0.88f));

            RectTransform second = CreateResidentHex(honeycomb, "SecondSlot", 1, Cyan);
            secondSlotCard = CreateText(second, "Second", "СЛОТ 02\nЗАБЛОКИРОВАН", 38f,
                FontStyles.Bold, TextAlignmentOptions.Center, Ivory);
            Anchor(secondSlotCard.rectTransform, new Vector2(0.06f, 0.37f), new Vector2(0.94f, 0.95f));
            characterSlotButton = CreateButton(panel.rectTransform, "BuyCharacterSlot",
                "КУПИТЬ СЛОТ · 0 SOL", BuyCharacterSlot, Green, 16f);
            Anchor(characterSlotButton.image.rectTransform, new Vector2(.80f, .025f), new Vector2(.98f, .12f));
            TMP_Text expansionLabel = characterSlotButton.GetComponentInChildren<TMP_Text>();
            expansionLabel.enableAutoSizing = true;
            expansionLabel.fontSizeMin = 18f;
            expansionLabel.fontSizeMax = 32f;
            RectTransform third = CreateResidentHex(honeycomb, "ThirdSlot", 2, Gold);
            thirdSlotCard = CreateText(third, "Third", "СЛОТ 03\nГРАЖДАНСТВО", 30f,
                FontStyles.Bold, TextAlignmentOptions.Center, Ivory);
            Anchor(thirdSlotCard.rectTransform, new Vector2(0.06f, 0.12f), new Vector2(0.94f, 0.88f));
            ownerCard.fontSize = 30f;
            secondSlotCard.fontSize = 30f;
            residentAvatars[0] = BuildResidentAvatar(owner, ownerCard, 0);
            residentAvatars[1] = BuildResidentAvatar(second, secondSlotCard, 1);
            residentAvatars[2] = BuildResidentAvatar(third, thirdSlotCard, 2);
            for (int i = 3; i < 10; i++)
                CreateResidentHex(honeycomb, "FutureRoom_" + (i + 1).ToString("00"), i,
                    new Color(Cyan.r, Cyan.g, Cyan.b, .55f));
            BuildFloorMarkers(panel.rectTransform);
            BuildCellInteraction(panel.rectTransform, honeycomb);
            return panel.gameObject;
        }

        private void BuildCellInteraction(RectTransform parent, RectTransform grid)
        {
            for (int i = 0; i < grid.childCount; i++)
            {
                int index = i;
                RectTransform cell = (RectTransform)grid.GetChild(i);
                Graphic surface = cell.GetComponent<Graphic>();
                surface.raycastTarget = true;
                cell.gameObject.AddComponent<DLWHiveCellRaycastFilter>();
                Button button = cell.gameObject.AddComponent<Button>();
                button.targetGraphic = surface;
                button.onClick.AddListener(() => OpenSelectedCell(index));
                ColorBlock colors = button.colors;
                colors.highlightedColor = new Color(.8f, .94f, 1f, 1f);
                colors.pressedColor = new Color(.52f, .75f, .9f, 1f);
                button.colors = colors;
                Image icon = DLWPhoneHudStyle.Icon(cell, i == 3 ? "need-hygiene" : i == 4 ? "need-rest" : "need-privacy", Cyan, 64f, 0f, "CellIcon");
                Anchor(icon.rectTransform, new Vector2(.32f, .40f), new Vector2(.68f, .72f));
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                TMP_Text caption = CreateText(cell, "CellCaption", "СОТА " + (index + 1).ToString("00"),
                    24f, FontStyles.Bold, TextAlignmentOptions.Center, Ivory);
                Anchor(caption.rectTransform, new Vector2(.18f, .20f), new Vector2(.82f, .39f));
                caption.enableAutoSizing = true; caption.fontSizeMin = 14f; caption.fontSizeMax = 26f;
                cellCaptions[i] = caption;
            }
            RectTransform overlay = CreateRect(parent, "SelectedCellWindow");
            Anchor(overlay, Vector2.zero, Vector2.one);
            overlay.gameObject.AddComponent<CanvasRenderer>();
            Image backdrop = overlay.gameObject.AddComponent<Image>();
            backdrop.color = new Color(.005f, .015f, .03f, .96f);
            backdrop.raycastTarget = true;
            selectedCellPanel = overlay.gameObject;

            RectTransform bounds = CreateRect(overlay, "SelectedCellBounds");
            Anchor(bounds, new Vector2(.20f, .035f), new Vector2(.80f, .965f));
            RectTransform interior = CreateResidentHex(bounds, "SelectedCellInterior", 0, Cyan);
            selectedCellInterior = interior;
            var fit = interior.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = Mathf.Sqrt(3f) / 2f;
            selectedCellTitle = CreateText(interior, "SelectedCellTitle", "", 36f,
                FontStyles.Bold, TextAlignmentOptions.Center, Ivory);
            Anchor(selectedCellTitle.rectTransform, new Vector2(.25f, .77f), new Vector2(.75f, .86f));
            selectedCellTitle.enableAutoSizing = true;
            selectedCellTitle.fontSizeMin = 20f; selectedCellTitle.fontSizeMax = 36f;

            // Four reserved internal blocks; no upgrade or purchase is committed by this view.
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? .19f : .52f;
                float y = i < 2 ? .535f : .325f;
                Image block = CreatePanel(interior, "ExpansionBlock_" + (i + 1), Ink, Cyan);
                Anchor(block.rectTransform, new Vector2(x, y), new Vector2(x + .29f, y + .18f));
                block.raycastTarget = false;
                expansionBlocks[i] = block.gameObject;
                TMP_Text plus = CreateText(block.transform, "ExpansionPoint", "+", 48f,
                    FontStyles.Normal, TextAlignmentOptions.Center, Cyan);
                Anchor(plus.rectTransform, new Vector2(.2f, .35f), new Vector2(.8f, .92f));
                plus.enableAutoSizing = true; plus.fontSizeMin = 24f; plus.fontSizeMax = 48f;
                TMP_Text label = CreateText(block.transform, "BlockLabel", "БЛОК " + (i + 1).ToString("00"), 24f,
                    FontStyles.Bold, TextAlignmentOptions.Center, Ivory);
                Anchor(label.rectTransform, new Vector2(.08f, .08f), new Vector2(.92f, .38f));
                label.enableAutoSizing = true; label.fontSizeMin = 14f; label.fontSizeMax = 24f;
            }
            selectedCellDetails = CreateText(interior, "SelectedCellDetails", "", 24f,
                FontStyles.Normal, TextAlignmentOptions.Center, Ivory);
            Anchor(selectedCellDetails.rectTransform, new Vector2(.26f, .16f), new Vector2(.74f, .30f));
            selectedCellDetails.enableAutoSizing = true;
            selectedCellDetails.fontSizeMin = 14f; selectedCellDetails.fontSizeMax = 24f;
            Button back = CreateButton(overlay, "BackToCells", "К СОТАМ", CloseSelectedCell, Cyan, 24f);
            Anchor(back.GetComponent<RectTransform>(), new Vector2(.025f, .85f), new Vector2(.18f, .96f));
            selectedCellPanel.SetActive(false);
            RefreshCellCaptions();
        }

        private void OpenSelectedCell(int index)
        {
            if (index < 0 || index >= cellCaptions.Length || selectedCellPanel == null) return;
            selectedCellIndex = index;
            wellbeingSelected = index == 3 || index == 4;
            wellbeingPanel.SetActive(wellbeingSelected);
            if (wellbeingSelected) SelectWellbeingNeed(index == 3);
            for (int i = 0; i < expansionBlocks.Length; i++)
                expansionBlocks[i].SetActive(!wellbeingSelected || i == 3);
            selectedCellDetails.gameObject.SetActive(!wellbeingSelected);
            RenderSelectedCell();
            selectedCellPanel.SetActive(true);
            selectedCellPanel.transform.SetAsLastSibling();
        }

        private void CloseSelectedCell()
        {
            selectedCellIndex = -1;
            wellbeingSelected = false;
            if (wellbeingPanel != null) wellbeingPanel.SetActive(false);
            if (selectedCellPanel != null) selectedCellPanel.SetActive(false);
        }

        private void RefreshCellCaptions()
        {
            for (int i = 0; i < residentAvatars.Length; i++)
            {
                ResidentAvatar avatar = residentAvatars[i];
                if (avatar == null) continue;
                avatar.root.SetActive(false); avatar.heading.gameObject.SetActive(false);
                avatar.details.gameObject.SetActive(false);
            }
            for (int i = 0; i < cellCaptions.Length; i++)
            {
                if (cellCaptions[i] == null) continue;
                OccupantDto occupant = current != null && current.success && current.occupants != null
                    ? Array.Find(current.occupants, value => value != null && value.slotIndex == i) : null;
                cellCaptions[i].text = i == 3 ? "ГИГИЕНА" : i == 4 ? "СОН И ОТДЫХ" : "СОТА " + (i + 1).ToString("00") +
                    (occupant != null && occupant.occupied ? "\n<size=80%>" + occupant.displayName + "</size>" : "");
            }
            RenderSelectedCell();
        }

        private void RenderSelectedCell()
        {
            if (selectedCellIndex < 0 || selectedCellTitle == null) return;
            int index = selectedCellIndex;
            selectedCellTitle.text = index == 3 ? "ГИГИЕНА" : index == 4 ? "СОН И ОТДЫХ" : "СОТА " + (index + 1).ToString("00");
            OccupantDto occupant = current != null && current.success && current.occupants != null
                ? Array.Find(current.occupants, value => value != null && value.slotIndex == index) : null;
            bool occupied = occupant != null && occupant.occupied;
            ResidentAvatar source = index < residentAvatars.Length ? residentAvatars[index] : null;
            selectedCellDetails.text = index >= residentAvatars.Length ? "Назначение этой соты ещё не выбрано." :
                current == null || !current.success ? "Данные жилого места пока недоступны." :
                occupied ? (source != null ? source.details.text : occupant.displayName + "\n" + occupant.role) :
                index < current.occupantSlots ? "Свободное жилое место." :
                index == 2 && current.citizenshipBonusSlots == 0 ? "Жилое место закрыто.\nДоступно с гражданством." :
                "Жилое место пока закрыто.";
        }

        private void BuildFloorMarkers(RectTransform parent)
        {
            RectTransform column = CreateRect(parent, "FloorMarkers");
            Anchor(column, new Vector2(.72f, .04f), new Vector2(.785f, .96f));
            for (int i = 0; i < 2; i++)
            {
                bool up = i == 0;
                RectTransform bounds = CreateRect(column, up ? "FloorUpBounds" : "FloorDownBounds");
                Anchor(bounds, new Vector2(0f, up ? .82f : 0f), new Vector2(1f, up ? 1f : .18f));
                RectTransform marker = CreateResidentHex(bounds, up ? "FloorUp" : "FloorDown", 0, Cyan);
                var fit = marker.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fit.aspectRatio = Mathf.Sqrt(3f) / 2f;
                for (int side = 0; side < 2; side++)
                {
                    Image stroke = CreateAvatarLayer(marker, "ArrowStroke_" + side, false);
                    stroke.color = Cyan;
                    float x = side == 0 ? .40f : .60f;
                    Anchor(stroke.rectTransform, new Vector2(x - .15f, .485f), new Vector2(x + .15f, .515f));
                    float angle = (side == 0 ? 45f : -45f) * (up ? 1f : -1f);
                    stroke.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                }
                // Visual placeholders only; floor selection will be implemented separately.
            }
        }

        private static RectTransform CreateResidentHex(RectTransform parent, string name, int index, Color accent)
        {
            RectTransform cell = CreateRect(parent, name);
            // Ten cells: original seven plus three on the right; total width is four cells.
            Vector2 offset;
            switch (index)
            {
                case 1: offset = new Vector2(-.125f, .3f); break;
                case 2: offset = new Vector2(.125f, .3f); break;
                case 3: offset = new Vector2(.25f, 0f); break;
                case 4: offset = new Vector2(.125f, -.3f); break;
                case 5: offset = new Vector2(-.125f, -.3f); break;
                case 6: offset = new Vector2(-.25f, 0f); break;
                case 7: offset = new Vector2(.375f, .3f); break;
                case 8: offset = new Vector2(.50f, 0f); break;
                case 9: offset = new Vector2(.375f, -.3f); break;
                default: offset = Vector2.zero; break;
            }
            Vector2 center = new Vector2(.375f, .5f) + offset;
            // Keep lattice centres fixed and leave a narrow, equal gap along adjacent edges.
            Vector2 halfSize = new Vector2(.125f, .2f) * .975f;
            Anchor(cell, center - halfSize, center + halfSize);
            cell.gameObject.AddComponent<CanvasRenderer>();
            Texture2D glass = global::DownloadedResources.Load<Texture2D>("DynastyLegacy/UI/Panels/dlw_hive_rounded_blue_glass_v1");
            if (glass != null)
            {
                var art = cell.gameObject.AddComponent<RawImage>();
                art.texture = glass;
                // Trim source safety margins in UVs; retain two pixels beyond the alpha silhouette.
                art.uvRect = new Rect(97f / 1254f, 44f / 1254f, 1060f / 1254f, 1182f / 1254f);
                art.color = Color.white;
                art.raycastTarget = false;
                return cell;
            }
            var surface = cell.gameObject.AddComponent<DLWHiveHexGraphic>();
            surface.color = Color.white;
            surface.raycastTarget = false;
            return cell;
        }

        private ResidentAvatar BuildResidentAvatar(RectTransform parent, TMP_Text details, int index)
        {
            var view = new ResidentAvatar { details = details };
            view.heading = CreateText(parent, "SlotHeading", "СОТА " + (index + 1).ToString("00"),
                28f, FontStyles.Bold, TextAlignmentOptions.Center, Ivory);
            Anchor(view.heading.rectTransform, new Vector2(.23f, .77f), new Vector2(.77f, .87f));
            view.heading.enableAutoSizing = true;
            view.heading.fontSizeMin = 10f;
            view.heading.fontSizeMax = 22f;
            RectTransform bounds = new GameObject("ResidentAvatar", typeof(RectTransform)).GetComponent<RectTransform>();
            bounds.SetParent(parent, false);
            Anchor(bounds, new Vector2(.20f, .31f), new Vector2(.80f, .76f));
            view.root = bounds.gameObject;
            RectTransform square = new GameObject("SquarePortrait", typeof(RectTransform), typeof(AspectRatioFitter))
                .GetComponent<RectTransform>();
            square.SetParent(bounds, false);
            var aspect = square.GetComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 1f;
            RectTransform picture = new GameObject("PictureWindow", typeof(RectTransform), typeof(RectMask2D))
                .GetComponent<RectTransform>();
            picture.SetParent(square, false);
            Anchor(picture, new Vector2(.15f, .15f), new Vector2(.85f, .85f));
            view.background = CreateAvatarLayer(picture, "Background", false);
            view.portrait = CreateAvatarLayer(picture, "Portrait", true);
            Anchor(view.portrait.rectTransform, new Vector2(.02f, 0f), new Vector2(.98f, .96f));
            view.frame = CreateAvatarLayer(square, "Frame", true);
            view.root.SetActive(false);
            view.heading.gameObject.SetActive(false);
            details.enableAutoSizing = true;
            details.fontSizeMin = 10f;
            details.fontSizeMax = 22f;
            return view;
        }

        private static Image CreateAvatarLayer(RectTransform parent, string name, bool preserveAspect)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            Anchor(image.rectTransform, Vector2.zero, Vector2.one);
            image.color = Color.white;
            image.raycastTarget = false;
            image.preserveAspect = preserveAspect;
            return image;
        }

        private void RefreshResidentAvatars()
        {
            for (int i = 0; i < residentAvatars.Length; i++)
            {
                ResidentAvatar view = residentAvatars[i];
                if (view == null) continue;
                int slotIndex = i;
                OccupantDto occupant = current != null && current.success && current.occupants != null
                    ? Array.Find(current.occupants, value => value != null && value.slotIndex == slotIndex) : null;
                bool occupied = occupant != null && occupant.occupied;
                view.heading.gameObject.SetActive(occupied);
                Anchor(view.details.rectTransform, new Vector2(.20f, occupied ? .13f : .27f),
                    new Vector2(.80f, occupied ? .30f : .73f));
                DLWOnlineCharacterRecord character = null;
                if (occupied)
                {
                    view.details.text = occupant.displayName + "\n<size=85%>" + occupant.role + "</size>";
                    foreach (var candidate in DLWOnlineCharacterRosterService.Characters)
                    {
                        if (candidate == null) continue;
                        if (occupant.kind == "player" ? candidate.kind == "player" :
                            string.Equals(candidate.characterId, occupant.characterId, StringComparison.Ordinal))
                        { character = candidate; break; }
                    }
                    if (character == null && occupant.kind == "player" && GameCharacterProfileStore.Current != null)
                        character = new DLWOnlineCharacterRecord { kind = "player" };
                    if (character == null && (occupant.kind == "child" || occupant.kind == "family"))
                        character = new DLWOnlineCharacterRecord { kind = occupant.kind, ageStage = occupant.ageStage,
                            characterId = occupant.characterId, nickname = occupant.displayName, age = occupant.age, guardianId = occupant.guardianId,
                            gender = occupant.gender, portraitId = occupant.portraitId, adultAtUnix = occupant.adultAtUnix };
                }
                view.root.SetActive(character != null);
                if (character == null)
                {
                    view.portrait.sprite = null;
                    view.portrait.enabled = false;
                    continue;
                }
                DLWCharacterSwitcherRuntime.ResolveQuickAppearance(character, out string portrait, out string frame, out string background);
                view.portrait.sprite = ProfileAvatarBuilderCatalog.GetPortraitSprite(portrait);
                view.background.sprite = ProfileAvatarBuilderCatalog.GetBackgroundSprite(background);
                view.frame.sprite = ProfileAvatarBuilderCatalog.GetFrameSprite(frame);
                view.portrait.enabled = view.portrait.sprite != null;
                view.portrait.color = Color.white;
                if (DLWFamilyPresentation.IsChild(character))
                {
                    view.details.text = occupant.displayName + "\n<size=80%>" + DLWFamilyPresentation.Summary(character) + "</size>";
                    DLWFamilyPresentation.ApplyPortrait(view.portrait, character);
                }
                view.background.enabled = view.background.sprite != null;
                view.frame.enabled = view.frame.sprite != null;
            }
            RefreshCellCaptions();
        }

        private GameObject BuildStoragePanel(RectTransform parent)
        {
            Image panel = CreatePanel(parent, "StoragePanel", Panel, Cyan);
            Anchor(panel.rectTransform, new Vector2(0.035f, 0.115f), new Vector2(0.965f, 0.70f));
            TMP_Text heading = CreateText(panel.rectTransform, "Heading", "Личное хранилище", 24f,
                FontStyles.Bold, TextAlignmentOptions.Left, Cyan);
            Anchor(heading.rectTransform, new Vector2(0.035f, 0.84f), new Vector2(0.58f, 0.95f));
            storageSummary = CreateText(panel.rectTransform, "Summary", "ЯЧЕЙКИ: — · ВЕС: —", 17f,
                FontStyles.Bold, TextAlignmentOptions.Right, Gold);
            Anchor(storageSummary.rectTransform, new Vector2(0.50f, 0.79f), new Vector2(0.965f, 0.97f));

            Image gridPanel = CreatePanel(panel.rectTransform, "GridFrame", new Color(0.012f, 0.035f, 0.05f, 1f), Cyan);
            Anchor(gridPanel.rectTransform, new Vector2(0.025f, 0.055f), new Vector2(0.515f, 0.76f));
            storageGrid = new GameObject("StorageGrid", typeof(RectTransform)).GetComponent<RectTransform>();
            storageGrid.SetParent(gridPanel.rectTransform, false);
            Stretch(storageGrid, new Vector2(8f, 8f), new Vector2(-8f, -8f));

            characterInventoryTab = CreateButton(panel.rectTransform, "CharacterInventoryTab",
                "ПЕРСОНАЖ", ShowCharacterInventory, Gold, 11f);
            Anchor(characterInventoryTab.image.rectTransform,
                new Vector2(.535f, .655f), new Vector2(.75f, .775f));
            shipCargoTab = CreateButton(panel.rectTransform, "ShipCargoTab",
                "ТРЮМ КОРАБЛЯ", ShowShipCargo, Cyan, 11f);
            Anchor(shipCargoTab.image.rectTransform,
                new Vector2(.76f, .655f), new Vector2(.975f, .775f));
            foreach (Button tab in new[] { characterInventoryTab, shipCargoTab })
            {
                var label = tab.GetComponentInChildren<TMP_Text>();
                label.gameObject.SetActive(false);
                tab.transition = Selectable.Transition.None;
                tab.image.color = Color.clear;
                var outline = tab.GetComponent<Outline>();
                if (outline != null) outline.enabled = false;
            }

            Image characterPanel = CreatePanel(panel.rectTransform, "CharacterInventoryFrame",
                new Color(0.012f, 0.035f, 0.05f, 1f), Gold);
            Anchor(characterPanel.rectTransform, new Vector2(0.535f, 0.19f), new Vector2(0.975f, 0.64f));
            characterInventoryPanel = characterPanel.gameObject;
            characterInventorySummary = CreateText(characterPanel.rectTransform, "CharacterSummary",
                "ИНВЕНТАРЬ ПЕРСОНАЖА · —", 13f, FontStyles.Bold,
                TextAlignmentOptions.Center, Gold);
            Anchor(characterInventorySummary.rectTransform, new Vector2(.04f, .84f), new Vector2(.96f, .98f));
            characterGrid = new GameObject("CharacterInventoryGrid", typeof(RectTransform)).GetComponent<RectTransform>();
            characterGrid.SetParent(characterPanel.rectTransform, false);
            Anchor(characterGrid, new Vector2(.025f, .04f), new Vector2(.975f, .82f));

            Image cargoPanel = CreatePanel(panel.rectTransform, "ShipCargoFrame",
                new Color(0.012f, 0.035f, 0.05f, 1f), Cyan);
            Anchor(cargoPanel.rectTransform, new Vector2(0.535f, 0.19f), new Vector2(0.975f, 0.64f));
            shipCargoPanel = cargoPanel.gameObject;
            shipCargoSummary = CreateText(cargoPanel.rectTransform, "ShipCargoSummary",
                "ТРЮМ КОРАБЛЯ · —", 13f, FontStyles.Bold, TextAlignmentOptions.Center, Cyan);
            Anchor(shipCargoSummary.rectTransform, new Vector2(.04f, .84f), new Vector2(.96f, .98f));
            shipCargoGrid = new GameObject("ShipCargoGrid", typeof(RectTransform)).GetComponent<RectTransform>();
            shipCargoGrid.SetParent(cargoPanel.rectTransform, false);
            Anchor(shipCargoGrid, new Vector2(.025f, .04f), new Vector2(.975f, .82f));
            shipCargoPanel.SetActive(false);

            storageUpgradeButton = CreateButton(panel.rectTransform, "UpgradeStorage",
                "РАСШИРИТЬ ХРАНИЛИЩЕ · +4 ЯЧЕЙКИ · +100 ВЕСА · 0 SOL",
                UpgradeStorage, Green, 12f);
            Anchor(storageUpgradeButton.image.rectTransform,
                new Vector2(0.535f, 0.055f), new Vector2(0.975f, 0.17f));
            return panel.gameObject;
        }

        private void BuildTabBackdrop(RectTransform parent, int tabIndex, string resourceName)
        {
            Texture2D texture = global::DownloadedResources.Load<Texture2D>("DynastyLegacy/" + resourceName);
            if (texture == null) return;
            RectTransform viewport = CreateRect(parent, "HiveBackdrop_" + tabIndex);
            Stretch(viewport);
            Image silhouette = viewport.gameObject.AddComponent<Image>();
            DLWPhoneHudStyle.Round(silhouette, 16f, Color.clear);
            silhouette.GetComponent<Outline>().enabled = false;
            silhouette.raycastTarget = false;
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var art = new GameObject("HiveInterior", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage))
                .GetComponent<RawImage>();
            art.transform.SetParent(viewport, false);
            art.texture = texture;
            art.uvRect = new Rect(10f / 1672f, 14f / 941f, 1652f / 1672f, 917f / 941f);
            art.color = new Color(.38f,.38f,.38f,1f);
            art.raycastTarget = false;
            Stretch(art.rectTransform);
            tabBackdrops[tabIndex] = viewport.gameObject;
            viewport.gameObject.SetActive(false);
        }

        private void BuildWellbeingPanel(RectTransform parent)
        {
            wellbeingPanel = CreateRect(selectedCellInterior, "WellbeingPanel").gameObject;
            Anchor((RectTransform)wellbeingPanel.transform, Vector2.zero, Vector2.one);
            wellbeingSummary = CreateText(wellbeingPanel.transform, "NeedsSummary", "СИНХРОНИЗАЦИЯ...", 34f,
                FontStyles.Bold, TextAlignmentOptions.Center, Ivory);
            Anchor(wellbeingSummary.rectTransform, new Vector2(.23f,.72f), new Vector2(.77f,.77f));
            wellbeingSummary.enableAutoSizing = true; wellbeingSummary.fontSizeMin = 12f; wellbeingSummary.fontSizeMax = 18f;
            hygieneTab = CreateButton(wellbeingPanel.transform, "HygieneTab", "ГИГИЕНА", () => SelectWellbeingNeed(true), Cyan, 32f);
            restTab = CreateButton(wellbeingPanel.transform, "RestTab", "СОН И ОТДЫХ", () => SelectWellbeingNeed(false), Cyan, 32f);
            Anchor(hygieneTab.image.rectTransform, new Vector2(.20f,.77f), new Vector2(.49f,.87f));
            Anchor(restTab.image.rectTransform, new Vector2(.51f,.77f), new Vector2(.80f,.87f));
            foreach (Button tab in new[] { hygieneTab, restTab })
            {
                Image icon = DLWPhoneHudStyle.Icon(tab.image.rectTransform, tab == hygieneTab ? "need-hygiene" : "need-rest",
                    Cyan, 42f, 18f, "NeedIcon");
                icon.raycastTarget = false;
                tab.GetComponentInChildren<TMP_Text>().rectTransform.offsetMin = new Vector2(74f,4f);
            }
            wellbeingStatus = CreateText(wellbeingPanel.transform, "ServiceStatus", "", 32f,
                FontStyles.Normal, TextAlignmentOptions.Center, Ivory);
            Anchor(wellbeingStatus.rectTransform, new Vector2(.24f,.16f), new Vector2(.76f,.30f));
            wellbeingStatus.enableAutoSizing = true; wellbeingStatus.fontSizeMin = 14f; wellbeingStatus.fontSizeMax = 20f;
            hygieneTab.gameObject.SetActive(false); restTab.gameObject.SetActive(false);
            string[] ids = { "wash", "shower", "hygiene_full", "nap", "sleep", "full_sleep" };
            for (int i = 0; i < wellbeingCards.Length; i++)
            {
                var card = new WellbeingCard { activityId = ids[i] };
                Image panel = CreatePanel(wellbeingPanel.transform, "Wellbeing_" + card.activityId, Panel, Cyan);
                card.root = panel.gameObject;
                int slot = i % 3;
                float x = slot % 2 == 0 ? .19f : .52f;
                float y = slot < 2 ? .535f : .325f;
                Anchor(panel.rectTransform, new Vector2(x, y), new Vector2(x + .29f, y + .18f));
                Image icon = DLWPhoneHudStyle.Icon(panel.rectTransform, i < 3 ? "need-hygiene" : "need-rest",
                    Cyan, 64f, 0f, "NeedIcon");
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(.5f,.96f);
                icon.rectTransform.pivot = new Vector2(.5f,1f); icon.rectTransform.anchoredPosition = Vector2.zero;
                icon.preserveAspect = true; icon.raycastTarget = false;
                icon.gameObject.SetActive(false);
                card.text = CreateText(panel.transform, "ServiceDetails", "ЗАГРУЗКА...", 32f,
                    FontStyles.Normal, TextAlignmentOptions.Center, Ivory);
                Anchor(card.text.rectTransform, new Vector2(.035f,.30f), new Vector2(.965f,.97f));
                card.text.enableAutoSizing = true;
                card.text.fontSizeMin = 11f; card.text.fontSizeMax = 19f;
                card.button = CreateButton(panel.transform, "StartService", "ЗАГРУЗКА...", () => StartWellbeing(card), Green, 32f);
                Anchor(card.button.image.rectTransform, new Vector2(.06f,.055f), new Vector2(.94f,.23f));
                TMP_Text actionLabel = card.button.GetComponentInChildren<TMP_Text>();
                actionLabel.enableAutoSizing = true; actionLabel.fontSizeMin = 10f; actionLabel.fontSizeMax = 17f;
                card.button.interactable = false;
                Image track = CreateAvatarLayer(panel.rectTransform, "ProgressTrack", false);
                track.color = new Color(.03f,.12f,.16f,1f);
                Anchor(track.rectTransform, new Vector2(.07f,.265f), new Vector2(.93f,.28f));
                card.progress = CreateAvatarLayer(track.rectTransform, "Progress", false);
                card.progress.color = Green;
                card.progress.rectTransform.anchorMax = new Vector2(0f,1f);
                wellbeingCards[i] = card;
            }
            SelectWellbeingNeed(true);
            wellbeingPanel.SetActive(false);
        }

        private void SelectWellbeingNeed(bool hygiene)
        {
            hygieneSelected = hygiene;
            for (int i = 0; i < wellbeingCards.Length; i++)
                wellbeingCards[i].root.SetActive(hygiene == (i < 3));
            hygieneTab.image.color = hygiene ? new Color(1f,.92f,.77f,1f) : Color.white;
            restTab.image.color = hygiene ? Color.white : new Color(1f,.92f,.77f,1f);
            RenderWellbeing();
        }

        private void ShowWellbeing()
        {
            ShowResidents();
            OpenSelectedCell(3);
        }

        private void StartWellbeingPolling()
        {
            if (wellbeingPoll == null) wellbeingPoll = StartCoroutine(PollWellbeing());
        }

        private void StopWellbeingRequests()
        {
            wellbeingGeneration++;
            if (wellbeingPoll != null) StopCoroutine(wellbeingPoll);
            if (wellbeingStart != null) StopCoroutine(wellbeingStart);
            wellbeingPoll = null; wellbeingStart = null;
            wellbeingRequestInFlight = false; wellbeingStartInFlight = false;
        }

        private IEnumerator PollWellbeing()
        {
            while (window != null && window.activeSelf)
            {
                if (wellbeingSelected && !wellbeingRequestInFlight)
                {
                    string characterId = DLWOnlineCharacterRosterService.ActiveCharacterId;
                    int generation = wellbeingGeneration;
                    wellbeingRequestInFlight = true;
                    yield return SendWellbeing("state", new WellbeingRequest { characterId = characterId }, response =>
                    {
                        if (generation == wellbeingGeneration && characterId == DLWOnlineCharacterRosterService.ActiveCharacterId)
                            ObserveWellbeing(response, characterId);
                    });
                    wellbeingRequestInFlight = false;
                    RenderWellbeing();
                }
                yield return new WaitForSecondsRealtime(1f);
            }
            wellbeingPoll = null;
        }

        private void ObserveWellbeing(WellbeingResponse response, string requestedCharacter)
        {
            if (response.success && response.characterId != requestedCharacter) return;
            wellbeing = response;
            if (!response.success) return;
            if (!string.IsNullOrEmpty(pendingWellbeingTransaction) &&
                (response.currentActivity?.transactionId == pendingWellbeingTransaction ||
                 response.lastCompletedTransactionId == pendingWellbeingTransaction)) pendingWellbeingTransaction = null;
            if (!string.IsNullOrEmpty(response.lastCompletedTransactionId) && observedCompletion != response.lastCompletedTransactionId)
            {
                observedCompletion = response.lastCompletedTransactionId;
                // Needs are server-authoritative; request their canonical snapshot after completion.
                StartCoroutine(DLWCharacterNeedsService.Fetch(requestedCharacter, snapshot =>
                {
                    if (!snapshot.success || wellbeing == null || !wellbeing.success || wellbeing.characterId != requestedCharacter ||
                        requestedCharacter != DLWOnlineCharacterRosterService.ActiveCharacterId) return;
                    foreach (var need in snapshot.needs)
                    {
                        if (need.needId == "hygiene") wellbeing.hygiene = need.value;
                        if (need.needId == "rest") wellbeing.rest = need.value;
                    }
                    RenderWellbeing();
                }));
            }
        }

        private void RenderWellbeing()
        {
            if (!wellbeingSelected || wellbeingSummary == null) return;
            bool ok = wellbeing != null && wellbeing.success &&
                wellbeing.characterId == DLWOnlineCharacterRosterService.ActiveCharacterId;
            bool busy = ok && !string.IsNullOrEmpty(wellbeing.currentActivity?.activityId);
            wellbeingSummary.text = ok ? wellbeing.characterName + " · ГИГИЕНА " + wellbeing.hygiene +
                "/100 · СОН И ОТДЫХ " + wellbeing.rest + "/100 · " + wellbeing.walletSolars + " SOL" :
                wellbeing == null ? "СИНХРОНИЗАЦИЯ АКТИВНОГО ПЕРСОНАЖА..." : "БЫТ · НЕТ ДАННЫХ СЕРВЕРА";
            bool error = !string.IsNullOrEmpty(wellbeingError) && Time.unscaledTime < wellbeingErrorUntil;
            wellbeingStatus.color = error || (wellbeing != null && !ok) ? Red : Ivory;
            wellbeingStatus.text = error ? wellbeingError : !ok ? (wellbeing == null ? "" : WellbeingError(wellbeing.error)) : busy
                ? "ЗАНЯТИЕ ПРОДОЛЖАЕТСЯ · " + WellbeingDuration(wellbeing.currentActivity.remainingSeconds)
                : hygieneSelected ? "ВОДЫ НА СКЛАДЕ СЕКТОРА 3: " + wellbeing.waterStock + " · ВОССТАНОВЛЕНИЕ ДО 100" :
                "ВЫБЕРИТЕ ПРОДОЛЖИТЕЛЬНОСТЬ ОТДЫХА · ВОССТАНОВЛЕНИЕ ДО 100";
            foreach (var card in wellbeingCards)
            {
                card.activity = ok && wellbeing.activities != null ? Array.Find(wellbeing.activities,
                    item => item != null && item.activityId == card.activityId) : null;
                var activity = card.activity;
                if (activity == null)
                {
                    card.text.text = wellbeing == null ? "ЗАГРУЗКА..." : "УСЛУГА НЕДОСТУПНА";
                    card.button.interactable = false; card.button.GetComponentInChildren<TMP_Text>().text = "НЕДОСТУПНО";
                    card.progress.rectTransform.anchorMax = new Vector2(0f,1f); continue;
                }
                bool full = (activity.needId == "hygiene" ? wellbeing.hygiene : wellbeing.rest) >= 100;
                bool waterAvailable = wellbeing.waterStock >= activity.waterCost;
                bool canPay = wellbeing.walletSolars >= activity.priceSolars;
                card.text.text = "<b>" + activity.title + "</b>\n+" + activity.gain +
                    (activity.needId == "hygiene" ? " ГИГИЕНЫ" : " СНА И ОТДЫХА") + "\n" + WellbeingDuration(activity.durationSeconds) +
                    "\n" + (activity.priceSolars == 0 ? "БЕСПЛАТНО" : activity.priceSolars + " SOL") +
                    (activity.waterCost > 0 ? "\nВода: " + activity.waterCost + " ед." : "");
                card.button.GetComponentInChildren<TMP_Text>().text = busy ? "ЗАНЯТИЕ ИДЁТ" : full ? "ПОТРЕБНОСТЬ ПОЛНА" :
                    !waterAvailable ? "НЕТ ВОДЫ" : !canPay ? "НЕДОСТАТОЧНО SOL" : "НАЧАТЬ";
                card.button.interactable = !wellbeingRequestInFlight && !requestInFlight && !busy && !full && waterAvailable && canPay;
                bool ownActivity = busy && wellbeing.currentActivity.activityId == activity.activityId;
                float progress = ownActivity ? 1f - (float)wellbeing.currentActivity.remainingSeconds / Mathf.Max(1, activity.durationSeconds) : 0f;
                card.progress.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(progress),1f);
            }
        }

        private void StartWellbeing(WellbeingCard card)
        {
            if (wellbeingRequestInFlight || requestInFlight || wellbeing == null || !wellbeing.success || card.activity == null ||
                wellbeing.characterId != DLWOnlineCharacterRosterService.ActiveCharacterId) return;
            wellbeingStart = StartCoroutine(StartWellbeingRequest(card.activity.activityId, wellbeing.characterId));
        }

        private IEnumerator StartWellbeingRequest(string activityId, string characterId)
        {
            wellbeingRequestInFlight = true; wellbeingStartInFlight = true;
            RenderWellbeing();
            if (string.IsNullOrEmpty(pendingWellbeingTransaction) || pendingWellbeingActivity != activityId || pendingWellbeingCharacter != characterId)
            {
                pendingWellbeingTransaction = Guid.NewGuid().ToString("N");
                pendingWellbeingActivity = activityId; pendingWellbeingCharacter = characterId;
            }
            int generation = wellbeingGeneration;
            yield return SendWellbeing("start", new WellbeingRequest { characterId = characterId, activityId = activityId,
                transactionId = pendingWellbeingTransaction }, response =>
            {
                if (generation != wellbeingGeneration) return;
                if (response.success) pendingWellbeingTransaction = null;
                if (characterId != DLWOnlineCharacterRosterService.ActiveCharacterId) return;
                if (response.success) { wellbeingError = null; ObserveWellbeing(response, characterId); }
                else { wellbeingError = WellbeingError(response.error); wellbeingErrorUntil = Time.unscaledTime + 5f; }
            });
            wellbeingRequestInFlight = false; wellbeingStartInFlight = false; wellbeingStart = null;
            RenderWellbeing();
        }

        private IEnumerator SendWellbeing(string action, WellbeingRequest payload, Action<WellbeingResponse> completed)
        {
            payload.token = ProfileService.GetCurrentSessionToken();
            payload.connectionId = DLWOnlineWorldRuntime.CurrentConnectionId;
            using var request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                "/imperial/residency/hive/services/" + action), "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, payload.token);
            request.timeout = 8;
            yield return request.SendWebRequest();
            WellbeingResponse response = null;
            try { response = JsonUtility.FromJson<WellbeingResponse>(request.downloadHandler.text); }
            catch (ArgumentException) { }
            if (BackendEndpoints.RequestFailed(request) || response == null)
                response = new WellbeingResponse { error = request.responseCode == 401 ? "invalid-session" :
                    request.responseCode == 404 || request.responseCode == 405 ? "hive-services-not-installed" :
                    string.IsNullOrEmpty(response?.error) ? "hive-services-unavailable" : response.error };
            completed?.Invoke(response ?? new WellbeingResponse { error = "hive-services-unavailable" });
        }

        private static string WellbeingDuration(int seconds)
        {
            seconds = Mathf.Max(0, seconds);
            return seconds < 60 ? seconds + " СЕК." : seconds % 60 == 0 ? seconds / 60 + " МИН." :
                seconds / 60 + " МИН. " + seconds % 60 + " СЕК.";
        }

        private string WellbeingError(string error)
        {
            switch (error)
            {
                case "invalid-session": return "СЕССИЯ ЗАВЕРШЕНА · ВОЙДИТЕ В АККАУНТ СНОВА";
                case "hive-services-not-installed": return "СЕРВИС БЫТА ЕЩЁ НЕ УСТАНОВЛЕН НА СЕРВЕРЕ";
                case "character-need-full": return "ПОТРЕБНОСТЬ УЖЕ ЗАПОЛНЕНА";
                case "water-stock-empty": return "НА СКЛАДЕ СЕКТОРА 3 НЕТ ВОДЫ";
                case "not-enough-sol": return "НЕДОСТАТОЧНО SOL";
                case "character-busy": return "ПЕРСОНАЖ ЗАНЯТ";
                case "character-busy-tavern": return "ПЕРСОНАЖ ЗАНЯТ В ТАВЕРНЕ";
                case "character-busy-hive": return "ДОЖДИТЕСЬ ЗАВЕРШЕНИЯ ЗАНЯТИЯ В СОТАХ";
                case "active-character-required": return "ВЫБЕРИТЕ АКТИВНОГО ПЕРСОНАЖА";
                case "resident-status-required": return "СНАЧАЛА ПОЛУЧИТЕ ЖИЛУЮ СОТУ";
                case "hive-docking-required":
                case "hive-too-far": return DockingErrorText();
                default: return "СЕРВИС ВРЕМЕННО НЕДОСТУПЕН · ПОВТОРИТЕ ПОПЫТКУ";
            }
        }

        private void BuildManagerPanel(RectTransform parent)
        {
            TextAsset asset = global::DownloadedResources.Load<TextAsset>("DynastyLegacy/hive_manager_dialogue");
            if (asset != null)
            {
                try { managerConversation = JsonUtility.FromJson<ManagerConversation>(asset.text); }
                catch (ArgumentException error) { Debug.LogWarning("[Hive] Invalid dialogue: " + error.Message); }
            }
            managerPanel = CreateRect(parent, "ManagerPanel").gameObject;
            Anchor((RectTransform)managerPanel.transform, new Vector2(.015f,.02f), new Vector2(.775f,.98f));
            Image profile = CreatePanel(managerPanel.transform, "ManagerProfile", Panel, Cyan);
            Anchor(profile.rectTransform, new Vector2(0f,.05f), new Vector2(.30f,.97f));
            RectTransform portraitArea = CreateRect(profile.transform, "PortraitArea");
            Anchor(portraitArea, new Vector2(.10f,.30f), new Vector2(.90f,.94f));
            RectTransform square = CreateRect(portraitArea, "ProfileAvatar");
            Stretch(square);
            var aspect = square.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 1f;
            RectTransform picture = CreateRect(square, "PictureWindow");
            Anchor(picture, new Vector2(.15f,.15f), new Vector2(.85f,.85f));
            picture.gameObject.AddComponent<RectMask2D>();
            Sprite[] sprites = {
                ProfileAvatarBuilderCatalog.GetBackgroundSprite(managerConversation?.background ?? "horizon"),
                ProfileAvatarBuilderCatalog.GetPortraitSprite(managerConversation?.portrait ?? "female_12")
            };
            for (int i = 0; i < sprites.Length; i++)
            {
                Image layer = CreateAvatarLayer(picture, "ProfileLayer_" + i, i != 0);
                layer.sprite = sprites[i];
                layer.enabled = sprites[i] != null;
            }
            DLWDialoguePortraitFrame.Decorate(square);
            TMP_Text name = CreateText(profile.transform, "ManagerName", managerConversation?.name ?? "Нэра Таль",
                36f, FontStyles.Bold, TextAlignmentOptions.Center, Gold);
            Anchor(name.rectTransform, new Vector2(.04f,.18f), new Vector2(.96f,.29f));
            TMP_Text role = CreateText(profile.transform, "ManagerRole", managerConversation?.role ?? "Управляющая Сотами",
                32f, FontStyles.Normal, TextAlignmentOptions.Center, Ivory);
            Anchor(role.rectTransform, new Vector2(.04f,.035f), new Vector2(.96f,.17f));
            Image dialogue = CreatePanel(managerPanel.transform, "ManagerConversation", Panel, Cyan);
            Anchor(dialogue.rectTransform, new Vector2(.32f,.05f), new Vector2(1f,.97f));
            RectTransform viewport = CreateRect(dialogue.transform, "DialogueViewport");
            Anchor(viewport, new Vector2(.04f,.48f), new Vector2(.96f,.96f));
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            managerDialogueText = CreateText(viewport, "DialogueText", "", 36f,
                FontStyles.Normal, TextAlignmentOptions.TopLeft, Ivory);
            RectTransform body = managerDialogueText.rectTransform;
            body.anchorMin = new Vector2(0f,1f); body.anchorMax = Vector2.one;
            body.pivot = new Vector2(.5f,1f); body.anchoredPosition = Vector2.zero; body.sizeDelta = Vector2.zero;
            managerDialogueText.enableAutoSizing = false;
            managerDialogueText.overflowMode = TextOverflowModes.Overflow;
            body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            managerDialogueScroll = viewport.gameObject.AddComponent<ScrollRect>();
            managerDialogueScroll.viewport = viewport; managerDialogueScroll.content = body;
            managerDialogueScroll.horizontal = false;
            managerDialogueScroll.movementType = ScrollRect.MovementType.Clamped;
            for (int i = 0; i < managerChoices.Length; i++)
            {
                Button choice = CreateButton(dialogue.transform, "ManagerChoice_" + i, "", () => { }, Cyan, 32f);
                Anchor(choice.image.rectTransform, new Vector2(.04f,.35f - i * .105f), new Vector2(.96f,.44f - i * .105f));
                choice.GetComponentInChildren<TMP_Text>().enableAutoSizing = false;
                managerChoices[i] = choice;
            }
            DLWObjectActionRuntime.BindQuestTab(managerChoices[3], () => false,
                () => ManagerQuestAvailable, nudge: true);
            managerPanel.SetActive(false);
        }

        private void ShowManager()
        {
            storageSelected = false;
            wellbeingSelected = false;
            wellbeingPanel.SetActive(false);
            managerSelected = true;
            residentsPanel.SetActive(false);
            storagePanel.SetActive(false);
            managerPanel.SetActive(true);
            RefreshTabs();
            ShowManagerDialogue("greeting");
        }

        private void ShowManagerDialogue(string nodeId)
        {
            ManagerDialogueNode node = managerConversation?.nodes == null ? null :
                Array.Find(managerConversation.nodes, item => item != null && item.id == nodeId);
            managerDialogueText.text = node?.text ?? "Нэра сейчас проверяет жилые модули. Загляните позже.";
            Canvas.ForceUpdateCanvases();
            managerDialogueScroll.StopMovement();
            managerDialogueScroll.verticalNormalizedPosition = 1f;
            for (int i = 0; i < managerChoices.Length; i++)
            {
                ManagerDialogueChoice choice = node?.choices != null && i < node.choices.Length ? node.choices[i] : null;
                Button button = managerChoices[i];
                button.onClick.RemoveAllListeners();
                button.gameObject.SetActive(choice != null);
                if (choice == null) continue;
                button.GetComponentInChildren<TMP_Text>().text = choice.label;
                button.onClick.AddListener(() => ShowManagerDialogue(choice.target));
            }
            Button quests = managerChoices[3];
            bool showQuests = nodeId == "greeting" && ManagerQuestAvailable;
            quests.gameObject.SetActive(showQuests);
            if (showQuests)
            {
                quests.GetComponentInChildren<TMP_Text>().text = "Задания";
                quests.onClick.AddListener(ShowManagerQuests);
            }
        }

        private void ShowManagerQuests()
        {
            if (!ManagerQuestAvailable) { ShowManagerDialogue("greeting"); return; }
            SetManagerQuestText("Выберите задание, о котором хотите поговорить.");
            SetManagerQuestButton(0, "Пропавший ребёнок", () => ShowManagerQuestReply(0));
            SetManagerQuestButton(1, "Назад", () => ShowManagerDialogue("greeting"));
        }

        private void ShowManagerQuestReply(int index)
        {
            var quest = ManagerQuest;
            string reply = quest?.HiveQuestReply(index);
            if (reply == null) { ShowManagerDialogue("greeting"); return; }
            SetManagerQuestText(reply);
            bool last = quest.HiveQuestReply(index + 1) == null;
            SetManagerQuestButton(0, last ? "Проверю в Бюро статуса" : "Что было дальше?", () =>
            {
                if (!last) { ShowManagerQuestReply(index + 1); return; }
                if (entry?.Docked == true) quest.FinishHiveQuest();
                ShowManagerDialogue("greeting");
            });
        }

        private void SetManagerQuestText(string text)
        {
            managerDialogueText.text = text;
            Canvas.ForceUpdateCanvases();
            managerDialogueScroll.StopMovement();
            managerDialogueScroll.verticalNormalizedPosition = 1f;
            foreach (Button button in managerChoices) button.gameObject.SetActive(false);
        }

        private void SetManagerQuestButton(int index, string caption, UnityEngine.Events.UnityAction action)
        {
            Button button = managerChoices[index];
            button.GetComponentInChildren<TMP_Text>(true).text = caption;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
            button.gameObject.SetActive(true);
        }

        private static RectTransform CreateRect(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        // Reconstruct only the presentation of a server-confirmed hive berth. This
        // does not grant housing, storage or service permissions and never uses a local save.
        internal static bool TryRestoreFromServer(DLWPlayerCapsuleController player, Vector2 position)
        {
            if (player == null || player.gameObject.scene.name != "DLW_ResidentialDistrict" ||
                !DLWOnlineWorldRuntime.CanUseServerWorld || DLWOnlineWorldRuntime.IsObservingContract ||
                !DLWOnlineCharacterRosterService.TryGetActive(out var character) || character.isBusy ||
                character.sceneName != player.gameObject.scene.name) return false;
            var playerRect = player.transform as RectTransform;
            if (playerRect == null || playerRect.parent == null) return false;
            foreach (var runtime in FindObjectsByType<DLWResidentialHiveRuntime>())
            {
                if (runtime.hive == null || runtime.window == null ||
                    runtime.gameObject.scene != player.gameObject.scene) continue;
                Vector2 center = playerRect.parent.InverseTransformPoint(runtime.hive.position);
                // Docking ends exactly at the center; do not capture normal nearby ships.
                if ((position - center).sqrMagnitude > 32f * 32f) continue;
                runtime.ResolveReferences();
                runtime.entry = DLWStationEntryRuntime.Get(runtime.hive);
                if (runtime.entry.IsDockedFor(player)) return true;
                return runtime.entry.Begin(player, runtime.hive, runtime.world, runtime.mapButton,
                    runtime.RestoreInsideHive, runtime.DismissHive, true);
            }
            return false;
        }

        private void RestoreInsideHive()
        {
            window.SetActive(false);
            StopWellbeingRequests();
            entry.SetWindowMinimized(true);
            restoreWindow.gameObject.SetActive(true);
            SceneMusicController.SetHiveAmbience(this, true);
        }

        private void DismissHive()
        {
            CloseSelectedCell();
            if (restoreWindow != null) restoreWindow.gameObject.SetActive(false);
            if (window != null) window.SetActive(false);
            StopWellbeingRequests();
            SceneMusicController.SetHiveAmbience(this, false);
        }

        private void OpenWindow()
        {
            ResolveReferences();
            if (requestInFlight || capsule == null ||
                !DLWOnlineWorldRuntime.CanUseServerWorld ||
                string.IsNullOrWhiteSpace(DLWOnlineWorldRuntime.CurrentConnectionId)) return;
            RectTransform player = capsule.transform as RectTransform;
            if (player == null || (player.anchoredPosition - hive.anchoredPosition).sqrMagnitude >
                InteractionDistance * InteractionDistance) return;
            entry = DLWStationEntryRuntime.Get(hive);
            entry.Begin(capsule, hive, world, mapButton, OpenDockedWindow, DismissHive);
        }

        private void OpenDockedWindow()
        {
            restoreWindow.gameObject.SetActive(false);
            capsule.HoldPosition();
            capsule.enabled = false;
            if (zoom != null) zoom.enabled = false;
            if (transit != null) transit.enabled = false;
            if (mapButton != null) mapButton.interactable = false;
            window.SetActive(true);
            SceneMusicController.SetHiveAmbience(this, true);
            wellbeing = null;
            StartWellbeingPolling();
            if (managerSelected) ShowManagerDialogue("greeting");
            transferViewChosen = false;
            window.transform.SetAsLastSibling();
            prompt.SetActive(false);
            SetNotice("СИНХРОНИЗАЦИЯ ЖИЛОЙ СОТЫ...", Gold);
            StartCoroutine(LoadState());
            StartCoroutine(DLWOnlineCharacterRosterService.Refresh((success, error) => RefreshResidentAvatars()));
        }

        private void MinimizeWindow()
        {
            if (requestInFlight || wellbeingStartInFlight || entry == null || !entry.Docked) return;
            window.SetActive(false);
            StopWellbeingRequests();
            entry.SetWindowMinimized(true);
            restoreWindow.gameObject.SetActive(true);
            restoreWindow.transform.SetAsLastSibling();
        }

        private void RestoreWindow()
        {
            if (entry == null || !entry.Docked) { restoreWindow.gameObject.SetActive(false); return; }
            entry.SetWindowMinimized(false);
            restoreWindow.gameObject.SetActive(false);
            window.SetActive(true); window.transform.SetAsLastSibling();
            StartWellbeingPolling();
            if (!requestInFlight) StartCoroutine(LoadState());
        }

        private void CloseWindow()
        {
            if (requestInFlight || wellbeingStartInFlight) return;
            CloseSelectedCell();
            restoreWindow.gameObject.SetActive(false);
            window.SetActive(false);
            StopWellbeingRequests();
            SceneMusicController.SetHiveAmbience(this, false);
            if (entry == null || !entry.Exit()) RestoreControls();
        }

        private void RestoreControls()
        {
            if (entry != null) { entry.Cancel(); return; }
            if (capsule != null)
            {
                capsule.HoldPosition();
                capsule.enabled = true;
            }
            if (zoom != null) zoom.enabled = true;
            if (transit != null) transit.enabled = true;
            if (mapButton != null) mapButton.interactable = true;
        }

        private void ShowResidents()
        {
            storageSelected = false;
            wellbeingSelected = false;
            if (wellbeingPanel != null) wellbeingPanel.SetActive(false);
            managerSelected = false;
            if (managerPanel != null) managerPanel.SetActive(false);
            if (residentsPanel != null) residentsPanel.SetActive(true);
            if (storagePanel != null) storagePanel.SetActive(false);
            RefreshTabs();
        }

        private void ShowStorage()
        {
            storageSelected = true;
            wellbeingSelected = false;
            if (wellbeingPanel != null) wellbeingPanel.SetActive(false);
            managerSelected = false;
            if (managerPanel != null) managerPanel.SetActive(false);
            if (residentsPanel != null) residentsPanel.SetActive(false);
            if (storagePanel != null) storagePanel.SetActive(true);
            RefreshTabs();
        }

        private void ShowCharacterInventory()
        {
            shipCargoSelected = false;
            transferViewChosen = true;
            RefreshTransferView();
            BuildGrid(current != null ? current.storage : null);
        }

        private void ShowShipCargo()
        {
            if (current == null || current.shipCargo == null ||
                string.IsNullOrWhiteSpace(current.activeShipDefinitionId)) return;
            shipCargoSelected = true;
            transferViewChosen = true;
            RefreshTransferView();
            BuildGrid(current.storage);
        }

        private void RefreshTransferView()
        {
            bool shipAvailable = current != null && current.shipCargo != null &&
                !string.IsNullOrWhiteSpace(current.activeShipDefinitionId);
            if (!shipAvailable) shipCargoSelected = false;
            if (characterInventoryPanel != null) characterInventoryPanel.SetActive(!shipCargoSelected);
            if (shipCargoPanel != null) shipCargoPanel.SetActive(shipCargoSelected && shipAvailable);
            if (characterInventoryTab != null) characterInventoryTab.interactable = shipCargoSelected;
            if (shipCargoTab != null)
            {
                shipCargoTab.interactable = shipAvailable && !shipCargoSelected;
            }
            UpdateTransferIcon(characterInventoryTab, "profile", !shipCargoSelected, true);
            UpdateTransferIcon(shipCargoTab, "ship", shipCargoSelected, shipAvailable);
        }

        private static void UpdateTransferIcon(Button button, string key, bool selected, bool available)
        {
            if (button == null) return;
            Image icon = DLWPhoneHudStyle.Icon(button.image.rectTransform, key,
                !available ? new Color(.3f,.36f,.4f,.5f) : selected ? new Color(1f,.80f,.18f,1f) : new Color(.40f,.65f,.72f,.8f), 42f, 0f, "TransferIcon");
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = icon.rectTransform.pivot = new Vector2(.5f,.5f);
            icon.rectTransform.anchoredPosition = Vector2.zero;
            var glow = icon.GetComponent<Shadow>();
            if (glow == null) glow = icon.gameObject.AddComponent<Shadow>();
            glow.effectColor = new Color(1f,.65f,.08f,.5f);
            glow.effectDistance = new Vector2(1f,-1f);
            glow.enabled = available && selected;
        }

        private void RefreshTabs()
        {
            CloseSelectedCell();
            if (wellbeingTab != null) wellbeingTab.image.color = wellbeingSelected
                ? new Color(1f, .92f, .77f, 1f) : new Color(.84f, .9f, .94f, 1f);
            for (int i = 0; i < tabBackdrops.Length; i++)
                if (tabBackdrops[i] != null) tabBackdrops[i].SetActive(i == (storageSelected ? 1 : 0));
            if (managerTab != null) managerTab.image.color = managerSelected
                ? new Color(1f, .92f, .77f, 1f) : new Color(.84f, .9f, .94f, 1f);
            if (characterInventoryTab != null) characterInventoryTab.gameObject.SetActive(storageSelected);
            if (shipCargoTab != null) shipCargoTab.gameObject.SetActive(storageSelected);
            if (residentsTab != null) residentsTab.image.color = storageSelected || managerSelected || wellbeingSelected
                ? new Color(.84f, .9f, .94f, 1f) : new Color(1f, .92f, .77f, 1f);
            if (storageTab != null) storageTab.image.color = storageSelected
                ? new Color(1f, .92f, .77f, 1f) : new Color(.84f, .9f, .94f, 1f);
        }

        private IEnumerator LoadState()
        {
            requestInFlight = true;
            RefreshControls();
            string url = BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, StatePath) +
                "?connectionId=" + UnityWebRequest.EscapeURL(DLWOnlineWorldRuntime.CurrentConnectionId);
            const int maxAttempts = 5;
            string token = ProfileService.GetCurrentSessionToken();
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                using UnityWebRequest request = UnityWebRequest.Get(url);
                ProfileService.ApplySessionAuthorization(request, token);
                request.timeout = 8;
                yield return request.SendWebRequest();
                current = Parse(request);
                // The capsule may reach the interior before the next world heartbeat arrives.
                if (attempt == maxAttempts - 1 || entry?.Docked != true ||
                    token != ProfileService.GetCurrentSessionToken() || !IsDockingError(current?.error))
                    break;
                SetNotice("СЕРВЕР ПОДТВЕРЖДАЕТ СТЫКОВКУ...", Gold);
                yield return new WaitForSecondsRealtime(.75f);
            }
            requestInFlight = false;
            if (current != null && current.success)
            {
                if (!transferViewChosen)
                    shipCargoSelected = current.shipCargo != null &&
                        !string.IsNullOrWhiteSpace(current.activeShipDefinitionId);
                ApplyShipCargoSnapshot(current.shipCargo);
                SetNotice("ЛИЧНАЯ СОТА ДОСТУПНА", Green);
            }
            else SetNotice(ErrorText(current != null ? current.error : ""), Red);
            Render();
        }

        private void BuyCharacterSlot() => StartUpgrade("character_slot", "РЕГИСТРАЦИЯ ДОПОЛНИТЕЛЬНОГО ЖИЛОГО МЕСТА...");
        private void UpgradeStorage() => StartUpgrade("storage", "РАСШИРЕНИЕ ХРАНИЛИЩА СОТЫ...");

        private void StartUpgrade(string operation, string progress)
        {
            if (requestInFlight || current == null || !current.success) return;
            HiveRequest payload = new HiveRequest
            {
                token = ProfileService.GetCurrentSessionToken(),
                connectionId = DLWOnlineWorldRuntime.CurrentConnectionId,
                transactionId = Guid.NewGuid().ToString("N"),
                operation = operation
            };
            StartCoroutine(SendUpgrade(payload, progress));
        }

        private IEnumerator SendUpgrade(HiveRequest payload, string progress)
        {
            requestInFlight = true;
            SetNotice(progress, Gold);
            RefreshControls();
            using UnityWebRequest request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, UpgradePath), "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            ProfileService.ApplySessionAuthorization(request, ProfileService.GetCurrentSessionToken());
            yield return request.SendWebRequest();
            current = Parse(request);
            requestInFlight = false;
            if (current != null && current.success)
                SetNotice(payload.operation == "character_slot" ?
                    "ВТОРОЕ ЖИЛОЕ МЕСТО ОТКРЫТО" : "ХРАНИЛИЩЕ РАСШИРЕНО", Green);
            else SetNotice(ErrorText(current != null ? current.error : ""), Red);
            Render();
        }

        private void Render()
        {
            bool ok = current != null && current.success;
            unitText.text = ok ? "СЕКТОР 12 · МОДУЛЬ " + current.unitCode : "СЕКТОР 12 · ДОСТУП НЕ ПОДТВЕРЖДЁН";
            if (!ok)
            {
                residentSummary.text = "ЖИЛЫЕ МЕСТА: —";
                ownerCard.text = "ДЛЯ ДОСТУПА НУЖЕН\nСТАТУС РЕЗИДЕНТА";
                secondSlotCard.text = "СЛОТ 02\nНЕДОСТУПЕН";
                thirdSlotCard.text = "СЛОТ 03\nНЕДОСТУПЕН";
                RefreshResidentAvatars();
                storageSummary.text = "ЯЧЕЙКИ: — · ВЕС: —";
                if (characterInventorySummary != null)
                    characterInventorySummary.text = "ИНВЕНТАРЬ ПЕРСОНАЖА · —";
                if (shipCargoSummary != null) shipCargoSummary.text = "ТРЮМ КОРАБЛЯ · —";
                RefreshTransferView();
                ClearGrid();
                RefreshControls();
                return;
            }

            int occupiedPlaces = current.occupants == null ? 0 : Array.FindAll(current.occupants, value => value != null && value.occupied).Length;
            residentSummary.text = "ПРОЖИВАЮТ: " + occupiedPlaces + "/" + current.occupantSlots;
            if (current.citizenshipBonusSlots > 0) residentSummary.text += " · +1 ЗА ГРАЖДАНСТВО";
            OccupantDto owner = current.occupants != null && current.occupants.Length > 0 ? current.occupants[0] : null;
            ownerCard.text = "СЛОТ 01 · ЗАНЯТ\n\n" + (owner != null ? owner.displayName : "ИГРОК") +
                "\n<size=85%>ВЛАДЕЛЕЦ СОТЫ</size>";
            bool secondOpen = current.occupantSlots > 1;
            OccupantDto second = current.occupants != null && current.occupants.Length > 1
                ? current.occupants[1] : null;
            secondSlotCard.text = second != null && second.occupied
                ? "СЛОТ 02 · ЗАНЯТ\n\n" + second.displayName + "\n<size=85%>" + second.role + "</size>"
                : secondOpen
                    ? "СЛОТ 02 · СВОБОДЕН\n\n<size=85%>МЕСТО ДЛЯ НОВОГО ЧЛЕНА РОДА</size>"
                    : "СЛОТ 02 · ЗАБЛОКИРОВАН\n\n<size=85%>ДОПОЛНИТЕЛЬНОЕ ЖИЛОЕ МЕСТО</size>";

            OccupantDto third = current.occupants != null
                ? Array.Find(current.occupants, value => value != null && value.slotIndex == 2) : null;
            thirdSlotCard.text = third != null && third.occupied
                ? "СЛОТ 03 · ЗАНЯТ\n\n" + third.displayName + "\n<size=85%>" + third.role + "</size>"
                : current.occupantSlots > 2
                    ? "СЛОТ 03 · СВОБОДЕН\n\n<size=85%>МЕСТО ДЛЯ НОВОГО ЧЛЕНА РОДА</size>"
                    : current.citizenshipBonusSlots > 0
                        ? "СЛОТ 03 · ЗАБЛОКИРОВАН\n\n<size=85%>ОТКРОЙТЕ ДОПОЛНИТЕЛЬНОЕ МЕСТО</size>"
                        : "СЛОТ 03 · ЗАБЛОКИРОВАН\n\n<size=85%>ГРАЖДАНСТВО ДАЁТ +1 МЕСТО В СОТАХ</size>";

            RefreshResidentAvatars();
            StorageDto storage = current.storage;
            storageSummary.text = storage != null ? "ЯЧЕЙКИ: " + storage.usedSlots + "/" + storage.slotCount +
                "\nВЕС: " + storage.currentWeight.ToString("0.#") + "/" + storage.maximumWeight.ToString("0.#") :
                "ЯЧЕЙКИ: — · ВЕС: —";
            CharacterInventoryDto inventory = current.characterInventory;
            if (characterInventorySummary != null)
                characterInventorySummary.text = "ИНВЕНТАРЬ · " +
                    (string.IsNullOrWhiteSpace(current.activeCharacterName)
                        ? current.activeCharacterId : current.activeCharacterName) + " · " +
                    (inventory != null ? inventory.usedSlots + "/24" : "—");
            ShipCargoDto cargo = current.shipCargo;
            if (shipCargoSummary != null)
                shipCargoSummary.text = cargo != null
                    ? "ТРЮМ · " + cargo.slotCount + " МЕСТ · ВЕС " +
                      cargo.currentWeight + "/" + cargo.maximumWeight
                    : "ТРЮМ КОРАБЛЯ · НЕТ АКТИВНОГО КОРАБЛЯ";
            RefreshTransferView();
            BuildGrid(storage);
            RefreshControls();
        }

        private void BuildGrid(StorageDto storage)
        {
            ClearGrid();
            if (storageGrid == null || storage == null) return;
            int slotCount = Mathf.Clamp(storage.slotCount, 0, 32);
            int storageRows = Mathf.Max(1, Mathf.CeilToInt(slotCount / 6f));
            for (int i = 0; i < slotCount; i++)
            {
                int slotIndex = i;
                StorageItemDto item = storage.items != null
                    ? Array.Find(storage.items, value => value != null && value.slotIndex == slotIndex) : null;
                bool canMoveToShip = item != null &&
                    (item.category == "resource" || item.category == "cargo" || item.category == "trade");
                bool canMoveToCharacter = item != null &&
                    (item.category == "personal" || item.category == "equipment" ||
                     item.category == "artifact" || item.category == "quest");
                bool canMove = shipCargoSelected ? canMoveToShip : canMoveToCharacter;
                Button cell = CreateButton(storageGrid, "StorageSlot_" + i.ToString("00"),
                    item != null ? StorageItemLabel(item) + "\n×" + item.amount : string.Empty,
                    canMove ? () => StartTransfer(shipCargoSelected ? "storage_to_ship" :
                        "storage_to_character", item.instanceId) : () => { },
                    canMove ? Gold : new Color(Cyan.r, Cyan.g, Cyan.b, .35f), 10f);
                SetGridCell(cell.image.rectTransform, i, 6, storageRows);
                StyleItemCell(cell, item?.iconResourcePath, item != null, item != null ? item.amount : 0, item?.itemId);
                cell.interactable = canMove;
            }

            CharacterInventoryDto inventory = current != null ? current.characterInventory : null;
            for (int i = 0; i < 24; i++)
            {
                int slotIndex = i;
                CharacterInventoryItemDto item = inventory != null && inventory.items != null
                    ? Array.Find(inventory.items, value => value != null && value.slotIndex == slotIndex) : null;
                Button cell = CreateButton(characterGrid, "CharacterSlot_" + i.ToString("00"),
                    item != null ? item.title + (item.quantity > 1 ? "\n×" + item.quantity : string.Empty) : string.Empty,
                    item != null ? () => StartTransfer("character_to_storage", item.instanceId) : () => { },
                    item != null ? Gold : new Color(Cyan.r, Cyan.g, Cyan.b, .35f), 9f);
                SetGridCell(cell.image.rectTransform, i, 6, 4);
                StyleItemCell(cell, item?.iconResourcePath, item != null, item != null ? item.quantity : 0, item?.itemId);
                cell.interactable = item != null;
            }

            ShipCargoDto cargo = current != null ? current.shipCargo : null;
            int cargoSlots = cargo != null ? Mathf.Clamp(cargo.slotCount, 0, 8) : 0;
            int cargoRows = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(1, cargoSlots) / 4f));
            for (int i = 0; i < cargoSlots; i++)
            {
                int slotIndex = i;
                bool occupied = cargo.resourceIds != null && cargo.amounts != null &&
                    i < cargo.resourceIds.Length && i < cargo.amounts.Length && cargo.amounts[i] > 0;
                string resourceId = occupied ? cargo.resourceIds[i] : string.Empty;
                int amount = occupied ? cargo.amounts[i] : 0;
                Button cell = CreateButton(shipCargoGrid, "ShipCargoSlot_" + i.ToString("00"),
                    occupied ? DLWSalvageInventoryState.GetResourceDisplayName(resourceId) + "\n×" + amount : string.Empty,
                    occupied ? () => StartShipCargoTransfer(slotIndex) : () => { },
                    occupied ? Cyan : new Color(Cyan.r, Cyan.g, Cyan.b, .35f), 9f);
                SetGridCell(cell.image.rectTransform, i, 4, cargoRows);
                StyleSquareSurface(cell);
                cell.interactable = occupied;
            }
        }

        private static string StorageItemLabel(StorageItemDto item)
        {
            if (item == null) return string.Empty;
            return item.category == "resource" || item.category == "cargo" || item.category == "trade"
                ? DLWSalvageInventoryState.GetResourceDisplayName(item.itemId)
                : item.title;
        }

        private static void SetGridCell(RectTransform rect, int index, int columns, int rows)
        {
            const float gap = .008f;
            int column = index % columns;
            int row = index / columns;
            float x0 = gap + column * ((1f - gap * 2f) / columns);
            float x1 = gap + (column + 1) * ((1f - gap * 2f) / columns) - gap;
            float y1 = 1f - gap - row * ((1f - gap * 2f) / rows);
            float y0 = 1f - gap - (row + 1) * ((1f - gap * 2f) / rows) + gap;
            Anchor(rect, new Vector2(x0, y0), new Vector2(x1, y1));
        }

        private static void StyleItemCell(Button cell, string path, bool occupied, int quantity, string itemId = null)
        {
            StyleSquareSurface(cell);
            var label = cell.GetComponentInChildren<TMP_Text>();
            label.text = quantity > 1 ? "×" + quantity : "";
            label.fontSize = 16f;
            label.alignment = TextAlignmentOptions.BottomRight;
            if (!occupied) return;
            var sprite = DLWPersonalItemPresentation.ResolveSprite(itemId, path);
            Image icon = DLWPhoneHudStyle.Icon(cell.image.rectTransform, DLWPersonalItemPresentation.IconKey(itemId), Ivory, 32f, 0f, "ItemIcon");
            if (sprite != null) icon.sprite = sprite;
            Anchor(icon.rectTransform, new Vector2(.12f,.12f), new Vector2(.88f,.88f));
            label.transform.SetAsLastSibling();
        }

        private static void StyleSquareSurface(Button cell)
        {
            // Match the character inventory; FitSquareGrid owns the square geometry.
            DLWPhoneHudStyle.ApplyGlass(cell.image);
            cell.image.color = Color.white;
            cell.transition = Selectable.Transition.ColorTint;
            var colors = cell.colors;
            colors.normalColor = Color.white;
            colors.disabledColor = new Color(.82f,.88f,.92f,1f);
            colors.highlightedColor = new Color(.8f,.94f,1f,1f);
            colors.pressedColor = new Color(.55f,.78f,.9f,1f);
            cell.colors = colors;
        }

        private void LateUpdate()
        {
            if (window != null && window.activeInHierarchy && residentsPanel.activeSelf)
                FitHoneycombToLeftEdge();
            if (window == null || !window.activeInHierarchy || !storageSelected) return;
            FitSquareGrid(storageGrid, 6);
            FitSquareGrid(characterGrid, 6);
            FitSquareGrid(shipCargoGrid, 4);
        }

        private void FitHoneycombToLeftEdge()
        {
            if (honeycombBounds == null || honeycombLayout == null) return;
            Vector2 available = honeycombBounds.rect.size;
            if (available.x <= 0f || available.y <= 0f || available == honeycombAvailableSize) return;
            honeycombAvailableSize = available;
            float aspect = 4f * Mathf.Sqrt(3f) / 5f;
            float windowHeight = ((RectTransform)honeycombBounds.parent).rect.height;
            // Reserve the matching left margin when fitting the wider group before the sidebar.
            float rightLimit = available.x + honeycombBounds.offsetMin.x;
            float widthLimitedHeight = (rightLimit - windowHeight * .5f) /
                (aspect * (1f - .025f / 4f) - .5f + .025f / 5f);
            float height = Mathf.Max(1f, Mathf.Min(available.y, widthLimitedHeight));
            float width = height * aspect;
            honeycombLayout.sizeDelta = new Vector2(width, height);
            // Match the visible left margin to the top/bottom margin, including the cell inset.
            float verticalMargin = (windowHeight - height) * .5f + height * .025f / 5f;
            float leftOffset = verticalMargin - honeycombBounds.offsetMin.x - width * .025f / 8f;
            honeycombLayout.anchoredPosition = new Vector2(leftOffset, 0f);
        }

        private static void FitSquareGrid(RectTransform grid, int columns)
        {
            if (grid == null || !grid.gameObject.activeInHierarchy) return;
            int rows = Mathf.Max(1, Mathf.CeilToInt(grid.childCount / (float)columns));
            const float gap = 6f;
            float size = Mathf.Max(1f, Mathf.Min((grid.rect.width-gap*(columns-1))/columns,
                (grid.rect.height-gap*(rows-1))/rows));
            float left = (grid.rect.width - (size*columns+gap*(columns-1))) *.5f;
            for (int i = 0; i < grid.childCount; i++)
            {
                var rect = grid.GetChild(i) as RectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f,1f);
                rect.sizeDelta = new Vector2(size,size);
                rect.anchoredPosition = new Vector2(left+(i%columns)*(size+gap), -(i/columns)*(size+gap));
            }
        }

        private void StartTransfer(string direction, string instanceId)
        {
            if (requestInFlight || current == null || !current.success ||
                current.characterInventory == null || string.IsNullOrWhiteSpace(instanceId)) return;
            HiveTransferRequest payload = new HiveTransferRequest
            {
                connectionId = DLWOnlineWorldRuntime.CurrentConnectionId,
                transactionId = Guid.NewGuid().ToString("N"),
                characterId = current.activeCharacterId,
                instanceId = instanceId,
                direction = direction,
                expectedHiveRevision = current.revision,
                expectedInventoryRevision = current.characterInventory.revision,
                expectedCargoRevision = current.shipCargo != null ? current.shipCargo.revision : 0,
                sourceSlotIndex = -1
            };
            StartCoroutine(SendTransfer(payload));
        }

        private void StartShipCargoTransfer(int sourceSlotIndex)
        {
            if (requestInFlight || current == null || !current.success || current.shipCargo == null ||
                sourceSlotIndex < 0 || sourceSlotIndex >= current.shipCargo.slotCount) return;
            HiveTransferRequest payload = new HiveTransferRequest
            {
                connectionId = DLWOnlineWorldRuntime.CurrentConnectionId,
                transactionId = Guid.NewGuid().ToString("N"),
                characterId = current.activeCharacterId,
                instanceId = string.Empty,
                direction = "ship_to_storage",
                expectedHiveRevision = current.revision,
                expectedInventoryRevision = current.characterInventory != null
                    ? current.characterInventory.revision : 1,
                expectedCargoRevision = current.shipCargo.revision,
                sourceSlotIndex = sourceSlotIndex
            };
            StartCoroutine(SendTransfer(payload));
        }

        private IEnumerator SendTransfer(HiveTransferRequest payload)
        {
            bool scannerTransfer = (payload.direction == "character_to_storage" || payload.direction == "storage_to_character") &&
                ((current?.characterInventory?.items != null && Array.Exists(current.characterInventory.items,
                    item => item != null && item.instanceId == payload.instanceId && DLWPersonalItemPresentation.IsGeoscanner(item.itemId))) ||
                 (current?.storage?.items != null && Array.Exists(current.storage.items,
                    item => item != null && item.instanceId == payload.instanceId && DLWPersonalItemPresentation.IsGeoscanner(item.itemId))));
            string requestSession = ProfileService.GetCurrentSessionToken();
            using var scannerLease = scannerTransfer ? DLWGeologyService.BeginScannerInventoryTransfer() : null;
            scannerInventoryLease = scannerLease;
            requestInFlight = true;
            SetNotice(payload.direction == "storage_to_character"
                ? "ПЕРЕДАЧА ПРЕДМЕТА ПЕРСОНАЖУ..."
                : payload.direction == "storage_to_ship"
                    ? "ЗАГРУЗКА ПРЕДМЕТА В ТРЮМ..."
                    : payload.direction == "ship_to_storage"
                        ? "РАЗГРУЗКА ТРЮМА В СОТУ..."
                        : "ПЕРЕДАЧА ПРЕДМЕТА В ХРАНИЛИЩЕ...", Gold);
            RefreshControls();
            using UnityWebRequest request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, TransferPath), "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            ProfileService.ApplySessionAuthorization(request, requestSession);
            yield return request.SendWebRequest();
            HiveResponse response = Parse(request);
            scannerLease?.Dispose(); // Release before the fresh state read; using also covers cancellation/exception.
            if (ReferenceEquals(scannerInventoryLease, scannerLease)) scannerInventoryLease = null;
            requestInFlight = false;
            if (requestSession != ProfileService.GetCurrentSessionToken() ||
                payload.characterId != DLWOnlineCharacterRosterService.ActiveCharacterId) yield break;
            if (scannerTransfer)
            {
                // Revalidate after both success and ambiguous network failure; never restore ownership optimistically.
                DLWGeologyService.InvalidateScannerInventory();
                StartCoroutine(DLWGeologyService.Send("state", _ => { }));
                DLWCharacterCharacteristicsRuntime.RefreshInventoryIfOpen();
            }
            if (response != null && response.success)
            {
                current = response;
                ApplyShipCargoSnapshot(response.shipCargo);
                SetNotice(payload.direction == "storage_to_character"
                    ? "ПРЕДМЕТ ПЕРЕДАН ПЕРСОНАЖУ"
                    : payload.direction == "storage_to_ship"
                        ? "ГРУЗ ПОМЕЩЁН В ТРЮМ"
                        : payload.direction == "ship_to_storage"
                            ? "ГРУЗ ВЫГРУЖЕН НА СКЛАД СОТЫ"
                            : "ПРЕДМЕТ ПОМЕЩЁН В ХРАНИЛИЩЕ", Green);
                Render();
                yield break;
            }
            SetNotice(ErrorText(response != null ? response.error : ""), Red);
            if (response != null && (response.error == "hive-revision-conflict" ||
                response.error == "inventory-revision-conflict" ||
                response.error == "cargo-revision-conflict"))
                yield return LoadState();
            else RefreshControls();
        }

        private void ClearGrid()
        {
            ClearChildren(storageGrid);
            ClearChildren(characterGrid);
            ClearChildren(shipCargoGrid);
        }

        private static void ApplyShipCargoSnapshot(ShipCargoDto cargo)
        {
            if (cargo == null) return;
            DLWOnlineCapsuleCargoRuntime.Apply(new DLWOnlineCapsuleCargoSnapshot
            {
                resourceIds = cargo.resourceIds,
                amounts = cargo.amounts,
                gridX = cargo.gridX,
                gridY = cargo.gridY,
                gridRotated = cargo.gridRotated,
                revision = cargo.revision,
                storageSlotCount = Math.Max(8, cargo.slotCount),
                slotCount = cargo.slotCount,
                currentWeight = cargo.currentWeight,
                maximumWeight = cargo.maximumWeight
            });
        }

        private static void ClearChildren(RectTransform root)
        {
            if (root == null) return;
            for (int i = root.childCount - 1; i >= 0; i--)
                Destroy(root.GetChild(i).gameObject);
        }

        private void RefreshControls()
        {
            bool ok = current != null && current.success;
            if (characterSlotButton != null)
            {
                characterSlotButton.gameObject.SetActive(!ok || current.canBuyCharacterSlot);
                characterSlotButton.interactable = !requestInFlight && ok && current.canBuyCharacterSlot;
                TMP_Text label = characterSlotButton.GetComponentInChildren<TMP_Text>();
                if (label != null) label.text = ok && !current.canBuyCharacterSlot ? "МЕСТА ОТКРЫТЫ" : "ОТКРЫТЬ МЕСТО · 0 SOL";
            }
            if (storageUpgradeButton != null)
            {
                bool canUpgrade = ok && current.storage != null && current.storage.canUpgrade;
                storageUpgradeButton.interactable = !requestInFlight && canUpgrade;
                TMP_Text label = storageUpgradeButton.GetComponentInChildren<TMP_Text>();
                if (label != null) label.text = ok && !canUpgrade ? "ПРЕДЕЛ ДОСТИГНУТ" : "РАСШИРИТЬ · 0 SOL";
            }
        }

        private static HiveResponse Parse(UnityWebRequest request)
        {
            string json = request.downloadHandler != null ? request.downloadHandler.text : "";
            if (!string.IsNullOrWhiteSpace(json))
            {
                try { return JsonUtility.FromJson<HiveResponse>(json); }
                catch (Exception exception) { Debug.LogWarning("[DynastyLegacy] Hive response parse failed: " + exception.Message); }
            }
            return new HiveResponse { success = false, error = request.error ?? "imperial-hive-unavailable" };
        }

        private static bool IsDockingError(string error) =>
            error == "hive-docking-required" || error == "hive-too-far";

        private string DockingErrorText() => entry?.Docked == true
            ? "СЕРВЕР ПОКА НЕ ПОДТВЕРДИЛ СТЫКОВКУ"
            : "ДЛЯ ДОСТУПА ВОЙДИТЕ В СОТЫ";

        private string ErrorText(string error)
        {
            switch (error)
            {
                case "resident-status-required": return "ДЛЯ ЖИЛОЙ СОТЫ НУЖЕН СТАТУС РЕЗИДЕНТА ИМПЕРИИ";
                case "hive-docking-required":
                case "hive-too-far": return DockingErrorText();
                case "character-slot-limit-reached": return "ДОСТУПНЫЕ ЖИЛЫЕ МЕСТА УЖЕ ОТКРЫТЫ";
                case "storage-upgrade-limit-reached": return "ДОСТИГНУТ ТЕКУЩИЙ ПРЕДЕЛ ХРАНИЛИЩА";
                case "active-character-required": return "ХРАНИЛИЩЕ РАБОТАЕТ С ТЕКУЩИМ АКТИВНЫМ ПЕРСОНАЖЕМ";
                case "character-inventory-full": return "ЛИЧНЫЙ ИНВЕНТАРЬ ПЕРСОНАЖА ЗАПОЛНЕН";
                case "hive-storage-full": return "В ХРАНИЛИЩЕ СОТЫ НЕТ СВОБОДНЫХ ЯЧЕЕК";
                case "hive-storage-overweight": return "ПРЕВЫШЕН ДОПУСТИМЫЙ ВЕС ХРАНИЛИЩА";
                case "item-equipped": return "СНАЧАЛА СНИМИТЕ ПРЕДМЕТ С ПЕРСОНАЖА";
                case "cargo-item-not-personal": return "ТОРГОВЫЙ ГРУЗ НЕЛЬЗЯ ПОМЕСТИТЬ В ЛИЧНЫЙ ИНВЕНТАРЬ";
                case "active-ship-required": return "ДЛЯ РАБОТЫ С ТРЮМОМ НУЖЕН АКТИВНЫЙ КОРАБЛЬ";
                case "ship-cargo-full": return "В ТРЮМЕ КОРАБЛЯ НЕТ СВОБОДНОЙ ВМЕСТИМОСТИ";
                case "ship-cargo-item-not-found": return "ГРУЗ В ТРЮМЕ УЖЕ БЫЛ ПЕРЕМЕЩЁН";
                case "personal-item-not-ship-cargo": return "ЛИЧНУЮ ВЕЩЬ НЕЛЬЗЯ ПОМЕСТИТЬ В ГРУЗОВОЙ ТРЮМ";
                case "storage-item-not-found":
                case "character-item-not-found": return "ПРЕДМЕТ УЖЕ БЫЛ ПЕРЕМЕЩЁН · ОБНОВИТЕ СОСТОЯНИЕ";
                case "hive-revision-conflict":
                case "inventory-revision-conflict": return "СОСТОЯНИЕ ИЗМЕНИЛОСЬ · ОБНОВЛЯЕМ ДАННЫЕ";
                case "cargo-revision-conflict": return "СОСТОЯНИЕ ТРЮМА ИЗМЕНИЛОСЬ · ОБНОВЛЯЕМ ДАННЫЕ";
                default: return "СЕРВИС ЖИЛОЙ СОТЫ ВРЕМЕННО НЕДОСТУПЕН";
            }
        }

        private void SetNotice(string value, Color color)
        {
            if (notice == null) return;
            notice.gameObject.SetActive(color == Red);
            notice.text = value;
            notice.color = color;
        }

        private static Image CreatePanel(Transform parent, string name, Color color, Color border)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
            root.transform.SetParent(parent, false);
            Image image = root.GetComponent<Image>();
            image.color = color;
            Outline outline = root.GetComponent<Outline>();
            outline.effectColor = border;
            outline.effectDistance = new Vector2(1.3f, -1.3f);
            if (name == "ResidentialHiveWindow" || name == "OwnerSlot" || name == "SecondSlot" || name == "ThirdSlot" || name == "Expansion")
                DLWPhoneHudStyle.GlassPanel(image, 34f);
            else
            {
                image.color = new Color(.025f, .045f, .065f, 1f);
                DLWPhoneHudStyle.Round(image, 26f, new Color(.26f, .36f, .43f, .65f));
            }
            return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size,
            FontStyles style, TextAlignmentOptions alignment, Color color)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            root.transform.SetParent(parent, false);
            TextMeshProUGUI text = root.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = Mathf.Max(32f, size);
            text.fontStyle = style;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            text.color = color;
            MainLobbyButtonStyle.ApplyFont(text);
            return text;
        }

        private static Button CreateButton(Transform parent, string name, string label,
            UnityEngine.Events.UnityAction action, Color accent, float fontSize)
        {
            Image image = CreatePanel(parent, name, new Color(0.035f, 0.1f, 0.13f, 1f), accent);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            TMP_Text text = CreateText(image.rectTransform, "Label", label, fontSize, FontStyles.Bold,
                TextAlignmentOptions.Center, Ivory);
            Stretch(text.rectTransform, new Vector2(8f, 4f), new Vector2(-8f, -4f));
            DLWPhoneHudStyle.ApplyGlass(image);
            image.pixelsPerUnitMultiplier /= 2.7f;
            ColorBlock colors = button.colors;
            colors.disabledColor = new Color(.65f, .7f, .74f, 1f);
            button.colors = colors;
            return button;
        }

        private static void Anchor(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rect, Vector2? min = null, Vector2? max = null)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = min ?? Vector2.zero;
            rect.offsetMax = max ?? Vector2.zero;
        }
    }

    internal sealed class DLWHiveCellRaycastFilter : MonoBehaviour, ICanvasRaycastFilter
    {
        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            RectTransform root = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screenPoint, eventCamera, out Vector2 local))
                return false;
            Rect rect = root.rect;
            if (rect.width <= 0f || rect.height <= 0f) return false;
            float x = Mathf.Abs((local.x - rect.center.x) / rect.width);
            float y = Mathf.Abs((local.y - rect.center.y) / rect.height);
            return x <= .5f && y <= .5f - x * .5f;
        }
    }

    // Code-native silhouette keeps the cells regular at every supported landscape size.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class DLWHiveHexGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            if (rect.width <= 0f || rect.height <= 0f) return;
            const int segments = 48;
            // A dark glass face, recessed bevel, pale blue edge and transparent outer lip.
            float rim = Mathf.Clamp(3f / Mathf.Min(rect.width, rect.height), .008f, .04f);
            float[] scales = { 1f, 1f - rim * .45f, 1f - rim, 1f - rim * 2.2f, .80f };
            for (int ring = 0; ring < scales.Length; ring++)
            {
                for (int i = 0; i < segments; i++)
                {
                    float side = i / 8f;
                    int corner = Mathf.FloorToInt(side);
                    Vector2 point = Vector2.Lerp(Corner(corner), Corner(corner + 1), side - corner) * scales[ring];
                    float top = Mathf.Clamp01(point.y + .5f);
                    float shine = Mathf.Exp(-point.x * point.x * 65f - (point.y - .46f) * (point.y - .46f) * 95f);
                    Color tint;
                    if (ring == 0) tint = new Color(.30f, .62f, .82f, .12f);
                    else if (ring == 1) tint = Color.Lerp(new Color(.23f, .45f, .61f, .95f),
                        new Color(.78f, .94f, 1f, 1f), Mathf.Clamp01(top * .45f + shine));
                    else if (ring == 2) tint = new Color(.12f, .25f, .35f, .98f);
                    else
                    {
                        tint = Color.Lerp(new Color(.014f, .036f, .062f, .94f),
                            new Color(.095f, .16f, .22f, .96f), top * top);
                        tint = Color.Lerp(tint, new Color(.32f, .48f, .58f, .96f), shine * .4f);
                    }
                    vh.AddVert(rect.center + new Vector2(point.x * rect.width, point.y * rect.height), tint * color, Vector2.zero);
                }
            }
            for (int ring = 0; ring < scales.Length - 1; ring++)
            {
                for (int i = 0; i < segments; i++)
                {
                    int a = ring * segments + i, b = ring * segments + (i + 1) % segments;
                    vh.AddTriangle(a, b, b + segments);
                    vh.AddTriangle(a, b + segments, a + segments);
                }
            }
            int centerIndex = vh.currentVertCount;
            vh.AddVert(rect.center, new Color(.012f, .030f, .052f, .94f) * color, Vector2.zero);
            int last = (scales.Length - 1) * segments;
            for (int i = 0; i < segments; i++)
                vh.AddTriangle(centerIndex, last + i, last + (i + 1) % segments);
        }

        private static Vector2 Corner(int index)
        {
            float angle = (90f - index * 60f) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle) / Mathf.Sqrt(3f), Mathf.Sin(angle) * .5f);
        }
    }
}
