using BlackFlowSpire.BattleEnvironments;

namespace BlackFlowSpire.Tests;

public sealed class BattleEnvironmentTests
{
    private sealed class Steam : BlackFlowSpireBattleEnvironment
    {
        public override int Duration => 2;
        public int Expirations { get; private set; }
        protected override void Show() { }
        internal override void Hide() => Expirations++;
    }

    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 2)]
    public void OnlyCompleteEnemyTurnsCount(bool duringEnemyTurn, int afterFirst)
    {
        var steam = new Steam();
        steam.Refresh(1, duringEnemyTurn);
        steam.EndRound(1);
        steam.EndRound(1);
        Assert.Equal(afterFirst, steam.Remaining);
        steam.EndRound(2);
        steam.EndRound(3);
        Assert.Equal(0, steam.Remaining);
        Assert.Equal(1, steam.Expirations);
    }

    [Fact]
    public void RefreshDuringEnemyActionsRestartsTwoTurnsWithoutStacking()
    {
        var steam = new Steam();
        steam.Refresh(1, false);
        steam.EndRound(1);
        steam.Refresh(2, true);
        steam.Refresh(2, true);
        steam.EndRound(2);
        Assert.Equal(2, steam.Remaining);
        steam.EndRound(3);
        steam.EndRound(4);
        Assert.Equal(1, steam.Expirations);
    }
}
