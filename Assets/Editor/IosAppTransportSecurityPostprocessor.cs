#if UNITY_EDITOR && UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

// Scope AdMob's HTTP creative exceptions to media/web content. Gameplay and
// downloadable content use HTTPS; do not inherit the shared project's broad ATS opt-out.
public static class IosAppTransportSecurityPostprocessor
{
    [PostProcessBuild(1100)]
    public static void Configure(BuildTarget target, string pathToBuiltProject)
    {
        if (target != BuildTarget.iOS) return;
        string path = Path.Combine(pathToBuiltProject, "Info.plist");
        var plist = new PlistDocument();
        plist.ReadFromFile(path);
        Apply(plist);
        plist.WriteToFile(path);
    }

    internal static void Apply(PlistDocument plist)
    {
        PlistElementDict ats;
        if (plist.root.values.TryGetValue("NSAppTransportSecurity", out var existing))
        {
            ats = existing as PlistElementDict;
            if (ats == null)
                throw new BuildFailedException("NSAppTransportSecurity must be a dictionary.");
        }
        else ats = plist.root.CreateDict("NSAppTransportSecurity");

        // Google AdMob iOS ATS guidance requires these scoped creative exceptions.
        // Explicit per-domain settings, if present, are preserved for separate review.
        ats.SetBoolean("NSAllowsArbitraryLoads", false);
        ats.SetBoolean("NSAllowsArbitraryLoadsForMedia", true);
        ats.SetBoolean("NSAllowsArbitraryLoadsInWebContent", true);
    }
}
#endif
