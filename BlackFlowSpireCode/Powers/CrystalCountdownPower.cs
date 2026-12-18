using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class CrystalCountdownPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => ModelDb.Power<ExplosivePower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<ExplosivePower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.CRYSTAL_COUNTDOWN.title");
    public override LocString Description => ModLocalization.CreateLocString("POWERS.CRYSTAL_COUNTDOWN.description");
}
