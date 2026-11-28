using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWMissingChildQuest
    {
        private int radaHubSelected;
        private void SelectRadaHubCategory(int index)
        {
            radaHubSelected=index;
            if(slumsStationStep?.station!="SlumsHive01" || truth==null)return;
            truth.GetComponentInParent<DLWRadaQuestHub>()?.Select(index);
        }
        private void ApplyRadaQuestHub(RectTransform right)
        {
            var left=speakerName!=null?speakerName.GetComponentInParent<Image>(true)?.rectTransform:null;
            if(left==null)return;
            DLWMarketUi.SetAnchors(left,new Vector2(.015f,.02f),new Vector2(.30f,.96f));
            DLWMarketUi.SetAnchors(right,new Vector2(.32f,.02f),new Vector2(.985f,.96f));
            if(right.GetComponent<DLWRadaCinematicDialogue>() is DLWRadaCinematicDialogue cinema)
            {cinema.ShutdownView();Destroy(cinema);}
            foreach(var child in right.GetComponentsInChildren<RectTransform>(true))
                if(child!=right && child.name.StartsWith("Cinematic",StringComparison.Ordinal))
                {child.gameObject.SetActive(false);Destroy(child.gameObject);}
            foreach(var choice in new[]{truth,lie,next})
            {
                if(choice==null)continue;
                // Unity's destroyed-component proxy passes a C# type-pattern check.
                // Use Unity's null comparison before touching native component properties.
                var group=choice.GetComponent<CanvasGroup>();
                if(group==null)group=choice.gameObject.AddComponent<CanvasGroup>();
                group.alpha=1;group.interactable=group.blocksRaycasts=true;
            }
            if(dialogueScroll!=null)
            {
                dialogueScroll.gameObject.SetActive(true);dialogueScroll.enabled=true;
                dialogueScroll.horizontal=false;dialogueScroll.vertical=true;
            }
            dialogue.text=dialogue.text.Replace("<page>","\n\n");
            dialogue.overflowMode=TextOverflowModes.Overflow;dialogue.pageToDisplay=1;
            dialogue.rectTransform.anchorMin=Vector2.up;dialogue.rectTransform.anchorMax=Vector2.one;
            dialogue.rectTransform.pivot=Vector2.up;dialogue.rectTransform.offsetMin=dialogue.rectTransform.offsetMax=Vector2.zero;
            var fitter=dialogue.GetComponent<ContentSizeFitter>();
            if(fitter==null)fitter=dialogue.gameObject.AddComponent<ContentSizeFitter>();
            fitter.enabled=true;fitter.verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            var hub=right.GetComponent<DLWRadaQuestHub>();if(hub==null)hub=right.gameObject.AddComponent<DLWRadaQuestHub>();
            hub.SelectionChanged=index=>radaHubSelected=index;
            hub.Configure(left,slumsContactWindow!=null?slumsContactWindow:window,embedded,()=>SlumsQuestMarker("SlumsHive01") is "!" or ActiveQuestMarker,ShowSlumsConversation,ShowSlumsJobs,()=>
            {
                radaHubSelected=2;hub.Select(2);
                if(HasStationWork("SlumsHive01")){ShowSlumsWorkWindow("SlumsHive01",openBoard:true);return;}
                dialogue.text=GameLocalization.Text("dlw.rada.hub.no_work");
                truth.gameObject.SetActive(false);lie.gameObject.SetActive(false);
                NoraOption(next,GameLocalization.Text("dlw.slums.ui.back"),ShowSlumsConversation);
            });
            hub.Select(radaHubSelected);
        }
    }

    internal sealed class DLWRadaQuestHub : MonoBehaviour
    {
        private const string Art="DynastyLegacy/UI/SlumsDialogueEdgeTabsV01/";
        private Button[] categories;
        private Image questDot,frameSurface,categoryPanel;
        private RectTransform frame,page,sidebar;
        private Image profilePanel;
        private TMP_Text profileText;
        private CanvasGroup conversationGroup;
        private readonly Vector3[] viewportCorners=new Vector3[4];
        private Func<bool> hasQuest;
        private int selected;
        internal Action<int> SelectionChanged;
        private string language;
        private readonly string[] labels={"dlw.rada.hub.character","dlw.rada.hub.talk","dlw.slums.ui.jobs","dlw.slums.ui.work"};
        private static int CategoryId(int slot) => slot == 0 ? 3 : slot - 1;
        internal void Configure(RectTransform identity,RectTransform owner,RectTransform content,Func<bool> quest,Action talk,Action jobs,Action work)
        {
            frame=owner;page=content;sidebar=identity;hasQuest=quest;
            if(conversationGroup==null)conversationGroup=gameObject.GetComponent<CanvasGroup>();
            if(conversationGroup==null)conversationGroup=gameObject.AddComponent<CanvasGroup>();
            if(profilePanel==null)
            {
                profilePanel=new GameObject("RadaCharacterProfile",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                profilePanel.transform.SetParent(page,false);
                DLWRadaMobileDialogue.StylePanel(profilePanel);
                profileText=DLWObjectWindowUi.ScrollText(profilePanel.rectTransform,"CharacterHistory",44f);
                profileText.enableAutoSizing=false;profileText.fontSize=44f;
                profileText.color=new Color(.94f,.90f,.81f);
                profileText.richText=true;
                profilePanel.gameObject.SetActive(false);
            }
            if(categories==null)
            {
                categories=new Button[4];Action[] actions={talk,jobs,work};string[] icons={"character","talk","quests","work"};
                for(int i=0;i<4;i++)
                {
                    int index=i;
                    // Raw UI controls: no legacy glass, icon fitting, or generic tab layout.
                    var image=new GameObject("EdgeCategory"+i,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                    image.transform.SetParent(frame,false);image.type=Image.Type.Simple;image.color=Color.white;
                    var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;
                    button.onClick.AddListener(()=>{int id=CategoryId(index);if(index==1 && hasQuest?.Invoke()!=true && DLWNeedEffectNotice.TryRefuseOptionalTalk(frame))return;SelectionChanged?.Invoke(id);Select(id);if(id<3)actions[id]();});categories[i]=button;
                    var text=DLWObjectWindowUi.Label(image.transform,"Caption",GameLocalization.Text(labels[i]),48,Vector2.zero,Vector2.one);
                    text.enableAutoSizing=false;text.alignment=TextAlignmentOptions.MidlineLeft;text.margin=new Vector4(100,8,20,8);
                    text.textWrappingMode=TextWrappingModes.Normal;
                    var icon=new GameObject("TabIcon",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                    icon.transform.SetParent(image.transform,false);icon.sprite=global::DownloadedResources.Load<Sprite>(Art+"icon-"+icons[i]+"-v02");
                    icon.raycastTarget=false;icon.preserveAspect=true;icon.rectTransform.anchorMin=icon.rectTransform.anchorMax=new Vector2(0,.5f);
                    icon.rectTransform.anchoredPosition=new Vector2(51,0);icon.rectTransform.sizeDelta=new Vector2(68,68);
                    DLWStationClickSound.Bind(button);
                }
                questDot=new GameObject("NewQuestIndicator",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                questDot.transform.SetParent(categories[2].transform,false);questDot.raycastTarget=false;
                questDot.color=new Color(1,.81f,.43f);questDot.sprite=global::DownloadedResources.Load<Sprite>(Art+"quest-dot");
                questDot.rectTransform.anchorMin=questDot.rectTransform.anchorMax=new Vector2(1,1);
                questDot.rectTransform.anchoredPosition=new Vector2(-21,-21);questDot.rectTransform.sizeDelta=new Vector2(26,26);
            }
            foreach(var category in categories)
            {
                if(category.transform.parent!=frame)category.transform.SetParent(frame,false);
                category.transform.Find("GlassSurface")?.gameObject.SetActive(false);
                var caption=category.GetComponentInChildren<TMP_Text>();caption.fontSize=48;caption.enableAutoSizing=false;
                caption.margin=new Vector4(100,8,20,8);
                DLWMarketUi.SetAnchors(caption.rectTransform,Vector2.zero,Vector2.one);
                var tabIcon=category.transform.Find("TabIcon") as RectTransform;
                if(tabIcon!=null)
                {
                    tabIcon.anchoredPosition=new Vector2(51,0);tabIcon.sizeDelta=new Vector2(68,68);
                    var iconImage=tabIcon.GetComponent<Image>();
                    string iconName=category==categories[0]?"character":category==categories[1]?"talk":category==categories[2]?"quests":"work";
                    if(iconImage!=null)iconImage.sprite=global::DownloadedResources.Load<Sprite>(Art+"icon-"+iconName+"-v02");
                }
                // Reserve the upper-right corner for the quest status, separate from the label.
                if(category==categories[2])caption.margin=new Vector4(100,8,42,8);
            }
            if(questDot!=null)
            {questDot.rectTransform.anchoredPosition=new Vector2(-21,-21);questDot.rectTransform.sizeDelta=new Vector2(26,26);}
            LayoutFrame();Select(selected);
        }
        internal void LayoutFrame()
        {
            if(frame==null || page==null)return;
            FitViewport();
            if(frame.GetComponent<Image>() is Image old)
            {
                old.overrideSprite=null;old.sprite=null;old.type=Image.Type.Simple;
                old.color=new Color(.16f,.18f,.18f,1f);old.raycastTarget=true;
                foreach(var fx in old.GetComponents<Shadow>())fx.enabled=false;
            }
            frame.Find("GlassSurface")?.gameObject.SetActive(false);frame.Find("StationBackdrop")?.gameObject.SetActive(false);
            if(frameSurface==null)
            {
                frameSurface=new GameObject("EdgeTabsMainFrame",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                frameSurface.transform.SetParent(frame,false);frameSurface.transform.SetAsFirstSibling();
                frameSurface.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SlumsQuestJournalV01/panel");frameSurface.type=Image.Type.Sliced;
                frameSurface.raycastTarget=false;frameSurface.color=Color.white;
            }
            DLWMarketUi.SetAnchors(frameSurface.rectTransform,Vector2.zero,Vector2.one);
            if(categoryPanel==null)
            {
                categoryPanel=new GameObject("CategorySidePanel",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                categoryPanel.transform.SetParent(frame,false);
                categoryPanel.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SlumsQuestJournalV01/panel");
                categoryPanel.type=Image.Type.Sliced;categoryPanel.color=Color.white;categoryPanel.raycastTarget=false;
            }
            categoryPanel.transform.SetSiblingIndex(frameSurface.transform.GetSiblingIndex()+1);
            DLWMarketUi.SetAnchors(categoryPanel.rectTransform,new Vector2(.018f,.04f),new Vector2(.222f,.86f));
            DLWMarketUi.SetAnchors(page,new Vector2(.23f,.025f),new Vector2(.98f,.865f));
            // A continuous header seam and restrained copper stops unify the two columns.
            Detail(frame,"HeaderSeam",new Vector2(.028f,.873f),new Vector2(.972f,.876f),new Color(.49f,.42f,.33f));
            Detail(frame,"HeaderAccent",new Vector2(.028f,.873f),new Vector2(.105f,.879f),new Color(.71f,.53f,.33f));
            Detail(frame,"ColumnSeam",new Vector2(.225f,.065f),new Vector2(.226f,.835f),new Color(.36f,.32f,.27f));
            categoryPanel.color=new Color(.87f,.85f,.81f);
            LayoutContent();
            if(frame.Find("Title") is RectTransform title)
                DLWMarketUi.SetAnchors(title,new Vector2(.24f,.89f),new Vector2(.73f,.975f));
            if(categories!=null)foreach(var category in categories)category.transform.SetAsLastSibling();
        }
        // Keep station ownership and close/minimize callbacks, but cover the canvas
        // instead of inheriting the nested station window's smaller rectangle.
        private void FitViewport()
        {
            if(frame==null || frame.parent is not RectTransform parent)return;
            var canvas=frame.GetComponentInParent<Canvas>();
            var viewport=canvas!=null?canvas.rootCanvas.transform as RectTransform:null;
            if(viewport==null)return;
            viewport.GetWorldCorners(viewportCorners);
            Vector2 bottomLeft=parent.InverseTransformPoint(viewportCorners[0]);
            Vector2 topRight=parent.InverseTransformPoint(viewportCorners[2]);
            frame.anchorMin=frame.anchorMax=Vector2.zero;
            frame.offsetMin=bottomLeft-parent.rect.min;
            frame.offsetMax=topRight-parent.rect.min;
        }
        private void LateUpdate()
        {
            FitViewport();
            // Legacy first-open layout runs after Configure; enforce the same content
            // bounds as tab selection without invoking its dialogue callbacks again.
            if(page!=null)DLWMarketUi.SetAnchors(page,new Vector2(.23f,.025f),new Vector2(.98f,.865f));
            LayoutContent();
        }
        internal void Select(int index)
        {
            selected=index;if(categories==null)return;
            LayoutContent();
            for(int i=0;i<categories.Length;i++)
            {
                bool active=CategoryId(i)==index;float top=.81f-i*.16f;
                DLWMarketUi.SetAnchors(categories[i].image.rectTransform,new Vector2(.027f,top-.135f),new Vector2(.213f,top));
                categories[i].image.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SlumsQuestJournalV01/button");
                categories[i].image.type=Image.Type.Sliced;
                categories[i].image.color=active?new Color(1f,.91f,.77f):new Color(.80f,.81f,.80f);
                Detail(categories[i].image.rectTransform,"SelectionRail",new Vector2(.015f,.15f),new Vector2(.027f,.85f),active?new Color(1f,.75f,.39f):new Color(.43f,.39f,.33f));
                if(categories[i].transform.Find("TabIcon")?.GetComponent<Image>() is Image icon)
                    icon.color=active?new Color(1f,.80f,.49f):new Color(.83f,.78f,.68f);
                categories[i].GetComponentInChildren<TMP_Text>().color=active?new Color(1,.84f,.61f):new Color(.85f,.81f,.73f);
            }
        }
        internal static void Detail(RectTransform parent,string name,Vector2 min,Vector2 max,Color color)
        {
            var image=parent.Find(name)?.GetComponent<Image>();
            if(image==null)
            {
                image=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                image.transform.SetParent(parent,false);image.raycastTarget=false;
            }
            image.color=color;DLWMarketUi.SetAnchors(image.rectTransform,min,max);
        }
        private void LayoutContent()
        {
            // The generic Character tab deactivates ConversationCard before this
            // dedicated hub takes ownership. Restore it; profile uses CanvasGroup
            // visibility so tab callbacks and the quest list remain reachable.
            if(!gameObject.activeSelf)gameObject.SetActive(true);
            bool profile=selected==3;
            if(sidebar!=null)sidebar.gameObject.SetActive(profile);
            if(conversationGroup!=null)
            {conversationGroup.alpha=profile?0f:1f;conversationGroup.interactable=conversationGroup.blocksRaycasts=!profile;}
            DLWMarketUi.SetAnchors((RectTransform)transform,new Vector2(.015f,.02f),new Vector2(.985f,.96f));
            if(profilePanel!=null)
            {
                DLWMarketUi.SetAnchors(profilePanel.rectTransform,new Vector2(.32f,.02f),new Vector2(.985f,.96f));
                profilePanel.gameObject.SetActive(profile);
            }
        }
        private void Update()
        {
            bool inProgress=DLWMissingChildQuest.SlumsProgress>0 && !DLWMissingChildQuest.SlumsIntroDone;
            if(questDot!=null)questDot.enabled=hasQuest?.Invoke()==true && !inProgress;
            if(categories!=null && categories.Length>2 && categories[2].transform.Find("TabIcon")?.GetComponent<Image>() is Image questIcon)
                questIcon.sprite=inProgress?DLWPhoneHudStyle.GetIcon("quest-active"):global::DownloadedResources.Load<Sprite>(Art+"icon-quests-v02");
            string currentLanguage=AppSettings.I?.Language.ToString()??"";
            if(language==currentLanguage || categories==null)return;
            language=currentLanguage;
            for(int i=0;i<categories.Length;i++)categories[i].GetComponentInChildren<TMP_Text>().text=GameLocalization.Text(labels[i]);
            if(profileText!=null)profileText.text="<b>"+GameLocalization.Text("dlw.rada.profile.about")+"</b>\n\n"+
                GameLocalization.Text("dlw.rada.profile.description")+"\n\n<b>"+GameLocalization.Text("dlw.rada.profile.history")+"</b>\n\n"+
                GameLocalization.Text("dlw.slums.ui.family1");
        }
    }
}
