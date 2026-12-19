using BlackFlowSpire.Abstract.Combat;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace BlackFlowSpire.Enemies;

internal static class EnemyVisuals
{
    private static readonly Action<NCreature, Node> UpdateBounds =
        AccessTools.Method(typeof(NCreature), "UpdateBounds", [typeof(Node)]).CreateDelegate<Action<NCreature, Node>>();

    internal static void RefreshBounds(NCreature node) => UpdateBounds(node, node.Visuals);

    internal static NCreatureVisuals Create(string key)
    {
        var visuals = new NCreatureVisuals { Name = "CreatureVisuals" };
        void Attach(Node node)
        {
            visuals.AddChild(node);
            node.Owner = visuals;
            node.UniqueNameInOwner = true;
        }

        var body = new EnemyBody { Name = "Visuals" };
        body.Initialize(key);
        Attach(body);
        Attach(new Control { Name = "Bounds", Size = body.BodyBounds.Size, MouseFilter = Control.MouseFilterEnum.Ignore });
        Attach(new Marker2D { Name = "CenterPos" });
        Attach(new Marker2D { Name = "IntentPos" });
        PositionAnchors(visuals, body, Vector2.Zero);
        return visuals;
    }

    private const float IntentClearance = 40f;

    internal static void SetFormationScale(NCreature node, float scale)
    {
        if (node.Visuals.Body is not EnemyBody body || body.Scale.X == scale) return;
        var visuals = node.Visuals;
        // Keep flight offsets and extra intent clearance (e.g. the standby eye).
        float ratio = scale / body.Scale.X;
        body.Scale = Vector2.One * scale;
        visuals.Bounds.Position *= ratio;
        visuals.Bounds.Size = body.BodyBounds.Size * scale;
        visuals.GetNode<Marker2D>("CenterPos").Position *= ratio;
        // Native intent icons and damage labels keep their original size.
        var clearance = Vector2.Up * IntentClearance;
        visuals.IntentPosition.Position = (visuals.IntentPosition.Position - clearance) * ratio + clearance;
        if (visuals.GetNodeOrNull<Node2D>("StandbyEye") is { } eye)
            eye.Position *= ratio;
        RefreshBounds(node);
    }

    internal static void SetAnchorOffset(NCreature node, Vector2 offset)
    {
        if (node.Visuals.Body is not EnemyBody body) return;
        PositionAnchors(node.Visuals, body, offset);
        RefreshBounds(node);
    }

    private static void PositionAnchors(NCreatureVisuals visuals, EnemyBody body, Vector2 offset)
    {
        var bounds = body.BodyBounds;
        visuals.GetNode<Control>("Bounds").Position = (bounds.Position + offset) * body.Scale;
        visuals.GetNode<Marker2D>("CenterPos").Position = (Vector2.Up * body.HitHeight + offset) * body.Scale;
        visuals.GetNode<Marker2D>("IntentPos").Position =
            (Vector2.Up * Math.Max(body.HeadHeight, -bounds.Position.Y) + offset) * body.Scale + Vector2.Up * IntentClearance;
    }

    internal static void Attack(AttackCommand attack, string directory, int frame, string hit, string? cast = null)
    {
        attack.WithAttackerAnim("Attack", frame / 30f).WithHitVfxNode(target =>
        {
            if (target.GetCreatureNode() is not { } node || target.GetVfxContainer() is not { } layer) return null;
            return EnemyVisuals.CreateEffect(directory + hit + ".tscn", layer.GetGlobalTransform().AffineInverse() * node.VfxSpawnPosition);
        });
        if (cast == null) return;
        attack.AfterAttackerAnim(() =>
        {
            if (attack.Attacker is { } owner && owner.GetCreatureNode() is { } node && owner.GetVfxContainer() is { } layer)
            {
                var origin = layer.GetGlobalTransform().AffineInverse() * node.Visuals.GlobalPosition;
                layer.AddChild(EnemyVisuals.CreateEffect(directory + cast + ".tscn", origin));
            }
            return Task.CompletedTask;
        });
    }

    internal static Node2D CreateEffect(string scenePath, Vector2 position)
    {
        var effect = GD.Load<PackedScene>(scenePath).Instantiate<Node2D>();
        effect.Position = position;
        effect.Ready += () =>
        {
            var tween = effect.CreateTween();
            tween.TweenInterval(1.1);
            tween.TweenCallback(Callable.From(effect.QueueFree));
        };
        return effect;
    }

    [HarmonyPatch(typeof(NCreature), nameof(NCreature.SetAnimationTrigger))]
    private static class Trigger
    {
        private static void Postfix(NCreature __instance, string trigger)
        {
            if (__instance.Visuals?.Body is EnemyBody body) body.Play(trigger);
        }
    }

    // NCreature.StartDeathAnim only sends Dead when a native Spine animator is installed.
    [HarmonyPatch(typeof(NCreature), nameof(NCreature.StartDeathAnim))]
    private static class Death
    {
        private static void Prefix(NCreature __instance)
        {
            if (__instance.Visuals?.Body is not EnemyBody body || __instance.IsPlayingDeathAnimation) return;
            var model = __instance.Entity.Monster as BlackFlowSpireEnemyModel;
            body.Play(model?.DeathAnimation ?? "Die");
            if (model?.DeathEffect is { } path && __instance.Entity.GetVfxContainer() is { } layer)
            {
                var origin = layer.GetGlobalTransform().AffineInverse() * __instance.Visuals.GlobalPosition;
                layer.AddChild(CreateEffect(path, origin));
            }
        }
    }
}
