using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>Code-native crate portraits for the Armory catalogue; decorative and non-interactive.</summary>
    internal sealed class DLWArmoryCrateGraphic : MaskableGraphic
    {
        private int style;

        internal static DLWArmoryCrateGraphic Attach(RectTransform parent, int crateStyle)
        {
            var root = new GameObject("CratePortrait", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(DLWArmoryCrateGraphic));
            var rect = root.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var graphic = root.GetComponent<DLWArmoryCrateGraphic>();
            graphic.raycastTarget = false;
            graphic.style = Mathf.Clamp(crateStyle, 0, 2);
            graphic.SetVerticesDirty();
            return graphic;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            float unit = Mathf.Max(1f, Mathf.Min(rect.width, rect.height));
            Vector2 c = rect.center + Vector2.down * unit * .02f;
            Color dark = new Color(.055f, .085f, .09f, color.a);
            Color steel = new Color(.22f, .29f, .29f, color.a);
            Color edge = new Color(.50f, .57f, .53f, color.a);
            Color bronze = new Color(.72f, .52f, .25f, color.a);
            Color ivory = new Color(.92f, .84f, .65f, color.a);
            Color teal = new Color(.16f, .62f, .57f, color.a);

            float width = style == 0 ? .72f : style == 1 ? .78f : .84f;
            float height = style == 0 ? .48f : style == 1 ? .62f : .68f;
            Quad(vh, c, new Vector2(width, height) * unit, dark);
            Quad(vh, c + Vector2.up * height * unit * .05f,
                new Vector2(width * .92f, height * .76f) * unit, steel);
            Quad(vh, c + Vector2.up * height * unit * .46f,
                new Vector2(width * 1.04f, .12f) * unit, edge);
            Quad(vh, c + Vector2.down * height * unit * .43f,
                new Vector2(width * .94f, .08f) * unit, edge);
            // Inset armour, hinges and paired fasteners read at catalogue size.
            for(int side=-1;side<=1;side+=2)
            {
                Vector2 plate=c+new Vector2(side*width*.29f,-height*.02f)*unit;
                Quad(vh,plate,new Vector2(width*.22f,height*.52f)*unit,dark);
                Quad(vh,plate+Vector2.up*height*.02f*unit,new Vector2(width*.19f,height*.44f)*unit,Color.Lerp(dark,steel,.78f));
                for(int row=-1;row<=1;row+=2)
                    Ring(vh,c+new Vector2(side*width*.40f,row*height*.29f)*unit,.012f*unit,.004f*unit,8,edge);
                Quad(vh,c+new Vector2(side*width*.32f,height*.39f)*unit,new Vector2(.08f,.045f)*unit,dark);
                for(int vent=0;vent<3;vent++)
                    Quad(vh,plate+new Vector2(0,(-.08f+vent*.045f))*unit,new Vector2(width*.13f,.012f)*unit,Color.Lerp(dark,edge,.65f));
            }

            if (style == 0)
            {
                Stroke(vh, c + new Vector2(-.25f, -.20f) * unit,
                    c + new Vector2(-.25f, .25f) * unit, .045f * unit, bronze);
                Stroke(vh, c + new Vector2(.25f, -.20f) * unit,
                    c + new Vector2(.25f, .25f) * unit, .045f * unit, bronze);
                Diamond(vh, c, .11f * unit, teal);
            }
            else if (style == 1)
            {
                for (int i = -1; i <= 1; i++)
                    Stroke(vh, c + new Vector2(i * .22f, -.27f) * unit,
                        c + new Vector2(i * .22f, .31f) * unit, .042f * unit, bronze);
                Ring(vh, c, .15f * unit, .035f * unit, 18, teal);
                Diamond(vh, c, .065f * unit, ivory);
            }
            else
            {
                Triangle(vh, c + new Vector2(-.42f, .14f) * unit,
                    c + new Vector2(-.18f, .31f) * unit, c + new Vector2(-.18f, -.04f) * unit, bronze);
                Triangle(vh, c + new Vector2(.42f, .14f) * unit,
                    c + new Vector2(.18f, .31f) * unit, c + new Vector2(.18f, -.04f) * unit, bronze);
                Ring(vh, c, .18f * unit, .045f * unit, 20, bronze);
                Ring(vh, c, .105f * unit, .03f * unit, 16, teal);
                Diamond(vh, c, .052f * unit, ivory);
            }
        }

        private static void Quad(VertexHelper vh, Vector2 center, Vector2 size, Color tint)
        {
            int start = vh.currentVertCount;
            Vector2 h = size * .5f;
            vh.AddVert(center + new Vector2(-h.x, -h.y), tint, Vector2.zero);
            vh.AddVert(center + new Vector2(-h.x, h.y), tint, Vector2.zero);
            vh.AddVert(center + new Vector2(h.x, h.y), tint, Vector2.zero);
            vh.AddVert(center + new Vector2(h.x, -h.y), tint, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2); vh.AddTriangle(start, start + 2, start + 3);
        }

        private static void Triangle(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color tint)
        {
            int start = vh.currentVertCount;
            vh.AddVert(a, tint, Vector2.zero); vh.AddVert(b, tint, Vector2.zero); vh.AddVert(c, tint, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
        }

        private static void Diamond(VertexHelper vh, Vector2 center, float size, Color tint)
        {
            int start = vh.currentVertCount;
            vh.AddVert(center + Vector2.up * size, tint, Vector2.zero);
            vh.AddVert(center + Vector2.right * size, tint, Vector2.zero);
            vh.AddVert(center + Vector2.down * size, tint, Vector2.zero);
            vh.AddVert(center + Vector2.left * size, tint, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2); vh.AddTriangle(start, start + 2, start + 3);
        }

        private static void Stroke(VertexHelper vh, Vector2 a, Vector2 b, float width, Color tint)
        {
            Vector2 d = b - a;
            if (d.sqrMagnitude < .0001f) return;
            Vector2 n = new Vector2(-d.y, d.x).normalized * width * .5f;
            int start = vh.currentVertCount;
            vh.AddVert(a - n, tint, Vector2.zero); vh.AddVert(a + n, tint, Vector2.zero);
            vh.AddVert(b + n, tint, Vector2.zero); vh.AddVert(b - n, tint, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2); vh.AddTriangle(start, start + 2, start + 3);
        }

        private static void Ring(VertexHelper vh, Vector2 center, float radius, float width, int segments, Color tint)
        {
            float inner = Mathf.Max(0f, radius - width);
            for (int i = 0; i < segments; i++)
            {
                float a = Mathf.PI * 2f * i / segments, b = Mathf.PI * 2f * (i + 1) / segments;
                Vector2 aa = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Vector2 bb = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                int start = vh.currentVertCount;
                vh.AddVert(center + aa * radius, tint, Vector2.zero);
                vh.AddVert(center + bb * radius, tint, Vector2.zero);
                vh.AddVert(center + bb * inner, tint, Vector2.zero);
                vh.AddVert(center + aa * inner, tint, Vector2.zero);
                vh.AddTriangle(start, start + 1, start + 2); vh.AddTriangle(start, start + 2, start + 3);
            }
        }
    }
}
