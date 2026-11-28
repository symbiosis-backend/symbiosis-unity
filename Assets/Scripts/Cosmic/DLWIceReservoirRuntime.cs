using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [Serializable]
    internal sealed class DLWIceStationStorageSnapshot
    {
        public string characterId, nodeId, resourceId;
        public int amount, slotCount, stackLimit;
        public long revision;
        internal int Capacity => slotCount * stackLimit;
    }

    internal static class DLWIceOnlineMeteorRegistry
    {
        private static readonly Dictionary<string, DLWIceMeteorNode> Nodes =
            new Dictionary<string, DLWIceMeteorNode>(StringComparer.Ordinal);

        internal static void Bind(DLWIceMeteorNode node)
        {
            if (node?.State == null || string.IsNullOrWhiteSpace(node.State.NodeId)) return;
            Nodes[node.State.NodeId] = node;
        }

        internal static void Unbind(DLWIceMeteorNode node)
        {
            if (node?.State == null) return;
            if (Nodes.TryGetValue(node.State.NodeId, out DLWIceMeteorNode current) && ReferenceEquals(current, node))
                Nodes.Remove(node.State.NodeId);
        }

        internal static void Apply(string nodeId, int remainingAmount, long depletedUntilUnix, long revision,
            Vector2 position, Vector2 velocity, float angle, float angularVelocity, long lastMovementUnix,
            int spawnIndex)
        {
            if (string.IsNullOrWhiteSpace(nodeId) || !Nodes.TryGetValue(nodeId, out DLWIceMeteorNode node)) return;
            node.ApplyServerSnapshot(remainingAmount, depletedUntilUnix, revision, position, velocity, angle,
                angularVelocity, lastMovementUnix, spawnIndex);
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWIceReservoirRuntime : MonoBehaviour
    {
        private const string WaterMeteorResourcePath = "DynastyLegacy/dlw_ice_mining_asteroid_v1";
        private const string ClathrateMeteorResourcePath = "DynastyLegacy/dlw_ice_meteor_clathrate_v1";
        private const string AmmoniaMeteorResourcePath = "DynastyLegacy/dlw_ice_meteor_ammonia_v1";
        private const string WaterStationResourcePath = "DynastyLegacy/dlw_ice_station_water_v1";
        private const string ClathrateStationResourcePath = "DynastyLegacy/dlw_ice_station_clathrate_v1";
        private const string AmmoniaStationResourcePath = "DynastyLegacy/dlw_ice_station_ammonia_v1";
        private const string RefineryStationResourcePath = "DynastyLegacy/dlw_ice_cryo_refinery_clean_v2";
        private float InteractionRadius => isOre ? 950f : 1200f;
        private bool isOre, isAgrarian, isCarbon;
        private string ExtractionIcon => isAgrarian ? "leaf" : "pickaxe";
        private string SkillId => isAgrarian ? "agriculture" : isOre ? "ore-mining" : "cryo-mining";
        private float ExtractionSeconds => 30f - 18f * (DLWOnlineCharacterRosterService.TryGetActive(out var character)
            ? DLWProfessionProgress.Skill(character.professionSkills, SkillId) / 100f : 0f);
        private static readonly Color Ice = new Color(0.28f, 0.88f, 1f, 1f);
        private static readonly Color Gold = new Color(1f, 0.68f, 0.2f, 1f);

        private readonly RectTransform[] extractionParticles = new RectTransform[10];
        private readonly Image[] extractionParticleImages = new Image[10];
        private readonly List<DLWIceMeteorNode> meteorNodes = new List<DLWIceMeteorNode>(3);
        private readonly RectTransform[] stationRoots = new RectTransform[3];
        private RectTransform processingStationRoot;
        private RectTransform worldRoot;
        private RectTransform safeAreaRoot;
        private RectTransform playerCapsule;
        private DLWPlayerCapsuleController playerController;
        private GameObject interactionPanel;
        private DLWIceStationWindow stationWindow;
        private TMP_Text interactionTitle;
        private TMP_Text nodeStatusText;
        private TMP_Text progressText;
        private TMP_Text actionButtonText;
        private Button actionButton, withdrawButton, reloadStorageButton;
        private Button autoButton;
        private bool autoExtraction;
        private DLWOnlineWorldRuntime.IceMiningJob miningJob;
        private string miningCharacter;
        private bool miningStatePending;
        private int miningGeneration;
        private bool miningStateKnown;
        private float nextMiningRead;
        private double miningServerMs;
        private float miningReceivedAt;
        private bool JobRunning => miningJob != null && miningJob.status == "running";
        private bool JobHere => JobRunning && activeMeteor != null && miningJob.nodeId == activeMeteor.State.NodeId;
        private TMP_Text yieldText, cycleText, penaltyText, penaltyBracket;
        private Image yieldIcon, penaltyIcon;
        private Button sellButton, autoSellButton;
        private Image buyerIcon;
        private bool autoSell, salePending;
        private string saleCharacterId;
        private float nextAutoSale;
        private Image extractionFill;
        private TMP_Text storageStatus;
        private readonly TMP_Text[] storageAmounts = new TMP_Text[12];
        private readonly Image[] storageIcons = new Image[12];
        private DLWIceStationStorageSnapshot stationStorage;
        private bool storageRequestPending;
        private int storageGeneration;
        private string storageMessage = "";
        private bool trainingStatePending;
        private float nextTrainingStateRead;
        private bool CanMine
        {
            get { return DLWOnlineCharacterRosterService.TryGetActive(out var character) &&
                DLWProfessionProgress.IsUnlocked(character.professionSkills,SkillId); }
        }
        private DLWSalvageInventoryState inventory;
        private DLWSalvageInventoryHud inventoryHud;
        private DLWIceMeteorNode activeMeteor;
        private bool interactionWindowOpen;
        private bool extracting;
        private bool extractionRequestPending;
        private float activeExtractionSeconds = 30f;
        private float nextStatusRefresh;
        private int lastProgressPercent = -1;
        private DLWIceProductionService production;

        internal static void Create(RectTransform orbitalWorldRoot, RectTransform uiRoot)
        {
            if (orbitalWorldRoot == null || uiRoot == null || orbitalWorldRoot.GetComponent<DLWIceReservoirRuntime>() != null)
                return;

            DLWIceReservoirRuntime runtime = orbitalWorldRoot.gameObject.AddComponent<DLWIceReservoirRuntime>();
            runtime.worldRoot = orbitalWorldRoot;
            runtime.safeAreaRoot = uiRoot;
            runtime.Build();
        }

        internal static void CreateForOre(RectTransform world, RectTransform ui, RectTransform[] stations, DLWSalvageInventoryState cargo, DLWSalvageInventoryHud hud)
        {
            if(world.GetComponent<DLWIceReservoirRuntime>()!=null) return;
            var runtime=world.gameObject.AddComponent<DLWIceReservoirRuntime>();
            runtime.isOre=true; runtime.worldRoot=world; runtime.safeAreaRoot=ui;
            runtime.inventory=cargo; runtime.inventoryHud=hud;
            DLWOnlineCapsuleCargoRuntime.Bind(cargo);
            runtime.stationRoots[0]=stations[3]; runtime.stationRoots[1]=stations[2]; runtime.stationRoots[2]=stations[0];
            var persistence=new DLWLocalResourceNodePersistence();
            runtime.CreateMeteorNode(persistence,"dlw.resource_fields.stone",DLWSalvageInventoryState.StoneResourceId,"ГОРНАЯ МАССА","Породы для дробления и строительных материалов.",null,Vector2.zero,90,8,Gold);
            runtime.CreateMeteorNode(persistence,"dlw.resource_fields.ore",DLWSalvageInventoryState.MetalOreResourceId,"МЕТАЛЛИЧЕСКАЯ РУДА","Сырьё для обогащения; состав устанавливают анализом.",null,Vector2.zero,90,8,Gold);
            runtime.CreateMeteorNode(persistence,"dlw.resource_fields.regolith",DLWSalvageInventoryState.MineralRegolithResourceId,"МИНЕРАЛЬНЫЙ РЕГОЛИТ","Рыхлые обломки, минералы и пыль.",null,Vector2.zero,90,8,Gold);
            runtime.CreateMeteorNode(persistence,"dlw.resource_fields.neodymium",DLWSalvageInventoryState.NeodymiumOreResourceId,
                "НЕОДИМОВАЯ РУДА · Nd","Редкоземельное сырьё монополии Империи Соларис. Добыча ведётся малыми партиями под контролем «Феррума».",
                null,Vector2.zero,24,2,new Color(.35f,.72f,1f,1f),stations[2]);
            runtime.BuildInteractionPanel(); runtime.BuildExtractionParticles();
            DLWGeologyRuntime.Create(world,ui);
        }
        internal static void CreateForCarbon(RectTransform world, RectTransform ui, RectTransform[] stations,
            DLWSalvageInventoryState cargo, DLWSalvageInventoryHud hud)
        {
            if (world == null || ui == null || stations == null || stations.Length < 4 || world.GetComponent<DLWIceReservoirRuntime>() != null) return;
            var runtime = world.gameObject.AddComponent<DLWIceReservoirRuntime>();
            runtime.isOre = runtime.isCarbon = true; runtime.worldRoot = world; runtime.safeAreaRoot = ui;
            runtime.inventory = cargo; runtime.inventoryHud = hud;
            DLWOnlineCapsuleCargoRuntime.Bind(cargo);
            for (int i = 0; i < 3; i++) runtime.stationRoots[i] = stations[i];
            var persistence = new DLWLocalResourceNodePersistence();
            string[] descriptions = { "Углеродсодержащая порода для обогащения, а не чистый углерод.", "Порода с сульфидными минералами для обогащения.", "Порода с фосфатными минералами для обогащения." };
            for (int i = 0; i < 3; i++)
                runtime.CreateMeteorNode(persistence, DLWCarbonBeltRuntime.NodeIds[i], DLWCarbonBeltRuntime.RawIds[i],
                    DLWSalvageInventoryState.GetResourceDisplayName(DLWCarbonBeltRuntime.RawIds[i]), descriptions[i], null, Vector2.zero, 90, 8, Gold);
            runtime.BuildInteractionPanel(); runtime.BuildExtractionParticles();
        }
        internal static void CreateForAgrarian(RectTransform world, RectTransform ui, RectTransform[] stations,
            DLWSalvageInventoryState cargo, DLWSalvageInventoryHud hud)
        {
            if (world == null || stations == null || stations.Length < 3 || world.GetComponent<DLWIceReservoirRuntime>() != null) return;
            var runtime = world.gameObject.AddComponent<DLWIceReservoirRuntime>();
            runtime.isAgrarian = true; runtime.worldRoot = world; runtime.safeAreaRoot = ui;
            runtime.inventory = cargo; runtime.inventoryHud = hud;
            DLWOnlineCapsuleCargoRuntime.Bind(cargo);
            for (int i = 0; i < 3; i++) runtime.stationRoots[i] = stations[i];
            var persistence = new DLWLocalResourceNodePersistence();
            var green = new Color(.38f, .94f, .5f, 1f);
            runtime.CreateMeteorNode(persistence, "dlw.farmlands.crop_biomass.01", DLWSalvageInventoryState.CropBiomassResourceId,
                "ПИЩЕВАЯ БИОМАССА", "Собранное растительное сырьё пищевых культур. Перед употреблением требуется переработка.", null, Vector2.zero, 80, 8, green);
            runtime.CreateMeteorNode(persistence, "dlw.farmlands.medicinal_biomass.01", DLWSalvageInventoryState.MedicinalBiomassResourceId,
                "ЛЕКАРСТВЕННАЯ БИОМАССА", "Сырьё лекарственных культур для сортировки и получения концентрата.", null, Vector2.zero, 80, 8, green);
            runtime.CreateMeteorNode(persistence, "dlw.farmlands.technical_biomass.01", DLWSalvageInventoryState.TechnicalBiomassResourceId,
                "ТЕХНИЧЕСКАЯ БИОМАССА", "Стебли и другие части технических культур для получения растительного волокна.", null, Vector2.zero, 80, 8, green);
            runtime.BuildInteractionPanel(); runtime.BuildExtractionParticles();
        }

        private void Build()
        {
            Sprite waterMeteor = global::DownloadedResources.Load<Sprite>(WaterMeteorResourcePath);
            Sprite clathrateMeteor = global::DownloadedResources.Load<Sprite>(ClathrateMeteorResourcePath);
            Sprite ammoniaMeteor = global::DownloadedResources.Load<Sprite>(AmmoniaMeteorResourcePath);
            Sprite waterStation = global::DownloadedResources.Load<Sprite>(WaterStationResourcePath);
            Sprite clathrateStation = global::DownloadedResources.Load<Sprite>(ClathrateStationResourcePath);
            Sprite ammoniaStation = global::DownloadedResources.Load<Sprite>(AmmoniaStationResourcePath);
            Sprite refineryStation = global::DownloadedResources.Load<Sprite>(RefineryStationResourcePath);
            if (waterMeteor == null || clathrateMeteor == null || ammoniaMeteor == null ||
                waterStation == null || clathrateStation == null || ammoniaStation == null || refineryStation == null)
            {
                Debug.LogError("[DynastyLegacy] Ice Reservoir station or meteor assets are missing.");
                enabled = false;
                return;
            }

            IDLWResourceNodePersistence persistence = new DLWLocalResourceNodePersistence();
            production = new DLWIceProductionService(new DLWLocalIceProductionPersistence());
            inventory = DLWSalvageInventoryState.Load();
            DLWOnlineCapsuleCargoRuntime.Bind(inventory);
            inventoryHud = DLWSalvageInventoryHud.Create(safeAreaRoot, inventory);

            BuildStations(waterStation, clathrateStation, ammoniaStation);
            BuildProcessingStation(refineryStation);
            BuildResourceMeteors(persistence, waterMeteor, clathrateMeteor, ammoniaMeteor);
            BuildInteractionPanel();
            BuildExtractionParticles();
            DLWGeologyRuntime.Create(worldRoot,safeAreaRoot);
            DLWThievesWaterRuntime.Create(worldRoot,"31");

            DLWIceServiceTrafficController traffic = worldRoot.gameObject.AddComponent<DLWIceServiceTrafficController>();
            traffic.Configure(worldRoot, safeAreaRoot, GetMeteorRoots(), stationRoots, processingStationRoot, production);
        }

        internal void InstallRefineryInteraction()
        {
            if (worldRoot == null || safeAreaRoot == null || processingStationRoot == null || production == null)
                return;
            playerController = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (playerController == null)
            {
                Debug.LogError("[DynastyLegacy] Ice refinery interaction requires the local player capsule.");
                return;
            }
            DLWIceRefineryStatusPanel.Create(safeAreaRoot, worldRoot, processingStationRoot, production,
                playerController);
        }

        private void BuildProcessingStation(Sprite refinery)
        {
            Vector2 position = new Vector2(0f, 620f);
            Vector2 size = new Vector2(2100f, 1400f);
            processingStationRoot = CreateWorldRoot(worldRoot, "ImperialIceCryoRefinery", position, size);
            Image body = CreateSprite(processingStationRoot, "CryogenicRefineryBody", refinery, size, Color.white);
            DLWThawStationV21Art.Apply(processingStationRoot, body);
            processingStationRoot.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(
                Vector2.zero, new Vector2(760f, 430f));

            TMP_Text label = CreateText(processingStationRoot, "RefineryLabel",
                "СТАНЦИЯ ОБСЛУЖИВАНИЯ «ОТТЕПЕЛЬ»", 19f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            SetCentered(label.rectTransform, new Vector2(1500f, 52f), new Vector2(0f, -760f));
            label.color = new Color(0.58f, 0.94f, 1f, 1f);
        }

        private void BuildStations(Sprite water, Sprite clathrate, Sprite ammonia)
        {
            BuildStation(0, "ImperialWaterIceStation", water, new Vector2(-3650f, 1420f), new Vector2(1420f, 950f),
                new Vector2(620f, 405f), "БЕЛЫЙ ИСТОК · ВОДЯНОЙ ЛЁД", new Color(0.52f, 0.92f, 1f, 1f));
            BuildStation(1, "ImperialClathrateStation", clathrate, new Vector2(-2750f, -1750f), new Vector2(1440f, 960f),
                new Vector2(625f, 410f), "СПЯЩИЙ ОГОНЬ · КЛАТРАТЫ", new Color(0.28f, 0.72f, 1f, 1f));
            BuildStation(2, "ImperialAmmoniaStation", ammonia, new Vector2(3650f, 1420f), new Vector2(1120f, 1040f),
                new Vector2(470f, 445f), "ХОЛОДНЫЙ КОНТУР · АММИАЧНЫЙ ЛЁД", new Color(0.86f, 1f, 0.52f, 1f));
        }

        private void BuildStation(int index, string objectName, Sprite sprite, Vector2 position, Vector2 size,
            Vector2 collisionHalfSize, string labelValue, Color labelColor)
        {
            RectTransform root = CreateWorldRoot(worldRoot, objectName, position, size);
            Image stationBody = CreateSprite(root, "StationAsteroid", sprite, size, Color.white);
            if (objectName == DLWWhiteSourceStationV10Art.StationId)
                DLWWhiteSourceStationV10Art.Apply(root, stationBody);
            else if (objectName == DLWColdCircuitStationV25Art.StationId)
                DLWColdCircuitStationV25Art.Apply(root, stationBody);
            root.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, collisionHalfSize);

            TMP_Text label = CreateText(root, "StationLabel", labelValue, 17f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetCentered(label.rectTransform, new Vector2(size.x * 0.9f, 46f), new Vector2(0f, -size.y * 0.52f));
            label.color = labelColor;
            stationRoots[index] = root;
        }

        private void BuildResourceMeteors(IDLWResourceNodePersistence persistence, Sprite water, Sprite clathrate, Sprite ammonia)
        {
            CreateMeteorNode(persistence, "dlw.ice_reservoirs.water", DLWSalvageInventoryState.WaterIceResourceId,
                "ВОДЯНОЙ ЛЁД", "Сырьё для первичного производства очищенной технической воды.", water,
                new Vector2(1080f, 760f), 90, 10, Ice);
            CreateMeteorNode(persistence, "dlw.ice_reservoirs.clathrate", DLWSalvageInventoryState.GasClathrateIceResourceId,
                "ГАЗОНАСЫЩЕННЫЙ КЛАТРАТНЫЙ ЛЁД", "Запертые газы для топлива и криогенной переработки.", clathrate,
                new Vector2(990f, 660f), 72, 8, new Color(0.24f, 0.7f, 1f, 1f));
            CreateMeteorNode(persistence, "dlw.ice_reservoirs.ammonia", DLWSalvageInventoryState.AmmoniaCryoIceResourceId,
                "АММИАЧНЫЙ КРИОЛЁД", "Криосырьё для хладагентов и азотной химии.", ammonia,
                new Vector2(790f, 730f), 60, 7, new Color(0.86f, 1f, 0.5f, 1f));
        }

        private void CreateMeteorNode(IDLWResourceNodePersistence persistence, string nodeId, string resourceId,
            string displayName, string description, Sprite sprite, Vector2 size,
            int capacity, int extractionAmount, Color accent, RectTransform stationOverride = null)
        {
            DLWResourceNodeState state = persistence.Load(nodeId, resourceId, capacity);
            DLWResourceNodeService service = new DLWResourceNodeService(state, persistence);
            service.Tick();
            RectTransform root = stationOverride != null ? stationOverride : stationRoots[meteorNodes.Count];
            if(!isOre && !isAgrarian) DLWResourceBackdropRuntime.Add(worldRoot, sprite, size, 3100 + meteorNodes.Count);
            description = "Добыча сырья на станции. " + description;
            DLWIceMeteorNode node = new DLWIceMeteorNode(state, service, root,
                displayName, description, extractionAmount, accent);
            Button prompt = CreateButton(root, "ExtractPrompt", isAgrarian ? "СОБРАТЬ" : "ДОБЫТЬ",
                new Color(0.025f, 0.14f, 0.18f, 0.97f), accent,
                () => OpenMeteorWindow(node), 22f);
            SetCentered(prompt.image.rectTransform, new Vector2(340f, 104f), Vector2.zero);
            DLWObjectActionRuntime.Bind(prompt.gameObject, prompt, safeAreaRoot, root,
                DLWIceStationLore.Name(root.name), DLWIceStationLore.Description(root.name), ExtractionIcon);
            DLWObjectActionRuntime.SetInformationCards(prompt.gameObject,
                new DLWObjectActionRuntime.InformationCard { Title = isAgrarian ? "СБОР СЫРЬЯ" : "ДОБЫЧА", IconKey = ExtractionIcon, Description = description },
                new DLWObjectActionRuntime.InformationCard { Title = isAgrarian ? "АГРОТЕХНОЛОГИИ" : isOre ? "ДОБЫЧА РУДЫ" : "КРИОДОБЫЧА", IconKey = "abilities", Description = "Навык развивается за завершённые циклы сбора сырья. Результат, запас и опыт подтверждает сервер." });
            if(isCarbon) { /* Existing ore permit; no duplicate tutorial at these stations. */ }
            else if(isAgrarian) { DLWAgrarianTrainingService.BindElements(prompt.gameObject,root.name); DLWAgrarianTrainingService.BindQuestButton(prompt.gameObject,root.name,()=>OpenMeteorWindow(node,true)); }
            else if(isOre) { DLWOreTrainingService.BindElements(prompt.gameObject,root.name); DLWOreTrainingService.BindQuestButton(prompt.gameObject,root.name,()=>OpenMeteorWindow(node,true)); }
            else { DLWIceTrainingService.BindElements(prompt.gameObject,root.name); DLWIceTrainingService.BindQuestButton(prompt.gameObject,root.name,()=>OpenMeteorWindow(node,true)); }
            prompt.gameObject.SetActive(false);
            node.BindPrompt(prompt);
            DLWIceOnlineMeteorRegistry.Bind(node);
            node.ApplyAvailability(false);
            meteorNodes.Add(node);
        }

        private RectTransform[] GetMeteorRoots()
        {
            RectTransform[] roots = new RectTransform[meteorNodes.Count];
            for (int i = 0; i < meteorNodes.Count; i++)
                roots[i] = meteorNodes[i].Root;
            return roots;
        }

        private void BuildInteractionPanel()
        {
            stationWindow = DLWIceStationWindow.Create(safeAreaRoot, "БЕЛОЕ БЕЗМОЛВИЕ", isAgrarian ? "СБОР СЫРЬЯ" : "ДОБЫЧА", CloseMeteorWindow);
            stationWindow.CanMinimize = () => !extractionRequestPending && !storageRequestPending && !salePending;
            interactionPanel = stationWindow.gameObject;
            RectTransform body = stationWindow.Content;
            interactionTitle = DLWIceStationWindow.Text(body,"ResourceTitle","",30f,new Vector2(.025f,.82f),new Vector2(.535f,.98f));
            nodeStatusText = DLWIceStationWindow.Text(body,"ExtractionDescription","",25f,new Vector2(.025f,.35f),new Vector2(.535f,.81f));
            nodeStatusText.enableAutoSizing=true; nodeStatusText.fontSizeMin=18f; nodeStatusText.fontSizeMax=25f;
            nodeStatusText.gameObject.SetActive(false);
            yieldIcon = DLWPhoneHudStyle.Icon(body,ExtractionIcon,Gold,30f,0f,"CycleExtractionIcon");
            DLWMarketUi.SetAnchors(yieldIcon.rectTransform,new Vector2(.025f,.59f),new Vector2(.09f,.73f));
            yieldIcon.preserveAspect=true; yieldIcon.raycastTarget=false;
            yieldText=DLWIceStationWindow.Text(body,"CycleYield","",28f,new Vector2(.105f,.59f),new Vector2(.23f,.73f));
            Image clockIcon=DLWPhoneHudStyle.Icon(body,"clock",Ice,30f,0f,"CycleClock");
            DLWMarketUi.SetAnchors(clockIcon.rectTransform,new Vector2(.255f,.59f),new Vector2(.30f,.73f));
            cycleText=DLWIceStationWindow.Text(body,"CycleTime","",28f,new Vector2(.315f,.59f),new Vector2(.535f,.73f));
            penaltyIcon=DLWPhoneHudStyle.Icon(body,"mood-neutral",Gold,28f,0f,"CyclePenaltyIcon");
            penaltyBracket=DLWIceStationWindow.Text(body,"PenaltyBracket","(",22f,new Vector2(.025f,.43f),new Vector2(.045f,.53f));
            DLWMarketUi.SetAnchors(penaltyIcon.rectTransform,new Vector2(.045f,.43f),new Vector2(.09f,.53f));
            penaltyText=DLWIceStationWindow.Text(body,"CyclePenalty","",22f,new Vector2(.105f,.43f),new Vector2(.535f,.53f));
            progressText = DLWIceStationWindow.Text(body,"ExtractionStatus","",25f,new Vector2(.025f,.23f),new Vector2(.535f,.30f));
            Image track = DLWMarketUi.CreatePanel(body,"ExtractionTrack",new Color(.04f,.08f,.12f),Ice);
            DLWMarketUi.SetAnchors(track.rectTransform,new Vector2(.025f,.19f),new Vector2(.535f,.22f));
            extractionFill = CreateImage(track.transform,"Fill",Ice);
            DLWMarketUi.SetAnchors(extractionFill.rectTransform,Vector2.zero, new Vector2(0,1));
            actionButton = DLWIceStationWindow.Button(body,"ExtractIce","НАЧАТЬ ДОБЫЧУ",BeginExtraction);
            DLWMarketUi.SetAnchors((RectTransform)actionButton.transform,new Vector2(.025f,.025f),new Vector2(.29f,.16f));
            actionButtonText = actionButton.GetComponentInChildren<TMP_Text>();
            autoButton=DLWIceStationWindow.Button(body,"AutoExtraction","",()=> {
                SendMiningCommand(JobHere ? "repeat" : "start", !autoExtraction);
            });
            DLWCharacterSwitcherRuntime.CharacterActionIcon(autoButton,"refresh",new Vector2(.32f,.025f),new Vector2(.40f,.16f),Ice);
            DLWIceStationWindow.Text(body,"AutoCaption","АВТО",18f,new Vector2(.415f,.045f),new Vector2(.535f,.13f));
            sellButton=DLWIceStationWindow.Button(body,"SellToVisitor","",SellStationStock);
            DLWMarketUi.SetAnchors(sellButton.image.rectTransform,new Vector2(.025f,.32f),new Vector2(.105f,.43f));
            buyerIcon=CreateImage(sellButton.transform,"Buyer",Color.gray);
            DLWMarketUi.SetAnchors(buyerIcon.rectTransform,new Vector2(.12f,.12f),new Vector2(.88f,.88f));
            buyerIcon.sprite=global::DownloadedResources.Load<Sprite>(DLWMerchantFactionCatalog.ShipSpritePath);
            buyerIcon.preserveAspect=true; buyerIcon.raycastTarget=false;
            DLWIceStationWindow.Text(body,"SaleCaption","ПРОДАТЬ",18f,new Vector2(.12f,.33f),new Vector2(.30f,.42f));
            autoSellButton=DLWIceStationWindow.Button(body,"AutoSell","",()=>{
                autoSell=!autoSell; saleCharacterId=DLWOnlineCharacterRosterService.ActiveCharacterId;
                RefreshInteractionText();
            });
            DLWCharacterSwitcherRuntime.CharacterActionIcon(autoSellButton,"refresh",new Vector2(.32f,.32f),new Vector2(.40f,.43f),Ice);
            DLWIceStationWindow.Text(body,"AutoSaleCaption","АВТО",18f,new Vector2(.415f,.33f),new Vector2(.535f,.42f));
            Image storage = DLWMarketUi.CreatePanel(body,"PersonalStationStorage",Color.white,Ice);
            DLWPhoneHudStyle.GlassPanel(storage,24f);
            DLWMarketUi.SetAnchors(storage.rectTransform,new Vector2(.56f,.025f),new Vector2(.975f,.98f));
            DLWIceStationWindow.Text(storage.transform,"Title","ЛИЧНОЕ ХРАНИЛИЩЕ",26f,new Vector2(.04f,.87f),new Vector2(.96f,.98f));
            storageStatus = DLWIceStationWindow.Text(storage.transform,"Status","",21f,new Vector2(.04f,.16f),new Vector2(.96f,.29f));
            for(int i=0;i<12;i++)
            {
                float x=.04f+(i%4)*.235f, y=.70f-(i/4)*.19f;
                Image slot=DLWMarketUi.CreatePanel(storage.transform,"StorageSlot"+i,new Color(.02f,.04f,.06f),Ice);
                DLWPhoneHudStyle.GlassPanel(slot,12f);
                DLWMarketUi.SetAnchors(slot.rectTransform,new Vector2(x,y),new Vector2(x+.215f,y+.17f));
                storageIcons[i]=CreateImage(slot.transform,"Resource",Color.white);
                DLWMarketUi.SetAnchors(storageIcons[i].rectTransform,new Vector2(.14f,.2f),new Vector2(.86f,.95f));
                storageIcons[i].preserveAspect=true;
                storageAmounts[i]=DLWIceStationWindow.Text(slot.transform,"Amount","",20f,new Vector2(.05f,0),new Vector2(.95f,.35f));
                storageAmounts[i].alignment=TextAlignmentOptions.BottomRight;
            }
            withdrawButton=DLWIceStationWindow.Button(storage.transform,"Withdraw","В ТРЮМ",()=>RequestStationStorage(true));
            DLWMarketUi.SetAnchors((RectTransform)withdrawButton.transform,new Vector2(.04f,.025f),new Vector2(.72f,.15f));
            reloadStorageButton=DLWIceStationWindow.Button(storage.transform,"RefreshStorage","↻",()=>RequestStationStorage(false));
            DLWCharacterSwitcherRuntime.CharacterActionIcon(reloadStorageButton,"refresh",new Vector2(.75f,.025f),new Vector2(.96f,.15f),Ice);
        }

        private void RequestStationStorage(bool withdraw)
        {
            if(storageRequestPending || extractionRequestPending || salePending || activeMeteor==null || !stationWindow.Docked) return;
            int amount=withdraw && stationStorage!=null ? stationStorage.amount : 0;
            if(withdraw && amount<=0) return;
            if(withdraw && inventory.GetAcceptableAmount(activeMeteor.State.ResourceId,amount)<=0)
            {
                storageMessage="ТРЮМ ЗАПОЛНЕН · ОСВОБОДИТЕ МЕСТО";
                RefreshInteractionText();
                return;
            }
            int generation=storageGeneration;
            string node=activeMeteor.State.NodeId;
            storageRequestPending=true;
            storageMessage=withdraw?"ПЕРЕНОС В ТРЮМ…":"ЗАГРУЗКА…";
            RefreshInteractionText();
            bool started=DLWOnlineWorldRuntime.TryIceStationStorage(node,amount,(ok,snapshot,transferred)=>
            {
                if(this==null || generation!=storageGeneration) return;
                storageRequestPending=false;
                if(ok) ApplyStationStorage(snapshot);
                else stationStorage=null;
                storageMessage=ok ? (withdraw ? "В ТРЮМ: "+transferred : "") : "НЕ ПОДТВЕРЖДЕНО · НАЖМИТЕ ↻";
                RefreshInteractionText();
            });
            if(!started) { storageRequestPending=false; stationStorage=null; storageMessage="НЕТ СВЯЗИ · НАЖМИТЕ ↻"; RefreshInteractionText(); }
        }

        private void ApplyStationStorage(DLWIceStationStorageSnapshot snapshot)
        {
            if(this==null || snapshot==null || activeMeteor==null || snapshot.nodeId!=activeMeteor.State.NodeId ||
                snapshot.characterId!=DLWOnlineCharacterRosterService.ActiveCharacterId) return;
            if(stationStorage!=null && stationStorage.revision>snapshot.revision) return;
            stationStorage=snapshot;
        }

        private void BuildExtractionParticles()
        {
            RectTransform layer = CreateWorldRoot(worldRoot, "IceExtractionParticles", Vector2.zero, DLWOrbitalSceneLayout.WorldHalfSize * 2f);
            for (int i = 0; i < extractionParticles.Length; i++)
            {
                Image shard = CreateImage(layer, "FrozenParticle_" + (i + 1), new Color(0.58f, 0.94f, 1f, 0f));
                float size = 7f + i % 4 * 3f;
                SetCentered(shard.rectTransform, new Vector2(size, size * 1.8f), Vector2.zero);
                shard.rectTransform.localRotation = Quaternion.Euler(0f, 0f, i * 37f);
                shard.raycastTarget = false;
                extractionParticles[i] = shard.rectTransform;
                extractionParticleImages[i] = shard;
            }
        }

        private void Update()
        {
            if(autoSell && (!stationWindow.Docked || saleCharacterId!=DLWOnlineCharacterRosterService.ActiveCharacterId)) autoSell=false;
            if(autoSell && Time.unscaledTime>=nextAutoSale && !salePending && !storageRequestPending && !extractionRequestPending &&
                stationStorage!=null && stationStorage.amount>0 && BuyerAvailable()) SellStationStock();
            UpdateServerMining();
            if(!trainingStatePending && DLWOnlineWorldRuntime.CanUseServerWorld &&
                (isAgrarian ? DLWAgrarianTrainingService.Current : isOre ? DLWOreTrainingService.Current : DLWIceTrainingService.Current)==null && Time.unscaledTime>=nextTrainingStateRead)
            {
                trainingStatePending=true; nextTrainingStateRead=Time.unscaledTime+10f;
                StartCoroutine(isAgrarian ? DLWAgrarianTrainingService.Send("state",null,null,null,null,response=> { if(this!=null) trainingStatePending=false; }) : isOre ? DLWOreTrainingService.Send("state",null,null,null,null,response=> { if(this!=null) trainingStatePending=false; }) : DLWIceTrainingService.Send("state",null,null,null,null,response=> { if(this!=null) trainingStatePending=false; }));
            }
            if (meteorNodes.Count == 0)
                return;
            production?.Tick();
            if (DLWOnlineWorldRuntime.IsObservingContract)
            {
                activeMeteor = null;
                interactionWindowOpen = false;
                for (int i = 0; i < meteorNodes.Count; i++)
                    meteorNodes[i].SetPromptVisible(false);
                stationWindow?.CancelEntry();
                return;
            }
            if (playerCapsule == null && worldRoot != null)
            {
                DLWPlayerCapsuleController controller = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
                if (controller != null)
                {
                    playerController = controller;
                    playerCapsule = controller.transform as RectTransform;
                }
            }

            if (Time.unscaledTime >= nextStatusRefresh)
            {
                nextStatusRefresh = Time.unscaledTime + 0.5f;
                RefreshInteractionText();
            }

            if (!extracting && !extractionRequestPending && !interactionWindowOpen && !stationWindow.EntryBusy)
                activeMeteor = FindNearestMeteor();
            bool nearby = activeMeteor != null && playerCapsule != null &&
                Vector2.Distance(playerCapsule.anchoredPosition, activeMeteor.Root.anchoredPosition) <= InteractionRadius;
            if (!nearby && !extracting && !extractionRequestPending)
                interactionWindowOpen = false;
            bool allowPrompt = !interactionWindowOpen && !extracting && !extractionRequestPending && !stationWindow.EntryBusy;
            for (int i = 0; i < meteorNodes.Count; i++)
            {
                DLWIceMeteorNode node = meteorNodes[i];
                bool show = allowPrompt && node == activeMeteor;
                node.SetPromptVisible(show);
            }
            bool showWindow = stationWindow.Docked && (extracting || extractionRequestPending || (nearby && interactionWindowOpen));
            if (interactionPanel != null)
            {
                stationWindow.SetPresented(showWindow);
                if (showWindow)
                    interactionPanel.transform.SetAsLastSibling();
            }

            if (extracting)
            {
                playerController?.HoldPosition();
                float progress = Mathf.Clamp01((float)((MiningNowMs - miningJob.cycleStartedUnixMs) /
                    Math.Max(1d,miningJob.nextCycleUnixMs-miningJob.cycleStartedUnixMs)));
                extractionFill.rectTransform.anchorMax = new Vector2(progress,1f);
                int progressPercent = Mathf.RoundToInt(progress * 100f);
                if (progressPercent != lastProgressPercent)
                {
                    lastProgressPercent = progressPercent;
                    progressText.text = "ДОБЫЧА  " + progressPercent + "%";
                }
                UpdateExtractionParticles(progress);

            }
            else
            {
                SetParticlesVisible(false);
            }

        }

        private void OpenMeteorWindow(DLWIceMeteorNode meteor, bool training = false)
        {
            if (extracting || extractionRequestPending || meteor == null)
                return;
            if (stationWindow.EntryBusy) return;
            activeMeteor = meteor;
            stationWindow.Enter(playerController, meteor.Root, worldRoot, () =>
            {
                OpenDockedMeteorWindow(meteor);
                if(training) stationWindow.OpenTraining();
            }, () =>
            {
                interactionWindowOpen = false;
                extracting = false;
                storageGeneration++;
                storageRequestPending = false;
                stationStorage = null;
                SetParticlesVisible(false);
            }, JobRunning && miningJob.nodeId == meteor.State.NodeId);
        }

        private void OpenDockedMeteorWindow(DLWIceMeteorNode meteor)
        {
            autoSell=false;
            autoExtraction=JobRunning && miningJob.nodeId==meteor.State.NodeId && miningJob.repeat;
            activeMeteor = meteor;
            stationStorage = null;
            storageMessage = "";
            storageGeneration++;
            storageRequestPending = false;
            interactionWindowOpen = true;
            for (int i = 0; i < meteorNodes.Count; i++)
                meteorNodes[i].SetPromptVisible(false);
            stationWindow?.SetStation(meteor.Root.name);
            stationWindow?.Show();
            RequestStationStorage(false);
            nextMiningRead=0;
            interactionPanel?.transform.SetAsLastSibling();
            RefreshInteractionText();
        }

        private void CloseMeteorWindow()
        {
            if (extractionRequestPending || storageRequestPending || salePending)
                return;
            if(JobHere) { SendMiningCommand("stop",false,true); return; }
            autoSell=false;
            extracting = false;
            autoExtraction=false;
            SetParticlesVisible(false);
            storageGeneration++;
            interactionWindowOpen = false;
            stationWindow?.ExitStation();
        }

        private double MiningNowMs => miningServerMs + (Time.unscaledTime-miningReceivedAt)*1000d;

        private void UpdateServerMining()
        {
            string current=DLWOnlineCharacterRosterService.ActiveCharacterId;
            if(miningCharacter!=current)
            {
                miningCharacter=current; miningGeneration++; miningJob=null; miningStateKnown=false;
                miningStatePending=false; extractionRequestPending=false;
                extracting=false; autoExtraction=false; nextMiningRead=0;
            }
            extracting=JobHere && stationWindow.Docked;
            autoExtraction=JobHere && miningJob.repeat;
            if(extracting) activeExtractionSeconds=(float)((miningJob.nextCycleUnixMs-miningJob.cycleStartedUnixMs)/1000d);
            if(!miningStatePending && !extractionRequestPending && DLWOnlineWorldRuntime.HasFreshServerSnapshot &&
                Time.unscaledTime>=nextMiningRead && !string.IsNullOrEmpty(current))
            {
                int miningEpoch=miningGeneration;
                miningStatePending=true; nextMiningRead=Time.unscaledTime+3f;
                if(!DLWOnlineWorldRuntime.TryIceMining("state",null,null,false,response=> {
                    if(this==null || miningEpoch!=miningGeneration || current!=DLWOnlineCharacterRosterService.ActiveCharacterId) return;
                    miningStatePending=false;
                    if(response!=null) ApplyMiningState(response);
                })) miningStatePending=false;
            }
            // A returning character resumes inside the station, with the server's original clock.
            if(JobRunning && !stationWindow.Docked && !stationWindow.EntryBusy && !extractionRequestPending &&
                !DLWOnlineWorldRuntime.IsObservingContract && playerController!=null)
            {
                var target=meteorNodes.Find(node=>node.State.NodeId==miningJob.nodeId);
                if(target!=null) OpenMeteorWindow(target);
            }
        }
        private void ApplyMiningState(DLWOnlineWorldRuntime.IceMiningResponse response)
        {
            if(response==null || response.characterId!=DLWOnlineCharacterRosterService.ActiveCharacterId) return;
            miningStateKnown=true;
            if(miningJob!=null && response.miningJob!=null && response.miningJob.revision<miningJob.revision) return;
            miningJob=response.miningJob;
            if(DateTimeOffset.TryParse(response.serverTime,out var stamp)) miningServerMs=stamp.ToUnixTimeMilliseconds();
            else miningServerMs=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            miningReceivedAt=Time.unscaledTime;
            ApplyStationStorage(response.stationStorage);
            extracting=JobHere && stationWindow.Docked;
            autoExtraction=JobHere && miningJob.repeat;
            if(extracting) activeExtractionSeconds=(float)((miningJob.nextCycleUnixMs-miningJob.cycleStartedUnixMs)/1000d);
            lastProgressPercent=-1;
            RefreshInteractionText();
        }
        private void BeginExtraction()
        {
            if(!CanMine) { stationWindow.OpenTraining(); return; }
            SendMiningCommand(JobHere ? "stop" : "start",false);
        }
        private void SendMiningCommand(string operation,bool repeat,bool exitAfter=false)
        {
            if(extractionRequestPending || miningStatePending || storageRequestPending || salePending ||
                activeMeteor==null || !stationWindow.Docked || !miningStateKnown) return;
            if(operation=="start" && (!CanMine || stationStorage==null || stationStorage.amount>=stationStorage.Capacity)) return;
            string character=DLWOnlineCharacterRosterService.ActiveCharacterId;
            int generation=storageGeneration, miningEpoch=miningGeneration;
            extractionRequestPending=true;
            bool sent=DLWOnlineWorldRuntime.TryIceMining(operation,activeMeteor.State.NodeId,miningJob?.jobId,repeat,response=> {
                if(this==null || miningEpoch!=miningGeneration || character!=DLWOnlineCharacterRosterService.ActiveCharacterId) return;
                extractionRequestPending=false;
                nextMiningRead=0;
                if(generation!=storageGeneration) return;
                if(response==null)
                {
                    miningStateKnown=false;
                    storageMessage="НЕТ ПОДТВЕРЖДЕНИЯ · ПРОВЕРЯЕМ СОСТОЯНИЕ";
                }
                else
                {
                    ApplyMiningState(response);
                    storageMessage=JobHere ? "ДОБЫЧА ПРОДОЛЖИТСЯ ПОСЛЕ ВЫХОДА ИЗ ИГРЫ" : "ДОБЫЧА ОСТАНОВЛЕНА";
                    if(exitAfter && !JobHere) CloseMeteorWindow();
                }
                RefreshInteractionText();
            });
            if(!sent) { extractionRequestPending=false; nextMiningRead=0; }
            RefreshInteractionText();
        }

        private void UpdateExtractionParticles(float progress)
        {
            Vector2 center = activeMeteor != null ? activeMeteor.Root.anchoredPosition : Vector2.zero;
            for (int i = 0; i < extractionParticles.Length; i++)
            {
                float phase = progress * 7f + i * 0.71f;
                float radius = 160f + (i % 5) * 36f + progress * 90f;
                extractionParticles[i].anchoredPosition = center + new Vector2(Mathf.Cos(phase) * radius, Mathf.Sin(phase * 1.23f) * radius * 0.55f);
                Color color = extractionParticleImages[i].color;
                color.a = Mathf.Sin(progress * Mathf.PI) * (0.38f + (i % 3) * 0.12f);
                extractionParticleImages[i].color = color;
            }
        }

        private void SetParticlesVisible(bool visible)
        {
            for (int i = 0; i < extractionParticleImages.Length; i++)
            {
                if (extractionParticleImages[i] == null)
                    continue;
                Color color = extractionParticleImages[i].color;
                color.a = visible ? Mathf.Max(0.18f, color.a) : 0f;
                extractionParticleImages[i].color = color;
            }
        }

        private DLWIceMeteorNode FindNearestMeteor()
        {
            if (playerCapsule == null)
                return null;
            DLWIceMeteorNode nearest = null;
            float nearestDistance = InteractionRadius;
            for (int i = 0; i < meteorNodes.Count; i++)
            {
                DLWIceMeteorNode node = meteorNodes[i];
                float distance = Vector2.Distance(playerCapsule.anchoredPosition, node.Root.anchoredPosition);
                if (distance <= nearestDistance)
                {
                    nearest = node;
                    nearestDistance = distance;
                }
            }
            return nearest;
        }

        private void RefreshInteractionText()
        {
            if(nodeStatusText==null || activeMeteor==null) return;
            interactionTitle.text=activeMeteor.DisplayName;
            interactionTitle.color=activeMeteor.Accent;
            float baseSeconds=ExtractionSeconds;
            float duration=extracting ? activeExtractionSeconds : DLWCharacterEfficiencyService.ExtractionDuration(baseSeconds);
            float penalty=Mathf.Max(0,duration-baseSeconds);
            yieldText.text="+"+activeMeteor.ExtractionAmount;
            cycleText.text=duration.ToString("0.0")+" с";
            penaltyIcon.gameObject.SetActive(penalty>.05f);
            penaltyBracket.gameObject.SetActive(penalty>.05f);
            penaltyText.text=penalty>.05f ? "+"+penalty.ToString("0.0")+" с)" : "";
            if(penalty>.05f)
            {
                penaltyIcon=DLWPhoneHudStyle.Icon(stationWindow.Content,DLWCharacterEfficiencyService.MoodIcon,Gold,28f,0f,"CyclePenaltyIcon");
                DLWMarketUi.SetAnchors(penaltyIcon.rectTransform,new Vector2(.045f,.43f),new Vector2(.09f,.53f));
            }
            bool ready=stationStorage!=null && stationStorage.characterId==DLWOnlineCharacterRosterService.ActiveCharacterId;
            bool busy=extractionRequestPending || storageRequestPending;
            bool buyerPresent=BuyerAvailable(false);
            buyerIcon.color=buyerPresent ? new Color(.25f,1f,.55f,1f) : Color.gray;
            sellButton.interactable=BuyerAvailable() && ready && stationStorage.amount>0 && !salePending && !storageRequestPending && !extractionRequestPending;
            autoSellButton.interactable=stationWindow.Docked;
            autoSellButton.image.color=autoSell ? new Color(.25f,1f,.65f,1f) : Color.white;
            if(!extracting && !extractionRequestPending)
            {
                progressText.text=ready ? (stationStorage.amount>=stationStorage.Capacity ? "ХРАНИЛИЩЕ ЗАПОЛНЕНО" : "ГОТОВО") : "ПОДКЛЮЧЕНИЕ К ХРАНИЛИЩУ";
                extractionFill.rectTransform.anchorMax=new Vector2(0,1);
            }
            actionButton.interactable=!busy && !miningStatePending && miningStateKnown && stationWindow.Docked && (JobHere || !CanMine || (ready && stationStorage.amount<stationStorage.Capacity));
            actionButtonText.text=extractionRequestPending ? "СВЯЗЬ…" : JobHere ? "СТОП" : CanMine ? (isAgrarian ? "СОБРАТЬ" : "ДОБЫТЬ") : "ДОПУСК";
            autoButton.interactable=!busy && !miningStatePending && miningStateKnown && CanMine && ready && stationWindow.Docked && (JobHere || stationStorage.amount<stationStorage.Capacity);
            autoButton.image.color=autoExtraction ? new Color(.25f,1f,.65f,1f) : Color.white;
            withdrawButton.interactable=ready && !busy && !salePending && stationStorage.amount>0;
            reloadStorageButton.interactable=!busy && !salePending;
            storageStatus.text=storageMessage+ (ready ? "\n"+stationStorage.amount+" / "+stationStorage.Capacity+" · 12 СЛОТОВ" : "");
            string iconPath=isCarbon ? DLWCarbonResourcePresentation.IconPath(activeMeteor.State.ResourceId) : isAgrarian ? "DynastyLegacy/dlw_icon_"+activeMeteor.State.ResourceId+"_v1" : isOre ? DLWResourceBeltEcosystemController.ResourceIconPath(activeMeteor.State.ResourceId) : activeMeteor.State.ResourceId==DLWSalvageInventoryState.WaterIceResourceId ? "DynastyLegacy/dlw_icon_raw_water_ice_manual_v10" :
                activeMeteor.State.ResourceId==DLWSalvageInventoryState.GasClathrateIceResourceId ? "DynastyLegacy/dlw_icon_raw_clathrate_ice_manual_v05" : "DynastyLegacy/dlw_icon_raw_ammonia_ice_manual_v19";
            Sprite icon=global::DownloadedResources.Load<Sprite>(iconPath);
            for(int i=0;i<storageAmounts.Length;i++)
            {
                int count=ready ? Mathf.Clamp(stationStorage.amount-i*stationStorage.stackLimit,0,stationStorage.stackLimit) : 0;
                storageAmounts[i].text=count>0?count.ToString():"";
                storageIcons[i].sprite=icon;
                storageIcons[i].enabled=count>0;
            }
        }

        private bool BuyerAvailable(bool requireSpace=true)
        {
            return stationWindow!=null && stationWindow.Docked && activeMeteor!=null &&
                DLWOnlineWorldRuntime.HasFreshServerSnapshot && DLWOnlineMerchantBuyerRegistry.All.TryGetValue(isCarbon ? 7004 : isAgrarian ? 7003 : isOre ? 7001 : 7002,out var buyer) &&
                buyer.LocationId==(isCarbon ? "19" : isAgrarian ? "33" : isOre ? "16" : "31") && buyer.RouteStage=="station_inside" && buyer.StationObjectId==activeMeteor.Root.name &&
                buyer.RouteEndsUnix>DLWImperialWorldClock.UtcNowSeconds && (!requireSpace || buyer.CargoWeight<buyer.CargoCapacity);
        }

        private void SellStationStock()
        {
            if(salePending || storageRequestPending || extractionRequestPending || stationStorage==null || stationStorage.amount<=0 || !BuyerAvailable()) return;
            int generation=storageGeneration;
            salePending=true; nextAutoSale=Time.unscaledTime+1f;
            bool started=DLWOnlineWorldRuntime.TrySellIceStation(activeMeteor.State.NodeId,stationStorage.amount,(ok,snapshot,sold,paid)=>{
                if(this==null) return;
                salePending=false;
                if(generation!=storageGeneration) return;
                if(ok) ApplyStationStorage(snapshot); else autoSell=false;
                storageMessage=ok ? "ПРОДАНО "+sold+" · +"+paid.ToString("0.###")+" SOL" : "ПРОДАЖА НЕ ПОДТВЕРЖДЕНА · ПОВТОРИТЕ";
                nextAutoSale=Time.unscaledTime+1f;
                RefreshInteractionText();
            });
            if(!started) { salePending=false; autoSell=false; storageMessage="ПРОДАЖА ЗАНЯТА · ПОВТОРИТЕ"; }
            RefreshInteractionText();
        }

        private void OnDestroy()
        {
            stationWindow?.CancelEntry();
            interactionWindowOpen = false;
            extractionRequestPending = false;
            for (int i = 0; i < meteorNodes.Count; i++)
                DLWIceOnlineMeteorRegistry.Unbind(meteorNodes[i]);
            meteorNodes.Clear();
        }

        private static string FormatTime(int seconds)
        {
            int safe = Mathf.Max(0, seconds);
            return (safe / 60).ToString("00") + ":" + (safe % 60).ToString("00");
        }

        private static RectTransform CreateWorldRoot(Transform parent, string name, Vector2 position, Vector2 size)
        {
            RectTransform root = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = position;
            root.sizeDelta = size;
            return root;
        }

        private static Image CreateSprite(Transform parent, string name, Sprite sprite, Vector2 size, Color color)
        {
            Image image = CreateImage(parent, name, color);
            image.sprite = sprite;
            image.preserveAspect = true;
            SetCentered(image.rectTransform, size, Vector2.zero);
            image.raycastTarget = false;
            return image;
        }

        private static Image CreatePanel(Transform parent, string name, Color color, Color outlineColor)
        {
            Image image = CreateImage(parent, name, color);
            Outline outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = outlineColor;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            DLWPhoneHudStyle.LegacyPanel(image); return image;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            imageObject.transform.SetParent(parent, false);
            Image image = imageObject.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size, FontStyles style, TextAlignmentOptions alignment)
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

        private static Button CreateButton(Transform parent, string name, string label, Color background, Color foreground,
            UnityEngine.Events.UnityAction action, float fontSize)
        {
            Image image = CreatePanel(parent, name, background, new Color(foreground.r, foreground.g, foreground.b, 0.72f));
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            TMP_Text text = CreateText(image.rectTransform, "Label", label, fontSize, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, new Vector2(8f, 4f), new Vector2(-8f, -4f));
            text.color = foreground;
            DLWPhoneHudStyle.LegacyButton(button); return button;
        }

        private static void SetCentered(RectTransform rect, Vector2 size, Vector2 position)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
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

    internal sealed class DLWIceMeteorNode
    {
        private Button prompt;

        internal DLWResourceNodeState State { get; }
        internal DLWResourceNodeService Service { get; }
        internal RectTransform Root { get; }
        internal string DisplayName { get; }
        internal string Description { get; }
        internal int ExtractionAmount { get; }
        internal Color Accent { get; }
        internal bool WasAvailable { get; private set; }

        internal DLWIceMeteorNode(DLWResourceNodeState state, DLWResourceNodeService service, RectTransform root,
            string displayName, string description, int extractionAmount, Color accent)
        {
            State = state;
            Service = service;
            Root = root;
            DisplayName = displayName;
            Description = description;
            ExtractionAmount = Mathf.Max(1, extractionAmount);
            Accent = accent;
        }

        internal void BindPrompt(Button value)
        {
            prompt = value;
        }

        internal void SetPromptVisible(bool visible)
        {
            if (prompt == null)
                return;
            prompt.gameObject.SetActive(visible);
            if (!visible || Root == null)
                return;
            // Иконка станции остаётся горизонтальной при вращении родителя.
            prompt.transform.localRotation = Quaternion.Inverse(Root.localRotation);
        }

        internal void ApplyAvailability(bool respawnAtNewPoint)
        {
            bool available = State != null && State.IsAvailable;
            // Stock depletion never hides, moves, or disables the source station.
            if (!available)
                SetPromptVisible(false);
            WasAvailable = available;
        }

        internal void ApplyServerSnapshot(int remainingAmount, long depletedUntilUnix, long revision,
            Vector2 position, Vector2 velocity, float angle, float angularVelocity, long lastMovementUnix,
            int authoritativeSpawnIndex)
        {
            bool wasAvailable = State != null && State.IsAvailable;
            Service?.ApplyServerSnapshot(remainingAmount, depletedUntilUnix, revision);
            // Legacy meteor movement fields are retained in the network contract only.
            bool respawned = !wasAvailable && State != null && State.IsAvailable;
            ApplyAvailability(false);
            if (respawned)
                WasAvailable = true;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWIceObjectDrift : MonoBehaviour
    {
        // Infrastructure is stationary in every sector. Keep the existing setup API
        // and canonical origin for saved transforms and multi-step editor undo.
        private RectTransform rect;
        private Vector2 origin;

        private void Awake() => CaptureOrigin();

        private void CaptureOrigin()
        {
            rect = transform as RectTransform;
            origin = rect != null ? rect.anchoredPosition : Vector2.zero;
            enabled = false;
        }

        internal void Configure(Vector2 movementOrigin, RectTransform visual, float movementAmplitude,
            float movementSpeed, float degreesPerSecond, float movementPhase) => Rebase(movementOrigin);

        internal Vector2 MovementOrigin => origin;

        internal void Rebase(Vector2 newOrigin)
        {
            if (rect == null) rect = transform as RectTransform;
            origin = newOrigin;
            if (rect != null) rect.anchoredPosition = newOrigin;
            enabled = false;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWFloatingIceFragment : MonoBehaviour
    {
        private const float ServerMinimumX = -5350f;
        private const float ServerMaximumX = 5350f;
        private const float ServerMinimumY = -2750f;
        private const float ServerMaximumY = 2750f;
        private RectTransform root;
        private Vector2 velocity;
        private float angularSpeed;
        private float phase;
        private float collisionRadius;
        private bool hasServerPose;
        private Vector2 serverPosition;
        private Vector2 serverVelocity;
        private float serverAngle;
        private float serverAngularVelocity;
        private long serverMovementUnix;

        internal void Configure(Vector2 initialVelocity, float degreesPerSecond, float movementPhase, float obstacleRadius)
        {
            root = transform as RectTransform;
            velocity = initialVelocity;
            angularSpeed = degreesPerSecond;
            phase = movementPhase;
            collisionRadius = Mathf.Max(1f, obstacleRadius);
        }

        internal void Teleport(Vector2 position)
        {
            if (root == null)
                root = transform as RectTransform;
            if (root != null)
                root.anchoredPosition = position;
        }

        internal void ApplyServerPose(Vector2 position, Vector2 authoritativeVelocity, float angle,
            float authoritativeAngularVelocity, long lastMovementUnix)
        {
            serverPosition = position;
            serverVelocity = Vector2.ClampMagnitude(authoritativeVelocity, 100f);
            serverAngle = angle;
            serverAngularVelocity = Mathf.Clamp(authoritativeAngularVelocity, -30f, 30f);
            serverMovementUnix = Math.Max(0L, lastMovementUnix);
            if (!hasServerPose && root != null)
            {
                root.anchoredPosition = position;
                root.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
            hasServerPose = true;
        }

        private void Update()
        {
            if (root == null)
                return;

            if (DLWOnlineWorldRuntime.CanUseServerWorld && hasServerPose)
            {
                float sinceServerTick = Mathf.Clamp(
                    (float)(DLWImperialWorldClock.UtcNowSeconds - serverMovementUnix), 0f, 1.25f);
                Vector2 predicted = new Vector2(
                    PredictReflectedCoordinate(serverPosition.x, serverVelocity.x, sinceServerTick,
                        ServerMinimumX, ServerMaximumX),
                    PredictReflectedCoordinate(serverPosition.y, serverVelocity.y, sinceServerTick,
                        ServerMinimumY, ServerMaximumY));
                float response = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 12f);
                root.anchoredPosition = Vector2.Lerp(root.anchoredPosition, predicted, response);
                float predictedAngle = serverAngle + serverAngularVelocity * sinceServerTick;
                float angle = Mathf.LerpAngle(root.localEulerAngles.z, predictedAngle, response);
                root.localRotation = Quaternion.Euler(0f, 0f, angle);
                return;
            }

            float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float time = Time.unscaledTime;
            Vector2 microDrift = new Vector2(
                Mathf.Cos(time * 0.17f + phase),
                Mathf.Sin(time * 0.13f + phase * 1.31f)) * 3.2f;
            velocity = Vector2.ClampMagnitude(velocity + microDrift * deltaTime, 72f);

            Vector2 position = root.anchoredPosition + velocity * deltaTime;
            Vector2 bounds = DLWOrbitalSceneLayout.PlayerTravelHalfSize - new Vector2(collisionRadius + 170f, collisionRadius + 170f);
            if (position.x < -bounds.x)
            {
                position.x = -bounds.x;
                velocity.x = Mathf.Abs(velocity.x);
            }
            else if (position.x > bounds.x)
            {
                position.x = bounds.x;
                velocity.x = -Mathf.Abs(velocity.x);
            }
            if (position.y < -bounds.y)
            {
                position.y = -bounds.y;
                velocity.y = Mathf.Abs(velocity.y);
            }
            else if (position.y > bounds.y)
            {
                position.y = bounds.y;
                velocity.y = -Mathf.Abs(velocity.y);
            }

            root.anchoredPosition = position;
            root.localRotation *= Quaternion.Euler(0f, 0f, angularSpeed * deltaTime);
        }

        private static float PredictReflectedCoordinate(float position, float speed, float elapsed,
            float minimum, float maximum)
        {
            float width = maximum - minimum;
            if (width <= 0f) return minimum;
            float period = width * 2f;
            float phase = Mathf.Repeat(position - minimum + speed * elapsed, period);
            if (phase > width) phase = period - phase;
            return minimum + phase;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWBeaconPulse : MonoBehaviour
    {
        private Image signal;
        private float phase;

        internal void Configure(Image target, float pulsePhase)
        {
            signal = target;
            phase = pulsePhase;
        }

        private void Update()
        {
            if (signal == null)
                return;
            float wave = (Mathf.Sin(Time.unscaledTime * 2.2f + phase) + 1f) * 0.5f;
            Color color = signal.color;
            color.a = 0.28f + wave * 0.62f;
            signal.color = color;
            signal.rectTransform.localScale = Vector3.one * (0.88f + wave * 0.18f);
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWIceServiceTrafficController : MonoBehaviour
    {
        private const string HarvesterSpritePath = "DynastyLegacy/dlw_env_cryo_ice_harvester_v3";
        private const string TankerSpritePath = "DynastyLegacy/dlw_env_cryo_tanker_v2";
        private const string WaterCarrierSpritePath = "DynastyLegacy/dlw_ice_water_transport_clean_v2";
        // Automatic ice collectors were removed from sector 31. The three raw-resource
        // tankers below own the visible station-to-refinery logistics chain.
        private const int CollectorCount = 0;
        private const int TankerCount = 3;
        private const int WaterCarrierShipId = 3107;
        private const float WaterCarrierLocalTransitSeconds = 18f;
        private static readonly Vector2 SouthTransitRingFallback = new Vector2(0f, -3270f);
        private static readonly Color EngineCyan = new Color(0.16f, 0.88f, 1f, 1f);
        private static readonly string[] RawResourceIds =
        {
            DLWSalvageInventoryState.WaterIceResourceId,
            DLWSalvageInventoryState.GasClathrateIceResourceId,
            DLWSalvageInventoryState.AmmoniaCryoIceResourceId
        };

        private readonly List<DLWOrbitalObstacle> navigationObstacles = new List<DLWOrbitalObstacle>(24);
        private readonly DLWAgrarianCargoAgentModel[] collectorModels = new DLWAgrarianCargoAgentModel[CollectorCount];
        private readonly DLWAgrarianCargoShipEntity[] collectorEntities = new DLWAgrarianCargoShipEntity[CollectorCount];
        private readonly DLWResourceLogisticsShipModel[] tankerModels = new DLWResourceLogisticsShipModel[TankerCount];
        private readonly DLWResourceLogisticsShipEntity[] tankerEntities = new DLWResourceLogisticsShipEntity[TankerCount];
        private readonly Vector2[] collectorDocks = new Vector2[6];
        private readonly Vector2[] tankerDocks = new Vector2[6];
        private readonly TMP_Text[] tankerStatus = new TMP_Text[TankerCount];
        private readonly DLWResourceShipCargo carrierCargo = new DLWResourceShipCargo(8, 12000);
        private RectTransform worldRoot;
        private RectTransform safeAreaRoot;
        private RectTransform[] meteors;
        private RectTransform[] stations;
        private RectTransform refinery;
        private RectTransform carrierRoot;
        private DLWIceWaterCarrierEntity carrierEntity;
        private TMP_Text carrierStatus;
        private DLWIceProductionService production;
        private float carrierReturnProgress;
        private float carrierLoadingRemaining;
        private float carrierDepartureProgress;
        private string carrierLoadingShipmentId = string.Empty;
        private bool built;

        internal void Configure(RectTransform orbitalWorld, RectTransform uiRoot, RectTransform[] resourceMeteors,
            RectTransform[] imperialStations, RectTransform processingStation, DLWIceProductionService productionService)
        {
            worldRoot = orbitalWorld;
            safeAreaRoot = uiRoot;
            meteors = resourceMeteors;
            stations = imperialStations;
            refinery = processingStation;
            production = productionService;
            Build();
        }

        private void Build()
        {
            Sprite harvesterSprite = global::DownloadedResources.Load<Sprite>(HarvesterSpritePath);
            Sprite tankerSprite = global::DownloadedResources.Load<Sprite>(TankerSpritePath);
            Sprite waterCarrierSprite = global::DownloadedResources.Load<Sprite>(WaterCarrierSpritePath);
            if (worldRoot == null || meteors == null || meteors.Length < 3 || stations == null || stations.Length < 3 ||
                refinery == null || production == null || (CollectorCount > 0 && harvesterSprite == null) || tankerSprite == null ||
                waterCarrierSprite == null)
            {
                Debug.LogError("[DynastyLegacy] Ice service traffic could not load its world references or sprites.");
                return;
            }

            navigationObstacles.Clear();
            navigationObstacles.AddRange(worldRoot.GetComponentsInChildren<DLWOrbitalObstacle>(true));
            UpdateDockingPoints();

            RectTransform trafficLayer = new GameObject("IceReservoirServiceTraffic", typeof(RectTransform)).GetComponent<RectTransform>();
            trafficLayer.SetParent(worldRoot, false);
            Stretch(trafficLayer);
            for (int i = 0; i < CollectorCount; i++)
            {
                int startDock = i * 2;
                int targetDock = startDock + 1;
                Vector2 start = collectorDocks[startDock] + new Vector2((i - 1) * 90f, -80f);
                Vector2 collisionHalfSize = new Vector2(60f, 86f);
                DLWAgrarianCargoAgentModel model = new DLWAgrarianCargoAgentModel();
                model.Configure(310 + i, start, targetDock, collisionHalfSize);
                model.ConfigureProcessorRoute(startDock, targetDock);
                collectorModels[i] = model;
                collectorEntities[i] = CreateShip(trafficLayer, harvesterSprite, model, i, true, collisionHalfSize);
            }

            for (int i = 0; i < TankerCount; i++)
            {
                Vector2 start = tankerDocks[i * 2] + new Vector2((i - 1) * 95f, 70f);
                DLWResourceLogisticsShipModel model = new DLWResourceLogisticsShipModel(
                    313 + i, false, RawResourceIds[i], start);
                model.JobState = DLWResourceShipJobState.Extracting;
                model.WorkSecondsRemaining = 2.2f + i * 0.45f;
                tankerModels[i] = model;
                tankerEntities[i] = CreateTankerShip(trafficLayer, tankerSprite, model, i);

                TMP_Text status = DLWMarketUi.CreateText(trafficLayer, "WaterTankerStatus_" + (i + 1),
                    string.Empty, 11f, FontStyles.Bold, TextAlignmentOptions.Center);
                status.rectTransform.anchorMin = status.rectTransform.anchorMax = status.rectTransform.pivot =
                    new Vector2(0.5f, 0.5f);
                status.rectTransform.sizeDelta = new Vector2(470f, 38f);
                status.color = new Color(0.62f, 0.92f, 1f, 0.94f);
                status.gameObject.AddComponent<DLWHiveLabelFollower>().Configure(
                    tankerEntities[i].transform as RectTransform, new Vector2(0f, -112f));
                tankerStatus[i] = status;
            }
            carrierRoot = CreateWaterCarrier(trafficLayer, waterCarrierSprite);
            carrierEntity = carrierRoot.GetComponent<DLWIceWaterCarrierEntity>();
            carrierStatus = DLWMarketUi.CreateText(trafficLayer, "WaterCarrierStatus", string.Empty, 12f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            carrierStatus.rectTransform.anchorMin = carrierStatus.rectTransform.anchorMax = carrierStatus.rectTransform.pivot =
                new Vector2(0.5f, 0.5f);
            carrierStatus.rectTransform.sizeDelta = new Vector2(520f, 42f);
            carrierStatus.color = new Color(0.96f, 0.7f, 0.22f, 1f);
            carrierStatus.gameObject.AddComponent<DLWHiveLabelFollower>().Configure(carrierRoot, new Vector2(0f, -185f));
            trafficLayer.SetAsLastSibling();
            DLWPlayerCapsuleController player = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (player != null)
            {
                player.transform.SetAsLastSibling();
                player.RefreshObstacles();
            }
            built = true;
        }

        private void Update()
        {
            if (!built)
                return;
            float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            production.Tick();
            UpdateDockingPoints();
            for (int i = 0; i < collectorModels.Length; i++)
                collectorModels[i]?.Tick(deltaTime, collectorDocks, navigationObstacles, collectorModels);
            for (int i = 0; i < tankerModels.Length; i++)
                TickTanker(i, deltaTime);
            RefreshTankerStatus();
            UpdateWaterCarrier(deltaTime);
            for (int i = 0; i < collectorEntities.Length; i++)
                collectorEntities[i]?.RefreshVisual(deltaTime);
            for (int i = 0; i < tankerEntities.Length; i++)
                tankerEntities[i]?.RefreshVisual(deltaTime);
        }

        private void TickTanker(int index, float deltaTime)
        {
            DLWResourceLogisticsShipModel model = tankerModels[index];
            if (model == null)
                return;
            string resourceId = RawResourceIds[index];
            Vector2 sourceDock = tankerDocks[index * 2];
            Vector2 processorDock = tankerDocks[index * 2 + 1];
            if (DLWOnlineWorldRuntime.CanUseServerWorld)
            {
                if (DLWOnlineIceTankerRuntime.TryGet(model.ShipId, out DLWOnlineIceTankerSnapshot serverState))
                    ApplyOnlineTanker(model, serverState, sourceDock, processorDock);
                return;
            }
            if (model.IsDestroyed)
            {
                model.Tick(deltaTime, false, Vector2.zero, navigationObstacles, tankerModels);
                return;
            }

            switch (model.JobState)
            {
                case DLWResourceShipJobState.Extracting:
                    model.Tick(deltaTime, false, Vector2.zero, navigationObstacles, tankerModels);
                    model.WorkSecondsRemaining -= deltaTime;
                    if (model.WorkSecondsRemaining > 0f)
                        return;
                    int free = DLWIceProductionService.InputCapacityPerResource - production.GetInput(resourceId);
                    int loaded = model.Cargo.Add(resourceId,
                        Mathf.Min(DLWSalvageInventoryState.StackCapacity, Mathf.Max(0, free)));
                    if (loaded <= 0)
                    {
                        model.WorkSecondsRemaining = 1.5f;
                        return;
                    }
                    model.JobState = DLWResourceShipJobState.ToRefinery;
                    break;
                case DLWResourceShipJobState.ToRefinery:
                    if (model.Tick(deltaTime, true, processorDock, navigationObstacles, tankerModels))
                    {
                        model.JobState = DLWResourceShipJobState.Unloading;
                        model.WorkSecondsRemaining = 2.4f;
                    }
                    break;
                case DLWResourceShipJobState.Unloading:
                    model.Tick(deltaTime, false, Vector2.zero, navigationObstacles, tankerModels);
                    model.WorkSecondsRemaining -= deltaTime;
                    if (model.WorkSecondsRemaining > 0f)
                        return;
                    int cargoAmount = model.Cargo.GetAmount(resourceId);
                    int delivered = production.DeliverRaw(resourceId, cargoAmount);
                    model.Cargo.Take(resourceId, delivered);
                    if (model.Cargo.GetAmount(resourceId) > 0)
                    {
                        model.WorkSecondsRemaining = 1.5f;
                        return;
                    }
                    model.JobState = DLWResourceShipJobState.ReturningToSource;
                    break;
                case DLWResourceShipJobState.ReturningToSource:
                    if (model.Tick(deltaTime, true, sourceDock, navigationObstacles, tankerModels))
                    {
                        model.JobState = DLWResourceShipJobState.Extracting;
                        model.WorkSecondsRemaining = 2.8f + index * 0.4f;
                    }
                    break;
            }
        }

        private static void ApplyOnlineTanker(DLWResourceLogisticsShipModel model,
            DLWOnlineIceTankerSnapshot serverState, Vector2 sourceDock, Vector2 processorDock)
        {
            string stage = serverState.RouteStage ?? string.Empty;
            double duration = Math.Max(1d, serverState.RouteEndsUnix - serverState.RouteStartedUnix);
            float progress = serverState.RouteEndsUnix <= 0L ? 0f : Mathf.Clamp01(
                (float)((DLWImperialWorldClock.UtcNowSeconds - serverState.RouteStartedUnix) / duration));
            progress = progress * progress * (3f - 2f * progress);
            Vector2 position;
            Vector2 direction;
            bool moving;
            if (stage == "delivering_refinery")
            {
                position = Vector2.Lerp(sourceDock, processorDock, progress);
                direction = processorDock - sourceDock;
                moving = true;
                model.JobState = DLWResourceShipJobState.ToRefinery;
            }
            else if (stage == "returning_source")
            {
                position = Vector2.Lerp(processorDock, sourceDock, progress);
                direction = sourceDock - processorDock;
                moving = true;
                model.JobState = DLWResourceShipJobState.ReturningToSource;
            }
            else if (stage == "unloading_refinery")
            {
                position = processorDock;
                direction = sourceDock - processorDock;
                moving = false;
                model.JobState = DLWResourceShipJobState.Unloading;
            }
            else
            {
                position = sourceDock;
                direction = processorDock - sourceDock;
                moving = stage == "departing_source";
                model.JobState = DLWResourceShipJobState.Extracting;
            }
            model.ApplyServerState(position, direction, serverState.Health, serverState.CargoResourceId,
                serverState.CargoAmount, moving);
        }

        private void RefreshTankerStatus()
        {
            for (int i = 0; i < TankerCount; i++)
            {
                if (tankerStatus[i] == null)
                    continue;
                DLWResourceLogisticsShipModel model = tankerModels[i];
                if (model == null)
                    continue;
                if (DLWOnlineWorldRuntime.CanUseServerWorld &&
                    !DLWOnlineIceTankerRuntime.TryGet(model.ShipId, out _))
                {
                    tankerStatus[i].color = new Color(1f, 0.68f, 0.2f, 1f);
                    tankerStatus[i].text = "ОЖИДАНИЕ СЕРВЕРНОГО СОСТОЯНИЯ";
                    continue;
                }
                DLWResourceShipCargo cargo = model.Cargo;
                if (model.IsDestroyed)
                {
                    tankerStatus[i].color = new Color(1f, 0.34f, 0.2f, 1f);
                    tankerStatus[i].text = "КОРПУС ВЫВЕДЕН ИЗ СТРОЯ  ·  ТРЮМ " + cargo.TotalAmount;
                    continue;
                }
                tankerStatus[i].color = new Color(0.62f, 0.92f, 1f, 0.94f);
                string state = model.JobState == DLWResourceShipJobState.Extracting ? "ПОГРУЗКА У СТАНЦИИ" :
                    model.JobState == DLWResourceShipJobState.ToRefinery ? "РЕЙС К СТАНЦИИ ОБСЛУЖИВАНИЯ" :
                    model.JobState == DLWResourceShipJobState.Unloading ? "РАЗГРУЗКА СЫРЬЯ" :
                    "ВОЗВРАТ ЗА СЫРЬЁМ";
                tankerStatus[i].text = state + "  ·  ТРЮМ " + cargo.OccupiedSlots + "/" + cargo.SlotCount +
                    "  ·  ГРУЗ " + cargo.TotalAmount + "  ·  HP " + Mathf.CeilToInt(model.Health) + "/" +
                    Mathf.CeilToInt(model.MaximumHealth);
            }
        }

        private void UpdateWaterCarrier(float deltaTime)
        {
            if (carrierRoot == null || production == null)
                return;
            if (carrierEntity != null && carrierEntity.IsDestroyed)
            {
                carrierRoot.gameObject.SetActive(true);
                carrierRoot.anchoredPosition = refinery.anchoredPosition + new Vector2(0f, -820f);
                if (carrierStatus != null)
                {
                    carrierStatus.gameObject.SetActive(true);
                    carrierStatus.color = new Color(1f, 0.34f, 0.2f, 1f);
                    carrierStatus.text = "ВОДНЫЙ ТРАНСПОРТ ВЫВЕДЕН ИЗ СТРОЯ  ·  РЕЙС ОСТАНОВЛЕН";
                }
                return;
            }
            if (carrierStatus != null)
                carrierStatus.color = new Color(0.96f, 0.7f, 0.22f, 1f);
            if (DLWOnlineWorldRuntime.CanUseServerWorld && DLWOnlineIceCargoRuntime.HasServerState)
            {
                UpdateOnlineWaterCarrier();
                return;
            }
            DLWIceShipmentRouteStage stage = production.ShipmentRouteStage;
            Vector2 dock = refinery.anchoredPosition + new Vector2(0f, -820f);
            if (stage == DLWIceShipmentRouteStage.ReturnIceReservoir31)
            {
                carrierRoot.gameObject.SetActive(true);
                if (carrierStatus != null)
                {
                    carrierStatus.gameObject.SetActive(true);
                    carrierStatus.text = "ВОЗВРАТ В БЕЛОЕ БЕЗМОЛВИЕ";
                }
                carrierReturnProgress = Mathf.Clamp01(carrierReturnProgress +
                    deltaTime / WaterCarrierLocalTransitSeconds);
                float smooth = carrierReturnProgress * carrierReturnProgress * (3f - 2f * carrierReturnProgress);
                carrierRoot.anchoredPosition = Vector2.Lerp(ResolveSouthTransitRingPosition(), dock, smooth);
                carrierRoot.localRotation = Quaternion.identity;
                if (carrierReturnProgress >= 1f)
                {
                    production.CompleteShipmentReturn(WaterCarrierShipId);
                    carrierCargo.Clear();
                    carrierLoadingShipmentId = string.Empty;
                    carrierLoadingRemaining = 0f;
                    carrierDepartureProgress = 0f;
                }
                return;
            }

            carrierReturnProgress = 0f;
            if (stage != DLWIceShipmentRouteStage.None)
            {
                carrierRoot.gameObject.SetActive(false);
                if (carrierStatus != null)
                    carrierStatus.gameObject.SetActive(false);
                return;
            }

            carrierRoot.gameObject.SetActive(true);
            if (carrierStatus != null)
                carrierStatus.gameObject.SetActive(true);
            if (!production.HasPendingShipment)
                production.TryCreateShipment(WaterCarrierShipId);
            if (!production.HasPendingShipment)
            {
                carrierRoot.anchoredPosition = dock;
                carrierRoot.localRotation = Quaternion.identity;
                if (carrierStatus != null)
                    carrierStatus.text = "ОЖИДАНИЕ ПАРТИИ  " + production.OutputTotal + "/" +
                        DLWIceProductionService.ShipmentThreshold;
                return;
            }

            if (!string.Equals(carrierLoadingShipmentId, production.State.pendingShipmentId,
                    System.StringComparison.Ordinal))
            {
                carrierLoadingShipmentId = production.State.pendingShipmentId;
                carrierLoadingRemaining = 5f;
                carrierDepartureProgress = 0f;
                carrierCargo.Clear();
                carrierCargo.Add(DLWSalvageInventoryState.PurifiedTechnicalWaterResourceId,
                    production.State.pendingPurifiedWater);
                carrierCargo.Add(DLWSalvageInventoryState.FuelGasConcentrateResourceId,
                    production.State.pendingFuelGasConcentrate);
                carrierCargo.Add(DLWSalvageInventoryState.AmmoniaRefrigerantResourceId,
                    production.State.pendingAmmoniaRefrigerant);
                carrierCargo.Add(DLWSalvageInventoryState.CompressedOxygenResourceId,
                    production.State.pendingCompressedOxygen);
            }

            if (carrierLoadingRemaining > 0f)
            {
                carrierRoot.anchoredPosition = dock;
                carrierRoot.localRotation = Quaternion.identity;
                carrierLoadingRemaining = Mathf.Max(0f, carrierLoadingRemaining - deltaTime);
                if (carrierStatus != null)
                    carrierStatus.text = "ПОГРУЗКА  ·  ТРЮМ " + carrierCargo.OccupiedSlots + "/" +
                        carrierCargo.SlotCount + " СЛ.  ·  " + carrierCargo.TotalAmount + "/" +
                        DLWIceProductionService.ShipmentCapacity;
                return;
            }

            carrierDepartureProgress = Mathf.Clamp01(carrierDepartureProgress +
                deltaTime / WaterCarrierLocalTransitSeconds);
            float departureSmooth = carrierDepartureProgress * carrierDepartureProgress *
                (3f - 2f * carrierDepartureProgress);
            carrierRoot.anchoredPosition = Vector2.Lerp(dock, ResolveSouthTransitRingPosition(), departureSmooth);
            carrierRoot.localRotation = Quaternion.Euler(0f, 0f, 180f);
            if (carrierStatus != null)
                carrierStatus.text = "РЕЙС 31 → " + DynastyOrbitCatalog.NorthGateDisplayName + "  ·  ТРЮМ " + carrierCargo.OccupiedSlots + "/" +
                    carrierCargo.SlotCount + "  ·  ГРУЗ " + carrierCargo.TotalAmount;
            if (carrierDepartureProgress >= 1f)
                production.BeginCrossSceneShipmentRoute(WaterCarrierShipId);
        }

        private void UpdateOnlineWaterCarrier()
        {
            string stage = DLWOnlineIceCargoRuntime.RouteStage;
            Vector2 dock = refinery.anchoredPosition + new Vector2(0f, -820f);
            bool loading = string.Equals(stage, "loading_ice_reservoir", System.StringComparison.Ordinal);
            bool departing = string.Equals(stage, "outbound_ice_ring", System.StringComparison.Ordinal);
            bool returning = string.Equals(stage, "return_ice_reservoir", System.StringComparison.Ordinal);
            bool waiting = string.Equals(stage, "waiting_ice_reservoir", System.StringComparison.Ordinal) ||
                string.IsNullOrEmpty(stage);
            bool visible = waiting || loading || departing || returning;
            carrierRoot.gameObject.SetActive(visible);
            if (carrierStatus != null)
                carrierStatus.gameObject.SetActive(visible);
            if (!visible)
                return;

            if (!string.Equals(carrierLoadingShipmentId, DLWOnlineIceCargoRuntime.ShipmentId,
                    System.StringComparison.Ordinal))
            {
                carrierLoadingShipmentId = DLWOnlineIceCargoRuntime.ShipmentId;
                carrierCargo.Clear();
                carrierCargo.Add(DLWSalvageInventoryState.WaterIceResourceId, DLWOnlineIceCargoRuntime.RawWaterIce);
                carrierCargo.Add(DLWSalvageInventoryState.GasClathrateIceResourceId, DLWOnlineIceCargoRuntime.RawClathrateIce);
                carrierCargo.Add(DLWSalvageInventoryState.AmmoniaCryoIceResourceId, DLWOnlineIceCargoRuntime.RawAmmoniaIce);
                carrierCargo.Add(DLWSalvageInventoryState.PurifiedTechnicalWaterResourceId,
                    DLWOnlineIceCargoRuntime.PurifiedWater);
                carrierCargo.Add(DLWSalvageInventoryState.FuelGasConcentrateResourceId,
                    DLWOnlineIceCargoRuntime.FuelGasConcentrate);
                carrierCargo.Add(DLWSalvageInventoryState.AmmoniaRefrigerantResourceId,
                    DLWOnlineIceCargoRuntime.AmmoniaRefrigerant);
                carrierCargo.Add(DLWSalvageInventoryState.CompressedOxygenResourceId,
                    DLWOnlineIceCargoRuntime.CompressedOxygen);
            }

            float progress = DLWOnlineIceCargoRuntime.Progress01;
            float smooth = progress * progress * (3f - 2f * progress);
            if (departing)
            {
                carrierRoot.anchoredPosition = Vector2.Lerp(dock, ResolveSouthTransitRingPosition(), smooth);
                carrierRoot.localRotation = Quaternion.Euler(0f, 0f, 180f);
                if (carrierStatus != null)
                    carrierStatus.text = "К КОЛЬЦУ 31 → " + DynastyOrbitCatalog.NorthGateDisplayName + "  ·  ГРУЗ " + carrierCargo.TotalAmount +
                        "  ·  " + Mathf.RoundToInt(progress * 100f) + "%";
                return;
            }
            if (returning)
            {
                carrierRoot.anchoredPosition = Vector2.Lerp(ResolveSouthTransitRingPosition(), dock, smooth);
                carrierRoot.localRotation = Quaternion.identity;
                if (carrierStatus != null)
                    carrierStatus.text = "ВОЗВРАТ ИЗ " + DynastyOrbitCatalog.NorthGateDisplayName + " → 31  ·  " +
                        Mathf.RoundToInt(progress * 100f) + "%";
                return;
            }

            carrierRoot.anchoredPosition = dock;
            carrierRoot.localRotation = Quaternion.identity;
            if (carrierStatus != null)
                carrierStatus.text = loading
                    ? "СЕРВЕРНАЯ ПОГРУЗКА  ·  ТРЮМ " + carrierCargo.OccupiedSlots + "/" +
                      carrierCargo.SlotCount + "  ·  ГРУЗ " + carrierCargo.TotalAmount
                    : "ОЖИДАНИЕ СЕРВЕРНОЙ ПАРТИИ  " + production.OutputTotal + "/" +
                      DLWIceProductionService.ShipmentThreshold;
        }

        private Vector2 ResolveSouthTransitRingPosition()
        {
            if (worldRoot != null)
            {
                RectTransform ring = worldRoot.Find("TransitTo_" + DynastyDistrictCatalog.GateScene) as RectTransform;
                if (ring != null)
                    return ring.anchoredPosition;
            }
            return SouthTransitRingFallback;
        }

        private void UpdateDockingPoints()
        {
            // Service craft circulate between two clear approach points at their source station.
            for (int i = 0; i < stations.Length; i++)
            {
                Vector2 center = stations[i].anchoredPosition;
                Vector2 inward = center.sqrMagnitude > 0.001f ? -center.normalized : Vector2.down;
                Vector2 side = new Vector2(-inward.y, inward.x);
                Vector2 dock = SourceStationDock(i);
                collectorDocks[i * 2] = dock + side * 260f;
                collectorDocks[i * 2 + 1] = dock - side * 260f;
            }
            for (int i = 0; i < TankerCount; i++)
            {
                tankerDocks[i * 2] = SourceStationDock(i);
                tankerDocks[i * 2 + 1] = RefineryDock((i - 1) * 420f);
            }
        }

        private Vector2 SourceStationDock(int stationIndex)
        {
            RectTransform station = stations[Mathf.Clamp(stationIndex, 0, stations.Length - 1)];
            Vector2 center = station.anchoredPosition;
            Vector2 inward = center.sqrMagnitude > 0.001f ? -center.normalized : Vector2.down;
            float clearance = Mathf.Max(station.sizeDelta.x, station.sizeDelta.y) * 0.42f + 230f;
            return center + inward * clearance;
        }

        private Vector2 RefineryDock(float lateralOffset)
        {
            Vector2 center = refinery.anchoredPosition;
            Vector2 inward = center.sqrMagnitude > 0.001f ? -center.normalized : Vector2.down;
            Vector2 side = new Vector2(-inward.y, inward.x);
            float clearance = Mathf.Max(refinery.sizeDelta.x, refinery.sizeDelta.y) * 0.42f + 300f;
            return center + inward * clearance + side * lateralOffset;
        }

        private static RectTransform CreateWaterCarrier(RectTransform parent, Sprite sprite)
        {
            RectTransform root = new GameObject("ImperialWaterResourceCarrier_3107", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(165f, 300f);
            Image body = CreateImage(root, "WaterCarrierBody", Color.white);
            body.sprite = sprite;
            body.preserveAspect = true;
            body.raycastTarget = false;
            Stretch(body.rectTransform);
            DLWImperialWaterIceV06Visual.TryCreate(root, body);
            DLWOrbitalObstacle obstacle = root.gameObject.AddComponent<DLWOrbitalObstacle>();
            obstacle.Configure(Vector2.zero, new Vector2(58f, 105f));
            root.gameObject.AddComponent<DLWIceWaterCarrierEntity>().Configure(
                WaterCarrierShipId, body, obstacle);
            return root;
        }

        private static DLWResourceLogisticsShipEntity CreateTankerShip(RectTransform parent, Sprite sprite,
            DLWResourceLogisticsShipModel model, int index)
        {
            RectTransform root = new GameObject("WaterTanker_" + (index + 1).ToString("00"),
                typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = model.Position;
            root.sizeDelta = new Vector2(196f, 116f);

            RectTransform trailRect = new GameObject("EngineTrail", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(DLWPatrolEngineTrailGraphic)).GetComponent<RectTransform>();
            trailRect.SetParent(root, false);
            trailRect.anchorMin = trailRect.anchorMax = new Vector2(0.5f, 0f);
            trailRect.pivot = new Vector2(0.5f, 1f);
            trailRect.anchoredPosition = new Vector2(0f, 8f);
            trailRect.sizeDelta = new Vector2(22f, 82f);
            DLWPatrolEngineTrailGraphic trail = trailRect.GetComponent<DLWPatrolEngineTrailGraphic>();
            trail.raycastTarget = false;
            trail.color = new Color(EngineCyan.r, EngineCyan.g, EngineCyan.b, 0f);

            Image body = CreateImage(root, "TankerBody", Color.white);
            body.sprite = sprite;
            body.preserveAspect = true;
            body.raycastTarget = false;
            Stretch(body.rectTransform);
            body.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f);

            DLWOrbitalObstacle obstacle = root.gameObject.AddComponent<DLWOrbitalObstacle>();
            obstacle.Configure(Vector2.zero, new Vector2(58f, 94f));
            DLWResourceLogisticsShipEntity entity = root.gameObject.AddComponent<DLWResourceLogisticsShipEntity>();
            entity.Configure(model, root, body, null, trail, obstacle);
            return entity;
        }

        private static DLWAgrarianCargoShipEntity CreateShip(RectTransform parent, Sprite sprite,
            DLWAgrarianCargoAgentModel model, int index, bool collector, Vector2 collisionHalfSize)
        {
            string role = collector ? "AutomaticIceCollector_" : "WaterTanker_";
            RectTransform root = new GameObject(role + (index + 1).ToString("00"), typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = model.Position;
            root.sizeDelta = collector ? new Vector2(178f, 122f) : new Vector2(196f, 116f);

            RectTransform trailRect = new GameObject("EngineTrail", typeof(RectTransform), typeof(CanvasRenderer), typeof(DLWPatrolEngineTrailGraphic)).GetComponent<RectTransform>();
            trailRect.SetParent(root, false);
            trailRect.anchorMin = new Vector2(0.5f, 0f);
            trailRect.anchorMax = new Vector2(0.5f, 0f);
            trailRect.pivot = new Vector2(0.5f, 1f);
            trailRect.anchoredPosition = new Vector2(0f, 8f);
            trailRect.sizeDelta = new Vector2(22f, 82f);
            DLWPatrolEngineTrailGraphic trail = trailRect.GetComponent<DLWPatrolEngineTrailGraphic>();
            trail.raycastTarget = false;
            trail.color = new Color(EngineCyan.r, EngineCyan.g, EngineCyan.b, 0f);

            Image body = CreateImage(root, collector ? "CollectorBody" : "TankerBody", Color.white);
            body.sprite = sprite;
            body.preserveAspect = true;
            body.raycastTarget = false;
            Stretch(body.rectTransform);
            body.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f);

            DLWOrbitalObstacle obstacle = root.gameObject.AddComponent<DLWOrbitalObstacle>();
            obstacle.Configure(Vector2.zero, collisionHalfSize);
            DLWAgrarianCargoShipEntity entity = root.gameObject.AddComponent<DLWAgrarianCargoShipEntity>();
            entity.Configure(model, root, body, trail, obstacle);
            return entity;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            imageObject.transform.SetParent(parent, false);
            Image image = imageObject.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }

    // Persistent combat identity for the heavy water carrier. Its route/cargo is owned by
    // DLWIceProductionService, while damage and collision remain on the real world NPC.
    [DisallowMultipleComponent]
    internal sealed class DLWIceWaterCarrierEntity : MonoBehaviour, IDLWCombatTarget
    {
        private const int CombatIdOffset = 33000;
        private int shipId;
        private Image body;
        private DLWOrbitalObstacle obstacle;
        private float damageFlash;

        public int CombatEntityId => CombatIdOffset + shipId;
        public float CurrentHealth => DLWAgrarianCargoRuntimeState.GetHealth(shipId);
        public float MaximumHealth => DLWAgrarianCargoRuntimeState.MaximumHealth;
        public bool IsDestroyed => CurrentHealth <= 0f;

        internal void Configure(int persistentShipId, Image shipBody, DLWOrbitalObstacle collisionObstacle)
        {
            shipId = persistentShipId;
            body = shipBody;
            obstacle = collisionObstacle;
            DLWAgrarianCargoRuntimeState.GetHealth(shipId);
            DLWCombatTargetRegistry.Register(this);
        }

        private void Update()
        {
            damageFlash = Mathf.MoveTowards(damageFlash, 0f, Time.unscaledDeltaTime * 2.8f);
            if (obstacle != null)
                obstacle.enabled = !IsDestroyed;
            if (body != null)
            {
                Color healthy = IsDestroyed ? new Color(0.34f, 0.36f, 0.34f, 0.58f) : Color.white;
                body.color = Color.Lerp(healthy, new Color(1f, 0.3f, 0.12f, 1f), damageFlash);
            }
        }

        public bool ApplyDamage(float amount)
        {
            if (amount <= 0f)
                return IsDestroyed;
            DLWAgrarianCargoRuntimeState.ApplyDamage(shipId, amount);
            damageFlash = 1f;
            if (obstacle != null)
                obstacle.enabled = !IsDestroyed;
            return IsDestroyed;
        }

        public void Repair(float amount)
        {
            if (amount <= 0f)
                return;
            DLWAgrarianCargoRuntimeState.Repair(shipId, amount);
            if (obstacle != null)
                obstacle.enabled = !IsDestroyed;
        }
    }
}
