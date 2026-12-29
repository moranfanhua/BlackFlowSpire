using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Multiplayer;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Runtime;
using BlackFlowSpire.Ui.Common;
using BlackFlowSpire.Ui.Events;
using BlackFlowSpire.Ui.Multiplayer;
using BlackFlowSpire.Ui.Rewards;
using Godot;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Ui.Map;

internal partial class BlackFlowSpireFloorExitUi(RunState state, NMapScreen screen) : Node
{
    public override void _Process(double delta)
    {
        if (!BlackFlowSpireRuntime.CanContinueRun || !ReferenceEquals(BlackFlowSpireRuntime.State, state) || BlackFlowSpireRuntime.IsTraveling
            || !screen.IsOpen || !screen.IsVisibleInTree()) return;
        var map = BlackFlowSpireGenerationService.GetOrGenerate(state);
        if (BlackFlowSpireFloorExitRules.IsPending(map, BlackFlowSpireGenerationService.GetProgress(state))
            && NModalContainer.Instance is { OpenModal: null } container)
            container.Add(new BlackFlowSpireFloorExitScreen(state, screen) { Name = "BlackFlowSpireFloorExitChoice" }, showBackstop: false);
    }
}

internal partial class BlackFlowSpireFloorExitScreen(RunState state, NMapScreen screen) : Control, IScreenContext
{
    private EventView _view = null!;
    private BlackFlowSpireStashedTicketUseView? _ticketUse;
    private bool _hasTickets;
    private bool? _decision;
    private bool _submitted;
    private bool _focused;
    public NetScreenType ScreenType => NetScreenType.Room;
    public Control? DefaultFocusedControl => _ticketUse?.DefaultFocus ?? (_submitted ? null : _decision.HasValue ? _view.LeaveButton : _view?.GetChoice(_hasTickets ? 2 : 1));
    private bool ValidContext => BlackFlowSpireRuntime.CanContinueRun && ReferenceEquals(BlackFlowSpireRuntime.State, state)
        && GodotObject.IsInstanceValid(screen) && screen.IsOpen;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        FitViewport();
        MouseFilter = MouseFilterEnum.Stop;
        _view = new EventView(this, OnChoice, FinishResult);
        if (TeamSync.IsOnline && TeamSync.CanOperate) AddChild(new BlackFlowSpireTeamMapStatus(state));
        ModLocalization.RefreshWithLocale(this, Refresh);
        Refresh();
    }

    private void FitViewport()
    {
        var area = GetViewportRect();
        var inverse = (GetParent() as Control)?.GetGlobalTransformWithCanvas().AffineInverse() ?? Transform2D.Identity;
        Position = inverse * area.Position;
        Size = inverse * area.End - Position;
    }

    private bool HasTickets()
    {
        var map = BlackFlowSpireGenerationService.GetOrGenerate(state);
        return map.GetNode(map.PositionNodeId).Content == BlackFlowSpireNodeContent.Final
            && StashedTicketService.HasEventTickets(state);
    }

    private void Refresh()
    {
        var map = BlackFlowSpireGenerationService.GetOrGenerate(state);
        var node = map.GetNode(map.PositionNodeId);
        var final = node.Content == BlackFlowSpireNodeContent.Final;
        var key = final ? "UI.FLOOR_EXIT.FINAL" : "UI.FLOOR_EXIT.PATH";
        var background = EventView.LoadTexture(BlackFlowSpireFloorExitRules.Background(map, node));
        if (_decision is bool accepted)
        {
            var option = accepted ? ".accept" : ".leave";
            _view.SetStory(background, BlackFlowSpireText.Get(key + option), BlackFlowSpireText.Get(key + option + "_description"));
            _view.ShowResult(BlackFlowSpireText.Get(key + option));
            return;
        }
        _view.SetStory(background, BlackFlowSpireText.Get(key + ".title"), BlackFlowSpireText.Get(key + ".description"));
        _hasTickets = final && StashedTicketService.HasEventTickets(state);
        List<EventOption> options =
        [
            new(BlackFlowSpireText.Get(key + ".accept"), BlackFlowSpireText.Get(key + ".accept_description"),
                EventView.LoadTexture(final ? "zone_end" : "scrap_drop"))
        ];
        if (_hasTickets)
            options.Add(new(BlackFlowSpireText.Get(key + ".ticket"), BlackFlowSpireText.Get(key + ".ticket_description"),
                EventView.LoadTexture("stashed_recruit")));
        options.Add(new(BlackFlowSpireText.Get(key + ".leave"), BlackFlowSpireText.Get(key + ".leave_description"),
            EventView.LoadTexture("leave")));
        _view.SetOptions(options);
    }

    public override void _Process(double delta)
    {
        if (_submitted) return;
        if (!ValidContext)
        {
            if (ReferenceEquals(NModalContainer.Instance?.OpenModal, this)) NModalContainer.Instance.Clear();
            return;
        }
        FitViewport();
        if (!_decision.HasValue && _ticketUse == null && _hasTickets != HasTickets())
        {
            _focused = false;
            Refresh();
        }
        if (!_focused && DefaultFocusedControl is Button { Disabled: false } button)
        {
            _focused = true;
            button.GrabFocus();
        }
    }

    private void OnChoice(int index)
    {
        if (!_hasTickets || index != 1)
        {
            if (_decision.HasValue || !ValidContext || !TeamSync.CanTravel(state)) return;
            _decision = index == 0;
            _focused = false;
            Refresh();
            return;
        }
        if (_ticketUse != null || _submitted || !ValidContext) return;
        _ticketUse = StashedTicketUi.TryShow(this, state, CloseTicketUse);
        if (_ticketUse == null) return;
        _view.Visible = false;
        _view.SetBusy(true);
    }

    private void CloseTicketUse()
    {
        _ticketUse?.Hide();
        _ticketUse?.QueueFree();
        _ticketUse = null;
        _view.Visible = true;
        _view.ResetSelection();
        _view.SetBusy(false);
        _focused = false;
        Refresh();
    }

    private void FinishResult()
    {
        if (_decision is not bool accept || _submitted || !ValidContext) return;
        if (!TeamSync.CanTravel(state))
        {
            _decision = null;
            _focused = false;
            Refresh();
            return;
        }
        _submitted = true;
        _view.SetBusy(true);
        if (ReferenceEquals(NModalContainer.Instance?.OpenModal, this)) NModalContainer.Instance.Clear();
        Callable.From(() => { TaskHelper.RunSafely(BlackFlowSpireRuntime.ResolveFloorExit(accept)); }).CallDeferred();
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (_ticketUse != null || !input.IsActionPressed(MegaInput.cancel) && !input.IsActionPressed(MegaInput.back)) return;
        if (!_decision.HasValue && !_submitted)
        {
            _view.ResetSelection();
            DefaultFocusedControl?.GrabFocus();
        }
        GetViewport().SetInputAsHandled();
    }
}
