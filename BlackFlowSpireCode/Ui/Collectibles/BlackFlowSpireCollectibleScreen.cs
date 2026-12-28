using BlackFlowSpire.Collectibles.Runtime;
using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Runtime;
using BlackFlowSpire.Ui.Common;
using Godot;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Ui.Collectibles;

internal sealed partial class BlackFlowSpireCollectibleScreen(RunState run, BlackFlowSpireCollectible? detail = null) : Control, IScreenContext
{
    private const string TextKey = "UI.COLLECTIBLES.";
    private const string Folder = "res://BlackFlowSpire/Scenes/Ui/Collectibles/BlackFlowSpireCollectible";
    private Control _view = null!;
    private Queue<BlackFlowSpireCollectible>? _pending;
    private Tween? _entry;
    private bool _readyToClose;
    private ScrollContainer _copy = null!;
    private Label _title = null!;
    private Label _status = null!;
    private Label _id = null!;
    private Label _name = null!;
    private Label _description = null!;
    private Label _flavor = null!;
    private TextureRect _art = null!;
    private GridContainer _list = null!;
    private LineEdit _search = null!;
    private Button _owned = null!;
    private Button _all = null!;
    private Button _close = null!;
    private string? _selected;
    private bool _ownedOnly;

    public bool IsOwnedDetail => detail != null;
    public Control? DefaultFocusedControl => IsOwnedDetail ? _close : _search;

    internal static void Open(RunState run)
    {
        if (BlackFlowSpireRuntime.CanContinueRun && !BlackFlowSpireRuntime.IsTraveling
            && NModalContainer.Instance is { OpenModal: null } container)
            container.Add(new BlackFlowSpireCollectibleScreen(run) { Name = "BlackFlowSpireCollectibles" });
    }

    internal static void OpenOwnedDetail(RunState run, BlackFlowSpireCollectible item)
    {
        if (ReferenceEquals(BlackFlowSpireRuntime.State, run) && BlackFlowSpireRuntime.CanContinueRun && !BlackFlowSpireRuntime.IsTraveling
            && NModalContainer.Instance is { OpenModal: null } container
            && BlackFlowSpireCollectibleService.GetInventory(run).OwnedIds.Contains(item.Id))
            container.Add(new BlackFlowSpireCollectibleScreen(run, item) { Name = "BlackFlowSpireCollectibleDetail" }, showBackstop: false);
    }

    internal static void RefreshShared()
    {
        if (NModalContainer.Instance?.OpenModal is BlackFlowSpireCollectibleScreen screen)
            screen.Refresh();
    }

    internal static void ShowAcquired(RunState run, Queue<BlackFlowSpireCollectible> pending)
    {
        if (pending.Count == 0 || NModalContainer.Instance is not { OpenModal: null } container
            || !BlackFlowSpireRuntime.CanContinueRun || BlackFlowSpireRuntime.IsTraveling) return;
        container.Add(new BlackFlowSpireCollectibleScreen(run, pending.Dequeue())
        {
            Name = "BlackFlowSpireAcquiredCollectible", _pending = pending
        }, showBackstop: false);
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var scene = IsOwnedDetail ? "Dialog" : "Catalog";
        _view = ResourceLoader.Load<PackedScene>(Folder + scene + ".tscn").Instantiate<Control>();
        AddChild(_view);
        var design = _view.Size;
        void Layout()
        {
            var scale = Mathf.Min(Size.X / design.X, Size.Y / design.Y);
            if (scale <= 0) return;
            _view.Scale = Vector2.One * scale;
            _view.Position = (Size - design * scale) / 2;
            if (!IsOwnedDetail) return;
            foreach (var node in new[] { "Scrim", "Backdrop" })
            {
                var layer = _view.GetNode<Control>(node);
                layer.Position = -_view.Position / scale;
                layer.Size = Size / scale;
            }
        }
        Resized += Layout;
        Layout();
        var content = IsOwnedDetail ? _view.GetNode<Control>("Content") : _view;
        _copy = content.GetNode<ScrollContainer>("Scroll");
        _art = content.GetNode<TextureRect>("Art");
        _name = content.GetNode<Label>("Name");
        _description = content.GetNode<Label>("Scroll/Copy/Description");
        _flavor = content.GetNode<Label>("Scroll/Copy/Flavor");
        _close = _view.GetNode<Button>("Close");
        _close.Pressed += Close;
        if (IsOwnedDetail)
        {
            _view.GetNode<Button>("Backdrop").Pressed += Close;
            PlayDialog(false);
        }
        else
        {
            _ownedOnly = BlackFlowSpireCollectibleService.GetInventory(run).OwnedIds.Count > 0;
            _title = _view.GetNode<Label>("Title");
            _status = _view.GetNode<Label>("Status");
            _id = _view.GetNode<Label>("Number");
            _list = _view.GetNode<GridContainer>("Rows/List");
            _search = _view.GetNode<LineEdit>("Search");
            _search.TextChanged += _ => Refresh();
            _owned = _view.GetNode<Button>("Owned");
            _all = _view.GetNode<Button>("All");
            _owned.Pressed += () => { _ownedOnly = true; Refresh(); };
            _all.Pressed += () => { _ownedOnly = false; Refresh(); };
        }
        ModLocalization.RefreshWithLocale(this, Refresh);
        Refresh();
    }

