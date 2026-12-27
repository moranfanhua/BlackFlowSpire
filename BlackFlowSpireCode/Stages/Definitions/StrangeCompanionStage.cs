using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class StrangeCompanionStage : SpecialStageDefinition
{
    public override string Id => "STRANGE_COMPANION";
    public override SpecialStageKind Kind => SpecialStageKind.Incident;
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new StrangeCompanionVersion();
}

internal sealed class StrangeCompanionVersion() : BlackFlowSpireForestStageVersion("STRANGE_COMPANION", false)
{
    public override string Id => "ro6_t_1";

    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("FARMED_SLUG"), Enemy("SNIPER_INFANTRY"), Enemy("WEEPING_THIEF")];
}
