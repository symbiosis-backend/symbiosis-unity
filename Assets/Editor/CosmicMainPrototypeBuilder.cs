using System;
using MahjongGame.Cosmic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CosmicMainPrototypeBuilder
{
    public const string PrototypeFolderPath = "Assets/Scenes/Prototypes";
    public const string TargetFolderPath = PrototypeFolderPath + "/CosmicLobby";
    public const string TargetScenePath = TargetFolderPath + "/DynastyLegacy.unity";
    private const string HostName = "CosmicMainPrototype";

    [MenuItem("Tools/Symbiosis/Cosmic Main/Create Or Update Prototype")]
    public static void CreateOrUpdate()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        if (!AssetDatabase.IsValidFolder(PrototypeFolderPath))
        {
            AssetDatabase.CreateFolder("Assets/Scenes", "Prototypes");
        }

        if (!AssetDatabase.IsValidFolder(TargetFolderPath))
        {
            AssetDatabase.CreateFolder(PrototypeFolderPath, "CosmicLobby");
        }

        bool sceneExists = AssetDatabase.LoadAssetAtPath<SceneAsset>(TargetScenePath) != null;
        Scene scene = sceneExists
            ? EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single)
            : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject host = null;
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            GameObject candidate = roots[i];
            if (candidate != null && string.Equals(candidate.name, HostName, StringComparison.Ordinal) && host == null)
            {
                host = candidate;
                continue;
            }

            if (candidate != null)
                UnityEngine.Object.DestroyImmediate(candidate);
        }

        if (host == null)
        {
            host = new GameObject(HostName);
            SceneManager.MoveGameObjectToScene(host, scene);
        }

        if (host.GetComponent<CosmicMainPrototype>() == null)
        {
            host.AddComponent<CosmicMainPrototype>();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, TargetScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log($"[CosmicMainPrototypeBuilder] Prototype ready: {TargetScenePath}");
    }
}
