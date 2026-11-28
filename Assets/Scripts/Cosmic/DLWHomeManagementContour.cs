using UnityEngine;
using UnityEngine.UI;
namespace MahjongGame.Cosmic
{
    // Code-native outline traced in the source artwork's 1600x900 coordinates.
    // No fill, rectangular highlight or input interception.
    internal sealed class DLWHomeManagementContour : MaskableGraphic
    {
        private Vector2[] points;
        private bool closed = true;
        internal void CopyFrom(DLWHomeManagementContour source)
        {points=source.points==null?null:(Vector2[])source.points.Clone();closed=source.closed;SetVerticesDirty();}
        internal void Configure(bool shelf,bool console=false,bool electric=false)
        {
            closed = !shelf || console || electric;
            // The rear support is occluded by the foreground table. Do not outline
            // its internal edge: the rack is selected by its outer silhouette only.
            points=electric?new[]{
                new Vector2(305,250),new Vector2(456,250),new Vector2(456,385),
                new Vector2(448,394),new Vector2(307,394),new Vector2(307,267),new Vector2(305,267)
            }:console?new[]{
                new Vector2(532,296),new Vector2(758,296),new Vector2(758,409),new Vector2(773,409),new Vector2(782,480),
                new Vector2(782,488),new Vector2(774,488),new Vector2(774,594),new Vector2(795,594),new Vector2(795,670),
                new Vector2(475,670),new Vector2(475,639),new Vector2(502,607),new Vector2(502,488),new Vector2(488,488),
                new Vector2(488,479),new Vector2(504,429),new Vector2(504,414),new Vector2(532,414)
            }:shelf?new[]{
                // Trace only the visible rack silhouette; stop where the table occludes it.
                new Vector2(1219,461),new Vector2(1219,414),new Vector2(1217,411),
                new Vector2(1217,400),new Vector2(1220,400),new Vector2(1220,322),
                new Vector2(1217,320),new Vector2(1217,308),new Vector2(1220,308),
                new Vector2(1220,277),new Vector2(1238,277),new Vector2(1238,308),
                new Vector2(1263,308),new Vector2(1263,285),new Vector2(1283,285),new Vector2(1283,308),
                new Vector2(1392,308),new Vector2(1392,278),new Vector2(1408,278),new Vector2(1408,310),
                new Vector2(1450,316),new Vector2(1450,285),new Vector2(1470,285),
                new Vector2(1470,660),new Vector2(1475,664),new Vector2(1475,670),
                new Vector2(1452,670),new Vector2(1446,665),new Vector2(1446,659),new Vector2(1450,659),
                new Vector2(1450,634),new Vector2(1283,634),new Vector2(1283,660),
                new Vector2(1288,664),new Vector2(1288,670),new Vector2(1265,670),
                new Vector2(1259,665),new Vector2(1259,659),new Vector2(1263,659),new Vector2(1263,309)
            }:new[]{
                new Vector2(883,455),new Vector2(919,455),new Vector2(919,447),new Vector2(932,447),new Vector2(932,438),
                new Vector2(979,438),new Vector2(990,447),new Vector2(1031,447),new Vector2(1042,462),new Vector2(1084,462),
                new Vector2(1084,414),new Vector2(1167,414),new Vector2(1183,423),new Vector2(1183,455),new Vector2(1201,455),
                new Vector2(1257,490),new Vector2(1257,514),new Vector2(1236,514),new Vector2(1236,673),new Vector2(1240,673),
                new Vector2(1240,687),new Vector2(1208,687),new Vector2(1208,514),new Vector2(934,514),new Vector2(934,674),
                new Vector2(939,674),new Vector2(939,685),new Vector2(906,685),new Vector2(906,666),new Vector2(899,651),
                new Vector2(899,515),new Vector2(893,515)
            };
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();if(points==null)return;
            Rect rect=rectTransform.rect;float half=2.2f*Mathf.Min(rect.width/1600f,rect.height/900f);
            Vector2 Map(Vector2 p)=>new Vector2(rect.xMin+p.x*rect.width/1600f,rect.yMax-p.y*rect.height/900f);
            DrawPath(points,closed);
            void DrawPath(Vector2[] path,bool close)
            {
            for(int i=0;i<(close?path.Length:path.Length-1);i++)
            {
                Vector2 a=Map(path[i]),b=Map(path[(i+1)%path.Length]);
                Vector2 d=(b-a).normalized,n=new Vector2(-d.y,d.x)*half;
                // Square joins overlap adjacent segments instead of leaving gaps at corners.
                if(close || i>0)a-=d*half;
                if(close || i<path.Length-2)b+=d*half;
                int v=mesh.currentVertCount;
                mesh.AddVert(a+n,color,Vector2.zero);mesh.AddVert(b+n,color,Vector2.zero);
                mesh.AddVert(b-n,color,Vector2.zero);mesh.AddVert(a-n,color,Vector2.zero);
                mesh.AddTriangle(v,v+1,v+2);mesh.AddTriangle(v,v+2,v+3);
            }
            }
        }
    }
}
