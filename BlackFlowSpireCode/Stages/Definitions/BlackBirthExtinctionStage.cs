using BlackFlowSpire.Abstract.Stages;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class BlackBirthExtinctionStage : SpecialStageDefinition
{
    public override string Id => "BLACK_BIRTH_EXTINCTION";
    public override SpecialStageKind Kind => SpecialStageKind.Incident;
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new ExtinctionVersion(blackBirth: true);
}
