using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Topia;

namespace BlackFlowSpire.Map.Generation;

public static class BlackFlowSpireMapGenerator
{
    public static BlackFlowSpireMap Generate(string seed, int actIndex = 0, BlackFlowSpireGenerationOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(seed);
        if (seed.Length > 256)
            throw new ArgumentException("Seed must not exceed 256 characters.", nameof(seed));
        ArgumentOutOfRangeException.ThrowIfNegative(actIndex);
        var floor = BlackFlowSpireFloorPlan.Get(actIndex);
        var settings = options ?? BlackFlowSpireFloorPlan.GenerationOptions(actIndex);
        var candidates = FloorLayout.ForFloor(actIndex);
        var layout = candidates[new StableRandom(seed, actIndex, "layout").Next(candidates.Count)];
        settings = settings with { Width = layout.Width, Height = layout.Height, NodeCount = layout.Roads.Count };
        settings.Validate();
        var content = new StableRandom(seed, actIndex, "content");
        var startId = layout.Start;
        var nodes = new SortedDictionary<int, BlackFlowSpireNode>();
        foreach (var (id, neighbors) in layout.Roads)
            nodes.Add(id, new BlackFlowSpireNode
            {
                Id = id, X = id % layout.Width, Y = id / layout.Width, Neighbors = [.. neighbors]
            });

        var ordinaryNodes = nodes.Values.Where(n => n.Id != startId && !layout.Exits.Contains(n.Id)).ToList();
        var kinds = Allocate(ordinaryNodes.Count, content,
            (BlackFlowSpireNodeKind.Empty, settings.EmptyWeight),
            (BlackFlowSpireNodeKind.Combat, settings.CombatWeight),
            (BlackFlowSpireNodeKind.Event, settings.EventWeight));
        for (var i = 0; i < ordinaryNodes.Count; i++)
            ordinaryNodes[i].Kind = kinds[i];

        var combatNodes = ordinaryNodes.Where(n => n.Kind == BlackFlowSpireNodeKind.Combat).ToList();
        if (actIndex == 1)
        {
            // Floor two can roll no emergencies, even after a successful hunt.
            foreach (var node in combatNodes)
                node.Content = RollCombatContent(settings, content);
        }
        else
        {
            var combatContents = Allocate(combatNodes.Count, content,
                (BlackFlowSpireNodeContent.NormalCombat, 100 - settings.ElitePercent),
                (BlackFlowSpireNodeContent.EliteCombat, settings.ElitePercent));
            for (var i = 0; i < combatNodes.Count; i++)
                combatNodes[i].Content = combatContents[i];
        }

        var eventNodes = ordinaryNodes.Where(n => n.Kind == BlackFlowSpireNodeKind.Event).ToList();
        var eventContents = AllocateEvents(eventNodes.Count, settings, content, seed, actIndex);
        for (var i = 0; i < eventNodes.Count; i++)
            eventNodes[i].Content = eventContents[i];

        // Small layouts can round the shop quota to zero. Prefer a clearing so
        // the guarantee preserves battles, rewards and the ordinary event pool.
        if (actIndex == 0 && !eventContents.Contains(BlackFlowSpireNodeContent.Shop))
        {
            var slots = ordinaryNodes.Where(node => node.Kind == BlackFlowSpireNodeKind.Empty).ToList();
            if (slots.Count == 0) slots = eventNodes.Count > 0 ? eventNodes : ordinaryNodes;
            var shop = slots[new StableRandom(seed, actIndex, "first-floor-shop").Next(slots.Count)];
            shop.Kind = BlackFlowSpireNodeKind.Event;
            shop.Content = BlackFlowSpireNodeContent.Shop;
        }

        var traders = ordinaryNodes.Where(node => node.Content == BlackFlowSpireNodeContent.Shop).ToArray();
        foreach (var trader in traders)
            trader.Details = RollShopDetails(content);

        // Keep a rolled secret trader when there is room for both variants.
        if (actIndex == 0 && traders.All(node => node.Details?.VisualId == BlackFlowSpireNodeVisuals.SCRAP_SHOP))
        {
            var clearings = ordinaryNodes.Where(node => node.Kind == BlackFlowSpireNodeKind.Empty).ToArray();
            var pool = clearings.Length > 0 ? clearings : traders;
            var regular = pool[new StableRandom(seed, actIndex, "first-floor-regular-shop").Next(pool.Length)];
            regular.Kind = BlackFlowSpireNodeKind.Event;
            regular.Content = BlackFlowSpireNodeContent.Shop;
            regular.Details = null;
        }

        nodes[startId].Revealed = true;
        nodes[startId].Completed = true;
        foreach (var id in layout.Exits)
        {
            nodes[id].Kind = floor.ExitContent == BlackFlowSpireNodeContent.Boss
                ? BlackFlowSpireNodeKind.Boss : BlackFlowSpireNodeKind.Exit;
            nodes[id].Content = floor.ExitContent;
            nodes[id].Revealed = true;
        }

        var map = new BlackFlowSpireMap
        {
            Seed = seed, ActIndex = actIndex, Options = settings,
            LayoutId = layout.Id, StartNodeId = startId, BossNodeId = layout.Exits[0], PositionNodeId = startId, Nodes = nodes.Values.ToList()
        };
        BlackFlowSpireTopiaAssignments.Populate(map);
        SpecialNodeAssignments.Populate(map);
        BlackFlowSpireFog.RevealNearby(map);
        foreach (var node in map.Nodes.Where(node => node.Content == BlackFlowSpireNodeContent.Light))
            BlackFlowSpireVantageRules.RevealOnAppearance(map, node);
        return map;
    }

