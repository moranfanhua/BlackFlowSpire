using BlackFlowSpire.Recruitment;
using BlackFlowSpire.Multiplayer;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.RecruitSets;
using BlackFlowSpire.Shop;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Runtime;

internal static class InitialRecruitService
{
    internal static bool Pending(RunState state) => state.CurrentActIndex == 0
        && RunStore.GetEnabled(state) is { ActivePortal: null } data
        && data.Progress.TryGetValue(0, out var progress) && progress.StepsTaken == 0
        && data.InitialRecruits.Any(p => !p.Value.Finished && (!TeamSync.IsOnline
            || RunManager.Instance.RunLobby?.PlayerIds.Contains(p.Key) != false));

    internal static bool IsAction(TeamAction action) => action is TeamAction.SelectRecruitSet
        or TeamAction.RedeemInitial or TeamAction.SkipInitial;

    internal static async Task<bool> Apply(RunState state, ulong actor, TeamAction action, int value, long id, RecruitDecision? decision = null)
    {
        if (state.CurrentRoom is not MapRoom || !Pending(state)
            || state.Players.FirstOrDefault(p => p.NetId == actor) is not { } player
            || !BlackFlowSpireGenerationService.TeamData(state).InitialRecruits.TryGetValue(actor, out var entry)
            || entry.Finished) return false;
        if (entry.SetId == 0)
        {
            if (action != TeamAction.SelectRecruitSet || !Select(player, entry, value)) return false;
        }
        else if (action == TeamAction.SkipInitial)
        {
            foreach (var remaining in entry.Tickets)
                Ticket(state, actor, remaining)?.Consume();
            entry.Tickets.Clear();
        }
        else
        {
            if (action != TeamAction.RedeemInitial || decision == null || !entry.Tickets.Contains(id)
                || Ticket(state, actor, id) is not { } ticket) return false;
            var result = await RecruitService.Submit(player, ticket, decision);
            if (result.Outcome == RecruitOutcome.Rejected) return false;
            if (result.Card != null) entry.Recruited[id] = BlackFlowSpireGenerationService.CaptureCard(result.Card);
            entry.Tickets.Remove(id);
        }
        BlackFlowSpireGenerationService.SaveTeamChange(state);
        return true;
    }

    internal static RecruitTicket? Ticket(RunState state, ulong player, long id) =>
        BlackFlowSpireGenerationService.TeamData(state).FindRecruitTicket(player, RecruitSource.Initial,
            id.ToString(System.Globalization.CultureInfo.InvariantCulture));

    private static bool Select(Player player, InitialRecruitment entry, int id)
    {
        if (!RecruitSetRegistry.All.TryGetValue(id, out var set)) return false;
        var tickets = set.Tickets.ToArray();
        if (set.Random)
        {
            var pools = RecruitSetRegistry.Packs.ToDictionary(kind => kind, kind =>
                ShopCardPack.GetPossibleCards(player, ShopCardPack.CreateBattleOptions(player, kind, RoomType.Monster))
                    .Select(card => card.Rarity).ToHashSet());
            var available = pools.Where(p => p.Value.Count > 0).Select(p => p.Key).ToArray();
            var uncommon = pools.Where(p => p.Value.Contains(CardRarity.Uncommon)).Select(p => p.Key).ToArray();
            if (uncommon.Length == 0) return false;
            int temporary;
            (tickets, temporary) = RecruitSetRegistry.Roll(set, available, uncommon, n => player.PlayerRng.Rewards.NextInt(n));
            entry.TemporaryId = temporary + 1;
        }
        entry.SetId = id;
        for (var i = 0; i < tickets.Length; i++)
        {
            long slot = i + 1;
            RecruitService.Issue(player, RecruitSource.Initial, slot.ToString(System.Globalization.CultureInfo.InvariantCulture),
                tickets[i], RoomType.Monster, slot == entry.TemporaryId);
            entry.Tickets.Add(slot);
        }
        return true;
    }
}
