// 黑流树海笔记
using BlackFlowSpire.Abstract.Collectibles;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible211Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 211;
    public override bool IsSpecialSource => true;

    public override void OnVisit(BlackFlowSpireCollectibleInventory inventory, BlackFlowSpireNodeContent content)
    {
        if (content != BlackFlowSpireNodeContent.Empty && inventory.SurveyedTypes.Count < 10)
            inventory.SurveyedTypes.Add(content);
    }

    public override int LootChanceBonus(BlackFlowSpireCollectibleInventory inventory) =>
        Math.Min(10, inventory.SurveyedTypes.Count) * 200;
}
