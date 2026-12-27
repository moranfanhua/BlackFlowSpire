using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class TacticalHound : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1140_merhd";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.TACTICAL_HOUND.name");
    public override int MinInitialHp => 26;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var bite = SingleTargetAttack("BITE_MOVE", () => 8, presentation: a => a.WithAttackerAnim("Attack", 12f / 30f));
        var leap = SingleTargetAttack("LEAP_MOVE", () => 5, hits: 2, presentation: a => a.WithAttackerAnim("Attack", 12f / 30f));
        bite.FollowUpState = leap;
        leap.FollowUpState = bite;
        return new MonsterMoveStateMachine([bite, leap], bite);
    }
}
