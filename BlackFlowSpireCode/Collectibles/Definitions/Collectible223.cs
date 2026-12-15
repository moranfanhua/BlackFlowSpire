// 犬植浆

using BlackFlowSpire.Abstract.Collectibles;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible223Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 223;

    public override (int Buffer, decimal AttackBonus) AllyTargetCardBonus => (1, 0.1m);
}
