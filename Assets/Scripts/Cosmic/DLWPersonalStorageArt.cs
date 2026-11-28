using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Background layer for the personal-home storage grids. Item slots and gestures remain in DLWMissingChildQuest.
    internal static class DLWPersonalStorageArt
    {
        internal const string Resource = "DynastyLegacy/UI/dlw_personal_storage_interior_v71";

        internal static RectTransform Build(RectTransform panel)
        {
            Sprite sprite = DLWHomeContentSprites.Load(Resource);
            if (sprite == null) return null;

            var viewport = new GameObject("PersonalStorageViewport", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            viewport.SetParent(panel, false);
            DLWMarketUi.SetAnchors(viewport, Vector2.zero, Vector2.one);
            viewport.offsetMin = new Vector2(4f, 4f);
            viewport.offsetMax = new Vector2(-4f, -4f);
            viewport.SetAsFirstSibling();
            var clip = viewport.GetComponent<Image>();
            clip.color = Color.white;
            clip.raycastTarget = false;
            DLWPhoneHudStyle.Round(clip, 30f, Color.clear);
            if (clip.GetComponent<Outline>() is Outline outline) outline.enabled = false;
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            DLWSlumsInteriorPresentation.Fullscreen(panel, viewport);

            var art = new GameObject("PersonalStorageArt", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            art.transform.SetParent(viewport, false);
            DLWMarketUi.SetAnchors(art.rectTransform, Vector2.zero, Vector2.one);
            art.sprite = sprite;
            art.color = Color.white;
            art.raycastTarget = false;
            var fit = art.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = sprite.rect.width / sprite.rect.height;

            // The background never captures a drag or click. Existing grids and station controls remain above it.
            foreach (string header in new[] { "Title", "BackBounds", "CloseBounds", "MinimizeBounds", "Status" })
                panel.Find(header)?.SetAsLastSibling();
            return art.rectTransform;
        }
    }
}
