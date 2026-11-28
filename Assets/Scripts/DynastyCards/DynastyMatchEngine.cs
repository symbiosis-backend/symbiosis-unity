using System;
using System.Collections.Generic;

namespace MahjongGame.DynastyCards
{
    public sealed class DynastyMatchEngine
    {
        private readonly Random random;
        private readonly List<DynastyCard> drawPile;
        private readonly List<DynastyCard> discardPile = new List<DynastyCard>();
        private readonly List<DynastyPlayer> players = new List<DynastyPlayer>();
        private int accusationCount;

        public event Action Changed;
        public event Action<string> EventLogged;
        public event Action<int, DynastyCard, int> CardPlayed;

        public IReadOnlyList<DynastyPlayer> Players => players;
        public IReadOnlyList<DynastyCard> DrawPile => drawPile;
        public IReadOnlyList<DynastyCard> DiscardPile => discardPile;
        public int ActiveSeat { get; private set; }
        public int TurnNumber { get; private set; }
        public bool IsGameOver { get; private set; }
        public string ResultText { get; private set; }

        public DynastyPlayer ActivePlayer => players.Count == 0 ? null : players[ActiveSeat];

        public DynastyMatchEngine(int playerCount, int seed, string humanName)
        {
            random = new Random(seed);
            drawPile = DynastyCardsCatalog.CreateDeck();
            Shuffle(drawPile);
            CreatePlayers(Math.Max(4, Math.Min(7, playerCount)), humanName);
            DealOpeningHands();
            ActiveSeat = FindKeeperSeat();
            TurnNumber = 1;
        }

        public void BeginTurn()
        {
            if (IsGameOver || ActivePlayer == null || !ActivePlayer.IsAlive)
                return;

            accusationCount = 0;
            Log("Ход " + TurnNumber + ": " + ActivePlayer.Name + ".");

            if (ResolveCountdown(ActivePlayer))
            {
                if (IsGameOver)
                    return;
                if (!ActivePlayer.IsAlive)
                {
                    AdvanceTurn();
                    return;
                }
            }

            if (ResolveWarrant(ActivePlayer))
            {
                Log(ActivePlayer.Name + " скован Ледяным ордером и пропускает ход.");
                AdvanceTurn();
                return;
            }

            Draw(ActivePlayer, 2);
            if (ActivePlayer.Character.AbilityKey == "lucky_draw" && random.NextDouble() < 0.35)
            {
                Draw(ActivePlayer, 1);
                Log("Удача открывает " + ActivePlayer.Name + " дополнительную карту.");
            }

            NotifyChanged();
        }

        public bool CanTarget(int sourceSeat, int targetSeat, DynastyCardKind kind)
        {
            if (sourceSeat < 0 || sourceSeat >= players.Count || targetSeat < 0 || targetSeat >= players.Count)
                return false;
            if (sourceSeat == targetSeat || !players[targetSeat].IsAlive)
                return false;

            if (kind == DynastyCardKind.Accusation)
                return Distance(sourceSeat, targetSeat) <= AttackRange(players[sourceSeat]);
            if (kind == DynastyCardKind.Blackmail)
                return Distance(sourceSeat, targetSeat) <= 1 && TotalCards(players[targetSeat]) > 0;
            if (kind == DynastyCardKind.FrozenWarrant)
                return players[targetSeat].Role != DynastyRole.Keeper && !HasBoardCard(players[targetSeat], kind);
            if (kind == DynastyCardKind.LastCountdown)
                return !HasCountdownInPlay();
            return TotalCards(players[targetSeat]) > 0 || kind == DynastyCardKind.Interrogation;
        }

        public bool RequiresTarget(DynastyCardKind kind)
        {
            return kind == DynastyCardKind.Accusation || kind == DynastyCardKind.Blackmail ||
                   kind == DynastyCardKind.Confiscation || kind == DynastyCardKind.Interrogation ||
                   kind == DynastyCardKind.FrozenWarrant;
        }