    private static BlackFlowSpireNodeContent RollCombatContent(BlackFlowSpireGenerationOptions options, StableRandom random) =>
        random.Next(100) < options.ElitePercent ? BlackFlowSpireNodeContent.EliteCombat : BlackFlowSpireNodeContent.NormalCombat;

    internal static void RerollNode(BlackFlowSpireNode node, BlackFlowSpireGenerationOptions options, StableRandom random)
    {
        var kind = random.Next(options.EmptyWeight + options.CombatWeight + options.EventWeight);
        node.Kind = kind < options.EmptyWeight ? BlackFlowSpireNodeKind.Empty
            : kind < options.EmptyWeight + options.CombatWeight ? BlackFlowSpireNodeKind.Combat : BlackFlowSpireNodeKind.Event;
        node.Content = node.Kind switch
        {
            BlackFlowSpireNodeKind.Combat => RollCombatContent(options, random),
            BlackFlowSpireNodeKind.Event => RollEventContent(options, random),
            _ => BlackFlowSpireNodeContent.Empty
        };
        node.CombatSetup = null;
        node.Details = node.Content == BlackFlowSpireNodeContent.Shop ? RollShopDetails(random) : null;
        node.Repeatable = false;
        node.CanPassThrough = false;
        node.CreatedByCompletion = false;
        node.VantageActivated = false;
    }

    private static BlackFlowSpireNodeDetailsSource? RollShopDetails(StableRandom random) =>
        random.Next(2) == 0 ? new() { VisualId = BlackFlowSpireNodeVisuals.SCRAP_SHOP } : null;

    private static BlackFlowSpireNodeContent RollEventContent(BlackFlowSpireGenerationOptions options, StableRandom random)
    {
        var content = random.Next(options.RegularEventWeight + options.RewardWeight + options.ShopWeight);
        if (content < options.RegularEventWeight) return BlackFlowSpireNodeContent.Event;
        return content < options.RegularEventWeight + options.RewardWeight
            ? BlackFlowSpireNodeContent.Reward : BlackFlowSpireNodeContent.Shop;
    }

    private static List<BlackFlowSpireNodeContent> AllocateEvents(int count, BlackFlowSpireGenerationOptions settings,
        StableRandom content, string seed, int actIndex)
    {
        var events = Allocate(count, content,
            (BlackFlowSpireNodeContent.Event, settings.RegularEventWeight),
            (BlackFlowSpireNodeContent.Reward, settings.RewardWeight),
            (BlackFlowSpireNodeContent.Shop, settings.ShopWeight));
        if (actIndex == 0) return events;

        // Stochastic rounding preserves the expected number of shops even on small layouts.
        var total = settings.RegularEventWeight + settings.RewardWeight + settings.ShopWeight;
        var quota = count * settings.ShopWeight;
        var shops = quota / total;
        var random = new StableRandom(seed, actIndex, "shop-quota");
        if (random.Next(total) < quota % total) shops++;
        // Adjust the shuffled allocation in place, preserving rewards and the last incident.
        var delta = shops - events.Count(kind => kind == BlackFlowSpireNodeContent.Shop);
        if (delta < 0)
            events[events.IndexOf(BlackFlowSpireNodeContent.Shop)] = settings.RegularEventWeight > 0
                ? BlackFlowSpireNodeContent.Event : BlackFlowSpireNodeContent.Reward;
        else if (delta > 0)
        {
            var source = settings.RegularEventWeight > 0 ? BlackFlowSpireNodeContent.Event : BlackFlowSpireNodeContent.Reward;
            if (events.Count(kind => kind == source) > (source == BlackFlowSpireNodeContent.Event ? 1 : 0))
                events[events.IndexOf(source)] = BlackFlowSpireNodeContent.Shop;
        }
        if (delta != 0) random.Shuffle(events);
        return events;
    }

    // Largest-remainder allocation keeps counts within one node of requested proportions.
    private static List<T> Allocate<T>(int count, StableRandom random, params (T Value, int Weight)[] choices)
    {
        var total = choices.Sum(c => (long)c.Weight);
        var counts = choices.Select(c => (int)((long)count * c.Weight / total)).ToArray();
        var remaining = count - counts.Sum();
        var remainderOrder = choices.Select((c, i) => (Index: i, Remainder: (long)count * c.Weight % total))
            .OrderByDescending(c => c.Remainder).ThenBy(c => c.Index).ToList();
        foreach (var entry in remainderOrder.Take(remaining)) counts[entry.Index]++;
        var bag = new List<T>(count);
        for (var i = 0; i < choices.Length; i++)
            for (var j = 0; j < counts[i]; j++) bag.Add(choices[i].Value);
        random.Shuffle(bag);
        return bag;
    }
}
