using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class SurvivalHabitsStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "SURVIVAL_HABITS";
    public override string Region => "RO6_3";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new SurvivalHabitsVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new SurvivalHabitsVersion(true);
}

internal sealed class SurvivalHabitsVersion(bool emergency) : BlackFlowSpireForestStageVersion("SURVIVAL_HABITS", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [Enemy("STONE_CROWN"), .. DisguisedPair("RAGING_BOAR", seed)]
            : [Enemy("STONE_CROWN"), Enemy("RAGING_HORNBEAST")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        [new([Enemy(IsEmergency ? "RAGING_HORNBEAST" : "RAGING_BOAR")],
            EarliestRound: 3, WaitForClear: false, AdvanceOnClear: true)];
}
