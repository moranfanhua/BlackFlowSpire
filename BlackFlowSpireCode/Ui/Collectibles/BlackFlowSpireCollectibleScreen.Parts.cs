using System.Runtime.CompilerServices;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Runtime;
using BlackFlowSpire.Ui.Shop;
using Godot;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Ui.Collectibles;

internal sealed partial class BlackFlowSpireCollectibleScreen
{
    // Capture only explicit exploration grants. Loading a save, opening the warehouse
    // or accepting a battle reward must not replay the acquisition dialog.
    private static readonly ConditionalWeakTable<RunState, HashSet<int>> PendingParts = new();
    private ShopSaleItem? _part;
    private Queue<ShopSaleItem>? _moreParts;

    internal static void QueueParts(RunState state, int firstId)
    {
        var end = BlackFlowSpireGenerationService.GetEngine(state).NextId;
        if (end <= firstId) return;
        var pending = PendingParts.GetOrCreateValue(state);
        for (var id = firstId; id < end; id++) pending.Add(id);
    }

    internal static void ShowPendingParts(RunState state)
    {
        if (!PendingParts.TryGetValue(state, out var pending) || pending.Count == 0
            || BlackFlowSpireRuntime.IsTraveling || !BlackFlowSpireRuntime.CanContinueRun
            || NModalContainer.Instance is not { OpenModal: null } container) return;
        var parts = new Queue<ShopSaleItem>(ShopSaleItem.Get(state).Where(item => pending.Contains(item.Id)));
        pending.Clear();
        if (!parts.TryDequeue(out var first)) return;
        container.Add(new BlackFlowSpireCollectibleScreen(state)
        {
            Name = "BlackFlowSpireAcquiredParts", _part = first, _moreParts = parts
        }, showBackstop: false);
    }

    private void BindPart(ShopSaleItem item)
    {
        _view.GetNode<Control>("Content/Part").Call("bind_part", item.IconId, item.Category,
            item.Uses, item.MaxUses, item.Loaded);
        _view.GetNode<Label>("Content/Price/Value").Text = item.Appraisal.ToString();
        _name.Text = item.Title;
        _description.Text = item.Description;
        _flavor.Text = LocString.GetIfExists("gameplay_ui", BlackFlowSpireText.Prefix
            + BlackFlowSpireText.PartKey(item.IconId) + ".flavor")?.GetFormattedText() ?? "";
        _copy.ScrollVertical = 0;
    }
}
