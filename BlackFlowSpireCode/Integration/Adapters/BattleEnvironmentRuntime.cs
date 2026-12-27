using System.Runtime.CompilerServices;
using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Integration.Patches;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Utils.HarmonyIl;

namespace BlackFlowSpire.Integration.Adapters;

[HarmonyPatch]
internal static class BattleEnvironmentRuntime
{
    private static readonly ConditionalWeakTable<ICombatState, Dictionary<Type, BlackFlowSpireBattleEnvironment>> Battles = new();

    internal static T? Find<T>(ICombatState combat) where T : BlackFlowSpireBattleEnvironment =>
        Battles.TryGetValue(combat, out var effects) ? effects.GetValueOrDefault(typeof(T)) as T : null;

    internal static void Apply<T>(ICombatState combat) where T : BlackFlowSpireBattleEnvironment, new()
    {
        var effects = Battles.GetOrCreateValue(combat);
        bool added = !effects.TryGetValue(typeof(T), out var effect);
        if (added) effects.Add(typeof(T), effect = new T());
        effect!.Refresh(combat.RoundNumber, combat.CurrentSide == CombatSide.Enemy);
        if (added) RefreshIntents(combat);
    }

    internal static void Remove<T>(ICombatState combat) where T : BlackFlowSpireBattleEnvironment
    {
        if (!Battles.TryGetValue(combat, out var effects) || !effects.Remove(typeof(T), out var effect)) return;
        effect.Hide();
        RefreshIntents(combat);
    }

    internal static decimal EnemyAttackMultiplier(ICombatState combat)
    {
        decimal multiplier = 1m;
        if (Battles.TryGetValue(combat, out var effects))
            foreach (var effect in effects.Values) multiplier *= effect.EnemyAttackMultiplier;
        return multiplier;
    }

    private static void RefreshIntents(ICombatState combat)
    {
        foreach (var enemy in combat.Enemies)
        {
            if (!enemy.IsAlive) continue;
            if (enemy.Monster is Enemies.Definitions.GoodFriend friend) friend.RefreshSteam();
            else if (enemy.GetCreatureNode() is { } node) TaskHelper.RunSafely(node.RefreshIntents());
        }
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Hook), nameof(Hook.AfterSideTurnEnd))]
    private static void End(ICombatState combatState, CombatSide side, ref Task __result)
    {
        if (side != CombatSide.Enemy || !Battles.TryGetValue(combatState, out var effects)) return;
        __result = HarmonyAsyncTaskBridge.After(__result, () =>
        {
            bool changed = false;
            foreach (var (type, effect) in effects.ToArray())
            {
                effect.EndRound(combatState.RoundNumber);
                if (effect.Remaining == 0) changed |= effects.Remove(type);
            }
            if (changed) RefreshIntents(combatState);
            return Task.CompletedTask;
        });
    }

    [HarmonyPrefix, HarmonyPatch(typeof(Hook), nameof(Hook.AfterCombatEnd))]
    private static void Stop(ICombatState? combatState)
    {
        if (combatState == null || !Battles.TryGetValue(combatState, out var effects)) return;
        Battles.Remove(combatState);
        foreach (var effect in effects.Values) effect.Hide();
        effects.Clear();
    }

    [HarmonyPrefix, HarmonyPatch(typeof(CombatManager), "ProcessPendingLoss")]
    private static void Defeat(CombatManager __instance, object __0)
    {
        if (__instance.IsAboutToLose) Stop(NativeTurnAccess.State(__0));
    }
}
