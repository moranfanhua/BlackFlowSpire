using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class DryBranchStage : SpecialStageDefinition
{
    public override string Id => "DRY_BRANCH";
    public override SpecialStageKind Kind => SpecialStageKind.Stronghold;
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new DryBranchVersion();
}

internal sealed class DryBranchVersion() : BlackFlowSpireForestStageVersion("DRY_BRANCH", false)
{
    public override string Id => "ro6_t_10";

    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("SARKAZ_GRUDGEBEARER")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        [
            new([Enemy("CARRION_APOSTLE")], EarliestRound: 2, WaitForClear: false, Signal: "WITHERED_BRANCH", AdvanceOnClear: true)
        ];

    public override IReadOnlyList<BlackFlowSpireBattleDeviceSlot> BuildDevices(ulong seed) =>
        [new("WITHERED_BRANCH", 1, 1, 2)];
}
