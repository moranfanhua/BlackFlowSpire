using System.Text.Json.Serialization;
using BlackFlowSpire.Abstract.Squads;
using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Parts;

namespace BlackFlowSpire.Squads;

public sealed record BattleTicketRoll(string Battle, BlackFlowSpireShopOfferKind Kind);

public sealed class BlackFlowSpireSquadState
{
    [JsonInclude] public int Id { get; private set; }
    [JsonInclude] public int LastEnteredActIndex { get; private set; } = -1;
    [JsonIgnore] public BlackFlowSpireSquadBehavior? Current => Id == 0 ? null : BlackFlowSpireSquadRegistry.Get(Id);

    public HashSet<ulong> UsedRecruitUpgrades { get; set; } = [];

    public Dictionary<ulong, BattleTicketRoll> LastBattleTickets { get; set; } = [];

    internal BlackFlowSpireShopOfferKind ResolveTicket(BlackFlowSpireMap map, string battle, ulong player,
        BlackFlowSpireShopOfferKind original, Func<bool> hasColorlessPool)
    {
        if (LastBattleTickets.TryGetValue(player, out var saved) && saved.Battle == battle) return saved.Kind;
        var kind = Current?.ConvertToColorless(map, battle, player) == true && hasColorlessPool()
            ? BlackFlowSpireShopOfferKind.ColorlessPack : original;
        LastBattleTickets[player] = new(battle, kind);
        return kind;
    }

    internal bool CanUpgradeRecruit(ulong player, BlackFlowSpireShopOfferKind pack, bool paidTier) =>
        paidTier && Current?.Specialty == pack && !UsedRecruitUpgrades.Contains(player);

    public bool IsPending(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress) =>
        Id == 0 && map.ActIndex == 0 && !map.IsPortal && progress.StepsTaken == 0 && progress.PendingNodeId == null;

    public bool TrySelect(int id, SquadContext context)
    {
        if (!IsPending(context.Map, context.Progress) || BlackFlowSpireSquadRegistry.Find(id) is not { } squad)
            return false;

        Id = id;
        squad.OnSelected(context);
        // The first map already exists by the time the squad is chosen.
        TryEnterFloor(context);
        return true;
    }

    public bool TryEnterFloor(SquadContext context)
    {
        var map = context.Map;
        if (map.IsPortal || map.ActIndex <= LastEnteredActIndex || Current is not { } squad) return false;
        LastEnteredActIndex = map.ActIndex;
        squad.OnFloorEntered(context);
        return true;
    }

    public IReadOnlyList<BlackFlowSpireCollectible> TakeIdealSourceRewards(SquadContext context)
    {
        if (!context.Progress.PendingIdealSourceReward) return [];
        context.Progress.PendingIdealSourceReward = false;
        return Current?.OnIdealSourceCleared(context) ?? [];
    }
}
