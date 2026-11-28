using System;
using System.Collections.Generic;

namespace MahjongGame.Cosmic
{
    public enum DLWOkeyRackSortMode
    {
        Colors,
        Melds,
        Pairs,
        Numbers
    }

    /// <summary>
    /// Builds a presentation-only rack layout. It never changes hand ownership or
    /// rule state. Meld sorting enumerates only plausible runs and sets, validates
    /// every candidate through DLWOkeyRules.ValidateMeld, then uses a memoized
    /// maximum-coverage set-packing search over at most 15 owned tiles.
    ///
    /// The sorter assumes a canonical Okey hand (at most two real wildcards). It
    /// still validates IDs and hand size, and always conserves every accepted ID.
    /// </summary>
    public static class DLWOkeyRackSorter
    {
        private enum CandidateKind
        {
            Run,
            Set,
            Pair
        }

        private sealed class Candidate
        {
            public int Mask;
            public int[] OrderedIndices;
            public CandidateKind Kind;
            public int SortKey;
            public int Preference;
        }

        private sealed class Plan
        {
            public int CoveredCount;
            public int CoveredMask;
            public int Preference;
            public readonly List<Candidate> Groups = new List<Candidate>();

            public Plan Add(Candidate candidate)
            {
                Plan result = new Plan
                {
                    CoveredCount = CoveredCount + candidate.OrderedIndices.Length,
                    CoveredMask = CoveredMask | candidate.Mask,
                    Preference = Preference + candidate.Preference
                };
                result.Groups.AddRange(Groups);
                result.Groups.Add(candidate);
                return result;
            }
        }

        /// <summary>
        /// Returns exactly DLWOkeyRack.SlotCount slots. Empty slots contain
        /// DLWOkeyRack.Empty and every accepted hand ID occurs exactly once.
        /// False jokers use the fixed wildcard face but are never wildcard
        /// substitutes. A real wildcard may complete any valid meld or pair.
        /// </summary>
        public static int[] Arrange(
            IReadOnlyList<DLWOkeyRules.Tile> hand,
            int wildColor,
            int wildNumber,
            DLWOkeyRackSortMode mode)
        {
            ValidateInput(hand, wildColor, wildNumber, mode);

            List<int[]> groups;
            if (mode == DLWOkeyRackSortMode.Colors)
                groups = BuildColorGroups(hand, wildColor, wildNumber);
            else if (mode == DLWOkeyRackSortMode.Numbers)
                groups = BuildNumberGroups(hand, wildColor, wildNumber);
            else if (mode == DLWOkeyRackSortMode.Melds)
                groups = BuildMeldGroups(hand, wildColor, wildNumber);
            else
                groups = BuildPairGroups(hand, wildColor, wildNumber);

            return PlaceGroups(hand, groups);
        }

        private static void ValidateInput(
            IReadOnlyList<DLWOkeyRules.Tile> hand,
            int wildColor,
            int wildNumber,
            DLWOkeyRackSortMode mode)
        {
            if (hand == null)
                throw new ArgumentNullException("hand");
            if (hand.Count > DLWOkeyRack.MaxOwnedTiles)
                throw new ArgumentException("An Okey rack cannot own more than 15 tiles.", "hand");
            if (wildColor < 0 || wildColor >= DLWOkeyRules.NumberOfColors)
                throw new ArgumentOutOfRangeException("wildColor");
            if (wildNumber < DLWOkeyRules.MinimumNumber ||
                wildNumber > DLWOkeyRules.MaximumNumber)
                throw new ArgumentOutOfRangeException("wildNumber");
            if (mode < DLWOkeyRackSortMode.Colors || mode > DLWOkeyRackSortMode.Numbers)
                throw new ArgumentOutOfRangeException("mode");

            HashSet<int> ids = new HashSet<int>();
            for (int index = 0; index < hand.Count; index++)
            {
                if (hand[index].Id < 0 || !ids.Add(hand[index].Id))
                    throw new ArgumentException("Tile IDs must be unique and non-negative.", "hand");
            }
        }

