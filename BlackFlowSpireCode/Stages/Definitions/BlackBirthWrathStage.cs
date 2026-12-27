using BlackFlowSpire.Abstract.Stages;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class BlackBirthWrathStage : SpecialStageDefinition
{
    public override string Id => "BLACK_BIRTH_WRATH";
    public override SpecialStageKind Kind => SpecialStageKind.Incident;
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new WrathVersion(blackBirth: true);
}
