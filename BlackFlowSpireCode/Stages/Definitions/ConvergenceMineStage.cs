using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class ConvergenceMineStage : SpecialStageDefinition
{
    public override string Id => "CONVERGENCE_MINE";
    public override SpecialStageKind Kind => SpecialStageKind.Roamer;
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new ConvergenceMineVersion();
}

internal sealed class ConvergenceMineVersion() : BlackFlowSpireForestStageVersion("CONVERGENCE_MINE", false)
{
    public override string Id => "ro6_t_9_b";

    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("SANCTUM_CARETAKER"), Enemy("HETEROGENEOUS_SLUG_ALPHA"), Enemy("GUERRILLA_MINER")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        [
            new([Enemy("ELITE_PATHFINDER_CASTER")], EarliestRound: 2, WaitForClear: false, AdvanceOnClear: true)
        ];
}
