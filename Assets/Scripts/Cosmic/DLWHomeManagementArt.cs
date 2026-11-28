using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Visual shell for the home management room. Section state and all callbacks stay in DLWMissingChildQuest.
    internal static class DLWHomeManagementArt
    {
        internal const string Resource = "DynastyLegacy/UI/dlw_home_management_interior_v82";

        internal static RectTransform Build(RectTransform panel)
        {
            Sprite sprite = DLWHomeContentSprites.Load(Resource);
            if (sprite == null) return null;

            var viewport = new GameObject("HomeManagementViewport", typeof(RectTransform), typeof(Image))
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
            DLWStationEntranceTitle.Attach(panel);
            if(panel.GetComponent<DLWHomeManagementObjectHints>()==null)panel.gameObject.AddComponent<DLWHomeManagementObjectHints>();

            var art = new GameObject("HomeManagementArt", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            art.transform.SetParent(viewport, false);
            DLWMarketUi.SetAnchors(art.rectTransform, Vector2.zero, Vector2.one);
            art.sprite = sprite;
            art.color = Color.white;
            art.raycastTarget = false;
            var fit = art.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = sprite.rect.width / sprite.rect.height;

            art.gameObject.AddComponent<DLWHomeManagementShelfStock>().Configure(sprite);
            art.gameObject.AddComponent<DLWHomeRepairLoopSound>();

            var dismiss = DLWObjectWindowUi.Button(art.rectTransform, "DismissInteraction", "", () =>
            {
                foreach (var sequence in art.GetComponentsInChildren<DLWInteractionBubbleSequence>(true))
                    sequence.gameObject.SetActive(false);
            }, Vector2.zero, Vector2.one);
            dismiss.image.color = Color.clear;
            dismiss.transition = Selectable.Transition.None;
            dismiss.transform.SetAsFirstSibling();

            var electric=new GameObject("ElectricPanelContour",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWHomeManagementContour)).GetComponent<DLWHomeManagementContour>();
            electric.transform.SetParent(art.transform,false);DLWMarketUi.SetAnchors(electric.rectTransform,Vector2.zero,Vector2.one);
            electric.Configure(false,false,true);electric.raycastTarget=false;
            var feedback=art.gameObject.AddComponent<DLWHomeElectricPanelFeedback>();feedback.Configure(electric);
            var electricHit=DLWObjectWindowUi.Button(art.rectTransform,"ElectricPanelHit","",feedback.Deny,
                new Vector2(.1875f,.557f),new Vector2(.289f,.728f));
            electricHit.image.color=Color.clear;electricHit.transition=Selectable.Transition.None;
            foreach(var image in electricHit.GetComponentsInChildren<Image>(true))if(image!=electricHit.image)image.enabled=false;
            DLWStationClickSound.Bind(electricHit);

            // The section header and shared station navigation must remain above the art surface.
            foreach (string header in new[] { "Title", "BackBounds", "CloseBounds", "MinimizeBounds" })
                panel.Find(header)?.SetAsLastSibling();
            return art.rectTransform;
        }

        internal static Button Interaction(RectTransform artwork, string key, string title, UnityAction action, Func<bool> available = null)
        {
            Vector2 spot, hitMin, hitMax;
            switch (key)
            {
                case "back":
                    spot = new Vector2(.08f,.43f);
                    hitMin = new Vector2(.02f,.16f); hitMax = new Vector2(.135f,.74f);
                    break;
                case "condition":
                    spot = new Vector2(.39f, .48f);
                    hitMin = new Vector2(.30f,.25f); hitMax = new Vector2(.49f,.68f);
                    break;
                case "supplies":
                    spot = new Vector2(.85f,.48f);
                    hitMin = new Vector2(.76f,.25f); hitMax = new Vector2(.93f,.70f);
                    break;
                default:
                    spot = new Vector2(.66f,.47f);
                    hitMin = new Vector2(.55f,.24f); hitMax = new Vector2(.77f,.54f);
                    break;
            }

            var bubbles = new GameObject(key + "Bubbles", typeof(RectTransform)).GetComponent<RectTransform>();
            bubbles.SetParent(artwork, false);
            DLWMarketUi.SetAnchors(bubbles, Vector2.zero, Vector2.one);
            bubbles.gameObject.SetActive(false);
            var sequence = bubbles.gameObject.AddComponent<DLWInteractionBubbleSequence>();
            if(key=="supplies" || key=="upgrades" || key=="condition")
            {
                var contour=new GameObject(key+"SelectionContour",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWHomeManagementContour)).GetComponent<DLWHomeManagementContour>();
                contour.transform.SetParent(artwork,false);DLWMarketUi.SetAnchors(contour.rectTransform,Vector2.zero,Vector2.one);
                contour.Configure(key=="supplies",key=="condition");contour.raycastTarget=false;
                contour.color=available!=null && !available()?new Color(.65f,.61f,.49f):new Color(1f,.80f,.25f);
                contour.gameObject.SetActive(false);sequence.SelectionHighlight=contour.gameObject;
            }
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
                if(available==null || available())action?.Invoke();
            }, bubbleCenter - new Vector2(.11f, .045f), bubbleCenter + new Vector2(.11f, .045f));
            DLWPhoneHudStyle.StationButton(balloon);
            balloon.interactable=available==null || available();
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
                    if(available==null || available())action?.Invoke();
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
