using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Explicit menu entry routes only: station interiors retain their own lifecycle/header.
    internal static class DLWMenuScreenHeaderRoutes
    {
        internal static bool IsSector34(RectTransform root) => root!=null &&
            (root.gameObject.scene.name=="DLW_ShadowsQuarter" || SceneManager.GetActiveScene().name=="DLW_ShadowsQuarter");

        internal static Button FindButton(RectTransform root,string name)
        {
            if(root==null)return null;
            foreach(var button in root.GetComponentsInChildren<Button>(true))
                if(button.name==name)return button;
            return null;
        }

        internal static void AttachKnownFrame(RectTransform root,TMP_Text title,Button close)
        {
            if(!IsSector34(root) || close==null)return;
            switch(root.name)
            {
                case "SectorInformation":
                case "PlayerContacts":
                case "AcquaintanceProfile":
                case "AccountOverviewFrame":
                case "DLWRadioReceiverWindow":
                case "DynastyOverviewWindow":
                    DLWMenuScreenHeader.Attach(root,title,close);
                    break;
            }
        }
    }
}
