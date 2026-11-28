using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal enum DynastyFamilyRole
    {
        Father = 0,
        Mother = 1,
        Heir = 2
    }

    [Serializable]
    internal sealed class DynastyHeroState
    {
        public string name;
        public DynastyFamilyRole role;
        public int resolve;
        public int wisdom;
        public int influence;
        public int loyalty;
        public int inheritedLegacy;

        public int Power => resolve + wisdom + influence + loyalty + inheritedLegacy;

        public void EnsureValid(string fallbackName, DynastyFamilyRole fallbackRole)
        {
            name = string.IsNullOrWhiteSpace(name) ? fallbackName : name.Trim();
            role = Enum.IsDefined(typeof(DynastyFamilyRole), role) ? role : fallbackRole;
            resolve = Mathf.Clamp(resolve, 1, 99);
            wisdom = Mathf.Clamp(wisdom, 1, 99);
            influence = Mathf.Clamp(influence, 1, 99);
            loyalty = Mathf.Clamp(loyalty, 1, 99);
            inheritedLegacy = Mathf.Clamp(inheritedLegacy, 0, 99);
        }
    }

    [Serializable]
    internal sealed class DynastyChronicleRecord
    {
        public string eventKey;
        public string title;
        public string body;
        public string occurredAt;
    }

    [Serializable]
    internal sealed class DynastyLegacyState
    {
        public int version = 1;
        public string dynastyName;
        public int selectedHeroIndex;
        public int stone = 60;
        public int glory;
        public int reputation;
        public int wallIntegrity = 42;
        public int corrosionPressure = 68;
        public bool personalEventResolved;
        public int wallContributions;
        public List<DynastyHeroState> heroes = new List<DynastyHeroState>();
        public List<DynastyChronicleRecord> chronicles = new List<DynastyChronicleRecord>();
        public List<string> imperialStorageRewardOperationIds = new List<string>();
        public List<string> completedImperialOrderIds = new List<string>();

        public DynastyHeroState SelectedHero => heroes[Mathf.Clamp(selectedHeroIndex, 0, heroes.Count - 1)];
        public int DynastyPower
        {
            get
            {
                int total = 0;
                for (int i = 0; i < heroes.Count; i++)
                    total += heroes[i].Power;
                return total;
            }
        }

        public float DynastyBalance01
        {
            get
            {
                float dynastyForce = wallIntegrity + glory * 0.7f + reputation * 0.5f + DynastyPower * 0.08f;
                return Mathf.Clamp(dynastyForce / Mathf.Max(1f, dynastyForce + corrosionPressure), 0.08f, 0.92f);
            }
        }

        public void EnsureValid(string fallbackDynastyName, string profileName)
        {
            dynastyName = string.IsNullOrWhiteSpace(dynastyName) ? fallbackDynastyName : dynastyName.Trim();
            heroes ??= new List<DynastyHeroState>();
            chronicles ??= new List<DynastyChronicleRecord>();
            imperialStorageRewardOperationIds ??= new List<string>();
            completedImperialOrderIds ??= new List<string>();

            string leaderName = string.IsNullOrWhiteSpace(profileName) ? "Арден" : profileName.Trim();
            DynastyHeroState[] defaults =
            {
                NewHero(leaderName, DynastyFamilyRole.Father, 8, 6, 7, 8),
                NewHero("Лиора", DynastyFamilyRole.Mother, 6, 9, 8, 8),
                NewHero("Каэль", DynastyFamilyRole.Heir, 7, 7, 5, 9)
            };

            while (heroes.Count < 3)
                heroes.Add(defaults[heroes.Count]);
            if (heroes.Count > 3)
                heroes.RemoveRange(3, heroes.Count - 3);

            for (int i = 0; i < heroes.Count; i++)
                heroes[i].EnsureValid(defaults[i].name, defaults[i].role);

            EnsureUniqueRoles();
            selectedHeroIndex = Mathf.Clamp(selectedHeroIndex, 0, heroes.Count - 1);
            stone = Mathf.Clamp(stone, 0, 9999);
            glory = Mathf.Clamp(glory, 0, 999999);
            reputation = Mathf.Clamp(reputation, -9999, 999999);
            wallIntegrity = Mathf.Clamp(wallIntegrity, 0, 100);
            corrosionPressure = Mathf.Clamp(corrosionPressure, 0, 100);
            wallContributions = Mathf.Max(0, wallContributions);
            if (chronicles.Count == 0)
            {
                chronicles.Add(new DynastyChronicleRecord
                {
                    eventKey = "dynasty_founded",
                    title = "РОД ВСТУПИЛ В СТОЛИЦУ",
                    body = "Три героя заняли места у золотого Древа. Их решения отныне меняют память мира.",
                    occurredAt = DateTime.UtcNow.ToString("O")
                });
            }
        }

        private void EnsureUniqueRoles()
        {
            bool[] used = new bool[3];
            for (int i = 0; i < heroes.Count; i++)
            {
                int roleIndex = (int)heroes[i].role;
                if (roleIndex < 0 || roleIndex >= used.Length || used[roleIndex])
                {
                    for (int candidate = 0; candidate < used.Length; candidate++)
                    {
                        if (used[candidate])
                            continue;
                        heroes[i].role = (DynastyFamilyRole)candidate;
                        roleIndex = candidate;
                        break;
                    }
                }
                used[roleIndex] = true;
            }
        }

        private static DynastyHeroState NewHero(string heroName, DynastyFamilyRole role, int resolve, int wisdom, int influence, int loyalty)
        {
            return new DynastyHeroState
            {
                name = heroName,
                role = role,
                resolve = resolve,
                wisdom = wisdom,
                influence = influence,
                loyalty = loyalty
            };
        }
    }

    internal sealed class DynastyLegacySession
    {
        private const string StoragePrefix = "Symbiosis.DynastyLegacy.v1.";
        private readonly string storageKey;

        public DynastyLegacyState State { get; }
        public event Action Changed;

        private DynastyLegacySession(string key, DynastyLegacyState state)
        {
            storageKey = key;
            State = state;
        }

        public static DynastyLegacySession Load()
        {
            PlayerProfile profile = ProfileRuntimeBootstrap.TryGetProfile();
            string profileId = profile != null && !string.IsNullOrWhiteSpace(profile.Id) ? profile.Id.Trim() : "device";
            string profileName = profile != null ? profile.Name : string.Empty;
            string dynastyName = profile != null && !string.IsNullOrWhiteSpace(profile.DynastyName)
                ? profile.DynastyName.Trim()
                : (string.IsNullOrWhiteSpace(profileName) ? "Дом Первого Света" : "Дом " + profileName.Trim());
            string key = StoragePrefix + profileId;
            string json = PlayerPrefs.GetString(key, string.Empty);
            DynastyLegacyState state = string.IsNullOrWhiteSpace(json) ? null : JsonUtility.FromJson<DynastyLegacyState>(json);
            state ??= new DynastyLegacyState();
            state.EnsureValid(dynastyName, profileName);
            DynastyLegacySession session = new DynastyLegacySession(key, state);
            session.Save();
            return session;
        }

        public void SelectHero(int index)
        {
            int safeIndex = Mathf.Clamp(index, 0, State.heroes.Count - 1);
            if (State.selectedHeroIndex == safeIndex)
                return;
            State.selectedHeroIndex = safeIndex;
            SaveAndNotify();
        }

        public void AssignRole(DynastyFamilyRole role)
        {
            DynastyHeroState selected = State.SelectedHero;
            if (selected.role == role)
                return;

            for (int i = 0; i < State.heroes.Count; i++)
            {
                DynastyHeroState other = State.heroes[i];
                if (other != selected && other.role == role)
                {
                    other.role = selected.role;
                    break;
                }
            }
            selected.role = role;
            SaveAndNotify();
        }

        public bool ResolvePersonalEvent(bool chooseMercy, out DynastyChronicleRecord record)
        {
            record = null;
            if (State.personalEventResolved)
                return false;

            DynastyHeroState hero = State.SelectedHero;
            State.personalEventResolved = true;
            if (chooseMercy)
            {
                hero.wisdom += 2;
                hero.influence += 1;
                State.glory += 5;
                State.reputation += 4;
                record = CreateRecord(
                    "dynasty_personal_granaries",
                    "ЗЕРНОХРАНИЛИЩА ОТКРЫТЫ",
                    hero.name + " помог голодающему кварталу. Мудрость +2, влияние +1, слава +5, репутация +4.");
            }
            else
            {
                hero.resolve += 2;
                hero.loyalty += 1;
                State.glory += 6;
                State.reputation += 2;
                record = CreateRecord(
                    "dynasty_personal_patrols",
                    "ДОЗОРЫ УСИЛЕНЫ",
                    hero.name + " защитил запасы столицы. Решимость +2, верность +1, слава +6, репутация +2.");
            }

            PushRecord(record);
            SaveAndNotify();
            return true;
        }

        public bool ContributeStone(out DynastyChronicleRecord record)
        {
            record = null;
            if (State.stone < 10 || State.wallIntegrity >= 100)
                return false;

            DynastyHeroState hero = State.SelectedHero;
            State.stone -= 10;
            State.wallIntegrity = Mathf.Min(100, State.wallIntegrity + 12);
            State.corrosionPressure = Mathf.Max(0, State.corrosionPressure - 8);
            State.glory += 3;
            State.reputation += 4;
            State.wallContributions++;
            hero.influence = Mathf.Min(99, hero.influence + 1);
            record = CreateRecord(
                "dynasty_wall_stone_" + State.wallContributions,
                "КАМЕНЬ ПЕРЕДАН СОЛНЕЧНОЙ СТЕНЕ",
                State.dynastyName + " внесла 10 камня. Целостность Стены выросла до " + State.wallIntegrity + "%.");
            PushRecord(record);
            SaveAndNotify();
            return true;
        }

        public bool CompleteImperialStoneOrder(int stoneAmount, int gloryReward, int reputationReward,
            out DynastyChronicleRecord record)
        {
            const string orderId = "market.stone_fortifications.v1";
            record = null;
            if (stoneAmount <= 0 || gloryReward < 0 || reputationReward < 0 ||
                State.completedImperialOrderIds.Contains(orderId))
                return false;

            State.glory = (int)Math.Min(999999L, Math.Max(0L, (long)State.glory + gloryReward));
            State.reputation = (int)Math.Min(999999L, Math.Max(-9999L, (long)State.reputation + reputationReward));
            State.completedImperialOrderIds.Add(orderId);
            record = CreateRecord(
                "imperial_market_stone_order_" + DateTime.UtcNow.Ticks,
                "ПОСТАВКА КАМНЯ ДЛЯ УКРЕПЛЕНИЙ",
                State.dynastyName + " передала " + stoneAmount + " камня. Награда: +" +
                gloryReward + " славы, +" + reputationReward + " репутации.");
            PushRecord(record);
            SaveAndNotify();
            return true;
        }

        public bool HasCompletedImperialOrder(string orderId)
        {
            return !string.IsNullOrWhiteSpace(orderId) && State.completedImperialOrderIds.Contains(orderId);
        }

        public DynastyChronicleRecord RecordMarketTrade(string transactionId, bool isPurchase, string resourceName,
            int quantity, int totalPrice)
        {
            string safeTransactionId = string.IsNullOrWhiteSpace(transactionId)
                ? DateTime.UtcNow.Ticks.ToString()
                : transactionId.Trim();
            DynastyChronicleRecord record = CreateRecord(
                "market_trade_" + safeTransactionId,
                isPurchase ? "ПОКУПКА НА ТОРГОВОМ УЗЛЕ" : "ПРОДАЖА НА ТОРГОВОМ УЗЛЕ",
                (isPurchase ? "Куплено: " : "Продано: ") + resourceName + " × " + quantity +
                ". " + (isPurchase ? "Сумма: " : "Получено: ") + totalPrice + " Öz Altın.");
            PushRecord(record);
            SaveAndNotify();
            return record;
        }

        public void RestoreMarketTransactionSnapshot(int glory, int reputation,
            IReadOnlyList<DynastyChronicleRecord> chronicles, int legacyChronicleCount,
            string orderId, bool orderWasCompleted)
        {
            State.glory = Mathf.Clamp(glory, 0, 999999);
            State.reputation = Mathf.Clamp(reputation, -9999, 999999);
            if (!string.IsNullOrWhiteSpace(orderId))
            {
                if (orderWasCompleted)
                {
                    if (!State.completedImperialOrderIds.Contains(orderId))
                        State.completedImperialOrderIds.Add(orderId);
                }
                else
                {
                    State.completedImperialOrderIds.Remove(orderId);
                }
            }

            if (chronicles != null)
            {
                State.chronicles.Clear();
                for (int i = 0; i < chronicles.Count; i++)
                {
                    DynastyChronicleRecord record = chronicles[i];
                    if (record == null)
                        continue;
                    State.chronicles.Add(new DynastyChronicleRecord
                    {
                        eventKey = record.eventKey,
                        title = record.title,
                        body = record.body,
                        occurredAt = record.occurredAt
                    });
                }
            }
            else
            {
                int targetCount = Mathf.Clamp(legacyChronicleCount, 0, State.chronicles.Count);
                while (State.chronicles.Count > targetCount)
                    State.chronicles.RemoveAt(0);
            }
            SaveAndNotify();
        }

        public bool CompleteImperialStorageContribution(string operationId, int stoneAmount, int gloryReward,
            int reputationReward, out DynastyChronicleRecord record)
        {
            record = null;
            if (string.IsNullOrWhiteSpace(operationId) || stoneAmount <= 0 || gloryReward < 0 || reputationReward < 0)
                return false;
            for (int i = 0; i < State.imperialStorageRewardOperationIds.Count; i++)
            {
                if (string.Equals(State.imperialStorageRewardOperationIds[i], operationId, StringComparison.Ordinal))
                    return false;
            }

            State.glory = Mathf.Clamp(State.glory + gloryReward, 0, 999999);
            State.reputation = Mathf.Clamp(State.reputation + reputationReward, -9999, 999999);
            State.imperialStorageRewardOperationIds.Add(operationId);
            record = CreateRecord(
                "imperial_storage_wall_reserve_" + operationId,
                "РЕЗЕРВ ДЛЯ ИМПЕРСКОЙ СТЕНЫ ПОПОЛНЕН",
                State.dynastyName + " передала " + stoneAmount + " камня в защищённый резерв Хранилища №3. Награда: +" +
                gloryReward + " славы, +" + reputationReward + " репутации.");
            PushRecord(record);
            SaveAndNotify();
            return true;
        }

        public bool CompleteMilitarySupplyOrder(int gloryReward, int reputationReward,
            out DynastyChronicleRecord record)
        {
            record = null;
            if (gloryReward < 0 || reputationReward < 0)
                return false;

            State.glory = Mathf.Clamp(State.glory + gloryReward, 0, 999999);
            State.reputation = Mathf.Clamp(State.reputation + reputationReward, -9999, 999999);
            record = CreateRecord(
                "military_patrol_supply_" + DateTime.UtcNow.Ticks,
                "ПАТРУЛЬНОЕ ЗВЕНО СНАБЖЕНО",
                State.dynastyName + " передала ремонтный комплект Военному комплексу. Награда: +" +
                gloryReward + " славы, +" + reputationReward + " военной репутации.");
            PushRecord(record);
            SaveAndNotify();
            return true;
        }

        private static DynastyChronicleRecord CreateRecord(string eventKey, string title, string body)
        {
            return new DynastyChronicleRecord
            {
                eventKey = eventKey,
                title = title,
                body = body,
                occurredAt = DateTime.UtcNow.ToString("O")
            };
        }

        private void PushRecord(DynastyChronicleRecord record)
        {
            State.chronicles.Insert(0, record);
            if (State.chronicles.Count > 32)
                State.chronicles.RemoveRange(32, State.chronicles.Count - 32);
        }

        private void SaveAndNotify()
        {
            Save();
            Changed?.Invoke();
        }

        private void Save()
        {
            PlayerPrefs.SetString(storageKey, JsonUtility.ToJson(State));
            PlayerPrefs.Save();
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWCapitalCenterController : MonoBehaviour
    {
        private const string GateSceneName = "DLW_Gate";
        private const string LogoResourcePath = "DynastyLegacy/dynasty_legacy_world_logo_v9";
        private static readonly Color Gold = new Color(0.96f, 0.68f, 0.18f, 1f);
        private static readonly Color WarmGold = new Color(1f, 0.82f, 0.45f, 1f);
        private static readonly Color Ice = new Color(0.27f, 0.88f, 1f, 1f);
        private static readonly Color CorrosionRed = new Color(0.9f, 0.16f, 0.2f, 1f);
        private static readonly Color PanelDark = new Color(0.025f, 0.035f, 0.055f, 0.97f);

        private DynastyLegacySession session;
        private CosmicPresenceService chronicleService;
        private RectTransform safeAreaRoot;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;
        private readonly List<Button> heroButtons = new List<Button>(3);
        private readonly List<TMP_Text> heroLabels = new List<TMP_Text>(3);
        private readonly List<Button> roleButtons = new List<Button>(3);
        private TMP_Text dynastyTitle;
        private TMP_Text resourceText;
        private TMP_Text balanceLabel;
        private Image dynastyBalanceFill;
        private Image corrosionBalanceFill;
        private TMP_Text selectedName;
        private TMP_Text selectedRole;
        private TMP_Text statsText;
        private TMP_Text personalEventStatus;
        private Button mercyButton;
        private Button patrolButton;
        private TMP_Text wallStatus;
        private TMP_Text wallDetail;
        private Image wallFill;
        private Image corrosionFill;
        private Button contributeButton;
        private TMP_Text contributeLabel;
        private TMP_Text chroniclePreview;
        private GameObject chronicleOverlay;
        private TMP_Text chronicleFullText;
        private GameObject districtOverlay;

        private void Awake()
        {
            ProfileRuntimeBootstrap.EnsureServices();
            session = DynastyLegacySession.Load();
            session.Changed += Refresh;
            CurrencyService.CurrencyChanged += Refresh;
            chronicleService = CosmicPresenceService.Ensure();
            chronicleService.RecordArrival(CosmicPresenceService.DynastyLegacyWorld);
            BuildInterface();
            ApplySafeArea(true);
            Refresh();
        }

        private void Update()
        {
            if (lastSafeArea != Screen.safeArea || lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height)
                ApplySafeArea(false);
        }

        private void OnDestroy()
        {
            if (session != null)
                session.Changed -= Refresh;
            CurrencyService.CurrencyChanged -= Refresh;
        }

        private void BuildInterface()
        {
            GameObject canvasObject = new GameObject("DynastyLegacyWorldCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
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
            Image background = CreateImage(canvasRect, "ObsidianCapital", new Color(0.004f, 0.008f, 0.016f, 1f));
            Stretch(background.rectTransform);
            background.raycastTarget = false;

            Image dynastyGlow = CreateImage(canvasRect, "DynastyGlow", new Color(0.35f, 0.17f, 0.015f, 0.34f));
            SetAnchors(dynastyGlow.rectTransform, Vector2.zero, new Vector2(0.58f, 1f), Vector2.zero, Vector2.zero);
            dynastyGlow.raycastTarget = false;
            Image corrosionGlow = CreateImage(canvasRect, "CorrosionGlow", new Color(0.015f, 0.12f, 0.15f, 0.32f));
            SetAnchors(corrosionGlow.rectTransform, new Vector2(0.48f, 0f), Vector2.one, Vector2.zero, Vector2.zero);
            corrosionGlow.raycastTarget = false;

            safeAreaRoot = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            safeAreaRoot.SetParent(canvasRect, false);
            Stretch(safeAreaRoot);

            BuildHeader();
            BuildBalance();
            BuildDynastyTree();
            BuildProfilePanel();
            BuildImperialEvent();
            BuildChronicleStrip();
            BuildChronicleOverlay();
            BuildDistrictOverlay();
        }

        private void BuildHeader()
        {
            Image header = CreatePanel(safeAreaRoot, "CapitalHeader", new Color(0.018f, 0.026f, 0.044f, 0.98f), Gold);
            SetAnchors(header.rectTransform, new Vector2(0.018f, 0.902f), new Vector2(0.982f, 0.985f), Vector2.zero, Vector2.zero);

            Button back = CreateButton(header.rectTransform, "ReturnToGate", "‹  К ВРАТАМ", new Color(0.055f, 0.12f, 0.17f, 1f), Ice, ReturnToGate, 18f);
            SetAnchors(back.image.rectTransform, new Vector2(0.012f, 0.16f), new Vector2(0.19f, 0.84f), Vector2.zero, Vector2.zero);

            Button districts = CreateButton(header.rectTransform, "OpenDistricts", "РАЙОНЫ", new Color(0.09f, 0.065f, 0.025f, 1f), Gold, () => districtOverlay.SetActive(true), 16f);
            SetAnchors(districts.image.rectTransform, new Vector2(0.205f, 0.16f), new Vector2(0.335f, 0.84f), Vector2.zero, Vector2.zero);

            Image logo = CreateImage(header.rectTransform, "DynastyLegacyLogo", Color.white);
            logo.sprite = LoadLargestSprite(LogoResourcePath);
            logo.preserveAspect = true;
            logo.raycastTarget = false;
            SetAnchors(logo.rectTransform, new Vector2(0.37f, 0.05f), new Vector2(0.63f, 0.95f), Vector2.zero, Vector2.zero);

            resourceText = CreateText(header.rectTransform, "Resources", string.Empty, 18f, FontStyles.Bold, TextAlignmentOptions.Right);
            SetAnchors(resourceText.rectTransform, new Vector2(0.69f, 0.08f), new Vector2(0.978f, 0.92f), Vector2.zero, Vector2.zero);
            resourceText.color = WarmGold;
        }

        private void BuildBalance()
        {
            Image panel = CreatePanel(safeAreaRoot, "LivingConflict", new Color(0.02f, 0.03f, 0.047f, 0.98f), new Color(0.35f, 0.46f, 0.58f, 0.8f));
            SetAnchors(panel.rectTransform, new Vector2(0.018f, 0.805f), new Vector2(0.982f, 0.892f), Vector2.zero, Vector2.zero);

            balanceLabel = CreateText(panel.rectTransform, "BalanceLabel", string.Empty, 18f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(balanceLabel.rectTransform, new Vector2(0.02f, 0.55f), new Vector2(0.98f, 0.96f), Vector2.zero, Vector2.zero);

            RectTransform bar = CreateImage(panel.rectTransform, "BalanceTrack", new Color(0.008f, 0.012f, 0.02f, 1f)).rectTransform;
            SetAnchors(bar, new Vector2(0.025f, 0.17f), new Vector2(0.975f, 0.48f), Vector2.zero, Vector2.zero);
            dynastyBalanceFill = CreateImage(bar, "DynastyBalance", Gold);
            dynastyBalanceFill.raycastTarget = false;
            corrosionBalanceFill = CreateImage(bar, "CorrosionBalance", new Color(0.06f, 0.57f, 0.68f, 1f));
            corrosionBalanceFill.raycastTarget = false;
        }

        private void BuildDynastyTree()
        {
            Image panel = CreatePanel(safeAreaRoot, "DynastyTree", new Color(0.08f, 0.052f, 0.018f, 0.95f), Gold);
            SetAnchors(panel.rectTransform, new Vector2(0.018f, 0.132f), new Vector2(0.286f, 0.79f), Vector2.zero, Vector2.zero);

            TMP_Text title = CreateText(panel.rectTransform, "Title", "ЗОЛОТОЕ ДРЕВО", 27f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(title.rectTransform, new Vector2(0.04f, 0.89f), new Vector2(0.96f, 0.98f), Vector2.zero, Vector2.zero);
            title.color = WarmGold;
            dynastyTitle = CreateText(panel.rectTransform, "DynastyName", string.Empty, 18f, FontStyles.Italic, TextAlignmentOptions.Center);
            SetAnchors(dynastyTitle.rectTransform, new Vector2(0.04f, 0.82f), new Vector2(0.96f, 0.89f), Vector2.zero, Vector2.zero);
            dynastyTitle.color = new Color(0.92f, 0.84f, 0.68f, 0.95f);

            for (int i = 0; i < 3; i++)
            {
                int captured = i;
                float top = 0.78f - i * 0.225f;
                Button button = CreateButton(panel.rectTransform, "Hero" + i, string.Empty, new Color(0.11f, 0.075f, 0.025f, 1f), WarmGold, () => session.SelectHero(captured), 19f);
                SetAnchors(button.image.rectTransform, new Vector2(0.08f, top - 0.17f), new Vector2(0.92f, top), Vector2.zero, Vector2.zero);
                heroButtons.Add(button);
                heroLabels.Add(button.GetComponentInChildren<TMP_Text>());
            }

            TMP_Text slots = CreateText(panel.rectTransform, "Slots", "3 АКТИВНЫХ · 5 МЕСТ ОТКРЫВАЮТСЯ ЗОЛОТОМ\nНОВЫЕ ВЕТВИ — ЧЕРЕЗ СЛАВУ И ХРОНИКИ", 14f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(slots.rectTransform, new Vector2(0.05f, 0.025f), new Vector2(0.95f, 0.14f), Vector2.zero, Vector2.zero);
            slots.color = new Color(0.75f, 0.68f, 0.54f, 0.9f);
        }

        private void BuildProfilePanel()
        {
            Image panel = CreatePanel(safeAreaRoot, "ProfileAndPersonalEvent", PanelDark, new Color(0.62f, 0.48f, 0.2f, 1f));
            SetAnchors(panel.rectTransform, new Vector2(0.3f, 0.132f), new Vector2(0.692f, 0.79f), Vector2.zero, Vector2.zero);

            selectedName = CreateText(panel.rectTransform, "SelectedName", string.Empty, 28f, FontStyles.Bold, TextAlignmentOptions.Left);
            SetAnchors(selectedName.rectTransform, new Vector2(0.045f, 0.88f), new Vector2(0.62f, 0.97f), Vector2.zero, Vector2.zero);
            selectedName.color = WarmGold;
            selectedRole = CreateText(panel.rectTransform, "SelectedRole", string.Empty, 17f, FontStyles.Bold, TextAlignmentOptions.Right);
            SetAnchors(selectedRole.rectTransform, new Vector2(0.58f, 0.88f), new Vector2(0.955f, 0.97f), Vector2.zero, Vector2.zero);
            selectedRole.color = Ice;

            TMP_Text roleCaption = CreateText(panel.rectTransform, "RoleCaption", "СЕМЕЙНАЯ РОЛЬ", 14f, FontStyles.Bold, TextAlignmentOptions.Left);
            SetAnchors(roleCaption.rectTransform, new Vector2(0.045f, 0.815f), new Vector2(0.27f, 0.86f), Vector2.zero, Vector2.zero);
            roleCaption.gameObject.SetActive(false);
            roleCaption.color = new Color(0.68f, 0.74f, 0.82f, 1f);
            for (int i = 0; i < 3; i++)
            {
                int captured = i;
                string label = RoleLabel((DynastyFamilyRole)i);
                Button role = CreateButton(panel.rectTransform, "Role" + i, label, new Color(0.055f, 0.075f, 0.1f, 1f), Ice, () => session.AssignRole((DynastyFamilyRole)captured), 15f);
                SetAnchors(role.image.rectTransform, new Vector2(0.045f + i * 0.305f, 0.70f), new Vector2(0.335f + i * 0.305f, 0.86f), Vector2.zero, Vector2.zero);
                roleButtons.Add(role);
            }

            statsText = CreateText(panel.rectTransform, "Characteristics", string.Empty, 18f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            SetAnchors(statsText.rectTransform, new Vector2(0.045f, 0.55f), new Vector2(0.955f, 0.68f), Vector2.zero, Vector2.zero);
            DLWPhoneHudStyle.ReadingText(statsText);
            statsText.color = new Color(0.88f, 0.92f, 0.97f, 1f);

            Image eventCard = CreatePanel(panel.rectTransform, "PersonalEvent", new Color(0.055f, 0.07f, 0.095f, 1f), new Color(0.31f, 0.48f, 0.62f, 0.9f));
            SetAnchors(eventCard.rectTransform, new Vector2(0.04f, 0.055f), new Vector2(0.96f, 0.545f), Vector2.zero, Vector2.zero);
            TMP_Text eventTitle = CreateText(eventCard.rectTransform, "Title", "ПЕРСОНАЛЬНОЕ СОБЫТИЕ · ГОЛОДНЫЙ КВАРТАЛ", 18f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(eventTitle.rectTransform, new Vector2(0.035f, 0.79f), new Vector2(0.965f, 0.95f), Vector2.zero, Vector2.zero);
            eventTitle.color = Ice;
            TMP_Text body = CreateText(eventCard.rectTransform, "Body", "После выброса Коррозии столица потеряла часть запасов. Совет ждёт решения выбранного героя.", 16f, FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchors(body.rectTransform, new Vector2(0.055f, 0.52f), new Vector2(0.945f, 0.78f), Vector2.zero, Vector2.zero);
            body.color = new Color(0.84f, 0.89f, 0.94f, 1f);
            mercyButton = CreateButton(eventCard.rectTransform, "OpenGranaries", "ОТКРЫТЬ ЗАПАСЫ\nМудрость · Репутация", new Color(0.17f, 0.12f, 0.035f, 1f), WarmGold, () => ResolvePersonalEvent(true), 15f);
            SetAnchors(mercyButton.image.rectTransform, new Vector2(0.05f, 0.2f), new Vector2(0.485f, 0.49f), Vector2.zero, Vector2.zero);
            patrolButton = CreateButton(eventCard.rectTransform, "StrengthenPatrols", "УСИЛИТЬ ДОЗОРЫ\nРешимость · Слава", new Color(0.035f, 0.12f, 0.15f, 1f), Ice, () => ResolvePersonalEvent(false), 15f);
            SetAnchors(patrolButton.image.rectTransform, new Vector2(0.515f, 0.2f), new Vector2(0.95f, 0.49f), Vector2.zero, Vector2.zero);
            personalEventStatus = CreateText(eventCard.rectTransform, "Status", string.Empty, 14f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(personalEventStatus.rectTransform, new Vector2(0.05f, 0.035f), new Vector2(0.95f, 0.18f), Vector2.zero, Vector2.zero);
        }

        private void BuildImperialEvent()
        {
            Image panel = CreatePanel(safeAreaRoot, "ImperialEvent", new Color(0.018f, 0.065f, 0.075f, 0.96f), Ice);
            SetAnchors(panel.rectTransform, new Vector2(0.706f, 0.132f), new Vector2(0.982f, 0.79f), Vector2.zero, Vector2.zero);
            TMP_Text eyebrow = CreateText(panel.rectTransform, "Eyebrow", "ГЛОБАЛЬНОЕ СОБЫТИЕ", 15f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(eyebrow.rectTransform, new Vector2(0.05f, 0.91f), new Vector2(0.95f, 0.975f), Vector2.zero, Vector2.zero);
            eyebrow.color = CorrosionRed;
            TMP_Text title = CreateText(panel.rectTransform, "Title", "ВОССТАНОВЛЕНИЕ\nИМПЕРСКОЙ СТЕНЫ", 25f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(title.rectTransform, new Vector2(0.055f, 0.75f), new Vector2(0.945f, 0.91f), Vector2.zero, Vector2.zero);
            title.color = Ice;
            TMP_Text body = CreateText(panel.rectTransform, "Body", "Коррозионный выброс расколол внешний пояс. Каждый камень возвращает столице безопасную землю.", 16f, FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchors(body.rectTransform, new Vector2(0.07f, 0.61f), new Vector2(0.93f, 0.75f), Vector2.zero, Vector2.zero);
            body.color = new Color(0.84f, 0.91f, 0.94f, 1f);

            wallStatus = CreateText(panel.rectTransform, "WallStatus", string.Empty, 17f, FontStyles.Bold, TextAlignmentOptions.Left);
            SetAnchors(wallStatus.rectTransform, new Vector2(0.075f, 0.52f), new Vector2(0.925f, 0.595f), Vector2.zero, Vector2.zero);
            wallStatus.color = WarmGold;
            wallFill = CreateSimpleProgress(panel.rectTransform, "WallIntegrity", new Vector2(0.075f, 0.465f), new Vector2(0.925f, 0.515f), Gold);

            TMP_Text corrosionTitle = CreateText(panel.rectTransform, "CorrosionTitle", "ДАВЛЕНИЕ КОРРОЗИИ", 15f, FontStyles.Bold, TextAlignmentOptions.Left);
            SetAnchors(corrosionTitle.rectTransform, new Vector2(0.075f, 0.37f), new Vector2(0.925f, 0.445f), Vector2.zero, Vector2.zero);
            corrosionTitle.color = CorrosionRed;
            corrosionFill = CreateSimpleProgress(panel.rectTransform, "CorrosionPressure", new Vector2(0.075f, 0.315f), new Vector2(0.925f, 0.365f), CorrosionRed);

            wallDetail = CreateText(panel.rectTransform, "ContributionDetail", string.Empty, 15f, FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchors(wallDetail.rectTransform, new Vector2(0.06f, 0.205f), new Vector2(0.94f, 0.295f), Vector2.zero, Vector2.zero);
            wallDetail.color = new Color(0.76f, 0.86f, 0.9f, 1f);
            contributeButton = CreateButton(panel.rectTransform, "ContributeStone", "", new Color(0.12f, 0.095f, 0.025f, 1f), WarmGold, ContributeStone, 17f);
            SetAnchors(contributeButton.image.rectTransform, new Vector2(0.09f, 0.07f), new Vector2(0.91f, 0.19f), Vector2.zero, Vector2.zero);
            contributeLabel = contributeButton.GetComponentInChildren<TMP_Text>();
        }

        private void BuildChronicleStrip()
        {
            Image strip = CreatePanel(safeAreaRoot, "ChronicleStrip", new Color(0.022f, 0.03f, 0.048f, 0.98f), new Color(0.33f, 0.4f, 0.52f, 0.9f));
            SetAnchors(strip.rectTransform, new Vector2(0.018f, 0.018f), new Vector2(0.982f, 0.115f), Vector2.zero, Vector2.zero);
            TMP_Text label = CreateText(strip.rectTransform, "Label", "ХРОНИКА", 17f, FontStyles.Bold, TextAlignmentOptions.Left);
            SetAnchors(label.rectTransform, new Vector2(0.018f, 0.18f), new Vector2(0.12f, 0.82f), Vector2.zero, Vector2.zero);
            label.color = Gold;
            chroniclePreview = CreateText(strip.rectTransform, "LatestRecord", string.Empty, 15f, FontStyles.Normal, TextAlignmentOptions.Left);
            SetAnchors(chroniclePreview.rectTransform, new Vector2(0.125f, 0.12f), new Vector2(0.82f, 0.88f), Vector2.zero, Vector2.zero);
            chroniclePreview.color = new Color(0.84f, 0.89f, 0.95f, 1f);
            Button open = CreateButton(strip.rectTransform, "OpenChronicle", "ОТКРЫТЬ ПАМЯТЬ", new Color(0.055f, 0.09f, 0.13f, 1f), Ice, () => chronicleOverlay.SetActive(true), 15f);
            SetAnchors(open.image.rectTransform, new Vector2(0.835f, 0.18f), new Vector2(0.982f, 0.82f), Vector2.zero, Vector2.zero);
        }

        private void BuildChronicleOverlay()
        {
            chronicleOverlay = CreateImage(safeAreaRoot, "ChronicleOverlay", new Color(0.002f, 0.006f, 0.014f, 0.965f)).gameObject;
            DLWGameplayModalGuard.Attach(chronicleOverlay);
            Stretch(chronicleOverlay.GetComponent<RectTransform>());
            Image panel = CreatePanel(chronicleOverlay.transform, "Archive", new Color(0.025f, 0.035f, 0.055f, 1f), Gold);
            SetAnchors(panel.rectTransform, new Vector2(0.12f, 0.1f), new Vector2(0.88f, 0.9f), Vector2.zero, Vector2.zero);
            TMP_Text title = CreateText(panel.rectTransform, "Title", "ХРОНИКА ДИНАСТИИ", 30f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(title.rectTransform, new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.97f), Vector2.zero, Vector2.zero);
            title.color = WarmGold;
            chronicleFullText = CreateText(panel.rectTransform, "Records", string.Empty, 18f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            SetAnchors(chronicleFullText.rectTransform, new Vector2(0.07f, 0.16f), new Vector2(0.93f, 0.85f), Vector2.zero, Vector2.zero);
            chronicleFullText.color = new Color(0.86f, 0.91f, 0.96f, 1f);
            Button close = CreateButton(panel.rectTransform, "Close", "ВЕРНУТЬСЯ К СТОЛИЦЕ", new Color(0.11f, 0.075f, 0.025f, 1f), WarmGold, () => chronicleOverlay.SetActive(false), 17f);
            SetAnchors(close.image.rectTransform, new Vector2(0.34f, 0.045f), new Vector2(0.66f, 0.13f), Vector2.zero, Vector2.zero);
            chronicleOverlay.SetActive(false);
        }

        private void BuildDistrictOverlay()
        {
            districtOverlay = CreateImage(safeAreaRoot, "DistrictOverlay", new Color(0.002f, 0.006f, 0.014f, 0.97f)).gameObject;
            DLWGameplayModalGuard.Attach(districtOverlay);
            Stretch(districtOverlay.GetComponent<RectTransform>());
            Image panel = CreatePanel(districtOverlay.transform, "DistrictMap", new Color(0.025f, 0.035f, 0.055f, 1f), Gold);
            SetAnchors(panel.rectTransform, new Vector2(0.1f, 0.075f), new Vector2(0.9f, 0.925f), Vector2.zero, Vector2.zero);
            TMP_Text title = CreateText(panel.rectTransform, "Title", "РАЙОНЫ СТОЛИЦЫ", 30f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(title.rectTransform, new Vector2(0.05f, 0.87f), new Vector2(0.95f, 0.965f), Vector2.zero, Vector2.zero);
            title.color = WarmGold;
            TMP_Text subtitle = CreateText(panel.rectTransform, "Subtitle", "Каждый район существует как самостоятельное пространство мира", 16f, FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchors(subtitle.rectTransform, new Vector2(0.08f, 0.81f), new Vector2(0.92f, 0.87f), Vector2.zero, Vector2.zero);
            subtitle.color = new Color(0.7f, 0.8f, 0.9f, 1f);

            string[] scenes =
            {
                DynastyDistrictCatalog.DynastyQuarterScene,
                DynastyDistrictCatalog.ImperialPalaceScene,
                DynastyDistrictCatalog.MarketScene,
                DynastyDistrictCatalog.ImperialWallScene,
                DynastyDistrictCatalog.CorrosionFrontScene,
                DynastyDistrictCatalog.ChronicleArchiveScene
            };
            string[] labels =
            {
                "КВАРТАЛ ДИНАСТИЙ\nРод и наследие",
                "ИМПЕРСКИЙ ДВОРЕЦ\nГражданство и власть",
                "СТОЛИЧНЫЙ РЫНОК\nРесурсы и обмен",
                "ИМПЕРСКАЯ СТЕНА\nСтроительство и защита",
                "ФРОНТ КОРРОЗИИ\nСобытия и риск",
                "АРХИВ ХРОНИК\nПамять поколений"
            };

            for (int i = 0; i < scenes.Length; i++)
            {
                string capturedScene = scenes[i];
                int row = i / 2;
                int column = i % 2;
                float minX = column == 0 ? 0.07f : 0.52f;
                float maxX = column == 0 ? 0.48f : 0.93f;
                float maxY = 0.77f - row * 0.205f;
                Button district = CreateButton(panel.rectTransform, "District" + i, labels[i], new Color(0.045f, 0.06f, 0.085f, 1f), i == 4 ? CorrosionRed : (i == 2 ? Ice : Gold), () => LoadDistrict(capturedScene), 17f);
                SetAnchors(district.image.rectTransform, new Vector2(minX, maxY - 0.155f), new Vector2(maxX, maxY), Vector2.zero, Vector2.zero);
            }

            Button close = CreateButton(panel.rectTransform, "CloseDistricts", "ОСТАТЬСЯ В ЦЕНТРЕ", new Color(0.11f, 0.075f, 0.025f, 1f), WarmGold, () => districtOverlay.SetActive(false), 17f);
            SetAnchors(close.image.rectTransform, new Vector2(0.34f, 0.035f), new Vector2(0.66f, 0.115f), Vector2.zero, Vector2.zero);
            districtOverlay.SetActive(false);
        }

        private static void LoadDistrict(string sceneName)
        {
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError("[DynastyLegacy] District scene is missing from Build Settings: " + sceneName);
                return;
            }
            DLWTransitArrivalMemory.LoadScene(sceneName);
        }

        private void Refresh()
        {
            if (session == null || heroButtons.Count < 3)
                return;

            DynastyLegacyState state = session.State;
            DynastyHeroState selected = state.SelectedHero;
            int gold = CurrencyService.I != null ? CurrencyService.I.GetOzAltin() : 0;
            dynastyTitle.text = state.dynastyName;
            resourceText.text = "КАМЕНЬ  " + state.stone + "     СЛАВА  " + state.glory + "     РЕПУТАЦИЯ  " + state.reputation + "     ÖZ ALTIN  " + FormatNumber(gold);

            float balance = state.DynastyBalance01;
            balanceLabel.text = "DYNASTY  " + Mathf.RoundToInt(balance * 100f) + "%     ЖИВОЙ БАЛАНС МИРА     " + Mathf.RoundToInt((1f - balance) * 100f) + "%  CORROSION";
            balanceLabel.color = balance >= 0.5f ? WarmGold : Ice;
            SetAnchors(dynastyBalanceFill.rectTransform, Vector2.zero, new Vector2(balance, 1f), Vector2.zero, Vector2.zero);
            SetAnchors(corrosionBalanceFill.rectTransform, new Vector2(balance, 0f), Vector2.one, Vector2.zero, Vector2.zero);

            for (int i = 0; i < 3; i++)
            {
                DynastyHeroState hero = state.heroes[i];
                bool active = i == state.selectedHeroIndex;
                heroLabels[i].text = RoleLabel(hero.role) + "\n" + hero.name + "   ·   СИЛА " + hero.Power;
                SetButtonState(heroButtons[i], active, active ? Gold : WarmGold);
            }

            selectedName.text = selected.name;
            selectedRole.text = RoleLabel(selected.role) + " · АКТИВНЫЙ ГЕРОЙ";
            statsText.text =
                "РЕШИМОСТЬ  " + StatBar(selected.resolve) + "  " + selected.resolve + "\n" +
                "МУДРОСТЬ    " + StatBar(selected.wisdom) + "  " + selected.wisdom + "\n" +
                "ВЛИЯНИЕ       " + StatBar(selected.influence) + "  " + selected.influence + "\n" +
                "ВЕРНОСТЬ     " + StatBar(selected.loyalty) + "  " + selected.loyalty +
                "        НАСЛЕДИЕ  " + selected.inheritedLegacy;

            for (int i = 0; i < roleButtons.Count; i++)
                SetButtonState(roleButtons[i], selected.role == (DynastyFamilyRole)i, Ice);

            mercyButton.interactable = !state.personalEventResolved;
            patrolButton.interactable = !state.personalEventResolved;
            personalEventStatus.text = state.personalEventResolved
                ? "РЕШЕНИЕ ПРИНЯТО · РЕЗУЛЬТАТ ЗАПИСАН В ХРОНИКУ"
                : "РЕШЕНИЕ ИЗМЕНИТ ГЕРОЯ, ДИНАСТИЮ И БАЛАНС МИРА";
            personalEventStatus.color = state.personalEventResolved ? WarmGold : new Color(0.68f, 0.78f, 0.86f, 1f);

            wallStatus.text = "ЦЕЛОСТНОСТЬ СТЕНЫ  " + state.wallIntegrity + "%";
            SetProgress(wallFill, state.wallIntegrity / 100f);
            SetProgress(corrosionFill, state.corrosionPressure / 100f);
            wallDetail.text = "Вкладов рода: " + state.wallContributions + "   ·   Награда: +3 славы, +4 репутации";
            contributeButton.interactable = state.stone >= 10 && state.wallIntegrity < 100;
            contributeLabel.text = state.wallIntegrity >= 100
                ? "СТЕНА ВОССТАНОВЛЕНА"
                : state.stone >= 10 ? "ВНЕСТИ 10 КАМНЯ" : "НЕДОСТАТОЧНО КАМНЯ";

            DynastyChronicleRecord latest = state.chronicles[0];
            chroniclePreview.text = latest.title + "  ·  " + latest.body;
            chronicleFullText.text = BuildChronicleText(state.chronicles);
        }

        private void ResolvePersonalEvent(bool mercy)
        {
            if (session.ResolvePersonalEvent(mercy, out DynastyChronicleRecord record))
                ForwardChronicle(record);
        }

        private void ContributeStone()
        {
            if (session.ContributeStone(out DynastyChronicleRecord record))
                ForwardChronicle(record);
        }

        private void ForwardChronicle(DynastyChronicleRecord record)
        {
            if (record == null)
                return;
            chronicleService?.RecordChronicleEvent(
                CosmicPresenceService.DynastyLegacyWorld,
                record.eventKey,
                record.title,
                record.body);
        }

        private static string BuildChronicleText(List<DynastyChronicleRecord> records)
        {
            int count = Mathf.Min(7, records.Count);
            System.Text.StringBuilder builder = new System.Text.StringBuilder(1024);
            for (int i = 0; i < count; i++)
            {
                DynastyChronicleRecord record = records[i];
                DateTime timestamp;
                string date = DateTime.TryParse(record.occurredAt, out timestamp)
                    ? timestamp.ToLocalTime().ToString("dd.MM.yyyy · HH:mm")
                    : "ПАМЯТЬ ИМПЕРИИ";
                builder.Append("<color=#EAB650>").Append(date).Append("  ·  ").Append(record.title).Append("</color>\n")
                    .Append(record.body).Append("\n\n");
            }
            return builder.ToString();
        }

        private void ApplySafeArea(bool force)
        {
            if (safeAreaRoot == null || Screen.width <= 0 || Screen.height <= 0)
                return;
            Rect safe = Screen.safeArea;
            Vector2Int size = new Vector2Int(Screen.width, Screen.height);
            if (!force && safe == lastSafeArea && size == lastScreenSize)
                return;
            lastSafeArea = safe;
            lastScreenSize = size;
            DLWLandscapeSafeArea.Apply(safeAreaRoot, safe);
        }

        private static void ReturnToGate()
        {
            PlayerPrefs.SetString(DynastyOrbitCatalog.SelectedEntryNodeKey, DynastyOrbitCatalog.MainGateEntryId);
            PlayerPrefs.Save();
            SceneManager.LoadScene(GateSceneName);
        }

        private static string RoleLabel(DynastyFamilyRole role)
        {
            switch (role)
            {
                case DynastyFamilyRole.Mother: return "МАТЬ";
                case DynastyFamilyRole.Heir: return "НАСЛЕДНИК";
                default: return "ОТЕЦ";
            }
        }

        private static string StatBar(int value)
        {
            int filled = Mathf.Clamp(Mathf.CeilToInt(value / 2f), 1, 10);
            return new string('◆', filled) + new string('◇', 10 - filled);
        }

        private static string FormatNumber(int value)
        {
            return value >= 1000000 ? (value / 1000000f).ToString("0.#") + "M" : value.ToString();
        }

        private static void SetButtonState(Button button, bool selected, Color accent)
        {
            if (button == null)
                return;
            Color baseColor = selected ? new Color(accent.r * 0.34f, accent.g * 0.3f, accent.b * 0.22f, 1f) : new Color(0.045f, 0.055f, 0.075f, 1f);
            button.image.color = baseColor;
            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.color = selected ? accent : new Color(0.75f, 0.8f, 0.86f, 1f);
        }

        private static Image CreateSimpleProgress(Transform parent, string name, Vector2 min, Vector2 max, Color fillColor)
        {
            Image track = CreateImage(parent, name + "Track", new Color(0.008f, 0.015f, 0.025f, 1f));
            SetAnchors(track.rectTransform, min, max, Vector2.zero, Vector2.zero);
            Image fill = CreateImage(track.rectTransform, name + "Fill", fillColor);
            SetProgress(fill, 0f);
            fill.raycastTarget = false;
            return fill;
        }

        private static void SetProgress(Image image, float value)
        {
            SetAnchors(image.rectTransform, Vector2.zero, new Vector2(Mathf.Clamp01(value), 1f), Vector2.zero, Vector2.zero);
        }

        private static Image CreatePanel(Transform parent, string name, Color color, Color outlineColor)
        {
            Image panel = CreateImage(parent, name, color);
            Outline outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = outlineColor;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            outline.useGraphicAlpha = true;
            DLWPhoneHudStyle.LegacyPanel(panel); return panel;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            gameObject.transform.SetParent(parent, false);
            Image image = gameObject.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size, FontStyles style, TextAlignmentOptions alignment)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            gameObject.transform.SetParent(parent, false);
            TextMeshProUGUI text = gameObject.GetComponent<TextMeshProUGUI>();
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

        private static Button CreateButton(Transform parent, string name, string label, Color background, Color foreground, UnityEngine.Events.UnityAction action, float fontSize)
        {
            Image image = CreatePanel(parent, name, background, new Color(foreground.r, foreground.g, foreground.b, 0.7f));
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            colors.disabledColor = new Color(0.42f, 0.42f, 0.42f, 0.7f);
            colors.colorMultiplier = 1f;
            button.colors = colors;
            TMP_Text text = CreateText(image.rectTransform, "Label", label, fontSize, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, new Vector2(9f, 4f), new Vector2(-9f, -4f));
            text.color = foreground;
            DLWPhoneHudStyle.LegacyButton(button); return button;
        }

        private static Sprite LoadLargestSprite(string resourcePath)
        {
            Sprite[] sprites = global::DownloadedResources.LoadAll<Sprite>(resourcePath);
            Sprite best = null;
            float bestArea = -1f;
            for (int i = 0; i < sprites.Length; i++)
            {
                float area = sprites[i].rect.width * sprites[i].rect.height;
                if (area <= bestArea)
                    continue;
                bestArea = area;
                best = sprites[i];
            }
            return best;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        private static void Stretch(RectTransform rect)
        {
            Stretch(rect, Vector2.zero, Vector2.zero);
        }

        private static void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
    }
}
