using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWSleepInputLock : MonoBehaviour
    {
        private readonly List<Button> disabled = new List<Button>();
        internal void Lock(Button allowed)
        {
            foreach (var button in Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
            {
                if (button == allowed || button.transform.IsChildOf(transform) || !button.interactable) continue;
                disabled.Add(button);
                button.interactable = false;
            }
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(allowed.gameObject);
            var navigation = allowed.navigation;
            navigation.mode = Navigation.Mode.None;
            allowed.navigation = navigation;
        }
        private void OnDisable()
        {
            foreach (var button in disabled) if (button != null) button.interactable = true;
            disabled.Clear();
        }
    }
}
