using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class HorrificChef : BloodyChef
{
    public override string SourceEnemyId => "enemy_10048_prtsld_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.HORRIFIC_CHEF.name");
    public override int MinInitialHp => 75;

    protected override int Shield => 10;
    protected override int Damage => 6;
}
