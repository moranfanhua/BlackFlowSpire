using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Combat;

internal sealed class FirstAttackInjuries
{
    private readonly Dictionary<ulong, int> _turns = [];

    internal InjuryKind? TryRoll(BlackFlowSpireMap map, int step, ulong player, int turn)
    {
        if (_turns.TryGetValue(player, out var previous) && previous >= turn) return null;
        _turns[player] = turn;
        var rng = new StableRandom(map.Seed, map.ActIndex,
            FormattableString.Invariant($"squads/14/injury/v1/{map.PositionNodeId}/{step}/{player}/{turn}"));
        var kinds = Enum.GetValues<InjuryKind>();
        return kinds[rng.Next(kinds.Length)];
    }
}

internal static class ElementalInjuryRules
{
    internal static (int Turns, int BlockLost, int Vulnerable, int Frail) Erosion(bool enemy, int block) =>
        enemy ? (2, block, 2, 0) : (1, 0, 0, 2);


    internal static (int Turns, int Weak, int TickDamage) Necrosis(bool enemy) =>
        enemy ? (2, 2, 3) : (1, 0, 0);


    internal static string? NervousResumeMove(bool boss, bool canTransition, string? moveId, bool registered) =>
        !boss && canTransition && registered && !string.IsNullOrEmpty(moveId) ? moveId : null;


    internal static bool IsBossTarget(EnemyRank? rank, bool primaryInBossRoom) =>
        rank.HasValue ? rank == EnemyRank.Boss : primaryInBossRoom;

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