        private static List<int[]> BuildColorGroups(
            IReadOnlyList<DLWOkeyRules.Tile> hand,
            int wildColor,
            int wildNumber)
        {
            List<int[]> result = new List<int[]>();
            for (int color = 0; color < DLWOkeyRules.NumberOfColors; color++)
            {
                List<int> indices = new List<int>();
                for (int index = 0; index < hand.Count; index++)
                {
                    if (EffectiveColor(hand[index], wildColor) == color)
                        indices.Add(index);
                }

                indices.Sort(delegate(int left, int right)
                {
                    int comparison = EffectiveNumber(hand[left], wildNumber).CompareTo(
                        EffectiveNumber(hand[right], wildNumber));
                    return comparison != 0 ? comparison : left.CompareTo(right);
                });
                if (indices.Count > 0)
                    result.Add(indices.ToArray());
            }
            return result;
        }

        private static List<int[]> BuildNumberGroups(
            IReadOnlyList<DLWOkeyRules.Tile> hand,
            int wildColor,
            int wildNumber)
        {
            List<int[]> result = new List<int[]>();
            for (int number = DLWOkeyRules.MinimumNumber;
                 number <= DLWOkeyRules.MaximumNumber;
                 number++)
            {
                List<int> indices = new List<int>();
                for (int index = 0; index < hand.Count; index++)
                {
                    if (EffectiveNumber(hand[index], wildNumber) == number)
                        indices.Add(index);
                }
                indices.Sort(delegate(int left, int right)
                {
                    int comparison = EffectiveColor(hand[left], wildColor).CompareTo(
                        EffectiveColor(hand[right], wildColor));
                    return comparison != 0 ? comparison : left.CompareTo(right);
                });
                if (indices.Count > 0)
                    result.Add(indices.ToArray());
            }
            return result;
        }

        private static List<int[]> BuildMeldGroups(
            IReadOnlyList<DLWOkeyRules.Tile> hand,
            int wildColor,
            int wildNumber)
        {
            List<Candidate> candidates = EnumerateMeldCandidates(hand, wildColor, wildNumber);
            Plan best = FindBestPlan(hand.Count, candidates);
            best.Groups.Sort(CompareCandidates);

            List<int[]> result = new List<int[]>();
            bool[] used = new bool[hand.Count];
            for (int groupIndex = 0; groupIndex < best.Groups.Count; groupIndex++)
            {
                int[] ordered = best.Groups[groupIndex].OrderedIndices;
                result.Add((int[])ordered.Clone());
                for (int index = 0; index < ordered.Length; index++)
                    used[ordered[index]] = true;
            }

            AddStableLeftovers(result, used);
            return result;
        }

        private static List<int[]> BuildPairGroups(
            IReadOnlyList<DLWOkeyRules.Tile> hand,
            int wildColor,
            int wildNumber)
        {
            List<Candidate> candidates = EnumeratePairCandidates(hand, wildColor, wildNumber);
            Plan best = FindBestPlan(hand.Count, candidates);
            best.Groups.Sort(CompareCandidates);

            List<int[]> result = new List<int[]>();
            bool[] used = new bool[hand.Count];
            for (int groupIndex = 0; groupIndex < best.Groups.Count; groupIndex++)
            {
                int[] ordered = best.Groups[groupIndex].OrderedIndices;
                result.Add((int[])ordered.Clone());
                for (int index = 0; index < ordered.Length; index++)
                    used[ordered[index]] = true;
            }

            AddStableLeftovers(result, used);
            return result;
        }

        private static void AddStableLeftovers(List<int[]> groups, bool[] used)
        {
            List<int> leftovers = new List<int>();
            for (int index = 0; index < used.Length; index++)
            {
                if (!used[index])
                    leftovers.Add(index);
            }
            if (leftovers.Count > 0)
                groups.Add(leftovers.ToArray());
        }

