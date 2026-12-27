using BlackFlowSpire.Abstract.Squads;

namespace BlackFlowSpire.Squads.Definitions;

internal sealed class UnitedFrontSquad() : BlackFlowSpireSquadBehavior(23)
{
    public override int StartingCollectible => 219;
    public override bool FreeEmployRefresh => true;
}
