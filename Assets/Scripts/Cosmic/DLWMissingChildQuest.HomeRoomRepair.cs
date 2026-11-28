using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using MahjongGame.Networking;
using MahjongGame.Monetization;
namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWMissingChildQuest
    {
        [Serializable] private sealed class HomeRepairRequest
        {
            public string action,characterId,room,transactionId,adTicket,quoteId;
            public int amount,expectedPrice,expectedLevel;
        }
        [Serializable] private sealed class HomeRepairRoom
        { public bool restored,mechanicsUnlocked,canMaintainWithScrap,contractActive,contractPaused,canServiceOnce,canStartContract,contractBlockedByHome;public string status;public long readyAt;
          public int remainingSeconds,maxDurability,secondsToEmpty,maintenanceScrapCost;
          public int serviceOncePrice,contractPrice,contractDailyPrice,contractDurationSeconds,contractRemainingSeconds;
          public long contractExpiresAtUnix,billingNextResetAtUnix;public float durability; }
        [Serializable] private sealed class HomeContractOffer
        {
            public bool active,paused,canStart;public string conflict;public long expiresAtUnix;
            public int remainingSeconds,price,dailyPrice,durationSeconds,requiredScrap;
        }
        [Serializable] private sealed class HomeRepairRooms
        { public HomeRepairRoom bedroom,hygiene,personalStorage; }
        [Serializable] private sealed class HomeShelfUpgrade {public int level,capacity,cost,durationSeconds;}
        [Serializable] private sealed class HomeRepairShelf
        {public int metalScrap,shipMetalScrap,capacity,upgradeLevel,upgradeTargetLevel,upgradeRemainingSeconds;public long upgradeReadyAtUnix;
         public bool upgradeInstalling,canUpgrade;public HomeShelfUpgrade nextUpgrade;}
        [Serializable] private sealed class HomeRepairQuote
        {
            public int amount,totalSolars,stock,baseTotalSolars,needPriceAdjustmentSolars;
            public float purchasePricePercent;
            public string quoteId;
        }
        [Serializable] private sealed class HomeRepairResponse
        {
            public bool success,verified,claimed,duplicate;
            public string error,adTicket;
            public string serverTime;
            public HomeRepairRooms rooms;
            public HomeContractOffer homeContract;
            public HomeRepairShelf shelf;
            public HomeRepairQuote quote;
            public HomeRoomRestoration homeRoomRestoration;
            public DLWOnlineImperialWalletSnapshot wallet;
            public DLWOnlineCapsuleCargoSnapshot shipCargo;
        }
        private sealed class HomeRepairView
        {
            public RectTransform page;
            public string room,character,token,ticket,pendingAction,pendingTransaction,adPrepareTransaction,adClaimTransaction,lastError,lastDiagnostic;
            public int quoteShelfStock,quoteRequestAmount,pendingAmount,operationSerial;
            public bool busy,storage,videoCompleted,miranMode,resolvingMiranPayment,homeContractMode,upgradesMode;
            public string confirmedServiceAction,upgradeSection="management";
            public int confirmedUpgradeLevel;
            public int confirmedServicePrice,confirmedServiceScrap,pendingExpectedPrice;
            public TMP_Text serviceSummary,onceDescription,contractDescription;
            public Button serviceOnce,contractStart,contractCancel;
            public HomeRepairResponse state;
            public HomeRepairQuote quote;
            public float receivedAt;
            public TMP_Text status,amount,price,note,adLabel,adDescription;
            public Button repair,buy,ad,deposit,withdraw,refreshQuote;
            public TMP_InputField quantity;
            public TMP_Text freeLabel;public Image stockFill;
            public readonly Dictionary<Button,bool> headers=new Dictionary<Button,bool>();
        }
        private static string RepairText(string key)=>DLWHomeRoomRepairLocalization.Text(key);
        private static string RepairQuoteBreakdown(HomeRepairQuote quote)
        {
            if(quote==null || quote.needPriceAdjustmentSolars==0)return null;
            string adjustment=quote.needPriceAdjustmentSolars>0?"+"+quote.needPriceAdjustmentSolars:quote.needPriceAdjustmentSolars.ToString();
            return GameLocalization.Format("dlw.active_effects.price_breakdown",quote.baseTotalSolars,adjustment,quote.totalSolars);
        }
        private static string RepairError(string error)=>RepairText(error switch
        {
            "active-character-required"=>"error_character",
            "gift-home-required"=>"error_home",
            "warm-seam-dock-required"=>"error_dock",
            "shelf-upgrade-running"=>"shelf_upgrade_installing",
            "shelf-upgrade-maxed"=>"shelf_upgrade_max",
            "shelf-upgrade-quote-changed"=>"service_price_changed",
            "home-rooms-restoration-required"=>"home_contract_restore_first",
            "home-individual-contract-active"=>"home_contract_individual_conflict",
            "home-contract-active"=>"home_contract_covers_room",
            "home-room-service-price-changed" or "home-room-service-quote-changed"=>"service_price_changed",
            "not-enough-solars" or "insufficient-solars" or "not-enough-sol" or "solars-required"=>"service_need_sol",
            "room-repair-scrap-required" or "not-enough-scrap"=>"need_scrap",
            "home-room-contract-inactive"=>"contract_inactive",
            "home-room-mechanics-required"=>"mechanics_required",
            "home-room-maintenance-not-needed"=>"condition_full",
            "active-ship-required"=>"error_ship",
            "invalid-session"=>"error_session",
            "shelf-capacity-exceeded" or "shelf-full" or "shelf-capacity-required" or "room-shelf-capacity-required"=>"shelf_full",
            "shelf-ad-capacity-required"=>"need_100_space",
            _=>"sync_error"
        });
        private static string RepairRoomId(string room)=>room=="hygiene_room"?"hygiene":room=="personal_storage"?"personalStorage":room;
        private HomeRepairRoom RepairRoom(HomeRepairView view)=>view.room switch
        {"hygiene"=>view.state?.rooms?.hygiene,"personalStorage"=>view.state?.rooms?.personalStorage,_=>view.state?.rooms?.bedroom};
        private bool RepairViewCurrent(HomeRepairView view)=>view.page!=null && view.character==DLWOnlineCharacterRosterService.ActiveCharacterId && view.token==ProfileService.GetCurrentSessionToken();
        private static Image RepairCard(RectTransform parent,string name,Vector2 min,Vector2 max)
        {
            var image=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();image.transform.SetParent(parent,false);
            DLWMarketUi.SetAnchors(image.rectTransform,min,max);DLWRadaMobileDialogue.StylePanel(image);return image;
        }
        private static TMP_Text RepairLabel(RectTransform parent,string name,string text,float size,Vector2 min,Vector2 max)
        {
            var label=DLWObjectWindowUi.Label(parent,name,text,size,min,max);label.enableAutoSizing=false;
            label.textWrappingMode=TextWrappingModes.Normal;label.color=new Color(.94f,.90f,.81f);label.alignment=TextAlignmentOptions.MidlineLeft;return label;
        }
        private static Button RepairButton(RectTransform parent,string name,string text,Vector2 min,Vector2 max,Action click)
        {
            var button=DLWObjectWindowUi.Button(parent,name,text,()=>click(),min,max);DLWRadaMobileDialogue.StyleButton(button);
            var label=button.GetComponentInChildren<TMP_Text>(true);label.fontSize=36;label.enableAutoSizing=false;
            label.textWrappingMode=TextWrappingModes.Normal;label.alignment=TextAlignmentOptions.Center;label.margin=new Vector4(18,6,18,6);
            DLWStationClickSound.Bind(button);return button;
        }
        private HomeRepairView CreateRepairView(RectTransform owner,string name,string title,string room,bool storage)
        {
            if(owner==null || owner.Find(name)!=null)return null;
            var view=new HomeRepairView{room=RepairRoomId(room),storage=storage,character=DLWOnlineCharacterRosterService.ActiveCharacterId,token=ProfileService.GetCurrentSessionToken()};
            view.page=StationSection(owner,name,title,()=>{if(view.busy)return;view.page.gameObject.SetActive(false);Destroy(view.page.gameObject);});
            StyleHomeInspectionFrame(view.page);
            view.page.gameObject.AddComponent<DLWHomeRepairWindowLifetime>().Release=()=>LockRepairHeaders(view,false);return view;
        }
        private IEnumerator SyncHomeRoomRestoration(RectTransform owner)
        {
            if(owner==null || !NewHomeGiftActive)yield break;
            var view=new HomeRepairView{page=owner,character=DLWOnlineCharacterRosterService.ActiveCharacterId,token=ProfileService.GetCurrentSessionToken()};
            while(RepairViewCurrent(view) && owner.gameObject.activeInHierarchy)
            {
                HomeRepairResponse response=null;yield return SendHomeRepair(view,new HomeRepairRequest{action="status"},value=>response=value);
                if(RepairViewCurrent(view) && response?.success==true)ApplyHomeRepairAuthority(response);
                yield return new WaitForSecondsRealtime(3f);
            }
        }
        private static string homeShelfVisualOwner;
        private static int homeShelfVisualStock;
        private static HomeRepairRooms homeVisualRooms;
        private static float homeVisualReceivedAt;
        internal static int HomeRoomRepairRemaining(string room)
        {
            if(homeShelfVisualOwner!=DLWOnlineCharacterRosterService.ActiveCharacterId+"|"+ProfileService.GetCurrentSessionToken())return 0;
            var state=room=="hygiene_room"?homeVisualRooms?.hygiene:room=="personal_storage"?homeVisualRooms?.personalStorage:homeVisualRooms?.bedroom;
            return state==null || state.restored?0:Mathf.Max(0,state.remainingSeconds-Mathf.FloorToInt(Time.realtimeSinceStartup-homeVisualReceivedAt));
        }
        internal static int HomeShelfVisualStock=>homeShelfVisualOwner==DLWOnlineCharacterRosterService.ActiveCharacterId+"|"+ProfileService.GetCurrentSessionToken()?homeShelfVisualStock:0;
        private string homeRepairSnapshotOwner;
        private DateTimeOffset homeRepairSnapshotTime;
        private void ApplyHomeRepairAuthority(HomeRepairResponse response)
        {
            string owner=DLWOnlineCharacterRosterService.ActiveCharacterId+"|"+ProfileService.GetCurrentSessionToken();
            if(homeRepairSnapshotOwner!=owner){homeRepairSnapshotOwner=owner;homeRepairSnapshotTime=DateTimeOffset.MinValue;}
            if(DateTimeOffset.TryParse(response.serverTime,out var timestamp))
            {
                if(timestamp<homeRepairSnapshotTime)return;
                homeRepairSnapshotTime=timestamp;
            }
            if(response.rooms!=null){homeVisualRooms=response.rooms;homeVisualReceivedAt=Time.realtimeSinceStartup;}
            if(response.shelf!=null){homeShelfVisualOwner=owner;homeShelfVisualStock=Mathf.Max(0,response.shelf.metalScrap);}
            if(response.wallet!=null)DLWImperialCurrencyService.ApplyServer(response.wallet);
            if(response.shipCargo!=null)DLWOnlineCapsuleCargoRuntime.Apply(response.shipCargo);
            if(response.homeRoomRestoration!=null)
                ApplyNewHomeGiftResponse(new NewHomeResponse{success=true,homeGiftGranted=true,homeGiftStage=Mathf.Max(3,NewHomeGiftStage),stage=9,homeRoomRestoration=response.homeRoomRestoration});
        }
        private void OpenHomeRoomRepairWindow(RectTransform owner,string room,string art)
        {
            var view=CreateRepairView(owner,"HomeRoomInspection",HomeGiftText(room),room,false);if(view==null)return;
            var page=view.page;
            var main=RepairCard(page,"RoomRestoration",new Vector2(.035f,.36f),new Vector2(.595f,.84f)).rectTransform;
            RepairLabel(main,"Heading",RepairText("restore_room"),48,new Vector2(.05f,.77f),new Vector2(.95f,.96f)).color=new Color(1f,.8f,.48f);
            RepairLabel(main,"Description",RepairText("repair_description"),36,new Vector2(.05f,.55f),new Vector2(.95f,.76f));
            var scrap=new GameObject("ScrapIcon",typeof(RectTransform),typeof(Image)).GetComponent<Image>();scrap.transform.SetParent(main,false);
            scrap.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_metal_scrap_cargo_v1");scrap.preserveAspect=true;scrap.raycastTarget=false;
            DLWMarketUi.SetAnchors(scrap.rectTransform,new Vector2(.055f,.28f),new Vector2(.21f,.52f));
            view.amount=RepairLabel(main,"Resource",RepairText("scrap_cost"),46,new Vector2(.24f,.29f),new Vector2(.95f,.53f));
            view.repair=RepairButton(main,"StartRepair",RepairText("repair_start"),new Vector2(.05f,.045f),new Vector2(.95f,.25f),()=>StartCoroutine(HomeRepairMutation(view,RepairRoom(view)?.restored==true?"maintenance_repair":"repair_start")));
            var market=RepairCard(page,"KeremPurchase",new Vector2(.035f,.075f),new Vector2(.595f,.335f)).rectTransform;
            RepairLabel(market,"Heading",RepairText("buy_scrap"),40,new Vector2(.05f,.67f),new Vector2(.95f,.95f)).color=new Color(1f,.8f,.48f);
            view.price=RepairLabel(market,"KeremQuote",RepairText("kerem_live_price"),32,new Vector2(.05f,.36f),new Vector2(.95f,.66f));
            view.buy=RepairButton(market,"BuyScrap",RepairText("request_price"),new Vector2(.05f,.06f),new Vector2(.95f,.34f),()=>StartCoroutine(BuyRepairScrap(view)));
            var pictureCard=RepairCard(page,"RoomPreview",new Vector2(.62f,.49f),new Vector2(.965f,.84f)).rectTransform;
            var preview=RoomPreview(pictureCard,art,new Vector2(.04f,.19f),new Vector2(.96f,.95f));DLWHomeRepairTape.Attach(preview,room);
            view.status=RepairLabel(pictureCard,"RoomState",RepairText("loading"),30,new Vector2(.04f,.015f),new Vector2(.96f,.19f));
            var video=RepairCard(page,"VideoRestoration",new Vector2(.62f,.075f),new Vector2(.965f,.465f)).rectTransform;
            RepairLabel(video,"Heading",RepairText("ad_title"),40,new Vector2(.055f,.71f),new Vector2(.945f,.95f)).color=new Color(1f,.8f,.48f);
            view.adDescription=RepairLabel(video,"Description",RepairText("ad_description"),32,new Vector2(.055f,.38f),new Vector2(.945f,.71f));
            view.ad=RepairButton(video,"RestoreWithVideo",RepairText("ad_loading"),new Vector2(.045f,.07f),new Vector2(.955f,.35f),()=>StartCoroutine(RestoreRoomWithAd(view)));
            AddRewardedVideoButtonIcon(view.ad);view.adLabel=view.ad.GetComponentInChildren<TMP_Text>(true);
            view.adLabel.fontSize=32;view.adLabel.textWrappingMode=TextWrappingModes.Normal;view.adLabel.margin=new Vector4(4,3,4,3);
            view.note=RepairLabel(page,"OperationStatus","",28,new Vector2(.05f,.015f),new Vector2(.95f,.068f));view.note.alignment=TextAlignmentOptions.Center;
            if(!NewHomeGiftActive)
            {
                view.state=new HomeRepairResponse{success=true,rooms=new HomeRepairRooms{bedroom=new HomeRepairRoom{restored=true},hygiene=new HomeRepairRoom{restored=true},personalStorage=new HomeRepairRoom{restored=true}},shelf=new HomeRepairShelf()};
                RenderRepairView(view);return;
            }
            MonetizationService.Ensure().CanShowHomeRoomRestorationRewardedAd();
            RenderRepairView(view);StartCoroutine(PollRepairView(view));StartCoroutine(PrepareRoomVideo(view));
        }
        private void OpenHomeScrapShelf(RectTransform owner)
        {
            var view=CreateRepairView(owner,"HomeScrapShelf",GameLocalization.Text("dlw.home.maintenance.scrap_title"),"",true);if(view==null)return;
            var panel=RepairCard(view.page,"ShelfStorage",new Vector2(.035f,.09f),new Vector2(.52f,.84f)).rectTransform;
            RepairLabel(panel,"Heading",RepairText("shelf_title"),48,new Vector2(.06f,.84f),new Vector2(.94f,.97f)).alignment=TextAlignmentOptions.Center;
            var icon=new GameObject("ScrapIcon",typeof(RectTransform),typeof(Image)).GetComponent<Image>();icon.transform.SetParent(panel,false);
            icon.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_metal_scrap_cargo_v1");icon.preserveAspect=true;icon.raycastTarget=false;
            DLWMarketUi.SetAnchors(icon.rectTransform,new Vector2(.08f,.60f),new Vector2(.29f,.83f));
            view.amount=RepairLabel(panel,"StoredAmount",RepairText("loading"),60,new Vector2(.34f,.67f),new Vector2(.94f,.83f));
            view.status=RepairLabel(panel,"ShipAmount","",36,new Vector2(.34f,.55f),new Vector2(.94f,.67f));
            var track=new GameObject("CapacityTrack",typeof(RectTransform),typeof(Image)).GetComponent<Image>();track.transform.SetParent(panel,false);
            DLWMarketUi.SetAnchors(track.rectTransform,new Vector2(.08f,.50f),new Vector2(.92f,.525f));track.color=new Color(.1f,.14f,.12f);track.raycastTarget=false;
            view.stockFill=new GameObject("CapacityFill",typeof(RectTransform),typeof(Image)).GetComponent<Image>();view.stockFill.transform.SetParent(track.transform,false);view.stockFill.raycastTarget=false;
            RepairLabel(panel,"QuantityCaption",RepairText("quantity"),30,new Vector2(.08f,.44f),new Vector2(.92f,.49f));
            view.quantity=CreateShelfQuantity(panel);DLWMarketUi.SetAnchors(view.quantity.GetComponent<RectTransform>(),new Vector2(.08f,.32f),new Vector2(.92f,.43f));
            view.deposit=RepairButton(panel,"Deposit",RepairText("deposit"),new Vector2(.08f,.15f),new Vector2(.47f,.28f),()=>StartCoroutine(HomeRepairMutation(view,"shelf_deposit",ShelfQuantity(view))));
            view.withdraw=RepairButton(panel,"Withdraw",RepairText("withdraw"),new Vector2(.53f,.15f),new Vector2(.92f,.28f),()=>StartCoroutine(HomeRepairMutation(view,"shelf_withdraw",ShelfQuantity(view))));
            view.freeLabel=RepairLabel(panel,"FreeCapacity","",30,new Vector2(.08f,.035f),new Vector2(.92f,.13f));view.freeLabel.alignment=TextAlignmentOptions.Center;
            var market=RepairCard(view.page,"ShelfKeremMarket",new Vector2(.545f,.43f),new Vector2(.965f,.84f)).rectTransform;
            RepairLabel(market,"Heading",RepairText("kerem"),44,new Vector2(.05f,.77f),new Vector2(.95f,.95f)).color=new Color(1f,.8f,.48f);
            RepairLabel(market,"Supplier",RepairText("shelf_market_description"),32,new Vector2(.05f,.56f),new Vector2(.95f,.77f));
            view.price=RepairLabel(market,"KeremQuote",RepairText("kerem_live_price"),32,new Vector2(.05f,.31f),new Vector2(.95f,.56f));
            view.buy=RepairButton(market,"ShelfMarketBuy",RepairText("request_quote_short"),new Vector2(.05f,.065f),new Vector2(.66f,.28f),()=>StartCoroutine(BuyRepairScrap(view)));
            view.refreshQuote=RepairButton(market,"RefreshKeremQuote",RepairText("refresh_quote"),new Vector2(.70f,.065f),new Vector2(.95f,.28f),()=>{if(view.busy)return;view.quote=null;StartCoroutine(BuyRepairScrap(view));});
            view.refreshQuote.GetComponentInChildren<TMP_Text>(true).fontSize=28;
            var video=RepairCard(view.page,"ShelfVideoRefill",new Vector2(.545f,.09f),new Vector2(.965f,.405f)).rectTransform;
            RepairLabel(video,"Heading",RepairText("shelf_ad_title"),38,new Vector2(.05f,.70f),new Vector2(.95f,.95f)).color=new Color(1f,.8f,.48f);
            view.adDescription=RepairLabel(video,"Description",string.Format(RepairText("shelf_ad_description"),200),28,new Vector2(.05f,.38f),new Vector2(.95f,.70f));
            view.ad=RepairButton(video,"ShelfVideo",RepairText("ad_loading"),new Vector2(.05f,.065f),new Vector2(.95f,.33f),()=>StartCoroutine(RestoreRoomWithAd(view)));
            AddRewardedVideoButtonIcon(view.ad);view.adLabel=view.ad.GetComponentInChildren<TMP_Text>(true);view.adLabel.fontSize=30;
            view.adLabel.textWrappingMode=TextWrappingModes.Normal;view.adLabel.margin=new Vector4(4,3,4,3);
            view.note=RepairLabel(view.page,"ShelfNote",RepairText("shelf_only"),28,new Vector2(.05f,.015f),new Vector2(.95f,.075f));view.note.alignment=TextAlignmentOptions.Center;
            MonetizationService.Ensure().CanShowHomeRoomRestorationRewardedAd();
            RenderRepairView(view);StartCoroutine(PollRepairView(view));StartCoroutine(PrepareRoomVideo(view));
        }
        private static TMP_InputField CreateShelfQuantity(RectTransform panel)
        {
            var root=RepairCard(panel,"Quantity",new Vector2(.06f,.15f),new Vector2(.34f,.31f)).rectTransform;
            var text=RepairLabel(root,"Text","100",40,new Vector2(.08f,.06f),new Vector2(.92f,.94f));text.alignment=TextAlignmentOptions.Center;
            var input=root.gameObject.AddComponent<TMP_InputField>();input.textViewport=root;input.textComponent=text;
            input.targetGraphic=root.GetComponent<Image>();input.contentType=TMP_InputField.ContentType.IntegerNumber;input.characterLimit=6;input.text="100";return input;
        }
        private static int ShelfQuantity(HomeRepairView view)=>int.TryParse(view.quantity?.text,out int amount)?Mathf.Max(0,amount):0;
        private void RenderRepairView(HomeRepairView view)
        {
            if(view.upgradesMode){RenderHomeUpgradeWorkbench(view);return;}
            if(view.miranMode){RenderMiranHomeService(view);return;}
            if(!RepairViewCurrent(view))return;
            int stock=view.state?.shelf?.metalScrap??0,ship=view.state?.shelf?.shipMetalScrap??0;
            bool loaded=view.state?.success==true;
            if(view.storage)
            {
                int capacity=view.state?.shelf?.capacity>0?view.state.shelf.capacity:200;
                int free=Mathf.Max(0,capacity-stock);
                view.amount.text=loaded?stock+" / "+capacity+" "+RepairText("units"):RepairText(view.lastError==null?"loading":"unavailable");
                view.status.text=RepairText("ship_stock")+": "+(loaded?ship.ToString():"—");
                view.deposit.interactable=loaded && !view.busy && ship>0 && free>0;
                view.withdraw.interactable=loaded && !view.busy && stock>0;
                view.freeLabel.text=RepairText("free_space")+": "+(loaded?free.ToString():"—");
                DLWMarketUi.SetAnchors(view.stockFill.rectTransform,Vector2.zero,new Vector2(Mathf.Clamp01((float)stock/capacity),1));
                view.stockFill.color=stock>capacity?new Color(.9f,.4f,.3f):new Color(.85f,.68f,.33f);
                int requested=ShelfQuantity(view),rounded=((requested+24)/25)*25;
                if(view.quote!=null && (view.quoteShelfStock!=stock || view.quoteRequestAmount!=requested))view.quote=null;
                bool hasStock=view.quote==null || view.quote.stock>=view.quote.amount;
                view.buy.interactable=loaded && !view.busy && requested>0 && rounded<=free && hasStock;
                view.refreshQuote.interactable=loaded && !view.busy && requested>0 && rounded<=free;
                string quoteBreakdown=RepairQuoteBreakdown(view.quote);
                view.price.text=view.quote!=null?view.quote.amount+" "+RepairText("units")+
                    (quoteBreakdown==null?" · "+view.quote.totalSolars+" SOL":"\n"+quoteBreakdown)+
                    "\n"+RepairText("kerem_stock")+": "+view.quote.stock:RepairText("kerem_live_price");
                view.buy.GetComponentInChildren<TMP_Text>(true).text=!hasStock?RepairText("kerem_empty"):view.quote!=null?RepairText("buy")+" · "+view.quote.totalSolars+" SOL":RepairText("request_quote_short");
                bool ready=view.videoCompleted || MonetizationService.Ensure().CanShowHomeRoomRestorationRewardedAd();
                view.ad.interactable=loaded && !view.busy && free>=100 && !string.IsNullOrEmpty(view.ticket) && ready;
                view.adLabel.text=free<100 && loaded?RepairText("need_100_space"):view.videoCompleted?RepairText("claim_video"):ready?RepairText("shelf_watch"):RepairText("ad_loading");
                view.adDescription.text=string.Format(RepairText("shelf_ad_description"),capacity);return;
            }
            var state=RepairRoom(view);bool restored=state?.restored==true || !NewHomeGiftActive;
            if(restored){RenderHomeRoomMaintenance(view,state,stock);return;}
            int remaining=Mathf.Max(0,(state?.remainingSeconds??0)-Mathf.FloorToInt(Time.realtimeSinceStartup-view.receivedAt));
            bool running=state?.status=="repairing" || state?.status=="running" || (state?.readyAt??0)>0 && !restored;
            view.status.text=!loaded?RepairText(view.lastError==null?"loading":"unavailable"):restored?RepairText("restored"):running?RepairText("repairing")+" "+remaining/60+":"+(remaining%60).ToString("00"):RepairText("not_restored");
            view.status.color=restored?new Color(.45f,.90f,.58f):running?new Color(1f,.8f,.48f):new Color(.94f,.90f,.81f);
            view.amount.text=RepairText("scrap_cost")+"\n"+RepairText("shelf_stock")+": "+(loaded?stock.ToString():"—");
            view.repair.interactable=loaded && !view.busy && !restored && !running && stock>=100;
            view.repair.GetComponentInChildren<TMP_Text>(true).text=restored?RepairText("restored"):running?view.status.text:RepairText("repair_start");
            int missing=Mathf.Max(0,100-stock);
            if(view.quote!=null && (view.quoteShelfStock!=stock || missing==0))view.quote=null;
            view.buy.interactable=loaded && !view.busy && !restored && !running && missing>0;
            string roomQuoteBreakdown=RepairQuoteBreakdown(view.quote);
            view.price.text=view.quote!=null?RepairText("kerem")+" · "+view.quote.amount+" "+RepairText("units")+
                (roomQuoteBreakdown==null?" · "+view.quote.totalSolars+" SOL":"\n"+roomQuoteBreakdown):RepairText("kerem_live_price");
            view.buy.GetComponentInChildren<TMP_Text>(true).text=view.quote!=null && view.quote.stock<view.quote.amount?RepairText("refresh_quote"):view.quote!=null?RepairText("buy")+" · "+view.quote.totalSolars+" SOL":RepairText("request_price");
            bool adReady=view.videoCompleted || MonetizationService.Ensure().CanShowHomeRoomRestorationRewardedAd();
            view.adDescription.text=RepairText(running?"ad_finish_description":"ad_description");
            view.ad.interactable=loaded && !view.busy && !restored && !string.IsNullOrEmpty(view.ticket) && adReady;
            view.adLabel.text=restored?RepairText("restored"):view.videoCompleted?RepairText("claim_video"):adReady?RepairText("watch_restore"):RepairText("ad_loading");
        }
        private IEnumerator PollRepairView(HomeRepairView view)
        {
            while(RepairViewCurrent(view))
            {
                if(!view.busy)
                {
                    int serial=view.operationSerial;
                    HomeRepairResponse response=null;yield return SendHomeRepair(view,new HomeRepairRequest{action="status"},value=>response=value);
                    if(!RepairViewCurrent(view))yield break;
                    if(serial==view.operationSerial)
                    {
                        if(response?.success==true)
                        {if(view.lastError!=null)view.note.text=view.storage?RepairText("shelf_only"):"";view.lastError=null;ApplyRepairResponse(view,response);}
                        else {view.lastError=response?.error??"network-error";view.note.text=RepairError(view.lastError);}
                    }
                }
                float until=Time.realtimeSinceStartup+3f;
                while(RepairViewCurrent(view) && Time.realtimeSinceStartup<until){RenderRepairView(view);yield return new WaitForSecondsRealtime(.25f);}
            }
        }
        private void ApplyRepairResponse(HomeRepairView view,HomeRepairResponse response)
        {
            if(!RepairViewCurrent(view) || response?.success!=true)return;
            if(DateTimeOffset.TryParse(view.state?.serverTime,out var previousTime) && DateTimeOffset.TryParse(response.serverTime,out var responseTime) && responseTime<previousTime)return;
            bool wasRestored=RepairRoom(view)?.restored==true;
            if(response.rooms!=null){view.state=response;view.receivedAt=Time.realtimeSinceStartup;}
            else if(view.state!=null && response.shelf!=null)view.state.shelf=response.shelf;
            ApplyHomeRepairAuthority(response);
            if(!view.storage && !view.miranMode && !wasRestored && RepairRoom(view)?.restored==true)view.note.text=RepairText("restored");
            RenderRepairView(view);
        }
        private IEnumerator SendHomeRepair(HomeRepairView view,HomeRepairRequest payload,Action<HomeRepairResponse> completed)
        {
            if(!RepairViewCurrent(view)){completed(null);yield break;}
            payload.characterId=view.character;if(string.IsNullOrEmpty(payload.room))payload.room=view.room;
            using var request=new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,"/dynasty/world/characters/home-room-restoration"),"POST");
            request.uploadHandler=new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));request.downloadHandler=new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type","application/json");BackendEndpoints.ApplyClientVersionHeaders(request);ProfileService.ApplySessionAuthorization(request,view.token);request.timeout=12;
            yield return request.SendWebRequest();
            if(!RepairViewCurrent(view)){completed(null);yield break;}
            HomeRepairResponse response=null;
            try{response=JsonUtility.FromJson<HomeRepairResponse>(request.downloadHandler.text);}catch(ArgumentException){}
            string diagnostic=response?.success==true?null:request.responseCode+" "+(response?.error??request.result.ToString());
            if(diagnostic!=null && diagnostic!=view.lastDiagnostic)
                Debug.LogWarning("[HomeRoomRestoration] "+payload.action+": "+diagnostic);
            view.lastDiagnostic=diagnostic;completed(response);
        }
        private IEnumerator HomeRepairMutation(HomeRepairView view,string action,int amount=0)
        {
            if((action=="shelf_deposit" || action=="shelf_withdraw") && amount<=0)
            {view.note.text=RepairText("enter_quantity");yield break;}
            if(view.busy || !RepairViewCurrent(view))yield break;view.busy=true;view.operationSerial++;if(view.miranMode)LockRepairHeaders(view,true);RenderRepairView(view);
            if(view.pendingAction!=action || view.pendingAmount!=amount || string.IsNullOrEmpty(view.pendingTransaction))
            {view.pendingAction=action;view.pendingAmount=amount;view.pendingExpectedPrice=view.miranMode?view.confirmedServicePrice:0;view.pendingTransaction=Guid.NewGuid().ToString("N");}
            if(view.miranMode)SavePendingMiranPayment(view);
            HomeRepairResponse result=null;
            yield return SendHomeRepair(view,new HomeRepairRequest{action=action,amount=amount,transactionId=view.pendingTransaction,
                expectedPrice=view.pendingExpectedPrice,expectedLevel=view.upgradesMode?view.confirmedUpgradeLevel:0},value=>result=value);
            if(!RepairViewCurrent(view))yield break;view.busy=false;if(view.miranMode)LockRepairHeaders(view,false);
            if(result!=null){view.pendingTransaction=null;if(view.miranMode){PlayerPrefs.DeleteKey(MiranPaymentKey(view));PlayerPrefs.Save();}}
            if(view.miranMode){view.confirmedServiceAction=null;if(result?.success==true){ApplyRepairResponse(view,result);view.note.text=RepairText(action=="upgrade_start"?"shelf_upgrade_started":(action=="contract_cancel" || action=="home_contract_cancel")?"contract_stopped":"miran_service_done");}else view.note.text=result==null?RepairText("service_payment_pending"):RepairError(result.error);RenderRepairView(view);
                if(result==null && !view.resolvingMiranPayment)StartCoroutine(ResumeMiranPayment(view));yield break;}
            if(result?.success==true){ApplyRepairResponse(view,result);view.note.text=RepairText(action=="maintenance_repair"?"maintenance_done":action=="repair_start"?"repair_started":"transfer_done");if(action=="repair_start" || action=="maintenance_repair")PlayQuestSound();}
            else view.note.text=result?.error=="mechanics-required" || result?.error=="room-mechanics-required" || result?.error=="home-room-mechanics-required"?RepairText("mechanics_required"):result?.error=="room-maintenance-scrap-required"?RepairText("need_scrap"):(result?.error=="room-already-full" || result?.error=="home-room-maintenance-not-needed")?RepairText("condition_full"):result?.error=="room-shelf-capacity-required"?RepairText("shelf_full"):RepairText(result?.error=="not-enough-scrap" || result?.error=="room-repair-scrap-required"?"need_scrap":"operation_failed");
            RenderRepairView(view);
        }
        private IEnumerator BuyRepairScrap(HomeRepairView view)
        {
            if(view.busy || !RepairViewCurrent(view))yield break;
            int missing=view.storage?ShelfQuantity(view):Mathf.Max(0,100-(view.state?.shelf?.metalScrap??0));if(missing<=0){view.note.text=RepairText("enter_quantity");yield break;}
            bool purchase=view.quote!=null && view.quote.stock>=view.quote.amount;var quote=view.quote;view.busy=true;view.operationSerial++;RenderRepairView(view);
            HomeRepairResponse result=null;
            yield return SendHomeRepair(view,new HomeRepairRequest{action=purchase?"market_buy":"market_quote",amount=purchase?quote.amount:missing,
                expectedPrice=quote?.totalSolars??0,quoteId=quote?.quoteId,transactionId=Guid.NewGuid().ToString("N")},value=>result=value);
            if(!RepairViewCurrent(view))yield break;view.busy=false;
            if(result?.success==true){ApplyRepairResponse(view,result);view.quote=purchase?null:result.quote;view.quoteShelfStock=view.state?.shelf?.metalScrap??0;view.quoteRequestAmount=missing;view.note.text=RepairText(purchase?"purchase_done":view.quote!=null && view.quote.stock<view.quote.amount?"kerem_empty":"confirm_purchase");}
            else {view.quote=null;view.note.text=RepairText("market_changed");}
            RenderRepairView(view);
        }
        private static string RepairAdKey(HomeRepairView view)=>"DynastyLegacy.HomeRepairAd."+view.character+"."+(view.storage?"shelf":view.room);
        private static void ClearRepairAdState(HomeRepairView view)
        {
            string key=RepairAdKey(view);PlayerPrefs.DeleteKey(key+".prepare");PlayerPrefs.DeleteKey(key+".claim");PlayerPrefs.DeleteKey(key+".watched");PlayerPrefs.DeleteKey(key+".created");PlayerPrefs.Save();
        }
        private IEnumerator PrepareRoomVideo(HomeRepairView view)
        {
            string key=RepairAdKey(view);
            if(long.TryParse(PlayerPrefs.GetString(key+".created",""),out var created))
            {
                long lifetime=string.IsNullOrEmpty(PlayerPrefs.GetString(key+".watched",""))?900:82800;
                if(DateTimeOffset.UtcNow.ToUnixTimeSeconds()-created>lifetime)
                {ClearRepairAdState(view);view.adPrepareTransaction=null;view.adClaimTransaction=null;view.videoCompleted=false;}
            }
            if(string.IsNullOrEmpty(view.adPrepareTransaction))view.adPrepareTransaction=PlayerPrefs.GetString(key+".prepare","");
            if(string.IsNullOrEmpty(view.adPrepareTransaction))
            {view.adPrepareTransaction=Guid.NewGuid().ToString("N");PlayerPrefs.SetString(key+".prepare",view.adPrepareTransaction);PlayerPrefs.SetString(key+".created",DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString());PlayerPrefs.Save();}
            while(RepairViewCurrent(view) && string.IsNullOrEmpty(view.ticket))
            {
                if(!view.busy && (!view.storage || view.state?.shelf!=null && Mathf.Max(0,(view.state.shelf.capacity>0?view.state.shelf.capacity:200)-view.state.shelf.metalScrap)>=100))
                {
                    HomeRepairResponse prepared=null;
                    yield return SendHomeRepair(view,new HomeRepairRequest{action=view.storage?"shelf_ad_prepare":"ad_prepare",transactionId=view.adPrepareTransaction},value=>prepared=value);
                    if(!RepairViewCurrent(view))yield break;
                    if(prepared?.success==true)
                    {
                        view.ticket=prepared.adTicket;
                        view.videoCompleted=prepared.verified || !string.IsNullOrEmpty(view.ticket) && PlayerPrefs.GetString(key+".watched","")==view.ticket;
                    }
                    RenderRepairView(view);
                }
                if(string.IsNullOrEmpty(view.ticket))yield return new WaitForSecondsRealtime(5f);
            }
        }
        private static void LockRepairHeaders(HomeRepairView view,bool locked)
        {
            if(!locked)
            {
                foreach(var pair in view.headers)if(pair.Key!=null)pair.Key.interactable=pair.Value;
                view.headers.Clear();return;
            }
            for(Transform current=view.page;current!=null;current=current.parent)
                foreach(string name in new[]{"CloseBounds","MinimizeBounds","BackBounds"})
                    if(current.Find(name)?.GetComponentInChildren<Button>(true) is Button button)
                    {if(!view.headers.ContainsKey(button))view.headers.Add(button,button.interactable);button.interactable=false;}
        }
        private IEnumerator RestoreRoomWithAd(HomeRepairView view)
        {
            if(view.busy || !RepairViewCurrent(view) || string.IsNullOrEmpty(view.ticket))yield break;
            view.busy=true;view.operationSerial++;LockRepairHeaders(view,true);RenderRepairView(view);
            string key=RepairAdKey(view);
            if(string.IsNullOrEmpty(view.adClaimTransaction))view.adClaimTransaction=PlayerPrefs.GetString(key+".claim","");
            if(string.IsNullOrEmpty(view.adClaimTransaction))
            {view.adClaimTransaction=Guid.NewGuid().ToString("N");PlayerPrefs.SetString(key+".claim",view.adClaimTransaction);PlayerPrefs.Save();}
            if(!view.videoCompleted)
            {
                RewardedAdResult? watched=null;
                MonetizationService.Ensure().ShowHomeRoomRestorationRewardedAd(view.ticket,result=>watched=result);
                yield return new WaitUntil(()=>watched.HasValue || !RepairViewCurrent(view));
                if(!RepairViewCurrent(view))yield break;
                if(watched?.IsCompleted!=true){view.busy=false;LockRepairHeaders(view,false);view.note.text=RepairText("video_incomplete");RenderRepairView(view);yield break;}
                view.videoCompleted=true;PlayerPrefs.SetString(key+".watched",view.ticket);PlayerPrefs.Save();
            }
            view.note.text=RepairText("verifying_video");
            string claimError=null;
            for(int attempt=0;attempt<12;attempt++)
            {
                HomeRepairResponse result=null;
                yield return SendHomeRepair(view,new HomeRepairRequest{action=view.storage?"shelf_ad_claim":"ad_claim",adTicket=view.ticket,transactionId=view.adClaimTransaction},value=>result=value);
                if(!RepairViewCurrent(view))yield break;
                if(result?.success==true)
                {
                    view.busy=false;LockRepairHeaders(view,false);ApplyRepairResponse(view,result);
                    view.note.text=RepairText(view.storage?"shelf_ad_done":"restored");
                    ClearRepairAdState(view);
                    PlayQuestSound();view.ticket=null;view.videoCompleted=false;view.adPrepareTransaction=null;view.adClaimTransaction=null;
                    StartCoroutine(PrepareRoomVideo(view));RenderRepairView(view);
                    yield break;
                }
                claimError=result?.error;
                if(result?.error!="ad-verification-pending")break;
                yield return new WaitForSecondsRealtime(2f);
            }
            view.busy=false;LockRepairHeaders(view,false);
            view.note.text=claimError==null || claimError=="ad-verification-pending"?RepairText("verifying_video"):RepairError(claimError);
            RenderRepairView(view);
        }
    }
}
