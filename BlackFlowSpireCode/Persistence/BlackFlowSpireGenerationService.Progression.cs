using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Multiplayer;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Persistence;

public static partial class BlackFlowSpireGenerationService
{
    public static int GetHope(RunState state) => GetHopeStatus(state).Balance;

    private static ulong LocalPlayerId(RunState state) => (LocalContext.GetMe(state) ?? state.Players.Single()).NetId;

    internal static BlackFlowSpireHope GetHopeStatus(RunState state) => GetHopeStatus(state, LocalPlayerId(state));

    internal static BlackFlowSpireHope GetHopeStatus(RunState state, ulong playerId) => BlackFlowSpireRunStore.Get(state).GetHope(playerId);

    internal static int GetCommandExperience(RunState state) => BlackFlowSpireRunStore.Get(state).CommandExperience;

    internal static int GetHandSizeBonus(RunState state) =>
        BlackFlowSpireRunStore.GetEnabled(state) is { } data
            ? Math.Min(10, data.RestHandSizeBonus + BlackFlowSpireCommandLevel.FromExperience(data.CommandExperience).HandSizeBonus
                + BlackFlowSpireCollectibleRules.HandSizeBonus(data.Engine.Collectibles))
            : 0;

    // Gains raise both values. Spending reduces only the balance.
    public static bool TryChangeHope(RunState state, int delta, bool replicated = false) =>
        IsEnabled(state) && TryChangeHope(state, LocalPlayerId(state), delta, replicated);

    internal static bool TryChangeHope(RunState state, ulong playerId, int delta, bool replicated = false)
    {
        if (!IsEnabled(state) || (!replicated && BlackFlowSpireTeam.IsGuest)) return false;
        if (delta == 0) return true;
        var changed = false;
        BlackFlowSpireRunStore.Modify(state, data => changed = data.TryChangeHope(playerId, delta));
        if (changed && !replicated) BlackFlowSpireTeam.Publish(state);
        return changed;
    }

    internal static void RefundHope(RunState state, ulong playerId, int amount)
    {
        if (amount == 0 || BlackFlowSpireTeam.IsGuest) return;
        BlackFlowSpireRunStore.Modify(state, data => data.RefundHope(playerId, amount));
        BlackFlowSpireTeam.Publish(state);
    }

    internal static (int Experience, int Hope) GrantCommandExperience(RunState state, int amount)
    {
        if (amount <= 0) return default;
        (int Experience, int Hope) reward = default;
        BlackFlowSpireRunStore.Modify(state, data =>
        {
            var previous = Math.Clamp(data.CommandExperience, 0, BlackFlowSpireCommandLevel.MaximumExperience);
            var next = previous + Math.Min(amount, BlackFlowSpireCommandLevel.MaximumExperience - previous);
            if (previous == next) return;
            var earned = BlackFlowSpireCommandLevel.FromExperience(next).HopeEarned
                - BlackFlowSpireCommandLevel.FromExperience(previous).HopeEarned;
            GrantTeamHope(state, data, earned);
            data.CommandExperience = next;
            reward = (next - previous, earned);
        });
        return reward;
    }

    private static void GrantTeamHope(RunState state, BlackFlowSpireRunData data, int amount) =>
        data.GrantHopeToPlayers(state.Players.Select(player => player.NetId), amount);
}
