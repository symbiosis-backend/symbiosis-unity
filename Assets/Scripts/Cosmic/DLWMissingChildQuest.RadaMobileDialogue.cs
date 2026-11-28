using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWMissingChildQuest
    {
        private void ApplyRadaMobileDialogue()
        {
            if(dialogue==null || truth==null || lie==null || next==null)return;
            var right=truth.transform.parent as RectTransform;
            if(right==null)return;
            var layout=right.GetComponent<DLWRadaMobileDialogue>();
            if(layout==null)layout=right.gameObject.AddComponent<DLWRadaMobileDialogue>();
            ApplyRadaQuestHub(right);
            layout.DialogueScroll=dialogueScroll;layout.QuestList=false;layout.Choices=new[]{truth,lie,next};layout.ApplyChoices();
            DLWRadaMobileDialogue.StylePanel(right.GetComponent<Image>());
            DLWRadaQuestHub.Detail(right,"ResponseDivider",new Vector2(.035f,.49f),new Vector2(.965f,.493f),new Color(.43f,.38f,.30f));
            DLWRadaQuestHub.Detail(right,"ResponseDividerAccent",new Vector2(.035f,.488f),new Vector2(.09f,.496f),new Color(.70f,.51f,.31f));
            if(speakerName!=null)
            {
                speakerName.fontSize=48;speakerName.enableAutoSizing=false;
                DLWRadaMobileDialogue.StylePanel(speakerName.GetComponentInParent<Image>(true));
            }
            if(speakerName!=null)DLWMarketUi.SetAnchors(speakerName.rectTransform,new Vector2(.04f,.27f),new Vector2(.96f,.39f));
            if(speakerRole!=null)
            {
                speakerRole.fontSize=42;speakerRole.enableAutoSizing=false;
                speakerRole.textWrappingMode=TextWrappingModes.Normal;
                speakerRole.overflowMode=TextOverflowModes.Overflow;
                DLWMarketUi.SetAnchors(speakerRole.rectTransform,new Vector2(.04f,.065f),new Vector2(.96f,.26f));
            }
            dialogue.fontSize=58;dialogue.enableAutoSizing=false;
            dialogue.color=new Color(.94f,.90f,.81f);dialogue.textWrappingMode=TextWrappingModes.Normal;
            if(portrait!=null && portrait.transform.parent.parent is RectTransform portraitArea)
                DLWMarketUi.SetAnchors(portraitArea,new Vector2(.04f,.43f),new Vector2(.96f,.97f));
            if(dialogueScroll!=null)DLWMarketUi.SetAnchors((RectTransform)dialogueScroll.transform,new Vector2(.035f,.52f),new Vector2(.965f,.94f));
            // Style the owning frame as one family; preserve its standard navigation controls.
            Transform frame=slumsContactWindow!=null?slumsContactWindow:window;
            if(frame!=null && frame.GetComponent<Image>() is Image image)DLWRadaMobileDialogue.StylePanel(image);
            if(frame!=null)
            {
                frame.Find("DialogueHeaderRail")?.gameObject.SetActive(false);
                if(frame.Find("Title")?.GetComponent<TMP_Text>() is TMP_Text title)
                {title.text=GameLocalization.Text("dlw.slums.ui.warm");title.fontSize=48;title.enableAutoSizing=false;}
                string[] names={"Back","Minimize","Close"};
                for(int i=0;i<names.Length;i++)
                {
                    var bounds=frame.Find(names[i]+"Bounds") as RectTransform;
                    if(bounds==null)continue;
                    DLWMarketUi.SetAnchors(bounds,new Vector2(.755f+i*.076f,.885f),new Vector2(.819f+i*.076f,.975f));
                    var button=bounds.GetComponentInChildren<Button>(true);if(button==null)continue;
                    button.transform.Find("GlassSurface")?.gameObject.SetActive(false);
                    button.image.overrideSprite=null;button.image.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SlumsQuestJournalV01/button");
                    button.image.type=Image.Type.Sliced;button.image.color=Color.white;
                    DLWRadaMobileDialogue.StyleButton(button,true);
                }
            }
            right.Find("ResponseDivider")?.gameObject.SetActive(false);
            right.Find("ResponseDividerAccent")?.gameObject.SetActive(false);
            right.GetComponent<DLWRadaQuestHub>()?.LayoutFrame();
            layout.ApplyChoices();
        }
    }

    internal sealed class DLWRadaMobileDialogue : MonoBehaviour
    {
        internal Button[] Choices;
        internal bool QuestList;
        internal ScrollRect DialogueScroll;
        internal static void StyleButton(Button button,bool header=false)
        {
            if(button==null)return;
            button.transform.Find("GlassSurface")?.gameObject.SetActive(false);
            var image=button.image;
            image.overrideSprite=null;image.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SlumsQuestJournalV01/button");
            image.type=Image.Type.Sliced;image.pixelsPerUnitMultiplier=1f;image.preserveAspect=false;
            image.color=header?Color.white:new Color(.93f,.89f,.82f);
            foreach(var effect in button.GetComponents<Shadow>())effect.enabled=false;
            button.transition=Selectable.Transition.ColorTint;
            var colors=button.colors;colors.normalColor=Color.white;colors.selectedColor=Color.white;
            colors.highlightedColor=new Color(1.1f,1.07f,1.02f);colors.pressedColor=new Color(.79f,.73f,.65f);
            button.colors=colors;
            if(!header)
            {
                var label=button.GetComponentInChildren<TMP_Text>();
                if(label!=null)
                {
                    DLWMarketUi.SetAnchors(label.rectTransform,Vector2.zero,Vector2.one);
                    label.fontSize=48;label.enableAutoSizing=false;label.fontStyle=FontStyles.Normal;
                    label.alignment=TextAlignmentOptions.MidlineLeft;label.margin=new Vector4(24,8,124,8);
                    label.textWrappingMode=TextWrappingModes.Normal;label.color=new Color(.94f,.89f,.79f);
                }
            }
        }
        internal static void StylePanel(Image image)
        {
            if(image==null)return;
            image.transform.Find("GlassSurface")?.gameObject.SetActive(false);
            image.transform.Find("StationBackdrop")?.gameObject.SetActive(false);
            image.overrideSprite=null;image.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SlumsQuestJournalV01/panel");
            image.type=Image.Type.Sliced;image.color=Color.white;image.pixelsPerUnitMultiplier=1;
            foreach(var effect in image.GetComponents<Shadow>())effect.enabled=false;
        }
        internal void ShowQuestList()
        {
            QuestList=true;
            foreach(string name in new[]{"ResponseDivider","ResponseDividerAccent"})
                transform.Find(name)?.gameObject.SetActive(false);
            ApplyChoices();
        }
        internal void ApplyChoices()
        {
            // The adaptive reading area can cross the old fixed separator position.
            transform.Find("ResponseDivider")?.gameObject.SetActive(false);
            transform.Find("ResponseDividerAccent")?.gameObject.SetActive(false);
            if(Choices==null)return;
            int count=0;foreach(var choice in Choices)if(choice!=null && choice.gameObject.activeSelf)count++;
            bool onlyBack=false;
            if(count==1 && !QuestList)
                foreach(var choice in Choices)
                {
                    if(choice==null || !choice.gameObject.activeSelf)continue;
                    var caption=choice.GetComponentInChildren<TMP_Text>(true);
                    onlyBack=caption!=null && caption.text==GameLocalization.Text("dlw.slums.ui.back");
                }
            if(DialogueScroll!=null && !QuestList)
                DLWMarketUi.SetAnchors((RectTransform)DialogueScroll.transform,new Vector2(.035f,onlyBack ? .28f : .52f),new Vector2(.965f,.94f));
            if(onlyBack)
            {
                if(transform.Find("ResponseDivider") is RectTransform seam)
                    DLWMarketUi.SetAnchors(seam,new Vector2(.035f,.25f),new Vector2(.965f,.253f));
                if(transform.Find("ResponseDividerAccent") is RectTransform accent)
                    DLWMarketUi.SetAnchors(accent,new Vector2(.035f,.248f),new Vector2(.09f,.256f));
            }
            float height=onlyBack ? .16f : Mathf.Min(.19f,(.445f-.025f*Mathf.Max(0,count-1))/Mathf.Max(1,count));
            int row=0;
            for(int i=0;i<Choices.Length;i++)
            {
                var button=Choices[i];if(button==null || !button.gameObject.activeSelf)continue;
                float top=(QuestList ? .94f : onlyBack ? .21f : .465f)-row++*(height+.025f);
                DLWMarketUi.SetAnchors(button.image.rectTransform,new Vector2(.035f,top-height),new Vector2(.965f,top));
                button.transform.Find("GlassSurface")?.gameObject.SetActive(false);
                button.image.overrideSprite=null;button.image.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SlumsQuestJournalV01/button");
                button.image.type=Image.Type.Sliced;button.image.color=new Color(.93f,.89f,.82f);
                foreach(var effect in button.GetComponents<Shadow>())effect.enabled=false;
                StyleButton(button);
                var contour=button.transform.Find("StationDialogueQuestContour")?.GetComponent<Image>();
                if(contour!=null)
                {
                    contour.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SlumsDialogueEdgeTabsV01/quest-contour-v03");
                    contour.overrideSprite=null;contour.type=Image.Type.Sliced;
                    contour.rectTransform.anchorMin=Vector2.zero;contour.rectTransform.anchorMax=Vector2.one;
                    contour.rectTransform.offsetMin=new Vector2(-3,-3);contour.rectTransform.offsetMax=new Vector2(3,3);
                    contour.preserveAspect=false;contour.pixelsPerUnitMultiplier=1f;
                    contour.transform.SetAsLastSibling();
                }
                TMP_Text label=null;
                foreach(var text in button.GetComponentsInChildren<TMP_Text>(true))
                    if(text.name!="AnswerMarker"){label=text;break;}
                if(label!=null)
                {
                    DLWMarketUi.SetAnchors(label.rectTransform,Vector2.zero,Vector2.one);
                    label.margin=new Vector4(24,8,124,8);label.fontSize=48;label.enableAutoSizing=false;
                    label.fontStyle=FontStyles.Normal;label.alignment=TextAlignmentOptions.MidlineLeft;
                    label.textWrappingMode=TextWrappingModes.Normal;label.color=new Color(.94f,.89f,.79f);
                }
                bool hasExplicit=button.transform.Find("AnswerMarker")?.gameObject.activeSelf==true;
                foreach(string markerName in new[]{"AnswerMarker","ActiveQuestRight","AvailableQuestRight","ActiveQuestLeft","AvailableQuestLeft"})
                {
                    var marker=button.transform.Find(markerName) as RectTransform;if(marker==null)continue;
                    marker.anchorMin=marker.anchorMax=marker.pivot=new Vector2(1,.5f);
                    marker.anchoredPosition=new Vector2(-62,0);marker.sizeDelta=new Vector2(86,86);
                    if(marker.Find("ExclamationIcon") is RectTransform icon)icon.sizeDelta=new Vector2(78,78);
                    if(markerName!="AnswerMarker")
                    {
                        var group=marker.GetComponent<CanvasGroup>();if(group==null)group=marker.gameObject.AddComponent<CanvasGroup>();
                        group.alpha=hasExplicit?0:1;group.blocksRaycasts=false;
                    }
                    if(marker.GetComponent<TMP_Text>() is TMP_Text glyph)
                    {
                        glyph.fontSize=72;glyph.enableAutoSizing=false;glyph.alignment=TextAlignmentOptions.Center;
                        if(markerName=="AnswerMarker" && glyph.text=="?" && glyph.color.b>glyph.color.r+.15f && marker.Find("ExclamationIcon")?.gameObject.activeSelf!=true)
                        {glyph.text="›";glyph.color=new Color(.82f,.75f,.62f);}
                    }
                }
            }

        }
    }
}
