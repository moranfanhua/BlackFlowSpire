using BlackFlowSpire.Multiplayer;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Runtime;
using BlackFlowSpire.Shop;
using BlackFlowSpire.Ui.Common;
using BlackFlowSpire.Ui.Rewards;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Runs.History;

namespace BlackFlowSpire.Combat;

internal sealed class BlackFlowSpireBattleCardPackReward(Player player, BlackFlowSpireShopOfferKind kind, CardCreationOptions options,
    IReadOnlySet<CardRarity> available, CardModel cardStyle, RoomType roomType)
    : Reward(player)
{
    internal const int StashOption = -2;
    internal static readonly (CardRarity? Rarity, int Cost)[] Choices =
        [(null, 0), (CardRarity.Common, 0), (CardRarity.Uncommon, 2), (CardRarity.Rare, 6)];

    internal static (CardRarity? Rarity, int Cost)[] Quote(RunState run, BlackFlowSpireShopOfferKind pack)
    {
        if (Squads.Runtime.SquadService.Current(run) is not { } squad) return Choices;
        var costs = squad.RecruitCosts(pack);
        return Choices.Select(choice => (choice.Rarity, choice.Rarity switch
        {
            CardRarity.Uncommon => costs.Uncommon,
            CardRarity.Rare => costs.Rare,
            _ => choice.Cost
        })).ToArray();
    }

    private (int Index, List<CardCreationResult> Cards)? _opened;

    protected override RewardType RewardType => RewardType.Card;
    protected override string IconPath => ImageHelper.GetImagePath("ui/reward_screen/reward_icon_card.png");
    public override int RewardsSetIndex => 5;
    public override bool IsPopulated => true;
    private string TextKey => ShopCardPack.TextKey(kind);
    public override LocString Description => ModLocalization.CreateLocString(TextKey + ".title");
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [new HoverTip(Description, ModLocalization.CreateLocString(TextKey + ".description"))];

    public static BlackFlowSpireBattleCardPackReward? Draw(Player player, RoomType roomType, string encounter)
    {
        var run = (RunState)player.RunState;
        var squad = BlackFlowSpireGenerationService.TeamData(run).Squad;
        if (squad.Current?.Specialty != BlackFlowSpireShopOfferKind.ColorlessPack)
            return DrawOriginal()?.Reward;

        var map = BlackFlowSpireGenerationService.GetOrGenerate(run);
        var step = BlackFlowSpireGenerationService.GetProgress(run).StepsTaken;
        var battle = FormattableString.Invariant($"{map.Seed}/{map.ActIndex}/{map.IsPortal}/{map.PositionNodeId}/{step}/{encounter}");
        // Rebuilding a reward screen must not advance the player's native reward RNG again.
        if (squad.LastBattleTickets.TryGetValue(player.NetId, out var saved) && saved.Battle == battle)
            return Create(saved.Kind) ?? DrawOriginal()?.Reward;
        if (DrawOriginal() is not { } original) return null;
        BlackFlowSpireBattleCardPackReward? colorless = null;
        var result = squad.ResolveTicket(map, battle, player.NetId, original.Kind,
            () => (colorless = Create(BlackFlowSpireShopOfferKind.ColorlessPack)) != null);
        BlackFlowSpireGenerationService.SaveTeamChange(run);
        return result == original.Kind ? original.Reward : colorless;

        (BlackFlowSpireShopOfferKind Kind, BlackFlowSpireBattleCardPackReward Reward)? DrawOriginal()
        {
            List<BlackFlowSpireShopOfferKind> kinds = [BlackFlowSpireShopOfferKind.PowerPack,
                BlackFlowSpireShopOfferKind.SkillPack, BlackFlowSpireShopOfferKind.AttackPack];
            while (kinds.Count > 0)
            {
                var index = player.PlayerRng.Rewards.NextInt(kinds.Count);
                var pack = kinds[index];
                if (Create(pack) is { } reward) return (pack, reward);
                kinds.RemoveAt(index);
            }
            return null;
        }

        BlackFlowSpireBattleCardPackReward? Create(BlackFlowSpireShopOfferKind pack)
        {
            var creation = ShopCardPack.CreateBattleOptions(player, pack, roomType);
            var pool = ShopCardPack.GetPossibleCards(player, creation).ToArray();
            return pool.Length == 0 ? null : new BlackFlowSpireBattleCardPackReward(player, pack, creation,
                pool.Select(card => card.Rarity).ToHashSet(), pool[0], roomType);
        }
    }

    public override void Populate() { }

    protected override async Task<bool> OnSelect()
    {
        var run = (RunState)Player.RunState;
        var choices = Quote(run, kind);
        var (choiceId, index) = await CardPackSelection.ChooseIndex(Player,
            () => BlackFlowSpireCardPackRarityScreen.Choose(Player, TextKey, choices, available, _opened?.Index, cardStyle, canStash: true));
        if (index == StashOption)
        {
            if (!StashedTicketService.TryStash(run, Player, kind, roomType, _opened)) return false;
            if (_opened is { } stashed)
                foreach (var candidate in stashed.Cards) run.RemoveCard(candidate.Card);
            _opened = null;
            await StashedTicketService.SaveBattleTicket(run);
            return true;
        }
        if (index is not int option || option < 0 || option >= choices.Length) return false;
        if (_opened is { } opened && opened.Index != option) return false;
        var (rarity, cost) = choices[option];
        if (rarity is { } fixedRarity && !available.Contains(fixedRarity)) return false;
        var cards = _opened?.Cards;
        if (cards == null)
        {
            if (!await TeamSync.TryPayHope(run, Player, choiceId, cost)) return false;
            try
            {
                cards = ShopCardPack.Draw(Player, options, rarity);
                if (cards.Count == 0) return false;
                _opened = (option, cards);
            }
            finally
            {
                if (!_opened.HasValue) BlackFlowSpireGenerationService.RefundHope(run, Player.NetId, cost);
            }
        }
        var selected = await CardPackSelection.ChooseCard(cards, Player,
            card => Preview(run, Player, kind, option, card));
        if (selected == null) return false;
        var result = await CardPileCmd.Add(selected, PileType.Deck);
        if (!result.success) return false;
        var upgraded = UpgradeRecruit(run, Player, kind, option, result.cardAdded);
        RecordChoices(selected, result.cardAdded);
        if (upgraded) await StashedTicketService.SaveBattleTicket(run);
        return true;
    }

    private static bool Eligible(RunState run, Player player, BlackFlowSpireShopOfferKind pack, int option, CardModel card)
    {
        if ((uint)option >= (uint)Choices.Length || card.IsUpgraded || !card.IsUpgradable
            || card.Rarity != Choices[option].Rarity || card.Owner != player) return false;
        var squad = BlackFlowSpireGenerationService.TeamData(run).Squad;
        if (!squad.CanUpgradeRecruit(player.NetId, pack, card.Rarity is CardRarity.Uncommon or CardRarity.Rare))
            return false;
        return pack switch
        {
            BlackFlowSpireShopOfferKind.AttackPack => card.Type == CardType.Attack,
            BlackFlowSpireShopOfferKind.SkillPack => card.Type == CardType.Skill,
            BlackFlowSpireShopOfferKind.PowerPack => card.Type == CardType.Power,
            BlackFlowSpireShopOfferKind.ColorlessPack => card.Pool.IsColorless,
            _ => false
        };
    }

    internal static CardModel Preview(RunState run, Player player, BlackFlowSpireShopOfferKind pack, int option, CardModel card)
    {
        if (!Eligible(run, player, pack, option, card)) return card;
        // Keep the saved roll unchanged if the player cancels or stashes this ticket.
        var copy = CardModel.FromSerializable(card.ToSerializable());
        copy.Owner = player;
        copy.UpgradeInternal(silent: true);
        copy.FinalizeUpgradeInternal();
        return copy;
    }

    internal static bool UpgradeRecruit(RunState run, Player player, BlackFlowSpireShopOfferKind pack, int option, CardModel added)
    {
        if (!Eligible(run, player, pack, option, added) || added.Pile?.Type != PileType.Deck) return false;
        CardCmd.Upgrade(added);
        return added.IsUpgraded && BlackFlowSpireGenerationService.TeamData(run).Squad.UsedRecruitUpgrades.Add(player.NetId);
    }

    public override void OnSkipped() => RecordChoices(null, null);

    private void RecordChoices(CardModel? selected, CardModel? added)
    {
        var history = Player.RunState.CurrentMapPointHistoryEntry?.GetEntry(Player.NetId).CardChoices;
        if (history == null || _opened is not { } opened) return;
        if (added != null) history.Add(new CardChoiceHistoryEntry(added, wasPicked: true));
        foreach (var candidate in opened.Cards)
            if (candidate.Card != selected) history.Add(new CardChoiceHistoryEntry(candidate.Card, wasPicked: false));
    }

    public override void MarkContentAsSeen() { }
}
