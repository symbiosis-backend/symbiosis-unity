using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Persists presentation state while the existing workshop refreshes its server-fed body.
    internal sealed class DLWWorkshopRoomArt : MonoBehaviour
    {
        private Image shade;
        private CanvasGroup content;
        private bool choicesVisible;

        internal static void Install(RectTransform service)
        {
            if (service.GetComponent<DLWWorkshopRoomArt>() != null) return;
            var state = service.gameObject.AddComponent<DLWWorkshopRoomArt>();
            state.shade = DLWRestRoomArt.Build(service, state.Toggle,
                "DynastyLegacy/dlw_slums_scrap_sorting_interior_v156", "dlw.hangar.workshop.salvage");
            // Missing art retains the original workshop interface.
            state.choicesVisible = state.shade == null;
        }

        internal void SetContent(RectTransform body)
        {
            content = body.gameObject.AddComponent<CanvasGroup>();
            Apply();
        }

        private void Toggle()
        {
            choicesVisible = !choicesVisible;
            Apply();
        }

        private void Apply()
        {
            if (shade != null) shade.gameObject.SetActive(choicesVisible);
            if (content == null) return;
            content.alpha = choicesVisible ? 1f : 0f;
            content.interactable = content.blocksRaycasts = choicesVisible;
        }
    }
}
