using System.Runtime.CompilerServices;
using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Integration.Patches.Combat;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Persistence;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.BattleDevices.Definitions;

public sealed class GoldBarDevice : BlackFlowSpireBattleDevice
{
    internal const string Key = "GOLD_BAR";
    public override string Id => Key;
    public override string SourceDeviceId => "enemy_2142_shsggd";

    // The target provides native card targeting and tooltips. No round-end timer takes the bar.
    internal static Creature? Target(ICombatState combat) =>
        combat.Enemies.FirstOrDefault(c => c.IsAlive && c.Monster is GoldBarTarget);

    internal override async Task Deploy(ICombatState combat)
    {
        if (Target(combat) != null || Secured.TryGetValue(combat, out _)) return;
        await CreatureCmd.Add(ModelDb.Monster<GoldBarTarget>().ToMutable(), combat);
        BlackFlowSpireBattleWaveLayoutPatch.ArrangeAfterSummon(combat);
    }

    protected override Task Activate(ICombatState combat) => Task.CompletedTask;

    // Keep only the victory entitlement after the target and its powers leave combat.
    private static readonly ConditionalWeakTable<ICombatState, object> Secured = new();

    internal static async Task Secure(Creature target)
    {
        if (target.CombatState is not { } combat || !Secured.TryAdd(combat, new object())) return;
        await CreatureCmd.Escape(target);
        foreach (var boss in combat.Enemies.Where(c => c.IsAlive).Select(c => c.Monster).OfType<DeLeon>().ToArray())
            await boss.GoldRemoved();
    }

    internal static bool TakeReward(ICombatState combat) => Secured.Remove(combat);
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterCombatVictory))]
internal static class GoldBarVictoryPatch
{
    private static void Postfix(IRunState runState, ICombatState? combatState)
    {
        if (combatState != null && GoldBarDevice.TakeReward(combatState) && runState is RunState run &&
            BlackFlowSpireGenerationService.IsEnabled(run))
            BlackFlowSpireGenerationService.ModifyEngine(run, engine => engine.AddNatural(BlackFlowSpireNaturalPartKind.BrilliantTruffle));
    }
}
