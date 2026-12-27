using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class GenerousGift : MercifulTouch
{
    public override string SourceEnemyId => "enemy_1221_dzomg_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.GENEROUS_GIFT.name");
    public override int MinInitialHp => 22;

    protected override int Reduction => 4;
    protected override int Damage => 10;
    protected override int Recoil => 8;
    protected override int AttackFrame => 21;
}
