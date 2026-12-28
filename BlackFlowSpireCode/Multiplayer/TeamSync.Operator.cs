using BlackFlowSpire.Recruitment;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Parts.Runtime;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Squads;
using BlackFlowSpire.Squads.Runtime;
using BlackFlowSpire.Runtime;
using BlackFlowSpire.Shop;
using BlackFlowSpire.Ui.Map;
using BlackFlowSpire.Ui.Shop;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Networking.Sidecar;

namespace BlackFlowSpire.Multiplayer;

internal static partial class TeamSync
{
    private sealed record OperatorRequest(long Request, long Turn, TeamCommand Command);
    private sealed record OperatorReply(long Request, bool Accepted);
    private static readonly RitsuLibSidecarSyncMessageDescriptor<OperatorRequest> OperatorRequestMessage = new(
        Entry.ModId, "operator-request/v1", Encode, Decode<OperatorRequest>, OnOperatorRequest, ShouldBuffer: false);
    private static readonly RitsuLibSidecarSyncMessageDescriptor<OperatorReply> OperatorReplyMessage = new(
        Entry.ModId, "operator-reply/v1", Encode, Decode<OperatorReply>, OnOperatorReply, ShouldBuffer: false);

    internal static bool IsOperator(RunState state) => !IsOnline || BlackFlowSpireGenerationService.TeamData(state).Turn.PlayerId == Net.NetId;
    internal static bool CanOperate => BlackFlowSpireRuntime.State is { } state && IsOperator(state);

    private static void Redraw(RunState state, BlackFlowSpireOperatorTurn turn)
    {
        var map = BlackFlowSpireGenerationService.GetOrGenerate(state);
        turn.Draw(map.Seed, map.ActIndex, RunManager.Instance.RunLobby?.PlayerIds ?? state.Players.Select(p => p.NetId));
        BlackFlowSpireGenerationService.SaveTeamChange(state);
    }

    internal static void UpdateTurn(RunState state, BlackFlowSpireExplorationProgress progress)
    {
        if (!IsHost) return;
        var data = BlackFlowSpireGenerationService.TeamData(state);
        var turn = data.Turn;
        if (turn.PlayerId == null || RunManager.Instance.RunLobby is { } lobby && !lobby.PlayerIds.Contains(turn.PlayerId.Value))
            Redraw(state, turn);
        else if (turn.EnteredNode && progress.PendingNodeId == null && data.PendingFloorTransition == null
            && progress.HuntPhase is BlackFlowSpireHuntPhase.None or BlackFlowSpireHuntPhase.Won)
        {
            turn.EnteredNode = false;
            Redraw(state, turn);
        }
    }

    internal static async Task<bool> Operate(RunState state, TeamAction action, int argument = 0,
        int[]? items = null, long ticket = 0, string? key = null, RecruitDecision? recruit = null)
    {
        var session = SessionFor(state);
        if (!IsOnline || !Net.IsConnected || !IsPersonalAction(action) && !IsOperator(state)) return false;
        var command = new TeamCommand(action, argument, session.Completed + 1, RoomKey.From(state),
            Net.NetId, items, ticket, key, recruit);
        var request = new OperatorRequest(++session.RequestId, BlackFlowSpireGenerationService.TeamData(state).Turn.Number, command);
        if (IsHost) return await Accept(state, Net.NetId, request);
        var reply = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        session.Replies.Add(request.Request, reply);
        try { return RitsuLibSidecarSyncMessages.SendToHost(Net, OperatorRequestMessage, request) && await reply.Task; }
        finally { session.Replies.Remove(request.Request); }
    }

    private static async Task OnOperatorRequest(RitsuLibSidecarSyncMessageContext<OperatorRequest> context)
    {
        if (!context.IsHostIngest || !IsHost || !ReferenceEquals(Net, context.NetService)
            || BlackFlowSpireRuntime.State is not { } state) return;
        var accepted = await Accept(state, context.SenderNetId, context.Message);
        if (ReferenceEquals(context.NetService, Net) && Net.IsConnected)
            RitsuLibSidecarSyncMessages.SendToPeer(Net, context.SenderNetId, OperatorReplyMessage, new(context.Message.Request, accepted));
    }

