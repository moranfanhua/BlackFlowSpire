using BlackFlowSpire.Abstract.RecruitSets;
using Kind = BlackFlowSpire.Parts.BlackFlowSpireShopOfferKind;

namespace BlackFlowSpire.RecruitSets;

internal static class RecruitSetRegistry
{
    internal static readonly Kind[] Packs = [Kind.AttackPack, Kind.SkillPack, Kind.PowerPack, Kind.ColorlessPack];
    internal static readonly IReadOnlyDictionary<int, RecruitSet> All = typeof(RecruitSet).Assembly.GetTypes()
        .Where(t => !t.IsAbstract && t.IsSubclassOf(typeof(RecruitSet)))
        .Select(t => (RecruitSet)Activator.CreateInstance(t, nonPublic: true)!)
        .OrderBy(set => set.Id).ToDictionary(set => set.Id);

    static RecruitSetRegistry()
    {
        foreach (var set in All.Values)
            if (set.Id <= 0 || !set.Random && (set.Tickets.Count != 3 || set.Tickets.Any(k => !Packs.Contains(k))))
                throw new InvalidOperationException($"Invalid recruit set {set.Id}.");
    }

    internal static (Kind[] Tickets, int TemporarySlot) Roll(RecruitSet set, Kind[] available,
        Kind[] uncommon, Func<int, int> next)
    {
        if (!set.Random) return (set.Tickets.ToArray(), -1);
        var free = next(3);
        var tickets = new Kind[3];
        for (var i = 0; i < tickets.Length; i++)
        {
            var pool = i == free ? uncommon : available;
            tickets[i] = pool[next(pool.Length)];
        }
        return (tickets, free);
    }
}
