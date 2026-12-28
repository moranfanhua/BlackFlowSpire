using BlackFlowSpire.Abstract.Squads;
using BlackFlowSpire.Parts;

namespace BlackFlowSpire.Recruitment;

internal enum RecruitTier { Basic, Common, Uncommon, Rare }
internal enum RecruitAction { NewCard, UpgradeDeckCard }

internal readonly record struct RecruitPrice(int BaseHopeCost, int HopeCost, bool IsTemporaryFree);

internal static class RecruitRules
{
    internal const int PerTier = 4;

    internal static IEnumerable<T> DrawTier<T>(IReadOnlyList<T> pool, Func<int, int> next)
    {
        if (pool.Count == 0) yield break;
        for (var i = 0; i < PerTier; i++)
            yield return pool[next(pool.Count)];
    }

    internal static RecruitPrice Quote(BlackFlowSpireSquadBehavior? squad, BlackFlowSpireShopOfferKind kind,
        RecruitAction action, RecruitTier tier, bool temporary)
    {
        bool upgrade = action == RecruitAction.UpgradeDeckCard;
        if (tier == RecruitTier.Basic && !upgrade) throw new ArgumentOutOfRangeException(nameof(tier));
        if (tier is RecruitTier.Basic or RecruitTier.Common) return new(0, 0, false);
        (int Uncommon, int Rare) basis = upgrade ? (1, 3) : (2, 6);
        var costs = (upgrade ? squad?.UpgradeCosts(kind) : squad?.RecruitCosts(kind)) ?? basis;
        bool free = temporary && !upgrade && tier == RecruitTier.Uncommon;
        return tier switch
        {
            RecruitTier.Uncommon => new(basis.Uncommon, free ? 0 : Math.Max(0, costs.Uncommon), free),
            RecruitTier.Rare => new(basis.Rare, Math.Max(0, costs.Rare), false),
            _ => throw new ArgumentOutOfRangeException(nameof(tier))
        };
    }
}
