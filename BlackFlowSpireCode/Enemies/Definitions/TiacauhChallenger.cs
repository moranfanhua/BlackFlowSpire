using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class TiacauhChallenger : TiacauhDuelist
{
    public override string SourceEnemyId => "enemy_1098_cchmpn";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.TIACAUH_CHALLENGER.name");
    public override int MinInitialHp => 60;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    protected override int StrikeDamage => 16;
    protected override int StrikeCount => 1;
}
