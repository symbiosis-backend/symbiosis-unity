using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWReadingPageOverlay : MonoBehaviour,IBeginDragHandler,IDragHandler,IEndDragHandler
    {
        private DLWReadingBookGraphic graphic;
        private DLWReadingBookCatalog.Book book;
        private CanvasGroup group;
        private TMP_Text title,body,counter;
        private Button previous,next;
        private bool shown,changing,stopped;
        internal static DLWReadingPageOverlay Build(RectTransform parent,DLWReadingBookGraphic graphic)
        {
            var data=DLWReadingBookCatalog.Current;
            if(data?.pages==null || data.pages.Length==0)return null;
            var root=new GameObject("BookPageWindow",typeof(RectTransform),typeof(Image),typeof(CanvasGroup));root.transform.SetParent(parent,false);
            DLWMarketUi.SetAnchors((RectTransform)root.transform,new Vector2(.20f,.20f),new Vector2(.80f,.82f));
            var image=root.GetComponent<Image>();DLWSleepUiStyle.Panel(image);image.raycastTarget=true;
            var page=root.AddComponent<DLWReadingPageOverlay>();page.graphic=graphic;page.book=data;graphic.PageCount=data.pages.Length;
            page.group=root.GetComponent<CanvasGroup>();page.group.alpha=0f;page.group.interactable=page.group.blocksRaycasts=false;
            page.title=DLWObjectWindowUi.Label(root.transform,"PageTitle","",32f,new Vector2(.06f,.80f),new Vector2(.94f,.96f));
            page.title.alignment=TextAlignmentOptions.Center;page.title.color=new Color(.94f,.76f,.42f);page.title.raycastTarget=false;
            page.body=DLWObjectWindowUi.Label(root.transform,"PageBody","",27f,new Vector2(.065f,.19f),new Vector2(.935f,.79f));
            page.body.alignment=TextAlignmentOptions.TopLeft;page.body.enableAutoSizing=true;page.body.fontSizeMax=27f;page.body.fontSizeMin=21f;
            page.body.textWrappingMode=TextWrappingModes.Normal;page.body.raycastTarget=false;
            page.counter=DLWObjectWindowUi.Label(root.transform,"PageNumber","",23f,new Vector2(.24f,.03f),new Vector2(.76f,.15f));
            page.counter.alignment=TextAlignmentOptions.Center;page.counter.raycastTarget=false;
            page.previous=DLWObjectWindowUi.Button(root.transform,"PreviousPage","‹",()=>page.StartCoroutine(page.Navigate(-1)),new Vector2(.06f,.025f),new Vector2(.20f,.16f));
            page.next=DLWObjectWindowUi.Button(root.transform,"NextPage","›",()=>page.StartCoroutine(page.Navigate(1)),new Vector2(.80f,.025f),new Vector2(.94f,.16f));
            foreach(var button in new[]{page.previous,page.next})
            {
                DLWPhoneHudStyle.StationButton(button);var label=button.GetComponentInChildren<TMP_Text>();label.fontSizeMax=50f;label.color=new Color(.94f,.76f,.42f);
            }
            graphic.TurnStarted+=page.TurnStarted;graphic.PageChanged+=page.PageChanged;page.Render();return page;
        }
        private void Update()
        {
            if(stopped)return;
            if(!shown && graphic.InputEnabled){shown=true;StartCoroutine(Reveal());}
        }
        private void Render()
        {
            int index=Mathf.Clamp(graphic.PageIndex,0,book.pages.Length-1);
            title.text=book.pages[index].title.Value;body.text=DLWSleepUiStyle.Highlight(book.pages[index].body.Value);
            counter.text=GameLocalization.Format("dlw.home.books.page",index+1,book.pages.Length);
            previous.interactable=index>0;next.interactable=index<book.pages.Length-1;
        }
        private IEnumerator Navigate(int direction)
        {
            if(stopped || changing || graphic.IsTurning)yield break;
            changing=true;yield return Fade(0f);
            if(!graphic.RequestTurn(direction))yield return Reveal();
        }
        private void TurnStarted(){if(!changing && !stopped){changing=true;StartCoroutine(Fade(0f));}}
        private void PageChanged(int index){if(!stopped){Render();StartCoroutine(Reveal());}}
        private IEnumerator Reveal(){yield return Fade(1f);changing=false;}
        private IEnumerator Fade(float target)
        {
            group.interactable=group.blocksRaycasts=false;float from=group.alpha,elapsed=0f;
            while(elapsed<.18f && !stopped)
            {
                elapsed+=Time.unscaledDeltaTime;group.alpha=Mathf.Lerp(from,target,Mathf.SmoothStep(0f,1f,Mathf.Clamp01(elapsed/.18f)));yield return null;
            }
            if(!stopped){group.alpha=target;group.interactable=group.blocksRaycasts=target>=1f;}
        }
        public void OnBeginDrag(PointerEventData e){if(!changing)graphic.OnBeginDrag(e);}
        public void OnDrag(PointerEventData e){graphic.OnDrag(e);}
        public void OnEndDrag(PointerEventData e){graphic.OnEndDrag(e);}
        internal void Hide(){stopped=true;StopAllCoroutines();group.alpha=0f;group.interactable=group.blocksRaycasts=false;}
        private void OnDestroy(){if(graphic!=null){graphic.TurnStarted-=TurnStarted;graphic.PageChanged-=PageChanged;}}
    }
}
