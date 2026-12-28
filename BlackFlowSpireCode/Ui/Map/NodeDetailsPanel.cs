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
    private readonly Label _actionPoints;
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

    public NodeDetailsPanel(Control parent, Func<string, float, Control> glyph, Action move, Action enemyIntel)
    {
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
        _actionPoints = Root.GetNode<Control>("%ActionPointsWidget").GetNode<Label>("%ActionPointsValue");
        MoveButton = Root.GetNode<Button>("%MoveToSelectedNode");
        Root.GetNode<Control>("%ActionPointsWidget").Hide();
        _moveEffects = MoveButton.GetNode<Node2D>("Effects");
        _moveCore = _moveEffects.GetNode<Sprite2D>("Core");
        _huntEffects = MoveButton.GetNode<Node2D>("HuntEffects");
        _effectMaterials = _moveEffects.GetChildren().Concat(_huntEffects.GetChildren()).OfType<CanvasItem>()
            .Select(item => item.Material).OfType<ShaderMaterial>().ToArray();
        EnemyIntelButton = Root.GetNode<Button>("%EnemyIntelligence");
        _enemyImage = EnemyIntelButton.GetNode<TextureRect>("Image");
        EnemyIntelButton.Pressed += enemyIntel;
        MoveButton.Pressed += move;
        MoveButton.MouseEntered += () => { if (!MoveButton.Disabled) SetEffectTint(new Color(1.15f, 1.15f, 1.15f)); };
        MoveButton.MouseExited += () => SetEffectTint(Colors.White);
    }

    private void SetEffectTint(Color color) => _moveEffects.Modulate = _huntEffects.Modulate = color;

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
        _actionPoints.Text = info.RemainingActionPoints.ToString();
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
        _rules.Text = info.RulesText;
        _rules.Visible = !string.IsNullOrWhiteSpace(info.RulesText);
        var visual = BlackFlowSpireNodeVisuals.Get(info.View.IconKey);
        Root.Call("set_visual_theme", visual.Theme, _description.Visible);
        // Drive and hunted variants keep their own native core. Only walking
        // changes with the target's visible theme; never inspect hidden content.
        var usingPart = info.MovementName != null;
        var core = usingPart ? "purple" : info.View.IsMasked ? "grey" : visual.WalkCoreTexture;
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
        if (playEntry) Root.Call("play_node_details");
    }
}
