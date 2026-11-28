namespace MahjongGame.Cosmic
{
    internal static class DLWOkeyMenuGeometry
    {
        internal readonly struct Box
        {
            internal readonly float Left,Bottom,Right,Top;
            internal Box(float left,float bottom,float right,float top)
            {Left=left;Bottom=bottom;Right=right;Top=top;}
        }
        internal static readonly Box Venue=new Box(.055f,.915f,.39f,.96f);
        internal static readonly Box Edition=new Box(.055f,.875f,.39f,.909f);
        internal static readonly Box Wallet=new Box(.445f,.8975f,.665f,.9825f);
        internal static readonly Box Rules=new Box(.680f,.8975f,.785f,.9825f);
        internal static readonly Box Exit=new Box(.800f,.8975f,.945f,.9825f);
        internal static readonly Box HeaderLine=new Box(.055f,.851f,.945f,.853f);
        internal static readonly Box MainActionPanel=new Box(.055f,.145f,.465f,.815f);
        internal static readonly Box MainLogo=new Box(.49f,.625f,.97f,.835f);
        internal static readonly Box MainSubtitle=new Box(.08f,.70f,.44f,.78f);
        internal static readonly Box MainDescription=new Box(.08f,.54f,.44f,.68f);
        internal static readonly Box MainEquipment=new Box(.08f,.47f,.44f,.515f);
        internal static readonly Box MainCostHint=new Box(.08f,.385f,.44f,.44f);
        internal static readonly Box MainStart=new Box(.08f,.235f,.44f,.355f);
        internal static readonly Box MainModeHint=new Box(.08f,.175f,.44f,.22f);
        internal static readonly Box MainHero=new Box(.49f,.245f,.97f,.60f);
        internal static readonly Box MainHeroCaption=new Box(.51f,.18f,.95f,.23f);
        internal static readonly Box FooterLine=new Box(.055f,.10f,.945f,.102f);
        internal static readonly Box FooterBenefits=new Box(.07f,.05f,.93f,.09f);
        internal static readonly Box FooterTest=new Box(.07f,.015f,.93f,.042f);
        internal static readonly Box ModesTitle=new Box(.065f,.755f,.90f,.83f);
        internal static readonly Box ModesSubtitle=new Box(.065f,.675f,.94f,.74f);
        internal static readonly Box ModesSolo=new Box(.06f,.17f,.485f,.65f);
        internal static readonly Box ModesTable=new Box(.515f,.17f,.94f,.65f);
        internal static readonly Box CardTitle=new Box(.07f,.75f,.93f,.94f);
        internal static readonly Box CardDescription=new Box(.07f,.505f,.93f,.745f);
        internal static readonly Box CardIcon=new Box(.07f,.34f,.20f,.48f);
        internal static readonly Box CardEntry=new Box(.24f,.33f,.63f,.49f);
        internal static readonly Box CardPot=new Box(.65f,.33f,.94f,.49f);
        internal static readonly Box CardAction=new Box(.07f,.055f,.93f,.285f);
    }
}
