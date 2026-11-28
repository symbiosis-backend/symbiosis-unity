using System;
using System.Collections;
using System.Text;
using MahjongGame.Networking;
using UnityEngine;
using UnityEngine.Networking;

namespace MahjongGame.Cosmic
{
    [Serializable] internal sealed class DLWIceTrainingChoice { public string answerId, label; }
    [Serializable] internal sealed class DLWIceTrainingQuest
    {
        public string characterId, phase, questionId, questionText, feedback, lessonText, unlockedSkillId;
        public string rewardStatusId, rewardStatusName;
        public bool waterLearned, clathrateLearned, ammoniaLearned, stoneLearned, oreLearned, regolithLearned, completed;
        public long revision;
        public DLWIceTrainingChoice[] choices;
    }
    [Serializable] internal sealed class DLWIceTrainingResponse
    {
        public bool success;
        public string error;
        public DLWIceTrainingQuest quest;
        public DLWProfessionSkillProgress progress;
    }
    internal static class DLWIceTrainingService
    {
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
                    "/dynasty/world/ice-training/"+action),"POST");
                request.uploadHandler=new UploadHandlerRaw(bytes); request.downloadHandler=new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type","application/json");
                BackendEndpoints.ApplyClientVersionHeaders(request); ProfileService.ApplySessionAuthorization(request,session);
                request.timeout=8;
                yield return request.SendWebRequest();
                if(session!=ProfileService.GetCurrentSessionToken()||activeCharacter!=DLWOnlineCharacterRosterService.ActiveCharacterId) break;
                DLWIceTrainingResponse response=null;
                try { response=JsonUtility.FromJson<DLWIceTrainingResponse>(request.downloadHandler.text); } catch(ArgumentException) { }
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
                        cached=response.quest; cachedSession=session;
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
            if(quest==null) return "ПРОГРЕСС НЕДОСТУПЕН · ОБНОВИТЕ";
            if(quest.completed) return "ДОПУСК ПОЛУЧЕН\nКриодобыча открыта. Элементы изучены: H · O · N · C.\n\nНАГРАДА: ПРОФЕССИОНАЛЬНЫЙ СТАТУС «ЛЕДОДОБЫТЧИК»\nВера Солм признала вашу подготовку к работе на ледодобывающих станциях Белого Безмолвия. Статус отображается в профиле персонажа.";
            if(quest.phase=="not_started") return "Вера Солм принимает на обучение в Оттепели.\nПройдите три урока и проверку знаний, чтобы открыть криодобычу и получить профессиональный статус «Ледодобытчик».";
            string Mark(bool value)=>DLWPhoneHudStyle.QuestStepMark(value);
            return Mark(quest.waterLearned)+"Арсен · Белый исток · H2O\n"+
                Mark(quest.clathrateLearned)+"Лея · Спящий огонь · клатраты\n"+
                Mark(quest.ammoniaLearned)+"Таир · Холодный контур · NH3\n\n"+
                (quest.phase=="ready"?"Вернитесь к Вере за допуском.":quest.phase=="exam"?"Вернитесь к Вере на проверку знаний.":"Посетите станции и завершите уроки у их специалистов.")+
                "\n\nНАГРАДА: Криодобыча и профессиональный статус «Ледодобытчик».";
        }
        // Completion is the persisted entitlement, including older server responses and receipts.
        internal static string ProfessionalStatus(DLWIceTrainingQuest quest)
            => quest != null && quest.completed ? "Ледодобытчик" : string.Empty;
        internal static string ReadableText(string value) => value?.Replace('₂','2').Replace('₃','3').Replace('₄','4');

        internal static void BindElements(GameObject prompt,string stationId)
        {
            var cards=new System.Collections.Generic.List<DLWObjectActionRuntime.InformationCard>();
            void Add(string symbol,string number,string name,string explanation)
            {
                cards.Add(new DLWObjectActionRuntime.InformationCard {Title=name,ElementSymbol=symbol,AtomicNumber=number,
                    Description=name+" · "+symbol+" · атомный номер "+number+"\n\n"+explanation});
            }
            Add("H","1","Водород","Входит в воду H2O и аммиак NH3. Число в формуле показывает количество атомов в молекуле; атомный номер — число протонов в ядре.");
            if(stationId!="ImperialAmmoniaStation")
                Add("O","8","Кислород","В молекуле воды H2O один атом кислорода. Вода образует и обычный водяной лёд, и каркас газовых гидратов. Таяние не отделяет кислород от водорода.");
            if(stationId=="ImperialAmmoniaStation" || stationId=="ImperialIceCryoRefinery")
                Add("N","7","Азот","В молекуле аммиака NH3 один атом азота и три атома водорода. Аммиак и молекулярный азот N2 — разные вещества.");
            if(stationId=="ImperialClathrateStation" || stationId=="ImperialIceCryoRefinery")
                Add("C","6","Углерод","В молекуле метана CH4 один атом углерода и четыре атома водорода. Метан — пример газа в природных гидратах. Состав газа нашей игровой партии нужно устанавливать анализом: наличие этой карточки не означает, что все клатраты содержат метан.");
            DLWObjectActionRuntime.SetConditionalInformationCards(prompt,()=>Current!=null && Current.completed,cards.ToArray());
        }
        internal static bool HasQuestAt(string stationId)
            => HasAvailableQuestAt(stationId) || HasActiveQuestAt(stationId);
        internal static bool HasAvailableQuestAt(string stationId)
            => Current!=null && !Current.completed && Current.phase=="not_started" && stationId=="ImperialIceCryoRefinery";
        internal static bool HasActiveQuestAt(string stationId)
        {
            var quest=Current;
            if(quest==null || quest.completed) return false;
            if(stationId=="ImperialIceCryoRefinery")
                return quest.phase=="lessons" || quest.phase=="exam" || quest.phase=="ready";
            if(quest.phase!="lessons") return false;
            switch(stationId)
            {
                case "ImperialWaterIceStation": return !quest.waterLearned;
                case "ImperialClathrateStation": return !quest.clathrateLearned;
                case "ImperialAmmoniaStation": return !quest.ammoniaLearned;
                default: return false;
            }
        }
        internal static void BindQuestButton(GameObject prompt,string stationId,Action open)
        {
            DLWObjectActionRuntime.BindQuests(prompt,()=>HasAvailableQuestAt(stationId)||DLWGeologyService.AvailableAt(stationId),()=>HasActiveQuestAt(stationId)||DLWGeologyService.ActiveAt(stationId),open,open);
        }
    }
}
