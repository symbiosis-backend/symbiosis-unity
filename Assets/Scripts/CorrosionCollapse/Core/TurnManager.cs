using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Dynasty.Legacy.CorrosionCollapse.Board;
using Dynasty.Legacy.CorrosionCollapse.Networking;
using Dynasty.Legacy.CorrosionCollapse.Players;
using Dynasty.Legacy.CorrosionCollapse.UI;
using UnityEngine;

namespace Dynasty.Legacy.CorrosionCollapse.Core
{
    public sealed class TurnManager : MonoBehaviour
    {
        private const int LocalPlayerId = 0;
        private const int RequiredPlayerCount = 4;
        private static readonly int[] RewardWeights = { 8, 4, 2, 1 };

        [SerializeField] private float botDelay = 0.65f;
        [SerializeField] private float turnDuration = 15f;
        [SerializeField] private int matchSeed = 271828;
        [SerializeField] private int rewardUnit = 250;

        private readonly List<PlayerState> players = new List<PlayerState>();
        private readonly Dictionary<int, PlayerView> playerViews = new Dictionary<int, PlayerView>();

        private BoardGraph graph;
        private DiceSystem diceSystem;
        private BoardMover boardMover;
        private TileEffectResolver tileEffectResolver;
        private CorrosionWaveSystem corrosionWaveSystem;
        private BullEventView bullEventView;
        private CorrosionCollapseHud hud;
        private IServerAuthority serverAuthority;
        private IRandomSource random;
        private int currentPlayerIndex;
        private int nextPlacement;
        private int matchSequence;
        private float remainingTurnTime;
        private bool awaitingLocalRoll;
        private bool turnRunning;
        private bool matchEnded;

        public IReadOnlyList<PlayerState> Players => players;
        public MatchPhase Phase { get; private set; } = MatchPhase.WaitingForPlayers;

        public void Initialize(
            BoardBuilder builder,
            IReadOnlyList<PlayerView> views,
            CorrosionCollapseHud gameHud,
            IServerAuthority authority,
            BullEventView bullEventView)
        {
            graph = builder.Graph;
            hud = gameHud;
            serverAuthority = authority;
            random = new SeededRandomSource(matchSeed);
            diceSystem = new DiceSystem(serverAuthority, random);
            boardMover = new BoardMover(serverAuthority, random);
            tileEffectResolver = new TileEffectResolver(random);

            playerViews.Clear();
            foreach (PlayerView view in views)
            {
                playerViews[view.State.playerId] = view;
            }

            this.bullEventView = bullEventView;
            corrosionWaveSystem = new CorrosionWaveSystem(graph, players, playerViews, boardMover, bullEventView);

            hud.DiceButton.onClick.RemoveAllListeners();
            hud.DiceButton.onClick.AddListener(RequestLocalRoll);
            hud.RestartButton.onClick.RemoveAllListeners();
            hud.RestartButton.onClick.AddListener(StartMatch);
        }

        private void Update()
        {
            if (!awaitingLocalRoll || turnRunning || matchEnded)
            {
                return;
            }

            remainingTurnTime = Mathf.Max(0f, remainingTurnTime - Time.deltaTime);
            hud.SetTurnTimer(turnDuration <= 0f ? 0f : remainingTurnTime / turnDuration);
            if (remainingTurnTime <= 0f)
            {
                RequestLocalRoll();
            }
        }

