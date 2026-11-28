#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class AppStoreScreenshotBuild
{
    private const string DefaultOutputPath = "Builds/AppStoreScreenshot/Windows/DLSymbiosis.exe";

    public static void BuildWindowsPreview()
    {
        string[] scenes = EditorBuildSettings.scenes
            .Where(scene => scene.enabled && File.Exists(scene.path))
            .Select(scene => scene.path)
            .ToArray();

        if (scenes.Length == 0)
            throw new InvalidOperationException("No enabled scenes found in EditorBuildSettings.");

        string projectRoot = Directory.GetParent(UnityEngine.Application.dataPath)?.FullName
                             ?? Directory.GetCurrentDirectory();
        string outputPath = Path.GetFullPath(Path.Combine(projectRoot, DefaultOutputPath));
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath) ?? projectRoot);

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outputPath,
            target = BuildTarget.StandaloneWindows64,
            subtarget = (int)StandaloneBuildSubtarget.Player,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("App Store screenshot preview build failed: " + report.summary.result);

        UnityEngine.Debug.Log("[AppStoreScreenshotBuild] Windows preview built at " + outputPath);
    }
}
#endif
