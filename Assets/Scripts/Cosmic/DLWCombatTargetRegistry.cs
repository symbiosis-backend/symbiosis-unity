using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MahjongGame.Cosmic
{
    // Register initialized combat components, including those on inactive objects.
    // IDs are read at lookup: a component can change its server ID when reconfigured.
    internal static class DLWCombatTargetRegistry
    {
        private static readonly List<MonoBehaviour> targets = new List<MonoBehaviour>(64);
        private static readonly Stack<List<MonoBehaviour>> snapshots = new Stack<List<MonoBehaviour>>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            targets.Clear();
            snapshots.Clear();
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        internal static void Register(MonoBehaviour component)
        {
            if (component == null || !(component is IDLWCombatTarget) || targets.Contains(component)) return;
            targets.Add(component);
        }

        // Callbacks may destroy/register targets or recursively apply another health result.
        // A separately rented snapshot keeps this iteration stable in all those cases.
        internal static List<MonoBehaviour> RentMatches(int combatEntityId)
        {
            List<MonoBehaviour> matches = snapshots.Count > 0
                ? snapshots.Pop() : new List<MonoBehaviour>(4);
            for (int i = 0; i < targets.Count; i++)
            {
                MonoBehaviour component = targets[i];
                if (component == null)
                {
                    targets.RemoveAt(i--);
                    continue;
                }
                if (component is IDLWCombatTarget target && target.CombatEntityId == combatEntityId)
                    matches.Add(component);
            }
            return matches;
        }

        internal static void ReturnMatches(List<MonoBehaviour> matches)
        {
            matches.Clear();
            snapshots.Push(matches);
        }

        private static void OnSceneUnloaded(Scene scene)
        {
            for (int i = targets.Count - 1; i >= 0; i--)
                if (targets[i] == null || targets[i].gameObject.scene == scene)
                    targets.RemoveAt(i);
        }
    }
}
