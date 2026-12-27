using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class SarkazGrudgebearer : SarkazReserve
{
    public override string SourceEnemyId => "enemy_1074_dbskar";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SARKAZ_GRUDGEBEARER.name");
    public override int MinInitialHp => 32;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    internal const string Curse = "DOUBLE_CURSE_MOVE";

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var wait = StandbyMove();
        var curse = MultiTargetAttack(Curse, () => 8, 2,
            attack => attack.WithAttackerAnim("Attack", 25f / 30f));
        curse.FollowUpState = curse;
        return new MonsterMoveStateMachine([wait, curse], wait);
    }
}
