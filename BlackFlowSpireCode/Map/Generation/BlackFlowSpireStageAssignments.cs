using BlackFlowSpire.Abstract.Stages;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Stages;

namespace BlackFlowSpire.Map.Generation;

public sealed record BlackFlowSpireStageAssignment(string EncounterId, ulong Seed, BlackFlowSpireStageSnapshot Stage);

public static class BlackFlowSpireStageAssignments
{
    public static IReadOnlyDictionary<int, BlackFlowSpireStageAssignment> Build(BlackFlowSpireMap map, string region, string? bossEncounterId)
    {
        var pool = CombatPool(map, region);
        if (pool.Count == 0) throw new ArgumentException("No stages are configured for this region.", nameof(region));
        var boss = map.ActIndex == 2 && !map.IsPortal
            ? ThirdFloorBoss(map)
            : bossEncounterId == null ? null : BlackFlowSpireStageCatalog.FindBossByEncounter(bossEncounterId);
        var random = new StableRandom(map.Seed, map.ActIndex, "stage-assignments/v1");
        return Build(map.Nodes, pool, boss, random, uniformStage: BlackFlowSpirePortalRules.UsesUniformCombatStage(map));
    }

    private static BlackFlowSpireBossStageDefinition ThirdFloorBoss(BlackFlowSpireMap map)
    {
        var pool = BlackFlowSpireStageCatalog.Definitions.OfType<BlackFlowSpireBossStageDefinition>()
            .Where(stage => stage.Region == "RO6_3").OrderBy(stage => stage.Id, StringComparer.Ordinal).ToArray();
        var random = new StableRandom(map.Seed, map.ActIndex, "forest-boss/v1");
        return pool[random.Next(pool.Length)];
    }

    // Multiple forest floors share a native act. Prefer the pool of the actual forest floor.
    private static IReadOnlyList<BlackFlowSpireStageDefinition> CombatPool(BlackFlowSpireMap map, string region)
    {
        var pool = BlackFlowSpireStageCatalog.ForRegion($"RO6_{map.ActIndex + 1}");
        // Keep the native variety while Farewell Rite is the only fifth-floor encounter.
        if (map.ActIndex == 4 && pool.Count == 1 &&
            string.Equals(region, "GLORY", StringComparison.OrdinalIgnoreCase))
            return [.. pool, .. BlackFlowSpireStageCatalog.ForRegion(region)];
        return pool.Count > 0 ? pool : BlackFlowSpireStageCatalog.ForRegion(region);
    }

    internal static BlackFlowSpireStageAssignment? BuildHunt(BlackFlowSpireMap map)
    {
        if (map.IsPortal) return null;
        var region = $"RO6_{map.ActIndex + 1}";
        var boss = map.GetNode(map.BossNodeId).CombatSetup?.Stage;
        var pairedHunt = boss == null ? null :
            (BlackFlowSpireStageCatalog.Get(boss.StageId) as BlackFlowSpireBossStageDefinition)?.HuntStageId;
        // An unpaired forest boss uses the fallback hunt, never another boss's paired encounter.
        if (map.ActIndex == 2 && boss != null && pairedHunt == null) return null;
        var pool = BlackFlowSpireStageCatalog.Definitions.OfType<BlackFlowSpireHuntStageDefinition>()
            .Where(stage => stage.Region == region && (pairedHunt == null || stage.Id == pairedHunt))
            .OrderBy(stage => stage.Id, StringComparer.Ordinal).ToArray();
        if (pool.Length == 0 && pairedHunt != null)
            throw new InvalidDataException($"Missing paired hunt {pairedHunt} in {region}.");
        if (pool.Length == 0) return null;
        var random = new StableRandom(map.Seed, map.ActIndex, "hunt-stage/v1");
        var snapshot = pool[random.Next(pool.Length)].CreateSnapshot(BlackFlowSpireBattleVariant.Normal);
        var seed = ((ulong)(uint)random.Next(int.MaxValue) << 32) | (uint)random.Next(int.MaxValue);
        return new(snapshot.SourceEncounterId, seed, snapshot);
    }

    internal static IReadOnlyDictionary<int, BlackFlowSpireStageAssignment> BuildRefreshed(BlackFlowSpireMap map, string region,
        StableRandom random) =>
        Build(map.Nodes.Where(node => node.Content is BlackFlowSpireNodeContent.NormalCombat or BlackFlowSpireNodeContent.EliteCombat
                && node.CombatSetup == null),
            CombatPool(map, region), boss: null, random, uniformStage: false);

    private static IReadOnlyDictionary<int, BlackFlowSpireStageAssignment> Build(IEnumerable<BlackFlowSpireNode> nodes,
        IReadOnlyList<BlackFlowSpireStageDefinition> pool, BlackFlowSpireStageDefinition? boss, StableRandom random,
        bool uniformStage)
    {
        var bags = new Dictionary<BlackFlowSpireBattleVariant, Queue<BlackFlowSpireStageDefinition>>();
        var sharedStage = uniformStage ? pool[random.Next(pool.Count)] : null;
        var result = new Dictionary<int, BlackFlowSpireStageAssignment>();
        foreach (var node in nodes.Where(node => node.Content is BlackFlowSpireNodeContent.NormalCombat
                     or BlackFlowSpireNodeContent.EliteCombat or BlackFlowSpireNodeContent.Boss).OrderBy(node => node.Id))
        {
            var variant = node.Content switch
            {
                BlackFlowSpireNodeContent.NormalCombat => BlackFlowSpireBattleVariant.Normal,
                BlackFlowSpireNodeContent.EliteCombat => BlackFlowSpireBattleVariant.Emergency,
                BlackFlowSpireNodeContent.Boss => BlackFlowSpireBattleVariant.Boss,
                _ => throw new InvalidDataException("Combat node has non-combat content.")
            };
            BlackFlowSpireStageDefinition definition;
            if (variant == BlackFlowSpireBattleVariant.Boss)
                definition = boss ?? throw new InvalidDataException("A boss node requires a dedicated stage.");
            else if (sharedStage != null)
                definition = sharedStage;
            else
            {
                if (!bags.TryGetValue(variant, out var bag) || bag.Count == 0)
                {
                    var shuffled = pool.ToList();
                    random.Shuffle(shuffled);
                    bags[variant] = bag = new Queue<BlackFlowSpireStageDefinition>(shuffled);
                }
                definition = bag.Dequeue();
            }
            var seed = ((ulong)(uint)random.Next(int.MaxValue) << 32) | (uint)random.Next(int.MaxValue);
            var snapshot = definition.CreateSnapshot(variant);
            result.Add(node.Id, new(snapshot.SourceEncounterId, seed, snapshot));
        }
        return result;
    }
}
