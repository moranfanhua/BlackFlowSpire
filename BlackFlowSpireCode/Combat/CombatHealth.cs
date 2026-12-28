namespace BlackFlowSpire.Combat;

internal sealed class CombatHealth
{
    public const int InitialTargetLife = 10;
    private long _teamHpLost;
    private int _escapedCivilians;
    private int _breaches;

    public static int NextPerfectChain(int previous, bool won, bool rescued, int damage) =>
        won && !rescued && damage == 0 ? previous + 1 : 0;

    public void RecordBreach() => _breaches++;

    public void RecordCivilianEscape() => _escapedCivilians++;

    // Protected units such as the guerrilla miner have their own HP. Only
    // players contribute to the numerator, matching the player-only maximum.
    public void RecordLoss(int hpLost, bool isPlayer)
    {
        if (isPlayer && hpLost > 0) _teamHpLost += hpLost;
    }

    public (int LifeLost, int ShieldUsed) GetLosses(long teamMaxHp, int targetLife, int shield = 0, int loveGrassCount = 0)
    {
        if (teamMaxHp <= 0) return default;
        // Subtract the free 10%, then count complete 5% steps using the whole team's HP.
        var steps = Math.Max(0, _teamHpLost * 100 - teamMaxHp * 10) / (teamMaxHp * 5);
        var totalAvailable = (long)targetLife + shield;
        while (loveGrassCount-- > 0 && steps > 0 && steps < totalAvailable)
            steps *= 2;
        // Breaches cost one point each, outside the HP-loss multiplier but still shieldable.
        var totalLost = Math.Min(totalAvailable, steps + _breaches);
        var shieldUsed = (int)Math.Min(shield, totalLost);
        return (Math.Min(targetLife, (int)(totalLost - shieldUsed) + _escapedCivilians), shieldUsed);
    }
}
