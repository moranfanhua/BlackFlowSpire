using BlackFlowSpire.Combat;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Recruitment;
using BlackFlowSpire.Shop;
using BlackFlowSpire.Ui.Common;
using BlackFlowSpire.Ui.Map;
using Godot;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using static BlackFlowSpire.Ui.Battle.BattleSettlementArt;

namespace BlackFlowSpire.Ui.Rewards;

// select_char_state: left detail, vertical-first columns, top Hope and optional stash.
internal sealed partial class BlackFlowSpireRecruitScreen(Player player, RecruitTicket ticket, RecruitOffer offer)
    : Control, IOverlayScreen
{
    private readonly TaskCompletionSource<RecruitSelection?> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly List<(Button Button, RecruitEntry Entry)> _slots = [];
    private Control _canvas = null!, _preview = null!, _hopeBar = null!;
    private Button _back = null!, _skip = null!, _confirm = null!, _compare = null!;
    private Label _title = null!, _hint = null!, _empty = null!, _cost = null!, _amount = null!, _hopeTitle = null!;
    private Label _skipText = null!, _confirmText = null!;
    private BlackFlowSpireHope? _shownHope;
    private RecruitEntry? _selected;
    private const int Rows = 4;
    private static readonly Color UnaffordableCost = new("f43641");
    private const string ScreenGroup = "BlackFlowSpireRecruit";
    internal static bool IsOpen(SceneTree tree) =>
        tree.GetFirstNodeInGroup(ScreenGroup) is Control screen && screen.IsVisibleInTree();

    private Label _name = null!, _backText = null!;
    private bool _before, _skipping;
    private string PackKey => ShopCardPack.TextKey(ticket.Kind);
    private bool External => ticket.Source is RecruitSource.Battle or RecruitSource.Shop;
    private BlackFlowSpireHope PlayerHope => BlackFlowSpireGenerationService.GetHopeStatus((RunState)player.RunState, player.NetId);
    private static string T(string key) => BlackFlowSpireText.Get("UI.RECRUIT." + key);
    private static TNode Scene<TNode>(string name) where TNode : Control =>
        ResourceLoader.Load<PackedScene>($"res://BlackFlowSpire/Scenes/Ui/Recruit/BlackFlowSpireRecruit{name}.tscn").Instantiate<TNode>();

    public NetScreenType ScreenType => NetScreenType.CardSelection;
    public bool UseSharedBackstop => true;
    public Control? DefaultFocusedControl => _stashDialog?.GetNode<Button>("Cancel")
        ?? _slots.FirstOrDefault(s => s.Entry == _selected).Button ?? _slots.FirstOrDefault().Button ?? _back;

    internal static async Task<RecruitSelection?> Choose(Player player, RecruitTicket ticket,
        RecruitOffer? offer = null, Control? embeddedIn = null)
    {
        var stack = NOverlayStack.Instance;
        if (ticket.Consumed || embeddedIn == null && stack == null) return null;
        offer ??= RecruitOffer.Build(BlackFlowSpireGenerationService.TeamData((RunState)player.RunState), player, ticket);
        var screen = new BlackFlowSpireRecruitScreen(player, ticket, offer) { Name = "BlackFlowSpireRecruitScreen" };
        if (embeddedIn == null) stack!.Push(screen);
        else
        {
            embeddedIn.AddChild(screen);
            screen.DefaultFocusedControl?.GrabFocus();
        }
        var result = await screen._result.Task;
        if (IsInstanceValid(screen) && screen.IsInsideTree() && !screen.IsQueuedForDeletion())
        {
            if (embeddedIn == null) stack!.Remove(screen);
            else
            {
                screen.Hide();
                screen.QueueFree();
            }
        }
        return result;
    }

    public override void _Ready()
    {
        AddToGroup(ScreenGroup);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        var backdrop = new ColorRect { Color = new("111718"), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(backdrop);
        backdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _canvas = Scene<Control>("Screen");
        AddChild(_canvas);
        _preview = Scene<Control>("Preview");
        _canvas.GetNode<Control>("Preview").AddChild(_preview);
        var buttons = Scene<Control>("Buttons");
        _canvas.GetNode<Control>("Actions").AddChild(buttons);
        _back = _canvas.GetNode<Button>("Back");
        _skip = buttons.GetNode<Button>("Skip");
        _confirm = buttons.GetNode<Button>("Confirm");
        _compare = _preview.GetNode<Button>("Compare");
        foreach (var button in new[] { _back, _skip, _confirm, _compare }) Style(button);
        _skipText = Label(_skip, "", 34.8f, -2, 160, 54, 22, alignment: HorizontalAlignment.Center);
        _confirmText = Label(_confirm, "", 52, 0, 160, 52, 22, alignment: HorizontalAlignment.Center);
        var ink = new Color("303030");
        _backText = Label(_back, "", 59, 0, 82, 52, 18);
        _title = Label(_preview, "", 13, 66, 320, 21, 14, new Color("686868"));
        _name = Label(_preview, "", 12, 85, 322, 37, 26, ink);
        _hint = Label(_preview, "", 21, 558, 312, 40, 17);
        _cost = Label(_preview, "", 23, 620, 193, 41, 20, ink);
        _amount = Label(_preview, "", 274, 620, 63, 41, 26, ink);
        _empty = Label(_canvas, "", 360, 300, 900, 55, 25, new Color("262f31"), HorizontalAlignment.Center);
        _hopeBar = _canvas.GetNode<Control>("Hope");
        _hopeTitle = Label(_hopeBar, "", 49, 2, 56, 30, 20, new Color("ffd800"), HorizontalAlignment.Center);
        if (External) CreateStash();
        _back.Pressed += () => Finish(null);
        _skip.Visible = External;
        _skip.Pressed += () =>
        {
            if (_skipping) Finish(new());
            else { _skipping = true; UpdateActions(); }
        };
        _skip.FocusExited += () => { _skipping = false; UpdateActions(); };
        _confirm.Pressed += () =>
        {
            if (_selected is { } choice && PlayerHope.Balance >= choice.Price.HopeCost)
                Finish(new(choice.Decision));
        };
        _compare.Pressed += () => { _before = !_before; UpdatePreview(); };
        foreach (var entry in offer.Entries.Where(e => e.DeckIndex == null))
            SaveManager.Instance.MarkCardAsSeen(entry.Card);
        _canvas.GetNode<ScrollContainer>("Scroll").GuiInput += ScrollWheel;
        Resized += Layout;
        Layout();
        Rebuild();
        ModLocalization.RefreshWithLocale(this, Rebuild);
    }

    private static void Style(Button button)
    {
        StashedTicketUi.Configure(button, "");
        button.AddThemeFontOverride("font", MapAssets.Font);
        button.AddThemeFontSizeOverride("font_size", 17);
        button.AddThemeStyleboxOverride("hover", UiTheme.Box(new Color("ffffff22"), Colors.White, 1));
    }

    private void Layout()
    {
        StashedTicketUi.Fit(_canvas, Size);
        if (_stashDialog != null) StashedTicketUi.Fit(_stashDialog, Size);
    }

    private void Rebuild()
    {
        _title.Text = BlackFlowSpireText.Get(PackKey + ".title");
        _backText.Text = _back.AccessibilityName = T("back");
        _hopeTitle.Text = T("hope");
        _empty.Text = T("empty");
        _cost.Text = T("cost");
        RefreshStash();
        BindStashDialog();
        BuildGrid();
        UpdatePreview();
    }

    // select_char_state/pop_container previews the selected cost without changing run data.
    private int _previewBalance;
    private float _displayedBalance;
    private Tween? _hopeTween;

    private void UpdateHopePreview()
    {
        var hope = PlayerHope;
        int cost = _selected?.Price.HopeCost ?? 0;
        int target = cost <= hope.Balance ? hope.Balance - cost : hope.Balance;
        if (_shownHope == hope && target == _previewBalance) return;

        bool animate = _shownHope?.Maximum == hope.Maximum;
        _shownHope = hope;
        _previewBalance = target;
        _hopeTween?.Kill();
        var fill = _hopeBar.GetNode<ColorRect>("Fill");
        var balance = _hopeBar.GetNode<Label>("Balance");
        var maximum = _hopeBar.GetNode<Label>("Maximum");
        var track = _hopeBar.GetNode<ColorRect>("Capacity");
        maximum.Text = hope.Maximum.ToString();

        void Draw(float value)
        {
            _displayedBalance = value;
            fill.Size = new(track.Size.X * value / Math.Max(1, hope.Maximum), track.Size.Y);
            balance.Text = Mathf.RoundToInt(value).ToString();
            float left = track.Position.X + fill.Size.X + 14;
            balance.Position = new(left, balance.Position.Y);
            float end = track.Position.X + track.Size.X + 14;
            float adjacent = left + balance.GetMinimumSize().X + 14;
            maximum.Position = new(Math.Max(end, adjacent), maximum.Position.Y);
            var tint = adjacent > end ? new Color("cccccc") : new Color("898989");
            maximum.Modulate = tint;
        }

        if (!animate) { Draw(target); return; }
        _hopeTween = CreateTween().SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        _hopeTween.TweenMethod(Callable.From<float>(Draw), _displayedBalance, (float)target, 0.3);
    }

    private void UpdatePreview()
    {
        UpdateHopePreview();
        var holder = _preview.GetNode<Control>("Card");
        Clear(holder);
        _compare.Visible = _selected?.DeckIndex != null;
        _preview.Visible = _selected != null;
        _canvas.GetNode<Control>("Preview/Empty").Visible = _selected == null;
        if (_selected != null)
        {
            _name.Text = (_before ? _selected.Card : _selected.Preview).Title;
            _hint.Text = Status(_selected);
            _hint.Size = new(_compare.Visible ? 158 : 312, 40);
            _compare.Text = T(_before ? "after" : "before");
            AddCard(holder, _before ? _selected.Card : _selected.Preview, 0.91f);
            _amount.Text = _selected.Price.HopeCost.ToString();
        }
        UpdateActions();
    }

    private void UpdateActions()
    {
        _skipText.Text = T(_skipping ? "confirmSkip" : "skip");
        bool shortfall = _selected != null && PlayerHope.Balance < _selected.Price.HopeCost;
        _confirm.Disabled = _selected == null || shortfall;
        for (var i = 0; i < _slots.Count; i++)
            if (i % Rows == Rows - 1 || i == _slots.Count - 1)
                _slots[i].Button.FocusNeighborBottom = (!_confirm.Disabled ? _confirm : External ? _skip : _back).GetPath();
        var current = (_slots.FirstOrDefault(s => s.Entry == _selected).Button ?? _slots.FirstOrDefault().Button ?? _back).GetPath();
        _skip.FocusNeighborTop = _confirm.FocusNeighborTop = current;
        _compare.FocusNeighborTop = _back.GetPath();
        _compare.FocusNeighborRight = current;
        _back.FocusNeighborBottom = _compare.Visible ? _compare.GetPath() : current;
        _back.FocusNeighborRight = _stash?.GetPath() ?? current;
        if (_stash != null) _stash.FocusNeighborBottom = current;
        _confirm.Modulate = _confirm.Disabled ? new Color("929292") : Colors.White;
        _amount.AddThemeColorOverride("font_color", shortfall ? UnaffordableCost : new Color("303030"));
        _confirmText.Text = T(_selected?.DeckIndex != null ? "confirmUpgrade" : "confirmRecruit");
        _confirm.AccessibilityName = _confirmText.Text;
        _skip.AccessibilityName = _skipText.Text;
    }

    public override void _Process(double delta)
    {
        if (_shownHope != PlayerHope) Rebuild();
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (!IsVisibleInTree() || ActiveScreenContext.Instance.GetCurrentScreen() is not Control active
            || !ReferenceEquals(active, this) && !active.IsAncestorOf(this)) return;
        if (input.IsActionPressed(MegaInput.cancel) || input.IsActionPressed(MegaInput.back))
        {
            if (_stashDialog != null) CloseStashDialog();
            else Finish(null);
        }
        else if (input.IsActionPressed(MegaInput.select) && GetViewport().GuiGetFocusOwner() is Button button
            && !button.Disabled && IsAncestorOf(button)) button.EmitSignal(BaseButton.SignalName.Pressed);
        else return;
        GetViewport().SetInputAsHandled();
    }

    private void Finish(RecruitSelection? result) => _result.TrySetResult(result);
    public void AfterOverlayOpened() { }
    public void AfterOverlayClosed() { Finish(null); QueueFree(); }
    public void AfterOverlayShown() => Show();
    public void AfterOverlayHidden() => Hide();
    public override void _ExitTree() => Finish(null);
}
