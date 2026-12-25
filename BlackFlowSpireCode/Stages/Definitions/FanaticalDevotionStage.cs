using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class FanaticalDevotionStage : BlackFlowSpireBossStageDefinition
{
    public override string Id => "FANATICAL_DEVOTION";
    public override string HuntStageId => "COLD_EXILE";
    public override string Region => "RO6_3";
    public override BlackFlowSpireStageVersionDefinition Boss { get; } = new FanaticalDevotionBattle();
}

internal sealed class FanaticalDevotionBattle() : BlackFlowSpireForestStageVersion("FANATICAL_DEVOTION", false)
{
    public override string Id => "FANATICAL_DEVOTION.BOSS";

    private static bool HasChampion(ulong seed) => (seed & 1) != 0;

    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("ELBERT"), Enemy(HasChampion(seed) ? "CARRION_STALKER" : "BLOOD_RAT")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed)
    {
        bool champion = HasChampion(seed);
        return [
            new([Enemy(champion ? "TIACAUH_CHAMPION" : "TIACAUH_CHALLENGER")],
                EarliestRound: champion ? 3 : 2, WaitForClear: false, WhileAlive: Enemy("ELBERT").MonsterId)
        ];
    }
}
