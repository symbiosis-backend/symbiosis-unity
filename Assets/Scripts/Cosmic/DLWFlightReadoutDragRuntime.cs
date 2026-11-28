using UnityEngine;
using UnityEngine.EventSystems;

namespace MahjongGame.Cosmic
{
    // Only the readout moves. Shortcut drag/drop, trash and movement locks are untouched.
    [DisallowMultipleComponent]
    internal sealed class DLWFlightReadoutDragRuntime : MonoBehaviour, IPointerDownHandler,
        IPointerUpHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private const float HoldSeconds = .45f;
        private RectTransform rect, parent;
        private PointerEventData pointer;
        private float pressedAt;
        private bool dragging, custom;
        private Vector2 offset, normalized;
        private string character;
        private string Key => "DynastyLegacy.FlightReadout.Position." + character;

        private void Awake() { rect = (RectTransform)transform; parent = (RectTransform)rect.parent; }
        private void LoadPosition()
        {
            string active = DLWOnlineCharacterRosterService.ActiveCharacterId ?? "";
            if (character == active) return;
            Finish(); character = active;
            custom = PlayerPrefs.HasKey(Key + ".x") && PlayerPrefs.HasKey(Key + ".y");
            normalized = new Vector2(PlayerPrefs.GetFloat(Key + ".x", .5f), PlayerPrefs.GetFloat(Key + ".y", 0f));
            if (float.IsNaN(normalized.x) || float.IsInfinity(normalized.x) ||
                float.IsNaN(normalized.y) || float.IsInfinity(normalized.y)) custom = false;
            normalized = new Vector2(Mathf.Clamp01(normalized.x), Mathf.Clamp01(normalized.y));
        }
        private bool Placement(out Rect area)
        {
            if (!DLWCharacterQuickSlotsRuntime.TryGetFlightReadoutBounds(parent, out area)) return false;
            // Fit narrow Game Views too: keep the complete readout between the shortcut rows.
            float scale = Mathf.Min(1f, area.width / Mathf.Max(1f, rect.rect.width),
                area.height / Mathf.Max(1f, rect.rect.height));
            if (scale <= 0f) return false;
            rect.localScale = Vector3.one * scale;
            float width = rect.rect.width * scale, height = rect.rect.height * scale;
            float left = area.xMin + width * rect.pivot.x;
            float right = area.xMax - width * (1f - rect.pivot.x);
            float bottom = area.yMin + height * rect.pivot.y;
            float top = area.yMax - height * (1f - rect.pivot.y);
            if (right < left || top < bottom) return false;
            area = Rect.MinMaxRect(left, bottom, right, top);
            return true;
        }
        private void LateUpdate()
        {
            LoadPosition();
            if (!Placement(out Rect area)) { Cancel(); return; }
            if (DLWGameplayModalGuard.HasVisibleModal || DLWCharacterQuickSlotsRuntime.IsMenuOverlayOpen)
                Finish();
            if (pointer != null && !dragging && Time.unscaledTime - pressedAt >= HoldSeconds)
            {
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, pointer.position,
                    pointer.pressEventCamera, out Vector2 point))
                { dragging = true; offset = (Vector2)rect.localPosition - point; pointer.eligibleForClick = false; }
            }
            if (dragging && pointer != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,
                pointer.position, pointer.pressEventCamera, out Vector2 target))
            {
                Vector2 position = Clamp(target + offset, area);
                rect.localPosition = new Vector3(position.x, position.y, 0f);
                normalized = new Vector2(Mathf.InverseLerp(area.xMin, area.xMax, position.x),
                    Mathf.InverseLerp(area.yMin, area.yMax, position.y));
                custom = true;
            }
            else if (custom)
                rect.localPosition = new Vector3(Mathf.Lerp(area.xMin, area.xMax, normalized.x),
                    Mathf.Lerp(area.yMin, area.yMax, normalized.y), 0f);
            else
            {
                rect.anchoredPosition = new Vector2(0f, DLWCharacterQuickSlotsRuntime.FlightReadoutOffset(parent));
                Vector2 position = Clamp(rect.localPosition, area);
                rect.localPosition = new Vector3(position.x, position.y, 0f);
            }
        }
        private static Vector2 Clamp(Vector2 value, Rect area) =>
            new Vector2(Mathf.Clamp(value.x, area.xMin, area.xMax), Mathf.Clamp(value.y, area.yMin, area.yMax));
        public void OnPointerDown(PointerEventData data)
        {
            if (pointer != null || data.button != PointerEventData.InputButton.Left ||
                DLWGameplayModalGuard.HasVisibleModal || DLWCharacterQuickSlotsRuntime.IsMenuOverlayOpen) return;
            LoadPosition(); pointer = data; pressedAt = Time.unscaledTime;
        }
        public void OnBeginDrag(PointerEventData data) { }
        public void OnDrag(PointerEventData data) { if (pointer != null && data.pointerId == pointer.pointerId) pointer = data; }
        public void OnPointerUp(PointerEventData data) { if (pointer != null && data.pointerId == pointer.pointerId) Finish(); }
        public void OnEndDrag(PointerEventData data) { if (pointer != null && data.pointerId == pointer.pointerId) Finish(); }
        private void Finish()
        {
            if (dragging && custom && !string.IsNullOrEmpty(character))
            {
                PlayerPrefs.SetFloat(Key + ".x", normalized.x); PlayerPrefs.SetFloat(Key + ".y", normalized.y);
                PlayerPrefs.Save();
            }
            Cancel();
        }
        private void Cancel() { pointer = null; dragging = false; }
        private void OnDisable() => Finish();
        private void OnApplicationFocus(bool focused) { if (!focused) Finish(); }
    }
}
