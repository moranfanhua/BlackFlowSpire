using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Serialization;
using BlackFlowSpire.Stages;

namespace BlackFlowSpire.Tests;

public sealed class SecondFloorStageTests
{
    [Fact]
    public void RegularStagesAndHuntUseSeparatePools()
    {
        var map = MapFixture.Create();
        map.ActIndex = 1;
        var hunts = new HashSet<string>();
        for (int i = 0; i < 64; i++)
        {
            map.Seed = $"hunt-{i}";
            hunts.Add(BlackFlowSpireStageAssignments.BuildHunt(map)!.Stage.StageId);
        }
        Assert.Equal(["BARED_FANGS", "EQUAL_TREATMENT", "FIRE_HAZARD", "WOOLLY_FRIENDS"], hunts.Order());
        Assert.Equal(["BRANCH_TRAP", "BUG_ARCADE", "NORTHERN_HUNTING_GROUND", "NO_MANS_LAND", "OLD_HABITS", "WOODY_CORN"],
            BlackFlowSpireStageCatalog.ForRegion("RO6_2").Select(stage => stage.Id).Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData(0, "OVERGROWTH", "RO6_1")]
    [InlineData(1, "OVERGROWTH", "RO6_2")]
    [InlineData(1, "UNDERDOCKS", "RO6_2")]
    [InlineData(2, "HIVE", "RO6_3")]
    public void InitialAndRefreshedNodesUseForestFloor(int act, string region, string expected)
    {
        var map = BlackFlowSpireMapGenerator.Generate("forest-exit", act);
        var initial = BlackFlowSpireStageAssignments.Build(map, region, null);
        var refreshed = BlackFlowSpireStageAssignments.BuildRefreshed(map, region, new StableRandom(map.Seed, act, "refresh"));
        Assert.NotEmpty(refreshed);
        var exit = map.GetNode(map.BossNodeId);
        Assert.True(BlackFlowSpireFloorExitRules.IsChoice(map, exit));
        Assert.DoesNotContain(map.Nodes, node => node.Content == BlackFlowSpireNodeContent.Boss);
        Assert.DoesNotContain(exit.Id, initial.Keys);
        Assert.DoesNotContain(exit.Id, refreshed.Keys);
        foreach (var id in refreshed.Keys)
        {
            Assert.Equal(expected, BlackFlowSpireStageCatalog.Get(initial[id].Stage.StageId).Region);
            Assert.Equal(expected, BlackFlowSpireStageCatalog.Get(refreshed[id].Stage.StageId).Region);
        }
    }

    [Theory]
    [InlineData("BUG_ARCADE", 5, 6)]
    [InlineData("NO_MANS_LAND", 4, 5)]
    [InlineData("OLD_HABITS", 5, 7)]
    [InlineData("NORTHERN_HUNTING_GROUND", 4, 6)]
    [InlineData("BRANCH_TRAP", 4, 6)]
    [InlineData("WOODY_CORN", 4, 6)]
    public void FixedRosterIncludesScheduledWaves(string id, int normal, int emergency)
    {
        var stage = BlackFlowSpireStageCatalog.Get(id);
        foreach (var variant in BlackFlowSpireStageCatalog.Variants(stage))
        {
            var version = stage.GetVersion(variant);
            for (ulong seed = 0; seed < 8; seed++)
            {
                var roster = version.BuildFormation([], seed);
                var waves = version.BuildWaves(seed);
                Assert.Equal(variant == BlackFlowSpireBattleVariant.Normal ? normal : emergency,
                    roster.Count + waves.Sum(w => w.Enemies.Count));
            }
        }
    }

    [Fact]
    public void EqualTreatmentSwapsBeastsAndKeepsThirdRoundReinforcement()
    {
        var version = BlackFlowSpireStageCatalog.Get("EQUAL_TREATMENT").GetVersion(BlackFlowSpireBattleVariant.Normal);
        var first = version.BuildFormation([], 0);
        Assert.EndsWith("_EARTHSHAKER", first[0].MonsterId);
        Assert.EndsWith("_FRENZIED_BEAST", first[1].MonsterId);
        Assert.Equal(first[1].MonsterId, first[2].DisguiseMonsterId);
        Assert.Equal([first[0], first[2], first[1]], version.BuildFormation([], 1));
        var wave = Assert.Single(version.BuildWaves(0));
        Assert.Equal(3, wave.EarliestRound);
        Assert.EndsWith("_WATER_SAGE", Assert.Single(wave.Enemies).MonsterId);
    }

    [Fact]
    public void BloodDebtReinforcementSurvivesSaveAndRequiresGauge()
    {
        var map = MapFixture.Create();
        map.ActIndex = 1;
        var stage = BlackFlowSpireStageCatalog.Get("BARED_FANGS");
        var version = stage.GetVersion(BlackFlowSpireBattleVariant.Normal);
        var snapshot = stage.CreateSnapshot(BlackFlowSpireBattleVariant.Normal);
        snapshot.UsesCustomFormation = true;
        snapshot.Waves = [.. version.BuildWaves(0)];
        snapshot.Gauges = [.. version.Gauges];
        map.HuntSetup = new()
        {
            EncounterId = snapshot.SourceEncounterId, Stage = snapshot, Seed = 0,
            Special = BlackFlowSpireSpecialEncounter.Hunt, Enemies = [.. version.BuildFormation([], 0)]
        };
        var loaded = BlackFlowSpireMapJson.Deserialize(BlackFlowSpireMapJson.Serialize(map)).HuntSetup!.Stage!;
        var repeat = Assert.Single(loaded.Waves, w => w.RepeatOnGauge != null);
        Assert.Equal("BLOOD_DEBT", repeat.RepeatOnGauge);
        Assert.EndsWith("_FAMILY_CLEANER", Assert.Single(repeat.Enemies).MonsterId);
        Assert.Throws<InvalidDataException>(() => (repeat with { EarliestRound = 3 }).Validate());
        loaded.Gauges.Clear();
        Assert.Throws<InvalidDataException>(loaded.Validate);
    }
}
