using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Shop;
using BlackFlowSpire.Topia;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Ui.Common;
using BlackFlowSpire.Ui.Hud;
using Godot;

namespace BlackFlowSpire.Ui.Map;

// Layout, textures and typography belong to BlackFlowSpireNodeDetails.tscn.
// This adapter only binds live data and behavior to the named scene controls.
internal sealed class NodeDetailsPanel
{
    private readonly Func<string, float, Control> _glyph;
    private readonly Control _icon;
    private readonly Label _title;
    private readonly int _titleFontSize;
    private readonly Label _type;
    private readonly Label _status;
    private readonly Label _description;
    private readonly Label _rules;
    private readonly BlackFlowSpireExplorationProgress _progress;
    private readonly BlackFlowSpireEngineInventory _engine;
    private readonly Node2D _walkEffects;
    private readonly Node2D _moveEffects;
    private readonly Sprite2D _moveCore;
    private readonly Node2D _huntEffects;
    private readonly ShaderMaterial[] _effectMaterials;
    private readonly TextureRect _enemyImage;
    private readonly Control _topiaOverlay;
    private int? _displayedNode;

    public Control Root { get; }
    public Button MoveButton { get; }
    public Button EnemyIntelButton { get; }

    public NodeDetailsPanel(Control parent, BlackFlowSpireExplorationProgress progress, BlackFlowSpireEngineInventory engine,
        Func<string, float, Control> glyph, Action move, Action enemyIntel)
    {
        _progress = progress;
        _engine = engine;
        _glyph = glyph;
        Root = ResourceLoader.Load<PackedScene>("res://BlackFlowSpire/Scenes/Map/BlackFlowSpireNodeDetails.tscn").Instantiate<Control>();
        parent.AddChild(Root);
        ModLocalization.BindStaticText(Root);
        var canvas = Root.GetNode<Control>("Canvas");
        HuntUi.Bind(canvas);
        _topiaOverlay = TopiaUi.CreateNodeDetailsOverlay(canvas);
        Root.Hide();
        _icon = Root.GetNode<Control>("%NodeIcon");
        _icon.GetNode<Control>("EditorPreview").Hide();
        _title = Root.GetNode<Label>("%NodeTitle");
        _titleFontSize = _title.GetThemeFontSize("font_size");
        _type = Root.GetNode<Label>("%NodeType");
        _status = Root.GetNode<Label>("%NodeStatus");
        _description = Root.GetNode<Label>("%NodeDescription");
        _rules = Root.GetNode<Label>("%NodeRules");
        MoveButton = Root.GetNode<Button>("%MoveToSelectedNode");
        _moveEffects = MoveButton.GetNode<Node2D>("Effects");
        _walkEffects = MoveButton.GetNode<Node2D>("WalkEffects");
        _moveCore = _walkEffects.GetNode<Sprite2D>("Core");
        _huntEffects = MoveButton.GetNode<Node2D>("HuntEffects");
        _effectMaterials = _walkEffects.GetChildren().Concat(_moveEffects.GetChildren()).Concat(_huntEffects.GetChildren()).OfType<CanvasItem>()
            .Select(item => item.Material).OfType<ShaderMaterial>().ToArray();
        EnemyIntelButton = Root.GetNode<Button>("%EnemyIntelligence");
        _enemyImage = EnemyIntelButton.GetNode<TextureRect>("Image");
        EnemyIntelButton.Pressed += enemyIntel;
        MoveButton.Pressed += move;
        MoveButton.MouseEntered += () => { if (!MoveButton.Disabled) SetEffectTint(new Color(1.15f, 1.15f, 1.15f)); };
        MoveButton.MouseExited += () => SetEffectTint(Colors.White);
    }

    private void SetEffectTint(Color color) => _walkEffects.Modulate = _moveEffects.Modulate = _huntEffects.Modulate = color;

