using BlackFlowSpire.Recruitment;
using System.Text.Json;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Multiplayer;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Ui.Map;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace BlackFlowSpire.Runtime;

internal static class StashedTicketService
{
    internal static IReadOnlyList<RecruitTicket> For(RunState state, ulong player) =>
        BlackFlowSpireGenerationService.TeamData(state).RecruitTickets
            .Where(t => t.PlayerId == player && t.Source == RecruitSource.Stashed && !t.Consumed).ToArray();

    internal static ulong? EventPlayer(RunState state) => TeamSync.IsOnline
        ? BlackFlowSpireGenerationService.TeamData(state).Turn.PlayerId : LocalContext.GetMe(state)?.NetId;

    internal static int RemainingUses(RunState state, ulong player)
    {
        if (!TryGetEvent(state, player, out var rest)) return 0;
        var count = For(state, player).Count;
        return rest ? Math.Min(1, count) : count;
    }

    internal static bool HasEventTickets(RunState state) => EventPlayer(state) is { } id && For(state, id).Count > 0;

    // A remote player may stash or recruit after the host's map checkpoint.
    // Event redemptions instead commit through the team command after removing the ticket.
    internal static async Task SaveBattleTicket(RunState state)
    {
        BlackFlowSpireGenerationService.SaveTeamChange(state);
        if (TeamSync.IsHost && NMapScreen.Instance is { IsOpen: true } mapScreen
            && !BlackFlowSpireMapUi.IsInspection(mapScreen)
            && BlackFlowSpireGenerationService.GetProgress(state).PendingNodeId == null)
        {
            TeamSync.Publish(state);
            await TaskHelper.RunSafely(SaveManager.Instance.SaveRun(null));
        }
    }

    internal static async Task<bool> RedeemForPlayer(RunState state, Player player, RecruitDecision decision)
    {
        if (!TeamSync.CanTravel(state)) return false;
        if (TeamSync.IsOnline)
            return await TeamSync.Operate(state, TeamAction.RedeemStashedTicket, recruit: decision);
        if (!await Redeem(state, player.NetId, decision)) return false;
        await SaveManager.Instance.SaveRun(null);
        return true;
    }

    internal static async Task<bool> Redeem(RunState state, ulong playerId, RecruitDecision? decision)
    {
        if (decision == null || !TryGetEvent(state, playerId, out var rest)
            || state.Players.FirstOrDefault(p => p.NetId == playerId) is not { } player
            || For(state, playerId).FirstOrDefault(t => t.SourceId == decision.SourceId) is not { } ticket
            || (await RecruitService.Submit(player, ticket, decision)).Outcome == RecruitOutcome.Rejected) return false;
        if (rest) BlackFlowSpireGenerationService.GetProgress(state).RestChoice = BlackFlowSpireRestChoice.StashedTicket;
        BlackFlowSpireGenerationService.SaveTeamChange(state);
        return true;
    }

    internal static SerializableCard ReadCard(JsonElement saved) =>
        saved.Deserialize<SerializableCard>(JsonSerializationUtility.Options) ?? throw new InvalidDataException("Missing stashed ticket card.");

    private static bool TryGetEvent(RunState state, ulong player, out bool rest)
    {
        rest = false;
        if (!BlackFlowSpireGenerationService.IsEnabled(state) || state.CurrentRoom is not MapRoom || EventPlayer(state) != player)
            return false;
        var map = BlackFlowSpireGenerationService.GetOrGenerate(state);
        var progress = BlackFlowSpireGenerationService.GetProgress(state);
        rest = !progress.RestChoice.HasValue && BlackFlowSpireRestRules.IsPending(map, progress);
        return rest || map.GetNode(map.PositionNodeId).Content == BlackFlowSpireNodeContent.Final
            && BlackFlowSpireFloorExitRules.IsPending(map, progress);
    }
}
