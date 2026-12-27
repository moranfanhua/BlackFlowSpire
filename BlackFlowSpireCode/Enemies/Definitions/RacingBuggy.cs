using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class RacingBuggy : BeachBuggy
{
    public override string SourceEnemyId => "enemy_1263_durbus_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.RACING_BUGGY.name");
    public override int MinInitialHp => 86;
    public override float DeathAnimLengthOverride => 21f / 30f;
    protected override int BaseDamage => 18;
}
