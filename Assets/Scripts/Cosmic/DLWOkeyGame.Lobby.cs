using TMPro;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWOkeyGame
    {
        private void BuildWaitingTable()
        {
            Place((RectTransform)body.Find("Title"),new Vector2(.06f,.78f),new Vector2(.35f,.85f));
            var stakes=body.Find("Stakes");
            Place((RectTransform)stakes,new Vector2(.64f,.78f),new Vector2(.94f,.85f));
            stakes.GetComponent<TMP_Text>().alignment=TextAlignmentOptions.MidlineRight;
            var felt=Panel(body,"WaitingTable",Color.white,new Vector2(.235f,.235f),new Vector2(.765f,.765f));
            MenuArt(felt,"table_lobby");felt.raycastTarget=false;
            Label(body,"StartTerms",T("mode_subtitle"),22,new Vector2(.30f,.55f),new Vector2(.70f,.63f),true).color=Cream;
            int readyCount=0;
            if(currentTable.players!=null)
                foreach(var player in currentTable.players)
                    if(player.ready)readyCount++;
            Label(body,"Waiting",L("waiting_players",readyCount),24,new Vector2(.33f,.475f),new Vector2(.67f,.545f),true).color=Muted;
            Vector2[] positions={new Vector2(.375f,.175f),new Vector2(.695f,.43f),
                new Vector2(.375f,.69f),new Vector2(.055f,.43f)};
            for(int relative=0;relative<4;relative++)
            {
                int seat=AbsoluteSeat(relative);NetPlayer player=null;
                if(currentTable.players!=null)foreach(var candidate in currentTable.players)
                    if(candidate.seatIndex==seat){player=candidate;break;}
                BuildLobbySeat(relative,positions[relative],player);
            }
            bool ready=false;
            if(currentTable.players!=null)foreach(var player in currentTable.players)if(player.seatIndex==SelfSeat)ready=player.ready;
            string readyCaption=requestBusy && pendingOperation=="ready"?T("working"):ready?T("unready"):T("ready_action");
            var action=LobbyButton(body,"Ready",readyCaption,
                ()=>Send("ready",currentTable.tableId,!ready),new Vector2(.37f,.355f),new Vector2(.63f,.445f),!ready);
            action.interactable=!requestBusy && pendingRequest==null;
        }
        private void BuildLobbySeat(int relative,Vector2 position,NetPlayer player)
        {
            bool occupied=player!=null;
            var card=Panel(body,"Seat"+relative,Color.white,position,position+new Vector2(.25f,.145f));
            if(!MenuV3Art(card,"mode_card"))MenuArt(card,"card");card.raycastTarget=false;
            var avatar=Panel(card.transform,"Avatar",Color.clear,new Vector2(.045f,.18f),new Vector2(.265f,.82f));
            avatar.raycastTarget=false;
            if(occupied)DrawPlayerProfile(avatar.rectTransform,player,player.seatIndex==SelfSeat,player.ready);
            else
            {
                DLWOkeyProfileAvatar.Draw(avatar.rectTransform,null,false);
                foreach(var graphic in avatar.GetComponentsInChildren<OkeyAvatarGraphic>())if(graphic.ring)graphic.color=Muted*.65f;
                Label(avatar.transform,"Vacancy","+",32,new Vector2(.08f,.08f),new Vector2(.92f,.92f),true).color=Muted;
            }
            var name=Label(card.transform,"Name",occupied?player.displayName:T("free_seat"),25,
                new Vector2(.32f,.49f),new Vector2(.95f,.90f));
            name.color=occupied?Cream:Muted;name.textWrappingMode=TextWrappingModes.NoWrap;name.richText=false;name.overflowMode=TextOverflowModes.Ellipsis;
            if(occupied)
            {
                var state=Label(card.transform,"Status",T(player.ready?"ready":"not_ready"),20,
                    new Vector2(.32f,.12f),new Vector2(.95f,.45f));
                state.color=player.ready?new Color(.40f,.85f,.65f):Muted;
            }
        }
    }
}
