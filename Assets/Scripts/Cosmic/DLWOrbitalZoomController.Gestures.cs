using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWOrbitalZoomController : ICanvasRaycastFilter
    {
        private RectTransform gestureViewport;
        private Camera gestureEventCamera;
        private readonly List<RaycastResult> gestureUiHits = new List<RaycastResult>();
        private bool pinchLatched, pinchActive, pinchStepped, zoomSavePending;
        private int pinchFirstId, pinchSecondId;
        private int gestureEndedFrame = -10;
        private float pinchStartDistance, wheelRemainder, saveZoomAt;
        private static DLWOrbitalZoomController gestureOwner;

        // Pointer dispatch may run before Update. Raw multi-touch protects that frame too.
        internal static bool BlocksWorldPointer => PressedTouchCount() > 1 ||
            (gestureOwner != null && (gestureOwner.pinchLatched ||
                Time.frameCount <= gestureOwner.gestureEndedFrame + 1));

        public bool IsRaycastLocationValid(Vector2 point, Camera eventCamera) => !BlocksWorldPointer;

        private void InitializeGestureViewport(RectTransform viewport)
        {
            gestureViewport = viewport;
            Canvas canvas = viewport.GetComponentInParent<Canvas>();
            gestureEventCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera : null;
        }

        private static int PressedTouchCount()
        {
            Touchscreen screen = Touchscreen.current;
            if (screen == null) return 0;
            int count = 0;
            foreach (var touch in screen.touches) if (touch.press.isPressed) count++;
            return count;
        }

        private bool GestureZoomAllowed => !QuestCameraFocus.HasValue &&
            !DLWGameplayModalGuard.HasVisibleModalExcept(DLWFirstCameraLesson.ActiveOverlay) &&
            !DLWCharacterQuickSlotsRuntime.IsMenuOverlayOpen;

        internal int CurrentLevel => level;
        internal bool IsAtRequestedScale => Mathf.Abs(currentScale - GetTargetScale()) < .006f;
        internal event System.Action<int, int> UserZoomChanged;

        // Tutorial placement must never masquerade as a player's gesture or overwrite their preference.
        internal void PrepareFirstCameraLesson(bool overview)
        {
            ResetGestureInput();
            level = overview ? SectorLevel : NearLevel;
            currentScale = GetTargetScale();
            scaleVelocity = 0f;
            worldRoot.localScale = Vector3.one * currentScale;
        }

        private bool ReadKeyboardZoom()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return false;
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            bool typing = selected != null && (selected.GetComponentInParent<TMPro.TMP_InputField>() != null ||
                selected.GetComponentInParent<InputField>() != null);
            bool plus = keyboard[Key.Equals].wasPressedThisFrame || keyboard[Key.NumpadPlus].wasPressedThisFrame;
            bool minus = keyboard[Key.Minus].wasPressedThisFrame || keyboard[Key.NumpadMinus].wasPressedThisFrame;
            return ApplyKeyboardZoom(plus, minus, typing);
        }

        private bool ApplyKeyboardZoom(bool plus, bool minus, bool typing)
        {
            if (typing || plus == minus) return false;
            wheelRemainder = 0f;
            SetLevel(level + (plus ? 1 : -1));
            return true;
        }

        private bool IsGestureUiAt(Vector2 point)
        {
            if (gestureViewport == null ||
                !RectTransformUtility.RectangleContainsScreenPoint(gestureViewport, point, gestureEventCamera)) return true;
            if (EventSystem.current == null) return false;
            gestureUiHits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, gestureUiHits);
            foreach (RaycastResult hit in gestureUiHits)
            {
                Transform target = hit.gameObject.transform;
                if (target == worldRoot || target.IsChildOf(worldRoot)) continue;
                if (target.GetComponentInParent<Selectable>() != null ||
                    target.GetComponentInParent<IPointerClickHandler>() != null ||
                    target.GetComponentInParent<IDragHandler>() != null) return true;
            }
            return false;
        }

        private void ReadZoomInput()
        {
            int count = 0, firstId = -1, secondId = -1;
            bool newTouch = false;
            Vector2 first = Vector2.zero, second = Vector2.zero;
            Touchscreen screen = Touchscreen.current;
            if (screen != null)
            {
                foreach (var touch in screen.touches)
                {
                    if (!touch.press.isPressed) continue;
                    newTouch |= touch.press.wasPressedThisFrame;
                    if (count == 0) { firstId = touch.touchId.ReadValue(); first = touch.position.ReadValue(); }
                    else if (count == 1) { secondId = touch.touchId.ReadValue(); second = touch.position.ReadValue(); }
                    count++;
                }
            }
            if (pinchLatched)
            {
                if (count == 0)
                {
                    pinchLatched = pinchActive = false;
                    gestureEndedFrame = Time.frameCount;
                    SaveZoomPreference();
                    return;
                }
                // Do not restart after a third/replacement finger, modal or canceled touch.
                if (count != 2 || firstId != pinchFirstId || secondId != pinchSecondId || !GestureZoomAllowed)
                { pinchActive = false; return; }
                if (!pinchActive || pinchStepped) return;
                float delta = Vector2.Distance(first, second) - pinchStartDistance;
                float threshold = Mathf.Clamp(Mathf.Min(Screen.width, Screen.height) * 0.018f, 10f, 28f);
                if (Mathf.Abs(delta) < threshold) return;
                pinchStepped = true;
                // One sequence = one old +/- step, regardless of drag distance or speed.
                SetLevel(level + (delta > 0f ? 1 : -1));
                return;
            }
            if (count == 2 && newTouch && GestureZoomAllowed && !IsGestureUiAt(first) && !IsGestureUiAt(second))
            {
                pinchLatched = pinchActive = true;
                pinchStepped = false;
                gestureOwner = this;
                pinchFirstId = firstId; pinchSecondId = secondId;
                pinchStartDistance = Vector2.Distance(first, second);
                wheelRemainder = 0f;
                return;
            }
            if (count != 0 || !GestureZoomAllowed || Time.frameCount <= gestureEndedFrame + 1)
            { wheelRemainder = 0f; return; }
            if (ReadKeyboardZoom()) return;
            Mouse mouse = Mouse.current;
            if (mouse == null) { wheelRemainder = 0f; return; }
            float wheel = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) < 0.001f) return;
            if (IsGestureUiAt(mouse.position.ReadValue())) { wheelRemainder = 0f; return; }
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            // Input System1.19 defaults to +/-1. Native Windows mode uses +/-120.
            if (InputSystem.settings.scrollDeltaBehavior != InputSettings.ScrollDeltaBehavior.UniformAcrossAllPlatforms)
                wheel /= 120f;
#endif
            if (wheelRemainder * wheel < 0f) wheelRemainder = 0f;
            wheelRemainder += wheel;
            int steps = Mathf.FloorToInt(Mathf.Abs(wheelRemainder) + 0.0001f);
            if (steps == 0) return;
            int direction = wheelRemainder > 0f ? 1 : -1;
            wheelRemainder -= direction * steps;
            // Bound a frame's work even when a device reports a large wheel delta.
            for (int i = 0; i < Mathf.Min(steps, DetailLevel - SectorLevel); i++) SetLevel(level + direction);
        }

        private void SaveZoomPreference()
        {
            if (!zoomSavePending) return;
            PlayerPrefs.Save();
            zoomSavePending = false;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) ResetGestureInput();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) ResetGestureInput();
        }

        private void ResetGestureInput()
        {
            SaveZoomPreference();
            pinchLatched = pinchActive = false;
            wheelRemainder = 0f;
            if (gestureOwner == this) gestureOwner = null;
        }

        private void OnDisable() => ResetGestureInput();
    }
}
