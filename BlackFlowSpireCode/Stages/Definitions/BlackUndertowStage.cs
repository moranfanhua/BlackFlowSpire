using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class BlackUndertowStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "BLACK_UNDERTOW";
    public override string Region => "RO6_3";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new BlackUndertowVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new BlackUndertowVersion(true);
}

internal sealed class BlackUndertowVersion(bool emergency) : BlackFlowSpireForestStageVersion("BLACK_UNDERTOW", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [Enemy("SPECIAL_AGENT"), Disguise("SPECIAL_AGENT"), Enemy("HEAVY_CROSSBOW_HUNTER_VARIANT")]
            : [Enemy("SPECIAL_AGENT"), Enemy("HEAVY_CROSSBOW_HUNTER")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        [new([Enemy("SLUMBER_COMPANION")], EarliestRound: 3, WaitForClear: false, AdvanceOnClear: true)];
}
