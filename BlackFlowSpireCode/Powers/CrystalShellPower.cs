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
public sealed class CrystalShellPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => ModelDb.Power<HardenedShellPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<HardenedShellPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.CRYSTAL_SHELL.title");
    public override LocString Description => ModLocalization.CreateLocString("POWERS.CRYSTAL_SHELL.description");

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        target == Owner && props.IsPoweredAttack() ? -Math.Clamp(amount, 0, 5) : 0;

    public override Task AfterDamageReceived(MegaCrit.Sts2.Core.GameActions.Multiplayer.PlayerChoiceContext context,
        Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource) =>
        target == Owner && result.Receiver == Owner && props.IsPoweredAttack()
            ? MegaCrit.Sts2.Core.Commands.PowerCmd.ModifyAmount(context, this, -1, Owner, null)
            : Task.CompletedTask;
}
