using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>Shared glass mount for dialogue portraits and station illustrations.</summary>
    internal static class DLWDialoguePortraitFrame
    {
        private const string BorderName = "DialogueProfileBorder";
        private const string FrameResource = "DynastyLegacy/UI/dlw_dialogue_portrait_frame_v1";
        private const string SlumsFrameResource = "DynastyLegacy/UI/dlw_slums_portrait_frame_v1";
        private const string SlumsBackdropResource = "DynastyLegacy/UI/dlw_slums_portrait_backdrop_v1";
        private static readonly Color Edge = new Color(.40f, .58f, .66f, .65f);
        private static readonly Color Cyan = new Color(.16f, .80f, .94f, .9f);
        private static readonly Color Gold = new Color(1f, .73f, .27f, .9f);

        internal static void CreateImperialForPanel(RectTransform panel, Sprite sprite)
        {
            var area = new GameObject("PortraitArea", typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(panel, false);
            DLWMarketUi.SetAnchors(area, new Vector2(.04f,.20f), new Vector2(.32f,.82f));
            var avatar = new GameObject("Portrait", typeof(RectTransform), typeof(AspectRatioFitter))
                .GetComponent<RectTransform>();
            avatar.SetParent(area, false);
            var fit = avatar.GetComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 1f;
            DLWImperialNpcProfileView.CreateSquadronBackground(avatar);
            var image = new GameObject("PictureWindow", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(avatar, false);
            DLWMarketUi.Stretch(image.rectTransform, Vector2.zero, Vector2.zero);
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            DLWImperialNpcProfileView.CreateImperialFrame(avatar);
        }

        // Call after constructing portrait/background layers, omitting any catalogue
        // frame. Square layout and the existing picture mask are retained.
        internal static void Decorate(RectTransform avatarRoot, bool forceSlums = false)
        {
            if (avatarRoot == null || avatarRoot.Find(BorderName) != null) return;
            bool spyGuild = !forceSlums && DLWPhoneHudStyle.IsSpyGuildWindow(avatarRoot);
            bool thievesGuild = !forceSlums && DLWPhoneHudStyle.IsThievesGuildWindow(avatarRoot);
            bool slums = forceSlums || avatarRoot.gameObject.scene.name == "DLW_ShadowsQuarter";
            Sprite slumsFrame = slums ? global::DownloadedResources.Load<Sprite>(SlumsFrameResource) : null;
            Sprite guildFrame = thievesGuild ? global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/dlw_thieves_guild_portrait_frame_v1") :
                spyGuild ? global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/dlw_spy_guild_portrait_frame_v1") : null;
            Sprite sprite = guildFrame ?? slumsFrame ?? global::DownloadedResources.Load<Sprite>(FrameResource);
            float inset = guildFrame != null ? (thievesGuild ? .078f : .084f) :
                slumsFrame != null ? .083f : .145f;
            var minimum = new Vector2(inset, inset);
            var maximum = Vector2.one - minimum;
            var picture = avatarRoot.Find("PictureWindow") as RectTransform;
            if (picture != null)
            {
                if (guildFrame != null || slumsFrame != null) picture.pivot = new Vector2(.5f, 0f);
                picture.anchorMin = minimum;
                picture.anchorMax = maximum;
                picture.offsetMin = picture.offsetMax = Vector2.zero;
            }
            Image backing = Image(avatarRoot, "DialogueProfileGlass", minimum, maximum,
                Vector2.zero, Vector2.zero, new Color(.025f, .045f, .065f, 1f));
            Sprite backdrop = thievesGuild ? global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/dlw_thieves_guild_portrait_backdrop_v1") :
                spyGuild ? global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/dlw_spy_guild_portrait_backdrop_v1") :
                slums ? global::DownloadedResources.Load<Sprite>(SlumsBackdropResource) : null;
            if (backdrop != null)
            {
                backing.sprite = backdrop;
                backing.color = Color.white;
                backing.preserveAspect = true;
            }
            else DLWPhoneHudStyle.ApplyGlass(backing);
            backing.transform.SetAsFirstSibling();
            if (sprite != null)
            {
                Image overlay = Image(avatarRoot, BorderName, Vector2.zero, Vector2.one,
                    Vector2.zero, Vector2.zero, Color.white);
                overlay.sprite = sprite;
                overlay.preserveAspect = true;
                return;
            }
            DecorateSurface(avatarRoot);
        }

        // A transparent perimeter also works on wide station artwork without masking
        // the illustration, text, controls, or changing their existing raycast behavior.
        internal static void DecorateStationSurface(RectTransform surface)
        {
            if (surface == null || surface.Find(BorderName) != null) return;
            Sprite sprite = global::DownloadedResources.Load<Sprite>(FrameResource);
            if (sprite == null) { DecorateSurface(surface); return; }
            Image overlay = Image(surface, BorderName, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, Color.white);
            overlay.sprite = sprite;
            overlay.type = UnityEngine.UI.Image.Type.Sliced;
            overlay.fillCenter = false;
            overlay.pixelsPerUnitMultiplier = 8f;
        }

        internal static void DecorateSurface(RectTransform surface)
        {
            if (surface == null || surface.Find(BorderName) != null) return;
            var border = new GameObject(BorderName, typeof(RectTransform));
            border.layer = surface.gameObject.layer;
            var rect = (RectTransform)border.transform;
            rect.SetParent(surface, false);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(5f, 5f); rect.offsetMax = new Vector2(-5f, -5f);

            Image(rect, "TopEdge", new Vector2(0, 1), Vector2.one,
                new Vector2(8, -1), new Vector2(-8, 0), Edge);
            Image(rect, "BottomEdge", Vector2.zero, new Vector2(1, 0),
                new Vector2(8, 0), new Vector2(-8, 1), Edge);
            Image(rect, "LeftEdge", Vector2.zero, new Vector2(0, 1),
                new Vector2(0, 8), new Vector2(1, -8), Edge);
            Image(rect, "RightEdge", new Vector2(1, 0), Vector2.one,
                new Vector2(-1, 8), new Vector2(0, -8), Edge);
            Image(rect, "CyanCornerTop", new Vector2(0, 1), new Vector2(.14f, 1),
                new Vector2(0, -2), Vector2.zero, Cyan);
            Image(rect, "CyanCornerSide", new Vector2(0, .86f), new Vector2(0, 1),
                Vector2.zero, new Vector2(2, 0), Cyan);
            Image(rect, "GoldCornerBottom", new Vector2(.86f, 0), new Vector2(1, 0),
                Vector2.zero, new Vector2(0, 2), Gold);
            Image(rect, "GoldCornerSide", new Vector2(1, 0), new Vector2(1, .14f),
                new Vector2(-2, 0), Vector2.zero, Gold);
        }

        private static Image Image(RectTransform parent, string name, Vector2 min, Vector2 max,
            Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            Image image = go.GetComponent<Image>();
            image.color = color; image.raycastTarget = false;
            image.rectTransform.anchorMin = min; image.rectTransform.anchorMax = max;
            image.rectTransform.offsetMin = offsetMin; image.rectTransform.offsetMax = offsetMax;
            return image;
        }
    }
}
