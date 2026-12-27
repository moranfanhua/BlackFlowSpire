using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class CrystalSwarmStage : BlackFlowSpireHuntStageDefinition
{
    public override string Id => "CRYSTAL_SWARM";
    public override string Region => "RO6_4";
    public override BlackFlowSpireStageVersionDefinition Hunt { get; } = new CrystalSwarmVersion();
}

internal sealed class CrystalSwarmVersion(bool blackBirth = false) : BlackFlowSpireForestStageVersion("CRYSTAL_SWARM", false)
{
    public override string Id => blackBirth ? "ro6_t_16" : "ro6_c_9";

    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("CRYSTAL_SCORPION"), Enemy("CRYSTAL_BEETLE"), Enemy("SARKAZ_SENTINEL_LEADER")];
}
