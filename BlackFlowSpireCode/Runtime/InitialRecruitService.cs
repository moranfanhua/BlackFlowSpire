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
        or TeamAction.OpenInitial or TeamAction.RedeemInitial or TeamAction.SkipInitial;

    internal static async Task<bool> Apply(RunState state, ulong actor, TeamAction action, int value, long id)
    {
        if (state.CurrentRoom is not MapRoom || !Pending(state)
            || state.Players.FirstOrDefault(p => p.NetId == actor) is not { } player
            || !BlackFlowSpireGenerationService.TeamData(state).InitialRecruits.TryGetValue(actor, out var entry)
            || entry.Finished) return false;
        if (entry.SetId == 0)
        {
            if (action != TeamAction.SelectRecruitSet || !Select(player, entry, value)) return false;
        }
        else if (action == TeamAction.SkipInitial) entry.Tickets.Clear();
        else
        {
            var slot = entry.Tickets.FindIndex(t => t.Id == id);
            if (slot < 0) return false;
            if (action == TeamAction.OpenInitial)
                return StashedTicketService.OpenTicket(state, player, entry.Tickets, slot, value, id == entry.TemporaryId);
            var ticket = entry.Tickets[slot];
            if (action != TeamAction.RedeemInitial || await StashedTicketService.AddChoice(state, player, ticket, value) is not { } recruited)
                return false;
            entry.Recruited[id] = recruited;
            entry.Tickets.RemoveAt(slot);
        }
        BlackFlowSpireGenerationService.SaveTeamChange(state);
        return true;
    }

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
            entry.Tickets.Add(new(i + 1, tickets[i], RoomType.Monster, null, []));
        return true;
    }
}
