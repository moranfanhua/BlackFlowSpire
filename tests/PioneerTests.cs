using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Collectibles.Definitions;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Tests;

public class PioneerTests
{
    [Fact]
    public void HuntsForceOneStackPerVictoryAndHuntMarkRemainsOptional()
    {
        var inventory = new BlackFlowSpireCollectibleInventory();
        var progress = new BlackFlowSpireExplorationProgress();
        Assert.False(Collectible142Behavior.CompleteHunt(progress, inventory));
        for (int i = 1; i <= 2; i++)
        {
            progress.HuntPhase = BlackFlowSpireHuntPhase.InBattle;
            Assert.True(Collectible142Behavior.CompleteHunt(progress, inventory));
            Assert.False(Collectible142Behavior.CompleteHunt(progress, inventory));
            Assert.Equal(i, inventory.PioneerStacks);
            Assert.Single(inventory.OwnedIds);
            Assert.True(inventory.Has(142));
            Assert.False(inventory.Has(209));
        }
        Assert.Equal(1.4m, Collectible142Behavior.HoundMultiplier(inventory));
        Assert.Equal(1.4m, BlackFlowSpireCollectibleRules.HoundAttackMultiplier(inventory));
        inventory.OwnedIds.Add(BlackFlowSpireCollectibleCatalog.Find(209)!.Id);
        Assert.Equal(0.7m, BlackFlowSpireCollectibleRules.HoundAttackMultiplier(inventory));
        Assert.Equal(1.4m, Collectible142Behavior.HoundMultiplier(inventory));
    }

    [Fact]
    public void OnlyTheImmediatelyFollowingRegionLosesOneActionPoint()
    {
        var options = new BlackFlowSpireGenerationOptions { InitialActionPoints = 10 };
        Assert.Equal(9, Collectible142Behavior.NextFloor(options, BlackFlowSpireHuntPhase.Won, 0).InitialActionPoints);
        Assert.Same(options, Collectible142Behavior.NextFloor(options, BlackFlowSpireHuntPhase.None, 0));
        Assert.Same(options, Collectible142Behavior.NextFloor(options, BlackFlowSpireHuntPhase.Won, 1));
    }
}
