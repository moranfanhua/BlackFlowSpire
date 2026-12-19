using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class NorthernHuntingGroundStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "NORTHERN_HUNTING_GROUND";
    public override string Region => "RO6_2";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new NorthernHuntingGroundVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new NorthernHuntingGroundVersion(true);
}

internal sealed class NorthernHuntingGroundVersion(bool emergency) : BlackFlowSpireForestStageVersion("NORTHERN_HUNTING_GROUND", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [Enemy("URSUS_BEAST"), Enemy("HETEROGENEOUS_SLUG"), Enemy("WATER_SAGE")]
            : [Enemy("URSUS_BEAST"), Enemy("HETEROGENEOUS_SLUG")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        IsEmergency
            ? [
                new([Enemy("URSUS_BEAST")], EarliestRound: 2, WaitForClear: false),
                new([Enemy("WATER_SAGE"), Enemy("HETEROGENEOUS_SLUG")], EarliestRound: 4, WaitForClear: false, AdvanceOnClear: true)
            ]
            : [
                new([Enemy("WATER_SAGE")], EarliestRound: 2, WaitForClear: false),
                new([Enemy("URSUS_BEAST")], EarliestRound: 4, WaitForClear: false, AdvanceOnClear: true)
            ];
}
