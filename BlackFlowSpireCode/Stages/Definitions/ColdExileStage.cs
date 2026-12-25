using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class ColdExileStage : BlackFlowSpireHuntStageDefinition
{
    public override string Id => "COLD_EXILE";
    public override string Region => "RO6_3";
    public override BlackFlowSpireStageVersionDefinition Hunt { get; } = new ColdExileVersion();
}

internal sealed class ColdExileVersion() : BlackFlowSpireForestStageVersion("COLD_EXILE", false)
{
    private static bool HasGuard(ulong seed) => (seed & 1) != 0;

    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        HasGuard(seed)
            ? [Enemy("HERETIC_ELBERT"), Enemy("ICEFIELD_GUARD")]
            : [Enemy("HERETIC_ELBERT"), Enemy("FROST_SLUG"), Enemy("YETI_CASTER")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed)
    {
        var reinforcement = !HasGuard(seed) ? "YETI_SQUAD"
            : (seed & 2) == 0 ? "ICEFIELD_BERSERKER" : "BLACKHORN_LULU";
        return [
            new([Enemy(reinforcement)], EarliestRound: 3, WaitForClear: false,
                WhileAlive: Enemy("HERETIC_ELBERT").MonsterId)
        ];
    }
}