        public void StartMatch()
        {
            if (serverAuthority == null || !serverAuthority.IsServer || graph == null)
            {
                return;
            }

            StopAllCoroutines();
            players.Clear();
            players.AddRange(playerViews.Values.Select(view => view.State).OrderBy(state => state.playerId));
            if (players.Count != RequiredPlayerCount)
            {
                Phase = MatchPhase.WaitingForPlayers;
                hud.ShowStatus($"Ожидание игроков: {players.Count}/{RequiredPlayerCount}");
                hud.SetTurnTimer(0f);
                Debug.LogWarning($"[Game] Match requires exactly {RequiredPlayerCount} players, received {players.Count}.");
                return;
            }

            int activeSeed = unchecked(matchSeed + matchSequence++ * 7919);
            random = new SeededRandomSource(activeSeed);
            diceSystem = new DiceSystem(serverAuthority, random);
            boardMover = new BoardMover(serverAuthority, random);
            tileEffectResolver = new TileEffectResolver(random);
            corrosionWaveSystem = new CorrosionWaveSystem(graph, players, playerViews, boardMover, bullEventView);

            foreach (PlayerState player in players)
            {
                player.currentNode = graph.startNode;
                player.score = 0;
                player.placement = 0;
                player.reward = 0;
                player.matchCoins = 0;
                player.finished = false;
                player.eliminated = false;
                player.extraRollAvailable = false;
                player.extraRollUsedThisTurn = false;
                player.hasShortcutPass = false;
                player.skipNextTurn = false;
                if (playerViews.TryGetValue(player.playerId, out PlayerView view))
                {
                    view.SnapToNode(graph.startNode);
                }
            }

            currentPlayerIndex = 0;
            nextPlacement = 1;
            awaitingLocalRoll = false;
            turnRunning = false;
            matchEnded = false;
            Phase = MatchPhase.TurnStart;
            hud.HideResult();
            hud.SetDiceText(0, 0);
            Debug.Log($"[Game] Corrosion Collapse started with seed {activeSeed}");
            StartTurn();
        }

        public void StartTurn()
        {
            if (matchEnded)
            {
                return;
            }

            Phase = MatchPhase.TurnStart;
            PlayerState current = GetCurrentPlayer();
            if (current == null)
            {
                CompleteMatch();
                return;
            }

            if (!current.CanAct)
            {
                EndTurn(false);
                return;
            }

            if (current.skipNextTurn)
            {
                current.skipNextTurn = false;
                hud.ShowEvent($"{current.nickname}: пропуск хода");
                EndTurn(false);
                return;
            }

            remainingTurnTime = turnDuration;
            awaitingLocalRoll = !current.isBot && serverAuthority.IsLocalPlayerTurn(current.playerId);
            Phase = awaitingLocalRoll ? MatchPhase.AwaitingRoll : MatchPhase.TurnStart;
            RefreshHud();

            if (current.isBot)
            {
                StartCoroutine(BotTurnRoutine(current));
            }
        }

        public void RequestLocalRoll()
        {
            PlayerState current = GetCurrentPlayer();
            if (!awaitingLocalRoll || turnRunning || matchEnded || current == null || !current.CanAct)
            {
                return;
            }

            awaitingLocalRoll = false;
            StartCoroutine(ExecuteTurnRoutine(current));
        }

        private IEnumerator BotTurnRoutine(PlayerState bot)
        {
            yield return new WaitForSeconds(botDelay);
            yield return ExecuteTurnRoutine(bot);
        }

        private IEnumerator ExecuteTurnRoutine(PlayerState player)
        {
            if (player == null || turnRunning || !serverAuthority.IsServer)
            {
                yield break;
            }

            turnRunning = true;
            Phase = MatchPhase.Rolling;
            RefreshHud();
            DiceRoll roll = diceSystem.RollDice(player.playerId);
            hud.SetDiceText(roll.dice1, roll.dice2);

            if (!playerViews.TryGetValue(player.playerId, out PlayerView view))
            {
                turnRunning = false;
                EndTurn(false);
                yield break;
            }

            Phase = MatchPhase.Moving;
            yield return boardMover.MoveBySteps(player, view, roll.Sum, ChooseBranch);
            TileType landedType = player.currentNode.type;
            Phase = landedType == TileType.BlackRed ? MatchPhase.BullEvent : MatchPhase.ResolvingTile;
            if (landedType == TileType.BlackRed)
            {
                hud.ShowEvent("БЫК! Освободи линию!");
            }

            yield return tileEffectResolver.Resolve(player, view, boardMover, corrosionWaveSystem);
            hud.ShowEvent(TileEventLabel(landedType));

            if (player.currentNode == graph.finishNode)
            {
                AssignPlacement(player);
            }

            bool greenExtra = player.extraRollAvailable && !player.extraRollUsedThisTurn;
            bool doublesExtra = roll.dice1 == roll.dice2;
            bool extraTurn = player.CanAct && !player.finished && (greenExtra || doublesExtra);
            if (greenExtra)
            {
                player.extraRollAvailable = false;
                player.extraRollUsedThisTurn = true;
            }

            if (doublesExtra && extraTurn)
            {
                hud.ShowEvent("Дубль — бросай ещё раз");
            }

            turnRunning = false;
            RefreshHud();

            if (player.playerId == LocalPlayerId && player.finished)
            {
                FinalizeRemainingPlacements();
                CompleteMatch();
                yield break;
            }

            EndTurn(extraTurn);
        }

