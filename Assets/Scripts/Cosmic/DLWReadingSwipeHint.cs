using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWReadingSwipeHint : MonoBehaviour
    {
        private DLWReadingBookGraphic book;
        private RectTransform bounds;
        private CanvasGroup group;
        private float started=-1f;
        internal static void Build(RectTransform parent,DLWReadingBookGraphic book)
        {
            var root=new GameObject("SwipePageHint",typeof(RectTransform),typeof(CanvasGroup));
            root.transform.SetParent(parent,false);
            var hint=root.AddComponent<DLWReadingSwipeHint>();hint.book=book;hint.bounds=(RectTransform)root.transform;
            hint.bounds.anchorMin=hint.bounds.anchorMax=new Vector2(.80f,.38f);
            hint.bounds.anchoredPosition=Vector2.zero;hint.bounds.sizeDelta=new Vector2(150f,100f);
            hint.group=root.GetComponent<CanvasGroup>();hint.group.alpha=0f;hint.group.interactable=hint.group.blocksRaycasts=false;
            var hand=new GameObject("SwipeHand",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            hand.transform.SetParent(root.transform,false);hand.raycastTarget=false;hand.preserveAspect=true;
            hand.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/dlw_tap_hand_copper_v1");
            hand.rectTransform.anchorMin=hand.rectTransform.anchorMax=new Vector2(.55f,.35f);
            hand.rectTransform.sizeDelta=new Vector2(64f,64f);hand.rectTransform.anchoredPosition=Vector2.zero;
        }
        private void Update()
        {
            if(book==null || book.HasDragged){Destroy(gameObject);return;}
            if(!book.InputEnabled){group.alpha=0f;return;}
            if(started<0f)started=Time.unscaledTime;
            float phase=Mathf.Repeat(Time.unscaledTime-started,3.2f)/3.2f;
            float travel=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(phase/.72f));
            bounds.anchorMin=bounds.anchorMax=new Vector2(Mathf.Lerp(.80f,.60f,travel),.38f);
            group.alpha=Mathf.Sin(travel*Mathf.PI)*.95f;
        }
    }
}