        public bool PlayCard(int seat, int handIndex, int targetSeat, out string error)
        {
            error = string.Empty;
            if (IsGameOver || seat != ActiveSeat || !players[seat].IsAlive)
            {
                error = "Сейчас не ваш ход.";
                return false;
            }

            DynastyPlayer source = players[seat];
            if (handIndex < 0 || handIndex >= source.Hand.Count)
            {
                error = "Карта уже недоступна.";
                return false;
            }

            DynastyCard card = source.Hand[handIndex];
            if (card.Kind == DynastyCardKind.Alibi)
            {
                error = "«Алиби!» разыгрывается автоматически в ответ на атаку.";
                return false;
            }
            if (RequiresTarget(card.Kind) && !CanTarget(seat, targetSeat, card.Kind))
            {
                error = "Эта цель недоступна для карты.";
                return false;
            }
            if (card.Kind == DynastyCardKind.Accusation && accusationCount > 0 && !HasUnlimitedAccusations(source))
            {
                error = "Обычно за ход можно предъявить только одно обвинение.";
                return false;
            }
            if (card.Kind == DynastyCardKind.Reconciliation && source.Influence >= source.MaxInfluence)
            {
                error = "Влияние уже максимально.";
                return false;
            }

            source.Hand.RemoveAt(handIndex);
            Log(source.Name + " разыгрывает «" + card.Name + "». ");
            CardPlayed?.Invoke(seat, card, targetSeat);

            if (card.Family == DynastyCardFamily.Weapon)
            {
                ReplaceWeapon(source, card);
                NotifyChanged();
                return true;
            }

            if (card.Family == DynastyCardFamily.Permanent)
            {
                DynastyPlayer owner = card.Kind == DynastyCardKind.FrozenWarrant ? players[targetSeat] : source;
                if (card.Kind == DynastyCardKind.Witness || card.Kind == DynastyCardKind.Veil || card.Kind == DynastyCardKind.FarSight)
                    ReplaceSameBoardCard(owner, card);
                else
                    owner.Board.Add(card);
                NotifyChanged();
                return true;
            }

            discardPile.Add(card);
            ResolveAction(source, card, targetSeat);
            CheckWinConditions();
            NotifyChanged();
            return true;
        }

        public void EndTurn(int seat)
        {
            if (IsGameOver || seat != ActiveSeat)
                return;

            DynastyPlayer player = players[seat];
            while (player.Hand.Count > player.Influence)
            {
                int index = random.Next(player.Hand.Count);
                DynastyCard discarded = player.Hand[index];
                player.Hand.RemoveAt(index);
                discardPile.Add(discarded);
                Log(player.Name + " сбрасывает лишнюю карту.");
            }
            AdvanceTurn();
        }

        public int ChooseBotCard(int seat, out int targetSeat)
        {
            targetSeat = -1;
            DynastyPlayer bot = players[seat];
            for (int i = 0; i < bot.Hand.Count; i++)
            {
                DynastyCard card = bot.Hand[i];
                if (card.Kind == DynastyCardKind.Alibi)
                    continue;
                if (card.Kind == DynastyCardKind.Reconciliation && bot.Influence >= bot.MaxInfluence)
                    continue;
                if (card.Kind == DynastyCardKind.Accusation && accusationCount > 0 && !HasUnlimitedAccusations(bot))
                    continue;

                if (RequiresTarget(card.Kind))
                {
                    targetSeat = ChooseBotTarget(seat, card.Kind);
                    if (targetSeat < 0)
                        continue;
                }
                return i;
            }
            return -1;
        }

        public bool IsRoleVisibleTo(int viewerSeat, int targetSeat)
        {
            return targetSeat == viewerSeat || players[targetSeat].Role == DynastyRole.Keeper || !players[targetSeat].IsAlive || IsGameOver;
        }

        public static string RoleName(DynastyRole role)
        {
            switch (role)
            {
                case DynastyRole.Keeper: return "Хранитель Печати";
                case DynastyRole.Loyalist: return "Верный Престолу";
                case DynastyRole.Cultist: return "Адепт Отсчёта";
                default: return "Сын Зеркала";
            }
        }

