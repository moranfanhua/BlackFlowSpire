using BlackFlowSpire.Parts;
using BlackFlowSpire.Abstract.Squads;

namespace BlackFlowSpire.Squads.Definitions;

internal sealed class RangedTacticsSquad() : BlackFlowSpireSquadBehavior(10)
{
    public override BlackFlowSpireShopOfferKind? Specialty => BlackFlowSpireShopOfferKind.PowerPack;
}
