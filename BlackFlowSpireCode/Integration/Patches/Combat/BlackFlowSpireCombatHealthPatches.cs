using System.Reflection;
using System.Runtime.CompilerServices;
using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Parts.Runtime;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Runtime;
using BlackFlowSpire.Squads.Runtime;
using BlackFlowSpire.Stages.Runtime;
using BlackFlowSpire.Stages;
using BlackFlowSpire.Topia;
using HarmonyLib;
using MegaCrit.Sts2.Core.Audio.Debug;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Utils;
using STS2RitsuLib.Utils.HarmonyIl;

namespace BlackFlowSpire.Integration.Patches.Combat;

internal static class CombatHealthRuntime
{
    internal readonly record struct Settlement(int Damage, int Experience, int Hope, int ShieldUsed = 0, bool Rescued = false, int PerfectChain = 0);

    private sealed class Battle(decimal playerAttack, decimal allyLife, BlackFlowSpireCollectibleInventory collectibles)
    {
        public CombatHealth Health { get; } = new();
        public decimal PlayerAttack { get; } = playerAttack;
        public decimal AllyLife { get; } = allyLife;
        public HashSet<Creature> AdjustedCreatures { get; } = [];
        public Dictionary<Creature, long>? UnhurtTurns { get; } = BlackFlowSpireCollectibleRules.UnhurtTurnBlocks(collectibles).Any() ? [] : null;
        public HashSet<Creature>? PendingKnockdowns { get; } = BlackFlowSpireCollectibleRules.StunsOnKnockdown(collectibles) ? [] : null;
        public Dictionary<Player, int> CanineTriggerTurns { get; } = [];
        public Dictionary<Creature, decimal> CanineAttackBonuses { get; } = [];
        public bool LifeRestored { get; set; }
        public bool Settled { get; set; }
        public int Damage { get; set; }
        public int ShieldUsed { get; set; }
        public Settlement? Result { get; set; }
        public bool SpecialVictoryRecorded { get; set; }
        public bool BossEscaped { get; set; }
        public bool Rescued { get; set; }
        public bool TargetDefeat { get; set; }
    }

    private static readonly ConditionalWeakTable<CombatState, Battle> Battles = new();
    internal static void RecordAnnihilation(ICombatState combat, bool bossEscape)
    {
        if (combat is not CombatState state || !Battles.TryGetValue(state, out var battle) || battle.Settled) return;
        battle.BossEscaped |= bossEscape;
        for (int point = 0; point < 30; point++) battle.Health.RecordBreach();
    }

    internal static void RecordBreach(ICombatState combat)
    {
        if (combat is CombatState state && Battles.TryGetValue(state, out var battle) && !battle.Settled)
            battle.Health.RecordBreach();
    }

    internal static void RecordCivilianEscape(CombatState combat)
    {
        if (Battles.TryGetValue(combat, out var battle) && !battle.Settled) battle.Health.RecordCivilianEscape();
    }

    private static readonly AttachedState<CombatRoom, Settlement?> RestoredResults = new();
    private sealed record TrackedLife(CombatState Combat, PlayerCombatLife Life);
    private static readonly ConditionalWeakTable<Creature, TrackedLife> CreatureLives = new();

