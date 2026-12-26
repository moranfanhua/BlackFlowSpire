using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class TakingSidesStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "TAKING_SIDES";
    public override string Region => "RO6_4";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new TakingSidesVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new TakingSidesVersion(true);
}

internal sealed class TakingSidesVersion(bool emergency) : BlackFlowSpireForestStageVersion("TAKING_SIDES", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [Enemy("IMPERIAL_ARTILLERY_HERALD"), Enemy("VICIOUS_BEAST")]
            : [Enemy("VICIOUS_BEAST"), Enemy("STREET_PILOT")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        IsEmergency
            ? [new([Enemy("STREET_PILOT")], EarliestRound: 3, WaitForClear: false, AdvanceOnClear: true)]
            : [new([Enemy("IMPERIAL_ARTILLERY_HERALD")], WaitForClear: true)];
}
