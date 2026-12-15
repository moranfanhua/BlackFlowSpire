namespace BlackFlowSpire.Combat;

internal static class ElementalInjuryRules
{
    internal static int Threshold(bool boss) => boss ? 2000 : 1000;
}

/// <summary>One owner turn represents five seconds of the original 15-second effect.</summary>
internal sealed class RampageProgress
{
    internal const int Duration = 3;
    internal int PlayerDamage { get; private set; } = 2;

    // The source's 100 + 50 per attack, capped at 600, scaled to Spire HP.
    internal void RecordAttack() => PlayerDamage = Math.Min(12, PlayerDamage + 1);

    // Sum 160 + 130 * second over each five-second interval, scaled to 48 total.
    internal static int MonsterDamage(int turnsLeft) => turnsLeft switch
    {
        >= 3 => 7,
        2 => 16,
        _ => 25
    };
}
