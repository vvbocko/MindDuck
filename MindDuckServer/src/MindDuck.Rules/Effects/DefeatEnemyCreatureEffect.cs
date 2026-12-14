using MindDuck.Rules.Models;
using MindDuck.Rules.Interfaces;

namespace MindDuck.Rules.Effects;

public sealed class DefeatEnemyCreatureEffect : ICardEffect
{
    public CardEffectTrigger Trigger { get; }

    public readonly int _targetPowerGreaterThan;

    public DefeatEnemyCreatureEffect(CardEffectTrigger trigger, int targerPowerGreaterThan)
    {
        if (targerPowerGreaterThan < 0)
            throw new ArgumentOutOfRangeException(nameof(targerPowerGreaterThan));

        if (trigger == CardEffectTrigger.Defeated)
            throw new ArgumentException("DefeatedEnemyCreature supports Play and Attack triggers in MVP.", nameof(trigger));

        Trigger = trigger;
        _targetPowerGreaterThan = targerPowerGreaterThan;
    }

    public CardEffectResult Execute(GameState state, Player controller, Player opponent, Card source)
    {
        return CardEffectResult.ChooseEnemyCreatureWithPowerGreaterThan(_targetPowerGreaterThan);
    }
}