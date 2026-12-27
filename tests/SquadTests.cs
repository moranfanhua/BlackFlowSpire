using System.Text.Json;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Abstract.Squads;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Squads;

namespace BlackFlowSpire.Tests;

public sealed class SquadTests
{
    private static SquadContext Opening()
    {
        var map = MapFixture.Create();
        map.ActIndex = 0;
        return new(map, BlackFlowSpireTravelRules.CreateProgress(map), new());
    }

    [Fact]
    public void RegistryPreservesTheSelectableBandsAndBothLanguages()
    {
        var squads = BlackFlowSpireSquadRegistry.All;
        int[] expected = [1, 3, 4, 6, 8, 9, 10, 11, 12, 13, 14, 15, 17, 19, 21, 23, 24];
        Assert.Equal(expected, squads.Select(squad => squad.Id));
        Assert.Equal(expected.Length, squads.Select(squad => squad.GetType()).Distinct().Count());
        foreach (var language in new[] { "zhs", "eng" })
        {
            using var stream = typeof(SquadTests).Assembly.GetManifestResourceStream($"BlackFlowSpire.Localization.squads.{language}.json");
            var catalog = JsonSerializer.Deserialize<Dictionary<string, string>>(stream!)!;
            var keys = squads.SelectMany(squad => new[] { squad.NameKey, squad.DescriptionKey })
                .Append("SQUAD.title").Append("SQUAD.confirm");
            foreach (var key in keys)
                Assert.False(string.IsNullOrWhiteSpace(catalog[BlackFlowSpireText.FullKey(key)]));
        }
    }

    [Fact]
    public void SelectionAndFloorBonusesCannotReplay()
    {
        foreach (var squad in BlackFlowSpireSquadRegistry.All)
        {
            var context = Opening();
            var before = JsonSerializer.Serialize(context);
            var state = new BlackFlowSpireSquadState();
            Assert.Null(state.Current);
            Assert.False(state.TryEnterFloor(context));
            Assert.True(state.TrySelect(squad.Id, context));
            Assert.Same(squad, state.Current);
            var selected = JsonSerializer.Serialize(context);
            if (squad.Id is >= 8 and <= 14) Assert.Equal(before, selected);
            Assert.Equal(0, state.LastEnteredActIndex);
            Assert.False(state.TrySelect(squad.Id, context));
            Assert.False(state.TrySelect(1, context));
            Assert.Same(squad, state.Current);
            Assert.False(state.TryEnterFloor(context));
            Assert.Equal(selected, JsonSerializer.Serialize(context));
        }
    }

    [Fact]
    public void InvalidIdsAndNonOpeningMapsCannotConsumeSelection()
    {
        var context = Opening();
        var state = new BlackFlowSpireSquadState();
        foreach (var id in new[] { -1, 0, 2, 5, 25, int.MaxValue })
            Assert.False(state.TrySelect(id, context));
        context.Map.IsPortal = true;
        Assert.False(state.TrySelect(1, context));
        context.Map.IsPortal = false;
        context.Map.ActIndex = 1;
        Assert.False(state.TrySelect(1, context));
        context.Map.ActIndex = 0;
        context.Progress.StepsTaken = 1;
        Assert.False(state.TrySelect(1, context));
        context.Progress.StepsTaken = 0;
        context.Progress.PendingNodeId = 12;
        Assert.False(state.TrySelect(1, context));
        context.Progress.PendingNodeId = null;
        Assert.True(state.TrySelect(1, context));
    }

    [Fact]
    public void SavesAndTeamSnapshotsDoNotReplaySelectionOrAreaEntry()
    {
        var context = Opening();
        var state = new BlackFlowSpireSquadState();
        Assert.True(state.TrySelect(17, context));
        var restored = JsonSerializer.Deserialize<BlackFlowSpireSquadState>(JsonSerializer.Serialize(state))!;
        Assert.Same(state.Current, restored.Current);
        Assert.False(restored.TrySelect(3, context));
        Assert.False(restored.TryEnterFloor(context));
        context.Map.ActIndex = 1;
        context.Map.IsPortal = true;
        Assert.False(restored.TryEnterFloor(context));
        Assert.Equal(3, context.Engine.TotalPartCount);
        Assert.NotEmpty(context.Engine.Parts);
        context.Map.IsPortal = false;
        Assert.True(restored.TryEnterFloor(context));
        Assert.False(restored.TryEnterFloor(context));
        Assert.Equal(4, context.Engine.TotalPartCount);
        Assert.Equal(BlackFlowSpireNaturalPartKind.TravelFluff, Assert.Single(context.Engine.NaturalParts).Kind);
        Assert.Equal(1, restored.LastEnteredActIndex);
        Assert.Equal(0, state.LastEnteredActIndex);
        Assert.False(restored.TryEnterFloor(Opening()));
    }

