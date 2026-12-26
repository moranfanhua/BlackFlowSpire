using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class JungleLawStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "JUNGLE_LAW";
    public override string Region => "RO6_5";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new JungleLawVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new JungleLawVersion(true);
}

internal sealed class JungleLawVersion(bool emergency) : BlackFlowSpireForestStageVersion("JUNGLE_LAW", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [Enemy("FIELD_MOUSE_WARRIOR"), Enemy("RAGING_BOAR")]
            : [Enemy("FIELD_MOUSE"), Enemy("FIERCE_BOAR")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        IsEmergency
            ? [new([Enemy("STONE_CROWN"), Enemy("URSUS_WAR_CASTER")])]
            : [new([Enemy("URSUS_WAR_CASTER")], EarliestRound: 3, WaitForClear: false, AdvanceOnClear: true),
                new([Enemy("FIELD_MOUSE_WARRIOR")])];
}
