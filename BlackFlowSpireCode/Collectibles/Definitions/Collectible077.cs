// 《大静谧》

using BlackFlowSpire.Abstract.Collectibles;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible077Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 77;

    public override decimal GetEnemyLifeReduction() => 0.3m;
}
