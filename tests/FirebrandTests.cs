using BlackFlowSpire.Combat;

namespace BlackFlowSpire.Tests;

public class FirebrandTests
{
    [Theory]
    [InlineData(0, 12, 3)]
    [InlineData(1, 9, 6)]
    [InlineData(2, 6, 9)]
    [InlineData(3, 3, 12)]
    [InlineData(20, 3, 12)]
    public void DamageDependsOnDistanceAndCapsAfterThreeSkills(int skills, int fading, int growing)
    {
        Assert.Equal(fading, FirebrandRules.Damage(skills, false));
        Assert.Equal(growing, FirebrandRules.Damage(skills, true));
    }
}
