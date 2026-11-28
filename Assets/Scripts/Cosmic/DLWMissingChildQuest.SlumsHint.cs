using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWMissingChildQuest
    {
        internal Button NavigationTutorialButton => objectiveNavigation;
        internal void ExpandNavigationTutorialHint()
        {
            slumsHintCollapsed=false;
            if(objectiveNavigation!=null)objectiveNavigation.gameObject.SetActive(true);
        }

        private TMP_Text slumsHintCaption;
        private Button slumsHintToggle;
        private bool slumsHintCollapsed;
        private bool BuildSlumsHintSkin()
        {
            if(!slums||objectiveGroup==null)return false;
            var sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SlumsQuestJournalV01/hint-shell");
            if(sprite==null)return false;
            var shell=new GameObject("SlumsHintShell",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            shell.transform.SetParent(objectiveGroup,false);DLWMarketUi.SetAnchors(shell.rectTransform,Vector2.zero,Vector2.one);
            shell.sprite=sprite;shell.type=Image.Type.Sliced;shell.color=Color.white;shell.raycastTarget=false;
            shell.transform.SetAsFirstSibling();
            var old=objectivePlate.GetComponent<Image>();old.color=Color.clear;
            if(old.GetComponent<Outline>() is Outline outline)outline.enabled=false;
            objectivePlate.Find("GlassSurface")?.gameObject.SetActive(false);
            if(objectivePlate.GetComponent<RectMask2D>()==null)objectivePlate.gameObject.AddComponent<RectMask2D>();
            DLWMarketUi.SetAnchors(objective.rectTransform,Vector2.zero,Vector2.one);
            objective.fontSize=38;objective.enableAutoSizing=false;objective.textWrappingMode=TextWrappingModes.Normal;
            objective.overflowMode=TextOverflowModes.Masking;objective.alignment=TextAlignmentOptions.MidlineLeft;
            slumsHintCaption=DLWObjectWindowUi.Label(objectiveGroup,"SlumsHintCaption","",23,Vector2.up,Vector2.one);
            slumsHintCaption.enableAutoSizing=false;slumsHintCaption.fontSize=23;
            slumsHintCaption.textWrappingMode=TextWrappingModes.Normal;slumsHintCaption.overflowMode=TextOverflowModes.Masking;
            slumsHintCaption.alignment=TextAlignmentOptions.TopLeft;slumsHintCaption.color=new Color(.72f,.62f,.46f);
            slumsHintCaption.raycastTarget=false;
            StyleSlumsHintAction(objectiveNavigation,false,"navigation");
            var journal=objectiveGroup.Find("ExpandQuestJournal")?.GetComponent<Button>();
            StyleSlumsHintAction(journal,true,"book");
            slumsHintCaption.gameObject.SetActive(false);
            slumsHintToggle=DLWObjectActionRuntime.IconButton(objectiveGroup,"ToggleQuestHint","book",
                new Color(.86f,.76f,.58f),()=>slumsHintCollapsed=!slumsHintCollapsed);
            StyleSlumsHintAction(slumsHintToggle,true,"minimize");
            DLWWorldInteractionSelection.Selected -= CollapseSlumsHintForSelection;
            DLWWorldInteractionSelection.Selected += CollapseSlumsHintForSelection;
            return true;
        }

        private void CollapseSlumsHintForSelection(DLWWorldInteractionTarget target)
        {
            if(target==null || !isActiveAndEnabled || objectiveGroup==null ||
                !objectiveGroup.gameObject.activeInHierarchy)return;
            // Object/ship details take priority. Keep the hint folded until explicitly reopened.
            slumsHintCollapsed=true;
            LayoutSlumsQuestHint(objective.text);
        }

        private static void StyleSlumsHintAction(Button button,bool right,string icon)
        {
            if(button==null)return;
            DLWStationClickSound.Bind(button);
            var rect=(RectTransform)button.transform;
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(right?1:0,.5f);
            rect.anchoredPosition=new Vector2(right?-32:32,0);rect.sizeDelta=new Vector2(88,84);
            button.image.overrideSprite=null;
            button.image.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SlumsQuestJournalV01/button");
            button.image.type=Image.Type.Sliced;button.image.pixelsPerUnitMultiplier=1;button.image.color=Color.white;
            if(button.image.GetComponent<Outline>() is Outline outline)outline.enabled=false;
            button.transform.Find("GlassSurface")?.gameObject.SetActive(false);
            if(button.transform.Find("Icon")?.GetComponent<Image>() is Image glyph)
            {
                glyph.sprite=DLWPhoneHudStyle.GetIcon(icon,simple:true);glyph.color=new Color(.86f,.76f,.58f);
                glyph.rectTransform.sizeDelta=new Vector2(62,62);glyph.raycastTarget=false;
            }
        }

        private bool LayoutSlumsQuestHint(string target)
        {
            if(slumsHintCaption==null||objectiveGroup==null||ui==null)return false;
            // The HUD carries only the current objective; the journal owns quest titles.
            slumsHintCaption.gameObject.SetActive(false);
            bool expanded=!slumsHintCollapsed;
            objectivePlate.gameObject.SetActive(expanded);
            objectiveNavigation.gameObject.SetActive(expanded);
            var journal=objectiveGroup.Find("ExpandQuestJournal");
            if(journal!=null)journal.gameObject.SetActive(expanded);
            if(slumsHintToggle!=null)
            {
                var toggle=(RectTransform)slumsHintToggle.transform;
                toggle.anchorMin=toggle.anchorMax=toggle.pivot=new Vector2(1,.5f);
                toggle.anchoredPosition=new Vector2(-24,0);
                toggle.sizeDelta=new Vector2(72,72);
                var glyph=slumsHintToggle.transform.Find("Icon")?.GetComponent<Image>();
                if(glyph!=null)glyph.sprite=DLWPhoneHudStyle.GetIcon(expanded?"minimize":"book",simple:true);
            }
            if(!expanded)
            {
                objectiveGroup.sizeDelta=new Vector2(120,104);
                return true;
            }
            // Keep the journal and collapse controls in separate right-hand slots.
            if(journal is RectTransform journalRect)journalRect.anchoredPosition=new Vector2(-112,0);
            string body=target;
            if(FirstStepPending&&target==GameLocalization.Text("dlw.slums.quest.first_step_objective"))
                body=GameLocalization.Text("dlw.slums.quest.first_step_objective_rich");
            else if(ActiveLogisticsSeconds>0&&target==LogisticsTimer(ActiveLogisticsSeconds))
                body=GameLocalization.Text("dlw.slums.logistics.quest_target")+"  ·  "+target;
            objective.text=body;
            // Each zone owns its pixels. Buttons never participate in text preferred-size layout.
            float maxGroup=Mathf.Max(372f,Mathf.Min(ui.rect.width*.8f,ui.rect.width-32f));
            float maxText=Mathf.Max(80f,maxGroup-380f);
            float width=Mathf.Clamp(objective.GetPreferredValues(body).x,Mathf.Min(242f,maxText),maxText);
            float bodyHeight=Mathf.Ceil(objective.GetPreferredValues(body,width,0).y)+6f;
            objectiveGroup.sizeDelta=new Vector2(width+380f,Mathf.Max(116f,bodyHeight+36f));
            objectivePlate.offsetMin=new Vector2(140,18);
            objectivePlate.offsetMax=new Vector2(-240,-18);
            return true;
        }
    }
}
