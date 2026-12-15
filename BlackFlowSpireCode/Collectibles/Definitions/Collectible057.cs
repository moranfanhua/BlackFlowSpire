// 微缩舞台模型

using BlackFlowSpire.Abstract.Collectibles;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible057Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 57;

    public override int GetFirstTurnEnergy() => 2;
}
