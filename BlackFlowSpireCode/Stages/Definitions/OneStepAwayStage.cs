using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class OneStepAwayStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "ONE_STEP_AWAY";
    public override string Region => "RO6_5";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new OneStepAwayVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new OneStepAwayVersion(true);
}

internal sealed class OneStepAwayVersion(bool emergency) : BlackFlowSpireForestStageVersion("ONE_STEP_AWAY", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [Enemy("WANDERING_DEADWOOD"), Enemy("ASH_ARTWORK")]
            : [Enemy("CABBAGE_GRASS"), Enemy("ASH_ARTWORK")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        IsEmergency
            ? [new([Enemy("TREE_WALL")], EarliestRound: 2, WaitForClear: false, AdvanceOnClear: true, MaxActiveMainEnemies: 3),
                new([Enemy("CABBAGE_GRASS")], EarliestRound: 4, WaitForClear: false, AdvanceOnClear: true, MaxActiveMainEnemies: 3)]
            : [new([Enemy("TREE_WALL")], EarliestRound: 3, WaitForClear: false, AdvanceOnClear: true)];
}
