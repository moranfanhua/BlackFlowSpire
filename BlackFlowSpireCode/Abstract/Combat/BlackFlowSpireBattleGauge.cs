namespace BlackFlowSpire.Abstract.Combat;

public interface IBattleGaugeIntent
{
    string GaugeId { get; }
    string? ReplacementMove(string move, bool active) => null;
}

/// <summary>One shared meter per combat. A full meter starts a timed phase.</summary>
public abstract class BlackFlowSpireBattleGauge
{
    public abstract string Id { get; }
    public abstract string SourceDeviceId { get; }
    public abstract int Capacity { get; }
    public abstract int Duration { get; }
    internal event Action? PhaseChanged;
    public int Value { get; private set; }
    public int Remaining { get; private set; }
    public bool Active => Remaining > 0;
    private int _startedRound = -1;
    private int _endedRound = -1;

    public void Add(int amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        if (amount == 0 || Active) return;
        if (amount >= Capacity - Value)
        {
            Value = 0;
            Remaining = Duration;
        }
        else Value += amount;
        OnChanged();
        if (Active) PhaseChanged?.Invoke();
    }

    // Only spend a turn that began with the phase already active.
    internal void BeginEnemyTurn(int round)
    {
        if (Active) _startedRound = round;
    }

    internal void EndEnemyTurn(int round)
    {
        if (!Active || round != _startedRound || round <= _endedRound) return;
        _endedRound = round;
        Remaining--;
        OnChanged();
        if (!Active) PhaseChanged?.Invoke();
    }

    protected virtual void OnChanged() { }
    internal abstract void Attach(int index);
    internal abstract void Detach();
}