    public static void Begin(RunState run, CombatState combat)
    {
        var inventory = BlackFlowSpireGenerationService.GetEngine(run);
        var appraisal = BlackFlowSpirePartService.TotalAppraisal(inventory);
        var (playerLife, attackMultiplier) = BlackFlowSpireCollectibleRules.PlayerModifiers(
            inventory.Collectibles, inventory.TotalPartCount, appraisal);
        var allyLifeBonus = BlackFlowSpireCollectibleRules.AllyLifeBonus(inventory.Collectibles,
            BlackFlowSpireGenerationService.GetTargetLife(run).Shield > 0);
        var (practopia, level) = BlackFlowSpireTopiaRules.GetCurrentPractopia(BlackFlowSpireGenerationService.GetActiveMap(run));
        var topiaLife = practopia?.GetAllyLifeMultiplier(level) ?? 1m;
        var squadLife = SquadService.Current(run)?.AllyStatMultiplier ?? 1m;
        var lifeMultiplier = (playerLife + allyLifeBonus) * topiaLife * squadLife;
        RestoreCombatLife(combat);
        Battles.Remove(combat);
        var battle = new Battle(attackMultiplier, (1m + allyLifeBonus) * topiaLife * squadLife, inventory.Collectibles);
        Battles.Add(combat, battle);
        try
        {
            foreach (var player in run.Players)
            {
                var creature = player.Creature;
                RestoreCreatureLife(creature);
                var multiplier = BlackFlowSpireGenerationService.GetPlayerLifeMultiplier(run, player.NetId);
                if (multiplier != 1m || lifeMultiplier != 1m)
                {
                    var life = new PlayerCombatLife(creature.MaxHp, multiplier, lifeMultiplier);
                    creature.SetMaxHpInternal(life.CombatMaximum);
                    TrackLife(creature, combat, battle, life);
                }
                creature.HealInternal(creature.MaxHp - creature.CurrentHp);
            }
        }
        catch
        {
            RestoreCombatLife(combat);
            throw;
        }
    }

    internal static void ApplyEmployLife(CombatState combat, Player player, decimal multiplier)
    {
        if (!Battles.TryGetValue(combat, out var battle) || battle.LifeRestored || !player.Creature.IsAlive) return;
        var creature = player.Creature;
        var oldMaximum = creature.MaxHp;
        var life = CreatureLives.TryGetValue(creature, out var tracked)
            ? tracked.Life.Multiply(multiplier)
            : new PlayerCombatLife(oldMaximum, multiplier);
        CreatureLives.Remove(creature);
        creature.SetMaxHpInternal(life.CombatMaximum);
        TrackLife(creature, combat, battle, life);
        creature.HealInternal(creature.MaxHp - oldMaximum);
    }

    internal static bool TryGrantCanineAttack(CombatState combat, Player source, Creature target, decimal attackBonus)
    {
        if (!Battles.TryGetValue(combat, out var battle) || battle.LifeRestored
            || source.PlayerCombatState is not { } playerCombat
            || battle.CanineTriggerTurns.TryGetValue(source, out var turn) && turn == playerCombat.TurnNumber) return false;
        battle.CanineTriggerTurns[source] = playerCombat.TurnNumber;
        battle.CanineAttackBonuses[target] = battle.CanineAttackBonuses.GetValueOrDefault(target) + attackBonus;
        return true;
    }

    internal static decimal CanineAttack(ICombatState combat, Creature creature) =>
        combat is CombatState state && Battles.TryGetValue(state, out var battle) && !battle.LifeRestored
            ? 1m + battle.CanineAttackBonuses.GetValueOrDefault(creature) : 1m;

    internal static void ApplySummonLife(Creature creature, CombatState combat)
    {
        if (!Battles.TryGetValue(combat, out var battle) || battle.LifeRestored || battle.AllyLife == 1m
            || CreatureLives.TryGetValue(creature, out _)) return;

        var life = new PlayerCombatLife(creature.MaxHp, battle.AllyLife);
        var wasAlive = creature.IsAlive;
        creature.SetMaxHpInternal(life.CombatMaximum);
        TrackLife(creature, combat, battle, life);
        if (wasAlive) creature.HealInternal(creature.MaxHp - life.BaseMaximum);
    }

