using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Cosmetic UI-space arcs. Gameplay hop timing/targets belong to the combat controller.
    internal sealed class DLWArcadeTeslaArcs : MaskableGraphic
    {
        private struct Arc { internal bool Active,Critical; internal Vector2 From,To; internal float Age; internal int Seed; }
        private readonly Arc[] arcs=new Arc[16];
        private int next;
        private const float Lifetime=.18f;

        internal static DLWArcadeTeslaArcs Attach(RectTransform field)
        {
            var clip=new GameObject("TeslaArcClip",typeof(RectTransform),typeof(RectMask2D)).GetComponent<RectTransform>();
            clip.SetParent(field,false);clip.anchorMin=Vector2.zero;clip.anchorMax=Vector2.one;clip.offsetMin=clip.offsetMax=Vector2.zero;
            var host=new GameObject("TeslaArcs",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWArcadeTeslaArcs));
            var rect=host.GetComponent<RectTransform>();rect.SetParent(clip,false);
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            var graphic=host.GetComponent<DLWArcadeTeslaArcs>();graphic.raycastTarget=false;return graphic;
        }
        internal void Show(Vector2 from,Vector2 to,bool critical)
        {
            arcs[next]=new Arc{Active=true,Critical=critical,From=from,To=to,Seed=next*29+17};
            next=(next+1)%arcs.Length;SetVerticesDirty();
        }
        internal void Clear(){for(int i=0;i<arcs.Length;i++)arcs[i].Active=false;SetVerticesDirty();}
        protected override void OnDisable(){Clear();base.OnDisable();}
        private void Update()
        {
            bool dirty=false;float dt=Mathf.Min(.05f,Time.unscaledDeltaTime);
            for(int i=0;i<arcs.Length;i++)if(arcs[i].Active)
            {arcs[i].Age+=dt;if(arcs[i].Age>=Lifetime)arcs[i].Active=false;dirty=true;}
            if(dirty)SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var rect=rectTransform.rect;
            foreach(var arc in arcs)
            {
                if(!arc.Active)continue;
                Vector2 from=new Vector2(rect.xMin+arc.From.x*rect.width,rect.yMin+arc.From.y*rect.height);
                Vector2 to=new Vector2(rect.xMin+arc.To.x*rect.width,rect.yMin+arc.To.y*rect.height);
                Vector2 delta=to-from,normal=new Vector2(-delta.y,delta.x).normalized;
                float progress=Mathf.Clamp01(arc.Age/.045f),fade=Mathf.Pow(1f-arc.Age/Lifetime,2f);
                Vector2 previous=from;
                const int pieces=6;
                for(int segment=1;segment<=pieces;segment++)
                {
                    float u=segment/(float)pieces,drawTo=Mathf.Min(u,progress);
                    if(drawTo<=(segment-1)/(float)pieces)break;
                    float jitter=segment==pieces ? 0f : Mathf.Sin(segment*9.7f+arc.Seed)*Mathf.Min(11f,delta.magnitude*.08f);
                    Vector2 point=Vector2.Lerp(from,to,drawTo)+normal*jitter*Mathf.Sin(drawTo*Mathf.PI);
                    Color glow=arc.Critical ? new Color(.7f,.55f,1f,fade*.25f) : new Color(.12f,.43f,1f,fade*.3f);
                    Line(vh,previous,point,7f,glow);
                    Line(vh,previous,point,2.6f,new Color(.25f,.8f,1f,fade));
                    Line(vh,previous,point,.9f,new Color(.9f,1f,1f,fade));
                    previous=point;if(u>=progress)break;
                }
            }
        }
        private static void Line(VertexHelper vh,Vector2 from,Vector2 to,float width,Color tint)
        {
            Vector2 d=to-from;if(d.sqrMagnitude<.001f)return;
            Vector2 n=new Vector2(-d.y,d.x).normalized*(width*.5f);int start=vh.currentVertCount;
            vh.AddVert(from-n,tint,Vector2.zero);vh.AddVert(from+n,tint,Vector2.zero);
            vh.AddVert(to+n,tint,Vector2.zero);vh.AddVert(to-n,tint,Vector2.zero);
            vh.AddTriangle(start,start+1,start+2);vh.AddTriangle(start,start+2,start+3);
        }
    }
}
