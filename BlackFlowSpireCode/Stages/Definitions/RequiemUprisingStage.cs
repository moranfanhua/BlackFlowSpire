using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class RequiemUprisingStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "REQUIEM_UPRISING";
    public override string Region => "RO6_4";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new RequiemUprisingVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new RequiemUprisingVersion(true);
}

internal sealed class RequiemUprisingVersion(bool emergency) : BlackFlowSpireForestStageVersion("REQUIEM_UPRISING", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [Enemy("DUBLINN_GUARD_ELITE"), Enemy("DUBLINN_SHADOWBLADE_ELITE")]
            : [Enemy("FROST_DRONE"), Enemy("STRONG_LIQUOR_ASSISTANT")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        IsEmergency
            ? [new([Enemy("FROST_DRONE"), Enemy("SARKAZ_LANCER_LEADER"), Disguise("SARKAZ_LANCER")], WaitForClear: true)]
            : [new([Enemy("SARKAZ_LANCER_LEADER"), Disguise("SARKAZ_LANCER")], WaitForClear: true)];
}
