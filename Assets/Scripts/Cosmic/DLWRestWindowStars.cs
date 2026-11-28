using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWRestWindowStars : MaskableGraphic
    {
        private struct Star {internal float x,y,speed,size,phase;}
        private Star[] stars;
        private float started;
        protected override void OnEnable()
        {
            base.OnEnable();raycastTarget=false;started=Time.unscaledTime;
            if(stars!=null)return;
            var random=new System.Random(3407);stars=new Star[55];
            for(int i=0;i<stars.Length;i++)stars[i]=new Star{x=(float)random.NextDouble(),y=(float)random.NextDouble(),
                speed=.025f+(float)random.NextDouble()*.07f,size=1.2f+(float)random.NextDouble()*2.2f,phase=(float)random.NextDouble()*6.28f};
        }
        private void Update(){SetVerticesDirty();}
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();if(stars==null)return;
            Rect r=rectTransform.rect;float time=Time.unscaledTime-started;
            for(int i=0;i<stars.Length;i++)
            {
                Star star=stars[i];float x=Mathf.Repeat(star.x-time*star.speed,1f),y=Mathf.Repeat(star.y+time*star.speed*.09f,1f);
                Vector2 point=new Vector2(r.xMin+x*r.width,r.yMin+y*r.height);
                float alpha=.45f+.35f*(.5f+.5f*Mathf.Sin(time*.7f+star.phase));
                Color tint=i%3==0?new Color(.68f,.83f,1f,alpha):new Color(1f,.91f,.70f,alpha);
                float size=star.size;
                Quad(mesh,point+new Vector2(-size,0),point+new Vector2(0,size),point+new Vector2(size,0),point+new Vector2(0,-size),tint,tint,tint,tint);
                if(i%17==0)Trail(mesh,point,new Vector2(r.width*.012f,-r.height*.002f),.6f,new Color(tint.r,tint.g,tint.b,.18f));
            }
            float phase=Mathf.Repeat(time+8f,19f);
            if(phase<3.8f)
            {
                float t=phase/3.8f;Vector2 head=new Vector2(Mathf.Lerp(r.xMax+r.width*.08f,r.xMin-r.width*.08f,t),r.yMin+r.height*(.72f-.3f*t));
                float alpha=Mathf.Sin(t*Mathf.PI)*.65f;
                Trail(mesh,head,new Vector2(r.width*.065f,r.height*.016f),1.1f,new Color(.74f,.88f,1f,alpha));
            }
        }
        private static void Trail(VertexHelper mesh,Vector2 head,Vector2 tail,float half,Color color)
        {
            Vector2 normal=new Vector2(-tail.y,tail.x).normalized*half;
            Color faded=new Color(color.r,color.g,color.b,0f);
            Quad(mesh,head-normal,head+normal,head+tail+normal,head+tail-normal,color,color,faded,faded);
        }
        private static void Quad(VertexHelper mesh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color ca,Color cb,Color cc,Color cd)
        {
            int start=mesh.currentVertCount;mesh.AddVert(a,ca,Vector2.zero);mesh.AddVert(b,cb,Vector2.zero);mesh.AddVert(c,cc,Vector2.zero);mesh.AddVert(d,cd,Vector2.zero);
            mesh.AddTriangle(start,start+1,start+2);mesh.AddTriangle(start,start+2,start+3);
        }
    }
}
