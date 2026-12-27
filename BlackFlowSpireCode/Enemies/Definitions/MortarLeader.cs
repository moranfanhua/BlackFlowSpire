using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class MortarLeader : MortarGunner
{
    public override string SourceEnemyId => "enemy_1024_mortar_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.MORTAR_LEADER.name");
    public override int MinInitialHp => 55;

    protected override int DirectDamage => 14;
    protected override int SplashDamage => 5;
}
