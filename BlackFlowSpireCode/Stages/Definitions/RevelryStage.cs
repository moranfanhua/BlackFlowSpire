using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class RevelryStage : BlackFlowSpireHuntStageDefinition
{
    public override string Id => "REVELRY";
    public override string Region => "RO6_4";
    public override BlackFlowSpireStageVersionDefinition Hunt { get; } = new RevelryVersion();
}

internal sealed class RevelryVersion(bool blackBirth = false) : BlackFlowSpireForestStageVersion("REVELRY", false)
{
    public override string Id => blackBirth ? "ro6_t_13" : "ro6_c_5";

    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("DOLLY"), Enemy("HOT_SPRING_TROUBLEMAKER"), Enemy("SPRING_DRIFTER"), Enemy("GOOD_FRIEND")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        [
            new([Enemy("STREET_ASTROLOGER"), Enemy("STREET_AVIATOR")], EarliestRound: 3, WaitForClear: false, AdvanceOnClear: true, MaxActiveMainEnemies: 3)
        ];

    public override IReadOnlyList<BlackFlowSpireBattleDeviceSlot> BuildDevices(ulong seed) =>
        [new("STEAM_BOTTLE", 1, 1, 0)];
}
