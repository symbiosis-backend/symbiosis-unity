using System;
using System.Collections.Generic;

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// Pure, UI-independent rules for one four-player round of classic Turkish Okey.
    /// The caller owns presentation and bot timing; this class owns only deterministic state.
    /// </summary>
    public sealed class DLWOkeyRules
    {
        public const int PlayerCount = 4;
        public const int NumberOfColors = 4;
        public const int MinimumNumber = 1;
        public const int MaximumNumber = 13;

        public struct Tile : IEquatable<Tile>
        {
            public int Id { get; private set; }
            public int Color { get; private set; }
            public int Number { get; private set; }
            public bool IsFalseJoker { get; private set; }

            public Tile(int id, int color, int number, bool isFalseJoker)
            {
                if (color < 0 || color >= NumberOfColors)
                    throw new ArgumentOutOfRangeException("color");
                if (number < MinimumNumber || number > MaximumNumber)
                    throw new ArgumentOutOfRangeException("number");

                Id = id;
                Color = color;
                Number = number;
                IsFalseJoker = isFalseJoker;
            }

            public bool Equals(Tile other)
            {
                return Id == other.Id;
            }

            public override bool Equals(object obj)
            {
                return obj is Tile && Equals((Tile)obj);
            }

            public override int GetHashCode()
            {
                return Id;
            }

            public override string ToString()
            {
                return IsFalseJoker
                    ? "FalseJoker(" + Color + ":" + Number + ", #" + Id + ")"
                    : Color + ":" + Number + " (#" + Id + ")";
            }
        }

        private readonly List<Tile>[] hands;
        private readonly List<Tile>[] discards;
        private readonly IReadOnlyList<IReadOnlyList<Tile>> handViews;
        private readonly IReadOnlyList<IReadOnlyList<Tile>> discardViews;
        private readonly List<Tile> stock = new List<Tile>(48);
        private Tile? previousDiscard;
        private int previousDiscardPlayer = -1;
        private Random random;

        public IReadOnlyList<IReadOnlyList<Tile>> Hands { get { return handViews; } }
        public IReadOnlyList<IReadOnlyList<Tile>> Discards { get { return discardViews; } }
        public Tile Indicator { get; private set; }
        public int WildcardColor { get; private set; }
        public int WildcardNumber { get; private set; }
        public int CurrentPlayer { get; private set; }
        public bool NeedsDraw { get; private set; }
        public bool Finished { get; private set; }
        public int Winner { get; private set; }
        public int StockCount { get { return stock.Count; } }
        public Tile? PreviousDiscard { get { return previousDiscard; } }
        public int PreviousDiscardPlayer { get { return previousDiscardPlayer; } }

        public DLWOkeyRules()
        {
            hands = new List<Tile>[PlayerCount];
            discards = new List<Tile>[PlayerCount];
            List<IReadOnlyList<Tile>> newHandViews = new List<IReadOnlyList<Tile>>(PlayerCount);
            List<IReadOnlyList<Tile>> newDiscardViews = new List<IReadOnlyList<Tile>>(PlayerCount);
            for (int player = 0; player < PlayerCount; player++)
            {
                hands[player] = new List<Tile>(15);
                discards[player] = new List<Tile>();
                newHandViews.Add(hands[player].AsReadOnly());
                newDiscardViews.Add(discards[player].AsReadOnly());
            }
            handViews = newHandViews.AsReadOnly();
            discardViews = newDiscardViews.AsReadOnly();

            Winner = -1;
        }

        /// <summary>Builds, shuffles and deals a deterministic 106-tile round.</summary>
        public void NewRound(int seed)
        {
            random = new Random(seed);
            stock.Clear();
            previousDiscard = null;
            previousDiscardPlayer = -1;
            CurrentPlayer = 0;
            NeedsDraw = false;
            Finished = false;
            Winner = -1;

            for (int player = 0; player < PlayerCount; player++)
            {
                hands[player].Clear();
                discards[player].Clear();
            }

            List<Tile> deck = BuildNumberedDeck();

            // IDs 0..103 are numbered stones. Choosing from that range guarantees a
            // numbered indicator without bias from the two false jokers.
            int indicatorIndex = random.Next(104);
            Indicator = deck[indicatorIndex];
            deck.RemoveAt(indicatorIndex);

            WildcardColor = Indicator.Color;
            WildcardNumber = Indicator.Number == MaximumNumber
                ? MinimumNumber
                : Indicator.Number + 1;

            // False jokers show the wildcard face, but IsWildcard deliberately excludes them.
            deck.Add(new Tile(104, WildcardColor, WildcardNumber, true));
            deck.Add(new Tile(105, WildcardColor, WildcardNumber, true));
            Shuffle(deck);

            // Round-robin dealing leaves player zero with the opening fifteenth tile.
            for (int pass = 0; pass < 14; pass++)
            {
                for (int player = 0; player < PlayerCount; player++)
                    hands[player].Add(TakeLast(deck));
            }
            hands[0].Add(TakeLast(deck));
            stock.AddRange(deck);
        }

        /// <summary>
        /// Draws for the current player. Pass true to take the immediately preceding
        /// discard, or false to draw blindly from stock.
        /// </summary>
        public bool Draw(bool discard)
        {
            if (Finished || !NeedsDraw || hands[CurrentPlayer].Count != 14)
                return false;

            Tile tile;
            if (discard)
            {
                if (!previousDiscard.HasValue)
                    return false;
                tile = previousDiscard.Value;
                if (previousDiscardPlayer >= 0 && discards[previousDiscardPlayer].Count > 0)
                    discards[previousDiscardPlayer].RemoveAt(discards[previousDiscardPlayer].Count - 1);
                previousDiscard = null;
                previousDiscardPlayer = -1;
            }
            else
            {
                if (stock.Count == 0)
                {
                    Finished = true;
                    Winner = -1;
                    NeedsDraw = false;
                    return true;
                }
                tile = TakeLast(stock);
            }

            hands[CurrentPlayer].Add(tile);
            NeedsDraw = false;
            return true;
        }

        /// <summary>
        /// Discards one of the current player's 15 tiles. A valid 14-tile remainder
        /// wins immediately; otherwise play advances clockwise to the next player.
        /// </summary>
        public bool Discard(int index)
        {
            if (Finished || NeedsDraw || index < 0 ||
                index >= hands[CurrentPlayer].Count || hands[CurrentPlayer].Count != 15)
                return false;

            List<Tile> hand = hands[CurrentPlayer];
            Tile tile = hand[index];
            hand.RemoveAt(index);
            previousDiscard = tile;
            previousDiscardPlayer = CurrentPlayer;
            discards[CurrentPlayer].Add(tile);

            if (IsWinningHand(hand))
            {
                Finished = true;
                Winner = CurrentPlayer;
                return true;
            }

            CurrentPlayer = (CurrentPlayer + 1) % PlayerCount;
            NeedsDraw = true;
            return true;
        }

        /// <summary>Reorders player zero's rack without changing game state.</summary>
        public bool MoveTile(int fromIndex, int toIndex)
        {
            List<Tile> hand = hands[0];
            if (fromIndex < 0 || fromIndex >= hand.Count ||
                toIndex < 0 || toIndex >= hand.Count || fromIndex == toIndex)
                return false;

            Tile tile = hand[fromIndex];
            hand.RemoveAt(fromIndex);
            hand.Insert(toIndex, tile);
            return true;
        }

        /// <summary>Sorts player zero's rack by face; real wildcards are placed last.</summary>
        public void SortHand()
        {
            hands[0].Sort(CompareTilesForRack);
        }

        public bool IsWildcard(Tile tile)
        {
            return !tile.IsFalseJoker &&
                   tile.Color == WildcardColor && tile.Number == WildcardNumber;
        }

        public bool IsWinningHand(IReadOnlyList<Tile> hand)
        {
            if (hand == null || hand.Count != 14)
                return false;
            if (IsSevenPairs(hand))
                return true;

            List<Tile> tiles = new List<Tile>(hand.Count);
            for (int i = 0; i < hand.Count; i++)
                tiles.Add(hand[i]);

            Dictionary<int, bool> memo = new Dictionary<int, bool>();
            return CanPartition(tiles, (1 << tiles.Count) - 1, memo);
        }

        /// <summary>Seven identical pairs; real wildcards may replace missing partners.</summary>
        public bool IsSevenPairs(IReadOnlyList<Tile> hand)
        {
            if (hand == null || hand.Count != 14)
                return false;

            int[,] counts = new int[NumberOfColors, MaximumNumber + 1];
            int wildcards = 0;
            for (int i = 0; i < hand.Count; i++)
            {
                Tile tile = hand[i];
                if (IsWildcard(tile))
                    wildcards++;
                else
                    counts[tile.Color, tile.Number]++;
            }

            int requiredWildcards = 0;
            for (int color = 0; color < NumberOfColors; color++)
            {
                for (int number = MinimumNumber; number <= MaximumNumber; number++)
                    requiredWildcards += counts[color, number] % 2;
            }

            return requiredWildcards <= wildcards &&
                   (wildcards - requiredWildcards) % 2 == 0;
        }

        /// <summary>Checks one group (3/4 colors) or one same-color run (3..13).</summary>
        public bool IsValidMeld(IReadOnlyList<Tile> meld)
        {
            if (meld == null || meld.Count < 3 || meld.Count > 13)
                return false;
            return IsGroup(meld) || IsRun(meld);
        }

        /// <summary>
        /// Validates a visible meld against an externally authoritative wildcard face
        /// without creating, shuffling or dealing a local round.
        /// </summary>
        public static bool ValidateMeld(
            IReadOnlyList<Tile> meld,
            int wildcardColor,
            int wildcardNumber)
        {
            if (wildcardColor < 0 || wildcardColor >= NumberOfColors ||
                wildcardNumber < MinimumNumber || wildcardNumber > MaximumNumber)
                return false;

            DLWOkeyRules rules = new DLWOkeyRules
            {
                WildcardColor = wildcardColor,
                WildcardNumber = wildcardNumber
            };
            return rules.IsValidMeld(meld);
        }

        /// <summary>
        /// Bot decision using only its own hand, the indicator and the visible previous
        /// discard. Stock contents and opponents' hands are never inspected.
        /// </summary>
        public bool BotShouldDrawDiscard()
        {
            if (Finished || !NeedsDraw || !previousDiscard.HasValue)
                return false;

            List<Tile> current = hands[CurrentPlayer];
            List<Tile> withDiscard = new List<Tile>(current);
            withDiscard.Add(previousDiscard.Value);

            // With no stock, take the visible tile only for an immediate win. Otherwise
            // choosing stock cleanly declines the discard and ends the exhausted round.
            if (stock.Count == 0)
            {
                for (int index = 0; index < current.Count; index++)
                {
                    if (IsWinningHand(CopyWithout(withDiscard, index)))
                        return true;
                }
                return false;
            }

            int before = EvaluateHand(current);
            return BestFourteenScore(withDiscard) > before;
        }

        /// <summary>Returns the best discard index for the current 15-tile hand.</summary>
        public int BotChooseDiscard()
        {
            if (Finished || NeedsDraw || hands[CurrentPlayer].Count != 15)
                return -1;

            List<Tile> hand = hands[CurrentPlayer];
            int bestIndex = -1;
            int bestScore = int.MinValue;
            for (int index = 0; index < hand.Count; index++)
            {
                List<Tile> remainder = CopyWithout(hand, index);
                int score = EvaluateHand(remainder);

                // Stable tie-break: shed the less flexible tile, then the larger ID.
                score -= TilePotential(hand[index], hand);
                if (score > bestScore || (score == bestScore &&
                    (bestIndex < 0 || hand[index].Id > hand[bestIndex].Id)))
                {
                    bestScore = score;
                    bestIndex = index;
                }
            }
            return bestIndex;
        }

        private static List<Tile> BuildNumberedDeck()
        {
            List<Tile> deck = new List<Tile>(104);
            int id = 0;
            for (int color = 0; color < NumberOfColors; color++)
            {
                for (int number = MinimumNumber; number <= MaximumNumber; number++)
                {
                    deck.Add(new Tile(id++, color, number, false));
                    deck.Add(new Tile(id++, color, number, false));
                }
            }
            return deck;
        }

        private void Shuffle(List<Tile> deck)
        {
            for (int i = deck.Count - 1; i > 0; i--)
            {
                int other = random.Next(i + 1);
                Tile swap = deck[i];
                deck[i] = deck[other];
                deck[other] = swap;
            }
        }

        private static Tile TakeLast(List<Tile> tiles)
        {
            int index = tiles.Count - 1;
            Tile tile = tiles[index];
            tiles.RemoveAt(index);
            return tile;
        }

        private int CompareTilesForRack(Tile left, Tile right)
        {
            bool leftWild = IsWildcard(left);
            bool rightWild = IsWildcard(right);
            if (leftWild != rightWild)
                return leftWild ? 1 : -1;
            int color = left.Color.CompareTo(right.Color);
            if (color != 0)
                return color;
            int number = left.Number.CompareTo(right.Number);
            if (number != 0)
                return number;
            if (left.IsFalseJoker != right.IsFalseJoker)
                return left.IsFalseJoker ? 1 : -1;
            return left.Id.CompareTo(right.Id);
        }

        private bool CanPartition(List<Tile> tiles, int mask, Dictionary<int, bool> memo)
        {
            if (mask == 0)
                return true;

            bool known;
            if (memo.TryGetValue(mask, out known))
                return known;

            int anchor = FirstNaturalBit(tiles, mask);
            if (anchor < 0)
                anchor = FirstSetBit(mask);
            int anchorMask = 1 << anchor;
            int tileCount = CountBits(mask);

            for (int subset = mask; subset > 0; subset = (subset - 1) & mask)
            {
                if ((subset & anchorMask) == 0)
                    continue;
                int size = CountBits(subset);
                int remaining = tileCount - size;
                if (size < 3 || size > 13 || remaining == 1 || remaining == 2)
                    continue;

                if (!IsValidMeldMask(tiles, subset, size))
                    continue;
                if (CanPartition(tiles, mask ^ subset, memo))
                {
                    memo[mask] = true;
                    return true;
                }
            }

            memo[mask] = false;
            return false;
        }

        private bool IsValidMeldMask(List<Tile> tiles, int subset, int size)
        {
            if (size >= 3 && size <= 4 && IsGroupMask(tiles, subset))
                return true;
            return size >= 3 && size <= 13 && IsRunMask(tiles, subset, size);
        }

        private bool IsGroupMask(List<Tile> tiles, int subset)
        {
            int number = -1;
            int colors = 0;
            for (int i = 0; i < tiles.Count; i++)
            {
                if ((subset & (1 << i)) == 0 || IsWildcard(tiles[i]))
                    continue;

                Tile tile = tiles[i];
                int colorBit = 1 << tile.Color;
                if ((number >= 0 && tile.Number != number) || (colors & colorBit) != 0)
                    return false;
                number = tile.Number;
                colors |= colorBit;
            }
            return true;
        }

        private bool IsRunMask(List<Tile> tiles, int subset, int size)
        {
            int color = -1;
            int present = 0;
            int wildcards = 0;
            for (int i = 0; i < tiles.Count; i++)
            {
                if ((subset & (1 << i)) == 0)
                    continue;

                Tile tile = tiles[i];
                if (IsWildcard(tile))
                {
                    wildcards++;
                    continue;
                }

                int numberBit = 1 << tile.Number;
                if ((color >= 0 && tile.Color != color) || (present & numberBit) != 0)
                    return false;
                color = tile.Color;
                present |= numberBit;
            }

            if (color < 0)
                return true;

            for (int start = MinimumNumber; start + size - 1 <= MaximumNumber; start++)
            {
                int required = ((1 << size) - 1) << start;
                if (MaskMatchesRun(present, wildcards, required))
                    return true;
            }

            int wrappedStart = MaximumNumber + 2 - size;
            if (wrappedStart < 2)
                return false;
            int wrappedRequired = ((1 << (size - 1)) - 1) << wrappedStart;
            wrappedRequired |= 1 << MinimumNumber;
            return MaskMatchesRun(present, wildcards, wrappedRequired);
        }

        private static bool MaskMatchesRun(int present, int wildcards, int required)
        {
            return (present & ~required) == 0 &&
                   CountBits(required & ~present) == wildcards;
        }

        private int FirstNaturalBit(List<Tile> tiles, int mask)
        {
            for (int i = 0; i < tiles.Count; i++)
            {
                if ((mask & (1 << i)) != 0 && !IsWildcard(tiles[i]))
                    return i;
            }
            return -1;
        }

        private bool IsGroup(IReadOnlyList<Tile> meld)
        {
            if (meld.Count < 3 || meld.Count > 4)
                return false;

            int number = -1;
            bool[] colors = new bool[NumberOfColors];
            for (int i = 0; i < meld.Count; i++)
            {
                Tile tile = meld[i];
                if (IsWildcard(tile))
                    continue;
                if (number < 0)
                    number = tile.Number;
                if (tile.Number != number || colors[tile.Color])
                    return false;
                colors[tile.Color] = true;
            }
            return true;
        }

        private bool IsRun(IReadOnlyList<Tile> meld)
        {
            int color = -1;
            bool[] present = new bool[MaximumNumber + 1];
            int wildcards = 0;
            for (int i = 0; i < meld.Count; i++)
            {
                Tile tile = meld[i];
                if (IsWildcard(tile))
                {
                    wildcards++;
                    continue;
                }
                if (color < 0)
                    color = tile.Color;
                if (tile.Color != color || present[tile.Number])
                    return false;
                present[tile.Number] = true;
            }

            if (color < 0)
                return true;

            int length = meld.Count;
            for (int start = MinimumNumber; start + length - 1 <= MaximumNumber; start++)
            {
                if (MatchesRun(present, wildcards, start, length, false))
                    return true;
            }

            // A wrap is legal only when 1 is the terminal tile after 13. This admits
            // 12-13-1 (and longer prefixes such as 11-12-13-1), never 13-1-2.
            int wrappedStart = MaximumNumber + 2 - length;
            return wrappedStart >= 2 &&
                   MatchesRun(present, wildcards, wrappedStart, length, true);
        }

        private static bool MatchesRun(bool[] present, int wildcards, int start, int length, bool terminalOne)
        {
            bool[] required = new bool[MaximumNumber + 1];
            for (int offset = 0; offset < length; offset++)
            {
                int number = start + offset;
                if (number == MaximumNumber + 1 && terminalOne && offset == length - 1)
                    number = MinimumNumber;
                if (number < MinimumNumber || number > MaximumNumber)
                    return false;
                required[number] = true;
            }

            int missing = 0;
            for (int number = MinimumNumber; number <= MaximumNumber; number++)
            {
                if (present[number] && !required[number])
                    return false;
                if (required[number] && !present[number])
                    missing++;
            }
            return missing == wildcards;
        }

        private int BestFourteenScore(List<Tile> fifteenTiles)
        {
            int best = int.MinValue;
            for (int i = 0; i < fifteenTiles.Count; i++)
            {
                List<Tile> remainder = CopyWithout(fifteenTiles, i);
                int score = EvaluateHand(remainder);
                if (score > best)
                    best = score;
            }
            return best;
        }

        private int EvaluateHand(IReadOnlyList<Tile> hand)
        {
            if (IsWinningHand(hand))
                return 1000000;

            int score = 0;
            for (int i = 0; i < hand.Count; i++)
                score += TilePotential(hand[i], hand);
            return score;
        }

        private int TilePotential(Tile tile, IReadOnlyList<Tile> hand)
        {
            if (IsWildcard(tile))
                return 100;

            int score = tile.IsFalseJoker ? 3 : 0;
            for (int i = 0; i < hand.Count; i++)
            {
                Tile other = hand[i];
                if (other.Id == tile.Id || IsWildcard(other))
                    continue;
                if (other.Color == tile.Color && other.Number == tile.Number)
                    score += 8;
                else if (other.Number == tile.Number && other.Color != tile.Color)
                    score += 5;

                if (other.Color != tile.Color)
                    continue;
                int distance = Math.Abs(other.Number - tile.Number);
                if (distance == 1)
                    score += 6;
                else if (distance == 2)
                    score += 2;
                else if ((tile.Number == 1 && (other.Number == 12 || other.Number == 13)) ||
                         (other.Number == 1 && (tile.Number == 12 || tile.Number == 13)))
                    score += other.Number == 13 || tile.Number == 13 ? 6 : 2;
            }
            return score;
        }

        private static List<Tile> CopyWithout(IReadOnlyList<Tile> source, int removedIndex)
        {
            List<Tile> result = new List<Tile>(source.Count - 1);
            for (int i = 0; i < source.Count; i++)
            {
                if (i != removedIndex)
                    result.Add(source[i]);
            }
            return result;
        }

        private static int FirstSetBit(int mask)
        {
            for (int i = 0; i < 31; i++)
            {
                if ((mask & (1 << i)) != 0)
                    return i;
            }
            return -1;
        }

        private static int CountBits(int value)
        {
            int count = 0;
            while (value != 0)
            {
                value &= value - 1;
                count++;
            }
            return count;
        }
    }
}
