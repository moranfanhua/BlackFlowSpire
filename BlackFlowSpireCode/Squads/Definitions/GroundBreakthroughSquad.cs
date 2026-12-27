using BlackFlowSpire.Parts;
using BlackFlowSpire.Abstract.Squads;

namespace BlackFlowSpire.Squads.Definitions;

internal sealed class GroundBreakthroughSquad() : BlackFlowSpireSquadBehavior(13)
{
    public override (int Uncommon, int Rare) RecruitCosts(BlackFlowSpireShopOfferKind kind) => (1, 6);
}
