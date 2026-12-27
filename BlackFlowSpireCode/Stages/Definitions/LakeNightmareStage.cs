using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class LakeNightmareStage : SpecialStageDefinition
{
    public override string Id => "LAKE_NIGHTMARE";
    public override SpecialStageKind Kind => SpecialStageKind.Incident;
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new LakeNightmareVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new LakeNightmareVersion(true);
}

internal sealed class LakeNightmareVersion(bool emergency) : BlackFlowSpireForestStageVersion("LAKE_NIGHTMARE", emergency)
{
    public override string Id => IsEmergency ? "ro6_e_t_5" : "ro6_t_5";

    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency ? [Enemy("FIRE_DANCER"), Enemy("FIRE_STAR")] : [Enemy("FIRE_DANCER"), Enemy("FIRE_DANCER")];

    public override IReadOnlyList<BlackFlowSpireBattleDeviceSlot> BuildDevices(ulong seed) =>
        [new("LAKE_SENSOR", 1, 1, 0)];
}