        private static List<Candidate> EnumerateMeldCandidates(
            IReadOnlyList<DLWOkeyRules.Tile> hand,
            int wildColor,
            int wildNumber)
        {
            Dictionary<int, Candidate> unique = new Dictionary<int, Candidate>();
            List<int> wildcards = FindWildcards(hand, wildColor, wildNumber);

            for (int color = 0; color < DLWOkeyRules.NumberOfColors; color++)
            {
                for (int start = DLWOkeyRules.MinimumNumber;
                     start <= DLWOkeyRules.MaximumNumber - 2;
                     start++)
                {
                    int maximumLength = DLWOkeyRules.MaximumNumber - start + 1;
                    for (int length = 3; length <= maximumLength; length++)
                    {
                        int[] numbers = new int[length];
                        for (int offset = 0; offset < length; offset++)
                            numbers[offset] = start + offset;
                        EnumerateRunPattern(
                            hand, wildColor, wildNumber, wildcards, color, numbers, unique);
                    }
                }

                // Legal wrapped sequences end at 1: 12-13-1, 11-12-13-1, ...
                for (int start = 2; start <= 12; start++)
                {
                    int length = DLWOkeyRules.MaximumNumber - start + 2;
                    int[] numbers = new int[length];
                    for (int offset = 0; offset < length - 1; offset++)
                        numbers[offset] = start + offset;
                    numbers[length - 1] = DLWOkeyRules.MinimumNumber;
                    EnumerateRunPattern(
                        hand, wildColor, wildNumber, wildcards, color, numbers, unique);
                }
            }

            for (int number = DLWOkeyRules.MinimumNumber;
                 number <= DLWOkeyRules.MaximumNumber;
                 number++)
            {
                List<int> pool = new List<int>();
                for (int index = 0; index < hand.Count; index++)
                {
                    if (IsRealWildcard(hand[index], wildColor, wildNumber) ||
                        EffectiveNumber(hand[index], wildNumber) == number)
                        pool.Add(index);
                }
                EnumerateSetCombinations(
                    hand, wildColor, wildNumber, pool, 0, 0, new List<int>(), unique);
            }

            List<Candidate> result = new List<Candidate>(unique.Values);
            result.Sort(CompareCandidates);
            return result;
        }

        private static void EnumerateRunPattern(
            IReadOnlyList<DLWOkeyRules.Tile> hand,
            int wildColor,
            int wildNumber,
            List<int> wildcards,
            int color,
            int[] numbers,
            Dictionary<int, Candidate> unique)
        {
            List<int>[] options = new List<int>[numbers.Length];
            for (int position = 0; position < numbers.Length; position++)
            {
                options[position] = new List<int>();
                for (int index = 0; index < hand.Count; index++)
                {
                    if (!IsRealWildcard(hand[index], wildColor, wildNumber) &&
                        EffectiveColor(hand[index], wildColor) == color &&
                        EffectiveNumber(hand[index], wildNumber) == numbers[position])
                        options[position].Add(index);
                }
                options[position].AddRange(wildcards);
                if (options[position].Count == 0)
                    return;
            }

            int[] selection = new int[numbers.Length];
            EnumerateRunChoices(
                hand, wildColor, wildNumber, color, numbers[0], options,
                0, 0, selection, unique);
        }

        private static void EnumerateRunChoices(
            IReadOnlyList<DLWOkeyRules.Tile> hand,
            int wildColor,
            int wildNumber,
            int color,
            int firstNumber,
            List<int>[] options,
            int position,
            int usedMask,
            int[] selection,
            Dictionary<int, Candidate> unique)
        {
            if (position == options.Length)
            {
                int[] ordered = (int[])selection.Clone();
                AddValidatedMeldCandidate(
                    hand, wildColor, wildNumber, ordered, CandidateKind.Run,
                    color * 100 + firstNumber, unique);
                return;
            }

            for (int option = 0; option < options[position].Count; option++)
            {
                int index = options[position][option];
                int bit = 1 << index;
                if ((usedMask & bit) != 0)
                    continue;
                selection[position] = index;
                EnumerateRunChoices(
                    hand, wildColor, wildNumber, color, firstNumber, options,
                    position + 1, usedMask | bit, selection, unique);
            }
        }

