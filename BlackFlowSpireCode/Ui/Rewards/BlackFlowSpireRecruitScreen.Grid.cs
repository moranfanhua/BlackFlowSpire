using BlackFlowSpire.Recruitment;
using BlackFlowSpire.Ui.Common;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using static BlackFlowSpire.Ui.Battle.BattleSettlementArt;

namespace BlackFlowSpire.Ui.Rewards;

internal sealed partial class BlackFlowSpireRecruitScreen
{
    private static string Status(RecruitEntry entry) => entry.IsDirectUpgrade && entry.Price.IsTemporaryFree
        ? T("free") + " · " + T("direct")
        : T(entry.IsDirectUpgrade ? "direct" : entry.Price.IsTemporaryFree ? "free" : entry.DeckIndex != null ? "upgrade" : "new");

    private static void Clear(Control parent)
    {
        foreach (var child in parent.GetChildren())
        {
            parent.RemoveChild(child);
            child.QueueFree();
        }
    }

    private static void AddCard(Control holder, CardModel card, float scale)
    {
        var node = NCard.Create(card)!;
        holder.AddChild(node);
        holder.MouseBehaviorRecursive = MouseBehaviorRecursiveEnum.Disabled;
        node.Position = Vector2.Zero;
        node.Scale = Vector2.One * scale;
        node.UpdateVisuals(PileType.None, CardPreviewMode.Normal);
    }

    private bool MatchesFilter(RecruitEntry entry) => _filter switch
    {
        0 => true,
        1 => entry.DeckIndex != null,
        2 => entry.DeckIndex == null && entry.Rarity == CardRarity.Common,
        3 => entry.DeckIndex == null && entry.Rarity == CardRarity.Uncommon,
        _ => entry.DeckIndex == null && entry.Rarity == CardRarity.Rare
    };

    private void BuildGrid()
    {
        var scroll = _canvas.GetNode<ScrollContainer>("Scroll");
        var grid = scroll.GetNode<HBoxContainer>("Cards");
        var focused = GetViewport().GuiGetFocusOwner();
        var previous = _slots.FirstOrDefault(s => s.Button == focused).Entry;
        foreach (var slot in _slots) NHoverTipSet.Remove(slot.Button);
        _slots.Clear();
        Clear(grid);
        scroll.ScrollHorizontal = 0;
        VBoxContainer column = null!;
        foreach (var entry in offer.Entries.Where(MatchesFilter))
        {
            if (_slots.Count % Rows == 0)
            {
                column = new VBoxContainer();
                column.AddThemeConstantOverride("separation", 0);
                grid.AddChild(column);
            }
            var button = Scene<Button>("Slot");
            column.AddChild(button);
            _slots.Add((button, entry));
            BindSlot(button, entry);
        }
        _empty.Visible = _slots.Count == 0;
        for (int i = 0; i < _slots.Count; i++)
        {
            var button = _slots[i].Button;
            button.FocusNeighborLeft = i >= Rows ? _slots[i - Rows].Button.GetPath() : _back.GetPath();
            button.FocusNeighborRight = i + Rows < _slots.Count ? _slots[i + Rows].Button.GetPath() : button.GetPath();
            button.FocusNeighborTop = (i % Rows != 0 ? _slots[i - 1].Button : _filterButton).GetPath();
            button.FocusNeighborBottom = (i % Rows < Rows - 1 && i + 1 < _slots.Count ? _slots[i + 1].Button : _confirm).GetPath();
        }
        if (_slots.FirstOrDefault(s => s.Entry == (previous ?? _selected)).Button is { } selected)
            Callable.From(() =>
            {
                if (!IsInstanceValid(selected) || !selected.IsInsideTree() || _menu.Visible || _stashDialog != null) return;
                if (previous != null) selected.GrabFocus();
                scroll.EnsureControlVisible(selected);
            }).CallDeferred();
        _filterButton.FocusNeighborBottom = (_slots.FirstOrDefault().Button ?? _back).GetPath();
    }

    private void ScrollWheel(InputEvent input)
    {
        if (input is not InputEventMouseButton { Pressed: true } mouse
            || mouse.ButtonIndex is not (MouseButton.WheelDown or MouseButton.WheelUp)) return;
        _canvas.GetNode<ScrollContainer>("Scroll").ScrollHorizontal += mouse.ButtonIndex == MouseButton.WheelDown ? 195 : -195;
        AcceptEvent();
    }

