using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class IronFistMythStage : BlackFlowSpireBossStageDefinition
{
    public override string Id => "IRON_FIST_MYTH";
    public override string HuntStageId => "MOURNING_IRON_FIST";
    public override string Region => "RO6_3";
    public override BlackFlowSpireStageVersionDefinition Boss { get; } = new IronFistMythBattle();
}

internal sealed class IronFistMythBattle() : BlackFlowSpireForestStageVersion("IRON_FIST_MYTH", false)
{
    public override string Id => "IRON_FIST_MYTH.BOSS";

    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("HANKO"), Enemy("TACTICAL_HOUND")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
    [
        new([Enemy((seed & 1) == 0 ? "TACTICAL_CROSSBOWMAN" : "ANTI_ARMOR_INFANTRY")],
            EarliestRound: 2, WaitForClear: false, WhileAlive: Enemy("HANKO").MonsterId),
        new([Enemy("WAR_GHOST")], WaitForClear: false, Signal: "HANKO_HALF_HP",
            WhileAlive: Enemy("HANKO").MonsterId)
    ];
}
