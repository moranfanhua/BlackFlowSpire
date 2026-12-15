// 渴血钳兽

using BlackFlowSpire.Abstract.Collectibles;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible118Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 118;

    public override decimal GetKillHealingFraction() => 0.1m;
}
