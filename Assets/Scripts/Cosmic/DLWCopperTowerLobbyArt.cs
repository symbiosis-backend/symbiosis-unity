using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Presentation only: SlumsHive03 state, navigation and callbacks remain in DLWMissingChildQuest.
    internal static class DLWCopperTowerLobbyArt
    {
        internal const string Resource = "DynastyLegacy/UI/dlw_copper_tower_lobby_interior_v186";

        private const string VectorResource = "DynastyLegacy/CopperTowerV186";

        [Serializable]
        private sealed class VectorManifest
        {
            public int layerCount;
        }

        internal static RectTransform Build(RectTransform station)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(Resource);
            Sprite[] layers = Array.Empty<Sprite>();
            Material vectorMaterial = null;
            VectorManifest manifest = null;
            bool useVector = false;
            if (sprite == null)
            {
                layers = global::DownloadedResources.LoadAll<Sprite>(VectorResource);
                Array.Sort(layers, (left, right) => string.CompareOrdinal(left.name, right.name));
                vectorMaterial = global::DownloadedResources.Load<Material>("DynastyLegacy/Materials/dlw_station_vector_ui");
                TextAsset manifestAsset = global::DownloadedResources.Load<TextAsset>(VectorResource + "/copper_tower_v186_manifest");
                manifest = manifestAsset == null ? null : JsonUtility.FromJson<VectorManifest>(manifestAsset.text);
                useVector = vectorMaterial != null && manifest != null && manifest.layerCount > 0 &&
                    layers.Length == manifest.layerCount;
            }
            if (!useVector && sprite == null) return null; // Preserve ordinary cards if neither import is available.
            DLWMarketUi.SetAnchors(station, Vector2.zero, Vector2.one);
            station.offsetMin = station.offsetMax = Vector2.zero;
            station.Find("StationBackdrop")?.gameObject.SetActive(false);
            if (station.GetComponent<Image>() is Image surface) surface.color = Color.clear;
            if (station.TryGetComponent<Mask>(out var mask)) mask.enabled = false;
            if (station.TryGetComponent<RectMask2D>(out var rectMask)) rectMask.enabled = false;
            var viewport = new GameObject("CopperTowerLobbyViewport", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            viewport.SetParent(station, false);
            viewport.gameObject.AddComponent<DLWOldDockFullscreenViewport>().Configure(station);
            viewport.SetAsLastSibling();
            viewport.GetComponent<Image>().color = Color.clear;
            viewport.GetComponent<Image>().raycastTarget = false;

            var art = new GameObject("CopperTowerLobbyArt", typeof(RectTransform)).GetComponent<RectTransform>();
            art.SetParent(viewport, false);
            DLWMarketUi.SetAnchors(art, Vector2.zero, Vector2.one);
            var fit = art.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 1600f / 900f;
            if (useVector)
            {
                foreach (Sprite layer in layers)
                {
                    var layerRect = new GameObject("Vector_" + layer.name, typeof(RectTransform)).GetComponent<RectTransform>();
                    layerRect.SetParent(art, false);
                    DLWMarketUi.SetAnchors(layerRect, Vector2.zero, Vector2.one);
                    var graphic = layerRect.gameObject.AddComponent<DLWVectorStationGraphic>();
                    graphic.sprite = layer;
                    graphic.material = vectorMaterial;
                    graphic.color = Color.white;
                    graphic.preserveAspect = false;
                    graphic.raycastTarget = false;
                }
            }
            else
            {
                var fallback = art.gameObject.AddComponent<Image>();
                fallback.sprite = sprite;
                fallback.color = Color.white;
                fallback.raycastTarget = false;
            }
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

        internal static Button Interaction(RectTransform artwork, string key, string title, UnityAction action, Func<bool> questAvailable = null, Func<bool> questActive = null, Func<bool> questFocus = null, Func<bool> workAvailable = null, UnityAction secondContact = null)
        {
            Vector2 spot, hitMin, hitMax;
            switch (key)
            {
                // v186 ship silhouette; other interaction locations preserved: Asya's collector dock, reception counter, then repair-order board.
                case "HiveService": spot = new Vector2(.205f, .530f); hitMin = new Vector2(.185f, .465f); hitMax = new Vector2(.233f, .807f); break;
                case "AsyaCollector": spot = new Vector2(.345f, .590f); hitMin = new Vector2(.250f, .510f); hitMax = new Vector2(.481f, .744f); break;
                case "Work": spot = new Vector2(.710f, .730f); hitMin = new Vector2(.630f, .640f); hitMax = new Vector2(.785f, .785f); break;
                default: spot = new Vector2(.823f, .505f); hitMin = new Vector2(.682f, .308f); hitMax = new Vector2(.995f, .632f); break;
            }
            var focus = new GameObject(key + "Focus", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            focus.transform.SetParent(artwork, false);
            DLWMarketUi.SetAnchors(focus.rectTransform, Vector2.zero, Vector2.one);
            focus.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/dlw_copper_tower_focus_" + key + (key == "AsyaCollector" ? "_v186" : "_v157"));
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
            Vector2 bubbleCenter = new Vector2(Mathf.Clamp(spot.x, .18f, .82f), Mathf.Min(spot.y + .13f, .84f));
            var balloon = DLWObjectWindowUi.Button(bubbles, key + "Action", title, () => { bubbles.gameObject.SetActive(false); action?.Invoke(); }, bubbleCenter - new Vector2(.11f, .045f), bubbleCenter + new Vector2(.11f, .045f));
            DLWRadaMobileDialogue.StyleButton(balloon);
            DLWStationClickSound.Bind(balloon);
            if (balloon.GetComponentInChildren<TMP_Text>() is TMP_Text caption)
            {
                caption.enableAutoSizing = false;
                caption.fontSize = 56f;
                caption.textWrappingMode = TextWrappingModes.Normal;
                caption.margin = new Vector4(34f, 12f, key == "Conversation" ? 154f : 34f, 12f);
                DLWMarketUi.SetAnchors(caption.rectTransform, Vector2.zero, Vector2.one);
                Vector2 size = caption.GetPreferredValues(title, Mathf.Infinity, Mathf.Infinity);
                balloon.image.rectTransform.anchorMin = balloon.image.rectTransform.anchorMax = bubbleCenter;
                balloon.image.rectTransform.anchoredPosition = Vector2.zero;
                balloon.image.rectTransform.sizeDelta = new Vector2(Mathf.Clamp(Mathf.Ceil(size.x) + (key == "Conversation" ? 188f : 68f), 300f, 720f), Mathf.Max(112f, caption.GetPreferredValues(title, 532f, Mathf.Infinity).y + 32f));
            }
            var actionGroup = new GameObject("ActionGroup", typeof(RectTransform)).GetComponent<RectTransform>();
            actionGroup.SetParent(bubbles, false);
            DLWMarketUi.SetAnchors(actionGroup, Vector2.zero, Vector2.one);
            balloon.transform.SetParent(actionGroup, false);
            sequence.Add(actionGroup);
            balloon.gameObject.AddComponent<DLWCopperTowerPlaqueFit>().Configure(balloon);
            float lastTap = float.NegativeInfinity;
            void Tap()
            {
                float now = Time.unscaledTime;
                if (key != "Conversation" && bubbles.gameObject.activeSelf && now - lastTap <= .35f) { lastTap = float.NegativeInfinity; bubbles.gameObject.SetActive(false); action?.Invoke(); return; }
                lastTap = now;
                sequence.Toggle();
            }
            var hit = DLWObjectWindowUi.Button(artwork, key + "Hit", "", Tap, hitMin, hitMax);
            hit.image.color = Color.clear;
            hit.transition = Selectable.Transition.None;
            hit.transform.SetSiblingIndex(1);
            if (key == "AsyaCollector")
            {
                // Boarding is temporarily unavailable while the collector quest is reworked.
                // Keep the hotspot responsive so a tap gives visible refusal feedback.
                var denied = hit.gameObject.AddComponent<DLWWarmSeamInteractionFeedback>();
                denied.Configure(hit.image, null, null, focus, null, null, bubbles.gameObject,
                    artwork.parent?.parent, () => false, null, requiresAvailability: true, questFeedback: false);
                denied.BindClick(hit, Tap);
                balloon.interactable = false;
            }
            if (key == "Conversation")
            {
                var markers = balloon.gameObject.AddComponent<DLWQuestTabIndicators>();
                markers.Configure(balloon, questAvailable, questActive, false, true);
                int slot = 0;
                foreach (string markerName in new[] { "ActiveQuestRight", "AvailableQuestRight" })
                {
                    var marker = balloon.transform.Find(markerName) as RectTransform;
                    if (marker == null) continue;
                    marker.anchorMin = marker.anchorMax = new Vector2(1f, .5f);
                    marker.pivot = new Vector2(1f, .5f);
                    marker.sizeDelta = new Vector2(48f, 64f);
                    marker.anchoredPosition = new Vector2(-24f - slot++ * 56f, 0f);
                }
                var pulse = new GameObject("ConversationQuestPulse", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                pulse.transform.SetParent(artwork, false);
                DLWMarketUi.SetAnchors(pulse.rectTransform, Vector2.zero, Vector2.one);
                pulse.sprite = focus.sprite;
                pulse.raycastTarget = false;
                pulse.gameObject.SetActive(false);
                var feedback = hit.gameObject.AddComponent<DLWWarmSeamInteractionFeedback>();
                feedback.Configure(hit.image, null, null, focus, pulse, null, bubbles.gameObject,
                    artwork.parent?.parent, null, questFocus, requiresAvailability: false, questFeedback: true);
                if (secondContact != null)
                {
                    var choices = new GameObject("ContactNames", typeof(RectTransform)).GetComponent<RectTransform>();
                    choices.SetParent(actionGroup, false);
                    DLWMarketUi.SetAnchors(choices, Vector2.zero, Vector2.one);
                    var asya = UnityEngine.Object.Instantiate(balloon, choices);
                    asya.name = "AsyaContact";
                    ClearClonedMarkers(asya);
                    asya.GetComponentInChildren<TMP_Text>().text = GameLocalization.Text("dlw.slums.ui.asya");
                    asya.GetComponent<DLWCopperTowerPlaqueFit>().Configure(asya);
                    asya.onClick.RemoveAllListeners();
                    asya.onClick.AddListener(() => { bubbles.gameObject.SetActive(false); action?.Invoke(); });
                    asya.GetComponent<DLWQuestTabIndicators>().Configure(asya, questAvailable, questActive, false, true);
                    var miran = UnityEngine.Object.Instantiate(balloon, choices);
                    miran.name = "MiranContact";
                    ClearClonedMarkers(miran);
                    miran.GetComponentInChildren<TMP_Text>().text = GameLocalization.Text("dlw.slums.miran.name");
                    miran.GetComponent<DLWCopperTowerPlaqueFit>().Configure(miran);
                    miran.image.rectTransform.anchoredPosition = new Vector2(0f, -132f);
                    miran.GetComponent<DLWQuestTabIndicators>().Configure(miran, () => false, () => false, false, true);
                    miran.onClick.RemoveAllListeners();
                    miran.onClick.AddListener(() =>
                    {
                        if (!DLWMiranVisitRuntime.IsAtStation("SlumsHive03")) return;
                        bubbles.gameObject.SetActive(false); secondContact.Invoke();
                    });
                    choices.gameObject.AddComponent<DLWMiranContactPresence>().Configure(miran,
                        () => artwork.parent?.parent?.Find("MiranMentorWindow"));
                    choices.gameObject.SetActive(false);
                    balloon.onClick.RemoveAllListeners();
                    balloon.onClick.AddListener(() => { balloon.gameObject.SetActive(false); choices.gameObject.SetActive(true); });
                    actionGroup.gameObject.AddComponent<DLWCopperTowerContactReset>().Configure(balloon.gameObject, choices.gameObject);
                }
            }
            if (key == "Work")
            {
                var notice = new GameObject("WorkNoticeContour", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                notice.transform.SetParent(artwork, false);
                DLWMarketUi.SetAnchors(notice.rectTransform, Vector2.zero, Vector2.one);
                notice.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/dlw_copper_tower_work_notice_v1");
                notice.raycastTarget = false;
                var signal = notice.gameObject.AddComponent<DLWCopperTowerWorkNotice>();
                signal.Configure(notice, bubbles.gameObject, workAvailable);
            }
            return hit;
        }

        private static void ClearClonedMarkers(Button button)
        {
            foreach (string name in new[] { "ActiveQuestRight", "AvailableQuestRight" })
            {
                var child = button.transform.Find(name);
                if (child == null) continue;
                child.name = "Retired" + name;
                child.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
        }
    }

    [DefaultExecutionOrder(1000)]
    internal sealed class DLWCopperTowerPlaqueFit : MonoBehaviour
    {
        private Button button;
        private TMP_Text caption;
        internal void Configure(Button value)
        {
            button = value;
            caption = value.GetComponentInChildren<TMP_Text>(true);
        }
        private void LateUpdate()
        {
            if (button == null || caption == null) return;
            int count = 0;
            foreach (string name in new[] { "ActiveQuestRight", "AvailableQuestRight", "WorkAvailableRight", "ActiveWorkRight" })
            {
                var marker = button.transform.Find(name) as RectTransform;
                if (marker == null || !marker.gameObject.activeSelf) continue;
                marker.anchorMin = marker.anchorMax = new Vector2(1f, .5f);
                marker.pivot = new Vector2(1f, .5f);
                marker.sizeDelta = new Vector2(48f, 64f);
                marker.anchoredPosition = new Vector2(-24f - count++ * 56f, 0f);
            }
            float right = count == 0 ? 34f : 32f + count * 56f;
            caption.margin = new Vector4(34f, 12f, right, 12f);
            caption.alignment = TextAlignmentOptions.Center;
            float width = Mathf.Clamp(Mathf.Ceil(caption.GetPreferredValues(caption.text, Mathf.Infinity, Mathf.Infinity).x) + 34f + right, 180f, 720f);
            float height = Mathf.Max(112f, caption.GetPreferredValues(caption.text, width - 34f - right, Mathf.Infinity).y + 32f);
            button.image.rectTransform.sizeDelta = new Vector2(width, height);
        }
    }

    internal sealed class DLWCopperTowerContactReset : MonoBehaviour
    {
        private GameObject summary, choices;
        internal void Configure(GameObject first, GameObject names) { summary = first; choices = names; }
        private void OnDisable()
        {
            if (summary != null) summary.SetActive(true);
            if (choices != null) choices.SetActive(false);
        }
    }

    internal sealed class DLWCopperTowerWorkNotice : MonoBehaviour
    {
        private Graphic contour;
        private Color tint;
        private GameObject actions;
        private Func<bool> available;
        private float elapsed;
        internal void Configure(Graphic image, GameObject bubbles, Func<bool> predicate)
        {
            contour = image; actions = bubbles; available = predicate;
            tint = image.color;
            contour.enabled = false;
        }
        private void Update()
        {
            if (contour == null) return;
            if (available?.Invoke() != true || (actions != null && actions.activeInHierarchy))
            {
                elapsed = 0f; contour.enabled = false; return;
            }
            elapsed += Time.unscaledDeltaTime;
            float phase = elapsed % 6f;
            float alpha = phase < 1.6f ? Mathf.Sin(Mathf.PI * phase / 1.6f) * .85f : 0f;
            contour.enabled = alpha > .01f;
            contour.color = new Color(tint.r, tint.g, tint.b, alpha * tint.a);
        }
    }
}
