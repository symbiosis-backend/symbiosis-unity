using System;
using System.Collections.Generic;

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// Pure layout state for a two-row Okey rack. Tile IDs are references to the
    /// authoritative hand; moving them here never changes game ownership.
    /// </summary>
    public sealed class DLWOkeyRack
    {
        public const int Rows = 2;
        public const int Columns = 16;
        public const int SlotCount = Rows * Columns;
        public const int MaxOwnedTiles = 15;
        public const int Empty = -1;

        private readonly int[] slots = new int[SlotCount];
        private readonly IReadOnlyList<int> slotView;
        private readonly bool centerResetRows;

        public IReadOnlyList<int> Slots { get { return slotView; } }

        public DLWOkeyRack(bool centerResetRows = false)
        {
            this.centerResetRows = centerResetRows;
            FillEmpty(slots);
            slotView = Array.AsReadOnly(slots);
        }

        /// <summary>
        /// Replaces the layout with the supplied authoritative sequence. By default,
        /// the first row receives as many IDs as it can hold and the remainder uses
        /// row two. A classic Okey hand therefore fits as one continuous row with
        /// one spare slot; the second row remains
        /// available for the player's manual grouping.
        /// </summary>
        public bool Reset(IReadOnlyList<int> ids)
        {
            return Reset(ids, centerResetRows);
        }

        /// <summary>
        /// Replaces the layout atomically. Centering is applied independently to the
        /// populated part of each row and does not change the supplied ID order.
        /// </summary>
        public bool Reset(IReadOnlyList<int> ids, bool centerRows)
        {
            if (!IsValidOwnedList(ids))
                return false;

            int[] candidate = new int[SlotCount];
            FillEmpty(candidate);

            int firstCount = Math.Min(Columns, ids.Count);
            int secondCount = ids.Count - firstCount;
            int firstStart = centerRows ? (Columns - firstCount) / 2 : 0;
            int secondStart = centerRows ? Columns + (Columns - secondCount) / 2 : Columns;

            for (int index = 0; index < firstCount; index++)
                candidate[firstStart + index] = ids[index];
            for (int index = 0; index < secondCount; index++)
                candidate[secondStart + index] = ids[firstCount + index];

            Array.Copy(candidate, slots, SlotCount);
            return true;
        }

        /// <summary>
        /// Reconciles the layout with an authoritative hand. Missing IDs are removed;
        /// new IDs use the first free slots. Existing IDs never move.
        /// </summary>
        public bool Sync(IReadOnlyList<int> ownedIds)
        {
            if (!IsValidOwnedList(ownedIds))
                return false;

            HashSet<int> owned = new HashSet<int>();
            for (int index = 0; index < ownedIds.Count; index++)
                owned.Add(ownedIds[index]);

            int[] candidate = (int[])slots.Clone();
            for (int slot = 0; slot < SlotCount; slot++)
            {
                if (candidate[slot] != Empty && !owned.Contains(candidate[slot]))
                    candidate[slot] = Empty;
            }

            for (int index = 0; index < ownedIds.Count; index++)
            {
                int id = ownedIds[index];
                if (IndexOf(candidate, id) >= 0)
                    continue;

                int free = IndexOf(candidate, Empty);
                if (free < 0)
                    return false;
                candidate[free] = id;
            }

            Array.Copy(candidate, slots, SlotCount);
            return true;
        }

        /// <summary>
        /// Replaces the visual slot arrangement atomically without changing hand
        /// ownership. The supplied layout must contain every currently owned tile
        /// exactly once and may only use Empty for unoccupied slots.
        /// </summary>
        public bool ApplyLayout(IReadOnlyList<int> layout)
        {
            if (layout == null || layout.Count != SlotCount)
                return false;

            HashSet<int> owned = new HashSet<int>();
            for (int slot = 0; slot < SlotCount; slot++)
            {
                int id = slots[slot];
                if (id != Empty)
                    owned.Add(id);
            }

            HashSet<int> arranged = new HashSet<int>();
            for (int slot = 0; slot < SlotCount; slot++)
            {
                int id = layout[slot];
                if (id == Empty)
                    continue;
                if (id < 0 || !owned.Contains(id) || !arranged.Add(id))
                    return false;
            }

            if (!arranged.SetEquals(owned))
                return false;

            for (int slot = 0; slot < SlotCount; slot++)
                slots[slot] = layout[slot];
            return true;
        }

        public int SlotOf(int tileId)
        {
            return tileId == Empty ? -1 : IndexOf(slots, tileId);
        }

        /// <summary>
        /// Moves one tile or one contiguous same-row block. targetSlot is the final
        /// first slot of the block. With insertion enabled, obstructing tiles retain
        /// their order and shift by the shortest feasible route toward free space.
        /// </summary>
        public bool Move(IReadOnlyList<int> tileIds, int targetSlot, bool insert = true)
        {
            int[] candidate = BuildMoveCandidate(tileIds, targetSlot, insert);
            if (candidate == null)
                return false;

            Array.Copy(candidate, slots, SlotCount);
            return true;
        }

        /// <summary>
        /// Returns an immutable candidate layout without mutating this rack, or null
        /// when the drop cannot be applied atomically.
        /// </summary>
        public IReadOnlyList<int> PreviewMove(IReadOnlyList<int> tileIds, int targetSlot, bool insert = true)
        {
            int[] candidate = BuildMoveCandidate(tileIds, targetSlot, insert);
            return candidate == null ? null : Array.AsReadOnly(candidate);
        }

        /// <summary>
        /// Finds the longest validator-approved contiguous combination in the pressed
        /// tile's row. Empty slots are hard boundaries. A singleton is the fallback.
        /// </summary>
        public IReadOnlyList<int> FindGroup(
            int tileId,
            Func<IReadOnlyList<int>, bool> validator)
        {
            int pressed = SlotOf(tileId);
            if (pressed < 0)
                return Array.AsReadOnly(new int[0]);

            int rowStart = (pressed / Columns) * Columns;
            int segmentStart = pressed;
            int segmentEnd = pressed;
            while (segmentStart > rowStart && slots[segmentStart - 1] != Empty)
                segmentStart--;
            while (segmentEnd < rowStart + Columns - 1 && slots[segmentEnd + 1] != Empty)
                segmentEnd++;

            int bestStart = pressed;
            int bestLength = 1;
            if (validator != null)
            {
                int maximumLength = Math.Min(13, segmentEnd - segmentStart + 1);
                for (int length = maximumLength; length >= 2; length--)
                {
                    int latestStart = Math.Min(pressed, segmentEnd - length + 1);
                    int earliestStart = Math.Max(segmentStart, pressed - length + 1);
                    for (int start = earliestStart; start <= latestStart; start++)
                    {
                        int[] candidate = CopyRange(slots, start, length);
                        if (!validator(Array.AsReadOnly(candidate)))
                            continue;

                        bestStart = start;
                        bestLength = length;
                        return Array.AsReadOnly(CopyRange(slots, bestStart, bestLength));
                    }
                }
            }

            return Array.AsReadOnly(new[] { tileId });
        }

        private int[] BuildMoveCandidate(IReadOnlyList<int> tileIds, int targetSlot, bool insert)
        {
            if (tileIds == null || tileIds.Count == 0 || tileIds.Count > Columns ||
                targetSlot < 0 || targetSlot >= SlotCount)
                return null;

            int[] sourceSlots = new int[tileIds.Count];
            HashSet<int> unique = new HashSet<int>();
            for (int index = 0; index < tileIds.Count; index++)
            {
                int id = tileIds[index];
                if (id < 0 || !unique.Add(id))
                    return null;
                int sourceSlot = SlotOf(id);
                if (sourceSlot < 0)
                    return null;
                sourceSlots[index] = sourceSlot;
            }

            Array.Sort(sourceSlots);
            int sourceRow = sourceSlots[0] / Columns;
            for (int index = 0; index < sourceSlots.Length; index++)
            {
                if (sourceSlots[index] / Columns != sourceRow ||
                    (index > 0 && sourceSlots[index] != sourceSlots[index - 1] + 1))
                    return null;
            }

            int targetRow = targetSlot / Columns;
            int localTarget = targetSlot % Columns;
            if (localTarget + sourceSlots.Length > Columns)
                return null;

            int[] orderedIds = new int[sourceSlots.Length];
            for (int index = 0; index < sourceSlots.Length; index++)
                orderedIds[index] = slots[sourceSlots[index]];

            int[] candidateSlots = (int[])slots.Clone();
            for (int index = 0; index < sourceSlots.Length; index++)
                candidateSlots[sourceSlots[index]] = Empty;

            int rowStart = targetRow * Columns;
            int occupiedAfterRemoval = 0;
            for (int local = 0; local < Columns; local++)
            {
                if (candidateSlots[rowStart + local] != Empty)
                    occupiedAfterRemoval++;
            }
            if (occupiedAfterRemoval + orderedIds.Length > Columns)
                return null;

            bool targetClear = true;
            for (int offset = 0; offset < orderedIds.Length; offset++)
            {
                if (candidateSlots[targetSlot + offset] != Empty)
                {
                    targetClear = false;
                    break;
                }
            }

            if (!targetClear)
            {
                if (!insert || !ReflowRowAroundTarget(
                    candidateSlots, targetRow, localTarget, orderedIds.Length))
                    return null;
            }

            for (int offset = 0; offset < orderedIds.Length; offset++)
                candidateSlots[targetSlot + offset] = orderedIds[offset];

            return candidateSlots;
        }

        private static bool ReflowRowAroundTarget(
            int[] candidateSlots,
            int row,
            int targetStart,
            int blockLength)
        {
            int rowStart = row * Columns;
            List<int> ids = new List<int>(Columns - blockLength);
            List<int> oldPositions = new List<int>(Columns - blockLength);
            for (int local = 0; local < Columns; local++)
            {
                int id = candidateSlots[rowStart + local];
                if (id == Empty)
                    continue;
                ids.Add(id);
                oldPositions.Add(local);
            }

            List<int> available = new List<int>(Columns - blockLength);
            for (int local = 0; local < Columns; local++)
            {
                if (local < targetStart || local >= targetStart + blockLength)
                    available.Add(local);
            }
            if (ids.Count > available.Count)
                return false;

            int[] best = FindBestOrderedPlacement(oldPositions, available);
            if (best == null)
                return false;

            for (int local = 0; local < Columns; local++)
                candidateSlots[rowStart + local] = Empty;
            for (int index = 0; index < ids.Count; index++)
                candidateSlots[rowStart + best[index]] = ids[index];
            return true;
        }

        private static int[] FindBestOrderedPlacement(
            IReadOnlyList<int> oldPositions,
            IReadOnlyList<int> available)
        {
            const int Unreachable = int.MaxValue / 4;
            int itemCount = oldPositions.Count;
            int positionCount = available.Count;
            int[,] distance = new int[itemCount + 1, positionCount + 1];
            int[,] moved = new int[itemCount + 1, positionCount + 1];
            bool[,] take = new bool[itemCount, positionCount];

            for (int item = 0; item <= itemCount; item++)
            {
                for (int position = 0; position <= positionCount; position++)
                {
                    distance[item, position] = Unreachable;
                    moved[item, position] = Unreachable;
                }
            }
            for (int position = 0; position <= positionCount; position++)
            {
                distance[itemCount, position] = 0;
                moved[itemCount, position] = 0;
            }

            for (int item = itemCount - 1; item >= 0; item--)
            {
                for (int position = positionCount - 1; position >= 0; position--)
                {
                    int bestDistance = distance[item, position + 1];
                    int bestMoved = moved[item, position + 1];

                    if (distance[item + 1, position + 1] != Unreachable)
                    {
                        int delta = Math.Abs(oldPositions[item] - available[position]);
                        int takeDistance = delta + distance[item + 1, position + 1];
                        int takeMoved = (delta == 0 ? 0 : 1) + moved[item + 1, position + 1];
                        if (takeDistance < bestDistance ||
                            (takeDistance == bestDistance && takeMoved <= bestMoved))
                        {
                            bestDistance = takeDistance;
                            bestMoved = takeMoved;
                            take[item, position] = true;
                        }
                    }

                    distance[item, position] = bestDistance;
                    moved[item, position] = bestMoved;
                }
            }

            if (distance[0, 0] == Unreachable)
                return null;

            int[] result = new int[itemCount];
            int nextItem = 0;
            int nextPosition = 0;
            while (nextItem < itemCount)
            {
                if (take[nextItem, nextPosition])
                {
                    result[nextItem] = available[nextPosition];
                    nextItem++;
                }
                nextPosition++;
            }
            return result;
        }

        private static bool IsValidOwnedList(IReadOnlyList<int> ids)
        {
            if (ids == null || ids.Count > MaxOwnedTiles)
                return false;

            HashSet<int> unique = new HashSet<int>();
            for (int index = 0; index < ids.Count; index++)
            {
                if (ids[index] < 0 || !unique.Add(ids[index]))
                    return false;
            }
            return true;
        }

        private static int IndexOf(int[] values, int value)
        {
            for (int index = 0; index < values.Length; index++)
            {
                if (values[index] == value)
                    return index;
            }
            return -1;
        }

        private static int[] CopyRange(int[] source, int start, int length)
        {
            int[] result = new int[length];
            Array.Copy(source, start, result, 0, length);
            return result;
        }

        private static void FillEmpty(int[] values)
        {
            for (int index = 0; index < values.Length; index++)
                values[index] = Empty;
        }
    }
}
