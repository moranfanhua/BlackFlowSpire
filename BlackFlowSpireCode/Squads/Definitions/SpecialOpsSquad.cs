using BlackFlowSpire.Abstract.Squads;

namespace BlackFlowSpire.Squads.Definitions;

internal sealed class SpecialOpsSquad() : BlackFlowSpireSquadBehavior(3)
{
    public override void OnSelected(SquadContext context)
    {
        context.Engine.Capacity += 2;
        context.Engine.Add(Parts.BlackFlowSpireProcessedPartKind.StructuralPrinciple);
    }

    public override int ReserveCardCount => 3;
    public override int UncommonReserveCardCount => 1;
}
