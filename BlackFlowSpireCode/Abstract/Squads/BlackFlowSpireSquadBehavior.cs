using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Parts;

namespace BlackFlowSpire.Abstract.Squads;

public readonly record struct SquadContext(BlackFlowSpireMap Map, BlackFlowSpireExplorationProgress Progress,
    BlackFlowSpireEngineInventory Engine);

// One shared instance per definition. Mutable data belongs to the run, never to a behavior.
public abstract class BlackFlowSpireSquadBehavior(int id, int? iconId = null)
{
    public int Id { get; } = id;
    public int IconId { get; } = iconId ?? id;
    public virtual int Order => Id;
    public string NameKey => $"SQUAD.{Id}.name";
    public string DescriptionKey => $"SQUAD.{Id}.description";

    public virtual void OnSelected(SquadContext context) { }
    public virtual void OnFloorEntered(SquadContext context) { }

    public virtual (int Current, int Maximum) StartingLife(int current, int maximum) => (current, maximum);
    public virtual int LifeAfterVictory(int current, int maximum) => current;

    public virtual int ShieldAfterVictory(int shield) => shield;
    public virtual int ReserveCardCount => 0;
    public virtual int UncommonReserveCardCount => 0;
    public virtual void OnTraderEntered(SquadContext context) { }

    public virtual int StartingIngots => 0;
    public virtual int StartingHope => 0;

    public virtual decimal AllyStatMultiplier => 1m;

    public virtual bool IgnoresPractopiaDirectives => false;
    public virtual BlackFlowSpireGenerationOptions AfterHunt(BlackFlowSpireGenerationOptions options) => options;

    public virtual IReadOnlyList<BlackFlowSpireCollectible> OnIdealSourceCleared(SquadContext context) => [];

    public virtual int SaleBonusIngots(BlackFlowSpireExplorationProgress progress, int nodeId, int sold) => 0;

    public virtual int StartingCollectible => 0;

    public virtual bool FreeEmployRefresh => false;

    public virtual int FirstAttackInjury => 0;

    public virtual BlackFlowSpireShopOfferKind? Specialty => null;
    public virtual (int Uncommon, int Rare) RecruitCosts(BlackFlowSpireShopOfferKind kind) =>
        kind == Specialty ? (1, 4) : (2, 6);

    public virtual (int Uncommon, int Rare) UpgradeCosts(BlackFlowSpireShopOfferKind kind)
    {
        var costs = RecruitCosts(kind);
        return (Math.Max(0, costs.Uncommon / 2), Math.Max(0, costs.Rare / 2));
    }

    public virtual bool CanConvertBattleTicket => false;
    public virtual bool ConvertToColorless(BlackFlowSpireMap map, string battle, ulong player) => false;
}
