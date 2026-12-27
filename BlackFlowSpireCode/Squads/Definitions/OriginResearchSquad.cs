using BlackFlowSpire.Abstract.Squads;
using BlackFlowSpire.Parts;

namespace BlackFlowSpire.Squads.Definitions;

internal sealed class OriginResearchSquad() : BlackFlowSpireSquadBehavior(14)
{
    public override int FirstAttackInjury => 500;

    public override int StartingCollectible => 134;

    public override (int Uncommon, int Rare) RecruitCosts(BlackFlowSpireShopOfferKind kind) =>
        kind == BlackFlowSpireShopOfferKind.PowerPack ? (1, 5) : base.RecruitCosts(kind);
}
