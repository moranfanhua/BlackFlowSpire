using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class UnpaidWagesStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "UNPAID_WAGES";
    public override string Region => "RO6_5";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new UnpaidWagesVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new UnpaidWagesVersion(true);
}

internal sealed class UnpaidWagesVersion(bool emergency) : BlackFlowSpireForestStageVersion("UNPAID_WAGES", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed)
    {
        bool groupB = (seed & 1) != 0;
        string template = groupB ? "BLADEHELM_ELITE_KNIGHT" : "NAMELESS_ELITE_KNIGHT";
        if (!IsEmergency) return DisguisedPair(template, seed >> 1);
        var knight = Enemy(groupB ? "ROARING_ELITE_KNIGHT" : "BLOODBOIL_ELITE_KNIGHT");
        return (seed & 2) == 0 ? [knight, Disguise(template)] : [Disguise(template), knight];
    }

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed)
    {
        bool leadWithCorrupted = IsEmergency || (seed & 1) != 0;
        var first = Enemy(leadWithCorrupted ? "CORRUPTED_KNIGHT" : "WITHERED_KNIGHT");
        var second = IsEmergency ? Enemy("WITHERED_KNIGHT")
            : Disguise(leadWithCorrupted ? "WITHERED_KNIGHT" : "CORRUPTED_KNIGHT");
        return [new((seed & 4) == 0 ? [first, second] : [second, first])];
    }
}
