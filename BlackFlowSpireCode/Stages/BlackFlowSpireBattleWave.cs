using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages;

/// <summary>A group of reinforcements in authored spawn order.</summary>
public sealed record BlackFlowSpireBattleWave(
    IReadOnlyList<BlackFlowSpireEnemySlot> Enemies, int EarliestRound = 0, bool WaitForClear = true, string? Signal = null,
    bool AdvanceAfterFirstDeath = false, bool AdvanceOnClear = false, string? RepeatOnGauge = null, int? MaxActiveMainEnemies = null,
    bool WaitOnArrival = false, bool UniqueActive = false)
{
    internal bool IsReady(int round, bool battlefieldClear, IReadOnlySet<string> signals, int? firstDeathRound = null) =>
        AdvanceOnClear && battlefieldClear
        || (round >= EarliestRound || AdvanceAfterFirstDeath && firstDeathRound < round)
        && (!WaitForClear || battlefieldClear) && (Signal == null || signals.Contains(Signal));

    internal bool CanQueue(string id, IEnumerable<string> living, IEnumerable<string> pending) =>
        !UniqueActive || (!living.Contains(id, StringComparer.Ordinal) && !pending.Contains(id, StringComparer.Ordinal));

    internal void Validate()
    {
        if (UniqueActive && RepeatOnGauge == null)
            throw new InvalidDataException("UniqueActive requires a gauge reinforcement.");
        if (RepeatOnGauge != null && (string.IsNullOrWhiteSpace(RepeatOnGauge) || WaitForClear ||
            EarliestRound != 0 || Signal != null || AdvanceAfterFirstDeath || AdvanceOnClear || MaxActiveMainEnemies != null || WaitOnArrival))
            throw new InvalidDataException("Gauge reinforcements cannot have scheduled wave conditions.");
        if (MaxActiveMainEnemies is <= 0 || EarliestRound < 0 || (Signal != null && string.IsNullOrWhiteSpace(Signal)) || Enemies == null || Enemies.Count == 0
            || Enemies.Any(enemy => enemy == null || string.IsNullOrWhiteSpace(enemy.MonsterId)
                || (enemy.Slot != null && string.IsNullOrWhiteSpace(enemy.Slot))))
            throw new InvalidDataException("Invalid stage reinforcement wave.");
        var namedSlots = Enemies.Select(enemy => enemy.Slot).OfType<string>().ToArray();
        if (namedSlots.Distinct(StringComparer.Ordinal).Count() != namedSlots.Length)
            throw new InvalidDataException("A reinforcement wave cannot spawn two enemies in the same named slot.");
    }

    internal BlackFlowSpireBattleWave Copy() => this with { Enemies = Array.AsReadOnly(Enemies.ToArray()) };

    internal IReadOnlyList<BlackFlowSpireEnemySlot>? PlaceInSlots(IReadOnlyList<string> slots, IEnumerable<string> occupiedSlots)
    {
        var occupied = occupiedSlots.ToHashSet(StringComparer.Ordinal);
        var reserved = Enemies.Select(enemy => enemy.Slot).OfType<string>().ToHashSet(StringComparer.Ordinal);
        if (reserved.Overlaps(occupied)) return null;
        var free = slots.Where(slot => !occupied.Contains(slot) && !reserved.Contains(slot)).ToArray();
        if (free.Length < Enemies.Count - reserved.Count) return null;
        var next = 0;
        return Enemies.Select(enemy => enemy.Slot == null ? enemy with { Slot = free[next++] } : enemy).ToArray();
    }
}
