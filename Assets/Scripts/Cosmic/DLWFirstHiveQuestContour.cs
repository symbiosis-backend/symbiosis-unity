using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Exterior-only mask follows the actual moving station root; never intercepts input.
    internal sealed class DLWFirstHiveQuestContour : MonoBehaviour
    {
        private Image contour;
        private string character;
        private bool entered;

        internal void StopForCurrentCharacter()
        {
            character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            entered = true;
            if (contour != null) contour.enabled = false;
        }

        private void Update()
        {
            string active = DLWOnlineCharacterRosterService.ActiveCharacterId;
            if (character != active) { character = active; entered = false; }
            bool visible = !entered && !string.IsNullOrEmpty(active) && DLWMissingChildQuest.FirstStepPending;
            if (!visible) { if (contour != null) contour.enabled = false; return; }
            if (contour == null)
            {
                Sprite sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/FirstHiveTutorialV01/hive01-yellow-contour");
                if (sprite == null) return;
                contour = new GameObject("FirstQuestYellowContour", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                contour.transform.SetParent(transform, false);
                DLWMarketUi.SetAnchors(contour.rectTransform, Vector2.zero, Vector2.one);
                contour.sprite = sprite; contour.preserveAspect = true; contour.raycastTarget = false;
            }
            contour.enabled = true;
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 1.4f);
            contour.color = new Color(1,1,1,Mathf.Lerp(.45f,1f,pulse));
        }
    }
}
