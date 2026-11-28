namespace MahjongGame.Cosmic
{
    internal enum DLWOkeyEntryMenuState { Ready,Busy,Loading,Retry,Insufficient }
    internal static class DLWOkeyEntryMenu
    {
        internal static DLWOkeyEntryMenuState Resolve(bool busy,bool walletLoading,bool pendingEntry,bool walletKnown,long wallet,long cost)
        {
            if(busy)return DLWOkeyEntryMenuState.Busy;
            // A receipt may already be paid: recovery must work even at zero balance.
            if(pendingEntry)return DLWOkeyEntryMenuState.Retry;
            if(walletLoading)return DLWOkeyEntryMenuState.Loading;
            if(walletKnown && wallet<cost)return DLWOkeyEntryMenuState.Insufficient;
            return DLWOkeyEntryMenuState.Ready;
        }
    }
}
