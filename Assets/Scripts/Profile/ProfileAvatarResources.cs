using System;
using UnityEngine;

namespace MahjongGame
{
    public static class ProfileAvatarResources
    {
        private const string MalePath = "ProfileAvatars/AvatarsMale";
        private const string FemalePath = "ProfileAvatars/AvatarsFemale";
        private const int ReservedMaleAssetNumber = 14;
        private const int ReservedFemaleAssetNumber = 9;
        private const string BlackYangProfileKey = "blackyang";
        private const string WhiteYinProfileKey = "whiteyin";

        private static Sprite[] maleSprites;
        private static Sprite[] femaleSprites;
        private static Sprite[] selectableMaleSprites;
        private static Sprite[] selectableFemaleSprites;

        public static Sprite[] GetSprites(PlayerGender gender)
        {
            return gender == PlayerGender.Female ? GetFemaleSprites() : GetMaleSprites();
        }

        public static Sprite GetSprite(PlayerGender gender, int avatarId)
        {
            Sprite[] sprites = GetAllSprites(gender);
            if (sprites == null || sprites.Length == 0)
                return null;

            int index = Mathf.Clamp(avatarId, 0, sprites.Length - 1);
            return sprites[index];
        }

        public static Sprite GetDisplaySprite(PlayerProfile profile)
        {
            if (profile == null)
                return null;

            Sprite selectedPhoto = Application.isPlaying ? ProfilePhotoAlbumRuntime.GetSelectedAvatarSprite(profile) : null;
            if (selectedPhoto != null)
                return selectedPhoto;

            if (profile.IsDeveloper)
            {
                Sprite creatorSprite = GetCreatorSprite(profile.DisplayName);
                if (creatorSprite != null)
                    return creatorSprite;
            }

            return GetRegularSprite(profile.Gender, profile.AvatarId);
        }

        public static Sprite GetDeveloperSprite()
        {
            return GetReservedSprite(GetAllMaleSprites(), ReservedMaleAssetNumber);
        }

        public static Sprite GetWhiteYinSprite()
        {
            return GetReservedSprite(GetAllFemaleSprites(), ReservedFemaleAssetNumber);
        }

        public static Sprite GetCreatorSprite(string profileName)
        {
            string profileKey = NormalizeProfileKey(profileName);
            if (profileKey == BlackYangProfileKey)
                return GetDeveloperSprite();

            if (profileKey == WhiteYinProfileKey)
                return GetWhiteYinSprite();

            return null;
        }

        private static Sprite GetReservedSprite(Sprite[] sprites, int reservedAssetNumber)
        {
            for (int i = 0; i < sprites.Length; i++)
            {
                Sprite sprite = sprites[i];
                if (sprite != null && ExtractNumber(sprite.name) == reservedAssetNumber)
                    return sprite;
            }

            return null;
        }

        private static string NormalizeProfileKey(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            char[] buffer = new char[value.Length];
            int length = 0;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (!char.IsLetterOrDigit(c))
                    continue;

                buffer[length++] = char.ToLowerInvariant(c);
            }

            return length > 0 ? new string(buffer, 0, length) : string.Empty;
        }

        public static Sprite GetRegularSprite(PlayerGender gender, int avatarId)
        {
            Sprite sprite = GetSprite(gender, avatarId);
            int reservedAssetNumber = gender == PlayerGender.Female
                ? ReservedFemaleAssetNumber
                : ReservedMaleAssetNumber;

            if (sprite == null || ExtractNumber(sprite.name) != reservedAssetNumber)
                return sprite;

            Sprite[] selectableSprites = GetSprites(gender);
            return selectableSprites != null && selectableSprites.Length > 0
                ? selectableSprites[0]
                : null;
        }

        public static int GetAvatarId(PlayerGender gender, int visibleIndex)
        {
            Sprite[] sprites = GetSprites(gender);
            if (sprites == null || sprites.Length == 0)
                return 0;

            int index = Mathf.Clamp(visibleIndex, 0, sprites.Length - 1);
            Sprite selected = sprites[index];
            Sprite[] allSprites = GetAllSprites(gender);
            for (int i = 0; i < allSprites.Length; i++)
            {
                if (ReferenceEquals(allSprites[i], selected))
                    return i;
            }

            return index;
        }

        public static Sprite[] GetMaleSprites()
        {
            if (selectableMaleSprites == null)
                selectableMaleSprites = FilterReserved(GetAllMaleSprites(), ReservedMaleAssetNumber);

            return selectableMaleSprites;
        }

