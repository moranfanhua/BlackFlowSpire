using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Multiplayer;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Stages.Runtime;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Persistence;

public static partial class BlackFlowSpireGenerationService
{
    internal static bool IsInPortal(RunState? state) =>
        state != null && BlackFlowSpireRunStore.GetEnabled(state) is { } data
        && data.ActivePortal is { } portal && portal.SourceActIndex == state.CurrentActIndex;

    internal static BlackFlowSpirePortalSession? GetActivePortal(RunState? state) =>
        state != null && BlackFlowSpireRunStore.GetEnabled(state) is { } data
        && data.ActivePortal is { } portal && portal.SourceActIndex == state.CurrentActIndex
            ? portal : null;

    internal static bool PreparePortal(RunState state, BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress)
    {
        if (BlackFlowSpireTeam.IsGuest || !BlackFlowSpirePortalRules.IsPending(map, progress)) return false;
        var changed = BlackFlowSpirePortalRules.Prepare(map, progress, GetEngine(state));
        if (changed) MarkChanged(state, map, progress);
        return changed;
    }

    internal static void EnterPortal(RunState state, BlackFlowSpireMap mainMap, BlackFlowSpireExplorationProgress mainProgress,
        BlackFlowSpirePortalSession session)
    {
        BlackFlowSpireEncounterService.Populate(state, session.Map);
        var engine = GetEngine(state);
        BlackFlowSpireNaturalRules.NodesRevealed(engine,
            session.Map.Nodes.Count(node => node.Revealed && node.Kind != BlackFlowSpireNodeKind.Empty));
        BlackFlowSpireCollectibleRules.RevealMap(session.Map, engine);
        BlackFlowSpireRunStore.Modify(state, data =>
        {
            data.Maps[state.CurrentActIndex] = mainMap;
            data.Progress[state.CurrentActIndex] = mainProgress;
            data.ActivePortal = session;
        });
    }

    internal static (BlackFlowSpireMap MainMap, BlackFlowSpireExplorationProgress MainProgress, int SourceNodeId)? ExitPortal(RunState state)
    {
        var act = state.CurrentActIndex;
        var data = BlackFlowSpireRunStore.Get(state);
        if (data.ActivePortal is not { } portal || portal.SourceActIndex != act) return null;
        var sourceNodeId = portal.SourceNodeId;
        var mainMap = data.Maps[act];
        var mainProgress = data.Progress[act];
        BlackFlowSpireRunStore.Modify(state, saved => saved.ActivePortal = null);
        return (mainMap, mainProgress, sourceNodeId);
    }
}
