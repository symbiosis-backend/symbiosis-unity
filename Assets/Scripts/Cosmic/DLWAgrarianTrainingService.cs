using System;
using System.Collections;
using System.Text;
using MahjongGame.Networking;
using UnityEngine;
using UnityEngine.Networking;

namespace MahjongGame.Cosmic
{
    internal static class DLWAgrarianTrainingService
    {
        internal const string ManagerStation="FarmlandsStation_04_ArchiveProcessor";
        internal const string FoodStation="FarmlandsStation_01_FoodCrops";
        internal const string MedicinalStation="FarmlandsStation_02_MedicinalCrops";
        internal const string TechnicalStation="FarmlandsStation_03_TechnicalCrops";
        internal static event Action Changed;
        // Adapt the agrarian wire names to the existing shared training window DTO.
        [Serializable] private sealed class AgrarianQuest
        {
            public string characterId,phase,feedback,lessonText,unlockedSkillId,rewardStatusId,rewardStatusName;
            public bool foodLearned,medicinalLearned,technicalLearned,completed;
            public long revision;
            internal DLWIceTrainingQuest ToShared()=>new DLWIceTrainingQuest {
                characterId=characterId,phase=phase,feedback=feedback,lessonText=lessonText,unlockedSkillId=unlockedSkillId,
                rewardStatusId=rewardStatusId,rewardStatusName=rewardStatusName,revision=revision,completed=completed,
                waterLearned=foodLearned,clathrateLearned=medicinalLearned,ammoniaLearned=technicalLearned
            };
        }
        [Serializable] private sealed class AgrarianResponse
        { public bool success; public string error; public AgrarianQuest quest; public DLWProfessionSkillProgress progress; }
        [Serializable] private sealed class Payload
        { public string token, characterId, stationId, transactionId, lessonId, questionId, answerId; public long expectedRevision = -1; }
        private static DLWIceTrainingQuest cached;
        private static string cachedSession;
        internal static DLWIceTrainingQuest Current => cached!=null && cachedSession==ProfileService.GetCurrentSessionToken() &&
            cached.characterId==DLWOnlineCharacterRosterService.ActiveCharacterId ? cached : null;
        internal static IEnumerator Send(string action,string stationId,string lessonId,string questionId,string answerId,
            Action<DLWIceTrainingResponse> completed, string targetCharacterId = null,
            long expectedRevision = -1, string transactionId = null)
        {
            string session=ProfileService.GetCurrentSessionToken(), activeCharacter=DLWOnlineCharacterRosterService.ActiveCharacterId;
            string character=action=="state" && !string.IsNullOrEmpty(targetCharacterId) ? targetCharacterId : activeCharacter;
            if(string.IsNullOrEmpty(session)||string.IsNullOrEmpty(character)) { completed?.Invoke(null); yield break; }
            var payload=new Payload {token=session,characterId=character,stationId=stationId,lessonId=lessonId,
                questionId=questionId,answerId=answerId,transactionId=transactionId ?? Guid.NewGuid().ToString("N"),
                expectedRevision=action=="state" ? -1 : expectedRevision>=0 ? expectedRevision : Current?.revision ?? -1};
            byte[] bytes=Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
            for(int attempt=0;attempt<2;attempt++)
            {
                if(session!=ProfileService.GetCurrentSessionToken()||activeCharacter!=DLWOnlineCharacterRosterService.ActiveCharacterId) break;
                using var request=new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                    "/dynasty/world/agrarian-training/"+action),"POST");
                request.uploadHandler=new UploadHandlerRaw(bytes); request.downloadHandler=new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type","application/json");
                BackendEndpoints.ApplyClientVersionHeaders(request); ProfileService.ApplySessionAuthorization(request,session);
                request.timeout=8;
                yield return request.SendWebRequest();
                if(session!=ProfileService.GetCurrentSessionToken()||activeCharacter!=DLWOnlineCharacterRosterService.ActiveCharacterId) break;
                DLWIceTrainingResponse response=null;
                try {
                    var raw=JsonUtility.FromJson<AgrarianResponse>(request.downloadHandler.text);
                    if(raw!=null)response=new DLWIceTrainingResponse {success=raw.success,error=raw.error,
                        quest=raw.quest?.ToShared(),progress=raw.progress};
                } catch(ArgumentException) { }
                if(!BackendEndpoints.RequestFailed(request)&&response!=null&&response.success&&response.quest?.characterId==character)
                {
                    response.quest.questionText=ReadableText(response.quest.questionText);
                    response.quest.feedback=ReadableText(response.quest.feedback);
                    response.quest.lessonText=ReadableText(response.quest.lessonText);
                    if(response.quest.choices!=null) foreach(var choice in response.quest.choices)
                        if(choice!=null) choice.label=ReadableText(choice.label);
                    if(character==activeCharacter)
                    {
                        if(Current!=null && Current.revision>response.quest.revision) response.quest=Current;
                        cached=response.quest; cachedSession=session;Changed?.Invoke();
                    }
                    if(response.progress!=null) DLWOnlineCharacterRosterService.ApplyProfessionProgress(character,response.progress,session);
                    completed?.Invoke(response); yield break;
                }
                if(request.result!=UnityWebRequest.Result.ConnectionError && request.responseCode<500)
                { completed?.Invoke(response); yield break; }
            }
            completed?.Invoke(null);
        }
        internal static string Describe(DLWIceTrainingQuest quest)
        {
            if(quest==null)return "ПРОГРЕСС НЕДОСТУПЕН · ОБНОВИТЕ";
            if(quest.completed)return "ДОПУСК ПОЛУЧЕН\nАгротехнологии открыты. Можно собирать сырьё на трёх аграрных станциях.\n\nНАГРАДА: ПРОФЕССИОНАЛЬНЫЙ СТАТУС «АГРАРИЙ»";
            if(quest.phase=="not_started")return "Дина Верес принимает на обучение в Житнице. Выслушайте трёх специалистов о пищевых, лекарственных и технических культурах, затем вернитесь за допуском к сбору.";
            return DLWPhoneHudStyle.QuestStepMark(quest.waterLearned)+"Орест · пищевые культуры\n"+
                DLWPhoneHudStyle.QuestStepMark(quest.clathrateLearned)+"Мира · лекарственные культуры\n"+
                DLWPhoneHudStyle.QuestStepMark(quest.ammoniaLearned)+"Бран · технические культуры\n\n"+
                (quest.phase=="ready"?"Вернитесь к Дине Верес в Житницу за допуском.":"Посетите станции, прочитайте объяснения и завершите уроки.")+"\n\nНаграда: Агротехнологии и статус «Аграрий».";
        }
        internal static string ProfessionalStatus(DLWIceTrainingQuest quest)=>quest?.completed==true?"Аграрий":string.Empty;
        internal static string ReadableText(string value)=>value?.Replace('₂','2').Replace('₃','3').Replace('₄','4');
        internal static bool HasQuestAt(string stationId)=>HasAvailableQuestAt(stationId)||HasActiveQuestAt(stationId);
        internal static bool HasAvailableQuestAt(string stationId)=>Current!=null&&!Current.completed&&Current.phase=="not_started"&&stationId==ManagerStation;
        internal static bool HasActiveQuestAt(string stationId)
        {
            var quest=Current;if(quest==null||quest.completed)return false;
            if(stationId==ManagerStation)return quest.phase=="lessons"||quest.phase=="ready";
            if(quest.phase!="lessons")return false;
            return stationId==FoodStation?!quest.waterLearned:stationId==MedicinalStation?!quest.clathrateLearned:stationId==TechnicalStation&&!quest.ammoniaLearned;
        }
        internal static void BindQuestButton(GameObject prompt,string stationId,Action open)
            =>DLWObjectActionRuntime.BindQuests(prompt,()=>HasAvailableQuestAt(stationId),()=>HasActiveQuestAt(stationId),open,open);
        internal static void BindElements(GameObject prompt,string stationId)
        {
            var cards=new System.Collections.Generic.List<DLWObjectActionRuntime.InformationCard>();
            void Add(string symbol,string number,string name,string explanation)=>cards.Add(new DLWObjectActionRuntime.InformationCard {
                Title=name,ElementSymbol=symbol,AtomicNumber=number,Description=name+" · "+symbol+" · атомный номер "+number+"\n\n"+explanation});
            Add("C","6","Углерод","Входит в органические соединения растительного сырья. Сбор биомассы не выделяет чистый углерод.");
            Add("H","1","Водород","Входит в воду и многие органические вещества. Содержание воды влияет на массу и хранение партии.");
            Add("O","8","Кислород","Входит в воду, углеводы и клетчатку. Пищевое или техническое назначение определяется не одним элементом, а составом и обработкой.");
            DLWObjectActionRuntime.SetConditionalInformationCards(prompt,()=>Current?.completed==true,cards.ToArray());
        }
    }
}