    internal static async Task<decimal> SetOstySummonMaximum(Creature osty, decimal amount)
    {
        if (osty.CombatState is not CombatState combat || !Battles.TryGetValue(combat, out var battle)
            || battle.LifeRestored || battle.AllyLife == 1m) return await CreatureCmd.SetMaxHp(osty, amount);

        var life = new PlayerCombatLife((int)Math.Clamp(amount, 0m, PlayerCombatLife.MaxSupportedLife), battle.AllyLife);
        CreatureLives.Remove(osty);
        var change = await CreatureCmd.SetMaxHp(osty, life.CombatMaximum);
        if (!battle.LifeRestored) TrackLife(osty, combat, battle, life);
        return change;
    }

    internal static Task HealOstyOnSummon(Creature osty, decimal amount, bool playAnim) =>
        CreatureCmd.Heal(osty, CreatureLives.TryGetValue(osty, out _) ? osty.MaxHp : amount, playAnim);

    private static void TrackLife(Creature creature, CombatState combat, Battle battle, PlayerCombatLife life)
    {
        CreatureLives.Add(creature, new(combat, life));
        battle.AdjustedCreatures.Add(creature);
    }

    internal static decimal PlayerAttack(ICombatState combat) =>
        combat is CombatState state && Battles.TryGetValue(state, out var battle) ? battle.PlayerAttack : 1m;

    internal static int? GetBaseMaximum(Creature creature) =>
        CreatureLives.TryGetValue(creature, out var entry) ? entry.Life.BaseMaximum : null;

    internal static void AdjustMaximum(Creature creature, ref decimal amount)
    {
        if (amount >= 0m && CreatureLives.TryGetValue(creature, out var entry))
            amount = entry.Life.AdjustBaseMaximum(creature.MaxHp, amount);
    }

    internal static void RestoreCombatLife(CombatState combat)
    {
        if (!Battles.TryGetValue(combat, out var battle)) return;
        battle.LifeRestored = true;
        foreach (var creature in battle.AdjustedCreatures)
            if (CreatureLives.TryGetValue(creature, out var entry) && ReferenceEquals(entry.Combat, combat))
                RestoreCreatureLife(creature);
        battle.AdjustedCreatures.Clear();
    }

    private static void RestoreCreatureLife(Creature creature)
    {
        if (!CreatureLives.TryGetValue(creature, out var entry)) return;
        CreatureLives.Remove(creature);
        creature.SetMaxHpInternal(entry.Life.BaseMaximum);
    }

    public static void RecordHpChange(Creature creature, int previousHp)
    {
        var hpLost = previousHp - creature.CurrentHp;
        if (creature.Side != CombatSide.Player || creature.CombatState is not CombatState combat
            || !Battles.TryGetValue(combat, out var battle) || battle.Settled) return;
        if (hpLost <= 0)
        {
            if (previousHp == 0 && creature.IsAlive) battle.PendingKnockdowns?.Remove(creature);
            return;
        }
        var manager = CombatManager.Instance;
        if (manager.IsInProgress && ReferenceEquals(manager.DebugOnlyGetState(), combat))
        {
            battle.UnhurtTurns?.Remove(creature);
            battle.Health.RecordLoss(hpLost, creature.IsPlayer);
            if (creature.IsPlayer && creature.IsDead) battle.PendingKnockdowns?.Add(creature);
        }
    }

    internal static bool TakeKnockdown(CombatState combat, Creature creature) =>
        Battles.TryGetValue(combat, out var battle) && !battle.Settled && battle.PendingKnockdowns?.Remove(creature) == true;

    internal static async Task GrantUnhurtBlock(CombatState combat, (int Turns, decimal LifeFraction)[] effects)
    {
        if (!Battles.TryGetValue(combat, out var battle) || battle.Settled || battle.LifeRestored
            || battle.UnhurtTurns is not { } turns) return;

        var recipients = new List<(Creature Ally, decimal LifeFraction)>();
        foreach (var ally in combat.Allies)
        {
            if (ally.IsDead)
            {
                turns.Remove(ally);
                continue;
            }

            // A missing entry starts a new streak at this turn boundary.
            // A recorded entry completes one interval since the previous allied turn start.
            var completed = turns.TryGetValue(ally, out var previous) ? previous + 1 : 0;
            turns[ally] = completed;
            if (completed == 0) continue;
            foreach (var (requiredTurns, lifeFraction) in effects)
                if (completed % requiredTurns == 0) recipients.Add((ally, lifeFraction));
        }

        foreach (var (ally, lifeFraction) in recipients)
            await CreatureCmd.GainBlock(ally, ally.MaxHp * lifeFraction, ValueProp.Unpowered, null);
    }

