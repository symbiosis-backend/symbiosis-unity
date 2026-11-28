using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using Layout=MahjongGame.Cosmic.DLWOkeyMenuGeometry;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWOkeyScrollbar : Scrollbar
    {
        internal bool PointerHeld { get; private set; }

        public override void OnPointerDown(PointerEventData eventData)
        {
            base.OnPointerDown(eventData);
            if(eventData.button==PointerEventData.InputButton.Left && IsInteractable())PointerHeld=true;
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            base.OnPointerUp(eventData);
            if(eventData.button==PointerEventData.InputButton.Left)PointerHeld=false;
        }

        protected override void OnDisable()
        {
            PointerHeld=false;
            base.OnDisable();
        }

        private void OnApplicationFocus(bool focused)
        {
            if(!focused)ReleasePointer();
        }

        private void OnApplicationPause(bool paused)
        {
            if(paused)ReleasePointer();
        }

        private void ReleasePointer()
        {
            if(!PointerHeld)return;
            OnPointerUp(new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left});
        }
    }

    internal sealed class DLWOkeyButtonFocus : MonoBehaviour, ISelectHandler, IDeselectHandler
    {
        internal Outline Ring;
        public void OnSelect(BaseEventData eventData) => Ring.enabled=true;
        public void OnDeselect(BaseEventData eventData) => Ring.enabled=false;
        private void OnDisable(){if(Ring!=null)Ring.enabled=false;}
    }

    internal sealed partial class DLWOkeyGame
    {
        private TMP_Text editorMeterLabel;
        private bool menuLanguageDirty;
        private void OnEnable(){AppSettings.OnLanguageChanged+=OnOkeyLanguageChanged;DLWImperialCurrencyService.CurrencyChanged+=OnOkeyCurrencyChanged;}
        private void OnDisable(){AppSettings.OnLanguageChanged-=OnOkeyLanguageChanged;DLWImperialCurrencyService.CurrencyChanged-=OnOkeyCurrencyChanged;}
        private void OnOkeyLanguageChanged(GameLanguage language){menuLanguageDirty=true;}
        private void RefreshMenuLanguage()
        {
            if(!menuLanguageDirty || body==null)return;
            menuLanguageDirty=false;
            bool noticeVisible=body.Find("PaymentNotice")!=null;
            // Rebuild presentation only: never enter ShowLobby/ShowTables, which read
            // wallet/list state, or start/retry an entry command on a language event.
            if(rules==null && !OnlineMatch)
            {
                var selected=UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject;
                string selectionPath=MenuSelectionPath(selected);
                string helpReturnPath=MenuSelectionPath(helpPreviousSelection);
                if(onlinePage)RenderTables();
                else
                {
                    ResetPage();
                    if(mainMenuPage)BuildMainMenu();else BuildModeMenu();
                }
                if(noticeVisible && paymentNoticeKey!=null)PaymentNotice(paymentNoticeKey,paymentNoticeError,false);
                if(helpReturnPath!=null)helpPreviousSelection=body.Find(helpReturnPath)?.gameObject;
                var replacement=selectionPath!=null?body.Find(selectionPath)?.GetComponent<Selectable>():null;
                if(replacement!=null && replacement.IsActive() && replacement.IsInteractable())replacement.Select();
            }
            RefreshRulesLanguage();
        }
        private string MenuSelectionPath(GameObject selected)
        {
            if(body==null || selected==null || !selected.transform.IsChildOf(body))return null;
            string path=selected.name;
            for(var parent=selected.transform.parent;parent!=null && parent!=body;parent=parent.parent)
                path=parent.name+"/"+path;
            return path;
        }
        private static void AddOkeyScrollBar(ScrollRect scroll)
        {
            if(scroll==null || scroll.verticalScrollbar!=null)return;
            var track=Panel(scroll.transform,"ScrollBar",Color.clear,Vector2.right,Vector2.one);
            track.rectTransform.offsetMin=new Vector2(-30,12);track.rectTransform.offsetMax=new Vector2(-2,-12);
            var line=Panel(track.transform,"Track",new Color(.70f,.60f,.36f,.22f),new Vector2(.4f,0),new Vector2(.6f,1));line.raycastTarget=false;
            var handle=Panel(track.transform,"Handle",Color.clear,Vector2.zero,Vector2.one);
            var thumb=Panel(handle.transform,"Thumb",new Color(.83f,.68f,.39f),new Vector2(.4f,0),new Vector2(.6f,1));thumb.raycastTarget=false;
            var bar=track.gameObject.AddComponent<DLWOkeyScrollbar>();
            bar.handleRect=handle.rectTransform;bar.targetGraphic=thumb;bar.direction=Scrollbar.Direction.BottomToTop;
            bar.navigation=new Navigation{mode=Navigation.Mode.None};
            scroll.verticalScrollbar=bar;scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
        }
        private sealed class MenuControlState
        {
            internal Button Control;
            internal TMP_Text Caption;
            internal string IdleText,BusyKey;
            internal bool SoloEntry;
        }
        private readonly List<MenuControlState> menuControls=new List<MenuControlState>(4);
        private static readonly Color Cream=new Color(.96f,.92f,.81f);
        private static readonly Color Muted=new Color(.66f,.75f,.68f);
        private static bool MenuArt(Image image,string name,bool preserve=false)
        {
            var sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/OzOkey/MenuV2/"+name);
            if(sprite==null)return false;
            image.sprite=sprite;image.material=null;image.color=Color.white;image.preserveAspect=preserve;
            image.type=preserve?Image.Type.Simple:Image.Type.Sliced;return true;
        }
        private static bool MenuV3Art(Image image,string name,bool preserve=false)
        {
            var sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/OzOkey/MenuV6/"+name);
            if(sprite==null)sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/OzOkey/MenuV3/"+name);
            if(sprite==null)return false;
            image.sprite=sprite;image.material=null;image.color=Color.white;image.preserveAspect=preserve;
            image.type=preserve || name=="menu_background"?Image.Type.Simple:Image.Type.Sliced;return true;
        }
        private static Vector2 MenuMin(Layout.Box box)=>new Vector2(box.Left,box.Bottom);
        private static Vector2 MenuMax(Layout.Box box)=>new Vector2(box.Right,box.Top);
        private TMP_Text MenuLabel(string name,string text,int size,Layout.Box box,bool center=false)
            =>Label(body,name,text,size,MenuMin(box),MenuMax(box),center);
        private Image MenuPanel(string name,Color color,Layout.Box box)
            =>Panel(body,name,color,MenuMin(box),MenuMax(box));
        private void BuildMenuShell()
        {
            menuControls.Clear();
            editorMeterLabel=null;
            var background=Panel(body,"MenuBackground",Color.white,Vector2.zero,Vector2.one);
            if(!MenuV3Art(background,"menu_background"))MenuArt(background,"background");
            background.raycastTarget=false;
            var venue=MenuLabel("Venue",T("venue"),21,Layout.Venue);venue.color=Gold;
            venue.textWrappingMode=TextWrappingModes.NoWrap;venue.overflowMode=TextOverflowModes.Ellipsis;
            MenuLabel("Edition",T("menu_room"),16,Layout.Edition).color=Muted;
            MenuPanel("HeaderLine",new Color(.75f,.56f,.28f,.22f),Layout.HeaderLine).raycastTarget=false;
            MenuSecondary("Rules",T("rules"),ShowRules,Layout.Rules);
            var exit=MenuSecondary("Exit",T(mainMenuPage?"exit":"main_menu"),Exit,Layout.Exit);
            exit.interactable=!paymentBusy && !requestBusy && pendingRequest==null;
            ShowWallet();
        }
        private Button MenuPrimary(Transform parent,string name,string text,UnityAction action,Vector2 min,Vector2 max,bool arrow=false,string busyKey="working",bool soloEntry=false)
        {
            var button=Button(parent,name,text,action,min,max,true);
            MenuV3Art(button.GetComponent<Image>(),"start_button");
            var caption=button.GetComponentInChildren<TMP_Text>();
            caption.fontSizeMax=parent==body?36:34;caption.fontSizeMin=30;caption.fontStyle=FontStyles.Normal;
            caption.textWrappingMode=TextWrappingModes.NoWrap;caption.overflowMode=TextOverflowModes.Ellipsis;
            caption.color=new Color(.14f,.075f,.025f);
            caption.rectTransform.anchorMin=Vector2.zero;caption.rectTransform.anchorMax=Vector2.one;
            caption.rectTransform.offsetMin=new Vector2(24,14);caption.rectTransform.offsetMax=new Vector2(arrow?-72:-24,-14);
            if(arrow)Label(button.transform,"Arrow","›",34,new Vector2(.88f,.15f),new Vector2(.97f,.85f),true).color=caption.color;
            ApplyMenuButtonStates(button,true);
            RegisterMenuControl(button,text,busyKey,soloEntry);
            return button;
        }
        private Button MenuSecondary(string name,string text,UnityAction action,Layout.Box box)
        {
            var button=Button(body,name,text,action,MenuMin(box),MenuMax(box));
            bool themed=MenuV3Art(button.GetComponent<Image>(),"secondary_button");
            if(!themed)TableArt(button.GetComponent<Image>(),"nameplate");
            var label=button.GetComponentInChildren<TMP_Text>();
            label.fontSizeMax=28;label.fontSizeMin=24;label.fontStyle=FontStyles.Normal;label.color=themed?Cream:new Color(.20f,.105f,.04f);
            label.textWrappingMode=TextWrappingModes.NoWrap;label.overflowMode=TextOverflowModes.Ellipsis;
            label.rectTransform.anchorMin=Vector2.zero;label.rectTransform.anchorMax=Vector2.one;
            label.rectTransform.offsetMin=new Vector2(16,12);label.rectTransform.offsetMax=new Vector2(-16,-12);
            ApplyMenuButtonStates(button,false);
            if(name!="Rules")RegisterMenuControl(button,text,null,false);
            return button;
        }
        private Button LobbyButton(Transform parent,string name,string text,UnityAction action,Vector2 min,Vector2 max,bool primary=false)
        {
            var button=Button(parent,name,text,action,min,max,primary);
            MenuV3Art(button.GetComponent<Image>(),primary?"start_button":"secondary_button");
            var caption=button.GetComponentInChildren<TMP_Text>();
            caption.fontStyle=FontStyles.Normal;caption.fontSizeMax=28;caption.fontSizeMin=24;
            caption.color=primary?new Color(.14f,.075f,.025f):Cream;
            caption.textWrappingMode=TextWrappingModes.NoWrap;caption.overflowMode=TextOverflowModes.Ellipsis;
            caption.rectTransform.anchorMin=Vector2.zero;caption.rectTransform.anchorMax=Vector2.one;
            caption.rectTransform.offsetMin=new Vector2(16,10);caption.rectTransform.offsetMax=new Vector2(-16,-10);
            ApplyMenuButtonStates(button,primary);
            return button;
        }
        private static void ApplyMenuButtonStates(Button button,bool primary)
        {
            var colors=button.colors;
            colors.highlightedColor=primary?new Color(.96f,.91f,.77f):new Color(1f,1f,.82f);
            colors.selectedColor=primary?new Color(1f,.89f,.66f):new Color(1f,.92f,.68f);
            colors.pressedColor=primary?new Color(.86f,.83f,.74f):new Color(.72f,.78f,.72f);
            colors.disabledColor=new Color(.72f,.72f,.68f,1f);
            button.colors=colors;
            var ring=button.gameObject.AddComponent<Outline>();
            ring.effectColor=new Color(1f,.87f,.58f,.95f);
            ring.effectDistance=new Vector2(3f,3f);
            ring.enabled=false;
            button.gameObject.AddComponent<DLWOkeyButtonFocus>().Ring=ring;
        }
        private void RegisterMenuControl(Button button,string idleText,string busyKey,bool soloEntry)
        {
            var state=new MenuControlState{Control=button,Caption=button.GetComponentInChildren<TMP_Text>(),IdleText=idleText,BusyKey=busyKey,SoloEntry=soloEntry};
            menuControls.Add(state);RefreshMenuControl(state);
        }
        private void RefreshMenuControl(MenuControlState state)
        {
            if(state.Control==null || state.Caption==null)return;
            bool busy=paymentBusy || requestBusy || pendingRequest!=null;
            bool enabled=!busy;
            string caption=(paymentBusy || requestBusy) && state.BusyKey!=null?T(state.BusyKey):state.IdleText;
            if(state.SoloEntry)
            {
                var entry=DLWOkeyEntryMenu.Resolve(busy,walletLoading,!string.IsNullOrEmpty(soloCommand),walletKnown,walletSolars,entryCost);
                enabled=entry==DLWOkeyEntryMenuState.Ready || entry==DLWOkeyEntryMenuState.Retry;
                if(entry!=DLWOkeyEntryMenuState.Ready)
                    caption=T(entry==DLWOkeyEntryMenuState.Busy?"starting_round":entry==DLWOkeyEntryMenuState.Loading?"wallet_loading":entry==DLWOkeyEntryMenuState.Retry?"retry_start":"funds_short");
            }
            if(state.Control.interactable!=enabled)state.Control.interactable=enabled;
            if(state.Caption.text!=caption)state.Caption.text=caption;
        }
        private void RefreshMenuControls()
        {
            foreach(var state in menuControls)RefreshMenuControl(state);
            if(menuWalletAction!=null)menuWalletAction.interactable=!walletLoading && !paymentBusy && !requestBusy;
        }
        private void BuildMainMenu()
        {
            var actionPanel=MenuPanel("ActionPanel",Color.white,Layout.MainActionPanel);actionPanel.raycastTarget=false;
            if(!MenuV3Art(actionPanel,"mode_card"))actionPanel.color=new Color(.025f,.10f,.075f,.94f);
            var hero=MenuPanel("MenuHero",Color.white,Layout.MainHero);
            if(!MenuV3Art(hero,"hero_777",true))
            {
                hero.color=Color.clear;int[] faces={6,19,32};
                for(int i=0;i<faces.Length;i++)Face(hero.transform,faces[i],new Vector2(.12f+i*.25f,.22f),new Vector2(.36f+i*.25f,.80f)).raycastTarget=false;
            }
            hero.raycastTarget=false;
            var logo=MenuPanel("LogoArtwork",Color.white,Layout.MainLogo);logo.raycastTarget=false;
            if(!MenuV3Art(logo,"logo_mark",true))
            {
                logo.color=Color.clear;
                var fallback=MenuLabel("Logo","Öz Okey",84,Layout.MainLogo,true);fallback.color=Gold;fallback.fontSizeMin=68;
                fallback.textWrappingMode=TextWrappingModes.NoWrap;
            }
            var subtitle=MenuLabel("Subtitle",T("menu_heading"),40,Layout.MainSubtitle);subtitle.fontSizeMin=32;subtitle.color=Gold;
            var description=MenuLabel("Description",T("menu_description"),24,Layout.MainDescription);description.fontSizeMin=22;description.color=Cream;
            var equipment=MenuLabel("Equipment",T("equipment"),22,Layout.MainEquipment);equipment.fontSizeMin=20;equipment.color=Muted;
            MenuPrimary(body,"Begin",T("begin"),ShowModeSelection,MenuMin(Layout.MainStart),MenuMax(Layout.MainStart),true);
            var hint=MenuLabel("ModeHint",T("menu_mode_hint"),24,Layout.MainModeHint,true);hint.fontSizeMin=20;hint.color=Cream;
            var price=MenuLabel("PriceHint",L("entry_hint",entryCost),22,Layout.MainCostHint);price.fontSizeMin=20;price.color=Gold;
            var heroCaption=MenuLabel("HeroCaption",T("menu_hero_caption"),22,Layout.MainHeroCaption,true);heroCaption.fontSizeMin=20;heroCaption.color=Muted;
            BuildBenefitsFooter();
        }
        private void BuildModeMenu()
        {
            MenuLabel("PageTitle",T("choose_mode"),38,Layout.ModesTitle).color=Gold;
            MenuLabel("PageSubtitle",T("mode_subtitle"),23,Layout.ModesSubtitle).color=Cream;
            ModeCard(true,MenuMin(Layout.ModesSolo),MenuMax(Layout.ModesSolo));
            ModeCard(false,MenuMin(Layout.ModesTable),MenuMax(Layout.ModesTable));
            BuildBenefitsFooter();
        }
        private void ModeCard(bool solo,Vector2 min,Vector2 max)
        {
            var card=Panel(body,solo?"SoloMode":"OnlineMode",new Color(.045f,.12f,.09f),min,max);
            if(!MenuV3Art(card,"mode_card"))MenuArt(card,"card");
            var title=Label(card.transform,"Title",T(solo?"solo":"tables"),32,MenuMin(Layout.CardTitle),MenuMax(Layout.CardTitle));title.color=Gold;
            title.textWrappingMode=TextWrappingModes.NoWrap;title.overflowMode=TextOverflowModes.Ellipsis;
            var description=Label(card.transform,"Description",T(solo?"solo_description":"online_description"),24,MenuMin(Layout.CardDescription),MenuMax(Layout.CardDescription));
            description.fontSizeMin=20;
            description.color=Cream;
            var terms=Panel(card.transform,"TermsField",new Color(.015f,.055f,.042f,.60f),new Vector2(.05f,.31f),new Vector2(.95f,.50f));terms.raycastTarget=false;
            var icon=Panel(card.transform,"Currency",Color.white,MenuMin(Layout.CardIcon),MenuMax(Layout.CardIcon));
            icon.sprite=global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath);icon.preserveAspect=true;icon.raycastTarget=false;icon.enabled=icon.sprite!=null;
            Label(card.transform,"Entry",L(solo?"solo_cost":"table_stake",entryCost),26,MenuMin(Layout.CardEntry),MenuMax(Layout.CardEntry)).color=Gold;
            if(!solo)
            {
                var divider=Panel(terms.transform,"Divider",new Color(.72f,.56f,.32f,.4f),new Vector2(.655f,.20f),new Vector2(.658f,.80f));
                divider.raycastTarget=false;
                Label(card.transform,"Pot",L("mode_pot",entryCost*4),26,MenuMin(Layout.CardPot),MenuMax(Layout.CardPot),true).color=Gold;
            }
            MenuPrimary(card.transform,"Choose",T(solo?"start_round":"choose_table"),
                ()=>{if(solo){if(!walletLoading || !string.IsNullOrEmpty(soloCommand))StartPaidRound();}else ShowTables();},MenuMin(Layout.CardAction),MenuMax(Layout.CardAction),!solo,solo?"starting_round":"working",solo);
        }
        private void BuildBenefitsFooter()
        {
            MenuPanel("FooterLine",new Color(.65f,.49f,.25f,.28f),Layout.FooterLine).raycastTarget=false;
            var benefits=MenuLabel("Benefits",T("active_benefits"),20,Layout.FooterBenefits,true);benefits.fontSizeMin=18;benefits.color=Muted;
            if(localPlaytest)MenuLabel("TestNotice",T("editor_notice"),14,Layout.FooterTest,true).color=Muted;
        }
    }
}
