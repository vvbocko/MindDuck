using System.Text;
using MindDuck.Contracts;

namespace MindDuck.Client.Match
{
    // Builds the tooltip text for one card type. Same card in, same text out; no Unity code.
    // All tooltip wording lives here, so it's easy to fix or translate later.
    public static class CardTooltipText
    {
        public static string Build(CardDefinitionDto card)
        {
            if (card == null) return "";

            var text = new StringBuilder();

            text.Append("<b>").Append(card.Name).Append("</b>\n");
            text.Append("<b>Power ").Append(card.Power)
                .Append(":</b> in a fight the lower power is defeated; equal power defeats both.");

            if (card.Keyword.HasValue)
            {
                text.Append("\n\n<b>").Append(card.Keyword.Value).Append(":</b> ")
                    .Append(DescribeKeyword(card.Keyword.Value));
            }

            if (card.Abilities != null)
            {
                foreach (AbilityDto ability in card.Abilities)
                {
                    text.Append("\n\n<b>").Append(ability.Trigger).Append(":</b> ")
                        .Append(DescribeTrigger(ability.Trigger)).Append(", ")
                        .Append(DescribeEffect(ability)).Append('.');
                }
            }

            return text.ToString();
        }

        private static string DescribeKeyword(Keyword keyword)
        {
            switch (keyword)
            {
                case Keyword.Poisonous: return "defeats every creature it fights, whatever its power.";
                case Keyword.Tough: return "the first time it would be defeated, it becomes exhausted and stays on the board instead.";
                case Keyword.Frenzy: return "can attack a second time in the same turn.";
                default: return keyword.ToString();
            }
        }

        private static string DescribeTrigger(AbilityTrigger trigger)
        {
            switch (trigger)
            {
                case AbilityTrigger.Play: return "when this creature enters the board";
                case AbilityTrigger.Attack: return "when this creature attacks (before the block)";
                case AbilityTrigger.Defeated: return "when this creature is defeated";
                default: return trigger.ToString();
            }
        }

        private static string DescribeEffect(AbilityDto ability)
        {
            switch (ability.Effect)
            {
                case AbilityEffect.GainLife: return "its controller gains 2 life";
                case AbilityEffect.DefeatEnemyCreature: return $"defeat one enemy creature with power higher than {ability.Value}";
                case AbilityEffect.OpponentDiscards: return $"the opponent discards {ability.Value} random card(s)";
                default: return ability.Effect.ToString();
            }
        }
    }
}
