using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWInteractionBubbleSequence : MonoBehaviour
    {
        private readonly List<RectTransform> steps = new List<RectTransform>();
        internal GameObject SelectionHighlight;
        private void OnEnable() { transform.SetAsLastSibling(); if (SelectionHighlight != null) SelectionHighlight.SetActive(true); }
        private void OnDisable() { if (SelectionHighlight != null) SelectionHighlight.SetActive(false); }
        internal void Add(RectTransform step)
        {
            if (!step.TryGetComponent<CanvasGroup>(out var group)) group = step.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = group.blocksRaycasts = false;
            steps.Add(step);
        }
        internal void Toggle()
        {
            if (gameObject.activeSelf) { gameObject.SetActive(false); return; }
            foreach (var other in transform.parent.GetComponentsInChildren<DLWInteractionBubbleSequence>(true))
                if (other != this) other.gameObject.SetActive(false);
            gameObject.SetActive(true);
            StartCoroutine(Reveal());
        }
        private IEnumerator Reveal()
        {
            foreach (var step in steps)
            {
                step.localScale = Vector3.one * .1f;
                var group = step.GetComponent<CanvasGroup>();
                group.alpha = 0f;
                group.interactable = group.blocksRaycasts = false;
            }
            for (int i = 0; i < steps.Count; i++)
            {
                var step = steps[i];
                var group = step.GetComponent<CanvasGroup>();
                float elapsed = 0f;
                while (elapsed < .16f)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .16f));
                    step.localScale = Vector3.one * Mathf.Lerp(.1f, 1f, t);
                    group.alpha = t;
                    yield return null;
                }
                group.interactable = group.blocksRaycasts = i == steps.Count - 1;
            }
        }
    }
}
