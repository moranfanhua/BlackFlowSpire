using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class FilmingLocationStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "FILMING_LOCATION";
    public override string Region => "RO6_4";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new FilmingLocationVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new FilmingLocationVersion(true);
}

internal sealed class FilmingLocationVersion(bool emergency) : BlackFlowSpireForestStageVersion("FILMING_LOCATION", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [Enemy("PROTAGONIST_ACTOR"), Enemy("ANTAGONIST_ACTOR"), Enemy("STUBBORN_SOUND_RECORDIST")]
            : [Enemy("STUBBORN_SOUND_RECORDIST"), Enemy("FREE_SPIRITED_DUMMY"), Enemy("INTUITIVE_DESIGNER")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        IsEmergency
            ? [new([Enemy("INTUITIVE_DESIGNER"), Enemy("FREE_SPIRITED_DUMMY")], WaitForClear: true)]
            : [];
}
