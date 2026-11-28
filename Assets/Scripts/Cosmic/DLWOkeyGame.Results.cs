using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWOkeyGame
    {
        private void BuildResultCard()
        {
            awaitingDraw=false;beforeDraw=null;pendingDiscardId=-1;
            PhysicalAnchors(new Vector2(.50f,.65f),.14f,1000f/280f,out var ribbonMin,out var ribbonMax);
            var ribbon=Panel(body,"RoundResultRibbon",Color.white,ribbonMin,ribbonMax);
            if(!TableArt(ribbon,"win_ribbon",true))MenuArt(ribbon,"card");
            ribbon.raycastTarget=false;

            string title=WinnerSeat<0?T("result_draw"):WinnerSeat==0?T("result_won"):L("result_winner",SeatName(WinnerSeat));
            var headline=Label(ribbon.transform,"Result",title,42,new Vector2(.15f,.40f),new Vector2(.85f,.65f),true);
            headline.textWrappingMode=TextWrappingModes.NoWrap;headline.overflowMode=TextOverflowModes.Ellipsis;
            headline.color=new Color(1f,.85f,.40f);headline.richText=false;headline.fontStyle=FontStyles.Bold;
            var outline=headline.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.18f,.055f,.02f,.95f);outline.effectDistance=new Vector2(2,-2);

            string detail=OnlineMatch?(WinnerSeat<0?T("result_refund"):L("pot",entryCost*4)):T("result_solo");
            var detailLabel=Label(body,"ResultDetail",detail,18,new Vector2(.37f,.740f),new Vector2(.63f,.775f),true);
            detailLabel.color=Cream;detailLabel.fontStyle=FontStyles.Bold;
        }
    }
}
