using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Serialization;
using BlackFlowSpire.Stages;

namespace BlackFlowSpire.Tests;

public sealed class FourthFloorStageTests
{
    private const string Monster = "MONSTER.BLACK_FLOW_SPIRE_MONSTER_";

    [Theory]
    [InlineData(BlackFlowSpireNodeContent.NormalCombat, BlackFlowSpireBattleVariant.Normal)]
    [InlineData(BlackFlowSpireNodeContent.EliteCombat, BlackFlowSpireBattleVariant.Emergency)]
    public void FutureSightPreservesFormationAndWaveTiming(BlackFlowSpireNodeContent content,
        BlackFlowSpireBattleVariant variant)
    {
        var map = BlackFlowSpireMapGenerator.Generate("future-sight", 3);
        var assignments = BlackFlowSpireStageAssignments.Build(map, "HIVE", "ENCOUNTER.VANTOM_BOSS");
        var node = map.Nodes.First(n => n.Content == content);
        Assert.Equal(variant, assignments[node.Id].Stage.Variant);
        Assert.Equal("RO6_4", BlackFlowSpireStageCatalog.Get(assignments[node.Id].Stage.StageId).Region);
        var stage = BlackFlowSpireStageCatalog.Get("FUTURE_SIGHT");
        Assert.Contains(stage, BlackFlowSpireStageCatalog.ForRegion("RO6_4"));
        var version = stage.GetVersion(variant);
        var snapshot = stage.CreateSnapshot(variant);
        snapshot.UsesCustomFormation = true;
        snapshot.Waves = [.. version.BuildWaves(42)];
        snapshot.Devices = [.. version.BuildDevices(42)];
        snapshot.Gauges = [.. version.Gauges];
        node.CombatSetup = new()
        {
            Stage = snapshot, Seed = 42, EncounterId = snapshot.SourceEncounterId,
            Enemies = [.. version.BuildFormation([], 42)]
        };
        var setup = BlackFlowSpireMapJson.Deserialize(BlackFlowSpireMapJson.Serialize(map))
            .GetNode(node.Id).CombatSetup!;
        Assert.Equal("FUTURE_SIGHT", setup.Stage!.StageId);
        Assert.Equal(variant, setup.Stage.Variant);
        Assert.Equal(version.Id, setup.Stage.VersionId);
        Assert.Equal(version.DescriptionKey, setup.Stage.DescriptionKey);
        Assert.Equal("ENCOUNTER.INKLETS_NORMAL", setup.EncounterId);
        Assert.Equal(42UL, setup.Seed);
        Assert.Empty(setup.Stage.Devices);
        Assert.Empty(setup.Stage.Gauges);
        var emergency = variant == BlackFlowSpireBattleVariant.Emergency;
        var loot = BattleLoot.For(map, setup, finalFloor: false);
        Assert.Equal(emergency ? 3 : 2, loot.Originium);
        Assert.Equal(emergency ? 30 : 15, loot.Experience);
        Assert.True(loot.CardPack);
        Assert.Equal(emergency ? 10000 : 892, loot.CollectibleChance);
        Assert.Equal(emergency ? 10000 : 3250, loot.PartChance);
        Assert.Equal([Monster + "SPICY_COLA", Monster + (emergency ? "TOASTED_ROTOR" : "WIND_HUNTER")],
            setup.Enemies.Select(e => e.MonsterId));
        var wave = Assert.Single(setup.Stage.Waves);
        string[] expected = emergency ? [Monster + "JAM_TOASTER", Monster + "AIR_AMBULANCE"] : [Monster + "JAM_TOASTER"];
        Assert.Equal(expected, wave.Enemies.Select(e => e.MonsterId));
        var signals = new HashSet<string>();
        Assert.False(wave.IsReady(2, false, signals));
        Assert.Equal(!emergency, wave.IsReady(3, false, signals));
        Assert.True(wave.IsReady(1, true, signals));
    }
}
