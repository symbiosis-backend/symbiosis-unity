#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Opt-in local presentation check. Does not enter Play, dock, or send station actions.
public static class DLWWarmSeamLobbyInstallCheck
{
    [MenuItem("Tools/Dynasty Legacy/Check Warm Seam Lobby Art")]
    public static void Run()
    {
        if (EditorApplication.isPlaying)
            throw new InvalidOperationException("Run the isolated lobby check outside Play Mode.");
        const string output = "Temp/WarmSeamInstall";
        Directory.CreateDirectory(output);
        Type runtime = Type.GetType("MahjongGame.Cosmic.DLWMissingChildQuest, Assembly-CSharp", true);
        Type stepType = runtime.GetNestedType("Step", BindingFlags.NonPublic);
        var host = new GameObject("WarmSeamInstallCheck", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var cameraObject = new GameObject("WarmSeamCheckCamera", typeof(Camera));
        try
        {
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.025f, .025f, .025f);
            camera.orthographic = true;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 1000f;
            camera.transform.position = new Vector3(0, 0, -100);
            var canvas = host.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10;
            Component controller = host.AddComponent(runtime);
            runtime.GetField("ui", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(controller, (RectTransform)host.transform);
            runtime.GetField("slums", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(controller, true);
            object step = Activator.CreateInstance(stepType, true);
            stepType.GetField("station").SetValue(step, "SlumsHive01");
            stepType.GetField("name").SetValue(step, "Rada Kel");
            stepType.GetField("portrait").SetValue(step, "female_11");
            runtime.GetMethod("OpenSlumsStation", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(controller, new[] { step, (object)false });
            var station = (RectTransform)runtime.GetField("slumsStationWindow", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(controller);
            var artwork = station.Find("WarmSeamLobbyViewport/WarmSeamLobbyArt") as RectTransform;
            if (artwork == null) throw new InvalidOperationException("Missing lobby artwork/fallback used.");
            var viewport = artwork.parent;
            foreach (string surface in new[] { "GlassSurface", "StationBackdrop" })
                if (station.Find(surface) is Transform shell && shell.GetSiblingIndex() >= viewport.GetSiblingIndex())
                    throw new InvalidOperationException("Shell surface covers lobby artwork: " + surface);
            foreach (string header in new[] { "Title", "CloseBounds", "MinimizeBounds" })
                if (station.Find(header) is Transform control && control.GetSiblingIndex() <= viewport.GetSiblingIndex())
                    throw new InvalidOperationException("Lobby artwork covers header: " + header);
            var image = artwork.GetComponent<Image>();
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(image.sprite));
            if (importer.spriteImportMode != SpriteImportMode.Single || image.sprite.rect.size != new Vector2(1600, 900))
                throw new InvalidOperationException("Incorrect sprite import/dimensions.");
            if (image.raycastTarget) throw new InvalidOperationException("Artwork intercepts input.");
            foreach (string name in new[] { "Conversation", "HiveService", "Work" })
            {
                if (artwork.Find(name)?.GetComponent<Button>() == null || station.Find(name) != null)
                    throw new InvalidOperationException("Missing or duplicated station card: " + name);
            }
            var notes = "Actual OpenSlumsStation root, Editor camera render; not a docked Play Mode session.\n";
            foreach (Vector2Int size in new[] { new Vector2Int(1600, 900), new Vector2Int(1600, 720) })
            {
                var rt = new RenderTexture(size.x, size.y, 24);
                camera.targetTexture = rt;
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)host.transform);
                Canvas.ForceUpdateCanvases();
                foreach (var text in station.GetComponentsInChildren<TMP_Text>()) text.ForceMeshUpdate();
                Canvas.ForceUpdateCanvases();
                float ratio = artwork.rect.width / artwork.rect.height;
                if (Mathf.Abs(ratio - 16f / 9f) > .005f) throw new InvalidOperationException("Artwork stretched.");
                foreach (string name in new[] { "Conversation", "HiveService", "Work" })
                {
                    var card = (RectTransform)artwork.Find(name);
                    if (card.anchorMin.x < 0 || card.anchorMax.x > 1 || card.anchorMin.y < 0 || card.anchorMax.y > 1)
                        throw new InvalidOperationException("Card outside artwork: " + name);
                    if (card.sizeDelta != new Vector2(72, 72) ||
                        card.Find("InteractionIcon")?.GetComponent<Image>()?.sprite == null)
                        throw new InvalidOperationException("Missing compact interaction icon: " + name);
                    var bubbles = artwork.Find(name + "Bubbles");
                    var focus = artwork.Find(name + "Focus")?.GetComponent<Image>();
                    if (bubbles == null || bubbles.gameObject.activeSelf || focus == null ||
                        focus.sprite == null || focus.raycastTarget || focus.gameObject.activeSelf)
                        throw new InvalidOperationException("Invalid initially hidden bubble/focus: " + name);
                    var label = bubbles.Find(name + "Action").GetComponentInChildren<TMP_Text>(true);
                    label.ForceMeshUpdate(true);
                    notes += size + " " + name + ": " + label.text + ", overflow=" + label.isTextOverflowing + "\n";
                    if (label.isTextOverflowing) throw new InvalidOperationException("Card label overflow: " + name);
                }
                camera.Render();
                RenderTexture.active = rt;
                var capture = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
                capture.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
                capture.Apply();
                File.WriteAllBytes(output + "/lobby-" + size.x + "x" + size.y + ".png", capture.EncodeToPNG());
                RenderTexture.active = null;
                camera.targetTexture = null;
                UnityEngine.Object.DestroyImmediate(capture);
                UnityEngine.Object.DestroyImmediate(rt);
            }
            File.WriteAllText(output + "/report.txt", "PASS\n" + notes);
            Debug.Log("[WarmSeamInstall] PASS: imported v101, actual root/card layout, two landscape camera renders.");
        }
        catch (Exception error)
        {
            File.WriteAllText(output + "/report.txt", "FAIL\n" + error);
            Debug.LogException(error);
            throw;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
            UnityEngine.Object.DestroyImmediate(cameraObject);
        }
    }
}
#endif
