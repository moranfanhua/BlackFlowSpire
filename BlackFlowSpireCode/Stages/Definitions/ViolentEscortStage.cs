using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class ViolentEscortStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "VIOLENT_ESCORT";
    public override string Region => "RO6_4";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new ViolentEscortVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new ViolentEscortVersion(true);
}

internal sealed class ViolentEscortVersion(bool emergency) : BlackFlowSpireForestStageVersion("VIOLENT_ESCORT", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [Enemy("TRIMOUNTS_CITY_GUARD"), Enemy("ARCLIGHT_MIRROR_GUARD")]
            : [Enemy("RHINE_LAB_DEFENSE_MEMBER"), Enemy("ARCLIGHT_VANGUARD")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        IsEmergency
            ? [new([Enemy("RHINE_LAB_DEFENSE_MEMBER"), Enemy("MASS_PRODUCED_ROADROLLER")], WaitForClear: true)]
            : [new([Enemy("TRIMOUNTS_CITY_GUARD")], EarliestRound: 3, WaitForClear: false, AdvanceOnClear: true)];
}
