using BlackFlowSpire.Combat;

namespace BlackFlowSpire.Tests;

public sealed class BranchTrapTests
{
    [Fact]
    public void ThirdSurvivingHitSplitsEvenWhenBlocked()
    {
        int remaining = BranchRules.HitsToSplit;
        Assert.Equal(3, remaining);
        Assert.Equal(ScatterResult.Count, BranchRules.OnHit(remaining--, true, true));
        Assert.Equal(ScatterResult.Count, BranchRules.OnHit(remaining--, true, true));
        Assert.Equal(ScatterResult.Split, BranchRules.OnHit(remaining, true, true));
    }

    [Theory]
    [InlineData(1, false, true)]
    [InlineData(1, true, false)]
    [InlineData(0, true, true)]
    public void LethalOrNonAttackOrAlreadySplitDoesNotScatter(int remaining, bool alive, bool attack) =>
        Assert.Equal(ScatterResult.Ignore, BranchRules.OnHit(remaining, alive, attack));

    [Fact]
    public void MultipleAttacksInterruptOnlyOneGrowthWindow()
    {
        var progress = new GrowthProgress();
        int remaining = GrowthProgress.Limit;
        progress.Interrupt();
        progress.Interrupt();
        Assert.False(progress.TryGrow(remaining));
        Assert.Equal(3, remaining);
        while (remaining > 0) Assert.True(progress.TryGrow(remaining--));
        Assert.False(progress.TryGrow(0));
    }
}
