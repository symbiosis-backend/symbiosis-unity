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
    internal static class DLWArcanumSynthesisProfessionService
    {
        [Serializable] internal sealed class Artifact
        {
            public string artifactId;
            public string skillId;
            public string artifactType;
            public string providerId;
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
            public string operation;
            public string activeCharacterId;
            public bool atArcanum;
            public bool atLaboratory;
            public int laboratoryComposite;
            public Artifact[] artifacts;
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
                string.IsNullOrWhiteSpace(character))
            {
                completed?.Invoke(null);
                yield break;
            }
            var payload = new Request
            {
                token = session,
                characterId = character,
                transactionId = operation == "state" ? string.Empty : Guid.NewGuid().ToString("N")
            };
            string path = "/dynasty/world/profession-arcanum-synthesis/" + operation;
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
            catch (ArgumentException) { completed?.Invoke(null); }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWArcanumSynthesisProfessionRuntime : MonoBehaviour
    {
        private static readonly string[] ArcanumSkills =
            { "elements-path", "life-path", "transformation-path", "imperial-path" };
        private static readonly string[] LaboratorySkills =
            { "crystal-tech", "spell-sealing", "techno-engineering" };
        private RectTransform arcanum, laboratory, safeArea, worldRoot, activeAnchor;
        private GameObject window;
        private TMP_Text status, body;
        private readonly Button[] actionButtons = new Button[4];
        private Button refresh;
        private bool opened, minimized, loading;
        private string context = "arcanum", notice = string.Empty;
        private DLWArcanumSynthesisProfessionService.Response state;

        internal static void Create(RectTransform arcanum, RectTransform laboratory, RectTransform safeArea,
            RectTransform worldRoot)
        {
            if (arcanum == null || laboratory == null || safeArea == null || worldRoot == null ||
                worldRoot.GetComponent<DLWArcanumSynthesisProfessionRuntime>() != null) return;
            var runtime = worldRoot.gameObject.AddComponent<DLWArcanumSynthesisProfessionRuntime>();
            runtime.arcanum = arcanum;
            runtime.laboratory = laboratory;
            runtime.safeArea = safeArea;
            runtime.worldRoot = worldRoot;
            runtime.Build();
        }

        private void Build()
        {
            RectTransform frame = DLWObjectWindowUi.Frame(safeArea, "ArcanumSynthesisProfessionWindow",
                "ПРАКТИКА АРКАНУМА И ТЕХНОМАГИИ", Close, Minimize);
            window = frame.gameObject;
            status = DLWObjectWindowUi.Label(frame, "Status", "ЗАГРУЗКА…", 21f,
                new Vector2(.035f, .81f), new Vector2(.965f, .875f));
            body = DLWObjectWindowUi.ScrollText(frame, "ArcanumSynthesisProfessionBody", 21f);
            if (body.transform.parent is RectTransform bodyRect)
                DLWMarketUi.SetAnchors(bodyRect, new Vector2(.035f, .31f), new Vector2(.965f, .79f));
            for (int i = 0; i < actionButtons.Length; i++)
            {
                int index = i;
                float x0 = .035f + i * .175f;
                actionButtons[i] = DLWObjectWindowUi.Button(frame, "Practice_" + i, "ИСПЫТАНИЕ",
                    () => Act(index), new Vector2(x0, .165f), new Vector2(x0 + .16f, .275f));
            }
            refresh = DLWObjectWindowUi.Button(frame, "Refresh", "ОБНОВИТЬ",
                Refresh, new Vector2(.755f, .165f), new Vector2(.965f, .275f));
            window.SetActive(false);
            CreateAction(arcanum, "ПРАКТИКА ЧЕТЫРЁХ ПУТЕЙ", "arcanum",
                "Сертифицированные испытания Стихий, Жизни, Преображения и Имперского пути.");
            CreateAction(laboratory, "ТЕХНОМАГИЧЕСКАЯ ПРИЁМКА", "laboratory",
                "Испытания кристалла, законной печати и техномагического устройства на реальном композите.");
            DLWObjectActionRuntime.CreateRestoreAction(safeArea, () => activeAnchor,
                "ПРАКТИКА АРКАНУМА", Restore, () => opened && minimized && Near(activeAnchor),
                "Развернуть окно профессиональной практики.");
        }

        private void CreateAction(RectTransform anchor, string label, string source, string description)
        {
            DLWObjectActionRuntime.CreateWorldAction(safeArea, () => anchor, label,
                () => OpenAt(anchor, source), () => !opened && Near(anchor), description, "activity",
                new DLWObjectActionRuntime.InformationCard
                {
                    Title = label,
                    IconKey = "info",
                    Description = "Опыт выдаётся только после серверной приёмки результата и атомарного расхода сырья. Запретные школы здесь недоступны."
                });
        }

        private float Range(RectTransform anchor) => anchor == arcanum ? 1900f : 920f;
        private bool Near(RectTransform anchor)
        {
            DLWPlayerCapsuleController capsule = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            RectTransform player = capsule != null ? capsule.transform as RectTransform : null;
            return player != null && anchor != null &&
                Vector2.Distance(player.anchoredPosition, anchor.anchoredPosition) <= Range(anchor);
        }
        private void OpenAt(RectTransform anchor, string source)
        {
            if (opened || !Near(anchor)) return;
            activeAnchor = anchor;
            context = source;
            notice = string.Empty;
            opened = true;
            minimized = false;
            window.SetActive(true);
            window.transform.SetAsLastSibling();
            Refresh();
        }
        private void Close() { if (!loading) { opened = minimized = false; window.SetActive(false); } }
        private void Minimize() { if (opened && !loading) { minimized = true; window.SetActive(false); } }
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
            StartCoroutine(DLWArcanumSynthesisProfessionService.Send("state", response =>
            {
                loading = false;
                if (response != null && response.success)
                {
                    state = response;
                    notice = string.Empty;
                    DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                }
                else notice = response == null ? "НЕТ СОЕДИНЕНИЯ С СЕРВЕРОМ" : ErrorText(response.error);
                Render();
            }));
        }
        private void Act(int index)
        {
            string[] skills = context == "arcanum" ? ArcanumSkills : LaboratorySkills;
            if (loading || index < 0 || index >= skills.Length || !Unlocked(skills[index])) return;
            string skillId = skills[index];
            loading = true;
            Render();
            StartCoroutine(DLWArcanumSynthesisProfessionService.Send(skillId + "-complete", response =>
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
                notice = SuccessText(skillId);
                state.laboratoryComposite = response.laboratoryComposite;
                Render();
            }));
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
            status.text = loading ? "СЕРВЕР ПРОВОДИТ ПРИЁМКУ…" :
                !string.IsNullOrWhiteSpace(notice) ? notice : state == null ? "СОСТОЯНИЕ НЕ ЗАГРУЖЕНО" :
                context == "arcanum" ? "ЛИЦЕНЗИРОВАННЫЕ ПУТИ · СЕКТОР 8" :
                "КОМПОЗИТ НА СКЛАДЕ: " + state.laboratoryComposite;
            body.text = context == "arcanum"
                ? "ЧЕТЫРЕ ПРАКТИКИ\nСтихии: 1 топливный концентрат → ограниченное воздействие.\n" +
                  "Жизнь: 1 лекарственный концентрат → измеренная работа с разрешённой культурой.\n" +
                  "Преображение: металл + минерал → стабильный образец без создания ценности из ничего.\n" +
                  "Имперский путь: 1 энергокапсула → зарегистрированное испытание учебного контура."
                : "ТЕХНОМАГИЧЕСКАЯ ПРИЁМКА\nКристаллотехника: энергокапсула + 1 композит.\n" +
                  "Запечатывание: топливный концентрат + 1 композит; только законный служебный свет.\n" +
                  "Инженерия: мехатронный комплект + 2 композита; нагрузка и безопасное отключение.\n\n" +
                  "Автоматическое производство композита не даёт личный опыт. Запретные эффекты отклоняются сервером.";
            string[] skills = context == "arcanum" ? ArcanumSkills : LaboratorySkills;
            for (int i = 0; i < actionButtons.Length; i++)
            {
                bool visible = i < skills.Length;
                actionButtons[i].gameObject.SetActive(visible);
                if (!visible) continue;
                TMP_Text label = actionButtons[i].GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.text = SkillTitle(skills[i]);
                actionButtons[i].interactable = !loading && state != null && Unlocked(skills[i]);
            }
            refresh.interactable = !loading;
        }
        private static string SkillTitle(string skillId) => skillId switch
        {
            "elements-path" => "СТИХИИ",
            "life-path" => "ЖИЗНЬ",
            "transformation-path" => "ПРЕОБРАЖЕНИЕ",
            "imperial-path" => "ИМПЕРСКИЙ",
            "crystal-tech" => "КРИСТАЛЛ",
            "spell-sealing" => "ПЕЧАТЬ",
            "techno-engineering" => "УСТРОЙСТВО",
            _ => "ИСПЫТАНИЕ"
        };
        private static string SuccessText(string skillId) => "СЕРВЕР ПРИНЯЛ РЕЗУЛЬТАТ: " + SkillTitle(skillId);
        private static string ErrorText(string error)
        {
            if (!string.IsNullOrWhiteSpace(error) && error.StartsWith("profession-cargo-required:",
                    StringComparison.Ordinal)) return "В КАПСУЛЕ НЕТ НУЖНОГО СЫРЬЯ";
            return error switch
            {
                "provider-out-of-range" => "СЕРВЕР НЕ ПОДТВЕРДИЛ НУЖНУЮ СТАНЦИЮ",
                "drone-nitride-composite-required" => "НА СКЛАДЕ НЕДОСТАТОЧНО ДРОНОВОГО КОМПОЗИТА",
                "character-busy" => "ПЕРСОНАЖ ЗАНЯТ ДРУГИМ ДЕЙСТВИЕМ",
                "character-inactive" => "АКТИВНЫЙ ПЕРСОНАЖ ИЗМЕНИЛСЯ",
                "skill-locked" => "СНАЧАЛА ОТКРОЙТЕ НУЖНЫЙ ДОПУСК",
                "forbidden-school-rejected" => "ЗАПРЕТНАЯ ШКОЛА ДОПУСКАЕТСЯ ТОЛЬКО В МУРАВЕЙНИКЕ",
                _ => "ОПЕРАЦИЯ ОТКЛОНЕНА: " + (string.IsNullOrWhiteSpace(error) ? "НЕИЗВЕСТНАЯ ОШИБКА" : error)
            };
        }
    }
}
