using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class FutureSightStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "FUTURE_SIGHT";
    public override string Region => "RO6_4";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new FutureSightVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new FutureSightVersion(true);
}

internal sealed class FutureSightVersion(bool emergency) : BlackFlowSpireForestStageVersion("FUTURE_SIGHT", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [Enemy("SPICY_COLA"), Enemy("TOASTED_ROTOR")]
            : [Enemy("SPICY_COLA"), Enemy("WIND_HUNTER")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        IsEmergency
            ? [new([Enemy("JAM_TOASTER"), Enemy("AIR_AMBULANCE")], WaitForClear: true)]
            : [new([Enemy("JAM_TOASTER")], EarliestRound: 3, WaitForClear: false, AdvanceOnClear: true)];
}
