using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class HereticElbert : Elbert
{
    public override string SourceEnemyId => "enemy_2144_shwks2";
    public override EnemyRank Rank => EnemyRank.Boss;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.HERETIC_ELBERT.name");
    public override int MinInitialHp => 210;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override int CurseDamage => 14;
    protected override int BlinkBlock => 18;
    protected override int BlinkFrames => 20;
    protected override int BurstDamage => 16;
    protected override int StaffStrength => 3;
    internal override bool IncreasingFirebrand => true;
}
