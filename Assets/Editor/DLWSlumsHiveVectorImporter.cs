using UnityEditor;
using Unity.VectorGraphics;
using Unity.VectorGraphics.Editor;

// This configures the authored station vector resources during normal Unity asset import.
// It does not launch Play Mode, tests, builds or change other SVG assets.
internal sealed class DLWSlumsHiveVectorImporter : AssetPostprocessor
{
    private const string StationPath = "Assets/Resources/DynastyLegacy/dlw_slums_hive_01_manual_v43.svg";
    private const string HiveLayerFolder = "Assets/Resources/DynastyLegacy/Hive01VectorV43/";
    private const string Hive02LayerFolder = "Assets/Resources/DynastyLegacy/Hive02VectorV38/";
    private const string Hive03LayerFolder = "Assets/Resources/DynastyLegacy/Hive03VectorV32/";
    private const string CopperTowerLayerFolder = "Assets/Resources/DynastyLegacy/CopperTowerV157/";
    private const string CopperTowerV186LayerFolder = "Assets/Resources/DynastyLegacy/CopperTowerV186/";
    private const string PostalLayerFolder = "Assets/Resources/DynastyLegacy/PostalStorageV114/";
    private const string QuietDrainLayerFolder = "Assets/Resources/DynastyLegacy/QuietDrainExteriorV1/";
    private const string SlumsSystemsMenuFolder = "Assets/Resources/DynastyLegacy/SlumsSystemsMenuV06/";
    private const string FirstPageV08Folder = "Assets/Resources/DynastyLegacy/FirstPageV08/";
    private const string ResidentialHiveV16Folder = "Assets/Resources/DynastyLegacy/ResidentialHiveV16/";
    private const string LongStopTavernV12Folder = "Assets/Resources/DynastyLegacy/LongStopTavernV12/";
    private const string FutureHomeV12Folder = "Assets/Resources/DynastyLegacy/FutureHomeV12/";
    private const string EmploymentBureauV10Folder = "Assets/Resources/DynastyLegacy/EmploymentBureauV10/";
    private const string UnityChamberV14Folder = "Assets/Resources/DynastyLegacy/UnityChamberV14/";
    private const string CitizenshipChamberV18Folder = "Assets/Resources/DynastyLegacy/CitizenshipChamberV18/";
    private const string FamilyCryoArchiveV10Folder = "Assets/Resources/DynastyLegacy/FamilyCryoArchiveV10/";
    private const string SlumsWorldMenuFolder = "Assets/Resources/DynastyLegacy/SlumsWorldMenuV22/";
    private const string AsyaCollectorHudFolder = "Assets/Resources/DynastyLegacy/AsyaCollectorHudV2/";
    private const string AsyaCollectorLayerFolder = "Assets/Resources/DynastyLegacy/AsyaCollectorV10/";
    private const string PersonalAirlockLayerFolder = "Assets/Resources/DynastyLegacy/PersonalAirlockVectorV28/";
    private const string WarmCircuitLayerFolder = "Assets/Resources/DynastyLegacy/WarmCircuitExteriorV47/";
    private const string LastLightLayerFolder = "Assets/Resources/DynastyLegacy/LastLightExteriorV108/";
    private const string BlindBeaconLayerFolder = "Assets/Resources/DynastyLegacy/BlindBeaconExteriorV56/";

