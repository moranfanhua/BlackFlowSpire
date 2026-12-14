using Godot;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace BlackFlowSpire.Enemies;

internal static class SarkazVisuals
{
    internal const string Directory = "res://BlackFlowSpire/Animations/Enemies/Sarkaz/";

    internal static void SetEye(NCreatureVisuals visuals, bool awake)
    {
        if (visuals.GetNodeOrNull<Node2D>("StandbyEye") is { } previous)
        {
            visuals.RemoveChild(previous);
            previous.QueueFree();
        }
        var eye = GD.Load<PackedScene>(Directory + (awake ? "Awake.tscn" : "Standby.tscn")).Instantiate<Node2D>();
        eye.Name = "StandbyEye";
        eye.Position = new Vector2(0, visuals.GetNode<Control>("Bounds").Position.Y);
        visuals.AddChild(eye);
    }

    internal static void Slash(AttackCommand attack) => Animate(attack, "Slash", 19);
    internal static void Sweep(AttackCommand attack) => Animate(attack, "Sweep", 34);

    private static void Animate(AttackCommand attack, string effect, int frame)
    {
        attack.WithAttackerAnim("Attack", frame / 30f).AfterAttackerAnim(() =>
        {
            Play(attack.Attacker!, effect);
            return Task.CompletedTask;
        }).WithHitVfxNode(target =>
        {
            if (target.GetCreatureNode() is not { } node || target.GetVfxContainer() is not { } layer) return null;
            var anchor = effect == "Sweep" ? node.Visuals.GlobalPosition : node.VfxSpawnPosition;
            return EnemyVisuals.CreateEffect(Directory + effect + "Hit.tscn", layer.GetGlobalTransform().AffineInverse() * anchor);
        });
    }

    internal static void Alarm(Creature owner) => Play(owner, "Alarm");

    private static void Play(Creature owner, string effect)
    {
        if (owner.GetCreatureNode() is not { } node || owner.GetVfxContainer() is not { } layer) return;
        var origin = layer.GetGlobalTransform().AffineInverse() * node.Visuals.GlobalPosition;
        layer.AddChild(EnemyVisuals.CreateEffect(Directory + effect + ".tscn", origin));
    }
}
