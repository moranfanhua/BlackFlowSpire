using System.Text.Json;
using System.Text.Json.Serialization;
using BlackFlowSpire.Parts;

namespace BlackFlowSpire.Persistence;

public enum RecruitSource { Battle, Initial, Stashed, Shop }

// SourceId is the stable reward identity (including the reward ordinal for battles).
public sealed record RecruitTicket(ulong PlayerId, RecruitSource Source, string SourceId,
    BlackFlowSpireShopOfferKind Kind, bool Temporary, JsonElement[] Cards)
{
    internal const int StashCapacity = 3;
    [JsonInclude] public JsonElement[] Cards { get; private set; } = Cards;
    [JsonInclude] public bool Consumed { get; private set; }

    internal void Consume()
    {
        // Keep the identity for reward reconstruction without retaining every roll.
        Consumed = true;
        Cards = [];
    }
}

public sealed partial class BlackFlowSpireRunData
{
    public List<RecruitTicket> RecruitTickets { get; set; } = [];

    private readonly HashSet<ulong> _recruiting = [];

    internal RecruitTicket? FindRecruitTicket(ulong player, RecruitSource source, string id) =>
        RecruitTickets.Find(t => t.PlayerId == player && t.Source == source && t.SourceId == id);

    internal RecruitTicket IssueRecruitTicket(ulong player, RecruitSource source, string id,
        BlackFlowSpireShopOfferKind kind, bool temporary, Func<JsonElement[]> draw)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        if (FindRecruitTicket(player, source, id) is { } existing) return existing;
        if (source is not (RecruitSource.Battle or RecruitSource.Shop or RecruitSource.Initial))
            throw new ArgumentOutOfRangeException(nameof(source));
        var ticket = new RecruitTicket(player, source, id, kind, source == RecruitSource.Initial && temporary, draw());
        RecruitTickets.Add(ticket);
        return ticket;
    }

    internal bool TryStashRecruit(RecruitTicket ticket)
    {
        var player = ticket.PlayerId;
        if (ticket.Source is not (RecruitSource.Battle or RecruitSource.Shop) || ticket.Consumed
            || _recruiting.Contains(player) || !ReferenceEquals(ticket, FindRecruitTicket(player, ticket.Source, ticket.SourceId))
            || RecruitTickets.Count(t => t.PlayerId == player && t.Source == RecruitSource.Stashed && !t.Consumed)
                >= RecruitTicket.StashCapacity) return false;
        var id = $"{ticket.Source}/{ticket.SourceId}";
        RecruitTickets.Add(new(player, RecruitSource.Stashed, id, ticket.Kind, false, ticket.Cards));
        ticket.Consume();
        return true;
    }

    // Commands run on the game thread. Prevent re-entry across awaits, even on another
    // ticket for the same player (the first direct upgrade is shared between tickets).
    internal async Task<bool> TryRedeemRecruit(RecruitTicket ticket, int cost, Func<Task<bool>> apply)
    {
        var player = ticket.PlayerId;
        if (cost < 0 || ticket.Consumed || !ReferenceEquals(ticket, FindRecruitTicket(player, ticket.Source, ticket.SourceId))
            || !_recruiting.Add(player)) return false;
        try
        {
            if (!TryChangeHope(player, -cost)) return false;
            try
            {
                if (await apply() && !ticket.Consumed) ticket.Consume();
                return ticket.Consumed;
            }
            finally
            {
                if (!ticket.Consumed && cost > 0) RefundHope(player, cost);
            }
        }
        finally { _recruiting.Remove(player); }
    }
}
