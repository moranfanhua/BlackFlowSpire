using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class ForcedSaleStage : SpecialStageDefinition
{
    public override string Id => "FORCED_SALE";
    public override SpecialStageKind Kind => SpecialStageKind.Roamer;
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new ForcedSaleVersion();
}

internal sealed class ForcedSaleVersion() : BlackFlowSpireForestStageVersion("FORCED_SALE", false)
{
    public override string Id => "ro6_t_8";

    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("REPAIR_ASSISTANT"), Enemy("MEAL_TERMINAL")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        [
            new([Enemy("FREIGHT_HELPER")], EarliestRound: 2, WaitForClear: false, AdvanceOnClear: true)
        ];
}
