using BlackFlowSpire.Abstract.Combat;
using System.Reflection;
using System.Runtime.CompilerServices;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Squads.Runtime;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Utils.HarmonyIl;
using System.Reflection.Emit;
using BlackFlowSpire.Collectibles.Runtime;
using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Integration.Adapters;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Topia;
using BlackFlowSpire.Ui.Common;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace BlackFlowSpire.Integration.Patches.Combat;

[HarmonyPatch(typeof(Hook), "ModifyDamageInternal")]
internal static class BlackFlowSpireDamageMultiplierPatch
{
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> source, MethodBase original)
    {
        var instructions = source.ToList();
        if (!MatchesExpectedSignature(original))
        {
            BugPopup.Report("Hook.ModifyDamageInternal signature changed.");
            return instructions;
        }
        var hasFlag = AccessTools.Method(typeof(Enum), nameof(Enum.HasFlag));
        var capCheck = new CodeMatcher(instructions).MatchStartForward(
            new CodeMatch(instruction => instruction.IsLdarg(8)),
            new CodeMatch(OpCodes.Box, typeof(ModifyDamageHookType)),
            new CodeMatch(instruction => instruction.LoadsConstant((long)ModifyDamageHookType.Cap)),
            new CodeMatch(OpCodes.Box, typeof(ModifyDamageHookType)),
            new CodeMatch(instruction => instruction.Calls(hasFlag)));
        if (!capCheck.IsValid || instructions.Count < 2
            || !instructions[0].IsLdarg(4) || instructions[1].opcode != OpCodes.Stloc_0)
        {
            BugPopup.Report("Could not locate the damage multiplier phase in Hook.ModifyDamageInternal.");
            return instructions;
        }

        // Local 0 is the accumulated damage. Apply this multiplier after the native
        // modifiers, then let the native cap phase and block process that result.
        var loadRunState = new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(capCheck.Instruction);
        return capCheck.Insert(
            loadRunState,
            new CodeInstruction(OpCodes.Ldarg_1),
            new CodeInstruction(OpCodes.Ldarg_2),
            new CodeInstruction(OpCodes.Ldarg_3),
            new CodeInstruction(OpCodes.Ldloc_0),
            CodeInstruction.LoadArgument(5),
            CodeInstruction.LoadArgument(8),
            CodeInstruction.Call(typeof(BlackFlowSpireDamageMultiplierPatch), nameof(Apply)),
            new CodeInstruction(OpCodes.Stloc_0)).InstructionEnumeration();
    }

    private static bool MatchesExpectedSignature(MethodBase original)
    {
        if (!original.IsStatic) return false;
        var parameters = original.GetParameters();
        var locals = original.GetMethodBody()?.LocalVariables;
        return parameters.Length >= 9
            && parameters[0].ParameterType == typeof(IRunState)
            && parameters[1].ParameterType == typeof(ICombatState)
            && parameters[2].ParameterType == typeof(Creature)
            && parameters[2].Name == "target"
            && parameters[3].ParameterType == typeof(Creature)
            && parameters[3].Name == "dealer"
            && parameters[4].ParameterType == typeof(decimal)
            && parameters[5].ParameterType == typeof(ValueProp)
            && parameters[8].ParameterType == typeof(ModifyDamageHookType)
            && locals is { Count: > 0 }
            && locals[0].LocalType == typeof(decimal);
    }

    private static decimal Apply(IRunState runState, ICombatState? combatState, Creature? target, Creature? dealer,
        decimal damage, ValueProp props, ModifyDamageHookType phases)
    {
        if ((phases & ModifyDamageHookType.Multiplicative) == 0 || combatState == null
            || runState is not RunState run || !BlackFlowSpireGenerationService.IsEnabled(run)) return damage;
        var map = BlackFlowSpireGenerationService.GetActiveMap(run);
        var (practopia, level) = BlackFlowSpireTopiaRules.GetCurrentPractopia(map);
        if (target is { Side: CombatSide.Player } && practopia != null)
            damage *= practopia.GetAllyDamageTakenMultiplier(level);
        if (dealer == null) return damage;
        if (dealer.Side == CombatSide.Enemy && props.IsPoweredAttack())
            damage *= BattleEnvironmentRuntime.EnemyAttackMultiplier(combatState);
        var collectibles = BlackFlowSpireCollectibleService.GetInventory(run);
        if (dealer.Monster is BlackFlowSpire.Enemies.Definitions.HoundProto && props.IsPoweredAttack())
            damage *= BlackFlowSpireCollectibleRules.HoundAttackMultiplier(collectibles);
        var allyAttack = BlackFlowSpireCollectibleRules.AllyAttack(collectibles);
        var allyDefense = BlackFlowSpireCollectibleRules.AllyDefense(collectibles);
        if (dealer.IsPlayer)
            allyAttack *= CombatHealthRuntime.PlayerAttack(combatState)
                * CombatHealthRuntime.CanineAttack(combatState, dealer);
        var deploymentMultiplier = BlackFlowSpireCollectibleRules.EmployDeploymentMultiplier(collectibles);
        if (deploymentMultiplier != 1m)
        {
            if (EmployCombatRuntime.HasDeployment(combatState, dealer))
                allyAttack *= deploymentMultiplier;
            if (target != null && EmployCombatRuntime.HasDeployment(combatState, target))
                allyDefense *= deploymentMultiplier;
        }
        if (dealer.Side == CombatSide.Player)
        {
            if (practopia != null)
                allyAttack *= practopia.GetAllyAttackMultiplier(level) * TopiaCombat.SandstormAttackMultiplier(
                    combatState, dealer, practopia.GetSandstormAttackPenalty(level, run.Players.Count == 1));
            if (map is { Utopias.Count: > 0 } && target is { Side: CombatSide.Enemy })
            {
                var frontline = combatState.Enemies.FirstOrDefault(enemy => enemy.IsAlive);
                allyAttack *= BlackFlowSpireTopiaRules.GetAllyDamageMultiplier(map, ReferenceEquals(target, frontline));
            }
            var lowLifeBonus = BlackFlowSpireCollectibleRules.LowLifeAllyAttackBonusPerAlly(collectibles);
            if (lowLifeBonus != 0m && IsLowLife(dealer))
                allyAttack *= 1m + lowLifeBonus * combatState.Allies.Count(IsLowLife);
        }
        if (target is { Side: CombatSide.Player })
        {
            var highLifeBonus = BlackFlowSpireCollectibleRules.HighLifeAllyDefenseBonusPerAlly(collectibles);
            if (highLifeBonus != 0m && IsHighLife(target))
                allyDefense *= 1m + highLifeBonus * combatState.Allies.Count(IsHighLife);
        }
        if (dealer.Side == CombatSide.Player && dealer.Block > 0)
            allyAttack *= 1m + BlackFlowSpireCollectibleRules.BlockedAllyAttackBonus(collectibles);
        if (dealer.Side == CombatSide.Enemy)
        {
            if (practopia != null) damage *= practopia.GetEnemyAttackMultiplier(level);
            if (map is { Utopias.Count: > 0 }) damage *= TopiaCombat.EnemyStatMultiplier(run, map);
        }
        var squadMultiplier = SquadService.Current(run)?.AllyStatMultiplier ?? 1m;
        allyAttack *= squadMultiplier;
        allyDefense *= squadMultiplier;
        return BlackFlowSpireGenerationService.GetDamageMultipliers(run).Apply(dealer.Side, damage, allyDefense,
            BlackFlowSpireCollectibleRules.EnemyDefense(collectibles), allyAttack);
    }

    private static bool IsLowLife(Creature ally) => ally.IsAlive && ally.CurrentHp * 2L <= ally.MaxHp;
    private static bool IsHighLife(Creature ally) => ally.IsAlive && ally.CurrentHp * 2L > ally.MaxHp;
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterDamageGiven))]
internal static class SquadFirstAttackInjuryPatch
{
    private static readonly ConditionalWeakTable<ICombatState, FirstAttackInjuries> Battles = new();

