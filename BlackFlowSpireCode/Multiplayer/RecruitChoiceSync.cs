using BlackFlowSpire.Persistence;
using BlackFlowSpire.Recruitment;
using BlackFlowSpire.Ui.Rewards;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Multiplayer;

internal static class RecruitChoiceSync
{
    internal static async Task<RecruitSelection?> Choose(Player player, RecruitTicket ticket, RecruitOffer offer)
    {
        var synchronizer = RunManager.Instance.PlayerChoiceSynchronizer;
        var context = new BlockingPlayerChoiceContext();
        var choiceId = synchronizer.ReserveChoiceId(player);
        await context.SignalPlayerChoiceBegun(player, PlayerChoiceOptions.None);
        try
        {
            List<int> values;
            if (LocalContext.IsMe(player) && RunManager.Instance.NetService.Type != NetGameType.Replay)
            {
                var selection = await BlackFlowSpireRecruitScreen.Choose(player, ticket, offer);
                values = RecruitSelection.Encode(selection);
                synchronizer.SyncLocalChoice(player, choiceId, PlayerChoiceResult.FromIndexes(values));
            }
            else values = (await synchronizer.WaitForRemoteChoice(player, choiceId)).AsIndexes();
            return RecruitSelection.Decode(values, offer.Entries.Select(e => e.Decision));
        }
        finally
        {
            await context.SignalPlayerChoiceEnded();
        }
    }
}
