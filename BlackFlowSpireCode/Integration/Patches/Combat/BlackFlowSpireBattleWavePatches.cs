using System.Reflection;
using System.Runtime.CompilerServices;
using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Map.Models;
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
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BlackFlowSpire.Integration.Patches.Combat;

internal static class BattleWaves
{
    private sealed class Progress(IReadOnlyList<BlackFlowSpireBattleWave> waves)
    {
        public IReadOnlyList<BlackFlowSpireBattleWave> Waves { get; } = waves.Where(w => w.RepeatOnGauge == null).ToArray();
        public ILookup<string, BlackFlowSpireEnemySlot> Reinforcements { get; } = waves
            .Where(w => w.RepeatOnGauge != null).SelectMany(w => w.Enemies.Select(slot => (Key: w.RepeatOnGauge!, slot)))
            .ToLookup(pair => pair.Key, pair => pair.slot);
        public HashSet<string> Signals { get; } = new(StringComparer.Ordinal);
        public Queue<BlackFlowSpireEnemySlot> Spawns { get; } = new();
        public int? FirstDeathRound { get; set; }
        public int NextWave { get; set; }
        public bool IsSpawning { get; set; }
        public bool NativeBlocksClear { get; set; }
        public int HoundsRemaining { get; set; }
        public bool InFinale { get; set; }
        public int CurrentWave => 1 + NextWave + (InFinale ? 1 : 0);
        public int TotalWaves => 1 + Waves.Count + (HoundsRemaining > 0 || InFinale ? 1 : 0);
        public int AnnouncedWave { get; set; }
        public NActBanner? Banner { get; set; }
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

    internal static void ScheduleHoundFinale(ICombatState combat, int count)
    {
        // Keep the weather event local to this battle, including encounters without scripted waves.
        var progress = For(combat) ?? Battles.GetValue(combat, _ => new Progress([]));
        if (!progress.InFinale) progress.HoundsRemaining = count;
    }

    internal static void RecordEnemyDeath(ICombatState combat)
    {
        if (For(combat) is { HasPending: true } progress) progress.FirstDeathRound ??= combat.RoundNumber;
    }

    private static bool Retreats(Creature enemy) =>
        enemy.IsAlive && enemy.Monster is BlackFlowSpireEnemyModel { RetreatWhenAlone: true };

    internal static bool NeedsCheck(ICombatState combat) =>
        For(combat)?.HasPending == true || combat.Enemies.Any(e => HollowPlant.IsCivilian(e) || Retreats(e));

    internal static bool NeedsLayout(ICombatState combat) =>
        Battles.TryGetValue(combat, out var progress) && progress.IsSpawning &&
        (progress.InFinale || combat.Encounter is { HasScene: false });

    // Only actual activations enter the queue. Untriggered summons never hold victory.
    internal static void GaugeActivated(ICombatState combat, string id)
    {
        if (For(combat) is not { } progress) return;
        foreach (var slot in progress.Reinforcements[id]) progress.Spawns.Enqueue(slot);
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
            while (CanSpawn())
            {
                if (progress.Spawns.Count == 0)
                {
                    if (!TryQueueNextWave(combat, progress)) break;
                    ShowWave(combat, progress);
                    await Cmd.CustomScaledWait(0.8f, 1.5f, cancellationToken: cancellation);
                    if (!CanSpawn()) break;
                }
                var enemy = progress.Spawns.Peek();
                var monster = EncounterFactory.CreateFormationMonster(enemy);
                // Own the entry before any native spawn hook can reenter the victory check.
                var creature = combat.CreateCreature(monster, CombatSide.Enemy, enemy.Slot);
                progress.Spawns.Dequeue();
                await CreatureCmd.Add(creature);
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
            for (var i = 0; i < progress.HoundsRemaining; i++) progress.Spawns.Enqueue(hound);
            progress.HoundsRemaining = 0;
            progress.InFinale = true;
            return true;
        }
        var wave = progress.Waves[progress.NextWave];
        if (!wave.IsReady(combat.RoundNumber, battlefieldClear, progress.Signals, progress.FirstDeathRound)) return false;

        var enemies = wave.Enemies;
        if (combat.Encounter is { HasScene: true } encounter)
        {
            var occupied = combat.Enemies.Where(enemy => enemy.IsAlive).Select(enemy => enemy.SlotName).OfType<string>();
            var placed = wave.PlaceInSlots(encounter.Slots, occupied);
            if (placed == null) return false;
            enemies = placed;
        }
        foreach (var enemy in enemies) progress.Spawns.Enqueue(enemy);
        progress.NextWave++;
        return true;
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterDeath))]
internal static class BlackFlowSpireWaveDeathPatch
{
    private static void Prefix(ICombatState? combatState, Creature creature, bool wasRemovalPrevented)
    {
        if (!wasRemovalPrevented && creature.Side == CombatSide.Enemy && combatState != null)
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

[HarmonyPatch(typeof(NCombatRoom), nameof(NCombatRoom.AddCreature))]
internal static class BlackFlowSpireBattleWaveLayoutPatch
{
    private static readonly Action<NCombatRoom, List<NCreature>, float> PositionEnemies = AccessTools.Method(
        typeof(NCombatRoom), "PositionEnemies").CreateDelegate<Action<NCombatRoom, List<NCreature>, float>>();

    internal static void ArrangeAfterSummon(ICombatState combat)
    {
        if (NCombatRoom.Instance is not { } room || combat.Encounter is not { } encounter) return;
        var enemies = LivingEnemies(room);
        if (enemies.Count == 0) return;

        // PositionEnemies uses 960 camera units, a 150-unit inset and a minimum gap of 5.
        // Split wide formations before the native routine would push the last creature off screen.
        float scale = encounter.GetCameraScaling();
        float width = 960f / scale - 150f;
        List<List<NCreature>> rows = [[]];
        float occupied = 0;
        foreach (var enemy in enemies)
        {
            float size = enemy.Visuals.Bounds.Size.X;
            if (occupied > 0 && occupied + size > width)
            {
                rows.Add([]);
                occupied = 0;
            }
            rows[^1].Add(enemy);
            occupied += size + 5f;
        }

        float spacing = 360f / Math.Max(1, rows.Count - 1);
        for (int i = 0; i < rows.Count; i++)
        {
            PositionEnemies(room, rows[i], scale);
            foreach (var node in rows[i]) node.Position += Vector2.Up * (i * spacing);
        }
        room.UpdateCreatureNavigation();
    }

    private static List<NCreature> LivingEnemies(NCombatRoom room) =>
        room.CreatureNodes.Where(node => node.Entity.IsEnemy && node.Entity.IsAlive)
            .OrderBy(node => node.Entity.CombatId).ToList();

    private static void Postfix(Creature creature)
    {
        if (!creature.IsEnemy || creature.CombatState is not { } combat
            || !BattleWaves.NeedsLayout(combat)) return;
        ArrangeAfterSummon(combat);
    }
}
