using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class PathbreakingStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "PATHBREAKING";
    public override string Region => "RO6_3";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new PathbreakingVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new PathbreakingVersion(true);
}

internal sealed class PathbreakingVersion(bool emergency) : BlackFlowSpireForestStageVersion("PATHBREAKING", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("URSUS_BEAST"), Enemy(IsEmergency ? "DEMOLITIONIST" : "URSUS_RAIDER")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        [new([Enemy(IsEmergency ? "IMPERIAL_STRIKER" : "DEMOLITIONIST")],
            EarliestRound: IsEmergency ? 2 : 3, WaitForClear: false, AdvanceOnClear: true)];
}