        public static Sprite[] GetFemaleSprites()
        {
            if (selectableFemaleSprites == null)
                selectableFemaleSprites = FilterReserved(GetAllFemaleSprites(), ReservedFemaleAssetNumber);

            return selectableFemaleSprites;
        }

        private static Sprite[] GetAllSprites(PlayerGender gender)
        {
            return gender == PlayerGender.Female ? GetAllFemaleSprites() : GetAllMaleSprites();
        }

        private static Sprite[] GetAllMaleSprites()
        {
            if (maleSprites == null)
                maleSprites = LoadSorted(MalePath);

            return maleSprites;
        }

        private static Sprite[] GetAllFemaleSprites()
        {
            if (femaleSprites == null)
                femaleSprites = LoadSorted(FemalePath);

            return femaleSprites;
        }

        private static Sprite[] FilterReserved(Sprite[] sprites, int reservedAssetNumber)
        {
            if (sprites == null || sprites.Length == 0)
                return Array.Empty<Sprite>();

            int allowedCount = 0;
            for (int i = 0; i < sprites.Length; i++)
            {
                if (sprites[i] != null && ExtractNumber(sprites[i].name) != reservedAssetNumber)
                    allowedCount++;
            }

            Sprite[] allowed = new Sprite[allowedCount];
            int writeIndex = 0;
            for (int i = 0; i < sprites.Length; i++)
            {
                Sprite sprite = sprites[i];
                if (sprite == null || ExtractNumber(sprite.name) == reservedAssetNumber)
                    continue;

                allowed[writeIndex++] = sprite;
            }

            return allowed;
        }

        private static Sprite[] LoadSorted(string resourcePath)
        {
            Sprite[] sprites = global::DownloadedResources.LoadAll<Sprite>(resourcePath);
            if (sprites == null || sprites.Length == 0)
                return Array.Empty<Sprite>();

            Array.Sort(sprites, CompareSprites);
            return sprites;
        }

        private static int CompareSprites(Sprite left, Sprite right)
        {
            int leftNumber = ExtractNumber(left != null ? left.name : string.Empty);
            int rightNumber = ExtractNumber(right != null ? right.name : string.Empty);

            if (leftNumber != rightNumber)
                return leftNumber.CompareTo(rightNumber);

            return string.Compare(
                left != null ? left.name : string.Empty,
                right != null ? right.name : string.Empty,
                StringComparison.OrdinalIgnoreCase);
        }

        private static int ExtractNumber(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return int.MaxValue;

            int result = 0;
            bool found = false;

            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c < '0' || c > '9')
                {
                    if (found)
                        break;

                    continue;
                }