    [Fact]
    public void CommandPreservesMissingLifeAndCannotReviveTheTarget()
    {
        var squad = BlackFlowSpireSquadRegistry.Get(1);
        Assert.Equal(1, squad.ShieldAfterVictory(0));
        Assert.Equal(5, squad.ShieldAfterVictory(4));
        Assert.Equal(5, squad.ShieldAfterVictory(5));
        Assert.Equal(8, squad.ShieldAfterVictory(8));
        Assert.Equal((10, 12), squad.StartingLife(8, 10));
        Assert.Equal(0, squad.LifeAfterVictory(0, 12));
        Assert.Equal(5, squad.LifeAfterVictory(4, 12));
        Assert.Equal(12, squad.LifeAfterVictory(12, 12));
    }

    [Fact]
    public void SpecialOpsReservesSurviveDeploymentAlongsideConsumableCards()
    {
        var cards = new Persistence.BlackFlowSpireEmployedCards();
        var context = Opening();
        var squad = BlackFlowSpireSquadRegistry.Get(3);
        squad.OnSelected(context);
        Assert.Equal(12, context.Engine.Capacity);
        Assert.Equal(BlackFlowSpireProcessedPartKind.StructuralPrinciple, Assert.Single(context.Engine.Parts).Kind);
        Assert.Equal(3, squad.ReserveCardCount);
        Assert.Equal(1, squad.UncommonReserveCardCount);
        var count = squad.ReserveCardCount + squad.UncommonReserveCardCount;
        for (var i = 0; i < count; i++) cards.Add(JsonSerializer.SerializeToElement(i), permanent: true);
        cards.Add(JsonSerializer.SerializeToElement(0));
        var saved = JsonSerializer.Deserialize<Persistence.BlackFlowSpireEmployedCards>(JsonSerializer.Serialize(cards))!;
        Assert.Equal(1, saved.Remove([1, 2, 3, 4, 5]));
        Assert.Equal(0, saved.Remove([1, 2, 3, 4]));
        Assert.Equal(4, saved.Cards.Count);
    }

    [Fact]
    public void LogisticsGrantsOneTeamPurseAndIndividualHope()
    {
        var squad = BlackFlowSpireSquadRegistry.Get(4);
        var context = Opening();
        squad.OnSelected(context);
        Assert.Single(context.Engine.NaturalParts, p => p.Kind == BlackFlowSpireNaturalPartKind.GrowingMoss);
        Assert.Equal(3, context.Engine.NaturalParts.Count(p => p.Kind == BlackFlowSpireNaturalPartKind.DriedMossBall));
        Assert.Equal(20, squad.StartingIngots);
        Assert.Equal(2, squad.StartingHope);
        Assert.All(BlackFlowSpireSquadRegistry.All.Where(s => s.Id != 4), s => Assert.Equal(0, s.StartingIngots));
    }

    [Fact]
    public void SpearheadKeepsTheTargetMaximumAndUsesNonCompoundingMultipliers()
    {
        var squad = BlackFlowSpireSquadRegistry.Get(6);
        var item = Collectibles.BlackFlowSpireCollectibleCatalog.Find(squad.StartingCollectible)!;
        Assert.Equal("rogue_6_relic_legacy_94", item.Id);
        var inventory = new Collectibles.BlackFlowSpireCollectibleInventory();
        Assert.False(Collectibles.BlackFlowSpireCollectibleRules.TryAvertDefeat(inventory, false));
        inventory.OwnedIds.Add(item.Id);
        Assert.False(Collectibles.BlackFlowSpireCollectibleRules.TryAvertDefeat(inventory, true));
        Assert.True(Collectibles.BlackFlowSpireCollectibleRules.TryAvertDefeat(inventory, false));
        var saved = JsonSerializer.Deserialize<Collectibles.BlackFlowSpireCollectibleInventory>(JsonSerializer.Serialize(inventory))!;
        Assert.False(Collectibles.BlackFlowSpireCollectibleRules.TryAvertDefeat(saved, false));
        Assert.Equal((1, 10), squad.StartingLife(10, 10));
        Assert.Equal(92m, 80 * squad.AllyStatMultiplier);
        Assert.Equal(23m, Math.Ceiling(20 * squad.AllyStatMultiplier));
        Assert.Equal(18m, Math.Ceiling(20 / squad.AllyStatMultiplier));
    }

