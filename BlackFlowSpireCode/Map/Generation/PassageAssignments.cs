using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Map.Generation;

internal static class PassageAssignments
{
    public static void Populate(BlackFlowSpireMap map)
    {
        if (!BlackFlowSpireFloorPlan.Get(map.ActIndex).AllowPassages) return;
        var random = new StableRandom(map.Seed, map.ActIndex, "passage-pairs/v1");
        if (random.Next(100) >= map.Options.DoorPairChancePercent) return;
        var candidates = SpecialNodeAssignments.Candidates(map, required: 2).ToList();
        if (candidates.Count < 2) return;
        random.Shuffle(candidates);
        // If exactly one clearing remains, take it before choosing a distant incident.
        var first = candidates.FirstOrDefault(node => node.Kind == BlackFlowSpireNodeKind.Empty) ?? candidates[0];
        candidates.Remove(first);
        // A distant partner makes a passage useful; shuffled ties stay deterministic.
        var second = candidates.MaxBy(node => map.FindShortestPath(first.Id, node.Id).Count)!;
        SetPassage(first, second.Id);
        SetPassage(second, first.Id);
    }

    private static void SetPassage(BlackFlowSpireNode node, int pairedId)
    {
        node.Kind = BlackFlowSpireNodeKind.Event;
        node.Content = BlackFlowSpireNodeContent.Door;
        node.Repeatable = true;
        node.CanPassThrough = true;
        node.PairedNodeId = pairedId;
        node.Revealed = true;
    }
}
