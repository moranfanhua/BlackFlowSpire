using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Stages.Runtime;
using BlackFlowSpire.Ui.Common;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Utils;

namespace BlackFlowSpire.Combat;

internal interface ILockedIntent
{
    void LockTarget() { }
    Creature? LockedTarget { get; }
    bool IsSplash => false;
    bool IsExtraPreview => false;
}

internal sealed class TargetedAttack : MoveState
{
    private readonly TargetedIntent _intent;

    // Retaliation can override the initial lock, including with another enemy.
    internal Func<Creature?>? PriorityTarget { init => _intent.PriorityTarget = value; }
    internal Func<Task>? BeforeSequence { init => _intent.BeforeSequence = value; }

    // Local visual order differs between clients. Both marking and splash use replicated run seats.
    internal static IEnumerable<Creature> PlayerSeats(ICombatState combat) =>
        combat.RunState.Players.Count > 0
            ? combat.RunState.Players.Select(player => player.Creature)
            : combat.PlayerCreatures.OrderBy(player => player.CombatId);

    internal static StableRandom TargetRandom(ICombatState combat, uint attackerId, string moveId, int sequence)
    {
        var seed = EncounterFactory.TryGetFixedSetup(combat.Encounter, out var setup)
            ? setup.Seed : combat.RunState.Rng.Seed;
        // Combat IDs are assigned by the replicated combat state, independent of local visual order.
        var stream = FormattableString.Invariant($"enemy-target/{attackerId}/{moveId}/{sequence}");
        return new StableRandom(FormattableString.Invariant($"{seed}"), combat.RunState.CurrentActIndex, stream);
    }

