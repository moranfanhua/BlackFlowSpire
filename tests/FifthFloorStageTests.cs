using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Serialization;
using BlackFlowSpire.Stages;

namespace BlackFlowSpire.Tests;

public sealed class FifthFloorStageTests
{
    private const string Prefix = "MONSTER.BLACK_FLOW_SPIRE_MONSTER_";

    private static BlackFlowSpireCombatSetup RoundTrip(string id, bool emergency, ulong seed = 42)
    {
        var stage = BlackFlowSpireStageCatalog.Get(id);
        Assert.Contains(stage, BlackFlowSpireStageCatalog.ForRegion("RO6_5"));
        var variant = emergency ? BlackFlowSpireBattleVariant.Emergency : BlackFlowSpireBattleVariant.Normal;
        var version = stage.GetVersion(variant);
        var snapshot = stage.CreateSnapshot(variant);
        snapshot.UsesCustomFormation = true;
        snapshot.Waves = [.. version.BuildWaves(seed)];
        var map = MapFixture.Create(emergency ? BlackFlowSpireNodeContent.EliteCombat : BlackFlowSpireNodeContent.NormalCombat);
        map.ActIndex = 4;
        map.GetNode(7).CombatSetup = new()
        {
            Stage = snapshot, Seed = seed, EncounterId = snapshot.SourceEncounterId,
            Enemies = [.. version.BuildFormation([], seed)]
        };
        var result = BlackFlowSpireMapJson.Deserialize(BlackFlowSpireMapJson.Serialize(map)).GetNode(7).CombatSetup!;
        Assert.Equal(variant, result.Stage!.Variant);
        Assert.Equal(id, result.Stage.StageId);
        Assert.Equal(seed, result.Seed);
        Assert.Equal(version.BuildFormation([], seed), result.Enemies);
        return result;
    }

    private static void Roster(IEnumerable<BlackFlowSpireEnemySlot> slots, params string[] ids) =>
        Assert.Equal(ids.Select(id => Prefix + id), slots.Select(slot => slot.MonsterId));

