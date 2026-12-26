using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

// An empty magazine has no power stack. Suppliers find the receiver on the monster.
internal interface IEnemyAmmoReceiver
{
    int AmmoCapacity { get; }
    Task SupplyAmmo(Creature source);
}

[RegisterPower]
public sealed class EnemyAmmoPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => ModelDb.Power<ArsenalPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<ArsenalPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.ENEMY_AMMO.title");
    public override LocString Description
    {
        get
        {
            var text = ModLocalization.CreateLocString("POWERS.ENEMY_AMMO.description");
            text.Add("Capacity", IsMutable && Owner?.Monster is IEnemyAmmoReceiver receiver ? receiver.AmmoCapacity : 1);
            return text;
        }
    }
}
