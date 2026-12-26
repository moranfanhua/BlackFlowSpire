using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class MaterialDesiresStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "MATERIAL_DESIRES";
    public override string Region => "RO6_5";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new MaterialDesiresVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new MaterialDesiresVersion(true);
}

internal sealed class MaterialDesiresVersion(bool emergency) : BlackFlowSpireForestStageVersion("MATERIAL_DESIRES", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [Enemy("SANKTA_EYE"), Enemy("SANKTA_FIN"), Enemy("SAINT_STATUE")]
            : [Enemy("SANKTA_EYE"), Enemy("SANKTA_FIN")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        IsEmergency
            ? [new([Enemy("MATERIAL_ANTAGONIST"), Enemy("SWAMP_SEARCHLIGHT")])]
            : [new([Enemy("SANKTA_CLAW"), Enemy("SANKTA_WING")])];
}
