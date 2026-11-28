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
    internal static class DLWForbiddenProfessionService
    {
        [Serializable] internal sealed class Exposure
        {
            public int exposure;
            public int practice_count;
            public string last_school_id;
        }
        [Serializable] internal sealed class Reward
        {
            public string characterId;
            public DLWProfessionSkillProgress progress;
        }
        [Serializable] internal sealed class Response
        {
            public bool success;
            public bool replayed;
            public string activeCharacterId;
            public bool atConclave;
            public Exposure exposure;
            public DLWProfessionSkillProgress[] progresses;
            public Reward professionReward;
            public DLWProfessionSkillProgress progress;
            public DLWOnlineCapsuleCargoSnapshot capsuleCargo;
            public string serverTime;
            public string error;
        }
        [Serializable] private sealed class Request
        {
            public string token;
            public string characterId;
            public string transactionId;
        }
        internal static IEnumerator Send(string operation, Action<Response> completed)
        {
            string session = ProfileService.GetCurrentSessionToken();
            string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            if (!DLWOnlineWorldRuntime.CanUseServerWorld || string.IsNullOrWhiteSpace(session) ||
                string.IsNullOrWhiteSpace(character)) { completed?.Invoke(null); yield break; }
            var payload = new Request { token = session, characterId = character,
                transactionId = operation == "state" ? string.Empty : Guid.NewGuid().ToString("N") };
            using var request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                "/dynasty/world/profession-forbidden/" + operation), "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 10;
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, session);
            yield return request.SendWebRequest();
            if (session != ProfileService.GetCurrentSessionToken() ||
                character != DLWOnlineCharacterRosterService.ActiveCharacterId) { completed?.Invoke(null); yield break; }
            try { completed?.Invoke(string.IsNullOrWhiteSpace(request.downloadHandler?.text) ? null :
                JsonUtility.FromJson<Response>(request.downloadHandler.text)); }
            catch (ArgumentException) { completed?.Invoke(null); }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWForbiddenProfessionRuntime : MonoBehaviour
    {
        private static readonly string[] Skills =
            { "necromancy", "blood-magic", "curses", "shadow-magic", "chaos-magic" };
        private RectTransform worldRoot, safeArea, station;
        private GameObject window;
        private TMP_Text status, body;
        private readonly Button[] buttons = new Button[5];
        private Button refresh;
        private bool opened, minimized, loading;
        private string notice = string.Empty;
        private DLWForbiddenProfessionService.Response state;
        internal static void Create(RectTransform worldRoot, RectTransform safeArea, RectTransform station)
        {
            if (worldRoot == null || safeArea == null || station == null ||
                worldRoot.GetComponent<DLWForbiddenProfessionRuntime>() != null) return;
            var runtime = worldRoot.gameObject.AddComponent<DLWForbiddenProfessionRuntime>();
            runtime.worldRoot = worldRoot; runtime.safeArea = safeArea; runtime.station = station; runtime.Build();
        }
        private void Build()
        {
            RectTransform frame = DLWObjectWindowUi.Frame(safeArea, "ForbiddenProfessionWindow",
                "ЗАПРЕТНЫЙ КОНКЛАВ · МУРАВЕЙНИК 36", Close, Minimize);
            window = frame.gameObject;
            status = DLWObjectWindowUi.Label(frame, "Status", "ЗАГРУЗКА…", 21f,
                new Vector2(.035f,.81f), new Vector2(.965f,.875f));
            body = DLWObjectWindowUi.ScrollText(frame, "ForbiddenProfessionBody", 20f);
            if (body.transform.parent is RectTransform rect)
                DLWMarketUi.SetAnchors(rect,new Vector2(.035f,.31f),new Vector2(.965f,.79f));
            for (int i=0;i<buttons.Length;i++)
            {
                int index=i; float x=.035f+i*.148f;
                buttons[i]=DLWObjectWindowUi.Button(frame,"Forbidden_"+i,Title(Skills[i]),()=>Act(index),
                    new Vector2(x,.165f),new Vector2(x+.135f,.275f));
            }
            refresh=DLWObjectWindowUi.Button(frame,"Refresh","ОБНОВИТЬ",Refresh,
                new Vector2(.805f,.165f),new Vector2(.965f,.275f));
            DLWObjectActionRuntime.CreateWorldAction(safeArea,()=>station,"ПРАКТИКА ПЯТИ ШКОЛ",Open,
                ()=>!opened&&Near(),"Запретная практика с материальным расходом, изоляцией результата и накоплением экспозиции.",
                "abilities",new DLWObjectActionRuntime.InformationCard{Title="ТОЛЬКО МУРАВЕЙНИК",
                    IconKey="locked",Description="Сервер принимает эти пять школ только у Конклава в секторе 36."});
            DLWObjectActionRuntime.CreateRestoreAction(safeArea,()=>station,"ЗАПРЕТНЫЙ КОНКЛАВ",Restore,
                ()=>opened&&minimized&&Near(),"Развернуть окно запретной практики.");
            window.SetActive(false);
        }
        private bool Near()
        {
            var capsule=worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            RectTransform player=capsule!=null?capsule.transform as RectTransform:null;
            return player!=null&&Vector2.Distance(player.anchoredPosition,station.anchoredPosition)<=2300f;
        }
        private void Open(){if(!Near())return;opened=true;minimized=false;notice=string.Empty;
            window.SetActive(true);window.transform.SetAsLastSibling();Refresh();}
        private void Close(){if(!loading){opened=minimized=false;window.SetActive(false);}}
        private void Minimize(){if(opened&&!loading){minimized=true;window.SetActive(false);}}
        private void Restore(){if(!opened||!Near())return;minimized=false;window.SetActive(true);
            window.transform.SetAsLastSibling();Refresh();}
        private void Refresh()
        {
            if(loading)return;loading=true;Render();StartCoroutine(DLWForbiddenProfessionService.Send("state",response=>
            {loading=false;if(response!=null&&response.success){state=response;DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);}
                else notice=response==null?"НЕТ СОЕДИНЕНИЯ С СЕРВЕРОМ":ErrorText(response.error);Render();}));
        }
        private void Act(int index)
        {
            if(loading||state==null||index<0||index>=Skills.Length||!Unlocked(Skills[index]))return;
            string skillId=Skills[index];loading=true;Render();StartCoroutine(DLWForbiddenProfessionService.Send(
                skillId+"-complete",response=>{loading=false;if(response==null||!response.success)
                {notice=response==null?"НЕТ СОЕДИНЕНИЯ С СЕРВЕРОМ":ErrorText(response.error);Render();return;}
                DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                if(response.capsuleCargo!=null)DLWOnlineCapsuleCargoRuntime.Apply(response.capsuleCargo);
                DLWProfessionSkillProgress progress=response.professionReward?.progress??response.progress;
                if(progress!=null)DLWOnlineCharacterRosterService.ApplyProfessionProgress(response.activeCharacterId,
                    progress,ProfileService.GetCurrentSessionToken());state.exposure=response.exposure;
                notice="ИЗОЛИРОВАННЫЙ РЕЗУЛЬТАТ ПРИНЯТ: "+Title(skillId);Render();}));
        }
        private bool Unlocked(string skillId)
        {
            if(state?.progresses!=null)foreach(DLWProfessionSkillProgress item in state.progresses)
                if(item!=null&&item.skillId==skillId)return item.unlocked;
            return DLWOnlineCharacterRosterService.TryGetActive(out DLWOnlineCharacterRecord character)&&
                DLWProfessionProgress.IsUnlocked(character.professionSkills,skillId);
        }
        private void Render()
        {
            if(status==null||body==null)return;int exposure=state?.exposure?.exposure??0;
            status.text=loading?"СЕРВЕР ИЗОЛИРУЕТ РЕЗУЛЬТАТ…":!string.IsNullOrWhiteSpace(notice)?notice:
                state==null?"СОСТОЯНИЕ НЕ ЗАГРУЖЕНО":"НАКОПЛЕННАЯ ЭКСПОЗИЦИЯ: "+exposure;
            body.text="ПРАКТИКА РАЗРЕШЕНА ТОЛЬКО ЗДЕСЬ\n"+
                "Некромантия работает с неживым эхом без воскрешения. Магия крови использует синтетический медицинский суррогат без донора. Проклятие замыкается на учебном чучеле. Магия Тени создаёт изолированный отпечаток без прав скрытности. Магия Хаоса требует ограниченной стабилизации.\n\n"+
                "Каждый результат расходует реальный груз, получает неизменяемую запись и увеличивает серверную экспозицию. Просмотр, ошибка, другой сектор и повтор транзакции опыта не дают.";
            for(int i=0;i<buttons.Length;i++)buttons[i].interactable=!loading&&state!=null&&Unlocked(Skills[i]);
            refresh.interactable=!loading;
        }
        private static string Title(string skillId)=>skillId switch
        {"necromancy"=>"НЕКРО","blood-magic"=>"КРОВЬ","curses"=>"ПРОКЛЯТИЕ",
            "shadow-magic"=>"ТЕНЬ","chaos-magic"=>"ХАОС",_=>"ШКОЛА"};
        private static string ErrorText(string error)
        {
            if(!string.IsNullOrWhiteSpace(error)&&error.StartsWith("profession-cargo-required:",StringComparison.Ordinal))
                return "В КАПСУЛЕ НЕТ НУЖНОГО СЫРЬЯ";
            return error switch{"provider-out-of-range"=>"ПРАКТИКА ДОПУСТИМА ТОЛЬКО У КОНКЛАВА В МУРАВЕЙНИКЕ 36",
                "character-busy"=>"ПЕРСОНАЖ ЗАНЯТ","character-inactive"=>"АКТИВНЫЙ ПЕРСОНАЖ ИЗМЕНИЛСЯ",
                "skill-locked"=>"СНАЧАЛА ОТКРОЙТЕ ДОПУСК",_=>"ОПЕРАЦИЯ ОТКЛОНЕНА: "+error};
        }
    }
}
