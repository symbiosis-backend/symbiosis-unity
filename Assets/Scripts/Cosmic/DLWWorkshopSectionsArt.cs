using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Visual shell for the two-door personal-hangar workshop corridor. Callbacks remain in DLWMissingChildQuest.
    internal static class DLWWorkshopSectionsArt
    {
        internal const string Resource = "DynastyLegacy/UI/dlw_workshop_sections_interior_v8";

        internal static RectTransform Build(RectTransform panel)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(Resource);
            if (sprite == null) return null;

            var viewport = new GameObject("WorkshopSectionsViewport", typeof(RectTransform), typeof(Image))
                .GetComponent<RectTransform>();
            viewport.SetParent(panel, false);
            DLWMarketUi.SetAnchors(viewport, Vector2.zero, Vector2.one);
            viewport.offsetMin = new Vector2(4f, 4f);
            viewport.offsetMax = new Vector2(-4f, -4f);
            viewport.SetAsLastSibling();
            var clip = viewport.GetComponent<Image>();
            // The mask needs opaque geometry even though its graphic stays invisible.
            clip.color = Color.white;
            clip.raycastTarget = false;
            DLWPhoneHudStyle.Round(clip, 30f, Color.clear);
            if (clip.GetComponent<Outline>() is Outline outline) outline.enabled = false;
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            DLWSlumsInteriorPresentation.Fullscreen(panel, viewport);

            var art = new GameObject("WorkshopSectionsArt", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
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

            // Keep one compact native title plaque and the standard Back / Minimize / Close navigation.
            foreach (string header in new[] { "Title", "BackBounds", "CloseBounds", "MinimizeBounds" })
                panel.Find(header)?.SetAsLastSibling();
            if (panel.Find("Title") is RectTransform title)
            {
                title.gameObject.SetActive(true);
                DLWMarketUi.SetAnchors(title, new Vector2(.36f, .902f), new Vector2(.64f, .968f));
                if (title.GetComponentInChildren<TMP_Text>() is TMP_Text caption)
                    caption.fontSize = 30f;
            }
            return art.rectTransform;
        }

        internal static Button Interaction(RectTransform artwork, string key, string title, UnityAction action)
        {
            bool leftDoor = key == "salvage";
            // Source SVG v80: left door x232..777, right x823..1368, both y141..670 on a 1600x900 canvas.
            Vector2 spot = leftDoor ? new Vector2(.315f, .55f) : new Vector2(.685f, .55f);
            Vector2 hitMin = leftDoor ? new Vector2(.145f, .255f) : new Vector2(.515f, .255f);
            Vector2 hitMax = leftDoor ? new Vector2(.485f, .845f) : new Vector2(.855f, .845f);

            var focus = new GameObject(key + "DoorFocus", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            focus.transform.SetParent(artwork, false);
            DLWMarketUi.SetAnchors(focus.rectTransform, Vector2.zero, Vector2.one);
            focus.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/dlw_workshop_sections_focus_" +
                (leftDoor ? "salvage" : "crafting") + "_v8");
            focus.color = Color.white;
            focus.raycastTarget = false;
            focus.gameObject.SetActive(false);

            var bubbles = new GameObject(key + "Bubbles", typeof(RectTransform)).GetComponent<RectTransform>();
            bubbles.SetParent(artwork, false);
            DLWMarketUi.SetAnchors(bubbles, Vector2.zero, Vector2.one);
            bubbles.gameObject.SetActive(false);
            var sequence = bubbles.gameObject.AddComponent<DLWInteractionBubbleSequence>();
            sequence.SelectionHighlight = focus.gameObject;
            const float vertical = .145f;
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

            Vector2 bubbleCenter = spot + new Vector2(0f, .13f);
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