        private void CreatePlayers(int count, string humanName)
        {
            List<DynastyRole> roles = BuildRoles(count);
            List<DynastyCharacter> characters = DynastyCardsCatalog.CreateCharacters();
            Shuffle(roles);
            Shuffle(characters);

            string[] botNames = { "Аш-7", "Смотритель Ив", "Киноварь", "Номад Ро", "Тень Лян", "Мнема" };
            for (int i = 0; i < count; i++)
            {
                DynastyCharacter character = characters[i];
                int max = character.MaxInfluence + (roles[i] == DynastyRole.Keeper ? 1 : 0);
                DynastyCharacter runtimeCharacter = new DynastyCharacter
                {
                    Name = character.Name,
                    Epithet = character.Epithet,
                    Ability = character.Ability,
                    AbilityKey = character.AbilityKey,
                    MaxInfluence = max
                };
                players.Add(new DynastyPlayer
                {
                    Seat = i,
                    Name = i == 0 ? (string.IsNullOrWhiteSpace(humanName) ? "Ozkullar" : humanName) : botNames[i - 1],
                    IsHuman = i == 0,
                    Role = roles[i],
                    Character = runtimeCharacter,
                    Influence = max
                });
            }
        }

        private void DealOpeningHands()
        {
            foreach (DynastyPlayer player in players)
                Draw(player, player.Influence);
        }

        private void ResolveAction(DynastyPlayer source, DynastyCard card, int targetSeat)
        {
            switch (card.Kind)
            {
                case DynastyCardKind.Accusation:
                    accusationCount++;
                    ResolveAccusation(source, players[targetSeat]);
                    break;
                case DynastyCardKind.Reconciliation:
                    Heal(source, 1);
                    break;
                case DynastyCardKind.Blackmail:
                    TransferRandomCard(players[targetSeat], source);
                    break;
                case DynastyCardKind.Confiscation:
                    DiscardRandomCard(players[targetSeat]);
                    break;
                case DynastyCardKind.Courier:
                    Draw(source, 2);
                    break;
                case DynastyCardKind.Archive:
                    Draw(source, 3);
                    break;
                case DynastyCardKind.Dossiers:
                    foreach (DynastyPlayer player in players)
                        if (player.IsAlive) Draw(player, 1);
                    break;
                case DynastyCardKind.Interrogation:
                    ResolveInterrogation(source, players[targetSeat]);
                    break;
                case DynastyCardKind.AntNestRiot:
                    foreach (DynastyPlayer player in players)
                        if (player.IsAlive && player != source && !ConsumeDefense(player, DynastyCardKind.Accusation, 1, source.Seat)) Damage(player, source, 1);
                    break;
                case DynastyCardKind.PublicDenunciation:
                    foreach (DynastyPlayer player in players)
                        if (player.IsAlive && player != source && !ConsumeDefense(player, DynastyCardKind.Alibi, 1, source.Seat)) Damage(player, source, 1);
                    break;
                case DynastyCardKind.CommonTable:
                    foreach (DynastyPlayer player in players)
                        if (player.IsAlive) Heal(player, 1);
                    break;
            }
        }

        private void ResolveAccusation(DynastyPlayer source, DynastyPlayer target)
        {
            if (HasBoardCard(target, DynastyCardKind.Witness) || target.Character.AbilityKey == "natural_witness")
            {
                if (random.NextDouble() < 0.5)
                {
                    Log("Свидетель защищает " + target.Name + ".");
                    return;
                }
            }

            int required = source.Character.AbilityKey == "double_defense" ? 2 : 1;
            if (ConsumeDefense(target, DynastyCardKind.Alibi, required, source.Seat))
            {
                Log(target.Name + " предъявляет " + (required > 1 ? "два Алиби" : "Алиби") + ".");
                return;
            }
            Damage(target, source, 1);
        }

        private void ResolveInterrogation(DynastyPlayer source, DynastyPlayer target)
        {
            DynastyPlayer current = target;
            DynastyPlayer other = source;
            while (ConsumeDefense(current, DynastyCardKind.Accusation, 1, other.Seat))
            {
                DynastyPlayer swap = current;
                current = other;
                other = swap;
            }
            Log(current.Name + " не выдерживает допрос.");
            Damage(current, other, 1);
        }

