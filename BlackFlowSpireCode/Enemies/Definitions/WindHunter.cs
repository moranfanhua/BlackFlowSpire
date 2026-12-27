using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class WindHunter : BlackFlowSpireDisguiseTarget
{
    public override string SourceEnemyId => "enemy_2135_shkrbt";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.WIND_HUNTER.name");
    public override int MinInitialHp => 34;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private const string Thrust = "THRUST_MOVE", Slash = "SLASH_MOVE";
    private const string BlinkThrust = "BLINK_THRUST_MOVE", BlinkSlash = "BLINK_SLASH_MOVE";
    protected internal override Task EnterDisguise(BlackFlowSpireEnemyModel actor) =>
        PowerCmd.Apply<WindChasePower>(new ThrowingPlayerChoiceContext(), actor.Creature, 1, actor.Creature, null);

    protected internal override Task LeaveDisguise(BlackFlowSpireEnemyModel actor) =>
        PowerCmd.Remove<WindChasePower>(actor.Creature);

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        uint? Attacker() => actor.Creature.GetPower<WindChasePower>()?.Attacker;
        static void Animate(AttackCommand attack) => attack.WithAttackerAnim("Attack", 13f / 30f);
        var thrust = actor.SingleTargetAttack(Thrust, () => 7, presentation: Animate);
        var slash = actor.SingleTargetAttack(Slash, () => 10, presentation: Animate);
        var strongThrust = new TargetedAttack(actor, BlinkThrust, () => 10,
            BlackFlowSpireEnemyTargetRule.RandomPlayer, 1, Animate, fixedTarget: Attacker);
        var strongSlash = new TargetedAttack(actor, BlinkSlash, () => 13,
            BlackFlowSpireEnemyTargetRule.RandomPlayer, 1, Animate, fixedTarget: Attacker);
        thrust.FollowUpState = strongThrust.FollowUpState = slash;
        slash.FollowUpState = strongSlash.FollowUpState = thrust;
        return new MonsterMoveStateMachine([thrust, slash, strongThrust, strongSlash], thrust);
    }

    internal static bool TryBlink(BlackFlowSpireEnemyModel actor)
    {
        if (actor.NextMove.Id is not (Thrust or Slash) || actor.IsPerformingMove) return false;
        var move = actor.NextMove.Id == Thrust ? BlinkThrust : BlinkSlash;
        if (actor.MoveStateMachine?.States.GetValueOrDefault(move) is not MoveState blink) return false;
        actor.SetMoveImmediate(blink, forceTransition: true);
        return true;
    }

    internal static async Task PlayBlink(Creature actor, Creature dealer)
    {
        if (actor.GetCreatureNode()?.Visuals.Body is not EnemyBody body ||
            dealer.GetCreatureNode() is not { } target) return;
        var home = body.Position;
        var destination = target.Visuals.GlobalPosition + Vector2.Right * 130;
        body.Play("Disappear");
        await Cmd.CustomScaledWait(10f / 30f, 10f / 30f);
        if (!GodotObject.IsInstanceValid(body)) return;
        body.GlobalPosition = destination;
        body.Play("Appear");
        await Cmd.CustomScaledWait(15f / 30f, 15f / 30f);
        if (!GodotObject.IsInstanceValid(body)) return;
        body.Position = home;
        body.Play("Appear");
    }
}
