namespace MindDuck.Rules.Models;

public sealed class PendingDecision(
    int decisionId,
    DecisionType type,
    Player requestingPlayer,
    Player respondingPlayer,
    Card card,
    int? forcedDefenderCardId = null,
    int? targetPowerGreaterThan = null,
    PendingDecisionContinuation continuation = PendingDecisionContinuation.EndTurn)
{
    public int DecisionId { get; } = decisionId;

    public DecisionType Type { get; } = type;

    public Player RequestingPlayer { get; } = requestingPlayer;

    public Player RespondingPlayer { get; } = respondingPlayer;
    
    public Card Card { get; } = card ?? throw new ArgumentNullException(nameof(card));

    // Hunter
    public int? ForcedDefenderCardId { get; } = forcedDefenderCardId;

    // ChooseTarget
    public int? TargetPowerGreaterThan { get; } = targetPowerGreaterThan;

    public PendingDecisionContinuation Continuation { get; } = continuation;
}