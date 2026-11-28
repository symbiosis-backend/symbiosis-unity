using UnityEngine;
using UnityEngine.UI;
namespace MahjongGame.Cosmic
{
    // Live geometry shares the exact wall projection of the hand-authored frame.
    internal sealed class DLWHomeNeedGaugeGraphic : MaskableGraphic
    {
        private bool rest,known;
        private float value;
        internal void Configure(bool bedroom) { rest=bedroom;raycastTarget=false;SetVerticesDirty(); }
        internal void SetValue(float? next)
        {
            float clamped=Mathf.Clamp(next??0f,0f,100f);
            if(known==next.HasValue && Mathf.Approximately(value,clamped))return;
            known=next.HasValue;value=clamped;SetVerticesDirty();
        }
        private Vector2 Project(float x,float y)
        {
            float px,py,left,top,width,height;
            if(rest) { px=1053f+x*48f/160f;py=82f+y*228f/900f;left=5;top=8;width=1358;height=633; }
            else {
                float denominator=1f+.00096283784f*x;
                px=(.640608108f*x+96f)/denominator;
                py=(.331452703f*x+.474444444f*y+127f)/denominator;
                left=35;top=34;width=1359;height=633;
            }
            float nx=(px-left)/width;
            float textureWidth=rest?1520f:1600f,textureHeight=rest?745f:900f;
            float textureY=(py-top)*textureWidth/width+(textureHeight-height*textureWidth/width)*.5f;
            Rect r=rectTransform.rect;
            return new Vector2(r.xMin+nx*r.width,r.yMax-textureY/textureHeight*r.height);
        }
        private void Quad(VertexHelper mesh,float x,float y,float w,float h,Color tint)
        {
            int n=mesh.currentVertCount;
            mesh.AddVert(Project(x,y),tint,Vector2.zero);mesh.AddVert(Project(x+w,y),tint,Vector2.zero);
            mesh.AddVert(Project(x+w,y+h),tint,Vector2.zero);mesh.AddVert(Project(x,y+h),tint,Vector2.zero);
            mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n,n+2,n+3);
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();Color tint=!known?new Color32(215,218,184,255):value<30?new Color32(202,119,104,255):value<70?new Color32(208,178,102,255):new Color32(133,197,160,255);
            if(known)for(int i=0;i<20;i++) {
                float portion=Mathf.Clamp01((value-i*5f)/5f);
                if(portion>0)Quad(mesh,56,749-i*31+23*(1-portion),64,23*portion,tint);
            }
            string text=known?Mathf.RoundToInt(value).ToString():"-";
            float start=80-(text.Length*25-5)*.5f;
            for(int i=0;i<text.Length;i++)Digit(mesh,text[i],start+i*25,816,tint);
        }
        private void Digit(VertexHelper mesh,char digit,float x,float y,Color tint)
        {
            // a,b,c,d,e,f,g; shape/height duplicates the original number window.
            int mask=digit=='-'?64:new[]{63,6,91,79,102,109,125,7,127,111}[digit-'0'];
            if((mask&1)!=0)Quad(mesh,x+3,y,14,3,tint);
            if((mask&2)!=0)Quad(mesh,x+17,y+3,3,15,tint);
            if((mask&4)!=0)Quad(mesh,x+17,y+21,3,15,tint);
            if((mask&8)!=0)Quad(mesh,x+3,y+36,14,3,tint);
            if((mask&16)!=0)Quad(mesh,x,y+21,3,15,tint);
            if((mask&32)!=0)Quad(mesh,x,y+3,3,15,tint);
            if((mask&64)!=0)Quad(mesh,x+3,y+18,14,3,tint);
        }
    }
}
