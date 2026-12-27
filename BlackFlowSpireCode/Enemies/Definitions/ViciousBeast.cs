using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class ViciousBeast : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1311_mhkryk_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.VICIOUS_BEAST.name");
    public override int MinInitialHp => 46;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        // No shell-bearing prey appears on floor four. Both bites use the unarmored form.
        static void Bite(AttackCommand attack) => attack.WithAttackerAnim("Attack", 18f / 30f);
        var opening = SingleTargetAttack("BITE_MOVE", () => 7, presentation: Bite);
        var rend = SingleTargetAttack("REND_MOVE", () => 12, presentation: Bite);
        opening.FollowUpState = rend;
        rend.FollowUpState = rend;
        return new MonsterMoveStateMachine([opening, rend], opening);
    }
}