        private static void EnumerateSetCombinations(
            IReadOnlyList<DLWOkeyRules.Tile> hand,
            int wildColor,
            int wildNumber,
            List<int> pool,
            int start,
            int targetSize,
            List<int> selection,
            Dictionary<int, Candidate> unique)
        {
            if (targetSize == 0)
            {
                EnumerateSetCombinations(
                    hand, wildColor, wildNumber, pool, 0, 3, selection, unique);
                EnumerateSetCombinations(
                    hand, wildColor, wildNumber, pool, 0, 4, selection, unique);
                return;
            }

            if (selection.Count == targetSize)
            {
                int[] ordered = OrderSet(hand, selection, wildColor, wildNumber);
                int number = FindSetNumber(hand, ordered, wildColor, wildNumber);
                AddValidatedMeldCandidate(
                    hand, wildColor, wildNumber, ordered, CandidateKind.Set,
                    10000 + number, unique);
                return;
            }

            int stillNeeded = targetSize - selection.Count;
            for (int position = start; position <= pool.Count - stillNeeded; position++)
            {
                selection.Add(pool[position]);
                EnumerateSetCombinations(
                    hand, wildColor, wildNumber, pool, position + 1,
                    targetSize, selection, unique);
                selection.RemoveAt(selection.Count - 1);
            }
        }

        private static int[] OrderSet(
            IReadOnlyList<DLWOkeyRules.Tile> hand,
            IReadOnlyList<int> selection,
            int wildColor,
            int wildNumber)
        {
            List<int> naturals = new List<int>();
            List<int> wildcards = new List<int>();
            bool[] occupiedColors = new bool[DLWOkeyRules.NumberOfColors];
            for (int index = 0; index < selection.Count; index++)
            {
                int tileIndex = selection[index];
                if (IsRealWildcard(hand[tileIndex], wildColor, wildNumber))
                    wildcards.Add(tileIndex);
                else
                {
                    naturals.Add(tileIndex);
                    occupiedColors[EffectiveColor(hand[tileIndex], wildColor)] = true;
                }
            }

            naturals.Sort(delegate(int left, int right)
            {
                return EffectiveColor(hand[left], wildColor).CompareTo(
                    EffectiveColor(hand[right], wildColor));
            });

            List<int> result = new List<int>(selection.Count);
            int naturalPosition = 0;
            int wildcardPosition = 0;
            for (int color = 0; color < DLWOkeyRules.NumberOfColors; color++)
            {
                if (occupiedColors[color])
                {
                    while (naturalPosition < naturals.Count &&
                           EffectiveColor(hand[naturals[naturalPosition]], wildColor) == color)
                        result.Add(naturals[naturalPosition++]);
                }
                else if (wildcardPosition < wildcards.Count)
                    result.Add(wildcards[wildcardPosition++]);
            }
            while (naturalPosition < naturals.Count)
                result.Add(naturals[naturalPosition++]);
            while (wildcardPosition < wildcards.Count)
                result.Add(wildcards[wildcardPosition++]);
            return result.ToArray();
        }

        private static int FindSetNumber(
            IReadOnlyList<DLWOkeyRules.Tile> hand,
            int[] indices,
            int wildColor,
            int wildNumber)
        {
            for (int index = 0; index < indices.Length; index++)
            {
                DLWOkeyRules.Tile tile = hand[indices[index]];
                if (!IsRealWildcard(tile, wildColor, wildNumber))
                    return EffectiveNumber(tile, wildNumber);
            }
            return wildNumber;
        }

        private static void AddValidatedMeldCandidate(
            IReadOnlyList<DLWOkeyRules.Tile> hand,
            int wildColor,
            int wildNumber,
            int[] orderedIndices,
            CandidateKind kind,
            int sortKey,
            Dictionary<int, Candidate> unique)
        {
            int mask = 0;
            int wildcardCount = 0;
            DLWOkeyRules.Tile[] normalized = new DLWOkeyRules.Tile[orderedIndices.Length];
            for (int position = 0; position < orderedIndices.Length; position++)
            {
                int index = orderedIndices[position];
                int bit = 1 << index;
                if ((mask & bit) != 0)
                    return;
                mask |= bit;
                if (IsRealWildcard(hand[index], wildColor, wildNumber))
                    wildcardCount++;
                normalized[position] = NormalizeFalseJoker(hand[index], wildColor, wildNumber);
            }

            if (!DLWOkeyRules.ValidateMeld(normalized, wildColor, wildNumber))
                return;

            Candidate candidate = new Candidate
            {
                Mask = mask,
                OrderedIndices = orderedIndices,
                Kind = kind,
                SortKey = sortKey,
                Preference = 100 - wildcardCount
            };

            Candidate previous;
            if (!unique.TryGetValue(mask, out previous) || CompareCandidates(candidate, previous) < 0)
                unique[mask] = candidate;
        }

