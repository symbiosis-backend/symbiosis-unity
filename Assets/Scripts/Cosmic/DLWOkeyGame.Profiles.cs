using UnityEngine;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWOkeyGame
    {
        private void DrawPlayerProfile(RectTransform zone,NetPlayer player,bool own,bool active)
        {
            var sprite=own?DLWOkeyProfileAvatar.Local():player!=null?DLWOkeyProfileAvatar.BuiltIn(player.avatarId,player.gender):null;
            if(!own && !localPlaytest && player!=null && currentTable!=null)
            {
                string account=!string.IsNullOrWhiteSpace(player.publicPlayerId)?player.publicPlayerId:player.characterId;
                if(!string.IsNullOrWhiteSpace(account))
                {
                    // Character ID pins seat identity; the image still comes only
                    // from the account-profile avatar endpoint, never a portrait.
                    string identity=account+":"+player.characterId+":"+player.avatarId+":"+player.gender;
                    sprite=DLWOkeyAvatarCache.Attach(gameObject).Get(currentTable.tableId,player.seatIndex,identity,sprite,zone,active);
                }
            }
            DLWOkeyProfileAvatar.Draw(zone,sprite,active);
        }
        private void DrawSeatProfile(RectTransform zone,int relative,bool active)
        {
            if(OnlineMatch && currentTable.players!=null)
            {
                foreach(var player in currentTable.players)if(player.seatIndex==AbsoluteSeat(relative))
                {DrawPlayerProfile(zone,player,relative==0,active);return;}
            }
            DLWOkeyProfileAvatar.Draw(zone,SeatAvatar(relative),active);
        }
    }
}
