using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Serialization;
using BlackFlowSpire.Stages;

namespace BlackFlowSpire.Tests;

public sealed class FarewellRiteTests
{
    private const string Id = "FAREWELL_RITE";
    private const string Sword = "MONSTER.BLACK_FLOW_SPIRE_MONSTER_ELITE_SANCTUM_SWORDSMAN";
    private const string Medic = "MONSTER.BLACK_FLOW_SPIRE_MONSTER_SENIOR_SANCTUM_CARETAKER";

    [Theory]
    [InlineData(BlackFlowSpireBattleVariant.Normal)]
    [InlineData(BlackFlowSpireBattleVariant.Emergency)]
    public void FormationAndReinforcementsSurviveReload(BlackFlowSpireBattleVariant variant)
    {
        bool emergency = variant == BlackFlowSpireBattleVariant.Emergency;
        var stage = BlackFlowSpireStageCatalog.Get(Id);
        Assert.Contains(stage, BlackFlowSpireStageCatalog.ForRegion("RO6_5"));
        var version = stage.GetVersion(variant);
        var snapshot = stage.CreateSnapshot(variant);
        snapshot.UsesCustomFormation = true;
        snapshot.Waves = [.. version.BuildWaves(42)];
        var map = MapFixture.Create(emergency ? BlackFlowSpireNodeContent.EliteCombat : BlackFlowSpireNodeContent.NormalCombat);
        map.ActIndex = 4;
        map.GetNode(7).CombatSetup = new()
        {
            Stage = snapshot, Seed = 42, EncounterId = snapshot.SourceEncounterId,
            Enemies = [.. version.BuildFormation([], 42)]
        };
        var loaded = BlackFlowSpireMapJson.Deserialize(BlackFlowSpireMapJson.Serialize(map)).GetNode(7).CombatSetup!;
        Assert.Equal([Sword, Medic], loaded.Enemies.Select(e => e.MonsterId));
        Assert.Equal(variant, loaded.Stage!.Variant);
        var waves = loaded.Stage.Waves;
        Assert.Equal(emergency ? 2 : 1, waves.Count);
        Assert.Equal("MONSTER.BLACK_FLOW_SPIRE_MONSTER_EARTHSHAKER", Assert.Single(waves[0].Enemies).MonsterId);
        var signals = new HashSet<string>();
        Assert.False(waves[0].IsReady(2, false, signals));
        Assert.Equal(emergency, waves[0].IsReady(3, false, signals));
        Assert.True(waves[0].IsReady(1, true, signals));
        if (!emergency) return;
        Assert.Equal(Sword, Assert.Single(waves[1].Enemies).MonsterId);
        Assert.False(waves[1].IsReady(10, false, signals));
        Assert.True(waves[1].IsReady(2, true, signals));
    }

    [Fact]
    public void FifthFloorCanRollBothVersionsWithoutReplacingNativeBoss()
    {
        var map = MapFixture.Create();
        map.ActIndex = 4;
        map.GetNode(8).Kind = BlackFlowSpireNodeKind.Combat;
        map.GetNode(8).Content = BlackFlowSpireNodeContent.EliteCombat;
        var variants = new HashSet<BlackFlowSpireBattleVariant>();
        var refreshed = new HashSet<string>();
        for (int i = 0; i < 100; i++)
        {
            map.Seed = $"farewell-{i}";
            var assignments = BlackFlowSpireStageAssignments.Build(map, "GLORY", "ENCOUNTER.QUEEN_BOSS");
            Assert.Equal("QUEEN", assignments[map.BossNodeId].Stage.StageId);
            foreach (var entry in assignments.Values.Where(a => a.Stage.StageId == Id))
                variants.Add(entry.Stage.Variant);
            foreach (var entry in BlackFlowSpireStageAssignments.BuildRefreshed(map, "GLORY",
                         new StableRandom(map.Seed, 4, "refresh")).Values)
                refreshed.Add(entry.Stage.StageId);
        }
        Assert.Contains(BlackFlowSpireBattleVariant.Normal, variants);
        Assert.Contains(BlackFlowSpireBattleVariant.Emergency, variants);
        Assert.Contains(Id, refreshed);
        Assert.True(refreshed.Count > 1);
    }
}
