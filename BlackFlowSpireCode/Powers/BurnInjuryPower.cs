using BlackFlowSpire.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class BurnInjuryPower : BlackFlowSpireElementalInjuryPower
{
    public override string CustomIconPath => ModelDb.Power<FlameBarrierPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<FlameBarrierPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.BURN_INJURY.title");
    public override LocString Description
    {
        get
        {
            var text = ModLocalization.CreateLocString("POWERS.BURN_INJURY.description");
            text.Add("Threshold", IsMutable && Owner != null ? Threshold(Owner) : ElementalInjuryRules.Threshold(false));
            return text;
        }
    }

    protected override Task StartBurst(PlayerChoiceContext context, Creature? applier, CardModel? card) =>
        PowerCmd.Apply<BurnBurstPower>(context, Owner, 3, applier, card);
}
