using MahjongGame;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Content
{
    /// <summary>Owns the authored 24-second DLS unfold/fold cycle used by the loading gate.</summary>
    internal sealed class DlsLoadingLogo : MonoBehaviour
    {
        private static readonly int TitleSweepId = Shader.PropertyToID("_Sweep");
        private static readonly int TitleStrengthId = Shader.PropertyToID("_Strength");

        private Image compact;
        private RectTransform clip;
        private Image full;
        private Image movingL;
        private Image movingS;
        private Material glint;
        private float started;
        private bool available;
        private float lastParentWidth = -1f;

        internal static DlsLoadingLogo Create(Transform parent)
        {
            GameObject go = new GameObject("DlsLoadingLogo", typeof(RectTransform), typeof(DlsLoadingLogo));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(.5f, 1f);
            rect.anchoredPosition = Vector2.zero;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return go.GetComponent<DlsLoadingLogo>().Build();
        }

        private DlsLoadingLogo Build()
        {
            UpdateStageSize(true);
            Sprite compactSprite = UnityEngine.Resources.Load<Sprite>("DynastyLegacy/WideLogoV05/dls-compact");
            Sprite fullSprite = UnityEngine.Resources.Load<Sprite>("DynastyLegacy/WideLogoV05/title-full");
            Sprite letterL = UnityEngine.Resources.Load<Sprite>("DynastyLegacy/WideLogoV05/title-l");
            Sprite letterS = UnityEngine.Resources.Load<Sprite>("DynastyLegacy/WideLogoV05/title-s");
            if (compactSprite == null || fullSprite == null || letterL == null || letterS == null)
            {
                gameObject.SetActive(false);
                return this;
            }

            DLWFirstPageV08.CreateWideLogoVisual(transform, "WideLogoV05", compactSprite, fullSprite,
                letterL, letterS, out _, out compact, out clip, out full, out movingL, out movingS, true);

            Shader shader = UnityEngine.Resources.Load<Shader>("DynastyLegacy/UI/MainMenuTitleGlint");
            if (shader != null && shader.isSupported)
            {
                glint = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                full.material = glint;
                glint.SetFloat(TitleStrengthId, 0f);
            }

            started = Time.unscaledTime;
            available = true;
            ApplyPose(0f);
            return this;
        }

        private void Update()
        {
            UpdateStageSize(false);
            if (!available) return;
            ApplyPose(Mathf.Repeat(Time.unscaledTime - started, 24f));
        }

        private void UpdateStageSize(bool force)
        {
            if (transform is not RectTransform rect || transform.parent is not RectTransform parent) return;
            float width = parent.rect.width;
            if (!force && Mathf.Abs(width - lastParentWidth) < .5f) return;
            lastParentWidth = width;
            rect.sizeDelta = new Vector2(0f, Mathf.Max(1f, width * 720f / 1280f));
        }

        private void ApplyPose(float cycle)
        {
            const float reverseAt = 9.9f;
            float local = cycle <= reverseAt ? cycle - 2.5f : 3.74f - (cycle - reverseAt) / 1.5f;
            DLWFirstPageV08.ApplyWideLogoPose(local, compact, clip, full, movingL, movingS);
            if (glint == null) return;

            float sweep = (cycle - 6.7f) / 2.8f;
            bool shining = sweep >= 0f && sweep <= 1f;
            glint.SetFloat(TitleSweepId, Mathf.Lerp(-.18f, 1.18f, Mathf.Clamp01(sweep)));
            glint.SetFloat(TitleStrengthId, shining ? .30f : 0f);
        }

        private void OnDestroy()
        {
            if (glint != null) Destroy(glint);
        }
    }
}
