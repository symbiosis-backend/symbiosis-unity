using System;
using System.Collections;
using System.Text;
using MahjongGame.Networking;
using UnityEngine;
using UnityEngine.Networking;

namespace MahjongGame.Cosmic
{
    internal static class DLWOreTrainingService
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
                    "/dynasty/world/ore-training/"+action),"POST");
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
            if(quest.completed) return "ДОПУСК ПОЛУЧЕН\nДобыча руды открыта. Элементы изучены: Si · O · Fe · Al.\n\nНАГРАДА: ПРОФЕССИОНАЛЬНЫЙ СТАТУС «РУДОЗНАТЕЦ»\nМарта Керн признала вашу подготовку к работе на рудодобывающих станциях Каменного Сердца. Статус отображается в профиле персонажа.";
            if(quest.phase=="not_started") return "Марта Керн принимает на обучение в Ковчеге Сплава.\nПройдите три урока и проверку знаний, чтобы открыть добычу руды и получить профессиональный статус «Рудознатец».";
            string Mark(bool value)=>DLWPhoneHudStyle.QuestStepMark(value);
            return Mark(quest.stoneLearned)+"Глеб · Монолит · породы, Si и O\n"+
                Mark(quest.oreLearned)+"Илья · Феррум · руда, Fe\n"+
                Mark(quest.regolithLearned)+"Ника · Литос · реголит, Al\n\n"+
                (quest.phase=="ready"?"Вернитесь к Марте за допуском.":quest.phase=="exam"?"Вернитесь к Марте на проверку знаний.":"Посетите станции и завершите уроки у их специалистов.")+
                "\n\nНАГРАДА: Добыча руды и профессиональный статус «Рудознатец».";
        }
        // Completion is the persisted entitlement, including older server responses and receipts.
        internal static string ProfessionalStatus(DLWIceTrainingQuest quest)
            => quest != null && quest.completed ? "Рудознатец" : string.Empty;
        internal static string ReadableText(string value) => value?.Replace('₂','2').Replace('₃','3').Replace('₄','4');

        internal static void BindElements(GameObject prompt,string stationId)
        {
            var cards=new System.Collections.Generic.List<DLWObjectActionRuntime.InformationCard>();
            void Add(string symbol,string number,string name,string explanation)
            {
                cards.Add(new DLWObjectActionRuntime.InformationCard {Title=name,ElementSymbol=symbol,AtomicNumber=number,
                    Description=name+" · "+symbol+" · атомный номер "+number+"\n\n"+explanation});
            }
            Add("O","8","Кислород","Входит в состав многих оксидов и силикатов. Карточка обозначает изученный элемент, а не свободный кислород в хранилище.");
            Add("Si","14","Кремний","Кварц имеет состав SiO2. Горная порода может содержать разные минералы; дробление не выделяет чистый кремний.");
            if(stationId=="ResourceStation_03_Ferrum" || stationId=="ResourceStation_02_ArkOfAlloy")
                Add("Fe","26","Железо","Пример металла в рудах. Концентрат отличается от чистого металла; состав партии устанавливается анализом.");
            if(stationId=="ResourceStation_03_Ferrum" || stationId=="ResourceStation_02_ArkOfAlloy")
                Add("Nd","60","Неодим","Редкоземельный металл и ресурсная монополия Империи Соларис. На «Ферруме» добывается неодимовая руда; чистый элемент получают только после централизованной переработки.");
            if(stationId=="ResourceStation_01_Lithos" || stationId=="ResourceStation_02_ArkOfAlloy")
                Add("Al","13","Алюминий","Может входить в алюмосиликатные минералы реголита. Наличие карточки не гарантирует содержание или выход алюминия в любой партии.");
            DLWObjectActionRuntime.SetConditionalInformationCards(prompt,()=>Current!=null && Current.completed,cards.ToArray());
        }
        internal static bool HasQuestAt(string stationId)
            => HasAvailableQuestAt(stationId) || HasActiveQuestAt(stationId);
        internal static bool HasAvailableQuestAt(string stationId)
            => Current!=null && !Current.completed && Current.phase=="not_started" && stationId=="ResourceStation_02_ArkOfAlloy";
        internal static bool HasActiveQuestAt(string stationId)
        {
            var quest=Current;
            if(quest==null || quest.completed) return false;
            if(stationId=="ResourceStation_02_ArkOfAlloy")
                return quest.phase=="lessons" || quest.phase=="exam" || quest.phase=="ready";
            if(quest.phase!="lessons") return false;
            switch(stationId)
            {
                case "ResourceStation_04_Monolith": return !quest.stoneLearned;
                case "ResourceStation_03_Ferrum": return !quest.oreLearned;
                case "ResourceStation_01_Lithos": return !quest.regolithLearned;
                default: return false;
            }
        }
        internal static void BindQuestButton(GameObject prompt,string stationId,Action open)
        {
            DLWObjectActionRuntime.BindQuests(prompt,()=>HasAvailableQuestAt(stationId)||DLWGeologyService.AvailableAt(stationId),()=>HasActiveQuestAt(stationId)||DLWGeologyService.ActiveAt(stationId),open,open);
        }
    }
}
