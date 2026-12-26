using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class SpinyDisasterStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "SPINY_DISASTER";
    public override string Region => "RO6_5";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new SpinyDisasterVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new SpinyDisasterVersion(true);
}

internal sealed class SpinyDisasterVersion(bool emergency) : BlackFlowSpireForestStageVersion("SPINY_DISASTER", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [Enemy("ELITE_SANCTUM_SNIPER"), Enemy("SENIOR_SANCTUM_CARETAKER"), Enemy("NOURISHED_CRAWLER")]
            : [Enemy("NOURISHED_RUNNER"), Enemy("NOURISHED_CRAWLER")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        IsEmergency
            ? [new([Enemy("MICROCORE_DEPOSITOR"), Enemy("IRIDESCENT_TIDECALLER"), Enemy("WIND_HUNTER")])]
            : [new([Enemy("MICROCORE_DEPOSITOR"), Enemy("IRIDESCENT_TIDECALLER")])];
}
