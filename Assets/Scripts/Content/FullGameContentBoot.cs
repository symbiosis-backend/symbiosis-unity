using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MahjongGame.Content
{
    public sealed class FullGameContentBoot : MonoBehaviour
    {
        private void Awake()
        {
            if (MahjongGame.AppSettings.I == null)
                new GameObject("AppSettings").AddComponent<MahjongGame.AppSettings>();
            MahjongGame.AppSettings.I.UseSystemLanguageUntilChosen();
        }
        private IEnumerator Start()
        {
            yield return FullGameContentService.WaitForReadiness();
            string entry = FullGameContentService.EntryScene;
            if (!Application.CanStreamedLevelBeLoaded(entry))
            {
                Debug.LogError("[FullContent] Entry scene was not registered by downloaded scene bundles: " + entry);
                yield break;
            }
            yield return SceneManager.LoadSceneAsync(entry, LoadSceneMode.Single);
        }
    }
}
