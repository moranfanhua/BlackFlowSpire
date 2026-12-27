// “时光之末”
using BlackFlowSpire.Abstract.Collectibles;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible245Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 245;
    public override bool FixedSourceOnly => true;

    public override bool TryAvertDefeat(BlackFlowSpireCollectibleInventory inventory)
    {
        if (inventory.EndOfTimeUsed) return false;
        inventory.EndOfTimeUsed = true;
        return true;
    }
}
