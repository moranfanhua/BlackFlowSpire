using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class TiacauhChampion : TiacauhDuelist
{
    public override string SourceEnemyId => "enemy_1098_cchmpn_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.TIACAUH_CHAMPION.name");
    public override int MinInitialHp => 80;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    protected override int StrikeDamage => 8;
    protected override int StrikeCount => 2;
}
