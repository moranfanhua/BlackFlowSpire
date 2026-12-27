using System.Runtime.CompilerServices;
using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Integration.Patches;
using BlackFlowSpire.Integration.Patches.Combat;
using BlackFlowSpire.Stages.Runtime;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Utils.HarmonyIl;

namespace BlackFlowSpire.Integration.Adapters;

[HarmonyPatch]
internal static class BattleGaugeRuntime
{
    private static readonly ConditionalWeakTable<ICombatState, List<BlackFlowSpireBattleGauge>> Battles = new();
    private static readonly Dictionary<string, Type> Types = typeof(BlackFlowSpireBattleGauge).Assembly.GetTypes()
        .Where(type => !type.IsAbstract && type.IsSubclassOf(typeof(BlackFlowSpireBattleGauge)))
        .ToDictionary(type => Create(type).Id, StringComparer.Ordinal);

    private static BlackFlowSpireBattleGauge Create(Type type) =>
        (BlackFlowSpireBattleGauge)Activator.CreateInstance(type)!;

    internal static Type Resolve(string id) => Types.TryGetValue(id, out var type) ? type
        : throw new InvalidDataException($"Unknown battle gauge: {id}");

    internal static T? Find<T>(ICombatState combat) where T : BlackFlowSpireBattleGauge =>
        Battles.TryGetValue(combat, out var gauges) ? gauges.OfType<T>().SingleOrDefault() : null;

    internal static BlackFlowSpireBattleGauge Enable(ICombatState combat, string id)
    {
        var gauges = Battles.GetOrCreateValue(combat);
        if (gauges.Find(g => g.Id == id) is { } existing) return existing;
        var gauge = Create(Resolve(id));
        gauges.Add(gauge);
        gauge.PhaseChanged += () =>
        {
            if (gauge.Active) BattleWaves.GaugeActivated(combat, id);
            foreach (var enemy in combat.Enemies)
            {
                if (!enemy.IsAlive || enemy.Monster is not BlackFlowSpireEnemyModel actor || actor.IsPerformingMove) continue;
                var model = actor is HollowPlant plant ? plant.ActiveDisguise : actor;
                if (model is not IBattleGaugeIntent listener || listener.GaugeId != id) continue;
                // Switch the actual move even on clients with no creature node.
                if (listener.ReplacementMove(actor.NextMove.Id, gauge.Active) is { } replacement &&
                    actor.MoveStateMachine?.States.GetValueOrDefault(replacement) is MoveState next)
                {
                    if (actor.NextMove is BlackFlowSpire.Combat.TargetedAttack attack && next is BlackFlowSpire.Combat.TargetedAttack replacementAttack
                        && ReferenceEquals(attack.Intents[0], replacementAttack.Intents[0]))
                        attack.PreserveLockOnExit = true;
                    actor.SetMoveImmediate(next, forceTransition: true);
                }
                else if (enemy.GetCreatureNode() is { } node)
                    TaskHelper.RunSafely(node.RefreshIntents());
            }
        };
        gauge.Attach(gauges.Count - 1);
        return gauge;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCombatStart))]
    private static void Start(ICombatState? combatState)
    {
        if (combatState == null || !EncounterFactory.TryGet(combatState.Encounter, out var setup)) return;
        foreach (var id in setup.Stage!.Gauges) Enable(combatState, id);
    }

    [HarmonyPrefix, HarmonyPatch(typeof(Hook), nameof(Hook.BeforeSideTurnStart))]
    private static void Begin(ICombatState combatState, CombatSide side)
    {
        if (side != CombatSide.Enemy || !Battles.TryGetValue(combatState, out var gauges)) return;
        foreach (var gauge in gauges) gauge.BeginEnemyTurn(combatState.RoundNumber);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Hook), nameof(Hook.AfterSideTurnEnd))]
    private static void End(ICombatState combatState, CombatSide side, ref Task __result)
    {
        if (side != CombatSide.Enemy || !Battles.TryGetValue(combatState, out var gauges)) return;
        __result = HarmonyAsyncTaskBridge.After(__result, () =>
        {
            foreach (var gauge in gauges) gauge.EndEnemyTurn(combatState.RoundNumber);
            return Task.CompletedTask;
        });
    }

    [HarmonyPrefix, HarmonyPatch(typeof(Hook), nameof(Hook.AfterCombatEnd))]
    private static void Stop(ICombatState? combatState)
    {
        if (combatState == null || !Battles.TryGetValue(combatState, out var gauges)) return;
        Battles.Remove(combatState);
        foreach (var gauge in gauges) gauge.Detach();
    }

    [HarmonyPrefix, HarmonyPatch(typeof(CombatManager), "ProcessPendingLoss")]
    private static void Defeat(CombatManager __instance, object __0)
    {
        if (__instance.IsAboutToLose) Stop(NativeTurnAccess.State(__0));
    }
}
