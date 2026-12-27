using BlackFlowSpire.Parts;

namespace BlackFlowSpire.Abstract.RecruitSets;

public abstract class RecruitSet(int id, params BlackFlowSpireShopOfferKind[] tickets)
{
    public int Id { get; } = id;
    public IReadOnlyList<BlackFlowSpireShopOfferKind> Tickets { get; } = Array.AsReadOnly(tickets);
    public bool Random => Tickets.Count == 0;
}
