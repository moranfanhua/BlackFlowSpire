// 战术背心

using BlackFlowSpire.Abstract.Collectibles;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible121Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 121;

    public override decimal GetBlockedAllyAttackBonus() => 0.4m;
}
