using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class SkilledBrawler : Brawler
{
    public override string SourceEnemyId => "enemy_1056_ganwar_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SKILLED_BRAWLER.name");
    public override int MinInitialHp => 34;
    protected override int Damage => 5;
    protected override int SecondHitCount => 3;
}
