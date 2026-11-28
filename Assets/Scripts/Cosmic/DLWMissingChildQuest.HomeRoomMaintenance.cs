using TMPro;
using UnityEngine;
using UnityEngine.UI;
using MahjongGame.Monetization;
namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWMissingChildQuest
    {
        private void RenderHomeRoomMaintenance(HomeRepairView view,HomeRepairRoom state,int stock)
        {
            var main=(RectTransform)view.page.Find("RoomRestoration");
            DLWMarketUi.SetAnchors(main,new Vector2(.035f,.075f),new Vector2(.595f,.84f));
            var heading=main.Find("Heading").GetComponent<TMP_Text>();heading.text=RepairText("condition_title");
            DLWMarketUi.SetAnchors(heading.rectTransform,new Vector2(.05f,.87f),new Vector2(.95f,.97f));
            var description=main.Find("Description").GetComponent<TMP_Text>();description.text=RepairText("maintenance_description");
            description.fontSize=34;
            DLWMarketUi.SetAnchors(description.rectTransform,new Vector2(.05f,.72f),new Vector2(.95f,.86f));
            main.Find("ScrapIcon").gameObject.SetActive(false);
            bool known=state!=null && state.maxDurability>0;
            int elapsed=Mathf.Max(0,Mathf.FloorToInt(Time.realtimeSinceStartup-view.receivedAt));
            int remaining=known?Mathf.Max(0,state.secondsToEmpty-elapsed):0;
            int maximum=known?state.maxDurability:100;
            int health=known?Mathf.Clamp(Mathf.CeilToInt(remaining/288f),0,maximum):100;
            int cost=maximum-health;
            DLWMarketUi.SetAnchors(view.amount.rectTransform,new Vector2(.05f,.55f),new Vector2(.95f,.71f));
            view.amount.text=known?health+" / "+maximum:"— / "+maximum;
            view.amount.fontSize=72;view.amount.alignment=TextAlignmentOptions.Center;
            view.amount.color=health>50?new Color(.45f,.9f,.58f):health>0?new Color(1f,.8f,.35f):new Color(1f,.35f,.28f);
            var info=main.Find("MaintenanceInfo")?.GetComponent<TMP_Text>();
            if(info==null)
            {
                info=RepairLabel(main,"MaintenanceInfo","",32,new Vector2(.05f,.33f),new Vector2(.95f,.54f));
                RepairButton(main,"OpenScrapShelf",RepairText("open_shelf"),new Vector2(.05f,.055f),new Vector2(.95f,.16f),()=>OpenHomeScrapShelf(view.page));
                var contract=RepairButton(view.page,"MaintenanceContract",RepairText("maintenance_contract"),new Vector2(.62f,.075f),new Vector2(.965f,.175f),()=>OpenMiranHomeService(view.page,view.room));
                contract.interactable=true;
                contract.GetComponentInChildren<TMP_Text>(true).fontSize=32;
                contract.GetComponentInChildren<TMP_Text>(true).textWrappingMode=TextWrappingModes.Normal;
            }
            string time=remaining/3600+":"+((remaining%3600)/60).ToString("00")+":"+(remaining%60).ToString("00");
            info.text=known?RepairText("durability_time")+": "+time+"\n"+RepairText("shelf_stock")+": "+stock+"\n"+
                (state.mechanicsUnlocked?RepairText("maintenance_rate"):RepairText("mechanics_required")):RepairText("unavailable");
            view.repair.gameObject.SetActive(true);
            DLWMarketUi.SetAnchors(view.repair.image.rectTransform,new Vector2(.05f,.18f),new Vector2(.95f,.30f));
            view.repair.interactable=known && !view.busy && cost>0 && state.mechanicsUnlocked && stock>=cost;
            var repairCaption=view.repair.GetComponentInChildren<TMP_Text>(true);
            repairCaption.fontSize=34;repairCaption.text=!known?RepairText("unavailable"):cost==0?RepairText("condition_full"):
                !state.mechanicsUnlocked?RepairText("mechanics_required"):RepairText("maintenance_repair")+" · "+cost+" "+RepairText("scrap_unit");
            view.page.Find("KeremPurchase").gameObject.SetActive(false);
            view.page.Find("VideoRestoration").gameObject.SetActive(true);
            DLWMarketUi.SetAnchors((RectTransform)view.page.Find("VideoRestoration"),new Vector2(.62f,.20f),new Vector2(.965f,.465f));
            view.page.Find("VideoRestoration/Heading").GetComponent<TMP_Text>().text=RepairText("maintenance_video_title");
            view.page.Find("VideoRestoration/Heading").GetComponent<TMP_Text>().fontSize=34;
            view.adDescription.fontSize=28;view.adDescription.text=RepairText("maintenance_video_description");
            bool ready=view.videoCompleted || MonetizationService.Ensure().CanShowHomeRoomRestorationRewardedAd();
            view.ad.interactable=known && !view.busy && cost>0 && !string.IsNullOrEmpty(view.ticket) && ready;
            view.adLabel.text=view.videoCompleted?RepairText("claim_video"):ready?RepairText("watch_restore"):RepairText("ad_loading");
            view.status.fontSize=36;view.status.alignment=TextAlignmentOptions.Center;
            view.status.text=known?RepairText("condition_title")+" · "+health+" / "+maximum:RepairText("unavailable");
            view.status.color=view.amount.color;
        }
    }
}
