using System;
using System.Collections.Generic;
using UnityEditor;

namespace MahjongGame.EditorTools
{
    [InitializeOnLoad]
    internal static class DynastyLegacySceneBuildRegistry
    {
        private static readonly string[] RequiredScenePaths =
        {
            "Assets/Scenes/DynastyLegacyWorld.unity",
            "Assets/Scenes/DLW_Slums.unity",
            "Assets/Scenes/DLW_Gate.unity",
            "Assets/Scenes/DLW_CapitalCenter.unity",
            "Assets/Scenes/DLW_ImperialPalace.unity",
            "Assets/Scenes/DLW_LibraryMagicHouse.unity",
            "Assets/Scenes/DLW_ImperialStorage.unity",
            "Assets/Scenes/DLW_MilitaryDistrict.unity",
            "Assets/Scenes/DLW_MilitaryInfirmary.unity",
            "Assets/Scenes/DLW_MercenaryGuild.unity",
            "Assets/Scenes/DLW_DiplomaticDistrict.unity",
            "Assets/Scenes/DLW_RichQuarter.unity",
            "Assets/Scenes/DLW_Market.unity",
            "Assets/Scenes/DLW_MerchantsGuild.unity",
            "Assets/Scenes/DLW_Academies.unity",
            "Assets/Scenes/DLW_SolarCrown.unity",
            "Assets/Scenes/DLW_SacredQuarter.unity",
            "Assets/Scenes/DLW_AlchemyQuarter.unity",
            "Assets/Scenes/DLW_DoctorsGuild.unity",
            "Assets/Scenes/DLW_AlchemistsGuild.unity",
            "Assets/Scenes/DLW_CraftsmenDistrict.unity",
            "Assets/Scenes/DLW_EngineeringSector.unity",
            "Assets/Scenes/DLW_AntNest.unity",
            "Assets/Scenes/DLW_OuterSector101.unity",
            "Assets/Scenes/DLW_OuterSector102.unity",
            "Assets/Scenes/DLW_OuterSector103.unity",
            "Assets/Scenes/DLW_OuterSector104.unity",
            "Assets/Scenes/DLW_OuterSector105.unity",
            "Assets/Scenes/DLW_OuterSector106.unity",
            "Assets/Scenes/DLW_OuterSector107.unity",
            "Assets/Scenes/DLW_OuterSector108.unity",
            "Assets/Scenes/DLW_OuterSector109.unity",
            "Assets/Scenes/DLW_OuterSector110.unity",
            "Assets/Scenes/DLW_OuterSector111.unity",
            "Assets/Scenes/DLW_OuterSector112.unity",
            "Assets/Scenes/DLW_OuterSector113.unity",
            "Assets/Scenes/DLW_OuterSector114.unity",
            "Assets/Scenes/DLW_OuterSector115.unity",
            "Assets/Scenes/DLW_OuterSector116.unity",
            "Assets/Scenes/DLW_OuterSector117.unity",
            "Assets/Scenes/DLW_OuterSector118.unity",
            "Assets/Scenes/DLW_OuterSector119.unity",
            "Assets/Scenes/DLW_OuterSector120.unity",
            "Assets/Scenes/DLW_OuterSector121.unity",
            "Assets/Scenes/DLW_OuterSector122.unity",
            "Assets/Scenes/DLW_OuterSector123.unity",
            "Assets/Scenes/DLW_OuterSector124.unity",
            "Assets/Scenes/DLW_OuterSector125.unity",
            "Assets/Scenes/DLW_OuterSector126.unity",
            "Assets/Scenes/DLW_OuterSector127.unity",
            "Assets/Scenes/DLW_OuterSector128.unity",
            "Assets/Scenes/DLW_OuterSector129.unity",
            "Assets/Scenes/DLW_OuterSector130.unity",
            "Assets/Scenes/DLW_OuterSector131.unity",
            "Assets/Scenes/DLW_OuterSector132.unity",
            "Assets/Scenes/DLW_OuterSector133.unity",
            "Assets/Scenes/DLW_OuterSector134.unity",
            "Assets/Scenes/DLW_OuterSector135.unity",
            "Assets/Scenes/DLW_OuterSector136.unity",
            "Assets/Scenes/DLW_OuterSector137.unity",
            "Assets/Scenes/DLW_OuterSector138.unity",
            "Assets/Scenes/DLW_OuterSector139.unity",
            "Assets/Scenes/DLW_OuterSector140.unity",
            "Assets/Scenes/DLW_OuterSector141.unity",
            "Assets/Scenes/DLW_OuterSector142.unity",
            "Assets/Scenes/DLW_OuterSector143.unity",
            "Assets/Scenes/DLW_CraftsmenGuild.unity",
            "Assets/Scenes/DLW_ResidentialDistrict.unity",
            "Assets/Scenes/DLW_RecreationZone.unity",
            "Assets/Scenes/DLW_Arena.unity",
            "Assets/Scenes/DLW_ResourceFields.unity",
            "Assets/Scenes/DLW_MinersGuild.unity",
            "Assets/Scenes/DLW_Docks.unity",
            "Assets/Scenes/DLW_SailorsGuild.unity",
            "Assets/Scenes/DLW_HerbFields.unity",
            "Assets/Scenes/DLW_HerbalistsGuild.unity",
            "Assets/Scenes/DLW_Stables.unity",
            "Assets/Scenes/DLW_SpyGuild.unity",
            "Assets/Scenes/DLW_ImperialGarrison.unity",
            "Assets/Scenes/DLW_GateGuard.unity",
            "Assets/Scenes/DLW_CityHospital.unity",
            "Assets/Scenes/DLW_Temple.unity",
            "Assets/Scenes/DLW_TreasuryMint.unity",
            "Assets/Scenes/DLW_Prison.unity",
            "Assets/Scenes/DLW_Baths.unity",
            "Assets/Scenes/DLW_Vineyards.unity",
            "Assets/Scenes/DLW_Caravanserai.unity",
            "Assets/Scenes/DLW_Farmlands.unity",
            "Assets/Scenes/DLW_FarmersGuild.unity",
            "Assets/Scenes/DLW_ShadowsQuarter.unity",
            "Assets/Scenes/DLW_ThievesGuild.unity",
            "Assets/Scenes/DLW_DynastyQuarter.unity",
            "Assets/Scenes/DLW_ImperialWall.unity",
            "Assets/Scenes/DLW_CorrosionFront.unity",
            "Assets/Scenes/DLW_ChronicleArchive.unity"
        };

