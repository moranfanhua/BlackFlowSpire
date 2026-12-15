// 药枚

using BlackFlowSpire.Abstract.Collectibles;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible062Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 62;

    public override int GetDeploymentBuffer() => 2;
}
