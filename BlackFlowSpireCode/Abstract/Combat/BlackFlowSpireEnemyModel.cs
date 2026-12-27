using BlackFlowSpire.Combat;
using BlackFlowSpire.Enemies;
using BlackFlowSpire.Integration.Patches.Combat;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Abstract.Combat;

/// <summary>Base model for a BlackFlowSpire enemy that can appear in multiple encounters.</summary>
public abstract class BlackFlowSpireEnemyModel : ModMonsterTemplate
{
    /// <summary>The enemy ID in the source blackflow data. Formations use the model's own <c>Id</c>.</summary>
    public abstract string SourceEnemyId { get; }
    public abstract EnemyRank Rank { get; }

    internal virtual bool StartsWithArrivalWait => false;
    internal virtual bool RetreatWhenAlone => false;
    internal virtual string? DeathEffect => null;
    internal virtual string DeathAnimation => "Die";
    internal virtual string PrefabKey => SourceEnemyId;
    protected override string VisualsPath => EnemyBody.AtlasPath(PrefabKey);
    protected override NCreatureVisuals TryCreateCreatureVisuals() => EnemyVisuals.Create(PrefabKey);
    public override float DeathAnimLengthOverride => PrefabKey == "enemy_1256_lyacpa" ? 35f / 30f : 1f;

    /// <summary>Creates an attack that announces and keeps one target for all its hits.</summary>
    protected internal MoveState SingleTargetAttack(string moveId, Func<decimal> damage,
        BlackFlowSpireEnemyTargetRule rule = BlackFlowSpireEnemyTargetRule.RandomPlayer, int hits = 1,
        Action<AttackCommand>? presentation = null, params AbstractIntent[] additionalIntents) =>
        new TargetedAttack(this, moveId, damage, rule, hits, presentation, additionalIntents: additionalIntents);

    /// <summary>A second, separately powered strike against the same locked target. Zero disables it.</summary>
    protected internal MoveState PursuitAttack(string moveId, Func<decimal> damage, Func<decimal> pursuit,
        Action<AttackCommand>? presentation = null, Action? afterSequence = null) =>
        new TargetedAttack(this, moveId, damage, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            presentation, pursuit: pursuit, afterSequence: () =>
            {
                afterSequence?.Invoke();
                return Task.CompletedTask;
            });

    protected static bool FullyBlocked(AttackCommand command)
    {
        var results = command.Results.SelectMany(hit => hit).ToArray();
        return results.Length > 0 && results.All(hit => hit.WasFullyBlocked);
    }

    /// <summary>Uses the native all-player attack so every eligible ally is included at execution.</summary>
    protected internal MoveState AllTargetAttack(string moveId, int damage, Action<AttackCommand> presentation,
        params AbstractIntent[] additionalIntents) =>
        new(moveId, _ =>
        {
            var attack = DamageCmd.Attack(damage).FromMonster(this);
            presentation(attack);
            return attack.Execute(null);
        }, [new SingleAttackIntent(damage), .. additionalIntents]);

    /// <summary>Locks up to count distinct targets for a single simultaneous attack.</summary>
    protected internal MoveState MultiTargetAttack(string moveId, Func<decimal> damage, int count,
        Action<AttackCommand>? presentation = null) =>
        new TargetedAttack(this, moveId, damage, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            presentation, targetCount: count);

    /// <summary>Locks a player and the occupied team seats immediately next to them.</summary>
    protected internal MoveState AdjacentSplashAttack(string moveId, Func<decimal> damage, Func<decimal> splashDamage,
        Action<AttackCommand>? presentation = null) =>
        new TargetedAttack(this, moveId, damage, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1, presentation, splashDamage);

    /// <summary>Summons without a fixed encounter slot and arranges the live enemy formation.</summary>
    protected Task Summon<T>() where T : BlackFlowSpireEnemyModel =>
        Creature.IsAlive ? Deploy(false, ModelDb.Monster<T>()) : Task.CompletedTask;

    // Check the shared slot at resolution, including summons from a player-side HP threshold.
    protected Task SummonUnique<T>() where T : BlackFlowSpireEnemyModel =>
        !Creature.IsAlive || CombatState.Enemies.Any(c => c.IsAlive && c.Monster is T)
            ? Task.CompletedTask
            : Deploy(CombatState.CurrentSide == CombatSide.Player, ModelDb.Monster<T>());

    protected Task DeployOnDeath(params MonsterModel[] reinforcements) =>
        Deploy(CombatState.CurrentSide == CombatSide.Player, reinforcements);

    private async Task Deploy(bool waitThisTurn, params MonsterModel[] reinforcements)
    {
        var combat = CombatState;
        foreach (var model in reinforcements)
        {
            var unit = await CreatureCmd.Add(model.ToMutable(), combat);
            // ExecuteEnemyTurn snapshots its roster. Only player-side spawns would join it immediately.
            if (waitThisTurn && unit.IsAlive && unit.Monster is { } monster)
                WaitOnArrival(monster);
        }
        BlackFlowSpireBattleWaveLayoutPatch.ArrangeAfterSummon(combat);
    }

    internal static void WaitOnArrival(MonsterModel monster)
    {
        if (monster is BlackFlowSpireEnemyModel { StartsWithArrivalWait: true }) return;
        var arrival = new MoveState("ARRIVAL_MOVE", _ => Task.CompletedTask, new SleepIntent())
        {
            FollowUpState = monster.NextMove,
            MustPerformOnceBeforeTransitioning = true
        };
        monster.SetMoveImmediate(arrival, forceTransition: true);
    }

    /// <summary>Releases waves waiting for this event at the next native combat checkpoint.</summary>
    protected void SignalBattleWave(string signal) => BattleWaves.Signal(CombatState, signal);

    protected internal MonsterMoveStateMachine ChangeAttackAtRound(MoveState opening, MoveState finisher, int round)
    {
        var phase = new ConditionalBranchState("ROUND_PHASE");
        phase.AddState(finisher, () => CombatState.RoundNumber >= round);
        phase.AddState(opening, () => true);
        opening.FollowUpState = phase;
        finisher.FollowUpState = finisher;
        return new MonsterMoveStateMachine([phase, opening, finisher], phase);
    }

    protected internal Task UpdateRoundAttack(ICombatState combat, int round, string openingId, string finisherId)
    {
        // A stun can restore the previous move directly, bypassing the phase branch.
        if (combat.RoundNumber >= round && Creature.IsAlive && NextMove.Id == openingId
            && MoveStateMachine?.States.GetValueOrDefault(finisherId) is MoveState finisher)
            SetMoveImmediate(finisher, forceTransition: true);
        return Task.CompletedTask;
    }
}
