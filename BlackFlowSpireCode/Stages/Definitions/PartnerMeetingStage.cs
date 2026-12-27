using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class PartnerMeetingStage : SpecialStageDefinition
{
    public override string Id => "PARTNER_MEETING";
    public override SpecialStageKind Kind => SpecialStageKind.Incident;
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new PartnerMeetingVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new PartnerMeetingVersion(true);
}

internal sealed class PartnerMeetingVersion(bool emergency) : BlackFlowSpireForestStageVersion("PARTNER_MEETING", emergency)
{
    public override string Id => IsEmergency ? "ro6_e_t_4" : "ro6_t_4";

    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        [.. DisguisedPair("DUCK_LORD", seed), Enemy("EARTHSHAKER")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        [
            new([.. DisguisedPair("MAKESHIFT_CATAPULT", seed >> 1), Enemy("ELITE_SANCTUM_SWORDSMAN")]),
            new([.. DisguisedPair("GOPNIK", seed >> 2), Enemy("WIND_HUNTER")]),
            new([.. DisguisedPair("WEEPING_THIEF", seed >> 3), Enemy("WATER_SAGE"), Enemy("PRESIDENT_HANKO")]),
            .. IsEmergency ? new BlackFlowSpireBattleWave[] { new([.. DisguisedPair("SHIELDED_CUB", seed >> 4), Enemy("SANKTA_ASCENDANT")]), new([Enemy("ELITE_SANCTUM_SWORDSMAN"), Enemy("EARTHSHAKER")]) } : []
        ];
}
