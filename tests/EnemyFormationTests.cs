using BlackFlowSpire.Stages;
using static BlackFlowSpire.Stages.EnemyFormation;

namespace BlackFlowSpire.Tests;

public sealed class EnemyFormationTests
{
    [Fact]
    public void CenterUsesBothEdgesOfAsymmetricBodies()
    {
        Bounds[] enemies = [new(-120, 140), new(-20, 220)];
        var row = Arrange(enemies, 1);
        Assert.Equal(265f, row[0].X - 120);
        Assert.Equal(695f, row[1].X + 200);
        Assert.All(row, p => Assert.Equal(1f, p.Scale));
    }

    [Fact]
    public void CompressesGapsBeforeScalingAndRestoresSizeAfterRemoval()
    {
        var wide = new Bounds(-200, 420);
        var pair = Arrange([wide, wide], 1);
        Assert.Equal(1f, pair[0].Scale);
        Assert.Equal(48f, pair[1].X - pair[0].X - wide.Width);
        var trio = Arrange([wide, wide, wide], 1);
        Assert.True(trio[0].Scale < 1);
        Assert.Equal(pair, Arrange([wide, wide], 1));
        Assert.Empty(Arrange([], 1));
    }

    [Theory]
    [InlineData(0.8f)]
    [InlineData(1f)]
    [InlineData(1.2f)]
    public void ReinforcementsStayNearGroundAndInsideEnemyHalf(float camera)
    {
        var enemies = new List<Bounds> { new(-106, 295), new(-90, 175), new(-232, 310) };
        for (int count = 3; count <= 40; count++)
        {
            var row = EnemyFormation.Arrange(enemies, camera);
            Assert.Equal(count, row.Length);
            float right = 0;
            for (int i = 0; i < count; i++)
            {
                var (x, y, scale) = row[i];
                Assert.InRange(y, 180f, 220f);
                Assert.InRange(scale, float.Epsilon, 1f);
                Assert.Equal(row[0].Scale, scale);
                float left = x + enemies[i].Left * scale;
                Assert.True(left > right);
                if (count <= 9) Assert.True(left - right >= 24);
                right = left + enemies[i].Width * scale;
                Assert.True(right + 12 <= 960 / camera);
            }
            enemies.Add(new Bounds(-104, 270));
        }
    }
}
