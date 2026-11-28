using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

using System;

namespace MahjongGame.Cosmic
{
    // Presentation only. Docking, section callbacks and markers remain with MissingChildQuest.
    internal static class DLWWarmSeamLobbyArt
    {
        private static Sprite staffGlyph;
        private static Sprite lockGlyph;

        internal const string Resource = "DynastyLegacy/dlw_warm_seam_lobby_interior_v101";

        internal static RectTransform Build(RectTransform station)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(Resource);
            if (sprite == null) return null; // Keep the ordinary station cards if import is missing.
            var viewport = new GameObject("WarmSeamLobbyViewport", typeof(RectTransform), typeof(Image))
                .GetComponent<RectTransform>();
            viewport.SetParent(station, false);
            DLWMarketUi.SetAnchors(viewport, Vector2.zero, Vector2.one);
            viewport.offsetMin = new Vector2(27f, 27f);
            viewport.offsetMax = new Vector2(-27f, -27f);
            // Match the tavern's full-window, rounded art surface; keep header controls above it.
            // StationBackdrop has already shifted GlassSurface away from index zero.
            // Place above all existing shell surfaces, then restore the header above the art.
            viewport.SetAsLastSibling();
            foreach (string header in new[] { "Title", "CloseBounds", "MinimizeBounds" })
                station.Find(header)?.SetAsLastSibling();
            var clip = viewport.GetComponent<Image>();
            clip.raycastTarget = false;
            DLWPhoneHudStyle.Round(clip, 30f, Color.clear);
            if (clip.GetComponent<Outline>() is Outline outline) outline.enabled = false;
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            DLWSlumsInteriorPresentation.Fullscreen(station, viewport);
            DLWStationEntranceTitle.Attach(station);
            var image = new GameObject("WarmSeamLobbyArt", typeof(RectTransform), typeof(Image))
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

