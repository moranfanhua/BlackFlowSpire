using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Multiplayer;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.RecruitSets;
using BlackFlowSpire.Runtime;
using BlackFlowSpire.Shop;
using BlackFlowSpire.Ui.Rewards;
using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using Rows = Godot.Collections.Array<Godot.Collections.Dictionary>;
using Row = Godot.Collections.Dictionary;

namespace BlackFlowSpire.Ui.Map;

internal sealed class InitialRecruitPage(NMapScreen screen, RunState state, Player player, Control root)
{
    private const string PageKey = "bfs_recruit_page";
    private Control? _focus;
    private bool _busy;
    private InitialRecruitment Entry => BlackFlowSpireGenerationService.TeamData(state).InitialRecruits[player.NetId];
    private static string Text(string key) => BlackFlowSpireText.Get("RECRUIT_SET." + key);
    private bool Active => ReferenceEquals(state, BlackFlowSpireRuntime.State) && BlackFlowSpireRuntime.CanContinueRun
        && GodotObject.IsInstanceValid(root) && root.IsInsideTree() && !root.IsQueuedForDeletion() && screen.IsOpen;

    internal static Control? Show(NMapScreen screen, RunState state, string inspectionMeta)
    {
        if (LocalContext.GetMe(state) is not { } player) return null;
        var entry = BlackFlowSpireGenerationService.TeamData(state).InitialRecruits[player.NetId];
        // Opening a voucher and other players' actions must preserve the local overlay.
        var key = $"{player.NetId}/{entry.SetId}/{string.Join(',', entry.Tickets.Select(t => t.Id))}";
        var animate = true;
        if (screen.GetNodeOrNull<Control>("BlackFlowSpireMap") is { } old)
        {
            if (old.HasMeta(PageKey) && old.GetMeta(PageKey).AsString() == key)
            {
                old.Show();
                var focus = old.GetViewport().GuiGetFocusOwner();
                return focus != null && (focus == old || old.IsAncestorOf(focus)) ? focus
                    : old.HasMeta("initial_focus") ? old.GetMeta("initial_focus").AsGodotObject() as Control : null;
            }
            animate = !old.HasMeta(PageKey) || old.GetMeta(PageKey).AsString().EndsWith("/0/");
            screen.RemoveChild(old);
            old.QueueFree();
        }
        var root = ResourceLoader.Load<PackedScene>(InitialBandSelection.Scene).Instantiate<Control>();
        root.SetMeta(inspectionMeta, false);
        root.SetMeta(PageKey, key);
        screen.AddChild(root);
        var page = new InitialRecruitPage(screen, state, player, root);
        root.Connect("confirmed", Callable.From<int>(id => TaskHelper.RunSafely(page.Confirm(id))));
        page._focus = entry.SetId == 0 ? page.Sets() : page.Tickets(animate);
        if (page._focus != null)
        {
            root.SetMeta("initial_focus", page._focus);
            page._focus.GrabFocus();
        }
        return page._focus;
    }

    private Control Sets()
    {
        var rows = new Rows();
        foreach (var set in RecruitSetRegistry.All.Values)
            rows.Add(new Row
            {
                ["id"] = set.Id, ["icon"] = set.Id, ["name"] = Text(set.Id.ToString()),
                ["description"] = set.Random ? Text("random") : string.Join(" · ", set.Tickets.Select(k => Text(k + ".short")))
            });
        root.Call("setup", rows, Text("choose"), BlackFlowSpireText.Get("SQUAD.confirm"), true);
        root.Call("set_operator", true);
        return root;
    }

    private Control? Tickets(bool animate)
    {
        var entry = Entry;
        var rows = new Rows();
        var previews = new Dictionary<int, CardModel>();
        for (var id = 1; !entry.Finished && id <= 3; id++)
        {
            if (entry.Recruited.TryGetValue(id, out var saved))
            {
                var card = CardModel.FromSerializable(StashedTicketService.ReadCard(saved));
                card.Owner = player;
                previews.Add(id, card);
                rows.Add(new Row { ["taken"] = card.Title });
                continue;
            }
            var ticket = entry.Tickets.Single(t => t.Id == id);
            var temporary = id == entry.TemporaryId;
            var icon = ticket.Kind switch
            {
                BlackFlowSpireShopOfferKind.AttackPack => "warrior",
                BlackFlowSpireShopOfferKind.SkillPack => "tank",
                BlackFlowSpireShopOfferKind.PowerPack => "support",
                _ => "all"
            };
            rows.Add(new Row
            {
                ["icon"] = icon, ["name"] = Text(ticket.Kind.ToString()), ["temporary"] = temporary,
                ["description"] = temporary ? Text("temporary") : BlackFlowSpireText.Get(ShopCardPack.TextKey(ticket.Kind) + ".description"),
                ["hint"] = Text(ticket.OpenedOption == null ? "recruit" : "resume")
            });
        }
        var focus = root.Call("setup_tickets", rows, Text("title"), Text("skip"), Text("confirm"),
            entry.Finished ? Text("wait") : "", animate).AsGodotObject() as Control;
        foreach (var (id, card) in previews)
        {
            var node = NCard.Create(card)!;
            root.GetNode<Control>($"InitialBandSelection/Content/Slot{id}").AddChild(node);
            node.Position = new(136.5f, 186);
            node.Scale = Vector2.One * 0.68f;
            node.UpdateVisuals(PileType.None, CardPreviewMode.Normal);
        }
        return focus;
    }

