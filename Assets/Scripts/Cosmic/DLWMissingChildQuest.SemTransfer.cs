using System;
using System.Collections;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWMissingChildQuest
    {
        [Serializable] private sealed class SemTransferItem
        {public string instanceId,itemId,title,iconResourcePath;public int slotIndex,quantity;}
        [Serializable] private sealed class SemTransferInventory
        {public SemTransferItem[] items;public int slotCount,cashSlotIndex;public long cashSolars;public bool cashOccupiesSlot;}
        [Serializable] private sealed class SemTransferCharacter {public string characterId;}
        [Serializable] private sealed class SemTransferResponse
        {public bool success;public SemTransferCharacter character;public SemTransferInventory inventory;}

        private void OpenSemParcelTransfer(RectTransform parent)
        {
            if(parent==null||parent.Find("SemParcelTransfer")!=null)return;
            PrewarmSemQuestAd();
            string character=DLWOnlineCharacterRosterService.ActiveCharacterId,token=ProfileService.GetCurrentSessionToken();
            bool busy=false,delivered=false;RectTransform panel=null;GameObject cells=null;
            void Close(){if(panel!=null)Destroy(panel.gameObject);}
            panel=FullStationOverlay(parent,"SemParcelTransfer",GameLocalization.Text("dlw.slums.logistics.transfer.title"),Close,copper:true);
            foreach(Transform child in panel)child.gameObject.SetActive(false);
            var design=new GameObject("Design",typeof(RectTransform)).GetComponent<RectTransform>();design.SetParent(panel,false);
            design.anchorMin=design.anchorMax=design.pivot=new Vector2(.5f,.5f);design.sizeDelta=new Vector2(1600,900);
            var fit=design.gameObject.AddComponent<DLWSemQuestFit>();fit.Parent=panel;fit.Apply();
            var skin=new GameObject("Shell",typeof(RectTransform),typeof(Image)).GetComponent<Image>();skin.transform.SetParent(design,false);
            QuestArtPlace(skin.rectTransform,0,0,1600,900);skin.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SemLogisticsQuestV03/transfer-shell");skin.raycastTarget=false;
            Label("first",80,53,1200,44,19,"#baa17d");
            Label("transfer.title",80,87,1250,56,38);
            Label("transfer.inventory",91,195,700,44,26);
            Label("transfer.capsule",91,238,700,34,21,"#afa48f");
            Label("transfer.item_hint",91,706,730,43,21,"#b9ad95");
            Label("transfer.recipient",931,195,570,44,22,"#baa17d");
            QuestArtLabel(design,"dlw.slums.logistics.window.10",1128,270,365,48,31,"#FFC76E",false);
            Label("transfer.market",1128,321,370,42,24);
            QuestArtLabel(design,"dlw.slums.logistics.window.11",1128,359,370,40,23,"#FFC76E",false);
            var dropCaption=Label("transfer.drop",956,525,526,55,28,"#71E68C",true);
            Label("transfer.check",956,580,526,36,22,"#b5aa93",true);
            Label("transfer.check_detail",956,617,526,36,22,"#b5aa93",true);
            Label("transfer.keep",931,706,560,43,21,"#b9ad95");
            var notice=Label("transfer.objective",81,787,1080,59,23);
            Label("transfer.close",1196,795,332,48,27,"#d9c7a8",true);
            QuestArtHit(design,"Close",1438,54,97,75,Close);QuestArtHit(design,"CloseBottom",1196,785,332,65,Close);
            var receiving=new GameObject("ReceivingArea",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            receiving.transform.SetParent(design,false);QuestArtPlace(receiving.rectTransform,932,452,574,242);receiving.color=Color.clear;receiving.raycastTarget=true;
            var drop=receiving.gameObject.AddComponent<DLWSemParcelDrop>();drop.Owner=design;
            drop.Accept=()=>!busy&&!delivered&&panel!=null&&character==DLWOnlineCharacterRosterService.ActiveCharacterId&&token==ProfileService.GetCurrentSessionToken();
            drop.Receive=()=>StartCoroutine(Deliver());
            StartCoroutine(ReadInventory());

            TMP_Text Label(string key,float x,float y,float w,float h,float size,string color="#d9c7a8",bool center=false)=>
                QuestArtLabel(design,"dlw.slums.logistics."+key,x,y,w,h,size,color,center);
            IEnumerator ReadInventory()
            {
                notice.text=GameLocalization.Text("dlw.home.activity.loading");
                string url=BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,"/dynasty/world/characters/"+UnityWebRequest.EscapeURL(character)+"/characteristics");
                using var request=UnityWebRequest.Get(url);request.timeout=10;
                BackendEndpoints.ApplyClientVersionHeaders(request);ProfileService.ApplySessionAuthorization(request,token);
                yield return request.SendWebRequest();
                if(panel==null||character!=DLWOnlineCharacterRosterService.ActiveCharacterId||token!=ProfileService.GetCurrentSessionToken())yield break;
                SemTransferResponse data=null;
                if(!BackendEndpoints.RequestFailed(request))try{data=JsonUtility.FromJson<SemTransferResponse>(request.downloadHandler.text);}catch(ArgumentException){}
                if(data?.success!=true||data.character?.characterId!=character||data.inventory==null)
                {notice.text=GameLocalization.Text("dlw.slums.quest.retry");yield break;}
                if(cells!=null)Destroy(cells);
                var grid=new GameObject("InventoryItems",typeof(RectTransform)).GetComponent<RectTransform>();grid.SetParent(design,false);
                QuestArtPlace(grid,0,0,1600,900);cells=grid.gameObject;
                bool found=false;
                foreach(var item in data.inventory.items??Array.Empty<SemTransferItem>())
                {
                    if(item==null||item.slotIndex<0||item.slotIndex>=24)continue;
                    int index=item.slotIndex;bool parcel=item.itemId=="slums-logistics-parcel";found|=parcel;
                    var hit=QuestArtHit(grid,"Item_"+index,90+index%6*122,290+index/6*106,108,92,()=>
                    {notice.text=parcel?GameLocalization.Text("dlw.slums.logistics.transfer.drag_hint"):GameLocalization.Text("dlw.slums.logistics.transfer.other_item");});
                    var art=new GameObject("ItemArt",typeof(RectTransform),typeof(Image)).GetComponent<Image>();art.transform.SetParent(hit.transform,false);
                    DLWMarketUi.SetAnchors(art.rectTransform,new Vector2(.07f,.08f),new Vector2(.93f,.92f));
                    art.sprite=DLWPersonalItemPresentation.ResolveSprite(item.itemId,item.iconResourcePath);art.preserveAspect=true;art.raycastTarget=false;
                    if(art.sprite==null)
                    {
                        var fallback=DLWPhoneHudStyle.Icon(hit.image.rectTransform,DLWPersonalItemPresentation.IconKey(item.itemId),Color.white,42,0,"Fallback");
                        DLWMarketUi.SetAnchors(fallback.rectTransform,new Vector2(.2f,.2f),new Vector2(.8f,.8f));
                    }
                    if(parcel)
                    {
                        var drag=hit.gameObject.AddComponent<DLWSemParcelDrag>();drag.Owner=design;drag.Sprite=art.sprite;
                        drag.CanDrag=()=>drop.Accept?.Invoke()==true;
                        DLWObjectActionRuntime.BindQuestTab(hit,()=>false,()=>!delivered,rightAligned:true);
                    }
                }
                if(data.inventory.cashSolars>0&&data.inventory.cashOccupiesSlot&&data.inventory.cashSlotIndex>=0&&data.inventory.cashSlotIndex<24)
                {
                    int index=data.inventory.cashSlotIndex;
                    var cash=new GameObject("Cash",typeof(RectTransform),typeof(Image)).GetComponent<Image>();cash.transform.SetParent(grid,false);
                    QuestArtPlace(cash.rectTransform,116+index%6*122,298+index/6*106,54,54);cash.sprite=global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath);cash.preserveAspect=true;cash.raycastTarget=false;
                    var amount=QuestArtLabel(grid,"",90+index%6*122,354+index/6*106,108,25,18,"#d9c7a8",true);amount.text=data.inventory.cashSolars+" SOL";
                }
                for(int i=Mathf.Clamp(data.inventory.slotCount,0,24);i<24;i++)
                {
                    if(Array.Exists(data.inventory.items??Array.Empty<SemTransferItem>(),item=>item!=null&&item.slotIndex==i))continue;
                    var locked=DLWPhoneHudStyle.Icon(grid,"locked",new Color(.42f,.46f,.43f),25,0,"LockedSlot_"+i);
                    QuestArtPlace(locked.rectTransform,131+i%6*122,321+i/6*106,26,29);locked.raycastTarget=false;
                }
                notice.text=GameLocalization.Text(found?"dlw.slums.logistics.transfer.drag_hint":"dlw.slums.logistics.transfer.missing");
                dropCaption.color=found?new Color(.44f,.90f,.55f):new Color(.7f,.65f,.55f);
            }
            IEnumerator Deliver()
            {
                if(busy||delivered)yield break;busy=true;
                notice.text=GameLocalization.Text("dlw.home.activity.loading");
                LogisticsResponse response=null;
                yield return SendLogisticsRequest(character,token,"deliver",r=>response=r);
                if(character!=DLWOnlineCharacterRosterService.ActiveCharacterId||token!=ProfileService.GetCurrentSessionToken())yield break;
                if(response?.success==true)
                {
                    ApplySemLogisticsStatus(character,token,response);
                    delivered=!response.active&&response.deliveries>0;
                    DLWScrapPickupFeed.RefreshQuestItems();StartCoroutine(DLWOnlineCharacterRosterService.Refresh((_,__)=>{}));
                }
                busy=false;if(panel==null)yield break;
                if(delivered)
                {
                    if(response.deliveries==1)
                    {
                        OpenSemLogisticsReward(parent);
                        var clip=global::DownloadedResources.Load<AudioClip>("DynastyLegacy/quest_completion");
                        if(response.awarded>0&&clip!=null&&(AppSettings.I==null||AppSettings.I.SoundEnabled))
                        {
                            var source=GetComponent<AudioSource>()??gameObject.AddComponent<AudioSource>();
                            source.PlayOneShot(clip);
                        }
                        Close();yield break;
                    }
                    dropCaption.text=GameLocalization.Text("dlw.slums.logistics.transfer.received");
                    notice.text=GameLocalization.Text("dlw.slums.logistics.unlocked");
                    if(cells!=null)Destroy(cells);
                    yield return ReadInventory();
                    if(panel==null)yield break;
                    notice.text=GameLocalization.Text("dlw.slums.logistics.unlocked");
                    var audio=global::DownloadedResources.Load<AudioClip>("DynastyLegacy/quest_completion");
                    if(response.awarded>0&&audio!=null&&(AppSettings.I==null||AppSettings.I.SoundEnabled))panel.gameObject.AddComponent<AudioSource>().PlayOneShot(audio);
                }
                else
                {
                    notice.text=GameLocalization.Text(response?.error=="logistics-not-active"?"dlw.slums.logistics.no_parcel":"dlw.slums.quest.retry");
                    yield return ReadInventory();
                }
            }
        }
    }
    internal sealed class DLWSemParcelDrop:MonoBehaviour,IDropHandler
    {
        internal RectTransform Owner;internal Func<bool> Accept;internal Action Receive;
        public void OnDrop(PointerEventData e)
        {var drag=e.pointerDrag!=null?e.pointerDrag.GetComponent<DLWSemParcelDrag>():null;if(drag!=null&&drag.Owner==Owner&&drag.Dragging&&Accept?.Invoke()==true)Receive?.Invoke();}
    }
    internal sealed class DLWSemParcelDrag:MonoBehaviour,IBeginDragHandler,IDragHandler,IEndDragHandler
    {
        internal RectTransform Owner;internal Sprite Sprite;internal Func<bool> CanDrag;internal bool Dragging;
        private Image ghost;
        public void OnBeginDrag(PointerEventData e)
        {
            if(CanDrag?.Invoke()!=true||Owner==null)return;Dragging=true;
            ghost=new GameObject("ParcelDrag",typeof(RectTransform),typeof(Image)).GetComponent<Image>();ghost.transform.SetParent(Owner,false);
            ghost.sprite=Sprite;ghost.preserveAspect=true;ghost.raycastTarget=false;ghost.rectTransform.sizeDelta=new Vector2(150,120);OnDrag(e);
        }
        public void OnDrag(PointerEventData e)
        {if(Dragging&&ghost!=null&&RectTransformUtility.ScreenPointToLocalPointInRectangle(Owner,e.position,e.pressEventCamera,out var point))ghost.rectTransform.anchoredPosition=point;}
        public void OnEndDrag(PointerEventData e){Dragging=false;if(ghost!=null)Destroy(ghost.gameObject);}
        private void OnDisable(){Dragging=false;if(ghost!=null)Destroy(ghost.gameObject);}
    }
}
