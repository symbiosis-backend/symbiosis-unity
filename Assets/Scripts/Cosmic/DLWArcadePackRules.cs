using System;

namespace MahjongGame.Cosmic
{
    internal enum DLWArcadePackReward
    {
        None,
        Upgrade,
        Weapon
    }

    /// <summary>Pure combat rules for the single, continuous Last Light encounter.</summary>
    internal static class DLWArcadePackRules
    {
        internal const int PackCount = 40;
        internal const int SegmentsPerPack = 5;
        internal const int EnemyTypeCount = 10;
        // Keep the same body-feed cadence after compacting segment spacing .038 -> .026.
        internal const float BodySpacing = .026f;
        internal const float AdvanceSpeed = .028f * BodySpacing / .038f;
        internal static bool TryMarkChainTarget(ref ulong visited,int packId)
        {
            if(packId<0 || packId>=PackCount)return false;
            ulong mask=1UL<<packId;if((visited&mask)!=0)return false;
            visited|=mask;return true;
        }

        internal static float MaxHealth(int packId)
        {
            if (packId < 0 || packId >= PackCount) return 0f;
            if (packId == 0) return 100f;
            if (packId == 1) return 200f;
            if (packId == 2) return 400f;
            if (packId == 3) return 500f;
            return 500f * (float)Math.Pow(1.07d, packId - 3);
        }

        internal static int EnemyType(int packId)
        {
            return packId < 0 ? -1 : packId % EnemyTypeCount;
        }

        internal static DLWArcadePackReward Reward(int packId)
        {
            if (packId < 0 || packId >= PackCount) return DLWArcadePackReward.None;
            int ordinalInCycle = (packId + 1) % 4;
            if (ordinalInCycle == 3) return DLWArcadePackReward.Upgrade;
            return ordinalInCycle == 0 ? DLWArcadePackReward.Weapon : DLWArcadePackReward.None;
        }

        /// <summary>Maps a live segment index to its stable five-body pack; index zero is always the head.</summary>
        internal static int PackIdForSegment(int index, int count, int[] bodyIds)
        {
            if (bodyIds == null || index <= 0 || index >= count || index >= bodyIds.Length)
                return -1;
            int bodyId = bodyIds[index];
            if (bodyId < 0) return -1;
            int packId = bodyId / SegmentsPerPack;
            return packId < PackCount ? packId : -1;
        }

        /// <summary>
        /// Removes one contiguous body pack without teleporting any surviving segment. The head
        /// remains at index zero and keeps body ID -1. Returns the unchanged count for invalid input.
        /// </summary>
        internal static int Collapse(
            int[] bodyIds,
            float[] recoil,
            float[] hitUntil,
            int segmentCount,
            int start,
            int removed,
            ref float travel,
            float spacing)
        {
            if (bodyIds == null || recoil == null || hitUntil == null ||
                segmentCount <= 0 || segmentCount > bodyIds.Length ||
                segmentCount > recoil.Length || segmentCount > hitUntil.Length ||
                start <= 0 || removed <= 0 || start >= segmentCount ||
                removed > segmentCount - start || spacing <= 0f ||
                float.IsNaN(spacing) || float.IsInfinity(spacing))
                return segmentCount;

            float retreat = removed * spacing;
            if (float.IsInfinity(retreat)) return segmentCount;
            travel -= retreat;
            for (int front = 0; front < start; front++)
                recoil[front] += retreat;

            int newCount = segmentCount - removed;
            for (int back = start; back < newCount; back++)
            {
                int source = back + removed;
                bodyIds[back] = bodyIds[source];
                recoil[back] = recoil[source];
                hitUntil[back] = hitUntil[source];
            }
            return newCount;
        }

