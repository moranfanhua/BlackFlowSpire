using System.Text.Json;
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
    }

    [Fact]
    public void DeviceSlotsPreserveOrderAndParametersAcrossJsonRoundTrip()
    {
        var stage = BlackFlowSpireStageCatalog.Get("HOUND_PATHOGEN").CreateSnapshot(BlackFlowSpireBattleVariant.Normal);
        stage.Devices = [new("TEST", 1, 1, 0, 0, 1), new("TEST", 3, 2, 4, 1, 0)];
        var restored = JsonSerializer.Deserialize<BlackFlowSpireStageSnapshot>(JsonSerializer.Serialize(stage))!;
        restored.Validate();
        Assert.Equal(stage.Devices, restored.Devices);
    }

    [Theory]
    [InlineData(" ", 1, 1, 0, 0f, 0f)]
    [InlineData("TEST", 0, 1, 0, 0f, 0f)]
    [InlineData("TEST", 1, 0, 0, 0f, 0f)]
    [InlineData("TEST", 1, 1, -1, 0f, 0f)]
    [InlineData("TEST", 1, 1, 0, -0.01f, 0f)]
    [InlineData("TEST", 1, 1, 0, 1.01f, 0f)]
    [InlineData("TEST", 1, 1, 0, 0f, -0.01f)]
    [InlineData("TEST", 1, 1, 0, 0f, 1.01f)]
    public void StageRejectsInvalidDevice(string id, int firstRound, int interval, int damage, float x, float y)
    {
        var stage = BlackFlowSpireStageCatalog.Get("HOUND_PATHOGEN").CreateSnapshot(BlackFlowSpireBattleVariant.Normal);
        stage.Devices.Add(new(id, firstRound, interval, damage, x, y));
        Assert.Throws<InvalidDataException>(stage.Validate);
    }
}
