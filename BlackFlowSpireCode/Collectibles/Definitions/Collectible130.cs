// 翱翼

using BlackFlowSpire.Abstract.Collectibles;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible130Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 130;

    public override decimal GetLowLifeAllyAttackBonusPerAlly() => 0.25m;
}
