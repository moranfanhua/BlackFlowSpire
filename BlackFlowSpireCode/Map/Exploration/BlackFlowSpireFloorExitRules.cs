using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Map.Presentation;

namespace BlackFlowSpire.Map.Exploration;

public sealed class BlackFlowSpireFloorTransition
{
    public int SourceActIndex { get; set; }
    public int NodeId { get; set; }
    public int ActionPointBonus { get; set; }
    public int Hope { get; set; }
    public BlackFlowSpireProcessedPartKind Reward { get; set; }
}

public static class BlackFlowSpireFloorExitRules
{
    private static readonly BlackFlowSpireProcessedPartKind[] PreciousParts =
    [
        BlackFlowSpireProcessedPartKind.DisposableJetpack, BlackFlowSpireProcessedPartKind.MotherSnowmelt,
        BlackFlowSpireProcessedPartKind.CannotsTentacle, BlackFlowSpireProcessedPartKind.EmergencyEjectionSeat,
        BlackFlowSpireProcessedPartKind.StructuralPrinciple, BlackFlowSpireProcessedPartKind.SimpleRemote,
        BlackFlowSpireProcessedPartKind.ForceFeedbackSteeringWheel, BlackFlowSpireProcessedPartKind.CannotExpress
    ];

    public static bool IsExitFloor(int actIndex) => BlackFlowSpireFloorPlan.Get(actIndex).ExitContent == BlackFlowSpireNodeContent.Final;
    public static bool IsChoice(BlackFlowSpireMap map, BlackFlowSpireNode node) => IsExitFloor(map.ActIndex)
        && node.Content is BlackFlowSpireNodeContent.Final or BlackFlowSpireNodeContent.Evacuate
        && BlackFlowSpireResidentRules.Occupant(map, node.Id) == null;
    public static bool IsPending(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress) =>
        progress.PendingNodeId == map.PositionNodeId && IsChoice(map, map.GetNode(map.PositionNodeId));

    public static void Populate(BlackFlowSpireMap map)
    {
        if (!IsExitFloor(map.ActIndex)) return;
        foreach (var exit in map.Nodes.Where(node => node.Content == BlackFlowSpireNodeContent.Final))
            exit.Repeatable = true;
        if (map.Nodes.Any(node => node.Content == BlackFlowSpireNodeContent.Evacuate)) return;
        var appearance = new StableRandom(map.Seed, map.ActIndex, "floor-shortcut/appearance/v1");
        if (appearance.Next(100) >= map.Options.ShortcutChancePercent) return;
        // Either the expedition or the shortcut can win the earlier placement.
        var expedition = map.Nodes.FirstOrDefault(node => node.Content == BlackFlowSpireNodeContent.Expedition);
        var node = SpecialNodeAssignments.Place(map, new StableRandom(map.Seed, map.ActIndex, "floor-shortcut"),
            BlackFlowSpireNodeContent.Evacuate, candidate => expedition == null
                || map.FindShortestPath(candidate.Id, expedition.Id).Count >= 4);
        if (node == null) return;
        node.Details = new BlackFlowSpireNodeDetailsSource { VisualId = BlackFlowSpireNodeVisuals.EVACUATE };
    }

    public static string Background(BlackFlowSpireMap map, BlackFlowSpireNode node) => node.Content == BlackFlowSpireNodeContent.Final
        ? "pic_rogue_6_32" : "pic_rogue_6_" + (27 + new StableRandom(map.Seed, map.ActIndex, $"shortcut-cg/{node.Id}").Next(3));

    public static BlackFlowSpireProcessedPartKind Reward(BlackFlowSpireMap map, BlackFlowSpireNode node)
    {
        var random = new StableRandom(map.Seed, map.ActIndex, $"floor-exit-reward/{node.Id}");
        return node.Content == BlackFlowSpireNodeContent.Evacuate
            ? PreciousReward(random) : BlackFlowSpireProcessedParts.All[random.Next(BlackFlowSpireProcessedParts.All.Count)].Kind;
    }

    internal static BlackFlowSpireProcessedPartKind PreciousReward(StableRandom random) => PreciousParts[random.Next(PreciousParts.Length)];
}