    internal static bool Rescued(CombatState combat) =>
        Battles.TryGetValue(combat, out var battle) && battle.Rescued;

    private static bool TryRescue(RunState run, Battle battle)
    {
        if (run.CurrentRoom is not CombatRoom room || BlackFlowSpireGenerationService.GetActiveMap(run) is not { } map)
            return false;
        var node = map.GetNode(map.PositionNodeId);
        var final = room.RoomType == RoomType.Boss || EncounterFactory.SpecialKind(room.Encounter) == BlackFlowSpireSpecialEncounter.Hunt
            || node.Kind is BlackFlowSpireNodeKind.Exit or BlackFlowSpireNodeKind.Boss
            || node.Content is BlackFlowSpireNodeContent.Final or BlackFlowSpireNodeContent.Boss;
        battle.Rescued = BlackFlowSpireCollectibleRules.TryAvertDefeat(
            BlackFlowSpireGenerationService.GetEngine(run).Collectibles, final);
        return battle.Rescued;
    }

    internal static async Task CheckPartyWipe(Task death, Creature player, CombatState combat)
    {
        await death;
        if (combat.RunState is not RunState run || !CombatManager.Instance.IsInProgress
            || !Battles.TryGetValue(combat, out var battle) || battle.Settled || battle.Rescued
            || combat.Players.Any(p => p.Creature.IsAlive) || !TryRescue(run, battle)) return;
        // CreatureCmd.Kill checks for a wipe immediately after the individual deaths.
        BattleWaves.CancelPending(combat);
        await player.Player!.ReviveBeforeCombatEnd();
    }

    public static bool Settle(CombatState? combat, bool won)
    {
        if (combat?.RunState is not RunState run || !Battles.TryGetValue(combat, out var battle)) return false;
        if (battle.Settled) return battle.TargetDefeat;

        var maxHp = combat.Players.Sum(player => (long)player.Creature.MaxHp);
        var (life, _, shield) = BlackFlowSpireGenerationService.GetTargetLife(run);
        var lifeRemaining = BlackFlowSpireGenerationService.SettleCombatHealth(run, battle.Health, maxHp);
        var shieldUsed = shield - BlackFlowSpireGenerationService.GetTargetLife(run).Shield;
        battle.Damage = life - lifeRemaining + shieldUsed;
        battle.ShieldUsed = shieldUsed;
        battle.Settled = true;
        battle.TargetDefeat = won && (lifeRemaining == 0 || battle.BossEscaped);
        if (battle.Rescued || battle.TargetDefeat && TryRescue(run, battle))
        {
            battle.TargetDefeat = false;
            battle.Result = new(battle.Damage, 0, 0, battle.ShieldUsed, Rescued: true);
            RunStore.Modify(run, data => data.TargetLife = Math.Min(data.MaxTargetLife, lifeRemaining + 1));
        }
        else if (won && !battle.TargetDefeat && SquadService.Current(run) is { } squad)
        {
            var (_, maximum, remainingShield) = BlackFlowSpireGenerationService.GetTargetLife(run);
            var restored = squad.LifeAfterVictory(lifeRemaining, maximum);
            var newShield = squad.ShieldAfterVictory(remainingShield);
            if (restored != lifeRemaining || newShield != remainingShield)
                RunStore.Modify(run, data => (data.TargetLife, data.TargetShield) = (restored, newShield));
        }
        RunStore.Modify(run, data => data.PerfectChain = CombatHealth.NextPerfectChain(
            data.PerfectChain, won && !battle.TargetDefeat, battle.Rescued, battle.Damage));
        return battle.TargetDefeat;
    }

