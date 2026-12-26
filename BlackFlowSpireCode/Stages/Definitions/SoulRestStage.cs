using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages.Definitions;

public sealed class SoulRestStage : BlackFlowSpirePairedStageDefinition
{
    public override string Id => "SOUL_REST";
    public override string Region => "RO6_5";
    public override BlackFlowSpireStageVersionDefinition Normal { get; } = new SoulRestVersion(false);
    public override BlackFlowSpireStageVersionDefinition Emergency { get; } = new SoulRestVersion(true);
}

internal sealed class SoulRestVersion(bool emergency) : BlackFlowSpireForestStageVersion("SOUL_REST", emergency)
{
    private readonly record struct Group(string First, string Second, string Reinforcement, bool Timed);

    private static readonly Group[] Groups =
    [
        new("LEGENDARY_CONVICT", "DANGEROUS_CASTER_PRISONER", "WOODSPLITTER", Timed: true),
        new("R11A_ASSAULT_ARMOR", "SET_DESIGNER", "GANG_BOMBARDIER_LEADER", Timed: false),
        new("BRAVE_PALADIRUS", "ARCLIGHT_CAPTAIN", "WATER_MASTER", Timed: true),
        new("TIACAUH_CHAMPION", "BLOODTHIRSTY_CASTER", "SUN_CHASING_TREE", Timed: true),
        new("EARTHSHAKER", "NOURISHED_CRAWLER", "URSUS_WAR_CASTER", Timed: false),
        new("BLACKHORN_LULU", "GLUTTON", "SANKTA_ASCENDANT", Timed: false),
        new("ENRAGED_HOST_LEADER", "SET_DESIGNER", "SUN_CHASING_TREE", Timed: true),
        new("MATTEO_GUARD", "WOODSPLITTER", "URSUS_WAR_CASTER", Timed: false)
    ];

    private static Group SelectGroup(ulong seed) => Groups[seed % (ulong)Groups.Length];

    public override IReadOnlyList<BlackFlowSpireEnemySlot> BuildFormation(
        IReadOnlyList<BlackFlowSpireEnemySlot> native, ulong seed)
    {
        var group = SelectGroup(seed);
        return [Enemy(group.First), Enemy(group.Second)];
    }

    public override IReadOnlyList<BlackFlowSpireBattleWave> BuildWaves(ulong seed)
    {
        if (!IsEmergency) return [];
        var group = SelectGroup(seed);
        var enemy = Enemy(group.Reinforcement);
        return group.Timed
            ? [new([enemy], EarliestRound: 3, WaitForClear: false, AdvanceOnClear: true, MaxActiveMainEnemies: 3)]
            : [new([enemy])];
    }
}
