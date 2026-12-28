using BlackFlowSpire.Audio;
using BlackFlowSpire.Map.Presentation;
using STS2RitsuLib.Ui.Toast;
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
        _stash.Position = new(1015, -8);
        _canvas.AddChild(_stash);
        _stash.Pressed += OpenStashDialog;
        var sheen = _stash.GetNode<TextureRect>("Sheen");
        var loop = PresentationClip.Load("stashed-ticket", "loop_ticket");
        loop.Play(_stash, time =>
            sheen.SelfModulate = new Color(0, loop.Sample("fx", "m_Color.g", time),
                loop.Sample("fx", "m_Color.b", time), loop.Sample("fx", "m_Color.a", time))).SetLoops();
    }

    private int StashedCount => StashedTicketService.For((RunState)player.RunState, player.NetId).Count;

    private void RefreshStash()
    {
        if (_stash == null) return;
        var count = StashedCount;
        var full = count >= RecruitTicket.StashCapacity;
        var title = StashedTicketUi.Text("stash");
        _stash.GetNode<Control>("FullMatte").Visible = full;
        _stash.GetNode<Control>("Sheen").Visible = !full;
        _stash.GetNode<Control>("Available").Visible = !full;
        _stash.GetNode<Control>("Full").Visible = full;
        _stash.GetNode<Label>("Title").Text = title;
        _stash.GetNode<Label>("Count").Text = StashedTicketUi.Count(count);
        StashedTicketUi.Configure(_stash, full ? StashedTicketUi.Text("full") : title);
        _stash.FocusNeighborLeft = _back.GetPath();
    }

    private bool StashFull()
    {
        if (StashedCount < RecruitTicket.StashCapacity) return false;
        RefreshStash();
        RitsuToastService.Show(new(StashedTicketUi.Text("full")));
        return true;
    }

    private void OpenStashDialog()
    {
        if (_stashDialog != null || StashFull()) return;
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
            if (StashFull()) CloseStashDialog();
            else Finish(new(Stash: true));
        };
        cancel.FocusNeighborRight = confirm.GetPath();
        confirm.FocusNeighborLeft = cancel.GetPath();
        BindStashDialog();
        UiSound.Play(this, "g_ui_save_rl6");
        PlayStashDialogEntry(dialog);
    }

    private static void PlayStashDialogEntry(Control dialog)
    {
        var clip = PresentationClip.Load("stashed-ticket", "popup_stash_ticket");
        var content = new[] { "TicketIcon", "TicketTitle", "Line", "TicketDescription" }
            .Select(path => dialog.GetNode<Control>(path)).Select(node => (Node: node, Y: node.Position.Y)).ToArray();
        var fades = new List<(Control Node, string Path, string Key)>();
        void BindAlpha(string path, string key, params string[] names)
        {
            foreach (var name in names) fades.Add((dialog.GetNode<Control>(name), path, key));
        }

        BindAlpha("panel_bg/black_matte", "m_Alpha", "Scrim");
        BindAlpha("panel_bg/root_back_deco", "m_Alpha", "LeftMatte", "RightMatte", "LeftAccent", "RightAccent");
        BindAlpha("panel_content/group_content", "m_Alpha", "TicketIcon", "TicketTitle", "Line", "TicketDescription");
        BindAlpha("panel_content/group_title", "m_Alpha", "Title", "TitleLeft", "TitleRight");
        BindAlpha("panel_content/group_tip", "m_Alpha", "Tip");
        BindAlpha("panel_content/group_button", "m_Alpha", "Cancel", "Confirm", "Count");
        BindAlpha("panel_content/bg_matte", "m_Color.a", "TicketBackdrop");
        BindAlpha("panel_content/group_deco/tree_bg", "m_Color.a", "TreeBackground");
        BindAlpha("panel_content/gold_deco", "m_Color.a", "GoldDecoration");
        BindAlpha("panel_bg/group_back/bg_tex", "m_Color.a", "CenterGrain");
        foreach (int i in new[] { 1, 2, 3, 6 })
            BindAlpha($"panel_bg/group_man_front/root ({i})/bg", "m_Color.a", $"FigureBackdrop{i}");

        var figures = Enumerable.Range(1, 6).Select(i => (Node: dialog.GetNode<Control>($"Figure{i}"),
            Path: $"panel_bg/group_man_front/root ({i})/body")).ToArray();
        var birds = Enumerable.Range(1, 4).Select(i => (Node: dialog.GetNode<Control>($"Bird{i}"),
            Path: $"panel_content/group_deco/root_bird/bird ({i})")).ToArray();
        var grain = dialog.GetNode<Control>("CenterGrain");
        var ring = grain.GetNode<Control>("Ring");
        var strip = dialog.GetNode<Control>("Strip");
        var tree = dialog.GetNode<Control>("Tree");
        var glow = dialog.GetNode<Control>("TreeGlow");
        var cancel = dialog.GetNode<Button>("Cancel");
        var confirm = dialog.GetNode<Button>("Confirm");
        var backdrop = dialog.GetNode<Button>("Backdrop");
        clip.Play(dialog, time =>
        {
            float Sample(string path, string key) => clip.Sample(path, key, time);
            var locked = Sample("", "m_Interactable") == 0;
            if (cancel.Disabled != locked)
            {
                cancel.Disabled = confirm.Disabled = backdrop.Disabled = locked;
                if (!locked) cancel.GrabFocus();
            }
            foreach (var (node, path, key) in fades)
                node.Modulate = new Color(Colors.White, Sample(path, key));
            float shift = 14 - Sample("panel_content/group_content", "m_AnchoredPosition.y");
            foreach (var (node, y) in content) node.Position = new(node.Position.X, y + shift);
            foreach (var (node, path) in figures)
                node.SelfModulate = new(Sample(path, "m_Color.r"), Sample(path, "m_Color.g"), 0, 1);
            foreach (var (node, path) in birds)
                node.SelfModulate = new(Sample(path, "m_Color.r"), 0, 0, Sample(path, "m_Color.a"));
            const string mesh = "panel_bg/group_back/bg_tex";
            ring.SelfModulate = new(1, Sample(mesh, "m_Color.g"), Sample(mesh, "m_Color.r"), 1);
            grain.Scale = Vector2.One * Sample("panel_bg/group_back/bg_tex", "m_ScaleCurves");
            strip.SelfModulate = new(1, Sample("panel_content/group_deco/root_deco/deco", "m_Color.g"), 0, 1);
            tree.SelfModulate = new(1, Sample("panel_content/group_deco/tree", "m_Color.g"), 0, 1);
            glow.SelfModulate = new(1, Sample("panel_content/group_deco/tree_glow", "m_Color.g"),
                Sample("panel_content/group_deco/tree_glow", "m_Color.b"), 1);
        });
    }

    private void BindStashDialog()
    {
        if (_stashDialog is not { } dialog) return;
        dialog.GetNode<Label>("Title").Text = StashedTicketUi.Text("confirm_title");
        dialog.GetNode<Label>("Tip").Text = StashedTicketUi.Text("confirm_tip");
        dialog.GetNode<Label>("TicketTitle").Text = BlackFlowSpireText.Get(PackKey + ".title");
        dialog.GetNode<Label>("TicketDescription").Text = BlackFlowSpireText.Get(PackKey + ".description");
        dialog.GetNode<TextureRect>("TicketIcon").Texture = StashedTicketUi.TicketIcon(ticket);
        dialog.GetNode<Label>("Count/Title").Text = StashedTicketUi.Text("inventory");
        dialog.GetNode<Label>("Count/Current").Text = StashedCount.ToString();
        dialog.GetNode<Label>("Count/Maximum").Text = RecruitTicket.StashCapacity.ToString();
        foreach (var (path, key) in new[] { ("Cancel", "cancel"), ("Confirm", "confirm") })
        {
            var button = dialog.GetNode<Button>(path);
            var text = StashedTicketUi.Text(key);
            button.GetNode<Label>("Text").Text = text;
            StashedTicketUi.Configure(button, text);
        }
    }

    private void CloseStashDialog()
    {
        if (_stashDialog is not { } dialog || dialog.GetNode<Button>("Cancel").Disabled) return;
        _stashDialog = null;
        dialog.Hide();
        dialog.QueueFree();
        _canvas.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Inherited;
        _canvas.MouseBehaviorRecursive = MouseBehaviorRecursiveEnum.Inherited;

        _stash?.GrabFocus();
    }
}
