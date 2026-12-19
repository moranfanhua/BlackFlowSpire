using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Enemies;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class DigestionPower : ModPowerTemplate
{
    private CardModel? _meal;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => ModelDb.Power<SwipePower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<SwipePower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.DIGESTION.title");
    public override LocString Description
    {
        get
        {
            var text = ModLocalization.CreateLocString("POWERS.DIGESTION.description");
            text.Add("Meal", _meal?.Title ?? "");
            return text;
        }
    }
    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        _meal == null ? [] : [HoverTipFactory.FromCard(_meal)];

    internal static async Task Swallow(BlackFlowSpireEnemyModel actor, Creature? victim)
    {
        if (victim?.Player is not { PlayerCombatState: { } state } player ||
            actor.Creature.GetPower<DigestionPower>() != null) return;
        var best = state.DiscardPile.Cards
            .Where(c => c.Type is not (CardType.Status or CardType.Curse) && !c.EnergyCost.CostsX)
            .GroupBy(c => c.EnergyCost.GetResolved()).OrderByDescending(g => g.Key).FirstOrDefault();
        if (best == null) return;
        var card = actor.RunRng.CombatCardSelection.NextItem(best);
        if (card == null) return;

        // Hold the original combat instance outside its pile. Never touch the deck version.
        var meal = (DigestionPower)ModelDb.Power<DigestionPower>().ToMutable();
        meal._meal = card;
        card.RemoveFromCurrentPile();
        await PowerCmd.Apply(new ThrowingPlayerChoiceContext(), meal, actor.Creature, 2, actor.Creature, null);
        if (actor.Creature.GetPower<DigestionPower>() != meal)
        {
            await CardPileCmd.Add(card, PileType.Discard);
            return;
        }
        (actor.Creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("Attack_");
        await Hook.AfterCardChangedPiles(player.RunState, actor.CombatState, card, PileType.Discard, null);
    }

    internal async Task Finish()
    {
        if (_meal is not { } card) return;
        _meal = null;
        var flower = Owner;
        card.RemoveFromState();
        (flower.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("", "Attack_End");
        await PowerCmd.Remove(this);
        await CreatureCmd.Heal(flower, 6);
    }

    internal async Task Rescue()
    {
        if (_meal is not { } card) return;
        _meal = null;
        await PowerCmd.Remove(this);
        if (card.Owner.Creature.IsAlive && card.Pile == null)
            await CardPileCmd.Add(card, PileType.Hand);
    }

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength) =>
        creature == Owner && !wasRemovalPrevented ? Rescue() : Task.CompletedTask;
}
