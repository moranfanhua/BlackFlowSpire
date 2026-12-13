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
