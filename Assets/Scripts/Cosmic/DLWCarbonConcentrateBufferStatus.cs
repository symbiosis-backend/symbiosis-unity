using TMPro;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWCarbonConcentrateBufferStatus : MonoBehaviour
    {
        private TMP_Text[] amounts;
        private float nextRefresh;

        internal void Configure(TMP_Text[] amountLabels)
        {
            amounts = amountLabels;
            Refresh();
        }

        private void Update()
        {
            if (Time.unscaledTime < nextRefresh)
                return;
            Refresh();
        }

        private void Refresh()
        {
            nextRefresh = Time.unscaledTime + 0.5f;
            if (amounts == null)
                return;
            for (int i = 0; i < amounts.Length; i++)
                if (amounts[i] != null)
                    amounts[i].text = DLWOnlineCentralProcessorRuntime.HasServerState
                        ? DLWOnlineCentralProcessorRuntime.Output(9 + i).ToString()
                        : "—";
        }
    }
}
