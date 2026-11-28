using UnityEditor;
using Unity.VectorGraphics;
using Unity.VectorGraphics.Editor;

// Restricted to this collection; other chats' importer lists remain untouched.
internal sealed class DLWArgusPatrolOutpostV31Importer : AssetPostprocessor
{
    private const string Folder = "Assets/Resources/DynastyLegacy/ArgusPatrolOutpostV31/";
    private void OnPreprocessAsset()
    {
        if (!assetPath.StartsWith(Folder) || !assetPath.EndsWith(".svg")) return;
        if (assetImporter is SVGImporter importer) Configure(importer);
    }
    [InitializeOnLoadMethod]
    private static void ScheduleImport() { EditorApplication.delayCall += EnsureImports; }
    private static void EnsureImports()
    {
        foreach (string guid in AssetDatabase.FindAssets("", new[] { Folder.TrimEnd('/') }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".svg")) continue;
            SVGImporter importer = AssetImporter.GetAtPath(path) as SVGImporter;
            if (importer == null || (importer.SvgType == SVGType.VectorSprite &&
                importer.SvgPixelsPerUnit == 100f && importer.GradientResolution == 128 &&
                importer.ViewportOptions == ViewportOptions.PreserveViewport && importer.AdvancedMode &&
                importer.StepDistance == 20f && importer.MaxCordDeviationEnabled && importer.MaxCordDeviation == 1f &&
                importer.MaxTangentAngleEnabled && importer.MaxTangentAngle == 0.3f)) continue;
            Configure(importer);
            importer.SaveAndReimport();
        }
    }
    private static void Configure(SVGImporter importer)
    {
        importer.SvgType = SVGType.VectorSprite;
        importer.SvgPixelsPerUnit = 100f;
        importer.GradientResolution = 128;
        importer.ViewportOptions = ViewportOptions.PreserveViewport;
        importer.AdvancedMode = true;
        importer.StepDistance = 20f;
        importer.MaxCordDeviationEnabled = true;
        importer.MaxCordDeviation = 1f;
        importer.MaxTangentAngleEnabled = true;
        importer.MaxTangentAngle = 0.3f;
    }
}
