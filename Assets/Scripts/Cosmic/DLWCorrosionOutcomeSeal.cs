using UnityEngine;
using UnityEngine.UI;
namespace MahjongGame.Cosmic
{
    internal sealed class DLWCorrosionOutcomeSeal : MaskableGraphic
    {
        private bool victory;
        internal static DLWCorrosionOutcomeSeal Attach(Image host)
        {
            host.enabled=false;
            var go=new GameObject("OutcomeSeal",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWCorrosionOutcomeSeal));
            var rect=go.GetComponent<RectTransform>();rect.SetParent(host.transform,false);rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            var seal=go.GetComponent<DLWCorrosionOutcomeSeal>();seal.raycastTarget=false;return seal;
        }
        internal void SetVictory(bool value){victory=value;SetVerticesDirty();}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var rect=rectTransform.rect;Vector2 c=rect.center;float u=Mathf.Min(rect.width,rect.height)*.40f;
            Color bronze=new Color(.66f,.55f,.36f),steel=new Color(.12f,.20f,.18f),ink=new Color(.025f,.05f,.045f);
            Color energy=victory?new Color(.40f,.84f,.70f):new Color(.87f,.49f,.31f);
            Disk(vh,c,u*1.10f,ink);Ring(vh,c,u,u*.95f,bronze);Disk(vh,c,u*.94f,steel);
            Ring(vh,c,u*.88f,u*.87f,new Color(.37f,.47f,.38f));
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;Vector2 d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                Line(vh,c+d*u*.91f,c+d*u*.97f,u*.024f,energy);
            }
            Vector2[] shield={c+new Vector2(-.49f,.48f)*u,c+new Vector2(.49f,.48f)*u,c+new Vector2(.43f,-.12f)*u,c+new Vector2(0,-.61f)*u,c+new Vector2(-.43f,-.12f)*u};
            Polygon(vh,shield,bronze);
            for(int i=0;i<shield.Length;i++)shield[i]=Vector2.Lerp(c,shield[i],.88f);
            Polygon(vh,shield,ink);
            if(victory)
            {
                Vector2 a=c+new Vector2(-.27f,-.02f)*u,b=c+new Vector2(-.07f,-.22f)*u,d=c+new Vector2(.30f,.22f)*u;
                Line(vh,a,b,u*.11f,steel);Line(vh,b,d,u*.11f,steel);
                Line(vh,a,b,u*.055f,energy);Line(vh,b,d,u*.055f,energy);
            }
            else
            {
                Vector2 a=c+new Vector2(.10f,.42f)*u,b=c+new Vector2(-.12f,.11f)*u,d=c+new Vector2(.12f,-.07f)*u,e=c+new Vector2(-.04f,-.48f)*u;
                Line(vh,a,b,u*.06f,energy);Line(vh,b,d,u*.06f,energy);Line(vh,d,e,u*.06f,energy);
            }
        }
        private static void Disk(VertexHelper vh,Vector2 c,float r,Color color)
        {
            int n=vh.currentVertCount;vh.AddVert(c,color,Vector2.zero);
            for(int i=0;i<64;i++){float a=i*Mathf.PI/32;vh.AddVert(c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r,color,Vector2.zero);}
            for(int i=0;i<64;i++)vh.AddTriangle(n,n+i+1,n+(i+1)%64+1);
        }
        private static void Ring(VertexHelper vh,Vector2 c,float outer,float inner,Color color)
        {
            for(int i=0;i<64;i++)
            {
                float a=i*Mathf.PI/32,b=(i+1)*Mathf.PI/32;Vector2 x=new Vector2(Mathf.Cos(a),Mathf.Sin(a)),y=new Vector2(Mathf.Cos(b),Mathf.Sin(b));int n=vh.currentVertCount;
                vh.AddVert(c+x*outer,color,Vector2.zero);vh.AddVert(c+y*outer,color,Vector2.zero);vh.AddVert(c+y*inner,color,Vector2.zero);vh.AddVert(c+x*inner,color,Vector2.zero);
                vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
            }
        }
        private static void Polygon(VertexHelper vh,Vector2[] p,Color color)
        {
            int n=vh.currentVertCount;foreach(var v in p)vh.AddVert(v,color,Vector2.zero);
            for(int i=1;i<p.Length-1;i++)vh.AddTriangle(n,n+i,n+i+1);
        }
        private static void Line(VertexHelper vh,Vector2 a,Vector2 b,float width,Color color)
        {
            Vector2 d=b-a;if(d.sqrMagnitude<.001f)return;Vector2 q=new Vector2(-d.y,d.x).normalized*width*.5f;int n=vh.currentVertCount;
            vh.AddVert(a-q,color,Vector2.zero);vh.AddVert(a+q,color,Vector2.zero);vh.AddVert(b+q,color,Vector2.zero);vh.AddVert(b-q,color,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
    }
}
