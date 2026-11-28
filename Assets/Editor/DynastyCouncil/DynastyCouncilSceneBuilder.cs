using MahjongGame.DynastyCards;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MahjongGame.EditorTools
{
    public static class DynastyCouncilSceneBuilder
    {
        private const string LobbyPath = "Assets/Scenes/DynastyCouncilLobby.unity";
        private const string GamePath = "Assets/Scenes/DynastyCouncilGame.unity";

        [MenuItem("Dynasty/Council/Rebuild All Scenes")]
        public static void BuildAll()
        {
            BuildLobby();
            BuildGame();
            AssetDatabase.SaveAssets();
            Debug.Log("[DynastyCouncilSceneBuilder] Lobby and game scenes rebuilt.");
        }

        [MenuItem("Dynasty/Council/Rebuild Lobby Scene")]
        public static void BuildLobby()
        {
            BuildScene<DynastyCardsLobbyBootstrap>(DynastyCardsAccess.LobbyScene, LobbyPath, "DynastyCouncilLobbyRoot");
        }

        [MenuItem("Dynasty/Council/Rebuild Game Scene")]
        public static void BuildGame()
        {
            BuildScene<DynastyCardsGameBootstrap>(DynastyCardsAccess.GameScene, GamePath, "DynastyCouncilGameRoot");
        }

        private static void BuildScene<T>(string sceneName, string path, string rootName) where T : Component
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = sceneName;

            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = DynastyCardsTheme.Background;

            GameObject root = new GameObject(rootName);
            root.AddComponent<T>();

            EditorSceneManager.SaveScene(scene, path);
            AddSceneToBuildSettings(path);
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            for (int i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].path != scenePath) continue;
                scenes[i].enabled = true;
                EditorBuildSettings.scenes = scenes;
                return;
            }

            EditorBuildSettingsScene[] updated = new EditorBuildSettingsScene[scenes.Length + 1];
            for (int i = 0; i < scenes.Length; i++) updated[i] = scenes[i];
            updated[updated.Length - 1] = new EditorBuildSettingsScene(scenePath, true);
            EditorBuildSettings.scenes = updated;
        }
    }
}
