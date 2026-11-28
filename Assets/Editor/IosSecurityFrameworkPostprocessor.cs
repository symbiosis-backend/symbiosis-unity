#if UNITY_EDITOR && UNITY_IOS
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

// Explicitly link Security for the Keychain bridge in UnityFramework. Do not rely on
// importer metadata alone because the native plug-in is compiled into this target.
public static class IosSecurityFrameworkPostprocessor
{
    [PostProcessBuild(1000)]
    public static void LinkSecurityFramework(BuildTarget target, string pathToBuiltProject)
    {
        if (target != BuildTarget.iOS)
            return;

        string projectPath = PBXProject.GetPBXProjectPath(pathToBuiltProject);
        var project = new PBXProject();
        project.ReadFromFile(projectPath);
        project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), "Security.framework", false);
        project.WriteToFile(projectPath);
    }
}
#endif
