using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>Wide armory modal. Server data replaces practice data only after an authoritative response.</summary>
    internal sealed partial class DLWWormArcadeGame
    {
        private static readonly int[] StarterDeck = { 0, 1, 2, 4, 8 };
        private readonly int[] armoryLoadout = { 0, 1, 2, 4, 8 }, armoryLevels = { 1, 1, 1, 0, 1, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0 }, runArmoryLevels = new int[16], runArmoryDeck = new int[5];
        private RectTransform armoryContent;
        private GameObject armory, armoryCrateModal, armoryLoadoutPage, armoryCollectionPage, armoryUpgradePage;
        private Func<System.Collections.IEnumerator> armoryRetryRequest;
        private readonly TMP_Text[] crateDescriptions = new TMP_Text[3];
        private readonly string[] crateIds = { "field", "arsenal", "command" };
        private readonly Button[] armoryCards = new Button[16]; private readonly DLWArcadeWeaponIcon[] armoryIcons = new DLWArcadeWeaponIcon[16]; private readonly TMP_Text[] armorySlots = new TMP_Text[5];
        private TMP_Text crateOutcome, armoryPageLabel, armoryContext;
        private Button armoryPreviousPage, armoryNextPage;
        private bool armoryOpenedFromResult;
        private int armoryPreviousTab;
        private readonly Button[] armoryTabs = new Button[4];
        private readonly DLWArcadeWeaponIcon[] slotIcons = new DLWArcadeWeaponIcon[5];
        private DLWArcadeWeaponIcon detailIcon;
        private DLWArcadeShipGraphic armoryHeroShip;
        private readonly TMP_Text[] collectionRarities = new TMP_Text[16];
        private readonly TMP_Text[] collectionEquipped = new TMP_Text[16];
        private readonly TMP_Text[] slotBadges = new TMP_Text[5];
        private TMP_Text upgradeName, upgradeRarity, upgradeLevel, upgradeCopies, armoryDetail, collectionDetail, upgradeProgressText, armoryStatus, armorySol;
        private Image upgradeProgressFill;
        private readonly Button[] armoryCrates = new Button[3]; private Button armorySave, armoryUpgrade, armoryAssign; private int armoryFocused, armoryTargetSlot = 1, armoryTab, armoryPage; private long armoryRevision; private DLWArcadeArmoryStateDto armoryState; private bool armoryBusy, armoryInitialLoadPending; private string armoryTransactionId, armoryPendingOperation, armoryError;
        private static readonly Color ArmoryIvory = new Color(.93f,.87f,.72f,1f);
        private static readonly Color ArmorySteel = new Color(.075f,.12f,.13f,1f);
        private static readonly Color ArmorySteelRaised = new Color(.11f,.18f,.19f,1f);
        private static readonly Color ArmoryTeal = new Color(.13f,.43f,.40f,1f);
        private static readonly Color ArmoryInk = new Color(.055f,.065f,.06f,1f);

        // Parent hook: invoke immediately after BuildMenu().
        private void BuildArmoryEntry()
        {
            if (menu == null || armory != null) return;
            // The parent owns the full-screen start-menu composition; only add its second primary action.
            Button(menu.transform, "Armory", AT("АРСЕНАЛ", "ARMORY", "CEPHANELİK", "ARSENAL"), OpenArmory, new Vector2(.59f,.105f),new Vector2(.94f,.195f),ArmorySteelRaised);
            BuildArmoryModal();
            if (!DLWLastLightArcadeArmoryService.EndpointUnavailable) { armoryInitialLoadPending=true; UpdateArmoryStartButton(); StartCoroutine(DLWLastLightArcadeArmoryService.Load(ApplyArmoryResponse)); }
        }
        internal void OpenArmory()
        {
            if (armory == null) BuildArmoryEntry(); if (armory == null) return;
            armoryOpenedFromResult=result.activeSelf;
            playing=false; menu.SetActive(false); result.SetActive(false); upgrades.SetActive(false); armory.SetActive(true); RefreshArmory();
            if (!DLWLastLightArcadeArmoryService.EndpointUnavailable&&!armoryInitialLoadPending&&!armoryBusy&&armoryRetryRequest==null) {armoryInitialLoadPending=true;RefreshArmory();StartCoroutine(DLWLastLightArcadeArmoryService.Load(ApplyArmoryResponse));}
        }
        private void BuildArmoryModal()
        {
            armory=Panel(transform,"Armory",new Color(.022f,.038f,.034f,1f),Vector2.zero,Vector2.one).gameObject;
            armory.GetComponent<Image>().raycastTarget=true;DLWCorrosionScreenBackdrop.Attach(armory.GetComponent<RectTransform>());
            armoryContent=Panel(armory.transform,"ContentSafeArea",Color.clear,safeRoot.anchorMin,safeRoot.anchorMax).rectTransform;

            Label(armoryContent,"Eyebrow",AT("МАСТЕРСКАЯ ПОСЛЕДНЕГО СВЕТА","LAST LIGHT WORKSHOP","SON IŞIK ATÖLYESİ","WERKSTATT DES LETZTEN LICHTS"),18,TextAlignmentOptions.Left,new Vector2(.035f,.955f),new Vector2(.56f,.985f),new Color(.46f,.76f,.70f));
            Label(armoryContent,"Title",AT("АРСЕНАЛ КОРАБЛЯ","SHIP ARMORY","GEMİ CEPHANELİĞİ","SCHIFFSARSENAL"),38,TextAlignmentOptions.Left,new Vector2(.035f,.905f),new Vector2(.56f,.958f),ArmoryIvory);
            Label(armoryContent,"Support",AT("Выберите четыре дополнительных орудия для забега.","Choose four additional weapons for your run.","Bir tur için dört ek silah seçin.","Wähle vier zusätzliche Waffen für deinen Durchlauf."),22,TextAlignmentOptions.Left,new Vector2(.037f,.867f),new Vector2(.64f,.91f),new Color(.69f,.74f,.68f));
            var connectionBanner=Panel(armoryContent,"ConnectionBanner",ArmorySteel,new Vector2(.64f,.905f),new Vector2(.845f,.97f));
            armoryStatus=Label(connectionBanner.transform,"Label","",20,TextAlignmentOptions.Center,new Vector2(.025f,.08f),new Vector2(.975f,.92f),ArmoryIvory);
            var back=Button(armoryContent,"Back",AT("НАЗАД","BACK","GERİ","ZURÜCK"),CloseArmory,new Vector2(.86f,.905f),new Vector2(.97f,.97f),ArmorySteelRaised);StyleSecondary(back);

            string[] tabs={AT("КОМПЛЕКТ","LOADOUT","YÜK","AUSRÜSTUNG"),AT("КОЛЛЕКЦИЯ","COLLECTION","KOLEKSİYON","SAMMLUNG"),AT("ПРОКАЧКА","UPGRADE","GELİŞTİR","AUFRÜSTEN"),AT("ЯЩИКИ","CRATES","SANDIKLAR","KISTEN")};
            for(int i=0;i<4;i++){int tab=i;armoryTabs[i]=Button(armoryContent,"Tab_"+i,tabs[i],()=>ShowArmoryTab(tab),new Vector2(.035f+i*.19f,.795f),new Vector2(.215f+i*.19f,.852f),ArmorySteelRaised);StyleSecondary(armoryTabs[i]);}
            armoryContext=Label(armoryContent,"SelectionContext","",20,TextAlignmentOptions.Left,new Vector2(.805f,.795f),new Vector2(.97f,.852f),new Color(.70f,.80f,.73f));

            armoryLoadoutPage=Panel(armoryContent,"LoadoutPage",Color.clear,new Vector2(.02f,.035f),new Vector2(.98f,.78f)).gameObject;
            armoryCollectionPage=Panel(armoryContent,"CollectionPage",Color.clear,new Vector2(.02f,.035f),new Vector2(.98f,.78f)).gameObject;
            armoryUpgradePage=Panel(armoryContent,"UpgradePage",Color.clear,new Vector2(.02f,.035f),new Vector2(.98f,.78f)).gameObject;

            var hero=Panel(armoryLoadoutPage.transform,"ShipHero",new Color(.045f,.075f,.073f,.96f),new Vector2(.015f,.045f),new Vector2(.625f,.96f));
            Label(hero.transform,"Eyebrow",AT("ПЛАН СБОРКИ","BUILD PLAN","YAPI PLANI","BAUPLAN"),18,TextAlignmentOptions.Left,new Vector2(.045f,.90f),new Vector2(.70f,.95f),new Color(.41f,.74f,.68f));
            Label(hero.transform,"Headline",AT("Пушка и четыре модуля","Cannon and four modules","Top ve dört modül","Kanone und vier Module"),28,TextAlignmentOptions.Left,new Vector2(.045f,.81f),new Vector2(.83f,.90f),ArmoryIvory);
            Label(hero.transform,"Support",AT("Бой начинается с пушки. Остальные системы открываются по ходу партии.","Start with the Cannon. Other selected systems are installed during the run.","Savaşa ana topla başla. Seçilen diğer sistemler savaşta açılır.","Start mit der Kanone. Weitere gewählte Systeme kommen im Kampf hinzu."),22,TextAlignmentOptions.Left,new Vector2(.045f,.70f),new Vector2(.93f,.81f),new Color(.68f,.75f,.70f));
            var shipArt=new GameObject("HeroShip",typeof(RectTransform)).GetComponent<RectTransform>();shipArt.SetParent(hero.transform,false);Stretch(shipArt,new Vector2(.09f,.04f),new Vector2(.91f,.61f),Vector2.zero,Vector2.zero);armoryHeroShip=DLWCorrosionArcadeWeapons.AttachShip(shipArt);

            var rail=Panel(armoryLoadoutPage.transform,"LoadoutRail",ArmorySteel,new Vector2(.65f,.18f),new Vector2(.985f,.96f));
            Label(rail.transform,"Title",AT("ПЯТЬ СИСТЕМ","FIVE SYSTEMS","BEŞ SİSTEM","FÜNF SYSTEME"),22,TextAlignmentOptions.Left,new Vector2(.055f,.91f),new Vector2(.94f,.975f),ArmoryIvory);
            for(int i=0;i<5;i++)
            {
                int slotIndex=i;float high=.88f-i*.165f,low=high-.145f;
                var slot=Panel(rail.transform,"Slot_"+i,ArmorySteelRaised,new Vector2(.045f,low),new Vector2(.955f,high));slot.raycastTarget=true;
                var slotButton=slot.gameObject.AddComponent<Button>();slotButton.targetGraphic=slot;DLWArcadeButtonSkin.Apply(slotButton);slotButton.interactable=i>0;slotButton.onClick.AddListener(()=>{armoryTargetSlot=slotIndex;ShowArmoryTab(1);});
                var icon=new GameObject("WeaponIcon",typeof(RectTransform)).GetComponent<RectTransform>();icon.SetParent(slot.transform,false);Stretch(icon,new Vector2(.035f,.12f),new Vector2(.26f,.88f),Vector2.zero,Vector2.zero);slotIcons[i]=DLWArcadeWeaponIcon.Attach(icon,DLWArcadeWeaponKind.Cannon,1);
                armorySlots[i]=Label(slot.transform,"Label","",22,TextAlignmentOptions.Left,new Vector2(.29f,.12f),new Vector2(.94f,.70f),Color.white);
                slotBadges[i]=Label(slot.transform,"StateBadge","",18,TextAlignmentOptions.Left,new Vector2(.29f,.68f),new Vector2(.94f,.94f),new Color(.55f,.85f,.70f));
            }
            armorySol=Label(armoryLoadoutPage.transform,"Balance","",22,TextAlignmentOptions.Left,new Vector2(.655f,.075f),new Vector2(.80f,.16f),new Color(.91f,.75f,.43f));
            armorySave=Button(armoryLoadoutPage.transform,"Save",AT("СОХРАНИТЬ КОМПЛЕКТ","SAVE LOADOUT","YÜKÜ KAYDET","AUSRÜSTUNG SPEICHERN"),SaveArmory,new Vector2(.80f,.06f),new Vector2(.985f,.165f),Color.white);StylePrimary(armorySave);

            Label(armoryCollectionPage.transform,"Eyebrow",AT("КАТАЛОГ 01–16","CATALOGUE 01–16","KATALOG 01–16","KATALOG 01–16"),18,TextAlignmentOptions.Left,new Vector2(.02f,.91f),new Vector2(.34f,.97f),new Color(.46f,.76f,.70f));
            Label(armoryCollectionPage.transform,"Title",AT("Выберите систему","Choose a system","Bir sistem seçin","System auswählen"),28,TextAlignmentOptions.Left,new Vector2(.02f,.84f),new Vector2(.43f,.92f),ArmoryIvory);
            var prev=Button(armoryCollectionPage.transform,"Prev","<",()=>SetArmoryPage(armoryPage-1),new Vector2(.74f,.86f),new Vector2(.80f,.95f),ArmorySteelRaised);StyleSecondary(prev);armoryPreviousPage=prev;
            armoryPageLabel=Label(armoryCollectionPage.transform,"Page","",20,TextAlignmentOptions.Center,new Vector2(.80f,.86f),new Vector2(.89f,.95f),ArmoryIvory);
            var next=Button(armoryCollectionPage.transform,"Next",">",()=>SetArmoryPage(armoryPage+1),new Vector2(.89f,.86f),new Vector2(.95f,.95f),ArmorySteelRaised);StyleSecondary(next);armoryNextPage=next;
            var grid=Panel(armoryCollectionPage.transform,"WeaponGallery",Color.clear,new Vector2(.005f,.265f),new Vector2(.995f,.84f));
            for(int w=0;w<16;w++)
            {
                int weapon=w,col=w%4;float l=.012f+col*.248f;
                var card=Button(grid.transform,"Weapon_"+w,"",()=>{armoryFocused=weapon;RefreshArmory();},new Vector2(l,.025f),new Vector2(l+.228f,.975f),ArmorySteelRaised);armoryCards[w]=card;
                var text=card.GetComponentInChildren<TMP_Text>();text.rectTransform.anchorMin=new Vector2(.06f,.035f);text.rectTransform.anchorMax=new Vector2(.94f,.24f);text.fontSizeMin=22;text.fontSizeMax=26;text.alignment=TextAlignmentOptions.BottomLeft;
                var icon=new GameObject("Icon",typeof(RectTransform)).GetComponent<RectTransform>();icon.SetParent(card.transform,false);Stretch(icon,new Vector2(.10f,.35f),new Vector2(.90f,.82f),Vector2.zero,Vector2.zero);armoryIcons[w]=DLWArcadeWeaponIcon.Attach(icon,(DLWArcadeWeaponKind)w,1);
                collectionRarities[w]=Label(card.transform,"IndexAndRarity","",18,TextAlignmentOptions.Left,new Vector2(.06f,.84f),new Vector2(.94f,.95f),Color.white);
                var equipped=Panel(card.transform,"EquippedBadge",new Color(.11f,.27f,.23f,1f),new Vector2(.06f,.265f),new Vector2(.94f,.335f));
                collectionEquipped[w]=Label(equipped.transform,"Label",AT("В КОМПЛЕКТЕ","EQUIPPED","YÜKTE","AUSGERÜSTET"),18,TextAlignmentOptions.Center,new Vector2(.035f,.04f),new Vector2(.965f,.96f),new Color(.64f,.90f,.78f));
                equipped.raycastTarget=false;
                var o=card.gameObject.AddComponent<Outline>();o.effectDistance=new Vector2(2,2);o.effectColor=RarityColor(w,.75f);
            }
            var collectionFooter=Panel(armoryCollectionPage.transform,"SelectionFooter",ArmorySteel,new Vector2(.015f,.035f),new Vector2(.985f,.23f));
            collectionDetail=Label(collectionFooter.transform,"Details","",22,TextAlignmentOptions.Left,new Vector2(.035f,.12f),new Vector2(.69f,.88f),Color.white);
            armoryAssign=Button(collectionFooter.transform,"Select",AT("ВЫБРАТЬ В СЛОТ","ASSIGN TO SLOT","YUVAYA ATA","PLATZ BELEGEN"),ToggleFocused,new Vector2(.72f,.18f),new Vector2(.96f,.82f),Color.white);StylePrimary(armoryAssign);

            var portrait=Panel(armoryUpgradePage.transform,"WeaponPortraitPanel",new Color(.045f,.075f,.073f,.96f),new Vector2(.02f,.06f),new Vector2(.45f,.96f));
            Label(portrait.transform,"Eyebrow",AT("МАСТЕРСКАЯ ОРУЖИЯ","WEAPON WORKSHOP","SİLAH ATÖLYESİ","WAFFENWERKSTATT"),18,TextAlignmentOptions.Left,new Vector2(.055f,.90f),new Vector2(.94f,.96f),new Color(.46f,.76f,.70f));
            var detailArt=new GameObject("WeaponPortrait",typeof(RectTransform)).GetComponent<RectTransform>();detailArt.SetParent(portrait.transform,false);Stretch(detailArt,new Vector2(.10f,.12f),new Vector2(.90f,.88f),Vector2.zero,Vector2.zero);detailIcon=DLWArcadeWeaponIcon.Attach(detailArt,DLWArcadeWeaponKind.Cannon,1);
            var workshop=Panel(armoryUpgradePage.transform,"Workshop",ArmorySteel,new Vector2(.48f,.06f),new Vector2(.985f,.96f));
            upgradeRarity=Label(workshop.transform,"Rarity","",18,TextAlignmentOptions.Left,new Vector2(.055f,.87f),new Vector2(.945f,.95f),new Color(.46f,.76f,.70f));
            upgradeName=Label(workshop.transform,"WeaponName","",38,TextAlignmentOptions.Left,new Vector2(.055f,.75f),new Vector2(.945f,.88f),ArmoryIvory);
            armoryDetail=Label(workshop.transform,"Details","",22,TextAlignmentOptions.TopLeft,new Vector2(.055f,.55f),new Vector2(.945f,.74f),new Color(.70f,.80f,.73f));
            var levelPlate=Panel(workshop.transform,"LevelPlate",ArmorySteelRaised,new Vector2(.055f,.43f),new Vector2(.945f,.54f));
            upgradeLevel=Label(levelPlate.transform,"Level","",23,TextAlignmentOptions.Left,new Vector2(.025f,.08f),new Vector2(.975f,.92f),ArmoryIvory);
            upgradeCopies=Label(workshop.transform,"Copies","",20,TextAlignmentOptions.Left,new Vector2(.055f,.345f),new Vector2(.945f,.425f),ArmoryIvory);
            Label(workshop.transform,"ProgressCaption",AT("ПРОГРЕСС К СЛЕДУЮЩЕМУ УРОВНЮ","PROGRESS TO NEXT LEVEL","SONRAKİ SEVİYE İLERLEMESİ","FORTSCHRITT ZUR NÄCHSTEN STUFE"),18,TextAlignmentOptions.Left,new Vector2(.055f,.285f),new Vector2(.94f,.345f),new Color(.46f,.76f,.70f));
            var progressTrack=Panel(workshop.transform,"ProgressTrack",new Color(.035f,.055f,.058f,1f),new Vector2(.055f,.245f),new Vector2(.945f,.275f));
            upgradeProgressFill=Panel(progressTrack.transform,"Fill",ArmoryTeal,Vector2.zero,Vector2.one);
            upgradeProgressText=Label(workshop.transform,"ProgressText","",20,TextAlignmentOptions.Left,new Vector2(.055f,.175f),new Vector2(.94f,.24f),ArmoryIvory);
            armoryUpgrade=Button(workshop.transform,"Upgrade",AT("ПРОКАЧАТЬ","UPGRADE","GELİŞTİR","AUFRÜSTEN"),UpgradeFocused,new Vector2(.55f,.065f),new Vector2(.945f,.17f),Color.white);StylePrimary(armoryUpgrade);
            var backToCollection=Button(workshop.transform,"Collection",AT("К КОЛЛЕКЦИИ","COLLECTION","KOLEKSİYON","SAMMLUNG"),()=>ShowArmoryTab(1),new Vector2(.055f,.065f),new Vector2(.45f,.17f),ArmorySteelRaised);StyleSecondary(backToCollection);

            BuildCrateModal(); ShowArmoryTab(0); armory.SetActive(false);
        }
        private void ApplyArmoryResponse(long code, DLWArcadeArmoryResponse response)
        {
            armoryInitialLoadPending=false; UpdateArmoryStartButton();
            if (code==404 || response==null || !response.success || !response.authoritative || response.state==null){armoryError=code==404||DLWLastLightArcadeArmoryService.EndpointUnavailable?null:code==402?AT("НЕДОСТАТОЧНО SOL","INSUFFICIENT SOL","YETERSİZ SOL","ZU WENIG SOL"):code==409?AT("КОНФЛИКТ: ОБНОВИТЕ","CONFLICT: REFRESH","ÇAKIŞMA: YENİLE","KONFLIKT: AKTUALISIEREN"):AT("ОПЕРАЦИЯ НЕ ВЫПОЛНЕНА","OPERATION FAILED","İŞLEM BAŞARISIZ","VORGANG FEHLGESCHLAGEN");if(armory.activeSelf)RefreshArmory();return;}
            if(response.state.revision<armoryRevision){if(armory.activeSelf)RefreshArmory();return;}
            if(armoryState!=null&&armoryState.wallet!=null&&response.state.wallet!=null&&response.state.wallet.revision<armoryState.wallet.revision)
                response.state.wallet=armoryState.wallet;
            armoryState=response.state; armoryRevision=response.state.revision;
            armoryError=null;
            for(int i=0;i<16;i++)armoryLevels[i]=0;
            if(response.state.weapons!=null)foreach(var w in response.state.weapons)if(w!=null&&w.index>=0&&w.index<16)armoryLevels[w.index]=w.owned?Mathf.Clamp(w.level,1,5):0;
            if(response.state.loadout!=null&&response.state.loadout.Length==5){for(int i=0;i<5;i++)armoryLoadout[i]=IndexOf(response.state.loadout[i]);if(armoryLoadout[0]!=0)armoryLoadout[0]=0;}
            if(armory.activeSelf)RefreshArmory();
        }
        private void RefreshArmory()
        {
            bool online=armoryState!=null&&!DLWLastLightArcadeArmoryService.EndpointUnavailable;
            int ready=0;for(int inventory=0;inventory<armoryLevels.Length;inventory++)if(armoryLevels[inventory]>0)ready++;
            if(armoryContext!=null)armoryContext.text=armoryTab==0?AT("5 / 5 СИСТЕМ","5 / 5 SYSTEMS","5 / 5 SİSTEM","5 / 5 SYSTEME"):
                armoryTab==1?AT("СЛОТ ","SLOT ","YUVA ","PLATZ ")+(armoryTargetSlot+1)+" · "+ready+" / 16":
                armoryTab==2?WeaponName(armoryFocused):AT("3 ТИПА","3 TYPES","3 TÜR","3 TYPEN");
            if(armoryBusy)armoryStatus.text=AT("ОБРАБОТКА…","PROCESSING…","İŞLENİYOR…","WIRD VERARBEITET…");
            else if(!string.IsNullOrEmpty(armoryError))armoryStatus.text=armoryError;
            else if(armoryInitialLoadPending)armoryStatus.text=AT("СИНХРОНИЗАЦИЯ…","SYNCING…","EŞİTLENİYOR…","SYNCHRONISIERUNG…");
            else armoryStatus.text=online?AT("КОЛЛЕКЦИЯ СИНХРОНИЗИРОВАНА","COLLECTION SYNCED","KOLEKSİYON EŞİTLENDİ","SAMMLUNG SYNCHRONISIERT"):
                AT("ПРАКТИКА · СЕРВЕР НЕДОСТУПЕН","PRACTICE · SERVER OFFLINE","ANTRENMAN · SUNUCU ÇEVRİMDIŞI","TRAINING · SERVER OFFLINE");
            armoryStatus.color=online?new Color(.58f,.86f,.72f):new Color(.96f,.70f,.42f);
            armorySol.text=online&&armoryState.wallet!=null?armoryState.wallet.solars+" SOL":"SOL —";
            armorySave.interactable=online&&!armoryBusy&&!armoryInitialLoadPending&&CanStart("save");
            RefreshCrates();
            for(int i=0;i<16;i++)
            {
                int level=Mathf.Clamp(armoryLevels[i],1,5);bool selected=IsArmoryWeaponSelected(i),focused=i==armoryFocused;var progress=ProgressFor(i);bool authoritative=progress!=null;
                armoryIcons[i].SetWeapon((DLWArcadeWeaponKind)i,level);
                armoryCards[i].GetComponent<Image>().color=focused?new Color(.16f,.25f,.24f,1f):ArmorySteelRaised;
                var oldFrame=armoryCards[i].transform.Find("AuthoredRarityFrame");if(oldFrame!=null)oldFrame.gameObject.SetActive(authoritative);
                if(authoritative){DLWCorrosionShipArt.ApplyRarityFrame(armoryCards[i],RarityTier(i),selected||focused);oldFrame=armoryCards[i].transform.Find("AuthoredRarityFrame");if(oldFrame!=null)oldFrame.gameObject.SetActive(true);}
                collectionRarities[i].text=(i+1).ToString("00")+"  ·  "+(authoritative?RarityName(i).ToUpperInvariant():AT("КАТАЛОГ","CATALOGUE","KATALOG","KATALOG"));
                collectionEquipped[i].transform.parent.gameObject.SetActive(selected);
                collectionRarities[i].color=authoritative?RarityColor(i):new Color(.65f,.72f,.68f);
                armoryCards[i].GetComponent<Outline>().effectColor=focused?ArmoryIvory:authoritative?RarityColor(i,.72f):new Color(.36f,.48f,.45f,.65f);
                armoryCards[i].interactable=true;armoryCards[i].gameObject.SetActive(i/4==armoryPage);
                DLWArcadeButtonSkin.Select(armoryCards[i],focused);
                var cardLabel=armoryCards[i].GetComponentInChildren<TMP_Text>();cardLabel.fontSizeMin=22;cardLabel.fontSizeMax=26;
                string state=authoritative?(progress.owned?AT("ГОТОВО · УР. ","READY · LV. ","HAZIR · SV. ","BEREIT · ST. ")+armoryLevels[i]:AT("ЗАКРЫТО","LOCKED","KİLİTLİ","GESPERRT")):
                    Contains(StarterDeck,i)?AT("ПРАКТИКА · УР. 1","PRACTICE · LV. 1","ANTRENMAN · SV. 1","TRAINING · ST. 1"):AT("СПРАВОЧНИК","REFERENCE","REHBER","ÜBERSICHT");
                cardLabel.text=WeaponName(i)+"\n"+state;
            }
            if(armoryPageLabel!=null)armoryPageLabel.text=(armoryPage+1)+" / 4";
            if(armoryPreviousPage!=null)armoryPreviousPage.interactable=armoryPage>0;
            if(armoryNextPage!=null)armoryNextPage.interactable=armoryPage<3;
            var heroLevels=new int[DLWCorrosionArcadeWeapons.Count];
            for(int i=0;i<5;i++)
            {
                int weapon=armoryLoadout[i],level=Mathf.Max(1,armoryLevels[weapon]);heroLevels[weapon]=level;
                slotIcons[i].SetWeapon((DLWArcadeWeaponKind)weapon,level);
                armorySlots[i].text=WeaponName(weapon)+"  ·  "+AT("УР. ","LV. ","SV. ","ST. ")+level;
                slotBadges[i].text=(i+1).ToString("00")+"  ·  "+(i==0?AT("ОСНОВА","BASE","TEMEL","BASIS"):i==armoryTargetSlot?AT("ВЫБРАН","SELECTED","SEÇİLİ","AUSGEWÄHLT"):AT("ИЗМЕНИТЬ","EDIT","DÜZENLE","ÄNDERN"));
                DLWArcadeButtonSkin.Select(armorySlots[i].transform.parent.GetComponent<Button>(),i==armoryTargetSlot);
            }
            armoryHeroShip?.SetLoadout(heroLevels);
            FocusArmoryWeapon(armoryFocused);
        }
        // Parent hook: call after ResetWeapons in StartCampaign; values are copied so shop changes cannot affect an active run.
        internal void ApplyArmoryLoadout(){for(int i=0;i<16;i++)runArmoryLevels[i]=0;for(int i=0;i<5;i++){int w=armoryState==null?StarterDeck[i]:armoryLoadout[i];runArmoryDeck[i]=w;runArmoryLevels[w]=armoryState==null?1:Mathf.Max(1,armoryLevels[w]);}weaponLevel[0]=1;shipGraphic?.SetLoadout(weaponLevel);}
        internal float ArmoryDamageMultiplier(int weapon){int level=weapon>=0&&weapon<16?runArmoryLevels[weapon]:0;return 1f+.04f*Mathf.Max(0,level-1);}
        internal bool IsArmoryWeaponSelected(int weapon){for(int i=0;i<5;i++)if(armoryLoadout[i]==weapon)return true;return false;}
        internal bool IsRunArmoryWeaponSelected(int weapon){for(int i=0;i<5;i++)if(runArmoryDeck[i]==weapon)return true;return false;}
        internal bool IsArmoryLoading(){return armoryInitialLoadPending;}
        private void ShowArmoryTab(int tab){if(tab==3&&armoryTab!=3)armoryPreviousTab=armoryTab;armoryTab=Mathf.Clamp(tab,0,3);for(int i=0;i<armoryTabs.Length;i++)if(armoryTabs[i]!=null)DLWArcadeButtonSkin.Select(armoryTabs[i],i==armoryTab);if(armoryLoadoutPage!=null)armoryLoadoutPage.SetActive(armoryTab==0);if(armoryCollectionPage!=null)armoryCollectionPage.SetActive(armoryTab==1);if(armoryUpgradePage!=null)armoryUpgradePage.SetActive(armoryTab==2);if(armoryTab==3)ShowCrates();else if(armoryCrateModal!=null)armoryCrateModal.SetActive(false);RefreshArmory();}
        private void SetArmoryPage(int page){armoryPage=Mathf.Clamp(page,0,3);RefreshArmory();}
        private void FocusArmoryWeapon(int weapon)
        {
            armoryFocused=Mathf.Clamp(weapon,0,15);
            detailIcon?.SetWeapon((DLWArcadeWeaponKind)armoryFocused,Mathf.Max(1,armoryLevels[armoryFocused]));
            int level=armoryLevels[armoryFocused];
            var progress=ProgressFor(armoryFocused);
            var spec=DLWCorrosionArcadeWeapons.Get((DLWArcadeWeaponKind)armoryFocused);
            string range=T(spec.Range<=.42f?"dlw.worm.range.short":spec.Range<.8f?"dlw.worm.range.medium":"dlw.worm.range.long");
            string availability=progress==null?(Contains(StarterDeck,armoryFocused)?AT("ПРАКТИЧЕСКИЙ НАБОР","PRACTICE SET","ANTRENMAN SETİ","TRAININGSSET"):AT("СПРАВОЧНИК ОРУЖИЯ","WEAPON REFERENCE","SİLAH REHBERİ","WAFFENÜBERSICHT")):
                progress.owned?AT("ГОТОВО К УСТАНОВКЕ","READY TO EQUIP","DONATILMAYA HAZIR","BEREIT ZUM AUSRÜSTEN"):AT("ЕЩЁ НЕ ОТКРЫТО","NOT YET UNLOCKED","HENÜZ AÇILMADI","NOCH NICHT FREIGESCHALTET");
            if(collectionDetail!=null)collectionDetail.text=WeaponName(armoryFocused)+"  ·  "+availability+"\n"+
                T("dlw.worm.weapon.desc."+armoryFocused)+"  ·  "+range;

            string rarity=progress==null?AT("КАТАЛОЖНАЯ СИСТЕМА","CATALOGUE SYSTEM","KATALOG SİSTEMİ","KATALOGSYSTEM"):RarityName(armoryFocused).ToUpperInvariant();
            string levelLine=progress==null?(Contains(StarterDeck,armoryFocused)?AT("ПРАКТИЧЕСКИЙ УРОВЕНЬ 1","PRACTICE LEVEL 1","ANTRENMAN SEVİYESİ 1","TRAININGSSTUFE 1"):AT("СПРАВОЧНЫЙ ОБРАЗЕЦ","REFERENCE PREVIEW","REFERANS ÖNİZLEMESİ","REFERENZVORSCHAU")):
                progress.owned?AT("УРОВЕНЬ ","LEVEL ","SEVİYE ","STUFE ")+level+"  ·  +"+(4*Mathf.Max(0,level-1))+"% "+AT("УРОНА","DAMAGE","HASAR","SCHADEN"):
                AT("НЕ ОТКРЫТО","LOCKED","KİLİTLİ","GESPERRT");
            string copyLine, nextLine;
            if(progress==null){copyLine="";nextLine=AT("Данные прокачки появятся после синхронизации.","Upgrade data appears after synchronization.","Geliştirme verileri eşitlemeden sonra görünür.","Aufrüstdaten erscheinen nach der Synchronisierung.");}
            else if(!progress.owned){copyLine=AT("КОПИИ  0","COPIES  0","KOPYA  0","KOPIEN  0");nextLine=AT("ОТКРЫВАЕТСЯ ИЗ ЯЩИКОВ","UNLOCKED FROM CRATES","SANDIKLARDAN AÇILIR","AUS KISTEN FREISCHALTBAR");}
            else if(progress.nextUpgrade==null){copyLine=AT("КОПИИ  ","COPIES  ","KOPYA  ","KOPIEN  ")+progress.copies;nextLine=AT("МАКСИМАЛЬНЫЙ УРОВЕНЬ","MAXIMUM LEVEL","EN YÜKSEK SEVİYE","MAXIMALE STUFE");}
            else{copyLine=AT("КОПИИ  ","COPIES  ","KOPYA  ","KOPIEN  ")+progress.copies+" / "+progress.nextUpgrade.copies;nextLine=AT("СЛЕДУЮЩИЙ УРОВЕНЬ  ·  ","NEXT LEVEL  ·  ","SONRAKİ SEVİYE  ·  ","NÄCHSTE STUFE  ·  ")+progress.nextUpgrade.priceSolars+" SOL";}
            upgradeRarity.text=rarity;upgradeName.text=WeaponName(armoryFocused);
            upgradeLevel.text=levelLine;upgradeCopies.text=copyLine;
            armoryDetail.text=T("dlw.worm.weapon.desc."+armoryFocused)+"\n"+
                AT("ДИСТАНЦИЯ  ","RANGE  ","MENZİL  ","REICHWEITE  ")+range.ToUpperInvariant();
            float fill=0f;
            if(progress!=null&&progress.owned)fill=progress.nextUpgrade==null?1f:Mathf.Clamp01(progress.copies/(float)Mathf.Max(1,progress.nextUpgrade.copies));
            if(upgradeProgressFill!=null){var rect=upgradeProgressFill.rectTransform;rect.anchorMin=Vector2.zero;rect.anchorMax=new Vector2(fill,1f);rect.offsetMin=rect.offsetMax=Vector2.zero;}
            if(upgradeProgressText!=null)upgradeProgressText.text=nextLine;
            bool duplicate=false;
            for(int i=0;i<5;i++)if(i!=armoryTargetSlot&&armoryLoadout[i]==armoryFocused)duplicate=true;
            armoryAssign.interactable=armoryState!=null&&armoryLevels[armoryFocused]>0&&armoryFocused!=0&&armoryLoadout[armoryTargetSlot]!=armoryFocused&&!duplicate&&!armoryBusy&&!armoryInitialLoadPending;
            armoryAssign.GetComponentInChildren<TMP_Text>().text=armoryFocused==0?AT("БАЗОВАЯ ПУШКА","BASE CANNON","ANA TOP","BASISKANONE"):
                armoryLoadout[armoryTargetSlot]==armoryFocused?AT("УЖЕ В ЭТОМ СЛОТЕ","ALREADY IN THIS SLOT","ZATEN BU YUVADA","BEREITS IN DIESEM PLATZ"):
                duplicate?AT("УЖЕ В КОМПЛЕКТЕ","ALREADY EQUIPPED","ZATEN YÜKTE","BEREITS AUSGERÜSTET"):
                AT("В СЛОТ ","ASSIGN TO SLOT ","YUVAYA ATA ","PLATZ BELEGEN ")+(armoryTargetSlot+1);
            armoryUpgrade.interactable=progress!=null&&progress.owned&&progress.nextUpgrade!=null&&
                progress.copies>=progress.nextUpgrade.copies&&armoryState.wallet!=null&&
                armoryState.wallet.solars>=progress.nextUpgrade.priceSolars&&!armoryBusy&&
                !armoryInitialLoadPending&&CanStart("upgrade:"+armoryFocused)&&!DLWLastLightArcadeArmoryService.EndpointUnavailable;
            armoryUpgrade.GetComponentInChildren<TMP_Text>().text=progress!=null&&progress.nextUpgrade!=null?
                AT("УЛУЧШИТЬ · ","UPGRADE · ","GELİŞTİR · ","AUFRÜSTEN · ")+progress.nextUpgrade.priceSolars+" SOL":AT("УЛУЧШИТЬ","UPGRADE","GELİŞTİR","AUFRÜSTEN");
        }
        private void UpdateArmoryStartButton()
        {
            if(menu==null)return;
            var start=menu.transform.Find("Start");if(start==null)return;
            start.GetComponent<Button>().interactable=!armoryInitialLoadPending;
            start.GetComponentInChildren<TMP_Text>().text=armoryInitialLoadPending?
                AT("Загрузка…","Loading…","Yükleniyor…","Lädt…"):T("dlw.worm.begin");
        }
        private void ToggleFocused(){if(armoryState==null||armoryInitialLoadPending||armoryFocused==0||armoryLevels[armoryFocused]<=0||armoryTargetSlot<1||armoryTargetSlot>4)return;for(int i=0;i<5;i++)if(i!=armoryTargetSlot&&armoryLoadout[i]==armoryFocused)return;armoryLoadout[armoryTargetSlot]=armoryFocused;ShowArmoryTab(0);}
        private void SaveArmory()
        {
            if(armoryState==null||armoryBusy||armoryInitialLoadPending||!CanStart("save"))return;
            string[] values=new string[5];
            for(int i=0;i<5;i++){var progress=ProgressFor(armoryLoadout[i]);if(progress==null)return;values[i]=progress.id;}
            long revision=armoryRevision;
            BeginArmoryOperation("save",id=>DLWLastLightArcadeArmoryService.SaveLoadout(revision,values,id,ApplyArmoryMutation));
        }
        private void UpgradeFocused()
        {
            var progress=ProgressFor(armoryFocused);string operation="upgrade:"+armoryFocused;
            if(progress==null||progress.nextUpgrade==null||armoryBusy||armoryInitialLoadPending||!CanStart(operation))return;
            string weaponId=progress.id;long revision=armoryRevision;
            BeginArmoryOperation(operation,id=>DLWLastLightArcadeArmoryService.UpgradeWeapon(weaponId,revision,id,ApplyArmoryMutation));
        }
        private void OpenCrate(string crateId)
        {
            string operation="crate:"+crateId;
            if(armoryState==null||armoryBusy||armoryInitialLoadPending||!CanStart(operation))return;
            BeginArmoryOperation(operation,id=>DLWLastLightArcadeArmoryService.OpenCrate(crateId,id,ApplyArmoryMutation));
        }
        private bool CanStart(string operation){return string.IsNullOrEmpty(armoryPendingOperation)||armoryPendingOperation==operation;}
        private void BeginArmoryOperation(string operation,Func<string,System.Collections.IEnumerator> build)
        {
            if(armoryBusy)return;
            if(armoryRetryRequest==null)
            {
                armoryPendingOperation=operation;armoryTransactionId=Guid.NewGuid().ToString("N");
                string frozenId=armoryTransactionId;armoryRetryRequest=()=>build(frozenId);
            }
            armoryBusy=true;armoryError=null;
            armoryStatus.text=AT("ОБРАБОТКА…","PROCESSING…","İŞLENİYOR…","WIRD VERARBEITET…");
            RefreshArmory();StartCoroutine(armoryRetryRequest());
        }
        private void ApplyArmoryMutation(long code,DLWArcadeArmoryResponse response)
        {
            armoryBusy=false;
            bool success=response!=null&&response.success&&response.authoritative&&response.state!=null;
            bool definiteRejection=code>=400&&code<500&&code!=408&&code!=429;
            if(success||definiteRejection){armoryRetryRequest=null;armoryTransactionId=null;armoryPendingOperation=null;}
            if(success)armoryError=null;
            ApplyArmoryResponse(code,response);
            if(success&&response.details!=null&&response.details.drops!=null)
            {
                var text=new System.Text.StringBuilder(AT("Получено: ","Received: ","Alınan: ","Erhalten: "));
                foreach(var drop in response.details.drops)
                {
                    if(drop==null)continue;
                    if(text.Length>70)text.Append("\n");
                    text.Append(WeaponName(IndexOf(drop.weaponId))).Append(" ×").Append(drop.copies).Append(" · ");
                }
                crateOutcome.text=text.ToString().TrimEnd(' ', '·');
            }
            else if(!success&&crateOutcome!=null)crateOutcome.text=armoryError;
            if(!success&&!definiteRejection)
            {
                armoryError=AT("Нет подтверждения. Повторите ту же операцию — повторного списания не будет.","No confirmation. Retry the same action; it will not charge twice.","Onay yok. Aynı işlemi yineleyin; ikinci kez ücret alınmaz.","Keine Bestätigung. Aktion wiederholen; keine doppelte Abbuchung.");
                if(armory.activeSelf)RefreshArmory();
            }
        }
        private void CloseArmory(){armoryCrateModal.SetActive(false);armory.SetActive(false);if(armoryOpenedFromResult){result.SetActive(true);result.transform.SetAsLastSibling();}else {menu.SetActive(true);menu.transform.SetAsLastSibling();}}
        private void BuildCrateModal()
        {
            armoryCrateModal=Panel(armoryContent,"CrateChoices",Color.clear,new Vector2(.02f,.035f),new Vector2(.98f,.78f)).gameObject;
            Label(armoryCrateModal.transform,"Eyebrow",AT("СНАБЖЕНИЕ МАСТЕРСКОЙ","WORKSHOP SUPPLY","ATÖLYE TEDARİĞİ","WERKSTATT-VERSORGUNG"),18,TextAlignmentOptions.Left,new Vector2(.02f,.91f),new Vector2(.42f,.97f),new Color(.46f,.76f,.70f));
            Label(armoryCrateModal.transform,"Title",AT("Три уровня поставки","Three supply tiers","Üç tedarik seviyesi","Drei Versorgungsstufen"),28,TextAlignmentOptions.Left,new Vector2(.02f,.84f),new Vector2(.52f,.92f),ArmoryIvory);
            Label(armoryCrateModal.transform,"Support",AT("Карточки оружия для коллекции. Шансы указаны до применения гарантии.","Weapon cards for your collection. Odds are shown before the guarantee.","Koleksiyon için silah kartları. Oranlar garanti uygulanmadan öncedir.","Waffenkarten für die Sammlung. Chancen gelten vor Anwendung der Garantie."),22,TextAlignmentOptions.Left,new Vector2(.50f,.84f),new Vector2(.98f,.94f),new Color(.68f,.75f,.70f));
            for(int i=0;i<3;i++)
            {
                int index=i;float x=.015f+i*.33f;
                var card=Panel(armoryCrateModal.transform,"Crate_"+i,ArmorySteel,new Vector2(x,.105f),new Vector2(x+.305f,.82f));
                string title=i==0?AT("ПОЛЕВОЙ","FIELD","SAHA","FELD"):i==1?AT("АРСЕНАЛЬНЫЙ","ARSENAL","CEPHANELİK","ARSENAL"):AT("КОМАНДНЫЙ","COMMAND","KOMUTA","KOMMANDO");
                Label(card.transform,"Tier","0"+(i+1)+"  ·  "+title,20,TextAlignmentOptions.Left,new Vector2(.065f,.88f),new Vector2(.94f,.96f),new Color(.48f,.76f,.70f));
                var art=new GameObject("Illustration",typeof(RectTransform)).GetComponent<RectTransform>();art.SetParent(card.transform,false);Stretch(art,new Vector2(.14f,.49f),new Vector2(.86f,.87f),Vector2.zero,Vector2.zero);DLWArmoryCrateGraphic.Attach(art,i);
                crateDescriptions[i]=Label(card.transform,"Description","",22,TextAlignmentOptions.TopLeft,new Vector2(.07f,.22f),new Vector2(.93f,.51f),Color.white);
                armoryCrates[i]=Button(card.transform,"Buy",AT("КУПИТЬ","BUY","SATIN AL","KAUFEN"),()=>OpenCrate(crateIds[index]),new Vector2(.07f,.045f),new Vector2(.93f,.18f),Color.white);StylePrimary(armoryCrates[i]);
            }
            crateOutcome=Label(armoryCrateModal.transform,"Outcome","",20,TextAlignmentOptions.Center,new Vector2(.02f,.015f),new Vector2(.98f,.095f),new Color(.68f,.86f,.74f));
            armoryCrateModal.SetActive(false);
        }
        private void ShowCrates(){if(armoryTab!=3)armoryPreviousTab=armoryTab;armoryCrateModal.SetActive(true);RefreshCrates();}
        private void RefreshCrates()
        {
            for(int i=0;i<3;i++)
            {
                if(armoryCrates[i]==null)continue;
                DLWArcadeCrateDto crate=null;
                if(armoryState!=null&&armoryState.crates!=null)foreach(var candidate in armoryState.crates)if(candidate!=null&&candidate.id==crateIds[i])crate=candidate;
                bool affordable=crate!=null&&armoryState.wallet!=null&&armoryState.wallet.solars>=crate.priceSolars;
                armoryCrates[i].interactable=affordable&&!armoryBusy&&!armoryInitialLoadPending&&CanStart("crate:"+crateIds[i])&&!DLWLastLightArcadeArmoryService.EndpointUnavailable;
                crateDescriptions[i].text=crate==null?AT("Цены и шансы появятся после синхронизации.","Prices and odds appear after synchronization.","Fiyatlar ve olasılıklar eşitlemeden sonra görünür.","Preise und Chancen erscheinen nach der Synchronisierung."):AT("КАРТОЧЕК  ","CARDS  ","KART  ","KARTEN  ")+crate.cards+"\n"+CrateText(crate);
                armoryCrates[i].GetComponentInChildren<TMP_Text>().text=AT("КУПИТЬ","BUY","SATIN AL","KAUFEN")+(crate==null?"":"  ·  "+crate.priceSolars+" SOL");
            }
        }
        private static void StylePrimary(Button button)
        {
            if(button==null)return;DLWArcadeButtonSkin.Apply(button);
            var label=button.GetComponentInChildren<TMP_Text>();if(label==null)return;
            label.fontSizeMin=20;label.fontSizeMax=26;label.fontStyle=FontStyles.Normal;label.color=ArmoryInk;
        }
        private static void StyleSecondary(Button button)
        {
            if(button==null)return;DLWArcadeButtonSkin.Apply(button);
            var label=button.GetComponentInChildren<TMP_Text>();if(label==null)return;
            label.fontSizeMin=18;label.fontSizeMax=24;label.fontStyle=FontStyles.Normal;
        }
        private static bool Contains(int[] values,int value)
        {
            if(values==null)return false;for(int i=0;i<values.Length;i++)if(values[i]==value)return true;return false;
        }
        private static int IndexOf(string id){if(string.IsNullOrEmpty(id))return 0;for(int i=0;i<16;i++)if(string.Equals(id,((DLWArcadeWeaponKind)i).ToString(),StringComparison.OrdinalIgnoreCase))return i;return 0;}
        private DLWArcadeWeaponProgressDto ProgressFor(int index){if(armoryState==null||armoryState.weapons==null)return null;foreach(var progress in armoryState.weapons)if(progress!=null&&progress.index==index)return progress;return null;}
        private string CrateText(DLWArcadeCrateDto crate)
        {
            if(crate==null||crate.odds==null)return AT("Данные недоступны","Data unavailable","Veri yok","Daten fehlen");
            string guarantee=crate.guarantee=="epic"?AT("эпическая или выше","epic or better","epik veya üstü","episch oder besser"):
                crate.guarantee=="rare"?AT("редкая или выше","rare or better","nadir veya üstü","selten oder besser"):
                AT("нет","none","yok","keine");
            return AT("ГАРАНТИЯ  ","GUARANTEE  ","GARANTİ  ","GARANTIE  ")+guarantee.ToUpperInvariant()+"\n"+
                AT("ОБЫЧН. ","COMMON ","SIRADAN ","GEWÖHNLICH ")+crate.odds.commonPercent+"%  ·  "+
                AT("РЕДК. ","RARE ","NADİR ","SELTEN ")+crate.odds.rarePercent+"%\n"+
                AT("ЭПИЧ. ","EPIC ","EPİK ","EPISCH ")+crate.odds.epicPercent+"%  ·  "+
                AT("ЛЕГЕНД. ","LEGENDARY ","EFSANEVİ ","LEGENDÄR ")+crate.odds.legendaryPercent+"%";
        }
        private string WeaponName(int w){return T(DLWCorrosionArcadeWeapons.NameKey((DLWArcadeWeaponKind)w));}
        private Color RarityColor(int w,float a=1f){int r=RarityTier(w);return r==0?new Color(.32f,.55f,.62f,a):r==1?new Color(.32f,.72f,.43f,a):r==2?new Color(.42f,.35f,.78f,a):new Color(.93f,.62f,.20f,a);}
        private string RarityName(int w){int r=RarityTier(w);return r==0?AT("обычная","common","sıradan","gewöhnlich"):r==1?AT("редкая","rare","nadir","selten"):r==2?AT("эпическая","epic","epik","episch"):AT("легендарная","legendary","efsanevi","legendär");}
        private int RarityTier(int w){var progress=ProgressFor(w);string rarity=progress==null?null:progress.rarity;if(string.Equals(rarity,"rare",StringComparison.OrdinalIgnoreCase))return 1;if(string.Equals(rarity,"epic",StringComparison.OrdinalIgnoreCase))return 2;if(string.Equals(rarity,"legendary",StringComparison.OrdinalIgnoreCase))return 3;return 0;}
        private static string AT(string ru,string en,string tr,string de){var l=AppSettings.I==null?GameLanguage.Russian:AppSettings.I.Language;return l==GameLanguage.English?en:l==GameLanguage.Turkish?tr:l==GameLanguage.German?de:ru;}
    }
}
