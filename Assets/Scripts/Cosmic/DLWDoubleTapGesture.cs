namespace MahjongGame.Cosmic
{
    // Uses screen pixels: zoom must not change the double-tap tolerance.
    internal sealed class DLWDoubleTapGesture
    {
        private bool pressed, previous;
        private float downX, downY, downTime, lastX, lastY, lastTime;
        private int device, lastDevice;
        internal void Reset() { pressed = previous = false; }
        internal void Begin(float x, float y, float time, int source)
        { pressed = true; downX=x; downY=y; downTime=time; device=source; }
        internal void Move(float x, float y)
        { if (pressed && DistanceSquared(x,y,downX,downY)>18*18) Reset(); }
        internal bool End(float x, float y, float time, int source)
        {
            Move(x,y);
            if (!pressed || device!=source || time-downTime>.3f) { Reset(); return false; }
            pressed=false;
            bool twice=previous && source==lastDevice && time-lastTime<=.35f &&
                time>=lastTime && DistanceSquared(x,y,lastX,lastY)<=32*32;
            previous=!twice; lastX=x; lastY=y; lastTime=time; lastDevice=source;
            return twice;
        }
        private static float DistanceSquared(float x,float y,float a,float b) => (x-a)*(x-a)+(y-b)*(y-b);
    }
}
