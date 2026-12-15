using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class NoEscapeStage : BlackFlowSpireHuntStageDefinition
{
    public override string Id => "NO_ESCAPE";
    public override string Region => "RO6_1";
    public override BlackFlowSpireStageVersionDefinition Hunt { get; } = new NoEscapeVersion();
}

internal sealed class NoEscapeVersion() : BlackFlowSpireForestStageVersion("NO_ESCAPE", emergency: false)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("GUERRILLA_FIGHTER"), Enemy("GUERRILLA_MORTAR")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        [new([Enemy("HETEROGENEOUS_BEAST"), Enemy("GUERRILLA_LEADER")])];
}
