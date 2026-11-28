using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Soft code-native tractor field; the existing runtime owns endpoints and collection.
    internal sealed class DLWScarabTractorBeamGraphic : MaskableGraphic
    {
        private float nextRefresh;

        private void LateUpdate()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + 1f / 30f;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float length = rectTransform.rect.height;
            if (length < .1f) return;
            AddField(mesh, length, 1f, new Color(.965f, .643f, .173f), .14f);
            AddField(mesh, length, .22f, new Color(1f, .89f, .63f), .34f);
        }

        private void AddField(VertexHelper mesh, float length, float widthScale, Color tint, float opacity)
        {
            const int rows = 25, columns = 5;
            int start = mesh.currentVertCount;
            for (int row = 0; row < rows; row++)
            {
                float t = row / (float)(rows - 1);
                float width = rectTransform.rect.width * Mathf.Lerp(.3f, 1.15f, t) * widthScale;
                float ends = Mathf.SmoothStep(0f, 1f, t * 18f) * Mathf.SmoothStep(0f, 1f, (1f - t) * 10f);
                // A restrained wave travels toward the emitter, opposite to increasing local Y.
                float wave = .88f + .12f * Mathf.Sin(t * 26f + Time.unscaledTime * 7f);
                for (int column = 0; column < columns; column++)
                {
                    float x = column / (float)(columns - 1) * 2f - 1f;
                    float edge = 1f - x * x;
                    Color c = tint;
                    c.a = opacity * ends * edge * wave;
                    UIVertex vertex = UIVertex.simpleVert;
                    vertex.position = new Vector2(x * width, t * length);
                    vertex.color = c;
                    vertex.uv0 = new Vector2(column / (float)(columns - 1), t);
                    mesh.AddVert(vertex);
                }
            }
            for (int row = 0; row < rows - 1; row++)
                for (int column = 0; column < columns - 1; column++)
                {
                    int a = start + row * columns + column;
                    mesh.AddTriangle(a, a + columns, a + 1);
                    mesh.AddTriangle(a + 1, a + columns, a + columns + 1);
                }
        }
    }
}
