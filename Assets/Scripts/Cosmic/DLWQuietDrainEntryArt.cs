using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using System;

namespace MahjongGame.Cosmic
{
    // Presentation only: state and callbacks remain in DLWMissingChildQuest.
    internal static class DLWQuietDrainEntryArt
    {
        internal const string Resource = "DynastyLegacy/UI/dlw_quiet_drain_entry_interior_v85";

        internal static RectTransform Build(RectTransform station)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(Resource);
            if (sprite == null) return null;

            DLWMarketUi.SetAnchors(station, Vector2.zero, Vector2.one);
            station.offsetMin = station.offsetMax = Vector2.zero;
            station.Find("StationBackdrop")?.gameObject.SetActive(false);
            if (station.GetComponent<Image>() is Image surface) surface.color = Color.clear;
            if (station.TryGetComponent<Mask>(out var mask)) mask.enabled = false;
            if (station.TryGetComponent<RectMask2D>(out var rectMask)) rectMask.enabled = false;

            var viewport = new GameObject("QuietDrainEntryViewport", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            viewport.SetParent(station, false);
            viewport.gameObject.AddComponent<DLWOldDockFullscreenViewport>().Configure(station);
            viewport.SetAsLastSibling();
            var viewportImage = viewport.GetComponent<Image>();
            viewportImage.color = Color.clear;
            viewportImage.raycastTarget = false;

            var art = new GameObject("QuietDrainEntryArt", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            art.SetParent(viewport, false);
            DLWMarketUi.SetAnchors(art, Vector2.zero, Vector2.one);
            var image = art.GetComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white;
            image.raycastTarget = false;
            var fit = art.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = sprite.rect.width / sprite.rect.height;

            var dismiss = DLWObjectWindowUi.Button(art, "DismissInteraction", "", () =>
            {
                foreach (DLWInteractionBubbleSequence sequence in art.GetComponentsInChildren<DLWInteractionBubbleSequence>(true))
                    sequence.gameObject.SetActive(false);
            }, Vector2.zero, Vector2.one);
            dismiss.image.color = Color.clear;
            dismiss.transition = Selectable.Transition.None;
            dismiss.transform.SetAsFirstSibling();
            foreach (string header in new[] { "Title", "BackBounds", "CloseBounds", "MinimizeBounds" })
                station.Find(header)?.SetAsLastSibling();
            return art;
        }

        internal static Button Interaction(RectTransform artwork, string key, string title, UnityAction action,
            Func<bool> workAvailable = null, Func<bool> questAvailable = null)
        {
            Vector2 spot, hitMin, hitMax;
            Vector2[] contour;
            switch (key)
            {
                // Contours trace the source v85 door/counter/board silhouettes; hit zones stay unchanged.
                case "Workshop":
                    spot = new Vector2(.458f, .615f); hitMin = new Vector2(.380f, .445f); hitMax = new Vector2(.535f, .750f);
                    contour = new[] { new Vector2(.387f,.462f), new Vector2(.387f,.714f), new Vector2(.405f,.748f), new Vector2(.516f,.748f), new Vector2(.533f,.714f), new Vector2(.533f,.462f), new Vector2(.516f,.444f), new Vector2(.405f,.444f) };
                    break;
                case "Storage":
                    spot = new Vector2(.679f, .615f); hitMin = new Vector2(.585f, .445f); hitMax = new Vector2(.775f, .750f);
                    contour = new[] { new Vector2(.596f,.462f), new Vector2(.596f,.714f), new Vector2(.614f,.748f), new Vector2(.756f,.748f), new Vector2(.774f,.714f), new Vector2(.774f,.462f), new Vector2(.756f,.444f), new Vector2(.614f,.444f) };
                    break;
                case "Service":
                    spot = new Vector2(.900f, .425f); hitMin = new Vector2(.800f, .345f); hitMax = new Vector2(.985f, .475f);
                    contour = new[] { new Vector2(0.813750f,0.547778f), new Vector2(0.902500f,0.540000f), new Vector2(0.975625f,0.520000f), new Vector2(0.975625f,0.507778f), new Vector2(0.968125f,0.507778f), new Vector2(0.968125f,0.351111f), new Vector2(0.959375f,0.351111f), new Vector2(0.959375f,0.507778f), new Vector2(0.865000f,0.516667f), new Vector2(0.865000f,0.406667f), new Vector2(0.856875f,0.406667f), new Vector2(0.856875f,0.518889f), new Vector2(0.833125f,0.523333f), new Vector2(0.833125f,0.410000f), new Vector2(0.823125f,0.410000f), new Vector2(0.823125f,0.525556f), new Vector2(0.813750f,0.528889f) };
                    break;
                case "Work":
                    spot = new Vector2(.900f, .555f); hitMin = new Vector2(.860f, .585f); hitMax = new Vector2(.995f, .785f);
                    contour = new[] { new Vector2(0.861875f,0.745556f), new Vector2(0.992500f,0.782222f), new Vector2(0.992500f,0.584444f), new Vector2(0.861875f,0.597778f) };
                    break;
                default:
                    spot = new Vector2(.174f, .465f); hitMin = new Vector2(.030f, .315f); hitMax = new Vector2(.390f, .615f);
                    contour = new[] { new Vector2(0.008125f,0.527778f), new Vector2(0.091250f,0.547778f), new Vector2(0.091875f,0.621111f), new Vector2(0.166250f,0.621111f), new Vector2(0.181250f,0.550000f), new Vector2(0.225000f,0.550000f), new Vector2(0.225000f,0.570000f), new Vector2(0.266875f,0.570000f), new Vector2(0.267500f,0.550000f), new Vector2(0.337500f,0.548889f), new Vector2(0.337500f,0.532222f), new Vector2(0.320000f,0.521111f), new Vector2(0.320000f,0.392222f), new Vector2(0.329375f,0.392222f), new Vector2(0.329375f,0.366667f), new Vector2(0.300000f,0.318889f), new Vector2(0.021875f,0.318889f), new Vector2(0.021875f,0.344444f), new Vector2(0.038125f,0.355556f), new Vector2(0.038125f,0.507778f), new Vector2(0.008125f,0.507778f) };
                    break;
            }

            var focus = new GameObject(key + "Focus", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            focus.transform.SetParent(artwork, false);
            DLWMarketUi.SetAnchors(focus.rectTransform, Vector2.zero, Vector2.one);
            focus.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/dlw_quiet_drain_focus_" + key + "_v1");
            focus.color = Color.white;
            focus.raycastTarget = false;
            focus.gameObject.SetActive(false);

            var bubbles = new GameObject(key + "Bubbles", typeof(RectTransform)).GetComponent<RectTransform>();
            bubbles.SetParent(artwork, false);
            DLWMarketUi.SetAnchors(bubbles, Vector2.zero, Vector2.one);
            bubbles.gameObject.SetActive(false);
            var sequence = bubbles.gameObject.AddComponent<DLWInteractionBubbleSequence>();
            sequence.SelectionHighlight = focus.gameObject;
            Vector2 bubbleCenter = new Vector2(Mathf.Clamp(spot.x, .18f, .82f), Mathf.Min(spot.y + .13f, .84f));
            var balloon = DLWObjectWindowUi.Button(bubbles, key + "Action", title, () => { bubbles.gameObject.SetActive(false); action?.Invoke(); },
                bubbleCenter - new Vector2(.11f, .045f), bubbleCenter + new Vector2(.11f, .045f));
            DLWRadaMobileDialogue.StyleButton(balloon);
            DLWStationClickSound.Bind(balloon);
            if (balloon.GetComponentInChildren<TMP_Text>() is TMP_Text caption)
            {
                caption.enableAutoSizing = false;
                caption.fontSize = 56f;
                caption.textWrappingMode = TextWrappingModes.Normal;
                caption.margin = new Vector4(34f, 12f, 34f, 12f);
                DLWMarketUi.SetAnchors(caption.rectTransform, Vector2.zero, Vector2.one);
                Vector2 size = caption.GetPreferredValues(title, Mathf.Infinity, Mathf.Infinity);
                balloon.image.rectTransform.anchorMin = balloon.image.rectTransform.anchorMax = bubbleCenter;
                balloon.image.rectTransform.anchoredPosition = Vector2.zero;
                balloon.image.rectTransform.sizeDelta = new Vector2(Mathf.Clamp(Mathf.Ceil(size.x) + 68f, 300f, 720f),
                    Mathf.Max(112f, caption.GetPreferredValues(title, 532f, Mathf.Infinity).y + 32f));
            }
            // Return the visible plaque so external quest markers bind to it, never to the invisible hit area.
            balloon.gameObject.AddComponent<DLWCopperTowerPlaqueFit>().Configure(balloon);
            sequence.Add(balloon.image.rectTransform);

            float lastTap = float.NegativeInfinity;
            void Tap()
            {
                float now = Time.unscaledTime;
                if (key != "Contact" && bubbles.gameObject.activeSelf && now - lastTap <= .35f)
                {
                    lastTap = float.NegativeInfinity;
                    bubbles.gameObject.SetActive(false);
                    action?.Invoke();
                    return;
                }
                lastTap = now;
                sequence.Toggle();
            }
            var hit = DLWObjectWindowUi.Button(artwork, key + "Hit", "", Tap, hitMin, hitMax);
            hit.image.color = Color.clear;
            hit.transition = Selectable.Transition.None;
            hit.transform.SetSiblingIndex(1);
            if (key == "Contact")
                artwork.gameObject.AddComponent<DLWQuietDrainContactContour>().Configure(focus, bubbles.gameObject, questAvailable);
            Func<bool> noticeAvailable = key == "Work" ? workAvailable : null;
            if (noticeAvailable != null)
            {
                var notice = new GameObject(key + "NoticeContour", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                notice.transform.SetParent(artwork, false);
                DLWMarketUi.SetAnchors(notice.rectTransform, Vector2.zero, Vector2.one);
                notice.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/dlw_quiet_drain_work_notice_v1");
                notice.raycastTarget = false;
                notice.gameObject.AddComponent<DLWCopperTowerWorkNotice>().Configure(notice, bubbles.gameObject, noticeAvailable);
            }
            return balloon;
        }
    }

    internal sealed class DLWQuietDrainContactContour : MonoBehaviour
    {
        private Graphic contour;
        private GameObject actions;
        private Func<bool> quest;
        internal void Configure(Graphic value, GameObject bubbles, Func<bool> activeQuest)
        { contour = value; actions = bubbles; quest = activeQuest; }
        private void LateUpdate()
        {
            if (contour == null) return;
            bool active = quest?.Invoke() == true;
            bool selected = actions != null && actions.activeInHierarchy;
            bool visible = active || selected;
            if (contour.gameObject.activeSelf != visible) contour.gameObject.SetActive(visible);
            contour.enabled = visible;
            // The current quest stays visibly outlined even while its name plaque is open.
            float alpha = active ? .72f + .28f * (.5f + .5f * Mathf.Sin(Time.unscaledTime * 2.2f)) : .94f;
            contour.color = new Color(1f, .81f, .35f, alpha);
        }
        private void OnDisable() { if (contour != null) contour.gameObject.SetActive(false); }
    }

    // Thin projected paths trace the authored v85 structures rather than enclosing them in rectangles.
    internal sealed class DLWQuietDrainSilhouetteContour : MaskableGraphic
    {
        private Vector2[] path;
        private float width;

        internal void Configure(Vector2[] points, float thickness, Color tint)
        {
            path = points;
            width = thickness;
            color = tint;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (path == null || path.Length < 2) return;
            Rect rect = rectTransform.rect;
            for (int i = 0; i < path.Length; i++)
            {
                Vector2 a = new Vector2(rect.xMin + path[i].x * rect.width, rect.yMin + path[i].y * rect.height);
                Vector2 b = new Vector2(rect.xMin + path[(i + 1) % path.Length].x * rect.width, rect.yMin + path[(i + 1) % path.Length].y * rect.height);
                Vector2 direction = (b - a).normalized;
                if (direction.sqrMagnitude < .0001f) continue;
                Vector2 normal = new Vector2(-direction.y, direction.x) * (width * .5f);
                int start = vh.currentVertCount;
                vh.AddVert(a - normal, color, Vector2.zero);
                vh.AddVert(a + normal, color, Vector2.zero);
                vh.AddVert(b + normal, color, Vector2.zero);
                vh.AddVert(b - normal, color, Vector2.zero);
                vh.AddTriangle(start, start + 1, start + 2);
                vh.AddTriangle(start, start + 2, start + 3);
            }
        }
    }
}
