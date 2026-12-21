using BlackFlowSpire.BattleDevices.Definitions;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class GoldBarProgressPower : ModPowerTemplate
{
    private const int Required = 5;
    private int _count;
    public override bool OwnerIsSecondaryEnemy => true;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override int DisplayAmount => _count;
    public override string CustomIconPath => ModelDb.Power<SwipePower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<SwipePower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.GOLD_BAR.title");
    public override LocString Description
    {
        get
        {
            var text = ModLocalization.CreateLocString("POWERS.GOLD_BAR.description");
            text.Add("Count", _count);
            text.Add("Required", Required);
            return text;
        }
    }

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power,
        decimal amount, Creature? applier, CardModel? cardSource)
    {
        // Classify the actual delta: negative Strength counts, expiring Weak does not.
        if (power.Owner != Owner || _count >= Required || amount == 0 ||
            (applier ?? cardSource?.Owner.Creature)?.Side != CombatSide.Player ||
            power.GetTypeForAmount(amount) != PowerType.Debuff) return;
        _count++;
        InvokeDisplayAmountChanged();
        Flash();
        if (_count == Required) await GoldBarDevice.Secure(Owner);
    }
}
