using System;
using System.Collections;
using System.Text;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [Serializable] internal sealed class DLWFamilyChild
    {
        public string childId, characterId, nickname, gender, portraitId, guardianId, description, ageStage;
        public int age, residentialSlotIndex;
        public long adultAtUnix;
        public bool met, adopted;
    }
    [Serializable] internal sealed class DLWFamilyGuardian { public string characterId, nickname, role; }
    [Serializable] internal sealed class DLWFamilyState
    {
        public string characterId, stationId, blockReason;
        public long revision;
        public int freeSlots;
        public bool atStation;
        public DLWFamilyChild[] candidates, children;
        public DLWFamilyGuardian[] guardians;
    }
    [Serializable] internal sealed class DLWFamilyResponse
    {
        public bool success;
        public string error;
        public DLWFamilyState state;
    }

    internal static class DLWFamilyPresentation
    {
        private static Sprite silhouette;
        private static Sprite boyPortrait, girlPortrait;
        internal static Sprite Portrait(string gender)
        {
            if (gender == "male")
            { if (boyPortrait == null) boyPortrait = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_child_boy_avatar_v1"); return boyPortrait; }
            if (gender == "female")
            { if (girlPortrait == null) girlPortrait = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_child_girl_avatar_v1"); return girlPortrait; }
            return null;
        }
        internal static bool IsChild(DLWOnlineCharacterRecord value) => value != null &&
            (value.kind == "child" || value.ageStage == "child" || value.ageStage == "teen" || value.ageStage == "youth");
        internal static string GuardianName(string id)
        {
            foreach (var value in DLWOnlineCharacterRosterService.Characters)
                if (value != null && value.characterId == id) return value.nickname;
            return "член семьи";
        }
        internal static string StageName(string stage) => stage=="teen"?"Подросток":stage=="youth"?"Юность":stage=="adult"?"Совершеннолетие":"Ребёнок";
        internal static string UntilAdult(long adultAtUnix)
        {
            if(adultAtUnix<=0)return "";
            var remaining=TimeSpan.FromSeconds(Math.Max(0,adultAtUnix-DateTimeOffset.UtcNow.ToUnixTimeSeconds()));
            return remaining.TotalSeconds<=0?"Совершеннолетие подтверждает сервер":"До 18 лет: "+remaining.Days+" д "+remaining.Hours+" ч "+remaining.Minutes+" мин";
        }
        internal static string Summary(DLWOnlineCharacterRecord value) =>
            StageName(value.ageStage)+" · " + value.age + " лет\nОпекун: " + GuardianName(value.guardianId)+
            (value.adultAtUnix>0?"\n"+UntilAdult(value.adultAtUnix):"");
        internal static void ApplyPortrait(Image image, DLWOnlineCharacterRecord value)
        {
            if (!IsChild(value) || image == null) return;
            ApplyPortrait(image, value.gender);
        }
        internal static void ApplyPortrait(Image image, string gender)
        {
            if (image == null) return;
            Sprite portrait = Portrait(gender);
            if (portrait != null)
            { image.sprite = portrait; image.color = Color.white; image.enabled = true; image.preserveAspect = true; return; }
            if (silhouette == null)
            {
                Image source = DLWPhoneHudStyle.Icon(image.rectTransform, "profile", Color.white, 40f, 0);
                silhouette = source.sprite; UnityEngine.Object.Destroy(source.gameObject);
            }
            image.sprite = silhouette; image.color = new Color(.56f,.78f,.84f);
            image.enabled = true; image.preserveAspect = true;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWFamilyGuardianshipRuntime : MonoBehaviour
    {
        internal const string StationId = "FutureHomeStation";
        private const string Api = "/dynasty/world/family-guardianship/";
        private static readonly Color Gold = new Color(.94f,.76f,.40f), Cyan = new Color(.35f,.83f,.91f);
        [Serializable] private sealed class Payload
        {
            public string token, characterId, stationId, childId, guardianId, transactionId;
            public long expectedRevision;
        }
        private RectTransform station, world, ui, guardianList;
        private DLWPlayerCapsuleController player;
        private DLWStationEntryRuntime entry;
        private GameObject window, prompt;
        private Button restore, minimize, close, refresh, action, mapButton;
        private Button familyTab,educationTab,questTab;
        private RectTransform questPage;
        private DLWMissingChildQuest StoryQuest => world.GetComponent<DLWMissingChildQuest>();
        private GameObject familyLeft,familyBody;
        private DLWFamilyEducationView education;
        private readonly Button[] candidates = new Button[2];
        private readonly Image[] candidatePortraits = new Image[2];
        private TMP_Text description, notice, housing;
        private DLWFamilyState state;
        private string character, session, selectedId, message;
        private int generation;
        private bool pending;
        private float nextRead;
        private bool Docked => entry != null && entry.Docked;
        private bool Busy => pending || education != null && education.Pending;
        private DLWFamilyChild Selected => Array.Find(state?.candidates ?? Array.Empty<DLWFamilyChild>(), c => c != null && c.childId == selectedId);

        internal static void Create(RectTransform stationRoot, RectTransform worldRoot, RectTransform safeArea)
        {
            if (stationRoot == null || worldRoot == null || safeArea == null || stationRoot.GetComponent<DLWFamilyGuardianshipRuntime>() != null) return;
            var runtime = stationRoot.gameObject.AddComponent<DLWFamilyGuardianshipRuntime>();
            runtime.station = stationRoot; runtime.world = worldRoot; runtime.ui = safeArea;
            runtime.Build();
        }
        private void Build()
        {
            entry = DLWStationEntryRuntime.Get(station);
            var enter = DLWIceStationWindow.Button(ui,"EnterFutureHome","ДОМ БУДУЩЕГО",Enter);
            prompt = enter.gameObject;
            DLWObjectActionRuntime.Bind(prompt,enter,ui,station,GameLocalization.Text("dlw.sector12.home.title"),
                GameLocalization.Text("dlw.sector12.home.description"),"users");
            DLWObjectActionRuntime.BindQuests(prompt, HasAvailableQuest, HasActiveQuest,
                EnterQuests, EnterQuests);
            prompt.SetActive(false);
            var frame = Panel(ui,"FamilyGuardianshipWindow",new Vector2(0,0),Vector2.one);
            DLWGameplayModalGuard.Attach(frame.gameObject);
            DLWMarketUi.Stretch(frame.rectTransform,new Vector2(24,20),new Vector2(-24,-20)); window=frame.gameObject;
            Text(frame.transform,"Title","ДОМ БУДУЩЕГО",34,new Vector2(.03f,.89f),new Vector2(.71f,.98f));
            refresh=Button(frame.transform,"Refresh","",()=>Request("state"),new Vector2(.73f,.895f),new Vector2(.80f,.98f));
            minimize=Button(frame.transform,"Minimize","",Minimize,new Vector2(.815f,.895f),new Vector2(.885f,.98f));
            close=Button(frame.transform,"Close","",Exit,new Vector2(.90f,.895f),new Vector2(.97f,.98f));
            DLWCharacterSwitcherRuntime.CharacterActionIcon(refresh,"refresh",new Vector2(.73f,.895f),new Vector2(.80f,.98f),Cyan);
            DLWCharacterSwitcherRuntime.CharacterActionIcon(minimize,"minimize",new Vector2(.815f,.895f),new Vector2(.885f,.98f),Cyan);
            DLWCharacterSwitcherRuntime.CharacterActionIcon(close,"close",new Vector2(.90f,.895f),new Vector2(.97f,.98f),Gold);
            familyTab=Button(frame.transform,"FamilyTab","ОПЕКА",()=>ShowEducation(false),new Vector2(.03f,.795f),new Vector2(.30f,.87f));
            educationTab=Button(frame.transform,"EducationTab","ОБУЧЕНИЕ",()=>ShowEducation(true),new Vector2(.32f,.795f),new Vector2(.59f,.87f));
            questTab=Button(frame.transform,"QuestTab","ЗАДАНИЯ",ShowQuests,new Vector2(.61f,.795f),new Vector2(.88f,.87f));
            DLWObjectActionRuntime.BindQuestTab(questTab,
                HasAvailableQuest,
                HasActiveQuest);
            questPage=new GameObject("Quests",typeof(RectTransform)).GetComponent<RectTransform>();
            questPage.SetParent(frame.transform,false);
            DLWMarketUi.SetAnchors(questPage,new Vector2(.035f,.025f),new Vector2(.965f,.785f));
            questPage.gameObject.SetActive(false);
            var left=Panel(frame.transform,"CuratorAndChildren",new Vector2(.03f,.18f),new Vector2(.31f,.78f));familyLeft=left.gameObject;
            var avatarArea=Rect(left.transform,"CuratorPortraitArea",new Vector2(.08f,.61f),new Vector2(.43f,.96f));
            var avatar=Rect(avatarArea,"CuratorAvatar",Vector2.zero,Vector2.one);
            var aspect=avatar.gameObject.AddComponent<AspectRatioFitter>();aspect.aspectMode=AspectRatioFitter.AspectMode.FitInParent;aspect.aspectRatio=1;
            var picture=Rect(avatar,"PictureWindow",new Vector2(.075f,.075f),new Vector2(.925f,.925f));
            var icon=DLWPhoneHudStyle.Icon(picture,"profile",Cyan,60,0);
            DLWMarketUi.SetAnchors(icon.rectTransform,new Vector2(.15f,.1f),new Vector2(.85f,.9f));icon.rectTransform.sizeDelta=Vector2.zero;icon.rectTransform.anchoredPosition=Vector2.zero;
            DLWDialoguePortraitFrame.Decorate(avatar);
            Text(left.transform,"CuratorName","Нэя Лир\nКуратор семей",22,new Vector2(.47f,.66f),new Vector2(.96f,.95f));
            for(int i=0;i<candidates.Length;i++)
            {
                int index=i;float top=.57f-i*.24f;
                candidates[i]=Button(left.transform,"Child_"+i,"Загрузка…",()=>Select(index),new Vector2(.04f,top-.21f),new Vector2(.96f,top));
                var label=candidates[i].GetComponentInChildren<TMP_Text>();label.fontSize=24;
                label.enableAutoSizing=true;label.fontSizeMin=18;label.fontSizeMax=24;
                DLWMarketUi.SetAnchors(label.rectTransform,new Vector2(.29f,.05f),new Vector2(.97f,.95f));
                var childPortraitArea=Rect(candidates[i].transform,"ChildPortraitArea",new Vector2(.015f,.04f),new Vector2(.27f,.96f));
                var childAvatar=Rect(childPortraitArea,"ChildAvatar",Vector2.zero,Vector2.one);
                var childAspect=childAvatar.gameObject.AddComponent<AspectRatioFitter>();childAspect.aspectMode=AspectRatioFitter.AspectMode.FitInParent;childAspect.aspectRatio=1;
                var childPicture=Rect(childAvatar,"PictureWindow",new Vector2(.075f,.075f),new Vector2(.925f,.925f));
                candidatePortraits[i]=childPicture.gameObject.AddComponent<Image>();candidatePortraits[i].raycastTarget=false;
                DLWDialoguePortraitFrame.Decorate(childAvatar);
            }
            var body=Panel(frame.transform,"FamilyConversation",new Vector2(.33f,.18f),new Vector2(.97f,.78f));familyBody=body.gameObject;
            var viewport=Rect(body.transform,"DescriptionViewport",new Vector2(.035f,.48f),new Vector2(.965f,.95f));
            viewport.gameObject.AddComponent<Image>().color=new Color(0,0,0,.001f);viewport.gameObject.AddComponent<RectMask2D>();
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();
            description=Text(viewport,"ChildStory","",26,Vector2.up,Vector2.one);description.rectTransform.pivot=Vector2.up;
            description.overflowMode=TextOverflowModes.Overflow;
            description.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport=viewport;scroll.content=description.rectTransform;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;
            Text(body.transform,"GuardianTitle","Взрослый опекун",23,new Vector2(.035f,.39f),new Vector2(.96f,.47f));
            var guardianViewport=Rect(body.transform,"GuardianViewport",new Vector2(.035f,.035f),new Vector2(.965f,.38f));
            guardianViewport.gameObject.AddComponent<Image>().color=new Color(0,0,0,.001f);guardianViewport.gameObject.AddComponent<RectMask2D>();
            var guardianScroll=guardianViewport.gameObject.AddComponent<ScrollRect>();
            guardianList=Rect(guardianViewport,"Guardians",Vector2.up,Vector2.one);guardianList.pivot=Vector2.up;
            var layout=guardianList.gameObject.AddComponent<VerticalLayoutGroup>();layout.spacing=8;layout.childControlWidth=true;layout.childControlHeight=true;layout.childForceExpandHeight=false;
            guardianList.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            guardianScroll.viewport=guardianViewport;guardianScroll.content=guardianList;guardianScroll.horizontal=false;guardianScroll.movementType=ScrollRect.MovementType.Clamped;
            notice=Text(frame.transform,"Notice","",20,new Vector2(.035f,.10f),new Vector2(.965f,.175f));notice.color=Gold;
            housing=Text(frame.transform,"Housing","",20,new Vector2(.035f,.025f),new Vector2(.50f,.095f));
            action=Button(frame.transform,"FamilyAction","ПОЗНАКОМИТЬСЯ",Act,new Vector2(.53f,.025f),new Vector2(.965f,.095f));action.GetComponentInChildren<TMP_Text>().fontSize=25;
            restore=Button(ui,"RestoreFutureHome","ДОМ БУДУЩЕГО",Restore,new Vector2(.34f,.025f),new Vector2(.66f,.115f));
            DLWObjectActionRuntime.Bind(restore.gameObject,restore,ui,station,GameLocalization.Text("dlw.sector12.home.title"),GameLocalization.Text("dlw.sector12.home.restore"),"expand");
            education=DLWFamilyEducationView.Create(frame.rectTransform,()=>state?.children,()=>Docked);
            HighlightTab(familyTab);
            window.SetActive(false);restore.gameObject.SetActive(false);
        }
        private void Update()
        {
            if(world==null||window==null)return;
            string cid=DLWOnlineCharacterRosterService.ActiveCharacterId,token=ProfileService.GetCurrentSessionToken();
            if(cid!=character||token!=session)
            { generation++;pending=false;state=null;selectedId=null;message="";nextRead=0;entry?.Cancel();Dismiss();character=cid;session=token; }
            if(player==null)player=world.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            bool online=DLWOnlineWorldRuntime.CanUseServerWorld&&!DLWOnlineWorldRuntime.IsObservingContract;
            if(!online&&entry.Busy)entry.Cancel();
            bool nearby=player!=null&&Vector2.Distance(world.InverseTransformPoint(player.transform.position),world.InverseTransformPoint(station.position))<1200;
            prompt.SetActive(online&&nearby&&!entry.Busy);
            education?.Tick();
            questTab.interactable=!Busy;
            questTab.GetComponentInChildren<TMP_Text>().color =
                questPage.gameObject.activeSelf || HasAvailableQuest() || HasActiveQuest() ? Gold : Color.white;
            if(education?.Visible==true){close.interactable=minimize.interactable=refresh.interactable=familyTab.interactable=educationTab.interactable=!Busy;}
            if(online&&!Busy&&!string.IsNullOrEmpty(character)&&Time.unscaledTime>=nextRead&&(nearby||Docked)&&education?.Visible!=true)Request("state");
        }
        private bool HasAvailableQuest() => StoryQuest?.HomeQuestAvailable == true && !DLWMissingChildQuest.Started;
        private bool HasActiveQuest() => StoryQuest?.HomeQuestAvailable == true && DLWMissingChildQuest.Started;
        private void Enter() => Enter(false);
        private void EnterQuests() => Enter(true);
        private void Enter(bool openQuests)
        {
            if(pending||player==null||entry.Busy)return;
            if(mapButton==null)foreach(var b in ui.GetComponentsInChildren<Button>(true))if(b.name=="OpenImperialMap"){mapButton=b;break;}
            entry.Begin(player,station,world,mapButton,()=>{window.SetActive(true);window.transform.SetAsLastSibling();Render();if(openQuests||DLWMissingChildQuest.EscortActive)ShowQuests();Request("state");},Dismiss);
        }
        private void Dismiss(){generation++;pending=false;education?.SetVisible(false);if(familyLeft!=null&&action!=null)ShowEducation(false);if(window!=null)window.SetActive(false);if(restore!=null)restore.gameObject.SetActive(false);}
        private void Exit(){if(Busy)return;Dismiss();if(!entry.Exit())entry.Cancel();}
        private void Minimize(){if(Busy||!Docked)return;entry.SetWindowMinimized(true);window.SetActive(false);restore.gameObject.SetActive(true);}
        private void Restore(){if(!Docked){Dismiss();return;}entry.SetWindowMinimized(false);restore.gameObject.SetActive(false);window.SetActive(true);window.transform.SetAsLastSibling();Render();}
        private void Select(int index)
        {if(pending)return;var values=state?.candidates;if(values==null||index>=values.Length||values[index]==null)return;selectedId=values[index].childId;message="";Render();}
        private void Act()
        {var child=Selected;if(child==null||child.adopted)return;if(!child.met)Request("meet");else if(!string.IsNullOrEmpty(child.guardianId))Request("adopt");}
        private void Request(string operation,string guardianId=null)
        {if(Busy||string.IsNullOrEmpty(character)||string.IsNullOrEmpty(session))return;if(operation!="state"&&!Docked)return;StartCoroutine(Send(operation,guardianId,generation));}
        private void ShowQuests()
        {
            if(Busy||!Docked||StoryQuest==null)return;
            ShowEducation(false);
            familyLeft.SetActive(false);familyBody.SetActive(false);action.gameObject.SetActive(false);
            housing.gameObject.SetActive(false);notice.gameObject.SetActive(false);
            HighlightTab(questTab);
            StoryQuest.ShowHomeQuest(questPage);
        }
        private void ShowEducation(bool value)
        {
            if(Busy)return;questPage.gameObject.SetActive(false);familyLeft.SetActive(!value);familyBody.SetActive(!value);action.gameObject.SetActive(!value);housing.gameObject.SetActive(!value);notice.gameObject.SetActive(!value);
            education.SetVisible(value);
            HighlightTab(value ? educationTab : familyTab);
            if(!value){nextRead=0;Render();}
        }
        private void HighlightTab(Button selected)
        {
            Color active = new Color(.65f, .9f, 1f);
            familyTab.image.color = selected == familyTab ? active : Color.white;
            educationTab.image.color = selected == educationTab ? active : Color.white;
            questTab.image.color = selected == questTab ? active : Color.white;
            familyTab.GetComponentInChildren<TMP_Text>().color = selected == familyTab ? Gold : Color.white;
            educationTab.GetComponentInChildren<TMP_Text>().color = selected == educationTab ? Gold : Color.white;
            questTab.GetComponentInChildren<TMP_Text>().color =
                selected == questTab || HasAvailableQuest() || HasActiveQuest() ? Gold : Color.white;
        }
        private IEnumerator Send(string operation,string guardianId,int epoch)
        {
            pending=true;Render();string cid=character,token=session;
            var payload=new Payload{token=token,characterId=cid,stationId=StationId,childId=selectedId,guardianId=guardianId,
                expectedRevision=state?.revision??0,transactionId=Guid.NewGuid().ToString("N")};
            byte[] bytes=Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));DLWFamilyResponse result=null;
            for(int attempt=0;attempt<2;attempt++)
            {
                using var request=new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,Api+operation),"POST");
                request.uploadHandler=new UploadHandlerRaw(bytes);request.downloadHandler=new DownloadHandlerBuffer();request.timeout=8;
                request.SetRequestHeader("Content-Type","application/json");BackendEndpoints.ApplyClientVersionHeaders(request);ProfileService.ApplySessionAuthorization(request,token);
                yield return request.SendWebRequest();
                if(this==null||epoch!=generation||cid!=DLWOnlineCharacterRosterService.ActiveCharacterId||token!=ProfileService.GetCurrentSessionToken())yield break;
                try{result=JsonUtility.FromJson<DLWFamilyResponse>(request.downloadHandler.text);}catch(ArgumentException){}
                if(!BackendEndpoints.RequestFailed(request)||request.responseCode>=400&&request.responseCode<500)break;
            }
            pending=false;nextRead=Time.unscaledTime+8;
            if(result?.success==true&&result.state?.stationId==StationId&&result.state.characterId==cid)
            {
                if(state==null||result.state.revision>=state.revision)state=result.state;
                if(Selected==null)selectedId=Array.Find(state.candidates??Array.Empty<DLWFamilyChild>(),c=>c!=null)?.childId;
                message=operation=="adopt"?"Ребёнок принят в семью. Опекун и место в Сотах закреплены.":operation=="guardian"?"Опекун выбран.":operation=="meet"?"Знакомство состоялось. Теперь выберите взрослого опекуна.":message;
                if(operation=="adopt")StartCoroutine(DLWOnlineCharacterRosterService.Refresh((ok,error)=>{}));
            }
            else{message=Error(result?.error);nextRead=Time.unscaledTime+2;}
            Render();
        }
        private void Render()
        {
            if(window==null)return;
            for(int i=0;i<candidates.Length;i++)
            {
                var c=state?.candidates!=null&&i<state.candidates.Length?state.candidates[i]:null;
                candidates[i].GetComponentInChildren<TMP_Text>().text=c==null?"Нет данных":c.nickname+" · "+c.age+" лет\n"+(c.adopted?"В семье":c.met?"Знакомство состоялось":"Познакомиться");
                candidatePortraits[i].enabled=c!=null;
                if(c!=null)DLWFamilyPresentation.ApplyPortrait(candidatePortraits[i],c.gender);
                candidates[i].interactable=c!=null&&!pending;candidates[i].image.color=c!=null&&c.childId==selectedId?new Color(1,.87f,.6f):Color.white;
            }
            var child=Selected;
            var familyMember=child?.adopted==true?Array.Find(state?.children??Array.Empty<DLWFamilyChild>(),c=>c!=null&&c.characterId==child.childId):null;
            int displayedAge=familyMember?.age??child?.age??0;
            description.text=child==null?"Нэя Лир: «Семья начинается со знакомства и заботы. Выберите ребёнка, поговорите с ним и решите, кто из взрослых станет его опекуном»."
                :child.nickname+" · "+displayedAge+" лет\n\n"+child.description+"\n\n"+(familyMember?.ageStage=="adult"?"Достиг совершеннолетия. Управление доступно в семейном профиле.":child.adopted?"Живёт в вашей семье под опекой взрослого. Полёты и работа ребёнку недоступны.\n"+DLWFamilyPresentation.UntilAdult(familyMember?.adultAtUnix??0):!child.met?"Сначала познакомьтесь. Затем выберите взрослого опекуна из своей семьи.":"Выберите опекуна и подготовьте свободное место в Сотах.");
            for(int i=guardianList.childCount-1;i>=0;i--){var go=guardianList.GetChild(i).gameObject;go.SetActive(false);Destroy(go);}
            foreach(var guardian in state?.guardians??Array.Empty<DLWFamilyGuardian>())
            {
                if(guardian==null)continue;string id=guardian.characterId;
                var b=DLWIceStationWindow.Button(guardianList,"Guardian_"+id,(child?.guardianId==id?"✓ ":"")+guardian.nickname+" · "+guardian.role,()=>Request("guardian",id));
                b.gameObject.AddComponent<LayoutElement>().preferredHeight=54;b.GetComponentInChildren<TMP_Text>().fontSize=23;
                b.interactable=!pending&&Docked&&state.atStation&&child!=null&&child.met&&!child.adopted;
            }
            action.GetComponentInChildren<TMP_Text>().text=child?.adopted==true?"В СЕМЬЕ":child?.met!=true?"ПОЗНАКОМИТЬСЯ":string.IsNullOrEmpty(child.guardianId)?"ВЫБЕРИТЕ ОПЕКУНА":"ПРИНЯТЬ В СЕМЬЮ";
            action.interactable=!pending&&Docked&&state?.atStation==true&&child!=null&&!child.adopted&&
                (!child.met||!string.IsNullOrEmpty(child.guardianId)&&state.freeSlots>0&&string.IsNullOrEmpty(state.blockReason));
            housing.text=state==null?"Синхронизация…":"Свободных мест в Сотах: "+state.freeSlots;
            notice.text=!string.IsNullOrEmpty(message)?message:state!=null&&!string.IsNullOrEmpty(state.blockReason)?Error(state.blockReason):"Обучение доступно во вкладке «Обучение». До 18 лет — 3–5 реальных дней после принятия в семью.";
            refresh.interactable=minimize.interactable=close.interactable=!pending;
        }
        private void OnDisable(){generation++;pending=false;entry?.Cancel();Dismiss();}
        private void OnDestroy(){entry?.Cancel();if(window!=null)Destroy(window);if(prompt!=null)Destroy(prompt);if(restore!=null)Destroy(restore.gameObject);}
        private static string Error(string code)=>code=="housing-full"?"Подготовьте свободное место в Сотах.":code=="housing-required"?"Сначала получите жильё для семьи в Сотах."
            :code=="adult-guardian-required"?"Выберите взрослого опекуна из своей семьи.":code=="meet-child-first"?"Сначала познакомьтесь с ребёнком."
            :code=="station-out-of-range"||code=="wrong-station"?"Продолжите беседу внутри Дома будущего."
            :code=="character-busy"?"Завершите текущее занятие взрослого персонажа.":code=="salary-debt"?"Сначала погасите задолженность семьи."
            :code=="family-revision-conflict"?"Сведения изменились. Обновляем данные."
            :code=="child-already-in-family"?"Ребёнок уже принят в семью. Обновляем сведения."
            :code=="character-inactive"?"Продолжите беседу активным взрослым персонажем."
            :code=="child-activity-restricted"?"Это решение принимает взрослый член семьи."
            :"Действие не подтверждено. Обновите сведения и повторите попытку.";
        private static RectTransform Rect(Transform p,string name,Vector2 min,Vector2 max){var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(p,false);DLWMarketUi.SetAnchors(r,min,max);return r;}
        private static Image Panel(Transform p,string name,Vector2 min,Vector2 max){var r=Rect(p,name,min,max);var image=r.gameObject.AddComponent<Image>();DLWPhoneHudStyle.GlassPanel(image,24);return image;}
        private static TMP_Text Text(Transform p,string name,string value,float size,Vector2 min,Vector2 max)=>DLWIceStationWindow.Text(p,name,value,size,min,max);
        private static Button Button(Transform p,string name,string value,UnityEngine.Events.UnityAction a,Vector2 min,Vector2 max){var b=DLWIceStationWindow.Button(p,name,value,a);DLWMarketUi.SetAnchors(b.image.rectTransform,min,max);return b;}
    }
}
