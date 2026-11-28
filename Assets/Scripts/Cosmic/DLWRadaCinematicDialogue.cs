using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // View-only paging: original buttons and quest callbacks stay owned by the conversation.
    internal sealed class DLWRadaCinematicDialogue : MonoBehaviour
    {
        private TMP_Text body,pageLabel,choiceHeading;
        private ScrollRect scroll;
        private Button[] choices;
        private Button advance,previous;
        private string presented;
        private int page=1,pageCount=1;
        private bool selecting;
        private Vector2 measuredSize;

        internal void Configure(TMP_Text text,ScrollRect view,Button[] buttons)
        {
            body=text;scroll=view;choices=buttons;
            if(advance!=null)return;
            var root=(RectTransform)transform;
            advance=DLWObjectWindowUi.Button(root,"CinematicContinue","",Continue,new Vector2(.36f,.055f),new Vector2(.965f,.20f));
            previous=DLWObjectWindowUi.Button(root,"CinematicPrevious","‹",Previous,new Vector2(.035f,.055f),new Vector2(.17f,.20f));
            foreach(var button in new[]{advance,previous})
            {
                button.transform.Find("GlassSurface")?.gameObject.SetActive(false);
                button.image.overrideSprite=null;button.image.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SlumsQuestJournalV01/button");
                button.image.type=Image.Type.Sliced;button.image.color=Color.white;
                foreach(var effect in button.GetComponents<Shadow>())effect.enabled=false;
                var label=button.GetComponentInChildren<TMP_Text>();label.enableAutoSizing=false;label.fontSize=42;
                label.color=new Color(1,.84f,.57f);DLWStationClickSound.Bind(button);
            }
            pageLabel=DLWObjectWindowUi.Label(root,"CinematicPage","",28,new Vector2(.18f,.055f),new Vector2(.34f,.20f));
            pageLabel.alignment=TextAlignmentOptions.Center;
            choiceHeading=DLWObjectWindowUi.Label(root,"CinematicChoiceHeading","",40,new Vector2(.045f,.84f),new Vector2(.96f,.95f));
            choiceHeading.color=new Color(1,.80f,.50f);
        }

        internal void ShutdownView()
        {
            enabled=false;
            foreach(var control in new Component[]{advance,previous,pageLabel,choiceHeading})
                if(control!=null){control.gameObject.SetActive(false);Destroy(control.gameObject);}
        }

        private void Continue()
        {
            if(page<pageCount){page++;body.pageToDisplay=page;}
            else selecting=true;
            RefreshLayout();
        }
        private void Previous()
        {
            if(selecting)selecting=false;
            else page=Mathf.Max(1,page-1);
            body.pageToDisplay=page;RefreshLayout();
        }
        private void LateUpdate()
        {
            if(body==null || advance==null)return;
            if(body.text!=presented)
            {
                string source=body.text;
                presented=source.Replace("\r\n","\n").Replace("\n\n","<page>");
                body.text=presented;page=1;selecting=false;measuredSize=Vector2.zero;
                RefreshLayout();
            }
            if(!selecting && body.rectTransform.rect.size!=measuredSize)
            {
                measuredSize=body.rectTransform.rect.size;
                body.ForceMeshUpdate();pageCount=Mathf.Max(1,body.textInfo.pageCount);
                page=Mathf.Clamp(page,1,pageCount);body.pageToDisplay=page;
                RefreshLabels();
            }
        }
        internal void RefreshLayout()
        {
            if(body==null || advance==null)return;
            if(scroll!=null)
            {
                scroll.gameObject.SetActive(!selecting);scroll.enabled=false;
                DLWMarketUi.SetAnchors((RectTransform)scroll.transform,new Vector2(.035f,.26f),new Vector2(.965f,.94f));
            }
            var fitter=body.GetComponent<ContentSizeFitter>();if(fitter!=null)fitter.enabled=false;
            DLWMarketUi.SetAnchors(body.rectTransform,Vector2.zero,Vector2.one);
            body.margin=new Vector4(12,8,12,8);body.overflowMode=TextOverflowModes.Page;
            body.fontSize=46;body.enableAutoSizing=false;body.pageToDisplay=page;
            advance.gameObject.SetActive(!selecting);previous.gameObject.SetActive(selecting || page>1);
            pageLabel.gameObject.SetActive(!selecting);choiceHeading.gameObject.SetActive(selecting);
            foreach(var button in choices)
            {
                if(button==null)continue;
                var group=button.GetComponent<CanvasGroup>();if(group==null)group=button.gameObject.AddComponent<CanvasGroup>();
                group.alpha=selecting?1:0;group.interactable=group.blocksRaycasts=selecting;
                int index=System.Array.IndexOf(choices,button);
                float top=.78f-index*.205f;
                DLWMarketUi.SetAnchors(button.image.rectTransform,new Vector2(.035f,top-.165f),new Vector2(.965f,top));
            }
            RefreshLabels();
        }
        private void RefreshLabels()
        {
            pageLabel.text=page+" / "+pageCount;
            advance.GetComponentInChildren<TMP_Text>().text=GameLocalization.Text(page<pageCount?"dlw.hud.guide_next":"dlw.dialogue.cinematic.answers");
            choiceHeading.text=GameLocalization.Text("dlw.dialogue.cinematic.choose");
        }
    }
}
