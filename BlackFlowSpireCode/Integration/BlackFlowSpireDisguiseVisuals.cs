using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace BlackFlowSpire.Integration;

internal static class BlackFlowSpireDisguiseVisuals
{
    private static readonly Action<NCreature, NCreatureVisuals> SetVisuals =
        AccessTools.PropertySetter(typeof(NCreature), nameof(NCreature.Visuals)).CreateDelegate<Action<NCreature, NCreatureVisuals>>();
    private static readonly Action<NCreature, Node> UpdateBounds =
        AccessTools.Method(typeof(NCreature), "UpdateBounds", [typeof(Node)]).CreateDelegate<Action<NCreature, Node>>();

    internal static void MarkDisguise(NCreature? node)
    {
        if (node != null) node.Visuals.Modulate = new Color(0.73f, 0.82f, 1f, 0.82f);
    }

    internal static void Reveal(NCreature? node, MonsterModel body)
    {
        if (node == null) return;

        var oldVisuals = node.Visuals;
        var visuals = body.CreateVisuals();
        visuals.Transform = oldVisuals.Transform;
        node.AddChild(visuals);
        node.MoveChild(visuals, oldVisuals.GetIndex());
        oldVisuals.Hide();

        SetVisuals(node, visuals);
        UpdateBounds(node, visuals);
        oldVisuals.QueueFree();
    }
}
