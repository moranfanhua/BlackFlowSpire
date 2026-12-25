using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class GoldMisfortuneStage : BlackFlowSpireHuntStageDefinition
{
    public override string Id => "GOLD_MISFORTUNE";
    public override string Region => "RO6_3";
    public override BlackFlowSpireStageVersionDefinition Hunt { get; } = new GoldMisfortuneVersion();
}

internal sealed class GoldMisfortuneVersion() : BlackFlowSpireForestStageVersion("GOLD_MISFORTUNE", false)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("DE_LEON_CONQUEROR"), Enemy("SARKAZ_SENTINEL_LEADER"), Enemy("SARKAZ_HEXER")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
    [
        new([Enemy((seed & 1) == 0 ? "SARKAZ_LANCER" : "SARKAZ_MAGIC_SWORDSMAN_LEADER")],
            EarliestRound: 3, WaitForClear: false, WhileAlive: Enemy("DE_LEON_CONQUEROR").MonsterId)
    ];
}
