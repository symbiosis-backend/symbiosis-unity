using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace MahjongGame.Cosmic
{
    // Two stable category launchers; all entries come from the active-character server snapshot.
    [DisallowMultipleComponent]
    internal sealed class DLWActiveEffectsHudRuntime : MonoBehaviour
    {
        private const string MealArtPath="DynastyLegacy/dlw_orhan_signature_meal_container_v1";
        private const string CorrosionArtPath="DynastyLegacy/dlw_corrosion_zero_ulcer_v1";
        private const string ReputationArtPath="DynastyLegacy/UI/HudPolished/dlw_hud_reputation_v1";
        private const string Key="dlw.active_effects.";
        private const float IconSize=66f,IconGap=10f;
        private static readonly Color Positive=new Color(.25f,.92f,.51f,1),Negative=new Color(1,.26f,.24f,1),Surface=new Color(.018f,.045f,.06f,.98f);
        private readonly List<EffectEntry> visible=new List<EffectEntry>();
        private readonly List<TimeRow> timeRows=new List<TimeRow>();
        private readonly TMP_Text[] counts=new TMP_Text[2];
        private RectTransform safeArea,strip,modal,content;
        private TMP_Text empty,summary;
        private ScrollRect scroll;
        private bool selectedPositive;
        private string modalCharacter,modalSession,language,renderedSignature;
        private float nextTick,renderedWidth;
        private readonly struct EffectEntry
        {
            internal readonly DLWOnlinePlayerEffectSnapshot Effect;
            internal readonly bool Positive,Reputation;
            internal EffectEntry(DLWOnlinePlayerEffectSnapshot effect,bool positive,bool reputation){Effect=effect;Positive=positive;Reputation=reputation;}
        }
        private readonly struct TimeRow
        {
            internal readonly DLWOnlinePlayerEffectSnapshot Effect;internal readonly TMP_Text Label;
            internal TimeRow(DLWOnlinePlayerEffectSnapshot effect,TMP_Text label){Effect=effect;Label=label;}
        }
        internal static void Create(RectTransform parent)
        {
            if(parent==null || parent.GetComponentInChildren<DLWActiveEffectsHudRuntime>(true)!=null)return;
            var host=new GameObject("ActiveEffectsHUD",typeof(RectTransform)).GetComponent<RectTransform>();host.SetParent(parent,false);
            DLWMarketUi.SetAnchors(host,Vector2.zero,Vector2.one);host.gameObject.AddComponent<DLWActiveEffectsHudRuntime>().Build(parent,host);
        }
        private void Build(RectTransform parent,RectTransform root)
        {
            safeArea=parent;
            strip=new GameObject("EffectCategories",typeof(RectTransform)).GetComponent<RectTransform>();strip.SetParent(root,false);
            strip.anchorMin=strip.anchorMax=new Vector2(.5f,.5f);strip.pivot=new Vector2(.5f,1);strip.sizeDelta=new Vector2(IconSize,IconSize*2+IconGap);
            CreateCategory(true,0);CreateCategory(false,1);language=CurrentLanguage();
            DLWPlayerStatusService.Changed+=Refresh;Refresh();
        }
        private static string CurrentLanguage()=>AppSettings.I==null?"ru":AppSettings.I.Language.ToString();
        private void Update()
        {
            if(Time.unscaledTime<nextTick)return;nextTick=Time.unscaledTime+.25f;
            if(modal!=null && (modalCharacter!=DLWOnlineCharacterRosterService.ActiveCharacterId || modalSession!=ProfileService.GetCurrentSessionToken()))CloseModal();
            if(language!=CurrentLanguage()){language=CurrentLanguage();Refresh();}
            if(modal!=null && scroll!=null && Mathf.Abs(renderedWidth-scroll.viewport.rect.width)>1f)RenderList();
            double now=DLWImperialWorldClock.UtcNowSeconds;
            bool expired=false;foreach(var entry in visible)if(entry.Effect.expiresAtUnix>0 && entry.Effect.expiresAtUnix<=now){expired=true;break;}
            if(expired)Refresh();
            foreach(var row in timeRows)if(row.Label!=null)row.Label.text=Duration(row.Effect,now);
            AlignWithNavigation();
        }
        private void AlignWithNavigation()
        {
            bool anchor=DLWCharacterQuickSlotsRuntime.TryGetEffectsColumnTop(out Vector3 top);
            bool show=anchor && !DLWCharacterQuickSlotsRuntime.IsMenuOverlayOpen && !DLWGameplayModalGuard.HasVisibleModal;
            if(strip.gameObject.activeSelf!=show)strip.gameObject.SetActive(show);
            if(show)strip.localPosition=((RectTransform)strip.parent).InverseTransformPoint(top);
        }
        private void Refresh()
        {
            visible.Clear();double now=DLWImperialWorldClock.UtcNowSeconds;
            if(DLWPlayerStatusService.IsCurrentContext){AddEffects(DLWPlayerStatusService.Current.effects,false,now);AddEffects(DLWPlayerStatusService.Current.reputationEffects,true,now);}
            for(int i=0;i<2;i++)if(counts[i]!=null)counts[i].text=DLWPlayerStatusService.IsCurrentContext?Count(i==0).ToString():"-";
            if(modal!=null)
            {
                if(modalCharacter!=DLWOnlineCharacterRosterService.ActiveCharacterId || modalSession!=ProfileService.GetCurrentSessionToken())CloseModal();
                else if(renderedSignature!=ListSignature())RenderList();
            }
            AlignWithNavigation();
        }
        private int Count(bool positive){int count=0;foreach(var entry in visible)if(entry.Positive==positive)count++;return count;}
        private void AddEffects(DLWOnlinePlayerEffectSnapshot[] effects,bool reputation,double now)
        {
            if(effects==null)return;
            foreach(var effect in effects)
            {
                if(effect==null || string.IsNullOrWhiteSpace(effect.id) || effect.expiresAtUnix>0 && effect.expiresAtUnix<=now)continue;
                bool duplicate=false;foreach(var entry in visible)if(entry.Effect.id==effect.id && entry.Effect.target==effect.target){duplicate=true;break;}
                if(!duplicate && TryResolvePolarity(effect,out bool positive))visible.Add(new EffectEntry(effect,positive,reputation));
            }
        }
        private void CreateCategory(bool positive,int index)
        {
            Color accent=positive?Positive:Negative;
            var image=new GameObject(positive?"PositiveEffects":"NegativeEffects",typeof(RectTransform),typeof(Image),typeof(Button)).GetComponent<Image>();image.transform.SetParent(strip,false);
            var rect=image.rectTransform;rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);rect.pivot=new Vector2(.5f,1);rect.sizeDelta=Vector2.one*IconSize;rect.anchoredPosition=new Vector2(0,-index*(IconSize+IconGap));
            image.color=Surface;DLWPhoneHudStyle.Round(image,12,accent);
            var symbol=Label(rect,"Sign",positive?"+":"-",48,new Vector2(.05f,.10f),new Vector2(.73f,.94f));symbol.color=accent;symbol.alignment=TextAlignmentOptions.Center;
            counts[index]=Label(rect,"Count","-",24,new Vector2(.57f,.02f),new Vector2(.98f,.44f));counts[index].alignment=TextAlignmentOptions.Center;counts[index].color=accent;
            var button=image.GetComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(()=>OpenGroup(positive));DLWStationClickSound.Bind(button);
        }
        private static TMP_Text Label(Transform parent,string name,string value,float size,Vector2 min,Vector2 max)
        {
            var text=DLWObjectWindowUi.Label(parent,name,value,size,min,max);DLWCharacterSelectionMenuSkin.ApplyFont(text);
            text.enableAutoSizing=false;text.fontSize=size;text.raycastTarget=false;text.textWrappingMode=TextWrappingModes.Normal;text.overflowMode=TextOverflowModes.Overflow;return text;
        }
        private void OpenGroup(bool positive)
        {
            CloseModal();selectedPositive=positive;modalCharacter=DLWOnlineCharacterRosterService.ActiveCharacterId;modalSession=ProfileService.GetCurrentSessionToken();
            var root=safeArea.GetComponentInParent<Canvas>()?.rootCanvas.transform as RectTransform;if(root==null)root=safeArea;
            bool slums=safeArea.gameObject.scene.name=="DLW_ShadowsQuarter";
            modal=DLWObjectWindowUi.Frame(root,"ActiveEffectsList",GameLocalization.Text(Key+(positive?"positive_list":"negative_list")),CloseModal,copper:slums);
            DLWMarketUi.SetAnchors(modal,Vector2.zero,Vector2.one);modal.offsetMin=modal.offsetMax=Vector2.zero;
            var surface=modal.GetComponent<Image>();surface.raycastTarget=true;
            if(slums){DLWRadaMobileDialogue.StylePanel(surface);surface.color=Color.white;}
            var canvas=modal.gameObject.AddComponent<Canvas>();canvas.overrideSorting=true;canvas.sortingOrder=32740;modal.gameObject.AddComponent<GraphicRaycaster>();
            var heading=modal.Find("Title")?.GetComponent<TMP_Text>();if(heading!=null){DLWCharacterSelectionMenuSkin.ApplyFont(heading);heading.fontSize=48;heading.enableAutoSizing=false;}
            summary=Label(modal,"Summary","",30,new Vector2(.05f,.82f),new Vector2(.92f,.89f));summary.color=new Color(.76f,.78f,.72f);summary.richText=false;
            var viewport=new GameObject("EffectsViewport",typeof(RectTransform),typeof(Image),typeof(RectMask2D)).GetComponent<RectTransform>();viewport.SetParent(modal,false);
            DLWMarketUi.SetAnchors(viewport,new Vector2(.035f,.035f),new Vector2(.965f,.80f));viewport.GetComponent<Image>().color=Color.clear;
            content=new GameObject("EffectsContent",typeof(RectTransform),typeof(VerticalLayoutGroup),typeof(ContentSizeFitter)).GetComponent<RectTransform>();content.SetParent(viewport,false);
            content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);content.sizeDelta=Vector2.zero;
            var layout=content.GetComponent<VerticalLayoutGroup>();layout.spacing=22;layout.padding=new RectOffset(8,8,8,8);layout.childControlWidth=layout.childControlHeight=true;layout.childForceExpandWidth=true;layout.childForceExpandHeight=false;
            content.GetComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=content;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=45;
            empty=Label(viewport,"Empty","",36,new Vector2(.08f,.30f),new Vector2(.92f,.72f));empty.alignment=TextAlignmentOptions.Center;
            RenderList();AlignWithNavigation();
        }
        private string ListSignature()
        {
            var result=new StringBuilder();result.Append(language).Append(selectedPositive).Append(DLWPlayerStatusService.IsCurrentContext);
            if(DLWOnlineCharacterRosterService.TryGetActive(out var active))result.Append(active.nickname);
            foreach(var entry in visible)if(entry.Positive==selectedPositive){var e=entry.Effect;result.Append('|').Append(e.id).Append(':').Append(e.target).Append(':').Append(e.needId).Append(':').Append(e.conditionKey).Append(':').Append(e.stacks).Append(':').Append(e.maximumStacks).Append(':').Append(e.intensity).Append(':').Append(e.needValue).Append(':').Append(e.purchasePricePercent).Append(':').Append(e.questRewardPercent).Append(':').Append(e.chancePercent).Append(':').Append(e.bonusAmount).Append(':').Append(e.expiresAtUnix);}
            return result.ToString();
        }
        private void RenderList()
        {
            if(content==null)return;
            renderedWidth=scroll.viewport.rect.width;
            renderedSignature=ListSignature();
            Vector2 position=content.anchoredPosition;
            foreach(Transform child in content){child.gameObject.SetActive(false);Destroy(child.gameObject);}timeRows.Clear();
            bool known=DLWPlayerStatusService.IsCurrentContext;int count=Count(selectedPositive);
            if(modal.Find("Title")?.GetComponent<TMP_Text>() is TMP_Text heading)heading.text=GameLocalization.Text(Key+(selectedPositive?"positive_list":"negative_list"));
            summary.text=known?GameLocalization.Format(Key+"active_count",count):GameLocalization.Text(Key+"loading");
            if(DLWOnlineCharacterRosterService.TryGetActive(out var active) && !string.IsNullOrEmpty(active.nickname))summary.text=active.nickname+" · "+summary.text;
            empty.gameObject.SetActive(!known || count==0);empty.text=GameLocalization.Text(Key+(!known?"loading":selectedPositive?"empty_positive":"empty_negative"));
            foreach(var entry in visible)if(entry.Positive==selectedPositive)CreateRow(entry);
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            position.x=0;position.y=Mathf.Clamp(position.y,0,Mathf.Max(0,content.rect.height-(scroll?.viewport.rect.height??0)));content.anchoredPosition=position;
        }
        private void CreateRow(EffectEntry entry)
        {
            bool address=entry.Effect.id=="slums_residence";
            Color copper=new Color(.81f,.66f,.46f),ivory=new Color(.92f,.90f,.83f);
            Color accent=address?copper:entry.Positive?new Color(.47f,.76f,.61f):new Color(.90f,.51f,.39f);
            var card=CardSurface(content,"Effect_"+entry.Effect.id,new Color(.145f,.17f,.175f,1));
            card.gameObject.AddComponent<LayoutElement>();
            var outline=card.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.36f,.39f,.36f,.65f);outline.effectDistance=new Vector2(1,-1);
            var edge=CardSurface(card.transform,"StateAccent",accent);DLWMarketUi.SetAnchors(edge.rectTransform,Vector2.zero,new Vector2(0,1));edge.rectTransform.sizeDelta=new Vector2(4,0);

            float width=Mathf.Max(360,(scroll.viewport.rect.width>0?scroll.viewport.rect.width:modal.rect.width*.93f)-32);
            float tileWidth=width<900?140:168,left=tileWidth+52;
            float bodyWidth=width-left-28;
            var tile=CardSurface(card.transform,"PictogramTile",new Color(.095f,.115f,.12f,1));Place(tile.rectTransform,24,28,tileWidth,tileWidth);
            var icon=CardSurface(tile.transform,"Icon",Color.white);
            icon.sprite=ResolveIcon(entry.Effect.id,entry.Effect.needId)??DLWPhoneHudStyle.GetIcon("info");icon.enabled=icon.sprite!=null;icon.preserveAspect=true;
            DLWMarketUi.SetAnchors(icon.rectTransform,new Vector2(.16f,.16f),new Vector2(.84f,.84f));

            string badge=address?"badge.no_penalty":entry.Positive?"badge.positive":"badge.negative";
            var category=CardLabel(card.transform,"Category",GameLocalization.Text(Key+badge),21,accent);
            Place(category.rectTransform,left,24,bodyWidth,30);
            var title=CardLabel(card.transform,"Title",LocalizedEffectText(entry.Effect.id,"title"),42,ivory);title.fontStyle=FontStyles.Bold;
            float titleHeight=TextHeight(title,bodyWidth,54);Place(title.rectTransform,left,56,bodyWidth,titleHeight);
            string flavorKey=Key+entry.Effect.id+".flavor",flavorText=GameLocalization.Text(flavorKey);
            float sectionTop=56+titleHeight+14;
            if(flavorText!=flavorKey){
                var flavor=CardLabel(card.transform,"Flavor",flavorText,29,new Color(.75f,.78f,.73f));flavor.fontStyle=FontStyles.Italic;
                float flavorHeight=TextHeight(flavor,bodyWidth,40);Place(flavor.rectTransform,left,sectionTop,bodyWidth,flavorHeight);sectionTop+=flavorHeight+22;
            }
            bool split=bodyWidth>=640;
            float impactWidth=split?(bodyWidth-18)*.60f:bodyWidth,recoveryWidth=split?bodyWidth-impactWidth-18:bodyWidth;
            var impact=CardSurface(card.transform,"ImpactPanel",new Color(.11f,.135f,.14f,1));
            var recovery=CardSurface(card.transform,"RecoveryPanel",new Color(.11f,.135f,.14f,1));
            var impactHeading=CardLabel(impact.transform,"ImpactHeading",GameLocalization.Text(Key+"label.impact"),22,copper);impactHeading.fontStyle=FontStyles.Bold;
            var recoveryHeading=CardLabel(recovery.transform,"RecoveryHeading",GameLocalization.Text(Key+"label.recovery"),22,copper);recoveryHeading.fontStyle=FontStyles.Bold;
            var description=CardLabel(impact.transform,"Description",EffectDescription(entry.Effect),28,ivory);
            var remaining=CardLabel(recovery.transform,"Duration",Duration(entry.Effect,DLWImperialWorldClock.UtcNowSeconds),27,new Color(.82f,.85f,.77f));
            float impactHeight=TextHeight(description,impactWidth-36,38),recoveryHeight=TextHeight(remaining,recoveryWidth-36,38);
            float impactPanelHeight=split?Mathf.Max(impactHeight,recoveryHeight)+64:impactHeight+64;
            float recoveryPanelHeight=split?impactPanelHeight:recoveryHeight+64;
            float recoveryTop=split?sectionTop:sectionTop+impactPanelHeight+12;
            Place(impact.rectTransform,left,sectionTop,impactWidth,impactPanelHeight);Place(recovery.rectTransform,split?left+impactWidth+18:left,recoveryTop,recoveryWidth,recoveryPanelHeight);
            Place(impactHeading.rectTransform,18,12,impactWidth-36,30);Place(recoveryHeading.rectTransform,18,12,recoveryWidth-36,30);
            Place(description.rectTransform,18,48,impactWidth-36,impactHeight);Place(remaining.rectTransform,18,48,recoveryWidth-36,recoveryHeight);
            timeRows.Add(new TimeRow(entry.Effect,remaining));
            if(!string.IsNullOrEmpty(entry.Effect.needId) && entry.Effect.needValue>=0 && entry.Effect.needValue<=100){
                var value=CardLabel(card.transform,"NeedValue",GameLocalization.Format(Key+"meter",Mathf.RoundToInt(entry.Effect.needValue)),27,ivory);value.alignment=TextAlignmentOptions.Center;Place(value.rectTransform,24,42+tileWidth,tileWidth,38);
                var track=CardSurface(card.transform,"NeedTrack",new Color(.075f,.09f,.095f,1));Place(track.rectTransform,38,86+tileWidth,tileWidth-28,8);
                var fill=CardSurface(track.transform,"NeedFill",accent);DLWMarketUi.SetAnchors(fill.rectTransform,Vector2.zero,new Vector2(Mathf.Clamp01(entry.Effect.needValue/100f),1));
            }else{
                string targetKey=Key+"target."+(entry.Reputation?"reputation":entry.Effect.target),target=GameLocalization.Text(targetKey);
                if(target!=targetKey){var scope=CardLabel(card.transform,"Scope",target,23,new Color(.65f,.70f,.67f));scope.alignment=TextAlignmentOptions.Center;Place(scope.rectTransform,24,42+tileWidth,tileWidth,62);}
            }
            card.GetComponent<LayoutElement>().preferredHeight=Mathf.Max(300,recoveryTop+recoveryPanelHeight+26);
        }
        private static Image CardSurface(Transform parent,string name,Color color)
        {
            var image=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();image.transform.SetParent(parent,false);image.color=color;image.raycastTarget=false;return image;
        }
        private static TMP_Text CardLabel(Transform parent,string name,string text,float size,Color color)
        {
            var label=Label(parent,name,text,size,Vector2.zero,Vector2.one);label.color=color;label.richText=false;label.alignment=TextAlignmentOptions.TopLeft;return label;
        }
        private static float TextHeight(TMP_Text text,float width,float minimum)=>Mathf.Max(minimum,text.GetPreferredValues(text.text,Mathf.Max(80,width),0).y+8);
        private static void Place(RectTransform rect,float x,float top,float width,float height)
        {
            rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(x,-top);rect.sizeDelta=new Vector2(width,height);
        }
        private static string Duration(DLWOnlinePlayerEffectSnapshot effect,double now)
        {
            if(effect.expiresAtUnix>0)return GameLocalization.Format(Key+"remaining",FormatDuration(Mathf.Max(0,Mathf.CeilToInt((float)(effect.expiresAtUnix-now)))));
            if(!string.IsNullOrWhiteSpace(effect.conditionKey)){
                string condition=effect.conditionKey;
                if(effect.id=="severe_odor")condition="hygiene_severe";
                else if(effect.id=="extreme_exhaustion")condition="rest_critical";
                if(condition=="hygiene_unkempt")condition="hygiene_low";
                else if(condition=="hygiene_severe_odor")condition="hygiene_severe";
                else if(condition=="rest_fatigue_warning")condition="rest_low";
                else if(condition=="rest_extreme_exhaustion")condition="rest_critical";
                string key=Key+"condition."+condition,value=GameLocalization.Text(key);
                return value==key?GameLocalization.Text(Key+"conditional"):value;
            }
            return GameLocalization.Text(Key+"persistent");
        }
        private static string FormatDuration(int seconds)=>seconds>=3600?$"{seconds/3600}:{seconds%3600/60:00}:{seconds%60:00}":$"{seconds/60:00}:{seconds%60:00}";
        private void CloseModal()
        {
            if(modal!=null){modal.gameObject.SetActive(false);Destroy(modal.gameObject);}modal=null;content=null;empty=null;summary=null;scroll=null;timeRows.Clear();modalCharacter=modalSession=renderedSignature=null;
        }
        private void OnDestroy(){DLWPlayerStatusService.Changed-=Refresh;CloseModal();}
        private static bool TryResolvePolarity(DLWOnlinePlayerEffectSnapshot effect, out bool positive)
        {
            string category = effect.category ?? string.Empty;
            if (category.IndexOf("buff", StringComparison.OrdinalIgnoreCase) >= 0 &&
                category.IndexOf("debuff", StringComparison.OrdinalIgnoreCase) < 0 ||
                category.Equals("positive", StringComparison.OrdinalIgnoreCase))
            {
                positive = true;
                return true;
            }
            if (category.IndexOf("debuff", StringComparison.OrdinalIgnoreCase) >= 0 ||
                category.Equals("negative", StringComparison.OrdinalIgnoreCase) ||
                effect.id == DLWPlayerStatusService.CorrosionContaminationId ||
                effect.id == DLWPlayerStatusService.DirtyDealingsId)
            {
                positive = false;
                return true;
            }
            positive = false;
            return false;
        }

        private static Sprite ResolveIcon(string effectId,string needId=null)
        {
            if (effectId == DLWPlayerStatusService.OrhanScrapBonusId)
                return global::DownloadedResources.Load<Sprite>(MealArtPath);
            if (effectId == DLWPlayerStatusService.CorrosionContaminationId)
                return global::DownloadedResources.Load<Sprite>(CorrosionArtPath) ?? DLWPhoneHudStyle.GetIcon("warning");
            if (effectId == DLWPlayerStatusService.DirtyDealingsId)
                return global::DownloadedResources.Load<Sprite>(ReputationArtPath) ?? DLWPhoneHudStyle.GetIcon("reputation");
            if(effectId=="no_fixed_residence" || effectId=="slums_residence" || effectId=="settled_residence")return DLWPhoneHudStyle.GetIcon("home");
            string iconKey=needId switch {"food"=>"food","rest"=>"need-rest","hygiene"=>"need-hygiene","social"=>"users","recreation"=>"mood-happy","comfort"=>"need-comfort","safety"=>"shield","privacy"=>"need-privacy",_=>"info"};
            return DLWPhoneHudStyle.GetIcon(iconKey);
        }

        private static string EffectDescription(DLWOnlinePlayerEffectSnapshot effect)
        {
            if(effect.id=="low_mood")return GameLocalization.Format(Key+effect.id+".description",Mathf.RoundToInt(effect.needValue),Mathf.RoundToInt(100f*(1f-effect.intensity)));
            if(effect.id=="clean_appearance")return GameLocalization.Format(Key+effect.id+".description",
                Mathf.Abs(effect.purchasePricePercent).ToString("0.##",CultureInfo.InvariantCulture),
                Mathf.Max(0,effect.questRewardPercent).ToString("0.##",CultureInfo.InvariantCulture));
            if(effect.id=="well_fed" || effect.id=="well_rested" || effect.id=="socially_supported" ||
                effect.id=="inspired" || effect.id=="comfortable" || effect.id=="secure" || effect.id=="personal_space")
                return GameLocalization.Format(Key+effect.id+".description",NeedBonusText(effect));
            if(effect.id=="unkempt_appearance" || effect.id=="severe_odor")return GameLocalization.Format(Key+effect.id+".description",Mathf.Max(0,effect.purchasePricePercent));
            if (effect.id == DLWPlayerStatusService.OrhanScrapBonusId)
                return GameLocalization.Format(Key + effect.id + ".description",
                    Mathf.Max(0, effect.chancePercent), Mathf.Max(0, effect.bonusAmount));
            if (effect.id == DLWPlayerStatusService.CorrosionContaminationId)
                return GameLocalization.Format(Key + effect.id + ".description",
                    Mathf.Max(1, effect.stacks), Mathf.Max(1, effect.maximumStacks));
            if (effect.id == DLWPlayerStatusService.DirtyDealingsId)
                return GameLocalization.Format(Key + effect.id + ".description",
                    Mathf.Max(1, effect.stacks));
            return LocalizedEffectText(effect.id, "description");
        }

        private static string NeedBonusText(DLWOnlinePlayerEffectSnapshot effect,float multiplier=1f)
        {
            float need=Mathf.Clamp(effect.needValue,80f,100f);
            float percent=(1f+(need-80f)*.2f)*multiplier;
            return percent.ToString("0.##",CultureInfo.InvariantCulture);
        }

        private static string LocalizedEffectText(string id, string suffix)
        {
            string key = Key + id + "." + suffix;
            string localized = GameLocalization.Text(key);
            return localized == key ? GameLocalization.Text(Key + "unknown." + suffix) : localized;
        }

    }
}
