using System.Reflection;
using System.Runtime.CompilerServices;
using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Enemies;
using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Stages.Definitions;
using BlackFlowSpire.Stages.Runtime;
using BlackFlowSpire.Stages;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using STS2RitsuLib.Utils.HarmonyIl;

namespace BlackFlowSpire.Integration.Patches.Combat;

internal static class BattleWaves
{
    private sealed class Progress(IReadOnlyList<BlackFlowSpireBattleWave> waves)
    {
        public List<BlackFlowSpireBattleWave> Waves { get; } = waves.Where(w => w.RepeatOnGauge == null).ToList();
        public ILookup<string, BlackFlowSpireEnemySlot> Reinforcements { get; } = waves
            .Where(w => w.RepeatOnGauge != null).SelectMany(w => w.Enemies.Select(slot => (Key: w.RepeatOnGauge!, slot)))
            .ToLookup(pair => pair.Key, pair => pair.slot);
        public HashSet<string> Signals { get; } = new(StringComparer.Ordinal);
        public Queue<(BlackFlowSpireEnemySlot Enemy, BlackFlowSpireBattleWave? Wave)> Spawns { get; } = new();
        public int? FirstDeathRound { get; set; }
        public int NextWave { get; set; }
        public bool IsSpawning { get; set; }
        public bool NativeBlocksClear { get; set; }
        public int HoundsRemaining { get; set; }
        public bool InFinale { get; set; }
        public bool HasGreatCloak { get; set; }
        public int CurrentWave => 1 + NextWave + (InFinale ? 1 : 0);
        public int TotalWaves => 1 + Waves.Count + (HoundsRemaining > 0 || InFinale ? 1 : 0);
        public int AnnouncedWave { get; set; }
        public NActBanner? Banner { get; set; }
        public bool HasStageEnemies => NextWave < Waves.Count || !InFinale && Spawns.Count > 0;
        public bool HasPending => HoundsRemaining > 0 || NextWave < Waves.Count || Spawns.Count > 0 || IsSpawning;
    }

    private static readonly ConditionalWeakTable<ICombatState, Progress> Battles = new();

    // CombatBegan runs after BeforeCombatStart has scheduled any weather finale.
    internal static void Register() => CombatManager.Instance.CombatBegan += combat =>
    {
        if (For(combat) is { } progress) ShowWave(combat, progress);
    };

    private static void ShowWave(CombatState combat, Progress progress)
    {
        if (progress.TotalWaves <= 1 || progress.AnnouncedWave == progress.CurrentWave
            || NCombatUi.IsDebugHideTextVfx || NCombatRoom.Instance is not { } room) return;
        var banner = NActBanner.Create(combat.RunState.Act, combat.RunState.CurrentActIndex);
        if (banner == null) return;
        progress.AnnouncedWave = progress.CurrentWave;
        if (GodotObject.IsInstanceValid(progress.Banner)) progress.Banner.Hide();
        progress.Banner = banner;

        // Keep NActBanner's 1080-unit tween coordinates, centering ActNumber (440 + 54/2)
        // above the native combat and turn banners. _Ready binds the act text on insertion.
        banner.AnchorTop = banner.AnchorBottom = 0.25f;
        banner.OffsetTop = -467;
        banner.OffsetBottom = 1080 - 467;
        banner.GetNode<MegaLabel>("ActName").Hide();
        var strip = banner.GetNode<ColorRect>("%Banner");
        strip.AnchorTop = strip.AnchorBottom = 0;
        strip.OffsetTop = 427;
        strip.OffsetBottom = 507;
        room.AddChild(banner);
        banner.GetNode<MegaLabel>("ActNumber").SetTextAutoSize($"Wave {progress.CurrentWave}/{progress.TotalWaves}");
    }

    private static Progress? For(ICombatState combat)
    {
        if (Battles.TryGetValue(combat, out var progress)) return progress;
        return EncounterFactory.TryGet(combat.Encounter, out var setup) && setup.Stage!.Waves.Count > 0
            ? Battles.GetValue(combat, _ => new Progress(setup.Stage.Waves)) : null;
    }

