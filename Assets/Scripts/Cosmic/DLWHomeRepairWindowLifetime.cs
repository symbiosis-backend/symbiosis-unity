using System;
using UnityEngine;
namespace MahjongGame.Cosmic
{
    internal sealed class DLWHomeRepairWindowLifetime : MonoBehaviour
    {
        internal Action Release;
        private void OnDisable()=>Release?.Invoke();
    }
}
