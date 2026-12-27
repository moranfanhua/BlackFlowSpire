// 探测先锋
using BlackFlowSpire.Abstract.Collectibles;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible142Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 142;
    public override bool IsSpecialSource => true;
    public override bool FixedSourceOnly => true;

    internal static bool CompleteHunt(BlackFlowSpireExplorationProgress progress, BlackFlowSpireCollectibleInventory inventory)
    {
        if (!BlackFlowSpireHuntRules.WinBattle(progress)) return false;
        inventory.OwnedIds.Add(BlackFlowSpireCollectibleCatalog.Find(142)!.Id);
        inventory.PioneerStacks++;
        return true;
    }

    internal static BlackFlowSpireGenerationOptions NextFloor(BlackFlowSpireGenerationOptions options,
        BlackFlowSpireHuntPhase? previous, int reentries) =>
        previous == BlackFlowSpireHuntPhase.Won && reentries == 0
            ? options with { InitialActionPoints = Math.Max(1, options.InitialActionPoints - 1) }
            : options;

    internal static decimal HoundMultiplier(BlackFlowSpireCollectibleInventory inventory) =>
        inventory.Has(142) ? 1m + 0.2m * inventory.PioneerStacks : 1m;
}
