// 河谷祭祈

using BlackFlowSpire.Abstract.Collectibles;
using BlackFlowSpire.Abstract.Combat;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible134Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 134;

    public override int GetBurstDamage(InjuryKind kind) =>
        kind is InjuryKind.Burn or InjuryKind.Necrosis or InjuryKind.Nervous or InjuryKind.Erosion ? 4 : 0;
}
