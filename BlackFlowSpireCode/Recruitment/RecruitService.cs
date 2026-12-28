using BlackFlowSpire.Parts;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Shop;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Runs.History;

namespace BlackFlowSpire.Recruitment;

internal enum RecruitOutcome { Rejected, Recruited, Upgraded, Prevented }
internal readonly record struct RecruitResult(RecruitOutcome Outcome, CardModel? Card = null);

internal static class RecruitService
{
    internal static RecruitTicket Issue(Player player, RecruitSource source, string id,
        BlackFlowSpireShopOfferKind kind, RoomType room, bool temporary = false)
    {
        var run = (RunState)player.RunState;
        var data = BlackFlowSpireGenerationService.TeamData(run);
        if (data.FindRecruitTicket(player.NetId, source, id) is { } existing) return existing;
        var ticket = data.IssueRecruitTicket(player.NetId, source, id, kind,
            temporary, () => ShopCardPack.DrawRecruitPool(player, kind, room));
        BlackFlowSpireGenerationService.SaveTeamChange(run);
        return ticket;
    }

    internal static async Task<bool> ResolveReward(Player player, RecruitTicket ticket, RecruitSelection selection)
    {
        if (ticket.Source is not (RecruitSource.Battle or RecruitSource.Shop)) return false;
        if (selection.Stash) return Stash(player, ticket);
        if (selection.Decision != null)
            return (await Submit(player, ticket, selection.Decision)).Outcome != RecruitOutcome.Rejected;
        var run = (RunState)player.RunState;
        var data = RunStore.GetEnabled(run);
        if (data == null || ticket.Consumed || !ReferenceEquals(ticket,
                data.FindRecruitTicket(player.NetId, ticket.Source, ticket.SourceId))) return false;
        var history = run.CurrentMapPointHistoryEntry?.GetEntry(player.NetId);
        if (history != null)
            foreach (var saved in ticket.Cards)
                history.CardChoices.Add(new CardChoiceHistoryEntry { Card = RecruitOffer.Read(saved), wasPicked = false });
        ticket.Consume();
        BlackFlowSpireGenerationService.SaveTeamChange(run);
        return true;
    }

    private static bool Stash(Player player, RecruitTicket ticket)
    {
        var run = (RunState)player.RunState;
        if (player.NetId != ticket.PlayerId || RunStore.GetEnabled(run)?.TryStashRecruit(ticket) != true)
            return false;
        BlackFlowSpireGenerationService.SaveTeamChange(run);
        return true;
    }

    // The source adapter validates room/turn and supplies the active ticket independently
    // of the submitted decision. Rebuild from the live deck and squad before paying.
    internal static async Task<RecruitResult> Submit(Player player, RecruitTicket ticket, RecruitDecision decision)
    {
        var run = (RunState)player.RunState;
        if (RunStore.GetEnabled(run) is not { } data || player.Creature.IsDead || ticket.Consumed
            || ticket.PlayerId != player.NetId || !ReferenceEquals(data.FindRecruitTicket(
                player.NetId, decision.Source, decision.SourceId), ticket)) return default;
        var offer = RecruitOffer.Build(data, player, ticket);
        var entry = offer.Entries.FirstOrDefault(e => e.Decision == decision);
        if (entry is not { Affordable: true }) return default;

        RecruitResult result = default;
        try
        {
            if (!await data.TryRedeemRecruit(ticket, entry.Price.HopeCost, Apply)) return default;
            var history = run.CurrentMapPointHistoryEntry?.GetEntry(player.NetId);
            if (history != null)
            {
                if (result is { Outcome: RecruitOutcome.Recruited, Card: { } added })
                {
                    history.CardChoices.Add(new CardChoiceHistoryEntry(added, wasPicked: true));
                    if (ticket.Source == RecruitSource.Shop && added.Pool.IsColorless)
                        history.BoughtColorless.Add(added.Id);
                }
                foreach (var option in offer.Entries)
                    if (option.Decision.Action == RecruitAction.NewCard && option != entry)
                        history.CardChoices.Add(new CardChoiceHistoryEntry(option.Card, wasPicked: false));
            }
            return result;
        }
        finally
        {
            if (ticket.Consumed) BlackFlowSpireGenerationService.SaveTeamChange(run);
        }

        async Task<bool> Apply()
        {
            if (entry.DeckIndex is int index)
            {
                var target = player.Deck.Cards[index];
                try { CardCmd.Upgrade(target); }
                finally { if (target.IsUpgraded) ticket.Consume(); }
                if (!target.IsUpgraded) return false;
                result = new(RecruitOutcome.Upgraded, target);
                return true;
            }

            var chosen = run.LoadCard(RecruitOffer.Read(ticket.Cards[decision.Index]), player);
            try
            {
                var addition = await CardPileCmd.Add(chosen, PileType.Deck);
                // A living player's freshly loaded card can be prevented by a native
                // hook which already awarded a replacement benefit. Never retry it.
                ticket.Consume();
                if (!addition.success)
                {
                    result = new(RecruitOutcome.Prevented);
                    return true;
                }

                var added = addition.cardAdded;
                if (entry.IsDirectUpgrade && added.Owner == player && added.Pile?.Type == PileType.Deck
                    && added.Rarity == entry.Rarity && RecruitOffer.CanDirectUpgrade(data, ticket, added))
                {
                    try { CardCmd.Upgrade(added); }
                    finally { if (added.IsUpgraded) data.Squad.UsedRecruitUpgrades.Add(player.NetId); }
                }
                result = new(RecruitOutcome.Recruited, added);
                return true;
            }
            finally
            {
                if (!ticket.Consumed && chosen.Pile?.Type == PileType.Deck) ticket.Consume();
                else if (chosen.Pile == null && run.ContainsCard(chosen)) run.RemoveCard(chosen);
            }
        }
    }
}
