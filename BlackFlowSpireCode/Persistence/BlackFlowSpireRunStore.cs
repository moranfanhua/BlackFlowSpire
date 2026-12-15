using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib;
using STS2RitsuLib.RunData;

namespace BlackFlowSpire.Persistence;

internal static class BlackFlowSpireRunStore
{
    private static RunSavedData<BlackFlowSpireRunData>? _slot;

    internal static void Register()
    {
        _slot ??= RitsuLibFramework.GetRunSavedDataStore(Entry.ModId)
            .Register<BlackFlowSpireRunData>(Entry.ModId + "_maps_v1");
    }

    private static RunSavedData<BlackFlowSpireRunData> Slot =>
        _slot ?? throw new InvalidOperationException("BlackFlowSpire has not initialized its run-data slot.");

    internal static BlackFlowSpireRunData? GetEnabled(RunState? state) =>
        state != null && _slot != null && _slot.TryGet(state, out var data) && data.Enabled ? data : null;

    internal static bool TryGet(RunState state, out BlackFlowSpireRunData data) => Slot.TryGet(state, out data);

    internal static BlackFlowSpireRunData Get(RunState state) => Slot.Get(state);

    internal static BlackFlowSpireRunData Modify(RunState state, Action<BlackFlowSpireRunData> update) =>
        Slot.Modify(state, update);

    internal static void Set(RunState state, BlackFlowSpireRunData data) => Slot.Set(state, data);

    internal static bool IsTeamLobbyEnabled(StartRunLobby lobby) => Slot.Lobby.TryGet(lobby, out var data) && data.Enabled;

    internal static void SetTeamLobby(StartRunLobby lobby, bool enabled)
    {
        if (enabled) Slot.Lobby.Set(lobby, new BlackFlowSpireRunData
        {
            Enabled = true, TeamOwnerId = lobby.NetService.NetId
        });
        else Slot.Lobby.Remove(lobby);
    }
}
