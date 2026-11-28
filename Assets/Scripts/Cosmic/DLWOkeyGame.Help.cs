using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWOkeyRulesCancel : MonoBehaviour, ICancelHandler
    {
        internal System.Action Close;

        public void OnCancel(BaseEventData eventData)
        {
            eventData.Use();
            Close?.Invoke();
        }
    }

    internal sealed partial class DLWOkeyGame
    {
        private TMP_Text helpText,helpControlText;
        private RectTransform helpPrimary,helpSecondary;
        private UnityEngine.GameObject helpDivider;
        private Button rulesTab,controlsTab;
        private GameObject helpPreviousSelection;
        private bool helpControlsSelected;
        private void BuildRulesDialog()
        {
            helpPreviousSelection=EventSystem.current!=null?EventSystem.current.currentSelectedGameObject:null;
            var shade=Panel(safe,"RulesModal",new Color(0,0,0,.72f),Vector2.zero,Vector2.one);
            help=shade.gameObject;
            var panel=Panel(shade.transform,"RulesCard",Color.white,new Vector2(.08f,.08f),new Vector2(.92f,.89f));
            if(!MenuV3Art(panel,"mode_card"))MenuArt(panel,"card");
            Label(panel.transform,"Title","Öz Okey",34,new Vector2(.05f,.86f),new Vector2(.72f,.97f)).color=Gold;
            var close=RulesButton(panel.transform,"Close",T("back"),CloseRules,new Vector2(.78f,.83f),new Vector2(.95f,.97f));
            rulesTab=RulesButton(panel.transform,"RulesTab",T("rules_tab"),()=>SelectRulesTab(false),new Vector2(.05f,.68f),new Vector2(.33f,.82f));
            controlsTab=RulesButton(panel.transform,"ControlsTab",T("controls_tab"),()=>SelectRulesTab(true),new Vector2(.35f,.68f),new Vector2(.63f,.82f));
            foreach(var button in new[]{close,rulesTab,controlsTab})
                button.gameObject.AddComponent<DLWOkeyRulesCancel>().Close=CloseRules;
            var content=Panel(panel.transform,"Content",Color.clear,new Vector2(.05f,.055f),new Vector2(.95f,.64f));
            helpPrimary=content.rectTransform;
            helpText=DLWObjectWindowUi.ScrollText(helpPrimary,"RuleText",25);helpText.color=Cream;
            ConfigureRulesScroll(helpPrimary);
            helpSecondary=Panel(panel.transform,"SecondColumn",Color.clear,new Vector2(.515f,.055f),new Vector2(.95f,.64f)).rectTransform;
            helpControlText=DLWObjectWindowUi.ScrollText(helpSecondary,"ControlText",25);helpControlText.color=Cream;
            ConfigureRulesScroll(helpSecondary);
            helpDivider=Panel(panel.transform,"Divider",new Color(.48f,.61f,.53f,.2f),new Vector2(.499f,.055f),new Vector2(.501f,.64f)).gameObject;
            helpDivider.GetComponent<Image>().raycastTarget=false;
            SelectRulesTab(false);
            RefreshHelpInteraction();
            close.Select();
        }
        private void RefreshHelpInteraction()
        {
            if(body!=null)
            {
                var group=body.GetComponent<CanvasGroup>();
                if(group==null)group=body.gameObject.AddComponent<CanvasGroup>();
                group.interactable=!helpOpen && !CashInventoryVisible;
            }
            if(help!=null)help.transform.SetAsLastSibling();
            if(CashInventoryVisible)cashInventoryHost.SetAsLastSibling();
        }
        private static void ConfigureRulesScroll(RectTransform host)
        {
            var scroll=host.GetComponent<ScrollRect>();
            // Reserve a fixed gutter so auto-hiding the bar never reflows the text.
            scroll.viewport.offsetMax=new Vector2(-34,-12);
            AddOkeyScrollBar(scroll);
        }
        private void SelectRulesTab(bool controls)
        {
            if(helpText==null)return;
            helpControlsSelected=controls;
            helpSecondary.gameObject.SetActive(controls);helpDivider.SetActive(controls);
            Place(helpPrimary,new Vector2(controls ? .05f : .12f,.055f),new Vector2(controls ? .485f : .88f,.64f));
            if(controls)
            {
                string bodyText=T("touch_rules");int split=bodyText.IndexOf("\n\n",System.StringComparison.Ordinal);
                helpText.text=split>=0?bodyText.Substring(0,split):bodyText;
                helpControlText.text="<b>"+T("draw_discard_heading")+"</b>\n"+(split>=0?bodyText.Substring(split+2):"");
            }
            else helpText.text=T("rules_body");
            ResetRulesScroll(helpText);if(controls)ResetRulesScroll(helpControlText);
            StyleRulesTab(rulesTab,!controls);StyleRulesTab(controlsTab,controls);
        }
        private void RefreshRulesLanguage()
        {
            if(help==null)return;
            var close=help.transform.Find("RulesCard/Close")?.GetComponentInChildren<TMP_Text>();
            if(close!=null)close.text=T("back");
            rulesTab.GetComponentInChildren<TMP_Text>().text=T("rules_tab");
            controlsTab.GetComponentInChildren<TMP_Text>().text=T("controls_tab");
            var first=helpText.GetComponentInParent<ScrollRect>();
            var second=helpControlText.GetComponentInParent<ScrollRect>();
            float firstPosition=first!=null?first.verticalNormalizedPosition:1;
            float secondPosition=second!=null?second.verticalNormalizedPosition:1;
            SelectRulesTab(helpControlsSelected);
            if(first!=null)first.verticalNormalizedPosition=firstPosition;
            if(second!=null)second.verticalNormalizedPosition=secondPosition;
        }
        private static void ResetRulesScroll(TMP_Text label)
        {
            var scroll=label.GetComponentInParent<ScrollRect>();
            if(scroll!=null){LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);scroll.verticalNormalizedPosition=1;}
        }
        private static void StyleRulesTab(Button tab,bool selectedTab)
        {
            if(tab==null)return;
            if(!MenuV3Art(tab.GetComponent<Image>(),selectedTab?"start_button":"secondary_button"))
                MenuArt(tab.GetComponent<Image>(),selectedTab?"button_gold":"button_dark");
            var caption=tab.GetComponentInChildren<TMP_Text>();
            if(caption!=null)caption.color=selectedTab?new Color(.13f,.085f,.035f):Cream;
        }
        private static Button RulesButton(Transform parent,string name,string text,UnityEngine.Events.UnityAction action,Vector2 min,Vector2 max)
        {
            var button=Button(parent,name,text,action,min,max);
            StyleRulesTab(button,false);
            ApplyMenuButtonStates(button,false);
            var caption=button.GetComponentInChildren<TMP_Text>();
            caption.fontSizeMax=30;caption.fontSizeMin=28;caption.fontStyle=FontStyles.Normal;
            caption.textWrappingMode=TextWrappingModes.NoWrap;caption.overflowMode=TextOverflowModes.Ellipsis;
            caption.rectTransform.anchorMin=Vector2.zero;caption.rectTransform.anchorMax=Vector2.one;
            caption.rectTransform.offsetMin=new Vector2(16,10);caption.rectTransform.offsetMax=new Vector2(-16,-10);
            return button;
        }
        private void CloseRules()
        {
            if(help!=null){help.SetActive(false);Destroy(help);}
            help=null;helpText=helpControlText=null;helpPrimary=helpSecondary=null;helpDivider=null;rulesTab=controlsTab=null;helpOpen=false;
            RefreshHelpInteraction();
            var previous=body!=null && helpPreviousSelection!=null && helpPreviousSelection.transform.IsChildOf(body)
                ?helpPreviousSelection.GetComponent<Selectable>():null;
            if(previous==null || !previous.IsActive() || !previous.IsInteractable())
                previous=body!=null?body.Find("Rules")?.GetComponent<Selectable>():null;
            if(previous!=null && previous.IsActive() && previous.IsInteractable())previous.Select();
            helpPreviousSelection=null;
            botAt=Time.unscaledTime+.85f;
        }
    }
}
