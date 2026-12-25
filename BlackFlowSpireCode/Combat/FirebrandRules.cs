namespace BlackFlowSpire.Combat;

internal static class FirebrandRules
{
    internal const int MaxSteps = 3;

    internal static int Damage(int skills, bool increasing)
    {
        int steps = Math.Clamp(skills, 0, MaxSteps);
        return increasing ? 3 + 3 * steps : 12 - 3 * steps;
    }
}
