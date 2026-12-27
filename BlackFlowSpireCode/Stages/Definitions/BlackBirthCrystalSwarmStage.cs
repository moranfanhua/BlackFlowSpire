using BlackFlowSpire.Abstract.Stages;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class BlackBirthCrystalSwarmStage : SpecialStageDefinition
{
    public override string Id => "BLACK_BIRTH_CRYSTAL_SWARM";
    public override SpecialStageKind Kind => SpecialStageKind.Incident;
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new CrystalSwarmVersion(blackBirth: true);
}
