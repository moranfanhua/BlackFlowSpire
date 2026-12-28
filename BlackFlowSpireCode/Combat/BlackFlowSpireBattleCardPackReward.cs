using BlackFlowSpire.Recruitment;
using BlackFlowSpire.Multiplayer;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Runtime;
using BlackFlowSpire.Shop;
using BlackFlowSpire.Ui.Common;
using BlackFlowSpire.Ui.Rewards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Combat;

internal sealed class BlackFlowSpireBattleCardPackReward(Player player, string battle, BlackFlowSpireShopOfferKind kind)
    : Reward(player)
{
    private RecruitTicket? Ticket => BlackFlowSpireGenerationService.TeamData((RunState)Player.RunState)
        .FindRecruitTicket(Player.NetId, RecruitSource.Battle, battle);

    internal bool Consumed => Ticket?.Consumed == true;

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
        var data = BlackFlowSpireGenerationService.TeamData(run);
        var map = BlackFlowSpireGenerationService.GetOrGenerate(run);
        var step = BlackFlowSpireGenerationService.GetProgress(run).StepsTaken;
        var id = FormattableString.Invariant($"{map.Seed}/{map.ActIndex}/{map.IsPortal}/{map.PositionNodeId}/{step}/{encounter}/0");
        if (data.FindRecruitTicket(player.NetId, RecruitSource.Battle, id) is { } saved)
            return new(player, id, saved.Kind);

        bool Available(BlackFlowSpireShopOfferKind pack) =>
            ShopCardPack.GetPossibleCards(player, ShopCardPack.CreateBattleOptions(player, pack, roomType)).Any()
            || player.Deck.Cards.Any(c => RecruitOffer.CanAdvance(pack, c));

        List<BlackFlowSpireShopOfferKind> kinds = [BlackFlowSpireShopOfferKind.PowerPack,
            BlackFlowSpireShopOfferKind.SkillPack, BlackFlowSpireShopOfferKind.AttackPack];
        while (kinds.Count > 0)
        {
            var index = player.PlayerRng.Rewards.NextInt(kinds.Count);
            var pack = kinds[index];
            kinds.RemoveAt(index);
            if (!Available(pack)) continue;
            if (data.Squad.Current?.CanConvertBattleTicket == true)
                pack = data.Squad.ResolveTicket(map, id, player.NetId, pack,
                    () => Available(BlackFlowSpireShopOfferKind.ColorlessPack));
            RecruitService.Issue(player, RecruitSource.Battle, id, pack, roomType);
            return new(player, id, pack);
        }
        return null;
    }

    public override void Populate() { }

    protected override async Task<bool> OnSelect()
    {
        if (Ticket is not { Consumed: false } ticket) return false;
        var run = (RunState)Player.RunState;
        var offer = RecruitOffer.Build(BlackFlowSpireGenerationService.TeamData(run), Player, ticket);
        var selection = await RecruitChoiceSync.Choose(Player, ticket, offer);
        if (selection == null || Ticket is not { } current
            || !await RecruitService.ResolveReward(Player, current, selection)) return false;
        await StashedTicketService.SaveBattleTicket(run);
        return true;
    }

    public override void OnSkipped()
    {
        if (Ticket is { Consumed: false } ticket)
            MegaCrit.Sts2.Core.Helpers.TaskHelper.RunSafely(RecruitService.ResolveReward(Player, ticket, new()));
    }

    public override void MarkContentAsSeen() { }
}
