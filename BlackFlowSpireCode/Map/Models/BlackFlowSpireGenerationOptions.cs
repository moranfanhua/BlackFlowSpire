namespace BlackFlowSpire.Map.Models;

public sealed record BlackFlowSpireGenerationOptions
{
    public int Width { get; init; } = 9;
    public int Height { get; init; } = 9;
    // Main map dimensions and node count are filled from the selected layout.
    public int NodeCount { get; init; } = 49;
    public int InitialActionPoints { get; init; } = BlackFlowSpireFloorPlan.Get(0).InitialActionPoints;
    public int MoveCost { get; init; } = 1;
    public int RevealRadius { get; init; } = 3;
    public int ExtraConnections { get; init; } = 4;
    public int EmptyWeight { get; init; } = 35;
    public int CombatWeight { get; init; } = 40;
    public int EventWeight { get; init; } = 25;
    public int ElitePercent { get; init; } = 20;
    public int RegularEventWeight { get; init; } = 60;
    public int RewardWeight { get; init; } = 20;
    public int ShopWeight { get; init; } = 20;
    // Replaces ordinary event/empty slots; never replaces battles, rewards, shops or the exit.
    public int DoorPairChancePercent { get; init; } = 30;
    public int ResidentStrongholdChancePercent { get; init; } = 30;
    public int VantagePointChancePercent { get; init; } = 30;
    public int ShortcutChancePercent { get; init; } = 15;
    public int RestChancePercent { get; init; } = 100;
    public int SacrificeChancePercent { get; init; } = 100;
    public int ExpeditionChancePercent { get; init; } = 100;
    public int EmployChancePercent { get; init; } = 30;
    public int PortalChancePercent { get; init; } = 100;
    public bool AssignTopia { get; init; } = true;
    public int PractopiaChancePercent { get; init; } = 35;
    public int SubPractopiaChancePercent { get; init; } = 65;
    public int UtopiaChancePercent { get; init; } = 25;
    public bool IsPortalMap { get; init; }
    public bool IsMultiplayer { get; init; }
    // Independent inputs for future Blackflow progression/difficulty systems.
    public int SecrecyLevel { get; init; }
    public bool GameOfLifeSplitUnlocked { get; init; }

    public void Validate()
    {
        if (Width is < 5 or > 31)
            throw new ArgumentOutOfRangeException(nameof(Width), "Width must be between 5 and 31.");
        if (Height is < 3 or > 31)
            throw new ArgumentOutOfRangeException(nameof(Height), "Height must be between 3 and 31.");
        if (NodeCount < 3 || NodeCount > Width * Height)
            throw new ArgumentOutOfRangeException(nameof(NodeCount));
        if (InitialActionPoints is < 1 or > 100_000)
            throw new ArgumentOutOfRangeException(nameof(InitialActionPoints));
        if (MoveCost is < 1 or > 1_000)
            throw new ArgumentOutOfRangeException(nameof(MoveCost));
        if (RevealRadius < 0)
            throw new ArgumentOutOfRangeException(nameof(RevealRadius));
        if (ExtraConnections < 0 || ExtraConnections > 2 * Width * Height)
            throw new ArgumentOutOfRangeException(nameof(ExtraConnections));
        if (ElitePercent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(ElitePercent));
        if (DoorPairChancePercent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(DoorPairChancePercent));
        if (ResidentStrongholdChancePercent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(ResidentStrongholdChancePercent));
        if (VantagePointChancePercent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(VantagePointChancePercent));
        if (ShortcutChancePercent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(ShortcutChancePercent));
        if (RestChancePercent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(RestChancePercent));
        if (SacrificeChancePercent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(SacrificeChancePercent));
        if (ExpeditionChancePercent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(ExpeditionChancePercent));
        if (EmployChancePercent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(EmployChancePercent));
        if (PortalChancePercent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(PortalChancePercent));
        if (PractopiaChancePercent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(PractopiaChancePercent));
        if (SubPractopiaChancePercent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(SubPractopiaChancePercent));
        if (UtopiaChancePercent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(UtopiaChancePercent));
        if (SecrecyLevel < 0)
            throw new ArgumentOutOfRangeException(nameof(SecrecyLevel));
        ValidateWeights(EmptyWeight, CombatWeight, EventWeight);
        ValidateWeights(RegularEventWeight, RewardWeight, ShopWeight);
    }

    private static void ValidateWeights(params int[] weights)
    {
        if (weights.Any(w => w is < 0 or > 1_000_000) || weights.Sum() == 0)
            throw new ArgumentException("Weights must be nonnegative, at most 1,000,000, and have a positive total.");
    }
}
