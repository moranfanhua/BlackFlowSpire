using BlackFlowSpire.Abstract.Squads;

namespace BlackFlowSpire.Squads.Definitions;

internal sealed class SpearheadSquad() : BlackFlowSpireSquadBehavior(6, 7)
{
    public override int StartingCollectible => 245;
    public override (int Current, int Maximum) StartingLife(int current, int maximum) => (1, maximum);
    public override decimal AllyStatMultiplier => 1.15m;
}
