using BlackFlowSpire.Recruitment;
using MegaCrit.Sts2.Core.Rooms;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Persistence;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace BlackFlowSpire.Multiplayer;

internal static partial class TeamSync
{
    internal static void IssueTickets(RunState state, BlackFlowSpireShopOfferKind kind)
    {
        var tickets = BlackFlowSpireGenerationService.TeamData(state).ShopTickets;
        var purchase = SessionFor(state).Active;
        foreach (var player in state.Players)
        {
            string[] options = [];
            if (kind == BlackFlowSpireShopOfferKind.PotionPack)
                options = PotionFactory.CreateRandomPotionsOutOfCombat(player, 3, player.PlayerRng.Shops)
                    .Select(p => p.Id.ToString()).ToArray();
            else if (kind is not (BlackFlowSpireShopOfferKind.RemoveCard or BlackFlowSpireShopOfferKind.UpgradeCard))
            {
                IssueShopRecruit(player, purchase, kind);
                continue;
            }
            tickets.Add(new(purchase, player.NetId, kind, options));
        }
        BlackFlowSpireGenerationService.SaveTeamChange(state);
    }

    internal static string ShopId(long purchase) => purchase.ToString(System.Globalization.CultureInfo.InvariantCulture);

    internal static void IssueShopRecruit(Player player, long purchase, BlackFlowSpireShopOfferKind kind)
    {
        var state = (RunState)player.RunState;
        RecruitService.Issue(player, RecruitSource.Shop, ShopId(purchase), kind, RoomType.Shop);
        BlackFlowSpireGenerationService.TeamData(state).ShopTickets.Add(new(purchase, player.NetId, kind, []));
        BlackFlowSpireGenerationService.SaveTeamChange(state);
    }

    private static Task<bool> ClaimTicket(RunState state, TeamCommand command) =>
        ClaimTicket(state, command.Actor, command.Ticket, command.Argument, command.Key, command.Recruit);

    internal static async Task<bool> ClaimTicket(RunState state, ulong actor, long purchase, int index, string? key,
        RecruitDecision? decision)
    {
        var data = BlackFlowSpireGenerationService.TeamData(state);
        var ticket = data.ShopTickets.FirstOrDefault(t => t.Player == actor && t.Purchase == purchase);
        if (ticket == null) return false;
        var player = state.Players.Single(p => p.NetId == actor);
        if (ticket.Kind is BlackFlowSpireShopOfferKind.PotionPack or BlackFlowSpireShopOfferKind.RemoveCard
            or BlackFlowSpireShopOfferKind.UpgradeCard)
        {
            if (index < -1 || index >= 0 && !await ApplyShopChoice(state, player, ticket, index, key)) return false;
        }
        else
        {
            var recruit = data.FindRecruitTicket(actor, RecruitSource.Shop, ShopId(purchase));
            var selection = index switch
            {
                RecruitSelection.StashIndex => new RecruitSelection(Stash: true),
                RecruitSelection.SkipIndex => new RecruitSelection(),
                0 when decision != null => new RecruitSelection(decision),
                _ => null
            };
            if (recruit == null || selection == null || !await RecruitService.ResolveReward(player, recruit, selection)) return false;
        }
        data.ShopTickets.Remove(ticket);
        BlackFlowSpireGenerationService.SaveTeamChange(state);
        return true;
    }

    private static async Task<bool> ApplyShopChoice(RunState state, Player player, BlackFlowSpireShopTicket ticket, int index, string? key)
    {
        switch (ticket.Kind)
        {
            case BlackFlowSpireShopOfferKind.RemoveCard:
            case BlackFlowSpireShopOfferKind.UpgradeCard:
                if (player.Deck.Cards.ElementAtOrDefault(index) is not { } card
                    || BlackFlowSpireGenerationService.CaptureExpeditionCard(card).GetRawText() != key) return false;
                if (ticket.Kind == BlackFlowSpireShopOfferKind.UpgradeCard && card.IsUpgradable) CardCmd.Upgrade(card);
                else if (ticket.Kind == BlackFlowSpireShopOfferKind.RemoveCard && card.IsRemovable) await CardPileCmd.RemoveFromDeck(card);
                else return false;
                break;
            case BlackFlowSpireShopOfferKind.PotionPack:
                if (index >= ticket.Options.Length) return false;
                var potion = SaveUtil.PotionOrDeprecated(ModelId.Deserialize(ticket.Options[index])).ToMutable();
                if (!(await PotionCmd.TryToProcure(potion, player)).success) return false;
                state.CurrentMapPointHistoryEntry?.GetEntry(player.NetId).BoughtPotions.Add(potion.Id);
                break;
            default: return false;
        }
        return true;
    }

    internal static bool Idle(RunState state) => !SessionFor(state).CommandQueued;
}
