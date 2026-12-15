using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class FlightPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomIconPath => "res://BlackFlowSpire/Images/Collectibles/rogue_6_relic_fight_18.png";
    public override string CustomBigIconPath => CustomIconPath;
    public override LocString Title => BlackFlowSpireLocalization.CreateLocString("POWERS.FLIGHT.title");
    public override LocString Description => BlackFlowSpireLocalization.CreateLocString("POWERS.FLIGHT.description");

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        target == Owner && props.IsPoweredAttack() ? 0.5m : 1m;
}
