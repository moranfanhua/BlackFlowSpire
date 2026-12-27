using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Multiplayer;
using BlackFlowSpire.Runtime;
using BlackFlowSpire.Squads;
using BlackFlowSpire.Squads.Runtime;
using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace BlackFlowSpire.Ui.Map;

internal static class InitialBandSelection
{
    internal const string Scene = "res://BlackFlowSpire/Scenes/Map/InitialBandSelection.tscn";

    internal static Control? Show(NMapScreen screen, RunState state, string inspectionMeta)
    {
        if (screen.GetNodeOrNull<Control>("BlackFlowSpireMap") is { } old)
        {
            if (old.HasNode("InitialBandSelection"))
            {
                old.Show();
                return old.Call("set_operator", TeamSync.IsOperator(state)).AsGodotObject() as Control;
            }
            screen.RemoveChild(old);
            old.QueueFree();
        }
        var root = ResourceLoader.Load<PackedScene>(Scene).Instantiate<Control>();
        root.SetMeta(inspectionMeta, false);
        screen.AddChild(root);
        root.Connect("confirmed", Callable.From<int>(id => TaskHelper.RunSafely(Confirm(id))));
        var rows = new Godot.Collections.Array<Godot.Collections.Dictionary>();
        foreach (var squad in BlackFlowSpireSquadRegistry.All)
            rows.Add(new Godot.Collections.Dictionary
            {
                ["id"] = squad.Id, ["icon"] = squad.IconId,
                ["name"] = BlackFlowSpireText.Get(squad.NameKey),
                ["description"] = BlackFlowSpireText.Get(squad.DescriptionKey)
            });
        root.Call("setup", rows,
            BlackFlowSpireText.Get("SQUAD.title"), BlackFlowSpireText.Get("SQUAD.confirm"));
        return root.Call("set_operator", TeamSync.IsOperator(state)).AsGodotObject() as Control;

        bool RunActive() => ReferenceEquals(state, BlackFlowSpireRuntime.State) && BlackFlowSpireRuntime.CanContinueRun;
        bool PageActive() => GodotObject.IsInstanceValid(screen) && !screen.IsQueuedForDeletion() && screen.IsOpen
            && GodotObject.IsInstanceValid(root) && !root.IsQueuedForDeletion() && root.IsInsideTree()
            && root.GetParent() == screen;

        async Task Confirm(int id)
        {
            if (!RunActive() || !PageActive()) return;
            if (TeamSync.IsOnline)
            {
                var accepted = TeamSync.CanTravel(state) && await TeamSync.Operate(state, TeamAction.SelectBand, id);
                if (!accepted && RunActive() && PageActive())
                    root.Call("reset_selection");
                return;
            }
            var selected = await SquadService.Select(state, id);
            if (!RunActive()) return;
            if (!selected)
            {
                if (PageActive()) root.Call("reset_selection");
                return;
            }
            // A closed page must not prevent saving a selection that already took effect.
            if (PageActive()) BlackFlowSpireMapUi.Show(screen, state, false);
            await SaveManager.Instance.SaveRun(null);
        }
    }
}
