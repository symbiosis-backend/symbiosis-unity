using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.DynastyCards
{
    public static class DynastyCardsMainEntryInstaller
    {
        private const string HostName = "DynastyCouncilMainEntryHost";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureHost(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureHost(scene);
        }

        private static void EnsureHost(Scene scene)
        {
            if (scene.name != "__RetiredLegacyHub")
                return;
            if (GameObject.Find(HostName) == null)
                new GameObject(HostName).AddComponent<DynastyCardsMainEntryHost>();
        }
    }

    [DisallowMultipleComponent]
    public sealed class DynastyCardsMainEntryHost : MonoBehaviour
    {
        private const string CanvasName = "DynastyCouncilMainEntryCanvas";
        private float nextRefresh;

        private void OnEnable()
        {
            ProfileService.ProfileChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            ProfileService.ProfileChanged -= Refresh;
        }

        private void Update()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + 0.75f;
            Refresh();
        }

        private void Refresh()
        {
            if (SceneManager.GetActiveScene().name != "__RetiredLegacyHub")
                return;

            Transform existing = transform.Find(CanvasName);
            GameObject integratedButton = GameObject.Find("BrainGamesPermanentDynastyCouncilButton");
            if (integratedButton != null)
            {
                if (existing != null) Destroy(existing.gameObject);
                return;
            }
            if (!DynastyCardsAccess.IsVerified)
            {
                if (existing != null) Destroy(existing.gameObject);
                return;
            }
            if (existing != null)
                return;

            Canvas canvas = DynastyCardsUi.CreateCanvas(CanvasName, new Vector2(2400f, 1080f));
            canvas.sortingOrder = 92;
            canvas.transform.SetParent(transform, false);
            Button button = DynastyCardsUi.Button(canvas.transform, "BrainGamesPermanentDynastyCouncilButton",
                "ПЕСКИ ПРЕДАТЕЛЬСТВА\n<size=20>закрытый карточный совет · 4–7</size>",
                new Color(0.035f, 0.12f, 0.16f, 0.97f), OpenLobby,
                new Vector2(0.73f, 0.025f), new Vector2(0.975f, 0.145f), Vector2.zero, Vector2.zero, 29f);
            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            if (label != null) label.color = DynastyCardsTheme.Gold;
        }

        private static void OpenLobby()
        {
            DynastyCardsAccess.Load(DynastyCardsAccess.LobbyScene);
        }
    }
}
