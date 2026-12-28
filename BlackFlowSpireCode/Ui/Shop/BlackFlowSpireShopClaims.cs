using BlackFlowSpire.Recruitment;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Multiplayer;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Runtime;
using BlackFlowSpire.Ui.Rewards;
using Godot;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace BlackFlowSpire.Ui.Shop;

// A player's entitlement survives leaving the shop or reconnecting. Present it at the next
// available room UI, outside the native action queue so the potion belt remains usable.
internal partial class BlackFlowSpireShopClaims(RunState state) : Node
{
    private bool _choosing;
    private long? _paused;
    private double _delay;
    public override void _Process(double delta)
    {
        _delay -= delta;
        if (_choosing || _delay > 0) return;
        _delay = 0.25;
        if (!BlackFlowSpireRuntime.CanContinueRun || !ReferenceEquals(BlackFlowSpireRuntime.State, state)
            || BlackFlowSpireRuntime.IsTraveling || TeamSync.IsOnline && !TeamSync.Idle(state) || RunManager.Instance.IsChangingRooms
            || CombatManager.Instance.IsInProgress || NMapScreen.Instance?.IsOpen == true
            || NOverlayStack.Instance is not { ScreenCount: 0 } || NModalContainer.Instance?.OpenModal != null
            || LocalContext.GetMe(state) is not { } player) return;
        if (BlackFlowSpireGenerationService.TeamData(state).ShopTickets.FirstOrDefault(t => t.Player == player.NetId) is { } ticket)
        {
            if (_paused == ticket.Purchase && NMerchantRoom.Instance is { } room && ShopUi.Find(room) is { } shop)
            {
                shop.SetResume(() => _paused = null);
                return;
            }
            TaskHelper.RunSafely(Choose(player, ticket));
        }
    }

    private async Task Choose(Player player, BlackFlowSpireShopTicket ticket)
    {
        _choosing = true;
        try
        {
            int index;
            string? key = null;
            if (ticket.Kind == BlackFlowSpireShopOfferKind.PotionPack)
            {
                var potions = ticket.Options.Select(id => SaveUtil.PotionOrDeprecated(ModelId.Deserialize(id)).ToMutable()).ToList();
                var selected = await BlackFlowSpirePotionPackSelectionScreen.Choose(potions, async p =>
                {
                    if (!player.HasOpenPotionSlots) return BlackFlowSpireText.Get("UI.SHOP.potion_full");
                    return await Submit(ticket, potions.IndexOf(p), null) ? null : BlackFlowSpireText.Get("UI.SHOP.potion_forbidden");
                });
                if (selected != null) return;
                index = -1;
            }
            else if (ticket.Kind is BlackFlowSpireShopOfferKind.RemoveCard or BlackFlowSpireShopOfferKind.UpgradeCard)
            {
                var upgrade = ticket.Kind == BlackFlowSpireShopOfferKind.UpgradeCard;
                var options = player.Deck.Cards.Where(c => upgrade ? c.IsUpgradable : c.IsRemovable).ToList();
                CardModel? selected = null;
                if (options.Count > 0)
                {
                    var prefs = new CardSelectorPrefs(upgrade ? CardSelectorPrefs.UpgradeSelectionPrompt : CardSelectorPrefs.RemoveSelectionPrompt, 1)
                        { Cancelable = true, RequireManualConfirmation = true };
                    if (upgrade) selected = (await NDeckUpgradeSelectScreen.ShowScreen(options, prefs, state).CardsSelected()).FirstOrDefault();
                    else
                    {
                        var picker = NDeckCardSelectScreen.Create(options, prefs);
                        NOverlayStack.Instance!.Push(picker);
                        selected = (await picker.CardsSelected()).FirstOrDefault();
                    }
                }
                index = selected == null ? -1 : player.Deck.Cards.ToList().IndexOf(selected);
                if (selected != null)
                {
                    if (index < 0) return;
                    key = BlackFlowSpireGenerationService.CaptureExpeditionCard(selected).GetRawText();
                }
            }
            else
            {
                var recruit = BlackFlowSpireGenerationService.TeamData(state)
                    .FindRecruitTicket(player.NetId, RecruitSource.Shop, TeamSync.ShopId(ticket.Purchase));
                if (recruit == null) return;
                var choice = await BlackFlowSpireRecruitScreen.Choose(player, recruit);
                if (choice == null)
                {
                    _paused = ticket.Purchase;
                    return;
                }
                index = choice.Stash ? RecruitSelection.StashIndex : choice.Decision == null ? RecruitSelection.SkipIndex : 0;
                await Submit(ticket, index, null, choice.Decision);
                return;
            }
            await Submit(ticket, index, key);
        }
        finally { _choosing = false; }
    }

    private async Task<bool> Submit(BlackFlowSpireShopTicket ticket, int index, string? key, RecruitDecision? decision = null)
    {
        if (!GodotObject.IsInstanceValid(this) || !IsInsideTree() || !BlackFlowSpireRuntime.CanContinueRun
            || !ReferenceEquals(state, BlackFlowSpireRuntime.State) || TeamSync.IsOnline && !RunManager.Instance.NetService.IsConnected) return false;
        if (TeamSync.IsOnline)
            return await TeamSync.Operate(state, TeamAction.ClaimOffer, index, ticket: ticket.Purchase, key: key, recruit: decision);
        if (!await TeamSync.ClaimTicket(state, ticket.Player, ticket.Purchase, index, key, decision)) return false;
        await SaveManager.Instance.SaveRun(null);
        if (NMerchantRoom.Instance is { } room) ShopUi.Find(room)?.RefreshSharedStock();
        return true;
    }
}
