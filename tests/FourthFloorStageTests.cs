using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Serialization;
using BlackFlowSpire.Stages;

namespace BlackFlowSpire.Tests;

public sealed class FourthFloorStageTests
{
    private const string Monster = "MONSTER.BLACK_FLOW_SPIRE_MONSTER_";

    private static BlackFlowSpireCombatSetup RoundTrip(string id, BlackFlowSpireNodeContent content,
        BlackFlowSpireBattleVariant variant)
    {
        var map = BlackFlowSpireMapGenerator.Generate(id, 3);
        var assignments = BlackFlowSpireStageAssignments.Build(map, "HIVE", "ENCOUNTER.VANTOM_BOSS");
        var node = map.Nodes.First(n => n.Content == content);
        Assert.Equal(variant, assignments[node.Id].Stage.Variant);
        Assert.Equal("RO6_4", BlackFlowSpireStageCatalog.Get(assignments[node.Id].Stage.StageId).Region);
        var stage = BlackFlowSpireStageCatalog.Get(id);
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
        Assert.Equal(id, setup.Stage!.StageId);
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
        return setup;
    }

    [Theory]
    [InlineData(BlackFlowSpireNodeContent.NormalCombat, BlackFlowSpireBattleVariant.Normal)]
    [InlineData(BlackFlowSpireNodeContent.EliteCombat, BlackFlowSpireBattleVariant.Emergency)]
    public void FutureSightPreservesFormationAndWaveTiming(BlackFlowSpireNodeContent content,
        BlackFlowSpireBattleVariant variant)
    {
        var setup = RoundTrip("FUTURE_SIGHT", content, variant);
        var emergency = variant == BlackFlowSpireBattleVariant.Emergency;
        Assert.Equal([Monster + "SPICY_COLA", Monster + (emergency ? "TOASTED_ROTOR" : "WIND_HUNTER")],
            setup.Enemies.Select(e => e.MonsterId));
        var wave = Assert.Single(setup.Stage!.Waves);
        string[] expected = emergency ? [Monster + "JAM_TOASTER", Monster + "AIR_AMBULANCE"] : [Monster + "JAM_TOASTER"];
        Assert.Equal(expected, wave.Enemies.Select(e => e.MonsterId));
        var signals = new HashSet<string>();
        Assert.False(wave.IsReady(2, false, signals));
        Assert.Equal(!emergency, wave.IsReady(3, false, signals));
        Assert.True(wave.IsReady(1, true, signals));
    }

    [Theory]
    [InlineData(BlackFlowSpireNodeContent.NormalCombat, BlackFlowSpireBattleVariant.Normal)]
    [InlineData(BlackFlowSpireNodeContent.EliteCombat, BlackFlowSpireBattleVariant.Emergency)]
    public void PlantationHorrorOnlyReinforcesEmergencyWithTwoAshConstructs(BlackFlowSpireNodeContent content,
        BlackFlowSpireBattleVariant variant)
    {
        var setup = RoundTrip("PLANTATION_HORROR", content, variant);
        var emergency = variant == BlackFlowSpireBattleVariant.Emergency;
        string[] opening = emergency
            ? ["SCORCH_CORE", "CABBAGE_GRASS", "CABBAGE_GRASS"]
            : ["CABBAGE_GRASS", "SCORCH_CORE"];
        Assert.Equal(opening.Select(id => Monster + id), setup.Enemies.Select(e => e.MonsterId));
        var wave = Assert.Single(setup.Stage!.Waves);
        string[] expected = emergency ? ["ASH_CONSTRUCT", "ASH_CONSTRUCT"] : ["WANDERING_DEADWOOD"];
        Assert.Equal(expected.Select(id => Monster + id), wave.Enemies.Select(e => e.MonsterId));
        var signals = new HashSet<string>();
        Assert.False(wave.IsReady(1, false, signals));
        Assert.Equal(emergency, wave.IsReady(2, false, signals));
        Assert.True(wave.IsReady(3, false, signals));
        Assert.True(wave.IsReady(1, true, signals));
    }

    [Theory]
    [InlineData(BlackFlowSpireNodeContent.NormalCombat, BlackFlowSpireBattleVariant.Normal)]
    [InlineData(BlackFlowSpireNodeContent.EliteCombat, BlackFlowSpireBattleVariant.Emergency)]
    public void TakingSidesStartsWithHeraldOnlyInEmergency(BlackFlowSpireNodeContent content,
        BlackFlowSpireBattleVariant variant)
    {
        var setup = RoundTrip("TAKING_SIDES", content, variant);
        var emergency = variant == BlackFlowSpireBattleVariant.Emergency;
        const string herald = Monster + "IMPERIAL_ARTILLERY_HERALD";
        const string beast = Monster + "VICIOUS_BEAST";
        const string pilot = Monster + "STREET_PILOT";
        string[] opening = emergency ? [herald, beast] : [beast, pilot];
        Assert.Equal(opening, setup.Enemies.Select(e => e.MonsterId));
        var wave = Assert.Single(setup.Stage!.Waves);
        Assert.Equal(emergency ? pilot : herald, Assert.Single(wave.Enemies).MonsterId);
        var signals = new HashSet<string>();
        Assert.False(wave.IsReady(2, false, signals));
        Assert.Equal(emergency, wave.IsReady(3, false, signals));
        Assert.True(wave.IsReady(1, true, signals));
    }

