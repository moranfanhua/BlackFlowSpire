using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class OldHabitsStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "OLD_HABITS";
    public override string Region => "RO6_2";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new OldHabitsVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new OldHabitsVersion(true);
}

internal sealed class OldHabitsVersion(bool emergency) : BlackFlowSpireForestStageVersion("OLD_HABITS", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [Enemy("SARKAZ_SENTINEL"), .. DisguisedPair("SARKAZ_MAGIC_SWORDSMAN", seed), Enemy("SARKAZ_LANCER")]
            : [Enemy("SARKAZ_SENTINEL"), .. DisguisedPair("SARKAZ_MAGIC_SWORDSMAN", seed)];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed)
    {
        if (!IsEmergency) return [new([Disguise("SARKAZ_LANCER"), Disguise("SARKAZ_CASTER")], EarliestRound: 3, WaitForClear: false, AdvanceOnClear: true)];
        return (seed & 2) == 0
            ? [new([Enemy("SARKAZ_CENTURION"), Disguise("SARKAZ_CASTER"), Disguise("STABLE_SARKAZ_CASTER_CRYSTAL")])]
            : [new([Disguise("SARKAZ_CENTURION"), Enemy("SARKAZ_CASTER"), Enemy("STABLE_SARKAZ_CASTER_CRYSTAL")])];
    }
}
