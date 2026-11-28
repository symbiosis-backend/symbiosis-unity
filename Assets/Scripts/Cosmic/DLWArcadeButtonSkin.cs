using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Native UI geometry: no stretched button artwork, no changes to hit areas or actions.
    internal sealed class DLWArcadeButtonSkin : MaskableGraphic
    {
        internal enum Role { Secondary, Primary, Tab, Danger, Card }
        private Button owner;
        private Role role;
        private bool selected;
        private float hover, press;
        private bool wasEnabled, stateInitialized;
        private TMP_Text caption;
        internal static DLWArcadeButtonSkin Apply(Button button)
        {
            var feedback=button.GetComponent<DLWArcadeButtonFeedback>()??button.gameObject.AddComponent<DLWArcadeButtonFeedback>();
            if(feedback.Skin!=null)return feedback.Skin;
            var host=new GameObject("ButtonMaterial",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWArcadeButtonSkin));
            var rect=host.GetComponent<RectTransform>();rect.SetParent(button.transform,false);
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;rect.SetAsFirstSibling();
            var skin=host.GetComponent<DLWArcadeButtonSkin>();skin.owner=button;skin.raycastTarget=true;
            string name=button.name;
            skin.role=name.StartsWith("Weapon_")||name.StartsWith("Upgrade_")||name.StartsWith("Slot_")?Role.Card:
                name.StartsWith("Tab_")?Role.Tab:name=="Leave"||name=="Exit"?Role.Danger:
                name=="Start"||name=="Action"||name=="Save"||name=="Upgrade"||name=="Buy"||name=="Select"?Role.Primary:Role.Secondary;
            // Keep Button.image available to existing controllers; the child graphic receives raycasts.
            if(button.image!=null)button.image.enabled=false;
            button.transition=Selectable.Transition.None;feedback.Skin=skin;
            var label=button.GetComponentInChildren<TMP_Text>();
            if(label!=null&&skin.role!=Role.Card){skin.caption=label;label.margin=new Vector4(26,6,26,6);label.fontStyle=FontStyles.Normal;}
            return skin;
        }
        internal static void DecorateAction(RectTransform area,Button owner)
        {
            var image=area.GetComponent<Image>();if(image!=null)image.enabled=false;
            var host=new GameObject("ActionMaterial",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWArcadeButtonSkin));
            var rect=host.GetComponent<RectTransform>();rect.SetParent(area,false);
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            var skin=host.GetComponent<DLWArcadeButtonSkin>();skin.owner=owner;skin.role=Role.Primary;skin.raycastTarget=false;
            var feedback=owner.GetComponent<DLWArcadeButtonFeedback>();if(feedback!=null)feedback.Decoration=skin;
        }
        internal static void Select(Button button,bool value)
        {
            var skin=Apply(button);if(skin.selected==value)return;skin.selected=value;skin.SetVerticesDirty();
        }
        internal void Animate(bool over,bool down)
        {
            bool enabled=owner!=null&&owner.IsInteractable();
            float nextHover=Mathf.MoveTowards(hover,enabled&&over?1f:0f,Time.unscaledDeltaTime*9f);
            float nextPress=Mathf.MoveTowards(press,enabled&&down?1f:0f,Time.unscaledDeltaTime*16f);
            if(stateInitialized&&nextHover==hover&&nextPress==press&&enabled==wasEnabled)return;
            stateInitialized=true;hover=nextHover;press=nextPress;wasEnabled=enabled;
            if(caption!=null)caption.color=enabled?(role==Role.Primary?new Color(.045f,.07f,.055f):new Color(.94f,.92f,.82f)):new Color(.52f,.58f,.54f);
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var rect=rectTransform.rect;if(rect.width<1||rect.height<1)return;
            bool enabled=owner!=null&&owner.IsInteractable();
            Color accent=role==Role.Danger?new Color(.63f,.34f,.25f):role==Role.Primary?new Color(.87f,.79f,.57f):new Color(.65f,.58f,.40f);
            if(!enabled)accent=new Color(.30f,.34f,.32f);
            float light=(selected ? .5f:0f)+hover*.30f;
            Color top=Color.Lerp(new Color(.14f,.20f,.17f),accent,.14f+light*.30f);
            Color bottom=new Color(.055f,.085f,.073f);
            if(role==Role.Primary){top=Color.Lerp(new Color(.87f,.79f,.58f),Color.white,hover*.07f);bottom=new Color(.64f,.56f,.38f);}
            if(role==Role.Card){top=new Color(.075f,.13f,.12f);bottom=new Color(.025f,.045f,.04f);}
            if(!enabled){top=new Color(.105f,.125f,.115f);bottom=new Color(.06f,.075f,.068f);}
            if(role==Role.Card)
            {
                Fill(vh,rect,9,Color.Lerp(bottom,top,.45f),top);
                // A quiet portrait light gives the weapon a stage without competing with its text.
                Glow(vh,new Vector2(rect.center.x,rect.yMin+rect.height*.64f),
                    new Vector2(rect.width*.40f,rect.height*.25f),new Color(.22f,.52f,.46f,enabled ? .13f+hover*.07f:.025f));
                if(selected||hover>.02f)Ring(vh,Inset(rect,4),8,1.4f,new Color(accent.r,accent.g,accent.b,selected ? .8f:hover*.65f));
                if(enabled&&hover>.02f)Ring(vh,Inset(rect,2),9,1.4f,new Color(.48f,.86f,.77f,hover*.85f));
                return;
            }
            Rect shadow=rect;shadow.y-=3;Fill(vh,shadow,9,new Color(0,0,0,.55f),new Color(0,0,0,.55f));
            Fill(vh,rect,9,new Color(.035f,.045f,.038f),new Color(.08f,.095f,.08f));
            Fill(vh,Inset(rect,1.5f),8,Color.Lerp(accent,Color.black,.62f),Color.Lerp(accent,Color.white,.08f+hover*.10f));
            Rect face=Inset(rect,3);face.y-=press*1.5f;
            Fill(vh,face,6,Color.Lerp(bottom,Color.black,press*.25f),Color.Lerp(top,bottom,press*.28f));
            // Recessed top lip and restrained machining marks; never a repeating bitmap texture.
            Bar(vh,new Rect(face.xMin+9,face.yMax-3,Mathf.Max(0,face.width-18),1),new Color(1,1,.88f,enabled ? .24f:.035f));
            if(role==Role.Primary&&enabled)
            {
                for(int i=0;i<3;i++)
                    Bar(vh,new Rect(face.xMin+11+i*4,face.center.y-5,1,10),new Color(.18f,.22f,.15f,.22f));
                Bar(vh,new Rect(face.xMax-20,face.center.y-.5f,9,1),new Color(.18f,.22f,.15f,.32f));
            }
            Ring(vh,Inset(rect,5),5,.6f,new Color(.75f,.78f,.64f,enabled ? .12f+hover*.13f:.04f));
            if(enabled&&hover>.01f)Ring(vh,Inset(rect,.5f),9,1.5f,new Color(.51f,.87f,.78f,hover*.90f));
            float lineY=rect.yMin+7;
            float width=role==Role.Tab?rect.width*.65f:rect.width*.28f;
            if(selected||role==Role.Primary||hover>.01f)
                Bar(vh,new Rect(rect.center.x-width*.5f,lineY,width,selected?2.5f:1.3f),new Color(accent.r,accent.g,accent.b,enabled ? .5f+hover*.4f:.12f));
            if(role!=Role.Tab)
            {
                Bar(vh,new Rect(rect.xMin+12,rect.center.y-3,2,6),new Color(accent.r,accent.g,accent.b,enabled ? .65f:.2f));
                Bar(vh,new Rect(rect.xMax-14,rect.center.y-3,2,6),new Color(accent.r,accent.g,accent.b,enabled ? .65f:.2f));
            }
        }
        private static Rect Inset(Rect r,float d)=>new Rect(r.x+d,r.y+d,Mathf.Max(0,r.width-2*d),Mathf.Max(0,r.height-2*d));
        private static Vector2[] Corners(Rect r,float cut)
        {
            float c=Mathf.Min(cut,Mathf.Min(r.width,r.height)*.25f);
            return new[]{new Vector2(r.xMin+c,r.yMin),new Vector2(r.xMax-c,r.yMin),new Vector2(r.xMax,r.yMin+c),new Vector2(r.xMax,r.yMax-c),new Vector2(r.xMax-c,r.yMax),new Vector2(r.xMin+c,r.yMax),new Vector2(r.xMin,r.yMax-c),new Vector2(r.xMin,r.yMin+c)};
        }
        private static void Fill(VertexHelper vh,Rect r,float cut,Color bottom,Color top)
        {
            var points=Corners(r,cut);int start=vh.currentVertCount;
            vh.AddVert(r.center,Color.Lerp(bottom,top,.5f),Vector2.zero);
            foreach(var p in points)vh.AddVert(p,Color.Lerp(bottom,top,Mathf.InverseLerp(r.yMin,r.yMax,p.y)),Vector2.zero);
            for(int i=0;i<8;i++)vh.AddTriangle(start,start+1+i,start+1+(i+1)%8);
        }
        private static void Ring(VertexHelper vh,Rect r,float cut,float thickness,Color color)
        {
            var outer=Corners(r,cut);var inner=Corners(Inset(r,thickness),Mathf.Max(0,cut-thickness));int start=vh.currentVertCount;
            for(int i=0;i<8;i++){vh.AddVert(outer[i],color,Vector2.zero);vh.AddVert(inner[i],color,Vector2.zero);}
            for(int i=0;i<8;i++){int n=(i+1)%8;vh.AddTriangle(start+2*i,start+2*n,start+2*n+1);vh.AddTriangle(start+2*i,start+2*n+1,start+2*i+1);}
        }
        private static void Bar(VertexHelper vh,Rect r,Color color)=>Fill(vh,r,0,color,color);
        private static void Glow(VertexHelper vh,Vector2 center,Vector2 radius,Color tint)
        {
            const int count=32;int start=vh.currentVertCount;
            vh.AddVert(center,tint,Vector2.zero);var edge=tint;edge.a=0;
            for(int i=0;i<count;i++)
            {
                float a=Mathf.PI*2*i/count;
                vh.AddVert(center+new Vector2(Mathf.Cos(a)*radius.x,Mathf.Sin(a)*radius.y),edge,Vector2.zero);
            }
            for(int i=0;i<count;i++)vh.AddTriangle(start,start+1+i,start+1+(i+1)%count);
        }
    }
    internal sealed class DLWArcadeButtonFeedback : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,IPointerDownHandler,IPointerUpHandler,IDeselectHandler,ISubmitHandler
    {
        internal DLWArcadeButtonSkin Skin,Decoration;
        private bool over,down;
        private float submitUntil;
        public void OnPointerEnter(PointerEventData e){over=true;}
        public void OnPointerExit(PointerEventData e){over=down=false;}
        public void OnPointerDown(PointerEventData e){if(e.button==PointerEventData.InputButton.Left)down=true;}
        public void OnPointerUp(PointerEventData e){down=false;}
        public void OnDeselect(BaseEventData e){down=false;}
        public void OnSubmit(BaseEventData e){submitUntil=Time.unscaledTime+.10f;}
        private void OnDisable(){over=down=false;submitUntil=0;}
        private void Update()
        {
            bool focus=over||(EventSystem.current!=null&&EventSystem.current.currentSelectedGameObject==gameObject);
            bool pressed=down||Time.unscaledTime<submitUntil;
            if(Skin!=null)Skin.Animate(focus,pressed);
            if(Decoration!=null)Decoration.Animate(focus,pressed);
        }
    }
}
