using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // One scene-owned pool; decorative objects never participate in mining, collision or raycasts.
    [DisallowMultipleComponent]
    internal sealed class DLWResourceBackdropRuntime : MonoBehaviour
    {
        private sealed class Fragment
        {
            internal RectTransform Root;
            internal Vector2 BaseSize;
            internal Vector2 Start;
            internal Vector2 End;
            internal float Progress;
            internal float Duration;
            internal float Spin;
            internal System.Random Random;
            internal int Edge;
        }

        private readonly List<Fragment> fragments = new List<Fragment>(32);
        private RectTransform world;
        private RectTransform layer;

        internal static void Add(RectTransform worldRoot, Sprite sprite, Vector2 size, int seed)
        {
            if (worldRoot == null || sprite == null)
                return;
            DLWResourceBackdropRuntime runtime = worldRoot.GetComponent<DLWResourceBackdropRuntime>();
            if (runtime == null)
            {
                runtime = worldRoot.gameObject.AddComponent<DLWResourceBackdropRuntime>();
                runtime.world = worldRoot;
                runtime.layer = new GameObject("ResourceBackdrop", typeof(RectTransform)).GetComponent<RectTransform>();
                runtime.layer.SetParent(worldRoot, false);
                runtime.layer.anchorMin = runtime.layer.anchorMax = runtime.layer.pivot = Vector2.one * 0.5f;
                runtime.layer.anchoredPosition = Vector2.zero;
                runtime.layer.sizeDelta = Vector2.zero;
            }
            runtime.PlaceBelowGameplay();
            RectTransform root = new GameObject("BackdropFragment_" + seed, typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            root.SetParent(runtime.layer, false);
            root.anchorMin = root.anchorMax = root.pivot = Vector2.one * 0.5f;
            Image body = root.GetComponent<Image>();
            body.sprite = sprite;
            body.preserveAspect = true;
            body.raycastTarget = false;
            body.color = new Color(0.7f, 0.78f, 0.86f, 0.55f);
            Fragment fragment = new Fragment { Root = root, BaseSize = size,
                Random = new System.Random(seed), Edge = (seed & 3) };
            runtime.Restart(fragment);
            // Fill the background immediately; subsequent passages always start outside an edge.
            fragment.Progress = (float)fragment.Random.NextDouble();
            root.anchoredPosition = Vector2.Lerp(fragment.Start, fragment.End, fragment.Progress);
            runtime.fragments.Add(fragment);
        }

        private void PlaceBelowGameplay()
        {
            Transform background = world.Find("OrbitalWorldBackground");
            int desiredIndex = background != null ? background.GetSiblingIndex() + 1 : 0;
            if (layer.GetSiblingIndex() != desiredIndex)
                layer.SetSiblingIndex(desiredIndex);
        }

        private void Restart(Fragment fragment)
        {
            fragment.Root.sizeDelta = fragment.BaseSize * Range(fragment.Random, 0.4f, 1.2f);
            // Half the diagonal bounds the sprite even while it rotates.
            float margin = fragment.Root.sizeDelta.magnitude * 0.5f + 100f;
            Vector2 bounds = DLWOrbitalSceneLayout.ResolveWorldHalfSize(world) + Vector2.one * margin;
            int edge = fragment.Edge;
            fragment.Edge = (edge + 1 + fragment.Random.Next(3)) % 4;
            if (edge < 2)
            {
                float sign = edge == 0 ? -1f : 1f;
                fragment.Start = new Vector2(sign * bounds.x, Range(fragment.Random, -bounds.y, bounds.y));
                fragment.End = new Vector2(-sign * bounds.x, Range(fragment.Random, -bounds.y, bounds.y));
            }
            else
            {
                float sign = edge == 2 ? -1f : 1f;
                fragment.Start = new Vector2(Range(fragment.Random, -bounds.x, bounds.x), sign * bounds.y);
                fragment.End = new Vector2(Range(fragment.Random, -bounds.x, bounds.x), -sign * bounds.y);
            }
            fragment.Duration = Vector2.Distance(fragment.Start, fragment.End) / Range(fragment.Random, 45f, 105f);
            fragment.Progress = 0f;
            fragment.Spin = Range(fragment.Random, -7f, 7f);
            fragment.Root.localRotation = Quaternion.Euler(0f, 0f, Range(fragment.Random, 0f, 360f));
        }

        private void LateUpdate()
        {
            if (world == null || layer == null)
                return;
            PlaceBelowGameplay();
            float delta = Time.unscaledDeltaTime;
            for (int i = 0; i < fragments.Count; i++)
            {
                Fragment fragment = fragments[i];
                fragment.Progress += delta / fragment.Duration;
                if (fragment.Progress >= 1f)
                    Restart(fragment);
                fragment.Root.anchoredPosition = Vector2.Lerp(fragment.Start, fragment.End, fragment.Progress);
                fragment.Root.Rotate(0f, 0f, fragment.Spin * delta);
            }
        }

        private static float Range(System.Random random, float min, float max) =>
            min + (float)random.NextDouble() * (max - min);
    }
}
