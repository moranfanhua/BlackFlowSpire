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

public abstract class TwinKnight : BlackFlowSpireDisguiseTarget
{
    private bool _avenging;

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (_avenging || wasRemovalPrevented || !Creature.IsAlive || creature.Monster is not TwinKnight other ||
            other.GetType() == GetType()) return Task.CompletedTask;
        _avenging = true;
        return PowerCmd.Apply<StrengthPower>(choiceContext, Creature, 4, Creature, null);
    }
}

[RegisterMonster]
public sealed class CorruptedKnight : TwinKnight
{
    public override string SourceEnemyId => "enemy_1513_dekght";
    public override EnemyRank Rank => EnemyRank.Boss;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.CORRUPTED_KNIGHT.name");
    public override int MinInitialHp => 140;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override float DeathAnimLengthOverride => 80f / 30f;

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        var sweep = actor.AdjacentSplashAttack("SWEEP_MOVE", () => 13, () => 6, a => a.WithAttackerAnim("Attack", 1.1f));
        var charge = new MoveState("CHARGE_MOVE", _ => Task.CompletedTask, new BuffIntent());
        var slam = actor.AdjacentSplashAttack("SLAM_MOVE", () => 24, () => 10, a => a.WithAttackerAnim("Attack", 1.1f));
        sweep.FollowUpState = charge;
        charge.FollowUpState = slam;
        slam.FollowUpState = sweep;
        return new MonsterMoveStateMachine([sweep, charge, slam], sweep);
    }
}
