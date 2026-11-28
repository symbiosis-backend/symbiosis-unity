using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWWindowRestPresentation : MonoBehaviour
    {
        private RectTransform window;
        private DLWRestWindowObjects objects;
        private float started;
        private float zoom;
        private readonly System.Collections.Generic.List<Image> dimmers = new System.Collections.Generic.List<Image>();
        private bool returning;
        private static readonly Vector2 InitialMin=new Vector2(.3546f,.5034f),InitialMax=new Vector2(.6362f,.847f);
        internal static DLWWindowRestPresentation Build(RectTransform parent,string character,string session,string transaction)
        {
            var room=new GameObject("WindowRestRoom",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            room.transform.SetParent(parent,false);DLWMarketUi.SetAnchors(room.rectTransform,Vector2.zero,Vector2.one);
            room.sprite=DLWHomeContentSprites.Load("DynastyLegacy/dlw_lastlight_rest_interior_v117");room.raycastTarget=false;
            var fit=room.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;fit.aspectRatio=1520f/745f;
            var state=room.gameObject.AddComponent<DLWWindowRestPresentation>();state.started=Time.unscaledTime;
            state.AddDimmer(Vector2.zero,new Vector2(InitialMin.x,1f));
            state.AddDimmer(new Vector2(InitialMax.x,0f),Vector2.one);
            state.AddDimmer(new Vector2(InitialMin.x,0f),new Vector2(InitialMax.x,InitialMin.y));
            state.AddDimmer(new Vector2(InitialMin.x,InitialMax.y),new Vector2(InitialMax.x,1f));
            var picture=new GameObject("StationWindow",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            picture.transform.SetParent(room.transform,false);state.window=picture.rectTransform;
            DLWMarketUi.SetAnchors(state.window,InitialMin,InitialMax);
            picture.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_rest_station_window_v1");picture.raycastTarget=false;
            var corners=new GameObject("RoundedWindowBlackout",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            corners.transform.SetParent(picture.transform,false);
            DLWMarketUi.SetAnchors(corners.rectTransform,Vector2.zero,Vector2.one);
            corners.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_rest_window_corners_v1");
            corners.raycastTarget=false;corners.color=Color.clear;state.dimmers.Add(corners);
            var pane=new GameObject("GlassStars",typeof(RectTransform),typeof(RectMask2D)).GetComponent<RectTransform>();
            pane.SetParent(picture.transform,false);DLWMarketUi.SetAnchors(pane,new Vector2(.09f,.15f),new Vector2(.91f,.86f));
            var stars=new GameObject("PassingStars",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWRestWindowStars)).GetComponent<RectTransform>();
            stars.SetParent(pane,false);DLWMarketUi.SetAnchors(stars,Vector2.zero,Vector2.one);
            state.objects=DLWRestWindowObjects.Build(pane,parent,character,session,transaction);
            return state;
        }
        private void AddDimmer(Vector2 min,Vector2 max)
        {
            var image=new GameObject("OutsideWindowShade",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(transform,false);DLWMarketUi.SetAnchors(image.rectTransform,min,max);
            image.color=Color.clear;image.raycastTarget=false;dimmers.Add(image);
        }
        private void ApplyView(float t)
        {
            zoom=t;
            var art=(RectTransform)transform;var viewport=transform.parent as RectTransform;
            if(viewport==null || art.rect.width<=0 || art.rect.height<=0)return;
            float target=Mathf.Max(1f,Mathf.Min(viewport.rect.width/(art.rect.width*(InitialMax.x-InitialMin.x)),
                viewport.rect.height/(art.rect.height*(InitialMax.y-InitialMin.y)))*.96f);
            float scale=Mathf.Lerp(1f,target,t);
            Vector2 center=(InitialMin+InitialMax)*.5f;
            Vector2 offset=new Vector2((center.x-.5f)*art.rect.width,(center.y-.5f)*art.rect.height);
            art.localScale=Vector3.one*scale;
            art.anchoredPosition=-offset*scale*t;
            foreach(var shade in dimmers)shade.color=new Color(0f,0f,0f,t);
        }
        private void Update()
        {
            if(returning || window==null)return;
            ApplyView(Mathf.SmoothStep(0f,1f,Mathf.Clamp01((Time.unscaledTime-started)/5.5f)));
        }
        internal void StopInteraction(){if(objects!=null)objects.StopInteraction();}
        internal IEnumerator ReturnToRoom()
        {
            returning=true;float from=zoom,elapsed=0;
            while(elapsed<1.8f && window!=null)
            {
                elapsed+=Time.unscaledDeltaTime;
                ApplyView(Mathf.Lerp(from,0f,Mathf.SmoothStep(0f,1f,Mathf.Clamp01(elapsed/1.8f))));yield return null;
            }
            ApplyView(0f);
        }
    }
}
