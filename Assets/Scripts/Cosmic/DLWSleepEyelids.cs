using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Curved eyelids leave a narrowing eye-shaped opening, with a soft inner edge.
    internal sealed class DLWSleepEyelids : MaskableGraphic
    {
        private float closure;
        internal void SetClosure(float value)
        {
            value=Mathf.Clamp01(value);
            if(Mathf.Abs(value-closure)<.0001f)return;
            closure=value;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if(closure<=.001f)return;
            Rect r=rectTransform.rect;
            if(closure>=.999f)
            {
                Quad(mesh,new Vector2(r.xMin,r.yMin),new Vector2(r.xMax,r.yMin),new Vector2(r.xMax,r.yMax),new Vector2(r.xMin,r.yMax),1f,1f,1f,1f);
                return;
            }
            float open=1f-closure;
            float radius=r.width*.5f*(1f+.7f*open);
            float height=r.height*.5f*open*(1f+2f*open);
            const int segments=96;
            const float feather=2f;
            for(int i=0;i<segments;i++)
            {
                float x0=Mathf.Lerp(r.xMin,r.xMax,i/(float)segments);
                float x1=Mathf.Lerp(r.xMin,r.xMax,(i+1)/(float)segments);
                float a=(x0-r.center.x)/radius,b=(x1-r.center.x)/radius;
                float h0=height*Mathf.Sqrt(Mathf.Max(0f,1f-a*a));
                float h1=height*Mathf.Sqrt(Mathf.Max(0f,1f-b*b));
                float top0=Mathf.Min(r.yMax,r.center.y+h0),top1=Mathf.Min(r.yMax,r.center.y+h1);
                float bot0=Mathf.Max(r.yMin,r.center.y-h0),bot1=Mathf.Max(r.yMin,r.center.y-h1);
                float outer0=Mathf.Min(r.yMax,top0+feather),outer1=Mathf.Min(r.yMax,top1+feather);
                Quad(mesh,new Vector2(x0,outer0),new Vector2(x1,outer1),new Vector2(x1,r.yMax),new Vector2(x0,r.yMax),1,1,1,1);
                Quad(mesh,new Vector2(x0,top0),new Vector2(x1,top1),new Vector2(x1,outer1),new Vector2(x0,outer0),0,0,1,1);
                outer0=Mathf.Max(r.yMin,bot0-feather);outer1=Mathf.Max(r.yMin,bot1-feather);
                Quad(mesh,new Vector2(x0,r.yMin),new Vector2(x1,r.yMin),new Vector2(x1,outer1),new Vector2(x0,outer0),1,1,1,1);
                Quad(mesh,new Vector2(x0,outer0),new Vector2(x1,outer1),new Vector2(x1,bot1),new Vector2(x0,bot0),1,1,0,0);
            }
        }
        private static void Quad(VertexHelper mesh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,float aa,float ab,float ac,float ad)
        {
            int start=mesh.currentVertCount;
            mesh.AddVert(a,new Color(0,0,0,aa),Vector2.zero);
            mesh.AddVert(b,new Color(0,0,0,ab),Vector2.zero);
            mesh.AddVert(c,new Color(0,0,0,ac),Vector2.zero);
            mesh.AddVert(d,new Color(0,0,0,ad),Vector2.zero);
            mesh.AddTriangle(start,start+1,start+2);mesh.AddTriangle(start,start+2,start+3);
        }
    }
}