    [Fact]
    public void CivilizationPaysOnlyOnceForAnActualIdealSourceClear()
    {
        var context = Opening();
        var squad = new BlackFlowSpireSquadState();
        Assert.True(squad.TrySelect(15, context));
        Assert.True(squad.Current!.IgnoresPractopiaDirectives);
        Assert.Equal(100, squad.Current.AfterHunt(context.Map.Options).PractopiaChancePercent);
        context.Map.Topia = new() { PractopiaId = "rogue_6_weather_1_a", EyeNodeId = 12, AffectedNodeIds = [12] };
        context.Progress.ActionPointsRemaining = 0;
        BlackFlowSpireTravelRules.NotifyNodeCompleted(context.Map, context.Progress, 12);
        var rewards = squad.TakeIdealSourceRewards(context);
        Assert.Equal(4, rewards.Select(item => item.Number).Distinct().Count());
        Assert.All(rewards, reward => Assert.True(Collectibles.BlackFlowSpireCollectibleRules.CanRollRandomReward(reward)));
        BlackFlowSpireTravelRules.NotifyNodeCompleted(context.Map, context.Progress, 12);
        Assert.Empty(squad.TakeIdealSourceRewards(context));
        Assert.Equal(2, context.Progress.ActionPointsRemaining);
    }

    [Fact]
    public void TradeTracksCompletedSalesPerMerchantAcrossSaves()
    {
        var context = Opening();
        var squad = BlackFlowSpireSquadRegistry.Get(19);
        squad.OnSelected(context);
        Assert.Equal(14, context.Engine.Capacity);
        squad.OnTraderEntered(context);
        squad.OnTraderEntered(context);
        Assert.Equal(5, context.Engine.NaturalParts.Count(p => p.Kind == BlackFlowSpireNaturalPartKind.DriedMossBall));
        Assert.Equal(0, squad.SaleBonusIngots(context.Progress, 1, 2));
        var saved = JsonSerializer.Deserialize<BlackFlowSpireExplorationProgress>(JsonSerializer.Serialize(context.Progress))!;
        Assert.Equal(0, squad.SaleBonusIngots(saved, 2, 1));
        Assert.Equal(8, squad.SaleBonusIngots(saved, 1, 1));
        Assert.Equal(0, squad.SaleBonusIngots(saved, 1, 6));
        Assert.Equal(8, squad.SaleBonusIngots(saved, 3, 6));
        Assert.Equal(3, saved.PartsSoldByTrader[3]);
    }

    [Fact]
    public void SurveyCountsDistinctDestinationsAndPreservesFixedLoot()
    {
        var context = Opening();
        var engine = context.Engine;
        var inventory = engine.Collectibles;
        var item = Collectibles.BlackFlowSpireCollectibleCatalog.Find(BlackFlowSpireSquadRegistry.Get(21).StartingCollectible)!;
        Assert.True(Collectibles.BlackFlowSpireCollectibleRules.CanAcquire(item));
        inventory.OwnedIds.Add(item.Id);
        var node = context.Map.GetNode(7);
        BlackFlowSpireTravelRules.Move(context.Map, context.Progress, 7, inventory: engine);
        Collectibles.BlackFlowSpireCollectibleRules.Visit(context.Map, node, engine);
        Assert.Equal(1092, Collectibles.BlackFlowSpireCollectibleRules.LootChance(inventory, 892));
        foreach (var content in Enum.GetValues<Map.Models.BlackFlowSpireNodeContent>())
        {
            node.Content = content;
            Collectibles.BlackFlowSpireCollectibleRules.Visit(context.Map, node, engine);
        }
        Assert.Equal(2892, Collectibles.BlackFlowSpireCollectibleRules.LootChance(inventory, 892));
        Assert.Equal(0, Collectibles.BlackFlowSpireCollectibleRules.LootChance(inventory, 0));
        Assert.Equal(10000, Collectibles.BlackFlowSpireCollectibleRules.LootChance(inventory, 10000));
    }

