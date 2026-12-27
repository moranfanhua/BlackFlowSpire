using BlackFlowSpire.Abstract.Squads;

namespace BlackFlowSpire.Squads.Definitions;

internal sealed class CommandSquad() : BlackFlowSpireSquadBehavior(1)
{
    public override (int Current, int Maximum) StartingLife(int current, int maximum) =>
        (checked(current + 2), checked(maximum + 2));

    public override int ShieldAfterVictory(int shield) => shield < 5 ? shield + 1 : shield;

    public override int LifeAfterVictory(int current, int maximum) =>
        current > 0 && current < maximum ? current + 1 : current;
}
