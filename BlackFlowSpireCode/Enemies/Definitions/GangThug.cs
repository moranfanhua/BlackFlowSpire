using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class GangThug : BlackFlowSpireGangEnemy
{
    public override string SourceEnemyId => "enemy_1353_esabr";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.GANG_THUG.name");
    public override int MinInitialHp => 34;
    internal override int Capacity => 10;
    protected override int Charge => 5;
    protected override int Damage => 8;
    protected override int AttackFrame => 12;
    protected override int OverloadDamage => 5;
    protected override int OverloadHits => 3;
    protected override int OverloadBlock => 8;
}
