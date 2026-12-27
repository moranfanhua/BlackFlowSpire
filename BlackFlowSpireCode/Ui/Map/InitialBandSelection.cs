using Environment = System.Environment;
using System.Text.Json;
using BlackFlowSpire.Multiplayer;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Runtime;
using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace BlackFlowSpire.Ui.Map;

internal static class InitialBandSelection
{
    private const string Scene = "res://BlackFlowSpire/Scenes/Map/InitialBandSelection.tscn";
    private static readonly Lazy<HashSet<int>> BandIds = new(() =>
    {
        using var rows = JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://BlackFlowSpire/Data/initial_bands.json"));
        return rows.RootElement.EnumerateArray()
            .Select(row => row.GetProperty("id").GetInt32()).ToHashSet();
    });

    internal static bool Available(int id) => BandIds.Value.Contains(id);

    internal static bool Pending(RunState state) => state.CurrentActIndex == 0
        && RunStore.GetEnabled(state) is { InitialBandId: 0, ActivePortal: null } data
        && data.Progress.TryGetValue(0, out var progress) && progress.StepsTaken == 0 && progress.PendingNodeId == null;

    internal static bool Commit(RunState state, int id)
    {
        if (!Pending(state) || !Available(id)) return false;
        RunStore.Modify(state, data => data.InitialBandId = id);
        return true;
    }

    // Resolve the local theme without shipping a developer's absolute source path in the DLL.
    private static string ThemeDirectory()
    {
        if (Environment.GetEnvironmentVariable("BFS_RL06_ASSETS") is { Length: > 0 } configured)
            return configured;
        const string relative = "artifacts/unpacked/arknights-rogue6";
        var project = ProjectSettings.GlobalizePath("res://" + relative);
        if (Directory.Exists(project)) return project;
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "BFS", relative);
    }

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
        root.Call("setup", ThemeDirectory().Replace('\\', '/'));
        return root.Call("set_operator", TeamSync.IsOperator(state)).AsGodotObject() as Control;

        async Task Confirm(int id)
        {
            if (!GodotObject.IsInstanceValid(root) || !root.IsInsideTree() || !screen.IsOpen
                || !ReferenceEquals(state, BlackFlowSpireRuntime.State) || !BlackFlowSpireRuntime.CanContinueRun) return;
            if (TeamSync.IsOnline)
            {
                var accepted = TeamSync.CanTravel(state) && await TeamSync.Operate(state, TeamAction.SelectBand, id);
                if (!accepted && GodotObject.IsInstanceValid(root) && root.IsInsideTree())
                    root.Call("reset_selection");
                return;
            }
            if (!Commit(state, id)) { root.Call("reset_selection"); return; }
            BlackFlowSpireMapUi.Show(screen, state, false);
            await SaveManager.Instance.SaveRun(null);
        }
    }
}
