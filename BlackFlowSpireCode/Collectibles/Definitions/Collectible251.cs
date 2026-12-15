// 一串钱伥

using BlackFlowSpire.Abstract.Collectibles;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible251Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 251;

    public override int GetMaxEnergyBonus() => 1;

    public override bool ShufflesCardCosts => true;
}