    internal TargetedAttack(BlackFlowSpireEnemyModel monster, string id, Func<decimal> damage,
        BlackFlowSpireEnemyTargetRule rule, int hits, Action<AttackCommand>? presentation, Func<decimal>? splashDamage = null,
        Func<uint?>? fixedTarget = null, int targetCount = 1, Func<decimal>? pursuit = null,
        Func<Task>? afterSequence = null, params AbstractIntent[] additionalIntents)
        : this(id, new TargetedIntent(monster, id, damage, rule, hits, presentation, splashDamage, fixedTarget, targetCount, pursuit), afterSequence, additionalIntents)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(hits);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(targetCount);
        if (!Enum.IsDefined(rule)) throw new ArgumentOutOfRangeException(nameof(rule));
    }

    private TargetedAttack(string id, TargetedIntent intent, Func<Task>? afterSequence, AbstractIntent[] additionalIntents)
        : base(id, async targets =>
        {
            await intent.Execute(targets);
            if (afterSequence != null) await afterSequence();
        }, [intent, .. additionalIntents]) => _intent = intent;

    // Forced moves enter here before the native intent refresh. The initial move is also prepared after RollMove.
    public override void OnEnterState() => _intent.LockTarget();

    // Variants of the same action share the lock and random sequence.
    internal TargetedAttack WithAdditionalIntents(string id, params AbstractIntent[] intents) =>
        new(id, _intent, null, intents);

    internal bool PreserveLockOnExit { get; set; }

    public override void OnExitState()
    {
        base.OnExitState();
        if (!PreserveLockOnExit) _intent.ClearLock();
        PreserveLockOnExit = false;
    }

    internal IEnumerable<AbstractIntent> ExtraPreviews() => _intent.ExtraPreviews();

    private sealed class TargetedIntent : AttackIntent, ILockedIntent
    {
        private readonly BlackFlowSpireEnemyModel _monster;
        private readonly string _moveId;
        private readonly BlackFlowSpireEnemyTargetRule _rule;
        private readonly Action<AttackCommand>? _presentation;
        private readonly Func<decimal>? _splashDamage;
        private readonly Func<uint?>? _fixedTarget;
        private readonly int _targetCount;
        private readonly Func<decimal>? _pursuit;
        private uint[] _lockedGroup = [];
        private uint? _lockedId;
        private (uint? Left, uint? Right) _lockedNeighbors;
        private bool _hasPrepared;
        private int _lockNumber;

        internal TargetedIntent(BlackFlowSpireEnemyModel monster, string moveId, Func<decimal> damage,
            BlackFlowSpireEnemyTargetRule rule, int hits, Action<AttackCommand>? presentation, Func<decimal>? splashDamage,
            Func<uint?>? fixedTarget, int targetCount, Func<decimal>? pursuit)
        {
            _monster = monster;
            _moveId = moveId;
            _rule = rule;
            _presentation = presentation;
            _splashDamage = splashDamage;
            _fixedTarget = fixedTarget;
            _targetCount = targetCount;
            _pursuit = pursuit;
            DamageCalc = damage;
            Repeats = hits;
        }

        public override int Repeats { get; }

        internal void ClearLock()
        {
            _hasPrepared = false;
            _lockedId = null;
            _lockedGroup = [];
            _lockedNeighbors = default;
        }

        public void LockTarget()
        {
            if (_hasPrepared || _monster.Creature is not { CombatId: uint attackerId, CombatState: { } combat }) return;
            _hasPrepared = true;
            if (_fixedTarget != null)
            {
                // A missing follow-up target cancels this attack, even if other players remain.
                _lockedId = _fixedTarget();
                LockNeighbors(combat);
                return;
            }
            var random = TargetRandom(combat, attackerId, _moveId, _lockNumber++);
            var allies = EnemyTargeting.IncludesSummons(_rule) ? combat.Allies : combat.PlayerCreatures;
            var candidates = allies.Where(c => c.IsHittable)
                .Concat(combat.Enemies.Where(GuerrillaMiner.IsFriendlyTarget)).Where(c => c.CombatId.HasValue);
            if (_targetCount > 1)
            {
                _lockedGroup = EnemyTargeting.SelectDistinct(candidates.Select(c => c.CombatId!.Value), _targetCount, random);
                if (_lockedGroup.Length > 0) _lockedId = _lockedGroup[0];
                return;
            }
            _lockedId = EnemyTargeting.Select(candidates
                .Select(candidate => (candidate.CombatId!.Value, candidate.CurrentHp)), _rule, random);

            LockNeighbors(combat);
        }

        private void LockNeighbors(ICombatState combat)
        {
            if (_splashDamage == null || _lockedId is not uint targetId) return;
            var seatIds = PlayerSeats(combat).Select(player =>
                player.CombatState == combat && player.IsHittable ? player.CombatId : null).ToArray();
            _lockedNeighbors = EnemyTargeting.AdjacentPlayerSeats(seatIds, targetId);
        }

        internal Func<Creature?>? PriorityTarget { get; set; }
        internal Func<Task>? BeforeSequence { get; set; }

        private Creature? Resolve(Creature owner) =>
            PriorityTarget?.Invoke() is { IsHittable: true } target && target != owner && target.CombatState == owner.CombatState
                ? target : Resolve(owner, _lockedId);

        public Creature? LockedTarget => Resolve(_monster.Creature);

        internal IEnumerable<AbstractIntent> ExtraPreviews()
        {
            if (_pursuit != null && LockedTarget != null && _pursuit() > 0)
                yield return new ExtraPreview(this, () => LockedTarget, _pursuit);
            foreach (var id in _lockedGroup.Skip(1))
                if (Resolve(_monster.Creature, id) != null)
                    yield return new ExtraPreview(this, () => Resolve(_monster.Creature, id), DamageCalc!);
            if (_splashDamage == null || LockedTarget == null) yield break;
            foreach (var neighbor in ResolveNeighbors(_monster.Creature))
                yield return new ExtraPreview(this, () => Resolve(_monster.Creature, neighbor.CombatId), _splashDamage);
        }

        // Keep secondary icons out of the native attack count.
        private sealed class ExtraPreview(TargetedIntent primary, Func<Creature?> resolveTarget, Func<decimal> damage)
            : SingleAttackIntent(damage), ILockedIntent
        {
            public bool IsExtraPreview => true;
            public bool IsSplash => primary._splashDamage != null;
            public override int Repeats => IsSplash ? primary.Repeats : 1;
            public Creature? LockedTarget => IsSplash && primary.LockedTarget == null ? null : resolveTarget();

            public override int GetTotalDamage(IEnumerable<Creature> targets, Creature owner) =>
                LockedTarget is { } target ? DamageAgainst(owner, target, DamageCalc!()) * Repeats : 0;

            public override LocString GetIntentLabel(IEnumerable<Creature> targets, Creature owner) =>
                DamageLabel(owner, LockedTarget, DamageCalc!, Repeats);

            protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner)
            {
                if (LockedTarget is not { } target)
                    return ModLocalization.CreateLocString("UI.TARGETED_ATTACK.lost");
                var text = ModLocalization.CreateLocString(Repeats > 1 ? "UI.TARGETED_ATTACK.splash_preview_multi"
                    : IsSplash ? "UI.TARGETED_ATTACK.splash_preview" : "UI.TARGETED_ATTACK.single");
                text.Add("Target", target.Name);
                text.Add("Damage", DamageAgainst(owner, target, DamageCalc!()));
                text.Add("Repeat", Repeats);
                return text;
            }
        }

        private static Creature? Resolve(Creature owner, uint? id) =>
            owner.CombatState?.GetCreature(id) is { } target &&
            (target.Side != owner.Side ? target.IsHittable : GuerrillaMiner.IsFriendlyTarget(target)) ? target : null;

        private IEnumerable<Creature> ResolveNeighbors(Creature owner)
        {
            if (Resolve(owner, _lockedNeighbors.Left) is { } left) yield return left;
            if (Resolve(owner, _lockedNeighbors.Right) is { } right) yield return right;
        }

        internal async Task Execute(IReadOnlyList<Creature> _)
        {
            if (BeforeSequence != null) await BeforeSequence();
            LockTarget();
            if (_targetCount > 1)
            {
                var victims = _lockedGroup.Select(id => Resolve(_monster.Creature, id)).OfType<Creature>().ToArray();
                if (victims.Length == 0) return;
                var groupAttack = DamageCmd.Attack(DamageCalc!()).FromMonster(_monster);
                BlackFlowSpireAttackTargetsPatch.LockedGroups.Set(groupAttack, victims);
                _presentation?.Invoke(groupAttack);
                await groupAttack.Execute(null);
                return;
            }
            var target = Resolve(_monster.Creature);
            if (target == null) return;
            var attack = CreateStrike(target, DamageCalc!(), Repeats);
            if (_splashDamage == null)
            {
                var pursuit = _pursuit?.Invoke() ?? 0;
                await attack.Execute(null);
                if (pursuit > 0 && _monster.Creature.IsAlive && Resolve(_monster.Creature) == target &&
                    attack.Results.SelectMany(hit => hit).Any(result => result.Receiver == target))
                    await CreateStrike(target, pursuit, 1).Execute(null);
                return;
            }

            var context = new BlockingPlayerChoiceContext();
            await ExecuteSplash(attack, context);
        }

        private AttackCommand CreateStrike(Creature target, decimal damage, int hits)
        {
            var attack = DamageCmd.Attack(damage).WithHitCount(hits);
            BlackFlowSpireMonsterAttackTargetPatch.SetTarget(attack, target);
            attack.FromMonster(_monster);
            if (attack.SingleTarget != target) throw new InvalidOperationException("The targeted monster attack patch was not applied.");
            _presentation?.Invoke(attack);
            return attack;
        }

        private async Task ExecuteSplash(AttackCommand attack, PlayerChoiceContext context)
        {
            // Resolve and record the splash inside the primary attack so the salvo runs attack hooks once.
            attack.BeforeDamage(async () =>
            {
                var targets = ResolveNeighbors(_monster.Creature).Select(neighbor => new DamageTargetData(neighbor)
                {
                    hitVfx = attack.HitVfx,
                    playVfxOnCreatureCenter = true
                }).ToArray();
                if (targets.Length > 0)
                    attack.AddResultsInternal(await CreatureCmd.Damage(context, targets, _splashDamage!(),
                        attack.DamageProps, _monster.Creature, null, null));
            });
            await attack.Execute(context);
        }

        private static int DamageAgainst(Creature owner, Creature target, decimal amount) => Math.Max(0, (int)Hook.ModifyDamage(
            owner.CombatState!.RunState, owner.CombatState, target, owner, amount, ValueProp.Move,
            null, null, ModifyDamageHookType.All, CardPreviewMode.None, out _));

        public override int GetTotalDamage(IEnumerable<Creature> targets, Creature owner) =>
            Resolve(owner) is { } target ? DamageAgainst(owner, target, DamageCalc!()) * Repeats : 0;

        public override LocString GetIntentLabel(IEnumerable<Creature> targets, Creature owner) =>
            DamageLabel(owner, Resolve(owner), DamageCalc!, Repeats);

        private static LocString DamageLabel(Creature owner, Creature? target, Func<decimal> damage, int repeats)
        {
            if (target == null) return new LocString("intents", "FORMAT_EMPTY");
            var label = new LocString("intents", repeats == 1 ? "FORMAT_DAMAGE_SINGLE" : "FORMAT_DAMAGE_MULTI");
            label.Add("Damage", DamageAgainst(owner, target, damage()));
            label.Add("Repeat", repeats);
            return label;
        }

        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner)
        {
            var target = Resolve(owner);
            if (target == null) return ModLocalization.CreateLocString("UI.TARGETED_ATTACK.lost");
            var splash = _splashDamage == null ? [] : ResolveNeighbors(owner).Select(neighbor =>
            {
                var hit = ModLocalization.CreateLocString("UI.TARGETED_ATTACK.splash_hit");
                hit.Add("Target", neighbor.Name);
                hit.Add("Damage", DamageAgainst(owner, neighbor, _splashDamage()));
                return hit.GetFormattedText();
            }).ToArray();
            var description = ModLocalization.CreateLocString(splash.Length > 0
                ? Repeats > 1 ? "UI.TARGETED_ATTACK.splash_multi" : "UI.TARGETED_ATTACK.splash"
                : Repeats == 1 ? "UI.TARGETED_ATTACK.single" : "UI.TARGETED_ATTACK.multi");
            description.Add("Target", target.Name);
            description.Add("Damage", DamageAgainst(owner, target, DamageCalc!()));
            description.Add("Repeat", Repeats);
            if (splash.Length > 0) description.Add("Splash", string.Join(", ", splash));
            return description;
        }
    }
}

