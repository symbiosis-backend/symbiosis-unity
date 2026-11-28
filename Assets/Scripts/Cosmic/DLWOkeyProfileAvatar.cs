using MahjongGame;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>Account-profile avatar renderer for Okey seats; deliberately never resolves character portraits.</summary>
    internal static class DLWOkeyProfileAvatar
    {
        private const string RootName = "OkeyProfileAvatar";
        private static readonly Color Gold = new Color(0.91f, 0.69f, 0.28f, 1f);
        private static readonly Color ActiveGreen = new Color(0.25f, 0.93f, 0.62f, 1f);

        internal static Sprite Local() => ProfileService.I != null ? ProfileAvatarResources.GetDisplaySprite(ProfileService.I.Current) : null;

        internal static Sprite BuiltIn(int avatarId, string gender)
        {
            PlayerGender value = string.Equals(gender, "female", System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(gender, "f", System.StringComparison.OrdinalIgnoreCase) ? PlayerGender.Female : PlayerGender.Male;
            return ProfileAvatarResources.GetSprite(value, avatarId);
        }

        internal static void Draw(RectTransform parent, Sprite sprite, bool active)
        {
            if (parent == null) return;
            Transform existing = parent.Find(RootName);
            RectTransform root;
            if (existing == null)
            {
                root = new GameObject(RootName, typeof(RectTransform)).GetComponent<RectTransform>();
                root.SetParent(parent, false);
                root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one;
                root.offsetMin = root.offsetMax = Vector2.zero;
                OkeyAvatarGraphic face = AddGraphic(root, "Face", new Vector2(0f, 0f), new Vector2(1f, 1f));
                face.ring = false;
                OkeyAvatarGraphic ring = AddGraphic(root, "Ring", new Vector2(-.08f, -.08f), new Vector2(1.08f, 1.08f));
                ring.ring = true;
                ring.ringWidth = .075f;
            }
            else root = existing as RectTransform;
            OkeyAvatarGraphic[] graphics = root.GetComponentsInChildren<OkeyAvatarGraphic>(true);
            for (int i = 0; i < graphics.Length; i++)
            {
                if (graphics[i].ring) graphics[i].color = active ? ActiveGreen : Gold;
                else { graphics[i].sprite = sprite; graphics[i].color = sprite!=null?Color.white:new Color(.04f,.09f,.075f); }
                graphics[i].SetVerticesDirty();
            }
        }

        private static OkeyAvatarGraphic AddGraphic(RectTransform parent, string name, Vector2 min, Vector2 max)
        {
            OkeyAvatarGraphic graphic = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(OkeyAvatarGraphic)).GetComponent<OkeyAvatarGraphic>();
            graphic.transform.SetParent(parent, false);
            RectTransform rect = graphic.rectTransform; rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
            graphic.raycastTarget = false; return graphic;
        }
    }

    /// <summary>48-segment UI circle preserving the source sprite's UV rect; no generated texture or character art.</summary>
    internal sealed class OkeyAvatarGraphic : MaskableGraphic
    {
        internal Sprite sprite;
        internal bool ring;
        internal float ringWidth = .075f;
        public override Texture mainTexture => sprite != null && sprite.texture != null ? sprite.texture : s_WhiteTexture;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); const int segments = 48; Rect rect = GetPixelAdjustedRect(); Vector2 center = rect.center;
            float radius = Mathf.Min(rect.width, rect.height) * .5f; Rect uv = sprite != null ? sprite.textureRect : new Rect(0, 0, 1, 1);
            if (sprite != null && sprite.texture != null)
            {
                float side = Mathf.Min(uv.width, uv.height);
                uv = new Rect((uv.x+(uv.width-side)*.5f)/sprite.texture.width,
                    (uv.y+(uv.height-side)*.5f)/sprite.texture.height,side/sprite.texture.width,side/sprite.texture.height);
            }
            if (!ring) vh.AddVert(center, color, new Vector2(uv.x + uv.width * .5f, uv.y + uv.height * .5f));
            for (int i = 0; i <= segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments; Vector2 direction = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                if (ring)
                {
                    vh.AddVert(center + direction * radius, color, Vector2.zero);
                    vh.AddVert(center + direction * radius * (1f - ringWidth), color, Vector2.zero);
                }
                else vh.AddVert(center + direction * radius, color, new Vector2(uv.x + (direction.x + 1f) * .5f * uv.width, uv.y + (direction.y + 1f) * .5f * uv.height));
            }
            for (int i = 0; i < segments; i++)
            {
                if (ring) { int a=i*2,b=a+1,c=a+2,d=a+3; vh.AddTriangle(a,c,b); vh.AddTriangle(c,d,b); }
                else vh.AddTriangle(0, i + 1, i + 2);
            }
        }
    }
}
