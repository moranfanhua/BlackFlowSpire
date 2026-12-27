using System.Text.Json;
using BlackFlowSpire.Incidents;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Map.Serialization;

namespace BlackFlowSpire.Tests;

public sealed class MapGenerationTests
{
    [Fact]
    public void CivilizationHuntBonusStillRequiresAnEmergencyOnFloorTwo()
    {
        var squad = Squads.BlackFlowSpireSquadRegistry.Get(15);
        var options = squad.AfterHunt(BlackFlowSpireFloorPlan.GenerationOptions(1));
        var withoutEmergency = 0;
        for (var i = 0; i < 100; i++)
        {
            var map = BlackFlowSpireMapGenerator.Generate($"hunt-{i}", 1, options);
            var emergencies = map.Nodes.Where(n => n.Content == BlackFlowSpireNodeContent.EliteCombat).ToArray();
            if (emergencies.Length == 0)
            {
                withoutEmergency++;
                Assert.Null(map.Topia);
                Assert.Throws<InvalidOperationException>(() => Topia.BlackFlowSpireTopiaRules.ApplyTopia(map, "rogue_6_weather_1_a"));
                continue;
            }
            var eye = Assert.IsType<int>(map.Topia?.EyeNodeId);
            Assert.Contains(emergencies, n => n.Id == eye);
            Assert.True(Topia.BlackFlowSpireTopiaRules.IsTopiaEye(map, eye));
        }
        Assert.InRange(withoutEmergency, 1, 99);
    }

    [Theory]
    [InlineData(0, 6)]
    [InlineData(1, 6)]
    [InlineData(2, 7)]
    [InlineData(3, 8)]
    [InlineData(4, 8)]
    public void NewFloorStartsWithItsBaseActionPoints(int floor, int expected)
    {
        var map = BlackFlowSpireMapGenerator.Generate("floor-ap", floor);
        Assert.Equal(expected, map.Options.InitialActionPoints);
        Assert.Equal(expected, BlackFlowSpireTravelRules.CreateProgress(map).ActionPointsRemaining);
    }

    [Theory]
    [InlineData(0, 3, 11, 13, 1, 2, BlackFlowSpireNodeContent.Final)]
    [InlineData(1, 10, 16, 20, 2, 2, BlackFlowSpireNodeContent.Final)]
    [InlineData(2, 10, 26, 32, 1, 1, BlackFlowSpireNodeContent.Boss)]
    [InlineData(3, 10, 29, 36, 3, 3, BlackFlowSpireNodeContent.Final)]
    [InlineData(4, 10, 37, 44, 1, 1, BlackFlowSpireNodeContent.Boss)]
    public void EveryLayoutPreservesRoadsAndAllExits(int floor, int count, int minNodes, int maxNodes,
        int minExits, int maxExits, BlackFlowSpireNodeContent expectedExit)
    {
        var layouts = new HashSet<string>();
        for (var i = 0; i < 500 && layouts.Count < count; i++)
        {
            var seed = $"layout-{i}";
            var map = BlackFlowSpireMapGenerator.Generate(seed, floor);
            BlackFlowSpireMapValidator.Validate(map);
            Assert.NotNull(map.LayoutId);
            if (!layouts.Add(map.LayoutId)) continue;
            Assert.InRange(map.Nodes.Count, minNodes, maxNodes);
            Assert.Equal(map.StartNodeId, map.PositionNodeId);
            Assert.True(map.GetNode(map.StartNodeId).Completed);
            var exits = map.Nodes.Where(n => n.Content == expectedExit).ToArray();
            Assert.InRange(exits.Length, minExits, maxExits);
            Assert.Contains(map.GetNode(map.BossNodeId), exits);
            foreach (var exit in exits)
            {
                Assert.Equal(expectedExit == BlackFlowSpireNodeContent.Final, exit.Repeatable);
                Assert.Equal(exit.Repeatable, BlackFlowSpireFloorExitRules.IsChoice(map, exit));
                var path = map.FindShortestPath(map.StartNodeId, exit.Id);
                Assert.True(path.Count > 1);
            }
            var saved = BlackFlowSpireMapJson.Serialize(map);
            Assert.Equal(saved, BlackFlowSpireMapJson.Serialize(BlackFlowSpireMapGenerator.Generate(seed, floor)));
            Assert.Equal(saved, BlackFlowSpireMapJson.Serialize(BlackFlowSpireMapJson.Deserialize(saved)));
        }
        Assert.Equal(count, layouts.Count);
    }

