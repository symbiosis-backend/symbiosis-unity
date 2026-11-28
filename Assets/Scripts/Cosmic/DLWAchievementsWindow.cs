using System;
using System.Collections;
using MahjongGame.Networking;
using UnityEngine.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Presentation shell only: achievements are not inferred from local quest completion.
    internal sealed class DLWAchievementsWindow : MonoBehaviour
    {
        private TMP_Text title, subtitle, tabLabel, emptyTitle, emptyBody, knowledgeTitle, knowledgeState, question;
        private string ownerCharacter, ownerToken;
        private bool loading, received, unlocked, failed;
        private float nextPoll;
        [Serializable] private sealed class QuestState
        {
            public bool success, sector34IntroRewardClaimed;
            public string characterId;
            public int questVersion, radaQuestProgress;
        }
        internal static void Open(RectTransform parent)
        {
            if(parent==null)return;
            if(parent.Find("AchievementsFullscreen") is RectTransform existing){existing.gameObject.SetActive(true);existing.SetAsLastSibling();return;}
            var root=new GameObject("AchievementsFullscreen",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image)).GetComponent<RectTransform>();
            root.SetParent(parent,false);
            Surface(root.GetComponent<Image>(),true);root.GetComponent<Image>().raycastTarget=true;
            root.gameObject.AddComponent<DLWSector34InformationFullscreen>();
            DLWGameplayModalGuard.Attach(root.gameObject);
            var view=root.gameObject.AddComponent<DLWAchievementsWindow>();
            view.title=Label(root,"Title","",50,new Vector2(.045f,.875f),new Vector2(.84f,.975f));
            view.subtitle=Label(root,"Subtitle","",29,new Vector2(.047f,.80f),new Vector2(.88f,.88f));
            var close=DLWObjectWindowUi.Button(root,"Close","",()=>Destroy(root.gameObject),new Vector2(.91f,.865f),new Vector2(.975f,.97f));
            Surface(close.image);
            var glyph=new GameObject("CloseGlyph",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWSector34CloseGlyph)).GetComponent<DLWSector34CloseGlyph>();
            glyph.transform.SetParent(close.transform,false);glyph.rectTransform.anchorMin=glyph.rectTransform.anchorMax=new Vector2(.5f,.5f);glyph.rectTransform.sizeDelta=new Vector2(40,40);glyph.color=new Color(.71f,.56f,.38f);glyph.raycastTarget=false;
            DLWMenuScreenHeader.Attach(root,view.title,close);
            var tab=DLWObjectWindowUi.Button(root,"SectorTab","",()=>{},new Vector2(.035f,.68f),new Vector2(.32f,.78f));Surface(tab.image);
            view.tabLabel=tab.GetComponentInChildren<TMP_Text>(true);TextStyle(view.tabLabel,40);view.tabLabel.color=new Color(.78f,.63f,.43f);
            var content=DLWMarketUi.CreateImage(root,"SectorContent",Color.white);Surface(content,true);DLWMarketUi.SetAnchors(content.rectTransform,new Vector2(.035f,.055f),new Vector2(.965f,.65f));
            view.ownerCharacter=DLWOnlineCharacterRosterService.ActiveCharacterId;view.ownerToken=ProfileService.GetCurrentSessionToken();
            view.knowledgeTitle=Label(content.transform,"KnowledgeTitle","",43,new Vector2(.035f,.77f),new Vector2(.92f,.95f));
            var tile=DLWMarketUi.CreateImage(content.rectTransform,"AchievementTile",Color.white);Surface(tile);
            DLWMarketUi.SetAnchors(tile.rectTransform,new Vector2(.035f,.25f),new Vector2(.205f,.70f));
            view.question=Label(tile.transform,"Mark","?",96,Vector2.zero,Vector2.one);view.question.alignment=TextAlignmentOptions.Center;
            view.knowledgeState=Label(content.transform,"State","",30,new Vector2(.025f,.06f),new Vector2(.22f,.23f));view.knowledgeState.alignment=TextAlignmentOptions.Center;
            view.emptyTitle=Label(content.transform,"AchievementTitle","",40,new Vector2(.25f,.73f),new Vector2(.965f,.91f));
            var viewport=DLWMarketUi.CreateImage(content.rectTransform,"LoreViewport",Color.clear);
            DLWMarketUi.SetAnchors(viewport.rectTransform,new Vector2(.25f,.065f),new Vector2(.965f,.71f));viewport.gameObject.AddComponent<RectMask2D>();
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.viewport=viewport.rectTransform;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=48;
            view.emptyBody=Label(viewport.transform,"Lore","",35,Vector2.zero,Vector2.one);view.emptyBody.alignment=TextAlignmentOptions.TopLeft;view.emptyBody.enableAutoSizing=false;
            var body=view.emptyBody.rectTransform;body.anchorMin=new Vector2(0,1);body.anchorMax=Vector2.one;body.pivot=new Vector2(.5f,1);body.sizeDelta=Vector2.zero;
            view.emptyBody.margin=new Vector4(10,10,18,10);view.emptyBody.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;scroll.content=body;
            view.Refresh();root.SetAsLastSibling();
        }
        private void OnEnable(){AppSettings.OnLanguageChanged+=LanguageChanged;}
        private void OnDisable(){AppSettings.OnLanguageChanged-=LanguageChanged;}
        private void Update(){
            if(title==null)return;
            if(ownerCharacter!=DLWOnlineCharacterRosterService.ActiveCharacterId || ownerToken!=ProfileService.GetCurrentSessionToken()){Destroy(gameObject);return;}
            if(!loading && Time.unscaledTime>=nextPoll)StartCoroutine(ReadCompletion());
#if ENABLE_INPUT_SYSTEM
            if(UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame==true)Destroy(gameObject);
#elif ENABLE_LEGACY_INPUT_MANAGER
            if(Input.GetKeyDown(KeyCode.Escape))Destroy(gameObject);
#endif
        }
        private void LanguageChanged(GameLanguage language){Refresh();}
        private void Refresh()
        {
            if(title==null)return;
            title.text=GameLocalization.Text("dlw.hud.expansion");subtitle.text=GameLocalization.Text("dlw.achievements.subtitle");
            tabLabel.text=GameLocalization.Text("dlw.achievements.sector");
            knowledgeTitle.text=GameLocalization.Text("dlw.achievements.knowledge");
            question.text=unlocked?"34":"?";
            question.color=unlocked?new Color(.85f,.69f,.44f):new Color(.70f,.68f,.61f);
            knowledgeState.text=GameLocalization.Text(unlocked?"dlw.achievements.completed":!received?failed?"dlw.achievements.unavailable":"dlw.home.activity.loading":"dlw.achievements.locked");
            emptyTitle.text=GameLocalization.Text("dlw.achievements.slums_title");
            emptyBody.text=GameLocalization.Text(unlocked?"dlw.achievements.slums_lore":"dlw.achievements.slums_condition");
        }
        private IEnumerator ReadCompletion()
        {
            loading=true;nextPoll=Time.unscaledTime+8f;
            if(string.IsNullOrEmpty(ownerToken)||string.IsNullOrEmpty(ownerCharacter)){received=false;failed=true;loading=false;Refresh();yield break;}
            using var request=UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,"/dynasty/world/characters/rada-quest?questVersion=2"));
            BackendEndpoints.ApplyClientVersionHeaders(request);ProfileService.ApplySessionAuthorization(request,ownerToken);request.timeout=8;
            yield return request.SendWebRequest();
            if(ownerCharacter!=DLWOnlineCharacterRosterService.ActiveCharacterId||ownerToken!=ProfileService.GetCurrentSessionToken()){Destroy(gameObject);yield break;}
            QuestState state=null;
            if(!BackendEndpoints.RequestFailed(request))
            {
                try{state=JsonUtility.FromJson<QuestState>(request.downloadHandler.text);}catch(ArgumentException){}
            }
            bool valid=state!=null&&state.success&&state.characterId==ownerCharacter&&state.questVersion>=2;
            received=valid;failed=!valid;
            // Versioned server projection preserves legacy claims. No client-side award or reward replay.
            unlocked=valid&&(state.sector34IntroRewardClaimed||state.radaQuestProgress>8);
            loading=false;Refresh();
        }
        private static TMP_Text Label(Transform parent,string name,string text,float size,Vector2 min,Vector2 max){var label=DLWObjectWindowUi.Label(parent,name,text,size,min,max);TextStyle(label,size);return label;}
        private static void TextStyle(TMP_Text text,float size){text.fontSize=text.fontSizeMax=size;text.fontSizeMin=size-7;text.color=new Color(.89f,.85f,.78f);text.raycastTarget=false;}
        private static void Surface(Image image,bool panel=false)
        {
            image.transform.Find("GlassSurface")?.gameObject.SetActive(false);image.overrideSprite=null;
            image.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Sector34InformationV01/"+(panel?"panel":"button"));image.type=Image.Type.Sliced;image.color=Color.white;
            if(image.GetComponent<Outline>() is Outline edge)edge.enabled=false;
        }
    }
}
