// 至宝指环

using BlackFlowSpire.Abstract.Collectibles;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible025Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 25;

    public override decimal ModifyBattleGold(decimal amount) => amount * 1.5m;
}
