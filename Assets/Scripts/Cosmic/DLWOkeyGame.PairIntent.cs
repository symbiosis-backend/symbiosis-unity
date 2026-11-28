using UnityEngine;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWOkeyGame
    {
        private DLWOkeyRules pairIntentRules;
        private bool soloPairIntent;

        private void SyncSoloPairIntentRound()
        {
            if(object.ReferenceEquals(pairIntentRules,rules))return;
            pairIntentRules=rules;soloPairIntent=false;
        }

        private bool PairIntentActive
        {
            get
            {
                if(OnlineMatch)return SeatPairIntent(0);
                SyncSoloPairIntentRound();
                return rules!=null && soloPairIntent;
            }
        }

        private bool CanDeclarePairs
        {
            get
            {
                if(PairIntentActive || GestureLocked)return false;
                if(OnlineMatch)return currentTable?.match!=null && !currentTable.match.finished &&
                    !requestBusy && pendingRequest==null;
                SyncSoloPairIntentRound();
                return rules!=null && !rules.Finished;
            }
        }

        private bool SeatPairIntent(int relative)
        {
            if(relative<0 || relative>=DLWOkeyRules.PlayerCount)return false;
            if(OnlineMatch)
            {
                bool[] intents=currentTable?.match?.pairIntents;
                int absolute=AbsoluteSeat(relative);
                return intents!=null && absolute>=0 && absolute<intents.Length && intents[absolute];
            }
            SyncSoloPairIntentRound();
            return relative==0 && rules!=null && soloPairIntent;
        }

        private void DeclarePairs()
        {
            if(!CanDeclarePairs)return;
            if(OnlineMatch)Send("declare-pairs");
            else
            {
                SyncSoloPairIntentRound();soloPairIntent=true;
                DLWOkeyAudio.Play(gameObject,"tile_place",.35f);RenderRound();
            }
        }
    }
}