    [Fact]
    public void UnitedFrontKeepsTheRefreshLimitAndHireBudget()
    {
        var squad = BlackFlowSpireSquadRegistry.Get(23);
        Assert.Equal(219, squad.StartingCollectible);
        var stock = new BlackFlowSpireEmployStock { FreeRefreshes = squad.FreeEmployRefresh, RemainingHires = 1 };
        for (; stock.Refreshes < 4; stock.Refreshes++)
            Assert.Equal(0, EmployRules.RefreshGold(stock));
        Assert.Null(EmployRules.RefreshGold(stock));
        Assert.Equal(1, stock.RemainingHires);
        Assert.Equal(40, EmployRules.RefreshGold(new()));
    }

    [Fact]
    public void TrailblazerRevealsOnlyAfterMovementAndCompletesSurveyOnce()
    {
        var context = Opening();
        var squad = BlackFlowSpireSquadRegistry.Get(24);
        squad.OnSelected(context);
        var engine = context.Engine;
        var map = context.Map;
        var item = Collectibles.BlackFlowSpireCollectibleCatalog.Find(squad.StartingCollectible)!;
        engine.Collectibles.OwnedIds.Add(item.Id);
        engine.Load(engine.Add(Parts.BlackFlowSpireProcessedPartKind.DisposableJetpack).Id);
        BlackFlowSpireTravelRules.PlanMove(map, context.Progress, 8, engine);
        Assert.Equal(4, map.Nodes.Count(node => !node.Revealed));
        BlackFlowSpireTravelRules.Move(map, context.Progress, 8, inventory: engine);
        Assert.All(map.Nodes, node => Assert.True(node.Revealed));
        Assert.False(map.GetNode(2).Visited);
        Assert.False(map.GetNode(2).Completed);
        Assert.Equal(15, Collectibles.BlackFlowSpireCollectibleRules.SurveyReward(map, engine.Collectibles));
        engine.Collectibles.RewardedFloors.Add(0);
        Assert.Equal(0, Collectibles.BlackFlowSpireCollectibleRules.SurveyReward(map, engine.Collectibles));
    }

    [Fact]
    public void HighGroundDiscountsRareOnAllTickets()
    {
        foreach (var pack in Enum.GetValues<BlackFlowSpireShopOfferKind>().Take(4))
        {
            Assert.Equal((2, 4), BlackFlowSpireSquadRegistry.Get(12).RecruitCosts(pack));
            Assert.Equal((2, 6), BlackFlowSpireSquadRegistry.Get(1).RecruitCosts(pack));
        }
    }

    [Fact]
    public void GroundDiscountsOnlyUncommonOnAllTickets()
    {
        foreach (var pack in Enum.GetValues<BlackFlowSpireShopOfferKind>().Take(4))
            Assert.Equal((1, 6), BlackFlowSpireSquadRegistry.Get(13).RecruitCosts(pack));
    }

    [Fact]
    public void AttackTacticsOnlyDiscountsItsOwnPack()
    {
        var squad = BlackFlowSpireSquadRegistry.Get(8);
        Assert.Equal(BlackFlowSpireShopOfferKind.AttackPack, squad.Specialty);
        foreach (var pack in Enum.GetValues<BlackFlowSpireShopOfferKind>().Take(4))
            Assert.Equal(pack == squad.Specialty ? (1, 4) : (2, 6), squad.RecruitCosts(pack));
    }

