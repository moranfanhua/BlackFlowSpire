using BlackFlowSpire.Ui.Common;
using BlackFlowSpire.Combat;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class PreyMarkPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomIconPath => ModelDb.Power<VulnerablePower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<VulnerablePower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.PREY_MARK.title");
    public override PowerInstanceType InstanceType => PowerInstanceType.InstancedPerApplier;
    public override LocString Description => ModLocalization.CreateLocString("POWERS.PREY_MARK.description");

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        target == Owner && dealer != null && dealer == Applier && props.IsPoweredAttack() ? 3 : 0;

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength) =>
        !wasRemovalPrevented && creature == Applier ? PowerCmd.Remove(this) : Task.CompletedTask;
}