    private async Task<bool> Submit(TeamAction action, int value, long id = 0)
    {
        if (!Active) return false;
        if (TeamSync.IsOnline) return await TeamSync.Operate(state, action, value, ticket: id);
        if (!await InitialRecruitService.Apply(state, player.NetId, action, value, id)) return false;
        await SaveManager.Instance.SaveRun(null);
        if (Active) BlackFlowSpireMapUi.Show(screen, state, false);
        return true;
    }

    private async Task Confirm(int id)
    {
        if (!Active || _busy) return;
        _busy = true;
        var selecting = Entry.SetId == 0;
        var resume = true;
        try
        {
            if (selecting || id == 0)
            {
                resume = !await Submit(selecting ? TeamAction.SelectRecruitSet : TeamAction.SkipInitial, id);
                return;
            }
            if (Entry.Tickets.Find(t => t.Id == id) is not { } ticket) return;
            _focus = root.GetNode<Control>($"InitialBandSelection/Content/Slot{id}/Hotspot");
            if (ticket.OpenedOption == null)
            {
                var options = ShopCardPack.CreateBattleOptions(player, ticket.Kind, ticket.RoomType);
                var pool = ShopCardPack.GetPossibleCards(player, options).ToArray();
                if (pool.Length == 0) return;
                var option = await BlackFlowSpireCardPackRarityScreen.Choose(player, ShopCardPack.TextKey(ticket.Kind),
                    StashedTicketService.Quote(state, ticket, Entry.TemporaryId == id),
                    pool.Select(c => c.Rarity).ToHashSet(), null, pool[0], embeddedIn: root);
                if (option == null || !await Submit(TeamAction.OpenInitial, option.Value, id)) return;
                // The host can acknowledge the request before the guest receives the final snapshot.
                var until = Time.GetTicksMsec() + 5000;
                while (Active && TeamSync.IsGuest && Entry.Tickets.Find(t => t.Id == id)?.OpenedOption == null
                    && Time.GetTicksMsec() < until)
                    await root.ToSignal(root.GetTree(), SceneTree.SignalName.ProcessFrame);
                if (!Active || Entry.Tickets.Find(t => t.Id == id) is not { OpenedOption: not null } opened) return;
                ticket = opened;
                root.GetNode<Label>($"InitialBandSelection/Content/Slot{id}/Hint").Text = Text("resume");
            }
            ShowPicker(ticket);
            resume = false;
        }
        finally
        {
            _busy = false;
            if (resume && Active)
            {
                if (selecting) root.Call("reset_selection");
                else Resume();
            }
        }
    }

    private void Resume()
    {
        root.Call("resume_tickets");
        _focus?.GrabFocus();
    }

    private void ShowPicker(BlackFlowSpireStashedTicket ticket)
    {
        var layer = new Control { Name = "Picker", Size = StashedTicketUi.CanvasSize };
        root.GetNode<Control>("InitialBandSelection").AddChild(layer);
        layer.Position = new(-640, 0);
        StashedTicketUi.PopulatePicker(layer, state, player, ticket, Redeem, Close);
        layer.GuiInput += input =>
        {
            if (!input.IsActionPressed(MegaInput.cancel) && !input.IsActionPressed(MegaInput.back)) return;
            layer.AcceptEvent();
            Close();
        };

        void Close()
        {
            if (_busy || !Active) return;
            layer.Hide();
            layer.QueueFree();
            Resume();
        }

        async Task Redeem(long id, int choice)
        {
            if (_busy || !Active || !layer.IsVisibleInTree()) return;
            _busy = true;
            try { await Submit(TeamAction.RedeemInitial, choice, id); }
            finally { _busy = false; }
        }
    }
}