    [Fact]
    public void FirstUpgradeIsPerPlayerAndSurvivesSave()
    {
        var squad = new BlackFlowSpireSquadState();
        Assert.True(squad.TrySelect(8, Opening()));
        const BlackFlowSpireShopOfferKind pack = BlackFlowSpireShopOfferKind.AttackPack;
        Assert.False(squad.CanUpgradeRecruit(1, pack, false));
        Assert.False(squad.CanUpgradeRecruit(1, BlackFlowSpireShopOfferKind.SkillPack, true));
        Assert.True(squad.CanUpgradeRecruit(1, pack, true));
        Assert.True(squad.CanUpgradeRecruit(1, pack, true));
        squad.UsedRecruitUpgrades.Add(1);
        var saved = JsonSerializer.Deserialize<BlackFlowSpireSquadState>(JsonSerializer.Serialize(squad))!;
        Assert.False(saved.CanUpgradeRecruit(1, pack, true));
        Assert.True(saved.CanUpgradeRecruit(2, pack, true));
        Assert.Equal((1, 4), saved.Current!.RecruitCosts(pack));
    }

    [Fact]
    public void TraderKeepsOriginalRollWithoutSpecialtyAndWeightsDistinctOffers()
    {
        var hits = 0;
        for (var seed = 0; seed < 1000; seed++)
        {
            var original = Enum.GetValues<BlackFlowSpireShopOfferKind>().ToList();
            new Map.Generation.StableRandom("offers", seed, "shop").Shuffle(original);
            Assert.Equal(original.Take(2), TraderStock.RollOffers(new("offers", seed, "shop"), null).Select(o => o.Kind));
            var offers = TraderStock.RollOffers(new("offers", seed, "shop"), BlackFlowSpireShopOfferKind.AttackPack);
            Assert.NotEqual(offers[0].Kind, offers[1].Kind);
            if (offers.Any(o => o.Kind == BlackFlowSpireShopOfferKind.AttackPack)) hits++;
        }
        Assert.InRange(hits, 400, 530);
    }

    [Fact]
    public void SkillTacticsOnlyDiscountsItsOwnPack()
    {
        var squad = BlackFlowSpireSquadRegistry.Get(9);
        Assert.Equal(BlackFlowSpireShopOfferKind.SkillPack, squad.Specialty);
        foreach (var pack in Enum.GetValues<BlackFlowSpireShopOfferKind>().Take(4))
            Assert.Equal(pack == squad.Specialty ? (1, 4) : (2, 6), squad.RecruitCosts(pack));
    }

    [Fact]
    public void PowerTacticsOnlyDiscountsItsOwnPack()
    {
        var squad = BlackFlowSpireSquadRegistry.Get(10);
        Assert.Equal(BlackFlowSpireShopOfferKind.PowerPack, squad.Specialty);
        foreach (var pack in Enum.GetValues<BlackFlowSpireShopOfferKind>().Take(4))
            Assert.Equal(pack == squad.Specialty ? (1, 4) : (2, 6), squad.RecruitCosts(pack));
    }

    [Fact]
    public void ColorlessTacticsOnlyDiscountsItsOwnPack()
    {
        var squad = BlackFlowSpireSquadRegistry.Get(11);
        Assert.Equal(BlackFlowSpireShopOfferKind.ColorlessPack, squad.Specialty);
        foreach (var pack in Enum.GetValues<BlackFlowSpireShopOfferKind>().Take(4))
            Assert.Equal(pack == squad.Specialty ? (1, 4) : (2, 6), squad.RecruitCosts(pack));
    }

    [Fact]
    public void ColorlessConversionPersistsFinalKindPerPlayerAndFallsBackOnEmptyPool()
    {
        var context = Opening();
        var squad = new BlackFlowSpireSquadState();
        Assert.True(squad.TrySelect(11, context));
        const BlackFlowSpireShopOfferKind original = BlackFlowSpireShopOfferKind.SkillPack;
        var hits = 0;
        for (var i = 0; i < 1000; i++)
        {
            var key = $"battle/{i}";
            var result = squad.ResolveTicket(context.Map, key, 1, original, () => true);
            if (result == BlackFlowSpireShopOfferKind.ColorlessPack) hits++;
            else Assert.Equal(original, result);
            Assert.Equal(original, squad.ResolveTicket(context.Map, key, 2, original, () => false));
            Assert.Equal(result, squad.ResolveTicket(context.Map, key, 1, BlackFlowSpireShopOfferKind.PowerPack,
                () => throw new InvalidOperationException("Repeated conversion.")));
        }
        Assert.InRange(hits, 280, 390);
        var restored = JsonSerializer.Deserialize<BlackFlowSpireSquadState>(JsonSerializer.Serialize(squad))!;
        Assert.Equal(squad.LastBattleTickets[1], restored.LastBattleTickets[1]);
        Assert.Equal(original, restored.ResolveTicket(context.Map, "battle/999", 2, BlackFlowSpireShopOfferKind.AttackPack, () => true));
    }