        private static List<Candidate> EnumeratePairCandidates(
            IReadOnlyList<DLWOkeyRules.Tile> hand,
            int wildColor,
            int wildNumber)
        {
            List<Candidate> result = new List<Candidate>();
            for (int left = 0; left < hand.Count; left++)
            {
                for (int right = left + 1; right < hand.Count; right++)
                {
                    bool leftWild = IsRealWildcard(hand[left], wildColor, wildNumber);
                    bool rightWild = IsRealWildcard(hand[right], wildColor, wildNumber);
                    bool identical = EffectiveColor(hand[left], wildColor) ==
                                     EffectiveColor(hand[right], wildColor) &&
                                     EffectiveNumber(hand[left], wildNumber) ==
                                     EffectiveNumber(hand[right], wildNumber);
                    if (!leftWild && !rightWild && !identical)
                        continue;

                    int[] ordered;
                    int faceColor;
                    int faceNumber;
                    if (leftWild && !rightWild)
                    {
                        ordered = new[] { right, left };
                        faceColor = EffectiveColor(hand[right], wildColor);
                        faceNumber = EffectiveNumber(hand[right], wildNumber);
                    }
                    else
                    {
                        ordered = new[] { left, right };
                        faceColor = leftWild && rightWild
                            ? wildColor
                            : EffectiveColor(hand[left], wildColor);
                        faceNumber = leftWild && rightWild
                            ? wildNumber
                            : EffectiveNumber(hand[left], wildNumber);
                    }

                    int wildcardCount = (leftWild ? 1 : 0) + (rightWild ? 1 : 0);
                    result.Add(new Candidate
                    {
                        Mask = (1 << left) | (1 << right),
                        OrderedIndices = ordered,
                        Kind = CandidateKind.Pair,
                        SortKey = faceColor * 100 + faceNumber,
                        Preference = wildcardCount == 0 ? 30 : (wildcardCount == 1 ? 20 : 10)
                    });
                }
            }
            result.Sort(CompareCandidates);
            return result;
        }

        private static Plan FindBestPlan(int tileCount, List<Candidate> candidates)
        {
            List<int>[] byTile = new List<int>[tileCount];
            for (int index = 0; index < tileCount; index++)
                byTile[index] = new List<int>();
            for (int candidateIndex = 0; candidateIndex < candidates.Count; candidateIndex++)
            {
                int mask = candidates[candidateIndex].Mask;
                for (int index = 0; index < tileCount; index++)
                {
                    if ((mask & (1 << index)) != 0)
                        byTile[index].Add(candidateIndex);
                }
            }

            Dictionary<int, Plan> memo = new Dictionary<int, Plan>();
            return SolvePlan((1 << tileCount) - 1, candidates, byTile, memo);
        }

        private static Plan SolvePlan(
            int availableMask,
            List<Candidate> candidates,
            List<int>[] byTile,
            Dictionary<int, Plan> memo)
        {
            Plan cached;
            if (memo.TryGetValue(availableMask, out cached))
                return cached;
            if (availableMask == 0)
            {
                Plan empty = new Plan();
                memo[availableMask] = empty;
                return empty;
            }

            int pivot = FirstSetBit(availableMask);
            int withoutPivot = availableMask & ~(1 << pivot);
            Plan best = SolvePlan(withoutPivot, candidates, byTile, memo);

            List<int> options = byTile[pivot];
            for (int option = 0; option < options.Count; option++)
            {
                Candidate candidate = candidates[options[option]];
                if ((candidate.Mask & availableMask) != candidate.Mask)
                    continue;
                Plan tail = SolvePlan(
                    availableMask & ~candidate.Mask, candidates, byTile, memo);
                Plan proposal = tail.Add(candidate);
                if (IsBetterPlan(proposal, best))
                    best = proposal;
            }

            memo[availableMask] = best;
            return best;
        }

