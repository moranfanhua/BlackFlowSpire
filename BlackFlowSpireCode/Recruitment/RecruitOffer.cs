using System.Text.Json;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Persistence;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace BlackFlowSpire.Recruitment;

internal sealed record RecruitEntry(RecruitDecision Decision, CardModel Card, CardModel Preview,
    RecruitPrice Price, bool Affordable)
{
    internal bool IsDirectUpgrade => Decision.ExpectedDirectUpgrade;
    internal int? DeckIndex => Decision.Action == RecruitAction.UpgradeDeckCard ? Decision.Index : null;
    internal CardRarity Rarity => Card.Rarity;
}

internal sealed record RecruitOffer(int Hope, IReadOnlyList<RecruitEntry> Entries)
{
    internal static bool Matches(BlackFlowSpireShopOfferKind pack, CardModel card) => pack switch
    {
        BlackFlowSpireShopOfferKind.AttackPack => card.Type == CardType.Attack,
        BlackFlowSpireShopOfferKind.SkillPack => card.Type == CardType.Skill,
        BlackFlowSpireShopOfferKind.PowerPack => card.Type == CardType.Power,
        BlackFlowSpireShopOfferKind.ColorlessPack => card.Pool.IsColorless,
        _ => false
    };

    internal static bool CanAdvance(BlackFlowSpireShopOfferKind kind, CardModel card) =>
        card.Rarity is CardRarity.Basic or CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare
        && !card.IsUpgraded && card.IsUpgradable && Matches(kind, card);

    internal static SerializableCard Read(JsonElement value) =>
        value.Deserialize<SerializableCard>(JsonSerializationUtility.Options)
        ?? throw new InvalidDataException("Missing recruit card.");

    private static CardModel Copy(JsonElement saved, Player player)
    {
        var card = CardModel.FromSerializable(Read(saved));
        card.Owner = player;
        return card;
    }

    internal static RecruitOffer Build(BlackFlowSpireRunData data, Player player, RecruitTicket ticket)
    {
        var hope = data.GetHope(player.NetId).Balance;
        List<RecruitEntry> entries = [];
        if (ticket.Consumed || ticket.PlayerId != player.NetId) return new(hope, entries);
        var deck = player.Deck.Cards;
        for (int i = 0; i < deck.Count; i++)
        {
            var card = deck[i];
            if (card.Owner != player || !CanAdvance(ticket.Kind, card)) continue;
            Add(RecruitAction.UpgradeDeckCard, i, BlackFlowSpireGenerationService.CaptureCard(card));
        }
        for (int i = 0; i < ticket.Cards.Length; i++)
            Add(RecruitAction.NewCard, i, ticket.Cards[i]);
        return new(hope, entries);

        void Add(RecruitAction action, int index, JsonElement saved)
        {
            var card = Copy(saved, player);
            if (!Matches(ticket.Kind, card)) return;
            bool upgrade = action == RecruitAction.UpgradeDeckCard;
            RecruitTier? tier = card.Rarity switch
            {
                CardRarity.Basic when upgrade => RecruitTier.Basic,
                CardRarity.Common => RecruitTier.Common,
                CardRarity.Uncommon => RecruitTier.Uncommon,
                CardRarity.Rare => RecruitTier.Rare,
                _ => null
            };
            if (!tier.HasValue) return;
            var price = RecruitRules.Quote(data.Squad.Current, ticket.Kind, action, tier.Value, ticket.Temporary);
            bool direct = !upgrade && CanDirectUpgrade(data, ticket, card);
            var preview = card;
            if (upgrade || direct)
            {
                preview = Copy(saved, player);
                preview.UpgradeInternal(silent: true);
                preview.FinalizeUpgradeInternal();
            }
            var decision = new RecruitDecision(ticket.Source, ticket.SourceId, action, index,
                saved.GetRawText(), price.HopeCost, direct);
            entries.Add(new(decision, card, preview, price, hope >= price.HopeCost));
        }
    }

    internal static bool CanDirectUpgrade(BlackFlowSpireRunData data, RecruitTicket ticket, CardModel card) =>
        !card.IsUpgraded && card.IsUpgradable && Matches(ticket.Kind, card)
        && data.Squad.CanUpgradeRecruit(ticket.PlayerId, ticket.Kind, card.Rarity is CardRarity.Uncommon or CardRarity.Rare);
}
