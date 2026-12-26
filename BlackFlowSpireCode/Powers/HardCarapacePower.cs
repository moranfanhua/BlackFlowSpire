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
public sealed class HardCarapacePower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => ModelDb.Power<HardenedShellPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<HardenedShellPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.HARD_CARAPACE.title");
    public override LocString Description
    {
        get
        {
            var text = ModLocalization.CreateLocString(IsMutable && Owner?.Monster is ArclightMirrorGuard
                ? "POWERS.HARD_CARAPACE.mirror" : "POWERS.HARD_CARAPACE.description");
            text.Add("Reduction", IsMutable ? Amount : 3);
            return text;
        }
    }

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        target == Owner && props.IsPoweredAttack() ? -Math.Clamp(amount, 0, Amount) : 0;
}
