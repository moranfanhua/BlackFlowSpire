using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class CabbageGrass : CabbageSeed
{
    public override string SourceEnemyId => "enemy_10065_ftzlc_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.CABBAGE_GRASS.name");
    public override int MinInitialHp => 26;
    protected override int RamDamage => 7;
    protected override int ExplosionDamage => 10;
    internal const int BurnInjury = 350;
}
