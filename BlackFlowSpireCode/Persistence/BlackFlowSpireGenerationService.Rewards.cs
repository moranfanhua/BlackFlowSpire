using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Integration;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Persistence;

public static partial class BlackFlowSpireGenerationService
{
    internal static void GrantCollectible(RunState state, BlackFlowSpireMap map, BlackFlowSpireCollectible item)
        => BlackFlowSpireRunStore.Modify(state, data => GrantCollectible(state, data, map, item));

    private static void GrantCollectible(RunState state, BlackFlowSpireRunData data, BlackFlowSpireMap map, BlackFlowSpireCollectible item)
    {
        var collectibles = data.Engine.Collectibles;
        if (collectibles.Has(item.Number)) return;
        var reward = BlackFlowSpireCollectibleRules.OnAcquired(item, data.Engine, map);
        var maxLife = checked(data.MaxTargetLife + reward.MaxLife);
        var shield = checked(data.TargetShield + reward.Shield);
        GrantTeamHope(state, data, reward.Hope);
        collectibles.OwnedIds.Add(item.Id);
        data.MaxTargetLife = maxLife;
        data.TargetLife = (int)Math.Min(maxLife, (long)data.TargetLife + reward.Life);
        data.TargetShield = shield;
        collectibles.PendingGold += reward.Originium * BlackFlowSpirePartService.GoldPerOriginium;
        BlackFlowSpireCollectibleRules.RevealMap(map, data.Engine);
    }

    internal static bool TryResolveSacrifice(RunState state, BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress,
        int argument, bool exchange)
    {
        var changed = false;
        BlackFlowSpireRunStore.Modify(state, data =>
        {
            changed = exchange
                ? BlackFlowSpireSacrificeRules.TryExchange(map, progress, data.Engine, argument)
                : BlackFlowSpireSacrificeRules.TryResolve(map, progress, data.Engine, (BlackFlowSpireSacrificeAction)argument, reward =>
                {
                    if (reward.CollectibleId is { } id && BlackFlowSpireCollectibleCatalog.Find(id) is { } collectible)
                        GrantCollectible(state, data, map, collectible);
                    else if (reward.Natural is { } natural) data.Engine.AddNatural(natural);
                    else if (reward.Processed is { } processed) data.Engine.Add(processed);
                    else if (reward.Concept is { } concept) data.Engine.AddConcept(concept);
                    else return false;
                    return true;
                });
            if (!changed) return;
            data.Maps[state.CurrentActIndex] = map;
            data.Progress[state.CurrentActIndex] = progress;
        });
        return changed;
    }

    internal static bool TryChooseRest(RunState state, BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress,
        BlackFlowSpireRestChoice choice)
    {
        if (!BlackFlowSpireRestRules.IsPending(map, progress) || progress.RestChoice.HasValue
            || !BlackFlowSpireRestRules.Options(map, map.PositionNodeId).Contains(choice)) return false;

        // Store the reward and its result scene in the same run-data update.
        BlackFlowSpireRunStore.Modify(state, data =>
        {
            switch (choice)
            {
                case BlackFlowSpireRestChoice.MaximumLife:
                    data.MaxTargetLife = checked(data.MaxTargetLife + 3);
                    break;
                case BlackFlowSpireRestChoice.HandSize:
                    data.RestHandSizeBonus = checked(data.RestHandSizeBonus + 1);
                    break;
                case BlackFlowSpireRestChoice.Hope:
                    GrantTeamHope(state, data, 3);
                    break;
                case BlackFlowSpireRestChoice.ActionPoints:
                    progress.ActionPointsRemaining = checked(progress.ActionPointsRemaining + 2);
                    break;
                case BlackFlowSpireRestChoice.PartsCapacity:
                    data.Engine.Capacity = checked(data.Engine.Capacity + 1);
                    break;
            }
            progress.RestChoice = choice;
        });
        return true;
    }

    internal static BlackFlowSpirePartMovementReward? TakeMovementReward(RunState state, BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress)
    {
        if (progress.PendingPartReward is not { } reward) return null;
        if (reward.ActIndex != map.ActIndex || reward.NodeId != map.PositionNodeId)
            throw new InvalidOperationException("The part reward does not match the movement destination.");
        BlackFlowSpireRunStore.Modify(state, data =>
        {
            GrantTeamHope(state, data, reward.Hope);
            progress.PendingPartReward = null;
        });
        return reward;
    }
}
