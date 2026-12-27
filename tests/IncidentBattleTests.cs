using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Incidents;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Serialization;
using BlackFlowSpire.Stages;

namespace BlackFlowSpire.Tests;

public class IncidentBattleTests
{
    [Theory]
    [InlineData("bat2", 1, 3, "ro6_t_2")]
    [InlineData("bat1", 1, 3, "ro6_t_1")]
    [InlineData("bat3", 1, 3, "ro6_t_3")]
    [InlineData("bat3", 2, 5, "ro6_e_t_3")]
    [InlineData("bat4", 1, 3, "ro6_t_4")]
    [InlineData("bat4", 2, 5, "ro6_e_t_4")]
    [InlineData("bat5", 3, 5, "ro6_t_5")]
    [InlineData("bat5", 7, 9, "ro6_e_t_5")]
    public void FightInPlaceSurvivesSaveAndCompletesOnce(string id, int stage, int action, string version) =>
        VerifyFight(id, stage, action, version, "test");

    private static void VerifyFight(string id, int stage, int action, string version, string stream)
    {
        var map = MapFixture.Create();
        map.GetNode(7).Content = BlackFlowSpireNodeContent.Event;
        map.PositionNodeId = 7;
        map.GetNode(7).Kind = BlackFlowSpireNodeKind.Event;
        var incident = new BlackFlowSpireIncidentProgress(id, stage, []);
        var progress = new BlackFlowSpireExplorationProgress
        {
            StepsTaken = 4, ActionPointsRemaining = 6, PendingNodeId = 7, IncidentProgress = incident
        };
        var option = BlackFlowSpireIncidentRegistry.Get(id).Stages[stage].Single(c => c.Id == action);
        var assignment = IncidentBattle.Select(map, option, new StableRandom(map.Seed, map.ActIndex, stream));
        var snapshot = assignment.Stage;
        Assert.Equal(version, snapshot.VersionId);
        var battle = BlackFlowSpireStageCatalog.Get(snapshot.StageId).GetVersion(snapshot.Variant);
        snapshot.Waves = [.. battle.BuildWaves(assignment.Seed)];
        snapshot.Gauges = [.. battle.Gauges];
        snapshot.Devices = [.. battle.BuildDevices(assignment.Seed)];
        var result = IncidentBattle.Prepare(map, progress, incident, option, new()
        {
            Stage = snapshot, Seed = assignment.Seed, EncounterId = assignment.EncounterId,
            Enemies = [.. battle.BuildFormation([], assignment.Seed)]
        });
        Assert.True(result.RequiresRoom);
        Assert.False(BlackFlowSpireIncidentRules.IsPending(map, progress));
        Assert.Equal(6, progress.ActionPointsRemaining);
        Assert.Equal(4, progress.StepsTaken);
        var restored = BlackFlowSpireMapJson.Deserialize(BlackFlowSpireMapJson.Serialize(map));
        var room = restored.GetNode(7).CombatSetup!;
        Assert.Equal(id, room.Incident!.EventId);
        Assert.Equal(action, room.Incident.SelectedChoices.Last());
        Assert.Equal(BlackFlowSpireSpecialEncounter.None, room.Special);
        Assert.Equal(version, room.Stage!.VersionId);
        Assert.True(BlackFlowSpireTravelRules.CompleteEncounter(restored, progress));
        Assert.False(BlackFlowSpireTravelRules.CompleteEncounter(restored, progress));
        Assert.Equal(BlackFlowSpireNodeContent.Empty, restored.GetNode(7).Content);
        Assert.Null(restored.GetNode(7).CombatSetup);
    }

    [Theory]
    [InlineData(false, "bat6")]
    [InlineData(true, "bat6b")]
    public void HollowDrawsOnlyFromNextFloorAndNeverOnLastFloor(bool portal, string id)
    {
        var map = MapFixture.Create();
        map.IsPortal = portal;
        var behavior = BlackFlowSpireIncidentRegistry.Get(id);
        Assert.True(behavior.IsEligible(map, new HashSet<string>()));
        Assert.False(behavior.IsEligible(map, new HashSet<string> { id }));
        foreach (var scene in new[] { 5, 11, 16, 21 })
        {
            var choice = Assert.Single(behavior.Stages[scene]);
            var stage = IncidentBattle.Select(map, choice, new StableRandom(map.Seed, 1, "hollow")).Stage;
            Assert.Equal(BlackFlowSpireBattleVariant.Normal, stage.Variant);
            Assert.Equal("RO6_3", BlackFlowSpireStageCatalog.Get(stage.StageId).Region);
        }
        map.ActIndex = 4;
        Assert.False(behavior.IsEligible(map, new HashSet<string>()));
    }

    [Fact]
    public void BlackBirthUsesFourIndependentNormalVersions()
    {
        var map = MapFixture.Create();
        var options = BlackFlowSpireIncidentRegistry.Get("normal2").Stages[0];
        Assert.True(options[0].RequiresCageController);
        Assert.Equal(209, options[0].Reward.FixedCollectible);
        Assert.Equal(0, options[2].TargetLifeCost(1));
        Assert.Equal(1, options[2].TargetLifeCost(2));
        Assert.Equal(3, options[2].TargetLifeCost(9));
        var versions = new HashSet<string>();
        for (int i = 0; i < 128; i++)
        {
            var stage = IncidentBattle.Select(map, options[1], new StableRandom(map.Seed, map.ActIndex, $"birth/{i}")).Stage;
            Assert.Equal(BlackFlowSpireBattleVariant.Normal, stage.Variant);
            if (versions.Add(stage.VersionId))
                VerifyFight("normal2", 0, 2, stage.VersionId, $"birth/{i}");
        }
        Assert.Equal(new[] { "ro6_t_13", "ro6_t_14", "ro6_t_15", "ro6_t_16" }, versions.Order());
        var inventory = new BlackFlowSpireCollectibleInventory();
        Assert.Equal(1m, BlackFlowSpireCollectibleRules.HoundAttackMultiplier(inventory));
        inventory.OwnedIds.Add(BlackFlowSpireCollectibleCatalog.Find(209)!.Id);
        Assert.Equal(0.5m, BlackFlowSpireCollectibleRules.HoundAttackMultiplier(inventory));
    }
}
