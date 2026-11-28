using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWReadingPresentation : MonoBehaviour
    {
        private RectTransform book;
        private DLWReadingBookGraphic graphic;
        private DLWReadingPageOverlay pageOverlay;
        private Image dim,openBook,closedBook;
        private float started,progress;
        private bool returning;
        internal static DLWReadingPresentation Build(RectTransform parent)
        {
            var root=new GameObject("ReadingScene",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            root.transform.SetParent(parent,false);DLWMarketUi.SetAnchors(root.rectTransform,Vector2.zero,Vector2.one);
            root.sprite=DLWHomeContentSprites.Load("DynastyLegacy/dlw_lastlight_rest_interior_v117");root.raycastTarget=false;
            var fit=root.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;fit.aspectRatio=1520f/745f;
            var state=root.gameObject.AddComponent<DLWReadingPresentation>();state.started=Time.unscaledTime;
            state.dim=new GameObject("ReadingDim",typeof(RectTransform),typeof(Image)).GetComponent<Image>();state.dim.transform.SetParent(root.transform,false);
            DLWMarketUi.SetAnchors(state.dim.rectTransform,Vector2.zero,Vector2.one);state.dim.color=Color.clear;state.dim.raycastTarget=false;
            state.book=new GameObject("FlyingTome",typeof(RectTransform)).GetComponent<RectTransform>();state.book.SetParent(root.transform,false);
            state.closedBook=state.AddBookImage("ClosedTome","DynastyLegacy/dlw_reading_tome_closed_v2");
            state.openBook=state.AddBookImage("OpenTome","DynastyLegacy/dlw_reading_tome_base_v1");
            state.graphic=new GameObject("InteractivePage",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWReadingBookGraphic)).GetComponent<DLWReadingBookGraphic>();
            state.graphic.transform.SetParent(state.book,false);
            DLWMarketUi.SetAnchors(state.graphic.rectTransform,Vector2.zero,Vector2.one);
            DLWReadingSwipeHint.Build(state.book,state.graphic);
            state.pageOverlay=DLWReadingPageOverlay.Build(root.rectTransform,state.graphic);
            state.Apply(0f);return state;
        }
        private Image AddBookImage(string name,string resource)
        {
            var image=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(book,false);DLWMarketUi.SetAnchors(image.rectTransform,Vector2.zero,Vector2.one);
            image.sprite=global::DownloadedResources.Load<Sprite>(resource);image.preserveAspect=true;image.raycastTarget=false;return image;
        }
        private void Apply(float t)
        {
            progress=t;Vector2 at=Vector2.Lerp(new Vector2(.115f,.59f),new Vector2(.5f,.51f),t);
            book.anchorMin=book.anchorMax=at;book.anchoredPosition=Vector2.zero;
            var rect=((RectTransform)transform).rect;
            float width=Mathf.Min(rect.width*.62f,rect.height*1.55f);
            book.sizeDelta=new Vector2(width,width*(1100f/1800f));
            book.localScale=Vector3.one*Mathf.Lerp(.055f,1f,t);
            book.localRotation=Quaternion.Euler(0f,0f,Mathf.Lerp(-12f,0f,t));
            float opening=Mathf.SmoothStep(0f,1f,Mathf.Clamp01((t-.35f)/.65f));
            if(!Mathf.Approximately(graphic.Opening,opening)){graphic.Opening=opening;graphic.Refresh();}
            closedBook.color=new Color(1f,1f,1f,1f-opening);
            openBook.color=new Color(1f,1f,1f,opening);
            openBook.rectTransform.localScale=new Vector3(Mathf.Lerp(.25f,1f,opening),1f,1f);
            graphic.rectTransform.localScale=openBook.rectTransform.localScale;
            dim.color=new Color(0f,0f,0f,t);
        }
        private void Update()
        {
            if(returning)return;float t=Mathf.SmoothStep(0f,1f,Mathf.Clamp01((Time.unscaledTime-started)/2.2f));Apply(t);graphic.InputEnabled=t>=1f;
        }
        internal void StopInteraction(){graphic.InputEnabled=false;if(pageOverlay!=null)pageOverlay.Hide();}
        internal IEnumerator ReturnToRoom()
        {
            returning=true;StopInteraction();float from=progress,elapsed=0f;
            while(elapsed<1.6f){elapsed+=Time.unscaledDeltaTime;Apply(Mathf.Lerp(from,0f,Mathf.SmoothStep(0f,1f,Mathf.Clamp01(elapsed/1.6f))));yield return null;}
        }
    }
}