    private const string ScrapCapsuleLayerFolder = "Assets/Resources/DynastyLegacy/ScrapCapsuleV33/";
    private const string GranaryStationLayerFolder = "Assets/Resources/DynastyLegacy/GranaryStationV10/";
    private const string FoodCropsStationLayerFolder = "Assets/Resources/DynastyLegacy/FoodCropsStationV10/";
    private const string TechnicalCropsStationLayerFolder = "Assets/Resources/DynastyLegacy/TechnicalCropsStationV03/";
    private const string MedicinalCropsStationLayerFolder = "Assets/Resources/DynastyLegacy/MedicinalCropsStationV09/";
    private const string ImperialCargoLayerFolder = "Assets/Resources/DynastyLegacy/ImperialCargoV12/";
    private const string ImperialBiocargoLayerFolder = "Assets/Resources/DynastyLegacy/ImperialBiocargoV09/";
    private const string ImperialWaterIceLayerFolder = "Assets/Resources/DynastyLegacy/ImperialWaterIceV06/";
    private const string WhiteSourceStationV10LayerFolder = "Assets/Resources/DynastyLegacy/WhiteSourceStationV10/";
    private const string ThawStationV21LayerFolder = "Assets/Resources/DynastyLegacy/ThawStationV21/";
    private const string ColdCircuitStationV25LayerFolder = "Assets/Resources/DynastyLegacy/ColdCircuitStationV25/";
    private const string ImperialPatrolLayerFolder = "Assets/Resources/DynastyLegacy/ImperialPatrolV27/";
    private const string BoboFreighterLayerFolder = "Assets/Resources/DynastyLegacy/BoboFreighterV29/";

    private void OnPreprocessAsset()
    {
        if (assetPath.StartsWith(ResidentialHiveV16Folder) || assetPath.StartsWith(LongStopTavernV12Folder) || assetPath.StartsWith(FutureHomeV12Folder) || assetPath.StartsWith(EmploymentBureauV10Folder) || assetPath.StartsWith(UnityChamberV14Folder) || assetPath.StartsWith(CitizenshipChamberV18Folder) || assetPath.StartsWith(FamilyCryoArchiveV10Folder))
        {
            SVGImporter residentialImporter = assetImporter as SVGImporter;
            if (residentialImporter != null) Configure(residentialImporter);
            return;
        }
        if (assetPath != StationPath && !assetPath.StartsWith(SlumsSystemsMenuFolder) && !assetPath.StartsWith(FirstPageV08Folder) && !assetPath.StartsWith(SlumsWorldMenuFolder) && !assetPath.StartsWith(HiveLayerFolder) && !assetPath.StartsWith(Hive02LayerFolder) && !assetPath.StartsWith(Hive03LayerFolder) &&
            !assetPath.StartsWith(PostalLayerFolder) && !assetPath.StartsWith(CopperTowerLayerFolder) && !assetPath.StartsWith(CopperTowerV186LayerFolder) && !assetPath.StartsWith(QuietDrainLayerFolder) &&
            !assetPath.StartsWith(AsyaCollectorLayerFolder) && !assetPath.StartsWith(AsyaCollectorHudFolder) && !assetPath.StartsWith(PersonalAirlockLayerFolder) &&
            !assetPath.StartsWith(WarmCircuitLayerFolder) && !assetPath.StartsWith(LastLightLayerFolder) &&
            !assetPath.StartsWith(ImperialCargoLayerFolder) && !assetPath.StartsWith(ImperialBiocargoLayerFolder) && !assetPath.StartsWith(ImperialWaterIceLayerFolder) && !assetPath.StartsWith(WhiteSourceStationV10LayerFolder) && !assetPath.StartsWith(ThawStationV21LayerFolder) && !assetPath.StartsWith(ColdCircuitStationV25LayerFolder) && !assetPath.StartsWith(ImperialPatrolLayerFolder) && !assetPath.StartsWith(BlindBeaconLayerFolder) && !assetPath.StartsWith(BoboFreighterLayerFolder) && !assetPath.StartsWith(ScrapCapsuleLayerFolder) && !assetPath.StartsWith(GranaryStationLayerFolder) && !assetPath.StartsWith(FoodCropsStationLayerFolder) && !assetPath.StartsWith(MedicinalCropsStationLayerFolder) && !assetPath.StartsWith(TechnicalCropsStationLayerFolder)) return;
        SVGImporter importer = assetImporter as SVGImporter;
        if (importer != null) Configure(importer);
    }

