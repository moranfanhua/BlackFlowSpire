using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class BudgetVetoStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "BUDGET_VETO";
    public override string Region => "RO6_3";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new BudgetVetoVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new BudgetVetoVersion(true);
}

internal sealed class BudgetVetoVersion(bool emergency) : BlackFlowSpireForestStageVersion("BUDGET_VETO", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [Enemy("RACING_BUGGY"), Enemy("SOLO_STREET_PILOT")]
            : [Enemy("BEACH_BUGGY"), Enemy("WIND_HUNTER")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        IsEmergency
            ? [new([Enemy("STREET_PILOT"), Enemy("FITNESS_OPERATOR")], WaitForClear: true)]
            : [new([Disguise("WIND_HUNTER")], EarliestRound: 3, WaitForClear: false, AdvanceOnClear: true)];
}