        internal static Button Card(RectTransform artwork, string name, string title, string icon,
            UnityAction action, Func<bool> available = null, Func<bool> questAvailable = null)
        {
            Vector2 spot, hitMin, hitMax, bubbleCenter;
            string glyphResource, focusResource;
            switch (name)
            {
                case "Conversation":
                    spot = new Vector2(.195f, .385f);
                    hitMin = new Vector2(.015f, .29f); hitMax = new Vector2(.40f, .61f);
                    bubbleCenter = new Vector2(.32f, .50f);
                    glyphResource = "DynastyLegacy/UI/dlw_tavern_staff_polished_v1";
                    focusResource = "counter";
                    break;
                case "HiveService":
                    spot = new Vector2(.50f, .565f);
                    hitMin = new Vector2(.468f, .485f); hitMax = new Vector2(.534f, .645f);
                    bubbleCenter = new Vector2(.615f, .68f);
                    glyphResource = "DynastyLegacy/UI/StationPolished/dlw_station_house_v1";
                    focusResource = "door";
                    break;
                default:
                    spot = new Vector2(.895f, .625f);
                    hitMin = new Vector2(.826f, .51f); hitMax = new Vector2(.968f, .74f);
                    bubbleCenter = new Vector2(.785f, .79f);
                    glyphResource = "DynastyLegacy/UI/dlw_tavern_menu_workprofessions_v1";
                    focusResource = "board_right";
                    break;
            }
            var focus = new GameObject(name + "Focus", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            focus.transform.SetParent(artwork, false);
            DLWMarketUi.SetAnchors(focus.rectTransform, Vector2.zero, Vector2.one);
            focus.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_warm_seam_lobby_focus_" + focusResource +
                (name == "Conversation" ? "_v2" : "_v1"));
            focus.raycastTarget = false;
            focus.gameObject.SetActive(false);
            var questPulse = new GameObject(name + "QuestPulse", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            questPulse.transform.SetParent(artwork, false);
            DLWMarketUi.SetAnchors(questPulse.rectTransform, Vector2.zero, Vector2.one);
            questPulse.sprite = focus.sprite;
            questPulse.raycastTarget = false;
            questPulse.gameObject.SetActive(false);
            var bubbles = new GameObject(name + "Bubbles", typeof(RectTransform)).GetComponent<RectTransform>();
            bubbles.SetParent(artwork, false);
            DLWMarketUi.SetAnchors(bubbles, Vector2.zero, Vector2.one);
            bubbles.gameObject.SetActive(false);
            var sequence = bubbles.gameObject.AddComponent<DLWInteractionBubbleSequence>();
            sequence.SelectionHighlight = focus.gameObject;
            var connector = new GameObject(name + "Connector", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(DLWWarmSeamInteractionConnector))
                .GetComponent<DLWWarmSeamInteractionConnector>();
            connector.transform.SetParent(bubbles, false);
            DLWMarketUi.SetAnchors(connector.rectTransform, Vector2.zero, Vector2.one);
            connector.raycastTarget = false;
            connector.transform.SetAsFirstSibling();
            var balloon = DLWObjectWindowUi.Button(bubbles, name + "Action", title,
                null, bubbleCenter - new Vector2(.11f, .045f),
                bubbleCenter + new Vector2(.11f, .045f));
            DLWRadaMobileDialogue.StyleButton(balloon);
            if (balloon.GetComponentInChildren<TMP_Text>() is TMP_Text caption)
            {
                DLWAccountMenuStyle.Text(caption, 32f, DLWAccountMenuStyle.Ivory);
                caption.fontSize = 32f;
                caption.enableAutoSizing = true;
                caption.fontSizeMin = 22f;
                caption.fontSizeMax = 32f;
                caption.textWrappingMode = TextWrappingModes.NoWrap;
                caption.margin = new Vector4(32f, 12f, 32f, 12f);
                DLWMarketUi.SetAnchors(caption.rectTransform, Vector2.zero, Vector2.one);
                var bounds = balloon.image.rectTransform;
                bounds.anchorMin = bounds.anchorMax = bubbleCenter;
                bounds.anchoredPosition = Vector2.zero;
                if (name == "Conversation")
                {
                    // Half the former 64pt/2x balloon; measure the final text with its actual font.
                    balloon.image.overrideSprite=null;
                    balloon.image.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SlumsQuestJournalV01/button");
                    balloon.image.type=Image.Type.Sliced;balloon.image.preserveAspect=false;
                    balloon.image.color=Color.white;
                    caption.fontSize = 44f; caption.enableAutoSizing = false;
                    caption.textWrappingMode = TextWrappingModes.Normal;
                    caption.margin = new Vector4(24f,12f,52f,12f);
                    var adaptive=balloon.gameObject.AddComponent<DLWWarmSeamBalloonFit>();
                    adaptive.Caption=caption;adaptive.Bounds=bounds;adaptive.Artwork=artwork;
                    adaptive.Resize();
                }
                else
                {
                    Vector2 textSize = caption.GetPreferredValues(title, 560f, Mathf.Infinity);
                    bounds.sizeDelta = new Vector2(Mathf.Clamp(Mathf.Ceil(textSize.x) + 64f, 260f, 560f),
                        Mathf.Clamp(Mathf.Ceil(textSize.y) + 24f, 76f, 96f));
                }
            }
            DLWRadaMobileDialogue.StyleButton(balloon);
            if (name == "Conversation") balloon.GetComponent<DLWWarmSeamBalloonFit>()?.Resize();
            else DLWSlumsInteriorPresentation.Plaque(balloon);
            sequence.Add(balloon.image.rectTransform);
            var hit = DLWObjectWindowUi.Button(artwork, name + "Hit", "", null, hitMin, hitMax);
            hit.image.color = Color.clear;
            hit.transition = Selectable.Transition.None;
            hit.transform.SetSiblingIndex(1); // Above dismiss background, below icons and action bubbles.
            var button = DLWObjectWindowUi.Button(artwork, name, "", null, Vector2.zero, Vector2.one);
            button.image.rectTransform.anchorMin = button.image.rectTransform.anchorMax = spot;
            button.image.rectTransform.anchoredPosition = Vector2.zero;
            float buttonSize = name == "Conversation" ? 104f : 72f;
            button.image.rectTransform.sizeDelta = new Vector2(buttonSize, buttonSize);
            DLWPhoneHudStyle.Round(button.image, buttonSize * .5f, new Color(.72f, .48f, .22f));
            Transform legacyGlass = button.transform.Find("GlassSurface");
            if (legacyGlass != null) legacyGlass.gameObject.SetActive(false);
            Image questRing = DLWWarmSeamInteractionFeedback.CreateQuestRing(button.image.rectTransform);
            var glyph = new GameObject("InteractionIcon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            glyph.transform.SetParent(button.transform, false);
            DLWMarketUi.SetAnchors(glyph.rectTransform, new Vector2(.15f, .15f), new Vector2(.85f, .85f));
            glyph.sprite = global::DownloadedResources.Load<Sprite>(glyphResource);
            if (name == "Conversation" && glyph.sprite != null)
            {
                // The staff PNG has large transparent margins (visible pixels x90..230/y75..250).
                // Trim only the displayed sprite; preserve the shared source asset for other windows.
                if (staffGlyph == null)
                {
                    var source = glyph.sprite;
                    staffGlyph = Sprite.Create(source.texture,
                        new Rect(source.rect.x + 82f, source.rect.y + 62f, 156f, 191f),
                        new Vector2(.5f, .5f), source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                    staffGlyph.hideFlags = HideFlags.HideAndDontSave;
                }
                glyph.sprite = staffGlyph;
                DLWMarketUi.SetAnchors(glyph.rectTransform, new Vector2(.08f, .08f), new Vector2(.92f, .92f));
            }
            glyph.preserveAspect = true;
            glyph.raycastTarget = false;
            var lockedGlyph = new GameObject("LockedIcon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            lockedGlyph.transform.SetParent(button.transform, false);
            DLWMarketUi.SetAnchors(lockedGlyph.rectTransform, new Vector2(.19f, .19f), new Vector2(.81f, .81f));
            if (lockGlyph == null)
            {
                Sprite source = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/StationPolished/dlw_station_lock_v1");
                if (source != null)
                {
                    lockGlyph = Sprite.Create(source.texture,
                        new Rect(source.rect.x + 74f, source.rect.y + 40f, 172f, 242f),
                        new Vector2(.5f,.5f), source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                    lockGlyph.hideFlags = HideFlags.HideAndDontSave;
                }
            }
            lockedGlyph.sprite = lockGlyph;
            lockedGlyph.color = Color.white;
            lockedGlyph.preserveAspect = true;
            lockedGlyph.raycastTarget = false;
            lockedGlyph.gameObject.SetActive(false);
            var feedback = button.gameObject.AddComponent<DLWWarmSeamInteractionFeedback>();
            Transform stationRoot = artwork.parent != null ? artwork.parent.parent : null;
            bool requiresAvailability = name == "Work" || name == "HiveService";
            bool questFeedback = name == "Conversation" || name == "HiveService";
            feedback.Configure(button.image, glyph, lockedGlyph, focus, questPulse, questRing,
                bubbles.gameObject, stationRoot, available, questAvailable,
                requiresAvailability, questFeedback);
            connector.Configure(button.image.rectTransform, balloon.image.rectTransform);
            UnityAction invokeAction = () =>
            {
                bubbles.gameObject.SetActive(false);
                action?.Invoke();
            };
            feedback.BindClick(button, name=="HiveService"?invokeAction:(UnityAction)sequence.Toggle);
            feedback.BindClick(hit, name=="HiveService"?invokeAction:(UnityAction)sequence.Toggle);
            feedback.BindClick(balloon, invokeAction);
            // Keep the existing feedback owner alive, but render no object badge.
            // The actual object hotspot and its visible action plaque receive input.
            foreach (Image overlay in button.GetComponentsInChildren<Image>(true)) overlay.enabled = false;
            return balloon;
        }

    }
    internal sealed class DLWWarmSeamBalloonFit : MonoBehaviour
    {
        internal TMP_Text Caption;
        internal RectTransform Bounds,Artwork;
        private string previousText;
        private float previousAvailable;
        private bool markersPlaced;
        internal void Resize()
        {
            if(Caption==null || Bounds==null || Artwork==null)return;
            float available=Mathf.Max(96f,Artwork.rect.width*.65f);
            float padding=152f;
            Caption.fontSize=56f;Caption.enableAutoSizing=false;
            Caption.margin=Vector4.zero;
            float textWidth=Mathf.Min(available-padding,Mathf.Ceil(Caption.GetPreferredValues(Caption.text).x));
            float textHeight=Mathf.Ceil(Caption.GetPreferredValues(Caption.text,textWidth,0).y);
            Caption.margin=new Vector4(24f,16f,128f,16f);
            Bounds.sizeDelta=new Vector2(Mathf.Max(110f,textWidth+padding),Mathf.Max(112f,textHeight+32f));
            foreach(string name in new[]{"ActiveQuestRight","AvailableQuestRight","ActiveQuestLeft","AvailableQuestLeft"})
            {
                if(Bounds.Find(name) is not RectTransform marker)continue;
                marker.anchorMin=marker.anchorMax=new Vector2(1,1);marker.pivot=new Vector2(.5f,.5f);
                marker.anchoredPosition=new Vector2(-48,-46);marker.sizeDelta=new Vector2(64,76);
                if(marker.GetComponent<Image>() is Image image)image.preserveAspect=true;
                markersPlaced=true;
            }
            previousText=Caption.text;previousAvailable=available;
        }
        private void LateUpdate()
        {
            if(Caption!=null && Artwork!=null && (!markersPlaced || previousText!=Caption.text ||
                !Mathf.Approximately(previousAvailable,Mathf.Max(96f,Artwork.rect.width*.65f)))) Resize();
        }
    }

}
