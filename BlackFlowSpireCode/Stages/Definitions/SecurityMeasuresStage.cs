using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class SecurityMeasuresStage : SpecialStageDefinition
{
    public override string Id => "SECURITY_MEASURES";
    public override SpecialStageKind Kind => SpecialStageKind.Incident;
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new SecurityMeasuresVersion();
}

internal sealed class SecurityMeasuresVersion() : BlackFlowSpireForestStageVersion("SECURITY_MEASURES", false)
{
    public override string Id => "ro6_t_2";

    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("BEACH_BUGGY"), .. DisguisedPair("SHIELDED_CUB", seed)];
}
