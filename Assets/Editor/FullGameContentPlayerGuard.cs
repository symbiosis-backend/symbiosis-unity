#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

// Prevent a future direct Android player build from silently re-embedding migrated content.
internal sealed class FullGameContentPlayerGuard : IPreprocessBuildWithReport
{
    private const string EmbeddedManifest = "Assets/Resources/Content/full-game-content.json";
    public int callbackOrder => -950;

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != UnityEditor.BuildTarget.Android || !File.Exists(EmbeddedManifest)) return;
        if (!string.Equals(Environment.GetEnvironmentVariable("SYMBIOSIS_FULL_CONTENT_THIN_BUILD"), "1", StringComparison.Ordinal))
            throw new BuildFailedException("Full remote-content manifest detected. Use an isolated FullGameContentBuild.BuildThinTestApk build (SYMBIOSIS_FULL_CONTENT_THIN_BUILD=1); direct Android builds are blocked to prevent a fat APK.");
        FullGameContentBuild.Validate();
    }
}
#endif
