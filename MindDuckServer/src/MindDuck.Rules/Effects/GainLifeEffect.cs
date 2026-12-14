using MindDuck.Rules.Interfaces;
using MindDuck.Rules.Models;

namespace MindDuck.Rules.Effects;

public sealed class GainLifeEffect(CardEffectTrigger trigger, int amount) : ICardEffect
{
    public CardEffectTrigger Trigger { get; } = trigger;

    public CardEffectResult Execute(GameState state, Player controller, Player opponent, Card source)
    {
        controller.Life += amount;

        return CardEffectResult.Completed;
    }
}
