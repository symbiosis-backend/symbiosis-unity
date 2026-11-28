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
    [Serializable] internal sealed class DLWEducationFoundation { public string foundationId,title; public string[] skillIds; }
    [Serializable] internal sealed class DLWEducationLesson { public string id; public long startedAtMs,endsAtMs; }
    [Serializable] internal sealed class DLWEducationSkill { public string skillId; public bool unlocked; public float mastery,xp; }
    [Serializable] internal sealed class DLWEducationState
    {
        public string characterId,childId,foundationId,claimedSkillId,blockReason;
        public long revision,serverTimeMs;
        public int preparation,bonusPoints,claimPoints;
        public bool directionLocked,adult,atStation,canStart,canClaim;
        public DLWEducationLesson lesson;
        public DLWEducationFoundation[] foundations;
        public DLWEducationSkill[] skills;
    }
    [Serializable] internal sealed class DLWEducationResponse { public bool success; public string error; public DLWEducationState state; }
    internal sealed class DLWFamilyEducationView : MonoBehaviour
    {
        [Serializable] private sealed class Payload
        { public string token,characterId,childId,stationId,transactionId,foundationId,skillId; public long expectedRevision; }
        private RectTransform root,foundationList,skillList;
        private TMP_Text target,summary,notice,timer;
        private Button action,previous,next;
        private Func<DLWFamilyChild[]> children;
        private Func<bool> docked;
        private DLWEducationState state;
        private string actor,session,childId,selectedSkill,error;
        private int generation;
        private float nextRead,receivedAt;
        internal bool Pending { get; private set; }
        internal bool Visible => root!=null&&root.gameObject.activeInHierarchy;
        internal static DLWFamilyEducationView Create(RectTransform parent,Func<DLWFamilyChild[]> values,Func<bool> inside)
        {
            var go=new GameObject("FamilyEducationView",typeof(RectTransform),typeof(DLWFamilyEducationView));go.transform.SetParent(parent,false);
            var view=go.GetComponent<DLWFamilyEducationView>();view.root=go.transform as RectTransform;view.children=values;view.docked=inside;
            DLWMarketUi.SetAnchors(view.root,new Vector2(.03f,.18f),new Vector2(.97f,.78f));view.Build();go.SetActive(false);return view;
        }
        private void Build()
        {
            var surface=root.gameObject.AddComponent<Image>();DLWPhoneHudStyle.GlassPanel(surface,24);
            previous=Button(root,"PreviousChild","‹",()=>Cycle(-1),new Vector2(.02f,.84f),new Vector2(.09f,.97f));
            next=Button(root,"NextChild","›",()=>Cycle(1),new Vector2(.91f,.84f),new Vector2(.98f,.97f));
            target=Text(root,"FamilyMember","",27,new Vector2(.11f,.84f),new Vector2(.89f,.97f));target.alignment=TextAlignmentOptions.Center;
            foundationList=List(root,"Foundations",new Vector2(.02f,.15f),new Vector2(.40f,.80f));
            summary=Text(root,"Preparation","",25,new Vector2(.43f,.57f),new Vector2(.98f,.80f));
            timer=Text(root,"LessonTimer","",22,new Vector2(.43f,.44f),new Vector2(.98f,.57f));
            skillList=List(root,"Professions",new Vector2(.43f,.15f),new Vector2(.98f,.43f));
            notice=Text(root,"EducationNotice","",20,new Vector2(.02f,.02f),new Vector2(.51f,.13f));
            action=Button(root,"EducationAction","НАЧАТЬ ЗАНЯТИЕ",Act,new Vector2(.54f,.025f),new Vector2(.98f,.12f));
        }
        internal void SetVisible(bool value)
        {
            if(!value){generation++;Pending=false;StopAllCoroutines();}
            root.gameObject.SetActive(value);if(value){nextRead=0;Tick();}
        }
        internal void Tick()
        {
            if(!Visible)return;
            var cid=DLWOnlineCharacterRosterService.ActiveCharacterId;var token=ProfileService.GetCurrentSessionToken();
            if(actor!=cid||session!=token){generation++;Pending=false;state=null;actor=cid;session=token;childId=null;selectedSkill=null;nextRead=0;}
            var family=children?.Invoke()??Array.Empty<DLWFamilyChild>();
            if(Array.Find(family,c=>c!=null&&c.characterId==childId)==null)
            {childId=Array.Find(family,c=>c!=null)?.characterId;state=null;selectedSkill=null;nextRead=0;}
            if(!Pending&&docked()&&!string.IsNullOrEmpty(childId)&&Time.unscaledTime>=nextRead)Request("state");
            UpdateTimer();if(state==null&&!Pending)Render();
        }
        private void Cycle(int step)
        {
            if(Pending)return;var family=children?.Invoke()??Array.Empty<DLWFamilyChild>();if(family.Length<1)return;
            int index=Array.FindIndex(family,c=>c!=null&&c.characterId==childId);
            for(int i=1;i<=family.Length;i++){var value=family[(index+step*i+family.Length*2)%family.Length];if(value==null)continue;childId=value.characterId;break;}
            generation++;state=null;selectedSkill=null;error=null;nextRead=0;Tick();
        }
        private void Act(){if(state==null)return;Request(state.adult?"claim":"start");}
        private void Request(string operation,string foundation=null)
        {if(Pending||!docked()||string.IsNullOrEmpty(childId)||string.IsNullOrEmpty(session))return;StartCoroutine(Send(operation,foundation,generation));}
        private IEnumerator Send(string operation,string foundation,int epoch)
        {
            Pending=true;Render();var cid=actor;var token=session;var targetId=childId;
            var payload=new Payload{token=token,characterId=cid,childId=targetId,stationId=DLWFamilyGuardianshipRuntime.StationId,
                transactionId=Guid.NewGuid().ToString("N"),expectedRevision=state?.revision??0,foundationId=foundation,skillId=selectedSkill};
            byte[] bytes=Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));DLWEducationResponse result=null;
            for(int attempt=0;attempt<2;attempt++)
            {
                using var request=new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,"/dynasty/world/family-education/"+operation),"POST");
                request.uploadHandler=new UploadHandlerRaw(bytes);request.downloadHandler=new DownloadHandlerBuffer();request.timeout=8;
                request.SetRequestHeader("Content-Type","application/json");BackendEndpoints.ApplyClientVersionHeaders(request);ProfileService.ApplySessionAuthorization(request,token);
                yield return request.SendWebRequest();
                if(epoch!=generation||cid!=DLWOnlineCharacterRosterService.ActiveCharacterId||token!=ProfileService.GetCurrentSessionToken()||targetId!=childId)yield break;
                try{result=JsonUtility.FromJson<DLWEducationResponse>(request.downloadHandler.text);}catch(ArgumentException){}
                if(!BackendEndpoints.RequestFailed(request)||request.responseCode>=400&&request.responseCode<500)break;
            }
            Pending=false;nextRead=Time.unscaledTime+8;
            if(result?.success==true&&result.state?.characterId==cid&&result.state.childId==targetId)
            {
                if(state==null||result.state.revision>=state.revision){state=result.state;receivedAt=Time.unscaledTime;}
                if(state.lesson!=null&&string.IsNullOrEmpty(state.lesson.id))state.lesson=null;
                error=null;
                if(operation=="claim")StartCoroutine(DLWOnlineCharacterRosterService.Refresh((ok,message)=>{}));
            }
            else{error=Error(result?.error);nextRead=Time.unscaledTime+2;}
            Render();
        }
        private void UpdateTimer()
        {
            if(state?.lesson==null||string.IsNullOrEmpty(state.lesson.id)){timer.text=state?.adult==true?"Подготовка сохранена до выбора профессии.":"Одно занятие — 1 час. Продолжается после выхода.";return;}
            double now=state.serverTimeMs+(Time.unscaledTime-receivedAt)*1000;
            var remaining=TimeSpan.FromMilliseconds(Math.Max(0,state.lesson.endsAtMs-now));
            timer.text=remaining.TotalSeconds>0?"Занятие · осталось "+remaining.ToString(@"hh\:mm\:ss"):"Завершение занятия подтверждает сервер…";
        }
        private void Render()
        {
            var family=children?.Invoke()??Array.Empty<DLWFamilyChild>();var member=Array.Find(family,c=>c!=null&&c.characterId==childId);
            target.text=member==null?"Пока нет детей в семье":member.nickname+" · "+(state?.adult==true?"Совершеннолетие":member.age+" лет");
            previous.interactable=next.interactable=!Pending&&family.Length>1;Clear(foundationList);Clear(skillList);
            foreach(var f in state?.foundations??Array.Empty<DLWEducationFoundation>())
            {
                if(f==null)continue;string id=f.foundationId;
                var b=Row(foundationList,"Foundation_"+id,(state.foundationId==id?"✓ ":"")+f.title,()=>Request("choose",id));
                b.interactable=!Pending&&docked()&&state.atStation&&!state.adult&&!state.directionLocked;
            }
            summary.text=state==null?"Выберите члена семьи для обучения.":"Подготовка: "+state.preparation+" / 10\nБонус к одной профессии: +"+state.bonusPoints+
                "\n4 занятия: +1 · 7: +2 · 10: +3";
            if(state!=null)
                foreach(var skill in state.skills??Array.Empty<DLWEducationSkill>())
                {
                    if(skill==null)continue;string id=skill.skillId;
                    var b=Row(skillList,"ClaimSkill_"+id,(id==selectedSkill?"✓ ":"")+DLWCharacterAptitudePresentation.SkillName(id)+(state.adult&&!skill.unlocked?" · сначала откройте навык":""),()=>{selectedSkill=id;Render();});
                    b.interactable=state.adult&&!Pending&&skill.unlocked&&skill.mastery<100&&string.IsNullOrEmpty(state.claimedSkillId);
                }
            bool claimed=!string.IsNullOrEmpty(state?.claimedSkillId);
            action.GetComponentInChildren<TMP_Text>().text=claimed?"БОНУС ПОЛУЧЕН":state?.adult==true?"ПРИМЕНИТЬ +"+state.bonusPoints:"НАЧАТЬ ЗАНЯТИЕ · 1 ЧАС";
            action.interactable=!Pending&&docked()&&state?.atStation==true&&!claimed&&(state.adult?state.canClaim&&!string.IsNullOrEmpty(selectedSkill):state.canStart);
            notice.text=error??(claimed?"Бонус применён к навыку «"+DLWCharacterAptitudePresentation.SkillName(state.claimedSkillId)+"».":state!=null&&!string.IsNullOrEmpty(state.blockReason)?Error(state.blockReason):state?.adult==false?"Первое занятие закрепит основу. Бонус — после 18 лет к одной из профессий справа.":"Без оплаты. Обучение не снимает замки навыков.");
            UpdateTimer();
        }
        private static string Error(string code)=>code=="education-foundation-required"?"Выберите одну образовательную основу.":
            code=="education-lesson-active"?"Занятие продолжается, в том числе после выхода.":code=="education-complete"?"Подготовка завершена. Бонус сохранён до совершеннолетия.":
            code=="education-no-bonus"?"Для первого бонуса нужны четыре завершённых занятия.":code=="education-direction-locked"?"Первое занятие уже закрепило выбранную основу.":
            string.IsNullOrEmpty(code)?"Не удалось обновить обучение. Повторите попытку.":
            code.Contains("busy")?"Сейчас уже идёт занятие или другое действие.":code.Contains("locked")?"Сначала откройте подходящий профессиональный навык.":
            code.Contains("adult")?"Бонус к профессии доступен после совершеннолетия.":code.Contains("revision")?"Сведения изменились. Обновляем обучение.":
            code.Contains("station")?"Продолжите обучение в Доме будущего.":"Действие не подтверждено. Обновите сведения.";
        private static void Clear(RectTransform r){for(int i=r.childCount-1;i>=0;i--){var go=r.GetChild(i).gameObject;go.SetActive(false);Destroy(go);}}
        private static TMP_Text Text(Transform p,string name,string value,float size,Vector2 min,Vector2 max)=>DLWIceStationWindow.Text(p,name,value,size,min,max);
        private static Button Button(Transform p,string name,string value,UnityEngine.Events.UnityAction callback,Vector2 min,Vector2 max){var b=DLWIceStationWindow.Button(p,name,value,callback);DLWMarketUi.SetAnchors(b.image.rectTransform,min,max);b.GetComponentInChildren<TMP_Text>().fontSize=23;return b;}
        private static Button Row(RectTransform p,string name,string value,UnityEngine.Events.UnityAction callback){var b=Button(p,name,value,callback,Vector2.zero,Vector2.one);b.gameObject.AddComponent<LayoutElement>().preferredHeight=64;return b;}
        private static RectTransform List(RectTransform parent,string name,Vector2 min,Vector2 max)
        {
            var viewport=new GameObject(name,typeof(RectTransform),typeof(Image),typeof(RectMask2D),typeof(ScrollRect)).GetComponent<RectTransform>();viewport.SetParent(parent,false);DLWMarketUi.SetAnchors(viewport,min,max);viewport.GetComponent<Image>().color=new Color(0,0,0,.001f);
            var content=new GameObject("Content",typeof(RectTransform),typeof(VerticalLayoutGroup),typeof(ContentSizeFitter)).GetComponent<RectTransform>();content.SetParent(viewport,false);content.anchorMin=Vector2.up;content.anchorMax=Vector2.one;content.pivot=Vector2.up;content.sizeDelta=Vector2.zero;
            var layout=content.GetComponent<VerticalLayoutGroup>();layout.childControlWidth=layout.childControlHeight=true;layout.childForceExpandHeight=false;layout.spacing=8;content.GetComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            var scroll=viewport.GetComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=content;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;return content;
        }
    }
}
