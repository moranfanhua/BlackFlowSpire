using BlackFlowSpire.Combat;

namespace BlackFlowSpire.Tests;

public sealed class BattleRewardDataTests
{
    [Fact]
    public void DropSourceSurvivesSaveAndLoadIndependentlyOfItemId()
    {
        foreach (var source in Enum.GetValues<ExtraDropSource>())
        {
            var data = new BattleRewardData("rogue_6_relic_cargo_12", source);
            Assert.Equal(data, BattleRewardData.Read(data.Serialize()));
        }
    }

    [Fact]
    public void RegularPartsDoNotInheritTheVictoryBonusTag()
    {
        const string id = "rogue_6_scrap_P_09";
        var ordinary = new BattleRewardData(id, ExtraDropSource.None);
        var bonus = new BattleRewardData(id, ExtraDropSource.FertileGround);
        Assert.Equal(ordinary, BattleRewardData.Read(ordinary.Serialize()));
        Assert.Equal(bonus, BattleRewardData.Read(bonus.Serialize()));
        Assert.NotEqual(ordinary.Serialize(), bonus.Serialize());
    }
}
