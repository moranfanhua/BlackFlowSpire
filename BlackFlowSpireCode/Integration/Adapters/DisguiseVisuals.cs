using BlackFlowSpire.Enemies;
using BlackFlowSpire.Integration.Patches.Combat;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace BlackFlowSpire.Integration.Adapters;

internal static class DisguiseVisuals
{
    private static readonly Action<NCreature, NCreatureVisuals> SetVisuals =
        AccessTools.PropertySetter(typeof(NCreature), nameof(NCreature.Visuals)).CreateDelegate<Action<NCreature, NCreatureVisuals>>();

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
        EnemyVisuals.RefreshBounds(node);
        oldVisuals.QueueFree();
        if (node.Entity.CombatState is { } combat)
            BlackFlowSpireBattleWaveLayoutPatch.ArrangeAfterSummon(combat);
    }
}
