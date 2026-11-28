using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Subtle vertical metal shading reuses the rounded UI mesh.
    internal sealed class DLWSleepMetalSurface : BaseMeshEffect
    {
        public override void ModifyMesh(VertexHelper mesh)
        {
            if(!IsActive())return;
            Rect r=((RectTransform)transform).rect;
            UIVertex vertex=new UIVertex();
            for(int i=0;i<mesh.currentVertCount;i++)
            {
                mesh.PopulateUIVertex(ref vertex,i);
                float y=Mathf.InverseLerp(r.yMin,r.yMax,vertex.position.y);
                float shade=Mathf.Lerp(.60f,1.65f,y)+.40f*Mathf.Exp(-Mathf.Pow((y-.92f)/.06f,2f));
                Color tint=vertex.color;
                vertex.color=new Color(tint.r*shade,tint.g*shade,tint.b*shade,tint.a);
                mesh.SetUIVertex(vertex,i);
            }
        }
    }
}
