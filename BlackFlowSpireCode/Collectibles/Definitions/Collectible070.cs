// 活玫瑰

using BlackFlowSpire.Abstract.Collectibles;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible070Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 70;

    public override decimal GetHealingBonus() => 0.2m;
}