        private bool ConsumeDefense(DynastyPlayer player, DynastyCardKind requested, int amount, int responseTargetSeat = -1)
        {
            int available = 0;
            for (int i = 0; i < player.Hand.Count; i++)
            {
                if (player.Hand[i].Kind == requested ||
                    (player.Character.AbilityKey == "swap_attack_defense" &&
                     (player.Hand[i].Kind == DynastyCardKind.Accusation || player.Hand[i].Kind == DynastyCardKind.Alibi)))
                    available++;
            }
            if (available < amount)
                return false;

            for (int taken = 0; taken < amount; taken++)
            {
                for (int i = 0; i < player.Hand.Count; i++)
                {
                    DynastyCardKind kind = player.Hand[i].Kind;
                    if (kind == requested || (player.Character.AbilityKey == "swap_attack_defense" &&
                                              (kind == DynastyCardKind.Accusation || kind == DynastyCardKind.Alibi)))
                    {
                        DynastyCard response = player.Hand[i];
                        discardPile.Add(response);
                        player.Hand.RemoveAt(i);
                        CardPlayed?.Invoke(player.Seat, response, responseTargetSeat);
                        break;
                    }
                }
            }
            TriggerEmptyHand(player);
            return true;
        }

        private void Damage(DynastyPlayer target, DynastyPlayer attacker, int amount)
        {
            target.Influence -= amount;
            Log(target.Name + " теряет " + amount + " влияние.");
            if (target.Character.AbilityKey == "draw_on_hit" && target.IsAlive)
                Draw(target, amount);
            if (target.Character.AbilityKey == "steal_on_hit" && attacker != null && attacker.IsAlive)
                TransferRandomCard(attacker, target);
            if (target.Influence > 0)
                return;

            while (target.Influence <= 0 && ConsumeHealing(target))
                target.Influence++;
            if (target.Influence > 0)
                return;

            Eliminate(target, attacker);
        }

        private bool ConsumeHealing(DynastyPlayer player)
        {
            for (int i = 0; i < player.Hand.Count; i++)
            {
                if (player.Hand[i].Kind != DynastyCardKind.Reconciliation)
                    continue;
                DynastyCard response = player.Hand[i];
                discardPile.Add(response);
                player.Hand.RemoveAt(i);
                CardPlayed?.Invoke(player.Seat, response, player.Seat);
                Log(player.Name + " удерживается в Совете через Примирение.");
                return true;
            }
            return false;
        }

        private void Eliminate(DynastyPlayer target, DynastyPlayer attacker)
        {
            target.IsAlive = false;
            target.Influence = 0;
            Log(target.Name + " изгнан. Роль раскрыта: " + RoleName(target.Role) + ".");

            DynastyPlayer vulture = players.Find(p => p.IsAlive && p.Character.AbilityKey == "loot_exile");
            if (vulture != null)
            {
                vulture.Hand.AddRange(target.Hand);
                vulture.Hand.AddRange(target.Board);
                Log(vulture.Name + " наследует карты изгнанного.");
            }
            else
            {
                discardPile.AddRange(target.Hand);
                discardPile.AddRange(target.Board);
            }
            target.Hand.Clear();
            target.Board.Clear();

            if (attacker != null && attacker.IsAlive && target.Role == DynastyRole.Cultist)
            {
                Draw(attacker, 3);
                Log(attacker.Name + " получает награду за Адепта.");
            }
            if (attacker != null && attacker.Role == DynastyRole.Keeper && target.Role == DynastyRole.Loyalist)
            {
                discardPile.AddRange(attacker.Hand);
                discardPile.AddRange(attacker.Board);
                attacker.Hand.Clear();
                attacker.Board.Clear();
                Log("Хранитель наказан за изгнание верного.");
            }
            CheckWinConditions();
        }

        private void CheckWinConditions()
        {
            DynastyPlayer keeper = players.Find(p => p.Role == DynastyRole.Keeper);
            int alive = players.FindAll(p => p.IsAlive).Count;
            DynastyPlayer mirror = players.Find(p => p.IsAlive && p.Role == DynastyRole.MirrorSon);
            bool anyCultist = players.Exists(p => p.IsAlive && p.Role == DynastyRole.Cultist);

            if (!keeper.IsAlive)
            {
                IsGameOver = true;
                ResultText = alive == 1 && mirror != null ? "Сын Зеркала остался единственным. Победа Зеркала." : "Печать пала. Победа Адептов Последнего Отсчёта.";
            }
            else if (!anyCultist && mirror == null)
            {
                IsGameOver = true;
                ResultText = "Заговор раскрыт. Победа Хранителя и Верных Престолу.";
            }

            if (IsGameOver)
                Log(ResultText);
        }

