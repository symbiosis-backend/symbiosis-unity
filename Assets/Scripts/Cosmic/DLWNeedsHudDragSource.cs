using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Dedicated monitor handle; never writes quick-slot assignments or needs values.
    internal sealed class DLWNeedsHudDragSource : MonoBehaviour, IPointerDownHandler,
        IPointerUpHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private RectTransform hud;
        private CanvasGroup page;
        private Action placed;
        private string character;
        private PointerEventData pointer;
        private Vector2 origin;
        private float pressedAt, oldAlpha;
        private bool pulling, oldInteractable, oldBlocks;
        private RectTransform ghost;

        internal void Configure(RectTransform host, CanvasGroup sourcePage, string characterId, Action onPlaced)
        { hud = host; page = sourcePage; character = characterId; placed = onPlaced; }
        public void OnPointerDown(PointerEventData data)
        {
            if (pointer != null || data.button != PointerEventData.InputButton.Left || hud == null ||
                character != DLWOnlineCharacterRosterService.ActiveCharacterId) return;
            pointer = data; origin = data.position; pressedAt = Time.unscaledTime;
        }
        private void Update()
        {
            if (pointer == null) return;
            if (character != DLWOnlineCharacterRosterService.ActiveCharacterId) { Finish(false); return; }
            if (!pulling && Time.unscaledTime - pressedAt >= .45f &&
                (pointer.position - origin).sqrMagnitude >= 64f) BeginPull();
            if (pulling && ghost != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                hud, pointer.position, CameraForHud(), out Vector2 point)) ghost.localPosition = point;
        }
        private Camera CameraForHud()
        {
            Canvas canvas = hud.GetComponentInParent<Canvas>();
            return canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.rootCanvas.worldCamera : null;
        }
        private void BeginPull()
        {
            pulling = true; pointer.eligibleForClick = false;
            if (page != null)
            {
                oldAlpha = page.alpha; oldInteractable = page.interactable; oldBlocks = page.blocksRaycasts;
                page.alpha = 0f; page.interactable = false;
                // Keep the source modal's full-screen hit shield until release.
                page.blocksRaycasts = true;
            }
            Image image = new GameObject("NeedsMonitorPlacementPreview", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            ghost = image.rectTransform; ghost.SetParent(hud, false);
            ghost.anchorMin = ghost.anchorMax = ghost.pivot = Vector2.one * .5f;
            ghost.sizeDelta = new Vector2(170f, 100f);
            image.color = new Color(.125f,.153f,.161f,.94f); image.raycastTarget = false;
            TMP_Text label = new GameObject("Caption", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            label.transform.SetParent(ghost, false); label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one; label.rectTransform.offsetMin = Vector2.one * 8f;
            label.rectTransform.offsetMax = Vector2.one * -8f;
            DLWCharacterSelectionMenuSkin.ApplyFont(label); label.fontSize = 18f;
            label.text = GameLocalization.Text("dlw.roster.needs");
            label.alignment = TextAlignmentOptions.Center; label.color = new Color(.87f,.74f,.55f);
            label.raycastTarget = false;
        }
        public void OnBeginDrag(PointerEventData data) { }
        public void OnDrag(PointerEventData data) { if (pointer != null && pointer.pointerId == data.pointerId) pointer = data; }
        public void OnPointerUp(PointerEventData data) { Release(data); }
        public void OnEndDrag(PointerEventData data) { Release(data); }
        private void Release(PointerEventData data)
        {
            if (pointer == null || pointer.pointerId != data.pointerId) return;
            bool success = pulling && character == DLWOnlineCharacterRosterService.ActiveCharacterId &&
                DLWNeedsHudPanel.TryPlace(hud, data);
            Finish(success);
        }
        private void Finish(bool success)
        {
            bool restore = pulling;
            pointer = null; pulling = false;
            if (ghost != null) Destroy(ghost.gameObject); ghost = null;
            if (restore && page != null)
            { page.alpha = oldAlpha; page.interactable = oldInteractable; page.blocksRaycasts = oldBlocks; }
            if (success) placed?.Invoke();
        }
        private void OnDisable() => Finish(false);
        private void OnApplicationFocus(bool focused) { if (!focused) Finish(false); }
    }
}
