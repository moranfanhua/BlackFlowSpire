using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Stages;

namespace BlackFlowSpire.Tests;

public sealed class BattleGaugeTests
{
    private sealed class Meter : BlackFlowSpireBattleGauge
    {
        public override string Id => "TEST";
        public override string SourceDeviceId => "test";
        public override int Capacity => 5;
        public override int Duration => 2;
        internal override void Attach(int index) { }
        internal override void Detach() { }
    }

    [Fact]
    public void IntentRefreshOnlyFiresWhenThePhaseChanges()
    {
        var meter = new Meter();
        var phases = new List<bool>();
        meter.PhaseChanged += () => phases.Add(meter.Active);
        meter.Add(4);
        Assert.Empty(phases);
        meter.Add(1);
        meter.Add(1);
        meter.BeginEnemyTurn(1);
        meter.EndEnemyTurn(1);
        Assert.Equal(new[] { true }, phases);
        meter.BeginEnemyTurn(2);
        meter.EndEnemyTurn(2);
        Assert.Equal(new[] { true, false }, phases);
    }

    [Fact]
    public void PartialEnemyTurnDoesNotConsumeDuration()
    {
        var meter = new Meter();
        meter.Add(3);
        meter.BeginEnemyTurn(1);
        meter.Add(2);
        meter.EndEnemyTurn(1);
        Assert.Equal(2, meter.Remaining);
        Assert.Equal(0, meter.Value);
        meter.Add(4);
        meter.BeginEnemyTurn(2);
        meter.EndEnemyTurn(2);
        meter.EndEnemyTurn(2);
        Assert.Equal(1, meter.Remaining);
        meter.BeginEnemyTurn(3);
        meter.EndEnemyTurn(3);
        Assert.False(meter.Active);
        Assert.Equal(0, meter.Value);
        meter.Add(1);
        Assert.Equal(1, meter.Value);
    }

    [Fact]
    public void OverflowStartsOnlyOnePhaseAndDoesNotAffectOtherBattles()
    {
        var meter = new Meter();
        meter.Add(4);
        meter.Add(int.MaxValue);
        meter.BeginEnemyTurn(1);
        meter.EndEnemyTurn(1);
        Assert.Equal(1, meter.Remaining);
        Assert.False(new Meter().Active);
        Assert.Throws<ArgumentOutOfRangeException>(() => meter.Add(-1));
    }

    [Fact]
    public void SnapshotKeepsIndependentUniqueGaugeIds()
    {
        var stage = BlackFlowSpireStageCatalog.Get("HOUND_PATHOGEN").CreateSnapshot(BlackFlowSpireBattleVariant.Normal);
        stage.Gauges.Add("TEST");
        var copy = stage.Copy();
        stage.Gauges.Clear();
        Assert.Equal("TEST", Assert.Single(copy.Gauges));
        copy.Gauges.Add("TEST");
        Assert.Throws<InvalidDataException>(copy.Validate);
    }
}
