using BlackFlowSpire.Abstract.Squads;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Multiplayer;
using BlackFlowSpire.Persistence;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Squads.Runtime;

internal static class SquadService
{
    internal static BlackFlowSpireSquadBehavior? Current(RunState state) => RunStore.GetEnabled(state)?.Squad.Current;

    internal static bool Pending(RunState state) => state.CurrentActIndex == 0
        && RunStore.GetEnabled(state) is { ActivePortal: null } data
        && data.Maps.TryGetValue(0, out var map) && data.Progress.TryGetValue(0, out var progress)
        && data.Squad.IsPending(map, progress);

    internal static bool Select(RunState state, int id)
    {
        if (TeamSync.IsGuest || !Pending(state) || BlackFlowSpireSquadRegistry.Find(id) is not { } squad) return false;
        var selected = false;
        RunStore.Modify(state, data =>
        {
            if (!data.Squad.TrySelect(id, new(data.Maps[0], data.Progress[0], data.Engine))) return;
            (data.TargetLife, data.MaxTargetLife) = squad.StartingLife(data.TargetLife, data.MaxTargetLife);
            selected = true;
        });
        return selected;
    }

    internal static void EnterFloor(RunState state, BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress)
    {
        if (TeamSync.IsGuest || map.IsPortal || RunStore.GetEnabled(state) is not { } data
            || data.Squad.Id == 0 || map.ActIndex <= data.Squad.LastEnteredActIndex) return;
        RunStore.Modify(state, saved => saved.Squad.TryEnterFloor(new(map, progress, saved.Engine)));
    }
}
