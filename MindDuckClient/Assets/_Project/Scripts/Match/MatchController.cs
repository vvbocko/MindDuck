using MindDuck.Client.Cards;
using MindDuck.Client.Networking;
using MindDuck.Contracts;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MindDuck.Client.Match
{
    public class MatchController : MonoBehaviour
    {
        [Header("Your side")]
        [SerializeField] private HandView yourHand;
        [SerializeField] private BoardView yourBoard;
        [SerializeField] private PlayerIconView yourIcon;
        [SerializeField] private TokensColumnView yourTokens;
        [SerializeField] private PileView yourDrawPile;
        [SerializeField] private PileView yourDiscardPile;

        [Header("Opponent side")]
        [SerializeField] private HandView opponentHand;
        [SerializeField] private BoardView opponentBoard;
        [SerializeField] private PlayerIconView opponentIcon;
        [SerializeField] private TokensColumnView opponentTokens;
        [SerializeField] private PileView opponentDrawPile;
        [SerializeField] private PileView opponentDiscardPile;

        [Header("Middle")]
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private CoinView coin;
        [SerializeField] private HeartView yourHeart;
        [SerializeField] private HeartView opponentHeart;
        [SerializeField] private DecisionPanel decisionPanel;

        [Header("Tooltip")]
        [SerializeField] private CardTooltipView cardTooltip;
        
        private static readonly List<int> NoIds = new List<int>();

        private IGameConnection _connection;
        private GameStateView _state;
        private int _lastSequence = -1;
        private DecisionRouter _decisions;

        public void Initialize(IGameConnection connection, ICardCatalog catalog)
        {
            _connection = connection;
            _decisions = new DecisionRouter(connection);
            _decisions.ModeChanged += OnDecisionModeChanged;

            yourHand.Initialize(catalog);
            yourBoard.Initialize(catalog);
            opponentHand.Initialize(catalog);
            opponentBoard.Initialize(catalog);

            // input
            yourHand.CardClicked += OnYourHandCardClicked;
            yourBoard.CreatureClicked += OnYourCreatureClicked;
            opponentBoard.CreatureClicked += OnOpponentCreatureClicked;
            yourIcon.Clicked += OnYourIconClicked;
            yourTokens.Clicked += OnYourTokenClicked;
            coin.SkipClicked += OnSkipClicked;

            yourHand.CardHoverChanged += OnCardHoverChanged;
            yourBoard.CardHoverChanged += OnCardHoverChanged;
            opponentBoard.CardHoverChanged += OnCardHoverChanged;

            //connection
            _connection.MatchStarted += OnMatchStarted;
            _connection.StateUpdated += OnStateUpdated;
            _connection.DecisionRequired += OnDecisionRequired;
            _connection.ActionRejected += OnActionRejected;
            _connection.OpponentConnectionChanged += OnOpponentConnectionChanged;
            _connection.MatchEnded += OnMatchEnded;
            _connection.ConnectionLost += OnConnectionLost;
            _connection.Error += OnError;

            //decision panel
            decisionPanel.OptionChosen += OnDecisionOptionChosen;
            decisionPanel.Hide();

            statusText.text = "Connecting...";
        }

        // gets messages form the cache that were missed while a scene was still loading and couldnt recieve them
        public void CatchUp(MatchMessageCache cache)
        {
            if (cache == null) return;

            if (cache.LastMatchStarted != null)
            {
                OnMatchStarted(cache.LastMatchStarted);
            }

            if (cache.LastStateUpdate != null)
            {
                OnStateUpdated(cache.LastStateUpdate);
            }

            if (cache.LastDecision != null && IsWaitingForYourDecision())
            {
                OnDecisionRequired(cache.LastDecision);
            }
        }

        private bool IsWaitingForYourDecision()
        {
            return _state != null
                && _state.Phase == GamePhase.AwaitingDecision
                && _state.WaitingForSeat == _state.YourSeat;
        }

        private void OnDestroy()
        {
            if (_connection == null) return;

            _connection.MatchStarted -= OnMatchStarted;
            _connection.StateUpdated -= OnStateUpdated;
            _connection.DecisionRequired -= OnDecisionRequired;
            _connection.ActionRejected -= OnActionRejected;
            _connection.OpponentConnectionChanged -= OnOpponentConnectionChanged;
            _connection.MatchEnded -= OnMatchEnded;
            _connection.ConnectionLost -= OnConnectionLost;
            _connection.Error -= OnError;
            
            decisionPanel.OptionChosen -= OnDecisionOptionChosen;
        }

        private void OnMatchStarted(MatchStarted started)
        {
            statusText.text = "Match started!";
        }

        private void OnStateUpdated(StateUpdate update)
        {
            if (update.Sequence <= _lastSequence) return;

            _lastSequence = update.Sequence;
            _state = update.State;

            if (!IsWaitingForYourDecision())
            {
                _decisions.Clear();
            }

            Redraw(_state);

            // could add animations? use update.Events
        }

        private void Redraw(GameStateView state)
        {
            yourIcon.Show(state.You.Nickname);
            opponentIcon.Show(state.Opponent.Nickname);

            yourTokens.Show(state.You.MindbugsLeft, _decisions.Mode == DecisionMode.UseMindDuck);
            opponentTokens.Show(state.Opponent.MindbugsLeft, clickable: false);

            yourHeart.Show(state.You.Life);
            opponentHeart.Show(state.Opponent.Life);

            yourDrawPile.Show(state.You.DrawPileCount);
            yourDiscardPile.Show(state.You.Discard?.Count ?? 0);
            opponentDrawPile.Show(state.Opponent.DrawPileCount);
            opponentDiscardPile.Show(state.Opponent.Discard?.Count ?? 0);

            coin.Show(DescribeCoin(state, _decisions.Mode));

            // icon clicked while you block = take the hit
            yourIcon.SetClickable(_decisions.Mode == DecisionMode.Block);
            opponentIcon.SetClickable(false);

            yourHand.ShowCards(state.You.Hand, state.LegalActions.PlayableCardIds);
            opponentHand.ShowHidden(state.Opponent.HandCount);

            // during block - highlight possible blockers
            ICollection<int> yourBoardHighlights = _decisions.Mode == DecisionMode.Block ? _decisions.TargetIds : state.LegalActions.AttackerIds;

            // when choosing a target - highlight the enemy creatures you can pick
            ICollection<int> opponentBoardHighlights = _decisions.Mode == DecisionMode.ChooseTarget ? _decisions.TargetIds : NoIds;

            yourBoard.Show(state.You.Board, yourBoardHighlights);
            opponentBoard.Show(state.Opponent.Board, opponentBoardHighlights);

            statusText.text = DescribeTurn(state, _decisions.Mode);

            if (_decisions.Mode == DecisionMode.None)
            {
                decisionPanel.Hide();
            }
        }

        private void OnDecisionRequired(DecisionRequired decision)
        {
            _decisions.Begin(decision);

            if (NeedsPanel(_decisions.Mode))
            {
                decisionPanel.Show(decision);
            }
            else
            {
                decisionPanel.Hide();
            }

            Debug.Log($"[MatchController] Decision {decision.DecisionId} ({decision.Kind}): {decision.Prompt}");
        }

        private static bool NeedsPanel(DecisionMode mode)
        {
            switch (mode)
            {
                case DecisionMode.UseMindDuck: return false;   // tokens = use, coin's Skip = decline
                case DecisionMode.Block: return false;         // false after: your icon = take the hit
                case DecisionMode.ChooseTarget: return true;  // false after: purple targets (9)
                default: return true;                         // Frenzy / unknown: always the panel
            }
        }

        private void OnActionRejected(ActionRejected rejected)
        {
            statusText.text = rejected.Message;
            Debug.LogWarning($"[MatchController] Rejected: {rejected.Code} - {rejected.Message}");
        }

        private void OnOpponentConnectionChanged(bool isConnected, int secondsLeft)
        {
            statusText.text = isConnected ? "Opponent is back" : $"Opponent disconnected. Waiting {secondsLeft} s";
        }

        private void OnMatchEnded(MatchEnded ended)
        {
            decisionPanel.Hide();
            _decisions.Clear();

            coin.Show(CoinState.GameOver);

            if (_state == null)
            {
                statusText.text = "Game over";
                return;
            }

            if (ended.Winner == null)
            {
                statusText.text = "Draw!";
                return;
            }

            bool youWon = ended.Winner == _state.YourSeat;
            string result = youWon ? "You won!" : "You lost.";
            string reason = DescribeEndReason(ended.Reason, youWon);
            statusText.text = string.IsNullOrEmpty(reason) ? result : $"{result} {reason}";
            // opens game-over screen (networking/menus stuff).
        }

        private static string DescribeEndReason(MatchEndReason reason, bool youWon)
        {
            switch (reason)
            {
                case MatchEndReason.LifeZero:
                    return youWon ? "" : "You have no HP left.";
                case MatchEndReason.CannotAct:
                    return youWon ? "" : "You could not make a move.";
                case MatchEndReason.OpponentDisconnected:
                    return youWon ? "Your opponent disconnected." : "You were disconnected for too long.";
                case MatchEndReason.OpponentLeft:
                    return youWon ? "Your opponent left the match." : "You left the match.";
                default:
                    return "";
            }
        }

        private void OnConnectionLost()
        {
            statusText.text = "Connection lost";
        }

        private void OnError(Error error)
        {
            statusText.text = "Error: " + error.Message;
            Debug.LogWarning($"[MatchController] Server error ({error.Code}): {error.Message}");
        }

        private void OnDecisionModeChanged(DecisionMode mode)
        {
            if (_state != null)
            {
                Redraw(_state);
            }
        }

        private void OnYourHandCardClicked(int cardInstanceId)
        {
            if (_state == null) return;

            if (_state.LegalActions.PlayableCardIds.Contains(cardInstanceId))
            {
                _connection.PlayCard(cardInstanceId);
            }
        }

        private void OnYourCreatureClicked(int creatureInstanceId)
        {
            if (_state == null) return;

            if (_decisions.Mode == DecisionMode.Block)
            {
                _decisions.BlockWith(creatureInstanceId);
                return;
            }

            if (_state.LegalActions.AttackerIds.Contains(creatureInstanceId))
            {
                _connection.Attack(creatureInstanceId);
            }
        }

        private void OnYourIconClicked()
        {
            if (_decisions.Mode == DecisionMode.Block)
            {
                _decisions.TakeHit();
            }
        }

        private void OnYourTokenClicked()
        {
            if (_decisions.Mode == DecisionMode.UseMindDuck)
            {
                _decisions.UseMindDuck();
            }
        }

        private void OnSkipClicked()
        {
            if (_decisions.Mode == DecisionMode.UseMindDuck)
            {
                _decisions.SkipMindDuck();
            }
        }

        private void OnOpponentCreatureClicked(int creatureInstanceId)
        {
            if (_state == null) return;

            if (_decisions.Mode == DecisionMode.ChooseTarget)
            {
                _decisions.ChooseTarget(creatureInstanceId);
            }

            Debug.Log($"[MatchController] boop {creatureInstanceId}");

        }

        private void OnCardHoverChanged(CardView card, bool isHovered)
        {
            if (cardTooltip == null) return;

            var cardRect = (RectTransform)card.transform;
            if (isHovered && card.Definition != null)
            {
                cardTooltip.Show(CardTooltipText.Build(card.Definition), cardRect);
            }
            else
            {
                cardTooltip.Hide(cardRect);
            }
        }

        private void OnDecisionOptionChosen(int decisionId, string optionId)
        {
            _decisions.SubmitOption(decisionId, optionId);
        }

        private static string DescribeTurn(GameStateView state, DecisionMode mode)
        {
            if (state.Phase == GamePhase.GameOver) return "Game over";

            if (state.Phase == GamePhase.AwaitingDecision)
            {
                if(state.WaitingForSeat != state.YourSeat)
                {
                    return $"Waiting for {state.Opponent.Nickname}...";
                }
                    
                switch (mode)
                {
                    case DecisionMode.UseMindDuck: return "Use a MindDuck on this card? Click one of your MindDucks";
                    case DecisionMode.Block: return "Block: click one of your creatures, or your icon to take the hit";
                    case DecisionMode.ChooseTarget: return "Choose a target: click an enemy creature";
                    default: return "Your decision...";
                }
            }

            return state.ActiveSeat == state.YourSeat
                ? $"Turn {state.TurnNumber}: your turn - play a card or attack"
                : $"Turn {state.TurnNumber}: {state.Opponent.Nickname}'s turn";
          
        }

        private static CoinState DescribeCoin(GameStateView state, DecisionMode mode)
        {
            if (state.Phase == GamePhase.GameOver) return CoinState.GameOver;

            if (state.Phase == GamePhase.AwaitingDecision)
            {
                if (state.WaitingForSeat != state.YourSeat) return CoinState.Waiting;

                switch (mode)
                {
                    case DecisionMode.UseMindDuck: return CoinState.UseMindDuck;
                    case DecisionMode.Block: return CoinState.Block;
                    case DecisionMode.ChooseTarget: return CoinState.ChooseTarget;
                    default: return CoinState.Waiting;
                }
            }

            return state.ActiveSeat == state.YourSeat ? CoinState.YourTurn : CoinState.OpponentTurn;
        }
    }
}