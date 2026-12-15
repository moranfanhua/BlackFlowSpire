using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Serialization;
using BlackFlowSpire.Stages;
using static BlackFlowSpire.Stages.BlackFlowSpireBattleVariant;

namespace BlackFlowSpire.Tests;

public sealed class FirstFloorStageTests
{
    private static readonly HashSet<string> NoSignals = [];

    [Theory]
    [InlineData("OVERGROWTH")]
    [InlineData("UNDERDOCKS")]
    public void BothOpeningActsDrawOnlyForestStages(string region)
    {
        var pool = BlackFlowSpireStageCatalog.ForRegion(region);
        Assert.Equal(["FORGOTTEN_TIME", "HOUND_PATHOGEN", "IMPATIENT", "WATER_SAGES"], pool.Select(s => s.Id));
        foreach (var stage in pool)
        foreach (var variant in new[] { Normal, Emergency })
        {
            var version = stage.GetVersion(variant);
            var snapshot = stage.CreateSnapshot(variant);
            snapshot.Waves = [.. version.BuildWaves(0)];
            snapshot.Validate();
            Assert.All(version.BuildFormation([], 0).Concat(snapshot.Waves.SelectMany(w => w.Enemies)),
                slot => Assert.StartsWith("MONSTER.BLACK_FLOW_SPIRE_MONSTER_", slot.MonsterId));
        }
    }

    [Fact]
    public void SavedEmergencyKeepsItsEarlyClearTrigger()
    {
        var map = MapFixture.Create();
        var stage = BlackFlowSpireStageCatalog.Get("FORGOTTEN_TIME");
        var version = stage.GetVersion(Emergency);
        var snapshot = stage.CreateSnapshot(Emergency);
        snapshot.Waves = [.. version.BuildWaves(7)];
        map.GetNode(7).Content = BlackFlowSpireNodeContent.EliteCombat;
        map.GetNode(7).CombatSetup = new()
        {
            EncounterId = snapshot.SourceEncounterId, Seed = 7, Stage = snapshot,
            Enemies = [.. version.BuildFormation([], 7)]
        };
        var loaded = BlackFlowSpireMapJson.Deserialize(BlackFlowSpireMapJson.Serialize(map));
        var waves = loaded.GetNode(7).CombatSetup!.Stage!.Waves;
        Assert.False(waves[0].AdvanceOnClear);
        Assert.True(waves[1].AdvanceOnClear);
        Assert.True(waves[1].IsReady(2, true, NoSignals));
    }

    [Fact]
    public void ForgottenTimeSupportsBothEarlyAndScheduledReinforcements()
    {
        var stage = BlackFlowSpireStageCatalog.Get("FORGOTTEN_TIME");
        var normal = stage.GetVersion(Normal);
        Assert.EndsWith("TIACAUH_BRAVE", normal.BuildFormation([], 0)[1].MonsterId);
        var ninja = Assert.Single(normal.BuildWaves(0));
        Assert.EndsWith("LIGHTNING_NINJA", Assert.Single(ninja.Enemies).MonsterId);
        Assert.False(ninja.IsReady(1, true, NoSignals, 1));
        Assert.True(ninja.IsReady(2, false, NoSignals, 1));
        Assert.False(ninja.IsReady(2, false, NoSignals));
        Assert.True(ninja.IsReady(3, false, NoSignals));

        var emergency = stage.GetVersion(Emergency);
        Assert.EndsWith("LIGHTNING_NINJA", emergency.BuildFormation([], 0)[1].MonsterId);
        var waves = emergency.BuildWaves(0);
        Assert.Equal(2, waves.Count);
        Assert.EndsWith("TIACAUH_BRAVE", Assert.Single(waves[0].Enemies).MonsterId);
        Assert.False(waves[0].IsReady(1, true, NoSignals));
        Assert.True(waves[0].IsReady(2, false, NoSignals));
        Assert.EndsWith("LIGHTNING_NINJA", Assert.Single(waves[1].Enemies).MonsterId);
        Assert.False(waves[1].IsReady(3, false, NoSignals, 1));
        Assert.True(waves[1].IsReady(3, true, NoSignals));
        Assert.True(waves[1].IsReady(4, false, NoSignals));
    }

    [Theory]
    [InlineData(Normal, "TRANSLATION_BASE_ALPHA", "REPAIR_ASSISTANT")]
    [InlineData(Emergency, "MEAL_TERMINAL", "TRANSLATION_BASE_ALPHA")]
    public void OnlyEmergencyHasTerminal(BlackFlowSpireBattleVariant mode, string first, string reinforcement)
    {
        var version = BlackFlowSpireStageCatalog.Get("IMPATIENT").GetVersion(mode);
        Assert.Collection(version.BuildFormation([], 0),
            slot => Assert.EndsWith(first, slot.MonsterId),
            slot => Assert.EndsWith("TRANSLATION_BASE_ALPHA", slot.MonsterId),
            slot => Assert.EndsWith("REPAIR_ASSISTANT", slot.MonsterId));
        var wave = Assert.Single(version.BuildWaves(0));
        Assert.EndsWith(reinforcement, Assert.Single(wave.Enemies).MonsterId);
        Assert.False(wave.IsReady(2, false, NoSignals));
        Assert.True(wave.IsReady(3, false, NoSignals));
    }

    [Theory]
    [InlineData(Normal, "MORTAR_GUNNER")]
    [InlineData(Emergency, "MORTAR_LEADER")]
    public void SecondSageWaitsForClear(BlackFlowSpireBattleVariant mode, string mortar)
    {
        var version = BlackFlowSpireStageCatalog.Get("WATER_SAGES").GetVersion(mode);
        Assert.Collection(version.BuildFormation([], 0),
            slot => Assert.EndsWith("WATER_SAGE", slot.MonsterId),
            slot => Assert.EndsWith(mortar, slot.MonsterId));
        var wave = Assert.Single(version.BuildWaves(0));
        Assert.EndsWith("WATER_SAGE", Assert.Single(wave.Enemies).MonsterId);
        Assert.False(wave.IsReady(10, false, NoSignals));
        Assert.True(wave.IsReady(1, true, NoSignals));
    }
}