    [Fact]
    public void SpecialAssignmentsPreserveIncidentsAndRespectAllExitDistances()
    {
        var secondFloor = new HashSet<BlackFlowSpireNodeContent>();
        var seenShops = new HashSet<string>();
        var withoutShops = new HashSet<string>();
        var hasRoaming = false;
        for (var floor = 0; floor < 5; floor++)
        for (var i = 0; i < (floor == 1 ? 500 : 80); i++)
        {
            var map = BlackFlowSpireMapGenerator.Generate($"quota-{i}", floor);
            BlackFlowSpireMapValidator.Validate(map);
            Assert.Contains(map.Nodes, n => n.Content == BlackFlowSpireNodeContent.Event);
            Assert.Contains(map.Nodes, n => n.Content == BlackFlowSpireNodeContent.Reward);
            if (floor == 1)
            {
                secondFloor.UnionWith(map.Nodes.Select(node => node.Content));
                hasRoaming |= map.RoamingResidents.Count > 0;
                var hasShop = map.Nodes.Any(n => n.Content == BlackFlowSpireNodeContent.Shop);
                (hasShop ? seenShops : withoutShops).Add(map.LayoutId!);
            }
            var expedition = map.Nodes.SingleOrDefault(n => n.Content == BlackFlowSpireNodeContent.Expedition);
            if (expedition == null) continue;
            foreach (var exit in map.Nodes.Where(n => n.Content is BlackFlowSpireNodeContent.Final
                         or BlackFlowSpireNodeContent.Boss or BlackFlowSpireNodeContent.Evacuate))
                Assert.True(map.FindShortestPath(expedition.Id, exit.Id).Count >= 4);
        }
        Assert.True(hasRoaming);
        Assert.Contains(BlackFlowSpireNodeContent.Employ, secondFloor);
        Assert.Contains(BlackFlowSpireNodeContent.Portal, secondFloor);
        Assert.Contains(BlackFlowSpireNodeContent.Sacrifice, secondFloor);
        Assert.Contains(BlackFlowSpireNodeContent.Rest, secondFloor);
        Assert.Equal(10, seenShops.Count);
        Assert.Equal(10, withoutShops.Count);
    }

    [Fact]
    public void FirstFloorExcludesRestrictedNodesEvenWithGuaranteedRolls()
    {
        var options = new BlackFlowSpireGenerationOptions
        {
            RestChancePercent = 100, SacrificeChancePercent = 100, ExpeditionChancePercent = 100,
            EmployChancePercent = 100, PortalChancePercent = 100, ResidentStrongholdChancePercent = 100,
            ShortcutChancePercent = 100
        };
        var layouts = new HashSet<string>();
        for (var i = 0; i < 60; i++)
        {
            var map = BlackFlowSpireMapGenerator.Generate($"restricted-{i}", 0, options);
            layouts.Add(map.LayoutId!);
            ResidentAssignments.Populate(map);
            Assert.Empty(map.RoamingResidents);
            Assert.DoesNotContain(map.Nodes, node => node.Content is BlackFlowSpireNodeContent.Rest
                or BlackFlowSpireNodeContent.Sacrifice or BlackFlowSpireNodeContent.Expedition
                or BlackFlowSpireNodeContent.Employ or BlackFlowSpireNodeContent.Portal
                or BlackFlowSpireNodeContent.BattleSavage);
            Assert.Contains(map.Nodes, node => node.Content == BlackFlowSpireNodeContent.Evacuate);
            BlackFlowSpireMapValidator.Validate(map);
        }
        Assert.Equal(3, layouts.Count);
    }

