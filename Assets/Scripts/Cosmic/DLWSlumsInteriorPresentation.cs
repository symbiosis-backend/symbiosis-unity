using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System;

namespace MahjongGame.Cosmic
{
    // Presentation only; room controls retain ownership of availability and callbacks.
    internal static class DLWSlumsInteriorPresentation
    {
        internal static void QuestNotice(RectTransform artwork, Image focus, GameObject actions, Func<bool> available)
        {
            if (available == null || focus == null || focus.sprite == null) return;
            var notice = new GameObject("QuestNoticeContour", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            notice.transform.SetParent(artwork, false);
            DLWMarketUi.SetAnchors(notice.rectTransform, Vector2.zero, Vector2.one);
            notice.sprite = focus.sprite;
            notice.raycastTarget = false;
            notice.gameObject.AddComponent<DLWCopperTowerWorkNotice>().Configure(notice, actions, available);
        }
        internal static void Fullscreen(RectTransform panel, RectTransform viewport)
        {
            if (panel == null || viewport == null || !DLWStationNpcDialogueTemplate.Supports(panel)) return;
            DLWMarketUi.SetAnchors(panel, Vector2.zero, Vector2.one);
            panel.Find("StationBackdrop")?.gameObject.SetActive(false);
            panel.Find("DialogueHeaderRail")?.gameObject.SetActive(false);
            panel.Find("GlassSurface")?.gameObject.SetActive(false);
            if (panel.GetComponent<Image>() is Image surface) surface.color = Color.clear;
            if (panel.TryGetComponent<Mask>(out var panelMask)) panelMask.enabled = false;
            if (panel.TryGetComponent<RectMask2D>(out var panelClip)) panelClip.enabled = false;
            if (viewport.TryGetComponent<Mask>(out var mask)) mask.enabled = false;
            if (viewport.TryGetComponent<RectMask2D>(out var clip)) clip.enabled = false;
            if (viewport.GetComponent<Image>() is Image backing) { backing.color = Color.clear; backing.raycastTarget = false; }
            if (viewport.TryGetComponent<Outline>(out var outline)) outline.enabled = false;
            var fit = viewport.GetComponent<DLWOldDockFullscreenViewport>();
            if (fit == null) fit = viewport.gameObject.AddComponent<DLWOldDockFullscreenViewport>();
            DLWStationNpcDialogueTemplate.ApplyHeader(panel);
            fit.Configure(panel);
        }

        internal static void Plaque(Button button)
        {
            if (button == null || !DLWStationNpcDialogueTemplate.Supports(button.transform)) return;
            DLWRadaMobileDialogue.StyleButton(button);
            DLWStationClickSound.Bind(button);
            if (button.GetComponentInChildren<TMP_Text>(true) is TMP_Text text)
            {
                text.fontSize = 56f;
                text.enableAutoSizing = false;
                text.textWrappingMode = TextWrappingModes.Normal;
            }
            var fit = button.GetComponent<DLWCopperTowerPlaqueFit>();
            if (fit == null) fit = button.gameObject.AddComponent<DLWCopperTowerPlaqueFit>();
            fit.Configure(button);
        }
    }

    internal sealed class DLWSlumsFullscreenFrame : MonoBehaviour
    {
        private readonly Vector3[] corners = new Vector3[4];
        private void OnEnable() => Fit();
        private void LateUpdate() => Fit();
        private void Fit()
        {
            if (transform is not RectTransform rect || rect.parent is not RectTransform parent) return;
            var canvas = parent.GetComponentInParent<Canvas>()?.rootCanvas;
            if (canvas == null || canvas.transform is not RectTransform screen) return;
            screen.GetWorldCorners(corners);
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.offsetMin = (Vector2)parent.InverseTransformPoint(corners[0]) - parent.rect.min;
            rect.offsetMax = (Vector2)parent.InverseTransformPoint(corners[2]) - parent.rect.min;
        }
    }
}
