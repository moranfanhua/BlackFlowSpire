using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class EliteFamilyCaster : FamilyCaster
{
    public override string SourceEnemyId => "enemy_1280_sgmag_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.ELITE_FAMILY_CASTER.name");
    public override int MinInitialHp => 40;
    protected override int Debt => 2;
    protected override int Damage => 9;
    protected override int ReckoningDamage => 12;
    protected override bool OpensWithAttack => true;
}
