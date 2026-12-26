using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class PainSubsidesStage : BlackFlowSpireHuntStageDefinition
{
    public const string StageId = "PAIN_SUBSIDES";
    public override string Id => StageId;
    public override string Region => "RO6_5";
    public override BlackFlowSpireStageVersionDefinition Hunt { get; } = new PainSubsidesVersion();
}

internal sealed class PainSubsidesVersion() : BlackFlowSpireForestStageVersion(PainSubsidesStage.StageId, false)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed)
    {
        var escort = (seed & 3) switch
        {
            0 => "FRENZIED_CARRION_STALKER",
            1 => "DUBLINN_EVOCATOR_LEADER",
            2 => "DUBLINN_FLAME_GUARD_ELITE",
            _ => "MEAL_TERMINAL_PROTOTYPE"
        };
        return [Enemy("CADEJO"), Enemy(escort), Disguise("LONDINIUM_CANNON")];
    }

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed)
    {
        var support = ((seed >> 3) % 3) switch
        {
            0 => "LONDINIUM_CANNON",
            1 => "HOUND_PROTO",
            _ => "DUBLINN_EVOCATOR_LEADER"
        };
        var companion = (seed & 4) == 0
            ? Enemy("SANKTA_ASCENDANT") : Disguise("RUNAWAY_REPAIR_ASSISTANT");
        // Like No Peace, split the final phase so the three howls cannot stack.
        return [
            new([Enemy("HOUND_PROTO"), Enemy(support)], WaitForClear: false,
                Signal: NoPeaceStage.DefeatedSignal, MaxActiveMainEnemies: 4),
            new([Enemy("PAIN_INCARNATION"), companion]),
            new([Enemy("PAIN_INCARNATION")]),
            new([Enemy("PAIN_INCARNATION")])
        ];
    }
}
