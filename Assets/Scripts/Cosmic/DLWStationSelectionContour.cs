using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWStationSelectionContour : MaskableGraphic
    {
        private readonly List<Vector2> segments = new List<Vector2>(512);
        private RectTransform worldRoot, target;
        private DLWStationSilhouetteCollision shape;

        internal static DLWStationSelectionContour Create(RectTransform world)
        {
            var go=new GameObject("SelectedStationSilhouette",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWStationSelectionContour));
            var rect=(RectTransform)go.transform;rect.SetParent(world,false);
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=Vector2.zero;rect.sizeDelta=world.rect.size;
            var value=go.GetComponent<DLWStationSelectionContour>();value.worldRoot=world;value.raycastTarget=false;
            value.color=new Color(1f,.82f,.16f,.96f);return value;
        }
        internal void SetTarget(RectTransform value,DLWStationSilhouetteCollision geometry)
        {target=value;shape=geometry;gameObject.SetActive(value!=null);SetVerticesDirty();}
        internal void SetVisible(bool visible){if(gameObject.activeSelf!=visible&&target!=null)gameObject.SetActive(visible);}
        private void LateUpdate()
        {
            if(target==null){if(gameObject.activeSelf)gameObject.SetActive(false);return;}
            if(transform.GetSiblingIndex()<=target.GetSiblingIndex())transform.SetSiblingIndex(Mathf.Min(worldRoot.childCount-1,target.GetSiblingIndex()+1));
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(target==null)return;segments.Clear();
            bool silhouette=shape!=null&&shape.AppendBoundarySegments(segments);
            if(!silhouette)
            {
                Vector3[] corners=new Vector3[4];target.GetWorldCorners(corners);
                for(int i=0;i<4;i++){Vector3 a=worldRoot.InverseTransformPoint(corners[i]);Vector3 b=worldRoot.InverseTransformPoint(corners[(i+1)%4]);segments.Add(a);segments.Add(b);}
            }
            float scale=Mathf.Max(.05f,worldRoot.lossyScale.x);float width=5f/scale;
            for(int i=0;i+1<segments.Count;i+=2)AddLine(vh,segments[i],segments[i+1],width,color);
        }
        private static void AddLine(VertexHelper vh,Vector2 a,Vector2 b,float width,Color tint)
        {
            Vector2 delta=b-a;if(delta.sqrMagnitude<.001f)return;Vector2 n=new Vector2(-delta.y,delta.x).normalized*width*.5f;int start=vh.currentVertCount;
            vh.AddVert(a+n,tint,Vector2.zero);vh.AddVert(a-n,tint,Vector2.zero);vh.AddVert(b+n,tint,Vector2.zero);vh.AddVert(b-n,tint,Vector2.zero);
            vh.AddTriangle(start,start+2,start+1);vh.AddTriangle(start+1,start+2,start+3);
        }
    }
}
