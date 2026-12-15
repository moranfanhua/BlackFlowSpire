using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Enemies;
using BlackFlowSpire.Integration.Adapters;
using BlackFlowSpire.Ui.Common;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BlackFlowSpire.BattleEnvironments.Definitions;

public sealed class MagentaSteam : BlackFlowSpireBattleEnvironment
{
    private const string Directory = "res://BlackFlowSpire/Animations/BattleEnvironments/MagentaSteam/";
    public override int Duration => 2;
    public override decimal EnemyAttackMultiplier => 1.25m;

    private Control? _area;
    private bool _hovered;

    public static void Release(ICombatState combat) => BlackFlowSpireBattleEnvironments.Apply<MagentaSteam>(combat);
    public static bool IsActive(ICombatState combat) => BlackFlowSpireBattleEnvironments.Find<MagentaSteam>(combat) != null;

    protected override void Show()
    {
        if (NCombatRoom.Instance?.SceneContainer is not { } scene) return;
        if (!GodotObject.IsInstanceValid(_area))
        {
            // Keep the hover strip below creature hitboxes and the mist behind the sprites.
            _area = new Control
            {
                Name = "MagentaSteam", MouseFilter = Control.MouseFilterEnum.Pass,
                Size = new Vector2(800, 55), Position = scene.Size / 2 + new Vector2(66, 215)
            };
            scene.AddChild(_area);
            if (scene.GetNodeOrNull<Control>("%EnemyContainer") is { } enemies && enemies.GetParent() == scene)
                scene.MoveChild(_area, enemies.GetIndex());
            var material = new ShaderMaterial { Shader = GD.Load<Shader>(Directory + "Steam.gdshader") };
            material.SetShaderParameter("drift", GD.Load<Texture2D>(Directory + "flow_69.png"));
            material.SetShaderParameter("dissolve", GD.Load<Texture2D>(Directory + "flow_71_3.png"));
            var fog = new TextureRect
            {
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = Control.MouseFilterEnum.Ignore,
                Material = material, Texture = GD.Load<Texture2D>(Directory + "smoke_63.png"),
                Position = new Vector2(-40, -177), Size = new Vector2(880, 248)
            };
            _area.AddChild(fog);
            _area.MouseEntered += () => { _hovered = true; UpdatePreview(); };
            _area.MouseExited += () => { _hovered = false; NHoverTipSet.Remove(_area); };
        }
        _area!.AddChild(EnemyVisuals.CreateEffect(Directory + "Birth.tscn", new Vector2(400, -60)));
        UpdatePreview();
    }

    protected override void UpdatePreview()
    {
        if (!_hovered || !GodotObject.IsInstanceValid(_area)) return;
        var title = BlackFlowSpireLocalization.CreateLocString("MAP.STAGE.STEAM.title");
        var rules = BlackFlowSpireLocalization.CreateLocString("MAP.STAGE.STEAM.rules");
        rules.Add("Turns", Remaining);
        rules.Add("Bonus", (int)((EnemyAttackMultiplier - 1) * 100));
        NHoverTipSet.CreateAndShow(_area!, new HoverTip(title, rules.GetFormattedText()), HoverTipAlignment.Left);
    }

    internal override void Hide()
    {
        if (!GodotObject.IsInstanceValid(_area)) return;
        if (_hovered) NHoverTipSet.Remove(_area!);
        _area!.MouseFilter = Control.MouseFilterEnum.Ignore;
        var fade = _area.CreateTween();
        fade.TweenProperty(_area, "modulate:a", 0f, 0.35);
        fade.TweenCallback(Callable.From(_area.QueueFree));
    }
}
