using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class EnergyLockPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => ModelDb.Power<SlowPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<SlowPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.ENERGY_LOCK.title");
    public override LocString Description => ModLocalization.CreateLocString("POWERS.ENERGY_LOCK.description");

    public override async Task AfterEnergyReset(Player player)
    {
        if (player.Creature != Owner || player.PlayerCombatState is not { } state) return;
        // The player may have carried energy over into this turn.
        var loss = Math.Clamp(Math.Min(state.Energy, state.MaxEnergy), 0, Amount);
        if (loss > 0) await PlayerCmd.LoseEnergy(loss, player);
        await PowerCmd.Remove(this);
    }
}
