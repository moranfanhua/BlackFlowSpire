using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class BirthRiteStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "BIRTH_RITE";
    public override string Region => "RO6_4";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new BirthRiteVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new BirthRiteVersion(true);
}

internal sealed class BirthRiteVersion(bool emergency) : BlackFlowSpireForestStageVersion("BIRTH_RITE", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [Enemy("SANCTUM_SNIPER"), Enemy("SANCTUM_CARETAKER")]
            : [Enemy("PATHFINDER_WARRIOR"), Enemy("SANCTUM_SNIPER")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        IsEmergency
            ? [new([Enemy("PATHFINDER_DEMOLISHER"), Enemy("SARKAZ_PARADOX_AGENT")], WaitForClear: true)]
            : [new([Enemy("SANCTUM_CARETAKER")], EarliestRound: 2, WaitForClear: false, AdvanceOnClear: true)];
}
