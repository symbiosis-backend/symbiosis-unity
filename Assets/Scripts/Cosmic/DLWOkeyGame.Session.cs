namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWOkeyGame
    {
        private string rackSessionKey;
        private void ResetRackSession(string key,bool clearNetwork)
        {
            CancelInteractions();rackSessionKey=key;layoutReady=false;selected=-1;selectedTiles.Clear();
            rackSortMode=null;
            awaitingDraw=false;beforeDraw=null;drawTarget=-1;pendingDiscardId=-1;interactionMessage=null;resultSoundPlayed=false;
            if(clearNetwork)networkHand.Clear();
        }
        private void RejectRackAction()
        {
            awaitingDraw=false;beforeDraw=null;drawTarget=-1;pendingDiscardId=-1;
            selected=-1;selectedTiles.Clear();
        }
    }
}
