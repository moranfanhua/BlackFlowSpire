using BlackFlowSpire.Abstract.Squads;
using BlackFlowSpire.Collectibles.Runtime;
using BlackFlowSpire.Parts.Runtime;
using BlackFlowSpire.Runtime;
using BlackFlowSpire.Map.Generation;
using MegaCrit.Sts2.Core.Entities.Cards;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Multiplayer;
using BlackFlowSpire.Persistence;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Squads.Runtime;

internal static class SquadService
{
    internal static BlackFlowSpireSquadBehavior? Current(RunState state) => RunStore.GetEnabled(state)?.Squad.Current;

    internal static bool Opening(RunState state) => Pending(state) || InitialRecruitService.Pending(state);

    internal static bool Pending(RunState state) => state.CurrentActIndex == 0
        && RunStore.GetEnabled(state) is { ActivePortal: null } data
        && data.Maps.TryGetValue(0, out var map) && data.Progress.TryGetValue(0, out var progress)
        && data.Squad.IsPending(map, progress);

    internal static async Task<bool> Select(RunState state, int id)
    {
        if (TeamSync.IsGuest || !Pending(state) || BlackFlowSpireSquadRegistry.Find(id) is not { } squad) return false;
        var reserves = DrawReserves(state, squad.ReserveCardCount, CardRarity.Common)
            .Concat(DrawReserves(state, squad.UncommonReserveCardCount, CardRarity.Uncommon)).ToArray();
        var selected = false;
        RunStore.Modify(state, data =>
        {
            if (!data.Squad.TrySelect(id, new(data.Maps[0], data.Progress[0], data.Engine))) return;
            (data.TargetLife, data.MaxTargetLife) = squad.StartingLife(data.TargetLife, data.MaxTargetLife);
            foreach (var (playerId, card) in reserves)
                BlackFlowSpireGenerationService.AddEmployedCard(data, playerId, card, permanent: true);
            foreach (var player in state.Players)
                data.InitialRecruits.Add(player.NetId, new());
            data.GrantHopeToPlayers(state.Players.Select(player => player.NetId), squad.StartingHope);
            data.Engine.Collectibles.PendingGold += squad.StartingIngots * BlackFlowSpirePartService.GoldPerOriginium;
            if (squad.StartingCollectible > 0)
            {
                var item = Collectibles.BlackFlowSpireCollectibleCatalog.Find(squad.StartingCollectible)
                    ?? throw new InvalidOperationException("Missing squad collectible.");
                BlackFlowSpireGenerationService.GrantCollectible(state, data, data.Maps[0], item);
            }
            selected = true;
        });
        if (selected)
            await BlackFlowSpireCollectibleService.SettleGold(state, BlackFlowSpireGenerationService.GetOrGenerate(state));
        return selected;
    }

    internal static void EnterFloor(RunState state, BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress)
    {
        if (TeamSync.IsGuest || map.IsPortal || RunStore.GetEnabled(state) is not { } data
            || data.Squad.Id == 0 || map.ActIndex <= data.Squad.LastEnteredActIndex) return;
        RunStore.Modify(state, saved => saved.Squad.TryEnterFloor(new(map, progress, saved.Engine)));
    }

    private static IEnumerable<(ulong PlayerId, System.Text.Json.JsonElement Card)> DrawReserves(RunState state, int count, CardRarity rarity)
    {
        if (count == 0) yield break;
        var map = BlackFlowSpireGenerationService.GetOrGenerate(state);
        foreach (var player in state.Players.OrderBy(p => p.NetId))
        {
            var pool = player.Character.CardPool.AllCards
                .Where(card => card.Rarity == rarity && card.IsAllowedInRun(state))
                .DistinctBy(card => card.Id).OrderBy(card => card.Id.Category, StringComparer.Ordinal)
                .ThenBy(card => card.Id.Entry, StringComparer.Ordinal).ToList();
            if (pool.Count == 0) continue;
            var rng = new StableRandom(map.Seed, map.ActIndex, FormattableString.Invariant($"squad/reserve/v2/{rarity}/{player.NetId}"));
            rng.Shuffle(pool);
            for (var i = 0; i < count; i++)
            {
                var card = pool[i % pool.Count].ToMutable();
                card.Owner = player;
                yield return (player.NetId, BlackFlowSpireGenerationService.CaptureCard(card));
            }
        }
    }

    internal static void EnterTrader(RunState state, BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress)
    {
        if (TeamSync.IsGuest || progress.PendingNodeId != map.PositionNodeId
            || map.GetNode(map.PositionNodeId).Content != BlackFlowSpireNodeContent.Shop
            || BlackFlowSpireResidentRules.Occupant(map, map.PositionNodeId) != null) return;
        Current(state)?.OnTraderEntered(new(map, progress, BlackFlowSpireGenerationService.GetEngine(state)));
    }

    internal static async Task PartsSold(RunState state, int count)
    {
        if (TeamSync.IsGuest || count <= 0 || Current(state) is not { } squad) return;
        if (BlackFlowSpireGenerationService.GetActiveMap(state) is not { } map) return;
        var progress = BlackFlowSpireGenerationService.GetProgress(state);
        var bonus = 0;
        RunStore.Modify(state, data =>
        {
            bonus = squad.SaleBonusIngots(progress, map.PositionNodeId, count);
            data.Engine.Collectibles.PendingGold += bonus * BlackFlowSpirePartService.GoldPerOriginium;
        });
        if (bonus > 0) await BlackFlowSpireCollectibleService.SettleGold(state, map);
    }
}
