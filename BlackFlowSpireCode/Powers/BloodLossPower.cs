using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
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
public sealed class BloodLossPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => ModelDb.Power<RupturePower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<RupturePower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.BLOOD_LOSS.title");
    public override LocString Description => ModLocalization.CreateLocString("POWERS.BLOOD_LOSS.description");

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Player.Creature != Owner || cardPlay.Card.Type != CardType.Attack ||
            !cardPlay.IsFirstInSeries || !Owner.IsAlive || !Owner.Powers.Contains(this)) return;
        Flash();
        await CreatureCmd.Damage(choiceContext, Owner, 1, ValueProp.Unpowered | ValueProp.Unblockable, null, null);
        if (Owner.IsAlive && Owner.Powers.Contains(this)) await PowerCmd.Decrement(this);
    }

    public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants) =>
        side == Owner.Side && participants.Contains(Owner) ? PowerCmd.Decrement(this) : Task.CompletedTask;
}
