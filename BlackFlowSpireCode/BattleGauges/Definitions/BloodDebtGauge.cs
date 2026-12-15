using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Audio;
using BlackFlowSpire.Integration.Adapters;
using BlackFlowSpire.Ui.Common;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BlackFlowSpire.BattleGauges.Definitions;

public sealed class BloodDebtGauge : BlackFlowSpireBattleGauge
{
    public const string GaugeId = "BLOOD_DEBT";
    public override string Id => GaugeId;
    public override string SourceDeviceId => "trap_092_vgctrl";
    public override int Capacity => 5;
    public override int Duration => 2;

    public static BloodDebtGauge? For(ICombatState combat) => BlackFlowSpireBattleGauges.Find<BloodDebtGauge>(combat);

    private const string Directory = "res://BlackFlowSpire/Images/BattleGauges/BloodDebt/";
    private static readonly Color Red = new("ab2a2a");
    private Control? _bar;
    private TextureRect _fill = null!;
    private NinePatchRect _glow = null!;
    private TextureRect _claw = null!;
    private TextureRect _echo = null!;
    private Tween? _progress;
    private Tween? _pulse;
    private Tween? _strike;
    private bool _casting;
    private bool _hovered;

    internal override void Attach(int index)
    {
        if (NCombatRoom.Instance?.Ui is not { } ui) return;
        _bar = new Control
        {
            Name = "BloodDebt", MouseFilter = Control.MouseFilterEnum.Pass,
            AnchorLeft = 0.5f, AnchorRight = 0.5f, Size = new Vector2(796, 40)
        };
        ui.AddChild(_bar);
        _bar.Position = new Vector2(ui.Size.X / 2 - 398, 132 + index * 104);
        _bar.MouseEntered += () => { _hovered = true; ShowDetails(); };
        _bar.MouseExited += () => { _hovered = false; NHoverTipSet.Remove(_bar); };

        // Unity vgctrl_sp_slider: the background has a local scale of 1.5.
        Image("sprite_vg_slider_back", new(781.635f, 20.835f));
        _fill = Image("sprite_white_slider_fill", new(0, 7.29f));
        _fill.Position = new Vector2(13.22f, 16.355f);
        _glow = new NinePatchRect
        {
            Texture = Texture("sprite_bar_glow"), MouseFilter = Control.MouseFilterEnum.Ignore,
            PatchMarginLeft = 18, PatchMarginRight = 18, PatchMarginTop = 12, PatchMarginBottom = 12,
            Size = new Vector2(796, 37), Position = new Vector2(0, 1.5f), Visible = false
        };
        _bar.AddChild(_glow);
        _claw = Image("sprite_vg_warning_claw", new(89.09f, 96.21f));
        _echo = Image("sprite_vg_warning_claw", new(266.14f, 287.41f));
        _claw.Visible = _echo.Visible = false;
    }

    private static Texture2D Texture(string key) => GD.Load<Texture2D>(Directory + key + ".png");

    private TextureRect Image(string key, Vector2 size)
    {
        var image = new TextureRect
        {
            Texture = Texture(key), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            MouseFilter = Control.MouseFilterEnum.Ignore, Size = size, Position = (_bar!.Size - size) / 2
        };
        _bar.AddChild(image);
        return image;
    }

    protected override void OnChanged()
    {
        if (_bar == null || !GodotObject.IsInstanceValid(_bar) || !_bar.IsInsideTree()) return;
        float ratio = Active ? (float)Remaining / Duration : (float)Value / Capacity;
        _progress?.Kill();
        _fill.Modulate = Active ? Red : ratio >= 0.6f ? new Color("ff9b00") : new Color("d9d9d9");
        _progress = _bar.CreateTween();
        _progress.TweenProperty(_fill, "size:x", 769.56f * ratio, 0.2).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);

        // UIGiantEnemySpWarning starts pulsing at half SP, then shows the claw on cast.
        if (!Active && ratio < 0.5f)
        {
            _pulse?.Kill();
            _strike?.Kill();
            _glow.Visible = _claw.Visible = _echo.Visible = false;
        }
        else
        {
            if (!_glow.Visible)
            {
                _glow.Visible = true;
                _glow.Modulate = new Color(Red, 0);
                _pulse = _bar.CreateTween().SetLoops();
                _pulse.TweenProperty(_glow, "modulate:a", 1f, 0.8);
                _pulse.TweenProperty(_glow, "modulate:a", 0f, 0.8);
            }
            if (Active && !_casting)
            {
                BlackFlowSpireUiSound.Play(_bar, "e_skill_gunctrl_u", 0.8f + Random.Shared.NextSingle() * 0.4f);
                _strike = _bar.CreateTween();
                _strike.TweenMethod(Callable.From<float>(AnimateClaw), 0f, 1f, 1);
            }
        }
        _casting = Active;
        if (_hovered) ShowDetails();
    }

    // vgctrl_sp_warning_claw.anim has zero-slope Hermite keys at frames 0, 30 and 60.
    private void AnimateClaw(float time)
    {
        if (!GodotObject.IsInstanceValid(_bar)) return;
        bool expanding = time >= 0.5f;
        float t = Mathf.SmoothStep(0, 1, expanding ? time * 2 - 1 : 1 - time * 2);
        var center = _bar!.Size / 2 + new Vector2(9.88f - 22.547f, 2.2f);
        _claw.Visible = expanding;
        _claw.Position = center - _claw.Size / 2;
        _echo.Visible = time < 1;
        _echo.Size = _claw.Size.Lerp(new Vector2(266.14f, 287.41f), t);
        _echo.Position = center + new Vector2(8.62f, -2.2f) * t - _echo.Size / 2;
        _echo.Modulate = new Color(Colors.White, Mathf.Lerp(0.7f, expanding ? 0 : 0.151f, t));
    }

    private void ShowDetails()
    {
        var title = BlackFlowSpireLocalization.CreateLocString(Active ? "MAP.STAGE.DEBT.active" : "MAP.STAGE.DEBT.title");
        var description = BlackFlowSpireLocalization.CreateLocString(Active ? "MAP.STAGE.DEBT.countdown" : "MAP.STAGE.DEBT.progress");
        description.Add("Amount", Active ? Remaining : Value);
        description.Add("Capacity", Capacity);
        description.Add("Duration", Duration);
        NHoverTipSet.CreateAndShow(_bar!, new HoverTip(title, description.GetFormattedText()), HoverTipAlignment.Right);
    }

    internal override void Detach()
    {
        _progress?.Kill();
        _pulse?.Kill();
        _strike?.Kill();
        _progress = _pulse = _strike = null;
        if (GodotObject.IsInstanceValid(_bar))
        {
            if (_hovered) NHoverTipSet.Remove(_bar!);
            _bar!.QueueFree();
        }
        _bar = null;
    }
}
