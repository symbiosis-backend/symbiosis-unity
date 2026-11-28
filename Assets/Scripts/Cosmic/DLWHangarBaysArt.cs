using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Visual shell only; readiness and operations remain server-authoritative in DLWMissingChildQuest.
    internal static class DLWHangarBaysArt
    {
        internal static RectTransform Build(RectTransform panel, bool leftReady, bool rightReady)
        {
            string variant = leftReady ? (rightReady ? "open" : "right_closed") : (rightReady ? "left_closed" : "both_closed");
            Sprite sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/dlw_personal_hangar_" + variant + "_v1");
            if (sprite == null) return null;
            var viewport = new GameObject("PersonalHangarBaysViewport", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            viewport.SetParent(panel, false);
            DLWMarketUi.SetAnchors(viewport, Vector2.zero, Vector2.one);
            viewport.offsetMin = Vector2.one * 2f;
            viewport.offsetMax = Vector2.one * -2f;
            var clip = viewport.GetComponent<Image>();
            clip.color = Color.white;
            clip.raycastTarget = false;
            DLWPhoneHudStyle.Round(clip, 18f, Color.clear);
            if (clip.GetComponent<Outline>() is Outline outline) outline.enabled = false;
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            DLWSlumsInteriorPresentation.Fullscreen(panel, viewport);
            var art = new GameObject("PersonalHangarBaysArt", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            art.transform.SetParent(viewport, false);
            DLWMarketUi.SetAnchors(art.rectTransform, Vector2.zero, Vector2.one);
            art.sprite = sprite;
            art.color = Color.white;
            art.raycastTarget = false;
            var fit = art.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = sprite.rect.width / sprite.rect.height;
            var dismiss = DLWObjectWindowUi.Button(art.rectTransform, "DismissInteraction", "", () =>
            {
                foreach (var sequence in art.GetComponentsInChildren<DLWInteractionBubbleSequence>(true)) sequence.gameObject.SetActive(false);
            }, Vector2.zero, Vector2.one);
            dismiss.image.color = Color.clear;
            dismiss.transition = Selectable.Transition.None;
            dismiss.transform.SetAsFirstSibling();
            return art.rectTransform;
        }

        internal static Button Interaction(RectTransform artwork, int slotIndex, string title, UnityAction action)
        {
            bool left = slotIndex == 0;
            // v1 mouth apertures: left x381.94..730.32/y293.03..491.61; right x834.84..1235.48/y237.29..491.61.
            Vector2 spot = left ? new Vector2(.348f, .565f) : new Vector2(.647f, .595f);
            Vector2 hitMin = left ? new Vector2(.239f, .454f) : new Vector2(.522f, .454f);
            Vector2 hitMax = left ? new Vector2(.457f, .674f) : new Vector2(.772f, .736f);
            var focus = new GameObject((left ? "Left" : "Right") + "BayFocus", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            focus.transform.SetParent(artwork, false);
            DLWMarketUi.SetAnchors(focus.rectTransform, Vector2.zero, Vector2.one);
            focus.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/dlw_personal_hangar_focus_" + (left ? "left" : "right") + "_v1");
            focus.color = Color.white;
            focus.raycastTarget = false;
            focus.enabled = focus.sprite != null;
            focus.gameObject.SetActive(false);
            var bubbles = new GameObject((left ? "Left" : "Right") + "BayBubbles", typeof(RectTransform)).GetComponent<RectTransform>();
            bubbles.SetParent(artwork, false);
            DLWMarketUi.SetAnchors(bubbles, Vector2.zero, Vector2.one);
            bubbles.gameObject.SetActive(false);
            var sequence = bubbles.gameObject.AddComponent<DLWInteractionBubbleSequence>();
            sequence.SelectionHighlight = focus.gameObject;
            const float vertical = .13f;
            for (int i = 0; i < 2; i++)
            {
                var dot = new GameObject("Dot" + i, typeof(RectTransform), typeof(Image), typeof(CanvasGroup)).GetComponent<Image>();
                dot.transform.SetParent(bubbles, false);
                dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = spot + new Vector2(0f, vertical * (i + 1) / 3f);
                dot.rectTransform.sizeDelta = Vector2.one * (i == 0 ? 13f : 23f);
                dot.color = new Color(.24f, .16f, .10f, .98f);
                dot.raycastTarget = false;
                DLWPhoneHudStyle.Round(dot, 20f, new Color(.76f, .54f, .30f));
                sequence.Add(dot.rectTransform);
            }
            Vector2 balloonSpot = spot + new Vector2(0f, .12f);
            var balloon = DLWObjectWindowUi.Button(bubbles, "BayAction", title, () => { bubbles.gameObject.SetActive(false); action?.Invoke(); }, balloonSpot - new Vector2(.11f,.045f), balloonSpot + new Vector2(.11f,.045f));
            DLWPhoneHudStyle.StationButton(balloon);
            if (balloon.GetComponentInChildren<TMP_Text>() is TMP_Text caption)
            {
                caption.enableAutoSizing = false;
                caption.fontSize = 28f;
                caption.textWrappingMode = TextWrappingModes.NoWrap;
                caption.margin = new Vector4(20f, 10f, 20f, 10f);
                DLWMarketUi.SetAnchors(caption.rectTransform, Vector2.zero, Vector2.one);
                Vector2 textSize = caption.GetPreferredValues(title, Mathf.Infinity, Mathf.Infinity);
                balloon.image.rectTransform.anchorMin = balloon.image.rectTransform.anchorMax = balloonSpot;
                balloon.image.rectTransform.sizeDelta = new Vector2(Mathf.Ceil(textSize.x) + 40f, Mathf.Max(56f, Mathf.Ceil(textSize.y) + 20f));
            }
            sequence.Add(balloon.image.rectTransform);
            float lastTap = float.NegativeInfinity;
            void TapBay()
            {
                float now = Time.unscaledTime;
                if (bubbles.gameObject.activeSelf && now - lastTap <= .35f) { lastTap = float.NegativeInfinity; bubbles.gameObject.SetActive(false); action?.Invoke(); return; }
                lastTap = now;
                sequence.Toggle();
            }
            var hit = DLWObjectWindowUi.Button(artwork, (left ? "Left" : "Right") + "BayHit", "", TapBay, hitMin, hitMax);
            hit.image.color = Color.clear;
            hit.transition = Selectable.Transition.None;
            hit.transform.SetSiblingIndex(1);
            DLWSlumsInteriorPresentation.Plaque(balloon);
            return balloon;
        }
    }
}
