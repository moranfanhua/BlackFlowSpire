using BlackFlowSpire.Recruitment;
using BlackFlowSpire.Ui.Common;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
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
        foreach (var entry in offer.Entries)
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
            button.FocusNeighborTop = (i % Rows != 0 ? _slots[i - 1].Button : _stash ?? _back).GetPath();
            button.FocusNeighborBottom = (i % Rows < Rows - 1 && i + 1 < _slots.Count ? _slots[i + 1].Button : _confirm).GetPath();
        }
        if (_slots.FirstOrDefault(s => s.Entry == (previous ?? _selected)).Button is { } selected)
            Callable.From(() =>
            {
                if (!IsInstanceValid(selected) || !selected.IsInsideTree() || _stashDialog != null) return;
                if (previous != null) selected.GrabFocus();
                scroll.EnsureControlVisible(selected);
            }).CallDeferred();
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
        // Directional focus stays behind the card. Only a committed selection covers it.
        var outline = button.GetNode<TextureRect>("Selection");
        var focus = new StyleBoxTexture { Texture = outline.Texture };
        focus.SetExpandMargin(Side.Left, -outline.Position.X);
        focus.SetExpandMargin(Side.Top, -outline.Position.Y);
        focus.SetExpandMargin(Side.Right, outline.Position.X + outline.Size.X - button.Size.X);
        focus.SetExpandMargin(Side.Bottom, outline.Position.Y + outline.Size.Y - button.Size.Y);
        var empty = new StyleBoxEmpty();
        button.AddThemeStyleboxOverride("focus", empty);
        button.FocusEntered += () => button.AddThemeStyleboxOverride("focus",
            NControllerManager.Instance?.IsUsingDirectionalNavigation == true ? focus : empty);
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
        outline.Visible = _selected == entry;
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
        outline.MoveToFront();
        button.AccessibilityName = $"{model.Title} · {entry.Rarity.ToLocString().GetFormattedText()} · {status} · {T("hope")} {entry.Price.HopeCost}";
        button.Pressed += () =>
        {
            _canvas.GetNode<ScrollContainer>("Scroll").EnsureControlVisible(button);
            if (_selected != entry && PlayerHope.Balance < entry.Price.HopeCost)
            {
                STS2RitsuLib.Ui.Toast.RitsuToastService.Show(new(T("insufficientHope")));
                return;
            }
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
        // char_common_upgrade_view chooses exactly one of the two animation groups.
        var group = fx.GetNode<Control>(direct ? "group_finish" : "group_ready");
        group.Show();
        if (direct) PlayFinishedUpgrade(group);
        else PlayReadyUpgrade(group);
    }

    private static void PlayReadyUpgrade(Control group)
    {
        var clip = PresentationClip.Load("recruit", "loop_ascend_ready");
        var global = group.GetNode<TextureRect>("glow_global");
        var vertical = group.GetNode<TextureRect>("glow_1");
        var halo = group.GetNode<TextureRect>("glow_2");
        var icon = group.GetNode<TextureRect>("icon");
        var iconGlow = group.GetNode<TextureRect>("icon_glow");
        clip.Play(group, time =>
        {
            float Sample(string path, string key) => clip.Sample(path, key, time);
            Vector2 ScaleAt(string path) => new(Sample(path, "m_LocalScale.x"), Sample(path, "m_LocalScale.y"));
            global.Scale = ScaleAt("glow_global");
            vertical.Scale = ScaleAt("glow_1");
            global.SelfModulate = new Color(global.SelfModulate, Sample("glow_global", "m_Color.a"));
            vertical.SelfModulate = new Color(vertical.SelfModulate, Sample("glow_1", "m_Color.a"));
            halo.Modulate = new Color(Colors.White, Sample("glow_2", "m_Alpha"));
            icon.SelfModulate = new Color(Colors.White, Sample("icon", "m_Color.a"));
            iconGlow.SelfModulate = new Color(Sample("icon_glow", "m_Color.r"), Sample("icon_glow", "m_Color.g"),
                Sample("icon_glow", "m_Color.b"), Sample("icon_glow", "m_Color.a"));
        }).SetLoops();
    }

    private static void PlayFinishedUpgrade(Control group)
    {
        var clip = PresentationClip.Load("recruit", "loop_ascend_finish");
        var particles = new[] { "root_point", "root_point2" }
            .SelectMany(root => group.GetNode<Control>(root).GetChildren().OfType<TextureRect>()
                .Select(dot => (Path: $"{root}/{dot.Name}", Dot: dot, Origin: (dot.GetParent<Control>().Size - dot.Size) / 2)))
            .ToArray();
        clip.Play(group, time =>
        {
            foreach (var (path, dot, origin) in particles)
            {
                dot.Position = origin + new Vector2(clip.Sample(path, "m_AnchoredPosition.x", time),
                    -clip.Sample(path, "m_AnchoredPosition.y", time));
                dot.Modulate = new Color(Colors.White, clip.Sample(path, "m_Alpha", time));
            }
        }).SetLoops();
    }
}
