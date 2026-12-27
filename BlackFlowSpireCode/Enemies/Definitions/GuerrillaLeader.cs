using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class GuerrillaLeader : GuerrillaFighter
{
    public override string SourceEnemyId => "enemy_1078_sotisc_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.GUERRILLA_LEADER.name");
    public override int MinInitialHp => 44;
    protected override int Damage => 11;
    protected override int PursuitDamage => 5;
}
