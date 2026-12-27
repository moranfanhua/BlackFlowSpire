using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Serialization;
using BlackFlowSpire.Stages;

namespace BlackFlowSpire.Tests;

public sealed class HuntStageTests
{
    [Fact]
    public void HuntSelectionIsIndependentAndStable()
    {
        var map = MapFixture.Create();
        for (int act = 1; act < 5; act++)
        {
            map.ActIndex = act;
            var other = BlackFlowSpireStageAssignments.BuildHunt(map);
            if (other != null)
                Assert.Equal($"RO6_{act + 1}", BlackFlowSpireStageCatalog.Get(other.Stage.StageId).Region);
        }
        map.ActIndex = 0;
        map.IsPortal = true;
        Assert.Null(BlackFlowSpireStageAssignments.BuildHunt(map));
        map.IsPortal = false;
        var chosen = new HashSet<string>();
        for (int i = 0; i < 64; i++)
        {
            map.Seed = $"hunt-{i}";
            var first = BlackFlowSpireStageAssignments.BuildHunt(map)!;
            var second = BlackFlowSpireStageAssignments.BuildHunt(map)!;
            Assert.Equal(first.Seed, second.Seed);
            Assert.Equal(first.Stage.StageId, second.Stage.StageId);
            chosen.Add(first.Stage.StageId);
        }
        Assert.Equal(["BLOOD_NIGHT", "NO_ESCAPE", "WOOL_GAME"], chosen.Order());
    }

    [Theory]
    [InlineData("BLOOD_NIGHT", "FAMILY_SOLDIER,FAMILY_SOLDIER", "FAMILY_CAR,FAMILY_CLEANER")]
    [InlineData("WOOL_GAME", "HOT_SPRING_TROUBLEMAKER,STREET_OPERATOR", "URBAN_WINDRUNNER")]
    [InlineData("NO_ESCAPE", "GUERRILLA_FIGHTER,GUERRILLA_MORTAR", "HETEROGENEOUS_BEAST,GUERRILLA_LEADER")]
    public void HuntRosterSurvivesMapRoundTrip(string id, string first, string second)
    {
        var map = MapFixture.Create();
        map.ActIndex = 0;
        var definition = Assert.IsAssignableFrom<BlackFlowSpireHuntStageDefinition>(BlackFlowSpireStageCatalog.Get(id));
        Assert.Equal(BlackFlowSpireBattleVariant.Normal, Assert.Single(BlackFlowSpireStageCatalog.Variants(definition)));
        var snapshot = definition.CreateSnapshot(BlackFlowSpireBattleVariant.Normal);
        snapshot.UsesCustomFormation = true;
        snapshot.Waves = [.. definition.Hunt.BuildWaves(3)];
        snapshot.Gauges = [.. definition.Hunt.Gauges];
        map.HuntSetup = new()
        {
            EncounterId = snapshot.SourceEncounterId, Seed = 3, Stage = snapshot,
            Special = BlackFlowSpireSpecialEncounter.Hunt,
            Enemies = [.. definition.Hunt.BuildFormation([], 3)]
        };
        var loaded = BlackFlowSpireMapJson.Deserialize(BlackFlowSpireMapJson.Serialize(map));
        var setup = Assert.IsType<BlackFlowSpireCombatSetup>(loaded.HuntSetup);
        Assert.Equal(BlackFlowSpireSpecialEncounter.Hunt, setup.Special);
        Assert.Equal(id, setup.Stage!.StageId);
        const string prefix = "MONSTER.BLACK_FLOW_SPIRE_MONSTER_";
        Assert.Equal(first.Split(',').Select(s => prefix + s), setup.Enemies.Select(e => e.MonsterId));
        var wave = Assert.Single(setup.Stage.Waves);
        Assert.True(wave.WaitForClear);
        Assert.Equal(second.Split(',').Select(s => prefix + s), wave.Enemies.Select(e => e.MonsterId));
        if (id == "BLOOD_NIGHT") Assert.Equal("BLOOD_DEBT", Assert.Single(setup.Stage.Gauges));
        else Assert.Empty(setup.Stage.Gauges);
        loaded.ActIndex = 1;
        Assert.Throws<InvalidDataException>(() => BlackFlowSpireMapJson.Serialize(loaded));
        loaded.ActIndex = 0;
        setup.Special = BlackFlowSpireSpecialEncounter.Resident;
        Assert.Throws<InvalidDataException>(() => BlackFlowSpireMapJson.Serialize(loaded));
    }

    [Fact]
    public void FourthFloorHasFourDedicatedHuntsAndNoNormalPoolLeakage()
    {
        var map = MapFixture.Create();
        map.ActIndex = 3;
        var versions = new HashSet<string>();
        for (int i = 0; i < 128; i++)
        {
            map.Seed = $"hunt-four-{i}";
            var assignment = Assert.IsType<BlackFlowSpireStageAssignment>(BlackFlowSpireStageAssignments.BuildHunt(map));
            var snapshot = assignment.Stage;
            var def = Assert.IsAssignableFrom<BlackFlowSpireHuntStageDefinition>(BlackFlowSpireStageCatalog.Get(snapshot.StageId));
            Assert.DoesNotContain(def, BlackFlowSpireStageCatalog.ForRegion("RO6_4"));
            versions.Add(snapshot.VersionId);
            snapshot.Waves = [.. def.Hunt.BuildWaves(assignment.Seed)];
            snapshot.Devices = [.. def.Hunt.BuildDevices(assignment.Seed)];
            snapshot.Gauges = [.. def.Hunt.Gauges];
            map.HuntSetup = new()
            {
                Stage = snapshot, EncounterId = snapshot.SourceEncounterId, Seed = assignment.Seed,
                Special = BlackFlowSpireSpecialEncounter.Hunt,
                Enemies = [.. def.Hunt.BuildFormation([], assignment.Seed)]
            };
            var saved = BlackFlowSpireMapJson.Deserialize(BlackFlowSpireMapJson.Serialize(map)).HuntSetup!;
            Assert.Equal(snapshot.VersionId, saved.Stage!.VersionId);
            Assert.Equal(snapshot.Devices, saved.Stage.Devices);
            Assert.Equal(snapshot.Waves.Select(w => w.UniqueActive), saved.Stage.Waves.Select(w => w.UniqueActive));
            Assert.Equal(snapshot.Gauges, saved.Stage.Gauges);
        }
        Assert.Equal(["ro6_c_5", "ro6_c_6", "ro6_c_7", "ro6_c_9"], versions.Order());
    }

    [Fact]
    public void WrathReinforcementsCheckLiveAndQueuedModelsByExactId()
    {
        var wave = BlackFlowSpireStageCatalog.Get("WRATH").GetVersion(BlackFlowSpireBattleVariant.Normal)
            .BuildWaves(1).Single(w => w.RepeatOnGauge != null);
        var id = Assert.Single(wave.Enemies).MonsterId;
        Assert.False(wave.CanQueue(id, [id], []));
        Assert.False(wave.CanQueue(id, [], [id]));
        Assert.True(wave.CanQueue(id, ["OTHER_" + id], []));
        Assert.True((wave with { UniqueActive = false }).CanQueue(id, [id], [id]));
        Assert.Throws<InvalidDataException>(() => (wave with { RepeatOnGauge = null }).Validate());
    }
}
