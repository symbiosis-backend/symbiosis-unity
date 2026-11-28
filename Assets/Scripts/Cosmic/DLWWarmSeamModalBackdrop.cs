using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Blocks the world while this lobby is visible, without pausing its simulation.
    internal sealed class DLWWarmSeamModalBackdrop : MonoBehaviour
    {
        [SerializeField] private RectTransform station;
        [SerializeField] private Image shield;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private DLWOrbitalZoomController zoom;
        [SerializeField] private bool zoomHeld, previousZoomEnabled;

        internal static void Attach(RectTransform owner)
        {
            if (owner == null || owner.GetComponent<DLWWarmSeamModalBackdrop>() != null) return;
            var view = owner.gameObject.AddComponent<DLWWarmSeamModalBackdrop>();
            view.station = owner;
            view.group = owner.GetComponent<CanvasGroup>();
            DLWGameplayModalGuard.HoldFlight(owner.gameObject);
            var go = new GameObject("WarmSeamWorldInputShield", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(owner.parent, false);
            view.shield = go.GetComponent<Image>();
            view.shield.color = new Color(.014f,.012f,.01f,1f);
            view.shield.raycastTarget = true;
            go.transform.SetSiblingIndex(owner.GetSiblingIndex());
            Canvas parentCanvas = owner.GetComponentInParent<Canvas>();
            Canvas sourceCanvas = parentCanvas != null ? parentCanvas.rootCanvas : null;
            int order = Mathf.Min(32760, (sourceCanvas != null ? sourceCanvas.sortingOrder : 0) + 100);
            Canvas shieldCanvas = go.AddComponent<Canvas>();
            shieldCanvas.overrideSorting = true;
            shieldCanvas.sortingLayerID = sourceCanvas != null ? sourceCanvas.sortingLayerID : 0;
            shieldCanvas.sortingOrder = order;
            go.AddComponent<GraphicRaycaster>();
            Canvas stationCanvas = owner.GetComponent<Canvas>();
            if (stationCanvas == null) stationCanvas = owner.gameObject.AddComponent<Canvas>();
            stationCanvas.overrideSorting = true;
            stationCanvas.sortingLayerID = shieldCanvas.sortingLayerID;
            stationCanvas.sortingOrder = order + 1;
            if (owner.GetComponent<GraphicRaycaster>() == null) owner.gameObject.AddComponent<GraphicRaycaster>();
            view.Refresh();
        }

        private void Update() => Refresh();

        private void Refresh()
        {
            if (station == null || shield == null) return;
            bool visible = station.gameObject.activeInHierarchy && (group == null || group.alpha > .001f);
            shield.gameObject.SetActive(visible);
            if (!visible) { ReleaseZoom(); return; }
            RectTransform parent = shield.transform.parent as RectTransform;
            if (parent != null)
            {
                Canvas canvas = station.GetComponentInParent<Canvas>();
                Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, Vector2.zero, camera, out Vector2 min);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, new Vector2(Screen.width, Screen.height), camera, out Vector2 max);
                RectTransform rect = shield.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f,.5f);
                rect.localPosition = (min + max) * .5f;
                rect.sizeDelta = max - min;
            }
            if (!zoomHeld)
            {
                zoom = FindAnyObjectByType<DLWOrbitalZoomController>();
                if (zoom != null)
                {
                    previousZoomEnabled = zoom.enabled;
                    zoom.enabled = false;
                    zoomHeld = true;
                }
            }
        }

        private void ReleaseZoom()
        {
            if (zoomHeld && zoom != null) zoom.enabled = previousZoomEnabled;
            zoomHeld = false;
        }

        private void OnDisable()
        {
            if (shield != null) shield.gameObject.SetActive(false);
            ReleaseZoom();
        }

        private void OnDestroy()
        {
            ReleaseZoom();
            if (shield != null) Destroy(shield.gameObject);
        }
    }
}
