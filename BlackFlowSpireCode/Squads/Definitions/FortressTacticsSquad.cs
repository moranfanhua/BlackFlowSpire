using BlackFlowSpire.Parts;
using BlackFlowSpire.Abstract.Squads;

namespace BlackFlowSpire.Squads.Definitions;

internal sealed class FortressTacticsSquad() : BlackFlowSpireSquadBehavior(9)
{
    public override BlackFlowSpireShopOfferKind? Specialty => BlackFlowSpireShopOfferKind.SkillPack;
}