    internal static void TrackGreatCloak(ICombatState combat)
    {
        var progress = For(combat) ?? Battles.GetValue(combat, _ => new Progress([]));
        progress.HasGreatCloak = true;
    }

    internal static bool CanReplaceGreatCloak(ICombatState combat) =>
        Battles.TryGetValue(combat, out var progress) && progress.HasGreatCloak && !progress.InFinale;

    internal static void ScheduleHoundFinale(ICombatState combat, int count)
    {
        // Keep the weather event local to this battle, including encounters without scripted waves.
        var progress = For(combat) ?? Battles.GetValue(combat, _ => new Progress([]));
        if (!progress.InFinale) progress.HoundsRemaining = count;
    }

    private static readonly ConditionalWeakTable<ICombatState, StrongBox<int>> Deaths = new();

    internal static int PriorDeaths(ICombatState combat) =>
        Deaths.TryGetValue(combat, out var deaths) ? deaths.Value : 0;

    internal static void RecordEnemyDeath(ICombatState combat)
    {
        if (EncounterFactory.TryGet(combat.Encounter, out _)) Deaths.GetOrCreateValue(combat).Value++;
        if (For(combat) is { HasPending: true } progress) progress.FirstDeathRound ??= combat.RoundNumber;
    }

    private static bool Retreats(Creature enemy) =>
        enemy.IsAlive && enemy.Monster is BlackFlowSpireEnemyModel { RetreatWhenAlone: true };

    internal static bool HasStageReinforcements(ICombatState combat) => For(combat)?.HasStageEnemies == true;

    private static bool AtCapacity(ICombatState combat, int? maximum) =>
        maximum is int limit &&
        combat.Enemies.Count(e => e.IsAlive && e.IsPrimaryEnemy && !Retreats(e)) >= limit;

    internal static bool NeedsCheck(ICombatState combat) =>
        For(combat)?.HasPending == true || combat.Enemies.Any(e => HollowPlant.IsCivilian(e) || Retreats(e));

    internal static bool NeedsLayout(ICombatState combat) =>
        Battles.TryGetValue(combat, out var progress) && progress.IsSpawning &&
        (progress.InFinale || combat.Encounter is { HasScene: false });

    // Only actual activations enter the queue. Untriggered summons never hold victory.
    internal static void GaugeActivated(ICombatState combat, string id)
    {
        if (For(combat) is not { } progress) return;
        foreach (var slot in progress.Reinforcements[id])
        {
            if (slot.MonsterId.EndsWith("_SHADOW_CLEANER", StringComparison.Ordinal) &&
                (combat.Enemies.Any(e => e.IsAlive && e.Monster is ShadowCleaner)
                 || progress.Spawns.Any(s => s.Enemy.MonsterId == slot.MonsterId))) continue;
            progress.Spawns.Enqueue((slot, null));
        }
    }

    internal static void CancelPending(ICombatState combat)
    {
        if (For(combat) is not { } progress) return;
        // Keep the exhausted progress attached so For() cannot rebuild it from the snapshot.
        progress.NextWave = progress.Waves.Count;
        progress.Spawns.Clear();
        progress.HoundsRemaining = 0;
        progress.HasGreatCloak = false;
    }

