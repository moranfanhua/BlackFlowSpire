using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class ImpatientStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "IMPATIENT";
    public override string Region => "RO6_1";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new ImpatientVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new ImpatientVersion(true);
}

internal sealed class ImpatientVersion(bool emergency) : BlackFlowSpireForestStageVersion("IMPATIENT", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [
            Enemy(IsEmergency ? "MEAL_TERMINAL" : "TRANSLATION_BASE_ALPHA"),
            Enemy("TRANSLATION_BASE_ALPHA"),
            Enemy("REPAIR_ASSISTANT")
        ];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        [new([Enemy(IsEmergency ? "TRANSLATION_BASE_ALPHA" : "REPAIR_ASSISTANT")],
            EarliestRound: 3, WaitForClear: false)];
}
