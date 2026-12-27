using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class MilitaryHound : BlackFlowSpireDisguiseTarget
{

    public override string SourceEnemyId => "enemy_1325_cbgpro";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.MILITARY_HOUND.name");
    public override int MinInitialHp => 24;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        var bite = actor.SingleTargetAttack("BITE_MOVE", () => 7, presentation: attack =>
            attack.WithAttackerAnim("Attack", 14f / 30f).WithHitFx("vfx/vfx_attack_slash"));
        bite.FollowUpState = bite;
        return new MonsterMoveStateMachine([bite], bite);
    }
}
