using BlackFlowSpire.Parts;
using BlackFlowSpire.Abstract.Squads;

namespace BlackFlowSpire.Squads.Definitions;

internal sealed class AssaultTacticsSquad() : BlackFlowSpireSquadBehavior(8)
{
    public override BlackFlowSpireShopOfferKind? Specialty => BlackFlowSpireShopOfferKind.AttackPack;
}
