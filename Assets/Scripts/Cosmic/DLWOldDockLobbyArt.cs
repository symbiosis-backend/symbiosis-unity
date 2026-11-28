using TMPro;
using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Presentation only. Docking, section callbacks and markers remain with MissingChildQuest.
    internal static class DLWOldDockLobbyArt
    {

        internal const string Resource = "DynastyLegacy/dlw_old_dock_lobby_interior_v124";

        internal static RectTransform Build(RectTransform station)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(Resource);
            if (sprite == null) return null; // Keep the ordinary station cards if import is missing.
            // This lobby is its own full-screen scene; remove the generic station inset
            // only here. The parent continues to own its safe-area placement.
            DLWMarketUi.SetAnchors(station, Vector2.zero, Vector2.one);
            station.offsetMin = station.offsetMax = Vector2.zero;
            station.Find("StationBackdrop")?.gameObject.SetActive(false);
            if (station.GetComponent<Image>() is Image stationSurface) stationSurface.color = Color.clear;
            // GlassPanel itself does not add a mask, but remove a station-local mask
            // if a prefab/version supplied one: this viewport intentionally extends
            // beyond the safe-area station into the root canvas.
            if (station.TryGetComponent<Mask>(out var stationMask)) stationMask.enabled = false;
            if (station.TryGetComponent<RectMask2D>(out var stationRectMask)) stationRectMask.enabled = false;
            var viewport = new GameObject("OldDockLobbyViewport", typeof(RectTransform), typeof(Image))
                .GetComponent<RectTransform>();
            viewport.SetParent(station, false);
            var fullscreenViewport = viewport.gameObject.AddComponent<DLWOldDockFullscreenViewport>();
            fullscreenViewport.Configure(station);
            // Match the tavern's full-window, rounded art surface; keep header controls above it.
            // StationBackdrop has already shifted GlassSurface away from index zero.
            // Place above all existing shell surfaces, then restore the header above the art.
            viewport.SetAsLastSibling();
            foreach (string header in new[] { "Title", "CloseBounds", "MinimizeBounds" })
                station.Find(header)?.SetAsLastSibling();
            var clip = viewport.GetComponent<Image>();
            clip.raycastTarget = false;
            clip.color = Color.clear; // No rounded mask: artwork reaches the full viewport.
            var image = new GameObject("OldDockLobbyArt", typeof(RectTransform), typeof(Image))
                .GetComponent<Image>();
            image.transform.SetParent(viewport, false);
            DLWMarketUi.SetAnchors(image.rectTransform, Vector2.zero, Vector2.one);
            image.sprite = sprite;
            image.color = Color.white;
            image.raycastTarget = false;
            var fit = image.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = sprite.rect.width / sprite.rect.height;
            // The background receives clicks only where no object/action button is above it.
            var dismiss = DLWObjectWindowUi.Button(image.rectTransform, "DismissInteraction", "", () =>
            {
                foreach (var sequence in image.GetComponentsInChildren<DLWInteractionBubbleSequence>(true))
                    sequence.gameObject.SetActive(false);
            }, Vector2.zero, Vector2.one);
            dismiss.image.color = Color.clear;
            dismiss.transition = Selectable.Transition.None;
            dismiss.transform.SetAsFirstSibling();
            return image.rectTransform;
        }

        internal static Button Interaction(RectTransform art, string name, string title,
            UnityAction action, UnityAction license = null, Func<bool> questAvailable = null,
            Func<bool> questActive = null, Func<bool> questFocus = null)
        {
            Vector2 min, max, center;
            switch (name)
            {
                case "Conversation": min = new Vector2(.125f,.33f); max = new Vector2(.525f,.68f); center = new Vector2(.36f,.63f); break;
                case "HiveService": min = new Vector2(.515f,.43f); max = new Vector2(.73f,.79f); center = new Vector2(.65f,.64f); break;
                case "Letters": min = new Vector2(.765f,.44f); max = new Vector2(.895f,.76f); center = new Vector2(.79f,.62f); break;
                default: min = new Vector2(.008f,.55f); max = new Vector2(.105f,.83f); center = new Vector2(.20f,.72f); break;
            }
            var focus = new GameObject(name + "Focus", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            focus.transform.SetParent(art, false);
            DLWMarketUi.SetAnchors(focus.rectTransform, Vector2.zero, Vector2.one);
            focus.raycastTarget = false;
            if (name == "Conversation")
                focus.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_old_dock_counter_focus_v3");
            focus.color = focus.sprite == null ? Color.clear : Color.white;
            focus.gameObject.SetActive(false);
            var questPulse = new GameObject(name + "QuestPulse", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            questPulse.transform.SetParent(art, false);
            DLWMarketUi.SetAnchors(questPulse.rectTransform, Vector2.zero, Vector2.one);
            questPulse.sprite = focus.sprite;
            questPulse.raycastTarget = false;
            questPulse.gameObject.SetActive(false);
            var bubbles = new GameObject(name + "Bubbles", typeof(RectTransform)).GetComponent<RectTransform>();
            bubbles.SetParent(art, false);
            DLWMarketUi.SetAnchors(bubbles, Vector2.zero, Vector2.one);
            bubbles.gameObject.SetActive(false);
            var sequence = bubbles.gameObject.AddComponent<DLWInteractionBubbleSequence>();
            sequence.SelectionHighlight = focus.gameObject;
            // Both actions share one animated step, so both receive input after reveal.
            var actions = new GameObject("Actions", typeof(RectTransform)).GetComponent<RectTransform>();
            actions.SetParent(bubbles, false);
            DLWMarketUi.SetAnchors(actions, Vector2.zero, Vector2.one);
            Button profile = AddAction("Profile", title, action, center);
            if (license != null)
                AddAction("PostalLicense", GameLocalization.Text("dlw.slums.postal_license.title"), license,
                    center + new Vector2(0f, -.105f));
            sequence.Add(actions);
            var hit = DLWObjectWindowUi.Button(art, name, "", null, min, max);
            hit.image.color = Color.clear;
            hit.transition = Selectable.Transition.None;
            hit.transform.SetSiblingIndex(1);
            if (name == "Conversation")
            {
                // The Sem marker is driven by the same station-specific quest state as
                // the dialogue; a parcel/job state cannot light this NPC by itself.
                var markers = profile.gameObject.AddComponent<DLWQuestTabIndicators>();
                markers.Configure(profile, questAvailable, questActive, animate: false, rightAligned: true);
                // Fixed-size badges remain readable instead of shrinking with a short name.
                int markerSlot = 0;
                foreach (string markerName in new[] { "ActiveQuestRight", "AvailableQuestRight" })
                {
                    var marker = profile.transform.Find(markerName) as RectTransform;
                    if (marker == null) continue;
                    marker.anchorMin = marker.anchorMax = new Vector2(1f, .5f);
                    marker.pivot = new Vector2(1f, .5f);
                    marker.sizeDelta = new Vector2(48f, 64f);
                    marker.anchoredPosition = new Vector2(-24f - markerSlot * 56f, 0f);
                    markerSlot++;
                }
                var feedback = hit.gameObject.AddComponent<DLWWarmSeamInteractionFeedback>();
                feedback.Configure(hit.image, null, null, focus, questPulse, null, bubbles.gameObject,
                    art.parent?.parent, null, questFocus ?? (() => (questAvailable?.Invoke() == true) || (questActive?.Invoke() == true)),
                    requiresAvailability: false, questFeedback: true);
                feedback.BindClick(hit, sequence.Toggle);
            }
            else hit.onClick.AddListener(sequence.Toggle);
            return hit;

            Button AddAction(string key, string caption, UnityAction callback, Vector2 position)
            {
                var button = DLWObjectWindowUi.Button(actions, key, caption, () =>
                {
                    bubbles.gameObject.SetActive(false);
                    callback?.Invoke();
                }, position - new Vector2(.15f,.043f), position + new Vector2(.15f,.043f));
                // Use the shared graphite/copper double-frame treatment. In particular,
                // do not regress Sem's name and licence actions to flat black bubbles.
                DLWRadaMobileDialogue.StyleButton(button);
                DLWStationClickSound.Bind(button);
                if (button.GetComponentInChildren<TMP_Text>() is TMP_Text text)
                {
                    text.enableAutoSizing = false;
                    text.fontSize = key == "Profile" ? 56f : 40f;
                    text.alignment = TextAlignmentOptions.Center;
                    text.textWrappingMode = TextWrappingModes.Normal;
                    // The right inset preserves the marker gutter configured below.
                    float right=key=="Profile"?144f:34f;
                    text.margin = new Vector4(34f, 12f, right, 12f);
                    Vector2 preferred = text.GetPreferredValues(caption, Mathf.Infinity, Mathf.Infinity);
                    float width=Mathf.Clamp(Mathf.Ceil(preferred.x)+34f+right+24f,300f,720f);
                    float height=Mathf.Max(key=="Profile"?112f:88f,text.GetPreferredValues(caption,width-34f-right,Mathf.Infinity).y+32f);
                    var rect = button.image.rectTransform;
                    rect.anchorMin = rect.anchorMax = position;
                    rect.anchoredPosition = Vector2.zero;
                    rect.sizeDelta = new Vector2(width,height);
                }
                return button;
            }
        }
    }

    /// <summary>Sizes the Old Dock art viewport to the root canvas while its station
    /// controls remain in the safe-area hierarchy. It is station-local by design.</summary>
    internal sealed class DLWOldDockFullscreenViewport : MonoBehaviour
    {
        private readonly Vector3[] canvasCorners = new Vector3[4];
        private RectTransform station;
        private RectTransform canvasRect;
        private Vector2 lastStationSize, lastCanvasSize, lastParentSize;
        private Rect lastSafeArea;
        private int lastScreenWidth, lastScreenHeight;

        internal void Configure(RectTransform value)
        {
            station = value;
            Canvas canvas = station != null ? station.GetComponentInParent<Canvas>()?.rootCanvas : null;
            canvasRect = canvas != null ? canvas.transform as RectTransform : null;
            Apply();
        }

        private void OnEnable() => Apply();
        private void LateUpdate()
        {
            if (station == null || canvasRect == null) return;
            // Interior controls stand alone; the dialogue's three-button backing rail
            // otherwise leaves an empty plaque beside the two room controls.
            station.Find("DialogueHeaderRail")?.gameObject.SetActive(false);
            Vector2 parentSize = station.parent is RectTransform parent ? parent.rect.size : Vector2.zero;
            if (lastStationSize != station.rect.size || lastCanvasSize != canvasRect.rect.size ||
                lastParentSize != parentSize || lastScreenWidth != Screen.width || lastScreenHeight != Screen.height ||
                lastSafeArea != Screen.safeArea)
                Apply();
        }

        private void Apply()
        {
            if (station == null || canvasRect == null) return;
            canvasRect.GetWorldCorners(canvasCorners);
            Vector2 lowerLeft = station.InverseTransformPoint(canvasCorners[0]);
            Vector2 upperRight = station.InverseTransformPoint(canvasCorners[2]);
            RectTransform viewport = transform as RectTransform;
            viewport.anchorMin = viewport.anchorMax = viewport.pivot = new Vector2(.5f, .5f);
            viewport.anchoredPosition = (lowerLeft + upperRight) * .5f - station.rect.center;
            viewport.sizeDelta = upperRight - lowerLeft;
            // Anchor the controls to the actual fullscreen art edge, not the narrower station rect.
            float buttonWidth=Mathf.Clamp(station.rect.width*.064f,88f,128f);
            float buttonHeight=Mathf.Clamp(station.rect.height*.09f,72f,96f);
            int headerIndex=0;
            foreach(string name in new[]{"CloseBounds","MinimizeBounds","BackBounds"})
            {
                if(station.Find(name) is not RectTransform bounds)continue;
                bounds.anchorMin=bounds.anchorMax=bounds.pivot=Vector2.one;
                bounds.sizeDelta=new Vector2(buttonWidth,buttonHeight);
                bounds.anchoredPosition=upperRight-station.rect.max-new Vector2(20f+headerIndex*(buttonWidth+16f),20f);
                headerIndex++;
            }
            lastStationSize = station.rect.size;
            lastCanvasSize = canvasRect.rect.size;
            lastParentSize = station.parent is RectTransform parent ? parent.rect.size : Vector2.zero;
            lastSafeArea = Screen.safeArea;
            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
        }
    }
}
