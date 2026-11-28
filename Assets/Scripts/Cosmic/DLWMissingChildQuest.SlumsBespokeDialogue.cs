using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWMissingChildQuest
    {
        // Keeps one-off quest exchanges on the same fullscreen dialogue surface as
        // ordinary Sector 34 NPC talks. The supplied controls retain their names:
        // coroutine callbacks still own their text and button state.
        private void ApplySlumsBespokeDialogue(RectTransform panel, RectTransform avatar, TMP_Text speaker,
            TMP_Text body, params Button[] choices)
        {
            if (panel == null || avatar == null || speaker == null || body == null) return;

            var content = new GameObject("SlumsBespokeDialogueContent", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(panel, false);
            DLWMarketUi.SetAnchors(content, new Vector2(.02f, .025f), new Vector2(.98f, .865f));

            var portraitArea = new GameObject("PortraitArea", typeof(RectTransform)).GetComponent<RectTransform>();
            portraitArea.SetParent(content, false);
            DLWMarketUi.Stretch(portraitArea, Vector2.zero, Vector2.zero);
            avatar.SetParent(portraitArea, false);
            var fit = avatar.GetComponent<AspectRatioFitter>() ?? avatar.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 1f;

            var reading = new GameObject("DialogueReadingArea", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect))
                .GetComponent<RectTransform>();
            reading.SetParent(content, false);
            var readingImage = reading.GetComponent<Image>();
            readingImage.color = Color.clear;
            readingImage.raycastTarget = true;
            var scroll = reading.GetComponent<ScrollRect>();
            scroll.viewport = reading;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            body.rectTransform.SetParent(reading, false);
            body.rectTransform.anchorMin = new Vector2(0f, 1f);
            body.rectTransform.anchorMax = new Vector2(1f, 1f);
            body.rectTransform.pivot = new Vector2(.5f, 1f);
            body.rectTransform.anchoredPosition = Vector2.zero;
            body.rectTransform.sizeDelta = Vector2.zero;
            body.enableAutoSizing = false;
            body.textWrappingMode = TextWrappingModes.Normal;
            body.overflowMode = TextOverflowModes.Overflow;
            var fitter = body.GetComponent<ContentSizeFitter>() ?? body.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = body.rectTransform;

            var role = DLWObjectWindowUi.Label(content, "BespokeRole", string.Empty, 28f, Vector2.zero, Vector2.one);
            role.gameObject.SetActive(false);
            DLWStationNpcDialogueTemplate.Apply(content, portraitArea, speaker, role, body, choices);
        }

        // Template.Apply reparents controls into the standard cards, so legacy
        // quest callbacks must search descendants instead of direct children.
        private static Transform FindSlumsBespokeDialogueElement(RectTransform panel, string name)
        {
            if (panel == null) return null;
            foreach (Transform item in panel.GetComponentsInChildren<Transform>(true))
                if (item.name == name) return item;
            return null;
        }
    }
}
