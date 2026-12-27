using BlackFlowSpire.Parts;
using BlackFlowSpire.Abstract.Squads;

namespace BlackFlowSpire.Squads.Definitions;

internal sealed class HighGroundBreakthroughSquad() : BlackFlowSpireSquadBehavior(12)
{
    public override (int Uncommon, int Rare) RecruitCosts(BlackFlowSpireShopOfferKind kind) => (2, 4);
}
