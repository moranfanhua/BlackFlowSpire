using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class HoundPro : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1000_gopro_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.HOUND_PRO.name");
    public override int MinInitialHp => 32;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var bite = SingleTargetAttack("BITE_MOVE", () => 5, hits: 2, presentation: a => a.WithAttackerAnim("Attack", 0.35f));
        var pounce = SingleTargetAttack("POUNCE_MOVE", () => 12, hits: 1, presentation: a => a.WithAttackerAnim("Attack", 0.35f));
        bite.FollowUpState = pounce;
        pounce.FollowUpState = bite;
        return new MonsterMoveStateMachine([bite, pounce], bite);
    }
}
