using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Visual shell for the personal-home foyer. Section state and all callbacks stay in DLWMissingChildQuest.
    internal static class DLWHomeEntryArt
    {
        internal const string Resource = "DynastyLegacy/UI/dlw_home_entry_interior_v30";

        internal static RectTransform Build(RectTransform panel)
        {
            Sprite sprite = DLWHomeContentSprites.Load(Resource);
            if (sprite == null) return null;

            var viewport = new GameObject("HomeEntryViewport", typeof(RectTransform), typeof(Image))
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

            var art = new GameObject("HomeEntryArt", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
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
            if(panel.Find("Title")?.GetComponent<TMP_Text>() is TMP_Text heading)
                heading.text=DLWMissingChildQuest.HomeGiftText("housing");
            DLWStationEntranceTitle.Attach(panel);
            if(panel.GetComponent<DLWHomeRestoredDoorHints>()==null)panel.gameObject.AddComponent<DLWHomeRestoredDoorHints>();
            if(panel.GetComponent<DLWHomeManagementHint>()==null)panel.gameObject.AddComponent<DLWHomeManagementHint>();
            panel.Find("BackBounds")?.SetAsLastSibling();
            return art.rectTransform;
        }

        internal static Button Interaction(RectTransform artwork, string key, string title, UnityAction action, Func<bool> available = null)
        {
            Vector2 spot, hitMin, hitMax;
            switch (key)
            {
                case "rest":
                    spot = new Vector2(.375f, .515f);
                    hitMin = new Vector2(.317f, .385f); hitMax = new Vector2(.433f, .695f);
                    break;
                case "hygiene":
                    spot = new Vector2(.626f, .515f);
                    hitMin = new Vector2(.567f, .385f); hitMax = new Vector2(.684f, .695f);
                    break;
                case "residence":
                    spot=new Vector2(.50f,.57f);
                    hitMin=new Vector2(732f/1600f,1f-458f/900f);hitMax=new Vector2(870f/1600f,1f-316f/900f);
                    break;
                case "storage":
                    spot = new Vector2(.129f, .510f);
                    hitMin = new Vector2(.075f, .275f); hitMax = new Vector2(.170f, .715f);
                    break;
                default:
                    spot = new Vector2(.872f, .510f);
                    hitMin = new Vector2(.830f, .275f); hitMax = new Vector2(.925f, .715f);
                    break;
            }

            Graphic focus;
            if(key=="residence")
            {
                focus=new GameObject("ResidenceScreenFocus",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWHomeEntryScreenContour)).GetComponent<DLWHomeEntryScreenContour>();
                focus.transform.SetParent(artwork,false);DLWMarketUi.SetAnchors(focus.rectTransform,hitMin,hitMax);
                focus.color=new Color(1f,.80f,.25f);
            }
            else
            {
                var image=new GameObject(key+"DoorFocus",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                image.transform.SetParent(artwork,false);DLWMarketUi.SetAnchors(image.rectTransform,Vector2.zero,Vector2.one);
                image.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/dlw_home_entry_focus_"+key+"_v1");focus=image;
            }
            focus.raycastTarget = false;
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

            Vector2 bubbleCenter = spot + new Vector2(0f, vertical - (vertical > 0f ? .015f : -.015f));
            var balloon = DLWObjectWindowUi.Button(bubbles, key + "Action", title, () =>
            {
                bubbles.gameObject.SetActive(false);
                if(available==null || available())action?.Invoke();
            }, bubbleCenter - new Vector2(.11f, .045f), bubbleCenter + new Vector2(.11f, .045f));
            DLWPhoneHudStyle.StationButton(balloon);
            balloon.interactable=available==null || available();
            if(!balloon.interactable)focus.color=new Color(.60f,.58f,.51f);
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
            if(key=="residence")
            {
                foreach(var image in hit.GetComponentsInChildren<Image>(true))if(image!=hit.image)image.enabled=false;
                DLWHomeObjectContourPulse.Attach(focus,hit,Time.unscaledTime);
            }
            DLWSlumsInteriorPresentation.Plaque(balloon);
            if(available!=null)balloon.gameObject.AddComponent<DLWHomeDoorAvailability>().Configure(balloon,focus as Image,available,title);
            return balloon;
        }
    }
}
