using UnityEngine;

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// Shared presentation-only viewport budget for large orbital canvases. Positions and
    /// bounds are expressed in the supplied root's local space, so camera zoom and canvas
    /// scaling remain authoritative. A small fixed cache avoids hierarchy searches and
    /// viewport conversion work for every entity in the same frame.
    /// </summary>
    internal static class DLWWorldViewBudget
    {
        internal const float EnterMarginRatio = 0.08f;
        internal const float ExitMarginRatio = 0.14f;
        private const int ContextCapacity = 8;

        private struct ViewContext
        {
            internal RectTransform Root;
            internal Canvas Canvas;
            internal Camera Camera;
            internal Rect LocalViewport;
            internal int Frame;
            internal bool Valid;
        }

        private static readonly ViewContext[] contexts = new ViewContext[ContextCapacity];
        private static int replacementIndex;

        internal static bool IsVisible(RectTransform worldRoot, Vector2 localPosition,
            Vector2 halfExtents, bool wasVisible)
        {
            if (worldRoot == null || !TryGetLocalViewport(worldRoot, out Rect viewport))
                return true;
            return IntersectsViewport(viewport, localPosition, halfExtents, wasVisible);
        }

        internal static bool IntersectsViewport(Rect viewport, Vector2 localPosition,
            Vector2 halfExtents, bool wasVisible)
        {
            halfExtents.x = Mathf.Abs(halfExtents.x);
            halfExtents.y = Mathf.Abs(halfExtents.y);
            float marginRatio = wasVisible ? ExitMarginRatio : EnterMarginRatio;
            float marginX = viewport.width * marginRatio;
            float marginY = viewport.height * marginRatio;
            return localPosition.x + halfExtents.x >= viewport.xMin - marginX &&
                   localPosition.x - halfExtents.x <= viewport.xMax + marginX &&
                   localPosition.y + halfExtents.y >= viewport.yMin - marginY &&
                   localPosition.y - halfExtents.y <= viewport.yMax + marginY;
        }

        private static bool TryGetLocalViewport(RectTransform worldRoot, out Rect viewport)
        {
            int frame = Time.frameCount;
            int slot = FindContext(worldRoot);
            ViewContext context = contexts[slot];
            if (context.Root != worldRoot)
            {
                context = new ViewContext
                {
                    Root = worldRoot,
                    Canvas = worldRoot.GetComponentInParent<Canvas>(),
                    Frame = -1
                };
            }

            if (context.Frame != frame)
            {
                context.Frame = frame;
                context.Valid = RebuildContext(ref context);
                contexts[slot] = context;
            }

            viewport = context.LocalViewport;
            return context.Valid;
        }

        private static int FindContext(RectTransform worldRoot)
        {
            for (int i = 0; i < contexts.Length; i++)
            {
                if (contexts[i].Root == worldRoot)
                    return i;
                if (contexts[i].Root == null)
                    return i;
            }
            int slot = replacementIndex;
            replacementIndex = (replacementIndex + 1) % contexts.Length;
            return slot;
        }

        private static bool RebuildContext(ref ViewContext context)
        {
            if (context.Root == null)
                return false;
            if (context.Canvas == null)
                context.Canvas = context.Root.GetComponentInParent<Canvas>();

            Camera camera = null;
            Rect screenRect;
            if (context.Canvas != null && context.Canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                screenRect = new Rect(0f, 0f, Screen.width, Screen.height);
            }
            else
            {
                camera = context.Canvas != null ? context.Canvas.worldCamera : null;
                if (camera == null)
                    camera = context.Camera != null ? context.Camera : Camera.main;
                if (camera == null)
                    return false;
                screenRect = camera.pixelRect;
            }
            context.Camera = camera;

            if (screenRect.width <= 0f || screenRect.height <= 0f ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(context.Root,
                    new Vector2(screenRect.xMin, screenRect.yMin), camera, out Vector2 bottomLeft) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(context.Root,
                    new Vector2(screenRect.xMax, screenRect.yMax), camera, out Vector2 topRight) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(context.Root,
                    new Vector2(screenRect.xMin, screenRect.yMax), camera, out Vector2 topLeft) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(context.Root,
                    new Vector2(screenRect.xMax, screenRect.yMin), camera, out Vector2 bottomRight))
                return false;

            float xMin = Mathf.Min(Mathf.Min(bottomLeft.x, topRight.x), Mathf.Min(topLeft.x, bottomRight.x));
            float xMax = Mathf.Max(Mathf.Max(bottomLeft.x, topRight.x), Mathf.Max(topLeft.x, bottomRight.x));
            float yMin = Mathf.Min(Mathf.Min(bottomLeft.y, topRight.y), Mathf.Min(topLeft.y, bottomRight.y));
            float yMax = Mathf.Max(Mathf.Max(bottomLeft.y, topRight.y), Mathf.Max(topLeft.y, bottomRight.y));
            if (xMax <= xMin || yMax <= yMin)
                return false;
            context.LocalViewport = Rect.MinMaxRect(xMin, yMin, xMax, yMax);
            return true;
        }
    }
}
