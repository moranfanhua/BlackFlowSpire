using BlackFlowSpire.Integration.Patches.Combat;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Ui.Common;
using BlackFlowSpire.Ui.Rewards;
using Godot;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace BlackFlowSpire.Ui.Employ;

internal sealed class EmployInventory
{
    private const string IconPath = "res://BlackFlowSpire/Images/Map/Nodes/icon_employ.png";
    private readonly RunState _state;
    private readonly Button _button;
    private long[] _shownIds = [];

    internal EmployInventory(Control canvas, RunState state, Action onOpen)
    {
        _state = state;
        _button = StashedTicketUi.Scene<Button>("StashedTicketInventoryButton");
        _button.Name = "EmployInventoryButton";
        _button.Position = new(1061, 9);
        if (_button.GetNodeOrNull<TextureRect>("Icon") is { } icon
            && ResourceLoader.Load<Texture2D>(IconPath) is { } texture)
            icon.Texture = texture;
        canvas.AddChild(_button);
        _button.Pressed += () =>
        {
            onOpen();
            OpenPreview();
        };
        RefreshText();
    }

    internal void Refresh()
    {
        if (LocalContext.GetMe(_state) is not { } player) return;
        var cards = BlackFlowSpireGenerationService.GetEmployedCards(_state, player.NetId);
        var ids = cards.Select(card => card.Id).ToArray();
        if (_shownIds.SequenceEqual(ids)) return;
        _shownIds = ids;
        RefreshText();
    }

    internal void RefreshText()
    {
        var count = _shownIds.Length;
        var title = BlackFlowSpireText.Get("UI.EMPLOY.inventory");
        StashedTicketUi.Configure(_button, title);
        _button.TooltipText = count > 0 ? title : BlackFlowSpireText.Get("UI.EMPLOY.inventory_empty");
        _button.Disabled = count == 0;
        _button.Modulate = count > 0 ? Colors.White : new Color(0.65f, 0.65f, 0.65f, 0.85f);
        _button.GetNode<Label>("Count").Text = count.ToString();
    }

    private void OpenPreview()
    {
        if (LocalContext.GetMe(_state) is not { } player) return;
        var stored = BlackFlowSpireGenerationService.GetEmployedCards(_state, player.NetId);
        if (stored.Count == 0) return;

        var cards = new List<CardModel>(stored.Count);
        var reserves = 0;
        foreach (var entry in stored.OrderByDescending(entry => entry.Permanent))
        {
            var card = EmployCombatRuntime.LoadCard(_state, player, entry);
            if (card == null) continue;
            SaveManager.Instance.MarkCardAsSeen(card);
            if (entry.Permanent) reserves++;
            cards.Add(card);
        }
        if (cards.Count == 0) return;

        var prompt = ModLocalization.CreateLocString(reserves > 0 ? "UI.EMPLOY.inventory_prompt_reserve" : "UI.EMPLOY.inventory_prompt");
        if (reserves > 0) prompt.Add("Count", reserves);
        var prefs = new CardSelectorPrefs(prompt, minCount: 0, maxCount: 0)
        {
            RequireManualConfirmation = true
        };
        var screen = NSimpleCardSelectScreen.Create(cards, prefs);
        NOverlayStack.Instance?.Push(screen);
    }
}
