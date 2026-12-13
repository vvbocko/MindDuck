using MindDuck.Rules.Interfaces;
using MindDuck.Rules.Models;

namespace MindDuck.Rules.Effects;

public sealed class OpponentDiscardsEffect : ICardEffect
{
    private readonly int _amount;
    public CardEffectTrigger Trigger { get; }

    public OpponentDiscardsEffect(CardEffectTrigger trigger, int amount)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount));

        Trigger = trigger;
        _amount = amount;
    }

    public CardEffectResult Execute(GameState state, Player controller, Player opponent, Card source)
    {
        int cardsToDiscard = Math.Min(_amount, opponent.Hand.Count);

        for (int i = 0; i < cardsToDiscard; i++)
        {
            int randomIndex = Random.Shared.Next(opponent.Hand.Count);
            Card card = opponent.Hand.Cards[randomIndex];

            opponent.Hand.Remove(card);
            opponent.DiscardPile.Add(card);
        }

        return CardEffectResult.Completed;
    }
}