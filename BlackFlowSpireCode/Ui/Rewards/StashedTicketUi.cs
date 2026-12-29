using BlackFlowSpire.Audio;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Multiplayer;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Runtime;
using BlackFlowSpire.Shop;
using BlackFlowSpire.Ui.Common;
using BlackFlowSpire.Ui.Map;
using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Ui.Rewards;

internal static class StashedTicketUi
{
    internal static readonly Vector2 CanvasSize = new(1280, 720);

    internal static T Scene<T>(string name) where T : Control =>
        ResourceLoader.Load<PackedScene>($"res://BlackFlowSpire/Scenes/Ui/StashedTickets/BlackFlowSpire{name}.tscn").Instantiate<T>();

    internal static string Text(string key, params (string Name, object Value)[] values) =>
        BlackFlowSpireText.Get("UI.STASHED_TICKET." + key, values);

    internal static string Count(int count) => $"{count}/{RecruitTicket.StashCapacity}";

    internal static void Fit(Control canvas, Vector2 size)
    {
        var scale = Math.Min(size.X / CanvasSize.X, size.Y / CanvasSize.Y);
        canvas.Scale = Vector2.One * scale;
        canvas.Position = (size - CanvasSize * scale) / 2;
    }

    internal static BlackFlowSpireStashedTicketUseView? TryShow(Control owner, RunState state, Action close)
    {
        if (!TeamSync.CanTravel(state) || LocalContext.GetMe(state) is not { } player
            || StashedTicketService.For(state, player.NetId).Count == 0) return null;
        var view = new BlackFlowSpireStashedTicketUseView(state, player, close);
        owner.AddChild(view);
        view.DefaultFocus?.GrabFocus();
        return view;
    }

    internal static string IconName(BlackFlowSpireShopOfferKind kind) => kind switch
    {
        BlackFlowSpireShopOfferKind.AttackPack => "warrior",
        BlackFlowSpireShopOfferKind.SkillPack => "tank",
        BlackFlowSpireShopOfferKind.PowerPack => "support",
        _ => "all"
    };

    internal static Texture2D TicketIcon(RecruitTicket ticket) =>
        ResourceLoader.Load<Texture2D>($"res://BlackFlowSpire/Images/InitialBand/rogue_6_recruit_ticket_{IconName(ticket.Kind)}.png");

    internal static void BindTicket(Control item, RecruitTicket ticket)
    {
        item.GetNode<TextureRect>("Icon").Texture = TicketIcon(ticket);
        var key = ShopCardPack.TextKey(ticket.Kind);
        item.GetNode<Label>("Title").Text = BlackFlowSpireText.Get(key + ".title");
        item.GetNode<Label>("Description").Text = BlackFlowSpireText.Get(key + ".description");
    }

    internal static void Configure(Button button, string title)
    {
        MapAssets.ClearButtonStyle(button);
        button.AddThemeStyleboxOverride("focus", UiTheme.Box(Colors.Transparent, new Color("bdb491"), 2));
        button.AccessibilityName = title;
    }
}

internal sealed partial class BlackFlowSpireStashedTicketUseView(RunState state, Player player, Action close) : Control
{
    private Control _canvas = null!;
    private Control _tickets = null!;
    private Button _confirm = null!;
    private Button _leave = null!;
    private readonly List<(RecruitTicket Ticket, Button Item)> _items = [];
    private RecruitTicket? _selected;
    private bool _confirmLeave;
    private bool _shownLeaveCheck;
    private Tween? _leavePlayback;
    private Button _cancelLeave = null!;
    private bool _busy;

