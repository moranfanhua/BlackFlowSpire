using BlackFlowSpire.Combat;

namespace BlackFlowSpire.Tests;

public sealed class PerfectChainTests
{
    [Theory]
    [InlineData(0, true, false, 0, 1)]
    [InlineData(1, true, false, 0, 2)]
    [InlineData(2, true, false, 1, 0)]
    [InlineData(2, true, true, 0, 0)]
    [InlineData(2, false, false, 0, 0)]
    public void OnlyIntactVictoriesExtendChain(int prior, bool won, bool rescued, int damage, int expected)
    {
        Assert.Equal(expected, CombatHealth.NextPerfectChain(prior, won, rescued, damage));
    }
}
