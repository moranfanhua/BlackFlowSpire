using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class NoMansLandStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "NO_MANS_LAND";
    public override string Region => "RO6_2";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new NoMansLandVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new NoMansLandVersion(true);
}

internal sealed class NoMansLandVersion(bool emergency) : BlackFlowSpireForestStageVersion("NO_MANS_LAND", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [.. DisguisedPair("RAMPAGING_FLOWER", seed), Enemy("TIACAUH_SPEAR_THROWER")]
            : [.. DisguisedPair("RAMPAGING_FLOWER", seed)];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        IsEmergency
            ? [new([Disguise("RAMPAGING_FLOWER"), Enemy("TIACAUH_DESTROYER")], EarliestRound: 3, WaitForClear: false, AdvanceOnClear: true)]
            : [
                new([Enemy("TIACAUH_WARRIOR")], EarliestRound: 2, WaitForClear: false),
                new([Enemy("TIACAUH_SPEAR_THROWER")], EarliestRound: 4, WaitForClear: false, AdvanceOnClear: true)
            ];
}
