#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    /// <summary>Explicit opt-in wallet simulator for isolated Okey UI playtests only.</summary>
    internal static class DLWOkeyEditorPlaytest
    {
        private const string MenuPath = "Tools/Dynasty Legacy/Öz Okey/Local playtest";
        private const string WalletKey = "DLW.OzOkey.EditorPlaytest.Wallet";
        private const string EnabledKey = "DLW.OzOkey.EditorPlaytest.Enabled.v3";
        private const long DefaultWallet = 100;
        private const long EntryFee = 10;
        private sealed class Receipt { internal string RoundId; internal long Wallet; }
        private static readonly Dictionary<string, Receipt> Receipts = new Dictionary<string, Receipt>(StringComparer.Ordinal);

        internal static bool Enabled => SessionState.GetBool(EnabledKey, false);
        internal static long Wallet => Mathf.Max(0, SessionState.GetInt(WalletKey, (int)DefaultWallet));
        private const string RecreationKey="DLW.OzOkey.EditorPlaytest.Recreation";
        private static float activeRemainder;
        internal static int Recreation => Mathf.Clamp(SessionState.GetInt(RecreationKey, 40), 0, 100);
        internal static void AdvanceActive(float delta)
        {
            if(!Enabled)return;
            activeRemainder+=Mathf.Clamp(delta,0f,.25f);
            if(activeRemainder<60f)return;
            int gain=Mathf.FloorToInt(activeRemainder/60f);activeRemainder-=gain*60;
            SessionState.SetInt(RecreationKey,Mathf.Min(100,Recreation+gain));
        }

        internal static bool TryCharge(string commandId, out string roundId, out long wallet)
        {
            roundId = string.Empty;
            wallet = Wallet;
            if (!Enabled || string.IsNullOrWhiteSpace(commandId)) return false;
            if (Receipts.TryGetValue(commandId, out Receipt replay))
            {
                roundId = replay.RoundId; wallet = replay.Wallet; return true;
            }
            if (wallet < EntryFee) return false;
            wallet -= EntryFee;
            roundId = "local-round-" + Guid.NewGuid().ToString("N");
            SessionState.SetInt(WalletKey, (int)wallet);
            Receipts[commandId] = new Receipt { RoundId = roundId, Wallet = wallet };
            return true;
        }

        internal static void ResetWallet()
        {
            SessionState.SetInt(WalletKey, (int)DefaultWallet);
            SessionState.SetInt(RecreationKey,40);activeRemainder=0;
            Receipts.Clear();
        }

        [MenuItem(MenuPath)]
        private static void Toggle()
        {
            SessionState.SetBool(EnabledKey, !Enabled);
            Menu.SetChecked(MenuPath, Enabled);
            Debug.Log(Enabled ? "Öz Okey: локальный playtest включён. Деньги симулируются, реальный кошелёк не меняется."
                : "Öz Okey: локальный playtest выключен.");
        }

        [MenuItem(MenuPath, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }

        [MenuItem("Tools/Dynasty Legacy/Öz Okey/Reset local test wallet")]
        private static void ResetMenu()
        {
            ResetWallet();
            Debug.Log("Öz Okey: локальный тестовый кошелёк сброшен до 100. Это только симуляция редактора.");
        }
    }
}
#endif
