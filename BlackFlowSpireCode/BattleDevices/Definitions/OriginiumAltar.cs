using BlackFlowSpire.Audio;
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
    private const string Directory = "res://BlackFlowSpire/Animations/BattleDevices/OriginiumAltar/";
    public override string Id => "ORIGINIUM_ALTAR";
    public override string SourceDeviceId => "trap_011_ore";

    protected override void BuildVisual(Control view)
    {
        view.AddChild(GD.Load<PackedScene>(Directory + "Altar.tscn").Instantiate<Node2D>());
        AddEffect(view, "Aura");
        AddEffect(view, "Born", 3.1);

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

    private static void AddEffect(Control view, string name, double duration = 0)
    {
        var effect = GD.Load<PackedScene>(Directory + name + ".tscn").Instantiate<Node2D>();
        effect.Position = new Vector2(0, 50);
        view.AddChild(effect);
        if (duration <= 0) return;
        var timer = effect.CreateTween();
        timer.TweenInterval(duration);
        timer.TweenCallback(Callable.From(effect.QueueFree));
    }

    protected override void UpdatePreview(int roundsUntil)
    {
        var text = BlackFlowSpireLocalization.CreateLocString(roundsUntil == 0
            ? "MAP.STAGE.ALTAR.now" : "MAP.STAGE.ALTAR.later");
        text.Add("Damage", Slot.Damage);
        text.Add("Rounds", roundsUntil);
        _label!.Text = text.GetFormattedText();
        _label.Modulate = roundsUntil == 0 ? new Color("ff9969") : new Color("ffdfb0");
    }

    protected override async Task Activate(ICombatState combat)
    {
        if (GodotObject.IsInstanceValid(View)) AddEffect(View!, "Pulse", 3.7);
        // sktok_ore._preDelay and the flash, smoke and spark bursts all meet at frame 18.
        await Cmd.CustomScaledWait(0.6f, 0.6f);
        if (!CombatManager.Instance.IsInProgress || CombatManager.Instance.IsOverOrEnding) return;
        if (GodotObject.IsInstanceValid(View))
            BlackFlowSpireUiSound.Play(View!, "a_bat_volcano", 0.8f + Random.Shared.NextSingle() * 0.4f);
        var targets = combat.Creatures.Where(c => c.IsAlive).OrderBy(c => c.CombatId).ToArray();
        foreach (var receiver in targets.Select(c => c.Monster).OfType<IOriginiumPulseReceiver>())
            await receiver.AbsorbPulse();

        // One environmental hit across both sides, without a dealer or attack-card modifiers.
        await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(),
            targets.Where(c => c.Monster is not IOriginiumPulseReceiver), Slot.Damage,
            ValueProp.Unpowered, null, null, null);
    }
}