        private void EndTurn(bool extraTurn)
        {
            if (matchEnded)
            {
                return;
            }

            Phase = MatchPhase.TurnEnd;
            if (players.All(player => player.finished || player.eliminated))
            {
                CompleteMatch();
                return;
            }

            if (!extraTurn)
            {
                NextPlayer();
            }

            StartTurn();
        }

        private void NextPlayer()
        {
            for (int i = 0; i < players.Count; i++)
            {
                currentPlayerIndex = (currentPlayerIndex + 1) % players.Count;
                if (players[currentPlayerIndex].CanAct)
                {
                    players[currentPlayerIndex].extraRollAvailable = false;
                    players[currentPlayerIndex].extraRollUsedThisTurn = false;
                    return;
                }
            }
        }

        private void AssignPlacement(PlayerState player)
        {
            if (player.finished)
            {
                return;
            }

            player.finished = true;
            player.placement = nextPlacement++;
            player.reward = RewardForPlace(player.placement);
            player.matchCoins = player.reward;
        }

        private void FinalizeRemainingPlacements()
        {
            foreach (PlayerState player in players
                         .Where(player => player.placement == 0)
                         .OrderByDescending(player => graph.GetProgress(player.currentNode))
                         .ThenByDescending(player => player.score))
            {
                player.placement = nextPlacement++;
                player.reward = RewardForPlace(player.placement);
                player.matchCoins = player.reward;
            }
        }

        private int RewardForPlace(int place)
        {
            int index = Mathf.Clamp(place - 1, 0, RewardWeights.Length - 1);
            return RewardWeights[index] * Mathf.Max(0, rewardUnit);
        }

        private void CompleteMatch()
        {
            if (matchEnded)
            {
                return;
            }

            FinalizeRemainingPlacements();
            matchEnded = true;
            awaitingLocalRoll = false;
            turnRunning = false;
            Phase = MatchPhase.Completed;
            PlayerState winner = players.OrderBy(player => player.placement).FirstOrDefault();
            PlayerState local = players.FirstOrDefault(player => player.playerId == LocalPlayerId);
            serverAuthority.BroadcastMatchResult(winner?.playerId ?? -1);
            string title = local == null
                ? "Corrosion Collapse завершён"
                : $"{local.placement}-е место • награда {local.reward}";
            hud.ShowResult(title, players);
            RefreshHud();
        }

        private BoardNode ChooseBranch(PlayerState player, BoardNode current)
        {
            if (current == null || current.nextNodes.Count <= 1)
            {
                return current?.nextNodes.FirstOrDefault();
            }

            List<BoardNode> traversable = current.nextNodes.Where(node => node.IsTraversable).ToList();
            if (traversable.Count == 0)
            {
                return null;
            }

            BoardNode shortcut = traversable.FirstOrDefault(node => node.isShortcut);
            if (shortcut != null && player.hasShortcutPass)
            {
                player.hasShortcutPass = false;
                hud.ShowEvent("Пропуск короткого пути использован");
                return shortcut;
            }

            return traversable.FirstOrDefault(node => !node.isShortcut)
                   ?? traversable[random.Range(0, traversable.Count)];
        }

        private PlayerState GetCurrentPlayer()
        {
            return players.Count == 0 ? null : players[Mathf.Clamp(currentPlayerIndex, 0, players.Count - 1)];
        }

        private void RefreshHud()
        {
            PlayerState current = GetCurrentPlayer();
            bool canRoll = awaitingLocalRoll && current != null && current.CanAct && !turnRunning;
            hud.Refresh(players, current, graph, canRoll);
            hud.SetTurnTimer(canRoll && turnDuration > 0f ? remainingTurnTime / turnDuration : 0f);
        }

        private static string TileEventLabel(TileType tileType)
        {
            return tileType switch
            {
                TileType.Purple => "Фиолетовая: +10 клеток",
                TileType.Yellow => "Жёлтая: пропуск короткого пути",
                TileType.Green => "Зелёная: дополнительный бросок",
                TileType.Red => "Красная: ловушка",
                TileType.BlackRed => "Чёрно-красная: атака быка",
                TileType.Safe => "Безопасная клетка",
                _ => "Ход завершён"
            };
        }
    }
}
