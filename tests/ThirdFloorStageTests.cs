using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Serialization;
using BlackFlowSpire.Stages;

namespace BlackFlowSpire.Tests;

public sealed class ThirdFloorStageTests
{
    private const string Monster = "MONSTER.BLACK_FLOW_SPIRE_MONSTER_";

    [Theory]
    [InlineData(BlackFlowSpireBattleVariant.Normal)]
    [InlineData(BlackFlowSpireBattleVariant.Emergency)]
    public void BudgetVetoPreservesOpeningAndReinforcements(BlackFlowSpireBattleVariant variant)
    {
        var stage = BlackFlowSpireStageCatalog.Get("BUDGET_VETO");
        Assert.Contains(stage, BlackFlowSpireStageCatalog.ForRegion("RO6_3"));
        var version = stage.GetVersion(variant);
        var map = BlackFlowSpireMapGenerator.Generate("budget-veto", 2);
        var content = variant == BlackFlowSpireBattleVariant.Normal
            ? BlackFlowSpireNodeContent.NormalCombat : BlackFlowSpireNodeContent.EliteCombat;
        var node = map.Nodes.First(n => n.Content == content);
        var snapshot = stage.CreateSnapshot(variant);
        snapshot.UsesCustomFormation = true;
        snapshot.Waves = [.. version.BuildWaves(42)];
        node.CombatSetup = new()
        {
            Stage = snapshot, Seed = 42, EncounterId = snapshot.SourceEncounterId,
            Enemies = [.. version.BuildFormation([], 42)]
        };
        var loaded = BlackFlowSpireMapJson.Deserialize(BlackFlowSpireMapJson.Serialize(map));
        var setup = loaded.GetNode(node.Id).CombatSetup!;
        Assert.Equal(variant, setup.Stage!.Variant);
        var wave = Assert.Single(setup.Stage.Waves);
        var signals = new HashSet<string>();
        if (variant == BlackFlowSpireBattleVariant.Normal)
        {
            Assert.Equal([Monster + "BEACH_BUGGY", Monster + "WIND_HUNTER"], setup.Enemies.Select(e => e.MonsterId));
            var plant = Assert.Single(wave.Enemies);
            Assert.Equal(Monster + "HOLLOW_PLANT", plant.MonsterId);
            Assert.Equal(Monster + "WIND_HUNTER", plant.DisguiseMonsterId);
            Assert.False(wave.IsReady(2, false, signals));
            Assert.True(wave.IsReady(3, false, signals));
            Assert.True(wave.IsReady(1, true, signals));
        }
        else
        {
            Assert.Equal([Monster + "RACING_BUGGY", Monster + "SOLO_STREET_PILOT"], setup.Enemies.Select(e => e.MonsterId));
            Assert.Equal([Monster + "STREET_PILOT", Monster + "FITNESS_OPERATOR"], wave.Enemies.Select(e => e.MonsterId));
            Assert.False(wave.IsReady(10, false, signals));
            Assert.True(wave.IsReady(1, true, signals));
        }
    }
}