    public static bool IsTargetDefeat(CombatState combat) =>
        Battles.TryGetValue(combat, out var battle) && battle.TargetDefeat;

    internal static void RecordCommandExperience(RunState run, CombatRoom room)
    {
        if (!Battles.TryGetValue(room.CombatState, out var battle) || battle.Result.HasValue || battle.TargetDefeat)
            return;
        var experience = EncounterFactory.TryGetFixedSetup(room.Encounter, out var setup)
            ? BattleLoot.For(BlackFlowSpireGenerationService.GetOrGenerate(run), setup,
                run.CurrentActIndex == run.Acts.Count - 1).Experience
            : BattleLoot.BattleExperience(run.CurrentActIndex, room.RoomType switch
            {
                RoomType.Boss => BlackFlowSpireBattleVariant.Boss,
                RoomType.Elite => BlackFlowSpireBattleVariant.Emergency,
                _ => BlackFlowSpireBattleVariant.Normal
            });
        var reward = BlackFlowSpireGenerationService.GrantCommandExperience(run, experience);
        battle.Result = new(battle.Damage, reward.Experience, reward.Hope, battle.ShieldUsed,
            PerfectChain: RunStore.Get(run).PerfectChain);
    }

    internal static Settlement? GetSettlement(CombatRoom room) => Battles.TryGetValue(room.CombatState, out var battle)
        ? battle.Result : RestoredResults.GetValueOrDefault(room);

    internal static bool IsRestoredSettlement(CombatRoom room) =>
        !Battles.TryGetValue(room.CombatState, out _) && RestoredResults.GetValueOrDefault(room).HasValue;

    internal static void RestoreSettlement(CombatRoom room, Settlement value) => RestoredResults.Add(room, value);

    internal static void RecordSpecialVictory(RunState run, CombatRoom room)
    {
        var kind = EncounterFactory.SpecialKind(room.Encounter);
        if (kind == BlackFlowSpireSpecialEncounter.None || !Battles.TryGetValue(room.CombatState, out var battle)
            || battle.SpecialVictoryRecorded || battle.TargetDefeat) return;

        BlackFlowSpireGenerationService.RecordSpecialVictory(run, kind);
        battle.SpecialVictoryRecorded = true;
    }
}

[HarmonyPatch(typeof(Creature), nameof(Creature.SetMaxHpInternal))]
internal static class BlackFlowSpireCombatMaximumPatch
{
    private static void Prefix(Creature __instance, ref decimal amount) =>
        CombatHealthRuntime.AdjustMaximum(__instance, ref amount);
}

[HarmonyPatch(typeof(CombatManager), "AfterCreatureAdded", new[] { typeof(Creature), typeof(CombatState) })]
internal static class BlackFlowSpireSummonLifePatch
{
    private static void Postfix(Creature creature, CombatState state, ref Task __result)
    {
        if (creature.Side == CombatSide.Player && !creature.IsPlayer && creature.Monster is not Osty)
            __result = HarmonyAsyncTaskBridge.After(__result, () => CombatHealthRuntime.ApplySummonLife(creature, state));
    }
}

