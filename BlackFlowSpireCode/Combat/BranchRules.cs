namespace BlackFlowSpire.Combat;

internal enum ScatterResult { Ignore, Count, Split }

internal static class BranchRules
{
    internal const int HitsToSplit = 3;

    internal static ScatterResult OnHit(int remaining, bool survived, bool attack)
    {
        if (!survived || !attack || remaining <= 0) return ScatterResult.Ignore;
        return remaining == 1 ? ScatterResult.Split : ScatterResult.Count;
    }
}

internal struct GrowthProgress
{
    internal const int Limit = 3;
    private bool _interrupted;

    internal void Interrupt() => _interrupted = true;

    internal bool TryGrow(int remaining)
    {
        bool grow = remaining > 0 && !_interrupted;
        _interrupted = false;
        return grow;
    }
}
