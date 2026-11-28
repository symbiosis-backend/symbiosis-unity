using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// Visual-only feedback for the Warm Seam lobby hotspots. Availability is queried
    /// at click time; this component never changes quest state or station actions.
    /// </summary>
    internal sealed class DLWWarmSeamInteractionFeedback : MonoBehaviour
    {
        private static readonly Color LockedRed = new Color(.82f, .12f, .10f, 1f);
        private static readonly Color QuestYellow = new Color(1f, .76f, .18f, 1f);
        private static Sprite hollowRingSprite;
        private static readonly string[] QuestMarkerNames =
            { "ActiveQuestRight", "AvailableQuestRight", "ActiveQuestLeft", "AvailableQuestLeft" };
        private static readonly string[] ActiveQuestMarkerNames = { "ActiveQuestRight", "ActiveQuestLeft" };

        [SerializeField] private Image buttonSurface;
        [SerializeField] private Image normalGlyph;
        [SerializeField] private Image lockedGlyph;
        [SerializeField] private Image focus;
        [SerializeField] private Image questPulse;
        [SerializeField] private Image questRing;
        [SerializeField] private Image nameplateAvailable;
        [SerializeField] private Image nameplateActive;
        internal void SetNameplateMarkers(Image availableMarker, Image activeMarker)
        { nameplateAvailable=availableMarker; nameplateActive=activeMarker; }
        [SerializeField] private Outline surfaceOutline;
        [SerializeField] private GameObject bubbles;
        [SerializeField] private Transform interactionRoot;
        [SerializeField] private Transform stationRoot;
        private Func<bool> available;
        private Func<bool> questAvailable;
        [SerializeField] private bool requireAvailability;
        [SerializeField] private bool allowQuestFeedback;
        private Coroutine deniedFeedback;
        [SerializeField] private Color surfaceColor;
        [SerializeField] private Color focusColor;
        [SerializeField] private Color outlineColor;
        [SerializeField] private Vector2 outlineDistance;
        [SerializeField] private bool focusActive;

        internal void Configure(Image surface, Image glyph, Image lockGlyph, Image focusImage,
            Image pulseImage, Image ring, GameObject bubbleRoot, Transform station,
            Func<bool> availability, Func<bool> questAvailability, bool requiresAvailability,
            bool questFeedback)
        {
            buttonSurface = surface;
            normalGlyph = glyph;
            lockedGlyph = lockGlyph;
            focus = focusImage;
            questPulse = pulseImage;
            questRing = ring;
            surfaceOutline = buttonSurface != null ? buttonSurface.GetComponent<Outline>() : null;
            bubbles = bubbleRoot;
            interactionRoot = bubbleRoot != null ? bubbleRoot.transform.parent : null;
            stationRoot = station;
            available = availability;
            questAvailable = questAvailability;
            requireAvailability = requiresAvailability;
            allowQuestFeedback = questFeedback;
            surfaceColor = buttonSurface != null ? buttonSurface.color : Color.white;
            focusColor = focus != null ? focus.color : Color.white;
            outlineColor = surfaceOutline != null ? surfaceOutline.effectColor : Color.clear;
            outlineDistance = surfaceOutline != null ? surfaceOutline.effectDistance : Vector2.zero;
            focusActive = focus != null && focus.gameObject.activeSelf;
            RestoreDeniedVisuals();
        }

        internal void BindClick(Button button, UnityAction action)
        {
            if (button == null) return;
            button.onClick.RemoveAllListeners();
            DLWStationClickSound.Bind(button);
            button.onClick.AddListener(() => TryInvoke(action));
        }

        internal void TryInvoke(UnityAction action)
        {
            if (deniedFeedback != null) return;
            bool unlocked = !requireAvailability || (available != null && available());
            if (unlocked)
            {
                action?.Invoke();
                return;
            }

            if (bubbles != null) bubbles.SetActive(false);
            deniedFeedback = StartCoroutine(ShowDeniedFeedback());
        }

        private void Update()
        {
            bool quest = allowQuestFeedback &&
                ((questAvailable != null && questAvailable()) || HasVisibleQuestMarker());
            bool activeQuest = false;
            foreach (string markerName in ActiveQuestMarkerNames)
            {
                Transform marker=transform.Find(markerName);
                activeQuest |= marker != null && marker.gameObject.activeInHierarchy;
            }
            if(nameplateActive != null) nameplateActive.gameObject.SetActive(quest && activeQuest);
            if(nameplateAvailable != null) nameplateAvailable.gameObject.SetActive(quest && !activeQuest);
            if (questRing != null)
            {
                questRing.gameObject.SetActive(quest && deniedFeedback == null);
                if (quest && deniedFeedback == null)
                    questRing.rectTransform.Rotate(0f,0f,-65f * Time.unscaledDeltaTime);
            }
            if (questPulse == null || deniedFeedback != null) return;

            bool bubbleOpen = IsAnyBubbleOpen();
            bool dialogueOpen = false;
            if (stationRoot != null)
            {
                Transform dialogue = stationRoot.Find("StationContactWindow");
                dialogueOpen = dialogue != null && dialogue.gameObject.activeInHierarchy;
            }

            bool pulse = quest && !bubbleOpen && !dialogueOpen;
            if (questPulse.gameObject.activeSelf != pulse)
                questPulse.gameObject.SetActive(pulse);
            if (pulse)
            {
                float wave = .5f + .5f * Mathf.Sin(Time.unscaledTime * 2.2f);
                questPulse.color = gameObject.name.StartsWith("HiveService",StringComparison.Ordinal)
                    ? new Color(.30f,1f,.48f,Mathf.Pow(wave,4f)*.95f)
                    : new Color(1f, .86f, .38f, Mathf.Lerp(.22f, .52f, wave));
            }
        }

        private bool HasVisibleQuestMarker()
        {
            if (GetComponent<DLWQuestTabIndicators>() == null) return false;
            for (int i = 0; i < QuestMarkerNames.Length; i++)
            {
                Transform marker = transform.Find(QuestMarkerNames[i]);
                if (marker != null && marker.gameObject.activeInHierarchy) return true;
            }
            return false;
        }

        private bool IsAnyBubbleOpen()
        {
            if (interactionRoot == null)
                return bubbles != null && bubbles.activeInHierarchy;
            for (int i = 0; i < interactionRoot.childCount; i++)
            {
                Transform child = interactionRoot.GetChild(i);
                if (child.gameObject.activeInHierarchy &&
                    child.name.EndsWith("Bubbles", StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        private IEnumerator ShowDeniedFeedback()
        {
            if (questPulse != null) questPulse.gameObject.SetActive(false);
            if (normalGlyph != null) normalGlyph.gameObject.SetActive(false);
            if (lockedGlyph != null) lockedGlyph.gameObject.SetActive(true);
            if (questRing != null) questRing.gameObject.SetActive(false);
            if (buttonSurface != null) buttonSurface.color = surfaceColor;
            if (surfaceOutline != null)
            {
                surfaceOutline.effectColor = LockedRed;
                surfaceOutline.effectDistance = new Vector2(2f,-2f);
            }
            if (focus != null)
            {
                focus.color = new Color(1f, .12f, .10f, .92f);
                for (int phase = 0; phase < 4; phase++)
                {
                    focus.gameObject.SetActive((phase & 1) == 0);
                    yield return new WaitForSecondsRealtime(.25f);
                }
            }
            else
            {
                yield return new WaitForSecondsRealtime(1f);
            }
            RestoreDeniedVisuals();
            deniedFeedback = null;
        }

        private void OnDisable()
        {
            if (deniedFeedback != null)
            {
                StopCoroutine(deniedFeedback);
                deniedFeedback = null;
            }
            RestoreDeniedVisuals();
            if (questRing != null) questRing.gameObject.SetActive(false);
            if (questPulse != null) questPulse.gameObject.SetActive(false);
        }

        private void RestoreDeniedVisuals()
        {
            if (buttonSurface != null) buttonSurface.color = surfaceColor;
            if (surfaceOutline != null)
            {
                surfaceOutline.effectColor = outlineColor;
                surfaceOutline.effectDistance = outlineDistance;
            }
            if (normalGlyph != null) normalGlyph.gameObject.SetActive(true);
            if (lockedGlyph != null) lockedGlyph.gameObject.SetActive(false);
            if (focus != null)
            {
                focus.color = focusColor;
                focus.gameObject.SetActive(focusActive);
            }
            if (questPulse != null) questPulse.gameObject.SetActive(false);
        }

        internal static Image CreateQuestRing(RectTransform parent)
        {
            Image ring = new GameObject("QuestAvailabilityRing", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            ring.transform.SetParent(parent, false);
            ring.rectTransform.anchorMin = Vector2.zero;
            ring.rectTransform.anchorMax = Vector2.one;
            ring.rectTransform.offsetMin = new Vector2(-9f, -9f);
            ring.rectTransform.offsetMax = new Vector2(9f, 9f);
            ring.color = QuestYellow;
            ring.raycastTarget = false;
            if (hollowRingSprite == null)
            {
                const int size = 128;
                var texture = new Texture2D(size,size,TextureFormat.RGBA32,false);
                texture.name = "WarmSeamHollowQuestRing";
                texture.hideFlags = HideFlags.HideAndDontSave;
                texture.wrapMode = TextureWrapMode.Clamp;
                var pixels = new Color[size*size];
                for (int y=0;y<size;y++) for (int x=0;x<size;x++)
                {
                    Vector2 offset = new Vector2(x+.5f-size*.5f,y+.5f-size*.5f);
                    float radius = offset.magnitude;
                    // A thick, open arc makes rotation visible without rotating
                    // or tinting the character glyph underneath it.
                    float angle = Mathf.Atan2(offset.y,offset.x)*Mathf.Rad2Deg;
                    float gap = Mathf.Clamp01((Mathf.Abs(angle)-15f)/2f);
                    float alpha = Mathf.Clamp01(62f-radius)*Mathf.Clamp01(radius-54f)*gap;
                    pixels[y*size+x] = new Color(1f,1f,1f,alpha);
                }
                texture.SetPixels(pixels); texture.Apply(false,true);
                hollowRingSprite = Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100f);
                hollowRingSprite.hideFlags = HideFlags.HideAndDontSave;
            }
            ring.sprite = hollowRingSprite;
            ring.type = Image.Type.Simple;
            ring.preserveAspect = true;
            // Keep the ring above the legacy GlassSurface, but below glyphs created next.
            ring.transform.SetAsLastSibling();
            ring.gameObject.SetActive(false);
            return ring;
        }
    }
}