        private bool ResolveCountdown(DynastyPlayer player)
        {
            int index = player.Board.FindIndex(c => c.Kind == DynastyCardKind.LastCountdown);
            if (index < 0)
                return false;

            DynastyCard countdown = player.Board[index];
            player.Board.RemoveAt(index);
            double danger = player.Character.AbilityKey == "lucky_checks" ? 0.08 : 0.18;
            if (random.NextDouble() < danger)
            {
                discardPile.Add(countdown);
                Log("Осколок Последнего Отсчёта срывается у " + player.Name + "!");
                Damage(player, null, 3);
                return true;
            }

            int next = FindNextAliveSeat(player.Seat);
            players[next].Board.Add(countdown);
            Log("Осколок Отсчёта переходит к " + players[next].Name + ".");
            return false;
        }

        private bool ResolveWarrant(DynastyPlayer player)
        {
            int index = player.Board.FindIndex(c => c.Kind == DynastyCardKind.FrozenWarrant);
            if (index < 0)
                return false;
            DynastyCard warrant = player.Board[index];
            player.Board.RemoveAt(index);
            discardPile.Add(warrant);
            double skipChance = player.Character.AbilityKey == "lucky_checks" ? 0.18 : 0.35;
            return random.NextDouble() < skipChance;
        }

        private void AdvanceTurn()
        {
            if (IsGameOver)
            {
                NotifyChanged();
                return;
            }
            ActiveSeat = FindNextAliveSeat(ActiveSeat);
            TurnNumber++;
            NotifyChanged();
        }

        private int FindNextAliveSeat(int from)
        {
            for (int offset = 1; offset <= players.Count; offset++)
            {
                int seat = (from + offset) % players.Count;
                if (players[seat].IsAlive)
                    return seat;
            }
            return from;
        }

        private int FindKeeperSeat()
        {
            return players.FindIndex(p => p.Role == DynastyRole.Keeper);
        }

        private int Distance(int from, int to)
        {
            int clockwise = 0;
            int seat = from;
            while (seat != to)
            {
                seat = FindNextAliveSeat(seat);
                clockwise++;
            }
            int alive = players.FindAll(p => p.IsAlive).Count;
            int distance = Math.Min(clockwise, alive - clockwise);
            if (HasBoardCard(players[to], DynastyCardKind.Veil) || players[to].Character.AbilityKey == "far_target") distance++;
            if (HasBoardCard(players[from], DynastyCardKind.FarSight) || players[from].Character.AbilityKey == "near_targets") distance--;
            return Math.Max(1, distance);
        }

        private int AttackRange(DynastyPlayer player)
        {
            int range = 1;
            for (int i = 0; i < player.Board.Count; i++)
                if (player.Board[i].Family == DynastyCardFamily.Weapon) range = Math.Max(range, player.Board[i].Range);
            return range;
        }

        private bool HasUnlimitedAccusations(DynastyPlayer player)
        {
            return player.Character.AbilityKey == "unlimited_attack" || HasBoardCard(player, DynastyCardKind.WhisperWeb);
        }

        private void ReplaceWeapon(DynastyPlayer player, DynastyCard card)
        {
            int index = player.Board.FindIndex(c => c.Family == DynastyCardFamily.Weapon);
            if (index >= 0)
            {
                discardPile.Add(player.Board[index]);
                player.Board.RemoveAt(index);
            }
            player.Board.Add(card);
        }

        private void ReplaceSameBoardCard(DynastyPlayer player, DynastyCard card)
        {
            int index = player.Board.FindIndex(c => c.Kind == card.Kind);
            if (index >= 0)
            {
                discardPile.Add(player.Board[index]);
                player.Board.RemoveAt(index);
            }
            player.Board.Add(card);
        }

        private void TransferRandomCard(DynastyPlayer from, DynastyPlayer to)
        {
            List<DynastyCard> source = from.Hand.Count > 0 ? from.Hand : from.Board;
            if (source.Count == 0) return;
            int index = random.Next(source.Count);
            DynastyCard card = source[index];
            source.RemoveAt(index);
            to.Hand.Add(card);
            Log(to.Name + " получает карту у " + from.Name + ".");
            TriggerEmptyHand(from);
        }

