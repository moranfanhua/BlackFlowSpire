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
public sealed class LondiniumCannon : BlackFlowSpireDisguiseTarget
{
    public override string SourceEnemyId => "enemy_1273_stmgun";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.LONDINIUM_CANNON.name");
    public override int MinInitialHp => 58;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        var aim = new MoveState("AIM_MOVE", _ =>
            CreatureCmd.GainBlock(actor.Creature, 6, ValueProp.Unpowered, null), new DefendIntent());
        var shell = actor.AllTargetAttack("SHELL_MOVE", 14, a => a.WithAttackerAnim("Attack", 1f / 30f));
        var shot = actor.SingleTargetAttack("SHOT_MOVE", () => 9,
            presentation: a => a.WithAttackerAnim("Attack", 1f / 30f));
        aim.FollowUpState = shell;
        shell.FollowUpState = shot;
        shot.FollowUpState = aim;
        return new MonsterMoveStateMachine([aim, shell, shot], aim);
    }
}
