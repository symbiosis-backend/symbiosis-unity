#if UNITY_EDITOR
using System;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWOkeyGame
    {
        // Explicit editor opt-in only. Never invent online opponents or send fixture SOL to the server.
        private void LocalLobbyRequest(string operation,bool ready)
        {
            networkNoticeKey="editor_lobby";pollAt=Time.unscaledTime+10;
            if(operation=="create")
            {
                var profile=ProfileService.I?.Current;
                currentTable=new NetTable{tableId="editor-local-table",capacity=4,seatCount=1,selfSeat=0,isHost=true,hostSeat=0,
                    status="waiting_for_players",match=new NetMatch{started=false},players=new[]{new NetPlayer{
                        seatIndex=0,characterId=ownerCharacter,displayName=profile?.DisplayName??T("you"),profileName=profile?.DisplayName??T("you"),
                        avatarId=profile?.AvatarId??0,gender=profile?.Gender.ToString().ToLowerInvariant()??"male"}}};
            }
            else if(operation=="leave")
            {
                currentTable=null;availableTables=Array.Empty<NetTable>();
                if(returnToMainAfterLeave){onlinePage=false;boundToken=boundConnection=boundCharacter=null;ShowLobby();return;}
            }
            else if(operation=="ready" && currentTable?.players!=null)currentTable.players[0].ready=ready;
            else if(operation=="declare-pairs" && currentTable?.match!=null)
            {
                if(currentTable.match.pairIntents==null || currentTable.match.pairIntents.Length!=4)
                    currentTable.match.pairIntents=new bool[4];
                int seat=Mathf.Clamp(currentTable.selfSeat,0,3);currentTable.match.pairIntents[seat]=true;
            }
            else if(operation=="list")availableTables=Array.Empty<NetTable>();
            RenderTables();
        }
    }
}
#endif
