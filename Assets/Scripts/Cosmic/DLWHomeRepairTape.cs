using UnityEngine;
using UnityEngine.UI;
namespace MahjongGame.Cosmic
{
    // UI-native hazard tape over room previews; never changes the underlying artwork or input.
    internal sealed class DLWHomeRepairTape : MaskableGraphic
    {
        private string room;
        internal static void Attach(RectTransform preview,string roomId)
        {
            if(preview.GetComponent<RectMask2D>()==null)preview.gameObject.AddComponent<RectMask2D>();
            if(preview.Find("Picture")?.GetComponent<Image>() is Image picture)
                picture.gameObject.AddComponent<DLWHomeRoomPreviewState>().Configure(picture,roomId);
            var tape=new GameObject("RepairWarningTape",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWHomeRepairTape)).GetComponent<DLWHomeRepairTape>();
            tape.transform.SetParent(preview,false);DLWMarketUi.SetAnchors(tape.rectTransform,Vector2.zero,Vector2.one);
            tape.room=roomId;tape.raycastTarget=false;tape.Update();
        }
        private void Update()
        {
            bool show=DLWMissingChildQuest.NewHomeGiftActive && !DLWMissingChildQuest.HomeRoomRestored(room);
            canvasRenderer.SetAlpha(show?1f:0f);
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();Rect r=rectTransform.rect;
            // Slightly different slopes keep the crossing from looking stamped onto the picture.
            DrawBand(new Vector2(r.xMin-r.width*.07f,r.yMin+r.height*.27f),
                new Vector2(r.xMax+r.width*.07f,r.yMin+r.height*.73f),.027f);
            DrawBand(new Vector2(r.xMin-r.width*.07f,r.yMin+r.height*.76f),
                new Vector2(r.xMax+r.width*.07f,r.yMin+r.height*.24f),.019f);
            void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color shade)
            {
                int i=mesh.currentVertCount;
                mesh.AddVert(a,shade,Vector2.zero);mesh.AddVert(b,shade,Vector2.zero);
                mesh.AddVert(c,shade,Vector2.zero);mesh.AddVert(d,shade,Vector2.zero);
                mesh.AddTriangle(i,i+1,i+2);mesh.AddTriangle(i,i+2,i+3);
            }
            void DrawBand(Vector2 a,Vector2 b,float sag)
            {
                Vector2 axis=(b-a).normalized,normal=new Vector2(-axis.y,axis.x);
                float length=(b-a).magnitude,half=r.height*.026f;
                Vector2 Map(float distance,float across,Vector2 offset)
                {
                    float t=distance/length;
                    float droop=Mathf.Sin(Mathf.Clamp01(t)*Mathf.PI)*r.height*sag;
                    return a+axis*distance+Vector2.down*droop+normal*across+offset;
                }
                void Ribbon(float low,float high,Color shade,Vector2 offset)
                {
                    const int segments=64;
                    for(int i=0;i<segments;i++)
                    {
                        float x=length*i/segments,y=length*(i+1)/segments;
                        Quad(Map(x,low,offset),Map(y,low,offset),Map(y,high,offset),Map(x,high,offset),shade);
                    }
                }
                // A narrow translucent shadow, ochre edge and inset printed face.
                Ribbon(-half*1.28f,half*1.28f,new Color(0,0,0,.12f),new Vector2(0,-half*.38f));
                Ribbon(-half,half,new Color(.43f,.31f,.08f,1f),Vector2.zero);
                float face=half*.87f;
                Ribbon(-face,face,new Color(.94f,.72f,.22f,1f),Vector2.zero);
                float stripe=half*1.35f;
                for(float x=-stripe*3;x<length+stripe;x+=stripe*3.1f)
                {
                    // Slanted ink stays inside the yellow tape's finished edges.
                    Quad(Map(x,-face,Vector2.zero),Map(x+stripe,-face,Vector2.zero),
                        Map(x+stripe+half*1.1f,face,Vector2.zero),Map(x+half*1.1f,face,Vector2.zero),
                        new Color(.10f,.12f,.105f,.98f));
                }
                Ribbon(half*.67f,half*.82f,new Color(1f,.92f,.64f,.40f),Vector2.zero);
                Ribbon(-half*.86f,-half*.70f,new Color(.35f,.24f,.06f,.30f),Vector2.zero);
                // Small crease highlights suggest flexible tape rather than a rigid cross.
                foreach(float fraction in new[]{.19f,.57f,.83f})
                {
                    float x=length*fraction;
                    Quad(Map(x,-face,Vector2.zero),Map(x+half*.12f,-face,Vector2.zero),
                        Map(x+half*.55f,face,Vector2.zero),Map(x+half*.40f,face,Vector2.zero),
                        new Color(1f,.96f,.80f,.18f));
                }
            }
        }
    }
}
