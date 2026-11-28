using System;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    // Catalog definitions only. Character progression belongs to the server.
    [CreateAssetMenu(menuName = "Dynasty Legacy/Profession catalog")]
    public sealed class DLWProfessionCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Direction
        {
            public string id;
            public string nameKey;
            public string professionsKey;
        }

        [Serializable]
        public sealed class Skill
        {
            public string id;
            public int number;
            public string directionId;
            public string nameKey;
            public string descriptionKey;
            public string practiceKey;
            public string specializationsKey;
            public string equipmentKey;
            public string limitsKey;
            public int phase;
            public string[] relatedIds;
        }

        public Direction[] directions = Array.Empty<Direction>();
        public Skill[] skills = Array.Empty<Skill>();

        public Skill Find(string id)
        {
            foreach (Skill skill in skills) if (skill.id == id) return skill;
            return null;
        }
    }
}
