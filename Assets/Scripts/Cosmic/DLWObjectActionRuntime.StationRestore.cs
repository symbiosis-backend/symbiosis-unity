using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWObjectActionRuntime
    {
        private bool bottomStationRestore;
        private TMP_Text restoreCaption;
        private void LayoutBottomStationRestore()
        {
            if(info!=null)info.gameObject.SetActive(false);
            if(slumsExpand!=null)slumsExpand.gameObject.SetActive(false);
            if(actions.Count==0)return;
            for(int i=0;i<actions.Count;i++)actions[i].Proxy.gameObject.SetActive(i==0);
            var button=actions[0].Proxy;
            button.transform.Find("Icon")?.gameObject.SetActive(false);
            if(restoreCaption==null)
                restoreCaption=DLWObjectWindowUi.Label(button.transform,"RestoreCaption","",42,Vector2.zero,Vector2.one);
            DLWRadaMobileDialogue.StyleButton(button);
            restoreCaption.fontSize=42;restoreCaption.enableAutoSizing=false;
            restoreCaption.alignment=TextAlignmentOptions.Center;restoreCaption.margin=new Vector4(32,10,32,10);
            restoreCaption.text=GameLocalization.Text("dlw.slums.station.return");
            float width=Mathf.Min(uiRoot.rect.width*.9f,Mathf.Max(400,restoreCaption.GetPreferredValues(restoreCaption.text,float.PositiveInfinity,float.PositiveInfinity).x+80));
            float height=Mathf.Max(100,restoreCaption.GetPreferredValues(restoreCaption.text,width-64,float.PositiveInfinity).y+28);
            row.sizeDelta=new Vector2(width,height);
            DLWMarketUi.SetAnchors(button.image.rectTransform,Vector2.zero,Vector2.one);
        }
        private void PositionBottomStationRestore()
        {
            row.anchorMin=row.anchorMax=new Vector2(.5f,0);row.pivot=new Vector2(.5f,0);
            row.anchoredPosition=new Vector2(0,Mathf.Max(28,uiRoot.rect.height*.025f));
            row.SetAsLastSibling();
        }
    }
}
