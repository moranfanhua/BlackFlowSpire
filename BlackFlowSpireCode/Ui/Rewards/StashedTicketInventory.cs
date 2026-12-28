using BlackFlowSpire.Persistence;
using BlackFlowSpire.Runtime;
using BlackFlowSpire.Ui.Common;
using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Ui.Rewards;

internal sealed class StashedTicketInventory
{
    private readonly RunState _state;
    private readonly Button _button;
    private readonly Control _panel;
    private readonly Control _tickets;
    private Tween? _reveal;
    private RecruitTicket[] _shown = [];

    internal bool IsOpen => _panel.Visible;

    internal StashedTicketInventory(Control canvas, RunState state, Action onOpen)
    {
        _state = state;
        _panel = StashedTicketUi.Scene<Control>("StashedTicketInventory");
        _panel.Position = new(473, -382);
        _panel.Hide();
        canvas.AddChild(_panel);
        _tickets = _panel.GetNode<Control>("Tickets");
        _button = StashedTicketUi.Scene<Button>("StashedTicketInventoryButton");
        _button.Position = new(969, 9);
        _button.Hide();
        canvas.AddChild(_button);
        _button.Pressed += () =>
        {
            if (IsOpen) Close();
            else
            {
                onOpen();
                RefreshText();
                _panel.Show();
                _panel.Modulate = new Color(1, 1, 1, 0);
                _panel.CreateTween().TweenProperty(_panel, "modulate:a", 1f, 0.18);
            }
        };
        RefreshText();
    }

    internal void Refresh()
    {
        if (LocalContext.GetMe(_state) is not { } player) return;
        var tickets = StashedTicketService.For(_state, player.NetId);
        _button.Visible = tickets.Count > 0;
        if (!_button.Visible)
        {
            Close();
            _reveal?.Kill();
            _reveal = null;
        }
        if (_shown.SequenceEqual(tickets)) return;
        var reveal = _shown.Length == 0 && tickets.Count > 0;
        _shown = tickets.ToArray();
        RefreshText();
        if (reveal)
        {
            var clip = PresentationClip.Load("stashed-ticket", "stashed_ticket_object_show");
            var origin = new Vector2(969, 9);
            var finalY = clip.Sample("panel_content", "m_AnchoredPosition.y", clip.Length);
            _reveal = clip.Play(_button, time =>
            {
                _button.Position = origin + new Vector2(0, finalY - clip.Sample("panel_content", "m_AnchoredPosition.y", time));
                _button.Modulate = new(1, 1, 1, clip.Sample("panel_content", "m_Alpha", time));
            });
        }
    }

    internal void RefreshText()
    {
        var title = StashedTicketUi.Text("inventory");
        StashedTicketUi.Configure(_button, title);
        _button.TooltipText = title;
        _button.GetNode<Label>("Count").Text = _shown.Length.ToString();
        _panel.GetNode<Label>("Title").Text = title;
        _panel.GetNode<Label>("Counts/Count").Text = _shown.Length.ToString();
        _panel.GetNode<Label>("Counts/Maximum").Text = $"/{RecruitTicket.StashCapacity}";
        _panel.GetNode<Label>("Description").Text = StashedTicketUi.Text("inventory_hint");
        var height = 100 + _shown.Length * 94;
        _panel.Position = new(_panel.Position.X, -height);
        _panel.Size = new(_panel.Size.X, height);
        _panel.GetNode<Control>("Background").Size = _panel.Size;
        foreach (var child in _tickets.GetChildren())
        {
            _tickets.RemoveChild(child);
            child.QueueFree();
        }
        for (var index = 0; index < _shown.Length; index++)
        {
            var item = StashedTicketUi.Scene<Control>("StashedTicketInventoryItem");
            item.Position = new(0, index * 94);
            _tickets.AddChild(item);
            StashedTicketUi.BindTicket(item, _shown[index]);
        }
    }

    internal void Close() => _panel.Hide();
}