[HarmonyPatch(typeof(OstyCmd), nameof(OstyCmd.Summon), MethodType.Async)]
internal static class BlackFlowSpireOstySummonLifePatch
{
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> source)
    {
        var rewriter = HarmonyIlRewriter.From(source);
        var setMaximum = AccessTools.Method(typeof(CreatureCmd), nameof(CreatureCmd.SetMaxHp));
        var heal = AccessTools.Method(typeof(CreatureCmd), nameof(CreatureCmd.Heal));
        if (rewriter.FindAll(HarmonyIl.IsCall(setMaximum)).Count != 1 || rewriter.FindAll(HarmonyIl.IsCall(heal)).Count != 1)
        {
            Entry.Logger.Warn("[BlackFlowSpire] Could not locate Osty's initial summon and revival health setup.");
            return rewriter.Instructions();
        }

        // Initial summon and revival set an absolute base. Growth while alive
        // uses native GainMaxHp and goes through the ordinary maximum HP patch.
        var maximumRewrite = rewriter.ReplaceCall("Osty summon maximum", setMaximum,
            AccessTools.Method(typeof(CombatHealthRuntime), nameof(CombatHealthRuntime.SetOstySummonMaximum)));
        var healRewrite = rewriter.ReplaceCall("Osty summon healing", heal,
            AccessTools.Method(typeof(CombatHealthRuntime), nameof(CombatHealthRuntime.HealOstyOnSummon)));
        return rewriter.InstructionsChecked([maximumRewrite, healRewrite]);
    }
}

[HarmonyPatch(typeof(Player), nameof(Player.ToSerializable))]
internal static class BlackFlowSpirePlayerCombatLifeSavePatch
{
    private static void Postfix(Player __instance, SerializablePlayer __result)
    {
        if (CombatHealthRuntime.GetBaseMaximum(__instance.Creature) is not { } maximum) return;
        __result.MaxHp = maximum;
        __result.CurrentHp = Math.Min(__result.CurrentHp, maximum);
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterCombatEnd))]
internal static class BlackFlowSpirePlayerCombatLifeRestorePatch
{
    private static void Postfix(IRunState runState, ICombatState? combatState, ref Task __result)
    {
        if (runState is RunState run && BlackFlowSpireGenerationService.IsEnabled(run) && combatState is CombatState combat)
            __result = RestoreAfterCombat(__result, combat);
    }

    private static async Task RestoreAfterCombat(Task original, CombatState combat)
    {
        try { await original; }
        finally { CombatHealthRuntime.RestoreCombatLife(combat); }
    }
}

[HarmonyPatch(typeof(CombatManager), nameof(CombatManager.Reset))]
internal static class BlackFlowSpirePlayerCombatLifeResetPatch
{
    private static void Prefix(CombatManager __instance)
    {
        if (__instance.DebugOnlyGetState() is { } combat)
            CombatHealthRuntime.RestoreCombatLife(combat);
    }
}

[HarmonyPatch(typeof(CombatRoom), nameof(CombatRoom.EnterInternal))]
internal static class BlackFlowSpireCombatHealthEntryPatch
{
    private static void Prefix(CombatRoom __instance, IRunState? runState, bool isRestoringRoomStackBase, out bool __state)
    {
        __state = false;
        if (!isRestoringRoomStackBase && !__instance.IsPreFinished
            && runState is RunState run && BlackFlowSpireGenerationService.IsEnabled(run))
        {
            CombatHealthRuntime.Begin(run, __instance.CombatState);
            __state = true;
        }
    }

    private static void Postfix(CombatRoom __instance, bool __state, ref Task __result)
    {
        if (__state) __result = RestoreIfEntryFails(__result, __instance.CombatState);
    }

    private static async Task RestoreIfEntryFails(Task original, CombatState combat)
    {
        try { await original; }
        catch
        {
            CombatHealthRuntime.RestoreCombatLife(combat);
            throw;
        }
    }
}

[HarmonyPatch(typeof(Creature), nameof(Creature.CurrentHp), MethodType.Setter)]
internal static class BlackFlowSpireCombatHpChangePatch
{
    private static void Prefix(Creature __instance, out int __state) => __state = __instance.CurrentHp;

    private static void Postfix(Creature __instance, int __state)
    {
        CombatHealthRuntime.RecordHpChange(__instance, __state);
        if (__state <= 0 && __instance.IsAlive && __instance.Side == CombatSide.Player
            && __instance.CombatState is CombatState combat)
            BlackFlowSpireSpeedRuntime.RefreshTopiaSpeed(combat);
    }
}

