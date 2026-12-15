using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class HoundPathogenStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "HOUND_PATHOGEN";
    public override string Region => "RO6_1";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new HoundPathogenVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new HoundPathogenVersion(true);
}

internal sealed class HoundPathogenVersion(bool emergency) : BlackFlowSpireStageVersionDefinition
{
    private const string Monster = "MONSTER.BLACK_FLOW_SPIRE_MONSTER_";
    private const string Caster = Monster + "SARKAZ_MERCENARY_CASTER";
    public override string Id => emergency ? "HOUND_PATHOGEN.EMERGENCY" : "HOUND_PATHOGEN.NORMAL";
    public override string SourceEncounterId => "ENCOUNTER.INKLETS_NORMAL";
    public override string TitleKey => "BLACK_FLOW_SPIRE.MAP.STAGE.HOUND_PATHOGEN.title";
    public override string DescriptionKey => emergency
        ? "BLACK_FLOW_SPIRE.MAP.STAGE.HOUND_PATHOGEN.emergency"
        : "BLACK_FLOW_SPIRE.MAP.STAGE.HOUND_PATHOGEN.description";


    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
    [
        new(emergency ? Caster : Monster + "BUTCHER", null),
        new(Monster + "HOLLOW_PLANT", null, Monster + "URSUS_CIVILIAN")
    ];

    public override IReadOnlyList<BlackFlowSpireBattleDeviceSlot> BuildDevices(ulong seed) =>
        [new("ORIGINIUM_ALTAR", FirstRound: emergency ? 1 : 2, Interval: 2, Damage: 4, Y: 0.48f)];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
    [
        new([new(Caster, null)], EarliestRound: emergency ? 2 : 3, WaitForClear: false,
            AdvanceAfterFirstDeath: !emergency)
    ];
}
