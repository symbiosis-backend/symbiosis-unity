using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Room-owned launcher; no account economy or station-entry mutation.
    internal sealed class DLWLastLightArcadeStation : MonoBehaviour
    {
        private RectTransform artwork;
        private GameObject bubble, transition, game;
        private bool launching;
        private Button gamesButton;
        private static readonly Color Copper = new Color(.80f,.65f,.38f);

        internal static void Attach(RectTransform image)
        {
            if (image == null || image.GetComponent<DLWLastLightArcadeStation>() != null) return;
            var owner = image.gameObject.AddComponent<DLWLastLightArcadeStation>();
            owner.artwork = image;
            owner.Build();
        }

        private void Build()
        {
            var outline = new GameObject("ArcadeContour", typeof(RectTransform), typeof(CanvasRenderer), typeof(DLWArcadeContourGraphic));
            outline.transform.SetParent(artwork, false);
            Place((RectTransform)outline.transform, Vector2.zero, Vector2.one);
            outline.GetComponent<DLWArcadeContourGraphic>().raycastTarget = false;
            outline.GetComponent<DLWArcadeContourGraphic>().color = new Color(1f,.79f,.40f,.82f);
            // Invisible cabinet hit zone follows the artwork through EnvelopeParent cropping.
            var hit = UiImage(artwork, "ArcadeCabinetHit", Color.clear);
            Place(hit.rectTransform,new Vector2(.328f,.44f),new Vector2(.419f,.665f));
            var hitButton = hit.gameObject.AddComponent<Button>();
            hitButton.targetGraphic = hit;
            hitButton.onClick.AddListener(ToggleBubble);
            DLWStationClickSound.Bind(hitButton);
            gamesButton = DLWObjectWindowUi.Button(artwork,"ArcadeGames",GameLocalization.Text("dlw.lastlight.games.title"),
                ToggleBubble,new Vector2(.326f,.405f),new Vector2(.418f,.448f));
            DLWStationClickSound.Bind(gamesButton);
            DLWPhoneHudStyle.GlassPanel(gamesButton.image,10f);
            gamesButton.image.color = new Color(.19f,.23f,.16f,.98f);
            var text = gamesButton.GetComponentInChildren<TMP_Text>();
            if (text != null) { text.fontSizeMin=16f; text.fontSizeMax=25f; }
        }

        private void ToggleBubble()
        {
            if (launching || game != null) return;
            if (bubble != null) { Destroy(bubble); bubble=null; return; }
            var panel=UiImage(artwork,"ArcadeLaunchBubble",new Color(.13f,.17f,.13f,.98f));
            bubble=panel.gameObject;
            Place(panel.rectTransform,new Vector2(.435f,.49f),new Vector2(.655f,.69f));
            DLWPhoneHudStyle.GlassPanel(panel,18f);
            var tail = new GameObject("SpeechTail",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWArcadeBubbleTail));
            tail.transform.SetParent(panel.transform,false);
            Place((RectTransform)tail.transform,new Vector2(-.055f,.17f),new Vector2(.01f,.40f));
            tail.GetComponent<DLWArcadeBubbleTail>().color=panel.color;
            tail.GetComponent<DLWArcadeBubbleTail>().raycastTarget=false;
            DLWObjectWindowUi.Label(panel.transform,"GameName",GameLocalization.Text("dlw.worm.title"),25,
                new Vector2(.06f,.57f),new Vector2(.83f,.94f));
            DLWObjectWindowUi.Label(panel.transform,"Levels",GameLocalization.Text("dlw.arcade.ten_levels"),20,
                new Vector2(.06f,.36f),new Vector2(.94f,.57f));
            DLWObjectWindowUi.Button(panel.transform,"StartArcade",GameLocalization.Text("dlw.worm.start"),
                Begin,new Vector2(.08f,.07f),new Vector2(.92f,.34f));
            DLWObjectWindowUi.Button(panel.transform,"CloseBubble","×",ToggleBubble,
                new Vector2(.84f,.70f),new Vector2(.98f,.96f));
            foreach(var button in panel.GetComponentsInChildren<Button>(true)) DLWStationClickSound.Bind(button);
        }

        private void Begin()
        {
            if (launching || game != null) return;
            launching=true;
            if(bubble!=null) {Destroy(bubble);bubble=null;}
            if(gamesButton!=null) gamesButton.interactable=false;
            StartCoroutine(CloseEyesAndLaunch());
        }

        private IEnumerator CloseEyesAndLaunch()
        {
            var canvas=GetComponentInParent<Canvas>();
            Transform parent=canvas!=null ? canvas.transform : artwork;
            var blocker=UiImage(parent,"ArcadeEyeTransition",new Color(0,0,0,0));
            transition=blocker.gameObject;
            Place(blocker.rectTransform,Vector2.zero,Vector2.one);
            DLWGameplayModalGuard.HoldFlight(transition);
            var lidObject=new GameObject("ClosingEyelids",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWArcadeEyelidsGraphic));
            lidObject.transform.SetParent(blocker.transform,false);
            Place((RectTransform)lidObject.transform,Vector2.zero,Vector2.one);
            var lids=lidObject.GetComponent<DLWArcadeEyelidsGraphic>();
            lids.color=Color.black;lids.raycastTarget=false;
            float elapsed=0;
            while(elapsed<.55f)
            {
                elapsed+=Time.unscaledDeltaTime;
                lids.Closure=Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/.55f));
                yield return null;
            }
            blocker.color=Color.black;
            yield return new WaitForSecondsRealtime(.16f);
            game=DLWWormArcadeGame.Open(parent,ReturnToRoom);
            if(transition!=null) Destroy(transition);
            transition=null;
            launching=false;
        }

        private void ReturnToRoom()
        {
            game=null;
            launching=false;
            if(gamesButton!=null) gamesButton.interactable=true;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            if(bubble!=null) Destroy(bubble);
            if(transition!=null) Destroy(transition);
            if(game!=null) {game.SetActive(false);Destroy(game);}
            bubble=transition=game=null;
            launching=false;
            if(gamesButton!=null) gamesButton.interactable=true;
        }

        private static Image UiImage(Transform parent,string name,Color color)
        {
            var image=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent,false);image.color=color;return image;
        }
        private static void Place(RectTransform rect,Vector2 min,Vector2 max)
        {rect.anchorMin=min;rect.anchorMax=max;rect.offsetMin=rect.offsetMax=Vector2.zero;}
    }

    internal sealed class DLWArcadeEyelidsGraphic : MaskableGraphic
    {
        private float closure;
        internal float Closure { set { closure=Mathf.Clamp01(value);SetVerticesDirty(); } }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;
            const int strips=48;
            for(int i=0;i<strips;i++)
            {
                float u=i/(float)strips,v=(i+1)/(float)strips;
                float x0=Mathf.Lerp(r.xMin,r.xMax,u),x1=Mathf.Lerp(r.xMin,r.xMax,v);
                float a=r.height*.5f*(1-closure)*(1-.65f*closure*(1-Mathf.Sin(u*Mathf.PI)));
                float b=r.height*.5f*(1-closure)*(1-.65f*closure*(1-Mathf.Sin(v*Mathf.PI)));
                Quad(vh,new Vector2(x0,r.center.y+a),new Vector2(x0,r.yMax),new Vector2(x1,r.yMax),new Vector2(x1,r.center.y+b));
                Quad(vh,new Vector2(x0,r.yMin),new Vector2(x0,r.center.y-a),new Vector2(x1,r.center.y-b),new Vector2(x1,r.yMin));
            }
        }
        private void Quad(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Vector2 d)
        {
            int n=vh.currentVertCount;
            vh.AddVert(a,color,Vector2.zero);vh.AddVert(b,color,Vector2.zero);vh.AddVert(c,color,Vector2.zero);vh.AddVert(d,color,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
    }

    internal sealed class DLWArcadeBubbleTail : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;
            vh.AddVert(new Vector3(r.xMin,r.yMin),color,Vector2.zero);
            vh.AddVert(new Vector3(r.xMax,r.yMin),color,Vector2.zero);
            vh.AddVert(new Vector3(r.xMax,r.yMax),color,Vector2.zero);
            vh.AddTriangle(0,1,2);
        }
    }

    internal sealed class DLWArcadeContourGraphic : MaskableGraphic
    {
        private static readonly Vector2[] Points={
            new Vector2(526,291),new Vector2(649,289),new Vector2(649,449),
            new Vector2(628,478),new Vector2(622,483),new Vector2(607,483),
            new Vector2(520,478),new Vector2(520,409),new Vector2(512,395),
            new Vector2(526,377),new Vector2(526,291)};
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;float thickness=Mathf.Max(1.2f,r.width/1560f*1.7f);
            for(int i=1;i<Points.Length;i++)
            {
                Vector2 a=new Vector2(r.xMin+Points[i-1].x/1560f*r.width,r.yMax-Points[i-1].y/860f*r.height);
                Vector2 b=new Vector2(r.xMin+Points[i].x/1560f*r.width,r.yMax-Points[i].y/860f*r.height);
                Vector2 normal=new Vector2(-(b-a).y,(b-a).x).normalized*thickness*.5f;
                int n=vh.currentVertCount;
                vh.AddVert(a-normal,color,Vector2.zero);vh.AddVert(a+normal,color,Vector2.zero);
                vh.AddVert(b+normal,color,Vector2.zero);vh.AddVert(b-normal,color,Vector2.zero);
                vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
            }
        }
    }
}
