using BlackFlowSpire.Abstract.Squads;

namespace BlackFlowSpire.Squads.Definitions;

internal sealed class SpecialOpsSquad() : BlackFlowSpireSquadBehavior(3)
{
    public override int ReserveCardCount => 3;
}
