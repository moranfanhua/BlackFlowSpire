using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Serialization;
using BlackFlowSpire.Stages;

namespace BlackFlowSpire.Tests;

public sealed class ThirdFloorStageTests
{
    private const string Monster = "MONSTER.BLACK_FLOW_SPIRE_MONSTER_";

    private static BlackFlowSpireCombatSetup RoundTrip(string id, BlackFlowSpireBattleVariant variant, ulong seed)
    {
        var stage = BlackFlowSpireStageCatalog.Get(id);
        Assert.Contains(stage, BlackFlowSpireStageCatalog.ForRegion("RO6_3"));
        var version = stage.GetVersion(variant);
        var map = BlackFlowSpireMapGenerator.Generate("third-floor-formation", 2);
        var content = variant == BlackFlowSpireBattleVariant.Normal
            ? BlackFlowSpireNodeContent.NormalCombat : BlackFlowSpireNodeContent.EliteCombat;
        var node = map.Nodes.First(n => n.Content == content);
        var snapshot = stage.CreateSnapshot(variant);
        snapshot.UsesCustomFormation = true;
        snapshot.Waves = [.. version.BuildWaves(seed)];
        node.CombatSetup = new()
        {
            Stage = snapshot, Seed = seed, EncounterId = snapshot.SourceEncounterId,
            Enemies = [.. version.BuildFormation([], seed)]
        };
        var loaded = BlackFlowSpireMapJson.Deserialize(BlackFlowSpireMapJson.Serialize(map));
        var setup = loaded.GetNode(node.Id).CombatSetup!;
        Assert.Equal(seed, setup.Seed);
        Assert.Equal(id, setup.Stage!.StageId);
        Assert.Equal(variant, setup.Stage!.Variant);
        return setup;
    }

