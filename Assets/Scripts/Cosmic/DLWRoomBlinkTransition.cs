using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // A short room transition using the same curved eyelids as sleep.
    internal sealed class DLWRoomBlinkTransition : MonoBehaviour
    {
        private static DLWRoomBlinkTransition active;
        internal static bool IsPlaying => active != null;
        private DLWSleepEyelids eyelids;
        private Action change;

        internal static void Reveal(RectTransform screen, RectTransform destination)
        {
            if (screen == null || destination == null || active != null) return;
            var visibility = destination.gameObject.AddComponent<CanvasGroup>();
            visibility.alpha = 0f;
            visibility.blocksRaycasts = visibility.interactable = false;
            Play(screen, () =>
            {
                if (visibility == null) return;
                visibility.alpha = 1f;
                visibility.blocksRaycasts = visibility.interactable = true;
                Destroy(visibility);
            });
        }

        internal static void Play(RectTransform screen, Action changeRoom)
        {
            if (screen == null) { changeRoom?.Invoke(); return; }
            if (active != null) return;
            var root = new GameObject("RoomBlinkTransition", typeof(RectTransform), typeof(Image), typeof(DLWRoomBlinkTransition));
            var rect = (RectTransform)root.transform;
            rect.SetParent(screen, false);
            DLWMarketUi.SetAnchors(rect, Vector2.zero, Vector2.one);
            // Room art may extend beyond the safe-area/window that requested the blink.
            // Cover the same root canvas, including the former window margins.
            var canvas = screen.GetComponentInParent<Canvas>()?.rootCanvas;
            if (canvas != null && canvas.transform is RectTransform canvasRect)
            {
                var corners = new Vector3[4];
                canvasRect.GetWorldCorners(corners);
                Vector2 lower = screen.InverseTransformPoint(corners[0]);
                Vector2 upper = screen.InverseTransformPoint(corners[2]);
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
                rect.anchoredPosition = (lower + upper) * .5f - screen.rect.center;
                rect.sizeDelta = upper - lower;
            }
            var overlay = root.AddComponent<Canvas>();
            overlay.overrideSorting = true;
            overlay.sortingOrder = 32765;
            root.AddComponent<GraphicRaycaster>();
            var blocker = root.GetComponent<Image>();
            blocker.color = Color.clear;
            blocker.raycastTarget = true;
            var eye = new GameObject("Eyelids", typeof(RectTransform), typeof(CanvasRenderer), typeof(DLWSleepEyelids));
            eye.transform.SetParent(rect, false);
            DLWMarketUi.SetAnchors((RectTransform)eye.transform, Vector2.zero, Vector2.one);
            active = root.GetComponent<DLWRoomBlinkTransition>();
            active.eyelids = eye.GetComponent<DLWSleepEyelids>();
            active.eyelids.raycastTarget = false;
            active.change = changeRoom;
            active.StartCoroutine(active.Run());
        }

        private IEnumerator Run()
        {
            yield return Animate(0f, 1f, .24f);
            try { change?.Invoke(); }
            catch (Exception exception) { Debug.LogException(exception); }
            // Keep the new layout hidden for one rendered frame while eyes are closed.
            yield return null;
            yield return Animate(1f, 0f, .38f);
            Destroy(gameObject);
        }

        private IEnumerator Animate(float from, float to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                eyelids.SetClosure(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration))));
                yield return null;
            }
            eyelids.SetClosure(to);
        }

        private void OnDestroy()
        {
            if (active == this) active = null;
        }
    }
}
