using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Audio;
using BlackFlowSpire.Ui.Common;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.ValueProps;

namespace BlackFlowSpire.BattleDevices.Definitions;

public interface IOriginiumPulseReceiver
{
    Task AbsorbPulse();
}

public sealed class OriginiumAltar : BlackFlowSpireBattleDevice
{
    private const string Directory = "res://BlackFlowSpire/Animations/BattleDevices/OriginiumAltar/";
    private Control? _hoverArea;
    private int _roundsUntil;
    private bool _hovered;

    public override string Id => "ORIGINIUM_ALTAR";
    public override string SourceDeviceId => "trap_011_ore";

    protected override void BuildVisual(Control view)
    {
        view.AddChild(GD.Load<PackedScene>(Directory + "Altar.tscn").Instantiate<Node2D>());
        AddEffect(view, "Aura");
        AddEffect(view, "Born", 3.1);

        _hoverArea = new Control
        {
            Name = "AltarHover", Position = new Vector2(-71, -64), Size = new Vector2(142, 148),
            MouseFilter = Control.MouseFilterEnum.Pass
        };
        view.AddChild(_hoverArea);
        _hoverArea.MouseEntered += () =>
        {
            _hovered = true;
            ShowDetails();
        };
        _hoverArea.MouseExited += () =>
        {
            _hovered = false;
            NHoverTipSet.Remove(_hoverArea);
        };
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

    private void ShowDetails()
    {
        var title = BlackFlowSpireLocalization.CreateLocString("MAP.STAGE.ALTAR.title");
        var text = BlackFlowSpireLocalization.CreateLocString(_roundsUntil == 0
            ? "MAP.STAGE.ALTAR.now" : "MAP.STAGE.ALTAR.later");
        text.Add("Rounds", _roundsUntil);
        var rules = BlackFlowSpireLocalization.CreateLocString("MAP.STAGE.ALTAR.rules");
        rules.Add("Damage", Slot.Damage);
        rules.Add("Interval", Slot.Interval);
        var tip = new HoverTip(title, text.GetFormattedText() + "\n" + rules.GetFormattedText());
        NHoverTipSet.CreateAndShow(_hoverArea!, tip, HoverTipAlignment.Left);
    }

    protected override void UpdatePreview(int roundsUntil)
    {
        _roundsUntil = roundsUntil;
        if (_hovered) ShowDetails();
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