    internal Control? DefaultFocus => GetNodeOrNull<BlackFlowSpireRecruitScreen>("BlackFlowSpireRecruitScreen")
        ?.DefaultFocusedControl ?? (Control?)_items.FirstOrDefault().Item ?? _leave;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        _canvas = StashedTicketUi.Scene<Control>("StashedTicketUse");
        AddChild(_canvas);
        _tickets = _canvas.GetNode<Control>("Tickets");
        _confirm = _canvas.GetNode<Button>("Confirm");
        _leave = _canvas.GetNode<Button>("LeaveSlot/Leave");
        _cancelLeave = _canvas.GetNode<Button>("CancelLeave");
        MapAssets.ClearButtonStyle(_cancelLeave);
        _cancelLeave.Pressed += CancelLeave;
        RenderLeaveCheck(0);
        _confirm.Pressed += () => TaskHelper.RunSafely(Confirm());
        _leave.Pressed += Leave;
        Resized += Layout;
        Layout();
        RefreshItems();
        ModLocalization.RefreshWithLocale(this, RefreshText);
        PlayEntry();
    }

    private void Layout() => StashedTicketUi.Fit(_canvas, Size);

    private void PlayEntry()
    {
        // rl6_stashed_ticket_use_view_entry_anim animates the right content independently.
        _canvas.Modulate = new Color(1, 1, 1, 0);
        var slide = CreateTween().SetParallel();
        slide.TweenProperty(_canvas, "modulate:a", 1f, 0.5833);
        foreach (var node in new[] { _tickets, _confirm, _canvas.GetNode<Control>("LeaveSlot"), _canvas.GetNode<Control>("EmptyIcon"),
                     _canvas.GetNode<Control>("EmptyBackground"), _canvas.GetNode<Control>("EmptyText") })
        {
            var x = node.Position.X;
            node.Position = new(x - 235.1935f, node.Position.Y);
            node.Modulate = new Color(1, 1, 1, 0);
            slide.TweenProperty(node, "modulate:a", 1f, 0.6667);
            var move = CreateTween().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            move.TweenProperty(node, "position:x", x - 81.065f, 0.1);
            move.TweenProperty(node, "position:x", x - 14.0352f, 0.25);
            move.TweenProperty(node, "position:x", x, 0.65);
        }
    }

    private void RefreshItems()
    {
        foreach (var (_, item) in _items)
        {
            _tickets.RemoveChild(item);
            item.QueueFree();
        }
        _items.Clear();
        foreach (var ticket in StashedTicketService.For(state, player.NetId))
        {
            var item = StashedTicketUi.Scene<Button>("StashedTicketUseItem");
            var index = _items.Count;
            item.Position = new(index % 2 * 455, index / 2 * 180);
            _tickets.AddChild(item);
            item.Pressed += () =>
            {
                if (_busy) return;
                _selected = _selected?.SourceId == ticket.SourceId ? null : ticket;
                _confirmLeave = false;
                RefreshState();
            };
            _items.Add((ticket, item));
        }
        RefreshText();
    }

    private void RefreshText()
    {
        var heading = _canvas.GetNode<Label>("TitleRow/Title");
        heading.Text = StashedTicketUi.Text("use_title");
        var font = heading.GetThemeFont("font");
        var fontSize = 26;
        while (fontSize > 14 && font.GetStringSize(heading.Text, fontSize: fontSize).X > 218) fontSize--;
        heading.AddThemeFontSizeOverride("font_size", fontSize);
        _canvas.GetNode<Label>("Description").Text = StashedTicketUi.Text("use_description");
        _canvas.GetNode<Label>("Limit").Text = StashedTicketUi.Text("remaining",
            ("Count", StashedTicketService.RemainingUses(state, player.NetId)));
        _canvas.GetNode<Label>("EmptyText").Text = StashedTicketUi.Text("empty");
        var confirm = StashedTicketUi.Text("use");
        _confirm.GetNode<Label>("Text").Text = confirm;
        StashedTicketUi.Configure(_confirm, confirm);
        foreach (var (ticket, item) in _items)
        {
            StashedTicketUi.BindTicket(item, ticket);
            StashedTicketUi.Configure(item, item.GetNode<Label>("Title").Text);
        }
        RefreshState();
    }

    private void RefreshState()
    {
        var empty = _items.Count == 0;
        foreach (var path in new[] { "EmptyIcon", "EmptyBackground", "EmptyText" })
            _canvas.GetNode<Control>(path).Visible = empty;
        _confirm.Disabled = _busy || _selected == null || _confirmLeave;
        _confirm.GetNode<TextureRect>("Available").Visible = !_confirm.Disabled;
        _confirm.GetNode<TextureRect>("Unavailable").Visible = _confirm.Disabled;
        _leave.Disabled = _busy;
        _cancelLeave.Visible = _confirmLeave;
        var leave = StashedTicketUi.Text(_confirmLeave ? "leave_confirm" : "leave");
        _leave.GetNode<Label>("Text").Text = StashedTicketUi.Text("leave");
        _leave.GetNode<Label>("CheckText").Text = StashedTicketUi.Text("leave_confirm");
        if (_shownLeaveCheck != _confirmLeave) PlayLeaveCheck();
        StashedTicketUi.Configure(_leave, leave);
        foreach (var (ticket, item) in _items)
        {
            item.Disabled = _busy || _confirmLeave;
            item.GetNode<Control>("Outline").Visible = ticket.SourceId == _selected?.SourceId;
        }
    }

    private void PlayLeaveCheck()
    {
        _shownLeaveCheck = _confirmLeave;
        _leavePlayback?.Kill();
        var clip = PresentationClip.Load("stashed-ticket", "rl6_stashed_ticket_use_exit_check");
        _leavePlayback = clip.Play(_leave, RenderLeaveCheck, reverse: !_confirmLeave);
        _leavePlayback.Finished += () => _leavePlayback = null;
    }

    private void RenderLeaveCheck(float time)
    {
        var clip = PresentationClip.Load("stashed-ticket", "rl6_stashed_ticket_use_exit_check");
        float Sample(string path, string key) => clip.Sample(path, key, time);
        _leave.OffsetLeft = -Sample("", "m_SizeDelta.x");
        var normal = _leave.GetNode<Control>("Normal");
        normal.OffsetLeft = normal.OffsetRight - Sample("exit_back", "m_SizeDelta.x");
        var icon = _leave.GetNode<Control>("Icon");
        icon.Position = new((_leave.Size.X - icon.Size.X) / 2 + Sample("exit_icon", "m_AnchoredPosition.x"), icon.Position.Y);
        icon.Modulate = new(Sample("exit_icon", "m_Color.r"), Sample("exit_icon", "m_Color.g"),
            Sample("exit_icon", "m_Color.b"), Sample("exit_icon", "m_Color.a"));
        _leave.GetNode<Label>("Text").Modulate = new(1, 1, 1, Sample("text_exit", "m_Color.a"));
        _leave.GetNode<Label>("CheckText").Modulate = new(1, 1, 1, Sample("text_exit_check", "m_Color.a"));
        _leave.GetNode<Control>("Confirmation").Modulate = new(1, 1, 1, Sample("exit_check", "m_Color.a"));
    }

    private void CancelLeave()
    {
        _confirmLeave = false;
        RefreshState();
        _leave.GrabFocus();
    }

    private void Leave()
    {
        if (_busy || _leavePlayback != null) return;
        UiSound.Play(GetParent(), "g_ui_btn_n");
        if (_confirmLeave)
        {
            close();
            return;
        }
        _confirmLeave = true;
        RefreshState();
    }

    private async Task Confirm()
    {
        if (_busy || _selected is not { } selection || !TeamSync.CanTravel(state)) return;
        var ticket = StashedTicketService.For(state, player.NetId).FirstOrDefault(item => item.SourceId == selection.SourceId);
        if (ticket == null)
        {
            _selected = null;
            RefreshItems();
            return;
        }
        _selected = ticket;
        _busy = true;
        RefreshState();
        try
        {
            var result = await BlackFlowSpireRecruitScreen.Choose(player, ticket, embeddedIn: this);
            if (result?.Decision is { } decision && GodotObject.IsInstanceValid(this) && IsInsideTree()
                && await StashedTicketService.RedeemForPlayer(state, player, decision) && IsInsideTree())
            {
                var until = Time.GetTicksMsec() + 5000;
                while (TeamSync.IsGuest && RunManager.Instance.NetService.IsConnected && IsInsideTree()
                    && StashedTicketService.For(state, player.NetId).Any(t => t.SourceId == ticket.SourceId)
                    && Time.GetTicksMsec() < until)
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                if (!IsInsideTree()) return;
                var remaining = StashedTicketService.For(state, player.NetId);
                if (remaining.Any(item => item.SourceId == ticket.SourceId)
                    || StashedTicketService.RemainingUses(state, player.NetId) == 0) close();
                else
                {
                    _selected = null;
                    RefreshItems();
                }
            }
        }
        finally
        {
            _busy = false;
            if (GodotObject.IsInstanceValid(this) && IsInsideTree() && !IsQueuedForDeletion())
            {
                RefreshState();
                (_confirm.Disabled ? DefaultFocus : _confirm)?.GrabFocus();
            }
        }
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (_busy || !IsVisibleInTree()) return;
        if (input.IsActionPressed(MegaInput.cancel) || input.IsActionPressed(MegaInput.back))
        {
            if (_confirmLeave) CancelLeave();
            else Leave();
        }
        else if (input.IsActionPressed(MegaInput.select) && GetViewport().GuiGetFocusOwner() is Button button
            && !button.Disabled && IsAncestorOf(button))
            button.EmitSignal(BaseButton.SignalName.Pressed);
        else return;
        GetViewport().SetInputAsHandled();
    }
}
