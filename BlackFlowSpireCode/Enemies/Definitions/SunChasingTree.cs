using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class SunChasingTree : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10152_nstree_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SUN_CHASING_TREE.name");
    public override int MinInitialHp => 44;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private int _alone;
    private Creature? FlyingTarget => CombatState.PlayerCreatures.Where(c => c.IsHittable && c.HasPower<FlightPower>())
        .OrderBy(c => c.CombatId).FirstOrDefault();
    private Creature? Ally => CombatState.Enemies.Where(c => c.IsAlive && c != Creature)
        .OrderBy(c => c.CurrentHp).ThenBy(c => c.CombatId).FirstOrDefault();

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<FlightPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var shot = new TargetedAttack(this, "SHOT_MOVE", () => 14, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            a => a.WithAttackerAnim("Attack", 59f / 30f)) { PriorityTarget = () => FlyingTarget };
        var guard = new MoveState("GUARD_MOVE", async _ =>
        {
            if (Ally is { } ally)
            {
                _alone = 0;
                await CreatureCmd.GainBlock(ally, 8, ValueProp.Unpowered, null);
            }
            else if (++_alone >= 2) await CreatureCmd.Escape(Creature);
        }, new WardIntent());
        var choose = new ConditionalBranchState("CHECK_FLIGHT");
        choose.AddState(shot, () => FlyingTarget != null);
        choose.AddState(guard, () => true);
        shot.FollowUpState = guard.FollowUpState = choose;
        return new MonsterMoveStateMachine([choose, shot, guard], choose);
    }

    public override Task AfterPowerAmountChanged(PlayerChoiceContext context, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource) => power is FlightPower ? Refresh() : Task.CompletedTask;
    public override Task AfterCreatureAddedToCombat(Creature creature) => Refresh();
    public override Task AfterDeath(PlayerChoiceContext context, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength) => Refresh();
    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants,
        ICombatState combatState) => Refresh();

    private Task Refresh()
    {
        if (!Creature.IsAlive || IsPerformingMove || NextMove?.Id is not ("SHOT_MOVE" or "GUARD_MOVE"))
            return Task.CompletedTask;
        var id = FlyingTarget == null ? "GUARD_MOVE" : "SHOT_MOVE";
        if (Ally != null || id == "SHOT_MOVE") _alone = 0;
        if (NextMove.Id != id && MoveStateMachine?.States[id] is MoveState next)
            SetMoveImmediate(next, forceTransition: true);
        return Task.CompletedTask;
    }

    private sealed class WardIntent : DefendIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.SUN_CHASING_TREE.guard");
    }
}
