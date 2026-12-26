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
}