    public void Show(BlackFlowSpireNodeInfo info, BlackFlowSpireMap? map = null, int? nodeId = null)
    {
        foreach (var child in _icon.GetChildren().Where(child => child.Name != "EditorPreview"))
        {
            _icon.RemoveChild(child);
            child.QueueFree();
        }
        var size = Math.Min(_icon.Size.X, _icon.Size.Y);
        var glyph = _glyph(info.View.IconKey, size);
        glyph.Position = (_icon.Size - glyph.Size) / 2;
        _icon.AddChild(glyph);
        _title.Text = info.View.Title;
        var titleWidth = _title.GetThemeFont("font").GetStringSize(_title.Text, fontSize: _titleFontSize).X;
        var fontScale = Math.Min(1f, _title.Size.X / Math.Max(1f, titleWidth));
        _title.AddThemeFontSizeOverride("font_size", Math.Max(1, (int)Math.Floor(_titleFontSize * fontScale)));
        _title.Visible = !string.IsNullOrWhiteSpace(info.View.Title);
        _type.Text = info.View.Type;
        _type.Visible = !string.IsNullOrWhiteSpace(info.View.Type);
        _status.Text = info.Status;
        _description.Text = info.Description;
        _description.Visible = !string.IsNullOrWhiteSpace(info.Description);
        BindHints(info, map, nodeId);
        _rules.Text = info.RulesText;
        _rules.Visible = !string.IsNullOrWhiteSpace(info.RulesText);
        var visual = BlackFlowSpireNodeVisuals.Get(info.View.IconKey);
        Root.Call("set_visual_theme", visual.Theme, _description.Visible);
        // Drive and hunted variants keep their own native core. Only walking
        // changes with the target's visible theme; never inspect hidden content.
        var usingPart = info.MovementName != null;
        var core = info.View.IsMasked ? "grey" : visual.WalkCoreTexture;
        _moveCore.Texture = ResourceLoader.Load<Texture2D>($"res://BlackFlowSpire/Images/Map/Movement/{core}.png");
        EnemyIntelButton.Visible = info.HasEnemyIntel;
        EnemyIntelButton.Disabled = !info.CanViewEnemyIntel;
        _enemyImage.Modulate = info.CanViewEnemyIntel ? Colors.White : new Color(0.6f, 0.6f, 0.6f);
        MoveButton.Visible = !info.IsCurrent;
        var cost = info.Route?.ActionPointCost ?? 0;
        var amount = info.CanMove || info.InsufficientActionPoints
            ? BlackFlowSpireText.Get("UI.COST.amount", ("Amount", cost)) : "";
        MoveButton.Call("bind_move", info.CanMove, info.InsufficientActionPoints, usingPart, info.WarnsOfHunt, cost, amount);
        SetEffectTint(Colors.White);
        foreach (var material in _effectMaterials) material.SetShaderParameter("animate", info.CanMove);
        if (map != null && nodeId.HasValue) TopiaUi.BindNodeDetailsOverlay(_topiaOverlay, map, nodeId.Value);
        else _topiaOverlay.Call("hide_weather");
        var playEntry = !Root.Visible || nodeId != _displayedNode;
        _displayedNode = nodeId;
        Root.Show();
        if (playEntry)
        {
            Root.GetNode<ScrollContainer>("Canvas/DetailsScroll").ScrollVertical = 0;
            Root.Call("play_node_details");
        }
    }

