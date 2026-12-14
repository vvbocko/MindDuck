using MindDuck.Rules.Effects;
using MindDuck.Rules.Models;

namespace MindDuck.Rules.Interfaces;

public interface ICardEffect
{
    CardEffectTrigger Trigger { get; }

    CardEffectResult Execute(GameState state, Player controller, Player opponent, Card source);
}