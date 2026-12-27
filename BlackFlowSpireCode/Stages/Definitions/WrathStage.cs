using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class WrathStage : BlackFlowSpireHuntStageDefinition
{
    public override string Id => "WRATH";
    public override string Region => "RO6_4";
    public override BlackFlowSpireStageVersionDefinition Hunt { get; } = new WrathVersion();
}

internal sealed class WrathVersion(bool blackBirth = false) : BlackFlowSpireForestStageVersion("WRATH", false)
{
    public override string Id => blackBirth ? "ro6_t_14" : "ro6_c_6";
    public override IReadOnlyList<string> Gauges => ["BLOOD_DEBT"];

    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("ZAARO"), Enemy("LEAD_DANCER"), Enemy("ELITE_FAMILY_SOLDIER")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        [
            new([Enemy("PARADE_JAZZMAN"), Enemy("ELITE_FAMILY_ARCHER"), Enemy("ELITE_FAMILY_SOLDIER")], EarliestRound: 3, WaitForClear: false, AdvanceOnClear: true, MaxActiveMainEnemies: 3),
            new([Enemy("SHADOW_CLEANER")], WaitForClear: false, RepeatOnGauge: "BLOOD_DEBT", UniqueActive: true)
        ];

    public override IReadOnlyList<BlackFlowSpireBattleDeviceSlot> BuildDevices(ulong seed) =>
        [new("COMMAND_TERMINAL", 1, 1, 0)];
}
