using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class ForcedSaleReefStage : SpecialStageDefinition
{
    public override string Id => "FORCED_SALE_REEF";
    public override SpecialStageKind Kind => SpecialStageKind.Roamer;
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new ForcedSaleReefVersion();
}

internal sealed class ForcedSaleReefVersion() : BlackFlowSpireForestStageVersion("FORCED_SALE_REEF", false)
{
    public override string Id => "ro6_t_8_b";

    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("SHELLSEA_RUNNER"), Enemy("DEEPSEA_SLIDER")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        [
            new([Enemy("SACSEA_CRAWLER"), Enemy("FIRSTSEA_PIERCER")], EarliestRound: 2, WaitForClear: false, AdvanceOnClear: true)
        ];
}
