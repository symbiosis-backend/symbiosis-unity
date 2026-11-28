using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Opt-in coverage fringe for rotating vector UI. Does not rasterize the SVG.
    [RequireComponent(typeof(DLWVectorStationGraphic))]
    internal sealed class DLWVectorEdgeAntialias : BaseMeshEffect
    {
        private readonly List<UIVertex> stream = new List<UIVertex>();
        private readonly Dictionary<EdgeKey, Edge> edges = new Dictionary<EdgeKey, Edge>();

        private struct PointKey : IEquatable<PointKey>, IComparable<PointKey>
        {
            private readonly int x, y;
            internal PointKey(Vector3 p) { x = Mathf.RoundToInt(p.x * 1024f); y = Mathf.RoundToInt(p.y * 1024f); }
            public bool Equals(PointKey other) => x == other.x && y == other.y;
            public override bool Equals(object obj) => obj is PointKey other && Equals(other);
            public override int GetHashCode() { unchecked { return x * 397 ^ y; } }
            public int CompareTo(PointKey other) { int order = x.CompareTo(other.x); return order != 0 ? order : y.CompareTo(other.y); }
        }
        private struct EdgeKey : IEquatable<EdgeKey>
        {
            private readonly PointKey a, b;
            internal EdgeKey(Vector3 first, Vector3 second)
            {
                PointKey p = new PointKey(first), q = new PointKey(second);
                if (p.CompareTo(q) <= 0) { a = p; b = q; } else { a = q; b = p; }
            }
            public bool Equals(EdgeKey other) => a.Equals(other.a) && b.Equals(other.b);
            public override bool Equals(object obj) => obj is EdgeKey other && Equals(other);
            public override int GetHashCode() { unchecked { return a.GetHashCode() * 397 ^ b.GetHashCode(); } }
        }
        private struct Edge
        {
            internal UIVertex A, B;
            internal Vector2 Outward;
            internal int Count;
        }
        private void CountEdge(UIVertex a, UIVertex b, UIVertex third)
        {
            EdgeKey key = new EdgeKey(a.position, b.position);
            if (edges.TryGetValue(key, out Edge edge)) { edge.Count++; edges[key] = edge; return; }
            Vector2 direction = b.position - a.position;
            Vector2 outward = new Vector2(-direction.y, direction.x).normalized;
            Vector2 interior = third.position - a.position;
            if (Vector2.Dot(outward, interior) > 0f) outward = -outward;
            edges.Add(key, new Edge { A = a, B = b, Outward = outward, Count = 1 });
        }
        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || mesh.currentVertCount == 0) return;
            stream.Clear(); edges.Clear();
            mesh.GetUIVertexStream(stream);
            for (int i = 0; i + 2 < stream.Count; i += 3)
            {
                CountEdge(stream[i], stream[i + 1], stream[i + 2]);
                CountEdge(stream[i + 1], stream[i + 2], stream[i]);
                CountEdge(stream[i + 2], stream[i], stream[i + 1]);
            }
            // Keep coverage close to one physical pixel across canvas and station scales.
            RectTransform rect = (RectTransform)transform;
            Canvas owner = graphic.canvas;
            Camera camera = owner != null && owner.renderMode != RenderMode.ScreenSpaceOverlay ? owner.worldCamera : null;
            Vector2 origin = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(Vector3.zero));
            float pixelsPerUnit = Vector2.Distance(origin,
                RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(Vector3.right)));
            float width = .8f / Mathf.Max(.01f, pixelsPerUnit);
            foreach (Edge edge in edges.Values)
            {
                if (edge.Count != 1 || mesh.currentVertCount + 4 >= 65000) continue;
                UIVertex a = edge.A, b = edge.B, outerA = a, outerB = b;
                Vector3 offset = edge.Outward * width;
                outerA.position += offset; outerB.position += offset;
                Color32 alphaA = outerA.color, alphaB = outerB.color;
                alphaA.a = 0; alphaB.a = 0; outerA.color = alphaA; outerB.color = alphaB;
                int index = mesh.currentVertCount;
                mesh.AddVert(a); mesh.AddVert(b); mesh.AddVert(outerB); mesh.AddVert(outerA);
                mesh.AddTriangle(index, index + 1, index + 2);
                mesh.AddTriangle(index, index + 2, index + 3);
            }
        }
    }
}
