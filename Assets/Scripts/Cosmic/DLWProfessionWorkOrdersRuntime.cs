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
    // A server-authoritative presentation for the nine industrial professions.  It deliberately
    // keeps no local queue, clock, cargo or profession-reward persistence.
    internal static class DLWProfessionWorkOrdersService
    {
        internal const string StatePath = "/dynasty/world/profession-work-orders/state";
        internal const string TrainingPath = "/dynasty/world/profession-work-orders/training";
        internal const string StartPath = "/dynasty/world/profession-work-orders/start";
        internal const string CompletePath = "/dynasty/world/profession-work-orders/complete";
        internal const string CancelPath = "/dynasty/world/profession-work-orders/cancel";

        [Serializable] internal sealed class ResourceAmount { public string resourceId; public int amount; }
        [Serializable] internal sealed class Definition
        {
            public string definitionId, skillId, title, stationId, locationId, qualityMode, unavailableReason;
            public float durationSeconds;
            public ResourceAmount[] inputs, outputs;
            public bool unlocked, available;
        }
        [Serializable] internal sealed class Order
        {
            public string orderId, definitionId, characterId, skillId, stationId, locationId, status, quality;
            public long startedAtUnix, completesAtUnix, completedAtUnix;
            public ResourceAmount[] inputs, outputs;
        }
        [Serializable] internal sealed class StateResponse
        {
            public bool success;
            public string activeCharacterId;
            public Definition[] availableOrders;
            public Order[] activeOrders;
            public long serverTime;
        }
        [Serializable] private sealed class StateRequest { public string token; }
        [Serializable] private sealed class StartRequest { public string token, definitionId, stationId, transactionId; }
        [Serializable] private sealed class OrderRequest { public string token, orderId, definitionId, stationId, transactionId; }
        [Serializable] internal sealed class MutationResponse
        {
            public bool success, replayed;
            public Order order;
            public string error;
            public DLWProfessionSkillProgress progress;
            public ProfessionReward professionReward;
            public DLWOnlineCapsuleCargoSnapshot capsuleCargo;
        }
        [Serializable] internal sealed class ProfessionReward { public DLWProfessionSkillProgress progress; }

        internal static IEnumerator State(Action<StateResponse> done) => Send(StatePath,
            JsonUtility.ToJson(new StateRequest { token = ProfileService.GetCurrentSessionToken() }), done);
        internal static IEnumerator Training(string definitionId, string stationId, Action<MutationResponse> done) => SendMutation(TrainingPath,
            JsonUtility.ToJson(new StartRequest { token = ProfileService.GetCurrentSessionToken(), definitionId = definitionId, stationId = stationId, transactionId = Guid.NewGuid().ToString("N") }), done);
        internal static IEnumerator Start(string definitionId, string stationId, Action<MutationResponse> done) => SendMutation(StartPath,
            JsonUtility.ToJson(new StartRequest { token = ProfileService.GetCurrentSessionToken(), definitionId = definitionId, stationId = stationId, transactionId = Guid.NewGuid().ToString("N") }), done);
        internal static IEnumerator Complete(string orderId, string definitionId, string stationId, Action<MutationResponse> done) => SendMutation(CompletePath,
            JsonUtility.ToJson(new OrderRequest { token = ProfileService.GetCurrentSessionToken(), orderId = orderId, definitionId = definitionId, stationId = stationId, transactionId = Guid.NewGuid().ToString("N") }), done);
        internal static IEnumerator Cancel(string orderId, string definitionId, string stationId, Action<MutationResponse> done) => SendMutation(CancelPath,
            JsonUtility.ToJson(new OrderRequest { token = ProfileService.GetCurrentSessionToken(), orderId = orderId, definitionId = definitionId, stationId = stationId, transactionId = Guid.NewGuid().ToString("N") }), done);

        private static IEnumerator Send(string path, string json, Action<StateResponse> done)
        {
            string session = ProfileService.GetCurrentSessionToken();
            if (!DLWOnlineWorldRuntime.CanUseServerWorld || string.IsNullOrEmpty(session)) { done?.Invoke(null); yield break; }
            using var request = Request(path, json, session);
            yield return request.SendWebRequest();
            if (session != ProfileService.GetCurrentSessionToken()) { done?.Invoke(null); yield break; }
            StateResponse response = Parse<StateResponse>(request);
            done?.Invoke(!BackendEndpoints.RequestFailed(request) && response != null && response.success ? response : null);
        }
        private static IEnumerator SendMutation(string path, string json, Action<MutationResponse> done)
        {
            string session = ProfileService.GetCurrentSessionToken();
            if (!DLWOnlineWorldRuntime.CanUseServerWorld || string.IsNullOrEmpty(session)) { done?.Invoke(null); yield break; }
            using var request = Request(path, json, session);
            yield return request.SendWebRequest();
            if (session != ProfileService.GetCurrentSessionToken()) { done?.Invoke(null); yield break; }
            MutationResponse response = Parse<MutationResponse>(request);
            if (response?.success == true) DLWCharacterCharacteristicsRuntime.RefreshInventoryIfOpen();
            done?.Invoke(response);
        }
        private static UnityWebRequest Request(string path, string json, string session)
        {
            var request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path), "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)); request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json"); request.timeout = 8;
            BackendEndpoints.ApplyClientVersionHeaders(request); ProfileService.ApplySessionAuthorization(request, session);
            return request;
        }
        private static T Parse<T>(UnityWebRequest request) where T : class
        { try { return JsonUtility.FromJson<T>(request.downloadHandler.text); } catch (ArgumentException) { return null; } }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWProfessionWorkOrdersRuntime : MonoBehaviour
    {
        private const float InteractionRange = 1300f;
        private RectTransform station, safeArea;
        private string[] skills;
        private GameObject window;
        private TMP_Text status, list, details;
        private Button primary, cancel, orderSelector;
        private DLWProfessionWorkOrdersService.StateResponse state;
        private DLWProfessionWorkOrdersService.Definition selected;
        private DLWProfessionWorkOrdersService.Order active;
        private readonly List<DLWProfessionWorkOrdersService.Definition> visibleDefinitions =
            new List<DLWProfessionWorkOrdersService.Definition>();
        private int selectedDefinitionIndex;
        private bool opened, loading, minimized;
        private long serverTimeAtRead;
        private float realtimeAtRead;

        internal static void Install(RectTransform worldRoot, RectTransform uiRoot)
        {
            if (worldRoot == null || uiRoot == null) return;
            Bind(worldRoot, uiRoot, "CentralImperialProcessor", "processing", "materials");
            Bind(worldRoot, uiRoot, "MnemosRareEarthWorks", "processing", "materials");
            Bind(worldRoot, uiRoot, "ImperialDroneManufacturingStation", "manufacturing");
            Bind(worldRoot, uiRoot, "ImperialUniversalModuleFoundry", "manufacturing", "electronics");
            Bind(worldRoot, uiRoot, "ImperialEnergyCellManufacturingPlant", "energy");
            Bind(worldRoot, uiRoot, "ImperialMechatronicsKitStation", "station-maintenance", "electronics");
            Bind(worldRoot, uiRoot, "VacuumQuartzGlassworks", "station-maintenance", "materials");
            Bind(worldRoot, uiRoot, "LanterCivilianRepairStation", "diagnostics", "mechanics");
            Bind(worldRoot, uiRoot, "LanterModuleWorkshop", "electronics", "mechanics");
            Bind(worldRoot, uiRoot, "ImperialIndustrialShipyard_Aurion", "shipbuilding");
            Bind(worldRoot, uiRoot, "ImperialMilitaryShipyard", "shipbuilding");
            // Element complexes are real processing facilities and can receive server definitions by stationId.
            foreach (var complex in worldRoot.GetComponentsInChildren<RectTransform>(true))
                if (complex.name.IndexOf("Complex", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    complex.name.IndexOf("Works", StringComparison.OrdinalIgnoreCase) >= 0)
                    Bind(worldRoot, uiRoot, complex.name, "processing", "materials");
        }
        private static void Bind(RectTransform worldRoot, RectTransform uiRoot, string stationName, params string[] skills)
        {
            var station = Find(worldRoot, stationName);
            if (station == null || station.GetComponent<DLWProfessionWorkOrdersRuntime>() != null) return;
            var runtime = station.gameObject.AddComponent<DLWProfessionWorkOrdersRuntime>();
            runtime.station = station; runtime.safeArea = uiRoot; runtime.skills = skills; runtime.Build();
        }
        private static RectTransform Find(Transform parent, string name)
        {
            foreach (var child in parent.GetComponentsInChildren<RectTransform>(true)) if (child.name == name) return child;
            return null;
        }
        private bool Near() {
            var capsule = station != null && station.parent != null ? station.parent.GetComponentInChildren<DLWPlayerCapsuleController>(true) : null;
            var player = capsule != null ? capsule.transform as RectTransform : null;
            return player != null && station != null && Vector2.Distance(player.anchoredPosition, station.anchoredPosition) <= InteractionRange;
        }
        private bool Available() => !opened && !minimized && Near() && DLWOnlineWorldRuntime.CanUseServerWorld;
        private void Build()
        {
            string title = "РАБОЧИЕ ЗАКАЗЫ";
            DLWObjectActionRuntime.CreateWorldAction(safeArea, () => station, title, Open, Available,
                "Серверные персональные заказы: входы, результат, качество и опыт подтверждает сервер.", "abilities",
                new DLWObjectActionRuntime.InformationCard { Title = "ПРОФЕССИИ", IconKey = "abilities", Description = "Переработка, материаловедение, производство, диагностика, механика, электроника, энергетика, обслуживание станции и кораблестроение." },
                new DLWObjectActionRuntime.InformationCard { Title = "ПОРЯДОК", IconKey = "info", Description = "Заказ резервируется и ведётся сервером. Сворачивание не отменяет работу. Получение результата подтверждается сервером." });
            var frame = DLWObjectWindowUi.Frame(safeArea, "ProfessionWorkOrdersWindow", title, Close, Minimize);
            window = frame.gameObject;
            status = DLWObjectWindowUi.Label(frame, "Status", "ЗАГРУЗКА…", 24, new Vector2(.035f,.79f), new Vector2(.965f,.87f));
            var left = new GameObject("Orders", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>(); left.SetParent(frame, false); DLWMarketUi.SetAnchors(left, new Vector2(.035f,.16f), new Vector2(.47f,.755f));
            left.GetComponent<Image>().color = new Color(.02f,.06f,.08f,.92f); list = DLWObjectWindowUi.ScrollText(left, "AvailableOrders", 23);
            orderSelector = left.gameObject.AddComponent<Button>(); orderSelector.targetGraphic = left.GetComponent<Image>();
            orderSelector.transition = Selectable.Transition.None; orderSelector.onClick.AddListener(CycleSelection);
            var right = new GameObject("OrderDetails", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>(); right.SetParent(frame, false); DLWMarketUi.SetAnchors(right, new Vector2(.49f,.16f), new Vector2(.965f,.755f));
            right.GetComponent<Image>().color = new Color(.02f,.06f,.08f,.92f); details = DLWObjectWindowUi.ScrollText(right, "SelectedOrder", 23);
            primary = DLWObjectWindowUi.Button(frame, "PrimaryOrderAction", "ОБНОВИТЬ", Primary, new Vector2(.035f,.045f), new Vector2(.47f,.13f));
            cancel = DLWObjectWindowUi.Button(frame, "CancelOrder", "ОТМЕНИТЬ", Cancel, new Vector2(.49f,.045f), new Vector2(.965f,.13f));
            DLWObjectActionRuntime.CreateRestoreAction(safeArea, () => station, title, Restore,
                () => opened && minimized && Near(), "Развернуть рабочие заказы.");
            window.SetActive(false);
        }
        private void Open() { if (!Near() || opened) return; opened = true; minimized = false; window.SetActive(true); window.transform.SetAsLastSibling(); Refresh(); }
        private void Close() { opened = false; minimized = false; window.SetActive(false); }
        private void Minimize() { if (!opened || loading) return; minimized = true; window.SetActive(false); }
        private void Restore() { if (!opened || !Near()) return; minimized = false; window.SetActive(true); window.transform.SetAsLastSibling(); Refresh(); }
        private void Refresh()
        {
            if (loading) return; loading = true; status.text = "СВЯЗЬ С ПРОИЗВОДСТВЕННЫМ РЕЕСТРОМ…";
            StartCoroutine(DLWProfessionWorkOrdersService.State(response => { loading = false; if (!opened) return; state = response; serverTimeAtRead = response != null ? response.serverTime : 0; realtimeAtRead = Time.realtimeSinceStartup; SelectFirst(); Render(); }));
        }
        private void SelectFirst()
        {
            active = null; selected = null; visibleDefinitions.Clear(); selectedDefinitionIndex = 0;
            if (state == null) return;
            if (state.activeOrders != null) foreach (var order in state.activeOrders) if (Matches(order.skillId) && SameStation(order.stationId)) { active = order; break; }
            if (state.availableOrders != null) foreach (var definition in state.availableOrders)
                if (Matches(definition.skillId) && SameStation(definition.stationId)) visibleDefinitions.Add(definition);
            if (visibleDefinitions.Count > 0) selected = visibleDefinitions[0];
        }
        private void CycleSelection()
        {
            if (loading || active != null || visibleDefinitions.Count < 2) return;
            selectedDefinitionIndex = (selectedDefinitionIndex + 1) % visibleDefinitions.Count;
            selected = visibleDefinitions[selectedDefinitionIndex]; Render();
        }
        private bool Matches(string skill) { if (skills == null) return false; foreach (string id in skills) if (id == skill) return true; return false; }
        private bool SameStation(string id) => string.IsNullOrEmpty(id) || id == station.name;
        private void Render()
        {
            if (state == null) { status.text = "СЕРВЕРНЫЕ ЗАКАЗЫ НЕДОСТУПНЫ"; list.text = "Проверьте соединение и активного персонажа."; details.text = "Клиент не создаёт локальные заказы или награды."; primary.GetComponentInChildren<TMP_Text>().text = "ОБНОВИТЬ"; primary.interactable = true; cancel.interactable = false; orderSelector.interactable = false; return; }
            long now = serverTimeAtRead + (long)Mathf.Max(0, Time.realtimeSinceStartup - realtimeAtRead);
            if (active != null) {
                bool ready = active.status == "ready" || (active.status == "running" && now >= active.completesAtUnix);
                status.text = ready ? "ЗАКАЗ ГОТОВ К ВЫДАЧЕ" : "АКТИВНЫЙ ЗАКАЗ · " + Remaining(active.completesAtUnix - now);
                list.text = "АКТИВНЫЙ\n" + active.definitionId + "\n" + active.skillId + "\n\nСТАТУС: " + active.status.ToUpperInvariant();
                details.text = "ВХОДЫ\n" + Amounts(active.inputs) + "\n\nРЕЗУЛЬТАТ\n" + Amounts(active.outputs) + "\n\nКАЧЕСТВО\n" + (string.IsNullOrEmpty(active.quality) ? "определяется сервером при завершении" : active.quality);
                primary.GetComponentInChildren<TMP_Text>().text = ready ? "ПОЛУЧИТЬ РЕЗУЛЬТАТ" : "ОБНОВИТЬ"; primary.interactable = true; cancel.interactable = active.status == "running"; orderSelector.interactable = false; return;
            }
            status.text = selected != null ? (selected.unlocked && selected.available ? "ДОСТУПЕН ПЕРСОНАЛЬНЫЙ ЗАКАЗ" : "ТРЕБУЕТСЯ ДОПУСК") : "НЕТ ЗАКАЗОВ ДЛЯ ЭТОЙ СТАНЦИИ";
            list.text = selected == null ? "Сервер не выдал подходящих заказов." : DefinitionList();
            details.text = selected == null ? "Список обновится после изменения доступа или склада." : "ВХОДЫ\n" + Amounts(selected.inputs) + "\n\nРЕЗУЛЬТАТ\n" + Amounts(selected.outputs) + "\n\nКАЧЕСТВО\n" + (string.IsNullOrEmpty(selected.qualityMode) ? "серверное" : selected.qualityMode) + (string.IsNullOrEmpty(selected.unavailableReason) ? "" : "\n\n" + selected.unavailableReason);
            primary.GetComponentInChildren<TMP_Text>().text = selected != null && !selected.unlocked ? "ПОЛУЧИТЬ ДОПУСК" :
                selected != null && selected.available ? "НАЧАТЬ ЗАКАЗ" : "ОБНОВИТЬ";
            primary.interactable = true; cancel.interactable = false; orderSelector.interactable = visibleDefinitions.Count > 1;
        }
        private string DefinitionList()
        {
            var text = new StringBuilder();
            if (visibleDefinitions.Count > 1) text.Append("НАЖМИТЕ НА СПИСОК, ЧТОБЫ ВЫБРАТЬ\n\n");
            for (int index = 0; index < visibleDefinitions.Count; index++)
            {
                var definition = visibleDefinitions[index];
                text.Append(index == selectedDefinitionIndex ? "▶ " : "  ").Append(definition.title)
                    .Append("\n  НАВЫК: ").Append(definition.skillId)
                    .Append(" · ").Append(Mathf.CeilToInt(definition.durationSeconds)).Append(" сек.\n\n");
            }
            return text.ToString();
        }
        private void Primary()
        {
            if (loading) return;
            if (active != null && (active.status == "ready" || (active.status == "running" && ServerNow() >= active.completesAtUnix)))
                Mutate(() => DLWProfessionWorkOrdersService.Complete(active.orderId, active.definitionId, active.stationId, _ => { }));
            else if (selected != null && !selected.unlocked && Near())
                Mutate(() => DLWProfessionWorkOrdersService.Training(selected.definitionId, selected.stationId, _ => { }));
            else if (selected != null && selected.available)
                Mutate(() => DLWProfessionWorkOrdersService.Start(selected.definitionId, selected.stationId, _ => { }));
            else Refresh();
        }
        private void Cancel() { if (active != null && active.status == "running" && !loading)
            Mutate(() => DLWProfessionWorkOrdersService.Cancel(active.orderId, active.definitionId, active.stationId, _ => { })); }
        private void Mutate(Func<IEnumerator> request) { loading = true; StartCoroutine(WaitMutation(request())); }
        private IEnumerator WaitMutation(IEnumerator request) { yield return request; loading = false; if (opened) Refresh(); }
        private long ServerNow() => serverTimeAtRead + (long)Mathf.Max(0, Time.realtimeSinceStartup - realtimeAtRead);
        private static string Remaining(long seconds) { seconds = Math.Max(0, seconds); return (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00"); }
        private static string Amounts(DLWProfessionWorkOrdersService.ResourceAmount[] values) { if (values == null || values.Length == 0) return "нет"; var text = new StringBuilder(); foreach (var value in values) if (value != null) text.Append(value.resourceId).Append(" × ").Append(value.amount).Append('\n'); return text.ToString(); }
        private void Update() { if (opened && !minimized && active != null && !loading) Render(); }
    }
}
