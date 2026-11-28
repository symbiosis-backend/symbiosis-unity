#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Explicit editor-only render check. Does not enter Play Mode, load scenes, or initialize game services.
public static class DLWArcadeTransitionCheck
{
    const string Output = "Temp/LastLightArcadeTransitionCheck";
    const int Layer = 31;

    [MenuItem("Tools/Dynasty Legacy/Check Corrosion Arcade Transition")]
    static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Run transition check from Edit Mode.");
        Directory.CreateDirectory(Output);
        var report = new StringBuilder("DLW arcade transition render check; editor-only, no Play Mode or scene changes.\n");
        GameObject canvasRoot = null, cameraRoot = null, lidsRoot = null;
        try
        {
            canvasRoot = new GameObject("DLWArcadeTransitionCheckCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasRoot.hideFlags = HideFlags.HideAndDontSave;
            SetLayer(canvasRoot, Layer);
            var canvas = canvasRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            var scaler = canvasRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1600, 900);
            cameraRoot = new GameObject("DLWArcadeTransitionCheckCamera", typeof(Camera));
            cameraRoot.hideFlags = HideFlags.HideAndDontSave; cameraRoot.layer = Layer;
            var camera = cameraRoot.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.27f, .12f, .34f, 1f);
            camera.orthographic = true; camera.nearClipPlane = .1f; camera.farClipPlane = 100f; camera.transform.position = new Vector3(0, 0, -10);
            camera.cullingMask = 1 << Layer; canvas.worldCamera = camera; canvas.planeDistance = 1f;

            var room = new GameObject("ActualLastLightArcadeRoom", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            room.gameObject.hideFlags = HideFlags.HideAndDontSave; room.transform.SetParent(canvasRoot.transform, false); SetLayer(room.gameObject, Layer);
            Stretch(room.rectTransform); room.sprite = Resources.Load<Sprite>("DynastyLegacy/dlw_lastlight_entertainment_arcade_v12"); room.preserveAspect = true;
            if (room.sprite == null) throw new InvalidOperationException("Installed Last Light arcade room sprite is missing.");

            var baseline = Render(camera, "room", report);
            Type type = Type.GetType("MahjongGame.Cosmic.DLWArcadeEyelidsGraphic, Assembly-CSharp", true);
            lidsRoot = new GameObject("ActualClosingEyelids", typeof(RectTransform), typeof(CanvasRenderer), type);
            lidsRoot.hideFlags = HideFlags.HideAndDontSave; lidsRoot.transform.SetParent(canvasRoot.transform, false); SetLayer(lidsRoot, Layer);
            Stretch(lidsRoot.GetComponent<RectTransform>());
            var graphic = lidsRoot.GetComponent(type);
            ((Graphic)graphic).color = Color.black; ((Graphic)graphic).raycastTarget = false;
            var closure = type.GetProperty("Closure", BindingFlags.Instance | BindingFlags.NonPublic);
            if (closure == null) throw new MissingMemberException(type.FullName, "Closure");

            closure.SetValue(graphic, 0f, null);
            var open = Render(camera, "closure-0", report);
            CheckSame(baseline, open, "Closure 0 changed the room image.");
            report.AppendLine("PASS: closure 0 leaves room pixels unchanged.");

            closure.SetValue(graphic, .5f, null);
            var half = Render(camera, "closure-050", report);
            const int width = 1600, height = 900;
            Check(!Black(half[(height / 2) * width + width / 2]), "Closure .5 central aperture is closed.");
            Check(Black(half[(int)(height * .9f) * width + width / 2]) && Black(half[(int)(height * .1f) * width + width / 2]), "Closure .5 did not blacken both eyelids.");
            report.AppendLine("PASS: closure .5 has central aperture and black top/bottom eyelids.");

            closure.SetValue(graphic, 1f, null);
            var closed = Render(camera, "closure-1", report);
            for (int i = 0; i < closed.Length; i++) Check(Black(closed[i]), "Closure 1 leaked a non-black pixel at index " + i + ".");
            report.AppendLine("PASS: closure 1 is black across all 1,440,000 pixels.");
            report.AppendLine("RESULT: PASS");
        }
        catch (Exception error)
        {
            report.AppendLine("FAIL\n" + error); throw;
        }
        finally
        {
            File.WriteAllText(Path.Combine(Output, "report.txt"), report.ToString());
            if (lidsRoot != null) UnityEngine.Object.DestroyImmediate(lidsRoot);
            if (canvasRoot != null) UnityEngine.Object.DestroyImmediate(canvasRoot);
            if (cameraRoot != null) UnityEngine.Object.DestroyImmediate(cameraRoot);
            Debug.Log("[DLWArcadeTransitionCheck] Report: " + Path.Combine(Output, "report.txt"));
        }
    }

    static Color32[] Render(Camera camera, string name, StringBuilder report)
    {
        const int width = 1600, height = 900;
        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
        var previous = RenderTexture.active;
        try
        {
            camera.targetTexture = rt; Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = rt;
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0); texture.Apply(false, false);
            File.WriteAllBytes(Path.Combine(Output, name + ".png"), texture.EncodeToPNG());
            report.AppendLine("Rendered " + name + ".png");
            return texture.GetPixels32();
        }
        finally
        {
            RenderTexture.active = previous; camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(texture); UnityEngine.Object.DestroyImmediate(rt);
        }
    }

    static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
    static void SetLayer(GameObject target, int layer) { target.layer = layer; foreach (Transform child in target.transform) SetLayer(child.gameObject, layer); }
    static bool Black(Color32 pixel) { return pixel.r == 0 && pixel.g == 0 && pixel.b == 0; }
    static void CheckSame(Color32[] a, Color32[] b, string error) { if (a.Length != b.Length) throw new InvalidOperationException(error); for (int i = 0; i < a.Length; i++) if (!a[i].Equals(b[i])) throw new InvalidOperationException(error + " Pixel " + i + " differs."); }
    static void Check(bool condition, string error) { if (!condition) throw new InvalidOperationException(error); }
}
#endif
