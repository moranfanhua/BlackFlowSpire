using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace BlackFlowSpire.Enemies;

internal static class EnemyVisuals
{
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
        var bounds = body.BodyBounds;
        Attach(new Control
        {
            Name = "Bounds", Position = bounds.Position, Size = bounds.Size,
            MouseFilter = Control.MouseFilterEnum.Ignore
        });
        Attach(new Marker2D { Name = "CenterPos", Position = Vector2.Up * body.HitHeight });
        Attach(new Marker2D { Name = "IntentPos", Position = Vector2.Up * (Math.Max(body.HeadHeight, -bounds.Position.Y) + 40) });
        return visuals;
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
            if (__instance.Visuals?.Body is EnemyBody body && !__instance.IsPlayingDeathAnimation)
                body.Play("Die");
        }
    }
}
