using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class FireStar : HiddenPerformer
{
    public override string SourceEnemyId => "enemy_10033_cnvbsk_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.FIRE_STAR.name");
    public override int MinInitialHp => 52;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override int Burn => 500;
    protected override MoveState Counter() =>
        AllTargetAttack("COUNTER_MOVE", 12, a => a.WithAttackerAnim("Attack", 0.4f), additionalIntents: [new DebuffIntent()]);
}
