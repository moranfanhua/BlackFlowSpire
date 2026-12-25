using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class PolarResistancePower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomIconPath => ModelDb.Power<ArtifactPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<ArtifactPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.POLAR_RESISTANCE.title");
    public override LocString Description => ModLocalization.CreateLocString("POWERS.POLAR_RESISTANCE.description");

    public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target,
        decimal amount, Creature? applier, out decimal modifiedAmount)
    {
        bool blocked = target == Owner && amount > 0 && PlunderPower.IsControl(canonicalPower);
        modifiedAmount = blocked ? 0 : amount;
        return blocked;
    }

    public override Task AfterModifyingPowerAmountReceived(PowerModel power) => Consume();

    internal Task Consume()
    {
        Flash();
        return PowerCmd.Remove(this);
    }
}
