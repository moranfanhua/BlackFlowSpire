using System.Runtime.CompilerServices;
using BlackFlowSpire.Audio;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Ui.Common;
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

    private void PlayPartDialog(bool next)
    {
        if (!next)
        {
            // popup_common_back shares all 73 background tracks with the relic dialog.
            var backdrop = PresentationClip.Load("relic", "popup_gain_relic");
            backdrop.Play(_view, BindBackdrop(backdrop), ignoreTimeScale: true);
        }

        if (ResourceLoader.Exists("res://BlackFlowSpire/Audio/g_ui_popup_rl6.wav"))
            UiSound.Play(_view, "g_ui_popup_rl6");

        var content = _view.GetNode<Control>("Content");
        var certain = _close.GetNode<Control>("Certain");
        var more = _close.GetNode<Control>("Next");
        more.Visible = _moreParts?.Count > 0;
        certain.Visible = !more.Visible;
        _readyToClose = false;

        // entry_gain_item and next_gain_item share the same 30 fps motion.
        void Sample(float frame)
        {
            var fade = Mathf.SmoothStep(0, 1, (frame - 5) / 20);
            var rise = frame < 11
                ? Mathf.BezierInterpolate(-32, -8.2f, 5.024f, 8.513f, Mathf.Clamp((frame - 5) / 6, 0, 1))
                : Mathf.BezierInterpolate(8.513f, 16.654f, 20, 20, (frame - 11) / 14);
            var scale = frame < 10
                ? Mathf.BezierInterpolate(0, 0, 0.73333f, 0.8f, Mathf.Clamp((frame - 5) / 5, 0, 1))
                : Mathf.BezierInterpolate(0.8f, 1, 1, 1, (frame - 10) / 15);
            content.Position = new(340, 210 - rise);
            content.Modulate = certain.Modulate = more.Modulate = new(Colors.White, fade);
            certain.Scale = Vector2.One * scale;
        }

        Sample(0);
        _entry = _view.CreateTween().SetIgnoreTimeScale();
        _entry.TweenMethod(Callable.From<float>(Sample), 0f, 25f, 25.0 / 30);
        _entry.Finished += () => _readyToClose = true;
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
