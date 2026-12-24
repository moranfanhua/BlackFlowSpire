using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Commands.Builders;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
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
public sealed class ColdPower : ModPowerTemplate
{
    internal sealed class ChillIntent : DebuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.YETI_CASTER.chill");
    }

    internal static Task ChillTargets(PlayerChoiceContext context, AttackCommand command, Creature source)
    {
        var victims = command.Results.SelectMany(hit => hit).Select(r => r.Receiver)
            .Where(c => c.IsAlive && c.IsPlayer && !c.HasPower<FrozenPower>()).Distinct().OrderBy(c => c.CombatId);
        return PowerCmd.Apply<ColdPower>(context, victims, 1, source, null);
    }

    private ColdDuration _duration;
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => ModelDb.Power<SlowPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<SlowPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.COLD.title");
    public override LocString Description
    {
        get
        {
            var text = ModLocalization.CreateLocString("POWERS.COLD.description");
            text.Add("Turns", IsMutable ? _duration.Remaining : ColdDuration.FullTurns);
            return text;
        }
    }

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power,
        decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (power != this || amount <= 0 || !Owner.IsAlive) return;
        _duration.Refresh();
        if (Amount < ColdDuration.FreezeThreshold) return;
        var target = Owner;
        await PowerCmd.Remove(this);
        await PowerCmd.Apply<FrozenPower>(choiceContext, target, 1, applier, cardSource);
    }

    public override bool TryModifyEnergyCostInCombatLate(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (card.Owner.Creature != Owner || card.Type != CardType.Attack || card.EnergyCost.CostsX ||
            originalCost < 0 || CombatManager.Instance.History.CardPlaysStarted.Any(e =>
                e.Actor == Owner && e.HappenedThisTurn(CombatState) && !e.CardPlay.IsAutoPlay &&
                e.CardPlay.Card.Type == CardType.Attack && !e.CardPlay.Card.EnergyCost.CostsX)) return false;
        modifiedCost++;
        return true;
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Player && participants.Contains(Owner)) _duration.StartTurn();
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants) =>
        side == CombatSide.Player && participants.Contains(Owner) && _duration.EndTurn()
            ? PowerCmd.Remove(this) : Task.CompletedTask;
}
