using System.Text.Json;

namespace BlackFlowSpire.Combat;

internal enum ExtraDropSource { None, BlackBirth, ElusivePrize, FertileGround }

internal sealed record BattleRewardData(string Id, ExtraDropSource Source)
{
    internal string Serialize() => Source == ExtraDropSource.None
        ? JsonSerializer.Serialize(Id)
        : JsonSerializer.Serialize(this);

    internal static BattleRewardData Read(string? json)
    {
        using var document = JsonDocument.Parse(json ?? "null");
        var root = document.RootElement;
        if (root.ValueKind == JsonValueKind.String)
            return new(root.GetString()!, ExtraDropSource.None);
        return root.Deserialize<BattleRewardData>() is { Id.Length: > 0 } data
            ? data : throw new InvalidDataException("Missing forest reward.");
    }
}
