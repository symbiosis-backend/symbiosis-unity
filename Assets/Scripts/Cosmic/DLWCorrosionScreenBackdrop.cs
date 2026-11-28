using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Full-bleed atmosphere, never a second framed window. Decorative and non-interactive.
    internal sealed class DLWCorrosionScreenBackdrop : MaskableGraphic
    {
        internal static void Attach(RectTransform parent)
        {
            if(parent.Find("ScreenAtmosphere")!=null)return;
            var host=new GameObject("ScreenAtmosphere",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWCorrosionScreenBackdrop));
            var rect=host.GetComponent<RectTransform>();rect.SetParent(parent,false);
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            rect.SetAsFirstSibling();host.GetComponent<DLWCorrosionScreenBackdrop>().raycastTarget=false;
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;
            Quad(vh,r,new Color(.014f,.025f,.024f),new Color(.032f,.054f,.043f));
            Glow(vh,new Vector2(r.xMin+r.width*.29f,r.yMin+r.height*.48f),Mathf.Min(r.width*.36f,r.height*.60f),new Color(.27f,.51f,.41f,.13f));
            Glow(vh,new Vector2(r.xMin+r.width*.82f,r.yMin+r.height*.75f),r.height*.65f,new Color(.45f,.33f,.18f,.045f));
            Color rule=new Color(.51f,.59f,.43f,.14f);
            Line(vh,P(r,.025f,.06f),P(r,.22f,.06f),1,rule);
            Line(vh,P(r,.22f,.06f),P(r,.26f,.10f),1,rule);
            Line(vh,P(r,.74f,.94f),P(r,.78f,.965f),1,rule);
            Line(vh,P(r,.78f,.965f),P(r,.975f,.965f),1,rule);
            for(int i=0;i<8;i++)
            {
                float x=.03f+i*.022f;
                Line(vh,P(r,x,.025f),P(r,x+.012f,.04f),1,new Color(.47f,.60f,.50f,.10f));
            }
        }
        private static Vector2 P(Rect r,float x,float y)=>new Vector2(r.xMin+r.width*x,r.yMin+r.height*y);
        private static void Quad(VertexHelper vh,Rect r,Color bottom,Color top)
        {
            int n=vh.currentVertCount;
            vh.AddVert(new Vector2(r.xMin,r.yMin),bottom,Vector2.zero);vh.AddVert(new Vector2(r.xMin,r.yMax),top,Vector2.zero);
            vh.AddVert(new Vector2(r.xMax,r.yMax),top,Vector2.zero);vh.AddVert(new Vector2(r.xMax,r.yMin),bottom,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
        private static void Glow(VertexHelper vh,Vector2 center,float radius,Color color)
        {
            int n=vh.currentVertCount;vh.AddVert(center,color,Vector2.zero);var edge=new Color(color.r,color.g,color.b,0);
            for(int i=0;i<48;i++)
            {
                float a=i*Mathf.PI*2/48;vh.AddVert(center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,edge,Vector2.zero);
            }
            for(int i=0;i<48;i++)vh.AddTriangle(n,n+1+i,n+1+(i+1)%48);
        }
        private static void Line(VertexHelper vh,Vector2 a,Vector2 b,float width,Color color)
        {
            var d=b-a;if(d.sqrMagnitude<.01f)return;var q=new Vector2(-d.y,d.x).normalized*width*.5f;int n=vh.currentVertCount;
            vh.AddVert(a-q,color,Vector2.zero);vh.AddVert(a+q,color,Vector2.zero);vh.AddVert(b+q,color,Vector2.zero);vh.AddVert(b-q,color,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
    }
}