    [Fact]
    public void FirstFloorShopVariesWithinEachLayoutAndReplaysBySeed()
    {
        var positions = new Dictionary<string, HashSet<int>>();
        var variants = new HashSet<(string Layout, bool HasSecret)>();
        for (var i = 0; i < 60; i++)
        {
            var seed = $"shop-{i}";
            var map = BlackFlowSpireMapGenerator.Generate(seed);
            BlackFlowSpireMapValidator.Validate(map);
            var shop = Assert.Single(map.Nodes, node => node.Content == BlackFlowSpireNodeContent.Shop
                && node.Details?.VisualId != BlackFlowSpireNodeVisuals.SCRAP_SHOP);
            Assert.NotEqual(map.StartNodeId, shop.Id);
            var replay = BlackFlowSpireMapGenerator.Generate(seed).GetNode(shop.Id);
            Assert.Equal(BlackFlowSpireNodeContent.Shop, replay.Content);
            Assert.Equal(shop.Details?.VisualId, replay.Details?.VisualId);
            variants.Add((map.LayoutId!, map.Nodes.Any(node => node.Details?.VisualId == BlackFlowSpireNodeVisuals.SCRAP_SHOP)));
            if (!positions.ContainsKey(map.LayoutId!)) positions[map.LayoutId!] = [];
            positions[map.LayoutId!].Add(shop.Id);
        }
        Assert.Equal(3, positions.Count);
        foreach (var layout in positions.Keys)
        {
            Assert.Contains((layout, false), variants);
            Assert.Contains((layout, true), variants);
        }
        Assert.All(positions.Values, ids => Assert.True(ids.Count > 1));
    }

    [Fact]
    public void FirstFloorShopGuaranteeHandlesZeroEventSlotsAndExistingShops()
    {
        var combatOnly = new BlackFlowSpireGenerationOptions { EmptyWeight = 0, EventWeight = 0 };
        var map = BlackFlowSpireMapGenerator.Generate("combat", 0, combatOnly);
        Assert.Single(map.Nodes, node => node.Content == BlackFlowSpireNodeContent.Shop);
        var shopOnly = new BlackFlowSpireGenerationOptions { RegularEventWeight = 0, RewardWeight = 0 };
        map = BlackFlowSpireMapGenerator.Generate("shops", 0, shopOnly);
        Assert.InRange(map.Nodes.Count(node => node.Content == BlackFlowSpireNodeContent.Shop), 2, 3);
        Assert.Contains(map.Nodes, node => node.Content == BlackFlowSpireNodeContent.Shop && node.Details == null);
        map = BlackFlowSpireMapGenerator.Generate("combat", 1, combatOnly);
        Assert.DoesNotContain(map.Nodes, node => node.Content == BlackFlowSpireNodeContent.Shop);
    }

    [Fact]
    public void FirstFloorExitsUseScreenCoordinatesAndAllThreeLayouts()
    {
        var expected = new Dictionary<string, int[]>
        {
            ["floor-1-horizontal-fork"] = [14, 4],
            ["floor-1-single-exit"] = [9],
            ["floor-1-vertical-fork"] = [0, 14]
        };
        foreach (var layout in FloorLayout.ForFloor(0))
            Assert.Equal(expected[layout.Id], layout.Exits);
    }

