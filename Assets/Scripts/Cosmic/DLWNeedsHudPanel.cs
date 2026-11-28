using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// Compact, server-confirmed passive-needs readout. The full Needs page remains the
    /// owner of social and self-care actions; this HUD surface is presentation only.
    /// </summary>
    [DisallowMultipleComponent]
    internal sealed class DLWNeedsHudPanel : MonoBehaviour, IPointerDownHandler,
        IPointerUpHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private const float ReferenceHudHeight = 390f;
        private const float HoldSeconds = .45f;
        private const float PollSeconds = 15f;
        private static readonly Vector2 BaseSize = new Vector2(244f, 166f);
        private static readonly string[] NeedIds = { "food", "rest", "recreation", "hygiene" };
        private static readonly Dictionary<RectTransform, DLWNeedsHudPanel> Instances =
            new Dictionary<RectTransform, DLWNeedsHudPanel>();

        private static readonly Color Graphite = new Color(.055f, .064f, .063f, .985f);
        private static readonly Color Copper = new Color(.71f, .52f, .31f, 1f);
        private static readonly Color Track = new Color(.105f, .115f, .112f, 1f);
        private static readonly Color Unknown = new Color(.53f, .56f, .55f, 1f);

        private sealed class NeedRow
        {
            internal string Id;
            internal TMP_Text Name;
            internal TMP_Text Value;
            internal RectTransform Fill;
            internal Image FillImage;
        }

        private readonly NeedRow[] rows = new NeedRow[NeedIds.Length];
        private RectTransform rect;
        private RectTransform hud;
        private CanvasGroup visibility;
        private TMP_Text title;
        private TMP_Text closeLabel;
        private Coroutine fetch;
        private string character = string.Empty;
        private string session = string.Empty;
        private string language = string.Empty;
        private int requestGeneration;
        private float nextPoll;
        private bool requestedOpen;
        private bool displayVisible;
        private bool customPosition;
        private Vector2 normalizedPosition = new Vector2(.5f, .5f);

        private int pointerId = int.MinValue;
        private Camera pointerCamera;
        private Vector2 pointerPosition;
        private Vector2 dragOffset;
        private float pressedAt;
        private bool dragging;
        private Vector2 preferredSize = BaseSize;
        private bool resizing;
        private Vector2 resizeTopLeft, resizePointerOffset;
        private float resizeScale;

        /// <summary>Places and opens the monitor at a valid release point inside the HUD workspace.</summary>
        internal static bool TryPlace(RectTransform hud, PointerEventData eventData)
        {
            if (hud == null || eventData == null ||
                !DLWCharacterQuickSlotsRuntime.TryGetFlightReadoutBounds(hud, out Rect workspace) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(hud, eventData.position,
                    HudCamera(hud), out Vector2 point) || !workspace.Contains(point)) return false;

            DLWNeedsHudPanel panel = GetOrCreate(hud);
            if (panel == null || !panel.TryGetPlacementArea(out Rect placement)) return false;
            panel.BindContext();
            panel.requestedOpen = true;
            panel.customPosition = true;
            panel.SetPosition(panel.Clamp(point, placement), placement, true);
            panel.transform.SetAsLastSibling();
            panel.RefreshVisibility();
            return true;
        }

        /// <summary>Opens the existing monitor, or creates it at its saved/default central position.</summary>
        internal static void Show(RectTransform hud)
        {
            DLWNeedsHudPanel panel = GetOrCreate(hud);
            if (panel == null) return;
            panel.BindContext();
            panel.requestedOpen = true;
            panel.ApplyStoredPosition();
            panel.transform.SetAsLastSibling();
            panel.RefreshVisibility();
        }

        private static DLWNeedsHudPanel GetOrCreate(RectTransform hud)
        {
            if (hud == null) return null;
            RectTransform key = hud;
            if (Instances.TryGetValue(key, out DLWNeedsHudPanel existing) && existing != null && existing.hud == hud)
                return existing;

            existing = hud.GetComponentInChildren<DLWNeedsHudPanel>(true);
            if (existing != null)
            {
                Instances[key] = existing;
                return existing;
            }

            Image surface = new GameObject("NeedsHudMonitor", typeof(RectTransform), typeof(Image),
                typeof(CanvasGroup)).GetComponent<Image>();
            surface.transform.SetParent(hud, false);
            RectTransform panelRect = surface.rectTransform;
            panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(.5f, .5f);
            panelRect.sizeDelta = BaseSize;
            surface.color = Graphite;
            surface.raycastTarget = true;
            DLWPhoneHudStyle.Round(surface, 12f, Copper);
            existing = surface.gameObject.AddComponent<DLWNeedsHudPanel>();
            existing.Initialize(hud, panelRect, surface.GetComponent<CanvasGroup>());
            Instances[key] = existing;
            return existing;
        }

        private static Camera HudCamera(RectTransform owner)
        {
            Canvas canvas = owner != null ? owner.GetComponentInParent<Canvas>() : null;
            if (canvas == null) return null;
            Canvas root = canvas.rootCanvas;
            return root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
        }

        private void Initialize(RectTransform owner, RectTransform panelRect, CanvasGroup group)
        {
            hud = owner;
            rect = panelRect;
            visibility = group;
            visibility.alpha = 0f;
            visibility.interactable = false;
            visibility.blocksRaycasts = false;
            Build();
            BindContext();
        }

        private void Build()
        {
            title = Label(rect, "Title", string.Empty, 18f, new Vector2(.045f, .835f), new Vector2(.61f, .975f),
                TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            title.color = new Color(.91f, .86f, .77f, 1f);

            Image closeSurface = new GameObject("Close", typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<Image>();
            closeSurface.transform.SetParent(rect, false);
            SetAnchors(closeSurface.rectTransform, new Vector2(.65f, .845f), new Vector2(.96f, .965f));
            closeSurface.color = new Color(.12f, .105f, .085f, 1f);
            DLWPhoneHudStyle.Round(closeSurface, 7f, Copper);
            Button close = closeSurface.GetComponent<Button>();
            close.targetGraphic = closeSurface;
            close.onClick.AddListener(Close);
            DLWStationClickSound.Bind(close);
            closeLabel = Label(closeSurface.rectTransform, "Label", string.Empty, 14f, new Vector2(.04f, .04f),
                new Vector2(.96f, .96f), TextAlignmentOptions.Center, FontStyles.Bold);
            closeLabel.enableAutoSizing = true;
            closeLabel.fontSizeMin = 9f;
            closeLabel.fontSizeMax = 14f;
            closeLabel.textWrappingMode = TextWrappingModes.NoWrap;

            const float top = .805f;
            const float rowHeight = .185f;
            for (int i = 0; i < NeedIds.Length; i++)
            {
                float rowTop = top - i * rowHeight;
                RectTransform row = new GameObject("Need_" + NeedIds[i], typeof(RectTransform)).GetComponent<RectTransform>();
                row.SetParent(rect, false);
                SetAnchors(row, new Vector2(.045f, rowTop - .16f), new Vector2(.955f, rowTop));

                NeedRow view = new NeedRow { Id = NeedIds[i] };
                view.Name = Label(row, "Name", string.Empty, 14f, new Vector2(0f, .48f), new Vector2(.73f, 1f),
                    TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
                view.Name.color = new Color(.88f, .84f, .76f, 1f);
                view.Name.enableAutoSizing = true;
                view.Name.fontSizeMin = 10f;
                view.Name.fontSizeMax = 14f;
                view.Name.textWrappingMode = TextWrappingModes.NoWrap;
                view.Value = Label(row, "Value", "—", 14f, new Vector2(.73f, .48f), Vector2.one,
                    TextAlignmentOptions.MidlineRight, FontStyles.Bold);
                view.Value.color = Unknown;

                Image track = new GameObject("Track", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                track.transform.SetParent(row, false);
                SetAnchors(track.rectTransform, new Vector2(0f, .08f), new Vector2(1f, .35f));
                track.color = Track;
                track.raycastTarget = false;
                DLWPhoneHudStyle.Round(track, 4f, new Color(.25f, .22f, .18f, .7f));
                view.FillImage = new GameObject("Fill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                view.FillImage.transform.SetParent(track.transform, false);
                view.FillImage.color = Unknown;
                view.FillImage.raycastTarget = false;
                view.Fill = view.FillImage.rectTransform;
                SetAnchors(view.Fill, Vector2.zero, new Vector2(0f, 1f));
                rows[i] = view;
            }
            Image resize = new GameObject("ResizeCorner", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            resize.transform.SetParent(rect, false);
            resize.rectTransform.anchorMin = resize.rectTransform.anchorMax = new Vector2(1f, 0f);
            resize.rectTransform.pivot = new Vector2(1f, 0f);
            resize.rectTransform.sizeDelta = new Vector2(30f, 28f);
            resize.color = new Color(.24f,.19f,.13f,1f);
            TMP_Text mark = Label(resize.transform, "Grip", "↘", 22f, Vector2.zero, Vector2.one,
                TextAlignmentOptions.Center, FontStyles.Bold);
            mark.color = Copper;
            resize.gameObject.AddComponent<DLWNeedsHudResizeHandle>().Owner = this;
            RefreshLocalization();
            SetUnknown();
        }

        private static TMP_Text Label(Transform parent, string name, string value, float fontSize,
            Vector2 min, Vector2 max, TextAlignmentOptions alignment, FontStyles style)
        {
            TextMeshProUGUI text = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            SetAnchors(text.rectTransform, min, max);
            text.text = value;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.fontStyle = style;
            text.raycastTarget = false;
            text.overflowMode = TextOverflowModes.Ellipsis;
            DLWCharacterSelectionMenuSkin.ApplyFont(text);
            return text;
        }

        private static void SetAnchors(RectTransform target, Vector2 min, Vector2 max)
        {
            target.anchorMin = min;
            target.anchorMax = max;
            target.offsetMin = target.offsetMax = Vector2.zero;
        }

        private static string CurrentLanguage() => AppSettings.I == null ? "ru" : AppSettings.I.Language.ToString();

        private void RefreshLocalization()
        {
            language = CurrentLanguage();
            if (title != null) title.text = GameLocalization.Text("dlw.roster.needs");
            if (closeLabel != null) closeLabel.text = GameLocalization.Text("dlw.roster.close");
            for (int i = 0; i < rows.Length; i++)
                if (rows[i]?.Name != null) rows[i].Name.text = GameLocalization.Text("dlw.needs." + rows[i].Id);
        }

        private void Update()
        {
            if (hud == null) { Destroy(gameObject); return; }
            BindContext();
            if (language != CurrentLanguage()) RefreshLocalization();
            RefreshVisibility();
            if (!displayVisible) return;

            if (!TryGetPlacementArea(out Rect placement))
            {
                SetDisplayVisible(false);
                return;
            }

            if (resizing) return;
            if (pointerId != int.MinValue && !dragging && Time.unscaledTime - pressedAt >= HoldSeconds)
                BeginHeldDrag(placement);
            if (dragging) MoveToPointer(placement);
            else ApplyNormalizedPosition(placement);

            if (fetch == null && !string.IsNullOrEmpty(character) && !string.IsNullOrEmpty(session) &&
                Time.unscaledTime >= nextPoll) BeginFetch();
        }

        private void BindContext()
        {
            string activeCharacter = DLWOnlineCharacterRosterService.ActiveCharacterId ?? string.Empty;
            string activeSession = ProfileService.GetCurrentSessionToken() ?? string.Empty;
            if (character == activeCharacter && session == activeSession) return;

            FinishPointer();
            CancelFetch();
            requestGeneration++;
            character = activeCharacter;
            session = activeSession;
            nextPoll = 0f;
            LoadPosition();
            SetUnknown();
        }

        private bool IsDisplayAllowed() => requestedOpen && !DLWGameplayModalGuard.HasVisibleModal &&
            !DLWCharacterQuickSlotsRuntime.IsMenuOverlayOpen && !DLWStationEntryRuntime.HasActiveStationPresentation;

        private void RefreshVisibility()
        {
            bool show = IsDisplayAllowed();
            if (show == displayVisible) return;
            SetDisplayVisible(show);
            if (show)
            {
                ApplyStoredPosition();
                if (nextPoll < Time.unscaledTime) nextPoll = Time.unscaledTime;
            }
            else
            {
                FinishPointer();
                CancelFetch();
            }
        }

        private void SetDisplayVisible(bool visible)
        {
            displayVisible = visible;
            if (visibility == null) return;
            visibility.alpha = visible ? 1f : 0f;
            visibility.interactable = visible;
            visibility.blocksRaycasts = visible;
        }

        private void BeginFetch()
        {
            int generation = ++requestGeneration;
            string requestedCharacter = character;
            string requestedSession = session;
            nextPoll = Time.unscaledTime + PollSeconds;
            fetch = StartCoroutine(FetchNeeds(requestedCharacter, requestedSession, generation));
        }

        private IEnumerator FetchNeeds(string requestedCharacter, string requestedSession, int generation)
        {
            DLWCharacterNeedsResponse response = null;
            yield return DLWCharacterNeedsService.Fetch(requestedCharacter, value => response = value);
            fetch = null;
            if (this == null || generation != requestGeneration || requestedCharacter != character ||
                requestedSession != session || requestedCharacter != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                requestedSession != ProfileService.GetCurrentSessionToken() || !IsDisplayAllowed()) yield break;

            if (response == null || !response.success || !TryApply(response)) SetUnknown();
        }

        private bool TryApply(DLWCharacterNeedsResponse response)
        {
            if (response.needs == null) return false;
            var confirmed = new DLWCharacterNeedRecord[NeedIds.Length];
            for (int i = 0; i < NeedIds.Length; i++)
            {
                for (int n = 0; n < response.needs.Length; n++)
                {
                    DLWCharacterNeedRecord candidate = response.needs[n];
                    if (candidate != null && candidate.needId == NeedIds[i]) { confirmed[i] = candidate; break; }
                }
                if (confirmed[i] == null || confirmed[i].maximum <= 0) return false;
            }

            for (int i = 0; i < rows.Length; i++)
            {
                DLWCharacterNeedRecord need = confirmed[i];
                float ratio = Mathf.Clamp01(need.value / (float)need.maximum);
                Color accent = need.value >= 60 ? new Color(.35f, .78f, .52f, 1f) :
                    need.value >= 30 ? new Color(.91f, .62f, .28f, 1f) : new Color(.91f, .31f, .25f, 1f);
                rows[i].Value.text = need.value + "/" + need.maximum;
                rows[i].Value.color = accent;
                rows[i].FillImage.color = accent;
                SetAnchors(rows[i].Fill, Vector2.zero, new Vector2(ratio, 1f));
            }
            return true;
        }

        private void SetUnknown()
        {
            for (int i = 0; i < rows.Length; i++)
            {
                if (rows[i] == null) continue;
                rows[i].Value.text = "—";
                rows[i].Value.color = Unknown;
                rows[i].FillImage.color = Unknown;
                SetAnchors(rows[i].Fill, Vector2.zero, new Vector2(0f, 1f));
            }
        }

        private void CancelFetch()
        {
            if (fetch == null) return;
            StopCoroutine(fetch);
            fetch = null;
            requestGeneration++;
        }

        private bool TryGetPlacementArea(out Rect placement)
        {
            placement = default;
            if (hud == null || rect == null || !DLWCharacterQuickSlotsRuntime.TryGetFlightReadoutBounds(hud, out Rect workspace))
                return false;
            float logicalScale = Mathf.Max(.01f, hud.rect.height / ReferenceHudHeight);
            float fitScale = Mathf.Min(workspace.width / preferredSize.x, workspace.height / preferredSize.y);
            float scale = Mathf.Min(logicalScale, fitScale);
            if (scale <= 0f || float.IsNaN(scale) || float.IsInfinity(scale)) return false;
            rect.sizeDelta = preferredSize;
            rect.localScale = Vector3.one * scale;
            float halfWidth = preferredSize.x * scale * .5f;
            float halfHeight = preferredSize.y * scale * .5f;
            placement = Rect.MinMaxRect(workspace.xMin + halfWidth, workspace.yMin + halfHeight,
                workspace.xMax - halfWidth, workspace.yMax - halfHeight);
            return placement.xMax >= placement.xMin && placement.yMax >= placement.yMin;
        }

        private void ApplyStoredPosition()
        {
            if (!TryGetPlacementArea(out Rect placement)) return;
            ApplyNormalizedPosition(placement);
        }

        private void ApplyNormalizedPosition(Rect placement)
        {
            Vector2 point = new Vector2(Mathf.Lerp(placement.xMin, placement.xMax, normalizedPosition.x),
                Mathf.Lerp(placement.yMin, placement.yMax, normalizedPosition.y));
            rect.localPosition = new Vector3(point.x, point.y, 0f);
        }

        private Vector2 Clamp(Vector2 value, Rect placement) => new Vector2(
            Mathf.Clamp(value.x, placement.xMin, placement.xMax),
            Mathf.Clamp(value.y, placement.yMin, placement.yMax));

        private void SetPosition(Vector2 point, Rect placement, bool save)
        {
            point = Clamp(point, placement);
            rect.localPosition = new Vector3(point.x, point.y, 0f);
            normalizedPosition = new Vector2(
                Mathf.InverseLerp(placement.xMin, placement.xMax, point.x),
                Mathf.InverseLerp(placement.yMin, placement.yMax, point.y));
            if (save) SavePosition();
        }

        private string PositionKey => "DynastyLegacy.NeedsHud.Position." + character;

        private void LoadPosition()
        {
            string key = PositionKey;
            float width = PlayerPrefs.GetFloat(key + ".width", BaseSize.x);
            float height = PlayerPrefs.GetFloat(key + ".height", BaseSize.y);
            preferredSize = new Vector2(float.IsNaN(width) || float.IsInfinity(width) ? BaseSize.x : Mathf.Clamp(width,200f,1200f),
                float.IsNaN(height) || float.IsInfinity(height) ? BaseSize.y : Mathf.Clamp(height,150f,900f));
            customPosition = !string.IsNullOrEmpty(character) && PlayerPrefs.HasKey(key + ".x") && PlayerPrefs.HasKey(key + ".y");
            normalizedPosition = customPosition
                ? new Vector2(PlayerPrefs.GetFloat(key + ".x", .5f), PlayerPrefs.GetFloat(key + ".y", .5f))
                : new Vector2(.5f, .5f);
            if (float.IsNaN(normalizedPosition.x) || float.IsInfinity(normalizedPosition.x) ||
                float.IsNaN(normalizedPosition.y) || float.IsInfinity(normalizedPosition.y))
            {
                customPosition = false;
                normalizedPosition = new Vector2(.5f, .5f);
            }
            normalizedPosition = new Vector2(Mathf.Clamp01(normalizedPosition.x), Mathf.Clamp01(normalizedPosition.y));
        }

        private void SavePosition()
        {
            if (!customPosition || string.IsNullOrEmpty(character)) return;
            string key = PositionKey;
            PlayerPrefs.SetFloat(key + ".x", normalizedPosition.x);
            PlayerPrefs.SetFloat(key + ".y", normalizedPosition.y);
            PlayerPrefs.SetFloat(key + ".width", preferredSize.x);
            PlayerPrefs.SetFloat(key + ".height", preferredSize.y);
            PlayerPrefs.Save();
        }

        private void Close()
        {
            requestedOpen = false;
            FinishPointer();
            CancelFetch();
            SetDisplayVisible(false);
            Destroy(gameObject);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!displayVisible || pointerId != int.MinValue || eventData.button != PointerEventData.InputButton.Left) return;
            pointerId = eventData.pointerId;
            pointerCamera = HudCamera(hud);
            pointerPosition = eventData.position;
            pressedAt = Time.unscaledTime;
        }

        public void OnBeginDrag(PointerEventData eventData) { }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId == pointerId) pointerPosition = eventData.position;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == pointerId) FinishPointer();
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (eventData.pointerId == pointerId) FinishPointer();
        }

        private void BeginHeldDrag(Rect placement)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(hud, pointerPosition,
                pointerCamera, out Vector2 point))
                return;
            dragging = true;
            dragOffset = (Vector2)rect.localPosition - point;
        }

        private void MoveToPointer(Rect placement)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(hud, pointerPosition,
                pointerCamera, out Vector2 point)) return;
            customPosition = true;
            SetPosition(point + dragOffset, placement, false);
        }

        private void FinishPointer()
        {
            if (dragging || resizing) SavePosition();
            resizing = false;
            pointerId = int.MinValue;
            pointerCamera = null;
            dragging = false;
        }

        internal void BeginResize(PointerEventData data)
        {
            if (!displayVisible || resizing) return;
            FinishPointer();
            resizing = true;
            resizeScale = rect.localScale.x;
            resizeTopLeft = (Vector2)rect.localPosition + new Vector2(-rect.rect.width,rect.rect.height) * resizeScale * .5f;
            resizePointerOffset = Vector2.zero;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(hud, data.position, HudCamera(hud), out Vector2 point))
                resizePointerOffset = (Vector2)rect.localPosition + new Vector2(rect.rect.width,-rect.rect.height) * resizeScale * .5f - point;
        }
        internal void Resize(PointerEventData data)
        {
            if (!resizing || !displayVisible || hud == null || resizeScale <= 0f) return;
            if (!DLWCharacterQuickSlotsRuntime.TryGetFlightReadoutBounds(hud, out Rect area) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(hud, data.position, HudCamera(hud), out Vector2 point)) return;
            point += resizePointerOffset;
            float maxWidth = Mathf.Max(1f, area.xMax - resizeTopLeft.x);
            float maxHeight = Mathf.Max(1f, resizeTopLeft.y - area.yMin);
            float width = Mathf.Clamp(point.x - resizeTopLeft.x, Mathf.Min(200f * resizeScale,maxWidth), maxWidth);
            float height = Mathf.Clamp(resizeTopLeft.y - point.y, Mathf.Min(150f * resizeScale,maxHeight), maxHeight);
            preferredSize = new Vector2(width,height) / resizeScale;
            rect.sizeDelta = preferredSize;
            if (TryGetPlacementArea(out Rect placement))
            {
                customPosition = true;
                SetPosition(resizeTopLeft + new Vector2(width,-height) * .5f, placement, false);
            }
        }
        internal void EndResize() { if (resizing) { SavePosition(); resizing = false; } }

        private void OnDisable()
        {
            FinishPointer();
            CancelFetch();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) FinishPointer();
        }

        private void OnDestroy()
        {
            CancelFetch();
            FinishPointer();
            // The managed key still needs removal when its Unity object is already destroyed.
            if (!ReferenceEquals(hud, null))
            {
                RectTransform key = hud;
                if (Instances.TryGetValue(key, out DLWNeedsHudPanel value) && value == this) Instances.Remove(key);
            }
        }
    }
    internal sealed class DLWNeedsHudResizeHandle : MonoBehaviour, IPointerDownHandler,
        IPointerUpHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        internal DLWNeedsHudPanel Owner;
        private int pointer = int.MinValue;
        public void OnPointerDown(PointerEventData data)
        {
            if (pointer != int.MinValue || data.button != PointerEventData.InputButton.Left) return;
            pointer = data.pointerId; Owner?.BeginResize(data);
            data.eligibleForClick = false;
        }
        public void OnBeginDrag(PointerEventData data) { }
        public void OnDrag(PointerEventData data) { if (pointer == data.pointerId) Owner?.Resize(data); }
        public void OnPointerUp(PointerEventData data) { Finish(data); }
        public void OnEndDrag(PointerEventData data) { Finish(data); }
        private void Finish(PointerEventData data)
        { if (pointer == data.pointerId) { Owner?.EndResize(); pointer = int.MinValue; } }
        private void OnDisable() { Owner?.EndResize(); pointer = int.MinValue; }
        private void OnApplicationFocus(bool focused) { if (!focused) { Owner?.EndResize(); pointer = int.MinValue; } }
    }

}
