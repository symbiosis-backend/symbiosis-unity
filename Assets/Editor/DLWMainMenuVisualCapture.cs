#if UNITY_EDITOR
using System.IO;
using MahjongGame.Cosmic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Opt-in Game-view capture. Never starts Play, changes scenes or invokes navigation.
[InitializeOnLoad]
internal static class DLWMainMenuVisualCapture
{
    private const string Request = "Temp/dlw-menu-capture.request";
    private const string Report = "Temp/dlw-menu-capture.txt";
    private static int phase;
    private static double next;

    static DLWMainMenuVisualCapture() { EditorApplication.update += Tick; }

    [MenuItem("Tools/Dynasty Legacy/Capture Main Menu")]
    private static void RequestCapture()
    {
        Directory.CreateDirectory("Temp");
        File.WriteAllText(Request, "capture");
    }

    private static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
            EditorApplication.timeSinceStartup < next || !File.Exists(Request)) return;
        next = EditorApplication.timeSinceStartup + 0.5;
        if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().name != "DynastyLegacy")
        {
            Finish("Capture requires Play Mode in DynastyLegacy. No scene or play state changed.");
            return;
        }

        if (phase == 0)
        {
            var menu = Object.FindAnyObjectByType<DLWAnimatedMainMenuRuntime>();
            if (menu == null) { Finish("Main menu runtime not found."); return; }
            if (File.ReadAllText(Request).Trim() == "refresh")
            {
                // Explicit request refreshes only the generated presentation host.
                Object.Destroy(menu.gameObject);
                phase = 1;
                next += 0.5;
                return;
            }
            phase = 2;
        }

        if (phase == 1)
        {
            new GameObject("DLWAnimatedMainMenuRuntime").AddComponent<DLWAnimatedMainMenuRuntime>();
            phase = 2;
            next += 2;
            return;
        }

        if (phase == 2)
        {
            Directory.CreateDirectory("Temp/MenuReview");
            ScreenCapture.CaptureScreenshot(Path.GetFullPath("Temp/MenuReview/main-menu-v3.png"));
            phase = 3;
            next += 2;
            return;
        }

        if (File.Exists("Temp/MenuReview/main-menu-v3.png"))
            Finish("Captured actual Game view: Temp/MenuReview/main-menu-v3.png; " + Screen.width + "x" + Screen.height);
        else
            Finish("Screenshot requested, but Game view has not produced a frame yet.");
    }

    private static void Finish(string result)
    {
        File.WriteAllText(Report, result);
        File.Delete(Request);
        phase = 0;
    }
}
#endif
