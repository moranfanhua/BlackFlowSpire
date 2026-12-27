using BlackFlowSpire.Combat;

namespace BlackFlowSpire.Tests;

public sealed class BreakthroughTests
{
    [Theory]
    [InlineData(0, 2, 0)]
    [InlineData(1, 1, 1)]
    [InlineData(2, 0, 2)]
    [InlineData(3, 0, 2)]
    public void EachBreachConsumesShieldBeforeTargetLife(int shield, int lifeLost, int shieldUsed)
    {
        var health = new CombatHealth();
        health.RecordBreach();
        health.RecordBreach();
        Assert.Equal((lifeLost, shieldUsed), health.GetLosses(100, 10, shield, loveGrassCount: 2));
    }

    [Fact]
    public void BreachesDoNotMultiplyWithHealthLossOrBypassShieldLikeCivilianEscapes()
    {
        var health = new CombatHealth();
        health.RecordLoss(15, isPlayer: true);
        health.RecordCivilianEscape();
        health.RecordBreach();
        Assert.Equal((1, 3), health.GetLosses(100, 10, shield: 4, loveGrassCount: 1));
        Assert.Equal((1, 1), health.GetLosses(100, 1, shield: 1));
    }
}
