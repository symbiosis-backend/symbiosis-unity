using System;
using System.Collections;
using System.Text;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Developer-only projection and fleet-target request surface. All stocks, projects and ships remain server authoritative.
    [DisallowMultipleComponent]
    internal sealed class DLWEternalShadowsStrategicSynodRuntime : MonoBehaviour
    {
        private const string SceneName = "DLW_AntNest";
        private const string StatusPath = "/dynasty/world/eternal-shadows/strategic-control/status";
        private const string SynodStatusPath = "/dynasty/world/eternal-shadows/synod/status";
        private const string EscortOrderPath = "/dynasty/world/eternal-shadows/synod/escort-order";
        private const string SpritePath = "DynastyLegacy/dlw_eternal_shadows_strategic_synod_v1";
        private const string EmblemPath = "DynastyLegacy/dlw_eternal_shadows_canonical_medallion_v1";
        private const string EconomyCapsulePath = "DynastyLegacy/dlw_eternal_shadows_synod_economy_capsule_v1";
        private const string FleetCapsulePath = "DynastyLegacy/dlw_eternal_shadows_synod_fleet_capsule_v1";
        private const string CivicCapsulePath = "DynastyLegacy/dlw_eternal_shadows_synod_civic_capsule_v1";
        private RectTransform safeArea, station, capsule;
        private GameObject frame;
        private TMP_Text subtitle, body;
        private ShadowStrategicStatus status;
        private UnityWebRequest pending;
        private string tab = "СВОДКА";
        private GameObject fleetControls;
        private TMP_Text fleetTierLabel;
        private int fleetTierIndex;
        private GameObject escortControls;
        private TMP_Text escortRouteLabel;
        private int escortRouteIndex;
        private EscortOrderRequest pendingEscortOrder;
        private Button issueFoodMandate;
        private string pendingFoodCommandId;
        private const string ReleasePath = "/dynasty/world/eternal-shadows/synod/releases";
        private SynodReleaseCandidate[] releases = Array.Empty<SynodReleaseCandidate>();
        private GameObject releaseControls;
        private Button launchRelease;
        private int releaseIndex;
        private string releaseMessage;
        private string selectedAdvisorId;
        private readonly SynodAdvisorVisual[] advisorVisuals = new SynodAdvisorVisual[3];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureForScene(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => EnsureForScene(scene);

        private static void EnsureForScene(Scene scene)
        {
            if (scene.name != SceneName ||
                FindAnyObjectByType<DLWEternalShadowsStrategicSynodRuntime>(FindObjectsInactive.Include) != null) return;
            GameObject root = new GameObject("DLWEternalShadowsStrategicSynodRuntime");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<DLWEternalShadowsStrategicSynodRuntime>();
        }

        private IEnumerator Start()
        {
            for (int attempt = 0; attempt < 180 && (safeArea == null || station == null); attempt++)
            {
                RectTransform world = null;
                foreach (RectTransform rect in Resources.FindObjectsOfTypeAll<RectTransform>())
                {
                    if (rect == null || rect.gameObject.scene != gameObject.scene) continue;
                    if (rect.name == "SafeArea") safeArea = rect;
                    else if (rect.name == "WorldObjects") world = rect;
                }
                if (world != null && station == null) BuildStation(world);
                yield return null;
            }
            if (safeArea == null || station == null) yield break;
            DLWObjectActionRuntime.CreateWorldAction(safeArea, () => station, "СТРАТЕГИЧЕСКИЙ СИНКЛИТ ЗАВЕТА",
                Open, Available, "Совет, резервы, W, флот и маршруты Союза Вечных Теней.", "industry");
            DLWObjectActionRuntime.CreateRestoreAction(safeArea, () => station, "СТРАТЕГИЧЕСКИЙ СИНКЛИТ ЗАВЕТА",
                Restore, () => frame != null && !frame.activeSelf && Available(), "Развернуть сводку Синклита.");
            foreach (SynodAdvisorVisual advisor in advisorVisuals)
            {
                SynodAdvisorVisual selected = advisor;
                DLWObjectActionRuntime.CreateWorldAction(safeArea, () => selected.capsule, selected.title,
                    () => OpenAdvisor(selected.advisorId), () => AvailableAdvisor(selected), selected.summary, "crew");
            }
        }

        private void BuildStation(RectTransform world)
        {
            station = new GameObject("EternalShadowsStrategicSynod01", typeof(RectTransform), typeof(Image))
                .GetComponent<RectTransform>();
            station.SetParent(world, false);
            station.anchorMin = station.anchorMax = station.pivot = new Vector2(.5f, .5f);
            station.anchoredPosition = new Vector2(0f, -7200f);
            station.sizeDelta = new Vector2(3000f, 3000f);
            Image image = station.GetComponent<Image>();
            image.sprite = global::DownloadedResources.Load<Sprite>(SpritePath);
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.color = image.sprite == null ? new Color(.22f, .12f, .3f, .92f) : Color.white;
            RectTransform emblem = new GameObject("CanonicalEternalShadowsMedallion", typeof(RectTransform), typeof(Image))
                .GetComponent<RectTransform>();
            emblem.SetParent(station, false);
            emblem.anchorMin = emblem.anchorMax = emblem.pivot = new Vector2(.5f, .5f);
            emblem.anchoredPosition = Vector2.zero;
            emblem.sizeDelta = new Vector2(930f, 930f);
            Image emblemImage = emblem.GetComponent<Image>();
            emblemImage.sprite = global::DownloadedResources.Load<Sprite>(EmblemPath);
            emblemImage.preserveAspect = true;
            emblemImage.raycastTarget = false;
            emblemImage.color = emblemImage.sprite == null ? Color.clear : Color.white;
            station.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, new Vector2(850f, 850f));
            BuildAdvisorCapsule(world, 0, "shadows-delegate-paths-01", "НОКС ТАР · ХРАНИТЕЛЬ ЗАПАСОВ", "Делегат Тайных Путей ведёт торговый и производственный доклад Синклиту.", EconomyCapsulePath, new Vector2(-1550f, -7100f));
            BuildAdvisorCapsule(world, 1, "shadows-delegate-crownless-01", "САЙРА БЕЗВЕНЕЧНАЯ · СТРАЖ МАРШРУТОВ", "Делегат Безвенечных Домов ведёт военный доклад Синклиту.", FleetCapsulePath, new Vector2(1550f, -7100f));
            BuildAdvisorCapsule(world, 2, "shadows-covenant-keeper-01", "САЭР НОКТ · ГЛАС ЗАВЕТА", "Хранитель исполняет решения и ведёт гражданский доклад, без права заменить голосование.", CivicCapsulePath, new Vector2(0f, -8750f));
            capsule = world.GetComponentInChildren<DLWPlayerCapsuleController>(true)?.transform as RectTransform;
        }

        private void BuildAdvisorCapsule(RectTransform world, int index, string advisorId, string title, string summary, string spritePath, Vector2 position)
        {
            RectTransform root = new GameObject("SynodAdvisorCapsule_" + advisorId, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            root.SetParent(world, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f, .5f);
            root.anchoredPosition = position;
            root.sizeDelta = new Vector2(720f, 720f);
            Image image = root.GetComponent<Image>();
            image.sprite = global::DownloadedResources.Load<Sprite>(spritePath);
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.color = image.sprite == null ? new Color(.34f, .16f, .44f, .92f) : Color.white;
            root.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, new Vector2(250f, 310f));
            TMP_Text label = DLWObjectWindowUi.Label(root, "Label", title, 16f, new Vector2(-.18f, -.13f), new Vector2(1.18f, .04f));
            label.alignment = TextAlignmentOptions.Center;
            advisorVisuals[index] = new SynodAdvisorVisual { advisorId = advisorId, title = title, summary = summary, capsule = root };
        }

        private bool Available()
        {
            if (station == null || (frame != null && frame.activeSelf) || ProfileService.I == null ||
                !ProfileService.I.HasVerifiedOzkullarDeveloperSession) return false;
            if (capsule == null)
                capsule = FindAnyObjectByType<DLWPlayerCapsuleController>(FindObjectsInactive.Include)?.transform as RectTransform;
            return capsule != null && Vector2.Distance(capsule.anchoredPosition, station.anchoredPosition) <= 2400f;
        }

        private bool AvailableAdvisor(SynodAdvisorVisual advisor)
        {
            return advisor != null && advisor.capsule != null && Available() &&
                Vector2.Distance(capsule.anchoredPosition, advisor.capsule.anchoredPosition) <= 1800f;
        }

        private void OpenAdvisor(string advisorId)
        {
            Open();
            selectedAdvisorId = advisorId;
            tab = "СОВЕТ";
            Render();
        }

        private void Open()
        {
            if (frame == null) BuildWindow();
            frame.SetActive(true);
            frame.transform.SetAsLastSibling();
            StartCoroutine(Fetch());
        }

        private void Restore() { if (frame != null) frame.SetActive(true); }
        private void Close() { if (frame != null) frame.SetActive(false); }
        private void Minimize() { if (frame != null) frame.SetActive(false); }

        private void BuildWindow()
        {
            RectTransform root = DLWObjectWindowUi.Frame(safeArea, "EternalShadowsStrategicSynodWindow",
                "СТРАТЕГИЧЕСКИЙ СИНКЛИТ ЗАВЕТА · СЕКТОР 36", Close, Minimize);
            frame = root.gameObject;
            subtitle = DLWObjectWindowUi.Label(root, "Authority", "Запрос подтверждённого сервером состояния…", 18f,
                new Vector2(.035f, .835f), new Vector2(.79f, .885f));
            DLWObjectWindowUi.Button(root, "RefreshSynod", "ОБНОВИТЬ", () =>
                StartCoroutine(tab == "РЕЛИЗЫ" ? FetchReleases() : Fetch()),
                new Vector2(.80f, .835f), new Vector2(.965f, .885f));
            string[] tabs = { "СВОДКА", "РЕЗЕРВЫ", "ФЛОТ", "СЕКТОРЫ", "СОВЕТ", "ДОНЕСЕНИЯ", "ПРИКАЗЫ", "РЕЛИЗЫ" };
            for (int index = 0; index < tabs.Length; index++)
            {
                string selected = tabs[index];
                float left = .035f + index * .116f;
                Button button = DLWObjectWindowUi.Button(root, "SynodTab_" + selected, selected,
                    () =>
                    {
                        tab = selected;
                        Render();
                        if (selected == "РЕЛИЗЫ") StartCoroutine(FetchReleases());
                    }, new Vector2(left, .76f), new Vector2(left + .109f, .825f));
                button.GetComponent<Image>().color = new Color(.12f, .045f, .18f, .97f);
            }
            RectTransform controls = new GameObject("FleetTargetControls", typeof(RectTransform)).GetComponent<RectTransform>();
            controls.SetParent(root, false);
            Set(controls, .035f, .685f, .965f, .745f);
            fleetControls = controls.gameObject;
            DLWObjectWindowUi.Button(controls, "PreviousTier", "◀", () => CycleTier(-1),
                new Vector2(0f, 0f), new Vector2(.1f, 1f));
            fleetTierLabel = DLWObjectWindowUi.Label(controls, "SelectedTier", "T1", 20f,
                new Vector2(.12f, 0f), new Vector2(.68f, 1f));
            fleetTierLabel.alignment = TextAlignmentOptions.Center;
            DLWObjectWindowUi.Button(controls, "DecreaseTarget", "− ЦЕЛЬ", () => SubmitTarget(-1),
                new Vector2(.7f, 0f), new Vector2(.84f, 1f));
            DLWObjectWindowUi.Button(controls, "IncreaseTarget", "+ ЦЕЛЬ", () => SubmitTarget(1),
                new Vector2(.85f, 0f), new Vector2(1f, 1f));
            RectTransform escortRoot = new GameObject("EscortOrderControls", typeof(RectTransform)).GetComponent<RectTransform>();
            escortRoot.SetParent(root, false);
            Set(escortRoot, .035f, .685f, .965f, .745f);
            escortControls = escortRoot.gameObject;
            DLWObjectWindowUi.Button(escortRoot, "PreviousEscortRoute", "◀", () => CycleEscort(-1),
                new Vector2(0f, 0f), new Vector2(.1f, 1f));
            escortRouteLabel = DLWObjectWindowUi.Label(escortRoot, "SelectedEscortRoute", "Нет задач", 18f,
                new Vector2(.12f, 0f), new Vector2(.47f, 1f));
            escortRouteLabel.alignment = TextAlignmentOptions.Center;
            issueFoodMandate = DLWObjectWindowUi.Button(escortRoot, "IssueFoodMandate", "ПОПОЛНИТЬ ЕДУ",
                () => StartCoroutine(PostFoodMandate()), new Vector2(.48f, 0f), new Vector2(.72f, 1f));
            DLWObjectWindowUi.Button(escortRoot, "IssueEscortOrder", "НАЗНАЧИТЬ ОХРАНУ", SubmitEscort,
                new Vector2(.73f, 0f), new Vector2(1f, 1f));
            RectTransform releaseRoot = new GameObject("ReleaseControls", typeof(RectTransform)).GetComponent<RectTransform>();
            releaseRoot.SetParent(root, false);
            Set(releaseRoot, .035f, .685f, .965f, .745f);
            releaseControls = releaseRoot.gameObject;
            DLWObjectWindowUi.Button(releaseRoot, "PreviousRelease", "◀", () => SelectRelease(-1),
                new Vector2(0f, 0f), new Vector2(.1f, 1f));
            DLWObjectWindowUi.Button(releaseRoot, "NextRelease", "▶", () => SelectRelease(1),
                new Vector2(.12f, 0f), new Vector2(.22f, 1f));
            launchRelease = DLWObjectWindowUi.Button(releaseRoot, "LaunchRelease", "ЗАПУСТИТЬ",
                () => { if (CanLaunchRelease()) StartCoroutine(FetchReleases(releases[releaseIndex].candidate_id)); },
                new Vector2(.7f, 0f), new Vector2(1f, 1f));
            Image host = new GameObject("SynodScrollHost", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            host.transform.SetParent(root, false);
            Set(host.rectTransform, .035f, .045f, .965f, .675f);
            host.color = new Color(.015f, .012f, .025f, .96f);
            body = DLWObjectWindowUi.ScrollText(host.rectTransform, "SynodBody", 21f);
            body.alignment = TextAlignmentOptions.TopLeft;
            body.enableAutoSizing = false;
            Render();
        }

        private IEnumerator Fetch()
        {
            if (pending != null || !isActiveAndEnabled) yield break;
            string token = ProfileService.I != null ? ProfileService.I.CurrentSessionToken : string.Empty;
            if (string.IsNullOrWhiteSpace(token)) { SetError("Нужна активная серверная сессия разработчика."); yield break; }
            pending = UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, StatusPath));
            pending.SetRequestHeader("Authorization", "Bearer " + token);
            BackendEndpoints.ApplyClientVersionHeaders(pending);
            pending.timeout = 8;
            yield return pending.SendWebRequest();
            if (!BackendEndpoints.RequestFailed(pending))
            {
                status = JsonUtility.FromJson<ShadowStrategicStatus>(pending.downloadHandler.text);
                if (status == null || !status.success) SetError("Синклит не получил состояние Союза Теней.");
                else
                {
                    pending.Dispose(); pending = null;
                    yield return FetchSynodState(token);
                    yield break;
                }
            }
            else SetError("Серверный снимок недоступен. Клиент не подставляет фиктивные запасы.");
            pending.Dispose(); pending = null;
        }

        private IEnumerator FetchSynodState(string token)
        {
            pending = UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, SynodStatusPath));
            pending.SetRequestHeader("Authorization", "Bearer " + token);
            BackendEndpoints.ApplyClientVersionHeaders(pending);
            pending.timeout = 8;
            yield return pending.SendWebRequest();
            bool renderedSnapshot = false;
            if (!BackendEndpoints.RequestFailed(pending))
            {
                ShadowSynodStatus synod = JsonUtility.FromJson<ShadowSynodStatus>(pending.downloadHandler.text);
                if (synod != null && synod.success)
                {
                    status.updatedAt = synod.updatedAt;
                    status.worldTick = synod.worldTick;
                    status.reports = synod.reports;
                    status.escortOptions = synod.escortOptions;
                    status.escortOrders = synod.escortOrders;
                    status.foodMandate = string.IsNullOrEmpty(synod.foodMandate?.orderId) ? null : synod.foodMandate;
                    status.foodDeliveries = synod.foodDeliveries;
                    status.journal = synod.journal;
                    renderedSnapshot = true;
                }
                else SetError("Синклит не получил подтверждённые донесения.");
            }
            else SetError("Донесения Синклита недоступны. Клиент не подставляет фиктивные данные.");
            pending.Dispose(); pending = null;
            if (renderedSnapshot) Render();
        }

        private void SetError(string message)
        {
            if (subtitle != null) subtitle.text = message;
            if (body != null) body.text = message;
        }

        private void Render()
        {
            if (body == null) return;
            if (releaseControls != null) releaseControls.SetActive(tab == "РЕЛИЗЫ");
            if (fleetControls != null) fleetControls.SetActive(tab == "ФЛОТ");
            if (escortControls != null) escortControls.SetActive(tab == "ПРИКАЗЫ");
            if (tab == "РЕЛИЗЫ")
            {
                RenderReleases();
                return;
            }
            if (status == null) { body.text = "Ожидание server-authoritative статистики."; return; }
            if (fleetControls != null) fleetControls.SetActive(tab == "ФЛОТ");
            if (escortControls != null) escortControls.SetActive(tab == "ПРИКАЗЫ");
            subtitle.text = "ДОСТУП РАЗРАБОТЧИКА · власть: " + status.authority + " · ревизия " + status.revision;
            StringBuilder text = new StringBuilder(2600);
            if (tab == "ДОНЕСЕНИЯ") RenderReports(text);
            else if (tab == "РЕЗЕРВЫ") RenderReserves(text);
            else if (tab == "ФЛОТ") RenderFleet(text);
            else if (tab == "СЕКТОРЫ") RenderSectors(text);
            else if (tab == "ПРИКАЗЫ") RenderOrders(text);
            else if (tab == "СОВЕТ") RenderCouncil(text);
            else RenderSummary(text);
            body.text = text.ToString();
            RefreshFleetTierLabel();
            RefreshEscortRouteLabel();
        }

        private IEnumerator FetchReleases(string candidateId = null)
        {
            if (pending != null) yield break;
            string token = ProfileService.I != null ? ProfileService.I.CurrentSessionToken : string.Empty;
            if (string.IsNullOrWhiteSpace(token)) yield break;
            bool launching = candidateId != null;
            string path = launching ? ReleasePath + "/" + UnityWebRequest.EscapeURL(candidateId) + "/run" : ReleasePath;
            pending = UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path));
            if (launching) pending.method = UnityWebRequest.kHttpVerbPOST;
            pending.SetRequestHeader("Authorization", "Bearer " + token);
            BackendEndpoints.ApplyClientVersionHeaders(pending);
            pending.timeout = 8;
            releaseMessage = launching ? "Отправляем запрос…" : "Читаем реестр…";
            Render();
            yield return pending.SendWebRequest();
            bool failed = BackendEndpoints.RequestFailed(pending);
            long code = pending.responseCode;
            string json = pending.downloadHandler.text;
            pending.Dispose();
            pending = null;

            if (failed)
            {
                releases = Array.Empty<SynodReleaseCandidate>();
                releaseMessage = code == 401 || code == 403 ? "Требуется допуск оператора релизов." :
                    "Реестр недоступен. Обновите список, чтобы сверить состояние запроса.";
            }
            else if (launching)
            {
                yield return FetchReleases();
                yield break;
            }
            else
            {
                string selectedId = releases.Length > 0 ? releases[releaseIndex].candidate_id : null;
                releases = JsonUtility.FromJson<SynodReleaseList>(json)?.candidates ?? Array.Empty<SynodReleaseCandidate>();
                releaseIndex = Mathf.Max(0, Array.FindIndex(releases, release => release.candidate_id == selectedId));
                releaseMessage = releases.Length == 0 ? "Проверенных кандидатов пока нет." : "";
            }
            Render();
        }

        private void SelectRelease(int direction)
        {
            if (pending != null || releases.Length == 0) return;
            releaseIndex = (releaseIndex + direction + releases.Length) % releases.Length;
            Render();
        }

        private bool CanLaunchRelease() => pending == null && releases.Length > 0 &&
            string.IsNullOrEmpty(releases[releaseIndex].status) && string.IsNullOrEmpty(releases[releaseIndex].revoked_at);

        private void RenderReleases()
        {
            subtitle.text = "ТЕХНИЧЕСКИЕ РЕЛИЗЫ";
            launchRelease.interactable = CanLaunchRelease();
            if (releases.Length == 0)
            {
                body.text = releaseMessage ?? "Читаем реестр…";
                return;
            }
            SynodReleaseCandidate release = releases[releaseIndex];
            string title = (release.title ?? "").Replace("<", "‹").Replace(">", "›");
            string state = release.status switch
            {
                "queued" => "В очереди",
                "running" => "Выполняется",
                "succeeded" => "Опубликован и проверен",
                "failed" => "Ошибка публикации",
                "revoked" => "Отозван",
                _ => string.IsNullOrEmpty(release.revoked_at) ? "Готов к запуску" : "Отозван"
            };
            body.text = $"<b>{title}</b>  ({releaseIndex + 1}/{releases.Length})\n{release.candidate_id}\n" +
                $"SHA-256  {release.artifact_sha256}\nПроверен  {release.verified_at}\n{state}\n" +
                $"{release.result_code}\n{release.finished_at}\n{releaseMessage}";
        }

        private void CycleEscort(int direction)
        {
            int count = status?.escortOptions?.Length ?? 0;
            if (count == 0) return;
            escortRouteIndex = (escortRouteIndex + direction + count) % count;
            RefreshEscortRouteLabel();
        }

        private void RefreshEscortRouteLabel()
        {
            if (escortRouteLabel == null) return;
            ShadowEscortOption[] options = status?.escortOptions;
            if (options == null || options.Length == 0) { escortRouteLabel.text = "Нет маршрутных задач"; return; }
            escortRouteIndex = Mathf.Clamp(escortRouteIndex, 0, options.Length - 1);
            ShadowEscortOption option = options[escortRouteIndex];
            escortRouteLabel.text = option.title + " · " + (option.available ? "готово" : EscortBlocker(option.blocker));
        }

        private static string EscortBlocker(string code) => code switch
        {
            "patrol_assigned_away_from_origin" => "Патруль выполняет задачу в другом секторе",
            "patrol_in_service_away_from_origin" => "Патруль проходит обслуживание в другом секторе",
            "patrol_not_at_route_origin" => "Патруль вне сектора отправления",
            "no_route_patrol_at_origin" => "В секторе отправления нет патруля",
            "crew_member_not_fit_for_duty" => "Не хватает годных к службе членов экипажа",
            "patrol_energy_reserve_insufficient" => "Бортовой энергии не хватает с учётом резерва",
            _ => code
        };

        private void SubmitEscort()
        {
            ShadowEscortOption[] options = status?.escortOptions;
            if (pending != null || options == null || options.Length == 0) return;
            escortRouteIndex = Mathf.Clamp(escortRouteIndex, 0, options.Length - 1);
            StartCoroutine(PostEscort(options[escortRouteIndex].taskId));
        }

        private IEnumerator PostFoodMandate()
        {
            if (pending != null || status == null ||
                (!string.IsNullOrEmpty(status.foodMandate?.orderId) && status.foodMandate.status != "fulfilled")) yield break;
            string token = ProfileService.I != null ? ProfileService.I.CurrentSessionToken : string.Empty;
            if (string.IsNullOrWhiteSpace(token)) yield break;

            pendingFoodCommandId ??= "synod-food-" + Guid.NewGuid().ToString("N");
            var request = new ShadowFoodMandateRequest { commandId = pendingFoodCommandId };
            pending = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                "/dynasty/world/eternal-shadows/synod/food-mandate"), UnityWebRequest.kHttpVerbPOST);
            pending.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(request)));
            pending.downloadHandler = new DownloadHandlerBuffer();
            pending.SetRequestHeader("Content-Type", "application/json");
            pending.SetRequestHeader("Authorization", "Bearer " + token);
            BackendEndpoints.ApplyClientVersionHeaders(pending);
            pending.timeout = 8;
            issueFoodMandate.interactable = false;
            yield return pending.SendWebRequest();
            bool failed = BackendEndpoints.RequestFailed(pending);
            long code = pending.responseCode;
            string json = pending.downloadHandler.text;
            pending.Dispose();
            pending = null;
            if (failed)
            {
                if (code >= 400 && code < 500) pendingFoodCommandId = null;
                Render();
                var error = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<EscortOrderError>(json);
                subtitle.text = "Поручение не подтверждено · " + (error?.error ?? "обновите сводку и повторите запрос");
                yield break;
            }
            pendingFoodCommandId = null;
            var response = JsonUtility.FromJson<ShadowFoodMandateResponse>(json);
            if (!string.IsNullOrEmpty(response?.order?.orderId)) status.foodMandate = response.order;
            Render();
            yield return Fetch();
        }

        private IEnumerator PostEscort(string taskId)
        {
            string token = ProfileService.I != null ? ProfileService.I.CurrentSessionToken : string.Empty;
            if (string.IsNullOrWhiteSpace(token)) { SetError("Нужна активная серверная сессия разработчика."); yield break; }
            if (pendingEscortOrder == null || pendingEscortOrder.taskId != taskId)
            {
                pendingEscortOrder = new EscortOrderRequest
                {
                    commandId = "synod-escort-" + Guid.NewGuid().ToString("N"),
                    taskId = taskId
                };
            }
            pending = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                EscortOrderPath), UnityWebRequest.kHttpVerbPOST);
            pending.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(pendingEscortOrder)));
            pending.downloadHandler = new DownloadHandlerBuffer();
            pending.SetRequestHeader("Content-Type", "application/json");
            pending.SetRequestHeader("Authorization", "Bearer " + token);
            BackendEndpoints.ApplyClientVersionHeaders(pending);
            pending.timeout = 8;
            subtitle.text = "Синклит сверяет корпус, экипаж, топливо и маршрут…";
            yield return pending.SendWebRequest();
            bool failed = BackendEndpoints.RequestFailed(pending);
            long responseCode = pending.responseCode;
            string response = pending.downloadHandler.text;
            pending.Dispose(); pending = null;
            if (failed)
            {
                if (responseCode >= 400 && responseCode < 500) pendingEscortOrder = null;
                EscortOrderError error = JsonUtility.FromJson<EscortOrderError>(response);
                SetError("Приказ не принят: " + EscortBlocker(error?.error ?? "server-error"));
                yield break;
            }
            pendingEscortOrder = null;
            subtitle.text = "Приказ зарегистрирован в журнале исполнения.";
            yield return Fetch();
        }

        private void CycleTier(int direction)
        {
            int count = status?.fleetTargets?.Length ?? 0;
            if (count == 0) return;
            fleetTierIndex = (fleetTierIndex + direction + count) % count;
            RefreshFleetTierLabel();
        }

        private void RefreshFleetTierLabel()
        {
            if (fleetTierLabel == null) return;
            ShadowFleetTarget[] targets = status?.fleetTargets;
            if (targets == null || targets.Length == 0) { fleetTierLabel.text = "Нет серверной цели"; return; }
            fleetTierIndex = Mathf.Clamp(fleetTierIndex, 0, targets.Length - 1);
            ShadowFleetTarget target = targets[fleetTierIndex];
            fleetTierLabel.text = target.tierId + " · " + target.title + " · " + target.activeCount + "/" + target.targetCount;
        }

        private void SubmitTarget(int delta)
        {
            ShadowFleetTarget[] targets = status?.fleetTargets;
            if (pending != null || targets == null || targets.Length == 0 || status.fleetOrders == null) return;
            fleetTierIndex = Mathf.Clamp(fleetTierIndex, 0, targets.Length - 1);
            StartCoroutine(PostTarget(targets[fleetTierIndex].blueprintId, delta));
        }

        private IEnumerator PostTarget(string blueprintId, int delta)
        {
            string token = ProfileService.I != null ? ProfileService.I.CurrentSessionToken : string.Empty;
            if (string.IsNullOrWhiteSpace(token)) { SetError("Нужна активная серверная сессия разработчика."); yield break; }
            FleetTargetRequest request = new FleetTargetRequest
            {
                commandId = "shadow-target-" + blueprintId.ToLowerInvariant() + "-" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                blueprintId = blueprintId, delta = delta, expectedRevision = status.fleetOrders.revision
            };
            byte[] payload = Encoding.UTF8.GetBytes(JsonUtility.ToJson(request));
            pending = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                StatusPath.Replace("/status", "/fleet-target")), UnityWebRequest.kHttpVerbPOST);
            pending.uploadHandler = new UploadHandlerRaw(payload);
            pending.downloadHandler = new DownloadHandlerBuffer();
            pending.SetRequestHeader("Content-Type", "application/json");
            pending.SetRequestHeader("Authorization", "Bearer " + token);
            BackendEndpoints.ApplyClientVersionHeaders(pending);
            pending.timeout = 8;
            subtitle.text = "Предложение передаётся пяти местам Совета…";
            yield return pending.SendWebRequest();
            bool failed = BackendEndpoints.RequestFailed(pending);
            string response = pending.downloadHandler.text;
            pending.Dispose(); pending = null;
            if (failed)
            {
                FleetTargetError error = JsonUtility.FromJson<FleetTargetError>(response);
                SetError("Совет отклонил регистрацию предложения: " + (error?.error ?? "server-error"));
                yield break;
            }
            subtitle.text = "Предложение зарегистрировано. Голосование занимает 6 игровых часов.";
            yield return Fetch();
        }

        private void RenderSummary(StringBuilder text)
        {
            text.Append("<b>СОЮЗ ВЕЧНЫХ ТЕНЕЙ</b>\nРежим резерва: ").Append(status.reserve?.mode ?? "—")
                .Append(" · автономность ").Append(status.reserve?.autonomyDays ?? 0).Append(" суток\nНаселение: ")
                .Append(status.reserve?.currentPopulation ?? 0);
            if (status.tungstenBudget != null)
            {
                var budget = status.tungstenBudget;
                text.Append("\nВольфрам на складе: ").Append(N(budget.storedW))
                    .Append(" · на погрузке для бартера: ").Append(N(budget.loadingPaymentW))
                    .Append("\nСтратегический резерв: ").Append(N(budget.strategicReserve))
                    .Append(" · доступно для новых проектов: ").Append(N(budget.freeW));
            }
            text.Append("\nЭнергия: ").Append(N(status.energy?.stored ?? 0)).Append(" / ").Append(N(status.energy?.capacity ?? 0))
                .Append(" · ").Append(status.energy?.status ?? "—").Append("\nДействующих кораблей: ")
                .Append(status.activeShips).Append(" · активных проектов: ").Append(status.activeProjects)
                .Append("\n\nСинклит ничего не создаёт на клиенте. Он показывает конечные запасы, реальные корпуса и решения Совета.");
        }

        private void RenderReserves(StringBuilder text)
        {
            text.Append("<b>НЕПРИКОСНОВЕННЫЙ РЕЗЕРВ ЗАВЕТА</b>\nРежим: ").Append(status.reserve?.mode ?? "—")
                .Append(" · норматив: ").Append(status.reserve?.autonomyDays ?? 0).Append(" суток\n\n");
            ShadowInventoryRow[] rows = status.reserve?.resources;
            if (rows == null || rows.Length == 0) { text.Append("Нет подтверждённых строк резерва.\n"); return; }
            foreach (ShadowInventoryRow row in rows)
                text.Append("• ").Append(row.itemId).Append(": ").Append(N(row.amount)).Append(" / ")
                    .Append(N(row.target)).Append(" · дефицит ").Append(N(row.deficit)).Append('\n');
        }

        private void RenderReports(StringBuilder text)
        {
            text.Append("<b>ДОНЕСЕНИЯ СИНКЛИТА</b>\nСрез мира: ").Append(SynodTime(status.updatedAt)).Append("\n\n");
            RenderWorldTick(text);
            ShadowSynodReport[] reports = status.reports;
            if (reports == null || reports.Length == 0)
            {
                text.Append("Сервер ещё не передал оперативных донесений. Локальные значения не подставляются.\n");
                return;
            }
            foreach (ShadowSynodReport report in reports)
            {
                text.Append("<b>").Append(report.title).Append(" · ").Append(report.status).Append("</b>\n")
                    .Append(report.summary).Append('\n');
                if (report.deficits != null && report.deficits.Length > 0)
                {
                    foreach (ShadowSynodDeficit deficit in report.deficits)
                        text.Append("• ").Append(deficit.code).Append(" · ").Append(deficit.reason)
                            .Append(deficit.amount > 0 ? $" · {deficit.amount}" : "")
                            .Append(string.IsNullOrEmpty(deficit.sourceId) ? "" : " · " + deficit.sourceId).Append('\n');
                }
                else if (!string.IsNullOrWhiteSpace(report.shortageReason))
                    text.Append("Причина дефицита: ").Append(report.shortageReason).Append('\n');
                text.Append("Время источников: ").Append(SynodTime(report.updatedAt)).Append('\n');
                if (report.tickSequence > 0)
                    text.Append("Изменение зафиксировано на тике ").Append(report.tickSequence)
                        .Append(" · ").Append(SynodTime(report.observedAt)).Append('\n');
                text.Append('\n');
            }
        }

        private void RenderWorldTick(StringBuilder text)
        {
            ShadowWorldTick tick = status.worldTick;
            text.Append("<b>МИРОВОЙ ТИК</b>\n");
            if (tick == null || tick.status == "unavailable")
            {
                text.Append("Планировщик пока не передал состояние.\n\n");
                return;
            }
            string stage = tick.status switch
            {
                "running" => "Тик выполняется",
                "lease_expired" => "Срок аренды истёк, завершение тика пока не подтверждено",
                "retry_pending" => "Ожидается повтор после сбоя",
                "committed" => "Последний тик завершён",
                _ => "Ожидается первый тик"
            };
            text.Append(stage).Append("\nЗавершённый тик ").Append(tick.tickSequence)
                .Append(" · ").Append(SynodTime(tick.lastCommittedUnix)).Append('\n');
            if (tick.lastDurationMs > 0)
                text.Append("Длительность последнего тика: ").Append((tick.lastDurationMs / 1000d).ToString("0.0"))
                    .Append(" с\n");
            if (tick.pendingTickSequence > 0)
                text.Append("Текущий тик ").Append(tick.pendingTickSequence)
                    .Append(" · начат ").Append(SynodTime(tick.lastStartedUnix)).Append('\n');
            text.Append("Сбоев подряд: ").Append(tick.consecutiveFailures).Append('\n');
            if (tick.consecutiveFailures > 0)
            {
                string reason = tick.reason switch
                {
                    "timeout" => "Превышено время ожидания",
                    "transaction_conflict" => "Конфликт транзакций",
                    "scheduler_claim_failed" => "Сбой назначения тика",
                    _ => "Ошибка выполнения мирового тика"
                };
                text.Append("Причина: ").Append(reason).Append('\n');
            }
            text.Append('\n');
        }

        private void RenderOrders(StringBuilder text)
        {
            text.Append("<b>ПОРУЧЕНИЯ И ЖУРНАЛ ИСПОЛНЕНИЯ</b>\n");
            ShadowFoodMandate food = status.foodMandate;
            bool hasMandate = !string.IsNullOrEmpty(food?.orderId);
            issueFoodMandate.interactable = pending == null && (!hasMandate || food.status == "fulfilled");
            if (hasMandate)
            {
                string stage = food.status switch
                {
                    "fulfilled" => "Выполнено",
                    "in_transit" => "Груз на борту",
                    _ => "Ожидает пополнения"
                };
                text.Append("\n<b>Стол Завета → гражданский склад</b> · ").Append(stage)
                    .Append("\n").Append(food.orderId)
                    .Append("\nЗапас ").Append(food.stock).Append(" / ").Append(food.target)
                    .Append(" · на борту ").Append(food.inbound).Append(" · не хватает ").Append(food.remaining);
                if (!string.IsNullOrEmpty(food.blocker)) text.Append("\nПричина: ").Append(food.blocker);
                if (!string.IsNullOrEmpty(food.lastReceipt?.receiptId))
                    text.Append("\nПоследняя приёмка: ").Append(food.lastReceipt.accepted)
                        .Append(" · ").Append(food.lastReceipt.receiptId);
                if (food.forecast?.expectedUnix > 0 && food.forecast.loadReceiptId != food.lastComparison?.loadReceiptId)
                    text.Append("\nПрогноз приёмки: ").Append(SynodTime(food.forecast.expectedUnix));
                if (food.lastComparison?.actualUnix > 0)
                    text.Append("\nПрогноз ").Append(SynodTime(food.lastComparison.expectedUnix))
                        .Append(" · факт ").Append(SynodTime(food.lastComparison.actualUnix))
                        .Append(" · отклонение ").Append(food.lastComparison.varianceSeconds).Append(" с");
                text.Append("\n\n");
            }
            RenderFoodDeliveries(text);
            ShadowEscortOption[] options = status.escortOptions;
            if (options == null || options.Length == 0)
                text.Append("Сервер не передал доступных задач охраны маршрута.\n");
            else foreach (ShadowEscortOption option in options)
                text.Append("• ").Append(option.title).Append("\n  ").Append(option.cargoSummary)
                    .Append("\n  Корпус: ").Append(option.shipId)
                    .Append(string.IsNullOrEmpty(option.shipLocationId) ? "" : " · сектор " + option.shipLocationId)
                    .Append(" · экипаж: ").Append(option.crewStatus)
                    .Append(" · топливо: ").Append(option.fuelStatus).Append(" · маршрут: ").Append(option.routeStatus)
                    .Append(option.available ? "\n  ГОТОВО К НАЗНАЧЕНИЮ" : "\n  ПРИЧИНА ОТКАЗА: " + EscortBlocker(option.blocker)).Append("\n\n");
            if (status.escortOrders != null && status.escortOrders.Length > 0)
            {
                text.Append("<b>ПРИКАЗЫ</b>\n");
                foreach (ShadowEscortOrder order in status.escortOrders)
                    text.Append("• ").Append(order.orderId).Append(" · ").Append(order.status)
                        .Append("\n  ").Append(order.detail)
                        .Append(order.progress == null ? "" : $"\n  Этап: {order.progress.phase} · переходов: {order.progress.hopCount}")
                        .Append(string.IsNullOrWhiteSpace(order.result?.receiptId) ? "" : "\n  Квитанция: " + order.result.receiptId)
                        .Append(string.IsNullOrWhiteSpace(order.resultCode) ? "" : "\n  Результат: " + order.resultCode)
                        .Append("\n  ").Append(SynodTime(order.updatedAt > 0 ? order.updatedAt : order.createdAt)).Append('\n');
            }
            if (status.journal != null && status.journal.Length > 0)
            {
                text.Append("\n<b>ЖУРНАЛ</b>\n");
                for (int i = status.journal.Length - 1; i >= 0; i--)
                {
                    ShadowSynodJournalEntry entry = status.journal[i];
                    text.Append(SynodTime(entry.atUnix)).Append(" · ").Append(entry.status)
                        .Append(" · ").Append(entry.detail).Append('\n');
                }
            }
        }

        private static string SynodTime(long unix) => unix > 0 && unix <= 253402300799L
            ? DateTimeOffset.FromUnixTimeSeconds(unix).ToString("yyyy-MM-dd HH:mm:ss 'UTC'")
            : "—";

        private void RenderFoodDeliveries(StringBuilder text)
        {
            text.Append("<b>АВАРИЙНЫЕ ПОСТАВКИ ЕДЫ</b>\n");
            if (status.foodDeliveries == null || status.foodDeliveries.Length == 0)
            {
                text.Append("Сервер не передал подтверждённых рейсов.\n\n");
                return;
            }
            foreach (ShadowFoodDelivery delivery in status.foodDeliveries)
            {
                string stage = delivery.status switch
                {
                    "received" => "Принято складом",
                    "unloading" => "Разгрузка",
                    _ => "На борту"
                };
                text.Append("• ").Append(delivery.amount).Append(" ед. · ").Append(stage)
                    .Append(" · ").Append(delivery.transportEntityId)
                    .Append("\n  ").Append(delivery.sourceEntityId).Append(" → ").Append(delivery.destinationEntityId)
                    .Append("\n  ").Append(delivery.deliveryId);
                if (delivery.expectedUnix > 0) text.Append(" · прогноз ").Append(SynodTime(delivery.expectedUnix));
                if (delivery.actualUnix > 0) text.Append(" · приёмка ").Append(SynodTime(delivery.actualUnix));
                text.Append('\n');
            }
            text.Append('\n');
        }

        private void RenderFleet(StringBuilder text)
        {
            text.Append("<b>ФЛОТ ПО СТУПЕНЯМ РАЗВИТИЯ</b>\n");
            if (status.fleetTargets != null) foreach (ShadowFleetTarget target in status.fleetTargets)
                text.Append("• ").Append(target.tierId).Append(" · ").Append(target.title).Append(": ")
                    .Append(target.activeCount).Append(" / цель ").Append(target.targetCount)
                    .Append(" · дефицит производства ").Append(target.productionGap)
                    .Append(" · ").Append(target.mode).Append('\n');
            if (status.fleetOrders?.queuedSlots != null && status.fleetOrders.queuedSlots.Length > 0)
            {
                text.Append("\n<b>ФИЗИЧЕСКИЕ ПРОЕКТЫ</b>\n");
                foreach (ShadowFleetSlot slot in status.fleetOrders.queuedSlots)
                    text.Append("• ").Append(slot.lineId).Append(" · ").Append(slot.status)
                        .Append(string.IsNullOrWhiteSpace(slot.projectId) ? "" : " · " + slot.projectId).Append('\n');
            }
            if (status.fleetOrders?.demobilizationRequests != null && status.fleetOrders.demobilizationRequests.Length > 0)
            {
                text.Append("\n<b>ВОЗВРАЩЕНИЕ В КОСТЯНОЙ РЕЗЕРВ</b>\n");
                foreach (ShadowDemobilizationRequest request in status.fleetOrders.demobilizationRequests)
                    text.Append("• ").Append(request.blueprintId).Append(" · ")
                        .Append(string.IsNullOrWhiteSpace(request.shipEntityId) ? "корпус выбирается" : request.shipEntityId)
                        .Append(" · ").Append(request.status)
                        .Append(" · цель ").Append(request.previousTarget).Append(" → ").Append(request.requestedTarget)
                        .Append(string.IsNullOrWhiteSpace(request.blocker) ? "" : " · блокировка: " + request.blocker).Append('\n');
            }
            text.Append("\nВыберите точный проект стрелкой и подайте ±1. Голосование длится 6 игровых часов; любое изменение флотской доктрины требует 4/5 голосов. Одобрение открывает пустой физический проект: BOM закупается за W и доставляется транспортом. Корпус, энергия, рабочие и экипаж не создаются автоматически.");
        }

        private void RenderSectors(StringBuilder text)
        {
            text.Append("<b>ПРИСУТСТВИЕ И СОСЕДНИЕ ПУТИ</b>\n");
            if (status.sectors == null) return;
            foreach (ShadowSector sector in status.sectors)
                text.Append("• сектор ").Append(sector.sectorId).Append(" · ").Append(sector.relation)
                    .Append(" · угроза ").Append(sector.threatLevel).Append(" · флот ").Append(sector.activeFleetCount)
                    .Append("\n  маршруты: ").Append(sector.neighbours == null ? "—" : string.Join(", ", sector.neighbours)).Append('\n');
        }

        private void RenderCouncil(StringBuilder text)
        {
            ShadowSynodAdvisor selectedAdvisor = GetAdvisorCard(selectedAdvisorId);
            if (selectedAdvisor != null)
            {
                text.Append("<b>").Append(selectedAdvisor.name).Append("</b>\n")
                    .Append(selectedAdvisor.title).Append("\n\n")
                    .Append(selectedAdvisor.biography).Append("\n\n<b>ПОРУЧЕНИЕ СИНКЛИТА</b>\n")
                    .Append(selectedAdvisor.authority)
                    .Append("\n\nЛичная капсула присутствует у зала Синклита. Полномочия не заменяют коллегиального голосования.");
                return;
            }
            text.Append("<b>СОВЕТ ЗАВЕТА</b>\nКворум: ").Append(status.council?.quorum ?? 0)
                .Append(" из ").Append(status.council?.votingSeatCount ?? 0).Append(" голосующих мест\n\n");
            if (status.council?.seats != null) foreach (ShadowCouncilSeat seat in status.council.seats)
                text.Append("• ").Append(seat.name).Append(" · ").Append(seat.seatId).Append('\n');
            if (status.advisors != null && status.advisors.Length > 0)
            {
                text.Append("\n<b>ОТВЕТСТВЕННЫЕ ПЕРЕД СИНКЛИТОМ</b>\n");
                foreach (ShadowSynodAdvisor advisor in status.advisors)
                    text.Append("• <b>").Append(advisor.name).Append("</b> · ").Append(advisor.title)
                        .Append("\n  ").Append(advisor.authority).Append("\n  ").Append(advisor.biography).Append('\n');
            }
            if (status.fleetOrders?.proposals != null && status.fleetOrders.proposals.Length > 0)
            {
                text.Append("\n<b>ПОСЛЕДНИЕ ПРЕДЛОЖЕНИЯ</b>\n");
                foreach (ShadowFleetProposal proposal in status.fleetOrders.proposals)
                    text.Append("• ").Append(proposal.tierId).Append(" · ").Append(proposal.blueprintId)
                        .Append(" → ").Append(proposal.requestedTarget)
                        .Append(" · ").Append(proposal.status).Append(" · голосов ")
                        .Append(proposal.yesVotes).Append('/').Append(proposal.requiredVotes).Append('\n');
            }
            text.Append("\nУ Синклита нет единоличного правителя. Стратегические приказы должны пройти кворум, после чего исполняются физической экономикой мира.");
        }

        private static ShadowSynodAdvisor GetAdvisorCard(string advisorId)
        {
            if (advisorId == "shadows-delegate-paths-01") return new ShadowSynodAdvisor
            {
                id = advisorId, name = "Нокс Тар", title = "Делегат Тайных Путей · Хранитель запасов",
                biography = "Голос Братств Тайных Путей, торговли, контрабанды и разведывательных маршрутов. Практичный переговорщик, который ведёт перед Синклитом отчёт о запасах, производстве, энергии и обмене.",
                authority = "Готовит торговые и производственные доклады, но решения о стратегическом распределении остаются за голосованием Совета."
            };
            if (advisorId == "shadows-delegate-crownless-01") return new ShadowSynodAdvisor
            {
                id = advisorId, name = "Сайра Безвенечная", title = "Делегат Безвенечных Домов · Страж маршрутов",
                biography = "Представляет Безвенечные Дома и их военный опыт без права на личный престол. Ведёт доклад о корпусах, охране маршрутов и подготовке экипажей.",
                authority = "Вносит военные предложения и координирует мобилизационные поручения в границах решений Синклита."
            };
            if (advisorId == "shadows-covenant-keeper-01") return new ShadowSynodAdvisor
            {
                id = advisorId, name = "Хранитель Саэр Нокт", title = "Глас Завета · Исполнитель решений",
                biography = "Представляет решения Совета, но не является монархом и не может заменить голосование. Следит за непрерывностью снабжения, гражданскими службами, кадрами и отношениями с другими фракциями.",
                authority = "Ведёт журнал исполнения, проверяет мандаты и внешние договорённости без отдельного голоса Совета."
            };
            return null;
        }

        private static string N(float value) => value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        private static void Set(RectTransform rect, float x0, float y0, float x1, float y1)
        { rect.anchorMin = new Vector2(x0, y0); rect.anchorMax = new Vector2(x1, y1); rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private void OnDestroy() { if (pending != null) { pending.Abort(); pending.Dispose(); } }
    }

    [Serializable] internal sealed class ShadowStrategicStatus
    {
        public bool success, authoritative, physicalEconomy, clientMayMint;
        public string authority;
        public int revision, activeShips, activeProjects;
        public ShadowReserve reserve;
        public ShadowTungstenBudget tungstenBudget;
        public ShadowInventoryRow[] inventoryRows;
        public ShadowFleetTarget[] fleetTargets;
        public ShadowSector[] sectors;
        public ShadowCouncil council;
        public ShadowEnergy energy;
        public ShadowFleetOrders fleetOrders;
        public long updatedAt;
        public ShadowWorldTick worldTick;
        public ShadowSynodReport[] reports;
        public ShadowSynodAdvisor[] advisors;
        public ShadowEscortOption[] escortOptions;
        public ShadowEscortOrder[] escortOrders;
        public ShadowFoodMandate foodMandate;
        public ShadowFoodDelivery[] foodDeliveries;
        public ShadowSynodJournalEntry[] journal;
    }
    [Serializable] internal sealed class ShadowTungstenBudget
    {
        public int storedW, loadingPaymentW, strategicReserve, freeW;
    }

    [Serializable] internal sealed class ShadowReserve { public string mode; public int autonomyDays, currentPopulation; public ShadowInventoryRow[] resources; }
    [Serializable] internal sealed class ShadowInventoryRow { public string itemId; public float amount, target, deficit; }
    [Serializable] internal sealed class ShadowFleetTarget { public string blueprintId, tierId, title, mode; public int targetCount, activeCount, productionGap; }
    [Serializable] internal sealed class ShadowSector { public string sectorId, relation; public int activeFleetCount; public float threatLevel; public string[] neighbours; }
    [Serializable] internal sealed class ShadowCouncil { public string governance; public int quorum, votingSeatCount; public ShadowCouncilSeat[] seats; }
    [Serializable] internal sealed class ShadowCouncilSeat { public string npcId, seatId, name; }
    [Serializable] internal sealed class ShadowEnergy { public string status; public float stored, capacity, fuelBuffer; public string[] shortageLoads; }
    [Serializable] internal sealed class ShadowFleetOrders { public int revision; public ShadowFleetProposal[] proposals; public ShadowFleetSlot[] queuedSlots; public ShadowDemobilizationRequest[] demobilizationRequests; }
    [Serializable] internal sealed class ShadowFleetProposal { public string blueprintId, tierId, status; public int requestedTarget, yesVotes, requiredVotes; }
    [Serializable] internal sealed class ShadowFleetSlot { public string slotId, lineId, blueprintId, tierId, status, projectId; public int generation; public bool physicalHullCreated; }
    [Serializable] internal sealed class ShadowDemobilizationRequest { public string requestId, blueprintId, tierId, status, shipEntityId, blocker; public int previousTarget, requestedTarget, routeIndex; public string[] route; public bool physicalHullRemoved, crewReleased; }
    [Serializable] internal sealed class FleetTargetRequest { public string commandId, blueprintId; public int delta, expectedRevision; }
    [Serializable] internal sealed class FleetTargetError { public string error; }
    [Serializable] internal sealed class ShadowSynodReport { public string domain, title, status, summary, shortageReason; public long updatedAt, observedAt, tickSequence; public ShadowSynodDeficit[] deficits; }
    [Serializable] internal sealed class ShadowSynodDeficit { public string code, reason, sourceId; public float amount; }
    [Serializable] internal sealed class ShadowSynodAdvisor { public string id, name, title, biography, authority, capsuleId; }
    [Serializable] internal sealed class ShadowEscortOption { public string taskId, routeId, title, cargoSummary, shipId, shipLocationId, crewStatus, fuelStatus, routeStatus, blocker; public bool available; }
    [Serializable] internal sealed class ShadowEscortOrder { public string orderId, routeId, status, detail, resultCode; public long createdAt, updatedAt; public ShadowSynodReceipt result; public ShadowEscortProgress progress; }
    [Serializable] internal sealed class ShadowEscortProgress { public string phase; public int hopCount; }
    [Serializable] internal sealed class ShadowSynodReceipt { public string receiptId; }
    [Serializable] internal sealed class SynodReleaseCandidate
    {
        public string candidate_id, title, artifact_sha256, verified_at, revoked_at, status, result_code, finished_at;
    }
    [Serializable] internal sealed class SynodReleaseList { public SynodReleaseCandidate[] candidates; }
    [Serializable] internal sealed class ShadowSynodStatus { public bool success, authoritative; public long updatedAt; public ShadowWorldTick worldTick; public ShadowSynodReport[] reports; public ShadowEscortOption[] escortOptions; public ShadowEscortOrder[] escortOrders; public ShadowFoodMandate foodMandate; public ShadowFoodDelivery[] foodDeliveries; public ShadowSynodJournalEntry[] journal; }
    [Serializable] internal sealed class ShadowFoodDelivery
    {
        public string deliveryId, status, transportEntityId, sourceEntityId, destinationEntityId;
        public int amount;
        public long expectedUnix, actualUnix;
    }
    [Serializable] internal sealed class ShadowWorldTick
    {
        public string status, reason;
        public long tickSequence, pendingTickSequence, lastCommittedUnix, lastStartedUnix, consecutiveFailures, lastDurationMs;
    }
    [Serializable] internal sealed class ShadowFoodMandateRequest { public string commandId; }
    [Serializable] internal sealed class ShadowFoodMandateResponse { public ShadowFoodMandate order; }
    [Serializable] internal sealed class ShadowFoodMandate
    {
        public string orderId, status, blocker;
        public int stock, target, inbound, remaining;
        public ShadowFoodReceipt lastReceipt;
        public ShadowFoodForecast forecast, lastComparison;
    }
    [Serializable] internal sealed class ShadowFoodForecast
    {
        public string loadReceiptId;
        public long expectedUnix, actualUnix, varianceSeconds;
    }
    [Serializable] internal sealed class ShadowFoodReceipt { public string receiptId; public int accepted; }
    [Serializable] internal sealed class ShadowSynodJournalEntry { public string orderId, status, detail; public long atUnix; }
    [Serializable] internal sealed class EscortOrderRequest { public string commandId, taskId; }
    [Serializable] internal sealed class EscortOrderError { public string error; }
    internal sealed class SynodAdvisorVisual { public string advisorId, title, summary; public RectTransform capsule; }
}
