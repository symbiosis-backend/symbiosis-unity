using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace MahjongGame.Cosmic
{
    /// <summary>Resource-facing skin for the local Corrosion arcade game. All assets are optional fallbacks.</summary>
    internal static class DLWCorrosionArcadeArt
    {
        private const string Root = "DynastyLegacy/Arcade/CorrosionV1/";
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        internal static Sprite Load(string name)
        {
            if (Cache.TryGetValue(name, out Sprite sprite)) return sprite;
            sprite = global::DownloadedResources.Load<Sprite>(Root + name);
            Cache[name] = sprite;
            return sprite;
        }

        internal static bool Apply(Image image, string name)
        {
            if (image == null) return false;
            Sprite sprite = Load(name);
            if (sprite == null) return false;
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.color = Color.white;
            return true;
        }

        internal static void ApplyPanel(Image image, string name)
        {
            if (!Apply(image, name)) return;
            image.type = Image.Type.Sliced;
            image.preserveAspect = false;
        }

        internal static void ApplyButton(Button button)
        {
            if (button == null || !Apply(button.image, "button_normal")) return;
            Sprite pressed = Load("button_pressed");
            Sprite disabled = Load("button_disabled");
            var state = button.spriteState;
            state.highlightedSprite = button.image.sprite;
            state.pressedSprite = pressed != null ? pressed : button.image.sprite;
            state.disabledSprite = disabled != null ? disabled : button.image.sprite;
            button.spriteState = state;
            button.transition = Selectable.Transition.SpriteSwap;
            button.image.type = Image.Type.Sliced;
            button.image.preserveAspect = false;
        }
    }
}
