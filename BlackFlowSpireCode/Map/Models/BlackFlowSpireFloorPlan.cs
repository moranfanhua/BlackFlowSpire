namespace BlackFlowSpire.Map.Models;

public sealed record BlackFlowSpireFloorDefinition(int SourceActIndex, BlackFlowSpireNodeContent ExitContent,
    int InitialActionPoints, bool AllowPassages = true, bool AllowVantagePoints = true);

// Floor indices are zero-based; source acts refer to the original three-act run.
public static class BlackFlowSpireFloorPlan
{
    public static IReadOnlyList<BlackFlowSpireFloorDefinition> Floors { get; } = Array.AsReadOnly<BlackFlowSpireFloorDefinition>(
    [
        new(0, BlackFlowSpireNodeContent.Final, InitialActionPoints: 6, AllowPassages: false, AllowVantagePoints: false),
        new(0, BlackFlowSpireNodeContent.Final, InitialActionPoints: 6),
        new(1, BlackFlowSpireNodeContent.Boss, InitialActionPoints: 7),
        new(1, BlackFlowSpireNodeContent.Final, InitialActionPoints: 8),
        new(2, BlackFlowSpireNodeContent.Boss, InitialActionPoints: 8)
    ]);

    public static BlackFlowSpireFloorDefinition Get(int actIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(actIndex);
        if (actIndex >= Floors.Count) throw new ArgumentOutOfRangeException(nameof(actIndex));
        return Floors[actIndex];
    }

    public static BlackFlowSpireGenerationOptions GenerationOptions(int actIndex)
    {
        return new() { InitialActionPoints = Get(actIndex).InitialActionPoints };
    }
}
