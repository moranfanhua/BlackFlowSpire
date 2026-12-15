using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class ForgottenTimeStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "FORGOTTEN_TIME";
    public override string Region => "RO6_1";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new ForgottenTimeVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new ForgottenTimeVersion(true);
}

internal sealed class ForgottenTimeVersion(bool emergency) : BlackFlowSpireForestStageVersion("FORGOTTEN_TIME", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("TIACAUH_WARRIOR"), Enemy(IsEmergency ? "LIGHTNING_NINJA" : "TIACAUH_BRAVE")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        IsEmergency
            ? [
                new([Enemy("TIACAUH_BRAVE")], EarliestRound: 2, WaitForClear: false),
                new([Enemy("LIGHTNING_NINJA")], EarliestRound: 4, WaitForClear: false, AdvanceOnClear: true)
            ]
            : [new([Enemy("LIGHTNING_NINJA")], EarliestRound: 3, WaitForClear: false, AdvanceAfterFirstDeath: true)];
}
