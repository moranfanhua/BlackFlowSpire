using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class HeterogeneousSlugAlpha : ShelledSlug
{
    public override string SourceEnemyId => "enemy_10126_rkbomb_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.HETEROGENEOUS_SLUG_ALPHA.name");
    public override int MinInitialHp => 30;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override int GuardAmount => 8;
    protected override int AttackAmount => 7;
    internal override int CounterDamage => 3;
}
