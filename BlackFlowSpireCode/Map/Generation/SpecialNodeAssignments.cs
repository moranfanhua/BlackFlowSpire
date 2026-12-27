using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Topia;

namespace BlackFlowSpire.Map.Generation;

internal static class SpecialNodeAssignments
{
    public static void Populate(BlackFlowSpireMap map)
    {
        // The first floor only rolls the shortcut after ordinary nodes and shops.
        if (map.ActIndex == 0)
        {
            BlackFlowSpireFloorExitRules.Populate(map);
            return;
        }

        var assignments = new List<Action<BlackFlowSpireMap>>
        {
            BlackFlowSpireFloorExitRules.Populate, PassageAssignments.Populate, VantageAssignments.Populate,
            BlackFlowSpireRestRules.Populate, SacrificeRules.Populate, ExpeditionRules.Populate,
            EmployRules.Populate, BlackFlowSpirePortalRules.Populate
        };
        if (BlackFlowSpireTopiaRules.ForcesResidentStronghold(map))
            ResidentAssignments.AssignStronghold(map);
        else
            assignments.Add(ResidentAssignments.AssignStronghold);

        new StableRandom(map.Seed, map.ActIndex, "special-node-order").Shuffle(assignments);
        foreach (var assign in assignments) assign(map);
        BlackFlowSpireResidentRules.Populate(map);
    }

    // Reserve the last incident globally, even when only some nodes meet a distance rule.
    internal static BlackFlowSpireNode[] Candidates(BlackFlowSpireMap map,
        Func<BlackFlowSpireNode, bool>? eligible = null, int required = 1)
    {
        // Residents spawn after placement. Keep the last clearing inside the stronghold's radius.
        var home = map.Nodes.FirstOrDefault(node => node.Content == BlackFlowSpireNodeContent.BattleSavage);
        BlackFlowSpireNode? reserved = null;
        if (home != null)
        {
            var nearby = map.Nodes.Where(node => node.Kind == BlackFlowSpireNodeKind.Empty && !node.Completed
                && node.Id != map.StartNodeId && map.FindShortestPath(home.Id, node.Id).Count - 1
                    <= BlackFlowSpireResidentRules.InitialRadius).Take(required + 1).ToArray();
            if (nearby.Length <= required)
                reserved = nearby.FirstOrDefault();
        }
        var available = map.Nodes.Where(node => node != reserved && node.Id != map.StartNodeId && !node.Completed
            && node.Details == null && (node.Kind == BlackFlowSpireNodeKind.Empty || node.Content == BlackFlowSpireNodeContent.Event)
            && (eligible == null || eligible(node))).OrderBy(node => node.Id).ToArray();
        var empty = available.Where(node => node.Kind == BlackFlowSpireNodeKind.Empty).ToArray();
        if (empty.Length >= required) return empty;
        var incidents = available.Where(node => node.Content == BlackFlowSpireNodeContent.Event).ToArray();
        if (incidents.Length + empty.Length < required
            || map.Nodes.Count(node => node.Content == BlackFlowSpireNodeContent.Event) <= required - empty.Length)
            return [];
        return [.. empty, .. incidents];
    }

    internal static BlackFlowSpireNode? Place(BlackFlowSpireMap map, StableRandom random,
        BlackFlowSpireNodeContent content, Func<BlackFlowSpireNode, bool>? eligible = null)
    {
        var candidates = Candidates(map, eligible);
        if (candidates.Length == 0) return null;
        var node = candidates[random.Next(candidates.Length)];
        node.Kind = BlackFlowSpireNodeKind.Event;
        node.Content = content;
        return node;
    }
}
