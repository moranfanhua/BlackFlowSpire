using BlackFlowSpire.Abstract.Combat;

namespace BlackFlowSpire.BattleDevices;

internal static class BlackFlowSpireBattleDeviceRegistry
{
    private static readonly Dictionary<string, Type> Types = typeof(BlackFlowSpireBattleDevice).Assembly.GetTypes()
        .Where(t => !t.IsAbstract && t.IsSubclassOf(typeof(BlackFlowSpireBattleDevice)))
        .ToDictionary(t => Instantiate(t).Id, StringComparer.Ordinal);

    private static BlackFlowSpireBattleDevice Instantiate(Type type) =>
        (BlackFlowSpireBattleDevice)Activator.CreateInstance(type)!;

    internal static Type Resolve(string id) => Types.TryGetValue(id, out var type) ? type
        : throw new InvalidDataException($"Unknown battle device: {id}");

    internal static BlackFlowSpireBattleDevice Create(string id) => Instantiate(Resolve(id));
}
