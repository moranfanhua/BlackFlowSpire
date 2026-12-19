using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class WoodyCornStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "WOODY_CORN";
    public override string Region => "RO6_2";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new WoodyCornVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new WoodyCornVersion(true);
}

internal sealed class WoodyCornVersion(bool emergency) : BlackFlowSpireForestStageVersion("WOODY_CORN", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [Enemy("TREE_SHIELD"), Enemy("WATER_SAGE"), .. DisguisedPair("FOREST_GHOST", seed)]
            : [Enemy("TREE_SHIELD"), Enemy("WATER_SAGE"), Disguise("FOREST_GHOST")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        IsEmergency
            ? [new([.. DisguisedPair("INFUSED_PUPPET", seed >> 1)])]
            : [new([Enemy("INFUSED_PUPPET")], EarliestRound: 3, WaitForClear: false, AdvanceOnClear: true)];
}
