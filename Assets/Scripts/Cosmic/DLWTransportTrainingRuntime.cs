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
    [Serializable] internal sealed class DLWTransportLesson
    {
        public string skillId, mentor, title, lesson;
        public bool briefed, completed, unlocked;
    }
    [Serializable] internal sealed class DLWTransportTrainingState
    {
        public string characterId, stationId, blockReason, nextStageRequirement;
        public long revision, walletSolars;
        public DLWTransportLesson[] lessons;
        public bool allUnlocked, navigationCanTrain, atStation, nextStageLocked;
        public int navigationPriceSolars;
        public float navigationMastery, navigationCeiling;
        internal DLWTransportLesson Lesson(string skill) => Array.Find(lessons ?? Array.Empty<DLWTransportLesson>(),
            value => value != null && value.skillId == skill);
    }
    [Serializable] internal sealed class DLWTransportTrainingResponse
    {
        public bool success;
        public string error;
        public DLWTransportTrainingState state;
        public DLWProfessionSkillProgress[] progress;
        public DLWOnlineImperialWalletSnapshot wallet;
    }

    // The center owns presentation only. Unlocks, mastery and payment are server transactions.
    [DisallowMultipleComponent]
    internal sealed class DLWTransportTrainingRuntime : MonoBehaviour
    {
        internal const string StationId = "LanterTrainingCenter";
        private const string Api = "/dynasty/world/transport-training/";
        private static readonly string[] SkillIds = { "piloting", "navigation", "logistics" };
        private static readonly string[] Mentors = { "Радан Крей", "Элина Восс", "Мирон Даль" };
        private static readonly string[] Titles = { "ПИЛОТИРОВАНИЕ", "НАВИГАЦИЯ", "ЛОГИСТИКА" };
        private static readonly Color Cyan = new Color(.3f,.85f,1f);
        private static readonly Color Gold = new Color(.94f,.73f,.35f);
        [Serializable] private sealed class Payload
        {
            public string token, characterId, stationId, skillId, transactionId;
            public long expectedRevision;
            public int expectedCostSolars;
        }
        [Serializable] private sealed class DialogueCatalog { public int schemaVersion; public MentorProfile[] npcs; }
        [Serializable] private sealed class MentorProfile
        {
            public string id, skillId, stationId, name, role, portrait, background, biography;
            public DialogueNode[] nodes;
        }
        [Serializable] private sealed class DialogueNode { public string id, text; public DialogueChoice[] choices; }
        [Serializable] private sealed class DialogueChoice { public string label, target; }
        private RectTransform station, world, ui;
        private DLWPlayerCapsuleController player;
        private DLWStationEntryRuntime entry;
        private Button mapButton, primary, reload, minimize, exit, restore;
        private Button[] instructors = new Button[3];
        private GameObject prompt, window;
        private TMP_Text speech, mentorName, mentorRole, notice, balance;
        private Image mentorPortrait, mentorBackground;
        private readonly Button[] replies = new Button[3];
        private readonly TMP_Text[] replyLabels = new TMP_Text[3];
        private DialogueCatalog dialogueCatalog;
        private string dialogueNode = "greeting";
        private bool showingTraining;
        private ScrollRect speechScroll;
        private DLWTransportTrainingState state;
        private string character, session, message = "";
        private int selected, generation;
        private bool pending;
        private float nextRead;
        private bool Docked => entry != null && entry.IsDockedFor(player);
        private string NavigationGain => state == null ? "0.00" : Mathf.Clamp(state.navigationCeiling-state.navigationMastery,0f,1f).ToString("0.00");
        private bool Available(int index) => state?.Lesson(SkillIds[index]) is DLWTransportLesson lesson && !lesson.unlocked && !lesson.briefed;
        private bool Active(int index) => state?.Lesson(SkillIds[index]) is DLWTransportLesson lesson && !lesson.unlocked && lesson.briefed;
        private bool AnyAvailable => Available(0) || Available(1) || Available(2);
        private bool AnyActive => Active(0) || Active(1) || Active(2);
        private MentorProfile CurrentMentor => dialogueCatalog?.schemaVersion == 1 && dialogueCatalog.npcs != null
            ? Array.Find(dialogueCatalog.npcs, value => value != null && value.skillId == SkillIds[selected] && value.stationId == StationId) : null;

        internal static void Create(RectTransform stationRoot, RectTransform worldRoot, RectTransform safeAreaRoot)
        {
            if (stationRoot == null || worldRoot == null || safeAreaRoot == null ||
                stationRoot.GetComponent<DLWTransportTrainingRuntime>() != null) return;
            var runtime = stationRoot.gameObject.AddComponent<DLWTransportTrainingRuntime>();
            runtime.station = stationRoot; runtime.world = worldRoot; runtime.ui = safeAreaRoot;
            runtime.Build();
        }
        private void Build()
        {
            var dialogueAsset = global::DownloadedResources.Load<TextAsset>("DynastyLegacy/transport_training_dialogues");
            if (dialogueAsset != null)
            {
                try { dialogueCatalog = JsonUtility.FromJson<DialogueCatalog>(dialogueAsset.text); }
                catch (ArgumentException error) { Debug.LogWarning("[LanterTraining] Invalid dialogue: " + error.Message); }
            }
            entry = DLWStationEntryRuntime.Get(station);
            var action = DLWIceStationWindow.Button(ui, "EnterTransportTraining", "УЧЕБНЫЙ ЦЕНТР", Enter);
            action.image.rectTransform.sizeDelta = new Vector2(360,86);
            prompt = action.gameObject;
            DLWObjectActionRuntime.Bind(prompt, action, ui, station, "Учебный центр Лантера",
                "Три наставника открывают пилотирование, навигацию и логистику. После трёх допусков доступно платное обучение навигации до 10.00.", "abilities");
            DLWObjectActionRuntime.BindQuests(prompt, () => AnyAvailable, () => AnyActive, Enter, Enter);
            prompt.SetActive(false);
            var frame = new GameObject("TransportTrainingWindow", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            DLWGameplayModalGuard.Attach(frame.gameObject);
            frame.transform.SetParent(ui,false);
            DLWMarketUi.Stretch(frame.rectTransform,new Vector2(24,20),new Vector2(-24,-20));
            DLWPhoneHudStyle.GlassPanel(frame,34f); window=frame.gameObject;
            Text(frame.transform,"Title","УЧЕБНЫЙ ЦЕНТР ЛАНТЕРА",36,new Vector2(.035f,.89f),new Vector2(.73f,.975f));
            reload=Button(frame.transform,"Refresh","",()=>Request("state"),new Vector2(.735f,.895f),new Vector2(.8f,.98f));
            DLWCharacterSwitcherRuntime.CharacterActionIcon(reload,"refresh",new Vector2(.735f,.895f),new Vector2(.8f,.98f),Cyan);
            minimize=Button(frame.transform,"Minimize","",Minimize,new Vector2(.815f,.895f),new Vector2(.88f,.98f));
            DLWCharacterSwitcherRuntime.CharacterActionIcon(minimize,"minimize",new Vector2(.815f,.895f),new Vector2(.88f,.98f),Cyan);
            exit=Button(frame.transform,"Close","",Exit,new Vector2(.9f,.895f),new Vector2(.965f,.98f));
            DLWCharacterSwitcherRuntime.CharacterActionIcon(exit,"close",new Vector2(.9f,.895f),new Vector2(.965f,.98f),Gold);
            for(int i=0;i<3;i++)
            {
                int index=i;float x=.035f+i*.318f;
                instructors[i]=Button(frame.transform,"Instructor_"+SkillIds[i],Titles[i]+"\n"+Mentors[i],()=>Select(index),new Vector2(x,.765f),new Vector2(x+.3f,.865f));
                instructors[i].GetComponentInChildren<TMP_Text>().fontSize=25;
                DLWObjectActionRuntime.BindQuestTab(instructors[i],()=>Available(index),()=>Active(index));
            }
            var area = new GameObject("LessonArea",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            area.transform.SetParent(frame.transform,false);
            DLWMarketUi.SetAnchors(area.rectTransform,new Vector2(.035f,.23f),new Vector2(.965f,.73f));
            DLWPhoneHudStyle.GlassPanel(area,24f);
            var portraitArea = new GameObject("InstructorPortraitArea", typeof(RectTransform)).GetComponent<RectTransform>();
            portraitArea.SetParent(area.transform, false);
            DLWMarketUi.SetAnchors(portraitArea, new Vector2(.025f,.31f), new Vector2(.265f,.94f));
            var square = new GameObject("InstructorAvatar", typeof(RectTransform)).GetComponent<RectTransform>();
            square.SetParent(portraitArea, false);
            var aspect = square.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent; aspect.aspectRatio = 1f;
            var picture = new GameObject("PictureWindow", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            picture.SetParent(square, false);
            DLWMarketUi.SetAnchors(picture, new Vector2(.075f,.075f), new Vector2(.925f,.925f));
            mentorBackground = PortraitLayer(picture, "InstructorBackground");
            mentorPortrait = PortraitLayer(picture, "InstructorPortrait");
            DLWDialoguePortraitFrame.Decorate(square);
            mentorName=Text(area.transform,"InstructorName","",28,new Vector2(.02f,.16f),new Vector2(.27f,.29f));
            mentorName.alignment=TextAlignmentOptions.Center;mentorName.color=Gold;
            mentorRole=Text(area.transform,"InstructorRole","",22,new Vector2(.02f,.025f),new Vector2(.27f,.15f));
            mentorRole.alignment=TextAlignmentOptions.Center;
            var scrollArea=new GameObject("LessonScroll",typeof(RectTransform),typeof(ScrollRect)).GetComponent<RectTransform>();
            scrollArea.SetParent(area.transform,false);
            DLWMarketUi.SetAnchors(scrollArea,new Vector2(.30f,.44f),new Vector2(.97f,.94f));
            speechScroll=scrollArea.GetComponent<ScrollRect>();
            var viewport=new GameObject("Viewport",typeof(RectTransform),typeof(Image),typeof(RectMask2D)).GetComponent<RectTransform>();
            viewport.SetParent(scrollArea,false);DLWMarketUi.Stretch(viewport,Vector2.zero,Vector2.zero);
            viewport.GetComponent<Image>().color=new Color(0,0,0,.001f);
            speech=Text(viewport,"Lesson","",28,Vector2.up,Vector2.one);speech.rectTransform.pivot=Vector2.up;
            speech.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            speechScroll.viewport=viewport;speechScroll.content=speech.rectTransform;speechScroll.horizontal=false;
            speechScroll.movementType=ScrollRect.MovementType.Clamped;
            for (int i=0;i<replies.Length;i++)
            {
                int index=i;
                replies[i]=Button(area.transform,"DialogueChoice"+i,"",()=>ChooseReply(index),
                    new Vector2(.30f,.285f-i*.125f),new Vector2(.97f,.395f-i*.125f));
                replyLabels[i]=replies[i].GetComponentInChildren<TMP_Text>();
                replyLabels[i].fontSize=23;
            }
            notice=Text(frame.transform,"Notice","",24,new Vector2(.045f,.14f),new Vector2(.96f,.215f));notice.color=Gold;
            balance=Text(frame.transform,"Balance","",22,new Vector2(.045f,.035f),new Vector2(.39f,.13f));
            primary=Button(frame.transform,"LessonAction","",Act,new Vector2(.42f,.035f),new Vector2(.965f,.13f));
            primary.GetComponentInChildren<TMP_Text>().fontSize=27;
            restore=Button(ui,"RestoreTransportTraining","УЧЕБНЫЙ ЦЕНТР",Restore,new Vector2(.34f,.025f),new Vector2(.66f,.115f));
            DLWObjectActionRuntime.Bind(restore.gameObject,restore,ui,station,"Учебный центр Лантера","Развернуть обучение. Персонаж остаётся внутри станции.","expand");
            UpdatePortrait();
            window.SetActive(false);restore.gameObject.SetActive(false);
        }
        private void Update()
        {
            if(world==null||window==null)return;
            string cid=DLWOnlineCharacterRosterService.ActiveCharacterId,token=ProfileService.GetCurrentSessionToken();
            if(character!=cid||session!=token)
            {
                generation++;pending=false;state=null;message="";nextRead=0;
                entry?.Cancel();Dismiss();character=cid;session=token;
            }
            if(player==null)player=world.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            bool online=DLWOnlineWorldRuntime.CanUseServerWorld&&!DLWOnlineWorldRuntime.IsObservingContract;
            if(!online&&entry!=null&&entry.Busy)entry.Cancel();
            bool nearby=player!=null&&Vector2.Distance(world.InverseTransformPoint(player.transform.position),world.InverseTransformPoint(station.position))<=1200f;
            prompt.SetActive(online&&nearby&&!entry.Busy);
            if(online&&!pending&&!string.IsNullOrEmpty(character)&&Time.unscaledTime>=nextRead&&(nearby||Docked))Request("state");
        }
        private void Enter()
        {
            if(pending||player==null||entry.Busy)return;
            if(mapButton==null)foreach(var button in ui.GetComponentsInChildren<Button>(true))if(button.name=="OpenImperialMap"){mapButton=button;break;}
            entry.Begin(player,station,world,mapButton,()=>{
                window.SetActive(true);window.transform.SetAsLastSibling();
                Render();Request("state");
            },Dismiss);
        }
        private void Dismiss()
        {
            generation++;pending=false;
            dialogueNode="greeting";showingTraining=false;
            if(window!=null)window.SetActive(false);
            if(restore!=null)restore.gameObject.SetActive(false);
        }
        private void Exit(){if(pending)return;Dismiss();if(!entry.Exit())entry.Cancel();}
        private void Minimize()
        {
            if(pending||!Docked)return;entry.SetWindowMinimized(true);
            window.SetActive(false);restore.gameObject.SetActive(true);
        }
        private void Restore()
        {
            if(!Docked){Dismiss();return;}entry.SetWindowMinimized(false);
            restore.gameObject.SetActive(false);window.SetActive(true);window.transform.SetAsLastSibling();Render();
        }
        private void Select(int index)
        {
            if(pending)return;selected=index;message="";dialogueNode="greeting";showingTraining=false;
            UpdatePortrait();Render();ResetSpeechScroll();
        }
        private void UpdatePortrait()
        {
            var profile=CurrentMentor;
            mentorPortrait.sprite=ProfileAvatarBuilderCatalog.GetPortraitSprite(profile?.portrait);
            mentorBackground.sprite=ProfileAvatarBuilderCatalog.GetBackgroundSprite(profile?.background);
            mentorPortrait.enabled=mentorPortrait.sprite!=null;
            mentorBackground.enabled=mentorBackground.sprite!=null;
            mentorRole.text=profile?.role??Titles[selected];
        }
        private DialogueNode CurrentDialogue => CurrentMentor?.nodes == null ? null
            : Array.Find(CurrentMentor.nodes, value => value != null && value.id == dialogueNode);
        private void ChooseReply(int index)
        {
            if(pending||!Docked)return;
            if(showingTraining){showingTraining=false;dialogueNode="greeting";}
            else
            {
                var choices=CurrentDialogue?.choices;
                if(choices==null||index>=choices.Length||choices[index]==null)return;
                string target=choices[index].target;
                if(CurrentMentor?.nodes==null||!Array.Exists(CurrentMentor.nodes,node=>node!=null&&node.id==target))return;
                dialogueNode=target;
            }
            message="";Render();ResetSpeechScroll();
        }
        private void ResetSpeechScroll()
        {
            Canvas.ForceUpdateCanvases();speechScroll.StopMovement();speechScroll.verticalNormalizedPosition=1;
        }
        private void Act()
        {
            var lesson=state?.Lesson(SkillIds[selected]);if(lesson==null||pending||!Docked)return;
            if(!showingTraining)
            {
                showingTraining=true;Render();ResetSpeechScroll();
                // Opening a completed lesson must never purchase a paid session.
                if(lesson.unlocked||lesson.briefed)return;
            }
            if(!lesson.unlocked)Request(lesson.briefed?"complete":"brief");
            else if(selected==1&&state.allUnlocked&&state.navigationCanTrain&&!state.nextStageLocked)Request("train");
        }
        private void Request(string operation)
        {
            if(pending||string.IsNullOrEmpty(character)||string.IsNullOrEmpty(session))return;
            if(operation!="state"&&!Docked)return;
            StartCoroutine(Send(operation));
        }
        private IEnumerator Send(string operation)
        {
            pending=true;Render();int requestGeneration=generation;
            string cid=character,token=session;
            var payload=new Payload{token=token,characterId=cid,stationId=StationId,skillId=SkillIds[selected],
                transactionId=Guid.NewGuid().ToString("N"),expectedRevision=state?.revision??0,
                expectedCostSolars=state?.navigationPriceSolars??0};
            byte[] bytes=Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
            DLWTransportTrainingResponse result=null;
            for(int attempt=0;attempt<2;attempt++)
            {
                using var request=new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,Api+operation),"POST");
                request.uploadHandler=new UploadHandlerRaw(bytes);request.downloadHandler=new DownloadHandlerBuffer();request.timeout=8;
                request.SetRequestHeader("Content-Type","application/json");BackendEndpoints.ApplyClientVersionHeaders(request);
                ProfileService.ApplySessionAuthorization(request,token);yield return request.SendWebRequest();
                if(this==null||requestGeneration!=generation||cid!=DLWOnlineCharacterRosterService.ActiveCharacterId||token!=ProfileService.GetCurrentSessionToken())yield break;
                try{result=JsonUtility.FromJson<DLWTransportTrainingResponse>(request.downloadHandler.text);}catch(ArgumentException){}
                if(!BackendEndpoints.RequestFailed(request)||request.responseCode>=400&&request.responseCode<500)break;
            }
            if(requestGeneration!=generation)yield break;pending=false;nextRead=Time.unscaledTime+8;
            if(result?.success==true&&result.state?.characterId==cid&&result.state.stationId==StationId)
            {
                if(state==null||result.state.revision>=state.revision)state=result.state;
                if(result.progress!=null)foreach(var progress in result.progress)if(progress!=null&&!string.IsNullOrEmpty(progress.skillId))
                    DLWOnlineCharacterRosterService.ApplyProfessionProgress(cid,progress,token);
                if(result.wallet!=null&&result.wallet.revision>0)DLWImperialCurrencyService.ApplyServer(result.wallet);
                message=operation=="complete"?"ДОПУСК ПОЛУЧЕН":operation=="train"?"НАВИГАЦИЯ: ОБУЧЕНИЕ ПОДТВЕРЖДЕНО":operation=="brief"?"Выслушайте объяснение и завершите беседу.":"";
            }
            else {message=Error(result?.error);nextRead=Time.unscaledTime+2;}
            Render();
            if(operation=="brief"||operation=="complete"||operation=="train")ResetSpeechScroll();
        }
        private void Render()
        {
            if(window==null)return;
            for(int i=0;i<3;i++){instructors[i].interactable=!pending;instructors[i].image.color=i==selected?new Color(1,.9f,.7f):Color.white;}
            var lesson=state?.Lesson(SkillIds[selected]);
            mentorName.text=CurrentMentor?.name??lesson?.mentor??Mentors[selected];
            string body=lesson==null?"Синхронизация учебного центра…":lesson.unlocked
                ? "Допуск к навыку получен. Накопленное мастерство сохраняется."
                : lesson.briefed?lesson.lesson:"Нажмите «Выслушать наставника», чтобы начать вводную беседу.";
            if(lesson?.unlocked==true&&selected==1)
            {
                body+="\n\nНавигация: "+state.navigationMastery.ToString("0.00")+" / "+state.navigationCeiling.ToString("0.00");
                body+=!state.allUnlocked?"\n\nСначала откройте все три навыка у наставников центра."
                    :state.nextStageLocked?"\n\n"+state.nextStageRequirement
                    :"\n\nПлатное занятие повышает навигацию на "+NavigationGain+". Цена: "+state.navigationPriceSolars+" SOL.";
            }
            else if(lesson?.unlocked==true&&!string.IsNullOrEmpty(lesson.lesson))body+="\n\n"+lesson.lesson;
            var node=CurrentDialogue;
            speech.text=showingTraining?body:node?.text??CurrentMentor?.biography??"Личная беседа пока недоступна. Обучение можно открыть кнопкой ниже.";
            for(int i=0;i<replies.Length;i++)
            {
                var choice=node?.choices!=null&&i<node.choices.Length?node.choices[i]:null;
                bool valid=showingTraining?i==0:choice!=null&&CurrentMentor?.nodes!=null&&
                    Array.Exists(CurrentMentor.nodes,value=>value!=null&&value.id==choice.target);
                replies[i].gameObject.SetActive(valid);
                replies[i].interactable=!pending;
                if(valid)replyLabels[i].text=showingTraining?"Другой вопрос":choice.label;
            }
            balance.text=state==null?"":"Баланс: "+state.walletSolars+" SOL";
            notice.text=!string.IsNullOrEmpty(message)?message:state!=null&&!state.atStation?"Для обучения войдите в учебный центр.":"";
            primary.GetComponentInChildren<TMP_Text>().text=pending?"СВЯЗЬ…":lesson==null?"СИНХРОНИЗАЦИЯ":!showingTraining
                ?lesson.unlocked?"ОБ ОБУЧЕНИИ":lesson.briefed?"ПРОДОЛЖИТЬ ОБУЧЕНИЕ":"ВЫСЛУШАТЬ НАСТАВНИКА":!lesson.unlocked
                ?lesson.briefed?"ЗАВЕРШИТЬ БЕСЕДУ":"ВЫСЛУШАТЬ НАСТАВНИКА"
                :selected==1&&state.allUnlocked&&!state.nextStageLocked?"НАВИГАЦИЯ +"+NavigationGain+" · "+state.navigationPriceSolars+" SOL":selected==1&&state.nextStageLocked?"СЛЕДУЮЩИЙ ЭТАП":"ДОПУСК ПОЛУЧЕН";
            primary.interactable=!pending&&Docked&&state?.atStation==true&&lesson!=null&&
                (!showingTraining||!lesson.unlocked||selected==1&&state.allUnlocked&&state.navigationCanTrain&&!state.nextStageLocked);
            if(showingTraining&&lesson?.unlocked==true&&selected==1&&state.allUnlocked&&!state.navigationCanTrain&&!state.nextStageLocked&&string.IsNullOrEmpty(message))notice.text=Error(state.blockReason);
            reload.interactable=!pending;minimize.interactable=!pending;exit.interactable=!pending;
        }
        private void OnDisable(){generation++;pending=false;entry?.Cancel();Dismiss();}
        private void OnDestroy()
        {
            entry?.Cancel();if(window!=null)Destroy(window);if(prompt!=null)Destroy(prompt);if(restore!=null)Destroy(restore.gameObject);
        }
        private static string Error(string code)=>code=="insufficient-solars"?"Недостаточно SOL для занятия."
            :code=="training-price-changed"?"Стоимость изменилась. Обновите данные перед оплатой."
            :code=="transport-skills-locked"?"Сначала получите все три допуска."
            :code=="next-stage-required"?"Дальнейшая навигация требует следующего квестового этапа."
            :code=="station-out-of-range"||code=="wrong-station"?"Обучение доступно внутри учебного центра Лантера."
            :code=="character-inactive"?"Переключитесь на этого персонажа."
            :code=="character-busy"?"Завершите текущее действие персонажа."
            :code=="training-revision-conflict"?"Учебный прогресс изменился. Обновляем данные."
            :code=="conversation-required"?"Сначала выслушайте объяснение наставника."
            :"Действие не подтверждено. Обновите данные и повторите попытку.";
        private static TMP_Text Text(Transform parent,string name,string text,float size,Vector2 min,Vector2 max)
            =>DLWIceStationWindow.Text(parent,name,text,size,min,max);
        private static Image PortraitLayer(RectTransform parent,string name)
        {
            var image=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent,false);DLWMarketUi.Stretch(image.rectTransform,Vector2.zero,Vector2.zero);
            image.raycastTarget=false;image.preserveAspect=true;return image;
        }
        private static Button Button(Transform parent,string name,string text,UnityEngine.Events.UnityAction action,Vector2 min,Vector2 max)
        {
            var button=DLWIceStationWindow.Button(parent,name,text,action);DLWMarketUi.SetAnchors(button.image.rectTransform,min,max);return button;
        }
    }
}
