using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;

namespace BlackFlowSpire.Tests;

public class ElementalInjuryTests
{
    [Theory]
    [InlineData(EnemyRank.Normal, true, false)]
    [InlineData(EnemyRank.Elite, true, false)]
    [InlineData(EnemyRank.Boss, false, true)]
    [InlineData(null, true, true)]
    [InlineData(null, false, false)]
    public void EnemyRankTakesPrecedenceOverRoomType(EnemyRank? rank, bool primaryInBossRoom, bool expected)
    {
        Assert.Equal(expected, ElementalInjuryRules.IsBossTarget(rank, primaryInBossRoom));
    }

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

    [Fact]
    public void OriginResearchRollsOncePerPlayerTurnAndReplaysDeterministically()
    {
        var map = MapFixture.Create();
        var battle = new FirstAttackInjuries();
        var replay = new FirstAttackInjuries();
        var seen = new HashSet<InjuryKind>();
        Assert.Equal(500, Squads.BlackFlowSpireSquadRegistry.Get(14).FirstAttackInjury);
        for (int turn = 1; turn <= 100; turn++)
        {
            var kind = battle.TryRoll(map, 3, 1, turn);
            Assert.NotNull(kind);
            seen.Add(kind.Value);
            Assert.Null(battle.TryRoll(map, 3, 1, turn));
            Assert.NotNull(battle.TryRoll(map, 3, 2, turn));
            Assert.Equal(kind, replay.TryRoll(map, 3, 1, turn));
        }
        Assert.Equal(5, seen.Count);
    }

    [Theory]
    [InlineData(false, true, true, "ATTACK")]
    [InlineData(true, true, true, null)]
    [InlineData(false, false, true, null)]
    [InlineData(false, true, false, null)]
    public void NervousResumesOnlyInterruptibleRegisteredMoves(bool boss, bool interruptible, bool registered, string? expected)
    {
        Assert.Equal(expected, ElementalInjuryRules.NervousResumeMove(boss, interruptible, "ATTACK", registered));
    }

    [Fact]
    public void NecrosisDealsSixDamageOverTwoEnemyTurnsOnly()
    {
        var enemy = ElementalInjuryRules.Necrosis(true);
        Assert.Equal((2, 2, 3), enemy);
        Assert.Equal(6, enemy.Turns * enemy.TickDamage);
        Assert.Equal((1, 0, 0), ElementalInjuryRules.Necrosis(false));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(37)]
    public void ErosionBreaksOnlyEnemyBlockAndAlwaysAppliesVulnerable(int block)
    {
        Assert.Equal((2, block, 2, 0), ElementalInjuryRules.Erosion(true, block));
        Assert.Equal((1, 0, 0, 2), ElementalInjuryRules.Erosion(false, block));
    }

    [Fact]
    public void ValleyPrayerOnlyEnhancesAlliedBurstsOnEnemiesWhileOwned()
    {
        var inventory = new Collectibles.BlackFlowSpireCollectibleInventory();
        var item = Collectibles.BlackFlowSpireCollectibleCatalog.Find(134)!;
        int Bonus(InjuryKind kind, bool allied = true, bool enemy = true) =>
            Collectibles.BlackFlowSpireCollectibleRules.BurstDamage(inventory, kind, allied, enemy);

        Assert.Equal(0, Bonus(InjuryKind.Burn));
        inventory.OwnedIds.Add(item.Id);
        foreach (var kind in Enum.GetValues<InjuryKind>())
        {
            Assert.Equal(kind == InjuryKind.Rampage ? 0 : 4, Bonus(kind));
            Assert.Equal(0, Bonus(kind, allied: false));
            Assert.Equal(0, Bonus(kind, enemy: false));
            Assert.Equal(0, Bonus(kind, allied: false, enemy: false));
        }
        inventory.OwnedIds.Remove(item.Id);
        Assert.Equal(0, Bonus(InjuryKind.Erosion));
    }
}