    private static Task OnOperatorReply(RitsuLibSidecarSyncMessageContext<OperatorReply> context)
    {
        if (Net is NetClientGameService { IsConnected: true } client && context.SenderNetId == client.HostNetId
            && ReferenceEquals(Net, context.NetService) && BlackFlowSpireRuntime.State is { } state)
            SessionFor(state).Replies.GetValueOrDefault(context.Message.Request)?.TrySetResult(context.Message.Accepted);
        return Task.CompletedTask;
    }

    private static async Task<bool> Accept(RunState state, ulong sender, OperatorRequest request)
    {
        var cmd = request.Command;
        var session = SessionFor(state);
        if (IsPersonalAction(cmd.Action))
        {
            // Concurrent personal claims can arrive against the same command ID.
            // Serialize them on the host and recheck the saved receipt after the preceding transaction.
            while (session.CommandQueued && session.Operation is { } previous) await previous.Task;
        }
        if (!ReferenceEquals(state, BlackFlowSpireRuntime.State) || !BlackFlowSpireRuntime.CanContinueRun || session.CommandQueued || RunManager.Instance.IsChangingRooms
            || CombatManager.Instance.IsInProgress || cmd.Actor != sender
            || cmd.Room != RoomKey.From(state) || RunManager.Instance.RunLobby?.PlayerIds.Contains(sender) != true)
            return false;
        var data = BlackFlowSpireGenerationService.TeamData(state);
        if (SquadService.Pending(state) != (cmd.Action == TeamAction.SelectBand)
            || cmd.Action == TeamAction.SelectBand && BlackFlowSpireSquadRegistry.Find(cmd.Argument) == null) return false;
        if (InitialRecruitService.Pending(state) != InitialRecruitService.IsAction(cmd.Action)) return false;
        if (InitialRecruitService.IsAction(cmd.Action))
            return state.CurrentRoom is MapRoom && data.InitialRecruits.TryGetValue(sender, out var entry)
                && !entry.Finished && await Queue(state, cmd with { Id = session.Completed + 1 });
        if (cmd.Action == TeamAction.ClaimOffer)
            return data.ShopTickets.Any(t => t.Purchase == cmd.Ticket && t.Player == sender)
                && await Queue(state, cmd with { Id = session.Completed + 1 });
        if (cmd.Action is TeamAction.EmployHire or TeamAction.EmployRefresh)
        {
            var progress = BlackFlowSpireGenerationService.GetProgress(state);
            var map = BlackFlowSpireGenerationService.GetOrGenerate(state);
            return state.CurrentRoom is MapRoom && EmployRules.IsPending(map, progress)
                && await Queue(state, cmd with { Id = session.Completed + 1 });
        }
        if (cmd.Id != session.Completed + 1 || !Enum.IsDefined(cmd.Action) || cmd.Action is TeamAction.RestoreRoom or TeamAction.ResumeExit
            || cmd.Action == TeamAction.Expedition && cmd.Argument != ExpeditionRules.Leave
            || data.Turn.Number != request.Turn || data.Turn.PlayerId != sender) return false;
        bool shop = cmd.Action is TeamAction.ShopOffer or TeamAction.ShopPart
            or TeamAction.ShopCollectible or TeamAction.ShopRefresh or TeamAction.SellParts
            or TeamAction.Cultivate or TeamAction.Harvest;
        if (cmd.Action == TeamAction.LeaveNode)
        {
            if (data.Progress[state.CurrentActIndex].PendingNodeId == null) return false;
            if (state.CurrentRoom is EventRoom { CanonicalEvent.IsShared: true })
            {
                if (RunManager.Instance.EventSynchronizer.Events.Any(e => !e.IsFinished)) return false;
            }
            else if (state.CurrentRoom is not MerchantRoom || data.ShopTickets.Any(t => RunManager.Instance.RunLobby!.PlayerIds.Contains(t.Player))) return false;
        }
        else if (shop)
        {
            if (state.CurrentRoom is not MerchantRoom || NMapScreen.Instance is { IsOpen: true } open && !BlackFlowSpireMapUi.IsInspection(open)) return false;
        }
        else if (cmd.Action is not (TeamAction.Equip or TeamAction.Discard)
            && (NMapScreen.Instance is not { IsOpen: true } screen || BlackFlowSpireMapUi.IsInspection(screen) || !TeamReady(state)))
            return false;
        if (cmd.Action == TeamAction.Move)
        {
            var map = BlackFlowSpireGenerationService.GetOrGenerate(state);
            if (!map.Nodes.Any(n => n.Id == cmd.Argument)) return false;
            try { BlackFlowSpireTravelRules.PlanMove(map, BlackFlowSpireGenerationService.GetProgress(state), cmd.Argument, data.Engine); }
            catch (ArgumentException) { return false; }
            catch (InvalidOperationException) { return false; }
        }
        return await Queue(state, cmd);
    }