    [Fact]
    public void OriginResearchDiscountsOnlyPowerTicketsWithoutAFreeUpgrade()
    {
        var squad = BlackFlowSpireSquadRegistry.Get(14);
        Assert.Equal(500, squad.FirstAttackInjury);
        Assert.Null(squad.Specialty);
        Assert.Equal((1, 5), squad.RecruitCosts(BlackFlowSpireShopOfferKind.PowerPack));
        Assert.Equal((2, 6), squad.RecruitCosts(BlackFlowSpireShopOfferKind.AttackPack));
        Assert.Equal((2, 6), squad.RecruitCosts(BlackFlowSpireShopOfferKind.SkillPack));
        Assert.Equal((2, 6), squad.RecruitCosts(BlackFlowSpireShopOfferKind.ColorlessPack));
        var item = Collectibles.BlackFlowSpireCollectibleCatalog.Find(squad.StartingCollectible)!;
        Assert.Equal("rogue_6_relic_fight_22", item.Id);
        Assert.True(Collectibles.BlackFlowSpireCollectibleRules.CanAcquire(item));
    }

    [Fact]
    public void SacrificeClearRestoresActionPointsBeforeHuntEvenWithoutTopiaGold()
    {
        var context = Opening();
        var squad = new BlackFlowSpireSquadState();
        Assert.True(squad.TrySelect(15, context));
        Assert.True(squad.Current!.IgnoresPractopiaDirectives);
        Assert.Equal(100, squad.Current.AfterHunt(context.Map.Options).PractopiaChancePercent);
        var (map, progress, engine) = context;
        var node = map.GetNode(7);
        node.Kind = Map.Models.BlackFlowSpireNodeKind.Event;
        node.Content = Map.Models.BlackFlowSpireNodeContent.Sacrifice;
        map.PositionNodeId = node.Id;
        map.Topia = new() { PractopiaId = "rogue_6_weather_1_a", EyeNodeId = 7, AffectedNodeIds = [7] };
        progress.PendingNodeId = node.Id;
        progress.ActionPointsRemaining = 0;
        Assert.True(SacrificeRules.TryResolve(map, progress, engine, SacrificeAction.Decline, _ => false));
        Assert.True(SacrificeRules.TryResolve(map, progress, engine, SacrificeAction.Leave, _ => false));
        Assert.Equal(0, progress.PendingTopiaOriginium);
        Assert.True(progress.PendingIdealSourceReward);
        var rewards = squad.TakeIdealSourceRewards(context);
        Assert.Equal(4, rewards.Select(item => item.Number).Distinct().Count());
        Assert.Equal(2, progress.ActionPointsRemaining);
        Assert.False(BlackFlowSpireHuntRules.TryBegin(map, progress, engine));
        Assert.Empty(squad.TakeIdealSourceRewards(context));
    }

    [Fact]
    public void SurveyRecordsTheTraderAfterCannotExpressConvertsAnIncident()
    {
        var (map, progress, engine) = Opening();
        var target = map.GetNode(7);
        target.Kind = Map.Models.BlackFlowSpireNodeKind.Event;
        target.Content = Map.Models.BlackFlowSpireNodeContent.Event;
        engine.Collectibles.OwnedIds.Add(Collectibles.BlackFlowSpireCollectibleCatalog.Find(211)!.Id);
        engine.Load(engine.Add(BlackFlowSpireProcessedPartKind.CannotExpress).Id);
        BlackFlowSpireTravelRules.Move(map, progress, target.Id, inventory: engine);
        Assert.Equal(Map.Models.BlackFlowSpireNodeContent.Shop, target.Content);
        Assert.Equal(target.Content, Assert.Single(engine.Collectibles.SurveyedTypes));
    }

    [Fact]
    public void OnlyDestructionEnablesBattleTicketConversion()
    {
        var converter = Assert.Single(BlackFlowSpireSquadRegistry.All, s => s.CanConvertBattleTicket);
        Assert.Equal(11, converter.Id);
    }
}
