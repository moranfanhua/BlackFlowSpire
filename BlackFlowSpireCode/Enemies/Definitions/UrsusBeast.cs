using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class UrsusBeast : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1108_uterer";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.URSUS_BEAST.name");
    public override int MinInitialHp => 27;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState Bite(string id, int damage, int count) => SingleTargetAttack(id, () => damage, hits: count,
            presentation: attack => attack.WithAttackerAnim("Attack", 12f / 30f).WithHitFx("vfx/vfx_attack_slash"));
        var pounce = Bite("POUNCE_MOVE", 8, 1);
        var gnaw = Bite("GNAW_MOVE", 4, 2);
        pounce.FollowUpState = gnaw;
        gnaw.FollowUpState = pounce;
        return new MonsterMoveStateMachine([pounce, gnaw], pounce);
    }
}
