using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Runtime;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using STS2RitsuLib.Networking.ManagedActions;

namespace BlackFlowSpire.Integration;

internal static partial class BlackFlowSpireTeam
{
    private sealed record ExpeditionPickMessage(int Act, int Node, BlackFlowSpireExpeditionSelection Selection);

    private static readonly RitsuLibManagedNetActionDescriptor<ExpeditionPickMessage> ExpeditionPick = new(
        Entry.ModId, "BlackFlowSpire-expedition-pick/v1", Encode, Decode<ExpeditionPickMessage>, OnExpeditionPick, GameActionType.NonCombat);

    internal static void SubmitExpeditionPick(int act, int node, BlackFlowSpireExpeditionSelection pick) =>
        RitsuLibManagedNetActions.Request(RunManager.Instance, ExpeditionPick, new ExpeditionPickMessage(act, node, pick));

    private static async Task OnExpeditionPick(RitsuLibManagedNetActionContext<ExpeditionPickMessage> context)
    {
        if (!IsHost || !BlackFlowSpireRuntime.CanContinueRun || BlackFlowSpireRuntime.State is not { CurrentRoom: MapRoom } state) return;
        var msg = context.Message;
        if (!BlackFlowSpireGenerationService.RecordExpeditionChoice(state, context.Player, msg.Act, msg.Node, msg.Selection)) return;
        Publish(state);
        await SaveManager.Instance.SaveRun(null);
    }

    internal static void ConfirmExpeditionIfReady(RunState state)
    {
        if (IsHost && BlackFlowSpireGenerationService.ExpeditionReady(state))
            QueueAutomatic(state, BlackFlowSpireTeamAction.Expedition, BlackFlowSpireExpeditionRules.ConfirmParty);
    }
}
