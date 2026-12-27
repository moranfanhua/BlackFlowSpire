using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class BurnBurstPower : BlackFlowSpireElementalBurstPower
{
    internal override InjuryKind Injury => InjuryKind.Burn;
    public override string CustomIconPath => ModelDb.Power<DemonFormPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<DemonFormPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.BURN_BURST.title");
    public override LocString Description => ModLocalization.CreateLocString("POWERS.BURN_BURST.description");

    protected override Task OnBurstStarted() =>
        Burn(new ThrowingPlayerChoiceContext(), 6);

    protected override Task TickBurst(PlayerChoiceContext context) => Burn(context, 2);

    private Task Burn(PlayerChoiceContext context, int damage)
    {
        Flash();
        return CreatureCmd.Damage(context, Owner, damage, ValueProp.Unpowered | ValueProp.Unblockable, null, null);
    }
}
