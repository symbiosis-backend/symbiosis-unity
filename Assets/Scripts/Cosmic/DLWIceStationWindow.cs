using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal static class DLWIceStationLore
    {
        internal static string Name(string id)
        {
            if (id != null && id.StartsWith("CarbonStation_")) return DLWCarbonResourcePresentation.StationName(id);
            switch (id)
            {
                case "FarmlandsStation_01_FoodCrops": return "ПИЩЕВЫЕ КУЛЬТУРЫ";
                case "FarmlandsStation_02_MedicinalCrops": return "ЛЕКАРСТВЕННЫЕ КУЛЬТУРЫ";
                case "FarmlandsStation_03_TechnicalCrops": return "ТЕХНИЧЕСКИЕ КУЛЬТУРЫ";
                case "FarmlandsStation_04_ArchiveProcessor": return "ЖИТНИЦА";
                case "ResourceStation_04_Monolith": return "МОНОЛИТ";
                case "ResourceStation_03_Ferrum": return "ФЕРРУМ";
                case "ResourceStation_01_Lithos": return "ЛИТОС";
                case "ResourceStation_02_ArkOfAlloy": return "КОВЧЕГ СПЛАВА";
                case "ImperialWaterIceStation": return "БЕЛЫЙ ИСТОК";
                case "ImperialClathrateStation": return "СПЯЩИЙ ОГОНЬ";
                case "ImperialAmmoniaStation": return "ХОЛОДНЫЙ КОНТУР";
                default: return "ОТТЕПЕЛЬ";
            }
        }
        internal static string Description(string id)
        {
            if (id != null && id.StartsWith("CarbonStation_")) return DLWCarbonResourcePresentation.StationDescription(id);
            switch (id)
            {
                case "FarmlandsStation_01_FoodCrops": return "СТАНЦИЯ ПИЩЕВЫХ КУЛЬТУР\n\nОрест Лин отвечает за сбор растительного сырья пищевого назначения. Партии разделяют по происхождению и состоянию. После допуска Дины Верес запустите цикл или автоматический сбор; сырьё поступает в личное хранилище станции. Отдельно перенесите его в трюм либо продайте прибывшему скупщику.";
                case "FarmlandsStation_02_MedicinalCrops": return "СТАНЦИЯ ЛЕКАРСТВЕННЫХ КУЛЬТУР\n\nМира Фенн руководит сбором лекарственной биомассы. Это сырьё для дальнейшей подготовки и контроля состава, а не готовое лекарство. Сохраняйте происхождение партии и перевозите её отдельно от пищевых и технических культур.";
                case "FarmlandsStation_03_TechnicalCrops": return "СТАНЦИЯ ТЕХНИЧЕСКИХ КУЛЬТУР\n\nБран Ольт собирает техническую биомассу для получения растительного волокна. Исходное сырьё и готовый материал различаются: очистка, разделение и переработка проходят в Центральном имперском переработчике сектора 11. Сбор развивает Агротехнологии.";
                case "FarmlandsStation_04_ArchiveProcessor": return "СТАНЦИЯ ОБСЛУЖИВАНИЯ «ЖИТНИЦА»\n\nДина Верес согласует работу трёх аграрных станций. Здесь выдают допуск к сбору и принимают партии пищевой, лекарственной и технической биомассы. Здесь сырьё хранится и накапливается для доставки в Центральный имперский переработчик сектора 11. Только там его превращают в пищевую продукцию, лекарственный концентрат и растительное волокно. Личный склад учитывается отдельно; концентрат не является готовым лекарством.";
                case "ResourceStation_04_Monolith": return "АСТРОКАРЬЕР «МОНОЛИТ»\n\nГлеб Рудин руководит сменами, которые извлекают горную массу для строительства. Его правило: сначала карта трещин, затем рез.\n\nПосле допуска Марты Керн запускайте добычу или повтор циклов. Сырьё поступает в личное хранилище: 12 слотов по 999 единиц. Источник не истощается. Каждый завершённый цикл развивает навык «Добыча руды». В трюм загружается только то, что помещается по весу. Скупщик принимает сырьё во время визита; зелёный значок означает, что он внутри.";
                case "ResourceStation_03_Ferrum": return "РУДНАЯ ПЛАТФОРМА «ФЕРРУМ»\n\nИлья Век отвечает за рудные партии. Цвет и блеск не заменяют анализ: полезные минералы приходится отделять от пустой породы.\n\nСырьё добывается в личное хранилище. Повтор циклов продолжается при смене персонажа и выходе из игры, пока хватает места. Закрытие рабочего окна останавливает добычу; сворачивание оставляет персонажа внутри. Обогащение даёт концентрат, а не чистый металл.";
                case "ResourceStation_01_Lithos": return "ГЕОЛОГИЧЕСКАЯ СТАНЦИЯ «ЛИТОС»\n\nНика Сай исследует реголит — рыхлые обломки пород, минералы и пыль. Образцы с разных участков хранят отдельно: один вид сырья может иметь разный состав.\n\nПосле обучения добывайте реголит в хранилище станции, загружайте его в корабль или продавайте прибывшему скупщику. Просеивание разделяет размеры частиц; извлечение конкретного элемента требует анализа и отдельного процесса.";
                case "ResourceStation_02_ArkOfAlloy": return "СТАНЦИЯ ОБСЛУЖИВАНИЯ «КОВЧЕГ СПЛАВА»\n\nМарта Керн координирует три станции и принимает сырьё в Ковчеге Сплава. Здесь сверяют пробы, хранят и накапливают сырьё для доставки в Центральный имперский переработчик сектора 11.\n\nВ секторе 11 горная масса проходит дробление и сортировку. Рудный концентрат содержит повышенную долю полезного компонента; минеральный концентрат получают разделением подходящей партии. Это ещё не чистые элементы.\n\nОкно показывает общие сырьевые запасы и доставку в сектор 11. Личные ресурсы передаются отдельно. У Марты можно пройти обучение, получить допуск к добыче и статус «Рудознатец».";
                case "ImperialWaterIceStation": return "СТАНЦИЯ ВОДЯНОГО ЛЬДА\n\n«Пока идёт вода — Империя живёт». Так говорят смены Белого истока. Здесь из ледяной массы отделяют пригодное сырьё и отправляют его на станцию обслуживания «Оттепель», затем в Центральный имперский переработчик сектора 11. За холодными стенами начинается путь воды к жилым модулям, теплицам и промышленным резервам.\n\nРабота: запустите цикл добычи и дождитесь заполнения шкалы. Водяной лёд поступит в личное хранилище станции: 12 слотов по 999 единиц. Источник не истощается. Кнопка «В трюм» переносит доступное количество с учётом места и веса корабля. Ручная добыча развивает навык «Криодобыча».";
                case "ImperialClathrateStation": return "СТАНЦИЯ КЛАТРАТНОГО ЛЬДА\n\nВ кристаллических клетках льда заперт газ. Рабочие называют его спящим огнём: он ещё не топливо, но уже обещание будущего тепла и тяги. Станция извлекает сырьё, сохраняя его для дальнейшей обработки.\n\nРабота: добывайте газонасыщенный клатратный лёд циклами в личное хранилище станции. Источник не истощается; загрузка в корабль выполняется отдельно кнопкой «В трюм». Оттепель хранит сырьё при подходящих температуре и давлении и отправляет его в сектор 11. Центральный имперский переработчик очищает гидрат и извлекает газ на отдельных линиях.";
                case "ImperialAmmoniaStation": return "СТАНЦИЯ АММИАЧНОГО КРИОЛЬДА\n\nЗдесь берегут холод. Смены Холодного контура добывают аммиачное сырьё, из которого Центральный имперский переработчик сектора 11 готовит хладагент. Оно нужно там, где тепло должно отступить: в охлаждающих контурах, промышленных установках и криогенном оборудовании.\n\nРабота: после каждого цикла аммиачный криолёд поступает в личное хранилище станции. Источник не истощается. Свободный вес трюма проверяется при загрузке на корабль. Заполненное хранилище нужно освободить, прежде чем продолжить добычу. Сервер подтверждает каждую партию.";
                default: return "СТАНЦИЯ ОБСЛУЖИВАНИЯ «ОТТЕПЕЛЬ»\n\nОттепель принимает водяной лёд, клатраты и аммиачное сырьё Белого Безмолвия. Здесь партии хранят раздельно и накапливают для доставки в Центральный имперский переработчик сектора 11. При хранении клатратов поддерживают подходящие температуру и давление.\n\nВсю переработку выполняет центральная станция сектора 11: водяной лёд превращается в техническую воду, аммиачный — в хладагент, клатраты проходят очистку и отдельное извлечение газа.\n\nОкно показывает общий склад и доставку. Личный станционный склад и трюм учитываются отдельно. У Веры Солм сохраняются обучение и допуск к криодобыче.";
            }
        }
    }

    // Shared landscape frame modelled on the tavern and residential hive.
    internal sealed class DLWIceStationWindow : MonoBehaviour
    {
        internal RectTransform Content { get; private set; }
        internal bool Minimized { get; private set; }
        internal Func<bool> CanMinimize;
        private TMP_Text title, lore;
        private RectTransform lorePage;
        [Serializable] private sealed class NpcCatalog { public int schemaVersion; public Npc[] npcs; }
        [Serializable] private sealed class Npc
        {
            public string id, stationId, name, role, portrait, background, frame, biography;
            public DialogueNode[] nodes;
        }
        [Serializable] private sealed class DialogueNode { public string id, text; public DialogueChoice[] choices; }
        [Serializable] private sealed class DialogueChoice { public string label, target, hideAfterQuest; }
        private string shownDialogueNode;
        private int shownQuestVisibility = -2;
        private int shownGeologyVisibility = -2;
        private int GeologyVisibility => IsAgrarian || IsCarbon ? -1 : DLWGeologyService.Current==null?-1:DLWGeologyService.Current.completed?2:DLWGeologyService.Current.started?1:DLWGeologyService.Current.canStart?0:3;
        private bool IsCarbon => stationId != null && stationId.StartsWith("CarbonStation_");
        private bool IsOre => IsCarbon || (stationId != null && stationId.StartsWith("ResourceStation_"));
        private bool IsAgrarian => stationId != null && stationId.StartsWith("FarmlandsStation_");
        private string TrainingQuestId => IsAgrarian ? "agrarian-training" : IsOre ? "ore-training" : "ice-training";
        private bool TrainingAvailable => IsAgrarian ? DLWAgrarianTrainingService.HasAvailableQuestAt(stationId) : IsOre ? DLWOreTrainingService.HasAvailableQuestAt(stationId) : DLWIceTrainingService.HasAvailableQuestAt(stationId);
        private bool TrainingActive => IsAgrarian ? DLWAgrarianTrainingService.HasActiveQuestAt(stationId) : IsOre ? DLWOreTrainingService.HasActiveQuestAt(stationId) : DLWIceTrainingService.HasActiveQuestAt(stationId);
        private DLWIceTrainingQuest TrainingCurrent => IsAgrarian ? DLWAgrarianTrainingService.Current : IsOre ? DLWOreTrainingService.Current : DLWIceTrainingService.Current;
        private int TrainingVisibility => TrainingCurrent == null ? -1 : (TrainingCurrent.completed ? 1 : 0);
        private NpcCatalog npcCatalog;
        private string loadedCatalogPath;
        private RectTransform conversationPage;
        private TMP_Text npcName, npcRole, dialogueText;
        private Image npcPortrait, npcBackground;
        private readonly Button[] dialogueChoices = new Button[3];
        private ScrollRect dialogueScroll;
        private Npc currentNpc;
        private string stationId;
        private Button restore;
        private RectTransform dockTarget;
        private DLWStationEntryRuntime entry;
        internal bool EntryBusy => entry != null && entry.Busy;
        internal bool Docked => entry != null && entry.Docked;
        private Button[] tabs;
        private DLWImperialSurplusTab surplus;
        private Action close;
        private bool presented;
        private bool trainingBusy;
        private int trainingGeneration;
        private static readonly Color Cyan = new Color(.3f,.85f,1f);
        private static readonly Color Gold = new Color(.94f,.73f,.35f);

        internal static DLWIceStationWindow Create(RectTransform parent, string name, string workTitle, Action onClose,
            bool includeSurplus = false)
        {
            Image panel = new GameObject("IceStationWindowLayout", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            DLWGameplayModalGuard.Attach(panel.gameObject);
            panel.transform.SetParent(parent, false);
            DLWMarketUi.Stretch(panel.rectTransform, new Vector2(24,20), new Vector2(-24,-20));
            panel.color = new Color(.012f,.03f,.045f,.985f);
            DLWPhoneHudStyle.GlassPanel(panel, 34f);
            var shell = panel.gameObject.AddComponent<DLWIceStationWindow>();
            shell.close = onClose;
            shell.title = Text(panel.transform,"Title",name,40f,new Vector2(.035f,.89f),new Vector2(.72f,.975f));
            Button exit = Button(panel.transform,"Close","",()=> {
                if (!shell.trainingBusy && shell.surplus?.Busy != true) shell.close?.Invoke();
            });
            DLWCharacterSwitcherRuntime.CharacterActionIcon(exit,"close",new Vector2(.90f,.895f),new Vector2(.965f,.98f),Gold);
            Button minimize = Button(panel.transform,"Minimize","",shell.Minimize);
            DLWCharacterSwitcherRuntime.CharacterActionIcon(minimize,"minimize",new Vector2(.815f,.895f),new Vector2(.88f,.98f),Cyan);
            string[] names = includeSurplus ? new[] { workTitle, "О СТАНЦИИ", "СОБЕСЕДНИК", "ИЗЛИШКИ" } :
                new[] { workTitle, "О СТАНЦИИ", "СОБЕСЕДНИК" };
            shell.tabs = new Button[names.Length];
            float step = includeSurplus ? .2385f : .318f;
            for(int i=0;i<names.Length;i++)
            {
                int index=i;
                shell.tabs[i]=Button(panel.transform,"StationTab"+i,names[i],()=>shell.SelectTab(index));
                DLWMarketUi.SetAnchors((RectTransform)shell.tabs[i].transform,
                    new Vector2(.035f + i * step, .785f), new Vector2(.017f + (i + 1) * step, .875f));
            }
            DLWObjectActionRuntime.BindQuestTab(shell.tabs[2],
                ()=>!string.IsNullOrEmpty(shell.stationId)&&(shell.TrainingAvailable||(!shell.IsAgrarian&&DLWGeologyService.AvailableAt(shell.stationId))),
                ()=>!string.IsNullOrEmpty(shell.stationId)&&(shell.TrainingActive||(!shell.IsAgrarian&&DLWGeologyService.ActiveAt(shell.stationId))));
            shell.Content=Page(panel.transform,"Operations");
            shell.lorePage=Page(panel.transform,"StationLore");
            shell.lore=ScrollText(shell.lorePage,"Lore");
            shell.BuildConversation(panel.transform);
            if (includeSurplus)
            {
                RectTransform page = Page(panel.transform, "StationSurplus");
                shell.surplus = page.gameObject.AddComponent<DLWImperialSurplusTab>();
                shell.surplus.Build(page);
            }
            shell.restore=Button(parent,"RestoreIceStation","РАЗВЕРНУТЬ СТАНЦИЮ",shell.Restore);
            DLWMarketUi.SetAnchors((RectTransform)shell.restore.transform,new Vector2(.34f,.025f),new Vector2(.66f,.115f));
            shell.restore.gameObject.SetActive(false);
            DLWObjectActionRuntime.Bind(shell.restore.gameObject, shell.restore, parent, () => shell.dockTarget,
                "СТАНЦИЯ", "Развернуть окно станции. Корабль остаётся внутри до закрытия окна.", "expand");
            shell.SelectTab(0);
            shell.SetPresented(false);
            return shell;
        }
        internal void SetStation(string id)
        {
            title.text="«"+DLWIceStationLore.Name(id)+"»";
            lore.text=DLWIceStationLore.Description(id);
            if(stationId!=id)
            {
                stationId=id;
                LoadNpc(id);
            }
            tabs[2].gameObject.SetActive(!IsCarbon || currentNpc != null);
        }
        internal void Show()
        {
            Minimized=false;
            entry?.SetWindowMinimized(false);
            SetPresented(true);
        }
        internal bool Enter(DLWPlayerCapsuleController player, RectTransform station, RectTransform world,
            Action entered, Action cancelled, bool resumeInside = false)
        {
            if(EntryBusy) return false;
            trainingGeneration++; trainingBusy=false;
            // Full entry starts a fresh conversation; minimize/restore never passes here.
            if(currentNpc!=null) ShowDialogue("greeting");
            dockTarget=station;
            Button map=null;
            foreach(Button candidate in transform.parent.GetComponentsInChildren<Button>(true))
                if(candidate.name=="OpenImperialMap") { map=candidate; break; }
            entry=DLWStationEntryRuntime.Get(station);
            return entry.Begin(player,station,world,map,entered,()=> { SetPresented(false); cancelled?.Invoke(); }, resumeInside);
        }
        internal void ExitStation()
        {
            SetPresented(false);
            if(entry!=null && !entry.Exit()) entry.Cancel();
        }
        internal void CancelEntry() { trainingGeneration++; trainingBusy=false; entry?.Cancel(); SetPresented(false); }
        internal void SetPresented(bool visible)
        {
            presented=visible;
            if(!visible) Minimized=false;
            gameObject.SetActive(visible&&!Minimized);
            if(restore!=null) restore.gameObject.SetActive(visible&&Minimized);
        }
        private void Minimize()
        {
            if(trainingBusy || surplus?.Busy == true || (CanMinimize!=null&&!CanMinimize())) return;
            entry?.SetWindowMinimized(true);
            Minimized=true; SetPresented(presented);
        }
        private void Restore() { if(presented) Show(); }
        private void SelectTab(int tab)
        {
            if (surplus?.Busy == true || (tab == 3 && !Docked)) return;
            Content.gameObject.SetActive(tab==0);
            lorePage.gameObject.SetActive(tab==1);
            conversationPage.gameObject.SetActive(tab==2);
            if (surplus != null) surplus.gameObject.SetActive(tab == 3);
            for(int i=0;i<tabs.Length;i++) tabs[i].image.color=i==tab?new Color(1,.9f,.7f):Color.white;
        }

        private void BuildConversation(Transform parent)
        {
            conversationPage=Page(parent,"StationContact");
            RectTransform area=new GameObject("NpcPortraitArea",typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(conversationPage,false);
            DLWMarketUi.SetAnchors(area,new Vector2(.025f,.34f),new Vector2(.295f,.96f));
            RectTransform square=new GameObject("NpcAvatar",typeof(RectTransform)).GetComponent<RectTransform>();
            square.SetParent(area,false);
            var aspect=square.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode=AspectRatioFitter.AspectMode.FitInParent; aspect.aspectRatio=1f;
            RectTransform picture=new GameObject("PictureWindow",typeof(RectTransform),typeof(RectMask2D)).GetComponent<RectTransform>();
            picture.SetParent(square,false);
            DLWMarketUi.SetAnchors(picture,new Vector2(.15f,.15f),new Vector2(.85f,.85f));
            npcBackground=AvatarLayer(picture,"NpcBackground");
            npcPortrait=AvatarLayer(picture,"NpcPortrait");
            DLWDialoguePortraitFrame.Decorate(square);
            npcName=Text(conversationPage,"NpcName","",32f,new Vector2(.025f,.20f),new Vector2(.30f,.32f));
            npcName.alignment=TextAlignmentOptions.Center; npcName.color=Gold;
            npcRole=Text(conversationPage,"NpcRole","",26f,new Vector2(.025f,.035f),new Vector2(.30f,.19f));
            npcRole.alignment=TextAlignmentOptions.Center;
            RectTransform dialogueArea=new GameObject("DialogueArea",typeof(RectTransform)).GetComponent<RectTransform>();
            dialogueArea.SetParent(conversationPage,false);
            DLWMarketUi.SetAnchors(dialogueArea,new Vector2(.34f,.46f),new Vector2(.98f,.96f));
            dialogueText=ScrollText(dialogueArea,"NpcSpeech");
            dialogueScroll=dialogueArea.GetComponent<ScrollRect>();
            for(int i=0;i<dialogueChoices.Length;i++)
            {
                dialogueChoices[i]=Button(conversationPage,"DialogueChoice"+i,"",()=>{});
                DLWMarketUi.SetAnchors((RectTransform)dialogueChoices[i].transform,
                    new Vector2(.34f,.30f-i*.14f),new Vector2(.98f,.42f-i*.14f));
                dialogueChoices[i].gameObject.SetActive(false);
            }
        }

        private void LoadNpc(string objectId)
        {
            string catalogPath=IsCarbon ? "DynastyLegacy/carbon_station_dialogues" : IsAgrarian ? "DynastyLegacy/agrarian_station_dialogues" : IsOre ? "DynastyLegacy/ore_station_dialogues" : "DynastyLegacy/ice_station_dialogues";
            if(npcCatalog==null || loadedCatalogPath!=catalogPath)
            {
                TextAsset asset=global::DownloadedResources.Load<TextAsset>(catalogPath);
                if(asset!=null)
                {
                    loadedCatalogPath=catalogPath;
                    try { npcCatalog=JsonUtility.FromJson<NpcCatalog>(asset.text); }
                    catch(ArgumentException error) { Debug.LogWarning("[IceStation] Invalid dialogue: "+error.Message); }
                }
            }
            currentNpc=npcCatalog?.schemaVersion==1 && npcCatalog.npcs!=null
                ? Array.Find(npcCatalog.npcs,npc=>npc!=null&&npc.stationId==objectId) : null;
            npcName.text=currentNpc?.name??"СОБЕСЕДНИК НЕДОСТУПЕН";
            npcRole.text=currentNpc?.role??string.Empty;
            npcPortrait.sprite=ProfileAvatarBuilderCatalog.GetPortraitSprite(currentNpc?.portrait);
            npcBackground.sprite=ProfileAvatarBuilderCatalog.GetBackgroundSprite(currentNpc?.background);
            npcPortrait.enabled=npcPortrait.sprite!=null;
            npcBackground.enabled=npcBackground.sprite!=null;
            ShowDialogue("greeting");
        }

        private void ShowDialogue(string nodeId)
        {
            if(trainingBusy) return;
            if(TrainingVisibility == 1 && (nodeId=="training" || nodeId=="training_confirm" || nodeId=="station_business"))
                nodeId="greeting";
            if(nodeId=="geology_training") { if(!IsAgrarian)GeologyRequest("state"); return; }
            if(nodeId=="training") { TrainingRequest("state"); return; }
            if(nodeId=="training_confirm") { TrainingRequest("lesson"); return; }
            shownDialogueNode=nodeId;
            shownQuestVisibility=TrainingVisibility;
            shownGeologyVisibility=GeologyVisibility;
            DialogueNode node=currentNpc?.nodes==null?null:Array.Find(currentNpc.nodes,value=>value!=null&&value.id==nodeId);
            dialogueText.text=node?.text??"Связь с представителем станции недоступна. Попробуйте открыть окно снова.";
            Canvas.ForceUpdateCanvases();
            dialogueScroll.StopMovement(); dialogueScroll.verticalNormalizedPosition=1f;
            int choiceIndex=0;
            for(int i=0;i<dialogueChoices.Length;i++)
            {
                DialogueChoice choice=null;
                while(node?.choices!=null && choiceIndex<node.choices.Length)
                {
                    var candidate=node.choices[choiceIndex++];
                    if(candidate!=null && candidate.hideAfterQuest=="geology" && DLWGeologyService.Current?.completed==true) continue;
                    if(candidate?.target=="geology_training" && DLWGeologyService.Current?.started!=true && DLWGeologyService.Current?.canStart!=true) continue;
                    if(candidate==null || (candidate.hideAfterQuest==TrainingQuestId && shownQuestVisibility!=0)) continue;
                    if(currentNpc?.nodes==null || !Array.Exists(currentNpc.nodes,value=>value!=null&&value.id==candidate.target)) continue;
                    choice=candidate; break;
                }
                Button button=dialogueChoices[i];
                button.onClick.RemoveAllListeners();
                bool valid=choice!=null&&currentNpc?.nodes!=null&&Array.Exists(currentNpc.nodes,value=>value!=null&&value.id==choice.target);
                button.gameObject.SetActive(valid);
                if(!valid) continue;
                button.GetComponentInChildren<TMP_Text>().text=choice.label;
                QuestChoiceBadge(button,choice.target=="geology_training" || choice.target=="training" || choice.target=="station_business" || choice.target=="training_confirm");
                string target=choice.target;
                button.onClick.AddListener(()=>ShowDialogue(target));
            }
        }

        private void LateUpdate()
        {
            // Refresh once the character's own quest state arrives, without showing another
            // character's completed quest or leaving gaps between the remaining choices.
            if(!trainingBusy && shownDialogueNode!=null && (shownQuestVisibility!=TrainingVisibility||shownGeologyVisibility!=GeologyVisibility))
                ShowDialogue(shownDialogueNode);
        }

        private string TrainingLesson => IsAgrarian ? (stationId==DLWAgrarianTrainingService.FoodStation?"food":stationId==DLWAgrarianTrainingService.MedicinalStation?"medicinal":stationId==DLWAgrarianTrainingService.TechnicalStation?"technical":null) : stationId=="ResourceStation_04_Monolith"?"stone":stationId=="ResourceStation_03_Ferrum"?"ore":stationId=="ResourceStation_01_Lithos"?"regolith": stationId=="ImperialWaterIceStation"?"water":
            stationId=="ImperialClathrateStation"?"clathrate":stationId=="ImperialAmmoniaStation"?"ammonia":null;
        internal void OpenTraining() { if(IsCarbon) { SelectTab(currentNpc != null ? 2 : 1); if(currentNpc != null) ShowDialogue("permit"); return; } SelectTab(2);
            bool extraction=TrainingAvailable||TrainingActive;
            ShowDialogue(!IsAgrarian&&!extraction&&(DLWGeologyService.AvailableAt(stationId)||DLWGeologyService.ActiveAt(stationId))?"geology_training":"training");
        }

        private void GeologyRequest(string action)
        {
            if(trainingBusy||!Docked)return;trainingBusy=true;shownDialogueNode=null;
            int generation=trainingGeneration;foreach(var b in dialogueChoices)b.gameObject.SetActive(false);
            dialogueText.text="СВЯЗЬ С ГЕОЛОГИЧЕСКИМ РЕЕСТРОМ…";
            StartCoroutine(DLWGeologyService.Send(action,r=>{
                if(this==null||generation!=trainingGeneration)return;trainingBusy=false;
                if(r?.success!=true){dialogueText.text=DLWGeologyService.Error(r?.error);TrainingChoice(0,"Обновить",()=>GeologyRequest("state"));TrainingChoice(2,"Другой вопрос",()=>ShowDialogue("greeting"));return;}
                var s=r.state;dialogueText.text=DLWGeologyService.MentorSpeech(s,stationId);
                DLWPhoneHudStyle.BindQuestStepIcons(dialogueText);
                if(s.canStart&&stationId==DLWGeologyService.Nika)TrainingChoice(0,"Начать обучение",()=>GeologyRequest("start"));
                else if(s.started&&!s.completed&&stationId==s.stationId)
                {
                    if(s.stage>=6)TrainingChoice(0,"Получить геосканер",()=>GeologyRequest("report"));
                    else if(s.briefed||s.proof)TrainingChoice(0,"Завершить беседу",()=>GeologyRequest("report"));
                    else TrainingChoice(0,"Выслушать объяснение",()=>GeologyRequest("brief"));
                }
                QuestChoiceBadge(dialogueChoices[0],dialogueChoices[0].gameObject.activeSelf);
                if(s.started&&!s.completed)TrainingChoice(1,"Все этапы обучения",()=>{
                    dialogueText.text=DLWGeologyService.Describe(s);
                    Canvas.ForceUpdateCanvases();dialogueScroll.StopMovement();dialogueScroll.verticalNormalizedPosition=1;
                });
                TrainingChoice(2,"Другой вопрос",()=>ShowDialogue("greeting"));
                Canvas.ForceUpdateCanvases();dialogueScroll.StopMovement();dialogueScroll.verticalNormalizedPosition=1;
            },stationId:stationId));
        }
        private void TrainingRequest(string action,string questionId=null,string answerId=null)
        {
            if(trainingBusy || !Docked) return;
            shownDialogueNode=null;
            trainingBusy=true;
            int generation=trainingGeneration;
            dialogueText.text="СВЯЗЬ С УЧЕБНЫМ РЕЕСТРОМ…";
            foreach(var button in dialogueChoices) button.gameObject.SetActive(false);
            StartCoroutine(SendTraining(action,stationId,TrainingLesson,questionId,answerId,response=>
            {
                if(this==null || generation!=trainingGeneration) return;
                trainingBusy=false;
                if(response==null || !response.success || response.quest==null)
                {
                    dialogueText.text="Не удалось подтвердить учебный прогресс. Попробуйте обновить состояние. Действия выполняются у соответствующей станции.";
                    TrainingChoice(0,"Обновить",()=>TrainingRequest("state"));
                    TrainingChoice(1,"Другой вопрос",()=>ShowDialogue("greeting"));
                    return;
                }
                ShowTraining(response.quest);
            }));
        }
        private System.Collections.IEnumerator SendTraining(string action,string station,string lesson,string question,string answer,Action<DLWIceTrainingResponse> done)
            => IsAgrarian ? DLWAgrarianTrainingService.Send(action,station,lesson,question,answer,done) : IsOre ? DLWOreTrainingService.Send(action,station,lesson,question,answer,done) : DLWIceTrainingService.Send(action,station,lesson,question,answer,done);
        private void TrainingChoice(int index,string caption,UnityEngine.Events.UnityAction action)
        {
            var button=dialogueChoices[index];
            button.onClick.RemoveAllListeners(); button.onClick.AddListener(action);
            button.GetComponentInChildren<TMP_Text>().text=caption;
            QuestChoiceBadge(button,false);
            button.gameObject.SetActive(true);
        }
        private void ShowTraining(DLWIceTrainingQuest quest)
        {
            DLWPhoneHudStyle.BindQuestStepIcons(dialogueText);
            foreach(var button in dialogueChoices) button.gameObject.SetActive(false);
            dialogueText.text=(IsAgrarian ? "ДОПУСК АГРАРНОЙ ЗОНЫ\n\n"+DLWAgrarianTrainingService.Describe(quest) : IsOre ? "ДОПУСК КАМЕННОГО СЕРДЦА\n\n"+DLWOreTrainingService.Describe(quest) : "ДОПУСК БЕЛОГО БЕЗМОЛВИЯ\n\n"+DLWIceTrainingService.Describe(quest));
            if(!string.IsNullOrEmpty(quest.feedback)) dialogueText.text+="\n\n"+quest.feedback;
            bool vera=stationId==DLWAgrarianTrainingService.ManagerStation || stationId=="ImperialIceCryoRefinery" || stationId=="ResourceStation_02_ArkOfAlloy";
            if(quest.phase=="not_started")
            {
                if(vera) { TrainingChoice(0,"Принять обучение",()=>TrainingRequest("start")); QuestChoiceBadge(dialogueChoices[0],true); }
            }
            else if(quest.phase=="exam" && vera && quest.choices!=null)
            {
                dialogueText.text=quest.questionText+ (string.IsNullOrEmpty(quest.feedback)?"":"\n\n"+quest.feedback);
                for(int i=0;i<Math.Min(3,quest.choices.Length);i++)
                {
                    var choice=quest.choices[i]; string question=quest.questionId;
                    TrainingChoice(i,choice.label,()=>TrainingRequest("answer",question,choice.answerId));
                }
                dialogueScroll.StopMovement(); dialogueScroll.verticalNormalizedPosition=1f;
                return;
            }
            else if(quest.phase=="ready" && vera)
            { TrainingChoice(0,IsAgrarian?"Получить допуск к сбору":"Получить допуск к добыче",()=>TrainingRequest("complete")); QuestChoiceBadge(dialogueChoices[0],true); }
            else if(!vera && !quest.completed && quest.phase!="completed") TrainingChoice(0,"Пройти урок о ресурсе",()=>ShowDialogue("learn_1"));
            TrainingChoice(2,"Другой вопрос",()=>ShowDialogue("greeting"));
            dialogueScroll.StopMovement(); dialogueScroll.verticalNormalizedPosition=1f;
        }
        private static void QuestChoiceBadge(Button button,bool visible)
        {
            var icon=DLWPhoneHudStyle.Icon(button.image.rectTransform,"unlocked",Cyan,26f,16f,"UnlockQuestIcon");
            icon.gameObject.SetActive(visible);
            var label=button.GetComponentInChildren<TMP_Text>();
            label.rectTransform.offsetMin=new Vector2(visible?52f:0f,0f);
            label.rectTransform.offsetMax=new Vector2(visible?-12f:0f,0f);
        }
        private void OnDestroy() { entry?.Cancel(); if(restore!=null) Destroy(restore.gameObject); }
        private static RectTransform Page(Transform parent,string name)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent,false);
            DLWMarketUi.SetAnchors(rect,new Vector2(.035f,.045f),new Vector2(.965f,.755f)); return rect;
        }
        internal static TMP_Text Text(Transform parent,string name,string value,float size,Vector2 min,Vector2 max)
        {
            var text=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            text.transform.SetParent(parent,false); MainLobbyButtonStyle.ApplyFont(text);
            text.text=value; text.fontSize=size; text.enableAutoSizing=false;
            text.color=new Color(.88f,.95f,1f); text.raycastTarget=false;
            text.alignment=TextAlignmentOptions.TopLeft; text.textWrappingMode=TextWrappingModes.Normal;
            DLWMarketUi.SetAnchors(text.rectTransform,min,max); return text;
        }
        private static TMP_Text ScrollText(RectTransform parent,string name)
        {
            var scroll=parent.gameObject.AddComponent<ScrollRect>();
            var viewport=new GameObject("Viewport",typeof(RectTransform),typeof(Image),typeof(RectMask2D)).GetComponent<RectTransform>();
            viewport.SetParent(parent,false); DLWMarketUi.Stretch(viewport,Vector2.zero,Vector2.zero);
            viewport.GetComponent<Image>().color=new Color(0,0,0,.001f);
            TMP_Text text=Text(viewport,name,"",34f,Vector2.up,Vector2.one);
            text.rectTransform.pivot=Vector2.up;
            var fit=text.gameObject.AddComponent<ContentSizeFitter>(); fit.verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport=viewport; scroll.content=text.rectTransform; scroll.horizontal=false;
            scroll.movementType=ScrollRect.MovementType.Clamped; return text;
        }
        private static Image AvatarLayer(RectTransform parent,string name)
        {
            Image image=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>(); image.transform.SetParent(parent,false);
            DLWMarketUi.Stretch(image.rectTransform,Vector2.zero,Vector2.zero); image.preserveAspect=true; image.raycastTarget=false; return image;
        }
        internal static Button Button(Transform parent,string name,string caption,UnityEngine.Events.UnityAction action)
        {
            var button=new GameObject(name,typeof(RectTransform),typeof(Image),typeof(Button)).GetComponent<Button>();
            button.transform.SetParent(parent,false); button.targetGraphic=button.GetComponent<Image>();
            var text=Text(button.transform,"Label",caption,30f,Vector2.zero,Vector2.one); text.alignment=TextAlignmentOptions.Center;
            DLWStationClickSound.Bind(button);
            if (action != null) button.onClick.AddListener(action);
            DLWPhoneHudStyle.Button(button,null,null,false); return button;
        }
    }
}
