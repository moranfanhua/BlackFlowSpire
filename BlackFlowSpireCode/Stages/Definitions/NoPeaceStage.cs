using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class NoPeaceStage : BlackFlowSpireBossStageDefinition
{
    internal const string DefeatedSignal = "CADEJO_DEFEATED";
    public override string Id => "NO_PEACE";
    public override string HuntStageId => PainSubsidesStage.StageId;
    public override string Region => "RO6_5";
    public override BlackFlowSpireStageVersionDefinition Boss { get; } = new NoPeaceBattle();

    internal static int HowlShare(int total, int players, int seat) =>
        total / players + (seat < total % players ? 1 : 0);
}

internal sealed class NoPeaceBattle() : BlackFlowSpireForestStageVersion("NO_PEACE", false)
{
    public override string Id => "NO_PEACE.BOSS";

    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("CADEJO"), Enemy("RABID_HOUND_PRO")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
    [
        new([Enemy("HOUND_PROTO"), Enemy("HOUND_PROTO")], WaitForClear: false, Signal: NoPeaceStage.DefeatedSignal),
        new([Enemy("PAIN_INCARNATION")]),
        new([Enemy("PAIN_INCARNATION")]),
        new([Enemy("PAIN_INCARNATION")])
    ];
}
