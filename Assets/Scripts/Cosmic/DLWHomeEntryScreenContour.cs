using UnityEngine;
using UnityEngine.UI;
namespace MahjongGame.Cosmic
{
    internal sealed class DLWHomeEntryScreenContour : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();var r=rectTransform.rect;float half=2f;
            Vector2[] points={new Vector2(r.xMin,r.yMin),new Vector2(r.xMin,r.yMax),new Vector2(r.xMax,r.yMax),new Vector2(r.xMax,r.yMin)};
            for(int i=0;i<4;i++)
            {
                Vector2 a=points[i],b=points[(i+1)%4],d=(b-a).normalized,n=new Vector2(-d.y,d.x)*half;
                a-=d*half;b+=d*half;int v=mesh.currentVertCount;
                mesh.AddVert(a+n,color,Vector2.zero);mesh.AddVert(b+n,color,Vector2.zero);
                mesh.AddVert(b-n,color,Vector2.zero);mesh.AddVert(a-n,color,Vector2.zero);
                mesh.AddTriangle(v,v+1,v+2);mesh.AddTriangle(v,v+2,v+3);
            }
        }
    }
}
