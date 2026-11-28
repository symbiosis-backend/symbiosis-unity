using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Lifetime belongs to the actual leisure room, including its sibling game overlay.
    internal sealed class DLWLastLightOkeyStation : MonoBehaviour
    {
        private GameObject bubble, transition, game;
        private bool launching;
        internal static void Attach(RectTransform artwork)
        {
            if (artwork.GetComponent<DLWLastLightOkeyStation>() != null) return;
            var owner = artwork.gameObject.AddComponent<DLWLastLightOkeyStation>();
            owner.Build(artwork);
        }

        private void Build(RectTransform artwork)
        {
            var table = DLWOkeyGame.Panel(artwork, "OzOkeyTable", new Color(.055f,.16f,.145f,1),
                new Vector2(.29f,.025f),new Vector2(.72f,.30f));
            DLWPhoneHudStyle.GlassPanel(table,22f);
            var tableArt=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/OzOkey/table");
            if(tableArt!=null){table.sprite=tableArt;table.color=Color.white;}
            var label = DLWObjectWindowUi.Label(table.transform,"Name","Öz Okey",26,
                new Vector2(.12f,.05f),new Vector2(.88f,.32f));
            label.alignment=TextAlignmentOptions.Center;
            label.color=new Color(.96f,.82f,.52f);
            var atlas=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/OzOkey/tiles");
            for(int i=0;i<7;i++)
            {
                var tile=DLWOkeyGame.Panel(table.transform,"TableTile"+i,new Color(.94f,.89f,.74f),
                    new Vector2(.21f+i*.085f,.42f),new Vector2(.275f+i*.085f,.83f));
                tile.raycastTarget=false;
                if(atlas!=null)
                {
                    tile.sprite=Sprite.Create(atlas.texture,new Rect(i*128,1056,128,176),new Vector2(.5f,.5f),100);
                    tile.color=Color.white;tile.preserveAspect=true;
                    tableSprites.Add(tile.sprite);
                }
            }
            var hit=table.gameObject.AddComponent<Button>();hit.targetGraphic=table;
            hit.onClick.AddListener(ToggleBubble);DLWStationClickSound.Bind(hit);
        }

        private void ToggleBubble()
        {
            if(launching || game!=null)return;
            if(bubble!=null){Destroy(bubble);bubble=null;return;}
            var panel=DLWOkeyGame.Panel(transform,"OzOkeyLaunchBubble",new Color(.035f,.065f,.06f,.99f),
                new Vector2(.33f,.32f),new Vector2(.69f,.56f));
            bubble=panel.gameObject;DLWPhoneHudStyle.GlassPanel(panel,18f);
            var title=DLWObjectWindowUi.Label(panel.transform,"Title","Öz Okey",29,new Vector2(.06f,.65f),new Vector2(.86f,.97f));
            title.alignment=TextAlignmentOptions.Center;
            var desc=DLWObjectWindowUi.Label(panel.transform,"Description",GameLocalization.Text("dlw.okey.subtitle"),20,
                new Vector2(.06f,.38f),new Vector2(.94f,.64f));desc.alignment=TextAlignmentOptions.Center;
            var play=DLWObjectWindowUi.Button(panel.transform,"PlayOkey",GameLocalization.Text("dlw.okey.play"),Begin,
                new Vector2(.06f,.05f),new Vector2(.94f,.35f));
            var icon=DLWPhoneHudStyle.Icon((RectTransform)play.transform,"game",new Color(.96f,.82f,.52f),28f,0f);
            PlaceIcon(icon.rectTransform);
            DLWObjectWindowUi.Button(panel.transform,"Close","×",ToggleBubble,new Vector2(.88f,.70f),new Vector2(.99f,.97f));
            foreach(var button in panel.GetComponentsInChildren<Button>(true))DLWStationClickSound.Bind(button);
        }

        internal void Begin()
        {
            if(launching || game!=null || !isActiveAndEnabled)return;
            launching=true;
            if(bubble!=null){Destroy(bubble);bubble=null;}
            StartCoroutine(Launch());
        }
        private IEnumerator Launch()
        {
            var canvas=GetComponentInParent<Canvas>();
            Transform parent=canvas!=null?canvas.transform:transform;
            var blocker=DLWOkeyGame.Panel(null,"OzOkeyEyeTransition",Color.clear,Vector2.zero,Vector2.one);
            var fullscreen=blocker.gameObject.AddComponent<Canvas>();fullscreen.renderMode=RenderMode.ScreenSpaceOverlay;fullscreen.sortingOrder=29999;
            var scaler=blocker.gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1600,900);blocker.gameObject.AddComponent<GraphicRaycaster>();
            transition=blocker.gameObject;DLWGameplayModalGuard.HoldFlight(transition);
            var lid=new GameObject("ClosingEyelids",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWArcadeEyelidsGraphic));
            lid.transform.SetParent(blocker.transform,false);
            DLWOkeyGame.Place((RectTransform)lid.transform,Vector2.zero,Vector2.one);
            var eyes=lid.GetComponent<DLWArcadeEyelidsGraphic>();eyes.color=Color.black;eyes.raycastTarget=false;
            float elapsed=0;
            while(elapsed<.55f){elapsed+=Time.unscaledDeltaTime;eyes.Closure=Mathf.SmoothStep(0,1,elapsed/.55f);yield return null;}
            blocker.color=Color.black;yield return new WaitForSecondsRealtime(.18f);
            game=DLWOkeyGame.Open(parent,()=>{game=null;launching=false;});
            Destroy(transition);transition=null;launching=false;
        }
        private void OnDisable()
        {
            StopAllCoroutines();
            if(bubble!=null)Destroy(bubble);
            if(transition!=null){transition.SetActive(false);Destroy(transition);}
            if(game!=null){game.SetActive(false);Destroy(game);}
            bubble=transition=game=null;launching=false;
        }
        private readonly System.Collections.Generic.List<Sprite> tableSprites=new System.Collections.Generic.List<Sprite>();
        private void OnDestroy(){foreach(var sprite in tableSprites)if(sprite!=null)Destroy(sprite);}
        private static void PlaceIcon(RectTransform rect)
        {DLWOkeyGame.Place(rect,new Vector2(.025f,.18f),new Vector2(.13f,.82f));}
    }
}
