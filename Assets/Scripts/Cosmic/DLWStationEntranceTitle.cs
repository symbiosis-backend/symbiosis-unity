using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Presentation only: one entrance title, no station or docking state changes.
    internal sealed class DLWStationEntranceTitle : MonoBehaviour
    {
        private TMP_Text title;
        private Image plaque;
        private float hideAt;
        private bool visible;

        internal static void Attach(RectTransform station)
        {
            if (station == null || station.GetComponent<DLWStationEntranceTitle>() != null) return;
            Transform heading = station.Find("Title");
            TMP_Text text = heading != null ? heading.GetComponent<TMP_Text>() : null;
            if (text == null) return;
            var view = station.gameObject.AddComponent<DLWStationEntranceTitle>();
            view.title = text;
            var go = new GameObject("EntranceTitlePlaque", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(station, false);
            view.plaque = go.GetComponent<Image>();
            Sprite shell = global::DownloadedResources.Load<Sprite>("DynastyLegacy/SlumsTransitV01/row-shell");
            view.plaque.sprite = shell;
            view.plaque.type = shell != null ? Image.Type.Sliced : Image.Type.Simple;
            view.plaque.color = shell != null ? Color.white : new Color(.16f,.14f,.12f,.98f);
            view.plaque.raycastTarget = false;
            DLWMarketUi.SetAnchors(view.plaque.rectTransform, new Vector2(.20f,.875f), new Vector2(.80f,.985f));
            DLWMarketUi.SetAnchors(text.rectTransform, new Vector2(.215f,.89f), new Vector2(.785f,.97f));
            text.alignment = TextAlignmentOptions.Center;
            text.enableAutoSizing = true;
            text.fontSizeMin = 28f;
            text.fontSizeMax = 40f;
            text.raycastTarget = false;
            text.transform.SetAsLastSibling();
            foreach (string name in new[] { "CloseBounds", "MinimizeBounds" })
                station.Find(name)?.SetAsLastSibling();
            view.Replay();
        }

        private void OnEnable() => Replay();

        private void Replay()
        {
            if (title == null || plaque == null) return;
            title.gameObject.SetActive(true);
            plaque.gameObject.SetActive(true);
            title.canvasRenderer.SetAlpha(1f);plaque.canvasRenderer.SetAlpha(1f);
            hideAt = Time.unscaledTime + 3f;
            visible = true;
        }

        private void Update()
        {
            if (!visible) return;
            float remaining=hideAt-Time.unscaledTime;
            float alpha=Mathf.Clamp01(remaining/.45f);
            if(title!=null)title.canvasRenderer.SetAlpha(alpha);
            if(plaque!=null)plaque.canvasRenderer.SetAlpha(alpha);
            if(remaining>0)return;
            visible = false;
            if (title != null) title.gameObject.SetActive(false);
            if (plaque != null) plaque.gameObject.SetActive(false);
        }
    }
}
