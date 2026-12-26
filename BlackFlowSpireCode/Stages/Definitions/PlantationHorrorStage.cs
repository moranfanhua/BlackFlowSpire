using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class PlantationHorrorStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "PLANTATION_HORROR";
    public override string Region => "RO6_4";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new PlantationHorrorVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new PlantationHorrorVersion(true);
}

internal sealed class PlantationHorrorVersion(bool emergency) : BlackFlowSpireForestStageVersion("PLANTATION_HORROR", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [Enemy("SCORCH_CORE"), Enemy("CABBAGE_GRASS"), Enemy("CABBAGE_GRASS")]
            : [Enemy("CABBAGE_GRASS"), Enemy("SCORCH_CORE")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        IsEmergency
            ? [new([Enemy("ASH_CONSTRUCT"), Enemy("ASH_CONSTRUCT")], EarliestRound: 2, WaitForClear: false, AdvanceOnClear: true)]
            : [new([Enemy("WANDERING_DEADWOOD")], EarliestRound: 3, WaitForClear: false, AdvanceOnClear: true)];
}
