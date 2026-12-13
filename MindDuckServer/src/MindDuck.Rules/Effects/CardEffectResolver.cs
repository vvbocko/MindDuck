using MindDuck.Rules.Interfaces;
using MindDuck.Rules.Models;

namespace MindDuck.Rules.Effects;

public static class CardEffectResolver
{
    public static CardEffectResult Resolve(GameState state, Player controller, Card source, CardEffectTrigger trigger)
    {
        Player opponent = state.GetOpponent(controller);

        CardEffectResult? decisionResult = null;

        foreach (ICardEffect effect in source.Definition.Effects)
        {
            if (effect.Trigger != trigger)
                continue;

            CardEffectResult result = effect.Execute(state, controller, opponent, source);

            if (!result.RequiresTargetSelection)
                continue;

            if (decisionResult is not null)
                throw new InvalidOperationException("A card cannot request multiple target selections during one trigger.");
        
            decisionResult = result;
        }

        return decisionResult ?? CardEffectResult.Completed;
    }
}