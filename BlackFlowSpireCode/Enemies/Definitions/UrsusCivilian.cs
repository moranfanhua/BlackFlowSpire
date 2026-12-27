using BlackFlowSpire.Abstract.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class UrsusCivilian : BlackFlowSpireDisguiseTarget
{
    public override string SourceEnemyId => "enemy_3001_upeopl";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.URSUS_CIVILIAN.name");
    public override int MinInitialHp => 18;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override bool ShouldAllowHitting(Creature creature) => creature != Creature;
    public override bool ShouldAllowTargeting(Creature target) => target != Creature;

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        var wait = new MoveState("CIVILIAN_WAIT_MOVE", _ => Task.CompletedTask, new SleepIntent());
        wait.FollowUpState = wait;
        return new MonsterMoveStateMachine([wait], wait);
    }
}
