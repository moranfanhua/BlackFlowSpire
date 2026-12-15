namespace BlackFlowSpire.Stages;

/// <summary>Normalized screen coordinates and one-based enemy turn schedule frozen with the map.</summary>
public sealed record BlackFlowSpireBattleDeviceSlot(string Id, int FirstRound, int Interval, int Damage,
    float X = 0.5f, float Y = 0.5f)
{
    internal void Validate()
    {
        if (string.IsNullOrWhiteSpace(Id) || FirstRound < 1 || Interval < 1 || Damage < 0 ||
            !(X >= 0 && X <= 1 && Y >= 0 && Y <= 1))
            throw new InvalidDataException($"Invalid battle device slot: {Id}");
    }

    public int RoundsUntil(int round) => round < FirstRound
        ? FirstRound - round : (Interval - (round - FirstRound) % Interval) % Interval;
}