    [Fact]
    public void SecondaryExitTriggersChoiceAndCannotBeRemovedFromSnapshot()
    {
        var map = BlackFlowSpireMapGenerator.Generate("second-exit", 1);
        var exit = map.Nodes.Single(node => node.Kind == BlackFlowSpireNodeKind.Exit && node.Id != map.BossNodeId);
        var progress = BlackFlowSpireTravelRules.CreateProgress(map);
        map.PositionNodeId = exit.Neighbors.First();
        BlackFlowSpireTravelRules.Move(map, progress, exit.Id);
        Assert.True(BlackFlowSpireFloorExitRules.IsPending(map, progress));
        var restored = BlackFlowSpireMapJson.Deserialize(BlackFlowSpireMapJson.Serialize(map));
        Assert.True(BlackFlowSpireFloorExitRules.IsPending(restored, progress));

        exit.Kind = BlackFlowSpireNodeKind.Empty;
        exit.Content = BlackFlowSpireNodeContent.Empty;
        Assert.Throws<InvalidDataException>(() => BlackFlowSpireMapValidator.Validate(map));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(4, false)]
    public void ShortcutAndXiaoBajieSurpriseShareExitFloors(int floor, bool enabled)
    {
        var options = BlackFlowSpireFloorPlan.GenerationOptions(floor) with { ShortcutChancePercent = 100 };
        var map = BlackFlowSpireMapGenerator.Generate("shortcut", floor, options);
        Assert.Equal(enabled ? 1 : 0, map.Nodes.Count(n => n.Content == BlackFlowSpireNodeContent.Evacuate));
        BlackFlowSpireMapValidator.Validate(map);

        // Use a winning roll on each floor so a random miss cannot hide an incorrect floor check.
        var progress = new BlackFlowSpireExplorationProgress { StepsTaken = 1 };
        var stream = $"xiaobajie-surprise/v1/{map.PositionNodeId}/{progress.StepsTaken}";
        map.Seed = Enumerable.Range(0, 10000).Select(i => $"surprise-{i}").First(seed =>
            new StableRandom(seed, floor, stream).Next(BlackFlowSpireIncidentRules.XiaoBajieSurpriseScale)
                < BlackFlowSpireIncidentRules.XiaoBajieSurprisePermyriadParts);
        var seen = new HashSet<string>();
        Assert.Equal(enabled, BlackFlowSpireIncidentRules.TryTriggerXiaoBajieSurprise(map, progress, seen));
        Assert.Equal(enabled, BlackFlowSpireIncidentRules.IsPending(map, progress));
        if (enabled)
        {
            Assert.Equal(BlackFlowSpireIncidentRules.SurpriseId, progress.IncidentProgress?.EventId);
            Assert.False(BlackFlowSpireIncidentRules.TryTriggerXiaoBajieSurprise(map, new() { StepsTaken = 1 }, seen));
        }
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(2, 2, 1)]
    public void PassagesAndVantageRespectFloorRestrictions(int floor, int passageCount, int vantageCount)
    {
        var options = BlackFlowSpireFloorPlan.GenerationOptions(floor) with
        {
            AssignTopia = false, DoorPairChancePercent = 100, VantagePointChancePercent = 100
        };
        var map = BlackFlowSpireMapGenerator.Generate("forced-special-nodes", floor, options);

        var passages = map.Nodes.Where(node => node.Content == BlackFlowSpireNodeContent.Door).ToArray();
        Assert.Equal(passageCount, passages.Length);
        Assert.Equal(vantageCount, map.Nodes.Count(node => node.Content == BlackFlowSpireNodeContent.Light));
        Assert.All(passages, passage =>
        {
            Assert.True(passage.Repeatable);
            Assert.True(passage.CanPassThrough);
            var partner = Assert.Single(passages, node => node.Id != passage.Id);
            Assert.Equal(partner.Id, passage.PairedNodeId);
        });
        BlackFlowSpireMapValidator.Validate(map);
    }

    [Fact]
    public void LayoutSelectionIgnoresInitialActionPoints()
    {
        var options = BlackFlowSpireFloorPlan.GenerationOptions(0) with { InitialActionPoints = 1 };

        var map = BlackFlowSpireMapGenerator.Generate("no-exit", 0, options);
        Assert.Equal(BlackFlowSpireMapGenerator.Generate("no-exit", 0).LayoutId, map.LayoutId);
        BlackFlowSpireMapValidator.Validate(map);
    }

    [Fact]
    public void SnapshotPreservesVisitedNodesAndAllowsResumingTravel()
    {
        var map = MapFixture.Create();
        var progress = BlackFlowSpireTravelRules.CreateProgress(map);
        BlackFlowSpireTravelRules.Move(map, progress, 7);
        BlackFlowSpireTravelRules.CompleteEncounter(map, progress);
        var json = BlackFlowSpireMapJson.Serialize(map);

        var restoredMap = BlackFlowSpireMapJson.Deserialize(json);
        var restoredProgress = Assert.IsType<BlackFlowSpireExplorationProgress>(
            JsonSerializer.Deserialize<BlackFlowSpireExplorationProgress>(JsonSerializer.Serialize(progress)));

        Assert.Equal(json, BlackFlowSpireMapJson.Serialize(restoredMap));
        Assert.Equal(7, restoredMap.PositionNodeId);
        Assert.True(restoredMap.GetNode(7).Visited);
        Assert.True(restoredMap.GetNode(7).Completed);
        Assert.True(restoredMap.GetNode(2).Revealed);
        var result = BlackFlowSpireTravelRules.Move(restoredMap, restoredProgress, 8);
        Assert.Equal(6, result.ActionPointsRemaining);
        Assert.Equal(2, restoredProgress.StepsTaken);
        Assert.True(restoredMap.GetNode(7).CreatedByCompletion);
    }

    [Fact]
    public void SnapshotRejectsOneWayRoadOnWriteAndRead()
    {
        var map = MapFixture.Create();
        map.GetNode(7).Neighbors.Remove(map.StartNodeId);

        Assert.Throws<InvalidDataException>(() => BlackFlowSpireMapJson.Serialize(map));
        Assert.Throws<InvalidDataException>(() => BlackFlowSpireMapJson.Deserialize(JsonSerializer.Serialize(map)));
    }
}
