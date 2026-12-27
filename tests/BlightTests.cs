using BlackFlowSpire.Combat;

namespace BlackFlowSpire.Tests;

public class BlightTests
{
    [Theory]
    [InlineData(false, 3)]
    [InlineData(true, 4)]
    public void PollutionAndIndividualConcealmentHaveDifferentDurations(bool enemyTurn, int first)
    {
        var start = Blight.Window(3, enemyTurn);
        Assert.Equal(first, start);
        var field = new Blight();
        field.Add(start, 2);
        Assert.True(field.Active(first));
        Assert.True(field.Active(first + 1));
        Assert.False(field.Active(first + 2));
        field.Add(first + 1, 1);
        Assert.True(field.Active(first + 2));
        Assert.False(field.Active(first + 3));
    }
}
