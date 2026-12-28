using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Runtime;
using BlackFlowSpire.Ui.Common;
using Godot;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Ui.Rewards;

internal sealed partial class BlackFlowSpireRecruitScreen
{
    private Button? _stash;
    private Control? _stashDialog;

    private void CreateStash()
    {
        _stash = StashedTicketUi.Scene<Button>("StashTicketButton");
        _stash.Position = new(933, -8);
        _canvas.AddChild(_stash);
        _stash.Pressed += OpenStashDialog;
        var sheen = (Control)_stash.GetNode<Control>("Available").Duplicate(0);
        sheen.Name = "Sheen";
        sheen.MouseFilter = MouseFilterEnum.Ignore;
        sheen.Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
        _stash.AddChild(sheen);
        var loop = PresentationClip.Load("stashed-ticket", "loop_ticket");
        loop.Play(_stash, time =>
            sheen.Modulate = new Color(1, 1, 1, loop.Sample("fx", "m_Color.a", time))).SetLoops();
    }

    private int StashedCount => StashedTicketService.For((RunState)player.RunState, player.NetId).Count;

    private void RefreshStash()
    {
        if (_stash == null) return;
        var count = StashedCount;
        var full = count >= RecruitTicket.StashCapacity;
        var title = StashedTicketUi.Text("stash");
        _stash.Disabled = full;
        _stash.GetNode<Control>("Sheen").Visible = !full;
        _stash.GetNode<Control>("Available").Visible = !full;
        _stash.GetNode<Control>("Full").Visible = full;
        _stash.GetNode<Label>("Title").Text = title;
        _stash.GetNode<Label>("Count").Text = full ? StashedTicketUi.Text("full") : StashedTicketUi.Count(count);
        _stash.TooltipText = full ? StashedTicketUi.Text("full") : title;
        StashedTicketUi.Configure(_stash, title);
        if (!full) _stash.FocusNeighborLeft = _back.GetPath();
        _stash.FocusNeighborRight = _filterButton.GetPath();
    }

    private void OpenStashDialog()
    {
        if (_stashDialog != null || StashedCount >= RecruitTicket.StashCapacity) return;
        var dialog = StashedTicketUi.Scene<Control>("StashTicketDialog");
        _stashDialog = dialog;
        AddChild(dialog);
        _canvas.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Disabled;
        _canvas.MouseBehaviorRecursive = MouseBehaviorRecursiveEnum.Disabled;

        StashedTicketUi.Fit(dialog, Size);
        var cancel = dialog.GetNode<Button>("Cancel");
        var confirm = dialog.GetNode<Button>("Confirm");
        cancel.Pressed += CloseStashDialog;
        dialog.GetNode<Button>("Backdrop").Pressed += CloseStashDialog;
        confirm.Pressed += () =>
        {
            if (StashedCount < RecruitTicket.StashCapacity)
                Finish(new(Stash: true));
        };
        cancel.FocusNeighborRight = confirm.GetPath();
        confirm.FocusNeighborLeft = cancel.GetPath();
        BindStashDialog();
        PlayStashDialogEntry(dialog);
        cancel.GrabFocus();
    }

    private static void PlayStashDialogEntry(Control dialog)
    {
        // Timing and content offsets come from popup_stash_ticket.
        var tween = dialog.CreateTween().SetParallel();
        Fade("Scrim", 0, 0.3333);
        foreach (var node in new[] { "TicketIcon", "TicketTitle", "Line", "TicketDescription" })
        {
            Fade(node, 0.1667, 0.8333);
            var control = dialog.GetNode<Control>(node);
            var y = control.Position.Y;
            control.Position = new(control.Position.X, y + 51.8618f);
            var shift = dialog.CreateTween().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            shift.TweenInterval(0.1667);
            shift.TweenProperty(control, "position:y", y + 11.3489f, 0.2);
            shift.TweenProperty(control, "position:y", y, 0.4667);
        }
        foreach (var node in new[] { "Title", "TitleLeft", "TitleRight", "Tip" })
            Fade(node, 0.1667, 0.8333);
        foreach (var node in new[] { "TicketBackdrop", "Cancel", "Confirm", "Count" })
            Fade(node, 0.1667, 0.5);
        Fade("GoldDecoration", 0.3333, 0.8333);
        Fade("TreeGlow", 0.3333, 1);
        Fade("Bird1", 0.4667, 1.1333);
        Fade("Bird2", 0.6333, 1.3);
        Fade("Bird3", 0.3333, 1);
        Fade("Bird4", 0.8, 1.4667);
        var clip = PresentationClip.Load("stashed-ticket", "popup_stash_ticket");
        var figureNumbers = new[] { 1, 2, 3, 4, 5, 6 };
        var birdNumbers = new[] { 1, 2, 3, 4 };
        clip.Play(dialog, time =>
        {
            foreach (var index in figureNumbers)
            {
                var figure = dialog.GetNode<Control>($"Figure{index}");
                var red = clip.Sample($"panel_bg/group_man_front/root ({index})/body", "m_Color.r", time);
                figure.SelfModulate = new(red, figure.SelfModulate.G, figure.SelfModulate.B, figure.SelfModulate.A);
            }
            foreach (var index in birdNumbers)
            {
                var bird = dialog.GetNode<Control>($"Bird{index}");
                var red = clip.Sample($"panel_content/group_deco/root_bird/bird ({index})", "m_Color.r", time);
                bird.SelfModulate = new(red, bird.SelfModulate.G, bird.SelfModulate.B, bird.SelfModulate.A);
            }
        });

        void Fade(string path, double start, double end)
        {
            var node = dialog.GetNode<Control>(path);
            var initial = node.Modulate;
            node.Modulate = new(initial, 0);
            tween.TweenProperty(node, "modulate:a", initial.A, end - start).SetDelay(start);
        }
    }

    private void BindStashDialog()
    {
        if (_stashDialog is not { } dialog) return;
        dialog.GetNode<Label>("Title").Text = StashedTicketUi.Text("confirm_title");
        dialog.GetNode<Label>("Tip").Text = StashedTicketUi.Text("confirm_tip");
        dialog.GetNode<Label>("TicketTitle").Text = BlackFlowSpireText.Get(PackKey + ".title");
        dialog.GetNode<Label>("TicketDescription").Text = BlackFlowSpireText.Get(PackKey + ".description");
        dialog.GetNode<Label>("Count").Text = StashedTicketUi.Text("count_after",
            ("Count", StashedTicketUi.Count(StashedCount + 1)));
        foreach (var (path, key) in new[] { ("Cancel", "cancel"), ("Confirm", "stash") })
        {
            var button = dialog.GetNode<Button>(path);
            var text = StashedTicketUi.Text(key);
            button.GetNode<Label>("Text").Text = text;
            StashedTicketUi.Configure(button, text);
        }
    }

    private void CloseStashDialog()
    {
        if (_stashDialog is not { } dialog) return;
        _stashDialog = null;
        dialog.Hide();
        dialog.QueueFree();
        _canvas.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Inherited;
        _canvas.MouseBehaviorRecursive = MouseBehaviorRecursiveEnum.Inherited;

        _stash?.GrabFocus();
    }
}
