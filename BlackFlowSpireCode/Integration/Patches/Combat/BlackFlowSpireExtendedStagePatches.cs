using System.Reflection;
using BlackFlowSpire.Stages.Runtime;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;

namespace BlackFlowSpire.Integration.Patches.Combat;

internal static class BlackFlowSpireStageGenericLayoutPatch
{
    internal static void EnsurePatched(Type type)
    {
        Patch(AccessTools.PropertyGetter(type, nameof(EncounterModel.HasScene)), nameof(HasScene));
        Patch(AccessTools.PropertyGetter(type, nameof(EncounterModel.Slots)), nameof(Slots));
    }

    private static void Patch(MethodInfo getter, string postfix)
    {
        if (Harmony.GetPatchInfo(getter)?.Owners.Contains(Entry.ModId) == true) return;
        new Harmony(Entry.ModId).Patch(getter, postfix: new HarmonyMethod(
            AccessTools.Method(typeof(BlackFlowSpireStageGenericLayoutPatch), postfix)));
    }

    private static void HasScene(EncounterModel __instance, ref bool __result)
    {
        if (EncounterFactory.TryGet(__instance, out var setup) && setup.Stage!.UseGenericEnemyLayout)
            __result = false;
    }

    private static void Slots(EncounterModel __instance, ref IReadOnlyList<string> __result)
    {
        if (EncounterFactory.TryGet(__instance, out var setup) && setup.Stage!.UseGenericEnemyLayout)
            __result = Array.Empty<string>();
    }
}
