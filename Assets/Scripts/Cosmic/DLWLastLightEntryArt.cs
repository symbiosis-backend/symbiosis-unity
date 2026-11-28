using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Presentation only. Existing tavern callbacks still own data and navigation.
    internal static class DLWLastLightEntryArt
    {
        internal const string Resource = "DynastyLegacy/UI/dlw_lastlight_entry_interior_v45";
        internal static RectTransform Build(RectTransform panel)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(Resource);
            if (sprite == null) return null;
            DLWMarketUi.SetAnchors(panel, Vector2.zero, Vector2.one);
            panel.offsetMin = panel.offsetMax = Vector2.zero;
            panel.Find("StationBackdrop")?.gameObject.SetActive(false);
            if (panel.GetComponent<Image>() is Image panelSurface) panelSurface.color = Color.clear;
            if (panel.TryGetComponent<Mask>(out var panelMask)) panelMask.enabled = false;
            if (panel.TryGetComponent<RectMask2D>(out var panelRectMask)) panelRectMask.enabled = false;
            var viewport = new GameObject("LastLightEntryViewport", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            viewport.SetParent(panel, false);
            viewport.gameObject.AddComponent<DLWOldDockFullscreenViewport>().Configure(panel);
            viewport.SetAsLastSibling();
            var clip = viewport.GetComponent<Image>();
            clip.color = Color.clear;
            clip.raycastTarget = false;

            var art = new GameObject("LastLightEntryArt", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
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
                foreach (DLWInteractionBubbleSequence sequence in art.GetComponentsInChildren<DLWInteractionBubbleSequence>(true))
                    sequence.gameObject.SetActive(false);
            }, Vector2.zero, Vector2.one);
            dismiss.image.color = Color.clear;
            dismiss.transition = Selectable.Transition.None;
            dismiss.transform.SetAsFirstSibling();
            foreach (string header in new[] { "Title", "BackBounds", "CloseBounds", "MinimizeBounds" })
                panel.Find(header)?.SetAsLastSibling();
            return art.rectTransform;
        }

        internal static Button Interaction(RectTransform artwork, string key, string title,
            UnityAction action, Vector2 spot, Vector2 hitMin, Vector2 hitMax, System.Func<bool> questAvailable = null)
        {
            if (artwork.Find("DismissInteraction") == null)
            {
                var dismiss = DLWObjectWindowUi.Button(artwork, "DismissInteraction", "", () =>
                {
                    foreach (var open in artwork.GetComponentsInChildren<DLWInteractionBubbleSequence>(true))
                        open.gameObject.SetActive(false);
                }, Vector2.zero, Vector2.one);
                dismiss.image.color = Color.clear;
                dismiss.transition = Selectable.Transition.None;
                dismiss.transform.SetAsFirstSibling();
            }
            var focus = new GameObject(key + "Focus", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            focus.transform.SetParent(artwork, false);
            DLWMarketUi.SetAnchors(focus.rectTransform, Vector2.zero, Vector2.one);
            // v2 retains only the authored object contour, not the old black room dimmer.
            focus.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/dlw_lastlight_entry_focus_" + key + "_v45_v2");
            focus.color = focus.sprite != null ? Color.white : Color.clear;
            focus.raycastTarget = false;
            focus.transform.SetAsLastSibling(); // Above all vector background layers, below subsequently created controls.
            focus.gameObject.SetActive(false);
            var bubbles = new GameObject(key + "Bubbles", typeof(RectTransform)).GetComponent<RectTransform>();
            bubbles.SetParent(artwork, false);
            DLWMarketUi.SetAnchors(bubbles, Vector2.zero, Vector2.one);
            bubbles.gameObject.SetActive(false);
            var sequence = bubbles.gameObject.AddComponent<DLWInteractionBubbleSequence>();
            sequence.SelectionHighlight = focus.gameObject;
            DLWSlumsInteriorPresentation.QuestNotice(artwork, focus, bubbles.gameObject, questAvailable);
            for (int i = 0; i < 2; i++)
            {
                var dot = new GameObject("Dot" + i, typeof(RectTransform), typeof(Image), typeof(CanvasGroup)).GetComponent<Image>();
                dot.transform.SetParent(bubbles, false);
                dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = spot + new Vector2(0f, .145f * (i + 1) / 3f);
                dot.rectTransform.anchoredPosition = Vector2.zero;
                dot.rectTransform.sizeDelta = Vector2.one * (i == 0 ? 13f : 23f);
                dot.color = new Color(.18f, .22f, .16f, .98f);
                dot.raycastTarget = false;
                DLWPhoneHudStyle.Round(dot, 20f, new Color(.84f, .68f, .35f));
                sequence.Add(dot.rectTransform);
            }
            Vector2 bubbleCenter = new Vector2(Mathf.Clamp(spot.x, .18f, .82f), Mathf.Min(spot.y + .13f, .84f));
            var balloon = DLWObjectWindowUi.Button(bubbles, key + "Action", title, () => { bubbles.gameObject.SetActive(false); action?.Invoke(); }, bubbleCenter - new Vector2(.11f, .045f), bubbleCenter + new Vector2(.11f, .045f));
            DLWRadaMobileDialogue.StyleButton(balloon);
            DLWStationClickSound.Bind(balloon);
            if (balloon.GetComponentInChildren<TMP_Text>() is TMP_Text caption)
            {
                caption.enableAutoSizing = false;
                caption.fontSize = 28f;
                caption.textWrappingMode = TextWrappingModes.NoWrap;
                caption.margin = new Vector4(20f, 10f, 20f, 10f);
                DLWMarketUi.SetAnchors(caption.rectTransform, Vector2.zero, Vector2.one);
                Vector2 size = caption.GetPreferredValues(title, Mathf.Infinity, Mathf.Infinity);
                balloon.image.rectTransform.anchorMin = balloon.image.rectTransform.anchorMax = bubbleCenter;
                balloon.image.rectTransform.anchoredPosition = Vector2.zero;
                balloon.image.rectTransform.sizeDelta = new Vector2(Mathf.Ceil(size.x) + 40f, Mathf.Max(56f, Mathf.Ceil(size.y) + 20f));
            }
            sequence.Add(balloon.image.rectTransform);
            DLWSlumsInteriorPresentation.Plaque(balloon);
            float lastTap = float.NegativeInfinity;
            void Tap()
            {
                float now = Time.unscaledTime;
                if (bubbles.gameObject.activeSelf && now - lastTap <= .35f) { lastTap = float.NegativeInfinity; bubbles.gameObject.SetActive(false); action?.Invoke(); return; }
                lastTap = now;
                sequence.Toggle();
            }
            var hit = DLWObjectWindowUi.Button(artwork, key + "Hit", "", Tap, hitMin, hitMax);
            hit.image.color = Color.clear;
            hit.transition = Selectable.Transition.None;
            hit.transform.SetSiblingIndex(1);
            return balloon;
        }
    }
}
