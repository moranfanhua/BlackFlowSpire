using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class ScorchedHomeStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "SCORCHED_HOME";
    public override string Region => "RO6_3";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new ScorchedHomeVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new ScorchedHomeVersion(true);
}

internal sealed class ScorchedHomeVersion(bool emergency) : BlackFlowSpireForestStageVersion("SCORCHED_HOME", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [Enemy("SARKAZ_WRATH_BEARER"), Enemy("SARKAZ_HEIR_LEADER"), Enemy("SARKAZ_SUPPLY_TRUCK")]
            : [Enemy("SARKAZ_HEIR_LEADER"), Enemy("SARKAZ_SUPPLY_TRUCK")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        IsEmergency
            ? [new([Enemy("WITHERED_ABSORBER")], WaitForClear: true)]
            : [new([Enemy("WITHERED_CASTER_LEADER"), Enemy("WITHERED_DEVOURER")], WaitForClear: true)];
}