    internal static void Signal(ICombatState combat, string signal)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(signal);
        if (For(combat) is { HasPending: true } progress) progress.Signals.Add(signal);
    }

    internal static bool HoldsVictory(ICombatState combat, bool nativeHoldsVictory)
    {
        if (For(combat) is not { HasPending: true } progress) return false;
        progress.NativeBlocksClear = nativeHoldsVictory;
        return true;
    }

    internal static async Task<bool> AfterWinCheck(Task<bool> original, CombatManager manager, CombatState combat,
        CancellationToken cancellation)
    {
        if (await original) return true;
        if (!CanSpawn()) return false;
        var progress = For(combat);
        if (progress?.IsSpawning == true) return false;
        // A weather finale is separate from the stage. Resolve escapes before its clear gate.
        if (progress == null || progress.NextWave == progress.Waves.Count && progress.Spawns.Count == 0)
        {
            var living = combat.Enemies.Where(e => e.IsAlive).ToArray();
            if (living.Length > 0 && living.All(e => HollowPlant.IsCivilian(e) || Retreats(e)))
            {
                foreach (var enemy in living)
                {
                    bool civilian = HollowPlant.IsCivilian(enemy);
                    await CreatureCmd.Escape(enemy);
                    if (civilian) CombatHealthRuntime.RecordCivilianEscape(combat);
                }
                return CanSpawn() && await manager.CheckWinCondition();
            }
        }
        if (progress is not { HasPending: true }) return false;

        var spawned = false;
        progress.IsSpawning = true;
        try
        {
            // The statue belongs to the first group only. Do not let it shield the next wave.
            if (progress.Spawns.Count == 0 && !progress.NativeBlocksClear &&
                combat.Enemies.Where(e => e.IsAlive).ToArray() is [{ Monster: SaintStatue } statue])
                await CreatureCmd.Escape(statue);

            // Growths must finish their run, but drones must not carry over to the next summoner.
            if (progress.Spawns.Count == 0 && !progress.NativeBlocksClear &&
                EncounterFactory.TryGet(combat.Encounter, out var encounter) &&
                encounter.Stage!.StageId == "OVERBREEDING")
            {
                var survivors = combat.Enemies.Where(e => e.IsAlive).ToArray();
                if (survivors.Length > 0 && survivors.All(e => e.Monster is FragmentDrone or AnvilDrone))
                    foreach (var drone in survivors) await CreatureCmd.Escape(drone);
            }

            // In Home Invasion a calm shield leaves with its wave, before the next pair enters.
            if (progress.Spawns.Count == 0 && !progress.NativeBlocksClear &&
                combat.Enemies.Where(e => e.IsAlive).ToArray() is [{ Monster: TreeShield } shield] &&
                Retreats(shield) && EncounterFactory.TryGet(combat.Encounter, out var setup) &&
                setup.Stage!.StageId == HomeInvasionStage.Key)
                await CreatureCmd.Escape(shield);

            // Check after death effects have deployed the heirs' successors, before reserving wave slots.
            if (progress.Spawns.Count == 0 && !progress.NativeBlocksClear
                && progress.NextWave < progress.Waves.Count && progress.Waves[progress.NextWave].WaitForClear
                && combat.Enemies.Where(e => e.IsAlive).ToArray() is [{ Monster: SarkazSupplyTruck } truck])
                await CreatureCmd.Escape(truck);

            while (CanSpawn())
            {
                if (progress.Spawns.Count == 0)
                {
                    if (!TryQueueNextWave(combat, progress)) break;
                    ShowWave(combat, progress);
                    await Cmd.CustomScaledWait(0.8f, 1.5f, cancellationToken: cancellation);
                    if (!CanSpawn()) break;
                }
                // Leave the rest of a partially deployed wave at the head of the queue.
                var (enemy, wave) = progress.Spawns.Peek();
                if (AtCapacity(combat, wave?.MaxActiveMainEnemies)) break;
                var monster = EncounterFactory.CreateFormationMonster(enemy);
                // Own the entry before any native spawn hook can reenter the victory check.
                var creature = combat.CreateCreature(monster, CombatSide.Enemy, enemy.Slot);
                progress.Spawns.Dequeue();
                await CreatureCmd.Add(creature);
                if (wave?.WaitOnArrival == true && creature.IsAlive)
                    BlackFlowSpireEnemyModel.WaitOnArrival(monster);
                spawned = true;
            }
        }
        finally
        {
            progress.IsSpawning = false;
        }

        // A spawn hook can defeat the newest enemies or a player. Let native settlement handle it.
        return spawned && !cancellation.IsCancellationRequested && manager.IsInProgress
            && ReferenceEquals(manager.DebugOnlyGetState(), combat) && await manager.CheckWinCondition();

        bool CanSpawn() => !cancellation.IsCancellationRequested && manager.IsInProgress && !manager.IsAboutToLose
            && ReferenceEquals(manager.DebugOnlyGetState(), combat);
    }

    private static bool TryQueueNextWave(CombatState combat, Progress progress)
    {
        var battlefieldClear = !progress.NativeBlocksClear && !combat.Enemies.Any(enemy => enemy.IsAlive && enemy.IsPrimaryEnemy && !Retreats(enemy));
        if (progress.NextWave >= progress.Waves.Count)
        {
            if (!battlefieldClear || progress.HoundsRemaining == 0) return false;
            // Use the native floor layout even when the previous encounter has fewer markers than hounds.
            var hound = new BlackFlowSpireEnemySlot(ModelDb.Monster<HoundProto>().Id.ToString(), null);
            for (var i = 0; i < progress.HoundsRemaining; i++) progress.Spawns.Enqueue((hound, null));
            progress.HoundsRemaining = 0;
            progress.InFinale = true;
            return true;
        }
        var wave = progress.Waves[progress.NextWave];
        bool Ready(BlackFlowSpireBattleWave candidate) => !AtCapacity(combat, candidate.MaxActiveMainEnemies)
            && candidate.IsReady(combat.RoundNumber, battlefieldClear, progress.Signals, progress.FirstDeathRound);
        // A health threshold can be crossed before a scheduled round. Keep regular waves FIFO.
        if (!Ready(wave))
        {
            int index = progress.Waves.FindIndex(progress.NextWave + 1, w => w.Signal != null && Ready(w));
            if (index < 0) return false;
            wave = progress.Waves[index];
            progress.Waves.RemoveAt(index);
            progress.Waves.Insert(progress.NextWave, wave);
        }

        var enemies = wave.Enemies;
        if (combat.Encounter is { HasScene: true } encounter)
        {
            var occupied = combat.Enemies.Where(enemy => enemy.IsAlive).Select(enemy => enemy.SlotName).OfType<string>();
            var placed = wave.PlaceInSlots(encounter.Slots, occupied);
            if (placed == null) return false;
            enemies = placed;
        }
        foreach (var enemy in enemies) progress.Spawns.Enqueue((enemy, wave));
        progress.NextWave++;
        return true;
    }
}

