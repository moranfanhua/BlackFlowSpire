using BlackFlowSpire.Stages;

namespace BlackFlowSpire.Tests;

public sealed class BattleDeviceTests
{
    [Fact]
    public void DeviceScheduleIsOneBasedAndCopiedWithStage()
    {
        var stage = BlackFlowSpireStageCatalog.Get("HOUND_PATHOGEN").CreateSnapshot(BlackFlowSpireBattleVariant.Normal);
        var slot = new BlackFlowSpireBattleDeviceSlot("TEST", 3, 2, 4);
        stage.Devices.Add(slot);
        var copy = stage.Copy();
        stage.Devices.Clear();
        Assert.Equal(slot, Assert.Single(copy.Devices));
        Assert.Equal(new[] { 2, 1, 0, 1, 0 }, Enumerable.Range(1, 5).Select(slot.RoundsUntil));
        copy.Devices.Add(slot with { Interval = 0 });
        Assert.Throws<InvalidDataException>(copy.Validate);
    }
}