    [InitializeOnLoadMethod]
    private static void ScheduleStationImport()
    {
        EditorApplication.delayCall += EnsureStationImport;
    }

    private static void EnsureStationImport()
    {
        EnsureImport(StationPath);
        EnsureFolderImports(ResidentialHiveV16Folder);
        EnsureFolderImports(LongStopTavernV12Folder);
        EnsureFolderImports(FutureHomeV12Folder);
        EnsureFolderImports(EmploymentBureauV10Folder);
        EnsureFolderImports(UnityChamberV14Folder);
        EnsureFolderImports(CitizenshipChamberV18Folder);
        EnsureFolderImports(FamilyCryoArchiveV10Folder);
        EnsureFolderImports(SlumsWorldMenuFolder);
        EnsureFolderImports(FirstPageV08Folder);
        EnsureFolderImports(SlumsSystemsMenuFolder);
        EnsureFolderImports(HiveLayerFolder);
        EnsureFolderImports(Hive02LayerFolder);
        EnsureFolderImports(Hive03LayerFolder);
        EnsureFolderImports(PostalLayerFolder);
        EnsureFolderImports(CopperTowerLayerFolder);
        EnsureFolderImports(CopperTowerV186LayerFolder);
        EnsureFolderImports(QuietDrainLayerFolder);
        EnsureFolderImports(AsyaCollectorLayerFolder);
        EnsureFolderImports(AsyaCollectorHudFolder);
        EnsureFolderImports(PersonalAirlockLayerFolder);
        EnsureFolderImports(WarmCircuitLayerFolder);
        EnsureFolderImports(LastLightLayerFolder);
        EnsureFolderImports(BlindBeaconLayerFolder);
        EnsureFolderImports(ImperialCargoLayerFolder);
        EnsureFolderImports(ImperialBiocargoLayerFolder);
        EnsureFolderImports(ImperialWaterIceLayerFolder);
        EnsureFolderImports(WhiteSourceStationV10LayerFolder);
        EnsureFolderImports(ThawStationV21LayerFolder);
        EnsureFolderImports(ColdCircuitStationV25LayerFolder);
        EnsureFolderImports(ImperialPatrolLayerFolder);
        EnsureFolderImports(BoboFreighterLayerFolder);
        EnsureFolderImports(ScrapCapsuleLayerFolder);
        EnsureFolderImports(GranaryStationLayerFolder);
        EnsureFolderImports(FoodCropsStationLayerFolder);
        EnsureFolderImports(MedicinalCropsStationLayerFolder);
        EnsureFolderImports(TechnicalCropsStationLayerFolder);
    }

    private static void EnsureFolderImports(string folder)
    {
        // Historical art may be archived outside Assets; don't query missing import roots.
        if (!AssetDatabase.IsValidFolder(folder.TrimEnd('/'))) return;
        foreach (string guid in AssetDatabase.FindAssets("", new[] { folder.TrimEnd('/') }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.EndsWith(".svg", System.StringComparison.OrdinalIgnoreCase)) EnsureImport(path);
        }
    }

    private static void EnsureImport(string path)
    {
        SVGImporter importer = AssetImporter.GetAtPath(path) as SVGImporter;
        if (importer == null || IsConfigured(importer)) return;
        Configure(importer);
        importer.SaveAndReimport();
    }

    private static bool IsConfigured(SVGImporter importer)
    {
        return importer.SvgType == SVGType.VectorSprite && importer.SvgPixelsPerUnit == 100f &&
            importer.GradientResolution == 128 && importer.ViewportOptions == ViewportOptions.PreserveViewport &&
            importer.AdvancedMode && importer.MaxCordDeviationEnabled && importer.MaxCordDeviation == 1f &&
            importer.MaxTangentAngleEnabled && importer.MaxTangentAngle == 0.3f && importer.StepDistance == 20f;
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


