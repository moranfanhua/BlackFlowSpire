using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class WoollyFriendsStage : BlackFlowSpireHuntStageDefinition
{
    public override string Id => "WOOLLY_FRIENDS";
    public override string Region => "RO6_2";
    public override BlackFlowSpireStageVersionDefinition Hunt { get; } = new WoollyFriendsVersion();
}

internal sealed class WoollyFriendsVersion() : BlackFlowSpireForestStageVersion("WOOLLY_FRIENDS", emergency: false)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("HORNBEAST"), Enemy("HORNBEAST"), Enemy("HORNBEAST"), Enemy("HOT_SPRING_TROUBLEMAKER")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        [new([Enemy("HOT_SPRING_TROUBLEMAKER")], EarliestRound: 3, WaitForClear: false, AdvanceOnClear: true)];
}