// PerformMove finishes death processing before ExecuteEnemyTurn checks for the next wave.
[HarmonyPatch(typeof(MonsterModel), nameof(MonsterModel.PerformMove))]
internal static class HomeInvasionMovePatch
{
    private static void Postfix(MonsterModel __instance, ref Task __result)
    {
        if (__instance.Creature.GetPower<EndpointPower>() is { } march &&
            !__instance.NextMove.Intents.Any(intent => intent is StunIntent or SleepIntent))
            __result = HarmonyAsyncTaskBridge.After(__result, march.Advance);
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterSideTurnStart))]
internal static class GreatCloakTurnStartPatch
{
    private static void Postfix(ICombatState combatState, CombatSide side, ref Task __result)
    {
        if (side == CombatSide.Enemy && BattleWaves.CanReplaceGreatCloak(combatState))
            __result = HarmonyAsyncTaskBridge.After(__result, () => GreatCloak.Replace(combatState));
    }
}

[HarmonyPatch(typeof(CombatState), nameof(CombatState.CreatureEscaped))]
internal static class HeavyCrossbowHunterEscapePatch
{
    private static void Postfix(CombatState __instance, Creature creature)
    {
        if (creature.IsEnemy) HeavyCrossbowHunter.RevealIfAlone(__instance);
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterDeath))]
internal static class BlackFlowSpireWaveDeathPatch
{
    private static void Prefix(ICombatState? combatState, Creature creature, bool wasRemovalPrevented)
    {
        if (!wasRemovalPrevented && creature.Side == CombatSide.Enemy && creature.Monster is not (GuerrillaMiner or CommandTerminal or SteamBottle) && combatState != null)
            BattleWaves.RecordEnemyDeath(combatState);
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.ShouldStopCombatFromEnding))]
internal static class BlackFlowSpireBattleWaveVictoryGatePatch
{
    private static void Postfix(ICombatState combatState, ref bool __result) =>
        __result |= BattleWaves.HoldsVictory(combatState, __result);
}

[HarmonyPatch]
internal static class BlackFlowSpireBattleWaveAdvancePatch
{
    private static MethodBase TargetMethod() => AccessTools.GetDeclaredMethods(typeof(CombatManager))
        .Single(method => method.Name == nameof(CombatManager.CheckWinCondition) && method.GetParameters().Length == 1);

