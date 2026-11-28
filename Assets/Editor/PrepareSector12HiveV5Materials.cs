using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class PrepareSector12HiveV5Materials
{
    private const string FbxPath = "Assets/Resources/DynastyLegacy/3D/DLW_Sector12_ResidentialHive_v5.fbx";
    private const string MaterialFolder = "Assets/Art/DynastyLegacy/3D/Sector12/ResidentialHive/UnityMaterialsV5";
    private const string TextureFolder = "Assets/Art/DynastyLegacy/3D/Sector12/ResidentialHive/TexturesV4";
    private static bool autoPrepareAttempted;

    [InitializeOnLoadMethod]
    private static void ScheduleAutoPrepare()
    {
        EditorApplication.delayCall += AutoPrepare;
    }

    private static void AutoPrepare()
    {
        if (autoPrepareAttempted || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += AutoPrepare;
            return;
        }
        autoPrepareAttempted = true;
        ModelImporter importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
        if (importer == null) return;
        if (AssetDatabase.FindAssets("t:Material", new[] { MaterialFolder }).Length >= 18 &&
            importer.GetExternalObjectMap().Count >= 18) return;
        try { Run(); }
        catch (Exception error) { Debug.LogException(error); }
    }

    public static void Run()
    {
        if (!File.Exists(FbxPath))
            throw new InvalidOperationException("Prototype art is archived. Restore first: python Tools/Content/archive_legacy_resources.py --restore");
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        ModelImporter importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
        if (prefab == null || importer == null)
            throw new InvalidOperationException("Sector 12 hive v5 FBX is not imported.");

        Directory.CreateDirectory(MaterialFolder);
        AssetDatabase.Refresh();
        var names = new HashSet<string>();
        foreach (Renderer renderer in prefab.GetComponentsInChildren<Renderer>(true))
        {
            foreach (Material source in renderer.sharedMaterials)
            {
                if (source == null || !names.Add(source.name)) continue;
                string path = MaterialFolder + "/" + source.name + ".mat";
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(Shader.Find("Standard"));
                    AssetDatabase.CreateAsset(material, path);
                }
                Configure(material, source);
                EditorUtility.SetDirty(material);
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), source.name), material);
            }
        }

        AssetDatabase.SaveAssets();
        importer.SaveAndReimport();
        Debug.Log("SECTOR12_HIVE_V5_MATERIALS_OK count=" + names.Count);
    }

    private static void Configure(Material material, Material source)
    {
        string name = source.name;
        bool glass = name.Contains("Glass");
        bool emissive = name.Contains("Warm") || name.Contains("DockBlue");
        bool solar = name.Contains("SolarCell");
        bool rubber = name.Contains("Rubber");
        bool botanical = name.Contains("Leaf") || name.Contains("GardenFloor");
        bool dust = name.Contains("Dust");
        float metallic = glass || emissive || rubber || botanical || dust ? 0.03f
            : solar ? 0.42f : name.Contains("ResidentSlate") ? 0.68f
            : name.Contains("ResidentSand") ? 0.62f
            : name.Contains("White") ? 0.64f : 0.84f;
        float smoothness = glass ? 0.88f : rubber || botanical || dust ? 0.18f
            : solar ? 0.78f : name.Contains("Repainted") ? 0.51f : 0.63f;
        material.shader = Shader.Find("Standard");
        string albedoPath = TextureFolder + "/" + name + "_Albedo.png";
        TextureImporter albedoImporter = AssetImporter.GetAtPath(albedoPath) as TextureImporter;
        if (albedoImporter != null && albedoImporter.sRGBTexture)
        {
            albedoImporter.sRGBTexture = false;
            albedoImporter.SaveAndReimport();
        }
        Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
        string metallicPath = TextureFolder + "/" + name + "_MetallicSmoothness.png";
        TextureImporter metallicImporter = AssetImporter.GetAtPath(metallicPath) as TextureImporter;
        if (metallicImporter != null && metallicImporter.sRGBTexture)
        {
            metallicImporter.sRGBTexture = false;
            metallicImporter.SaveAndReimport();
        }
        Texture2D metallicMap = AssetDatabase.LoadAssetAtPath<Texture2D>(metallicPath);
        string normalPath = TextureFolder + "/" + name + "_Normal.png";
        TextureImporter normalImporter = AssetImporter.GetAtPath(normalPath) as TextureImporter;
        if (normalImporter != null && normalImporter.textureType != TextureImporterType.NormalMap)
        {
            normalImporter.textureType = TextureImporterType.NormalMap;
            normalImporter.SaveAndReimport();
        }
        Texture2D normalMap = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
        Color color = albedo != null ? Color.white :
            source.HasProperty("_Color") ? source.color : Color.white;
        if (glass) color.a = 0.42f;
        material.SetColor("_Color", color);
        material.SetTexture("_MainTex", albedo);
        material.SetTexture("_MetallicGlossMap", metallicMap);
        if (metallicMap != null) material.EnableKeyword("_METALLICGLOSSMAP");
        else material.DisableKeyword("_METALLICGLOSSMAP");
        material.SetFloat("_Metallic", metallicMap != null ? 1f : metallic);
        material.SetFloat("_Glossiness", smoothness);
        material.SetFloat("_GlossMapScale", 1f);
        material.SetTexture("_BumpMap", normalMap);
        if (normalMap != null)
        {
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_BumpScale", 0.35f);
        }
        else material.DisableKeyword("_NORMALMAP");
        material.SetFloat("_Mode", glass ? 2f : 0f);
        material.SetInt("_SrcBlend", glass ? (int)BlendMode.SrcAlpha : (int)BlendMode.One);
        material.SetInt("_DstBlend", glass ? (int)BlendMode.OneMinusSrcAlpha : (int)BlendMode.Zero);
        material.SetInt("_ZWrite", glass ? 0 : 1);
        material.SetOverrideTag("RenderType", glass ? "Transparent" : "");
        material.DisableKeyword("_ALPHATEST_ON");
        if (glass) material.EnableKeyword("_ALPHABLEND_ON");
        else material.DisableKeyword("_ALPHABLEND_ON");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        material.renderQueue = glass ? (int)RenderQueue.Transparent : -1;
        if (emissive)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 1.5f);
        }
        else
        {
            material.DisableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.black);
        }
    }
}