    [Theory]
    [InlineData(BlackFlowSpireNodeContent.NormalCombat, BlackFlowSpireBattleVariant.Normal)]
    [InlineData(BlackFlowSpireNodeContent.EliteCombat, BlackFlowSpireBattleVariant.Emergency)]
    public void BirthRiteOrdersSniperBeforeCaretakerAndKeepsSecondWaveSeparate(
        BlackFlowSpireNodeContent content, BlackFlowSpireBattleVariant variant)
    {
        var setup = RoundTrip("BIRTH_RITE", content, variant);
        var emergency = variant == BlackFlowSpireBattleVariant.Emergency;
        const string sniper = Monster + "SANCTUM_SNIPER";
        const string caretaker = Monster + "SANCTUM_CARETAKER";
        string[] opening = emergency ? [sniper, caretaker] : [Monster + "PATHFINDER_WARRIOR", sniper];
        Assert.Equal(opening, setup.Enemies.Select(e => e.MonsterId));
        var wave = Assert.Single(setup.Stage!.Waves);
        string[] reinforcements = emergency
            ? [Monster + "PATHFINDER_DEMOLISHER", Monster + "SARKAZ_PARADOX_AGENT"]
            : [caretaker];
        Assert.Equal(reinforcements, wave.Enemies.Select(e => e.MonsterId));
        var signals = new HashSet<string>();
        Assert.False(wave.IsReady(1, false, signals));
        Assert.Equal(!emergency, wave.IsReady(2, false, signals));
        Assert.True(wave.IsReady(1, true, signals));
    }

    [Theory]
    [InlineData(BlackFlowSpireNodeContent.NormalCombat, BlackFlowSpireBattleVariant.Normal)]
    [InlineData(BlackFlowSpireNodeContent.EliteCombat, BlackFlowSpireBattleVariant.Emergency)]
    public void ViolentEscortReservesMirrorGuardAndRoadrollerForEmergency(
        BlackFlowSpireNodeContent content, BlackFlowSpireBattleVariant variant)
    {
        var setup = RoundTrip("VIOLENT_ESCORT", content, variant);
        var emergency = variant == BlackFlowSpireBattleVariant.Emergency;
        const string member = Monster + "RHINE_LAB_DEFENSE_MEMBER";
        const string guard = Monster + "TRIMOUNTS_CITY_GUARD";
        string[] opening = emergency
            ? [guard, Monster + "ARCLIGHT_MIRROR_GUARD"]
            : [member, Monster + "ARCLIGHT_VANGUARD"];
        Assert.Equal(opening, setup.Enemies.Select(e => e.MonsterId));
        var wave = Assert.Single(setup.Stage!.Waves);
        string[] reinforcements = emergency ? [member, Monster + "MASS_PRODUCED_ROADROLLER"] : [guard];
        Assert.Equal(reinforcements, wave.Enemies.Select(e => e.MonsterId));
        var signals = new HashSet<string>();
        Assert.False(wave.IsReady(2, false, signals));
        Assert.Equal(!emergency, wave.IsReady(3, false, signals));
        Assert.True(wave.IsReady(1, true, signals));
    }

    [Theory]
    [InlineData(BlackFlowSpireNodeContent.NormalCombat, BlackFlowSpireBattleVariant.Normal)]
    [InlineData(BlackFlowSpireNodeContent.EliteCombat, BlackFlowSpireBattleVariant.Emergency)]
    public void ColdNightLongKnivesOrdersVehiclesFirstAndWaitsForEmergencyPassengers(
        BlackFlowSpireNodeContent content, BlackFlowSpireBattleVariant variant)
    {
        var setup = RoundTrip("COLD_NIGHT_LONG_KNIVES", content, variant);
        var emergency = variant == BlackFlowSpireBattleVariant.Emergency;
        const string edge = Monster + "FROST_EDGE";
        const string warden = Monster + "ICEFIELD_WARDEN";
        string[] opening = emergency
            ? [Monster + "YUE_CHANGCHEN", edge, warden]
            : [Monster + "BEACH_BUGGY", edge];
        Assert.Equal(opening, setup.Enemies.Select(e => e.MonsterId));
        var wave = Assert.Single(setup.Stage!.Waves);
        string[] reinforcements = emergency
            ? [Monster + "YETI_ICEBREAKER", Monster + "EARTHSHAKER", warden]
            : [warden];
        Assert.Equal(reinforcements, wave.Enemies.Select(e => e.MonsterId));
        var signals = new HashSet<string>();
        Assert.False(wave.IsReady(2, false, signals));
        Assert.Equal(!emergency, wave.IsReady(3, false, signals));
        Assert.True(wave.IsReady(1, true, signals));
    }
}
