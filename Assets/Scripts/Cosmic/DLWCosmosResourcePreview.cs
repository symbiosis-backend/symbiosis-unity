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
    // Read-only developer preview. No embedded resource catalogue or persistent cache.
    internal sealed class DLWCosmosResourcePreview : MonoBehaviour
    {
        [Serializable] private sealed class Request { public string token; }
        [Serializable] private sealed class Sector
        {
            public string sectorId, title, main, minor, trace, randomFinds, notes;
        }
        [Serializable] private sealed class Response
        {
            public bool ok;
            public string version;
            public Sector[] sectors, plannedSectors;
        }

        private Button openButton, retryButton;
        private GameObject modal;
        private TMP_Text heading, body;
        private ScrollRect scroll;
        private string sectorId, observedToken;
        private bool initialized;
        private UnityWebRequest pendingRequest;
        private static bool Allowed => ProfileService.I != null &&
            ProfileService.I.HasVerifiedOzkullarDeveloperSession;

        internal static DLWCosmosResourcePreview Create(RectTransform parent)
        {
            var root = Rect(parent, "DeveloperSectorResourcePreview", Vector2.zero, Vector2.one);
            var preview = root.gameObject.AddComponent<DLWCosmosResourcePreview>();
            preview.Build();
            return preview;
        }

        internal void ShowSector(string id)
        {
            Close();
            sectorId = id;
            RefreshAccess();
        }

        internal void HideSelection()
        {
            sectorId = null;
            Close();
            RefreshAccess();
        }

        private static bool HasRuntimeSector(string id)
        {
            return int.TryParse(id, out int number) &&
                (number == 16 || number == 36 || (number >= 101 && number <= 143));
        }

        private void Build()
        {
            openButton = Button(transform, "Ресурсы · DEV", new Vector2(.73f, .185f),
                new Vector2(.975f, .225f), Open);
            var shade = Rect(transform, "ResourcePreviewModal", Vector2.zero, Vector2.one);
            modal = shade.gameObject;
            shade.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .8f);
            var panel = Rect(shade, "ResourceCard", new Vector2(.12f, .18f), new Vector2(.88f, .87f));
            panel.gameObject.AddComponent<Image>().color = new Color(.018f, .045f, .068f, 1);
            heading = Text(panel, "Ресурсы сектора · DEV", 26, TextAlignmentOptions.MidlineLeft);
            Anchors(heading.rectTransform, new Vector2(.035f, .87f), new Vector2(.77f, .98f));
            Button(panel, "Закрыть", new Vector2(.8f, .89f), new Vector2(.97f, .97f), Close);
            var viewport = Rect(panel, "Viewport", new Vector2(.035f, .15f), new Vector2(.965f, .85f));
            viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .08f);
            viewport.gameObject.AddComponent<RectMask2D>();
            scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 35;
            body = Text(viewport, string.Empty, 23, TextAlignmentOptions.TopLeft);
            body.richText = false;
            body.raycastTarget = true;
            var content = body.rectTransform;
            content.anchorMin = Vector2.up;
            content.anchorMax = Vector2.one;
            content.pivot = Vector2.up;
            content.offsetMin = content.offsetMax = Vector2.zero;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;
            var caption = Text(panel, "План ресурсов · добыча и события ещё не включены", 18,
                TextAlignmentOptions.MidlineLeft);
            Anchors(caption.rectTransform, new Vector2(.035f, .025f), new Vector2(.76f, .125f));
            retryButton = Button(panel, "Обновить", new Vector2(.78f, .035f), new Vector2(.965f, .12f), Open);
            initialized = true;
            modal.SetActive(false);
            RefreshAccess();
        }

        private void OnEnable() { ProfileService.ProfileChanged += RefreshAccess; }
        private void OnDisable()
        {
            ProfileService.ProfileChanged -= RefreshAccess;
            if (initialized) Close();
        }

        private void Update()
        {
            // Also covers token clearing paths that do not raise ProfileChanged.
            if (!initialized || (!openButton.gameObject.activeSelf && !modal.activeSelf)) return;
            if (!Allowed || observedToken != ProfileService.GetCurrentSessionToken()) RefreshAccess();
        }

        private void RefreshAccess()
        {
            if (!initialized) return;
            string token = Allowed ? ProfileService.GetCurrentSessionToken() : null;
            if (string.IsNullOrEmpty(token) || token != observedToken) Close();
            observedToken = token;
            openButton.gameObject.SetActive(!string.IsNullOrEmpty(token) && HasRuntimeSector(sectorId));
        }

        private void Close()
        {
            var request = pendingRequest;
            if (request != null) request.Abort();
            StopAllCoroutines();
            pendingRequest = null;
            if (request != null) request.Dispose();
            if (body != null) body.text = string.Empty;
            if (modal != null) modal.SetActive(false);
        }

        private void Open()
        {
            RefreshAccess();
            if (!Allowed || !HasRuntimeSector(sectorId)) return;
            Close();
            transform.SetAsLastSibling();
            modal.SetActive(true);
            heading.text = "Сектор №" + sectorId + " · ресурсы · DEV";
            body.text = "Загрузка плана ресурсов…";
            retryButton.interactable = false;
            StartCoroutine(Load(sectorId, ProfileService.GetCurrentSessionToken()));
        }

        private IEnumerator Load(string requestedSector, string token)
        {
            using (var request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                "/dynasty/world/developer/cosmos-resources"), "POST"))
            {
                pendingRequest = request;
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(
                    JsonUtility.ToJson(new Request { token = token })));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                BackendEndpoints.ApplyClientVersionHeaders(request);
                ProfileService.ApplySessionAuthorization(request, token);
                request.timeout = 12;
                yield return request.SendWebRequest();
                pendingRequest = null;
                if (!Allowed || token != ProfileService.GetCurrentSessionToken() || sectorId != requestedSector)
                { RefreshAccess(); yield break; }
                retryButton.interactable = true;
                Response result = null;
                if (!BackendEndpoints.RequestFailed(request))
                {
                    try { result = JsonUtility.FromJson<Response>(request.downloadHandler.text); }
                    catch (ArgumentException) { }
                }
                if (result == null || !result.ok || result.sectors == null)
                {
                    body.text = request.responseCode == 401 || request.responseCode == 403
                        ? "Сервер не подтвердил доступ разработчика."
                        : "План ресурсов недоступен на этом сервере. После публикации нажмите «Обновить».";
                    yield break;
                }
                Sector selected = Array.Find(result.sectors, row => row != null && row.sectorId == requestedSector);
                if (selected == null) { body.text = "Для этого сектора план пока не назначен."; yield break; }
                var text = new StringBuilder();
                AppendSector(text, selected);
                if (requestedSector == "16" && result.plannedSectors != null)
                {
                    text.AppendLine().AppendLine("ПРОЕКТНЫЕ СОСЕДИ ИМПЕРИИ · игровые номера не назначены");
                    foreach (Sector planned in result.plannedSectors)
                        if (planned != null) { text.AppendLine(); AppendSector(text, planned); }
                }
                body.text = text.ToString();
                Canvas.ForceUpdateCanvases();
                scroll.verticalNormalizedPosition = 1;
            }
        }

        private static void AppendSector(StringBuilder text, Sector row)
        {
            text.AppendLine(row.title);
            AppendLine(text, "Основной состав", row.main);
            AppendLine(text, "Примеси / переработка", row.minor);
            AppendLine(text, "Исследовательские следы", row.trace);
            AppendLine(text, "Случайные находки", row.randomFinds);
            if (!string.IsNullOrWhiteSpace(row.notes)) text.AppendLine().AppendLine(row.notes);
        }

        private static void AppendLine(StringBuilder text, string label, string value)
        { if (!string.IsNullOrWhiteSpace(value)) text.Append(label).Append(": ").AppendLine(value); }

        private static RectTransform Rect(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var root = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false); Anchors(root, min, max); return root;
        }
        private static void Anchors(RectTransform root, Vector2 min, Vector2 max)
        { root.anchorMin = min; root.anchorMax = max; root.offsetMin = root.offsetMax = Vector2.zero; }
        private static TMP_Text Text(Transform parent, string value, float size, TextAlignmentOptions alignment)
        {
            var text = Rect(parent, "Text", Vector2.zero, Vector2.one).gameObject.AddComponent<TextMeshProUGUI>();
            MainLobbyButtonStyle.ApplyFont(text);
            text.text = value; text.fontSize = size; text.alignment = alignment;
            text.color = new Color(.83f, .92f, .96f); text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            return text;
        }
        private static Button Button(Transform parent, string label, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction action)
        {
            var root = Rect(parent, label, min, max);
            var image = root.gameObject.AddComponent<Image>(); image.color = new Color(.055f, .14f, .19f, 1);
            var button = root.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            button.onClick.AddListener(action);
            Text(root, label, 20, TextAlignmentOptions.Center);
            return button;
        }
    }
}
