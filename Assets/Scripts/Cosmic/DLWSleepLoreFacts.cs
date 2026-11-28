using TMPro;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWSleepLoreFacts : MonoBehaviour
    {
        private readonly int[] order=new int[30];
        private CanvasGroup visibility;
        private TMP_Text body;
        private float started;
        private int shown=-1;
        internal static DLWSleepLoreFacts Build(RectTransform parent)
        {
            var root=new GameObject("Sector34SleepFacts",typeof(RectTransform),typeof(UnityEngine.UI.Image),typeof(CanvasGroup));
            root.transform.SetParent(parent,false);
            DLWSleepUiStyle.Panel(root.GetComponent<UnityEngine.UI.Image>());
            DLWMarketUi.SetAnchors((RectTransform)root.transform,new Vector2(.18f,.34f),new Vector2(.82f,.76f));
            var state=root.AddComponent<DLWSleepLoreFacts>();
            state.visibility=root.GetComponent<CanvasGroup>();
            state.visibility.alpha=0f;
            state.visibility.blocksRaycasts=state.visibility.interactable=false;
            var title=DLWObjectWindowUi.Label(root.transform,"DidYouKnow",GameLocalization.Text("dlw.home.sleep.did_you_know"),30f,
                new Vector2(0f,.75f),Vector2.one);
            title.color=new Color(.91f,.74f,.40f);
            title.alignment=TextAlignmentOptions.Center;
            title.raycastTarget=false;
            state.body=DLWObjectWindowUi.Label(root.transform,"Fact","",40f,Vector2.zero,new Vector2(1f,.72f));
            state.body.fontSizeMin=30f;state.body.richText=true;
            state.body.alignment=TextAlignmentOptions.Center;
            state.body.textWrappingMode=TextWrappingModes.Normal;
            state.body.raycastTarget=false;
            for(int i=0;i<30;i++)state.order[i]=i+1;
            for(int i=29;i>0;i--){int j=Random.Range(0,i+1);int t=state.order[i];state.order[i]=state.order[j];state.order[j]=t;}
            state.started=Time.unscaledTime;
            return state;
        }
        private void Update()
        {
            float elapsed=Time.unscaledTime-started-1.8f;
            if(elapsed<0f)return;
            int index=Mathf.FloorToInt(elapsed/12f)%order.Length;
            if(index!=shown){shown=index;body.text=DLWSleepUiStyle.Highlight(GameLocalization.Text("dlw.sector34.sleep_fact."+order[index]));}
            float phase=elapsed%12f;
            visibility.alpha=Mathf.Min(Mathf.Clamp01(phase/.5f),Mathf.Clamp01((12f-phase)/.5f));
        }
        internal void Hide(){gameObject.SetActive(false);}
    }
}
