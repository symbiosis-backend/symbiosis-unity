using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>Two-segment copper connector between a lobby hotspot and its action button.</summary>
    internal sealed class DLWWarmSeamInteractionConnector : MaskableGraphic
    {
        [SerializeField] private RectTransform source;
        [SerializeField] private RectTransform target;
        private readonly Vector3[] corners = new Vector3[4];
        private Vector2 lastStart;
        private Vector2 lastEnd;

        internal void Configure(RectTransform sourceRect, RectTransform targetRect)
        {
            source = sourceRect;
            target = targetRect;
            raycastTarget = false;
            color = new Color(.76f, .54f, .30f, .96f);
            SetVerticesDirty();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            SetVerticesDirty();
        }

        private void LateUpdate()
        {
            if (!TryEndpoints(out Vector2 start, out Vector2 end)) return;
            if ((start - lastStart).sqrMagnitude < .05f && (end - lastEnd).sqrMagnitude < .05f) return;
            lastStart = start;
            lastEnd = end;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!TryEndpoints(out Vector2 start, out Vector2 end)) return;
            lastStart = start;
            lastEnd = end;

            float direction = end.x >= start.x ? 1f : -1f;
            float horizontal = Mathf.Max(22f, Mathf.Abs(end.x - start.x) * .44f);
            Vector2 bend = new Vector2(start.x + direction * horizontal, start.y);
            float thickness = Mathf.Clamp(rectTransform.rect.height * .006f, 3f, 6f);
            AddSegment(vh, start, bend, thickness, color);
            AddSegment(vh, bend, end, thickness, color);
        }

        private bool TryEndpoints(out Vector2 start, out Vector2 end)
        {
            start = end = Vector2.zero;
            if (source == null || target == null || rectTransform.rect.width <= 0f || rectTransform.rect.height <= 0f)
                return false;

            start = LocalCenter(source);
            end = LocalCenter(target);
            Vector2 delta = end - start;
            if (delta.sqrMagnitude < 1f) return false;
            Vector2 direction = delta.normalized;
            start += direction * Mathf.Max(18f, LocalRadius(source));
            end -= direction * Mathf.Max(24f, LocalRadius(target));
            return true;
        }

        private Vector2 LocalCenter(RectTransform value)
        {
            Vector3 world = value.TransformPoint(value.rect.center);
            return rectTransform.InverseTransformPoint(world);
        }

        private float LocalRadius(RectTransform value)
        {
            value.GetWorldCorners(corners);
            Vector2 first = rectTransform.InverseTransformPoint(corners[0]);
            Vector2 second = rectTransform.InverseTransformPoint(corners[1]);
            Vector2 fourth = rectTransform.InverseTransformPoint(corners[3]);
            return Mathf.Min(Vector2.Distance(first, second), Vector2.Distance(first, fourth)) * .46f;
        }

        private static void AddSegment(VertexHelper vh, Vector2 a, Vector2 b, float thickness, Color tint)
        {
            Vector2 direction = b - a;
            if (direction.sqrMagnitude < .01f) return;
            Vector2 normal = new Vector2(-direction.y, direction.x).normalized * (thickness * .5f);
            int first = vh.currentVertCount;
            AddVertex(vh, a - normal, tint);
            AddVertex(vh, a + normal, tint);
            AddVertex(vh, b + normal, tint);
            AddVertex(vh, b - normal, tint);
            vh.AddTriangle(first, first + 1, first + 2);
            vh.AddTriangle(first, first + 2, first + 3);
        }

        private static void AddVertex(VertexHelper vh, Vector2 position, Color tint)
        {
            UIVertex vertex = UIVertex.simpleVert;
            vertex.position = position;
            vertex.color = tint;
            vh.AddVert(vertex);
        }
    }
}
