using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class MourningIronFistStage : BlackFlowSpireHuntStageDefinition
{
    public override string Id => "MOURNING_IRON_FIST";
    public override string Region => "RO6_3";
    public override BlackFlowSpireStageVersionDefinition Hunt { get; } = new MourningIronFistVersion();
}

internal sealed class MourningIronFistVersion() : BlackFlowSpireForestStageVersion("MOURNING_IRON_FIST", false)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("PRESIDENT_HANKO"), Enemy((seed & 1) == 0 ? "MILITARY_HOUND" : "WATER_SAGE"), Disguise("MORTAR_LEADER")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed)
    {
        bool realArmor = (seed & 2) == 0;
        return [
            new(realArmor ? [Enemy("R11_ASSAULT_ARMOR")] : [Enemy("MORTAR_GUNNER"), Disguise("R11_ASSAULT_ARMOR")],
                EarliestRound: 3, WaitForClear: false, WhileAlive: Enemy("PRESIDENT_HANKO").MonsterId,
                WaitOnArrival: realArmor)
        ];
    }
}
