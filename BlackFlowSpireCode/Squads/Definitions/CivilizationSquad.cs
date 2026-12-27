using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Abstract.Squads;

namespace BlackFlowSpire.Squads.Definitions;

internal sealed class CivilizationSquad() : BlackFlowSpireSquadBehavior(15, 16)
{
    public override BlackFlowSpireCollectible? OnIdealSourceCleared(SquadContext context)
    {
        context.Progress.ActionPointsRemaining += 2;
        var excluded = new HashSet<string>(context.Engine.Collectibles.OwnedIds, StringComparer.Ordinal);
        foreach (var reward in context.Engine.PendingConceptRewards) excluded.UnionWith(reward.CollectibleIds);
        var random = new StableRandom(context.Map.Seed, context.Map.ActIndex,
            FormattableString.Invariant($"squad/civilization/v1/{context.Progress.StepsTaken}"));
        return BlackFlowSpireCollectibleRules.Draw(random, excluded, rare: false, battleReward: true);
    }
}
