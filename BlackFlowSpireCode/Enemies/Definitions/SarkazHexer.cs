using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class SarkazHexer : SarkazReserve
{
    public override string SourceEnemyId => "enemy_1074_dbskar_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SARKAZ_HEXER.name");
    public override int MinInitialHp => 40;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    internal const string Curse = "DOUBLE_CURSE_MOVE";

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var wait = StandbyMove();
        var curse = MultiTargetAttack(Curse, () => 10, 2,
            attack => attack.WithAttackerAnim("Attack", 25f / 30f));
        curse.FollowUpState = curse;
        return new MonsterMoveStateMachine([wait, curse], wait);
    }
}