        private static bool IsBetterPlan(Plan proposal, Plan current)
        {
            if (proposal.CoveredCount != current.CoveredCount)
                return proposal.CoveredCount > current.CoveredCount;
            if (proposal.Groups.Count != current.Groups.Count)
                return proposal.Groups.Count < current.Groups.Count;
            if (proposal.Preference != current.Preference)
                return proposal.Preference > current.Preference;
            return proposal.CoveredMask < current.CoveredMask;
        }

        private static int CompareCandidates(Candidate left, Candidate right)
        {
            int comparison = left.Kind.CompareTo(right.Kind);
            if (comparison != 0)
                return comparison;
            comparison = left.SortKey.CompareTo(right.SortKey);
            if (comparison != 0)
                return comparison;
            comparison = right.OrderedIndices.Length.CompareTo(left.OrderedIndices.Length);
            if (comparison != 0)
                return comparison;
            return left.Mask.CompareTo(right.Mask);
        }

        private static int[] PlaceGroups(
            IReadOnlyList<DLWOkeyRules.Tile> hand,
            List<int[]> groups)
        {
            int[] slots = new int[DLWOkeyRack.SlotCount];
            for (int slot = 0; slot < slots.Length; slot++)
                slots[slot] = DLWOkeyRack.Empty;

            int row = 0;
            int column = 0;
            for (int groupIndex = 0; groupIndex < groups.Count; groupIndex++)
            {
                int[] group = groups[groupIndex];
                if (group.Length == 0)
                    continue;
                if (group.Length > DLWOkeyRack.Columns)
                    throw new InvalidOperationException("A rack group cannot exceed one row.");

                int gap = column == 0 ? 0 : 1;
                if (column + gap + group.Length > DLWOkeyRack.Columns)
                {
                    row++;
                    column = 0;
                    gap = 0;
                }
                if (row >= DLWOkeyRack.Rows)
                    throw new InvalidOperationException("Sorted Okey layout exceeded the rack.");

                column += gap;
                int rowStart = row * DLWOkeyRack.Columns;
                for (int index = 0; index < group.Length; index++)
                    slots[rowStart + column++] = hand[group[index]].Id;
            }
            return slots;
        }

        private static List<int> FindWildcards(
            IReadOnlyList<DLWOkeyRules.Tile> hand,
            int wildColor,
            int wildNumber)
        {
            List<int> result = new List<int>();
            for (int index = 0; index < hand.Count; index++)
            {
                if (IsRealWildcard(hand[index], wildColor, wildNumber))
                    result.Add(index);
            }
            return result;
        }

        private static bool IsRealWildcard(
            DLWOkeyRules.Tile tile,
            int wildColor,
            int wildNumber)
        {
            return !tile.IsFalseJoker &&
                   tile.Color == wildColor && tile.Number == wildNumber;
        }

        private static int EffectiveColor(DLWOkeyRules.Tile tile, int wildColor)
        {
            return tile.IsFalseJoker ? wildColor : tile.Color;
        }

        private static int EffectiveNumber(DLWOkeyRules.Tile tile, int wildNumber)
        {
            return tile.IsFalseJoker ? wildNumber : tile.Number;
        }

        private static DLWOkeyRules.Tile NormalizeFalseJoker(
            DLWOkeyRules.Tile tile,
            int wildColor,
            int wildNumber)
        {
            return tile.IsFalseJoker
                ? new DLWOkeyRules.Tile(tile.Id, wildColor, wildNumber, true)
                : tile;
        }

        private static int FirstSetBit(int mask)
        {
            int index = 0;
            while ((mask & 1) == 0)
            {
                mask >>= 1;
                index++;
            }
            return index;
        }
    }
}
