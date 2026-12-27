using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class GangShooter : BlackFlowSpireGangEnemy
{
    public override string SourceEnemyId => "enemy_1356_egun";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.GANG_SHOOTER.name");
    public override int MinInitialHp => 32;
    internal override int Capacity => 20;
    protected override int Charge => 10;
    protected override int Damage => 8;
    protected override int AttackFrame => 13;
    protected override int OverloadDamage => 4;
    protected override int OverloadHits => 3;

    protected override void AnimateOverload(AttackCommand attack) =>
        attack.WithAttackerAnim("Skill", 8f / 30f).OnlyPlayAnimOnce();
}
