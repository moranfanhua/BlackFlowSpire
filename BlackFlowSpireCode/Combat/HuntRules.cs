namespace BlackFlowSpire.Combat;

internal enum BeastPhase { Rage, Escape, Extreme, Calm }

internal sealed class BeastCycle
{
    internal BeastPhase Phase { get; private set; } = BeastPhase.Rage;
    internal int Remaining { get; private set; } = 6;
    internal int Duration => Phase switch
    {
        BeastPhase.Rage => 6,
        BeastPhase.Escape => 2,
        BeastPhase.Extreme => 3,
        _ => 0
    };

    internal decimal LimitLoss(int hp, int maxHp, decimal loss) =>
        Phase is BeastPhase.Rage or BeastPhase.Escape
            ? Math.Min(loss, Math.Max(0, hp - decimal.Ceiling(maxHp / 5m))) : loss;

    internal bool CheckHp(int hp, int maxHp)
    {
        if (Phase != BeastPhase.Rage || hp > maxHp / 2) return false;
        Enter(BeastPhase.Escape);
        return true;
    }

    // An attack that provoked retaliation may itself have triggered the retreat.
    internal void FinishAction(BeastPhase started)
    {
        if (Phase != started || Remaining == 0) return;
        if (--Remaining == 0) Enter(Phase + 1);
    }

    private void Enter(BeastPhase next)
    {
        Phase = next;
        Remaining = Duration;
    }
}

internal sealed class CollapseProgress
{
    internal int Hits { get; private set; }
    internal int Stacks => Hits / 3;
    internal int Loss => Stacks * 4;
    internal void Hit() => Hits = Math.Min(15, Hits + 1);
}
