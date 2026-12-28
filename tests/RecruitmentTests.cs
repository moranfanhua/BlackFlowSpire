using System.Text.Json;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Recruitment;
using BlackFlowSpire.Squads;
using static BlackFlowSpire.Recruitment.RecruitAction;
using static BlackFlowSpire.Recruitment.RecruitTier;

namespace BlackFlowSpire.Tests;

public sealed class RecruitmentTests
{
    private const BlackFlowSpireShopOfferKind Attack = BlackFlowSpireShopOfferKind.AttackPack;
    private const BlackFlowSpireShopOfferKind Power = BlackFlowSpireShopOfferKind.PowerPack;

    [Fact]
    public void DrawsFourWithReplacementOnlyForNonemptyTiers()
    {
        Assert.Empty(RecruitRules.DrawTier(Array.Empty<int>(), _ => throw new InvalidOperationException()));
        Assert.Equal([7, 7, 7, 7], RecruitRules.DrawTier(new[] { 7 }, n => n - 1));
        var rolls = new Queue<int>([1, 0, 1, 1]);
        Assert.Equal([5, 4, 5, 5], RecruitRules.DrawTier(new[] { 4, 5 }, n =>
        {
            Assert.Equal(2, n);
            return rolls.Dequeue();
        }));
        Assert.Empty(rolls);
    }

