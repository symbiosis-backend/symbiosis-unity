using System;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    [Serializable]
    internal sealed class DLWCharacterAptitudes
    {
        public int version;
        public DLWCharacterAptitudeEntry[] entries;
    }

    [Serializable]
    internal sealed class DLWCharacterAptitudeEntry
    {
        public string skillId;
        public string tier;
        public int bonusPercent;
    }

    // Presentation only: assignment and all experience calculations belong to the server.
    internal static class DLWCharacterAptitudePresentation
    {
        private static DLWProfessionCatalog catalog;

        internal static string SkillName(string skillId)
        {
            if (catalog == null) catalog = global::DownloadedResources.Load<DLWProfessionCatalog>("DynastyLegacy/ProfessionCatalog");
            var skill = catalog != null ? catalog.Find(skillId) : null;
            return skill != null ? GameLocalization.Text(skill.nameKey) : Local("Неизвестный навык","Unknown skill","Bilinmeyen beceri","Unbekannte Fertigkeit");
        }

        internal static string TierName(string tier)
        {
            switch (tier)
            {
                case "interest": return Local("Интерес","Interest","İlgi","Interesse");
                case "inclination": return Local("Склонность","Inclination","Yatkınlık","Neigung");
                case "talent": return Local("Талант","Talent","Yetenek","Talent");
                default: return Local("Неизвестная склонность","Unknown aptitude","Bilinmeyen yatkınlık","Unbekannte Neigung");
            }
        }

        private static string Local(string ru,string en,string tr,string de) =>
            (AppSettings.I!=null?AppSettings.I.Language:GameLanguage.Russian) switch
            {GameLanguage.English=>en,GameLanguage.Turkish=>tr,GameLanguage.German=>de,_=>ru};

        internal static Color TierColor(string tier)
        {
            return tier == "talent" ? new Color(.94f, .74f, .35f) :
                tier == "inclination" ? new Color(.43f, .84f, .65f) : new Color(.37f, .82f, .92f);
        }

        internal static string IconKey(string tier)
        {
            return tier == "talent" ? "aptitude-talent" :
                tier == "inclination" ? "aptitude-inclination" : "aptitude-interest";
        }
    }
}
