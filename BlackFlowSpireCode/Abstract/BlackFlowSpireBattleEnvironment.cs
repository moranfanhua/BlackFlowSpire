namespace BlackFlowSpire.BattleEnvironments;

public abstract class BlackFlowSpireBattleEnvironment
{
    public abstract int Duration { get; }
    public virtual decimal EnemyAttackMultiplier => 1m;
    public int Remaining { get; private set; }
    private int _firstRound;
    private int _lastTick = -1;

    internal void Refresh(int round, bool duringEnemyTurn)
    {
        Remaining = Duration;
        _firstRound = duringEnemyTurn ? round + 1 : round;
        Show();
    }

    internal void EndRound(int round)
    {
        if (round < _firstRound || round <= _lastTick || Remaining == 0) return;
        _lastTick = round;
        if (--Remaining == 0) Hide();
        else UpdatePreview();
    }

    protected abstract void Show();
    protected virtual void UpdatePreview() { }
    internal abstract void Hide();
}
