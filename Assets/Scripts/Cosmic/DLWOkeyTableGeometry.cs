using System;

namespace MahjongGame.Cosmic
{
    // Native artwork coordinates are also the input/hit-test coordinates.
    internal static class DLWOkeyTableGeometry
    {
        internal const float NativeWidth=1536f, NativeHeight=360f;
        internal const float InnerLeft=48f, InnerRight=1488f;
        internal const float TopShelf=163f, BottomShelf=336f, FootClearance=6f;
        internal const float TileAspect=118f/167f;
        internal const float Pitch=(InnerRight-InnerLeft)/DLWOkeyRack.Columns;
        internal const float TileHeight=Pitch/TileAspect;
        internal const float Aspect=NativeWidth/NativeHeight;

        internal readonly struct Box
        {
            internal readonly float X,Y,Width,Height;
            internal Box(float x,float y,float width,float height)
            {X=x;Y=y;Width=width;Height=height;}
        }

        internal static Box Frame(float width,float height)
        {
            width=Math.Max(1f,width);height=Math.Max(1f,height);
            float rackWidth=Math.Min(width*.84f,height*.36f*Aspect);
            return new Box((1f-rackWidth/width)*.5f,.02f,rackWidth/width,rackWidth/Aspect/height);
        }

        internal static Box Cell(int slot)
        {
            if(slot<0 || slot>=DLWOkeyRack.SlotCount)throw new ArgumentOutOfRangeException(nameof(slot));
            int column=slot%DLWOkeyRack.Columns,row=slot/DLWOkeyRack.Columns;
            float shelf=row==0?TopShelf:BottomShelf;
            return new Box((InnerLeft+column*Pitch)/NativeWidth,
                (NativeHeight-shelf+FootClearance)/NativeHeight,Pitch/NativeWidth,TileHeight/NativeHeight);
        }

        internal static int Hit(float x,float y)
        {
            if(float.IsNaN(x) || float.IsInfinity(x) || float.IsNaN(y) || float.IsInfinity(y))return -1;
            float nativeX=x*NativeWidth,nativeY=y*NativeHeight;
            // Only the physical tile lanes accept drops. The brass end caps, top/bottom
            // frame and centre shelf are artwork, not hidden oversized rack slots.
            if(nativeX<InnerLeft || nativeX>InnerRight)return -1;
            float topLaneBottom=NativeHeight-TopShelf+FootClearance;
            float bottomLaneBottom=NativeHeight-BottomShelf+FootClearance;
            int row;
            if(nativeY>=topLaneBottom && nativeY<=topLaneBottom+TileHeight)row=0;
            else if(nativeY>=bottomLaneBottom && nativeY<=bottomLaneBottom+TileHeight)row=1;
            else return -1;
            int column=Math.Max(0,Math.Min(DLWOkeyRack.Columns-1,(int)Math.Floor((nativeX-InnerLeft)/Pitch)));
            return row*DLWOkeyRack.Columns+column;
        }
    }
}
