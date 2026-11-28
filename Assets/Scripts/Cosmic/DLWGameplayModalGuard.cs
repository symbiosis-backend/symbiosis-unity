using System.Collections.Generic;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    /// <summary>Explicit visible-window registry. Prompts, cards and restore icons are not modals.</summary>
    [DisallowMultipleComponent]
    internal sealed class DLWGameplayModalGuard : MonoBehaviour
    {
        private static readonly HashSet<DLWGameplayModalGuard> Active = new HashSet<DLWGameplayModalGuard>();
        private readonly List<CanvasGroup> groups = new List<CanvasGroup>();
        private bool holdsFlight;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry() => Active.Clear();

        internal static void Attach(GameObject root)
        {
            if(root!=null && root.GetComponent<DLWGameplayModalGuard>()==null)
                root.AddComponent<DLWGameplayModalGuard>();
        }

        internal static bool HasVisibleModal => HasVisibleModalExcept(null);
        internal static bool HasFlightHold => HasVisibleModalExcept(null, flightOnly: true);

        internal static void HoldFlight(GameObject root)
        {
            Attach(root);
            if (root != null) root.GetComponent<DLWGameplayModalGuard>().holdsFlight = true;
        }

        internal static bool HasVisibleModalExcept(GameObject excluded, bool flightOnly = false)
        {
            foreach (var modal in Active)
            {
                if (modal == null || !modal.isActiveAndEnabled || modal.gameObject == excluded || (flightOnly && !modal.holdsFlight)) continue;
                bool visible = true;
                foreach (var group in modal.groups)
                    if (group != null && group.isActiveAndEnabled && group.alpha <= .001f) { visible = false; break; }
                if (visible) return true;
            }
            return false;
        }

        private void CacheGroups() => GetComponentsInParent<CanvasGroup>(true,groups);
        private void OnEnable(){CacheGroups();Active.Add(this);}
        private void OnDisable()=>Active.Remove(this);
        private void OnDestroy()=>Active.Remove(this);
        private void OnTransformParentChanged()=>CacheGroups();
    }
}
