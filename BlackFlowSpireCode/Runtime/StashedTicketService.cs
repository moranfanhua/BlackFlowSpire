using System.Text.Json;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Multiplayer;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Shop;
using BlackFlowSpire.Ui.Map;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Runs.History;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace BlackFlowSpire.Runtime;

internal static class StashedTicketService
{
    internal static IReadOnlyList<BlackFlowSpireStashedTicket> For(RunState state, ulong player) =>
        BlackFlowSpireGenerationService.TeamData(state).StashedTickets.GetValueOrDefault(player)?.Tickets ?? [];

    internal static ulong? EventPlayer(RunState state) => TeamSync.IsOnline
        ? BlackFlowSpireGenerationService.TeamData(state).Turn.PlayerId : LocalContext.GetMe(state)?.NetId;

    internal static bool HasEventTickets(RunState state) => EventPlayer(state) is { } id && For(state, id).Count > 0;

    internal static bool TryStash(RunState state, Player player, BlackFlowSpireShopOfferKind kind, RoomType roomType,
        (int Index, List<CardCreationResult> Cards)? opened)
    {
        var players = BlackFlowSpireGenerationService.TeamData(state).StashedTickets;
        if (!players.TryGetValue(player.NetId, out var stash))
            players.Add(player.NetId, stash = new());
        if (stash.Tickets.Count >= BlackFlowSpireStashedTickets.Capacity) return false;
        var cards = opened?.Cards.Select(candidate => BlackFlowSpireGenerationService.CaptureExpeditionCard(candidate.Card)).ToArray() ?? [];
        return stash.TryAdd(kind, roomType, opened?.Index, cards);
    }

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

    internal static Task<bool> OpenForPlayer(RunState state, Player player, long ticket, int option) =>
        ApplyChoice(state, player, ticket, option, redeem: false);

    internal static Task<bool> RedeemForPlayer(RunState state, Player player, long ticket, int index) =>
        ApplyChoice(state, player, ticket, index, redeem: true);

    private static async Task<bool> ApplyChoice(RunState state, Player player, long ticket, int value, bool redeem)
    {
        if (!TeamSync.CanTravel(state)) return false;
        if (TeamSync.IsOnline)
            return await TeamSync.Operate(state, redeem ? TeamAction.RedeemStashedTicket
                : TeamAction.OpenStashedTicket, value, ticket: ticket);
        var success = redeem ? await Redeem(state, player.NetId, ticket, value) : Open(state, player.NetId, ticket, value);
        if (success) await SaveManager.Instance.SaveRun(null);
        return success;
    }

    internal static bool Open(RunState state, ulong playerId, long id, int option)
    {
        if (!TryGetEvent(state, playerId, out _) || state.Players.FirstOrDefault(p => p.NetId == playerId) is not { } player)
            return false;
        var tickets = BlackFlowSpireGenerationService.TeamData(state).StashedTickets.GetValueOrDefault(playerId)?.Tickets;
        var index = tickets?.FindIndex(ticket => ticket.Id == id) ?? -1;
        if (index < 0 || tickets == null) return false;
        return OpenTicket(state, player, tickets, index, option, temporary: false);
    }

    internal static (CardRarity? Rarity, int Cost)[] Quote(RunState state, BlackFlowSpireStashedTicket ticket, bool temporary)
    {
        var choices = BlackFlowSpireBattleCardPackReward.Quote(state, ticket.Kind);
        return temporary ? choices.Select(c => c.Rarity == CardRarity.Uncommon ? (c.Rarity, 0) : c).ToArray() : choices;
    }

    internal static bool OpenTicket(RunState state, Player player, List<BlackFlowSpireStashedTicket> tickets,
        int index, int option, bool temporary)
    {
        var playerId = player.NetId;
        var ticket = tickets[index];
        if (ticket.OpenedOption != null) return false;
        var choices = Quote(state, ticket, temporary);
        if ((uint)option >= (uint)choices.Length) return false;
        var (rarity, cost) = choices[option];
        if (BlackFlowSpireGenerationService.GetHopeStatus(state, playerId).Balance < cost) return false;
        var options = ShopCardPack.CreateBattleOptions(player, ticket.Kind, ticket.RoomType);
        var drawn = ShopCardPack.Draw(player, options, rarity);
        if (drawn.Count == 0) return false;
        JsonElement[] cards;
        try { cards = drawn.Select(candidate => BlackFlowSpireGenerationService.CaptureExpeditionCard(candidate.Card)).ToArray(); }
        finally
        {
            foreach (var candidate in drawn) state.RemoveCard(candidate.Card);
        }
        if (!BlackFlowSpireGenerationService.TryChangeHope(state, playerId, -cost, replicated: true)) return false;
        tickets[index] = ticket with { OpenedOption = option, Cards = cards };
        BlackFlowSpireGenerationService.SaveTeamChange(state);
        return true;
    }

    internal static async Task<bool> Redeem(RunState state, ulong playerId, long id, int index)
    {
        if (!TryGetEvent(state, playerId, out var rest) || state.Players.FirstOrDefault(p => p.NetId == playerId) is not { } player)
            return false;
        var tickets = BlackFlowSpireGenerationService.TeamData(state).StashedTickets.GetValueOrDefault(playerId)?.Tickets;
        var ticket = tickets?.Find(item => item.Id == id);
        if (ticket == null || await AddChoice(state, player, ticket, index) == null) return false;
        tickets!.Remove(ticket);
        if (rest) BlackFlowSpireGenerationService.GetProgress(state).RestChoice = BlackFlowSpireRestChoice.StashedTicket;
        BlackFlowSpireGenerationService.SaveTeamChange(state);
        return true;
    }

    internal static async Task<JsonElement?> AddChoice(RunState state, Player player, BlackFlowSpireStashedTicket ticket, int index)
    {
        var playerId = player.NetId;
        if (ticket.OpenedOption is not int option || index < 0 || index >= ticket.Cards.Length) return null;
        var card = state.LoadCard(ReadCard(ticket.Cards[index]), player);
        var result = await CardPileCmd.Add(card, PileType.Deck);
        if (result.success)
        {
            BlackFlowSpireBattleCardPackReward.UpgradeRecruit(state, player, ticket.Kind, option, result.cardAdded);
            state.CurrentMapPointHistoryEntry?.GetEntry(playerId).CardChoices.Add(new CardChoiceHistoryEntry(result.cardAdded, wasPicked: true));
            return BlackFlowSpireGenerationService.CaptureExpeditionCard(result.cardAdded);
        }
        state.RemoveCard(card); // A native replacement benefit can already have been granted.
        return ticket.Cards[index];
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
