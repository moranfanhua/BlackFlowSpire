using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class HomeInvasionStage : BlackFlowSpirePairedStageDefinition
{
    internal const string Key = "HOME_INVASION";
    public override string Id => Key;
    public override string Region => "RO6_4";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new HomeInvasionVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new HomeInvasionVersion(true);
}

internal sealed class HomeInvasionVersion(bool emergency) : BlackFlowSpireForestStageVersion(HomeInvasionStage.Key, emergency)
{
    private string Lancer => IsEmergency ? "SARKAZ_LANCER_LEADER" : "SARKAZ_LANCER";

    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed) =>
        IsEmergency
            ? [Enemy("CABBAGE_SEED"), Enemy("WIND_HUNTER"), Enemy("TREE_SHIELD")]
            : [Enemy("CABBAGE_SEED"), Enemy("WIND_HUNTER")];

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed) =>
        [new([Enemy(Lancer), Enemy("WATER_SAGE")], WaitForClear: true)];

    public override IReadOnlyList<BlackFlowSpireMonsterRule> MonsterRules =>
        [March("CABBAGE_SEED"), March("WIND_HUNTER"), March(Lancer), March("WATER_SAGE")];

    private static BlackFlowSpireMonsterRule March(string id) => new()
    {
        MonsterId = Enemy(id).MonsterId,
        InitialOnly = false,
        StartingPowers = [new("POWER.BLACK_FLOW_SPIRE_POWER_ENDPOINT_POWER", 3)]
    };
}
