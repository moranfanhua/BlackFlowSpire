using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BlackFlowSpire.Integration.Adapters;

[HarmonyPatch(typeof(NCreature), nameof(NCreature.UpdateIntent))]
internal static class BlackFlowSpireIntentPatch
{
    // UpdateIntent reuses existing icons and removes excess children before returning.
    private static void Postfix(NCreature __instance, IEnumerable<Creature> targets)
    {
        if (__instance.Entity.Monster is not BlackFlowSpireEnemyModel monster) return;
        var move = monster.NextMove;
        var container = __instance.IntentContainer;
        for (var i = 0; i < move.Intents.Count; i++)
            Bind(container.GetChild<NIntent>(i), move.Intents[i] as ILockedIntent, i);

        if (move is not BlackFlowSpireTargetedAttack attack) return;
        foreach (var preview in attack.ExtraPreviews())
        {
            var index = container.GetChildCount();
            var icon = NIntent.Create(__instance.GetHashCode() * 0.01f + index * 0.3f);
            container.AddChild(icon);
            icon.UpdateIntent(preview, targets, __instance.Entity);
            Bind(icon, (ILockedIntent)preview, index);
        }
    }

    private static void Bind(NIntent icon, ILockedIntent? intent, int index)
    {
        var holder = icon.GetNode<Control>("%IntentHolder");
        var arrow = holder.GetNodeOrNull<BlackFlowSpireIntentArrow>("BfsIntentArrow");
        if (arrow != null)
        {
            if (arrow.Intent.IsExtraPreview) icon.Show();
            holder.RemoveChild(arrow);
            arrow.QueueFree();
        }
        if (intent == null) return;
        holder.AddChild(new BlackFlowSpireIntentArrow
        {
            Name = "BfsIntentArrow", ShowBehindParent = true, Icon = icon,
            Source = icon.GetNode<Sprite2D>("%Intent"), Intent = intent, Index = index
        });
    }
}

internal partial class BlackFlowSpireIntentArrow : Node2D
{
    internal ILockedIntent Intent { get; init; } = null!;
    internal NIntent Icon { get; init; } = null!;
    internal Sprite2D Source { get; init; } = null!;
    internal int Index { get; init; }

    private Creature? _locked;
    private NCreature? _target;
    private readonly Vector2[] _curve = new Vector2[41];
    private readonly Vector2[] _head = new Vector2[3];

    public override void _EnterTree()
    {
        CombatManager.Instance.StateTracker.CombatStateChanged += RefreshTarget;
        _locked = Intent.LockedTarget;
    }

    public override void _ExitTree() =>
        CombatManager.Instance.StateTracker.CombatStateChanged -= RefreshTarget;

    private void RefreshTarget(CombatState _) => _locked = Intent.LockedTarget;

    public override void _Process(double delta)
    {
        if (Intent.IsExtraPreview) Icon.Visible = _locked != null;
        if (!GodotObject.IsInstanceValid(_target) || _target!.Entity != _locked || !_target.IsInsideTree())
            _target = _locked == null ? null : NCombatRoom.Instance?.GetCreatureNode(_locked);
        Visible = _target is { Visible: true } && _target.IsVisibleInTree();
        if (Visible && IsVisibleInTree()) QueueRedraw();
    }

    public override void _Draw()
    {
        if (!GodotObject.IsInstanceValid(_target) || !_target!.IsInsideTree()) return;
        var from = Source.GlobalPosition;
        var tip = _target.GetTopOfHitbox() + Vector2.Up * 8;
        var span = tip - from;
        if (span.LengthSquared() < 48 * 48) return;

        // Leave the icon upwards so adjacent damage labels stay readable.
        var lift = Mathf.Clamp(Mathf.Abs(span.X) * 0.2f, 75, 200) + Index * 38;
        var top = Mathf.Max(18, Mathf.Min(from.Y, tip.Y) - lift);
        var start = from + Vector2.Up * 24;
        var a = new Vector2(from.X + span.X * 0.12f, top);
        var b = new Vector2(tip.X - span.X * 0.12f, top);
        var direction = (tip - b).Normalized();
        var end = tip - direction * 15;
        for (var i = 0; i < _curve.Length; i++)
            _curve[i] = ToLocal(start.BezierInterpolate(a, b, end, i / (float)(_curve.Length - 1)));

        var color = StsColors.targetingArrowEnemy;
        color.A = Icon.GetGlobalRect().HasPoint(GetGlobalMousePosition()) ? 1f : 0.78f;
        if (Intent.IsSplash)
        {
            for (var i = 0; i < _curve.Length - 1; i += 2)
                DrawLine(_curve[i], _curve[i + 1], color, 3, true);
        }
        else DrawPolyline(_curve, color, 3.5f, true);

        var wing = direction.Orthogonal() * 7;
        _head[0] = ToLocal(tip);
        _head[1] = ToLocal(end + wing);
        _head[2] = ToLocal(end - wing);
        DrawColoredPolygon(_head, color);
    }
}
