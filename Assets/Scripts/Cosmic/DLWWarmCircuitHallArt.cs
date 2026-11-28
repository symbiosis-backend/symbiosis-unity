using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Visual shell for the Warm Circuit hall. Section state and all callbacks stay in DLWMissingChildQuest.
    internal static class DLWWarmCircuitHallArt
    {
        internal const string Resource = "DynastyLegacy/UI/dlw_warm_circuit_hall_interior_v26";

        internal static RectTransform Build(RectTransform panel)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(Resource);
            if (sprite == null) return null;

            // Keep controls in their safe-area station hierarchy while the authored room
            // itself covers the canvas, as in the Old Dock fullscreen room.
            DLWMarketUi.SetAnchors(panel, Vector2.zero, Vector2.one);
            panel.offsetMin = panel.offsetMax = Vector2.zero;
            panel.Find("StationBackdrop")?.gameObject.SetActive(false);
            if (panel.GetComponent<Image>() is Image panelSurface) panelSurface.color = Color.clear;
            if (panel.TryGetComponent<Mask>(out var panelMask)) panelMask.enabled = false;
            if (panel.TryGetComponent<RectMask2D>(out var panelRectMask)) panelRectMask.enabled = false;
            var viewport = new GameObject("WarmCircuitHallViewport", typeof(RectTransform), typeof(Image))
                .GetComponent<RectTransform>();
            viewport.SetParent(panel, false);
            viewport.gameObject.AddComponent<DLWOldDockFullscreenViewport>().Configure(panel);
            viewport.SetAsLastSibling();
            var clip = viewport.GetComponent<Image>();
            clip.color = Color.clear;
            clip.raycastTarget = false;

            var art = new GameObject("WarmCircuitHallArt", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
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
            return art.rectTransform;
        }

        internal static Button Interaction(RectTransform artwork, string key, string title, UnityAction action,
            Func<bool> workAvailable = null, Func<bool> questAvailable = null)
        {
            Vector2 spot, hitMin, hitMax;
            switch (key)
            {
                case "electronics":
                    spot = new Vector2(.89f, .47f);
                    hitMin = new Vector2(.85f, .22f); hitMax = new Vector2(.95f, .72f);
                    break;
                case "diagnostics":
                    spot = new Vector2(.09f, .47f);
                    hitMin = new Vector2(.04f, .22f); hitMax = new Vector2(.145f, .72f);
                    break;
                case "smelting":
                    spot = new Vector2(.50f, .49f);
                    hitMin = new Vector2(.435f, .31f); hitMax = new Vector2(.565f, .71f);
                    break;
                case "contacts":
                    spot = new Vector2(.715f, .48f);
                    hitMin = new Vector2(.64f, .27f); hitMax = new Vector2(.815f, .64f);
                    break;
                default:
                    spot = new Vector2(.29f, .57f);
                    hitMin = new Vector2(.21f, .47f); hitMax = new Vector2(.385f, .73f);
                    break;
            }

            var bubbles = new GameObject(key + "Bubbles", typeof(RectTransform)).GetComponent<RectTransform>();
            bubbles.SetParent(artwork, false);
            DLWMarketUi.SetAnchors(bubbles, Vector2.zero, Vector2.one);
            bubbles.gameObject.SetActive(false);
            var sequence = bubbles.gameObject.AddComponent<DLWInteractionBubbleSequence>();
            var focus = new GameObject(key + "SelectionContour", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            focus.transform.SetParent(artwork, false);
            DLWMarketUi.SetAnchors(focus.rectTransform, Vector2.zero, Vector2.one);
            focus.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/dlw_warm_circuit_hall_focus_" + key + "_v1");
            focus.raycastTarget = false;
            focus.gameObject.SetActive(false);
            sequence.SelectionHighlight = focus.gameObject;
            DLWSlumsInteriorPresentation.QuestNotice(artwork, focus, bubbles.gameObject, questAvailable);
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

            Vector2 bubbleCenter = new Vector2(Mathf.Clamp(spot.x, .20f, .80f), spot.y + .13f);
            var balloon = DLWObjectWindowUi.Button(bubbles, key + "Action", title, () =>
            {
                bubbles.gameObject.SetActive(false);
                action?.Invoke();
            }, bubbleCenter - new Vector2(.11f, .045f), bubbleCenter + new Vector2(.11f, .045f));
            DLWRadaMobileDialogue.StyleButton(balloon);
            DLWStationClickSound.Bind(balloon);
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
            balloon.gameObject.AddComponent<DLWCopperTowerPlaqueFit>().Configure(balloon);

            // The real room object is the target; a second tap confirms its action.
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
            if (key == "work")
            {
                Sprite workContour = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/dlw_warm_circuit_hall_work_notice_v1");
                if (workContour != null)
                {
                    var notice = new GameObject("WorkNoticeContour", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    notice.transform.SetParent(artwork, false);
                    DLWMarketUi.SetAnchors(notice.rectTransform, Vector2.zero, Vector2.one);
                    notice.sprite = workContour;
                    notice.raycastTarget = false;
                    notice.gameObject.AddComponent<DLWCopperTowerWorkNotice>()
                        .Configure(notice, bubbles.gameObject, workAvailable);
                }
            }
            return balloon;
        }
    }
}
