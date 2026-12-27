using BlackFlowSpire.Abstract.Squads;

namespace BlackFlowSpire.Squads.Definitions;

internal sealed class LogisticsSquad() : BlackFlowSpireSquadBehavior(4, 5)
{
    public override int StartingIngots => 20;
    public override int StartingHope => 2;
}
