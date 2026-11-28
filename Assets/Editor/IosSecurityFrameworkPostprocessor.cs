#if UNITY_EDITOR && UNITY_IOS
using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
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
        ValidateGeneratedProject(projectPath);
    }

    // Reject the importer-style linker output observed in Build 11.
    // Xcode accepts -framework Security, but interprets -framework Security.framework
    // as a search for Security.framework.framework. Link the system framework through PBXProject
    // instead, then fail the export if an importer regression restores the invalid flag.
    internal static void ValidateGeneratedProject(string projectPath)
    {
        if (string.IsNullOrWhiteSpace(projectPath) || !File.Exists(projectPath))
            throw new BuildFailedException("iOS Security framework postprocess could not read project.pbxproj.");

        ValidateProjectText(File.ReadAllText(projectPath));
    }

    internal static void ValidateProjectText(string projectText)
    {
        if (string.IsNullOrWhiteSpace(projectText) ||
            !Regex.IsMatch(projectText,
                @"path\s*=\s*System/Library/Frameworks/Security\.framework\s*;",
                RegexOptions.CultureInvariant | RegexOptions.IgnoreCase))
        {
            throw new BuildFailedException(
                "iOS Security.framework is not linked through the SDK framework reference in UnityFramework.");
        }

        MatchCollection linkerSettings = Regex.Matches(projectText,
            @"OTHER_LDFLAGS\s*=\s*(?<value>\([^;]*\)|[^;]*);",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase | RegexOptions.Singleline);
        foreach (Match setting in linkerSettings)
        {
            if (Regex.IsMatch(setting.Groups["value"].Value,
                    @"[""]?-framework[""]?\s*,?\s*[""]?Security\.framework[""]?",
                    RegexOptions.CultureInvariant | RegexOptions.IgnoreCase))
            {
                throw new BuildFailedException(
                    "Invalid iOS linker flag '-framework Security.framework'. Clear the plug-in FrameworkDependencies metadata; PBXProject links Security.framework.");
            }
        }
    }
}
#endif
