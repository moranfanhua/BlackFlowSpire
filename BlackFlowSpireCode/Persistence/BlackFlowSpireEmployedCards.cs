using System.Text.Json;

namespace BlackFlowSpire.Persistence;

public sealed record BlackFlowSpireEmployedCard(long Id, JsonElement Card, bool Permanent = false);

public sealed class BlackFlowSpireEmployedCards
{
    public long LastId { get; set; }
    public List<BlackFlowSpireEmployedCard> Cards { get; set; } = [];

    internal BlackFlowSpireEmployedCard Add(JsonElement card, bool permanent = false)
    {
        var entry = new BlackFlowSpireEmployedCard(checked(++LastId), card, permanent);
        Cards.Add(entry);
        return entry;
    }

    internal int Remove(IReadOnlyCollection<long> ids)
    {
        var lookup = ids.ToHashSet();
        return Cards.RemoveAll(card => !card.Permanent && lookup.Contains(card.Id));
    }
}
