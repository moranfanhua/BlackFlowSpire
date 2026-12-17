using BlackFlowSpire.Combat;

namespace BlackFlowSpire.Tests;

public sealed class ArcadeTests
{
    [Fact]
    public void ColdExpiresAfterTwoCompleteOwnerTurns()
    {
        var cold = new ColdDuration();
        cold.Refresh();
        Assert.False(cold.EndTurn());
        Assert.Equal(2, cold.Remaining);
        cold.StartTurn();
        Assert.False(cold.EndTurn());
        Assert.Equal(1, cold.Remaining);
        cold.StartTurn();
        Assert.True(cold.EndTurn());
        Assert.Equal(0, cold.Remaining);
    }

    [Fact]
    public void RefreshDuringTurnRestartsDurationForOnePlayerOnly()
    {
        var first = new ColdDuration();
        var second = new ColdDuration();
        first.Refresh();
        second.Refresh();
        first.StartTurn();
        second.StartTurn();
        first.Refresh();
        Assert.False(first.EndTurn());
        Assert.False(second.EndTurn());
        Assert.Equal(2, first.Remaining);
        Assert.Equal(1, second.Remaining);
    }
}
