using BlackFlowSpire.Map.Generation;

namespace BlackFlowSpire.Combat;

public enum BlackFlowSpireEnemyTargetRule
{
    RandomPlayer,
    LowestHealthPlayer,
    RandomAlly,
    LowestHealthAlly
}

internal static class EnemyTargeting
{
    internal static bool IncludesSummons(BlackFlowSpireEnemyTargetRule rule) =>
        rule is BlackFlowSpireEnemyTargetRule.RandomAlly or BlackFlowSpireEnemyTargetRule.LowestHealthAlly;

    internal static uint? Select(IEnumerable<(uint Id, int Health)> candidates, BlackFlowSpireEnemyTargetRule rule,
        StableRandom random)
    {
        var ordered = candidates.Where(candidate => candidate.Health > 0).OrderBy(candidate => candidate.Id).ToArray();
        if (ordered.Length == 0) return null;
        return rule is BlackFlowSpireEnemyTargetRule.LowestHealthPlayer or BlackFlowSpireEnemyTargetRule.LowestHealthAlly
            ? ordered.MinBy(candidate => candidate.Health).Id : ordered[random.Next(ordered.Length)].Id;
    }

    internal static uint? HighestHealthBySeat(IEnumerable<(uint Id, int Health)> seats)
    {
        uint? target = null;
        int highest = 0;
        foreach (var (id, health) in seats)
        {
            if (health <= highest) continue;
            highest = health;
            target = id;
        }
        return target;
    }

    internal static uint[] SelectDistinct(IEnumerable<uint> candidates, int count, StableRandom random)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
        var ids = candidates.Distinct().Order().ToArray();
        int take = Math.Min(count, ids.Length);
        for (int i = 0; i < take; i++)
        {
            int selected = i + random.Next(ids.Length - i);
            (ids[i], ids[selected]) = (ids[selected], ids[i]);
        }
        return ids[..take];
    }

    internal static (uint? Left, uint? Right) AdjacentPlayerSeats(IReadOnlyList<uint?> seats, uint targetId)
    {
        for (var index = 0; index < seats.Count; index++)
        {
            if (seats[index] != targetId) continue;
            return (index > 0 ? seats[index - 1] : null, index + 1 < seats.Count ? seats[index + 1] : null);
        }
        return (null, null);
    }
}
