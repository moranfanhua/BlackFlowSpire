using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class CrownGuardPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomIconPath => ModelDb.Power<HardenedShellPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<HardenedShellPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.CROWN_GUARD.title");
    public override LocString Description => ModLocalization.CreateLocString("POWERS.CROWN_GUARD.description");

    private CardModel? _guardedCard;

    private bool Guards(Creature? target, ValueProp props, CardModel? card) =>
        target == Owner && props.IsPoweredAttack() && card?.Type == CardType.Attack &&
        (_guardedCard == null || _guardedCard == card);

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        Guards(target, props, cardSource) ? 0.25m : 1m;

    // Damage previews must not consume the guard. Keep it for every hit of the actual card.
    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (Guards(target, props, cardSource)) _guardedCard = cardSource;
        return Task.CompletedTask;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        cardPlay.Card == _guardedCard && cardPlay.IsLastInSeries ? PowerCmd.Remove(this) : Task.CompletedTask;

    public override Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command) =>
        command.CardPlay == null && _guardedCard != null && command.ModelSource == _guardedCard
            ? PowerCmd.Remove(this) : Task.CompletedTask;
}
