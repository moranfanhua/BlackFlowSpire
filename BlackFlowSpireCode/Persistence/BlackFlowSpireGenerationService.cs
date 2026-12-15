using System.Globalization;
using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Multiplayer;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Stages.Runtime;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Persistence;

public static partial class BlackFlowSpireGenerationService
{
    public static bool IsEnabled(RunState? state) => BlackFlowSpireRunStore.GetEnabled(state) != null;

    internal static BlackFlowSpireMap? GetActiveMap(RunState? state)
    {
        if (state == null || BlackFlowSpireRunStore.GetEnabled(state) is not { } data) return null;
        return data.ActivePortal is { } portal && portal.SourceActIndex == state.CurrentActIndex
            ? portal.Map
            : data.Maps.GetValueOrDefault(state.CurrentActIndex);
    }

    public static void Enable(RunState state) => BlackFlowSpireRunStore.Modify(state, data => data.Enabled = true);

    public static BlackFlowSpireEngineInventory GetEngine(RunState state) => BlackFlowSpireRunStore.Get(state).Engine;

    public static void ModifyEngine(RunState state, Action<BlackFlowSpireEngineInventory> update) =>
        BlackFlowSpireRunStore.Modify(state, data => update(data.Engine));

    public static BlackFlowSpireExplorationProgress GetProgress(RunState state)
    {
        var map = GetOrGenerate(state);
        var data = BlackFlowSpireRunStore.Get(state);
        if (data.ActivePortal is { } portal && portal.SourceActIndex == state.CurrentActIndex)
            return portal.Progress;
        if (!data.Progress.TryGetValue(state.CurrentActIndex, out var progress))
        {
            progress = BlackFlowSpireTravelRules.CreateProgress(map);
            BlackFlowSpireRunStore.Modify(state, saved => saved.Progress[state.CurrentActIndex] = progress);
        }
        return progress;
    }

    public static void MarkChanged(RunState state, BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress)
    {
        BlackFlowSpireRunStore.Modify(state, data =>
        {
            if (map.IsPortal && data.ActivePortal is { } portal && portal.SourceActIndex == state.CurrentActIndex)
            {
                portal.Map = map;
                portal.Progress = progress;
                return;
            }
            data.Maps[state.CurrentActIndex] = map;
            data.Progress[state.CurrentActIndex] = progress;
        });
    }

    public static BlackFlowSpireMap GetOrGenerate(RunState runState, BlackFlowSpireGenerationOptions? options = null)
    {
        if (BlackFlowSpireRunStore.TryGet(runState, out var saved))
        {
            if (saved.SchemaVersion != BlackFlowSpireRunData.CurrentSchemaVersion)
                throw new InvalidDataException("Unsupported BlackFlowSpire run-data version.");
            if (saved.ActivePortal is { } portal && portal.SourceActIndex == runState.CurrentActIndex)
            {
                BlackFlowSpireMapValidator.Validate(portal.Map);
                if (BlackFlowSpireTeam.IsGuest) return portal.Map;
                var portalRevealed = BlackFlowSpireFog.RevealNearby(portal.Map, saved.Engine).Count > 0;
                portalRevealed |= BlackFlowSpireCollectibleRules.RevealMap(portal.Map, saved.Engine);
                if (portalRevealed)
                    BlackFlowSpireRunStore.Modify(runState, data =>
                    {
                        if (data.ActivePortal != null) data.ActivePortal.Map = portal.Map;
                    });
                return portal.Map;
            }
            if (saved.Maps.TryGetValue(runState.CurrentActIndex, out var existing))
            {
                BlackFlowSpireMapValidator.Validate(existing);
                if (BlackFlowSpireTeam.IsGuest) return existing;
                var revealed = BlackFlowSpireFog.RevealNearby(existing, saved.Engine).Count > 0;
                revealed |= BlackFlowSpireCollectibleRules.RevealMap(existing, saved.Engine);
                if (revealed)
                    BlackFlowSpireRunStore.Modify(runState, data => data.Maps[runState.CurrentActIndex] = existing);
                return existing;
            }
        }
        var reentries = BlackFlowSpireRunStore.Get(runState).ReminiscenceReentries.GetValueOrDefault(runState.CurrentActIndex);
        var map = GenerateFloor(runState, options, reentries);
        BlackFlowSpireRunStore.Modify(runState, data => data.Maps.Add(runState.CurrentActIndex, map));
        return map;
    }

    internal static void RegenerateForReminiscence(RunState state)
    {
        var act = state.CurrentActIndex;
        var reentries = checked(BlackFlowSpireRunStore.Get(state).ReminiscenceReentries.GetValueOrDefault(act) + 1);
        var map = GenerateFloor(state, options: null, reentries);
        var progress = BlackFlowSpireTravelRules.CreateProgress(map);
        // Native run history keeps earlier visits so only the new map's indexes start fresh.
        progress.HistoryStartIndex = state.MapPointHistory.ElementAtOrDefault(act)?.Count ?? 0;
        BlackFlowSpireRunStore.Modify(state, data =>
        {
            data.Engine.Collectibles.ReminiscenceUsed = true;
            data.ReminiscenceReentries[act] = reentries;
            data.Maps[act] = map;
            data.Progress[act] = progress;
        });
    }

    private static BlackFlowSpireMap GenerateFloor(RunState runState, BlackFlowSpireGenerationOptions? options, int reentries)
    {
        var seed = reentries > 0
            ? FormattableString.Invariant($"{runState.Rng.Seed}/reminiscence/{reentries}")
            : string.IsNullOrWhiteSpace(runState.Rng.StringSeed)
            ? runState.Rng.Seed.ToString(CultureInfo.InvariantCulture)
            : runState.Rng.StringSeed;
        var engine = GetEngine(runState);
        options ??= BlackFlowSpireFloorPlan.GenerationOptions(runState.CurrentActIndex);
        options = options with { IsMultiplayer = runState.Players.Count > 1 };
        options = BlackFlowSpireCollectibleRules.ModifyGenerationOptions(engine.Collectibles, options);
        var map = BlackFlowSpireMapGenerator.Generate(seed, runState.CurrentActIndex, options);
        BlackFlowSpireEncounterService.Populate(runState, map);
        BlackFlowSpireNaturalRules.NodesRevealed(engine, map.Nodes.Count(node => node.Revealed && node.Kind != BlackFlowSpireNodeKind.Empty));
        BlackFlowSpireCollectibleRules.RevealMap(map, engine);
        return map;
    }
}
