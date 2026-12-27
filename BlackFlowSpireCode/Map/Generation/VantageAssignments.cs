using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Map.Generation;

internal static class VantageAssignments
{
    public static void Populate(BlackFlowSpireMap map)
    {
        if (!BlackFlowSpireFloorPlan.Get(map.ActIndex).AllowVantagePoints) return;
        var random = new StableRandom(map.Seed, map.ActIndex, "vantage-points/v1");
        if (random.Next(100) >= map.Options.VantagePointChancePercent) return;
        var vantage = SpecialNodeAssignments.Place(map, random, BlackFlowSpireNodeContent.Light);
        if (vantage == null) return;
        vantage.Revealed = true;
    }
}
