using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [Serializable] internal sealed class DLWGeoObject
    {
        public string id,locationId,name,resourceId,composition,elements,sampleSite;
        public float x,y,size;
        public int grade,total,remaining,stock;
        public bool training,researched,marked,surveyed,sampled,shared;
        public double markedAt,expiresAt;
        public int lifetimeSeconds;
    }
    [Serializable] internal sealed class DLWGeoStation { public string stationId,name,locationId,kind; public float x,y,radius; public bool researched; }
    [Serializable] internal sealed class DLWGeoJob { public string action,objectId,stationId,locationId,sampleSite; public double startedAt,endsAt,cycleMs; public bool training,rescan,repeat; public string[] scanObjectIds; }
    [Serializable] internal sealed class DLWGeoState
    {
        public string characterId,mentor,stationId,locationId,lesson,stepTitle,scannerItemId,scannerInstanceId;
        public int stage; public long revision; public double serverNow;
        public bool started,briefed,proof,completed,unlocked,canStart,cryoUnlocked,oreUnlocked,scannerOwned,scannerRewardPending;
        public DLWGeoObject[] objects; public DLWGeoStation[] stations; public DLWGeoJob job;
        internal void Normalize()
        {
            // JsonUtility can materialize an inline object for JSON null. Only a named
            // server action represents a job; an empty DTO must not lock the scanner.
            if(job!=null&&string.IsNullOrEmpty(job.action))job=null;
        }
    }
    [Serializable] internal sealed class DLWGeoResponse
    { public bool success; public string error; public DLWGeoState state; public DLWProfessionSkillProgress[] progress; public DLWOnlineCapsuleCargoSnapshot capsuleCargo; }
    internal static class DLWGeologyService
    {
        internal const string Shortcut="skill:prospecting";
        internal const string Nika="ResourceStation_01_Lithos";
        private static DLWGeoState cached; private static string session;
        internal static event Action Changed;
        private static int inventoryEpoch;
        private static readonly Dictionary<string,int> inventoryTransfers=new Dictionary<string,int>();
        private static string InventoryScope=>ProfileService.GetCurrentSessionToken()+":"+DLWOnlineCharacterRosterService.ActiveCharacterId;
        private static bool InventoryTransferPending=>inventoryTransfers.ContainsKey(InventoryScope);
        internal static void InvalidateScannerInventory()
        {
            inventoryEpoch++;
            if(Current!=null)Current.scannerOwned=false;
            Changed?.Invoke();
            DLWGeologyRuntime.RequestInventoryRefresh();
        }
        internal static IDisposable BeginScannerInventoryTransfer()
        {
            string scope=InventoryScope;
            inventoryTransfers.TryGetValue(scope,out int count);inventoryTransfers[scope]=count+1;
            InvalidateScannerInventory();
            return new InventoryTransferLease(scope);
        }
        private sealed class InventoryTransferLease : IDisposable
        {
            private string scope;
            internal InventoryTransferLease(string value){scope=value;}
            public void Dispose()
            {
                if(scope==null)return;
                string key=scope;scope=null;
                if(inventoryTransfers.TryGetValue(key,out int count))
                {if(count<=1)inventoryTransfers.Remove(key);else inventoryTransfers[key]=count-1;}
                if(key==InventoryScope)InvalidateScannerInventory();
            }
        }

        internal static DLWGeoState Current => cached!=null && session==ProfileService.GetCurrentSessionToken() && cached.characterId==DLWOnlineCharacterRosterService.ActiveCharacterId ? cached : null;
        [Serializable] private sealed class Payload
        { public string token,characterId,transactionId,objectId,stationId,locationId,sampleSite; public long expectedRevision; public bool repeat; }
        internal static IEnumerator Send(string op,Action<DLWGeoResponse> done,string objectId=null,string stationId=null,string locationId=null,string sampleSite=null,bool repeat=false)
        {
            string token=ProfileService.GetCurrentSessionToken(),cid=DLWOnlineCharacterRosterService.ActiveCharacterId;
            if(string.IsNullOrEmpty(token)||string.IsNullOrEmpty(cid)){done?.Invoke(null);yield break;}
            var p=new Payload {token=token,characterId=cid,transactionId=Guid.NewGuid().ToString("N"),objectId=objectId,stationId=stationId,locationId=locationId,sampleSite=sampleSite,expectedRevision=Current?.revision??0,repeat=repeat};
            int requestInventoryEpoch=inventoryEpoch;
            byte[] body=Encoding.UTF8.GetBytes(JsonUtility.ToJson(p));
            for(int attempt=0;attempt<2;attempt++)
            {
                using var request=new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,"/dynasty/world/geology/"+op),"POST");
                request.uploadHandler=new UploadHandlerRaw(body);request.downloadHandler=new DownloadHandlerBuffer();request.timeout=10;
                request.SetRequestHeader("Content-Type","application/json");BackendEndpoints.ApplyClientVersionHeaders(request);ProfileService.ApplySessionAuthorization(request,token);
                yield return request.SendWebRequest();
                if(token!=ProfileService.GetCurrentSessionToken()||cid!=DLWOnlineCharacterRosterService.ActiveCharacterId){done?.Invoke(null);yield break;}
                DLWGeoResponse r=null;try{r=JsonUtility.FromJson<DLWGeoResponse>(request.downloadHandler.text);}catch(ArgumentException){}
                r?.state?.Normalize();
                if(requestInventoryEpoch!=inventoryEpoch){done?.Invoke(null);yield break;}
                if(InventoryTransferPending&&r?.state!=null)r.state.scannerOwned=false;
                if(r!=null&&r.success&&r.state?.characterId==cid)
                {
                    bool inventoryBecameAvailable=Current?.scannerOwned!=true&&r.state.scannerOwned;
                    if(Current==null||r.state.revision>=Current.revision){cached=r.state;session=token;Changed?.Invoke();}
                    else r.state=Current;
                    if(r.progress!=null)foreach(var skill in r.progress)
                    {
                        DLWProfessionSkillProgress old=null;
                        if(DLWOnlineCharacterRosterService.TryGetActive(out var active)&&active.professionSkills!=null)old=Array.Find(active.professionSkills,x=>x.skillId==skill.skillId);
                        if(old==null||old.revision!=skill.revision||old.unlocked!=skill.unlocked)DLWOnlineCharacterRosterService.ApplyProfessionProgress(cid,skill,token);
                    }
                    if(r.capsuleCargo!=null)DLWOnlineCapsuleCargoRuntime.Apply(r.capsuleCargo);
                    if(op=="report"||inventoryBecameAvailable)DLWCharacterCharacteristicsRuntime.RefreshInventoryIfOpen();
                    done?.Invoke(r);yield break;
                }
                if(request.responseCode>=400&&request.responseCode<500){done?.Invoke(r);yield break;}
            }
            done?.Invoke(null);
        }
        internal static bool AvailableAt(string id)=>Current!=null&&Current.canStart&&id==Nika;
        internal static bool ActiveAt(string id)=>Current!=null&&Current.started&&!Current.completed&&Current.stationId==id;
        internal static bool ScannerUnlocked=>Current?.completed==true&&Current.unlocked&&DLWOnlineCharacterRosterService.TryGetActive(out var c)&&DLWProfessionProgress.IsUnlocked(c.professionSkills,"prospecting");
        internal static bool ScannerAvailable=>ScannerUnlocked&&Current.scannerOwned&&!InventoryTransferPending;
        internal static string ScannerRequirement=>Current?.scannerRewardPending==true
            ? "Освободите один слот в инвентаре персонажа: сканер за пройденное обучение будет выдан автоматически."
            : ScannerUnlocked ? "Для работы нужен предмет «Геосканер Контур I» в инвентаре этого персонажа. Если прибор хранится в соте, перенесите его обратно."
            : "Пройдите обучение у Ники и получите допуск к геологоразведке.";
        internal static string Describe(DLWGeoState s)
        {
            if(s==null)return "Синхронизация геологического реестра…";
            if(s.completed&&s.scannerRewardPending)return "СКАНЕР ОЖИДАЕТ ВЫДАЧИ\n\n"+ScannerRequirement;
            if(s.completed&&!s.scannerOwned)return "ГЕОЛОГОРАЗВЕДКА ОТКРЫТА\n\n"+ScannerRequirement;
            if(s.completed)return "НАГРАДА ПОЛУЧЕНА · ГЕОСКАНЕР «КОНТУР I»\n\nНика открыла геологоразведку и выдаёт прибор первого поколения в личный инвентарь. Для работы держите сканер в инвентаре этого персонажа. В профессиях выберите «Геологоразведка» и перетащите значок из «Активных способностей» в свободный слот панели игрока. Нажмите значок, чтобы открыть сканер.\n\nМастерство растёт от самостоятельных исследований.";
            if(!s.started&&!s.canStart)return "СНАЧАЛА ПОЛУЧИТЕ ДВА ДОПУСКА\n\n"+DLWPhoneHudStyle.QuestStepMark(s.cryoUnlocked)+"Криодобыча\n"+DLWPhoneHudStyle.QuestStepMark(s.oreUnlocked)+"Рудная добыча\n\nСнимите оба замка через обучение на добывающих станциях. Уровень навыков не важен: после этого Ника Сай на Литосе предложит геологоразведку.";
            if(!s.started)return "«ОТ СИГНАЛА ДО МЕСТОРОЖДЕНИЯ»\n\nПоговорите с Никой Сай на Литосе в Каменном Сердце. Шесть наставников объяснят путь от сигнала до добычи. Завершите все беседы и вернитесь к Нике за рабочим геосканером «Контур I».";
            string[] names={"Ника · сканирование","Илья · исследование","Глеб · отметка цели","Арсен · обследование","Лея · анализ пробы","Таир · первая добыча"};
            var text=new StringBuilder(DescribeCurrentStep(s)).Append("\n\nЭТАПЫ ОБУЧЕНИЯ\n");
            for(int i=0;i<names.Length;i++)text.Append(DLWPhoneHudStyle.QuestStepMark(i<s.stage)).Append(names[i]).Append('\n');
            return text.ToString();
        }
        internal static string MentorSpeech(DLWGeoState s,string station)
        {
            if(s==null)return Describe(s);
            if(station==Nika&&!s.started&&s.canStart)return "Ты уже получил допуски к рудной и криодобыче. Теперь разберём, как искать собственные месторождения. Я и ещё пять специалистов объясним тебе каждый этап.\n\nДля этого задания достаточно поговорить с нами. После всех бесед вернись ко мне на Литос: в награду получишь рабочий геосканер «Контур I».";
            if(!s.started||s.completed)return DescribeCurrentStep(s);
            if(station!=s.stationId)
            {
                string[] mentors={Nika,"ResourceStation_03_Ferrum","ResourceStation_04_Monolith","ImperialWaterIceStation","ImperialClathrateStation","ImperialAmmoniaStation"};
                int index=Array.IndexOf(mentors,station);
                string explanation=index>=0&&index<s.stage?"Наша беседа уже завершена и сохранена.":"Моя беседа будет позже. Сначала поговори с текущим наставником.";
                return explanation+"\n\nСейчас тебя ждёт "+s.mentor+" · "+DLWIceStationLore.Name(s.stationId)+" · "+(s.locationId=="16"?"Каменное Сердце":"Белое Безмолвие")+".\n\nОткрой это задание в журнале и нажми значок навигации — корабль направится к нужной станции.";
            }
            if(s.stage>=6)return "Ты поговорил со всеми шестью наставниками. Теперь тебе знаком путь от первого сигнала до добычи.\n\nЯ подготовила твою награду — рабочий геосканер «Контур I». Это первое поколение: он обнаруживает стационарные объекты и ресурсные сигналы, но не показывает корабли и людей.\n\nОсвободи один слот в личном инвентаре и нажми «Получить геосканер». Прибор нужно носить с собой; он не расходуется при сканировании. Затем открой профессии → «Геологоразведка» и перетащи значок из «Активных способностей» в свободный слот панели игрока.";
            if(!s.briefed&&!s.proof)return "Ника направила тебя ко мне. Поговорим об этапе «"+s.stepTitle+"». Нажми «Выслушать объяснение»: я расскажу, как он устроен.";
            switch(s.stage)
            {
                case 0:return "Начинаем со сканирования сектора. Когда получишь сканер, открой его значком на панели и нажми «Сканировать». Обзор длится десять секунд: на мини-карте постепенно появляются неизвестные сигналы. Зелёный вопрос в синем круге означает, что объект ещё не изучен.\n\nСигнал показывает, где искать, но не обещает ценный ресурс. «Контур I» не видит корабли, NPC и игроков.\n\nТеперь отправляйся к Илье Веку на Феррум, здесь же в Каменном Сердце. Он объяснит дистанционное исследование.";
                case 1:return "Найти сигнал — только начало. В сканере выбираешь неизвестную цель и нажимаешь «Исследовать». Прибор определяет тип объекта, примерный размер и предполагаемый состав. Сведения появятся в верхнем правом блоке, а линия покажет, к какому сигналу они относятся.\n\nПредполагаемый состав ещё нужно проверить пробой. Не принимай его за точный запас.\n\nДальше поговори с Глебом Рудиным на Монолите, в Каменном Сердце. Он объяснит отметку цели.";
                case 2:return "После исследования выбери подходящий объект и нажми «Отметить для разработки». Сканер закроется, объект станет виден в основном мире, а корабль получит маршрут к нему.\n\nОтметка сохраняет выбранную цель и её координаты. Она ещё не подтверждает богатство месторождения.\n\nТеперь лети в Белое Безмолвие, к Арсену Рею на Белый исток. Он расскажет об обследовании на месте.";
                case 3:return "Когда цель отмечена, к ней нужно подлететь. На расстоянии виден общий сигнал; вблизи можно обследовать поверхность и выбрать участок для пробы — поверхность или свежий скол.\n\nСначала осмотри объект, затем бери пробу из выбранного места. Так ты будешь знать, откуда получены результаты.\n\nОб анализе поговори с Леей Восс на Спящем огне, здесь же в Белом Безмолвии.";
                case 4:return "После обследования рядом с объектом появится действие «Взять и проанализировать пробу». Анализ уточнит элементы, полезную долю и оценочный запас.\n\nПомни: проба относится к выбранному участку. Её результат не означает, что всё тело совершенно однородно.\n\nОстаётся добыча. Отправляйся к Таиру Ренну на Холодный контур в Белом Безмолвии.";
                default:return "Когда объект обследован и проба изучена, можно начинать добычу. Подлети и нажми «Добывать»: корабль закрепится на объекте на время цикла. Нужен допуск к соответствующему виду добычи.\n\nЗапас такого объекта конечен. Собранное остаётся на нём, пока ты не нажмёшь «Забрать в трюм»; вместимость корабля ограничивает перенос.\n\nВсе беседы пройдены. Вернись к Нике Сай на Литос в Каменном Сердце — рабочий «Контур I» ждёт тебя у неё.";
            }
        }
        internal static string DescribeCurrentStep(DLWGeoState s)
        {
            if(s==null||!s.started||s.completed)return Describe(s);
            if(s.stage>=6)return "ВСЕ БЕСЕДЫ ЗАВЕРШЕНЫ\n\nВернитесь к Нике Сай на Литос в Каменном Сердце и нажмите «Получить геосканер». Награда — рабочий «Контур I» и допуск к геологоразведке.";
            string next=s.briefed||s.proof?"Прочитайте объяснение наставника и нажмите «Завершить беседу».":"Посетите наставника и нажмите «Выслушать объяснение».";
            return "ЭТАП "+(s.stage+1)+" / 6 · "+s.stepTitle+"\n"+s.mentor+" · "+DLWIceStationLore.Name(s.stationId)+" · "+(s.locationId=="16"?"Каменное Сердце":"Белое Безмолвие")+"\n\n"+next+"\n\n"+s.lesson;
        }
        internal static string Error(string code)=>(code=="scanner-required"||code=="scanner-item-required")?ScannerRequirement:code=="character-inventory-full"?"В инвентаре персонажа нет свободного слота для сканера. Освободите место и снова получите награду у Ники.":code=="mining-prerequisites-locked"?"Сначала откройте оба навыка: Криодобыча и Рудная добыча.":code=="sector-no-free-space"?"В секторе нет свободного участка для разработки.":code=="site-occupied"?GameLocalization.Text("dlw.geology.error.site_occupied"):code=="state-changed"?"Данные обновились. Повторите действие.":code=="skill-locked"?"Завершите беседы с шестью наставниками и получите сканер у Ники.":code=="mining-skill-locked"?"Нужен допуск к добыче этого сырья.":code=="target-out-of-range"?"Подлетите ближе к цели.":code=="character-busy"?"Дождитесь завершения текущего действия.":code=="conversation-required"?"Сначала выслушайте объяснение наставника.":code=="sector-already-scanned"?"Сигналы этого участка уже обнаружены.":code=="cargo-full"?"В трюме нет места.":"Действие не подтверждено. Обновите данные и проверьте цель.";
    }
    internal sealed class DLWGeologyRuntime : MonoBehaviour
    {
        private static DLWGeologyRuntime current;
        private RectTransform world,ui,map,panel,actionBlock,unknownInfo;
        private RectTransform infoPanel,selectedMarker,selectionLink,selectionLine,selectionGlow;
        private Canvas layoutCanvas;
        private readonly RectTransform[] hudRows=new RectTransform[2];
        private static readonly string[] HudRowNames={"CharacterQuickSlotsLeft","CharacterQuickSlotsRight"};
        private readonly Vector3[] layoutCorners=new Vector3[4];
        private TMP_Text heading,sectorHeading,detail,status;
        private Button scan;
        private RectTransform miningPanel;
        private DLWStationEntryRuntime miningEntry;
        private string miningObjectId,miningMessage="",miningIconResource;
        private bool miningExitRequested,miningResumePending=true;
        private TMP_Text miningTitle,miningRemaining,miningLifetime,miningCycle,miningProgress,miningStock,miningFeedback,miningAutoCaption;
        private Button miningStart,miningAuto,miningWithdraw,miningRestore,miningExit,miningFracture;
        private Image miningFill,miningStockIcon;
        private Image scanProgress;
        private TMP_Text scanSeconds;
        private bool scanRequestPending;
        private double scanStartedAt,scanEndsAt;
        private int displayedScanSeconds=-1,requestGeneration;
        private readonly List<KeyValuePair<GameObject,double>> scanMarkers=new List<KeyValuePair<GameObject,double>>();
        private readonly List<GameObject> markers=new List<GameObject>();
        private readonly Dictionary<string,RectTransform> objects=new Dictionary<string,RectTransform>();
        private readonly List<Button> actions=new List<Button>();
        private DLWPlayerCapsuleController player;
        private string selected,selectedStation,character,token; private long rendered=-1; private bool pending,stateReadPending,scanQueued,held,wasLocked;
        private Vector3 scale; private float nextRead,receivedAt; private double serverTime; private bool field;
        private string Location=>UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="DLW_ResourceFields"?"16":UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="DLW_Vineyards"?"31":"";
        internal static void Create(RectTransform world,RectTransform ui)
        {
            if(world==null||ui==null||world.GetComponent<DLWGeologyRuntime>()!=null)return;
            var r=world.gameObject.AddComponent<DLWGeologyRuntime>();r.world=world;r.ui=ui;current=r;r.Build();
        }
        internal static void RequestInventoryRefresh(){if(current!=null)current.nextRead=0;}
        internal static void Open(){if(current!=null&&DLWGeologyService.ScannerUnlocked){current.field=false;current.panel.gameObject.SetActive(true);current.panel.SetAsLastSibling();current.Read();}}
        internal static bool IsDockedAt(DLWPlayerCapsuleController capsule,Vector2 position)
        {
            if(current==null||current.miningEntry==null||!current.miningEntry.IsDockedFor(capsule))return false;
            var target=current.MiningTarget;
            return target!=null&&target.locationId==current.Location&&Vector2.Distance(position,new Vector2(target.x,target.y))<=1f;
        }
        internal static void OpenAfterStationExit(Action exit,Func<bool> exited)
        {
            if(current!=null)current.StartCoroutine(current.ExitToPractice(exit,exited));
        }
        private IEnumerator ExitToPractice(Action exit,Func<bool> exited)
        {
            string cid=DLWOnlineCharacterRosterService.ActiveCharacterId,session=ProfileService.GetCurrentSessionToken();
            exit?.Invoke();float deadline=Time.unscaledTime+20f;
            while(exited!=null&&!exited())
            {
                if(Time.unscaledTime>deadline||cid!=DLWOnlineCharacterRosterService.ActiveCharacterId||session!=ProfileService.GetCurrentSessionToken())yield break;
                yield return null;
            }
            if(cid==DLWOnlineCharacterRosterService.ActiveCharacterId&&session==ProfileService.GetCurrentSessionToken())Open();
        }
        internal static void RegisterShortcut()=>DLWCharacterQuickSlotsRuntime.RegisterAction(DLWGeologyService.Shortcut,"Геосканер «Контур I»","scan",()=>{
            if(DLWGeologyService.ScannerUnlocked)Open();
        });
        private void Build()
        {
            DLWCharacterQuickSlotsRuntime.Ready+=RegisterShortcut;RegisterShortcut();
            var image=new GameObject("Geoscanner",typeof(RectTransform),typeof(Image)).GetComponent<Image>();image.transform.SetParent(ui,false);panel=image.rectTransform;
            DLWMarketUi.SetAnchors(panel,new Vector2(.04f,.07f),new Vector2(.96f,.93f));DLWPhoneHudStyle.GlassPanel(image,30f);
            heading=DLWIceStationWindow.Text(panel,"Heading","ГЕОСКАНЕР «КОНТУР I»",34,new Vector2(.14f,.935f),new Vector2(.86f,.985f));
            heading.alignment=TextAlignmentOptions.Center;
            var close=DLWIceStationWindow.Button(panel,"Close","",()=>panel.gameObject.SetActive(false));
            DLWCharacterSwitcherRuntime.CharacterActionIcon(close,"close",new Vector2(.93f,.91f),new Vector2(.98f,.985f),new Color(1f,.32f,.24f));
            var refresh=DLWIceStationWindow.Button(panel,"Refresh","",Read);
            DLWCharacterSwitcherRuntime.CharacterActionIcon(refresh,"refresh",new Vector2(.875f,.91f),new Vector2(.925f,.985f),new Color(.35f,.88f,.96f));
            var mapFrame=new GameObject("SectorMapFrame",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            mapFrame.transform.SetParent(panel,false);
            DLWMarketUi.SetAnchors(mapFrame.rectTransform,new Vector2(.025f,.11f),new Vector2(.66f,.86f));
            DLWPhoneHudStyle.GlassPanel(mapFrame,38f);mapFrame.raycastTarget=false;
            var back=new GameObject("SectorMap",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            back.transform.SetParent(mapFrame.transform,false);map=back.rectTransform;
            DLWMarketUi.Stretch(map,new Vector2(12f,12f),new Vector2(-12f,-12f));
            back.color=new Color(.008f,.025f,.05f,1f);
            DLWPhoneHudStyle.Round(back,28f,new Color(.38f,.64f,.72f,.8f));
            // Clip markers to the rounded display while the glass bezel stays outside it.
            back.gameObject.AddComponent<Mask>().showMaskGraphic=true;
            var infoBlock=new GameObject("ScannerObjectInfo",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            infoBlock.transform.SetParent(panel,false);infoPanel=infoBlock.rectTransform;
            DLWMarketUi.SetAnchors(infoBlock.rectTransform,new Vector2(.685f,.495f),new Vector2(.975f,.86f));
            DLWPhoneHudStyle.GlassPanel(infoBlock,30f);
            sectorHeading=DLWIceStationWindow.Text(panel,"SectorHeading","",28,new Vector2(.14f,.88f),new Vector2(.86f,.93f));
            sectorHeading.alignment=TextAlignmentOptions.Center;
            BuildSectorElements(panel);
            detail=DLWIceStationWindow.Text(infoBlock.transform,"Details","",23,new Vector2(.06f,.05f),new Vector2(.94f,.95f));
            DLWPhoneHudStyle.ReadingText(detail);
            var unknown=DLWPhoneHudStyle.Icon(infoBlock.rectTransform,"signal-circle",new Color(.12f,.46f,1f),100,0,"UnknownObjectInfo");
            unknownInfo=unknown.rectTransform;
            DLWMarketUi.SetAnchors(unknownInfo,new Vector2(.32f,.24f),new Vector2(.68f,.76f));
            var unknownQuestion=DLWPhoneHudStyle.Icon(unknownInfo,"signal-question",new Color(.2f,1f,.35f),50,0,"Question");
            DLWMarketUi.SetAnchors(unknownQuestion.rectTransform,new Vector2(.32f,.30f),new Vector2(.68f,.70f));
            unknownInfo.gameObject.SetActive(false);
            var controls=new GameObject("ScannerObjectActions",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            controls.transform.SetParent(panel,false);actionBlock=controls.rectTransform;
            DLWMarketUi.SetAnchors(actionBlock,new Vector2(.685f,.11f),new Vector2(.975f,.475f));
            DLWPhoneHudStyle.GlassPanel(controls,30f);
            status=DLWIceStationWindow.Text(panel,"Status","",22,new Vector2(.39f,.025f),new Vector2(.70f,.095f));
            scan=DLWIceStationWindow.Button(panel,"Scan","СКАНИРОВАТЬ",()=>Command("scan"));DLWMarketUi.SetAnchors(scan.image.rectTransform,new Vector2(.80f,.025f),new Vector2(.975f,.10f));
            BuildScanCountdown();
            BuildSelectionLink();
            BuildMiningWindow();
            panel.gameObject.SetActive(false);
        }
        private DLWGeoJob ActiveScan
        {
            get {var job=DLWGeologyService.Current?.job;return job?.action=="scan"&&job.locationId==Location?job:null;}
        }
        private double DisplayServerNow=>serverTime+(Time.unscaledTime-receivedAt)*1000;
        private void BuildScanCountdown()
        {
            var bounds=new GameObject("ScanCountdownBounds",typeof(RectTransform)).GetComponent<RectTransform>();
            bounds.SetParent(panel,false);DLWMarketUi.SetAnchors(bounds,new Vector2(.72f,.015f),new Vector2(.79f,.10f));
            var face=new GameObject("ScanCountdown",typeof(RectTransform)).GetComponent<RectTransform>();face.SetParent(bounds,false);
            var fit=face.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=1f;
            var track=DLWPhoneHudStyle.Icon(face,"signal-circle",new Color(.10f,.27f,.4f),60,0,"Track");
            DLWMarketUi.SetAnchors(track.rectTransform,Vector2.zero,Vector2.one);
            scanProgress=DLWPhoneHudStyle.Icon(face,"signal-circle",new Color(.3f,.9f,1f),60,0,"Progress");
            DLWMarketUi.SetAnchors(scanProgress.rectTransform,Vector2.zero,Vector2.one);
            scanProgress.type=Image.Type.Filled;scanProgress.fillMethod=Image.FillMethod.Radial360;
            scanProgress.fillOrigin=(int)Image.Origin360.Top;scanProgress.fillClockwise=true;scanProgress.fillAmount=0;
            scanSeconds=DLWIceStationWindow.Text(face,"Seconds","10",34,new Vector2(.18f,.18f),new Vector2(.82f,.82f));
            scanSeconds.alignment=TextAlignmentOptions.Center;
        }
        private void ClearScanPresentation()
        {
            selected=null;selectedStation=null;selectedMarker=null;
            selectionLink.gameObject.SetActive(false);unknownInfo.gameObject.SetActive(false);detail.text=string.Empty;
            foreach(var marker in markers){marker.SetActive(false);Destroy(marker);}markers.Clear();scanMarkers.Clear();
            foreach(var action in actions){action.gameObject.SetActive(false);Destroy(action.gameObject);}actions.Clear();
        }
        private static float StationRevealFraction(string id)
        {
            // Stable across polling, window reopening and clients; no fabricated contacts.
            uint hash=2166136261;foreach(char c in id??string.Empty)hash=unchecked((hash^c)*16777619);
            return .08f+(hash%8000)/10000f;
        }
        private void UpdateScanPresentation()
        {
            if(scanProgress==null)return;
            var job=ActiveScan;
            double start=job?.startedAt??scanStartedAt,end=job?.endsAt??scanEndsAt;
            double remaining=scanRequestPending?10:end>start?Math.Max(0,(end-DisplayServerNow)/1000):10;
            int seconds=(int)Math.Ceiling(remaining);
            if(seconds!=displayedScanSeconds){displayedScanSeconds=seconds;scanSeconds.text=seconds.ToString();}
            scanProgress.fillAmount=scanRequestPending||end<=start?0:Mathf.Clamp01((float)((DisplayServerNow-start)/(end-start)));
            foreach(var marker in scanMarkers)
                if(marker.Key!=null&&!marker.Key.activeSelf&&DisplayServerNow>=marker.Value)marker.Key.SetActive(true);
        }
        private void BuildSelectionLink()
        {
            selectionLink=new GameObject("SelectedSignalLink",typeof(RectTransform)).GetComponent<RectTransform>();
            selectionLink.SetParent(panel,false);DLWMarketUi.Stretch(selectionLink,Vector2.zero,Vector2.zero);
            RectTransform Layer(string name,Color color)
            {
                var line=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                line.transform.SetParent(selectionLink,false);line.color=color;line.raycastTarget=false;
                var rect=line.rectTransform;rect.anchorMin=rect.anchorMax=Vector2.zero;rect.pivot=new Vector2(0,.5f);
                return rect;
            }
            selectionGlow=Layer("Glow",new Color(.2f,.72f,1f,.13f));
            selectionLine=Layer("Thread",new Color(.38f,.86f,1f,.85f));
            selectionLink.gameObject.SetActive(false);
        }
        private void UpdateSelectionLink(float unitsPerPixel)
        {
            bool visible=selectedMarker!=null&&selectedMarker.gameObject.activeInHierarchy&&infoPanel!=null;
            selectionLink.gameObject.SetActive(visible);if(!visible)return;
            Vector2 start=panel.InverseTransformPoint(selectedMarker.TransformPoint(selectedMarker.rect.center));
            Vector2 end=panel.InverseTransformPoint(infoPanel.TransformPoint(new Vector3(infoPanel.rect.xMin,infoPanel.rect.center.y)));
            Vector2 delta=end-start;
            // Begin at the marker edge, keeping the question mark unobscured.
            float radius=((Vector2)panel.InverseTransformVector(selectedMarker.TransformVector(Vector3.right*selectedMarker.rect.width*.5f))).magnitude;
            start+=delta.normalized*Mathf.Min(radius,delta.magnitude);delta=end-start;
            Vector2 origin=start-panel.rect.min;
            Quaternion angle=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
            selectionLine.anchoredPosition=selectionGlow.anchoredPosition=origin;
            selectionLine.localRotation=selectionGlow.localRotation=angle;
            selectionLine.sizeDelta=new Vector2(delta.magnitude,1.5f*unitsPerPixel);
            selectionGlow.sizeDelta=new Vector2(delta.magnitude,6f*unitsPerPixel);
        }
        private void BuildSectorElements(RectTransform parent)
        {
            // Sector composition, not a promise of extracting pure elements or a site's exact grade.
            // Keep in step with geology.RESOURCES; the guest gas in clathrates is not yet identified.
            string[,] elements=Location=="31"?new string[,]{{"H","1"},{"O","8"},{"N","7"}}:
                Location=="16"?new string[,]{{"Si","14"},{"O","8"},{"Fe","26"},{"Al","13"}}:new string[0,2];
            int known=elements.GetLength(0);if(known==0)return;
            var row=new GameObject("SectorElements",typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(parent,false);
            DLWMarketUi.SetAnchors(row,new Vector2(.025f,.015f),new Vector2(.025f+(known+2)*.055f,.095f));
            int count=known+2;
            for(int i=0;i<count;i++)
            {
                var cell=new GameObject("ElementCell"+i,typeof(RectTransform)).GetComponent<RectTransform>();
                cell.SetParent(row,false);
                DLWMarketUi.SetAnchors(cell,new Vector2((float)i/count+.008f,0),new Vector2((float)(i+1)/count-.008f,1));
                var tile=new GameObject(i<known?"Element_"+elements[i,0]:"FutureElement"+(i-known+1),typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                tile.transform.SetParent(cell,false);tile.raycastTarget=false;
                DLWPhoneHudStyle.ApplyGlass(tile);
                var fit=tile.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=1f;
                if(i<known)
                {
                    if(DLWElementIconCatalog.Create(tile.transform,"ElementArtwork",elements[i,1])==null)
                    {
                        var symbol=DLWIceStationWindow.Text(tile.transform,"ElementSymbol",elements[i,0],40,new Vector2(.1f,.08f),new Vector2(.9f,.78f));
                        symbol.alignment=TextAlignmentOptions.Center;symbol.color=new Color(.86f,.73f,.45f);
                        DLWIceStationWindow.Text(tile.transform,"AtomicNumber",elements[i,1],17,new Vector2(.12f,.68f),new Vector2(.55f,.94f));
                    }
                }
                else
                {
                    var circle=DLWPhoneHudStyle.Icon(tile.rectTransform,"signal-circle",new Color(.12f,.46f,1f),36,0,"FutureCircle");
                    DLWMarketUi.SetAnchors(circle.rectTransform,new Vector2(.12f,.12f),new Vector2(.88f,.88f));
                    var question=DLWPhoneHudStyle.Icon(tile.rectTransform,"signal-question",new Color(.2f,1f,.35f),26,0,"FutureQuestion");
                    DLWMarketUi.SetAnchors(question.rectTransform,new Vector2(.32f,.28f),new Vector2(.68f,.72f));
                }
            }
        }
        private void LateUpdate()
        {
            if(panel==null||!panel.gameObject.activeInHierarchy)return;
            if(layoutCanvas==null)layoutCanvas=ui.GetComponentInParent<Canvas>();
            if(layoutCanvas==null)return;
            Camera camera=layoutCanvas.renderMode==RenderMode.ScreenSpaceOverlay?null:layoutCanvas.worldCamera;
            Rect available=LandscapeUiFrame.SymmetricSafeArea(Screen.safeArea);
            const float gap=10f; // Physical screen pixels, independent of Canvas / phone scale.
            available.xMin+=gap;available.xMax-=gap;
            // Vertical margins are measured from the screen, not the shortcut rows.
            available.yMin=gap;available.yMax=Screen.height-gap;
            for(int i=0;i<hudRows.Length;i++)
            {
                if(hudRows[i]==null)
                    hudRows[i]=ui.Find("MobileHudSafeArea/Phone390Layout/"+HudRowNames[i]) as RectTransform;
                var row=hudRows[i];
                if(row==null||!row.gameObject.activeInHierarchy)continue;
                // Measure actual side buttons rather than their row containers.
                // Reserve empty slots too, so the window does not jump when shortcuts change.
                for(int j=0;j<row.childCount;j++)
                {
                    var slot=row.GetChild(j) as RectTransform;
                    if(slot==null)continue;
                    slot.GetWorldCorners(layoutCorners);
                    for(int k=0;k<layoutCorners.Length;k++)
                    {
                        Vector2 point=RectTransformUtility.WorldToScreenPoint(camera,layoutCorners[k]);
                        if(i==0)available.xMin=Mathf.Max(available.xMin,point.x+gap);
                        else available.xMax=Mathf.Min(available.xMax,point.x-gap);
                    }
                }
            }
            if(available.width<=0f||available.height<=0f)return;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(ui,available.min,camera,out var min)||
               !RectTransformUtility.ScreenPointToLocalPointInRectangle(ui,available.max,camera,out var max))return;
            panel.anchorMin=panel.anchorMax=Vector2.zero;
            panel.pivot=Vector2.zero;
            panel.anchoredPosition=min-ui.rect.min;
            panel.sizeDelta=max-min;
            UpdateSelectionLink((max.y-min.y)/available.height);
        }
        private void Read()
        {
            if(pending)return;pending=true;stateReadPending=true;nextRead=Time.unscaledTime+(ActiveScan!=null?1f:panel.gameObject.activeSelf||miningObjectId!=null||DLWGeologyService.Current?.job!=null?2f:8f);
            int generation=requestGeneration;
            string requestCharacter=DLWOnlineCharacterRosterService.ActiveCharacterId,requestSession=ProfileService.GetCurrentSessionToken();
            StartCoroutine(DLWGeologyService.Send("state",r=>{
                if(this==null||generation!=requestGeneration||requestCharacter!=DLWOnlineCharacterRosterService.ActiveCharacterId||requestSession!=ProfileService.GetCurrentSessionToken())return;
                pending=false;stateReadPending=false;
                bool startScan=scanQueued;scanQueued=false;
                if(r?.success==true){receivedAt=Time.unscaledTime;serverTime=r.state.serverNow;Render();if(startScan){if(scan.interactable)Command("scan");else status.text=r.state.job!=null?"ДОЖДИТЕСЬ ЗАВЕРШЕНИЯ ДЕЙСТВИЯ":DLWGeologyService.ScannerRequirement;}}
                else{Render();miningMessage=status.text="НЕТ СВЯЗИ С ГЕОРЕЕСТРОМ";}
            }));
        }
        private bool VisibleStation(DLWGeoStation station)=>station!=null&&station.locationId==Location&&!RemovedSectorBeacon(station)&&
            (station.kind=="station"||station.kind=="beacon"||station.kind=="outpost");
        private static bool RemovedSectorBeacon(DLWGeoStation station)=>station.locationId=="31"&&
            (station.stationId=="NavigationBeacon_1"||station.stationId=="NavigationBeacon_2"||station.stationId=="NavigationBeacon_3"||station.stationId=="NavigationBeacon_4");
        private DLWGeoObject Selected=>Array.Find(DLWGeologyService.Current?.objects??Array.Empty<DLWGeoObject>(),o=>o.id==selected);
        private void Command(string op,string site=null,string objectId=null,bool repeat=false,string stationId=null)
        {
            if((op=="scan"||op=="research"||op=="research-station"||op=="mark")&&!DLWGeologyService.ScannerAvailable)
            {scanQueued=false;status.text=DLWGeologyService.ScannerRequirement;Read();return;}
            if(pending){if(op=="scan"&&stateReadPending){scanQueued=true;scan.interactable=false;status.text="ПОДКЛЮЧЕНИЕ К СКАНЕРУ…";}return;}pending=true;
            int generation=requestGeneration;
            string requestCharacter=DLWOnlineCharacterRosterService.ActiveCharacterId,requestSession=ProfileService.GetCurrentSessionToken();
            if(op=="scan"){scanRequestPending=true;ClearScanPresentation();scan.interactable=false;UpdateScanPresentation();}
            StartCoroutine(DLWGeologyService.Send(op,r=>{
                if(this==null||generation!=requestGeneration||requestCharacter!=DLWOnlineCharacterRosterService.ActiveCharacterId||requestSession!=ProfileService.GetCurrentSessionToken())return;
                pending=false;scanRequestPending=false;
                if(r?.success!=true){Render();miningMessage=status.text=DLWGeologyService.Error(r?.error);miningExitRequested=false;nextRead=Time.unscaledTime+1;return;}
                miningMessage="";
                receivedAt=Time.unscaledTime;serverTime=r.state.serverNow;Render();nextRead=Time.unscaledTime+(ActiveScan!=null?1f:2f);
                if(op=="mark"){panel.gameObject.SetActive(false);Navigate();}
                if(op=="stop"&&miningExitRequested)LeaveMeteorite();

            },objectId??selected,stationId:stationId,locationId:Location,sampleSite:site,repeat:repeat));
        }
        private void Navigate(){if(Selected!=null&&objects.TryGetValue(Selected.id,out var root)&&player!=null&&!player.IsMovementLocked)player.NavigateTo(root,"Разведанный объект",360f);}
        private void Update()
        {
            if(player==null&&world!=null)player=world.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            var cid=DLWOnlineCharacterRosterService.ActiveCharacterId;var session=ProfileService.GetCurrentSessionToken();
            if(character!=cid||token!=session){requestGeneration++;miningEntry?.Cancel(true);ClearMiningWindow();Release();miningResumePending=true;character=cid;token=session;selected=null;selectedStation=null;rendered=-1;panel.gameObject.SetActive(false);foreach(var o in objects.Values)if(o!=null)Destroy(o.gameObject);objects.Clear();ClearScanPresentation();scanStartedAt=scanEndsAt=0;scanRequestPending=false;pending=false;stateReadPending=false;scanQueued=false;nextRead=0;}
            var s=DLWGeologyService.Current;
            // Published deposits can appear or expire while the scanner is closed.
            if(!pending&&DLWOnlineWorldRuntime.CanUseServerWorld&&Time.unscaledTime>=nextRead){Read();}
            if(s!=null&&s.revision!=rendered)Render();
            if(panel.gameObject.activeSelf&&!DLWGeologyService.ScannerAvailable){scan.interactable=false;scanQueued=false;status.text=DLWGeologyService.ScannerRequirement;}
            UpdateScanPresentation();
            // All on-site operations use the same berth, including surveying and samples.
            if(s!=null&&!IsMeteoriteWork(s.job))miningResumePending=false;
            if(miningResumePending&&IsMeteoriteWork(s?.job)&&s.job.locationId==Location&&string.IsNullOrEmpty(miningObjectId)&&objects.ContainsKey(s.job.objectId)&&player!=null&&player.isActiveAndEnabled&&!player.IsMovementLocked&&Vector2.Distance(player.transform.localPosition,objects[s.job.objectId].localPosition)<=520)
                EnterMeteorite(s.job.objectId);
            if(s?.job!=null&&!IsMeteoriteWork(s.job)&&s.job.locationId==Location&&player!=null&&!(miningEntry!=null&&miningEntry.Busy))
            {
                if(!held){held=true;wasLocked=player.IsMovementLocked;scale=player.transform.localScale;player.HoldPosition();player.SetMovementLocked(true);}
                double now=serverTime+(Time.unscaledTime-receivedAt)*1000;
                if(s.job.action!="scan")status.text="ПРОГРЕСС "+Mathf.Clamp01((float)((now-s.job.startedAt)/Math.Max(1,s.job.endsAt-s.job.startedAt))).ToString("P0")+" · "+Math.Max(0,(s.job.endsAt-now)/1000).ToString("0")+" с";
            }else Release();
            UpdateMiningWindow();
            foreach(var pair in objects){var prompt=pair.Value.Find("GeoPrompt");if(prompt!=null)prompt.gameObject.SetActive(player!=null&&Vector2.Distance(player.transform.localPosition,pair.Value.localPosition)<650&&(!held||s?.job?.objectId==pair.Key)&&!(miningEntry!=null&&miningEntry.Busy));}
        }
        private void Release(){if(held&&player!=null){player.transform.localScale=scale;player.SetMovementLocked(wasLocked);}held=false;}
        private void Render()
        {
            var s=DLWGeologyService.Current;if(s==null||scanRequestPending)return;rendered=s.revision;
            if(s.serverNow!=serverTime){serverTime=s.serverNow;receivedAt=Time.unscaledTime;}
            var scanJob=ActiveScan;
            if(scanJob!=null&&scanStartedAt!=scanJob.startedAt)
            {
                ClearScanPresentation();scanStartedAt=scanJob.startedAt;scanEndsAt=scanJob.endsAt;
            }
            foreach(var id in new List<string>(objects.Keys))if(!Array.Exists(s.objects??Array.Empty<DLWGeoObject>(),o=>o.id==id)){Destroy(objects[id].gameObject);objects.Remove(id);}
            selectedMarker=null;selectionLink.gameObject.SetActive(false);
            foreach(var marker in markers){marker.SetActive(false);Destroy(marker);}markers.Clear();scanMarkers.Clear();
            foreach(var a in actions)Destroy(a.gameObject);actions.Clear();
            heading.text=field?"ОБСЛЕДОВАНИЕ · КОНТУР I":"ГЕОСКАНЕР «КОНТУР I»";
            sectorHeading.text="Сектор: "+(Location=="16"?"Каменное Сердце":Location=="31"?"Белое Безмолвие":"неизвестен");
            status.text=s.completed?(DLWGeologyService.ScannerAvailable?"САМОСТОЯТЕЛЬНАЯ РАЗВЕДКА":DLWGeologyService.ScannerRequirement):s.started?string.Empty:"ДОПУСК ЗАКРЫТ · ОБРАТИТЕСЬ К НИКЕ";
            scan.interactable=(!pending||stateReadPending)&&!scanQueued&&s.job==null&&DLWGeologyService.ScannerAvailable;
            foreach(var station in s.stations??Array.Empty<DLWGeoStation>())if(VisibleStation(station))
            {
                var marker=Marker(station.x,station.y,station.researched?"factory":"unknown-signal",()=>{selected=null;selectedStation=station.stationId;Render();},selectedStation==station.stationId);
                if(scanJob!=null)
                {
                    double at=scanJob.startedAt+(scanJob.endsAt-scanJob.startedAt)*StationRevealFraction(station.stationId);
                    marker.gameObject.SetActive(DisplayServerNow>=at);
                    scanMarkers.Add(new KeyValuePair<GameObject,double>(marker.gameObject,at));
                }
            }
            foreach(var o in s.objects??Array.Empty<DLWGeoObject>())
            {
                if(o.locationId!=Location)continue;
                string id=o.id;var mark=Marker(o.x,o.y,o.researched?"signal-meteorite":"unknown-signal",()=>{selectedStation=null;selected=id;Render();},o.id==selected);
                if(scanJob!=null&&scanJob.rescan&&scanJob.scanObjectIds!=null)
                {
                    int index=Array.IndexOf(scanJob.scanObjectIds,id);
                    if(index>=0)
                    {
                        double at=scanJob.startedAt+(scanJob.endsAt-scanJob.startedAt)*(index+1d)/(scanJob.scanObjectIds.Length+1d);
                        mark.gameObject.SetActive(DisplayServerNow>=at);
                        scanMarkers.Add(new KeyValuePair<GameObject,double>(mark.gameObject,at));
                    }
                }
                if(o.marked&&(o.shared||o.remaining!=0||o.stock>0)&&!objects.ContainsKey(o.id))Spawn(o);
                if(objects.TryGetValue(o.id,out var body)){
                    body.anchoredPosition=new Vector2(o.x,o.y);
                    if(!o.shared&&o.remaining==0&&o.stock==0){Destroy(body.gameObject);objects.Remove(o.id);}
                }
            }
            detail.text=string.Empty;
            unknownInfo.gameObject.SetActive(false);
            if(!string.IsNullOrEmpty(selectedStation))
            {
                var station=Array.Find(s.stations??Array.Empty<DLWGeoStation>(),item=>VisibleStation(item)&&item.stationId==selectedStation);
                unknownInfo.gameObject.SetActive(station!=null&&!station.researched);
                if(station==null)selectedStation=null;
                else if(!station.researched)Action("ИССЛЕДОВАТЬ СТАНЦИЮ",()=>Command("research-station",stationId:selectedStation),true);
                else
                {
                    var paragraphs=DLWIceStationLore.Description(station.stationId).Split(new[]{"\n\n"},StringSplitOptions.RemoveEmptyEntries);
                    detail.text=station.name+"\n\n"+(station.kind=="station"&&paragraphs.Length>1?paragraphs[1]:"Стационарный объект сектора.");
                }
                return;
            }
            var target=Selected;
            if(target==null)return;
            if(!target.researched)
            {
                unknownInfo.gameObject.SetActive(true);
                Action("ИССЛЕДОВАТЬ",()=>Command("research"),true);
                return;
            }
            detail.text=target.name+"\n"+target.composition;
            if(target.researched)detail.text+="\nРазмер: ~"+target.size.ToString("0")+" м";
            if(target.sampled)detail.text+="\nЭлементы: "+target.elements+"\nПолезная доля: ~"+target.grade+"%\nОценочный запас: "+target.total+" ед.\nОсталось: "+target.remaining+" · Собрано: "+target.stock;
            else if(target.researched)detail.text+="\nСостав предварительный. Нужна проба.";
            if(!target.marked)Action("ОТМЕТИТЬ ДЛЯ РАЗРАБОТКИ",()=>Command("mark"),true);
            else{
                Action("ПОДЛЕТЕТЬ",()=>{panel.gameObject.SetActive(false);Navigate();});
                bool near=player!=null&&Vector2.Distance(player.transform.localPosition,new Vector2(target.x,target.y))<=520;
                if(near)Action("ОТКРЫТЬ МЕТЕОРИТ",()=>EnterMeteorite(target.id));
            }
        }
        private Button Marker(float x,float y,string icon,UnityEngine.Events.UnityAction click,bool selected)
        {
            var b=DLWIceStationWindow.Button(map,"Signal","",click);var r=b.image.rectTransform;r.anchorMin=r.anchorMax=new Vector2(.5f+x/12000f,.5f+y/6800f);r.sizeDelta=new Vector2(55,55);r.anchoredPosition=Vector2.zero;
            // All scanner contacts share the circular signal style, including surveyed bodies.
            DLWPhoneHudStyle.Round(b.image,27.5f,selected?Color.yellow:Color.clear);
            b.image.color=new Color(.015f,.07f,.18f,.98f);
            var outline=b.GetComponent<Outline>();if(outline!=null)outline.enabled=selected;
            var ring=DLWPhoneHudStyle.Icon(r,"signal-circle",new Color(.12f,.46f,1f),50,0,"SignalCircle");
            ring.rectTransform.anchorMin=ring.rectTransform.anchorMax=ring.rectTransform.pivot=new Vector2(.5f,.5f);
            ring.rectTransform.anchoredPosition=Vector2.zero;
            var symbol=DLWPhoneHudStyle.Icon(r,icon=="unknown-signal"?"signal-question":icon,new Color(.2f,1f,.35f),icon=="unknown-signal"?26:32,0,"MapIcon");
            symbol.rectTransform.anchorMin=symbol.rectTransform.anchorMax=symbol.rectTransform.pivot=new Vector2(.5f,.5f);
            symbol.rectTransform.anchoredPosition=Vector2.zero;
            if(selected)selectedMarker=r;
            markers.Add(b.gameObject);return b;
        }
        private void Action(string caption,UnityEngine.Events.UnityAction click,bool requiresScanner=false)
        {
            var b=DLWIceStationWindow.Button(actionBlock,"GeoAction",caption,click);float top=.94f-actions.Count*.235f;DLWMarketUi.SetAnchors(b.image.rectTransform,new Vector2(.06f,top-.205f),new Vector2(.94f,top));b.interactable=!pending&&DLWGeologyService.Current?.job==null&&(!requiresScanner||DLWGeologyService.ScannerAvailable);actions.Add(b);
        }
        private static bool IsMeteoriteWork(DLWGeoJob job)=>job!=null&&(job.action=="mine"||job.action=="survey"||job.action=="sample");
        private DLWGeoObject MiningTarget=>Array.Find(DLWGeologyService.Current?.objects??Array.Empty<DLWGeoObject>(),o=>o.id==miningObjectId);
        private DLWGeoJob MiningJob
        {
            get {var job=DLWGeologyService.Current?.job;return job?.objectId==miningObjectId&&job.action=="mine"?job:null;}
        }
        private void BuildMiningWindow()
        {
            Color cyan=new Color(.3f,.85f,1f),gold=new Color(.94f,.73f,.35f);
            var frame=new GameObject("MeteoriteMiningWindow",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            DLWGameplayModalGuard.Attach(frame.gameObject);
            frame.transform.SetParent(ui,false);miningPanel=frame.rectTransform;
            DLWMarketUi.Stretch(miningPanel,new Vector2(24,20),new Vector2(-24,-20));DLWPhoneHudStyle.GlassPanel(frame,34f);
            miningTitle=DLWIceStationWindow.Text(miningPanel,"Title","ДОБЫЧА НА МЕТЕОРИТЕ",36,new Vector2(.035f,.87f),new Vector2(.78f,.98f));
            miningExit=DLWIceStationWindow.Button(miningPanel,"Close","",()=>miningExitRequested=true);
            DLWCharacterSwitcherRuntime.CharacterActionIcon(miningExit,"close",new Vector2(.90f,.885f),new Vector2(.97f,.98f),gold);
            var minimize=DLWIceStationWindow.Button(miningPanel,"Minimize","",()=>{
                if(miningEntry==null||!miningEntry.Docked)return;
                miningPanel.gameObject.SetActive(false);miningRestore.gameObject.SetActive(true);miningEntry.SetWindowMinimized(true);
            });
            DLWCharacterSwitcherRuntime.CharacterActionIcon(minimize,"minimize",new Vector2(.815f,.885f),new Vector2(.885f,.98f),cyan);
            miningRestore=DLWIceStationWindow.Button(ui,"RestoreMeteoriteMining","ДОБЫЧА · РАЗВЕРНУТЬ",()=>{
                if(miningEntry==null||!miningEntry.Docked)return;
                miningEntry.SetWindowMinimized(false);miningRestore.gameObject.SetActive(false);miningPanel.gameObject.SetActive(true);miningPanel.SetAsLastSibling();
            });
            DLWMarketUi.SetAnchors(miningRestore.image.rectTransform,new Vector2(.34f,.025f),new Vector2(.66f,.115f));
            miningRemaining=DLWIceStationWindow.Text(miningPanel,"Remaining","",29,new Vector2(.04f,.65f),new Vector2(.53f,.81f));
            miningLifetime=DLWIceStationWindow.Text(miningPanel,"Lifetime","",25,new Vector2(.04f,.54f),new Vector2(.53f,.64f));
            var pickaxe=DLWPhoneHudStyle.Icon(miningPanel,"pickaxe",gold,36,0,"Yield");
            DLWMarketUi.SetAnchors(pickaxe.rectTransform,new Vector2(.04f,.40f),new Vector2(.09f,.50f));
            DLWIceStationWindow.Text(miningPanel,"YieldAmount","до 8",28,new Vector2(.105f,.40f),new Vector2(.23f,.50f));
            var clock=DLWPhoneHudStyle.Icon(miningPanel,"clock",cyan,36,0,"Clock");
            DLWMarketUi.SetAnchors(clock.rectTransform,new Vector2(.26f,.40f),new Vector2(.31f,.50f));
            miningCycle=DLWIceStationWindow.Text(miningPanel,"Cycle","30 с",26,new Vector2(.325f,.40f),new Vector2(.54f,.50f));
            miningProgress=DLWIceStationWindow.Text(miningPanel,"Progress","",24,new Vector2(.04f,.27f),new Vector2(.54f,.37f));
            var track=DLWMarketUi.CreatePanel(miningPanel,"ProgressTrack",new Color(.04f,.08f,.12f),cyan);
            DLWMarketUi.SetAnchors(track.rectTransform,new Vector2(.04f,.235f),new Vector2(.54f,.25f));
            miningFill=new GameObject("Fill",typeof(RectTransform),typeof(Image)).GetComponent<Image>();miningFill.transform.SetParent(track.transform,false);miningFill.color=cyan;
            miningStart=DLWIceStationWindow.Button(miningPanel,"Mine","ДОБЫТЬ",()=>{
                var target=MiningTarget;if(target==null)return;
                if(MiningJob!=null)Command("stop",objectId:miningObjectId);
                else if(!target.surveyed)Command("survey","surface",miningObjectId);
                else if(!target.sampled)Command("sample",objectId:miningObjectId);
                else Command("mine",objectId:miningObjectId);
            });
            DLWMarketUi.SetAnchors(miningStart.image.rectTransform,new Vector2(.04f,.065f),new Vector2(.32f,.19f));
            miningAuto=DLWIceStationWindow.Button(miningPanel,"AutoMine","",()=>{
                if(MiningJob!=null)Command("repeat",objectId:miningObjectId,repeat:!MiningJob.repeat);
                else Command("mine",objectId:miningObjectId,repeat:true);
            });
            DLWCharacterSwitcherRuntime.CharacterActionIcon(miningAuto,"refresh",new Vector2(.35f,.065f),new Vector2(.425f,.19f),cyan);
            miningAutoCaption=DLWIceStationWindow.Text(miningPanel,"AutoCaption","АВТО",21,new Vector2(.44f,.065f),new Vector2(.54f,.19f));
            miningFracture=DLWIceStationWindow.Button(miningPanel,"SurveyFracture","СВЕЖИЙ СКОЛ",()=>Command("survey","fracture",miningObjectId));
            DLWMarketUi.SetAnchors(miningFracture.image.rectTransform,new Vector2(.35f,.065f),new Vector2(.54f,.19f));
            var storage=DLWMarketUi.CreatePanel(miningPanel,"PersonalStorage",Color.white,cyan);DLWPhoneHudStyle.GlassPanel(storage,24);
            DLWMarketUi.SetAnchors(storage.rectTransform,new Vector2(.575f,.065f),new Vector2(.965f,.82f));
            DLWIceStationWindow.Text(storage.transform,"Title","ЛИЧНОЕ ХРАНИЛИЩЕ",26,new Vector2(.04f,.87f),new Vector2(.96f,.98f));
            for(int i=0;i<12;i++)
            {
                float x=.04f+(i%4)*.235f,y=.69f-(i/4)*.19f;
                var slot=DLWMarketUi.CreatePanel(storage.transform,"Slot"+i,new Color(.02f,.04f,.06f),cyan);DLWPhoneHudStyle.GlassPanel(slot,12);
                DLWMarketUi.SetAnchors(slot.rectTransform,new Vector2(x,y),new Vector2(x+.215f,y+.17f));
                if(i!=0)continue;
                miningStockIcon=new GameObject("Resource",typeof(RectTransform),typeof(Image)).GetComponent<Image>();miningStockIcon.transform.SetParent(slot.transform,false);miningStockIcon.preserveAspect=true;miningStockIcon.raycastTarget=false;
                DLWMarketUi.SetAnchors(miningStockIcon.rectTransform,new Vector2(.1f,.15f),new Vector2(.9f,.95f));
                miningStock=DLWIceStationWindow.Text(slot.transform,"Amount","",22,new Vector2(.05f,0),new Vector2(.95f,.4f));miningStock.alignment=TextAlignmentOptions.BottomRight;
            }
            miningFeedback=DLWIceStationWindow.Text(storage.transform,"Feedback","",21,new Vector2(.04f,.15f),new Vector2(.96f,.28f));
            miningWithdraw=DLWIceStationWindow.Button(storage.transform,"Withdraw","В ТРЮМ",()=>Command("withdraw",objectId:miningObjectId));
            DLWMarketUi.SetAnchors(miningWithdraw.image.rectTransform,new Vector2(.04f,.025f),new Vector2(.72f,.14f));
            var refresh=DLWIceStationWindow.Button(storage.transform,"Refresh","",Read);
            DLWCharacterSwitcherRuntime.CharacterActionIcon(refresh,"refresh",new Vector2(.77f,.025f),new Vector2(.96f,.14f),cyan);
            miningPanel.gameObject.SetActive(false);miningRestore.gameObject.SetActive(false);
        }
        private void EnterMeteorite(string id)
        {
            if(miningEntry!=null&&miningEntry.Busy)return;
            if(!objects.TryGetValue(id,out var body)||player==null)return;
            var job=DLWGeologyService.Current?.job;
            bool resume=IsMeteoriteWork(job)&&job.objectId==id;
            if(job!=null&&!resume)return;
            if(resume)Release();
            miningObjectId=id;miningMessage="";miningExitRequested=false;panel.gameObject.SetActive(false);
            miningEntry=DLWStationEntryRuntime.Get(body);
            if(!miningEntry.Begin(player,body,world,null,()=>{
                miningPanel.gameObject.SetActive(true);miningPanel.SetAsLastSibling();nextRead=0;
            },ClearMiningWindow,resume,true))ClearMiningWindow();
            else miningResumePending=false;
        }
        private void ClearMiningWindow()
        {
            miningObjectId=null;miningExitRequested=false;miningMessage="";
            if(miningPanel!=null)miningPanel.gameObject.SetActive(false);
            if(miningRestore!=null)miningRestore.gameObject.SetActive(false);
        }
        private void LeaveMeteorite()
        {
            miningExitRequested=false;
            miningPanel.gameObject.SetActive(false);miningRestore.gameObject.SetActive(false);
            if(miningEntry!=null&&miningEntry.Docked)miningEntry.Exit();
            else{miningEntry?.Cancel();ClearMiningWindow();}
        }
        private void UpdateMiningWindow()
        {
            if(string.IsNullOrEmpty(miningObjectId))return;
            var target=MiningTarget;
            if(target==null){miningEntry?.Cancel(true);ClearMiningWindow();return;}
            if(miningEntry==null||!miningEntry.Busy){ClearMiningWindow();return;}
            var job=DLWGeologyService.Current?.job;
            var mine=MiningJob;
            bool docked=miningEntry.Docked;
            if(miningExitRequested&&!pending&&docked)
            {
                if(mine!=null)Command("stop",objectId:miningObjectId);
                else if(job==null)LeaveMeteorite();
            }
            bool expired=target.expiresAt>0&&DisplayServerNow>=target.expiresAt;
            bool canWork=docked&&!pending&&!miningExitRequested&&!expired;
            miningTitle.text="МЕТЕОРИТ · "+target.name;
            miningRemaining.text=target.sampled?"Общий запас: "+Math.Max(0,target.remaining)+" / "+target.total+"\n"+target.elements:target.surveyed?"Возьмите пробу для оценки запаса":"Обследуйте поверхность перед добычей";
            double left=Math.Max(0,(target.expiresAt-DisplayServerNow)/1000);
            miningLifetime.text=target.expiresAt<=0?"Срок жизни: синхронизация…":expired?"МЕТЕОРИТ РАСПАЛСЯ":"До распада: "+TimeSpan.FromSeconds(left).ToString(@"mm\:ss");
            double seconds=job?.objectId==miningObjectId?(job.endsAt-job.startedAt)/1000:30;
            miningCycle.text=seconds.ToString("0.#")+" с";
            float progress=job?.objectId==miningObjectId?Mathf.Clamp01((float)((DisplayServerNow-job.startedAt)/Math.Max(1,job.endsAt-job.startedAt))):0;
            DLWMarketUi.SetAnchors(miningFill.rectTransform,Vector2.zero,new Vector2(progress,1));
            miningProgress.text=job?.objectId==miningObjectId?(mine!=null?(mine.repeat?"АВТОДОБЫЧА · ":"ДОБЫЧА · "):job.action=="sample"?"АНАЛИЗ ПРОБЫ · ":"ОБСЛЕДОВАНИЕ · ")+Math.Max(0,Math.Ceiling((job.endsAt-DisplayServerNow)/1000))+" с":target.sampled&&target.remaining<=0?"ЗАПАС ИСЧЕРПАН":"ГОТОВО";
            miningStart.GetComponentInChildren<TMP_Text>().text=mine!=null?"ОСТАНОВИТЬ":!target.surveyed?"ОБСЛЕДОВАТЬ":!target.sampled?"ВЗЯТЬ ПРОБУ":"ДОБЫТЬ ×"+Math.Min(8,Math.Max(0,target.remaining));
            miningStart.interactable=canWork&&(mine!=null||job==null&&(!target.sampled||target.remaining>0));
            miningAuto.interactable=canWork&&target.sampled&&(mine!=null||job==null&&target.remaining>0);
            miningAuto.gameObject.SetActive(target.surveyed);
            miningAutoCaption.gameObject.SetActive(target.surveyed);
            miningFracture.gameObject.SetActive(!target.surveyed);
            miningFracture.interactable=canWork&&job==null;
            miningAuto.image.color=mine?.repeat==true?new Color(.2f,.6f,.4f):Color.white;
            miningStock.text=target.stock>0?target.stock.ToString():"";
            if(miningIconResource!=target.resourceId)
            {
                miningIconResource=target.resourceId;
                miningStockIcon.sprite=global::DownloadedResources.Load<Sprite>(target.locationId=="16"?DLWResourceBeltEcosystemController.ResourceIconPath(target.resourceId):target.resourceId=="water_ice"?"DynastyLegacy/dlw_ice_mining_asteroid_v1":target.resourceId=="gas_clathrate_ice"?"DynastyLegacy/dlw_ice_meteor_clathrate_v1":"DynastyLegacy/dlw_ice_meteor_ammonia_v1");
            }
            miningStockIcon.enabled=target.stock>0;
            miningFeedback.text=string.IsNullOrEmpty(miningMessage)?"Заберите сырьё до распада метеорита":miningMessage;
            miningWithdraw.interactable=canWork&&target.stock>0&&(job==null||mine!=null);
            miningExit.interactable=docked;
        }
        private static readonly Sprite[] meteoriteSprites=new Sprite[3];
        private static Sprite MeteoriteSprite(DLWGeoObject o)
        {
            // Stable per deposit across sessions; appearance never reveals the resource type.
            uint hash=2166136261;
            foreach(char c in o.id??string.Empty)hash=unchecked((hash^c)*16777619);
            int variant=(int)(hash%3);
            if(meteoriteSprites[variant]==null)
                meteoriteSprites[variant]=global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_geology_meteorite_0"+(variant+1)+"_v1");
            return meteoriteSprites[variant];
        }
        private void Spawn(DLWGeoObject o)
        {
            var root=new GameObject("Geology_"+o.id,typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();root.SetParent(world,false);root.anchorMin=root.anchorMax=new Vector2(.5f,.5f);root.anchoredPosition=new Vector2(o.x,o.y);root.sizeDelta=Vector2.one*o.size;
            root.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero,Vector2.one*o.size*.35f);
            var image=root.GetComponent<Image>();image.sprite=MeteoriteSprite(o);image.preserveAspect=true;image.raycastTarget=false;
            var b=DLWIceStationWindow.Button(root,"GeoPrompt","",()=>EnterMeteorite(o.id));b.image.rectTransform.sizeDelta=new Vector2(70,70);b.image.rectTransform.anchorMin=b.image.rectTransform.anchorMax=new Vector2(.5f,.5f);b.image.rectTransform.anchoredPosition=Vector2.zero;
            DLWObjectActionRuntime.Bind(b.gameObject,b,ui,root,o.name,"Общее месторождение. Подлетите для обследования и добычи. Собранное хранится отдельно для каждого персонажа.","pickaxe");objects[o.id]=root;
        }
        private void OnDestroy(){miningEntry?.Cancel(true);Release();DLWCharacterQuickSlotsRuntime.Ready-=RegisterShortcut;if(current==this)current=null;}
    }
}
