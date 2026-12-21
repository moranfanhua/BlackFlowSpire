using System.Runtime.CompilerServices;
using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.BattleDevices;
using BlackFlowSpire.BattleDevices.Definitions;
using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Stages;
using BlackFlowSpire.Stages.Runtime;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using STS2RitsuLib.Utils.HarmonyIl;

namespace BlackFlowSpire.Integration.Patches.Combat;

[HarmonyPatch]
internal static class BlackFlowSpireBattleDevicePatches
{
    private static readonly ConditionalWeakTable<ICombatState, BlackFlowSpireBattleDevice[]> Active = new();

    [HarmonyPostfix, HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCombatStart))]
    private static void Start(ICombatState? combatState, ref Task __result)
    {
        if (combatState == null) return;
        var slots = EncounterFactory.TryGet(combatState.Encounter, out var setup)
            ? setup.Stage!.Devices.ToList() : new List<BlackFlowSpireBattleDeviceSlot>();
        if (combatState.Enemies.Any(c => c.Monster is DeLeon) && slots.All(s => s.Id != GoldBarDevice.Key))
            slots.Add(new BlackFlowSpireBattleDeviceSlot(GoldBarDevice.Key, 1, 1, 0));
        if (slots.Count == 0) return;
        __result = HarmonyAsyncTaskBridge.After(__result, async () =>
        {
            if (Active.TryGetValue(combatState, out _)) return;
            var devices = slots.Select(slot => BattleDeviceRegistry.Create(slot.Id)).ToArray();
            Active.Add(combatState, devices);
            for (var i = 0; i < devices.Length; i++)
            {
                devices[i].Start(slots[i], NCombatRoom.Instance?.SceneContainer, combatState.RoundNumber);
                await devices[i].Deploy(combatState);
            }
        });
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Hook), nameof(Hook.AfterSideTurnEnd))]
    private static void EndRound(ICombatState combatState, CombatSide side, ref Task __result)
    {
        if (side != CombatSide.Enemy || !Active.TryGetValue(combatState, out var devices)) return;
        __result = HarmonyAsyncTaskBridge.After(__result, async () =>
        {
            foreach (var device in devices)
            {
                if (!CombatManager.Instance.IsInProgress || CombatManager.Instance.IsOverOrEnding) break;
                await device.EndRound(combatState);
            }
        });
    }

    [HarmonyPrefix, HarmonyPatch(typeof(Hook), nameof(Hook.AfterCombatEnd))]
    private static void Stop(ICombatState? combatState)
    {
        if (combatState == null || !Active.TryGetValue(combatState, out var devices)) return;
        Active.Remove(combatState);
        foreach (var device in devices) device.Stop();
    }

    [HarmonyPrefix, HarmonyPatch(typeof(CombatManager), "ProcessPendingLoss")]
    private static void Defeat(CombatManager __instance, object __0)
    {
        if (__instance.IsAboutToLose) Stop(NativeTurnAccess.State(__0));
    }
}
