// 军团护心镜

using BlackFlowSpire.Abstract.Collectibles;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible048Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 48;

    public override decimal GetAllyDefenseBonus(BlackFlowSpireCollectible owned) => 0.25m;
}
