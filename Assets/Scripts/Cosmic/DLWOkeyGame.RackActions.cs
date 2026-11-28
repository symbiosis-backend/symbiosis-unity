using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWOkeyGame
    {
        private void BuildRackSideActions()
        {
            var frame=DLWOkeyTableGeometry.Frame(body.rect.width,body.rect.height);
            float width=Mathf.Min(160f,frame.X*body.rect.width-24f);
            float height=Mathf.Min(68f,frame.Height*body.rect.height*.22f);
            float step=(height+12f)/body.rect.height,centerY=frame.Y+frame.Height*.5f;
            float left=frame.X*.5f,right=1f-left;
            RackSortButton("Colors",T("sort_colors_short"),DLWOkeyRackSortMode.Colors,left,centerY+step,width,height);
            RackSortButton("Numbers",T("sort_numbers"),DLWOkeyRackSortMode.Numbers,left,centerY,width,height);
            RackSortButton("Melds",T("sort_melds_short"),DLWOkeyRackSortMode.Melds,left,centerY-step,width,height);
            RackSortButton("Pairs",T("sort_pairs"),DLWOkeyRackSortMode.Pairs,right,centerY+step*.5f,width,height);
            var declare=RackSideButton("DeclarePairs",T(PairIntentActive?"pairs_declared":"declare_pairs"),DeclarePairs,
                right,centerY-step*.5f,width,height);
            declare.interactable=CanDeclarePairs;
            if(PairIntentActive && pendingRequest==null)
                Label(body,"PairIntent",T("pairs_declared"),17,new Vector2(.38f,.425f),new Vector2(.62f,.455f),true).color=Gold;
        }

        private void RackSortButton(string name,string caption,DLWOkeyRackSortMode mode,float x,float y,float width,float height)
        {
            var button=RackSideButton(name,caption,()=>ApplyRackSort(mode),x,y,width,height);
            button.interactable=!GestureLocked;
            if(rackSortMode==mode)
            {
                var accent=Panel(button.transform,"ActiveSort",Gold,new Vector2(.25f,.12f),new Vector2(.75f,.15f));
                accent.raycastTarget=false;
            }
        }

        private Button RackSideButton(string name,string caption,UnityEngine.Events.UnityAction action,float x,float y,float width,float height)
        {
            var half=new Vector2(width/body.rect.width,height/body.rect.height)*.5f;
            var center=new Vector2(x,y);
            var button=TableButton(name,caption,action,center-half,center+half);
            var label=button.GetComponentInChildren<TMP_Text>();
            label.fontSizeMax=16;label.fontSizeMin=12;
            label.textWrappingMode=TextWrappingModes.Normal;
            label.rectTransform.offsetMin=new Vector2(14,10);label.rectTransform.offsetMax=new Vector2(-14,-10);
            return button;
        }
    }
}
