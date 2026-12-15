using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace BlackFlowSpire.Enemies;

internal static class JungleVisuals
{
    private const string Directory = "res://BlackFlowSpire/Animations/Enemies/Jungle/";

    internal static void Attack(AttackCommand attack, int frame, string hit, string? cast = null)
    {
        attack.WithAttackerAnim("Attack", frame / 30f).WithHitVfxNode(target =>
        {
            if (target.GetCreatureNode() is not { } node || target.GetVfxContainer() is not { } layer) return null;
            return EnemyVisuals.CreateEffect(Directory + hit + ".tscn", layer.GetGlobalTransform().AffineInverse() * node.VfxSpawnPosition);
        });
        if (cast == null) return;
        attack.AfterAttackerAnim(() =>
        {
            if (attack.Attacker is { } owner && owner.GetCreatureNode() is { } node && owner.GetVfxContainer() is { } layer)
            {
                var origin = layer.GetGlobalTransform().AffineInverse() * node.Visuals.GlobalPosition;
                layer.AddChild(EnemyVisuals.CreateEffect(Directory + cast + ".tscn", origin));
            }
            return Task.CompletedTask;
        });
    }
}