                found = true;
                result = result * 10 + (c - '0');
            }

            return found ? result : int.MaxValue;
        }
    }

    public static class ProfileAvatarBuilderCatalog
    {
        public const string DefaultPortraitId = "female_01";
        public const string DefaultBackgroundId = "cosmic";
        public const string DefaultFrameId = "imperial";

        private const string ResourceRoot = "ProfileAvatars/BuilderPrototype/";

        public static readonly string[] PortraitIds =
        {
            "female_01", "female_02", "female_03", "female_04", "female_05",
            "female_06", "female_07", "female_08", "female_09", "female_10",
            "female_11", "female_12", "female_13", "female_14", "female_15",
            "female_16", "female_17", "female_18", "female_19", "female_20",
            "male_01", "male_02", "male_03", "male_04", "male_05",
            "male_06", "male_07", "male_08", "male_09", "male_10",
            "male_11", "male_12", "male_13", "male_14", "male_15",
            "male_16", "male_17", "male_18", "male_19", "male_20"
        };

        public static readonly string[] BackgroundIds =
        {
            "cosmic", "fleet", "crimson", "horizon", "citadel",
            "asteroids", "wormhole", "solar", "emerald", "void"
        };

        public static readonly string[] FrameIds =
        {
            "imperial", "shadow", "solar", "void", "dynasty",
            "stealth", "industrial", "biotech", "royal", "relic",
            "quantum", "nebula", "plasma", "sentinel", "nomad",
            "cyber", "crystalline", "volcanic", "lunar", "alliance"
        };

        public static string NormalizePortraitId(string value)
        {
            return Normalize(value, PortraitIds);
        }

        public static string NormalizeBackgroundId(string value)
        {
            return Normalize(value, BackgroundIds);
        }

        public static string NormalizeFrameId(string value)
        {
            return Normalize(value, FrameIds);
        }

        public static string ResolvePortraitId(string value)
        {
            string normalized = NormalizePortraitId(value);
            return string.IsNullOrEmpty(normalized) ? DefaultPortraitId : normalized;
        }

        public static string ResolveBackgroundId(string value)
        {
            string normalized = NormalizeBackgroundId(value);
            return string.IsNullOrEmpty(normalized) ? DefaultBackgroundId : normalized;
        }

        public static string ResolveFrameId(string value)
        {
            string normalized = NormalizeFrameId(value);
            return string.IsNullOrEmpty(normalized) ? DefaultFrameId : normalized;
        }

        public static Sprite GetPortraitSprite(string id)
        {
            string normalized = NormalizePortraitId(id);
            return string.IsNullOrEmpty(normalized)
                ? null
                : LoadSingleSprite(ResourceRoot + "silhouette_" + normalized);
        }

        public static Sprite GetBackgroundSprite(string id)
        {
            string normalized = NormalizeBackgroundId(id);
            return string.IsNullOrEmpty(normalized)
                ? null
                : LoadSingleSprite(ResourceRoot + "background_" + normalized);
        }

        public static Sprite GetFrameSprite(string id)
        {
            string normalized = NormalizeFrameId(id);
            return string.IsNullOrEmpty(normalized)
                ? null
                : LoadSingleSprite(ResourceRoot + "frame_" + normalized);
        }

        public static string GetPortraitLabel(string id)
        {
            string normalized = NormalizePortraitId(id);
            if (normalized.StartsWith("female_", StringComparison.Ordinal))
                return "Ж-" + normalized.Substring("female_".Length);

            if (normalized.StartsWith("male_", StringComparison.Ordinal))
                return "М-" + normalized.Substring("male_".Length);

            return "ПЕРСОНАЖ";
        }

        public static string GetBackgroundLabel(string id)
        {
            return NormalizeBackgroundId(id) switch
            {
                "fleet" => "ФЛОТ",
                "crimson" => "БАГРОВЫЙ",
                "horizon" => "ГОРИЗОНТ",
                "citadel" => "ЦИТАДЕЛЬ",
                "asteroids" => "АСТЕРОИДЫ",
                "wormhole" => "ЧЕРВОТОЧИНА",
                "solar" => "СОЛНЕЧНЫЙ",
                "emerald" => "ИЗУМРУДНЫЙ",
                "void" => "ПУСТОТА",
                _ => "КОСМОС"
            };
        }

        public static string GetFrameLabel(string id)
        {
            return NormalizeFrameId(id) switch
            {
                "shadow" => "ТЕНЕВАЯ",
                "solar" => "СОЛНЕЧНАЯ",
                "void" => "ПУСТОТА",
                "dynasty" => "ДИНАСТИЯ",
                "stealth" => "СКРЫТНОСТЬ",
                "industrial" => "ИНДУСТРИЯ",
                "biotech" => "БИОТЕХ",
                "royal" => "КОРОЛЕВСКАЯ",
                "relic" => "РЕЛИКТ",
                "quantum" => "КВАНТОВАЯ",
                "nebula" => "ТУМАННОСТЬ",
                "plasma" => "ПЛАЗМЕННАЯ",
                "sentinel" => "СТРАЖ",
                "nomad" => "КОЧЕВНИК",
                "cyber" => "КИБЕР",
                "crystalline" => "КРИСТАЛЛ",
                "volcanic" => "ВУЛКАН",
                "lunar" => "ЛУННАЯ",
                "alliance" => "АЛЬЯНС",
                _ => "ИМПЕРСКАЯ"
            };
        }

        private static string Normalize(string value, string[] allowed)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            string normalized = value.Trim().ToLowerInvariant();
            for (int i = 0; i < allowed.Length; i++)
            {
                if (string.Equals(normalized, allowed[i], StringComparison.Ordinal))
                    return allowed[i];
            }

            return string.Empty;
        }

        private static Sprite LoadSingleSprite(string resourcePath)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(resourcePath);
            if (sprite != null)
                return sprite;

            Sprite[] sprites = global::DownloadedResources.LoadAll<Sprite>(resourcePath);
            return sprites != null && sprites.Length > 0 ? sprites[0] : null;
        }
    }
}
