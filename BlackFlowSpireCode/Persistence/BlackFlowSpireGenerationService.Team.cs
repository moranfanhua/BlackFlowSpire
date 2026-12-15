using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Integration;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;

namespace BlackFlowSpire.Persistence;

public static partial class BlackFlowSpireGenerationService
{
    internal static BlackFlowSpireRunData TeamData(RunState state) => _slot!.Get(state);
    internal static void SaveTeamChange(RunState state) => _slot!.Set(state, _slot.Get(state));
    internal static ulong? GetTeamOwnerId(RunState state) => _slot!.Get(state).TeamOwnerId;
    internal static long GetCommandId(RunState state) => _slot!.Get(state).TeamCommandId;
    internal static void SetCommandId(RunState state, long id) => _slot!.Modify(state, data => data.TeamCommandId = id);

    internal static BlackFlowSpireRunData CaptureFloor(RunState state)
    {
        GetProgress(state);
        return _slot!.Get(state).ActiveFloor(state.CurrentActIndex);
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
        var saved = _slot!.Get(state);
        authoritative.KeepOtherFloors(saved, act);
        _slot.Set(state, authoritative);
        if (state.Map is BlackFlowSpireActMap adapter && adapter.Rebind(activeMap)) return;
        state.Map = new BlackFlowSpireActMap(activeMap);
    }

    internal static bool IsTeamLobbyEnabled(StartRunLobby lobby) => _slot!.Lobby.TryGet(lobby, out var data) && data.Enabled;

    internal static void SetTeamLobby(StartRunLobby lobby, bool enabled)
    {
        if (enabled) _slot!.Lobby.Set(lobby, new BlackFlowSpireRunData
        {
            Enabled = true, TeamOwnerId = lobby.NetService.NetId
        });
        else _slot!.Lobby.Remove(lobby);
    }
}
