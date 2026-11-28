using TMPro;
using UnityEngine;
namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWMissingChildQuest
    {
        private void OpenAllRoomsMiranContract(RectTransform owner)
        {
            var view=CreateRepairView(owner,"AllRoomsMiranContract",RepairText("home_contract_title"),"",false);
            if(view==null)return;view.miranMode=true;view.homeContractMode=true;
            var rooms=RepairCard(view.page,"CoveredRooms",new Vector2(.035f,.27f),new Vector2(.485f,.84f)).rectTransform;
            RepairLabel(rooms,"Heading",RepairText("home_contract_rooms"),44,new Vector2(.06f,.81f),new Vector2(.94f,.97f)).color=new Color(1f,.8f,.48f);
            view.serviceSummary=RepairLabel(rooms,"RoomSummary","",36,new Vector2(.06f,.16f),new Vector2(.94f,.80f));
            RepairButton(view.page,"OpenScrapShelf",RepairText("open_shelf"),new Vector2(.06f,.10f),new Vector2(.46f,.23f),()=>OpenHomeScrapShelf(view.page));
            var contract=RepairCard(view.page,"WholeHomeContract",new Vector2(.515f,.10f),new Vector2(.965f,.84f)).rectTransform;
            RepairLabel(contract,"Heading",RepairText("home_contract_heading"),44,new Vector2(.06f,.85f),new Vector2(.94f,.97f)).color=new Color(1f,.8f,.48f);
            view.contractDescription=RepairLabel(contract,"Description","",34,new Vector2(.06f,.36f),new Vector2(.94f,.84f));
            view.price=RepairLabel(contract,"Price","",48,new Vector2(.06f,.27f),new Vector2(.94f,.36f));
            view.price.alignment=TextAlignmentOptions.Center;
            view.contractStart=RepairButton(contract,"StartContract","",new Vector2(.06f,.145f),new Vector2(.94f,.255f),()=>ConfirmMiranService(view,"home_contract_start"));
            view.contractCancel=RepairButton(contract,"StopContract",RepairText("contract_stop"),new Vector2(.06f,.025f),new Vector2(.94f,.13f),()=>ConfirmMiranService(view,"home_contract_cancel"));
            view.note=RepairLabel(view.page,"OperationStatus",RepairText("service_manual_renewal"),28,new Vector2(.05f,.012f),new Vector2(.95f,.08f));
            view.note.alignment=TextAlignmentOptions.Center;
            RestorePendingMiranPayment(view);RenderAllRoomsMiranContract(view);StartCoroutine(PollRepairView(view));
            if(!string.IsNullOrEmpty(view.pendingTransaction))StartCoroutine(ResumeMiranPayment(view));
        }
        private void ConfirmAllRoomsMiranContract(HomeRepairView view,string action)
        {
            if(view.busy || !string.IsNullOrEmpty(view.pendingTransaction))return;
            var offer=view.state?.homeContract;if(offer==null)return;
            bool cancel=action=="home_contract_cancel";
            int price=cancel?0:offer.price,scrap=cancel?0:offer.requiredScrap;
            if(view.confirmedServiceAction!=action || view.confirmedServicePrice!=price || view.confirmedServiceScrap!=scrap)
            {
                view.confirmedServiceAction=action;view.confirmedServicePrice=price;view.confirmedServiceScrap=scrap;
                view.note.text=RepairText(cancel?"contract_stop_confirm":"service_payment_confirm");
                RenderAllRoomsMiranContract(view);return;
            }
            StartCoroutine(HomeRepairMutation(view,action,scrap));
        }
        private void RenderAllRoomsMiranContract(HomeRepairView view)
        {
            var offer=view.state?.homeContract;bool known=offer!=null && offer.dailyPrice>0;
            int stock=view.state?.shelf?.metalScrap??0;
            bool walletKnown=DLWImperialCurrencyService.TryGetCurrent(out long solars,out _);
            string RoomLine(string title,HomeRepairRoom room)=>HomeGiftText(title)+"\n"+
                (room?.restored==true?Mathf.RoundToInt(room.durability)+" / "+room.maxDurability:RepairText("not_restored"));
            view.serviceSummary.text=RoomLine("bedroom",view.state?.rooms?.bedroom)+"\n\n"+
                RoomLine("hygiene_room",view.state?.rooms?.hygiene)+"\n\n"+
                RoomLine("personal_storage",view.state?.rooms?.personalStorage);
            int elapsed=Mathf.Max(0,Mathf.FloorToInt(Time.realtimeSinceStartup-view.receivedAt));
            int remaining=known?Mathf.Max(0,offer.remainingSeconds-elapsed):0;
            bool active=known && offer.active && remaining>0;
            string status=!known?RepairText("loading"):active?(offer.paused?RepairText("contract_paused"):RepairText("contract_active"))+" · "+ServiceTime(remaining):RepairText("contract_inactive");
            string conflict=offer?.conflict=="rooms-not-restored"?RepairText("home_contract_restore_first"):
                offer?.conflict=="individual-contract-active"?RepairText("home_contract_individual_conflict"):"";
            view.contractDescription.text=RepairText("home_contract_description")+"\n\n"+status+"\n"+
                RepairText("shelf_stock")+": "+stock+" · SOL: "+(walletKnown?solars.ToString():"—")+
                (known?"\n"+RepairText("start_scrap")+": "+offer.requiredScrap:"")+
                (string.IsNullOrEmpty(conflict)?"":"\n"+conflict);
            view.price.text=known?offer.price+" SOL · "+ServiceTime(offer.durationSeconds):RepairText("loading");
            if(!view.busy && view.confirmedServiceAction=="home_contract_start" &&
                (!known || view.confirmedServicePrice!=offer.price || view.confirmedServiceScrap!=offer.requiredScrap))
            {view.confirmedServiceAction=null;view.note.text=RepairText("service_price_changed");}
            view.contractStart.interactable=known && !view.busy && string.IsNullOrEmpty(view.pendingTransaction) && offer.canStart;
            view.contractCancel.interactable=active && !view.busy && string.IsNullOrEmpty(view.pendingTransaction);
            view.contractStart.GetComponentInChildren<TMP_Text>(true).text=RepairText(view.confirmedServiceAction=="home_contract_start"?"service_confirm":active?"contract_extend":"contract_sign");
            view.contractCancel.GetComponentInChildren<TMP_Text>(true).text=RepairText(view.confirmedServiceAction=="home_contract_cancel"?"service_confirm":"contract_stop");
        }
    }
}
