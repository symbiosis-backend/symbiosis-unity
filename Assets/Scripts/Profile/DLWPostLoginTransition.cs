using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame
{
    // Presentation starts only after the existing server-success path has completed.
    internal sealed class DLWPostLoginTransition : MonoBehaviour
    {
        private static DLWPostLoginTransition cover;
        private DLWAuthFormsV04 sourceForm;
        private DLWProfileStepsV18 sourceProfile;
        internal static bool HasCover => cover != null;

        internal static IEnumerator Play(DLWAuthFormsV04 form, DLWProfileStepsV18 profile = null)
        {
            float elapsed = 0;
            while (elapsed < .95f)
            {
                elapsed += Time.unscaledDeltaTime;
                if (form != null && form.IsActive) form.SetSuccessCollapse(elapsed / .95f);
                else if(profile!=null)profile.SetEntryTransitionAlpha(1f-Mathf.SmoothStep(0f,1f,elapsed/.95f));
                yield return null;
            }
            ReleaseCover();
            var host = new GameObject("PostLoginContinuousCosmos", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            DontDestroyOnLoad(host);
            cover = host.AddComponent<DLWPostLoginTransition>();
            cover.sourceForm = form;
            cover.sourceProfile = profile;
            var canvas = host.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32760;
            var scaler = host.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280,720);
            scaler.matchWidthOrHeight = .5f;
            var backdrop = new GameObject("InputShield", typeof(RectTransform), typeof(Image));
            backdrop.transform.SetParent(host.transform,false);
            var rect = (RectTransform)backdrop.transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            backdrop.GetComponent<Image>().color = new Color32(3,14,22,255);
            DLWEntryCosmosV26.SetCompactProgress(1);
            DLWEntryCosmosV26.SetConstructionProgress(1);
            DLWEntryCosmosV26.SetFormSceneProgress(1);
            DLWEntryCosmosV26.SetMainMenuProgress(0);
            DLWEntryCosmosV26.Attach((RectTransform)host.transform, global::DownloadedResources.Load<Material>("DynastyLegacy/Materials/dlw_station_vector_ui"));
            elapsed = 0;
            const float growthDuration = 3.8f;
            while (elapsed < growthDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                DLWEntryCosmosV26.SetMainMenuProgress(elapsed / growthDuration);
                yield return null;
            }
            DLWEntryCosmosV26.SetMainMenuProgress(1);
            cover.StartCoroutine(cover.LoadFailureWatchdog());
        }

        internal static IEnumerator RevealReadyMenu()
        {
            var handoff=cover;
            if(handoff==null)yield break;
            // The destination has built its cosmos, but its first layout must settle
            // before the persistent source layer dissolves over the same session phase.
            yield return null;yield return new WaitForEndOfFrame();
            if(handoff==null)yield break;
            var group=handoff.GetComponent<CanvasGroup>();if(group==null)group=handoff.gameObject.AddComponent<CanvasGroup>();
            group.interactable=false;group.blocksRaycasts=true;
            const float duration=.65f;
            for(float time=0;time<duration;time+=Time.unscaledDeltaTime)
            {
                if(handoff==null)yield break;
                group.alpha=1f-Mathf.SmoothStep(0f,1f,time/duration);
                yield return null;
            }
            if(cover==handoff)ReleaseCover();
        }

        internal static void ReleaseCover()
        {
            if (cover == null) return;
            Destroy(cover.gameObject);
            cover = null;
        }
        internal static void Abort()
        {
            if (cover != null && cover.sourceForm != null) cover.sourceForm.SetSuccessCollapse(0f);
            if (cover != null && cover.sourceProfile != null) cover.sourceProfile.SetEntryTransitionAlpha(1f);
            DLWEntryCosmosV26.SetMainMenuProgress(0f);
            ReleaseCover();
        }
        private IEnumerator LoadFailureWatchdog()
        {
            // A missing scene/load failure must never leave a permanent input shield.
            float elapsed = 0f;
            while (elapsed < 20f)
            {
                if (MahjongGame.Content.RemoteContentService.IsPilotReady)
                    elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            Abort();
        }
    }
}