    [Fact]
    public void BasicOnlyUpgradesAndTemporaryOnlyDiscountsNewUncommon()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RecruitRules.Quote(null, Attack, NewCard, Basic, false));
        Assert.Equal(new RecruitPrice(0, 0, false), RecruitRules.Quote(null, Attack, UpgradeDeckCard, Basic, false));
        Assert.Equal(new RecruitPrice(0, 0, false), RecruitRules.Quote(null, Attack, NewCard, Common, true));
        Assert.Equal(new RecruitPrice(2, 0, true), RecruitRules.Quote(null, Attack, NewCard, Uncommon, true));
        Assert.Equal(new RecruitPrice(1, 1, false), RecruitRules.Quote(null, Attack, UpgradeDeckCard, Uncommon, true));
        Assert.Equal(new RecruitPrice(6, 6, false), RecruitRules.Quote(null, Attack, NewCard, Rare, true));
        Assert.Equal(new RecruitPrice(3, 3, false), RecruitRules.Quote(null, Attack, UpgradeDeckCard, Rare, true));
    }

    [Theory]
    [InlineData(8, Attack, 0, 2)]
    [InlineData(8, Power, 1, 3)]
    [InlineData(12, Attack, 1, 2)]
    [InlineData(13, Attack, 0, 3)]
    [InlineData(14, Attack, 1, 3)]
    [InlineData(14, Power, 0, 2)]
    public void SquadPricesRoundDownAndKeepBaseCost(int id, BlackFlowSpireShopOfferKind kind, int uncommon, int rare)
    {
        var squad = BlackFlowSpireSquadRegistry.Get(id);
        Assert.Equal(new RecruitPrice(1, uncommon, false), RecruitRules.Quote(squad, kind, UpgradeDeckCard, Uncommon, true));
        Assert.Equal(new RecruitPrice(3, rare, false), RecruitRules.Quote(squad, kind, UpgradeDeckCard, Rare, false));
    }

    [Fact]
    public void BattleChoicePreservesDuplicateSlotAndRejectsStaleQuotes()
    {
        var choice = new RecruitDecision(RecruitSource.Battle, "battle/0", NewCard, 3, "A", 2, true);
        var encoded = RecruitSelection.Encode(new(choice));
        var duplicate = choice with { Index = 1 };
        Assert.Equal(choice, RecruitSelection.Decode(encoded, [duplicate, choice])?.Decision);
        Assert.Null(RecruitSelection.Decode(encoded, [duplicate]));
        Assert.Null(RecruitSelection.Decode(encoded, [choice with { ExpectedCost = 1 }]));
        Assert.Null(RecruitSelection.Decode(encoded, [choice with { ExpectedDirectUpgrade = false }]));
        Assert.Null(RecruitSelection.Decode(encoded, [choice with { SourceId = "battle/1" }]));
        Assert.Null(RecruitSelection.Decode(encoded, [choice with { Action = UpgradeDeckCard }]));
        var upgrade = choice with { Action = UpgradeDeckCard, ExpectedDirectUpgrade = false };
        Assert.Null(RecruitSelection.Decode(RecruitSelection.Encode(new(upgrade)), [upgrade with { CardKey = "B" }]));
        Assert.Null(RecruitSelection.Decode([], [choice]));
        Assert.Null(RecruitSelection.Decode([-1, 0], [choice]));
        Assert.Equal(new RecruitSelection(Stash: true), RecruitSelection.Decode([-2], [choice]));
        Assert.Equal(new RecruitSelection(), RecruitSelection.Decode([-1], [choice]));
    }

    private static RecruitTicket Issue(BlackFlowSpireRunData data, ulong player = 1, string id = "battle/0") =>
        data.IssueRecruitTicket(player, RecruitSource.Battle, id, Attack, false,
            () => new[] { 3, 2, 3, 3 }.Select(i => JsonSerializer.SerializeToElement(new { id = i })).ToArray());

    private static BlackFlowSpireRunData Reload(BlackFlowSpireRunData data) =>
        JsonSerializer.Deserialize<BlackFlowSpireRunData>(JsonSerializer.Serialize(data))!;

    [Fact]
    public async Task SavedTicketsNeverRerollOrRedeemTwice()
    {
        var data = new BlackFlowSpireRunData();
        Issue(data);
        var loaded = Reload(data);
        var ticket = loaded.IssueRecruitTicket(1, RecruitSource.Battle, "battle/0", Attack, false,
            () => throw new InvalidOperationException());
        Assert.Equal([3, 2, 3, 3], ticket.Cards.Select(c => c.GetProperty("id").GetInt32()));
        Assert.True(await loaded.TryRedeemRecruit(ticket, 6, () => Task.FromResult(true)));
        var resumed = Reload(loaded);
        Assert.True(Issue(resumed).Consumed);
        Assert.False(await resumed.TryRedeemRecruit(Issue(resumed), 0, () => throw new InvalidOperationException()));
        Assert.False(await resumed.TryRedeemRecruit(Issue(resumed, id: "battle/1"), 1, () => throw new InvalidOperationException()));
        Assert.True(await resumed.TryRedeemRecruit(Issue(resumed, id: "battle/1"), 0, () => Task.FromResult(true)));
        Assert.Equal(0, resumed.GetHope(1).Balance);
        Assert.Equal(6, resumed.GetHope(1).Maximum);
    }

    [Fact]
    public async Task StashTransfersTheRollOnceAndRespectsSourceAndCapacity()
    {
        var data = new BlackFlowSpireRunData();
        var battle = Issue(data);
        Assert.True(data.TryStashRecruit(battle));
        Assert.Empty(battle.Cards);
        Assert.False(data.TryStashRecruit(battle));
        Assert.False(data.TryStashRecruit(data.IssueRecruitTicket(1, RecruitSource.Initial, "1", Attack, true, () => [])));
        Assert.True(data.TryStashRecruit(data.IssueRecruitTicket(1, RecruitSource.Shop, "1", Power, false, () => [])));
        Assert.True(data.TryStashRecruit(Issue(data, id: "battle/1")));
        var loaded = Reload(data);
        var fourth = Issue(loaded, id: "battle/2");
        Assert.False(loaded.TryStashRecruit(fourth));
        Assert.False(fourth.Consumed);
        Assert.True(loaded.TryStashRecruit(Issue(loaded, 2)));
        var stash = loaded.RecruitTickets.First(t => t.Source == RecruitSource.Stashed);
        Assert.Equal([3, 2, 3, 3], stash.Cards.Select(c => c.GetProperty("id").GetInt32()));
        Assert.False(loaded.TryStashRecruit(stash));
        Assert.True(await loaded.TryRedeemRecruit(stash, 0, () => Task.FromResult(true)));
        Assert.True(loaded.TryStashRecruit(fourth));
        Assert.Equal(6, loaded.GetHope(1).Balance);
    }

    [Fact]
    public async Task ExceptionAfterIrreversibleBenefitCannotRefundOrDuplicate()
    {
        var data = new BlackFlowSpireRunData();
        var ticket = Issue(data);
        await Assert.ThrowsAsync<InvalidOperationException>(() => data.TryRedeemRecruit(ticket, 2, () =>
        {
            ticket.Consume();
            throw new InvalidOperationException();
        }));
        Assert.Equal(4, data.GetHope(1).Balance);
        Assert.True(Issue(Reload(data)).Consumed);
    }

    [Fact]
    public async Task FailureRestoresHopeAndReentrantClaimsAreBlockedPerPlayer()
    {
        var data = new BlackFlowSpireRunData();
        var ticket = Issue(data);
        Assert.False(await data.TryRedeemRecruit(ticket with { }, 1, () => Task.FromResult(true)));
        Assert.False(await data.TryRedeemRecruit(ticket, -1, () => Task.FromResult(true)));
        Assert.False(await data.TryRedeemRecruit(ticket, 2, async () =>
        {
            Assert.Equal(4, data.GetHope(1).Balance);
            Assert.False(data.TryStashRecruit(ticket));
            Assert.False(await data.TryRedeemRecruit(ticket, 1, () => Task.FromResult(true)));
            Assert.False(await data.TryRedeemRecruit(Issue(data, id: "battle/1"), 1, () => Task.FromResult(true)));
            Assert.True(await data.TryRedeemRecruit(Issue(data, 2), 1, () => Task.FromResult(true)));
            return false;
        }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => data.TryRedeemRecruit(ticket, 3,
            () => throw new InvalidOperationException()));
        Assert.False(ticket.Consumed);
        Assert.Equal(6, data.GetHope(1).Balance);
        Assert.Equal(6, data.GetHope(1).Maximum);
        Assert.Equal(5, data.GetHope(2).Balance);
        Assert.True(await data.TryRedeemRecruit(ticket, 6, () => Task.FromResult(true)));
    }
}
