using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using Godot;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class SarkazLancer : BlackFlowSpireDisguiseTarget
{
    public override string SourceEnemyId => "enemy_1072_dlancer";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SARKAZ_LANCER.name");
    public override int MinInitialHp => 42;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected internal override Task LeaveDisguise(BlackFlowSpireEnemyModel actor) =>
        PowerCmd.Remove<LancerChargePower>(actor.Creature);

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor) =>
        ChargeMoves(actor, leader: false);

    internal static MonsterMoveStateMachine ChargeMoves(BlackFlowSpireEnemyModel actor, bool leader)
    {
        var run = new MoveState("RUN_UP_MOVE", async _ =>
        {
            var lancer = actor.Creature;
            var charge = await PowerCmd.Apply<LancerChargePower>(new ThrowingPlayerChoiceContext(), lancer, 2, lancer, null);
            charge?.StartRun();
        }, new BuffIntent());
        var thrust = new TargetedAttack(actor, "LANCER_THRUST_MOVE",
            () => ChargeDamage(actor.Creature.GetPowerAmount<LancerChargePower>(), leader),
            BlackFlowSpireEnemyTargetRule.RandomPlayer, 1, attack =>
            {
                attack.WithAttackerAnim("Attack", 4f / 30f);
                if (actor.Creature.GetCreatureNode()?.Visuals.Body is not EnemyBody body ||
                    attack.SingleTarget?.GetCreatureNode() is not { } target) return;
                var home = body.Position;
                var destination = target.Visuals.GlobalPosition + Vector2.Right * 150;
                var tween = body.CreateTween();
                tween.TweenProperty(body, "global_position", destination, 4f / 30f);
                tween.TweenInterval(0.15);
                tween.TweenProperty(body, "position", home, 0.3);
            }, afterSequence: () => PowerCmd.Remove<LancerChargePower>(actor.Creature));
        run.FollowUpState = thrust;
        if (leader)
        {
            var recover = new MoveState("RECOVER_MOVE", _ =>
                CreatureCmd.GainBlock(actor.Creature, 8, ValueProp.Unpowered, null), new DefendIntent());
            thrust.FollowUpState = recover;
            recover.FollowUpState = run;
            return new MonsterMoveStateMachine([run, thrust, recover], run);
        }
        thrust.FollowUpState = run;
        return new MonsterMoveStateMachine([run, thrust], run);
    }

    private static int ChargeDamage(int stacks, bool leader) =>
        leader ? stacks switch { 0 => 11, 1 => 16, _ => 22 } : 8 + 4 * stacks;
}
