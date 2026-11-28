using System;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    [Serializable]
    internal sealed class DLWFlightCommand
    {
        public string characterId, shipInstanceId, mode;
        public long sequence;
        public float targetX, targetY;
    }

    [Serializable]
    internal sealed class DLWPilotingRule
    {
        public string definitionId;
        public float minimumMastery, actionDifficulty, trainingCeiling;
    }

    [Serializable]
    internal sealed class DLWPilotingSnapshot
    {
        public string characterId, skillId, reason;
        public float mastery, xp, nextPointXp, trainingCeiling, minimumMastery;
        public long revision;
        public bool unlocked;
        public DLWPilotingRule[] rules;
    }

    // A projection of server decisions. This service never grants XP or saves mastery locally.
    internal static class DLWPilotingService
    {
        private static DLWPilotingSnapshot snapshot;
        private static string session;
        internal static event Action Changed;
        internal static DLWPilotingSnapshot Current => snapshot != null &&
            session == ProfileService.GetCurrentSessionToken() &&
            snapshot.characterId == DLWOnlineCharacterRosterService.ActiveCharacterId ? snapshot : null;

        internal static void Apply(DLWPilotingSnapshot incoming, string requestSession, string requestCharacter)
        {
            if (incoming == null || string.IsNullOrEmpty(requestSession) ||
                requestSession != ProfileService.GetCurrentSessionToken() ||
                incoming.characterId != requestCharacter ||
                requestCharacter != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                incoming.skillId != "piloting" || !Finite(incoming.mastery) || !Finite(incoming.xp) ||
                !Finite(incoming.nextPointXp) || incoming.mastery < 0 || incoming.mastery > 100 ||
                incoming.xp < 0 || incoming.nextPointXp < 0) return;
            var previous = Current;
            if (previous != null && incoming.revision < previous.revision) return;
            bool changed = previous == null || previous.revision != incoming.revision ||
                previous.unlocked != incoming.unlocked ||
                previous.mastery != incoming.mastery || previous.xp != incoming.xp ||
                previous.nextPointXp != incoming.nextPointXp || previous.reason != incoming.reason ||
                previous.trainingCeiling != incoming.trainingCeiling ||
                previous.minimumMastery != incoming.minimumMastery || !SameRules(previous.rules, incoming.rules);
            snapshot = incoming;
            session = requestSession;
            DLWOnlineCharacterRosterService.ApplyProfessionProgress(incoming.characterId,
                new DLWProfessionSkillProgress { skillId = "piloting", mastery = incoming.mastery,
                    xp = incoming.xp, nextPointXp = incoming.nextPointXp, revision = incoming.revision,
                    connected = true, unlocked=incoming.unlocked }, requestSession);
            if (changed) Changed?.Invoke();
        }

        internal static bool CanControl(string definitionId, out string reason)
        {
            reason = string.Empty;
            // The emergency capsule is universally available, including during recovery.
            if (string.IsNullOrEmpty(definitionId)) return true;
            var current = Current;
            if (current == null || current.rules == null)
            { reason = GameLocalization.Text("dlw.piloting.rules_pending"); return false; }
            foreach (var rule in current.rules)
            {
                if (rule == null || rule.definitionId != definitionId) continue;
                if (!Finite(rule.minimumMastery) || rule.minimumMastery < 0) break;
                if(rule.minimumMastery>0 && !current.unlocked)
                { reason=GameLocalization.Text("dlw.professions.locked"); return false; }
                if (current.mastery >= rule.minimumMastery) return true;
                reason = GameLocalization.Format("dlw.piloting.access_required", rule.minimumMastery, current.mastery);
                return false;
            }
            reason = GameLocalization.Text("dlw.piloting.rules_pending");
            return false;
        }

        internal static string Description()
        {
            var current = Current;
            if (current == null) return GameLocalization.Text("dlw.piloting.rules_pending");
            string vessel = DLWPlayerShipHangarService.ActiveShipDefinition?.DisplayName ??
                GameLocalization.Text("dlw.piloting.capsule");
            string reasonKey;
            switch (current.reason)
            {
                case "manual-practice": case "idle": case "autopilot": case "repetition":
                case "capsule-ceiling": case "ship-ceiling": case "skill-required": case "busy":
                case "skill-locked":
                    reasonKey = current.reason; break;
                default: reasonKey = "unverified"; break;
            }
            return GameLocalization.Format("dlw.piloting.progress", current.mastery, current.xp,
                current.nextPointXp, vessel, current.trainingCeiling) + "\n" +
                GameLocalization.Text("dlw.piloting.reason." + reasonKey);
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static bool SameRules(DLWPilotingRule[] left, DLWPilotingRule[] right)
        {
            if (ReferenceEquals(left, right)) return true;
            if (left == null || right == null || left.Length != right.Length) return false;
            for (int i = 0; i < left.Length; i++)
            {
                var a = left[i]; var b = right[i];
                if (a == null || b == null) { if (a != b) return false; continue; }
                if (a.definitionId != b.definitionId || a.minimumMastery != b.minimumMastery ||
                    a.actionDifficulty != b.actionDifficulty || a.trainingCeiling != b.trainingCeiling) return false;
            }
            return true;
        }
    }
}
