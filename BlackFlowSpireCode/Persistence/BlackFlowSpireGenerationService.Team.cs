using BlackFlowSpire.Integration.Adapters;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Persistence;

public static partial class BlackFlowSpireGenerationService
{
    internal static BlackFlowSpireRunData TeamData(RunState state) => BlackFlowSpireRunStore.Get(state);
    internal static void SaveTeamChange(RunState state) => BlackFlowSpireRunStore.Set(state, BlackFlowSpireRunStore.Get(state));
    internal static ulong? GetTeamOwnerId(RunState state) => BlackFlowSpireRunStore.Get(state).TeamOwnerId;
    internal static long GetCommandId(RunState state) => BlackFlowSpireRunStore.Get(state).TeamCommandId;
    internal static void SetCommandId(RunState state, long id) => BlackFlowSpireRunStore.Modify(state, data => data.TeamCommandId = id);

    internal static BlackFlowSpireRunData CaptureFloor(RunState state)
    {
        GetProgress(state);
        return BlackFlowSpireRunStore.Get(state).ActiveFloor(state.CurrentActIndex);
    }

    internal static void ApplyFloor(RunState state, BlackFlowSpireRunData authoritative)
    {
        var act = state.CurrentActIndex;
        if (authoritative.SchemaVersion != BlackFlowSpireRunData.CurrentSchemaVersion || !authoritative.Enabled
            || !authoritative.Maps.TryGetValue(act, out var map) || map.ActIndex != act || !authoritative.Progress.ContainsKey(act))
            throw new InvalidDataException("Invalid authoritative forest floor.");
        BlackFlowSpireMapValidator.Validate(map);
        var activeMap = map;
        if (authoritative.ActivePortal is { } portal)
        {
            if (portal.SourceActIndex != act)
                throw new InvalidDataException("Invalid authoritative portal floor.");
            BlackFlowSpireMapValidator.Validate(portal.Map);
            activeMap = portal.Map;
        }
        var saved = BlackFlowSpireRunStore.Get(state);
        authoritative.KeepOtherFloors(saved, act);
        BlackFlowSpireRunStore.Set(state, authoritative);
        if (state.Map is BlackFlowSpireActMap adapter && adapter.Rebind(activeMap)) return;
        state.Map = new BlackFlowSpireActMap(activeMap);
    }
}
