using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Powers;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace BlackFlowSpire.Integration.Patches.Combat;

[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.Stun),
    [typeof(Creature), typeof(Func<IReadOnlyList<Creature>, Task>), typeof(string)])]
internal static class IcefieldStunPatch
{
    private static bool Prefix(Creature creature, Func<IReadOnlyList<Creature>, Task> stunMove, ref Task __result)
    {
        if (creature.GetPower<PolarResistancePower>() is { } resistance)
            __result = resistance.Consume();
        else if (creature.Monster is BlackhornLulu lulu && creature.HasPower<OffBalancePower>())
            __result = lulu.Interrupt(stunMove);
        else return true;
        return false;
    }
}

[HarmonyPatch(typeof(Creature), nameof(Creature.StunInternal))]
internal static class MonsterStunImmunityPatch
{
    private static bool Prefix(Creature __instance) =>
        __instance.Monster is not (StressReliefHelper or GoldBarTarget or Gopnik or Zaaro { Armored: true }) && !__instance.HasPower<PlunderPower>();
}

[HarmonyPatch(typeof(Player), nameof(Player.CanUseOrRemovePotions), MethodType.Getter)]
internal static class FrozenPotionAvailabilityPatch
{
    private static void Postfix(Player __instance, ref bool __result)
    {
        if (__result && SkipTurnPower.IsSkipping(__instance.Creature)) __result = false;
    }
}

[HarmonyPatch(typeof(PotionModel), nameof(PotionModel.EnqueueManualUse))]
internal static class FrozenManualPotionPatch
{
    private static bool Prefix(PotionModel __instance) =>
        !SkipTurnPower.IsSkipping(__instance.Owner?.Creature);
}
