using BlackFlowSpire.Combat;
using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Stages;

namespace BlackFlowSpire.Tests;

public class ResidentStageTests
{
    [Theory]
    [InlineData("DRY_BRANCH", "SARKAZ_GRUDGEBEARER")]
    [InlineData("FALLEN_LEAVES", "SARKAZ_HEXER")]
    public void StrongholdHasDedicatedSetup(string id, string enemy)
    {
        var definition = Assert.IsAssignableFrom<SpecialStageDefinition>(BlackFlowSpireStageCatalog.Get(id));
        var snapshot = definition.CreateSnapshot(BlackFlowSpireBattleVariant.Normal);
        var setup = new BlackFlowSpireCombatSetup
        {
            Special = BlackFlowSpireSpecialEncounter.Resident, Stage = snapshot, EncounterId = snapshot.SourceEncounterId,
            Enemies = [.. definition.Normal.BuildFormation([], 0)]
        };
        SpecialStageDefinition.ValidateResident(setup, SpecialStageKind.Stronghold);
        Assert.EndsWith(enemy, Assert.Single(setup.Enemies).MonsterId);
        Assert.Equal(Assert.Single(definition.Normal.BuildDevices(0)).Id, Assert.Single(definition.Normal.BuildWaves(0)).Signal);
        Assert.DoesNotContain(definition, BlackFlowSpireStageCatalog.ForRegion(definition.Region));
        Assert.Throws<InvalidDataException>(() => SpecialStageDefinition.ValidateResident(setup, SpecialStageKind.Roamer));
        setup.Special = BlackFlowSpireSpecialEncounter.Hunt;
        Assert.Throws<InvalidDataException>(() => SpecialStageDefinition.ValidateResident(setup));
    }

    [Fact]
    public void AllSixRoamingBattlesAreStableAndOutsideTheFloorPool()
    {
        var map = MapFixture.Create();
        var chosen = new HashSet<string>();
        for (int i = 0; i < 256; i++)
        {
            var salt = $"resident-combat/v1/roamer/{i}";
            var a = SpecialStageDefinition.Pick(map, SpecialStageKind.Roamer, salt);
            var b = SpecialStageDefinition.Pick(map, SpecialStageKind.Roamer, salt);
            Assert.Equal(a.Seed, b.Seed);
            Assert.Equal(a.Stage.VersionId, b.Stage.VersionId);
            chosen.Add(a.Stage.VersionId);
            var stage = BlackFlowSpireStageCatalog.Get(a.Stage.StageId);
            Assert.DoesNotContain(stage, BlackFlowSpireStageCatalog.ForRegion(stage.Region));
            var v = stage.GetVersion(a.Stage.Variant);
            var enemies = v.BuildFormation([], a.Seed);
            v.ValidateFormation(enemies);
            foreach (var wave in v.BuildWaves(a.Seed)) wave.Validate();
            if (a.Stage.VersionId == "ro6_t_9_b")
                Assert.Contains(enemies, e => e.MonsterId.EndsWith("GUERRILLA_MINER"));
        }
        Assert.Equal(["ro6_t_8", "ro6_t_8_b", "ro6_t_8_c", "ro6_t_9", "ro6_t_9_b", "ro6_t_9_c"], chosen.Order());
    }

    [Fact]
    public void MinerLosingAllThirtyHpCostsNeitherObjectiveLifeNorShield()
    {
        var health = new CombatHealth();
        health.RecordLoss(12, isPlayer: false);
        health.RecordLoss(18, isPlayer: false);
        Assert.Equal((0, 0), health.GetLosses(100, 10, shield: 2, loveGrassCount: 1));
        health.RecordLoss(15, isPlayer: true);
        Assert.Equal((1, 0), health.GetLosses(100, 10));
    }
}
