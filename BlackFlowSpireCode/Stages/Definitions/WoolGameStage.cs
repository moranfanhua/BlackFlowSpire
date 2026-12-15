using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class WoolGameStage : BlackFlowSpireHuntStageDefinition
{
    public override string Id => "WOOL_GAME";
    public override string Region => "RO6_1";
    public override BlackFlowSpireStageVersionDefinition Hunt { get; } = new WoolGameVersion();
}

internal sealed class WoolGameVersion() : BlackFlowSpireForestStageVersion("WOOL_GAME", emergency: false)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("HOT_SPRING_TROUBLEMAKER"), Enemy("STREET_OPERATOR")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        [new([Enemy("URBAN_WINDRUNNER")])];
}