    [Theory]
    [InlineData(BlackFlowSpireBattleVariant.Normal)]
    [InlineData(BlackFlowSpireBattleVariant.Emergency)]
    public void BudgetVetoPreservesOpeningAndReinforcements(BlackFlowSpireBattleVariant variant)
    {
        var setup = RoundTrip("BUDGET_VETO", variant, 42);
        var wave = Assert.Single(setup.Stage!.Waves);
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

    [Theory]
    [InlineData(BlackFlowSpireBattleVariant.Normal)]
    [InlineData(BlackFlowSpireBattleVariant.Emergency)]
    public void OpportunisticRaidUsesDisguisedShooterOnlyInEmergency(BlackFlowSpireBattleVariant variant)
    {
        var setup = RoundTrip("OPPORTUNISTIC_RAID", variant, 42);
        var emergency = variant == BlackFlowSpireBattleVariant.Emergency;
        Assert.Equal(emergency ? 3 : 2, setup.Enemies.Count);
        Assert.Equal(Monster + "GANG_THUG", setup.Enemies[0].MonsterId);
        Assert.Equal(Monster + "GANG_AXEMAN", setup.Enemies[1].MonsterId);
        Assert.All(setup.Enemies.Take(2), enemy => Assert.Null(enemy.DisguiseMonsterId));
        if (emergency)
        {
            var plant = setup.Enemies[2];
            Assert.Equal(Monster + "HOLLOW_PLANT", plant.MonsterId);
            Assert.Equal(Monster + "GANG_SHOOTER", plant.DisguiseMonsterId);
        }

        var wave = Assert.Single(setup.Stage!.Waves);
        var hunter = Assert.Single(wave.Enemies);
        Assert.Equal(Monster + "WIND_HUNTER", hunter.MonsterId);
        Assert.Null(hunter.DisguiseMonsterId);
        var signals = new HashSet<string>();
        Assert.False(wave.IsReady(2, false, signals));
        Assert.True(wave.IsReady(3, false, signals));
        Assert.True(wave.IsReady(1, true, signals));
    }

    [Theory]
    [InlineData(BlackFlowSpireBattleVariant.Normal, "URSUS_RAIDER", "DEMOLITIONIST", 3)]
    [InlineData(BlackFlowSpireBattleVariant.Emergency, "DEMOLITIONIST", "IMPERIAL_STRIKER", 2)]
    public void PathbreakingPreservesOpeningAndWaveTiming(BlackFlowSpireBattleVariant variant,
        string partner, string reinforcement, int round)
    {
        var setup = RoundTrip("PATHBREAKING", variant, 42);
        Assert.Equal([Monster + "URSUS_BEAST", Monster + partner], setup.Enemies.Select(e => e.MonsterId));
        var wave = Assert.Single(setup.Stage!.Waves);
        Assert.Equal(Monster + reinforcement, Assert.Single(wave.Enemies).MonsterId);
        var signals = new HashSet<string>();
        Assert.False(wave.IsReady(round - 1, false, signals));
        Assert.True(wave.IsReady(round, false, signals));
        Assert.True(wave.IsReady(1, true, signals));
    }

    [Theory]
    [InlineData(BlackFlowSpireBattleVariant.Normal)]
    [InlineData(BlackFlowSpireBattleVariant.Emergency)]
    public void SurvivalHabitsPreservesDisguiseOrderAndThirdRoundWave(BlackFlowSpireBattleVariant variant)
    {
        var emergency = variant == BlackFlowSpireBattleVariant.Emergency;
        var signals = new HashSet<string>();
        foreach (ulong seed in new ulong[] { 42, 43 })
        {
            var setup = RoundTrip("SURVIVAL_HABITS", variant, seed);
            Assert.Equal(emergency ? 3 : 2, setup.Enemies.Count);
            Assert.Equal(Monster + "STONE_CROWN", setup.Enemies[0].MonsterId);
            if (emergency)
            {
                var (real, plant) = seed % 2 == 0
                    ? (setup.Enemies[1], setup.Enemies[2])
                    : (setup.Enemies[2], setup.Enemies[1]);
                Assert.Equal(Monster + "RAGING_BOAR", real.MonsterId);
                Assert.Equal(Monster + "HOLLOW_PLANT", plant.MonsterId);
                Assert.Equal(real.MonsterId, plant.DisguiseMonsterId);
            }
            else Assert.Equal(Monster + "RAGING_HORNBEAST", setup.Enemies[1].MonsterId);

            var wave = Assert.Single(setup.Stage!.Waves);
            var reinforcement = Assert.Single(wave.Enemies);
            Assert.Equal(Monster + (emergency ? "RAGING_HORNBEAST" : "RAGING_BOAR"), reinforcement.MonsterId);
            Assert.Null(reinforcement.DisguiseMonsterId);
            Assert.False(wave.IsReady(2, false, signals));
            Assert.True(wave.IsReady(3, false, signals));
            Assert.True(wave.IsReady(1, true, signals));
        }
    }

    [Theory]
    [InlineData(BlackFlowSpireBattleVariant.Normal)]
    [InlineData(BlackFlowSpireBattleVariant.Emergency)]
    public void ScorchedHomeWaitsForTheFirstWaveToClear(BlackFlowSpireBattleVariant variant)
    {
        var setup = RoundTrip("SCORCHED_HOME", variant, 42);
        var wave = Assert.Single(setup.Stage!.Waves);
        var opening = setup.Enemies.Select(e => e.MonsterId);
        var reinforcements = wave.Enemies.Select(e => e.MonsterId);
        if (variant == BlackFlowSpireBattleVariant.Normal)
        {
            Assert.Equal([Monster + "SARKAZ_HEIR_LEADER", Monster + "SARKAZ_SUPPLY_TRUCK"], opening);
            Assert.Equal([Monster + "WITHERED_CASTER_LEADER", Monster + "WITHERED_DEVOURER"], reinforcements);
        }
        else
        {
            Assert.Equal([Monster + "SARKAZ_WRATH_BEARER", Monster + "SARKAZ_HEIR_LEADER",
                Monster + "SARKAZ_SUPPLY_TRUCK"], opening);
            Assert.Equal([Monster + "WITHERED_ABSORBER"], reinforcements);
        }
        var signals = new HashSet<string>();
        Assert.False(wave.IsReady(10, false, signals));
        Assert.True(wave.IsReady(1, true, signals));
    }

    [Theory]
    [InlineData(BlackFlowSpireBattleVariant.Normal)]
    [InlineData(BlackFlowSpireBattleVariant.Emergency)]
    public void BlackUndertowPreservesAgentsAndCompanionTiming(BlackFlowSpireBattleVariant variant)
    {
        var setup = RoundTrip("BLACK_UNDERTOW", variant, 42);
        var emergency = variant == BlackFlowSpireBattleVariant.Emergency;
        Assert.Equal(emergency ? 3 : 2, setup.Enemies.Count);
        Assert.Equal(Monster + "SPECIAL_AGENT", setup.Enemies[0].MonsterId);
        Assert.Null(setup.Enemies[0].DisguiseMonsterId);
        if (emergency)
        {
            Assert.Equal(Monster + "HOLLOW_PLANT", setup.Enemies[1].MonsterId);
            Assert.Equal(Monster + "SPECIAL_AGENT", setup.Enemies[1].DisguiseMonsterId);
        }
        var hunter = setup.Enemies[^1];
        Assert.Equal(Monster + (emergency ? "HEAVY_CROSSBOW_HUNTER_VARIANT" : "HEAVY_CROSSBOW_HUNTER"), hunter.MonsterId);
        Assert.Null(hunter.DisguiseMonsterId);

        var wave = Assert.Single(setup.Stage!.Waves);
        Assert.Equal(Monster + "SLUMBER_COMPANION", Assert.Single(wave.Enemies).MonsterId);
        var signals = new HashSet<string>();
        Assert.False(wave.IsReady(2, false, signals));
        Assert.True(wave.IsReady(3, false, signals));
        Assert.True(wave.IsReady(1, true, signals));
    }

    [Theory]
    [InlineData(BlackFlowSpireBattleVariant.Normal)]
    [InlineData(BlackFlowSpireBattleVariant.Emergency)]
    public void BoulderArtsPreservesOrderedReinforcementsAndCapacity(BlackFlowSpireBattleVariant variant)
    {
        var setup = RoundTrip("BOULDER_ARTS", variant, 42);
        var emergency = variant == BlackFlowSpireBattleVariant.Emergency;
        string[] opening = emergency
            ? ["GUERRILLA_HERALD_LEADER", "FLASHING_CHEF", "OVERACTING_CHILD", "GREAT_CLOAK"]
            : ["OVERACTING_CHILD", "FLASHING_CHEF", "GREAT_CLOAK"];
        Assert.Equal(opening.Select(id => Monster + id), setup.Enemies.Select(e => e.MonsterId));

        string[][] expected = emergency
            ? [["HOLLOW_PLANT", "WIND_HUNTER"], ["GLUTTON"], ["WIND_HUNTER", "WIND_HUNTER"],
                ["GUERRILLA_HERALD_LEADER"], ["GLUTTON"]]
            : [["WIND_HUNTER", "WIND_HUNTER"], ["OVERACTING_CHILD"], ["GLUTTON", "WIND_HUNTER"], ["FLASHING_CHEF"]];
        var waves = setup.Stage!.Waves;
        Assert.Equal(expected.Length, waves.Count);
        var signals = new HashSet<string>();
        for (int i = 0; i < waves.Count; i++)
        {
            var wave = waves[i];
            Assert.Equal(6, wave.MaxActiveMainEnemies);
            Assert.Equal(expected[i].Select(id => Monster + id), wave.Enemies.Select(e => e.MonsterId));
            Assert.False(wave.IsReady(i + 1, false, signals));
            Assert.True(wave.IsReady(i + 2, false, signals));
            Assert.True(wave.IsReady(1, true, signals));
        }
        if (emergency)
            Assert.Equal(Monster + "FLASHING_CHEF", waves[0].Enemies[0].DisguiseMonsterId);
    }

    [Theory]
    [InlineData("BFS-TEST", "FANATICAL_DEVOTION")]
    [InlineData("forest-exit", "GLORIOUS_EXPEDITION")]
    [InlineData("BFS-DEMO", "IRON_FIST_MYTH")]
    public void ThirdFloorExitUsesSeededBossAndRefreshLeavesItAlone(string seed, string expected)
    {
        var map = BlackFlowSpireMapGenerator.Generate(seed, 2);
        var initial = BlackFlowSpireStageAssignments.Build(map, "HIVE", "ENCOUNTER.VANTOM_BOSS");
        var boss = initial[map.BossNodeId];
        Assert.Equal(expected, boss.Stage.StageId);
        var repeated = BlackFlowSpireStageAssignments.Build(map, "HIVE", null)[map.BossNodeId];
        Assert.Equal(expected, repeated.Stage.StageId);
        Assert.Equal(boss.Seed, repeated.Seed);
        Assert.Equal(BlackFlowSpireBattleVariant.Boss, boss.Stage.Variant);
        Assert.DoesNotContain(BlackFlowSpireStageCatalog.ForRegion("RO6_3"), stage => stage.IsBoss);
        var refreshed = BlackFlowSpireStageAssignments.BuildRefreshed(map, "HIVE", new StableRandom(map.Seed, 2, "refresh"));
        Assert.DoesNotContain(map.BossNodeId, refreshed.Keys);
        Assert.NotEmpty(refreshed);
        foreach (int id in refreshed.Keys)
        {
            Assert.Equal("RO6_3", BlackFlowSpireStageCatalog.Get(initial[id].Stage.StageId).Region);
            Assert.Equal("RO6_3", BlackFlowSpireStageCatalog.Get(refreshed[id].Stage.StageId).Region);
        }
    }

    [Theory]
    [InlineData(42, "TACTICAL_CROSSBOWMAN")]
    [InlineData(43, "ANTI_ARMOR_INFANTRY")]
    public void IronFistMythSavesBothConditionalReinforcements(int seed, string reinforcement)
    {
        var map = BlackFlowSpireMapGenerator.Generate("hanko", 2);
        var stage = BlackFlowSpireStageCatalog.Get("IRON_FIST_MYTH");
        var version = stage.GetVersion(BlackFlowSpireBattleVariant.Boss);
        var snapshot = stage.CreateSnapshot(BlackFlowSpireBattleVariant.Boss);
        snapshot.UsesCustomFormation = true;
        snapshot.Waves = [.. version.BuildWaves((ulong)seed)];
        map.GetNode(map.BossNodeId).CombatSetup = new()
        {
            Stage = snapshot, Seed = (ulong)seed, EncounterId = snapshot.SourceEncounterId,
            Enemies = [.. version.BuildFormation([], (ulong)seed)]
        };
        var saved = BlackFlowSpireMapJson.Deserialize(BlackFlowSpireMapJson.Serialize(map)).GetNode(map.BossNodeId).CombatSetup!;
        Assert.Equal([Monster + "HANKO", Monster + "TACTICAL_HOUND"], saved.Enemies.Select(e => e.MonsterId));
        var waves = saved.Stage!.Waves;
        Assert.Equal(2, waves.Count);
        Assert.All(waves, wave => Assert.Equal(Monster + "HANKO", wave.WhileAlive));
        Assert.Equal(Monster + reinforcement, Assert.Single(waves[0].Enemies).MonsterId);
        Assert.Equal(Monster + "WAR_GHOST", Assert.Single(waves[1].Enemies).MonsterId);
        var signals = new HashSet<string>();
        Assert.False(waves[0].IsReady(1, false, signals));
        Assert.True(waves[0].IsReady(2, false, signals));
        Assert.False(waves[1].IsReady(8, false, signals));
        signals.Add("HANKO_HALF_HP");
        Assert.True(waves[1].IsReady(1, false, signals));
    }

    [Theory]
    [InlineData(0, "MILITARY_HOUND", true)]
    [InlineData(1, "WATER_SAGE", true)]
    [InlineData(2, "MILITARY_HOUND", false)]
    [InlineData(3, "WATER_SAGE", false)]
    public void MourningIronFistPairsWithHankoAndFreezesBothChoices(int seed, string escort, bool realArmor)
    {
        var map = BlackFlowSpireMapGenerator.Generate("BFS-DEMO", 2);
        var boss = BlackFlowSpireStageAssignments.Build(map, "HIVE", null)[map.BossNodeId];
        map.GetNode(map.BossNodeId).CombatSetup = new()
        {
            EncounterId = boss.EncounterId, Seed = boss.Seed, Stage = boss.Stage,
            Enemies = [.. BlackFlowSpireStageCatalog.Get(boss.Stage.StageId)
                .GetVersion(BlackFlowSpireBattleVariant.Boss).BuildFormation([], boss.Seed)]
        };
        var hunt = BlackFlowSpireStageAssignments.BuildHunt(map)!;
        Assert.Equal("MOURNING_IRON_FIST", hunt.Stage.StageId);
        var version = BlackFlowSpireStageCatalog.Get(hunt.Stage.StageId).GetVersion(hunt.Stage.Variant);
        hunt.Stage.UsesCustomFormation = true;
        hunt.Stage.Waves = [.. version.BuildWaves((ulong)seed)];
        map.HuntSetup = new()
        {
            EncounterId = hunt.EncounterId, Seed = (ulong)seed, Stage = hunt.Stage,
            Special = BlackFlowSpireSpecialEncounter.Hunt, Enemies = [.. version.BuildFormation([], (ulong)seed)]
        };
        var loaded = BlackFlowSpireMapJson.Deserialize(BlackFlowSpireMapJson.Serialize(map));
        var setup = loaded.HuntSetup!;
        Assert.Equal(BlackFlowSpireSpecialEncounter.Hunt, setup.Special);
        Assert.Equal([Monster + "PRESIDENT_HANKO", Monster + escort, Monster + "HOLLOW_PLANT"],
            setup.Enemies.Select(e => e.MonsterId));
        Assert.Equal(Monster + "MORTAR_LEADER", setup.Enemies[2].DisguiseMonsterId);
        var wave = Assert.Single(setup.Stage!.Waves);
        Assert.Equal(Monster + "PRESIDENT_HANKO", wave.WhileAlive);
        Assert.Equal(realArmor, wave.WaitOnArrival);
        var signals = new HashSet<string>();
        Assert.False(wave.IsReady(2, true, signals));
        Assert.True(wave.IsReady(3, false, signals));
        if (realArmor)
            Assert.Equal(Monster + "R11_ASSAULT_ARMOR", Assert.Single(wave.Enemies).MonsterId);
        else
        {
            Assert.Equal([Monster + "MORTAR_GUNNER", Monster + "HOLLOW_PLANT"], wave.Enemies.Select(e => e.MonsterId));
            Assert.Equal(Monster + "R11_ASSAULT_ARMOR", wave.Enemies[1].DisguiseMonsterId);
        }
    }

    [Theory]
    [InlineData(0, "ADVENTURE_SAILOR", "HOLLOW_PLANT", "BRINE_PROMOTER")]
    [InlineData(1, "BRINE_PROMOTER", "HOLLOW_PLANT", "ADVENTURE_SAILOR")]
    [InlineData(4, "ADVENTURE_SAILOR", "BLAST_SEEKER", null)]
    [InlineData(7, "BRINE_PROMOTER", "BLOODY_CHEF", null)]
    public void GloriousExpeditionSavesGoldAndOneReinforcement(int seed, string escort, string reinforcement, string? disguise)
    {
        var map = BlackFlowSpireMapGenerator.Generate("forest-exit", 2);
        var stage = BlackFlowSpireStageCatalog.Get("GLORIOUS_EXPEDITION");
        var version = stage.GetVersion(BlackFlowSpireBattleVariant.Boss);
        var snapshot = stage.CreateSnapshot(BlackFlowSpireBattleVariant.Boss);
        snapshot.UsesCustomFormation = true;
        snapshot.Devices = [.. version.BuildDevices((ulong)seed)];
        snapshot.Waves = [.. version.BuildWaves((ulong)seed)];
        map.GetNode(map.BossNodeId).CombatSetup = new()
        {
            Stage = snapshot, Seed = (ulong)seed, EncounterId = snapshot.SourceEncounterId,
            Enemies = [.. version.BuildFormation([], (ulong)seed)]
        };
        var loaded = BlackFlowSpireMapJson.Deserialize(BlackFlowSpireMapJson.Serialize(map));
        Assert.Equal("GOLD_MISFORTUNE", BlackFlowSpireStageAssignments.BuildHunt(loaded)!.Stage.StageId);
        var setup = loaded.GetNode(loaded.BossNodeId).CombatSetup!;
        Assert.Equal([Monster + "DE_LEON", Monster + escort], setup.Enemies.Select(e => e.MonsterId));
        Assert.Equal("GOLD_BAR", Assert.Single(setup.Stage!.Devices).Id);
        var wave = Assert.Single(setup.Stage.Waves);
        var slot = Assert.Single(wave.Enemies);
        Assert.Equal(Monster + reinforcement, slot.MonsterId);
        Assert.Equal(disguise == null ? null : Monster + disguise, slot.DisguiseMonsterId);
        Assert.Equal(Monster + "DE_LEON", wave.WhileAlive);
        var signals = new HashSet<string>();
        Assert.False(wave.IsReady(1, true, signals));
        Assert.True(wave.IsReady(2, false, signals));
    }

    [Theory]
    [InlineData(0, "SARKAZ_LANCER")]
    [InlineData(1, "SARKAZ_MAGIC_SWORDSMAN_LEADER")]
    public void GoldMisfortuneSavesNoGoldAndOneThirdRoundReinforcement(int seed, string reinforcement)
    {
        var map = BlackFlowSpireMapGenerator.Generate("forest-exit", 2);
        var stage = BlackFlowSpireStageCatalog.Get("GOLD_MISFORTUNE");
        Assert.DoesNotContain(stage, BlackFlowSpireStageCatalog.ForRegion("RO6_3"));
        var version = stage.GetVersion(BlackFlowSpireBattleVariant.Normal);
        var snapshot = stage.CreateSnapshot(BlackFlowSpireBattleVariant.Normal);
        snapshot.UsesCustomFormation = true;
        snapshot.Devices = [.. version.BuildDevices((ulong)seed)];
        snapshot.Waves = [.. version.BuildWaves((ulong)seed)];
        map.HuntSetup = new()
        {
            Stage = snapshot, Seed = (ulong)seed, EncounterId = snapshot.SourceEncounterId,
            Special = BlackFlowSpireSpecialEncounter.Hunt, Enemies = [.. version.BuildFormation([], (ulong)seed)]
        };
        var setup = BlackFlowSpireMapJson.Deserialize(BlackFlowSpireMapJson.Serialize(map)).HuntSetup!;
        Assert.Equal(BlackFlowSpireSpecialEncounter.Hunt, setup.Special);
        Assert.Empty(setup.Stage!.Devices);
        Assert.Equal([Monster + "DE_LEON_CONQUEROR", Monster + "SARKAZ_SENTINEL_LEADER", Monster + "SARKAZ_HEXER"],
            setup.Enemies.Select(e => e.MonsterId));
        var wave = Assert.Single(setup.Stage.Waves);
        Assert.Equal(Monster + "DE_LEON_CONQUEROR", wave.WhileAlive);
        Assert.Equal(Monster + reinforcement, Assert.Single(wave.Enemies).MonsterId);
        var signals = new HashSet<string>();
        Assert.False(wave.IsReady(2, true, signals));
        Assert.True(wave.IsReady(3, false, signals));
    }

    [Theory]
    [InlineData(42, "BLOOD_RAT", "TIACAUH_CHALLENGER", 2)]
    [InlineData(43, "CARRION_STALKER", "TIACAUH_CHAMPION", 3)]
    public void FanaticalDevotionPreservesEscortAndDuelTiming(int seed, string escort, string challenger, int round)
    {
        var map = BlackFlowSpireMapGenerator.Generate("BFS-TEST", 2);
        var stage = BlackFlowSpireStageCatalog.Get("FANATICAL_DEVOTION");
        var version = stage.GetVersion(BlackFlowSpireBattleVariant.Boss);
        var snapshot = stage.CreateSnapshot(BlackFlowSpireBattleVariant.Boss);
        snapshot.UsesCustomFormation = true;
        snapshot.Waves = [.. version.BuildWaves((ulong)seed)];
        map.GetNode(map.BossNodeId).CombatSetup = new()
        {
            Stage = snapshot, Seed = (ulong)seed, EncounterId = snapshot.SourceEncounterId,
            Enemies = [.. version.BuildFormation([], (ulong)seed)]
        };
        var loaded = BlackFlowSpireMapJson.Deserialize(BlackFlowSpireMapJson.Serialize(map));
        Assert.Equal("COLD_EXILE", BlackFlowSpireStageAssignments.BuildHunt(loaded)!.Stage.StageId);
        var setup = loaded.GetNode(loaded.BossNodeId).CombatSetup!;
        Assert.Equal([Monster + "ELBERT", Monster + escort], setup.Enemies.Select(e => e.MonsterId));
        var wave = Assert.Single(setup.Stage!.Waves);
        Assert.Equal(Monster + "ELBERT", wave.WhileAlive);
        Assert.Equal(Monster + challenger, Assert.Single(wave.Enemies).MonsterId);
        var signals = new HashSet<string>();
        Assert.False(wave.IsReady(round - 1, true, signals));
        Assert.True(wave.IsReady(round, false, signals));
    }

    [Theory]
    [InlineData(0, false, "YETI_SQUAD")]
    [InlineData(1, true, "ICEFIELD_BERSERKER")]
    [InlineData(2, false, "YETI_SQUAD")]
    [InlineData(3, true, "BLACKHORN_LULU")]
    public void ColdExileKeepsExplosiveEscortsSeparateAndSavesReinforcement(int seed, bool guard, string reinforcement)
    {
        var map = BlackFlowSpireMapGenerator.Generate("BFS-TEST", 2);
        var stage = BlackFlowSpireStageCatalog.Get("COLD_EXILE");
        Assert.DoesNotContain(stage, BlackFlowSpireStageCatalog.ForRegion("RO6_3"));
        var version = stage.GetVersion(BlackFlowSpireBattleVariant.Normal);
        var snapshot = stage.CreateSnapshot(BlackFlowSpireBattleVariant.Normal);
        snapshot.UsesCustomFormation = true;
        snapshot.Waves = [.. version.BuildWaves((ulong)seed)];
        map.HuntSetup = new()
        {
            Stage = snapshot, Seed = (ulong)seed, EncounterId = snapshot.SourceEncounterId,
            Special = BlackFlowSpireSpecialEncounter.Hunt, Enemies = [.. version.BuildFormation([], (ulong)seed)]
        };
        var setup = BlackFlowSpireMapJson.Deserialize(BlackFlowSpireMapJson.Serialize(map)).HuntSetup!;
        Assert.Equal(BlackFlowSpireSpecialEncounter.Hunt, setup.Special);
        string[] opening = guard
            ? ["HERETIC_ELBERT", "ICEFIELD_GUARD"]
            : ["HERETIC_ELBERT", "FROST_SLUG", "YETI_CASTER"];
        Assert.Equal(opening.Select(id => Monster + id), setup.Enemies.Select(e => e.MonsterId));
        var wave = Assert.Single(setup.Stage!.Waves);
        Assert.Equal(Monster + "HERETIC_ELBERT", wave.WhileAlive);
        Assert.Equal(Monster + reinforcement, Assert.Single(wave.Enemies).MonsterId);
        var signals = new HashSet<string>();
        Assert.False(wave.IsReady(2, true, signals));
        Assert.True(wave.IsReady(3, false, signals));
    }
}