    private void BindSlot(Button button, RecruitEntry entry)
    {
        Style(button);
        button.AddThemeStyleboxOverride("hover", new StyleBoxEmpty());
        button.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        var back = button.GetNode<Control>("Back");
        void Highlight() => back.SelfModulate = button.IsHovered() || button.HasFocus()
            ? new Color(1.45f, 1.45f, 1.45f) : Colors.White;
        button.FocusEntered += Highlight;
        button.FocusExited += Highlight;
        button.MouseEntered += Highlight;
        button.MouseExited += Highlight;
        // common_char_obj/rarity_img uses zero-based indices from rglk_rarity_hub.
        int rarity = entry.Rarity switch
        {
            CardRarity.Rare => 5,
            CardRarity.Uncommon => 4,
            CardRarity.Common => 3,
            _ => 2
        };
        button.GetNode<TextureRect>("Rarity").Texture = ResourceLoader.Load<Texture2D>(
            $"res://BlackFlowSpire/Images/Ui/Recruit/rarity_{rarity}.png");
        button.GetNode<Control>("Selection").Visible = _selected == entry;
        button.GetNode<Control>("Direct").Visible = entry.IsDirectUpgrade;
        button.GetNode<Control>("Temporary").Visible = entry.Price.IsTemporaryFree && !entry.IsDirectUpgrade;
        var model = entry.DeckIndex != null ? entry.Card : entry.Preview;
        button.GetNode<TextureRect>("Portrait").Texture = model.Portrait;
        bool affordable = PlayerHope.Balance >= entry.Price.HopeCost;
        button.GetNode<Control>("Mask").Visible = !affordable;
        var status = Status(entry);
        if (entry.IsDirectUpgrade || entry.Price.IsTemporaryFree)
        {
            Label(button, status, 139, -2, 73, 24, status.Length > 9 ? 10 : 13, alignment: HorizontalAlignment.Center);
        }
        Label(button, T(entry.DeckIndex != null ? "upgrade" : "new"), 187, 50, 113, 28, 16,
            !affordable ? new Color("969696") : entry.DeckIndex != null ? Hope : Colors.White, HorizontalAlignment.Center);
        Label(button, entry.Price.HopeCost.ToString(), 237, 73, 48, 24, 17,
            affordable ? Colors.White : UnaffordableCost, HorizontalAlignment.Center);
        Label(button, model.Title, 220, 99, 127, 26, model.Title.Length > 10 ? 14 : 17,
            Colors.White);
        if (entry.IsDirectUpgrade || entry.DeckIndex != null) AddEffect(button, entry.IsDirectUpgrade);
        button.AccessibilityName = $"{model.Title} · {entry.Rarity.ToLocString().GetFormattedText()} · {status} · {T("hope")} {entry.Price.HopeCost}";
        button.Pressed += () =>
        {
            _canvas.GetNode<ScrollContainer>("Scroll").EnsureControlVisible(button);
            var selection = button.GetNode<Control>("Selection");
            selection.Modulate = new Color(1, 1, 1, 0.4f);
            selection.CreateTween().TweenProperty(selection, "modulate:a", 1f, 0.14);
            _selected = _selected == entry ? null : entry;
            _before = false;
            _skipping = false;
            foreach (var slot in _slots) slot.Button.GetNode<Control>("Selection").Visible = slot.Entry == _selected;
            UpdatePreview();
        };
        button.MouseEntered += () =>
        {
            if (model.HoverTips.Any())
                NHoverTipSet.CreateAndShow(button, model.HoverTips)?.SetAlignment(button, HoverTip.GetHoverTipAlignment(button));
        };
        button.MouseExited += () => NHoverTipSet.Remove(button);
        button.GuiInput += input =>
        {
            if (input is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: false })
            {
                button.AcceptEvent();
                NHoverTipSet.Remove(button);
                NGame.Instance?.GetInspectCardScreen().Open([model], 0);
            }
        };
    }

    private static void AddEffect(Button button, bool direct)
    {
        var fx = Scene<Control>("UpgradeFx");
        button.AddChild(fx);
        var icon = fx.GetNode<TextureRect>("Icon");
        var glow = fx.GetNode<TextureRect>("Glow");
        var additive = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
        glow.Material = additive;
        icon.Modulate = Hope;
        var clip = PresentationClip.Load("recruit", direct ? "loop_ascend_finish" : "loop_ascend_ready");
        string[] paths = ["root_point/1", "root_point/4", "root_point/5", "root_point/6",
            "root_point2/1", "root_point2/2", "root_point2/3", "root_point2/6"];
        var particles = direct ? paths.Select(path =>
        {
            var dot = new TextureRect
            {
                Material = additive,
                Texture = ResourceLoader.Load<Texture2D>("res://BlackFlowSpire/Images/Ui/Recruit/img_uifx_basicmask_07.png"),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Size = new(8, 8), MouseFilter = MouseFilterEnum.Ignore
            };
            fx.AddChild(dot);
            return (path, dot);
        }).ToArray() : [];
        clip.Play(fx, time =>
        {
            foreach (var (path, dot) in particles)
            {
                dot.Position = new(29 + clip.Sample(path, "m_AnchoredPosition.x", time),
                    66 - clip.Sample(path, "m_AnchoredPosition.y", time));
                dot.Modulate = new Color(Hope, clip.Sample(path, "m_Alpha", time));
            }
            var alpha = direct ? clip.Sample("root_point2/1", "m_Alpha", time) : clip.Sample("glow_1", "m_Color.a", time);
            glow.Modulate = new Color("ff9b32", alpha * 0.65f);
            if (!direct) icon.Modulate = new Color(Hope, clip.Sample("icon", "m_Color.a", time));
        }).SetLoops();
    }
}
