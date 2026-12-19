using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class BaredFangsStage : BlackFlowSpireHuntStageDefinition
{
    public override string Id => "BARED_FANGS";
    public override string Region => "RO6_2";
    public override BlackFlowSpireStageVersionDefinition Hunt { get; } = new BaredFangsVersion();
}

internal sealed class BaredFangsVersion() : BlackFlowSpireForestStageVersion("BARED_FANGS", emergency: false)
{
    public override IReadOnlyList<string> Gauges => ["BLOOD_DEBT"];

    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("BRAWLER"), Disguise("FAMILY_CASTER"), Enemy("ELITE_FAMILY_CASTER")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        [
            new([Enemy("AGNIR_PRIEST"), Enemy("SKILLED_BRAWLER")], EarliestRound: 3, WaitForClear: false, AdvanceOnClear: true),
            new([Enemy("FAMILY_CLEANER")], WaitForClear: false, RepeatOnGauge: "BLOOD_DEBT")
        ];
}