    private static void Postfix(PlayerChoiceContext choiceContext, ICombatState combatState, Creature? dealer,
        DamageResult results, ValueProp props, CardModel? cardSource, ref Task __result)
    {
        if (combatState.CurrentSide != CombatSide.Player || dealer?.Player is not { } player
            || player.PlayerCombatState is not { } turn || cardSource?.Type != CardType.Attack
            || cardSource.Owner != player || !props.IsPoweredAttack() || results.UnblockedDamage <= 0
            || results.WasTargetKilled || results.Receiver.Side != CombatSide.Enemy
            || combatState.RunState is not RunState run || SquadService.Current(run) is not { FirstAttackInjury: > 0 } squad) return;

        __result = HarmonyAsyncTaskBridge.After(__result, () =>
        {
            var target = results.Receiver;
            if (!target.IsAlive || !target.CanReceivePowers || target.GetPower<BlackFlowSpireElementalBurstPower>() != null
                || BlackFlowSpireGenerationService.GetActiveMap(run) is not { } map) return Task.CompletedTask;

            var kind = Battles.GetOrCreateValue(combatState).TryRoll(map,
                BlackFlowSpireGenerationService.GetProgress(run).StepsTaken, player.NetId, turn.TurnNumber);
            return kind switch
            {
                InjuryKind.Burn => Apply<BurnInjuryPower>(),
                InjuryKind.Rampage => Apply<RampageInjuryPower>(),
                InjuryKind.Nervous => Apply<NervousInjuryPower>(),
                InjuryKind.Necrosis => Apply<NecrosisInjuryPower>(),
                InjuryKind.Erosion => Apply<ErosionInjuryPower>(),
                _ => Task.CompletedTask
            };

            Task Apply<T>() where T : BlackFlowSpireElementalInjuryPower =>
                BlackFlowSpireElementalInjuryPower.Inflict<T>(choiceContext, target, squad.FirstAttackInjury, dealer, cardSource);
        });
    }
}
