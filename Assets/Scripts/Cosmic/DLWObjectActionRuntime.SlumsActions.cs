using System;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWObjectActionRuntime
    {
        private Button slumsExpand;
        private bool slumsActionsExpanded;

        private void LayoutSlumsStationActions()
        {
            if(slumsExpand!=null)slumsExpand.gameObject.SetActive(false);
            slumsActionsExpanded=DLWStationSelectionCoordinator.IsSelected(resolveTarget?.Invoke());
            bool allow = DLWSpyContracts.AllowsObjectAction(resolveTarget?.Invoke());
            bool hasQuest = false;
            bool activeQuest=false,availableQuest=false,unreadMail=false;
            foreach(var slot in actions)
            {
                if(!allow || (slot.Visible!=null && !slot.Visible()))continue;
                string source=slot.Source!=null?slot.Source.name:"";
                activeQuest|=source=="ActiveObjectQuests";
                availableQuest|=source=="AvailableObjectQuests";
                unreadMail|=source=="UnreadLetters";
            }
            int count = 0;
            foreach(var slot in actions)
            {
                bool eligible = allow && SelectionAllows(slot);
                string source=slot.Source!=null?slot.Source.name:"";
                // One quest-list entry; active takes priority, available offers stay inside the list.
                if(source=="AvailableObjectQuests" && activeQuest)eligible=false;
                // Unread mail is the mail shortcut's notification state, not another quest button.
                if(source=="MailShortcut" && unreadMail)eligible=false;
                bool mailNotice=source=="UnreadLetters";
                string icon=mailNotice?"postal-envelope":slot.IconKey;
                bool quest = eligible && !mailNotice && (icon == "quest-available" || icon == "quest-active");
                hasQuest |= quest;
                slot.Proxy.gameObject.SetActive(eligible);
                ApplySlumsStationIcon(slot.Proxy,icon,quest);
                SlumsActionNotice(slot.Proxy,eligible && (mailNotice || (source=="ActiveObjectQuests" && availableQuest)));
                if(eligible) count++;
            }
            info.gameObject.SetActive(true);
            ApplySlumsStationIcon(info,"info",false);
            count++;
            row.sizeDelta = new Vector2(count*88+(count-1)*16,88);
            int index=0;
            foreach(var slot in actions)if(slot.Proxy.gameObject.activeSelf)PositionButton(slot.Proxy,index++,count);
            PositionButton(info,index,count);
        }

        private static void SlumsActionNotice(Button button,bool visible)
        {
            var dot=button.transform.Find("StationActionNotice")?.GetComponent<Image>();
            if(dot==null && visible)
            {
                dot=new GameObject("StationActionNotice",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                dot.transform.SetParent(button.transform,false);dot.raycastTarget=false;
                dot.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SlumsDialogueEdgeTabsV01/quest-dot");
                dot.color=new Color(1f,.72f,.29f);
                dot.rectTransform.anchorMin=dot.rectTransform.anchorMax=new Vector2(1,1);
                dot.rectTransform.anchoredPosition=new Vector2(-12,-12);dot.rectTransform.sizeDelta=new Vector2(18,18);
            }
            if(dot!=null)dot.gameObject.SetActive(visible);
        }
        private void TryStartFirstHiveActionLesson(RectTransform target)
        {
            if(target==null || target.name!="SlumsHive01" || !UsesSlumsInformation(target) ||
                !DLWMissingChildQuest.FirstStepPending || !DLWCollapsibleHudColumns.FirstNavigationLessonCompleted ||
                DLWQuestNavigationLesson.ActiveOverlay!=null || DLWGameplayModalGuard.HasVisibleModal) return;
            var dock=target.GetComponent<DLWStationEntryRuntime>();
            if(dock!=null && (dock.Busy || dock.Docked))return;
            Button button=null;string key="dlw.hud.guide_enter_station";
            foreach(var slot in actions)
                if(slot.IconKey=="enter" && slot.Proxy.gameObject.activeInHierarchy && slot.Proxy.interactable)
                {button=slot.Proxy;break;}
            if(button!=null && button.gameObject.activeInHierarchy && button.interactable)
                DLWQuestNavigationLesson.Show(uiRoot,button,null,key,persist:false);
        }

        private static void ApplySlumsStationIcon(Button button,string key,bool quest)
        {
            string art=key switch
            {
                "enter" => "enter", "expand" => "expand", "collapse" => "collapse",
                "quest-available" => "quest-available", "quest-active" => "quest-active",
                "need-privacy" => "housing", "info" => "info",
                "work-available" => "work", "work" => "work", "spy-work" => "work",
                "wrench" => "workshop", "repair-station" => "workshop",
                "postal-envelope" => "mail", _ => null
            };
            if(art==null)return; // Preserve real glyphs for services outside this authored set.
            var skin=button.GetComponent<DLWSlumsStationActionSkin>();
            if(skin==null)skin=button.gameObject.AddComponent<DLWSlumsStationActionSkin>();
            skin.Apply(button,art,quest);
        }
    }

    internal sealed class DLWSlumsStationActionSkin : MonoBehaviour
    {
        private string currentArt;
        private Image[] edges;
        private bool highlighted;

        internal void Apply(Button button,string art,bool quest)
        {
            highlighted=quest;
            if(currentArt!=art)
            {
                var sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SlumsStationActionsV01/"+art);
                if(sprite==null)return;
                currentArt=art;
                button.transform.Find("GlassSurface")?.gameObject.SetActive(false);
                button.transform.Find("Icon")?.gameObject.SetActive(false);
                button.image.overrideSprite=null;button.image.sprite=sprite;
                button.image.type=Image.Type.Simple;button.image.preserveAspect=true;
                button.image.color=Color.white;
                if(button.GetComponent<Outline>() is Outline outline)outline.enabled=false;
                button.transition=Selectable.Transition.ColorTint;
                ColorBlock colors=button.colors;
                colors.normalColor=Color.white;colors.highlightedColor=new Color(1,.95f,.82f);
                colors.pressedColor=new Color(.65f,.59f,.49f);colors.disabledColor=new Color(.4f,.4f,.4f,.7f);
                button.colors=colors;
            }
            if(quest && edges==null)
            {
                edges=new Image[1];
                var edge=new GameObject("QuestYellowFullPerimeter",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                edge.transform.SetParent(transform,false);edge.raycastTarget=false;edges[0]=edge;
                edge.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/FirstHiveTutorialV01/navigation-button-contour");
                edge.type=Image.Type.Sliced;
                edge.rectTransform.anchorMin=Vector2.zero;edge.rectTransform.anchorMax=Vector2.one;
                edge.rectTransform.offsetMin=new Vector2(-4,-4);edge.rectTransform.offsetMax=new Vector2(4,4);
            }
            if(edges!=null)foreach(var edge in edges)edge.enabled=quest;
        }

        private void Update()
        {
            if(!highlighted || edges==null)return;
            var color=new Color(1f,.81f,.18f,.72f+.28f*(.5f+.5f*Mathf.Sin(Time.unscaledTime*4f)));
            foreach(var edge in edges)edge.color=color;
        }
    }
}
