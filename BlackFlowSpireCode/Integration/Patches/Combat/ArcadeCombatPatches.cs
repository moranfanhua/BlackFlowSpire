using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Powers;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace BlackFlowSpire.Integration.Patches.Combat;

[HarmonyPatch(typeof(Creature), nameof(Creature.StunInternal))]
internal static class StressReliefStunPatch
{
    private static bool Prefix(Creature __instance) => __instance.Monster is not StressReliefHelper;
}

[HarmonyPatch(typeof(Player), nameof(Player.CanUseOrRemovePotions), MethodType.Getter)]
internal static class FrozenPotionAvailabilityPatch
{
    private static void Postfix(Player __instance, ref bool __result)
    {
        if (__result && __instance.Creature?.GetPower<SkipTurnPower>()?.Skipping == true) __result = false;
    }
}

[HarmonyPatch(typeof(PotionModel), nameof(PotionModel.EnqueueManualUse))]
internal static class FrozenManualPotionPatch
{
    private static bool Prefix(PotionModel __instance) =>
        __instance.Owner.Creature.GetPower<SkipTurnPower>()?.Skipping != true;
}
