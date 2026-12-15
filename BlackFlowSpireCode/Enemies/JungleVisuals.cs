using MegaCrit.Sts2.Core.Commands.Builders;

namespace BlackFlowSpire.Enemies;

internal static class JungleVisuals
{
    private const string Directory = "res://BlackFlowSpire/Animations/Enemies/Jungle/";

    internal static void Attack(AttackCommand attack, int frame, string hit, string? cast = null) =>
        EnemyVisuals.Attack(attack, Directory, frame, hit, cast);
}
