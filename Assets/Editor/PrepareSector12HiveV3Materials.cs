using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class PrepareSector12HiveV3Materials
{
    private const string FbxPath = "Assets/Resources/DynastyLegacy/3D/DLW_Sector12_ResidentialHive_v3.fbx";
    private const string MaterialFolder = "Assets/Art/DynastyLegacy/3D/Sector12/ResidentialHive/UnityMaterialsV3";

    public static void Run()
    {
        if (!File.Exists(FbxPath))
            throw new InvalidOperationException("Prototype art is archived. Restore first: python Tools/Content/archive_legacy_resources.py --restore");
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        ModelImporter importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
        if (prefab == null || importer == null)
            throw new InvalidOperationException("Sector 12 hive v3 FBX is not imported.");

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
        Debug.Log("SECTOR12_HIVE_V3_MATERIALS_OK count=" + names.Count);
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
        Color color = source.HasProperty("_Color") ? source.color : Color.white;
        if (glass) color.a = 0.42f;
        material.SetColor("_Color", color);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Glossiness", smoothness);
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
