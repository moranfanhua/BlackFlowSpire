using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class ConvergenceStage : SpecialStageDefinition
{
    public override string Id => "CONVERGENCE";
    public override SpecialStageKind Kind => SpecialStageKind.Roamer;
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new ConvergenceVersion();
}

internal sealed class ConvergenceVersion() : BlackFlowSpireForestStageVersion("CONVERGENCE", false)
{
    public override string Id => "ro6_t_9";

    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("IRIDESCENT_GATHERER"), Enemy("IRIDESCENT_PREDATOR")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        [
            new([Enemy("IRIDESCENT_SPAWN")], EarliestRound: 2, WaitForClear: false, AdvanceOnClear: true)
        ];
}
