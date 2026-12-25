using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class BoulderArtsStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "BOULDER_ARTS";
    public override string Region => "RO6_3";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new BoulderArtsVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new BoulderArtsVersion(true);
}

internal sealed class BoulderArtsVersion(bool emergency) : BlackFlowSpireForestStageVersion("BOULDER_ARTS", emergency)
{
    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [Enemy("GUERRILLA_HERALD_LEADER"), Enemy("FLASHING_CHEF"), Enemy("OVERACTING_CHILD"), Enemy("GREAT_CLOAK")]
            : [Enemy("OVERACTING_CHILD"), Enemy("FLASHING_CHEF"), Enemy("GREAT_CLOAK")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        IsEmergency
            ? [
                Wave(2, Disguise("FLASHING_CHEF"), Enemy("WIND_HUNTER")),
                Wave(3, Enemy("GLUTTON")),
                Wave(4, Enemy("WIND_HUNTER"), Enemy("WIND_HUNTER")),
                Wave(5, Enemy("GUERRILLA_HERALD_LEADER")),
                Wave(6, Enemy("GLUTTON"))
            ]
            : [
                Wave(2, Enemy("WIND_HUNTER"), Enemy("WIND_HUNTER")),
                Wave(3, Enemy("OVERACTING_CHILD")),
                Wave(4, Enemy("GLUTTON"), Enemy("WIND_HUNTER")),
                Wave(5, Enemy("FLASHING_CHEF"))
            ];

    private static BlackFlowSpireBattleWave Wave(int round, params BlackFlowSpireEnemySlot[] enemies) =>
        new(enemies, EarliestRound: round, WaitForClear: false, AdvanceOnClear: true, MaxActiveMainEnemies: 6);
}
