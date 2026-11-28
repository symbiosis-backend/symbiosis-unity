using UnityEngine;
using UnityEngine.UI;
namespace MahjongGame.Cosmic
{
    internal sealed class DLWHomeHygieneContour : MaskableGraphic
    {
        internal int Kind {get;private set;}
        private Vector2[] points;
        internal void Configure(int kind)
        {
            Kind=kind;
            points=kind==0?new[]{ // Mirror frame; the bottles belong to the shelf below it.
                new Vector2(729,269),new Vector2(851,269),new Vector2(851,409),new Vector2(729,409)
            }:kind==1?new[]{ // Shower enclosure, tray and outer frame.
                new Vector2(1017,200),new Vector2(1255,200),new Vector2(1255,710),
                new Vector2(1265,710),new Vector2(1265,733),new Vector2(1017,733)
            }:new[]{ // Washstand, faucet and feet.
                new Vector2(700,498),new Vector2(711,480),new Vector2(772,480),new Vector2(772,446),
                new Vector2(777,433),new Vector2(786,426),new Vector2(801,426),new Vector2(810,434),
                new Vector2(817,447),new Vector2(817,454),new Vector2(809,454),new Vector2(807,443),
                new Vector2(801,436),new Vector2(787,436),new Vector2(780,444),new Vector2(780,480),
                new Vector2(868,480),new Vector2(878,498),new Vector2(878,510),new Vector2(868,510),
                new Vector2(868,661),new Vector2(859,661),new Vector2(859,683),new Vector2(844,683),
                new Vector2(844,661),new Vector2(739,661),new Vector2(739,683),new Vector2(724,683),
                new Vector2(724,661),new Vector2(710,661),new Vector2(710,510),new Vector2(700,510)
            };
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();if(points==null)return;
            Rect r=rectTransform.rect;float half=2.2f*Mathf.Min(r.width/1600f,r.height/900f);
            Vector2 Map(Vector2 p)=>new Vector2(r.xMin+p.x*r.width/1600f,r.yMax-p.y*r.height/900f);
            for(int i=0;i<points.Length;i++)
            {
                Vector2 a=Map(points[i]),b=Map(points[(i+1)%points.Length]),d=(b-a).normalized;
                Vector2 n=new Vector2(-d.y,d.x)*half;a-=d*half;b+=d*half;
                int v=mesh.currentVertCount;
                mesh.AddVert(a+n,color,Vector2.zero);mesh.AddVert(b+n,color,Vector2.zero);
                mesh.AddVert(b-n,color,Vector2.zero);mesh.AddVert(a-n,color,Vector2.zero);
                mesh.AddTriangle(v,v+1,v+2);mesh.AddTriangle(v,v+2,v+3);
            }
        }
    }
}