    private static void CheckWave(BlackFlowSpireBattleWave wave, int round, params string[] ids)
    {
        Roster(wave.Enemies, ids);
        var signals = new HashSet<string>();
        Assert.True(wave.IsReady(1, true, signals));
        Assert.False(wave.IsReady(round == 0 ? 99 : round - 1, false, signals));
        if (round > 0) Assert.True(wave.IsReady(round, false, signals));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OneStepAwaySchedulesTheWallAndCapsEmergencyReinforcements(bool emergency)
    {
        var setup = RoundTrip("ONE_STEP_AWAY", emergency);
        Roster(setup.Enemies, emergency ? "WANDERING_DEADWOOD" : "CABBAGE_GRASS", "ASH_ARTWORK");
        var waves = setup.Stage!.Waves;
        Assert.Equal(emergency ? 2 : 1, waves.Count);
        CheckWave(waves[0], emergency ? 2 : 3, "TREE_WALL");
        if (!emergency) return;
        CheckWave(waves[1], 4, "CABBAGE_GRASS");
        Assert.All(waves, w => Assert.Equal(3, w.MaxActiveMainEnemies));
    }

    [Fact]
    public void MaterialDesiresReservesTheStatueAndMachinesForEmergency()
    {
        var normal = RoundTrip("MATERIAL_DESIRES", false);
        Roster(normal.Enemies, "SANKTA_EYE", "SANKTA_FIN");
        CheckWave(Assert.Single(normal.Stage!.Waves), 0, "SANKTA_CLAW", "SANKTA_WING");
        var emergency = RoundTrip("MATERIAL_DESIRES", true);
        Roster(emergency.Enemies, "SANKTA_EYE", "SANKTA_FIN", "SAINT_STATUE");
        CheckWave(Assert.Single(emergency.Stage!.Waves), 0, "MATERIAL_ANTAGONIST", "SWAMP_SEARCHLIGHT");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void UnpaidWagesKeepsDisguisesAndOrdersIndependent(bool emergency)
    {
        for (ulong seed = 0; seed < 8; seed++)
        {
            var setup = RoundTrip("UNPAID_WAGES", emergency, seed);
            bool groupB = (seed & 1) != 0;
            string template = groupB ? "BLADEHELM_ELITE_KNIGHT" : "NAMELESS_ELITE_KNIGHT";
            int fake = (seed & 2) == 0 ? 1 : 0;
            Assert.Equal(Prefix + "HOLLOW_PLANT", setup.Enemies[fake].MonsterId);
            Assert.Equal(Prefix + template, setup.Enemies[fake].DisguiseMonsterId);
            string real = emergency ? (groupB ? "ROARING_ELITE_KNIGHT" : "BLOODBOIL_ELITE_KNIGHT") : template;
            Assert.Equal(Prefix + real, setup.Enemies[1 - fake].MonsterId);
            var wave = Assert.Single(setup.Stage!.Waves);
            Assert.True(wave.WaitForClear);
            int first = (seed & 4) == 0 ? 0 : 1;
            if (emergency)
            {
                Assert.Equal(Prefix + "CORRUPTED_KNIGHT", wave.Enemies[first].MonsterId);
                Assert.Equal(Prefix + "WITHERED_KNIGHT", wave.Enemies[1 - first].MonsterId);
                Assert.All(wave.Enemies, slot => Assert.Null(slot.DisguiseMonsterId));
            }
            else
            {
                Assert.Equal(Prefix + (groupB ? "CORRUPTED_KNIGHT" : "WITHERED_KNIGHT"), wave.Enemies[first].MonsterId);
                Assert.Equal(Prefix + (groupB ? "WITHERED_KNIGHT" : "CORRUPTED_KNIGHT"), wave.Enemies[1 - first].DisguiseMonsterId);
            }
        }
    }

    [Fact]
    public void WineLikeWaterLeavesSailorSummonsToTheBoatswain()
    {
        var normal = RoundTrip("WINE_LIKE_WATER", false);
        Roster(normal.Enemies, "VETERAN_SAILOR", "OMEN_FIN");
        CheckWave(Assert.Single(normal.Stage!.Waves), 0, "SALTFIN", "BLAST_DEVOTEE");
        var emergency = RoundTrip("WINE_LIKE_WATER", true);
        Roster(emergency.Enemies, "HORRIFIC_CHEF", "BLAST_DEVOTEE");
        CheckWave(Assert.Single(emergency.Stage!.Waves), 0, "SINGING_BOATSWAIN");
    }

    [Fact]
    public void JungleLawSeparatesTheTwoBoarsAndDelaysTheLastMouse()
    {
        var normal = RoundTrip("JUNGLE_LAW", false);
        Roster(normal.Enemies, "FIELD_MOUSE", "FIERCE_BOAR");
        Assert.Collection(normal.Stage!.Waves,
            w => CheckWave(w, 3, "URSUS_WAR_CASTER"),
            w => CheckWave(w, 0, "FIELD_MOUSE_WARRIOR"));
        var emergency = RoundTrip("JUNGLE_LAW", true);
        Roster(emergency.Enemies, "FIELD_MOUSE_WARRIOR", "RAGING_BOAR");
        CheckWave(Assert.Single(emergency.Stage!.Waves), 0, "STONE_CROWN", "URSUS_WAR_CASTER");
    }

    [Fact]
    public void OverbreedingLeavesGrowthsAndDronesToTheirSummoners()
    {
        var normal = RoundTrip("OVERBREEDING", false);
        Roster(normal.Enemies, "MUTANT_SAND_BEAST", "TACTICAL_CROSSBOWMAN");
        CheckWave(Assert.Single(normal.Stage!.Waves), 0, "MUTANT_ROCK_SPIDER", "ANTI_ARMOR_INFANTRY");
        var emergency = RoundTrip("OVERBREEDING", true);
        Roster(emergency.Enemies, "MUTANT_ROCK_SPIDER", "TACTICAL_DEFENDER");
        CheckWave(Assert.Single(emergency.Stage!.Waves), 0, "GIANT_MUTANT_ROCK_SPIDER", "WAR_GHOST");
    }

    [Theory]
    [InlineData(0, "LEGENDARY_CONVICT", "DANGEROUS_CASTER_PRISONER", "WOODSPLITTER", 3)]
    [InlineData(1, "R11A_ASSAULT_ARMOR", "SET_DESIGNER", "GANG_BOMBARDIER_LEADER", 0)]
    [InlineData(2, "BRAVE_PALADIRUS", "ARCLIGHT_CAPTAIN", "WATER_MASTER", 3)]
    [InlineData(3, "TIACAUH_CHAMPION", "BLOODTHIRSTY_CASTER", "SUN_CHASING_TREE", 3)]
    [InlineData(4, "EARTHSHAKER", "NOURISHED_CRAWLER", "URSUS_WAR_CASTER", 0)]
    [InlineData(5, "BLACKHORN_LULU", "GLUTTON", "SANKTA_ASCENDANT", 0)]
    [InlineData(6, "ENRAGED_HOST_LEADER", "SET_DESIGNER", "SUN_CHASING_TREE", 3)]
    [InlineData(7, "MATTEO_GUARD", "WOODSPLITTER", "URSUS_WAR_CASTER", 0)]
    public void SoulRestKeepsThePairAndItsReinforcementAcrossReloads(int group, string first, string second,
        string reinforcement, int round)
    {
        var normal = RoundTrip("SOUL_REST", false, (ulong)group);
        var emergency = RoundTrip("SOUL_REST", true, (ulong)group + 8);
        Roster(normal.Enemies, first, second);
        Assert.Empty(normal.Stage!.Waves);
        Assert.Equal(normal.Enemies, emergency.Enemies);
        var wave = Assert.Single(emergency.Stage!.Waves);
        CheckWave(wave, round, reinforcement);
        if (round > 0) Assert.Equal(3, wave.MaxActiveMainEnemies);
        else Assert.Null(wave.MaxActiveMainEnemies);
    }

    [Fact]
    public void SpinyDisasterKeepsTheShellPairTogetherAndReloadsAfterTheSniper()
    {
        var normal = RoundTrip("SPINY_DISASTER", false);
        Roster(normal.Enemies, "NOURISHED_RUNNER", "NOURISHED_CRAWLER");
        CheckWave(Assert.Single(normal.Stage!.Waves), 0, "MICROCORE_DEPOSITOR", "IRIDESCENT_TIDECALLER");
        var emergency = RoundTrip("SPINY_DISASTER", true);
        Roster(emergency.Enemies, "ELITE_SANCTUM_SNIPER", "SENIOR_SANCTUM_CARETAKER", "NOURISHED_CRAWLER");
        CheckWave(Assert.Single(emergency.Stage!.Waves), 0,
            "MICROCORE_DEPOSITOR", "IRIDESCENT_TIDECALLER", "WIND_HUNTER");
    }

    [Fact]
    public void FifthFloorRegularPoolContainsAllNinePairs()
    {
        var pool = BlackFlowSpireStageCatalog.ForRegion("RO6_5");
        Assert.Equal(9, pool.Count);
        foreach (var stage in pool)
        {
            Assert.Equal("ENCOUNTER.INKLETS_NORMAL", stage.GetVersion(BlackFlowSpireBattleVariant.Normal).SourceEncounterId);
            Assert.Equal("ENCOUNTER.INKLETS_NORMAL", stage.GetVersion(BlackFlowSpireBattleVariant.Emergency).SourceEncounterId);
        }
    }

    [Fact]
    public void FifthFloorBossRequiresCadejoDefeatBeforeHoundsAndThreeSeparateIncarnations()
    {
        var map = MapFixture.Create();
        map.ActIndex = 4;
        var entry = BlackFlowSpireStageAssignments.Build(map, "GLORY", null)[map.BossNodeId];
        Assert.Equal("NO_PEACE", entry.Stage.StageId);
        Assert.Equal(BlackFlowSpireBattleVariant.Boss, entry.Stage.Variant);
        var boss = BlackFlowSpireStageCatalog.Get(entry.Stage.StageId).GetVersion(entry.Stage.Variant);
        entry.Stage.UsesCustomFormation = true;
        entry.Stage.Waves = [.. boss.BuildWaves(entry.Seed)];
        map.GetNode(map.BossNodeId).CombatSetup = new()
        {
            Stage = entry.Stage, Seed = entry.Seed, EncounterId = entry.EncounterId,
            Enemies = [.. boss.BuildFormation([], entry.Seed)]
        };
        var setup = BlackFlowSpireMapJson.Deserialize(BlackFlowSpireMapJson.Serialize(map))
            .GetNode(map.BossNodeId).CombatSetup!;
        Roster(setup.Enemies, "CADEJO", "RABID_HOUND_PRO");
        var waves = setup.Stage!.Waves;
        Assert.Equal(4, waves.Count);
        Roster(waves[0].Enemies, "HOUND_PROTO", "HOUND_PROTO");
        var signals = new HashSet<string>();
        Assert.False(waves[0].IsReady(10, true, signals));
        Assert.False(waves[0].IsReady(10, false, signals));
        signals.Add("CADEJO_DEFEATED");
        Assert.True(waves[0].IsReady(9, false, signals));
        Assert.True(waves[0].IsReady(9, true, signals));
        foreach (var wave in waves.Skip(1)) CheckWave(wave, 0, "PAIN_INCARNATION");

        map.IsPortal = true;
        var portal = BlackFlowSpireStageAssignments.Build(map, "GLORY", "ENCOUNTER.QUEEN_BOSS");
        Assert.Equal("QUEEN", portal[map.BossNodeId].Stage.StageId);
    }

    [Fact]
    public void HowlGivesRemainderToFirstLivingSeats()
    {
        Assert.Equal(new[] { 6, 5, 5 }, Enumerable.Range(0, 3)
            .Select(i => Stages.Definitions.NoPeaceStage.HowlShare(16, 3, i)));
    }

    [Fact]
    public void NoPeacePairsWithPainSubsidesOutsideTheRegularPool()
    {
        var map = BlackFlowSpireMapGenerator.Generate("fifth-hunt", 4);
        var boss = BlackFlowSpireStageAssignments.Build(map, "GLORY", null)[map.BossNodeId];
        var definition = Assert.IsAssignableFrom<Abstract.Stages.BlackFlowSpireBossStageDefinition>(
            BlackFlowSpireStageCatalog.Get(boss.Stage.StageId));
        Assert.Equal("PAIN_SUBSIDES", definition.HuntStageId);
        map.GetNode(map.BossNodeId).CombatSetup = new()
        {
            EncounterId = boss.EncounterId, Seed = boss.Seed, Stage = boss.Stage,
            Enemies = [.. definition.Boss.BuildFormation([], boss.Seed)]
        };
        var hunt = BlackFlowSpireStageAssignments.BuildHunt(map)!;
        Assert.Equal("PAIN_SUBSIDES", hunt.Stage.StageId);
        Assert.Equal(BlackFlowSpireBattleVariant.Normal, hunt.Stage.Variant);
        Assert.Equal(hunt.Seed, BlackFlowSpireStageAssignments.BuildHunt(map)!.Seed);
        Assert.DoesNotContain(BlackFlowSpireStageCatalog.Get(hunt.Stage.StageId),
            BlackFlowSpireStageCatalog.ForRegion("RO6_5"));
        map.IsPortal = true;
        Assert.Null(BlackFlowSpireStageAssignments.BuildHunt(map));
    }

    [Fact]
    public void PainSubsidesFreezesEveryEscortSupportAndDisguiseAcrossSaves()
    {
        string[] escorts = ["FRENZIED_CARRION_STALKER", "DUBLINN_EVOCATOR_LEADER",
            "DUBLINN_FLAME_GUARD_ELITE", "MEAL_TERMINAL_PROTOTYPE"];
        string[] supports = ["LONDINIUM_CANNON", "HOUND_PROTO", "DUBLINN_EVOCATOR_LEADER"];
        var map = MapFixture.Create();
        map.ActIndex = 4;
        for (int seed = 0; seed < 24; seed++)
        {
            var stage = BlackFlowSpireStageAssignments.BuildHunt(map)!.Stage;
            var version = BlackFlowSpireStageCatalog.Get(stage.StageId).GetVersion(stage.Variant);
            stage.UsesCustomFormation = true;
            stage.Waves = [.. version.BuildWaves((ulong)seed)];
            map.HuntSetup = new()
            {
                EncounterId = stage.SourceEncounterId, Seed = (ulong)seed, Stage = stage,
                Special = BlackFlowSpireSpecialEncounter.Hunt,
                Enemies = [.. version.BuildFormation([], (ulong)seed)]
            };
            var setup = BlackFlowSpireMapJson.Deserialize(BlackFlowSpireMapJson.Serialize(map)).HuntSetup!;
            Assert.Equal(BlackFlowSpireSpecialEncounter.Hunt, setup.Special);
            Assert.Equal((ulong)seed, setup.Seed);
            Roster(setup.Enemies, "CADEJO", escorts[seed % 4], "HOLLOW_PLANT");
            Assert.Equal(Prefix + "LONDINIUM_CANNON", setup.Enemies[2].DisguiseMonsterId);
            var waves = setup.Stage!.Waves;
            Assert.Equal(4, waves.Count);
            Roster(waves[0].Enemies, "HOUND_PROTO", supports[seed / 8]);
            Assert.Equal(4, waves[0].MaxActiveMainEnemies);
            var signals = new HashSet<string>();
            Assert.False(waves[0].IsReady(10, true, signals));
            signals.Add("CADEJO_DEFEATED");
            Assert.True(waves[0].IsReady(1, false, signals));
            bool disguised = (seed & 4) != 0;
            CheckWave(waves[1], 0, "PAIN_INCARNATION", disguised ? "HOLLOW_PLANT" : "SANKTA_ASCENDANT");
            Assert.Equal(disguised ? Prefix + "RUNAWAY_REPAIR_ASSISTANT" : null, waves[1].Enemies[1].DisguiseMonsterId);
            foreach (var wave in waves.Skip(2)) CheckWave(wave, 0, "PAIN_INCARNATION");
        }
    }
}
