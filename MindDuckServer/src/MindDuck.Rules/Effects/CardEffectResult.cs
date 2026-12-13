namespace MindDuck.Rules.Effects;

public sealed class CardEffectResult
{
    private CardEffectResult(int? targetPowerGreaterThan)
    {
        TargetPowerGreaterThan = targetPowerGreaterThan;
    }

    public int? TargetPowerGreaterThan { get; }

    public bool RequiresTargetSelection => TargetPowerGreaterThan.HasValue;

    public static CardEffectResult Completed { get; } = new(null);

    public static CardEffectResult ChooseEnemyCreatureWithPowerGreaterThan(int power)
    {
        if (power < 0)
            throw new ArgumentOutOfRangeException(nameof(power));

        return new CardEffectResult(power);
    }
}