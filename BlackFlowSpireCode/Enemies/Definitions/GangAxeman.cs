using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class GangAxeman : BlackFlowSpireGangEnemy
{
    public override string SourceEnemyId => "enemy_1357_erob";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.GANG_AXEMAN.name");
    public override int MinInitialHp => 55;
    internal override int Capacity => 20;
    protected override int Charge => 6;
    protected override int Damage => 12;
    protected override int AttackFrame => 40;
    protected override int OverloadDamage => 22;

    protected override int CollectEnergy(GangEnergyPower power)
    {
        int gained = Charge;
        foreach (var ally in power.Owner.CombatState!.Enemies.OrderBy(c => c.CombatId))
            if (ally != power.Owner && ally.IsAlive && ally.GetPower<GangEnergyPower>() is { } donor)
                gained += donor.Drain(2);
        return gained;
    }
}
