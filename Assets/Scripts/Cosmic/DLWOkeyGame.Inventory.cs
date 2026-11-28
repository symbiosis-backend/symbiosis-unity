using UnityEngine;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWOkeyGame
    {
        private RectTransform cashInventoryHost;
        private bool cashInventoryWasVisible;
        private bool CashInventoryVisible=>cashInventoryHost!=null &&
            cashInventoryHost.Find("CharacterCharacteristicsShade")?.gameObject.activeInHierarchy==true;
        private static bool NeedsCashInventory(string key)=>key=="cash_slot_required" || key=="physical_funds" || key=="cash_sync_error";
        private bool CashInventorySuggested=>(onlinePage && NeedsCashInventory(networkNoticeKey)) ||
            (body!=null && body.Find("PaymentNotice")!=null && NeedsCashInventory(paymentNoticeKey));
        private static string OkeyCashErrorKey(string error)
        {
            switch(error)
            {
                case "oz-okey-cash-slot-required":return "cash_slot_required";
                case "oz-okey-insufficient-physical-solars":
                case "oz-okey-cash-inventory-missing":return "physical_funds";
                case "oz-okey-cash-mirror-conflict":return "cash_sync_error";
                default:return null;
            }
        }
        private void OpenCashInventory()
        {
            if(!DLWOnlineCharacterRosterService.TryGetActive(out var active))return;
            CancelInteractions();CloseSortChoices();
            if(cashInventoryHost==null)
            {
                var host=Panel(safe,"CashInventoryOverlay",Color.clear,Vector2.zero,Vector2.one);
                host.raycastTarget=false;cashInventoryHost=host.rectTransform;
            }
            DLWCharacterCharacteristicsRuntime.Open(cashInventoryHost,active,true);
            cashInventoryWasVisible=CashInventoryVisible;
            RefreshHelpInteraction();
        }
        private void TickCashInventory()
        {
            bool visible=CashInventoryVisible;
            if(visible==cashInventoryWasVisible)return;
            cashInventoryWasVisible=visible;RefreshHelpInteraction();
            if(!visible && menuWalletAction!=null && menuWalletAction.IsInteractable())menuWalletAction.Select();
            // Freeing inventory space never submits a paid/game command automatically.
        }
    }
}
