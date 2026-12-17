namespace BlackFlowSpire.Combat;

public interface IEnemyEnergyReceiver
{
    Task GainEnergy(int amount);
}

// Count only complete turns taken by the affected player, including extra turns.
internal struct ColdDuration
{
    public const int FullTurns = 2;
    public const int FreezeThreshold = 2;
    public int Remaining { get; private set; }
    private bool _started;

    public void Refresh()
    {
        Remaining = FullTurns;
        _started = false;
    }

    public void StartTurn() => _started = true;

    public bool EndTurn()
    {
        if (!_started) return false;
        _started = false;
        return --Remaining == 0;
    }
}
