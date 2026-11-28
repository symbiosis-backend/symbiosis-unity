using TMPro;
using UnityEngine;
namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWMissingChildQuest
    {
        private void OpenHomeUpgradeWorkbench(RectTransform owner)
        {
            var view=CreateRepairView(owner,"HomeUpgradeWorkbench",RepairText("upgrade_workbench"),"",false);
            if(view==null)return;view.miranMode=true;view.upgradesMode=true;
            string[] sections={"bedroom","hygiene_room","personal_storage","management"};
            for(int i=0;i<sections.Length;i++)
            {
                string section=sections[i];float top=.84f-i*.185f;
                var button=RepairButton(view.page,"UpgradeSection_"+section,section=="management"?RepairText("upgrade_management"):HomeGiftText(section),
                    new Vector2(.035f,top-.15f),new Vector2(.245f,top),()=>{
                        view.upgradeSection=section;view.confirmedServiceAction=null;RenderHomeUpgradeWorkbench(view);
                    });
                button.GetComponentInChildren<TMP_Text>(true).fontSize=36;
            }
            var card=RepairCard(view.page,"UpgradeDetail",new Vector2(.275f,.10f),new Vector2(.965f,.84f)).rectTransform;
            RepairLabel(card,"UpgradeHeading",RepairText("shelf_upgrade_title"),48,new Vector2(.05f,.84f),new Vector2(.95f,.97f)).color=new Color(1f,.8f,.48f);
            view.status=RepairLabel(card,"CurrentCapacity","",56,new Vector2(.05f,.68f),new Vector2(.95f,.84f));view.status.alignment=TextAlignmentOptions.Center;
            view.price=RepairLabel(card,"NextCapacity","",38,new Vector2(.05f,.52f),new Vector2(.95f,.68f));view.price.alignment=TextAlignmentOptions.Center;
            view.amount=RepairLabel(card,"UpgradeCost","",36,new Vector2(.05f,.30f),new Vector2(.95f,.52f));view.amount.alignment=TextAlignmentOptions.Center;
            view.repair=RepairButton(card,"InstallShelfUpgrade","",new Vector2(.05f,.155f),new Vector2(.95f,.28f),()=>ConfirmShelfUpgrade(view));
            view.buy=RepairButton(card,"OpenShelf",RepairText("open_shelf"),new Vector2(.05f,.025f),new Vector2(.95f,.14f),()=>OpenHomeScrapShelf(view.page));
            view.note=RepairLabel(view.page,"OperationStatus","",28,new Vector2(.05f,.015f),new Vector2(.95f,.08f));view.note.alignment=TextAlignmentOptions.Center;
            RestorePendingMiranPayment(view);RenderHomeUpgradeWorkbench(view);StartCoroutine(PollRepairView(view));
            if(!string.IsNullOrEmpty(view.pendingTransaction))StartCoroutine(ResumeMiranPayment(view));
        }
        private void ConfirmShelfUpgrade(HomeRepairView view)
        {
            if(view.busy || !string.IsNullOrEmpty(view.pendingTransaction))return;
            var next=view.state?.shelf?.nextUpgrade;if(next==null)return;
            if(view.confirmedServiceAction!="upgrade_start" || view.confirmedUpgradeLevel!=next.level || view.confirmedServiceScrap!=next.cost)
            {
                view.confirmedServiceAction="upgrade_start";view.confirmedUpgradeLevel=next.level;view.confirmedServiceScrap=next.cost;view.confirmedServicePrice=0;
                view.note.text=RepairText("shelf_upgrade_confirm");RenderHomeUpgradeWorkbench(view);return;
            }
            StartCoroutine(HomeRepairMutation(view,"upgrade_start",next.cost));
        }
        private void RenderHomeUpgradeWorkbench(HomeRepairView view)
        {
            var card=(RectTransform)view.page.Find("UpgradeDetail");bool management=view.upgradeSection=="management";
            foreach(string section in new[]{"bedroom","hygiene_room","personal_storage","management"})
                if(view.page.Find("UpgradeSection_"+section)?.GetComponent<UnityEngine.UI.Button>() is UnityEngine.UI.Button button)
                    button.image.color=section==view.upgradeSection?new Color(1f,.83f,.46f):new Color(.93f,.89f,.82f);
            card.Find("UpgradeHeading").GetComponent<TMP_Text>().text=management?RepairText("shelf_upgrade_title"):HomeGiftText(view.upgradeSection);
            view.status.gameObject.SetActive(management);view.price.gameObject.SetActive(management);
            view.repair.gameObject.SetActive(management);view.buy.gameObject.SetActive(management);
            if(!management){view.amount.text=RepairText("room_upgrades_coming");return;}
            var shelf=view.state?.shelf;var next=shelf?.nextUpgrade;bool loaded=shelf!=null;
            int elapsed=Mathf.Max(0,Mathf.FloorToInt(Time.realtimeSinceStartup-view.receivedAt));
            int remaining=shelf==null?0:Mathf.Max(0,shelf.upgradeRemainingSeconds-elapsed);
            bool installing=shelf?.upgradeInstalling==true;
            if(!view.busy && view.confirmedServiceAction=="upgrade_start" && (next==null || next.level!=view.confirmedUpgradeLevel || next.cost!=view.confirmedServiceScrap))
            {view.confirmedServiceAction=null;view.note.text=RepairText("service_price_changed");}
            view.status.text=loaded?RepairText("shelf_capacity")+": "+shelf.capacity:RepairText("loading");
            view.price.text=loaded?RepairText("shelf_stock")+": "+shelf.metalScrap+" / "+shelf.capacity:"";
            view.amount.text=installing?shelf.capacity+" → "+(200*(shelf.upgradeTargetLevel+1))+"\n"+RepairText("shelf_upgrade_installing")+" · "+ServiceTime(remaining):next!=null?
                shelf.capacity+" → "+next.capacity+"\n"+next.cost+" "+RepairText("scrap_unit")+" · "+ServiceTime(next.durationSeconds):
                RepairText(loaded && shelf.upgradeLevel>=2?"shelf_upgrade_max":"loading");
            view.repair.interactable=loaded && next!=null && !installing && !view.busy && string.IsNullOrEmpty(view.pendingTransaction) && shelf.canUpgrade;
            view.repair.GetComponentInChildren<TMP_Text>(true).text=installing?RepairText("shelf_upgrade_installing")+" · "+ServiceTime(remaining):
                !loaded?RepairText("loading"):shelf.upgradeLevel>=2?RepairText("shelf_upgrade_max"):
                RepairText(view.confirmedServiceAction=="upgrade_start"?"service_confirm":"shelf_upgrade_start");
            view.buy.interactable=!view.busy;
        }
    }
}
