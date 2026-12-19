using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class BugArcadeStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "BUG_ARCADE";
    public override string Region => "RO6_2";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new BugArcadeVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new BugArcadeVersion(true);
}

internal sealed class BugArcadeVersion(bool emergency) : BlackFlowSpireForestStageVersion("BUG_ARCADE", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [Enemy("BLACKWATER_SLUG_ALPHA"), Enemy("RADIANT_SLUG"), Enemy("STRESS_RELIEF_HELPER")]
            : [Enemy("BLACKWATER_SLUG"), Enemy("BLACKWATER_SLUG"), Enemy("VOLATILE_SLUG")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        IsEmergency
            ? [
                new([Enemy("VOLATILE_SLUG")], EarliestRound: 2, WaitForClear: false),
                new([Enemy("FROST_SLUG_ALPHA"), Enemy("VOLATILE_SLUG")], EarliestRound: 4, WaitForClear: false, AdvanceOnClear: true)
            ]
            : [new([Enemy("BLACKWATER_SLUG_ALPHA"), Enemy("FROST_SLUG")], EarliestRound: 3, WaitForClear: false, AdvanceOnClear: true)];
}
