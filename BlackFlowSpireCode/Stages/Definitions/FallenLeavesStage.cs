using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class FallenLeavesStage : SpecialStageDefinition
{
    public override string Id => "FALLEN_LEAVES";
    public override SpecialStageKind Kind => SpecialStageKind.Stronghold;
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new FallenLeavesVersion();
}

internal sealed class FallenLeavesVersion() : BlackFlowSpireForestStageVersion("FALLEN_LEAVES", false)
{
    public override string Id => "ro6_t_11";

    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("SARKAZ_HEXER")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        [
            new([Enemy("CARRION_APOSTLE")], EarliestRound: 2, WaitForClear: false, Signal: "WITHERED_BRANCH", AdvanceOnClear: true)
        ];

    public override IReadOnlyList<BlackFlowSpireBattleDeviceSlot> BuildDevices(ulong seed) =>
        [new("WITHERED_BRANCH", 1, 1, 2)];
}