        static DynastyLegacySceneBuildRegistry()
        {
            EditorApplication.delayCall += EnsureRequiredScenes;
        }

        private static void EnsureRequiredScenes()
        {
            if (string.Equals(Environment.GetEnvironmentVariable("SYMBIOSIS_FULL_CONTENT_THIN_BUILD"), "1", StringComparison.Ordinal))
            {
                UnityEngine.Debug.Log("[DynastyLegacy] Scene registry skipped for full thin-content build.");
                return;
            }
            EditorBuildSettingsScene[] current = EditorBuildSettings.scenes;
            List<EditorBuildSettingsScene> merged = new List<EditorBuildSettingsScene>(current.Length + RequiredScenePaths.Length);
            HashSet<string> required = new HashSet<string>(RequiredScenePaths, StringComparer.OrdinalIgnoreCase);
            HashSet<string> present = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool changed = false;

            for (int i = 0; i < current.Length; i++)
            {
                EditorBuildSettingsScene scene = current[i];
                if (required.Contains(scene.path) && !scene.enabled)
                {
                    merged.Add(new EditorBuildSettingsScene(scene.path, true));
                    changed = true;
                }
                else
                {
                    merged.Add(scene);
                }
                present.Add(scene.path);
            }

            for (int i = 0; i < RequiredScenePaths.Length; i++)
            {
                string path = RequiredScenePaths[i];
                if (present.Contains(path))
                    continue;
                merged.Add(new EditorBuildSettingsScene(path, true));
                present.Add(path);
                changed = true;
            }

            if (!changed)
                return;

            EditorBuildSettings.scenes = merged.ToArray();
            UnityEngine.Debug.Log("[DynastyLegacy] Build Settings synchronized: " + RequiredScenePaths.Length + " required world scenes.");
        }
    }
}

