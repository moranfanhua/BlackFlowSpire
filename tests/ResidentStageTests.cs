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
}
