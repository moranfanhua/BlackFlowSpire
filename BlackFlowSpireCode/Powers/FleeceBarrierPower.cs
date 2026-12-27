using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class FleeceBarrierPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => ModelDb.Power<HardenedShellPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<HardenedShellPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.FLEECE_BARRIER.title");
    public override LocString Description => ModLocalization.CreateLocString("POWERS.FLEECE_BARRIER.description");

    private int _absorbed;

    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
    {
        if (target != Owner || amount <= 0) return amount;
        var absorbed = Math.Min(Amount, (int)amount);
        if (timing == DamagePreviewTiming.None) _absorbed = absorbed;
        return amount - absorbed;
    }

    public override Task AfterModifyingHpLostAfterOsty() =>
        Owner.Monster is Dolly dolly ? dolly.BreakFleece(_absorbed) : Task.CompletedTask;
}
