// 猎印
using BlackFlowSpire.Abstract.Collectibles;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible209Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 209;
    public override bool FixedSourceOnly => true;
    public override bool IsSpecialSource => true;
    public override decimal GetHoundAttackMultiplier() => 0.5m;
}
