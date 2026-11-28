using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWReadingBookGraphic : MaskableGraphic,IBeginDragHandler,IDragHandler,IEndDragHandler
    {
        internal float Opening;
        internal bool InputEnabled;
        internal bool HasDragged { get; private set; }
        private float turn,target;
        private int spread;
        internal int PageCount=int.MaxValue;
        internal int PageIndex=>spread;
        internal bool IsTurning=>dragging || Mathf.Abs(turn)>.00001f || Mathf.Abs(target)>.00001f;
        internal event System.Action TurnStarted;
        internal event System.Action<int> PageChanged;
        private bool turnNotified;
        private Vector2 dragStart;
        private bool dragging,sounded;
        private AudioSource pageSound;
        private Sprite pageAtlas;
        public override Texture mainTexture => pageAtlas!=null?pageAtlas.texture:Texture2D.whiteTexture;
        protected override void OnEnable()
        {
            base.OnEnable();raycastTarget=true;
            pageAtlas=global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_reading_tome_pages_v1");SetMaterialDirty();
            if(pageSound==null)
            {
                pageSound=gameObject.AddComponent<AudioSource>();pageSound.playOnAwake=false;
                pageSound.loop=false;pageSound.spatialBlend=0f;pageSound.volume=.55f;
                pageSound.clip=global::DownloadedResources.Load<AudioClip>("DynastyLegacy/Audio/dlw_book_page_turn_v1");
                if(pageSound.clip!=null && pageSound.clip.loadState==AudioDataLoadState.Unloaded)pageSound.clip.LoadAudioData();
            }
        }
        protected override void OnDisable(){if(pageSound!=null)pageSound.Stop();base.OnDisable();}
        private void Update()
        {
            if(pageSound!=null)pageSound.mute=AppSettings.I!=null && !AppSettings.I.SoundEnabled;
            if(dragging)return;
            float previousTurn=turn;
            turn=Mathf.MoveTowards(turn,target,Time.unscaledDeltaTime*2f);
            if(Mathf.Abs(turn)>=.999f)
            {
                spread=Mathf.Clamp(spread+(turn>0?1:-1),0,PageCount-1);turn=target=0f;
                turnNotified=false;PageChanged?.Invoke(spread);
            }
            else if(turnNotified && Mathf.Abs(turn)<.00001f && Mathf.Abs(target)<.00001f)
            {turnNotified=false;PageChanged?.Invoke(spread);}
            if(!Mathf.Approximately(previousTurn,turn))SetVerticesDirty();
        }
        public void OnBeginDrag(PointerEventData e){if(!InputEnabled || IsTurning)return;dragStart=e.position;dragging=true;sounded=false;turnNotified=false;}
        public void OnDrag(PointerEventData e)
        {
            if(!dragging || !InputEnabled)return;
            float width=rectTransform.rect.width*rectTransform.lossyScale.x;
            turn=Mathf.Clamp((dragStart.x-e.position.x)/Mathf.Max(60f,width*.5f),spread>0?-1f:0f,spread<PageCount-1?1f:0f);
            if(Mathf.Abs(turn)>.025f)NotifyTurn();
            SetVerticesDirty();
        }
        public void OnEndDrag(PointerEventData e)
        {
            if(!dragging)return;dragging=false;
            target=Mathf.Abs(turn)>.22f?Mathf.Sign(turn):0f;
        }
        private void NotifyTurn()
        {
            HasDragged=true;
            if(!turnNotified){turnNotified=true;TurnStarted?.Invoke();}
            if(!sounded)
            {
                sounded=true;
                if(pageSound!=null && pageSound.clip!=null && (AppSettings.I==null || AppSettings.I.SoundEnabled))pageSound.PlayOneShot(pageSound.clip);
            }
        }
        internal bool RequestTurn(int direction)
        {
            if(!InputEnabled || IsTurning || direction==0 || spread+direction<0 || spread+direction>=PageCount)return false;
            sounded=false;target=direction>0?1f:-1f;NotifyTurn();return true;
        }
        internal void Refresh(){SetVerticesDirty();}
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();if(pageAtlas==null || Opening<=0f)return;
            // Static and moving faces sample the same atlas and use identical resting geometry.
            DrawPage(mesh,-1,false);
            DrawPage(mesh,1,false);
            if(Mathf.Abs(turn)>.00001f)DrawPage(mesh,turn>0f?1:-1,true);
        }
        private static float Bezier(float a,float b,float c,float t)
        {float q=1f-t;return q*q*a+2f*q*t*b+t*t*c;}
        private static Vector2 PagePoint(int side,float u,float v)
        {
            float topX=side>0?Bezier(908f,1319f,1686f,u):Bezier(892f,487f,114f,u);
            float bottomX=side>0?Bezier(908f,1321f,1706f,u):Bezier(892f,481f,94f,u);
            float top=Bezier(182f,side>0?73f:76f,150f,u);
            float bottom=Bezier(886f,806f,846f,u);
            return new Vector2(Mathf.LerpUnclamped(topX,bottomX,v),Mathf.LerpUnclamped(top,bottom,v));
        }
        private Vector2 MovingPoint(int side,float u,float v)
        {
            float phase=Mathf.Abs(turn),angle=phase*Mathf.PI;
            float theta=Mathf.PI*.5f-.72f*Mathf.Sin(angle),apex=-.45f-3f*(1f-Mathf.Sin(angle));
            float py=1f-v,radius=Mathf.Sqrt(u*u+(py-apex)*(py-apex));
            float alpha=Mathf.Asin(Mathf.Clamp(u/radius,-1f,1f)),beta=alpha/Mathf.Sin(theta),r=radius*Mathf.Sin(theta);
            float tx=r*Mathf.Sin(beta),ty=radius+apex-r*(1f-Mathf.Cos(beta))*Mathf.Sin(theta);
            float tz=r*(1f-Mathf.Cos(beta))*Mathf.Cos(theta);
            float across=tx*Mathf.Cos(angle)-tz*Mathf.Sin(angle),raised=tx*Mathf.Sin(angle)+tz*Mathf.Cos(angle);
            Vector2 start=PagePoint(side,u,v),end=PagePoint(-side,u,v);
            float ratio=u>.0001f?across/u:Mathf.Cos(angle),blend=(1f-Mathf.Cos(angle))*.5f;
            float depth=u>.0001f?Mathf.Abs(start.x-900f)*raised/u:0f;
            float perspective=6000f/(6000f-depth);
            float x=900f+(start.x-900f)*ratio+(end.x-(1800f-start.x))*blend;
            float projectedV=1f-ty;
            float y=Mathf.Lerp(PagePoint(side,u,projectedV).y,PagePoint(-side,u,projectedV).y,blend);
            return new Vector2(900f+(x-900f)*perspective,534f+(y-534f)*perspective-depth*.06f);
        }
        private void DrawPage(VertexHelper mesh,int side,bool moving)
        {
            const int columns=28,rows=18;
            float phase=moving?Mathf.Abs(turn):0f;
            Color tint=new Color(1f,1f,1f,Opening);
            if(moving)tint=new Color(1f-.08f*Mathf.Sin(phase*Mathf.PI),1f-.08f*Mathf.Sin(phase*Mathf.PI),1f-.08f*Mathf.Sin(phase*Mathf.PI),Opening);
            Rect rect=rectTransform.rect;
            for(int column=0;column<columns;column++)for(int row=0;row<rows;row++)
            {
                float u0=column/(float)columns,u1=(column+1)/(float)columns,v0=row/(float)rows,v1=(row+1)/(float)rows;
                Vector2 a=moving?MovingPoint(side,u0,v0):PagePoint(side,u0,v0);
                Vector2 b=moving?MovingPoint(side,u1,v0):PagePoint(side,u1,v0);
                Vector2 c=moving?MovingPoint(side,u1,v1):PagePoint(side,u1,v1);
                Vector2 d=moving?MovingPoint(side,u0,v1):PagePoint(side,u0,v1);
                float area=(b.x-a.x)*(d.y-a.y)-(b.y-a.y)*(d.x-a.x);
                int sourceSide=moving && area*side<0f?-side:side;
                int index=mesh.currentVertCount;
                AddVertex(mesh,rect,a,PagePoint(sourceSide,u0,v0),tint);
                AddVertex(mesh,rect,b,PagePoint(sourceSide,u1,v0),tint);
                AddVertex(mesh,rect,c,PagePoint(sourceSide,u1,v1),tint);
                AddVertex(mesh,rect,d,PagePoint(sourceSide,u0,v1),tint);
                mesh.AddTriangle(index,index+1,index+2);mesh.AddTriangle(index,index+2,index+3);
            }
        }
        private static void AddVertex(VertexHelper mesh,Rect rect,Vector2 point,Vector2 sample,Color tint)
        {
            mesh.AddVert(new Vector2(rect.xMin+point.x/1800f*rect.width,rect.yMax-point.y/1100f*rect.height),
                tint,new Vector2(sample.x/1800f,1f-sample.y/1100f));
        }
    }
}
