using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Abstract.Squads;

namespace BlackFlowSpire.Squads.Definitions;

internal sealed class MultilateralTradeSquad() : BlackFlowSpireSquadBehavior(19, 20)
{
    public override void OnSelected(SquadContext context)
    {
        context.Engine.Capacity += 4;
        for (var i = 0; i < 3; i++) context.Engine.AddNatural(Parts.BlackFlowSpireNaturalPartKind.DriedMossBall);
    }

    public override void OnTraderEntered(SquadContext context) =>
        context.Engine.AddNatural(Parts.BlackFlowSpireNaturalPartKind.DriedMossBall);

    public override int SaleBonusIngots(BlackFlowSpireExplorationProgress progress, int nodeId, int sold)
    {
        var previous = progress.PartsSoldByTrader.GetValueOrDefault(nodeId);
        if (previous >= 3 || sold <= 0) return 0;
        var total = Math.Min(3, previous + sold);
        progress.PartsSoldByTrader[nodeId] = total;
        return total == 3 ? 8 : 0;
    }
}