[HarmonyPatch(typeof(AttackCommand), "GetPossibleTargets")]
internal static class BlackFlowSpireAttackTargetsPatch
{
    internal static readonly AttachedState<AttackCommand, Creature[]> LockedGroups = new();

    private static void Postfix(AttackCommand __instance, ref IReadOnlyList<Creature> __result)
    {
        if (LockedGroups.TryGetValue(__instance, out var group))
        {
            __result = group;
            return;
        }
        // Native all-target and random attacks only check IsAlive. Respect our monsters'
        // hit eligibility here as well, including direct targets locked before they hid.
        if (__instance.Attacker?.Side == CombatSide.Player)
        {
            static bool Excluded(Creature target) => target.Monster is BlackFlowSpireEnemyModel &&
                (target.CombatState == null || !target.IsHittable);
            if (__result.Any(Excluded)) __result = __result.Where(target => !Excluded(target)).ToArray();
            return;
        }
        if (__instance.IsMultiTargeted && __instance.Attacker?.CombatState is { } combat &&
            combat.Enemies.Any(GuerrillaMiner.IsFriendlyTarget))
            __result = __result.Concat(combat.Enemies.Where(GuerrillaMiner.IsFriendlyTarget)).ToArray();
    }
}

[HarmonyPatch(typeof(MonsterModel), nameof(MonsterModel.RollMove))]
internal static class BlackFlowSpirePrepareTargetedMovePatch
{
    private static void Postfix(MonsterModel __instance)
    {
        foreach (var intent in __instance.NextMove.Intents)
            if (intent is ILockedIntent targeted) targeted.LockTarget();
    }
}

[HarmonyPatch(typeof(AttackCommand), nameof(AttackCommand.TargetingAllOpponents))]
internal static class BlackFlowSpireMonsterAttackTargetPatch
{
    private static readonly AttachedState<AttackCommand, Creature> Targets = new();

    internal static void SetTarget(AttackCommand attack, Creature target) => Targets.Set(attack, target);

    private static bool Prefix(AttackCommand __instance, ref AttackCommand __result)
    {
        if (!Targets.TryRemove(__instance, out var target)) return true;
        __result = __instance.Targeting(target);
        return false;
    }
}