    private void PlayDialog(bool next)
    {
        // Finish the backdrop before switching to the shorter content-only clip.
        if (_entry?.IsRunning() == true) _entry.CustomStep((float)PresentationClip.Load("relic", "popup_gain_relic").Length);
        _readyToClose = false;
        var clip = PresentationClip.Load("relic", next ? "popup_gain_relic_next" : "popup_gain_relic");
        var content = _view.GetNode<Control>("Content");
        var certain = _close.GetNode<Control>("Certain");
        var more = _close.GetNode<Control>("Next");
        more.Visible = _pending?.Count > 0;
        certain.Visible = !more.Visible;
        var scrim = _view.GetNode<Control>("Scrim");
        var deco = _view.GetNode<Control>("Deco");
        var grain = _view.GetNode<Control>("Grain");
        var figures = Enumerable.Range(1, 8).Select(i =>
        {
            var body = _view.GetNode<Control>($"Body{i}");
            var group = i <= 3 ? "front" : "behind";
            return (Body: body, Origin: body.Position, Heart: body.GetNode<Control>("Heart"),
                Back: _view.GetNode<Control>($"Back{i}"), Path: $"panel_bg/group_deer_{group}/root_deer_{i}");
        }).ToArray();
        const string panel = "panel_content/group_content";
        _entry = clip.Play(_view, time =>
        {
            float Sample(string path, string channel) => clip.Sample(path, channel, time);
            content.Position = new(340, 210 - Sample(panel, "m_AnchoredPosition.y"));
            content.Modulate = new(Colors.White, Sample(panel, "m_Alpha"));
            if (next) return;
            _readyToClose = Sample("panel_content/group_tip/tip_continue/hotspot", "m_RaycastTarget") >= 1;
            scrim.Modulate = new(Colors.White, Sample("panel_bg/black_matte", "m_Alpha"));
            deco.Modulate = new(Colors.White, Sample("panel_bg/root_back_deco", "m_Alpha"));
            grain.Modulate = new(Colors.White, Sample("panel_bg/group_back/ui_mesh_bg", "m_Color.a"));
            certain.Scale = Vector2.One * Sample("panel_content/group_tip/tip_certain", "m_ScaleCurves");
            certain.Modulate = new(Colors.White, Sample("panel_content/group_tip/tip_certain", "m_Color.a"));
            more.Modulate = new(Colors.White, Sample("panel_content/group_tip/tip_continue", "m_Color.a"));
            foreach (var f in figures)
            {
                var body = f.Path + "/body";
                var heart = body + "/heart";
                f.Back.Modulate = new(Colors.White, Sample(f.Path + "/back", "m_Color.a"));
                f.Body.Position = f.Origin + new Vector2(Sample(body, "m_AnchoredPosition.x"), -Sample(body, "m_AnchoredPosition.y"));
                f.Body.SelfModulate = new(Sample(body, "m_Color.r"), Sample(body, "m_Color.g"), 0);
                f.Heart.SelfModulate = new(Sample(heart, "m_Color.r"), Sample(heart, "m_Color.g"), 0);
            }
        }, ignoreTimeScale: true);
        _entry.Finished += () => _readyToClose = true;
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (!input.IsActionPressed(MegaInput.cancel) && !input.IsActionPressed(MegaInput.back)) return;
        Close();
        GetViewport().SetInputAsHandled();
    }

