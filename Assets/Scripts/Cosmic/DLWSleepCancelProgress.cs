using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWSleepCancelProgress : MaskableGraphic
    {
        private float progress;
        internal void SetProgress(float value)
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Abs(progress-value) < .0001f) return;
            progress = value;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            float radius = Mathf.Min(rect.width,rect.height)*.5f - 2f;
            const float thickness = 8f;
            // Quiet full track behind the growing amber arc.
            Ring(mesh,rect.center,radius,thickness,1f,new Color(.48f,.34f,.20f,.5f));
            Ring(mesh,rect.center,radius,thickness,progress,new Color(1f,.76f,.30f,1f));
        }
        private static void Ring(VertexHelper mesh,Vector2 center,float radius,float width,float fill,Color tint)
        {
            int segments = Mathf.CeilToInt(96*fill);
            for (int i=0;i<segments;i++)
            {
                float a=(90f-360f*Mathf.Min(fill,i/96f))*Mathf.Deg2Rad;
                float b=(90f-360f*Mathf.Min(fill,(i+1)/96f))*Mathf.Deg2Rad;
                Vector2 u=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                Vector2 v=new Vector2(Mathf.Cos(b),Mathf.Sin(b));
                int start=mesh.currentVertCount;
                mesh.AddVert(center+u*radius,tint,Vector2.zero);
                mesh.AddVert(center+v*radius,tint,Vector2.zero);
                mesh.AddVert(center+v*(radius-width),tint,Vector2.zero);
                mesh.AddVert(center+u*(radius-width),tint,Vector2.zero);
                mesh.AddTriangle(start,start+1,start+2);
                mesh.AddTriangle(start,start+2,start+3);
            }
        }
    }
}
