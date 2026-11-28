using System;
using UnityEditor;
using UnityEngine;

public static class ValidateSector12Station3D
{
    public static void Run()
    {
        Check("DynastyLegacy/3D/DLW_Sector12_CrewTavern_v5", "CrewTavern");
        Check("DynastyLegacy/3D/DLW_Sector12_ResidentialHive_v1", "ResidentialHive");
        Check("DynastyLegacy/3D/DLW_Sector12_ResidentialHive_v2", "ResidentialHiveV2");
        Check("DynastyLegacy/3D/DLW_Sector12_ResidentialHive_v3", "ResidentialHiveV3");
        Check("DynastyLegacy/3D/DLW_Sector12_ResidentialHive_v5", "ResidentialHiveV5");
    }

    private static void Check(string resourcePath, string label)
    {
        if (!System.IO.File.Exists("Assets/Resources/" + resourcePath + ".fbx"))
            throw new InvalidOperationException("Prototype art is archived outside the player build. Restore it first: python Tools/Content/archive_legacy_resources.py --restore");
        GameObject prefab = Resources.Load<GameObject>(resourcePath);
        if (prefab == null)
            throw new InvalidOperationException(label + " 3D model is missing from Resources: " + resourcePath);

        MeshRenderer[] renderers = prefab.GetComponentsInChildren<MeshRenderer>(true);
        if (renderers.Length == 0)
            throw new InvalidOperationException(label + " 3D model has no mesh renderers.");

        int triangles = 0;
        int materialSlots = 0;
        foreach (MeshRenderer renderer in renderers)
        {
            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null)
                triangles += (int)(filter.sharedMesh.GetIndexCount(0) / 3);
            materialSlots += renderer.sharedMaterials.Length;
        }

        Material sample = renderers[0].sharedMaterials.Length > 0
            ? renderers[0].sharedMaterials[0] : null;
        Debug.Log("SECTOR12_3D_OK " + label + " renderers=" + renderers.Length
            + " materialSlots=" + materialSlots + " trianglesFirstSubmesh=" + triangles
            + " sampleMaterial=" + (sample != null ? sample.name : "null")
            + " sampleShader=" + (sample != null && sample.shader != null ? sample.shader.name : "null")
            + " metallic=" + (sample != null && sample.HasProperty("_Metallic")
                ? sample.GetFloat("_Metallic").ToString("F2") : "n/a"));
    }
}