        /// <summary>
        /// Ten enemy archetypes use the sixteen weapon catalog IDs directly. Every matchup
        /// remains viable; 1.35 is a weakness and values below one are soft resistance.
        /// </summary>
        internal static float DamageMultiplier(int enemyType, int weaponKind)
        {
            if (enemyType < 0 || enemyType >= EnemyTypeCount || weaponKind < 0 || weaponKind > 15)
                return 1f;

            switch (enemyType)
            {
                // Armored: penetrators and corrosion open the shell.
                case 0: return IsOneOf(weaponKind, 3, 10, 13) ? 1.35f : IsOneOf(weaponKind, 4, 14) ? .75f : 1f;
                // Shielded: ion and electrical overload beat coherent energy.
                case 1: return IsOneOf(weaponKind, 6, 11) ? 1.35f : IsOneOf(weaponKind, 1, 2) ? .8f : 1f;
                // Swarm: wide or chaining attacks outperform single heavy shots.
                case 2: return IsOneOf(weaponKind, 4, 5, 9) ? 1.35f : IsOneOf(weaponKind, 0, 3) ? .65f : 1f;
                // Volatile: cryogenic and sonic attacks suppress unstable heat.
                case 3: return IsOneOf(weaponKind, 8, 14) ? 1.35f : IsOneOf(weaponKind, 2, 5) ? .7f : 1f;
                // Regenerating: persistent flame and acid prevent recovery.
                case 4: return IsOneOf(weaponKind, 5, 10) ? 1.35f : IsOneOf(weaponKind, 8, 15) ? .85f : 1f;
                // Evasive: tracking and ricochet weapons catch lateral movement.
                case 5: return IsOneOf(weaponKind, 7, 9, 15) ? 1.35f : IsOneOf(weaponKind, 3, 13) ? .7f : 1f;
                // Crystalline: plasma and resonance fracture the lattice.
                case 6: return IsOneOf(weaponKind, 2, 14) ? 1.35f : IsOneOf(weaponKind, 0, 1) ? .75f : 1f;
                // Gravity-bound: ion and gravity weapons destabilize its anchor.
                case 7: return IsOneOf(weaponKind, 11, 12) ? 1.35f : IsOneOf(weaponKind, 7, 13) ? .8f : 1f;
                // Massive: large kinetic impacts beat its bulk.
                case 8: return IsOneOf(weaponKind, 0, 13) ? 1.35f : IsOneOf(weaponKind, 6, 9) ? .75f : 1f;
                // Adaptive: precision energy and autonomous fire bypass adaptation.
                case 9: return IsOneOf(weaponKind, 1, 14, 15) ? 1.35f : IsOneOf(weaponKind, 0, 4) ? .8f : 1f;
                default: return 1f;
            }
        }

        private static bool IsOneOf(int value, int first, int second)
        {
            return value == first || value == second;
        }

        private static bool IsOneOf(int value, int first, int second, int third)
        {
            return value == first || value == second || value == third;
        }
    }

    internal readonly struct HitResult
    {
        internal readonly float Applied;
        internal readonly bool Destroyed;
        internal readonly DLWArcadePackReward Reward;

        internal HitResult(float applied, bool destroyed, DLWArcadePackReward reward)
        {
            Applied = applied;
            Destroyed = destroyed;
            Reward = reward;
        }
    }

    /// <summary>Owns one shared health pool for each five-segment body pack.</summary>
    internal sealed class DLWArcadePackState
    {
        private readonly float[] remaining = new float[DLWArcadePackRules.PackCount];
        private int destroyedCount;

        internal int DestroyedCount => destroyedCount;
        internal int RemainingCount => DLWArcadePackRules.PackCount - destroyedCount;

        internal DLWArcadePackState()
        {
            Reset();
        }

        internal bool IsAlive(int packId)
        {
            return IsValid(packId) && remaining[packId] > 0f;
        }

        internal float Health(int packId)
        {
            return IsValid(packId) ? remaining[packId] : 0f;
        }

        internal float Maximum(int packId)
        {
            return DLWArcadePackRules.MaxHealth(packId);
        }

        internal void Reset()
        {
            destroyedCount = 0;
            for (int packId = 0; packId < remaining.Length; packId++)
                remaining[packId] = DLWArcadePackRules.MaxHealth(packId);
        }

        internal HitResult Hit(int packId, float rawDamage, int weaponKind)
        {
            if (!IsValid(packId) || !IsAlive(packId) || rawDamage <= 0f ||
                float.IsNaN(rawDamage) || float.IsInfinity(rawDamage))
                return default;

            double scaled = (double)rawDamage * DLWArcadePackRules.DamageMultiplier(
                DLWArcadePackRules.EnemyType(packId), weaponKind);
            float scaledDamage = scaled >= float.MaxValue ? float.MaxValue : (float)scaled;

            float applied = Math.Min(remaining[packId], scaledDamage);
            remaining[packId] -= applied;
            if (remaining[packId] > 0f)
                return new HitResult(applied, false, DLWArcadePackReward.None);

            remaining[packId] = 0f;
            destroyedCount++;
            return new HitResult(applied, true, DLWArcadePackRules.Reward(packId));
        }

        private static bool IsValid(int packId)
        {
            return packId >= 0 && packId < DLWArcadePackRules.PackCount;
        }
    }
}
