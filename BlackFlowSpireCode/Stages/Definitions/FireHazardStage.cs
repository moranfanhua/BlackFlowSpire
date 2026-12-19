using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class FireHazardStage : BlackFlowSpireHuntStageDefinition
{
    public override string Id => "FIRE_HAZARD";
    public override string Region => "RO6_2";
    public override BlackFlowSpireStageVersionDefinition Hunt { get; } = new FireHazardVersion();
}

internal sealed class FireHazardVersion() : BlackFlowSpireForestStageVersion("FIRE_HAZARD", emergency: false)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("VOLATILE_SLUG"), Enemy("VOLATILE_SLUG"), Enemy("ROCK_CRAB"), Enemy("BLAZING_SLUG")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        [new([Enemy("POMPEII"), Enemy("VOLATILE_SLUG_ALPHA")])];
}
