using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class CarrionRotPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => ModelDb.Power<PoisonPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<PoisonPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.CARRION_ROT.title");
    public override LocString Description => ModLocalization.CreateLocString("POWERS.CARRION_ROT.description");

    public override PowerInstanceType InstanceType => PowerInstanceType.InstancedPerApplier;

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta) =>
        creature == Owner && delta > 0 ? PowerCmd.Remove(this) : Task.CompletedTask;

    public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != Owner.Side || !participants.Contains(Owner) || !Owner.IsAlive) return;
        Flash();
        await CreatureCmd.Damage(choiceContext, Owner, Amount, ValueProp.Unpowered | ValueProp.Unblockable, null, null);
        if (Owner.IsAlive && Owner.Powers.Contains(this)) await PowerCmd.Decrement(this);
    }
}
