using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class OpportunisticRaidStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "OPPORTUNISTIC_RAID";
    public override string Region => "RO6_3";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new OpportunisticRaidVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new OpportunisticRaidVersion(true);
}

internal sealed class OpportunisticRaidVersion(bool emergency) : BlackFlowSpireForestStageVersion("OPPORTUNISTIC_RAID", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [Enemy("GANG_THUG"), Enemy("GANG_AXEMAN"), Disguise("GANG_SHOOTER")]
            : [Enemy("GANG_THUG"), Enemy("GANG_AXEMAN")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        [new([Enemy("WIND_HUNTER")], EarliestRound: 3, WaitForClear: false, AdvanceOnClear: true)];
}
