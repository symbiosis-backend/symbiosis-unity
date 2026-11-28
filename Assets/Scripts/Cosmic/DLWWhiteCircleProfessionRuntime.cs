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
    internal static class DLWWhiteCircleProfessionService
    {
        [Serializable]
        internal sealed class Case
        {
            public string caseId;
            public string characterId;
            public string caseType;
            public string status;
            public string sourceEntityId;
            public string resourceId;
            public bool chamberWitnessed;
        }

        [Serializable]
        internal sealed class Evidence
        {
            public string evidenceId;
            public string sourceEntityId;
            public string sourceKind;
            public string resourceId;
            public int remainingAmount;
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
            public Case activeCase;
            public Evidence corrosionEvidence;
            public Evidence wreckEvidence;
            public bool atCathedral;
            public bool atChamber;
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
            public string caseId;
        }

        internal static IEnumerator Send(string operation, string caseId, Action<Response> completed)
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
                caseId = caseId ?? string.Empty
            };
            string path = "/dynasty/world/profession-white-circle/" + operation;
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
    internal sealed class DLWWhiteCircleProfessionRuntime : MonoBehaviour
    {
        private const float InteractionRange = 1500f;
        private RectTransform cathedral, chamber, safeArea, worldRoot, activeAnchor;
        private GameObject window;
        private TMP_Text status, body;
        private Button primary, refresh;
        private bool opened, minimized, loading;
        private string context = "cathedral", notice = string.Empty;
        private DLWWhiteCircleProfessionService.Response state;

        internal static void Create(RectTransform cathedral, RectTransform chamber, RectTransform safeArea,
            RectTransform worldRoot)
        {
            if (cathedral == null || chamber == null || safeArea == null || worldRoot == null ||
                worldRoot.GetComponent<DLWWhiteCircleProfessionRuntime>() != null) return;
            var runtime = worldRoot.gameObject.AddComponent<DLWWhiteCircleProfessionRuntime>();
            runtime.cathedral = cathedral;
            runtime.chamber = chamber;
            runtime.safeArea = safeArea;
            runtime.worldRoot = worldRoot;
            runtime.Build();
        }

        private void Build()
        {
            RectTransform frame = DLWObjectWindowUi.Frame(safeArea, "WhiteCircleProfessionWindow",
                "ДЕЛО БЕЛОГО КРУГА", Close, Minimize);
            window = frame.gameObject;
            status = DLWObjectWindowUi.Label(frame, "Status", "ЗАГРУЗКА…", 22f,
                new Vector2(.035f, .80f), new Vector2(.965f, .875f));
            body = DLWObjectWindowUi.ScrollText(frame, "WhiteCircleProfessionBody", 23f);
            if (body.transform.parent is RectTransform bodyRect)
                DLWMarketUi.SetAnchors(bodyRect, new Vector2(.035f, .19f), new Vector2(.965f, .775f));
            primary = DLWObjectWindowUi.Button(frame, "WhiteCirclePrimary", "ПРОДОЛЖИТЬ",
                Act, new Vector2(.035f, .045f), new Vector2(.70f, .145f));
            refresh = DLWObjectWindowUi.Button(frame, "WhiteCircleRefresh", "ОБНОВИТЬ",
                Refresh, new Vector2(.72f, .045f), new Vector2(.965f, .145f));
            window.SetActive(false);

            CreateAction(cathedral, "СОБОРНЫЕ ОБРЯДЫ", "cathedral",
                "Очищение подтверждённого образца, ритуальная запись, клятва и погребальный архив обломков.");
            CreateAction(chamber, "ДЕЛО ИНКВИЗИЦИИ", "chamber",
                "Принять серверное свидетельство из трофея Коррозии, открыть дело, наложить печать или засвидетельствовать клятву.");
            DLWObjectActionRuntime.CreateRestoreAction(safeArea, () => activeAnchor,
                "ДЕЛО БЕЛОГО КРУГА", Restore, () => opened && minimized && Near(activeAnchor),
                "Развернуть окно дела Белого Круга.");
        }

        private void CreateAction(RectTransform anchor, string label, string source, string description)
        {
            DLWObjectActionRuntime.CreateWorldAction(safeArea, () => anchor, label,
                () => OpenAt(anchor, source), () => !opened && Near(anchor), description, "activity",
                new DLWObjectActionRuntime.InformationCard
                {
                    Title = label,
                    IconKey = "info",
                    Description = "Опыт выдаёт только сервер: после принятого свидетельства, устойчивой печати, завершённого обряда, маршрута клятвы или архивирования обломка."
                });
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
            if (opened || !Near(anchor)) return;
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
            StartCoroutine(DLWWhiteCircleProfessionService.Send("state", string.Empty, response =>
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
            StartCoroutine(DLWWhiteCircleProfessionService.Send(operation, state.activeCase?.caseId ?? string.Empty,
                response =>
                {
                    loading = false;
                    if (response == null || !response.success)
                    {
                        notice = response == null ? "НЕТ СОЕДИНЕНИЯ С СЕРВЕРОМ" : ErrorText(response.error);
                        Render();
                        return;
                    }
                    DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                    if (response.capsuleCargo != null) DLWOnlineCapsuleCargoRuntime.Apply(response.capsuleCargo);
                    DLWProfessionSkillProgress progress = response.professionReward?.progress ?? response.progress;
                    if (progress != null)
                        DLWOnlineCharacterRosterService.ApplyProfessionProgress(response.activeCharacterId,
                            progress, ProfileService.GetCurrentSessionToken());
                    notice = SuccessText(operation);
                    state.activeCase = response.activeCase;
                    Refresh();
                }));
        }

        private string ResolveOperation()
        {
            string stage = state?.activeCase?.status ?? string.Empty;
            if (context == "chamber" && string.IsNullOrWhiteSpace(stage) && state?.corrosionEvidence != null &&
                Unlocked("investigation")) return "investigation-complete";
            if (context == "chamber" && stage == "investigated" && Unlocked("magic-containment"))
                return "containment-complete";
            if (context == "cathedral" && stage == "contained" && Unlocked("purification"))
                return "purification-complete";
            if (context == "cathedral" && stage == "purified" && Unlocked("rituals"))
                return "rituals-complete";
            if (context == "cathedral" && stage == "ritualized" && Unlocked("oaths"))
                return "oaths-start";
            if (context == "chamber" && stage == "oath-route" && state?.activeCase != null &&
                !state.activeCase.chamberWitnessed && Unlocked("oaths")) return "oaths-witness";
            if (context == "cathedral" && stage == "oath-route" && state?.activeCase?.chamberWitnessed == true &&
                Unlocked("oaths")) return "oaths-complete";
            if (context == "cathedral" && string.IsNullOrWhiteSpace(stage) && state?.wreckEvidence != null &&
                Unlocked("funerary")) return "funerary-complete";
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
            string stage = state?.activeCase?.status ?? string.Empty;
            string operation = ResolveOperation();
            status.text = loading ? "СЕРВЕР ПРОВЕРЯЕТ ДОКАЗАТЕЛЬСТВА…" :
                !string.IsNullOrWhiteSpace(notice) ? notice : state == null ? "СОСТОЯНИЕ НЕ ЗАГРУЖЕНО" : StageTitle(stage);
            body.text = "ЦЕПОЧКА ОЧИЩЕНИЯ\n" +
                "Поднимите трофей из уничтоженной единицы Коррозии. Палата проверяет серверное происхождение и герметизирует образец; Собор очищает его и фиксирует завершённый ритуал.\n\n" +
                "КЛЯТВА\nПосле ритуала клятва начинается в Соборе, получает отдельное свидетельство Палаты и только затем становится неизменяемой записью в Соборе.\n\n" +
                "ПОГРЕБАЛЬНЫЙ АРХИВ\nОбломок уничтоженного корабля принимается как реальный груз и архивируется без утверждения личности погибшего.\n\n" +
                "СВИДЕТЕЛЬСТВО КОРРОЗИИ: " + EvidenceText(state?.corrosionEvidence) +
                "\nСВИДЕТЕЛЬСТВО ОБЛОМКА: " + EvidenceText(state?.wreckEvidence) +
                "\nТЕКУЩИЙ ЭТАП: " + StageTitle(stage) +
                "\n\nЗапуск клятвы, просмотр, неверная станция, занятый персонаж и повтор транзакции опыта не дают. Запретные школы здесь не обслуживаются.";
            TMP_Text label = primary.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = OperationTitle(operation);
            primary.interactable = !loading && !string.IsNullOrWhiteSpace(operation);
            refresh.interactable = !loading;
        }

        private static string EvidenceText(DLWWhiteCircleProfessionService.Evidence value) => value == null
            ? "нет" : value.resourceId + " ×" + value.remainingAmount + " · " + value.sourceEntityId;

        private static string StageTitle(string stage) => stage switch
        {
            "investigated" => "ДОКАЗАТЕЛЬСТВО ПРИНЯТО · НАЛОЖИТЕ ПЕЧАТЬ В ПАЛАТЕ",
            "contained" => "ОБРАЗЕЦ ГЕРМЕТИЗИРОВАН · ЛЕТИТЕ В СОБОР",
            "purified" => "ОБРАЗЕЦ ОЧИЩЕН · ЗАВЕРШИТЕ РИТУАЛ",
            "ritualized" => "РИТУАЛ ЗАФИКСИРОВАН · НАЧНИТЕ КЛЯТВУ",
            "oath-route" => "КЛЯТВА В ПУТИ МЕЖДУ СОБОРОМ И ПАЛАТОЙ",
            "completed" => "ДЕЛО ЗАВЕРШЕНО",
            _ => "НОВОЕ ДЕЛО НЕ ОТКРЫТО"
        };

        private static string OperationTitle(string operation) => operation switch
        {
            "investigation-complete" => "ПРИНЯТЬ ДОКАЗАТЕЛЬСТВО",
            "containment-complete" => "НАЛОЖИТЬ ПЕЧАТЬ",
            "purification-complete" => "ОЧИСТИТЬ ОБРАЗЕЦ",
            "rituals-complete" => "ЗАВЕРШИТЬ РИТУАЛ",
            "oaths-start" => "НАЧАТЬ МАРШРУТ КЛЯТВЫ",
            "oaths-witness" => "ПОЛУЧИТЬ СВИДЕТЕЛЬСТВО ПАЛАТЫ",
            "oaths-complete" => "ЗАВЕРШИТЬ КЛЯТВУ",
            "funerary-complete" => "АРХИВИРОВАТЬ ОБЛОМОК",
            _ => "НЕТ ДОСТУПНОГО ДЕЙСТВИЯ"
        };

        private static string SuccessText(string operation) => operation switch
        {
            "investigation-complete" => "ЦЕПОЧКА ПРОИСХОЖДЕНИЯ ПРИНЯТА",
            "containment-complete" => "УСТОЙЧИВАЯ ПЕЧАТЬ СОЗДАНА",
            "purification-complete" => "ЗАГРЯЗНЕНИЕ ОБРАЗЦА УСТРАНЕНО",
            "rituals-complete" => "РИТУАЛЬНЫЙ РЕЗУЛЬТАТ ЗАПИСАН",
            "oaths-start" => "МАРШРУТ КЛЯТВЫ НАЧАТ · ОПЫТ НЕ ВЫДАН",
            "oaths-witness" => "ПАЛАТА ЗАСВИДЕТЕЛЬСТВОВАЛА КЛЯТВУ · ОПЫТ НЕ ВЫДАН",
            "oaths-complete" => "НЕИЗМЕНЯЕМАЯ КЛЯТВА АКТИВИРОВАНА",
            "funerary-complete" => "ОБЛОМОК ПЕРЕДАН В АРХИВ",
            _ => "РЕЗУЛЬТАТ ПРИНЯТ"
        };

        private static string ErrorText(string error)
        {
            if (!string.IsNullOrWhiteSpace(error) && error.StartsWith("recovered-cargo-required:",
                    StringComparison.Ordinal)) return "СВЯЗАННЫЙ ТРОФЕЙ УЖЕ НЕ НАХОДИТСЯ В КАПСУЛЕ";
            return error switch
            {
                "provider-out-of-range" => "СЕРВЕР НЕ ПОДТВЕРДИЛ НУЖНУЮ СТАНЦИЮ",
                "corrosion-recovery-evidence-required" => "СНАЧАЛА ПОДНИМИТЕ ТРОФЕЙ ИЗ УНИЧТОЖЕННОЙ ЕДИНИЦЫ КОРРОЗИИ",
                "wreck-recovery-evidence-required" => "НЕТ ПОДТВЕРЖДЁННОГО ОБЛОМКА УНИЧТОЖЕННОГО КОРАБЛЯ",
                "inquisition-witness-required" => "СНАЧАЛА ПОЛУЧИТЕ СВИДЕТЕЛЬСТВО ПАЛАТЫ",
                "character-busy" => "ПЕРСОНАЖ ЗАНЯТ ДРУГИМ ДЕЙСТВИЕМ",
                "character-inactive" => "АКТИВНЫЙ ПЕРСОНАЖ ИЗМЕНИЛСЯ",
                "skill-locked" => "СНАЧАЛА ОТКРОЙТЕ НУЖНЫЙ ДОПУСК",
                "white-circle-case-already-active" => "СНАЧАЛА ЗАВЕРШИТЕ ТЕКУЩЕЕ ДЕЛО",
                _ => "ОПЕРАЦИЯ ОТКЛОНЕНА: " +
                    (string.IsNullOrWhiteSpace(error) ? "НЕИЗВЕСТНАЯ ОШИБКА" : error)
            };
        }
    }
}
