using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class AntiArmorInfantryLeader : AntiArmorInfantry
{
    public override string SourceEnemyId => "enemy_1143_merrpg_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.ANTI_ARMOR_INFANTRY_LEADER.name");
    public override int MinInitialHp => 58;

    protected override int GrenadeDamage => 17;
    protected override int MeleeDamage => 12;
    protected override bool IsLeader => true;
}