        private void DiscardRandomCard(DynastyPlayer from)
        {
            List<DynastyCard> source = from.Hand.Count > 0 ? from.Hand : from.Board;
            if (source.Count == 0) return;
            int index = random.Next(source.Count);
            discardPile.Add(source[index]);
            source.RemoveAt(index);
            Log("Карта " + from.Name + " отправлена в сброс.");
            TriggerEmptyHand(from);
        }

        private void TriggerEmptyHand(DynastyPlayer player)
        {
            if (player.IsAlive && player.Hand.Count == 0 && player.Character.AbilityKey == "empty_draw")
                Draw(player, 1);
        }

        private void Heal(DynastyPlayer player, int amount)
        {
            int before = player.Influence;
            player.Influence = Math.Min(player.MaxInfluence, player.Influence + amount);
            if (player.Influence > before)
                Log(player.Name + " восстанавливает влияние.");
        }

        private void Draw(DynastyPlayer player, int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (drawPile.Count == 0)
                    RefillDeck();
                if (drawPile.Count == 0)
                    return;
                int last = drawPile.Count - 1;
                player.Hand.Add(drawPile[last]);
                drawPile.RemoveAt(last);
            }
        }

        private void RefillDeck()
        {
            if (discardPile.Count == 0) return;
            drawPile.AddRange(discardPile);
            discardPile.Clear();
            Shuffle(drawPile);
            Log("Архив перемешан заново.");
        }

        private int TotalCards(DynastyPlayer player)
        {
            return player.Hand.Count + player.Board.Count;
        }

        private bool HasBoardCard(DynastyPlayer player, DynastyCardKind kind)
        {
            return player.Board.Exists(c => c.Kind == kind);
        }

        private bool HasCountdownInPlay()
        {
            return players.Exists(p => p.Board.Exists(c => c.Kind == DynastyCardKind.LastCountdown));
        }

        private int ChooseBotTarget(int sourceSeat, DynastyCardKind kind)
        {
            DynastyPlayer source = players[sourceSeat];
            List<int> enemies = new List<int>();
            List<int> legal = new List<int>();
            for (int i = 0; i < players.Count; i++)
            {
                if (!CanTarget(sourceSeat, i, kind)) continue;
                legal.Add(i);
                if (AreEnemies(source.Role, players[i].Role)) enemies.Add(i);
            }
            List<int> pool = enemies.Count > 0 ? enemies : legal;
            return pool.Count == 0 ? -1 : pool[random.Next(pool.Count)];
        }

        private static bool AreEnemies(DynastyRole source, DynastyRole target)
        {
            if (source == DynastyRole.Cultist) return target == DynastyRole.Keeper || target == DynastyRole.Loyalist;
            if (source == DynastyRole.Keeper || source == DynastyRole.Loyalist) return target == DynastyRole.Cultist || target == DynastyRole.MirrorSon;
            return target != DynastyRole.MirrorSon;
        }

        private static List<DynastyRole> BuildRoles(int count)
        {
            List<DynastyRole> roles = new List<DynastyRole> { DynastyRole.Keeper, DynastyRole.MirrorSon };
            if (count == 4) roles.AddRange(new[] { DynastyRole.Cultist, DynastyRole.Cultist });
            if (count == 5) roles.AddRange(new[] { DynastyRole.Loyalist, DynastyRole.Cultist, DynastyRole.Cultist });
            if (count == 6) roles.AddRange(new[] { DynastyRole.Loyalist, DynastyRole.Cultist, DynastyRole.Cultist, DynastyRole.Cultist });
            if (count == 7) roles.AddRange(new[] { DynastyRole.Loyalist, DynastyRole.Loyalist, DynastyRole.Cultist, DynastyRole.Cultist, DynastyRole.Cultist });
            return roles;
        }

        private void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                T value = list[i];
                list[i] = list[j];
                list[j] = value;
            }
        }

        private void Log(string value)
        {
            EventLogged?.Invoke(value.Trim());
        }

        private void NotifyChanged()
        {
            Changed?.Invoke();
        }
    }
}
