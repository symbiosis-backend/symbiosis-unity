using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWMissingChildQuest
    {
        private void ShowHomeHygieneNotice(RectTransform parent,string message)
        {
            if(parent==null)return;
            var root=parent.GetComponentInParent<Canvas>()?.rootCanvas.transform as RectTransform;
            var shade=new GameObject("HygieneServiceNotice",typeof(RectTransform),typeof(Image),typeof(Canvas),typeof(GraphicRaycaster)).GetComponent<Image>();
            shade.transform.SetParent(root!=null?root:parent,false);DLWMarketUi.SetAnchors(shade.rectTransform,Vector2.zero,Vector2.one);
            shade.color=new Color(0,0,0,.8f);var canvas=shade.GetComponent<Canvas>();canvas.overrideSorting=true;canvas.sortingOrder=32767;
            DLWGameplayModalGuard.Attach(shade.gameObject);
            var card=RepairCard(shade.rectTransform,"NoticeCard",new Vector2(.20f,.25f),new Vector2(.80f,.75f)).rectTransform;
            var heading=RepairLabel(card,"Heading",GameLocalization.Text("dlw.needs.hygiene"),50,new Vector2(.06f,.73f),new Vector2(.94f,.94f));
            heading.alignment=TextAlignmentOptions.Center;heading.color=new Color(1f,.8f,.48f);
            RepairLabel(card,"Message",message,40,new Vector2(.07f,.32f),new Vector2(.93f,.73f)).alignment=TextAlignmentOptions.Center;
            RepairButton(card,"Understood",HomeGiftText("hint_understood"),new Vector2(.25f,.07f),new Vector2(.75f,.25f),()=>Destroy(shade.gameObject));
        }
    }
}
