using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Visual shell for the personal-hangar vestibule. Section state and all callbacks stay in DLWMissingChildQuest.
    internal static class DLWHangarEntryArt
    {
        internal const string Resource = "DynastyLegacy/UI/dlw_hangar_entry_interior_v81";

        internal static RectTransform Build(RectTransform panel)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(Resource);
            if (sprite == null) return null;

            var viewport = new GameObject("HangarEntryViewport", typeof(RectTransform), typeof(Image))
                .GetComponent<RectTransform>();
            viewport.SetParent(panel, false);
            DLWMarketUi.SetAnchors(viewport, Vector2.zero, Vector2.one);
            viewport.offsetMin = new Vector2(4f, 4f);
            viewport.offsetMax = new Vector2(-4f, -4f);
            viewport.SetAsLastSibling();
            var clip = viewport.GetComponent<Image>();
            // The stencil mask needs opaque geometry even when showMaskGraphic is false.
            clip.color = Color.white;
            clip.raycastTarget = false;
            DLWPhoneHudStyle.Round(clip, 30f, Color.clear);
            if (clip.GetComponent<Outline>() is Outline outline) outline.enabled = false;
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            DLWSlumsInteriorPresentation.Fullscreen(panel, viewport);

            var art = new GameObject("HangarEntryArt", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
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
                foreach (var sequence in art.GetComponentsInChildren<DLWInteractionBubbleSequence>(true))
                    sequence.gameObject.SetActive(false);
            }, Vector2.zero, Vector2.one);
            dismiss.image.color = Color.clear;
            dismiss.transition = Selectable.Transition.None;
            dismiss.transform.SetAsFirstSibling();

            // The section header and shared station navigation must remain above the art surface.
            foreach (string header in new[] { "Title", "BackBounds", "CloseBounds", "MinimizeBounds" })
                panel.Find(header)?.SetAsLastSibling();
            panel.Find("Title")?.gameObject.SetActive(false);
            return art.rectTransform;
        }

        internal static Button Interaction(RectTransform artwork, string key, string title, UnityAction action)
        {
            Vector2 spot, hitMin, hitMax;
            switch (key)
            {
                case "hangar":
                    spot = new Vector2(.50f, .55f);
                    hitMin = new Vector2(.40f, .43f); hitMax = new Vector2(.60f, .72f);
                    break;
                case "storage":
                    spot = new Vector2(.17f, .49f);
                    hitMin = new Vector2(.12f, .32f); hitMax = new Vector2(.225f, .72f);
                    break;
                default:
                    spot = new Vector2(.83f, .49f);
                    hitMin = new Vector2(.775f, .32f); hitMax = new Vector2(.88f, .72f);
                    break;
            }

            var focus = new GameObject(key + "DoorFocus", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            focus.transform.SetParent(artwork, false);
            DLWMarketUi.SetAnchors(focus.rectTransform, Vector2.zero, Vector2.one);
            focus.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/dlw_hangar_entry_focus_" + key + "_v81");
            focus.raycastTarget = false;
            focus.transform.SetSiblingIndex(1);
            focus.gameObject.SetActive(false);

            var bubbles = new GameObject(key + "Bubbles", typeof(RectTransform)).GetComponent<RectTransform>();
            bubbles.SetParent(artwork, false);
            DLWMarketUi.SetAnchors(bubbles, Vector2.zero, Vector2.one);
            bubbles.gameObject.SetActive(false);
            var sequence = bubbles.gameObject.AddComponent<DLWInteractionBubbleSequence>();
            sequence.SelectionHighlight = focus.gameObject;
            float vertical = .145f;
            for (int i = 0; i < 2; i++)
            {
                var dot = new GameObject("Dot" + i, typeof(RectTransform), typeof(Image), typeof(CanvasGroup))
                    .GetComponent<Image>();
                dot.transform.SetParent(bubbles, false);
                dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = spot + new Vector2(0f, vertical * (i + 1) / 3f);
                dot.rectTransform.anchoredPosition = Vector2.zero;
                dot.rectTransform.sizeDelta = Vector2.one * (i == 0 ? 13f : 23f);
                dot.color = new Color(.24f, .16f, .10f, .98f);
                dot.raycastTarget = false;
                DLWPhoneHudStyle.Round(dot, 20f, new Color(.76f, .54f, .30f));
                sequence.Add(dot.rectTransform);
            }

            Vector2 bubbleCenter = new Vector2(Mathf.Clamp(spot.x, .22f, .78f), spot.y + .13f);
            var balloon = DLWObjectWindowUi.Button(bubbles, key + "Action", title, () =>
            {
                bubbles.gameObject.SetActive(false);
                action?.Invoke();
            }, bubbleCenter - new Vector2(.11f, .045f), bubbleCenter + new Vector2(.11f, .045f));
            DLWPhoneHudStyle.StationButton(balloon);
            if (balloon.GetComponentInChildren<TMP_Text>() is TMP_Text caption)
            {
                caption.enableAutoSizing = false;
                caption.fontSize = 28f;
                caption.textWrappingMode = TextWrappingModes.NoWrap;
                caption.margin = new Vector4(20f, 10f, 20f, 10f);
                DLWMarketUi.SetAnchors(caption.rectTransform, Vector2.zero, Vector2.one);
                Vector2 textSize = caption.GetPreferredValues(title, Mathf.Infinity, Mathf.Infinity);
                balloon.image.rectTransform.anchorMin = balloon.image.rectTransform.anchorMax = bubbleCenter;
                balloon.image.rectTransform.anchoredPosition = Vector2.zero;
                balloon.image.rectTransform.sizeDelta = new Vector2(Mathf.Ceil(textSize.x) + 40f,
                    Mathf.Max(56f, Mathf.Ceil(textSize.y) + 20f));
            }
            sequence.Add(balloon.image.rectTransform);

            // The object surface opens its action plaque (mouse or touch).
            float lastTap = float.NegativeInfinity;
            void TapDoor()
            {
                float now = Time.unscaledTime;
                if (bubbles.gameObject.activeSelf && now - lastTap <= .35f)
                {
                    lastTap = float.NegativeInfinity;
                    bubbles.gameObject.SetActive(false);
                    action?.Invoke();
                    return;
                }
                lastTap = now;
                sequence.Toggle();
            }
            var hit = DLWObjectWindowUi.Button(artwork, key + "Hit", "", TapDoor, hitMin, hitMax);
            hit.image.color = Color.clear;
            hit.transition = Selectable.Transition.None;
            hit.transform.SetSiblingIndex(1);
            DLWSlumsInteriorPresentation.Plaque(balloon);
            return balloon;
        }
    }
}