    private static void Postfix(CombatManager __instance, object __0, ref Task<bool> __result)
    {
        var combat = NativeTurnAccess.State(__0);
        if (BattleWaves.NeedsCheck(combat))
            __result = BattleWaves.AfterWinCheck(__result, __instance, combat, NativeTurnAccess.Token(__0));
    }
}

[HarmonyPatch(typeof(EncounterModel), nameof(EncounterModel.GetAssetPaths))]
internal static class BlackFlowSpireBattleWaveAssetsPatch
{
    private static void Postfix(EncounterModel __instance, ref IEnumerable<string> __result)
    {
        if (!EncounterFactory.TryGet(__instance, out var setup) || setup.Stage!.Waves.Count == 0) return;
        __result = __result.Concat(setup.Stage.Waves.SelectMany(wave => wave.Enemies)
            .SelectMany(EncounterFactory.FormationAssetModels).DistinctBy(monster => monster.Id)
            .SelectMany(monster => monster.AssetPaths)).Distinct(StringComparer.Ordinal);
    }
}

[HarmonyPatch(typeof(NCombatRoom))]
internal static class BlackFlowSpireBattleWaveLayoutPatch
{
    // Opening positions and duplicate monster scales are assigned after AddCreature.
    [HarmonyPostfix, HarmonyPatch("CreateEnemyNodes")]
    private static void AfterOpening(NCombatRoom __instance) => Arrange(__instance);

    [HarmonyPostfix, HarmonyPatch(nameof(NCombatRoom.AddCreature))]
    private static void AfterWaveSpawn(NCombatRoom __instance, Creature creature)
    {
        if (creature.IsEnemy && creature.CombatState is { } combat && BattleWaves.NeedsLayout(combat))
            Arrange(__instance, allowFinale: true);
    }

    private static NCombatRoom? _pendingRemoval;

    [HarmonyPostfix, HarmonyPatch(nameof(NCombatRoom.RemoveCreatureNode))]
    private static void AfterRemoval(NCombatRoom __instance, NCreature node)
    {
        if (!node.Entity.IsEnemy || node.Visuals.Body is not EnemyBody || _pendingRemoval == __instance) return;
        // A group can die in one frame. Refresh only the survivors once, otherwise
        // NHealthBar queues deferred size updates on nodes about to be freed.
        _pendingRemoval = __instance;
        Callable.From(() =>
        {
            if (_pendingRemoval != __instance) return;
            _pendingRemoval = null;
            if (GodotObject.IsInstanceValid(__instance) && __instance.IsInsideTree() && !__instance.IsQueuedForDeletion())
                Arrange(__instance);
        }).CallDeferred();
    }

    internal static void ArrangeAfterSummon(ICombatState combat)
    {
        if (NCombatRoom.Instance is { } room && combat.Encounter is { HasScene: false })
            Arrange(room);
    }

    private static void Arrange(NCombatRoom room, bool allowFinale = false)
    {
        // Dedicated encounter scenes own their slots. Weather hounds arrive after the scene clears.
        var enemies = room.CreatureNodes.Where(n => n.Entity.IsEnemy && n.Entity.IsAlive)
            .OrderBy(n => n.Entity.CombatId).ToArray();
        if (enemies.Length == 0 || enemies.Any(n => n.Visuals.Body is not EnemyBody)) return;

        if (enemies[0].Entity.CombatState?.Encounter is not { } encounter || encounter.HasScene && !allowFinale) return;
        var bounds = enemies.Select(n =>
        {
            var rect = ((EnemyBody)n.Visuals.Body).BodyBounds;
            return new EnemyFormation.Bounds(rect.Position.X, rect.Size.X);
        }).ToArray();
        var placements = EnemyFormation.Arrange(bounds, encounter.GetCameraScaling());
        for (int i = 0; i < enemies.Length; i++)
        {
            var (x, y, scale) = placements[i];
            enemies[i].Position = new Vector2(x, y);
            EnemyVisuals.SetFormationScale(enemies[i], scale);
        }
        room.UpdateCreatureNavigation();
    }
}
