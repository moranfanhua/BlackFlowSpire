using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class EqualTreatmentStage : BlackFlowSpireHuntStageDefinition
{
    public override string Id => "EQUAL_TREATMENT";
    public override string Region => "RO6_2";
    public override BlackFlowSpireStageVersionDefinition Hunt { get; } = new EqualTreatmentVersion();
}

internal sealed class EqualTreatmentVersion() : BlackFlowSpireForestStageVersion("EQUAL_TREATMENT", emergency: false)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("EARTHSHAKER"), .. DisguisedPair("FRENZIED_BEAST", seed)];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        [new([Enemy("WATER_SAGE")], EarliestRound: 3, WaitForClear: false)];
}
