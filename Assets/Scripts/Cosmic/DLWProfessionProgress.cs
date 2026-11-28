using System;

namespace MahjongGame.Cosmic
{
    [Serializable]
    internal sealed class DLWProfessionSkillProgress
    {
        public string skillId;
        public float mastery;
        public float xp;
        public float nextPointXp;
        public long revision;
        public bool connected;
        public bool unlocked;
        public float trainingCeiling;
    }

    // Read-only projection of optional server roster data; never awards or persists XP.
    internal static class DLWProfessionProgress
    {
        internal static float DisplaySkill(DLWProfessionSkillProgress[] entries, string skillId)
        {
            DLWProfessionSkillProgress latest = null;
            if (entries != null) foreach (var entry in entries)
                if (entry != null && entry.skillId == skillId && (latest == null || entry.revision > latest.revision)) latest = entry;
            if (latest == null) return 0;
            float fraction = latest.nextPointXp > 0 && (latest.trainingCeiling <= 0 || latest.mastery < latest.trainingCeiling) && !float.IsNaN(latest.xp) && !float.IsInfinity(latest.xp)
                ? Math.Max(0, Math.Min(.9999f, latest.xp / latest.nextPointXp)) : 0;
            return Math.Max(0, Math.Min(100, Skill(entries, skillId) + fraction));
        }
        internal static bool IsUnlocked(DLWProfessionSkillProgress[] entries, string skillId)
        {
            if(entries==null) return false;
            DLWProfessionSkillProgress latest=null;
            foreach(var entry in entries)
                if(entry!=null && entry.skillId==skillId && (latest==null || entry.revision>latest.revision)) latest=entry;
            return latest!=null && latest.unlocked;
        }
        internal static bool IsDirectionUnlocked(DLWProfessionCatalog catalog, string directionId, DLWProfessionSkillProgress[] entries)
        {
            if(catalog?.skills==null) return false;
            foreach(var skill in catalog.skills)
                if(skill!=null && skill.directionId==directionId && IsUnlocked(entries,skill.id)) return true;
            return false;
        }
        internal static bool HasDirectionProgress(DLWProfessionCatalog catalog, string directionId,
            DLWProfessionSkillProgress[] entries)
        {
            if (catalog == null || catalog.skills == null || entries == null) return false;
            foreach (var skill in catalog.skills)
            {
                if (skill == null || skill.directionId != directionId) continue;
                if (Skill(entries, skill.id) > 0) return true;
                foreach (var entry in entries)
                    if (entry != null && entry.skillId == skill.id && entry.xp > 0 &&
                        !float.IsInfinity(entry.xp) && !float.IsNaN(entry.xp)) return true;
            }
            return false;
        }

        internal static float Skill(DLWProfessionSkillProgress[] entries, string skillId)
        {
            float value = 0;
            if (entries == null) return value;
            foreach (var entry in entries)
            {
                if (entry == null || entry.skillId != skillId || float.IsNaN(entry.mastery)
                    || float.IsInfinity(entry.mastery)) continue;
                value = Math.Max(value, Math.Max(0, Math.Min(100, entry.mastery)));
            }
            return value;
        }

        internal static float Direction(DLWProfessionCatalog catalog, string directionId,
            DLWProfessionSkillProgress[] entries)
        {
            if (catalog == null || catalog.skills == null) return 0;
            float total = 0; int count = 0;
            foreach (var skill in catalog.skills)
            {
                if (skill == null || skill.directionId != directionId) continue;
                total += Skill(entries, skill.id); count++;
            }
            return count == 0 ? 0 : total / count;
        }
    }
}
