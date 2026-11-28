using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// Runtime collision geometry borrowed from the Sprite-owned tight mesh.  It never reads
    /// texture pixels, so downloaded/non-readable station textures remain supported.
    /// </summary>
    internal sealed class DLWStationSilhouetteCollision
    {
        private readonly RectTransform obstacleRoot;
        private readonly RectTransform coordinateRoot;
        private Graphic sourceGraphic;
        private Sprite sourceSprite;
        private bool preserveAspect;
        private Vector2[] sourceVertices = Array.Empty<Vector2>();
        private ushort[] triangles = Array.Empty<ushort>();
        private Edge[] boundary = Array.Empty<Edge>();
        private Vector2[] vertices = Array.Empty<Vector2>();
        private int transformedFrame = -1;
        private Bounds2 bounds;

        private readonly struct Edge
        {
            internal readonly int A;
            internal readonly int B;
            internal Edge(int a, int b) { A = a; B = b; }
        }

        private struct EdgeUse
        {
            internal int A;
            internal int B;
            internal int Count;
        }

        private struct Bounds2
        {
            internal Vector2 Min;
            internal Vector2 Max;
            internal Vector2 Center => (Min + Max) * .5f;
        }

        private DLWStationSilhouetteCollision(RectTransform root, RectTransform coordinates)
        {
            obstacleRoot = root;
            coordinateRoot = coordinates;
        }

        internal static bool TryCreate(RectTransform root, RectTransform coordinates,
            out DLWStationSilhouetteCollision collision)
        {
            collision = null;
            if (root == null) return false;
            var value = new DLWStationSilhouetteCollision(root, coordinates);
            if (!value.FindAndCacheSource()) return false;
            collision = value;
            return true;
        }

        internal string SourceName => sourceSprite != null ? sourceSprite.name : string.Empty;
        internal bool IsValid => UpdateVertices();

        private bool FindAndCacheSource()
        {
            Graphic best = null;
            float bestScore = float.NegativeInfinity;
            Image[] images = obstacleRoot.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++)
                Score(images[i], images[i] != null ? images[i].overrideSprite : null, images[i] != null && images[i].preserveAspect,
                    ref best, ref bestScore);

            // Legacy layered stations may have no Image.  A vector layer still provides a
            // Sprite tight mesh and is preferable to the old broad hand-authored ellipse.
            DLWVectorStationGraphic[] vectors = obstacleRoot.GetComponentsInChildren<DLWVectorStationGraphic>(true);
            for (int i = 0; i < vectors.Length; i++)
                Score(vectors[i], vectors[i] != null ? vectors[i].sprite : null,
                    vectors[i] != null && vectors[i].preserveAspect, ref best, ref bestScore);

            if (best == null) return false;
            sourceGraphic = best;
            return CacheSprite(GetSprite(best), GetPreserveAspect(best));
        }

        private void Score(Graphic graphic, Sprite sprite, bool keepAspect, ref Graphic best, ref float bestScore)
        {
            if (graphic == null || sprite == null || graphic.rectTransform == null) return;
            // Do this before ranking: a large decorative/full-rect root must not hide a
            // smaller child Image which has the actual usable station tight mesh.
            if (!HasUsableMesh(sprite)) return;
            Rect rect = graphic.rectTransform.rect;
            float area = Mathf.Abs(rect.width * rect.height);
            float score = area;
            if (graphic.transform == obstacleRoot) score *= 8f;
            if (graphic is Image) score *= 4f;
            if (!graphic.enabled) score *= .8f; // preserved whole-station fallback still beats a small badge/layer.
            string n = graphic.name.ToLowerInvariant();
            if (n.Contains("label") || n.Contains("icon") || n.Contains("badge") || n.Contains("emblem") ||
                n.Contains("glow") || n.Contains("aura") || n.Contains("marker")) score *= .02f;
            if (score <= bestScore) return;
            best = graphic;
            bestScore = score;
            preserveAspect = keepAspect;
        }

        private static Sprite GetSprite(Graphic graphic)
        {
            if (graphic is Image image) return image.overrideSprite;
            if (graphic is DLWVectorStationGraphic vector) return vector.sprite;
            return null;
        }

        private static bool GetPreserveAspect(Graphic graphic)
        {
            if (graphic is Image image) return image.preserveAspect;
            if (graphic is DLWVectorStationGraphic vector) return vector.preserveAspect;
            return false;
        }

        private bool EnsureCurrent()
        {
            if (sourceGraphic == null || !sourceGraphic.transform.IsChildOf(obstacleRoot))
                return FindAndCacheSource();
            Sprite sprite = GetSprite(sourceGraphic);
            bool aspect = GetPreserveAspect(sourceGraphic);
            if (sprite != sourceSprite || aspect != preserveAspect)
                return CacheSprite(sprite, aspect) || FindAndCacheSource();
            return sourceVertices.Length >= 3 && boundary.Length >= 3;
        }

        private bool CacheSprite(Sprite sprite, bool aspect)
        {
            if (sprite == null) return false;
            Vector2[] newVertices = sprite.vertices;
            ushort[] newTriangles = sprite.triangles;
            if (newVertices == null || newVertices.Length < 3 || newTriangles == null || newTriangles.Length < 3)
                return false;
            // A four-corner FullRect mesh only describes the texture rectangle.  With a
            // transparent station PNG it recreates the original empty-space collision, so it
            // is deliberately rejected instead of being mislabeled as silhouette coverage.
            if (IsFullRectQuad(sprite, newVertices, newTriangles)) return false;

            var uses = new Dictionary<ulong, EdgeUse>(newTriangles.Length);
            for (int i = 0; i + 2 < newTriangles.Length; i += 3)
            {
                AddEdge(uses, newTriangles[i], newTriangles[i + 1]);
                AddEdge(uses, newTriangles[i + 1], newTriangles[i + 2]);
                AddEdge(uses, newTriangles[i + 2], newTriangles[i]);
            }
            var edges = new List<Edge>(uses.Count);
            foreach (EdgeUse use in uses.Values)
                if (use.Count == 1) edges.Add(new Edge(use.A, use.B));
            if (edges.Count < 3) return false;

            sourceSprite = sprite;
            preserveAspect = aspect;
            sourceVertices = newVertices;
            triangles = newTriangles;
            boundary = edges.ToArray();
            vertices = new Vector2[sourceVertices.Length];
            transformedFrame = -1;
            return true;
        }

        internal static bool HasUsableMesh(Sprite sprite) => sprite != null &&
            sprite.vertices != null && sprite.triangles != null && sprite.vertices.Length >= 3 &&
            sprite.triangles.Length >= 3 && !IsFullRectQuad(sprite, sprite.vertices, sprite.triangles);

        private static bool IsFullRectQuad(Sprite sprite, Vector2[] candidateVertices, ushort[] candidateTriangles)
        {
            if (sprite == null || candidateVertices == null || candidateVertices.Length != 4 ||
                candidateTriangles == null || candidateTriangles.Length != 6) return false;
            Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (int i = 0; i < candidateVertices.Length; i++)
            {
                min = Vector2.Min(min, candidateVertices[i]);
                max = Vector2.Max(max, candidateVertices[i]);
            }
            float ppu = Mathf.Max(.0001f, sprite.pixelsPerUnit);
            Vector2 expectedMin = -sprite.pivot / ppu;
            Vector2 expectedMax = (sprite.rect.size - sprite.pivot) / ppu;
            float tolerance = Mathf.Max(.001f, Mathf.Max(sprite.rect.width, sprite.rect.height) / ppu * .001f);
            return (min - expectedMin).sqrMagnitude <= tolerance * tolerance &&
                (max - expectedMax).sqrMagnitude <= tolerance * tolerance;
        }

        private static void AddEdge(Dictionary<ulong, EdgeUse> uses, int a, int b)
        {
            int low = Mathf.Min(a, b), high = Mathf.Max(a, b);
            ulong key = ((ulong)(uint)low << 32) | (uint)high;
            if (uses.TryGetValue(key, out EdgeUse use))
            {
                use.Count++;
                uses[key] = use;
            }
            else uses.Add(key, new EdgeUse { A = a, B = b, Count = 1 });
        }

        private bool UpdateVertices()
        {
            if (!EnsureCurrent()) return false;
            if (transformedFrame == Time.frameCount) return true;
            transformedFrame = Time.frameCount;

            RectTransform rectTransform = sourceGraphic.rectTransform;
            Rect rect = rectTransform.rect;
            Vector2 spriteSize = sourceSprite.rect.size;
            if (rect.width == 0f || rect.height == 0f || spriteSize.x <= 0f || spriteSize.y <= 0f)
                return false;
            Vector2 drawingSize = rect.size;
            if (preserveAspect)
            {
                float spriteRatio = spriteSize.x / spriteSize.y;
                float rectRatio = Mathf.Abs(rect.width / rect.height);
                if (spriteRatio > rectRatio) drawingSize.y = Mathf.Abs(rect.width) / spriteRatio;
                else drawingSize.x = Mathf.Abs(rect.height) * spriteRatio;
            }
            Vector2 spritePivot = sourceSprite.pivot / spriteSize;
            Vector2 drawOffset = (rectTransform.pivot - spritePivot) * drawingSize;
            Vector2 spriteWorldSize = spriteSize / Mathf.Max(.0001f, sourceSprite.pixelsPerUnit);

            Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (int i = 0; i < sourceVertices.Length; i++)
            {
                Vector2 source = sourceVertices[i];
                Vector3 local = new Vector3(source.x / spriteWorldSize.x * drawingSize.x - drawOffset.x,
                    source.y / spriteWorldSize.y * drawingSize.y - drawOffset.y, 0f);
                Vector3 world = rectTransform.TransformPoint(local);
                Vector3 coordinate = coordinateRoot != null ? coordinateRoot.InverseTransformPoint(world) : world;
                Vector2 point = new Vector2(coordinate.x, coordinate.y);
                vertices[i] = point;
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            bounds = new Bounds2 { Min = min, Max = max };
            return true;
        }

        internal bool ResolveCollision(ref Vector2 position, float radius, ref Vector2 velocity)
        {
            if (!TryGetPenetration(position, radius, out Vector2 normal, out float depth, out Vector2 boundaryPoint))
                return false;
            position = boundaryPoint + normal * Mathf.Max(0f, radius);
            if (depth > radius && radius <= 0f) position += normal * .01f;
            float inward = Vector2.Dot(velocity, normal);
            if (inward < 0f) velocity -= normal * inward;
            return true;
        }

        internal bool Contains(Vector2 point, float radius)
        {
            if (!UpdateVertices()) return false;
            if (!PointWithinExpandedBounds(point, radius)) return false;
            if (ContainsRaw(point)) return true;
            return ClosestBoundary(point, out _, out float distanceSquared) &&
                distanceSquared < radius * radius;
        }

        internal bool TryGetPenetration(Vector2 point, float radius, out Vector2 normal,
            out float depth, out Vector2 boundaryPoint)
        {
            normal = Vector2.zero;
            depth = 0f;
            boundaryPoint = point;
            if (!UpdateVertices() || !PointWithinExpandedBounds(point, radius) ||
                !ClosestBoundary(point, out boundaryPoint, out float distanceSquared))
                return false;
            bool inside = ContainsRaw(point);
            float distance = Mathf.Sqrt(Mathf.Max(0f, distanceSquared));
            if (!inside && distance >= radius) return false;
            Vector2 delta = inside ? boundaryPoint - point : point - boundaryPoint;
            if (delta.sqrMagnitude < .000001f) delta = point - bounds.Center;
            if (delta.sqrMagnitude < .000001f) delta = Vector2.up;
            normal = delta.normalized;
            depth = inside ? radius + distance : radius - distance;
            return true;
        }

        internal bool TryGetSweptPenetration(Vector2 from, Vector2 to, float radius,
            out Vector2 normal, out float depth, out float segmentT)
        {
            normal = Vector2.zero;
            depth = 0f;
            segmentT = 0f;
            if (!UpdateVertices() || !SegmentBoundsOverlap(from, to, radius)) return false;
            float best = float.PositiveInfinity;
            Vector2 bestOnTravel = from, bestOnBoundary = from;
            for (int i = 0; i < boundary.Length; i++)
            {
                Edge edge = boundary[i];
                DLWStationSilhouetteMath.ClosestPointsOnSegments(from, to, vertices[edge.A], vertices[edge.B],
                    out Vector2 travel, out Vector2 hull, out float travelT);
                float sqr = (travel - hull).sqrMagnitude;
                if (sqr >= best) continue;
                best = sqr;
                bestOnTravel = travel;
                bestOnBoundary = hull;
                segmentT = travelT;
            }
            bool crossesHull = ContainsRaw(from) || ContainsRaw(to) || SegmentCrossesBoundary(from, to);
            float distance = Mathf.Sqrt(Mathf.Max(0f, best));
            if (!crossesHull && distance >= radius) return false;
            Vector2 delta = bestOnTravel - bestOnBoundary;
            if (delta.sqrMagnitude < .000001f) delta = bestOnTravel - bounds.Center;
            if (delta.sqrMagnitude < .000001f) delta = new Vector2(-(to - from).y, (to - from).x);
            if (delta.sqrMagnitude < .000001f) delta = Vector2.up;
            normal = delta.normalized;
            depth = crossesHull ? radius : radius - distance;
            return true;
        }

        internal bool BlocksSegment(Vector2 from, Vector2 to, float radius)
        {
            if (!UpdateVertices() || !SegmentBoundsOverlap(from, to, radius)) return false;
            bool startInside = Contains(from, radius);
            bool endInside = Contains(to, radius);
            if (startInside && !endInside && TryGetPenetration(from, radius, out Vector2 outward, out _, out _)
                && !ContainsRaw(from) && Vector2.Dot(to - from, outward) > 0f &&
                TryFindFirstExteriorOnSegment(from, to, radius, out Vector2 exterior))
            {
                // The prefix is the actual travelled segment, not a virtual radial projection.
                // If it touches raw hull before leaving the clearance margin, fail closed.
                if (!SegmentCrossesBoundary(from, exterior))
                    return BlocksFromExterior(exterior, to, radius);
            }
            if (startInside || endInside || SegmentCrossesBoundary(from, to)) return true;
            return BlocksFromExterior(from, to, radius);
        }

        private bool BlocksFromExterior(Vector2 from, Vector2 to, float radius)
        {
            if (!SegmentBoundsOverlap(from, to, radius)) return false;
            if (ContainsRaw(from) || ContainsRaw(to) || SegmentCrossesBoundary(from, to)) return true;
            float radiusSquared = radius * radius;
            for (int i = 0; i < boundary.Length; i++)
            {
                Edge edge = boundary[i];
                DLWStationSilhouetteMath.ClosestPointsOnSegments(from, to, vertices[edge.A], vertices[edge.B],
                    out Vector2 travel, out Vector2 hull, out _);
                if ((travel - hull).sqrMagnitude < radiusSquared) return true;
            }
            return false;
        }

        private bool TryFindFirstExteriorOnSegment(Vector2 from, Vector2 to, float radius, out Vector2 exterior)
        {
            exterior = from;
            float insideT = 0f;
            const int Steps = 32;
            for (int i = 1; i <= Steps; i++)
            {
                float outsideT = i / (float)Steps;
                Vector2 probe = Vector2.LerpUnclamped(from, to, outsideT);
                if (Contains(probe, radius)) { insideT = outsideT; continue; }
                for (int iteration = 0; iteration < 8; iteration++)
                {
                    float middle = (insideT + outsideT) * .5f;
                    if (Contains(Vector2.LerpUnclamped(from, to, middle), radius)) insideT = middle;
                    else outsideT = middle;
                }
                exterior = Vector2.LerpUnclamped(from, to, outsideT);
                return true;
            }
            return false;
        }

        internal Vector2 ProjectOutside(Vector2 point, Vector2 from, float radius)
        {
            if (!UpdateVertices() || !Contains(point, radius)) return point;
            if (!TryGetPenetration(point, radius, out Vector2 normal, out _, out Vector2 boundaryPoint))
            {
                normal = point - from;
                if (normal.sqrMagnitude < .001f) normal = point - bounds.Center;
                return point + normal.normalized * radius;
            }
            return boundaryPoint + normal * radius * 1.10f;
        }

        internal Vector2 Center
        {
            get { return UpdateVertices() ? bounds.Center : Vector2.zero; }
        }

        internal void AppendRouteSamples(float radius, List<Vector2> destination, int maximumSamples)
        {
            if (!UpdateVertices() || destination == null || boundary.Length == 0) return;
            int count = Mathf.Clamp(maximumSamples, 4, boundary.Length);
            int stride = Mathf.Max(1, boundary.Length / count);
            for (int i = 0; i < boundary.Length && count > 0; i += stride, count--)
            {
                Edge edge = boundary[i];
                Vector2 point = (vertices[edge.A] + vertices[edge.B]) * .5f;
                Vector2 tangent = vertices[edge.B] - vertices[edge.A];
                Vector2 direction = new Vector2(-tangent.y, tangent.x).normalized;
                float probeDistance = Mathf.Max(.25f, Mathf.Min(2f, tangent.magnitude * .02f));
                // Boundary orientation is importer-dependent.  The side that is not inside
                // any mesh triangle is the real outward normal, including concave bays.
                if (ContainsRaw(point + direction * probeDistance)) direction = -direction;
                Vector2 sample = point + direction * (radius * 1.22f + 4f);
                for (int push = 0; push < 4 && Contains(sample, radius); push++)
                    sample += direction * Mathf.Max(8f, radius * .55f);
                if (!Contains(sample, radius)) destination.Add(sample);
            }
        }

        internal bool AppendBoundarySegments(List<Vector2> destination)
        {
            if (destination == null || !UpdateVertices()) return false;
            for (int i = 0; i < boundary.Length; i++)
            {
                Edge edge = boundary[i];
                destination.Add(vertices[edge.A]);
                destination.Add(vertices[edge.B]);
            }
            return destination.Count > 0;
        }

        internal bool TryGetExteriorPoint(Vector2 direction, float clearance, out Vector2 point)
        {
            point = Vector2.zero;
            if (!UpdateVertices() || direction.sqrMagnitude < .0001f) return false;
            direction.Normalize();
            Vector2 center = bounds.Center;
            float best = float.NegativeInfinity;
            for (int i = 0; i < boundary.Length; i++)
            {
                Edge edge = boundary[i];
                if (!DLWStationSilhouetteMath.TryRaySegment(center, direction, vertices[edge.A], vertices[edge.B],
                    out float distance) || distance <= best) continue;
                best = distance;
            }
            if (float.IsNegativeInfinity(best))
            {
                for (int i = 0; i < vertices.Length; i++)
                    best = Mathf.Max(best, Vector2.Dot(vertices[i] - center, direction));
            }
            point = center + direction * (Mathf.Max(0f, best) + Mathf.Max(0f, clearance));
            return true;
        }

        private bool ContainsRaw(Vector2 point)
        {
            if (point.x < bounds.Min.x || point.x > bounds.Max.x || point.y < bounds.Min.y || point.y > bounds.Max.y)
                return false;
            for (int i = 0; i + 2 < triangles.Length; i += 3)
                if (DLWStationSilhouetteMath.PointInTriangle(point, vertices[triangles[i]],
                    vertices[triangles[i + 1]], vertices[triangles[i + 2]])) return true;
            return false;
        }

        private bool PointWithinExpandedBounds(Vector2 point, float radius)
        {
            radius = Mathf.Max(0f, radius);
            return point.x >= bounds.Min.x - radius && point.x <= bounds.Max.x + radius &&
                point.y >= bounds.Min.y - radius && point.y <= bounds.Max.y + radius;
        }

        private bool SegmentBoundsOverlap(Vector2 from, Vector2 to, float radius)
        {
            radius = Mathf.Max(0f, radius);
            float minX = Mathf.Min(from.x, to.x), maxX = Mathf.Max(from.x, to.x);
            float minY = Mathf.Min(from.y, to.y), maxY = Mathf.Max(from.y, to.y);
            return maxX >= bounds.Min.x - radius && minX <= bounds.Max.x + radius &&
                maxY >= bounds.Min.y - radius && minY <= bounds.Max.y + radius;
        }

        private bool ClosestBoundary(Vector2 point, out Vector2 closest, out float distanceSquared)
        {
            closest = point;
            distanceSquared = float.PositiveInfinity;
            for (int i = 0; i < boundary.Length; i++)
            {
                Edge edge = boundary[i];
                Vector2 candidate = DLWStationSilhouetteMath.ClosestPointOnSegment(point,
                    vertices[edge.A], vertices[edge.B]);
                float sqr = (point - candidate).sqrMagnitude;
                if (sqr >= distanceSquared) continue;
                closest = candidate;
                distanceSquared = sqr;
            }
            return !float.IsPositiveInfinity(distanceSquared);
        }

        private bool SegmentCrossesBoundary(Vector2 from, Vector2 to)
        {
            for (int i = 0; i < boundary.Length; i++)
            {
                Edge edge = boundary[i];
                if (DLWStationSilhouetteMath.SegmentsIntersect(from, to, vertices[edge.A], vertices[edge.B]))
                    return true;
            }
            return false;
        }

#if UNITY_EDITOR
        internal void DrawGizmos()
        {
            if (!UpdateVertices()) return;
            for (int i = 0; i < boundary.Length; i++)
            {
                Edge edge = boundary[i];
                Vector3 a = coordinateRoot != null ? coordinateRoot.TransformPoint(vertices[edge.A]) : vertices[edge.A];
                Vector3 b = coordinateRoot != null ? coordinateRoot.TransformPoint(vertices[edge.B]) : vertices[edge.B];
                Gizmos.DrawLine(a, b);
            }
        }
#endif
    }

    internal static class DLWStationSilhouetteMath
    {
        internal static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross(p - a, b - a), d2 = Cross(p - b, c - b), d3 = Cross(p - c, a - c);
            bool negative = d1 < -0.0001f || d2 < -0.0001f || d3 < -0.0001f;
            bool positive = d1 > 0.0001f || d2 > 0.0001f || d3 > 0.0001f;
            return !(negative && positive);
        }

        internal static Vector2 ClosestPointOnSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            Vector2 delta = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(point - a, delta) / Mathf.Max(.000001f, delta.sqrMagnitude));
            return a + delta * t;
        }

        internal static bool SegmentsIntersect(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            Vector2 r = b - a, s = d - c;
            float denominator = Cross(r, s);
            if (Mathf.Abs(denominator) < .000001f) return false;
            float t = Cross(c - a, s) / denominator;
            float u = Cross(c - a, r) / denominator;
            return t >= 0f && t <= 1f && u >= 0f && u <= 1f;
        }

        internal static void ClosestPointsOnSegments(Vector2 p1, Vector2 q1, Vector2 p2, Vector2 q2,
            out Vector2 first, out Vector2 second, out float firstT)
        {
            Vector2 d1 = q1 - p1, d2 = q2 - p2, r = p1 - p2;
            float a = Vector2.Dot(d1, d1), e = Vector2.Dot(d2, d2), f = Vector2.Dot(d2, r);
            float s, t;
            if (a <= .000001f && e <= .000001f) { s = t = 0f; }
            else if (a <= .000001f) { s = 0f; t = Mathf.Clamp01(f / e); }
            else
            {
                float c = Vector2.Dot(d1, r);
                if (e <= .000001f) { t = 0f; s = Mathf.Clamp01(-c / a); }
                else
                {
                    float b = Vector2.Dot(d1, d2), denominator = a * e - b * b;
                    s = denominator > .000001f ? Mathf.Clamp01((b * f - c * e) / denominator) : 0f;
                    t = (b * s + f) / e;
                    if (t < 0f) { t = 0f; s = Mathf.Clamp01(-c / a); }
                    else if (t > 1f) { t = 1f; s = Mathf.Clamp01((b - c) / a); }
                }
            }
            firstT = s;
            first = p1 + d1 * s;
            second = p2 + d2 * t;
        }

        internal static bool TryRaySegment(Vector2 origin, Vector2 direction, Vector2 a, Vector2 b,
            out float distance)
        {
            distance = 0f;
            Vector2 segment = b - a;
            float denominator = Cross(direction, segment);
            if (Mathf.Abs(denominator) < .000001f) return false;
            Vector2 offset = a - origin;
            float rayT = Cross(offset, segment) / denominator;
            float segmentT = Cross(offset, direction) / denominator;
            if (rayT < 0f || segmentT < 0f || segmentT > 1f) return false;
            distance = rayT;
            return true;
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    }
}
