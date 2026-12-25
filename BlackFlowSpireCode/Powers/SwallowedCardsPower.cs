using BlackFlowSpire.Enemies;
using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class SwallowedCardsPower : ModPowerTemplate
{
    private CardModel[] _cards = [];
    private PileType _returnPile;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => ModelDb.Power<SwipePower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<SwipePower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.SWALLOWED_CARDS.title");
    public override LocString Description => ModLocalization.CreateLocString("POWERS.SWALLOWED_CARDS.description");
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => _cards.Select(c => HoverTipFactory.FromCard(c));

    internal static async Task Take(WitheredDevourer actor, CardModel[] cards, PileType returnPile)
    {
        var enemy = actor.Creature;
        if (!enemy.IsAlive || enemy.GetPower<SwallowedCardsPower>() != null) return;
        var meal = (SwallowedCardsPower)ModelDb.Power<SwallowedCardsPower>().ToMutable();
        meal._returnPile = returnPile;
        meal._cards = cards;
        var sources = cards.Select(c => c.Pile!.Type).ToArray();
        foreach (var card in cards)
        {
            var node = NCard.FindOnTable(card);
            card.RemoveFromCurrentPile();
            if (node != null && NCombatRoom.Instance?.Ui.Hand is { } hand && hand.IsAncestorOf(node))
            {
                hand.Remove(card);
                node.QueueFreeSafely();
            }
        }

        await PowerCmd.Apply(new ThrowingPlayerChoiceContext(), meal, enemy, cards.Length, enemy, null);
        if (enemy.GetPower<SwallowedCardsPower>() != meal)
        {
            await meal.ReturnCards();
            return;
        }
        (enemy.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("Full_");
        for (int i = 0; i < cards.Length; i++)
            await Hook.AfterCardChangedPiles(cards[i].Owner.RunState, actor.CombatState, cards[i], sources[i], null);
    }

    private async Task ReturnCards()
    {
        var cards = _cards;
        _cards = [];
        foreach (var card in cards)
        {
            if (!card.Owner.Creature.IsAlive || card.Pile != null || card.Owner.PlayerCombatState is not { } state)
                continue;
            // CardPileCmd rejects combat piles once the final enemy dies. Restore ownership
            // silently for cleanup without triggering card effects during settlement.
            if (CombatManager.Instance.IsEnding)
                (_returnPile == PileType.Hand ? state.Hand : state.DiscardPile).AddInternal(card, silent: true);
            else
                await CardPileCmd.Add(card, _returnPile);
        }
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        if (oldOwner.IsAlive) (oldOwner.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("");
        return ReturnCards();
    }

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength) =>
        creature == Owner && !wasRemovalPrevented ? PowerCmd.Remove(this) : Task.CompletedTask;
}
