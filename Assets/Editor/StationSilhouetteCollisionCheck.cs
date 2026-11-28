#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using MahjongGame;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class StationSilhouetteCollisionCheck
{
    private const BindingFlags Methods = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;

    [MenuItem("Tools/Dynasty Legacy/Navigation/Validate station silhouettes")]
    public static void Validate()
    {
        var assembly = typeof(GameLocalization).Assembly;
        Type geometryType = assembly.GetType("MahjongGame.Cosmic.DLWStationSilhouetteCollision", true);
        var world = new GameObject("WorldObjects", typeof(RectTransform));
        var station = new GameObject("SyntheticConcaveStation", typeof(RectTransform), typeof(Image));
        station.transform.SetParent(world.transform, false);
        var rect = station.GetComponent<RectTransform>(); rect.sizeDelta = new Vector2(200, 200);
        var texture = new Texture2D(200, 200);
        var pixels = new Color32[200 * 200];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255,255,255,255);
        texture.SetPixels32(pixels); texture.Apply();
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 200, 200), Vector2.one * .5f, 100, 0, SpriteMeshType.Tight);
        // Unity6.5 forbids OverrideGeometry on these runtime-created test sprites.
        // Inject deterministic mesh data into the geometry fixture; real station
        // importer meshes are validated separately below through the public loader.
        Vector2[] hull = {
            new Vector2(-.8f,-.8f), new Vector2(.8f,-.8f), new Vector2(.8f,-.2f),
            new Vector2(-.2f,-.2f), new Vector2(-.2f,.8f), new Vector2(-.8f,.8f)
        };
        var image = station.GetComponent<Image>(); image.sprite = sprite;
        Sprite fullRect = null;
        try
        {
            object Geometry()
            {
                object value = Activator.CreateInstance(geometryType, Methods, null,
                    new object[] {rect, world.GetComponent<RectTransform>()}, null);
                void Set(string name, object data) => geometryType.GetField(name, Methods).SetValue(value, data);
                Set("sourceGraphic", image); Set("sourceSprite", sprite); Set("preserveAspect", image.preserveAspect);
                Set("sourceVertices", hull); Set("triangles", new ushort[] {0,1,2, 0,2,3, 0,3,5, 3,4,5});
                Set("vertices", new Vector2[hull.Length]);
                Type edge = geometryType.GetNestedType("Edge", BindingFlags.NonPublic);
                Array edges = Array.CreateInstance(edge, hull.Length);
                for (int i = 0; i < hull.Length; i++) edges.SetValue(Activator.CreateInstance(edge, Methods, null,
                    new object[] {i, (i+1)%hull.Length}, null), i);
                Set("boundary", edges);
                return value;
            }
            bool Contains(object value, Vector2 p, float radius = 10) =>
                (bool)geometryType.GetMethod("Contains", Methods).Invoke(value, new object[] {p, radius});
            bool Blocks(object value, Vector2 a, Vector2 b, float radius = 10) =>
                (bool)geometryType.GetMethod("BlocksSegment", Methods).Invoke(value, new object[] {a, b, radius});

            object geometry = Geometry();
            Require(!Contains(geometry, new Vector2(95,95)), "Transparent outer margin blocks a ship.");
            Require(!Contains(geometry, new Vector2(50,50)), "Concave opening was filled by a broad bounds collider.");
            Require(Contains(geometry, new Vector2(-50,50)), "Visible hull is not solid.");
            Require(!Blocks(geometry, new Vector2(0,50), new Vector2(70,50)), "Route cannot pass through the open notch.");
            Require(Blocks(geometry, new Vector2(50,50), new Vector2(50,-100)), "Route crosses a solid hull.");
            Require(!Blocks(geometry, new Vector2(-18,50), new Vector2(60,50)), "Ship cannot leave its clearance margin.");
            Require(Blocks(geometry, new Vector2(-18,50), new Vector2(100,-100)), "Leaving a margin allowed later re-entry through another hull edge.");

            object[] collision = {new Vector2(-21,50), 10f, Vector2.left};
            Require((bool)geometryType.GetMethod("ResolveCollision", Methods).Invoke(geometry, collision), "Hull penetration was not resolved.");
            Require(((Vector2)collision[0]).x >= -10.02f && !Contains(geometry, (Vector2)collision[0], 9.9f), "Push-out remained inside the hull.");
            Require(((Vector2)collision[2]).sqrMagnitude < .001f, "Inward velocity was retained after collision.");
            var samples = new List<Vector2>();
            geometryType.GetMethod("AppendRouteSamples", Methods).Invoke(geometry, new object[] {10f, samples, 24});
            Require(samples.Count > 0, "No route samples were generated.");
            foreach (Vector2 point in samples) Require(!Contains(geometry, point), "Route sample lies inside its own obstacle.");

            rect.sizeDelta = new Vector2(400,200); image.preserveAspect = true;
            geometry = Geometry();
            Require(!Contains(geometry, new Vector2(150,0)), "preserveAspect added a collision wall in empty side padding.");
            Require(Contains(geometry, new Vector2(-50,50)), "preserveAspect misplaced the visible hull.");

            rect.sizeDelta = new Vector2(200,200); image.preserveAspect = false;
            rect.anchoredPosition = new Vector2(200,100); rect.localScale = new Vector3(2,.5f,1);
            rect.localRotation = Quaternion.Euler(0,0,37); geometry = Geometry();
            Vector2 WorldPoint(Vector2 local) => world.transform.InverseTransformPoint(rect.TransformPoint(local));
            Require(Contains(geometry, WorldPoint(new Vector2(-50,40)), 3), "Rotation/nonuniform scale lost hull contact.");
            Require(!Contains(geometry, WorldPoint(new Vector2(50,50)), 3), "Rotation/nonuniform scale closed the notch.");

            Type obstacleType = assembly.GetType("MahjongGame.Cosmic.DLWOrbitalObstacle", true);
            var primary = (Behaviour)station.AddComponent(obstacleType);
            var duplicate = (Behaviour)station.AddComponent(obstacleType);
            var configure = obstacleType.GetMethod("Configure", Methods);
            configure.Invoke(primary, new object[] {Vector2.zero, Vector2.one * 500});
            configure.Invoke(duplicate, new object[] {Vector2.zero, Vector2.one * 500});
            obstacleType.GetField("silhouette", Methods).SetValue(primary, Geometry());
            obstacleType.GetField("silhouette", Methods).SetValue(duplicate, Geometry());
            bool Active(Behaviour value) => (bool)obstacleType.GetProperty("IsActive", Methods).GetValue(value);
            Require(Active(primary) && !Active(duplicate), "Same-root legacy ellipses were not suppressed by one silhouette.");
            configure.Invoke(primary, new object[] {Vector2.zero, Vector2.one * 500});
            obstacleType.GetField("silhouette", Methods).SetValue(primary, Geometry());
            Require(Active(primary), "Reconfiguring a compound obstacle disabled every hull component.");
            primary.enabled = false;
            Require(Active(duplicate), "A disabled primary obstacle suppressed the remaining active component.");
            primary.enabled = true;

            fullRect = Sprite.Create(texture, new Rect(0,0,200,200), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            image.sprite = fullRect;
            object[] fallback = {rect, world.GetComponent<RectTransform>(), null};
            Require(!(bool)geometryType.GetMethod("TryCreate", Methods).Invoke(null, fallback), "Untrimmed FullRect quad was falsely claimed as a tight silhouette.");
            Require(!(bool)obstacleType.GetProperty("UsesSpriteSilhouette", Methods).GetValue(primary),
                "Replacing the source sprite left a stale tight profile instead of legacy fallback.");
            Require(Active(primary) && Active(duplicate), "Fallback incorrectly discarded legacy compound shapes.");
            string[] sector34 = {
                "DynastyLegacy/MobileRaster/SlumsHive01/dlw_slums_hive_01_sector_palette_art4_v01",
                "DynastyLegacy/dlw_slums_hive_02_manual_v38",
                "DynastyLegacy/dlw_slums_hive_03_manual_v32",
                "DynastyLegacy/dlw_spy_guild_station_top_v1",
                "DynastyLegacy/MobileRaster/QuietDrain/dlw_quiet_drain_v1_runtime"
            };
            foreach (string resource in sector34)
            {
                Sprite actual = DownloadedResources.Load<Sprite>(resource);
                Require(actual != null, "Actual station art is missing: " + resource);
                bool usable = (bool)geometryType.GetMethod("HasUsableMesh", Methods).Invoke(null, new object[] {actual});
                Debug.Log("[StationSilhouetteCoverage] " + resource + " vertices=" + actual.vertices.Length +
                    " triangles=" + actual.triangles.Length / 3 + " usable=" + usable);
                Require(usable, "Actual station still requires a contour profile: " + resource);
                image.sprite = actual;
                object[] actualProfile = {rect, world.GetComponent<RectTransform>(), null};
                Require((bool)geometryType.GetMethod("TryCreate", Methods).Invoke(null, actualProfile),
                    "Actual station mesh could not be bound to its UI image: " + resource);
            }
            Debug.Log("[StationSilhouetteCollisionCheck] PASS: transparent margins, concavity, clearance exit/re-entry, contact/velocity, route samples, preserveAspect, rotation/scale and FullRect fallback. Device/docking QA separate.");
            FirstCameraLessonCheck.Validate();
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(world);
            UnityEngine.Object.DestroyImmediate(sprite);
            if (fullRect != null) UnityEngine.Object.DestroyImmediate(fullRect);
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    private static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException(message); }
}
#endif
