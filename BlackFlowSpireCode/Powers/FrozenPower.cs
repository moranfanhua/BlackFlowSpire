using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class FrozenPower : ModPowerTemplate
{
    internal bool Skipping { get; private set; }
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomIconPath => ModelDb.Power<ChainsOfBindingPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<ChainsOfBindingPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.FROZEN.title");
    public override LocString Description => ModLocalization.CreateLocString("POWERS.FROZEN.description");

    public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target,
        decimal amount, Creature? applier, out decimal modifiedAmount)
    {
        bool blocked = target == Owner && amount > 0 && canonicalPower is ColdPower;
        modifiedAmount = blocked ? 0 : amount;
        return blocked;
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Player && participants.Contains(Owner)) Skipping = true;
        return Task.CompletedTask;
    }

    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) =>
        !Skipping || card.Owner.Creature != Owner || autoPlayType != AutoPlayType.None;

    public override Task AfterAutoPrePlayPhaseEnteredLate(PlayerChoiceContext choiceContext, Player player)
    {
        // Let turn setup, draw and automatic plays finish. Each peer marks only this player ready.
        if (Skipping && player.Creature == Owner && Owner.IsAlive)
            CombatManager.Instance.SetReadyToEndTurn(player, canBackOut: false);
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnEndLate(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants) =>
        Skipping && side == CombatSide.Player && participants.Contains(Owner)
            ? PowerCmd.Remove(this) : Task.CompletedTask;
}
