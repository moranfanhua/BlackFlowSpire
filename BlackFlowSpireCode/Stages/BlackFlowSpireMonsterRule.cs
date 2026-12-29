namespace BlackFlowSpire.Stages;

public sealed record BlackFlowSpireStartingPower(string PowerId, decimal Amount);

public sealed record BlackFlowSpireMonsterRule
{
    public string MonsterId { get; init; } = "";
    public bool InitialOnly { get; init; } = true;
    public List<BlackFlowSpireStartingPower> StartingPowers { get; init; } = [];

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(MonsterId) || StartingPowers == null
            || StartingPowers.Any(power => power == null || string.IsNullOrWhiteSpace(power.PowerId) || power.Amount <= 0m))
            throw new InvalidDataException("Invalid forest monster starting powers.");
    }

    public BlackFlowSpireMonsterRule Copy() => this with { StartingPowers = [.. StartingPowers] };
}