    private void BindHints(BlackFlowSpireNodeInfo info, BlackFlowSpireMap? map, int? id)
    {
        var hint = Root.GetNode<TextureRect>("Canvas/DetailsScroll/Body/Hint");
        hint.Hide();
        void Set(string path, string text)
        {
            var label = Root.GetNode<Label>("%" + path);
            label.Text = text;
            label.Visible = text.Length > 0;
        }
        Set("PanelSituation", "");
        Set("ShopPreview", "");
        Set("PanelPassive", "");
        Set("PanelBuoy", "");
        if (info.View.IsMasked || map == null || id == null) return;
        var node = map.GetNode(id.Value);
        var key = info.View.IconKey;
        if (key == "BATTLE_ELITE") Set("PanelSituation", info.View.Type);
        if (key == "BATTLE_SAVAGE_BUOY")
            Set("PanelBuoy", BlackFlowSpireNodePresentation.GetMapMarker(node, null, map).Type);
        if (_engine.LoadedPart != null && info.Route != null && key != "BATTLE_SAVAGE_BUOY")
        {
            var names = _engine.ConceptParts.Where(part => part.RemainingActivations != 0)
                .Select(part => BlackFlowSpirePartRegistry.Get(part.Kind))
                .Where(part => BlackFlowSpireConceptRules.MatchesArrival(part, node))
                .Select(part => BlackFlowSpireText.Get(BlackFlowSpireText.PartKey(part.IconId) + ".name")).ToArray();
            if (names.Length > 0) Set("PanelPassive", BlackFlowSpireText.Get("UI.HINT.passive") + "  " + string.Join(" · ", names));
        }
        var art = key switch
        {
            "DOOR" => "portal",
            "BATTLE_BOSS" when map.ActIndex < BlackFlowSpireFloorPlan.Floors.Count - 1 => "battle_mid_boss",
            "LIGHT" or "FINAL" or "EVACUATE" or "BATTLE_SAVAGE" or "BATTLE_SAVAGE_BUOY"
                or "BATTLE_SHOP" or "SCRAP_SHOP" => key.ToLowerInvariant(),
            _ => null
        };
        if (art == null) return;
        var caption = key;
        if (key is "BATTLE_SHOP" or "SCRAP_SHOP")
        {
            var goods = node.Visited ? Goods(map, node.Id, key == "SCRAP_SHOP").ToArray() : [];
            caption = !node.Visited ? "unvisited" : goods.Length == 0 ? "empty" : "stock";
            if (goods.Length > 0)
            {
                art += "_preview";
                Set("ShopPreview", string.Join(" · ", goods));
            }
        }
        hint.Texture = ResourceLoader.Load<Texture2D>($"res://BlackFlowSpire/Images/Map/Details/Hints/bg_hint_{art}.png");
        hint.GetNode<Label>("Text").Text = BlackFlowSpireText.Get("UI.HINT." + caption);
        hint.Show();
    }

    // A preview must never create stock or reroll a shop.
    private IEnumerable<string> Goods(BlackFlowSpireMap map, int id, bool secret)
    {
        if (secret)
        {
            if (_progress.SecretShops.TryGetValue(id, out var shop))
                foreach (var item in shop.Goods.Take(BlackFlowSpireTopiaRules.ShopSlotCount(map, id, shop.Goods.Count)).Where(item => !item.Purchased))
                    yield return BlackFlowSpireText.Get(BlackFlowSpireText.PartKey(item.PartId) + ".name");
            yield break;
        }
        var part = _progress.ShopParts.GetValueOrDefault(id);
        var offers = _progress.ShopOffers.GetValueOrDefault(id) ?? [];
        var relics = _progress.ShopCollectibles.GetValueOrDefault(id) ?? [];
        var partSlots = part == null ? 0 : 1;
        var slots = BlackFlowSpireTopiaRules.ShopSlotCount(map, id, partSlots + offers.Count + relics.Count) - partSlots;
        if (part is { Purchased: false })
            yield return BlackFlowSpireText.Get(BlackFlowSpireText.PartKey(part.PartId) + ".name");
        foreach (var offer in offers.Take(slots).Where(o => !o.Purchased))
            yield return BlackFlowSpireText.Get(ShopOfferEntry.KeyFor(offer.Kind) + ".title");
        foreach (var relic in relics.Take(slots - offers.Count))
            if (!relic.Purchased && !_engine.Collectibles.Has(relic.Number)
                && BlackFlowSpireCollectibleCatalog.Find(relic.Number) is { } item)
                yield return item.Title;
    }
}
