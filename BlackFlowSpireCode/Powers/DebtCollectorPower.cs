using BlackFlowSpire.BattleGauges.Definitions;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class DebtCollectorPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomIconPath => ModelDb.Power<RitualPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<RitualPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.DEBT_COLLECTOR.title");
    public override LocString Description => ModLocalization.CreateLocString("POWERS.DEBT_COLLECTOR.description");

    internal void Collect()
    {
        if (BloodDebtGauge.For(CombatState) is not { Active: false } gauge) return;
        Flash();
        gauge.Add(1);
    }
}
