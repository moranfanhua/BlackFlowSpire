using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class BranchTrapStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "BRANCH_TRAP";
    public override string Region => "RO6_2";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new BranchTrapVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new BranchTrapVersion(true);
}

internal sealed class BranchTrapVersion(bool emergency) : BlackFlowSpireForestStageVersion("BRANCH_TRAP", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [Enemy("ROAMING_LEAF"), Enemy("SWADDLING"), Enemy("CABBAGE_SEED")]
            : [Enemy("ROAMING_LEAF"), Enemy("SWADDLING")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        IsEmergency
            ? [
                new([Enemy("SCORCH_VINE")], EarliestRound: 2, WaitForClear: false),
                new([Enemy("WIND_HUNTER"), Enemy("CABBAGE_SEED")])
            ]
            : [new([Enemy("WIND_HUNTER"), Enemy("CABBAGE_SEED")], EarliestRound: 3, WaitForClear: false, AdvanceOnClear: true)];
}