    private static bool IsPersonalAction(TeamAction action) =>
        InitialRecruitService.IsAction(action) || action is TeamAction.ClaimOffer or TeamAction.EmployHire or TeamAction.EmployRefresh;

    internal static void ReturnToMap()
    {
        if (NMapScreen.Instance is not { } screen) return;
        if (screen.IsOpen && BlackFlowSpireMapUi.IsInspection(screen)) BlackFlowSpireRuntime.CloseMap(screen, false);
        screen.Open(false);
    }

    private static async Task<bool> ExecuteUtility(RunState state, TeamCommand cmd)
    {
        var player = state.Players.Single(p => p.NetId == cmd.Actor);
        var engine = BlackFlowSpireGenerationService.GetEngine(state);
        switch (cmd.Action)
        {
            case TeamAction.Equip:
                if (cmd.Argument >= 0 && !engine.Parts.Any(p => p.Id == cmd.Argument && p.RemainingUses > 0)) return false;
                await BlackFlowSpirePartService.Load(cmd.Argument < 0 ? null : cmd.Argument);
                break;
            case TeamAction.Exhaust:
                await BlackFlowSpirePartService.ExhaustActionPoints(state);
                break;
            case TeamAction.Discard:
            case TeamAction.SellParts:
                int[] ids = cmd.Action == TeamAction.Discard ? [cmd.Argument] : cmd.Items ?? [];
                var held = ShopSaleItem.Get(state).Select(p => p.Id).ToHashSet();
                if (ids.Length == 0 || ids.Any(id => !held.Contains(id))) return false;
                if (cmd.Action == TeamAction.Discard)
                {
                    if (engine.NaturalParts.Any(p => p.Id == cmd.Argument)) await BlackFlowSpireNaturalService.Discard(cmd.Argument);
                    else if (engine.ConceptParts.Any(p => p.Id == cmd.Argument)) await BlackFlowSpireConceptService.Discard(cmd.Argument);
                    else await BlackFlowSpirePartService.Discard(cmd.Argument);
                }
                else await BlackFlowSpirePartService.SellBatch(ids);
                break;
            case TeamAction.Cultivate:
                if (!SecretShop.IsCurrent(state) || cmd.Argument <= 0 || cmd.Argument > SecretShop.SeedCount(state)
                    || SecretShop.GetStock(state).PendingHarvest.Count > 0) return false;
                await SecretShop.Cultivate(state, cmd.Argument);
                break;
            case TeamAction.Harvest:
                if (!SecretShop.IsCurrent(state)) return false;
                await SecretShop.AcknowledgeHarvest(state);
                break;
            case TeamAction.LeaveNode:
                ReturnToMap();
                break;
            case TeamAction.ShopPart:
            case TeamAction.ShopCollectible:
            case TeamAction.ShopRefresh:
                var inventory = RunManager.Instance.MerchantSynchronizer.GetInventoryFor(player);
                var stock = ShopInventory.Prepare(inventory);
                stock.ReadSharedStock();
                if (cmd.Action == TeamAction.ShopRefresh)
                {
                    if (!stock.CanRefresh || player.Gold < stock.RefreshGold) return false;
                    var price = stock.RefreshGold;
                    await PlayerCmd.LoseGold(price, player, GoldLossType.Spent);
                    RecordGold(state, -price, player);
                    stock.RefreshStock(true);
                }
                else
                {
                    MegaCrit.Sts2.Core.Entities.Merchant.MerchantEntry? entry = cmd.Action == TeamAction.ShopCollectible
                        ? stock.Collectibles.FirstOrDefault(c => c.Item.Number == cmd.Argument)
                        : stock.Part ?? stock.SecretParts.ElementAtOrDefault(cmd.Argument);
                    if (entry == null || entry is ShopPartEntry part && part.Part.Id != cmd.Key
                        || !await entry.OnTryPurchaseUnsynchronized(inventory)) return false;
                }
                if (cmd.Action == TeamAction.ShopRefresh) await BlackFlowSpirePartService.SaveAndRefresh(state);
                break;
            default: return false;
        }
        return true;
    }
}
