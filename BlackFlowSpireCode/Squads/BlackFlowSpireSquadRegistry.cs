using BlackFlowSpire.Abstract.Squads;

namespace BlackFlowSpire.Squads;

public static class BlackFlowSpireSquadRegistry
{
    private static readonly Dictionary<int, BlackFlowSpireSquadBehavior> ById = new();
    public static IReadOnlyList<BlackFlowSpireSquadBehavior> All { get; }

    static BlackFlowSpireSquadRegistry()
    {
        var baseType = typeof(BlackFlowSpireSquadBehavior);
        var byOrder = new SortedDictionary<int, BlackFlowSpireSquadBehavior>();
        foreach (var type in baseType.Assembly.GetTypes())
        {
            if (type.IsAbstract || !type.IsSubclassOf(baseType)) continue;
            var squad = (BlackFlowSpireSquadBehavior)Activator.CreateInstance(type, nonPublic: true)!;
            if (squad.Id <= 0 || squad.IconId <= 0)
                throw new InvalidOperationException($"Invalid squad or icon ID on {type.Name}.");
            if (!ById.TryAdd(squad.Id, squad))
                throw new InvalidOperationException($"Duplicate squad ID {squad.Id}: {ById[squad.Id].GetType().Name} and {type.Name}.");
            if (!byOrder.TryAdd(squad.Order, squad))
                throw new InvalidOperationException($"Duplicate squad order {squad.Order}: {byOrder[squad.Order].GetType().Name} and {type.Name}.");
        }
        if (byOrder.Count == 0) throw new InvalidOperationException("No squad definitions found.");
        All = Array.AsReadOnly(byOrder.Values.ToArray());
    }

    public static BlackFlowSpireSquadBehavior? Find(int id) => ById.GetValueOrDefault(id);
    public static BlackFlowSpireSquadBehavior Get(int id) => ById[id];
}
