using System;
using System.Collections;
using TMPro;
using UnityEngine;
namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWMissingChildQuest
    {
        private void OpenMiranHomeService(RectTransform owner,string room)
        {
            var view=CreateRepairView(owner,"HomeMiranService",RepairText("miran_service_title"),room,false);
            if(view==null)return;view.miranMode=true;
            var intro=RepairCard(view.page,"MiranIntroduction",new Vector2(.035f,.66f),new Vector2(.965f,.84f)).rectTransform;
            RepairLabel(intro,"MiranQuote",RepairText("miran_service_intro"),36,new Vector2(.025f,.08f),new Vector2(.975f,.92f));
            view.serviceSummary=RepairLabel(view.page,"ServiceSummary",HomeGiftText(room),32,new Vector2(.05f,.565f),new Vector2(.95f,.65f));
            view.serviceSummary.alignment=TextAlignmentOptions.Center;
            var once=RepairCard(view.page,"OneTimeService",new Vector2(.035f,.095f),new Vector2(.485f,.55f)).rectTransform;
            RepairLabel(once,"Heading",RepairText("service_once_title"),44,new Vector2(.05f,.81f),new Vector2(.95f,.97f)).color=new Color(1f,.8f,.48f);
            view.onceDescription=RepairLabel(once,"Description","",34,new Vector2(.06f,.30f),new Vector2(.94f,.80f));
            view.serviceOnce=RepairButton(once,"OrderRepair","",new Vector2(.06f,.08f),new Vector2(.94f,.27f),()=>ConfirmMiranService(view,"service_once"));
            var contract=RepairCard(view.page,"ContinuousService",new Vector2(.515f,.095f),new Vector2(.965f,.55f)).rectTransform;
            RepairLabel(contract,"Heading",RepairText("contract_title"),44,new Vector2(.05f,.81f),new Vector2(.95f,.97f)).color=new Color(1f,.8f,.48f);
            view.contractDescription=RepairLabel(contract,"Description","",32,new Vector2(.06f,.34f),new Vector2(.94f,.80f));
            view.contractStart=RepairButton(contract,"StartContract","",new Vector2(.06f,.18f),new Vector2(.94f,.32f),()=>ConfirmMiranService(view,"contract_start"));
            view.contractCancel=RepairButton(contract,"StopContract",RepairText("contract_stop"),new Vector2(.06f,.035f),new Vector2(.94f,.16f),()=>ConfirmMiranService(view,"contract_cancel"));
            view.note=RepairLabel(view.page,"OperationStatus",RepairText("service_manual_renewal"),28,new Vector2(.05f,.012f),new Vector2(.95f,.08f));
            view.note.alignment=TextAlignmentOptions.Center;
            RestorePendingMiranPayment(view);
            RenderMiranHomeService(view);StartCoroutine(PollRepairView(view));
            if(!string.IsNullOrEmpty(view.pendingTransaction))StartCoroutine(ResumeMiranPayment(view));
        }
        private void ConfirmMiranService(HomeRepairView view,string action)
        {
            if(view.homeContractMode){ConfirmAllRoomsMiranContract(view,action);return;}
            if(view.busy || !string.IsNullOrEmpty(view.pendingTransaction))return;
            var room=RepairRoom(view);if(room==null)return;
            int price=action=="service_once"?room.serviceOncePrice:action=="contract_start"?room.contractPrice:0;
            int scrap=action=="contract_cancel"?0:room.maintenanceScrapCost;
            if(view.confirmedServiceAction!=action || view.confirmedServicePrice!=price || view.confirmedServiceScrap!=scrap)
            {
                view.confirmedServiceAction=action;view.confirmedServicePrice=price;view.confirmedServiceScrap=scrap;
                view.note.text=RepairText(action=="contract_cancel"?"contract_stop_confirm":"service_payment_confirm");
                RenderMiranHomeService(view);return;
            }
            StartCoroutine(HomeRepairMutation(view,action,view.confirmedServiceScrap));
        }
        [Serializable] private sealed class PendingMiranPayment
        {public string action,transaction;public int amount,price,upgradeLevel;}
        private static string MiranPaymentKey(HomeRepairView view)=>"DynastyLegacy.HomeMiranPayment."+view.character+"."+(view.upgradesMode?"shelf-upgrade":string.IsNullOrEmpty(view.room)?"all":view.room);
        private static void SavePendingMiranPayment(HomeRepairView view)
        {
            PlayerPrefs.SetString(MiranPaymentKey(view),JsonUtility.ToJson(new PendingMiranPayment{
                action=view.pendingAction,transaction=view.pendingTransaction,amount=view.pendingAmount,price=view.pendingExpectedPrice,upgradeLevel=view.confirmedUpgradeLevel}));
            PlayerPrefs.Save();
        }
        private static void RestorePendingMiranPayment(HomeRepairView view)
        {
            string json=PlayerPrefs.GetString(MiranPaymentKey(view),"");if(string.IsNullOrEmpty(json))return;
            PendingMiranPayment pending=null;try{pending=JsonUtility.FromJson<PendingMiranPayment>(json);}catch(ArgumentException){}
            if(pending==null || string.IsNullOrEmpty(pending.transaction) ||
                (pending.action!="service_once" && pending.action!="contract_start" && pending.action!="contract_cancel" && pending.action!="home_contract_start" && pending.action!="home_contract_cancel" && pending.action!="upgrade_start"))return;
            view.pendingAction=pending.action;view.pendingTransaction=pending.transaction;view.pendingAmount=pending.amount;
            view.pendingExpectedPrice=pending.price;view.confirmedUpgradeLevel=pending.upgradeLevel;
        }
        private IEnumerator ResumeMiranPayment(HomeRepairView view)
        {
            if(view.resolvingMiranPayment)yield break;view.resolvingMiranPayment=true;
            while(RepairViewCurrent(view) && !string.IsNullOrEmpty(view.pendingTransaction))
            {
                if(!view.busy)
                {
                    view.note.text=RepairText("service_payment_pending");
                    yield return HomeRepairMutation(view,view.pendingAction,view.pendingAmount);
                }
                if(!string.IsNullOrEmpty(view.pendingTransaction))yield return new WaitForSecondsRealtime(5f);
            }
            view.resolvingMiranPayment=false;
        }
        private static string ServiceTime(int seconds)=>Mathf.Max(0,seconds)/3600+":"+((Mathf.Max(0,seconds)%3600)/60).ToString("00")+":"+(Mathf.Max(0,seconds)%60).ToString("00");
        private void RenderMiranHomeService(HomeRepairView view)
        {
            if(view.page==null)return;
            if(view.homeContractMode){RenderAllRoomsMiranContract(view);return;}
            var room=RepairRoom(view);
            bool known=room!=null && room.serviceOncePrice>0 && room.contractPrice>0;
            int stock=view.state?.shelf?.metalScrap??0;
            int missing=room?.maintenanceScrapCost??0;
            int elapsed=Mathf.Max(0,Mathf.FloorToInt(Time.realtimeSinceStartup-view.receivedAt));
            int seconds=room==null?0:Mathf.Max(0,room.contractRemainingSeconds-elapsed);
            bool active=room?.contractActive==true && seconds>0;
            bool walletKnown=DLWImperialCurrencyService.TryGetCurrent(out long solars,out _);
            view.serviceSummary.text=HomeGiftText(view.room=="hygiene"?"hygiene_room":view.room=="personalStorage"?"personal_storage":view.room)+
                " · "+RepairText("shelf_stock")+": "+stock+" · SOL: "+(walletKnown?solars.ToString():"—");
            if(!view.busy && view.confirmedServiceAction!=null &&
                ((view.confirmedServiceAction=="service_once" && view.confirmedServicePrice!=room?.serviceOncePrice) ||
                 (view.confirmedServiceAction=="contract_start" && view.confirmedServicePrice!=room?.contractPrice) ||
                 (view.confirmedServiceAction!="contract_cancel" && view.confirmedServiceScrap!=missing)))
            {view.confirmedServiceAction=null;view.note.text=RepairText("service_price_changed");}
            view.onceDescription.text=RepairText("service_once_description")+"\n\n"+(known?
                room.serviceOncePrice+" SOL + "+missing+" "+RepairText("scrap_unit"):RepairText("loading"));
            string status=active?(room.contractPaused?RepairText("contract_paused"):RepairText("contract_active"))+" · "+ServiceTime(seconds):RepairText("contract_inactive");
            view.contractDescription.text=RepairText("contract_description")+"\n"+status+"\n"+(known?
                room.contractPrice+" SOL · "+ServiceTime(room.contractDurationSeconds)+
                (active?"":"\n"+RepairText("start_scrap")+": "+missing):RepairText("loading"));
            view.serviceOnce.interactable=known && !view.busy && string.IsNullOrEmpty(view.pendingTransaction) && room.restored && missing>0 && stock>=missing && walletKnown && solars>=room.serviceOncePrice;
            view.contractStart.interactable=known && room.canStartContract && !view.busy && string.IsNullOrEmpty(view.pendingTransaction) && room.restored && stock>=missing && walletKnown && solars>=room.contractPrice;
            if(room?.contractBlockedByHome==true)view.contractDescription.text+="\n"+RepairText("home_contract_covers_room");
            view.contractCancel.interactable=known && !view.busy && string.IsNullOrEmpty(view.pendingTransaction) && active;
            view.serviceOnce.GetComponentInChildren<TMP_Text>(true).text=view.confirmedServiceAction=="service_once"?RepairText("service_confirm")+" · "+room.serviceOncePrice+" SOL":RepairText("service_order");
            view.contractStart.GetComponentInChildren<TMP_Text>(true).text=view.confirmedServiceAction=="contract_start"?RepairText("service_confirm")+" · "+room.contractPrice+" SOL":RepairText(active?"contract_extend":"contract_sign");
            view.contractCancel.GetComponentInChildren<TMP_Text>(true).text=RepairText(view.confirmedServiceAction=="contract_cancel"?"service_confirm":"contract_stop");
        }
    }
}
