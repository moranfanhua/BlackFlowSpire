using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class ExtinctionStage : BlackFlowSpireHuntStageDefinition
{
    public override string Id => "EXTINCTION";
    public override string Region => "RO6_4";
    public override BlackFlowSpireStageVersionDefinition Hunt { get; } = new ExtinctionVersion();
}

internal sealed class ExtinctionVersion(bool blackBirth = false) : BlackFlowSpireForestStageVersion("EXTINCTION", false)
{
    public override string Id => blackBirth ? "ro6_t_15" : "ro6_c_7";

    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("HETEROGENEOUS_SLUG_ALPHA"), .. DisguisedPair("FRENZIED_BEAST", seed)];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        [
            new([Enemy("URSUS_CIVILIAN"), Enemy("HOUND_PROTO")], EarliestRound: 2, WaitForClear: false, AdvanceOnClear: true)
        ];
}
