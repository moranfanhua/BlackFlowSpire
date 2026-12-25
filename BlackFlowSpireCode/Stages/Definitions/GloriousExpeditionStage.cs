using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class GloriousExpeditionStage : BlackFlowSpireBossStageDefinition
{
    public override string Id => "GLORIOUS_EXPEDITION";
    public override string HuntStageId => "GOLD_MISFORTUNE";
    public override string Region => "RO6_3";
    public override BlackFlowSpireStageVersionDefinition Boss { get; } = new GloriousExpeditionBattle();
}

internal sealed class GloriousExpeditionBattle() : BlackFlowSpireForestStageVersion("GLORIOUS_EXPEDITION", false)
{
    public override string Id => "GLORIOUS_EXPEDITION.BOSS";

    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("DE_LEON"), Enemy((seed & 1) == 0 ? "ADVENTURE_SAILOR" : "BRINE_PROMOTER")];

    public override IReadOnlyList<BlackFlowSpireBattleDeviceSlot> BuildDevices(ulong seed) =>
        [new("GOLD_BAR", FirstRound: 1, Interval: 1, Damage: 0)];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed)
    {
        var reinforcement = ((seed >> 1) & 3) switch
        {
            2 => Enemy("BLAST_SEEKER"),
            3 => Enemy("BLOODY_CHEF"),
            _ => Disguise((seed & 1) == 0 ? "BRINE_PROMOTER" : "ADVENTURE_SAILOR")
        };
        return [new([reinforcement], EarliestRound: 2, WaitForClear: false, WhileAlive: Enemy("DE_LEON").MonsterId)];
    }
}
