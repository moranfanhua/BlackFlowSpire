using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Abstract.Squads;

namespace BlackFlowSpire.Squads.Definitions;

internal sealed class PioneerSquad() : BlackFlowSpireSquadBehavior(17, 18)
{
    public override void OnFloorEntered(SquadContext context)
    {
        var random = new StableRandom(context.Map.Seed, context.Map.ActIndex, "squads/17/floor/v1");
        var processed = BlackFlowSpirePartRegistry.AllProcessed;
        var concepts = BlackFlowSpirePartRegistry.AllConcept;
        if (processed.Count > 0 && (concepts.Count == 0 || random.Next(4) < 3))
            processed[random.Next(processed.Count)].GrantTo(context.Engine);
        else if (concepts.Count > 0)
            concepts[random.Next(concepts.Count)].GrantTo(context.Engine);
    }
}
