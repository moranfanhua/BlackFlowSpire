using BlackFlowSpire.Ui.Common;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace BlackFlowSpire.Enemies;

internal sealed class FirebrandVisuals
{
    private const string Directory = "res://BlackFlowSpire/Animations/Enemies/Elbert/";
    private readonly Node2D _root = new() { Name = "Firebrand", ZIndex = 5 };
    private readonly Label _label = new()
    {
        HorizontalAlignment = HorizontalAlignment.Center, Position = new Vector2(-150, -79),
        Size = new Vector2(300, 38), MouseFilter = Control.MouseFilterEnum.Ignore
    };
    private readonly Vector2 _start;
    private readonly Vector2 _end;
    private readonly string _name;
    private Tween? _travel;

    private FirebrandVisuals(Vector2 start, Vector2 end, string name)
    {
        _start = start;
        _end = end;
        _name = name;
        _root.Position = start;
        var material = new ShaderMaterial { Shader = GD.Load<Shader>(Directory + "Firebrand.gdshader") };
        material.SetShaderParameter("flow", GD.Load<Texture2D>(Directory + "flow_40.png"));
        var flame = Sprite("shwksc_flow_01", 86);
        flame.Material = material;
        _root.AddChild(flame);
        _label.AddThemeFontOverride("font", UiFonts.Body);
        _label.AddThemeFontSizeOverride("font_size", 24);
        _label.AddThemeConstantOverride("outline_size", 6);
        _label.AddThemeColorOverride("font_outline_color", Colors.Black);
        _label.AddThemeColorOverride("font_color", new Color("ffe087"));
        _root.AddChild(_label);
    }

    private static Sprite2D Sprite(string key, float size)
    {
        var texture = GD.Load<Texture2D>(Directory + key + ".png");
        return new Sprite2D { Texture = texture, Scale = Vector2.One * (size / texture.GetWidth()) };
    }

    internal static FirebrandVisuals? Create(Creature owner, Creature target, int damage)
    {
        if (owner.GetVfxContainer() is not { } layer || owner.GetCreatureNode() is not { } caster ||
            target.GetCreatureNode() is not { } player) return null;
        var local = layer.GetGlobalTransform().AffineInverse();
        var effect = new FirebrandVisuals(local * caster.VfxSpawnPosition, local * player.VfxSpawnPosition, target.Name);
        layer.AddChild(effect._root);
        effect.Move(0, damage);
        return effect;
    }

    internal void Move(int steps, int damage)
    {
        if (!GodotObject.IsInstanceValid(_root)) return;
        _label.Text = $"{_name}  ·  {damage}";
        _travel?.Kill();
        _travel = _root.CreateTween();
        _travel.TweenProperty(_root, "position", _start.Lerp(_end, 0.24f + steps * 0.16f), 0.24)
            .SetTrans(Tween.TransitionType.Sine);
    }

    internal void Dismiss()
    {
        if (GodotObject.IsInstanceValid(_root)) _root.QueueFree();
    }

    internal void Explode()
    {
        if (!GodotObject.IsInstanceValid(_root)) return;
        _travel?.Kill();
        _label.Hide();
        var flash = Sprite("star_05", 240);
        flash.Modulate = new Color("ffcd63");
        _root.AddChild(flash);
        var tween = _root.CreateTween();
        tween.TweenProperty(_root, "position", _end, 0.14);
        tween.TweenProperty(_root, "scale", Vector2.One * 2.1f, 0.24);
        tween.Parallel().TweenProperty(_root, "modulate:a", 0f, 0.24);
        tween.TweenCallback(Callable.From(Dismiss));
    }

    internal static void LeaveStaff(Creature owner)
    {
        if (owner.GetVfxContainer() is not { } layer || owner.GetCreatureNode() is not { } caster) return;
        var staff = Sprite("shwksc_weapon_01", 195);
        staff.RegionEnabled = true;
        staff.RegionRect = new Rect2(0, 0, 126, 256);
        staff.Position = layer.GetGlobalTransform().AffineInverse() * caster.Visuals.GlobalPosition + Vector2.Up * 96;
        layer.AddChild(staff);
        staff.CreateTween().TweenProperty(staff, "modulate:a", 0f, 0.5).SetDelay(2.5)
            .Finished += staff.QueueFree;
    }
}
