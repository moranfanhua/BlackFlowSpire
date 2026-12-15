using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class BloodNightStage : BlackFlowSpireHuntStageDefinition
{
    public override string Id => "BLOOD_NIGHT";
    public override string Region => "RO6_1";
    public override BlackFlowSpireStageVersionDefinition Hunt { get; } = new BloodNightVersion();
}

internal sealed class BloodNightVersion() : BlackFlowSpireForestStageVersion("BLOOD_NIGHT", emergency: false)
{
    public override IReadOnlyList<string> Gauges => ["BLOOD_DEBT"];

    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("FAMILY_SOLDIER"), Enemy("FAMILY_SOLDIER")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        [new([Enemy("FAMILY_CAR"), Enemy("FAMILY_CLEANER")])];
}
