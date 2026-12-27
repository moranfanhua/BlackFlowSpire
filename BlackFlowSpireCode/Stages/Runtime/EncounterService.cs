using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Topia;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Stages.Runtime;

internal static class EncounterService
{
    public static void Populate(RunState state, BlackFlowSpireMap map)
    {
        var bossId = map.GetNode(map.BossNodeId).Content == BlackFlowSpireNodeContent.Boss
            ? state.Act.BossEncounter.Id.ToString() : null;
        var assignments = BlackFlowSpireStageAssignments.Build(map, state.Act.Id.Entry, bossId);
        ApplyAssignments(state, map, assignments);
        if (map.HuntSetup == null && BlackFlowSpireStageAssignments.BuildHunt(map) is { } hunt)
        {
            var setup = EncounterFactory.CreateSetup(state, hunt.Stage, hunt.Seed);
            setup.Special = BlackFlowSpireSpecialEncounter.Hunt;
            map.HuntSetup = setup;
        }
        ResidentEncounterService.Populate(state, map);
        Entry.Logger.Info($"[BlackFlowSpire] Fixed stage variants for floor {map.ActIndex + 1} ({state.Act.Id.Entry}): {assignments.Count} nodes.");
    }

    internal static void PopulateRefreshed(RunState state, BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress)
    {
        if (!BlackFlowSpireTopiaRules.RefreshesUnvisitedNodesOnMove(map)) return;
        var assignments = BlackFlowSpireStageAssignments.BuildRefreshed(map, state.Act.Id.Entry,
            BlackFlowSpireTopiaRules.NodeRefreshRandom(map, progress));
        ApplyAssignments(state, map, assignments);
    }

    private static void ApplyAssignments(RunState state, BlackFlowSpireMap map,
        IReadOnlyDictionary<int, BlackFlowSpireStageAssignment> assignments)
    {
        foreach (var (nodeId, assignment) in assignments)
        {
            var node = map.GetNode(nodeId);
            node.CombatSetup = EncounterFactory.CreateSetup(state, assignment.Stage, assignment.Seed);
            node.Details ??= assignment.Stage.CreateDetails();
        }
    }

    public static EncounterModel CreateEncounter(RunState state, BlackFlowSpireCombatSetup setup)
    {
        var encounter = EncounterFactory.Create(state, setup);
        Entry.Logger.Info($"[BlackFlowSpire] Enter fixed encounter {setup.EncounterId}: {string.Join(",", setup.Enemies.Select(enemy => enemy.MonsterId))}");
        return encounter;
    }
}
