using BlackFlowSpire.Combat;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Recruitment;
using BlackFlowSpire.Shop;
using BlackFlowSpire.Ui.Common;
using BlackFlowSpire.Ui.Map;
using Godot;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes;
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
    private readonly List<Button> _filters = [];
    private readonly List<(Button Button, RecruitEntry Entry)> _slots = [];
    private Control _canvas = null!, _preview = null!, _hopeBar = null!;
    private Button _back = null!, _skip = null!, _confirm = null!, _compare = null!, _inspect = null!;
    private Label _title = null!, _hint = null!, _empty = null!, _cost = null!, _amount = null!, _hopeTitle = null!;
    private Label _skipText = null!, _confirmText = null!;
    private BlackFlowSpireHope? _shownHope;
    private RecruitEntry? _selected;
    private const int Rows = 4;
    private static readonly Color UnaffordableCost = new("f43641");
    private const string ScreenGroup = "BlackFlowSpireRecruit";
    internal static bool IsOpen(SceneTree tree) =>
        tree.GetFirstNodeInGroup(ScreenGroup) is Control screen && screen.IsVisibleInTree();

    private Button _filterButton = null!;
    private Control _menu = null!;
    private Label _filterText = null!, _name = null!, _inspectText = null!, _backText = null!;
    private int _filter;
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
        ?? (_menu is { Visible: true } ? _filters[_filter] : null)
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
        _inspect = _preview.GetNode<Button>("Inspect");
        foreach (var button in new[] { _back, _skip, _confirm, _compare, _inspect }) Style(button);
        _skipText = Label(_skip, "", 55, 0, 113, 50, 18, alignment: HorizontalAlignment.Center);
        _confirmText = Label(_confirm, "", 53, 0, 151, 50, 19, alignment: HorizontalAlignment.Center);
        var ink = new Color("303030");
        _backText = Label(_back, "", 59, 0, 82, 52, 18);
        _inspectText = Label(_inspect, "", 63, 0, 94, 52, 18);
        var highlight = _inspect.GetNode<Control>("Highlight");
        _inspect.MouseEntered += highlight.Show;
        _inspect.MouseExited += highlight.Hide;
        _title = Label(_preview, "", 13, 66, 320, 21, 14, new Color("686868"));
        _name = Label(_preview, "", 12, 85, 322, 37, 26, ink);
        _hint = Label(_preview, "", 21, 558, 312, 40, 17);
        _cost = Label(_preview, "", 23, 620, 193, 41, 20, ink);
        _amount = Label(_preview, "", 274, 620, 63, 41, 26, ink);
        var ambient = _confirm.GetNode<Control>("Ambient");
        ambient.Position = new(10, 0);
        ambient.Size = new(202, 51);
        ambient.Modulate = new Color(1, 1, 1, 0.65f);
        _empty = Label(_canvas, "", 360, 300, 900, 55, 25, new Color("262f31"), HorizontalAlignment.Center);
        _hopeBar = ResourceLoader.Load<PackedScene>("res://BlackFlowSpire/Scenes/Ui/BlackFlowSpireHopeBar.tscn").Instantiate<Control>();
        _hopeBar.Size = new(310, 27);
        _hopeBar.Position = new(444, 20);
        _hopeBar.Set("fill_start", 105.0);
        _hopeBar.Set("fill_length", 131.0);
        Rect(_canvas, new Color("312a21dd"), 549, 20, 205, 27);
        _canvas.AddChild(_hopeBar);
        _hopeBar.GetNode<Label>("Maximum").AddThemeColorOverride("font_color", new Color("dddddd"));
        _hopeTitle = Label(_hopeBar, "", 47, 0, 56, 27, 16, Hope, HorizontalAlignment.Center);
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
        _inspect.Pressed += InspectSelected;
        CreateFilter();
        foreach (var entry in offer.Entries.Where(e => e.DeckIndex == null))
            SaveManager.Instance.MarkCardAsSeen(entry.Card);
        _canvas.GetNode<ScrollContainer>("Scroll").GuiInput += ScrollWheel;
        Resized += Layout;
        Layout();
        Rebuild();
        ModLocalization.RefreshWithLocale(this, Rebuild);
    }

    // profession_filter: collapsed selector with a right-edge flyout.
    private void CreateFilter()
    {
        _filterButton = _canvas.GetNode<Button>("Filter");
        _menu = _canvas.GetNode<Control>("Menu");
        _menu.MoveToFront();
        var list = _menu.GetNode<Control>("List");
        var dismiss = _menu.GetNode<Button>("Dismiss");
        MapAssets.ClearButtonStyle(dismiss);
        dismiss.Pressed += () => CloseFilter(false);
        Style(_filterButton);
        _filterText = Label(_filterButton, "", 0, 2, 83, 37, 16, alignment: HorizontalAlignment.Center);
        _filterButton.Pressed += () =>
        {
            _menu.Show();
            _canvas.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Disabled;
            _menu.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Enabled;
            list.Position = new(1280, 0);
            list.CreateTween().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out)
                .TweenProperty(list, "position:x", 1197f, 0.16);
            _filters[_filter].GrabFocus();
        };
        for (int i = 0; i < 5; i++)
        {
            int index = i;
            var item = new Button { Position = new(0, 60 + i * 60), Size = new(83, 60) };
            list.AddChild(item);
            Style(item);
            item.AddThemeFontSizeOverride("font_size", 15);
            item.Pressed += () =>
            {
                bool changed = _filter != index;
                _filter = index;
                CloseFilter(changed);
            };
            _filters.Add(item);
        }
        for (int i = 0; i < _filters.Count; i++)
        {
            var item = _filters[i];
            item.FocusNeighborLeft = item.FocusNeighborRight = item.GetPath();
            item.FocusNeighborTop = _filters[Math.Max(0, i - 1)].GetPath();
            item.FocusNeighborBottom = _filters[Math.Min(i + 1, _filters.Count - 1)].GetPath();
        }
    }

    private void CloseFilter(bool changed)
    {
        _menu.Hide();
        _canvas.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Inherited;
        if (changed)
        {
            _selected = null;
            _before = false;
            Rebuild();
        }
        if (changed && _slots.Count > 0) _slots[0].Button.GrabFocus();
        else _filterButton.GrabFocus();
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
        _inspectText.Text = _inspect.AccessibilityName = T("inspect");
        _empty.Text = T("empty");
        _cost.Text = T("cost");
        _shownHope = PlayerHope;
        _hopeBar.Call("set_hope", PlayerHope.Balance, PlayerHope.Maximum, false);
        RefreshStash();
        BindStashDialog();
        string[] titles = [T("all"), T("upgrade"), CardRarity.Common.ToLocString().GetFormattedText(),
            CardRarity.Uncommon.ToLocString().GetFormattedText(), CardRarity.Rare.ToLocString().GetFormattedText()];
        for (int i = 0; i < _filters.Count; i++) _filters[i].Text = titles[i];
        _filterText.Text = _filterButton.AccessibilityName = _filter == 0 ? T("filter") : titles[_filter];
        _menu.GetNode<Control>("List/Cursor").Position = new(0, 60 + 60 * _filter);
        BuildGrid();
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        var holder = _preview.GetNode<Control>("Card");
        Clear(holder);
        _compare.Visible = _selected?.DeckIndex != null;
        _inspect.Visible = _selected != null;
        _amount.Visible = _cost.Visible = _preview.GetNode<Control>("Hope").Visible = _selected != null;
        _preview.GetNode<Control>("Empty").Visible = _selected == null;
        _name.Text = (_before ? _selected?.Card : _selected?.Preview)?.Title ?? T("pick");
        _hint.Text = _selected == null ? T("hint") : Status(_selected);
        _hint.AddThemeFontSizeOverride("font_size", _hint.Text.Length > 32 ? 13 : 17);
        _hint.Size = new(_compare.Visible ? 158 : 312, 40);
        if (_selected != null)
        {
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
        var current = (_slots.FirstOrDefault(s => s.Entry == _selected).Button ?? _slots.FirstOrDefault().Button ?? _filterButton).GetPath();
        _skip.FocusNeighborTop = _confirm.FocusNeighborTop = current;
        _inspect.FocusNeighborBottom = _compare.Visible ? _compare.GetPath() : current;
        _compare.FocusNeighborTop = _inspect.GetPath();
        _compare.FocusNeighborRight = _back.FocusNeighborBottom = current;
        var topRight = (_stash is { Disabled: false } ? _stash : _filterButton).GetPath();
        _back.FocusNeighborRight = _inspect.Visible ? _inspect.GetPath() : topRight;
        _inspect.FocusNeighborRight = topRight;
        _filterButton.FocusNeighborLeft = _stash is { Disabled: false } ? topRight : (_inspect.Visible ? _inspect : _back).GetPath();
        _confirm.Modulate = _confirm.Disabled ? new Color("929292") : Colors.White;
        _amount.AddThemeColorOverride("font_color", shortfall ? UnaffordableCost : new Color("303030"));
        _confirmText.Text = T(_selected?.DeckIndex != null ? "upgrade" : "new")
            + (_selected == null ? "" : "   " + _selected.Price.HopeCost);
        _confirm.AccessibilityName = _confirmText.Text;
        _skip.AccessibilityName = _skipText.Text;
        bool active = _selected?.IsDirectUpgrade == true;
        _confirm.GetNode<Control>("Normal").Visible = !active;
        _confirm.GetNode<Control>("Active").Visible = _confirm.GetNode<Control>("Ambient").Visible = active;
        _confirmText.Modulate = active ? new Color("10342d") : Colors.White;
    }

    private void InspectSelected()
    {
        if (_selected != null) NGame.Instance?.GetInspectCardScreen().Open([_before ? _selected.Card : _selected.Preview], 0);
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
            else if (_menu.Visible) CloseFilter(false);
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
