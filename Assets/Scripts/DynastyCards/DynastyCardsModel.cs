using System;
using System.Collections.Generic;

namespace MahjongGame.DynastyCards
{
    public enum DynastyRole
    {
        Keeper,
        Loyalist,
        Cultist,
        MirrorSon
    }

    public enum DynastyCardKind
    {
        Accusation,
        Alibi,
        Reconciliation,
        Blackmail,
        Confiscation,
        Courier,
        Archive,
        Dossiers,
        Interrogation,
        AntNestRiot,
        PublicDenunciation,
        CommonTable,
        FrozenWarrant,
        LastCountdown,
        Witness,
        Veil,
        FarSight,
        WhisperWeb,
        BronzeEdict,
        JadeEdict,
        RavenRoute,
        ImperialRoute
    }

    public enum DynastyCardFamily
    {
        Action,
        Permanent,
        Weapon
    }

    [Serializable]
    public sealed class DynastyCard
    {
        public int Id;
        public DynastyCardKind Kind;
        public DynastyCardFamily Family;
        public string Name;
        public string ShortText;
        public int Range;

        public DynastyCard Clone(int id)
        {
            return new DynastyCard
            {
                Id = id,
                Kind = Kind,
                Family = Family,
                Name = Name,
                ShortText = ShortText,
                Range = Range
            };
        }
    }

    [Serializable]
    public sealed class DynastyCharacter
    {
        public string Name;
        public string Epithet;
        public string Ability;
        public int MaxInfluence;
        public string AbilityKey;
    }

    [Serializable]
    public sealed class DynastyPlayer
    {
        public int Seat;
        public string Name;
        public bool IsHuman;
        public bool IsAlive = true;
        public DynastyRole Role;
        public DynastyCharacter Character;
        public int Influence;
        public readonly List<DynastyCard> Hand = new List<DynastyCard>();
        public readonly List<DynastyCard> Board = new List<DynastyCard>();

        public int MaxInfluence => Character == null ? 4 : Character.MaxInfluence;
    }

    public static class DynastyCardsSession
    {
        public static int PlayerCount = 5;
        public static int Seed = Environment.TickCount;
        public static string TableName = "Стол Пепельной Печати";
        public static string HumanName = "Ozkullar";

        public static void Configure(int playerCount, string tableName)
        {
            PlayerCount = Math.Max(4, Math.Min(7, playerCount));
            TableName = string.IsNullOrWhiteSpace(tableName) ? "Стол Пепельной Печати" : tableName.Trim();
            Seed = Environment.TickCount;
        }
    }
}
