using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public class Brawler : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1056_ganwar";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.BRAWLER.name");
    public override int MinInitialHp => 26;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected virtual int Damage => 4;
    protected virtual int SecondHitCount => 2;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState Punch(string id, int hits) => SingleTargetAttack(id, () => Damage, hits: hits,
            presentation: attack => attack.WithAttackerAnim("Attack", 4f / 30f));
        var first = Punch("PUNCH_MOVE", 2);
        var second = Punch("COMBO_MOVE", SecondHitCount);
        first.FollowUpState = second;
        second.FollowUpState = first;
        return new MonsterMoveStateMachine([first, second], first);
    }
}
