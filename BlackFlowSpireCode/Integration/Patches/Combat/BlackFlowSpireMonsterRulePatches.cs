using BlackFlowSpire.Stages;
using BlackFlowSpire.Stages.Runtime;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Utils.HarmonyIl;

namespace BlackFlowSpire.Integration.Patches.Combat;

[HarmonyPatch(typeof(Creature), nameof(Creature.AfterAddedToRoom))]
internal static class BlackFlowSpireStageStartingPowersPatch
{
    private static void Postfix(Creature __instance, ref Task __result)
    {
        if (__instance.Side != CombatSide.Enemy || __instance.Monster is not { } monster
            || __instance.CombatState?.Encounter is not { } encounter
            || !EncounterFactory.TryGet(encounter, out var setup)) return;

        var rule = setup.Stage!.MonsterRules.FirstOrDefault(item => item.MonsterId == monster.Id.ToString()
            && (!item.InitialOnly || encounter.MonstersWithSlots.Any(slot => ReferenceEquals(slot.Item1, monster))));
        if (rule is { StartingPowers.Count: > 0 })
            __result = HarmonyAsyncTaskBridge.After(__result, () => ApplyStartingPowers(__instance, rule));
    }

    private static async Task ApplyStartingPowers(Creature creature, BlackFlowSpireMonsterRule rule)
    {
        foreach (var power in rule.StartingPowers)
            await PowerCmd.Apply(new ThrowingPlayerChoiceContext(),
                ModelDb.GetById<PowerModel>(ModelId.Deserialize(power.PowerId)).ToMutable(), creature, power.Amount, creature, null);
    }
}
