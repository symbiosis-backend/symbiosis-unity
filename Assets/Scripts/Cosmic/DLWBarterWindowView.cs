using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWBarterDragItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        internal static DLWBarterDragItem Active;
        internal Action<bool> Move;
        internal Func<bool> Available;
        internal Sprite Sprite;
        internal RectTransform Surface;
        private RectTransform ghost;
        public void OnBeginDrag(PointerEventData e)
        {
            if(Available?.Invoke()!=true)return;
            Active=this;
            var image=new GameObject("BarterDragPreview",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(Surface,false);image.sprite=Sprite;image.preserveAspect=true;image.raycastTarget=false;
            image.color=new Color(1f,1f,1f,.85f);ghost=image.rectTransform;ghost.sizeDelta=new Vector2(100f,100f);
            OnDrag(e);
        }
        public void OnDrag(PointerEventData e)
        {
            if(ghost!=null&&RectTransformUtility.ScreenPointToLocalPointInRectangle(Surface,e.position,e.pressEventCamera,out var point))ghost.anchoredPosition=point;
        }
        public void OnEndDrag(PointerEventData e) => Clear();
        private void OnDestroy() => Clear();
        private void Clear(){if(ghost!=null)Destroy(ghost.gameObject);if(Active==this)Active=null;}
    }
    internal sealed class DLWBarterDropZone : MonoBehaviour, IDropHandler
    {
        internal bool Offer;
        public void OnDrop(PointerEventData e)
        {
            var drag=DLWBarterDragItem.Active;
            if(drag?.Available?.Invoke()==true)drag.Move?.Invoke(Offer);
        }
    }

    internal sealed class DLWBarterWindowView : MonoBehaviour
    {
        private RectTransform root,sourceContent,mineContent,otherContent,closeBounds,waitingAnimation;
        private GameObject backdrop;
        private Image terminalSymbol;
        private TMP_Text waitingPartner;
        private GameObject exchange,waiting;
        private TMP_Text title,waitingText,waitingHint,sourceTitle,mineReady,otherReady,otherMoney;
        private Image frameSurface;
        private RectTransform waitingLeftCrate,waitingRightCrate,waitingTopArrow,waitingBottomArrow;
        private Image waitingTopArrowImage,waitingBottomArrowImage;
        private bool animateWaiting;
        internal TMP_Text Status {get;private set;}
        private Button bag,cargo,accept,decline,confirm,cancel;
        private TMP_InputField money;
        private DLWBarterSessionSnapshot session;
        private Action<DLWBarterOfferSnapshot> offerChanged;
        private bool cargoSelected;
        private string signature;
        private readonly List<Button> cells=new List<Button>();
        private readonly List<Func<bool>> cellEnabled=new List<Func<bool>>();
        private static string T(string key)=>GameLocalization.Text("dlw.barter."+key);
        private bool CanEdit=>session?.status=="open"&&!session.selfConfirmed&&!DLWBarterOnlineRuntime.ActionInFlight;

        internal static DLWBarterWindowView Create(RectTransform parent,Action<DLWBarterOfferSnapshot> changed,
            UnityEngine.Events.UnityAction yes,UnityEngine.Events.UnityAction no,UnityEngine.Events.UnityAction confirmTrade,UnityEngine.Events.UnityAction cancelTrade)
        {
            var backdropImage=new GameObject("BarterBackdrop",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            backdropImage.transform.SetParent(parent,false);DLWMarketUi.SetAnchors(backdropImage.rectTransform,Vector2.zero,Vector2.one);
            backdropImage.color=new Color(0f,.008f,.015f,.58f);backdropImage.raycastTarget=true;
            DLWBarterWindowView view=null;
            var frame=DLWObjectWindowUi.Frame(parent,"PlayerBarterWindow",T("title"),()=>{if(view?.session?.status=="requested"&&!view.session.isRequester)no();else cancelTrade();});
            DLWObjectWindowUi.CenterStationTitle(frame);
            frame.gameObject.AddComponent<Mask>().showMaskGraphic=true;
            view=frame.gameObject.AddComponent<DLWBarterWindowView>();view.root=frame;view.offerChanged=changed;view.backdrop=backdropImage.gameObject;
            view.frameSurface=frame.GetComponent<Image>();view.closeBounds=frame.Find("CloseBounds") as RectTransform;
            view.title=frame.Find("Title").GetComponent<TMP_Text>();
            view.title.richText=false;
            view.Status=DLWObjectWindowUi.Label(frame,"Status","",28f,new Vector2(.07f,.155f),new Vector2(.93f,.21f));
            view.Status.alignment=TextAlignmentOptions.Center;
            view.exchange=new GameObject("Exchange",typeof(RectTransform));view.exchange.transform.SetParent(frame,false);
            DLWMarketUi.SetAnchors((RectTransform)view.exchange.transform,new Vector2(.03f,.23f),new Vector2(.97f,.85f));
            var sources=Card((RectTransform)view.exchange.transform,"Sources",.0f,.34f);
            var mine=Card((RectTransform)view.exchange.transform,"Mine",.36f,.67f);
            var other=Card((RectTransform)view.exchange.transform,"Other",.69f,1f);
            sources.gameObject.AddComponent<DLWBarterDropZone>().Offer=false;
            mine.gameObject.AddComponent<DLWBarterDropZone>().Offer=true;
            view.bag=IconButton(sources,"Inventory","backpack",T("inventory"),()=>{view.cargoSelected=false;view.signature=null;},.05f,.48f);
            view.cargo=IconButton(sources,"Cargo","ship-hold",T("cargo"),()=>{view.cargoSelected=true;view.signature=null;},.52f,.95f);
            view.sourceTitle=Label(sources,"SourceTitle",T("your_items"),32f,.85f,.98f);
            view.mineReady=Label(mine,"Title",T("your_offer"),28f,.86f,.98f);
            view.otherReady=Label(other,"Title",T("their_offer"),28f,.86f,.98f);
            view.sourceContent=Grid(sources,"SourceGrid",.04f,.68f);
            view.mineContent=Grid(mine,"MineGrid",.16f,.83f);
            view.otherContent=Grid(other,"OtherGrid",.16f,.83f);
            var inputRoot=new GameObject("SolarInput",typeof(RectTransform),typeof(Image),typeof(TMP_InputField)).GetComponent<Image>();
            inputRoot.transform.SetParent(mine,false);DLWMarketUi.SetAnchors(inputRoot.rectTransform,new Vector2(.34f,.025f),new Vector2(.94f,.13f));
            DLWPhoneHudStyle.GlassPanel(inputRoot,12f);
            view.money=inputRoot.GetComponent<TMP_InputField>();
            var text=DLWObjectWindowUi.Label(inputRoot.transform,"Value","0",34f,Vector2.zero,Vector2.one);text.alignment=TextAlignmentOptions.Center;text.color=new Color(1f,.78f,.3f);
            view.money.textViewport=inputRoot.rectTransform;view.money.textComponent=text;view.money.contentType=TMP_InputField.ContentType.IntegerNumber;view.money.characterLimit=10;
            view.money.onEndEdit.AddListener(value=>{if(!view.CanEdit)return;long.TryParse(value,out long amount);var offer=view.CurrentOffer();offer.solars=Math.Max(0,Math.Min(DLWImperialCurrencyService.Solars,amount));changed(offer);});
            var sol=DLWObjectWindowUi.Label(mine,"Solars","SOL",24f,new Vector2(.05f,.025f),new Vector2(.31f,.13f));sol.alignment=TextAlignmentOptions.Center;sol.color=new Color(1f,.78f,.3f);
            view.otherMoney=Label(other,"OtherSolars","0 SOL",34f,.025f,.13f);view.otherMoney.color=new Color(1f,.78f,.3f);
            view.waiting=new GameObject("WaitingContent",typeof(RectTransform));view.waiting.transform.SetParent(frame,false);
            RectTransform waitingRect=(RectTransform)view.waiting.transform;
            DLWMarketUi.SetAnchors(waitingRect,Vector2.zero,Vector2.one);
            view.waitingPartner=Label(waitingRect,"TradePartner","",30f,.73f,.83f);
            view.waitingPartner.richText=false;view.waitingPartner.fontStyle=FontStyles.Bold;view.waitingPartner.fontSizeMin=24f;view.waitingPartner.textWrappingMode=TextWrappingModes.Normal;
            view.waitingAnimation=new GameObject("ExchangeAnimation",typeof(RectTransform)).GetComponent<RectTransform>();
            view.waitingAnimation.SetParent(waitingRect,false);
            DLWMarketUi.SetAnchors(view.waitingAnimation,new Vector2(.20f,.49f),new Vector2(.80f,.71f));
            var leftCrate=DLWPhoneHudStyle.Icon(view.waitingAnimation,"package",new Color(1f,.78f,.3f),74f,0f,"TradeLeftCrate");view.waitingLeftCrate=leftCrate.rectTransform;
            DLWMarketUi.SetAnchors(leftCrate.rectTransform,new Vector2(.02f,.08f),new Vector2(.24f,.92f));
            var rightCrate=DLWPhoneHudStyle.Icon(view.waitingAnimation,"package",new Color(1f,.78f,.3f),74f,0f,"TradeRightCrate");view.waitingRightCrate=rightCrate.rectTransform;
            DLWMarketUi.SetAnchors(rightCrate.rectTransform,new Vector2(.76f,.08f),new Vector2(.98f,.92f));
            view.waitingTopArrowImage=DLWPhoneHudStyle.Icon(view.waitingAnimation,"enter",new Color(.45f,.88f,1f),34f,0f,"TradeTopArrow");view.waitingTopArrow=view.waitingTopArrowImage.rectTransform;
            view.waitingBottomArrowImage=DLWPhoneHudStyle.Icon(view.waitingAnimation,"back",new Color(.45f,.88f,1f),34f,0f,"TradeBottomArrow");view.waitingBottomArrow=view.waitingBottomArrowImage.rectTransform;
            foreach(RectTransform arrow in new[]{view.waitingTopArrow,view.waitingBottomArrow}){arrow.anchorMin=arrow.anchorMax=arrow.pivot=new Vector2(.5f,.5f);arrow.sizeDelta=new Vector2(42f,42f);}
            view.terminalSymbol=DLWPhoneHudStyle.Icon(waitingRect,"check",new Color(.4f,.9f,.65f),82f,0f,"TradeResultSymbol");
            DLWMarketUi.SetAnchors(view.terminalSymbol.rectTransform,new Vector2(.43f,.53f),new Vector2(.57f,.71f));
            view.waitingText=Label(waitingRect,"Message","",36f,.31f,.47f);
            view.waitingText.fontStyle=FontStyles.Bold;view.waitingText.fontSizeMin=28f;
            view.waitingHint=Label(waitingRect,"Safety",T("safety"),25f,.18f,.28f);view.waitingHint.color=new Color(.6f,.8f,.86f);
            view.accept=ActionButton(frame,"Accept",T("accept"),yes,.53f,.89f);
            view.decline=ActionButton(frame,"Decline",T("decline"),no,.11f,.47f);
            view.confirm=ActionButton(frame,"Confirm",T("confirm"),confirmTrade,.56f,.92f);
            view.cancel=ActionButton(frame,"Cancel",T("cancel"),cancelTrade,.08f,.44f);
            frame.gameObject.SetActive(false);backdropImage.gameObject.SetActive(false);return view;
        }

        internal void Render(DLWBarterSessionSnapshot value,string error)
        {
            session=value;if(value==null)return;
            var known=DLWPlayerAcquaintancesRuntime.Find(value.otherPublicPlayerId,value.otherCharacterId);
            string partner=known!=null?DLWPlayerAcquaintancesRuntime.DisplayName(known):GameLocalization.Text("dlw.player.stranger");
            bool open=value.status=="open",incoming=value.status=="requested"&&!value.isRequester;
            title.text=open?GameLocalization.Format("dlw.player.trade_title",partner):T("title");
            waitingPartner.text=partner;
            ApplyPresentation(open);
            exchange.SetActive(open);waiting.SetActive(!open);
            accept.gameObject.SetActive(incoming);decline.gameObject.SetActive(incoming);confirm.gameObject.SetActive(open);cancel.gameObject.SetActive(!incoming);
            DLWMarketUi.SetAnchors(cancel.image.rectTransform,open?new Vector2(.08f,.035f):new Vector2(.24f,.045f),open?new Vector2(.44f,.135f):new Vector2(.76f,.155f));
            cancel.GetComponentInChildren<TMP_Text>(true).text=T(value.status=="open"||value.status=="requested"?"cancel":"close");
            waitingText.text=T(value.status=="requested"?(incoming?"incoming":"waiting"):value.status=="completed"?"completed":value.status=="expired"?"expired":value.status=="declined"?"declined":"cancelled");
            animateWaiting=value.status=="requested";
            waitingAnimation.gameObject.SetActive(animateWaiting);
            terminalSymbol.gameObject.SetActive(!animateWaiting);
            terminalSymbol.sprite=DLWPhoneHudStyle.GetIcon(value.status=="completed"?"check":value.status=="expired"?"info":"close");
            terminalSymbol.color=value.status=="completed"?new Color(.4f,.9f,.65f):new Color(.95f,.74f,.4f);
            waitingHint.gameObject.SetActive(!open&&animateWaiting&&string.IsNullOrEmpty(error));
            if(waitingTopArrow!=null)waitingTopArrow.gameObject.SetActive(animateWaiting);
            if(waitingBottomArrow!=null)waitingBottomArrow.gameObject.SetActive(animateWaiting);
            Status.text=!string.IsNullOrEmpty(error)?error:open?T("drag_hint"):"";
            Status.gameObject.SetActive(open||!string.IsNullOrEmpty(error));
            Status.color=string.IsNullOrEmpty(error)?new Color(.5f,.88f,.95f):new Color(1f,.55f,.4f);
            if(!open){SetButtons();return;}
            bool hasBag=value.selfInventory?.slotCount>0,hasCargo=value.selfHasShip&&value.otherHasShip&&value.selfCargo?.slotCount>0;
            if(!hasCargo)cargoSelected=false;else if(!hasBag)cargoSelected=true;
            bag.interactable=hasBag;cargo.interactable=hasCargo;
            DLWPhoneHudStyle.Tab(bag,!cargoSelected);DLWPhoneHudStyle.Tab(cargo,cargoSelected);
            sourceTitle.text=T("your_items");
            mineReady.text=T(value.selfConfirmed?"you_confirmed":"your_offer");otherReady.text=T(value.otherConfirmed?"they_confirmed":"their_offer");
            mineReady.color=value.selfConfirmed?Color.green:Color.white;otherReady.color=value.otherConfirmed?Color.green:Color.white;
            if(!money.isFocused)money.SetTextWithoutNotify((value.selfOffer?.solars??0).ToString());
            otherMoney.text=(value.otherOffer?.solars??0)+" SOL";
            string current=JsonUtility.ToJson(value.selfCargo)+JsonUtility.ToJson(value.selfInventory)+JsonUtility.ToJson(value.selfOffer)+JsonUtility.ToJson(value.otherOffer)+JsonUtility.ToJson(new ItemList{items=value.otherPersonalItems})+cargoSelected;
            if(signature!=current&&DLWBarterDragItem.Active==null){signature=current;Rebuild();}
            SetButtons();
        }
        private void ApplyPresentation(bool open)
        {
            // One visible shell. The separate plain backdrop never receives the glass skin.
            if(open)DLWMarketUi.Stretch(root,new Vector2(24f,20f),new Vector2(-24f,-20f));
            else DLWMarketUi.SetAnchors(root,new Vector2(.16f,.14f),new Vector2(.84f,.86f));
            if(frameSurface!=null)frameSurface.color=new Color(.025f,.045f,.065f,1f);
            foreach(Transform control in new[]{title.transform,Status.transform,closeBounds})
                if(control!=null&&control.parent!=root)control.SetParent(root,false);
            foreach(Button button in new[]{accept,decline,confirm,cancel})
                if(button!=null&&button.transform.parent!=root)button.transform.SetParent(root,false);
            DLWMarketUi.SetAnchors(title.rectTransform,open?new Vector2(.08f,.89f):new Vector2(.07f,.845f),open?new Vector2(.86f,.985f):new Vector2(.82f,.97f));
            title.alignment=TextAlignmentOptions.Center;title.fontSizeMax=open?44f:40f;title.fontSizeMin=open?28f:30f;
            DLWMarketUi.SetAnchors(Status.rectTransform,open?new Vector2(.07f,.155f):new Vector2(.08f,.18f),open?new Vector2(.93f,.21f):new Vector2(.92f,.28f));
            Status.fontSizeMax=open?27f:25f;
            if(closeBounds!=null){closeBounds.anchorMin=closeBounds.anchorMax=closeBounds.pivot=Vector2.one;closeBounds.sizeDelta=new Vector2(76f,76f);closeBounds.anchoredPosition=new Vector2(-18f,-18f);}
            DLWMarketUi.SetAnchors(accept.image.rectTransform,open?new Vector2(.53f,.035f):new Vector2(.08f,.045f),open?new Vector2(.89f,.135f):new Vector2(.47f,.155f));
            DLWMarketUi.SetAnchors(decline.image.rectTransform,open?new Vector2(.11f,.035f):new Vector2(.53f,.045f),open?new Vector2(.47f,.135f):new Vector2(.92f,.155f));
            DLWMarketUi.SetAnchors(confirm.image.rectTransform,new Vector2(.56f,.035f),new Vector2(.92f,.135f));
        }
        private void OnEnable(){if(backdrop!=null){backdrop.SetActive(true);backdrop.transform.SetSiblingIndex(root.GetSiblingIndex());root.SetAsLastSibling();}}
        private void OnDisable(){if(backdrop!=null)backdrop.SetActive(false);}
        private void OnDestroy(){if(backdrop!=null)Destroy(backdrop);}
        [Serializable] private sealed class ItemList{public DLWBarterPersonalItem[] items;}
        private void Update(){SetButtons();AnimateWaiting();if(session?.status=="open"&&signature==null&&DLWBarterDragItem.Active==null)Render(session,DLWBarterOnlineRuntime.LastError);}
        private void AnimateWaiting()
        {
            if(!animateWaiting||waiting==null||!waiting.activeInHierarchy)return;
            float time=Time.unscaledTime;
            float travel=Mathf.Repeat(time*.62f,1f);
            if(waitingTopArrow!=null){waitingTopArrow.anchoredPosition=new Vector2(Mathf.Lerp(-waitingAnimation.rect.width*.19f,waitingAnimation.rect.width*.19f,travel),waitingAnimation.rect.height*.22f);SetAlpha(waitingTopArrowImage,Mathf.Sin(travel*Mathf.PI));}
            if(waitingBottomArrow!=null){waitingBottomArrow.anchoredPosition=new Vector2(Mathf.Lerp(waitingAnimation.rect.width*.19f,-waitingAnimation.rect.width*.19f,travel),-waitingAnimation.rect.height*.22f);SetAlpha(waitingBottomArrowImage,Mathf.Sin(travel*Mathf.PI));}
            float pulse=1f+Mathf.Sin(time*3.9f)*.035f;
            if(waitingLeftCrate!=null)waitingLeftCrate.localScale=Vector3.one*pulse;
            if(waitingRightCrate!=null)waitingRightCrate.localScale=Vector3.one*(2f-pulse);
        }
        private static void SetAlpha(Image image,float alpha){if(image==null)return;Color color=image.color;color.a=.22f+Mathf.Clamp01(alpha)*.78f;image.color=color;}
        private void SetButtons()
        {
            bool free=!DLWBarterOnlineRuntime.ActionInFlight;
            if(bag!=null)bag.interactable=CanEdit&&session?.selfInventory?.slotCount>0;
            if(cargo!=null)cargo.interactable=CanEdit&&session?.selfHasShip==true&&session.otherHasShip&&session.selfCargo?.slotCount>0;
            if(accept!=null)accept.interactable=free;if(decline!=null)decline.interactable=free;if(cancel!=null)cancel.interactable=free;
            if(confirm!=null)confirm.interactable=CanEdit;if(money!=null)money.interactable=CanEdit;
            for(int i=0;i<cells.Count;i++)if(cells[i]!=null)cells[i].interactable=cellEnabled[i]();
        }
        private DLWBarterOfferSnapshot CurrentOffer()=>session?.selfOffer?.Clone()??new DLWBarterOfferSnapshot();
        private void Rebuild()
        {
            Clear(sourceContent);Clear(mineContent);Clear(otherContent);
            cells.Clear();cellEnabled.Clear();
            var offer=session.selfOffer??new DLWBarterOfferSnapshot();
            if(cargoSelected)
            {
                for(int i=0;i<Math.Min(8,session.selfCargo?.slotCount??0);i++)
                {
                    int index=i;string id=At(session.selfCargo.resourceIds,i);int amount=At(session.selfCargo.amounts,i);
                    if(amount<=0||string.IsNullOrEmpty(id))continue;
                    bool added=At(offer.amounts,i)>0;
                    Cell(sourceContent,ResourceTitle(id),amount,DLWSalvageInventoryHud.ResolveResourceIcon(id),added,
                        ()=>ToggleCargo(index,!added),toOffer=>ToggleCargo(index,toOffer),()=>CanEdit);
                }
            }
            else foreach(var item in session.selfInventory?.items??Array.Empty<DLWBarterPersonalItem>())
            {
                var current=item;bool added=Array.IndexOf(offer.personalItemIds??Array.Empty<string>(),item.instanceId)>=0;
                bool permitted=item.category!="quest";
                foreach(var equipment in session.selfInventory.equipment??Array.Empty<DLWBarterEquipment>())if(equipment.instanceId==item.instanceId)permitted=false;
                bool canTrade=permitted;
                Cell(sourceContent,ItemTitle(item),item.quantity,DLWPersonalItemPresentation.ResolveSprite(item.itemId,item.iconResourcePath),added,
                    ()=>TogglePersonal(current.instanceId,!added),toOffer=>TogglePersonal(current.instanceId,toOffer),()=>CanEdit&&canTrade);
            }
            for(int i=0;i<(offer.resourceIds?.Length??0);i++)if(At(offer.amounts,i)>0)
            {int index=i;string id=offer.resourceIds[i];Cell(mineContent,ResourceTitle(id),offer.amounts[i],DLWSalvageInventoryHud.ResolveResourceIcon(id),true,()=>ToggleCargo(index,false),toOffer=>ToggleCargo(index,toOffer),()=>CanEdit);}
            foreach(string id in offer.personalItemIds??Array.Empty<string>())
            {
                var item=Array.Find(session.selfInventory?.items??Array.Empty<DLWBarterPersonalItem>(),x=>x.instanceId==id);if(item==null)continue;
                string instance=id;Cell(mineContent,ItemTitle(item),item.quantity,DLWPersonalItemPresentation.ResolveSprite(item.itemId,item.iconResourcePath),true,()=>TogglePersonal(instance,false),toOffer=>TogglePersonal(instance,toOffer),()=>CanEdit);
            }
            var other=session.otherOffer??new DLWBarterOfferSnapshot();
            for(int i=0;i<(other.resourceIds?.Length??0);i++)if(At(other.amounts,i)>0)
            {string id=other.resourceIds[i];Cell(otherContent,ResourceTitle(id),other.amounts[i],DLWSalvageInventoryHud.ResolveResourceIcon(id),false,null,null,()=>false);}
            foreach(var item in session.otherPersonalItems??Array.Empty<DLWBarterPersonalItem>())Cell(otherContent,ItemTitle(item),item.quantity,DLWPersonalItemPresentation.ResolveSprite(item.itemId,item.iconResourcePath),false,null,null,()=>false);
            if(offer.solars>0)MoneyTile(mineContent,offer.solars);
            if(other.solars>0)MoneyTile(otherContent,other.solars);
            EmptyIfNeeded(sourceContent,T("empty"));EmptyIfNeeded(mineContent,T("add_items"));EmptyIfNeeded(otherContent,T("no_offer"));
        }
        private void ToggleCargo(int index,bool add)
        {
            if(!CanEdit || (At(session.selfOffer?.amounts,index)>0)==add)return;var offer=CurrentOffer();Array.Resize(ref offer.resourceIds,8);Array.Resize(ref offer.amounts,8);
            offer.resourceIds[index]=add?At(session.selfCargo?.resourceIds,index):"";offer.amounts[index]=add?At(session.selfCargo?.amounts,index):0;offerChanged(offer);
        }
        private void TogglePersonal(string id,bool add)
        {
            if(!CanEdit || (Array.IndexOf(session.selfOffer?.personalItemIds??Array.Empty<string>(),id)>=0)==add)return;var offer=CurrentOffer();var items=new List<string>(offer.personalItemIds??Array.Empty<string>());items.Remove(id);if(add)items.Add(id);offer.personalItemIds=items.ToArray();offerChanged(offer);
        }
        private void Cell(RectTransform parent,string name,int quantity,Sprite sprite,bool selected,Action click,Action<bool> move,Func<bool> enabled)
        {
            var button=DLWObjectWindowUi.Button(parent,"Item","",()=>{if(enabled())click?.Invoke();},Vector2.zero,Vector2.one);
            DLWPhoneHudStyle.GlassPanel(button.image,12f);button.image.gameObject.AddComponent<RectMask2D>();button.interactable=enabled();
            cells.Add(button);cellEnabled.Add(enabled);
            var image=DLWMarketUi.CreateImage(button.transform,"ItemIcon",Color.white);image.sprite=sprite??DLWPhoneHudStyle.GetIcon("package");image.preserveAspect=true;image.raycastTarget=false;
            DLWMarketUi.SetAnchors(image.rectTransform,new Vector2(.035f,.16f),new Vector2(.23f,.84f));
            var label=DLWObjectWindowUi.Label(button.transform,"Name",name,25f,new Vector2(.27f,.16f),new Vector2(.76f,.84f));label.alignment=TextAlignmentOptions.MidlineLeft;label.richText=false;label.textWrappingMode=TextWrappingModes.Normal;label.overflowMode=TextOverflowModes.Ellipsis;
            Image badge=DLWMarketUi.CreateImage(button.transform,"QuantityBadge",new Color(.04f,.11f,.15f,.96f));DLWPhoneHudStyle.GlassPanel(badge,10f);badge.raycastTarget=false;DLWMarketUi.SetAnchors(badge.rectTransform,new Vector2(.78f,.28f),new Vector2(.96f,.72f));
            var count=DLWObjectWindowUi.Label(badge.transform,"Count",(selected?"✓ ":"")+"×"+Math.Max(1,quantity),25f,Vector2.zero,Vector2.one);count.alignment=TextAlignmentOptions.Center;count.color=new Color(1f,.78f,.3f);
            if(move!=null){var drag=button.gameObject.AddComponent<DLWBarterDragItem>();drag.Move=move;drag.Available=enabled;drag.Sprite=sprite;drag.Surface=root;}
        }
        private static string ItemTitle(DLWBarterPersonalItem item)=>DLWPersonalItemPresentation.QuestTitle(item.itemId,item.title);
        private static string ResourceTitle(string id)=>DLWSalvageInventoryState.GetResourceDisplayName(id);
        private static string At(string[] items,int i)=>items!=null&&i<items.Length?items[i]:"";
        private static int At(int[] items,int i)=>items!=null&&i<items.Length?items[i]:0;
        private static void Clear(RectTransform content){foreach(Transform child in content){child.gameObject.SetActive(false);Destroy(child.gameObject);}}
        private static void MoneyTile(RectTransform content,long amount)
        {
            var image=new GameObject("SolarOffer",typeof(RectTransform),typeof(Image)).GetComponent<Image>();image.transform.SetParent(content,false);
            DLWPhoneHudStyle.GlassPanel(image,12f);image.gameObject.AddComponent<Mask>().showMaskGraphic=true;
            var icon=new GameObject("SolarIcon",typeof(RectTransform),typeof(Image)).GetComponent<Image>();icon.transform.SetParent(image.transform,false);
            icon.sprite=global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath);icon.preserveAspect=true;icon.raycastTarget=false;
            DLWMarketUi.SetAnchors(icon.rectTransform,new Vector2(.07f,.17f),new Vector2(.29f,.83f));
            var label=DLWObjectWindowUi.Label(image.transform,"SolarAmount",amount+" SOL",38f,new Vector2(.34f,.12f),new Vector2(.95f,.88f));
            label.alignment=TextAlignmentOptions.MidlineLeft;label.fontStyle=FontStyles.Bold;label.color=new Color(1f,.78f,.3f);
        }
        private static void EmptyIfNeeded(RectTransform content,string message)
        {
            foreach(Transform child in content)if(child.gameObject.activeSelf)return;
            var tile=new GameObject("EmptyState",typeof(RectTransform)).GetComponent<RectTransform>();tile.SetParent(content,false);
            var icon=DLWPhoneHudStyle.Icon(tile,"package",new Color(.45f,.82f,.94f,.7f),48f,0f,"EmptyIcon");
            DLWMarketUi.SetAnchors(icon.rectTransform,new Vector2(.04f,.25f),new Vector2(.23f,.75f));
            var label=DLWObjectWindowUi.Label(tile,"EmptyMessage",message,26f,new Vector2(.29f,.10f),new Vector2(.95f,.90f));
            label.alignment=TextAlignmentOptions.MidlineLeft;label.textWrappingMode=TextWrappingModes.Normal;label.color=new Color(.66f,.78f,.83f);
        }
        private static RectTransform Card(RectTransform parent,string name,float left,float right)
        {var image=DLWMarketUi.CreateImage(parent,name,Color.white);DLWPhoneHudStyle.GlassPanel(image,20f);image.gameObject.AddComponent<Mask>().showMaskGraphic=true;DLWMarketUi.SetAnchors(image.rectTransform,new Vector2(left,0f),new Vector2(right,1f));return image.rectTransform;}
        private static TMP_Text Label(RectTransform parent,string name,string value,float size,float bottom,float top)
        {var text=DLWObjectWindowUi.Label(parent,name,value,size,new Vector2(.05f,bottom),new Vector2(.95f,top));text.alignment=TextAlignmentOptions.Center;return text;}
        private static Button ActionButton(RectTransform parent,string name,string caption,UnityEngine.Events.UnityAction action,float left,float right)
        {var button=DLWObjectWindowUi.Button(parent,name,caption,action,new Vector2(left,.035f),new Vector2(right,.135f));DLWPhoneHudStyle.StationButton(button);var text=button.GetComponentInChildren<TMP_Text>(true);text.fontSize=text.fontSizeMax=38f;text.fontSizeMin=26f;return button;}
        private static Button IconButton(RectTransform parent,string name,string icon,string caption,UnityEngine.Events.UnityAction action,float left,float right)
        {var button=DLWObjectWindowUi.Button(parent,name,caption,action,new Vector2(left,.70f),new Vector2(right,.83f));DLWPhoneHudStyle.GlassPanel(button.image,12f);var text=button.GetComponentInChildren<TMP_Text>(true);text.fontSizeMin=16f;text.fontSizeMax=23f;text.alignment=TextAlignmentOptions.MidlineLeft;DLWMarketUi.SetAnchors(text.rectTransform,new Vector2(.31f,.08f),new Vector2(.94f,.92f));var image=DLWPhoneHudStyle.Icon(button.image.rectTransform,icon,new Color(.45f,.9f,1f),34f,0f,"SourceIcon");DLWMarketUi.SetAnchors(image.rectTransform,new Vector2(.08f,.18f),new Vector2(.27f,.82f));return button;}
        private static RectTransform Grid(RectTransform parent,string name,float bottom,float top)
        {
            var viewport=new GameObject(name,typeof(RectTransform),typeof(Image),typeof(RectMask2D),typeof(ScrollRect)).GetComponent<RectTransform>();viewport.SetParent(parent,false);DLWMarketUi.SetAnchors(viewport,new Vector2(.035f,bottom),new Vector2(.965f,top));viewport.GetComponent<Image>().color=new Color(0f,0f,0f,.02f);
            var content=new GameObject("Content",typeof(RectTransform),typeof(GridLayoutGroup),typeof(ContentSizeFitter)).GetComponent<RectTransform>();content.SetParent(viewport,false);content.anchorMin=new Vector2(0f,1f);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1f);content.sizeDelta=Vector2.zero;
            var grid=content.GetComponent<GridLayoutGroup>();grid.constraint=GridLayoutGroup.Constraint.FixedColumnCount;grid.constraintCount=1;grid.spacing=new Vector2(0f,12f);grid.cellSize=new Vector2(150f,126f);grid.padding=new RectOffset(2,2,2,2);content.GetComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            var scroll=viewport.GetComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=content;scroll.horizontal=false;
            viewport.gameObject.AddComponent<DLWBarterGridSize>().Grid=grid;return content;
        }
    }
    internal sealed class DLWBarterGridSize : MonoBehaviour
    {
        internal GridLayoutGroup Grid;
        private float width;
        private void LateUpdate(){float next=((RectTransform)transform).rect.width;if(Grid==null||Mathf.Approximately(width,next)||next<=0f)return;width=next;Grid.cellSize=new Vector2(Mathf.Max(50f,width-4f),126f);}
    }
}
