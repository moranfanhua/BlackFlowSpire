using BlackFlowSpire.Abstract.Stages;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class BlackBirthRevelryStage : SpecialStageDefinition
{
    public override string Id => "BLACK_BIRTH_REVELRY";
    public override SpecialStageKind Kind => SpecialStageKind.Incident;
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new RevelryVersion(blackBirth: true);
}
