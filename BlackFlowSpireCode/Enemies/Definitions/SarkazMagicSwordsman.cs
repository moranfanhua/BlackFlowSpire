using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class SarkazMagicSwordsman : BlackFlowSpireDisguiseTarget
{
    internal const string Slash = "MAGIC_SLASH_MOVE";
    public override string SourceEnemyId => "enemy_1075_dmgswd";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SARKAZ_MAGIC_SWORDSMAN.name");
    public override int MinInitialHp => 36;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override NCreatureVisuals TryCreateCreatureVisuals()
    {
        var visuals = base.TryCreateCreatureVisuals();
        // Reserve a row for the standby eye below the native intent and damage label.
        visuals.GetNode<Marker2D>("IntentPos").Position += Vector2.Up * 56;
        SarkazVisuals.SetEye(visuals, awake: false);
        return visuals;
    }

    protected internal override Task EnterDisguise(BlackFlowSpireEnemyModel actor) =>
        PowerCmd.Apply<SarkazStandbyPower>(new ThrowingPlayerChoiceContext(), actor.Creature, 1, actor.Creature, null);

    protected internal override Task LeaveDisguise(BlackFlowSpireEnemyModel actor) =>
        actor.Creature.GetPower<SarkazStandbyPower>() is { } standby ? PowerCmd.Remove(standby) : Task.CompletedTask;

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        var wait = new MoveState("STANDBY_MOVE", _ => Task.CompletedTask, new SleepIntent());
        var slash = actor.SingleTargetAttack(Slash, () => 10, presentation: SarkazVisuals.Slash);
        var wave = new MoveState("SWORD_WAVE_MOVE", _ =>
        {
            var attack = DamageCmd.Attack(7).FromMonster(actor);
            SarkazVisuals.Slash(attack);
            return attack.Execute(null);
        }, new SingleAttackIntent(7));
        wait.FollowUpState = wait;
        slash.FollowUpState = wave;
        wave.FollowUpState = slash;
        return new MonsterMoveStateMachine([wait, slash, wave], wait);
    }
}