    private void Close()
    {
        if (IsOwnedDetail && !_readyToClose) return;
        if (_pending != null && _pending.TryDequeue(out var item))
        {
            detail = item;
            Refresh();
            PlayDialog(true);
            return;
        }
        if (NModalContainer.Instance is { } container && ReferenceEquals(container.OpenModal, this))
            container.Clear();
    }

    private void Refresh()
    {
        var inventory = BlackFlowSpireCollectibleService.GetInventory(run);
        if (detail != null)
        {
            Show(detail, inventory);
            return;
        }

        _title.Text = BlackFlowSpireText.Get(TextKey + "title");
        _close.Text = BlackFlowSpireText.Get(TextKey + "close");
        _owned.ButtonPressed = _ownedOnly;
        _all.ButtonPressed = !_ownedOnly;
        _owned.Text = BlackFlowSpireText.Get(TextKey + "owned") + $" ({inventory.OwnedIds.Count})";
        _all.Text = BlackFlowSpireText.Get(TextKey + "all");
        _view.GetNode<ScrollContainer>("Rows").ScrollVertical = 0;
        _search.PlaceholderText = BlackFlowSpireText.Get(TextKey + "search");
        var query = _search.Text.Trim();
        var items = BlackFlowSpireCollectibleCatalog.All.Where(item => (!_ownedOnly || inventory.OwnedIds.Contains(item.Id))
            && (query.Length == 0 || item.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
                || item.Id.Contains(query, StringComparison.OrdinalIgnoreCase)
                || item.Number.ToString("000").Contains(query, StringComparison.Ordinal))).ToArray();
        foreach (var child in _list.GetChildren())
        {
            _list.RemoveChild(child);
            child.QueueFree();
        }
        var group = new ButtonGroup();
        var selected = items.FirstOrDefault(item => item.Id == _selected) ?? items.FirstOrDefault();
        foreach (var item in items)
        {
            var button = (Button)_view.GetNode<Button>("Item").Duplicate(0);
            _list.AddChild(button);
            button.Show();
            button.TooltipText = item.Title;
            button.GetNode<TextureRect>("Icon").Texture = ResourceLoader.Load<Texture2D>(item.IconPath);
            button.GetNode<Label>("Number").Text = item.Number.ToString("000");
            var marker = button.GetNode<Control>("Selected");
            marker.Visible = item == selected;
            button.Toggled += pressed => marker.Visible = pressed;
            button.Pressed += () => Show(item, inventory);
            button.ButtonGroup = group;
            button.ButtonPressed = item == selected;
        }
        Show(selected, inventory);
    }

    private void Show(BlackFlowSpireCollectible? item, BlackFlowSpireCollectibleInventory inventory)
    {
        _selected = item?.Id;
        _art.Texture = item == null ? null : ResourceLoader.Load<Texture2D>(item.IconPath);
        _art.Visible = item != null;
        _name.Text = item?.Title ?? BlackFlowSpireText.Get(TextKey + "empty");
        _description.Text = item?.Description ?? "";
        _flavor.Text = item?.Flavor ?? "";
        _copy.ScrollVertical = 0;
        if (IsOwnedDetail) return;
        _status.Text = item == null ? "" : BlackFlowSpireText.Get(TextKey + (inventory.OwnedIds.Contains(item.Id) ? "owned"
            : BlackFlowSpireCollectibleRules.CanAcquire(item) ? "available" : "reference"));
        _id.Text = item?.Number.ToString("000") ?? "";
    }
}
