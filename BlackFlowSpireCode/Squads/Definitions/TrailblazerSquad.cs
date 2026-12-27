using BlackFlowSpire.Abstract.Squads;

namespace BlackFlowSpire.Squads.Definitions;

internal sealed class TrailblazerSquad() : BlackFlowSpireSquadBehavior(24)
{
    public override int StartingCollectible => 217;

    public override void OnSelected(SquadContext context) => context.Engine.ProcessedRevealCount = 3;
}