[HarmonyPatch]
internal static class BlackFlowSpireCombatHealthVictorySettlementPatch
{
    private static MethodBase TargetMethod() => AccessTools.GetDeclaredMethods(typeof(CombatManager))
        .Single(method => method.Name == "EndCombatInternal" && method.GetParameters().Length == 1);

    private static bool Prefix(CombatManager __instance, object __0, ref Task __result)
    {
        var combat = NativeTurnAccess.State(__0);
        if (!CombatHealthRuntime.Settle(combat, won: true))
        {
            // Settle on each peer before the game clears IsInProgress and allows host snapshots to apply.
            if (combat?.RunState is RunState run && run.CurrentRoom is CombatRoom room)
                CombatHealthRuntime.RecordCommandExperience(run, room);
            return true;
        }

        // The game has determined the fight was won. Apply the run-wide result before rewards and saving.
        __result = Task.CompletedTask;
        if (__instance.IsInProgress && ReferenceEquals(__instance.DebugOnlyGetState(), combat))
        {
            __instance.LoseCombat();
            __result = __instance.CheckWinCondition();
        }
        return false;
    }
}

[HarmonyPatch(typeof(CreatureCmd), "KillWithoutCheckingWinCondition")]
internal static class BlackFlowSpirePartyWipePatch
{
    private static void Postfix(Creature creature, int recursion, ref Task __result)
    {
        if (recursion == 0 && creature.IsPlayer && creature.CombatState is CombatState combat && BlackFlowSpireRuntime.IsActive)
            __result = CombatHealthRuntime.CheckPartyWipe(__result, creature, combat);
    }
}

[HarmonyPatch(typeof(CombatManager), "IsCombatEnding")]
internal static class BlackFlowSpireRescueEndPatch
{
    private static void Postfix(object __0, ref bool __result)
    {
        if (!__result && CombatManager.Instance.IsInProgress && BlackFlowSpireRuntime.IsActive)
            __result = CombatHealthRuntime.Rescued(NativeTurnAccess.State(__0));
    }
}

[HarmonyPatch(typeof(CombatManager), nameof(CombatManager.LoseCombat))]
internal static class BlackFlowSpireCombatHealthLossSettlementPatch
{
    private static void Postfix(CombatManager __instance)
    {
        if (__instance.IsInProgress)
            CombatHealthRuntime.Settle(__instance.DebugOnlyGetState(), won: false);
    }
}

[HarmonyPatch(typeof(CombatManager), "ProcessPendingLoss")]
internal static class BlackFlowSpireCombatHealthDefeatPatch
{
    private static void Prefix(object __0, out bool __state)
    {
        __state = false;
        if (!CombatManager.Instance.IsAboutToLose) return;
        var combat = NativeTurnAccess.State(__0);
        __state = CombatHealthRuntime.IsTargetDefeat(combat);
        CombatHealthRuntime.RestoreCombatLife(combat);
    }

    private static void Postfix(bool __state)
    {
        if (!__state || TestMode.IsOn || NRun.Instance is not { } run) return;
        run.RunMusicController.StopMusic();
        NDebugAudioManager.Instance?.StopAll();
        NAudioManager.Instance?.PlayMusic("event:/temp/sfx/game_over");
        run.ShowGameOverScreen(RunManager.Instance.OnEnded(isVictory: false));
    }
}

[HarmonyPatch(typeof(RunState), nameof(RunState.IsGameOver), MethodType.Getter)]
internal static class BlackFlowSpireTargetLifeGameOverPatch
{
    private static void Postfix(RunState __instance, ref bool __result)
    {
        if (!__result && BlackFlowSpireGenerationService.IsEnabled(__instance))
            __result = BlackFlowSpireGenerationService.GetTargetLife(__instance).Current <= 0;
    }
}
