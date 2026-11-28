#if UNITY_EDITOR && UNITY_IOS
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

public static class IosSecurityFrameworkPostprocessorCheck
{
    [MenuItem("Tools/Dynasty Legacy/iOS/Validate Security Framework Postprocessor")]
    public static void Validate()
    {
        const string goodProject = @"
            path = System/Library/Frameworks/Security.framework;
            OTHER_LDFLAGS = (
                ""-framework"",
                ""Security"",
            );
        ";
        IosSecurityFrameworkPostprocessor.ValidateProjectText(goodProject);

        ExpectInvalid(@"
            path = System/Library/Frameworks/Security.framework;
            OTHER_LDFLAGS = (""-framework"", ""Security.framework"");
        ");
        ExpectInvalid(@"
            path = System/Library/Frameworks/Security.framework;
            OTHER_LDFLAGS = -framework Security.framework;
        ");
        ExpectInvalid(@"OTHER_LDFLAGS = (""-framework"", ""Security"");");
        Debug.Log("[IosSecurityFrameworkPostprocessorCheck] PASS: valid SDK linkage accepted; invalid importer-style framework suffix and missing SDK reference rejected.");
    }

    private static void ExpectInvalid(string projectText)
    {
        try
        {
            IosSecurityFrameworkPostprocessor.ValidateProjectText(projectText);
        }
        catch (BuildFailedException)
        {
            return;
        }

        throw new BuildFailedException("Security framework guard accepted an invalid generated PBX project.");
    }
}
#endif
