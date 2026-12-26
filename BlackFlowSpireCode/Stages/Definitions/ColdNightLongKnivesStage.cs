using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class ColdNightLongKnivesStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "COLD_NIGHT_LONG_KNIVES";
    public override string Region => "RO6_4";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new ColdNightLongKnivesVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new ColdNightLongKnivesVersion(true);
}

internal sealed class ColdNightLongKnivesVersion(bool emergency) : BlackFlowSpireForestStageVersion("COLD_NIGHT_LONG_KNIVES", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [Enemy("YUE_CHANGCHEN"), Enemy("FROST_EDGE"), Enemy("ICEFIELD_WARDEN")]
            : [Enemy("BEACH_BUGGY"), Enemy("FROST_EDGE")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        IsEmergency
            ? [new([Enemy("YETI_ICEBREAKER"), Enemy("EARTHSHAKER"), Enemy("ICEFIELD_WARDEN")], WaitForClear: true)]
            : [new([Enemy("ICEFIELD_WARDEN")], EarliestRound: 3, WaitForClear: false, AdvanceOnClear: true)];
}
