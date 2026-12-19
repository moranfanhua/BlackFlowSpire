using BlackFlowSpire.Combat;

namespace BlackFlowSpire.Tests;

public sealed class HuntRulesTests
{
    [Theory]
    [InlineData(80, 16)]
    [InlineData(81, 17)]
    [InlineData(99, 20)]
    public void LethalHitAndFollowUpsRespectFloorUntilSecondForm(int maxHp, int floor)
    {
        var cycle = new BeastCycle();
        Assert.Equal(maxHp - floor, cycle.LimitLoss(maxHp, maxHp, 500));
        Assert.True(cycle.CheckHp(floor, maxHp));
        cycle.FinishAction(BeastPhase.Rage);
        Assert.Equal(2, cycle.Remaining);
        Assert.False(cycle.CheckHp(floor, maxHp));
        for (int i = 0; i < 2; i++)
        {
            Assert.Equal(BeastPhase.Escape, cycle.Phase);
            Assert.Equal(0, cycle.LimitLoss(floor, maxHp, 500));
            cycle.FinishAction(BeastPhase.Escape);
        }
        Assert.Equal(BeastPhase.Extreme, cycle.Phase);
        Assert.Equal(500, cycle.LimitLoss(floor, maxHp, 500));
    }

    [Fact]
    public void RetreatAllowsFurtherDamageAndNeverHeals()
    {
        var cycle = new BeastCycle();
        Assert.False(cycle.CheckHp(41, 80));
        Assert.True(cycle.CheckHp(40, 80));
        Assert.Equal(6, cycle.LimitLoss(40, 80, 6));
        Assert.Equal(18, cycle.LimitLoss(34, 80, 80));
        Assert.Equal(0, cycle.LimitLoss(10, 80, 4));
    }

    [Fact]
    public void FullCycleSpendsSixTwoAndThreeActions()
    {
        var cycle = new BeastCycle();
        foreach (var (phase, duration) in new[] { (BeastPhase.Rage, 6), (BeastPhase.Escape, 2), (BeastPhase.Extreme, 3) })
            for (var i = duration; i > 0; i--)
            {
                Assert.Equal(phase, cycle.Phase);
                Assert.Equal(i, cycle.Remaining);
                cycle.FinishAction(phase);
            }
        Assert.Equal(BeastPhase.Calm, cycle.Phase);
        Assert.False(cycle.CheckHp(1, 80));
        Assert.Equal(0, cycle.Remaining);
    }

    [Fact]
    public void CollapseTicksEveryThirdHitAndCapsAtFive()
    {
        var progress = new CollapseProgress();
        for (int i = 1; i <= 20; i++)
        {
            progress.Hit();
            Assert.Equal(Math.Min(5, i / 3) * 4, progress.Loss);
        }
    }
}
