using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class FrostSlugAlpha : FrostSlug
{
    public override string SourceEnemyId => "enemy_1067_snslime_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.FROST_SLUG_ALPHA.name");
    public override int MinInitialHp => 21;
    protected override int Damage => 6;
}
