// 苍白花冠

using BlackFlowSpire.Abstract.Collectibles;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible071Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 71;

    public override decimal GetHealingBonus() => 0.3m;
}
