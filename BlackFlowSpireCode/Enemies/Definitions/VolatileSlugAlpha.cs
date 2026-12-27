using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class VolatileSlugAlpha : VolatileSlug
{
    public override string SourceEnemyId => "enemy_1021_bslime_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.VOLATILE_SLUG_ALPHA.name");
    public override int MinInitialHp => 22;
    protected override int BiteDamage => 6;
    protected override int ExplosionDamage => 12;
}
