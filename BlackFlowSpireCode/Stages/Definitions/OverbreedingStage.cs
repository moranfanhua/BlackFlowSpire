using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class OverbreedingStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "OVERBREEDING";
    public override string Region => "RO6_5";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new OverbreedingVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new OverbreedingVersion(true);
}

internal sealed class OverbreedingVersion(bool emergency) : BlackFlowSpireForestStageVersion("OVERBREEDING", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [Enemy("MUTANT_ROCK_SPIDER"), Enemy("TACTICAL_DEFENDER")]
            : [Enemy("MUTANT_SAND_BEAST"), Enemy("TACTICAL_CROSSBOWMAN")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        IsEmergency
            ? [new([Enemy("GIANT_MUTANT_ROCK_SPIDER"), Enemy("WAR_GHOST")])]
            : [new([Enemy("MUTANT_ROCK_SPIDER"), Enemy("ANTI_ARMOR_INFANTRY")])];
}
