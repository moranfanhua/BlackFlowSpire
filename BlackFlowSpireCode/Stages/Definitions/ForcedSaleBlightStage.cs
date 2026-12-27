using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class ForcedSaleBlightStage : SpecialStageDefinition
{
    public override string Id => "FORCED_SALE_BLIGHT";
    public override SpecialStageKind Kind => SpecialStageKind.Roamer;
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new ForcedSaleBlightVersion();
}

internal sealed class ForcedSaleBlightVersion() : BlackFlowSpireForestStageVersion("FORCED_SALE_BLIGHT", false)
{
    public override string Id => "ro6_t_8_c";

    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("BLIGHTED_GUARD"), Enemy("BLIGHTED_FANG"), Disguise("EARTHSHAKER")];
}
