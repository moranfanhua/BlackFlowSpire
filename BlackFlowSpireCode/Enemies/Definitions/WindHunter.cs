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
public sealed class WindHunter : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_2135_shkrbt";
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.WIND_HUNTER.name");
    public override int MinInitialHp => 34;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private const string Thrust = "THRUST_MOVE", Slash = "SLASH_MOVE";
    private const string BlinkThrust = "BLINK_THRUST_MOVE", BlinkSlash = "BLINK_SLASH_MOVE";
    private uint? _attacker;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<WindChasePower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        static void Animate(AttackCommand attack) => attack.WithAttackerAnim("Attack", 13f / 30f);
        var thrust = SingleTargetAttack(Thrust, () => 7, presentation: Animate);
        var slash = SingleTargetAttack(Slash, () => 10, presentation: Animate);
        var strongThrust = new TargetedAttack(this, BlinkThrust, () => 10,
            BlackFlowSpireEnemyTargetRule.RandomPlayer, 1, Animate, fixedTarget: () => _attacker);
        var strongSlash = new TargetedAttack(this, BlinkSlash, () => 13,
            BlackFlowSpireEnemyTargetRule.RandomPlayer, 1, Animate, fixedTarget: () => _attacker);
        thrust.FollowUpState = strongThrust.FollowUpState = slash;
        slash.FollowUpState = strongSlash.FollowUpState = thrust;
        return new MonsterMoveStateMachine([thrust, slash, strongThrust, strongSlash], thrust);
    }

    internal bool TryBlink(Creature dealer)
    {
        if (NextMove.Id is not (Thrust or Slash) || IsPerformingMove || dealer.CombatId is not uint id) return false;
        var move = NextMove.Id == Thrust ? BlinkThrust : BlinkSlash;
        if (MoveStateMachine?.States.GetValueOrDefault(move) is not MoveState blink) return false;
        _attacker = id;
        SetMoveImmediate(blink, forceTransition: true);
        return true;
    }

    internal async Task PlayBlink(Creature dealer)
    {
        if (Creature.GetCreatureNode()?.Visuals.Body is not EnemyBody body ||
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
