using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class WaterSagesStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "WATER_SAGES";
    public override string Region => "RO6_1";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new WaterSagesVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new WaterSagesVersion(true);
}

internal sealed class WaterSagesVersion(bool emergency) : BlackFlowSpireForestStageVersion("WATER_SAGES", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("WATER_SAGE"), Enemy(IsEmergency ? "MORTAR_LEADER" : "MORTAR_GUNNER")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        [new([Enemy("WATER_SAGE")])];
}
