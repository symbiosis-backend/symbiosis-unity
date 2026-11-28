using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MahjongGame.Cosmic
{
    internal static class DLWGlobalCargoHudBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Ensure(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Ensure(scene);

        private static void Ensure(Scene scene)
        {
            DLWGlobalCargoHudRuntime[] existing =
                Object.FindObjectsByType<DLWGlobalCargoHudRuntime>(FindObjectsInactive.Include);
            for (int i = 0; i < existing.Length; i++)
                if (existing[i] != null && existing[i].gameObject.scene == scene) return;
            GameObject host = new GameObject("DLW_GlobalCapsuleCargoHud");
            SceneManager.MoveGameObjectToScene(host, scene);
            host.AddComponent<DLWGlobalCargoHudRuntime>();
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWGlobalCargoHudRuntime : MonoBehaviour
    {
        private IEnumerator Start()
        {
            Scene ownScene = gameObject.scene;
            for (int attempt = 0; attempt < 240; attempt++)
            {
                DLWSalvageInventoryHud[] huds =
                    FindObjectsByType<DLWSalvageInventoryHud>(FindObjectsInactive.Include);
                for (int i = 0; i < huds.Length; i++)
                    if (huds[i] != null && huds[i].gameObject.scene == ownScene) yield break;

                DLWPlayerCapsuleController capsule = FindCapsule(ownScene);
                RectTransform safeArea = FindSafeArea(ownScene);
                if (capsule != null && safeArea != null)
                {
                    DLWSalvageInventoryState inventory = DLWSalvageInventoryState.Load();
                    DLWOnlineCapsuleCargoRuntime.Bind(inventory);
                    DLWSalvageInventoryHud.Create(safeArea, inventory, true);
                    yield break;
                }
                yield return null;
            }
            Destroy(gameObject);
        }

        private static DLWPlayerCapsuleController FindCapsule(Scene scene)
        {
            DLWPlayerCapsuleController[] capsules =
                FindObjectsByType<DLWPlayerCapsuleController>(FindObjectsInactive.Include);
            for (int i = 0; i < capsules.Length; i++)
                if (capsules[i] != null && capsules[i].gameObject.scene == scene) return capsules[i];
            return null;
        }

        private static RectTransform FindSafeArea(Scene scene)
        {
            RectTransform[] rects = FindObjectsByType<RectTransform>(FindObjectsInactive.Include);
            for (int i = 0; i < rects.Length; i++)
                if (rects[i] != null && rects[i].gameObject.scene == scene && rects[i].name == "SafeArea")
                    return rects[i];
            return null;
        }
    }
}
