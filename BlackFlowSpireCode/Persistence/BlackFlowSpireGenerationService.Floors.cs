using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Multiplayer;
using BlackFlowSpire.Parts.Runtime;
using BlackFlowSpire.Runtime;
using BlackFlowSpire.Topia;
using BlackFlowSpire.Ui.Collectibles;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Persistence;

public static partial class BlackFlowSpireGenerationService
{
    internal static void EnterFloor(RunState state)
    {
        var floor = state.CurrentActIndex;
        var engine = GetEngine(state);
        if (engine.LastFloorIndex == floor) return;

        var count = BlackFlowSpireCollectibleRules.ChessboxRecruits(engine.Collectibles, floor);
        var recruits = count > 0 && !TeamSync.IsGuest ? BlackFlowSpireRuntime.DrawChessboxRecruits(state, count) : [];
        RunStore.Modify(state, data =>
        {
            if (data.Engine.LastFloorIndex == floor) return;
            data.Engine.EnterFloor(floor);
            foreach (var (playerId, card) in recruits)
                AddEmployedCard(data, playerId, card);
        });
    }

    public static BlackFlowSpireFloorTransition? GetFloorTransition(RunState state) => RunStore.Get(state).PendingFloorTransition;
    public static void SetFloorTransition(RunState state, BlackFlowSpireFloorTransition? transition) =>
        RunStore.Modify(state, data => data.PendingFloorTransition = transition);

    internal static void ApplyFloorTransition(RunState state, BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress,
        bool reentering = false)
    {
        if (GetFloorTransition(state) is not { } transition
            || map.ActIndex != transition.SourceActIndex + (reentering ? 0 : 1)) return;
        var actionPoints = checked(map.Options.InitialActionPoints + (reentering ? 0 : transition.ActionPointBonus));
        var firstPartId = GetEngine(state).NextId;
        RunStore.Modify(state, data =>
        {
            if (data.PendingFloorTransition != transition) return;
            GrantTeamHope(state, data, transition.Hope);
            progress.ActionPointsRemaining = actionPoints;
            // On an ordinary transition, EnterFloor has already expired the previous floor's temporary parts.
            data.Engine.Add(transition.Reward);
            data.PendingFloorTransition = null;
        });
        BlackFlowSpireCollectibleScreen.QueueParts(state, firstPartId);
    }

    internal static async Task<bool> SettleTopiaTransit(RunState state, BlackFlowSpireExplorationProgress progress)
    {
        var transit = progress.PendingTopiaTransit;
        if (transit == default) return false;
        if (RunStore.Get(state).Squad.Current?.IgnoresPractopiaDirectives == true)
        {
            RunStore.Modify(state, _ => progress.PendingTopiaTransit = default);
            return true;
        }
        var owner = transit.OriginiumDelta < 0
            ? TeamSync.Owner(state) ?? throw new InvalidOperationException("No player owns the transit cost.")
            : null;
        var loss = transit.GoldLoss(owner?.Gold ?? 0, BlackFlowSpirePartService.GoldPerOriginium);
        var goldCommand = Task.CompletedTask;
        RunStore.Modify(state, data =>
        {
            // The native command updates gold and its history synchronously.
            if (loss > 0) goldCommand = PlayerCmd.LoseGold(loss, owner!);
            (data.TargetLife, data.TargetShield) = transit.Apply(data.TargetLife, data.TargetShield, data.Engine);
            progress.PendingTopiaTransit = default;
        });
        await goldCommand;
        if (loss > 0) TeamSync.RecordGold(state, -loss, owner, lost: true);
        return true;
    }

    internal static void QueueTopiaGold(RunState state)
    {
        var saved = RunStore.Get(state);
        if (!saved.Progress.Values.Any(progress => progress.PendingTopiaOriginium > 0)
            && !(saved.ActivePortal?.Progress.PendingTopiaOriginium > 0)) return;
        RunStore.Modify(state, data =>
        {
            foreach (var progress in data.Progress.Values.Where(progress => progress.PendingTopiaOriginium > 0))
                BlackFlowSpireTopiaRules.QueueCompletionGold(progress, data.Engine.Collectibles, BlackFlowSpirePartService.GoldPerOriginium);
            if (data.ActivePortal is { Progress.PendingTopiaOriginium: > 0 } portal)
                BlackFlowSpireTopiaRules.QueueCompletionGold(portal.Progress, data.Engine.Collectibles, BlackFlowSpirePartService.GoldPerOriginium);
        });
    }
}
