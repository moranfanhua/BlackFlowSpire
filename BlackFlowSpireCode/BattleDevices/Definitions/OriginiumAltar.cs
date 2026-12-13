using BlackFlowSpire.Ui;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;

namespace BlackFlowSpire.BattleDevices.Definitions;

public interface IOriginiumPulseReceiver
{
    Task AbsorbPulse();
}

public sealed class OriginiumAltar : BlackFlowSpireBattleDevice
{
    private Label? _label;
    private Sprite2D? _glow;
    public override string Id => "ORIGINIUM_ALTAR";
    public override string SourceDeviceId => "trap_011_ore";

    protected override void BuildVisual(Control view)
    {
        var altar = GD.Load<PackedScene>("res://BlackFlowSpire/Animations/BattleDevices/OriginiumAltar/Altar.tscn")
            .Instantiate<Node2D>();
        view.AddChild(altar);
        _glow = altar.GetNode<Sprite2D>("Glow");
        _label = new Label
        {
            Position = new Vector2(-220, -124), Size = new Vector2(440, 36),
            HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore
        };
        _label.AddThemeFontOverride("font", GD.Load<Font>("res://BlackFlowSpire/Fonts/NotoSansHans-Medium.otf"));
        _label.AddThemeFontSizeOverride("font_size", 23);
        _label.AddThemeConstantOverride("outline_size", 7);
        _label.AddThemeColorOverride("font_outline_color", new Color("17100e"));
        view.AddChild(_label);
    }

    protected override void UpdatePreview(int roundsUntil)
    {
        var text = BlackFlowSpireLocalization.CreateLocString(roundsUntil == 0
            ? "MAP.STAGE.ALTAR.now" : "MAP.STAGE.ALTAR.later");
        text.Add("Damage", Slot.Damage);
        text.Add("Rounds", roundsUntil);
        _label!.Text = text.GetFormattedText();
        _label.Modulate = roundsUntil == 0 ? new Color("ff9969") : new Color("ffdfb0");
        _glow!.Scale = Vector2.One * (roundsUntil == 0 ? 1.6f : 0.8f);
    }

    protected override async Task Activate(ICombatState combat)
    {
        if (GodotObject.IsInstanceValid(View))
        {
            var pulse = (Sprite2D)_glow!.Duplicate();
            View!.AddChild(pulse);
            var tween = pulse.CreateTween();
            tween.TweenProperty(pulse, "scale", new Vector2(21, 8), 0.55);
            tween.Parallel().TweenProperty(pulse, "modulate:a", 0f, 0.55);
            tween.TweenCallback(Callable.From(pulse.QueueFree));
        }

        var targets = combat.Creatures.Where(c => c.IsAlive).OrderBy(c => c.CombatId).ToArray();
        foreach (var receiver in targets.Select(c => c.Monster).OfType<IOriginiumPulseReceiver>())
            await receiver.AbsorbPulse();

        // One environmental hit across both sides, without a dealer or attack-card modifiers.
        await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(),
            targets.Where(c => c.Monster is not IOriginiumPulseReceiver), Slot.Damage,
            ValueProp.Unpowered, null, null, null);
    }
}
