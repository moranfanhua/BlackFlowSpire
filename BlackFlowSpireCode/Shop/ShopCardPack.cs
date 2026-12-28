using BlackFlowSpire.Parts;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Recruitment;
using System.Text.Json;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Shop;

internal static class ShopCardPack
{

    public static string TextKey(BlackFlowSpireShopOfferKind kind) => "UI.SHOP.OFFER." + (kind switch
    {
        BlackFlowSpireShopOfferKind.ColorlessPack => "COLORLESS_PACK",
        BlackFlowSpireShopOfferKind.AttackPack => "ATTACK_PACK",
        BlackFlowSpireShopOfferKind.SkillPack => "SKILL_PACK",
        BlackFlowSpireShopOfferKind.PowerPack => "POWER_PACK",
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    });

    public static CardCreationOptions CreateBattleOptions(Player player, BlackFlowSpireShopOfferKind kind, RoomType roomType) =>
        CreateOptions(player, kind, player.PlayerRng.Rewards, roomType);

    private static CardCreationOptions CreateOptions(Player player, BlackFlowSpireShopOfferKind kind, Rng rng, RoomType roomType)
    {
        CardType? type = kind switch
        {
            BlackFlowSpireShopOfferKind.AttackPack => CardType.Attack,
            BlackFlowSpireShopOfferKind.SkillPack => CardType.Skill,
            BlackFlowSpireShopOfferKind.PowerPack => CardType.Power,
            BlackFlowSpireShopOfferKind.ColorlessPack => null,
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        bool colorless = kind == BlackFlowSpireShopOfferKind.ColorlessPack;
        var pool = colorless ? ModelDb.CardPool<ColorlessCardPool>() : player.Character.CardPool;
        var roomOptions = CardCreationOptions.ForRoom(player, roomType);
        var options = new CardCreationOptions([pool], roomOptions.Source, roomOptions.RarityOdds,
                card => card.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare
                    && (!type.HasValue || card.Type == type.Value)
                    && (!colorless || card.Pool.IsColorless))
            .WithFlags(CardCreationFlags.IsCardReward | CardCreationFlags.NoUpgradeRoll | CardCreationFlags.NoModifyHooks)
            .WithRngOverride(rng);
        if (colorless) options.WithFlags(CardCreationFlags.NoCardPoolModifications);
        if (roomType != RoomType.Shop)
            options.WithFlags(CardCreationFlags.IsFromCombat | CardCreationFlags.NoRarityModification);

        return Hook.ModifyCardRewardCreationOptions(player.RunState, player, options);
    }

    public static IEnumerable<CardModel> GetPossibleCards(Player player, CardCreationOptions options) =>
        options.GetPossibleCards(player).Where(card => card.IsAllowedInRun(player.RunState)).DistinctBy(card => card.Id);

    internal static JsonElement[] DrawRecruitPool(Player player, BlackFlowSpireShopOfferKind kind, RoomType room)
    {
        var rng = room == RoomType.Shop ? player.PlayerRng.Shops : player.PlayerRng.Rewards;
        var options = CreateOptions(player, kind, rng, room);
        var pool = GetPossibleCards(player, options).Where(c => RecruitOffer.Matches(kind, c)).ToLookup(c => c.Rarity);
        var run = (RunState)player.RunState;
        List<CardCreationResult> results = [];
        List<CardModel> originals = [];
        try
        {
            // Sample with replacement. The native batch factory blacklists previous draws
            // and a rarity roll would advance encounter odds.
            foreach (var tier in new[] { CardRarity.Common, CardRarity.Uncommon, CardRarity.Rare })
            {
                foreach (var model in RecruitRules.DrawTier(pool[tier].ToArray(), n => (options.RngOverride ?? rng).NextInt(n)))
                {
                    var card = run.CreateCard(model, player);
                    originals.Add(card);
                    results.Add(new(card));
                }
            }
            if (results.Count > 0) Hook.ModifyMerchantCardCreationResults(run, player, results);
            return results.Select(r => BlackFlowSpireGenerationService.CaptureCard(r.Card)).ToArray();
        }
        finally
        {
            foreach (var card in originals.Concat(results.Select(r => r.Card)).Distinct())
                if (run.ContainsCard(card) && card.Pile == null) run.RemoveCard(card);
        }
    }

}
