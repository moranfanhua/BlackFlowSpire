using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class ConvergenceCaravanStage : SpecialStageDefinition
{
    public override string Id => "CONVERGENCE_CARAVAN";
    public override SpecialStageKind Kind => SpecialStageKind.Roamer;
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new ConvergenceCaravanVersion();
}

internal sealed class ConvergenceCaravanVersion() : BlackFlowSpireForestStageVersion("CONVERGENCE_CARAVAN", false)
{
    public override string Id => "ro6_t_9_c";

    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("ILION_PACK_BEAST"), Enemy("CARRION_STALKER"), Enemy("TRANSLATION_BASE_ALPHA")];
}
