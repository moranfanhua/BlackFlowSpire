using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class WineLikeWaterStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "WINE_LIKE_WATER";
    public override string Region => "RO6_5";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new WineLikeWaterVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new WineLikeWaterVersion(true);
}

internal sealed class WineLikeWaterVersion(bool emergency) : BlackFlowSpireForestStageVersion("WINE_LIKE_WATER", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [Enemy("HORRIFIC_CHEF"), Enemy("BLAST_DEVOTEE")]
            : [Enemy("VETERAN_SAILOR"), Enemy("OMEN_FIN")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        IsEmergency
            ? [new([Enemy("SINGING_BOATSWAIN")])]
            : [new([Enemy("SALTFIN"), Enemy("BLAST_DEVOTEE")])];
}
