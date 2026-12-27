using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Abstract.Squads;

namespace BlackFlowSpire.Squads.Definitions;

internal sealed class PioneerSquad() : BlackFlowSpireSquadBehavior(17, 18)
{
    // RARE processed parts in the rogue_6 item table.
    private static readonly BlackFlowSpireProcessedPartKind[] RareParts =
    [
        BlackFlowSpireProcessedPartKind.HeavySpring,
        BlackFlowSpireProcessedPartKind.DisposableJetpack,
        BlackFlowSpireProcessedPartKind.MotherSnowmelt,
        BlackFlowSpireProcessedPartKind.CannotsTentacle,
        BlackFlowSpireProcessedPartKind.EmergencyEjectionSeat
    ];

    public override void OnSelected(SquadContext context)
    {
        var random = new StableRandom(context.Map.Seed, context.Map.ActIndex, "squads/17/start/v1");
        context.Engine.Add(RareParts[random.Next(RareParts.Length)]);
        context.Engine.AddNatural(BlackFlowSpireNaturalPartKind.TravelFluff);
    }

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
