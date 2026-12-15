using Godot;
using HarmonyLib;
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

    internal static void SetAnchorOffset(NCreature node, Vector2 offset)
    {
        if (node.Visuals.Body is not EnemyBody body) return;
        PositionAnchors(node.Visuals, body, offset);
        RefreshBounds(node);
    }

    private static void PositionAnchors(NCreatureVisuals visuals, EnemyBody body, Vector2 offset)
    {
        var bounds = body.BodyBounds;
        visuals.GetNode<Control>("Bounds").Position = bounds.Position + offset;
        visuals.GetNode<Marker2D>("CenterPos").Position = Vector2.Up * body.HitHeight + offset;
        visuals.GetNode<Marker2D>("IntentPos").Position =
            Vector2.Up * (Math.Max(body.HeadHeight, -bounds.Position.Y) + 40) + offset;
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
