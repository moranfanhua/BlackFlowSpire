using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class GrandOpeningStage : SpecialStageDefinition
{
    public override string Id => "GRAND_OPENING";
    public override SpecialStageKind Kind => SpecialStageKind.Incident;
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new GrandOpeningVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new GrandOpeningVersion(true);
}

internal sealed class GrandOpeningVersion(bool emergency) : BlackFlowSpireForestStageVersion("GRAND_OPENING", emergency)
{
    public override string Id => IsEmergency ? "ro6_e_t_3" : "ro6_t_3";

    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [Enemy("WIND_HUNTER"), Enemy("ARMS_BEARER")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        [
            new([Enemy("HOUND_PRO"), Enemy("GOPNIK")], EarliestRound: 2, WaitForClear: false, AdvanceOnClear: true),
            .. IsEmergency ? new BlackFlowSpireBattleWave[] { new([Enemy("DUCK_LORD"), Enemy("WIND_HUNTER")]) } : []
        ];
}
