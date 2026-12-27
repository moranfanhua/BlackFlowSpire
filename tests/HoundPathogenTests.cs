using BlackFlowSpire.Combat;
using BlackFlowSpire.Stages;

namespace BlackFlowSpire.Tests;

public sealed class HoundPathogenTests
{
    [Theory]
    [InlineData(BlackFlowSpireBattleVariant.Normal, "BUTCHER", 3)]
    [InlineData(BlackFlowSpireBattleVariant.Emergency, "SARKAZ_MERCENARY_CASTER", 2)]
    public void FormationAndReinforcement(BlackFlowSpireBattleVariant variant, string opening, int round)
    {
        var version = BlackFlowSpireStageCatalog.Get("HOUND_PATHOGEN").GetVersion(variant);
        var enemies = version.BuildFormation([], 0);
        Assert.Equal(2, enemies.Count);
        Assert.EndsWith(opening, enemies[0].MonsterId);
        Assert.EndsWith("HOLLOW_PLANT", enemies[1].MonsterId);
        Assert.EndsWith("URSUS_CIVILIAN", enemies[1].DisguiseMonsterId);
        var wave = Assert.Single(version.BuildWaves(0));
        Assert.Equal(variant == BlackFlowSpireBattleVariant.Normal, wave.AdvanceAfterFirstDeath);
        Assert.EndsWith("SARKAZ_MERCENARY_CASTER", Assert.Single(wave.Enemies).MonsterId);
        var signals = new HashSet<string>();
        Assert.False(wave.IsReady(round - 1, true, signals));
        Assert.True(wave.IsReady(round, false, signals));
        Assert.False(wave.IsReady(1, true, signals, 1));
        Assert.True(wave.IsReady(2, false, signals, 1));
    }

    [Theory]
    [InlineData(BlackFlowSpireBattleVariant.Normal, 2)]
    [InlineData(BlackFlowSpireBattleVariant.Emergency, 1)]
    public void AltarPulsesEveryOtherEnemyTurn(BlackFlowSpireBattleVariant variant, int first)
    {
        var version = BlackFlowSpireStageCatalog.Get("HOUND_PATHOGEN").GetVersion(variant);
        var slot = Assert.Single(version.BuildDevices(0));
        Assert.Equal("ORIGINIUM_ALTAR", slot.Id);
        Assert.Equal(4, slot.Damage);
        Assert.Equal(new[] { first, first + 2, first + 4 },
            Enumerable.Range(1, 6).Where(round => slot.RoundsUntil(round) == 0));
    }

    [Fact]
    public void EachEscapeCostsOneTargetLifeIndependentOfCombatDamage()
    {
        var health = new CombatHealth();
        health.RecordCivilianEscape();
        health.RecordCivilianEscape();
        Assert.Equal((2, 0), health.GetLosses(80, 10, shield: 4, loveGrassCount: 1));
        Assert.Equal((1, 0), health.GetLosses(80, 1));
        health.RecordLoss(12, isPlayer: true);
        Assert.Equal((3, 0), health.GetLosses(80, 10));
    }
}
