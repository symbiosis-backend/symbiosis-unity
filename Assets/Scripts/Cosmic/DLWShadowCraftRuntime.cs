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
    internal static class DLWShadowCraftService
    {
        [Serializable]
        internal sealed class Job
        {
            public string jobId;
            public string characterId;
            public string status;
            public string resourceId;
            public int amount;
            public string receiverId;
            public string artifactId;
        }

        [Serializable]
        internal sealed class CargoCandidate
        {
            public string resourceId;
            public int amount;
        }

        [Serializable]
        internal sealed class Reward
        {
            public string characterId;
            public DLWProfessionSkillProgress progress;
        }

        [Serializable]
        internal sealed class Response
        {
            public bool success;
            public bool replayed;
            public string operation;
            public string activeCharacterId;
            public Job activeJob;
            public CargoCandidate cargoCandidate;
            public bool atThievesGuild;
            public bool atSpyGuild;
            public bool atReceiver;
            public DLWProfessionSkillProgress[] progresses;
            public Reward professionReward;
            public DLWProfessionSkillProgress progress;
            public DLWOnlineCapsuleCargoSnapshot capsuleCargo;
            public string serverTime;
            public string error;
        }

        [Serializable]
        private sealed class Request
        {
            public string token;
            public string characterId;
            public string transactionId;
            public string jobId;
            public string resourceId;
        }

        internal static IEnumerator Send(string operation, string jobId, string resourceId,
            Action<Response> completed)
        {
            string session = ProfileService.GetCurrentSessionToken();
            string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            if (!DLWOnlineWorldRuntime.CanUseServerWorld || string.IsNullOrWhiteSpace(session) ||
                string.IsNullOrWhiteSpace(character))
            {
                completed?.Invoke(null);
                yield break;
            }

            var payload = new Request
            {
                token = session,
                characterId = character,
                transactionId = operation == "state" ? string.Empty : Guid.NewGuid().ToString("N"),
                jobId = jobId ?? string.Empty,
                resourceId = resourceId ?? string.Empty
            };
            string path = "/dynasty/world/profession-shadow/" + operation;
            using var request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path), "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 10;
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, session);
            yield return request.SendWebRequest();

            if (session != ProfileService.GetCurrentSessionToken() ||
                character != DLWOnlineCharacterRosterService.ActiveCharacterId)
            {
                completed?.Invoke(null);
                yield break;
            }
            try
            {
                completed?.Invoke(string.IsNullOrWhiteSpace(request.downloadHandler?.text)
                    ? null : JsonUtility.FromJson<Response>(request.downloadHandler.text));
            }
            catch (ArgumentException)
            {
                completed?.Invoke(null);
            }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWShadowCraftRuntime : MonoBehaviour
    {
        private const float InteractionRange = 1500f;
        private RectTransform thievesGuild, spyGuild, receiver, safeArea, worldRoot, activeAnchor;
        private GameObject window;
        private TMP_Text status, body;
        private Button primary, refresh;
        private bool opened, minimized, loading;
        private string context = "thieves", notice = string.Empty;
        private DLWShadowCraftService.Response state;

        internal static void Create(RectTransform thievesGuild, RectTransform spyGuild, RectTransform receiver,
            RectTransform safeArea, RectTransform worldRoot)
        {
            if (thievesGuild == null || spyGuild == null || receiver == null || safeArea == null ||
                worldRoot == null || worldRoot.GetComponent<DLWShadowCraftRuntime>() != null) return;
            var runtime = worldRoot.gameObject.AddComponent<DLWShadowCraftRuntime>();
            runtime.thievesGuild = thievesGuild;
            runtime.spyGuild = spyGuild;
            runtime.receiver = receiver;
            runtime.safeArea = safeArea;
            runtime.worldRoot = worldRoot;
            runtime.Build();
        }

        private void Build()
        {
            RectTransform frame = DLWObjectWindowUi.Frame(safeArea, "ShadowCraftWindow",
                "ТЕНЕВАЯ ЦЕПОЧКА", Close, Minimize);
            window = frame.gameObject;
            status = DLWObjectWindowUi.Label(frame, "Status", "ЗАГРУЗКА…", 22f,
                new Vector2(.035f, .80f), new Vector2(.965f, .875f));
            body = DLWObjectWindowUi.ScrollText(frame, "ShadowCraftBody", 23f);
            if (body.transform.parent is RectTransform bodyRect)
                DLWMarketUi.SetAnchors(bodyRect, new Vector2(.035f, .19f), new Vector2(.965f, .775f));
            primary = DLWObjectWindowUi.Button(frame, "ShadowCraftPrimary", "ПРОДОЛЖИТЬ",
                Act, new Vector2(.035f, .045f), new Vector2(.70f, .145f));
            refresh = DLWObjectWindowUi.Button(frame, "ShadowCraftRefresh", "ОБНОВИТЬ",
                Refresh, new Vector2(.72f, .045f), new Vector2(.965f, .145f));
            window.SetActive(false);

            CreateAction(thievesGuild, "ТЕНЕВОЙ ГРУЗ И МАНИФЕСТ", "thieves",
                "Поместить единицу реального груза в серверный тайник или оформить фиктивный манифест после доставки.");
            CreateAction(spyGuild, "СКРЫТЫЙ МАРШРУТ", "spy",
                "Запустить проверочный маршрут только для уже доставленного груза с серверным манифестом.");
            CreateAction(receiver, "ТЕНЕВОЙ КОНТРАКТ", "receiver",
                "Передать груз или подтвердить прибытие по начатому скрытому маршруту.");
            DLWObjectActionRuntime.CreateRestoreAction(safeArea, () => activeAnchor,
                "ТЕНЕВАЯ ЦЕПОЧКА", Restore, () => opened && minimized && Near(activeAnchor),
                "Развернуть окно теневого контракта.");
        }

        private void CreateAction(RectTransform anchor, string label, string source, string description)
        {
            if (source != "receiver" && DLWObjectActionRuntime.TryBindStoryQuest(anchor,
                "ShadowCraft_" + source, () => DLWSpyContracts.ThievesUnlocked && !opened && Near(anchor),
                () => OpenAt(anchor, source))) return;
            DLWObjectActionRuntime.CreateWorldAction(safeArea, () => anchor, label,
                () => OpenAt(anchor, source), () => DLWSpyContracts.ThievesUnlocked && !opened && Near(anchor),
                description, "activity");
        }

        private bool Near(RectTransform anchor)
        {
            DLWPlayerCapsuleController capsule = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            RectTransform player = capsule != null ? capsule.transform as RectTransform : null;
            return player != null && anchor != null &&
                Vector2.Distance(player.anchoredPosition, anchor.anchoredPosition) <= InteractionRange;
        }

        private void OpenAt(RectTransform anchor, string source)
        {
            if (!DLWSpyContracts.ThievesUnlocked || opened || !Near(anchor)) return;
            activeAnchor = anchor;
            context = source;
            opened = true;
            minimized = false;
            notice = string.Empty;
            window.SetActive(true);
            window.transform.SetAsLastSibling();
            Refresh();
        }

        private void Close()
        {
            if (loading) return;
            opened = minimized = false;
            window.SetActive(false);
        }

        private void Minimize()
        {
            if (!opened || loading) return;
            minimized = true;
            window.SetActive(false);
        }

        private void Restore()
        {
            if (!opened || !Near(activeAnchor)) return;
            minimized = false;
            window.SetActive(true);
            window.transform.SetAsLastSibling();
            Refresh();
        }

        private void Refresh()
        {
            if (loading) return;
            loading = true;
            Render();
            StartCoroutine(DLWShadowCraftService.Send("state", string.Empty, string.Empty, response =>
            {
                loading = false;
                if (response != null && response.success)
                {
                    state = response;
                    DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                }
                else notice = response == null ? "НЕТ СОЕДИНЕНИЯ С СЕРВЕРОМ" : ErrorText(response.error);
                Render();
            }));
        }

        private void Act()
        {
            if (loading || state == null) return;
            string operation = ResolveOperation();
            if (string.IsNullOrWhiteSpace(operation)) return;
            loading = true;
            Render();
            StartCoroutine(DLWShadowCraftService.Send(operation, state.activeJob?.jobId ?? string.Empty,
                state.cargoCandidate?.resourceId ?? string.Empty, response =>
            {
                loading = false;
                if (response == null || !response.success)
                {
                    notice = response == null ? "НЕТ СОЕДИНЕНИЯ С СЕРВЕРОМ" : ErrorText(response.error);
                    Render();
                    return;
                }
                DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                DLWOnlineCapsuleCargoRuntime.Apply(response.capsuleCargo);
                DLWProfessionSkillProgress progress = response.professionReward?.progress ?? response.progress;
                if (progress != null)
                    DLWOnlineCharacterRosterService.ApplyProfessionProgress(response.activeCharacterId,
                        progress, ProfileService.GetCurrentSessionToken());
                notice = SuccessText(operation);
                state.activeJob = response.activeJob;
                Refresh();
            }));
        }

        private string ResolveOperation()
        {
            if (state == null) return string.Empty;
            string stage = state.activeJob?.status ?? string.Empty;
            if (context == "thieves" && string.IsNullOrWhiteSpace(stage) && state.cargoCandidate != null &&
                Unlocked("smuggling")) return "smuggling-start";
            if (context == "receiver" && stage == "consignment" && Unlocked("smuggling"))
                return "smuggling-complete";
            if (context == "thieves" && stage == "delivered" && Unlocked("forgery"))
                return "forgery-complete";
            if (context == "spy" && stage == "forged" && Unlocked("covert-guidance"))
                return "covert-guidance-start";
            if (context == "receiver" && stage == "guiding" && Unlocked("covert-guidance"))
                return "covert-guidance-complete";
            return string.Empty;
        }

        private bool Unlocked(string skillId)
        {
            if (state?.progresses != null)
                foreach (DLWProfessionSkillProgress item in state.progresses)
                    if (item != null && item.skillId == skillId) return item.unlocked;
            return DLWOnlineCharacterRosterService.TryGetActive(out DLWOnlineCharacterRecord character) &&
                DLWProfessionProgress.IsUnlocked(character.professionSkills, skillId);
        }

        private void Render()
        {
            if (status == null || body == null) return;
            string stage = state?.activeJob?.status ?? string.Empty;
            string operation = ResolveOperation();
            status.text = loading ? "СЕРВЕР ПРОВЕРЯЕТ ЦЕПОЧКУ…" : !string.IsNullOrWhiteSpace(notice) ? notice :
                state == null ? "СОСТОЯНИЕ НЕ ЗАГРУЖЕНО" : StageTitle(stage);
            string cargo = state?.cargoCandidate == null ? "нет свободной единицы груза" :
                state.cargoCandidate.resourceId + " ×" + state.cargoCandidate.amount;
            body.text = "КОНТРАБАНДА\n" + (Unlocked("smuggling") ? "● допуск открыт" : "○ допуск закрыт") +
                "\nГруз из капсулы помещается в серверный тайник и считается практикой только после передачи курьеру.\n\n" +
                "ПОДДЕЛКА\n" + (Unlocked("forgery") ? "● допуск открыт" : "○ допуск закрыт") +
                "\nФиктивный манифест создаётся только для подтверждённой доставки. Он не меняет личность, доступ или настоящие лицензии.\n\n" +
                "СКРЫТЫЙ ПРОВОДНИК\n" + (Unlocked("covert-guidance") ? "● допуск открыт" : "○ допуск закрыт") +
                "\nМаршрут начинается у шпионов и завершается только при реальном прибытии к курьеру.\n\n" +
                "ТЕКУЩИЙ ЭТАП: " + StageTitle(stage) + "\nГРУЗ ДЛЯ НОВОГО ТАЙНИКА: " + cargo +
                "\n\nЗапуск, открытие окна, неверная точка, смена персонажа и replay опыта не дают.";
            TMP_Text label = primary.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = OperationTitle(operation);
            primary.interactable = !loading && !string.IsNullOrWhiteSpace(operation);
            refresh.interactable = !loading;
        }

        private static string StageTitle(string stage) => stage switch
        {
            "consignment" => "ГРУЗ В ТАЙНИКЕ · ЛЕТИТЕ К КУРЬЕРУ",
            "delivered" => "ГРУЗ ПЕРЕДАН · ВЕРНИТЕСЬ К ВОРАМ",
            "forged" => "МАНИФЕСТ ГОТОВ · ЛЕТИТЕ К ШПИОНАМ",
            "guiding" => "МАРШРУТ НАЧАТ · ДОСТИГНИТЕ КУРЬЕРА",
            "completed" => "ЦЕПОЧКА ЗАВЕРШЕНА",
            _ => "НОВАЯ ЦЕПОЧКА ГОТОВА"
        };

        private static string OperationTitle(string operation) => operation switch
        {
            "smuggling-start" => "ПОМЕСТИТЬ 1 ЕД. В ТАЙНИК",
            "smuggling-complete" => "ПЕРЕДАТЬ ГРУЗ КУРЬЕРУ",
            "forgery-complete" => "СОЗДАТЬ ФИКТИВНЫЙ МАНИФЕСТ",
            "covert-guidance-start" => "НАЧАТЬ СКРЫТЫЙ МАРШРУТ",
            "covert-guidance-complete" => "ПОДТВЕРДИТЬ ПРИБЫТИЕ",
            _ => "НЕТ ДОСТУПНОГО ДЕЙСТВИЯ"
        };

        private static string SuccessText(string operation) => operation switch
        {
            "smuggling-start" => "ГРУЗ ПРИНЯТ В СЕРВЕРНЫЙ ТАЙНИК",
            "smuggling-complete" => "ПЕРЕДАЧА КУРЬЕРУ ПОДТВЕРЖДЕНА",
            "forgery-complete" => "ФИКТИВНЫЙ МАНИФЕСТ СОЗДАН",
            "covert-guidance-start" => "СКРЫТЫЙ МАРШРУТ НАЧАТ",
            "covert-guidance-complete" => "СКРЫТЫЙ МАРШРУТ ПОДТВЕРЖДЁН",
            _ => "РЕЗУЛЬТАТ ПРИНЯТ"
        };

        private static string ErrorText(string error)
        {
            if (!string.IsNullOrWhiteSpace(error) && error.StartsWith("insufficient-capsule-resource:",
                    StringComparison.Ordinal)) return "В КАПСУЛЕ НЕТ ВЫБРАННОГО ГРУЗА";
            return error switch
            {
                "provider-out-of-range" => "СЕРВЕР НЕ ПОДТВЕРДИЛ СТАНЦИЮ",
                "receiver-out-of-range" => "СЕРВЕР НЕ ПОДТВЕРДИЛ ПРИБЛИЖЕНИЕ К КУРЬЕРУ",
                "character-busy" => "ПЕРСОНАЖ ЗАНЯТ ДРУГИМ ДЕЙСТВИЕМ",
                "character-inactive" => "АКТИВНЫЙ ПЕРСОНАЖ ИЗМЕНИЛСЯ",
                "skill-locked" => "СНАЧАЛА ОТКРОЙТЕ НУЖНЫЙ ДОПУСК",
                "shadow-job-already-active" => "СНАЧАЛА ЗАВЕРШИТЕ ТЕКУЩУЮ ЦЕПОЧКУ",
                _ => "ОПЕРАЦИЯ ОТКЛОНЕНА: " +
                    (string.IsNullOrWhiteSpace(error) ? "НЕИЗВЕСТНАЯ ОШИБКА" : error)
            };
        }
    }
}
