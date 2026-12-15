using BlackFlowSpire.Combat;

namespace BlackFlowSpire.Tests;

public class ElementalInjuryTests
{
    [Fact]
    public void BossRequiresTwiceTheNormalThreshold()
    {
        Assert.Equal(1000, ElementalInjuryRules.Threshold(false));
        Assert.Equal(2000, ElementalInjuryRules.Threshold(true));
    }

    [Fact]
    public void RampageGrowsAcrossTurnsButNotAcrossBurstsOrOwners()
    {
        var progress = new RampageProgress();
        var other = new RampageProgress();
        Assert.Equal(2, progress.PlayerDamage);
        progress.RecordAttack();
        Assert.Equal(3, progress.PlayerDamage);
        for (int i = 0; i < 20; i++) progress.RecordAttack();
        Assert.Equal(12, progress.PlayerDamage);
        Assert.Equal(2, other.PlayerDamage);
        Assert.Equal(2, new RampageProgress().PlayerDamage);
    }

    [Fact]
    public void MonsterDamageFollowsElapsedTurns()
    {
        var ticks = Enumerable.Range(1, RampageProgress.Duration).Reverse().Select(RampageProgress.MonsterDamage);
        Assert.Equal(new[] { 7, 16, 25 }, ticks);
    }
}
