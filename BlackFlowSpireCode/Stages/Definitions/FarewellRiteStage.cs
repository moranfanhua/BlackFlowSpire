using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class FarewellRiteStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "FAREWELL_RITE";
    public override string Region => "RO6_5";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new FarewellRiteVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new FarewellRiteVersion(true);
}

internal sealed class FarewellRiteVersion(bool emergency) : BlackFlowSpireForestStageVersion("FAREWELL_RITE", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("ELITE_SANCTUM_SWORDSMAN"), Enemy("SENIOR_SANCTUM_CARETAKER")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        IsEmergency
            ? [new([Enemy("EARTHSHAKER")], EarliestRound: 3, WaitForClear: false, AdvanceOnClear: true),
                new([Enemy("ELITE_SANCTUM_SWORDSMAN")])]
            : [new([Enemy("EARTHSHAKER")])];
}
